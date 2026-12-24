using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;
using System.Xml;
using System.Xml.Linq;
namespace Proof.Core;

/// <summary>Office 文件包。只改写动过的部件，其余部件按原字节写回。</summary>
public sealed class Pkg
{
    readonly List<string> order = []; readonly Dictionary<string, byte[]> parts = new(StringComparer.OrdinalIgnoreCase);
    readonly Dictionary<string, XDocument> xml = new(StringComparer.OrdinalIgnoreCase); readonly HashSet<string> dirty = new(StringComparer.OrdinalIgnoreCase);
    public IReadOnlyList<string> Names => order;
    public bool Has(string n) => parts.ContainsKey(n);
    public byte[]? Bytes(string n) => parts.GetValueOrDefault(n);

    public static Pkg Open(byte[] data)
    {
        try
        {
            var k = new Pkg();
            using var z = new ZipArchive(new MemoryStream(data), ZipArchiveMode.Read);
            long total = 0;
            foreach (var e in z.Entries)
            {
                if (e.FullName.EndsWith('/')) continue;
                if ((total += e.Length) > 1L << 30) throw new InvalidDataException("文件解压后过大");
                using var s = e.Open(); var ms = new MemoryStream(); s.CopyTo(ms);
                var n = e.FullName.Replace('\\', '/').TrimStart('/');
                if (k.parts.TryAdd(n, ms.ToArray())) k.order.Add(n);
            }
            if (!k.Has("[Content_Types].xml")) throw new InvalidDataException();
            return k;
        }
        catch (Exception e) when (e is InvalidDataException or IOException or NotSupportedException)
        { throw new BadFileException("文件不完整，无法读取文档结构", "文件可能没有下载完整。请重新获取原文件，或用原软件打开并另存一份后再检查。"); }
    }
    public XDocument? Xml(string n)
    {
        if (xml.TryGetValue(n, out var d)) return d;
        if (!parts.TryGetValue(n, out var b)) return null;
        using var r = XmlReader.Create(new MemoryStream(b), new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null });
        return xml[n] = XDocument.Load(r, LoadOptions.PreserveWhitespace);
    }
    public XDocument? TryXml(string n) { try { return Xml(n); } catch (XmlException) { return null; } }
    /// <summary>取得部件用于修改，保存时写回</summary>
    public XDocument? Edit(string n) { var d = Xml(n); if (d != null) dirty.Add(n); return d; }
    public void Put(string n, byte[] b) { if (parts.TryAdd(n, b)) order.Add(n); else parts[n] = b; xml.Remove(n); }
    public void Remove(string n) { parts.Remove(n); order.Remove(n); xml.Remove(n); dirty.Remove(n); }

    static readonly XNamespace R = "http://schemas.openxmlformats.org/package/2006/relationships";
    static string RelName(string part) { var i = part.LastIndexOf('/'); return part[..(i + 1)] + "_rels/" + part[(i + 1)..] + ".rels"; }
    /// <summary>关系：标识 →（类型末段，目标，是否外部）</summary>
    public Dictionary<string, (string Type, string Target, bool Ext)> Rels(string part)
    {
        var d = new Dictionary<string, (string, string, bool)>();
        foreach (var e in TryXml(RelName(part))?.Root?.Elements(R + "Relationship") ?? [])
        {
            var ext = (string?)e.Attribute("TargetMode") == "External"; var t = (string?)e.Attribute("Target") ?? "";
            d[(string?)e.Attribute("Id") ?? ""] = (((string?)e.Attribute("Type") ?? "").Split('/')[^1], ext ? t : Resolve(part, t), ext);
        }
        return d;
    }
    public static string Resolve(string part, string t)
    {
        if (t.StartsWith('/')) return t[1..];
        var l = part.Split('/').SkipLast(1).ToList();
        foreach (var s in t.Split('/')) if (s == "..") { if (l.Count > 0) l.RemoveAt(l.Count - 1); } else if (s != ".") l.Add(s);
        return string.Join('/', l);
    }
    public void DropRels(string part, Func<string, bool> type)
    {
        var d = Xml(RelName(part)); if (d == null) return;
        var l = d.Root!.Elements(R + "Relationship").Where(e => type(((string?)e.Attribute("Type") ?? "").Split('/')[^1])).ToList(); if (l.Count == 0) return;
        Edit(RelName(part)); var ct = Edit("[Content_Types].xml")!;
        foreach (var e in l)
        {
            var t = Resolve(part, (string?)e.Attribute("Target") ?? ""); Remove(t); e.Remove();
            ct.Root!.Elements().Where(o => string.Equals((string?)o.Attribute("PartName"), "/" + t, StringComparison.OrdinalIgnoreCase)).Remove();
        }
    }
    public byte[] Save()
    {
        var ms = new MemoryStream();
        using (var z = new ZipArchive(ms, ZipArchiveMode.Create, true))
            foreach (var n in order)
            {
                using var s = z.CreateEntry(n, CompressionLevel.Optimal).Open();
                if (dirty.Contains(n))
                {
                    using var w = XmlWriter.Create(s, new XmlWriterSettings { Encoding = new UTF8Encoding(false), Indent = false });
                    if (xml[n].Declaration == null) xml[n].Declaration = new XDeclaration("1.0", "UTF-8", "yes");
                    xml[n].Save(w);
                }
                else s.Write(parts[n]);
            }
        return ms.ToArray();
    }

    /* ── 文档属性 ── */
    static readonly XNamespace Dc = "http://purl.org/dc/elements/1.1/", Cp = "http://schemas.openxmlformats.org/package/2006/metadata/core-properties", Ap = "http://schemas.openxmlformats.org/officeDocument/2006/extended-properties";
    public DocProps Props()
    {
        var c = TryXml("docProps/core.xml")?.Root; var a = TryXml("docProps/app.xml")?.Root;
        string G(XElement? r, XName n) => ((string?)r?.Element(n) ?? "").Trim();
        return new() { Author = G(c, Dc + "creator"), LastBy = G(c, Cp + "lastModifiedBy"), Title = G(c, Dc + "title"), Company = G(a, Ap + "Company"), Manager = G(a, Ap + "Manager") };
    }
    public void ClearProps()
    {
        if (Has("docProps/core.xml")) { var c = Edit("docProps/core.xml")!.Root!; c.Element(Dc + "creator")?.SetValue(""); c.Element(Cp + "lastModifiedBy")?.SetValue(""); }
        if (Has("docProps/app.xml")) { var a = Edit("docProps/app.xml")!.Root!; a.Element(Ap + "Company")?.SetValue(""); a.Element(Ap + "Manager")?.SetValue(""); }
    }
}

/// <summary>复合文档（OLE）读取，用于打开受密码保护的 Office 文件</summary>
public sealed class Cfb
{
    readonly byte[] d; readonly int ss, ms; readonly List<int> fat = [], mini = []; readonly byte[] miniStream; readonly Dictionary<string, (int Start, long Size)> dir = new(StringComparer.OrdinalIgnoreCase);
    public static bool Is(byte[] b) => b.Length > 512 && b[0] == 0xD0 && b[1] == 0xCF && b[2] == 0x11 && b[3] == 0xE0;
    int I(int o) => BitConverter.ToInt32(d, o);
    public Cfb(byte[] data)
    {
        d = data; ss = 1 << BitConverter.ToInt16(d, 30); ms = 1 << BitConverter.ToInt16(d, 32);
        var dif = new List<int>(); for (int i = 0; i < 109; i++) if (I(76 + i * 4) >= 0) dif.Add(I(76 + i * 4));
        for (int s = I(68), n = I(72); s >= 0 && n-- > 0; s = I(Off(s) + ss - 4)) for (int i = 0; i < ss / 4 - 1; i++) if (I(Off(s) + i * 4) >= 0) dif.Add(I(Off(s) + i * 4));
        foreach (var s in dif) for (int i = 0; i < ss / 4; i++) fat.Add(I(Off(s) + i * 4));
        var root = Chain(I(48)); miniStream = [];
        for (int o = 0; o + 128 <= root.Length; o += 128)
        {
            int len = BitConverter.ToInt16(root, o + 64); if (len < 2 || root[o + 66] == 0) continue;
            var name = Encoding.Unicode.GetString(root, o, len - 2); int st = BitConverter.ToInt32(root, o + 116); long sz = BitConverter.ToInt64(root, o + 120); if (ss == 512) sz &= 0xFFFFFFFF;
            if (root[o + 66] == 5) miniStream = st >= 0 ? Chain(st) : []; else dir.TryAdd(name, (st, sz));
        }
        var mf = I(60) >= 0 ? Chain(I(60)) : []; for (int i = 0; i + 4 <= mf.Length; i += 4) mini.Add(BitConverter.ToInt32(mf, i));
    }
    int Off(int s) => checked((s + 1) * ss);
    byte[] Chain(int s) { var o = new MemoryStream(); for (int n = 0; s >= 0 && s < fat.Count && n++ <= fat.Count; s = fat[s]) o.Write(d, Off(s), Math.Min(ss, d.Length - Off(s))); return o.ToArray(); }
    public bool Has(string n) => dir.ContainsKey(n);
    public byte[] Get(string n)
    {
        var (s, sz) = dir[n]; if (sz >= 4096) return Chain(s)[..(int)sz];
        var o = new MemoryStream(); for (; s >= 0 && s < mini.Count; s = mini[s]) o.Write(miniStream, s * ms, Math.Min(ms, miniStream.Length - s * ms)); return o.ToArray()[..(int)sz];
    }
}
/// <summary>Office 加密文档解密（标准加密与敏捷加密）。密码只在内存中使用。</summary>
public static class OfficeCrypto
{
    static byte[] Hash(string alg, params byte[][] p) { using var h = IncrementalHash.CreateHash(new HashAlgorithmName(alg.Replace("-", "").ToUpperInvariant() switch { "SHA384" => "SHA384", "SHA512" => "SHA512", "SHA256" => "SHA256", _ => "SHA1" })); foreach (var x in p) h.AppendData(x); return h.GetHashAndReset(); }
    static byte[] Fit(byte[] b, int n, byte pad = 0x36) { var r = new byte[n]; Array.Fill(r, pad); Array.Copy(b, r, Math.Min(n, b.Length)); return r; }
    static byte[] Aes(byte[] key, byte[]? iv, byte[] data) { using var a = System.Security.Cryptography.Aes.Create(); a.Key = key; a.Padding = PaddingMode.None; a.Mode = iv == null ? CipherMode.ECB : CipherMode.CBC; if (iv != null) a.IV = iv; var n = data.Length / 16 * 16; using var t = a.CreateDecryptor(); return t.TransformFinalBlock(data, 0, n); }
    static byte[] Spin(string alg, byte[] salt, string pw, int n) { var h = Hash(alg, salt, Encoding.Unicode.GetBytes(pw)); var buf = new byte[4 + h.Length]; for (int i = 0; i < n; i++) { BitConverter.TryWriteBytes(buf, i); h.CopyTo(buf, 4); h = Hash(alg, buf); } return h; }
    public static byte[] Decrypt(Cfb c, string? pw)
    {
        if (string.IsNullOrEmpty(pw)) throw new LockedException(false);
        var info = c.Get("EncryptionInfo"); var data = c.Get("EncryptedPackage"); var size = (int)BitConverter.ToInt64(data, 0);
        if (BitConverter.ToInt16(info, 0) == 4 && BitConverter.ToInt16(info, 2) == 4)
        {
            var x = XDocument.Parse(Encoding.UTF8.GetString(info, 8, info.Length - 8)).Root!;
            var kd = x.Elements().First(e => e.Name.LocalName == "keyData"); var ek = x.Descendants().First(e => e.Name.LocalName == "encryptedKey");
            byte[] B(XElement e, string a) => Convert.FromBase64String((string)e.Attribute(a)!); int N(XElement e, string a) => (int)e.Attribute(a)!; string S(XElement e, string a) => (string)e.Attribute(a)!;
            var alg = S(ek, "hashAlgorithm"); var salt = B(ek, "saltValue"); var h = Spin(alg, salt, pw, N(ek, "spinCount")); int kb = N(ek, "keyBits") / 8;
            byte[] K(params byte[] block) => Fit(Hash(alg, h, block), kb);
            var iv = Fit(salt, N(ek, "blockSize"));
            var vi = Aes(K(0xfe, 0xa7, 0xd2, 0x76, 0x3b, 0x4b, 0x9e, 0x79), iv, B(ek, "encryptedVerifierHashInput"))[..N(ek, "saltSize")];
            var vh = Aes(K(0xd7, 0xaa, 0x0f, 0x6d, 0x30, 0x61, 0x34, 0x4e), iv, B(ek, "encryptedVerifierHashValue"));
            var hv = Hash(alg, vi); if (!hv.AsSpan().SequenceEqual(vh.AsSpan(0, hv.Length))) throw new LockedException(true);
            var key = Aes(K(0x14, 0x6e, 0x0b, 0xe7, 0xab, 0xac, 0xd0, 0xd6), iv, B(ek, "encryptedKeyValue"))[..(N(kd, "keyBits") / 8)];
            var ds = B(kd, "saltValue"); var da = S(kd, "hashAlgorithm"); int bs = N(kd, "blockSize"); var o = new MemoryStream();
            for (int i = 0, p = 8; p < data.Length; i++, p += 4096) { var seg = data[p..Math.Min(data.Length, p + 4096)]; if (seg.Length % 16 != 0) seg = Fit(seg, (seg.Length + 15) / 16 * 16, 0); o.Write(Aes(key, Fit(Hash(da, ds, BitConverter.GetBytes(i)), bs), seg)); }
            return o.ToArray()[..size];
        }
        if (BitConverter.ToInt16(info, 2) == 2)
        {
            int hl = BitConverter.ToInt32(info, 8), kb = BitConverter.ToInt32(info, 12 + 16) / 8, v = 12 + hl; if (kb == 0) kb = 16;
            var h = Hash("SHA1", Spin("SHA1", info[(v + 4)..(v + 20)], pw, 50000), new byte[4]);
            byte[] X(byte b) { var t = new byte[64]; Array.Fill(t, b); for (int i = 0; i < h.Length; i++) t[i] ^= h[i]; return Hash("SHA1", t); }
            var key = X(0x36).Concat(X(0x5c)).ToArray()[..kb]; var vi = Aes(key, null, info[(v + 20)..(v + 36)]); var vh = Aes(key, null, info[(v + 40)..(v + 72)]);
            if (!Hash("SHA1", vi).AsSpan().SequenceEqual(vh.AsSpan(0, 20))) throw new LockedException(true);
            return Aes(key, null, data[8..])[..size];
        }
        throw new BadFileException("无法识别的加密方式", "请在原软件中取消密码并另存后再检查。");
    }
}

using System.Text;
namespace Proof.Core;

/// <summary>已打开的文件。Raw 为用户的原始字节，任何时候都不改动。</summary>
public sealed class Source
{
    public string Name = "", Path = ""; public Kind Kind; public byte[] Raw = [], Data = []; public bool WasLocked, Converted; public Pdf.Handle? Pdf;
    /// <summary>可以生成修复副本的格式</summary>
    public bool CanFix => Kind is Kind.Docx or Kind.Xlsx or Kind.Pptx && !Csv; public bool Csv;
}
public static class Loader
{
    /// <summary>旧版格式转换，由界面层提供（需要本机安装 Word、WPS 等）</summary>
    public static Func<string, byte[], byte[]?>? Legacy;
    static readonly string Again = "文件可能没有下载完整。请重新获取原文件，或用原软件打开并另存一份后再检查。";
    public static Source Open(string name, byte[] raw, string? pw)
    {
        var s = new Source { Name = name, Kind = Files.KindOf(name), Raw = raw, Data = raw };
        if (raw.Length == 0) throw new BadFileException("文件是空的，没有任何内容", "请确认选择的是正确的文件。");
        bool zip = raw.Length > 4 && raw[0] == 'P' && raw[1] == 'K', ole = Cfb.Is(raw), pdf = Encoding.Latin1.GetString(raw, 0, Math.Min(raw.Length, 1024)).Contains("%PDF-");
        if (pdf) { s.Kind = Kind.Pdf; s.WasLocked = pw != null; s.Pdf = Pdf.Open(raw, pw); return s; }
        if (System.IO.Path.GetExtension(name).Equals(".csv", StringComparison.OrdinalIgnoreCase)) { s.Csv = true; return s; }
        if (ole)
        {
            Cfb c; try { c = new Cfb(raw); } catch (Exception e) when (e is not BadFileException) { throw new BadFileException("文件结构不完整，无法读取", Again); }
            if (c.Has("EncryptedPackage")) { s.Data = OfficeCrypto.Decrypt(c, pw); s.WasLocked = true; zip = true; }
            else { var d = Legacy?.Invoke(name, raw) ?? throw new BadFileException("这是旧版 Office 格式，本机没有可用于转换的 Word 或 WPS", "请在原软件中打开，另存为 docx、xlsx 或 pptx 后重新选择。"); s.Data = d; s.Converted = true; zip = true; }
        }
        if (!zip) throw new BadFileException(s.Kind == Kind.Pdf ? "文件开头不是 PDF 内容，无法读取" : "文件内容与扩展名不符，无法读取", Again);
        var k = Pkg.Open(s.Data); s.Kind = k.Names.Any(n => n.StartsWith("word/")) ? Kind.Docx : k.Names.Any(n => n.StartsWith("xl/")) ? Kind.Xlsx : k.Names.Any(n => n.StartsWith("ppt/")) ? Kind.Pptx : throw new BadFileException("文件中没有找到 Office 文档内容", Again); return s;
    }
    public static (Doc Doc, Pkg? Pkg) Read(Source s)
    {
        try
        {
            if (s.Kind == Kind.Pdf) { var p = Pdf.Read(s.Pdf!); p.Name = s.Name; if (p.Paras.Sum(x => x.Text.Trim().Length) < 10 * Math.Max(1, p.PdfPages / 4)) p.Skipped.Add(new("扫描页中的文字", "这份 PDF 主要由图片组成，没有可读取的文字。请先识别文字再检查")); return (p, null); }
            if (s.Csv) { var c = Xlsx.ReadCsv(s.Data); c.Name = s.Name; return (c, null); }
            var k = Pkg.Open(s.Data); return (Read(k, s), k);
        }
        catch (Exception e) when (e is not (BadFileException or LockedException or OperationCanceledException)) { throw new BadFileException("文档内容不完整，无法读取文档结构", Again); }
    }
    public static Doc Read(Pkg k, Source s) { var d = s.Kind switch { Kind.Docx => DocxReader.Read(k), Kind.Xlsx => Xlsx.Read(k), _ => Pptx.Read(k) }; d.Name = s.Name; Checker.Outline(d); return d; }
}

/// <summary>修复：每次都从原始文件重新生成，因此撤销就是少应用一项</summary>
public static class Fixer
{
    public static (Pkg Pkg, Doc Doc) Build(Source s, IEnumerable<Issue> fixes)
    {
        var k = Pkg.Open(s.Data); var d = Loader.Read(k, s); var l = fixes.Where(i => i.Apply != null).OrderBy(i => i.Order).ThenByDescending(i => i.Order == 2 ? i.Changes.Max(c => c.Loc.Para * 100000L + c.Loc.Start) : 0).ToList(); if (l.Count == 0) return (k, d);
        foreach (var i in l) i.Apply!(k, d); var n = Loader.Read(k, s); n.Cuts = d.Cuts; return (k, n);
    }
    /// <summary>删除过文字后，把原定位换算到新文本</summary>
    public static Loc Map(Loc l, Doc d) { if (l.Para < 0 || d.Cuts.Count == 0) return l; int F(int x) { int r = x; foreach (var c in d.Cuts) if (c.Para == l.Para) r -= x >= c.Start + c.Len ? c.Len : x > c.Start ? x - c.Start : 0; return r; } return l with { Start = F(l.Start), End = F(l.End) }; }
    /// <summary>生成副本并重新打开校验，确认文件完整后才返回</summary>
    public static byte[] Export(Source s, IEnumerable<Issue> fixes, bool clearProps)
    {
        var (k, d) = Build(s, fixes); if (clearProps) k.ClearProps(); var b = k.Save(); var back = Loader.Read(Pkg.Open(b), s); if (back.Paras.Count != d.Paras.Count || back.Tables.Count != d.Tables.Count) throw new InvalidDataException("校验未通过：副本内容与预期不一致"); return b;
    }
}

public static class Scoring
{
    public static int Weight(Sev s) => s switch { Sev.Critical => 8, Sev.Normal => 3, _ => 1 };
    /// <summary>已修复与已确认恢复分数；忽略不恢复</summary>
    public static int Score(IEnumerable<(Sev S, Status T)> l) => Math.Max(0, 100 - l.Where(x => x.T is not (Status.Fixed or Status.Confirmed)).Sum(x => Weight(x.S)));
    public static List<Issue> Sort(IEnumerable<Issue> l) => [.. l.OrderBy(i => i.Sev).ThenBy(i => i.Page).ThenBy(i => i.Quotes.FirstOrDefault()?.Loc.Para ?? 0)];
    /// <summary>如实列出没有检查到的内容</summary>
    public static List<Skipped> Unchecked(Doc d, Scheme s, bool hasRef, bool ai, string? model, bool converted)
    {
        var l = new List<Skipped>(d.Skipped); if (d.Images > 0) l.Add(new("图片中的文字", $"{d.Images} 张图片未识别内容")); if (d.Kind == Kind.Pdf) l.Add(new("字体、字号、行距等版式", "PDF 不保留这些设置，请检查原始文档")); if (d.Kind == Kind.Pdf && d.Tables.Count == 0 && d.Paras.Count > 0) l.Add(new("表格中的合计与空白", "PDF 不保留表格结构，未核对分项合计与空白单元格"));
        if (!hasRef) l.Add(new("附件完整性", "未提供通知文件，无法核对附件清单")); if (!ai) l.Add(new("AI 辅助语义检查", "已由您关闭")); else if (model == null) l.Add(new("语义模型检查", "未检测到本机模型，仅完成相似内容比对")); l.Add(new("签字与盖章", "需在签署后人工核对")); if (converted) l.Add(new("旧版格式特有内容", "已在内存中转换后检查，宏与特殊对象可能未包含"));
        int off = Rules.All.Count(r => !s.Is(r)); if (off > 0) l.Add(new($"方案中关闭的 {off} 项规则", $"“{s.Name}”未启用")); return l;
    }
}

using System.Globalization;
using System.Text;
using System.Xml.Linq;
namespace Proof.Core;

public static class W
{
    public static readonly XNamespace N = "http://schemas.openxmlformats.org/wordprocessingml/2006/main", R = "http://schemas.openxmlformats.org/officeDocument/2006/relationships",
        A = "http://schemas.openxmlformats.org/drawingml/2006/main", Wp = "http://schemas.openxmlformats.org/drawingml/2006/wordprocessingDrawing", Wps = "http://schemas.microsoft.com/office/word/2010/wordprocessingShape",
        Mc = "http://schemas.openxmlformats.org/markup-compatibility/2006", M = "http://schemas.openxmlformats.org/officeDocument/2006/math", V = "urn:schemas-microsoft-com:vml";
    public static string? Val(this XElement? e, string a = "val") => (string?)e?.Attribute(N + a);
    public static double? Num(this XElement? e, string a = "val") => double.TryParse(e.Val(a), NumberStyles.Any, CultureInfo.InvariantCulture, out var v) ? v : null;
    /// <summary>开关属性：元素存在且未显式关闭</summary>
    public static bool? On(this XElement? p, string n) { var e = p?.Element(N + n); return e == null ? null : e.Val() is not ("0" or "false" or "off" or "none"); }
    /// <summary>编号随元素保存，修复后重新读取时保持不变</summary>
    public sealed class Stamp(int id) { public int Id = id; }
    static readonly string[] RPr = ["rStyle", "rFonts", "b", "bCs", "i", "iCs", "caps", "smallCaps", "strike", "dstrike", "outline", "shadow", "emboss", "imprint", "noProof", "snapToGrid", "vanish", "webHidden", "color", "spacing", "w", "kern", "position", "sz", "szCs", "highlight", "u", "effect", "bdr", "shd", "fitText", "vertAlign"];
    static readonly string[] PPr = ["pStyle", "keepNext", "keepLines", "pageBreakBefore", "framePr", "widowControl", "numPr", "suppressLineNumbers", "pBdr", "shd", "tabs", "suppressAutoHyphens", "kinsoku", "wordWrap", "overflowPunct", "topLinePunct", "autoSpaceDE", "autoSpaceDN", "bidi", "adjustRightInd", "snapToGrid", "spacing", "ind", "contextualSpacing", "mirrorIndents", "suppressOverlap", "jc", "textDirection", "textAlignment", "textboxTightWrap", "outlineLvl", "divId", "cnfStyle", "rPr", "sectPr", "pPrChange"];
    /// <summary>按规范要求的顺序取得或插入属性元素</summary>
    public static XElement Prop(this XElement pr, string n)
    {
        var e = pr.Element(N + n); if (e != null) return e; e = new XElement(N + n);
        var ord = pr.Name.LocalName == "rPr" ? RPr : PPr; int at = Array.IndexOf(ord, n);
        var next = pr.Elements().FirstOrDefault(x => Array.IndexOf(ord, x.Name.LocalName) is var k && (k < 0 || k > at)); if (next != null) next.AddBeforeSelf(e); else pr.Add(e); return e;
    }
    public static XElement PrOf(this XElement e, string n) { var p = e.Element(N + n); if (p == null) { p = new XElement(N + n); e.AddFirst(p); } return p; }

    public enum St { Live, Ins, Del, Hidden }
    public readonly record struct Atom(XElement Run, XElement Node, string Text, St S) { public bool Counts => S is St.Live or St.Ins; }
    static bool Up(XElement e, XElement stop, Func<string, bool> f) { for (var x = e.Parent; x != null && x != stop; x = x.Parent) if (x.Name.Namespace == N && f(x.Name.LocalName)) return true; return false; }
    /// <summary>段落内全部文字与特殊字符，按顺序。读取与修复共用同一套遍历，保证字符位置一致。</summary>
    public static IEnumerable<Atom> Atoms(XElement p)
    {
        foreach (var r in Runs(p))
        {
            if (r.Name == M + "r") { var t = string.Concat(r.Elements(M + "t").Select(x => x.Value)); if (t.Length > 0) yield return new(r, r, t, St.Live); continue; }
            var s = Up(r, p, n => n is "del" or "moveFrom") ? St.Del : r.Element(N + "rPr").On("vanish") == true ? St.Hidden : Up(r, p, n => n is "ins" or "moveTo") ? St.Ins : St.Live;
            foreach (var c in r.Elements())
            {
                var t = c.Name.Namespace != N ? "" : c.Name.LocalName switch { "t" or "delText" => c.Value, "tab" or "ptab" => "\t", "br" => c.Val("type") is "page" or "column" ? "" : "\n", "cr" => "\n", "noBreakHyphen" => "‑", "sym" => Sym(c), _ => "" };
                yield return new(r, c, t, s);
            }
        }
    }
    static string Sym(XElement c) => c.Val("char") is { Length: >= 2 } h && int.TryParse(h, NumberStyles.HexNumber, null, out var v) ? (v & 0xFF) switch { 0xA3 or 0x6F or 0xA8 => "□", 0x52 or 0xFE => "☑", 0xFC => "✓", 0xB7 => "·", _ => v is >= 0xF000 and <= 0xF0FF ? "·" : ((char)v).ToString() } : "";
    static IEnumerable<XElement> Runs(XElement e)
    {
        foreach (var c in e.Elements())
        {
            if (c.Name == N + "r" || c.Name == M + "r") yield return c;
            else if (c.Name.Namespace == M || c.Name.Namespace == N && c.Name.LocalName is "ins" or "del" or "moveFrom" or "moveTo" or "hyperlink" or "smartTag" or "sdt" or "sdtContent" or "fldSimple" or "customXml" or "dir" or "bdo") foreach (var r in Runs(c)) yield return r;
        }
    }
    /// <summary>把检查文本中的区间拆成独立的 run，返回这些 run</summary>
    public static List<XElement> Isolate(XElement p, int start, int end)
    {
        var res = new List<XElement>(); int at = 0;
        foreach (var g in Atoms(p).ToList().GroupBy(a => a.Run).ToList())
        {
            int s0 = at, len = g.Where(a => a.Counts).Sum(a => a.Text.Length); at += len; if (len == 0 || at <= start || s0 >= end) continue;
            if (g.Key.Name != N + "r") continue;
            if (s0 >= start && at <= end) { res.Add(g.Key); continue; }
            var pr = g.Key.Element(N + "rPr"); var outp = new List<XElement>(); int k = s0;
            XElement Mk(object c) => new(N + "r", g.Key.Attributes(), pr == null ? null : new XElement(pr), c);
            foreach (var c in g.Key.Elements().Where(x => x.Name != N + "rPr").ToList())
            {
                var a = g.First(x => x.Node == c); int n = a.Text.Length;
                if (c.Name.LocalName == "t" && n > 0) foreach (var (x, y, hit) in new[] { (k, Math.Min(k + n, start), false), (Math.Max(k, start), Math.Min(k + n, end), true), (Math.Max(k, end), k + n, false) })
                    { if (y <= x) continue; var r = Mk(new XElement(N + "t", new XAttribute(XNamespace.Xml + "space", "preserve"), a.Text[(x - k)..(y - k)])); outp.Add(r); if (hit) res.Add(r); }
                else { var r = Mk(new XElement(c)); outp.Add(r); if (n > 0 && k >= start && k < end) res.Add(r); }
                k += n;
            }
            g.Key.ReplaceWith(outp);
        }
        return res;
    }
    /// <summary>接受全部修订</summary>
    public static void AcceptAll(XElement root)
    {
        foreach (var tr in root.Descendants(N + "tr").Where(t => t.Element(N + "trPr")?.Element(N + "del") != null).ToList()) tr.Remove();
        // 段落标记被删除：与后一段合并
        foreach (var p in root.Descendants(N + "p").Where(p => p.Element(N + "pPr")?.Element(N + "rPr") is { } r && (r.Element(N + "del") ?? r.Element(N + "moveFrom")) != null).Reverse().ToList())
        {
            var live = Atoms(p).Any(a => a.S != St.Del && (a.Text.Length > 0 || a.Node.Name.LocalName is "drawing" or "pict" or "object")); var nx = p.ElementsAfterSelf().FirstOrDefault();
            if (nx?.Name == N + "p") { var pp = nx.Element(N + "pPr"); var mv = p.Elements().Where(x => x.Name != N + "pPr").ToList(); foreach (var x in mv) x.Remove(); if (pp != null) pp.AddAfterSelf(mv); else nx.AddFirst(mv); p.Remove(); }
            else if (!live && p.ElementsBeforeSelf().Any(x => x.Name == N + "p")) p.Remove();
        }
        root.Descendants().Where(e => e.Name.Namespace == N && e.Name.LocalName is "del" or "moveFrom" or "rPrChange" or "pPrChange" or "sectPrChange" or "tblPrChange" or "trPrChange" or "tcPrChange" or "tblGridChange" or "tblPrExChange" or "numberingChange" or "cellIns" or "cellDel" or "cellMerge" or "moveFromRangeStart" or "moveFromRangeEnd" or "moveToRangeStart" or "moveToRangeEnd" or "delInstrText").ToList().ForEach(e => { if (e.Parent != null) e.Remove(); });
        foreach (var e in root.Descendants().Where(e => e.Name == N + "ins" || e.Name == N + "moveTo").Reverse().ToList()) if (e.Parent?.Name.LocalName is "rPr" or "trPr") e.Remove(); else e.ReplaceWith(e.Nodes());
    }
    public static void DropComments(Pkg k)
    {
        foreach (var n in k.Names.Where(IsStory).ToList())
        {
            if (k.TryXml(n)?.Descendants().Any(e => e.Name.LocalName.StartsWith("comment") && e.Name.Namespace == N) != true) continue;
            var root = k.Edit(n)!.Root!; root.Descendants(N + "commentReference").ToList().ForEach(e => { var r = e.Parent!; e.Remove(); if (r.Elements().All(x => x.Name == N + "rPr")) r.Remove(); });
            root.Descendants().Where(e => e.Name == N + "commentRangeStart" || e.Name == N + "commentRangeEnd").ToList().ForEach(e => e.Remove());
        }
        k.DropRels("word/document.xml", t => t.StartsWith("comments"));
    }
    public static bool IsStory(string n) => n.StartsWith("word/") && n.EndsWith(".xml") && Path.GetFileName(n) is var f && n.Count(c => c == '/') == 1 && (f == "document.xml" || f.StartsWith("header") || f.StartsWith("footer") || f is "footnotes.xml" or "endnotes.xml");
}

/// <summary>读取 .docx：正文、表格、页眉页脚、批注、修订与隐藏文字，并计算每段的实际格式</summary>
public sealed class DocxReader
{
    readonly Pkg k; readonly Doc d = new() { Kind = Kind.Docx }; readonly Dictionary<string, XElement> styles = []; readonly XElement? defR, defP; readonly string? defStyle;
    readonly Dictionary<string, string> theme = []; readonly Dictionary<string, (string Abs, Dictionary<int, int> Start)> nums = []; readonly Dictionary<string, Dictionary<int, XElement>> abs = []; readonly Dictionary<string, int[]> counters = [];
    int pid, tid, sec; string part = "word/document.xml"; Dictionary<string, (string Type, string Target, bool Ext)> rels = []; string region = "body";
    readonly Dictionary<string, (int P, int S)> cStart = []; readonly Dictionary<string, (int P, int S, int E)> cRange = [];
    static readonly XNamespace N = W.N;

    DocxReader(Pkg pk)
    {
        k = pk; var st = k.TryXml("word/styles.xml")?.Root;
        defR = st?.Element(N + "docDefaults")?.Element(N + "rPrDefault")?.Element(N + "rPr"); defP = st?.Element(N + "docDefaults")?.Element(N + "pPrDefault")?.Element(N + "pPr");
        foreach (var s in st?.Elements(N + "style") ?? []) { styles[s.Val("styleId") ?? ""] = s; if (s.Val("type") == "paragraph" && s.Val("default") is "1" or "true") defStyle = s.Val("styleId"); }
        var th = k.Names.FirstOrDefault(n => n.StartsWith("word/theme/theme")); var fs = th == null ? null : k.TryXml(th)?.Descendants(W.A + "fontScheme").FirstOrDefault();
        foreach (var (m, n) in new[] { ("major", "majorFont"), ("minor", "minorFont") })
        {
            var f = fs?.Element(W.A + n); if (f == null) continue; string T(XElement? e) => (string?)e?.Attribute("typeface") ?? "";
            theme[m + "l"] = T(f.Element(W.A + "latin")); var ea = T(f.Element(W.A + "ea")); theme[m + "e"] = ea != "" ? ea : T(f.Elements(W.A + "font").FirstOrDefault(e => (string?)e.Attribute("script") == "Hans"));
        }
        var nm = k.TryXml("word/numbering.xml")?.Root;
        foreach (var a in nm?.Elements(N + "abstractNum") ?? []) abs[a.Val("abstractNumId") ?? ""] = a.Elements(N + "lvl").GroupBy(l => (int)(l.Num("ilvl") ?? 0)).ToDictionary(g => g.Key, g => g.First());
        foreach (var n in nm?.Elements(N + "num") ?? [])
        {
            var o = new Dictionary<int, int>(); foreach (var v in n.Elements(N + "lvlOverride")) if (v.Element(N + "startOverride").Num() is { } so) o[(int)(v.Num("ilvl") ?? 0)] = (int)so;
            nums[n.Val("numId") ?? ""] = (n.Element(N + "abstractNumId").Val() ?? "", o);
        }
    }
    public static Doc Read(Pkg k)
    {
        XDocument? x; try { x = k.Xml("word/document.xml"); } catch (System.Xml.XmlException) { x = null; }
        if (x?.Root?.Element(N + "body") is not { } body) throw new BadFileException("文档正文已损坏，无法读取", "请用原软件打开并另存一份后再检查。");
        return new DocxReader(k).Run(body);
    }
    Doc Run(XElement body)
    {
        d.Props = k.Props(); rels = k.Rels(part);
        foreach (var (id, r) in rels) if (r.Ext && r.Type is "hyperlink" or "attachedTemplate" or "image" or "oleObject") { var h = body.Descendants(N + "hyperlink").FirstOrDefault(e => (string?)e.Attribute(W.R + "id") == id); links.Add((r.Target, h)); }
        d.Body = Blocks(body, null); var last = body.Element(N + "sectPr"); EndSect(last);
        foreach (var n in new[] { "footnotes", "endnotes" }) if (k.TryXml($"word/{n}.xml")?.Root is { } fn)
            {
                part = $"word/{n}.xml"; rels = k.Rels(part); region = "note";
                foreach (var f in fn.Elements().Where(e => e.Val("type") is null or "normal")) d.Notes[(int)(f.Num("id") ?? 0) + (n == "endnotes" ? 100000 : 0)] = Blocks(f, null);
            }
        foreach (var c in k.TryXml("word/comments.xml")?.Root?.Elements(N + "comment") ?? [])
        {
            var id = c.Val("id") ?? ""; var t = string.Join(" ", c.Descendants(N + "p").Select(p => string.Concat(p.Descendants(N + "t").Select(q => q.Value)))); var g = cRange.TryGetValue(id, out var v) ? v : cStart.TryGetValue(id, out var s) ? (s.P, s.S, s.S) : (-1, 0, 0);
            d.Comments.Add(new(id, c.Val("author") ?? "", t.Trim(), g.Item1, g.Item2, g.Item3));
        }
        foreach (var (t, h) in links) { var p = h?.Ancestors(N + "p").FirstOrDefault()?.Annotation<W.Stamp>()?.Id ?? -1; d.Links.Add((t, p, h == null ? "" : string.Concat(h.Descendants(N + "t").Select(q => q.Value)))); }
        return d;
    }
    readonly List<(string, XElement?)> links = [];

    void EndSect(XElement? s)
    {
        var v = new Sect(); var z = s?.Element(N + "pgSz"); var m = s?.Element(N + "pgMar");
        if (z != null) { v.W = (z.Num("w") ?? 11906) / 20; v.H = (z.Num("h") ?? 16838) / 20; }
        if (m != null) { double G(string a, double f) => m.Num(a) is { } q ? Math.Abs(q) / 20 : f; v.Mt = G("top", 72); v.Mb = G("bottom", 72); v.Ml = G("left", 90) + G("gutter", 0); v.Mr = G("right", 90); v.Hd = G("header", 42.55); v.Fd = G("footer", 49.6); }
        v.TitlePg = s.On("titlePg") == true; if (s?.Element(N + "cols") is { } cs) { v.Cols = Math.Clamp((int)(cs.Num("num") ?? 1), 1, 6); v.ColGap = (cs.Num("space") ?? 425) / 20; } v.Continuous = s?.Element(N + "type").Val() == "continuous"; v.PgStart = (int?)s?.Element(N + "pgNumType").Num("start"); v.PgFmt = s?.Element(N + "pgNumType").Val("fmt") ?? "decimal";
        if (s?.Element(N + "docGrid") is { } g && g.Val("type") is "lines" or "linesAndChars" or "snapToChars") v.Pitch = (g.Num("linePitch") ?? 0) / 20;
        var prev = d.Sects.LastOrDefault(); if (prev != null) { v.Head = prev.Head; v.Foot = prev.Foot; v.Head1 = prev.Head1; v.Foot1 = prev.Foot1; }
        var (op, or, og) = (part, rels, region); var body = rels; region = "head";
        foreach (var h in s?.Elements().Where(e => e.Name.LocalName is "headerReference" or "footerReference") ?? [])
        {
            if (!body.TryGetValue((string?)h.Attribute(W.R + "id") ?? "", out var r) || k.TryXml(r.Target)?.Root is not { } hr) continue;
            part = r.Target; rels = k.Rels(part); var b = Blocks(hr, null); var first = h.Val("type") == "first"; if (h.Val("type") == "even") continue;
            if (h.Name.LocalName == "headerReference") { if (first) v.Head1 = b; else v.Head = b; } else if (first) v.Foot1 = b; else v.Foot = b;
        }
        (part, rels, region) = (op, or, og); d.Sects.Add(v); sec++;
    }
    List<Block> Blocks(XElement e, Cell? cell)
    {
        var l = new List<Block>();
        foreach (var c in e.Elements())
        {
            if (c.Name == N + "p") { var p = ReadPara(c, cell, out var boxes); l.Add(p); l.AddRange(boxes); if (region == "body" && cell == null && c.Element(N + "pPr")?.Element(N + "sectPr") is { } s) EndSect(s); }
            else if (c.Name == N + "tbl") l.Add(ReadTable(c));
            else if (c.Name == N + "sdt") l.AddRange(Blocks(c.Element(N + "sdtContent") ?? c, cell));
            else if (c.Name.Namespace == N && c.Name.LocalName is "ins" or "customXml" or "moveTo" or "smartTag") l.AddRange(Blocks(c, cell));
        }
        return l;
    }

    /* ── 样式 ── */
    IEnumerable<XElement> Chain(string? id) { var l = new List<XElement>(); while (id != null && styles.TryGetValue(id, out var s) && !l.Contains(s)) { l.Add(s); id = s.Element(N + "basedOn").Val(); } l.Reverse(); return l; }
    void ApplyR(RunFmt f, XElement? r)
    {
        if (r == null) return;
        if (r.Element(N + "rFonts") is { } t)
        {
            string? Th(string a, string s) => t.Val(a) is { } q && theme.TryGetValue((q.StartsWith("major") ? "major" : "minor") + s, out var v) && v != "" ? v : null;
            f.Ea = Th("eastAsiaTheme", "e") ?? t.Val("eastAsia") ?? f.Ea; f.Latin = Th("asciiTheme", "l") ?? t.Val("ascii") ?? t.Val("hAnsi") ?? f.Latin;
        }
        f.Size = r.Element(N + "sz").Num() / 2 ?? f.Size; f.B = r.On("b") ?? f.B; f.I = r.On("i") ?? f.I; f.U = r.On("u") ?? f.U; f.Strike = r.On("strike") ?? f.Strike;
        if (r.Element(N + "color").Val() is { } c) f.Color = c == "auto" ? null : c;
        if (r.Element(N + "highlight").Val() is { } h) f.Shade = h switch { "yellow" => "FFFF00", "green" => "00FF00", "cyan" => "00FFFF", "magenta" => "FF00FF", "red" => "FF0000", "lightGray" => "D3D3D3", _ => null };
        if (r.Element(N + "vertAlign").Val() is { } v) f.Vert = v == "superscript" ? 1 : v == "subscript" ? 2 : 0;
    }
    static void ApplyP(ParaFmt f, XElement? p)
    {
        if (p == null) return;
        if (p.Element(N + "jc").Val() is { } j) f.Jc = j switch { "start" => "left", "end" => "right", "distribute" => "both", _ => j };
        if (p.Element(N + "ind") is { } i)
        {
            f.Left = (i.Num("left") ?? i.Num("start")) / 20 ?? f.Left; f.Right = (i.Num("right") ?? i.Num("end")) / 20 ?? f.Right;
            if (i.Num("hanging") is { } h) { f.First = -h / 20; f.FirstChars = double.NaN; } else if (i.Num("firstLine") is { } q) { f.First = q / 20; f.FirstChars = double.NaN; }
            f.LeftChars = i.Num("leftChars") ?? f.LeftChars; f.RightChars = i.Num("rightChars") ?? f.RightChars; if (i.Num("hangingChars") is { } hc) f.FirstChars = -hc; else f.FirstChars = i.Num("firstLineChars") ?? f.FirstChars;
        }
        if (p.Element(N + "spacing") is { } s)
        {
            if (s.Num("before") is { } b) { f.Before = b / 20; f.BeforeLines = double.NaN; } if (s.Num("after") is { } a) { f.After = a / 20; f.AfterLines = double.NaN; } f.BeforeLines = s.Num("beforeLines") ?? f.BeforeLines; f.AfterLines = s.Num("afterLines") ?? f.AfterLines;
            if (s.Num("line") is { } l) { f.LineRule = s.Val("lineRule") ?? "auto"; f.Line = f.LineRule == "auto" ? l / 240 : l / 20; }
        }
        f.KeepNext = p.On("keepNext") ?? f.KeepNext; f.PageBreakBefore = p.On("pageBreakBefore") ?? f.PageBreakBefore; f.SnapGrid = p.On("snapToGrid") ?? f.SnapGrid; f.ContextSp = p.On("contextualSpacing") ?? f.ContextSp;
        if (p.Element(N + "pBdr")?.Element(N + "bottom").Val() is { } bb) f.BottomBorder = bb is not ("nil" or "none");
        if (p.Element(N + "tabs") is { } tb) { f.Tabs = [.. f.Tabs]; foreach (var t in tb.Elements(N + "tab")) { var pos = (t.Num("pos") ?? 0) / 20; f.Tabs.RemoveAll(x => Math.Abs(x.Pos - pos) < .5); if (t.Val() != "clear") f.Tabs.Add((pos, t.Val() ?? "left", t.Val("leader") is "dot" or "middleDot" or "hyphen")); } f.Tabs.Sort((a, b) => a.Pos.CompareTo(b.Pos)); }
    }

    Para ReadPara(XElement e, Cell? cell, out List<Block> boxes)
    {
        var id = e.Annotation<W.Stamp>(); if (id == null) e.AddAnnotation(id = new(++pid)); else pid = Math.Max(pid, id.Id);
        var p = new Para { Id = id.Id, Sec = sec, Cell = cell, Region = region }; var pr = e.Element(N + "pPr"); boxes = [];
        var sid = pr?.Element(N + "pStyle").Val(); if (sid == null || !styles.ContainsKey(sid)) sid = defStyle; var chain = Chain(sid).ToList(); p.Style = chain.LastOrDefault()?.Element(N + "name").Val() ?? "";
        var rf = new RunFmt { Latin = "Times New Roman" }; ApplyR(rf, defR); ApplyP(p.P, defP); foreach (var s in chain) { ApplyR(rf, s.Element(N + "rPr")); ApplyP(p.P, s.Element(N + "pPr")); }
        var np = pr?.Element(N + "numPr") ?? chain.LastOrDefault(s => s.Element(N + "pPr")?.Element(N + "numPr") != null)?.Element(N + "pPr")!.Element(N + "numPr");
        if (np != null) Number(p, np, pr == null ? null : pr, chain, sid);
        ApplyP(p.P, pr);
        var ol = pr?.Element(N + "outlineLvl").Num() ?? chain.Select(s => s.Element(N + "pPr")?.Element(N + "outlineLvl").Num()).LastOrDefault(v => v != null); if (ol is >= 0 and < 9) p.Outline = (int)ol + 1;

        var sb = new StringBuilder(); var atoms = W.Atoms(e).ToLookup(a => a.Run); var cache = new Dictionary<XElement, RunFmt>(); int fld = 0; string instr = "";
        RunFmt Fmt(XElement r)
        {
            if (cache.TryGetValue(r, out var f)) return f; f = rf with { }; var q = r.Name == W.M + "r" ? r.Element(N + "rPr") : r.Element(N + "rPr");
            foreach (var s in Chain(q?.Element(N + "rStyle").Val())) ApplyR(f, s.Element(N + "rPr")); ApplyR(f, q); if (r.Name == W.M + "r") { f.I = true; f.Latin = "Cambria Math"; } return cache[r] = f;
        }
        void Walk(XElement x)
        {
            foreach (var c in x.Elements())
            {
                var n = c.Name.LocalName;
                if (c.Name == N + "r" || c.Name == W.M + "r") Text(c);
                else if (n == "commentRangeStart") cStart[c.Val("id") ?? ""] = (p.Id, sb.Length);
                else if (n == "commentRangeEnd") { if (cStart.TryGetValue(c.Val("id") ?? "", out var s)) cRange[c.Val("id") ?? ""] = (s.P, s.S, s.P == p.Id ? sb.Length : s.S + 1); }
                else if (n == "fldSimple" && (c.Val("instr") ?? "").Trim().Split(' ')[0] is "PAGE" or "NUMPAGES" or "SECTIONPAGES") { var r = c.Elements(N + "r").FirstOrDefault(); d.HasPageField |= c.Val("instr")!.Contains("PAGE"); p.Runs.Add(new() { Text = "1", F = r == null ? rf : Fmt(r), Field = c.Val("instr")!.Trim().Split(' ')[0] }); }
                else if (n is "ins" or "del" or "moveFrom" or "moveTo")
                {
                    int at = sb.Length; Walk(c); var t = string.Concat(c.Descendants().Where(q => q.Name == N + "t" || q.Name == N + "delText").Select(q => q.Value));
                    if (t.Length > 0 && region != "head") d.Revs.Add(new(n switch { "ins" => "插入", "del" => "删除", "moveFrom" => "移走", _ => "移入" }, t, p.Id, at, c.Val("author") ?? ""));
                }
                else if (c.Name.Namespace == W.M || c.Name.Namespace == N && n is "hyperlink" or "smartTag" or "sdt" or "sdtContent" or "fldSimple" or "customXml" or "dir" or "bdo") Walk(c);
            }
        }
        var bx = boxes;
        void Text(XElement r)
        {
            var f = Fmt(r); int k0 = 0; var a = atoms[r].ToList();
            if (r.Name == W.M + "r") { foreach (var m in a) { p.Runs.Add(new() { Text = m.Text, F = f, Start = sb.Length }); sb.Append(m.Text); } return; }
            foreach (var c in r.Elements())
            {
                if (c.Name == N + "rPr") { k0++; continue; }
                var at = a.First(q => q.Node == c); var n = c.Name.LocalName;
                switch (n)
                {
                    case "fldChar": var ft = c.Val("fldCharType"); if (ft == "begin") { fld = 1; instr = ""; } else if (ft == "separate") { fld = 2; } else { if (fld == 1) PageField(f); fld = 0; } if (ft == "separate" && Fld(instr) != null) { PageField(f); fld = 3; } continue;
                    case "instrText": instr += c.Value; continue;
                    case "br" when c.Val("type") == "page": p.Runs.Add(new() { Break = 1, F = f }); continue;
                    case "lastRenderedPageBreak": p.Runs.Add(new() { Break = 2, F = f }); continue;
                    case "footnoteReference" or "endnoteReference": var nid = (int)(c.Num("id") ?? 0) + (n[0] == 'e' ? 100000 : 0); noteNo++; p.Runs.Add(new() { Text = noteNo.ToString(), F = f with { Vert = 1 }, Note = nid.ToString() }); continue;
                    case "drawing" or "pict" or "object" or "AlternateContent": Drawing(c, p, f, bx); continue;
                }
                if (fld == 3 || at.Text.Length == 0) continue;
                if (at.S == W.St.Hidden) { d.Hidden.Add((p.Id, sb.Length, at.Text)); continue; }
                var run = new Run { Text = at.Text, F = at.S == W.St.Del ? f with { Rev = 2 } : at.S == W.St.Ins ? f with { Rev = 1 } : f }; if (at.Counts) { run.Start = sb.Length; sb.Append(at.Text); } p.Runs.Add(run);
            }
        }
        string? Fld(string s) => s.Trim().Split(' ', '\\')[0].ToUpperInvariant() is "PAGE" or "NUMPAGES" or "SECTIONPAGES" ? s.Trim().Split(' ', '\\')[0].ToUpperInvariant() : null;
        void PageField(RunFmt f) { if (Fld(instr) is { } q) { d.HasPageField |= q == "PAGE"; p.Runs.Add(new() { Text = "1", F = f, Field = q }); } }
        d.Paras.Add(p); Walk(e); p.Text = sb.ToString();
        if (p.Runs.Count == 0) { ApplyR(rf, pr?.Element(N + "rPr")); p.Runs.Add(new() { F = rf }); }
        if (pr?.Element(N + "rPr") is { } mr && region == "body" && (mr.Element(N + "del") ?? mr.Element(N + "ins")) is { } mk && p.Text.Length == 0 && !d.Revs.Any(v => v.Para == p.Id)) d.Revs.Add(new(mk.Name.LocalName == "del" ? "删除" : "插入", "（段落标记）", p.Id, 0, mk.Val("author") ?? ""));
        return p;
    }
    int noteNo;
    void Drawing(XElement c, Para p, RunFmt f, List<Block> boxes)
    {
        if (c.Name.LocalName == "AlternateContent") c = c.Element(W.Mc + "Choice") ?? c;
        foreach (var tb in c.Descendants(N + "txbxContent").Where(t => !t.Ancestors(W.Mc + "Fallback").Any(a => a.Ancestors().Contains(c))))
        { var o = region; region = region == "body" ? "box" : region; boxes.AddRange(Blocks(tb, null)); region = o; }
        if (c.Descendants(N + "txbxContent").Any()) return;
        var rid = c.Descendants(W.A + "blip").Select(b => (string?)b.Attribute(W.R + "embed")).FirstOrDefault() ?? c.Descendants(W.V + "imagedata").Select(b => (string?)b.Attribute(W.R + "id")).FirstOrDefault();
        if (rid == null || !rels.TryGetValue(rid, out var r) || r.Ext || k.Bytes(r.Target) is not { } img) { if (c.Descendants(N + "object").Any() || c.Name == N + "object" || c.Descendants().Any(x => x.Name.LocalName == "chart")) objects++; return; }
        double w = 200, h = 120; if (c.Descendants(W.Wp + "extent").FirstOrDefault() is { } ex) { w = (double)ex.Attribute("cx")! / 12700; h = (double)ex.Attribute("cy")! / 12700; }
        else if ((string?)c.Descendants(W.V + "shape").FirstOrDefault()?.Attribute("style") is { } st) foreach (var s in st.Split(';')) { var q = s.Split(':'); if (q.Length == 2 && q[1].EndsWith("pt") && double.TryParse(q[1][..^2], out var v)) { if (q[0].Trim() == "width") w = v; else if (q[0].Trim() == "height") h = v; } }
        if (region != "head") d.Images++; p.Runs.Add(new() { Img = img, ImgW = w, ImgH = h, F = f });
    }
    int objects;

    /* ── 自动编号 ── */
    void Number(Para p, XElement np, XElement? own, List<XElement> chain, string? sid)
    {
        var id = np.Element(N + "numId").Val() ?? chain.Select(s => s.Element(N + "pPr")?.Element(N + "numPr")?.Element(N + "numId").Val()).LastOrDefault(v => v != null); if (id is null or "0" || !nums.TryGetValue(id, out var nm) || !abs.TryGetValue(nm.Abs, out var lv)) return;
        int l = (int)(np.Element(N + "ilvl").Num() ?? lv.FirstOrDefault(x => x.Value.Element(N + "pStyle").Val() == sid).Key); if (!lv.TryGetValue(l, out var def)) return;
        var c = counters.TryGetValue(nm.Abs, out var q) ? q : counters[nm.Abs] = Enumerable.Repeat(-1, 10).ToArray();
        int St(int i) => nm.Start.TryGetValue(i, out var s) ? s : (int)(lv.GetValueOrDefault(i)?.Element(N + "start").Num() ?? 1);
        var key = id + ":" + l; if (nm.Start.ContainsKey(l) && seen.Add(key)) c[l] = -1;
        c[l] = c[l] < 0 ? St(l) : c[l] + 1; for (int i = l + 1; i < 10; i++) c[i] = -1; for (int i = 0; i < l; i++) if (c[i] < 0) c[i] = St(i);
        var fmt = def.Element(N + "numFmt").Val() ?? "decimal"; var txt = def.Element(N + "lvlText").Val() ?? ""; ApplyP(p.P, def.Element(N + "pPr"));
        if (fmt == "bullet") p.Label = txt.Length > 0 && txt[0] is >= '\uF000' and <= '\uF0FF' ? (txt[0] & 0xFF) switch { 0x6C => "●", 0x6E => "■", 0xD8 => "➢", 0xFC => "✓", 0x75 => "◆", _ => "•" } : txt;
        else { for (int i = 0; i <= l; i++) txt = txt.Replace("%" + (i + 1), Cn.Format(c[i], lv.TryGetValue(i, out var q2) && def.On("isLgl") != true ? q2.Element(N + "numFmt").Val() ?? "decimal" : "decimal")); p.Label = txt; }
        p.LabelTab = def.Element(N + "suff").Val() is null or "tab";
    }
    readonly HashSet<string> seen = [];

    /* ── 表格 ── */
    static double Bw(XElement? b, double inherit) => b == null ? inherit : b.Val() is "nil" or "none" ? 0 : Math.Max(.6, (b.Num("sz") ?? 4) / 8 * 96 / 72);
    Table ReadTable(XElement e)
    {
        var mk = e.Annotation<TblId>(); if (mk == null) e.AddAnnotation(mk = new(++tid)); else tid = Math.Max(tid, mk.Id);
        var t = new Table { Id = mk.Id, Sec = sec }; if (region == "body") d.Tables.Add(t); var pr = e.Element(N + "tblPr");
        var bd = Chain(pr?.Element(N + "tblStyle").Val()).Select(s => s.Element(N + "tblPr")?.Element(N + "tblBorders")).Append(pr?.Element(N + "tblBorders")).Where(x => x != null).ToList();
        double G(string n) { double v = 0; foreach (var b in bd) v = Bw(b!.Element(N + n), v); return v; }
        double top = G("top"), left = G("left"), bottom = G("bottom"), right = G("right"), ih = G("insideH"), iv = G("insideV"); t.Jc = pr?.Element(N + "jc").Val() ?? "left"; t.Indent = (pr?.Element(N + "tblInd").Num("w") ?? 0) / 20;
        foreach (var m in Chain(pr?.Element(N + "tblStyle").Val()).Select(s => s.Element(N + "tblPr")?.Element(N + "tblCellMar")).Append(pr?.Element(N + "tblCellMar"))) t.Pad = Mar(m, t.Pad);
        t.Grid = (e.Element(N + "tblGrid")?.Elements(N + "gridCol").Select(g => (g.Num("w") ?? 0) / 20) ?? []).ToArray(); int ri = 0; var trs = Rows(e).ToList();
        foreach (var tr in trs)
        {
            var tp = tr.Element(N + "trPr"); var r = new Row { Table = t, Index = ri, Header = tp.On("tblHeader") == true, CantSplit = tp.On("cantSplit") == true, H = (tp?.Element(N + "trHeight").Num() ?? 0) / 20, Exact = tp?.Element(N + "trHeight").Val("hRule") == "exact" }; t.Rows.Add(r); int col = (int)(tp?.Element(N + "gridBefore").Num() ?? 0);
            foreach (var tc in Cells(tr))
            {
                var cp = tc.Element(N + "tcPr"); var c = new Cell { Row = r, Col = col, ColSpan = Math.Max(1, (int)(cp?.Element(N + "gridSpan").Num() ?? 1)) }; r.Cells.Add(c);
                var vm = cp?.Element(N + "vMerge"); if (vm != null && vm.Val() != "restart") { c.Merged = true; for (int i = ri - 1; i >= 0; i--) if (t.At(i, col) is { } up && !up.Merged) { up.RowSpan = ri - i + 1; break; } }
                c.Shade = cp?.Element(N + "shd").Val("fill") is { } sh and not "auto" ? sh : null; c.VAlign = cp?.Element(N + "vAlign").Val() ?? "top"; if (cp?.Element(N + "tcMar") is { } tm) c.Pad = Mar(tm, t.Pad);
                var cb = cp?.Element(N + "tcBorders"); int cc = col + c.ColSpan; bool lastC = tc == Cells(tr).Last(), lastR = ri == trs.Count - 1;
                c.Bd = [Bw(cb?.Element(N + "top"), ri == 0 ? top : ih), Bw(cb?.Element(N + "right"), lastC ? right : iv), Bw(cb?.Element(N + "bottom"), lastR ? bottom : ih), Bw(cb?.Element(N + "left"), col == 0 ? left : iv)];
                c.Blocks = Blocks(tc, c); if (t.Grid.Length < cc) t.Grid = [.. t.Grid, .. Enumerable.Repeat((cp?.Element(N + "tcW").Num("w") ?? 1200) / 20 / c.ColSpan, cc - t.Grid.Length)]; col = cc;
            }
            ri++;
        }
        return t;
    }
    static double[] Mar(XElement? m, double[] d) { if (m == null) return d; double G(double f, params string[] n) => n.Select(x => m.Element(N + x).Num("w")).FirstOrDefault(v => v != null) / 20 ?? f; return [G(d[0], "top"), G(d[1], "right", "end"), G(d[2], "bottom"), G(d[3], "left", "start")]; }
    public sealed record TblId(int Id);
    static IEnumerable<XElement> Rows(XElement t) => t.Elements().SelectMany(e => e.Name == N + "tr" ? [e] : e.Name == N + "sdt" ? Rows(e.Element(N + "sdtContent")!) : e.Name == N + "customXml" || e.Name == N + "ins" ? Rows(e) : Enumerable.Empty<XElement>());
    static IEnumerable<XElement> Cells(XElement t) => t.Elements().SelectMany(e => e.Name == N + "tc" ? [e] : e.Name == N + "sdt" ? Cells(e.Element(N + "sdtContent")!) : e.Name == N + "customXml" ? Cells(e) : Enumerable.Empty<XElement>());

    /* ── 修复时按编号找回元素（编号在读取时写入） ── */
    public static XElement? Find(Pkg k, int para) { foreach (var n in k.Names.Where(W.IsStory)) if (k.TryXml(n)?.Descendants(N + "p").FirstOrDefault(p => p.Annotation<W.Stamp>()?.Id == para) is { } e) { k.Edit(n); return e; } return null; }
    public static XElement? FindTable(Pkg k, int id) => k.Edit("word/document.xml")?.Descendants(N + "tbl").FirstOrDefault(t => t.Annotation<TblId>()?.Id == id);
}

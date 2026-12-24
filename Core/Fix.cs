using System.Xml.Linq;
namespace Proof.Core;

/// <summary>对 Word 文件的具体改动。只改格式与属性，或删除经用户确认的内容。</summary>
public static class Fix
{
    static readonly XNamespace N = W.N;
    static IEnumerable<XElement> LiveRuns(XElement p) => W.Atoms(p).Where(a => a.Counts && a.Text.Length > 0 && a.Run.Name == N + "r").Select(a => a.Run).Distinct();
    static void Each(Pkg k, IEnumerable<Loc> l, Action<XElement> rpr) { foreach (var x in l) if (DocxReader.Find(k, x.Para) is { } p) foreach (var r in x.End > x.Start ? W.Isolate(p, x.Start, x.End) : LiveRuns(p).ToList()) rpr(r.PrOf("rPr")); }
    public static void Font(Pkg k, IEnumerable<Loc> l, string ea) => Each(k, l, r => { var f = r.Prop("rFonts"); f.SetAttributeValue(N + "eastAsia", ea); f.Attribute(N + "eastAsiaTheme")?.Remove(); });
    public static void Size(Pkg k, IEnumerable<Loc> l, double pt) => Each(k, l, r => { if (r.Element(N + "vertAlign") != null) return; r.Prop("sz").SetAttributeValue(N + "val", pt * 2); r.Prop("szCs").SetAttributeValue(N + "val", pt * 2); });
    public static void Italic(Pkg k, IEnumerable<Loc> l) => Each(k, l, r => { r.Prop("i").Attribute(N + "val")?.Remove(); r.Prop("iCs").Attribute(N + "val")?.Remove(); });
    static void PPr(Pkg k, IEnumerable<int> l, Action<XElement> f) { foreach (var i in l) if (DocxReader.Find(k, i) is { } p) f(p.PrOf("pPr")); }
    public static void Line(Pkg k, IEnumerable<int> l, double v, string rule) => PPr(k, l, p => { var s = p.Prop("spacing"); s.SetAttributeValue(N + "line", Math.Round(rule == "auto" ? v * 240 : v * 20)); s.SetAttributeValue(N + "lineRule", rule); });
    public static void Spacing(Pkg k, IEnumerable<int> l, ParaFmt like) => PPr(k, l, p =>
    {
        var s = p.Prop("spacing"); foreach (var a in new[] { "beforeLines", "afterLines", "beforeAutospacing", "afterAutospacing" }) s.Attribute(N + a)?.Remove(); s.SetAttributeValue(N + "before", Math.Round(like.Before * 20)); s.SetAttributeValue(N + "after", Math.Round(like.After * 20));
        s.SetAttributeValue(N + "beforeLines", double.IsNaN(like.BeforeLines) ? null : like.BeforeLines); s.SetAttributeValue(N + "afterLines", double.IsNaN(like.AfterLines) ? null : like.AfterLines);
    });
    public static void Margin(Pkg k, double t, double r, double b, double l)
    {
        foreach (var s in k.Edit("word/document.xml")!.Descendants(N + "sectPr")) { var z = s.Element(N + "pgSz"); if (z.Num("w") > z.Num("h")) continue; var m = s.Element(N + "pgMar"); if (m == null) { m = new XElement(N + "pgMar", new XAttribute(N + "header", 851), new XAttribute(N + "footer", 992), new XAttribute(N + "gutter", 0)); if (z != null) z.AddAfterSelf(m); else s.Add(m); } void S(string n, double cm) => m.SetAttributeValue(N + n, Math.Round(cm / 2.54 * 1440)); S("top", t); S("right", r); S("bottom", b); S("left", l); }
    }
    public static void TableHead(Pkg k, int id)
    {
        var tr = DocxReader.FindTable(k, id)?.Descendants(N + "tr").FirstOrDefault(); if (tr == null) return; var p = tr.Element(N + "trPr"); if (p == null) { p = new XElement(N + "trPr"); var ex = tr.Element(N + "tblPrEx"); if (ex != null) ex.AddAfterSelf(p); else tr.AddFirst(p); }
        if (p.Element(N + "tblHeader") is { } h) h.Attribute(N + "val")?.Remove(); else p.Add(new XElement(N + "tblHeader"));
    }
    public static void AcceptAll(Pkg k) { foreach (var n in k.Names.Where(W.IsStory).ToList()) if (k.TryXml(n) != null) W.AcceptAll(k.Edit(n)!.Root!); }
    /// <summary>删除文字；整段删空时连同段落一起移除</summary>
    public static void Cut(Pkg k, Doc d, IEnumerable<Loc> l)
    {
        foreach (var x in l.OrderByDescending(x => x.Para).ThenByDescending(x => x.Start))
        {
            if (DocxReader.Find(k, x.Para) is not { } p) continue; var shift = d.Cuts.Where(c => c.Para == x.Para && c.Start < x.Start).Sum(c => c.Len); foreach (var r in W.Isolate(p, x.Start - shift, x.End - shift)) r.Remove(); d.Cuts.Add((x.Para, x.Start, x.End - x.Start));
            if (!W.Atoms(p).Any(a => a.Text.Trim().Length > 0 || a.Node.Name.LocalName is "drawing" or "pict" or "object" or "br") && p.Element(N + "pPr")?.Element(N + "sectPr") == null && p.Parent!.Elements(N + "p").Count() > 1) p.Remove();
        }
    }
    public static void DropHidden(Pkg k) { foreach (var n in k.Names.Where(W.IsStory).ToList()) if (k.TryXml(n)?.Descendants(N + "vanish").Any() == true) foreach (var r in k.Edit(n)!.Descendants(N + "r").Where(r => r.Element(N + "rPr").On("vanish") == true && r.Element(N + "t") != null).ToList()) r.Remove(); }
}

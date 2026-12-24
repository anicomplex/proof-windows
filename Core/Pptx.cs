using System.Globalization;
using System.Xml.Linq;
namespace Proof.Core;

/// <summary>读取 .pptx：按形状位置取出文字、表格与图片，供检查与示意预览</summary>
public static class Pptx
{
    static readonly XNamespace P = "http://schemas.openxmlformats.org/presentationml/2006/main", A = W.A;
    static double N(XElement? e, string a) => double.TryParse((string?)e?.Attribute(a), NumberStyles.Any, CultureInfo.InvariantCulture, out var v) ? v / 12700 : 0;
    public static Doc Read(Pkg k)
    {
        var d = new Doc { Kind = Kind.Pptx, Props = k.Props() }; var pr = k.TryXml("ppt/presentation.xml")?.Root ?? throw new BadFileException("演示文稿结构已损坏，无法读取", "请用原软件打开并另存一份后再检查。"); var rels = k.Rels("ppt/presentation.xml"); var sz = pr.Element(P + "sldSz"); d.Sects.Add(new() { W = N(sz, "cx") is > 0 and var w ? w : 960, H = N(sz, "cy") is > 0 and var h ? h : 540 }); int pid = 0, tid = 0, no = 0;
        foreach (var id in pr.Element(P + "sldIdLst")?.Elements(P + "sldId") ?? [])
        {
            no++; if (!rels.TryGetValue((string?)id.Attribute(W.R + "id") ?? "", out var r)) continue; var x = k.TryXml(r.Target)?.Root; if (x == null) { d.Skipped.Add(new($"第 {no} 张幻灯片", "文件结构损坏，未能读取")); d.Slides.Add(new()); continue; }
            var sr = k.Rels(r.Target); var lp = sr.Values.FirstOrDefault(q => q.Type == "slideLayout").Target; var lay = lp == null ? null : k.TryXml(lp)?.Root; var mp = lp == null ? null : k.Rels(lp).Values.FirstOrDefault(q => q.Type == "slideMaster").Target; var mas = mp == null ? null : k.TryXml(mp)?.Root;
            var s = new Slide { Hidden = (string?)x.Attribute("show") == "0", Bg = Rgb(x.Descendants(P + "bg").FirstOrDefault()) }; d.Slides.Add(s); if (s.Hidden) d.Sheets.Add(($"第 {no} 张幻灯片", true));
            foreach (var l in sr.Values.Where(q => q.Ext)) d.Links.Add((l.Target, -1, "")); string title = $"第 {no} 张";
            XElement? Ph(XElement? root, XElement sp) { var ph = sp.Descendants(P + "ph").FirstOrDefault(); if (ph == null || root == null) return null; var ty = (string?)ph.Attribute("type") ?? "body"; var ix = (string?)ph.Attribute("idx"); var l = root.Descendants(P + "sp").Where(q => q.Descendants(P + "ph").Any()).ToList(); return l.FirstOrDefault(q => ix != null && (string?)q.Descendants(P + "ph").First().Attribute("idx") == ix) ?? l.FirstOrDefault(q => ((string?)q.Descendants(P + "ph").First().Attribute("type") ?? "body") is var t && (t == ty || t == "title" && ty == "ctrTitle")); }
            void Walk(XElement tree, double ox, double oy, double kx, double ky)
            {
                foreach (var e in tree.Elements())
                {
                    var n = e.Name.LocalName; if (n == "AlternateContent") { if (e.Element(W.Mc + "Choice") is { } ch) Walk(ch, ox, oy, kx, ky); continue; }
                    if (n == "grpSp") { var g = e.Element(P + "grpSpPr")?.Element(A + "xfrm"); double gx = N(g?.Element(A + "off"), "x"), gy = N(g?.Element(A + "off"), "y"), cx = N(g?.Element(A + "chOff"), "x"), cy = N(g?.Element(A + "chOff"), "y"), gw = N(g?.Element(A + "ext"), "cx"), gh = N(g?.Element(A + "ext"), "cy"), cw = N(g?.Element(A + "chExt"), "cx"), chh = N(g?.Element(A + "chExt"), "cy"); double sx = cw > 0 ? gw / cw : 1, sy = chh > 0 ? gh / chh : 1; Walk(e, ox + (gx - cx * sx) * kx, oy + (gy - cy * sy) * ky, kx * sx, ky * sy); continue; }
                    if (n is not ("sp" or "pic" or "graphicFrame")) continue; var l1 = Ph(lay, e); var l2 = Ph(mas, l1 ?? e) ?? Ph(mas, e);
                    var xf = e.Descendants().FirstOrDefault(q => q.Name.LocalName == "xfrm" && q.Element(A + "off") != null) ?? l1?.Descendants(A + "xfrm").FirstOrDefault() ?? l2?.Descendants(A + "xfrm").FirstOrDefault(); var sh = new Shape { X = ox + N(xf?.Element(A + "off"), "x") * kx, Y = oy + N(xf?.Element(A + "off"), "y") * ky, W = N(xf?.Element(A + "ext"), "cx") * kx, H = N(xf?.Element(A + "ext"), "cy") * ky }; if (sh.W < 2) sh.W = 300;
                    if (n == "pic") { var rid = (string?)e.Descendants(A + "blip").FirstOrDefault()?.Attribute(W.R + "embed"); if (rid != null && sr.TryGetValue(rid, out var ir)) sh.Img = k.Bytes(ir.Target); d.Images++; s.Shapes.Add(sh); continue; }
                    if (n == "graphicFrame")
                    {
                        var t = e.Descendants(A + "tbl").FirstOrDefault(); if (t == null) { if (e.Descendants().Any(q => q.Name.LocalName == "chart")) d.Skipped.Add(new($"第 {no} 张幻灯片中的图表", "未检查图表内的数据")); continue; } var tb = new Table { Id = ++tid, Section = title, Sec = 0, Grid = t.Element(A + "tblGrid")!.Elements(A + "gridCol").Select(g => N(g, "w")).ToArray() }; int ri = 0;
                        foreach (var tr in t.Elements(A + "tr")) { var row = new Row { Table = tb, Index = ri++, H = N(tr, "h") }; tb.Rows.Add(row); int c = 0; foreach (var tc in tr.Elements(A + "tc")) { int gs = (int?)tc.Attribute("gridSpan") ?? 1; if ((string?)tc.Attribute("hMerge") is "1" or "true") { c++; continue; } var ce = new Cell { Row = row, Col = c, ColSpan = gs, RowSpan = (int?)tc.Attribute("rowSpan") ?? 1, Merged = (string?)tc.Attribute("vMerge") is "1" or "true", Shade = Rgb(tc.Element(A + "tcPr")) }; foreach (var q in tc.Element(A + "txBody")?.Elements(A + "p") ?? []) ce.Blocks.Add(Pa(q, ce, 14, null, null, null, "n")); row.Cells.Add(ce); c++; } }
                        d.Tables.Add(tb); sh.Blocks.Add(tb); s.Shapes.Add(sh); continue;
                    }
                    var body = e.Element(P + "txBody"); sh.Fill = Rgb(e.Element(P + "spPr")); var ty = (string?)e.Descendants(P + "ph").FirstOrDefault()?.Attribute("type"); bool isT = ty is "title" or "ctrTitle"; if (ty is "sldNum" or "ftr" or "dt") continue; sh.VAlign = (string?)(body?.Element(A + "bodyPr")?.Attribute("anchor") ?? l1?.Descendants(A + "bodyPr").FirstOrDefault()?.Attribute("anchor")) switch { "ctr" => "center", "b" => "bottom", _ => "top" };
                    var ls = new[] { mas?.Element(P + "txStyles")?.Element(P + (isT ? "titleStyle" : ty == null ? "otherStyle" : "bodyStyle")), l2?.Element(P + "txBody")?.Element(A + "lstStyle"), l1?.Element(P + "txBody")?.Element(A + "lstStyle"), body?.Element(A + "lstStyle") };
                    foreach (var q in body?.Elements(A + "p") ?? []) sh.Blocks.Add(Pa(q, null, isT ? 40 : 18, ls[0], ls[1], ls, isT ? "t" : ty == null ? "n" : "b")); if (isT && sh.Blocks.OfType<Para>().Select(q => q.Text).FirstOrDefault(q => q != "") is { } tt) title = Cn.Clip(tt, 12); if (sh.Blocks.Count > 0 || sh.Fill != null) s.Shapes.Add(sh);
                }
            }
            int first = d.Paras.Count; Walk(x.Element(P + "cSld")!.Element(P + "spTree")!, 0, 0, 1, 1); for (int i = first; i < d.Paras.Count; i++) d.Paras[i].Section = title;
            foreach (var c in sr.Values.Where(q => q.Type.StartsWith("comment"))) foreach (var cm in k.TryXml(c.Target)?.Root?.Elements() ?? []) d.Comments.Add(new(d.Comments.Count.ToString(), "", string.Concat(cm.Descendants().Where(t => t.Name.LocalName is "text" or "t").Select(t => t.Value)), first < d.Paras.Count ? d.Paras[first].Id : -1, 0, 0));
            Para Pa(XElement e, Cell? c, double def, XElement? _, XElement? __, XElement?[]? ls, string kind)
            {
                var p = new Para { Id = ++pid, Cell = c, Sheet = no - 1 }; var pp = e.Element(A + "pPr"); int lv = (int?)pp?.Attribute("lvl") ?? 0; var lps = (ls ?? []).Select(q => q?.Element(A + $"lvl{lv + 1}pPr")).Append(pp).ToList(); double size = def; bool b = false; string? col = null, jc = null; bool bu = false; double ind = 0, left = 0;
                foreach (var l in lps) { if (l == null) continue; var q = l.Element(A + "defRPr"); size = (double?)q?.Attribute("sz") / 100 ?? size; b = (string?)q?.Attribute("b") is { } bv ? bv is "1" or "true" : b; col = Rgb(q) ?? col; jc = (string?)l.Attribute("algn") ?? jc; if (l.Element(A + "buNone") != null) bu = false; if (l.Element(A + "buChar") != null) bu = true; if (l.Attribute("marL") != null) left = N(l, "marL"); if (l.Attribute("indent") != null) ind = N(l, "indent"); }
                p.P.Jc = jc switch { "ctr" => "center", "r" => "right", "just" => "both", _ => "left" }; if (bu) { p.Label = "•"; p.P.Left = left; p.P.First = ind; } p.P.Before = 2; var t = "";
                foreach (var r in e.Elements()) { var n = r.Name.LocalName; if (n == "br") { p.Runs.Add(new() { Text = "\n", Start = t.Length, F = new() { Size = size } }); t += "\n"; continue; } if (n is not ("r" or "fld")) continue; var rp = r.Element(A + "rPr"); var v = r.Element(A + "t")?.Value ?? ""; if (v == "") continue; p.Runs.Add(new() { Text = v, Start = t.Length, F = new() { Ea = (string?)rp?.Element(A + "ea")?.Attribute("typeface") is { } f && !f.StartsWith('+') ? f : "微软雅黑", Latin = (string?)rp?.Element(A + "latin")?.Attribute("typeface") is { } f2 && !f2.StartsWith('+') ? f2 : "Microsoft YaHei", Size = (double?)rp?.Attribute("sz") / 100 ?? size, B = (string?)rp?.Attribute("b") is { } bq ? bq is "1" or "true" : b, I = (string?)rp?.Attribute("i") is "1" or "true", U = (string?)rp?.Attribute("u") is { } u && u != "none", Color = Rgb(rp) ?? col } }); t += v; }
                p.Text = t; if (p.Runs.Count == 0) p.Runs.Add(new() { F = new() { Size = size } }); if (kind == "t" && t != "") p.Outline = 1; d.Paras.Add(p); return p;
            }
        }
        return d;
    }
    static string? Rgb(XElement? e) => (string?)e?.Element(A + "solidFill")?.Element(A + "srgbClr")?.Attribute("val") ?? (string?)e?.Element(P + "bgPr")?.Element(A + "solidFill")?.Element(A + "srgbClr")?.Attribute("val");
}

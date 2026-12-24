using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Text;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
namespace Proof.Layout;

/// <summary>把排好的页面写成 PDF：文字嵌入字体子集，可以选中、复制和搜索</summary>
public static class PdfOut
{
    sealed class Font { public GlyphTypeface G = null!; public int Id; public string Name = ""; public SortedDictionary<ushort, string> Used = []; public bool Outline; }
    static string N(double v) => Math.Round(v, 3).ToString("0.###", CultureInfo.InvariantCulture);
    public static byte[] Write(IReadOnlyList<PageL> pages, string title)
    {
        var ms = new MemoryStream(); var off = new List<long> { 0 }; void Raw(string s) => ms.Write(Encoding.Latin1.GetBytes(s)); Raw("%PDF-1.7\n%\u00E2\u00E3\u00CF\u00D3\n"); int New() { off.Add(0); return off.Count - 1; } void Obj(int id, string s) { off[id] = ms.Position; Raw($"{id} 0 obj\n{s}\nendobj\n"); }
        void Stream(int id, byte[] b, string dict = "") { var z = new MemoryStream(); using (var c = new ZLibStream(z, CompressionLevel.Optimal, true)) c.Write(b); off[id] = ms.Position; Raw($"{id} 0 obj\n<<{dict}/Filter/FlateDecode/Length {z.Length}>>\nstream\n"); z.WriteTo(ms); Raw("\nendstream\nendobj\n"); }
        int cat = New(), tree = New(), info = New(); var fonts = new Dictionary<(Uri, StyleSimulations), Font>(); var imgs = new Dictionary<ImageSource, (int Id, string Name)>(); var alphas = new Dictionary<double, string>(); var kids = new List<int>(); int res = New();
        foreach (var p in pages)
        {
            var s = new StringBuilder($"1 0 0 -1 0 {N(p.H)} cm\n"); if (p.Art != null) Walk(p.Art); int c = New(), pg = New(); Stream(c, Encoding.Latin1.GetBytes(s.ToString())); Obj(pg, $"<</Type/Page/Parent {tree} 0 R/MediaBox[0 0 {N(p.W)} {N(p.H)}]/Resources {res} 0 R/Contents {c} 0 R>>"); kids.Add(pg);
            void Fill(Brush b, bool stroke) { var q = (b as SolidColorBrush)?.Color ?? Colors.Gray; double a = q.A / 255.0 * b.Opacity; s.Append($"{N(q.R / 255.0)} {N(q.G / 255.0)} {N(q.B / 255.0)} {(stroke ? "RG" : "rg")}\n"); if (!alphas.TryGetValue(a, out var g)) alphas[a] = g = "G" + alphas.Count; s.Append($"/{g} gs\n"); }
            void Path(Geometry g)
            {
                if (g is RectangleGeometry { RadiusX: 0 } r && r.Transform.Value.IsIdentity) { s.Append($"{N(r.Rect.X)} {N(r.Rect.Y)} {N(r.Rect.Width)} {N(r.Rect.Height)} re\n"); return; } var pa = PathGeometry.CreateFromGeometry(g); if (pa.Figures.Any(f => f.Segments.Any(q => q is ArcSegment or QuadraticBezierSegment or PolyQuadraticBezierSegment))) pa = g.GetFlattenedPathGeometry(.02, ToleranceType.Absolute); string P(Point q) => $"{N(q.X)} {N(q.Y)} ";
                foreach (var f in pa.Figures) { s.Append(P(f.StartPoint) + "m\n"); foreach (var q in f.Segments) switch (q) { case LineSegment l: s.Append(P(l.Point) + "l\n"); break; case PolyLineSegment l: foreach (var z in l.Points) s.Append(P(z) + "l\n"); break; case BezierSegment b: s.Append(P(b.Point1) + P(b.Point2) + P(b.Point3) + "c\n"); break; case PolyBezierSegment b: for (int i = 0; i + 2 < b.Points.Count; i += 3) s.Append(P(b.Points[i]) + P(b.Points[i + 1]) + P(b.Points[i + 2]) + "c\n"); break; } if (f.IsClosed) s.Append("h\n"); }
            }
            void Walk(Drawing d)
            {
                switch (d)
                {
                    case DrawingGroup g: bool q = g.Transform is { Value.IsIdentity: false } || g.ClipGeometry != null; if (q) s.Append("q\n"); if (g.Transform is { Value: { IsIdentity: false } m }) s.Append($"{N(m.M11)} {N(m.M12)} {N(m.M21)} {N(m.M22)} {N(m.OffsetX)} {N(m.OffsetY)} cm\n"); if (g.ClipGeometry != null) { Path(g.ClipGeometry); s.Append("W n\n"); } foreach (var c in g.Children) Walk(c); if (q) s.Append("Q\n"); break;
                    case GeometryDrawing g: if (g.Geometry == null) break; if (g.Brush != null) Fill(g.Brush, false); if (g.Pen != null) { Fill(g.Pen.Brush, true); s.Append($"{N(g.Pen.Thickness)} w {(g.Pen.StartLineCap == PenLineCap.Round ? 1 : 0)} J {(g.Pen.LineJoin == PenLineJoin.Round ? 1 : 0)} j [{string.Join(" ", g.Pen.DashStyle?.Dashes.Select(x => N(x * g.Pen.Thickness)) ?? [])}] 0 d\n"); } Path(g.Geometry); s.Append(g.Brush != null && g.Pen != null ? "B\n" : g.Brush != null ? "f\n" : "S\n"); break;
                    case ImageDrawing i: if (i.ImageSource is not BitmapSource src) break; if (!imgs.TryGetValue(src, out var im)) { im = (Image(src), "I" + imgs.Count); imgs[src] = im; } s.Append($"q {N(i.Rect.Width)} 0 0 {N(-i.Rect.Height)} {N(i.Rect.X)} {N(i.Rect.Bottom)} cm /{im.Name} Do Q\n"); break;
                    case GlyphRunDrawing { GlyphRun: { } r } t: Text(r, t.ForegroundBrush); break;
                }
            }
            void Text(GlyphRun r, Brush b)
            {
                var g = r.GlyphTypeface; var key = (g.FontUri, g.StyleSimulations); if (!fonts.TryGetValue(key, out var f)) { fonts[key] = f = new() { G = g, Id = New(), Name = "F" + fonts.Count }; try { f.Outline = g.ComputeSubset(new List<ushort> { r.GlyphIndices[0] }) is not { Length: > 12 } z || z[0] != 0 || z[1] != 1; } catch (Exception e) when (e is not OutOfMemoryException) { f.Outline = true; } }
                Fill(b, false); double em = r.FontRenderingEmSize; if (f.Outline) { Path(r.BuildGeometry()); s.Append("f\n"); return; } bool bold = g.StyleSimulations is StyleSimulations.BoldSimulation or StyleSimulations.BoldItalicSimulation, it = g.StyleSimulations is StyleSimulations.ItalicSimulation or StyleSimulations.BoldItalicSimulation;
                if (bold) { Fill(b, true); s.Append($"[] 0 d {N(em / 32)} w "); } s.Append($"BT /{f.Name} {N(em)} Tf {(bold ? 2 : 0)} Tr 1 0 {(it ? "0.3333" : "0")} -1 {N(r.BaselineOrigin.X)} {N(r.BaselineOrigin.Y)} Tm ["); double pend = 0; s.Append('<');
                for (int i = 0; i < r.GlyphIndices.Count; i++) { var gi = r.GlyphIndices[i]; if (Math.Abs(pend) > .5) s.Append($">{N(pend)}<"); s.Append(gi.ToString("X4")); if (!f.Used.ContainsKey(gi)) f.Used[gi] = r.Characters == null ? "" : r.GlyphIndices.Count == r.Characters.Count ? r.Characters[i].ToString() : i == 0 ? string.Concat(r.Characters) : ""; pend = (Math.Round(g.AdvanceWidths[gi], 3) - r.AdvanceWidths[i] / em) * 1000; }
                s.Append(">] TJ ET\n");
            }
        }
        int Image(BitmapSource b)
        {
            var c = new FormatConvertedBitmap(b, PixelFormats.Bgra32, null, 0); int w = c.PixelWidth, h = c.PixelHeight; var px = new byte[w * h * 4]; c.CopyPixels(px, w * 4, 0); var rgb = new byte[w * h * 3]; var al = new byte[w * h]; bool a = false; for (int i = 0; i < w * h; i++) { rgb[i * 3] = px[i * 4 + 2]; rgb[i * 3 + 1] = px[i * 4 + 1]; rgb[i * 3 + 2] = px[i * 4]; al[i] = px[i * 4 + 3]; a |= al[i] < 255; }
            var d = $"/Type/XObject/Subtype/Image/Width {w}/Height {h}/BitsPerComponent 8"; string m = ""; if (a) { int k = New(); Stream(k, al, d + "/ColorSpace/DeviceGray"); m = $"/SMask {k} 0 R"; } int id = New(); Stream(id, rgb, d + "/ColorSpace/DeviceRGB" + m); return id;
        }
        foreach (var f in fonts.Values.Where(f => !f.Outline))
        {
            int file = New(), desc = New(), cid = New(), uni = New(); var g = f.G; var data = g.ComputeSubset(f.Used.Keys.ToList()); Stream(file, data, $"/Length1 {data.Length}"); var ps = new string(((g.Win32FamilyNames.TryGetValue(CultureInfo.GetCultureInfo("en-US"), out var fn) ? fn : g.Win32FamilyNames.Values.FirstOrDefault()) ?? "Font").Where(c => c < 128 && char.IsLetterOrDigit(c)).ToArray()); if (ps == "") ps = "Font"; var tag = "PROOF" + (char)('A' + f.Id % 26) + "+" + ps;
            Obj(desc, $"<</Type/FontDescriptor/FontName/{tag}/Flags 4/FontBBox[-200 -300 1200 1100]/ItalicAngle 0/Ascent {N(g.Baseline * 1000)}/Descent {N((g.Baseline - g.Height) * 1000)}/CapHeight {N(g.CapsHeight * 1000)}/StemV 80/FontFile2 {file} 0 R>>"); Obj(cid, $"<</Type/Font/Subtype/CIDFontType2/BaseFont/{tag}/CIDSystemInfo<</Registry(Adobe)/Ordering(Identity)/Supplement 0>>/FontDescriptor {desc} 0 R/CIDToGIDMap/Identity/DW 1000/W[{string.Join(" ", f.Used.Keys.Select(k => $"{k}[{N(Math.Round(g.AdvanceWidths[k], 3) * 1000)}]"))}]>>");
            var cm = new StringBuilder("/CIDInit/ProcSet findresource begin\n12 dict begin\nbegincmap\n/CIDSystemInfo<</Registry(Adobe)/Ordering(UCS)/Supplement 0>>def\n/CMapName/Adobe-Identity-UCS def\n/CMapType 2 def\n1 begincodespacerange\n<0000><FFFF>\nendcodespacerange\n"); foreach (var ch in f.Used.Where(x => x.Value != "").Chunk(100)) { cm.Append($"{ch.Length} beginbfchar\n"); foreach (var (k, v) in ch) cm.Append($"<{k:X4}><{string.Concat(v.Select(c => ((int)c).ToString("X4")))}>\n"); cm.Append("endbfchar\n"); }
            cm.Append("endcmap\nCMapName currentdict/CMap defineresource pop\nend\nend"); Stream(uni, Encoding.Latin1.GetBytes(cm.ToString())); Obj(f.Id, $"<</Type/Font/Subtype/Type0/BaseFont/{tag}/Encoding/Identity-H/DescendantFonts[{cid} 0 R]/ToUnicode {uni} 0 R>>");
        }
        foreach (var f in fonts.Values.Where(f => f.Outline)) Obj(f.Id, "null");
        Obj(res, $"<</Font<<{string.Concat(fonts.Values.Where(f => !f.Outline).Select(f => $"/{f.Name} {f.Id} 0 R"))}>>/XObject<<{string.Concat(imgs.Values.Select(i => $"/{i.Name} {i.Id} 0 R"))}>>/ExtGState<<{string.Concat(alphas.Select(a => $"/{a.Value}<</ca {N(a.Key)}/CA {N(a.Key)}>>"))}>>>>");
        string U(string t) => "<FEFF" + string.Concat(t.Select(c => ((int)c).ToString("X4"))) + ">"; Obj(cat, $"<</Type/Catalog/Pages {tree} 0 R/Lang(zh-CN)>>"); Obj(tree, $"<</Type/Pages/Count {kids.Count}/Kids[{string.Join(" ", kids.Select(k => $"{k} 0 R"))}]>>"); Obj(info, $"<</Title{U(title)}/Producer{U("交稿 Proof")}/CreationDate(D:{DateTime.Now:yyyyMMddHHmmss})>>");
        long x = ms.Position; Raw($"xref\n0 {off.Count}\n0000000000 65535 f \n"); for (int i = 1; i < off.Count; i++) Raw($"{off[i]:0000000000} 00000 n \n"); Raw($"trailer\n<</Size {off.Count}/Root {cat} 0 R/Info {info} 0 R>>\nstartxref\n{x}\n%%EOF"); return ms.ToArray();
    }
}

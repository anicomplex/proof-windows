using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml.Linq;
namespace Proof.Core;

/// <summary>读取 .xlsx：每张可见工作表转成一个表格；隐藏工作表只记录名称</summary>
public static partial class Xlsx
{
    static readonly XNamespace S = "http://schemas.openxmlformats.org/spreadsheetml/2006/main";
    public const int MaxRows = 3000;
    static int I(XElement? e, string a, int f = 0) => int.TryParse((string?)e?.Attribute(a), out var v) ? v : f;
    static double F(XElement? e, string a, double f) => double.TryParse((string?)e?.Attribute(a), NumberStyles.Any, CultureInfo.InvariantCulture, out var v) ? v : f;
    public static (int R, int C) Ref(string r) { int c = 0, i = 0; for (; i < r.Length && char.IsLetter(r[i]); i++) c = c * 26 + (char.ToUpperInvariant(r[i]) - 'A' + 1); return (int.TryParse(r[i..], out var n) ? n - 1 : 0, c - 1); }
    public static string Name(int r, int c) { var s = ""; for (c++; c > 0; c = (c - 1) / 26) s = (char)('A' + (c - 1) % 26) + s; return s + (r + 1); }

    public static Doc Read(Pkg k)
    {
        var d = new Doc { Kind = Kind.Xlsx, Props = k.Props() }; var wb = k.TryXml("xl/workbook.xml")?.Root ?? throw new BadFileException("工作簿结构已损坏，无法读取", "请用原软件打开并另存一份后再检查。"); var rels = k.Rels("xl/workbook.xml");
        var ss = (k.TryXml("xl/sharedStrings.xml")?.Root?.Elements(S + "si") ?? []).Select(e => string.Concat(e.Descendants(S + "t").Where(t => t.Parent!.Name != S + "rPh").Select(t => t.Value))).ToList();
        var st = k.TryXml("xl/styles.xml")?.Root; var fonts = st?.Element(S + "fonts")?.Elements(S + "font").ToList() ?? []; var fills = st?.Element(S + "fills")?.Elements(S + "fill").ToList() ?? []; var xfs = st?.Element(S + "cellXfs")?.Elements(S + "xf").ToList() ?? [];
        var fmts = (st?.Element(S + "numFmts")?.Elements(S + "numFmt") ?? []).GroupBy(e => I(e, "numFmtId")).ToDictionary(g => g.Key, g => (string?)g.First().Attribute("formatCode") ?? ""); bool d1904 = (string?)wb.Element(S + "workbookPr")?.Attribute("date1904") is "1" or "true";
        int pid = 0, tid = 0, si = -1, raw = 0;
        foreach (var sh in wb.Element(S + "sheets")?.Elements(S + "sheet") ?? [])
        {
            si++; var name = (string?)sh.Attribute("name") ?? ""; bool hid = (string?)sh.Attribute("state") is "hidden" or "veryHidden"; d.Sheets.Add((name, hid)); if (!rels.TryGetValue((string?)sh.Attribute(W.R + "id") ?? "", out var rel) || rel.Type == "chartsheet") continue;
            var x = k.TryXml(rel.Target)?.Root; if (x == null) { d.Skipped.Add(new($"工作表“{name}”", "文件结构损坏，未能读取")); continue; } if (hid) continue;
            if (k.Rels(rel.Target).Values.FirstOrDefault(r => r.Type == "drawing") is { Target: { } dr } && dr != null) d.Images += k.Rels(dr).Values.Count(r => r.Type == "image");
            foreach (var r in k.Rels(rel.Target).Values.Where(r => r.Ext)) d.Links.Add((r.Target, -1, ""));
            var cells = new Dictionary<(int, int), Para>(); int mr = -1, mc = -1; var heights = new Dictionary<int, double>(); var align = new Dictionary<Para, (string H, string V, string? Fill, bool Wrap)>();
            foreach (var row in x.Element(S + "sheetData")?.Elements(S + "row") ?? [])
            {
                int rn = I(row, "r", mr + 2) - 1, cn = -1; if (rn >= MaxRows) { d.Skipped.Add(new($"工作表“{name}”第 {MaxRows} 行以后", "行数过多，本次只检查前面的部分")); break; } if (row.Attribute("ht") != null) heights[rn] = F(row, "ht", 0); if ((string?)row.Attribute("hidden") is "1" or "true") { heights[rn] = -1; }
                foreach (var c in row.Elements(S + "c"))
                {
                    if ((string?)c.Attribute("r") is { } rf) (_, cn) = Ref(rf); else cn++; int s = I(c, "s"); var xf = s < xfs.Count ? xfs[s] : null; int nf = I(xf, "numFmtId"); var code = fmts.TryGetValue(nf, out var fc) ? fc : Builtin(nf); var v = c.Element(S + "v")?.Value ?? "";
                    var p = new Para { Id = ++pid, Ref = Name(rn, cn), Sheet = si, StyleId = s, NumFmt = code }; string t = (string?)c.Attribute("t") ?? "n";
                    if (t == "s") p.Text = int.TryParse(v, out var ix) && ix < ss.Count ? ss[ix] : ""; else if (t == "inlineStr") p.Text = string.Concat(c.Descendants(S + "t").Select(q => q.Value)); else if (t == "b") p.Text = v == "1" ? "TRUE" : "FALSE"; else if (t is "str" or "e") p.Text = v;
                    else if (double.TryParse(v, NumberStyles.Any, CultureInfo.InvariantCulture, out var num)) { p.Num = num; p.IsDate = IsDate(code); p.Text = Show(num, code, d1904); }
                    else if (v == "" && c.Element(S + "f") is { } fe) { p.Text = "=" + (fe.Value != "" ? fe.Value : "公式"); raw++; } // 没有保存计算结果的公式：显示公式本身，不当作空白
                    var fo = I(xf, "fontId") < fonts.Count ? fonts[I(xf, "fontId")] : null; var fi = I(xf, "fillId") is var q2 && q2 > 1 && q2 < fills.Count ? (string?)fills[q2].Descendants(S + "fgColor").FirstOrDefault()?.Attribute("rgb") : null; var al = xf?.Element(S + "alignment");
                    var fn = (string?)fo?.Element(S + "name")?.Attribute("val") ?? "宋体"; var f = new RunFmt { Ea = fn, Latin = fn, Size = F(fo?.Element(S + "sz"), "val", 11), B = fo?.Element(S + "b") is { } bb && (string?)bb.Attribute("val") != "0", I = fo?.Element(S + "i") != null, Color = (string?)fo?.Element(S + "color")?.Attribute("rgb") is { Length: 8 } rgb ? rgb[2..] : null };
                    p.Runs.Add(new() { Text = p.Text, F = f, Start = 0 }); p.P.Jc = (string?)al?.Attribute("horizontal") is { } ha ? ha is "center" or "centerContinuous" ? "center" : ha == "right" ? "right" : "left" : p.Num != null ? "right" : "left";
                    align[p] = (p.P.Jc, (string?)al?.Attribute("vertical") ?? "bottom", fi is { Length: 8 } ? fi[2..] : null, (string?)al?.Attribute("wrapText") is "1" or "true"); cells[(rn, cn)] = p; d.Paras.Add(p); if (p.Text != "") { mr = Math.Max(mr, rn); mc = Math.Max(mc, cn); }
                }
            }
            var merge = new Dictionary<(int, int), (int R, int C)>(); foreach (var m in x.Element(S + "mergeCells")?.Elements(S + "mergeCell") ?? []) { var q = ((string?)m.Attribute("ref") ?? "A1").Split(':'); var a = Ref(q[0]); var b = Ref(q[^1]); if (a.R > mr) continue; merge[a] = (Math.Min(b.R, mr) - a.R + 1, b.C - a.C + 1); mc = Math.Max(mc, Math.Min(b.C, 60)); }
            if (mr < 0) { mr = 0; mc = 0; } var tb = new Table { Id = ++tid, Sheet = si, Section = name, Sec = 0 }; double dw = F(x.Element(S + "sheetFormatPr"), "defaultColWidth", 9); tb.Grid = Enumerable.Repeat(dw * 5.6, mc + 1).ToArray();
            foreach (var c in x.Element(S + "cols")?.Elements(S + "col") ?? []) for (int i = I(c, "min", 1) - 1; i < Math.Min(I(c, "max", 1), mc + 1); i++) tb.Grid[i] = (string?)c.Attribute("hidden") is "1" or "true" ? 0 : F(c, "width", 9) * 5.6;
            var covered = new HashSet<(int, int)>(); foreach (var (a, m) in merge) for (int r = 0; r < m.R; r++) for (int c = 0; c < m.C; c++) if (r + c > 0) covered.Add((a.Item1 + r, a.Item2 + c));
            for (int r = 0; r <= mr; r++)
            {
                var row = new Row { Table = tb, Index = r, H = heights.GetValueOrDefault(r, 18) }; tb.Rows.Add(row);
                for (int c = 0; c <= mc; c++)
                {
                    if (covered.Contains((r, c)) && !merge.Any(m => r > m.Key.Item1 && r < m.Key.Item1 + m.Value.R && c == m.Key.Item2)) continue; var ce = new Cell { Row = row, Col = c, Merged = covered.Contains((r, c)) }; if (merge.TryGetValue((r, c), out var sp)) { ce.RowSpan = sp.R; ce.ColSpan = Math.Min(sp.C, mc + 1 - c); }
                    else if (ce.Merged) ce.ColSpan = merge.First(m => r > m.Key.Item1 && r < m.Key.Item1 + m.Value.R && c == m.Key.Item2).Value.C;
                    if (!cells.TryGetValue((r, c), out var p)) p = new Para { Id = -1, Ref = Name(r, c), Sheet = si, Runs = [new() { F = new() { Size = 11 } }] }; p.Cell = ce; p.Section = name; ce.Blocks.Add(p); if (align.TryGetValue(p, out var al)) { ce.Shade = al.Fill; ce.VAlign = al.V; ce.Wrap = al.Wrap; } else ce.VAlign = "bottom"; ce.Bd = [.6, .6, .6, .6]; row.Cells.Add(ce);
                }
            }
            d.Tables.Add(tb); d.Body.Add(tb); d.Sects.Add(new Sect());
        }
        foreach (var n in k.Names.Where(n => n.StartsWith("xl/externalLinks/externalLink"))) foreach (var r in k.Rels(n).Values.Where(r => r.Ext)) d.Links.Add((r.Target, -1, "引用其他工作簿"));
        foreach (var n in k.Names.Where(n => Regex.IsMatch(n, @"^xl/(comments|threadedComments/threadedComment)\d*\.xml$"))) foreach (var c in k.TryXml(n)?.Root?.Descendants().Where(e => e.Name.LocalName is "comment" or "threadedComment") ?? [])
                if (n.Contains("threaded") || !k.Names.Any(q => q.Contains("threadedComment"))) { var rf = (string?)c.Attribute("ref") ?? ""; d.Comments.Add(new(d.Comments.Count.ToString(), "", string.Concat(c.Descendants().Where(t => t.Name.LocalName is "t" || t.Name.LocalName == "text" && !t.HasElements).Select(t => t.Value)).Trim(), d.Paras.FirstOrDefault(p => p.Ref == rf)?.Id ?? -1, 0, 0)); }
        if (raw > 0) d.Skipped.Add(new("部分公式的结果", $"{raw} 个公式没有保存计算结果，相关数字未核对。用 Excel 打开并保存一次后可完整检查"));
        if (d.Body.Count == 0 && d.Sheets.Count > 0 && d.Skipped.Count == 0) d.Skipped.Add(new("隐藏的工作表", "全部工作表均已隐藏，未检查内容"));
        return d;
    }
    public static Doc ReadCsv(byte[] b)
    {
        string t; try { t = new UTF8Encoding(false, true).GetString(b); } catch (DecoderFallbackException) { Encoding.RegisterProvider(CodePagesEncodingProvider.Instance); t = Encoding.GetEncoding(936).GetString(b); }
        var d = new Doc { Kind = Kind.Xlsx }; d.Sheets.Add(("表格", false)); d.Sects.Add(new()); var tb = new Table { Id = 1, Sheet = 0, Section = "表格" }; int pid = 0; t = t.TrimStart('\uFEFF'); var rows = new List<List<string>> { new() }; var cur = new StringBuilder(); bool q = false;
        for (int i = 0; i < t.Length && rows.Count <= MaxRows; i++) { char c = t[i]; if (q) { if (c == '"') { if (i + 1 < t.Length && t[i + 1] == '"') { cur.Append('"'); i++; } else q = false; } else cur.Append(c); } else if (c == '"') q = true; else if (c == ',') { rows[^1].Add(cur.ToString()); cur.Clear(); } else if (c == '\n') { rows[^1].Add(cur.ToString().TrimEnd('\r')); cur.Clear(); rows.Add([]); } else cur.Append(c); }
        rows[^1].Add(cur.ToString()); while (rows.Count > 1 && rows[^1].All(x => x.Trim() == "")) rows.RemoveAt(rows.Count - 1); int n = Math.Max(1, rows.Max(r => r.Count)); tb.Grid = Enumerable.Range(0, n).Select(c => Math.Clamp(rows.Take(200).Max(r => c < r.Count ? r[c].Sum(ch => Cn.IsCjk(ch) ? 11.0 : 6) : 0) + 14, 40, 260)).ToArray();
        for (int r = 0; r < rows.Count; r++) { var row = new Row { Table = tb, Index = r, H = 18 }; tb.Rows.Add(row); for (int c = 0; c < n; c++) { var s = c < rows[r].Count ? rows[r][c].Trim() : ""; var ce = new Cell { Row = row, Col = c, Bd = [.6, .6, .6, .6] }; var p = new Para { Id = ++pid, Ref = Name(r, c), Sheet = 0, Text = s, Section = "表格", Cell = ce, Runs = [new() { Text = s, Start = 0, F = new() { Size = 11 } }] }; if (Num(s) is { } v) p.Num = (double)v; ce.Blocks.Add(p); d.Paras.Add(p); row.Cells.Add(ce); } }
        d.Tables.Add(tb); d.Body.Add(tb); return d;
    }
    public static decimal? Num(string s) { s = s.Trim().Trim('¥', '￥', '$').Replace(",", "").Replace("，", "").Trim(); return s.Length > 0 && s.Length < 20 && decimal.TryParse(s, NumberStyles.AllowDecimalPoint | NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var v) ? v : null; }

    /* ── 数字格式（常用子集） ── */
    static string Builtin(int i) => i switch { 1 => "0", 2 => "0.00", 3 => "#,##0", 4 => "#,##0.00", 9 => "0%", 10 => "0.00%", 14 => "yyyy/m/d", 15 => "d-mmm-yy", 16 => "d-mmm", 17 => "mmm-yy", 18 or 19 or 20 or 21 => "h:mm", 22 => "yyyy/m/d h:mm", 27 or 36 or 50 or 57 => "yyyy年m月", 31 => "yyyy年m月d日", 30 => "m/d/yy", 37 or 38 => "#,##0", 39 or 40 or 43 or 44 => "#,##0.00", 41 or 42 => "#,##0", 49 => "@", _ => "General" };
    static string Clean(string c) => Bracket().Replace(c, "").Replace("\\", "");
    public static bool IsDate(string c) { c = Quoted().Replace(Clean(c.Split(';')[0]), ""); return !c.Contains("General", StringComparison.OrdinalIgnoreCase) && c.IndexOfAny(['y', 'd', 'h', 'Y', 'D']) >= 0; }
    public static string Show(double v, string code, bool d1904 = false)
    {
        if (IsDate(code))
        {
            DateTime t; try { t = DateTime.FromOADate(v + (d1904 ? 1462 : 0)); } catch (ArgumentException) { return v.ToString("G", CultureInfo.InvariantCulture); } var c = Clean(code.Split(';')[0]).Replace("\"", ""); bool h = c.Contains('h', StringComparison.OrdinalIgnoreCase);
            return Tok().Replace(c, m => { var x = m.Value.ToLowerInvariant(); if (x[0] == 'y') return x.Length > 2 ? t.Year.ToString() : (t.Year % 100).ToString("00"); if (x[0] == 'd') return x.Length == 1 ? t.Day.ToString() : t.ToString("dd"); if (x[0] == 'h') return x.Length == 1 ? t.Hour.ToString() : t.ToString("HH"); if (x[0] == 's') return t.ToString("ss"); if (x[0] == 'm') { bool min = h && (m.Index > 0 && c[m.Index - 1] == ':' || m.Index + m.Length < c.Length && c[m.Index + m.Length] == ':'); if (min) return t.Minute.ToString("00"); return x.Length switch { 1 => t.Month.ToString(), 2 => t.ToString("MM"), _ => t.ToString("MMM", CultureInfo.InvariantCulture) }; } return t.Hour < 12 ? "上午" : "下午"; });
        }
        var f = Clean(code.Split(';')[0]); if (f.Contains("General", StringComparison.OrdinalIgnoreCase) || f is "@" or "") return Math.Round(v, 10).ToString("G15", CultureInfo.InvariantCulture); bool pc = f.Contains('%'); var core = NumPart().Match(f).Value; if (core == "") return v.ToString("G15", CultureInfo.InvariantCulture);
        int dec = core.Contains('.') ? core.Split('.')[1].Count(ch => ch is '0' or '#' or '?') : 0; var s = Math.Round((decimal)(pc ? v * 100 : v), dec, MidpointRounding.AwayFromZero).ToString((core.Contains(',') ? "#,##0" : "0") + (dec > 0 ? "." + new string('0', dec) : ""), CultureInfo.InvariantCulture);
        var pre = f.Contains('¥') || code.Contains('¥') || code.Contains('￥') ? "¥" : f.Contains('$') ? "$" : ""; var suf = Quoted().Match(f[(f.IndexOf(core) + core.Length)..]) is { Success: true } q ? q.Value.Trim('"') : ""; return pre + s + (pc ? "%" : "") + suf;
    }
    [GeneratedRegex(@"\[[^\]]*\]|_.|\*.")] private static partial Regex Bracket();
    [GeneratedRegex("\"[^\"]*\"")] private static partial Regex Quoted();
    [GeneratedRegex("y+|m+|d+|h+|s+|AM/PM", RegexOptions.IgnoreCase)] private static partial Regex Tok();
    [GeneratedRegex(@"[#0?][#0?,.]*")] private static partial Regex NumPart();

    /* ── 修复 ── */
    static XElement? CellEl(Pkg k, int sheet, string rf)
    {
        var sh = k.Xml("xl/workbook.xml")!.Root!.Element(S + "sheets")!.Elements(S + "sheet").ElementAt(sheet); var t = k.Rels("xl/workbook.xml")[(string)sh.Attribute(W.R + "id")!].Target; return k.Edit(t)?.Root?.Element(S + "sheetData")?.Descendants(S + "c").FirstOrDefault(c => (string?)c.Attribute("r") == rf);
    }
    public static void SetStyle(Pkg k, int sheet, string rf, int style) => CellEl(k, sheet, rf)?.SetAttributeValue("s", style);
}

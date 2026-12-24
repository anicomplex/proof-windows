using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Proof.Core;
namespace Proof.Layout;

/// <summary>页面上的一行文字。Edge 为每个字符左边缘的横坐标（含行尾），单位 pt。</summary>
public sealed class LineL { public int Para = -1, Start, Len; public double X, Y, W, H, TY, TH; public double[] Edge = []; }
public sealed class PageL
{
    public double W, H; public Drawing? Art; public List<LineL> Lines = []; public List<(int Table, int Row, Rect B)> Rows = []; public List<(string Name, Rect B)> Tabs = []; public int Pdf = -1, Sheet = -1; public bool Blank;
}
/// <summary>一份文档的排版结果，供预览、定位、查找和分页类规则使用</summary>
public sealed class DocLayout : ILayoutInfo
{
    public List<PageL> Pages = []; public HashSet<string> Missing = []; readonly Dictionary<int, List<(int Page, LineL L)>> at = []; readonly Dictionary<int, SortedDictionary<int, int>> rows = []; public IReadOnlyList<int> BlankPages { get; private set; } = [];
    public int PageCount => Math.Max(1, Pages.Count);
    public DocLayout Index()
    {
        for (int i = 0; i < Pages.Count; i++) { foreach (var l in Pages[i].Lines) if (l.Para >= 0) { if (!at.TryGetValue(l.Para, out var q)) at[l.Para] = q = []; q.Add((i + 1, l)); } foreach (var (t, r, _) in Pages[i].Rows) { if (!rows.TryGetValue(t, out var q)) rows[t] = q = []; q.TryAdd(r, i + 1); } }
        BlankPages = Pages.Select((p, i) => (p, i + 1)).Where(x => x.p.Blank).Select(x => x.Item2).ToList(); return this;
    }
    public int PageOf(int para, int o) { if (!at.TryGetValue(para, out var l)) return 1; foreach (var (p, x) in l) if (o < x.Start + x.Len || x.Len == 0 && o <= x.Start) return p; return l[^1].Page; }
    public int TablePage(int t, int r) { if (!rows.TryGetValue(t, out var m) || m.Count == 0) return 1; return m.TryGetValue(r, out var p) ? p : r < 0 ? m.First().Value : m.LastOrDefault(x => x.Key <= r).Value is var q && q > 0 ? q : m.First().Value; }
    public List<(int Row, int Page)> Splits(int t) { var l = new List<(int, int)>(); if (rows.TryGetValue(t, out var m)) { int pg = 0; foreach (var (r, p) in m) { if (pg > 0 && p > pg) l.Add((r, p)); pg = Math.Max(pg, p); } } return l; }
    /// <summary>把定位换算成页面上的矩形（pt）</summary>
    public List<(int Page, Rect R, bool Row)> Rects(Loc c)
    {
        var o = new List<(int, Rect, bool)>();
        if (c.Special is { } s) { if (s.StartsWith("page:") && int.TryParse(s[5..], out var n) && n >= 1 && n <= Pages.Count) o.Add((n, new Rect(6, 6, Pages[n - 1].W - 12, Pages[n - 1].H - 12), true)); else if (s.StartsWith("sheet:")) for (int i = 0; i < Pages.Count; i++) if (Pages[i].Tabs.FirstOrDefault(t => t.Name == s[6..]) is { Name: not null } t) { o.Add((i + 1, t.B, false)); break; } return o; }
        if (c.Table >= 0) { for (int i = 0; i < Pages.Count; i++) foreach (var (t, r, b) in Pages[i].Rows) if (t == c.Table && (c.Row < 0 || r == c.Row)) o.Add((i + 1, b, true)); if (c.Row < 0 && o.Count > 0) return o.GroupBy(x => x.Item1).Select(g => (g.Key, g.Select(x => x.Item2).Aggregate(Rect.Union), true)).ToList(); return o; }
        if (!at.TryGetValue(c.Para, out var ls)) return o;
        foreach (var (p, l) in ls) { int a = Math.Max(c.Start, l.Start), b = Math.Min(Math.Max(c.End, c.Start + 1), l.Start + l.Len); if (a < b) { while (b > a + 1 && l.Edge[b - l.Start] - l.Edge[b - l.Start - 1] <= 0) b--; double x = l.Edge[a - l.Start], w = l.Edge[b - l.Start] - x; o.Add((p, new Rect(x, l.TY, Math.Max(w, 3), l.TH), false)); } }
        if (o.Count == 0) { var (p, l) = ls.LastOrDefault(x => x.L.Start <= c.Start) is { L: not null } h ? h : ls[0]; o.Add((p, new Rect(Math.Max(l.X, l.Edge.Length > 0 ? l.Edge[^1] - 8 : l.X), l.TY, 8, l.TH), false)); }
        return o;
    }
}

/// <summary>排版引擎：断行、两端对齐、表格、页眉页脚、脚注与分页</summary>
public sealed class Engine
{
    readonly Doc d; readonly DocLayout res = new(); readonly CancellationToken ct; readonly bool cjkDoc; Engine(Doc d, CancellationToken ct) { this.d = d; this.ct = ct; cjkDoc = d.Paras.Take(200).Any(p => p.Text.Any(Cn.IsCjk)); }
    public static DocLayout Run(Doc d, CancellationToken ct = default)
    {
        var e = new Engine(d, ct); if (d.Kind == Kind.Pdf) e.PdfPages(); else if (d.Kind == Kind.Xlsx) e.Sheets(); else if (d.Kind == Kind.Pptx) e.Slides(); else e.Body(); return e.res.Index();
    }
    /// <summary>在独立线程上排版，不阻塞界面</summary>
    public static Task<DocLayout> RunAsync(Doc d, CancellationToken ct = default)
    {
        var t = new TaskCompletionSource<DocLayout>(TaskCreationOptions.RunContinuationsAsynchronously); var th = new Thread(() => { try { t.SetResult(Run(d, ct)); } catch (OperationCanceledException) { t.TrySetCanceled(); } catch (Exception e) { t.TrySetException(e); } }, 16 << 20) { IsBackground = true, Name = "layout" }; th.SetApartmentState(ApartmentState.STA); th.Start(); return t.Task;
    }

    /* ── 字符 → 行 ── */
    enum K : byte { Latin, Cjk, Space, Tab, NewLine, Img, PageBreak, Hint }
    struct At { public K K; public Face? F; public ushort G; public double Adv, Size, Up; public Run R; public int Src, Len, Cp; public ImageSource? Img; public string? Note; public Brush? Col; }
    sealed class Ln { public List<At> A = null!; public int S, E, Src = 0, SrcEnd = 0; public double[] X = []; public double W, H, Size, X0, ImgH; public bool Break, Hint, HasImg; public List<string>? Notes; public HashSet<int>? Dots; public Para P = null!; }
    const string NoStart = "，。、；：？！）》」』】〕｝”’…—·％%‰℃°)]},.;:?!›»々ー～", NoEnd = "（《「『【〔｛“‘([{‹«￥$＄", Hang = "，。、；：？！";
    static readonly Brush Purple = Fz(new SolidColorBrush(Color.FromRgb(0x8A, 0x3F, 0xFC))), Ink = Fz(new SolidColorBrush(Color.FromRgb(0x1B, 0x1B, 0x1B))), Grid = Fz(new SolidColorBrush(Color.FromRgb(0x33, 0x33, 0x33))), NoteBg = Fz(new SolidColorBrush(Color.FromRgb(0xF5, 0xF0, 0xFD))), NoteLine = Fz(new SolidColorBrush(Color.FromRgb(0xDC, 0xCD, 0xF6))), NoteInk = Fz(new SolidColorBrush(Color.FromRgb(0x4A, 0x3A, 0x66))), Anchor = Fz(new SolidColorBrush(Color.FromArgb(0x1F, 0x8A, 0x3F, 0xFC)));
    static T Fz<T>(T f) where T : Freezable { f.Freeze(); return f; }
    readonly Dictionary<string, Brush> cols = []; readonly Dictionary<byte[], ImageSource?> imgs = [];
    Brush Col(RunFmt f) => f.Rev > 0 ? Purple : f.Color == null ? Ink : ColHex(f.Color) ?? Ink;
    Brush? ColHex(string? h) { if (h == null) return null; if (cols.TryGetValue(h, out var b)) return b; if (!int.TryParse(h, NumberStyles.HexNumber, null, out var v)) return null; return cols[h] = Fz(new SolidColorBrush(Color.FromRgb((byte)(v >> 16), (byte)(v >> 8), (byte)v))); }
    ImageSource? Img(byte[] b)
    {
        if (imgs.TryGetValue(b, out var r)) return r; try { var i = new BitmapImage(); i.BeginInit(); i.CacheOption = BitmapCacheOption.OnLoad; i.CreateOptions = BitmapCreateOptions.IgnoreColorProfile; i.StreamSource = new MemoryStream(b); i.EndInit(); i.Freeze(); if (i.PixelWidth > 2400) { var q = new BitmapImage(); q.BeginInit(); q.CacheOption = BitmapCacheOption.OnLoad; q.DecodePixelWidth = 2000; q.StreamSource = new MemoryStream(b); q.EndInit(); q.Freeze(); i = q; } r = i; }
        catch (Exception e) when (e is NotSupportedException or FileFormatException or IOException or ArgumentException or OverflowException or System.Runtime.InteropServices.COMException) { r = null; }
        return imgs[b] = r;
    }
    List<At> Shape(Para p, int page, int total, string fmt, double k)
    {
        var l = new List<At>(p.Text.Length + 4); bool cj = cjkDoc; var f0 = p.Runs.FirstOrDefault(r => r.Text.Length > 0)?.F ?? p.Runs.FirstOrDefault()?.F ?? new();
        void Put(string t, Run r, int src)
        {
            var f = r.F; double sz = f.Size * k, up = 0; if (f.Vert > 0) { up = f.Vert == 1 ? sz * .34 : -sz * .1; sz *= .65; } var col = Col(f);
            for (int i = 0; i < t.Length; i++)
            {
                char c = t[i]; int cp = c, n = 1; if (char.IsHighSurrogate(c) && i + 1 < t.Length && char.IsLowSurrogate(t[i + 1])) { cp = char.ConvertToUtf32(c, t[i + 1]); n = 2; } int s = src < 0 ? -1 : src + i; var a = new At { R = r, Src = s, Len = n, Cp = cp, Size = sz, Up = up, Col = col };
                if (c == '\t') a.K = K.Tab; else if (c == '\n') a.K = K.NewLine; else if (c < 32 || c is '\u200B' or '\uFEFF' or '\u00AD') { if (s < 0) continue; a.K = K.Latin; a.Cp = 0x200B; }
                else { var (F, G, Adv, ex) = FontBook.Glyph(c == '\u00A0' ? ' ' : cp, f, cj); if (!ex && c > ' ') res.Missing.Add(cp >= 0x2E80 ? f.Ea : f.Latin); a.F = F; a.G = G; a.Adv = Adv * sz; a.K = c is ' ' ? K.Space : c >= 0x2E80 || c is '“' or '”' or '‘' or '’' or '…' or '—' && F.Cjk ? K.Cjk : K.Latin; if (c == '\u3000') a.K = K.Cjk; }
                if (a.K is K.Tab or K.NewLine) { var (F, _, _, _) = FontBook.Glyph(' ', f, cj); a.F = F; }
                l.Add(a); i += n - 1;
            }
        }
        if (p.Label is { Length: > 0 }) { var r = new Run { F = f0 with { U = false } }; Put(p.Label + (p.LabelTab ? "\t" : " "), r, -1); }
        foreach (var r in p.Runs)
        {
            if (r.Break > 0) { l.Add(new At { K = r.Break == 1 ? K.PageBreak : K.Hint, R = r, Src = -1, Size = r.F.Size * k }); continue; }
            if (r.Img != null) { var i = Img(r.Img); l.Add(new At { K = K.Img, R = r, Src = -1, Img = i, Adv = r.ImgW * k, Size = r.F.Size * k, Up = r.ImgH * k }); continue; }
            var t = r.Field == "PAGE" ? Cn.Format(page, fmt) : r.Field != null ? total.ToString() : r.Text; if (r.Note != null && l.Count > 0) { int n = l.Count; Put(t, r, -1); if (l.Count > n) l[n] = l[n] with { Note = r.Note }; } else Put(t, r, r.Start);
        }
        return l;
    }
    static bool Can(in At a, in At b) { if (b.K is K.Space or K.Hint) return false; if (a.K is K.Space or K.Tab or K.Img || b.K is K.Tab or K.Img) return true; if (a.K == K.Cjk || b.K == K.Cjk) return !(b.Cp < 65536 && NoStart.Contains((char)b.Cp)) && !(a.Cp < 65536 && NoEnd.Contains((char)a.Cp)); return a.Cp is '-' or '/' && char.IsLetterOrDigit((char)Math.Min(b.Cp, 65535)); }
    static double Gap(in At a, in At b) => (a.K == K.Cjk && a.Cp >= 0x3400 && a.Cp < 0xFF00 && b.K == K.Latin && b.Cp < 0x3000 && char.IsLetterOrDigit((char)b.Cp) || b.K == K.Cjk && b.Cp >= 0x3400 && b.Cp < 0xFF00 && a.K == K.Latin && a.Cp < 0x3000 && (char.IsLetterOrDigit((char)a.Cp) || a.Cp == '%')) && a.Up == b.Up ? Math.Min(a.Size, b.Size) * .25 : 0;
    /// <summary>段落排成若干行；x 相对于版心左边缘</summary>
    List<Ln> Lines(Para p, double width, double pitch, int page = 1, int total = 1, string fmt = "decimal", double k = 1)
    {
        var a = Shape(p, page, total, fmt, k); var f = p.P; var o = new List<Ln>(); double sz0 = (p.Runs.FirstOrDefault(r => r.Text.Trim().Length > 0) ?? p.Runs.FirstOrDefault())?.F.Size * k ?? 10.5; double L = double.IsNaN(f.LeftChars) || f.LeftChars == 0 ? f.Left * k : f.LeftChars / 100 * sz0, R = double.IsNaN(f.RightChars) || f.RightChars == 0 ? f.Right * k : f.RightChars / 100 * sz0, F = double.IsNaN(f.FirstChars) || f.FirstChars == 0 ? f.First * k : f.FirstChars / 100 * sz0; if (F < 0 && L < -F) L = -F;
        double W = Math.Max(20, width - R); var both = f.Jc == "both"; int i = 0; bool first = true, hint = false; int src = 0;
        do
        {
            var ln = new Ln { A = a, S = i, P = p, Src = src, X0 = L + (first ? F : 0) }; var xs = new List<double>(); double x = ln.X0; int brk = -1; int j = i, lastTab = -1, hp = -1; bool ended = false;
            for (; j < a.Count; j++)
            {
                var c = a[j]; if (c.K == K.Hint) { xs.Add(x); hp = j; continue; }
                if (c.K == K.PageBreak) { xs.Add(x); ln.Break = true; j++; ended = true; break; } if (c.K == K.NewLine) { xs.Add(x); j++; ended = true; break; }
                double g = j > i ? Gap(a[j - 1], c) : 0, w = c.Adv;
                if (c.K == K.Img) { if (w > W - x && xs.Count == 0) { var s = (W - x) / w; c.Adv = w *= s; c.Up *= s; a[j] = c; } ln.HasImg = true; }
                if (c.K == K.Tab)
                {
                    double pos = -1; string al = "left"; foreach (var t in f.Tabs) if (t.Pos * k > x + .5) { pos = t.Pos * k; al = t.Al; if (t.Dots) (ln.Dots ??= []).Add(j); break; } if (pos < 0 && F < 0 && first && x < L - .5) pos = L; if (pos < 0) pos = (Math.Floor((x + .5) / (21 * k)) + 1) * 21 * k; if (pos > W && al == "left" && x > W * .7) pos = W;
                    if (al is "right" or "end" or "center" or "decimal") { double q = 0; for (int m = j + 1; m < a.Count && a[m].K is not (K.Tab or K.NewLine or K.PageBreak); m++) q += a[m].Adv + (m > j + 1 ? Gap(a[m - 1], a[m]) : 0); pos = Math.Max(x, pos - (al == "center" ? q / 2 : q)); } w = Math.Max(0, pos - x); c.Adv = w; a[j] = c; lastTab = j;
                }
                if (j > i && Can(a[j - 1], c)) brk = j;
                if (x + g + w > W + .05 && c.K is not (K.Space or K.Tab) && j > i)
                {
                    if (c.K == K.Cjk && c.Cp < 65536 && Hang.Contains((char)c.Cp) && x <= W + .05 && a[j - 1].K != K.Space) { xs.Add(x + g); x += g + w; j++; if (j < a.Count && a[j].K == K.Cjk && a[j].Cp < 65536 && NoStart.Contains((char)a[j].Cp)) { int b0 = brk > i && brk < j - 1 ? brk : -1; if (b0 > 0) { j = b0; xs.RemoveRange(j - i, xs.Count - (j - i)); } } break; }
                    if (brk > i) { j = brk; if (xs.Count > j - i) xs.RemoveRange(j - i, xs.Count - (j - i)); } break;
                }
                xs.Add(x + g); x += g + w;
            }
            if (j == i && a.Count > 0 && j < a.Count) { xs.Add(x); j++; }
            ln.E = j; if (hp >= 0) { if (hp >= j) hp = -1; else if (hp - i <= (j - i) / 2) ln.Hint = true; else hint = true; } int e = j; while (e > i && a[e - 1].K is K.Space or K.NewLine or K.PageBreak or K.Hint) e--; double end = e > i ? xs[e - 1 - i] + a[e - 1].Adv : ln.X0;
            bool lastLine = j >= a.Count || ended; double slack = W - end; if (e > i && a[e - 1].Cp < 65536 && Hang.Contains((char)a[e - 1].Cp) && slack < 0) slack = 0;
            if (f.Jc == "center") { for (int m = 0; m < xs.Count; m++) xs[m] += slack / 2; end += slack / 2; ln.X0 += slack / 2; } else if (f.Jc == "right") { for (int m = 0; m < xs.Count; m++) xs[m] += slack; end += slack; ln.X0 += slack; }
            else if (both && !lastLine && slack > 0 && slack < W * .35)
            {
                int n = 0; for (int m = Math.Max(i, lastTab + 1); m < e - 1; m++) if (a[m].K is K.Space or K.Cjk || a[m + 1].K == K.Cjk) n++; if (n > 0) { double s = slack / n, add = 0; for (int m = i; m < i + xs.Count; m++) { xs[m - i] += add; if (m >= Math.Max(i, lastTab + 1) && m < e - 1 && (a[m].K is K.Space or K.Cjk || a[m + 1].K == K.Cjk)) add += s; } end += slack; }
            }
            ln.X = [.. xs]; ln.W = end; double nat = 0; for (int m = i; m < Math.Max(e, Math.Min(i + 1, j)); m++) { var c = a[m]; if (c.K == K.Img) { ln.ImgH = Math.Max(ln.ImgH, c.Up); continue; } if (c.F == null) continue; double s = c.R.F.Size * k; ln.Size = Math.Max(ln.Size, s); nat = Math.Max(nat, s * c.F.Line); if (c.Note != null) (ln.Notes ??= []).Add(c.Note); }
            if (ln.Size == 0 && ln.ImgH == 0) { ln.Size = sz0; nat = sz0 * (cjkDoc ? FontBook.Get((p.Runs.FirstOrDefault()?.F ?? new()).Ea, false, false, true).F.Line : 1.17); } bool snap = pitch > 0 && f.SnapGrid && p.Cell == null && f.LineRule != "exact"; if (snap) nat = Math.Ceiling(nat / pitch - .02) * pitch;
            ln.H = f.LineRule switch { "exact" => f.Line * k, "atLeast" => Math.Max(nat, f.Line * k), _ => (snap ? nat : nat) * f.Line }; if (ln.HasImg) ln.H = Math.Max(f.LineRule == "exact" ? ln.ImgH : ln.H, ln.ImgH + (f.LineRule == "auto" ? 2 : 0));
            for (int m = i; m < j; m++) if (a[m].Src >= 0) src = Math.Max(src, a[m].Src + a[m].Len); ln.SrcEnd = src; o.Add(ln); i = j; first = false; if (hint && i < a.Count && a[i].K != K.Hint) { int z = i; a.Insert(z, new At { K = K.Hint, R = a[z].R, Src = -1 }); }
            hint = false;
        } while (i < a.Count);
        return o;
    }

    /* ── 块 → 片段 ── */
    sealed class Item { public Ln? L; public double X, Y, H; public Rect Box; public Cell? C; public Table? T; public int Row = -1; public bool Rep; public double[]? Bd; public string? Shade; public Rect? RowBox; }
    sealed class Frag { public double H; public List<Item> I = []; }
    static double Before(ParaFmt f, double pitch, double k) => (double.IsNaN(f.BeforeLines) || f.BeforeLines == 0 ? f.Before : f.BeforeLines / 100 * (pitch > 0 ? pitch : 12)) * k;
    static double After(ParaFmt f, double pitch, double k) => (double.IsNaN(f.AfterLines) || f.AfterLines == 0 ? f.After : f.AfterLines / 100 * (pitch > 0 ? pitch : 12)) * k;
    Frag Flow(List<Block> bs, double w, double pitch, int page = 1, int total = 1, string fmt = "decimal", double k = 1)
    {
        var o = new Frag(); double y = 0; Para? prev = null;
        foreach (var b in bs)
        {
            if (b is Para p) { bool ctx = prev != null && p.P.ContextSp && prev.Style == p.Style; if (!ctx) y += Before(p.P, pitch, k); foreach (var l in Lines(p, w, pitch, page, total, fmt, k)) { o.I.Add(new() { L = l, Y = y, H = l.H }); y += l.H; } y += After(p.P, pitch, k); prev = p; }
            else if (b is Table t) { var m = Measure(t, w, pitch, k); double x = TableX(t, w, m.W.Sum()); for (int r = 0; r < t.Rows.Count; r++) { Place(o.I, m, r, x, y, m.H[r], 0, false); y += m.H[r]; } CloseSpans(o.I, m, x, y, t.Rows.Count - 1); prev = null; }
        }
        o.H = y; return o;
    }
    static double TableX(Table t, double w, double tw) => t.Jc == "center" ? (w - tw) / 2 : t.Jc is "right" or "end" ? w - tw : t.Indent;
    static (Frag A, Frag B) Cut(Frag f, double h)
    {
        var a = new Frag(); var b = new Frag(); double from = double.MaxValue; foreach (var i in f.I) if (i.L != null && i.Y + i.H > h + .05) from = Math.Min(from, i.Y); foreach (var i in f.I)
        {
            if (i.L != null) { if (i.Y < from) { a.I.Add(i); a.H = Math.Max(a.H, i.Y + i.H); } else { b.I.Add(new Item { L = i.L, X = i.X, Y = i.Y - from, H = i.H, Rep = i.Rep }); b.H = Math.Max(b.H, i.Y - from + i.H); } }
            else if (i.Box.Bottom <= from) { a.I.Add(i); a.H = Math.Max(a.H, i.Box.Bottom); } else if (i.Box.Top >= from) { b.I.Add(Shift(i, 0, -from)); b.H = Math.Max(b.H, i.Box.Bottom - from); }
            else { a.I.Add(new Item { Box = new(i.Box.X, i.Box.Y, i.Box.Width, Math.Max(0, Math.Min(h, from) - i.Box.Y)), Bd = i.Bd, Shade = i.Shade, C = i.C }); b.I.Add(new Item { Box = new(i.Box.X, 0, i.Box.Width, i.Box.Bottom - from), Bd = i.Bd, Shade = i.Shade, C = i.C }); }
        }
        return (a, b);
    }
    static Item Shift(Item i, double dx, double dy) => new() { L = i.L, X = i.X + dx, Y = i.Y + dy, H = i.H, Box = i.L == null ? new(i.Box.X + dx, i.Box.Y + dy, i.Box.Width, i.Box.Height) : default, C = i.C, T = i.T, Row = i.Row, Rep = i.Rep, Bd = i.Bd, Shade = i.Shade, RowBox = i.RowBox };

    /* ── 表格 ── */
    sealed class Tm { public Table T = null!; public double[] W = [], X = [], H = []; public Dictionary<Cell, Frag> F = []; public Dictionary<Cell, (double Y, int From)> Open = []; }
    Tm Measure(Table t, double avail, double pitch, double k)
    {
        var m = new Tm { T = t, W = t.Grid.Select(g => g * k).ToArray(), H = new double[t.Rows.Count] }; double s = m.W.Sum(); if (s < 1) { int n = Math.Max(1, t.Rows.Max(r => r.Cells.Sum(c => c.ColSpan))); m.W = Enumerable.Repeat(avail / n, n).ToArray(); } else if (s > avail * 1.12 && d.Kind == Kind.Docx) { for (int i = 0; i < m.W.Length; i++) m.W[i] *= avail * 1.02 / s; }
        m.X = new double[m.W.Length + 1]; for (int i = 0; i < m.W.Length; i++) m.X[i + 1] = m.X[i] + m.W[i];
        foreach (var r in t.Rows) { foreach (var c in r.Cells) { if (c.Merged) continue; ct.ThrowIfCancellationRequested(); var pd = c.Pad ?? t.Pad; double w = Cw(m, c) - (pd[1] + pd[3]) * k; var f = Flow(c.Blocks, Math.Max(8, w), 0, k: k); if (d.Kind == Kind.Xlsx && !c.Wrap && f.I.Count > 1) f = OneLine(m, c, r, w); m.F[c] = f; double h = f.H + (pd[0] + pd[2]) * k + 1; if (c.RowSpan <= 1) m.H[r.Index] = Math.Max(m.H[r.Index], h); } m.H[r.Index] = r.Exact ? r.H * k : Math.Max(m.H[r.Index], Math.Max(r.H * k, 6)); }
        foreach (var (c, f) in m.F) if (c.RowSpan > 1) { var pd = c.Pad ?? t.Pad; int e = Math.Min(t.Rows.Count, c.Row.Index + c.RowSpan); double h = 0; for (int i = c.Row.Index; i < e; i++) h += m.H[i]; double need = f.H + (pd[0] + pd[2]) * k + 1; if (need > h) m.H[e - 1] += need - h; }
        return m;
    }
    /// <summary>表格文件中不换行的长文字：单行显示，可以占用右侧的空单元格，再长就截断</summary>
    Frag OneLine(Tm m, Cell c, Row r, double w) { var p = (Para)c.Blocks[0]; double room = w; foreach (var n in r.Cells.Where(x => x.Col >= c.Col + c.ColSpan).OrderBy(x => x.Col)) { if (n.Text != "") break; room += Cw(m, n); } var jc = p.P.Jc; p.P.Jc = "left"; var ln = Lines(p, 1e5, 0)[0]; p.P.Jc = jc; while (ln.E > ln.S + 1 && ln.X[ln.E - 1 - ln.S] + ln.A[ln.E - 1].Adv > room + 2) ln.E--; var f = new Frag { H = ln.H }; f.I.Add(new() { L = ln, H = ln.H }); return f; }
    static double Cw(Tm m, Cell c) => m.X[Math.Min(m.W.Length, c.Col + c.ColSpan)] - m.X[Math.Min(m.W.Length, c.Col)];
    /// <summary>放置一行；h 为本页内的高度，cut 大于 0 表示这一行从中间断开</summary>
    void Place(List<Item> o, Tm m, int r, double x, double y, double h, double cut, bool rep)
    {
        var row = m.T.Rows[r]; double right = m.W.Length > 0 ? m.X[^1] : 0; o.Add(new() { T = m.T, Row = rep ? -2 : r, Box = new(x, y, right, h), Rep = rep });
        foreach (var c in row.Cells)
        {
            if (c.Merged) continue; double cx = x + m.X[Math.Min(m.W.Length, c.Col)], cw = Cw(m, c); if (cw <= 0) continue; if (c.RowSpan > 1 && !rep) { m.Open[c] = (y, r); continue; } Box(o, m, c, m.F[c], cx, y, cw, h, rep, cut > 0);
        }
        foreach (var (c, (y0, _)) in m.Open.ToList()) if (c.Row.Index + c.RowSpan - 1 == r && cut <= 0) { Box(o, m, c, m.F[c], x + m.X[c.Col], y0, Cw(m, c), y + h - y0, false, false); m.Open.Remove(c); }
    }
    static void Box(List<Item> o, Tm m, Cell c, Frag f, double x, double y, double w, double h, bool rep, bool top)
    {
        var pd = c.Pad ?? m.T.Pad; o.Add(new() { C = c, Box = new(x, y, w, h), Bd = c.Bd, Shade = c.Shade, Rep = rep }); double dy = pd[0] + (top ? 0 : Math.Max(0, h - pd[0] - pd[2] - f.H) * (c.VAlign is "center" ? .5 : c.VAlign == "bottom" ? 1 : 0)); foreach (var i in f.I) { var s = Shift(i, x + pd[3], y + dy); s.Rep = rep; if (s.C == null) s.C = c; o.Add(s); }
    }
    void CloseSpans(List<Item> o, Tm m, double x, double y, int row) { foreach (var (c, (y0, _)) in m.Open.ToList()) { var (a, b) = Cut(m.F[c], Math.Max(0, y - y0 - 2)); Box(o, m, c, a.I.Count > 0 ? a : new(), x + m.X[c.Col], y0, Cw(m, c), y - y0, false, false); if (row >= c.Row.Index + c.RowSpan - 1) m.Open.Remove(c); else m.F[c] = b; } }

    /* ── 分页 ── */
    sealed class Pg { public Sect S = null!; public int No; public bool First, Natural; public List<Item> I = []; public double Top, Bottom, NoteH; public List<(string No, Frag F)> Notes = []; public Dictionary<Item, int> Dummy = []; }
    readonly List<Pg> pgs = []; readonly Dictionary<Para, List<Ln>> cache = []; Pg cur = null!; double y, colTop; int col, no; bool top;
    double Fw(Sect s) => Math.Max(40, (s.W - s.Ml - s.Mr - s.ColGap * (s.Cols - 1)) / s.Cols); double Fx(Sect s) => s.Ml + col * (Fw(s) + s.ColGap); double Limit => cur.Bottom - cur.NoteH;
    void NewPage(Sect s, bool natural, bool first)
    {
        ct.ThrowIfCancellationRequested(); no = first && s.PgStart is { } st ? st : no + 1; double hh = 0, fh = 0; var hd = first && s.TitlePg ? s.Head1 : s.Head; var ft = first && s.TitlePg ? s.Foot1 : s.Foot; if (hd.Count > 0) hh = Flow(hd, s.W - s.Ml - s.Mr, 0).H; if (ft.Count > 0) fh = Flow(ft, s.W - s.Ml - s.Mr, 0).H;
        cur = new Pg { S = s, No = no, First = first, Natural = natural, Top = Math.Max(s.Mt, hh > 0 ? s.Hd + hh : 0), Bottom = s.H - Math.Max(s.Mb, fh > 0 ? s.Fd + fh : 0) }; if (cur.Bottom - cur.Top < 60) { cur.Top = 36; cur.Bottom = s.H - 36; } pgs.Add(cur); y = colTop = cur.Top; col = 0; top = true; if (pgs.Count > 3000) throw new BadFileException("文档页数过多，无法完成排版", "请把文档拆分后再检查。");
    }
    void Next(bool natural) { if (natural && col + 1 < cur.S.Cols) { col++; y = colTop; top = true; return; } NewPage(cur.S, natural, false); }
    List<Ln> Get(Para p, Sect s) { if (!cache.TryGetValue(p, out var l)) cache[p] = l = Lines(p, Fw(s), s.Pitch); return l; }
    void Body()
    {
        var bs = d.Body; if (d.Sects.Count == 0) d.Sects.Add(new()); int sec = -1; hints = d.Paras.Where(p => p.Region != "head").Sum(p => p.Runs.Count(r => r.Break == 2)); Para? prev = null;
        for (int bi = 0; bi < bs.Count; bi++)
        {
            var b = bs[bi]; int si = Math.Clamp(b.Sec, 0, d.Sects.Count - 1); if (si != sec) { var s = d.Sects[si]; if (cur != null && s.Continuous && Math.Abs(s.W - cur.S.W) < 1 && Math.Abs(s.H - cur.S.H) < 1) { double low = cur.I.Count == 0 ? cur.Top : cur.I.Max(i => i.L != null ? i.Y + i.H : i.Box.Bottom); y = colTop = Math.Max(y, col > 0 ? low : y); col = 0; cur.S = pgs.Count > 0 && cur.I.Count == 0 ? s : Merge(cur.S, s); } else NewPage(s, false, true); sec = si; }
            if (b is Para p) { Put(p, bi, prev); prev = p; } else if (b is Table t) { Put(t, bi); prev = null; }
        }
        var ends = d.Notes.Where(n => n.Key >= 100000 && d.Paras.Any(p => p.Runs.Any(r => r.Note == n.Key.ToString()))).ToList(); if (ends.Count > 0) { int n = 0; foreach (var (_, v) in ends) { var fr = Flow(NoteBlocks((++n).ToString(), v), Fw(cur!.S), 0); if (y + fr.H > Limit) Next(true); foreach (var i in fr.I) cur!.I.Add(Shift(i, Fx(cur.S), y)); y += fr.H; } }
        if (pgs.Count == 0) NewPage(d.Sects[0], false, true); for (int i = 0; i < pgs.Count; i++) Emit(pgs[i], i);
    }
    static Sect Merge(Sect page, Sect n) => new() { W = page.W, H = page.H, Mt = page.Mt, Mb = page.Mb, Hd = page.Hd, Fd = page.Fd, Ml = n.Ml, Mr = n.Mr, Cols = n.Cols, ColGap = n.ColGap, Pitch = n.Pitch, Head = page.Head, Foot = page.Foot, Head1 = page.Head1, Foot1 = page.Foot1, TitlePg = page.TitlePg, PgFmt = page.PgFmt };
    static List<Block> NoteBlocks(string n, List<Block> v) { if (v.FirstOrDefault() is Para p && p.Label == null) { p.Label = n; p.LabelTab = false; } return v; }
    int hints; double Used => y - colTop;
    /// <summary>后面不远处是否有 Word 留下的分页位置；有则允许本页略微排满，与 Word 的分页保持一致</summary>
    bool Near(int bi, int li, double budget)
    {
        if (hints <= 0) return false; double h = 0; for (; bi < d.Body.Count; bi++, li = 0) { if (d.Body[bi] is Para p) { var l = Get(p, cur.S); h += li == 0 ? Before(p.P, cur.S.Pitch, 1) : 0; for (; li < l.Count; li++) { if (l[li].Hint || l[li].Break) return true; h += l[li].H; if (h > budget) return false; } if (bi + 1 < d.Body.Count && (d.Body[bi + 1].Sec != p.Sec || d.Body[bi + 1] is Para { P.PageBreakBefore: true })) return true; } else return d.Body[bi] is Table t && RowHint(t, 0); } return true;
    }
    static bool RowHint(Table t, int r) { if (r >= t.Rows.Count) return false; foreach (var c in t.Rows[r].Cells) if (c.Paras.FirstOrDefault() is { } p) foreach (var q in p.Runs) { if (q.Break == 2) return true; if (q.Text.Length > 0) break; } return false; }
    double Slack => (cur.Bottom - cur.Top) * .08;
    void Put(Para p, int bi, Para? prev)
    {
        var s = cur.S; if (p.P.PageBreakBefore && (cur.I.Count > 0 || !top)) NewPage(s, false, false); var l = Get(p, s); if (l.Count == 0) return;
        if (p.P.KeepNext && !top && bi + 1 < d.Body.Count && hints == 0) { double h = Before(p.P, s.Pitch, 1) + l.Sum(x => x.H) + After(p.P, s.Pitch, 1); int q = bi + 1; while (q < d.Body.Count && d.Body[q] is Para { P.KeepNext: true } m && q < bi + 4) { h += Get(m, s).Sum(x => x.H); q++; } if (q < d.Body.Count) h += d.Body[q] is Para n ? Get(n, s)[0].H : 24; if (y + h > Limit && h < (cur.Bottom - cur.Top) * .5) Next(true); }
        bool ctx = prev != null && p.P.ContextSp && prev.Style == p.Style; if (!ctx && !(top && cur.Natural)) y += Before(p.P, s.Pitch, 1);
        for (int i = 0; i < l.Count; i++)
        {
            var ln = l[i]; if (ln.Hint) { hints--; if (Used > (cur.Bottom - cur.Top) * (cur.Natural ? .35 : .04) && !top) { Next(false); cur.Natural = true; } }
            double nh = 0; List<(string, Frag)>? nf = null; foreach (var id in ln.Notes ?? []) if (int.TryParse(id, out var nid) && nid < 100000 && d.Notes.TryGetValue(nid, out var nb)) { var fr = Flow(NoteBlocks(l[i].A.First(a => a.Note == id).R.Text, nb), Fw(s), 0); (nf ??= []).Add((id, fr)); nh += fr.H + (cur.Notes.Count + nf.Count == 1 ? 8 : 0); }
            if (y + ln.H + nh > Limit + .5 && !top) { bool ok = y + ln.H + nh <= Limit + Slack && Near(bi, i, Limit + Slack - y - nh); if (!ok) { Next(true); nh = nf?.Sum(x => x.Item2.H) + 8 ?? 0; } }
            if (nf != null) { cur.Notes.AddRange(nf); cur.NoteH += nh; } cur.I.Add(new() { L = ln, X = Fx(s), Y = y, H = ln.H }); y += ln.H; top = false;
            if (ln.Break) { bool tail = i == l.Count - 1; if (!tail || bi + 1 < d.Body.Count) NewPage(cur.S, false, false); if (tail) return; }
        }
        y += After(p.P, s.Pitch, 1);
    }
    void Put(Table t, int bi)
    {
        var s = cur.S; var m = Measure(t, Fw(s), s.Pitch, 1); if (t.Rows.Count == 0) return; double x = TableX(t, Fw(s), m.W.Sum()); int heads = t.Rows.TakeWhile(r => r.Header).Count(); if (heads == t.Rows.Count) heads = 0; double hh = m.H.Take(heads).Sum();
        void Break(int r, bool natural) { CloseSpans(cur.I, m, Fx(s) + x, y, r - 1); Next(natural); if (!natural) cur.Natural = true; if (heads > 0 && r >= heads && hh < (cur.Bottom - cur.Top) * .5) for (int h = 0; h < heads; h++) { Place(cur.I, m, h, Fx(s) + x, y, m.H[h], 0, true); y += m.H[h]; } foreach (var c in m.Open.Keys.ToList()) m.Open[c] = (y, r); }
        for (int r = 0; r < t.Rows.Count; r++)
        {
            ct.ThrowIfCancellationRequested(); if (RowHint(t, r)) { hints--; if (Used > (cur.Bottom - cur.Top) * (cur.Natural ? .35 : .04) && !top) Break(r, false); } double h = m.H[r]; var row = t.Rows[r];
            if (y + h > Limit + .5 && !top)
            {
                double acc = 0; bool near = false; if (hints > 0) for (int q = r; q <= t.Rows.Count; q++) { if (q > r && (q < t.Rows.Count ? RowHint(t, q) : Near(bi + 1, 0, Limit + Slack - y - acc))) { near = true; break; } if (q == t.Rows.Count) break; acc += m.H[q]; if (y + acc > Limit + Slack) break; }
                if (!near) { double left = Limit - y; if (h > 60 && left > 40 && !row.CantSplit && !row.Exact && r >= heads && row.Cells.All(c => c.Merged || c.RowSpan == 1) || h > cur.Bottom - cur.Top - hh) { Split(r, left); if (m.H[r] <= 0) continue; } else Break(r, true); h = m.H[r]; }
            }
            while (h > Limit - y + .5 && top == false && h > cur.Bottom - cur.Top - hh && !row.Exact) { double b4 = m.H[r]; Split(r, Limit - y); h = m.H[r]; if (h >= b4) break; }
            if (top && h > Limit - y + .5 && !row.Exact) while (h > Limit - y + .5) { double b4 = h; Split(r, Limit - y); h = m.H[r]; if (h >= b4 || h <= 0) break; }
            if (h <= 0) continue; Place(cur.I, m, r, Fx(s) + x, y, h, 0, false); y += h; top = false;
        }
        CloseSpans(cur.I, m, Fx(s) + x, y, t.Rows.Count - 1);
        void Split(int r, double left)
        {
            var row = t.Rows[r]; var keep = new Dictionary<Cell, Frag>(); double rest = 0; bool any = false; foreach (var c in row.Cells) { if (c.Merged || !m.F.TryGetValue(c, out var f)) continue; var pd = c.Pad ?? t.Pad; var (a, b) = Cut(f, left - pd[0] - pd[2] - 1); any |= a.I.Count > 0; keep[c] = b; m.F[c] = a; if (b.I.Count > 0) rest = Math.Max(rest, b.H + pd[0] + pd[2] + 1); }
            if (!any && !top) { foreach (var (c, b) in keep) m.F[c] = b; Break(r, true); m.H[r] = Math.Max(rest, 6); return; } Place(cur.I, m, r, Fx(s) + x, y, left, 1, false); y += left; top = false; foreach (var (c, b) in keep) m.F[c] = b; m.H[r] = rest; if (rest > 0) Break(r, true);
        }
    }

    /* ── 绘制 ── */
    void Emit(Pg g, int ix)
    {
        ct.ThrowIfCancellationRequested(); var s = g.S; var pl = new PageL { W = s.W, H = s.H }; var bg = new DrawingGroup(); var fg = new DrawingGroup(); using (var b = bg.Open()) using (var f = fg.Open())
        {
            double lim = g.Bottom - g.NoteH, end = g.I.Count == 0 ? 0 : g.I.Max(i => i.L != null ? i.Y + i.H : i.Box.Bottom), k = end > lim + .5 && end < lim * 1.12 ? (lim - g.Top) / (end - g.Top) : 1; double Fy(double v) => k == 1 ? v : g.Top + (v - g.Top) * k; Draw(g.I, b, f, pl, Fy);
            if (g.Notes.Count > 0) { double ny = g.Bottom - g.NoteH + 4; f.DrawRectangle(Ink, null, new Rect(s.Ml, ny - 1, 130, .5)); ny += 4; foreach (var (_, fr) in g.Notes) { Draw(fr.I.Select(i => Shift(i, s.Ml, ny)).ToList(), b, f, pl, v => v); ny += fr.H; } }
            var hd = g.First && s.TitlePg ? s.Head1 : s.Head; var ft = g.First && s.TitlePg ? s.Foot1 : s.Foot; double hw = s.W - s.Ml - s.Mr; if (hd.Count > 0) { var fr = Flow(hd, hw, 0, g.No, pgs.Count, s.PgFmt); Draw(fr.I.Select(i => Shift(i, s.Ml, s.Hd)).ToList(), b, f, pl, v => v); } if (ft.Count > 0) { var fr = Flow(ft, hw, 0, g.No, pgs.Count, s.PgFmt); Draw(fr.I.Select(i => Shift(i, s.Ml, s.H - s.Fd - fr.H)).ToList(), b, f, pl, v => v); }
            Notes(pl, b, f);
        }
        pl.Blank = pgs.Count > 1 && !g.I.Any(i => i.L is { } l && (l.HasImg || Enumerable.Range(l.S, l.E - l.S).Any(j => l.A[j].K is K.Latin or K.Cjk && l.A[j].Cp != 0x3000 && l.A[j].Cp != 0x200B)) || i.T != null) && g.Notes.Count == 0; Done(pl, bg, fg);
    }
    void Done(PageL pl, params DrawingGroup[] g) { var a = new DrawingGroup(); foreach (var x in g) a.Children.Add(x); a.Freeze(); pl.Art = a; res.Pages.Add(pl); }
    /// <summary>页边的批注气泡与被批注文字的底色</summary>
    void Notes(PageL pl, DrawingContext b, DrawingContext f)
    {
        double last = 24; foreach (var c in d.Comments)
        {
            var ls = pl.Lines.Where(l => l.Para == c.Para && l.Start < Math.Max(c.End, c.Start + 1) && l.Start + l.Len > c.Start).ToList(); if (ls.Count == 0) continue; foreach (var l in ls) { int s = Math.Max(c.Start, l.Start) - l.Start, e = Math.Min(Math.Max(c.End, c.Start + 1), l.Start + l.Len) - l.Start; if (e > s) b.DrawRectangle(Anchor, null, new Rect(l.Edge[s], l.TY, Math.Max(2, l.Edge[e] - l.Edge[s]), l.TH)); } if (d.P(c.Para) is { } p && ls[0].Start > c.Start && ls[0].Start > 0) continue;
            const double w = 75; var ft = new FormattedText((c.Author != "" ? c.Author + "\n" : "") + c.Text, CultureInfo.GetCultureInfo("zh-CN"), FlowDirection.LeftToRight, new Typeface("Microsoft YaHei"), 7.9, NoteInk, 1) { MaxTextWidth = w - 11, MaxLineCount = 9, Trimming = TextTrimming.CharacterEllipsis, LineHeight = 11.4 }; if (c.Author != "") ft.SetFontWeight(FontWeights.SemiBold, 0, c.Author.Length);
            double y0 = Math.Min(Math.Max(last, ls[0].TY - 4), pl.H - ft.Height - 20), x0 = pl.W - w - 6; f.DrawRoundedRectangle(NoteBg, new Pen(NoteLine, .75), new Rect(x0, y0, w, ft.Height + 8), 3, 3); f.DrawText(ft, new Point(x0 + 5.5, y0 + 4)); last = y0 + ft.Height + 12;
        }
    }
    void Draw(List<Item> l, DrawingContext b, DrawingContext f, PageL pl, Func<double, double> fy)
    {
        foreach (var i in l) if (i.L == null)
            {
                double t = fy(i.Box.Top), e = fy(i.Box.Bottom); var r = new Rect(i.Box.X, t, Math.Max(0, i.Box.Width), Math.Max(0, e - t)); if (i.T != null) { if (i.Row >= 0) pl.Rows.Add((i.T.Id, i.Row, r)); continue; }
                if (ColHex(i.Shade) is { } sh && i.Shade != "FFFFFF") b.DrawRectangle(sh, null, r); if (i.Bd is { } q) { double z; if ((z = q[0] * .75) > 0) f.DrawRectangle(Grid, null, new(r.X - z / 2, r.Y - z / 2, r.Width + z, z)); if ((z = q[2] * .75) > 0) f.DrawRectangle(Grid, null, new(r.X - z / 2, r.Bottom - z / 2, r.Width + z, z)); if ((z = q[3] * .75) > 0) f.DrawRectangle(Grid, null, new(r.X - z / 2, r.Y, z, r.Height)); if ((z = q[1] * .75) > 0) f.DrawRectangle(Grid, null, new(r.Right - z / 2, r.Y, z, r.Height)); }
            }
        foreach (var i in l) if (i.L is { } ln) Line(ln, i.X, fy(i.Y), i.H, b, f, i.Rep ? null : pl);
    }
    static double Base(Ln l, double y, double h) => l.HasImg && l.ImgH >= l.Size ? y + h - Math.Max(1, l.Size * .14) : y + (h - l.Size) / 2 + l.Size * .86;
    void Line(Ln l, double ox, double y, double h, DrawingContext b, DrawingContext f, PageL? pl)
    {
        double bl = Base(l, y, h), sz = l.Size > 0 ? l.Size : 10; int i = l.S; var a = l.A;
        while (i < l.E)
        {
            var c = a[i]; double x = ox + l.X[i - l.S]; if (c.K == K.Img) { var r = new Rect(x, bl - c.Up, c.Adv, c.Up); if (c.Img != null) f.DrawImage(c.Img, r); else { f.DrawRectangle(null, new Pen(NoteLine, .5), r); } i++; continue; }
            if (c.K == K.Tab) { if (l.Dots?.Contains(i) == true && c.F!['.'] is { Gi: not 0 } dot) { double w = dot.Adv * c.Size * 1.6; int n = (int)((c.Adv - 2) / w); if (n > 0) f.DrawGlyphRun(c.Col, new GlyphRun(c.F.G, 0, false, c.Size, 1, Enumerable.Repeat(dot.Gi, n).ToArray(), new Point(x + c.Adv - n * w, bl), Enumerable.Repeat(w, n).ToArray(), null, Enumerable.Repeat('.', n).ToArray(), null, null, null, null)); } Deco(c, x, x + c.Adv); i++; continue; }
            if (c.F == null || c.G == 0 && c.Cp == 0x200B || c.K is K.NewLine or K.PageBreak or K.Hint) { i++; continue; }
            int j = i + 1; while (j < l.E && a[j].F == c.F && a[j].K is K.Latin or K.Cjk or K.Space && a[j].F == c.F && a[j].Size == c.Size && a[j].Up == c.Up && a[j].Col == c.Col && a[j].Cp != 0x200B && a[j].R.F.U == c.R.F.U && a[j].R.F.Rev == c.R.F.Rev && a[j].R.F.Strike == c.R.F.Strike && a[j].R.F.Shade == c.R.F.Shade && a[j].Cp < 65536 && c.Cp < 65536) j++;
            int m = j - i; var gi = new ushort[m]; var ad = new double[m]; var ch = new char[c.Cp > 65535 ? 2 : m]; for (int q = 0; q < m; q++) { gi[q] = a[i + q].G; ad[q] = q + 1 < m ? l.X[i + q + 1 - l.S] - l.X[i + q - l.S] : a[i + q].Adv; if (ch.Length == m && c.Cp < 65536) ch[q] = (char)a[i + q].Cp; } if (c.Cp > 65535) char.ConvertFromUtf32(c.Cp).CopyTo(ch);
            double e = x + ad.Sum(); if (ColHex(c.R.F.Shade) is { } sh) b.DrawRectangle(sh, null, new Rect(x, bl - c.Size * .9, e - x, c.Size * 1.15)); f.DrawGlyphRun(c.Col, new GlyphRun(c.F.G, 0, false, c.Size, 1, gi, new Point(x, bl - c.Up), ad, null, ch, null, c.Cp > 65535 ? new ushort[] { 0, 0 } : null, null, null)); Deco(c, x, e); i = j;
        }
        void Deco(in At c, double x, double e) { double t = Math.Max(.5, c.Size / 18); if (c.R.F.U || c.R.F.Rev == 1) f.DrawRectangle(c.Col, null, new Rect(x, bl + c.Size * .14, Math.Max(0, e - x), t)); if (c.R.F.Strike || c.R.F.Rev == 2) f.DrawRectangle(c.Col, null, new Rect(x, bl - c.Size * .3, Math.Max(0, e - x), t)); }
        if (l.P.P.BottomBorder && l.E >= a.Count) f.DrawRectangle(Grid, null, new Rect(ox, y + h + 2, Math.Max(10, pl != null && l.P.Region == "head" ? pl.W - ox * 2 : l.W), .6));
        if (pl == null || l.P.Id < 0) return; int n0 = l.SrcEnd - l.Src; var ed = new double[n0 + 1]; Array.Fill(ed, double.NaN); double lastX = ox + l.X0; for (int q = l.S; q < l.E; q++) { var c = a[q]; double x = ox + l.X[q - l.S]; if (c.Src >= l.Src && c.Src < l.SrcEnd) { ed[c.Src - l.Src] = x; for (int z = 1; z <= c.Len && c.Src - l.Src + z <= n0; z++) ed[c.Src - l.Src + z] = x + (c.K == K.NewLine ? 0 : c.Adv); lastX = x + c.Adv; } } double run = ox + l.X0; for (int q = 0; q <= n0; q++) if (double.IsNaN(ed[q])) ed[q] = run; else run = ed[q];
        pl.Lines.Add(new() { Para = l.P.Id, Start = l.Src, Len = n0, X = ox + l.X0, Y = y, W = l.W - l.X0, H = h, TY = bl - sz * .86 - sz * .14, TH = sz * 1.28, Edge = ed });
    }

    /* ── 表格文件、演示文稿与 PDF ── */
    void Sheets()
    {
        var gray = Fz(new SolidColorBrush(Color.FromRgb(0xF2, 0xF2, 0xF2))); var gi = new RunFmt { Ea = "微软雅黑", Latin = "Microsoft YaHei", Size = 9, Color = "666666" }; string Name(int c) { var s = ""; for (c++; c > 0; c = (c - 1) / 26) s = (char)('A' + (c - 1) % 26) + s; return s; }
        foreach (var t in d.Body.OfType<Table>())
        {
            const double Mx = 48, My = 42, Rh = 30, Ch = 20; t.Pad = [1.5, 4, 1.5, 4]; var m = Measure(t, 1e6, 0, 1); double tw = m.W.Sum(), W = Math.Max(842.25, tw + Rh + Mx * 2), H = 595.5; double k = W > 1500 ? 1 : 1; int r = 0; do
            {
                var pl = new PageL { W = W, H = H, Sheet = t.Sheet }; var bg = new DrawingGroup(); var fg = new DrawingGroup(); var its = new List<Item>(); double y = My; int r0 = r; using (var b = bg.Open()) using (var f = fg.Open())
                {
                    void Lab(string s, Rect q) { if (q.Width < 4 || q.Height < 4) return; b.DrawRectangle(gray, null, q); f.DrawRectangle(null, new Pen(Grid, .5) { }, q); var p = new Para { Id = -1, P = new() { Jc = "center" }, Runs = [new() { Text = s, F = gi, Start = 0 }], Text = s }; var ln = Lines(p, q.Width, 0)[0]; Line(ln, q.X, q.Y, q.Height, b, f, null); }
                    Lab("", new(Mx, y, Rh, Ch)); for (int c = 0; c < m.W.Length; c++) Lab(Name(c), new(Mx + Rh + m.X[c], y, m.W[c], Ch)); y += Ch;
                    while (r < t.Rows.Count) { double h = t.Rows[r].H < 0 ? 0 : Math.Max(14, t.Rows[r].H > 0 && !t.Rows[r].Cells.Any(c => c.Wrap) ? t.Rows[r].H : m.H[r]); if (y + h > H - 72 && r > r0) break; if (h > 0) { Lab((r + 1).ToString(), new(Mx, y, Rh, h)); Place(its, m, r, Mx + Rh, y, h, 0, false); y += h; } r++; }
                    CloseSpans(its, m, Mx + Rh, y, t.Rows.Count);
                    Draw(its, b, f, pl, v => v); double tx = Mx, ty = H - 58; for (int q = 0; q < d.Sheets.Count; q++) { var (n, hid) = d.Sheets[q]; var s = hid ? n + "（已隐藏）" : n; var p = new Para { Id = -1, Runs = [new() { Text = s, F = gi with { Size = 9.75, Color = q == t.Sheet ? "1B1B1B" : "666666" }, Start = 0 }], Text = s }; var ln = Lines(p, 1e5, 0)[0]; var bx = new Rect(tx, ty, ln.W + 24, 22); if (bx.Right > W - 20) break; var pen = new Pen(q == t.Sheet ? Grid : ColHex("BBBBBB"), .75); if (hid) pen.DashStyle = new DashStyle([3, 3], 0); f.DrawRectangle(null, pen, bx); if (q == t.Sheet) f.DrawRectangle(ColHex("1D7044"), null, new Rect(bx.X, bx.Y, bx.Width, 1.5)); Line(ln, tx + 12, ty, 22, b, f, null); pl.Tabs.Add((n, bx)); tx += bx.Width + 2; }
                }
                Done(pl, bg, fg);
            } while (r < t.Rows.Count && res.Pages.Count < 2000);
        }
        if (res.Pages.Count == 0) { res.Pages.Add(new() { W = 842.25, H = 595.5, Blank = true, Art = Fz(new DrawingGroup()) }); }
    }
    void Slides()
    {
        double W = d.Sects[0].W, H = d.Sects[0].H; foreach (var s in d.Slides)
        {
            ct.ThrowIfCancellationRequested(); var pl = new PageL { W = W, H = H }; var bg = new DrawingGroup(); var fg = new DrawingGroup(); using (var b = bg.Open()) using (var f = fg.Open())
            {
                if (ColHex(s.Bg) is { } c) b.DrawRectangle(c, null, new Rect(0, 0, W, H)); foreach (var h in s.Shapes)
                {
                    if (ColHex(h.Fill) is { } fi) f.DrawRectangle(fi, null, new Rect(h.X, h.Y, h.W, Math.Max(1, h.H))); if (h.Img != null) { if (Img(h.Img) is { } im) f.DrawImage(im, new Rect(h.X, h.Y, h.W, Math.Max(1, h.H))); continue; } if (h.Blocks.Count == 0) continue; bool tb = h.Blocks[0] is Table; double pad = tb ? 0 : 7.2, k = 1; Frag fr = new(); for (int n = 0; n < 7; n++, k *= .9) { fr = Flow(h.Blocks, Math.Max(20, h.W - pad * 2), 0, k: k); if (h.H < 10 || fr.H <= h.H + 2 || tb) break; }
                    double dy = tb ? 0 : Math.Max(3.6, (h.H - fr.H) * (h.VAlign == "center" ? .5 : h.VAlign == "bottom" ? 1 : 0)); Draw(fr.I.Select(i => Shift(i, h.X + pad, h.Y + dy)).ToList(), b, f, pl, v => v);
                }
            }
            pl.Blank = d.Slides.Count > 1 && s.Shapes.Count == 0; Done(pl, bg, fg);
        }
        if (res.Pages.Count == 0) res.Pages.Add(new() { W = W, H = H, Blank = true, Art = Fz(new DrawingGroup()) });
    }
    void PdfPages()
    {
        for (int i = 0; i < d.PdfPages; i++) { var (w, h) = d.PdfSize[i]; res.Pages.Add(new() { W = w, H = h, Pdf = i }); }
        const double q = .75; foreach (var p in d.Paras) if (p.Chars is { Length: > 0 } c)
            {
                int s = 0; while (s < c.Length)
                {
                    int e = s + 1; while (e < c.Length && c[e].Page == c[s].Page && c[e].X >= c[e - 1].X - 2 && Math.Abs(c[e].Y + c[e].H / 2 - c[e - 1].Y - c[e - 1].H / 2) < Math.Max(8, Math.Max(c[e].H, c[e - 1].H))) e++; float top = c[s..e].Where(x => x.H > 1).Select(x => x.Y).DefaultIfEmpty(c[s].Y).Min(), bot = c[s..e].Max(x => x.Y + x.H); var ed = new double[e - s + 1]; for (int z = s; z < e; z++) ed[z - s] = c[z].X * q; ed[e - s] = (c[e - 1].X + c[e - 1].W) * q;
                    res.Pages[c[s].Page].Lines.Add(new() { Para = p.Id, Start = s, Len = e - s, X = c[s].X * q, Y = top * q, W = ed[^1] - ed[0], H = (bot - top) * q, TY = top * q - 1.5, TH = (bot - top) * q + 3, Edge = ed }); s = e;
                }
            }
        for (int i = 0; i < d.PdfPages; i++) res.Pages[i].Blank = false;
    }
}

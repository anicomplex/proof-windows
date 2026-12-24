using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using Proof.Core;
using Proof.Layout;
namespace Proof.UI;

/// <summary>页面上的一处标记。指向整页的问题（Whole）只画边线，不给整页染色。</summary>
public sealed record Mark(Issue I, int Quote, int Page, Rect R, bool Row) { public bool Whole => Quote < I.Quotes.Count && I.Quotes[Quote].Loc.Special?.StartsWith("page:") == true; }
public static class Marks
{
    static readonly Dictionary<(string, byte), Brush> cache = []; public static Color Hue(Sev s) => Ui.Cl(s switch { Sev.Critical => "p-crit", Sev.Normal => "p-warn", _ => "p-info" });
    public static Brush Br(Color c, double a) { var k = (c.ToString(), (byte)(a * 255)); if (!cache.TryGetValue(k, out var b)) { b = new SolidColorBrush(Color.FromArgb(k.Item2, c.R, c.G, c.B)); b.Freeze(); cache[k] = b; } return b; }
    /// <summary>把所有问题换算成页面矩形。已应用的删除会使后面的位置前移。</summary>
    public static List<Mark> Of(Session s, DocLayout l, Doc d) { var o = new List<Mark>(); foreach (var i in s.Issues) for (int q = 0; q < i.Quotes.Count; q++) foreach (var (p, r, row) in l.Rects(Fixer.Map(i.Quotes[q].Loc, d))) o.Add(new(i, q, p, r, row)); return o; }
    /// <summary>k 为每 pt 对应的界面单位</summary>
    public static void Draw(DrawingContext d, IEnumerable<Mark> l, double k, Func<Issue, Status> st, string? active)
    {
        foreach (var m in l)
        {
            var s = st(m.I); bool on = m.I.Id == active; var r = new Rect(m.R.X * k, m.R.Y * k, m.R.Width * k, m.R.Height * k); if (s is Status.Ignored or Status.Always) { d.DrawRoundedRectangle(Brushes.Transparent, on ? new Pen(Br(Color.FromRgb(90, 105, 110), .7), 1.5) : null, r, 2, 2); continue; }
            bool ok = s is Status.Fixed or Status.Confirmed; var c = ok ? Ui.Cl("p-ok") : Hue(m.I.Sev); if (m.Whole) { if (on) d.DrawRoundedRectangle(null, new Pen(Br(c, .7), 1.5), r, 4, 4); continue; } if (on) d.DrawRoundedRectangle(Br(c, ok ? .08 : .24), new Pen(ok ? Br(Color.FromRgb(90, 105, 110), .7) : Br(c, .9), 1.5), Rect.Inflate(r, .75, .75), 2, 2); else { d.DrawRoundedRectangle(Br(c, ok ? .08 : m.Row ? .07 : .12), null, r, 2, 2); if (m.Row) d.DrawRectangle(Br(c, .7), null, new(r.X, r.Y, 3, r.Height)); else { double h = ok ? 1 : 2; d.DrawRectangle(Br(c, ok ? .55 : .75), null, new(r.X, r.Bottom - h, r.Width, h)); } }
        }
    }
}
/// <summary>一页内容。Office 文档为矢量绘制，PDF 按当前缩放渲染成位图。</summary>
public sealed class PageView : FrameworkElement
{
    public readonly PageL P; readonly Pdf.Handle? pdf; double k; BitmapSource? bmp; int pw; bool busy;
    public PageView(PageL p, Pdf.Handle? h, double scale) { P = p; pdf = h; Scale = scale; ClipToBounds = true; IsHitTestVisible = false; }
    public double Scale { get => k; set { k = value; Width = P.W * k; Height = P.H * k; InvalidateVisual(); } }
    protected override void OnRender(DrawingContext d)
    {
        var r = new Rect(0, 0, P.W * k, P.H * k); d.DrawRectangle(Brushes.White, null, r);
        if (P.Pdf >= 0) { if (bmp != null) d.DrawImage(bmp, r); int w = (int)Math.Clamp(Math.Ceiling(r.Width * VisualTreeHelper.GetDpi(this).DpiScaleX), 8, 5000); if (w != pw && !busy) _ = Load(w); }
        else if (P.Art != null) { d.PushTransform(new ScaleTransform(k, k)); d.DrawDrawing(P.Art); d.Pop(); }
        if (Theme.Dark) d.DrawRectangle(Marks.Br(Colors.Black, .07), null, r);
    }
    async Task Load(int w) { busy = true; int h = Math.Max(8, (int)Math.Round(w * P.H / P.W)); var b = pdf == null ? null : await Task.Run(() => Pdf.Render(pdf, P.Pdf, w, h)); busy = false; pw = w; if (b == null) return; bmp = BitmapSource.Create(w, h, 96, 96, PixelFormats.Bgr32, null, b, w * 4); bmp.Freeze(); InvalidateVisual(); }
}
public sealed class MarkView : FrameworkElement
{
    public List<Mark> L = []; public double K = 1; public Func<Issue, Status> St = _ => Status.Open; public string? Active; public Action<Mark>? Pick; public List<Rect> Hits = []; public Rect[]? Now; public bool Side = true;
    protected override void OnRender(DrawingContext d)
    {
        Rect Z(Rect r) => new(r.X * K, r.Y * K, r.Width * K, r.Height * K); foreach (var r in Hits) d.DrawRectangle(Marks.Br(Color.FromRgb(0xFF, 0xD0, 0x40), .45), null, Z(r)); if (Now != null) foreach (var r in Now) d.DrawRectangle(Marks.Br(Color.FromRgb(0xFF, 0x8A, 0x20), .6), null, Z(r)); Marks.Draw(d, L, K, St, Active);
        if (Side) foreach (var m in L.Where(m => St(m.I) == Status.Open)) d.DrawRoundedRectangle(Marks.Br(Marks.Hue(m.I.Sev), m.I.Id == Active ? 1 : .55), null, new(-9, m.R.Y * K, 4, Math.Max(14, m.R.Height * K)), 2, 2);
    }
    Mark? At(Point p) => L.Where(m => St(m.I) is Status.Open or Status.Fixed or Status.Confirmed || m.I.Id == Active).Where(m => new Rect(m.R.X * K - 1, m.R.Y * K - 1, m.R.Width * K + 2, m.R.Height * K + 2).Contains(p) || p.X < -3 && p.Y >= m.R.Y * K && p.Y <= m.R.Y * K + Math.Max(14, m.R.Height * K)).OrderBy(m => m.R.Width * m.R.Height).FirstOrDefault();
    protected override HitTestResult? HitTestCore(PointHitTestParameters h) => At(h.HitPoint) != null ? new PointHitTestResult(this, h.HitPoint) : null;
    protected override void OnMouseMove(MouseEventArgs e) { var m = At(e.GetPosition(this)); Cursor = m != null ? Cursors.Hand : null; ToolTip = m?.I.Title; }
    protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e) { if (At(e.GetPosition(this)) is { } m) { e.Handled = true; Pick?.Invoke(m); } }
}

/// <summary>文档预览：只创建可见的页面，长文档也能流畅滚动</summary>
public sealed class DocView : Grid
{
    const double Gap = 20, Pad = 20; readonly ScrollViewer sv; readonly Canvas body = new() { HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Top }, ruler = new() { Width = 12, HorizontalAlignment = HorizontalAlignment.Right, Margin = new(0, 4, 11, 4) }; readonly Dictionary<int, (Border Sh, PageView P, MarkView M)> live = []; readonly Border props = new(); double[] top = [], left = []; double k = 1, head; DocLayout? lay; Doc? doc; Session? s; List<Mark> marks = []; List<(int Page, Rect R)[]> hits = []; int hit = -1; string query = "";
    public Action<int>? OnPage; public Action<double>? OnZoom; public Action<int>? OnHits; int page = 1; public double Fit { get; private set; } = 1; public double Real => k * 72 / 96; (string? Id, int Q, int Page)? want;
    public DocView()
    {
        this.Ref(BackgroundProperty, "canvas"); ClipToBounds = true; sv = Ui.Scroll(body, true); sv.Focusable = true; sv.Name("文档预览"); Children.Add(sv); Children.Add(ruler); body.Children.Add(props); sv.ScrollChanged += (_, _) => View(); sv.SizeChanged += (_, _) => Layout(); ruler.SizeChanged += (_, _) => Ruler(); sv.PreviewMouseWheel += (_, e) => { if (Keyboard.Modifiers.HasFlag(ModifierKeys.Control)) { e.Handled = true; Wheel?.Invoke(e.Delta > 0 ? 1 : -1); } }; Loaded += (_, _) => { S.Goto += Go; Theme.Changed += Repaint; }; Unloaded += (_, _) => { S.Goto -= Go; Theme.Changed -= Repaint; };
    }
    public Action<int>? Wheel; void Repaint() { foreach (var (_, p, m) in live.Values) { p.InvalidateVisual(); m.InvalidateVisual(); } Ruler(); }
    public void Show(Session x)
    {
        bool swap = lay != x.Lay; s = x; if (swap) { bool same = doc != null && doc.Name == x.Doc.Name && lay != null; lay = x.Lay; doc = x.Doc; Clear(); marks = Marks.Of(x, lay, doc); if (query != "") Search(); if (!same) sv.ScrollToTop(); Layout(true); } else if (marks.Select(m => m.I).Distinct().Count() < x.Issues.Count(i => i.Quotes.Count > 0 && lay!.Rects(Fixer.Map(i.Quotes[0].Loc, doc!)).Count > 0)) marks = Marks.Of(x, lay!, doc!); Head(); Refresh();
    }
    void Clear() { foreach (var (a, b, c) in live.Values) { body.Children.Remove(a); body.Children.Remove(b); body.Children.Remove(c); } live.Clear(); }
    /// <summary>文档属性不在纸面上，用独立卡片呈现，使“作者信息”问题也有可定位的原文</summary>
    void Head()
    {
        var i = s!.Issues.FirstOrDefault(x => x.Quotes.Any(q => q.Loc.Special == "props")); double was = head; if (i == null) { props.Visibility = Visibility.Collapsed; head = 0; }
        else
        {
            var st = s.Status[i.Id]; bool on = S.Active == i.Id; var p = doc!.Props; string V(string v) => v == "" ? st == Status.Fixed ? "（已清除）" : "（空）" : v; var c = st is Status.Fixed or Status.Confirmed ? Ui.Cl("ok") : Ui.Cl(Ui.SevKey(i.Sev)); var t = new Border { CornerRadius = new(2), Padding = new(4, 1, 4, 1), Child = Ui.T($"作者：{V(p.Author)}　上次修改者：{V(p.LastBy)}{(p.Company != "" ? "　公司：" + p.Company : "")}", 12, null, 400, true) }; if (st is not (Status.Ignored or Status.Always)) { t.Background = Marks.Br(c, on ? .24 : .12); t.BorderBrush = Marks.Br(c, on ? .9 : .75); t.BorderThickness = on ? new(1.5) : new(0, 0, 0, st == Status.Open ? 2 : 1); }
            var b = new Tap(t, () => S.Focus(i.Id), null, null) { Radius = new(2) }.Name("文档属性"); props.Child = Ui.Box(Ui.Row(20, Ui.Row(8, Ui.I("FileCog", 15, "ink2"), Ui.T("文档属性", 12, null, 500, true)), b, p.Title != "" ? Ui.T("标题：" + p.Title, 12, "ink2", 400, true).Grow() : null), "surface", "line", 10, new(16, 8, 16, 8)); props.Visibility = Visibility.Visible; props.Width = Math.Max(420, lay!.Pages.Count > 0 ? lay.Pages[0].W * k : 420); head = 56;
        }
        if (was != head) Layout(true);
    }
    void Layout(bool force = false)
    {
        if (lay == null || sv.ActualWidth < 10) return; double vw = sv.ActualWidth, mw = lay.Pages.Count == 0 ? 595 : lay.Pages.Max(p => p.W); Fit = Math.Clamp((vw - 66) / (mw * 96 / 72), .3, 1.6); double nk = (S.Zoom > 0 ? S.Zoom : Fit) * 96 / 72; bool z = Math.Abs(nk - k) > 1e-6; if (!z && !force && top.Length == lay.Pages.Count && body.Tag is double bw && bw == vw) return; body.Tag = vw;
        double anchor = 0; int ap = 0; if (top.Length > 0 && top.Length == lay.Pages.Count) { ap = Math.Max(0, Array.FindLastIndex(top, t => t <= sv.VerticalOffset + sv.ViewportHeight * .3)); anchor = (sv.VerticalOffset + sv.ViewportHeight * .3 - top[ap]) / k; } double was = k; k = nk; double w = Math.Max(mw * k + 24, vw - 12), y = Pad + head; top = new double[lay.Pages.Count]; left = new double[top.Length]; for (int i = 0; i < top.Length; i++) { top[i] = y; left[i] = Math.Round((w - lay.Pages[i].W * k) / 2); y += Math.Round(lay.Pages[i].H * k) + Gap; }
        body.Width = w; body.Height = Math.Max(0, y - Gap + Pad); if (props.Visibility == Visibility.Visible) { props.Width = Math.Max(420, lay.Pages[0].W * k); Canvas.SetLeft(props, Math.Round((w - props.Width) / 2)); Canvas.SetTop(props, 14); }
        foreach (var (i, (sh, p, m)) in live) { p.Scale = k; m.K = k; Place(i, sh, p, m); m.InvalidateVisual(); } sv.UpdateLayout(); if (z && was != k && ap < top.Length && sv.VerticalOffset > 1) sv.ScrollToVerticalOffset(top[ap] + anchor * k - sv.ViewportHeight * .3); View(); Ruler(); if (z) OnZoom?.Invoke(k * 72 / 96); if (want is { } g) { want = null; Go(g.Id, g.Q, g.Page); }
    }
    void Place(int i, Border sh, PageView p, MarkView m) { sh.Width = p.Width; sh.Height = p.Height; foreach (var e in new FrameworkElement[] { sh, p, m }) { Canvas.SetLeft(e, left[i]); Canvas.SetTop(e, top[i]); } }
    void View()
    {
        if (lay == null || s == null || top.Length != lay.Pages.Count) return; double a = sv.VerticalOffset - 400, b = sv.VerticalOffset + sv.ViewportHeight + 400; foreach (var i in live.Keys.Where(i => top[i] > b + 600 || top[i] + lay.Pages[i].H * k < a - 600).ToList()) { var (x, y, z) = live[i]; body.Children.Remove(x); body.Children.Remove(y); body.Children.Remove(z); live.Remove(i); }
        for (int i = 0; i < top.Length; i++) { if (top[i] + lay.Pages[i].H * k < a || live.ContainsKey(i)) continue; if (top[i] > b) break; var sh = new Border().Ref(Border.BackgroundProperty, "paper").Ref(EffectProperty, "e2"); var p = new PageView(lay.Pages[i], s.Src.Pdf, k); var m = new MarkView { K = k, Pick = m => { S.Active = m.I.Id; S.Filter = "all"; S.Touch(); } }; live[i] = (sh, p, m); body.Children.Add(sh); body.Children.Add(p); body.Children.Add(m); Place(i, sh, p, m); Fill(i, m); }
        double mid = sv.VerticalOffset + sv.ViewportHeight * .4; int n = Math.Max(1, Array.FindLastIndex(top, t => t <= mid) + 1); if (sv.VerticalOffset > 1 && sv.VerticalOffset >= sv.ScrollableHeight - 1) n = top.Length; if (n != page) { page = n; OnPage?.Invoke(n); }
    }
    void Fill(int i, MarkView m) { m.L = marks.Where(x => x.Page == i + 1).ToList(); m.St = x => s!.Status.GetValueOrDefault(x.Id); m.Active = S.Active; m.Hits = hits.SelectMany(h => h).Where(h => h.Page == i + 1).Select(h => h.R).ToList(); m.Now = hit >= 0 && hit < hits.Count ? hits[hit].Where(h => h.Page == i + 1).Select(h => h.R).ToArray() : null; m.InvalidateVisual(); }
    void Refresh() { foreach (var (i, x) in live) Fill(i, x.M); Ruler(); }
    void Ruler()
    {
        ruler.Children.Clear(); if (s == null || top.Length == 0 || lay == null || top.Length != lay.Pages.Count || body.Height < 10) return; void Add(Issue i, double y) { bool on = i.Id == S.Active; var b = new Border { Width = on ? 12 : 8, Height = 4, CornerRadius = new(2), Background = Marks.Br(Marks.Hue(i.Sev), 1), Cursor = Cursors.Hand }.Tip($"{Report.SevName[(int)i.Sev]}：{i.Title}"); b.MouseLeftButtonDown += (_, _) => S.Focus(i.Id); Canvas.SetRight(b, 0); Canvas.SetTop(b, y / body.Height * Math.Max(0, ruler.ActualHeight - 4)); ruler.Children.Add(b); }
        foreach (var m in marks.Where(m => s.Status.GetValueOrDefault(m.I.Id) == Status.Open).DistinctBy(m => (m.I, m.Quote, m.Page)).Take(600)) Add(m.I, top[m.Page - 1] + m.R.Y * k);
    }
    void Go(string? id, int q, int pg)
    {
        if (lay == null || s == null || top.Length != lay.Pages.Count || sv.ViewportHeight < 10) { want = (id, q, pg); return; }
        if (id == null) { if (pg >= 1 && pg <= top.Length) To(pg == 1 ? 0 : top[pg - 1] - 12, null); return; } var i = s.Find(id); if (i == null || i.Quotes.Count == 0) return; q = Math.Clamp(q, 0, i.Quotes.Count - 1); if (i.Quotes[q].Loc.Special == "props") { To(0, null); return; }
        var l = marks.Where(m => m.I == i && m.Quote == q).ToList(); if (l.Count == 0) return; var f = l[0]; var r = l.Where(m => m.Page == f.Page).Select(m => m.R).Aggregate(Rect.Union); double y = top[f.Page - 1] + r.Y * k, h = r.Height * k, x = left[f.Page - 1] + r.X * k; To(y - Math.Max(40, (sv.ViewportHeight - Math.Min(h, sv.ViewportHeight * .6)) * .38), sv.ScrollableWidth > 1 ? x - Math.Max(16, (sv.ViewportWidth - r.Width * k) / 2) : null);
    }
    static readonly DependencyProperty Y = DependencyProperty.Register("ScrollY", typeof(double), typeof(DocView), new(0.0, (d, e) => ((DocView)d).sv.ScrollToVerticalOffset((double)e.NewValue)));
    void To(double y, double? x)
    {
        y = Math.Clamp(y, 0, Math.Max(0, sv.ScrollableHeight)); if (x is { } v) sv.ScrollToHorizontalOffset(v); double at = sv.VerticalOffset; BeginAnimation(Y, null); if (Math.Abs(y - at) > 900) sv.ScrollToVerticalOffset(at = y - Math.Sign(y - at) * 320); if (!Ui.Motion || Math.Abs(y - at) < 2) { sv.ScrollToVerticalOffset(y); return; } var a = new DoubleAnimation(at, y, TimeSpan.FromMilliseconds(220)) { EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }, FillBehavior = FillBehavior.Stop }; a.Completed += (_, _) => sv.ScrollToVerticalOffset(y); BeginAnimation(Y, a);
    }
    public void ZoomChanged() => Layout();
    /* ── 查找 ── */
    public void Find(string q) { query = q; Search(); Refresh(); }
    void Search()
    {
        hits = []; hit = -1; if (query != "" && doc != null && lay != null) foreach (var p in doc.Paras.Where(p => p.Region != "head")) { for (int i = p.Text.IndexOf(query, StringComparison.CurrentCultureIgnoreCase); i >= 0 && hits.Count < 5000; i = i + query.Length <= p.Text.Length ? p.Text.IndexOf(query, i + query.Length, StringComparison.CurrentCultureIgnoreCase) : -1) { var r = lay.Rects(new(p.Id, i, i + query.Length)); if (r.Count > 0) hits.Add([.. r.Select(x => (x.Page, x.R))]); } } hits = [.. hits.OrderBy(h => h[0].Page)]; OnHits?.Invoke(hits.Count); if (hits.Count > 0) At(0);
    }
    public void At(int i) { if (i < 0 || i >= hits.Count) return; hit = i; Refresh(); var (p, r) = hits[i][0]; if (top.Length < p) return; double y = top[p - 1] + r.Y * k; if (y < sv.VerticalOffset + 40 || y + r.Height * k > sv.VerticalOffset + sv.ViewportHeight - 40) To(y - sv.ViewportHeight * .4, null); }
    public void Page(int d) => sv.ScrollToVerticalOffset(sv.VerticalOffset + d * sv.ViewportHeight * .9);
}

/// <summary>缩略图列表，同样只绘制可见的部分</summary>
public sealed class Thumbs : Grid
{
    readonly ScrollViewer sv; readonly Canvas body = new() { HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top }; readonly Dictionary<int, FrameworkElement> live = []; Session? s; DocLayout? lay; int page = 1; double cw, ch, tw; int cols; List<Mark> marks = [];
    public Thumbs() { sv = Ui.Scroll(body); Children.Add(sv); sv.ScrollChanged += (_, _) => View(); sv.SizeChanged += (_, _) => View(); }
    public void Show(Session x, int pg)
    {
        s = x; bool move = pg != page || lay != x.Lay; page = pg; lay = x.Lay; marks = Marks.Of(x, lay, x.Doc); live.Clear(); body.Children.Clear(); if (lay.Pages.Count == 0) return; bool land = lay.Pages[0].W > lay.Pages[0].H; cols = land ? 1 : 2; tw = land ? 180 : 84; ch = lay.Pages.Max(p => p.H / p.W) * tw + 30; cw = 204.0 / cols; body.Width = 204; body.Height = (lay.Pages.Count + cols - 1) / cols * ch + 8; if (move && sv.ViewportHeight > 10) { double y = (page - 1) / cols * ch; if (y < sv.VerticalOffset) sv.ScrollToVerticalOffset(y); else if (y + ch > sv.VerticalOffset + sv.ViewportHeight) sv.ScrollToVerticalOffset(y + ch - sv.ViewportHeight); } View();
    }
    void View()
    {
        if (lay == null || s == null || ch < 1) return; int a = Math.Max(0, (int)(sv.VerticalOffset / ch) - 1) * cols, b = Math.Min(lay.Pages.Count, ((int)((sv.VerticalOffset + sv.ViewportHeight) / ch) + 2) * cols); foreach (var i in live.Keys.Where(i => i < a || i >= b).ToList()) { body.Children.Remove(live[i]); live.Remove(i); }
        for (int i = a; i < b; i++)
        {
            if (live.ContainsKey(i)) continue; int n = i + 1; var p = lay.Pages[i]; bool on = n == page; double k = tw / p.W; var l = marks.Where(m => m.Page == n).ToList(); int c = l.Where(m => s.Status[m.I.Id] == Status.Open).Select(m => m.I).Distinct().Count(); var g = new Grid { Width = tw, Height = p.H * k, CacheMode = new BitmapCache(VisualTreeHelper.GetDpi(this).DpiScaleX) }; g.Children.Add(new PageView(p, s.Src.Pdf, k)); g.Children.Add(new MarkView { L = l, K = k, St = x => s.Status.GetValueOrDefault(x.Id), Side = false, IsHitTestVisible = false });
            var box = new Border { Child = g, BorderThickness = new(on ? 2 : 1), Margin = new(on ? 0 : 1), CornerRadius = new(2) }.Ref(Border.BorderBrushProperty, on ? "brand" : "line2"); var t = new Tap(Ui.Col(4, box, Ui.TR(12, on ? "ink" : "ink2", Ui.R(n.ToString(), null, on ? 500 : 400), Ui.R(c > 0 ? $" · {c} 处" : "", "ink3")).Center()), () => S.GotoPage(n), null, null) { Width = tw + 4, IsTabStop = false }.Name($"第 {n} {s.Unit}" + (c > 0 ? $"，{c} 个问题" : "")); Canvas.SetLeft(t, i % cols * cw + (cw - tw - 4) / 2); Canvas.SetTop(t, i / cols * ch + 4); live[i] = t; body.Children.Add(t);
        }
    }
}

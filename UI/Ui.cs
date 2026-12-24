using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using System.Windows.Shapes;
using Proof.Core;
namespace Proof.UI;

/// <summary>横向或纵向排列，支持间距、伸展与换行</summary>
public sealed class Flex : Panel
{
    public bool Vertical, Wrap; public double Gap, RowGap = double.NaN; public string Align = "center", Justify = "start";
    public static readonly DependencyProperty GrowProperty = DependencyProperty.RegisterAttached("Grow", typeof(double), typeof(Flex), new FrameworkPropertyMetadata(0.0, FrameworkPropertyMetadataOptions.AffectsParentMeasure)), BasisProperty = DependencyProperty.RegisterAttached("Basis", typeof(double), typeof(Flex), new FrameworkPropertyMetadata(double.NaN, FrameworkPropertyMetadataOptions.AffectsParentMeasure)), SelfProperty = DependencyProperty.RegisterAttached("Self", typeof(string), typeof(Flex), new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsParentArrange));
    static double G(UIElement e) => (double)e.GetValue(GrowProperty); double M(Size s) => Vertical ? s.Height : s.Width; double C(Size s) => Vertical ? s.Width : s.Height; Size S(double m, double c) => Vertical ? new(Math.Max(0, c), Math.Max(0, m)) : new(Math.Max(0, m), Math.Max(0, c));
    readonly List<(List<UIElement> L, double Cross)> lines = [];
    protected override Size MeasureOverride(Size av)
    {
        lines.Clear(); double am = M(av), ac = C(av), rg = double.IsNaN(RowGap) ? Gap : RowGap, maxM = 0, totC = 0; var vis = Children.Cast<UIElement>().Where(e => e.Visibility != Visibility.Collapsed).ToList(); int i = 0;
        while (i < vis.Count)
        {
            var l = new List<UIElement>(); double used = 0; if (!Wrap) { l = vis; i = vis.Count; } else for (; i < vis.Count; i++) { var e = vis[i]; e.Measure(S(am, double.PositiveInfinity)); var b = (double)e.GetValue(BasisProperty); double w = double.IsNaN(b) ? M(e.DesiredSize) : Math.Max(b, 0); if (l.Count > 0 && used + Gap + w > am + .5) break; used += (l.Count > 0 ? Gap : 0) + w; l.Add(e); }
            double fix = Gap * (l.Count - 1), grow = 0, cross = 0; foreach (var e in l) { if (G(e) > 0) { grow += G(e); continue; } e.Measure(S(Vertical || double.IsInfinity(am) ? am : Math.Max(0, am - fix), Wrap ? double.PositiveInfinity : ac)); fix += M(e.DesiredSize); cross = Math.Max(cross, C(e.DesiredSize)); } double rest = double.IsInfinity(am) ? am : Math.Max(0, am - fix), sum = fix;
            foreach (var e in l) if (G(e) > 0) { e.Measure(S(double.IsInfinity(rest) ? rest : rest * G(e) / grow, Wrap ? double.PositiveInfinity : ac)); sum += double.IsInfinity(rest) ? M(e.DesiredSize) : rest * G(e) / grow; cross = Math.Max(cross, C(e.DesiredSize)); } maxM = Math.Max(maxM, sum); totC += cross + (lines.Count > 0 ? rg : 0); lines.Add((l, cross));
        }
        return S(double.IsInfinity(am) ? maxM : Math.Min(maxM, am), totC);
    }
    protected override Size ArrangeOverride(Size f)
    {
        double y = 0, rg = double.IsNaN(RowGap) ? Gap : RowGap; foreach (var (l, cr) in lines)
        {
            double cross = lines.Count == 1 ? C(f) : cr, fix = Gap * (l.Count - 1), grow = 0; foreach (var e in l) if (G(e) > 0) grow += G(e); else fix += M(e.DesiredSize); double rest = Math.Max(0, M(f) - fix), x = grow > 0 ? 0 : Justify == "center" ? rest / 2 : Justify == "end" ? rest : 0, add = grow == 0 && Justify == "between" && l.Count > 1 ? rest / (l.Count - 1) : 0;
            foreach (var e in l) { double m = G(e) > 0 ? rest * G(e) / grow : M(e.DesiredSize), c = Math.Min(cross, C(e.DesiredSize)); var al = (string?)e.GetValue(SelfProperty) ?? Align; double cy = al switch { "center" => (cross - c) / 2, "end" => cross - c, _ => 0 }; if (al == "stretch") { c = cross; cy = 0; } e.Arrange(Vertical ? new Rect(y + cy, x, c, m) : new Rect(x, y + cy, m, c)); x += m + Gap + add; } y += cr + rg;
        }
        return f;
    }
}
/// <summary>线性图标，颜色随文字继承</summary>
public sealed class Icon : FrameworkElement
{
    static readonly Dictionary<string, Geometry> cache = []; readonly Geometry g; readonly double sw;
    public static readonly DependencyProperty ForegroundProperty = TextElement.ForegroundProperty.AddOwner(typeof(Icon), new FrameworkPropertyMetadata(Brushes.Black, FrameworkPropertyMetadataOptions.Inherits | FrameworkPropertyMetadataOptions.AffectsRender));
    public Icon(string name, double size, string? color = null, double stroke = 1.75) { if (!cache.TryGetValue(name, out var q)) { q = Geometry.Parse(IconData.All[name]); q.Freeze(); cache[name] = q; } g = q; sw = stroke; Width = Height = size; if (color != null) SetResourceReference(ForegroundProperty, color); IsHitTestVisible = false; }
    protected override void OnRender(DrawingContext d) { double k = Width / 24; d.PushTransform(new ScaleTransform(k, k)); d.DrawGeometry(null, new Pen((Brush)GetValue(ForegroundProperty), sw) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round, LineJoin = PenLineJoin.Round }, g); d.Pop(); }
    public Icon Spin() { RenderTransformOrigin = new(.5, .5); var r = new RotateTransform(); RenderTransform = r; Loaded += (_, _) => r.BeginAnimation(RotateTransform.AngleProperty, new DoubleAnimation(0, 360, TimeSpan.FromSeconds(Ui.Motion ? .9 : 2.4)) { RepeatBehavior = RepeatBehavior.Forever }); Unloaded += (_, _) => r.BeginAnimation(RotateTransform.AngleProperty, null); return this; }
}
/// <summary>可点击的容器。内部的按钮不会触发外层动作。</summary>
public class Tap : Button
{
    static DependencyProperty B(string n) => DependencyProperty.Register(n, typeof(Brush), typeof(Tap), new(null)); public static readonly DependencyProperty HoverBgProperty = B("HoverBg"), HoverLineProperty = B("HoverLine"), HoverFgProperty = B("HoverFg"), RadiusProperty = DependencyProperty.Register("Radius", typeof(CornerRadius), typeof(Tap), new(new CornerRadius(8)));
    public Brush HoverBg => (Brush)GetValue(HoverBgProperty); public Brush HoverLine => (Brush)GetValue(HoverLineProperty); public Brush HoverFg => (Brush)GetValue(HoverFgProperty); public CornerRadius Radius { get => (CornerRadius)GetValue(RadiusProperty); set => SetValue(RadiusProperty, value); }
    public Action? Go, Twice; protected override void OnClick() { base.OnClick(); Go?.Invoke(); } protected override void OnMouseDoubleClick(MouseButtonEventArgs e) { if (Twice != null) { e.Handled = true; Twice(); } else base.OnMouseDoubleClick(e); }
    public Tap(UIElement? c, Action? go, string? bg = null, string? hover = "hover", string? line = null, string? hoverLine = null, string? fg = null, string? hoverFg = null)
    {
        Content = c; Go = go; Resources.Remove(typeof(Tap)); void S(DependencyProperty p, string? k) { if (k == null) SetValue(p, Brushes.Transparent); else SetResourceReference(p, k); } S(BackgroundProperty, bg); S(HoverBgProperty, hover ?? bg); if (line != null || hoverLine != null) { BorderThickness = new(1); S(BorderBrushProperty, line); S(HoverLineProperty, hoverLine ?? line); } SetResourceReference(ForegroundProperty, fg ?? "ink"); SetResourceReference(HoverFgProperty, hoverFg ?? fg ?? "ink"); IsTabStop = true;
    }
}

public static class Ui
{
    public static bool Motion => SystemParameters.ClientAreaAnimation;
    public static Brush Br(string k) => (Brush)Application.Current.Resources[k]; public static Color Cl(string k) => ((SolidColorBrush)Br(k)).Color;
    public static readonly FontFamily Sans = new("Segoe UI Variable Text, Segoe UI, Microsoft YaHei UI, Microsoft YaHei"), Mono = new("Cascadia Mono, Consolas, Microsoft YaHei UI, Microsoft YaHei");

    /* ── 修饰 ── */
    public static T Ref<T>(this T e, DependencyProperty p, string k) where T : FrameworkElement { e.SetResourceReference(p, k); return e; }
    public static T M<T>(this T e, double l, double t = 0, double r = 0, double b = 0) where T : FrameworkElement { e.Margin = new(l, t, r, b); return e; }
    public static T Pad<T>(this T e, double all) where T : FrameworkElement { e.Margin = new(all); return e; }
    public static T W<T>(this T e, double w) where T : FrameworkElement { e.Width = w; return e; }
    public static T H<T>(this T e, double h) where T : FrameworkElement { e.Height = h; return e; }
    public static T MaxW<T>(this T e, double w) where T : FrameworkElement { e.MaxWidth = w; return e; }
    public static T MinW<T>(this T e, double w) where T : FrameworkElement { e.MinWidth = w; return e; }
    public static T MinH<T>(this T e, double h) where T : FrameworkElement { e.MinHeight = h; return e; }
    public static T Grow<T>(this T e, double basis = double.NaN, double g = 1) where T : UIElement { e.SetValue(Flex.GrowProperty, g); if (!double.IsNaN(basis)) e.SetValue(Flex.BasisProperty, basis); return e; }
    public static T Self<T>(this T e, string a) where T : UIElement { e.SetValue(Flex.SelfProperty, a); return e; }
    public static T Left<T>(this T e) where T : FrameworkElement { e.HorizontalAlignment = HorizontalAlignment.Left; return e; }
    public static T Center<T>(this T e) where T : FrameworkElement { e.HorizontalAlignment = HorizontalAlignment.Center; return e; }
    public static T Up<T>(this T e) where T : FrameworkElement { e.VerticalAlignment = VerticalAlignment.Top; return e; }
    public static T Mid<T>(this T e) where T : FrameworkElement { e.HorizontalAlignment = HorizontalAlignment.Center; e.VerticalAlignment = VerticalAlignment.Center; return e; }
    public static T Tip<T>(this T e, string? t) where T : FrameworkElement { if (!string.IsNullOrEmpty(t)) { e.ToolTip = t; ToolTipService.SetShowOnDisabled(e, true); ToolTipService.SetInitialShowDelay(e, 500); } return e; }
    public static T Name<T>(this T e, string n, string? id = null) where T : UIElement { AutomationProperties.SetName(e, n); if (id != null) AutomationProperties.SetAutomationId(e, id); return e; }
    public static T Off<T>(this T e, bool off = true) where T : UIElement { e.IsEnabled = !off; return e; }
    public static T At<T>(this T e, int row, int col, int span = 1) where T : UIElement { Grid.SetRow(e, row); Grid.SetColumn(e, col); if (span > 1) Grid.SetColumnSpan(e, span); return e; }

    /* ── 排列 ── */
    public static Flex Row(double gap, params UIElement?[] c) { var f = new Flex { Gap = gap }; foreach (var x in c) if (x != null) f.Children.Add(x); return f; }
    public static Flex Col(double gap, params UIElement?[] c) { var f = new Flex { Gap = gap, Vertical = true, Align = "stretch" }; foreach (var x in c) if (x != null) f.Children.Add(x); return f; }
    public static Flex Top(this Flex f) { f.Align = "start"; return f; }
    public static Flex Wrapped(this Flex f, double rowGap = double.NaN) { f.Wrap = true; f.RowGap = rowGap; return f; }
    public static Flex Just(this Flex f, string j) { f.Justify = j; return f; }
    public static Border Box(UIElement? c, string? bg = "surface", string? line = "line", double r = 10, Thickness pad = default) { var b = new Border { Child = c, CornerRadius = new(r), Padding = pad, SnapsToDevicePixels = true }; if (bg != null) b.SetResourceReference(Border.BackgroundProperty, bg); if (line != null) { b.BorderThickness = new(1); b.SetResourceReference(Border.BorderBrushProperty, line); } return b; }
    public static Border Under(UIElement? c, bool on = true, string side = "b", string? bg = null) { var b = new Border { Child = c, SnapsToDevicePixels = true, BorderThickness = !on ? default : side switch { "b" => new(0, 0, 0, 1), "t" => new(0, 1, 0, 0), "r" => new(0, 0, 1, 0), "l" => new(1, 0, 0, 0), _ => new(0, 1, 0, 1) } }; b.SetResourceReference(Border.BorderBrushProperty, "line"); if (bg != null) b.SetResourceReference(Border.BackgroundProperty, bg); return b; }
    /// <summary>带边框的列表，行间自动加分隔线，圆角处不溢出</summary>
    public static Border List(IEnumerable<UIElement> rows, string bg = "surface", double r = 10) { var l = rows.ToList(); var c = Col(0); for (int i = 0; i < l.Count; i++) c.Children.Add(Under(l[i], i < l.Count - 1)); return Clip(Box(c, bg, "line", r), r); }
    public static Border Clip(Border b, double r) { b.SizeChanged += (_, _) => { if (b.Child != null) { var t = b.BorderThickness; double w = Math.Max(0, b.ActualWidth - t.Left - t.Right), h = Math.Max(0, b.ActualHeight - t.Top - t.Bottom); b.Child.Clip = new RectangleGeometry(new(0, 0, w, h), r - 1, r - 1); } }; return b; }
    public static ScrollViewer Scroll(UIElement? c, bool h = false) => new() { Content = c, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, HorizontalScrollBarVisibility = h ? ScrollBarVisibility.Auto : ScrollBarVisibility.Disabled, Focusable = false, PanningMode = PanningMode.Both };

    /* ── 文字 ── */
    public static TextBlock T(string s, double size = 13, string? c = null, int w = 400, bool clip = false, double lh = 0) { var t = new TextBlock { Text = s }; return Style(t, size, c, w, clip, lh); }
    static TextBlock Style(TextBlock t, double size, string? c, int w, bool clip, double lh) { t.FontSize = size; t.LineHeight = lh > 0 ? lh : size switch { <= 12 => 18, 13 => 20, <= 15 => 23, 16 => 24, 18 => 27, 20 => 28, _ => size * 1.5 }; t.LineStackingStrategy = LineStackingStrategy.BlockLineHeight; t.TextWrapping = clip ? TextWrapping.NoWrap : TextWrapping.Wrap; if (clip) t.TextTrimming = TextTrimming.CharacterEllipsis; if (w != 400) t.FontWeight = FontWeight.FromOpenTypeWeight(w); if (c != null) t.SetResourceReference(TextBlock.ForegroundProperty, c); return t; }
    public static TextBlock TR(double size, string? c, params Inline[] l) { var t = new TextBlock(); t.Inlines.AddRange(l); return Style(t, size, c, 400, false, 0); }
    public static System.Windows.Documents.Run R(string s, string? c = null, int w = 400, bool strike = false, double size = 0, string? bg = null) { var r = new System.Windows.Documents.Run(s); if (c != null) r.SetResourceReference(TextElement.ForegroundProperty, c); if (bg != null) r.SetResourceReference(TextElement.BackgroundProperty, bg); if (w != 400) r.FontWeight = FontWeight.FromOpenTypeWeight(w); if (strike) r.TextDecorations = TextDecorations.Strikethrough; if (size > 0) r.FontSize = size; return r; }
    /// <summary>高亮引文中的关键片段</summary>
    public static TextBlock Hit(string text, string? hit, string color, double size = 13) { int i = string.IsNullOrEmpty(hit) ? -1 : text.IndexOf(hit, StringComparison.Ordinal); if (i < 0) return T(text, size); var l = new List<Inline>(); int at = 0; while (i >= 0) { if (i > at) l.Add(R(text[at..i])); l.Add(R(hit!, color, 600)); at = i + hit!.Length; i = text.IndexOf(hit, at, StringComparison.Ordinal); } if (at < text.Length) l.Add(R(text[at..])); return TR(size, null, [.. l]); }
    public static Icon I(string n, double size = 16, string? c = null, double sw = 1.75) => new(n, size, c, sw);

    /* ── 控件 ── */
    public static Tap Btn(string text, Action? go, string v = "default", string s = "md", string? icon = null, bool off = false, string? tail = null, bool busy = false)
    {
        var f = Row(6, busy ? I("LoaderCircle", 14).Spin() : icon != null ? I(icon, s == "sm" ? 14 : 16) : null, text != "" ? T(text, s == "sm" ? 12 : s == "lg" ? 14 : 13, null, v == "primary" ? 500 : 400, true) : null, tail != null ? I(tail, 13) : null).Just("center"); f.HorizontalAlignment = HorizontalAlignment.Center;
        var b = v switch { "primary" => new Tap(f, go, "brand", "brand-hover", null, null, "on-brand"), "ghost" => new Tap(f, go, null, "hover", null, null, "ink2", "ink"), "danger" => new Tap(f, go, "surface", "crit-soft", "line2", null, "crit"), _ => new Tap(f, go, "surface", "sub", "line2", null, "ink") }; b.Height = s == "sm" ? 28 : s == "lg" ? 36 : 32; b.Padding = new(s == "sm" ? 9 : s == "lg" ? 20 : 12, 0, s == "sm" ? 9 : s == "lg" ? 20 : 12, 0); b.IsEnabled = !off && !busy; b.VerticalAlignment = VerticalAlignment.Center; return b.Name(text);
    }
    public static Tap IBtn(string icon, string label, Action? go, bool on = false, double size = 16, double box = 32, bool off = false, string? tip = null) { var i = I(icon, size); i.HorizontalAlignment = HorizontalAlignment.Center; var b = new Tap(i, go, on ? "brand-soft" : null, on ? "brand-soft" : "hover", null, null, on ? "brand-ink" : "ink2", on ? "brand-ink" : "ink") { Width = box, Height = box, IsEnabled = !off }; return b.Tip(tip ?? label).Name(label); }
    public static Tap Link(string text, Action go, double size = 12) { var t = T(text, size); var b = new Tap(t, go, null, null, null, null, "brand-ink") { Padding = new(2, 0, 2, 0), VerticalAlignment = VerticalAlignment.Center, Cursor = Cursors.Hand }; b.MouseEnter += (_, _) => t.TextDecorations = TextDecorations.Underline; b.MouseLeave += (_, _) => t.TextDecorations = null; return b.Name(text); }
    public static Tap Switch(bool on, Action<bool> set, string label, bool off = false)
    {
        var dot = new Border { Width = 12, Height = 12, CornerRadius = new(6), HorizontalAlignment = on ? HorizontalAlignment.Right : HorizontalAlignment.Left, Margin = new(3, 0, 3, 0) }.Ref(Border.BackgroundProperty, on ? "on-brand" : "ink3"); var b = new Tap(dot, () => set(!on), on ? "brand" : "surface", null, on ? "brand" : "ink3") { Width = 36, Height = 20, Radius = new(10), IsEnabled = !off, VerticalAlignment = VerticalAlignment.Center }; AutomationProperties.SetItemStatus(b, on ? "已开启" : "已关闭"); return b.Name(label);
    }
    public static Tap Tick(bool? on, Action<bool> set, UIElement? body = null, string? label = null, bool off = false)
    {
        var mark = new Border { Width = 16, Height = 16, CornerRadius = new(4), BorderThickness = new(1), VerticalAlignment = VerticalAlignment.Top, Margin = new(0, body == null ? 0 : 2, 0, 0) }.Ref(Border.BorderBrushProperty, on == false ? "ink3" : "brand").Ref(Border.BackgroundProperty, on == false ? "surface" : "brand"); if (on != false) mark.Child = I(on == null ? "Minus" : "Check", 12, "on-brand", 3).Mid(); var f = Row(8, mark, body is FrameworkElement g ? g.Grow() : body).Top();
        var b = new Tap(f, () => set(on != true), null, null) { IsEnabled = !off, Radius = new(4), HorizontalAlignment = HorizontalAlignment.Left }; AutomationProperties.SetItemStatus(b, on == true ? "已选中" : on == null ? "部分选中" : "未选中"); return b.Name(label ?? ((body as TextBlock)?.Text ?? ""));
    }
    public static Border Seg(string value, Action<string> set, string label, params (string Id, string Name)[] items)
    {
        var g = new UniformGrid { Rows = 1 }; foreach (var (id, name) in items) { bool on = id == value; var b = new Tap(T(name, 12, null, on ? 500 : 400, true).Center(), () => set(id), on ? "surface" : null, on ? "surface" : null, null, null, on ? "ink" : "ink2", "ink") { Height = 28, Radius = new(6), Padding = new(12, 0, 12, 0) }; if (on) b.Ref(UIElement.EffectProperty, "e1"); AutomationProperties.SetItemStatus(b, on ? "已选中" : ""); g.Children.Add(b.Name(name)); }
        return Box(g, "sub", null, 8, new(2)).Name(label);
    }
    public static Border Tag(string text, string tone = "mute", string? icon = null) { var (bg, c) = tone switch { "ok" => ("ok-soft", "ok"), "warn" => ("warn-soft", "warn"), "crit" => ("crit-soft", "crit"), "info" => ("info-soft", "info"), "brand" => ("brand-soft", "brand-ink"), _ => ("sub", "ink2") }; var b = Box(Row(4, icon != null ? I(icon, 12, c) : null, T(text, 12, c, 400, true)), bg, null, 4, new(6, 0, 6, 0)); b.Height = 20; b.VerticalAlignment = VerticalAlignment.Center; return b; }
    public static FrameworkElement Bar(double pct, bool busy = false)
    {
        var g = new Grid { Height = 4, ClipToBounds = true }; var bg = new Border { CornerRadius = new(2) }.Ref(Border.BackgroundProperty, "hover"); var f = new Border { CornerRadius = new(2), HorizontalAlignment = HorizontalAlignment.Left }.Ref(Border.BackgroundProperty, "brand"); g.Children.Add(bg); g.Children.Add(f); g.SizeChanged += (_, _) => { if (!busy) f.Width = g.ActualWidth * Math.Clamp(pct, 0, 100) / 100; else { f.Width = g.ActualWidth / 3; var t = new TranslateTransform(); f.RenderTransform = t; t.BeginAnimation(TranslateTransform.XProperty, new DoubleAnimation(-g.ActualWidth / 3, g.ActualWidth, TimeSpan.FromSeconds(1.2)) { RepeatBehavior = RepeatBehavior.Forever }); } }; AutomationProperties.SetName(g, $"进度 {pct:0}%"); return g;
    }
    public static FrameworkElement Empty(string icon, string title, string text = "", UIElement? action = null) => Col(4, I(icon, 28, "ink3", 1.25).Center().M(0, 0, 0, 8), T(title, 13, null, 500).Center(), text != "" ? Mid(T(text, 13, "ink2").MaxW(360)) : null, action).M(24, 56, 24, 56);
    static TextBlock Mid(TextBlock t) { t.TextAlignment = TextAlignment.Center; t.HorizontalAlignment = HorizontalAlignment.Center; return t; }
    public static TextBlock Counts(int[] n, bool dim = false) { string[] c = ["crit", "warn", "info"], l = ["严重", "一般", "建议"]; var t = TR(12, null, Enumerable.Range(0, 3).SelectMany(i => new Inline[] { R($"{l[i]} {n[i]}", n[i] > 0 ? c[i] : "ink3"), R(i < 2 ? "   " : "") }).ToArray()); if (dim) t.Opacity = .6; t.TextWrapping = TextWrapping.NoWrap; return t; }
    public static TextBox Field(string v, Action<string>? change = null, string hint = "", string name = "") { var t = new TextBox { Text = v, Tag = hint }; if (change != null) t.TextChanged += (_, _) => change(t.Text); return t.Name(name == "" ? hint : name); }
    public static ComboBox Select(string v, IEnumerable<string> opts, Action<string> set, string name, bool off = false) { var l = opts.ToList(); if (!l.Contains(v) && v != "") l.Add(v); var c = new ComboBox { ItemsSource = l, SelectedItem = v, IsEnabled = !off, VerticalAlignment = VerticalAlignment.Center }; c.SelectionChanged += (_, _) => { if (c.SelectedItem is string s && s != v) set(s); }; return c.Name(name); }
    public static FrameworkElement PageHead(string title, string? sub, params UIElement?[] right) => Row(12, [Col(0, T(title, 20, null, 600), sub != null ? T(sub, 13, "ink2") : null).Grow(240), .. right]).Wrapped(8).M(0, 0, 0, 16);
    /// <summary>页面主体：居中、限宽、可滚动</summary>
    public static FrameworkElement Page(double max, UIElement c, double top = 24) => new Border { Child = c, MaxWidth = max, Padding = new(S.W < 1240 ? 24 : 32, top, S.W < 1240 ? 24 : 32, 40), VerticalAlignment = VerticalAlignment.Top };

    /* ── 弹出菜单 ── */
    public static FrameworkElement Base(FrameworkElement e) { TextElement.SetFontFamily(e, Sans); TextElement.SetFontSize(e, 13); e.SetResourceReference(TextElement.ForegroundProperty, "ink"); return e; }
    static Popup? openPop; static DateTime closedAt; static object? closedBy;
    public static void Pop(FrameworkElement at, double width, bool right, Func<Action, UIElement> build, Action? closed = null)
    {
        if (closedBy == at && (DateTime.Now - closedAt).TotalMilliseconds < 250) return; openPop?.SetCurrentValue(Popup.IsOpenProperty, false); var p = new Popup { PlacementTarget = at, StaysOpen = false, AllowsTransparency = true, Placement = PlacementMode.Custom, PopupAnimation = Motion ? PopupAnimation.Fade : PopupAnimation.None }; p.CustomPopupPlacementCallback = (ps, ts, _) => { double k = VisualTreeHelper.GetDpi(at).DpiScaleX, m = 14 * k; return [new(new(right ? ts.Width - ps.Width + m : -m, ts.Height + 4 * k - m), PopupPrimaryAxis.Horizontal), new(new(right ? ts.Width - ps.Width + m : -m, -ps.Height - 4 * k + m), PopupPrimaryAxis.Horizontal)]; };
        void Close() => p.IsOpen = false; var b = Box(Scroll(build(Close)), "surface", "line", 10, new(4)); b.Width = width; b.MaxHeight = 560; b.SetResourceReference(UIElement.EffectProperty, "e2"); KeyboardNavigation.SetDirectionalNavigation(b, KeyboardNavigationMode.Cycle); KeyboardNavigation.SetTabNavigation(b, KeyboardNavigationMode.Cycle); p.Child = Base(new Border { Child = b, Padding = new(14) }); b.PreviewKeyDown += (_, e) => { if (e.Key == Key.Escape) { Close(); e.Handled = true; } }; p.Closed += (_, _) => { closedAt = DateTime.Now; closedBy = at; if (openPop == p) openPop = null; closed?.Invoke(); }; openPop = p; p.IsOpen = true; if (InputManager.Current.MostRecentInputDevice is KeyboardDevice) p.Dispatcher.BeginInvoke(() => b.MoveFocus(new(FocusNavigationDirection.First)));
    }
    public static Tap MenuItem(string? icon, string text, Action go, bool on = false, string? hint = null) => new Tap(Row(8, icon != null ? I(icon, 15, "ink2") : null, T(text, 13, null, 400, true).Grow(), hint != null ? T(hint, 12, "ink3") : null, on ? I("Check", 14, "brand-ink") : null), go) { MinHeight = 32, Padding = new(8, 0, 8, 0), Radius = new(6) }.Name(text);

    /* ── 对话框 ── */
    public static FrameworkElement Dialog(string title, UIElement? body, double width, Action close, UIElement? sub = null, UIElement?[]? foot = null, bool flush = false, double height = double.NaN)
    {
        var head = Row(12, Col(0, T(title, 16, null, 600), sub).Grow(), IBtn("X", "关闭", close).M(0, -4, -8, 0)).Top().M(20, 16, 20, 12); UIElement mid = flush ? body! : Scroll(new Border { Child = body, Padding = new(20, 0, 20, 20) }); var g = new Grid(); g.RowDefinitions.Add(new() { Height = GridLength.Auto }); g.RowDefinitions.Add(new() { Height = double.IsNaN(height) ? new GridLength(1, GridUnitType.Star) : new(1, GridUnitType.Star) }); g.RowDefinitions.Add(new() { Height = GridLength.Auto }); g.Children.Add(head); g.Children.Add(mid.At(1, 0)); if (foot != null) { var f = Row(8, foot).Just("end"); g.Children.Add(Under(new Border { Child = f, Padding = new(20, 12, 20, 12) }, true, "t", "app").At(2, 0)); }
        var card = Clip(Box(g, "surface", "line", 12), 12); card.Width = width; card.Height = height; card.VerticalAlignment = VerticalAlignment.Center; card.Focusable = true; card.FocusVisualStyle = null; card.SetResourceReference(UIElement.EffectProperty, "e3"); KeyboardNavigation.SetTabNavigation(card, KeyboardNavigationMode.Cycle); KeyboardNavigation.SetControlTabNavigation(card, KeyboardNavigationMode.Cycle); AutomationProperties.SetName(card, title); Rise(card); return card;
    }
    public static void Rise(FrameworkElement e) { if (!Motion) return; var t = new TranslateTransform(); e.RenderTransform = t; var d = TimeSpan.FromMilliseconds(180); e.BeginAnimation(UIElement.OpacityProperty, new DoubleAnimation(0, 1, d) { FillBehavior = FillBehavior.Stop }); t.BeginAnimation(TranslateTransform.YProperty, new DoubleAnimation(6, 0, d) { EasingFunction = new QuadraticEase() }); }

    /* ── 图形 ── */
    static System.Windows.Shapes.Path P(string d, object? fill, object? stroke = null, double w = 0) { var p = new System.Windows.Shapes.Path { Data = Geometry.Parse(d), StrokeThickness = w, StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round, StrokeLineJoin = PenLineJoin.Round }; if (fill is string f) p.SetResourceReference(System.Windows.Shapes.Shape.FillProperty, f); else if (fill is Brush b) p.Fill = b; if (stroke is string s) p.SetResourceReference(System.Windows.Shapes.Shape.StrokeProperty, s); else if (stroke is Brush q) p.Stroke = q; return p; }
    static Brush Hex(string h) => (Brush)new BrushConverter().ConvertFromString(h)!;
    static Viewbox Art(double w, double h, double sw, double sh, params UIElement[] l) { var c = new Canvas { Width = w, Height = h }; foreach (var e in l) c.Children.Add(e); return new() { Child = c, Width = sw, Height = sh, IsHitTestVisible = false }; }
    /// <summary>应用图标：稿纸与越出纸边的校对勾</summary>
    public static Viewbox AppIcon(double size) => Art(48, 48, size, size, P("M12 1h24a11 11 0 0 1 11 11v24a11 11 0 0 1-11 11h-24a11 11 0 0 1-11-11v-24a11 11 0 0 1 11-11z", Hex("#0D9488")), P("M13 9.5h15.5L36 17v19.5a2.5 2.5 0 0 1-2.5 2.5h-20.5a2.5 2.5 0 0 1-2.5-2.5v-24.5a2.5 2.5 0 0 1 2.5-2.5z", Brushes.White), P("M28.5 9.5 36 17h-5.5a2 2 0 0 1-2-2z", Hex("#A9DAD5")), P("M15.5 18h8M15.5 23.5h5", null, Hex("#A9DAD5"), 2.4), P("m17 29.5 6 6L41 19", null, Hex("#0D9488"), 8.5), P("m17 29.5 6 6L40.5 19.5", null, Hex("#14312E"), 3.8));
    /// <summary>首页拖放区的文档图形</summary>
    public static Viewbox DropGlyph(bool over)
    {
        var a = new Canvas { RenderTransform = new RotateTransform(over ? -7 : -4, 34, 60) }; a.Children.Add(P("M19 13h28a5 5 0 0 1 5 5v40a5 5 0 0 1-5 5h-28a5 5 0 0 1-5-5v-40a5 5 0 0 1 5-5z", "sub", "line2", 1.5)); var b = new Canvas { RenderTransform = new TranslateTransform(0, over ? -4 : 0) }; foreach (var p in new[] { P("M34 7h23l14 14v41a5 5 0 0 1-5 5H34a5 5 0 0 1-5-5V12a5 5 0 0 1 5-5z", "surface", "brand", 1.75), P("M57 7v10a4 4 0 0 0 4 4h10", null, "brand", 1.75), P("M37 26h13M37 34h24M37 42h9", null, "line2", 2.5), P("m45 52 8 8 26-25", null, "surface", 9), P("m45 52 8 8 26-25", null, "brand", 3.5) }) b.Children.Add(p); return Art(92, 76, 92, 76, a, b);
    }
    public static Viewbox FileIcon(string name, double size)
    {
        var (c, t) = Files.KindOf(name) switch { Kind.Docx => ("#2B62A8", "W"), Kind.Xlsx => ("#23774A", "X"), Kind.Pptx => ("#B9532B", "P"), Kind.Pdf => ("#A93A37", "PDF"), Kind.Img => ("#6B7780", "IMG"), _ => ("#6B7780", "?") }; bool l = t.Length > 1; var x = new TextBlock { Text = t, FontFamily = new("Segoe UI, Arial"), FontWeight = FontWeights.Bold, FontSize = l ? 6.2 : 7.5, Foreground = Brushes.White, Width = l ? 17 : 11, TextAlignment = TextAlignment.Center, LineHeight = 9, LineStackingStrategy = LineStackingStrategy.BlockLineHeight }; Canvas.SetTop(x, 11); return Art(20, 24, size, size * 1.2, P("M3 1h10l5 5v15a2 2 0 0 1-2 2H3a2 2 0 0 1-2-2V3a2 2 0 0 1 2-2z", "surface", "line2", 1), P("M13 1v4a1 1 0 0 0 1 1h4", null, "line2", 1), P(l ? "M1.5 11h14a1.5 1.5 0 0 1 1.5 1.5v6a1.5 1.5 0 0 1-1.5 1.5h-14a1.5 1.5 0 0 1-1.5-1.5v-6a1.5 1.5 0 0 1 1.5-1.5z" : "M1.5 11h8a1.5 1.5 0 0 1 1.5 1.5v6a1.5 1.5 0 0 1-1.5 1.5h-8a1.5 1.5 0 0 1-1.5-1.5v-6a1.5 1.5 0 0 1 1.5-1.5z", Hex(c)), x);
    }
    public static string SevKey(Sev s) => s switch { Sev.Critical => "crit", Sev.Normal => "warn", _ => "info" }; public static string SevIco(Sev s) => s switch { Sev.Critical => "CircleAlert", Sev.Normal => "TriangleAlert", _ => "Info" };
    public static Icon SevIcon(Sev s, double size = 16) => I(SevIco(s), size, SevKey(s), 2);
    public static Icon StatusIcon(Status st, Sev s, double size = 16) => st == Status.Open ? SevIcon(s, size) : st switch { Status.Fixed => I("CircleCheck", size, "ok", 2), Status.Confirmed => I("UserCheck", size, "ok", 2), _ => I("EyeOff", size, "ink3", 2) };
    public static string When(DateTime t) => (DateTime.Today - t.Date).Days switch { 0 => $"今天 {t:HH:mm}", 1 => $"昨天 {t:HH:mm}", _ => t.Year == DateTime.Now.Year ? $"{t.Month}月{t.Day}日 {t:HH:mm}" : $"{t.Year}年{t.Month}月{t.Day}日" };
}

/// <summary>颜色令牌。所有颜色只在这里定义，界面一律引用语义名。</summary>
public static class Theme
{
    const string L = "p-crit bf3b36,p-warn c78014,p-info 2b69b5,p-ok 2a7f48,app f6f8f9,surface ffffff,sub f0f3f4,hover ebeff0,canvas e6ebed,line e3e8ea,line2 cdd6d9,ink 182226,ink2 48575d,ink3 64737a,brand 0d9488,brand-hover 0b857a,brand2 14b8a6,brand-ink 0b7a70,brand-soft e7f5f3,on-brand ffffff,crit bf3b36,crit-soft fbefee,warn a8620a,warn-soft fcf4e4,info 2b69b5,info-soft edf3fb,ok 2a7f48,ok-soft eaf5ee,thumb c0cacd,paper ffffff";
    const string D = "p-crit bf3b36,p-warn c78014,p-info 2b69b5,p-ok 2a7f48,app 1b1e20,surface 232729,sub 2a2f31,hover 31373a,canvas 151718,line 33393c,line2 454d51,ink e6eaeb,ink2 b3bcbf,ink3 8f9a9e,brand 4aa79d,brand-hover 5ab5ab,brand2 63bdb3,brand-ink 72c4ba,brand-soft 243836,on-brand 0d1b1a,crit e88f88,crit-soft 3b2827,warn dcaa57,warn-soft 372f20,info 8db6e8,info-soft 25303d,ok 7fc599,ok-soft 24352b,thumb 4a5357,paper eceeed";
    public static bool Dark { get; private set; } public static event Action? Changed;
    public static bool SystemDark() { try { return Microsoft.Win32.Registry.GetValue(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize", "AppsUseLightTheme", 1) is 0; } catch (Exception e) when (e is IOException or System.Security.SecurityException) { return false; } }
    public static void Apply(string mode)
    {
        Dark = mode == "dark" || mode == "system" && SystemDark(); var r = Application.Current.Resources; foreach (var x in (Dark ? D : L).Split(',')) { var q = x.Split(' '); int v = Convert.ToInt32(q[1], 16); var b = new SolidColorBrush(Color.FromRgb((byte)(v >> 16), (byte)(v >> 8), (byte)v)); b.Freeze(); r[q[0]] = b; }
        var sc = new SolidColorBrush(Dark ? Color.FromArgb(128, 0, 0, 0) : Color.FromArgb(82, 24, 34, 38)); sc.Freeze(); r["scrim"] = sc; void E(string k, double blur, double dy, double o) { var e = new DropShadowEffect { BlurRadius = blur, Direction = 270, ShadowDepth = dy, Opacity = Dark ? Math.Min(.6, o * 3.4) : o, Color = Dark ? Colors.Black : Color.FromRgb(24, 34, 38), RenderingBias = RenderingBias.Performance }; e.Freeze(); r[k] = e; } E("e1", 3, 1, .1); E("e2", 16, 4, .16); E("e3", 40, 14, .24); Changed?.Invoke();
    }
}

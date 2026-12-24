using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shell;
using Proof.Core;
namespace Proof.UI;

/// <summary>页面基类。状态变化时重新生成内容，滚动位置与键盘焦点保持不变。</summary>
public abstract class View : Grid
{
    protected View() { Focusable = true; FocusVisualStyle = null; }
    public abstract void Render(); public virtual bool Key(KeyEventArgs e) => false; public virtual void Enter() { } public virtual void Leave() { }
    protected ScrollViewer Sc(UIElement? c = null) { var s = Ui.Scroll(c); Children.Add(s); return s; }
}
public sealed class Shell : Window
{
    readonly Border title = new() { Height = 40 }, nav = new(), status = new() { Height = 26 }, scrim = new() { Visibility = Visibility.Collapsed }; readonly Grid host = new(), root = new(); readonly StackPanel toasts = new() { VerticalAlignment = VerticalAlignment.Bottom, HorizontalAlignment = HorizontalAlignment.Center, Margin = new(12, 0, 12, 40) }; readonly Dictionary<Pg, View> pages = []; Pg? cur; bool quit;
    public Shell()
    {
        Title = "交稿 Proof"; var wa = SystemParameters.WorkArea; MinWidth = Math.Min(1024, wa.Width); MinHeight = Math.Min(680, wa.Height); Width = Math.Min(1440, wa.Width); Height = Math.Min(900, wa.Height); WindowStartupLocation = WindowStartupLocation.CenterScreen; UseLayoutRounding = true; Ui.Base(this); this.Ref(BackgroundProperty, "app"); TextOptions.SetTextFormattingMode(this, TextFormattingMode.Ideal);
        if (S.Set.Window is { Length: >= 5 } b && b[2] >= 800 && b[3] >= 500 && b[0] + b[2] > SystemParameters.VirtualScreenLeft + 80 && b[0] < SystemParameters.VirtualScreenLeft + SystemParameters.VirtualScreenWidth - 80 && b[1] >= SystemParameters.VirtualScreenTop - 8 && b[1] < SystemParameters.VirtualScreenTop + SystemParameters.VirtualScreenHeight - 80) { WindowStartupLocation = WindowStartupLocation.Manual; Left = b[0]; Top = b[1]; Width = b[2]; Height = b[3]; if (b[4] > 0) WindowState = WindowState.Maximized; }
        WindowChrome.SetWindowChrome(this, new() { CaptionHeight = 40, ResizeBorderThickness = new(6), GlassFrameThickness = new(0, 0, 0, 1), CornerRadius = default, UseAeroCaptionButtons = false });
        foreach (var h in new[] { GridLength.Auto, new(1, GridUnitType.Star), GridLength.Auto }) root.RowDefinitions.Add(new() { Height = h }); var mid = new Grid(); mid.ColumnDefinitions.Add(new() { Width = GridLength.Auto }); mid.ColumnDefinitions.Add(new()); mid.Children.Add(nav.At(0, 0)); mid.Children.Add(host.At(0, 1)); root.Children.Add(title.At(0, 0)); root.Children.Add(mid.At(1, 0)); root.Children.Add(status.At(2, 0));
        root.Children.Add(toasts.At(0, 0)); SetSpan(toasts); Panel.SetZIndex(toasts, 5); scrim.Ref(Border.BackgroundProperty, "scrim"); root.Children.Add(scrim); SetSpan(scrim); Panel.SetZIndex(scrim, 9); WindowChrome.SetIsHitTestVisibleInChrome(scrim, true); Content = new AdornerFree { Child = root }; Dialogs.Host = scrim;
        title.Ref(Border.BackgroundProperty, "app").Ref(Border.BorderBrushProperty, "line").BorderThickness = new(0, 0, 0, 1); status.Ref(Border.BackgroundProperty, "app").Ref(Border.BorderBrushProperty, "line").BorderThickness = new(0, 1, 0, 0); nav.Ref(Border.BackgroundProperty, "app").Ref(Border.BorderBrushProperty, "line").BorderThickness = new(0, 0, 1, 0);
        S.Changed += Later; S.Toasted += Toasts; PreviewMouseLeftButtonUp += (_, _) => { if (late) Dispatcher.BeginInvoke(System.Windows.Threading.DispatcherPriority.Input, Later); }; Theme.Changed += () => { Native.Round(this, Theme.Dark); Render(); }; SizeChanged += (_, _) => { bool a = S.W < 1240; S.W = ActualWidth; if (a != S.W < 1240) S.Touch(); }; StateChanged += (_, _) => { Edge(); Render(); }; SourceInitialized += (_, _) => { Native.Round(this, Theme.Dark); Edge(); };
        AllowDrop = true; PreviewDragEnter += Drag; PreviewDragOver += Drag; PreviewDragLeave += (_, e) => { var p = e.GetPosition(this); if (S.Over && (p.X <= 1 || p.Y <= 1 || p.X >= ActualWidth - 1 || p.Y >= ActualHeight - 1)) { S.Over = false; S.Touch(); } }; PreviewDrop += (_, e) => { S.Over = false; e.Handled = true; if (!Dialogs.Any && e.Data.GetData(DataFormats.FileDrop) is string[] f) S.PickPaths(f); S.Touch(); };
        PreviewKeyDown += Keys; Closing += (_, e) => { if (!quit && (S.Doc?.Dirty == true || S.BatchState == "running")) { e.Cancel = true; Dialogs.Quit(() => { quit = true; Close(); }); return; } var r = RestoreBounds; if (r.Width > 0 && !double.IsInfinity(r.Width)) S.Set.Window = [r.X, r.Y, r.Width, r.Height, WindowState == WindowState.Maximized ? 1 : 0]; S.Run?.Cts.Cancel(); }; Render();
    }
    sealed class AdornerFree : Decorator { }
    static void SetSpan(UIElement e) => Grid.SetRowSpan(e, 3); void Edge() => root.Margin = new(WindowState == WindowState.Maximized ? Native.Overhang(this) : 0);
    void Drag(object s, DragEventArgs e) { bool ok = e.Data.GetDataPresent(DataFormats.FileDrop) && !Dialogs.Any && S.Page != Pg.Checking; e.Effects = ok ? DragDropEffects.Copy : DragDropEffects.None; e.Handled = true; if (ok && !S.Over) { S.Over = true; if (S.Page is not (Pg.Start or Pg.Batch)) S.Page = Pg.Start; S.Touch(); } }
    void Keys(object s, KeyEventArgs e)
    {
        var k = e.Key == System.Windows.Input.Key.System ? e.SystemKey : e.Key; bool c = Keyboard.Modifiers.HasFlag(ModifierKeys.Control); if (Dialogs.Any) { if (k == System.Windows.Input.Key.Escape) { Dialogs.Close(); e.Handled = true; } return; }
        if (c && k == System.Windows.Input.Key.O) { e.Handled = true; Dialogs.OpenFile(); return; } if (cur is { } p && pages[p].Key(e)) e.Handled = true;
    }
    View Make(Pg p) => p switch { Pg.Start => new StartPage(), Pg.Checking => new CheckingPage(), Pg.Workbench => new Workbench(), Pg.Done => new DonePage(), Pg.Recent => new RecentPage(), Pg.History => new HistoryPage(), Pg.Batch => new BatchPage(), Pg.Schemes => new SchemesPage(), Pg.Templates => new TemplatesPage(), _ => new SettingsPage() };
    /// <summary>鼠标按下期间不重建界面，否则按钮在按下与松开之间被替换，点击会丢失</summary>
    void Later() { if (Mouse.LeftButton == MouseButtonState.Pressed) { late = true; return; } late = false; Render(); } bool late;
    void Render()
    {
        if (S.Page is Pg.Workbench or Pg.Done && S.Doc == null || S.Page == Pg.Checking && S.Run == null) S.Page = Pg.Start; var f = Keyboard.FocusedElement as DependencyObject; string? name = f != null && Dialogs.Host!.IsAncestorOf(f as Visual ?? this) == false ? AutomationProperties.GetName(f) : null; bool moved = cur != S.Page, inNav = f is Visual z0 && nav.IsAncestorOf(z0); DependencyObject area = inNav ? nav : f is Visual z1 && host.IsAncestorOf(z1) ? host : root; int nth = name is { Length: > 0 } ? All(area, name).IndexOf((UIElement)f!) : -1;
        if (moved && !inNav) nth = -1; TitleBar(); Nav(); if (cur != S.Page) { if (cur is { } old) pages[old].Leave(); if (!pages.TryGetValue(S.Page, out var v)) pages[S.Page] = v = Make(S.Page); host.Children.Clear(); host.Children.Add(v); cur = S.Page; v.Render(); v.Enter(); if (!inNav && !Dialogs.Any) Dispatcher.BeginInvoke(System.Windows.Threading.DispatcherPriority.Input, () => { if (!v.IsKeyboardFocusWithin && !Dialogs.Any && IsActive) v.Focus(); }); } else pages[S.Page].Render();
        status.Visibility = S.Page == Pg.Workbench ? Visibility.Collapsed : Visibility.Visible; if (S.Page != Pg.Workbench) status.Child = StatusRow();
        if (nth >= 0 && !(Keyboard.FocusedElement is UIElement z && z != this && PresentationSource.FromVisual(z) != null)) Dispatcher.BeginInvoke(System.Windows.Threading.DispatcherPriority.Input, () => { if (Keyboard.FocusedElement is UIElement q && q != this && PresentationSource.FromVisual(q) != null) return; var l = All(area, name!); if (l.Count > 0) l[Math.Min(nth, l.Count - 1)].Focus(); });
    }
    static List<UIElement> All(DependencyObject r, string name) { var l = new List<UIElement>(); void Go(DependencyObject d) { if (d is Control { Focusable: true } c && AutomationProperties.GetName(c) == name) l.Add(c); for (int i = 0, n = VisualTreeHelper.GetChildrenCount(d); i < n; i++) Go(VisualTreeHelper.GetChild(d, i)); } Go(r); return l; }

    void TitleBar()
    {
        var name = S.Page switch { Pg.Checking => S.Run?.File.Name, Pg.Workbench or Pg.Done or Pg.Templates => S.Doc?.File.Name, _ => null }; bool max = WindowState == WindowState.Maximized;
        Tap Cap(string icon, string tip, Action go, double size, double sw, double w = 46, bool x = false) { var i = Ui.I(icon, size, null, sw); i.HorizontalAlignment = HorizontalAlignment.Center; var b = new Tap(i, go, null, "hover", null, null, "ink2", "ink2") { Width = w, Height = 39, Radius = default, IsTabStop = false }; if (x) { b.SetValue(Tap.HoverBgProperty, new SolidColorBrush(Color.FromRgb(0xC4, 0x2B, 0x1C))); b.SetValue(Tap.HoverFgProperty, Brushes.White); } WindowChrome.SetIsHitTestVisibleInChrome(b, true); return b.Tip(tip).Name(tip); }
        var g = new Grid(); g.ColumnDefinitions.Add(new()); g.ColumnDefinitions.Add(new() { Width = new(2, GridUnitType.Star) }); g.ColumnDefinitions.Add(new()); g.Children.Add(Ui.Row(8, Ui.AppIcon(18), Ui.T("交稿 Proof", 12, null, 400, true)).M(12)); if (name != null) g.Children.Add(Ui.Row(6, Ui.T(name, 12, "ink2", 400, true), S.Page == Pg.Workbench && S.Doc?.Dirty == true ? Ui.T("· 修复尚未保存", 12, "ink3", 400, true) : null).Just("center").At(0, 1));
        g.Children.Add(Ui.Row(0, Cap(Theme.Dark ? "Sun" : "Moon", Theme.Dark ? "切换到浅色" : "切换到深色", () => { S.Set.Theme = Theme.Dark ? "light" : "dark"; S.Save(); Theme.Apply(S.Set.Theme); }, 15, 1.75, 40), Cap("Minus", "最小化", () => SystemCommands.MinimizeWindow(this), 15, 1.25), Cap(max ? "Copy" : "Square", max ? "还原" : "最大化", () => { if (max) SystemCommands.RestoreWindow(this); else SystemCommands.MaximizeWindow(this); }, max ? 12 : 11, 1.5), Cap("X", "关闭", Close, 16, 1.25, 46, true)).Just("end").At(0, 2)); title.Child = g;
    }
    static readonly (Pg Id, string Name, string Icon)[] Items = [(Pg.Start, "开始检查", "FilePlus2"), (Pg.Recent, "最近文档", "Clock3"), (Pg.Batch, "批量检查", "Files"), (Pg.Schemes, "检查方案", "ListChecks"), (Pg.Templates, "模板管理", "LayoutTemplate"), (Pg.History, "检查记录", "History")];
    void Nav()
    {
        bool inDoc = S.Page is Pg.Workbench or Pg.Checking or Pg.Done, full = S.Set.NavOpen && !inDoc; var at = inDoc ? Pg.Start : S.Page; double w = full ? 200 : 52;
        FrameworkElement Item((Pg Id, string Name, string Icon) n)
        {
            bool on = at == n.Id; var g = new Grid(); g.Children.Add(Ui.Row(12, Ui.I(n.Icon, 17, on ? "brand-ink" : null), full ? Ui.T(n.Name, 13, null, on ? 500 : 400, true).Grow() : null).M(11, 0, 8, 0)); if (on) g.Children.Add(new Border { Width = 3, Height = 16, CornerRadius = new(1.5), HorizontalAlignment = HorizontalAlignment.Left }.Ref(Border.BackgroundProperty, "brand")); if (n.Id == Pg.Batch && S.BatchState == "running") g.Children.Add(new Border { Width = 6, Height = 6, CornerRadius = new(3), HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = full ? VerticalAlignment.Center : VerticalAlignment.Top, Margin = new(0, full ? 0 : -8, full ? 11 : 6, 0) }.Ref(Border.BackgroundProperty, "brand"));
            return new Tap(g, () => S.Nav(n.Id == Pg.Start && S.Page == Pg.Checking && S.Run?.Phase == Phase.Running ? Pg.Checking : n.Id), on ? "hover" : null, "hover", null, null, on ? "ink" : "ink2", "ink") { Height = 36 }.Tip(full ? null : n.Name).Name(n.Name);
        }
        var d = new DockPanel { Margin = new(6), LastChildFill = false }; var top = Ui.Col(2, inDoc ? null : new Tap(Ui.I(full ? "PanelLeftClose" : "PanelLeftOpen", 17).Left().M(11), () => { S.Set.NavOpen = !S.Set.NavOpen; S.Save(); S.Touch(); }, null, "hover", null, null, "ink2") { Height = 36, Margin = new(0, 0, 0, 4) }.Tip(full ? "收起导航" : "展开导航").Name(full ? "收起导航" : "展开导航")); foreach (var n in Items) top.Children.Add(Item(n)); var set = Item((Pg.Settings, "设置", "Settings")); DockPanel.SetDock(top, Dock.Top); DockPanel.SetDock(set, Dock.Bottom); d.Children.Add(top); d.Children.Add(set); d.Width = w - 13; nav.Child = d;
    }
    public static FrameworkElement StatusRow(string? page = null, string? zoom = null)
    {
        var s = S.Doc; bool doc = S.Page == Pg.Workbench && s != null; return Ui.Row(16, Ui.Row(6, Ui.I("ShieldCheck", 13, "brand-ink"), Ui.T(S.Set.Online ? "在线 AI 已开启，上传前会逐次询问" : "仅本地检查，文档未上传", 12, "ink2", 400, true)), doc ? Ui.T("方案：" + s!.Scheme.Name, 12, "ink2", 400, true) : null, doc ? Ui.T($"待处理 {s!.Open}", 12, "ink2", 400, true) : null, doc && s!.Lay.Missing.Count > 0 ? Ui.T($"预览使用了替代字体", 12, "ink3", 400, true).Tip($"本机没有安装：{string.Join("、", s!.Lay.Missing.Take(8))}。预览的分页可能与原文略有出入，不影响检查结果与保存的文件。") : null, new Border().Grow(), page != null ? Ui.T(page, 12, "ink2", 400, true) : null, zoom != null ? Ui.T(zoom, 12, "ink2", 400, true) : null).M(12, 0, 12, 0);
    }
    void Toasts()
    {
        var had = toasts.Children.Cast<FrameworkElement>().ToDictionary(x => (Toast)x.Tag); toasts.Children.Clear(); foreach (var t in S.Toasts)
        {
            if (!had.TryGetValue(t, out var e)) { Tap? act = null; if (t.Act != null) { act = new Tap(Ui.Row(4, t.Act == "撤销" ? Ui.I("Undo2", 13) : null, Ui.T(t.Act, 13, null, 500, true)), () => { S.Drop(t); t.Go!(); }, null, "hover", null, null, "brand-ink") { Height = 24, Padding = new(8, 0, 8, 0), Radius = new(6) }.Name(t.Act); } var b = Ui.Box(Ui.Row(8, t.Tone == "ok" ? Ui.I("CircleCheck", 15, "ok") : t.Tone == "warn" ? Ui.I("TriangleAlert", 15, "warn") : null, Ui.T(t.Text).MaxW(620), act, Ui.IBtn("X", "关闭提示", () => S.Drop(t), false, 13, 24)), "surface", "line", 10, new(12, 6, 6, 6)); b.Margin = new(0, 8, 0, 0); b.HorizontalAlignment = HorizontalAlignment.Center; b.Ref(EffectProperty, "e2"); b.Tag = t; AutomationProperties.SetLiveSetting(b, AutomationLiveSetting.Polite); Ui.Rise(b); e = b; }
            toasts.Children.Add(e);
        }
    }
}

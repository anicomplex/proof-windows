using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using Proof.Core;
namespace Proof.UI;

public sealed class Workbench : View
{
    static readonly double[] Zooms = [.5, .75, .9, 1, 1.25, 1.5, 2]; readonly Border bar = new() { Height = 44 }, left = new() { Width = 220 }, right = new(), foot = new() { Height = 26 }, find; readonly DocView view = new(); readonly LeftPane lp = new(); readonly IssuePane ip = new(); int page = 1, hits, at; readonly TextBox fq; readonly TextBlock fn = Ui.T("", 12, "ink2", 400, true).MinW(48); bool finding;
    public Workbench()
    {
        foreach (var h in new[] { GridLength.Auto, new(1, GridUnitType.Star), GridLength.Auto }) RowDefinitions.Add(new() { Height = h }); foreach (var w in new[] { GridLength.Auto, new(1, GridUnitType.Star), GridLength.Auto }) ColumnDefinitions.Add(new() { Width = w });
        void B(Border b, Thickness t, string bg = "surface") { b.BorderThickness = t; b.Ref(Border.BorderBrushProperty, "line").Ref(Border.BackgroundProperty, bg); } B(bar, new(0, 0, 0, 1)); B(left, new(0, 0, 1, 0)); B(right, new(1, 0, 0, 0)); B(foot, new(0, 1, 0, 0), "app"); left.Child = lp; right.Child = ip;
        fq = Ui.Field("", v => { view.Find(v.Trim()); Count(); }, "在文档中查找"); fq.BorderThickness = default; fq.Background = Brushes.Transparent; fq.Width = 190; fq.Height = 28; fq.PreviewKeyDown += (_, e) => { if (e.Key == System.Windows.Input.Key.Enter) { e.Handled = true; Hit(Keyboard.Modifiers.HasFlag(ModifierKeys.Shift) ? -1 : 1); } }; fn.TextAlignment = TextAlignment.Right;
        find = Ui.Box(Ui.Row(2, fq, fn.M(0, 0, 6, 0), Ui.IBtn("ChevronUp", "上一个结果", () => Hit(-1), false, 16, 28), Ui.IBtn("ChevronDown", "下一个结果", () => Hit(1), false, 16, 28), Ui.IBtn("X", "关闭查找", CloseFind, false, 16, 28)), "surface", "line", 10, new(4)); find.HorizontalAlignment = HorizontalAlignment.Right; find.VerticalAlignment = VerticalAlignment.Top; find.Margin = new(0, 8, 28, 0); find.Visibility = Visibility.Collapsed; find.Ref(EffectProperty, "e2");
        Children.Add(bar.At(0, 0, 3)); Children.Add(left.At(1, 0)); Children.Add(view.At(1, 1)); Children.Add(find.At(1, 1)); Children.Add(right.At(1, 2)); Children.Add(foot.At(2, 0, 3)); view.OnPage = p => { page = p; Foot(); lp.Show(S.Doc!, page); }; view.OnZoom = _ => { Bar(); Foot(); }; view.OnHits = n => { hits = n; at = 0; Count(); }; view.Wheel = Zoom;
    }
    void Count() => fn.Text = fq.Text.Trim() == "" ? "" : hits > 0 ? $"{at + 1} / {hits}" : "无结果"; void Hit(int d) { if (hits == 0) return; at = (at + d + hits) % hits; view.At(at); Count(); }
    void OpenFind() { finding = true; find.Visibility = Visibility.Visible; Bar(); fq.Focus(); fq.SelectAll(); } void CloseFind() { finding = false; find.Visibility = Visibility.Collapsed; fq.Text = ""; Bar(); }
    void Zoom(int d) { double c = view.Real, n = d > 0 ? Zooms.FirstOrDefault(z => z > c + .01) : Zooms.LastOrDefault(z => z < c - .01); if (n > 0) Set(n); } void Set(double z) { S.Zoom = z; view.ZoomChanged(); Bar(); Foot(); }
    public override void Render() { var s = S.Doc; if (s == null) return; right.Width = S.W < 1240 ? 336 : 360; view.Show(s); lp.Show(s, page); ip.Show(s); Bar(); Foot(); }
    public override bool Key(KeyEventArgs e)
    {
        var k = e.Key == System.Windows.Input.Key.System ? e.SystemKey : e.Key; bool c = Keyboard.Modifiers.HasFlag(ModifierKeys.Control), sh = Keyboard.Modifiers.HasFlag(ModifierKeys.Shift), typing = Keyboard.FocusedElement is TextBox; switch (k)
        {
            case System.Windows.Input.Key.F when c: OpenFind(); return true; case System.Windows.Input.Key.F8: S.Next(sh ? -1 : 1); return true; case System.Windows.Input.Key.Z when c && !typing: S.Undo(); return true; case System.Windows.Input.Key.OemPlus or System.Windows.Input.Key.Add when c: Zoom(1); return true; case System.Windows.Input.Key.OemMinus or System.Windows.Input.Key.Subtract when c: Zoom(-1); return true; case System.Windows.Input.Key.D0 or System.Windows.Input.Key.NumPad0 when c: Set(0); return true;
            case System.Windows.Input.Key.S when c: if (S.Doc!.Src.CanFix) Dialogs.SaveAs(); else S.Say("这种格式只提供检查，请在原软件中修改"); return true; case System.Windows.Input.Key.Escape when finding: CloseFind(); return true; case System.Windows.Input.Key.PageDown when !typing: view.Page(1); return true; case System.Windows.Input.Key.PageUp when !typing: view.Page(-1); return true;
        }
        return false;
    }
    string Pct => $"{Math.Round(view.Real * 100)}%"; void Foot() { var s = S.Doc; if (s != null) foot.Child = Shell.StatusRow($"第 {page} / {s.Lay.Pages.Count} {s.Unit}", S.Zoom == 0 ? $"适合宽度 {Pct}" : Pct); }
    void Bar()
    {
        var s = S.Doc; if (s == null) return; static FrameworkElement Sep() => new Border { Width = 1, Height = 20, Margin = new(4, 0, 4, 0) }.Ref(Border.BackgroundProperty, "line"); bool tight = S.W < 1240, can = s.Src.CanFix; var op = s.Issues.Where(i => s.Status[i.Id] == Status.Open).OrderBy(i => i.Page).ToList(); int pos = op.FindIndex(i => i.Id == S.Active) + 1;
        Tap? zb = null; zb = new Tap(Ui.T(Pct, 12, null, 400, true).Center(), () => Ui.Pop(zb!, 140, false, c => { var l = Ui.Col(0); foreach (var z in Zooms) l.Children.Add(Ui.MenuItem(null, $"{z * 100:0}%", () => { c(); Set(z); }, S.Zoom == z)); return l; }), null, "hover", null, null, "ink2") { Width = 50, Height = 32 }.Name("缩放比例"); Tap? rb = null; void Menu() => Ui.Pop(rb!, 236, true, c =>
        {
            var l = Ui.Col(0, Ui.T("选择方案并重新检查", 12, "ink2").M(8, 6, 8, 4)); foreach (var x in S.D.Schemes) l.Children.Add(Ui.MenuItem(S.Icon(x.Id), x.Name, () => { c(); S.Start(s.File.Sample ? s.File : FileRef.Of(s.File.Path) with { Name = s.File.Name }, x.Id, s.Ref?.Id, s.Status, null, s.Src.WasLocked ? S.LastPw(s) : null); }, x.Id == s.Scheme.Id)); if (S.Set.Online) { l.Children.Add(Ui.Under(null).M(4, 4, 4, 4)); l.Children.Add(Ui.MenuItem("CloudUpload", "在线检查选定段落…", () => { c(); Dialogs.OnlinePick(); })); } return l;
        }); rb = tight ? Ui.IBtn("RefreshCw", "重新检查", Menu) : Ui.Btn("重新检查", Menu, "ghost", icon: "RefreshCw", tail: "ChevronDown");
        bar.Child = Ui.Row(2, Ui.IBtn("ArrowLeft", "返回", () => S.Nav(S.From is Pg.Recent or Pg.History or Pg.Batch ? S.From : Pg.Start)), Ui.Row(8, Ui.FileIcon(s.File.Name, 15), Ui.T(s.File.Name, 13, null, 500, true).Grow()).M(6, 0, 6, 0).Tip(s.File.Sample ? "内置示例" : s.File.Path).Grow(), s.Busy ? Ui.Row(6, Ui.I("LoaderCircle", 14, "ink3").Spin(), Ui.T("正在更新预览", 12, "ink3", 400, true)).M(0, 0, 6, 0) : null, Ui.IBtn("Search", "查找（Ctrl+F）", () => { if (finding) CloseFind(); else OpenFind(); }, finding), Sep(), Ui.IBtn("ChevronUp", "上一处问题（Shift+F8）", () => S.Next(-1), off: op.Count == 0), Centered($"{(pos > 0 ? pos : "–")} / {op.Count}"), Ui.IBtn("ChevronDown", "下一处问题（F8）", () => S.Next(1), off: op.Count == 0), Sep(),
            Ui.IBtn("ZoomOut", "缩小（Ctrl+-）", () => Zoom(-1)), zb, Ui.IBtn("ZoomIn", "放大（Ctrl++）", () => Zoom(1)), Ui.IBtn("MoveHorizontal", "适合页面宽度（Ctrl+0）", () => Set(0), S.Zoom == 0), Sep(), Ui.IBtn("Undo2", s.Undo.Count > 0 ? "撤销：" + s.Undo[^1].Label : "撤销（Ctrl+Z）", S.Undo, off: s.Undo.Count == 0), rb, tight ? Ui.IBtn("FileOutput", "导出报告", () => Dialogs.ReportOne()) : Ui.Btn("导出报告", () => Dialogs.ReportOne(), "ghost", icon: "FileOutput"), Ui.Btn("另存修复副本", Dialogs.SaveAs, "primary", icon: "Save", off: !can).Tip(can ? null : "这种格式只提供检查，请在原软件中修改").M(6)).M(6, 0, 6, 0);
        static FrameworkElement Centered(string t) { var b = Ui.T(t, 12, "ink2", 400, true).MinW(48); b.TextAlignment = TextAlignment.Center; return b.Tip("当前问题 / 待处理问题"); }
    }
}
public sealed class LeftPane : Grid
{
    readonly Border filt = new(), seg = new(); readonly Grid body = new(); readonly Thumbs thumbs = new(); readonly ScrollViewer toc = Ui.Scroll(null); string tab = "thumb"; Session? s; int page; object? key;
    public LeftPane() { foreach (var h in new[] { GridLength.Auto, GridLength.Auto, new(1, GridUnitType.Star) }) RowDefinitions.Add(new() { Height = h }); Children.Add(filt.At(0, 0)); Children.Add(seg.At(1, 0)); Children.Add(body.At(2, 0)); body.Children.Add(thumbs); body.Children.Add(toc); thumbs.Margin = new(8, 0, 0, 0); }
    public void Show(Session x, int pg)
    {
        var k = (x, pg, tab, S.Filter, x.Lay, string.Join(",", x.Status.Values), x.Issues.Count, Theme.Dark); if (k.Equals(key)) return; key = k; s = x; page = pg; var c = Ui.Col(0); for (int i = 0; i < S.Filters.Length; i++)
        {
            var (id, name) = S.Filters[i]; int n = S.By(x, id).Count; bool on = S.Filter == id; if (i == 4) c.Children.Add(Ui.Under(null).M(8, 4, 8, 4)); var ic = id switch { "all" => Ui.I("Inbox", 15), "manual" => Ui.I("UserSearch", 15), "fixed" => Ui.I("CircleCheck", 15), "confirmed" => Ui.I("UserCheck", 15), "ignored" => Ui.I("EyeOff", 15), "critical" => Ui.SevIcon(Sev.Critical, 15), "normal" => Ui.SevIcon(Sev.Normal, 15), _ => Ui.SevIcon(Sev.Advice, 15) };
            var b = new Tap(Ui.Row(10, ic, Ui.T(name, 13, null, on ? 500 : 400, true).Grow(), Ui.T(n.ToString(), 12, null, 400, true)), () => { S.Filter = id; S.Touch(); }, on ? "hover" : null, on ? "hover" : "sub", null, null, on ? "ink" : n == 0 ? "ink3" : "ink2") { Height = 30, Padding = new(8, 0, 8, 0) }.Name(name); AutomationProperties.SetItemStatus(b, on ? "已选中" : ""); c.Children.Add(b);
        }
        filt.Child = c.Pad(8); seg.Child = Ui.Under(Ui.Seg(tab, t => { tab = t; Show(s, page); }, "文档导航", ("thumb", "缩略图"), ("toc", "目录")).Pad(8), true, "t"); thumbs.Visibility = tab == "thumb" ? Visibility.Visible : Visibility.Collapsed; toc.Visibility = tab == "toc" ? Visibility.Visible : Visibility.Collapsed; if (tab == "thumb") thumbs.Show(x, pg); else Toc();
    }
    void Toc()
    {
        var x = s!; var l = new List<(string T, int P, int Lv)>(); if (x.Doc.Kind == Kind.Xlsx) for (int i = 0, q = -1; i < x.Lay.Pages.Count; i++) { var p = x.Lay.Pages[i]; if (p.Sheet != q && p.Sheet >= 0 && p.Sheet < x.Doc.Sheets.Count) l.Add((x.Doc.Sheets[q = p.Sheet].Name, i + 1, 1)); } else if (x.Doc.Kind == Kind.Pptx) for (int i = 0; i < x.Lay.Pages.Count; i++) l.Add((Cn.Clip(x.Doc.Paras.FirstOrDefault(p => x.Lay.PageOf(p.Id, 0) == i + 1 && p.Text.Trim() != "")?.Text ?? $"第 {i + 1} 张", 24), i + 1, 1)); else foreach (var p in x.Doc.Paras.Where(p => p.Outline is 1 or 2 && p.Region == "body" && p.Text.Trim() != "").Take(400)) l.Add((Cn.Clip(p.Full, 40), x.Lay.PageOf(p.Id, 0), p.Outline));
        if (l.Count == 0) { toc.Content = Ui.T("没有识别到标题", 13, "ink3").M(12, 12); return; } int at = l.FindLastIndex(t => t.P <= page); var c = Ui.Col(0); for (int i = 0; i < l.Count; i++) { var (t, p, lv) = l[i]; bool on = i == at; c.Children.Add(new Tap(Ui.Row(8, Ui.T(t, lv == 1 ? 13 : 12, null, on ? 500 : 400).Grow(), Ui.T(p.ToString(), 12, "ink3")), () => S.GotoPage(p), on ? "hover" : null, on ? "hover" : "sub", null, null, on ? "ink" : "ink2") { MinHeight = 30, Padding = new(8 + (lv - 1) * 12, 4, 8, 4) }.Name(t)); } toc.Content = c.M(8, 0, 12, 12);
    }
}
public sealed class IssuePane : Grid
{
    readonly Border head = new(), auto = new(), foot = new(); readonly ScrollViewer sv; string? act; FrameworkElement? cur;
    public IssuePane() { foreach (var h in new[] { GridLength.Auto, GridLength.Auto, new(1, GridUnitType.Star), GridLength.Auto }) RowDefinitions.Add(new() { Height = h }); sv = Ui.Scroll(null); Children.Add(head.At(0, 0)); Children.Add(auto.At(1, 0)); Children.Add(sv.At(2, 0)); Children.Add(foot.At(3, 0)); }
    static bool Handled(Status s) => s != Status.Open;
    public void Show(Session s)
    {
        var all = s.Issues; int n = s.Open; var au = all.Where(i => s.Status[i.Id] == Status.Open && i.Fix == FixMode.Auto).ToList(); var f = S.Filter; cur = null;
        head.Child = Ui.Under(Ui.Row(12, Ui.Col(0, Ui.Row(6, Ui.I("CircleCheck", 14, "ok"), Ui.T($"检查完成", 12, "ink2").Tip($"{s.At:yyyy/MM/dd HH:mm}，用时 {s.Sec:0.0} 秒")), Ui.T(all.Count == 0 ? "未发现问题" : n == all.Count ? $"发现 {n} 个问题" : n > 0 ? $"还有 {n} 个待处理" : "问题已全部处理", 16, null, 600), all.Count > 0 ? n == all.Count || n == 0 ? Ui.Counts(s.Tally(), n == 0) : Ui.Counts(s.Tally(Status.Open)) : null).Grow(), Score(s)).Top().M(16, 12, 16, 12));
        auto.Child = au.Count > 0 && f is "all" or "normal" or "advice" && au.Count > 0 ? Ui.Under(Ui.Row(8, Ui.I("WandSparkles", 15, "brand-ink"), Ui.T($"{au.Count} 项格式问题可一键修复").Grow(), Ui.Btn("查看并修复", Dialogs.BatchFix, s: "sm")).M(16, 6, 10, 6), true, "b", "brand-soft") : null;
        var list = S.By(s, f); var ac = s.Find(S.Active); List<Issue> shown = f == "all" ? all.Where(i => s.Status[i.Id] == Status.Open || i == ac).ToList() : ac != null && !list.Contains(ac) && Handled(s.Status[ac.Id]) && (f == "manual" ? ac.Fix == FixMode.Manual : f == ac.Sev.ToString().ToLowerInvariant()) ? all.Where(i => list.Contains(i) || i == ac).ToList() : list; var rest = f == "all" ? all.Where(i => !shown.Contains(i)).ToList() : []; var c = Ui.Col(0);
        if (f != "all") c.Children.Add(Ui.Row(8, Ui.T(S.Filters.First(x => x.Id == f).Name, 12, "ink2").Grow(), Ui.Link("显示全部", () => { S.Filter = "all"; S.Touch(); })).M(10, 10, 10, 0)); int cap = 0; foreach (var sev in Enum.GetValues<Sev>()) { var g = shown.Where(i => i.Sev == sev).ToList(); if (g.Count == 0) continue; c.Children.Add(Ui.Row(6, Ui.T(Report.SevName[(int)sev], 12, "ink2", 500), Ui.T(g.Count.ToString(), 12, "ink3")).M(10, 12, 10, 4)); foreach (var i in g) if (++cap <= 300 || i == ac) c.Children.Add(Card(s, i, i == ac)); }
        if (rest.Count > 0) { c.Children.Add(Ui.Row(6, Ui.T("已处理", 12, "ink2", 500), Ui.T(rest.Count.ToString(), 12, "ink3")).M(10, 16, 10, 4)); foreach (var i in rest.Take(200)) c.Children.Add(Card(s, i, false)); }
        if (shown.Count == 0 && rest.Count == 0) c.Children.Add(all.Count == 0 ? Ui.Empty("CircleCheck", "已检查的项目均未发现问题", $"仍有 {s.Skipped.Count} 个项目未检查，提交前请留意。") : Ui.Empty("CircleCheck", "这个分类下没有问题", f switch { "ignored" => "忽略的问题会显示在这里，可以随时恢复。", "fixed" => "修复过的问题会显示在这里，可以逐项撤销。", "confirmed" => "您核对并确认的问题会显示在这里。", _ => "可以查看其他分类，或前往下一步。" })); sv.Content = c.M(6, 0, 12, 16);
        foot.Child = Ui.Under(Ui.Row(8, Ui.T(n > 0 ? $"{n} 项未处理，也可以稍后继续" : all.Count == 0 ? "没有需要处理的问题" : "所有问题均已处理", 12, "ink2").Grow(), Ui.Btn("查看处理结果", () => S.Nav(Pg.Done), n > 0 ? "default" : "primary")).M(12, 10, 12, 10), true, "t"); if (act != S.Active && cur != null) { var t = cur; Dispatcher.BeginInvoke(System.Windows.Threading.DispatcherPriority.Loaded, () => { if (t.IsLoaded) t.BringIntoView(new Rect(0, -8, t.ActualWidth, Math.Min(t.ActualHeight + 16, sv.ViewportHeight))); }); } act = S.Active;
    }
    static FrameworkElement Score(Session s)
    {
        Tap? b = null; b = new Tap(Ui.Row(8, Ui.Col(0, Ui.T(s.Score.ToString(), 18, null, 600, true, 20), Ui.T("质量评分", 12, "ink2", 400, true, 16)), Ui.I("ChevronDown", 14, "ink3")), () => Ui.Pop(b!, 308, true, _ =>
        {
            var g = new Grid(); g.ColumnDefinitions.Add(new() { Width = new(60) }); g.ColumnDefinitions.Add(new()); g.ColumnDefinitions.Add(new() { Width = GridLength.Auto }); int r = 0; foreach (var v in Enum.GetValues<Sev>()) { int n = s.Issues.Count(i => i.Sev == v && s.Status[i.Id] is not (Status.Fixed or Status.Confirmed)); g.RowDefinitions.Add(new() { Height = new(24) }); g.Children.Add(Ui.T(Report.SevName[(int)v]).At(r, 0)); g.Children.Add(Ui.T($"{n} 项 × {Scoring.Weight(v)} 分", 13, "ink2").At(r, 1)); g.Children.Add(Ui.T($"−{n * Scoring.Weight(v)}").At(r++, 2)); }
            var sk = Ui.Col(6); foreach (var x in s.Skipped) sk.Children.Add(Ui.Col(0, Ui.T(x.Name), Ui.T(x.Reason, 12, "ink2"))); return Ui.Col(0, Ui.T("评分依据", 13, null, 600), Ui.T("从 100 分起，按未解决的问题扣分，最低 0 分。忽略问题不会恢复分数。", 12, "ink2"), g.M(0, 8), Ui.Under(Ui.Row(0, Ui.T("当前评分", 13, null, 500).Grow(), Ui.T(s.Score.ToString(), 13, null, 500)).M(0, 4), true, "t"), Ui.T("未检查项目", 13, null, 600).M(0, 10, 0, 4), sk, Ui.Under(Ui.T("评分只反映已检查的项目，不代表文档一定符合提交要求。", 12, "ink2").M(0, 8), true, "t").M(0, 10)).Pad(10);
        }), null, "sub", "line") { Padding = new(10, 4, 10, 4) }.Tip("查看评分依据").Name("质量评分"); return b;
    }
    FrameworkElement Card(Session s, Issue i, bool on)
    {
        var st = s.Status[i.Id]; var top = new Tap(Ui.Row(10, Ui.StatusIcon(st, i.Sev).M(0, 2), Ui.Col(0, Ui.T(i.Title, 13, st != Status.Open ? "ink2" : null, on ? 600 : 500), Ui.T(i.Where, 12, "ink2")).Grow(), st != Status.Open ? Ui.T(Report.StatusName[(int)st], 12, st is Status.Fixed or Status.Confirmed ? "ok" : "ink3", 400, true).M(0, 1) : i.Fix == FixMode.Auto && !on ? Ui.T("可一键修复", 12, "ink3", 400, true).M(0, 1) : null, Ui.I(on ? "ChevronUp" : "ChevronDown", 14, "ink3").M(0, 4)).Top(), () => { if (on) { S.Active = null; S.Touch(); } else S.Focus(i.Id); }, null, on ? null : "sub") { Padding = new(10, 8, 10, 8), Radius = new(10) }.Name(i.Title); if (!on) return top.M(0, 0, 0, 2);
        bool help = i.Source != Src.Rule; var tags = Ui.Row(6, Ui.Tag(Report.SevName[(int)i.Sev], Ui.SevKey(i.Sev)), i.Source switch { Src.Rule => Ui.Tag("本地规则", "mute", "Cpu"), Src.Similar => Ui.Tag("本机相似比对", "mute", "Sparkle"), Src.LocalAi => Ui.Tag("本地 AI 辅助判断", "mute", "Sparkle"), _ => Ui.Tag("在线 AI 辅助判断", "mute", "CloudUpload") }, (i.Fix == FixMode.Manual || help) && st == Status.Open ? Ui.Tag("待人工确认", "brand") : null).Wrapped(6);
        var qs = Ui.Col(6); for (int k = 0; k < i.Quotes.Count; k++) { int n = k; var q = i.Quotes[k]; if (q.Loc.Special == "ref") { qs.Children.Add(Ui.Box(Ui.Col(0, Ui.Row(4, Ui.I("ScrollText", 13, "ink3"), Ui.T(q.Label, 12, "ink2", 400, true)), Ui.Hit(q.Text, q.Hit, Ui.SevKey(i.Sev))), null, "line", 8, new(9, 5, 9, 5))); continue; } qs.Children.Add(new Tap(Ui.Col(0, Ui.Row(4, Ui.T(q.Label, 12, "ink2", 400, true).Grow(), Ui.I("LocateFixed", 13, "ink3")), Ui.Hit(q.Text, q.Hit, Ui.SevKey(i.Sev))), () => S.Focus(i.Id, n), "sub", "hover") { Padding = new(10, 6, 10, 6) }.Tip("定位到原文").Name("定位：" + q.Label)); }
        static FrameworkElement Dl(string a, string b) => Ui.Col(0, Ui.T(a, 12, "ink2"), Ui.T(b)); var body = Ui.Col(0, tags, qs.M(0, 8), Dl("问题原因", i.Why).M(0, 10), Dl("修改建议", i.Advice).M(0, 8), i.Before != null ? Ui.Box(Ui.TR(13, null, Ui.R(i.Before, "ink2", 400, true), Ui.R("　→　", "ink3"), Ui.R(i.After ?? "", "ok", 500)), null, "line", 8, new(10, 6, 10, 6)).M(0, 8) : null, Ui.Row(6, Ui.I("Info", 13, "ink2").M(0, 3), Ui.T("检查依据：" + i.Basis, 12, "ink2").Grow()).Top().M(0, 8));
        bool seen = i.Quotes.Any(q => q.Loc.Special != "ref"); void Look() => S.Focus(i.Id); void Do(Status t, string w) => S.Mark([i.Id], t, w + i.Title); bool man = i.Fix == FixMode.Manual; if (st == Status.Open)
        {
            Tap? more = null; more = Ui.IBtn("EllipsisVertical", "更多操作", () => Ui.Pop(more!, 188, true, c => Ui.Col(0, i.Compare ? Ui.MenuItem("LocateFixed", "查看原文", () => { c(); Look(); }) : null, Ui.MenuItem("EyeOff", "忽略本次", () => { c(); Do(Status.Ignored, "已忽略："); }), Ui.MenuItem("BellOff", "始终忽略", () => { c(); Do(Status.Always, "此文档将始终忽略："); }), !man ? Ui.MenuItem("UserCheck", "标记为已确认", () => { c(); Do(Status.Confirmed, "已确认："); }) : null)), false, 16, 28);
            body.Children.Add(Ui.Row(5, i.Fix == FixMode.Auto ? Ui.Btn("应用修复", () => Do(Status.Fixed, "已修复："), "primary", "sm", "WandSparkles") : i.Fix == FixMode.Preview ? Ui.Btn("预览修复", () => Dialogs.FixPreview(i), "primary", "sm", "Eye") : null, i.Compare ? Ui.Btn("比较两处", () => Dialogs.Compare(i), man ? "primary" : "default", "sm", "Columns2") : seen ? Ui.Btn("查看原文", Look, man ? "primary" : "default", "sm", "LocateFixed") : null, man ? Ui.Btn("标记为已确认", () => Do(Status.Confirmed, "已确认："), s: "sm", icon: "UserCheck") : S.W < 1240 && !man ? null : Ui.Btn("忽略本次", () => Do(Status.Ignored, "已忽略："), s: "sm"), more).Wrapped(6).M(0, 12));
        }
        else body.Children.Add(Ui.Row(6, Ui.Btn(st == Status.Fixed ? "撤销修复" : "恢复为待处理", () => Do(Status.Open, "已恢复为待处理："), s: "sm", icon: "Undo2"), seen ? Ui.Btn("查看原文", Look, "ghost", "sm", "LocateFixed") : null).M(0, 12));
        var card = Ui.Box(Ui.Col(0, top, body.M(36, 0, 10, 12)), "surface", "line2", 10); card.Ref(EffectProperty, "e1"); return cur = card.M(0, 2, 0, 4);
    }
}

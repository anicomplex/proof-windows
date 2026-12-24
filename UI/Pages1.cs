using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using Proof.Core;
namespace Proof.UI;

public sealed class StartPage : View
{
    readonly ScrollViewer sv; static FileRef? shown; public StartPage() => sv = Sc();
    public override void Render() => sv.Content = Ui.Page(920, Ui.Col(20, DropZone(), Schemes(), RefRow(), Recent()));
    static FrameworkElement DropZone()
    {
        var f = S.File; bool over = S.Over, bad = f != null && !Files.Supported(f.Name); FrameworkElement c; if (f == null || over)
        {
            var hint = Ui.Row(8, Ui.FileIcon(Samples.Grant.Name, 14), Ui.T("没有合适的文件？可以先用内置的示例申报书试一试", 12, "ink2", 400, true), Ui.Link("使用示例", () => S.Pick(Samples.Grant)), Ui.Link("更多示例", () => Dialogs.SamplePicker())); hint.HorizontalAlignment = HorizontalAlignment.Center;
            c = Ui.Col(0, Ui.DropGlyph(over).Center(), Ui.T(over ? "松开即可添加" : "将文件拖到这里", 18, null, 600).Center().M(0, 12, 0, 0), Ui.T("支持 Word、Excel、PowerPoint 和 PDF", 13, "ink2").Center(), Ui.Row(8, Ui.Btn("选择文件", Dialogs.OpenFile, "primary", "lg", "FileText"), Ui.Btn("选择文件夹", Dialogs.OpenFolder, "default", "lg", "FolderOpen")).Just("center").M(0, 16, 0, 0), hint.M(0, 16, 0, 0));
        }
        else
        {
            var head = Ui.Row(12, Ui.FileIcon(f.Name, 34), Ui.Col(0, Ui.T(f.Name, 15, null, 600), Ui.T($"{f.SizeText} · 修改于 {f.Modified:yyyy/MM/dd HH:mm}{(f.Sample ? " · 内置示例" : "")}", 12, "ink2")).Grow(), Ui.IBtn("X", "移除文件", () => { S.File = null; S.Touch(); }));
            FrameworkElement? note = bad ? Ui.Box(Ui.Row(10, Ui.I("TriangleAlert", 17, "warn").M(0, 2), Ui.Col(0, Ui.T("不支持这种文件格式", 13, null, 500), Ui.T(Files.KindOf(f.Name) == Kind.Img ? "图片无法检查文字与格式。请先用扫描软件识别文字并保存为 PDF 或 Word。" : "请在原软件中另存为 docx、xlsx、pptx 或 PDF 后重新选择。", 13, "ink2")).Grow()).Top(), "warn-soft", null, 10, new(12)).M(0, 16, 0, 0) : Files.Legacy(f.Name) ? Ui.Box(Ui.T("这是旧版 Office 格式。检查时会用本机安装的 Office 或 WPS 临时转换，原文件不变。", 13, "ink2"), "sub", null, 8, new(12, 8, 12, 8)).M(0, 12, 0, 0) : null;
            c = Ui.Col(0, head, note, Ui.Row(8, bad ? null : Ui.Btn("开始检查", () => S.Start(f, S.Scheme, S.Ref), "primary", "lg").MinW(132), Ui.Btn(bad ? "重新选择" : "更换文件", Dialogs.OpenFile, bad ? "primary" : "default", "lg")).Just("center").M(0, 20, 0, 0)); c.MaxWidth = 560; if (shown != f) Ui.Rise(c);
        }
        shown = f; c.VerticalAlignment = VerticalAlignment.Center; var g = new Grid { MinHeight = 252 }; var r = new System.Windows.Shapes.Rectangle { RadiusX = 12, RadiusY = 12, StrokeThickness = 1.5 }.Ref(System.Windows.Shapes.Shape.StrokeProperty, over ? "brand" : f != null ? "line" : "line2").Ref(System.Windows.Shapes.Shape.FillProperty, over ? "brand-soft" : "surface"); if (f == null && !over) r.StrokeDashArray = [4, 3]; else if (!over) r.Ref(EffectProperty, "e1"); g.Children.Add(r); c.Margin = new(20, 24, 20, 24); g.Children.Add(c); return g.Name("选择要检查的文件");
    }
    static FrameworkElement Schemes()
    {
        var g = new Grid(); for (int i = 0; i < 5; i++) g.ColumnDefinitions.Add(new() { Width = i % 2 == 0 ? new(1, GridUnitType.Star) : new(8) }); int n = 0; foreach (var x in S.D.Schemes)
        {
            bool on = S.Scheme == x.Id; if (n % 3 == 0) g.RowDefinitions.Add(new() { Height = GridLength.Auto }); var b = new Tap(Ui.Row(10, Ui.I(S.Icon(x.Id), 18, on ? "brand-ink" : "ink3", 1.6), Ui.Col(0, Ui.T(x.Name, 13, null, on ? 500 : 400, true), Ui.T(x.Desc, 12, "ink2", 400, true)).Grow()), () => { S.Scheme = x.Id; S.Auto = false; S.Touch(); }, on ? "brand-soft" : "surface", on ? "brand-soft" : "surface", on ? "brand" : "line", on ? "brand" : "line2") { Radius = new(10), Padding = new(12, 9, 12, 9), Margin = new(0, n < 3 ? 0 : 8, 0, 0) }.Name(x.Name); AutomationProperties.SetItemStatus(b, on ? "已选中" : ""); g.Children.Add(b.At(n / 3, n % 3 * 2)); n++;
        }
        return Ui.Col(8, Ui.Row(8, Ui.T("检查方案", 13, null, 600), S.File != null && S.Auto && Files.Supported(S.File.Name) ? Ui.T("已按文件名推荐", 12, "ink2") : null, new Border().Grow(), Ui.Link("查看规则", () => { S.SchemeSel = S.Scheme; S.Nav(Pg.Schemes); })), g);
    }
    static FrameworkElement RefRow()
    {
        var t = S.Tpl(S.Ref); int all = t == null ? 0 : t.Rules.Count - t.Excluded.Count; var name = t != null ? Ui.T(t.Name, 13, null, 400, true) : Ui.TR(13, null, Ui.R("附加通知文件或标准模板 "), Ui.R("（可选）", "ink3")); string sub = t == null ? "作为本次检查的参考依据，用于核对附件清单与格式要求" : all == 0 ? "没有从中识别到可核对的要求" : t.Confirmed.Count == 0 ? $"提取到 {all} 条要求，确认后才会参与检查" : $"已确认 {t.Confirmed.Count} / {all} 条要求，将用它们核对当前文档";
        return Ui.Box(Ui.Row(12, Ui.I("Paperclip", 17, "ink3", 1.6), Ui.Col(0, name, Ui.T(sub, 12, t != null && t.Confirmed.Count == 0 && all > 0 ? "warn" : "ink2")).Grow(), t != null ? Ui.Btn("移除", () => { S.Ref = null; S.Touch(); }, "ghost") : null, t != null && all > 0 ? Ui.Btn(t.Confirmed.Count == 0 ? "确认要求" : "查看要求", () => Dialogs.RefRules(t), t.Confirmed.Count == 0 ? "primary" : "default") : null, Ui.Btn(t != null ? "更换" : "添加依据", Dialogs.OpenRef)), "surface", "line", 10, new(12, 10, 12, 10));
    }
    static FrameworkElement Recent()
    {
        var l = S.D.History.DistinctBy(h => h.Name + h.Path).Take(5).ToList(); return Ui.Col(8, Ui.Row(8, Ui.T("最近检查", 13, null, 600).Grow(), Ui.Link("全部文档", () => S.Nav(Pg.Recent))), l.Count > 0 ? Ui.List(l.Select(FileRow)) : Ui.Box(Ui.Row(8, Ui.I("BadgeCheck", 16, "ink2"), Ui.T("检查过的文档会显示在这里", 13, "ink2")), pad: new(16, 24, 16, 24)));
    }
    public static (string T, string C) State(HistRow h) { int t = h.N.Sum(); return t == 0 ? ("未发现问题", "ok") : h.Handled >= t ? ("已处理完", "ok") : h.Handled > 0 ? ($"已处理 {h.Handled} / {t}", "ink2") : ("未处理", "warn"); }
    public static Tap FileRow(HistRow h)
    {
        var (t, c) = State(h); return new Tap(Ui.Row(12, Ui.FileIcon(h.Name, 18), Ui.T(h.Name, 13, null, 400, true).Grow(), (h.N.Sum() > 0 ? Ui.Counts(h.N) : Ui.T("0 个问题", 12, "ink3")).W(180), Ui.T(t, 12, c, 400, true).W(88), new Border { Width = 104, Child = Ui.T(Ui.When(h.At), 12, "ink2", 400, true) }.Tip($"{h.At:yyyy/MM/dd HH:mm}"), Ui.I("ChevronRight", 15, "ink3")), () => S.OpenHist(h), null, "sub") { Padding = new(12, 8, 12, 8), Radius = default }.Tip(h.Path.StartsWith("sample:") ? "内置示例" : h.Path).Name(h.Name);
    }
}

public sealed class CheckingPage : View
{
    readonly ScrollViewer sv; RunState? had; Phase ph; readonly Border thumb = new(), list = new(), card = new(), bar = new(); FrameworkElement? body; public CheckingPage() => sv = Sc();
    public override void Render()
    {
        var r = S.Run; if (r == null) return; if (had != r || body == null) { had = r; ph = r.Phase; foreach (var b in new[] { thumb, list, card, bar }) { if (b.Parent is Panel p) p.Children.Remove(b); b.Child = null; } var g = new Grid { MaxWidth = 860, Margin = new(32, 56, 32, 56), VerticalAlignment = VerticalAlignment.Top }; g.ColumnDefinitions.Add(new() { Width = GridLength.Auto }); g.ColumnDefinitions.Add(new()); g.Children.Add(Ui.Col(12, thumb, Ui.T($"{Files.KindName(Files.KindOf(r.File.Name))} · {r.File.SizeText}", 12, "ink2").Center()).Top().M(0, 0, 32, 0)); g.Children.Add(Ui.Col(0, Ui.Row(10, Ui.FileIcon(r.File.Name, 18).M(0, 2), Ui.T(r.File.Name, 16, null, 600).Grow()).Top(), Ui.T($"方案：{r.Scheme.Name}{(r.Ref != null ? $" · 依据：{r.Ref.Name}" : "")}", 13, "ink2").M(0, 4), bar.M(0, 20, 0, 20), card, list).At(0, 1)); card.Child = null; pw = null; sv.Content = body = g; }
        thumb.Child = Cover(r); int pct = (int)Math.Round(r.Pct); bar.Child = Ui.Col(8, Ui.Row(8, Ui.T(r.Phase == Phase.Locked ? "等待解锁" : r.Phase == Phase.Failed ? r.Partial ? "已暂停" : "检查未完成" : pct >= 100 ? "正在整理结果" : r.Steps[StepId.Ai] == Step.Run && r.Ai ? "正在检查（已用本机模型时可能需要一两分钟，可随时关闭）" : "正在检查").Grow(), Ui.T($"{pct}%", 13, "ink2")), Ui.Bar(r.Pct));
        if (r.Phase == Phase.Locked) { if (pw == null || r.Wrong && err != null && err.Text == "") card.Child = Locked(r); } else { pw = null; card.Child = r.Phase == Phase.Failed ? Failed(r) : null; } ph = r.Phase;
        list.Child = r.Phase == Phase.Locked ? null : Ui.Col(0, Ui.List(S.Steps.Select(x => Line(r, x.Id, x.Name))), r.Phase == Phase.Running ? Ui.Row(12, Ui.Btn("取消检查", () => S.Cancel()), Ui.T("检查期间不会修改原文件", 12, "ink2")).M(0, 16) : null);
    }
    static FrameworkElement Line(RunState r, StepId id, string name)
    {
        var v = r.Steps[id]; var ic = v switch { Step.Done => Ui.I("Check", 16, "ok", 2.25), Step.Run => Ui.I("LoaderCircle", 16, "brand-ink").Spin(), Step.Fail => Ui.I("X", 16, "crit"), Step.Part => Ui.I("TriangleAlert", 15, "warn"), Step.Skip => Ui.I("Minus", 16, "ink3"), _ => Ui.I("CircleDashed", 15, "line2") }; int n = r.Found.GetValueOrDefault(id);
        var t = v == Step.Skip ? Ui.T(id == StepId.Attach ? r.Ref == null ? "未附通知文件，已跳过" : "依据中的要求尚未确认，已跳过" : "已关闭", 12, "ink3") : v == Step.Part ? Ui.T(r.PartText, 12, "warn") : v == Step.Done && id == StepId.Structure ? Ui.T($"共 {r.Pages} 页", 12, "ok") : v == Step.Done && n > 0 ? Ui.T($"{n} 处需要留意", 12, "ink2") : v == Step.Done ? Ui.T("通过", 12, "ok") : null; var sw = id == StepId.Ai && v is Step.Wait or Step.Run && id == StepId.Ai ? Ui.Row(8, Ui.T("在本机运行", 12, "ink2"), Ui.Switch(r.Ai, on => S.Toggle(r, on), "AI 辅助语义检查")) : null;
        return Ui.Row(12, new Border { Width = 16, Child = ic }, Ui.T(name, 13, v is Step.Wait or Step.Skip ? "ink3" : null, v == Step.Run ? 500 : 400, true).Grow(), t, sw).M(12, 0, 12, 0).H(36);
    }
    static FrameworkElement Cover(RunState r)
    {
        double W = r.Cover?.W ?? 595, H = r.Cover?.H ?? 842, k = (W > H ? 232 : 200) / W; var g = new Grid { Width = W * k, Height = H * k }; var bg = new Border { BorderThickness = new(1), CornerRadius = new(6) }.Ref(Border.BorderBrushProperty, "line").Ref(Border.BackgroundProperty, "surface").Ref(EffectProperty, "e2"); g.Children.Add(bg);
        if (r.Cover != null && r.Phase != Phase.Locked) { g.Children.Add(new Border { Child = new PageView(r.Cover, r.Pdf, (W * k - 2) / W), Margin = new(1) }); if (r.Phase == Phase.Running && Ui.Motion) { var ln = new Border { Height = 1, VerticalAlignment = VerticalAlignment.Top }.Ref(Border.BackgroundProperty, "brand"); var t = new TranslateTransform(0, scan % (H * k)); ln.RenderTransform = t; g.Children.Add(ln); scan += 28; } } else if (r.Phase == Phase.Locked) g.Children.Add(Ui.I("LockKeyhole", 30, "ink3", 1.25).Mid()); else if (r.Phase == Phase.Failed) g.Children.Add(Ui.I("FileWarning", 30, "ink3", 1.25).Mid()); else { var c = Ui.Col(10); foreach (var w in new[] { .7, 1, .92, 1, .6, 1, .84 }) c.Children.Add(new Border { Height = 10, CornerRadius = new(4), Width = 150 * w, HorizontalAlignment = HorizontalAlignment.Left }.Ref(Border.BackgroundProperty, "hover").Self("start")); c.Margin = new(24); g.Children.Add(c); }
        return g;
    }
    static double scan; PasswordBox? pw; TextBlock? err;
    FrameworkElement Locked(RunState r)
    {
        pw = new PasswordBox().Name("打开密码"); err = Ui.T(r.Wrong ? "密码不正确，请重试" : r.File.Sample ? "示例密码：2026" : "", 12, r.Wrong ? "crit" : "ink2"); if (r.Wrong) pw.Ref(Control.BorderBrushProperty, "crit"); var box = pw; void Go() { if (box.Password == "") { err!.Text = "请输入打开密码"; err.Ref(TextBlock.ForegroundProperty, "crit"); box.Focus(); return; } err!.Text = ""; S.Unlock(box.Password); } box.KeyDown += (_, e) => { if (e.Key == System.Windows.Input.Key.Enter) { e.Handled = true; Go(); } }; box.Loaded += (_, _) => box.Focus();
        return Ui.Box(Ui.Col(0, Ui.Row(8, Ui.I("LockKeyhole", 16), Ui.T("此文档受密码保护", 13, null, 500)), Ui.T("输入打开密码后继续检查。密码只在本次检查中使用，不会保存。", 13, "ink2").M(0, 4), Ui.Row(8, pw.Grow(), Ui.Btn("解锁并检查", Go, "primary")).M(0, 12, 0, 0), err.M(0, 8, 0, 0), Ui.Under(Ui.Btn("返回，选择其他文件", () => S.Cancel(false), "ghost").Left().M(-12, 12), true, "t").M(0, 12)), pad: new(16));
    }
    static FrameworkElement Failed(RunState r) => Ui.Box(Ui.Col(0, Ui.Row(8, Ui.I("FileWarning", 16, "crit"), Ui.T(r.Partial ? "有一项内容未能检查" : "检查失败", 13, "crit", 500)), Ui.T(r.Error + "。").M(0, 4), Ui.T(r.Partial ? "跳过后，其余内容会照常检查，这部分会列入“未检查项目”。" : r.Hint, 13, "ink2"), Ui.Row(8, r.Partial ? Ui.Btn("跳过并继续", () => r.Ask?.TrySetResult(true), "primary") : Ui.Btn("选择其他文件", () => { S.Cancel(false); Dialogs.OpenFile(); }, "primary"), Ui.Btn("重试", () => { r.Ask?.TrySetResult(false); S.Start(r.File.Sample ? r.File : FileRef.Of(r.File.Path), r.Scheme.Id, r.Ref?.Id, r.Carry, r.At, r.Pw, r.After); }, icon: "RotateCcw"), r.Partial ? Ui.Btn("取消检查", () => S.Cancel(), "ghost") : Ui.Btn("返回", () => S.Cancel(false), "ghost")).M(0, 12, 0, 0)), "crit-soft", null, 10, new(16)).M(0, 0, 0, 16);
}

public sealed class DonePage : View
{
    readonly ScrollViewer sv; public DonePage() => sv = Sc(); public override void Enter() => sv.ScrollToTop();
    static FrameworkElement Group(string icon, string tone, string title, List<FrameworkElement> l, string empty) => Ui.Col(6, Ui.Row(8, Ui.I(icon, 16, tone, 1.9), Ui.T(title, 13, null, 600), Ui.T(l.Count.ToString(), 13, "ink2")), Ui.List(l.Count == 0 ? [Ui.T(empty, 13, "ink2").M(12, 10, 12, 10)] : l));
    static FrameworkElement Item(Issue i, string? note = null) => new Tap(Ui.Row(10, Ui.SevIcon(i.Sev, 15), Ui.Col(0, Ui.T(i.Title, 13, null, 400, true), Ui.T(note ?? i.Where, 12, "ink2", 400, true)).Grow(), Ui.T(Report.SevName[(int)i.Sev], 12, "ink3"), Ui.I("ArrowRight", 14, "ink3")), () => { S.Nav(Pg.Workbench); S.Focus(i.Id); }, null, "sub") { Padding = new(12, 8, 12, 8), Radius = default }.Name(i.Title);
    public override void Render()
    {
        var s = S.Doc!; List<Issue> By(params Status[] st) => s.Issues.Where(i => st.Contains(s.Status[i.Id])).ToList(); var (fix, op, ign, conf) = (By(Status.Fixed), By(Status.Open), By(Status.Ignored, Status.Always), By(Status.Confirmed)); int crit = op.Count(i => i.Sev == Sev.Critical); bool can = s.Src.CanFix;
        FrameworkElement Card(string cap, UIElement tag, string name, bool saved, bool dash) { var g = new Grid(); var r = new System.Windows.Shapes.Rectangle { RadiusX = 10, RadiusY = 10, StrokeThickness = 1 }.Ref(System.Windows.Shapes.Shape.StrokeProperty, saved ? "brand" : dash ? "line2" : "line").Ref(System.Windows.Shapes.Shape.FillProperty, saved ? "brand-soft" : "surface"); if (dash && !saved) r.StrokeDashArray = [4, 3]; g.Children.Add(r); g.Children.Add(Ui.Row(12, Ui.FileIcon(name.Contains('.') ? name : s.File.Name, 28), Ui.Col(2, Ui.Row(8, Ui.T(cap, 12, "ink2"), tag), Ui.T(name)).Grow()).Pad(14)); return g; }
        var two = new Grid(); foreach (var w in new[] { new GridLength(1, GridUnitType.Star), new(44), new(1, GridUnitType.Star) }) two.ColumnDefinitions.Add(new() { Width = w }); two.Children.Add(Card("原始文档", s.SavedOver ? Ui.Tag("已被覆盖", "crit") : Ui.Tag("未改动"), s.File.Name, false, false)); two.Children.Add(Ui.I("ArrowRight", 18, "ink3").Mid().At(0, 1)); two.Children.Add(Card("修复后副本", !can ? Ui.Tag("不适用") : s.Saved != null ? Ui.Tag("已保存", "ok") : Ui.Tag("未保存", "warn"), !can ? "这种格式只提供检查，请在原软件中修改" : s.Saved != null ? Path.GetFileName(s.Saved) : fix.Count > 0 ? $"包含 {fix.Count} 项修复" : "还没有应用任何修复", s.Saved != null, true).At(0, 2));
        var btns = Ui.Row(8, Ui.Btn("另存为", Dialogs.SaveAs, s.Saved != null || !can ? "default" : "primary", icon: "Save", off: !can), Ui.Btn("导出 PDF 检查报告", () => Dialogs.ReportOne(), s.Saved != null || !can ? "primary" : "default", icon: "FileOutput"), Ui.Btn("预览修改", Dialogs.Changes, icon: "Eye", off: fix.Count == 0), Ui.Btn("打开文件位置", () => Native.Reveal(s.Saved!), icon: "FolderOpen", off: s.Saved == null).Tip(s.Saved != null ? s.Saved : "保存副本后可用"), Ui.Btn("撤销修改", S.Undo, icon: "Undo2", off: s.Undo.Count == 0)).Wrapped();
        var cols = new Grid(); cols.ColumnDefinitions.Add(new()); cols.ColumnDefinitions.Add(new() { Width = new(20) }); cols.ColumnDefinitions.Add(new()); cols.Children.Add(Ui.Col(20, Group("UserSearch", "warn", "仍需人工确认", [.. op.Select(i => Item(i))], "没有待确认的问题"), Group("CircleDashed", "ink3", "未能检查的项目", [.. s.Skipped.Select(x => Ui.Row(12, Ui.T(x.Name).Grow(), Ui.T(x.Reason, 12, "ink2").MaxW(230)).M(12, 8, 12, 8))], "所有项目均已检查")).Up()); cols.Children.Add(Ui.Col(20, Group("CircleCheck", "ok", "已修复", [.. fix.Select(i => Item(i, i.FixedNote ?? i.After))], "还没有修复任何问题"), conf.Count > 0 ? Group("CircleCheck", "ok", "您已确认", [.. conf.Select(i => Item(i))], "") : null, Group("EyeOff", "ink3", "已忽略", [.. ign.Select(i => Item(i))], "没有忽略任何问题")).Up().At(0, 2));
        sv.Content = Ui.Page(1024, Ui.Col(0, Ui.Row(12, Ui.Col(0, Ui.T(s.Saved != null ? s.SavedOver ? "修复已写入原稿" : "修复副本已保存" : fix.Count > 0 ? "修复已完成，尚未保存副本" : "处理结果", 20, null, 600), Ui.T(op.Count > 0 ? $"提交前还有 {op.Count} 项需要您确认{(crit > 0 ? $"，其中 {crit} 项为严重问题" : "")}。" : s.Issues.Count > 0 ? "所有问题均已处理。提交前请再通读一遍全文。" : "已检查的项目均未发现问题。", 13, "ink2")).Grow(), Ui.Btn("返回工作台", () => S.Nav(Pg.Workbench))).Top(), two.M(0, 16), btns.M(0, 12, 0, 24), cols));
    }
}

public sealed class RecentPage : View
{
    readonly ContentControl list = new() { IsTabStop = false }, seg = new() { IsTabStop = false }; string q = "", f = "all";
    public RecentPage() => Sc(Ui.Page(1064, Ui.Col(0, Ui.PageHead("最近文档", "每份文档显示最近一次的检查结果", Search("搜索文件名", v => { q = v; Render(); }), seg), list)));
    public static FrameworkElement Search(string hint, Action<string> go) { var g = new Grid { Width = 220, VerticalAlignment = VerticalAlignment.Center }; var t = Ui.Field("", go, hint); t.Padding = new(27, 0, 8, 0); g.Children.Add(t); g.Children.Add(Ui.I("Search", 15, "ink3").Left().M(10)); return g; }
    public override void Render()
    {
        seg.Content = Ui.Seg(f, x => { f = x; Render(); }, "状态", ("all", "全部"), ("todo", "未完成"), ("done", "已完成")).W(220); var l = S.D.History.DistinctBy(h => h.Name + h.Path).Where(h => h.Name.Contains(q, StringComparison.CurrentCultureIgnoreCase) && (f == "all" || f == "done" == h.Handled >= h.N.Sum())).ToList();
        list.Content = l.Count > 0 ? Ui.List(l.Select(StartPage.FileRow)) : Ui.Box(S.D.History.Count > 0 ? Ui.Empty("FileSearch", "没有符合条件的文档", "换个关键词，或切换到“全部”。") : Ui.Empty("Clock3", "还没有检查过文档", "", Ui.Btn("选择文件", () => S.Nav(Pg.Start), "primary").Center().M(0, 12)));
    }
}
public sealed class HistoryPage : View
{
    readonly ContentControl list = new() { IsTabStop = false }; string q = ""; public HistoryPage() => Sc(Ui.Page(1144, Ui.Col(0, Ui.PageHead("检查记录", "记录只保存在本机，不包含文档正文", RecentPage.Search("搜索文件名或方案", v => { q = v; Render(); })), list)));
    public static Grid Table(double[] w) { var g = new Grid(); foreach (var x in w) g.ColumnDefinitions.Add(new() { Width = x < 0 ? new(-x, GridUnitType.Star) : new(x) }); return g; }
    public static Grid Cells(double[] w, params FrameworkElement?[] c) { var g = Table(w); for (int i = 0; i < c.Length; i++) if (c[i] is { } e) { e.VerticalAlignment = VerticalAlignment.Center; g.Children.Add(e.At(0, i)); } return g; }
    public override void Render()
    {
        double[] w = S.W < 1240 ? [100, -1, 100, 150, 92, 166] : [118, -1, 116, 164, 104, 208]; string Sn(HistRow h) => S.SchemeName(h.Scheme, h.SchemeName); var l = S.D.History.Where(h => h.Name.Contains(q, StringComparison.CurrentCultureIgnoreCase) || Sn(h).Contains(q)).Take(400).ToList(); if (l.Count == 0) { list.Content = Ui.Box(Ui.Empty("FileSearch", q != "" ? "没有匹配的记录" : "还没有检查记录", q != "" ? "换个关键词再试。" : "完成一次检查后，结果会保存在这里。")); return; }
        var rows = new List<UIElement> { Cells(w, [.. new[] { "检查时间", "文件", "方案", "发现问题", "处理状态" }.Select(t => Ui.T(t, 12, "ink2", 400, true).M(12))]).H(36) }; foreach (var h in l) { var (t, c) = StartPage.State(h); rows.Add(Hover(Cells(w, Ui.T(Ui.When(h.At), 13, "ink2", 400, true).M(12), Ui.Row(8, Ui.FileIcon(h.Name, 16), Ui.T(h.Name, 13, null, 400, true).Grow()).M(12, 0, 12, 0).Tip(h.Path.StartsWith("sample:") ? "内置示例" : h.Path), Ui.T(Sn(h), 13, null, 400, true).M(12), Ui.Counts(h.N).M(12), Ui.T(t, 13, c, 400, true).M(12), Ui.Row(4, Ui.Btn("打开", () => S.OpenHist(h), s: "sm"), Ui.Btn("查看报告", () => S.OpenHist(h, () => Dialogs.ReportOne()), s: "sm"), Ui.IBtn("Trash2", "删除记录", () => { S.D.History.Remove(h); S.Save(); S.Say("已删除这条检查记录，文档不受影响"); }, false, 15, 28)).Just("end").M(0, 0, 8, 0)).H(41))); } list.Content = Ui.List(rows);
    }
    public static Border Hover(FrameworkElement e) { var b = new Border { Child = e, Background = Brushes.Transparent }; b.MouseEnter += (_, _) => b.Ref(Border.BackgroundProperty, "sub"); b.MouseLeave += (_, _) => b.Background = Brushes.Transparent; return b; }
}

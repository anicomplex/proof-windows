using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Microsoft.Win32;
using Proof.Core;
using Proof.Layout;
namespace Proof.UI;

/// <summary>对话框。同一时间只显示一个，关闭后焦点回到原来的控件。</summary>
public static class Dialogs
{
    public static Border? Host; public static bool Any => Host?.Child != null; static bool locked; static IInputElement? back; static Action? closing;
    public static void Close() { if (Host == null || Host.Child == null || locked) return; Host.Child = null; Host.Visibility = Visibility.Collapsed; var c = closing; closing = null; c?.Invoke(); if (back is UIElement b && PresentationSource.FromVisual(b) != null) b.Focus(); back = null; }
    static void Show(string title, UIElement body, double width, UIElement?[]? foot, UIElement? sub = null, bool flush = false, double height = double.NaN)
    {
        locked = false; if (Any) { var b = back; Close(); back = b; } else back = Keyboard.FocusedElement; var d = Ui.Dialog(title, body, width, Close, sub, foot, flush, height); d.Margin = new(16, 24, 16, 24); d.MaxWidth = width; if (!double.IsNaN(height)) { d.Height = double.NaN; d.MaxHeight = height; }
        Host!.Child = d; Host.Visibility = Visibility.Visible; d.Dispatcher.BeginInvoke(System.Windows.Threading.DispatcherPriority.Input, () => { if (d.IsVisible && !d.IsKeyboardFocusWithin) d.Focus(); });
    }
    static TextBlock Sub(string t) => Ui.T(t, 13, "ink2"); static TextBlock Note(string t) => Ui.T(t, 12, "ink2");
    /// <summary>自己保存状态的复选框，切换时不重建整个对话框</summary>
    static Border Check(bool on, Action<bool> set, Func<UIElement> body, string? label = null) { var b = new Border(); void Up() { var f = b.Child?.IsKeyboardFocusWithin == true; b.Child = Ui.Tick(on, v => { on = v; Up(); set(v); }, body(), label); if (f) b.Dispatcher.BeginInvoke(() => b.Child.Focus()); } Up(); return b; }

    /* ── 打开文件 ── */
    const string Docs = "支持的文档|*.docx;*.docm;*.dotx;*.doc;*.wps;*.xlsx;*.xlsm;*.xls;*.et;*.csv;*.pptx;*.pptm;*.ppt;*.dps;*.pdf|所有文件|*.*", RefDocs = "通知、指南与模板|*.docx;*.docm;*.dotx;*.dotm;*.doc;*.dot;*.pdf|所有文件|*.*";
    static string[] Ask(string title, string filter, bool multi) { var d = new OpenFileDialog { Title = title, Filter = filter, Multiselect = multi, CheckFileExists = true }; if (S.Set.LastDir is { } x && Directory.Exists(x)) d.InitialDirectory = x; if (d.ShowDialog(Application.Current.MainWindow) != true || d.FileNames.Length == 0) return []; Dir(d.FileNames[0]); return d.FileNames; }
    static void Dir(string file) { S.Set.LastDir = Path.GetDirectoryName(file); S.Save(); }
    public static void OpenFile() { var l = Ask("选择要检查的文件", Docs, true); if (l.Length > 0) S.PickPaths(l); }
    public static void OpenBatch() { var l = Ask("选择多个文件", Docs, true); if (l.Length > 0) S.AddBatch(l.Select(FileRef.Of)); }
    public static void OpenFolder() { var d = new OpenFolderDialog { Title = "选择文件夹" }; if (S.Set.LastDir is { } x && Directory.Exists(x)) d.InitialDirectory = x; if (d.ShowDialog(Application.Current.MainWindow) != true) return; S.Set.LastDir = d.FolderName; S.Save(); S.PickPaths([d.FolderName]); }
    public static async void ImportTpl() { var l = Ask("导入通知、指南或模板", RefDocs, false); if (l.Length == 0) return; int n = S.D.Templates.Count; var t = await S.Import(FileRef.Of(l[0])); if (t == null) return; S.TplSel = t.Id; if (S.D.Templates.Count == n) S.Say("这份模板已经导入"); S.Nav(Pg.Templates); }
    public static void OpenRef()
    {
        async void Use(FileRef f) { Close(); var t = await S.Import(f); if (t == null) return; S.Ref = t.Id; S.Touch(); } UIElement Row(string name, string sub, Action go) => new Tap(Ui.Row(10, Ui.FileIcon(name, 17), Ui.Col(0, Ui.T(name, 13, null, 400, true), Ui.T(sub, 12, "ink2", 400, true)).Grow(), Ui.I("ChevronRight", 15, "ink3")), go, null, "sub") { Padding = new(12, 7, 12, 7), Radius = default }.Name(name);
        var have = S.D.Templates; var body = Ui.Col(0); if (have.Count > 0) { body.Children.Add(Ui.T("已导入", 12, "ink2").M(0, 0, 0, 6)); body.Children.Add(Ui.List(have.Select(t => Row(t.Name, $"{t.Kind} · 已确认 {t.Confirmed.Count} / {t.Rules.Count - t.Excluded.Count} 条要求", () => { S.Ref = t.Id; Close(); S.Touch(); }))).M(0, 0, 0, 16)); }
        var smp = Samples.Refs.Where(r => have.All(t => t.Name != r.Name)).ToList(); if (smp.Count > 0) { body.Children.Add(Ui.T("内置示例", 12, "ink2").M(0, 0, 0, 6)); body.Children.Add(Ui.List(smp.Select(r => Row(r.Name, r.Name.Contains("模板") ? "Word 模板" : "PDF", () => Use(new(r.Name, "sample:" + r.Res, 0, default)))))); }
        Show("添加检查依据", body, 560, [Note("支持 Word、PDF 与 Word 模板").Grow(), Ui.Btn("取消", Close), Ui.Btn("从电脑选择文件", () => { var l = Ask("选择检查依据", RefDocs, false); if (l.Length > 0) Use(FileRef.Of(l[0])); }, "primary", icon: "FolderOpen")], Sub("申报通知、指南或标准模板，用来核对附件清单与格式要求"));
    }
    public static void SamplePicker()
    {
        string[] note = ["12 个问题，推荐", "3 个问题", "部分内容无法读取", "没有问题", "受密码保护", "文件损坏", "格式不支持"]; var l = Samples.All().Take(note.Length).ToList();
        Show("选择示例文件", Ui.List(l.Select((f, i) => new Tap(Ui.Row(10, Ui.FileIcon(f.Name, 17), Ui.Col(0, Ui.T(f.Name, 13, null, 400, true), Ui.T("示例：" + note[i], 12, "ink2", 400, true)).Grow(), Ui.T(f.SizeText, 12, "ink2", 400, true)), () => S.Pick(f), null, "sub") { Padding = new(12, 7, 12, 7), Radius = default }.Name(f.Name))), 620, [Note("内容为虚构，随软件附带，覆盖各种检查情形").Grow(), Ui.Btn("取消", Close)]);
    }
    /// <summary>从通知中提取的要求必须由用户确认后才参与检查</summary>
    public static void RefRules(Template t)
    {
        var l = t.Rules.Where(r => !t.Excluded.Contains(r.Id)).ToList(); var sel = new HashSet<string>(t.Confirmed.Count > 0 ? t.Confirmed : l.Select(r => r.Id)); var ok = Ui.Btn("", null, "primary"); void Up() { ((TextBlock)((Flex)ok.Content).Children[0]).Text = $"确认所选 {sel.Count} 条"; ok.Name($"确认所选 {sel.Count} 条"); } ok = Ui.Btn("确认", () => { t.Confirmed = [.. l.Select(r => r.Id).Where(sel.Contains)]; S.Save(); Close(); S.Touch(); }, "primary"); Up();
        Show("确认从文件中提取的要求", Ui.Col(12, Ui.Box(Ui.T("以下要求由软件在本机按固定句式提取，可能有误或遗漏。请对照原文确认，确认后才会参与检查。"), "info-soft", null, 10, new(12, 8, 12, 8)), Ui.List(l.Select(r => Check(sel.Contains(r.Id), v => { if (v) sel.Add(r.Id); else sel.Remove(r.Id); Up(); }, () => Ui.Col(0, Ui.TR(13, null, Ui.R(r.Item + "：", "ink2"), Ui.R(r.Need, null, 500)), Ui.T("原文：" + r.Source, 12, "ink2")), r.Item).M(12, 9, 12, 9)))), 640, [Note("也可以在“模板管理”中逐条对照").Grow(), Ui.Btn("取消", Close), ok], Sub(t.Name));
    }
    public static void Missing(HistRow h, Action? after) => Show("找不到原来的文件", Ui.Col(8, Ui.T($"“{h.Name}”已被移动、改名或删除。"), Ui.T("检查记录不保存文档正文，需要重新选择文件才能查看问题与报告。", 13, "ink2"), Ui.T("原位置：" + h.Path, 12, "ink3")), 480, [Ui.Btn("删除这条记录", () => { S.D.History.Remove(h); S.Save(); Close(); S.Touch(); }, "danger"), new Border().Grow(), Ui.Btn("取消", Close), Ui.Btn("重新选择文件", () => { var l = Ask("选择“" + h.Name + "”", Docs, false); if (l.Length == 0) return; Close(); S.Relocate(h, l[0], after); }, "primary")]);

    /* ── 比较两处 ── */
    static FrameworkElement Clip(Session s, Issue i, int q)
    {
        var r = s.Lay.Rects(Fixer.Map(i.Quotes[q].Loc, s.Doc)); int pg = r.Count > 0 ? r[0].Page : Math.Max(1, i.Quotes[q].Page); var p = s.Lay.Pages[Math.Clamp(pg - 1, 0, s.Lay.Pages.Count - 1)]; var c = new Grid { HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top }; var pv = new PageView(p, s.Src.Pdf, 1); var mv = new MarkView { L = r.Where(x => x.Page == pg).Select(x => new Mark(i, q, pg, x.R, x.Row)).ToList(), Active = i.Id, Side = false, IsHitTestVisible = false }; c.Children.Add(pv); c.Children.Add(mv);
        var sv = Ui.Scroll(c, true); var b = Ui.Box(sv, "canvas", "line", 8); b.Height = 250; bool once = false; sv.SizeChanged += (_, _) => { if (sv.ActualWidth < 10) return; double k = Math.Clamp(sv.ActualWidth / (p.W - 112), .9, 4 / 3.0); pv.Scale = mv.K = k; mv.InvalidateVisual(); if (once) return; once = true; sv.UpdateLayout(); if (mv.L.Count == 0) return; var u = mv.L.Select(m => m.R).Aggregate(Rect.Union); sv.ScrollToVerticalOffset(u.Y * k - (sv.ViewportHeight - Math.Min(u.Height * k, sv.ViewportHeight)) / 2); double x = Math.Min(56 * k, Math.Max(0, u.X * k - 20)); if (u.Right * k - x > sv.ViewportWidth) x = u.Right * k - sv.ViewportWidth + 30; sv.ScrollToHorizontalOffset(x); }; return b;
    }
    public static void Compare(Issue i)
    {
        var s = S.Doc!; var g = new Grid(); g.ColumnDefinitions.Add(new()); g.ColumnDefinitions.Add(new() { Width = new(16) }); g.ColumnDefinitions.Add(new()); for (int k = 0; k < Math.Min(2, i.Quotes.Count); k++) { int n = k; var q = i.Quotes[k]; g.Children.Add(Ui.Col(6, Ui.Row(8, Ui.T(q.Label, 13, null, 500, true).Grow(), Ui.Link("在文档中定位", () => { Close(); S.Nav(Pg.Workbench); S.Focus(i.Id, n); })), Clip(s, i, k)).At(0, k * 2)); }
        var body = Ui.Col(16, g); if (i.Diff.Count > 0) { double[] w = [-1, -1, -1, -1]; var l = new List<UIElement> { HistoryPage.Cells(w, Note("项目"), Note(i.Quotes[0].Label.Split(" · ")[0]), Note(i.Quotes[^1].Label.Split(" · ")[0]), Note("结果")).H(32) }; foreach (var d in i.Diff) l.Add(HistoryPage.Cells(w, Ui.T(d.Name), Ui.T(d.A), Ui.T(d.B), Ui.T(d.Result, 13, d.Same ? "ok" : "crit")).H(36)); var t = Ui.Col(0); for (int k = 0; k < l.Count; k++) t.Children.Add(Ui.Under(l[k], k < l.Count - 1)); body.Children.Add(t); }
        Show("比较两处：" + i.Title, body, 1000, [Note("交稿不判断哪一处正确，请核对后在原文中修改").Grow(), Ui.Btn("关闭", Close), s.Status[i.Id] == Status.Open ? Ui.Btn("标记为已确认", () => { Close(); S.Mark([i.Id], Status.Confirmed, "已确认：" + i.Title); }, "primary", icon: "Check") : null], Sub(i.Why));
    }

    /* ── 修复 ── */
    public static void FixPreview(Issue i)
    {
        var s = S.Doc!; bool dup = i.Changes.Count > 0 && i.Changes[0].Group == "修改前"; int pages = s.Lay.Pages.Count; var body = Ui.Col(0); if (dup)
        {
            foreach (var c in i.Changes) { int a = Math.Clamp(c.Loc.Start, 0, c.Text.Length), b = Math.Clamp(c.Loc.End, a, c.Text.Length); FrameworkElement P(params System.Windows.Documents.Inline[] l) => Ui.Box(Ui.TR(13, null, l), null, "line", 10, new(12, 8, 12, 8)).M(0, 4, 0, 12); body.Children.Add(Note("修改前")); body.Children.Add(P(Ui.R(c.Text[..a]), Ui.R(c.Text[a..b], "crit", 400, true, 0, "crit-soft"), Ui.R(c.Text[b..]))); body.Children.Add(Note("修改后")); body.Children.Add(P(Ui.R(c.Text[..a] + c.Text[b..]))); }
        }
        else foreach (var g in i.Changes.GroupBy(c => c.Group)) { body.Children.Add(Ui.T(g.Key, 13, null, 500).M(0, body.Children.Count > 0 ? 16 : 0, 0, 6)); body.Children.Add(Ui.List(g.Take(300).Select(c => { int p = s.Lay.PageOf(c.Loc.Para, c.Loc.Start); return Ui.Row(12, Ui.T(p > 0 ? $"第 {p} {s.Unit}" : "", 13, "ink2", 400, true).W(64), (c.Kind switch { "删除" => Ui.TR(13, null, Ui.R(c.Text, "ink3", 400, true), Ui.R("（删除）")), "插入" => Ui.TR(13, null, Ui.R(c.Text, "ok"), Ui.R("（插入）")), _ => Ui.TR(13, null, Ui.R(c.Text), Ui.R(c.Kind != "" && c.Kind != "隐藏" ? $"（{c.Kind}）" : "", "ink2")) }).Grow()).Top().M(12, 6, 12, 6); }))); if (g.Count() > 300) body.Children.Add(Note($"另有 {g.Count() - 300} 处未列出").M(0, 6)); }
        bool rev = i.Rule == "review" || i.Changes.Any(c => c.Group.Contains("修订") || c.Group.Contains("批注")); var ok = Ui.Btn("应用修复", () => { Close(); S.Mark([i.Id], Status.Fixed, rev ? (i.FixedNote ?? "已修复：" + i.Title) : "已修复：" + i.Title); S.Focus(i.Id); }, "primary", off: true);
        Show(rev ? "接受修订并删除批注" : dup ? "删除重复内容" : "预览修复：" + i.Title, body, 620, [Check(false, v => ok.IsEnabled = v, () => Ui.T(rev ? "我已逐条查看以上修订与批注" : dup ? "我已对照原文，确认内容重复" : "我已逐条查看，确认可以删除")).Grow(), Ui.Btn("取消", Close), ok], Sub("修改只写入修复副本，原稿保持不变"));
    }
    public static void BatchFix()
    {
        var s = S.Doc!; var l = s.Issues.Where(i => i.Fix == FixMode.Auto && s.Status[i.Id] == Status.Open).ToList(); int hold = s.Open - l.Count; var sel = l.Select(i => i.Id).ToHashSet(); if (l.Count == 0) return; var ok = Ui.Btn("修复", () => { Close(); S.Mark(l.Select(i => i.Id).Where(sel.Contains), Status.Fixed, $"已修复 {sel.Count} 项格式问题"); }, "primary"); void Up() { ((TextBlock)((Flex)ok.Content).Children[0]).Text = $"修复所选 {sel.Count} 项"; ok.Name("修复所选"); ok.IsEnabled = sel.Count > 0; } Up();
        Show("一键修复格式问题", Ui.Col(12, Ui.List(l.Select(i => Check(true, v => { if (v) sel.Add(i.Id); else sel.Remove(i.Id); Up(); }, () => Ui.Col(0, Ui.TR(13, null, Ui.R(i.Title, null, 500), Ui.R("　" + i.Where, "ink2", 400, false, 12)), Ui.TR(13, null, Ui.R(i.Before ?? "", "ink2"), Ui.R("　→　", "ink3"), Ui.R(i.After ?? "", "ok"))), i.Title).M(12, 9, 12, 9))), hold > 0 ? Ui.T($"另有 {hold} 项涉及金额、日期、单位名称或正文内容，需要您逐项确认，不在一键修复范围内。", 13, "ink2") : null), 620, [Ui.Btn("取消", Close), ok], Sub("只包含结果确定的格式与属性调整，每项都可以单独撤销"));
    }
    public static void Changes()
    {
        var s = S.Doc!; var l = s.Fixed.ToList(); if (l.Count == 0) { Close(); return; }
        Show("预览修改", Ui.List(l.Select(i => Ui.Row(12, Ui.SevIcon(i.Sev, 15), Ui.Col(0, Ui.TR(13, null, Ui.R(i.Title, null, 500), Ui.R("　" + i.Where, "ink2", 400, false, 12)), Ui.TR(13, null, Ui.R(i.Before ?? "", "ink2", 400, true), Ui.R("　→　", "ink3"), Ui.R(i.After ?? "已修改", "ok"))).Grow(), Ui.Btn("查看", () => { Close(); S.Nav(Pg.Workbench); S.Focus(i.Id); }, s: "sm"), Ui.Btn("撤销", () => { S.Mark([i.Id], Status.Open, "已恢复为待处理：" + i.Title); Changes(); }, s: "sm")).M(12, 9, 12, 9))), 640, [Ui.Btn("完成", Close, "primary")], Sub($"共 {l.Count} 项，只写入修复副本"));
    }

    /* ── 另存为 ── */
    public static void SaveAs()
    {
        var s = S.Doc!; if (!s.Src.CanFix) return; if (s.Busy) { S.Say("正在更新预览，请稍候再保存"); return; } string ext = S.Ext(s), bas = Path.GetFileNameWithoutExtension(s.File.Name), dir = s.File.Folder; if (s.Saved != null) dir = Path.GetDirectoryName(s.Saved)!; int fx = s.Fixed.Count(); bool agree = false, busy = false; string? err = null; if (!Directory.Exists(dir)) dir = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
        string Free(string n) { var x = n; for (int k = 2; File.Exists(Path.Combine(dir, x + ext)); k++) x = $"{n}（{k}）"; return x; } var name = Ui.Field(s.Saved != null ? Path.GetFileNameWithoutExtension(s.Saved) : Free(bas + S.Set.Suffix), null, "", "文件名"); var where = Ui.T("", 13, null, 400, true); var info = new Border(); var bad = Ui.T("", 12, "crit"); var foot = new Border(); string Target() => Path.Combine(dir, name.Text.Trim() + ext); bool Same() => !s.File.Sample && string.Equals(Path.GetFullPath(Target()), Path.GetFullPath(s.File.Path), StringComparison.OrdinalIgnoreCase);
        async void Go() { var t = Target(); bool over = Same(); busy = locked = true; err = null; Up(); err = await S.SaveTo(s, t, over); busy = locked = false; if (err != null) { Up(); return; } S.Set.LastDir = Path.GetDirectoryName(t); Close(); S.Say(over ? "修复已写入原稿" : "修复副本已保存", "ok", "打开文件位置", () => Native.Reveal(t)); }
        void Up()
        {
            var n = name.Text.Trim(); bool inv = n.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0 || n.EndsWith('.'), same = n != "" && !inv && Same(), own = n != "" && !inv && s.Saved != null && string.Equals(Target(), s.Saved, StringComparison.OrdinalIgnoreCase), taken = n != "" && !inv && !same && !own && File.Exists(Target()); where.Text = dir; where.ToolTip = dir; bad.Text = inv ? "文件名不能包含 \\ / : * ? \" < > |，也不能以句点结尾" : taken ? "这个位置已有同名文件，请换一个文件名" : ""; bad.Visibility = bad.Text == "" ? Visibility.Collapsed : Visibility.Visible; name.Ref(Control.BorderBrushProperty, inv || taken ? "crit" : "line2"); name.IsEnabled = !busy;
            info.Child = err != null ? Ui.Box(Ui.Col(0, Ui.Row(8, Ui.I("TriangleAlert", 16, "crit"), Ui.T("没有保存成功", 13, "crit", 500)), Ui.T(err).M(0, 4)), "crit-soft", null, 10, new(12)) : same ? Ui.Box(Ui.Col(0, Ui.Row(8, Ui.I("TriangleAlert", 16, "crit"), Ui.T("这会覆盖原始文档", 13, "crit", 500)), Ui.T("覆盖后无法通过“撤销”恢复原稿。建议使用其他文件名。").M(0, 4), Check(agree, v => { agree = v; Foot(); }, () => Ui.T("我了解原稿将被覆盖")).M(0, 8)), "crit-soft", null, 10, new(12)) : Ui.Box(Ui.Row(8, Ui.I("ShieldCheck", 16, "ok").M(0, 2), Ui.T("原始文档保持不变，修复只写入副本。").Grow()).Top(), "ok-soft", null, 10, new(12, 8, 12, 8)); Foot();
            void Foot() { foot.Child = Ui.Row(8, new Border().Grow(), Ui.Btn("取消", Close, off: busy), Ui.Btn(same ? "覆盖原稿" : "保存副本", Go, same ? "danger" : "primary", busy: busy, off: n == "" || inv || taken || same && !agree)); }
        }
        name.TextChanged += (_, _) => { agree = false; err = null; Up(); }; name.KeyDown += (_, e) => { if (e.Key == Key.Enter && foot.Child is Flex f && f.Children[^1] is Tap { IsEnabled: true } b && !Same()) { e.Handled = true; b.Go!(); } }; Up(); int open = s.Open; var notes = new List<string>(); if (S.Set.ClearMeta) notes.Add("按设置，副本会同时清除文档属性。"); if (s.Src.WasLocked) notes.Add("原稿有打开密码，副本将不带密码。如需加密，请保存后在 Office 或 WPS 中重新设置。"); if (s.Src.Converted) notes.Add($"原稿是旧版格式，副本会保存为 {ext}。"); if (s.File.Sample) notes.Add("这是内置示例，副本默认保存到“文档”文件夹。");
        Show("另存修复副本", Ui.Col(0, Note("文件名"), Ui.Row(8, name.Grow(), Ui.T(ext, 13, "ink2")).M(0, 4), bad.M(0, 4), Note("保存位置").M(0, 12), Ui.Row(8, Ui.I("Folder", 15, "ink2"), where.Grow(), Ui.Btn("更改…", () => { var d = new OpenFolderDialog { Title = "选择保存位置", InitialDirectory = dir }; if (d.ShowDialog(Application.Current.MainWindow) == true) { dir = d.FolderName; agree = false; err = null; Up(); } }, s: "sm")).M(0, 4), info.M(0, 16), notes.Count > 0 ? Ui.Col(2, [.. notes.Select(Note)]).M(0, 8) : null), 560, [foot.Grow()], Sub(fx > 0 ? $"包含 {fx} 项修复{(open > 0 ? $"，仍有 {open} 项待确认" : "")}" : "还没有应用修复，副本内容与原稿相同")); name.Focus(); name.SelectAll();
    }

    /* ── 检查报告 ── */
    static byte[]? logo; static byte[] Logo() { if (logo != null) return logo; var v = Ui.AppIcon(96); v.Measure(new(96, 96)); v.Arrange(new(0, 0, 96, 96)); var r = new RenderTargetBitmap(96, 96, 96, 96, PixelFormats.Pbgra32); r.Render(v); var e = new PngBitmapEncoder(); e.Frames.Add(BitmapFrame.Create(r)); using var m = new MemoryStream(); e.Save(m); return logo = m.ToArray(); }
    public static void ReportOne()
    {
        var s = S.Doc!; bool q = true, ig = true, sk = true; List<RB> Make() => Report.One(s.File.Name, s.Scheme.Name, s.Score, s.RefName, s.Methods, s.At, [.. s.Issues.Select(i => (i, s.Status[i.Id]))], s.Skipped, q, ig, sk);
        ReportDlg("导出检查报告", Path.GetFileNameWithoutExtension(s.File.Name) + "_检查报告", Make, up => Ui.Col(8, Note("报告内容"), Check(q, v => { q = v; up(); }, () => Ui.T("原文摘录")), Check(ig, v => { ig = v; up(); }, () => Ui.T("已忽略的问题")), Check(sk, v => { sk = v; up(); }, () => Ui.T("未检查项目"))), s.File.Folder);
    }
    public static void ReportBatch()
    {
        var rows = BatchPage.Picked.ToList(); var at = DateTime.Now; var l = rows.Select(r => (r.File.Name, r.State switch { BS.Done => r.Msg != null ? "已完成（" + r.Msg + "）" : "已完成", BS.Failed => "检查失败", BS.Locked => "需要密码", BS.Unsupported => "格式不支持", _ => "未检查" }, r.State == BS.Done ? r.N : null)).ToList(); ReportDlg("导出批量检查报告", $"批量检查报告_{at:yyyyMMdd}", () => Report.Batch(at, S.SchemeName(S.BatchScheme), l), null, rows.Count > 0 ? rows[0].File.Folder : null);
    }
    static void ReportDlg(string title, string file, Func<List<RB>> make, Func<Action, UIElement>? opts, string? dir)
    {
        string fmt = "pdf"; bool busy = false; int rev = 0; DocLayout? lay = null; var logo = Logo(); var paper = new StackPanel { Margin = new(24, 24, 24, 8) }; var sv = Ui.Scroll(paper); var seg = new Border(); var foot = new Border(); double was = 0;
        void Draw() { paper.Children.Clear(); if (lay == null) { paper.Children.Add(Ui.Row(8, Ui.I("LoaderCircle", 16, "ink2").Spin(), Ui.T("正在生成预览", 13, "ink2")).Center().M(0, 200)); return; } double k = Math.Max(.4, (sv.ActualWidth - 58) / lay.Pages[0].W); foreach (var p in lay.Pages) { var g = new Grid { HorizontalAlignment = HorizontalAlignment.Center, Margin = new(0, 0, 0, 16) }; g.Children.Add(new Border().Ref(Border.BackgroundProperty, "paper").Ref(UIElement.EffectProperty, "e2")); g.Children.Add(new PageView(p, null, k)); paper.Children.Add(g); } }
        async void Up() { int n = ++rev; if (lay == null) Draw(); var l = make(); try { var x = await Lay(l, logo); if (n != rev) return; lay = x; Draw(); Foot(); } catch (Exception e) when (e is BadFileException or InvalidOperationException) { S.Say("报告预览没有生成成功，仍可以导出 Word 或网页", "warn"); } }
        async void Go()
        {
            var (ext, nm) = fmt switch { "pdf" => (".pdf", "PDF 文件"), "docx" => (".docx", "Word 文档"), _ => (".html", "网页") }; var d = new SaveFileDialog { Title = title, Filter = $"{nm}|*{ext}", FileName = file + ext, DefaultExt = ext, AddExtension = true, OverwritePrompt = true }; if (dir != null && Directory.Exists(dir)) d.InitialDirectory = dir; if (d.ShowDialog(Application.Current.MainWindow) != true) return; var l = make(); busy = locked = true; Foot(); string? err = null; try
            {
                if (S.Doc is { File.Sample: false } s && string.Equals(d.FileName, s.File.Path, StringComparison.OrdinalIgnoreCase)) throw new InvalidDataException("这是正在检查的原稿，请换一个文件名"); var b = fmt == "docx" ? Report.Docx(l, logo) : fmt == "html" ? System.Text.Encoding.UTF8.GetBytes(Report.Html(l, logo, file)) : null; if (b == null) { var x = await Lay(l, logo); b = await Task.Run(() => PdfOut.Write(x.Pages, file)); } await Task.Run(() => S.WriteSafe(d.FileName, b));
            }
            catch (InvalidDataException e) { err = e.Message; } catch (UnauthorizedAccessException) { err = "没有权限写入这个文件夹"; } catch (IOException e) { err = (e.HResult & 0xFFFF) is 32 or 33 or 5 ? "同名文件正在其他软件中打开，请关闭后重试" : "写入失败，请检查保存位置"; } busy = locked = false; if (err != null) { Foot(); S.Say("报告没有保存：" + err, "warn"); return; } Close(); S.Say("报告已保存：" + Path.GetFileName(d.FileName), "ok", "打开", () => Native.OpenFile(d.FileName));
        }
        void Seg() => seg.Child = Ui.Seg(fmt, v => { fmt = v; Seg(); Foot(); }, "导出格式", ("pdf", "PDF"), ("docx", "Word"), ("html", "网页")); void Foot() => foot.Child = Ui.Row(8, new Border().Grow(), Ui.Btn("复制文字", () => { try { Clipboard.SetText(Report.Text(make())); S.Say("报告文字已复制", "ok"); } catch (System.Runtime.InteropServices.COMException) { S.Say("剪贴板正被其他软件占用，请稍后再试", "warn"); } }, icon: "Copy", off: busy), Ui.Btn("取消", Close, off: busy), Ui.Btn($"导出 {(fmt == "pdf" ? "PDF" : fmt == "docx" ? "Word" : "网页")}", Go, "primary", icon: "FileOutput", busy: busy));
        sv.SizeChanged += (_, _) => { if (Math.Abs(sv.ActualWidth - was) > 1) { was = sv.ActualWidth; Draw(); } }; Seg(); Foot(); var side = new Border { Child = Ui.Col(20, Ui.Col(6, Note("导出格式"), seg), opts?.Invoke(Up)), Padding = new(16), Width = 220 }; var g = new Grid { Height = 600 }; g.ColumnDefinitions.Add(new()); g.ColumnDefinitions.Add(new() { Width = GridLength.Auto }); g.Children.Add(new Border { Child = sv }.Ref(Border.BackgroundProperty, "canvas").At(0, 0)); g.Children.Add(Ui.Under(side, true, "l").At(0, 1)); g.MaxHeight = Math.Max(300, Host!.ActualHeight > 0 ? Host.ActualHeight - 190 : (Application.Current.MainWindow.ActualHeight - 190)); Show(title, Ui.Under(g, true, "t"), 980, [foot.Grow()], null, true); Up();
    }
    /// <summary>报告预览与 PDF 直接使用 Word 版报告的排版结果，三种格式内容一致</summary>
    static async Task<DocLayout> Lay(List<RB> l, byte[] logo) { var d = await Task.Run(() => Loader.Read(Loader.Open("report.docx", Report.Docx(l, logo), null)).Doc); return await Engine.RunAsync(d); }

    /* ── 在线检查 ── */
    public static void OnlineOn()
    {
        var ok = Ui.Btn("开启", () => { S.Set.Online = true; S.Save(); Close(); S.Touch(); S.Say("在线 AI 已开启，每次上传前都会再次询问", "warn"); }, "primary", off: true); static UIElement Li(bool y, string t) => Ui.Row(8, Ui.T(y ? "会发送" : "不发送", 13, y ? "warn" : "ok").W(52), Ui.T(t).Grow()).Top().M(0, 4, 0, 4);
        Show("开启在线 AI 辅助检查", Ui.Col(0, Ui.Box(Ui.Col(0, Li(true, "您在每次检查时选定的段落文字"), Li(false, "文件本身、图片与附件"), Li(false, "作者信息、批注与修订记录"), Li(false, "未选定的正文、表格与金额")), null, "line", 10, new(12, 6, 12, 6)), Ui.Row(8, Ui.I("CloudUpload", 16, "ink2").M(0, 2), Ui.T("每次上传前会显示将要发送的文字。涉密或未公开的材料请勿使用在线检查。", 13, "ink2").Grow()).Top().M(0, 12), Check(false, v => ok.IsEnabled = v, () => Ui.T("我了解传输范围，并确认有权处理这些内容")).M(0, 16)), 560, [Ui.Btn("保持关闭", Close), ok], Sub("开启后，部分文字会离开这台电脑。请先了解传输范围。"));
    }
    public static void OnlinePick()
    {
        var s = S.Doc!; if (!S.OnlineReady) { Show("还没有填写在线服务", Ui.T("请先在设置中填写服务地址与模型名称。交稿不内置任何在线服务，文字只会发送到您填写的地址。", 13, "ink2"), 460, [Ui.Btn("取消", Close), Ui.Btn("前往设置", () => { Close(); S.Nav(Pg.Settings); }, "primary")]); return; }
        var ps = s.Doc.Paras.Where(p => p.Region is "body" or "box" && p.Text.Trim().Length >= 10).Select(p => (P: p, Pg: s.Lay.PageOf(p.Id, 0))).ToList(); if (ps.Count == 0) { S.Say("文档中没有可以送检的段落", "warn"); return; }
        var pages = ps.Select(x => x.Pg).Distinct().Order().ToList(); int at = Math.Max(0, pages.IndexOf(s.Find(S.Active)?.Page ?? -1)); var sel = new HashSet<int>(); var list = new Border(); var head = new Border(); var foot = new Border(); List<Para> Picked() => ps.Where(x => sel.Contains(x.P.Id)).Select(x => x.P).ToList(); void Step(int d) { at = Math.Clamp(at + d, 0, pages.Count - 1); Up(); }
        void Foot() { var l = Picked(); foot.Child = Ui.Row(8, Note(l.Count > 0 ? $"已选 {l.Count} 段，共 {l.Sum(p => p.Text.Length)} 字" : "还没有选择段落").Grow(), Ui.Btn("取消", Close), Ui.Btn("查看将发送的内容", () => Confirm(l), "primary", off: l.Count == 0)); }
        void Up() { var l = ps.Where(x => x.Pg == pages[at]).Select(x => x.P).ToList(); int n = l.Count(p => sel.Contains(p.Id)); head.Child = Ui.Row(4, Ui.Tick(n == l.Count ? true : n > 0 ? null : false, v => { foreach (var p in l) if (v) sel.Add(p.Id); else sel.Remove(p.Id); Up(); }, Ui.T("本页全部段落")).Grow(), Ui.IBtn("ChevronUp", "上一页", () => Step(-1), false, 16, 28, at == 0), Ui.T($"第 {pages[at]} {s.Unit}", 13, "ink2", 400, true), Ui.IBtn("ChevronDown", "下一页", () => Step(1), false, 16, 28, at == pages.Count - 1)).M(0, 0, 0, 8); list.Child = Ui.List(l.Select(p => Check(sel.Contains(p.Id), v => { if (v) sel.Add(p.Id); else sel.Remove(p.Id); Foot(); }, () => Ui.T(p.Text), Cn.Clip(p.Text, 20)).M(12, 8, 12, 8))); Foot(); } Up(); Show("选择要在线检查的段落", Ui.Col(0, head, list), 720, [foot.Grow()], Sub("只有选定的段落会被发送。表格、批注与文档属性不会发送。"));
        void Confirm(List<Para> l)
        {
            string host; try { host = new Uri(Ai.Endpoint(S.Set.OnlineUrl)).Host; } catch (UriFormatException) { S.Say("服务地址格式不正确，请在设置中修改", "warn"); return; } var cts = new CancellationTokenSource(); bool agree = false; var state = new Border(); var f2 = new Border(); bool plain = S.Set.OnlineUrl.Trim().StartsWith("http://", StringComparison.OrdinalIgnoreCase) && host is not ("localhost" or "127.0.0.1");
            async void Send() { f2.Child = Ui.Row(8, new Border().Grow(), Ui.Btn("停止", Close)); state.Child = Ui.Col(6, Ui.T("正在等待服务返回结果", 13, "ink2"), Ui.Bar(0, true)); var e = await S.Online(s, l, (_, _) => { }, cts.Token); if (cts.IsCancellationRequested) return; if (e == null) { Close(); return; } state.Child = e == "" ? null : Ui.Box(Ui.T(e, 13, "crit"), "crit-soft", null, 10, new(12, 8, 12, 8)); F2(); }
            void F2() => f2.Child = Ui.Row(8, Check(agree, v => { agree = v; F2(); }, () => Ui.T("我已查看以上文字，同意发送")).Grow(), Ui.Btn("取消", Close), Ui.Btn("发送并检查", Send, "primary", icon: "CloudUpload", off: !agree)); F2(); var tx = Ui.Box(Ui.Scroll(Ui.Col(8, [.. l.Select(p => Ui.T(p.Text))]).M(12, 8, 12, 8)), "sub", "line", 10); tx.MaxHeight = 320; Show("确认发送以下文字", Ui.Col(12, plain ? Ui.Box(Ui.T("这个地址没有使用加密连接（https），文字在传输途中可能被他人看到。"), "warn-soft", null, 10, new(12, 8, 12, 8)) : null, tx, state), 720, [f2.Grow()], Sub($"将发送到 {host}，共 {l.Count} 段、{l.Sum(p => p.Text.Length)} 字。返回的结果都会附原文，由您确认。")); closing = cts.Cancel;
        }
    }
    public static void Quit(Action go)
    {
        bool dirty = S.Doc?.Dirty == true, run = S.BatchState == "running"; Show(dirty ? "修复尚未保存，仍要关闭吗？" : "批量检查还在进行，要关闭吗？", Ui.T(dirty ? "处理记录会保留在本机，但修复内容还没有写入副本。" + (run ? "批量检查也会停止。" : "") : "关闭后，尚未检查的文件不会继续检查，已完成的结果也不会保留在列表中。", 13, "ink2"), 440, [Ui.Btn("取消", Close), dirty ? Ui.Btn("另存副本", SaveAs) : null, Ui.Btn("关闭", () => { Close(); go(); }, "danger")]);
    }
}

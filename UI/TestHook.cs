#if TESTHOOK
using System.Text;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using Proof.Core;
namespace Proof.UI;

/// <summary>仅用于自动化测试的入口，不编入正式版本。从 C:\t\cmd.txt 逐行读取指令，结果写入 C:\t\out.txt。</summary>
static class TestHook
{
    const string In = @"C:\t\cmd.txt", Out = @"C:\t\out.txt"; static Window w = null!;
    public static void Start(Window win) { w = win; var t = new DispatcherTimer(DispatcherPriority.Background) { Interval = TimeSpan.FromMilliseconds(40) }; bool busy = false; t.Tick += async (_, _) => { if (busy || !File.Exists(In)) return; busy = true; var sb = new StringBuilder(); try { var l = File.ReadAllLines(In); File.Delete(In); foreach (var c in l) if (c.Trim() != "") sb.AppendLine(await Do(c)); } catch (Exception e) { sb.AppendLine("!! " + e); } File.WriteAllText(Out + ".tmp", sb.ToString()); File.Move(Out + ".tmp", Out, true); busy = false; }; t.Start(); }
    static IEnumerable<DependencyObject> Walk(DependencyObject r) { yield return r; for (int i = 0, n = VisualTreeHelper.GetChildrenCount(r); i < n; i++) foreach (var x in Walk(VisualTreeHelper.GetChild(r, i))) yield return x; }
    static IEnumerable<DependencyObject> All() => PresentationSource.CurrentSources.OfType<PresentationSource>().Where(s => s.RootVisual != null).SelectMany(s => Walk(s.RootVisual)).ToList();
    static List<FrameworkElement> Named(string n) => All().OfType<FrameworkElement>().Where(e => e is Control && e.IsVisible && (AutomationProperties.GetName(e) == n || n.EndsWith('*') && AutomationProperties.GetName(e).StartsWith(n[..^1]))).ToList();
    static Task Idle(int ms = 0) => ms > 0 ? Task.Delay(ms) : Dispatcher.CurrentDispatcher.InvokeAsync(() => { }, DispatcherPriority.ContextIdle).Task;
    static async Task<string> Do(string c)
    {
        var a = c.Split('|'); await Idle(); switch (a[0])
        {
            case "click": { var l = Named(a[1]); int k = a.Length > 2 ? int.Parse(a[2]) : 0; if (l.Count <= k) return $"!! 没有找到 {a[1]}（{l.Count}）"; if (!l[k].IsEnabled) return $"!! 不可用 {a[1]}"; l[k].Focus(); if (l[k] is ButtonBase b) typeof(ButtonBase).GetMethod("OnClick", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!.Invoke(b, null); await Idle(); await Idle(); return "ok " + a[1]; }
            case "has": return $"{a[1]} = {Named(a[1]).Count(e => e.IsEnabled)}/{Named(a[1]).Count}";
            case "type": { var l = Named(a[1]); if (l.Count == 0) return "!! 没有找到输入框 " + a[1]; l[0].Focus(); if (l[0] is TextBox t) t.Text = a[2]; else if (l[0] is PasswordBox p) p.Password = a[2]; else if (l[0] is ComboBox q) q.SelectedItem = a[2]; await Idle(); return "ok type"; }
            case "names": return string.Join(" ¦ ", All().OfType<Control>().Where(e => e.IsVisible && AutomationProperties.GetName(e) != "").Select(e => AutomationProperties.GetName(e) + (e.IsEnabled ? "" : "(off)")));
            case "text": return string.Join(" ¦ ", All().OfType<TextBlock>().Where(e => e.IsVisible).Select(e => string.Concat(new System.Windows.Documents.TextRange(e.ContentStart, e.ContentEnd).Text)).Where(x => x.Trim() != ""));
            case "nav": S.Nav(Enum.Parse<Pg>(a[1])); await Idle(); return "ok";
            case "pick": S.PickPaths(a.Skip(1).ToList()); await Idle(); return "ok";
            case "sample": S.Pick(Samples.All()[int.Parse(a[1])]); await Idle(); return "ok";
            case "check": S.Start(a[1].StartsWith('#') ? Samples.All()[int.Parse(a[1][1..])] : FileRef.Of(a[1]), a[2], a.Length > 3 && a[3] != "" ? a[3] : null, null, null, a.Length > 4 ? a[4] : null); return await Wait(60000);
            case "ref": { var r = Samples.Refs[int.Parse(a[1])]; var t = await S.Import(new(r.Name, "sample:" + r.Res, 0, default)); if (t == null) return "!! 导入失败"; if (a.Length > 2) t.Confirmed = [.. t.Rules.Select(x => x.Id)]; S.Ref = t.Id; S.Touch(); await Idle(); return $"{t.Id} {t.Rules.Count}"; }
            case "wait": return await Wait(a.Length > 1 ? int.Parse(a[1]) : 60000);
            case "sleep": await Idle(int.Parse(a[1])); return "ok";
            case "size": w.WindowState = WindowState.Normal; w.Left = w.Top = 0; w.Width = double.Parse(a[1]); w.Height = double.Parse(a[2]); await Idle(120); return $"{w.ActualWidth}x{w.ActualHeight}";
            case "theme": S.Set.Theme = a[1]; Theme.Apply(a[1]); await Idle(); return "ok";
            case "focus": S.Focus(a[1], a.Length > 2 ? int.Parse(a[2]) : 0); await Idle(500); return "ok";
            case "issues": return S.Doc == null ? "无文档" : string.Join("\n", S.Doc.Issues.Select(i => $"{i.Id} | {i.Sev} | {i.Fix} | {S.Doc.Status[i.Id]} | {i.Title} | {i.Where}")) + $"\n评分 {S.Doc.Score} 页数 {S.Doc.Lay.Pages.Count} 未检查 {string.Join("；", S.Doc.Skipped.Select(x => x.Name))}";
            case "state": return $"page={S.Page} file={S.File?.Name} run={S.Run?.Phase} {S.Run?.Pct} doc={S.Doc?.File.Name} saved={S.Doc?.Saved} batch={S.BatchState} toasts={string.Join("/", S.Toasts.Select(t => t.Text))} focus={(Keyboard.FocusedElement is DependencyObject f ? f.GetType().Name + ":" + AutomationProperties.GetName(f) : "")}";
            case "save": { var e = await S.SaveTo(S.Doc!, a[1], a.Length > 2); return e ?? "ok saved"; }
            case "batch": return string.Join("\n", S.Batch.Select(r => $"{r.File.Name} | {r.State} | {string.Join("/", r.N)} | {r.Sec:0.0} | {r.Msg}"));
            case "waitbatch": for (int i = 0; i < 600 && S.BatchState == "running"; i++) await Task.Delay(100); return "ok " + S.BatchState;
            case "key": { var k = Enum.Parse<System.Windows.Input.Key>(a[1]); var src = PresentationSource.FromVisual(w)!; var ev = new KeyEventArgs(Keyboard.PrimaryDevice, src, 0, k) { RoutedEvent = Keyboard.PreviewKeyDownEvent }; w.RaiseEvent(ev); await Idle(400); return "ok key " + ev.Handled; }
            case "scroll": { var l = All().OfType<ScrollViewer>().Where(e => e.IsVisible && e.ScrollableHeight > 0).OrderByDescending(e => e.ActualWidth * e.ActualHeight).ToList(); if (l.Count > 0) l[0].ScrollToVerticalOffset(double.Parse(a[1])); await Idle(200); return $"ok {l.Count}"; }
            case "zoom": S.Zoom = double.Parse(a[1]); S.Touch(); await Idle(200); return "ok";
            case "mem": GC.Collect(); return $"{GC.GetTotalMemory(true) / 1e6:0} MB, ws {Environment.WorkingSet / 1e6:0} MB";
            case "quit": S.Doc?.Undo.Clear(); S.BatchState = "idle"; w.Close(); return "ok";
            default: return "!! 未知指令 " + a[0];
        }
    }
    static async Task<string> Wait(int ms) { var e = DateTime.UtcNow.AddMilliseconds(ms); while (S.Run is { Phase: Phase.Running } || S.Doc?.Busy == true) { if (DateTime.UtcNow > e) return "!! 超时"; await Task.Delay(50); } await Idle(120); return S.Run != null ? $"停在 {S.Run.Phase} {S.Run.Error}" : $"完成 {S.Doc?.Issues.Count} 个问题，用时 {S.Doc?.Sec:0.0}"; }
}
#endif

using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Windows;
using System.Windows.Threading;
using Proof.Core;
using Proof.Layout;
namespace Proof.UI;

/// <summary>待检查的文件。路径以 sample: 开头的是程序内置示例，不对应磁盘上的文件。</summary>
public sealed record FileRef(string Name, string Path, long Size, DateTime Modified)
{
    public bool Sample => Path.StartsWith("sample:"); public string SizeText => Files.Size(Size); public string Folder => Sample ? Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments) : System.IO.Path.GetDirectoryName(Path) ?? "";
    public static FileRef Of(string path) { var f = new FileInfo(path); return new(f.Name, f.FullName, f.Exists ? f.Length : 0, f.Exists ? f.LastWriteTime : default); }
    public byte[] Read()
    {
        if (Sample) return Samples.Bytes(Path[7..]);
        try { using var s = new FileStream(Path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete); if (s.Length > 1L << 30) throw new BadFileException("文件超过 1 GB，无法检查", "请拆分文档或压缩其中的图片后重试。"); var b = new byte[s.Length]; s.ReadExactly(b); return b; }
        catch (Exception e) when (e is FileNotFoundException or DirectoryNotFoundException) { throw new BadFileException("找不到这个文件", "它可能已被移动、改名或删除。请重新选择文件。"); }
        catch (UnauthorizedAccessException) { throw new BadFileException("没有权限读取这个文件", "请确认您可以打开它，或复制到其他文件夹后重试。"); }
        catch (IOException) { throw new BadFileException("文件暂时无法读取", "它可能正被其他软件占用，或所在磁盘已断开。请关闭占用它的软件后重试。"); }
    }
}
public static class Samples
{
    public static readonly (string Res, string Name, DateTime At)[] Docs = [("grant.docx", "2027年度贵州省科技支撑计划项目申报书.docx", new(2026, 12, 23, 17, 42, 0)), ("notice.docx", "关于开展2026年度教职工考核工作的通知.docx", new(2026, 12, 22, 10, 15, 0)), ("expense.xlsx", "差旅费报销明细.xlsx", new(2026, 12, 18, 16, 30, 0)), ("minutes.docx", "教研室会议纪要.docx", new(2026, 12, 16, 9, 2, 0)), ("locked.docx", "教研室会议纪要（加密）.docx", new(2026, 12, 16, 9, 20, 0)), ("broken.pdf", "附件汇总_传输中断.pdf", new(2026, 12, 15, 20, 8, 0)), ("sign.jpg", "签字盖章页.jpg", new(2026, 12, 21, 14, 51, 0)), ("expense.xlsx", "差旅费报销明细_补充.xlsx", new(2026, 12, 19, 11, 6, 0)), ("notice.docx", "关于开展2026年度教职工考核工作的通知（修订稿）.docx", new(2026, 12, 22, 15, 37, 0))];
    public static readonly (string Res, string Name)[] Refs = [("guide.pdf", "2027年度科技支撑计划申报指南.pdf"), ("template.dotx", "项目申报书标准模板.dotx"), ("budget.pdf", "财务处关于规范经费预算编制的通知.pdf")];
    public static byte[] Bytes(string res) { using var s = Assembly.GetExecutingAssembly().GetManifestResourceStream("samples/" + res)!; var b = new byte[s.Length]; s.ReadExactly(b); return b; }
    static long Len(string res) { using var s = Assembly.GetExecutingAssembly().GetManifestResourceStream("samples/" + res)!; return s.Length; }
    public static List<FileRef> All() => [.. Docs.Select(x => new FileRef(x.Name, "sample:" + x.Res, Len(x.Res), x.At))]; public static FileRef Grant => All()[0];
}

public enum Pg { Start, Recent, Batch, Schemes, Templates, History, Settings, Checking, Workbench, Done }
public enum Step { Wait, Run, Done, Part, Fail, Skip }
public enum Phase { Running, Locked, Failed }
public sealed class RunState
{
    public required FileRef File; public required Scheme Scheme; public Template? Ref; public bool Ai; public Phase Phase; public double Pct; public string Error = "", Hint = "", Note = ""; public bool Partial, Wrong; public string? Pw; public Dictionary<string, Status>? Carry; public DateTime? At; public Action? After;
    public Dictionary<StepId, Step> Steps = Enum.GetValues<StepId>().ToDictionary(x => x, _ => Step.Wait); public Dictionary<StepId, int> Found = []; public int Pages; public PageL? Cover; public Pdf.Handle? Pdf; public CancellationTokenSource Cts = new(); public TaskCompletionSource<bool>? Ask; public string PartText = "";
}
/// <summary>检查所得的全部材料。Lay0 对应原稿，Doc 与 Lay 对应应用修复后的内容。</summary>
public sealed class Session
{
    public required FileRef File; public required Source Src; public required Doc Doc; public required DocLayout Lay; public required Scheme Scheme; public Template? Ref; public string? RefName; public List<Issue> Issues = []; public Dictionary<string, Status> Status = []; public List<Skipped> Skipped = []; public DateTime At; public double Sec; public bool Ai; public string? Model; public bool Online;
    public List<(string Label, Dictionary<string, Status> Prev)> Undo = []; public string? Saved; public bool SavedOver; public int Rev; public bool Busy;
    public Issue? Find(string? id) => id == null ? null : Issues.FirstOrDefault(i => i.Id == id); public int Open => Issues.Count(i => Status[i.Id] == Core.Status.Open); public bool Dirty => Undo.Count > 0 && Saved == null && Status.Values.Any(x => x == Core.Status.Fixed);
    public int[] Tally(params Status[] st) { var n = new int[3]; foreach (var i in Issues) if (st.Length == 0 || st.Contains(Status[i.Id])) n[(int)i.Sev]++; return n; } public int Score => Scoring.Score(Issues.Select(i => (i.Sev, Status[i.Id]))); public IEnumerable<Issue> Fixed => Issues.Where(i => Status[i.Id] == Core.Status.Fixed);
    public string Methods => "本地规则" + (Ai ? Model != null ? "、本机模型" : "、本机相似比对" : "") + (Online ? "、在线模型" : ""); public string Unit => Doc.Kind == Kind.Pptx ? "张" : "页";
}
public enum BS { Queued, Running, Done, Failed, Locked, Unsupported, Cancelled }
public sealed class BRow { public int Id; public required FileRef File; public BS State; public double Pct, Sec; public int[] N = [0, 0, 0]; public string? Msg, Pw; }
public sealed class Toast { public required string Text; public string? Tone, Act; public Action? Go; public required DispatcherTimer T; }

/// <summary>应用状态。界面只读取这里的数据，所有改动都经过下面的方法。</summary>
public static class S
{
    public static Store D = new(); public static Settings Set => D.Settings; public static Pg Page = Pg.Start, From = Pg.Start; public static double W = 1440;
    public static FileRef? File; public static string Scheme = "general"; public static bool Auto = true; public static string? Ref; public static RunState? Run; public static Session? Doc; public static string? Active; public static string Filter = "all"; public static double Zoom; public static string SchemeSel = "research", TplSel = "";
    public static List<BRow> Batch = []; public static string BatchState = "idle", BatchScheme = "general"; public static List<Toast> Toasts = []; public static bool Over;
    /// <summary>定位请求：Issue 与第几处引文，或页码</summary>
    public static event Action<string?, int, int>? Goto; public static event Action? Changed, Toasted; static bool queued;
    public static void Touch() { if (queued) return; queued = true; Application.Current?.Dispatcher.BeginInvoke(DispatcherPriority.Normal, () => { queued = false; Changed?.Invoke(); }); }
    static DispatcherTimer? saver; public static void Save() { saver ??= NewSaver(); saver.Stop(); saver.Start(); } static bool warned; public static void Flush() { saver?.Stop(); if (!Storage.Save(D) && !warned) { warned = true; Say("设置与记录暂时无法保存到本机，请检查磁盘空间与权限", "warn"); } }
    static DispatcherTimer NewSaver() { var t = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(400) }; t.Tick += (_, _) => Flush(); return t; }

    /* ── 提示 ── */
    public static void Say(string text, string? tone = null, string? act = null, Action? go = null) { Toasts.RemoveAll(t => { if (t.Act == null) return false; t.T.Stop(); return true; }); while (Toasts.Count > 1) { Toasts[0].T.Stop(); Toasts.RemoveAt(0); } var x = new Toast { Text = text, Tone = tone, Act = act, Go = go, T = new() { Interval = TimeSpan.FromSeconds(act != null ? 6 : 3.8) } }; x.T.Tick += (_, _) => Drop(x); x.T.Start(); Toasts.Add(x); Toasted?.Invoke(); }
    public static void Drop(Toast t) { t.T.Stop(); Toasts.Remove(t); Toasted?.Invoke(); }
    public static void Nav(Pg p) { if (Page != p) From = Page; Page = p; Touch(); }

    /* ── 方案 ── */
    public static Scheme SchemeOf(string id) => D.Schemes.FirstOrDefault(x => x.Id == id) ?? D.Schemes[0]; public static string SchemeName(string id, string? was = null) => D.Schemes.FirstOrDefault(x => x.Id == id)?.Name ?? was ?? "已删除的方案";
    public static string Icon(string id) => id switch { "general" => "Briefcase", "research" => "FlaskConical", "thesis" => "BookOpenText", "school" => "Landmark", "finance" => "Receipt", _ => "SlidersHorizontal" };
    public static Template? Tpl(string? id) => D.Templates.FirstOrDefault(t => t.Id == id);

    /* ── 选择文件 ── */
    public static void Pick(FileRef f) { File = f; if (Auto && Files.Supported(f.Name)) Scheme = Rules.Suggest(f.Name); Dialogs.Close(); Page = Pg.Start; Touch(); }
    public static void PickPaths(IReadOnlyList<string> paths)
    {
        var l = new List<string>(); bool dir = false; foreach (var p in paths) if (Directory.Exists(p)) { dir = true; l.AddRange(Scan(p)); } else l.Add(p); if (l.Count == 0) { Say(dir ? "文件夹里没有可检查的文档" : "没有可添加的文件", "warn"); return; }
        if (l.Count == 1 && !dir && Page != Pg.Batch) Pick(FileRef.Of(l[0])); else AddBatch(l.Select(FileRef.Of));
    }
    /// <summary>列出文件夹中的文档，跳过 Office 临时文件与隐藏文件</summary>
    static IEnumerable<string> Scan(string dir) { try { return Directory.EnumerateFiles(dir, "*", new EnumerationOptions { RecurseSubdirectories = true, MaxRecursionDepth = 4, IgnoreInaccessible = true, AttributesToSkip = FileAttributes.Hidden | FileAttributes.System }).Where(f => !System.IO.Path.GetFileName(f).StartsWith("~$") && Files.KindOf(f) != Kind.Other).Take(500).Order(StringComparer.CurrentCulture).ToList(); } catch (Exception e) when (e is IOException or UnauthorizedAccessException) { return []; } }

    /* ── 检查流程 ── */
    public static readonly (StepId Id, string Name)[] Steps = [(StepId.Structure, "读取文档结构"), (StepId.Format, "检查格式规范"), (StepId.Blank, "检查空白与占位符"), (StepId.Number, "检查日期与数字"), (StepId.Table, "检查表格与金额"), (StepId.Review, "检查批注与修订"), (StepId.Privacy, "检查文档隐私"), (StepId.Attach, "检查附件完整性"), (StepId.Ai, "AI 辅助语义检查")];
    sealed record Found(Source Src, Doc Doc, DocLayout Lay, List<Issue> Issues, string? Model);
    /// <summary>执行一次检查。读取、排版与规则都在后台线程运行。</summary>
    static async Task<Found> Analyze(FileRef f, Scheme sc, Template? t, Func<bool> ai, string? pw, bool model, int pace, Action<StepId, Step, int> step, Action<Doc, DocLayout, Source>? ready, Func<string, Task<bool>>? ask, CancellationToken ct)
    {
        async Task Pace(System.Diagnostics.Stopwatch w) { int ms = pace - (int)w.ElapsedMilliseconds; if (ms > 0) await Task.Delay(ms, ct); }
        var w = System.Diagnostics.Stopwatch.StartNew(); step(StepId.Structure, Step.Run, 0); var (src, doc) = await Task.Run(() => { var raw = f.Read(); var s = Loader.Open(f.Name, raw, pw); return (s, Loader.Read(s).Doc); }, ct); ct.ThrowIfCancellationRequested(); var lay = await Engine.RunAsync(doc, ct); ready?.Invoke(doc, lay, src); await Pace(w); step(StepId.Structure, Step.Done, lay.Pages.Count);
        var chk = new Checker(doc, sc, lay) { Ref = t, Folder = f.Sample ? null : f.Folder }; var all = new List<Issue>(); string? used = null; var broken = doc.Skipped.Where(x => x.Reason.Contains("损坏")).ToList();
        foreach (var (id, _) in Steps.Skip(1))
        {
            ct.ThrowIfCancellationRequested(); if (id == StepId.Attach && (t == null || t.Confirmed.Count == 0) || id == StepId.Ai && !ai()) { step(id, Step.Skip, 0); continue; }
            step(id, Step.Run, 0); w.Restart(); if (id == StepId.Table && broken.Count > 0 && ask != null) { step(id, Step.Fail, 0); if (!await ask($"{string.Join("、", broken.Select(x => x.Name))}{broken[0].Reason.Replace("文件结构损坏", "结构损坏")}")) throw new OperationCanceledException(); step(id, Step.Run, 0); w.Restart(); }
            chk.Known = all.ToList(); var l = await Task.Run(() => chk.Run(id), ct);
            if (id == StepId.Ai && model && await Ai.Detect(ct) is { } m) { var ps = doc.Paras.Where(p => p.Region is "body" or "box" && p.Text.Trim().Length >= 20).ToList(); if (ps.Count > 0) try { var r = m.Check(doc, lay, ps, TimeSpan.FromSeconds(90), null, n => doc.Skipped.Add(new("本机模型检查", $"时间较长，剩余 {n} 段未送检")), ct); while (await Task.WhenAny(r, Task.Delay(200, ct)) != r) if (!ai()) break; if (r.IsCompleted) { l.AddRange(await r); used = m.Model; } } catch (HttpRequestException e) { doc.Skipped.Add(new("本机模型检查", "本机模型没有正常响应：" + e.Message)); } catch (Exception e) when (e is System.Text.Json.JsonException or KeyNotFoundException or InvalidOperationException) { doc.Skipped.Add(new("本机模型检查", "本机模型返回的内容无法识别")); } }
            await Pace(w); if (id == StepId.Ai && !ai()) { step(id, Step.Skip, 0); continue; } all.AddRange(l); step(id, id == StepId.Table && broken.Count > 0 ? Step.Part : Step.Done, l.Count);
        }
        return new(src, doc, lay, Scoring.Sort(all), used);
    }
    public static void Start(FileRef f, string scheme, string? rf, Dictionary<string, Status>? carry = null, DateTime? at = null, string? pw = null, Action? after = null)
    {
        Run?.Cts.Cancel(); Dialogs.Close(); Run = new() { File = f, Scheme = SchemeOf(scheme).Clone(), Ref = Tpl(rf), Ai = Set.LocalAi, Carry = carry, At = at, Pw = pw, After = after }; Page = Pg.Checking; Touch(); _ = Go(Run);
    }
    static async Task Go(RunState r)
    {
        var w = System.Diagnostics.Stopwatch.StartNew(); int n = Steps.Length;
        try
        {
            r.Phase = Phase.Running; var a = await Analyze(r.File, r.Scheme, r.Ref, () => r.Ai, r.Pw, true, 130, (id, st, c) => { r.Steps[id] = st; if (st is Step.Done or Step.Part) r.Found[id] = c; r.Pct = 100.0 * r.Steps.Count(x => x.Value is Step.Done or Step.Part or Step.Skip) / n; Touch(); }, (d, l, s) => { r.Pages = l.Pages.Count; r.Cover = l.Pages.FirstOrDefault(); r.Pdf = s.Pdf; Touch(); }, async why => { r.Partial = true; r.Error = why; r.PartText = $"{a0(why)} 未读取"; r.Phase = Phase.Failed; r.Ask = new(); Touch(); var ok = await r.Ask.Task; r.Phase = Phase.Running; Touch(); return ok; }, r.Cts.Token);
            if (Run != r) return; r.Pct = 100; Touch(); await Task.Delay(220, r.Cts.Token); Finish(r, a, w.Elapsed.TotalSeconds);
        }
        catch (OperationCanceledException) { }
        catch (LockedException e) { if (Run != r) return; r.Phase = Phase.Locked; r.Wrong = e.Wrong; r.Steps = r.Steps.ToDictionary(x => x.Key, _ => Step.Wait); r.Pct = 0; Touch(); }
        catch (BadFileException e) { Fail(r, e.Message, e.Hint); }
        catch (Exception e) when (e is not OutOfMemoryException) { Fail(r, "检查过程中发生了意外错误", $"原文件没有变化。可以重试；如果反复出现，请记下这行信息：{e.GetType().Name}"); }
        static string a0(string s) => s.Split('、').Length is var k && k > 1 ? $"{k} 处内容" : s.StartsWith("工作表") ? "1 张工作表" : s.StartsWith("第") ? s[..Math.Min(s.Length, s.IndexOf('页') is var i && i > 0 ? i + 1 : 6)].Trim() : "1 处内容";
    }
    static void Fail(RunState r, string msg, string hint) { if (Run != r) return; r.Partial = false; r.Error = msg; r.Hint = hint; r.Phase = Phase.Failed; foreach (var k in r.Steps.Where(x => x.Value == Step.Run).Select(x => x.Key).ToList()) r.Steps[k] = Step.Fail; Touch(); }
    public static void Unlock(string pw) { var r = Run; if (r == null) return; r.Pw = pw; r.Wrong = false; _ = Go(r); Touch(); }
    public static void Cancel(bool say = true) { Run?.Cts.Cancel(); Run?.Ask?.TrySetResult(false); Run = null; Page = Pg.Start; Touch(); if (say) Say("已取消检查，原文件没有变化"); }
    public static void Toggle(RunState r, bool on) { r.Ai = on; Touch(); }
    static void Finish(RunState r, Found a, double sec)
    {
        var s = new Session { File = r.File, Src = a.Src, Doc = a.Doc, Lay = a.Lay, Scheme = r.Scheme, Ref = r.Ref, RefName = r.Ref?.Name, Issues = a.Issues, At = r.At ?? DateTime.Now, Sec = sec, Ai = r.Ai, Model = a.Model, Skipped = Scoring.Unchecked(a.Doc, r.Scheme, r.Ref?.Confirmed.Count > 0, r.Ai, a.Model, a.Src.Converted) };
        if (r.Ref != null && r.Ref.Confirmed.Count == 0) { s.Skipped.RemoveAll(x => x.Name == "附件完整性"); s.Skipped.Insert(0, new("依据文件中的要求", "尚未确认任何规则，没有参与检查")); }
        foreach (var i in s.Issues) { var p = r.Carry?.GetValueOrDefault(i.Id, Status.Open) ?? Status.Open; s.Status[i.Id] = D.Always.Any(x => x.Name == s.File.Name && x.Issue == i.Id) ? Status.Always : p == Status.Fixed && i.Apply == null || p == Status.Always ? Status.Open : r.At == null && p == Status.Ignored ? Status.Open : p; }
        if (r.Pw != null) pws[r.File.Path] = r.Pw; Doc?.Src.Pdf?.Dispose(); Doc = s; Run = null; Page = Pg.Workbench; Filter = "all"; Active = s.Issues.FirstOrDefault(i => s.Status[i.Id] == Status.Open)?.Id; Record(); Touch(); if (s.Fixed.Any()) _ = Rebuild(s); var af = r.After; Application.Current.Dispatcher.BeginInvoke(DispatcherPriority.Background, () => { Goto?.Invoke(null, 0, 1); af?.Invoke(); });
    }
    /// <summary>密码只留在内存中，供同一份文档重新检查时使用</summary>
    public static string? LastPw(Session s) => pws.GetValueOrDefault(s.File.Path); static readonly Dictionary<string, string> pws = [];
    static void Record()
    {
        var s = Doc; if (s == null) return; var h = D.History.FirstOrDefault(x => x.At == s.At && x.Name == s.File.Name); if (h == null) { h = new() { Id = s.At.Ticks, At = s.At }; if (Set.HistoryDays != "不保留") D.History.Insert(0, h); }
        h.Name = s.File.Name; h.Path = s.File.Path; h.Size = s.File.Size; h.Modified = s.File.Modified; h.Scheme = D.Schemes.Any(x => x.Id == s.Scheme.Id) ? s.Scheme.Id : ""; h.SchemeName = s.Scheme.Name; h.Ref = s.Ref?.Id; h.N = s.Tally(); h.Handled = s.Status.Values.Count(x => x != Status.Open); h.Status = new(s.Status); h.Saved = s.Saved; h.Locked = s.Src.WasLocked; Save();
    }
    /// <summary>记录里没有文档正文，因此打开记录时重新读取原文件，再还原当时的处理状态</summary>
    public static void OpenHist(HistRow h, Action? after = null)
    {
        if (Doc is { } s && s.At == h.At && s.File.Name == h.Name) { Page = Pg.Workbench; Touch(); after?.Invoke(); return; }
        var f = h.Path.StartsWith("sample:") ? new FileRef(h.Name, h.Path, h.Size, h.Modified) : FileRef.Of(h.Path); if (!f.Sample && !System.IO.File.Exists(h.Path)) { Dialogs.Missing(h, after); return; }
        bool changed = !f.Sample && (f.Size != h.Size || Math.Abs((f.Modified - h.Modified).TotalSeconds) > 2); Start(f with { Name = h.Name }, h.Scheme, h.Ref, h.Status, h.At, null, () => { if (changed) Say("文件在上次检查后有改动，已按当前内容重新检查", "warn"); after?.Invoke(); });
    }
    public static void Relocate(HistRow h, string path, Action? after) { var f = FileRef.Of(path); h.Path = f.Path; h.Size = f.Size; h.Modified = f.Modified; Save(); OpenHist(h, after); }

    /* ── 问题处理 ── */
    public static void Mark(IEnumerable<string> ids, Status st, string label)
    {
        var s = Doc; var l = ids.ToList(); if (s == null || l.Count == 0) return; var prev = new Dictionary<string, Status>(s.Status); foreach (var i in l) s.Status[i] = st; s.Undo.Add((label, prev)); Applied(s, prev, l); Say(label, "ok", "撤销", Undo);
    }
    public static void Undo() { var s = Doc; if (s == null || s.Undo.Count == 0) return; var (label, prev) = s.Undo[^1]; s.Undo.RemoveAt(s.Undo.Count - 1); var was = s.Status; s.Status = prev; Applied(s, was, [.. prev.Keys]); foreach (var t in Toasts) t.T.Stop(); Toasts.Clear(); Say("已撤销：" + label); }
    static void Applied(Session s, Dictionary<string, Status> prev, List<string> ids)
    {
        D.Always.RemoveAll(a => a.Name == s.File.Name && ids.Contains(a.Issue)); foreach (var i in ids.Select(s.Find).OfType<Issue>().Where(i => s.Status[i.Id] == Status.Always)) D.Always.Add(new() { Name = s.File.Name, Issue = i.Id, Title = i.Title, Where = i.Where });
        if (ids.Any(i => prev[i] == Status.Fixed != (s.Status[i] == Status.Fixed))) { s.Saved = null; s.SavedOver = false; _ = Rebuild(s); } Record(); Touch();
    }
    /// <summary>按当前选中的修复重新生成内容并排版，使预览与将要保存的副本一致</summary>
    static async Task Rebuild(Session s)
    {
        int rev = ++s.Rev; s.Busy = true; var fx = s.Fixed.ToList(); try { var d = await Task.Run(() => Fixer.Build(s.Src, fx).Doc); d.Name = s.File.Name; var l = await Engine.RunAsync(d); if (s.Rev != rev) return; s.Doc = d; s.Lay = l; foreach (var i in s.Issues) { var was = i.Quotes.Select(q => q.Loc).ToList(); foreach (var q in i.Quotes) q.Loc = Fixer.Map(q.Loc, d); try { Checker.Place(i, d, l); } finally { for (int k = 0; k < was.Count; k++) i.Quotes[k].Loc = was[k]; } } s.Busy = false; Touch(); }
        catch (Exception e) when (e is not OutOfMemoryException) { if (s.Rev != rev) return; s.Busy = false; if (s.Undo.Count > 0) { s.Status = s.Undo[^1].Prev; s.Undo.RemoveAt(s.Undo.Count - 1); } Record(); Say("这项修复没有成功，已恢复到修复前的状态", "warn"); }
    }
    public static void Focus(string id, int quote = 0) { Active = id; Touch(); Application.Current.Dispatcher.BeginInvoke(DispatcherPriority.Background, () => Goto?.Invoke(id, quote, 0)); }
    public static void GotoPage(int p) => Goto?.Invoke(null, 0, p);
    public static void Next(int dir) { var s = Doc; if (s == null) return; var l = s.Issues.Where(i => s.Status[i.Id] == Status.Open).OrderBy(i => i.Page).ToList(); if (l.Count == 0) return; int at = l.FindIndex(i => i.Id == Active); Filter = "all"; Focus(l[at < 0 ? 0 : (at + dir + l.Count) % l.Count].Id); }
    public static readonly (string Id, string Name)[] Filters = [("all", "全部问题"), ("critical", "严重问题"), ("normal", "一般问题"), ("advice", "优化建议"), ("manual", "待人工确认"), ("fixed", "已修复"), ("confirmed", "已确认"), ("ignored", "已忽略")];
    public static List<Issue> By(Session s, string f) => s.Issues.Where(i => { var st = s.Status[i.Id]; return f switch { "fixed" => st == Status.Fixed, "confirmed" => st == Status.Confirmed, "ignored" => st is Status.Ignored or Status.Always, _ => st == Status.Open && (f == "all" || f == "manual" ? f == "all" || i.Fix == FixMode.Manual : i.Sev.ToString().Equals(f, StringComparison.OrdinalIgnoreCase)) }; }).ToList();

    /* ── 保存副本 ── */
    public static string Ext(Session s) { var e = System.IO.Path.GetExtension(s.File.Name); return s.Src.Converted || Files.Legacy(s.File.Name) ? s.Src.Kind switch { Kind.Docx => ".docx", Kind.Xlsx => ".xlsx", _ => ".pptx" } : e; }
    /// <summary>先写入临时文件并校验，成功后才替换目标，避免中途失败留下残缺文件</summary>
    public static async Task<string?> SaveTo(Session s, string path, bool over)
    {
        var fx = s.Fixed.ToList(); bool clear = Set.ClearMeta; int rev = s.Rev; try
        {
            await Task.Run(() => { var b = Fixer.Export(s.Src, fx, clear); if (over && !s.File.Read().AsSpan().SequenceEqual(s.Src.Raw)) throw new InvalidDataException("原稿在检查后被其他程序修改过，为避免丢失内容，没有覆盖。请重新检查后再保存。"); WriteSafe(path, b); });
            if (s.Rev == rev) { s.Saved = path; s.SavedOver = over; } Record(); if (over) { s.File = FileRef.Of(path) with { Name = s.File.Name }; Record(); } Page = Pg.Done; Touch(); return null;
        }
        catch (InvalidDataException e) { return e.Message; } catch (UnauthorizedAccessException) { return "没有权限写入这个文件夹，请换一个保存位置。"; } catch (IOException e) { return (e.HResult & 0xFFFF) switch { 32 or 33 => "目标文件正在其他软件中打开，请关闭后重试。", 112 or 39 => "磁盘空间不足。", _ => "写入失败，请检查保存位置是否可用。" }; }
    }
    public static void WriteSafe(string path, byte[] b)
    {
        var t = System.IO.Path.Combine(System.IO.Path.GetDirectoryName(path)!, $"~proof{Guid.NewGuid():n}.tmp"); try { using (var f = new FileStream(t, FileMode.CreateNew, FileAccess.Write)) { f.Write(b); f.Flush(true); } if (new FileInfo(t).Length != b.Length) throw new IOException("写入不完整"); System.IO.File.Move(t, path, true); } finally { try { if (System.IO.File.Exists(t)) System.IO.File.Delete(t); } catch (Exception e) when (e is IOException or UnauthorizedAccessException) { } }
    }

    /* ── 依据与模板 ── */
    public static async Task<Template?> Import(FileRef f, string? pw = null)
    {
        try
        {
            var t = await Task.Run(() => { var raw = f.Read(); var id = "t" + Convert.ToHexString(SHA256.HashData(raw))[..12].ToLowerInvariant(); if (Tpl(id) is { } old) return old; var s = Loader.Open(f.Name, raw, pw); if (s.Kind is not (Kind.Docx or Kind.Pdf)) throw new BadFileException("只能从 Word、PDF 与 Word 模板中提取要求", ""); var (d, k) = Loader.Read(s); var n = Extractor.Run(s, d, k); n.Id = id; s.Pdf?.Dispose(); return n; });
            if (Tpl(t.Id) == null) D.Templates.Add(t); Save(); Touch(); return t;
        }
        catch (LockedException) { Say("这份文件受密码保护，请先去除密码再作为依据", "warn"); } catch (BadFileException e) { Say(e.Message + (e.Hint == "" ? "" : "。" + e.Hint), "warn"); } return null;
    }

    /* ── 批量检查 ── */
    static int bid; static CancellationTokenSource? bcts;
    public static void AddBatch(IEnumerable<FileRef> l) { int was = Batch.Count; foreach (var f in l) if (!Batch.Any(r => r.File.Path == f.Path && r.File.Name == f.Name)) Batch.Add(new() { Id = ++bid, File = f }); if (BatchState == "done") BatchState = "idle"; Dialogs.Close(); Page = Pg.Batch; Touch(); if (Batch.Count == was) Say("这些文件已经在列表中"); }
    public static void BatchRun() { if (BatchState == "running") return; bool live = BatchState == "paused" && bcts != null; BatchState = "running"; Touch(); if (!live) { bcts = new(); _ = BatchLoop(bcts); } }
    public static void BatchPause() { BatchState = "paused"; Touch(); }
    public static void BatchCancel() { bcts?.Cancel(); bcts = null; BatchState = "idle"; foreach (var r in Batch.Where(r => r.State is BS.Queued or BS.Running)) { r.State = BS.Cancelled; r.Pct = 0; } Touch(); Say("已取消剩余文件的检查，已完成的结果保留"); }
    static async Task BatchLoop(CancellationTokenSource cts)
    {
        var ct = cts.Token; try
        {
            while (Batch.FirstOrDefault(r => r.State == BS.Queued) is { } r)
            {
                while (BatchState == "paused") await Task.Delay(120, ct); ct.ThrowIfCancellationRequested(); if (r.State != BS.Queued || !Batch.Contains(r)) continue; if (!Files.Supported(r.File.Name)) { r.State = BS.Unsupported; r.Msg = "请先转为 PDF 或 Word"; Touch(); continue; }
                r.State = BS.Running; r.Pct = 2; r.Msg = null; Touch(); var w = System.Diagnostics.Stopwatch.StartNew(); try
                {
                    int done = 0; var a = await Analyze(r.File, SchemeOf(BatchScheme).Clone(), null, () => Set.LocalAi, r.Pw, false, 0, (_, st, _) => { if (st is Step.Done or Step.Part or Step.Skip) r.Pct = 100.0 * ++done / Steps.Length; Touch(); }, null, null, ct); r.State = BS.Done; r.N = [a.Issues.Count(i => i.Sev == Sev.Critical), a.Issues.Count(i => i.Sev == Sev.Normal), a.Issues.Count(i => i.Sev == Sev.Advice)]; var bk = a.Doc.Skipped.Where(x => x.Reason.Contains("损坏")).ToList(); if (bk.Count > 0) r.Msg = bk[0].Name.StartsWith("工作表") ? $"{bk.Count} 张工作表未能读取" : $"{bk.Count} 处内容未能读取"; a.Src.Pdf?.Dispose();
                }
                catch (LockedException e) { r.State = BS.Locked; r.Msg = e.Wrong ? "密码不正确" : "解锁后可继续检查"; r.Pw = null; }
                catch (BadFileException e) { r.State = BS.Failed; r.Msg = e.Message; } catch (Exception e) when (e is not (OperationCanceledException or OutOfMemoryException)) { r.State = BS.Failed; r.Msg = "发生意外错误：" + e.GetType().Name; }
                r.Sec = w.Elapsed.TotalSeconds; Touch();
            }
            if (bcts != cts) return; bcts = null; BatchState = "done"; int ok = Batch.Count(r => r.State == BS.Done), rest = Batch.Count - ok; var t = $"批量检查结束：{ok} 份完成" + (rest > 0 ? $"，{rest} 份需要处理" : ""); Say(t, "ok"); if (Set.Notify) Native.Notify("批量检查结束", $"{ok} 份完成" + (rest > 0 ? $"，{rest} 份需要处理" : "")); Touch();
        }
        catch (OperationCanceledException) { }
    }
    public static void Retry(BRow r, string? pw = null) { r.State = BS.Queued; r.Pct = r.Sec = 0; r.Msg = null; r.Pw = pw ?? r.Pw; Touch(); BatchRun(); }
    public static void OpenBatch(BRow r) => Start(r.File, BatchScheme, null, null, null, r.Pw);

    /* ── 在线检查 ── */
    public static string Seal(string v) => v == "" ? "" : Convert.ToBase64String(ProtectedData.Protect(Encoding.UTF8.GetBytes(v), null, DataProtectionScope.CurrentUser)); public static string Unseal(string v) { try { return v == "" ? "" : Encoding.UTF8.GetString(ProtectedData.Unprotect(Convert.FromBase64String(v), null, DataProtectionScope.CurrentUser)); } catch (Exception e) when (e is CryptographicException or FormatException) { return ""; } }
    public static bool OnlineReady => Set.Online && Set.OnlineUrl.Trim() != "" && Set.OnlineModel.Trim() != "";
    public static async Task<string?> Online(Session s, List<Para> ps, Action<int, int> tick, CancellationToken ct)
    {
        try { var l = await new Ai(Set.OnlineUrl.Trim(), Set.OnlineModel.Trim(), Unseal(Set.OnlineKey), false).Check(s.Doc, s.Lay, ps, TimeSpan.FromMinutes(5), tick, null, ct); s.Online = true; int add = 0; foreach (var i in l) if (s.Find(i.Id) == null) { s.Issues.Add(i); s.Status[i.Id] = Status.Open; add++; } s.Issues = Scoring.Sort(s.Issues); foreach (var u in s.Undo) foreach (var i in s.Issues) u.Prev.TryAdd(i.Id, Status.Open); Record(); Touch(); Say(add > 0 ? $"在线检查完成，新增 {add} 项待人工确认" : "在线检查完成，没有新的发现", "ok"); return null; }
        catch (OperationCanceledException) when (ct.IsCancellationRequested) { return ""; } catch (HttpRequestException e) { return e.StatusCode == null && !e.Message.Any(Cn.IsCjk) ? "无法连接到服务，请检查网络与服务地址。" : e.Message + "。"; } catch (Exception e) when (e is UriFormatException or InvalidOperationException or System.Text.Json.JsonException or KeyNotFoundException or OperationCanceledException or NotSupportedException) { return "服务没有返回可识别的结果，请检查地址与模型名称。"; }
    }
}

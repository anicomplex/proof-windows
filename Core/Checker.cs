using System.Text.RegularExpressions;
namespace Proof.Core;

/// <summary>检查引擎。每条规则只依据文档内容得出结论，并附上可定位的原文。</summary>
public sealed partial class Checker
{
    readonly Doc d; readonly Scheme s; readonly ILayoutInfo lay; readonly List<Para> body, text, live; readonly Dictionary<string, int> ids = [];
    /// <summary>参考文献标题之后的段落</summary>
    readonly HashSet<int> refs = [];
    public Template? Ref; public string? Folder;
    /// <summary>前面步骤已经报告的问题，避免依据核对时重复列出</summary>
    public IReadOnlyList<Issue> Known = [];
    static readonly TimeSpan T2 = TimeSpan.FromSeconds(2);

    public Checker(Doc doc, Scheme scheme, ILayoutInfo l)
    {
        d = doc; s = scheme; lay = l; Outline(d); live = d.Paras.Where(p => p.Text.Trim().Length > 0 && p.Region != "head").ToList(); bool on = false;
        foreach (var p in live) { if (Compact(p.Text) is var t && (t == "参考文献" || p.Outline > 0 && t.EndsWith("参考文献"))) { on = true; continue; } if (on && p.Outline > 0) on = false; if (on) refs.Add(p.Id); }
        text = live.Where(p => !refs.Contains(p.Id)).ToList();
        body = text.Where(p => p.Region == "body" && p.Cell == null && p.Outline == 0 && p.Text.Length >= 18 && !p.Text.Contains('\t') && p.Text.IndexOfAny(['。', '；', '，']) >= 0 && p.P.Jc is not ("center" or "right") && !Caption.IsMatch(p.Text) && !p.Style.StartsWith("toc", StringComparison.OrdinalIgnoreCase) && p.Text.Count(Cn.IsCjk) > p.Text.Length / 3).ToList();
    }
    static readonly Regex Caption = new(@"^\s*(图|表)\s*(\d+(?:[-–.]\d+)?)[\s　:：、.]"), H1 = new(@"^([一二三四五六七八九十]+)、"), H2 = new(@"^[（(]([一二三四五六七八九十]+)[）)]"), Hn = new(@"^(\d+(?:\.\d+)+)[\s　.、]*\S"), Hc = new(@"^第([一二三四五六七八九十\d]+)章");
    static string Compact(string t) => Regex.Replace(t, @"[\s　]+", "");

    /// <summary>识别标题级别，并给每段记上所在小节，供定位标签使用</summary>
    public static void Outline(Doc d)
    {
        string sec = "", cap = ""; if (d.Kind is Kind.Xlsx or Kind.Pptx) return; var tables = d.Tables.ToDictionary(t => t, t => (string?)null);
        foreach (var p in d.Paras)
        {
            var t = p.Full.Trim(); if (p.Region == "head") continue;
            if (p.Outline == 0 && p.Cell == null && p.Region == "body" && t.Length is > 1 and <= 40 && !"。；，;,：".Contains(t[^1]) && d.Kind != Kind.Xlsx)
                p.Outline = H1.IsMatch(t) || Hc.IsMatch(t) ? 1 : H2.IsMatch(t) && t.Length <= 26 && !t.Contains('，') ? 2 : Hn.Match(t) is { Success: true } m && t.Length <= 30 && t.Any(c => c is >= '\u4e00' and <= '\u9fa5' || c == ' ') && !Regex.IsMatch(t, @"^10\.\d{4}|doi", RegexOptions.IgnoreCase) && (p.Runs.Any(r => r.F.B) || d.Kind == Kind.Pdf && !t.Contains('，')) ? Math.Min(4, m.Groups[1].Value.Count(c => c == '.') + 1) : 0;
            if (p.Outline > 0 && p.Cell == null) { sec = Cn.Clip(Regex.Replace(t, @"^([一二三四五六七八九十]+、|[（(][一二三四五六七八九十\d]+[）)]|\d+(\.\d+)*[\s　.、]*|第.{1,3}章\s*)", ""), 14); cap = ""; }
            else if (p.Cell == null) cap = Caption.Match(t) is { Success: true } c && c.Groups[1].Value == "表" ? $"表 {c.Groups[2].Value}" : p.Text.Trim() == "" || Regex.IsMatch(t, "^单位[：:]") ? cap : "";
            if (p.Cell is { } ce) { var tb = ce.Row.Table; if (!tables.TryGetValue(tb, out var known)) continue; if (known == null) { tables[tb] = known = cap != "" ? cap : sec; tb.Caption = cap == "" ? null : cap; tb.Section = known; cap = ""; } p.Section = known; } else p.Section = sec;
        }
    }

    /* ── 组装问题 ── */
    Issue New(string rule, StepId step, Sev sev, string title, string why, string advice, string basis, FixMode fix = FixMode.Manual, params Quote[] q)
    {
        var key = rule + "|" + title + "|" + (q.FirstOrDefault()?.Hit ?? q.FirstOrDefault()?.Text ?? ""); int n = ids[key] = ids.GetValueOrDefault(key) + 1; uint h = 2166136261; foreach (var c in key + n) h = (h ^ c) * 16777619;
        return new() { Id = $"{rule}-{h:x8}", Rule = rule, Step = step, Sev = sev, Title = title, Why = why, Advice = advice, Basis = basis, Fix = d.Kind is Kind.Pdf ? FixMode.Manual : fix, Quotes = [.. q], Compare = q.Length == 2 };
    }
    /// <summary>取命中处所在的句子作为原文依据</summary>
    public static Quote Q(Para p, int a, int b, string? tail = null)
    {
        var t = p.Text; a = Math.Clamp(a, 0, t.Length); b = Math.Clamp(b, a, t.Length); int x = a, y = b; const string stop = "。；！？\n"; while (x > 0 && !stop.Contains(t[x - 1]) && a - x < 40) x--; while (y < t.Length && y - b < 40) { y++; if (stop.Contains(t[y - 1])) break; }
        var full = (x > 0 && !stop.Contains(t[x - 1]) ? "……" : "") + t[x..y].Trim() + (y < t.Length && !stop.Contains(t[y - 1]) ? "……" : ""); if (p.Cell is { } ce && t.Length <= 14 && ce.Row.Cells.FirstOrDefault(c => c.Text != "") is { } lab && lab != ce && lab.Text.Length <= 14 && lab.Text.Any(Cn.IsCjk)) full = $"{lab.Text.Trim()}：{t.Trim()}";
        return new() { Loc = new(p.Id, a, b), Text = full == "" ? "（空白）" : full, Hit = b > a && b - a < full.Length ? t[a..b] : null, Tail = tail ?? "" };
    }
    static Quote Whole(Para p, int clip = 44) => new() { Loc = new(p.Id, 0, p.Text.Length), Text = Cn.Clip(p.Full, clip) };
    static Quote At(string special, string t, string? hit = null) => new() { Loc = new(Special: special), Text = t, Hit = hit };
    static string Txt(Match m) => m.Value;

    public List<Issue> Run(StepId st)
    {
        var l = new List<Issue>(); void On(string r, Func<IEnumerable<Issue>> f) { if (s.Is(r)) l.AddRange(f()); }
        switch (st)
        {
            case StepId.Format:
                if (d.Kind == Kind.Docx) { On("font", Font); On("size", Size); On("line", Line); On("margin", Margin); On("spacing", Spacing); On("heading", Heading); On("pageno", PageNo); On("blankpage", BlankPage); }
                On("latin", Latin); On("unit", Unit); foreach (var c in s.Custom.Where(c => c.On && c.Value.Trim() != "")) l.AddRange(Custom(c)); break;
            case StepId.Blank: On("blank", Blank); On("placeholder", Placeholder); On("signdate", SignDate); break;
            case StepId.Number: l.AddRange(Year()); On("dateorder", DateOrder); On("refno", RefNo); On("figref", FigRef); break;
            case StepId.Table: On("sum", Sum); On("percent", Percent); On("capital", Capital); if (d.Kind == Kind.Docx) On("tablehead", TableHead); break;
            case StepId.Review: l.AddRange(Review()); break;
            case StepId.Privacy: On("author", Author); On("hiddentext", HiddenText); On("hiddensheet", HiddenSheet); On("extlink", ExtLink); break;
            case StepId.Attach: if (Ref != null) { On("attach", Attach); l.AddRange(ByRef(Known)); } break;
            case StepId.Ai: On("dup", Dup); break;
        }
        foreach (var i in l) Place(i, d, lay); return l;
    }
    /// <summary>根据当前排版计算页码与位置说明。修复后重新排版时再次调用。</summary>
    public static void Place(Issue i, Doc d, ILayoutInfo lay)
    {
        var secs = new List<string>(); bool cell = false;
        foreach (var q in i.Quotes)
        {
            var c = q.Loc; var tail = q.Tail; if (c.Special is { } sp) { if (sp == "ref") { q.Page = 0; q.Label = tail; } else if (sp == "props") { q.Page = 0; q.Label = "文件 › 信息 › 属性"; } else if (sp.StartsWith("page:")) { q.Page = int.Parse(sp[5..]); q.Label = $"第 {q.Page} 页" + (tail != "" ? " · " + tail : ""); } else { q.Page = d.Kind == Kind.Xlsx ? 1 : 0; q.Label = tail != "" ? tail : "工作表标签"; } continue; }
            if (c.Table >= 0) { q.Page = lay.TablePage(c.Table, c.Row); q.Label = $"第 {q.Page} 页 · {(tail != "" ? tail : d.T(c.Table)?.Section)}"; continue; }
            var p = d.P(c.Para); if (p == null) continue; q.Page = lay.PageOf(c.Para, c.Start);
            if (d.Kind == Kind.Xlsx) { cell = true; var lab = tail != "" ? tail : ""; q.Label = $"单元格 {p.Ref}" + (lab != "" ? " · " + lab : ""); if (d.Sheets.Count(x => !x.Hidden) > 1) q.Label = p.Section + "!" + q.Label[4..]; secs.Add(p.Ref!); }
            else q.Label = (d.Kind == Kind.Pptx ? $"第 {q.Page} 张" : $"第 {q.Page} 页") + (tail != "" ? " · " + tail : p.Region == "note" ? " · 脚注" : p.Section != "" && !p.Section.StartsWith("第 ") ? " · " + p.Section : "");
        }
        if (i.Quotes.Count == 0) { i.Page = 0; i.Where = "全文"; return; }
        var own = i.Quotes.Where(q => q.Loc.Special != "ref").ToList(); if (own.Count == 0) { i.Page = 0; i.Where = "依据文件要求"; return; } i.Page = own[0].Page; var pg = own.Select(q => q.Page).Distinct().Order().ToList(); var u = d.Kind == Kind.Pptx ? "张" : "页";
        i.Where = own[0].Loc.Special is { } z && !z.StartsWith("page:") ? z == "props" ? "文件属性" : d.Kind == Kind.Xlsx ? "工作簿结构" : "文件结构" : cell ? $"{d.P(own[0].Loc.Para)?.Section} · {string.Join("、", secs.Distinct().Take(3))}{(secs.Distinct().Count() > 3 ? " 等" : "")}" : pg.Count == 1 ? own[0].Label : pg.Count == 2 ? $"第 {pg[0]} {u} · 第 {pg[1]} {u}" : $"第 {string.Join("、", pg.Take(4))} {u}{(pg.Count > 4 ? $"等 {pg.Count} 处" : "")}";
    }

    /* ══ 版式 ══ */
    static readonly Dictionary<string, string> Alias = new(StringComparer.OrdinalIgnoreCase) { ["SimSun"] = "宋体", ["NSimSun"] = "宋体", ["新宋体"] = "宋体", ["SimHei"] = "黑体", ["FangSong"] = "仿宋", ["FangSong_GB2312"] = "仿宋_GB2312", ["KaiTi"] = "楷体", ["KaiTi_GB2312"] = "楷体", ["楷体_GB2312"] = "楷体", ["Microsoft YaHei"] = "微软雅黑", ["Songti SC"] = "宋体", ["华文宋体"] = "宋体", ["STSong"] = "宋体" };
    static string FontKey(string f) { f = Alias.GetValueOrDefault(f, f); return f == "仿宋_GB2312" ? "仿宋" : f; }
    static List<(int A, int B, T V)> Spans<T>(Para p, Func<Run, bool> use, Func<Run, T> val) where T : notnull
    {
        var l = new List<(int A, int B, T V)>(); foreach (var r in p.Runs) { if (r.Start < 0 || r.Text.Trim().Length == 0 || !use(r)) continue; var v = val(r); if (l.Count > 0 && l[^1].V.Equals(v) && string.IsNullOrWhiteSpace(p.Text[l[^1].B..r.Start])) l[^1] = (l[^1].A, r.Start + r.Text.Length, v); else l.Add((r.Start, r.Start + r.Text.Length, v)); } return l;
    }
    static T Major<T>(IEnumerable<(T V, int N)> l) where T : notnull => l.GroupBy(x => x.V).OrderByDescending(g => g.Sum(x => x.N)).First().Key;
    (List<(Para P, int A, int B, T V)> Bad, T Want)? Odd<T>(Func<Run, bool> use, Func<Run, T> val, T? param) where T : notnull
    {
        if (body.Count == 0) return null; var all = body.SelectMany(p => Spans(p, use, val).Select(x => (P: p, x.A, x.B, x.V))).ToList(); if (all.Count == 0) return null; T want = param is { } q ? q : Major(all.Select(x => (x.V, x.B - x.A)));
        var bad = all.Where(x => !x.V.Equals(want) && x.B - x.A >= 4).ToList(); return bad.Count == 0 ? null : (bad, want);
    }
    Quote[] Paras(IEnumerable<(Para P, int A, int B)> l) { var g = l.ToList(); var o = new List<Quote>(); foreach (var (p, a, b) in g.Take(6)) o.Add(b - a > p.Text.Length * .85 ? Whole(p) : Q(p, a, b)); if (g.Count > 6) o[^1].Text += $"（另有 {g.Count - 6} 处）"; return [.. o]; }
    static string Sp(string t) => t != "" && char.IsDigit(t[0]) ? " " + t : t;
    static string Many(int n) => n == 1 ? "这一处" : $"这 {n} 处";

    IEnumerable<Issue> Font()
    {
        var par = s.Params.GetValueOrDefault("font", Rules.Auto); if (Odd(r => r.Text.Any(Cn.IsCjk), r => FontKey(r.F.Ea), par == Rules.Auto ? null : FontKey(par)) is not { } o) yield break;
        var have = string.Join("、", o.Bad.Select(x => x.V).Distinct().Take(3)); var name = par is Rules.Auto ? o.Want : par; var loc = o.Bad.Select(x => new Loc(x.P.Id, x.A, x.B)).ToList();
        var i = New("font", StepId.Format, Sev.Normal, par == Rules.Auto ? "正文字体不一致" : "正文字体与方案要求不符", $"{Many(o.Bad.Count)}正文为{have}，{(par == Rules.Auto ? $"全文其余正文多为{name}" : $"方案要求正文使用{name}")}。", $"将中文字体改为{name}，字号与行距保持不变。", $"版式检查：正文字体应为{name}", FixMode.Auto, Paras(o.Bad.Select(x => (x.P, x.A, x.B)))); i.Compare = false; i.Before = have; i.After = name; i.Apply = (k, _) => Fix.Font(k, loc, name); yield return i;
    }
    IEnumerable<Issue> Size()
    {
        var par = s.Params.GetValueOrDefault("size", Rules.Auto); double pt = par == Rules.Auto ? 0 : Cn.SizePt(par); if (Odd<double>(r => r.F.Vert == 0, r => r.F.Size, pt == 0 ? Major(body.SelectMany(p => p.Runs.Where(r => r.Start >= 0).Select(r => (r.F.Size, r.Text.Length))).DefaultIfEmpty((12, 1))) : pt) is not { } o) yield break;
        var have = o.Bad.Select(x => x.V).Distinct().ToList(); var loc = o.Bad.Select(x => new Loc(x.P.Id, x.A, x.B)).ToList(); var f = FontKey(body.Select(p => p.Runs.First(r => r.Start >= 0 || true).F.Ea).First()); var hv = string.Join("、", have.Take(3).Select(Cn.SizeName)); int np = o.Bad.Select(x => x.P.Id).Distinct().Count();
        var i = New("size", StepId.Format, Sev.Normal, par == Rules.Auto ? "正文字号不一致" : "正文字号与方案要求不符", $"这 {np} 段正文为{hv}，{(par == Rules.Auto ? "全文其余正文多为" : "方案要求正文为")}{Cn.SizeName(o.Want)}。", $"将{(np == 1 ? "这一段" : $"这 {np} 段")}字号改为{Cn.SizeName(o.Want)}，字体与行距保持不变。", $"版式检查：正文字号应为{Cn.SizeName(o.Want).Split('（')[0]}", FixMode.Auto, Paras(o.Bad.Select(x => (x.P, x.A, x.B)))); i.Compare = false; i.Before = hv; i.After = Cn.SizeName(o.Want); i.Apply = (k, _) => Fix.Size(k, loc, o.Want); yield return i;
    }
    IEnumerable<Issue> Line()
    {
        var l = body.Where(p => p.Runs.All(r => r.Img == null)).ToList(); if (l.Count == 0) yield break; var par = s.Params.GetValueOrDefault("line", Rules.Auto); (double, string) K(Para p) => (Math.Round(p.P.Line, 2), p.P.LineRule);
        var want = par switch { "1.5 倍" => (1.5, "auto"), "单倍" => (1, "auto"), Rules.Auto => Major(l.Select(p => (K(p), p.Text.Length))), _ when par.Contains('倍') => (double.Parse(Regex.Match(par, @"[\d.]+").Value), "auto"), _ => (double.Parse(Regex.Match(par, @"[\d.]+").Value), "exact") }; if (par == Rules.Auto && l.Count < 4) yield break;
        var bad = l.Where(p => K(p) != want).ToList(); if (bad.Count == 0) yield break; var have = string.Join("、", bad.Select(K).Distinct().Take(3).Select(x => Cn.LineName(x.Item1, x.Item2))); var w = Cn.LineName(want.Item1, want.Item2); var idl = bad.Select(p => p.Id).ToList();
        var i = New("line", StepId.Format, Sev.Advice, par == Rules.Auto ? "段落行距不一致" : "段落行距与方案要求不符", $"{(bad.Count == 1 ? "该段" : $"这 {bad.Count} 段")}为{Sp(have)}，{(par == Rules.Auto ? "其余正文多为" : "方案要求为")}{Sp(w)}。", $"将{(bad.Count == 1 ? "该段" : "这些段落的")}行距改为{Sp(w)}。", $"版式检查：正文行距应为{Sp(w)}", FixMode.Auto, Paras(bad.Select(p => (p, 0, p.Text.Length)))); i.Compare = false; i.Before = have; i.After = w; i.Apply = (k, _) => Fix.Line(k, idl, want.Item1, want.Item2); yield return i;
    }
    public static (double T, double R, double B, double L) Margins(string p) { if (p.Contains("公文")) return (3.7, 2.6, 3.5, 2.8); var n = Regex.Matches(p, @"[\d.]+").Select(m => double.Parse(m.Value)).ToList(); return n.Count >= 4 ? (n[0], n[3], n[1], n[2]) : n.Count >= 2 ? (n[0], n[1], n[0], n[1]) : (2.54, 3.17, 2.54, 3.17); }
    /// <summary>1800 缇即 3.175 厘米，Word 中文版显示为 3.17</summary>
    public static string Cm(double pt) { var v = pt / 72 * 2.54; return Math.Abs(v - 3.175) < .004 ? "3.17" : v.ToString("0.##"); }
    public static string MarginText(Sect q) { static string C(double pt) => Cm(pt); return Math.Abs(q.Mt - q.Mb) < 1 && Math.Abs(q.Ml - q.Mr) < 1 ? $"上下 {C(q.Mt)} cm，左右 {C(q.Ml)} cm" : $"上 {C(q.Mt)}、下 {C(q.Mb)}、左 {C(q.Ml)}、右 {C(q.Mr)} cm"; }
    IEnumerable<Issue> Margin()
    {
        var m = Margins(s.Params.GetValueOrDefault("margin", "2.54 / 3.17")); bool Ok(double pt, double cm) => Math.Abs(pt / 72 * 2.54 - cm) < .06; var bad = d.Sects.Select((q, n) => (q, n)).Where(x => !x.q.Land && !(Ok(x.q.Mt, m.T) && Ok(x.q.Mb, m.B) && Ok(x.q.Ml, m.L) && Ok(x.q.Mr, m.R))).ToList(); if (bad.Count == 0) yield break;
        var w = MarginText(new() { Mt = m.T / 2.54 * 72, Mr = m.R / 2.54 * 72, Mb = m.B / 2.54 * 72, Ml = m.L / 2.54 * 72 }); var h = MarginText(bad[0].q); var p = d.Paras.FirstOrDefault(x => x.Region == "body" && x.Sec == bad[0].n); int pg = p == null ? 1 : lay.PageOf(p.Id, 0);
        var i = New("margin", StepId.Format, Sev.Advice, "页边距与方案要求不符", $"当前页边距为{h}{(bad.Count > 1 ? $"，共 {bad.Count} 节" : "")}，方案要求{w}。", "调整页边距。调整后分页可能变化，请在保存后检查图表位置。", $"版式检查：页边距应为{w}", FixMode.Auto, new Quote { Loc = new(Special: $"page:{pg}"), Text = h, Tail = "页面设置" }); i.Before = h; i.After = w; i.Apply = (k, _) => Fix.Margin(k, m.T, m.R, m.B, m.L); yield return i;
    }
    IEnumerable<Issue> Spacing()
    {
        if (body.Count < 5) yield break; (double, double) K(Para p) => (Math.Round(double.IsNaN(p.P.BeforeLines) ? p.P.Before : p.P.BeforeLines / 100 * 12, 1), Math.Round(double.IsNaN(p.P.AfterLines) ? p.P.After : p.P.AfterLines / 100 * 12, 1)); var w = Major(body.Select(p => (K(p), 1))); var bad = body.Where(p => Math.Abs(K(p).Item1 - w.Item1) > 1 || Math.Abs(K(p).Item2 - w.Item2) > 1).ToList(); if (bad.Count == 0 || bad.Count > body.Count * .4) yield break;
        string Nm((double, double) x) => $"段前 {x.Item1:0.#} 磅，段后 {x.Item2:0.#} 磅"; var like = body.First(p => K(p) == w).P; var idl = bad.Select(p => p.Id).ToList();
        var i = New("spacing", StepId.Format, Sev.Advice, "段前段后间距不一致", $"{(bad.Count == 1 ? "该段" : $"这 {bad.Count} 段")}为{Nm(K(bad[0]))}，其余正文多为{Nm(w)}。", "将段落间距改为与其余正文一致。", "版式检查：正文段前段后应统一", FixMode.Auto, Paras(bad.Select(p => (p, 0, p.Text.Length)))); i.Compare = false; i.Before = Nm(K(bad[0])); i.After = Nm(w); i.Apply = (k, _) => Fix.Spacing(k, idl, like); yield return i;
    }
    IEnumerable<Issue> Heading()
    {
        var hs = d.Paras.Where(p => p.Outline > 0 && p.Region == "body" && p.Cell == null && p.Text.Trim() != "").ToList(); var bad = new List<(Para A, Para B, string M)>(); (int N, Para P)? h1 = null, h2 = null; var dec = new Dictionary<string, (int N, Para P)>(); Para? prev = null;
        foreach (var p in hs)
        {
            var t = p.Full.Trim(); void Seq(ref (int N, Para P)? last, string num, string show) { int n = Cn.Parse(num); if (n < 0) return; if (last is { } q && n != q.N + 1 && n != 1) bad.Add((q.P, p, $"“{show}”前一个编号是“{Regex.Match(q.P.Full.Trim(), @"^\S*?[、）).章]|^[\d.]+").Value}”")); last = (n, p); }
            if (H1.Match(t) is { Success: true } a) { Seq(ref h1, a.Groups[1].Value, a.Value); h2 = null; } else if (H2.Match(t) is { Success: true } b) Seq(ref h2, b.Groups[1].Value, b.Value); else if (Hc.Match(t) is { Success: true } c) { Seq(ref h1, c.Groups[1].Value, c.Value); dec.Clear(); }
            else if (Hn.Match(t) is { Success: true } m) { var v = m.Groups[1].Value; int k = v.LastIndexOf('.'); var par = v[..k]; (int, Para)? x = dec.TryGetValue(par, out var y) ? y : null; Seq(ref x, v[(k + 1)..], v); if (x is { } z) dec[par] = z; }
            if (prev != null && p.Outline > prev.Outline + 1 && p.Style.StartsWith("heading", StringComparison.OrdinalIgnoreCase) && prev.Style.StartsWith("heading", StringComparison.OrdinalIgnoreCase)) bad.Add((prev, p, $"从 {prev.Outline} 级标题直接跳到 {p.Outline} 级")); prev = p;
        }
        if (bad.Count == 0) yield break; var qs = bad.Take(3).SelectMany(x => new[] { Whole(x.A), Whole(x.B) }).DistinctBy(q => q.Loc.Para).ToArray();
        yield return New("heading", StepId.Format, Sev.Advice, "标题编号或层级不连续", string.Join("；", bad.Take(3).Select(x => x.M)) + "。可能漏写了章节，也可能是编号有误。", "请核对标题顺序，确认是补充内容还是更正编号。", "版式检查：标题应逐级、连续编号", FixMode.Manual, qs);
    }
    IEnumerable<Issue> PageNo() { if (lay.PageCount < 3 || d.HasPageField) yield break; yield return New("pageno", StepId.Format, Sev.Advice, "文档没有页码", $"文档共 {lay.PageCount} 页，页眉和页脚中都没有找到页码。", "请在 Word 中通过“插入 › 页码”添加。样式由您决定，因此不提供自动修复。", "版式检查：多页文档应有页码", FixMode.Manual, new Quote { Loc = new(Special: "page:1"), Text = "页眉和页脚中没有页码", Tail = "页脚" }); }
    IEnumerable<Issue> BlankPage() { if (lay.BlankPages.Count == 0) yield break; yield return New("blankpage", StepId.Format, Sev.Normal, lay.BlankPages.Count == 1 ? "存在空白页" : $"存在 {lay.BlankPages.Count} 个空白页", $"第 {string.Join("、", lay.BlankPages)} 页没有任何内容，通常由多余的分页符或空段落造成。", "请在 Word 中删除多余的分页符或空段落。不同电脑分页可能略有差异，请以 Word 中的显示为准。", "版式检查：不应有多余的空白页", FixMode.Manual, lay.BlankPages.Take(5).Select(n => new Quote { Loc = new(Special: $"page:{n}"), Text = "本页没有内容" }).ToArray()); }
    IEnumerable<Issue> TableHead()
    {
        foreach (var t in d.Tables)
        {
            var sp = lay.Splits(t.Id); if (sp.Count == 0 || t.Rows.Count < 3 || t.Rows[0].Header) continue; var h = t.Rows[0].Cells; if (h.Count < 2 || h.Count(c => c.Text != "") < h.Count * .7 || h.Any(c => c.Text.Length > 24 || Xlsx.Num(c.Text) != null) || t.Rows.Skip(1).Count(r => r.Cells.Count == h.Count) < 2) continue;
            var nm = t.Caption != null ? t.Caption + " " : "该表格"; var row = t.Rows[sp[0].Row]; var hd = string.Join("、", h.Select(c => c.Text).Where(x => x != "").Take(3)); int from = sp[0].Page - 1;
            var i = New("tablehead", StepId.Table, Sev.Advice, "跨页表格未重复标题行", $"{nm}从第 {from} 页延续到第 {sp[^1].Page} 页，续页没有列标题，读者需要翻回前一页对照。", $"为{nm}开启“在各页顶端以标题行形式重复出现”。", "版式检查：跨页表格应重复标题行", FixMode.Auto, new Quote { Loc = new(Table: t.Id, Row: sp[0].Row), Text = $"续页首行直接为“{Cn.Clip(string.Join(" ", row.Cells.Select(c => c.Text)), 30)}”，没有“{hd}……”标题行", Tail = (t.Caption ?? "表格") + " 续页" }); i.Before = "续页无标题行"; i.After = "续页重复标题行"; int id = t.Id; i.Apply = (k, _) => Fix.TableHead(k, id); yield return i;
        }
    }

    /* ══ 内容完整性 ══ */
    static readonly Regex Hold = new(@"(?<![A-Za-z])[XxＸｘ×]{2,}(?![A-Za-z])(?:万元|元|年|月|日|人|个|号|%|部门|单位|学院)?|待补充|待填写?|待完善|待确认|待核实|请填写|请补充|请输入|此处填写|在此输入|(?:单击|点击)(?:此处|或点击此处)[^。\s]{0,8}|此处(?:插入|添加)|某某[\u4e00-\u9fa5]{0,2}|TODO|TBD|\*{3,}|【\s*】|［\s*］|_{3,}(?=年|月|日|万元|元|人)", RegexOptions.IgnoreCase);
    IEnumerable<Issue> Placeholder()
    {
        var l = text.SelectMany(p => Hold.Matches(p.Text).Where(m => !(m.Value.StartsWith('×') && m.Index > 0 && char.IsDigit(p.Text[m.Index - 1]))).Select(m => (p, m))).ToList(); if (l.Count == 0) yield break; var w = string.Join("", l.Select(x => $"“{x.m.Value.Trim()}”").Distinct().Take(4));
        var i = New("placeholder", StepId.Blank, Sev.Normal, $"占位符残留 {l.Count} 处", $"正文仍有{w}等起草阶段的占位文字。", "请逐处补充实际内容。涉及金额与事实，需要您本人填写。", "内容完整性：占位符词表", FixMode.Manual, l.Take(12).Select(x => Q(x.p, x.m.Index, x.m.Index + x.m.Length)).ToArray()); i.Compare = false; yield return i;
    }
    static readonly Regex Optional = new("备注|说明|签字|签名|盖章|公章|意见|其他|附注|审核|批准|照片|编号由|不填|选填|如有|日期"), KnownLabel = new("电话|手机|邮箱|邮件|地址|姓名|单位|学历|学位|职称|职务|性别|民族|出生|身份证|负责人|联系人|开户|账号|银行|传真|邮编|专业|学号|工号|部门|周期|期限|金额|经费|名称|类别|领域|编号");
    static bool IsLabel(string t) => t.Length is > 1 and <= 14 && !t.Any(char.IsDigit) && !"。；，".Any(t.Contains) && Xlsx.Num(t) == null;
    IEnumerable<Issue> Blank()
    {
        foreach (var t in d.Tables)
        {
            var hit = new List<(string L, Cell C)>(); bool data = t.Rows.Count >= 3 && t.Rows[0].Cells.Count >= 3 && t.Rows[0].Cells.All(c => c.Text != "" && c.Text.Length <= 14) && t.Rows.Skip(1).Count(r => r.Cells.Count == t.Rows[0].Cells.Count) >= t.Rows.Count / 2 && !(t.Rows[0].Cells.Count % 2 == 0 && t.Rows.Count(r => r.Cells.Count > 1 && KnownLabel.IsMatch(r.Cells[0].Text)) > t.Rows.Count / 2);
            if (data)
            {
                foreach (var h in t.Rows[0].Cells) { if (Optional.IsMatch(h.Text)) continue; var col = t.Rows.Skip(1).TakeWhile(r => d.Kind != Kind.Xlsx || r.Cells.Any(c => c.Text != "")).Where(r => r.Cells.Count(c => c.Text != "") * 2 > r.Cells.Count && r.Cells.Count == t.Rows[0].Cells.Count).Select(r => r.Cells.FirstOrDefault(c => c.Col == h.Col)).OfType<Cell>().Where(c => !c.Merged).ToList(); var em = col.Where(c => c.Text == "" && !c.Row.Cells.Any(x => Regex.IsMatch(x.Text, "合\\s*计|总\\s*计"))).ToList(); if (em.Count > 0 && col.Count >= 4 && em.Count <= col.Count * .25) hit.AddRange(em.Select(c => (h.Text, c))); }
            }
            else if (d.Kind != Kind.Xlsx || t.Rows.Count <= 60)
            {
                int pairs = 0; var em = new List<(string, Cell)>(); foreach (var r in t.Rows) for (int i = 0; i + 1 < r.Cells.Count; i++) { var (a, b) = (r.Cells[i], r.Cells[i + 1]); if (a.Merged || b.Merged || !IsLabel(a.Text.TrimEnd('：', ':')) || Optional.IsMatch(a.Text)) continue; if (b.Text == "") { if (KnownLabel.IsMatch(a.Text) && b.Paras.All(p => p.Runs.All(q => q.Img == null))) em.Add((a.Text.TrimEnd('：', ':'), b)); } else if (!IsLabel(b.Text) || KnownLabel.IsMatch(a.Text)) pairs++; if (i + 2 < r.Cells.Count) i++; }
                if (pairs >= 2 || pairs >= em.Count && pairs > 0) hit.AddRange(em);
            }
            if (hit.Count == 0) continue; var names = string.Join("、", hit.Select(h => h.L).Distinct().Take(3));
            var iss = New("blank", StepId.Blank, Sev.Normal, hit.Select(h => h.L).Distinct().Count() == 1 ? $"{hit[0].L}尚未填写" : $"{hit.Count} 个字段尚未填写", $"{(t.Section != "" ? $"“{t.Section}”" : "表格")}中“{names}”单元格为空，同表其他字段大多已填写。", $"请在原文中补充{names}。如允许留空，可标记为已确认。", "内容完整性：表格中带标签的空白单元格", FixMode.Manual, hit.Take(8).Select(h => { var p = h.C.Paras.FirstOrDefault(); return p is { Id: > 0 } ? new Quote { Loc = new(p.Id, 0, 0), Text = $"{h.L}：（空白）", Hit = "（空白）", Tail = h.L } : new Quote { Loc = new(Table: t.Id, Row: h.C.Row.Index), Text = $"{h.L}：（空白）", Hit = "（空白）", Tail = h.L }; }).ToArray()); iss.Compare = false; yield return iss;
        }
        var fl = text.Where(p => p.Cell == null).SelectMany(p => Regex.Matches(p.Text, @"([\u4e00-\u9fa5]{2,8})[：:][ 　]*(_{2,}|$)").Where(m => KnownLabel.IsMatch(m.Groups[1].Value) && !Optional.IsMatch(m.Groups[1].Value) && p.Text.Length < 40).Select(m => (p, m))).Where(x => x.m.Groups[2].Length > 0 || d.Kind == Kind.Docx && NextEmpty(x.p)).ToList();
        if (fl.Count > 0) { var i = New("blank", StepId.Blank, Sev.Normal, fl.Count == 1 ? $"{fl[0].m.Groups[1].Value}尚未填写" : $"{fl.Count} 个填写项为空", $"“{string.Join("、", fl.Take(3).Select(x => x.m.Groups[1].Value))}”后面没有内容。", "请补充内容。如允许留空，可标记为已确认。", "内容完整性：带标签但未填写的内容", FixMode.Manual, fl.Take(8).Select(x => Q(x.p, x.m.Index, x.m.Index + x.m.Length)).ToArray()); i.Compare = false; yield return i; }
        // 正文引用的附件是否列出
        var men = text.SelectMany(p => Regex.Matches(p.Text, @"附件\s*(\d+|[一二三四五六七八九十]+)(?!\s*[：:.、]?\s*$)").Select(m => (p, m, n: Cn.Parse(m.Groups[1].Value)))).ToList(); var list = new Dictionary<int, Para>(); bool on = false; Para? first = null, last = null;
        foreach (var p in text) { var t = p.Full.Trim(); if (Regex.IsMatch(t, @"^附件\s*(\d+|[一二三四五六七八九十]+)\s*[：:]?\s*.{0,30}$") && Regex.Match(t, @"^附件\s*(\d+|[一二三四五六七八九十]+)") is { } hm && !t.Contains('）')) { list.TryAdd(Cn.Parse(hm.Groups[1].Value), p); continue; } if (Regex.IsMatch(t, @"^附件?\s*[：:]")) { on = true; first ??= p; if (!Regex.IsMatch(t, @"\d+\s*[.．、]")) list.TryAdd(1, p); } else if (on && !Regex.IsMatch(t, @"^\d+\s*[.．、]")) on = false; if (on) { last = p; foreach (Match m in Regex.Matches(t, @"(\d+)\s*[.．、]\s*(?=\S)")) list.TryAdd(int.Parse(m.Groups[1].Value), p); } }
        var miss = men.Where(x => x.n > 0 && !list.ContainsKey(x.n)).DistinctBy(x => x.n).ToList(); if (first != null && miss.Count > 0) { var x = miss[0]; var li = Whole(first, 60); if (last != null && last != first) { li.Text = Cn.Clip(string.Join("　", text.SkipWhile(p => p != first).TakeWhile(p => p != last).Append(last).Select(p => p.Full.Trim())), 70); } li.Tail = "附件列表"; yield return New("blank", StepId.Blank, Sev.Critical, "正文引用的附件未列出", $"正文提到附件 {string.Join("、", miss.Select(m => m.n))}，文末附件列表只有附件 {string.Join("、", list.Keys.Order())}。", $"请补充附件 {miss[0].n}，或更正正文中的附件编号。", "内容完整性：引用的附件应在列表中出现", FixMode.Manual, Q(x.p, x.m.Index, x.m.Index + x.m.Length), li); }
    }
    bool NextEmpty(Para p) { int i = d.Paras.IndexOf(p); return i + 1 >= d.Paras.Count || d.Paras[i + 1].Text.Trim() == "" || Regex.IsMatch(d.Paras[i + 1].Text, @"^[\u4e00-\u9fa5]{2,8}[：:]"); }
    IEnumerable<Issue> SignDate()
    {
        var l = text.SelectMany(p => Regex.Matches(p.Text, @"(?:日期[：:]?)?(?<!\d)[ 　_]*年[ 　_]+月[ 　_]+日|日期[：:][ 　_]*$").Select(m => (p, m))).ToList(); if (l.Count == 0) yield break;
        var i = New("signdate", StepId.Blank, Sev.Advice, l.Count == 1 ? "签字日期未填写" : $"{l.Count} 处签字日期未填写", "签字栏的日期为空。", "签字时请一并填写日期。日期需要签字人本人确认，交稿不会代填。", "内容完整性：签字栏日期不应为空", FixMode.Manual, l.Take(6).Select(x => { var q = Q(x.p, x.m.Index, x.m.Index + x.m.Length); if (q.Text.Trim() == "") q.Text = "年　月　日"; return q; }).ToArray()); i.Compare = false; yield return i;
    }

    /* ══ 批注与隐私 ══ */
    IEnumerable<Issue> Review()
    {
        var rv = s.Is("revisions") ? d.Revs : []; var cm = s.Is("comments") ? d.Comments : []; if (rv.Count + cm.Count == 0) yield break; bool doc = d.Kind == Kind.Docx; string what = rv.Count > 0 && cm.Count > 0 ? $"{rv.Count} 条未处理修订和 {cm.Count} 条批注" : rv.Count > 0 ? $"{rv.Count} 条未处理修订" : $"{cm.Count} 条批注";
        var marks = rv.Select(r => (r.Para, A: r.At, B: r.At + (r.Type is "插入" or "移入" ? r.Text.Length : 0), R: 1, C: 0)).Concat(cm.Select(c => (c.Para, A: c.Start, B: c.End, R: 0, C: 1))).ToList(); var qs = new List<Quote>();
        if (d.Kind == Kind.Pdf) qs.AddRange(cm.GroupBy(c => -c.Para).Select(g => new Quote { Loc = new(Special: $"page:{g.Key}"), Text = Cn.Clip(string.Join("；", g.Select(c => c.Text)), 60), Tail = $"{g.Count()} 条批注" }));
        else foreach (var g in marks.Where(m => m.Para > 0).GroupBy(m => d.Kind == Kind.Docx ? lay.PageOf(m.Para, m.A) : m.Para)) { var o = g.OrderByDescending(m => m.R).ThenBy(m => m.Para).ThenBy(m => m.A).First(); var p = d.P(o.Para); if (p == null) continue; int b = o.B > o.A ? o.B : Math.Min(p.Text.Length, o.A + 6); var q = Q(p, o.A, b); q.Hit = null; int r = g.Sum(m => m.R), c = g.Sum(m => m.C); q.Tail = string.Join("，", new[] { r > 0 ? $"{r} 处修订" : "", c > 0 ? $"{c} 条批注" : "" }.Where(x => x != "")); if (q.Text == "（空白）") q.Text = Cn.Clip(p.Text, 40) is { Length: > 0 } z ? z : "（段落标记）"; qs.Add(q); }
        if (qs.Count == 0) qs.Add(new() { Loc = new(Special: "page:1"), Text = what });
        var i = New("revisions", StepId.Review, Sev.Normal, rv.Count > 0 && cm.Count > 0 ? "残留修订记录与批注" : rv.Count > 0 ? "残留修订记录" : "残留批注", $"文档中有 {what}。接收方打开文件时会看到{(rv.Count > 0 ? "修改痕迹" : "")}{(rv.Count > 0 && cm.Count > 0 ? "和" : "")}{(cm.Count > 0 ? "内部意见" : "")}。", doc ? $"逐条查看后，{(rv.Count > 0 ? "接受全部修订" : "")}{(rv.Count > 0 && cm.Count > 0 ? "并" : "")}{(cm.Count > 0 ? "删除批注" : "")}。原稿中的记录会保留。" : "请在原软件中删除批注后重新保存，再提交。", "文档隐私：正式提交稿不应包含修订与批注", doc ? FixMode.Preview : FixMode.Manual, [.. qs.Take(10)]); i.Compare = false;
        foreach (var r in rv) i.Changes.Add(($"将接受 {rv.Count} 条修订", new(r.Para, r.At, r.At), r.Type, r.Text)); foreach (var c in cm) i.Changes.Add(($"将删除 {cm.Count} 条批注", new(c.Para, c.Start, c.Start), c.Author, c.Text)); i.Before = string.Join("，", new[] { rv.Count > 0 ? $"{rv.Count} 条修订" : "", cm.Count > 0 ? $"{cm.Count} 条批注" : "" }.Where(x => x != "")); i.After = "已接受并清除"; i.FixedNote = string.Join("，", new[] { rv.Count > 0 ? $"已接受 {rv.Count} 条修订" : "", cm.Count > 0 ? $"删除 {cm.Count} 条批注" : "" }.Where(x => x != "")); i.Order = 1;
        i.Apply = (k, _) => { if (rv.Count > 0) Fix.AcceptAll(k); if (cm.Count > 0) W.DropComments(k); }; if (i.Fix == FixMode.Manual) i.Before = i.After = null; yield return i;
    }
    IEnumerable<Issue> Author()
    {
        var p = d.Props; var l = new[] { ("作者", p.Author), ("上次修改者", p.LastBy), ("公司", p.Company), ("主管", p.Manager) }.Where(x => x.Item2 != "").ToList(); if (l.Count == 0) yield break; var who = l[0].Item2; bool person = p.Author + p.LastBy != "", known = person && live.Any(x => x.Text.Contains(who)); var t = string.Join("　", l.Select(x => $"{x.Item1}：{x.Item2}")); bool pdf = d.Kind == Kind.Pdf;
        var i = New("author", StepId.Privacy, known || !person ? Sev.Advice : Sev.Normal, known ? "文档属性保留作者信息" : person ? "文档属性保留其他作者姓名" : "文档属性保留单位信息", known ? "文档属性中的姓名在正文中出现过，可能就是作者本人。提交后接收方可以查看该信息。" : person ? $"文档属性中的“{who}”没有在正文中出现，可能来自早先沿用的文件。提交后接收方可以查看该信息。" : "提交后接收方可以查看该信息。", pdf ? "请在导出 PDF 前清除原文档的属性，再重新导出。" : "清除作者、上次修改者和公司属性。不影响正文内容。", "文档隐私：提交稿不应包含无关人员信息", FixMode.Auto, At("props", t, who)); if (!pdf) { i.Before = t; i.After = "（已清除）"; i.Apply = (k, _) => k.ClearProps(); } yield return i;
    }
    IEnumerable<Issue> HiddenText()
    {
        if (d.Hidden.Count == 0) yield break; var i = New("hiddentext", StepId.Privacy, Sev.Normal, $"存在 {d.Hidden.Count} 处隐藏文字", "这些文字在页面上不显示，但接收方开启“显示隐藏文字”后可以看到。", "请确认内容后删除隐藏文字。", "文档隐私：提交稿不应包含隐藏文字", FixMode.Preview, d.Hidden.Take(8).Select(h => new Quote { Loc = new(h.Para, h.At, Math.Min(h.At + 1, d.P(h.Para)?.Text.Length ?? 0)), Text = $"隐藏：{Cn.Clip(h.Text, 50)}" }).ToArray()); i.Compare = false; foreach (var h in d.Hidden) i.Changes.Add(($"将删除 {d.Hidden.Count} 处隐藏文字", new(h.Para, h.At, h.At), "隐藏", h.Text)); i.Before = $"{d.Hidden.Count} 处隐藏文字"; i.After = i.FixedNote = "已删除隐藏文字"; i.Order = 2; i.Apply = (k, _) => Fix.DropHidden(k); yield return i;
    }
    IEnumerable<Issue> HiddenSheet() { var l = d.Sheets.Where(x => x.Hidden).Select(x => x.Name).ToList(); if (l.Count == 0) yield break; bool x = d.Kind == Kind.Xlsx; var w = x ? "工作表" : "幻灯片"; yield return New("hiddensheet", StepId.Privacy, Sev.Normal, $"存在隐藏{w}", $"文件含有隐藏{w}{string.Join("、", l.Select(n => $"“{n}”"))}，接收方可以取消隐藏并查看内容。", $"请确认是否需要保留。如不需要，请在{(x ? " Excel " : " PowerPoint ")}中删除后重新检查。", $"文档隐私：提交稿不应包含隐藏{w}", FixMode.Manual, l.Take(5).Select(n => { var q = At("sheet:" + n, $"已隐藏：{n}", n); q.Tail = x ? "工作表标签" : "幻灯片列表"; return q; }).ToArray()); }
    static readonly Regex Local = new(@"^(file:|[a-zA-Z]:[\\/]|\\\\|/[A-Za-z]:)|://(localhost|127\.|10\.|192\.168\.|172\.(1[6-9]|2\d|3[01])\.|[^./]+(:\d+)?(/|$))", RegexOptions.IgnoreCase);
    IEnumerable<Issue> ExtLink()
    {
        var l = d.Links.Where(x => Local.IsMatch(x.Target) || x.Text == "引用其他工作簿").DistinctBy(x => x.Target).ToList(); if (l.Count == 0) yield break; var i = New("extlink", StepId.Privacy, Sev.Normal, l.Count == 1 ? "存在指向本机或内网的链接" : $"存在 {l.Count} 个指向本机或内网的链接", "接收方无法打开这些链接，并且能看到您的文件夹或内网地址。", "请删除链接，或改为可公开访问的地址。", "文档隐私：不应包含本机或内网路径", FixMode.Manual, l.Take(6).Select(x => x.Para > 0 && d.P(x.Para) is { } p && p.Text.IndexOf(x.Text) is var a and >= 0 && x.Text != "" ? new Quote { Loc = new(p.Id, a, a + x.Text.Length), Text = $"{x.Text} → {Uri.UnescapeDataString(x.Target)}" } : new Quote { Loc = new(Special: "page:1"), Text = Uri.UnescapeDataString(x.Target), Tail = "文件链接" }).ToArray()); i.Compare = false; yield return i;
    }

    /* ══ 附件与依据 ══ */
    IEnumerable<Issue> Attach()
    {
        if (Ref == null) yield break; var all = string.Join("\n", live.Select(p => p.Text)); var files = Folder != null && Directory.Exists(Folder) ? Directory.EnumerateFiles(Folder).Select(Path.GetFileNameWithoutExtension).ToList() : [];
        foreach (var r in Ref.Rules.Where(r => r.Type == "attach" && Ref.Confirmed.Contains(r.Id))) foreach (var n in r.Args.GetValueOrDefault("names", "").Split('、', StringSplitOptions.RemoveEmptyEntries))
            {
                var core = Regex.Replace(n, "^(科技|项目|相关|有关)", ""); bool men = all.Contains(core), file = files.Any(f => f!.Contains(core)); if (men && file) continue; var q = new Quote { Loc = new(Special: "ref"), Text = r.Source, Hit = n, Tail = "依据文件原文" }; var soft = r.Args.GetValueOrDefault("soft", ""); if (soft != "" && Regex.Split(r.Source, "[；;。]").FirstOrDefault(x => x.Contains(n))?.Contains(soft) != true) soft = "";
                var p = men ? live.LastOrDefault(x => x.Text.Contains(core)) : null; var i = New("attach", StepId.Attach, men ? Sev.Advice : Sev.Normal, men ? $"未找到附件文件：{n}" : $"未提及要求的附件：{n}", (men ? $"正文提到“{n}”，但文档所在文件夹中没有找到名称相近的文件。" : $"依据文件要求提供“{n}”，正文和附件清单中都没有找到。") + (soft != "" ? $"依据原文写有“{soft}”，是否必备需要您判断。" : ""), "请核对附件是否已备齐。依据文件由程序自动读取，可能理解有误，以原文为准。", $"内容完整性：{Ref.Name}", FixMode.Manual, p != null ? [Q(p, p.Text.IndexOf(core), p.Text.IndexOf(core) + core.Length), q] : [q]); i.Compare = false; yield return i;
            }
    }
}

using System.Text.RegularExpressions;
namespace Proof.Core;

/// <summary>金额、日期、年度、学术规范、自定义规则与相似内容</summary>
public sealed partial class Checker
{
    static readonly Regex Amt = new(@"(\d[\d,，]*(?:\.\d+)?)\s*(亿元|万元|千元|元)"); static decimal UnitOf(string u) => u switch { "亿元" => 100000000, "万元" => 10000, "千元" => 1000, _ => 1 };
    static decimal V(Match m, int g = 1) => decimal.Parse(m.Groups[g].Value.Replace(",", "").Replace("，", "")) * UnitOf(m.Groups[g + 1].Value);
    static string Show(decimal yuan, string unit) => $"{Cn.Money(yuan / UnitOf(unit))} {unit}";
    static readonly Regex TotalRow = new(@"^(合\s*计|总\s*计|共\s*计|总\s*额)(?!.*大写)"), Skip = new("序号|年份|年度$|电话|编号|单价|比例|占比|%|日期|时间|周期|代码|排名|均");
    sealed record Total(Table T, Row R, Cell Label, List<(Cell H, Cell C, decimal V)> Cols, string? Unit);
    static decimal? CellNum(Cell? c) => c == null || c.Merged ? null : c.Paras.FirstOrDefault(p => p.Num != null && !p.IsDate) is { } p ? (decimal)Math.Round(p.Num!.Value, 6) : Xlsx.Num(c.Text) ?? (Amt.Match(c.Text) is { Success: true } m && m.Length == c.Text.Trim().Length ? decimal.Parse(m.Groups[1].Value.Replace(",", "")) : null);
    int HeadRow(Table t, int upTo) { for (int i = 0; i < Math.Min(upTo, 6); i++) if (t.Rows[i].Cells.Count(c => c.Text != "") >= 2 && t.Rows[i].Cells.All(c => CellNum(c) == null)) { if (i + 1 < upTo && t.Rows[i + 1].Cells.Any(c => CellNum(c) != null)) return i; } return -1; }
    string? TableUnit(Table t)
    {
        var head = string.Join(" ", t.Rows.Take(3).SelectMany(r => r.Cells).Select(c => c.Text)); if (Regex.Match(head, @"[（(](?:单位[：:])?(万元|元)[）)]|单位[：:]\s*(?:人民币)?(万元|元)") is { Success: true } m) return m.Groups[1].Success ? m.Groups[1].Value : m.Groups[2].Value;
        int i = d.Body.IndexOf(t); for (int j = i - 1; j >= 0 && j >= i - 3; j--) if (d.Body[j] is Para p && Regex.Match(p.Text, @"单位[：:]\s*(?:人民币)?(万元|元)|[（(](万元|元)[）)]") is { Success: true } q) return q.Groups[1].Success ? q.Groups[1].Value : q.Groups[2].Value; return null;
    }
    List<Total> Totals()
    {
        var l = new List<Total>(); foreach (var t in d.Tables) for (int r = 1; r < t.Rows.Count; r++)
            {
                var lab = t.Rows[r].Cells.FirstOrDefault(c => c.Text != ""); if (lab == null || !TotalRow.IsMatch(Compact(lab.Text)) || lab.Text.Length > 14) continue; int h = HeadRow(t, r); if (h < 0) continue;
                var cols = t.Rows[r].Cells.Where(c => c.Col > lab.Col).Select(c => (H: t.At(h, c.Col), C: c, V: CellNum(c))).Where(x => x.H != null && x.V != null).Select(x => (x.H!, x.C, x.V!.Value)).ToList(); if (cols.Count > 0) l.Add(new(t, t.Rows[r], lab, cols, TableUnit(t)));
            }
        return l;
    }
    static int Dec(string t) { var i = t.IndexOf('.'); return i < 0 ? 0 : t[(i + 1)..].TakeWhile(char.IsDigit).Count(); }
    IEnumerable<Issue> Sum()
    {
        var tot = Totals();
        // 表内：分项相加是否等于合计
        foreach (var t in tot) foreach (var (h, c, v) in t.Cols)
            {
                if (Skip.IsMatch(Compact(h.Text))) continue; int hr = h.Row.Index; var rows = t.T.Rows.Skip(hr + 1).Take(t.R.Index - hr - 1).Select(r => (L: r.Cells.FirstOrDefault(x => x.Text != "")?.Text.Trim() ?? "", C: t.T.At(r.Index, c.Col))).Select(x => (x.L, x.C, V: CellNum(x.C))).Where(x => x.V != null && !TotalRow.IsMatch(Compact(x.L))).ToList(); if (rows.Count < 2) continue;
                static int Kind(string x) => H1.IsMatch(x) ? 1 : H2.IsMatch(x) ? 2 : Regex.IsMatch(x, @"^\d+[.、．]") ? 3 : 0; int top = Kind(rows[0].L); var sets = new List<List<decimal>> { rows.Select(x => x.V!.Value).ToList(), rows.Where(x => Kind(x.L) == top).Select(x => x.V!.Value).ToList(), rows.Where(x => !Regex.IsMatch(x.L, "其中|小\\s*计")).Select(x => x.V!.Value).ToList(), rows.Where(x => Regex.IsMatch(x.L, "小\\s*计")).Select(x => x.V!.Value).ToList(), rows.Where(x => Kind(x.L) == top && !Regex.IsMatch(x.L, "其中|小\\s*计")).Select(x => x.V!.Value).ToList() };
                int dec = Math.Max(Dec(c.Text), rows.Max(x => Dec(x.C!.Text))); decimal tol = dec == 0 ? 0 : (decimal)(.5 * Math.Pow(10, -dec)) * Math.Min(rows.Count, 4); if (sets.Any(z => z.Count > 0 && Math.Abs(z.Sum() - v) <= tol)) continue;
                var sum = sets.Where(z => z.Count > 1).Select(z => z.Sum()).OrderBy(z => Math.Abs(z - v)).First(); var p = c.Paras.First(); var u = t.Unit ?? ""; var a = rows.First().C!.Paras.First();
                var i = New("sum", StepId.Table, Sev.Critical, $"“{Cn.Clip(h.Text, 10)}”分项相加与合计不符", $"该列各分项相加为 {Cn.Money(sum)}{u}，合计写作 {Cn.Money(v)}{u}，相差 {Cn.Money(Math.Abs(sum - v))}{u}。", "请核对分项与合计。交稿不会自动修改金额。", "数字一致性：分项之和应等于合计", FixMode.Manual, new Quote { Loc = new(p.Id, 0, p.Text.Length), Text = $"合计 {c.Text}", Hit = c.Text, Tail = $"{Cn.Clip(h.Text, 10)}合计" }, new Quote { Loc = new(a.Id, 0, a.Text.Length), Text = string.Join(" + ", rows.Where(x => Kind(x.L) == top).Take(8).Select(x => x.C!.Text.Trim())) + $" = {Cn.Money(sum)}", Tail = "分项" }); i.Diff.Add(("合计", Cn.Money(v) + u, Cn.Money(sum) + u, $"相差 {Cn.Money(Math.Abs(sum - v))}{u}", false)); yield return i;
            }
        // 行内：多数行满足“合计 = 各项之和”，少数不满足
        foreach (var t in d.Tables)
        {
            int h = HeadRow(t, t.Rows.Count); if (h < 0) continue; var hd = t.Rows[h].Cells; var sc = hd.FirstOrDefault(c => Regex.IsMatch(Compact(c.Text), "^(合计|小计|总计)([（(].*)?$")); if (sc == null) continue; var parts = hd.Where(c => c != sc && c.Col > 0 && !Skip.IsMatch(Compact(c.Text)) && !Regex.IsMatch(c.Text, "数量|备注")).Select(c => c.Col).ToList(); var rs = t.Rows.Skip(h + 1).Select(r => (R: r, S: CellNum(t.At(r.Index, sc.Col)), P: parts.Select(c => CellNum(t.At(r.Index, c))).ToList())).Where(x => x.S != null && x.P.Count(z => z != null) >= 2).ToList(); if (rs.Count < 3) continue;
            var bad = rs.Where(x => Math.Abs(x.P.Sum(z => z ?? 0) - x.S!.Value) > .011m).ToList(); if (bad.Count == 0 || bad.Count > rs.Count * .34) continue;
            foreach (var x in bad.Take(4)) { var c = t.At(x.R.Index, sc.Col)!; var p = c.Paras.First(); yield return New("sum", StepId.Table, Sev.Critical, $"“{Cn.Clip(x.R.Cells[0].Text, 12)}”各项相加与{sc.Text.Trim()}不符", $"本行各项相加为 {Cn.Money(x.P.Sum(z => z ?? 0))}，{Compact(sc.Text)}写作 {c.Text}。", "请核对本行数字。交稿不会自动修改金额。", "数字一致性：各项之和应等于合计", FixMode.Manual, new Quote { Loc = new(p.Id, 0, p.Text.Length), Text = string.Join("　", x.R.Cells.Select(z => z.Text)), Hit = c.Text }); }
        }
        // 正文与表格
        var rx = new Regex(@"(项目总经费|总经费|经费总额|总预算|预算总额|总投资|投资总额|总金额|经费合计|资金总额)[^。；\d]{0,8}?" + Amt); var men = text.Where(p => p.Cell == null).SelectMany(p => rx.Matches(p.Text).Where(m => !Regex.IsMatch(m.Value, "不超过|不得|以内|以上|上限|约")).Select(m => (P: p, M: m, V: V(m, 2)))).ToList();
        foreach (var x in men)
        {
            int e = x.P.Text.IndexOfAny(['。', '；'], x.M.Index); var sent = x.P.Text[x.M.Index..(e < 0 ? x.P.Text.Length : e)]; int w = sent.IndexOf("其中"); if (w < 0) continue; var ps = Amt.Matches(sent[w..]).Select(m => V(m)).ToList(); if (ps.Count < 2 || ps.Sum() == x.V || ps.Any(v => v >= x.V)) continue; if (Math.Abs(ps.Sum() - x.V) > x.V * .5m) continue; var u = x.M.Groups[3].Value;
            yield return New("sum", StepId.Table, Sev.Critical, "正文金额分项与总额不符", $"正文总额为 {Show(x.V, u)}，后面列出的分项相加为 {Show(ps.Sum(), u)}，相差 {Show(Math.Abs(ps.Sum() - x.V), u)}。", "请核对各项数额。交稿不会自动修改金额。", "数字一致性：分项之和应等于总额", FixMode.Manual, Q(x.P, x.M.Groups[2].Index, x.M.Groups[3].Index + x.M.Groups[3].Length));
        }
        var bt = tot.Where(t => t.Unit != null && Regex.IsMatch(t.T.Section + t.T.Caption + Title(t.T), "预算|经费|资金|投资|费用")).Select(t => (T: t, C: t.Cols.FirstOrDefault(c => Regex.IsMatch(Compact(c.H.Text), "合计|总额|总经费|金额|小计")) is { H: not null } q ? q : t.Cols.Count == 1 ? t.Cols[0] : default)).Where(x => x.C.C != null).ToList();
        foreach (var x in men.DistinctBy(m => m.V))
        {
            if (bt.Count == 0) { var o = men.FirstOrDefault(y => y.V != x.V && y.M.Groups[1].Value == x.M.Groups[1].Value); if (o.P == null || x.P.Id > o.P.Id) continue; yield return New("sum", StepId.Table, Sev.Critical, "正文总金额前后不一致", $"一处为 {Show(x.V, x.M.Groups[3].Value)}，另一处为 {Show(o.V, o.M.Groups[3].Value)}。", "请核对后在原文中统一。交稿不会自动修改金额。", "数字一致性：全文总金额应一致", FixMode.Manual, Q(x.P, x.M.Groups[2].Index, x.M.Index + x.M.Length), Q(o.P, o.M.Groups[2].Index, o.M.Index + o.M.Length)); continue; }
            if (bt.Any(b => b.C.V * UnitOf(b.T.Unit!) == x.V)) continue; var (t, c) = bt.OrderBy(b => Math.Abs(b.C.V * UnitOf(b.T.Unit!) - x.V)).First(); var u = x.M.Groups[3].Value; var tv = c.V * UnitOf(t.Unit!); var cp = c.C.Paras.First(); var others = t.Cols.Where(z => z.C != c.C).ToList();
            var i = New("sum", StepId.Table, Sev.Critical, "经费金额不一致", "", "请与财务核对实际数额，再在原文中统一。交稿不会自动修改金额。", "数字一致性：全文总金额与预算表合计应相等", FixMode.Manual, Q(x.P, x.M.Groups[2].Index, x.M.Index + x.M.Length), new Quote { Loc = new(cp.Id, 0, cp.Text.Length), Text = $"{t.Label.Text.Trim()} {c.C.Text}" + (others.Count > 0 ? $"（{string.Join("，", others.Select(o => o.H.Text.Trim() + " " + o.C.Text))}）" : ""), Hit = c.C.Text, Tail = Title(t.T) });
            int e2 = x.P.Text.IndexOfAny(['。', '；'], x.M.Index); var sen = x.P.Text[x.M.Index..(e2 < 0 ? x.P.Text.Length : e2)]; var why = $"正文总额为 {Show(x.V, u)}，表格合计为 {Show(tv, u)}，相差 {Show(Math.Abs(x.V - tv), u)}。"; var dif = new List<string>();
            foreach (var key in new[] { "财政", "自筹", "配套" }) { var m = Regex.Match(sen, key + @"[^\d。；，]{0,6}" + Amt); var o = others.FirstOrDefault(z => z.H.Text.Contains(key)); if (!m.Success || o.C == null) continue; var (a, b) = (V(m), o.V * UnitOf(t.Unit!)); var n = o.H.Text.Trim(); i.Diff.Add((n, Show(a, u), Show(b, u), a == b ? "一致" : $"相差 {Show(Math.Abs(a - b), u)}", a == b)); dif.Add(a == b ? $"{n}两处均为 {Show(a, u)}" : $"{n}正文为 {Show(a, u)}，表格为 {Show(b, u)}"); }
            i.Diff.Add(("总额", Show(x.V, u), Show(tv, u), $"相差 {Show(Math.Abs(x.V - tv), u)}", false)); i.Why = why + (dif.Count > 0 ? string.Join("；", dif) + "。" : ""); yield return i;
        }
    }
    /// <summary>表格前最近的一级标题，用作标签</summary>
    string Title(Table t) { int i = d.Body.IndexOf(t); for (int j = i - 1; j >= 0; j--) if (d.Body[j] is Para { Outline: > 0 } p) return Cn.Clip(Regex.Replace(p.Full, @"^([一二三四五六七八九十]+、|[（(].{1,3}[）)]|[\d.]+\s*)", ""), 14); return t.Section; }

    IEnumerable<Issue> Percent()
    {
        foreach (var t in d.Tables)
        {
            int h = HeadRow(t, t.Rows.Count); if (h < 0) h = 0; foreach (var c in t.Rows[h].Cells.Where(c => Regex.IsMatch(c.Text, "占比|比例|百分比|构成|权重")))
            {
                var l = t.Rows.Skip(h + 1).Select(r => (R: r, C: t.At(r.Index, c.Col))).Where(x => x.C != null && !x.C.Merged && x.C.Text.Trim().EndsWith('%')).Select(x => (x.R, C: x.C!, V: decimal.TryParse(x.C!.Text.Trim().TrimEnd('%'), out var v) ? v : -1)).Where(x => x.V >= 0).ToList(); var tr = l.Where(x => TotalRow.IsMatch(Compact(x.R.Cells[0].Text))).ToList(); var it = l.Except(tr).ToList(); if (it.Count < 2) continue; var sum = it.Sum(x => x.V); decimal tol = it.Any(x => x.C.Text.Contains('.')) ? .1m * Math.Min(it.Count, 3) : 0;
                if (Math.Abs(sum - 100) <= tol || tr.Count == 0 && sum is < 90 or > 110) continue; var q = tr.Count > 0 ? tr[0].C : it[^1].C; var p = q.Paras.First(); yield return New("percent", StepId.Table, Sev.Normal, "百分比合计不为 100%", $"“{c.Text.Trim()}”列各项相加为 {sum:0.##}%。", "请核对各项比例，确认是否漏项或四舍五入造成。", "数字一致性：占比相加应为 100%", FixMode.Manual, new Quote { Loc = new(p.Id, 0, p.Text.Length), Text = string.Join(" + ", it.Take(8).Select(x => x.C.Text.Trim())) + $" = {sum:0.##}%", Hit = $"{sum:0.##}%" });
            }
        }
    }
    static readonly Regex Big = new(@"[零壹贰貳叁肆伍陆柒捌玖拾佰仟万萬亿]{2,}[元圆圓][零壹贰貳叁肆伍陆柒捌玖角分整正]*|(?<=大写[）)]?[：:]?\s*)[零壹贰貳叁肆伍陆柒捌玖拾佰仟万亿]{2,}");
    IEnumerable<Issue> Capital()
    {
        foreach (var p in text) foreach (Match m in Big.Matches(p.Text))
            {
                if (Cn.Money(m.Value) is not { } v) continue; var near = new List<(Para P, int A, int B, decimal V)>(); foreach (Match n in Regex.Matches(p.Text, @"[¥￥]\s*(\d[\d,]*(?:\.\d+)?)|(\d[\d,]*(?:\.\d+)?)\s*(亿元|万元|千元|元)")) near.Add((p, n.Index, n.Index + n.Length, n.Groups[1].Success ? decimal.Parse(n.Groups[1].Value.Replace(",", "")) : V(n, 2)));
                if (near.Count == 0 && p.Cell is { } c) { var t = c.Row.Table; IEnumerable<Cell> Look(int r) => r >= 0 && r < t.Rows.Count ? t.Rows[r].Cells.Where(x => CellNum(x) != null) : []; var u = TableUnit(t); var same = Look(c.Row.Index).ToList(); var cand = same.Count > 0 ? same : new[] { -1, -2, 1 }.Select(o => c.Row.Index + o).Where(r => r >= 0 && r < t.Rows.Count && t.Rows[r].Cells.Any(x => Regex.IsMatch(Compact(x.Text), "合计|小写|总计|总额"))).SelectMany(Look).ToList(); foreach (var x in cand) { var q = x.Paras.First(z => z.Text.Trim() != ""); near.Add((q, 0, q.Text.Length, CellNum(x)!.Value * (u == "万元" ? 10000 : 1))); } }
                if (near.Count == 0 || near.Any(x => x.V == v)) continue; var o = near.OrderBy(x => Math.Abs(x.V - v)).First(); string Lab(Para q) => q.Cell?.Row.Cells.FirstOrDefault(x => x.Text != "")?.Text.Trim() is { } z && z != q.Text ? Cn.Clip(z, 12) : ""; var qa = Q(o.P, o.A, o.B, Lab(o.P)); var qb = Q(p, m.Index, m.Index + m.Length, Lab(p));
                var i = New("capital", StepId.Table, Sev.Critical, "大小写金额不一致", $"小写金额为 {Cn.Money(o.V)} 元，大写金额读作 {Cn.Money(v)} 元，相差 {Cn.Money(Math.Abs(o.V - v))} 元。", "请核对票据后更正。交稿不会自动修改金额。", "数字一致性：大写金额应与小写金额一致", FixMode.Manual, qa, qb); i.Diff.Add(("合计金额", $"{Cn.Money(o.V)} 元", $"{Cn.Money(v)} 元", $"相差 {Cn.Money(Math.Abs(o.V - v))} 元", false)); yield return i;
            }
    }

    /* ══ 年度与日期 ══ */
    IEnumerable<Issue> Year()
    {
        var cu = s.Custom.FirstOrDefault(c => c.On && c.Kind == "指定年度" && Regex.IsMatch(c.Value.Trim(), @"^\d{4}$")); if (cu == null && !s.Is("year")) yield break; var rx = new Regex(@"(?<!\d)((?:19|20)\d{2})\s*年度"); var l = text.Where(p => d.Kind != Kind.Xlsx).SelectMany(p => rx.Matches(p.Text).Select(m => (P: p, M: m, Y: m.Groups[1].Value))).ToList(); if (l.Count == 0) yield break;
        var ti = l.Where(x => live.IndexOf(x.P) < 15 && x.P.Text.Length <= 60).Select(x => ((Para P, Match M, string Y)?)x).FirstOrDefault(); var b = cu?.Value.Trim() ?? ti?.Y; if (b == null) yield break;
        bool Cite(Para p, Match m) { int a = p.Text.LastIndexOf('《', m.Index), z = a < 0 ? -1 : p.Text.IndexOf('》', a); return a >= 0 && z > m.Index || Regex.IsMatch(p.Text[(m.Index + m.Length)..Math.Min(p.Text.Length, m.Index + m.Length + 8)], "^(以来|至|到|—|-)"); }
        var bad = l.Where(x => x.Y != b && !Cite(x.P, x.M)).ToList(); if (bad.Count == 0) yield break; bool many = bad.Select(x => x.Y).Distinct().Count() >= 2 || bad.Count > Math.Max(3, l.Count(x => x.Y == b)); if (many && cu == null) yield break;
        var qs = bad.Take(5).Select(x => Q(x.P, x.M.Index, x.M.Index + x.M.Length)).ToList(); bool two = bad.Count == 1 && l.Any(x => x.Y == b); if (l.Where(x => x.Y == b).Select(x => ((Para P, Match M, string Y)?)x).FirstOrDefault() is { } o) { qs.Add(Q(o.P, o.M.Index, o.M.Index + o.M.Length, live.IndexOf(o.P) < 15 && o.P.Section == "" ? (lay.PageOf(o.P.Id, 0) == 1 ? "标题" : null) : null)); }
        var topic = l.Any(x => x.P.Text.Contains("申报")) ? "申报年度" : "年度表述"; var i = New("year", StepId.Number, many ? Sev.Advice : Sev.Critical, $"{topic}不一致", $"{(cu != null ? $"方案指定年度为 {b} 年" : $"文档标题的年度为 {b} 年")}，{(bad.Count == 1 ? "这里" : $"另有 {bad.Count} 处")}写作“{bad[0].M.Value}{Cn.Clip(bad[0].P.Text[(bad[0].M.Index + bad[0].M.Length)..Math.Min(bad[0].P.Text.Length, bad[0].M.Index + bad[0].M.Length + 4)], 4)}”，可能沿用了其他年度的文本。", $"如确为笔误，请改为“{b}年度”；如是在引用其他年度的文件，可标记为已确认。", cu != null ? $"自定义规则：指定年度“{b}”" : "数字一致性：年度应与标题一致", FixMode.Manual, [.. qs]); i.Compare = two; yield return i;
    }
    static readonly Regex Dt = new(@"((?:19|20)\d{2})\s*[年\-/.]\s*(\d{1,2})\s*(?:[月\-/.]\s*(\d{1,2})\s*日?|月)");
    static DateTime? D(int y, int m, int day, out bool invalid) { invalid = m is < 1 or > 12 || day < 1 || m is >= 1 and <= 12 && day > DateTime.DaysInMonth(y, m); return invalid ? null : new(y, m, day); }
    IEnumerable<Issue> DateOrder()
    {
        var rg = new Regex(@"((?:19|20)\d{2})\s*[年./]\s*(\d{1,2})\s*[月./]?\s*(?:(\d{1,2})\s*日?)?\s*(?:至|到|—+|–+|-+|~|～)\s*(?:((?:19|20)\d{2})\s*[年./]\s*)?(\d{1,2})\s*[月./]\s*(?:(\d{1,2})\s*日?)?");
        foreach (var p in text) foreach (Match m in rg.Matches(p.Text)) { int I(int g, int f) => m.Groups[g].Success && m.Groups[g].Length > 0 ? int.Parse(m.Groups[g].Value) : f; var a = D(I(1, 0), I(2, 0), I(3, 1), out _); var b = D(I(4, I(1, 0)), I(5, 0), I(6, m.Groups[3].Success && m.Groups[3].Length > 0 ? 1 : 28), out _); if (a == null || b == null || a <= b) continue; yield return New("dateorder", StepId.Number, Sev.Critical, "开始日期晚于结束日期", $"“{m.Value}”的结束日期早于开始日期。", "请核对两个日期。日期需要您确认，交稿不会自动修改。", "数字一致性：开始日期应早于结束日期", FixMode.Manual, Q(p, m.Index, m.Index + m.Length)); }
        foreach (var p in text.Where(p => p.Num == null)) foreach (Match m in Dt.Matches(p.Text)) { if (!m.Groups[3].Success || !m.Value.Contains('月') && !Regex.IsMatch(m.Value, @"^\d{4}[-/]\d{1,2}[-/]\d{1,2}$")) continue; D(int.Parse(m.Groups[1].Value), int.Parse(m.Groups[2].Value), int.Parse(m.Groups[3].Value), out var bad); if (bad) yield return New("dateorder", StepId.Number, Sev.Normal, "日期不存在", $"“{m.Value.Trim()}”不是有效日期。", "请核对日期。日期需要您确认，交稿不会自动修改。", "数字一致性：日期应真实存在", FixMode.Manual, Q(p, m.Index, m.Index + m.Length)); }
        // 流程条目的日期应依次递增
        var run = new List<(Para P, Match M, DateTime D, string N)>(); foreach (var p in text.Append(null))
        {
            var e = p == null || p.Cell != null ? null : Regex.Match(p.Full.TrimStart(), @"^([（(][一二三四五六七八九十\d]+[）)]|\d+[.、．])"); if (e is { Success: true } && Dt.Match(p!.Text) is { Success: true } m && m.Index < 14 && D(int.Parse(m.Groups[1].Value), int.Parse(m.Groups[2].Value), m.Groups[3].Success ? int.Parse(m.Groups[3].Value) : 1, out _) is { } dt) { run.Add((p, m, dt, e.Value)); continue; }
            if (run.Count >= 3) for (int i = 1; i < run.Count; i++) if (run[i].D < run[i - 1].D) { var (x, y) = (run[i - 1], run[i]); yield return New("dateorder", StepId.Number, Sev.Normal, "日期先后顺序存疑", $"第{y.N}项的日期（{y.D.Month} 月 {y.D.Day} 日）早于第{x.N}项的日期（{x.D.Month} 月 {x.D.Day} 日）。", "请核对两个日期。日期需要您确认，交稿不会自动修改。", "数字一致性：流程日期应依次递增", FixMode.Manual, Q(x.P, x.M.Index, x.M.Index + x.M.Length, $"第{x.N}项"), Q(y.P, y.M.Index, y.M.Index + y.M.Length, $"第{y.N}项")); }
            run.Clear();
        }
    }

    /* ══ 学术规范 ══ */
    static readonly HashSet<string> Genus = [.. "Epimedium Panax Artemisia Salvia Scutellaria Glycyrrhiza Astragalus Coptis Angelica Ginkgo Camellia Oryza Zea Triticum Glycine Arabidopsis Nicotiana Solanum Brassica Gossypium Hordeum Populus Pinus Vitis Malus Citrus Prunus Rosa Dendrobium Bletilla Polygonum Rheum Lonicera Forsythia Paeonia Gastrodia Fritillaria Cordyceps Ganoderma Poria Escherichia Staphylococcus Streptococcus Bacillus Pseudomonas Salmonella Klebsiella Lactobacillus Bifidobacterium Mycobacterium Helicobacter Clostridium Listeria Vibrio Enterococcus Saccharomyces Candida Aspergillus Penicillium Fusarium Trichoderma Botrytis Drosophila Caenorhabditis Danio Mus Rattus Homo Sus Bos Gallus Macaca Oryctolagus Apis Bombyx Aedes Anopheles Plasmodium Toxoplasma Schistosoma Agrobacterium Rhizobium Streptomyces Acinetobacter Cannabis Morus Eucommia Phellodendron Magnolia Houttuynia Rhododendron Hippophae Lycium Codonopsis Atractylodes Pinellia Aconitum Akebia Uncaria Isatis Curcuma Zingiber Amomum Cinnamomum".Split(' ')];
    static readonly Regex Bi = new(@"(?<![A-Za-z0-9])([A-Z][a-z]{2,})\s+([a-z]{3,}(?:-[a-z]+)?)(?:\s+(?:subsp|var|f)\.\s+[a-z]+)?(?![A-Za-z0-9])"), Suf = new("(us|um|is|a|ae|ii|ense|ensis|oides|ans|ens|or|ax|ix|on|os|i|es|ys)$"), Auth = new(@"^\s*(\([A-Z][^)]{1,40}\)|L\.|[A-Z][a-z]{0,10}\.)");
    IEnumerable<Issue> Latin()
    {
        var l = new List<(Para P, int A, int B, string N)>(); var seen = new HashSet<string>(); foreach (var p in text) foreach (Match m in Bi.Matches(p.Text)) { bool g = Genus.Contains(m.Groups[1].Value), au = Auth.IsMatch(p.Text[(m.Index + m.Length)..]); bool cn = m.Index > 0 && (Cn.IsCjk(p.Text[m.Index - 1]) || m.Index > 1 && p.Text[m.Index - 1] is ' ' or '(' && Cn.IsCjk(p.Text[m.Index - 2])); if (!Suf.IsMatch(m.Groups[2].Value) || !(g || au && cn && Suf.IsMatch(m.Groups[1].Value))) continue; seen.Add(m.Groups[1].Value[0] + ". " + m.Groups[2].Value); l.Add((p, m.Index, m.Index + m.Length, m.Value)); }
        foreach (var p in text) foreach (Match m in Regex.Matches(p.Text, @"(?<![A-Za-z0-9])[A-Z]\. ?[a-z]{4,}")) if (seen.Contains(m.Value.Replace(".", ". ").Replace("  ", " "))) l.Add((p, m.Index, m.Index + m.Length, m.Value));
        if (d.Kind == Kind.Pdf) yield break; bool It(Para p, int a, int b) => p.Runs.Where(r => r.Start >= 0 && r.Start < b && r.Start + r.Text.Length > a && r.Text.Trim() != "").All(r => r.F.I); var bad = l.Where(x => !It(x.P, x.A, x.B)).ToList(); if (bad.Count == 0) yield break; var nm = bad[0].N; var loc = bad.Select(x => new Loc(x.P.Id, x.A, x.B)).ToList(); bool doc = d.Kind == Kind.Docx;
        var i = New("latin", StepId.Format, Sev.Advice, "拉丁学名未使用斜体", $"物种学名的属名与种加词应使用斜体，定名人保持正体。{(bad.Count == 1 ? "此处为正体。" : $"共 {bad.Count} 处为正体。")}", $"将“{nm}”{(bad.Count > 1 ? "等学名" : "")}设为斜体，定名人不变。", "学术规范：双名法学名书写格式", doc ? FixMode.Auto : FixMode.Manual, bad.Take(8).Select(x => Q(x.P, x.A, x.B)).ToArray()); i.Compare = false; if (doc) { i.Before = $"{nm}（正体）"; i.After = $"{nm}（斜体）"; i.Apply = (k, _) => Fix.Italic(k, loc); } yield return i;
    }
    static readonly (Regex R, string Good)[] Units = [(new(@"(?<=\d\s*)(KG|Kg)(?![A-Za-z])"), "kg"), (new(@"(?<=\d\s*)(KM|Km)(?![A-Za-z])"), "km"), (new(@"(?<=\d\s*)(CM|Cm)(?![A-Za-z])"), "cm"), (new(@"(?<=\d\s*)(MM|Mm)(?![A-Za-z])"), "mm"), (new(@"(?<=\d\s*)(HZ|hz)(?![A-Za-z])"), "Hz"), (new(@"(?<=\d\s*)(KHZ|Khz|KHz)(?![A-Za-z])"), "kHz"), (new(@"(?<=\d\s*)(KW|Kw|kw)(?![A-Za-z])"), "kW"), (new(@"(?<=\d\s*)ug(?![A-Za-z])"), "μg"), (new(@"(?<=\d\s*)u[lL](?![A-Za-z])"), "μL"), (new(@"(?<=\d\s*)um(?![A-Za-z])"), "μm"), (new(@"(?<=\d\s*)(°C|oC)(?![A-Za-z])"), "℃")];
    IEnumerable<Issue> Unit()
    {
        if (d.Kind != Kind.Xlsx)
        {
            var l = new List<(Para P, int A, int B, string G)>(); foreach (var p in text) { foreach (var (r, g) in Units) foreach (Match m in r.Matches(p.Text)) { if (g == "℃" && !text.Any(q => q.Text.Contains('℃'))) continue; l.Add((p, m.Index, m.Index + m.Length, g)); } foreach (Match m in Regex.Matches(p.Text, @"(?<=\d\s*)([ckm]?m)([23])(?![A-Za-z])(?!\d)")) if (p.Runs.Any(r => r.Start >= 0 && r.Start <= m.Groups[2].Index && r.Start + r.Text.Length > m.Groups[2].Index && r.F.Vert == 0)) l.Add((p, m.Index, m.Index + m.Length, m.Groups[1].Value + (m.Groups[2].Value == "2" ? "²" : "³"))); }
            var ml = text.SelectMany(p => Regex.Matches(p.Text, @"(?<=\d\s*)(ml|mL)(?![A-Za-z])").Select(m => (p, m))).ToList(); if (ml.Select(x => x.m.Value).Distinct().Count() == 2) { var mi = ml.GroupBy(x => x.m.Value).OrderBy(g => g.Count()).First(); l.AddRange(mi.Select(x => (x.p, x.m.Index, x.m.Index + x.m.Length, mi.Key == "ml" ? "mL" : "ml"))); }
            if (l.Count > 0) { var i = New("unit", StepId.Format, Sev.Advice, $"单位符号写法不规范或不统一 {l.Count} 处", "例如" + string.Join("、", l.DistinctBy(x => x.P.Text[x.A..x.B]).Take(4).Select(x => $"“{x.P.Text[x.A..x.B]}”应写作“{x.G}”")) + "。", "请逐处核对后更正单位符号。", "学术规范：法定计量单位符号", FixMode.Manual, l.Take(8).Select(x => Q(x.P, x.A, x.B)).ToArray()); i.Compare = false; yield return i; } yield break;
        }
        foreach (var t in d.Tables) for (int c = 0; c < t.Grid.Length; c++)
            {
                var ds = t.Rows.Select(r => t.At(r.Index, c)).Where(x => x is { ColSpan: 1 }).SelectMany(x => x!.Paras).Where(p => p.IsDate && p.Text != "").ToList(); if (ds.Count < 3) continue; var g = ds.GroupBy(p => Regex.Replace(p.Text, @"\d", "0") is var q ? Regex.Replace(q, "0+", m => m.Length >= 4 ? "Y" : "0") : "").OrderByDescending(x => x.Count()).ToList(); if (g.Count < 2 || g[0].Count() <= ds.Count / 2) continue; var good = g[0].First(); var bad = g.Skip(1).SelectMany(x => x).ToList();
                string Fmt(Para p) => Xlsx.Show(p.Num!.Value, good.NumFmt!); var i = New("unit", StepId.Format, Sev.Advice, "日期格式不统一", $"同列其余日期为“{good.Text}”这种格式，{(bad.Count == 1 ? "此单元格" : $"有 {bad.Count} 个单元格")}为“{bad[0].Text}”。", $"将显示格式统一为“{Fmt(bad[0])}”。只改变显示格式，不改变日期值。", "学术规范：数字与日期格式统一", FixMode.Auto, bad.Take(8).Select(p => new Quote { Loc = new(p.Id, 0, p.Text.Length), Text = p.Text }).ToArray()); i.Compare = false; i.Before = bad[0].Text; i.After = Fmt(bad[0]); var fx = bad.Select(p => (p.Sheet, p.Ref!)).ToList(); int sid = good.StyleId; i.Apply = (k, _) => { foreach (var (sh, rf) in fx) Xlsx.SetStyle(k, sh, rf, sid); }; if (d.Paras.Any(p => p.StyleId != 0)) yield return i;
            }
    }
    IEnumerable<Issue> RefNo()
    {
        var list = live.Where(p => refs.Contains(p.Id) && p.Cell == null).Select(p => (P: p, M: Regex.Match(p.Full.TrimStart(), @"^[\[［【](\d+)[\]］】]|^(\d+)[.、．]\s"))).Where(x => x.M.Success).Select(x => (x.P, N: int.Parse(x.M.Groups[1].Success ? x.M.Groups[1].Value : x.M.Groups[2].Value), L: x.M.Value.Trim())).ToList();
        // 同一份列表只有一种编号写法；换行后以“6026.”之类页码开头的行不是编号
        static bool Sq(string l) => l[0] is '[' or '［' or '【'; int sq = list.Count(x => Sq(x.L)); bool br = sq >= 2 || sq * 2 >= list.Count; list = list.Where(x => Sq(x.L) == br && (br || x.N <= list.Count + 10)).ToList(); if (list.Count < 2) yield break;
        Quote RQ(Para p, string lab) { int a = p.Text.IndexOf(lab); return new() { Loc = a >= 0 ? new(p.Id, a, a + lab.Length) : new(p.Id, 0, Math.Min(12, p.Text.Length)), Text = Cn.Clip(p.Full, 40), Hit = lab, Tail = "参考文献" }; }
        for (int i = 1; i < list.Count; i++) if (list[i].N != list[i - 1].N + 1) { var (a, b) = (list[i - 1], list[i]); bool gap = b.N > a.N; var ms = gap ? string.Join("、", Enumerable.Range(a.N + 1, Math.Min(5, b.N - a.N - 1)).Select(n => $"[{n}]")) : ""; var q = RQ(b.P, b.L); q.Text = $"{Cn.Clip(a.P.Full, 22)} → {Cn.Clip(b.P.Full, 22)}"; yield return New("refno", StepId.Number, Sev.Advice, gap ? "参考文献编号不连续" : "参考文献编号重复或倒序", gap ? $"编号从 {a.L} 直接跳到 {b.L}，缺少 {ms}。可能删除文献后没有重新编号，也可能漏列了文献。" : $"编号 {a.L} 之后是 {b.L}。", "请核对正文引用，确认是漏列文献还是仅需重新编号。", "学术规范：参考文献编号应连续", FixMode.Manual, q); }
        var cite = new Dictionary<int, (Para P, Match M)>(); foreach (var p in text) foreach (Match m in Regex.Matches(p.Text, @"[\[［](\d{1,3}(?:\s*[,，、\-–—~～]\s*\d{1,3})*)[\]］]")) { int? prev = null; bool rng = false; foreach (Match t in Regex.Matches(m.Groups[1].Value, @"\d+|[^\d\s]")) { if (!char.IsDigit(t.Value[0])) { rng = "-–—~～".Contains(t.Value[0]); continue; } int n = int.Parse(t.Value); for (int z = rng && prev is { } q && n - q < 60 ? q + 1 : n; z <= n; z++) cite.TryAdd(z, (p, m)); prev = n; rng = false; } }
        if (cite.Count == 0) yield break; var have = list.Select(x => x.N).ToHashSet(); var no = cite.Where(c => !have.Contains(c.Key)).OrderBy(c => c.Key).ToList(); if (no.Count > 0) { var i = New("refno", StepId.Number, Sev.Normal, "正文引用了未列出的文献", $"正文引用了 {string.Join("、", no.Take(6).Select(c => $"[{c.Key}]"))}，参考文献列表中没有。", "请补充文献，或更正正文中的编号。", "学术规范：引用应与文献列表对应", FixMode.Manual, no.Take(6).Select(c => Q(c.Value.P, c.Value.M.Index, c.Value.M.Index + c.Value.M.Length)).ToArray()); i.Compare = false; yield return i; }
        var un = list.Where(x => !cite.ContainsKey(x.N)).ToList(); if (un.Count > 0) { var i = New("refno", StepId.Number, Sev.Advice, $"{un.Count} 条文献未在正文中引用", $"正文中没有找到 {string.Join("、", un.Take(8).Select(x => x.L))} 的引用标记。", "请在正文相应位置补充引用，或删除未使用的文献。", "学术规范：列出的文献应在正文中引用", FixMode.Manual, un.Take(8).Select(x => RQ(x.P, x.L)).ToArray()); i.Compare = false; yield return i; }
    }
    IEnumerable<Issue> FigRef()
    {
        var cap = text.Where(p => p.Cell == null && p.Text.Length <= 60 && !p.Style.StartsWith("toc", StringComparison.OrdinalIgnoreCase) && !p.Style.StartsWith("table of", StringComparison.OrdinalIgnoreCase)).Select(p => (P: p, M: Caption.Match(p.Full))).Where(x => x.M.Success && !"。，".Any(x.P.Text.Contains)).Select(x => (x.P, K: x.M.Groups[1].Value, N: x.M.Groups[2].Value)).ToList(); var un = cap.Where(c => !text.Any(p => p != c.P && !cap.Any(z => z.P == p && z.K == c.K && z.N == c.N) && Regex.IsMatch(p.Text, $@"{c.K}\s*{Regex.Escape(c.N)}(?![\d.\-–]\d?)"))).ToList();
        if (un.Count > 0) { var i = New("figref", StepId.Number, Sev.Advice, un.Count == 1 ? $"{un[0].K} {un[0].N} 未在正文中提及" : $"{un.Count} 个图表未在正文中提及", $"正文中没有找到对 {string.Join("、", un.Take(6).Select(x => $"{x.K} {x.N}"))} 的说明或引用。", "请在正文中补充“见图 X”“见表 X”等说明。", "学术规范：图表均应在正文中提及", FixMode.Manual, un.Take(8).Select(x => Whole(x.P)).ToArray()); i.Compare = false; yield return i; }
        foreach (var k in new[] { "图", "表" }) { var ns = cap.Where(c => c.K == k && int.TryParse(c.N, out _)).Select(c => (c.P, N: int.Parse(c.N))).ToList(); for (int j = 1; j < ns.Count; j++) if (ns[j].N != ns[j - 1].N + 1) { yield return New("figref", StepId.Number, Sev.Advice, $"{k}编号不连续", $"{k} {ns[j - 1].N} 之后是{k} {ns[j].N}。", "请核对图表编号。", "学术规范：图表应连续编号", FixMode.Manual, Whole(ns[j - 1].P), Whole(ns[j].P)); break; } }
    }

    /* ══ 自定义规则 ══ */
    IEnumerable<Issue> Custom(CustomRule c)
    {
        var v = c.Value.Trim(); var note = c.Note.Trim() == "" ? "" : c.Note.Trim().TrimEnd('。') + "。"; Issue Mk(Sev sv, string t, string why, string adv, IEnumerable<Quote> q) { var i = New("custom:" + c.Kind, StepId.Format, sv, t, why, adv, $"自定义规则：{c.Kind}“{Cn.Clip(v, 30)}”", FixMode.Manual, [.. q]); i.Compare = false; return i; }
        switch (c.Kind)
        {
            case "禁用词": { var ws = Regex.Split(v, @"[、,，;；\s]+").Where(x => x != "").OrderByDescending(x => x.Length).Select(Regex.Escape).ToArray(); if (ws.Length == 0) break; var l = text.SelectMany(p => Regex.Matches(p.Text, string.Join("|", ws)).Where(m => !(m.Value == "第一" && Regex.IsMatch(p.Text[(m.Index + 2)..], "^(部分|章|节|条|项|款|阶段|年|季|批|次|步|组|类|轮|学期|段|天|周|个|名|作者|页|单位|负责)"))).Select(m => (p, m))).ToList(); if (l.Count > 0) yield return Mk(Sev.Normal, $"出现禁用词 {l.Count} 处", $"{note}正文出现{string.Join("", l.Select(x => $"“{x.m.Value}”").Distinct().Take(5))}。", "请根据上下文改写。", l.Take(12).Select(x => Q(x.p, x.m.Index, x.m.Index + x.m.Length))); break; }
            case "必须出现的内容": if (!live.Any(p => Compact(p.Text).Contains(Compact(v)))) yield return Mk(Sev.Normal, $"缺少内容：{Cn.Clip(v, 16)}", $"{note}全文没有找到“{v}”。", "请补充相应内容。如使用了其他写法，可标记为已确认。", [new Quote { Loc = new(Special: "page:1"), Text = $"全文未出现“{v}”", Hit = v, Tail = "全文" }]); break;
            case "指定单位名称": { var bad = new List<(Para P, int A, int B)>(); foreach (var p in text) foreach (var (a, b) in Variants(p.Text, v)) bad.Add((p, a, b)); if (bad.Count == 0) break; var good = text.Where(p => p.Text.Contains(v)).Select(p => Q(p, p.Text.IndexOf(v), p.Text.IndexOf(v) + v.Length)).FirstOrDefault(); var w = bad.Select(x => x.P.Text[x.A..x.B]).Distinct().ToList(); var qs = bad.Take(6).Select(x => Q(x.P, x.A, x.B)).ToList(); if (good != null) qs.Add(good); var i = Mk(Sev.Critical, "单位名称不一致", $"方案指定的名称是“{v}”，{(bad.Count == 1 ? "此处" : $"有 {bad.Count} 处")}出现{string.Join("", w.Take(3).Select(x => $"“{x}”"))}。{note}", "请以单位公章为准统一全文写法。单位名称涉及申报主体，交稿不会自动替换。", qs); i.Compare = bad.Count == 1 && good != null; yield return i; break; }
            case "正则表达式": { List<(Para p, Match m)> l; string? err = null; try { var r = new Regex(v, RegexOptions.None, T2); l = live.SelectMany(p => r.Matches(p.Text).Where(m => m.Length > 0).Select(m => (p, m))).Take(200).ToList(); } catch (Exception e) when (e is ArgumentException or RegexMatchTimeoutException) { l = []; err = e is ArgumentException ? "表达式无法解析" : "表达式运行超时"; } if (err != null) d.Skipped.Add(new($"自定义规则“{Cn.Clip(v, 20)}”", err)); if (l.Count > 0) yield return Mk(Sev.Advice, $"匹配到自定义规则 {l.Count} 处", note == "" ? "以下文字符合您设置的表达式。" : note, "请逐处核对。", l.Take(12).Select(x => Q(x.p, x.m.Index, x.m.Index + x.m.Length))); break; }
        }
    }
    /// <summary>查找与规范名称相近、但不相同的写法</summary>
    public static IEnumerable<(int A, int B)> Variants(string t, string name)
    {
        int n = name.Length; if (n < 5) yield break; var ok = new List<(int, int)>(); for (int i = t.IndexOf(name, StringComparison.Ordinal); i >= 0; i = t.IndexOf(name, i + 1, StringComparison.Ordinal)) ok.Add((i, i + n)); int max = n >= 8 ? 2 : 1; const string tail = "学校院司局会心厂所处部社组"; int from = 0;
        for (int i = 0; i + n - max <= t.Length; i++)
        {
            if (i < from || t[i] != name[0] || t[i + 1] != name[1] || ok.Any(o => i < o.Item2 && i >= o.Item1)) continue; (int L, int D) best = (0, 99); for (int len = n - max; len <= n + max && i + len <= t.Length; len++) { if (!tail.Contains(t[i + len - 1])) continue; int dd = Cn.Dist(t.AsSpan(i, len), name); if (dd > 0 && dd <= max && (dd < best.D || dd == best.D && Math.Abs(len - n) < Math.Abs(best.L - n))) best = (len, dd); }
            while (best.D <= max && i + best.L < t.Length && "院校会部处".Contains(t[i + best.L]) && best.L < n + max && Cn.Dist(t.AsSpan(i, best.L + 1), name) is > 0 and var e && e <= max) best = (best.L + 1, e);
            if (best.D <= max) { yield return (i, i + best.L); from = i + best.L; }
        }
    }

    /* ══ 相似内容（本机文字比对，结果需人工确认） ══ */
    static readonly Regex Norm = new(@"[^\u4e00-\u9fa5A-Za-z0-9]+");
    static Dictionary<string, int> Grams(string t) { t = Norm.Replace(t, ""); var g = new Dictionary<string, int>(); for (int i = 0; i + 1 < t.Length; i++) { var k = t.Substring(i, 2); g[k] = g.GetValueOrDefault(k) + 1; } return g; }
    public static double Similar(string a, string b) { var (x, y) = (Grams(a), Grams(b)); int c = x.Sum(k => Math.Min(k.Value, y.GetValueOrDefault(k.Key))); return 2.0 * c / Math.Max(1, x.Values.Sum() + y.Values.Sum()); }
    static long[] Keys(string t) => [.. Grams(t).SelectMany(g => Enumerable.Range(0, g.Value).Select(k => (long)g.Key[0] << 32 | (long)g.Key[1] << 16 | (uint)Math.Min(k, 65535))).Order()];
    static int Common(long[] a, long[] b) { int i = 0, j = 0, c = 0; while (i < a.Length && j < b.Length) if (a[i] == b[j]) { c++; i++; j++; } else if (a[i] < b[j]) i++; else j++; return c; }
    IEnumerable<Issue> Dup()
    {
        var su = new List<(Para P, int A, int B, string T, string D, long[] G)>(); foreach (var p in text.Where(p => p.Cell == null && p.Outline == 0 && p.Region != "note")) foreach (Match m in Regex.Matches(p.Text, @"[^。！？；\n]+[。！？；]?")) { var t = Norm.Replace(m.Value, ""); if (t.Length < 14 || t.Length < 40 && !"。！？；".Contains(m.Value[^1])) continue; int lead = m.Length - m.Value.TrimStart().Length; su.Add((p, m.Index + lead, m.Index + m.Length, t, string.Concat(Regex.Matches(t, @"\d+").Select(Txt)), Keys(t))); }
        // 相似度达到 72% 的两句，各自最少见的约 44% 片段中必有相同的一个：只对这些候选逐一比对，长文档也能很快完成
        var df = new Dictionary<long, int>(); foreach (var x in su) foreach (var g in x.G) df[g] = df.GetValueOrDefault(g) + 1; var inv = new Dictionary<(string, long), List<int>>(); var used = new HashSet<int>(); bool pdf = d.Kind != Kind.Docx; int found = 0; var mark = new int[su.Count];
        for (int i = 0; i < su.Count && found < 12; i++)
        {
            var me = su[i]; int n = me.G.Length; (int J, double S) best = (-1, 0); foreach (var g in me.G.OrderBy(g => df[g]).ThenBy(g => g).Take(n - (int)Math.Ceiling(.5625 * n) + 1))
            {
                if (inv.TryGetValue((me.D, g), out var l)) foreach (var j in l) { if (mark[j] == i + 1) continue; mark[j] = i + 1; var o = su[j].G; if (2.0 * Math.Min(n, o.Length) / (n + o.Length) < .72) continue; double z = 2.0 * Common(me.G, o) / (n + o.Length); if (z > best.S) best = (j, z); } else inv[(me.D, g)] = l = []; l.Add(i);
            }
            if (best.S < .72) continue; var (a, b) = (su[best.J], me);
            // 句式相同但数字、年份不同的并列句不算重复（按 D 分组，不会成为候选）
            if (best.S < .999 && a.P != b.P && Math.Min(a.T.Length, b.T.Length) < 20) continue; used.Add(i); found++; bool same = a.T == b.T, para = a.P == b.P; var qa = Q(a.P, a.A, a.B); qa.Text = Cn.Clip(a.P.Text[a.A..a.B], 90); qa.Hit = null; var qb = Q(b.P, b.A, b.B); qb.Text = Cn.Clip(b.P.Text[b.A..b.B], 90); qb.Hit = null;
            var x = New("dup", StepId.Ai, Sev.Advice, para ? "同一段落内容重复" : "不同位置内容重复", same ? "两处文字完全相同，可能是编辑时重复粘贴。请对照原文确认。" : $"两句话文字相似度为 {best.S * 100:0}%，可能是编辑时重复粘贴。这是本机比对得出的辅助判断，请对照原文确认。", "如确认重复，可删除后一处，保留前一处。", "内容完整性：重复内容，依据为上方两处原文", pdf ? FixMode.Manual : FixMode.Preview, qa, qb); x.Source = same ? Src.Rule : Src.Similar;
            if (!pdf) { var loc = new Loc(b.P.Id, b.A, b.B); x.Changes.Add(("修改前", loc, "删除", b.P.Text)); x.Before = Cn.Clip(b.P.Text[b.A..b.B], 40); x.After = "已删除"; x.FixedNote = "已删除重复句"; x.Order = 2; x.Apply = (k, dd) => Fix.Cut(k, dd, [loc]); } yield return x;
        }
    }
}

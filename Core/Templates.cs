using System.Text.RegularExpressions;
namespace Proof.Core;

/// <summary>从通知、指南或 Word 模板中提取规则。按固定句式识别，结果一律由用户确认后才生效。</summary>
public static class Extractor
{
    static readonly Regex Font = new("方正小标宋(?:简体|_GBK)?|仿宋(?:_GB2312)?|楷体(?:_GB2312)?|宋体|黑体|微软雅黑"), Size = new(@"(初号|小初|小?[一二三四五六七八]号)(?!楼|会议|文件|附件|线|门)|(\d{1,2}(?:\.5)?)\s*磅(?!行)"),
        Line = new(@"(\d(?:\.\d+)?)\s*倍行(?:间)?距|(单倍)行(?:间)?距|行(?:间)?距[^，。；]{0,8}?(\d{2}(?:\.\d)?)\s*磅|固定值\s*(\d{2}(?:\.\d)?)\s*磅|行(?:间)?距[^，。；]{0,6}?(\d(?:\.\d+)?)\s*倍");
    public static string KindOf(string name, Doc d) => Path.GetExtension(name).ToLowerInvariant() is ".dotx" or ".dot" || name.Contains("模板") ? "Word 模板" : name.Contains("指南") ? "申报指南" : name.Contains("通知") ? "通知" : "参考文件";
    public static Template Run(Source s, Doc d, Pkg? k)
    {
        Checker.Outline(d); var t = new Template { Id = "t" + Guid.NewGuid().ToString("n")[..10], Name = s.Name, Kind = KindOf(s.Name, d) }; string sec = ""; var seen = new HashSet<string>(); int manual = 0;
        void Add(string type, string item, string need, string src, params (string K, string V)[] a) { if (!seen.Add(type == "manual" ? need : type)) return; t.Rules.Add(new() { Id = type + (type == "manual" ? ++manual + "" : ""), Type = type, Item = item, Need = need, Source = src, Args = a.ToDictionary(x => x.K, x => x.V) }); }
        if (t.Kind == "Word 模板" && k != null && s.Kind == Kind.Docx) Styles(d, k, Add);
        else foreach (var p in d.Paras.Where(p => p.Region is "body" or "box" && p.Text.Trim() != ""))
            {
                if (Regex.Match(p.Full.Trim(), @"^(第[一二三四五六七八九十\d]+条|[一二三四五六七八九十]+、|[（(][一二三四五六七八九十\d]+[）)]|\d+[.、．])") is { Success: true } m) sec = m.Value.StartsWith('第') ? m.Value : "第 " + m.Value.Trim('、', '（', '）', '(', ')', '.', '．') + " 项"; if (p.Outline > 0) continue;
                foreach (Match q in Regex.Matches(p.Text, @"[^。\n]+。?")) { var x = q.Value.Trim(); if (x.Length < 5) continue; Sentence(x, $"“{Cn.Clip(x, 90)}”" + (sec == "" ? "" : $"（{sec}）"), Add, () => manual); }
            }
        return t;
    }
    delegate void AddRule(string type, string item, string need, string src, params (string K, string V)[] a);
    static void Styles(Doc d, Pkg k, AddRule Add)
    {
        Para? H(int l) => d.Paras.FirstOrDefault(p => p.Region == "body" && p.Outline == l && p.Runs.Count > 0); string F(Run r) => $"{r.F.Ea}，{Cn.SizeName(r.F.Size).Split('（')[0]}";
        if (H(1) is { } h) { var r = h.Runs.First(x => x.Text.Trim() != ""); Add("head1", "一级标题", F(r), $"样式“{Name(h)}”", ("font", r.F.Ea), ("size", r.F.Size.ToString("0.#"))); }
        if (H(2) is { } h2) { var r = h2.Runs.First(x => x.Text.Trim() != ""); Add("head2", "二级标题", F(r), $"样式“{Name(h2)}”", ("font", r.F.Ea), ("size", r.F.Size.ToString("0.#"))); }
        if (d.Paras.FirstOrDefault(p => p.Region == "body" && p.Outline == 0 && p.Cell == null && p.Text.Length > 4 && !p.Style.StartsWith("caption") && p.P.Jc != "center") is { } b && b.Runs.FirstOrDefault(x => x.Text.Trim() != "") is { } br)
        {
            Add("font", "正文字体", br.F.Ea, $"样式“{Name(b)}”", ("v", br.F.Ea)); Add("size", "正文字号", Cn.SizeName(br.F.Size).Split('（')[0], $"样式“{Name(b)}”", ("v", Cn.SizeName(br.F.Size).Split('（')[0])); Add("line", "正文行距", Cn.LineName(b.P.Line, b.P.LineRule).Replace("倍行距", "倍"), $"样式“{Name(b)}”", ("v", b.P.LineRule == "auto" ? Math.Abs(b.P.Line - 1) < .01 ? "单倍" : $"{b.P.Line:0.##} 倍" : $"固定值 {b.P.Line:0.#} 磅"));
        }
        if (d.Sects.LastOrDefault() is { } s) Add("paper", "纸张与页边距", $"{Paper(s.W, s.H)}，{Checker.MarginText(s)}", "页面设置", ("t", Cm(s.Mt)), ("b", Cm(s.Mb)), ("l", Cm(s.Ml)), ("r", Cm(s.Mr)));
        if (d.HasPageField) { var f = d.Sects.SelectMany(x => x.Foot.Concat(x.Head)).OfType<Para>().FirstOrDefault(p => p.Runs.Any(r => r.Field != null)); if (f != null) Add("pageno", "页码格式", PageFmt(f), "页眉页脚", ("v", PageFmt(f))); }
        if (d.Tables.Any(t => t.Rows.Count > 1 && t.Rows[0].Header)) Add("tablehead", "跨页表格", "重复标题行", "模板表格");
    }
    static string Name(Para p) => Regex.Replace(p.Style, "^heading ", "标题 ", RegexOptions.IgnoreCase) is var n && n.Equals("normal", StringComparison.OrdinalIgnoreCase) || n == "" ? "正文" : n;
    static string Cm(double pt) => Checker.Cm(pt);
    public static string Paper(double w, double h) { var (a, b) = (Math.Min(w, h), Math.Max(w, h)); var land = w > h ? "横向" : ""; foreach (var (n, x, y) in new[] { ("A4", 595.3, 841.9), ("A3", 841.9, 1190.6), ("16 开", 521.6, 737), ("B5", 498.9, 708.7), ("Letter", 612, 792) }) if (Math.Abs(a - x) < 4 && Math.Abs(b - y) < 4) return n + land; return $"{Cm(w)} × {Cm(h)} cm"; }
    public static string PageFmt(Para p) => string.Concat(p.Runs.Select(r => r.Field == "NUMPAGES" ? "Y" : r.Field != null ? "X" : r.Text)).Trim() + p.P.Jc switch { "center" => "，居中", "right" => "，居右", _ => "" };
    static void Sentence(string x, string src, AddRule Add, Func<int> manual)
    {
        int n = 0; void A(string type, string item, string need, params (string, string)[] a) { n++; Add(type, item, need, src, a); }
        if (Regex.IsMatch(x, "页边距")) { double? V(string k) => Regex.Match(x, k + @"[^\d]{0,6}(\d+(?:\.\d+)?)\s*(厘米|cm|毫米|mm)?", RegexOptions.IgnoreCase) is { Success: true } m ? double.Parse(m.Groups[1].Value) / (m.Groups[2].Value.ToLower() is "毫米" or "mm" ? 10 : 1) : null; var tb = V("上、?下"); var lr = V("左、?右"); double? t = tb ?? V("上"), b = tb ?? V("下"), l = lr ?? V("左"), r = lr ?? V("右"); if (V("(?:均为|各)") is { } all && t == null) t = b = l = r = all; if (t != null && b != null && l != null && r != null) A("paper", "纸张与页边距", (x.Contains("A4", StringComparison.OrdinalIgnoreCase) ? "A4，" : "") + Checker.MarginText(new() { Mt = t.Value / 2.54 * 72, Mb = b.Value / 2.54 * 72, Ml = l.Value / 2.54 * 72, Mr = r.Value / 2.54 * 72 }), ("t", $"{t}"), ("b", $"{b}"), ("l", $"{l}"), ("r", $"{r}")); }
        if (Regex.IsMatch(x, "正文|全文") || Line.IsMatch(x) && Font.IsMatch(x) && !x.Contains("标题"))
        {
            var seg = Regex.Match(x, "(正文|全文)[^；。]*") is { Success: true } g ? g.Value : x; seg = Regex.Replace(seg, "[，、][^，、]*标题.*", ""); if (Font.Match(seg) is { Success: true } f) A("font", "正文字体", f.Value, ("v", f.Value));
            if (Size.Match(seg) is { Success: true } z) { var v = z.Groups[1].Success ? z.Groups[1].Value : Cn.SizeName(double.Parse(z.Groups[2].Value)).Split('（')[0]; A("size", "正文字号", v, ("v", v)); }
            if (Line.Match(x) is { Success: true } w) { var v = w.Groups[2].Success ? "单倍" : w.Groups[1].Success || w.Groups[5].Success ? $"{double.Parse(w.Groups[1].Success ? w.Groups[1].Value : w.Groups[5].Value):0.##} 倍" : $"固定值 {(w.Groups[3].Success ? w.Groups[3] : w.Groups[4]).Value} 磅"; A("line", "正文行距", v, ("v", v)); }
        }
        if (Regex.Match(x, @"(一级|二级)标题[^；。]*") is { Success: true } hd && Font.Match(hd.Value) is { Success: true } hf) { var z = Size.Match(hd.Value); int lv = hd.Value[0] == '一' ? 1 : 2; A("head" + lv, hd.Groups[1].Value + "标题", hf.Value + (z.Success ? "，" + z.Value : ""), ("font", hf.Value), ("size", z.Success ? $"{(z.Groups[1].Success ? Cn.SizePt(z.Groups[1].Value) : double.Parse(z.Groups[2].Value)):0.#}" : "")); }
        if (Regex.Match(x, @"(?<!\d)((?:19|20)\d{2})\s*年度") is { Success: true } y && Regex.IsMatch(x, "申报|启动|组织|开展|征集|立项")) A("year", "年度", $"{y.Groups[1].Value} 年度", ("v", y.Groups[1].Value));
        if (Regex.Match(x, @"(总经费|经费|资助|预算|投资|金额)[^，。；]{0,16}?(不超过|不得超过|不高于|最高|上限为?|以内)\s*(\d[\d.,]*)\s*(亿元|万元|元)") is { Success: true } c && !x.Contains("间接费")) A("cap", "总经费上限", $"不超过 {c.Groups[3].Value} {c.Groups[4].Value}", ("v", $"{decimal.Parse(c.Groups[3].Value.Replace(",", "")) * (c.Groups[4].Value == "亿元" ? 100000000 : c.Groups[4].Value == "万元" ? 10000 : 1)}"));
        if (Regex.Match(x, @"(周期|期限|执行期|实施期)[^，。；]{0,10}?(不超过|不得超过|一般为|为|以内)\s*(\d+|[一二两三四五六七八九十]+)\s*(个月|年)") is { Success: true } pd) { int v = pd.Groups[3].Value == "两" ? 2 : Cn.Parse(pd.Groups[3].Value); if (v > 0) A("period", "实施周期", $"不超过 {v} {pd.Groups[4].Value}", ("m", (pd.Groups[4].Value == "年" ? v * 12 : v).ToString())); }
        if (Regex.IsMatch(x, "单位名称") && Regex.IsMatch(x, "公章|全称|一致|简称")) A("org", "申报单位名称", x.Contains("公章") ? "与单位公章一致" : "全文使用同一全称");
        if (Regex.IsMatch(x, "间接费用?") && Regex.Match(x, @"(\d+(?:\.\d+)?)\s*[%％]") is { Success: true } i) A("indirect", "间接费用比例", $"不超过{(x.Contains("直接费用") ? "直接费用" : "总经费")}的 {i.Groups[1].Value}%", ("v", i.Groups[1].Value), ("base", x.Contains("直接费用") ? "direct" : "total"));
        if (Regex.IsMatch(x, "(各|分)(科目|项).{0,6}(之和|合计|相加).{0,8}(一致|相等|等于)")) A("balance", "预算平衡", "分项合计等于总经费");
        if (Regex.Match(x, @"([\u4e00-\u9fa5]{2,8}?)(?:字数)?(?:控制在|不超过|不得超过|限|应在|不少于|不低于)\s*(?:约)?\s*(\d{2,6})\s*(?:个)?字(?!节)") is { Success: true } wd) { var nm = Regex.Replace(wd.Groups[1].Value, "^(项目|每篇|的|其中|中文)", ""); bool min = Regex.IsMatch(wd.Value, "不少于|不低于"); if (nm != "") A("words", $"{nm}字数", $"{wd.Groups[2].Value} 字{(min ? "以上" : "以内")}", ("sec", nm), (min ? "min" : "max", wd.Groups[2].Value), ("soft", x.Contains("左右") || x.Contains("约") ? "1" : "")); }
        if (Regex.IsMatch(x, "(附|提交|提供|报送)") && Regex.Matches(x, @"[\u4e00-\u9fa5]{0,6}?(合作协议|查新报告|承诺书|证明材料|检测报告|推荐函|推荐表|营业执照|资质证书|伦理审查[\u4e00-\u9fa5]{0,3}|身份证复印件|学历证书|获奖证书|汇总表|登记表|审计报告|委托书|成绩单)") is { Count: > 0 } at) { var ns = at.Select(m => m.Groups[1].Value).Distinct().ToList(); bool may = Regex.IsMatch(x, "鼓励|可以|自愿|如有"); A("attach", may ? "附件要求" : "必备附件", string.Join("、", ns), ("names", string.Join("、", ns)), ("soft", may ? Regex.Match(x, "鼓励提供|鼓励|可以|自愿|如有").Value : "")); }
        if (Regex.IsMatch(x, "(电话|联系方式|手机|邮箱).{0,8}(填写|完整|必填)")) A("contact", "联系方式", "联系电话必填");
        if (Regex.IsMatch(x, "修订|批注") && Regex.IsMatch(x, "不得|不应|删除|清除|不能|接受")) A("norev", "修订与批注", "不得保留");
        if (x.Contains("参考文献") && Regex.IsMatch(x, "连续|顺序")) A("refno", "参考文献", "编号连续");
        if (x.Contains("页码") && Regex.IsMatch(x, "编|标|插入|设置|须|应")) A("pageno", "页码", "应有页码");
        if (n == 0 && manual() < 12 && x.Length is >= 8 and <= 90 && Regex.IsMatch(x, "必须|应当|不得|须|严禁|不予|应(?!用|急|届|对)")) A("manual", "其他要求", Cn.Clip(x.TrimEnd('。', '；'), 40));
    }
    /// <summary>已确认的规则转成检查方案</summary>
    public static Scheme ToScheme(Template t, Scheme from)
    {
        var s = from.Clone(); s.Id = "s" + DateTime.Now.Ticks; s.Name = Path.GetFileNameWithoutExtension(t.Name); s.Desc = $"来自模板，含 {t.Confirmed.Count} 条已确认规则"; s.Builtin = false; s.Custom.RemoveAll(c => c.Kind is "指定年度");
        void Cr(string kind, string v, string note) { if (!s.Custom.Any(c => c.Kind == kind && c.Value == v)) s.Custom.Add(new() { Id = "c" + Guid.NewGuid().ToString("n")[..8], Kind = kind, Value = v, Note = note }); }
        foreach (var r in t.Rules.Where(r => t.Confirmed.Contains(r.Id))) switch (r.Type)
            {
                case "font" or "size" or "line": s.On[r.Type] = true; s.Params[r.Type] = r.Args["v"]; break;
                case "paper": s.On["margin"] = true; s.Params["margin"] = r.Args["t"] == r.Args["b"] && r.Args["l"] == r.Args["r"] ? $"{r.Args["t"]} / {r.Args["l"]}" : $"{r.Args["t"]} / {r.Args["b"]} / {r.Args["l"]} / {r.Args["r"]}"; break;
                case "year": Cr("指定年度", r.Args["v"], "来自模板：" + t.Name); break;
                case "attach": foreach (var n in r.Args["names"].Split('、')) Cr("必须出现的内容", n, "来自模板的附件要求"); break;
                case "balance" or "cap": s.On["sum"] = true; break; case "norev": s.On["comments"] = s.On["revisions"] = true; break; case "contact": s.On["blank"] = true; break; case "refno" or "tablehead" or "pageno": s.On[r.Type] = true; break;
            }
        return s;
    }
}
public sealed record Cmp(string Now, string Result, string? Note = null, Loc? Loc = null, string? Issue = null);

public sealed partial class Checker
{
    static readonly Regex Range = new(@"((?:19|20)\d{2})\s*[年./]\s*(\d{1,2})\s*月?\s*(?:\d{1,2}\s*日)?\s*(?:起)?\s*(?:至|到|—+|–+|-+|~|～)\s*(?:((?:19|20)\d{2})\s*[年./]\s*)(\d{1,2})");
    /// <summary>把一条模板规则与当前文档对照</summary>
    public Cmp Compare(TplRule r, IReadOnlyList<Issue> known)
    {
        string A(string k) => r.Args.GetValueOrDefault(k, ""); Issue? I(string rule, Func<Issue, bool>? f = null) => known.FirstOrDefault(i => i.Rule == rule && (f == null || f(i))); Loc Pl(Para p, int a = 0, int b = 0) => new(p.Id, a, b); Cmp Ask(string why) => new(why, "ask");
        switch (r.Type)
        {
            case "font" or "size" or "line":
                if (d.Kind != Kind.Docx || body.Count == 0) return Ask(d.Kind == Kind.Pdf ? "PDF 不保留这项设置" : "没有可供比较的正文");
                { var sc = new Scheme { On = new() { [r.Type] = true }, Params = new() { [r.Type] = A("v") } }; var l = new Checker(d, sc, lay).Run(StepId.Format); if (l.Count == 0) return new(A("v"), "ok", null, Pl(body[0], 0, 0)); var i = l[0]; var n = i.Quotes.Select(q => q.Loc.Para).Distinct().Count(); bool more = i.Quotes[^1].Text.Contains("（另有"); return new($"{(i.Quotes[0].Page > 0 ? $"第 {i.Quotes[0].Page} 页{(more ? "等多处" : "")}有 {n} 段为" : "")}{i.Before!.Split('（')[0]}", "bad", null, i.Quotes[0].Loc, I(r.Type)?.Id); }
            case "paper":
                if (d.Kind == Kind.Pdf) return Ask("PDF 不保留页边距设置"); if (d.Sects.Count == 0) return Ask("当前文件没有页面设置");
                { double V(string k) => double.TryParse(A(k), out var v) ? v : 0; bool Ok(double pt, double cm) => Math.Abs(pt / 72 * 2.54 - cm) < .06; var bad = d.Sects.FirstOrDefault(q => !q.Land && !(Ok(q.Mt, V("t")) && Ok(q.Mb, V("b")) && Ok(q.Ml, V("l")) && Ok(q.Mr, V("r")))); var q = bad ?? d.Sects[^1]; return new($"{Extractor.Paper(q.W, q.H)}，{MarginText(q)}", bad == null && (!r.Need.StartsWith("A4") || Extractor.Paper(q.W, q.H).StartsWith("A4")) ? "ok" : "bad", null, new(Special: "page:1"), I("margin")?.Id); }
            case "head1" or "head2":
                { int lv = r.Type[4] - '0'; var hs = d.Paras.Where(p => p.Outline == lv && p.Region == "body" && p.Cell == null && p.Text.Trim() != "").ToList(); if (d.Kind != Kind.Docx || hs.Count == 0) return Ask("没有识别到对应级别的标题"); double z = double.TryParse(A("size"), out var zz) ? zz : 0; bool Bad(Para p) => p.Runs.Any(x => x.Start >= 0 && x.Text.Any(Cn.IsCjk) && (FontKey(x.F.Ea) != FontKey(A("font")) || z > 0 && Math.Abs(x.F.Size - z) > .1)); string Nm(Para p) { var x = p.Runs.First(q => q.Start >= 0 && q.Text.Trim() != ""); return $"{x.F.Ea}，{Cn.SizeName(x.F.Size).Split('（')[0]}"; } var b = hs.Where(Bad).ToList(); return b.Count == 0 ? new(Nm(hs[0]), "ok", null, Pl(hs[0])) : new($"{(b.Count < hs.Count ? $"{hs.Count} 个标题中有 {b.Count} 个为" : "")}{Nm(b[0])}", "bad", null, Pl(b[0], 0, b[0].Text.Length)); }
            case "pageno": { var f = d.Sects.SelectMany(x => x.Foot.Concat(x.Head)).OfType<Para>().FirstOrDefault(p => p.Runs.Any(q => q.Field != null)); if (d.Kind != Kind.Docx) return Ask("请直接查看页面"); if (!d.HasPageField) return new("没有找到页码", "bad", null, new(Special: "page:1"), I("pageno")?.Id); var now = f == null ? "已有页码" : Extractor.PageFmt(f); return A("v") is "" ? new(now, "ok", null, new(Special: "page:2")) : new(now, Compact(now) == Compact(A("v")) ? "ok" : "bad", null, new(Special: "page:2")); }
            case "tablehead": if (I("tablehead") is { } th) return new($"{th.Quotes[0].Tail}无标题行", "bad", null, th.Quotes[0].Loc, th.Id); return new(d.Tables.Any(t => lay.Splits(t.Id).Count > 0) ? "跨页表格均已重复标题行" : "没有跨页表格", "ok", null, new(Special: "page:1"));
            case "year":
                { var l = text.SelectMany(p => Regex.Matches(p.Text, @"(?<!\d)((?:19|20)\d{2})\s*年度").Select(m => (P: p, M: m))).ToList(); if (l.Count == 0) return Ask("没有找到年度表述"); var b = l.FirstOrDefault(x => x.M.Groups[1].Value != A("v")); if (b.P == null) return new($"{A("v")} 年度", "ok", null, Pl(l[0].P, l[0].M.Index, l[0].M.Index + l[0].M.Length)); return new($"第 {lay.PageOf(b.P.Id, b.M.Index)} 页出现“{b.M.Value}”", "bad", null, Pl(b.P, b.M.Index, b.M.Index + b.M.Length), I("year")?.Id); }
            case "cap":
                { var cap = decimal.Parse(A("v")); var f = new List<(string N, decimal V, Loc L)>(); foreach (var p in text.Where(p => p.Cell == null)) if (Regex.Match(p.Text, @"(总经费|经费总额|总预算|预算总额|总投资|资金总额)[^。；\d]{0,8}?" + Amt) is { Success: true } m) { f.Add(("正文", V(m, 2), Pl(p, m.Groups[2].Index, m.Index + m.Length))); break; }
                    foreach (var t in Totals().Where(t => t.Unit != null)) { var c = t.Cols.FirstOrDefault(c => Regex.IsMatch(Compact(c.H.Text), "合计|总额|总经费|金额")); if (c.H == null) continue; var p = c.C.Paras.First(); f.Add(("预算表", c.V * UnitOf(t.Unit!), Pl(p, 0, p.Text.Length))); break; }
                    if (f.Count == 0) return Ask("没有找到总经费数额"); var now = string.Join("，", f.Select(x => $"{x.N} {Show(x.V, "万元")}")); var over = f.FirstOrDefault(x => x.V > cap); if (over.N != null) return new(now, "bad", null, over.L); if (f.Select(x => x.V).Distinct().Count() > 1) return new(now, "bad", "均未超过上限，但数额不一致", f[^1].L, I("sum")?.Id); return new(now, "ok", null, f[0].L); }
            case "period":
                { int max = int.Parse(A("m")); var l = text.SelectMany(p => Range.Matches(p.Text).Select(m => (P: p, M: m, Lab: p.Cell?.Row.Cells.TakeWhile(c => c != p.Cell).LastOrDefault()?.Text ?? p.Text))).Where(x => Regex.IsMatch(x.Lab, "起止|周期|期限|执行期|实施")).ToList(); if (l.Count == 0) return Ask("没有找到起止年限"); var (q, g, _) = l[0]; int G(int i) => int.Parse(g.Groups[i].Value); int ms = (G(3) - G(1)) * 12 + G(4) - G(2) + 1; return new($"{g.Groups[1].Value}年{g.Groups[2].Value}月至{g.Groups[3].Value}年{g.Groups[4].Value}月" + (ms % 12 == 0 ? $"，共 {ms / 12} 年" : $"，共 {ms} 个月"), ms <= max ? "ok" : "bad", null, Pl(q, g.Index, g.Index + g.Length)); }
            case "org":
                { if (I("custom:指定单位名称") is { } i) return new("出现" + string.Join("", i.Quotes.Select(q => q.Hit).OfType<string>().Distinct().Take(3).Select(x => $"“{x}”")) + "两种写法", "bad", null, i.Quotes[0].Loc, i.Id); var n = text.Select(p => Regex.Match(p.Text, @"(?:申报|承担|牵头|依托)单位[：:]\s*([\u4e00-\u9fa5（）()]{5,30})")).FirstOrDefault(m => m.Success)?.Groups[1].Value ?? text.Where(p => p.Cell != null && Regex.IsMatch(Compact(p.Text), "^(申报|承担|牵头|依托)单位(名称)?$")).Select(p => p.Cell!.Row.Cells.SkipWhile(c => c != p.Cell).Skip(1).FirstOrDefault()?.Text).FirstOrDefault(x => x?.Length >= 5); if (n == null) return Ask("没有找到申报单位名称"); foreach (var p in text) foreach (var (a, b) in Variants(p.Text, n)) return new($"“{n}”与“{p.Text[a..b]}”并存", "bad", null, Pl(p, a, b)); var fp = text.First(p => p.Text.Contains(n)); return new($"全文写作“{n}”", "ask", "是否与公章一致，需要您核对", Pl(fp, fp.Text.IndexOf(n), fp.Text.IndexOf(n) + n.Length)); }
            case "attach":
                { var ns = A("names").Split('、', StringSplitOptions.RemoveEmptyEntries); var all = string.Join("\n", live.Select(p => p.Text)); var miss = ns.Where(n => !all.Contains(n)).ToList(); var p = live.LastOrDefault(x => ns.Any(x.Text.Contains)); if (miss.Count > 0) return new($"文中没有提到{string.Join("、", miss)}", A("soft") != "" ? "ask" : "bad", A("soft") != "" ? $"“{A("soft")}”是否为必备，需要您判断" : null, p == null ? new(Special: "page:1") : Pl(p)); var files = Folder != null && Directory.Exists(Folder) ? Directory.EnumerateFiles(Folder).Select(f => Path.GetFileNameWithoutExtension(f)!).ToList() : []; var nof = ns.Count(n => !files.Any(f => f.Contains(n))); var hit = ns.First(p!.Text.Contains); return new($"文中列有 {ns.Length} 项{(nof > 0 ? "，未找到对应文件" : "，文件夹中均有对应文件")}", nof > 0 ? "ask" : "ok", A("soft") != "" ? $"“{A("soft")}”是否为必备，需要您判断" : nof > 0 ? "请确认附件文件已备齐" : null, Pl(p, p.Text.IndexOf(hit), p.Text.IndexOf(hit) + hit.Length)); }
            case "balance": { if (I("sum") is { } i) return new(i.Diff.LastOrDefault().Result ?? i.Title, "bad", null, i.Quotes[^1].Loc, i.Id); var t = Totals(); return t.Count == 0 ? Ask("没有找到带合计行的表格") : new("分项相加与合计一致", "ok", null, Pl(t[0].Cols[0].C.Paras.First())); }
            case "indirect":
                foreach (var t in Totals()) { var row = t.T.Rows.FirstOrDefault(x => x.Cells.Any(c => c.Text.Contains("间接费"))); if (row == null) continue; var c = t.Cols[0]; if (CellNum(t.T.At(row.Index, c.C.Col)) is not { } v || c.V <= v) continue; var bs = A("base") == "direct" ? c.V - v : c.V; var pc = v / bs * 100; var p = t.T.At(row.Index, c.C.Col)!.Paras.First(); return new($"{Cn.Money(v)} ÷ {Cn.Money(bs)} ≈ {pc:0.0}%", pc <= decimal.Parse(A("v")) ? "ok" : "bad", null, Pl(p, 0, p.Text.Length)); } return Ask("没有找到间接费用数额");
            case "words":
                { var key = A("sec"); var hd = live.FirstOrDefault(p => p.Outline > 0 && p.Text.Contains(key)) ?? live.FirstOrDefault(p => Regex.IsMatch(Compact(p.Text), $"^(项目|中文)?{Regex.Escape(key)}[：:]")); if (hd == null) return Ask($"没有找到“{key}”部分"); int cnt = 0; if (hd.Outline == 0) cnt = Compact(hd.Text).Length; else foreach (var p in live.SkipWhile(p => p != hd).Skip(1).TakeWhile(p => p.Outline == 0 || p.Outline > hd.Outline)) cnt += Compact(p.Text).Length; bool ok = (!r.Args.ContainsKey("max") || cnt <= int.Parse(A("max"))) && (!r.Args.ContainsKey("min") || cnt >= int.Parse(A("min"))); return new($"约 {cnt} 字", ok ? "ok" : A("soft") != "" ? "ask" : "bad", !ok && A("soft") != "" ? "“左右”为约数，未作硬性判断" : null, Pl(hd)); }
            case "contact": { if (I("blank", i => Regex.IsMatch(i.Title + i.Why, "电话|联系|手机|邮箱")) is { } i) return new("联系电话为空", "bad", null, i.Quotes[0].Loc, i.Id); var p = text.FirstOrDefault(p => Regex.IsMatch(p.Text, "电话|手机|联系方式")); return p == null ? Ask("没有找到联系电话") : new("已填写", "ok", null, Pl(p)); }
            case "norev": return d.Revs.Count + d.Comments.Count == 0 ? new("没有修订与批注", "ok", null, new(Special: "page:1")) : new($"{d.Revs.Count} 条修订，{d.Comments.Count} 条批注", "bad", null, I("revisions")?.Quotes[0].Loc ?? new(Special: "page:1"), I("revisions")?.Id);
            case "refno": { if (I("refno") is { } i) return new(i.Title.Contains("不连续") ? Regex.Match(i.Why, @"缺少 [^。]+").Value : i.Title, "bad", null, i.Quotes[0].Loc, i.Id); return refs.Count == 0 ? Ask("没有找到参考文献") : new("编号连续", "ok", null, new(refs.First())); }
            default: return Ask("需要您对照原文判断");
        }
    }
    /// <summary>已确认的依据规则参与检查；已由其他规则报告过的不重复列出</summary>
    IEnumerable<Issue> ByRef(IReadOnlyList<Issue> known)
    {
        foreach (var r in Ref!.Rules.Where(r => Ref.Confirmed.Contains(r.Id) && r.Type is not ("attach" or "manual"))) { var c = Compare(r, known); if (c.Result != "bad" || c.Issue != null) continue; var here = c.Loc?.Para > 0 && d.P(c.Loc.Para) is { } p ? Q(p, c.Loc.Start, c.Loc.End) : new Quote { Loc = c.Loc ?? new(Special: "page:1"), Text = c.Now }; var i = New("ref", StepId.Attach, Sev.Normal, $"不符合依据：{r.Item}", $"依据要求“{r.Need}”，当前为“{c.Now}”。{(c.Note != null ? c.Note + "。" : "")}", "请对照依据原文核对后修改。", $"依据文件：{Ref.Name}", FixMode.Manual, here, new Quote { Loc = new(Special: "ref"), Text = r.Source, Tail = "依据文件原文" }); i.Compare = false; yield return i; }
    }
}

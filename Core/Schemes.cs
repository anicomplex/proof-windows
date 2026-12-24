namespace Proof.Core;

public static class Rules
{
    public const string Auto = "以全文为准";
    public static readonly (string Id, string Name, RuleDef[] Rules)[] Groups =
    [
        ("layout", "版式检查", [
            new("font", "字体", "正文使用的中文字体", "正文字体", [Auto, "宋体", "仿宋", "仿宋_GB2312", "楷体"]),
            new("size", "字号", "正文字号是否统一", "正文字号", [Auto, "小四号", "四号", "三号", "五号"]),
            new("line", "行距", "段落行距是否统一", "行距", [Auto, "1.5 倍", "固定值 28 磅", "固定值 20 磅", "单倍"]),
            new("margin", "页边距", "上下 / 左右，单位 cm", "页边距", ["2.54 / 3.17", "3.7 / 2.8（公文）", "2.5 / 2.5"]),
            new("spacing", "段前段后", "段落间距是否统一"), new("heading", "标题层级", "标题编号与样式是否逐级使用"), new("pageno", "页码", "页码是否存在"),
            new("blankpage", "空白页", "是否有多余的空白页"), new("tablehead", "表格跨页", "续页是否重复标题行")]),
        ("complete", "内容完整性", [
            new("blank", "空白字段", "带标签但未填写的单元格，未列出的附件"), new("placeholder", "占位符", "“XX”“待补充”“请填写”等"), new("dup", "重复段落", "相同或近似的内容，在本机比对"),
            new("attach", "缺失附件", "需要提供通知文件"), new("signdate", "未填写签字日期", "签字栏日期为空")]),
        ("number", "数字一致性", [
            new("sum", "金额合计", "分项相加是否等于合计，全文金额是否一致"), new("percent", "百分比合计", "占比相加是否为 100%"), new("capital", "大小写金额", "大写与小写金额是否一致"),
            new("year", "年份", "年度表述是否前后一致"), new("dateorder", "日期顺序", "开始日期是否早于结束日期")]),
        ("privacy", "文档隐私", [
            new("author", "作者信息", "作者、上次修改者、公司"), new("comments", "批注", "未删除的批注"), new("revisions", "修订", "未接受或拒绝的修订"), new("hiddentext", "隐藏文字", "设为隐藏的文字"),
            new("hiddensheet", "隐藏工作表", "Excel 中隐藏的工作表"), new("extlink", "外部链接", "指向本机或内网的链接")]),
        ("academic", "学术规范", [
            new("latin", "学名斜体", "属名与种加词使用斜体"), new("unit", "数字与单位", "单位符号与数字写法统一"), new("refno", "参考文献编号", "编号连续且正文均有引用"), new("figref", "图表引用", "图表均在正文中提及")]),
    ];
    public static readonly string[] All = Groups.SelectMany(g => g.Rules).Select(r => r.Id).ToArray();
    static Dictionary<string, bool> Off(params string[] off) => All.ToDictionary(r => r, r => !off.Contains(r));
    static Dictionary<string, string> Par(string font = "宋体", string size = "小四号", string line = "1.5 倍", string margin = "2.54 / 3.17") => new() { ["font"] = font, ["size"] = size, ["line"] = line, ["margin"] = margin };
    public static List<Scheme> Builtin() =>
    [
        new() { Id = "general", Name = "通用办公", Desc = "通知、报告、总结等日常文件", Builtin = true, On = Off("latin", "refno", "figref", "signdate", "margin"), Params = Par(Auto, Auto, Auto) },
        new() { Id = "research", Name = "科研项目申报", Desc = "申报书、任务书、预算书", Builtin = true, On = Off(), Params = Par(), Custom = [
            new() { Id = "c1", Kind = "指定单位名称", Value = "青岚职业技术大学", Note = "全文单位名称须与公章一致" }, new() { Id = "c2", Kind = "指定年度", Value = "2027", Note = "申报年度", On = false }, new() { Id = "c3", Kind = "正则表达式", Value = @"\d{4}年度(?!贵州省)", Note = "查找其他年度表述，供人工核对", On = false }] },
        new() { Id = "thesis", Name = "学术论文", Desc = "学位论文、期刊投稿", Builtin = true, On = Off("capital", "signdate", "hiddensheet"), Params = Par(line: "固定值 20 磅"), Custom = [new() { Id = "c4", Kind = "必须出现的内容", Value = "参考文献", Note = "论文须包含参考文献章节" }] },
        new() { Id = "school", Name = "学校行政材料", Desc = "公文、通知、考核材料", Builtin = true, On = Off("latin", "refno", "figref", "margin"), Params = Par(Auto, Auto, Auto), Custom = [new() { Id = "c5", Kind = "禁用词", Value = "最好、第一、绝对", Note = "避免绝对化表述" }] },
        new() { Id = "finance", Name = "财务报销", Desc = "报销单、明细表、决算", Builtin = true, On = Off("latin", "refno", "figref", "heading", "blankpage", "dup", "margin"), Params = Par(Auto, Auto, Auto) },
        new() { Id = "custom", Name = "自定义方案", Desc = "从空白开始，按需启用规则", On = All.ToDictionary(r => r, r => r is "size" or "blank" or "placeholder" or "sum" or "year" or "author" or "revisions"), Params = Par(size: Auto) },
    ];
    /// <summary>按文件名推荐方案</summary>
    public static string Suggest(string name)
    {
        bool H(params string[] w) => w.Any(name.Contains); if (H("报销", "费用", "决算", "明细")) return "finance"; if (H("申报书", "任务书", "项目", "预算", "标书", "课题")) return "research"; if (H("论文", "毕业设计", "投稿", "综述")) return "thesis"; if (H("通知", "通报", "公告", "考核", "请示", "函", "办法")) return "school"; return Files.KindOf(name) == Kind.Xlsx ? "finance" : "general";
    }
}
public static class Files
{
    public static Kind KindOf(string name) => Path.GetExtension(name).ToLowerInvariant() switch { ".doc" or ".docx" or ".docm" or ".dot" or ".dotx" or ".wps" => Kind.Docx, ".xls" or ".xlsx" or ".xlsm" or ".csv" or ".et" => Kind.Xlsx, ".ppt" or ".pptx" or ".pptm" or ".dps" => Kind.Pptx, ".pdf" => Kind.Pdf, ".jpg" or ".jpeg" or ".png" or ".tif" or ".tiff" or ".bmp" or ".heic" or ".webp" => Kind.Img, _ => Kind.Other };
    public static string KindName(Kind k) => k switch { Kind.Docx => "Word 文档", Kind.Xlsx => "Excel 工作簿", Kind.Pptx => "PowerPoint 演示文稿", Kind.Pdf => "PDF 文档", Kind.Img => "图片", _ => "文件" };
    public static bool Supported(string name) => KindOf(name) is not (Kind.Img or Kind.Other);
    public static bool Legacy(string name) => Path.GetExtension(name).ToLowerInvariant() is ".doc" or ".dot" or ".xls" or ".ppt" or ".wps" or ".et" or ".dps";
    public static string Size(long b) => b >= 1 << 20 ? $"{b / 1048576.0:0.0} MB" : $"{Math.Max(1, b / 1024)} KB";
}

using System.Xml.Linq;
namespace Proof.Core;

public enum Kind { Docx, Xlsx, Pptx, Pdf, Img, Other }
public enum Sev { Critical, Normal, Advice }
/// <summary>Auto：确定性格式修复；Preview：预览并确认后修复；Manual：只能由用户核对，不提供自动修改</summary>
public enum FixMode { Auto, Preview, Manual }
public enum Status { Open, Fixed, Ignored, Always, Confirmed }
/// <summary>判断来源。Rule 以外的来源都属于辅助判断，必须附原文并标注“待人工确认”</summary>
public enum Src { Rule, Similar, LocalAi, OnlineAi }
public enum StepId { Structure, Format, Blank, Number, Table, Review, Privacy, Attach, Ai }

/* ── 文档模型：Word、Excel、PowerPoint、PDF 统一转换成段落与表格 ── */
public sealed record RunFmt
{
    public string Ea = "宋体", Latin = "Times New Roman";
    public double Size = 10.5;
    public bool B, I, U, Strike;
    public string? Color, Shade;
    /// <summary>0 正常，1 上标，2 下标</summary>
    public int Vert;
    /// <summary>0 无，1 插入，2 删除</summary>
    public int Rev;
    public bool Hidden;
}
public sealed class Run
{
    public string Text = "";
    public RunFmt F = new();
    /// <summary>在段落检查文本中的起点；删除线与隐藏文字为 -1</summary>
    public int Start = -1;
    public byte[]? Img; public double ImgW, ImgH;
    /// <summary>PAGE / NUMPAGES，由排版时填入</summary>
    public string? Field;
    public string? Note;
    /// <summary>1 分页符，2 Word 上次排版留下的分页位置</summary>
    public int Break;
}
public sealed record ParaFmt
{
    public string Jc = "left";
    /// <summary>单位均为 pt；*Chars 为字符数的百分之一</summary>
    public double Left, Right, First, Before, After;
    public double LeftChars = double.NaN, RightChars = double.NaN, FirstChars = double.NaN, BeforeLines = double.NaN, AfterLines = double.NaN;
    /// <summary>LineRule 为 auto 时 Line 是倍数，否则是 pt</summary>
    public double Line = 1; public string LineRule = "auto";
    public bool KeepNext, PageBreakBefore, SnapGrid = true, ContextSp;
    public List<(double Pos, string Al, bool Dots)> Tabs = [];
    public bool BottomBorder;
}
public abstract class Block { public int Sec; }
public sealed class Para : Block
{
    public int Id;
    public List<Run> Runs = [];
    /// <summary>检查文本：相当于接受全部修订、去掉隐藏文字后的内容</summary>
    public string Text = "";
    public ParaFmt P = new();
    public string? Label; public bool LabelTab = true;
    public int Outline; public string Style = "";
    public Cell? Cell;
    /// <summary>body / box / note / head</summary>
    public string Region = "body";
    public string Section = "";
    /// <summary>Excel 单元格引用，或幻灯片中的位置</summary>
    public string? Ref; public int Sheet = -1;
    public double? Num; public bool IsDate; public int StyleId; public string? NumFmt;
    /// <summary>PDF 字符位置：页码与页面坐标（px）</summary>
    public (int Page, float X, float Y, float W, float H)[]? Chars;
    public string Full => Label is { Length: > 0 } ? Label + Text : Text;
}
public sealed class Cell
{
    public Row Row = null!; public int Col, ColSpan = 1, RowSpan = 1;
    public List<Block> Blocks = [];
    public bool Merged, Wrap; public double[]? Pad; public string? Shade; public string VAlign = "top";
    /// <summary>上右下左边框宽度（px），0 为无</summary>
    public double[] Bd = [0.8, 0.8, 0.8, 0.8];
    public IEnumerable<Para> Paras => Blocks.SelectMany(b => b is Para p ? [p] : b is Table t ? t.Rows.SelectMany(r => r.Cells).SelectMany(c => c.Paras) : Enumerable.Empty<Para>());
    public string Text => string.Join("\n", Paras.Select(p => p.Text)).Trim();
}
public sealed class Row { public Table Table = null!; public int Index; public List<Cell> Cells = []; public double H; public bool Exact, Header, CantSplit; }
public sealed class Table : Block
{
    public int Id; public List<Row> Rows = []; public double[] Grid = [];
    public string? Caption; public double[] Pad = [0, 5.4, 0, 5.4]; public string Section = ""; public string Jc = "left"; public double Indent; public int Sheet = -1;
    public Cell? At(int r, int c) => r < 0 || r >= Rows.Count ? null : Rows[r].Cells.FirstOrDefault(x => c >= x.Col && c < x.Col + x.ColSpan);
}
public sealed class Shape { public double X, Y, W, H; public List<Block> Blocks = []; public byte[]? Img; public string? Fill; public string VAlign = "top"; }
public sealed class Slide { public List<Shape> Shapes = []; public string? Bg; public bool Hidden; }
public sealed class Sect
{
    public double W = 595.3, H = 841.9, Mt = 72, Mr = 90, Mb = 72, Ml = 90, Hd = 42.55, Fd = 49.6, Pitch;
    public bool TitlePg, Continuous; public int Cols = 1; public double ColGap = 21; public int? PgStart; public string PgFmt = "decimal";
    public List<Block> Head = [], Foot = [], Head1 = [], Foot1 = [];
    public bool Land => W > H;
}
public sealed record Comment(string Id, string Author, string Text, int Para, int Start, int End);
public sealed record Revision(string Type, string Text, int Para, int At, string Author);
public sealed class DocProps { public string Author = "", LastBy = "", Company = "", Manager = "", Title = ""; }
public sealed class Doc
{
    public Kind Kind; public string Name = "";
    public List<Block> Body = []; public List<Sect> Sects = []; public List<Slide> Slides = [];
    public List<Para> Paras = []; public List<Table> Tables = [];
    public DocProps Props = new();
    public List<Comment> Comments = []; public List<Revision> Revs = [];
    public List<(int Para, int At, string Text)> Hidden = [];
    public List<(string Target, int Para, string Text)> Links = [];
    public List<(string Name, bool Hidden)> Sheets = [];
    public Dictionary<int, List<Block>> Notes = [];
    public int Images; public bool HasPageField;
    public List<Skipped> Skipped = [];
    public int PdfPages; public (float W, float H)[] PdfSize = []; public IntPtr Pdf;
    Dictionary<int, Para>? map;
    public Para? P(int id) => (map ??= Paras.ToDictionary(p => p.Id)).GetValueOrDefault(id);
    public Table? T(int id) => Tables.FirstOrDefault(t => t.Id == id);
    /// <summary>修复时删去的文字，用于换算定位</summary>
    public List<(int Para, int Start, int Len)> Cuts = [];
}
public sealed record Skipped(string Name, string Reason);

/* ── 问题 ── */
/// <summary>定位：段落字符区间、表格行，或 props / sheet:名称 等特殊位置</summary>
public sealed record Loc(int Para = -1, int Start = 0, int End = 0, int Table = -1, int Row = -1, string? Special = null);
public sealed class Quote { public Loc Loc = new(); public string Text = "", Tail = "", Label = ""; public string? Hit; public int Page; }
public sealed class Issue
{
    public string Id = "", Rule = "", Title = "", Where = "", Why = "", Advice = "", Basis = "";
    public StepId Step; public Sev Sev; public FixMode Fix = FixMode.Manual; public Src Source = Src.Rule;
    public int Page; public List<Quote> Quotes = [];
    public string? Before, After, FixedNote; public bool Compare;
    public List<(string Name, string A, string B, string Result, bool Same)> Diff = [];
    /// <summary>预览修复时逐条列出的改动</summary>
    public List<(string Group, Loc Loc, string Kind, string Text)> Changes = [];
    public Action<Pkg, Doc>? Apply;
    /// <summary>应用顺序：格式 0，接受修订 1，删除文字 2</summary>
    public int Order;
}

/* ── 方案与模板 ── */
public sealed record RuleDef(string Id, string Name, string Hint, string? ParamLabel = null, string[]? Options = null);
public sealed class CustomRule { public string Id { get; set; } = ""; public string Kind { get; set; } = "禁用词"; public string Value { get; set; } = ""; public string Note { get; set; } = ""; public bool On { get; set; } = true; public CustomRule Clone() => (CustomRule)MemberwiseClone(); }
public sealed class Scheme
{
    public string Id { get; set; } = ""; public string Name { get; set; } = ""; public string Desc { get; set; } = ""; public bool Builtin { get; set; }
    public Dictionary<string, bool> On { get; set; } = []; public Dictionary<string, string> Params { get; set; } = []; public List<CustomRule> Custom { get; set; } = [];
    public bool Is(string rule) => On.GetValueOrDefault(rule);
    public Scheme Clone() => new() { Id = Id, Name = Name, Desc = Desc, On = new(On), Params = new(Params), Custom = Custom.Select(c => c.Clone()).ToList() };
}
public sealed class TplRule { public string Id { get; set; } = ""; public string Type { get; set; } = ""; public string Item { get; set; } = ""; public string Need { get; set; } = ""; public string Source { get; set; } = ""; public Dictionary<string, string> Args { get; set; } = []; }
public sealed class Template { public string Id { get; set; } = ""; public string Name { get; set; } = ""; public string Kind { get; set; } = ""; public List<TplRule> Rules { get; set; } = []; public List<string> Confirmed { get; set; } = []; public List<string> Excluded { get; set; } = []; }

/// <summary>排版结果中规则需要的部分</summary>
public interface ILayoutInfo
{
    int PageCount { get; }
    int PageOf(int para, int offset);
    /// <summary>表格跨页时，返回续页首行的行号与所在页</summary>
    List<(int Row, int Page)> Splits(int table);
    int TablePage(int table, int row);
    IReadOnlyList<int> BlankPages { get; }
}
public sealed class LockedException(bool wrong) : Exception(wrong ? "密码不正确，请重试" : "需要密码") { public bool Wrong = wrong; }
public sealed class BadFileException(string msg, string hint) : Exception(msg) { public string Hint = hint; }

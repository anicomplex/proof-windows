using System.Net;
using System.Text;
using System.IO.Compression;
namespace Proof.Core;

/// <summary>报告内容。预览、PDF、Word 和网页都由同一份内容生成。</summary>
public sealed record Sp(string T, bool B = false, string? C = null, double Size = 0);
public abstract record RB;
public sealed record RHead(string Left, string Right) : RB;
public sealed record RPara(List<Sp> S, double Size = 9, double Before = 0, double After = 0, bool H = false, bool Foot = false) : RB;
public sealed record RCell(List<List<Sp>> L, bool Th = false, int Span = 1, bool Right = false);
public sealed record RTable(double[] W, bool Header, List<List<RCell>> Rows) : RB;
public sealed record RList(List<string> L) : RB;

public static class Report
{
    const string Crit = "B23B34", Warn = "8A5A0B", Info = "2B62A8", Mute = "5D6A70";
    public static readonly string[] StatusName = ["待处理", "已修复", "已忽略", "始终忽略", "已确认"], SevName = ["严重", "一般", "建议"];
    static string Stamp(DateTime t) => $"{t.Year}年{t.Month}月{t.Day}日 {t:HH:mm}";
    static RCell C(string t, bool th = false, int span = 1, bool right = false) => new([[new(t, th)]], th, span, right);
    static RPara P(string t, double size = 9, double before = 0, bool h = false, double after = 0) => new([new(t, h)], size, before, after, h);
    const string FootText = "本报告由软件辅助生成，仅反映已检查的项目。金额、日期、单位名称与学术内容请以人工核对为准。";
    public static List<RB> One(string file, string scheme, int score, string? refName, string methods, DateTime at, List<(Issue I, Status S)> all, List<Skipped> skipped, bool quote, bool ignored, bool skip)
    {
        int N(params Status[] s) => all.Count(x => s.Contains(x.S)); var l = all.Where(x => ignored || x.S is not (Status.Ignored or Status.Always)).ToList(); var b = new List<RB> { new RHead("交稿 Proof", Stamp(at)), P("文档检查报告", 15, 12, true, 6) };
        b.Add(new RTable([63, 180, 63, 154], false, [[C("文档", true), C(file, span: 3)], [C("检查方案", true), C(scheme), C("质量评分", true), C(score.ToString())], [C("检查依据", true), C(refName ?? "未附通知或模板"), C("检查方式", true), C(methods)]]));
        b.Add(P($"共发现 {all.Count} 个问题，其中严重 {all.Count(x => x.I.Sev == Sev.Critical)} 项。已修复 {N(Status.Fixed)} 项，已确认 {N(Status.Confirmed)} 项，已忽略 {N(Status.Ignored, Status.Always)} 项，待处理 {N(Status.Open)} 项。", 9, 9)); b.Add(P("问题明细", 10.5, 12, true, 4));
        if (l.Count == 0) b.Add(P("已检查的项目均未发现问题。"));
        else b.Add(new RTable([38, 366, 56], true, [[C("级别", true), C("问题", true), C("状态", true)], .. l.Select(x => { var i = x.I; var body = new List<List<Sp>> { new() { new(i.Title, true), new("　" + i.Where, false, Mute) } }; if (quote) body.AddRange(i.Quotes.Select(q => new List<Sp> { new($"“{q.Text}”", false, "444444") })); body.Add([new((i.Source != Src.Rule ? "辅助判断，待人工确认。" : "") + i.Advice)]); return new List<RCell> { new([[new(SevName[(int)i.Sev], false, i.Sev == Sev.Critical ? Crit : i.Sev == Sev.Normal ? Warn : Info)]]), new(body), C(StatusName[(int)x.S]) }; })]));
        if (skip && skipped.Count > 0) { b.Add(P("未检查项目", 10.5, 12, true, 4)); b.Add(new RList(skipped.Select(x => $"{x.Name}：{x.Reason}").ToList())); }
        b.Add(new RPara([new(FootText, false, Mute)], 9, 14, 0, false, true)); return b;
    }
    public static List<RB> Batch(DateTime at, string scheme, List<(string File, string Result, int[]? N)> rows) =>
    [
        new RHead("交稿 Proof", Stamp(at)), P("批量检查报告", 15, 12, true, 4), P($"共 {rows.Count} 个文件，完成检查 {rows.Count(r => r.N != null)} 个。方案：{scheme}。", 9, 0, false, 8),
        new RTable([260, 80, 40, 40, 40], true, [[C("文件", true), C("结果", true), C("严重", true), C("一般", true), C("建议", true)], .. rows.Select(r => new List<RCell> { C(r.File), C(r.Result), C(r.N?[0].ToString() ?? "–", right: true), C(r.N?[1].ToString() ?? "–", right: true), C(r.N?[2].ToString() ?? "–", right: true) })]),
        new RPara([new(FootText, false, Mute)], 9, 14, 0, false, true),
    ];
    public static string Text(List<RB> l)
    {
        var s = new StringBuilder(); foreach (var b in l) switch (b) { case RHead h: s.AppendLine($"{h.Left}　{h.Right}").AppendLine(); break; case RPara p: s.AppendLine(string.Concat(p.S.Select(x => x.T))); if (p.H) s.AppendLine(); break; case RList r: foreach (var x in r.L) s.AppendLine("· " + x); s.AppendLine(); break; case RTable t: foreach (var r in t.Rows) s.AppendLine(string.Join("\t", r.Select(c => string.Join("\n\t", c.L.Select(x => string.Concat(x.Select(y => y.T))))))); s.AppendLine(); break; }
        return s.ToString();
    }

    /* ── 网页 ── */
    public static string Html(List<RB> l, byte[]? logo, string title)
    {
        static string E(string t) => WebUtility.HtmlEncode(t); static string S(List<Sp> l) => string.Concat(l.Select(x => { var t = E(x.T); if (x.B) t = $"<b>{t}</b>"; return x.C != null ? $"<span style=\"color:#{x.C}\">{t}</span>" : t; }));
        var s = new StringBuilder($"<!DOCTYPE html><html lang=\"zh-CN\"><head><meta charset=\"utf-8\"><meta name=\"viewport\" content=\"width=device-width,initial-scale=1\"><title>{E(title)}</title><style>body{{font:14px/1.65 'Segoe UI','Microsoft YaHei',sans-serif;color:#1b1b1b;max-width:760px;margin:32px auto;padding:0 20px}}.hd{{display:flex;align-items:center;gap:8px;border-bottom:1px solid #1b1b1b;padding-bottom:8px}}.hd span{{flex:1}}h1{{font-size:22px;margin:18px 0 10px}}h2{{font-size:16px;margin:20px 0 8px}}p{{margin:0 0 8px}}table{{border-collapse:collapse;width:100%;margin-bottom:12px}}td,th{{border:1px solid #c9d1d4;padding:5px 9px;text-align:left;vertical-align:top;overflow-wrap:anywhere}}th{{background:#f3f6f7;font-weight:600;white-space:nowrap}}.r{{text-align:right}}.ft{{border-top:1px solid #c9d1d4;padding-top:8px;margin-top:22px}}@media print{{body{{margin:0 auto}}tr{{break-inside:avoid}}}}</style></head><body>");
        foreach (var b in l) switch (b)
            {
                case RHead h: s.Append($"<div class=\"hd\">{(logo != null ? $"<img alt=\"\" width=\"20\" height=\"20\" src=\"data:image/png;base64,{Convert.ToBase64String(logo)}\">" : "")}<span>{E(h.Left)}</span>{E(h.Right)}</div>"); break;
                case RPara p: s.Append(p.H ? p.Size > 12 ? $"<h1>{E(p.S[0].T)}</h1>" : $"<h2>{E(p.S[0].T)}</h2>" : $"<p{(p.Foot ? " class=\"ft\"" : "")}>{S(p.S)}</p>"); break; case RList r: s.Append("<ul>" + string.Concat(r.L.Select(x => $"<li>{E(x)}</li>")) + "</ul>"); break;
                case RTable t: s.Append("<table>"); foreach (var r in t.Rows) { s.Append("<tr>"); foreach (var c in r) s.Append($"<{(c.Th ? "th" : "td")}{(c.Span > 1 ? $" colspan=\"{c.Span}\"" : "")}{(c.Right ? " class=\"r\"" : "")}>{string.Join("<br>", c.L.Select(S))}</{(c.Th ? "th" : "td")}>"); s.Append("</tr>"); } s.Append("</table>"); break;
            }
        return s.Append("</body></html>").ToString();
    }

    /* ── Word ── */
    const string W = "http://schemas.openxmlformats.org/wordprocessingml/2006/main", RT = "http://schemas.openxmlformats.org/officeDocument/2006/relationships", Hd = "<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>\n";
    public static byte[] Docx(List<RB> l, byte[]? logo)
    {
        static string E(string t) => System.Security.SecurityElement.Escape(new string(t.Where(c => c >= ' ' || c == '\t').ToArray())); static string R(Sp x, double size) => $"<w:r><w:rPr>{(x.B ? "<w:b/>" : "")}{(x.C != null ? $"<w:color w:val=\"{x.C}\"/>" : "")}<w:sz w:val=\"{(x.Size > 0 ? x.Size : size) * 2:0}\"/></w:rPr>{string.Join("<w:tab/>", x.T.Split('\t').Select(t => t == "" ? "" : $"<w:t xml:space=\"preserve\">{E(t)}</w:t>"))}</w:r>";
        static string P(string runs, double before = 0, double after = 0, string extra = "", string jc = "") => $"<w:p><w:pPr>{extra}<w:spacing w:before=\"{before * 20:0}\" w:after=\"{after * 20:0}\" w:line=\"232\" w:lineRule=\"auto\"/>{jc}</w:pPr>{runs}</w:p>";
        var s = new StringBuilder(); string Bd(string side, string c, int sz = 4) => $"<w:{side} w:val=\"single\" w:sz=\"{sz}\" w:space=\"4\" w:color=\"{c}\"/>"; const string pic = "http://schemas.openxmlformats.org/drawingml/2006/picture", a = "http://schemas.openxmlformats.org/drawingml/2006/main";
        foreach (var b in l) switch (b)
            {
                case RHead h: s.Append(P((logo != null ? $"<w:r><w:drawing><wp:inline xmlns:wp=\"http://schemas.openxmlformats.org/drawingml/2006/wordprocessingDrawing\" distT=\"0\" distB=\"0\" distL=\"0\" distR=\"0\"><wp:extent cx=\"177800\" cy=\"177800\"/><wp:docPr id=\"1\" name=\"交稿\"/><a:graphic xmlns:a=\"{a}\"><a:graphicData uri=\"{pic}\"><pic:pic xmlns:pic=\"{pic}\"><pic:nvPicPr><pic:cNvPr id=\"1\" name=\"logo.png\"/><pic:cNvPicPr/></pic:nvPicPr><pic:blipFill><a:blip r:embed=\"rId9\"/><a:stretch><a:fillRect/></a:stretch></pic:blipFill><pic:spPr><a:xfrm><a:off x=\"0\" y=\"0\"/><a:ext cx=\"177800\" cy=\"177800\"/></a:xfrm><a:prstGeom prst=\"rect\"><a:avLst/></a:prstGeom></pic:spPr></pic:pic></a:graphicData></a:graphic></wp:inline></w:drawing></w:r>" : "") + R(new($" {h.Left}\t{h.Right}"), 9), 0, 0, $"<w:pBdr>{Bd("bottom", "1B1B1B")}</w:pBdr><w:tabs><w:tab w:val=\"right\" w:pos=\"9200\"/></w:tabs>")); break;
                case RPara p: s.Append(P(string.Concat(p.S.Select(x => R(x, p.Size))), p.Before, p.After, (p.H ? "<w:keepNext/>" : "") + (p.Foot ? $"<w:pBdr>{Bd("top", "C9D1D4")}</w:pBdr>" : ""))); break;
                case RList r: foreach (var x in r.L) s.Append(P(R(new("•\t" + x), 9), 0, 1, "<w:tabs><w:tab w:val=\"left\" w:pos=\"280\"/></w:tabs>", "<w:ind w:left=\"280\" w:hanging=\"280\"/>")); break;
                case RTable t:
                    s.Append($"<w:tbl><w:tblPr><w:tblW w:w=\"{t.W.Sum() * 20:0}\" w:type=\"dxa\"/><w:tblBorders>{string.Concat(new[] { "top", "left", "bottom", "right", "insideH", "insideV" }.Select(x => $"<w:{x} w:val=\"single\" w:sz=\"4\" w:space=\"0\" w:color=\"C9D1D4\"/>"))}</w:tblBorders><w:tblLayout w:type=\"fixed\"/><w:tblCellMar><w:top w:w=\"50\" w:type=\"dxa\"/><w:left w:w=\"110\" w:type=\"dxa\"/><w:bottom w:w=\"50\" w:type=\"dxa\"/><w:right w:w=\"110\" w:type=\"dxa\"/></w:tblCellMar></w:tblPr><w:tblGrid>{string.Concat(t.W.Select(w => $"<w:gridCol w:w=\"{w * 20:0}\"/>"))}</w:tblGrid>");
                    foreach (var (r, ri) in t.Rows.Select((r, i) => (r, i))) { int col = 0; s.Append($"<w:tr><w:trPr><w:cantSplit/>{(t.Header && ri == 0 ? "<w:tblHeader/>" : "")}</w:trPr>"); foreach (var c in r) { var w = t.W.Skip(col).Take(c.Span).Sum(); col += c.Span; s.Append($"<w:tc><w:tcPr><w:tcW w:w=\"{w * 20:0}\" w:type=\"dxa\"/>{(c.Span > 1 ? $"<w:gridSpan w:val=\"{c.Span}\"/>" : "")}{(c.Th ? "<w:shd w:val=\"clear\" w:color=\"auto\" w:fill=\"F3F6F7\"/>" : "")}</w:tcPr>{string.Concat(c.L.Select(x => P(string.Concat(x.Select(y => R(y, 9))), 0, 0, "", c.Right ? "<w:jc w:val=\"right\"/>" : "")))}</w:tc>"); } s.Append("</w:tr>"); }
                    s.Append("</w:tbl>"); if (b != l[^1] && l[l.IndexOf(b) + 1] is RTable) s.Append(P("")); break;
            }
        s.Append("<w:sectPr><w:footerReference w:type=\"default\" r:id=\"rId2\"/><w:pgSz w:w=\"11906\" w:h=\"16838\"/><w:pgMar w:top=\"1200\" w:right=\"1350\" w:bottom=\"1200\" w:left=\"1350\" w:header=\"720\" w:footer=\"640\" w:gutter=\"0\"/></w:sectPr>");
        string Fld(string f) => $"<w:r><w:rPr><w:sz w:val=\"16\"/></w:rPr><w:fldChar w:fldCharType=\"begin\"/></w:r><w:r><w:instrText xml:space=\"preserve\"> {f} </w:instrText></w:r><w:r><w:fldChar w:fldCharType=\"separate\"/></w:r><w:r><w:rPr><w:sz w:val=\"16\"/></w:rPr><w:t>1</w:t></w:r><w:r><w:fldChar w:fldCharType=\"end\"/></w:r>"; var ty = "application/vnd.openxmlformats-officedocument.wordprocessingml.";
        var parts = new Dictionary<string, object>
        {
            ["[Content_Types].xml"] = Hd + $"<Types xmlns=\"http://schemas.openxmlformats.org/package/2006/content-types\"><Default Extension=\"rels\" ContentType=\"application/vnd.openxmlformats-package.relationships+xml\"/><Default Extension=\"xml\" ContentType=\"application/xml\"/><Default Extension=\"png\" ContentType=\"image/png\"/><Override PartName=\"/word/document.xml\" ContentType=\"{ty}document.main+xml\"/><Override PartName=\"/word/styles.xml\" ContentType=\"{ty}styles+xml\"/><Override PartName=\"/word/footer1.xml\" ContentType=\"{ty}footer+xml\"/></Types>",
            ["_rels/.rels"] = Hd + $"<Relationships xmlns=\"http://schemas.openxmlformats.org/package/2006/relationships\"><Relationship Id=\"rId1\" Type=\"{RT}/officeDocument\" Target=\"word/document.xml\"/></Relationships>",
            ["word/document.xml"] = Hd + $"<w:document xmlns:w=\"{W}\" xmlns:r=\"{RT}\"><w:body>{s}</w:body></w:document>",
            ["word/_rels/document.xml.rels"] = Hd + $"<Relationships xmlns=\"http://schemas.openxmlformats.org/package/2006/relationships\"><Relationship Id=\"rId1\" Type=\"{RT}/styles\" Target=\"styles.xml\"/><Relationship Id=\"rId2\" Type=\"{RT}/footer\" Target=\"footer1.xml\"/>{(logo != null ? $"<Relationship Id=\"rId9\" Type=\"{RT}/image\" Target=\"media/logo.png\"/>" : "")}</Relationships>",
            ["word/styles.xml"] = Hd + $"<w:styles xmlns:w=\"{W}\"><w:docDefaults><w:rPrDefault><w:rPr><w:rFonts w:ascii=\"微软雅黑\" w:hAnsi=\"微软雅黑\" w:eastAsia=\"微软雅黑\" w:cs=\"Arial\"/><w:color w:val=\"1B1B1B\"/><w:sz w:val=\"18\"/><w:lang w:val=\"en-US\" w:eastAsia=\"zh-CN\"/></w:rPr></w:rPrDefault><w:pPrDefault/></w:docDefaults><w:style w:type=\"paragraph\" w:default=\"1\" w:styleId=\"a\"><w:name w:val=\"Normal\"/></w:style></w:styles>",
            ["word/footer1.xml"] = Hd + $"<w:ftr xmlns:w=\"{W}\"><w:p><w:pPr><w:jc w:val=\"center\"/></w:pPr>{Fld("PAGE")}<w:r><w:rPr><w:sz w:val=\"16\"/></w:rPr><w:t xml:space=\"preserve\"> / </w:t></w:r>{Fld("NUMPAGES")}</w:p></w:ftr>",
        };
        if (logo != null) parts["word/media/logo.png"] = logo; var ms = new MemoryStream(); using (var z = new ZipArchive(ms, ZipArchiveMode.Create, true)) foreach (var (k, v) in parts) { using var o = z.CreateEntry(k, CompressionLevel.Optimal).Open(); o.Write(v as byte[] ?? Encoding.UTF8.GetBytes((string)v)); } return ms.ToArray();
    }
}

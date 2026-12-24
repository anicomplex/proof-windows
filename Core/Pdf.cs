using System.Runtime.InteropServices;
using System.Text;
namespace Proof.Core;

/// <summary>PDFium 封装。PDFium 不支持并发，所有调用经同一把锁。</summary>
public static class Pdf
{
    const string L = "pdfium"; static readonly object gate = new(); static bool init;
    [DllImport(L)] static extern void FPDF_InitLibrary();
    [DllImport(L)] static extern IntPtr FPDF_LoadMemDocument64(IntPtr data, nuint size, byte[]? pw);
    [DllImport(L)] static extern uint FPDF_GetLastError();
    [DllImport(L)] static extern int FPDF_GetPageCount(IntPtr d);
    [DllImport(L)] static extern IntPtr FPDF_LoadPage(IntPtr d, int i);
    [DllImport(L)] static extern void FPDF_ClosePage(IntPtr p);
    [DllImport(L)] static extern void FPDF_CloseDocument(IntPtr d);
    [DllImport(L)] static extern float FPDF_GetPageWidthF(IntPtr p);
    [DllImport(L)] static extern float FPDF_GetPageHeightF(IntPtr p);
    [DllImport(L)] static extern IntPtr FPDFText_LoadPage(IntPtr p);
    [DllImport(L)] static extern void FPDFText_ClosePage(IntPtr t);
    [DllImport(L)] static extern int FPDFText_CountChars(IntPtr t);
    [DllImport(L)] static extern uint FPDFText_GetUnicode(IntPtr t, int i);
    [DllImport(L)] static extern double FPDFText_GetFontSize(IntPtr t, int i);
    [DllImport(L)] static extern int FPDFText_GetCharBox(IntPtr t, int i, out double l, out double r, out double b, out double top);
    [DllImport(L)] static extern int FPDF_DeviceToPage(IntPtr p, int sx, int sy, int w, int h, int rot, int dx, int dy, out double x, out double y);
    [DllImport(L)] static extern int FPDF_PageToDevice(IntPtr p, int sx, int sy, int w, int h, int rot, double x, double y, out int dx, out int dy);
    [DllImport(L)] static extern IntPtr FPDFBitmap_CreateEx(int w, int h, int fmt, IntPtr scan, int stride);
    [DllImport(L)] static extern int FPDFBitmap_FillRect(IntPtr b, int x, int y, int w, int h, uint c);
    [DllImport(L)] static extern void FPDFBitmap_Destroy(IntPtr b);
    [DllImport(L)] static extern void FPDF_RenderPageBitmap(IntPtr b, IntPtr p, int x, int y, int w, int h, int rot, int flags);
    [DllImport(L)] static extern uint FPDF_GetMetaText(IntPtr d, [MarshalAs(UnmanagedType.LPStr)] string tag, byte[]? buf, uint len);
    [DllImport(L)] static extern int FPDFPage_GetAnnotCount(IntPtr p);
    [DllImport(L)] static extern IntPtr FPDFPage_GetAnnot(IntPtr p, int i);
    [DllImport(L)] static extern int FPDFAnnot_GetSubtype(IntPtr a);
    [DllImport(L)] static extern uint FPDFAnnot_GetStringValue(IntPtr a, [MarshalAs(UnmanagedType.LPStr)] string key, byte[]? buf, uint len);
    [DllImport(L)] static extern void FPDFPage_CloseAnnot(IntPtr a);
    [DllImport(L)] static extern int FPDFPage_CountObjects(IntPtr p);
    [DllImport(L)] static extern IntPtr FPDFPage_GetObject(IntPtr p, int i);
    [DllImport(L)] static extern int FPDFText_IsGenerated(IntPtr t, int i);
    [DllImport(L)] static extern int FPDFPageObj_GetType(IntPtr o);

    /// <summary>持有已打开的文档；数据内存在关闭时释放</summary>
    public sealed class Handle : IDisposable
    {
        internal IntPtr D, Mem; public int Pages; public (float W, float H)[] Size = [];
        public void Dispose() { lock (gate) { if (D != 0) { FPDF_CloseDocument(D); Marshal.FreeHGlobal(Mem); D = 0; } } GC.SuppressFinalize(this); }
        ~Handle() => Dispose();
    }
    public static Handle Open(byte[] data, string? pw)
    {
        lock (gate)
        {
            if (!init) { FPDF_InitLibrary(); init = true; }
            var mem = Marshal.AllocHGlobal(data.Length); Marshal.Copy(data, 0, mem, data.Length); var d = FPDF_LoadMemDocument64(mem, (nuint)data.Length, pw == null ? null : Encoding.UTF8.GetBytes(pw + "\0"));
            if (d == 0) { var e = FPDF_GetLastError(); Marshal.FreeHGlobal(mem); if (e == 4) throw new LockedException(!string.IsNullOrEmpty(pw)); throw new BadFileException("文件不完整，无法读取文档结构", "文件可能没有下载完整。请重新获取原文件，或用原软件打开并另存一份后再检查。"); }
            var h = new Handle { D = d, Mem = mem, Pages = FPDF_GetPageCount(d) }; h.Size = new (float, float)[h.Pages]; for (int i = 0; i < h.Pages; i++) { var p = FPDF_LoadPage(d, i); h.Size[i] = p == 0 ? (595, 842) : (FPDF_GetPageWidthF(p), FPDF_GetPageHeightF(p)); if (p != 0) FPDF_ClosePage(p); }
            if (h.Pages == 0) throw new BadFileException("文件中没有页面", "请重新导出 PDF 后再检查。"); return h;
        }
    }
    static string Meta(IntPtr d, string t) { var n = FPDF_GetMetaText(d, t, null, 0); if (n <= 2) return ""; var b = new byte[n]; FPDF_GetMetaText(d, t, b, n); return Encoding.Unicode.GetString(b, 0, (int)n - 2).Trim(); }
    /// <summary>BGRA 像素</summary>
    public static byte[] Render(Handle h, int page, int w, int ht)
    {
        var buf = new byte[w * ht * 4]; lock (gate) { if (h.D == 0) return buf; var p = FPDF_LoadPage(h.D, page); var g = GCHandle.Alloc(buf, GCHandleType.Pinned); var b = FPDFBitmap_CreateEx(w, ht, 4, g.AddrOfPinnedObject(), w * 4); FPDFBitmap_FillRect(b, 0, 0, w, ht, 0xFFFFFFFF); if (p != 0) { FPDF_RenderPageBitmap(b, p, 0, 0, w, ht, 0, 1); FPDF_ClosePage(p); } FPDFBitmap_Destroy(b); g.Free(); } return buf;
    }
    sealed class Line { public StringBuilder T = new(); public List<(int, float, float, float, float)> C = []; public float L = 1e9f, R, Top = 1e9f, Bot; public double Size; public int Page; }
    static readonly System.Text.RegularExpressions.Regex Starts = new(@"^\s*(第[一二三四五六七八九十\d]+[条章节]|[一二三四五六七八九十]+、|[（(][一二三四五六七八九十\d]+[）)]|\d+[.、．])"), Digits = new(@"[\d\s]+"), PageNo = new(@"^[-—–\s]*(第\s*)?\d+\s*(页)?([\s,，/]*(共|of)?\s*\d+\s*(页)?)?[-—–\s]*$");
    public static Doc Read(Handle h, Action? tick = null)
    {
        const float Q = 96f / 72; var d = new Doc { Kind = Kind.Pdf, PdfPages = h.Pages, PdfSize = h.Size }; d.Sects.Add(new()); var lines = new List<Line>();
        lock (gate) d.Props = new() { Author = Meta(h.D, "Author"), Title = Meta(h.D, "Title") };
        for (int pg = 0; pg < h.Pages; pg++) lock (gate)
            {
                tick?.Invoke(); var p = FPDF_LoadPage(h.D, pg); if (p == 0) { d.Skipped.Add(new($"第 {pg + 1} 页", "页面损坏，未能读取")); continue; } var t = FPDFText_LoadPage(p); int n = FPDFText_CountChars(t); Line? cur = null; var (pw, ph) = h.Size[pg];
                for (int i = 0; i < FPDFPage_CountObjects(p); i++) if (FPDFPageObj_GetType(FPDFPage_GetObject(p, i)) == 3) d.Images++;
                for (int i = 0; i < FPDFPage_GetAnnotCount(p); i++) { var a = FPDFPage_GetAnnot(p, i); int st = FPDFAnnot_GetSubtype(a); if (st is 1 or 3 or 8 or 9 or 10 or 11 or 12) { string S(string key) { var m = FPDFAnnot_GetStringValue(a, key, null, 0); if (m <= 2) return ""; var b = new byte[m]; FPDFAnnot_GetStringValue(a, key, b, m); return Encoding.Unicode.GetString(b, 0, (int)m - 2); } d.Comments.Add(new(d.Comments.Count.ToString(), S("T"), S("Contents") is { Length: > 0 } c ? c : "（标注）", -1 - pg, 0, 0)); } FPDFPage_CloseAnnot(a); }
                void Flush() { if (cur != null && cur.T.ToString().Trim().Length > 0) { while (cur.T.Length > 0 && cur.T[^1] == ' ') { cur.T.Length--; cur.C.RemoveAt(cur.C.Count - 1); } lines.Add(cur); } cur = null; }
                for (int i = 0; i < n; i++)
                {
                    var u = FPDFText_GetUnicode(t, i); if (u is 13 or 10 or 0) { Flush(); continue; } if (u is 0xFFFE or 2) continue; if (u is ' ' && FPDFText_IsGenerated(t, i) == 1 && (cur is { T.Length: > 0 } && Cn.IsCjk(cur.T[^1]) || i + 1 < n && FPDFText_GetUnicode(t, i + 1) is var nx && nx < 0xFFFF && Cn.IsCjk((char)nx))) continue; FPDFText_GetCharBox(t, i, out var l, out var r, out var b, out var top); FPDF_PageToDevice(p, 0, 0, (int)(pw * 100), (int)(ph * 100), 0, l, top, out var x1, out var y1); FPDF_PageToDevice(p, 0, 0, (int)(pw * 100), (int)(ph * 100), 0, r, b, out var x2, out var y2);
                    float X = Math.Min(x1, x2) / 100f * Q, Y = Math.Min(y1, y2) / 100f * Q, Wd = Math.Abs(x2 - x1) / 100f * Q, Ht = Math.Abs(y2 - y1) / 100f * Q; bool sp = u is ' ' or 0xA0 or 0x3000; if (cur != null && !sp && Ht > 1 && (Y > cur.Bot + 2 || Y + Ht < cur.Top - 2)) Flush();
                    cur ??= new() { Page = pg, Size = FPDFText_GetFontSize(t, i) }; var s = char.ConvertFromUtf32((int)(u is >= 0xD800 and <= 0xDFFF ? 0xFFFD : u)); foreach (var ch in s) { cur.T.Append(ch == '\u00A0' ? ' ' : ch); cur.C.Add((pg, X, Y, Wd, Ht)); } if (!sp && Ht > 1) { cur.L = Math.Min(cur.L, X); cur.R = Math.Max(cur.R, X + Wd); cur.Top = Math.Min(cur.Top, Y); cur.Bot = Math.Max(cur.Bot, Y + Ht); }
                }
                Flush(); FPDFText_ClosePage(t); FPDF_ClosePage(p);
            }
        int id = 0; Para? pa = null; Line? pv = null; var sb = new StringBuilder(); var cs = new List<(int, float, float, float, float)>();
        void End() { if (pa == null) return; pa.Text = sb.ToString(); pa.Chars = [.. cs]; pa.Runs.Add(new() { Text = pa.Text, Start = 0, F = new() { Size = pv?.Size ?? 12 } }); d.Paras.Add(pa); d.Body.Add(pa); pa = null; sb.Clear(); cs.Clear(); }
        foreach (var g in lines.GroupBy(l => l.Page))
        {
            float ml = g.Min(l => l.L), mr = g.Max(l => l.R);
            foreach (var l in g)
            {
                float em = (float)l.Size * Q; if (em < 4) em = Math.Max(8, l.Bot - l.Top); bool join = pv != null && pa != null && pv.Page == l.Page && pv.R > mr - em * 2 && l.L < ml + em * 1.2 && l.Top > pv.Top && l.Top - pv.Bot < em * 2 && Math.Abs(pv.Size - l.Size) < 1 && !("。；！？：".Contains(pv.T[^1]) && Starts.IsMatch(l.T.ToString())); if (!join) { End(); pa = new() { Id = ++id, Ref = null }; }
                else if (sb.Length > 0 && sb[^1] < 128 && l.T.Length > 0 && l.T[0] < 128) { sb.Append(' '); cs.Add(cs[^1]); }
                sb.Append(l.T); cs.AddRange(l.C); pv = l;
            }
            End(); pv = null;
        }
        End(); foreach (var g in d.Paras.Where(p => p.Chars is { Length: > 0 } c && p.Text.Length < 60 && (c[0].Y < h.Size[c[0].Page].H * Q * .085 || c[0].Y > h.Size[c[0].Page].H * Q * .915)).GroupBy(p => Digits.Replace(p.Text, ""))) { bool pn = g.All(p => PageNo.IsMatch(p.Text.Trim())); if (pn) d.HasPageField = true; if (pn || h.Pages > 2 && g.Count() >= h.Pages / 2) foreach (var p in g) p.Region = "head"; }
        return d;
    }
}

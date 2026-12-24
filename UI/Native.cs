using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using Proof.Core;
namespace Proof.UI;

/// <summary>与 Windows 的直接交互：圆角、最大化边距、系统通知、旧格式转换</summary>
public static class Native
{
    [DllImport("dwmapi")] static extern int DwmSetWindowAttribute(IntPtr h, int a, ref int v, int n);
    [DllImport("user32")] static extern int GetSystemMetricsForDpi(int i, uint dpi);
    [DllImport("shell32", CharSet = CharSet.Unicode)] static extern bool Shell_NotifyIconW(int msg, ref NID d);
    [DllImport("user32", CharSet = CharSet.Unicode)] static extern IntPtr LoadImageW(IntPtr h, IntPtr name, uint type, int cx, int cy, uint fl);
    [DllImport("kernel32", CharSet = CharSet.Unicode)] static extern IntPtr GetModuleHandleW(string? n);
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)] struct NID { public int cb; public IntPtr hWnd; public int id, flags, cbMsg; public IntPtr icon; [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string tip; public int state, mask; [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 256)] public string info; public int ver; [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 64)] public string title; public int infoFlags; public Guid g; public IntPtr balloon; }
    public static void Round(Window w, bool dark) { var h = new WindowInteropHelper(w).Handle; if (h == 0) return; try { int r = 2, d = dark ? 1 : 0; DwmSetWindowAttribute(h, 33, ref r, 4); DwmSetWindowAttribute(h, 20, ref d, 4); } catch (Exception e) when (e is DllNotFoundException or EntryPointNotFoundException) { } }
    /// <summary>自定义标题栏的窗口最大化时会超出屏幕边缘，需要补回这部分边距</summary>
    public static double Overhang(Window w) { var k = System.Windows.Media.VisualTreeHelper.GetDpi(w); try { return (GetSystemMetricsForDpi(32, (uint)k.PixelsPerInchX) + GetSystemMetricsForDpi(92, (uint)k.PixelsPerInchX)) / k.DpiScaleX; } catch (EntryPointNotFoundException) { return 8; } }
    static NID nid; static bool shown;
    public static void Notify(string title, string text)
    {
        var w = Application.Current.MainWindow; if (w == null || w.IsActive) return; try { Clear(); nid = new() { cb = Marshal.SizeOf<NID>(), hWnd = new WindowInteropHelper(w).Handle, id = 1, flags = 2 | 4 | 16, icon = LoadImageW(GetModuleHandleW(null), 32512, 1, 0, 0, 0x40), tip = "交稿 Proof", title = title, info = text, infoFlags = 4 }; nid.balloon = nid.icon; shown = Shell_NotifyIconW(0, ref nid); } catch (Exception e) when (e is DllNotFoundException or EntryPointNotFoundException) { }
    }
    public static void Clear() { if (shown) { Shell_NotifyIconW(2, ref nid); shown = false; } }
    public static void Reveal(string path) { try { Process.Start(new ProcessStartInfo("explorer.exe", $"/select,\"{path}\"") { UseShellExecute = false }); } catch (Exception e) when (e is System.ComponentModel.Win32Exception or IOException) { S.Say("无法打开资源管理器", "warn"); } }
    public static void OpenFile(string path) { try { Process.Start(new ProcessStartInfo(path) { UseShellExecute = true }); } catch (Exception e) when (e is System.ComponentModel.Win32Exception or IOException) { S.Say("没有可以打开这种文件的软件", "warn"); } }

    /// <summary>用本机的 Office 或 WPS 把旧格式转成新格式。只读打开，禁用宏，临时文件用后删除。</summary>
    public static byte[]? Convert(string name, byte[] raw)
    {
        var kind = Files.KindOf(name); string[] ids = kind switch { Kind.Docx => ["Word.Application", "KWPS.Application"], Kind.Xlsx => ["Excel.Application", "KET.Application"], Kind.Pptx => ["PowerPoint.Application", "KWPP.Application"], _ => [] }; var dir = Directory.CreateTempSubdirectory("proof").FullName; string a = Path.Combine(dir, "in" + Path.GetExtension(name)), b = Path.Combine(dir, "out" + (kind == Kind.Docx ? ".docx" : kind == Kind.Xlsx ? ".xlsx" : ".pptx")); byte[]? res = null;
        try
        {
            File.WriteAllBytes(a, raw); foreach (var id in ids)
            {
                if (Type.GetTypeFromProgID(id) is not { } t) continue; var th = new Thread(() =>
                {
                    dynamic? app = null; bool own = false; object? al = null, sec = null; try
                    {
                        app = Activator.CreateInstance(t); if (app == null) return;
                        // PowerPoint 与 WPS 只有一个进程：可能连到用户正在使用的窗口。只有它原本不可见且没有打开任何文件时，才算由交稿启动，用后退出
                        try { int n = kind == Kind.Docx ? app.Documents.Count : kind == Kind.Xlsx ? app.Workbooks.Count : app.Presentations.Count; own = n == 0 && System.Convert.ToInt32(app.Visible) == 0; al = app.DisplayAlerts; sec = app.AutomationSecurity; } catch (Exception e) when (e is COMException or Microsoft.CSharp.RuntimeBinder.RuntimeBinderException or InvalidCastException) { }
                        try { app.DisplayAlerts = kind == Kind.Xlsx ? (object)false : kind == Kind.Pptx ? 1 : 0; app.AutomationSecurity = 3; } catch (Exception e) when (e is COMException or Microsoft.CSharp.RuntimeBinder.RuntimeBinderException) { }
                        if (kind == Kind.Docx) { var d = app.Documents.Open(a, false, true, false, "-"); d.SaveAs2(b, 16); d.Close(false); } else if (kind == Kind.Xlsx) { var d = app.Workbooks.Open(a, 0, true, Type.Missing, "-"); d.SaveAs(b, 51); d.Close(false); } else { var d = app.Presentations.Open(a, -1, 0, 0); d.SaveAs(b, 24); d.Close(); }
                    }
                    catch (Exception e) when (e is COMException or Microsoft.CSharp.RuntimeBinder.RuntimeBinderException or MissingMethodException or System.Reflection.TargetInvocationException) { } finally { if (app != null) { try { if (own) app.Quit(); else { if (al != null) app.DisplayAlerts = (dynamic)al; if (sec != null) app.AutomationSecurity = (dynamic)sec; } } catch (Exception e) when (e is COMException or Microsoft.CSharp.RuntimeBinder.RuntimeBinderException) { } Marshal.FinalReleaseComObject(app); } }
                }) { IsBackground = true }; th.SetApartmentState(ApartmentState.STA); th.Start(); if (!th.Join(TimeSpan.FromSeconds(60))) throw new BadFileException("转换旧格式超时", "请在原软件中打开，另存为 docx、xlsx 或 pptx 后重新选择。"); if (File.Exists(b)) { res = File.ReadAllBytes(b); break; }
            }
            return res;
        }
        finally { try { Directory.Delete(dir, true); } catch (Exception e) when (e is IOException or UnauthorizedAccessException) { } }
    }
}

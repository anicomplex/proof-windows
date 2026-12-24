using System.IO.Pipes;
using System.Text;
using System.Windows;
using System.Windows.Markup;
using System.Windows.Threading;
using Microsoft.Win32;
using Proof.Core;
using Proof.UI;
namespace Proof;

public partial class App : Application
{
    static Mutex? one; const string Pipe = "Proof.Open.v1";
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e); System.Globalization.CultureInfo.DefaultThreadCurrentCulture = System.Globalization.CultureInfo.CurrentCulture = System.Globalization.CultureInfo.GetCultureInfo("zh-CN"); FrameworkElement.LanguageProperty.OverrideMetadata(typeof(FrameworkElement), new FrameworkPropertyMetadata(XmlLanguage.GetLanguage("zh-CN")));
        var files = e.Args.Where(a => File.Exists(a) || Directory.Exists(a)).Select(Path.GetFullPath).ToList(); var user = Environment.UserName; one = new Mutex(true, @"Local\Proof.One." + user, out bool first);
        // 已有窗口时把文件交给它，避免两个进程同时写入本机记录
        if (!first && Send(user, files)) { Shutdown(); return; }
        DispatcherUnhandledException += (_, x) => { if (x.Exception is OutOfMemoryException) return; x.Handled = true; S.Say($"发生了意外错误，原文件不受影响（{x.Exception.GetType().Name}）", "warn");
#if TESTHOOK
            File.AppendAllText(@"C:\t\err.txt", x.Exception + "\n");
#endif
        };
        S.D = Storage.Load(); Loader.Legacy = Native.Convert; Theme.Apply(S.Set.Theme); SystemEvents.UserPreferenceChanged += (_, x) => { if (x.Category == UserPreferenceCategory.General && S.Set.Theme == "system" && Theme.SystemDark() != Theme.Dark) Dispatcher.BeginInvoke(() => Theme.Apply("system")); };
        var w = new Shell(); MainWindow = w; w.Show(); if (files.Count > 0) S.PickPaths(files); if (first) _ = Listen(user, w);
#if TESTHOOK
        TestHook.Start(w);
#endif
    }
    static bool Send(string user, List<string> files) { try { using var p = new NamedPipeClientStream(".", Pipe + "." + user, PipeDirection.Out, PipeOptions.CurrentUserOnly); p.Connect(1500); var b = Encoding.UTF8.GetBytes(string.Join('\n', files)); p.Write(b); p.Flush(); return true; } catch (Exception e) when (e is IOException or TimeoutException or UnauthorizedAccessException) { return false; } }
    static async Task Listen(string user, Shell w)
    {
        while (true) try { using var p = new NamedPipeServerStream(Pipe + "." + user, PipeDirection.In, 1, PipeTransmissionMode.Byte, PipeOptions.Asynchronous | PipeOptions.CurrentUserOnly); await p.WaitForConnectionAsync(); using var r = new StreamReader(p, Encoding.UTF8); var t = await r.ReadToEndAsync(); if (w.WindowState == WindowState.Minimized) SystemCommands.RestoreWindow(w); w.Activate(); var l = t.Split('\n', StringSplitOptions.RemoveEmptyEntries).ToList(); if (l.Count > 0) S.PickPaths(l); } catch (Exception e) when (e is IOException or UnauthorizedAccessException or ObjectDisposedException) { await Task.Delay(1000); if (e is UnauthorizedAccessException) return; }
    }
    protected override void OnExit(ExitEventArgs e) { if (MainWindow != null) S.Flush(); Native.Clear(); base.OnExit(e); }
}

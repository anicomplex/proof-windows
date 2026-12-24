using System.Text.Encodings.Web;
using System.Text.Json;
namespace Proof.Core;

public sealed class Settings
{
    public string Theme { get; set; } = "system"; public bool LocalAi { get; set; } = true; public bool Online { get; set; } public string OnlineUrl { get; set; } = ""; public string OnlineModel { get; set; } = "";
    /// <summary>用 Windows 当前账户加密后的密钥</summary>
    public string OnlineKey { get; set; } = ""; public string Suffix { get; set; } = "_交稿修复副本"; public bool ClearMeta { get; set; } public bool Notify { get; set; } = true; public string HistoryDays { get; set; } = "90 天"; public bool NavOpen { get; set; } = true; public double[]? Window { get; set; } public string? LastDir { get; set; }
}
public sealed class HistRow
{
    public long Id { get; set; } public string Name { get; set; } = ""; public string Path { get; set; } = ""; public long Size { get; set; } public DateTime Modified { get; set; } public string Scheme { get; set; } = ""; public string SchemeName { get; set; } = ""; public string? Ref { get; set; } public DateTime At { get; set; } public int[] N { get; set; } = [0, 0, 0]; public int Handled { get; set; } public Dictionary<string, Status> Status { get; set; } = []; public string? Saved { get; set; } public bool Locked { get; set; }
}
public sealed class AlwaysRow { public string Name { get; set; } = ""; public string Issue { get; set; } = ""; public string Title { get; set; } = ""; public string Where { get; set; } = ""; }
public sealed class Store
{
    public Settings Settings { get; set; } = new(); public List<Scheme> Schemes { get; set; } = []; public List<Template> Templates { get; set; } = []; public List<HistRow> History { get; set; } = []; public List<AlwaysRow> Always { get; set; } = [];
}
/// <summary>本机记录，保存在 %LOCALAPPDATA%\交稿 Proof。不保存文档正文。</summary>
public static class Storage
{
    public static string Dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "交稿 Proof"); static string FilePath => Path.Combine(Dir, "data.json"); static readonly JsonSerializerOptions O = new() { WriteIndented = true, Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping }; static readonly Lock gate = new();
    public static Store Load()
    {
        Store? s = null; foreach (var f in new[] { FilePath, FilePath + ".bak" }) try { if (File.Exists(f)) { s = JsonSerializer.Deserialize<Store>(File.ReadAllBytes(f), O); if (s != null) break; } } catch (Exception e) when (e is JsonException or IOException or UnauthorizedAccessException) { }
        s ??= new(); foreach (var (b, i) in Rules.Builtin().Select((b, i) => (b, i))) if (s.Schemes.All(x => x.Id != b.Id)) s.Schemes.Insert(Math.Min(i, s.Schemes.Count), b); foreach (var c in s.Schemes) foreach (var r in Rules.All) c.On.TryAdd(r, false); Prune(s); return s;
    }
    public static void Prune(Store s) { int d = s.Settings.HistoryDays switch { "30 天" => 30, "一年" => 365, "不保留" => 0, _ => 90 }; if (d == 0) s.History.Clear(); else s.History.RemoveAll(h => h.At < DateTime.Now.AddDays(-d)); }
    public static bool Save(Store s)
    {
        var b = JsonSerializer.SerializeToUtf8Bytes(s, O); lock (gate) try { Directory.CreateDirectory(Dir); var t = FilePath + ".tmp"; File.WriteAllBytes(t, b); if (File.Exists(FilePath)) File.Replace(t, FilePath, FilePath + ".bak"); else File.Move(t, FilePath); return true; } catch (Exception e) when (e is IOException or UnauthorizedAccessException) { return false; }
    }
}

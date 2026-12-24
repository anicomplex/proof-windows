using System.Collections.Concurrent;
using System.Windows;
using System.Windows.Media;
using Proof.Core;
namespace Proof.Layout;

/// <summary>一个实际可用的字体文件，以及常用字符的字形与宽度缓存</summary>
public sealed class Face(GlyphTypeface g, double line, bool cjk)
{
    readonly ConcurrentDictionary<int, (ushort Gi, float Adv)> map = new();
    public readonly GlyphTypeface G = g; public readonly double Line = line; public readonly bool Cjk = cjk;
    /// <summary>找不到字形时返回 0</summary>
    public (ushort Gi, float Adv) this[int cp] => map.GetOrAdd(cp, c => G.CharacterToGlyphMap.TryGetValue(c, out var i) ? (i, (float)G.AdvanceWidths[i]) : ((ushort)0, 0f));
}
/// <summary>把文档中的字体名对应到本机字体。没有安装的字体用相近字体代替，并记录下来。</summary>
public static class FontBook
{
    static readonly Lazy<Dictionary<string, FontFamily>> All = new(() =>
    {
        var m = new Dictionary<string, FontFamily>(StringComparer.OrdinalIgnoreCase); foreach (var f in Fonts.SystemFontFamilies) try { foreach (var n in f.FamilyNames.Values) m.TryAdd(n, f); m.TryAdd(f.Source, f); } catch (Exception e) when (e is IOException or ArgumentException or FormatException or NullReferenceException) { } return m;
    });
    static readonly ConcurrentDictionary<(string, bool, bool), Face?> cache = new(); static readonly ConcurrentDictionary<(string, bool, bool, bool), (Face, bool)> resolved = new();
    static readonly string[] Song = ["SimSun", "宋体", "NSimSun", "Songti SC", "Microsoft YaHei"], Hei = ["SimHei", "黑体", "Microsoft YaHei", "SimSun"], Kai = ["KaiTi", "楷体", "STKaiti", "SimSun"], Fang = ["FangSong", "仿宋", "STFangsong", "SimSun"], Ya = ["Microsoft YaHei", "微软雅黑", "Microsoft YaHei UI", "SimHei", "SimSun"], Rest = ["SimSun", "Microsoft YaHei", "Segoe UI Symbol", "Cambria Math", "Segoe UI Emoji", "Arial Unicode MS", "Arial"];
    /// <summary>同一字体的中英文名称</summary>
    static readonly Dictionary<string, string> Same = new(StringComparer.OrdinalIgnoreCase) { ["宋体"] = "SimSun", ["新宋体"] = "NSimSun", ["黑体"] = "SimHei", ["楷体"] = "KaiTi", ["仿宋"] = "FangSong", ["微软雅黑"] = "Microsoft YaHei", ["等线"] = "DengXian", ["SimSun"] = "宋体", ["SimHei"] = "黑体", ["KaiTi"] = "楷体", ["FangSong"] = "仿宋", ["Microsoft YaHei"] = "微软雅黑", ["楷体_GB2312"] = "KaiTi", ["仿宋_GB2312"] = "FangSong", ["Songti SC"] = "SimSun", ["Heiti SC"] = "SimHei" };
    static string[] Like(string n, bool ea) => n.Contains("宋") && n.Contains("仿") || n.Contains("FangSong", StringComparison.OrdinalIgnoreCase) ? Fang : n.Contains("楷") || n.Contains("Kai", StringComparison.OrdinalIgnoreCase) ? Kai : n.Contains("雅黑") || n.Contains("YaHei", StringComparison.OrdinalIgnoreCase) || n.Contains("等线") || n.Contains("DengXian", StringComparison.OrdinalIgnoreCase) ? Ya : n.Contains("黑") || n.Contains("Hei", StringComparison.OrdinalIgnoreCase) ? Hei : ea || n.Any(Cn.IsCjk) ? Song : n.Contains("Sans", StringComparison.OrdinalIgnoreCase) || n is "Calibri" or "Helvetica" or "Aptos" ? ["Calibri", "Arial"] : ["Times New Roman", "Arial"];
    static Face? One(string name, bool b, bool i) => cache.GetOrAdd((name, b, i), k =>
    {
        if (!All.Value.TryGetValue(k.Item1, out var f)) return null; if (!new Typeface(f, k.Item3 ? FontStyles.Italic : FontStyles.Normal, k.Item2 ? FontWeights.Bold : FontWeights.Normal, FontStretches.Normal).TryGetGlyphTypeface(out var g)) return null;
        bool cjk = g.CharacterToGlyphMap.ContainsKey('中'); double nat = Math.Clamp(g.Height, .9, 1.6); bool ya = k.Item1.Contains("YaHei", StringComparison.OrdinalIgnoreCase) || k.Item1.Contains("雅黑"); return new Face(g, cjk ? ya ? 1.715 : 1.3 : nat, cjk);
    });
    /// <summary>Exact 为 false 表示用了替代字体</summary>
    public static (Face F, bool Exact) Get(string name, bool b, bool i, bool ea) => resolved.GetOrAdd((name, b, i, ea), k =>
    {
        var n = k.Item1.Split(',')[0].Trim().TrimStart('@'); if (One(n, k.Item2, k.Item3) is { } f || Same.TryGetValue(n, out var en) && (f = One(en, k.Item2, k.Item3)) != null) return (f, true); bool bold = k.Item2 || n.Contains("标宋"); foreach (var a in Like(n, k.Item4)) if (One(a, bold, k.Item3) is { } g) return (g, false);
        foreach (var a in Rest.Concat(All.Value.Keys)) if (One(a, k.Item2, k.Item3) is { } g) return (g, false); throw new InvalidOperationException("系统中没有可用字体");
    });
    /// <summary>为一个字符选字体：先用段落指定的字体，缺字时再找后备字体</summary>
    public static (Face F, ushort Gi, float Adv, bool Exact) Glyph(int cp, RunFmt f, bool cjkText)
    {
        bool ea = cp >= 0x2E80 && cp != 0xFFFD || cjkText && cp is 0x201C or 0x201D or 0x2018 or 0x2019 or 0x2026 or 0x2014 && cjkText; var (a, ex) = Get(ea ? f.Ea : f.Latin, f.B, f.I, ea); var g = a[cp]; if (g.Gi != 0) return (a, g.Gi, g.Adv, ex);
        (a, _) = Get(ea ? f.Latin : f.Ea, f.B, f.I, !ea); g = a[cp]; if (g.Gi != 0) return (a, g.Gi, g.Adv, true); foreach (var n in Rest) if (One(n, f.B, f.I) is { } r && r[cp] is { Gi: not 0 } h) return (r, h.Gi, h.Adv, true); g = a['□'].Gi != 0 ? a['□'] : a['?']; return (a, g.Gi, g.Adv, true);
    }
}

using System.Text;
using System.Text.RegularExpressions;
namespace Proof.Core;

/// <summary>中文数字、金额、字号等换算</summary>
public static partial class Cn
{
    const string D = "零一二三四五六七八九";
    public static string Num(int n)
    {
        if (n < 0) return "负" + Num(-n); if (n < 10) return D[n].ToString(); if (n >= 10000) return n.ToString(); var s = new StringBuilder(); bool z = false; int[] u = [1000, 100, 10, 1]; string[] un = ["千", "百", "十", ""];
        for (int i = 0; i < 4; i++) { int q = n / u[i] % 10; if (q == 0) { z = s.Length > 0; continue; } if (z) { s.Append('零'); z = false; } if (!(q == 1 && u[i] == 10 && s.Length == 0)) s.Append(D[q]); s.Append(un[i]); }
        return s.ToString();
    }
    public static string Roman(int n) { var s = ""; foreach (var (v, r) in new[] { (1000, "M"), (900, "CM"), (500, "D"), (400, "CD"), (100, "C"), (90, "XC"), (50, "L"), (40, "XL"), (10, "X"), (9, "IX"), (5, "V"), (4, "IV"), (1, "I") }) while (n >= v) { s += r; n -= v; } return s; }
    public static string Format(int n, string fmt) => fmt switch
    {
        "chineseCounting" or "chineseCountingThousand" or "japaneseCounting" or "taiwaneseCountingThousand" or "ideographDigital" => Num(n), "upperLetter" => ((char)('A' + (n - 1) % 26)).ToString(), "lowerLetter" => ((char)('a' + (n - 1) % 26)).ToString(),
        "upperRoman" => Roman(n), "lowerRoman" => Roman(n).ToLowerInvariant(), "decimalEnclosedCircle" or "decimalEnclosedCircleChinese" when n is > 0 and <= 20 => ((char)('①' + n - 1)).ToString(), "decimalZero" => n.ToString("00"), "none" => "", _ => n.ToString(),
    };
    /// <summary>中文数字转整数，不能解析时返回 -1</summary>
    public static int Parse(string s)
    {
        if (int.TryParse(s, out var v)) return v; int r = 0, c = 0;
        foreach (var ch in s) { int i = D.IndexOf(ch); if (i >= 0) c = i; else { int u = ch switch { '十' => 10, '百' => 100, '千' => 1000, _ => -1 }; if (u < 0) return -1; r += (c == 0 ? 1 : c) * u; c = 0; } }
        return r + c;
    }
    const string Up = "零壹贰叁肆伍陆柒捌玖";
    /// <summary>大写金额转为元</summary>
    public static decimal? Money(string s)
    {
        decimal total = 0, sec = 0, cur = 0; bool any = false; s = s.Replace("貳", "贰").Replace("圓", "元").Replace("圆", "元").Replace("两", "贰");
        foreach (var ch in s)
        {
            int i = Up.IndexOf(ch); if (i < 0) i = "〇一二三四五六七八九".IndexOf(ch); if (i >= 0) { cur = i; any = true; continue; }
            switch (ch)
            {
                case '拾' or '十': sec += (cur == 0 ? 1 : cur) * 10; cur = 0; break; case '佰' or '百': sec += cur * 100; cur = 0; break; case '仟' or '千': sec += cur * 1000; cur = 0; break;
                case '万' or '萬': total = (total + sec + cur) * 10000; sec = cur = 0; break; case '亿' or '億': total = (total + sec + cur) * 100000000; sec = cur = 0; break;
                case '元': total += sec + cur; sec = cur = 0; break; case '角': total += cur * .1m; cur = 0; break; case '分': total += cur * .01m; cur = 0; break; case '整' or '正': break; default: return null;
            }
        }
        return any ? total + sec + cur : null;
    }
    public static readonly (string Name, double Pt)[] Sizes = [("初号", 42), ("小初", 36), ("一号", 26), ("小一号", 24), ("二号", 22), ("小二号", 18), ("三号", 16), ("小三号", 15), ("四号", 14), ("小四号", 12), ("五号", 10.5), ("小五号", 9), ("六号", 7.5), ("小六号", 6.5)];
    public static string SizeName(double pt) => Sizes.FirstOrDefault(s => Math.Abs(s.Pt - pt) < .1).Name is { } n ? $"{n}（{pt:0.#} 磅）" : $"{pt:0.#} 磅";
    public static double SizePt(string n) { n = n.Trim(); if (!n.EndsWith('号') && n != "小初" && n != "初号") n += n.StartsWith('小') ? "号" : ""; return Sizes.FirstOrDefault(s => s.Name == n).Pt; }
    public static string LineName(double v, string rule) => rule == "auto" ? Math.Abs(v - 1) < .01 ? "单倍行距" : $"{v:0.##} 倍行距" : rule == "exact" ? $"固定值 {v:0.#} 磅" : $"最小值 {v:0.#} 磅";
    public static bool IsCjk(char c) => c is >= '\u2E80' and <= '\u9FFF' or >= '\uF900' and <= '\uFAFF' or >= '\uFF00' and <= '\uFFEF' or >= '\u3000' and <= '\u303F';
    public static string Clip(string s, int n) { s = Ws().Replace(s, " ").Trim(); return s.Length <= n ? s : s[..n] + "……"; }
    [GeneratedRegex(@"[\s\u3000]+")] private static partial Regex Ws();
    public static string Money(decimal v) => v.ToString(v == Math.Floor(v) ? "#,##0" : "#,##0.##");
    public static int Dist(ReadOnlySpan<char> a, ReadOnlySpan<char> b)
    {
        var p = new int[b.Length + 1]; for (int j = 0; j <= b.Length; j++) p[j] = j;
        for (int i = 1; i <= a.Length; i++) { int q = p[0]; p[0] = i; for (int j = 1; j <= b.Length; j++) { int t = p[j]; p[j] = Math.Min(Math.Min(p[j], p[j - 1]) + 1, q + (a[i - 1] == b[j - 1] ? 0 : 1)); q = t; } }
        return p[b.Length];
    }
}

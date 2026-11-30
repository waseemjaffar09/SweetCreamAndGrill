using System.Text.RegularExpressions;

namespace SweetCreamAndGrill.Domain.ValueObjects;

public enum CoverageType { Area = 1, District = 2, Sector = 3, Full = 4 }

public sealed record UkPostcode(string Full, string Sector, string District, string Area)
{
    private const string AreaPattern = "[A-PR-UWYZ][A-HK-Y]?";
    private const string DistrictPattern = "(?:GIR|[A-PR-UWYZ][0-9](?:[0-9]|[A-HJKSTUW])?|[A-PR-UWYZ][A-HK-Y][0-9](?:[0-9]|[ABEHMNPRVWXY])?)";
    private static bool Matches(string value,string pattern) => Regex.IsMatch(value,"\\A(?:" + pattern + ")\\z",RegexOptions.CultureInvariant);
    private static string? Compact(string? raw) => raw is { Length: > 0 and <= 32 } && raw.All(c => char.IsAsciiLetterOrDigit(c) || c == ' ') ? raw.Replace(" ","").ToUpperInvariant() : null;
    public static UkPostcode? Parse(string? raw)
    {
        var s = Compact(raw);
        if (s == null || s.Length < 5 || !Matches(s[..^3],DistrictPattern) || !Matches(s[^3..],"[0-9][ABD-HJLNP-UW-Z]{2}") || (s.StartsWith("GIR",StringComparison.Ordinal) && s != "GIR0AA")) return null;
        var district = s[..^3];
        return new(district + " " + s[^3..],district + " " + s[^3],district,new string(district.TakeWhile(char.IsAsciiLetter).ToArray()));
    }
    public static string? Normalize(string? raw,CoverageType type)
    {
        var s = Compact(raw); if (string.IsNullOrEmpty(s)) return null;
        return type switch
        {
            CoverageType.Full => Parse(raw)?.Full,
            CoverageType.Sector when s.Length >= 3 && char.IsAsciiDigit(s[^1]) && Matches(s[..^1],DistrictPattern) && (!s.StartsWith("GIR") || s == "GIR0") => s[..^1] + " " + s[^1],
            CoverageType.District when Matches(s,DistrictPattern) => s,
            CoverageType.Area when Matches(s,AreaPattern) => s,
            _ => null
        };
    }
    public static CoverageType TypeOf(string canonical) => canonical.Contains(' ') ? (canonical.Length-canonical.LastIndexOf(' ') == 2 ? CoverageType.Sector : CoverageType.Full) : canonical == "GIR" || canonical.Any(char.IsAsciiDigit) ? CoverageType.District : CoverageType.Area;
}
using System.Security.Cryptography;
using System.Text;

namespace Regneraeven.Server.Auth;

/// <summary>
/// A child's "password": four pictures tapped in order (16 pictures → 65,536 combinations). It is stored like any
/// other password (salted hash). It is short, so logins are locked for a while after a few wrong tries.
/// </summary>
public static class PicturePassword
{
    public sealed record Picture(string Emoji, string Name);

    public const int Length = 4;

    /// <summary>The order is part of the stored codes – never reorder or remove, only add at the end.</summary>
    public static readonly IReadOnlyList<Picture> Pictures =
    [
        new("🦊", "ræv"), new("🐸", "frø"), new("🍎", "æble"), new("🚀", "raket"),
        new("⚽", "bold"), new("🌈", "regnbue"), new("🐢", "skildpadde"), new("🍕", "pizza"),
        new("🎸", "guitar"), new("🐳", "hval"), new("⭐", "stjerne"), new("🍦", "is"),
        new("🐝", "bi"), new("🌻", "solsikke"), new("🚲", "cykel"), new("🎈", "ballon"),
    ];

    /// <summary>Parses "3,7,11,2" (what the picture pad posts) into picture numbers. Null if it isn't exactly four valid pictures.</summary>
    public static int[]? Parse(string? input)
    {
        if (string.IsNullOrWhiteSpace(input)) return null;
        var parts = input.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (parts.Length != Length) return null;
        var result = new int[Length];
        for (var i = 0; i < Length; i++)
        {
            if (!int.TryParse(parts[i], System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out var n)
                || n < 0 || n >= Pictures.Count) return null;
            result[i] = n;
        }
        return result;
    }

    /// <summary>The secret that is hashed and checked by ASP.NET Identity.</summary>
    public static string ToSecret(int[] pictures) => "pic:" + string.Join("-", pictures.Select(p => p.ToString("00", System.Globalization.CultureInfo.InvariantCulture)));

    /// <summary>Four of the same picture is too easy to guess.</summary>
    public static bool IsTooSimple(int[] pictures) => pictures.Distinct().Count() == 1;
}

/// <summary>Random codes: the family code (login) and one-time join codes for a second adult.</summary>
public static class Codes
{
    /// <summary>No 0/O, 1/I/L – easy to read aloud and type.</summary>
    private const string Alphabet = "ABCDEFGHJKMNPQRSTUVWXYZ23456789";

    public const int FamilyCodeLength = 8;
    public const int JoinCodeLength = 10;

    public static string New(int length) => RandomNumberGenerator.GetString(Alphabet, length);

    /// <summary>Uppercase, without spaces and dashes – so "k7m3-q2pd" works.</summary>
    public static string Normalize(string? code) =>
        new((code ?? "").ToUpperInvariant().Where(char.IsAsciiLetterOrDigit).ToArray());

    /// <summary>"K7M3Q2PD" → "K7M3-Q2PD".</summary>
    public static string Pretty(string code) =>
        string.Join("-", Enumerable.Range(0, (code.Length + 3) / 4).Select(i => code.Substring(i * 4, Math.Min(4, code.Length - i * 4))));

    public static string Hash(string code) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(Normalize(code))));
}

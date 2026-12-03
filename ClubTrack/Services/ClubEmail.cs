using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using ClubTrack.Data;
using Microsoft.EntityFrameworkCore;

namespace ClubTrack.Services;

internal static class ClubEmail
{
    private const string Domain = "@gmail.com";
    internal const string LegacyDomain = "@clubtrack.example";

    internal static async Task<string> SuggestAsync(ClubDatabase db, string advisor, CancellationToken ct)
    {
        var stem = Stem(advisor);
        var existing = await db.Clubs.Where(club => club.Email != null && club.Email.StartsWith(stem))
            .Select(club => club.Email!).ToListAsync(ct);
        return Allocate(stem, new HashSet<string>(existing, StringComparer.OrdinalIgnoreCase));
    }

    internal static string Assign(string advisor, HashSet<string> used) => Allocate(Stem(advisor), used);

    internal static string Upgrade(string advisor, string? previousEmail, HashSet<string> used)
    {
        if (previousEmail is not null)
        {
            var email = previousEmail[..^LegacyDomain.Length] + Domain;
            if (used.Add(email)) return email;
        }

        return Assign(advisor, used);
    }

    private static string Allocate(string stem, HashSet<string> used)
    {
        var email = stem + Domain;
        for (var number = 2; !used.Add(email); number++)
            email = FormattableString.Invariant($"{stem}.{number}{Domain}");
        return email;
    }

    private static string Stem(string advisor)
    {
        var name = Regex.Replace(advisor.Normalize(NormalizationForm.FormKD), @"\p{M}", "").ToLowerInvariant();
        var words = Regex.Matches(name, @"[\p{L}\p{Nd}]+").Select(match => AsciiWord(match.Value));
        var stem = string.Join('.', words);
        return stem.Length == 0 ? "advisor" : stem[..Math.Min(stem.Length, 22)].TrimEnd('.');
    }

    private static string AsciiWord(string word)
    {
        if (word.All(char.IsAscii)) return word;
        var runes = word.EnumerateRunes().Take(12).ToArray();
        try
        {
            return new IdnMapping().GetAscii(string.Concat(runes));
        }
        catch (ArgumentException)
        {
            return string.Concat(runes.Select(rune => rune.Value.ToString("x", CultureInfo.InvariantCulture)));
        }
    }
}

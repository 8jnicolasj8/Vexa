namespace VexaDesk.Index;

/// <summary>
/// Subsequence matching with a small score: word starts and initials first,
/// recent/favorite entries add a bonus. No user ranking, no files, no web.
/// </summary>
public static class FuzzyMatcher
{
    public static int Score(string query, string target)
    {
        if (string.IsNullOrWhiteSpace(query)) return 0;
        var q = query.Trim().ToLowerInvariant();
        var t = target.ToLowerInvariant();
        if (t.Length == 0) return int.MinValue;

        var exact = t.IndexOf(q, StringComparison.Ordinal);
        var score = 0;
        if (exact == 0) score += 120;
        else if (exact > 0) score += 70 - Math.Min(exact, 20);

        // Subsequence with word-start bonuses.
        var ti = 0;
        var firstMatch = -1;
        var wordStarts = 0;
        var consecutive = 0;
        var lastMatch = -2;
        foreach (var ch in q)
        {
            if (ch == ' ') continue;
            var found = -1;
            while (ti < t.Length)
            {
                if (t[ti] == ch)
                {
                    found = ti;
                    break;
                }
                if (firstMatch < 0 && ti == 0 && t[ti] != ch) ti++;
                else ti++;
            }
            if (found < 0)
            {
                // Try initials (first letter of each word).
                if (TryInitials(q, t)) return 45;
                return int.MinValue;
            }
            if (firstMatch < 0) firstMatch = found;
            if (found == 0 || t[found - 1] is ' ' or '-' or '_' or '.' or '(') wordStarts++;
            if (found == lastMatch + 1) consecutive++;
            lastMatch = found;
            ti = found + 1;
        }
        score += wordStarts * 18 + consecutive * 6;
        if (firstMatch >= 0) score += Math.Max(0, 20 - firstMatch);
        score -= Math.Min(20, t.Length / 4);
        return score;
    }

    private static bool TryInitials(string query, string target)
    {
        var initials = new string(target.Where((c, i) => i == 0 || target[i - 1] is ' ' or '-' or '_' or '.').ToArray());
        return initials.StartsWith(query.Replace(" ", ""), StringComparison.Ordinal);
    }

    public static List<T> Rank<T>(IEnumerable<T> entries, string query, Func<T, string> name, Func<T, bool> isFavorite, Func<T, int> recencyBonus)
    {
        if (string.IsNullOrWhiteSpace(query))
        {
            return entries
                .OrderByDescending(isFavorite)
                .ThenByDescending(recencyBonus)
                .ThenBy(name, StringComparer.CurrentCultureIgnoreCase)
                .ToList();
        }
        return entries
            .Select(entry => new { entry, score = Score(query, name(entry)) })
            .Where(item => item.score > int.MinValue && item.score != 0)
            .OrderByDescending(item => item.score + (isFavorite(item.entry) ? 25 : 0) + recencyBonus(item.entry))
            .ThenBy(item => name(item.entry), StringComparer.CurrentCultureIgnoreCase)
            .Select(item => item.entry)
            .ToList();
    }
}

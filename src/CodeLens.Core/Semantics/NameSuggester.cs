namespace CodeLens.Core.Semantics;

/// <summary>Finds a declared name that a misspelled one probably meant.</summary>
internal static class NameSuggester
{
    public static string? Closest(string name, IEnumerable<string> candidates)
    {
        var allowed = name.Length <= 4 ? 1 : 2;

        return candidates
            .Select(candidate => (candidate, distance: Distance(name, candidate)))
            .Where(match => match.distance <= allowed && match.distance < name.Length)
            .OrderBy(match => match.distance)
            .ThenBy(match => match.candidate, StringComparer.Ordinal)
            .Select(match => match.candidate)
            .FirstOrDefault();
    }

    /// <summary>
    /// Levenshtein edit distance by dynamic programming, keeping one row at a time:
    /// O(a × b) time and O(b) memory. Names are at most 64 characters.
    /// </summary>
    private static int Distance(string a, string b)
    {
        var row = new int[b.Length + 1];
        for (var j = 0; j <= b.Length; j++)
        {
            row[j] = j;
        }

        for (var i = 1; i <= a.Length; i++)
        {
            var diagonal = row[0];
            row[0] = i;
            for (var j = 1; j <= b.Length; j++)
            {
                var above = row[j];
                var substitution = diagonal + (a[i - 1] == b[j - 1] ? 0 : 1);
                row[j] = Math.Min(substitution, Math.Min(above, row[j - 1]) + 1);
                diagonal = above;
            }
        }

        return row[b.Length];
    }
}

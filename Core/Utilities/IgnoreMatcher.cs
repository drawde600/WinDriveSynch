namespace Core.Utilities;

public static class IgnoreMatcher
{
    /// <summary>
    /// Returns true if the given file name matches any of the ignore patterns.
    /// Supports exact name match (e.g. "Thumbs.db") and simple prefix/suffix wildcards (e.g. "*.tmp", "~$*").
    /// Comparison is case-insensitive.
    /// </summary>
    public static bool IsIgnored(string fileName, IEnumerable<string> patterns)
    {
        foreach (string pattern in patterns)
        {
            if (Matches(fileName, pattern))
                return true;
        }
        return false;
    }

    private static bool Matches(string fileName, string pattern)
    {
        if (pattern.StartsWith('*') && pattern.EndsWith('*') && pattern.Length > 2)
        {
            string middle = pattern[1..^1];
            return fileName.Contains(middle, StringComparison.OrdinalIgnoreCase);
        }

        if (pattern.StartsWith('*'))
        {
            string suffix = pattern[1..];
            return fileName.EndsWith(suffix, StringComparison.OrdinalIgnoreCase);
        }

        if (pattern.EndsWith('*'))
        {
            string prefix = pattern[..^1];
            return fileName.StartsWith(prefix, StringComparison.OrdinalIgnoreCase);
        }

        return string.Equals(fileName, pattern, StringComparison.OrdinalIgnoreCase);
    }
}

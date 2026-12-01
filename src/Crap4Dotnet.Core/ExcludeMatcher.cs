using System.Text;
using System.Text.RegularExpressions;

namespace Crap4Dotnet.Core;

/// <summary><c>**</c> crosses directories, <c>*</c> and <c>?</c> stay within a segment; case-insensitive.</summary>
public sealed class ExcludeMatcher(IEnumerable<string> globs)
{
    private readonly List<Regex> _patterns = globs.Select(ToRegex).ToList();

    public bool IsExcluded(string relativePath)
    {
        var normalized = relativePath.Replace('\\', '/');
        return _patterns.Any(pattern => pattern.IsMatch(normalized));
    }

    private static Regex ToRegex(string glob)
    {
        var normalized = glob.Replace('\\', '/').TrimStart('/');
        var builder = new StringBuilder("^");

        for (var i = 0; i < normalized.Length; i++)
        {
            i = AppendToken(builder, normalized, i);
        }

        builder.Append('$');
        return new Regex(builder.ToString(), RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
    }

    /// <returns>The index of the token's last character.</returns>
    private static int AppendToken(StringBuilder builder, string glob, int index)
    {
        if (glob[index] == '*')
        {
            return AppendStars(builder, glob, index);
        }

        builder.Append(glob[index] == '?' ? "[^/]" : Regex.Escape(glob[index].ToString()));
        return index;
    }

    private static int AppendStars(StringBuilder builder, string glob, int index)
    {
        if (!IsFollowedBy(glob, index, '*'))
        {
            builder.Append("[^/]*");
            return index;
        }

        // `**/` also matches zero directories, so `**/Migrations/**` matches
        // a top-level `Migrations/` folder too.
        if (IsFollowedBy(glob, index + 1, '/'))
        {
            builder.Append("(?:.*/)?");
            return index + 2;
        }

        builder.Append(".*");
        return index + 1;
    }

    private static bool IsFollowedBy(string glob, int index, char next) =>
        index + 1 < glob.Length && glob[index + 1] == next;
}

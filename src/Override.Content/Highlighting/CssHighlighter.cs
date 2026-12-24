using System.Text.RegularExpressions;

namespace Override.Content.Highlighting;

/// <summary>Colors CSS: comments, strings, at-rules, property names and numbers with their units.</summary>
internal static partial class CssHighlighter
{
    [GeneratedRegex(
        "(?<cmt>/\\*.*?\\*/)|(?<str>\"[^\"\\n]*\"|'[^'\\n]*')|(?<at>@[\\w-]+)"
        + "|(?<prop>(?<=[{;]\\s*)--?[A-Za-z][\\w-]*(?=\\s*:))|(?<num>#[0-9a-fA-F]{3,8}\\b|-?\\b\\d+(?:\\.\\d+)?(?:[a-z]+|%)?)",
        RegexOptions.Singleline)]
    private static partial Regex Token();

    public static string Highlight(string code)
    {
        var classes = new string?[code.Length];

        foreach (Match match in Token().Matches(code))
        {
            var css = match.Groups["cmt"].Success ? "cmt"
                : match.Groups["str"].Success ? "str"
                : match.Groups["at"].Success ? "kw"
                : match.Groups["prop"].Success ? "method"
                : "num";

            for (var i = match.Index; i < match.Index + match.Length; i++)
                classes[i] = css;
        }

        return TokenRuns.ToHtml(code, classes);
    }
}

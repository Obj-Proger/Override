using System.Text.RegularExpressions;

namespace Override.Content.Highlighting;

/// <summary>
/// Colors JavaScript and TypeScript by tokens: keywords, strings and template literals, numbers, comments,
/// calls and names that start with a capital letter, which are classes and types by convention.
/// </summary>
internal static partial class JavaScriptHighlighter
{
    private static readonly HashSet<string> _keywords =
    [
        "async", "await", "break", "case", "catch", "class", "const", "continue", "debugger", "default", "delete",
        "do", "else", "export", "extends", "false", "finally", "for", "from", "function", "get", "if", "import",
        "in", "instanceof", "let", "new", "null", "of", "return", "set", "static", "super", "switch", "this",
        "throw", "true", "try", "typeof", "undefined", "var", "void", "while", "yield", "NaN", "Infinity",

        // TypeScript
        "abstract", "any", "as", "boolean", "declare", "enum", "implements", "interface", "keyof", "namespace",
        "never", "number", "private", "protected", "public", "readonly", "satisfies", "string", "symbol", "type",
        "unknown", "bigint", "infer", "is", "object",
    ];

    [GeneratedRegex(
        "(?<cmt>//[^\\n]*|/\\*.*?\\*/)|(?<str>\"(?:[^\"\\\\\\n]|\\\\.)*\"|'(?:[^'\\\\\\n]|\\\\.)*'|`(?:[^`\\\\]|\\\\.)*`)"
        + "|(?<num>\\b(?:0[xXbBoO][0-9a-fA-F_]+|\\d[\\d_]*(?:\\.\\d+)?(?:[eE][+-]?\\d+)?)n?\\b)"
        + "|(?<word>[A-Za-z_$][\\w$]*)(?<call>(?=\\s*\\())?",
        RegexOptions.Singleline)]
    private static partial Regex Token();

    public static string Highlight(string code)
    {
        var classes = new string?[code.Length];

        foreach (Match match in Token().Matches(code))
        {
            var word = match.Groups["word"];
            var css = match.Groups["cmt"].Success ? "cmt"
                : match.Groups["str"].Success ? "str"
                : match.Groups["num"].Success ? "num"
                : _keywords.Contains(word.Value) ? "kw"
                : char.IsUpper(word.Value[0]) ? "type"
                : match.Groups["call"].Success ? "method"
                : null;

            for (var i = match.Index; i < match.Index + match.Length; i++)
                classes[i] = css;
        }

        return TokenRuns.ToHtml(code, classes);
    }
}

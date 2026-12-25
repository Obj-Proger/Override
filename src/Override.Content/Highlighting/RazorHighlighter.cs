using System.Text.RegularExpressions;

namespace Override.Content.Highlighting;

/// <summary>
/// Colors Razor components: the markup like HTML, with component tags colored as types, and every piece of C#
/// (<c>@code</c> blocks, <c>@{ }</c>, <c>@(...)</c>, <c>@name.Member</c>, <c>@if</c> and <c>@foreach</c> headers,
/// directive arguments and attribute values such as <c>@onclick="..."</c>) through the C# highlighter.
/// </summary>
internal static partial class RazorHighlighter
{
    private static readonly HashSet<string> _controlWords = ["if", "foreach", "for", "while", "switch", "lock"];

    private static readonly HashSet<string> _directives =
    [
        "page", "inject", "using", "rendermode", "implements", "inherits", "layout", "attribute", "typeparam",
        "namespace", "model", "preservewhitespace",
    ];

    [GeneratedRegex("\\G<(?<close>/)?(?<name>[A-Za-z][\\w:.-]*)(?<body>(?:[^>\"']|\"[^\"]*\"|'[^']*')*?)(?<self>/)?>")]
    private static partial Regex Tag();

    [GeneratedRegex("(?<attr>@?[A-Za-z_][\\w:.-]*)(?:\\s*=\\s*(?<value>\"[^\"]*\"|'[^']*'|[^\\s\"'>/]+))?")]
    private static partial Regex Attribute();

    public static string Highlight(string code)
    {
        var classes = new string?[code.Length];
        Markup(code, 0, code.Length, classes);
        return TokenRuns.ToHtml(code, classes);
    }

    private static void Markup(string code, int start, int end, string?[] classes)
    {
        var i = start;
        while (i < end)
        {
            if (code.AsSpan(i).StartsWith("<!--"))
            {
                var close = code.IndexOf("-->", i, StringComparison.Ordinal);
                var stop = close < 0 ? end : Math.Min(end, close + 3);
                Mark(classes, i, stop - i, "cmt");
                i = stop;
            }
            else if (code[i] == '<' && Tag().Match(code, i) is { Success: true } tag && tag.Index + tag.Length <= end)
            {
                MarkTag(code, tag, classes);
                i = tag.Index + tag.Length;
            }
            else if (code[i] == '@')
            {
                i = Transition(code, i, end, classes);
            }
            else if (code[i] == '}' && ElseAfter(code, i + 1, end) is var elseStart and >= 0)
            {
                i = Control(code, elseStart, end, classes, "else".Length);
            }
            else
            {
                i++;
            }
        }
    }

    /// <summary>Handles the C# that starts at an @ and returns the index right after it.</summary>
    private static int Transition(string code, int at, int end, string?[] classes)
    {
        if (at + 1 >= end)
            return at + 1;

        var next = code[at + 1];
        if (next == '@')
            return at + 2;

        if (next == '*')
        {
            var close = code.IndexOf("*@", at + 2, StringComparison.Ordinal);
            var stop = close < 0 ? end : Math.Min(end, close + 2);
            Mark(classes, at, stop - at, "cmt");
            return stop;
        }

        if (next == '{')
        {
            var close = FindClose(code, at + 1, end, '{', '}');
            Mark(classes, at, 1, "kw");
            CSharp(code, at + 2, close, classes, "", "");
            return Math.Min(end, close + 1);
        }

        if (next == '(')
        {
            var close = FindClose(code, at + 1, end, '(', ')');
            Mark(classes, at, 1, "kw");
            CSharp(code, at + 2, close, classes, "_ = (", ");");
            return Math.Min(end, close + 1);
        }

        var wordEnd = at + 1;
        while (wordEnd < end && (char.IsLetterOrDigit(code[wordEnd]) || code[wordEnd] == '_'))
            wordEnd++;

        if (wordEnd == at + 1)
            return at + 1;

        var word = code[(at + 1)..wordEnd];

        if (word is "code" or "functions")
        {
            var open = SkipSpaces(code, wordEnd, end);
            Mark(classes, at, wordEnd - at, "kw");
            if (open >= end || code[open] != '{')
                return wordEnd;

            var close = FindClose(code, open, end, '{', '}');
            CSharp(code, open + 1, close, classes, "class __Component {", "}");
            return Math.Min(end, close + 1);
        }

        if (_controlWords.Contains(word))
            return Control(code, at, end, classes, word.Length + 1);

        if (_directives.Contains(word) && AtLineStart(code, at))
        {
            Mark(classes, at, wordEnd - at, "kw");
            var lineEnd = code.IndexOf('\n', wordEnd);
            if (lineEnd < 0 || lineEnd > end)
                lineEnd = end;

            var (prefix, suffix) = word switch
            {
                "using" => ("using ", ";"),
                "inject" => ("class __Component { ", "; }"),
                "attribute" => ("", " class __Component { }"),
                "implements" or "inherits" => ("class __Component : ", " { }"),
                "typeparam" => ("class __Component<", "> { }"),
                _ => ("_ = ", ";"),
            };
            CSharp(code, wordEnd, lineEnd, classes, prefix, suffix);
            return lineEnd;
        }

        var exprEnd = ImplicitExpressionEnd(code, at + 1, end, word);
        Mark(classes, at, 1, "kw");
        CSharp(code, at + 1, exprEnd, classes, "_ = ", ";");
        return exprEnd;
    }

    /// <summary>
    /// A control statement such as <c>@foreach (var x in items)</c> or <c>else if (...)</c>: the keyword and the
    /// condition are C#, the braces and the body after them are markup again.
    /// </summary>
    private static int Control(string code, int start, int end, string?[] classes, int keywordLength)
    {
        var headerEnd = start + keywordLength;
        var afterKeyword = SkipSpaces(code, headerEnd, end);

        if (code.AsSpan(start).StartsWith("else") && code.AsSpan(afterKeyword).StartsWith("if"))
            afterKeyword = SkipSpaces(code, afterKeyword + 2, end);

        if (afterKeyword < end && code[afterKeyword] == '(')
            headerEnd = Math.Min(end, FindClose(code, afterKeyword, end, '(', ')') + 1);
        else if (code.AsSpan(start).StartsWith("else"))
            headerEnd = start + keywordLength;

        var offset = code[start] == '@' ? 1 : 0;
        if (offset == 1)
            Mark(classes, start, 1, "kw-ctrl");

        var header = code[(start + offset)..headerEnd];
        var (prefix, suffix) = header.StartsWith("else", StringComparison.Ordinal) ? ("if (true) { } ", " { }") : ("", " { }");
        CSharp(code, start + offset, headerEnd, classes, prefix, suffix);
        return headerEnd;
    }

    private static void MarkTag(string code, Match tag, string?[] classes)
    {
        var name = tag.Groups["name"];
        var body = tag.Groups["body"];

        Mark(classes, tag.Index, name.Index - tag.Index, "xml-delim");
        Mark(classes, name.Index, name.Length, char.IsUpper(name.Value[0]) ? "type" : "xml-name");
        Mark(classes, body.Index + body.Length, tag.Index + tag.Length - body.Index - body.Length, "xml-delim");

        foreach (Match attribute in Attribute().Matches(body.Value))
        {
            var attr = attribute.Groups["attr"];
            var value = attribute.Groups["value"];
            Mark(classes, body.Index + attr.Index, attr.Length, "xml-attr");
            if (!value.Success)
                continue;

            var valueStart = body.Index + value.Index;
            var quoted = value.Value[0] is '"' or '\'';
            var innerStart = quoted ? valueStart + 1 : valueStart;
            var innerEnd = quoted ? valueStart + value.Length - 1 : valueStart + value.Length;

            if (attr.Value.StartsWith('@') || (innerStart < innerEnd && code[innerStart] == '@'))
            {
                if (quoted)
                {
                    Mark(classes, valueStart, 1, "xml-val");
                    Mark(classes, innerEnd, 1, "xml-val");
                }

                if (innerStart < innerEnd && code[innerStart] == '@')
                {
                    Transition(code, innerStart, innerEnd, classes);
                    continue;
                }

                CSharp(code, innerStart, innerEnd, classes, "_ = ", ";");
            }
            else
            {
                Mark(classes, valueStart, value.Length, "xml-val");
            }
        }
    }

    /// <summary>Colors code[start..end) as C#, parsed inside the given prefix and suffix so that it is valid code.</summary>
    private static void CSharp(string code, int start, int end, string?[] classes, string prefix, string suffix)
    {
        if (end <= start)
            return;

        var colored = CSharpHighlighter.Classes(prefix + code[start..end] + suffix);
        for (var k = start; k < end; k++)
            classes[k] = colored[prefix.Length + k - start];
    }

    /// <summary>An implicit expression: a name followed by member access, calls and indexers, as in <c>@user.Name</c>.</summary>
    private static int ImplicitExpressionEnd(string code, int start, int end, string firstWord)
    {
        var i = start + firstWord.Length;
        if (firstWord == "await")
        {
            i = SkipSpaces(code, i, end);
            while (i < end && (char.IsLetterOrDigit(code[i]) || code[i] == '_'))
                i++;
        }

        while (i < end)
        {
            if (code[i] == '(')
            {
                i = FindClose(code, i, end, '(', ')') + 1;
            }
            else if (code[i] == '[')
            {
                i = FindClose(code, i, end, '[', ']') + 1;
            }
            else if (code[i] == '.' && i + 1 < end && (char.IsLetter(code[i + 1]) || code[i + 1] == '_'))
            {
                i++;
                while (i < end && (char.IsLetterOrDigit(code[i]) || code[i] == '_'))
                    i++;
            }
            else
            {
                break;
            }
        }

        return Math.Min(i, end);
    }

    /// <summary>The index of the bracket that closes the one at <paramref name="open"/>, skipping strings and comments.</summary>
    private static int FindClose(string code, int open, int end, char opening, char closing)
    {
        var depth = 0;
        for (var i = open; i < end; i++)
        {
            var c = code[i];
            if (c is '"' or '\'')
            {
                i++;
                while (i < end && code[i] != c)
                {
                    if (code[i] == '\\')
                        i++;
                    i++;
                }
            }
            else if (c == '/' && i + 1 < end && code[i + 1] == '/')
            {
                while (i < end && code[i] != '\n')
                    i++;
            }
            else if (c == opening)
            {
                depth++;
            }
            else if (c == closing && --depth == 0)
            {
                return i;
            }
        }

        return end - 1;
    }

    /// <summary>The start of <c>else</c> after a closing brace of a Razor block, or -1.</summary>
    private static int ElseAfter(string code, int start, int end)
    {
        var i = SkipSpaces(code, start, end);
        var isElse = code.AsSpan(i).StartsWith("else")
            && (i + 4 >= end || !char.IsLetterOrDigit(code[i + 4]));
        return isElse && i + 4 <= end ? i : -1;
    }

    private static bool AtLineStart(string code, int at)
    {
        for (var i = at - 1; i >= 0 && code[i] != '\n'; i--)
        {
            if (!char.IsWhiteSpace(code[i]))
                return false;
        }

        return true;
    }

    private static int SkipSpaces(string code, int start, int end)
    {
        var i = start;
        while (i < end && char.IsWhiteSpace(code[i]))
            i++;
        return i;
    }

    private static void Mark(string?[] classes, int start, int length, string css)
    {
        for (var i = start; i < start + length && i < classes.Length; i++)
            classes[i] = css;
    }
}

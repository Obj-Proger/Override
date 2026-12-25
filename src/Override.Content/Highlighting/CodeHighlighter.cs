namespace Override.Content.Highlighting;

/// <summary>
/// Turns code into highlighted HTML at build time, so the site shows colored code without any script.
/// C#, SQL, XML and HTML, Razor, JavaScript and TypeScript, CSS and terminal commands are colored; other languages are
/// shown as plain text.
/// </summary>
public static class CodeHighlighter
{
    public const string CSharp = "csharp";
    public const string Sql = "sql";
    public const string Xml = "xml";
    public const string Shell = "shell";
    public const string JavaScript = "javascript";
    public const string TypeScript = "typescript";
    public const string HtmlLanguage = "html";
    public const string Css = "css";
    public const string Razor = "razor";

    /// <summary>A complete &lt;pre&gt; block. Language is the info string of a fence, e.g. csharp or sql.</summary>
    public static string Block(string code, string? language)
    {
        var normalized = Normalize(language);
        var languageClass = normalized is null ? "" : $" class=\"language-{Html.Encode(normalized)}\"";
        return $"<pre class=\"code\"><code{languageClass}>{Highlight(code, normalized)}</code></pre>";
    }

    /// <summary>The highlighted code without the surrounding block.</summary>
    public static string Highlight(string code, string? language) => Normalize(language) switch
    {
        CSharp => CSharpHighlighter.Highlight(code),
        Sql => SqlHighlighter.Highlight(code),
        Xml => XmlHighlighter.Highlight(code),
        Shell => ShellHighlighter.Highlight(code),
        JavaScript or TypeScript => JavaScriptHighlighter.Highlight(code),
        HtmlLanguage => XmlHighlighter.Highlight(code),
        Css => CssHighlighter.Highlight(code),
        Razor => RazorHighlighter.Highlight(code),
        _ => Html.Encode(code),
    };

    private static string? Normalize(string? language)
    {
        var name = language?.Trim().ToLowerInvariant();
        return name switch
        {
            null or "" => null,
            "csharp" or "cs" or "c#" => CSharp,
            "sql" or "postgresql" or "pgsql" => Sql,
            "xml" or "csproj" or "props" => Xml,
            "shell" or "sh" or "bash" or "console" or "powershell" or "pwsh" => Shell,
            "javascript" or "js" or "jsx" or "mjs" => JavaScript,
            "typescript" or "ts" or "tsx" => TypeScript,
            "html" or "htm" => HtmlLanguage,
            "css" => Css,
            "razor" or "cshtml" => Razor,
            _ => name,
        };
    }
}

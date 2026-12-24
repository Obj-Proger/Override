using System.Reflection;
using Jint;
using Acornima.Ast;

namespace Override.Content.Rendering;

/// <summary>
/// Runs a JavaScript task in the builder with the site's own harness, the file the browser's worker loads, so the
/// verdict here is the one the reader will get.
/// </summary>
internal static class JavaScriptTaskRunner
{
    private static readonly Lazy<Prepared<Script>> _harness = new(() => Engine.PrepareScript(ReadResource("js-harness.js")));

    private static readonly Lazy<Prepared<Script>> _typeStripper = new(() => Engine.PrepareScript(ReadResource("ts-strip.js")));

    /// <summary>The status is passed, failed, error or compile, as the harness reports it, or stopped after the limits.</summary>
    /// <param name="code">The code to check.</param>
    /// <param name="tests">The task's tests.</param>
    /// <param name="language">"javascript" or "typescript": TypeScript has its types removed first, as in the browser.</param>
    public static (string Status, IReadOnlyList<string> Messages) Run(string code, string tests, string language)
    {
        using var engine = new Engine(options => options
            .TimeoutInterval(TimeSpan.FromSeconds(10))
            .MaxStatements(50_000_000)
            .LimitRecursion(2000));

        try
        {
            engine.Execute(_harness.Value);
            if (language == "typescript")
                engine.Execute(_typeStripper.Value);
            engine.SetValue("__code", code);
            engine.SetValue("__tests", tests);
            engine.SetValue("__language", language);
            var result = engine.Evaluate("overrideJs.run(__code, __tests, __language)").UnwrapIfPromise().AsObject();
            var messages = result.Get("messages").AsArray().Select(m => m.ToString()).ToList();
            return (result.Get("status").AsString(), messages);
        }
        catch (Exception exception) when (exception is not OutOfMemoryException)
        {
            return ("stopped", [exception.Message]);
        }
    }

    private static string ReadResource(string name)
    {
        using var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(name)
            ?? throw new InvalidOperationException($"The script '{name}' is not embedded.");
        using var reader = new StreamReader(stream);
        return reader.ReadToEnd();
    }
}

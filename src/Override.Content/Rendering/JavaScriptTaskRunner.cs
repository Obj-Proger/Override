using System.Reflection;
using Jint;

namespace Override.Content.Rendering;

/// <summary>
/// Runs a JavaScript task in the builder with the site's own harness, the file the browser's worker loads, so the
/// verdict here is the one the reader will get.
/// </summary>
internal static class JavaScriptTaskRunner
{
    private static readonly Lazy<string> _harness = new(() =>
    {
        using var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("js-harness.js")
            ?? throw new InvalidOperationException("The JavaScript harness is not embedded.");
        using var reader = new StreamReader(stream);
        return reader.ReadToEnd();
    });

    /// <summary>The status is passed, failed, error or compile, as the harness reports it, or stopped after the limits.</summary>
    public static (string Status, IReadOnlyList<string> Messages) Run(string code, string tests)
    {
        using var engine = new Engine(options => options
            .TimeoutInterval(TimeSpan.FromSeconds(10))
            .MaxStatements(50_000_000)
            .LimitRecursion(2000));

        try
        {
            engine.Execute(_harness.Value);
            engine.SetValue("__code", code);
            engine.SetValue("__tests", tests);
            var result = engine.Evaluate("overrideJs.run(__code, __tests)").UnwrapIfPromise().AsObject();
            var messages = result.Get("messages").AsArray().Select(m => m.ToString()).ToList();
            return (result.Get("status").AsString(), messages);
        }
        catch (Exception exception) when (exception is not OutOfMemoryException)
        {
            return ("stopped", [exception.Message]);
        }
    }
}

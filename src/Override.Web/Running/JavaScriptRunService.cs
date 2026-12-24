using System.Text.Json;
using Microsoft.JSInterop;

namespace Override.Web.Running;

/// <summary>
/// Runs JavaScript tasks in the browser's own engine, inside a worker that is stopped after the time limit. Nothing
/// needs to be downloaded, unlike the C# compiler.
/// </summary>
public sealed class JavaScriptRunService(IJSRuntime js)
{
    private const string ModulePath = "./js/js-runner.js";

    private Task<IJSObjectReference>? _module;

    /// <summary>The result is read by hand from JSON: no reflection, so trimming cannot break it.</summary>
    /// <param name="code">The reader's code.</param>
    /// <param name="tests">The task's tests.</param>
    /// <param name="language">"javascript" or "typescript".</param>
    public async Task<CodeRunResult> RunTestsAsync(string code, string tests, string language = "javascript")
    {
        if (_module is null || _module.IsFaulted)
            _module = js.InvokeAsync<IJSObjectReference>("import", ModulePath).AsTask();

        var module = await _module;
        var result = await module.InvokeAsync<JsonElement>("run", code, tests, language);
        var status = result.GetProperty("status").GetString() switch
        {
            "passed" => CodeRunStatus.Passed,
            "failed" => CodeRunStatus.Failed,
            "compile" => CodeRunStatus.CompileError,
            "stopped" => CodeRunStatus.Stopped,
            _ => CodeRunStatus.Crashed,
        };
        var messages = result.GetProperty("messages").EnumerateArray().Select(m => m.GetString() ?? "").ToList();
        return new CodeRunResult(status, messages, result.GetProperty("output").GetString() ?? "");
    }
}

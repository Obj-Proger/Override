using System.Text.Json;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using Override.Web.Content;

namespace Override.Web.Progress;

/// <summary>What a transfer link holds, to show before importing it.</summary>
public sealed record TransferSummary(int Answers, int Topics, int Tests, DateTimeOffset? LastAnswer);

/// <summary>
/// Moves progress between devices without a server: everything is packed into a link, the person opens it on the
/// other device and the site offers to import it. The data travels after #, so no server ever receives it.
/// </summary>
public sealed class ProgressTransfer(
    ProgressStore progress, ProfileStore profile, ContentClient content, IJSRuntime js, NavigationManager navigation)
{
    public const int CurrentVersion = 1;

    /// <summary>The short binary form, made by <see cref="CompactTransfer"/>.</summary>
    private const string Marker = "#p=";

    /// <summary>The first form, compressed JSON: links made before the short form still open.</summary>
    private const string JsonMarker = "#import=";

    public async Task<string> CreateLinkAsync() =>
        navigation.BaseUri + Marker + CompactTransfer.Pack(progress.Data, profile.Profile, await content.GetIndexAsync());

    /// <summary>The part after # of a link opened on this device, once: it is removed from the address.</summary>
    public string? TakeFromAddress() => ((IJSInProcessRuntime)js).Invoke<string?>("overrideTransfer.takeFromAddress");

    /// <summary>Reads a whole link or just its code, of any form; no data if it is damaged or not a transfer link.</summary>
    public async Task<TransferReading> ReadAsync(string linkOrCode)
    {
        var text = linkOrCode.Trim();
        if (CodeAfter(text, Marker) is { } compact)
            return compact.Length == 0 ? new TransferReading(null) : CompactTransfer.Unpack(compact, await content.GetIndexAsync());

        var code = CodeAfter(text, JsonMarker) ?? text;
        if (code.Length == 0)
            return new TransferReading(null);

        // A bare code without a marker can be of either form; the short one starts with its own version byte.
        if (CodeAfter(text, JsonMarker) is null)
        {
            var bare = CompactTransfer.Unpack(code, await content.GetIndexAsync());
            if (bare.Data is not null || bare.OtherSiteVersion)
                return bare;
        }

        try
        {
            var json = await js.InvokeAsync<string>("overrideTransfer.unpack", code);
            var data = JsonSerializer.Deserialize(json, ProgressJsonContext.Default.TransferData);
            return new TransferReading(data is { Version: <= CurrentVersion, Progress: not null } ? data : null);
        }
        catch (Exception exception) when (exception is JSException or JsonException)
        {
            return new TransferReading(null);
        }
    }

    /// <summary>The text after the marker, also when the marker comes without "#" (as takeFromAddress gives it).</summary>
    private static string? CodeAfter(string text, string marker)
    {
        var at = text.IndexOf(marker, StringComparison.Ordinal);
        if (at >= 0)
            return text[(at + marker.Length)..];

        return text.StartsWith(marker[1..], StringComparison.Ordinal) ? text[(marker.Length - 1)..] : null;
    }

    public static TransferSummary Summarize(TransferData data) => new(
        data.Progress.Questions.Values.Sum(attempts => attempts.Count),
        data.Progress.Topics.Count,
        data.Progress.Tests.Values.Sum(results => results.Count),
        data.Progress.Questions.Values.SelectMany(attempts => attempts).Select(attempt => (DateTimeOffset?)attempt.At).Max());

    /// <summary>Imports the progress; the level and direction come along when replacing or when none is chosen here.</summary>
    public void Apply(TransferData data, bool replace)
    {
        progress.Import(data.Progress, replace);
        if (data.Profile is { } chosen && (replace || profile.Profile is null))
            profile.Set(chosen);
    }

    public bool CanShare() => ((IJSInProcessRuntime)js).Invoke<bool>("overrideTransfer.canShare");

    public async Task<bool> ShareAsync(string link) => await js.InvokeAsync<bool>("overrideTransfer.share", link);
}

namespace Override.Web.Progress;

/// <summary>
/// Code typed in a task, kept in local storage so that it survives leaving the page. One draft per task; the
/// stored value is a tag of the starter code, a line break and the code. Variants of a task share its id but start
/// from other code, and the tag tells which variant the draft belongs to.
/// </summary>
public static class CodeDrafts
{
    public static string KeyOf(string topicId, string quizId) => $"override.draft.{topicId}/{quizId}";

    /// <summary>FNV-1a of the starter code: string.GetHashCode differs between runs.</summary>
    public static string TagOf(string starter)
    {
        var hash = 2166136261u;
        foreach (var c in starter)
            hash = (hash ^ c) * 16777619u;

        return hash.ToString("x8");
    }

    public static string Pack(string tag, string text) => $"{tag}\n{text}";

    public static (string Tag, string Text)? Parse(string? stored)
    {
        var lineBreak = stored?.IndexOf('\n') ?? -1;
        return lineBreak < 0 ? null : (stored![..lineBreak], stored[(lineBreak + 1)..]);
    }
}

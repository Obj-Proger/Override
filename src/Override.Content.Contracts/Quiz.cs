using System.Text.Json.Serialization;

namespace Override.Content.Model;

/// <summary>
/// A question. Level is null when the question uses the level of its topic.
/// In the compiled site, Prompt, Explain, the options of choice questions and the answer of a recall
/// question hold HTML; answers that the user types and all code stay plain text.
/// </summary>
[JsonPolymorphic(TypeDiscriminatorPropertyName = "type")]
[JsonDerivedType(typeof(ChoiceQuiz), "choice")]
[JsonDerivedType(typeof(MultiQuiz), "multi")]
[JsonDerivedType(typeof(InputQuiz), "input")]
[JsonDerivedType(typeof(OutputQuiz), "output")]
[JsonDerivedType(typeof(RecallQuiz), "recall")]
[JsonDerivedType(typeof(FillQuiz), "fill")]
[JsonDerivedType(typeof(FindBugQuiz), "find-bug")]
[JsonDerivedType(typeof(ParsonsQuiz), "parsons")]
[JsonDerivedType(typeof(CodeQuiz), "code")]
[JsonDerivedType(typeof(SqlQuiz), "sql")]
public abstract record Quiz(string Id, Level? Level, string Prompt, string? Code, string? Explain)
{
    /// <summary>Language of <see cref="Code"/> for highlighting, set by <c>lang</c>; null means the default of the type.</summary>
    public string? CodeLanguage { get; init; }
}

/// <summary>Pick one option.</summary>
public sealed record ChoiceQuiz(
    string Id, Level? Level, string Prompt, string? Code, string? Explain,
    IReadOnlyList<string> Options, int Answer)
    : Quiz(Id, Level, Prompt, Code, Explain);

/// <summary>Pick every correct option.</summary>
public sealed record MultiQuiz(
    string Id, Level? Level, string Prompt, string? Code, string? Explain,
    IReadOnlyList<string> Options, IReadOnlyList<int> Answers)
    : Quiz(Id, Level, Prompt, Code, Explain);

/// <summary>Type a value. Any of Answers is accepted.</summary>
public sealed record InputQuiz(
    string Id, Level? Level, string Prompt, string? Code, string? Explain,
    IReadOnlyList<string> Answers, bool CaseSensitive)
    : Quiz(Id, Level, Prompt, Code, Explain);

/// <summary>Type what the code prints.</summary>
public sealed record OutputQuiz(
    string Id, Level? Level, string Prompt, string? Code, string? Explain,
    IReadOnlyList<string> Answers, bool CaseSensitive)
    : Quiz(Id, Level, Prompt, Code, Explain);

/// <summary>Recall the answer, then compare with the reference and grade yourself.</summary>
public sealed record RecallQuiz(
    string Id, Level? Level, string Prompt, string? Code, string? Explain,
    string Answer)
    : Quiz(Id, Level, Prompt, Code, Explain);

/// <summary>Fill the gap marked with ___ in the code.</summary>
public sealed record FillQuiz(
    string Id, Level? Level, string Prompt, string? Code, string? Explain,
    IReadOnlyList<string> Answers, bool CaseSensitive)
    : Quiz(Id, Level, Prompt, Code, Explain);

/// <summary>
/// Point at the line with the bug. Lines count from 1. When a fix can reasonably go into more than one line,
/// as with a missing break or code in the wrong order, each of them is accepted.
/// </summary>
public sealed record FindBugQuiz(
    string Id, Level? Level, string Prompt, string? Code, string? Explain,
    IReadOnlyList<int> Lines)
    : Quiz(Id, Level, Prompt, Code, Explain)
{
    /// <summary>Whether this line is one of the accepted answers.</summary>
    public bool IsBug(int line) => Lines.Contains(line);
}

/// <summary>Put the lines in order. Lines are given in the correct order.</summary>
public sealed record ParsonsQuiz(
    string Id, Level? Level, string Prompt, string? Code, string? Explain,
    IReadOnlyList<string> Lines, IReadOnlyList<string> Distractors)
    : Quiz(Id, Level, Prompt, Code, Explain);

/// <summary>Write code that passes the tests.</summary>
public sealed record CodeQuiz(
    string Id, Level? Level, string Prompt, string? Code, string? Explain,
    string Language, string Starter, string Tests, string Solution)
    : Quiz(Id, Level, Prompt, Code, Explain);

/// <summary>Write a query whose result matches the reference query.</summary>
public sealed record SqlQuiz(
    string Id, Level? Level, string Prompt, string? Code, string? Explain,
    string Setup, string Solution, bool Ordered)
    : Quiz(Id, Level, Prompt, Code, Explain);

using Override.Content.Model;
using Override.Content.Parsing;

namespace Override.Content.Tests;

public sealed class FindBugReadingTests
{
    [Fact]
    public void OneLineIsTheAnswer()
    {
        var quiz = Read("answer: 2");

        Assert.Equal(new[] { 2 }, quiz?.Lines);
    }

    [Fact]
    public void SeveralLinesCanBeAccepted()
    {
        var quiz = Read("answer: [1, 3]");

        Assert.Equal(new[] { 1, 3 }, quiz?.Lines);
    }

    [Theory]
    [InlineData("answer: [1, 4]")]
    [InlineData("answer: [2, 2]")]
    [InlineData("answer: []")]
    public void LinesMustBeInTheCodeAndDistinct(string answer)
    {
        var diagnostics = new List<ContentDiagnostic>();

        Assert.Null(Read(answer, diagnostics));
        Assert.Contains(diagnostics, d => d.Message.Contains("'answer'", StringComparison.Ordinal));
    }

    private static FindBugQuiz? Read(string answer, List<ContentDiagnostic>? diagnostics = null)
    {
        var yaml = $"""
            id: bug
            type: find-bug
            prompt: Where?
            code: |
              a
              b
              c
            {answer}
            explain: Because.
            """;

        return QuizReader.Read(yaml, "topic.md", 1, diagnostics ?? []) as FindBugQuiz;
    }
}

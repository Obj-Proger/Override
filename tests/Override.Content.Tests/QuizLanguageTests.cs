using Override.Content.Parsing;

namespace Override.Content.Tests;

public sealed class QuizLanguageTests
{
    [Fact]
    public void LangSetsTheLanguageOfTheCodeForTheQuestionAndItsVariants()
    {
        const string yaml = """
            id: rows
            type: output
            lang: sql
            prompt: How many rows?
            code: SELECT 1;
            answer: "1"
            explain: One row.
            variants:
              - code: SELECT 1 UNION ALL SELECT 2;
                answer: "2"
            """;

        var diagnostics = new List<ContentDiagnostic>();
        var read = QuizReader.ReadWithVariants(yaml, "topic.md", 1, diagnostics);

        Assert.Empty(diagnostics);
        Assert.NotNull(read);
        Assert.Equal("sql", read.Quiz.CodeLanguage);
        Assert.Equal("sql", Assert.Single(read.Variants).CodeLanguage);
    }

    [Fact]
    public void WithoutLangTheCodeHasNoLanguageOfItsOwn()
    {
        const string yaml = """
            id: sum
            type: output
            prompt: What does it print?
            code: Console.WriteLine(1 + 1);
            answer: "2"
            explain: One plus one.
            """;

        var diagnostics = new List<ContentDiagnostic>();
        var quiz = QuizReader.Read(yaml, "topic.md", 1, diagnostics);

        Assert.Empty(diagnostics);
        Assert.Null(quiz!.CodeLanguage);
    }

    [Theory]
    [InlineData("output", "python", "code: print(1)\nanswer: \"1\"")]
    [InlineData("sql", "sql", "setup: CREATE TABLE t(x int);\nsolution: SELECT x FROM t;")]
    public void LangMustNameAKnownLanguageAndIsNotUsedBySqlTasks(string type, string lang, string fields)
    {
        var yaml = $"id: q\ntype: {type}\nlang: {lang}\nprompt: Question?\nexplain: Because.\n{fields}\n";

        var diagnostics = new List<ContentDiagnostic>();

        Assert.Null(QuizReader.Read(yaml, "topic.md", 1, diagnostics));
        Assert.Contains(diagnostics, d => d.Message.Contains("'lang'", StringComparison.Ordinal));
    }
}

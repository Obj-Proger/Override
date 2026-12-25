using System.IO.Compression;
using Override.Content.Model;
using Override.Learning;
using Override.Web.Progress;
using TestResult = Override.Web.Progress.TestResult;

namespace Override.Web.Tests;

public class CompactTransferTests
{
    private static readonly DateTimeOffset Start = new(2026, 12, 1, 9, 30, 0, TimeSpan.Zero);

    [Fact]
    public void KeepsEverythingThroughALink()
    {
        var index = Index(("a.one", ["q1", "q2", "q3"]), ("a.two", ["x", "y"]), ("a.three", ["z"]));
        var progress = new ProgressData();
        progress.Questions["a.one/q1"] =
        [
            new Attempt(Start, Outcome.Wrong, true),
            new Attempt(Start.AddDays(1), Outcome.Correct, false),
            new Attempt(Start.AddDays(4).AddMinutes(7), Outcome.Correct, false),
        ];
        progress.Questions["a.one/q3"] = [new Attempt(Start.AddMinutes(3), Outcome.Partial, true)];
        progress.Questions["a.two/y"] = [new Attempt(Start.AddMinutes(-90), Outcome.Forgot, false)];
        progress.Variants["a.one/q3"] = 2;
        progress.Topics["a.one"] = new TopicVisit(5, Start.AddMinutes(20));
        progress.Topics["a.three"] = new TopicVisit(1, Start.AddDays(2));
        progress.KnownTopics["a.two"] = Start.AddDays(-1);
        progress.Tests["a.one"] = [new TestResult(Start.AddMinutes(30), 11, 14, 301, false), new TestResult(Start.AddDays(1), 14, 14, 200, true)];
        progress.Checks["a.one"] = [new CheckResult(Start.AddDays(3), 3, 4)];
        var profile = new LearnerProfile(Level.Middle, Track.Fullstack, new Dictionary<string, Level> { ["frontend"] = Level.Junior });

        var reading = CompactTransfer.Unpack(CompactTransfer.Pack(progress, profile, index), index);

        Assert.False(reading.OtherSiteVersion);
        var data = Assert.IsType<TransferData>(reading.Data);
        Assert.Equal(profile.Level, data.Profile!.Level);
        Assert.Equal(profile.Track, data.Profile.Track);
        Assert.Equal(Level.Junior, data.Profile.StackLevels!["frontend"]);

        var read = data.Progress;
        Assert.Equal(progress.Questions.Keys.Order(), read.Questions.Keys.Order());
        foreach (var (key, attempts) in progress.Questions)
            Assert.Equal(attempts, read.Questions[key].Select(a => a with { At = a.At.ToUniversalTime() }));

        Assert.Equal(2, read.Variants["a.one/q3"]);
        Assert.Single(read.Variants);
        Assert.Equal(progress.Topics["a.one"], read.Topics["a.one"] with { LastVisit = read.Topics["a.one"].LastVisit.ToUniversalTime() });
        Assert.Equal(Start.AddDays(2), read.Topics["a.three"].LastVisit);
        Assert.Equal(Start.AddDays(-1), read.KnownTopics["a.two"]);
        Assert.Equal(progress.Tests["a.one"], read.Tests["a.one"].Select(r => r with { At = r.At.ToUniversalTime() }));
        Assert.Equal(progress.Checks["a.one"], read.Checks["a.one"].Select(r => r with { At = r.At.ToUniversalTime() }));
        Assert.Equal(2, read.Topics.Count);
        Assert.Single(read.Tests);
    }

    [Fact]
    public void DropsAnswersToQuestionsTheSiteNoLongerHas()
    {
        var index = Index(("a.one", ["q1"]));
        var progress = new ProgressData();
        progress.Questions["a.one/q1"] = [new Attempt(Start, Outcome.Correct, true)];
        progress.Questions["a.one/gone"] = [new Attempt(Start, Outcome.Correct, true)];
        progress.Questions["removed.topic/q"] = [new Attempt(Start, Outcome.Correct, true)];

        var read = CompactTransfer.Unpack(CompactTransfer.Pack(progress, null, index), index).Data!;

        Assert.Equal(["a.one/q1"], read.Progress.Questions.Keys);
        Assert.Null(read.Profile);
    }

    [Fact]
    public void TellsWhenTheLinkWasMadeByASiteWithOtherQuestions()
    {
        var progress = new ProgressData();
        progress.Questions["a.one/q1"] = [new Attempt(Start, Outcome.Correct, true)];
        var code = CompactTransfer.Pack(progress, null, Index(("a.one", ["q1"])));

        var reading = CompactTransfer.Unpack(code, Index(("a.one", ["q1", "q2"])));

        Assert.Null(reading.Data);
        Assert.True(reading.OtherSiteVersion);
    }

    [Fact]
    public void RejectsDamagedCodes()
    {
        var progress = new ProgressData();
        progress.Questions["a.one/q1"] = [new Attempt(Start, Outcome.Correct, true)];
        var index = Index(("a.one", ["q1"]));
        var code = CompactTransfer.Pack(progress, null, index);

        Assert.Null(CompactTransfer.Unpack(code[..^4], index).Data);
        Assert.Null(CompactTransfer.Unpack("not a code", index).Data);
        Assert.False(CompactTransfer.Unpack("not a code", index).OtherSiteVersion);
    }

    [Fact]
    public void StillReadsLinksWithHashedNames()
    {
        var index = Index(("a.one", ["q1", "q2"]));
        using var buffer = new MemoryStream();
        using (var deflate = new DeflateStream(buffer, CompressionLevel.SmallestSize, leaveOpen: true))
        {
            var minute = (uint)(Start - new DateTimeOffset(2024, 1, 1, 0, 0, 0, TimeSpan.Zero)).TotalMinutes;
            deflate.WriteByte(3);                                      // format with hashed names
            deflate.WriteByte(0);                                      // no profile
            deflate.WriteByte(1);                                      // one question
            deflate.Write(BitConverter.GetBytes(CompactTransfer.HashOf("a.one/q2")));
            deflate.WriteByte(1);                                      // one attempt
            Varint(deflate, (ulong)minute << 1);                       // time as a zigzag difference
            deflate.WriteByte(((int)Outcome.Wrong << 1) | 1);
            foreach (var _ in Enumerable.Range(0, 5))
                deflate.WriteByte(0);                                  // no visits, known topics, tests, variants or checks
        }

        var code = Convert.ToBase64String(buffer.ToArray()).TrimEnd('=').Replace('+', '-').Replace('/', '_');
        var read = CompactTransfer.Unpack(code, index).Data!.Progress;

        var attempt = Assert.Single(read.Questions["a.one/q2"]);
        Assert.Equal(Start, attempt.At);
        Assert.Equal(Outcome.Wrong, attempt.Outcome);
        Assert.True(attempt.First);
    }

    [Fact]
    public void ALongHistoryStaysShort()
    {
        var topics = Enumerable.Range(0, 30)
            .Select(t => ($"topic.{t}", Enumerable.Range(0, 25).Select(q => $"question-{q}").ToArray()))
            .ToArray();
        var index = Index(topics);
        var progress = new ProgressData();
        var random = new Random(7);
        var at = Start;
        foreach (var (id, questions) in topics)
        {
            at = at.AddHours(20);
            foreach (var question in questions.Take(20))
            {
                at = at.AddMinutes(random.Next(4));
                progress.Questions[$"{id}/{question}"] =
                [
                    new Attempt(at, random.Next(5) == 0 ? Outcome.Wrong : Outcome.Correct, true),
                    .. random.Next(3) == 0 ? [new Attempt(at.AddDays(1).AddMinutes(random.Next(300)), Outcome.Correct, false)] : Array.Empty<Attempt>(),
                ];
            }

            progress.Topics[id] = new TopicVisit(8, at);
            progress.Tests[id] = [new TestResult(at.AddMinutes(10), 12, 14, 280, false)];
        }

        var code = CompactTransfer.Pack(progress, null, index);

        Assert.True(code.Length < 2000, $"The code is {code.Length} characters long.");
        Assert.Equal(600, CompactTransfer.Unpack(code, index).Data!.Progress.Questions.Count);
    }

    private static SiteIndex Index(params (string Id, string[] Questions)[] topics) =>
        new([
            new SectionEntry("s", "S", [],
                topics.Select(t => new TopicEntry(t.Id, "s/" + t.Id, t.Id, Level.Junior, [Track.Backend], 10, 8, [], [], 0, t.Questions)).ToList()),
        ]);

    private static void Varint(Stream stream, ulong value)
    {
        while (value >= 0x80)
        {
            stream.WriteByte((byte)(value | 0x80));
            value >>= 7;
        }

        stream.WriteByte((byte)value);
    }
}

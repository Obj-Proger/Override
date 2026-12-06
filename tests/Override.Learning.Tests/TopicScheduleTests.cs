namespace Override.Learning.Tests;

public sealed class TopicScheduleTests
{
    private static readonly DateTimeOffset _start = new(2026, 1, 1, 10, 0, 0, TimeSpan.Zero);

    private static TopicEvent At(double days, bool success) => new(_start.AddDays(days), success);

    [Fact]
    public void NothingIsPlannedBeforeTheTopicIsDone()
    {
        var state = TopicSchedule.StateOf([At(0, false)]);

        Assert.Equal(0, state.Level);
        Assert.Null(state.Due);
    }

    [Fact]
    public void FirstSuccessPlansACheckInAWeek()
    {
        var state = TopicSchedule.StateOf([At(0, true)]);

        Assert.Equal(1, state.Level);
        Assert.Equal(_start.AddDays(7), state.Due);
    }

    [Fact]
    public void SuccessBeforeTheCheckIsDueChangesNothing()
    {
        var state = TopicSchedule.StateOf([At(0, true), At(1, true)]);

        Assert.Equal(1, state.Level);
        Assert.Equal(_start.AddDays(7), state.Due);
    }

    [Fact]
    public void DueSuccessesLengthenTheInterval()
    {
        var state = TopicSchedule.StateOf([At(0, true), At(7, true), At(28, true)]);

        Assert.Equal(3, state.Level);
        Assert.Equal(_start.AddDays(28 + 60), state.Due);
    }

    [Fact]
    public void FailureStepsDownButNotBelowTheFirstLevel()
    {
        var down = TopicSchedule.StateOf([At(0, true), At(7, true), At(10, false)]);
        var bottom = TopicSchedule.StateOf([At(0, true), At(2, false)]);

        Assert.Equal(1, down.Level);
        Assert.Equal(_start.AddDays(17), down.Due);
        Assert.Equal(1, bottom.Level);
    }

    [Fact]
    public void LevelStopsAtHalfAYear()
    {
        var events = Enumerable.Range(0, 10).Select(i => At(i * 200, true));
        var state = TopicSchedule.StateOf(events);

        Assert.Equal(TopicSchedule.MaxLevel, state.Level);
        Assert.Equal(TimeSpan.FromDays(180), state.Due - state.Last);
    }
}

public sealed class CheckDrawTests
{
    private static readonly DateTimeOffset _start = new(2026, 1, 1, 10, 0, 0, TimeSpan.Zero);

    private static List<CheckCandidate> Candidates(int count) =>
        Enumerable.Range(0, count).Select(i => new CheckCandidate($"q{i}", _start.AddDays(i))).ToList();

    [Fact]
    public void TakesTheLongestUnaskedQuestions()
    {
        var drawn = CheckDraw.Draw("topic", new DateOnly(2026, 3, 1), Candidates(20));

        Assert.Equal(4, drawn.Count);
        Assert.Equal(4, drawn.Distinct().Count());
        Assert.All(drawn, id => Assert.True(int.Parse(id[1..]) < 8));
    }

    [Fact]
    public void NeverAnsweredComeFirst()
    {
        var candidates = Candidates(20);
        candidates.Add(new CheckCandidate("new", null));

        var all = Enumerable.Range(0, 30).SelectMany(d => CheckDraw.Draw("topic", new DateOnly(2026, 3, 1).AddDays(d), candidates));

        Assert.Contains("new", all);
    }

    [Fact]
    public void SameDayGivesTheSameCheck()
    {
        var day = new DateOnly(2026, 3, 1);

        Assert.Equal(CheckDraw.Draw("topic", day, Candidates(20)), CheckDraw.Draw("topic", day, Candidates(20)));
    }

    [Fact]
    public void FewCandidatesAreAllTaken()
    {
        Assert.Equal(2, CheckDraw.Draw("topic", new DateOnly(2026, 3, 1), Candidates(2)).Count);
    }
}

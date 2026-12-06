namespace Override.Learning;

/// <summary>Something that showed how well a topic is known: a passed or failed test, a quick check, a topic check.</summary>
public sealed record TopicEvent(DateTimeOffset At, bool Success);

/// <summary>
/// Where a finished topic stands in its checks. Level 0: the topic is not finished, nothing is planned.
/// Levels 1 to 5 mean ever longer intervals before the next check.
/// </summary>
public sealed record TopicCheckState(int Level, DateTimeOffset? Last, DateTimeOffset? Due)
{
    public static readonly TopicCheckState None = new(0, null, null);

    public bool IsDue(DateTimeOffset now) => Due is { } due && due <= now;
}

/// <summary>
/// A finished topic is not reviewed question by question: now and then a few of its questions are asked as a
/// check, after 3 days, a week, two weeks and then once a month: the site is used for weeks, not years, so all
/// the checks of a topic fit into the first month after it. A check without mistakes moves
/// the topic a level up; a mistake moves it a level down, and the wrong question is reviewed as an error.
/// Like the question boxes, the state is computed from what happened, so only the events are stored.
/// </summary>
public static class TopicSchedule
{
    public const int MaxLevel = 4;

    /// <summary>Questions asked in one check of a topic.</summary>
    public const int CheckSize = 4;

    private static readonly int[] _intervalDays = [3, 7, 14, 30];

    public static TimeSpan IntervalOf(int level) => TimeSpan.FromDays(_intervalDays[Math.Clamp(level, 1, MaxLevel) - 1]);

    /// <summary>
    /// The first success finishes the topic and starts the checks. After that a success counts only when the check
    /// was due, so taking the test again the same day proves nothing new; a failure always counts.
    /// </summary>
    public static TopicCheckState StateOf(IEnumerable<TopicEvent> events)
    {
        var state = TopicCheckState.None;
        foreach (var e in events.OrderBy(e => e.At))
        {
            if (state.Level == 0)
            {
                if (e.Success)
                    state = new TopicCheckState(1, e.At, e.At + IntervalOf(1));

                continue;
            }

            if (e.Success && !state.IsDue(e.At))
                continue;

            var level = e.Success ? Math.Min(state.Level + 1, MaxLevel) : Math.Max(state.Level - 1, 1);
            state = new TopicCheckState(level, e.At, e.At + IntervalOf(level));
        }

        return state;
    }
}

/// <summary>A question that may be asked in a topic check, with the time it was last answered.</summary>
public sealed record CheckCandidate(string Id, DateTimeOffset? LastAnswer);

/// <summary>Chooses the questions of a topic check.</summary>
public static class CheckDraw
{
    /// <summary>
    /// Prefers questions not asked for the longest time, never answered first, and picks among twice as many of
    /// them at random, so checks differ. The choice depends only on the topic and the day: reopening the review
    /// the same day shows the same check.
    /// </summary>
    public static IReadOnlyList<string> Draw(string topicId, DateOnly day, IReadOnlyList<CheckCandidate> candidates, int count = TopicSchedule.CheckSize)
    {
        var pool = candidates
            .OrderBy(c => c.LastAnswer ?? DateTimeOffset.MinValue)
            .ThenBy(c => c.Id, StringComparer.Ordinal)
            .Take(count * 2)
            .ToList();

        var random = new Random(SeedOf($"{topicId}|{day:yyyy-MM-dd}"));
        return pool.OrderBy(_ => random.Next()).Take(count).Select(c => c.Id).ToList();
    }

    /// <summary>FNV-1a: string.GetHashCode differs between runs.</summary>
    private static int SeedOf(string text)
    {
        var hash = 2166136261u;
        foreach (var c in text)
            hash = (hash ^ c) * 16777619u;

        return unchecked((int)hash);
    }
}

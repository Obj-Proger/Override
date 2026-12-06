namespace Override.Learning;

/// <summary>
/// How well something is known right now, from 0 to 1. It grows with right answers spread over time
/// and fades when a review is overdue, so a topic not repeated for long shows as needing attention.
/// </summary>
public static class Strength
{
    /// <summary>Strength right after a right answer in each box: one right answer is a start, not knowledge.</summary>
    private static readonly double[] _boxStrength = [0.4, 0.6, 0.75, 0.9, 1.0];

    public static double OfQuestion(ReviewState state, DateTimeOffset now)
    {
        if (state.Box == 0 || state.LastWasProblem || state.LastReview is not { } last)
            return 0;

        var value = _boxStrength[state.Box - 1];
        var interval = ReviewSchedule.IntervalOf(state.Box);
        var overdue = now - (last + interval);

        // Past the planned review, strength halves with every further interval.
        return overdue <= TimeSpan.Zero ? value : value * Math.Pow(0.5, overdue / interval);
    }

    /// <summary>Strength of a finished topic right after a check at each level.</summary>
    private static readonly double[] _levelStrength = [0.6, 0.75, 0.85, 0.95, 1.0];

    /// <summary>
    /// A finished topic: strength by its check level, fading when a check is overdue, and lowered by open errors,
    /// half of the share of its questions that have them.
    /// </summary>
    public static double OfCheckedTopic(TopicCheckState state, int openErrors, int questions, DateTimeOffset now)
    {
        if (state.Level == 0 || state.Last is not { } last)
            return 0;

        var value = _levelStrength[state.Level - 1];
        var interval = TopicSchedule.IntervalOf(state.Level);
        var overdue = now - (last + interval);
        if (overdue > TimeSpan.Zero)
            value *= Math.Pow(0.5, overdue / interval);

        var errorShare = questions == 0 ? 0 : Math.Min(1.0, (double)openErrors / questions);
        return value * (1 - errorShare / 2);
    }

    /// <summary>The average over the questions; questions never answered count as 0.</summary>
    public static double OfTopic(IEnumerable<ReviewState> questions, DateTimeOffset now)
    {
        var values = questions.Select(q => OfQuestion(q, now)).ToList();
        return values.Count == 0 ? 0 : values.Average();
    }
}

using Override.Content.Model;
using Override.Learning;
using Override.Web.Content;

namespace Override.Web.Progress;

/// <summary>A topic that needs attention, why, and a required topic that may be the real cause.</summary>
public sealed record WeakTopic(TopicEntry Topic, double Strength, string Reason, TopicEntry? StartWith);

/// <summary>A topic check planned for today: the topic and the questions drawn for it.</summary>
public sealed record PlannedCheck(TopicEntry Topic, IReadOnlyList<string> QuestionIds);

/// <summary>
/// Today's review across the site: one session of open errors and topic checks, and how many questions are due
/// in all, counting each due check as the questions it would ask.
/// </summary>
public sealed record ReviewPlan(IReadOnlyList<DueQuestion> Errors, IReadOnlyList<PlannedCheck> Checks, int TotalDue)
{
    public int QuestionCount => Errors.Count + Checks.Sum(check => check.QuestionIds.Count);

    public int TopicCount => Errors.Select(q => q.TopicId).Concat(Checks.Select(c => c.Topic.Id)).Distinct().Count();

    /// <summary>About half a minute per question.</summary>
    public int Minutes => Math.Max(1, (int)Math.Ceiling(QuestionCount * 0.5));
}

/// <summary>Simple rules that point at weak places: no guessing, only what the answers show.</summary>
public sealed class Coach(ProgressStore progress)
{
    /// <summary>Below this strength a topic is listed as weak.</summary>
    private const double WeakStrength = 0.5;

    private const int WeakTopicsShown = 5;

    /// <summary>Open errors in one session at most: the rest wait for the next one.</summary>
    private const int ErrorsPerSession = 10;

    /// <summary>A session aims at about this many questions, errors and checks together.</summary>
    private const int SessionSize = 16;

    private const int MaxChecksPerSession = 3;

    /// <summary>
    /// Today's session. Errors come first: they are what the answers showed as not known. The rest of the session
    /// goes to checks of done topics, the longest overdue first, at least one when any is due, so that a pile of
    /// errors does not stop the checks.
    /// </summary>
    public ReviewPlan PlanReview(SiteIndex index)
    {
        var topics = index.AllTopics().ToList();
        var due = topics
            .SelectMany(topic =>
            {
                var questions = progress.DueQuestions(topic);
                if (questions.Count == 0)
                    return [];

                var strength = progress.StrengthOf(topic);
                return questions.Select(id => new DueQuestion(topic.Id, id, strength));
            })
            .ToList();

        var errors = ReviewQueue.Build(due, ErrorsPerSession);

        var now = DateTimeOffset.Now;
        var dueChecks = topics
            .Select(topic => (Topic: topic, State: progress.CheckStateOf(topic)))
            .Where(t => t.State.IsDue(now))
            .Select(t => (t.Topic, t.State, Candidates: progress.CheckCandidates(t.Topic)))
            .Where(t => t.Candidates.Count > 0)
            .OrderBy(t => t.State.Due)
            .ToList();

        var room = Math.Clamp((SessionSize - errors.Count) / TopicSchedule.CheckSize, 1, MaxChecksPerSession);
        var today = DateOnly.FromDateTime(now.Date);
        var checks = dueChecks
            .Take(room)
            .Select(t => new PlannedCheck(t.Topic, CheckDraw.Draw(t.Topic.Id, today, t.Candidates)))
            .ToList();

        var total = due.Count + dueChecks.Sum(t => Math.Min(TopicSchedule.CheckSize, t.Candidates.Count));
        return new ReviewPlan(errors, checks, total);
    }

    /// <summary>
    /// Where to go on: the unfinished topic opened last, at its furthest step; otherwise the first topic not
    /// done yet. Null when every topic is done.
    /// </summary>
    public (TopicEntry Topic, int Step)? ContinueWith(SiteIndex index)
    {
        var topics = index.AllTopics().ToList();
        var started = topics
            .Where(t => progress.StatusOf(t) == TopicStatus.Started && progress.VisitOf(t.Id) is not null)
            .MaxBy(t => progress.VisitOf(t.Id)!.LastVisit);

        if (started is not null)
            return (started, Math.Min(progress.VisitOf(started.Id)!.FurthestStep, started.Steps - 1));

        var next = topics.FirstOrDefault(t => progress.StatusOf(t) != TopicStatus.Done);
        return next is null ? null : (next, 0);
    }

    /// <summary>
    /// Topics with answers that are weak now: low strength, from open errors, overdue checks or few right answers.
    /// A single open error does not list a topic: the review takes care of it.
    /// If a required topic is weak too, it is suggested first, since the trouble often starts there.
    /// </summary>
    public IReadOnlyList<WeakTopic> WeakTopics(SiteIndex index) =>
        index.AllTopics()
            .Where(progress.HasAnswers)
            .Select(topic => (Topic: topic, Strength: progress.StrengthOf(topic)))
            .Where(t => t.Strength < WeakStrength)
            .OrderBy(t => t.Strength)
            .Take(WeakTopicsShown)
            .Select(t => new WeakTopic(t.Topic, t.Strength, ReasonFor(t.Topic, t.Strength), WeakRequirement(index, t.Topic)))
            .ToList();

    private string ReasonFor(TopicEntry topic, double strength)
    {
        if (progress.HasGaps(topic))
            return $"сила {Labels.Percent(strength)}, есть незакрытые ошибки";

        return progress.DueCount(topic) > 0 ? "пора повторить" : $"сила {Labels.Percent(strength)}";
    }

    private TopicEntry? WeakRequirement(SiteIndex index, TopicEntry topic) =>
        index.AllTopics()
            .Where(t => t.Id != topic.Id)
            .FirstOrDefault(t => progress.HasAnswers(t)
                && progress.StrengthOf(t) < WeakStrength
                && topic.Requires.Contains(t.Id));
}

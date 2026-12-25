using System.IO.Compression;
using System.Text;
using Override.Content.Model;
using Override.Learning;
using Override.Web.Content;

namespace Override.Web.Progress;

/// <summary>
/// The short form of a transfer link: binary, deflated, base64url. Questions are not named in it: for every topic it
/// holds a bitmap over the topic's own list of questions, so both sites must have the same list, which a fingerprint
/// of all topic and question ids checks. The fields go in separate blocks (counts, outcomes, times), each of which
/// compresses well on its own, and times are whole minutes stored as small differences. Links of the earlier forms,
/// which named questions by 32-bit hashes, still open.
/// </summary>
public static class CompactTransfer
{
    public const byte FormatVersion = 4;

    /// <summary>The form with hashed names, without topic checks: links made before them still open.</summary>
    private const byte PreviousVersion = 2;

    /// <summary>The form with hashed names and topic checks.</summary>
    private const byte HashedVersion = 3;

    /// <summary>Times are minutes from this moment.</summary>
    private static readonly DateTimeOffset Epoch = new(2024, 1, 1, 0, 0, 0, TimeSpan.Zero);

    public static string Pack(ProgressData progress, LearnerProfile? profile, SiteIndex index)
    {
        var topics = TopicsOf(index);
        var structure = new Writer(new MemoryStream());
        var info = new Writer(new MemoryStream());
        var counts = new Writer(new MemoryStream());
        var outcomes = new Writer(new MemoryStream());
        var variants = new Writer(new MemoryStream());
        var times = new Writer(new MemoryStream());

        var present = new byte[(topics.Count + 7) / 8];
        var bitmaps = new List<byte[]>();
        long lastFirst = 0;
        for (var i = 0; i < topics.Count; i++)
        {
            var (id, questions) = topics[i];
            var answers = questions
                .Select(question => (Key: $"{id}/{question}", Attempts: progress.Questions.GetValueOrDefault($"{id}/{question}")))
                .ToList();
            var hasVisit = progress.Topics.TryGetValue(id, out var visit);
            var hasKnown = progress.KnownTopics.TryGetValue(id, out var known);
            var tests = progress.Tests.GetValueOrDefault(id) ?? [];
            var checks = progress.Checks.GetValueOrDefault(id) ?? [];
            if (!hasVisit && !hasKnown && tests.Count == 0 && checks.Count == 0 && answers.All(a => a.Attempts is not { Count: > 0 }))
                continue;

            present[i / 8] |= (byte)(1 << (i % 8));
            var bitmap = new byte[(questions.Count + 7) / 8];
            for (var q = 0; q < answers.Count; q++)
            {
                if (answers[q].Attempts is not { Count: > 0 } attempts)
                    continue;

                bitmap[q / 8] |= (byte)(1 << (q % 8));
                counts.Count(attempts.Count);
                variants.Count(progress.Variants.GetValueOrDefault(answers[q].Key));
                long previous = 0;
                for (var j = 0; j < attempts.Count; j++)
                {
                    var minute = MinuteOf(attempts[j].At);
                    outcomes.Byte((byte)(((int)attempts[j].Outcome << 1) | (attempts[j].First ? 1 : 0)));
                    times.Signed(j == 0 ? minute - lastFirst : minute - previous);
                    if (j == 0)
                        lastFirst = minute;
                    previous = minute;
                }
            }

            bitmaps.Add(bitmap);
            info.Byte((byte)((hasVisit ? 1 : 0) | (hasKnown ? 2 : 0)));
            if (hasVisit)
            {
                info.Count(visit!.FurthestStep);
                info.Time(visit.LastVisit);
            }

            if (hasKnown)
                info.Time(known);

            info.Count(tests.Count);
            foreach (var result in tests)
            {
                info.Time(result.At);
                info.Count(result.Correct);
                info.Count(result.Total);
                info.Count(result.Seconds);
                info.Byte(result.TimedOut ? (byte)1 : (byte)0);
            }

            info.Count(checks.Count);
            foreach (var result in checks)
            {
                info.Time(result.At);
                info.Count(result.Correct);
                info.Count(result.Total);
            }
        }

        structure.Bytes(present);
        foreach (var bitmap in bitmaps)
            structure.Bytes(bitmap);

        using var buffer = new MemoryStream();
        using (var deflate = new DeflateStream(buffer, CompressionLevel.SmallestSize, leaveOpen: true))
        {
            var writer = new Writer(deflate);
            writer.Byte(FormatVersion);
            WriteProfile(writer, profile);
            writer.UInt(Fingerprint(topics));
            foreach (var block in new[] { structure, info, counts, outcomes, variants, times })
                writer.Block(block);
        }

        return Convert.ToBase64String(buffer.ToArray()).TrimEnd('=').Replace('+', '-').Replace('/', '_');
    }

    /// <summary>
    /// Reads a code made by <see cref="Pack"/> or by an earlier form; no data if it is damaged or of another format,
    /// and a note when it was made by a site with other questions, so that updating the page would help.
    /// </summary>
    public static TransferReading Unpack(string code, SiteIndex index)
    {
        try
        {
            var base64 = code.Replace('-', '+').Replace('_', '/');
            var bytes = Convert.FromBase64String(base64 + new string('=', (4 - base64.Length % 4) % 4));
            using var deflate = new DeflateStream(new MemoryStream(bytes), CompressionMode.Decompress);
            var reader = new Reader(deflate);
            return reader.Byte() switch
            {
                FormatVersion => UnpackBitmaps(reader, index),
                HashedVersion => new TransferReading(UnpackHashed(reader, index, withChecks: true)),
                PreviousVersion => new TransferReading(UnpackHashed(reader, index, withChecks: false)),
                _ => new TransferReading(null),
            };
        }
        catch (Exception exception) when (exception is FormatException or InvalidDataException or EndOfStreamException
                                              or ArgumentOutOfRangeException or OverflowException)
        {
            return new TransferReading(null);
        }
    }

    private static TransferReading UnpackBitmaps(Reader reader, SiteIndex index)
    {
        var profile = ReadProfile(reader);
        var topics = TopicsOf(index);
        if (reader.UInt() != Fingerprint(topics))
            return new TransferReading(null, OtherSiteVersion: true);

        var structure = reader.Block();
        var info = reader.Block();
        var counts = reader.Block();
        var outcomes = reader.Block();
        var variants = reader.Block();
        var times = reader.Block();

        var progress = new ProgressData();
        var present = structure.Bytes((topics.Count + 7) / 8);
        long lastFirst = 0;
        for (var i = 0; i < topics.Count; i++)
        {
            if ((present[i / 8] & (1 << (i % 8))) == 0)
                continue;

            var (id, questions) = topics[i];
            var bitmap = structure.Bytes((questions.Count + 7) / 8);
            for (var q = 0; q < questions.Count; q++)
            {
                if ((bitmap[q / 8] & (1 << (q % 8))) == 0)
                    continue;

                var key = $"{id}/{questions[q]}";
                var attempts = new List<Attempt>();
                var count = counts.Count();
                var variant = variants.Count();
                long previous = 0;
                for (var j = 0; j < count; j++)
                {
                    var packed = outcomes.Byte();
                    var minute = (j == 0 ? lastFirst : previous) + times.Signed();
                    if (j == 0)
                        lastFirst = minute;
                    previous = minute;
                    attempts.Add(new Attempt(Epoch.AddMinutes(minute).ToLocalTime(), ToOutcome(packed >> 1), (packed & 1) == 1));
                }

                if (count == 0)
                    throw new InvalidDataException("A question without attempts.");

                progress.Questions[key] = attempts;
                if (variant > 0)
                    progress.Variants[key] = variant;
            }

            var flags = info.Byte();
            if ((flags & 1) != 0)
                progress.Topics[id] = new TopicVisit(info.Count(), info.Time());
            if ((flags & 2) != 0)
                progress.KnownTopics[id] = info.Time();

            var tests = new List<TestResult>();
            for (var j = info.Count(); j > 0; j--)
                tests.Add(new TestResult(info.Time(), info.Count(), info.Count(), info.Count(), info.Byte() == 1));
            if (tests.Count > 0)
                progress.Tests[id] = tests;

            var checks = new List<CheckResult>();
            for (var j = info.Count(); j > 0; j--)
                checks.Add(new CheckResult(info.Time(), info.Count(), info.Count()));
            if (checks.Count > 0)
                progress.Checks[id] = checks;
        }

        return new TransferReading(new TransferData(ProgressTransfer.CurrentVersion, progress, profile));
    }

    private static TransferData UnpackHashed(Reader reader, SiteIndex index, bool withChecks)
    {
        var names = KnownNames(index);
        string? Name(uint hash) => names.GetValueOrDefault(hash);

        var profile = ReadProfile(reader);
        var progress = new ProgressData();

        for (var i = reader.Count(); i > 0; i--)
        {
            var key = Name(reader.Hash());
            var attempts = new List<Attempt>();
            for (var j = reader.Count(); j > 0; j--)
            {
                var at = reader.Time();
                var packed = reader.Byte();
                attempts.Add(new Attempt(at, ToOutcome(packed >> 1), (packed & 1) == 1));
            }

            if (key is not null)
                progress.Questions[key] = attempts;
        }

        for (var i = reader.Count(); i > 0; i--)
        {
            var id = Name(reader.Hash());
            var visit = new TopicVisit(reader.Count(), reader.Time());
            if (id is not null)
                progress.Topics[id] = visit;
        }

        for (var i = reader.Count(); i > 0; i--)
        {
            var id = Name(reader.Hash());
            var at = reader.Time();
            if (id is not null)
                progress.KnownTopics[id] = at;
        }

        for (var i = reader.Count(); i > 0; i--)
        {
            var id = Name(reader.Hash());
            var results = new List<TestResult>();
            for (var j = reader.Count(); j > 0; j--)
                results.Add(new TestResult(reader.Time(), reader.Count(), reader.Count(), reader.Count(), reader.Byte() == 1));

            if (id is not null)
                progress.Tests[id] = results;
        }

        for (var i = reader.Count(); i > 0; i--)
        {
            var key = Name(reader.Hash());
            var variant = reader.Count();
            if (key is not null)
                progress.Variants[key] = variant;
        }

        for (var i = withChecks ? reader.Count() : 0; i > 0; i--)
        {
            var id = Name(reader.Hash());
            var results = new List<CheckResult>();
            for (var j = reader.Count(); j > 0; j--)
                results.Add(new CheckResult(reader.Time(), reader.Count(), reader.Count()));

            if (id is not null)
                progress.Checks[id] = results;
        }

        return new TransferData(ProgressTransfer.CurrentVersion, progress, profile);
    }

    /// <summary>Every topic in program order with its questions, in the order of the site's index.</summary>
    private static List<(string Id, IReadOnlyList<string> Questions)> TopicsOf(SiteIndex index) =>
        index.AllTopics()
            .Select(topic => (topic.Id, (IReadOnlyList<string>)(topic.QuestionIds ?? topic.CheckedQuestions.Select(q => q.Id).ToList())))
            .ToList();

    /// <summary>Changes whenever a topic or a question is added, removed, renamed or moved.</summary>
    private static uint Fingerprint(List<(string Id, IReadOnlyList<string> Questions)> topics)
    {
        var text = new StringBuilder();
        foreach (var (id, questions) in topics)
        {
            text.Append(id).Append('\n');
            foreach (var question in questions)
                text.Append(question).Append('\n');
            text.Append('\n');
        }

        return HashOf(text.ToString());
    }

    private static long MinuteOf(DateTimeOffset at) => (long)Math.Floor((at - Epoch).TotalMinutes);

    /// <summary>FNV-1a over the UTF-8 bytes: stable across runs and platforms, unlike string.GetHashCode.</summary>
    public static uint HashOf(string text)
    {
        var hash = 2166136261u;
        foreach (var b in Encoding.UTF8.GetBytes(text))
            hash = (hash ^ b) * 16777619u;

        return hash;
    }

    /// <summary>Every topic id and every "topic/question" key the site knows, by hash.</summary>
    private static Dictionary<uint, string> KnownNames(SiteIndex index)
    {
        var names = new Dictionary<uint, string>();
        foreach (var topic in index.AllTopics())
        {
            names.TryAdd(HashOf(topic.Id), topic.Id);
            foreach (var question in topic.QuestionIds ?? topic.CheckedQuestions.Select(q => q.Id).ToList())
            {
                var key = $"{topic.Id}/{question}";
                names.TryAdd(HashOf(key), key);
            }
        }

        return names;
    }

    private static void WriteProfile(Writer writer, LearnerProfile? profile)
    {
        if (profile is null)
        {
            writer.Byte(0);
            return;
        }

        writer.Byte(1);
        writer.Byte((byte)profile.Level);
        writer.Byte((byte)profile.Track);
        var stacks = profile.StackLevels ?? new Dictionary<string, Level>();
        writer.Count(stacks.Count);
        foreach (var (stack, level) in stacks)
        {
            writer.Text(stack);
            writer.Byte((byte)level);
        }
    }

    private static LearnerProfile? ReadProfile(Reader reader)
    {
        if (reader.Byte() == 0)
            return null;

        var level = ToEnum<Level>(reader.Byte());
        var track = ToEnum<Track>(reader.Byte());
        var stacks = new Dictionary<string, Level>();
        for (var i = reader.Count(); i > 0; i--)
        {
            var stack = reader.Text();
            stacks[stack] = ToEnum<Level>(reader.Byte());
        }

        return new LearnerProfile(level, track, stacks.Count > 0 ? stacks : null);
    }

    private static Outcome ToOutcome(int value) => ToEnum<Outcome>((byte)value);

    private static T ToEnum<T>(byte value) where T : struct, Enum =>
        Enum.IsDefined(typeof(T), (int)value) ? (T)(object)(int)value : throw new InvalidDataException($"Unknown {typeof(T).Name} {value}.");

    /// <summary>Unsigned numbers take 1 byte up to 127, 2 bytes up to 16383 and so on.</summary>
    private sealed class Writer(Stream stream)
    {
        private long _lastMinute;

        public void Byte(byte value) => stream.WriteByte(value);

        public void Count(int value)
        {
            ArgumentOutOfRangeException.ThrowIfNegative(value);
            Number((ulong)value);
        }

        public void Hash(string text) => UInt(HashOf(text));

        public void UInt(uint value)
        {
            for (var i = 0; i < 4; i++)
                stream.WriteByte((byte)(value >> (8 * i)));
        }

        public void Bytes(byte[] bytes) => stream.Write(bytes);

        /// <summary>What a writer over a memory stream has written so far.</summary>
        public byte[] Written() => ((MemoryStream)stream).ToArray();

        /// <summary>Another writer's bytes, after their length.</summary>
        public void Block(Writer block)
        {
            var bytes = block.Written();
            Count(bytes.Length);
            stream.Write(bytes);
        }

        /// <summary>A signed number, zigzag-encoded: small differences either way take one byte.</summary>
        public void Signed(long value) => Number((ulong)((value << 1) ^ (value >> 63)));

        public void Text(string text)
        {
            var bytes = Encoding.UTF8.GetBytes(text);
            Count(bytes.Length);
            stream.Write(bytes);
        }

        /// <summary>Minutes since the previous time written, zigzag-encoded, since times are not always in order.</summary>
        public void Time(DateTimeOffset at)
        {
            var minute = (long)Math.Floor((at - Epoch).TotalMinutes);
            Signed(minute - _lastMinute);
            _lastMinute = minute;
        }

        private void Number(ulong value)
        {
            while (value >= 0x80)
            {
                stream.WriteByte((byte)(value | 0x80));
                value >>= 7;
            }

            stream.WriteByte((byte)value);
        }
    }

    private sealed class Reader(Stream stream)
    {
        private long _lastMinute;

        public byte Byte() => stream.ReadByte() is var value and >= 0 ? (byte)value : throw new EndOfStreamException();

        public int Count() => checked((int)Number());

        public uint Hash() => UInt();

        public uint UInt()
        {
            uint value = 0;
            for (var i = 0; i < 4; i++)
                value |= (uint)Byte() << (8 * i);

            return value;
        }

        public byte[] Bytes(int count)
        {
            var bytes = new byte[count];
            stream.ReadExactly(bytes);
            return bytes;
        }

        /// <summary>A block written by <see cref="Writer.Block"/>, to read on its own.</summary>
        public Reader Block() => new(new MemoryStream(Bytes(Count())));

        public long Signed()
        {
            var zigzag = Number();
            return (long)(zigzag >> 1) ^ -(long)(zigzag & 1);
        }

        public string Text() => Encoding.UTF8.GetString(Bytes(Count()));

        public DateTimeOffset Time()
        {
            _lastMinute += Signed();
            return Epoch.AddMinutes(_lastMinute).ToLocalTime();
        }

        private ulong Number()
        {
            ulong value = 0;
            for (var shift = 0; shift < 64; shift += 7)
            {
                var b = Byte();
                value |= (ulong)(b & 0x7F) << shift;
                if (b < 0x80)
                    return value;
            }

            throw new InvalidDataException("A number is too long.");
        }
    }
}

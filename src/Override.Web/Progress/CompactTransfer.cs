using System.IO.Compression;
using System.Text;
using Override.Content.Model;
using Override.Learning;
using Override.Web.Content;

namespace Override.Web.Progress;

/// <summary>
/// The short form of a transfer link: binary, deflated, base64url. Topic and question ids are stored as 32-bit
/// hashes and found again in the site's own index when the link is read, and times are whole minutes stored as
/// differences. That makes the link about three times shorter than the JSON form. Ids the reading site does not
/// know (a question removed since) are dropped, as the progress store drops them anyway.
/// </summary>
public static class CompactTransfer
{
    public const byte FormatVersion = 3;

    /// <summary>The previous format, without topic checks: links made before them still open.</summary>
    private const byte PreviousVersion = 2;

    /// <summary>Times are minutes from this moment.</summary>
    private static readonly DateTimeOffset Epoch = new(2024, 1, 1, 0, 0, 0, TimeSpan.Zero);

    public static string Pack(ProgressData progress, LearnerProfile? profile)
    {
        using var buffer = new MemoryStream();
        using (var deflate = new DeflateStream(buffer, CompressionLevel.SmallestSize, leaveOpen: true))
        {
            var writer = new Writer(deflate);
            writer.Byte(FormatVersion);
            WriteProfile(writer, profile);

            writer.Count(progress.Questions.Count);
            foreach (var (key, attempts) in progress.Questions)
            {
                writer.Hash(key);
                writer.Count(attempts.Count);
                foreach (var attempt in attempts)
                {
                    writer.Time(attempt.At);
                    writer.Byte((byte)(((int)attempt.Outcome << 1) | (attempt.First ? 1 : 0)));
                }
            }

            writer.Count(progress.Topics.Count);
            foreach (var (id, visit) in progress.Topics)
            {
                writer.Hash(id);
                writer.Count(visit.FurthestStep);
                writer.Time(visit.LastVisit);
            }

            writer.Count(progress.KnownTopics.Count);
            foreach (var (id, at) in progress.KnownTopics)
            {
                writer.Hash(id);
                writer.Time(at);
            }

            writer.Count(progress.Tests.Count);
            foreach (var (id, results) in progress.Tests)
            {
                writer.Hash(id);
                writer.Count(results.Count);
                foreach (var result in results)
                {
                    writer.Time(result.At);
                    writer.Count(result.Correct);
                    writer.Count(result.Total);
                    writer.Count(result.Seconds);
                    writer.Byte(result.TimedOut ? (byte)1 : (byte)0);
                }
            }

            writer.Count(progress.Variants.Count);
            foreach (var (key, index) in progress.Variants)
            {
                writer.Hash(key);
                writer.Count(index);
            }

            writer.Count(progress.Checks.Count);
            foreach (var (id, results) in progress.Checks)
            {
                writer.Hash(id);
                writer.Count(results.Count);
                foreach (var result in results)
                {
                    writer.Time(result.At);
                    writer.Count(result.Correct);
                    writer.Count(result.Total);
                }
            }
        }

        return Convert.ToBase64String(buffer.ToArray()).TrimEnd('=').Replace('+', '-').Replace('/', '_');
    }

    /// <summary>Reads a code made by <see cref="Pack"/>; null if it is damaged or of another format.</summary>
    public static TransferData? Unpack(string code, SiteIndex index)
    {
        try
        {
            var base64 = code.Replace('-', '+').Replace('_', '/');
            var bytes = Convert.FromBase64String(base64 + new string('=', (4 - base64.Length % 4) % 4));
            using var deflate = new DeflateStream(new MemoryStream(bytes), CompressionMode.Decompress);
            var reader = new Reader(deflate);
            var version = reader.Byte();
            if (version is not (FormatVersion or PreviousVersion))
                return null;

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

            for (var i = version == PreviousVersion ? 0 : reader.Count(); i > 0; i--)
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
        catch (Exception exception) when (exception is FormatException or InvalidDataException or EndOfStreamException
                                              or ArgumentOutOfRangeException or OverflowException)
        {
            return null;
        }
    }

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

        public void Hash(string text)
        {
            var hash = HashOf(text);
            for (var i = 0; i < 4; i++)
                stream.WriteByte((byte)(hash >> (8 * i)));
        }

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
            var delta = minute - _lastMinute;
            _lastMinute = minute;
            Number((ulong)((delta << 1) ^ (delta >> 63)));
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

        public uint Hash()
        {
            uint hash = 0;
            for (var i = 0; i < 4; i++)
                hash |= (uint)Byte() << (8 * i);

            return hash;
        }

        public string Text()
        {
            var bytes = new byte[Count()];
            stream.ReadExactly(bytes);
            return Encoding.UTF8.GetString(bytes);
        }

        public DateTimeOffset Time()
        {
            var zigzag = Number();
            var delta = (long)(zigzag >> 1) ^ -(long)(zigzag & 1);
            _lastMinute += delta;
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

using System;
using HouseEdge.Core.Contracts;

namespace HouseEdge.MiniGames
{
    /// <summary>
    /// Pure reflex/timing grading (ARCHITECTURE §5.5, D-08). The session consumes abstract
    /// "key pressed" submissions only; keyboard binding (and disabling the mouse) is the view layer's job,
    /// so this class stays Unity-free and testable.
    ///
    /// Grading semantics per kind:
    /// - TimingBar / TimingStopwatch: |TimingErrorSeconds| against Perfect/Good windows
    ///   (Poor up to 2.5x the good window, then Miss).
    /// - ReflexWindow: ReactionSeconds against the same windows (hosts configure reaction-sized windows).
    /// - SequenceKeys: EnteredSequence vs TargetSequence (positional accuracy; extra length penalised).
    /// Quality is a single 0..1 number for the cheat-resolution formulas (WP9); IsSuccess = Perfect or Good.
    /// </summary>
    public class ReflexChallengeSession : IReflexChallengeSession
    {
        private const string SequenceAlphabet = "ABCDEFGHJKLMNPRSTUVWXYZ23456789";

        public ReflexKind Kind { get; private set; }

        /// <summary>Null until Submit is called.</summary>
        public ReflexResult Result { get; private set; }

        /// <summary>Clone of the config passed to Start.</summary>
        public ReflexChallengeConfig Config { get; private set; }

        /// <summary>Sequence the player must enter (SequenceKeys). Generated at Start unless an override is supplied.</summary>
        public string TargetSequence { get; private set; } = "";

        private bool _started;
        private bool _submitted;

        public void Start(ReflexChallengeConfig config)
        {
            Start(config, null);
        }

        /// <param name="targetSequenceOverride">Optional host/view-chosen sequence; generated deterministically when null.</param>
        public void Start(ReflexChallengeConfig config, string targetSequenceOverride)
        {
            if (config == null) throw new ArgumentNullException(nameof(config));
            Config = Clone(config);
            Kind = Config.Kind;
            _started = true;
            _submitted = false;
            Result = null;
            TargetSequence = !string.IsNullOrEmpty(targetSequenceOverride)
                ? NormalizeSequence(targetSequenceOverride)
                : GenerateSequence(Config);
        }

        public ReflexResult Submit(ReflexSubmission submission)
        {
            if (!_started) throw new InvalidOperationException("Reflex challenge has not been started. Call Start first.");
            if (_submitted) throw new InvalidOperationException("Reflex challenge was already submitted.");
            if (submission == null) throw new ArgumentNullException(nameof(submission));

            Result = Grade(Config, submission, TargetSequence);
            _submitted = true;
            return Result;
        }

        /// <summary>
        /// Convenience for timing views: a key press at <paramref name="elapsedSeconds"/> on a start-to-target
        /// sweep (TimingBar/TimingStopwatch). Converts to a signed timing error and submits.
        /// </summary>
        public ReflexResult SubmitKeyPress(float elapsedSeconds)
        {
            if (!_started) throw new InvalidOperationException("Reflex challenge has not been started. Call Start first.");
            return Submit(new ReflexSubmission
            {
                TimingErrorSeconds = elapsedSeconds - Config.TargetSeconds,
                ReactionSeconds = elapsedSeconds
            });
        }

        public static ReflexResult Grade(ReflexChallengeConfig config, ReflexSubmission submission, string targetSequence)
        {
            if (config == null) throw new ArgumentNullException(nameof(config));
            if (submission == null) throw new ArgumentNullException(nameof(submission));

            float perfect = EffectiveWindow(config.PerfectWindowSeconds, 0.05f);
            float good = EffectiveWindow(config.GoodWindowSeconds, 0.20f);
            if (good < perfect) good = perfect;

            switch (config.Kind)
            {
                case ReflexKind.SequenceKeys:
                    return GradeSequence(submission.EnteredSequence, targetSequence);
                case ReflexKind.ReflexWindow:
                    return GradeTiming(Math.Abs(submission.ReactionSeconds), perfect, good, IsUsable(submission.ReactionSeconds));
                default: // TimingBar, TimingStopwatch
                    return GradeTiming(Math.Abs(submission.TimingErrorSeconds), perfect, good, IsUsable(submission.TimingErrorSeconds));
            }
        }

        private static bool IsUsable(float value)
        {
            return !float.IsNaN(value) && !float.IsInfinity(value);
        }

        private static float EffectiveWindow(float value, float fallback)
        {
            return IsUsable(value) && value > 0f ? value : fallback;
        }

        /// <summary>Grades an absolute timing error. Quality: Perfect band maps 1.0-&gt;0.9, Good 0.9-&gt;0.6, Poor 0.6-&gt;0.25, then decays to 0.</summary>
        public static ReflexResult GradeTiming(float absoluteErrorSeconds, float perfectWindowSeconds, float goodWindowSeconds, bool usable)
        {
            if (!usable || float.IsNaN(absoluteErrorSeconds) || float.IsInfinity(absoluteErrorSeconds))
                return new ReflexResult { Grade = ReflexGrade.Miss, Quality = 0f, IsSuccess = false };

            float perfect = EffectiveWindow(perfectWindowSeconds, 0.05f);
            float good = EffectiveWindow(goodWindowSeconds, 0.20f);
            if (good < perfect) good = perfect;
            float error = Math.Abs(absoluteErrorSeconds);

            ReflexGrade grade;
            float quality;
            if (error <= perfect)
            {
                grade = ReflexGrade.Perfect;
                quality = 1f - 0.1f * (error / perfect);
            }
            else if (error <= good)
            {
                grade = ReflexGrade.Good;
                quality = Lerp(0.9f, 0.6f, (error - perfect) / (good - perfect));
            }
            else if (error <= 2.5f * good)
            {
                grade = ReflexGrade.Poor;
                quality = Lerp(0.6f, 0.25f, (error - good) / (1.5f * good));
            }
            else
            {
                grade = ReflexGrade.Miss;
                float decay = (error - 2.5f * good) / (2.5f * good);
                quality = 0.25f * (1f - decay);
            }

            quality = MiniGameHelpers.Clamp01(quality);
            return new ReflexResult
            {
                Grade = grade,
                Quality = quality,
                IsSuccess = grade == ReflexGrade.Perfect || grade == ReflexGrade.Good
            };
        }

        public static ReflexResult GradeSequence(string enteredSequence, string targetSequence)
        {
            string target = NormalizeSequence(targetSequence);
            string entered = NormalizeSequence(enteredSequence);
            if (target.Length == 0)
                return new ReflexResult { Grade = ReflexGrade.Miss, Quality = 0f, IsSuccess = false };

            int matches = 0;
            int compared = Math.Min(entered.Length, target.Length);
            for (int i = 0; i < compared; i++)
                if (entered[i] == target[i]) matches++;

            float accuracy = matches / (float)target.Length;
            if (entered.Length > target.Length)
                accuracy *= target.Length / (float)entered.Length;
            accuracy = MiniGameHelpers.Clamp01(accuracy);

            ReflexGrade grade;
            if (entered == target) grade = ReflexGrade.Perfect;
            else if (accuracy >= 0.75f) grade = ReflexGrade.Good;
            else if (accuracy >= 0.4f) grade = ReflexGrade.Poor;
            else grade = ReflexGrade.Miss;

            return new ReflexResult
            {
                Grade = grade,
                Quality = accuracy,
                IsSuccess = grade == ReflexGrade.Perfect || grade == ReflexGrade.Good
            };
        }

        /// <summary>
        /// Deterministic target sequence from config values (no RNG available in the contract's Start signature).
        /// Same config =&gt; same sequence; hosts that want variety pass the override overload.
        /// </summary>
        public static string GenerateSequence(ReflexChallengeConfig config)
        {
            int length = config != null ? config.SequenceLength : 4;
            if (length <= 0) length = 4;
            if (length > 32) length = 32;

            uint state = 2166136261u;
            unchecked
            {
                state = (state ^ (uint)length) * 16777619u;
                int difficultyBits = config != null ? (int)Math.Round(MiniGameHelpers.Clamp01(config.Difficulty) * 1000f) : 500;
                state = (state ^ (uint)difficultyBits) * 16777619u;
                int targetBits = config != null ? (int)Math.Round(Math.Abs(config.TargetSeconds) * 100f) : 200;
                state = (state ^ (uint)targetBits) * 16777619u;
            }
            if (state == 0) state = 123456789u;

            var chars = new char[length];
            for (int i = 0; i < length; i++)
            {
                // xorshift32
                state ^= state << 13;
                state ^= state >> 17;
                state ^= state << 5;
                chars[i] = SequenceAlphabet[(int)(state % (uint)SequenceAlphabet.Length)];
            }
            return new string(chars);
        }

        private static string NormalizeSequence(string sequence)
        {
            if (string.IsNullOrEmpty(sequence)) return "";
            string upper = sequence.Trim().ToUpperInvariant();
            var kept = new char[upper.Length];
            int count = 0;
            for (int i = 0; i < upper.Length; i++)
            {
                char c = upper[i];
                if (c != ' ' && c != '-' && c != '_') kept[count++] = c;
            }
            return new string(kept, 0, count);
        }

        private static float Lerp(float from, float to, float t)
        {
            t = MiniGameHelpers.Clamp01(t);
            return from + (to - from) * t;
        }

        private static ReflexChallengeConfig Clone(ReflexChallengeConfig config)
        {
            return new ReflexChallengeConfig
            {
                Kind = config.Kind,
                TargetSeconds = config.TargetSeconds,
                PerfectWindowSeconds = config.PerfectWindowSeconds,
                GoodWindowSeconds = config.GoodWindowSeconds,
                SequenceLength = config.SequenceLength,
                Difficulty = config.Difficulty
            };
        }
    }
}

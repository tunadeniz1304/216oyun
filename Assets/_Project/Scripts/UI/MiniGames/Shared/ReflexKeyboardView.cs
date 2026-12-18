using System;
using System.Text;
using UnityEngine;
using HouseEdge.Core.Contracts;
using HouseEdge.MiniGames;
using HouseEdge.Simulation;

namespace HouseEdge.UI
{
    // Klavye refleks görünümü iskeleti (§5.5, §9.3): saf IReflexChallengeSession'ı
    // (WP3 çekirdeği) IKeyboardReflexInputSource ile sürer. Zamanlama yalnızca
    // görünümde ilerler; puanlama saf katmandadır.
    public class ReflexKeyboardView : MonoBehaviour
    {
        [SerializeField] private float _barPeriodSeconds = StreetCheatTiming.HiLoBarPeriodSeconds;
        [SerializeField] private float _barTargetPosition = StreetCheatTiming.HiLoBarTargetPosition;

        public event Action<ReflexResult> ChallengeCompleted;

        public float ElapsedSeconds { get; private set; }
        public float BarPosition01 { get; private set; }
        public bool IsRunning { get; private set; }

        // Görsel zamanlama çubuğu/dizi gösterimi için salt-okunur erişim (H-04/H-07).
        public ReflexChallengeConfig ActiveConfig { get { return _config; } }
        public float BarPeriodSeconds
        {
            get
            {
                float basePeriod = _barPeriodSeconds > 0f ? _barPeriodSeconds : 2f;
                // A11Y18-02: Assist=Slow çubuk periyodunu ×1,5 yapar (Normal/Wide ×1).
                return basePeriod * A11ySettings.AssistBarPeriodMultiplier;
            }
        }
        public float BarTargetPosition01 { get { return _barTargetPosition; } }
        public string EnteredSequenceText { get { return _sequence.ToString(); } }
        public string TargetSequenceText
        {
            get
            {
                var challenge = _session as ReflexChallengeSession;
                return challenge != null ? challenge.TargetSequence : "";
            }
        }

        /// <summary>Masa kapatılırsa/değiştirilirse çalışan meydan okumayı sessizce iptal eder.</summary>
        public void CancelChallenge()
        {
            IsRunning = false;
            _sequence.Clear();
        }

        private IReflexChallengeSession _session;
        private IKeyboardReflexInputSource _input;
        private ReflexChallengeConfig _config;
        private readonly StringBuilder _sequence = new StringBuilder();

        public void Configure(IReflexChallengeSession session, IKeyboardReflexInputSource input, ReflexChallengeConfig config)
        {
            _session = session;
            _input = input;
            _config = config;
        }

        public void StartChallenge(string targetSequenceOverride = null)
        {
            if (_session == null || _input == null || _config == null) return;
            var sequenceSession = _session as ReflexChallengeSession;
            if (sequenceSession != null && !string.IsNullOrEmpty(targetSequenceOverride))
                sequenceSession.Start(_config, targetSequenceOverride);
            else
                _session.Start(_config);
            _input.Reset();
            _sequence.Clear();
            ElapsedSeconds = 0f;
            BarPosition01 = 0f;
            IsRunning = true;
        }

        private void Update()
        {
            if (!IsRunning || _session == null || _input == null || _config == null) return;
            ElapsedSeconds += Time.deltaTime;
            float period = BarPeriodSeconds;
            BarPosition01 = (ElapsedSeconds % period) / period;

            if (_config.Kind == ReflexKind.SequenceKeys)
            {
                _sequence.Append(_input.ConsumeTypedText());
                if (_sequence.Length >= Math.Max(1, _config.SequenceLength))
                {
                    var sub = new ReflexSubmission();
                    sub.EnteredSequence = _sequence.ToString();
                    Finish(sub);
                }
                return;
            }

            if (!_input.ConsumeConfirmPressed()) return;
            // Refleks penceresinde işaretten önce basmak tepki değildir; erken basış yoksayılır
            // (aksi halde ReactionSeconds 0'a kırpılıp kusursuz sayılırdı).
            if (_config.Kind == ReflexKind.ReflexWindow && ElapsedSeconds < _config.TargetSeconds) return;
            var submission = new ReflexSubmission();
            switch (_config.Kind)
            {
                case ReflexKind.TimingBar:
                    submission.TimingErrorSeconds =
                        Math.Abs(BarPosition01 - _barTargetPosition) * period;
                    break;
                case ReflexKind.ReflexWindow:
                    submission.ReactionSeconds = Math.Max(0f, ElapsedSeconds - _config.TargetSeconds);
                    break;
                default: // TimingStopwatch
                    submission.TimingErrorSeconds = Math.Abs(ElapsedSeconds - _config.TargetSeconds);
                    break;
            }
            Finish(submission);
        }

        private void OnDisable()
        {
            IsRunning = false;
        }

        private void Finish(ReflexSubmission submission)
        {
            IsRunning = false;
            ReflexResult result = _session.Submit(submission);
            if (ChallengeCompleted != null) ChallengeCompleted(result);
        }
    }
}

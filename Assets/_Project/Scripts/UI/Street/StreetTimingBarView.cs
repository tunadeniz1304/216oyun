using System.Collections.Generic;
using HouseEdge.Core.Contracts;
using HouseEdge.Simulation;
using UnityEngine;
using UnityEngine.UI;

namespace HouseEdge.UI
{
    /// <summary>
    /// Hile zamanlama çubuğunun görsel sunumu (H-04): hareketli imleç, altın
    /// perfect ve yeşil good bölgeleri, SPACE etiketi. Üç kâğıt oyununda
    /// çubuk yerine hedef tuş dizisi harf harf gösterilir (H-07).
    /// Bölge hesabı StreetTimingBarModel/StreetSequenceDisplay'dedir (saf).
    /// </summary>
    public class StreetTimingBarView : MonoBehaviour
    {
        private ReflexKeyboardView _reflexView;
        private Image _goodZone;
        private Image _perfectZone;
        private RectTransform _marker;
        private GameObject _barRoot;
        private GameObject _sequenceRoot;
        private Image[] _seqKeyImages;
        private TMPro.TextMeshProUGUI[] _seqKeyTexts;

        private void Awake()
        {
            _goodZone = UiLookup.FindImage(transform, "GoodZoneImage");
            _perfectZone = UiLookup.FindImage(transform, "PerfectZoneImage");
            Image markerImage = UiLookup.FindImage(transform, "MarkerImage");
            _marker = markerImage != null ? markerImage.rectTransform : null;
            _barRoot = UiLookup.FindObject(transform, "TimingTrackRoot");
            _sequenceRoot = UiLookup.FindObject(transform, "SequenceRoot");

            _seqKeyImages = new Image[4];
            _seqKeyTexts = new TMPro.TextMeshProUGUI[4];
            for (int i = 0; i < 4; i++)
            {
                _seqKeyImages[i] = UiLookup.FindImage(transform, "SeqKey" + i);
                _seqKeyTexts[i] = UiLookup.FindText(transform, "SeqKey" + i + "/SeqKeyText");
            }
            if (_reflexView == null) _reflexView = GetComponentInParent<ReflexKeyboardView>();
            // Not: kök pasif başlar (SceneBuilder); panel meydan okuma başlayınca etkinleştirir, Update bitince gizler.
        }

        public void Configure(ReflexKeyboardView reflexView)
        {
            _reflexView = reflexView;
        }

        private void Update()
        {
            bool running = _reflexView != null && _reflexView.IsRunning && _reflexView.ActiveConfig != null;
            if (!running)
            {
                if (gameObject.activeSelf) gameObject.SetActive(false);
                return;
            }
            if (!gameObject.activeSelf) gameObject.SetActive(true);

            ReflexChallengeConfig config = _reflexView.ActiveConfig;
            bool sequence = config.Kind == ReflexKind.SequenceKeys;
            if (_barRoot != null) _barRoot.SetActive(!sequence);
            if (_sequenceRoot != null) _sequenceRoot.SetActive(sequence);

            if (sequence)
            {
                RefreshSequenceKeys();
                return;
            }

            StreetTimingBarZones zones = StreetTimingBarModel.ZonesFor(
                config.Kind, config, _reflexView.BarPeriodSeconds, _reflexView.BarTargetPosition01);
            SetZone(_goodZone, zones.GoodMin, zones.GoodMax);
            SetZone(_perfectZone, zones.PerfectMin, zones.PerfectMax);

            float position = StreetTimingBarModel.SweepPosition(
                config.Kind, _reflexView.ElapsedSeconds, _reflexView.BarPosition01,
                config, _reflexView.BarPeriodSeconds);
            if (_marker != null)
            {
                _marker.anchorMin = new Vector2(position, 0f);
                _marker.anchorMax = new Vector2(position, 1f);
                _marker.offsetMin = new Vector2(-4f, -6f);
                _marker.offsetMax = new Vector2(4f, 6f);
            }
        }

        private void RefreshSequenceKeys()
        {
            List<StreetSequenceKey> keys = StreetSequenceDisplay.Build(
                _reflexView.TargetSequenceText, _reflexView.EnteredSequenceText);
            for (int i = 0; i < _seqKeyImages.Length; i++)
            {
                bool visible = i < keys.Count;
                if (_seqKeyImages[i] != null)
                {
                    _seqKeyImages[i].gameObject.SetActive(visible);
                    if (visible)
                    {
                        _seqKeyImages[i].color = KeyColor(keys[i].State);
                    }
                }
                if (visible && _seqKeyTexts[i] != null)
                {
                    _seqKeyTexts[i].text = keys[i].Key.ToString();
                }
            }
        }

        private static Color KeyColor(StreetSequenceKeyState state)
        {
            switch (state)
            {
                case StreetSequenceKeyState.Correct: return new Color(0.30f, 0.75f, 0.35f, 1f);
                case StreetSequenceKeyState.Wrong: return new Color(0.85f, 0.35f, 0.30f, 1f);
                default: return new Color(0.20f, 0.20f, 0.28f, 1f);
            }
        }

        private static void SetZone(Image zone, float min01, float max01)
        {
            if (zone == null) return;
            RectTransform rect = zone.rectTransform;
            rect.anchorMin = new Vector2(min01, 0.12f);
            rect.anchorMax = new Vector2(max01, 0.88f);
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }
    }
}

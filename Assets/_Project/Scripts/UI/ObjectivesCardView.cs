using System.Collections.Generic;
using HouseEdge.UI.Theme;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HouseEdge.UI
{
    /// <summary>
    /// UI-G3 OBJECTIVES kartı: düz kare kutular ve ince metin yerine ikonlu
    /// hedef satırları. Her satırda hedef türüne göre madalyon (para çantası,
    /// yıldız, maske, bina, çöp, kart...), 17 px metin, varsa ince altın
    /// ilerleme çubuğu ("$188 / $500" -> %38) ve tamamlanan satırda yeşil tik.
    ///
    /// Metnin kaynağı değişmedi: HudController hâlâ Goal1Text..Goal3Text
    /// alanlarını doldurur (tek doğruluk kaynağı). Bu bileşen o metni okur,
    /// aynı satırı zenginleştirir; hiçbir oyun kuralı hesaplamaz.
    /// </summary>
    public class ObjectivesCardView : MonoBehaviour
    {
        private sealed class Row
        {
            public RectTransform Root;
            public Image Medal;
            public Image Icon;
            public TextMeshProUGUI Text;
            public Image BarTrack;
            public Image BarFill;
            public Image Tick;
        }

        private readonly List<Row> _rows = new List<Row>();
        private readonly string[] _lastText = { "", "", "" };
        private GameObject _card;
        private bool _resolved;

        private void Awake()
        {
            Resolve();
            ApplyStaticStyle();
            Refresh(true);
        }

        private void OnEnable()
        {
            Resolve();
            ApplyStaticStyle();
            Refresh(true);
        }

        private void LateUpdate()
        {
            Refresh(false);
        }

        private void Resolve()
        {
            if (_resolved && _rows.Count > 0) return;
            _resolved = true;
            _card = gameObject;
            _rows.Clear();
            for (int i = 0; i < HudLayout.ObjectivesMaxRows; i++)
            {
                int index = i + 1;
                Transform row = transform.Find("GoalRow" + index);
                if (row == null) continue;
                var entry = new Row();
                entry.Root = row as RectTransform;
                entry.Medal = UiLookup.FindImage(row, "GoalMedal" + index);
                entry.Icon = UiLookup.FindImage(row, "GoalIcon" + index);
                entry.Text = UiLookup.FindText(row, "Goal" + index + "Text");
                entry.BarTrack = UiLookup.FindImage(row, "GoalBarTrack" + index);
                entry.BarFill = UiLookup.FindImage(row, "GoalBarFill" + index);
                entry.Tick = UiLookup.FindImage(row, "GoalTick" + index);
                _rows.Add(entry);
            }
        }

        /// <summary>Kart zemini, başlık ve madalyon dokusu bir kez kurulur.</summary>
        private void ApplyStaticStyle()
        {
            if (_card != null)
            {
                var image = _card.GetComponent<Image>();
                if (image != null && image.sprite == null) image.color = UiTheme.Cream100;
            }
            for (int i = 0; i < _rows.Count; i++)
            {
                Row row = _rows[i];
                if (row.Medal != null)
                {
                    row.Medal.sprite = UiGameBits.Circle();
                    row.Medal.color = UiTheme.Green700;
                    row.Medal.raycastTarget = false;
                }
                if (row.BarTrack != null)
                {
                    row.BarTrack.color = UiTheme.CreamLine;
                    row.BarTrack.raycastTarget = false;
                }
                if (row.BarFill != null)
                {
                    row.BarFill.type = Image.Type.Filled;
                    row.BarFill.fillMethod = Image.FillMethod.Horizontal;
                    row.BarFill.fillOrigin = (int)Image.OriginHorizontal.Left;
                    row.BarFill.raycastTarget = false;
                }
                if (row.Tick != null)
                {
                    row.Tick.sprite = UiGameBits.Icon(UiGameBits.UiGameIcon.Check);
                    row.Tick.preserveAspect = true;
                    row.Tick.color = UiTheme.Green700;
                    row.Tick.raycastTarget = false;
                }
                if (row.Text != null)
                {
                    row.Text.fontSize = HudLayout.ObjectivesRowFontSize;
                    row.Text.fontSizeMax = HudLayout.ObjectivesRowFontSize;
                    row.Text.fontSizeMin = HudLayout.ObjectivesRowFontSizeMin;
                    row.Text.enableAutoSizing = true;
                    row.Text.textWrappingMode = TextWrappingModes.NoWrap;
                    row.Text.overflowMode = TextOverflowModes.Ellipsis;
                    row.Text.verticalAlignment = VerticalAlignmentOptions.Top;
                    UiFontRegistry.ApplySemiBold(row.Text);
                }
            }
        }

        /// <summary>Satır metinleri değiştiyse ikon/bar/tik durumunu tazeler.</summary>
        public void Refresh(bool force)
        {
            for (int i = 0; i < _rows.Count && i < _lastText.Length; i++)
            {
                Row row = _rows[i];
                string text = row.Text != null ? (row.Text.text ?? "") : "";
                if (!force && text == _lastText[i]) continue;
                _lastText[i] = text;
                ApplyRow(row, text);
            }
        }

        private static void ApplyRow(Row row, string text)
        {
            bool hasText = !string.IsNullOrEmpty(text.Trim());
            if (row.Root != null && row.Root.gameObject.activeSelf != hasText)
                row.Root.gameObject.SetActive(hasText);
            if (!hasText)
            {
                if (row.Text != null) row.Text.text = "";
                return;
            }

            bool complete;
            float fraction;
            bool hasProgress = UiGameBits.TryObjectiveProgress(text, out fraction, out complete);
            UiGameBits.UiGameIcon icon = UiGameBits.ObjectiveIconFor(text);
            if (row.Icon != null)
            {
                row.Icon.sprite = UiGameBits.Icon(icon);
                row.Icon.preserveAspect = true;
                row.Icon.color = Color.white;
                row.Icon.raycastTarget = false;
            }
            if (row.Medal != null)
            {
                row.Medal.color = complete ? UiTheme.Green700 : UiTheme.Gold500;
            }
            bool showBar = hasProgress && !complete;
            if (row.BarTrack != null && row.BarTrack.gameObject.activeSelf != showBar)
                row.BarTrack.gameObject.SetActive(showBar);
            if (row.BarFill != null)
            {
                if (row.BarFill.gameObject.activeSelf != showBar)
                    row.BarFill.gameObject.SetActive(showBar);
                row.BarFill.fillAmount = Mathf.Clamp01(fraction);
                row.BarFill.color = UiTheme.Gold400;
            }
            if (row.Tick != null && row.Tick.gameObject.activeSelf != complete)
                row.Tick.gameObject.SetActive(complete);
            if (row.Text != null)
            {
                row.Text.color = complete ? UiTheme.Green700 : UiTheme.Ink900;
            }
        }
    }
}

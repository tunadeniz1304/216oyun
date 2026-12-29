using UnityEngine;
using UnityEngine.TextCore;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.TextCore.Text;
using UnityEngine.UIElements;

namespace Casino.Tycoon
{
    /// Üst şeridin yazı tipi: oyunun Inter'i, yalnız rakamların eni eşit (#1156). Stilde -unity-text-generator: standard ister. Para sayarken "1" ile "8" yer değiştirince yazı titremez.
    public static class EvenDigits
    {
        static FontAsset asset;
        public static FontDefinition Font => FontDefinition.FromSDFFont(Asset);
        public static FontAsset Asset => asset ? asset : asset = Make();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Reset() => asset = null;

        static FontAsset Make()
        {
            var a = FontAsset.CreateFontAsset(Resources.Load<Font>("UI/Inter-SemiBold"), 72, 7, GlyphRenderMode.SDFAA, 1024, 1024);
            a.name = "EvenDigits"; a.hideFlags = HideFlags.HideAndDontSave;
            const string digits = "0123456789";
            a.TryAddCharacters(digits + "$,.-+/: M");
            float wide = 0;
            foreach (char c in digits) wide = Mathf.Max(wide, a.characterLookupTable[c].glyph.metrics.horizontalAdvance);
            foreach (char c in digits)
            {
                var g = a.characterLookupTable[c].glyph; var m = g.metrics;
                g.metrics = new GlyphMetrics(m.width, m.height, m.horizontalBearingX + (wide - m.horizontalAdvance) / 2, m.horizontalBearingY, wide);
            }
            return a;
        }
    }

    /// Isı göstergesinin sireni (#1156): ısıyla birlikte sönük füme camdan kehribara, kırmızıya ve dönen alarma geçer.
    /// "Fewer flashes" açıkken alarm da durgun yanar. Durumu yanındaki yazı da söyler, yalnız renge bakılmaz.
    public class Siren : VisualElement
    {
        /// Alarm hâlinde ışığın saniyedeki dönüşü ve lambanın nabzı. Saniyede bir kereden sık parlamaz.
        const float TurnsASecond = .5f, BeatsASecond = 1;
        static readonly Ico[] Looks = { Ico.SirenOff, Ico.SirenAmber, Ico.Alarm, Ico.Alarm };
        static readonly Color Beam = new(1, .36f, .34f, .5f);

        readonly Icon lamp;
        readonly VisualElement beams;
        readonly IVisualElementScheduledItem beat;
        /// 0 sönük, 1 kehribar, 2 kırmızı, 3 alarm.
        public int Level { get; private set; } = -1;
        public Ico Look => lamp.Kind;
        /// Işık dönüyor, lamba atıyor mu?
        public bool Moving => Level == 3 && !Settings.FewerFlashes;

        public Siren()
        {
            pickingMode = PickingMode.Ignore;
            beams = new VisualElement { pickingMode = PickingMode.Ignore };
            beams.style.position = Position.Absolute; beams.style.left = beams.style.top = beams.style.right = beams.style.bottom = 0;
            beams.generateVisualContent += Draw;
            Add(beams); Add(lamp = new Icon(Looks[0]));
            lamp.style.width = lamp.style.height = Length.Percent(100);
            beat = schedule.Execute(Tick).Every(33); beat.Pause();
            Set(0);
        }

        public void Set(int level)
        {
            if (level != Level) { Level = level; lamp.Kind = Looks[level]; beams.MarkDirtyRepaint(); }
            if (Moving) beat.Resume(); else { beat.Pause(); lamp.style.scale = StyleKeyword.Null; beams.style.rotate = StyleKeyword.Null; }
        }

        void Tick()
        {
            float t = Time.unscaledTime;
            beams.style.rotate = new Rotate(t * 360 * TurnsASecond % 360);
            lamp.style.scale = new Scale(Vector3.one * (1 + .07f * Mathf.Sin(t * 2 * Mathf.PI * BeatsASecond)));
        }

        /// Lambanın iki yanına karşılıklı iki ışık huzmesi, yalnız alarmda.
        void Draw(MeshGenerationContext c)
        {
            if (Level != 3) return;
            var p = c.painter2D; var at = beams.contentRect.center; float far = beams.contentRect.width * .72f;
            p.fillColor = Beam;
            foreach (float turn in new[] { 0f, 180 })
            {
                p.BeginPath(); p.MoveTo(at); p.Arc(at, far, turn - 24, turn + 24); p.ClosePath(); p.Fill();
            }
        }
    }
}

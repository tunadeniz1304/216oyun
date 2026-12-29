using System.Collections;
using System.Linq;
using Casino.Tycoon;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
using static Casino.EditorTools.PlayGallery;

namespace Casino.EditorTools
{
    /// Sade eşya kartı ve hedef pinleri (#830). Resimler Builds/card_*.png, iki yazı boyuyla.
    public static class ItemCardGallery
    {
        [MenuItem("Casino/Eşya Kartı Galerisi")]
        public static void Run() => PlayGallery.Run("KART", Walk);

        static Game G => Game.I;
        static Staff Staff => G.Find<Staff>();

        static IEnumerator Walk()
        {
            var was = Settings.Text;
            CheckText = true;
            GameRunner.I.StartNew(); yield return 5;
            G.Core.seed = 7;
            Click(Root.Q(className: "map-buy")); yield return 3;
            IntroStage.I.End();
            G.Find<FirstNight>().Again(false); G.Find<FirstNight>().EndTour();
            G.Set(Stat.Cash, 20000, "Test");

            var table = Put("blackjack");
            if (table != null) Staff.Assign(Staff.ForceHire(Role.Dealer), table.id);
            for (var e = Card("1_masa", table); e.MoveNext();) yield return e.Current;
            var plant = Put("plant");
            for (var e = Card("2_bitki", plant); e.MoveNext();) yield return e.Current;

            Check(G.Find<Moving>().Jump(2) == null, "kulübe geçilemedi"); yield return 2;
            if (IntroStage.I) IntroStage.I.End();
            G.Find<Renovation>().DoAll(); G.Find<Events>().Data.waiting.Clear();
            G.Set(Stat.Cash, 90000, "Test");
            var wheel = Put("roulette");
            if (wheel != null) Staff.Assign(Staff.ForceHire(Role.Dealer), wheel.id);
            for (var e = Card("3_rulet", wheel); e.MoveNext();) yield return e.Current;

            Settings.Text = was;
        }

        /// Salonda boş bir yer bulup koyar.
        static ItemData Put(string type)
        {
            var d = Catalog.Get(type).NewData();
            var room = World.I.data.room;
            for (float z = -room.d / 2 + 1.5f; z < room.d / 2 - 1; z += .5f)
                for (float x = -room.w / 2 + 1.5f; x < room.w / 2 - 1; x += .5f)
                {
                    (d.x, d.z) = (x, z);
                    World.I.ClampToRoom(d);
                    if (!World.I.CanPlace(d, out _)) continue;
                    World.I.Add(d);
                    return World.I.data.items[^1];
                }
            Problems.Add(type + " konamadı");
            return null;
        }

        static IEnumerator Card(string name, ItemData d)
        {
            if (d == null) yield break;
            foreach (var text in new[] { TextSize.Normal, TextSize.Large })
            {
                Settings.Text = text; yield return 10;
                string file = $"card_{name}_{text}";
                BuildController.I.Select(null); yield return 5;
                BuildController.I.Select(World.I.items[d.id]); yield return 40;
                var card = Root.Q(className: "he-item");
                Check(card != null && card.Q(className: "he-actbar") == null, file + ": kartta eski eylem şeridi var");
                if (HouseEdge.Of(d.type) != null)
                {
                    var head = card?.Q(className: "side-head"); var gain = card?.Q(className: "he-gain");
                    var kids = head?.parent?.Children().ToList();
                    Check(gain != null && kids != null && kids.IndexOf(gain) == kids.IndexOf(head) + 1, file + ": kazanç bloğu başlığın hemen altında değil");
                }
                else Check(card?.Q(className: "he-gain") == null, file + ": oyun olmayan eşyada kazanç bloğu var");
                var lookHead = card?.Q(className: "look-head"); var lookBody = card?.Q(className: "look-body");
                if (lookHead != null && lookBody != null) Check(!Shown(lookBody), file + ": Look açık başladı");
                Look(file); Shot(file);
                if (lookHead != null && lookBody != null)
                {
                    Click(lookHead); yield return 20;
                    Check(Shown(lookBody), file + ": Look açılmadı");
                    Shot(file + "_look");
                    Click(lookHead); yield return 20;
                    Check(!Shown(lookBody), file + ": Look kapanmadı");
                }

                var pins = Root.Query(className: "goal-pin").ToList();
                Check(pins.Count == 3, file + ": üç pin yok");
                if (pins.Count == 3)
                {
                    using (var over = PointerEnterEvent.GetPooled()) { over.target = pins[1]; pins[1].SendEvent(over); }
                    yield return 20;
                    Check(Shown(Root.Q(className: "goal-part")), file + ": üstüne gelince bölüm açılmadı");
                    Look(file + "_pin_ustunde"); Shot(file + "_pin_ustunde");
                    Click(pins[0]); yield return 20;
                    Check(Shown(Root.Q(className: "goal-part")), file + ": tıklayınca bölüm açılmadı");
                    Look(file + "_pin_tik"); Shot(file + "_pin_tik");
                    Click(pins[0]); yield return 10;
                    Check(!Shown(Root.Q(className: "goal-part")), file + ": yeniden tıklayınca kapanmadı");
                }

                var bar = Root.Q(className: "float");
                var sell = bar?.Q(className: "sell");
                Check(Shown(bar) && bar.Query(className: "he-act").ToList().Count == 5, file + ": yüzen çubukta beş düğme yok");
                Check(sell != null, file + ": sat düğmesi yok");
                if (sell == null || sell.ClassListContains("off")) continue;
                Check(sell.tooltip?.StartsWith("Sell $") == true, file + ": sat ipucu bedeli yazmıyor: " + sell.tooltip);
                Click(sell); yield return 20;
                Check(sell.ClassListContains("ask") && World.I.items.ContainsKey(d.id), file + ": ilk basış sormadı");
                Check(sell.Q<Label>(className: "sell-ask")?.text?.StartsWith("Sure? $") == true, file + ": sat sorusu yazmıyor");
                Look(file + "_sat_soru"); Shot(file + "_sat_soru");
            }
            BuildController.I.Select(null); yield return 10;
            Check(Shown(Root.Q(className: "goals")), name + ": seçim kalkınca hedef kutusu dönmedi");
        }

        static bool Shown(VisualElement e) => e != null && e.resolvedStyle.display != DisplayStyle.None && e.worldBound.width > 1;

        /// Kart, düğmeler ve açık bölüm ekranda; dükkâna, üst göstergelere ve raya değmez.
        static void Look(string file)
        {
            var screen = Root.worldBound;
            var card = Root.Q(className: "he-item");
            Check(Shown(card), file + ": kart yok");
            if (!Shown(card)) return;
            Check(card.Q(className: "he-actbar") == null && card.Q(className: "he-act") == null, file + ": eylem şeridi kartta kaldı");
            var bar = Root.Q(className: "float");
            Check(Shown(bar) && bar.Query(className: "he-act").ToList().Count == 5, file + ": yüzen çubukta beş düğme yok");
            var hint = Root.Q(className: "hint");
            Check(hint == null || !Shown(hint), file + ": tuş şeridi hâlâ görünür");
            foreach (var box in new[] { card, Root.Q(className: "goal-part"), Root.Q(className: "goal-pins") })
            {
                if (!Shown(box)) continue;
                var at = box.worldBound;
                Check(at.xMin >= screen.xMin - 1 && at.xMax <= screen.xMax + 1 && at.yMin >= screen.yMin - 1 && at.yMax <= screen.yMax + 1, $"{file}: ekrandan taşıyor {at}");
                foreach (var other in new[] { "drawer", "he-stat", "he-tile", "br" }.SelectMany(c => Root.Query(className: c).ToList()).Where(Shown))
                    Check(!at.Overlaps(other.worldBound), $"{file}: {string.Join(".", other.GetClasses())} ile üst üste {at} {other.worldBound}");
            }
            Check(!(Shown(Root.Q(className: "goal-pins")) && card.worldBound.yMin < Root.Q(className: "goal-pins").worldBound.yMax - 1), file + ": pinler kartın üstünde değil");
        }
    }
}

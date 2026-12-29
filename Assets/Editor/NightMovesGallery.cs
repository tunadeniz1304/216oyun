using System.Collections;
using System.Linq;
using Casino.Tycoon;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
using static Casino.EditorTools.PlayGallery;

namespace Casino.EditorTools
{
    /// Gece hamleleri, afiş, küçük polis işareti ve boş açılış (#689). Resimler Builds/move_*.png.
    public static class NightMovesGallery
    {
        [MenuItem("Casino/Gece Hamleleri Galerisi")]
        public static void Run() => PlayGallery.Run("HAMLE", Walk);

        static Game G => Game.I;

        static void Inside(string what, string cls)
        {
            var e = Root.Q(className: cls);
            if (e == null) { Check(false, what + " yok"); return; }
            Rect a = e.worldBound, all = Root.worldBound;
            Check(a.xMin >= all.xMin - 1 && a.xMax <= all.xMax + 1 && a.yMin >= all.yMin - 1 && a.yMax <= all.yMax + 1, $"{what} ekrandan taşıyor: {a} / {all}");
        }

        static void Apart(string a, string b)
        {
            VisualElement x = Root.Q(className: a), y = Root.Q(className: b);
            if (x == null || y == null || y.resolvedStyle.display == DisplayStyle.None || y.worldBound.width < 2) return;
            Check(!x.worldBound.Overlaps(y.worldBound), $"{a} ile {b} üst üste: {x.worldBound} / {y.worldBound}");
        }

        static IEnumerator Walk()
        {
            CheckText = true;
            yield return 10;
            GameRunner.I.StartNewSlot(1, Level.Harbor); yield return 10;
            G.Set(Stat.Cash, 200000, "test");
            G.Find<CityMap>().Buy(VenueDefs.Of(1)); yield return 6;
            PlayGallery.Shot("move_opening_empty"); yield return 2;
            IntroStage.I.End(); G.Find<FirstNight>().Again(false); G.Find<FirstNight>().EndTour(); yield return 10;
            foreach (var (type, x) in new[] { ("hilo", -1.5f), ("barbut", 1.5f) }) { var d = Catalog.Get(type).NewData(); d.x = x; World.I.Add(d); yield return 3; }
            var staff = G.Find<Staff>(); staff.FillTables(); staff.ForceHire(Role.Doorman); yield return 10;
            G.SkipNight(); G.NextDay(); yield return 20;
            while (G.Find<Events>().Card != null) yield return 4; // kartı PlayGallery cevaplar

            PlayGallery.Shot("move_day");
            var row = Root.Q(className: "poster-trigger");
            Check(row != null && row.tooltip.StartsWith("Poster:"), "afiş simgesi yok");
            if (row != null) using (var click = ClickEvent.GetPooled()) { click.target = row; row.SendEvent(click); }
            yield return 12;
            PlayGallery.Shot("move_poster");
            TycoonHud.I.CloseWindow();
            G.Find<NightPoster>().Pick(Poster.High); yield return 6;
            if (!G.OpenNight()) G.OpenNight(); yield return 240;
            var size = Settings.Text;
            foreach (var big in new[] { TextSize.Normal, TextSize.Large })
            {
                Settings.Text = big; yield return 12;
                var events = G.Find<Events>();
                while (events.Card != null) yield return 4; // kartı PlayGallery cevaplar
                foreach (var id in new[] { "1.1", "1.5" }) events.Try(id);
                yield return 12;
                Inside("hamleler " + big, "night-moves"); Inside("erken kapatma " + big, "early-btn");
                Apart("night-moves", "ev-strip"); Apart("night-moves", "early-btn"); Apart("night-moves", "he-money");

                // Kısa cümle yüzeyde, sayılar üzerine gelince (#902).
                var movesNow = G.Find<NightMoves>();
                var rows = Root.Query(className: "night-move-row").ToList();
                Check(rows.Count == 3, big + ": hamle düğmesi " + rows.Count);
                var lines = rows.Select(r => r.Q<Label>(className: "rig-state")?.text).ToList();
                Check(lines.Any(l => l.StartsWith("Happier guests, $")), big + ": ikram cümlesi yok: " + string.Join(" | ", lines));
                Check(lines.Contains("Bigger bets, bigger risk"), big + ": limit cümlesi yok: " + string.Join(" | ", lines));
                Check(lines.Contains("Smaller bets, calmer police"), big + ": sakin saat cümlesi yok: " + string.Join(" | ", lines));
                foreach (var (move, name) in new[] { (NightMove.Round, "A round on the house"), (NightMove.Raise, "Raise the limit"), (NightMove.Quiet, "Quiet hour") })
                {
                    var moveRow = rows.Find(r => r.Q<Label>(className: "rig-name")?.text.StartsWith(name) == true);
                    Check(moveRow != null, big + ": hamle satırı yok: " + name);
                    if (moveRow == null) continue;
                    string want = movesNow.HoverText(move);
                    Check(moveRow.tooltip == want, $"{big} {name} ipucu: {moveRow.tooltip}");
                    Check(HoverStep.On(moveRow), $"{big} {name}: fare değmedi");
                    yield return 6;
                    Check(TycoonHud.I.ShownTip == want, $"{big} {name} kutusu: {TycoonHud.I.ShownTip}");
                    HoverStep.Off(); yield return 2;
                }
                PlayGallery.Shot("move_night_" + big);
            }
            Settings.Text = size; yield return 6;
            var moves = G.Find<NightMoves>();
            // ilk tık sorar, ikincisi yapar (#1233)
            foreach (var move in new[] { NightMove.Round, NightMove.Raise })
            {
                while (G.Find<Events>().Card != null) yield return 4; // kartı PlayGallery cevaplar
                var button = Root.Query(className: "night-move-row").ToList()[(int)move];
                string Line() => button.Q<Label>(className: "rig-state").text;
                Click(button); yield return 8;
                Check(moves.WhyNot(move) == null && Line().StartsWith("Sure? "), $"{move}: ilk tık sormadı: {Line()}");
                PlayGallery.Shot("move_sure_" + move); yield return 2;
                Click(button); yield return 8;
                if (Line().StartsWith("Sure?")) { Click(button); yield return 8; } // arada müşteri girdi, bedel arttı
                Check(moves.WhyNot(move) != null, $"{move}: ikinci tık yapmadı: {Line()}");
            }
            yield return 60;
            PlayGallery.Shot("move_running");
        }
    }
}

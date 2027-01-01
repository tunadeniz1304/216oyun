using System.Collections;
using System.Linq;
using Casino.Tycoon;
using UnityEditor;
using UnityEngine.UIElements;
using static Casino.EditorTools.PlayGallery;

namespace Casino.EditorTools
{
    /// Olayların dünyayla tutarlılığı (#1365): ortaklığı ayakta kalan patron anlatır, 45. gece küçük bayramdır, ikili ikilemler, fedaisiz balyoz gecesinin bedeli.
    /// Resimleri Builds/eventfacts_*.png. Komut satırından -quit olmadan çalıştırılır.
    public static class EventFactsGallery
    {
        [MenuItem("Casino/Olay Tutarlılığı Galerisi")]
        public static void Run() => PlayGallery.Run("OLAYTUTAR", Walk);

        static Game G => Game.I;
        static Tycoon.Events Events => G.Find<Tycoon.Events>();

        static IEnumerator Card(string id, string file, string option)
        {
            while (Events.Card != null) { if (Events.Card.result == null && !Events.Card.stuck) Events.Pick(Events.Card.choices.First(c => c.why == null).key); Events.Continue(); yield return 4; }
            string why = Events.Try(id);
            Check(why == null, $"{id} açılmadı: {why}");
            if (why != null) yield break;
            yield return 80; // yazı ve kart otursun
            Shot("eventfacts_" + file);
            Events.Pick(option); yield return 20;
            Check(Events.Card?.result != null, $"{id} {option} seçilemedi");
            Events.Continue(); yield return 6;
        }

        static IEnumerator Walk()
        {
            CheckText = KeepCard = true;
            GameRunner.I.StartNew(); yield return 5;
            Check(G.Find<Moving>().Jump(3) == null, "kumarhaneye geçilemedi");
            IntroStage.I.End(); G.Find<FirstNight>().EndTour();
            G.Set(Stat.Cash, 90000, "Test");
            G.Find<Rooms>().OpenAll();
            CasinoVenue.Furnish(G); yield return 20;
            Events.Data.waiting.Clear(); TycoonHud.I.CloseWindow();
            if (Hud.I.DrawerOpen) Click(Root.Q(className: "bl").Q(className: "btn"));
            Size(1280, 720); yield return 20;

            // ---------- gündüz ----------
            G.Find<Rivals>().Of(District.Coast).gone = true;
            for (var c = Card("8.9", "1_pact", "weather"); c.MoveNext();) yield return c.Current;
            Check(Events.Find("8.9") is CardEvent { SpeakerName: var boss } && boss != EventTexts.Name(Speaker.PalaceBoss), "elenmiş patron konuşuyor");
            G.Core.night = 45;
            Check(EventCalendar.Fixed(45, 3) == "9.4", "45. gecede bayram yok");
            for (var c = Card("9.4", "2_holiday45", "pay"); c.MoveNext();) yield return c.Current;

            // ---------- gece ----------
            var staff = G.Find<Staff>();
            staff.FillTables();
            foreach (var w in staff.All.Where(w => w.Role == Role.Guard).ToList()) staff.Fire(w);
            Check(G.OpenNight(), "gece açılmadı: " + G.WhyClosed());
            for (int i = 0; i < 400 && G.Find<NightShift>().Sim.Inside.Count < 4; i++) yield return 1;
            for (var c = Card("12.1", "3_twocrises", "vip"); c.MoveNext();) yield return c.Current;
            for (var c = Card("12.2", "4_thief", "police"); c.MoveNext();) yield return c.Current;

            foreach (var e in Events.Lives.ToList()) while (Events.Lives.Contains(e)) yield return 10;
            var live = Events.Start("7.5");
            Check(live != null, "balyoz gecesi başlamadı");
            if (live == null) yield break;
            yield return 30;
            int price = DebtNumbers.Protection[2], cash = G.Cash, fights = G.CountOf("fights");
            Check(live.Told == price, $"fedaisiz bedel {live.Told}, beklenen {price}");
            Check(Root.Query<Label>(className: "ev-hint").ToList().Any(l => l.text.Contains(Lang.Money(price))), "ipucunda bedel yok");
            Shot("eventfacts_5_sledge");
            Events.Attend(live); yield return 6;
            Check(live.Spent == price && !Events.Lives.Contains(live), "ödeme olayı bitirmedi");
            Check(G.CountOf("fights") == fights, "kavga sayıldı");
            Shot("eventfacts_6_paid");
        }
    }
}

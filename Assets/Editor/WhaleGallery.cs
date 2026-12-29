using System.Collections;
using System.Linq;
using Casino.Tycoon;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
using static Casino.EditorTools.PlayGallery;

namespace Casino.EditorTools
{
    /// Balinayı (#339) kumarhanede gezer: gelişi, masası, kazanıp kaybetmesi, boş kasa, rapor ve gazete. Resimleri Builds/whale_*.png.
    /// Komut satırından -quit olmadan çalıştırılır.
    public static class WhaleGallery
    {
        const int Quiet = 40, Tries = 12;
        static Game G => Game.I;
        static Events Events => G.Find<Events>();
        static Whales Whales => G.Find<Whales>();
        static NightSim Night => G.Find<NightShift>().Sim;
        static Agent BodyOf(Guest g) => G.Find<NightFloor>().BodyOf(g);
        static void Shot(string name) => PlayGallery.Shot("whale_" + name);

        [MenuItem("Casino/Balina Galerisi")]
        public static void Run() => PlayGallery.Run("BALINA", Walk);

        static IEnumerator Walk()
        {
            KeepCard = KeepStory = true;
            GameRunner.I.StartNew();
            yield return 5;
            Check(G.Find<Moving>().Jump(3) == null && G.Venue.tier == 3, "kumarhaneye geçilemedi");
            IntroStage.I.End();
            G.Set(Stat.Cash, 300000, "Test");
            yield return 2;
            Check(CasinoVenue.Furnish(G) == 0, "eşyaların hepsi sığmadı");
            G.Set(Stat.Reputation, 60, "Test");
            G.Set(Stat.Trust, 60, "Test");
            yield return Quiet;

            BuildController.I.Select(World.I.items.Values.First(p => p.data.type == "roulette" && VipRoom.Holds(p.data)));
            yield return Quiet;
            Check(Root.Query<Label>().ToList().Any(l => ItemCard.Full(l) == VipRoom.TableLine(true)), "VIP masasında balina yazısı yok");
            Shot("1_table");
            BuildController.I.Select(null);

            // ---------- geliş, masa, hedef ----------
            for (var e = Open(); e.MoveNext();) yield return e.Current;
            var door = (VipDoorEvent)Events.Find("6.2");
            float often = door.Chance / G.Get(Stat.Reputation);
            var who = Come();
            Check(who != null && BodyOf(who)?.body.look.guest == GuestType.Whale, "balina kendi görünüşüyle girmedi");
            yield return 25;
            LookAt(who);
            yield return Quiet / 2;
            Shot("2_door");
            for (var e = Until(() => who.hands > 0 && BodyOf(who)?.StateName == "Use" || who.why != Leave.None, 20); e.MoveNext();) yield return e.Current;
            Check(who.table is { vip: true } t && Whales.Likes(t), "balina adil bir VIP masasına oturmadı");
            Check(Goals.Has(Goals.FirstWhale), "ilk balina hedefi bitmedi");
            Check(PressPhoto.Has(NewsTexts.Whale), "gazete için fotoğraf çekilmedi");
            Check(door.Chance / G.Get(Stat.Reputation) > often * 1.4f, "VIP olayları sıklaşmadı");
            LookAt(who);
            yield return Quiet / 2;
            if (BodyOf(who) is { } body) Check(G.Find<GuestPanel>().Clicked(body), "balinaya tıklanamadı");
            yield return Quiet / 2;
            Check(Root.Query<Label>().ToList().Any(l => l.text == "Whale"), "kartta Whale yazmıyor");
            Shot("2_playing");

            // ---------- kazandı ve kaybetti ----------
            bool won = false, lost = false;
            for (int i = 0; i < Tries && !(won && lost); i++)
            {
                float reputation = G.Get(Stat.Reputation);
                for (var e = Until(() => who.why != Leave.None, 30); e.MoveNext();) yield return e.Current;
                string said = Toast;
                yield return 5;
                if (who.Net > 0 && !won) { won = true; Shot("3_won"); }
                if (who.Net < 0 && !lost) { lost = true; Shot("3_lost"); }
                if (who.why is Leave.Done or Leave.Closing && who.mood >= WhaleNumbers.PleasedMood)
                    Check(Line(Stat.Reputation, Whales.Pleased) >= WhaleNumbers.Reputation, "memnun balina itibar vermedi");
                Debug.Log($"BALINA {i + 1}. balina: {who.kind} cebi {who.budget}, sonucu {who.Net}, {who.hands} el, keyfi {who.mood:0}, {who.why}, '{said}'");
                if (won && lost) break;
                if (G.Phase != Phase.Night || G.Clock > 45) for (var e = NextNight(); e.MoveNext();) yield return e.Current;
                who = Whales.Here ?? Come();
                if (who == null) { Problems.Add("yeni balina gelmedi"); yield break; }
            }
            Check(won && lost, $"kazanan {won}, kaybeden {lost}");

            // ---------- kasa yetmiyor ----------
            for (var e = NextNight(); e.MoveNext();) yield return e.Current;
            who = Whales.Here ?? Come();
            for (var e = Until(() => who.table != null, 10); e.MoveNext();) yield return e.Current;
            for (var e = Until(() =>
            {
                if (Events.Card == null) G.Set(Stat.Cash, 900, "Test");
                return Events.Card?.what is EmptySafeEvent || who.why != Leave.None;
            }, 30, "6.4"); e.MoveNext();) yield return e.Current;
            Check(Events.Card?.what is EmptySafeEvent && who.why == Leave.None, "kasa yetmeyince kart açılmadı: " + who.why);
            if (Events.Card?.what is not EmptySafeEvent card) yield break;
            yield return Quiet;
            Shot("4_empty_safe");
            int owed = card.Owed, cash = G.Cash, wallet = who.wallet;
            Check(Events.Card.line.Contains("whale") && Events.Card.line.Contains(Lang.Money(owed)), "kart balinayı söylemiyor: " + Events.Card.line);
            Click(Choice("Borrow from Rıza and pay"));
            yield return 20;
            Check(G.Cash == cash && G.Find<Debt>().Of(Lender.Shark).principal == owed && who.wallet == wallet + owed, "borç alınıp balinaya ödenmedi");
            Shot("4_borrowed");
            Events.Continue();
            G.Set(Stat.Cash, 60000, "Test");
            for (var e = Until(() => who.why != Leave.None, 15); e.MoveNext();) yield return e.Current;
            Check(who.why == Leave.Done, "parasını alan balina gitmedi: " + who.why);

            // ---------- rapor ----------
            for (var e = End(); e.MoveNext();) yield return e.Current;
            yield return Quiet * 2;
            Debug.Log($"BALINA rapor gecesi: sonucu {who.Net}, {who.hands} el, masası {who.table?.type}");
            Check(who.Net == 0 || G.Report.notes.Concat(G.Report.good).Any(x => x.Contains("whale")), "raporda balina yok"); // başa baş kalkan balina için cümle yoktur
            Check(G.Report.lines.Any(l => l.stat == Stat.Cash && l.why == Whales.Paid && l.amount == -owed), "ödenen kazanç raporda yok");
            Shot("5_report");
            G.NextDay();
            yield return Quiet;
            if (PaperView.I) PaperView.I.Close();

            // ---------- kendiliğinden geliyor mu? ----------
            int came = 0, nights = 0;
            for (; nights < 8; nights++)
            {
                G.Set(Stat.Trust, 90, "Test");
                G.Set(Stat.Cash, 200000, "Test");
                Clear();
                Events.Data.waiting.Clear();
                G.SkipNight();
                for (int i = 0; i < 300 && G.Phase != Phase.Report; i++) yield return 1;
                Check(Night.Guests.Count(x => x.kind == GuestType.Whale) <= 1, "bir gecede iki balina");
                came += Night.Guests.Count(x => x.kind == GuestType.Whale);
                G.NextDay();
                yield return 5;
                if (PaperView.I) PaperView.I.Close();
            }
            Debug.Log($"BALINA {nights} gecede kendiliğinden {came}");
            Check(came > 0, $"{nights} gecede hiç balina gelmedi"); // güven 90'da gecede %60, sekizde sekiz de olur

            // ---------- kayıttan sürer ----------
            Clear();
            GameRunner.I.ToMenu();
            yield return 5;
            GameRunner.I.Continue();
            yield return Quiet;
            Check(G.Phase == Phase.Day && Goals.Has(Goals.FirstWhale), "hedef kayıttan gelmedi");
        }

        /// F1'deki düğmenin yaptığı.
        static Guest Come() => Whales.Enter() ?? Whales.Here;
        static float Line(Stat stat, string why) => G.Core.today.lines.Where(l => l.stat == stat && l.why == why).Sum(l => l.amount);
        static string Toast => Root.Q(className: "toast")?.Q<Label>()?.text;

        static IEnumerator Open()
        {
            Clear();
            Events.Data.waiting.Clear();
            Check(G.OpenNight(), "gece açılmadı: " + G.WhyClosed());
            for (var e = Until(() => Night.Inside.Count(g => g.hands > 0) >= 6, 30); e.MoveNext();) yield return e.Current;
        }

        /// Geceyi bitirir, sabah gazetesine bakar, kapıları yeniden açar.
        static IEnumerator NextNight()
        {
            for (var e = End(); e.MoveNext();) yield return e.Current;
            G.NextDay();
            // ilk sabah gazete açılışındır, balinanın haberi ve fotoğrafı ertesi günü bekler
            if (G.Find<Press>().Data.heard.Exists(h => h.key == NewsTexts.Whale)) Check(PressPhoto.Has(NewsTexts.Whale), "bekleyen haberin fotoğrafı atıldı");
            yield return Quiet;
            if (PaperView.I && G.Find<Press>().Data.page is { key: NewsTexts.Whale } page && page.morning == G.Night)
            {
                Clear();
                yield return Quiet * 5;
                Shot("6_paper");
            }
            if (PaperView.I) PaperView.I.Close();
            G.Set(Stat.Cash, 300000, "Test");
            for (var e = Open(); e.MoveNext();) yield return e.Current;
        }

        static IEnumerator End()
        {
            Clear();
            G.SkipNight();
            for (int i = 0; i < 600 && G.Phase != Phase.Report; i++) yield return 1;
            Check(G.Phase == Phase.Report, "gece bitmedi: " + G.Phase);
        }

        /// Koşul tutana ya da süre (gerçek saniye) dolana kadar, oyun 3x hızda. expect dışındaki kartlar cevaplanır.
        static IEnumerator Until(System.Func<bool> done, float seconds, string expect = null)
        {
            for (float end = Time.realtimeSinceStartup + seconds; !done() && G.Phase == Phase.Night && Time.realtimeSinceStartup < end;)
            {
                if (Events.Card != null && Events.Card.what.Id != expect) Clear();
                if (Sim.Speed != 3) Hud.I.SetSpeed(3);
                yield return 1;
            }
            Hud.I.SetSpeed(1);
        }

        /// Açık kalmış kartları kapatır.
        static void Clear()
        {
            while (Events.Card != null)
            {
                var open = Events.Card.result == null ? Events.Card.choices.LastOrDefault(c => c.why == null) : null;
                if (open != null) Events.Pick(open.key);
                Events.Continue();
            }
        }

        static VisualElement Choice(string text) =>
            Root.Query(className: "ev-choice").ToList().Find(b => b.Q<Label>(className: "ev-choice-text").text.StartsWith(text)); // düğmede bedel de yazabilir

        static void LookAt(Guest g)
        {
            if (BodyOf(g) is not { } a) { Problems.Add("balina salonda görünmüyor"); return; }
            IsoCamera.I.target = new Vector3(a.transform.position.x, 0, a.transform.position.z);
            IsoCamera.I.size = 3f;
        }
    }
}

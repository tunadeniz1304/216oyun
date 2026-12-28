using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Casino.Tycoon
{
    /// Gazetenin sayıları: 10 gecede en çok 3-4 gazete (#340).
    public static class PressNumbers
    {
        /// Son Window sabahta en çok Most gazete çıkar; şart olmayan haberler Free'de durur ki söz verilmiş olana yer kalsın.
        /// Yeni mekânın açılışı bunlara bakmaz.
        public const int Window = 10, Most = 4, Free = 3;
        /// Küçük haber için son gazeteden beri geçmesi gereken sabah.
        public const int Gap = 3;
        /// "Tonight" satırının doğru çıkma ve (soyguncu gelebiliyorsa) satırın kasa ipucu olma ihtimali (#841).
        public const float TonightTrue = .8f, VaultHint = .2f;
    }

    /// Gazete: gece olanları toplar, sabaha en büyüğünü basar. Ekransız çalışır; ekranı PaperView, fotoğrafı PressPhoto.
    /// Başka sistem haberi böyle verir: G.Find<Press>()?.Tell(NewsTexts.Notice). Yazılar NewsTexts içinde.
    public class Press : GameSystem<Press.Save>
    {
        [Serializable] public class Heard { public string key, venue, rival, name; }
        [Serializable] public class Told { public string key; public int times; }
        /// Basılmış gazete. key boş: yok.
        [Serializable] public class Page { public string key, head, text; public int morning; }
        /// "Tonight" satırı: hangi haber, hangi gece, doğru çıkacak mı.
        [Serializable] public class Tip { public string key; public int night; public bool real; }

        [Serializable]
        public class Save
        {
            /// Gazete çıkan sabahlar.
            public List<int> printed = new();
            public List<Told> told = new();
            /// Sıradaki sabahı bekleyen haberler.
            public List<Heard> heard = new();
            public Page page = new();
            /// Bu sabahın gazetesi daha okunmadı.
            public bool fresh;
            public Tip tonight = new();
        }

        /// Soyguncunun gelme şansının çarpanı (RobberyEvent okur).
        public static readonly Mod RobberyTimes = new("Robbery chance", 1);

        int raids; // gece başlarken gelmiş baskın sayısı

        /// Baskın, soygun ve sıralamadan sonra: gece ne olduysa bilinir. Sabah da hacizden (Debt) sonra.
        public override int Order => 70;

        /// Bu sabah okunacak gazete, yoksa null.
        public Page Fresh => Data.fresh ? Data.page : null;
        public IReadOnlyList<int> Printed => Data.printed;
        /// Bu gece için yazılan satır, yoksa null. Doğru çıkmayacak olan da yazar.
        public TonightNews Tonight => Data.tonight.night == G.Night ? NewsTexts.TonightOf(Data.tonight.key) : null;

        // ---------- haber toplama ----------
        /// Haber ertesi sabah için sıraya girer. Basılıp basılmayacağına sabah karar verilir. rival: {rival}, name: {name} yerine yazılacak ad.
        public void Tell(string key, string rival = null, string name = null)
        {
            if (NewsTexts.Of(key) is not { } story) { Debug.LogError("Böyle bir haber yok: " + key); return; }
            if (story.runs.Length == 1 && key is not (NewsTexts.PotFull or NewsTexts.PotFell) && Data.told.Exists(t => t.key == key)) return; // tek yazısı olan haber oyunda bir kere çıkar, ikramiye her seferinde
            if (!Data.heard.Exists(h => h.key == key)) Data.heard.Add(new Heard { key = key, venue = G.Venue?.Shown, rival = rival, name = name });
        }

        public override void NightStart()
        {
            raids = G.CountOf(Police.Counter);
            if (G.Find<NightShift>()?.Sim is { } sim) sim.Played += (g, _, _) => Photograph(g);
        }

        /// İlk balinayı Whales çeker. O küsüp gittiyse haber sonraki balinanındır, kare de onun olsun (#644).
        void Photograph(Guest g)
        {
            if (g.kind != GuestType.Whale || G.Skipping || Unseen(g) || PressPhoto.Has(NewsTexts.Whale) || Data.told.Exists(t => t.key == NewsTexts.Whale)) return;
            if (G.Find<NightFloor>()?.BodyOf(g) is { } body) PressPhoto.Take(NewsTexts.Whale, body.transform.position, 2.4f);
        }

        public override void NightEnd(NightReport report)
        {
            if (G.Venue.opened == G.Night)
            {
                int tier = G.Venue.tier;
                string story = NewsTexts.Opening(tier, G.Find<NightShift>()?.Sim?.Guests.Count ?? 0);
                PressPhoto.Opening(tier, story);
                Tell(story);
            }
            if (G.CountOf(Police.Counter) > raids) Tell(NewsTexts.Raid);
            if (report.lines.Exists(l => l.why == "Robbery")) Tell(NewsTexts.Robbery);
            if (G.Find<Events>()?.Data.seen.Exists(s => s.id == "1.3" && s.night == G.Night) == true) Tell(NewsTexts.Brawl);
            if (G.Find<Rivals>() is { } rivals && rivals.Data.raidNight == G.Night) Tell(NewsTexts.RivalRaid, rivals.NameOf(rivals.Data.raided));
            if (G.Find<NightShift>()?.Sim?.Guests.Exists(x => HappyWhale(x) && !Unseen(x)) == true) Tell(NewsTexts.Whale);
        }

        /// Tünelden gelen balinayı gazete görmez (#933).
        bool Unseen(Guest g) => G.Find<Whales>()?.Discreet(g) == true;

        /// Haber balinanın oynayıp memnun gittiğini söyler, bu yüzden ilk elde değil gece bitince bakılır (#644). Ölçü Whales.Left'teki.
        static bool HappyWhale(Guest g) => g.kind == GuestType.Whale && g.hands > 0 && g.mood >= WhaleNumbers.PleasedMood && g.why is Leave.Done or Leave.Closing;

        // ---------- hedefler ----------
        Game watched;
        public override void NewGame() => Watch();
        public override void Loaded() => Watch();
        void Watch()
        {
            if (watched == G || G.Find<Goals>() is not { } goals) return;
            watched = G;
            goals.Reached += goal =>
            {
                if (goal.key == Goals.NumberOne) Tell(NewsTexts.NumberOne);
            };
        }

        // ---------- baskı ----------
        public override void DayStart()
        {
            Print(Data.heard.OrderByDescending(h => NewsTexts.Of(h.key)?.rank ?? 0).FirstOrDefault(h => Fits(NewsTexts.Of(h.key))));
            // basılmayan haber eskir, söz verilmiş olan bekler
            Data.heard.RemoveAll(h => NewsTexts.Of(h.key) is not { ink: Ink.Sure or Ink.Always });
            // haciz bu sabah oldu (Debt bizden önce çalışır): yarının haberi
            if (G.Find<Debt>()?.CameToday.Count > 0) Tell(NewsTexts.Seizure);
        }

        /// Bu haber için gazetede yer var mı?
        bool Fits(NewsStory story)
        {
            if (story == null) return false;
            if (story.ink == Ink.Always) return true;
            int recent = Data.printed.Count(n => n > G.Night - PressNumbers.Window);
            if (story.ink == Ink.Sure) return recent < PressNumbers.Most;
            return recent < PressNumbers.Free && (story.ink == Ink.Big || Data.printed.Count == 0 || G.Night - Data.printed[^1] >= PressNumbers.Gap);
        }

        /// h null: bu sabah gazete yok.
        void Print(Heard h)
        {
            Data.fresh = h != null;
            PressPhoto.Develop(h?.key, key => NewsTexts.Of(key) is { ink: Ink.Sure or Ink.Always } && Data.heard.Exists(x => x != h && x.key == key));
            if (h == null) return;
            Data.heard.Remove(h);

            var story = NewsTexts.Of(h.key);
            var told = Data.told.Find(t => t.key == h.key);
            if (told == null) Data.told.Add(told = new Told { key = h.key });
            string venue = Branding.InText(h.venue ?? G.Venue?.Shown), first = char.ToUpperInvariant(venue[0]) + venue.Substring(1);
            string Fill(string s) => s.Replace("{venue}", venue).Replace("{Venue}", first).Replace("{rival}", h.rival ?? "").Replace("{name}", h.name ?? "");
            var run = story.runs[told.times % story.runs.Length];
            if (Fill(run.head) == Data.page.head) run = story.runs[(told.times + 1) % story.runs.Length]; // aynı manşet üst üste gelmez
            told.times++;

            Data.page = new Page { key = h.key, head = Fill(run.head), text = Fill(run.text), morning = G.Night };
            if (h.key == NewsTexts.PotFull) Data.page.text = Data.page.text.Replace("{pot}", Lang.Money(G.Find<BigPot>()?.Data.amount ?? 0));
            Data.printed.Add(G.Night);
            Forecast();
        }

        // ---------- bu gece (#841) ----------
        /// Satır yalnız gazeteyle gelir: gazete sıklığı değişmez, oyuncuya söylenmeyen etki olmaz. Zarı kendinindir.
        void Forecast()
        {
            var dice = G.Dice("tomorrow");
            bool vault = RobberyEvent.RiskLine(G).Length > 0 && G.Find<Police>() != null && dice.NextDouble() < PressNumbers.VaultHint;
            var others = NewsTexts.Tonights.Where(t => t.key != NewsTexts.Vault && t.key != Data.tonight.key).ToArray(); // aynı satır üst üste gelmez
            bool docked = Docked; // gemi günü satır gemiyi yazar ve hep doğrudur (#940)
            var news = docked ? NewsTexts.TonightOf(NewsTexts.Ship) : vault ? NewsTexts.TonightOf(NewsTexts.Vault) : others[dice.Next(others.Length)];
            Data.tonight = new Tip { key = news.key, night = G.Night, real = docked || vault || dice.NextDouble() < PressNumbers.TonightTrue };
        }

        /// Bugün gemi günü mü? O gece turistler zaten gelir, gemi haberi ayrıca çarpan eklemez.
        bool Docked => G.Find<BoatNight>()?.Docked == true;

        /// Bu gece kaç denizci gelir? Satır yoksa ya da doğru çıkmayacaksa 0.
        public int Crew => Data.tonight.real && Tonight is { crew: true } ? G.Dice("sailors").Next(NightNumbers.CrewLeast, NightNumbers.CrewMost + 1) : 0;

        public override void Mods(ModSheet m)
        {
            if (G.Venue == null || Tonight is not { } t || !Data.tonight.real || t.key == NewsTexts.Ship && Docked) return;
            const string why = "Harbor news";
            m.Times(Mod.Demand, t.guests, why);
            m.Times(Mod.DrinkIncome, t.drinks, why);
            m.Times(Tycoon.Guests.PullOf(t.who), t.pull, why);
            m.Times(RobberyTimes, t.robbery, why);
        }

        /// Oyuncu gazeteyi kapattı: çıkıp dönünce yeniden açılmaz.
        public void Read()
        {
            if (!Data.fresh) return;
            Data.fresh = false;
            G.Save();
        }

        // ---------- ekran ve deneme ----------
        public override void BuildUI(TycoonHud hud) => PaperView.Attach(hud, this, G);

        public override void Dev(DevMenu m)
        {
            m.Row("Papers", () => Data.printed.Count == 0 ? "None yet" : string.Join(", ", Data.printed.Skip(Data.printed.Count - 6)));
            foreach (var story in NewsTexts.All)
            {
                var key = story.key;
                m.Button("Paper: " + key, () =>
                {
                    if (G.Phase != Phase.Day) { Hud.I.Toast("Only by day"); return; }
                    m.Toggle();
                    Print(new Heard { key = key, venue = G.Venue.Shown, rival = Rivals.Name(District.Market) });
                });
            }

            m.Row("Tonight", () => Tonight is { } t ? t.key + (Data.tonight.real ? "" : " (false)") : "-");
            foreach (var news in NewsTexts.Tonights)
            {
                var key = news.key;
                m.Button("Tonight: " + key, () =>
                {
                    if (G.Phase != Phase.Day) { Hud.I.Toast("Only by day"); return; }
                    m.Toggle();
                    Print(new Heard { key = NewsTexts.Notice, venue = G.Venue.Shown });
                    Data.tonight = new Tip { key = key, night = G.Night, real = true };
                });
            }
        }
    }
}

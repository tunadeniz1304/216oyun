using System;
using System.Collections.Generic;

namespace Casino.Tycoon
{
    /// Açık kart: ekranda ne yazıyor, hangi seçenekler var.
    public class OpenCard
    {
        public CardEvent what;
        public string line;
        /// Seçim yapıldıysa sonuç yazısı; null: hâlâ soruyor.
        public string result;
        public Outcome outcome;
        public List<Choice> choices = new();
        /// Doluysa bu seçenek "kim?" diye soruyor: choices kişiler ve "Back".
        public string asking;
        /// Bütün seçenekler kapalı: oyuncu "Let it go" ile çıkar.
        public bool stuck;
        /// Son seçimin göstergelerde değiştirdikleri. Seçimden önce boş.
        public List<StatChange> changes = new();
    }

    public class Choice
    {
        public string key, label;
        /// Doluysa seçenek kapalıdır ve nedeni yazar.
        public string why;
        public int cost;
        public StatChange[] effects = Array.Empty<StatChange>(), failEffects = Array.Empty<StatChange>();
        public float? chance;
        public string note, failNote;
    }

    /// Olayların kuralları. Ekransız çalışır; ekranı EventView gösterir.
    public partial class Events : GameSystem<Events.Save>
    {
        /// rest: olağan bekleyişe eklenen gece (RestMore).
        [Serializable] public class Seen { public string id; public int times, night, rest; }

        /// Gece kartında verilen bir cevap. who: kişi soran seçenekte seçilen kişi.
        [Serializable] public class NightPick { public int night; public string id, key, who; }

        [Serializable]
        public class Save
        {
            public List<Seen> seen = new();
            /// Gündüz sorulacak, henüz cevaplanmamış kartlar.
            public List<string> waiting = new();
            /// Bu gece gelecek rastgele kart sayısı.
            public int nightCards;
            /// Bu gece verilen cevaplar, sırayla. Akşamın kaydına da yazılır (#544).
            public List<NightPick> tonight = new();
            /// Açık gündüz kartı, gecesi ve kalan süresi: kaydedip yükleyen süreyi baştan almaz (#1168).
            public string ask = "";
            public int askNight;
            public float askLeft;
        }

        public override int Order => 20;

        /// Kişi listesinden ilk seçeneklere dönen düğme.
        public const string Back = "back";

        /// Kapıdaki sıra.
        internal readonly DoorQueue Queue = new();

        public OpenCard Card { get; private set; }
        public const float QuestionTime = 45, ResultTime = 20;
        public float Remaining { get; private set; }
        /// Açık sorunun tam süresi: müdür odası uzatır (Rooms.CardTime, #845).
        public float QuestionSeconds { get; private set; } = QuestionTime;
        public Choice TimeoutChoice { get; private set; }
        public event Action Changed;
        /// Oyuncu bir seçenek seçti: kart ve seçeneğin anahtarı. Tutmayan ve yeniden sorulan seçim sayılmaz.
        public event Action<OpenCard, string> Picked;

        readonly List<GameEvent> events = new();
        readonly List<CardEvent> queue = new();
        readonly List<string> tried = new();
        /// Oyun bu gece kapatılıp açıldıysa: önceki denemede verilmiş, henüz tekrarlanmamış cevaplar.
        readonly List<NightPick> before = new();
        const string Answered = "You gave another answer tonight";

        public Events() : this(Discover()) { }

        public Events(params GameEvent[] list)
        {
            foreach (var e in list)
            {
                e.owner = this;
                events.Add(e);
            }
        }

        /// Projede yazılmış bütün olaylar, ada göre sıralı.
        static GameEvent[] Discover()
        {
            var types = new List<Type>(typeof(Game).Assembly.GetTypes());
            types.Sort((a, b) => string.CompareOrdinal(a.FullName, b.FullName));
            var list = new List<GameEvent>();
            foreach (var t in types)
                if (!t.IsAbstract && t.IsSubclassOf(typeof(GameEvent))) list.Add((GameEvent)Activator.CreateInstance(t));
            return list.ToArray();
        }

        /// Yazılmadıysa null.
        public GameEvent Find(string id) => events.Find(e => e.Id == id);

        public int TimesSeen(string id) => Data.seen.Find(s => s.id == id)?.times ?? 0;
        /// Kartın en son geldiği gece, 0: hiç gelmedi.
        public int NightSeen(string id) => Data.seen.Find(s => s.id == id)?.night ?? 0;

        // ---------- kart ----------
        /// Kartı açar ya da sıraya koyar. Olamıyorsa false.
        public bool Open(string id)
        {
            if (Find(id) is not CardEvent e) return false;
            if (G.Skipping || G.Phase is not (Phase.Day or Phase.Night or Phase.Closing)) return false;
            // aynı kart iki kere sırada durmaz; açık kartın seçtiği kişi de değişmesin
            if (Card?.what == e || queue.Contains(e)) return false;
            if (!e.Prepare()) return false;

            if (Card != null) queue.Add(e);
            else Show(e);
            return true;
        }

        void Show(CardEvent e)
        {
            var seen = Data.seen.Find(s => s.id == e.Id);
            if (seen == null) Data.seen.Add(seen = new Seen { id = e.Id });

            // cevaplanmadan kapatılan gündüz kartı yeniden sorulunca ikinci kez sayılmaz
            bool again = Data.waiting.Contains(e.Id) && seen.times > 0 && seen.night == G.Night;
            int times = again ? seen.times - 1 : seen.times;
            seen.times = times + 1;
            seen.night = G.Night;

            Remaining = QuestionSeconds = QuestionTime + G.Value(Rooms.CardTime);
            if (G.Phase == Phase.Day && Data.ask == e.Id && Data.askNight == G.Night && Data.askLeft > 0) Remaining = Math.Min(Data.askLeft, QuestionSeconds);
            KeepTime(e);
            tried.Clear();
            e.Shown(); // Refresh'ten önce: bedel ve kasa doğru görünsün
            Card = new OpenCard { what = e, line = e.Fill(e.Intro(times)) };
            Refresh();
            Sim.Hold = true;
            Changed?.Invoke();
        }

        /// Gündüz soran kartın kalan süresi her an kayda hazır durur.
        void KeepTime(CardEvent e) { if (G.Phase == Phase.Day) (Data.ask, Data.askNight, Data.askLeft) = (e.Id, G.Night, Remaining); }
        void ForgetTime() => (Data.ask, Data.askNight, Data.askLeft) = ("", 0, 0);

        /// Seçeneklerin açık mı kapalı mı olduğunu yeniden hesaplar.
        void Refresh()
        {
            var e = Card.what;
            Card.choices.Clear();
            if (Card.asking != null)
            {
                ListPeople();
                TimeoutChoice = Card.choices.Find(c => c.key == Back);
                return;
            }

            foreach (var o in e.Text.options)
            {
                if (e.Hidden(o.key)) continue;
                var c = new Choice
                {
                    key = o.key, label = e.Fill(o.label), cost = e.Cost(o.key),
                    effects = e.Effects(o.key), failEffects = e.FailEffects(o.key),
                    chance = e.Chance(o.key), note = e.Note(o.key), failNote = e.FailNote(o.key)
                };
                if (tried.Contains(o.key)) c.why = "Already tried";
                else if (e.WhyNot(o.key) is { } why) c.why = why != "" ? why : o.needs ?? "Not possible now";
                else if (c.cost > 0 && c.cost > G.Cash && !e.OnCredit(o.key)) c.why = "Not enough cash";

                Card.choices.Add(c);
            }
            if (Given(e) is { } given) Keep(given.key);
            TimeoutChoice = Card.choices.Find(c => c.why == null && c.key == e.Default);
            if (TimeoutChoice == null)
                foreach (var c in Card.choices)
                    if (c.why == null && (TimeoutChoice == null || c.cost < TimeoutChoice.cost)) TimeoutChoice = c;
            Card.stuck = TimeoutChoice == null; // en sonda: açık seçenek kalmayan kart her zaman bırakılabilir (#596)
        }

        public void Wait(float dt)
        {
            if (Card == null || G.Skipping) return;
            Remaining = Math.Max(0, Remaining - Math.Clamp(dt, 0, .1f));
            if (Card.result == null) KeepTime(Card.what);
            if (Remaining > .001f) return;
            if (Card.result != null || Card.stuck) { Continue(); return; }

            // Kişi seçilmeden süre biterse ana sorunun cevabı geçerli.
            if (Card.asking != null) Pick(Back);
            if (Card.stuck) { Continue(); return; }
            Pick(TimeoutChoice.key);
            // Aynı gecenin kaydı yalnız ücretli dersi açık bırakmış olabilir.
            if (Card?.asking != null && Remaining <= .001f)
            {
                var person = Card.choices.Find(c => c.key != Back && c.why == null);
                if (person != null) Pick(person.key);
                else { Card.stuck = true; Continue(); }
            }
        }

        // ---------- gece verilen cevap ----------
        /// Sonucu görüp oyunu kapatan, aynı gecede aynı karta başka cevap veremez (#544). Zar zaten aynıdır.
        NightPick Given(CardEvent e) => G.Phase is Phase.Night or Phase.Closing ? before.Find(p => p.id == e.Id) : null;

        /// Verilmiş cevaptan başkasını kapatır. O cevap bu kez verilemiyorsa hepsi açık kalır, oyuncu takılmaz.
        void Keep(string key)
        {
            if (Card.choices.Find(c => c.key == key)?.why != null || !Card.choices.Exists(c => c.key == key)) return;
            foreach (var c in Card.choices) if (c.key != key && (Card.asking == null || c.key != Back)) c.why ??= Answered;
        }

        void Remember(string id, string key, string who)
        {
            if (G.Phase is not (Phase.Night or Phase.Closing)) return;
            var now = new NightPick { night = G.Night, id = id, key = key, who = who ?? "" };
            var old = before.Find(p => p.id == id);
            before.Remove(old);
            if (old != null && old.key == now.key && (old.who ?? "") == now.who) return; // kayıtta zaten var
            if (old != null)
            {
                // eski cevap verilemedi: kartın devamı da değişti
                Data.tonight.Remove(old);
                foreach (var p in before) if (p.id == id) Data.tonight.Remove(p);
                before.RemoveAll(p => p.id == id);
            }
            Data.tonight.Add(now);
            if (!G.AmendEvening(Id, json =>
            {
                var save = UnityEngine.JsonUtility.FromJson<Save>(json);
                save.tonight = Data.tonight;
                return UnityEngine.JsonUtility.ToJson(save);
            }))
                Hud.I?.Toast(G.LastSaveError ?? "Could not save the game.");
        }

        /// "Kim?" sorusunun seçenekleri: her birinin kendi bedeli, sonda bedelsiz "Back".
        void ListPeople()
        {
            var e = Card.what;
            foreach (var (key, label) in e.Ask(Card.asking))
            {
                int cost = e.CostFor(Card.asking, key);
                Card.choices.Add(new Choice { key = key, label = label, note = e.Note(key), cost = cost, why = cost > 0 && cost > G.Cash ? "Not enough cash" : null });
            }
            Card.choices.Add(new Choice { key = Back, label = "Back" });
            Card.stuck = false;
            if (Given(e) is { } given && given.key == Card.asking) Keep(given.who);
        }

        /// Açık kartta seçim. Kapalı seçenek yok sayılır.
        public void Pick(string key)
        {
            if (Card == null || Card.result != null) return;
            var choice = Card.choices.Find(c => c.key == key);
            if (choice == null || choice.why != null) return;

            var card = Card;
            var e = card.what;
            // önce kişi soran seçenek: para ve sonuç, kişi seçilince
            if (card.asking == null ? e.Ask(key) != null : key == Back)
            {
                card.asking = card.asking == null ? key : null;
                card.changes.Clear();
                Refresh();
                Changed?.Invoke();
                return;
            }
            string asked = card.asking ?? key;
            Remember(e.Id, asked, card.asking == null ? null : key); // sonuçtan önce: seçim geceyi bitirebilir
            var option = e.Text.Option(asked);
            card.changes = StatChanges.During(G, () =>
            {
                if (choice.cost > 0) G.Add(Stat.Cash, -choice.cost, e.Text.title);
                card.outcome = e.Choose(key);
            });
            var outcome = card.outcome;
            if (outcome != Outcome.Again) Picked?.Invoke(card, asked); // oyunu ya da geceyi bitiren seçim de sayılsın

            if (G.Phase == Phase.Over) { Drop(); return; }
            if (Card != card) return; // seçim geceyi bitirdiyse kart zaten kalkmıştır

            if (outcome == Outcome.Again)
            {
                Remaining = Math.Max(Remaining, ResultTime);
                tried.Add(asked);
                card.asking = null;
                card.line = e.Fill(option.fail ?? option.result);
                Refresh();
                Changed?.Invoke();
                return;
            }

            Data.waiting.Remove(e.Id);
            ForgetTime();
            if (outcome == Outcome.Later) Close();
            else
            {
                Remaining = ResultTime;
                card.result = e.Fill(outcome == Outcome.Failed ? option.fail ?? option.result : option.result);
                Changed?.Invoke();
            }
            if (G.Phase == Phase.Day) G.Save();
        }

        /// Sonuç yazısını kapatır, sıradakini açar.
        public void Continue()
        {
            if (Card == null || Card.result == null && !Card.stuck) return;
            Data.waiting.Remove(Card.what.Id);
            ForgetTime();
            Close();
            if (G.Phase == Phase.Day) G.Save();
        }

        void Close()
        {
            Card = null;
            while (Card == null && queue.Count > 0)
            {
                var next = queue[0];
                queue.RemoveAt(0);
                if (next.Prepare()) Show(next);
            }
            if (Card != null) return;
            Release();
            Changed?.Invoke();
        }

        /// Açık kartı ve sırayı etkisiz atar.
        void Drop()
        {
            queue.Clear();
            if (Card == null) return;
            Card = null;
            Release();
            Changed?.Invoke();
        }

        /// Kart kalkınca zaman yürür; eski bir konuşma hâlâ soruyorsa durmaya devam eder.
        static void Release() => Sim.Hold = StoryUI.I && StoryUI.I.Talking;

        // ---------- akış ----------
        public override void DayStart() => PlanDay();
        public override void NightStart()
        {
            Data.tonight.RemoveAll(p => p.night != G.Night);
            before.Clear();
            before.AddRange(Data.tonight);
            Queue.Clear();
            if (G.OnBoat) { planned.Clear(); Data.waiting.Clear(); ClearInstants(); return; } // gemide kart ve olay yok
            PlanNight();
            PlanInstants();
        }

        public override void Tick(float dt)
        {
            TickCards();
            Queue.Tick(G);
            TickInstants(dt);
        }

        public override void MovedIn() => ClearInstants();

        public override string WhyClosed() =>
            Data.waiting.Count > 0 || Card != null && G.Phase == Phase.Day ? "Answer the card first" : null;

        public override void NightEnd(NightReport report)
        {
            Data.tonight.Clear();
            before.Clear();
            planned.Clear();
            Queue.Clear();
            ClearInstants(); // kalan anlık olaylar cezasız kalkar
            Drop();
            foreach (var e in events) e.NightEnd(report);
        }

        public override void Mods(ModSheet m)
        {
            foreach (var e in events) e.Mods(m);
        }

        // ---------- ekran ve deneme ----------
        public override void BuildUI(TycoonHud hud) => EventView.Attach(hud, this, G);

        /// Olayı elle çağırır. Olduysa null, olmadıysa nedeni.
        public string Try(string id)
        {
            var e = Find(id);
            if (e == null) return "Not made yet";
            if (e is InstantEvent)
            {
                if (G.Phase != Phase.Night) return "Open the doors first";
                return Start(id) != null ? null : "This cannot happen now";
            }
            if (G.Phase is not (Phase.Day or Phase.Night or Phase.Closing)) return "Not now";
            return Open(id) ? null : "This cannot happen now";
        }

        public override void Dev(DevMenu m)
        {
            m.Button("Card timer: 5 seconds left", () => { if (Card != null) Remaining = 5; m.Toggle(); });
            foreach (var t in EventTexts.All)
            {
                var id = t.id;
                m.Button($"{id} {t.title}", () =>
                {
                    if (Try(id) is { } why) Hud.I.Toast(why);
                    else m.Toggle(); // kart ya da ikon görünsün diye liste kapanır
                });
            }
        }
    }
}

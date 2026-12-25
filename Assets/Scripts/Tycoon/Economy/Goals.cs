using System;
using System.Collections.Generic;
using UnityEngine;

namespace Casino.Tycoon
{
    /// Ödüllerin sayıları (KARARLAR "Kilometre taşları"). Komiserinki PoliceNumbers içinde.
    public static class GoalNumbers
    {
        public const int Tables = 2, QuietNights = 5, TableReputation = 3, FirstNights = 7, Whales = 3;
        public const float RenovationPrice = .5f;
    }

    /// Tek hedef. text ve reward oyuncunun okuduğu yazılar.
    public class Goal
    {
        public string key, text, reward;
        /// Hedefin açıldığı mekân: ondan önce bitmez.
        public int tier;
        /// Ödül unvansa kendisi, değilse null.
        public string title;
        /// Ödül duvara asılan bir kupaysa eşyası (Trophies), değilse null.
        public string trophy;
        /// Önce bitmesi gereken hedef: o bitene kadar listede görünmez. Yoksa null.
        public string after;
    }

    /// On hedef, ödülleri ve unvanlar. Her ödül bir kez verilir.
    /// Başka sistem hedefi Reach ile bitirir, bitmiş mi diye Has ile sorar. Liste kapalıdır: "Rafta" olanlar eklenmez.
    public class Goals : GameSystem<Goals.Save>, IVenueGoals
    {
        [Serializable]
        public class Save
        {
            public List<string> done = new();
            /// 2. mekândan beri üst üste kaç gece baskın gelmedi?
            public int quietNights;
            /// İlk tadilat hedefi bittiğinde alınmış tadilat sayısı. Sayaç bundan ilerleyince indirim kullanılmıştır.
            public int renovations;
            /// Birinci olduktan sonra üst üste kaç gece birinci kaldık?
            public int firstNights;
            /// Masaya oturmuş balinalar.
            public int whales;
        }

        public const string OpenClub = "open-nightclub", FirstWhale = "first-whale", OpenCasino = "open-casino", NumberOne = "number-one", StayFirst = "stay-first", ThreeWhales = "three-whales", EveryRoom = "every-room";

        /// KARARLAR tablosunun sırası. Unvanlar da bu sırayla büyür.
        public static readonly Goal[] All =
        {
            new() { key = VenueDefs.FirstRenovation, tier = 1, text = TextOf(VenueDefs.FirstRenovation), reward = "next renovation at half price" },
            new() { key = VenueDefs.SecondTable, tier = 1, text = TextOf(VenueDefs.SecondTable), reward = $"reputation +{GoalNumbers.TableReputation}" },
            Opening(OpenClub, 2),
            new() { key = VenueDefs.FiveQuietNights, tier = 2, text = TextOf(VenueDefs.FiveQuietNights), reward = "bribes lower more heat" },
            new() { key = FirstWhale, tier = 3, text = "Host your first whale", reward = "VIP events come more often" },
            Opening(OpenCasino, 3),
            Titled(new() { key = NumberOne, tier = 3, text = "Be number one in the city" }, "King of the Harbor"),
            new() { key = StayFirst, tier = 3, after = NumberOne, text = $"Stay first for {GoalNumbers.FirstNights} nights", reward = "a gold cup on your wall", trophy = Trophies.Cup },
            new() { key = ThreeWhales, tier = 3, after = FirstWhale, text = $"Host {GoalNumbers.Whales} whales", reward = "a gold whale on your wall", trophy = Trophies.Whale },
            new() { key = EveryRoom, tier = 3, text = "Open all rooms that fit", reward = "a gold key on your wall", trophy = Trophies.Key },
        };

        /// Haritada yazan cümlenin aynısı.
        static string TextOf(string key)
        {
            foreach (var v in VenueDefs.All) foreach (var g in v.goals) if (g.key == key) return g.text;
            return key;
        }
        static Goal Opening(string key, int tier)
        {
            var v = VenueDefs.Of(tier);
            return Titled(new() { key = key, tier = tier, text = $"Open the {v.name.ToLowerInvariant()}" }, v.title);
        }
        static Goal Titled(Goal g, string title)
        {
            g.title = title;
            g.reward = "the title " + title;
            return g;
        }

        public static Goal Of(string key) => Array.Find(All, g => g.key == key);

        // ---------- başka sistemlerin kullandığı ----------
        /// Hedef bitti mi? Ödülü bir özellik açan hedefler de böyle sorulur: Goals.Has(Goals.FirstWhale)
        public static bool Has(string key) => Game.I?.Find<Goals>()?.IsDone(key) == true;

        /// Hedefi bitirir ve ödülünü verir. Şimdi bittiyse true; zaten bitmişse ya da mekânı daha açılmamışsa hiçbir şey olmaz.
        public bool Reach(string key)
        {
            var goal = Of(key);
            if (goal == null) { Debug.LogError("Böyle bir hedef yok: " + key); return false; }
            return G.Venue != null && G.Venue.tier >= goal.tier && Finish(goal);
        }

        /// Hedef şimdi bitti, ödülü verildi.
        public event Action<Goal> Reached;

        /// Geç oyun hedefleri (LateGoals) aynı kutlama kartını tetikler.
        internal void Announce(Goal goal) => Reached?.Invoke(goal);

        public bool IsDone(string goal) => Data.done.Contains(goal);

        /// Oyuncunun şimdiki unvanı. İlk mekân alınana kadar null.
        public string Title
        {
            get
            {
                if (G.Venue == null) return null;
                for (int i = All.Length - 1; i >= 0; i--) if (All[i].title != null && IsDone(All[i].key)) return All[i].title;
                return VenueDefs.Of(1).title;
            }
        }

        /// Bu mekânda yapılabilecek, bitmemiş hedefler.
        public List<Goal> Open
        {
            get
            {
                var list = new List<Goal>();
                foreach (var g in All) if (G.Venue != null && g.tier <= G.Venue.tier && !IsDone(g.key) && (g.after == null || IsDone(g.after))) list.Add(g);
                return list;
            }
        }

        /// Bu mekân basamağının sabit hedefleri bitti mi?
        public bool TierDone(int tier)
        {
            foreach (var g in All) if (g.tier == tier && !IsDone(g.key)) return false;
            return true;
        }

        /// Orta/geç oyun hedef zinciri bu mekân ve gecede açık mı?
        /// 2. mekân: 5 sessiz gece bitince ya da orta/son oyunda (ClubOpenNight+).
        /// 3. mekân: orada üç gece geçince (#650), 1 numara olunca, tüm sabit hedefler bitince ya da son 15 gecede (OpenNight+).
        public bool AllowsLateGoals(int tier, int night)
        {
            if (tier < LateGoalNumbers.MinTier) return false;
            if (tier < LateGoalNumbers.Tier) return IsDone(VenueDefs.FiveQuietNights) || night >= LateGoalNumbers.ClubOpenNight || Open.Count == 0;
            return night >= LateGoalNumbers.OpenNight || G.Venue is { moved: > 0 } here && here.tier == tier && night >= here.moved + LateGoalNumbers.SettleNights || IsDone(NumberOne) || Open.Count == 0;
        }

        // ---------- bitme ve ödül ----------
        bool Finish(Goal goal)
        {
            if (IsDone(goal.key)) return false;
            Data.done.Add(goal.key); // ödülden önce: ödül kasayı ya da itibarı değiştirince buraya yeniden gelinir
            if (goal.key == VenueDefs.FirstRenovation) Data.renovations = G.CountOf(Renovation.Counter);
            if (goal.key == VenueDefs.SecondTable) G.Add(Stat.Reputation, GoalNumbers.TableReputation, "Second game table");
            G.Core.today.solved.Add("Goal: " + goal.text); // gece raporunda işaretli durur
            Reached?.Invoke(goal);
            return true;
        }

        /// Sıradaki tadilat yarı fiyatına mı?
        public bool HalfPrice => IsDone(VenueDefs.FirstRenovation) && G.CountOf(Renovation.Counter) == Data.renovations;

        public override void Mods(ModSheet m)
        {
            if (HalfPrice) m.Times(Renovation.PriceTimes, GoalNumbers.RenovationPrice, "First renovation");
        }

        // ---------- hedeflerin izlenmesi ----------
        Game watched;

        public override void NewGame() => Watch();
        /// Hedeflerden önceki kayıtta çoktan yapılmış olanlar da burada biter, ödülleri bir kez verilir.
        public override void Loaded() { Watch(); Look(); }
        public override void MovedIn() => Look();

        void Watch()
        {
            if (watched == G) return;
            watched = G;
            G.Changed += (stat, _, _) => { if (stat == Stat.Cash && G.Phase == Phase.Day) Look(); }; // eşya alınınca kasa değişir
        }

        /// Salona ve sayaçlara bakarak anlaşılan hedefler. Ötekileri kendi sistemleri Reach ile bitirir.
        internal void Look()
        {
            if (G.Venue == null) return;
            if (G.CountOf(Renovation.Counter) > 0) Reach(VenueDefs.FirstRenovation);
            if (G.Venue.hall.items.FindAll(d => HouseEdge.NeedsDealer(d.type)).Count >= GoalNumbers.Tables) Reach(VenueDefs.SecondTable);
            Reach(OpenClub);
            Reach(OpenCasino);
            if (Rooms.Left == 0) Reach(EveryRoom);
        }

        /// Sayılan hedefte ne kadar yol alındı? Sayılmayan hedefte null.
        public string Progress(string key) => key switch
        {
            VenueDefs.FiveQuietNights => $"{QuietNights} / {GoalNumbers.QuietNights}",
            StayFirst => $"{Data.firstNights} / {GoalNumbers.FirstNights}",
            ThreeWhales => $"{Whales} / {GoalNumbers.Whales}",
            EveryRoom => $"{Rooms.Opened} / {Rooms.Opened + Rooms.Left}",
            _ => null
        };

        // ---------- birincilik ve balinalar ----------
        /// Her gece sonunda Rivals söyler. Sayım birinci olunan geceden sonra başlar, yer kaptırılınca sıfırlanır.
        public void FirstTonight(bool first)
        {
            if (IsDone(NumberOne) && !IsDone(StayFirst)) CountFirst(first ? Data.firstNights + 1 : 0);
        }
        void CountFirst(int nights)
        {
            Data.firstNights = Mathf.Clamp(nights, 0, GoalNumbers.FirstNights);
            if (Data.firstNights >= GoalNumbers.FirstNights) Reach(StayFirst);
        }

        /// Sayaçtan önceki kayıtta ilk balina gelmişse o da sayılır.
        public int Whales => Mathf.Max(Data.whales, IsDone(FirstWhale) ? 1 : 0);

        /// Bir balina ilk elini oynadı. true: bu ilk balinaydı.
        public bool HostWhale()
        {
            Data.whales = Whales + 1;
            bool first = Reach(FirstWhale);
            if (Data.whales >= GoalNumbers.Whales) Reach(ThreeWhales);
            return first;
        }

        // ---------- baskınsız geceler ----------
        int raids; // gece başlarken gelmiş baskın sayısı

        static int QuietTier => Of(VenueDefs.FiveQuietNights).tier;
        bool Raided => G.CountOf(Police.Counter) != raids;

        /// Üst üste baskınsız gece. Bu gece baskın geldiyse 0.
        public int QuietNights => G.Phase is Phase.Night or Phase.Closing && Raided ? 0 : Data.quietNights;

        public override void NightStart()
        {
            raids = G.CountOf(Police.Counter);
            Look();
        }

        /// Atlatılan baskın da baskındır, sayım baştan başlar.
        public override void NightEnd(NightReport report)
        {
            if (G.Venue.tier < QuietTier || IsDone(VenueDefs.FiveQuietNights)) return;
            CountQuiet(Raided ? 0 : Data.quietNights + 1);
        }

        void CountQuiet(int nights)
        {
            Data.quietNights = Mathf.Clamp(nights, 0, GoalNumbers.QuietNights);
            if (Data.quietNights >= GoalNumbers.QuietNights) Reach(VenueDefs.FiveQuietNights);
        }

        // ---------- ekran ve deneme ----------
        public override void BuildUI(TycoonHud hud) => GoalsView.Attach(hud, this, G);

        public override void Dev(DevMenu m)
        {
            foreach (var goal in All)
                m.Row(goal.key, () => IsDone(goal.key) ? "Done" : "Open", ("−", () => Undo(goal.key)), ("+", () => Force(goal.key)));
            m.Row("Nights without a raid", () => $"{QuietNights} / {GoalNumbers.QuietNights}", ("−", () => CountQuiet(Data.quietNights - 1)), ("+", () => CountQuiet(Data.quietNights + 1)));
            m.Row("Nights as number one", () => Progress(StayFirst), ("−", () => CountFirst(Data.firstNights - 1)), ("+", () => CountFirst(Data.firstNights + 1)));
            m.Row("Whales hosted", () => Progress(ThreeWhales), ("−", () => Data.whales = Mathf.Max(0, Data.whales - 1)), ("+", () => HostWhale()));
            m.Button("Ready for the next venue", ReadyForNext);
        }

        /// F1 menüsü: mekânına bakmadan bitirir.
        public void Force(string key) => Finish(Of(key));
        /// F1 menüsü: yeniden denemek için hedefi açar. Verilen ödül geri alınmaz.
        void Undo(string key)
        {
            Data.done.Remove(key);
            if (key == VenueDefs.FiveQuietNights) Data.quietNights = 0;
            if (key == StayFirst) Data.firstNights = 0;
            if (key is ThreeWhales or FirstWhale) Data.whales = 0;
        }

        /// F1 menüsü: sıradaki mekânın hedeflerini, itibarını ve parasını tamamlar.
        public void ReadyForNext()
        {
            if (G.Venue == null || VenueDefs.Of(G.Venue.tier + 1) is not { } next) return;
            foreach (var g in next.goals) Force(g.key);
            if (G.Get(Stat.Reputation) < next.reputation) G.Set(Stat.Reputation, next.reputation, "Dev menu");
            if (G.Cash < next.price) G.Set(Stat.Cash, next.price, "Dev menu");
        }
    }
}

using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Casino.Tycoon
{
    /// Rakiplerin bütün sayıları. Denge işi (#343) burayı ayarlar. Dökümanlarda rakip sayısı yoktur: hepsi öneri.
    public static class RivalNumbers
    {
        // ---------- başlangıç: Liman, Çarşı, Sahil ----------
        /// Öneri. Haftalık kazanç sırayla yaklaşık $1,300, $13,000 ve $38,000 eder:
        /// her mekânda iyi kurulmuş salonun ölçülen haftalık kârının biraz altında.
        public static readonly float[] Reputation = { 40, 55, 70 }, Appeal = { 8, 14, 16 };
        /// Öneri: bir müşterinin bıraktığı para ve gecelik sabit gider, mahalleye göre.
        public static readonly int[] Spend = { 20, 70, 105 }, Fixed = { 90, 870, 2650 };

        // ---------- pazar (öneri) ----------
        /// Hiçbir yere gitmeyen müşteri, oradaki rakibin başlangıçtaki çekim gücünün katı. Havuz = rakip + dışarıda kalan.
        /// Liman'ınki büyük: yoksa 3. mekândayken küçük Liman pazarı komşumuzdan çok etkilenirdi.
        public static readonly float[] Outside = { 8, 3, 3 };
        /// Bizim çekim gücümüz kendi mahallemizde ve öteki mahallelerde ne kadar sayılır?
        public const float Near = 1, Far = .3f;
        /// Günlük oynama: müşteri sayısı en çok bu kadar aşağı ya da yukarı.
        public const float Noise = .08f;

        // ---------- ekonomi (öneri) ----------
        /// Kazancın cazibeye giden payı. Lastik bant (D-15): çok öndeki az, çok gerideki çok yatırır.
        public const float Invest = .3f, Careful = .25f, Bold = .36f, Ahead = 1.5f, Behind = .6f;
        /// Cazibenin her gece eskiyen payı, tavanı ve başlangıca göre tabanı.
        public const float Ageing = .05f, AppealMost = 18, AppealLeast = .5f;
        /// Yatırımdaki değişimin cazibeye ne kadarı yansır? 1 olursa küçülen rakip kendi kendine hızla erir.
        public const float Response = .4f;
        /// İtibar pazar payındaki değişime göre yavaşça yer değiştirir.
        public const float ReputationSwing = 20, ReputationStep = .05f, ReputationLeast = 10, ReputationMost = 95;

        // ---------- bizim talebimiz (öneri) ----------
        public const float DemandLeast = .8f, DemandMost = 1.25f;
    }

    /// Tek rakibin kayıtlı hali.
    [Serializable]
    public class RivalState
    {
        public string key;
        public float reputation, appeal, money;
        /// Son gecenin müşterisi.
        public int guests;
        /// Son 7 gecenin kazancı.
        public List<int> days = new();
        public int Week => days.Sum();
    }

    /// Sıralamanın tek satırı. was 0: geçen haftası yok.
    [Serializable]
    public class RankRow
    {
        public string key;
        public int rank, week, guests, was;
    }

    /// Üç rakip, ortak müşteri pazarı ve haftalık sıralama. Ekransız çalışır; ekranı RankingView gösterir.
    public class Rivals : GameSystem<Rivals.Save>, IRivalSource
    {
        [Serializable]
        public class Save
        {
            public List<RivalState> list = new();
            /// Bizim son 7 gecemizin kârı ve son gecenin müşterisi.
            public List<int> ourDays = new();
            public int ourGuests;
            /// Pazarın bizim talebimize çarpanı. Gece sonunda hesaplanır: Mods içinde G.Value sorulamaz.
            public float demand = 1;
            public List<RankRow> ranking = new();
            /// Sıralama daha gösterilmedi.
            public bool news;
        }

        /// Sıralamada bizim satırımızın anahtarı.
        public const string Us = "us";
        const int Week = 7;
        /// Çekim gücü hesabında "bol yer".
        const int Room = 1000;
        static readonly string[] keys = { "harbor", "market", "coast" };

        /// Heat'ten (50) sonra: gecenin kârı kesinleşmiş olsun.
        public override int Order => 60;

        public RivalState Of(District d) => Data.list.Find(r => r.key == keys[(int)d]);
        public int OurWeek => Data.ourDays.Sum();
        public List<RankRow> Ranking => Data.ranking;
        /// Sıradaki sıralamanın gecesi, bu gece dahil.
        public int NextRanking => (G.Night + Week - 1) / Week * Week;

        public static string Name(District d) => Array.Find(RivalInfo.Waiting, r => r.district == d).name;
        public static District DistrictOf(string key) => (District)Array.IndexOf(keys, key);
        /// Sıralamada yazan ad.
        public string NameOf(string key) => key == Us ? G.Venue?.name : Name(DistrictOf(key));

        /// Haritadaki güncel sayılar. Sınıfın adıyla aynı olduğu için yalnız arayüzden sorulur.
        IReadOnlyList<RivalInfo> IRivalSource.Rivals => RivalInfo.Waiting.Select(w =>
        {
            var r = Of(w.district);
            return new RivalInfo { name = w.name, district = w.district, reputation = r.reputation, guests = r.guests, week = r.Week };
        }).ToList();

        // ---------- çekim gücü ----------
        /// Herkes için aynı formül: boş yeri bol bir salonda bu itibar ve cazibeye kaç kişi gelir?
        static float Pull(District d, float reputation, float appeal) => NightNumbers.Demand((int)d + 1, reputation, appeal, 1, Room);
        static float StartPull(District d) => Pull(d, RivalNumbers.Reputation[(int)d], RivalNumbers.Appeal[(int)d]);
        /// Mahallemiz. Mekân yoksa null.
        District? Home => G.Venue == null ? null : VenueDefs.Of(G.Venue.tier)?.district;

        // ---------- akış ----------
        public override void NewGame()
        {
            Data.list.Clear();
            foreach (var w in RivalInfo.Waiting)
                Data.list.Add(new RivalState { key = keys[(int)w.district], reputation = RivalNumbers.Reputation[(int)w.district], appeal = RivalNumbers.Appeal[(int)w.district] });
            // harita ilk günden anlamlı görünsün: rakiplerin geçmiş haftası biz yokken işlemiş gibi dolar
            var dice = G.Dice("rivals start");
            for (int i = 0; i < Week; i++) Trade(dice, 0);
            Compare();
        }

        public override void MovedIn() => Compare();

        public override void NightEnd(NightReport report)
        {
            Keep(Data.ourDays, report.Profit);
            Data.ourGuests = G.Find<NightShift>()?.Sim?.Guests.Count ?? 0;
            var home = Home;
            float ours = home is { } h ? Pull(h, G.Get(Stat.Reputation), G.Value(Mod.Appeal)) : 0;
            Trade(G.Dice("rivals"), ours);
            Compare();
            if (G.Night % Week == 0) Rank();
        }

        static void Keep(List<int> days, int amount)
        {
            days.Add(amount);
            if (days.Count > Week) days.RemoveAt(0);
        }

        /// Bir gecelik ticaret: pazar bölüşülür, rakip kazanır, yatırır, itibarı yer değiştirir.
        void Trade(System.Random dice, float ours)
        {
            var home = Home;
            foreach (var r in Data.list)
            {
                var d = DistrictOf(r.key);
                int i = (int)d;
                float start = StartPull(d), outside = start * RivalNumbers.Outside[i], pool = start + outside;
                float pull = Pull(d, r.reputation, r.appeal), near = d == home ? RivalNumbers.Near : RivalNumbers.Far;
                float share = pull / (pull + near * ours + outside);
                float noise = 1 + ((float)dice.NextDouble() * 2 - 1) * RivalNumbers.Noise;
                r.guests = Math.Max(1, Mathf.RoundToInt(pool * share * noise));

                int income = Math.Max(0, r.guests * RivalNumbers.Spend[i] - RivalNumbers.Fixed[i]);
                float spent = income * Investment(r);
                r.money += income - spent;
                Keep(r.days, income);

                // başlangıç kazancının olağan payını yatıran rakibin cazibesi başlangıçta kalır
                float usual = (start * RivalNumbers.Spend[i] - RivalNumbers.Fixed[i]) * RivalNumbers.Invest;
                float target = RivalNumbers.Appeal[i] * (1 + RivalNumbers.Response * (spent / usual - 1));
                float appeal = Mathf.Lerp(r.appeal, target, RivalNumbers.Ageing);
                r.appeal = Mathf.Clamp(appeal, RivalNumbers.Appeal[i] * RivalNumbers.AppealLeast, RivalNumbers.AppealMost);

                float startShare = start / (start + outside);
                float deserved = RivalNumbers.Reputation[i] + RivalNumbers.ReputationSwing * (share / startShare - 1);
                SetReputation(r, Mathf.Lerp(r.reputation, deserved, RivalNumbers.ReputationStep));
            }
        }

        /// Lastik bant gecelik ortalamayla bakar: ilk gecelerde yarım haftamız tam haftayla kıyaslanmasın.
        float Investment(RivalState r)
        {
            if (Data.ourDays.Count == 0 || r.days.Count == 0) return RivalNumbers.Invest;
            double mine = Data.ourDays.Average(), theirs = r.days.Average();
            if (theirs > mine * RivalNumbers.Ahead) return RivalNumbers.Careful;
            return theirs < mine * RivalNumbers.Behind ? RivalNumbers.Bold : RivalNumbers.Invest;
        }

        static void SetReputation(RivalState r, float value) => r.reputation = Mathf.Clamp(value, RivalNumbers.ReputationLeast, RivalNumbers.ReputationMost);

        /// Bizim talebimiz yalnız mahallemizdeki rakibe bakar: başlangıçtaki gücündeyken tam 1.
        void Compare()
        {
            Data.demand = 1;
            if (Home is not { } h) return;
            var r = Of(h);
            Data.demand = Mathf.Clamp(StartPull(h) / Pull(h, r.reputation, r.appeal), RivalNumbers.DemandLeast, RivalNumbers.DemandMost);
        }

        public override void Mods(ModSheet m) => m.Times(Mod.Demand, Data.demand, "Rivals");

        // ---------- sıralama (D-14) ----------
        /// Dört mekân, haftalık kazanca göre. Eşitlikte biz alttayız: geçmek gerekir.
        public void Rank()
        {
            if (G.Venue == null) return;
            var rows = Data.list.Select(r => new RankRow { key = r.key, week = r.Week, guests = r.guests }).ToList();
            rows.Add(new RankRow { key = Us, week = OurWeek, guests = Data.ourGuests });
            rows = rows.OrderByDescending(r => r.week).ToList(); // sıralama kararlıdır, biz listenin sonundaydık
            for (int i = 0; i < rows.Count; i++)
            {
                rows[i].rank = i + 1;
                rows[i].was = Data.ranking.Find(x => x.key == rows[i].key)?.rank ?? 0;
            }
            Data.ranking = rows;
            Data.news = true;
            if (rows[0].key == Us) G.Find<Goals>()?.Reach(Goals.NumberOne);
        }

        // ---------- ekran ve deneme ----------
        public override void BuildUI(TycoonHud hud) => RankingView.Attach(hud, this, G);

        public override void Dev(DevMenu m)
        {
            foreach (var w in RivalInfo.Waiting)
            {
                var d = w.district;
                m.Row(w.name + " reputation", () => Of(d).reputation.ToString("0"),
                    ("−", () => SetReputation(Of(d), Of(d).reputation - 5)), ("+", () => SetReputation(Of(d), Of(d).reputation + 5)));
                m.Row(w.name + " week", () => Lang.Money(Of(d).Week), ("−", () => Scale(Of(d), .8f)), ("+", () => Scale(Of(d), 1.25f)));
            }
            m.Button("Ranking now", Rank);
        }

        static void Scale(RivalState r, float times)
        {
            for (int i = 0; i < r.days.Count; i++) r.days[i] = Mathf.RoundToInt(r.days[i] * times);
        }
    }
}

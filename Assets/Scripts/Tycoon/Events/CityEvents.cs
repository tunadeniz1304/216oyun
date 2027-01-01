using System;
using System.Collections.Generic;

namespace Casino.Tycoon
{
    /// Şehir olaylarının (OLAYLAR.md 9. grup) bütün sayıları.
    public static class CityTuning
    {
        // 9.1 derbi
        public static readonly int[] Screen = { 90, 400, 2050 };      // mekâna göre (#1234)
        public const float DerbyDemand = .6f;
        // 9.2 gazeteci (öneri)
        public static readonly int[] Hush = { 180, 800, 4000 };       // mekâna göre, 2. mekândan gelir (#1234)
        public const float InterviewDemand = 1.25f;
        public const int InterviewNights = 3, InterviewHeat = 10, DoorReputation = 3;
        // 9.3 Necmi'nin dersi
        /// Ders, Staff panelindeki eğitimin (Staff.TrainPrice) bu kadarıdır (#600): Necmi biraz ucuzdur ama sadakat kazandırmaz ve her gün gelmez.
        public const float LessonShare = .8f;
        // 9.4 bayram
        public const float HolidayDemand = 2;
        /// Öneri (#743): 20. ve 45. gecedeki küçük bayram. Kalabalığı da primi de küçüktür.
        public const float SmallHolidayDemand = 1.4f, SmallHolidayShare = .25f;
        public static float HolidayDemandOn(int night) => EventCalendar.SmallHoliday(night) ? SmallHolidayDemand : HolidayDemand;
        public static float HolidayShareOn(int night) => EventCalendar.SmallHoliday(night) ? SmallHolidayShare : HolidayShare;
        public const int RefusedLoyalty = 1;
        /// Öneri (#742): prim alamayan ekip o gece ağırdan alır, müşteri de bunu görür. Yoksa reddetmek kalabalık geceyi bedavaya getiriyordu.
        public const float RefusedDrinks = .85f;
        public const int RefusedReputation = 2;
        /// Öneri (#688): bayram primi gecelik maaşların bu kadarı. Maaşın tamamıyken ödemek, reddetmenin getireceği hırsızlıktan hep pahalıydı.
        public const float HolidayShare = .5f;
        // 9.6 yeni otel (öneri): seçim oyun sonuna kadar sürer. Pay, otelin gönderdiği turistlerin bıraktığı paradan.
        // Az turistte pay, çok turistte servis kazandırır. Ölçüm (#600, 350'şer gece): iki yolun eşitlendiği bedel küçük salonda ~$220,
        // dolu salonda ün 40'ta ~$380, 60'ta ~$420, 95'te ~$580. Pay ayrıca turistlerin kazandığı gece hiç kesilmez.
        public const float DealTourists = 2, HotelShare = .4f, ShuttleTourists = 1.8f;
        /// Gecelik taban ve otelden taşınan turist başına (#742). Eskiden sabit $450 idi: salon doldukça servis pay vermekten açıkça ucuz kalıyordu.
        public const int Shuttle = 150, ShuttleSeat = 15;
    }

    /// Derbi ve bayram geceleri, röportajın getirdiği müşteri, otelle anlaşma. Kart sınıfları kayda girmediği için etkileri burada durur.
    public class CityNights : GameSystem<CityNights.Save>
    {
        /// 9.6'nın seçenekleri.
        public const string Deal = "deal", Shuttle = "shuttle";
        /// Rapordaki gider adları.
        public const string HotelCut = "Hotel's share", HotelVan = "Hotel shuttle";

        [Serializable]
        public class Save
        {
            /// Etkinin geçerli olduğu gece, 0: yok.
            public int slow, derby, holiday, screen, book, pressFrom, pressUntil, gala, spotlight;
            /// Deal, Shuttle ya da boş.
            public string hotel;
        }

        public override int Order => 30;

        /// Salonda çalışan bir televizyon var mı?
        public bool HasTv => G.Venue != null && G.Venue.hall.items.Exists(WorkingTv);
        public bool WorkingTv(ItemData d) => (d.type is "tv" or "crttv") && !d.broken && G.OutOfUse(d) == null;
        // Televizyon varsa sabit derbi kartı açılmaz.
        public bool DerbyTonight => Data.derby == G.Night || EventCalendar.Fixed(G.Night, G.Venue.tier) == "9.1";

        /// Bu gece bahis salonu maça bahis alıyor mu (#1008)?
        public bool TakesBets => Data.book > 0 && Data.book == G.Night && RaceBookPack.Open(G);

        public override void MovedIn()
        {
            Data.slow = Data.derby = Data.holiday = Data.screen = Data.book = Data.pressFrom = Data.pressUntil = Data.gala = Data.spotlight = 0;
            Data.hotel = null;
        }

        /// Otelin turistleri kaç katına çıkardığı, 1: anlaşma yok.
        public float HotelTourists => Data.hotel switch { Deal => CityTuning.DealTourists, Shuttle => CityTuning.ShuttleTourists, _ => 1 };

        public static float Demand(int tier, float times) => 1 + NightNumbers.Share(NightNumbers.Of(GuestType.Tourist), tier) * (times - 1);

        public override void Mods(ModSheet m)
        {
            // televizyon karttan sonra alınsa da gece normale döner
            if (Data.derby == G.Night && Data.screen != G.Night && !HasTv && !TakesBets) m.Times(Mod.Demand, CityTuning.DerbyDemand, "Derby night");
            if (Data.holiday == G.Night) m.Times(Mod.Demand, CityTuning.HolidayDemandOn(G.Night), "Holiday");
            if (Data.slow == G.Night) m.Times(Mod.DrinkIncome, CityTuning.RefusedDrinks, "Tired staff");
            if (Data.pressFrom <= G.Night && G.Night <= Data.pressUntil) m.Times(Mod.Demand, CityTuning.InterviewDemand, "Interview");
            if (Data.gala == G.Night) m.Times(Mod.Demand, 1.35f, "High-roller gala");
            if (Data.spotlight == G.Night) m.Times(Mod.Demand, 1.25f, "Final spotlight");
            if (HotelTourists is var times && times > 1 && G.Venue != null)
            {
                // otelden gelen, başkasının yerine değil onların üstüne gelir: karışımla birlikte toplam da büyür (Guests ile aynı kural)
                m.Times(Tycoon.Guests.PullOf(GuestType.Tourist), times, "Hotel guests");
                m.Times(Mod.Demand, Demand(G.Venue.tier, times), "Hotel guests");
            }
        }

        /// Otelin payı, kapıdan gelen turistlerin kaybettiği paradan: turistlerin yalnız otelden gelen kısmı sayılır.
        public const float CutOf = (1 - 1 / CityTuning.DealTourists) * CityTuning.HotelShare;

        /// Gece ortasında bir kartın getirdiği müşteri (6.7 kafilesi): NightSim.Bring numarayı gecenin planından sonrasından verir. Otel onu göndermedi, payı da yok (#646).
        static bool Extra(NightSim sim, Guest g) => g.no > sim.Plan.guests + sim.Plan.vips;

        /// Servisin o geceki parası: taban, üstüne taşınan her turist. Turistlerin yalnız servisin getirdiği kısmı sayılır.
        public static int ShuttleBill(NightSim sim)
        {
            int tourists = 0;
            if (sim != null) foreach (var g in sim.Guests) if (g.kind == GuestType.Tourist && !Extra(sim, g)) tourists++;
            return ShuttleBill(tourists);
        }
        public static int ShuttleBill(int tourists) => CityTuning.Shuttle + (int)Math.Round(tourists * (1 - 1 / CityTuning.ShuttleTourists)) * CityTuning.ShuttleSeat;

        /// Otelin payı ve servisin parası her gece sonunda kasadan çıkar.
        public override void NightEnd(NightReport report)
        {
            if (Data.book == G.Night && G.Venue.hall.items.Exists(d => d.type == RaceBookPack.Id) && G.Find<NightShift>()?.Sim is { } floor)
                G.Add(Stat.Cash, floor.Guests.Count * RaceBookPack.MatchBet, RaceBookPack.Match);
            if (Data.hotel == Shuttle) G.Add(Stat.Cash, -ShuttleBill(G.Find<NightShift>()?.Sim), HotelVan);
            if (Data.hotel != Deal || G.Find<NightShift>()?.Sim is not { } sim) return;
            int left = 0;
            foreach (var g in sim.Guests) if (g.kind == GuestType.Tourist && !Extra(sim, g)) left -= g.Net;
            int cut = (int)Math.Round(left * CutOf);
            if (cut > 0) G.Add(Stat.Cash, -cut, HotelCut); // turistler kazandıysa otel pay istemez
        }

        public override void Dev(DevMenu m)
        {
            m.Row("Hotel", () => Data.hotel is { Length: > 0 } way ? way : "None");
            if (G.Venue?.tier == 3) m.Button(HotelTourists > 1 ? "End the hotel deal" : "Make the hotel deal", () => Data.hotel = HotelTourists > 1 ? null : Deal);
            m.Row("Tourists tonight", () => G.Find<NightShift>()?.Sim is { } sim ? $"{sim.Guests.FindAll(g => g.kind == GuestType.Tourist).Count} of {sim.Guests.Count}" : "-");
        }
    }

    /// 9.1 Derbi akşamı ve salonda ekran yok: dev ekran kiralanır ya da sakin gece kabul edilir.
    /// Bahis salonu varsa (#1008) ekran onun duvarındadır: kart, televizyon olsa da maça bahis almayı sorar.
    public class DerbyEvent : CardEvent
    {
        public override string Id => "9.1";
        public override string Default => Book ? "book" : "accept";
        bool Book => RaceBookPack.Open(G);
        public override bool Hidden(string key) => key switch { "screen" => Book, "book" => !Book, "watch" => !Book || !City.HasTv, _ => Book && City.HasTv };
        public override string Intro(int times) => Book ? BookIntro : base.Intro(times);
        string MatchNote
        {
            get
            {
                if (G.Phase != Phase.Day || G.Find<NightShift>() is not { } shift) return "Every guest bets on the match";
                // bahis kalabalığı da geri getirir (#1235). Televizyon varken ya da salon zaten doluyken müşteri değişmez, yalnız para yazar.
                var (before, after) = shift.Compare(ref City.Data.book, 0, G.Night);
                string bets = $"About {Lang.Money(after.Total * RaceBookPack.MatchBet)} in match bets";
                return before.guests == after.guests ? bets : $"About {after.guests} guests tonight instead of {before.guests}. {bets}";
            }
        }
        /// Maç bahsi kaçaktır, polis duyar (#1167).
        public override StatChange[] Effects(string key) => key == "book" ? new[] { Change(Stat.Heat, RaceBookPack.MatchHeat) } : None;
        const string BookIntro = "Big match tonight. The whole town wants to put money on it.";
        public override string Note(string key) => key == "book" ? MatchNote : key == "watch" ? null : key != "screen" ? Forecast(ref City.Data.derby, 0, G.Night, CityTuning.DerbyDemand)
            : Useless ? null : Forecast(ref City.Data.screen, 0, G.Night, 1 / CityTuning.DerbyDemand);
        /// Salon ekransız da doluysa ekran bir müşteri bile getirmez: parası boşa gitmesin (#688).
        public override string WhyNot(string key) => key == "screen" && Useless ? FullAnyway : null;
        bool Useless
        {
            get
            {
                if (G.Phase != Phase.Day || G.Find<NightShift>() is not { } shift) return false;
                // ekran derbinin götürdüğünü geri getirir: derbisiz ve ekransız derbili gece aynıysa boşuna. Kart gelmeden de sorulur.
                var (usual, derby) = shift.Compare(ref City.Data.derby, 0, G.Night);
                return usual.guests > 0 && usual.guests == derby.guests;
            }
        }
        public override int Cooldown => 7;
        public override bool Morning => true;

        CityNights City => G.Find<CityNights>();

        /// Çalışan televizyon varsa maç onda izlenir, gece normaldir. Salon derbide de doluysa sorulacak bir şey yoktur (#1142).
        public override bool CanHappen() => City != null && (Book || !City.HasTv && !Useless) && !Unspoken;
        public override bool Prepare() => CanHappen();

        public override void Shown() => City.Data.derby = G.Night;

        public override int Cost(string key) =>
            key == "screen" ? StaffEventTuning.ByTier(CityTuning.Screen, G.Venue.tier) : 0;

        public override Outcome Choose(string key)
        {
            if (key == "screen") City.Data.screen = G.Night;
            if (key == "book")
            {
                City.Data.book = G.Night;
                G.Add(Stat.Heat, RaceBookPack.MatchHeat, RaceBookPack.Match);
            }
            return Outcome.Done;
        }
    }

    /// 9.2 Bir muhabir mekânı merak eder. Röportaj ertesi sabah gazetede çıkar: birkaç gece çok müşteri gelir, polis de okur.
    public class ReporterEvent : CardEvent
    {
        public override string Id => "9.2";
        public override string Default => "door";
        public override bool MayHappen() => true;
        public override bool CanHappen() => GuestsToday;
        public override StatChange[] Effects(string key) => key switch
        {
            "interview" => new[] { Change(Stat.Heat, CityTuning.InterviewHeat) },
            "door" => new[] { Change(Stat.Reputation, -CityTuning.DoorReputation) },
            _ => None
        };
        public override string Note(string key) => key == "interview"
            ? $"+{Odds(CityTuning.InterviewDemand - 1)} guests, next {CityTuning.InterviewNights} nights" : null;
        public override int MinTier => 2;
        public override int Cooldown => 8;
        public override float Weight => VenueStats.StyleFactor(G);

        public override int Cost(string key) => key == "silence" ? StaffEventTuning.ByTier(CityTuning.Hush, G.Venue.tier) : 0;

        /// Röportajın süresi, müşteri artışı ve ısı etkisi seçmeden önce ve sonuçta açıkça yazsın.
        public override string Fill(string text)
        {
            if (text == Text.Option("interview").result)
                return $"The story runs with your photo. Expect +{Odds(CityTuning.InterviewDemand - 1)} guests for the next {CityTuning.InterviewNights} nights, and the police read it too.";
            return text;
        }

        public override Outcome Choose(string key)
        {
            var press = G.Find<Press>();
            if (key == "interview")
            {
                G.Add(Stat.Heat, CityTuning.InterviewHeat, Text.title);
                press?.Tell(NewsTexts.Interview);
                if (G.Find<CityNights>() is { } city) (city.Data.pressFrom, city.Data.pressUntil) = (G.Night + 1, G.Night + CityTuning.InterviewNights);
            }
            else if (key == "door")
            {
                G.Add(Stat.Reputation, -CityTuning.DoorReputation, Text.title);
                press?.Tell(NewsTexts.NoComment);
            }
            return Outcome.Done;
        }
    }

    /// 9.3 Kara Necmi ücreti karşılığında bir çalışana ders verir: yeteneği bir artar, maaşı da.
    public class LessonEvent : CardEvent
    {
        public override string Id => "9.3";
        public override string Default => "refuse";
        public override int Cooldown => 7;
        public override bool Morning => true; // ders o gece işe yarar

        Staff Staff => G.Find<Staff>();
        /// Kişinin rolüne, yeteneğine ve mekâna göre; en az bir dolar.
        public static int Price(Worker w) => Math.Max(1, (int)Math.Round(Staff.TrainPrice(w) * CityTuning.LessonShare));

        /// Yeteneği en üstte olmayanlar.
        List<Worker> Learners()
        {
            var list = new List<Worker>();
            if (Staff != null)
                foreach (var w in Staff.All)
                    if (w.skill < StaffTuning.MaxLevel) list.Add(w);
            return list;
        }

        public override bool CanHappen() => Learners().Count > 0;
        public override bool Prepare() => CanHappen();
        public override string Fill(string text) => text.Replace("{cost}", Prices);
        const int Step = 1;
        public override string Note(string key)
        {
            if (key == "pay") return "Skill and wage go up for good, no loyalty gain";
            var w = Learners().Find(x => x.id.ToString() == key);
            return w == null ? null : $"Skill {w.skill} to {w.skill + Step}, {Pay(w)}, no loyalty gain";
        }
        string Prices
        {
            get
            {
                int low = int.MaxValue, high = 0;
                foreach (var w in Learners()) (low, high) = (Math.Min(low, Price(w)), Math.Max(high, Price(w)));
                return high == 0 ? "" : low == high ? Lang.Money(low) : $"{Lang.Money(low)} to {Lang.Money(high)}";
            }
        }
        /// İlk düğmede en ucuz ders yazar: parası ona yetmeyen soruyu açamaz. Kişinin bedeli listede, kendi satırında.
        public override int Cost(string key)
        {
            if (key != "pay") return 0;
            int low = int.MaxValue;
            foreach (var w in Learners()) low = Math.Min(low, Price(w));
            return low == int.MaxValue ? 0 : low;
        }
        public override int CostFor(string key, string who) => Learners().Find(w => w.id.ToString() == who) is { } w ? Price(w) : Cost(key);

        /// Dersten sonraki gecelik maaşı Staff bilir: eğitim düğmesi de aynı sayıyı yazar.
        static string Pay(Worker w) => Staff.NextWage(w) is var after && after == w.wage
            ? $"wage stays {Lang.Money(after)}" : $"wage {Lang.Money(w.wage)} to {Lang.Money(after)}";

        /// Kişi seçilmeden önce yeni yeteneği ve yeni maaşı da yazar. Staff penceresindeki eğitim sadakat de verir, ders vermez: farkı burada da görünsün (#646).
        public override List<(string key, string label)> Ask(string key) => key != "pay" ? null :
            Learners().ConvertAll(w => (w.id.ToString(), $"{w.name}, {StaffTuning.Title(w)}"));

        /// key: "refuse" ya da seçilen kişinin numarası.
        public override Outcome Choose(string key)
        {
            var who = Learners().Find(w => w.id.ToString() == key);
            if (who != null) Staff.AddSkill(who, Step);
            return Outcome.Done;
        }
    }

    /// 9.4 Bayram gecesi: müşteri iki kat, personel fazladan bir maaş ister.
    public class HolidayEvent : CardEvent
    {
        public override string Id => "9.4";
        public const string SmallIntro = "It is a small holiday tonight, boss, and more people are out. We ask for a little extra.";
        public override string Intro(int times) => EventCalendar.SmallHoliday(G.Night) ? SmallIntro : base.Intro(times);
        public override string Default => "refuse";
        public override string Note(string key) => (key == "refuse" ? $"Drinks bring {Odds(1 - CityTuning.RefusedDrinks)} less tonight. " : "") + Forecast(ref City.Data.holiday, 0, G.Night, CityTuning.HolidayDemandOn(G.Night));
        public override StatChange[] Effects(string key) => key == "refuse" && Staff != null
            ? new[] { new StatChange { stat = (Stat)(-1), label = "All staff loyalty", amount = -CityTuning.RefusedLoyalty }, Change(Stat.Reputation, -CityTuning.RefusedReputation) } : None;
        public override bool Morning => true;

        CityNights City => G.Find<CityNights>();
        Staff Staff => G.Find<Staff>();

        /// Fazla maaşı isteyen personeldir: çalışan yoksa kart gelmez.
        public override bool Prepare() => City != null && !Unspoken;

        public override void Shown() => City.Data.holiday = G.Night;

        public override int Cost(string key) => key == "pay" ? (int)Math.Round((Staff?.Wages ?? 0) * CityTuning.HolidayShareOn(G.Night)) : 0;

        public override Outcome Choose(string key)
        {
            if (key != "refuse" || Staff == null) return Outcome.Done;
            foreach (var w in Staff.All) Staff.AddLoyalty(w, -CityTuning.RefusedLoyalty);
            City.Data.slow = G.Night;
            G.Add(Stat.Reputation, -CityTuning.RefusedReputation, Text.title);
            return Outcome.Done;
        }
    }

    /// 9.6 Yakına büyük bir otel açılır: turist gönderir, karşılığında pay ister ya da servisi biz koyarız. Oyunda bir kere gelir, seçim kalıcıdır.
    public class HotelEvent : CardEvent
    {
        public override string Id => "9.6";
        public override string Default => "deal";
        public override int MinTier => 3;
        /// 3. mekâna geç varan oyuncu da görsün diye öteki kartlardan ağırdır.
        public override float Weight => 2;
        public override bool Morning => true; // turistler o gece gelir

        CityNights City => G.Find<CityNights>();

        public override bool CanHappen() => City != null && owner.TimesSeen(Id) == 0;
        public override bool Prepare() => City != null;
        /// Düğmede iki yolun da kaç turist getirdiği ve ne aldığı yazar.
        public override string Note(string key)
        {
            bool deal = key == CityNights.Deal;
            float times = deal ? CityTuning.DealTourists : CityTuning.ShuttleTourists;
            string terms = deal ? $"Hotel takes {Percent(CityNights.CutOf)} of tourist losses" : $"{Lang.Money(CityTuning.Shuttle)} a night and {Lang.Money(CityTuning.ShuttleSeat)} for each guest it brings";
            return $"Tourists {More(times)}. {terms}. " + Forecast(ref City.Data.hotel, null, key, CityNights.Demand(G.Venue.tier, times));
        }
        static string Percent(float share) => (int)Math.Round(share * 100) + "%";
        static string More(float times) => "+" + Percent(times - 1);

        public override Outcome Choose(string key)
        {
            City.Data.hotel = key;
            return Outcome.Done;
        }
    }

    /// 9.11 Yüksek bahisli gala (#1282): son 10 gecede sabit gelir, büyük gece düzenler ya da müdavimleri ağırlar.
    public class LateGalaEvent : CardEvent
    {
        const int GalaCost = 2400;

        public override string Id => "9.11";
        public override string Default => "pass";
        public override int MinTier => 3;
        public override float Weight => 0;
        public override bool Morning => true;

        CityNights City => G.Find<CityNights>();
        public override bool Prepare() => City != null;
        public override int Cost(string key) => key == "host" ? GalaCost : 0;

        public override StatChange[] Effects(string key) => key switch
        {
            "host" => new[] { Change(Stat.Reputation, 5), Change(Stat.Trust, 2) },
            "vip" => new[] { Change(Stat.Reputation, 2), Change(Stat.Trust, 1) },
            _ => None
        };

        public override string Note(string key) => key == "host"
            ? Forecast(ref City.Data.gala, 0, G.Night, 1.35f) : null;

        public override Outcome Choose(string key)
        {
            if (key == "host")
            {
                City.Data.gala = G.Night;
                G.Add(Stat.Reputation, 5, Text.title);
                G.Add(Stat.Trust, 2, Text.title);
            }
            else if (key == "vip")
            {
                G.Add(Stat.Reputation, 2, Text.title);
                G.Add(Stat.Trust, 1, Text.title);
            }
            return Outcome.Done;
        }
    }

    /// 9.12 Final spot ışığı (#1282): son 10 gecede basın ilgisi.
    public class FinalSpotlightEvent : CardEvent
    {
        const int PrivacyCost = 1800, SpotlightHeat = 8;

        public override string Id => "9.12";
        public override string Default => "decline";
        public override int MinTier => 3;
        public override float Weight => 0;
        public override bool Morning => true;

        CityNights City => G.Find<CityNights>();
        public override bool Prepare() => City != null;
        public override int Cost(string key) => key == "quiet" ? PrivacyCost : 0;

        public override StatChange[] Effects(string key) => key switch
        {
            "open" => new[] { Change(Stat.Heat, SpotlightHeat), Change(Stat.Reputation, 2) },
            "quiet" => new[] { Change(Stat.Trust, 2) },
            _ => new[] { Change(Stat.Reputation, -1) }
        };

        public override string Note(string key) => key == "open"
            ? Forecast(ref City.Data.spotlight, 0, G.Night, 1.25f) : null;

        public override Outcome Choose(string key)
        {
            if (key == "open")
            {
                City.Data.spotlight = G.Night;
                G.Add(Stat.Heat, SpotlightHeat, Text.title);
                G.Add(Stat.Reputation, 2, Text.title);
            }
            else if (key == "quiet") G.Add(Stat.Trust, 2, Text.title);
            else G.Add(Stat.Reputation, -1, Text.title);
            return Outcome.Done;
        }
    }
}

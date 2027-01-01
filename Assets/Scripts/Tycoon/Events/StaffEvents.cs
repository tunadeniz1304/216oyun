using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Casino.Tycoon
{
    /// Personel olaylarının (OLAYLAR.md 3. grup) bütün sayıları.
    public static class StaffEventTuning
    {
        // hırsızlık: masada duran ve yeni gelmemiş krupiye
        public const int ThiefLoyalty = 2, Settled = 2;
        static readonly float[] Theft = { .45f, .20f, .08f, .02f, 0f };
        public static float TheftChance(int loyalty) => Theft[Mathf.Clamp(loyalty, 1, Theft.Length) - 1];
        public const float TheftFrom = 10, TheftUntil = 60;           // gecenin saniyesi
        public const float LeastShare = .5f, MostShare = 1;           // maaşın payı
        // 3.2 kasadan çekme
        public const int CardGap = 7, RaiseLoyalty = 2;
        /// Öneri (#688): parayı geri almanın bedeli. Polis kaseti izlerken salonu da görür. Komisere ödenen parayla ölçülünce aşağı yukarı geri gelen kadar eder.
        /// 6 iken kart sık geldiği için ısı birikiyordu: borçsuz temkinlinin kumarhane kârı %20'den çok düştü (docs/DENGE.md).
        public const int TapeHeat = 2;
        // 3.3 ortak krupiye: ikisi birlikte bu kadar katını alır
        public const int PartnerTimes = 2;
        /// Öneri (#688): ikisi de kapı dışarı edilince sadakatsiz öbür krupiyeler ders alır; yalnız uyarılan krupiye ise gücenir.
        public const int LessonLoyalty = 1, WarnedLoyalty = -1;
        // 3.4 hırpalayan fedai
        public static readonly int[] Doctor = { 105, 480, 2400 };     // mekâna göre, gecelik kârın ~%12'si (#652, #1162)
        public const int RoughReputation = 4, RoughHeat = 6;
        // 3.5 avans: yedek parça bu kadar gece arızayı azaltır
        public static readonly int[] Parts = { 135, 620, 3100 };      // mekâna göre, gecelik kârın ~%15'i (#652, #1162)
        public const int PartsNights = 7;
        public const float PartsBreakdown = .5f;

        public static int ByTier(int[] prices, int tier) => prices[Mathf.Clamp(tier, 1, prices.Length) - 1];

        /// Bu kadar gece süren şey hangi geceye kadar geçerli? Gece açılan kartta o gece yarımdır, sayılmaz: ertesi geceden başlar.
        public static int Until(Game g, int nights) => g.Night + nights + (g.Phase is Phase.Night or Phase.Closing ? 1 : 0);
    }

    /// Krupiyelerin kasadan çekmesi ve teknisyenin yedek parçası. Kart sınıfları kayda girmediği için gecenin işleri burada durur.
    public class StaffTrouble : GameSystem<StaffTrouble.Save>
    {
        [Serializable] public class Save { public int partsUntil; }

        /// Çalışan bir kamera bu krupiyenin masasını görüyor mu? Bozuk kamera kanıt çekmez.
        public bool Filmed(Worker w) => Zones.Sees(G, w.table);

        /// Bu gece çalacaklar: saniye ve kişi.
        readonly List<(float at, Worker who)> planned = new();
        public int Planned => planned.Count;

        /// Kartı henüz ekrana gelmemiş hırsız. Yoksa null. Parası kart açılınca eksilir.
        public Worker Caught { get; private set; }

        public override int Order => 30;

        public override void Dev(DevMenu m)
        {
            m.Button("Fire a worker, open 8.3", () =>
            {
                if (Staff == null) return;
                Staff.Fire(Staff.ForceHire(Role.Waiter));
                if (!Staff.All.Any(w => w.Role == Role.Dealer && !w.apprentice && w.skill >= RivalNumbers.PoachSkill))
                    Staff.AddSkill(Staff.ForceHire(Role.Dealer), StaffTuning.MaxLevel);
                G.Find<Events>()?.Open("8.3");
            });
            m.Button("A dealer steals, no card", () =>
            {
                var w = Staff?.All.FirstOrDefault(x => x.Role == Role.Dealer && x.table != 0);
                if (G.Phase != Phase.Night || w == null) { Hud.I.Toast("Needs a night and a dealer at a table"); return; }
                Hud.I.Toast($"{Lang.Money(Steal(w, why: Named(w)))} gone, see the report");
            });
        }

        public bool HasParts => G.Night < Data.partsUntil;
        public void GiveParts() => Data.partsUntil = StaffEventTuning.Until(G, StaffEventTuning.PartsNights);

        Staff Staff => G.Find<Staff>();

        public bool CanSteal(Worker w)
        {
            if (w.Role != Role.Dealer || StaffEventTuning.TheftChance(w.loyalty) == 0) return false;
            if (G.Night - w.hired < StaffEventTuning.Settled || w.table == 0) return false;
            var table = G.Venue?.hall.items.Find(i => i.id == w.table);
            return table != null && G.OutOfUse(table) == null;
        }

        /// Kasadan para alır: maaşın bir payı, en çok kasadaki kadar. Alınanı döndürür. why: rapordaki satırın adı.
        public int Steal(Worker w, int times = 1, string why = Missing)
        {
            if (G.Cash <= 0) return 0;
            var share = Mathf.Lerp(StaffEventTuning.LeastShare, StaffEventTuning.MostShare, (float)G.Dice("steal" + w.id).NextDouble());
            int amount = Mathf.Min(Mathf.RoundToInt(w.wage * share) * times, G.Cash);
            G.Add(Stat.Cash, -amount, why);
            return amount;
        }

        /// Çalınan ve polisin geri getirdiği paranın defterdeki adları.
        public const string Missing = "Missing cash", Recovered = "Recovered cash";
        /// Kartsız hırsızlığın rapordaki adı: "Missing cash: Deniz (Blackjack)". Oyuncu kimin hangi masadan çaldığını buradan öğrenir (#645).
        string Named(Worker w) => $"{Missing}: {w.name} ({HouseEdge.Of(G.Venue.hall.items.Find(i => i.id == w.table).type).name})";

        /// Bekleyen hırsızlığın kartı gösterildi ya da artık gösterilemez.
        public void Forget() => Caught = null;

        public override void Mods(ModSheet m)
        {
            if (HasParts) m.Times(Mod.Breakdown, StaffEventTuning.PartsBreakdown, "Spare parts");
        }

        public override void MovedIn() => Data.partsUntil = 0; // parçalar eski mekânın makineleri içindi

        public override void NightStart()
        {
            planned.Clear();
            Forget();
            if (Staff == null) return;
            float left = BackRoom.Has(G, BackRoom.Counter) ? BackRoom.TheftLeft : 1; // para sayma makinesi (#977)
            if (CountRoom.Works) left *= CountRoom.TheftLeft; // sayım odası (#1004)
            foreach (var w in Staff.All)
            {
                if (!CanSteal(w)) continue;
                var dice = G.Dice("theft" + w.id);
                if (dice.NextDouble() >= StaffEventTuning.TheftChance(w.loyalty) * left) continue;
                planned.Add((Mathf.Lerp(StaffEventTuning.TheftFrom, StaffEventTuning.TheftUntil, (float)dice.NextDouble()), w));
            }
        }

        public override void Tick(float dt)
        {
            for (int i = 0; i < planned.Count; i++)
            {
                if (G.Clock < planned[i].at) continue;
                var w = planned[i].who;
                planned.RemoveAt(i--);
                if (Staff.Holds(w) && CanSteal(w)) Theft(w);
            }
        }

        /// Gece içindeki hırsızlık. Yakınlarda sorulmadıysa kart gelir ve para o an, tutarı yazarak eksilir.
        /// Kart gelemiyorsa hemen eksilir, raporda çalanın adı yazar.
        void Theft(Worker w)
        {
            if (Asks(w)) return;
            Steal(w, why: Named(w));
        }

        bool Asks(Worker w)
        {
            var events = G.Find<Events>();
            if (events == null || Caught != null || !events.Rested("3.2", StaffEventTuning.CardGap)) return false;

            Caught = w;
            if (events.Open("3.2")) return true;
            Forget();
            return false;
        }

        public override void NightEnd(NightReport report)
        {
            planned.Clear();
            Forget();
        }
    }

    /// 3.2 Kasa eksik: çalan krupiye kovulur, zam alır, görmezden gelinir ya da polise verilir.
    public class TillEvent : CardEvent
    {
        Worker who;
        int taken;

        public override string Id => "3.2";
        public override string Default => "ignore";
        const int IgnoreLoyalty = -1;
        public override StatChange[] Effects(string key) => key switch
        {
            "raise" => new[] { Loyalty(who, StaffEventTuning.RaiseLoyalty) },
            "ignore" => new[] { Loyalty(who, IgnoreLoyalty) },
            "police" => new[] { Change(Stat.Cash, taken), Change(Stat.Heat, StaffEventTuning.TapeHeat) },
            _ => None
        };
        public override string Note(string key) => key == "raise" ? RaiseEvent.RaiseNote(who.wage) : key == "police" ? Fired(Staff, who) : key == "fire" ? Staff.MatesNote(who) : null;
        /// Ekipten biriyse ötekiler de gider (#941), düğmede yazar.
        internal static string Fired(Staff staff, Worker who) => staff.MatesNote(who) is { } mates ? "Dealer fired, " + mates : "Dealer fired";
        public override float Weight => 0; // yalnız çalınınca ya da F1'den

        Staff Staff => G.Find<Staff>();
        StaffTrouble Trouble => G.Find<StaffTrouble>();

        public override bool Prepare()
        {
            who = null;
            if (Staff == null || Trouble == null) return false;
            if (G.Cash <= 0) // çalınacak para yok
            {
                Trouble.Forget();
                return false;
            }
            if (Trouble.Caught != null)
            {
                who = Trouble.Caught;
                if (Staff.Holds(who)) return true;
                Trouble.Forget(); // sırada beklerken kovuldu: başkası suçlanmasın
                return false;
            }
            foreach (var w in Staff.All)
                if (w.Role == Role.Dealer && (who == null || w.loyalty < who.loyalty)) who = w;
            return who != null;
        }

        /// Para kartla birlikte eksilir: tutarı ilk cümlede yazar.
        public override void Shown()
        {
            Trouble.Forget();
            taken = Trouble.Steal(who);
        }

        public override string Fill(string text) => text.Replace("{name}", who.name).Replace("{cost}", Lang.Money(taken));

        public override string WhyNot(string key) => key == "police" && !Trouble.Filmed(who) ? "" : null;

        public override Outcome Choose(string key)
        {
            if (key == "raise")
            {
                Staff.Raise(who, RaiseEvent.RaiseOf(who.wage));
                Staff.AddLoyalty(who, StaffEventTuning.RaiseLoyalty);
            }
            else if (key == "ignore") Staff.AddLoyalty(who, IgnoreLoyalty);
            else
            {
                if (key == "police")
                {
                    G.Add(Stat.Cash, taken, StaffTrouble.Recovered);
                    G.Add(Stat.Heat, StaffEventTuning.TapeHeat, "Police saw the tape");
                    Staff.Remove(who);
                }
                else Staff.Fire(who);
            }
            return Outcome.Done;
        }
    }

    /// 3.3 Krupiye bir müşteriyle anlaşmış: kasadan iki kat gider.
    public class PartnerEvent : CardEvent
    {
        Worker who;
        Guest friend;
        int taken;

        public override string Id => "3.3";
        public override string Default => "warn";
        public override int MinTier => 2;

        Staff Staff => G.Find<Staff>();
        StaffTrouble Trouble => G.Find<StaffTrouble>();
        NightSim Sim => G.Find<NightShift>()?.Sim;

        bool CanPartner(Worker w) => w.loyalty <= StaffEventTuning.ThiefLoyalty && Trouble.CanSteal(w);

        public override bool MayHappen() => Staff != null && Trouble != null && G.Cash > 0 && Staff.All.Any(CanPartner);
        /// Ortaksız anlaşma olmaz: krupiyenin masasında o an oturan biri de olmalı.
        public override bool CanHappen()
        {
            if (Staff == null || Trouble == null || G.Cash <= 0) return false;
            foreach (var w in Staff.All)
                if (CanPartner(w) && HasGuest(w)) return true;
            return false;
        }

        static bool At(Guest g, Worker w) => w.table != 0 && g.table != null && g.table.id == w.table;
        bool HasGuest(Worker w) => Sim?.Inside.Exists(g => At(g, w)) == true;

        /// Masasında müşteri olanlardan, çalabilecek durumdaki en sadakatsiz krupiye; yoksa (F1) krupiyelerin en sadakatsizi.
        public override bool Prepare()
        {
            who = null;
            friend = null;
            if (Staff == null || Trouble == null || G.Cash <= 0) return false;
            foreach (var w in Staff.All)
            {
                if (w.Role != Role.Dealer || !HasGuest(w)) continue;
                bool can = CanPartner(w), had = who != null && CanPartner(who);
                if (who == null || can && !had || can == had && w.loyalty < who.loyalty) who = w;
            }
            if (who == null) return false;

            // ortağı masasında oturanlardan biri
            var seated = Sim.Inside.FindAll(g => At(g, who));
            friend = seated[G.Dice("partner").Next(seated.Count)];
            return true;
        }

        public override void Shown() => taken = Trouble.Steal(who, StaffEventTuning.PartnerTimes);
        public override string Fill(string text) => text.Replace("{name}", who.name).Replace("{cost}", Lang.Money(taken));

        /// Kovulan krupiyeyi görüp kendine çekidüzen verecek olanlar: çalabilecek kadar sadakatsiz öbür krupiyeler.
        List<Worker> Watching => Staff.All.Where(w => w != who && w.Role == Role.Dealer && w.loyalty <= StaffEventTuning.ThiefLoyalty).ToList();

        public override StatChange[] Effects(string key) =>
            key == "warn" ? new[] { Loyalty(who, StaffEventTuning.WarnedLoyalty) }
            : Watching.Count > 0 ? new[] { new StatChange { stat = (Stat)(-1), label = "Disloyal dealers' loyalty", amount = StaffEventTuning.LessonLoyalty } } : None;
        public override string Note(string key) => key == "both" ? TillEvent.Fired(Staff, who) : "Can do it again";

        /// "warn": krupiye gücenmiş olarak kalır, yine yapabilir.
        public override Outcome Choose(string key)
        {
            if (G.Find<Guests>() is { } guests) guests.Ban(guests.NameOf(friend.no));
            Sim.SendAway(friend);
            if (key == "both")
            {
                foreach (var w in Watching) Staff.AddLoyalty(w, StaffEventTuning.LessonLoyalty);
                Staff.Fire(who);
            }
            else Staff.AddLoyalty(who, StaffEventTuning.WarnedLoyalty);
            return Outcome.Done;
        }
    }

    /// 3.4 Fedai bir müşteriyi hırpalamış.
    public class RoughEvent : CardEvent
    {
        Worker who;

        public override string Id => "3.4";
        public override string Default => "back";
        public override StatChange[] Effects(string key) => key == "back" ? new[]
        {
            Change(Stat.Reputation, -StaffEventTuning.RoughReputation), Change(Stat.Heat, StaffEventTuning.RoughHeat)
        } : None;
        public override int MinTier => 2;

        Staff Staff => G.Find<Staff>();

        public override bool MayHappen() => Staff != null && Staff.FloorGuards > 0;
        public override bool CanHappen() => MayHappen() && GuestsToday;

        /// Salondaki en acemi fedai: kamera masasında oturan kimseyle uğraşmaz (#1168).
        public override bool Prepare()
        {
            who = null;
            if (Staff == null) return false;
            foreach (var w in Staff.All)
                if (w.Role == Role.Guard && !Staff.Watching(w) && (who == null || w.skill < who.skill)) who = w;
            return who != null;
        }

        public override int Cost(string key) =>
            key == "apologise" ? StaffEventTuning.ByTier(StaffEventTuning.Doctor, G.Venue.tier) : 0;

        public override Outcome Choose(string key)
        {
            if (key == "back")
            {
                G.Add(Stat.Reputation, -StaffEventTuning.RoughReputation, "Rough bouncer");
                G.Add(Stat.Heat, StaffEventTuning.RoughHeat, "Rough bouncer");
            }
            else if (key == "fire") Staff.Fire(who);
            return Outcome.Done;
        }
    }

    /// 3.5 Teknisyen yedek parça için avans ister.
    public class PartsEvent : CardEvent
    {
        Worker who;

        public override string Id => "3.5";
        public override string Default => "refuse";
        public override int MinTier => 2;
        public override int Cooldown => 7;

        Staff Staff => G.Find<Staff>();
        StaffTrouble Trouble => G.Find<StaffTrouble>();

        /// Parça takılacak bir oyun makinesi var mı? Krupiyeli masalar makine değildir.
        bool HasMachine => G.Venue?.hall.items.Exists(d => HouseEdge.Of(d.type) != null && !HouseEdge.NeedsDealer(d.type)) == true;

        public override bool CanHappen() => Trouble != null && !Trouble.HasParts && HasMachine && Staff != null && Staff.Has(Role.Technician);

        /// En usta teknisyen.
        public override bool Prepare()
        {
            who = null;
            if (Staff == null || Trouble == null || !HasMachine) return false;
            foreach (var w in Staff.All)
                if (w.Role == Role.Technician && (who == null || w.skill > who.skill)) who = w;
            return who != null;
        }

        public override string SpeakerName => who.name;
        public override Look MakeFace() => who.MakeLook();
        /// Ne işe yaradığı ve ne kadar sürdüğü düğmede yazsın.
        public override string Fill(string text) => text.Replace("{name}", who.name);
        public override string Note(string key) => key == "give"
            ? $"{Odds(1 - StaffEventTuning.PartsBreakdown)} fewer breakdowns for {StaffEventTuning.PartsNights} nights" : null;

        public override int Cost(string key) =>
            key == "give" ? StaffEventTuning.ByTier(StaffEventTuning.Parts, G.Venue.tier) : 0;

        public override Outcome Choose(string key)
        {
            if (key == "give") Trouble.GiveParts();
            return Outcome.Done;
        }
    }
}

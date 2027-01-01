using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Casino.Tycoon
{
    /// Hileci ve sivil polisin bütün sayıları. Gelme payları müşteri tablosundadır (NightNumbers).
    public static class HiddenNumbers
    {
        /// Güven 50'de hileci çarpanı 1; güven düştükçe artar (KARARLAR 29). Sınırlar öneri.
        public const float TrustMiddle = 50, PullLeast = .3f, PullMost = 2;
        /// Kapıdaki her görevli, yetenek puanı başına bu şansla çevirir. Öneri.
        public const float TurnAway = .12f;
        /// Hileci her elde bahsinin bu katını kasadan fazladan alır. Öneri: hileci başına $80-300, gece gelirinin %5-12'si
        /// kalsın diye ölçülüp ayarlandı.
        public const float StealPerBet = .12f;
        /// İlk elden kaç saniye sonra işaretlenir: kamera oynadığı masayı görüyorsa kesin, kapı görevlisi yetenek puanı başına şansla. Öneri.
        public const float CameraSeconds = 5, DoormanSeconds = 10, DoormanSpots = .15f;
        /// Salona yerleşen sivil polisi en iyi kapı görevlisi, yetenek puanı başına bu şansla tanır (5.2). Öneri.
        public const float DoormanKnowsCop = .2f, KnowCap = .7f;
        public static float KnowChance(float skill) => Mathf.Min(KnowCap, DoormanKnowsCop * skill);
        /// Sivil polis, sarhoş ve kavga ara vermeden bu kadar bakımsız kalırsa görür. Simgeler 18-20 saniye durur: oyuncunun görüp
        /// yetişecek vakti olsun, beklemenin de bedeli kalsın (#602). Öneri.
        public const float SeeSeconds = 12;
        public const int SeenHeat = 15;
        /// Yanlış kişiyi çıkarmanın bedeli. Öneri.
        public const int WrongTrust = 2, WrongReputation = 1;
        /// 4.1: bakılacak süre, olay sürerken müşterinin en az kalacağı süre ve fedaisiz yakalamanın kavga şansı (OLAYLAR 1.2). Öneri.
        public const float CatchSeconds = 15, CatchStay = 30, FightChance = .25f;
        /// Fedainin yakalayışına inen kameranın iki inişi arasında en az bu kadar gece boş geçer (#929). Öneri.
        public const int LookGap = 2;
        /// Fedai bundan uzaktaki hileciyi tutamaz, o kendi çıkar (masadan yeni kalkmış olabilir), metre.
        public const float Grab = 3;
    }

    /// İçeride gizlenen iki tip (#334): masadan çalan hileci ve kavgayı görünce ısıyı artıran sivil polis.
    /// Hesaba karışmaz, yalnız onun olaylarını dinler. 1. mekânda ikisi de gelmez.
    public class HiddenGuests : GameSystem<HiddenGuests.Save>
    {
        [Serializable] public class Save
        {
            /// Kameranın fedaiye en son indiği gece, 0: hiç inmedi.
            public int look;
        }

        const string Wrong = "Threw out the wrong guest", Seen = "Undercover officer";

        readonly Dictionary<Guest, int> stolen = new();
        /// İlk elini oynayan hileci: ne zaman işaretleneceği. -1: kimse fark etmeyecek.
        readonly Dictionary<Guest, float> spotAt = new();
        readonly List<Guest> flagged = new();
        /// Yakalananlar: bir daha çalmaz, işaretlenmez.
        readonly HashSet<Guest> caught = new();
        /// Kapı görevlisinin baktığı ve tanıdığı sivil polisler: her birine bir kere bakılır.
        readonly HashSet<Guest> looked = new();
        readonly List<Guest> known = new();
        /// Kapıda çevrilen: kapıdan girince kapıcı onu durdurur.
        readonly List<(Worker doorman, Agent guest)> turned = new();
        float trouble; bool seen, testDoor; int total;

        /// NightShift (0) ve NightFloor'dan (10) sonra bağlanır: beden hazır olur.
        public override int Order => 15;
        NightSim Sim => G.Find<NightShift>()?.Sim;

        /// Bu gece çaldığı; geri alınınca 0.
        public int StolenBy(Guest g) => stolen.TryGetValue(g, out var n) ? n : 0;
        /// İşaretli, henüz bakılmamış hileciler.
        public IReadOnlyList<Guest> Flagged => flagged;
        /// İçerideki sivil polis, yoksa null.
        public Guest Cop => Sim?.Inside.Find(g => g.kind == GuestType.Undercover);
        /// Kapı görevlisinin tanıdığı polisler; gitmiş olanlar da durur.
        public IReadOnlyList<Guest> Known => known;
        /// Oyuncu bunun polis olduğunu biliyor mu? Kapı görevlisi tanıdı ya da üstünde rozet duruyor.
        public bool Recognised(Guest g) => g.kind == GuestType.Undercover &&
            (known.Contains(g) || G.Find<Events>()?.Lives.Any(l => l.what.Id == "5.2" && l.guest == g) == true);
        /// Polis olayı gördü.
        public event Action<Guest> Saw;

        /// Olay işaretliyi üstlendi; aynı kişi ikinci kez işaretlenmez.
        public void Handled(Guest g)
        {
            flagged.Remove(g);
            spotAt[g] = -1;
        }

        public override void Mods(ModSheet m) => m.Times(Tycoon.Guests.PullOf(GuestType.Cheat),
            Mathf.Clamp(2 - G.Get(Stat.Trust) / HiddenNumbers.TrustMiddle, HiddenNumbers.PullLeast, HiddenNumbers.PullMost), "Trust");

        // ---------- gece ----------
        public override void NightStart()
        {
            Clear();
            if (Sim is not { } sim) return;
            sim.Arrived += g => Arrived(sim, g);
            sim.Played += (g, _, _) => Played(sim, g);
            sim.Left += g => flagged.Remove(g);
        }

        public override void NightEnd(NightReport report)
        {
            flagged.Clear();
            turned.Clear();
        }

        void Clear()
        {
            stolen.Clear();
            spotAt.Clear();
            flagged.Clear();
            caught.Clear();
            looked.Clear();
            known.Clear();
            turned.Clear();
            testDoor = false;
            trouble = 0;
            seen = false;
            total = 0;
        }

        IEnumerable<Worker> Doormen => G.Find<Staff>()?.All.Where(w => w.Role == Role.Doorman) ?? Enumerable.Empty<Worker>();

        void Arrived(NightSim sim, Guest g)
        {
            bool test = testDoor && Doormen.Any();
            if (test) (g.kind, testDoor) = (GuestType.Cheat, false);
            if (g.kind is not (GuestType.Cheat or GuestType.Undercover)) return;
            var dice = G.Dice("door " + g.no);
            foreach (var w in Doormen)
            {
                if (dice.NextDouble() >= HiddenNumbers.TurnAway * w.skill * Staff.Pace(w) && !test) continue;
                var body = G.Find<NightFloor>()?.BodyOf(g);
                sim.SendAway(g);
                if (body) turned.Add((w, body));
                return;
            }
        }

        /// Çevrilen kapıdan girince (ya da kuyruktan dönerken) kapıcı onu durdurur, simgesi o an çıkar.
        void TurnBack()
        {
            for (int i = turned.Count - 1; i >= 0; i--)
            {
                var (doorman, guest) = turned[i];
                if (guest && guest.StateName == "Enter") continue;
                turned.RemoveAt(i);
                if (!guest) continue;
                StaffFloor.TurnAway(doorman, guest);
                if (StoryUI.I) StoryUI.I.Bubble(guest.transform, 1.62f, Ico.Door, 2.4f);
            }
        }

        void Played(NightSim sim, Guest g)
        {
            if (g.kind != GuestType.Cheat || caught.Contains(g)) return;

            int take = Mathf.Min(Mathf.RoundToInt(g.bet * HiddenNumbers.StealPerBet), Mathf.Max(0, G.Cash));
            if (take > 0)
            {
                G.Add(Stat.Cash, -take, EventTexts.Get("4.1").title);
                g.wallet += take;
                stolen[g] = StolenBy(g) + take;
                total += take;
            }
            if (!spotAt.ContainsKey(g)) spotAt[g] = SpotAt(sim, g);
        }

        float DoorSkill => Doormen.Select(w => w.skill * Staff.Pace(w)).DefaultIfEmpty().Max();

        float SpotAt(NightSim sim, Guest g)
        {
            if (Zones.Sees(G, g.table?.id ?? 0)) return sim.Time + HiddenNumbers.CameraSeconds / Zones.Power(G);
            float best = DoorSkill;
            return G.Dice("spot " + g.no).NextDouble() < HiddenNumbers.DoormanSpots * best ? sim.Time + HiddenNumbers.DoormanSeconds : -1;
        }

        public override void Tick(float dt)
        {
            // atlanan gecede bakacak kimse yok: işaret de görme de olmaz
            if (G.Skipping || Sim is not { } sim) return;
            TurnBack();
            Flag(sim);
            Recognise(sim);
            Watch(sim, dt);
        }

        void Recognise(NightSim sim)
        {
            foreach (var g in sim.Inside)
            {
                if (g.kind != GuestType.Undercover || sim.Time - g.arrive < NightNumbers.WalkTime || !looked.Add(g)) continue;
                float best = DoorSkill;
                if (G.Dice("know " + g.no).NextDouble() < HiddenNumbers.KnowChance(best)) known.Add(g);
            }
        }

        readonly List<Guest> spotScratch = new();
        void Flag(NightSim sim)
        {
            if (spotAt.Count == 0) return;
            spotScratch.Clear();
            foreach (var kv in spotAt)
                if (kv.Value >= 0 && sim.Time >= kv.Value)
                    spotScratch.Add(kv.Key);
            foreach (var g in spotScratch)
            {
                spotAt[g] = -1;
                if (g.why == Leave.None && !caught.Contains(g)) flagged.Add(g);
            }
        }

        void Watch(NightSim sim, float dt)
        {
            if (seen) return;
            // kapıdan yeni giren polis daha salonu görmüyor
            Guest cop = null;
            foreach (var g in sim.Inside)
                if (g.kind == GuestType.Undercover && sim.Time - g.arrive >= NightNumbers.WalkTime) { cop = g; break; }
            if (cop == null)
            {
                trouble = 0;
                return;
            }
            // yardım yoldaysa süre durur, ortalık yatışınca baştan başlar
            var ev = G.Find<Events>();
            int openCount = 0;
            bool allHelper = true;
            if (ev != null)
            {
                foreach (var l in ev.Lives)
                {
                    if (l.what.Id is "1.1" or "1.2" && l.guest != cop)
                    {
                        openCount++;
                        if (!l.helper) allHelper = false;
                    }
                }
            }
            if (openCount == 0) trouble = 0;
            if (openCount == 0 || allHelper) return;
            if ((trouble += dt) < HiddenNumbers.SeeSeconds) return;

            seen = true;
            G.Add(Stat.Heat, HiddenNumbers.SeenHeat, Seen);
            Saw?.Invoke(cop);
            if (Hud.I) Hud.I.Toast(EventTexts.Get("5.2").missed);
            sim.SendAway(cop);
        }

        // ---------- yakalama ----------
        /// Çaldığından cebinde kalanı geri alır, dışarı atmaz; masada harcadığı geri gelmez (#1234). Yakalanan bir daha çalmaz.
        public void Catch(Guest g)
        {
            int back = Mathf.Min(StolenBy(g), Mathf.Max(0, g.wallet - 1)); // cebinde en az 1 kalsın: hesap sıfır bahis oynamasın
            flagged.Remove(g);
            caught.Add(g);
            stolen.Remove(g);
            if (back == 0) return;
            G.Add(Stat.Cash, back, EventTexts.Get("4.1").title);
            total -= back;
            g.wallet -= back;
        }

        /// Bu gece kamera fedainin yakalayışına inebilir mi? Gecede en çok bir kez, iki inişin arası da açıktır.
        /// Kavga sürerken ya da balinanın çekiminin olduğu gecede inmez.
        public bool MayLook => Settings.CloseUps && !G.Skipping && (Data.look == 0 || G.Night > Data.look + HiddenNumbers.LookGap)
            && G.Find<Whales>()?.Looked != true && G.Find<Events>()?.Lives.Any(l => l.what.Id == "1.2") != true;

        /// Fedai şu an bu hileciye mi yürüyor?
        internal bool Awaits(Agent a)
        {
            if (!a) return false;
            var ev = G.Find<Events>();
            if (ev == null) return false;
            foreach (var l in ev.Lives)
                if (l.helper && l.agent == a && l.what is CheatEvent) return true;
            return false;
        }

        /// Fedai yakaladığını kapıya götürür; arada bir kamera da iner. seat: hilecinin kalktığı yer.
        public void TakeOut(Agent cheat, Agent guard, Seat seat)
        {
            if (!cheat || !guard || (cheat.Pos2 - guard.Pos2).magnitude > HiddenNumbers.Grab) return;
            StaffFloor.Escort(guard, cheat);
            if (!guard.Escorting) return;
            DroppedChips.Drop(cheat.transform.position + cheat.transform.forward * .2f + cheat.transform.right * .35f);
            if (seat?.item && MayLook && TableLook.Go(seat, cheat, guard)) Data.look = G.Night;
        }

        /// Müşteriyi kapı dışarı eder. true: hileciymiş. Tanınan polis yanlış kişi değildir, bedelsiz uğurlanır (#602); tanınmayanınki kendini ele vermesin diye öbürleriyle aynı.
        public bool ThrowOut(Guest g)
        {
            if (Sim is not { } sim || g.why != Leave.None) return false;
            bool cheat = g.kind == GuestType.Cheat;
            if (cheat) Catch(g);
            else if (!Recognised(g))
            {
                G.Add(Stat.Trust, -HiddenNumbers.WrongTrust, Wrong);
                G.Add(Stat.Reputation, -HiddenNumbers.WrongReputation, Wrong);
            }
            sim.SendAway(g);
            return cheat;
        }

        // ---------- deneme ----------
        /// Sıradaki müşteri hileci gelir ve kapıcı onu kesin çevirir. Kapıcı yoksa bir şey olmaz.
        public void TurnNextAway() => testDoor = true;

        public override void Dev(DevMenu m)
        {
            void Make(GuestType kind)
            {
                var g = Sim?.Inside.Find(x => x.table != null && !x.vip && x.kind is not (GuestType.Cheat or GuestType.Undercover));
                if (g != null) g.kind = kind;
            }
            int Inside(GuestType kind) => Sim?.Inside.Count(g => g.kind == kind) ?? 0;

            m.Row("Cheats inside", () => Inside(GuestType.Cheat).ToString());
            m.Row("Cops inside", () => Inside(GuestType.Undercover).ToString());
            m.Row("Stolen tonight", () => Lang.Money(total));
            m.Button("Make a guest a cheat", () => Make(GuestType.Cheat));
            m.Button("Make a guest a cop", () => Make(GuestType.Undercover));
            m.Button("Turn the next guest away", TurnNextAway);
            m.Row("Next throw", () => Agent.NextThrow.ToString());
            m.Button("A bouncer catches a cheat", () =>
            {
                Data.look = 0; // arka arkaya denenebilsin
                if (G.Find<Staff>() is { } staff && !staff.OnFloor(Role.Guard)) staff.ForceHire(Role.Guard); // tek düğmeyle denensin
                G.Find<Events>()?.Start("4.1");
            });
        }
    }
}

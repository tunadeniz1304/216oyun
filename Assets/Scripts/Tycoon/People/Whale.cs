using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

namespace Casino.Tycoon
{
    /// Balinanın bütün sayıları. Cebi ve katlandığı kasa payı müşteri tablosundadır (NightNumbers). Hepsi öneri, denge işi (#391) burayı ayarlar.
    public static class WhaleNumbers
    {
        public const int Tier = 3, Reputation = 5;
        /// Bir gecede gelme şansı: güven "Low"dan çıkınca ilki, 100'de ikincisi.
        public const float ChanceLeast = .3f, ChanceMost = .65f;
        /// 2. mekâna yalnız tünelden ve bu kadar seyrek gelir (#1164).
        public const int ClubTier = 2;
        public const float ClubShare = .35f;
        /// Gecenin bu saniyeleri arasında gelir. Masada yer yoksa Latest'e kadar bekler, sonra o gece gelmez.
        public const float From = 8, Until = 40, Latest = 50;
        /// Tablodaki parası mahallenin zenginliğiyle çarpılınca bunun kadarı kalır.
        public const float Pocket = .5f;
        /// Keyfi en az bu olan memnun gider (kartında "Happy").
        public const float PleasedMood = 60;
        /// Kaybettiği her elden sonra bahsini bu kadar katlar, en çok RaiseMost katına. Kazanınca ilk bahsine döner.
        public const float Raise = 1.2f, RaiseMost = 2;
        /// Erken kalkan bu saatte gider (dakika, gün başından).
        public const int LeavesAt = 23 * 60 + 50;
        /// Erken kalkan gecenin en geç bu saniyesinde gelir: yoksa oynayacak vakti kalmaz.
        public const float EarlyUntil = 12;
    }

    /// Balinanın huyu (#834): yalnız rulet oynar, kaybettikçe bahsi büyütür, gece yarısından önce kalkar. Her balinada biri vardır.
    public enum Quirk { None, Roulette, Raises, Early }

    /// Balina (#339): kumarhanenin tek gecede kasayı sallayan müşterisi. Güven düşükse gelmez, yalnız payı düşük bir VIP masasında oynar.
    /// Kasa kazancını ödeyemezse 6.4 kartı sorulur. Kaydı yoktur: gece baştan oynanınca aynı balina yine gelir.
    public class Whales : GameSystem
    {
        /// Raporda itibar satırının nedeni.
        public const string Pleased = "Happy whale";
        /// Kasadan ayrıca ödenen kazancının satırı (6.4).
        public const string Paid = "Whale";
        public const string EmptySafe = "Boss, the whale just won {cost}, and we do not have the cash.";

        /// NightFloor'dan (10) sonra: içeri girince bedeni hazırdır.
        public override int Order => 15;

        NightSim Sim => G.Phase == Phase.Night ? G.Find<NightShift>()?.Sim : null;

        /// İçerideki balina, yoksa null.
        public Guest Here { get; private set; }
        /// Kaçıncı saniyede gelecek? -1: bu gece gelmeyecek ya da geldi.
        float due = -1;
        internal float ComingIn => due < 0 || Sim == null ? float.PositiveInfinity : due - Sim.Time;

        /// Bu masada oynar mı? Kasanın gerçek payına değil, kendi hissettiğine bakar (#641).
        public static bool Likes(GameTable t, Guest g = null) => t.vip && !NightNumbers.Of(GuestType.Whale).Minds(t.Felt) && (g?.nature?.quirk != Quirk.Roulette || t.type == "roulette");

        // ---------- huy ----------
        public static string Say(Quirk q) => q switch { Quirk.Roulette => "Plays only roulette", Quirk.Raises => "Bets more after losses", Quirk.Early => "Leaves before midnight", _ => "" };
        /// Bu balinada olabilecek huylar: rulet masası yoksa ya da geç geldiyse öbürlerinden biri.
        IEnumerable<Quirk> Possible(NightSim sim)
        {
            if (sim.Plan.tables.Any(t => t.type == "roulette" && Likes(t) && t.HasSeat)) yield return Quirk.Roulette;
            yield return Quirk.Raises;
            if (sim.Time <= WhaleNumbers.EarlyUntil + 1) yield return Quirk.Early;
        }
        Quirk planned; // bu gece gelecek balinanın huyu
        int firstBet;
        void Raise(Guest g, int gain)
        {
            if (g != Here || g.nature?.quirk != Quirk.Raises || gain == 0) return;
            g.bet = gain < 0 ? firstBet : Mathf.Min(Mathf.CeilToInt(g.bet * WhaleNumbers.Raise), Mathf.RoundToInt(firstBet * WhaleNumbers.RaiseMost));
        }

        /// Bu gece gelme şansı. Masası olmayan mekâna şansı tutsa da gelmez.
        public float Chance => !Comes || G.Trust == TrustLevel.Low ? 0
            : (G.Venue.tier == WhaleNumbers.Tier ? 1 : WhaleNumbers.ClubShare) * Mathf.Min(.9f, Mathf.Lerp(WhaleNumbers.ChanceLeast, WhaleNumbers.ChanceMost, Mathf.InverseLerp(Tuning.TrustLow, 100, G.Get(Stat.Trust))) * VenueStats.StyleFactor(G));

        /// Bu mekâna balina gelir mi? Kumarhaneye hep, kulübe yalnız arka kapısı varsa (#1164).
        public bool Comes => G.Venue?.tier == WhaleNumbers.Tier || G.Venue?.tier == WhaleNumbers.ClubTier && BackDoor;

        /// Bu gece balina gelecek mi? Gündüz de aynı gece zarına bakar: aynı tohum aynı sonucu verir.
        public bool ComingTonight => G.Venue?.tier == WhaleNumbers.Tier && G.Dice("whale").NextDouble() < Chance;
        /// Telefonun sabah haberi için: gece planlanan geliş henüz gelmediyse ya da gündüz sırada.
        public bool BookedTonight => G.Phase == Phase.Night ? due >= 0 && !float.IsPositiveInfinity(ComingIn) : ComingTonight;
        /// Şu anki düzende balinanın beğenip oturabileceği açık bir VIP masa var mı?
        public bool HasFairTable => G.Find<NightShift>()?.Plan().tables.Exists(t => t.open && t.HasSeat && Likes(t)) ?? false;

        // ---------- arka kapı (#933) ----------
        /// Balina tünelden mi gelir? Gizli giriş, müdür odası ve tutulmuş müdür ister; biri yoksa ön kapı ve gazete kuralı işler.
        public bool BackDoor => G.Venue?.tier >= WhaleNumbers.ClubTier && !G.OnBoat && Works(RoomKind.SecretEntrance) && Works(RoomKind.Office) && G.Find<Staff>()?.Has(Role.Manager) == true;
        static bool Works(RoomKind room) => Rooms.Ready(room) && !Building.IsFlooded(room);
        readonly HashSet<Guest> unseen = new(); // bu gece tünelden gelenler
        bool byTunnel; // şu an giren tünelden geliyor
        /// Bu balina tünelden mi geldi? Gazete onu görmez.
        public bool Discreet(Guest g) => g.kind == GuestType.Whale && (unseen.Contains(g) || byTunnel);
        public bool CameUnseen => unseen.Count > 0;
        internal readonly WhaleWelcome Welcome = new();
        bool called; // müdür bu balina için kalktı

        // ---------- gece ----------
        Guest hosted; // hedefe sayılmış balina
        Agent winner; // büyük kazancı masada yeni göründü: kamera inecek
        /// Kamera bu gece masaya indi mi? Gecede en çok bir kez iner (#832).
        public bool Looked { get; private set; }

        public override void NightStart()
        {
            Here = hosted = null;
            unseen.Clear();
            Welcome.End();
            called = false;
            (winner, Looked) = (null, false);
            var dice = G.Dice("whale");
            due = dice.NextDouble() < Chance ? Mathf.Lerp(WhaleNumbers.From, WhaleNumbers.Until, (float)dice.NextDouble()) : -1;
            planned = (Quirk)(1 + G.Dice("whale quirk").Next(3));
            if (due >= 0 && planned == Quirk.Early) due = Mathf.Lerp(WhaleNumbers.From, WhaleNumbers.EarlyUntil, Mathf.InverseLerp(WhaleNumbers.From, WhaleNumbers.Until, due));
            if (due >= 0 && BackDoor) due = Mathf.Max(1, due - WhaleWelcome.LongerFor(planned));
            if (Sim is not { } sim) return;
            sim.Played += (g, _, _) =>
            {
                if (g != Here || g == hosted) return;
                hosted = g;
                if (G.Venue.tier != WhaleNumbers.Tier) return; // balina hedefleri kumarhanenindir
                if (G.Find<Goals>()?.HostWhale() != true || G.Skipping || Discreet(g)) return;
                if (G.Find<NightFloor>()?.BodyOf(g) is { } body) PressPhoto.Take(NewsTexts.Whale, body.transform.position, 2.4f); // yarının gazetesine
            };
            if (G.Find<NightFloor>() is { } floor) floor.Cheer.Started += a => { if (Here != null && floor.BodyOf(Here) == a) winner = a; }; // top düştü, kart açıldı
            sim.Seated += g => { if (g == Here) firstBet = g.bet; };
            sim.Played += (g, _, gain) => Raise(g, gain);
            sim.Left += Left;
            sim.Owe = Owe;
        }

        /// Bu kişi balina mı ve büyük kazancında yakın çekim başlayacak mı? (#1280)
        public bool WillLook(Agent a) => a != null && Here != null && !Looked && Settings.CloseUps && TableLook.CanGo && G.Find<NightFloor>()?.BodyOf(Here) == a;

        bool HasLikedSeat(IReadOnlyList<TableSlot> tables)
        {
            for (int i = 0; i < tables.Count; i++)
                if (Likes(tables[i]) && tables[i].HasSeat) return true;
            return false;
        }

        public override void Tick(float dt)
        {
            if (winner) { if (!Looked && Settings.CloseUps) Looked = TableLook.Go(winner); winner = null; }
            if (Here is { nature: { quirk: Quirk.Early } } early && G.Minutes >= WhaleNumbers.LeavesAt && !Sim.Kept(early)) Sim.SendAway(early, Leave.Done);
            Welcome.Tick(dt);
            if (!called && ComingIn < WhaleWelcome.Lead && !G.Skipping && BackDoor && HasLikedSeat(Sim.Plan.tables)) { called = true; Welcome.Call(); }
            if (due < 0 || Sim is not { } sim || sim.Time < due) return;
            if (sim.Time > WhaleNumbers.Latest) due = -1;
            else if (HasLikedSeat(sim.Plan.tables)) Enter();
        }

        /// Balina kapıdan girer. İçeride biri varken ikincisi gelmez.
        public Guest Enter()
        {
            if (Sim is not { } sim || Here != null) return null;
            due = -1;
            byTunnel = BackDoor;
            Here = sim.Bring(GuestType.Whale, 1, true).FirstOrDefault();
            if (byTunnel && Here != null) unseen.Add(Here);
            byTunnel = called = false;
            if (Here != null)
            {
                var quirks = Possible(sim).ToList();
                Here.nature.quirk = quirks.Contains(planned) ? planned : quirks[G.Night % quirks.Count];
            }
            if (Here == null) return null;
            bool unseenOne = Discreet(Here);
            if (unseenOne) Here.walk = WhaleWelcome.LongerFor(Here.nature.quirk);
            Tell(unseenOne ? "A whale comes up the tunnel. The press missed it." : "A whale walks in.", true, Ico.Coin);
            if (unseenOne && !G.Skipping && G.Find<NightFloor>()?.BodyOf(Here) is { } body)
            {
                body.hurry = WhaleWelcome.PaceOf(Here);
                Welcome.Call();
                Welcome.Meet(Here, body);
            }
            return Here;
        }

        public override void NightEnd(NightReport report) => Welcome.End();
        public override void MovedIn() => Welcome.End();

        /// Kasa kazancına yetmedi: oyuncuya sorulur, cevaba kadar masada bekler.
        bool Owe(Guest g, int amount)
        {
            if (g != Here || G.Find<Events>()?.Find("6.4") is not EmptySafeEvent card || !card.Ask(g, amount)) return false;
            Sim.Keep(g, 1);
            if (G.Find<NightFloor>()?.BodyOf(g) is { } body) body.React(true);
            return true;
        }

        void Left(Guest g)
        {
            if (g != Here) return;
            bool pleased = g.hands > 0 && g.mood >= WhaleNumbers.PleasedMood && g.why is Leave.Done or Leave.Closing;
            if (g.hands > 0) Tell(pleased ? "The whale leaves happy." : "The whale leaves unhappy.", pleased);
            Here = null;

            if (g.Net > 0) G.Core.today.notes.Add($"The whale walked out with {Lang.Money(g.Net)} of your money.");
            else if (g.Net < 0) G.Core.today.good.Add($"The whale left {Lang.Money(-g.Net)} at your tables.");
            if (!pleased) return;
            G.Add(Stat.Reputation, WhaleNumbers.Reputation, Pleased);
            G.Find<Goals>()?.Reach(Goals.FirstWhale);
        }

        void Tell(string text, bool good, Ico? icon = null)
        {
            if (G.Skipping) return;
            if (Hud.I) Hud.I.Toast(text, good);
            if (icon is not { } ico || !StoryUI.I || G.Find<NightFloor>()?.BodyOf(Here) is not { } body) return;
            StoryUI.I.Bubble(body.transform, 1.62f, ico, 4);
            Sfx.Play("vip");
        }

        // ---------- ekran ve deneme ----------
        public override void Dev(DevMenu m)
        {
            if (!(G.Venue?.tier >= WhaleNumbers.ClubTier)) return;
            m.Row("Whale", () =>
                Here != null ? $"Inside, {GuestPanel.Winnings(Here.Net)}"
                : G.Phase == Phase.Night && due >= 0 ? $"Comes in {Mathf.Max(0, due - Sim.Time):0} s"
                : !Comes ? "Needs the back way"
                : G.Trust == TrustLevel.Low ? "Guests do not trust you"
                : G.Phase == Phase.Day ? $"{Chance * 100:0}% tonight" : "Not tonight");
            m.Row("Whale's way in", () => BackDoor ? "Tunnel" : "Front door", ("Open the back way", () =>
            {
                if (G.Phase != Phase.Day) { Hud.I.Toast("Only by day"); return; }
                G.Find<Rooms>().OpenFree(RoomKind.SecretEntrance);
                G.Find<Rooms>().OpenOffice();
                if (!G.Find<Staff>().Has(Role.Manager)) G.Find<Staff>().ForceHire(Role.Manager);
            }));
            m.Button("A whale walks in", () =>
            {
                if (Sim is { } sim && !sim.Plan.tables.Any(t => Likes(t) && t.HasSeat) && Hud.I) Hud.I.Toast("No VIP table with a low house edge");
                else Enter();
            });
            m.Row("Whale habit", () => Here != null ? Say(Here.nature.quirk) : "-", ("Next", () => { if (Here != null) Here.nature.quirk = (Quirk)((int)Here.nature.quirk % 3 + 1); }));
            m.Button("The whale wins big", () =>
            {
                var floor = G.Find<NightFloor>();
                if (Here != null && floor?.BodyOf(Here) is { Using: true } a && a.seat.spec.kind is SeatKind.Table or SeatKind.Slot) { floor.Cheer.React(a, a.seat.item, G.Clock); TableLook.Go(a); }
                else if (Hud.I) Hud.I.Toast("No whale at a table");
            });
        }
    }
}

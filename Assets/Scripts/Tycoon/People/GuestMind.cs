using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Random = System.Random;

namespace Casino.Tycoon
{
    /// Müşterinin keyfini oynatan tek neden. points: keyfe etkisi (0-100 üstünden), complaint: kapıdan çıkarken söylediği, şikâyet değilse null.
    public readonly struct GuestReason
    {
        public readonly string text, complaint;
        public readonly float points;
        public GuestReason(string text, float points, string complaint = null) => (this.text, this.points, this.complaint) = (text, points, complaint);
    }

    /// Müşteri neden mutlu ya da mutsuz? NightSim'in keyif hesabını okur, kendisi hiçbir şeyi değiştirmez.
    public static class GuestMind
    {
        /// Bu kadardan küçük etki yazılmaz; şikâyet için de en az bu kadar keyif kaçmalı.
        public const float Least = 2;
        /// Panelde "Happy" yazan müşteri (GuestPanel.MoodWord) şikâyet etmez.
        public const float Happy = 60;
        const string PayComplaint = "The cash desk line is too long";

        /// En etkilisi başta. Keyfi kaçmış müşteride önce kaçıranlar gelir. comfort: gecenin konforu (NightPlan.FeltComfort).
        public static List<GuestReason> Of(Guest g, float comfort)
        {
            var all = new List<GuestReason>();
            void Add(string good, string bad, float points, string complaint = null)
            {
                if (points >= Least && good != null) all.Add(new GuestReason(good, points));
                else if (points <= -Least) all.Add(new GuestReason(bad, points, complaint));
            }

            if (g.why == Leave.NotPaid) all.Add(new GuestReason("You did not pay their win", NightNumbers.MoodNotPaid - NightNumbers.MoodStart, "You did not pay my win"));
            else if (g.why == Leave.NoSeat) all.Add(new GuestReason("No free seat", NightNumbers.MoodNoSeat - NightNumbers.MoodStart, "I found no free seat"));

            float room = comfort * NightNumbers.ComfortPerPoint;
            float table = (g.table?.near ?? 0) + (Loves(g) ? NightNumbers.LikedMood : 0) + g.decorMood + g.air;
            Add("Fair house edge", "House edge feels high", g.edgeMood, "The house edge is too high");
            Add("Paid quickly at the cash desk", null, g.paid);
            if (g.lineShare >= PayLine.Annoying) all.Add(new GuestReason(PayLine.Why, 0, PayComplaint));
            Add("Comfortable room", "Uncomfortable room", room, "This room is not comfortable");
            Add("Cool air or a sofa nearby", null, g.table?.near ?? 0);
            if (Loves(g)) Add("Loves this game", null, NightNumbers.LikedMood);
            Add(ItemStats.Enjoyed(g.decor), null, g.decorMood);
            Add(Terrace.Reason, null, g.air);

            // Hesabın açıklamadığı düşüş (çıkarken ödemeden kazandığı sayılmaz) yalnız kavgadan gelir (HallEvents). Keyif iki değerin arasında gezer, küçüğünün de altındaysa kavgadır.
            float calm = NightNumbers.MoodStart + room, least = Math.Min(calm, calm + g.edgeMood + table);
            if (all.All(r => r.points > NightNumbers.MoodNoSeat - NightNumbers.MoodStart)) Add(null, "Upset by a fight", Math.Min(0, g.mood - g.paid - least), "A fight spoiled my night");

            bool sad = g.mood < Happy;
            all = all.OrderBy(r => sad && r.points > 0).ThenByDescending(r => Math.Abs(r.points)).ToList();
            if (sad && room is >= 0 and < Least) all.Insert(all.TakeWhile(r => r.points < 0).Count(), new GuestReason("Little comfort here", 0));
            return all;
        }
        /// Karta sığan nedenler. Süse uğrayan memnun müşteride son satır onundur: etkisi küçük ama yeni olan odur (#914).
        public static List<GuestReason> Top(Guest g, float comfort, int count)
        {
            var all = Of(g, comfort);
            int at = g.decor == null ? -1 : all.FindIndex(r => r.text == ItemStats.Enjoyed(g.decor));
            if (at >= count && all[count - 1].points > 0) all[count - 1] = all[at];
            return all.Take(count).ToList();
        }

        // ---------- istek, korku, alışkanlık (#834) ----------
        static readonly string[] music = { "stage", "piano", "jukebox", "dj", SpeakerStackPack.Id };
        /// Hileciyle sivil polis aynı oyunlardan seçer: isteği hangisi olduğunu ele vermesin.
        static readonly string[] hiddenWants = { "blackjack", "roulette", "poker", "slot" };

        /// Kapıdan giren müşterinin huyu. Kendi zarı vardır: gecenin öbür zarlarını değiştirmez. Balinanınkini Whales verir.
        public static Nature Born(Guest g, NightPlan plan)
        {
            var n = new Nature();
            if (g.kind == GuestType.Whale) return n;
            var dice = new Random(plan.seed ^ 0x834 ^ g.no * 7919);
            T Pick<T>(IList<T> from) => from[dice.Next(from.Count)];
            var likes = g.kind is GuestType.Cheat or GuestType.Undercover ? hiddenWants : g.Type.likes;
            var here = likes.Where(k => plan.tables.Exists(t => t.type == k)).ToList();
            n.want = here.Count > 0 ? Pick(here) : Pick(likes);
            // makineyi seven gürültüden kaçmaz
            n.fear = Pick(Renovation.IsMachine(n.want) ? new[] { Fear.Bouncers, Fear.Crowds } : new[] { Fear.Bouncers, Fear.Crowds, Fear.Noise });
            var habits = new List<Habit> { Habit.Door, Habit.Grumble };
            if (plan.bar) habits.Add(Habit.Tea);
            if (!Renovation.IsMachine(n.want)) habits.Add(Habit.Corner); // makinenin tek yeri var
            n.habit = Pick(habits);
            return n;
        }

        /// Bu masa gürültülü mü? Makineler hep öyledir, ötekiler müziğin yakınındaysa.
        public static bool Loud(LayoutData hall, ItemData table)
        {
            if (Renovation.IsMachine(table.type)) return true;
            var at = HallPlan.Spot(hall, table);
            foreach (var i in hall.items)
                if (Array.IndexOf(music, i.type) >= 0 && WithinEarshot(hall, i, at) && (i.type != SpeakerStackPack.Id || Game.I?.OutOfUse(i) == null)) return true;
            return false;
        }

        internal static bool WithinEarshot(LayoutData hall, ItemData source, Vector2 at)
        {
            var p = HallPlan.Spot(hall, source);
            return (p - at).sqrMagnitude < NatureNumbers.LoudNear * NatureNumbers.LoudNear && HallPlan.At(hall, p) == HallPlan.At(hall, at);
        }
        static bool Crowded(Guest g, GameTable t) => t.seats > 2 && t.players.Count(p => p != g) * 2 >= t.seats;
        static bool Afraid(Guest g, GameTable t) => g.nature.fear switch { Fear.Crowds => Crowded(g, t), Fear.Noise => t.loud, _ => false };

        /// Bu masayı seçme isteğini kaça katlar?
        public static float Pull(Guest g, GameTable t) => g.nature is not { fear: not Fear.None } n ? 1 : (n.want != t.type && g.Type.Likes(t.type) ? NatureNumbers.OtherPull : 1) * (Afraid(g, t) ? NatureNumbers.FearPull : 1);
        /// Oturduğu masada ne kadar uzun kalır? 1: her zamanki kadar.
        public static float Stay(Guest g, NightPlan plan)
        {
            if (g.nature is not { fear: not Fear.None } n) return 1;
            bool scared = n.fear == Fear.Bouncers ? plan.guards > 0 : Afraid(g, g.table);
            return (n.want == g.table.type ? NatureNumbers.WantStay : 1) * (scared ? NatureNumbers.FearStay : 1);
        }

        public static string Say(Fear f) => f.ToString();
        public static string Say(Habit h) => h switch { Habit.Tea => "Tea every hour", Habit.Corner => "Same corner seat", Habit.Door => "Watches the door", Habit.Grumble => "Grumbles after losses", _ => "" };

        static bool Loves(Guest g) => g.table != null && g.Type.Likes(g.table.type);

        /// Kapıdan çıkarken ne der? Memnunsa, kapıya sen koyduysan ya da kendini gizliyorsa null.
        public static string Complaint(Guest g, float comfort)
        {
            if (g.lineShare >= PayLine.Annoying) return PayComplaint;
            if (g.mood >= Happy || g.why == Leave.SentAway || g.kind is GuestType.Cheat or GuestType.Undercover) return null;
            var worst = Of(g, comfort).Where(r => r.complaint != null).OrderBy(r => r.points).ToList();
            return worst.Count > 0 ? worst[0].complaint : null;
        }

        /// Gecenin şikâyetleri, en çok duyulan başta.
        public static List<HeardLine> Heard(IEnumerable<Guest> guests, float comfort) => guests.Select(g => Complaint(g, comfort)).Where(c => c != null)
            .GroupBy(c => c).Select(c => new HeardLine { text = c.Key, count = c.Count() }).OrderByDescending(h => h.count).ThenBy(h => h.text, StringComparer.Ordinal).ToList();
    }

    public enum Fear { None, Bouncers, Crowds, Noise }
    public enum Habit { None, Tea, Corner, Door, Grumble }

    /// Bir müşterinin huyu (#834). Yalnız tıklayınca açılan bilgide yazar.
    public class Nature
    {
        /// Sevdiği oyun (HouseEdge.Games).
        public string want; public Fear fear; public Habit habit;
        /// Yalnız balinada dolu.
        public Quirk quirk;
    }

    /// Huyların küçük etkileri. Hepsi öneri: istek uzatır, korku kısaltır, gecenin ortalaması yerinde kalır.
    public static class NatureNumbers
    {
        /// Tipinin sevdiği iki oyundan istemediğini bu kadar az seçer. İstediği oyunun payı tablodaki gibi kalır (NightNumbers.LikedWeight).
        public const float OtherPull = .7f;
        public const float FearPull = .6f, WantStay = 1.08f, FearStay = .9f;
        /// Müzik bu kadar metreden yakınsa masa gürültülüdür.
        public const float LoudNear = 4;
        /// Oyunun bir saati kaç saniye?
        public static float Hour(int tier) => Tuning.NightLength * 60 / Tuning.MinutesOpen(tier);
        /// Kapıya bakışların ve homurdanmaların arası (saniye).
        public const float DoorGap = 9, GrumbleGap = 4;
        /// Mutsuz müşterinin sandalyesinde kımıldamaları arasında geçen saniye (#926).
        public const float SulkGap = 14;
    }

    /// Alışkanlıkların salondaki küçük hareketleri. Yalnız görüntüdür: para, keyif ve zar değişmez.
    public class GuestHabits : GameSystem
    {
        const float TeaSeconds = 6;
        /// NightFloor'dan (10) sonra: gelenin bedeni ve beyni hazırdır.
        public override int Order => 20;

        NightSim Sim => G.Find<NightShift>()?.Sim;
        NightFloor Floor => G.Find<NightFloor>();
        bool Hidden => G.Skipping || !Crowd.I || !World.I || World.I.nav == null;
        /// Sıradaki hareketinin saati.
        readonly Dictionary<Guest, float> due = new();
        readonly Dictionary<Guest, Vector2> corners = new();
        /// Mutsuzun sıradaki kımıldaması.
        readonly Dictionary<Guest, float> sulk = new();

        public override void NightStart()
        {
            due.Clear(); corners.Clear(); sulk.Clear();
            if (Sim is not { } sim) return;
            sim.Arrived += Arrived;
            sim.Left += g => { due.Remove(g); corners.Remove(g); sulk.Remove(g); };
            sim.Played += (g, _, gain) => { if (gain > 0 && g.nature?.habit == Habit.Grumble && due.TryGetValue(g, out float at) && G.Clock >= at) Show(g); };
        }
        public override void NightEnd(NightReport report) { due.Clear(); corners.Clear(); sulk.Clear(); }

        void Arrived(Guest g)
        {
            if (Hidden || Floor?.BodyOf(g) is not { } a || g.nature is not { habit: not Habit.None } n) return;
            due[g] = G.Clock + (n.habit == Habit.Tea ? NatureNumbers.Hour(G.Venue.tier) : NatureNumbers.DoorGap) * (.5f + g.no % 5 * .1f); // hepsi aynı anda yapmasın
            if (n.habit != Habit.Corner) return;
            var usual = a.brain;
            a.brain = x => { if (!Corner(x, g)) usual(x); };
        }

        readonly List<Guest> dueScratch = new();
        public override void Tick(float dt)
        {
            if (Hidden) return;
            Sulk();
            if (due.Count == 0) return;
            dueScratch.Clear();
            foreach (var kv in due)
                if (G.Clock >= kv.Value && kv.Key.nature.habit is Habit.Tea or Habit.Door)
                    dueScratch.Add(kv.Key);
            foreach (var g in dueScratch) Show(g);
        }

        /// Mutsuz müşteri arada başını sallayıp kımıldar; sesi PeopleSounds'tan gelir. Zaten homurdanan alışkanlığını sürdürür, iki kez yapmaz.
        void Sulk()
        {
            if (Sim is not { } sim) return;
            foreach (var g in sim.Inside)
            {
                if (g.mood >= NightNumbers.MoodUnhappy || g.nature?.habit == Habit.Grumble) continue;
                if (!sulk.TryGetValue(g, out float at)) { sulk[g] = G.Clock + 1 + g.no % 5; continue; } // hepsi aynı anda yapmasın
                if (G.Clock < at || Floor?.BodyOf(g) is not { Using: true, wantsOut: false } a || a.seat.spec.kind is not (SeatKind.Table or SeatKind.Slot) || a.body.Doing != Gesture.None) continue;
                a.body.Play(Gesture.Lose, HallCheer.SmallSeconds);
                sulk[g] = G.Clock + NatureNumbers.SulkGap;
            }
        }

        /// Oturduğu oyunda alışkanlığını bir kez gösterir. Oturmuyorsa ya da başka işi varsa sırası bekler.
        void Show(Guest g)
        {
            if (Floor?.BodyOf(g) is not { Using: true, wantsOut: false } a || a.seat.spec.kind is not (SeatKind.Table or SeatKind.Slot) || a.body.Doing != Gesture.None) return;
            switch (g.nature.habit)
            {
                case Habit.Tea:
                    if (a.body.HasGlass) return;
                    a.body.GiveGlass(TeaSeconds, g.no % PersonBody.FullTray); due[g] = G.Clock + NatureNumbers.Hour(G.Venue.tier); break;
                case Habit.Door:
                    if (a.Glancing) return;
                    Glance.At(a, new Vector3(Crowd.I.DoorInside.x, 0, Crowd.I.DoorInside.y), 0, 1.4f, true); due[g] = G.Clock + NatureNumbers.DoorGap; break;
                case Habit.Grumble: a.body.Play(Gesture.Lose, HallCheer.SmallSeconds); due[g] = G.Clock + NatureNumbers.GrumbleGap; break;
            }
        }

        /// Hep masanın aynı uç yerine oturur, yer beklerken de hep aynı köşede durur. Yapamazsa false: her zamanki gibi düşünür.
        bool Corner(Agent a, Guest g)
        {
            if (g.why != Leave.None || Sim.Kept(g)) return false;
            if (g.table != null)
                return World.I.items.TryGetValue(g.table.id, out var item) && item && End(item) is { } seat && a.GoToSeat(seat);
            if (!corners.TryGetValue(g, out var spot))
            {
                float most = -1;
                var door = Crowd.I.DoorInside;
                int region = World.I.nav.Region(door);
                for (int i = 0; i < 12; i++)
                    if (World.I.nav.RandomFree(region, out var p) && !StageRoom.InFront(World.I.data, p) && (p - door).sqrMagnitude is var far && far > most) (most, spot) = (far, p);
                if (most < 0) return false;
                corners[g] = spot;
            }
            return a.GoNear(spot, Act.Look, 3);
        }
        /// Masanın ortasından en uzak boş yer.
        static Seat End(PlacedItem item) => item.seats.Where(s => s.spec.kind is SeatKind.Table or SeatKind.Slot && !s.user && Agent.Reachable(s))
            .OrderByDescending(s => new Vector2(s.spec.pos.x, s.spec.pos.z).sqrMagnitude).FirstOrDefault();

        public override void Dev(DevMenu m)
        {
            m.Row("Guest habits", () => Sim is { } s && G.Phase == Phase.Night ? string.Join(", ", s.Inside.Where(g => g.nature?.habit > Habit.None).GroupBy(g => g.nature.habit).OrderBy(h => h.Key).Select(h => $"{h.Key} {h.Count()}")) : "-");
            m.Row("Unhappy guests", () => Sim is { } s ? $"{s.Inside.Count(g => g.mood < NightNumbers.MoodUnhappy)}" : "-", ("Upset players", () => { if (Sim is { } s) foreach (var g in s.Inside) if (g.table != null) g.mood = Mathf.Min(g.mood, NightNumbers.MoodUnhappy - 1); }));
            m.Button("Guests show their habits", () => { foreach (var g in due.Keys.ToList()) Show(g); });
        }
    }

    /// Gece bitince müşterilerin şikâyetlerini rapora yazar.
    public class DoorTalk : GameSystem
    {
        /// NightShift geceyi kapattıktan sonra.
        public override int Order => 50;

        NightSim Sim => G.Find<NightShift>()?.Sim;
        public override void NightEnd(NightReport report) { if (Sim is { } s) report.heard = GuestMind.Heard(s.Guests, s.Plan.FeltComfort); }

        public override void Dev(DevMenu m)
        {
            m.Row("Heard at the door", () => Sim is { } s && GuestMind.Heard(s.Guests, s.Plan.FeltComfort) is { Count: > 0 } all ? string.Join(", ", all.Select(h => $"{h.text} x{h.count}")) : "-");
            m.Button("Guests find the edge too high", () => { if (Sim is { } s) foreach (var t in s.Plan.tables) t.edge = .3f; }); // oynadıkça keyifleri kaçar
        }
    }
}

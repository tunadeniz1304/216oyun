using System;
using System.Collections.Generic;
using System.Linq;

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

        /// En etkilisi başta. Keyfi kaçmış müşteride önce kaçıranlar gelir. comfort: gecenin konforu (NightPlan.comfort).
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

            float room = Math.Min(comfort * NightNumbers.ComfortPerPoint, NightNumbers.ComfortMost);
            float table = (g.table?.near ?? 0) + (Loves(g) ? NightNumbers.LikedMood : 0);
            Add("Fair house edge", "House edge feels high", g.edgeMood, "The house edge is too high");
            Add("Comfortable room", "Uncomfortable room", room, "This room is not comfortable");
            Add("Cool air or a sofa nearby", null, g.table?.near ?? 0);
            if (Loves(g)) Add("Loves this game", null, NightNumbers.LikedMood);

            // Hesabın açıklamadığı düşüş yalnız kavgadan gelir (HallEvents). Keyif iki değerin arasında gezer, küçüğünün de altındaysa kavgadır.
            float calm = NightNumbers.MoodStart + room, least = Math.Min(calm, calm + g.edgeMood + table);
            if (all.All(r => r.points > NightNumbers.MoodNoSeat - NightNumbers.MoodStart)) Add(null, "Upset by a fight", Math.Min(0, g.mood - least), "A fight spoiled my night");

            bool sad = g.mood < Happy;
            all = all.OrderBy(r => sad && r.points > 0).ThenByDescending(r => Math.Abs(r.points)).ToList();
            if (sad && room is >= 0 and < Least) all.Insert(all.TakeWhile(r => r.points < 0).Count(), new GuestReason("Little comfort here", 0));
            return all;
        }
        static bool Loves(Guest g) => g.table != null && g.Type.Likes(g.table.type);

        /// Kapıdan çıkarken ne der? Memnunsa, kapıya sen koyduysan ya da kendini gizliyorsa null.
        public static string Complaint(Guest g, float comfort)
        {
            if (g.mood >= Happy || g.why == Leave.SentAway || g.kind is GuestType.Cheat or GuestType.Undercover) return null;
            var worst = Of(g, comfort).Where(r => r.complaint != null).OrderBy(r => r.points).ToList();
            return worst.Count > 0 ? worst[0].complaint : null;
        }

        /// Gecenin şikâyetleri, en çok duyulan başta.
        public static List<HeardLine> Heard(IEnumerable<Guest> guests, float comfort) => guests.Select(g => Complaint(g, comfort)).Where(c => c != null)
            .GroupBy(c => c).Select(c => new HeardLine { text = c.Key, count = c.Count() }).OrderByDescending(h => h.count).ThenBy(h => h.text, StringComparer.Ordinal).ToList();
    }

    /// Gece bitince müşterilerin şikâyetlerini rapora yazar.
    public class DoorTalk : GameSystem
    {
        /// NightShift geceyi kapattıktan sonra.
        public override int Order => 50;

        NightSim Sim => G.Find<NightShift>()?.Sim;
        public override void NightEnd(NightReport report) { if (Sim is { } s) report.heard = GuestMind.Heard(s.Guests, s.Plan.comfort); }

        public override void Dev(DevMenu m)
        {
            m.Row("Heard at the door", () => Sim is { } s && GuestMind.Heard(s.Guests, s.Plan.comfort) is { Count: > 0 } all ? string.Join(", ", all.Select(h => $"{h.text} x{h.count}")) : "-");
            m.Button("Guests find the edge too high", () => { if (Sim is { } s) foreach (var t in s.Plan.tables) t.edge = .3f; }); // oynadıkça keyifleri kaçar
        }
    }
}

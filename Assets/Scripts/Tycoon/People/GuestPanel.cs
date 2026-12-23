using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Casino.Tycoon
{
    /// Gece müşteriye tıklayınca kısa bilgi: tipi, keyfi, kazancı.
    public class GuestPanel : GameSystem
    {
        TycoonHud hud;
        VisualElement card;
        Guest shown;

        /// Olaylar 20 ve 30: olay simgesi olan müşteride tıklamayı önce onlar alır.
        public override int Order => 40;

        // ---------- yazılar ----------
        /// Hileci ve sivil polis kendini ele vermez.
        public static string Title(GuestType t) => t switch
        {
            GuestType.Local => "Shopkeeper",
            GuestType.Tourist => "Tourist",
            GuestType.Gambler => "Gambler",
            GuestType.Whale => "Whale",
            _ => "Guest"
        };
        public static string MoodWord(float mood) => mood >= 60 ? "Happy" : mood >= 40 ? "Okay" : "Unhappy";
        public static string Winnings(int net) => (net > 0 ? "+" : "") + Lang.Money(net);

        // ---------- ekran ----------
        public override void BuildUI(TycoonHud h) => hud = h;
        public override void NightEnd(NightReport report) => Hide();

        public override bool Clicked(Agent a)
        {
            var guest = G.Find<NightFloor>()?.GuestOf(a);
            if (guest == null || hud == null) return false;
            bool same = shown == guest;
            Hide();
            Sfx.Play("click");
            if (!same) Show(guest);
            return true;
        }

        void Show(Guest g)
        {
            shown = g;
            card = hud.Panel("GuestPanel", Slot.Right, When.Night, "Guests");
            card.AddToClassList("guest-card");
            card.Add(Hud.Text(g.vip ? "VIP guest" : Title(g.kind), "side-title"));
            var live = new List<(Label label, Func<string> value)>();
            void Row(string name, Func<string> value)
            {
                var row = TycoonHud.Box("guest-line", card);
                row.Add(Hud.Text(name, "guest-key"));
                var label = Hud.Text(value(), "guest-key");
                row.Add(label);
                live.Add((label, value));
            }
            Row("Mood", () => MoodWord(g.mood));
            Row("Winnings", () => Winnings(g.Net));
            card.schedule.Execute(() =>
            {
                // gitti ya da salondaki bedeni silindi
                if (g.why != Leave.None || !G.Find<NightFloor>().BodyOf(g)) { Hide(); return; }
                foreach (var (label, value) in live) label.text = value();
            }).Every(200);
        }

        void Hide()
        {
            if (card != null) hud.Drop(card);
            card = null;
            shown = null;
        }
    }
}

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
        public static string TitleOf(Guest g) => g.vip && g.kind != GuestType.Whale ? "VIP guest" : Title(g.kind);
        public static string MoodWord(float mood) => mood >= 60 ? "Happy" : mood >= 40 ? "Okay" : "Unhappy";
        public static string Winnings(int net) => (net > 0 ? "+" : "") + Lang.Money(net);
        /// Müşteri çıkarmak 2. mekânda açılır: hileci ilk orada gelir.
        public static bool CanThrowOut(int tier) => tier >= 2;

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
            card.Add(Hud.Text(TitleOf(g), "side-title"));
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
            if (CanThrowOut(G.Venue.tier)) card.Add(Hud.Btn(null, "Throw out", () => ThrowOut(g), null, "guest-out"));
            card.schedule.Execute(() =>
            {
                // gitti ya da salondaki bedeni silindi
                if (g.why != Leave.None || !G.Find<NightFloor>().BodyOf(g)) { Hide(); return; }
                foreach (var (label, value) in live) label.text = value();
            }).Every(200);
        }

        void ThrowOut(Guest g)
        {
            if (g.why != Leave.None || G.Find<HiddenGuests>() is not { } hidden) return;
            bool cheat = false;
            var lost = StatChanges.During(G, () => cheat = hidden.ThrowOut(g));
            Hide();
            if (Hud.I) Hud.I.Toast(cheat ? "It was a cheat. The money is back." : ("Wrong guest. " + StatChanges.Sentence(lost)).TrimEnd(), cheat);
        }

        void Hide()
        {
            if (card != null) hud.Drop(card);
            card = null;
            shown = null;
        }
    }
}

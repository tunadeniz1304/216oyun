using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

namespace Casino.Tycoon
{
    /// Gece müşteriye tıklayınca kısa bilgi: tipi, keyfi ve nedenleri, kazancı.
    public class GuestPanel : GameSystem
    {
        TycoonHud hud;
        VisualElement card;
        Guest shown;
        Agent shownBoss;

        /// Olaylar 20 ve 30: olay simgesi olan müşteride tıklamayı önce onlar alır.
        public override int Order => 40;

        // ---------- yazılar ----------
        /// Hileci ve tanınmamış sivil polis kendini ele vermez.
        public static string Title(GuestType t) => t switch
        {
            GuestType.Local => "Shopkeeper",
            GuestType.Tourist => "Tourist",
            GuestType.Gambler => "Gambler",
            GuestType.Whale => "Whale",
            GuestType.NightShift => "Night shift",
            _ => "Guest"
        };
        public static string TitleOf(Guest g) => g.old != null ? g.old.name : g.crew ? "Sailor" : g.vip && g.kind != GuestType.Whale ? "VIP guest" : Title(g.kind);
        public static string MoodWord(float mood) => mood >= 60 ? "Happy" : mood >= 40 ? "Okay" : "Unhappy";
        public static string Winnings(int net) => (net > 0 ? "+" : "") + Lang.Money(net);
        /// Keyfe etkisi: "+8", "-12". Etkisi olmayan nedenin sayısı yazılmaz.
        public static string Points(float p) => Mathf.RoundToInt(p) is var n && n != 0 ? n.ToString("+0;-0") : "";
        const int Reasons = 2;
        /// Müşterinin huyu (#834): isteği, korkusu, alışkanlığı. Balinada tek huy.
        public static IEnumerable<(string name, string value)> Traits(Guest g)
        {
            if (g.nature is not { } n || g.old is { hasan: true }) yield break; // Hasan Amca oynamaz, oyun isteği de yoktur
            if (n.want != null) yield return ("Want", HouseEdge.Of(n.want).name);
            if (n.fear != Fear.None) yield return ("Fear", GuestMind.Say(n.fear));
            if (n.habit != Habit.None) yield return ("Habit", GuestMind.Say(n.habit));
            if (n.quirk != Quirk.None) yield return ("Habit", Whales.Say(n.quirk));
        }
        /// Müşteri çıkarmak 2. mekânda açılır: hileci ilk orada gelir.
        public static bool CanThrowOut(int tier) => tier >= 2;

        // ---------- ekran ----------
        public override void BuildUI(TycoonHud h) => hud = h;
        public override void NightEnd(NightReport report) => Hide();

        public override bool Clicked(Agent a)
        {
            if (hud != null && G.Find<Guests>()?.BossName(a) is { } boss)
            {
                bool open = shownBoss == a;
                Hide();
                Sfx.Play("click");
                if (!open) ShowBoss(a, boss);
                return true;
            }
            var guest = G.Find<NightFloor>()?.GuestOf(a);
            if (guest == null && G.Find<ClubTable>()?.IsMember(a) == true) { Hud.I?.Toast("A club member at the leased table"); return true; }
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
            bool officer = Officer(g);
            card = hud.Panel("GuestPanel", Slot.Right, When.Night, "Guests");
            card.AddToClassList("guest-card");
            card.Add(Hud.Text(officer ? "Undercover officer" : TitleOf(g), "side-title"));
            if (g.old != null) card.Add(Hud.Text(g.old.past, "guest-key"));
            if (officer) card.Add(Hud.Text("Stop any trouble fast.", "guest-key"));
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
            // keyfin en etkili iki nedeni: boş kalan satır yer kaplamaz
            var why = Enumerable.Range(0, Reasons).Select(_ =>
            {
                var row = TycoonHud.Box("guest-line guest-why", card);
                Label text = Hud.Text("", "guest-reason"), points = Hud.Text("", "guest-reason");
                row.Add(text);
                row.Add(points);
                return (row, text, points);
            }).ToArray();
            void Explain()
            {
                var all = GuestMind.Top(g, G.Find<NightShift>()?.Sim?.Plan.FeltComfort ?? 0, Reasons);
                for (int i = 0; i < why.Length; i++)
                {
                    var (row, text, points) = why[i];
                    row.style.display = i < all.Count ? DisplayStyle.Flex : DisplayStyle.None;
                    if (i >= all.Count) continue;
                    text.text = all[i].text;
                    points.text = Points(all[i].points);
                    row.EnableInClassList("bad", all[i].points <= 0);
                }
            }
            Explain();
            Row("Winnings", () => Winnings(g.Net));
            foreach (var (name, value) in Traits(g)) Row(name, () => value);
            if (CanThrowOut(G.Venue.tier)) OutButton(card, officer, () => ThrowOut(g));
            card.schedule.Execute(() =>
            {
                // gitti ya da salondaki bedeni silindi
                if (g.why != Leave.None || !G.Find<NightFloor>().BodyOf(g)) { Hide(); return; }
                if (Officer(g) != officer) { Hide(); Show(g); return; } // kart açıkken tanındı
                foreach (var (label, value) in live) label.text = value();
                Explain();
            }).Every(200);
        }

        /// Yanlış misafir atmanın bedeli, yazıyla: ilk basışta düğmenin altında çıkar (#1332).
        public static string WrongGuestCost => "Not a cheat: " + StatNames.Say(new List<StatChange>
        {
            new() { stat = Stat.Trust, amount = -HiddenNumbers.WrongTrust }, new() { stat = Stat.Reputation, amount = -HiddenNumbers.WrongReputation }
        }).ToLowerInvariant();
        /// Dışarı atma düğmesi: ilk basış bedeli yazıp sorar, ikincisi atar. Tanınan polis bedelsiz uğurlanır, ona sorulmaz.
        public static VisualElement OutButton(VisualElement card, bool officer, Action go)
        {
            VisualElement button = null;
            Action act = () =>
            {
                if (officer || button.ClassListContains("ask")) { go(); return; }
                button.AddToClassList("ask");
                button.Q<Label>().text = "Sure? Throw out";
                card.Add(Hud.Text(WrongGuestCost, "guest-key guest-warn"));
            };
            button = Hud.Btn(null, officer ? "Show out" : "Throw out", act, null, "guest-out");
            button.userData = act;
            card.Add(button);
            return button;
        }

        /// Rakip patronda yalnız adı yazar (#833).
        void ShowBoss(Agent a, string name)
        {
            shownBoss = a;
            card = hud.Panel("GuestPanel", Slot.Right, When.Night, "Guests");
            card.AddToClassList("guest-card");
            card.Add(Hud.Text(name, "side-title"));
            card.schedule.Execute(() => { if (!a || a.wantsOut) Hide(); }).Every(200);
        }

        bool Officer(Guest g) => G.Find<HiddenGuests>()?.Recognised(g) == true;

        void ThrowOut(Guest g)
        {
            if (g.why != Leave.None || G.Find<HiddenGuests>() is not { } hidden) return;
            bool cheat = false, officer = hidden.Recognised(g);
            var lost = StatChanges.During(G, () => cheat = hidden.ThrowOut(g));
            Hide();
            if (Hud.I) Hud.I.Toast(cheat ? "It was a cheat. Took back what they still had." : officer ? "The officer leaves with nothing to report." : ("Wrong guest. " + StatNames.Say(lost)).TrimEnd(), cheat || officer);
        }

        void Hide()
        {
            if (card != null) hud.Drop(card);
            card = null;
            shown = null;
            shownBoss = null;
        }
    }
}

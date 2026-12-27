using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

namespace Casino.Tycoon
{
    /// Evin tarzı: içki, bahis ve kapının nasıl açıldığı.
    public enum Way { None, High, Full, Back }

    /// Üç tarzın sayıları: öneri, üçü de botlarla ölçüldü (docs/DENGE.md).
    public static class WayNumbers
    {
        public const int MinTier = 2;
        public class Row
        {
            public Way way; public string key, name;
            /// İki güçlü yan, bir zayıf yan. Karttaki yazı ile hesap aynı satırdan okur.
            public (Mod mod, string tag, float times)[] strong; public (Mod mod, string tag, float times) weak;
            /// Salonun ışığına küçük çarpan.
            public Vector3 light;
        }
        public static readonly Row[] All =
        {
            new() { way = Way.High, key = "high", name = "High table", light = new(1.06f, .97f, .84f),
                strong = new[] { (NightPoster.Bets, "bets", 1.12f), (Guests.PullOf(GuestType.Gambler), "gamblers", 1.3f) }, weak = (Mod.Demand, "guests", .85f) },
            new() { way = Way.Full, key = "full", name = "Full house", light = new(1.1f, 1.07f, 1.04f),
                strong = new[] { (Mod.Demand, "guests", 1.15f), (Mod.DrinkIncome, "drink income", 1.5f) }, weak = (NightPoster.Bets, "bets", .95f) },
            new() { way = Way.Back, key = "back", name = "Back door", light = new(.82f, .88f, 1),
                strong = new[] { (Mod.HeatGain, "heat gain", .7f), (Guests.PullOf(GuestType.Undercover), "undercover cops", .5f) }, weak = (Mod.Demand, "guests", .95f) },
        };
        public static Row Of(Way w) => Array.Find(All, r => r.way == w);
        public static Row Of(string key) => Array.Find(All, r => r.key == key);
        static string Tag((Mod mod, string tag, float times) e) => $"{e.tag} x{Lang.Dec(e.times, "0.##")}";
        public static string Say(Row r) => $"Good: {string.Join(", ", r.strong.Select(Tag))}. Bad: {Tag(r.weak)}";
    }

    /// Evin tarzı (#849): 2. mekândan itibaren yeni mekânın ilk sabahı üç kapıdan biri seçilir, mekân başına bir kez değiştirilebilir.
    public class HouseWay : GameSystem<HouseWay.State>
    {
        /// tier: sorunun sorulduğu mekân. Eski kayıtta 0'dır; o oyuncu tarzını Venue penceresinden seçer.
        [Serializable] public class State { public Way way; public int tier; public bool changed; }
        public const string Card = "9.8";

        public Way Now => G.Venue?.tier >= WayNumbers.MinTier ? Data.way : Way.None;
        /// Taşınılan gün, kart daha sorulmadıysa.
        internal bool Asks => G.Phase == Phase.Day && G.Venue is { } v && v.tier >= WayNumbers.MinTier && v.moved == G.Night && Data.tier != v.tier;
        /// Şimdi seçilebilir mi? İlk seçim serbest, sonra bir kez değişir.
        public bool CanPick => G.Phase == Phase.Day && G.Venue?.tier >= WayNumbers.MinTier && (Data.way == Way.None || !Data.changed);

        public override void MovedIn() => ResetData();
        /// F1 atlayışı: soru sorulmadan geçilir.
        internal void Skip() { if (G.Venue != null) Data.tier = G.Venue.tier; }

        public bool Pick(Way w)
        {
            if (!CanPick || w == Way.None) return false;
            if (Data.way != Way.None && Data.way != w) Data.changed = true;
            Data.way = w;
            Skip();
            return true;
        }

        public override void Mods(ModSheet m)
        {
            if (WayNumbers.Of(Now) is not { } r || G.OnBoat) return; // gemi kendi evidir
            foreach (var e in r.strong) m.Times(e.mod, e.times, r.name);
            m.Times(r.weak.mod, r.weak.times, r.name);
        }

        /// Salon ışığının çarpanı (Mood okur).
        public static Vector3 Light => GameMode.HouseEdge && Game.I is { OnBoat: false } g && WayNumbers.Of(g.Find<HouseWay>()?.Now ?? Way.None) is { } r ? r.light : Vector3.one;

        // ---------- Venue penceresi ----------
        /// Değerlerin altında tek kart: tarzın adı, etkisi ve hak durduğu sürece değiştirme düğmesi.
        internal void Row(VisualElement list)
        {
            if (G.Venue == null || G.Venue.tier < WayNumbers.MinTier) return;
            var card = TycoonHud.Box("vs-value", list);
            card.AddToClassList("vs-way");
            var head = TycoonHud.Box("vs-head", card);
            var title = TycoonHud.Box("vs-title", head);
            var badge = TycoonHud.Box("vs-badge", title);
            badge.Add(new Icon(Ico.Door, 22));
            title.Add(Hud.Text(WayNumbers.Of(Now)?.name ?? "House way", "vs-name"));
            if (CanPick) head.Add(Hud.Btn(null, Now == Way.None ? "Choose" : "Change once", () =>
            {
                if (G.Find<Events>().Open(Card)) TycoonHud.I.CloseWindow(); else Sfx.Play("no");
            }, null, "vs-toggle"));
            string say = WayNumbers.Of(Now) is { } r ? WayNumbers.Say(r) + "." : "Pick what your house is known for.";
            card.Add(Hud.Text(say, "vs-from"));
            card.pickingMode = PickingMode.Position;
            card.tooltip = say;
        }

        public override void Dev(DevMenu m)
        {
            if (G.Venue == null || G.Venue.tier < WayNumbers.MinTier) return;
            m.Button("Ask for the house way again", () => { ResetData(); m.Toggle(); if (!G.Find<Events>().Open(Card)) Hud.I.Toast("Only by day"); });
            m.Row("House way", () => Now + (Data.changed ? ", changed" : ""));
        }
    }

    /// 9.8 Üç kapı: evin tarzı.
    public class WayEvent : CardEvent
    {
        public override string Id => HouseWay.Card;
        public override int MinTier => WayNumbers.MinTier;
        public override bool Morning => true;
        HouseWay House => G.Find<HouseWay>();
        /// Süre dolarsa: değiştirirken eldeki, ilk seçimde Full house.
        public override string Default => WayNumbers.Of(House?.Now ?? Way.None)?.key ?? "full";
        public override bool Prepare() => House?.CanPick == true;
        public override string Note(string key) => WayNumbers.Say(WayNumbers.Of(key));
        public override Outcome Choose(string key) { House.Pick(WayNumbers.Of(key).way); return Outcome.Done; }
    }
}

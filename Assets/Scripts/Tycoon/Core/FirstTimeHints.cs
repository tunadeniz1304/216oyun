using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace Casino.Tycoon
{
    /// İlk geceden sonra yeni bir sistem veya kural ilk kez açıldığında tek cümlelik, kapatılabilir ve bir kez gösterilen ipucu balonu.
    public class FirstTimeHints : GameSystem<FirstTimeHints.Save>
    {
        [Serializable] public class Save { public List<string> seen = new(); }

        public sealed class HintDef
        {
            public readonly string id, title, text;
            public HintDef(string id, string title, string text) { this.id = id; this.title = title; this.text = text; }
        }

        public const string
            RoomsId = "rooms",
            NightMovesId = "night_moves",
            SecretExitId = "secret_exit",
            UnfairGamesId = "unfair_games",
            TaxInspectorId = "tax_inspector",
            LoansId = "loans";

        public static readonly HintDef[] All =
        {
            new(RoomsId, "Rooms", "Rooms unlock new perks and income—open Rooms to expand your venue."),
            new(NightMovesId, "Night moves", "Use night moves or Close early before 02:00 to cool heat and lift guest mood."),
            new(SecretExitId, "Secret entrance", "Your secret entrance lets guests slip out during a raid before police catch them."),
            new(UnfairGamesId, "Unfair games", "Keep average house edge at 10% or below from venue 2+, or heat rises and reputation drops."),
            new(TaxInspectorId, "Tax inspector", "Pay the fine, bribe quietly, or let your accountant handle the tax inspector."),
            new(LoansId, "Loans", "Watch loan due dates—3 missed payments seize your items (and end the game if that's not enough).")
        };

        public override int Order => 60;

        /// Şu an ekranda bir ipucu balonu açık mı?
        public static bool On => Game.I?.Find<FirstTimeHints>()?.Current != null;

        /// Şu an gösterilen ipucu (yoksa null).
        public HintDef Current { get; private set; }
        readonly Queue<HintDef> queue = new();
        FirstTimeHintsView view;

        public override void NewGame() { Data.seen = new(); ClearQueue(); }
        public override void Loaded() { Data.seen ??= new(); ClearQueue(); }
        public override void DayStart() => CheckTriggers();
        public override void NightStart() => CheckTriggers();
        public override void MovedIn() => CheckTriggers();

        public override void Tick(float dt) => CheckTriggers();

        /// Bağlamsal koşulları kontrol eder; ilk gece bitmeden hiçbir ipucu gösterilmez.
        public void CheckTriggers()
        {
            if (G.Venue == null || G.Skipping) return;
            if (G.Night < 2 || G.Find<FirstNight>()?.Guiding == true) return;

            if (G.Phase == Phase.Day) TryShow(RoomsId);
            if (G.Phase == Phase.Night) TryShow(NightMovesId);
            if (Rooms.Has(RoomKind.SecretEntrance)) TryShow(SecretExitId);
            if (G.Venue.tier >= 2) TryShow(UnfairGamesId);
            if (G.Find<Events>()?.Card is TaxEvent) TryShow(TaxInspectorId);
            if (G.Find<Debt>() is { } debt && (debt.Of(Lender.Bank).left > 0 || debt.Of(Lender.Shark).left > 0)) TryShow(LoansId);
        }

        public bool HasSeen(string id) => Data.seen != null && Data.seen.Contains(id);

        /// İpucunu bir kez gösterir (zaten görüldüyse veya kuyruktaysa tekrar eklemez).
        public bool TryShow(string id, bool force = false)
        {
            var def = Find(id);
            if (def == null) return false;
            if (!force)
            {
                if (HasSeen(id) || Current?.id == id) return false;
                foreach (var q in queue) if (q.id == id) return false;
            }
            if (!HasSeen(id)) Data.seen.Add(id);
            if (Current == null)
            {
                Current = def;
                view?.ShowHint(Current);
            }
            else if (force)
            {
                Current = def;
                view?.ShowHint(Current);
            }
            else
            {
                queue.Enqueue(def);
            }
            return true;
        }

        /// Açık balonu kapatır ve kuyrukta bekleyen varsa sıradakini gösterir.
        public void Dismiss()
        {
            if (Current == null) return;
            Current = queue.Count > 0 ? queue.Dequeue() : null;
            view?.ShowHint(Current);
        }

        void ClearQueue()
        {
            Current = null;
            queue.Clear();
            view?.ShowHint(null);
        }

        public static HintDef Find(string id)
        {
            foreach (var h in All) if (h.id == id) return h;
            return null;
        }

        public override void BuildUI(TycoonHud hud) => view = FirstTimeHintsView.Attach(hud, this, G);

        public override void Dev(DevMenu m)
        {
            m.Button("Hint: Unfair games", () => TryShow(UnfairGamesId, force: true));
            m.Button("Hint: Secret entrance", () => TryShow(SecretExitId, force: true));
            m.Button("Hint: Tax inspector", () => TryShow(TaxInspectorId, force: true));
            m.Button("Hint: Rooms", () => TryShow(RoomsId, force: true));
            m.Button("Reset first-time hints", () => { Data.seen.Clear(); ClearQueue(); Hud.I.Toast("First-time hints reset", true); });
        }
    }

    /// Bağlamsal "ilk kez" ipucu balonunu ekranda gösterir.
    public class FirstTimeHintsView : MonoBehaviour
    {
        FirstTimeHints sys;
        Game game;
        VisualElement layer, box;
        Label title, text;

        public static FirstTimeHintsView Attach(TycoonHud hud, FirstTimeHints sys, Game game)
        {
            var v = new GameObject("FirstTimeHintsView").AddComponent<FirstTimeHintsView>();
            v.sys = sys;
            v.game = game;
            v.Build(hud.GetComponent<UIDocument>().rootVisualElement);
            return v;
        }

        void Build(VisualElement doc)
        {
            layer = TycoonHud.Box("root fth-layer", doc);
            layer.styleSheets.Add(Resources.Load<StyleSheet>("UI/Hud"));
            layer.styleSheets.Add(Resources.Load<StyleSheet>("UI/Tycoon/FirstTimeHints"));
            layer.style.unityFontDefinition = FontDefinition.FromFont(Resources.Load<Font>("UI/Inter-SemiBold"));
            layer.pickingMode = PickingMode.Ignore;

            box = TycoonHud.Box("panel fth-box", layer, true);
            var head = TycoonHud.Box("fth-head", box);
            head.Add(title = Hud.Text("", "fth-title"));
            var close = TycoonHud.Box("x fth-close", head, true);
            close.Add(new Icon(Ico.Close, 18));
            close.RegisterCallback<ClickEvent>(_ => { Sfx.Play("click"); sys.Dismiss(); });

            box.Add(text = Hud.Text("", "fth-text"));
            var ok = Hud.Btn(null, "Got it", () => { Sfx.Play("click"); sys.Dismiss(); }, null, "btn fth-ok");
            box.Add(ok);

            ShowHint(sys.Current);
        }

        public void ShowHint(FirstTimeHints.HintDef def)
        {
            if (box == null) return;
            if (def == null) { box.style.display = DisplayStyle.None; return; }
            title.text = def.title;
            text.text = def.text;
            box.style.display = DisplayStyle.Flex;
            layer.BringToFront();
        }

        void LateUpdate()
        {
            if (Game.I != game) { Destroy(gameObject); return; }
            if (sys.Current == null)
            {
                if (box != null && box.style.display != DisplayStyle.None) box.style.display = DisplayStyle.None;
                return;
            }

            if (GameMode.Building) sys.CheckTriggers();

            bool hidden = PhotoMode.On || Hud.I.HelpOpen || PauseMenu.On || VenueIntro.Playing || Narrator.Busy || PatrolTutorial.On;
            if (layer != null) layer.style.display = hidden ? DisplayStyle.None : DisplayStyle.Flex;
            if (hidden) return;

            if (Keyboard.current is { } kb && kb.escapeKey.wasPressedThisFrame)
                sys.Dismiss();
        }

        void OnDestroy()
        {
            if (layer != null) layer.RemoveFromHierarchy();
        }
    }
}

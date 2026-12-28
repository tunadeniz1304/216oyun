using System;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace Casino.Tycoon
{
    /// Devam edince açılan tek seferlik kısa özet kartının verisi. Ekransız da test edilir.
    public class ReturnSummary
    {
        public readonly string heading, goalLine, lastNight;
        /// Eski kayıt yeni oyuna uyarlandıysa ne değiştiği, tek cümle; yoksa null (#986).
        public readonly string note;

        ReturnSummary(string heading, string goalLine, string lastNight, string note)
        {
            this.note = note;
            this.heading = heading;
            this.goalLine = goalLine;
            this.lastNight = lastNight;
        }

        public static ReturnSummary Build(Game g)
        {
            int tier = g.Venue?.tier ?? 1;
            string venue = g.Venue != null ? g.Venue.Shown : "City map";
            string heading = $"Night {g.Night} / {venue}";

            string goalLine;
            var goals = g.Find<Goals>();
            var next = Goals.All.FirstOrDefault(x => x.tier <= tier && (x.after == null || goals?.IsDone(x.after) == true) && goals?.IsDone(x.key) != true);
            if (next != null) goalLine = $"Next goal: {next.text}";
            else if (tier < 3) goalLine = $"Next goal: Open the {VenueDefs.Of(tier + 1).name.ToLowerInvariant()}";
            else goalLine = "Next goal: Keep the casino on top";

            string lastNight;
            if (g.Report is not { } r) lastNight = "Last night: None yet";
            else
            {
                int profit = r.Profit;
                string amount = (profit > 0 ? "+" : "") + Lang.Money(profit);
                string reason = r.notes.FirstOrDefault();
                if (string.IsNullOrEmpty(reason))
                {
                    var nightCash = r.lines.Where(l => l.stat == Stat.Cash && !l.day && l.amount != 0);
                    var top = profit < 0
                        ? nightCash.Where(l => l.amount < 0).OrderBy(l => l.amount).FirstOrDefault()
                        : nightCash.Where(l => l.amount > 0).OrderByDescending(l => l.amount).FirstOrDefault();
                    reason = top?.why;
                }
                lastNight = !string.IsNullOrEmpty(reason) ? $"Last night: {amount} / {reason}" : $"Last night: {amount}";
            }

            return new ReturnSummary(heading, goalLine, lastNight, g.Find<Rooms>()?.MovedNote);
        }
    }

    /// Kayıt yuvaları, yeni oyun/silme/gece çıkış onayları, yazma hatası uyarısı ve dönüş özeti (#669).
    public static class SaveUI
    {
        static VisualElement overlay;
        static Action onEnter, onEscape;
        static bool isReturnSummary;

        public static bool ModalOpen => overlay != null;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { overlay = null; onEnter = onEscape = null; isReturnSummary = false; }

        public static void CloseOverlay()
        {
            overlay?.RemoveFromHierarchy();
            overlay = null;
            onEnter = onEscape = null;
            isReturnSummary = false;
        }

        public static void CloseReturnSummary()
        {
            if (isReturnSummary) CloseOverlay();
        }

        /// Enter ve Escape kısayolları açık olan kayıt penceresinde ya da dönüş özetinde çalışır.
        public static void HandleKeys()
        {
            if (overlay == null) return;
            var kb = Keyboard.current;
            if (kb == null) return;
            if ((kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame) && onEnter != null)
            {
                Sfx.Play("click");
                var act = onEnter;
                act();
            }
            else if (kb.escapeKey.wasPressedThisFrame && onEscape != null)
            {
                Sfx.Play("click");
                var act = onEscape;
                act();
            }
        }

        static StyleSheet Sheet => Resources.Load<StyleSheet>("UI/Tycoon/SaveUI");
        static void AddSheet(VisualElement e) { var s = Sheet; if (s) e.styleSheets.Add(s); }

        static VisualElement OpenOverlay(VisualElement host, string boxClass, Action enter, Action esc, bool summary = false)
        {
            CloseOverlay();
            var scrim = TycoonHud.Box("scrim he-dim sv-scrim", host, true);
            scrim.styleSheets.Add(Resources.Load<StyleSheet>("UI/Tycoon/Core")); // öndeki katmanda yoktur
            AddSheet(scrim);
            var box = TycoonHud.Box("panel he-box " + boxClass, scrim, true);
            overlay = scrim;
            onEnter = enter;
            onEscape = esc;
            isReturnSummary = summary;
            scrim.BringToFront();
            return box;
        }

        /// Pencerenin çuha başlığı.
        static VisualElement Head(VisualElement box, string title) { var h = TycoonHud.Box("side-head", box); h.Add(Hud.Text(title, "side-title")); return h; }

        // ---------- ana menü (3 yuva) ----------
        public static void DrawMainMenu(VisualElement title, Action quit)
        {
            AddSheet(title);
            var box = TycoonHud.Box("title-box sv-title-box he-menus", title);
            box.Add(Hud.Text("HOUSE EDGE", "he-logo sv-logo"));
            box.Add(Hud.Text("A back room, three thousand dollars and a whole city.", "title-line sv-sub"));

            var slots = Saves.InspectAll();
            bool anySave = slots.Any(s => s.HasSave);
            var list = TycoonHud.Box("sv-slots", box);

            foreach (var info in slots)
            {
                var s = info;
                var row = TycoonHud.Box("sv-slot", list, true);
                var left = TycoonHud.Box("sv-info", row);
                string headText = s.HasSave
                    ? $"Slot {s.slot}  ·  {s.venueName}  ·  Night {s.night}  ·  {(s.profit >= 0 ? "+" : "")}{Lang.Money(s.profit)}"
                    : $"Slot {s.slot}  ·  Empty";
                left.Add(Hud.Text(headText, "sv-head"));
                if (s.HasSave)
                    left.Add(Hud.Text($"{Difficulty.Of(s.file.core).name}  ·  Auto: {s.autoTime ?? "—"}  ·  Manual: {s.manualTime ?? "—"}", "sv-time"));
                if (s.problem != null)
                    left.Add(Hud.Text(s.problem, "he-problem sv-warn"));

                var acts = TycoonHud.Box("sv-acts", row);
                if (s.HasSave)
                {
                    AddMenuBtn(acts, CareerSheet.MenuLine(s.file), () => GameRunner.I.ContinueSlot(s.slot), "main sv-act");
                    AddMenuBtn(acts, "New game", () => ShowNewGameConfirm(title, s, () => AskDifficulty(title, s.slot)), "sv-act");
                    AddMenuBtn(acts, "Delete", () => ShowDeleteConfirm(title, s, () =>
                    {
                        if (Saves.DeleteSlot(s.slot, out var err)) TycoonHud.I.ShowMenu();
                        else Hud.I.Toast(err);
                    }), "sv-act sv-del");
                }
                else
                {
                    string mainCls = !anySave && s.slot == 1 ? "main sv-act" : "sv-act";
                    AddMenuBtn(acts, "New game", () =>
                    {
                        if (s.HasAnyFile) ShowNewGameConfirm(title, s, () => AskDifficulty(title, s.slot));
                        else AskDifficulty(title, s.slot);
                    }, mainCls);
                    if (s.HasAnyFile)
                    {
                        AddMenuBtn(acts, "Delete", () => ShowDeleteConfirm(title, s, () =>
                        {
                            if (Saves.DeleteSlot(s.slot, out var err)) TycoonHud.I.ShowMenu();
                            else Hud.I.Toast(err);
                        }), "sv-act sv-del");
                    }
                }
            }

            var foot = TycoonHud.Box("sv-foot", box);
            AddMenuBtn(foot, "Settings", () => PauseMenu.I.OpenSettings(), "sv-foot-btn");
            AddMenuBtn(foot, "Quit", quit, "sv-foot-btn");
            title.Add(Hud.Text("This game is fiction and does not encourage real gambling.", "title-note"));
        }

        static Label AddMenuBtn(VisualElement parent, string text, Action go, string cls = "")
        {
            var e = TycoonHud.Box("menu " + cls, parent, true);
            var l = Hud.Text(text, "menu-text");
            e.Add(l);
            e.RegisterCallback<ClickEvent>(_ => { Sfx.Play("click"); go(); });
            return l;
        }

        // ---------- ayrı onay pencereleri ----------
        public static void ShowNewGameConfirm(VisualElement host, SlotInfo info, Action confirm)
        {
            var box = OpenOverlay(host, "sv-modal", CloseOverlay, CloseOverlay);
            Head(box, "Start a new game?");
            string body = info.HasSave
                ? $"{info.Summary} will be erased and replaced with a new game."
                : $"Slot {info.slot} has an unreadable save file that will be erased.";
            box.Add(Hud.Text(body, "sv-body"));
            var btns = TycoonHud.Box("sv-modal-btns", box);
            btns.Add(Hud.Btn(null, "Cancel", CloseOverlay, null, "on sv-cancel"));
            btns.Add(Hud.Btn(null, "Erase and start new", () => { CloseOverlay(); confirm(); }, null, "danger sv-confirm"));
        }

        /// Yeni oyunun zorluğu (#671). Eski kayıt ancak burada seçim yapılınca silinir; vazgeçen bir şey kaybetmez. Enter Harbor'ı seçer.
        static void AskDifficulty(VisualElement host, int slot) => ShowDifficulty(host, level => GameRunner.I.StartNewSlot(slot, level));
        public static void ShowDifficulty(VisualElement host, Action<Level> pick)
        {
            void Choose(Level level) { CloseOverlay(); pick(level); }
            var box = OpenOverlay(host, "sv-modal sv-levels", () => Choose(Level.Harbor), CloseOverlay);
            Head(box, "How hard?");
            box.Add(Hud.Text("You start with the same cash and goals. You cannot change this later.", "sv-body"));
            foreach (var d in Difficulty.All)
            {
                var row = TycoonHud.Box("sv-level" + (d.level == Level.Harbor ? " main" : ""), box, true);
                var words = TycoonHud.Box("sv-info", row);
                words.Add(Hud.Text(d.name, "sv-level-name"));
                words.Add(Hud.Text(d.about, "sv-level-say"));
                row.Add(Hud.Text(d.effect, "sv-level-effect"));
                row.RegisterCallback<ClickEvent>(_ => { Sfx.Play("click"); Choose(d.level); });
            }
            var btns = TycoonHud.Box("sv-modal-btns", box);
            btns.Add(Hud.Btn(null, "Cancel", CloseOverlay, null, "sv-cancel"));
        }

        public static void ShowDeleteConfirm(VisualElement host, SlotInfo info, Action confirm)
        {
            var box = OpenOverlay(host, "sv-modal", CloseOverlay, CloseOverlay);
            Head(box, "Delete saved game?");
            box.Add(Hud.Text($"Delete {info.Summary}? This cannot be undone.", "sv-body"));
            var btns = TycoonHud.Box("sv-modal-btns", box);
            btns.Add(Hud.Btn(null, "Cancel", CloseOverlay, null, "on sv-cancel"));
            btns.Add(Hud.Btn(null, "Delete slot", () => { CloseOverlay(); confirm(); }, null, "danger sv-confirm"));
        }

        // ---------- kayıt yazma hatası ----------
        public static void ShowSaveError(string error, Action retry, Action leaveWithoutSaving)
        {
            var host = TycoonHud.I != null ? TycoonHud.I.Front : null;
            if (host == null) return;
            var box = OpenOverlay(host, "sv-modal sv-error", CloseOverlay, CloseOverlay);
            Head(box, "Could not save");
            box.Add(Hud.Text($"{error}\nYour progress is still open. Try saving again, or leave without saving.", "sv-body"));
            var btns = TycoonHud.Box("sv-modal-btns", box);
            btns.Add(Hud.Btn(null, "Try again", () => { CloseOverlay(); retry(); }, null, "on sv-confirm"));
            btns.Add(Hud.Btn(null, "Stay in game", CloseOverlay, null, "sv-cancel"));
            btns.Add(Hud.Btn(null, "Leave without saving", () => { CloseOverlay(); leaveWithoutSaving(); }, null, "danger sv-confirm"));
        }

        // ---------- oturumun ilk devamında kısa özet ----------
        public static void ShowReturnSummary(ReturnSummary s)
        {
            var host = TycoonHud.I != null ? TycoonHud.I.Front : null;
            if (host == null || s == null) return;
            var box = OpenOverlay(host, "sv-summary", CloseOverlay, CloseOverlay, true);
            Head(box, s.heading);
            box.Add(Hud.Text(s.goalLine, "sv-summary-line"));
            box.Add(Hud.Text(s.lastNight, "sv-summary-line"));
            if (s.note != null) box.Add(Hud.Text(s.note, "sv-summary-line"));
            var btns = TycoonHud.Box("end-row he-buttons", box);
            btns.Add(Hud.Btn(Ico.Check, "Got it", CloseOverlay, null, "on"));
        }

        // ---------- duraklat menüsünde kaydet / yükle ----------
        public static void DrawSlotPicker(VisualElement host, bool saving, bool canSaveNow, Action onBack, Action<int> onPick)
        {
            AddSheet(host);
            var box = TycoonHud.Box("panel he-box sv-picker", host, true);
            var head = Head(box, saving ? "Save game" : "Load game");
            var x = TycoonHud.Box("x", head, true);
            x.Add(new Icon(Ico.Close, 18));
            x.RegisterCallback<ClickEvent>(_ => { Sfx.Play("click"); onBack(); });

            if (saving && !canSaveNow)
                box.Add(Hud.Text("Saving is available by day, on the map, or on the report.", "sv-body"));

            var slots = Saves.InspectAll();
            var list = TycoonHud.Box("sv-picker-list", box);
            foreach (var info in slots)
            {
                var s = info;
                var row = TycoonHud.Box("sv-picker-row", list, true);
                var left = TycoonHud.Box("sv-info", row);
                string active = s.slot == Saves.ActiveSlot ? " [Active]" : "";
                string headText = s.HasSave
                    ? $"Slot {s.slot}{active}  ·  {s.venueName}  ·  Night {s.night}  ·  {(s.profit >= 0 ? "+" : "")}{Lang.Money(s.profit)}"
                    : $"Slot {s.slot}{active}  ·  Empty";
                left.Add(Hud.Text(headText, "sv-picker-head"));
                if (s.HasSave)
                    left.Add(Hud.Text($"{Difficulty.Of(s.file.core).name}  ·  Auto: {s.autoTime ?? "—"}  ·  Manual: {s.manualTime ?? "—"}", "sv-picker-time"));
                if (s.problem != null)
                    left.Add(Hud.Text(s.problem, "sv-picker-warn"));

                bool enabled = saving ? canSaveNow : s.HasSave;
                string label = saving ? $"Save slot {s.slot}" : $"Load slot {s.slot}";
                var btn = Hud.Btn(null, label, enabled ? () => onPick(s.slot) : null, null, enabled ? "sv-pick-btn" : "sv-pick-btn off");
                row.Add(btn);
            }

            var btns = TycoonHud.Box("end-row he-buttons", box);
            btns.Add(Hud.Btn(null, "Back", onBack, null, "on"));
        }

        // ---------- gece sürerken çıkış onayı ----------
        public static void DrawLeaveNightConfirm(VisualElement host, int night, string clockText, Action onStay, Action onLeave)
        {
            AddSheet(host);
            var box = TycoonHud.Box("panel he-box sv-modal", host, true);
            Head(box, "Leave and restart night?");
            box.Add(Hud.Text($"Night {night} ({clockText}) is not saved yet. Leaving now discards tonight and restarts from the evening.", "sv-body"));
            var btns = TycoonHud.Box("sv-modal-btns", box);
            btns.Add(Hud.Btn(null, "Stay in night", onStay, null, "on sv-cancel"));
            btns.Add(Hud.Btn(null, "Leave and restart night", onLeave, null, "danger sv-confirm"));
        }
    }
}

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

    /// Ana menü kartı, kayıt yuvaları, yeni oyun/silme/gece çıkış onayları, yazma hatası uyarısı ve dönüş özeti (#669).
    public static class SaveUI
    {
        static VisualElement overlay;
        static Action onEnter, onEscape;
        static bool isReturnSummary;
        static int escFrame = -1;

        public static bool ModalOpen => overlay != null;
        /// Pencere açıkken ya da bu karede Esc ile kapandıysa Pause menüsü açılmaz.
        public static bool EscTaken => ModalOpen || escFrame == Time.frameCount;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { overlay = null; onEnter = onEscape = menuBack = null; isReturnSummary = false; escFrame = -1; MenuCover = 0; }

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
            var kb = DevMenu.Keys;
            if (kb == null) return;
            if (overlay == null)
            {
                if (menuBack == null || PauseMenu.On || !kb.escapeKey.wasPressedThisFrame) return;
                Sfx.Play("click"); menuBack(); // "Saves"ten ana menüye
                return;
            }
            if ((kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame) && onEnter != null)
            {
                Sfx.Play("click");
                var act = onEnter;
                act();
            }
            else if (kb.escapeKey.wasPressedThisFrame && onEscape != null)
            {
                escFrame = Time.frameCount;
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

        /// Pencerenin başlığı.
        static VisualElement Head(VisualElement box, string title) { var h = TycoonHud.Box("side-head", box); h.Add(Hud.Text(title, "side-title")); return h; }

        // ---------- ana menü: solda duran kart (#1155) ----------
        enum MenuPage { Main, Saves, Full }
        /// Kartın ekranın solunda kapladığı pay, 0-1: kamera salonu kalan yere ortalar.
        public static float MenuCover { get; private set; }
        static Action menuBack;

        public static void DrawMainMenu(VisualElement title, Action quit)
        {
            AddSheet(title);
            var card = TycoonHud.Box("panel sv-card he-menus", title, true);
            card.Add(Hud.Text("HOUSE EDGE", "he-logo sv-logo"));
            card.Add(Hud.Text("A back room, three thousand dollars and a whole city.", "sv-sub"));
            var page = TycoonHud.Box("sv-page", card);
            card.Add(Hud.Text("This game is fiction and does not encourage real gambling.", "sv-fiction"));
            card.RegisterCallback<GeometryChangedEvent>(_ => Cover((card.layout.xMax + card.layout.xMin) / Mathf.Max(1, title.layout.width)));
            title.RegisterCallback<DetachFromPanelEvent>(_ => { menuBack = null; Cover(0); });

            void Show(MenuPage which)
            {
                page.Clear();
                menuBack = which == MenuPage.Main ? null : () => Show(MenuPage.Main);
                if (which == MenuPage.Main) MainPage(title, page, Show, quit); else SavesPage(title, page, which == MenuPage.Full, Show);
                // içerik yumuşak gelir, kart yerinde kalır
                page.AddToClassList("sv-enter");
                page.schedule.Execute(() => page.RemoveFromClassList("sv-enter")).StartingIn(20);
            }
            Show(MenuPage.Main);
        }

        static void Cover(float share)
        {
            share = Mathf.Clamp(share, 0, .6f);
            if (Mathf.Abs(share - MenuCover) < .002f) return;
            MenuCover = share;
            if (IsoCamera.I) IsoCamera.I.Frame();
        }

        /// "Continue"un açtığı yuva: en son yazılan, bitmemiş oyun. Hepsi bitmişse en son yazılan.
        public static SlotInfo Latest(SlotInfo[] slots)
        {
            var saved = slots.Where(s => s.HasSave).OrderByDescending(SavedAt, StringComparer.Ordinal).ToList();
            return saved.FirstOrDefault(s => string.IsNullOrEmpty(s.file.core.ending) || s.file.core.ending == Game.NightsDone) ?? saved.FirstOrDefault();
        }
        /// Yuvanın son yazıldığı an, elle ya da kendiliğinden. Yazı biçimi sıralanabilir: 2026-12-29 16:20.
        static string SavedAt(SlotInfo s) => string.CompareOrdinal(s.autoTime ?? "", s.manualTime ?? "") >= 0 ? s.autoTime ?? "" : s.manualTime;

        static void MainPage(VisualElement title, VisualElement page, Action<MenuPage> show, Action quit)
        {
            var slots = Saves.InspectAll();
            var last = Latest(slots);
            if (last != null)
            {
                var go = AddMenuBtn(page, CareerSheet.MenuLine(last.file), () => GameRunner.I.ContinueSlot(last.slot), "main sv-go").parent;
                go.Add(Hud.Text($"Slot {last.slot}  ·  {last.venueName}  ·  {Signed(last.profit)}", "sv-go-line"));
            }
            var empty = slots.FirstOrDefault(s => !s.HasAnyFile);
            AddMenuBtn(page, "New game", () => { if (empty != null) AskDifficulty(title, empty.slot); else show(MenuPage.Full); }, last == null ? "main" : "");
            AddMenuBtn(page, "Saves", () => show(MenuPage.Saves));
            AddMenuBtn(page, "Settings", () => PauseMenu.I.OpenSettings());
            AddMenuBtn(page, "Quit", quit);
            foreach (var bad in slots.Where(s => s.problem != null)) page.Add(Hud.Text(bad.problem, "he-problem sv-warn"));
        }

        /// Kartın içindeki yuva listesi. full: yeni oyuna boş yuva kalmadı, oyuncu hangisinin üstüne başlayacağını seçer.
        static void SavesPage(VisualElement title, VisualElement page, bool full, Action<MenuPage> show)
        {
            page.Add(Hud.Text(full ? "All slots are full. Pick one to replace." : "Saves", "sv-page-title"));
            var list = TycoonHud.Scroll("sv-list", page); // uyarı satırları kartı ekrandan taşırmasın
            foreach (var info in Saves.InspectAll())
            {
                var s = info;
                var row = TycoonHud.Box("sv-slot", list, true);
                row.Add(Hud.Text(s.HasSave ? $"Slot {s.slot}  ·  {s.venueName}" : s.HasAnyFile ? $"Slot {s.slot}" : $"Slot {s.slot}  ·  Empty", "sv-head"));
                if (s.HasSave)
                {
                    row.Add(Hud.Text($"Night {s.night}  ·  {Signed(s.profit)}  ·  {Difficulty.Of(s.file.core).name}", "sv-time"));
                    if (SavedAt(s) is { Length: > 0 } at) row.Add(Hud.Text($"Saved {at}", "sv-time"));
                }
                if (s.problem != null) row.Add(Hud.Text(s.problem, "he-problem sv-warn"));

                var acts = TycoonHud.Box("sv-acts", row);
                if (s.HasSave && !full) AddMenuBtn(acts, "Load", () => GameRunner.I.ContinueSlot(s.slot), "main sv-act");
                AddMenuBtn(acts, "New", () =>
                {
                    if (s.HasAnyFile) ShowNewGameConfirm(title, s, () => AskDifficulty(title, s.slot));
                    else AskDifficulty(title, s.slot);
                }, "sv-act");
                if (s.HasAnyFile && !full) AddMenuBtn(acts, "Delete", () => ShowDeleteConfirm(title, s, () =>
                {
                    if (Saves.DeleteSlot(s.slot, out var err)) show(MenuPage.Saves);
                    else Hud.I.Toast(err);
                }), "sv-act sv-del");
            }
            AddMenuBtn(page, "Back", () => show(MenuPage.Main), "sv-back");
        }
        static string Signed(int profit) => (profit > 0 ? "+" : "") + Lang.Money(profit);

        static Label AddMenuBtn(VisualElement parent, string text, Action go, string cls = "")
        {
            var e = TycoonHud.Box("menu " + cls, parent, true); e.userData = go;
            var l = Hud.Text(text, "menu-text");
            e.Add(l);
            e.RegisterCallback<ClickEvent>(_ => { Sfx.Play("click"); go(); });
            return l;
        }

        // ---------- ayrı onay pencereleri ----------
        /// Onay düğmesi. İşi userData'da da durur, testler ekransız basar.
        static VisualElement Choice(string text, Action act, string cls) { var b = Hud.Btn(null, text, act, null, cls); b.userData = act; return b; }

        public static void ShowNewGameConfirm(VisualElement host, SlotInfo info, Action confirm)
        {
            var box = OpenOverlay(host, "sv-modal", CloseOverlay, CloseOverlay);
            Head(box, "Start a new game?");
            string body = info.HasSave
                ? $"{info.Summary} will be erased and replaced with a new game."
                : $"Slot {info.slot} has an unreadable save file that will be erased.";
            box.Add(Hud.Text(body, "sv-body"));
            var btns = TycoonHud.Box("sv-modal-btns", box);
            btns.Add(Choice("Cancel", CloseOverlay, "on sv-cancel"));
            btns.Add(Choice("Erase and start new", () => { CloseOverlay(); confirm(); }, "danger sv-confirm"));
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
            btns.Add(Choice("Cancel", CloseOverlay, "sv-cancel"));
        }

        public static void ShowDeleteConfirm(VisualElement host, SlotInfo info, Action confirm)
        {
            var box = OpenOverlay(host, "sv-modal", CloseOverlay, CloseOverlay);
            Head(box, "Delete saved game?");
            box.Add(Hud.Text($"Delete {info.Summary}? This cannot be undone.", "sv-body"));
            var btns = TycoonHud.Box("sv-modal-btns", box);
            btns.Add(Choice("Cancel", CloseOverlay, "on sv-cancel"));
            btns.Add(Choice("Delete slot", () => { CloseOverlay(); confirm(); }, "danger sv-confirm"));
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

        // ---------- 60. geceden sonra veda gecesinden vazgeçme ----------
        /// "Last call" yalnız bitiş sayfasından açılır: oynanmadan devam edilirse bir daha gelmez (#1155).
        public static void ShowKeepPlayingConfirm(VisualElement host, Action confirm)
        {
            var box = OpenOverlay(host, "sv-modal", CloseOverlay, CloseOverlay);
            Head(box, "Skip the last call?");
            box.Add(Hud.Text("Last call opens only from this page, and only once. If you keep playing now, you will not see it again.", "sv-body"));
            var btns = TycoonHud.Box("sv-modal-btns", box);
            btns.Add(Choice("Go back", CloseOverlay, "on sv-cancel"));
            btns.Add(Choice("Keep playing", () => { CloseOverlay(); confirm(); }, "danger sv-confirm"));
        }

        // ---------- duraklat menüsünün onayları ----------
        public static void DrawLeaveNightConfirm(VisualElement host, int night, string clockText, Action onStay, Action onLeave) =>
            DrawConfirm(host, "Leave and restart night?",
                $"Night {night} ({clockText}) is not saved yet. Everything since you opened the doors is lost, and you are back in the evening of night {night}.",
                "Stay in night", onStay, "Leave and restart night", onLeave);

        /// Dolu yuvanın üstüne yazmadan önce (#1232).
        public static void DrawOverwriteConfirm(VisualElement host, SlotInfo info, Action onCancel, Action onSave) =>
            DrawConfirm(host, "Overwrite this save?",
                info.HasSave ? $"Slot {info.slot} already has Night {info.night}. Overwrite it?" : $"Slot {info.slot} has a save that cannot be opened. Overwrite it?",
                "Cancel", onCancel, "Overwrite", onSave);

        /// Oyun sürerken başka kayda geçmeden önce (#1232).
        public static void DrawLoadConfirm(VisualElement host, SlotInfo info, Phase now, Action onCancel, Action onLoad) =>
            DrawConfirm(host, "Load this save?",
                $"Load Slot {info.slot}, Night {info.night}? " + (now is Phase.Night or Phase.Closing ? "Your night is not saved." : "Anything since your last save is lost."),
                "Cancel", onCancel, "Load", onLoad);

        static void DrawConfirm(VisualElement host, string title, string body, string stay, Action onStay, string go, Action onGo)
        {
            AddSheet(host);
            var box = TycoonHud.Box("panel he-box sv-modal", host, true);
            Head(box, title);
            box.Add(Hud.Text(body, "sv-body"));
            var btns = TycoonHud.Box("sv-modal-btns", box);
            btns.Add(Choice(stay, onStay, "on sv-cancel"));
            btns.Add(Choice(go, onGo, "danger sv-confirm"));
        }
    }
}

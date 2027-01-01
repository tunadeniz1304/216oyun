using System.Linq;
using UnityEngine;

namespace Casino.Tycoon
{
    /// Game ile sahne arasındaki bağ: salonu kurar, müşterileri çıkarır, zamanı işletir, menüye döner.
    [DefaultExecutionOrder(70)]
    public class GameRunner : MonoBehaviour
    {
        public static GameRunner I; LayoutData shown;
        static bool shownReturnSummary;
        static Game G => Game.I; static World W => World.I; static Crowd C => Crowd.I;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void ResetStatics() => shownReturnSummary = false;

        void Awake() => I = this;
        void Start() { W.Changed += HallChanged; ApplyMenuBackdrop(); TycoonHud.I.ShowMenu(); IsoCamera.I.Frame(); }

        // ---------- oyuna giriş ve çıkış ----------
        public void StartNew() => StartNewSlot(Saves.ActiveSlot);
        public void StartNewSlot(int slot, Level level = Level.Harbor) { Saves.ActiveSlot = slot; Begin(null, false, level); }
        public void Continue() => ContinueSlot(Saves.ActiveSlot);
        public void ContinueSlot(int slot)
        {
            Saves.ActiveSlot = slot;
            var f = Saves.ReadSlot(slot, out var problem, out var fromBackup);
            if (f == null) { Hud.I.Toast(problem ?? "There is no saved game."); TycoonHud.I.ShowMenu(); return; }
            Begin(f, true);
            if (fromBackup && problem != null) Hud.I.Toast(problem);
        }

        /// Pause menüsünden elle kayıt. Gece ve kapanışta yazılmaz.
        public bool SaveToSlot(int slot, out string error)
        {
            if (G == null || G.Phase is Phase.Night or Phase.Closing) { error = "Save is available by day, on the map, or on the report."; return false; }
            return Saves.SaveTo(slot, G.ToSave(), out error);
        }

        /// Pause menüsünden yuva yükleme. Oturum içi olduğundan dönüş özeti açılmaz.
        public void LoadSlot(int slot)
        {
            var f = Saves.ReadSlot(slot, out var problem, out var fromBackup);
            if (f == null) { Hud.I.Toast(problem ?? "There is no saved game."); return; } // oyun sürer, kendi yuvasına yazmayı da sürdürür
            Saves.ActiveSlot = slot;
            PauseMenu.I?.Close();
            Begin(f, false);
            if (fromBackup && problem != null) Hud.I.Toast(problem);
        }

        /// Geceyi bırakıp aynı akşama döner (#1155), ana menüye uğramaz. Akşam bellekte de durur: diske yazılamamışsa da kaybolmaz.
        public void RestartNight()
        {
            PauseMenu.I?.Close();
            if (G?.Evening is { } f) Begin(f, false); else LoadSlot(Saves.ActiveSlot);
        }

        /// Son ekrandaki "Try again": şimdiki mekânın ilk sabahından sürer, bir oyunda bir kez.
        public void TryAgain() { if (G == null || Saves.SecondChance(G.Core) is not { } f) return; Saves.UseChance(f); Begin(f, false); }

        void Begin(SaveFile f, bool fromContinue, Level level = Level.Harbor)
        {
            Leave(); Lang.English = true; GameMode.OldMenu = false;
            var g = Game.Open(Game.FindSystems());
            g.OnSave = Saves.Write;
            g.OnSaveCheck = save => Saves.TryWrite(Saves.ActiveSlot, save, out var err) ? null : err;
            g.OnMovedIn = Saves.WriteMorning;
            g.RoomEmpty = RoomEmpty; g.PhaseChanged += PhaseChanged;
            TycoonHud.I.BeginGame(g);
            if (f == null) g.NewGame(level); else g.Load(f);
            if (fromContinue && !shownReturnSummary && g.Phase is Phase.Day or Phase.Map)
            {
                shownReturnSummary = true;
                SaveUI.ShowReturnSummary(ReturnSummary.Build(g));
            }
            else if (g.Find<Rooms>()?.MovedNote is { } moved) Hud.I.Toast(moved, true);
        }

        /// Kaydedip ana menüye döner. Yazma başarısızsa oturum açık kalır ve false döner.
        public bool TryToMenu(out string error)
        {
            error = null;
            if (G != null && G.Phase is not (Phase.Night or Phase.Closing) && !G.Save())
            {
                error = G.LastSaveError ?? "Could not save the game.";
                return false;
            }
            LeaveToMenu();
            return true;
        }

        /// Kaydeder ve ana menüye döner. Gece çıkılırsa kayıt o akşamda kalır; yazma hatasında onay penceresi açar.
        public void ToMenu()
        {
            if (!TryToMenu(out var error)) SaveUI.ShowSaveError(error, ToMenu, ToMenuWithoutSaving);
        }

        /// Kayıt başarısız olduğunda oyuncunun açıkça seçtiği kaydetmeden çıkış.
        public void ToMenuWithoutSaving() => LeaveToMenu();

        /// Ana menü fonu: oyuncunun son kaydı varsa o mekânın salonu, yoksa örnek salon.
        internal static LayoutData MenuHall(SlotInfo[] slots)
        {
            var latest = SaveUI.Latest(slots);
            return latest != null && latest.HasSave && latest.file?.core?.venue?.hall != null
                ? latest.file.core.venue.hall
                : null;
        }

        void ApplyMenuBackdrop()
        {
            var hall = MenuHall(Saves.InspectAll());
            if (hall != null)
            {
                W.ClearUndo();
                W.Apply(hall, false);
                if (hall.room.look == RiverBoat.Look) RiverBoat.Show(true); else RiverBoat.Hide();
            }
            else
            {
                RiverBoat.Hide();
                W.LoadFree();
            }
        }

        void LeaveToMenu() { PauseMenu.I?.Close(); SaveUI.CloseOverlay(); Leave(); ApplyMenuBackdrop(); TycoonHud.I.ShowMenu(); Hud.I.ModeChanged(); IsoCamera.I.Frame(); }

        void Leave() { shown = null; BossTributeScene.ForceClose(); SaveUI.CloseOverlay(); closing.End(); MoveFeel.Clear(); RiverBoat.Hide(); if (Mood.I) { Mood.I.club = Mood.I.casino = false; Mood.I.hush = Mood.I.dawn = 0; } Game.Close(); TycoonHud.I.EndGame(); BuildController.I.Cancel(); BuildController.I.Select(null); StoryUI.I.ClearFx(); C.Clear(); Hud.I.SetSpeed(1); }

        // ---------- eski modlar (yalnız F1 menüsünden) ----------
        public void OpenSevenNights() => OpenOldMenu(true);
        public void OpenBackRoom() => OpenOldMenu(false);
        void OpenOldMenu(bool seven) { EnterOld(); StoryUI.I.MainMenu(seven); Hud.I.ModeChanged(); StoryUI.I.Sync(); }
        public void OpenFree() { EnterOld(); Story.I.StartFree(); }
        void EnterOld() { if (Story.I.phase != Story.Phase.Title) Story.I.ToTitle(); if (G != null) { G.Save(); Leave(); W.LoadFree(); } Lang.English = false; GameMode.OldMenu = true; TycoonHud.I.HideMenu(); }
        public void BackToHouseEdge() { if (Story.I.phase != Story.Phase.Title) Story.I.ToTitle(); Lang.English = true; GameMode.OldMenu = false; StoryUI.I.Sync(); ApplyMenuBackdrop(); TycoonHud.I.ShowMenu(); Hud.I.ModeChanged(); IsoCamera.I.Frame(); }

        // ---------- her kare ----------
        void Update()
        {
            SaveUI.HandleKeys();
            if (G == null) return; if (Mood.I) { Mood.I.day = G.Phase is Phase.Map or Phase.Day; Mood.I.dark = G.LightsOff || CityBlackout.SalonDark; Mood.I.blackout = CityBlackout.StreetDark; Mood.I.dim = GameMode.HasStreet; Mood.I.club = G.Venue?.hall.room.look == ClubVenue.Look; Mood.I.casino = G.Venue?.hall.room.look is CasinoVenue.Look or RiverBoat.Look; Mood.I.hush = Mathf.Max(closing.Hush, CarRaffle.Dim); Mood.I.dawn = G.Dawn; } MoveFeel.Step(G.Find<NightMoves>()?.Running, G.LightsOff, Sim.Dt > 0 ? Time.unscaledDeltaTime : 0); if (G.Phase == Phase.Closing) { closing.Step(Sim.Dt); if (Sim.Dt > 0 && UnityEngine.InputSystem.Mouse.current?.leftButton.wasPressedThisFrame == true && !Hud.I.PointerOverUI) closing.Skip(); } G.Tick(Sim.Dt);
        }
        void OnApplicationQuit() => G?.Save();

        /// Eşya kondu, silindi ya da geri alındı.
        void HallChanged() { if (G == null || G.Phase != Phase.Day || G.Venue == null || shown == null) return; shown = G.Venue.hall = W.data; G.Find<Shop>()?.Settle(); }

        void PhaseChanged()
        {
            BuildController.I.Cancel(); BuildController.I.Select(null); if (G.Venue != null && G.Venue.hall != shown) EnterHall();
            if (G.Phase is not (Phase.Closing or Phase.Report)) closing.End();
            switch (G.Phase)
            {
                case Phase.Day: SendHome(); StaffFloor.Morning(); StoryUI.I.ClearFx(); W.ClearUndo(); if (Sim.Speed == 0) Hud.I.SetSpeed(1); break;
                case Phase.Night: W.ClearUndo(); if (Sim.Speed == 0) Hud.I.SetSpeed(1); if (!G.Skipping) Sfx.Play("bell"); break;
                case Phase.Closing: if (G.Skipping) break; foreach (var a in C.all.ToArray()) if (Visitor(a)) { a.SendOut(); a.hurry = 1.8f; } ChipCount.Begin(); closing.Begin(W); Sfx.Play("bell"); break;
                case Phase.Report: case Phase.Over: SaveUI.CloseReturnSummary(); SendHome(); if (G.Phase == Phase.Report && !G.Skipping) StaffFloor.GoHome(); StoryUI.I.ClearFx(); Sfx.Play("paper"); break;
            }
            Hud.I.ModeChanged(); StoryUI.I.Sync(); TycoonHud.I.PhaseChanged();
        }

        void EnterHall() { shown = null; C.Clear(); W.Apply(G.Venue.hall, false); int sold = G.OnBoat ? 0 : G.Find<FixedSize>()?.Fit(W) ?? 0; W.ClearUndo(); shown = G.Venue.hall = W.data; if (sold > 0) { G.Find<Shop>()?.Settle(); Hud.I.Toast(sold == 1 ? "One item no longer fits, so it was sold" : $"{sold} items no longer fit, so they were sold", true); } IsoCamera.I.Frame(); if (G.OnBoat) RiverBoat.Show(true); else RiverBoat.Hide(); }

        static bool Visitor(Agent a) => a.role is Role.Guest or >= Role.Inspector;
        /// Kapanıştaki sönen lambalar (#831). Salona tıklayınca beklemeden rapora geçilir.
        readonly ClosingLights closing = new();
        bool HasVisitor()
        {
            var all = C.all;
            for (int i = 0; i < all.Count; i++)
                if (Visitor(all[i])) return true;
            return false;
        }
        bool RoomEmpty() => closing.Skipped || closing.Done && !HasVisitor();
        static void SendHome() { foreach (var a in C.all.ToArray()) if (Visitor(a)) C.Gone(a); }
    }
}

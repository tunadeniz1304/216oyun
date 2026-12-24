using System.Linq;
using UnityEngine;

namespace Casino.Tycoon
{
    /// Game ile sahne arasındaki bağ: salonu kurar, müşterileri çıkarır, zamanı işletir, menüye döner.
    [DefaultExecutionOrder(70)]
    public class GameRunner : MonoBehaviour
    {
        public static GameRunner I; LayoutData shown;
        static Game G => Game.I; static World W => World.I; static Crowd C => Crowd.I;

        void Awake() => I = this;
        void Start() { W.Changed += HallChanged; TycoonHud.I.ShowMenu(); }

        // ---------- oyuna giriş ve çıkış ----------
        public void StartNew() => Begin(null);
        public void Continue()
        {
            var f = Saves.Read(out var problem); if (f == null) { Hud.I.Toast(problem ?? "There is no saved game."); TycoonHud.I.ShowMenu(); return; } Begin(f);
        }

        /// Son ekrandaki "Try again": şimdiki mekânın ilk sabahından sürer, bir oyunda bir kez.
        public void TryAgain() { if (G == null || Saves.SecondChance(G.Core) is not { } f) return; Saves.UseChance(f); Begin(f); }

        void Begin(SaveFile f)
        {
            Leave(); Lang.English = true; GameMode.OldMenu = false; var g = Game.Open(Game.FindSystems()); g.OnSave = Saves.Write; g.OnMovedIn = Saves.WriteMorning; g.RoomEmpty = RoomEmpty; g.PhaseChanged += PhaseChanged;
            TycoonHud.I.BeginGame(g); if (f == null) g.NewGame(); else g.Load(f);
        }

        /// Kaydeder ve ana menüye döner. Gece çıkılırsa kayıt o akşamda kalır.
        public void ToMenu() { G?.Save(); Leave(); W.LoadFree(); TycoonHud.I.ShowMenu(); Hud.I.ModeChanged(); IsoCamera.I.Frame(); }

        void Leave() { shown = null; if (Mood.I) Mood.I.club = Mood.I.casino = false; Game.Close(); TycoonHud.I.EndGame(); BuildController.I.Cancel(); BuildController.I.Select(null); StoryUI.I.ClearFx(); C.Clear(); Hud.I.SetSpeed(1); }

        // ---------- eski modlar (yalnız F1 menüsünden) ----------
        public void OpenSevenNights() => OpenOldMenu(true);
        public void OpenBackRoom() => OpenOldMenu(false);
        void OpenOldMenu(bool seven) { EnterOld(); StoryUI.I.MainMenu(seven); Hud.I.ModeChanged(); StoryUI.I.Sync(); }
        public void OpenFree() { EnterOld(); Story.I.StartFree(); }
        void EnterOld() { if (Story.I.phase != Story.Phase.Title) Story.I.ToTitle(); if (G != null) { G.Save(); Leave(); W.LoadFree(); } Lang.English = false; GameMode.OldMenu = true; TycoonHud.I.HideMenu(); }
        public void BackToHouseEdge() { if (Story.I.phase != Story.Phase.Title) Story.I.ToTitle(); Lang.English = true; GameMode.OldMenu = false; StoryUI.I.Sync(); TycoonHud.I.ShowMenu(); Hud.I.ModeChanged(); }

        // ---------- her kare ----------
        void Update()
        {
            if (G == null) return; if (Mood.I) { Mood.I.day = G.Phase is Phase.Map or Phase.Day; Mood.I.dark = G.LightsOff; Mood.I.dim = GameMode.HasStreet; Mood.I.club = G.Venue?.hall.room.look == ClubVenue.Look; Mood.I.casino = G.Venue?.hall.room.look == CasinoVenue.Look; } G.Tick(Sim.Dt);
        }
        void OnApplicationQuit() => G?.Save();

        /// Eşya kondu, silindi ya da geri alındı.
        void HallChanged() { if (G == null || G.Phase != Phase.Day || G.Venue == null || shown == null) return; shown = G.Venue.hall = W.data; G.Find<Shop>()?.Settle(); }

        void PhaseChanged()
        {
            BuildController.I.Cancel(); BuildController.I.Select(null); if (G.Venue != null && G.Venue.hall != shown) EnterHall();
            switch (G.Phase)
            {
                case Phase.Day: SendHome(); StoryUI.I.ClearFx(); W.ClearUndo(); if (Sim.Speed == 0) Hud.I.SetSpeed(1); break;
                case Phase.Night: W.ClearUndo(); if (Sim.Speed == 0) Hud.I.SetSpeed(1); if (!G.Skipping) Sfx.Play("bell"); break;
                case Phase.Closing: if (G.Skipping) break; foreach (var a in C.all.ToArray()) if (Visitor(a)) { a.SendOut(); a.hurry = 1.8f; } Sfx.Play("bell"); break;
                case Phase.Report: case Phase.Over: SendHome(); StoryUI.I.ClearFx(); Sfx.Play("paper"); break;
            }
            Hud.I.ModeChanged(); StoryUI.I.Sync(); TycoonHud.I.PhaseChanged();
        }

        void EnterHall() { shown = null; C.Clear(); W.Apply(G.Venue.hall, false); int sold = G.Find<FixedSize>()?.Fit(W) ?? 0; W.ClearUndo(); shown = G.Venue.hall = W.data; if (sold > 0) { G.Find<Shop>()?.Settle(); Hud.I.Toast(sold == 1 ? "One item no longer fits, so it was sold" : $"{sold} items no longer fit, so they were sold", true); } IsoCamera.I.Frame(); }

        static bool Visitor(Agent a) => a.role is Role.Guest or >= Role.Inspector;
        static bool RoomEmpty() => !C.all.Any(Visitor);
        static void SendHome() { foreach (var a in C.all.ToArray()) if (Visitor(a)) C.Gone(a); }
    }
}

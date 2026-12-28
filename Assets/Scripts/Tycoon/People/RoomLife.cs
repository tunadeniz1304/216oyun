using UnityEngine;

namespace Casino.Tycoon
{
    /// Odaların içindeki küçük işler (#1002): kasada fiş sayımı (ChipCount), barın penceresinden alınan bardak (WindowGlasses),
    /// VIP camından bakan (RoomVisits) ve masasından gösteriyi izleyen (StageRoom). Hepsi yalnız görüntüdür; burası sayımı başlatır, F1 denemelerini toplar.
    public class RoomLife : GameSystem
    {
        public override void Tick(float dt)
        {
            if (!G.Skipping && G.Clock >= Tuning.NightLength - ChipCount.Early) ChipCount.Begin();
        }

        public override void Dev(DevMenu m)
        {
            void Try(string name, System.Func<bool> go, string why) => m.Button(name, () =>
            {
                if (G.Phase == Phase.Night && go()) m.Toggle();
                else Hud.I.Toast(G.Phase == Phase.Night ? why : "Only at night");
            });
            Try("Count the chips", () => ChipCount.Begin(true), "Needs a vault or a count room, and an accountant");
            Try("Drinks from the window", StaffFloor.TryWindow, "Needs a bar room and a free waiter");
            Try("Look into the VIP room", () => G.Find<RoomVisits>()?.PeekNow() == true, "Needs a VIP guest at a table and a free guest");
            Try("Watch the show from a table", () => G.Find<StageRoom>()?.TurnHeads(true) > 0, "Needs a show and players near the stage");
        }
    }
}

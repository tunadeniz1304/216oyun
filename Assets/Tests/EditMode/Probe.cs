using System;
using System.Collections.Generic;
using Casino.Tycoon;

namespace Casino.Tests
{
    [Serializable] public class ProbeData { public int days, nights; public string note; }

    /// Testlerde kullanılan deneme sistemi: hangi olayların hangi sırayla geldiğini yazar.
    public class Probe : GameSystem<ProbeData>
    {
        public readonly List<string> log = new(); public string closed; public Action<ModSheet> mods; public Action<NightReport> onEnd; public Action onTick; public float ticked; public float? price; public int? tier;
        public override void NewGame() { log.Add("NewGame"); Data.note = "yeni"; }
        public override void Loaded() => log.Add("Loaded");
        public override void MovedIn() => log.Add("MovedIn");
        public override void DayStart() { log.Add("DayStart"); Data.days++; }
        public override void NightStart() { log.Add("NightStart"); Data.nights++; }
        public override void Tick(float dt) { ticked += dt; onTick?.Invoke(); }
        public override void NightEnd(NightReport r) { log.Add("NightEnd"); onEnd?.Invoke(r); }
        public override void Mods(ModSheet m) => mods?.Invoke(m);
        public override string WhyClosed() => closed;
        public override float? PriceOf(ItemData d) => price;
        public override int? TierOf(ItemDef d) => tier;
    }
    public class LateProbe : Probe { public override int Order => 10; }

    public static class Make
    {
        /// Kahvehanenin arka odasına girmiş, birinci gündüzde bekleyen oyun.
        public static Game Day(params GameSystem[] s) { var g = Map(s); g.MoveIn(Room(), 1500); return g; }
        public static Game Map(params GameSystem[] s) { var g = Game.Open(s); g.NewGame(); return g; }
        public static VenueData Room(int tier = 1) => new() { tier = tier, name = "Back room", hall = new LayoutData() };
        /// Haftalık gemi davetini (#844) geri çevirir: gemiyle ilgisi olmayan testte geceler hep salonda geçsin.
        public static void StayAshore(Game g) => g.Find<Events>()?.Data.waiting.Remove(BoatNight.Card);
        public static void PlayNight(Game g) { g.OpenNight(); for (int i = 0; i < 4000 && g.Phase is Phase.Night or Phase.Closing; i++) g.Tick(.05f); }
    }
}

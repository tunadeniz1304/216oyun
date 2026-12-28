using UnityEngine;

namespace Casino.Tycoon
{
    /// Slot adasının eşyaları (#1000): kasa sırasını kısaltan iki makine ve ikramiyeyi yazan kule.
    public static class SlotFloor
    {
        public const string Kiosk = "ticketkiosk", Change = "changemachine", Tower = "jackpottotem";

        internal static bool Moving(ItemData d) => BuildController.I && BuildController.I.mode == BuildController.Mode.Move
            && BuildController.I.ghost && BuildController.I.ghost.data.id == d.id;

        /// Kiosk makineden kalkan herkese, bozuk para makinesi iki oyuncudan birine yeter. Öneri.
        public const int KioskEvery = 1, ChangeEvery = 2;
        internal static int Reach(Game g) => Cashier(g) is { } d ? d.type == Kiosk ? KioskEvery : ChangeEvery : 0;

        /// Parayı veren makine. Etkileri toplanmaz: kiosk varken bozuk para makinesi sayılmaz, kiosk bozulursa devralır.
        internal static ItemData Cashier(Game g)
        {
            if (g.LightsOff || g.OnBoat || g.Venue?.hall == null) return null;
            ItemData change = null;
            foreach (var d in g.Venue.hall.items)
            {
                if (d.type is not (Kiosk or Change) || d.broken || Moving(d) || Zones.Hidden(d) || g.OutOfUse(d) != null) continue;
                if (d.type == Kiosk) return d;
                change ??= d;
            }
            return change;
        }
    }

    public abstract class CashOutPack : ItemPack
    {
        public override int Venue => 3;
    }

    public class TicketKioskPack : CashOutPack
    {
        public override string Key => SlotFloor.Kiosk;
        public override string EnglishName => "Ticket kiosk";
        public override string Does => "Machine players skip the cash desk.";
        public override ItemDef MakeCard() => new() { cat = PackWords.Decor, build = Shapes.TicketKiosk };
        public override ItemStat MakeStats() => new() { price = 2500, most = 1 };
    }

    public class ChangeMachinePack : CashOutPack
    {
        public override string Key => SlotFloor.Change;
        public override string EnglishName => "Change machine";
        public override string Does => "Half of the machine players skip the cash desk.";
        public override ItemDef MakeCard() => new() { cat = PackWords.Decor, build = Shapes.ChangeMachine };
        public override ItemStat MakeStats() => new() { price = 800, most = 1 };
    }

    public class JackpotTowerPack : ItemPack
    {
        public override string Key => SlotFloor.Tower;
        public override string EnglishName => "Jackpot tower";
        public override int Venue => 3;
        public override string Does => "Shows the current jackpot.";
        public override ItemDef MakeCard() => new() { cat = PackWords.Decor, build = Shapes.JackpotTower };
        public override ItemStat MakeStats() => new() { price = 2200 };
    }

    /// Kulenin dört yüzündeki sayı: duvardaki tabelayla (PotSign) aynı yerden, BigPot.Shown'dan okunur.
    public class JackpotTower : MonoBehaviour
    {
        internal PlacedItem item;
        internal int Amount { get; private set; } = -1;
        readonly MeshFilter[] faces = new MeshFilter[4];
        Mesh digits;
        float check;
        bool open;

        void LateUpdate() => Step();
        internal void Step()
        {
            var g = Game.I;
            var pot = g?.Find<BigPot>();
            if (Time.unscaledTime >= check)
            {
                check = Time.unscaledTime + .5f;
                open = item && g != null && g.OutOfUse(item.data) == null;
            }
            bool on = open && item && pot != null && !g.LightsOff && !item.data.broken && !SlotFloor.Moving(item.data);
            if (faces[0] && faces[0].gameObject.activeSelf != on)
                foreach (var face in faces) face.gameObject.SetActive(on);
            if (!on || Amount == pot.Shown) return;
            Amount = pot.Shown;
            Drop();
            digits = PotSign.MakeNumber(Amount).ToMesh("JackpotNumber", out var subs);
            // Dört yüz aynı sayı modelini kullanır.
            for (int i = 0; i < faces.Length; i++)
            {
                if (faces[i]) { faces[i].sharedMesh = digits; continue; }
                var rot = Quaternion.Euler(0, i * 90, 0);
                var face = Mats.Spawn("JackpotNumber", digits, subs, transform, rot * new Vector3(0, 1.56f, -.44f), false);
                face.transform.localRotation = rot;
                face.transform.localScale = Vector3.one * .38f;
                faces[i] = face.GetComponent<MeshFilter>();
            }
        }

        void OnDestroy() => Drop();
        void Drop()
        {
            if (!digits) return;
            if (Application.isPlaying) Destroy(digits);
            else DestroyImmediate(digits);
        }
    }
}

namespace Casino
{
    public static partial class Shapes
    {
        public static void TicketKiosk(Shape s) => Small(s, Tycoon.SlotFloor.Kiosk, .66f, .6f, 1.61f, 0, -.05f);
        public static void ChangeMachine(Shape s) => Small(s, Tycoon.SlotFloor.Change, .75f, .6f, 1.62f, 0, -.05f);
        public static void JackpotTower(Shape s) => Small(s, Tycoon.SlotFloor.Tower, 1.24f, 1.24f, 2.52f);
    }
}

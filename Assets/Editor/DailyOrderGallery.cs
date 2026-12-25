using System.Collections;
using System.Linq;
using Casino.Tycoon;
using UnityEditor;
using UnityEngine.UIElements;
using static Casino.EditorTools.PlayGallery;

namespace Casino.EditorTools
{
    /// Günün siparişi ve küçük mekân damgaları (#678). Resimler Builds/daily_*.png.
    public static class DailyOrderGallery
    {
        [MenuItem("Casino/Günün Siparişi Galerisi")]
        public static void Run() => PlayGallery.Run("SIPARIS", Walk);

        static Game G => Game.I;
        static void Shot(string name) => PlayGallery.Shot("daily_" + name);
        static bool Says(string part) => Root.Query<Label>().ToList().Any(l => l.text.Contains(part));
        static VisualElement With(string cls, string text) => Root.Query(className: cls).ToList().Find(e => e.Query<Label>().ToList().Any(l => l.text == text));

        static IEnumerator Walk()
        {
            CheckText = true;
            yield return 10;
            GameRunner.I.StartNewSlot(1, Level.Harbor); yield return 10;
            G.Find<CityMap>().Buy(VenueDefs.Of(1)); yield return 3;
            IntroStage.I.End(); G.Find<FirstNight>().Again(false); G.Find<FirstNight>().EndTour(); yield return 10;
            G.Set(Stat.Cash, 3000, "test");
            var d = Catalog.Get("hilo").NewData(); d.x = d.z = 0; World.I.Add(d); yield return 3;
            G.Find<Staff>().FillTables(); yield return 15;
            Check(Root.Query(className: "goals-stamp").ToList().Count == 3, "üç damga yok");
            Check(!Says("TODAY"), "ilk gün sipariş çıktı");
            Shot("1_stamps"); yield return 5;
            var stamp = Root.Query(className: "goals-stamp").ToList()[1];
            using (var over = PointerOverEvent.GetPooled()) { over.target = stamp; stamp.SendEvent(over); }
            using (var over = PointerOverEvent.GetPooled()) { over.target = stamp; stamp.SendEvent(over); }
            yield return 90;
            Check(Says("Reputation 20 / 45"), "damganın sayısı görünmüyor");
            Shot("1b_tip"); yield return 5;
            using (var leave = PointerLeaveEvent.GetPooled()) { leave.target = stamp; stamp.SendEvent(leave); }
            using (var leave = PointerOutEvent.GetPooled()) { leave.target = stamp; stamp.SendEvent(leave); }

            var order = G.Find<DailyOrder>();
            (order.Data.kind, order.Data.game, order.Data.target, order.Data.choice) = (DailyOrder.Kind.GameHands, "hilo", 40, DailyOrder.Choice.Pending); yield return 60;
            Check(Says("Play 40 hands of"), "sipariş görünmüyor");
            Shot("2_offer"); yield return 5;
            Click(With("goals-answer", "Accept")); yield return 60;
            Check(order.Data.choice == DailyOrder.Choice.Accepted && Says("0 / 40"), "kabul edilmedi");
            BuildController.I.Select(World.I.items.Values.First(i => i.data.type == "hilo")); yield return 20;
            Shot("3_slim"); yield return 5;
            BuildController.I.Select(null); yield return 5;
            G.OpenNight(); yield return 200;
            Check(Says("/ 40"), "gece ilerleme yazmıyor");
            Shot("4_night"); yield return 5;
        }
    }
}

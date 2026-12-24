using System.Collections;
using System.Linq;
using Casino.Tycoon;
using UnityEditor;
using UnityEngine.UIElements;
using static Casino.EditorTools.PlayGallery;

namespace Casino.EditorTools
{
    /// Tutarı, süreyi ve işi seçmeden önce yazan kartlar (#551): 6.1, 3.2, 3.3, 3.5, 2.6 ve 2.1'in rapordaki adı.
    /// Resimler Builds/facts_*.png. Komut satırından -quit olmadan çalıştırılır.
    public static class CardFactsGallery
    {
        [MenuItem("Casino/Kart Bilgileri Galerisi")]
        public static void Run() => PlayGallery.Run("KART", Walk);

        const int Quiet = 30;
        static Game G => Game.I;
        static Events Events => G.Find<Events>();
        static Staff Staff => G.Find<Staff>();
        static NightShift Shift => G.Find<NightShift>();
        static void Shot(string name) => PlayGallery.Shot("facts_" + name);

        static IEnumerator Walk()
        {
            CheckText = KeepCard = true;
            GameRunner.I.StartNew();
            yield return 5;
            G.Core.seed = 7;
            Click(Root.Q(className: "map-buy"));
            yield return 3;
            IntroStage.I.End();
            G.Find<FirstNight>().Again(false);
            G.Set(Stat.Cash, 9000, "Test");
            foreach (var (type, x, z) in new[] { ("roulette", -1.8f, 1.4f), ("slot", 3.4f, 2.4f), ("tv", 0f, 0f) })
            {
                var d = Catalog.Get(type).NewData();
                (d.x, d.z) = (x, z);
                if (type == "tv") (d.host, d.u) = (-1, -2.4f); // arka duvarda boş yer
                if (type == "slot") d.len = 1; // eski tesisat üç makineyi kaldırmaz
                World.I.ClampToRoom(d);
                Check(World.I.CanPlace(d, out var why), $"{type} konamadı: {why}");
                World.I.Add(d);
            }
            var dealer = Staff.All.First(w => w.Role == Role.Dealer);
            dealer.loyalty = 1;
            Staff.Assign(dealer, World.I.data.items.First(i => i.type == "roulette").id);
            Staff.ForceHire(Role.Technician);

            for (var e = Card("6.1", "refuse"); e.MoveNext();) yield return e.Current;
            Check(Events.Try("3.3") != null, "müşterisiz salonda ortak kartı açıldı");
            Check(G.OpenNight(), "gece açılmadı: " + G.WhyClosed());
            Hud.I.SetSpeed(1);
            while (G.Phase == Phase.Night && !Shift.Sim.Inside.Exists(g => g.table?.id == dealer.table))
            {
                if (Events.Card != null) { Events.Pick(Events.Card.choices.First(c => c.why == null).key); Events.Continue(); }
                yield return 1;
            }
            foreach (var (id, key) in new[] { ("3.2", "ignore"), ("3.3", "warn"), ("3.5", "give"), ("2.6", "gift") })
                for (var e = Card(id, key); e.MoveNext();) yield return e.Current;

            // televizyon dursun, tamiri raporda kendi başlığıyla yazsın
            foreach (var w in Staff.All.Where(w => w.Role == Role.Technician).ToArray()) Staff.Fire(w);
            World.I.data.items.First(i => i.type == "tv").wear = 99;
            if (Events.Lives.All(l => l.what.Id != "2.1")) Check(Events.Try("2.1") == null, "arıza gelmedi");
            yield return Quiet;
            Shot("breakdown");
            Events.Attend(Events.Lives.First(l => l.what.Id == "2.1"));
            KeepCard = false;
            G.SkipNight();
            yield return Quiet;
            Check(Root.Query<Label>().ToList().Any(l => l.text != null && l.text.Contains("Equipment breakdown")), "raporda tamirin adı yok");
            Shot("report");
        }

        /// Kartı açar, sorusunu ve sonucunu çeker.
        static IEnumerator Card(string id, string key)
        {
            while (Events.Card != null) { Events.Pick(Events.Card.choices.First(c => c.why == null).key); Events.Continue(); yield return 3; }
            var why = Events.Try(id);
            Check(why == null, $"{id} açılmadı: {why}");
            if (why != null) yield break;
            yield return Quiet;
            Shot(id.Replace('.', '_'));
            Events.Pick(key);
            yield return Quiet;
            Shot(id.Replace('.', '_') + "_result");
            Events.Continue();
            yield return 5;
        }
    }
}

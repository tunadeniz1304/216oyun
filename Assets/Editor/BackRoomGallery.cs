using System.Collections;
using System.Linq;
using Casino.Tycoon;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
using static Casino.EditorTools.PlayGallery;

namespace Casino.EditorTools
{
    /// Kahvehanenin arka oda eşyaları (#977): dükkân kartı, salondaki hâli dört yönden, eşya paneli, zilin ve telefonun devriye haberi. Resimler Builds/back_*.png.
    public static class BackRoomGallery
    {
        const int Quiet = 60;
        static readonly (string key, float x)[] Items = { (BackRoom.Stock, -2.6f), (BackRoom.Bell, -.7f), (BackRoom.Counter, .8f), (BackRoom.Phone, 2.1f) };
        static Game G => Game.I;
        static void Shot(string name) => PlayGallery.Shot("back_" + name);

        [MenuItem("Casino/Arka Oda Eşyaları Galerisi")]
        public static void Run() => PlayGallery.Run("ARKA", Walk);

        static IEnumerator Walk()
        {
            GameRunner.I.StartNew(); yield return 5;
            G.Core.seed = 7;
            G.MoveIn(VenueDefs.Of(1).Make(), 1500); yield return 3;
            IntroStage.I.End();
            G.Find<FirstNight>().Again(false); G.Find<FirstNight>().EndTour();
            G.Find<Renovation>().DoAll(); G.Set(Stat.Cash, 9000, "Test"); yield return Quiet;

            // ---------- dükkân ----------
            foreach (var (key, _) in Items)
            {
                Click(Hud.I.TabOf(Catalog.Get(key).cat)); yield return 20;
                var card = Root.Query(className: "card").ToList().Find(c => c.userData as string == key);
                Check(card != null, key + " dükkânda yok");
                if (card == null) continue;
                Root.Q(className: "drawer").Query<ScrollView>().ToList().Find(s => s.Contains(card))?.ScrollTo(card); yield return 10;
                using (var over = PointerEnterEvent.GetPooled()) { over.target = card; card.SendEvent(over); }
                yield return 20;
                var tip = Root.Q(className: "card-tip");
                Check(tip != null && tip.Query<Label>().ToList().Any(l => l.text == ItemPacks.Does(key)), key + " kartı ne yaptığını yazmıyor");
                Shot("kart_" + key);
                using (var gone = PointerLeaveEvent.GetPooled()) { gone.target = card; card.SendEvent(gone); }
            }

            // ---------- salonda ----------
            foreach (var (key, x) in Items)
            {
                var d = Catalog.Get(key).NewData(); (d.x, d.z) = (x, -.4f);
                World.I.ClampToRoom(d);
                Check(World.I.CanPlace(d, out var why), $"{key} konamadı: {why}");
                World.I.Add(d);
            }
            yield return Quiet;
            Shot("salon");
            foreach (var (key, _) in Items)
            {
                var p = World.I.items.Values.First(i => i.data.type == key);
                BuildController.I.Select(p); yield return 40;
                Check(Root.Q(className: "he-item")?.Query<Label>().ToList().Any(l => l.text == ItemPacks.Does(key)) == true, key + " paneli ne yaptığını yazmıyor");
                Shot("panel_" + key);
                BuildController.I.Select(null);
            }
            Root.style.display = DisplayStyle.None;
            for (int q = 0; q < 4; q++)
            {
                (IsoCamera.I.target, IsoCamera.I.size) = (new Vector3(-.2f, .4f, -.4f), 2.3f); yield return Quiet;
                Shot("yakin_" + q);
                IsoCamera.I.Turn(1); yield return Quiet;
            }
            Root.style.display = DisplayStyle.Flex;

            // ---------- devriye haberi ----------
            var table = Catalog.Get("hilo").NewData(); (table.x, table.z) = (0, 2);
            World.I.ClampToRoom(table); World.I.Add(table); G.Find<Staff>().FillTables();
            G.Core.night = PoliceNumbers.FirstPatrol + 1;
            foreach (var type in new[] { "ikisi", "telefon", "zil", "hicbiri" })
            {
                if (type is "zil" or "hicbiri") foreach (var p in World.I.items.Values.Where(i => i.data.type == BackRoom.Phone).ToList()) World.I.Remove(p.data.id);
                if (type is "telefon" or "hicbiri") foreach (var p in World.I.items.Values.Where(i => i.data.type == BackRoom.Bell).ToList()) World.I.Remove(p.data.id);
                if (type == "zil") { var d = Catalog.Get(BackRoom.Bell).NewData(); (d.x, d.z) = (-.7f, -.4f); World.I.ClampToRoom(d); World.I.Add(d); }
                Check(G.OpenNight(), "kapılar açılmadı: " + G.WhyClosed()); yield return 5;
                var patrol = G.Find<Patrol>();
                float at = patrol.Plan[0].at; bool bell = type is "ikisi" or "zil", news = type != "hicbiri"; float heard = -1;
                var label = Root.Q<Label>(className: "toast-in");
                for (int i = 0; i < 6000 && G.Phase == Phase.Night && !Patrol.Outside; i++)
                {
                    if (G.Find<Events>().Card is { } card) { G.Find<Events>().Pick(card.choices[0].key); G.Find<Events>().Continue(); }
                    yield return 1;
                    if (heard < 0 && label.text.EndsWith("a patrol is coming.") && Root.Q(className: "toast").ClassListContains("show")) { heard = G.Clock; yield return 4; Shot("haber_" + type); }
                }
                Check(Patrol.Outside, type + ": devriye gelmedi");
                yield return 3;
                if (heard < 0 && label.text.EndsWith("a patrol is coming.") && Root.Q(className: "toast").ClassListContains("show")) { heard = G.Clock; Shot("haber_" + type); }
                Check(heard >= 0 == news, $"{type}: haber {(news ? "gelmedi" : "geldi")}");
                if (bell) Check(at - heard is > 3 and < 4.6f, $"{type}: zil {at - heard:0.0} saniye önce çaldı");
                Debug.Log($"ARKA {type}: devriye {at:0.0}, haber {heard:0.0}, yazı {label.text}");
                label.text = "";
                G.SkipNight(); yield return 5;
                G.NextDay(); yield return Quiet;
                G.Find<Events>().Data.waiting.Clear(); Hud.I.ClosePanels();
            }
        }
    }
}

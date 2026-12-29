using System.Collections;
using System.Linq;
using Casino.Tycoon;
using UnityEditor;
using UnityEngine;
using static Casino.EditorTools.PlayGallery;

namespace Casino.EditorTools
{
    /// 1. mekânın odaları (#1169): boş salon, açılmış odalar ve kayıttan sonrası dört yönden. Resimler Builds/sides_*.png.
    public static class RoomSidesGallery
    {
        static Game G => Game.I;
        static World W => World.I;

        [MenuItem("Casino/Oda Kenarları Galerisi")]
        public static void Run() => PlayGallery.Run("ODA KENARLARI", Walk);

        static IEnumerator Around(string name)
        {
            for (int i = 0; i < 4; i++)
            {
                IsoCamera.I.Frame(); yield return 60;
                Shot($"sides_{name}_{i}"); yield return 2;
                IsoCamera.I.Turn(1);
            }
        }

        static void Drawn(string when)
        {
            Check(W.data.rooms.Count == 3, $"{when}: {W.data.rooms.Count} oda açıldı");
            foreach (var z in W.data.rooms)
            {
                var room = GameObject.Find("Room " + z.room);
                Check(room && room.GetComponentsInChildren<MeshRenderer>().Any(r => r.enabled && r.bounds.size.x > 1), $"{when}: {z.room} çizilmedi");
            }
        }

        static IEnumerator Walk()
        {
            GameRunner.I.StartNew(); yield return 5;
            G.MoveIn(VenueDefs.Of(1).Make(), 1500); yield return 2;
            if (IntroStage.I) IntroStage.I.End();
            G.Find<FirstNight>().Again(false);
            G.Find<Renovation>().DoAll();
            G.Set(Stat.Cash, 90000, "Test"); yield return 20;
            for (var a = Around("empty"); a.MoveNext();) yield return a.Current;
            G.Find<Rooms>().OpenAll(); yield return 10;
            Drawn("hepsi");
            Click(MenuButton("Rooms")); yield return 30; Shot("sides_plan"); yield return 2; Click(MenuButton("Rooms")); yield return 10;
            for (var a = Around("open"); a.MoveNext();) yield return a.Current;

            // tadilatsız bina, tek tek satın alma, geri alma ve kayıttan dönüş
            foreach (bool all in new[] { true, false })
            {
                GameRunner.I.ToMenu(); yield return 5;
                GameRunner.I.StartNew(); yield return 5;
                G.MoveIn(VenueDefs.Of(1).Make(), 1500); yield return 2;
                if (IntroStage.I) IntroStage.I.End();
                G.Find<FirstNight>().Again(false); G.Set(Stat.Cash, 90000, "Test"); yield return 20;
                var d = Catalog.Get("plant").NewData(); (d.x, d.z) = (0, 0); W.Add(d); yield return 3; W.Undo(); yield return 3; W.Redo(); yield return 3;
                if (all) G.Find<Rooms>().OpenAll();
                else
                {
                    G.Find<Renovation>().DoAll(); yield return 5; G.Core.night = 3;
                    foreach (var k in new[] { RoomKind.Toilet, RoomKind.Bar, RoomKind.Front }) { Check(G.Find<Rooms>().Buy(Rooms.Def(k)), k + " alınamadı"); yield return 5; Shot("sides_buy_" + k); yield return 2; }
                }
                yield return 10; Drawn(all ? "tadilatsız" : "satın alma"); Shot("sides_way_" + all); yield return 2;
                GameRunner.I.ToMenu(); yield return 5; GameRunner.I.Continue(); yield return 30;
                Drawn("kayıt"); Shot("sides_load_" + all); yield return 2;
            }
        }
    }
}

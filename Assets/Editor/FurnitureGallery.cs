using System.Collections;
using System.Linq;
using Casino.Tycoon;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
using static Casino.EditorTools.PlayGallery;

namespace Casino.EditorTools
{
    /// Eşya ayrıntıları (#553): çelik kasa dört yönden, yan yana masalar ve sandalyeler, sahnenin basamakları ve hoparlörleri.
    /// Dolu kumarhanede, oyun mesafesinden ve yakından. Resimler Builds/furniture_*.png. Komut satırından -quit olmadan çalıştırılır.
    public static class FurnitureGallery
    {
        [MenuItem("Casino/Eşya Ayrıntıları Galerisi")]
        public static void Run() => PlayGallery.Run("ESYA", Walk);

        const int Quiet = 45;
        static Game G => Game.I;
        static World W => World.I;
        static void Shot(string name) => PlayGallery.Shot("furniture_" + name);

        static IEnumerator Walk()
        {
            GameRunner.I.StartNew();
            yield return 5;
            G.Core.seed = 7;
            Check(G.Find<Moving>().Jump(3) == null && G.Venue.tier == 3, "kumarhaneye geçilemedi");
            IntroStage.I.End();
            G.Set(Stat.Cash, 200000, "Test");
            yield return 2;
            Check(CasinoVenue.Furnish(G) == 0, "eşyaların hepsi sığmadı");
            G.Find<Events>().Data.waiting.Clear();
            yield return Quiet;
            Size(1600, 900);
            TycoonHud.I.CloseWindow();
            yield return Quiet;
            IsoCamera.I.Frame();
            yield return Quiet;
            Shot("hall");
            Root.style.display = DisplayStyle.None; // yakın çekimde yalnız eşya görünsün

            // ---------- masalar ----------
            for (var e = Near("tables", new Vector3(-.4f, 0, 1.6f), 4.6f); e.MoveNext();) yield return e.Current;
            for (var e = Near("roulette", Center("roulette", 0, 2), 2.7f); e.MoveNext();) yield return e.Current;
            for (var e = Near("blackjack", Center("blackjack", 0, 2), 2.5f); e.MoveNext();) yield return e.Current;

            // ---------- kasa ----------
            var safe = W.items.Values.First(p => p.data.type == "safe").transform.position;
            for (int i = 0; i < 4; i++)
            {
                for (var e = Near("safe_" + i, safe + Vector3.up * .5f, 1.25f); e.MoveNext();) yield return e.Current;
                IsoCamera.I.Turn(1);
            }
            for (var e = Near("safe_room", safe, 2.6f); e.MoveNext();) yield return e.Current;

            // ---------- sahne ----------
            if (Rooms.Area(RoomKind.Stage) is { } r)
            {
                var at = new Vector3(r.center.x, 0, r.center.y);
                for (var e = Near("stage", at, 3.2f); e.MoveNext();) yield return e.Current;
                var platform = W.items.Values.First(p => p.data.type == "stage").transform.position;
                for (var e = Near("stage_steps", platform + new Vector3(-.7f, .1f, -.8f), 1.5f); e.MoveNext();) yield return e.Current;
                for (var e = Near("stage_speakers", platform + new Vector3(.8f, 1.8f, 0), 1.9f); e.MoveNext();) yield return e.Current;
            }
            else Problems.Add("sahne odası yok");

            // ---------- ayrı duran sandalye ve tabureler ----------
            // yan yana üç sandalye, önlerinde üç tabure: salonda öteki eşyalara en uzak boş yere
            var hall = HallPlan.Hall(W.data);
            var six = Enumerable.Range(0, 6).Select(i => { var d = Catalog.Get(i < 3 ? "chair" : "stool").NewData(); d.rot = 20; return d; }).ToArray();
            void Move(Vector2 at) { for (int i = 0; i < 6; i++) (six[i].x, six[i].z) = (at.x + (i % 3 - 1) * .8f, at.y + (i < 3 ? .45f : -.45f)); }
            float best = -1;
            var place = Vector2.zero;
            for (float z = hall.yMin + 1; z < hall.yMax - 1; z += .4f) for (float x = hall.xMin + 1.5f; x < hall.xMax - 1.5f; x += .4f)
            {
                var at = new Vector2(x, z);
                Move(at);
                float far = W.items.Values.Min(p => (new Vector2(p.data.x, p.data.z) - at).magnitude);
                if (far > best && six.All(d => W.CanPlace(d, out _))) (best, place) = (far, at);
            }
            Check(best > 0, "sandalyelere yer yok");
            Move(place);
            foreach (var d in six) W.Add(d);
            yield return 2;
            var loose = W.items.Values.Where(p => p.data.type is "chair" or "stool").ToList();
            Check(loose.Count == 6 && loose.GroupBy(p => p.data.type).All(g => g.Select(p => Shapes.Look(p.data)).Distinct().Count() == 3), "art arda alınan sandalyeler aynı");
            for (var e = Near("chairs", loose.Aggregate(Vector3.zero, (sum, p) => sum + p.transform.position) / loose.Count + Vector3.up * .4f, 1.7f); e.MoveNext();) yield return e.Current;
            foreach (var p in W.items.Values) Check(W.CanPlace(p.data, out var why), $"{p.data.type}: {why}");
        }

        static Vector3 Center(string type, int from, int count)
        {
            var all = W.items.Values.Where(p => p.data.type == type && p.data.z > -5).OrderBy(p => p.data.id).Skip(from).Take(count).ToList();
            return all.Aggregate(Vector3.zero, (sum, p) => sum + p.transform.position) / all.Count;
        }

        static IEnumerator Near(string name, Vector3 at, float size)
        {
            (IsoCamera.I.target, IsoCamera.I.size) = (at, size);
            for (float t = Time.unscaledTime + 1.5f; Time.unscaledTime < t;) yield return 1; // kamera yerine otursun
            Shot(name);
        }
    }
}

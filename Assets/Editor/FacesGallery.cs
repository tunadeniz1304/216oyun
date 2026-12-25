using System.Collections;
using System.Linq;
using Casino.Tycoon;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
using static Casino.EditorTools.PlayGallery;

namespace Casino.EditorTools
{
    /// Kumarhanede yüz oranları yan yana, dolu gecede kalabalık, kasiyer ve çip vitrini (#607). Resimler Builds/faces_*.png.
    /// Arka ve yan parseller Çevre Galerisi'nde.
    public static class FacesGallery
    {
        static Game G => Game.I;
        static World W => World.I;

        [MenuItem("Casino/Yüz ve Kasiyer Galerisi")]
        public static void Run() => PlayGallery.Run("YUZLER", Walk);

        static IEnumerator Walk()
        {
            GameRunner.I.StartNew();
            yield return 5;
            Check(G.Find<Moving>().Jump(3) == null, "kumarhaneye geçilemedi");
            yield return 2;
            if (IntroStage.I) IntroStage.I.End();
            G.Find<FirstNight>().Again(false);
            G.Core.seed = 607;
            G.Set(Stat.Cash, 90000, "Test");
            Check(CasinoVenue.Furnish(G) == 0, "eşyaların hepsi sığmadı");
            yield return 60;

            // yan yana: aynı kişi, sekiz yüz oranı
            Root.style.display = DisplayStyle.None;
            var row = new GameObject("Row").transform;
            var right = Quaternion.Euler(0, IsoCamera.I.transform.eulerAngles.y, 0) * Vector3.right;
            // salonun ortasında ama kameraya çok yakın: bakış paralel olduğu için boyları değişmez, önlerine eşya girmez
            var view = IsoCamera.I.transform.rotation;
            var shown = view * Vector3.back * 12;
            for (int f = 0; f < PersonMesh.Faces.Length; f++)
                for (int line = 0; line < 2; line++)
                {
                    var body = new GameObject("Face" + f).AddComponent<PersonBody>();
                    body.transform.SetParent(row);
                    body.transform.SetPositionAndRotation(shown + right * ((f - 3.5f) * .62f) + view * Vector3.up * (line == 0 ? .1f : -1.35f), Quaternion.Euler(0, IsoCamera.I.transform.eulerAngles.y + 180 + (line == 0 ? 0 : 38), 0));
                    body.Init(With(f));
                    body.PoseAt(0);
                }
            for (var e = Near("row", Vector3.zero, 1.45f); e.MoveNext();) yield return e.Current;
            Object.Destroy(row.gameObject);

            G.Set(Stat.Reputation, 95, "Test");
            G.Find<Events>().Data.waiting.Clear();
            Check(G.OpenNight(), "gece açılmadı: " + G.WhyClosed());
            Sim.Speed = 3;
            while (G.Clock < 30 && G.Phase == Phase.Night) yield return 1;
            Sim.Speed = 1;
            var guests = Crowd.I.all.Where(a => a.role == Role.Guest).ToList();
            var faces = guests.GroupBy(a => PersonMesh.FaceOf(a.body.look)).OrderBy(x => x.Key).ToList();
            Debug.Log($"YUZLER {guests.Count} müşteri: " + string.Join(", ", faces.Select(x => $"{x.Key} {x.Count()}")));
            Check(faces.Count >= 6, "salonda yalnız " + faces.Count + " yüz var");

            var bank = W.items.Values.First(i => i.data.type == "cashier");
            Check(Crowd.I.all.Any(a => a.role == Role.Cashier && a.Using && a.seat.item == bank), "kasiyer bankoda değil");
            for (var e = Near("cashier", bank.transform.position + new Vector3(.3f, .7f, 0), 1.7f); e.MoveNext();) yield return e.Current;
            IsoCamera.I.Turn(2);
            for (var e = Near("cashier_back", bank.transform.position + new Vector3(-.2f, .8f, 0), 1.5f); e.MoveNext();) yield return e.Current;
            IsoCamera.I.Turn(-2);
            for (var e = Near("chips", W.items.Values.First(i => i.data.type == "chips").transform.position + Vector3.up * .5f, 1.1f); e.MoveNext();) yield return e.Current;

            // en kalabalık masanın yakını
            for (int turn = 0; turn < 2; turn++)
            {
                var full = W.items.Values.OrderByDescending(i => i.seats.Count(s => s.user && s.user.Seated)).Skip(turn).First();
                IsoCamera.I.Turn(turn * 2);
                for (var e = Near("crowd" + turn, full.transform.position + Vector3.up * .9f, 1.8f); e.MoveNext();) yield return e.Current;
            }
            Root.style.display = DisplayStyle.Flex;
        }

        /// İstenen yüzle gelen aynı kişi: yalnız ayakkabısı değişir.
        static Look With(int face)
        {
            foreach (Pal shoe in System.Enum.GetValues(typeof(Pal)))
            {
                var l = new Look { skin = Pal.Skin2, hair = Pal.Hair2, style = Hair.Short, top = Pal.Teal, bottom = Pal.Navy, accent = Pal.White, sleeves = true, build = Build.Normal, shoe = shoe };
                if (PersonMesh.FaceOf(l) == face) return l;
            }
            Check(false, "yüz bulunamadı: " + face);
            return default;
        }

        static IEnumerator Near(string name, Vector3 at, float size)
        {
            for (float t = Time.unscaledTime + 1.6f; Time.unscaledTime < t;)
            {
                var f = IsoCamera.I.transform.forward; // kamera dönerken değişir
                (IsoCamera.I.target, IsoCamera.I.size) = (at - f * (at.y / f.y), size); // kamera zemindeki bir noktaya bakar
                yield return 1;
            }
            PlayGallery.Shot("faces_" + name);
        }
    }
}

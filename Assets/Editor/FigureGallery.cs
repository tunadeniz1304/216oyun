using System.Collections;
using System.Linq;
using Casino.Tycoon;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
using static Casino.EditorTools.PlayGallery;

namespace Casino.EditorTools
{
    /// Hazır çizilmiş kişi: hareketleri yan yana, sonra gerçek gecede salonda. Resimler Builds/figure_*.png.
    public static class FigureGallery
    {
        static Game G => Game.I;

        [MenuItem("Casino/Hazır Kişi Galerisi")]
        public static void Run() => PlayGallery.Run("KISI", Walk);

        static Look Dressed() { var l = Look.For(GuestType.Gambler); l.figure = "regular"; return l; }

        static IEnumerator Walk()
        {
            Size(1920, 1080); GameRunner.I.StartNew();
            yield return 5;
            Check(G.Find<Moving>().Jump(3) == null, "kumarhaneye geçilemedi");
            yield return 2;
            if (IntroStage.I) IntroStage.I.End();
            G.Find<FirstNight>().Again(false);
            G.Core.seed = 607;
            G.Set(Stat.Cash, 90000, "Test");
            Check(CasinoVenue.Furnish(G) == 0, "eşyaların hepsi sığmadı");
            yield return 60;

            Root.style.display = DisplayStyle.None;
            var row = new GameObject("Row").transform;
            var view = IsoCamera.I.transform.rotation; float yaw = IsoCamera.I.transform.eulerAngles.y;
            var right = Quaternion.Euler(0, yaw, 0) * Vector3.right; var shown = view * Vector3.back * 12;
            // bütün kadro, 24'er kişi
            var all = PersonCast.Everyone.ToArray();
            for (int page = 0; page * 24 < all.Length; page++)
            {
                var group = new GameObject("Page").transform; group.SetParent(row);
                for (int i = 0; i < 24 && page * 24 + i < all.Length; i++)
                {
                    var one = new GameObject("One").AddComponent<PersonBody>(); one.transform.SetParent(group);
                    one.transform.SetPositionAndRotation(shown + right * ((i % 12 - 5.5f) * .62f) + view * Vector3.up * (i / 12 == 0 ? .25f : -1.45f), Quaternion.Euler(0, yaw + 180 + (i % 2 == 0 ? -20 : 20), 0));
                    one.Init(new Look { role = Role.Guest, figure = all[page * 24 + i] }); one.PoseAt(1.2f);
                }
                for (var e = Near("cast" + page, Vector3.zero, 2.1f); e.MoveNext();) yield return e.Current;
                Object.Destroy(group.gameObject); yield return 2;
            }
            var acts = new[] { (Act.Idle, false, 0f, true), (Act.Idle, false, 0f, false), (Act.Walk, false, 25f, true), (Act.Walk, false, 90f, true), (Act.PlayTable, true, 35f, true), (Act.PlaySlot, true, 90f, true), (Act.Cheer, false, 0f, true), (Act.Idle, false, 180f, true) };
            for (int i = 0; i < acts.Length; i++)
            {
                var (act, seated, turn, drawn) = acts[i];
                var body = new GameObject(act.ToString()).AddComponent<PersonBody>(); body.transform.SetParent(row);
                body.transform.SetPositionAndRotation(shown + right * ((i - 3.5f) * .8f) + view * Vector3.up * -.55f, Quaternion.Euler(0, yaw + 180 + turn, 0));
                body.Init(drawn ? Dressed() : Look.For(GuestType.Gambler)); body.act = act; body.seated = seated; body.walkSpeed = 1.1f; body.Step(.12f, 0); body.PoseAt(1.2f);
            }
            for (var e = Near("row", Vector3.zero, 1.9f); e.MoveNext();) yield return e.Current;
            Object.Destroy(row.gameObject);

            G.Set(Stat.Reputation, 95, "Test"); G.Find<Events>().Data.waiting.Clear();
            var staff = G.Find<Staff>(); foreach (var d in World.I.data.items.Where(Staff.NeedsDealer).ToList()) staff.Assign(staff.ForceHire(Role.Dealer), d.id);
            yield return 5;
            Check(G.OpenNight(), "gece açılmadı: " + G.WhyClosed());
            Sim.Speed = 2;
            Agent him = null; int shots = 0;
            while (G.Phase == Phase.Night && G.Clock < 200 && shots < 3)
            {
                yield return 1;
                him = Crowd.I.all.FirstOrDefault(a => a && a.body.look.role == Role.Guest && (shots != 1 || a.Seated));
                if (!him) continue;
                bool walks = shots == 0 && him.body.act == Act.Walk && him.Pos.x > Crowd.I.DoorInside.x + 3.5f, plays = shots == 1 && him.Seated;
                if (!walks && !plays && shots != 2) continue;
                Sim.Speed = shots == 2 ? 1 : 0;
                Debug.Log($"KISI {him.body.act} {him.transform.position} saat {G.Clock}");
                string name = shots == 0 ? "walk" : shots == 1 ? "seat" : "hall"; float size = shots == 2 ? 4.2f : 1.3f;
                for (int turn = 0; turn < (shots == 2 ? 1 : 4); turn++)
                {
                    for (var e = Near(name + turn, him.transform.position + Vector3.up * .6f, size); e.MoveNext();) yield return e.Current;
                    if (shots < 2) { IsoCamera.I.Turn(1); yield return 45; }
                }
                shots++; Sim.Speed = 2;
            }
            float took = 0; for (int i = 0; i < 120; i++) { yield return 1; took += Time.unscaledDeltaTime; }
            Debug.Log($"KISI {Object.FindObjectsByType<PersonBody>(FindObjectsSortMode.None).Length} kişi, kare {took / 120 * 1000:0.0} ms");
            Check(shots == 3, "salon çekilemedi: " + shots);
            Root.style.display = DisplayStyle.Flex;
        }

        static IEnumerator Near(string name, Vector3 at, float size)
        {
            // kamera yere bakar: yüksekteki nokta aynı bakış çizgisinde yere indirilir
            var fwd = IsoCamera.I.transform.forward; IsoCamera.I.target = at - fwd * (at.y / fwd.y); IsoCamera.I.size = size;
            yield return 20; Shot("figure_" + name);
        }
    }
}

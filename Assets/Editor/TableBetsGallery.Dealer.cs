using System.Collections;
using System.Linq;
using Casino.Tycoon;
using UnityEditor;
using UnityEngine;
using static Casino.EditorTools.PlayGallery;

namespace Casino.EditorTools
{
    /// Kart dağıtma ve karma kare kare (#771): gerçek gecede bir blackjack masası, saniyede 30 kare. Resimler Builds/dealer/*.png.
    public static partial class TableBetsGallery
    {
        const float DealerFrame = 1 / 30f;

        [MenuItem("Casino/Krupiye Filmi")] public static void DealerFilmed() => PlayGallery.Run("KRUPIYE", DealerFilm);

        static IEnumerator DealerFilm()
        {
            for (var e = Enter(); e.MoveNext();) yield return e.Current;
            System.IO.Directory.CreateDirectory("Builds/dealer"); Root.style.display = UnityEngine.UIElements.DisplayStyle.None; G.Find<CityNights>().Data.holiday = G.Night; // bayram: masa dolsun
            G.Core.seed = 771; Check(G.OpenNight(), "gece açılmadı: " + G.WhyClosed()); yield return 10;
            PlacedItem item = null; int Players(PlacedItem p) => Enumerable.Range(0, p.Bets.Count).Count(p.Bets.InHand);
            var tables = World.I.items.Values.Where(p => p.data.type == "blackjack").ToList();
            Sim.Speed = 2; while (G.Phase == Phase.Night && !(item = tables.FirstOrDefault(p => Players(p) >= 2))) yield return 1;
            Check(item, "iki oyunculu blackjack masası olmadı"); if (!item) yield break;
            Sim.Speed = 1; Time.captureDeltaTime = DealerFrame;
            float limit = G.Clock + 30; while (G.Phase == Phase.Night && G.Clock < limit && !(Players(item) >= 2 && item.Bets.Deal is { Playing: true } d && d.Time < .1f)) yield return 1;
            // dağıtma: art arda iki el
            for (int f = 0; f < 200; f++) { DealerClose(item, $"dealer/deal_{f:000}"); yield return 1; }
            // karma: masa beklerken. Oyuncular bahis koymasın diye masanın eli durur, krupiye yerindedir.
            var man = Crowd.I.all.FirstOrDefault(a => a && a.role == Role.Dealer && item.Bets.Deal != null && (a.transform.position - item.transform.position).magnitude < 1.6f * item.transform.lossyScale.x);
            Check(man, "krupiye bulunamadı");
            if (man)
            {
                var go = new GameObject("Hold").AddComponent<DealerHold>(); go.body = man.body; go.table = item;
                yield return 20;
                for (int f = 0; f < 110; f++) { DealerClose(item, $"dealer/mix_{f:000}", true); yield return 1; }
                Object.Destroy(go.gameObject);
            }
            Time.captureDeltaTime = 0; Root.style.display = UnityEngine.UIElements.DisplayStyle.Flex;
        }

        /// Krupiyeye "masa bekliyor" der; masanın kendi sözünden sonra, pozdan önce çalışır.
        [DefaultExecutionOrder(-50)]
        class DealerHold : MonoBehaviour
        {
            public PersonBody body; public PlacedItem table;
            void LateUpdate() { if (!body) return; if (body.TryGetComponent(out HandReach h)) h.enabled = false; body.act = Act.Deal; body.Table("blackjack", false, 1e9f, TableCards.Land, table.transform.position.y + .66f * table.transform.lossyScale.y, null, -1, table.transform.lossyScale.y); }
        }

        static void DealerClose(PlacedItem item, string name, bool hands = false)
        {
            const int w = 640, h = 440; var t = item.transform;
            var cam = new GameObject("DealerCamera").AddComponent<Camera>(); cam.CopyFrom(Camera.main);
            cam.orthographic = false; cam.fieldOfView = hands ? 20 : 46; cam.nearClipPlane = .2f; cam.farClipPlane = 60; cam.rect = new Rect(0, 0, 1, 1);
            var look = t.TransformPoint(new Vector3(0, .74f, hands ? .5f : .1f)); cam.transform.position = t.TransformPoint(hands ? new Vector3(.35f, 1.85f, -.75f) : new Vector3(.45f, 1.95f, -1.1f)); cam.transform.LookAt(look);
            var rt = new RenderTexture(w, h, 24); cam.targetTexture = rt; cam.Render(); var old = RenderTexture.active; RenderTexture.active = rt;
            var tex = new Texture2D(w, h, TextureFormat.RGB24, false); tex.ReadPixels(new Rect(0, 0, w, h), 0, 0); tex.Apply(); RenderTexture.active = old;
            System.IO.File.WriteAllBytes($"Builds/{name}.png", tex.EncodeToPNG()); cam.targetTexture = null; Object.Destroy(cam.gameObject); Object.Destroy(rt); Object.Destroy(tex);
        }
    }
}

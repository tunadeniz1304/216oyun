using System.Collections;
using System.IO;
using System.Linq;
using Casino.Tycoon;
using UnityEditor;
using UnityEngine;
using static Casino.EditorTools.PlayGallery;
using Object = UnityEngine.Object;

namespace Casino.EditorTools
{
    /// Kumarhanenin servis eşyaları (#1003): modeller yakından, girişteki döner kapı, gece şampanya servisi, çalan telefon ve piyano, rapordaki malzeme satırı.
    /// Resimler Builds/service_*.png. Komut satırından -quit olmadan çalıştırılır.
    public static class ServiceGallery
    {
        [MenuItem("Casino/Servis Galerisi")]
        public static void Run() => PlayGallery.Run("SERVICE", Walk);

        static Game G => Game.I;
        static World W => World.I;
        static PlacedItem Find(string key) => W.items.Values.FirstOrDefault(p => p.data.type == key);

        static void Close(string name, PlacedItem p, float size, float pitch, float yaw, float high)
        {
            const int w = 900;
            var cam = new GameObject("CloseCamera").AddComponent<Camera>();
            cam.CopyFrom(Camera.main);
            (cam.enabled, cam.rect, cam.orthographicSize) = (false, new Rect(0, 0, 1, 1), size);
            cam.transform.rotation = Quaternion.Euler(pitch, p.transform.eulerAngles.y + yaw, 0);
            cam.transform.position = p.transform.position + Vector3.up * high - cam.transform.forward * IsoCamera.Dist;
            cam.nearClipPlane = IsoCamera.Dist - 2.2f;
            var rt = new RenderTexture(w, w, 24) { antiAliasing = 4 };
            cam.targetTexture = rt;
            cam.Render();
            var old = RenderTexture.active;
            RenderTexture.active = rt;
            var tex = new Texture2D(w, w, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, w, w), 0, 0);
            RenderTexture.active = old;
            File.WriteAllBytes(Path.Combine(Directory.GetParent(Application.dataPath).FullName, "Builds", name + ".png"), tex.EncodeToPNG());
            cam.targetTexture = null;
            Object.Destroy(cam.gameObject);
            Object.Destroy(rt);
            Object.Destroy(tex);
        }

        static PlacedItem Put(string key, float x, float z, int rot = 0)
        {
            var d = Catalog.Get(key).NewData();
            (d.x, d.z, d.rot) = (x, z, rot);
            W.ClampToRoom(d);
            if (!W.CanPlace(d, out var why)) { Problems.Add($"{key} {x},{z}: {why}"); return null; }
            return W.Add(d);
        }

        static IEnumerator Walk()
        {
            GameRunner.I.StartNew();
            yield return 10;
            G.MoveIn(VenueDefs.Of(3).Make(), 0);
            yield return 2;
            IntroStage.I.End();
            G.Find<FirstNight>().Again(false);
            G.Set(Stat.Cash, 90000, "Test");
            G.Find<Renovation>().DoAll();
            yield return 10;
            Check(CasinoVenue.Furnish(G) == 0, "eşyaların hepsi sığmadı");
            yield return 20;
            // salonun ortasında yer açılır
            foreach (var i in W.items.Values.Where(i => !i.def.wall && Mathf.Abs(i.data.x) < 6 && i.data.z is > -2 and < 5).ToList()) W.Remove(i.data.id);
            yield return 5;
            var tower = Put(Service.Champagne, -4.6f, 1);
            var buffet = Put(Service.Buffet, -1.6f, 1);
            var phone = Put(Service.Phone, .8f, 1);
            var piano = Put(Service.Piano, 3, 1);
            Put("roulette", -2, 3.6f);
            var door = Put(Service.Door, 0, 0);
            var vip = Rooms.Area(RoomKind.Vip).Value;
            W.Remove(W.items.Values.First(i => i.data.type == "blackjack" && VipRoom.Holds(i.data)).data.id);
            PlacedItem cigars = null;
            var reasons = new System.Collections.Generic.HashSet<string>();
            foreach (int rot in new[] { 0, 90, 270, 180 })
                for (float z = vip.yMax - .3f; z > vip.yMin + .2f && !cigars; z -= .2f)
                    for (float x = vip.xMin + .3f; x < vip.xMax && !cigars; x += .2f)
                    {
                        var d = Catalog.Get(Service.Cigars).NewData();
                        (d.x, d.z, d.rot) = (x, z, rot);
                        if (W.CanPlace(d, out var why)) cigars = W.Add(d); else reasons.Add(why);
                    }
            Debug.Log($"SERVICE VIP oda {vip}, olmama nedenleri: {string.Join("; ", reasons)}");
            yield return 60;
            Check(cigars, "puro dolabına VIP odada yer yok");
            if (!tower || !buffet || !phone || !piano || !door || !cigars) yield break;
            Check(Mathf.Abs(door.data.x + W.data.room.w / 2 - .3f) < .01f && door.data.z == 0, "kapı girişe oturmadı");
            Check(!W.CanPlace(Catalog.Get(Service.Door).NewData(), out var one) && one.StartsWith("One"), "ikinci döner kapı: " + one);
            BuildController.I.Select(null);
            Close("service_tower", tower, .95f, 18, 24, .75f);
            Close("service_buffet", buffet, 1.2f, 20, 24, .7f);
            Close("service_phone", phone, .6f, 18, 20, .55f);
            Close("service_cigars", cigars, 1.05f, 14, 20, .9f);
            Close("service_door", door, 1.4f, 14, -60, 1.05f);
            Close("service_piano", piano, 1.3f, 24, 24, .7f);
            foreach (var p in new[] { cigars, buffet, door, piano })
            {
                BuildController.I.Select(p);
                yield return 20;
                Shot("service_card_" + p.data.type);
            }
            BuildController.I.Select(null);

            G.Set(Stat.Reputation, 90, "Test");
            G.Set(Stat.Trust, 90, "Test");
            G.Find<Events>().Data.waiting.Clear();
            G.Set(Stat.Heat, 0, "Test");
            yield return 10;
            Check(G.OpenNight(), "gece açılmadı: " + G.WhyClosed());
            yield return 5;
            var service = G.Find<Service>();
            var sim = G.Find<NightShift>().Sim;
            Debug.Log($"SERVICE plan: puro {sim.Plan.cigars}, kalış {sim.Plan.foodStay}, kapı {sim.Plan.doorSaves}, şampanya {sim.Plan.champagne}; balina {G.Find<Whales>().ComingIn:0.0} sn, haber {service.WhaleBooked}");
            IsoCamera.I.target = door.transform.position;
            IsoCamera.I.size = 3.2f;
            float turned = 0, last = door.Part(RevolvingDoor.Wings).localEulerAngles.y;
            bool shotDoor = false, shotToast = false;
            int glasses = 0, served = 0;
            while (G.Phase == Phase.Night && G.Clock < 60)
            {
                float now = door.Part(RevolvingDoor.Wings).localEulerAngles.y;
                turned += Mathf.Abs(Mathf.DeltaAngle(last, now));
                last = now;
                if (!shotDoor && turned > 200) { shotDoor = true; Shot("service_entrance"); }
                if (service.Served > served) { served = service.Served; }
                int up = Crowd.I.all.Count(a => a && a.body.HasGlass);
                glasses = Mathf.Max(glasses, up);
                if (!shotToast && served > 0 && G.Clock > 20) { shotToast = true; IsoCamera.I.target = tower.transform.position; IsoCamera.I.size = 4; yield return 15; Shot("service_night"); }
                yield return 1;
            }
            Debug.Log($"SERVICE gece: {sim.BigWins} büyük kazanç, {service.Served} servis, en çok {glasses} bardak, kapı {turned / 360:0.0} tur döndü");
            Check(service.Served > 0, "şampanya çıkmadı");
            Check(turned > 720, "kapı dönmedi");
            Check(sim.Guests.Any(g => g.treat > 0), "kimsenin keyfi artmadı");
            G.SkipNight();
            yield return 30;
            Shot("service_report");
            Check(G.Report.lines.Exists(l => l.why == Service.Food && Mathf.RoundToInt(l.amount) == -Service.FoodCost), "malzeme parası raporda yok");
        }
    }
}

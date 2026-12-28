using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Casino.Tycoon;
using UnityEditor;
using UnityEngine;
using static Casino.EditorTools.PlayGallery;

namespace Casino.EditorTools
{
    /// Kulübün ışıkları ve sisi (#996): gündüz, erken saat, kalabalık saat, Fewer flashes ve ışıklı/ışıksız kare süresi. Resimler Builds/lights_*.png.
    public static class ClubLightsGallery
    {
        [MenuItem("Casino/Kulüp Işıkları Galerisi")]
        public static void Run() => PlayGallery.Run("ISIK", Walk);

        static Game G => Game.I;
        static World W => World.I;
        static readonly Vector3 Middle = new(-2, 0, 0);

        static void Clear()
        {
            var ev = G.Find<Events>();
            while (ev.Card != null) { if (ev.Card.result == null && !ev.Card.stuck) ev.Pick(ev.TimeoutChoice.key); ev.Continue(); }
        }

        static void Put(string key, float x, float z, float rot = 0)
        {
            var d = Catalog.Get(key).NewData(); (d.x, d.z, d.rot) = (x, z, rot);
            if (!W.CanPlace(d, out var why)) { Check(false, $"{key} konamadı: {why}"); return; }
            W.Add(d);
        }

        static IEnumerator Until(float share)
        {
            Sim.Speed = 3;
            while (G.Clock < Tuning.NightLength * share && G.Phase == Phase.Night) { Clear(); yield return 1; }
            Sim.Speed = 1;
            for (int i = 0; i < 90; i++) { Clear(); yield return 1; }
        }

        static IEnumerator Walk()
        {
            QualitySettings.vSyncCount = 0; Application.targetFrameRate = -1;
            GameRunner.I.StartNew(); yield return 3;
            G.Find<Moving>().Jump(2); IntroStage.I.End(); G.Core.seed = 996; G.Find<Renovation>().DoAll();
            G.Set(Stat.Cash, 60000, "Test"); G.Set(Stat.Reputation, 70, "Test"); yield return 5;
            Settings.FewerFlashes = false;

            Put("dancepad", -2.1f, .2f);
            Put("discoball", -2.1f, -2.6f);
            Put("lasers", -2.1f, 3.2f);
            Put("smokemachine", -4.4f, 2.6f, 330);
            Put("bubblelamp", .6f, 3.2f);
            Put("lavalamp", .9f, .9f);
            Put("hilo", 4.2f, 0); Put("blackjack", 4.2f, -3.2f); Put("speakers", -5.2f, 3.4f);
            Check(VenueColours.Hang(G, "neonpalm", -1, -2.1f) == 0, "neon palmiye asılmadı");
            Check(VenueColours.Hang(G, "neonarrow", -1, 2.4f) == 0, "neon oklar asılmadı");
            var staff = G.Find<Staff>();
            foreach (var d in W.data.items.Where(i => i.type is "hilo" or "blackjack").ToList()) staff.Assign(staff.ForceHire(Role.Dealer), d.id);
            yield return 40;
            IsoCamera.I.target = Middle; IsoCamera.I.size = 5; yield return 80; Shot("lights_day"); yield return 2;

            // dükkân kartlarının resimleri yan yana
            var pics = ItemPacks.All.OfType<ClubLightPack>().Select(p => p.Key).ToList();
            for (int i = 0; i < 600 && !pics.All(ThumbStudio.Pics.ContainsKey); i++) yield return 1;
            foreach (var key in pics)
            {
                Check(ThumbStudio.Pics.TryGetValue(key, out var pic), key + ": dükkân resmi yok"); if (!pic) continue;
                System.IO.File.WriteAllBytes($"Builds/lights_card_{key}.png", pic.EncodeToPNG());
            }

            Clear(); Check(G.OpenNight(), "gece açılmadı: " + G.WhyClosed());
            for (var e = Until(.15f); e.MoveNext();) yield return e.Current;
            Check(!ClubLight.Peak(G), "erken saatte kalabalık sayıldı"); Shot("lights_early"); yield return 2;
            for (var e = Until(ClubLight.PeakFrom + .06f); e.MoveNext();) yield return e.Current;
            for (int i = 0; i < 300; i++) { Clear(); yield return 1; }
            var lights = Object.FindObjectsByType<ClubLight>();
            Check(ClubLight.Peak(G), "kalabalık saat değil"); Shot("lights_busy"); yield return 2;
            Debug.Log("ISIK gösterilen: " + string.Join(", ", lights.Select(l => $"{l.transform.parent.name} {l.Shown}")));
            foreach (var (name, at, size) in new[] { ("laser", new Vector3(-2.1f, 0, 2), 2.6f), ("tubes", new Vector3(.7f, 0, 2.4f), 1.8f), ("wall", new Vector3(-1, 1.2f, 5), 3f) })
            {
                IsoCamera.I.target = at; IsoCamera.I.size = size; yield return 70; Shot("lights_" + name); yield return 2;
            }
            IsoCamera.I.target = Middle; IsoCamera.I.size = 5; yield return 60;

            // aynı an, ışıklarla ve ışıksız: fark ışıkların bedeli
            Sim.Speed = 0;
            var shown = Object.FindObjectsByType<PlacedItem>().Where(p => ItemPacks.All.OfType<ClubLightPack>().Any(k => k.Key == p.data.type)).ToList();
            foreach (bool on in new[] { true, false, true, false }) // ilk ölçüm ısınmadan yavaş çıkar, o yüzden ikişer kez
            {
                foreach (var p in shown) p.gameObject.SetActive(on);
                for (var e = ClubGallery.Sample(on ? "ışıklar açık" : "ışıklar yok"); e.MoveNext();) yield return e.Current;
            }
            foreach (var p in shown) p.gameObject.SetActive(true);
            Sim.Speed = 1;

            Settings.FewerFlashes = true; yield return 60; Shot("lights_fewer"); Settings.FewerFlashes = false; yield return 2;
            for (var e = Until(ClubLight.PeakTo + .02f); e.MoveNext();) yield return e.Current;
            for (int i = 0; i < 200; i++) { Clear(); yield return 1; }
            Check(!ClubLight.Peak(G), "geç saatte kalabalık sayıldı"); Shot("lights_late");
        }
    }
}

using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Casino.Tycoon;
using UnityEditor;
using UnityEngine;
using static Casino.EditorTools.PlayGallery;

namespace Casino.EditorTools
{
    /// Müşteri ceketleri ve portre ışığı (#423): dolu kulüp ve kumarhane, Komiser Haydar'ın üç mekândaki portresi.
    /// Resimler Builds/jacket_*.png.
    public static class JacketGallery
    {
        static Game G => Game.I;
        static readonly List<(string where, Color32[] pixels)> faces = new();

        [MenuItem("Casino/Ceket ve Portre Galerisi")]
        public static void Run() => PlayGallery.Run("CEKET", Walk);
        static void Shot(string name) => PlayGallery.Shot("jacket_" + name);

        /// Yüzler oyun boyu saklanır, her çekim ayrı adla istenir.
        static void Face(string where)
        {
            var t = Portraits.Of("jacket " + where, () => Look.Of(Who.Haydar));
            File.WriteAllBytes(Path.Combine(Directory.GetParent(Application.dataPath).FullName, "Builds", $"jacket_haydar_{where}.png"), t.EncodeToPNG());
            faces.Add((where, t.GetPixels32()));
        }

        static IEnumerator Seconds(float s) { for (float t = Time.unscaledTime + s; Time.unscaledTime < t;) yield return 1; }

        /// Geceyi açar, 00:30'a kadar gelen kumarbazların renklerini sayar; resmi salon dolunca çeker.
        static IEnumerator Night(string name)
        {
            G.Set(Stat.Reputation, 90, "Test"); G.Find<Events>().Data.waiting.Clear(); yield return 20;
            Check(G.OpenNight(), "gece açılmadı: " + G.WhyClosed());
            for (var e = Seconds(1.6f); e.MoveNext();) yield return e.Current; // ışık geceye döner
            Face(name + "_night");
            Hud.I.SetSpeed(3);
            var seen = new Dictionary<Agent, Look>();
            while (G.Phase == Phase.Night && G.Minutes < 24 * 60 + 30)
            {
                foreach (var a in Crowd.I.all) if (!seen.ContainsKey(a)) seen[a] = a.GetComponent<PersonBody>().look;
                yield return 1;
            }
            Hud.I.SetSpeed(1); yield return 40;
            Shot(name);
            var gamblers = seen.Values.Where(l => l.guest == GuestType.Gambler && !l.Has(Gear.Tie)).ToList();
            var tones = gamblers.GroupBy(l => l.top).OrderByDescending(g => g.Count()).ToList();
            Debug.Log($"CEKET {name}: {gamblers.Count} kumarbaz, " + string.Join(", ", tones.Select(g => $"{g.Key} {g.Count()}")));
            Check(gamblers.Count >= 15, $"{name}: yalnız {gamblers.Count} kumarbaz");
            Check(tones.Count >= 4 && tones[0].Count() < gamblers.Count * .5f, $"{name}: kumarbazların {tones[0].Count()}/{gamblers.Count} kadarı {tones[0].Key}");
            IsoCamera.I.size = 4; yield return 40;
            Shot(name + "_near");
            G.SkipNight(); yield return 5;
            G.NextDay(); yield return 30;
        }

        static IEnumerator Walk()
        {
            faces.Clear();
            GameRunner.I.StartNew(); yield return 5;
            G.MoveIn(VenueDefs.Of(1).Make(), 1500); yield return 2;
            IntroStage.I.End(); G.Find<FirstNight>().Again(false);
            var d = Catalog.Get("hilo").NewData(); d.x = -1; d.z = .5f; World.I.Add(d);
            G.Find<Staff>().Assign(G.Find<Staff>().All[0], World.I.data.items[^1].id);
            for (var e = Seconds(1.6f); e.MoveNext();) yield return e.Current;
            Face("room_day");
            Check(G.OpenNight(), "gece açılmadı: " + G.WhyClosed());
            for (var e = Seconds(1.6f); e.MoveNext();) yield return e.Current;
            Face("room_night");
            var (sun, sky) = (RenderSettings.sun, RenderSettings.ambientSkyColor);
            Check(sun && sun.enabled, "salonun ışığı kapalı kaldı");
            G.LightsOff = true;
            for (var e = Seconds(1); e.MoveNext();) yield return e.Current;
            Face("room_dark");
            G.LightsOff = false;
            G.SkipNight(); yield return 5;
            G.NextDay(); yield return 5;

            foreach (int tier in new[] { 2, 3 })
            {
                string no = G.Find<Moving>().Jump(tier); Check(no == null, $"{tier}. mekâna geçilemedi: {no}"); yield return 2;
                IntroStage.I.End(); if (tier == 3) G.Find<Renovation>().DoAll();
                G.Set(Stat.Cash, 90000, "Test"); yield return 5;
                Check((tier == 2 ? ClubVenue.Furnish(G) : CasinoVenue.Furnish(G)) == 0, "eşyaların hepsi sığmadı");
                for (var e = Night(tier == 2 ? "club" : "casino"); e.MoveNext();) yield return e.Current;
            }

            var first = faces[0].pixels;
            foreach (var (where, pixels) in faces)
            {
                int most = 0;
                for (int i = 0; i < first.Length; i++) most = Mathf.Max(most, Mathf.Abs(first[i].r - pixels[i].r), Mathf.Abs(first[i].g - pixels[i].g), Mathf.Abs(first[i].b - pixels[i].b));
                Debug.Log($"CEKET portre {where}: en büyük renk farkı {most}");
                Check(most <= 2, $"Haydar {where} farklı renkte: {most}");
            }
        }
    }
}

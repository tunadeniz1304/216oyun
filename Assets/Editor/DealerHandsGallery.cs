using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Casino.Tycoon;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
using static Casino.EditorTools.PlayGallery;

namespace Casino.EditorTools
{
    /// Under and over 7, Sic Bo, Tombala ve Bingo'da eller (#1172): gerçek gecede birer el, kare kare. Resimler Builds/hands_*.png.
    public static class DealerHandsGallery
    {
        [MenuItem("Casino/Zar ve Tombala Elleri Galerisi")]
        public static void Run() => PlayGallery.Run("KRUPIYELER", Walk);

        static Game G => Game.I;
        static IsoCamera Cam => IsoCamera.I;
        static readonly string[] Games = { "overunder", "sicbo", "tombala", "bingo" };
        /// Tombala iki kez çekilir: kolu bir arkadaki sağ eliyle, bir öndeki sol eliyle çevirsin.
        const string Left = "tombalaleft";
        static readonly float[] At = { .3f, .7f, 1.1f, 1.7f, 2.3f };

        static IEnumerator Walk()
        {
            Size(960, 720);
            GameRunner.I.StartNew(); yield return 5;
            G.Find<Moving>().Jump(2); yield return 5; IntroStage.I.End();
            G.Find<FirstNight>().Again(false); G.Find<Renovation>().DoAll(); ClubVenue.Furnish(G); yield return 20;
            foreach (var p in World.I.items.Values.Where(p => HallPlan.Hall(World.I.data).Contains(new Vector2(p.data.x, p.data.z))).ToList()) World.I.Remove(p.data.id);
            // salon boş: masaların önünü kimse kapatmasın, krupiyeler oyuncunun karşısında dursun
            yield return 3;
            var tables = new Dictionary<string, PlacedItem>();
            foreach (var type in Games)
            {
                if (Put(type) is { } p) tables[type] = p;
                Check(tables.ContainsKey(type), type + " için yer yok");
            }
            G.Venue.hall = World.I.data; yield return 5;
            var staff = G.Find<Staff>();
            while (staff.All.Count(w => w.Role == Role.Dealer) < 4 && staff.ForceHire(Role.Dealer) != null) { }
            staff.FillTables(); G.Find<Tycoon.Events>().Data.waiting.Clear(); yield return 10;
            Root.style.display = DisplayStyle.None;
            bool look = Settings.CloseUps, calm = Effects.Fewer; Settings.CloseUps = false;
            Effects.Fewer = false; // sakin halde kafes ve bardak kımıldamaz
            Check(G.OpenNight(), "gece açılmadı: " + G.WhyClosed());
            var sim = G.Find<NightShift>().Sim; float next = 0; var seen = new HashSet<string>(); float limit = Time.realtimeSinceStartup + 240;
            while (G.Phase == Phase.Night && seen.Count < tables.Count + 1 && Time.realtimeSinceStartup < limit)
            {
                Sim.Speed = 2;
                if (G.Clock > next) { next = G.Clock + 4; sim.Bring(GuestType.Local, 5); }
                foreach (var (type, item) in tables.Concat(tables.Where(t => t.Key == "tombala").Select(t => new KeyValuePair<string, PlacedItem>(Left, t.Value))).ToList())
                {
                    int turner = type == Left ? 0 : 2; bool tombala = item.data.type == "tombala";
                    if (seen.Contains(type) || !item.Bets.HandPlaying || item.Bets.HandTime > .15f) continue;
                    // herkes yerine oturmuş olsun; tombalada kola yakın iki sandalyeden biri dolu olsun
                    if (item.seats.Where(s => s.IsStaff).Any(s => !s.user || !s.user.Using)) continue;
                    if (tombala && (!item.Bets.InHand(turner) || item.seats[turner].user is not { Seated: true } || turner == 0 && item.Bets.InHand(2))) continue;
                    seen.Add(type);
                    for (int i = 0; i < At.Length; i++)
                    {
                        Sim.Speed = 1; while (item.Bets.HandPlaying && item.Bets.HandTime < At[i]) yield return 1;
                        Sim.Speed = 0;
                        if (tombala && item.Bets.HandTime is > .35f and < TombalaRound.Turned)
                        {
                            int s = turner; var visual = item.transform.GetChild(0); var cage = visual.Find(TombalaRound.Cage);
                            float gap = item.seats[s].user && item.seats[s].user.TryGetComponent<HandReach>(out var h) ? (h.Palm - cage.TransformPoint(TombalaRound.TombalaGrip)).magnitude : 9;
                            Debug.Log($"KRUPIYELER kol {s}: {gap:F3} {item.Bets.HandTime:F2} {item.seats[s].user?.body.act} {item.seats[s].user?.body.Doing}"); Check(gap < .08f, $"el kolda değil: {gap:F3}");
                        }
                        foreach (var (name, yaw) in new[] { ("a", 20f), ("b", -45f) })
                        {
                            Cam.close = new CloseView { at = item.transform.TransformPoint(type == "bingo" ? new Vector3(1.1f, 1.1f, 1.95f) : new Vector3(0, .8f, .15f)), yaw = yaw, pitch = 28, size = type == "bingo" ? .8f : .7f }; Cam.closer = 1; yield return 3;
                            Shot($"hands_{type}_{i}{name}"); yield return 1;
                        }
                    }
                }
                yield return 1;
            }
            Sim.Speed = 1; Settings.CloseUps = look; Effects.Fewer = calm; Cam.closer = 0; Root.style.display = DisplayStyle.Flex;
            Check(seen.Count == Games.Length + 1, "eli görülmeyen oyun: " + string.Join(", ", Games.Except(seen)));
        }

        static PlacedItem Put(string type)
        {
            var d = Catalog.Get(type).NewData(); if (type == "overunder") d.rot = 270; /* krupiyesi kısa kenarda: yüzü bize dönsün */ var hall = HallPlan.Hall(World.I.data);
            for (float z = hall.yMax; z > hall.yMin; z -= .5f)
                for (float x = hall.xMin; x < hall.xMax; x += .5f) { (d.x, d.z) = (x, z); if (World.I.CanPlace(d, out _)) return World.I.Add(d); }
            return null;
        }
    }
}

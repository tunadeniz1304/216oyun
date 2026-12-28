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
    /// Yeni slot, video poker ve şans çarkı (#998): boş hâlleri, sonra gerçek misafirle birer kayıp ve kazanç. Resimler Builds/machine_*.png.
    public static class NewMachinesGallery
    {
        [MenuItem("Casino/Yeni Makineler Galerisi")]
        public static void Run() => PlayGallery.Run("MAKINE", Walk);

        static Game G => Game.I;
        static IsoCamera Cam => IsoCamera.I;

        static IEnumerator Walk()
        {
            GameRunner.I.StartNew(); yield return 5;
            G.Find<Moving>().Jump(2); yield return 5; IntroStage.I.End();
            G.Find<FirstNight>().Again(false); G.Find<Renovation>().DoAll(); ClubVenue.Furnish(G); yield return 20;
            // salonda yalnız bakılacak makineler dursun ki misafirler onlara otursun
            foreach (var p in World.I.items.Values.Where(p => p.data.type is "roulette" or "blackjack" or "hilo" or "barbut" or "rocket" or "mines" or "slot" or "videopoker" or "fortune").ToList()) World.I.Remove(p.data.id);
            yield return 3;
            var slot = Put("slot", 4); var poker = Enumerable.Range(0, 3).Select(_ => Put("videopoker")).ToList(); var wheel = Put("fortune");
            Check(slot && wheel && poker.All(p => p), "yer yok"); if (!slot || !wheel || poker.Any(p => !p)) yield break;
            G.Venue.hall = World.I.data; yield return 10;
            Root.style.display = DisplayStyle.None;

            Look(slot, 1.05f, 8, 14); yield return 25; Shot("machine_slot"); yield return 1;
            Look(slot, 1.25f, 35, 30); yield return 5; Shot("machine_slot_side"); yield return 1;
            slot.transform.Rotate(0, 180, 0); Look(slot, 1.25f, 205, 25); yield return 5; Shot("machine_slot_back"); yield return 1; slot.transform.Rotate(0, 180, 0);
            foreach (var p in poker) { int i = Shapes.ScreenLook(p.data) % 3; Look(p, 1.1f, 12, 14); yield return 5; Shot("machine_poker_" + i); yield return 1; }
            Look(wheel, 1.35f, 12, 14); yield return 5; Shot("machine_fortune"); yield return 1;
            Look(wheel, 1.5f, 40, 30); yield return 5; Shot("machine_fortune_side"); yield return 1;
            Cam.closer = 0; Cam.target = slot.transform.position; Cam.size = 4.5f; yield return 40; Shot("machine_hall"); yield return 1;

            bool look = Settings.CloseUps; Settings.CloseUps = false; // masaya inen kamera bu çekime karışmasın
            G.OpenNight(); Sim.Speed = 2;
            var seen = new HashSet<string>(); var sim = G.Find<NightShift>().Sim; float next = 0; int shown = -1; // kazanç ve kayıp ayrı ellerden
            while (G.Phase == Phase.Night && seen.Count < 6)
            {
                if (G.Clock > next) { next = G.Clock + 4; sim.Bring(GuestType.Local, 5); }
                foreach (var (name, item) in new[] { ("slot", slot) }.Concat(poker.Select(p => ("poker", p))))
                    for (int i = 0; i < item.Screens.Count; i++)
                    {
                        var s = item.Screens[i]; if (s.Round == null || !s.Told || s.Age < ScreenArt.End(s.Round) + .8f) continue;
                        string key = name + (s.Round.Won ? "_win" : "_loss"); if (!seen.Add(key)) continue;
                        for (var e = Result(item, s, key); e.MoveNext();) yield return e.Current;
                    }
                if (wheel.Bets?.Wheel is { Landed: true } w)
                {
                    var play = Enumerable.Range(0, wheel.Bets.Count).Where(wheel.Bets.InHand).ToList();
                    if (play.Count > 0) { string key = "fortune" + (play.Any(wheel.Bets.Won) && !seen.Contains("fortune_win") || play.All(wheel.Bets.Won) ? "_win" : "_loss"); if (key.EndsWith("loss") && w.Slice == shown) { yield return 1; continue; } shown = w.Slice; if (seen.Add(key)) { Look(wheel, 1.35f, 14, 22); yield return 1; Shot("machine_" + key); Debug.Log($"MAKINE {key}: gelen {w.Value}, ışık {w.Lit}"); yield return 1; } }
                }
                yield return 1;
            }
            Debug.Log("MAKINE görülen: " + string.Join(", ", seen.OrderBy(k => k)));
            Check(seen.Count == 6, "eksik sonuç: " + string.Join(", ", seen));
            Settings.CloseUps = look; Cam.closer = 0; Root.style.display = DisplayStyle.Flex;
        }

        static IEnumerator Result(PlacedItem item, MachineScreen s, string key)
        {
            int speed = Sim.Speed; Sim.Speed = 0;
            var f = ScreenArt.Frame(item.data.type); var at = s.transform.TransformPoint(f.at);
            Cam.close = new CloseView { at = at, yaw = item.transform.eulerAngles.y + 24, pitch = 34, size = .55f }; Cam.closer = 1; yield return 3;
            Shot("machine_" + key); Debug.Log($"MAKINE {key}: {s.Round.GetType().Name}"); yield return 1; Sim.Speed = speed;
        }

        static void Look(PlacedItem p, float size, float yaw, float pitch)
        {
            Cam.close = new CloseView { at = p.transform.position + Vector3.up * .95f, yaw = p.transform.eulerAngles.y + yaw, pitch = pitch, size = size }; Cam.closer = 1;
        }

        static PlacedItem Put(string type, int game = -1)
        {
            var d = Catalog.Get(type).NewData(); if (game >= 0) d.variant = game;
            // salonun açık ortası: önü boş kalsın
            var hall = HallPlan.Hall(World.I.data);
            for (float z = hall.center.y + 1; z > hall.yMin + 1; z -= .5f)
                for (float x = hall.center.x - 4; x < hall.xMax - 1; x += .25f) { (d.x, d.z) = (x, z); if (World.I.CanPlace(d, out _)) return World.I.Add(d); }
            return ItemShop.FindSpot(World.I, d) ? World.I.Add(d) : null;
        }
    }
}

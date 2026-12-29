using System.Collections;
using System.Linq;
using Casino.Tycoon;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
using static Casino.EditorTools.PlayGallery;

namespace Casino.EditorTools
{
    /// Veda gecesi (#942): F1'in "Go to night 60" yolundan kariyer sayfası, son gece, sahne, eski tanıdıklar, plaka ve devam. Resimler Builds/last_*.png.
    public static class LastCallGallery
    {
        [MenuItem("Casino/Veda Gecesi Galerisi")]
        public static void Run() => PlayGallery.Run("VEDA", Walk);

        static Game G => Game.I;
        static VisualElement Page => Root.Q(className: "career");
        static VisualElement Button(string text) => Page?.Q(className: "cr-buttons").Query(className: "paper-btn").ToList().Find(b => b.Q<Label>()?.text == text);

        /// Açılan kart en sakin seçenekle kapanır.
        static void Clear()
        {
            var events = G.Find<Tycoon.Events>();
            while (events.Card != null)
            {
                var open = events.Card.result == null ? events.Card.choices.LastOrDefault(c => c.why == null) : null;
                if (open != null) events.Pick(open.key);
                events.Continue();
            }
        }

        static IEnumerable Night()
        {
            for (int i = 0; i < 50 && !G.SkipNight(); i++) { Clear(); yield return 1; }
            yield return 40; Clear();
            Click(Root.Q(className: "rp-next")); yield return 30;
        }

        static IEnumerator Walk()
        {
            GameRunner.I.StartNew(); yield return 10;
            foreach (int tier in new[] { 1, 3 })
            {
                if (tier == 1) { KeepCard = true; G.MoveIn(VenueDefs.Of(1).Make(), 1500); yield return 5; if (IntroStage.I) IntroStage.I.End(); G.Find<Renovation>().DoAll(); }
                else { GameRunner.I.StartNew(); yield return 10; Check(G.Find<Moving>().Jump(3) == null, "mekâna geçilemedi"); yield return 5; IntroStage.I.End(); }
                G.Find<FirstNight>().Again(false); G.Find<FirstNight>().EndTour(); G.Set(Stat.Cash, 200000, "Test"); yield return 5;
                if (tier == 1) { var d = Catalog.Get("hilo").NewData(); (d.x, d.z) = (-1, .5f); World.I.Add(d); G.Find<Staff>().Assign(G.Find<Staff>().All[0], World.I.data.items[^1].id); }
                else CasinoVenue.Furnish(G);
                yield return 20;
                foreach (var e in Night()) yield return e; Clear();
                if (tier == 3) { var staff = G.Find<Staff>(); staff.Fire(staff.All.Last(w => w.Role == Role.Waiter || w.Role == Role.Guard || w.Role == Role.Dealer)); }
                G.Find<CareerBook>().JumpTo(Tuning.Nights); yield return 5;
                foreach (var e in Night()) yield return e;
                Check(Button("Last call") != null && Button("Keep playing") != null && Button("Main menu") != null, $"{tier}: kariyer sayfasında üç düğme yok");
                // vazgeçmeden önce sorar, "Go back" sayfayı olduğu gibi bırakır (#1155)
                Click(Button("Keep playing")); yield return 10;
                Check(Root.Q(className: "sv-confirm") != null && G.Phase == Phase.Over, $"{tier}: Keep playing sormadan geçti");
                Shot($"last_{tier}_skip"); yield return 2;
                Click(Root.Q(className: "sv-cancel")); yield return 5;
                Check(Root.Q(className: "sv-confirm") == null && Button("Last call") != null, $"{tier}: Go back sayfaya dönmedi");
                Shot($"last_{tier}_page"); yield return 2;
                Click(Button("Last call")); yield return 30; Clear();
                Check(G.Phase == Phase.Day && G.Night == 61, $"{tier}: veda günü açılmadı: {G.Phase} {G.Night}");
                Shot($"last_{tier}_day"); yield return 2; Clear();
                if (tier == 1) foreach (var w in G.Find<Staff>().All.ToList()) if (w.table == 0) G.Find<Staff>().Assign(w, World.I.data.items.First(i => i.type == "hilo").id);
                KeepStory = true;
                Check(G.OpenNight(), "gece açılmadı: " + G.WhyClosed());
                Check(SceneStage.I.Playing && SceneStage.I.Key == Moments.LastScene, $"{tier}: Necmi'nin sahnesi oynamıyor");
                int seen = -1;
                while (SceneStage.I.Playing)
                {
                    if (SceneStage.I.BeatNow != seen)
                    {
                        seen = SceneStage.I.BeatNow;
                        for (float t = Time.unscaledTime + 1.5f; Time.unscaledTime < t;) yield return 1;
                        Shot($"last_{tier}_scene{seen}");
                    }
                    yield return 1;
                }
                KeepStory = false;
                Check(seen == 2, $"{tier}: sahnenin {seen + 1} parçası oynadı");
                var sim = G.Find<NightShift>().Sim; var floor = G.Find<NightFloor>();
                for (int i = 0; i < 900 && G.Phase == Phase.Night; i++) { Clear(); if (sim.Time > 12) break; yield return 1; }
                var friends = sim.Guests.Where(g => g.old != null).ToList();
                Check(friends.Count is 2 or 3 && friends.All(g => floor.BodyOf(g)), $"{tier}: {friends.Count} tanıdık geldi");
                foreach (var g in friends)
                {
                    var card = Open(g, floor);
                    yield return 5;
                    Check(card()?.Q<Label>(className: "side-title")?.text == g.old.name, $"{tier}: kartta {g.old.name} yazmıyor");
                    Shot($"last_{tier}_card_{(g.old.hasan ? "hasan" : g.no.ToString())}"); yield return 2;
                    G.Click(floor.BodyOf(g)); yield return 3;
                    Debug.Log($"VEDA {tier}: {g.old.name}, {g.old.past}");
                }
                for (int i = 0; i < 6000 && G.Phase is Phase.Night or Phase.Closing; i++) { Clear(); G.Tick(.05f); if (i % 40 == 0) yield return 1; }
                yield return 40; Clear();
                Check(sim.Guests.Where(g => g.old is { hasan: true }).All(g => g.hands == 0), $"{tier}: Hasan Amca oynadı");
                Check(G.Report.good.Count(l => l.EndsWith("came back for the last call.")) == 1, $"{tier}: raporda satır yok");
                Shot($"last_{tier}_report"); yield return 2;
                Click(Root.Q(className: "rp-next")); yield return 30;
                Check(Button("Last call") == null && Button("Keep playing") != null, $"{tier}: düğme ikinci kez çıktı");
                Shot($"last_{tier}_sealed"); yield return 2;
                Click(Button("Keep playing")); yield return 60; Clear();
                Check(G.Phase == Phase.Day && G.Night == 62 && G.Core.endless, $"{tier}: oyun sürmedi");
                for (int i = 0; i < 200 && !Wall; i++) { Clear(); yield return 1; }
                Check(Wall, $"{tier}: plaka asılmadı"); if (!Wall) continue;
                var m = G.Find<Memories>(); for (int n = 41; n < 47; n++) { G.Core.night = n; m.Remember(n % 2 == 0 ? Memories.Raid : Memories.BurstPipe); } G.Core.night = 62; yield return 5;
                Root.style.display = DisplayStyle.None;
                var at = Wall.transform.position; var f = IsoCamera.I.cam.transform.forward; at -= f * (at.y / f.y);
                IsoCamera.I.target = at; IsoCamera.I.size = 4; yield return 60; Shot($"last_{tier}_wall"); yield return 2;
                IsoCamera.I.target = at; IsoCamera.I.size = 1.6f; yield return 60; Shot($"last_{tier}_wall_near"); yield return 2;
                Root.style.display = DisplayStyle.Flex;
            }
        }

        static PlacedItem Wall => World.I.items.Values.FirstOrDefault(i => i.data.type == Trophies.Memories);
        static System.Func<VisualElement> Open(Guest g, NightFloor floor) { G.Click(floor.BodyOf(g)); return () => Root.Q("GuestPanel"); }
    }
}

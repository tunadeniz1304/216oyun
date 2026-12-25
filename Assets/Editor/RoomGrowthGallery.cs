using System.Collections;
using System.Linq;
using Casino.Tycoon;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
using static Casino.EditorTools.PlayGallery;

namespace Casino.EditorTools
{
    /// Parseller, oda basamakları ve yıldızlar (#684): üç mekânda pencereden alır, önce ve sonra çeker, geceyi oynatır, kaydedip açar.
    /// Resimler Builds/grow_*.png. HE_LARGE=1 ile büyük yazıda da koşar.
    public static class RoomGrowthGallery
    {
        const int Quiet = 45;
        static Game G => Game.I;
        static World W => World.I;

        [MenuItem("Casino/Büyüyen Odalar Galerisi")]
        public static void Run() => PlayGallery.Run("BUYUME", Walk);

        static VisualElement Card(Parcel p) => Root.Q("parcel-" + p);
        static void Over(VisualElement e) { using var move = PointerEnterEvent.GetPooled(); move.target = e; e.SendEvent(move); }
        static void See(VisualElement e) { for (var v = e?.parent; v != null; v = v.parent) if (v is ScrollView s) { s.ScrollTo(e); return; } }
        static void Near(RoomKind kind, float size) { var a = Rooms.Area(kind).Value; IsoCamera.I.target = new Vector3(a.center.x, 0, a.yMax - .6f); IsoCamera.I.size = size; }

        static IEnumerator Walk()
        {
            foreach (int tier in new[] { 1, 2, 3 })
            {
                GameRunner.I.StartNew(); yield return 5;
                if (tier == 1) { G.MoveIn(VenueDefs.Of(1).Make(), 1500); while (VenueIntro.Playing) { IntroStage.I.Skip(); yield return 1; } }
                else { G.Find<Moving>().Jump(tier); IntroStage.I.End(); }
                G.Find<FirstNight>().Again(false);
                G.Core.seed = 684; G.Set(Stat.Cash, 900000, "Test"); yield return 5;
                G.Find<Renovation>().DoAll(); yield return 5;
                if (tier == 1) G.Find<Rooms>().OpenAll();
                else Check((tier == 2 ? ClubVenue.Furnish(G) : CasinoVenue.Furnish(G)) == 0, "eşyaların hepsi sığmadı");
                yield return 10;
                IsoCamera.I.Frame(); yield return Quiet; Shot($"grow_t{tier}_1_before");

                // ---------- parseller ----------
                Click(MenuButton("Rooms")); yield return 20;
                Shot($"grow_t{tier}_2_window");
                foreach (var p in Rooms.Parcels)
                {
                    See(Card(p.kind)); Over(Card(p.kind)); yield return 5;
                    if (p.kind != Parcel.Yard) Shot($"grow_t{tier}_3_{p.kind}_hover");
                    int cash = G.Cash;
                    Click(Card(p.kind).Q(className: "rooms-buy")); yield return 4;
                    Check(!Rooms.Owns(p.kind) && G.Cash == cash, $"{tier}: {p.name} tek tıkla alındı");
                    string why = G.Find<Rooms>().WhyNot(p.kind);
                    Click(Card(p.kind).Q(className: "rooms-buy")); yield return 6;
                    Check(Rooms.Owns(p.kind), $"{tier}: {p.name} alınamadı: {why}");
                }
                See(Card(Parcel.Shop)); yield return 5; Shot($"grow_t{tier}_4_parcels");

                // ---------- basamaklar ----------
                var first = Rooms.Owned.First(r => Rooms.NextStep(r.kind) != null);
                for (int i = 0; i < 2; i++)
                {
                    var up = Root.Q(className: "rooms-up"); See(up); yield return 4;
                    Click(up); yield return 4;
                    if (i == 0) Shot($"grow_t{tier}_5_step_ask");
                    Click(Root.Q(className: "rooms-up")); yield return 6;
                }
                Check(Rooms.Owned.Any(r => Rooms.LevelOf(r.kind) > 1), $"{tier}: basamak alınamadı");
                while (G.Find<Rooms>().RaiseAll()) yield return 2;
                TycoonHud.I.CloseWindow(); yield return 3; Click(MenuButton("Rooms")); yield return 15;
                Shot($"grow_t{tier}_6_top");
                TycoonHud.I.CloseWindow();
                foreach (var p in W.items.Values) if (!W.CanPlace(p.data, out var why, false)) Problems.Add($"{tier}: {p.data.type} artık duramıyor: {why}");
                IsoCamera.I.Frame(); yield return Quiet; Shot($"grow_t{tier}_7_after");
                bool texts = CheckText; CheckText = false; Root.style.display = DisplayStyle.None; // gizli yazı ölçülmez
                foreach (var r in Rooms.Owned.ToList())
                {
                    if (Rooms.Area(r.kind) == null) continue;
                    Near(r.kind, 2.6f); yield return Quiet; Shot($"grow_t{tier}_8_{r.kind.ToString().ToLowerInvariant()}");
                }
                IsoCamera.I.Turn(2); Near(RoomKind.Bar, 2.6f); yield return Quiet; Shot($"grow_t{tier}_8_bar_back"); IsoCamera.I.Turn(2); yield return Quiet;
                Root.style.display = DisplayStyle.Flex; CheckText = texts;

                // ---------- gece ve kayıttan devam ----------
                G.Find<Events>().Data.waiting.Clear();
                if (tier > 1)
                {
                    Check(G.OpenNight(), "gece açılmadı: " + G.WhyClosed()); Hud.I.SetSpeed(3);
                    for (float end = Time.realtimeSinceStartup + 25; Time.realtimeSinceStartup < end && G.Phase == Phase.Night && G.Clock < 40;) yield return 1;
                    IsoCamera.I.Frame(); yield return Quiet; Shot($"grow_t{tier}_9_night");
                    G.SkipNight(); yield return 5; G.NextDay(); yield return 30;
                }
                var was = (W.data.room.w, HallPlan.DepthOf(W.data), Rooms.Rent, Rooms.LevelOf(RoomKind.Bar));
                // F1 düzenindeki kısa masalar kayıt açılınca standart boya döner ve sığmazsa satılır (FixedSize); onlar sayılmaz
                var had = W.items.Values.Where(p => Mathf.Approximately(p.data.len, Catalog.Get(p.data.type).NewData().len)).Select(p => $"{p.data.type}#{p.data.id}").ToList();
                GameRunner.I.ToMenu(); yield return 10;
                GameRunner.I.Continue(); yield return 40;
                var now = (W.data.room.w, HallPlan.DepthOf(W.data), Rooms.Rent, Rooms.LevelOf(RoomKind.Bar));
                var lost = had.Where(h => !W.items.Values.Any(p => h == $"{p.data.type}#{p.data.id}")).ToList();
                Check(was == now && lost.Count == 0, $"{tier}: kayıttan sonra değişti: {was} {now}; eksik: " + string.Join(", ", lost));
                Shot($"grow_t{tier}_10_loaded");
                GameRunner.I.ToMenu(); yield return 10;
            }
        }
    }
}

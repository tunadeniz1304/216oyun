using System.Collections;
using System.Linq;
using Casino.Tycoon;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
using static Casino.EditorTools.PlayGallery;

namespace Casino.EditorTools
{
    /// Mekâna göre tuvalet, VIP odası ve kasa odası (#554): her biri oyun mesafesinden ve yakından, gündüz ve gece.
    /// Resimler Builds/looks_*.png. Komut satırından -quit olmadan çalıştırılır.
    public static class RoomLooksGallery
    {
        const int Quiet = 60;
        static Game G => Game.I;
        static World W => World.I;

        [MenuItem("Casino/Oda Görünüşleri Galerisi")]
        public static void Run() => PlayGallery.Run("ODAGORUNUS", Walk);

        static IEnumerator Walk()
        {
            foreach (int tier in new[] { 1, 2, 3 })
            {
                GameRunner.I.StartNew(); yield return 5;
                if (tier == 1) { G.MoveIn(VenueDefs.Of(1).Make(), 1500); while (VenueIntro.Playing) { IntroStage.I.Skip(); yield return 1; } }
                else { G.Find<Moving>().Jump(tier); IntroStage.I.End(); }
                G.Core.seed = 554; G.Set(Stat.Cash, 200000, "Test"); yield return 5;
                G.Find<Renovation>().DoAll(); yield return 5;
                if (tier == 1)
                {
                    G.Find<Rooms>().OpenAll(); yield return 5;
                    var r = Rooms.Area(RoomKind.Toilet).Value;
                    foreach (var (variant, z) in new[] { (1, .5f), (1, 1.55f), (0, 2.6f) })
                    {
                        var d = Catalog.Get("wc").NewData(); (d.variant, d.x, d.z, d.rot) = (variant, r.xMax - .4f, r.yMin + z, 90);
                        W.ClampToRoom(d); Check(W.CanPlace(d, out var why), "lavabo sığmadı: " + why); W.Add(d);
                    }
                    var table = Catalog.Get("hilo").NewData(); (table.x, table.z) = (-1.6f, 1.2f); yield return 1; int id = W.Add(table).data.id;
                    G.Find<Staff>().Assign(G.Find<Staff>().ForceHire(Role.Dealer), id);
                }
                else Check((tier == 2 ? ClubVenue.Furnish(G) : CasinoVenue.Furnish(G)) == 0, "eşyaların hepsi sığmadı");
                foreach (bool night in new[] { false, true })
                {
                    Root.style.display = DisplayStyle.Flex;
                    string when = night ? "night" : "day";
                    if (night)
                    {
                        G.Find<Events>().Data.waiting.Clear(); G.Set(Stat.Reputation, 80, "Test"); G.Set(Stat.Cash, 60000, "Test");
                        Check(G.OpenNight(), "gece açılmadı: " + G.WhyClosed()); Hud.I.SetSpeed(1);
                        while (G.Clock < 18 && G.Phase == Phase.Night) yield return 1;
                    }
                    IsoCamera.I.Frame(); yield return Quiet; PlayGallery.Shot($"looks_t{tier}_{when}");
                    Root.style.display = DisplayStyle.None; // yakın çekimde düğmeler odayı örtmesin
                    foreach (var kind in new[] { RoomKind.Toilet, RoomKind.Vip, RoomKind.Vault })
                    {
                        if (Rooms.Area(kind) is not { } a) continue;
                        IsoCamera.I.target = new Vector3(a.center.x, 0, a.center.y + .3f); IsoCamera.I.size = kind == RoomKind.Vip ? 3 : 2.2f;
                        yield return Quiet; PlayGallery.Shot($"looks_t{tier}_{when}_{kind.ToString().ToLowerInvariant()}");
                        if (night) continue;
                        IsoCamera.I.Turn(2); yield return Quiet; PlayGallery.Shot($"looks_t{tier}_{when}_{kind.ToString().ToLowerInvariant()}_back"); IsoCamera.I.Turn(2); yield return Quiet;
                    }
                }
                Root.style.display = DisplayStyle.Flex;
                GameRunner.I.ToMenu(); yield return 10;
            }
        }
    }
}

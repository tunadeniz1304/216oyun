using System.Collections;
using System.Linq;
using Casino.Tycoon;
using UnityEditor;
using UnityEngine;
using static Casino.EditorTools.PlayGallery;

namespace Casino.EditorTools
{
    /// Hi-Lo ve barbutun eli (#507): gerçek gecede bir kazanan, bir de herkesin kaybettiği el; bahis, atış, sonuç ve ödeme kare kare. Tea: çay ocağının rafları.
    /// Resimler Builds/throw_*.png ve Builds/tea_*.png.
    public static partial class TableBetsGallery
    {
        /// Karelerin anı, elin başından (saniye): bahis, atış, sonuç, ödeme, yeni bahis.
        static readonly float[] At = { 0, .25f, .5f, .7f, .9f, 1.15f, 1.45f, 1.8f, 2f, 2.15f, 2.3f, 2.9f };

        [MenuItem("Casino/Hi-Lo Filmi")] public static void HiLoFilm() => PlayGallery.Run("ATIS", () => Throws("hilo"));
        [MenuItem("Casino/Barbut Filmi")] public static void BarbutFilm() => PlayGallery.Run("ATIS", () => Throws("barbut"));

        static IEnumerator Throws(string type)
        {
            for (var e = Enter(); e.MoveNext();) yield return e.Current;
            Size(960, 540); Root.style.display = UnityEngine.UIElements.DisplayStyle.None; G.Find<CityNights>().Data.holiday = G.Night; // bayram: masalar dolsun
            G.Core.seed = 507; Check(G.OpenNight(), "gece açılmadı: " + G.WhyClosed()); yield return 10;
            var item = World.I.items.Values.First(p => p.data.type == type && p.data.rot == 0); var b = item.Bets; var seats = Enumerable.Range(0, b.Count).ToArray();
            Sim.Speed = 3; while (G.Phase == Phase.Night && seats.Count(b.Shown) < 3) yield return 1;
            Sim.Speed = 1; int turn = type == "hilo" ? 2 : 1; IsoCamera.I.Turn(turn); Near(item, .85f); IsoCamera.I.target += Quaternion.Euler(0, IsoCamera.I.Yaw, 0) * Vector3.forward * 1.05f; // krupiyenin tarafından: oturanların başı masayı örtmesin
            for (float end = Time.realtimeSinceStartup + 1.5f; Time.realtimeSinceStartup < end;) yield return 1;
            bool[] done = new bool[2]; // kazanan var, herkes kaybetti
            while (G.Phase == Phase.Night && !(done[0] && done[1]))
            {
                Sim.Speed = 3; while (G.Phase == Phase.Night && b.Toss.Playing) yield return 1;
                while (G.Phase == Phase.Night && !b.Toss.Playing) yield return 1; Sim.Speed = 1;
                int kind = seats.Any(i => b.InHand(i) && b.Won(i)) ? 0 : 1; if (G.Phase != Phase.Night || done[kind] || seats.Count(b.InHand) < 2) continue;
                done[kind] = true; float start = G.Clock; var play = seats.Where(b.InHand).ToArray(); var won = play.Where(b.Won).ToArray();
                for (int i = 0; i < At.Length; i++) { while (G.Clock < start + At[i]) yield return 1; PlayGallery.Shot($"throw_{type}_{(kind == 0 ? "win" : "lose")}_{i:00}"); }
                int side = System.Math.Sign(b.Toss.Number - 7); Check(kind == 0 ? side != 0 : won.Length == 0, $"{type}: sonuç {b.Toss.Number}, kazanan {won.Length}");
                Debug.Log($"ATIS {type} {(kind == 0 ? "kazanan" : "kaybeden")} el: {b.Toss.Number}, oynayan {play.Length}, kazanan {won.Length}");
            }
            Check(done[0] && done[1], type + ": iki el çekilemedi");
            IsoCamera.I.Turn(-turn); Near(item, 4.5f); for (float end = Time.realtimeSinceStartup + 1.5f; Time.realtimeSinceStartup < end;) yield return 1;
            while (G.Phase == Phase.Night && !b.Toss.Landed) yield return 1; PlayGallery.Shot($"throw_{type}_far");
        }
    }
}

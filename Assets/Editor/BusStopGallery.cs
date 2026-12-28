using System.Collections;
using System.Linq;
using Casino.Tycoon;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
using static Casino.EditorTools.PlayGallery;

namespace Casino.EditorTools
{
    /// 1. mekânın durağı (#925): müşteri iner, biner; kapanışta son müşteriler ve personel gider. Resimler Builds/stop_*.png.
    public static class BusStopGallery
    {
        [MenuItem("Casino/Durak Galerisi")]
        public static void Run() => PlayGallery.Run("DURAK", Walk);

        static Game G => Game.I;
        static StreetLife Life => Surroundings.I.Life;
        static void Clear()
        {
            var ev = G.Find<Events>();
            while (ev.Card != null) { if (ev.Card.result == null && !ev.Card.stuck) ev.Pick(ev.TimeoutChoice.key); ev.Continue(); }
        }
        static void Look(float size) { float x = HallPlan.DoorX(World.I.data); IsoCamera.I.target = new Vector3(x - 1, 0, -1); IsoCamera.I.size = size; }
        static int Staff => Crowd.I.all.Count(a => a && a.worker != null);

        static IEnumerator Walk()
        {
            GameRunner.I.StartNew(); yield return 5;
            G.MoveIn(VenueDefs.Of(1).Make(), 1500); while (VenueIntro.Playing) { IntroStage.I.Skip(); yield return 1; }
            IntroStage.I.End(); G.Find<FirstNight>().Again(false); G.Find<Renovation>().DoAll(); CasinoVenue.Furnish(G);
            G.Set(Stat.Cash, 90000, "Test"); G.Set(Stat.Reputation, 70, "Test"); var staff = G.Find<Staff>();
            foreach (var r in new[] { Role.Guard, Role.Waiter, Role.Bartender }) if (!staff.Has(r)) staff.ForceHire(r);
            yield return 30;
            var root = Hud.I.GetComponent<UIDocument>().rootVisualElement;
            for (int night = 0; night < 5; night++) // son üçü yalnız kapanış süresi içindir
            {
                bool click = night == 1; string n = click ? "rain" : night == 0 ? "dry" : "more" + night;
                Clear(); Check(G.OpenNight(), "gece açılmadı " + G.WhyClosed()); Hud.I.SetSpeed(1); if (click) Rain.Force = Sky.Rain;
                root.style.display = DisplayStyle.None; int from = Life.GotOut; bool wide = false, off = false, on = false, patrol = false;
                while (G.Phase == Phase.Night)
                {
                    Clear(); Look(5.5f);
                    if (!wide && Life.AtStop) { IsoCamera.I.Frame(); yield return 20; Shot($"stop_{n}_0_wide"); yield return 2; wide = true; }
                    if (!off && Life.AtStop && Life.GotOut >= from + 2) { yield return 25; Shot($"stop_{n}_1_off"); yield return 2; off = true; }
                    if (!on && Life.InLine >= 2) { yield return 30; Look(5.5f); Shot($"stop_{n}_2_line"); yield return 2; on = true; for (int i = 0; i < 900 && !Life.AtStop; i++) { Clear(); yield return 1; } yield return 45; Shot($"stop_{n}_3_on"); yield return 2; }
                    if (!patrol && Life.AtStop && !Street.I.Busy && G.Clock > 20) { Street.I.Send(true, 3); patrol = true; for (int i = 0; i < 700 && Street.I.Busy && Mathf.Abs(Street.I.Z + 3) > .4f; i++) { Clear(); yield return 1; } Look(5.5f); Shot($"stop_{n}_4_patrol"); yield return 2; }
                    yield return 1;
                }
                Debug.Log($"DURAK {n}: inen {Life.GotOut - from}, binen {Life.Boarded}, kalkan {Life.Departed}, {G.Phase}");
                Check(Life.GotOut > from + 3, n + ": kimse inmedi"); Check(Life.Boarded > 0, n + ": kimse binmedi");
                float start = G.Clock; int people = Staff, gone = Life.Departed, sat = Life.Boarded; Look(5.5f);
                for (int i = 0; i < 70; i++) yield return 1;
                Shot($"stop_{n}_5_closing"); yield return 2;
                if (click) ((ClosingLights)typeof(GameRunner).GetField("closing", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).GetValue(GameRunner.I)).Skip(); // salona tıklamak
                while (G.Phase == Phase.Closing) yield return 1;
                float took = G.Clock - start; Check(G.Phase == Phase.Report && took < (click ? 2 : Tuning.ClosingLimit + .5f), $"{n}: kapanış {took:0.0}");
                float t0 = Time.time; root.style.display = DisplayStyle.Flex; yield return 30; IsoCamera.I.Frame(); yield return 10; Shot($"stop_{n}_5_report"); yield return 2; root.style.display = DisplayStyle.None; Look(5.5f);
                bool a = false; int most = 0;
                while (Time.time < t0 + 45 && (Staff > 0 || Life.AtStop || Life.InLine > 0 || Life.Callers > 0)) { most = Mathf.Max(most, Life.InLine); if (!a && Life.AtStop && Life.Boarded > sat + 1) { yield return 10; Shot($"stop_{n}_6_home"); yield return 2; a = true; } yield return 1; }
                Debug.Log($"DURAK {n} kapanış {took:0.0} sn, personel {people} -> {Staff}, binen {Life.Boarded - sat}, kalkan {Life.Departed - gone}, en çok bekleyen {most}, rapordan sonra {Time.time - t0:0.0} sn");
                Check(Staff == 0, n + ": personel gitmedi"); Check(Life.Boarded - sat >= people - 1, n + ": personel binmedi"); Check(Life.Departed > gone, n + ": araç kalkmadı"); Check(G.Phase == Phase.Report, n + ": rapor kapandı");
                Shot($"stop_{n}_7_empty"); yield return 2; root.style.display = DisplayStyle.Flex;
                G.NextDay(); yield return 30; if (G.Phase != Phase.Day) { Debug.Log($"DURAK {n}: sabah {G.Phase}"); G.CloseMap(); yield return 30; }
                Clear(); Check(Staff == staff.All.Count(), $"{n}: sabah {Staff} beden, {staff.All.Count()} çalışan"); if (click) Rain.Force = null;
            }
        }
    }
}

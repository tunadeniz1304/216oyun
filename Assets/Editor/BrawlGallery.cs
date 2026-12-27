using System.Collections;
using System.Linq;
using Casino.Tycoon;
using UnityEditor;
using UnityEngine;
using static Casino.EditorTools.PlayGallery;

namespace Casino.EditorTools
{
    /// Sarhoş, kavga ve güvenliğin ayırması yakından (#765).
    public static class BrawlGallery
    {
        [MenuItem("Casino/Kavga Çekimi")]
        public static void Run() => PlayGallery.Run("KAVGACEKIM", Walk);

        static IEnumerator Walk()
        {
            GameRunner.I.StartNew(); yield return 5;
            var g = Game.I;
            Check(g.Find<Moving>().Jump(3) == null, "kumarhaneye geçilemedi"); yield return 2;
            IntroStage.I.End(); g.Find<FirstNight>().Again(false); g.Find<Renovation>().DoAll(); g.Set(Stat.Cash, 90000, "Test"); yield return 5;
            CasinoVenue.Furnish(g);
            var staff = g.Find<Staff>();
            if (!staff.Has(Role.Guard)) staff.ForceHire(Role.Guard);
            g.Set(Stat.Reputation, 45, "Test"); g.Find<Events>().Data.waiting.Clear(); g.Find<CityNights>().Data.holiday = g.Night; yield return 20;
            Check(g.OpenNight(), "gece açılmadı: " + g.WhyClosed());
            Hud.I.SetSpeed(3); while (g.Clock < 14 && g.Phase == Phase.Night) yield return 1; Hud.I.SetSpeed(1);
            var events = g.Find<Events>();
            IEnumerator e;

            // sarhoş: olay çözülünce kapıya yürür
            var live = events.Start("1.1");
            Check(live?.agent, "sarhoş yok");
            if (live?.agent is { } drunk && drunk)
            {
                yield return 20;
                events.Attend(live);
                for (e = MotionFilm.Until(25, () => !drunk || drunk.body.act == Act.Walk && !drunk.Seated); e.MoveNext();) yield return e.Current;
                Check(drunk && drunk.body.act == Act.Walk, "sarhoş yürümedi");
                if (drunk)
                {
                    for (e = MotionFilm.Take("brawl_walk", () => drunk ? drunk.transform.position : Vector3.zero, 3); e.MoveNext();) yield return e.Current;
                    if (drunk)
                    {
                        drunk.drunk = 10; drunk.wantsOut = false; drunk.Halt(Act.Idle, 5); yield return 15;
                        for (e = MotionFilm.Take("brawl_stand", () => drunk ? drunk.transform.position : Vector3.zero, 3); e.MoveNext();) yield return e.Current;
                    }
                }
            }

            // önce fedai ayırır, sonra fedaisiz uzun kavga
            foreach (bool part in new[] { true, false })
            {
                if (!part) foreach (var w in staff.All.Where(w => w.Role == Role.Guard).ToArray()) staff.Fire(w);
                live = events.Start("1.2");
                Check(live != null, "kavga çıkmadı");
                if (live == null) yield break;
                var fight = (BrawlEvent)live.what;
                Vector3 mid = default;
                bool Boxing() => fight.Left && fight.Right && fight.Left.body.rival;
                for (e = MotionFilm.Until(12, Boxing); e.MoveNext();) yield return e.Current;
                Check(Boxing(), "kavga başlamadı");
                if (!Boxing()) yield break;
                mid = (fight.Left.transform.position + fight.Right.transform.position) / 2;
                Debug.Log($"KAVGACEKIM {fight.Left.body.look.figure} {fight.Left.transform.localScale.y:0.00} / {fight.Right.body.look.figure} {fight.Right.transform.localScale.y:0.00}, ara {(fight.Left.Pos2 - fight.Right.Pos2).magnitude:0.00}");
                if (!part)
                {
                    for (e = MotionFilm.Take("brawl_fight", () => mid, 2.6f); e.MoveNext();) yield return e.Current;
                    for (e = MotionFilm.Take("brawl_side", () => mid, 2.6f, 1.15f, 1); e.MoveNext();) yield return e.Current;
                    break;
                }
                for (e = MotionFilm.Until(10, () => live.helper || staff.Nearest(Role.Guard, live.spot)); e.MoveNext();) yield return e.Current;
                var near = staff.Nearest(Role.Guard, live.spot);
                Debug.Log($"KAVGACEKIM fedai {(near ? near.StateName + near.Pos : "yok")}, giden {(live.helper ? live.helper.StateName : "yok")}, süren {events.Lives.Contains(live)}, bekçi {Crowd.I.all.Count(x => x.worker?.Role == Role.Guard)}, yer {live.spot}");
                events.Attend(live);
                for (e = MotionFilm.Until(25, () => live.helper && live.helper.body.Doing == Gesture.Part || !events.Lives.Contains(live)); e.MoveNext();) yield return e.Current;
                Check(live.helper && live.helper.body.Doing == Gesture.Part, "fedai ayırmadı");
                var (one, two, man) = (fight.Left, fight.Right, live.helper);
                if (one && two && man)
                {
                    Check((man.Pos - (one.Pos2 + two.Pos2) / 2).magnitude < .25f, "fedai ortada değil");
                    Check(Mathf.Min((man.Pos - one.Pos2).magnitude, (man.Pos - two.Pos2).magnitude) > .3f, "fedai birinin içinde");
                }
                for (e = MotionFilm.Take("brawl_part", () => mid, 3.4f, 1.3f); e.MoveNext();) yield return e.Current;
                for (e = MotionFilm.Until(6, () => false); e.MoveNext();) yield return e.Current;
            }
            g.SkipNight(); yield return 5;
        }
    }
}

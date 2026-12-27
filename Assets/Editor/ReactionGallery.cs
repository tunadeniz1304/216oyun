using System;
using System.Collections;
using System.Linq;
using Casino.Tycoon;
using UnityEditor;
using UnityEngine;
using static Casino.EditorTools.PlayGallery;

namespace Casino.EditorTools
{
    /// Kapıcının durdurması, kazanma, kaybetme ve büyük kazanç yakından (#766).
    public static class ReactionGallery
    {
        [MenuItem("Casino/Tepki Çekimi")]
        public static void Run() => PlayGallery.Run("TEPKICEKIM", Walk);

        static IEnumerator Walk()
        {
            GameRunner.I.StartNew(); yield return 5;
            var g = Game.I;
            Check(g.Find<Moving>().Jump(3) == null, "kumarhaneye geçilemedi"); yield return 2;
            IntroStage.I.End(); g.Find<FirstNight>().Again(false); g.Find<Renovation>().DoAll(); g.Set(Stat.Cash, 90000, "Test"); yield return 5;
            CasinoVenue.Furnish(g);
            var staff = g.Find<Staff>();
            if (!staff.Has(Role.Doorman)) staff.ForceHire(Role.Doorman);
            g.Set(Stat.Reputation, 60, "Test"); g.Find<Events>().Data.waiting.Clear(); g.Find<CityNights>().Data.holiday = g.Night; yield return 20;
            Check(g.OpenNight(), "gece açılmadı: " + g.WhyClosed());
            Hud.I.SetSpeed(1);
            IEnumerator e;

            // kapıcı: içeri yeni giren biri geri çevrilir
            Agent door = null, guest = null;
            for (e = MotionFilm.Until(40, () =>
                (door = Crowd.I.all.Find(a => a.worker?.Role == Role.Doorman && a.StateName == "Think")) &&
                (guest = Crowd.I.all.Find(a => a.role == Role.Guest && !a.Passing && !a.Using && !a.wantsOut && (a.Pos - Crowd.I.DoorInside).sqrMagnitude < .5f)) && (door.Pos - guest.Pos).magnitude < 2.2f); e.MoveNext();) yield return e.Current;
            Check(door && guest, "kapıda kimse yok");
            if (door && guest)
            {
                Debug.Log($"TEPKICEKIM kapıcı {door.Pos}, müşteri {guest.Pos}, kapı {Crowd.I.DoorInside}");
                guest.SendOut();
                StaffFloor.TurnAway(door.worker, guest);
                Check(door.body.Doing == Gesture.Stop, "kapıcı durdurmadı");
                Vector3 mid = door.transform.position + Vector3.right * .3f;
                for (e = MotionFilm.Take("react_door", () => mid, 2.8f, .95f); e.MoveNext();) yield return e.Current;
            }

            Hud.I.SetSpeed(3); while (g.Clock < 45 && g.Phase == Phase.Night) yield return 1; Hud.I.SetSpeed(1);
            Agent At(Func<Agent, bool> ok) => Crowd.I.all.Find(a => a.role == Role.Guest && a.Using && !a.wantsOut && a.seat?.item && a.body.Doing == Gesture.None && ok(a));
            foreach (var (name, type, sits) in new[] { ("seat", "blackjack", true), ("stand", "roulette", false), ("slot", "slot", true) })
            foreach (var move in new[] { Gesture.Win, Gesture.Lose })
            {
                Agent who = null;
                for (e = MotionFilm.Until(20, () => who = At(a => a.seat.item.data.type == type && a.body.act is Act.PlayTable or Act.PlaySlot)); e.MoveNext();) yield return e.Current;
                if (!who) { Debug.Log("TEPKICEKIM oynayan yok: " + type); continue; }
                who.body.Play(move, HallCheer.SmallSeconds);
                for (e = MotionFilm.Take($"react_{name}_{move}", () => who ? who.transform.position : default, 1.6f, .95f); e.MoveNext();) yield return e.Current;
            }

            var cheer = g.Find<NightFloor>().Cheer;
            foreach (var type in new[] { "slot", "roulette", "barbut" })
            {
                Agent who = null;
                for (e = MotionFilm.Until(20, () => who = At(a => a.seat.item.data.type == type)); e.MoveNext();) yield return e.Current;
                if (!who) { Debug.Log("TEPKICEKIM oynayan yok: " + type); continue; }
                Check(who.seat.item && (cheer.React(who, who.seat.item, g.Clock) || cheer.Winner), type + " sevinmedi");
                for (e = MotionFilm.Take("react_big_" + type, () => who ? who.transform.position : default, 2.6f, 1.25f); e.MoveNext();) yield return e.Current;
            }
            g.SkipNight(); yield return 5;
        }
    }
}

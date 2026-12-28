using System.Collections;
using System.Linq;
using Casino.Tycoon;
using UnityEditor;
using UnityEngine;
using static Casino.EditorTools.PlayGallery;

namespace Casino.EditorTools
{
    /// Fedai hileciyi kapıya götürür (#929): kısa kamera, eller, kapıya kadar yürüyüş, gecede bir kez. Resimler Builds/escort_*.png.
    public static class CheatEscortGallery
    {
        [MenuItem("Casino/Hileci Yakalama Galerisi")]
        public static void Run() => PlayGallery.Run("FEDAI", Walk);

        static Game G => Game.I;
        static HiddenGuests Hidden => G.Find<HiddenGuests>();
        static Events Events => G.Find<Events>();
        static IsoCamera Cam => IsoCamera.I;

        static int far;

        static IEnumerator Walk()
        {
            bool real = Settings.CloseUps; Settings.CloseUps = true;
            foreach (var (tier, look) in new[] { (2, true), (2, false), (3, true), (3, false) })
            {
                GameRunner.I.StartNew(); yield return 5;
                G.Find<Moving>().Jump(tier); yield return 5; IntroStage.I.End();
                G.Find<FirstNight>().Again(false); G.Find<Renovation>().DoAll();
                if (tier == 2) ClubVenue.Furnish(G); else CasinoVenue.Furnish(G);
                if (G.Find<Staff>().OnFloor(Role.Guard) != true) G.Find<Staff>().ForceHire(Role.Guard);
                G.Set(Stat.Cash, 90000, "Test"); yield return 30;
                Check(G.OpenNight(), "gece açılmadı: " + G.WhyClosed());
                while (G.Clock < 14 && G.Phase == Phase.Night) yield return 1;
                far = 0;
                if (!look) Hidden.Data.look = G.Night; // bu gece bir kez inmiş sayılır
                for (var e = Take(tier + (look ? "_look" : "_plain"), look); e.MoveNext();) yield return e.Current;
                Check(Hidden.Data.look == G.Night, "kayda yazılmadı");
            }
            Settings.CloseUps = real;
        }

        /// Bir yakalama. look: kamera inmeli mi?
        static IEnumerator Take(string name, bool look)
        {
            Live live = null; float until = G.Clock + 20;
            while (G.Clock < until && G.Phase == Phase.Night)
            {
                // kart ya da başka olay varken başlamaz
                if (Events.Card == null && !Events.Lives.Any(l => l.what.Id is "4.1" or "1.2") && (live = Events.Start("4.1")) != null)
                {
                    if (live.Quiet) break;
                    Debug.Log($"FEDAI {name}: fedai meşguldü"); Events.Attend(live); live = null;
                }
                yield return 5;
            }
            Check(live != null, name + ": yakalama başlamadı"); if (live == null) yield break;
            var (guard, cheat) = (live.helper, live.agent);
            bool sat = false;
            while (live.guest.why == Leave.None && G.Clock < until + 20) { sat = cheat && cheat.Using; yield return 1; }
            // kendi çıkan, yer değiştiren ya da oyuncuya kalan yakalamada, fedai hemen başka işe çağrılınca da tutulmaz
            bool alone = live.guest.why != Leave.SentAway || !live.Quiet || !guard || !guard.Escorting && StaffFloor.IsBusy(guard);
            if ((alone || cheat && !guard.Escorting && (cheat.Pos2 - guard.Pos2).magnitude > HiddenNumbers.Grab || look && !sat) && ++far < 8)
            {
                Check(!TableLook.On, name + ": ayaktaki hileciye kamera indi");
                Debug.Log($"FEDAI {name}: tutulmadı {(cheat ? cheat.Pos2 : default)} fedai {(guard ? guard.Pos2 : default)}, yeniden: {live.guest.why}, kendisi {live.Quiet}, oturuyor {sat}, ara {(cheat && guard ? (cheat.Pos2 - guard.Pos2).magnitude : -1):0.0}"); yield return 60;
                for (var e = Take(name, look); e.MoveNext();) yield return e.Current;
                yield break;
            }
            Check(guard && guard.Escorting, name + ": fedai tutmadı"); if (!guard || !guard.Escorting) yield break;
            if (look && !TableLook.On) Debug.Log($"FEDAI {name}: inemedi, may {Hidden.MayLook} dt {Sim.Dt} blok {TycoonHud.I.Blocks} kart {Events.Card?.what.Id} mod {BuildController.I.mode} anlatici {Narrator.Busy} olaylar {string.Join(",", Events.Lives.Select(l => l.what.Id))} balina {G.Find<Whales>()?.Looked}");
            Check(TableLook.On == look, $"{name}: kamera {TableLook.On}"); Check(!look || TableLook.Catching, name + ": balina çekimi sanıldı");

            float start = Time.realtimeSinceStartup, clock = G.Clock, landed = 0, down = 0, gone = 0, apart = 0, miss = 0; int shot = 0, shots = 0; bool near = false; var from = cheat.Pos2;
            string state = ""; bool held = false;
            while (TableLook.On)
            {
                yield return 1;
                if (cheat && (cheat.StateName != state || held != (bool)guard.body.holding))
                { state = cheat.StateName; held = guard.body.holding; Debug.Log($"FEDAI {name}: {guard.EscortTime:0.00} sn {state} tuttu {held} indi {TableLook.Landed} ara {(cheat.Pos2 - guard.Pos2).magnitude:0.00}"); }
                if (cheat && guard.body.holding) { miss += guard.body.GripMiss; shots++; }
                if (cheat && guard.body.holding) apart = Mathf.Max(apart, (cheat.Pos2 - guard.Pos2).magnitude);
                if (TableLook.Landed) { if (down == 0) down = Time.realtimeSinceStartup; landed = Time.realtimeSinceStartup - down; }
                if (cheat) gone = (cheat.Pos2 - from).magnitude;
                if (shot < 6 && Time.realtimeSinceStartup - start > .25f + shot * .45f) Shot($"escort_{name}_{shot++}");
                if (!near && landed > .3f && guard.body.holding) { near = true; GestureGallery.subject = guard; GestureGallery.Shot($"escort_{name}"); }
            }
            if (look)
            {
                Debug.Log($"FEDAI {name}: çekim {Time.realtimeSinceStartup - start:0.0} sn (resim çekme dahil), masada {landed:0.0} sn, hileci {gone:0.0} m gitti, ara {apart:0.00} m, el ortalama {miss / Mathf.Max(1, shots):0.000} m uzakta, eğim {Cam.close.pitch}");
                Check(Mathf.Abs(G.Clock - clock) < .1f, name + ": gece durmadı"); Check(gone > .5f, $"{name}: hileci yürümedi {gone}"); Check(near, name + ": fedai tutarken görünmedi");
                Check(Sim.Dt > 0, name + ": gece başlamadı");
            }
            float walk = G.Clock; shot = 0;
            while (guard && guard.Escorting && G.Clock < walk + 62)
            {
                yield return 1;
                if (cheat) { Cam.target = cheat.transform.position; Cam.size = 2.6f; }
                if (shot < 3 && G.Clock > walk + .8f + shot * 1.2f) Shot($"escort_{name}_walk{shot++}");
            }
            float left = cheat ? (cheat.Pos2 - Crowd.I.DoorInside).magnitude : 0;
            Debug.Log($"FEDAI {name}: kapıya {G.Clock - walk:0.0} sn, bıraktığında kapıya {left:0.0} m, fedai {guard.StateName}");
            if (StaffFloor.IsBusy(guard)) Debug.Log($"FEDAI {name}: fedai yeni işe çağrıldı");
            else Check(left < 1, $"{name}: kapıya varmadan bıraktı {left}");
            yield return 20; Shot($"escort_{name}_door"); yield return 2;
            Cam.Frame();
        }
    }
}

using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Casino.Tycoon;
using UnityEditor;
using UnityEngine;
using static Casino.EditorTools.PlayGallery;

namespace Casino.EditorTools
{
    /// Hareket sesleri (#561) gerçek gecede: dolu kulüpte ve sahneli kumarhanede hangi ses kaç kere duyuldu, saniyede kaç ses başladı,
    /// oyunların sesi yerinde mi, kapanışta kapı duyuluyor mu? Komut satırından -quit olmadan çalıştırılır.
    public static class PeopleSoundGallery
    {
        [MenuItem("Casino/Hareket Sesleri Galerisi")]
        public static void Run() => PlayGallery.Run("HAREKET", Walk);

        static Game G => Game.I;
        static World W => World.I;
        static readonly List<(string sound, float at)> heard = new();
        static void Hear(string sound) => heard.Add((sound, Time.unscaledTime));
        static int Count(string sound) => heard.Count(h => h.sound == sound);
        static bool Small(string sound) => PeopleSounds.All.Contains(sound) && sound != "entry"; // zil eskiden de salonun sesiydi (#610)

        static IEnumerator Walk()
        {
            foreach (var sound in PeopleSounds.All) Check(Sfx.Knows(sound), sound + " yüklenmedi");
            Sfx.Heard += Hear;
            for (int tier = 2; tier <= 3; tier++)
            {
                GameRunner.I.StartNew();
                yield return 5;
                G.Core.seed = 7;
                Check(G.Find<Moving>().Jump(tier) == null, tier + ". mekâna geçilemedi");
                IntroStage.I.End();
                G.Set(Stat.Cash, 90000, "Test");
                yield return 2;
                if (tier == 2) ClubVenue.Furnish(G); else CasinoVenue.Furnish(G);
                var staff = G.Find<Staff>();
                foreach (var role in new[] { Role.Waiter, Role.Waiter, Role.Janitor, Role.Technician, Role.Accountant }) staff.ForceHire(role);
                G.Set(Stat.Reputation, 85, "Test");
                TycoonHud.I.CloseWindow();
                Clear();
                heard.Clear();
                bool rang = false;
                for (var e = Wait(4); e.MoveNext();) yield return e.Current;
                Check(!heard.Any(h => Small(h.sound)), "gündüz hareket sesi var: " + Counts());

                // ---------- dolu gece: kamera salonun ortasında ----------
                int opened = DoorLeaves.Openings;
                Check(G.OpenNight(), "gece açılmadı: " + G.WhyClosed());
                // önce kapı: zil ve kanat, kimse eşiği geçmeden zil yok (#610)
                (IsoCamera.I.target, IsoCamera.I.size) = (new Vector3(Crowd.I.DoorInside.x, 0, Crowd.I.DoorInside.y), 4);
                heard.Clear();
                while (G.Clock < 10 && G.Phase == Phase.Night)
                {
                    Clear();
                    if (Count("entry") > 0 && !rang) { rang = true; Check(Crowd.I.all.Any(a => a && a.role == Role.Guest && a.Pos.x >= -W.data.room.w / 2), tier + ": zil çaldı, içeride kimse yok"); }
                    yield return 1;
                }
                Debug.Log($"HAREKET {tier}. mekân, kapı {DoorLeaves.Openings - opened} kez açıldı: {Counts()}");
                Check(Count("entry") > 0, tier + ": giren duyulmadı");
                Check(Count("hinge") > 0 || DoorLeaves.Openings == opened, tier + ": kapı kanadı duyulmadı"); // geceye açık giren kapı kapanana kadar susar
                for (var e = Listen(tier, "salon", Vector3.zero, 6, 12); e.MoveNext();) yield return e.Current;
                Check(Count("sit") + Count("stand") > 0, tier + ": oturan kalkan duyulmadı");
                foreach (var game in G.Find<NightShift>().Sim.Plan.tables.Where(t => t.hands > 3).Select(t => t.type).Distinct().Where(k => Count(HallSounds.SoundOf(k)) == 0).ToList())
                {
                    // salonun ortasından duyulmayan oyun: en kalabalık masasının yanında dinlenir
                    var table = W.items.Values.Where(p => p.data.type == game).OrderByDescending(p => p.seats.Count(s => s.user && s.user.Using)).First();
                    (IsoCamera.I.target, IsoCamera.I.size) = (table.transform.position, 3.5f);
                    float sat = 0; // masada biri oturuyorken geçen süre: boş masa zaten sessizdir
                    for (float t = Time.unscaledTime + 14; Time.unscaledTime < t && Count(HallSounds.SoundOf(game)) == 0 && G.Phase == Phase.Night;) { Clear(); if (table.seats.Any(s => s.user && s.user.Using)) sat += Time.unscaledDeltaTime; yield return 1; }
                    Debug.Log($"HAREKET {tier}. mekân, {game} yakından, {sat:0} saniye oynayan vardı: {Count(HallSounds.SoundOf(game))} kez duyuldu");
                    Check(Count(HallSounds.SoundOf(game)) > 0 || sat < 8, $"{tier}: {game} masasının yanında da duyulmadı");
                }

                // ---------- tuvalet, bar, sahne yakından ----------
                int sent = 0; // kimse uğramazsa beklenmesin: en yakındaki iki müşteriyi galeri yollar
                foreach (var a in Crowd.I.all.Where(x => x).OrderBy(x => (x.transform.position - Middle(RoomKind.Toilet)).sqrMagnitude).ToArray())
                    if (sent < 2 && a.role == Role.Guest && a.Using && !a.wantsOut && G.Find<RoomVisits>().Wash(a, a.brain)) sent++;
                for (var e = Listen(tier, "tuvalet", Middle(RoomKind.Toilet), 4, 14); e.MoveNext();) yield return e.Current;
                Check(Count("cabin") + Count("flush") + Count("tap") > 0, tier + ": tuvalet duyulmadı");
                if (tier == 2)
                {
                    for (var e = Listen(tier, "bar", Middle(RoomKind.Bar), 4, 10); e.MoveNext();) yield return e.Current;
                    if (Count("shaker") == 0) // bu arada sipariş gelmediyse galeri verir
                    {
                        Check(StaffFloor.Barman() && StaffFloor.Barman().body.Mix(1), "barmen hazırlamadı");
                        for (var e = Wait(PersonBody.MixSeconds + .3f); e.MoveNext();) yield return e.Current;
                    }
                    Check(Count("shaker") > 0 && Count("pour") > 0 && Count("glass") > 0, "barmen duyulmadı: " + Counts());
                }
                else
                {
                    for (var e = Listen(tier, "sahne", Middle(RoomKind.Stage), 4, 11); e.MoveNext();) yield return e.Current;
                    for (float t = Time.unscaledTime + 10; Time.unscaledTime < t && Count("piano") < 2 && G.Phase == Phase.Night;) { Clear(); yield return 1; } // akorların arası 10 saniyeyi bulur
                    Check(Count("piano") > 1, "piyano duyulmadı: " + Counts());
                    Check(Count("mic") + Count("murmur") > 0, "mikrofon ve seyirci duyulmadı");
                }

                // ---------- çalışanlar: kamera peşlerinde ----------
                foreach (var (role, act, sound) in new[] { (Role.Janitor, Act.Sweep, "sweep"), (Role.Technician, Act.Fix, "wrench"), (Role.Accountant, Act.Note, "count") })
                {
                    var a = Crowd.I.all.FirstOrDefault(x => x && x.role == role && x.worker != null);
                    if (!a) { Problems.Add($"{tier}: {role} yok"); continue; }
                    heard.Clear();
                    float worked = 0; // işinin başında geçen süre: yürürken zaten sessizdir
                    for (float t = Time.unscaledTime + 14; Time.unscaledTime < t && Count(sound) < 1;)
                    {
                        if (a.StateName == "Think" && a.body.act == act) worked += Time.unscaledDeltaTime;
                        Clear();
                        if (role != Role.Janitor && a.StateName == "Think") a.Halt(act, 2); // arıza ve kasa odası beklemeden işini yaptır
                        (IsoCamera.I.target, IsoCamera.I.size) = (a.transform.position, 3.5f);
                        yield return 1;
                    }
                    Debug.Log($"HAREKET {tier}. mekân, {role}, {worked:0.0} saniye çalıştı: {Counts()}");
                    Check(Count(sound) > 0 || worked < 3, $"{tier}: {role} {worked:0.0} saniye çalıştı, duyulmadı"); // hiç çalışmadıysa susması doğru
                }

                // ---------- kapanış ----------
                heard.Clear();
                (IsoCamera.I.target, IsoCamera.I.size) = (new Vector3(Crowd.I.DoorInside.x, 0, Crowd.I.DoorInside.y), 4);
                Check(G.Phase == Phase.Night, tier + ": gece erken bitti, kapanış dinlenemedi");
                G.CloseEarly();
                for (float t = Time.unscaledTime + 15; Time.unscaledTime < t && G.Phase == Phase.Closing;) yield return 1;
                Debug.Log($"HAREKET {tier}. mekân, kapanış: {Counts()}");
                Check(Count("leave") > 1, tier + ": kapanışta çıkanlar duyulmadı");
                GameRunner.I.ToMenu();
                yield return 5;
            }
            Sfx.Heard -= Hear;
        }

        static Vector3 Middle(RoomKind room) { var c = Rooms.Area(room).Value.center; return new Vector3(c.x, 0, c.y); }

        static IEnumerator Listen(int tier, string where, Vector3 at, float size, float seconds)
        {
            (IsoCamera.I.target, IsoCamera.I.size) = (at, size);
            yield return 30;
            heard.Clear();
            float start = Time.unscaledTime;
            while (Time.unscaledTime < start + seconds && G.Phase == Phase.Night) { Clear(); yield return 1; }
            float took = Time.unscaledTime - start;
            int small = heard.Count(h => Small(h.sound)), all = heard.Count(h => SoundKit.All.Any(s => s.name == h.sound) && h.sound != "deal"); // eski jeton sesi ve dağıtılan kartların hışırtısı ayrı
            Debug.Log($"HAREKET {tier}. mekân, {where}, {took:0} saniye, {Crowd.I.Count(Role.Guest)} müşteri: {Counts()}. Saniyede {all / took:0.0} ses, {small / took:0.0} hareket");
            Check(small / took < 1.7f, $"{tier} {where}: hareket sesleri çok sık ({small / took:0.0})");
            Check(all / took < 6.5f, $"{tier} {where}: sesler üst üste biniyor ({all / took:0.0})");
        }
        static string Counts() => string.Join(", ", heard.GroupBy(h => h.sound).OrderByDescending(x => x.Count()).Select(x => $"{x.Key} {x.Count()}"));

        static void Clear()
        {
            var events = G.Find<Events>();
            events.Data.waiting.Clear();
            for (int i = 0; i < 10 && events.Card is { } card; i++)
            {
                var open = card.result == null ? card.choices.Find(c => c.why == null) : null;
                if (open != null) events.Pick(open.key);
                events.Continue();
            }
        }
        static IEnumerator Wait(float seconds) { for (float t = Time.unscaledTime + seconds; Time.unscaledTime < t;) yield return 1; }
    }
}

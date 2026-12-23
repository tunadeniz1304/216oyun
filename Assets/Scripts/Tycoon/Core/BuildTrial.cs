#if HOUSE_EDGE_TRIAL
using System;
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.UIElements;

namespace Casino.Tycoon
{
    /// Yalnız deneme derlemesinde (WindowsBuild.BatchTrial): oyunu .exe içinde kendi oynatır, oyuncunun kaydına dokunmaz.
    /// HouseEdge.exe -batchmode -trial new -trialDir klasör: menüden yeni oyun, ilk gece, rapor, kayıt.
    /// Ardından aynı klasörle -trial continue: menüden devam, kayıtla karşılaştırma, ikinci gece.
    public class BuildTrial : MonoBehaviour
    {
        static string Arg(string name) { var a = Environment.GetCommandLineArgs(); int i = Array.IndexOf(a, name); return i >= 0 && i + 1 < a.Length ? a[i + 1] : null; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Begin()
        {
            if (Arg("-trial") == null || Arg("-trialDir") is not { } dir) return;
            Saves.Dir = Path.GetFullPath(dir);
            DontDestroyOnLoad(new GameObject("BuildTrial").AddComponent<BuildTrial>().gameObject);
        }

        static Game G => Game.I;
        int problems;
        void Say(string text) => Debug.Log("DENEME " + text);
        void Check(bool ok, string what) { Say((ok ? "tamam: " : "SORUN: ") + what); if (!ok) problems++; }

        void Awake() => Application.logMessageReceived += (text, _, type) => { if (type is LogType.Error or LogType.Exception or LogType.Assert) problems++; };

        static VisualElement Root => TycoonHud.I.GetComponent<UIDocument>().rootVisualElement;
        void Press(VisualElement e, string name)
        {
            Check(e != null, name + " düğmesi var");
            if (e == null) return;
            using var click = ClickEvent.GetPooled();
            click.target = e;
            e.SendEvent(click);
        }
        static VisualElement Menu(string start) => Root.Query(className: "menu").ToList().Find(m => m.Q<Label>().text.StartsWith(start));

        IEnumerator Start()
        {
            while (!TycoonHud.I || !GameRunner.I || !IsoCamera.I) yield return null;
            for (int i = 0; i < 30; i++) yield return null;
            Say($"başladı, ekran kartı: {SystemInfo.graphicsDeviceType}, kayıt: {Saves.FilePath}");
            StartCoroutine(Late());
            yield return Arg("-trial") == "new" ? Fresh() : Again();
            Say(problems == 0 ? "BITTI OK" : $"BITTI {problems} SORUN");
            Application.Quit(problems == 0 ? 0 : 1);
        }
        IEnumerator Late() { yield return new WaitForSecondsRealtime(150); Say($"BITTI SORUN: süre doldu, {G?.Phase}, {G?.Clock:0}"); Application.Quit(2); }

        IEnumerator Fresh()
        {
            Press(Menu("New game"), "New game"); yield return Frames(20);
            Check(G?.Phase == Phase.Map && G.Cash == Tuning.StartCash, $"yeni oyun haritada, kasa {G?.Cash}");
            Press(Root.Q(className: "map-buy"), "Mekânı al"); yield return Frames(10);
            while (VenueIntro.Playing) yield return null;
            Check(G.Phase == Phase.Day && G.Venue?.tier == 1, "ara sahne bitti, 1. mekâna girildi");
            var d = Catalog.Get("hilo").NewData(); World.I.ClampToRoom(d); World.I.Add(d); yield return Frames(5);
            var table = G.Venue.hall.items.Find(i => i.type == "hilo");
            Check(table != null && G.Cash < 1500, $"masa alındı, kasa {G.Cash}");
            var staff = G.Find<Staff>(); staff.Assign(staff.All[0], table.id); yield return Frames(20);
            yield return PlayNight();
            Say($"kayıt: gece {G.Night}, kasa {G.Cash}, itibar {G.Get(Stat.Reputation)}, eşya {G.Venue.hall.items.Count}, personel {staff.All.Count}");
            File.WriteAllText(Path.Combine(Saves.Dir, "beklenen.txt"), Summary());
        }

        IEnumerator Again()
        {
            var line = Saves.Read(out _); Check(line != null, "kayıt okundu");
            Press(Menu(CareerSheet.MenuLine(line)), "Devam"); yield return Frames(20);
            string want = File.ReadAllText(Path.Combine(Saves.Dir, "beklenen.txt"));
            Check(Summary() == want, $"kayıt aynı: {Summary()}, beklenen {want}");
            yield return PlayNight();
            Check(G.Night == 3, $"ikinci gece de bitti, gece {G.Night}");
        }

        static string Summary() => $"{G.Night}|{G.Phase}|{G.Venue.tier}|{string.Join("|", G.Core.stats)}|{G.Venue.hall.items.Count}|{G.Find<Staff>().All.Count}";

        /// Geceyi atlamadan, 3x hızda oynar; çıkan kartların ilk açık seçeneğini seçer. Sabaha geçer.
        IEnumerator PlayNight()
        {
            int night = G.Night, most = 0;
            yield return Frames(20);
            Press(Root.Q(className: "open"), "Open the doors"); yield return Frames(5);
            Check(G.Phase == Phase.Night, $"{night}. gece açıldı {G.WhyClosed()}");
            Hud.I.SetSpeed(3);
            while (G.Phase is Phase.Night or Phase.Closing) { Pass(); most = Mathf.Max(most, Crowd.I.Count(Role.Guest)); yield return null; }
            Check(G.Phase == Phase.Report && most > 0, $"{night}. gece raporu geldi, salonda en çok {most} müşteri, kâr {G.Report?.Profit}");
            yield return Frames(20);
            G.NextDay();
            for (int i = 0; i < 40; i++) { Pass(); yield return null; }
            Check(G.Phase == Phase.Day && G.Night == night + 1, "sabah oldu");
        }

        static void Pass()
        {
            if (Narrator.ScenePlaying) SceneStage.I.End();
            if (PaperView.I) PaperView.I.Close();
            if (G.Find<Events>() is not { Card: { } card } events) return;
            var open = card.result == null ? card.choices.Find(c => c.why == null) : null;
            if (open != null) { Debug.Log($"DENEME kart {card.what.Id}: {open.key}"); events.Pick(open.key); }
            events.Continue();
        }

        static IEnumerator Frames(int n) { for (int i = 0; i < n; i++) yield return null; }
    }
}
#endif

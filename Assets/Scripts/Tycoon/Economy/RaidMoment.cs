using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace Casino.Tycoon
{
    /// Baskın kartından önceki kısa an (#836): camlardan mavi kırmızı ışık geçer, herkes donup kapıya bakar, Necmi defterinden bir cümle okur.
    /// Yalnız görüntüdür: oyun saati durur (Sim.Scene), bitince ya da geçilince kart açılır. Yarıda kalırsa her şeyi eski yerine koyar.
    [DefaultExecutionOrder(60)] // Agent, PersonBody ve Glance'tan sonra, EventView'dan (65) önce
    public class RaidMoment : MonoBehaviour
    {
        /// Saniyeler: cümle varken, yokken; cümlenin belirdiği an; bu süreden önceki tıklama sayılmaz; baş çevirme.
        public const float Long = 3, Short = 1.8f, ReadAt = .6f, Grace = .25f, Turn = .3f;
        public static float Seconds(string line) => line == null ? Short : Long;

        static RaidMoment I;
        /// An sürüyor: salon tuşları ve menüler bekler (Narrator.Busy).
        public static bool On => I && I.police != null;

        struct Looker { public Agent agent; public Transform torso, head; public Quaternion root, chest, neck; public bool seated; }

        Police police;
        Game game;
        VisualElement layer, note;
        Light red, blue;
        GameObject lamps;
        string line;
        float clock;
        bool done, read;
        readonly List<Looker> lookers = new();

        /// false: salon ekranda değil, kart hemen açılsın.
        public static bool Play(TycoonHud hud, Police police)
        {
            if (!hud || !World.I || !Crowd.I) return false;
            if (I) I.Finish();
            I = new GameObject("RaidMoment").AddComponent<RaidMoment>();
            I.Begin(hud, police);
            return true;
        }

        void Begin(TycoonHud hud, Police p)
        {
            police = p;
            game = p.G;
            line = p.Memory;
            Sim.Scene = true; // saat ve salondakiler bekler
            EventSounds.Raid(Street.I && Street.I.Police);

            layer = TycoonHud.Box("root rm-stage", hud.GetComponent<UIDocument>().rootVisualElement, true); // tıklamalar salona geçmez
            layer.styleSheets.Add(Resources.Load<StyleSheet>("UI/Hud"));
            layer.styleSheets.Add(Resources.Load<StyleSheet>("UI/Tycoon/Raid"));
            layer.style.unityFontDefinition = FontDefinition.FromFont(Resources.Load<Font>("UI/Inter-SemiBold"));
            layer.BringToFront();
            if (line != null)
            {
                note = TycoonHud.Box("rm-note", layer);
                var look = EventFaces.Of(Speaker.Necmi);
                TycoonHud.Box("rm-face", note).style.backgroundImage = Portraits.Of("paper " + look.Key, () => look, Portraits.Paper);
                var words = TycoonHud.Box("rm-words", note);
                words.Add(Hud.Text(EventTexts.Name(Speaker.Necmi), "rm-who"));
                words.Add(Hud.Text(line, "rm-line"));
                note.style.opacity = 0;
            }

            lamps = new GameObject("RaidLamps");
            lamps.transform.SetParent(World.I.transform, false);
            red = Lamp(new Color(1, .2f, .18f));
            blue = Lamp(new Color(.25f, .5f, 1));
            Sweep();
            Freeze();
        }

        Light Lamp(Color c)
        {
            var g = new GameObject("Lamp");
            g.transform.SetParent(lamps.transform, false);
            var l = g.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = c;
            l.range = Mathf.Max(8, Mathf.Max(World.I.data.room.w, World.I.data.room.d) * .7f);
            l.shadows = LightShadows.None;
            return l;
        }

        /// Kameranın gördüğü iki arka duvarın önünde, cam yüksekliğinde. Yalnız ışık ekler, salonu karartmaz.
        void Sweep()
        {
            var r = World.I.data.room;
            var far = Quaternion.Euler(0, IsoCamera.I ? IsoCamera.I.Yaw : 45, 0) * Vector3.forward;
            float x = Mathf.Sign(far.x) * (r.w / 2 - .5f), z = Mathf.Sign(far.z) * (r.d / 2 - .5f);
            bool calm = Settings.FewerFlashes; // çakmaz ve gezmez
            float k = calm ? .5f : Mathf.PingPong(clock / 1.2f, 1), wave = calm ? 0 : Mathf.Sin(clock * 2 * Mathf.PI);
            float open = calm ? 1 : Mathf.Clamp01(clock / .2f);
            red.transform.localPosition = new Vector3(x, 1.7f, Mathf.Lerp(-r.d / 2, r.d / 2, k));
            blue.transform.localPosition = new Vector3(Mathf.Lerp(r.w / 2, -r.w / 2, k), 1.7f, z);
            red.intensity = open * (calm ? 6 : 8 + 6 * wave);
            blue.intensity = open * (calm ? 6 : 8 - 6 * wave);
        }

        /// Ayaktaki olduğu yerde kapıya döner; oturan ya da masasındaki yerinden kalkmaz, başı ve gövdesi döner.
        void Freeze()
        {
            foreach (var a in Crowd.I.all)
            {
                if (!a || !a.body) continue;
                var torso = a.transform.Find("Rig/Hips/Torso");
                var head = torso ? torso.Find("Head") : null;
                if (!head) continue;
                lookers.Add(new Looker { agent = a, torso = torso, head = head, root = a.transform.rotation, chest = torso.localRotation, neck = head.localRotation, seated = a.Using });
            }
        }

        void LookAtDoor()
        {
            var door = Crowd.I.DoorInside;
            float k = Mathf.SmoothStep(0, 1, clock / Turn);
            foreach (var l in lookers)
            {
                if (!l.agent) continue;
                var t = l.agent.transform;
                var d = new Vector3(door.x, 0, door.y) - t.position;
                float yaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
                if (!l.seated) { t.rotation = Quaternion.Slerp(l.root, Quaternion.Euler(0, yaw, 0), k); continue; }
                float side = Mathf.Clamp(Mathf.DeltaAngle(l.root.eulerAngles.y, yaw), -Glance.Most, Glance.Most) * k;
                l.torso.localRotation = l.chest * Quaternion.Euler(0, side * Glance.Trunk, 0);
                l.head.localRotation = l.neck * Quaternion.Euler(0, side * (1 - Glance.Trunk), 0);
                l.agent.body.CarryTray();
            }
        }

        void Update()
        {
            if (police == null) return;
            // menüye dönüldü, başka oyun yüklendi ya da gece bitti
            if (Game.I != game || !police.Announcing) { Finish(); return; }
            clock += Mathf.Min(Time.unscaledDeltaTime, .05f);
            var kb = DevMenu.Keys;
            var mouse = Mouse.current;
            bool skip = kb != null && kb.anyKey.wasPressedThisFrame || mouse != null && (mouse.leftButton.wasPressedThisFrame || mouse.rightButton.wasPressedThisFrame);
            done = clock >= Seconds(line) || skip && clock > Grace;
            Sweep();
            if (note == null) return;
            note.style.opacity = Mathf.Clamp01((clock - ReadAt) / .25f);
            if (!read && clock >= ReadAt) { read = true; EventSounds.Notebook(); }
        }

        /// Bitiş LateUpdate'te: geçen tuş aynı karede menüyü de açmasın.
        void LateUpdate()
        {
            if (police == null) return;
            if (!done) { if (Crowd.I) LookAtDoor(); return; }
            var p = police;
            Finish();
            p.Strike();
        }

        void Finish()
        {
            if (police == null) return;
            police = null;
            Sim.Scene = false;
            foreach (var l in lookers)
            {
                if (!l.agent) continue;
                l.agent.transform.rotation = l.root;
                l.torso.localRotation = l.chest;
                l.head.localRotation = l.neck;
                l.agent.body.CarryTray();
            }
            lookers.Clear();
            layer?.RemoveFromHierarchy();
            if (lamps) Destroy(lamps);
            Destroy(gameObject);
        }

        void OnDestroy()
        {
            Finish();
            if (I == this) I = null;
        }
    }
}

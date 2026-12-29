using System;
using System.Collections.Generic;
using UnityEngine;

namespace Casino.Tycoon
{
    /// F1 gemisi ve kapalı gemi gecesi. Kıyı da aynı modeli kullanır.
    [DefaultExecutionOrder(100)] // IsoCamera'dan sonra
    public class RiverBoat : MonoBehaviour
    {
        /// Gemi gecesinde salonun görünüşü (RoomData.look).
        public const int Look = 4;
        /// Salonun ölçüsü, metre.
        public const float Width = 16, Depth = 7.6f;
        /// Geminin ortası. Salonun ışığı, eşyası ve tıklamaları buraya yetişmez.
        public static readonly Vector3 Far = new(0, 0, 600);
        /// Geminin ekrandaki yarı yüksekliği, metre.
        const float Tall = 10.4f;
        internal const int Carpet = 2; // Mats.FloorNames: lacivert halı

        public static RiverBoat I { get; private set; }

        // ---------- salon ----------
        public static LayoutData Hall()
        {
            var l = new LayoutData { room = new RoomData { w = Width, d = Depth, wood = 3, floor = Carpet } };
            void Put(string type, float x, float z, float rot = 0, float len = 0)
            {
                var item = Catalog.Get(type).NewData();
                (item.id, item.x, item.z, item.rot) = (l.nextId++, x, z, rot);
                if (len > 0) item.len = len;
                if (type == "round") item.seats = 0; // koltuklar masaya bakar
                l.items.Add(item);
            }
            foreach (float x in new[] { -5f, -1.4f, 2.2f })
                foreach (int side in new[] { -1, 1 })
                {
                    Put("sofa", x, side * 3.15f, side > 0 ? 0 : 180);
                    Put("round", x, side * 1.35f);
                }
            Put("bar", 6.2f, -1.9f, 90, 2.8f);
            Put("barshelf", 7.6f, -1.9f, 90, 2.4f);
            Put("plant", 4.4f, 3.2f);
            Put("plant", -7.5f, 3.3f);
            Put("plant", -7.5f, -3.3f);
            return l;
        }

        // ---------- açmak ve kapatmak ----------
        /// aboard: gemi gecesi (#844). Gemi oyunun salonunun çevresine kurulur; zemini, duvarı ve eşyayı World çizer, gövde sallanmaz.
        public static void Show(bool aboard = false)
        {
            if (I && I.aboard == aboard) return;
            Hide();
            var g = new GameObject("RiverBoat"); if (!aboard) g.transform.position = Far;
            I = g.AddComponent<RiverBoat>(); I.aboard = aboard; I.Build(); if (aboard) Frame();
        }
        public static void Hide()
        {
            if (!I) return;
            var g = I.gameObject; I = null;
            if (Application.isPlaying) Destroy(g); else DestroyImmediate(g);
            if (IsoCamera.I && World.I) IsoCamera.I.Frame();
        }
        void OnDestroy() { if (I == this) I = null; if (sea) { foreach (var m in new[] { sea, shoreGlow }) if (Application.isPlaying) Destroy(m); else DestroyImmediate(m); } }

        Game of; Material sea, shoreGlow; Color glowColor; float night, clock; int quarter = int.MinValue;
        Vessel vessel;
        readonly Transform[] waves = new Transform[3], shore = new Transform[RiverShoreShapes.Count];
        readonly GameObject[] wake = new GameObject[RiverBoatShapes.WakeParts], shine = new GameObject[RiverShoreShapes.Count];
        /// Sallanan her şey bunun altındadır; su ve kıyı kökte durur.
        Transform body; EngineSound paddles; AudioSource horn; static AudioClip whistle;
        float tour = -1, gone, drift; bool away, aboard;
        readonly List<(Light light, float power)> lamps = new();
        GameObject glints;
        public List<PlacedItem> items => vessel.items;

        static readonly int Base = Shader.PropertyToID("_BaseColor"), Emission = Shader.PropertyToID("_EmissionColor");

        /// Suyla ve kıyıyla duran, gemiyle sallanmayan parça. Işıldamayan yüzleri deniz gibi arka plana karışır.
        GameObject Still(string name, Action<MeshKit> draw, Transform parent)
        {
            var k = new MeshKit(); draw(k); var g = Mats.Spawn(name, k, parent, default, false); var r = g.GetComponent<MeshRenderer>();
            r.sharedMaterials = Array.ConvertAll(r.sharedMaterials, m => m == Mats.Of(Sub.Glow) ? shoreGlow : sea); return g;
        }

        internal sealed class Vessel
        {
            readonly GameObject[] high = new GameObject[4], low = new GameObject[4];
            internal readonly GameObject[] wheels = new GameObject[2];
            readonly Transform body;
            readonly bool aboard;
            GameObject cabin, engine;
            internal readonly List<PlacedItem> items = new();

            internal Vessel(Transform body, bool aboard, bool landing)
            {
                this.body = body;
                this.aboard = aboard;
                float w = Width / 2, d = Depth / 2;
                Part("Hull", RiverBoatShapes.Hull); Part("Rail", k => RiverBoatShapes.Rail(k, landing)); Part("Strings", RiverBoatShapes.Lights, default, false); Part("Funnels", RiverBoatShapes.Funnels);
                cabin = Part("Cabin", k => RiverBoatShapes.Cabin(k, w + RoomView.T, true)); engine = Part("EngineRoom", k => RiverBoatShapes.Cabin(k, w + RoomView.T, false));
                for (int i = 0; i < 2; i++)
                {
                    int side = i * 2 - 1; Part("WheelHouse", k => RiverBoatShapes.WheelHouse(k, side));
                    wheels[i] = Part("Wheel", RiverBoatShapes.Wheel, new Vector3(RiverBoatShapes.WheelX, RiverBoatShapes.WheelY, side * RiverBoatShapes.WheelZ));
                }

                // salon
                if (aboard) return;
                Floor(w, d);
                Part("Luggage", RiverBoatShapes.Luggage);
                for (int i = 0; i < 4; i++)
                {
                    int wall = i; float e = i % 2 == 0 ? w : d; var rot = Quaternion.Euler(0, i * 90, 0); var at = rot * new Vector3(0, 0, i % 2 == 0 ? d : w);
                    foreach (bool hi in new[] { true, false })
                    {
                        var g = Part((hi ? "High" : "Low") + i, k => RiverBoatShapes.Wall(k, wall, e, hi), at); g.transform.localRotation = rot; (hi ? high : low)[i] = g;
                    }
                    if (i == World.DoorWall) Part("Door", k => RoomView.Door(k, null), at).transform.localRotation = rot;
                }
                foreach (var item in Hall().items)
                {
                    var p = new GameObject(item.type + "_" + item.id).AddComponent<PlacedItem>(); p.transform.SetParent(body, false);
                    p.Set(item, body.TransformPoint(item.x, 0, item.z), Quaternion.Euler(0, item.rot, 0), false);
                    p.SetPickable(false); // salonun eşyası değil: seçilmesin
                    items.Add(p);
                }
            }

            GameObject Part(string name, Action<MeshKit> draw, Vector3 at = default, bool shadows = true)
            {
                var k = new MeshKit(); draw(k); return Mats.Spawn(name, k, body, at, shadows);
            }
            void Floor(float w, float d)
            {
                const float tile = 1.5f; var g = new GameObject("Floor"); g.transform.SetParent(body, false);
                var m = new Mesh { name = "BoatFloor" };
                m.vertices = new[] { new Vector3(-w, 0, -d), new(-w, 0, d), new(w, 0, d), new(w, 0, -d) };
                m.uv = new[] { new Vector2(0, 0), new(0, d * 2 / tile), new(w * 2 / tile, d * 2 / tile), new(w * 2 / tile, 0) };
                m.normals = new[] { Vector3.up, Vector3.up, Vector3.up, Vector3.up }; m.triangles = new[] { 0, 1, 2, 0, 2, 3 };
                m.RecalculateTangents(); m.RecalculateBounds();
                g.AddComponent<MeshFilter>().sharedMesh = m; g.AddComponent<MeshRenderer>().sharedMaterial = Mats.Floor(Carpet);
            }

            internal void Lower()
            {
                if (!aboard) for (int i = 0; i < 4; i++) { bool up = High(i); high[i].SetActive(up); low[i].SetActive(!up); }
                cabin.SetActive(High(1)); engine.SetActive(!High(1));
            }
            static bool High(int wall)
            {
                if (World.I && World.I.WallsDown) return false;
                float yaw = IsoCamera.I ? IsoCamera.I.Yaw : 45;
                return Vector3.Dot(Quaternion.Euler(0, wall * 90, 0) * Vector3.forward, Quaternion.Euler(0, yaw, 0) * Vector3.forward) > .15f;
            }
        }

        void Build()
        {
            of = Game.I; body = new GameObject("Body").transform; body.SetParent(transform, false);
            sea = Instantiate(Resources.Load<Material>("Mats/Backdrop")); shoreGlow = Instantiate(Mats.Of(Sub.Glow)); glowColor = shoreGlow.GetColor(Base);
            vessel = new Vessel(body, aboard, false);
            foreach (float x in new[] { -5.4f, -.6f, 4 }) Lamp(new Vector3(x, 2.4f, 0), Pal.GlowWarm, 6, 5);
            Lamp(new Vector3(6, 2.3f, 2.2f), Pal.GlowPink, 4, 4); Lamp(new Vector3(6.6f, 2.1f, -1.9f), Pal.GlowWarm, 3.6f, 4); Lamp(new Vector3(-10.8f, 2.2f, 0), Pal.GlowWarm, 5, 4);

            // su
            Still("Water", RiverBoatShapes.Water, transform);
            for (int i = 0; i < 3; i++) { int set = i; waves[i] = Still("Waves", k => RiverBoatShapes.Waves(k, set), transform).transform; Instantiate(waves[i].gameObject, waves[i]).transform.localPosition = new Vector3(-RiverBoatShapes.WaveSpan, 0, 0); }
            Still("Foam", RiverBoatShapes.Foam, transform); glints = Still("Glints", RiverBoatShapes.Glints, transform);
            for (int i = 0; i < wake.Length; i++) { int part = i; wake[i] = Still("Wake", k => RiverBoatShapes.Wake(k, part), transform); }

            // kıyı
            for (int i = 0; i < shore.Length; i++)
            {
                int slice = i; shore[i] = Still("Shore" + i, k => { RiverShoreShapes.Slice(k, slice); RiverShoreShapes.Offing(k, slice); if (slice == 0) RiverShoreShapes.Pier(k); }, transform).transform;
                shine[i] = Still("Shine", k => RiverShoreShapes.Shine(k, slice), shore[i]);
            }
            paddles = EngineSound.OnBoat(vessel.wheels[0].transform, transform.position, .6f); horn = gameObject.AddComponent<AudioSource>(); horn.spatialBlend = 0; gone = RiverVoyage.Gone(Trip); Flow(0);
            night = Mood.I && !Mood.I.day ? 1 : 0;
            vessel.Lower(); Paint();
        }

        void Lamp(Vector3 at, Pal colour, float range, float power)
        {
            var l = new GameObject("Lamp").AddComponent<Light>(); l.transform.SetParent(body, false); l.transform.localPosition = at;
            (l.type, l.color, l.range, l.shadows) = (LightType.Point, Palette.Get(colour), range, LightShadows.None); lamps.Add((l, power));
        }

        // ---------- her kare ----------
        void LateUpdate()
        {
            if (Game.I != of || !IsoCamera.I || !World.I) { Hide(); return; }
            float dt = Time.unscaledDeltaTime; clock += dt;
            if (quarter != IsoCamera.I.quarter) { quarter = IsoCamera.I.quarter; Frame(); }
            if (!aboard) IsoCamera.I.transform.position += Far;
            if (tour >= 0 && (tour += dt / RiverVoyage.Seconds) >= 1) tour = -1;
            Flow(dt);
            night = Mathf.MoveTowards(night, Mood.I && !Mood.I.day ? 1 : 0, dt * .9f);
            vessel.Lower(); Paint();
        }

        // ---------- yolculuk (#838) ----------
        /// F1: gemi hemen iskeleden ayrılır, gecenin saatine bakmaz. from: yolun kaçta kaçından başlasın.
        public void Sail(float from = 0) { tour = Mathf.Clamp01(from); gone = RiverVoyage.Gone(tour); away = from > 0; }
        /// Yolun neresinde: 0 ve 1 iskelede. Gece 23:00 ile 03:00 arasını oyunun saati verir.
        public float Trip => tour >= 0 ? tour : of != null && of.Phase == Phase.Night ? RiverVoyage.At(of.Clock) : 0;

        /// Gemi yerinde durur; kıyı, dalga ve iz akar.
        void Flow(float dt)
        {
            float trip = Trip, now = RiverVoyage.Gone(trip), moved = Mathf.Max(0, now - gone), speed = dt > 0 ? moved / dt : 0; gone = now;
            bool left = trip > 0 && trip < 1; if (left && !away) Whistle(horn); away = left;
            foreach (var g in vessel.wheels) g.transform.Rotate(0, 0, moved / RiverBoatShapes.WheelR * Mathf.Rad2Deg); // burun -x'te: alttaki pal kıça doğru iter
            drift += moved + dt * .3f;
            for (int i = 0; i < waves.Length; i++) waves[i].localPosition = new Vector3(Mathf.Repeat(drift + i * 40, RiverBoatShapes.WaveSpan), Mathf.Sin(clock * .9f + i * 2) * .012f, 0);
            float power = RiverVoyage.Power(trip), off = RiverVoyage.Off(trip);
            for (int i = 0; i < wake.Length; i++) { wake[i].SetActive(power > .12f + i * .3f); wake[i].transform.localPosition = new Vector3(Mathf.Sin(clock * 3 + i) * .12f, 0, 0); }
            for (int i = 0; i < shore.Length; i++) shore[i].localPosition = new Vector3(RiverVoyage.SliceX(i, now), 0, off);
            float sway = aboard ? 0 : Settings.BoatSway ? Mathf.Lerp(.4f, 1, power) : 0;
            body.localRotation = Quaternion.Euler(Mathf.Sin(clock * .8f) * .55f * sway, 0, Mathf.Sin(clock * .55f + 1) * .2f * sway); body.localPosition = new Vector3(0, Mathf.Sin(clock * .7f) * .03f * sway, 0);
            if (paddles) paddles.Speed = speed;
        }
        internal static void Whistle(AudioSource horn)
        {
            if (!horn || Sfx.Muted) return;
            if (!whistle) { var d = EngineSound.Whistle(); whistle = AudioClip.Create("boat whistle", d.Length, 1, Synth.Hz, false); whistle.SetData(d, 0); }
            horn.PlayOneShot(whistle, .55f * Sfx.Level(SoundPart.Crowd));
        }

        /// Geminin tamamı, arayüzün boş bıraktığı yerin ortasında (IsoCamera.Frame gibi).
        static void Frame()
        {
            const float top = .1f; float bottom = Hud.I && Hud.I.DrawerOpen ? .3f : .2f; var cam = IsoCamera.I;
            cam.size = Tall / (1 - top - bottom);
            cam.target = Quaternion.Euler(0, cam.Yaw, 0) * Vector3.back * ((bottom - top) * cam.size / Mathf.Sin(IsoCamera.Pitch * Mathf.Deg2Rad));
        }

        /// Kameraya yakın duvarlar ve arka kabin alçalır, salon hep görünür.
        /// Su, mekânın çevresi gibi arka planın rengine karışır (Surroundings): kenarı görünmez.
        void Paint()
        {
            var back = IsoCamera.I ? IsoCamera.I.cam.backgroundColor.linear : Color.black; float share = Mathf.Lerp(.8f, .55f, night), g = Mathf.LinearToGammaSpace(share);
            sea.SetColor(Base, new Color(g, g, g)); sea.SetColor(Emission, back * (1 - share));
            foreach (var (light, power) in lamps) light.intensity = power * Mathf.Lerp(.25f, 1, night);
            glints.SetActive(night > .5f); shoreGlow.SetColor(Base, glowColor * Mathf.Lerp(.45f, 1, night));
            foreach (var s in shine) s.SetActive(night > .5f);
        }
    }
}

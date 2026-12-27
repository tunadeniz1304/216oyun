using System;
using System.Collections.Generic;
using UnityEngine;

namespace Casino.Tycoon
{
    /// Nehir gemisi (#826): yandan çarklı, ışıklı, hazır döşenmiş vapur. Şimdilik yalnız F1 menüsünden bakılır; gemi gecesi ayrı iştir.
    /// Oyuncunun salonuna ve kaydına dokunmaz: gemi salondan çok uzakta kurulur, kamera oraya kayar.
    [DefaultExecutionOrder(100)] // IsoCamera'dan sonra
    public class RiverBoat : MonoBehaviour
    {
        /// Salonun ölçüsü, metre.
        public const float Width = 16, Depth = 7.6f;
        /// Geminin ortası. Salonun ışığı, eşyası ve tıklamaları buraya yetişmez.
        public static readonly Vector3 Far = new(0, 0, 600);
        /// Geminin ekrandaki yarı yüksekliği, metre.
        const float Tall = 10.4f;
        const int Carpet = 2; // Mats.FloorNames: lacivert halı

        public static RiverBoat I { get; private set; }

        // ---------- salon ----------
        /// Geminin hazır döşenmiş salonu: iki rulet, bir blackjack, altı slot, küçük bar, sahne köşesi. Kapı baş güverteye açılır.
        public static LayoutData Hall()
        {
            var l = new LayoutData { room = new RoomData { w = Width, d = Depth, wood = 3, floor = Carpet } };
            void Put(string type, float x, float z, float rot = 0, float len = 0, float wid = 0)
            {
                var d = Catalog.Get(type).NewData();
                (d.id, d.x, d.z, d.rot) = (l.nextId++, x, z, rot);
                if (len > 0) d.len = len;
                if (wid > 0) d.wid = wid;
                l.items.Add(d);
            }
            Put("slot", -4.4f, 3.2f, 0, 6);
            Put("roulette", -4.4f, -1.5f, 0, 3);
            Put("roulette", .4f, -1.5f, 0, 3);
            Put("blackjack", .6f, 2.1f, 0, 2.4f);
            Put("bar", 6.2f, -1.9f, 90, 2.8f);
            Put("barshelf", 7.6f, -1.9f, 90, 2.4f);
            Put("stage", 6.86f, 2.24f, 90, 3, 2.2f);
            Put("curtain", 7.76f, 2.24f, 90, 3);
            Put("piano", 6.94f, 3.02f, 90);
            Put("mic", 6.26f, 1.79f, 90);
            Put("plant", -7.5f, 3.3f);
            Put("plant", -7.5f, -3.3f);
            return l;
        }

        // ---------- açmak ve kapatmak ----------
        public static void Show()
        {
            if (I) return;
            var g = new GameObject("RiverBoat"); g.transform.position = Far;
            I = g.AddComponent<RiverBoat>(); I.Build();
        }
        public static void Hide()
        {
            if (!I) return;
            var g = I.gameObject; I = null;
            if (Application.isPlaying) Destroy(g); else DestroyImmediate(g);
            if (IsoCamera.I && World.I) IsoCamera.I.Frame();
        }
        void OnDestroy() { if (I == this) I = null; if (sea) { if (Application.isPlaying) Destroy(sea); else DestroyImmediate(sea); } }

        Game of; Material sea; float night, clock; int quarter = int.MinValue;
        readonly GameObject[] high = new GameObject[4], low = new GameObject[4], wheels = new GameObject[2];
        readonly Transform[] waves = new Transform[3];
        readonly List<(Light light, float power)> lamps = new();
        GameObject cabin, engine, glints;
        public readonly List<PlacedItem> items = new();

        static readonly int Base = Shader.PropertyToID("_BaseColor"), Emission = Shader.PropertyToID("_EmissionColor");

        GameObject Part(string name, Action<MeshKit> draw, Vector3 at = default, bool shadows = true)
        {
            var k = new MeshKit(); draw(k); return Mats.Spawn(name, k, transform, at, shadows);
        }

        void Build()
        {
            of = Game.I;
            var hall = Hall(); float w = Width / 2, d = Depth / 2;
            Part("Hull", RiverBoatShapes.Hull); Part("Rail", RiverBoatShapes.Rail); Part("Strings", RiverBoatShapes.Lights, default, false); Part("Funnels", RiverBoatShapes.Funnels);
            cabin = Part("Cabin", k => RiverBoatShapes.Cabin(k, w + RoomView.T, true)); engine = Part("EngineRoom", k => RiverBoatShapes.Cabin(k, w + RoomView.T, false));
            for (int i = 0; i < 2; i++)
            {
                int side = i * 2 - 1; Part("WheelHouse", k => RiverBoatShapes.WheelHouse(k, side));
                wheels[i] = Part("Wheel", RiverBoatShapes.Wheel, new Vector3(RiverBoatShapes.WheelX, RiverBoatShapes.WheelY, side * RiverBoatShapes.WheelZ));
            }

            // salon
            Floor(w, d);
            for (int i = 0; i < 4; i++)
            {
                int wall = i; float e = i % 2 == 0 ? w : d; var rot = Quaternion.Euler(0, i * 90, 0); var at = rot * new Vector3(0, 0, i % 2 == 0 ? d : w);
                foreach (bool hi in new[] { true, false })
                {
                    var g = Part((hi ? "High" : "Low") + i, k => RiverBoatShapes.Wall(k, wall, e, hi), at); g.transform.localRotation = rot; (hi ? high : low)[i] = g;
                }
                if (i == World.DoorWall) Part("Door", k => RoomView.Door(k, null), at).transform.localRotation = rot;
            }
            foreach (var item in hall.items)
            {
                var p = new GameObject(item.type + "_" + item.id).AddComponent<PlacedItem>(); p.transform.SetParent(transform, false);
                bool onStage = item.type is "piano" or "mic" or "curtain"; // sahnenin üstündekiler (World.Elevation)
                p.Set(item, Far + new Vector3(item.x, onStage ? .28f : 0, item.z), Quaternion.Euler(0, item.rot, 0), false);
                p.SetPickable(false); // salonun eşyası değil: seçilmesin
                items.Add(p);
            }
            foreach (float x in new[] { -5.4f, -.6f, 4 }) Lamp(new Vector3(x, 2.4f, 0), Pal.GlowWarm, 6, 5);
            Lamp(new Vector3(6, 2.3f, 2.2f), Pal.GlowPink, 4, 4); Lamp(new Vector3(6.6f, 2.1f, -1.9f), Pal.GlowWarm, 3.6f, 4); Lamp(new Vector3(-10.8f, 2.2f, 0), Pal.GlowWarm, 5, 4);

            // su
            sea = Instantiate(Resources.Load<Material>("Mats/Backdrop"));
            Part("Water", RiverBoatShapes.Water, default, false).GetComponent<MeshRenderer>().sharedMaterial = sea;
            for (int i = 0; i < 3; i++) { int set = i; var g = Part("Waves", k => RiverBoatShapes.Waves(k, set), default, false); g.GetComponent<MeshRenderer>().sharedMaterial = sea; waves[i] = g.transform; }
            Part("Foam", RiverBoatShapes.Foam, default, false).GetComponent<MeshRenderer>().sharedMaterial = sea;
            glints = Part("Glints", RiverBoatShapes.Glints, default, false);
            night = Mood.I && !Mood.I.day ? 1 : 0;
            Look(); Paint();
        }

        void Floor(float w, float d)
        {
            const float tile = 1.5f; var g = new GameObject("Floor"); g.transform.SetParent(transform, false);
            var m = new Mesh { name = "BoatFloor" };
            m.vertices = new[] { new Vector3(-w, 0, -d), new(-w, 0, d), new(w, 0, d), new(w, 0, -d) };
            m.uv = new[] { new Vector2(0, 0), new(0, d * 2 / tile), new(w * 2 / tile, d * 2 / tile), new(w * 2 / tile, 0) };
            m.normals = new[] { Vector3.up, Vector3.up, Vector3.up, Vector3.up }; m.triangles = new[] { 0, 1, 2, 0, 2, 3 };
            m.RecalculateTangents(); m.RecalculateBounds();
            g.AddComponent<MeshFilter>().sharedMesh = m; g.AddComponent<MeshRenderer>().sharedMaterial = Mats.Floor(Carpet);
        }

        void Lamp(Vector3 at, Pal colour, float range, float power)
        {
            var l = new GameObject("Lamp").AddComponent<Light>(); l.transform.SetParent(transform, false); l.transform.localPosition = at;
            (l.type, l.color, l.range, l.shadows) = (LightType.Point, Palette.Get(colour), range, LightShadows.None); lamps.Add((l, power));
        }

        // ---------- her kare ----------
        void LateUpdate()
        {
            if (Game.I != of || !IsoCamera.I || !World.I) { Hide(); return; }
            float dt = Time.unscaledDeltaTime; clock += dt;
            if (quarter != IsoCamera.I.quarter) { quarter = IsoCamera.I.quarter; Frame(); }
            IsoCamera.I.transform.position += Far;
            foreach (var g in wheels) g.transform.Rotate(0, 0, 34 * dt); // burun -x'te: alttaki pal kıça doğru iter
            for (int i = 0; i < waves.Length; i++) waves[i].localPosition = new Vector3(Mathf.Repeat(clock * .5f + i * 2, 6) - 3, Mathf.Sin(clock * .9f + i * 2) * .012f, 0);
            night = Mathf.MoveTowards(night, Mood.I && !Mood.I.day ? 1 : 0, dt * .9f);
            Look(); Paint();
        }

        /// Geminin tamamı, arayüzün boş bıraktığı yerin ortasında (IsoCamera.Frame gibi).
        static void Frame()
        {
            const float top = .1f; float bottom = Hud.I && Hud.I.DrawerOpen ? .3f : .2f; var cam = IsoCamera.I;
            cam.size = Tall / (1 - top - bottom);
            cam.target = Quaternion.Euler(0, cam.Yaw, 0) * Vector3.back * ((bottom - top) * cam.size / Mathf.Sin(IsoCamera.Pitch * Mathf.Deg2Rad));
        }

        /// Kameraya yakın duvarlar ve arka kabin alçalır, salon hep görünür.
        void Look()
        {
            for (int i = 0; i < 4; i++) { bool up = High(i); high[i].SetActive(up); low[i].SetActive(!up); }
            cabin.SetActive(High(1)); engine.SetActive(!High(1));
        }
        static bool High(int wall)
        {
            if (World.I && World.I.WallsDown) return false;
            float yaw = IsoCamera.I ? IsoCamera.I.Yaw : 45;
            return Vector3.Dot(Quaternion.Euler(0, wall * 90, 0) * Vector3.forward, Quaternion.Euler(0, yaw, 0) * Vector3.forward) > .15f;
        }

        /// Su, mekânın çevresi gibi arka planın rengine karışır (Surroundings): kenarı görünmez.
        void Paint()
        {
            var back = IsoCamera.I ? IsoCamera.I.cam.backgroundColor.linear : Color.black; float share = Mathf.Lerp(.8f, .55f, night), g = Mathf.LinearToGammaSpace(share);
            sea.SetColor(Base, new Color(g, g, g)); sea.SetColor(Emission, back * (1 - share));
            foreach (var (light, power) in lamps) light.intensity = power * Mathf.Lerp(.25f, 1, night);
            glints.SetActive(night > .5f);
        }
    }
}

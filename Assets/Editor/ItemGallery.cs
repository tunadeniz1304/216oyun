using System;
using System.IO;
using Casino.Tycoon;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;
using Random = UnityEngine.Random;

namespace Casino.EditorTools
{
    /// House Edge ile gelen eşyaların tek resmi: üstte hepsi bir salonda, eskilerin yanında; altta tek tek yakından.
    /// Builds/items_new.png dosyasına yazar. Açık sahneye dokunmaz.
    public static class ItemGallery
    {
        const int CellW = 400, CellH = 350, Cols = 7, HallH = 1500; const float Metres = 2.4f;
        static readonly Vector3 Far = new(500, -500, 500); // sahnedekiler kadraja girmesin

        [MenuItem("Casino/Yeni Eşya Galerisi")]
        public static void Run()
        {
            var oldWorld = World.I; var oldRandom = Random.state; var light = new Lighting(); var root = new GameObject("ItemGallery") { hideFlags = HideFlags.DontSave };
            try
            {
                Random.InitState(310); light.UseGame(); var world = World.I = root.AddComponent<World>(); int w = CellW * Cols, rows = 2; var sheet = new Texture2D(w, HallH + rows * CellH, TextureFormat.RGB24, false);
                var sun = new GameObject("Sun").AddComponent<Light>(); sun.transform.SetParent(root.transform); sun.type = LightType.Directional; sun.color = new Color(1, .941f, .847f); sun.intensity = 1.25f; sun.shadows = LightShadows.Soft; sun.shadowStrength = .62f; sun.transform.rotation = Quaternion.Euler(50, 12, 0);
                Hall(world, sheet, w); Cells(root, sheet); sheet.Apply();
                string dir = Path.Combine(Directory.GetParent(Application.dataPath).FullName, "Builds"); Directory.CreateDirectory(dir); string path = Path.Combine(dir, "items_new.png"); File.WriteAllBytes(path, sheet.EncodeToPNG()); Object.DestroyImmediate(sheet); Debug.Log("ESYA GALERISI OK " + path);
            }
            finally { Object.DestroyImmediate(root); World.I = oldWorld; Random.state = oldRandom; light.Restore(); }
        }

        // ---------- salon ----------
        static void Hall(World world, Texture2D sheet, int width)
        {
            var hall = new GameObject("Hall"); hall.transform.SetParent(world.transform, false); var l = world.data = new LayoutData(); l.room.w = 13; l.room.d = 10; l.room.wall = 2; l.room.floor = 4;
            world.room = new GameObject("Room").AddComponent<RoomView>(); world.room.transform.SetParent(hall.transform, false); world.room.Build(l);
            PlacedItem Add(string type, float x, float z, float rot = 0, Action<ItemData> set = null)
            {
                var d = Catalog.Get(type).NewData(); d.id = l.nextId++; d.x = x; d.z = z; d.rot = rot; set?.Invoke(d); if (!world.CanPlace(d, out var why)) Debug.LogWarning($"Galeri: {type} buraya sığmıyor: {why}"); l.items.Add(d);
                var p = new GameObject(type).AddComponent<PlacedItem>(); p.transform.SetParent(hall.transform); var (pos, q) = world.Pose(d); p.Set(d, pos, q, false); world.items[d.id] = p; return p;
            }
            void Wall(string type, int host, float u, Action<ItemData> set = null) => Add(type, 0, 0, 0, d => { d.host = host; d.u = u; set?.Invoke(d); });

            // yeniler
            Add("coats", -5.4f, 4.7f); Add("wc", -3.9f, 4.65f); Add("wc", -3f, 4.58f, 0, d => d.variant = 1); Add("jukebox", .5f, 4.65f); Add("radio", 6.25f, -2.6f, 90); Add("register", 3.05f, 3.3f); Add("chandelier", -.6f, -.1f);
            Wall("aircon", -1, -1.4f); Wall("payphone", -1, -2.6f); Wall("camera", -1, 6.1f, d => d.variant = 1); Wall("camera", -2, -1.7f); Wall("aircon", -2, 2.7f, d => d.colA = 1); Wall("payphone", -2, 1.45f, d => d.colA = 2);
            // eskiler: boy ve renk karşılaştırması
            Add("bar", 4.9f, 3.3f, 0, d => d.len = 2.8f); Add("barshelf", 4.9f, 4.8f, 0, d => d.len = 2.6f); Add("roulette", -.6f, .1f); Add("slot", 5.9f, .2f, 90, d => d.len = 2); Add("plant", 1.55f, 4.7f); Add("safe", 6.1f, -4.4f, 90); Add("armchair", 4.4f, -3.5f, 90); Add("hilo", -3.6f, -2.6f); Add("plant", -6.2f, 1.9f, 0, d => d.variant = 1);
            Wall("neon", -1, 2.45f); Wall("painting", -1, .3f, d => d.variant = 5); Wall("clock", -1, 1.3f); Wall("tv", -2, -3.2f);
            world.Repose();

            for (int i = 0; i < Litter.Kinds; i++) Litter.Drop(new Vector2(1.2f + i * 1.15f, -2.7f + i * .35f), i, i * 40);
            void Stand(Role r, float x, float z, float yaw, Act act = Act.Idle) => Person(hall.transform, new Vector3(x, 0, z), yaw, r, act);
            Stand(Role.Guest, -2.1f, 3.3f, 10); Stand(Role.Guest, .5f, 3.4f, 0, Act.Look); Stand(Role.Guest, -4.7f, 3.2f, 200); Stand(Role.Guard, 5.1f, -1.1f, 250); Stand(Role.Janitor, .4f, -2.1f, 130, Act.Sweep); Stand(Role.Bartender, 4.4f, 4.05f, 180, Act.Tend); Stand(Role.Dealer, -1f, 1.25f, 180, Act.Deal);

            var rot = Quaternion.Euler(IsoCamera.Pitch, 45, 0); var cam = Cam(hall.transform, 6.25f, new Color(.165f, .255f, .333f)); cam.transform.SetPositionAndRotation(new Vector3(.2f, .95f, .2f) - rot * Vector3.forward * 45, rot); Shoot(cam, sheet, width, HallH, 0, 2 * CellH);
            Litter.Clear(); world.items.Clear(); Object.DestroyImmediate(hall);
        }

        // ---------- yakından ----------
        static void Cells(GameObject root, Texture2D sheet)
        {
            int n = 0; void Cell(string type, float aim, bool person = true, int variant = 0, float zoom = 1) => Shot(root, sheet, n++, aim, zoom, t =>
            {
                var def = Catalog.Get(type); var d = def.NewData(); d.variant = variant; if (type == "slot") d.len = 1; float x = person ? .3f : 0; if (def.wall) Backdrop(t); Model(t, d, new Vector3(x, def.wall ? def.hDef : 0, def.wall ? .5f : 0)); if (person) Person(t, new Vector3(x - (d.type == "coats" ? 1.12f : .85f), 0, -.1f), 190, Role.Guest, Act.Idle);
            });
            Cell("aircon", 2.3f, false); Cell("camera", 2.45f, false, 1, .6f); Cell("payphone", 1.15f, false); Cell("chandelier", 2.3f, false); Cell("jukebox", .75f); Cell("radio", .6f); Cell("register", .75f);
            Cell("wc", .8f); Cell("wc", .7f, true, 1); Cell("coats", .95f, true, 0, 1.15f); for (int i = 0; i < Litter.Kinds; i++) { int kind = i; Shot(root, sheet, n++, .05f, .55f, t => { var k = new MeshKit(); Shapes.Litter(k, kind); Mats.Spawn("Litter", k, t); }); } Cell("slot", .85f);
        }

        static void Shot(GameObject root, Texture2D sheet, int i, float aim, float zoom, Action<Transform> fill)
        {
            var stage = new GameObject("Cell").transform; stage.SetParent(root.transform); stage.position = Far; var floor = new MeshKit(); floor.Box(new Vector3(0, -.05f, 0), new Vector3(9, .1f, 9), Pal.Beige, .01f); Mats.Spawn("Floor", floor, stage); fill(stage);
            var rot = Quaternion.Euler(28, 30, 0); var cam = Cam(stage, Metres * CellH / CellW / 2 * zoom, ThumbStudio.Back); cam.transform.SetPositionAndRotation(Far + Vector3.up * aim - rot * Vector3.forward * 20, rot); Shoot(cam, sheet, CellW, CellH, i % Cols * CellW, (1 - i / Cols) * CellH); Object.DestroyImmediate(stage.gameObject);
        }
        static void Backdrop(Transform t) { var k = new MeshKit(); k.Box(new Vector3(0, 1.5f, .55f), new Vector3(9, 3.2f, .1f), Pal.WallGreen, .01f); k.Box(new Vector3(0, .4f, .54f), new Vector3(9, .8f, .1f), Pal.WoodMid, .01f); k.Box(new Vector3(0, .82f, .5f), new Vector3(9, .05f, .07f), Pal.Gold, .014f); Mats.Spawn("Wall", k, t); }
        static void Model(Transform t, ItemData d, Vector3 at) { var b = Catalog.Build(d); var g = new GameObject(d.type).transform; g.SetParent(t, false); g.localPosition = at; Mats.Spawn("Body", b.mesh, b.subs, g); foreach (var (kind, mesh, subs, p) in b.partMeshes) if (!Casino.Tycoon.TableBets.IsLive(kind)) Mats.Spawn(kind, mesh, subs, g, p); foreach (var l in b.lights) Mats.AddLight(g, l); }
        static void Person(Transform t, Vector3 at, float yaw, Role r, Act act) { var g = new GameObject(r.ToString()); g.transform.SetParent(t, false); g.transform.localPosition = at; g.transform.localRotation = Quaternion.Euler(0, yaw, 0); var b = g.AddComponent<PersonBody>(); b.Init(Look.For(r)); b.act = act; b.PoseAt(.4f); }

        // ---------- kamera ----------
        static Camera Cam(Transform parent, float size, Color back)
        {
            var cam = new GameObject("Cam").AddComponent<Camera>(); cam.transform.SetParent(parent); cam.enabled = false; cam.orthographic = true; cam.orthographicSize = size; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = back; cam.nearClipPlane = 1; cam.farClipPlane = 110; cam.allowHDR = false; cam.allowMSAA = true; var x = cam.GetUniversalAdditionalCameraData(); x.renderPostProcessing = false; x.renderShadows = true; return cam;
        }
        static void Shoot(Camera cam, Texture2D sheet, int w, int h, int x, int y)
        {
            var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32) { antiAliasing = 8 }; cam.targetTexture = rt; cam.Render(); var old = RenderTexture.active; RenderTexture.active = rt; sheet.ReadPixels(new Rect(0, 0, w, h), x, y); RenderTexture.active = old; cam.targetTexture = null; rt.Release(); Object.DestroyImmediate(rt);
        }

        /// Sahnenin ortam ışığını oyununkiyle değiştirir, iş bitince geri koyar.
        class Lighting
        {
            readonly AmbientMode mode = RenderSettings.ambientMode; readonly Color sky = RenderSettings.ambientSkyColor, mid = RenderSettings.ambientEquatorColor, low = RenderSettings.ambientGroundColor; readonly bool fog = RenderSettings.fog; readonly float reflect = RenderSettings.reflectionIntensity;
            public void UseGame() { RenderSettings.ambientMode = AmbientMode.Trilight; RenderSettings.ambientSkyColor = new Color(.62f, .64f, .72f); RenderSettings.ambientEquatorColor = new Color(.5f, .46f, .48f); RenderSettings.ambientGroundColor = new Color(.3f, .25f, .25f); RenderSettings.fog = false; RenderSettings.reflectionIntensity = .35f; }
            public void Restore() { RenderSettings.ambientMode = mode; RenderSettings.ambientSkyColor = sky; RenderSettings.ambientEquatorColor = mid; RenderSettings.ambientGroundColor = low; RenderSettings.fog = fog; RenderSettings.reflectionIntensity = reflect; }
        }
    }
}

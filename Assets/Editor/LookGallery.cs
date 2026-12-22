using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;
using Random = UnityEngine.Random;

namespace Casino.EditorTools
{
    /// Karakter görünüşlerini Builds/ altına resim olarak döker. Sahneye dokunmaz.
    public static class LookGallery
    {
        static readonly Vector3 Far = new(500, -500, 500); // sahnedekiler kadraja girmesin

        struct Item
        {
            public Look look; public Act act; public float time, yaw;
            public Item(Look look, Act act = Act.Idle, float time = 0, float yaw = 0) { this.look = look; this.act = act; this.time = time; this.yaw = yaw; }
        }

        [MenuItem("Casino/Görünüş Galerisi")]
        public static void Run()
        {
            var oldWorld = World.I;
            var oldRandom = Random.state;
            var root = new GameObject("LookGallery") { hideFlags = HideFlags.DontSave };
            try
            {
                World.I = root.AddComponent<World>();
                Random.InitState(309);
                string dir = Path.Combine(Directory.GetParent(Application.dataPath).FullName, "Builds");
                Directory.CreateDirectory(dir);

                var types = new List<Item>();
                foreach (Role r in Enum.GetValues(typeof(Role))) if (r.IsStaff()) types.Add(new Item(Look.For(r), r == Role.Doorman ? Act.Post : Act.Idle));
                foreach (GuestType t in Enum.GetValues(typeof(GuestType))) if (t != GuestType.None) types.Add(new Item(Look.For(t)));
                Sheet(root, Path.Combine(dir, "looks_types.png"), types, 6, 320, 30, Person);

                var faces = new List<Item>();
                foreach (Face f in Enum.GetValues(typeof(Face))) faces.Add(new Item(Look.Of(f)));
                Sheet(root, Path.Combine(dir, "looks_faces.png"), faces, 4, 400, 20, Person);

                // ipuçları: aynı misafir sıradan, hileci ve sivil polis olarak, yakından
                var clues = new List<Item>();
                Random.InitState(11); var plain = Look.For(Role.Guest);
                var cheat = plain; cheat.guest = GuestType.Cheat; cheat.gear = Gear.SleeveCard;
                var police = plain; police.guest = GuestType.Undercover; police.gear = Gear.Earpiece;
                foreach (float yaw in new[] { 0f, -55f })
                    foreach (var l in new[] { plain, cheat, police }) clues.Add(new Item(l, Act.Idle, 0, yaw));
                Sheet(root, Path.Combine(dir, "looks_clues.png"), clues, 3, 520, 14, Person);

                var acts = new List<Item>();
                foreach (var (role, act, step) in new[] { (Role.Technician, Act.Fix, .22f), (Role.Janitor, Act.Sweep, .6f), (Role.Doorman, Act.Post, 1.7f) })
                {
                    Random.InitState(77); var l = Look.For(role);
                    for (int i = 0; i < 3; i++) acts.Add(new Item(l, act, i * step, -40));
                }
                Sheet(root, Path.Combine(dir, "looks_acts.png"), acts, 3, 560, 30, Action);
                Debug.Log("GALERI OK " + dir);
            }
            finally
            {
                Object.DestroyImmediate(root);
                World.I = oldWorld;
                Random.state = oldRandom;
            }
        }

        /// Bir kişiye ayrılan alan (genişlik, yükseklik) ve bakılan yükseklik.
        static readonly (float w, float h, float aim) Person = (1.05f, 1.45f, .58f), Action = (1.6f, 1.75f, .42f);

        /// Kişileri ızgaraya dizer ve oyundaki gibi yukarıdan, eğik ve ortografik çeker.
        static void Sheet(GameObject root, string path, List<Item> items, int cols, int cellPixels, float pitch, (float w, float h, float aim) cell)
        {
            int rows = (items.Count + cols - 1) / cols, cellHeight = Mathf.RoundToInt(cellPixels * cell.h / cell.w), w = cols * cellPixels, h = rows * cellHeight;
            var sheet = new Texture2D(w, h, TextureFormat.RGB24, false);
            var stage = new GameObject("Sheet"); stage.transform.SetParent(root.transform);

            var lamp = new GameObject("Sun").AddComponent<Light>(); lamp.transform.SetParent(stage.transform);
            lamp.type = LightType.Directional; lamp.intensity = 1.1f; lamp.color = new Color(1, .96f, .9f);
            lamp.transform.rotation = Quaternion.Euler(40, 160, 0);

            var cam = new GameObject("Cam").AddComponent<Camera>(); cam.transform.SetParent(stage.transform);
            cam.enabled = false; cam.orthographic = true; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = ThumbStudio.Back;
            cam.nearClipPlane = .1f; cam.farClipPlane = 30; cam.allowHDR = false; cam.allowMSAA = true; cam.orthographicSize = cell.h / 2;
            var extra = cam.GetUniversalAdditionalCameraData(); extra.renderPostProcessing = false; extra.renderShadows = false;
            var rt = new RenderTexture(cellPixels, cellHeight, 24, RenderTextureFormat.ARGB32) { antiAliasing = 8 };
            cam.targetTexture = rt;

            var fill = new Color[w * h];
            for (int i = 0; i < fill.Length; i++) fill[i] = ThumbStudio.Back;
            sheet.SetPixels(fill);

            var look = Quaternion.Euler(pitch, 180, 0);
            for (int i = 0; i < items.Count; i++)
            {
                var it = items[i];
                var go = new GameObject("Person"); go.transform.SetParent(stage.transform);
                go.transform.SetPositionAndRotation(Far, Quaternion.Euler(0, it.yaw, 0));
                var body = go.AddComponent<PersonBody>(); body.Init(it.look); body.act = it.act; body.PoseAt(it.time);
                cam.transform.SetPositionAndRotation(Far + Vector3.up * cell.aim - look * Vector3.forward * 8, look);
                cam.Render();
                var old = RenderTexture.active; RenderTexture.active = rt;
                sheet.ReadPixels(new Rect(0, 0, rt.width, rt.height), i % cols * cellPixels, h - (i / cols + 1) * rt.height);
                RenderTexture.active = old;
                Object.DestroyImmediate(go);
            }

            sheet.Apply();
            File.WriteAllBytes(path, sheet.EncodeToPNG());
            cam.targetTexture = null; rt.Release();
            Object.DestroyImmediate(rt); Object.DestroyImmediate(sheet); Object.DestroyImmediate(stage);
        }
    }
}

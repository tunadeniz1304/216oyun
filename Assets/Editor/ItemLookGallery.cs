using System;
using System.Collections;
using System.IO;
using Casino.Tycoon;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
using static Casino.EditorTools.PlayGallery;

namespace Casino.EditorTools
{
    /// Yeniden çizilen eşyaya yakından bakış (#1207): dört yandan, oyunun kendi kamerasından ve katalog resmi. Builds/look_*.png.
    /// Başka eşya için: HE_ITEMS=aquarium,cigmachine
    public static class ItemLookGallery
    {
        [MenuItem("Casino/Eşyaya Yakından Bak")]
        public static void Run() => PlayGallery.Run("ESYA", Walk);

        static IsoCamera Cam => IsoCamera.I;

        static IEnumerator Walk()
        {
            var names = (Environment.GetEnvironmentVariable("HE_ITEMS") ?? "samovar").Split(',');
            GameRunner.I.StartNew(); yield return 5;
            var g = Game.I;
            g.Find<Moving>().Jump(2); yield return 5; IntroStage.I.End();
            g.Find<FirstNight>().Again(false); g.Find<Renovation>().DoAll(); yield return 20;
            foreach (var name in names)
            {
                var p = Put(name);
                Check(p, name + " için yer yok"); if (!p) continue;
                yield return 10;
                Root.style.display = DisplayStyle.None;
                float tall = Mathf.Max(p.def.build == null ? 1.5f : Catalog.Build(p.data).height, .8f);
                foreach (int yaw in new[] { 25, 115, 205, 295 })
                {
                    Cam.close = new CloseView { at = p.transform.position + Vector3.up * tall * .52f, yaw = p.transform.eulerAngles.y + yaw, pitch = 24, size = tall * .56f };
                    Cam.closer = 1; yield return 25;
                    Shot($"look_{name}_{yaw}"); yield return 1;
                }
                Cam.closer = 0; Cam.target = p.transform.position; Cam.size = 1.8f; yield return 60;
                Shot($"look_{name}_game"); yield return 1;
                Root.style.display = DisplayStyle.Flex;
                for (int i = 0; i < 300 && !ThumbStudio.Pics.ContainsKey(name); i++) yield return 1;
                if (ThumbStudio.Pics.TryGetValue(name, out var pic)) Save(pic, $"look_{name}_shop");
                else Check(false, name + " katalog resmi çıkmadı");
            }
        }

        static PlacedItem Put(string type)
        {
            var d = Catalog.Get(type).NewData();
            var hall = HallPlan.Hall(World.I.data);
            for (float z = hall.center.y; z > hall.yMin + 1; z -= .5f)
                for (float x = hall.center.x - 2; x < hall.xMax - 1; x += .25f) { (d.x, d.z) = (x, z); if (World.I.CanPlace(d, out _)) return World.I.Add(d); }
            return ItemShop.FindSpot(World.I, d) ? World.I.Add(d) : null;
        }

        static void Save(Texture2D pic, string name)
        {
            var rt = RenderTexture.GetTemporary(pic.width, pic.height); Graphics.Blit(pic, rt);
            var old = RenderTexture.active; RenderTexture.active = rt;
            var copy = new Texture2D(pic.width, pic.height); copy.ReadPixels(new Rect(0, 0, pic.width, pic.height), 0, 0); copy.Apply();
            RenderTexture.active = old; RenderTexture.ReleaseTemporary(rt);
            File.WriteAllBytes(Path.Combine(Directory.GetParent(Application.dataPath).FullName, "Builds", name + ".png"), copy.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(copy);
        }
    }
}

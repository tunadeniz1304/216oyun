using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using Casino.Tycoon;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
using static Casino.EditorTools.PlayGallery;
using Stopwatch = System.Diagnostics.Stopwatch;

namespace Casino.EditorTools
{
    public static class FigureLoadGallery
    {
        [MenuItem("Casino/Kişi Hızı Galerisi")]
        public static void Run() => PlayGallery.Run("KISIHIZ", Walk);

        static IEnumerator Walk()
        {
            var names = Directory.GetFiles("Assets/Resources/Models/People", "*.bytes")
                .Select(x => Path.GetFileNameWithoutExtension(x)).OrderBy(x => x, StringComparer.Ordinal).ToArray();
            Check(names.Length == 179, $"Kişi sayısı {names.Length}");
            var people = new PersonFigure[names.Length];
            var watch = new Stopwatch();
            ((IDictionary)typeof(PersonFigure).GetField("loaded", BindingFlags.NonPublic | BindingFlags.Static).GetValue(null)).Clear();
            int gc = GC.CollectionCount(0);
            watch.Restart();
            for (int i = 0; i < names.Length; i++) people[i] = PersonFigure.Get(names[i]);
            watch.Stop();
            Debug.Log($"KISIHIZ Get {names.Length}: {watch.Elapsed.TotalMilliseconds:F2} ms, GC {GC.CollectionCount(0) - gc}");
            yield return 3;
            gc = GC.CollectionCount(0);
            watch.Restart();
            foreach (var p in people) p.Face(MoodFace.Neutral, false, false);
            watch.Stop();
            Debug.Log($"KISIHIZ Face {names.Length}: {watch.Elapsed.TotalMilliseconds:F2} ms, GC {GC.CollectionCount(0) - gc}");

            GameRunner.I.StartNew(); yield return 10;
            Game.I.MoveIn(VenueDefs.Of(1).Make(), 1500); yield return 10;
            if (IntroStage.I) IntroStage.I.End();
            Game.I.Find<FirstNight>().Again(false);
            Game.I.Find<FirstNight>().EndTour();
            IsoCamera.I.target = new Vector3(-World.I.data.room.w / 2 - 7, 0, -2);
            IsoCamera.I.size = 6; Root.visible = false; yield return 70;
            Check(UnityEngine.Object.FindAnyObjectByType<StreetLife>(), "Sokak yok");
            Shot("figure_street"); Root.visible = true;

            var portraits = new Texture2D[30];
            var looks = names.Where(x => x.StartsWith("guest_", StringComparison.Ordinal)).Take(30)
                .Select(x => new Look { role = Role.Guest, figure = x }).ToArray();
            Check(looks.Length == portraits.Length, "30 farklı misafir yok");
            yield return 10;
            gc = GC.CollectionCount(0);
            int start = Time.frameCount;
            watch.Restart();
            for (int i = 0; i < portraits.Length; i++)
            {
                var face = looks[i];
                portraits[i] = Portraits.Of("KISIHIZ " + face.figure, () => face);
            }
            watch.Stop();
            // Editör güncellemesi oyun karesiyle bire bir değil.
            float call = 0, worst = 0;
            while (Time.frameCount - start <= 40)
            {
                yield return 0;
                int elapsed = Time.frameCount - start;
                if (elapsed == 1) call = Time.unscaledDeltaTime;
                if (elapsed > 1) worst = Mathf.Max(worst, Time.unscaledDeltaTime);
            }
            Debug.Log($"KISIHIZ Of 30: {watch.Elapsed.TotalMilliseconds:F2} ms, ilk kare {call * 1000:F2} ms, sonraki en uzun {worst * 1000:F2} ms, GC {GC.CollectionCount(0) - gc}");

            var grid = new VisualElement();
            grid.style.position = Position.Absolute;
            grid.style.left = grid.style.right = grid.style.top = grid.style.bottom = 0;
            grid.style.backgroundColor = Color.black;
            Root.Add(grid);
            for (int y = 0; y < 5; y++)
            {
                var row = new VisualElement();
                row.style.flexDirection = FlexDirection.Row;
                row.style.height = Length.Percent(20);
                grid.Add(row);
                for (int x = 0; x < 6; x++)
                {
                    var image = new Image { image = portraits[y * 6 + x], scaleMode = ScaleMode.ScaleToFit };
                    image.style.width = Length.Percent(100f / 6);
                    image.style.height = Length.Percent(100);
                    row.Add(image);
                }
            }
            yield return 5;
            Shot("figure_portraits");
            grid.RemoveFromHierarchy();
        }
    }
}

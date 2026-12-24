using System.Collections;
using System.Linq;
using Casino.Tycoon;
using UnityEditor;
using UnityEngine;
using static Casino.EditorTools.PlayGallery;

namespace Casino.EditorTools
{
    /// Çay ocağının rafları (#507): yakından, orta uzaklıktan ve oyunun kendi uzaklığından.
    public static partial class TableBetsGallery
    {
        [MenuItem("Casino/Çay Ocağı Rafları")]
        public static void Tea() => PlayGallery.Run("CAY", Shelves);

        static IEnumerator Shelves()
        {
            GameRunner.I.StartNew(); yield return 5; G.MoveIn(VenueDefs.Of(1).Make(), 1500); yield return 2;
            IntroStage.I.End(); G.Find<FirstNight>().Again(false); G.Find<Renovation>().DoAll(); BuildController.I.Select(null); yield return 20;
            Root.style.display = UnityEngine.UIElements.DisplayStyle.None;
            var tea = World.I.items.Values.First(p => p.data.type == "tea").transform.position;
            foreach (var (name, size, up) in new[] { ("close", .8f, 1.1f), ("mid", 2.6f, .8f), ("game", 0, 0) })
            {
                if (size > 0) { IsoCamera.I.target = new Vector3(tea.x, 0, tea.z) + Quaternion.Euler(0, IsoCamera.I.Yaw, 0) * Vector3.forward * up; IsoCamera.I.size = size; } else IsoCamera.I.Frame();
                for (float end = Time.realtimeSinceStartup + 1.6f; Time.realtimeSinceStartup < end;) yield return 1;
                PlayGallery.Shot("tea_" + name);
            }
        }
    }
}

using System.Collections;
using Casino.Tycoon;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
using static Casino.EditorTools.PlayGallery;

namespace Casino.EditorTools
{
    /// Saçı ve gömleği düzelen on kişi olduğu yerde yürüyerek döner (#772); kareler Builds/people_*.png.
    public static class PeopleModelGallery
    {
        [MenuItem("Casino/Kişi Modeli Galerisi")]
        public static void Run() => PlayGallery.Run("KISIMODEL", Walk);

        static readonly string[] who = { "tourist_hakan", "tourist_lale", "tourist_yusuf", "bartender_kerem", "who_rich", "cashier_erol", "gambler_rifat", "dealer_tolga", "tourist_can", "vip_tarik" };

        static IEnumerator Walk()
        {
            GameRunner.I.StartNew(); yield return 5;
            Game.I.MoveIn(VenueDefs.Of(1).Make(), 1500); yield return 5;
            if (IntroStage.I) IntroStage.I.End();
            Root.style.display = DisplayStyle.None;
            var cam = IsoCamera.I.transform; float yaw = cam.eulerAngles.y;
            var right = Quaternion.Euler(0, yaw, 0) * Vector3.right; var shown = cam.rotation * Vector3.back * 12; var up = cam.rotation * Vector3.up;
            var row = new PersonBody[who.Length];
            for (int i = 0; i < who.Length; i++)
            {
                row[i] = new GameObject(who[i]).AddComponent<PersonBody>();
                row[i].transform.position = shown + right * ((i % 5 - 2) * .85f) + up * (i < 5 ? .25f : -1.45f);
                row[i].Init(new Look { role = Role.Guest, figure = who[i] }); row[i].act = Act.Walk; row[i].walkSpeed = 1.1f;
            }
            IsoCamera.I.target = Vector3.zero; IsoCamera.I.size = 1.9f; yield return 30;
            const int frames = 36;
            for (int f = 0; f < frames; f++)
            {
                foreach (var b in row) { b.transform.rotation = Quaternion.Euler(0, yaw + 180 + f * 360f / frames, 0); b.PoseAt(f / 12f); }
                yield return 1; Shot($"people_{f:00}"); yield return 1;
            }
            foreach (var b in row) Object.Destroy(b.gameObject);
            Root.style.display = DisplayStyle.Flex;
        }
    }
}

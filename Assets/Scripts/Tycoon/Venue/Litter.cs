using System.Collections.Generic;
using UnityEngine;

namespace Casino.Tycoon
{
    /// Yerdeki çöp. Eşya değildir: satılmaz, kaydedilmez, yürümeyi kapatmaz. Kirlilik olayı (1.5) için: gelince Drop, toplanınca Remove, gece sonunda Clear.
    public static class Litter
    {
        /// Kaç çeşit çöp var: kâğıtlar, dökülen içki, şişeler ve kutular.
        public const int Kinds = 3;
        static readonly (Mesh mesh, int[] subs)[] made = new (Mesh, int[])[Kinds]; static readonly List<GameObject> floor = new();
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Reset() { System.Array.Clear(made, 0, Kinds); floor.Clear(); }

        /// Çöpü verilen yere bırakır. Toplanınca Remove'a ver.
        public static GameObject Drop(Vector2 at, int kind, float yaw = 0)
        {
            kind = Mathf.Clamp(kind, 0, Kinds - 1); if (!made[kind].mesh) { var k = new MeshKit(); Shapes.Litter(k, kind); made[kind] = (k.ToMesh("Litter" + kind, out var subs), subs); }
            var g = Mats.Spawn("Litter", made[kind].mesh, made[kind].subs, World.I ? World.I.transform : null, new Vector3(at.x, 0, at.y)); g.transform.localRotation = Quaternion.Euler(0, yaw, 0); floor.Add(g); return g;
        }
        /// Salonda yürünebilen rastgele bir yere bırakır. Boş yer yoksa null.
        public static GameObject Drop(int kind) => World.I.nav.RandomFree(0, out var at) ? Drop(at, kind, Random.Range(0, 360)) : null;

        public static void Remove(GameObject g) { if (!g || !floor.Remove(g)) return; if (Application.isPlaying) Object.Destroy(g); else Object.DestroyImmediate(g); }
        public static void Clear() { for (int i = floor.Count - 1; i >= 0; i--) { var g = floor[i]; if (g) Remove(g); else floor.RemoveAt(i); } }
        public static int Count => floor.Count;
    }
}

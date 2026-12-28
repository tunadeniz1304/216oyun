using System.Collections.Generic;
using UnityEngine;

namespace Casino.Tycoon
{
    /// Limit yükselince masaların üstüne ve çevresine düşen sıcak ışık (#919). WinGlow'un yumuşak lekesini kullanır: ışık kaynağı ve gölge yoktur.
    public class TablePools : MonoBehaviour
    {
        /// En parlak anındaki opaklık. Büyük kazancın ışığından (WinGlow) belirgin biçimde soluktur.
        public const float Strong = .15f;
        static readonly Color warm = new(1, .66f, .3f);

        class Pool { public PlacedItem item; public MeshRenderer top, floor; }
        static TablePools one;
        readonly List<Pool> pools = new();
        MaterialPropertyBlock paint;
        float shown = -1;

        /// Işığı yanan masa sayısı ve ışığın opaklığı.
        public static int Count => one && one.gameObject.activeSelf ? one.pools.Count : 0;
        public static float Alpha => Count > 0 ? Strong * one.shown : 0;

        /// power: 0-1. Sıfırdan çıkarken salondaki masaları bulur, sıfıra inince kapanır.
        public static void Show(float power)
        {
            if (power <= 0) { Hide(); return; }
            if (!World.I) return;
            if (!one)
            {
                one = new GameObject("TablePools").AddComponent<TablePools>();
                one.transform.SetParent(World.I.transform, false);
                one.gameObject.SetActive(false);
            }
            if (!one.gameObject.activeSelf) { one.Find(); one.gameObject.SetActive(true); }
            one.Paint(power);
        }

        public static void Hide() { if (one && one.gameObject.activeSelf) one.gameObject.SetActive(false); }

        /// Oynanabilen masalar; makineler kendi ışığındadır, bozuk masa sönüktür.
        static bool Lit(PlacedItem p) => p && p.data != null && p.seats.Exists(s => s.spec.kind == SeatKind.Table) && !WinGlow.IsTall(p) && Game.I?.OutOfUse(p.data) is null or ClubTable.Leased;

        void Find()
        {
            int n = 0;
            foreach (var p in World.I.items.Values)
            {
                if (!Lit(p)) continue;
                if (n == pools.Count) pools.Add(new Pool { top = WinGlow.Make(transform, "Top"), floor = WinGlow.Make(transform, "Floor") });
                pools[n].item = p;
                WinGlow.Lay(p, pools[n].top.transform, pools[n].floor.transform);
                n++;
            }
            for (int i = pools.Count - 1; i >= n; i--) { Drop(pools[i].top); Drop(pools[i].floor); pools.RemoveAt(i); }
            shown = -1;
        }
        static void Drop(MeshRenderer r) { if (Application.isPlaying) Destroy(r.gameObject); else DestroyImmediate(r.gameObject); }

        void Paint(float power)
        {
            foreach (var p in pools) if (!p.item && p.top.enabled) p.top.enabled = p.floor.enabled = false;
            if (shown == power) return;
            shown = power;
            paint ??= new MaterialPropertyBlock();
            var c = warm; c.a = Strong * power;
            WinGlow.Tint(paint, c);
            foreach (var p in pools) { p.top.SetPropertyBlock(paint); p.floor.SetPropertyBlock(paint); }
        }
    }
}

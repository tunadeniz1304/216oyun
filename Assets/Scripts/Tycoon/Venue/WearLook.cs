using System.Collections.Generic;
using UnityEngine;

namespace Casino.Tycoon
{
    internal sealed class WearLook
    {
        // En eski eşya salonun yaşını verir. İlk gece iz yok.
        internal static (float shine, int dust, float dim) Finish(int level, int wear)
        {
            if (level >= 2) return (1f, 0, 0f);
            if (level == 1) return (.45f, 0, 0f);
            int nights = wear / WearNumbers.PerNight;
            return (0f, nights >= 6 ? 3 : nights >= 3 ? 2 : nights >= 1 ? 1 : 0, nights >= 4 ? .58f : 0f);
        }

        readonly List<PlacedItem> pieces = new();
        readonly List<(MeshRenderer renderer, int slot)> polished = new();
        readonly List<(GameObject part, Mesh mesh)> marks = new();
        MaterialPropertyBlock block;
        MeshRenderer floor;
        LayoutData hall;
        int version;
        (float shine, int dust, float dim) finish;
        PlacedItem lamp;
        MeshRenderer shade;
        Light bulb;
        Color original;
        int glow;

        internal void Apply(World world, int level)
        {
            int age = 0;
            if (level == 0)
                foreach (var d in world.data.items) age = Mathf.Max(age, d.wear);
            var next = Finish(level, age);
            if (hall != world.data || version != world.NavVersion || next != finish || !floor)
            {
                Clear();
                if (!world.room || world.room.transform.childCount == 0) return;
                // Önceki kabuk kare sonunda silinir: sonuncusu geçerlidir. Yanında halının gölgesi de durur (#963).
                var room = world.room.transform;
                Transform shell = null;
                foreach (Transform part in room) if (part.name == "Shell") shell = part;
                if (!shell) return;
                var surface = shell.Find("Floor") ?? shell.Find("Tiles");
                if (!surface || !surface.TryGetComponent(out floor)) return;
                hall = world.data;
                version = world.NavVersion;
                finish = next;
                if (finish.shine == 0 && finish.dust == 0) return;
                block ??= new MaterialPropertyBlock();
                foreach (var p in world.items.Values) if (p && p.Body) pieces.Add(p);
                // Kayıt ve geri alma sözlük sırasını değiştirebilir.
                pieces.Sort((a, b) => Rank(a).CompareTo(Rank(b)));
                if (finish.shine > 0) Polish();
                else Age(shell);
                pieces.Clear();
            }
            // Mood'un güncel rengini kullan. Kapanış ve arıza öncelikli.
            if (shade && lamp && lamp.CanDimLamp)
            {
                block.Clear();
                block.SetColor("_BaseColor", Mats.Of(Sub.Glow).GetColor("_BaseColor") * (1 - finish.dim));
                shade.SetPropertyBlock(block, glow);
            }
        }

        static uint Rank(PlacedItem item) => unchecked((uint)item.data.id * 2654435761u);

        void Polish()
        {
            void Shine(MeshRenderer r, int i, Material mat, float gloss, float lift)
            {
                block.Clear();
                var color = mat.GetColor("_BaseColor");
                float gain = 1 + lift * finish.shine;
                block.SetColor("_BaseColor", color * new Color(gain, gain, gain, 1));
                block.SetFloat("_Smoothness", mat.GetFloat("_Smoothness") + gloss * finish.shine);
                r.SetPropertyBlock(block, i);
                polished.Add((r, i));
            }
            var tiles = floor.sharedMaterials;
            for (int i = 0; i < tiles.Length; i++) Shine(floor, i, tiles[i], .22f, .16f);
            int left = 8;
            foreach (var p in pieces)
            {
                if (GamePacks.Of(p.data.type) == null && !Bars.Is(p.data.type) && p.data.type is not ("roulette" or "blackjack" or "poker" or "hilo" or "barbut" or "round" or "lamp" or "sconce" or "slot")) continue;
                for (int i = 0; i < p.built.subs.Length; i++)
                {
                    var sub = (Sub)p.built.subs[i];
                    if (sub == Sub.Print) Shine(p.Body, i, Mats.Of(sub), .15f, .12f);
                    if (sub == Sub.Glass) Shine(p.Body, i, Mats.Of(sub), .07f, .16f);
                    // Pirincin parlaklığı paletin metal haritasından gelir.
                    if (sub == Sub.Palette) Shine(p.Body, i, Mats.Of(sub), .12f, .065f);
                }
                if (--left == 0) break;
            }
        }

        void Age(Transform shell)
        {
            // Cilasız zemin geceler geçtikçe matlaşır: bir bakışta Full'dan ayrılsın.
            var tiles = floor.sharedMaterials;
            for (int i = 0; i < tiles.Length; i++)
            {
                block.Clear();
                var worn = tiles[i].GetColor("_BaseColor") * (1 - .05f * finish.dust);
                worn.a = 1;
                block.SetColor("_BaseColor", worn);
                floor.SetPropertyBlock(block, i);
                polished.Add((floor, i));
            }
            var area = HallPlan.Hall(hall);
            var dust = new MeshKit();
            for (int i = 0; i < finish.dust; i++)
            {
                var at = new Vector3(i == 1 ? area.xMin + .95f : area.xMax - .95f, .008f, i == 2 ? area.yMin + .5f : area.yMax - .5f);
                dust.Ellipsoid(at, new Vector3(.62f, .002f, .34f), Pal.White, 9, 4);
                dust.Ellipsoid(at + Vector3.left * .3f, new Vector3(.3f, .003f, .46f), Pal.White, 7, 4);
            }
            var patch = Part("Dust", dust, shell).GetComponent<MeshRenderer>();
            patch.sharedMaterial = Mats.Overlay;
            block.Clear();
            block.SetColor("_BaseColor", new Color(.64f, .55f, .42f, .23f));
            patch.SetPropertyBlock(block);

            int tape = finish.dust - 1;
            foreach (var p in pieces)
            {
                if (finish.dim > 0 && !lamp && p.data.type is "lamp" or "sconce" or "round")
                {
                    glow = System.Array.IndexOf(p.built.subs, (int)Sub.Glow);
                    if (glow < 0) continue;
                    lamp = p;
                    lamp.LampDim = finish.dim;
                    shade = p.Body;
                    bulb = shade.transform.parent.GetComponentInChildren<Light>(true);
                    if (bulb) { original = bulb.color; bulb.color = original * (1 - finish.dim); }
                }
                if (tape == 0 || GamePacks.Of(p.data.type) == null && !Bars.Is(p.data.type) && p.data.type is not ("stool" or "chair" or "slot" or "round" or "blackjack" or "poker")) continue;
                foreach (var seat in p.seats)
                {
                    if (seat.IsStaff || seat.spec.height < .4f) continue;
                    var strip = new MeshKit();
                    strip.Box(Vector3.zero, new Vector3(.24f, .009f, .073f), Pal.LightGray, .002f);
                    var t = Part("Tape", strip, p.Body.transform);
                    t.localPosition = seat.spec.pos + Vector3.up * (seat.spec.height + .011f);
                    t.localRotation = Quaternion.Euler(0, seat.spec.yaw + 24, 0);
                    tape--;
                    break;
                }
            }
        }

        Transform Part(string name, MeshKit kit, Transform parent)
        {
            var g = Mats.Spawn(name, kit, parent, shadows: false);
            marks.Add((g, g.GetComponent<MeshFilter>().sharedMesh));
            return g.transform;
        }

        internal void Clear()
        {
            if (lamp) lamp.LampDim = 0;
            if (shade && lamp && lamp.CanDimLamp) shade.SetPropertyBlock(null, glow);
            shade = null;
            if (bulb) bulb.color = original;
            lamp = null;
            bulb = null;
            foreach (var (r, i) in polished) if (r) r.SetPropertyBlock(null, i);
            polished.Clear();
            foreach (var (part, mesh) in marks)
            {
                if (part) { part.SetActive(false); Remove(part); }
                if (mesh) Remove(mesh);
            }
            marks.Clear();
            hall = null;
            floor = null;
        }

        static void Remove(Object o) { if (Application.isPlaying) Object.Destroy(o); else Object.DestroyImmediate(o); }
    }
}

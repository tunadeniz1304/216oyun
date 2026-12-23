using System.Collections.Generic;
using UnityEngine;

namespace Casino.Tycoon
{
    /// Su basan odanın yerdeki suyu (2.5): yarı saydam bir örtü ve üstünde genişleyen halkalar. Oda kuruyunca kendisi kalkar.
    public class FloodView : MonoBehaviour
    {
        static readonly Color Deep = new(.2f, .47f, .66f, .74f), Ring = new(.78f, .92f, 1f, .5f);
        const float Height = .06f, Life = 2.4f;

        Game game; Building building; RoomKind room;
        readonly List<(Transform t, MeshRenderer r, float from)> rings = new();
        static MaterialPropertyBlock block;

        public static void Show(Building building, Game game)
        {
            if (!Application.isPlaying || !World.I || game.Skipping || building.Flooded is not { } room || Rooms.Area(room) is not { } area) return;
            var v = new GameObject("Flood").AddComponent<FloodView>();
            v.game = game;
            v.building = building;
            v.room = room;
            v.Build(area);
        }

        void Build(Rect area)
        {
            transform.position = new Vector3(area.center.x, Height, area.center.y);
            Paint(Part("Water", Circle(4, 0, Mathf.Sqrt(.5f), 45), new Vector3(area.width, 1, area.height), Vector3.zero), Deep);
            var dice = new System.Random((int)room);
            var ring = Circle(28, .8f, 1, 0);
            for (int i = 0; i < 7; i++)
            {
                const float edge = .55f;
                var at = new Vector3(((float)dice.NextDouble() - .5f) * (area.width - edge * 2), .01f, ((float)dice.NextDouble() - .5f) * (area.height - edge * 2));
                var r = Part("Ring", ring, Vector3.one, at);
                rings.Add((r.transform, r, (float)dice.NextDouble() * Life));
            }
        }

        MeshRenderer Part(string name, Mesh mesh, Vector3 scale, Vector3 at)
        {
            var g = new GameObject(name);
            g.transform.SetParent(transform, false);
            g.transform.localPosition = at;
            g.transform.localScale = scale;
            g.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = g.AddComponent<MeshRenderer>();
            r.sharedMaterial = Mats.Overlay;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return r;
        }

        /// Yerde yatan halka; iç yarıçapı 0 ise dolu.
        static Mesh Circle(int n, float inner, float outer, float turn)
        {
            var v = new List<Vector3>();
            var t = new List<int>();
            for (int i = 0; i <= n; i++)
            {
                float a = (turn + 360f * i / n) * Mathf.Deg2Rad;
                var d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                v.Add(d * inner);
                v.Add(d * outer);
                if (i == n) break;
                t.AddRange(new[] { i * 2, i * 2 + 3, i * 2 + 1, i * 2, i * 2 + 2, i * 2 + 3 });
            }
            var m = new Mesh();
            m.SetVertices(v);
            m.SetTriangles(t, 0);
            return m;
        }

        static void Paint(MeshRenderer r, Color c)
        {
            block ??= new MaterialPropertyBlock();
            block.SetColor("_BaseColor", c);
            r.SetPropertyBlock(block);
        }

        void OnDestroy()
        {
            foreach (var f in GetComponentsInChildren<MeshFilter>()) Destroy(f.sharedMesh);
        }

        void Update()
        {
            if (Game.I != game || building.Flooded != room) { Destroy(gameObject); return; }
            foreach (var (t, r, from) in rings)
            {
                float k = Mathf.Repeat(Sim.Clock + from, Life) / Life;
                t.localScale = Vector3.one * Mathf.Lerp(.06f, .5f, k);
                Paint(r, new Color(Ring.r, Ring.g, Ring.b, Ring.a * (1 - k)));
            }
        }
    }
}

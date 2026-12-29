using UnityEngine;

namespace Casino.Tycoon
{
    /// Yakalanan hilecinin elinden düşen birkaç fiş (#929) ve kart (#1210): yere düşer, bir kere sıçrar, sonra kaybolur. Yalnız görüntüdür.
    public class DroppedChips : MonoBehaviour
    {
        const int Chips = 6, Cards = 4, Count = Chips + Cards;
        const float Fall = .45f, Bounce = .22f, Stay = 14, Fade = .6f, Hand = .72f;
        static readonly Pal[] colours = { Pal.Red, Pal.Blue, Pal.GreenDark };

        readonly Transform[] chips = new Transform[Count];
        readonly Vector3[] ends = new Vector3[Count];
        float t;

        public static DroppedChips Drop(Vector3 at)
        {
            var g = new GameObject("DroppedChips");
            if (World.I) g.transform.SetParent(World.I.transform, false);
            g.transform.position = new Vector3(at.x, 0, at.z);
            var me = g.AddComponent<DroppedChips>();
            for (int i = 0; i < Count; i++)
            {
                var k = new MeshKit();
                bool card = i >= Chips;
                if (card)
                {
                    k.Box(Vector3.zero, new Vector3(.062f, .003f, .088f), Pal.White, 0);
                    k.Box(new Vector3(0, .0016f, 0), new Vector3(.02f, .001f, .024f), i % 2 == 0 ? Pal.Red : Pal.Black, 0);
                }
                else
                {
                    k.Cylinder(Vector3.zero, .034f, .012f, colours[i % colours.Length], 12, .002f);
                    k.Cylinder(new Vector3(0, .0115f, 0), .016f, .002f, Pal.White, 10, .0005f);
                }
                me.chips[i] = Mats.Spawn(card ? "Card" : "Chip", k, g.transform, default, false).transform;
                float turn = i * 2.4f, far = card ? .22f + .06f * (i - Chips) : .1f + .05f * i;
                me.ends[i] = new Vector3(Mathf.Cos(turn) * far, .002f, Mathf.Sin(turn) * far);
            }
            me.Pose();
            return me;
        }

        void Update() => Step(TableLook.Dt);

        /// Zamanı oyunla akar, yakın çekimde de akar.
        public void Step(float dt)
        {
            if (dt <= 0) return;
            t += dt;
            if (t >= Stay + Fade)
            {
                if (Application.isPlaying) Destroy(gameObject);
                else DestroyImmediate(gameObject);
                return;
            }
            Pose();
        }

        void Pose()
        {
            for (int i = 0; i < Count; i++)
            {
                float u = t - i * .03f, high;
                if (u < Fall) high = Hand * (1 - Mathf.Clamp01(u / Fall) * Mathf.Clamp01(u / Fall));
                else high = .07f * Mathf.Max(0, Mathf.Sin(Mathf.Clamp01((u - Fall) / Bounce) * Mathf.PI));
                float out_ = Mathf.Clamp01(u / (Fall + Bounce));
                chips[i].localPosition = new Vector3(ends[i].x * out_, ends[i].y + high, ends[i].z * out_);
                chips[i].localRotation = Quaternion.Euler((1 - out_) * (200 + 60 * i), i * 50, 0);
                chips[i].localScale = Vector3.one * Mathf.Clamp01((Stay + Fade - t) / Fade);
            }
        }

        void OnDestroy()
        {
            foreach (var c in chips)
                if (c && c.TryGetComponent(out MeshFilter f) && f.sharedMesh)
                {
                    if (Application.isPlaying) Destroy(f.sharedMesh);
                    else DestroyImmediate(f.sharedMesh);
                }
        }
    }
}

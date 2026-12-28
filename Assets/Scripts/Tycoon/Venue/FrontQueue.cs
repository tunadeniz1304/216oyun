using System.Collections.Generic;
using UnityEngine;

namespace Casino.Tycoon
{
    /// Gece kapının yanında, binanın duvarı boyunca bekleyenler (#683): itibar arttıkça uzar.
    /// Yalnız görüntüdür: müşteri değildir, hesaba ve "Queue at the door" olayına karışmaz. Çevrenin soluk malzemesini kullanır, kapının önündeki gerçek müşteriden ayrılır.
    public class FrontQueue : MonoBehaviour
    {
        public const int Most = 8;
        /// İlk kişi bu itibarda gelir, sonra her Step puanda bir kişi daha (ilk 5: 30, 45, 60, 75, 90; 6-8: 91, 93, 95).
        const float First = 30, Step = 15;
        const float Gap = .62f, FromDoor = 2.15f, FromWall = .62f;
        /// Kişinin belirme ve gitme süresi, saniye.
        const float Fade = .5f;

        public static int Length(float reputation) =>
            reputation < First ? 0 :
            reputation < 90 ? 1 + (int)((reputation - First) / Step) :
            reputation >= 95 ? Most :
            reputation >= 93 ? 7 :
            reputation >= 91 ? 6 : 5;

        readonly List<(PersonBody body, float size, GameObject umbrella, List<GameObject> warm)> line = new();
        readonly List<float> shown = new();
        /// Şu an görünen kişi sayısı.
        public int Count { get { int n = 0; foreach (float s in shown) if (s > 0) n++; return n; } }

        public static FrontQueue Of(GameObject root, System.Action<Renderer> fade)
        {
            var q = root.AddComponent<FrontQueue>();
            var dice = Random.state; // süs, oyunun zarlarını kaydırmaz
            Random.InitState(683);
            for (int i = 0; i < Most; i++)
            {
                var body = new GameObject("InLine").AddComponent<PersonBody>();
                body.transform.SetParent(root.transform, false);
                body.Init(Look.For(Role.Guest));
                foreach (var r in body.GetComponentsInChildren<Renderer>(true)) fade(r);
                var umb = Rain.MakeUmbrella(body.torso, null, i);
                fade(umb.GetComponent<MeshRenderer>());
                umb.SetActive(false);
                var warm = new List<GameObject>(); // kışın bere ve atkı (#918)
                Rain.DressWarm(body, i + 1, fade, warm);
                foreach (var g in warm) g.SetActive(false);
                body.act = Act.Idle;
                float size = Random.Range(.92f, 1.08f) * World.I.data.people.height;
                body.transform.localPosition = Spot(World.I.data, i);
                body.transform.localRotation = Quaternion.Euler(0, 180 + Random.Range(-22f, 22f), 0);
                body.gameObject.SetActive(false);
                q.line.Add((body, size, umb, warm));
                q.shown.Add(0);
            }
            Random.state = dice;
            return q;
        }

        public static Vector3 Spot(LayoutData l, int i) => new(HallPlan.DoorX(l) - FromWall, 0, FromDoor + i * Gap);

        void Update() => Tick(Time.unscaledDeltaTime);
        public void Tick(float dt)
        {
            int want = Game.I is { Phase: Phase.Night } g ? Length(g.Get(Stat.Reputation)) : 0;
            bool wet = Rain.Active, cold = Rain.Winter;
            var front = World.I && World.I.room ? World.I.room.Front : null; // kanopinin altında şemsiye açılmaz (#930)
            for (int i = 0; i < line.Count; i++)
            {
                shown[i] = Mathf.MoveTowards(shown[i], i < want ? 1 : 0, dt / Fade);
                var (body, size, umb, warm) = line[i];
                bool on = shown[i] > 0;
                if (body.gameObject.activeSelf != on) body.gameObject.SetActive(on);
                bool open = wet && !(front && front.Covers(Spot(World.I.data, i)));
                if (umb && umb.activeSelf != open) umb.SetActive(open);
                foreach (var knit in warm) if (knit && knit.activeSelf != cold) knit.SetActive(cold);
                if (!on) continue;
                body.transform.localPosition = Spot(World.I.data, i);
                body.transform.localScale = Vector3.one * (size * Mathf.Max(.05f, shown[i]));
            }
        }
    }
}

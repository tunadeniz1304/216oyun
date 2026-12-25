using System.Collections.Generic;
using UnityEngine;

namespace Casino.Tycoon
{
    /// Gece kapının yanında, binanın duvarı boyunca bekleyenler (#683): itibar arttıkça uzar.
    /// Yalnız görüntüdür: müşteri değildir, hesaba ve "Queue at the door" olayına karışmaz. Çevrenin soluk malzemesini kullanır, kapının önündeki gerçek müşteriden ayrılır.
    public class FrontQueue : MonoBehaviour
    {
        public const int Most = 5;
        /// İlk kişi bu itibarda gelir, sonra her Step puanda bir kişi daha.
        const float First = 30, Step = 15;
        const float Gap = .62f, FromDoor = 2.15f, FromWall = .62f;
        /// Kişinin belirme ve gitme süresi, saniye.
        const float Fade = .5f;

        public static int Length(float reputation) => reputation < First ? 0 : Mathf.Min(Most, 1 + (int)((reputation - First) / Step));

        readonly List<(PersonBody body, float size)> line = new();
        readonly List<float> shown = new();
        /// Şu an görünen kişi sayısı.
        public int Count { get { int n = 0; foreach (float s in shown) if (s > 0) n++; return n; } }

        public static FrontQueue Of(GameObject root, System.Action<MeshRenderer> fade)
        {
            var q = root.AddComponent<FrontQueue>();
            var dice = Random.state; // süs, oyunun zarlarını kaydırmaz
            Random.InitState(683);
            for (int i = 0; i < Most; i++)
            {
                var body = new GameObject("InLine").AddComponent<PersonBody>();
                body.transform.SetParent(root.transform, false);
                body.Init(Look.For(Role.Guest));
                foreach (var r in body.GetComponentsInChildren<MeshRenderer>(true)) fade(r);
                body.act = Act.Idle;
                float size = Random.Range(.92f, 1.08f) * World.I.data.people.height;
                body.transform.localPosition = new Vector3(-World.I.data.room.w / 2 - FromWall, 0, FromDoor + i * Gap);
                body.transform.localRotation = Quaternion.Euler(0, 180 + Random.Range(-22f, 22f), 0);
                body.gameObject.SetActive(false);
                q.line.Add((body, size));
                q.shown.Add(0);
            }
            Random.state = dice;
            return q;
        }

        void Update() => Tick(Time.unscaledDeltaTime);
        public void Tick(float dt)
        {
            int want = Game.I is { Phase: Phase.Night } g ? Length(g.Get(Stat.Reputation)) : 0;
            for (int i = 0; i < line.Count; i++)
            {
                shown[i] = Mathf.MoveTowards(shown[i], i < want ? 1 : 0, dt / Fade);
                var (body, size) = line[i];
                bool on = shown[i] > 0;
                if (body.gameObject.activeSelf != on) body.gameObject.SetActive(on);
                if (on) body.transform.localScale = Vector3.one * (size * Mathf.Max(.05f, shown[i]));
            }
        }
    }
}

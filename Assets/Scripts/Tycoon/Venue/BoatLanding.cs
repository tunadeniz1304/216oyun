using System.Collections.Generic;
using UnityEngine;
using static Casino.Tycoon.RiverBoatShapes;

namespace Casino.Tycoon
{
    /// Sahildeki gemi (#1205). Hareketin tek kaynağı gece saati.
    internal sealed class BoatLanding
    {
        internal sealed class Pier
        {
            internal const float Length = 8;
            internal readonly Vector2 tip, walk, pavement;
            internal readonly Vector3 berth;

            internal Pier(float x, float sand, float deck)
            {
                tip = new(x, sand - Length + .2f);
                walk = new(x, (sand + deck) / 2);
                pavement = new(x, deck + .4f);
                berth = new(x, -.3f - Waterline, sand - Length - Beam - 2);
            }

            internal void Ashore(Agent a)
            {
                a.ComeFrom(tip, new Vector2(tip.x, -.35f), new List<Vector2> { walk, pavement });
                if (a.body && a.body.torso && a.body.torso.Find("ShR/ElR") is { } arm)
                {
                    bool camera = (a.GetHashCode() & 2) == 0;
                    var (mesh, subs) = camera
                        ? PersonMesh.Get("TouristCamera", PhotoCamera)
                        : PersonMesh.Get("TravelBag", k => Case(k, Pal.Teal));
                    var bag = Mats.Spawn(camera ? "Camera" : "Bag", mesh, subs, arm,
                        new Vector3(.045f, camera ? -.19f : -.39f, 0), false);
                    if (!camera)
                    {
                        bag.transform.localScale = Vector3.one * .65f;
                        bag.transform.localRotation = Quaternion.Euler(0, 90, 0);
                    }
                    bag.AddComponent<BoatBag>().Init(a, HallPlan.DoorX(World.I.data) - .25f);
                }
            }
        }

        /// Gemi yanaşırken çıkan bildirim (#1239).
        internal const string News = "The riverboat is docking at the pier";

        internal static (Vector3 offset, float power, float down) Pose(float clock, int visitors)
        {
            float power = 1 - Mathf.Clamp01(clock / 4);
            float lift = BoatNumbers.From + visitors * BoatNumbers.Gap + 4;
            float down = Mathf.SmoothStep(0, 1, (clock - 4) / .8f) - Mathf.SmoothStep(0, 1, (clock - lift) / .8f);
            return (new Vector3(30, 0, -34) * (power * power), power, down);
        }

        readonly Transform root, body, plank;
        readonly Transform[] smoke = new Transform[10];
        readonly GameObject[] wake = new GameObject[WakeParts];
        readonly RiverBoat.Vessel vessel;
        readonly Pier pier;
        readonly AudioSource horn;
        float previous = -1;

        internal BoatLanding(Transform parent, StreetLife life, Pier pier)
        {
            this.pier = pier;
            root = new GameObject("BoatLanding").transform;
            root.SetParent(parent, false);
            body = new GameObject("Body").transform;
            body.SetParent(root, false);
            vessel = new RiverBoat.Vessel(body, false, true);
            horn = root.gameObject.AddComponent<AudioSource>();
            var foam = new MeshKit();
            Foam(foam);
            Mats.Spawn("Foam", foam, root);
            for (int i = 0; i < wake.Length; i++)
            {
                var k = new MeshKit();
                Wake(k, i);
                wake[i] = Mats.Spawn("Wake", k, root);
            }
            var boards = new MeshKit();
            for (int i = 0; i < 12; i++)
                boards.Box(new Vector3(0, -.04f, .1f + i * .2f), new Vector3(1.28f, .08f, .193f), Pal.WoodLight, .008f);
            foreach (int side in new[] { -1, 1 })
                boards.Box(new Vector3(side * .6f, 0, 1.2f), new Vector3(.08f, .14f, 2.4f), Pal.WoodRed, .01f);
            plank = Mats.Spawn("Gangway", boards, body, new Vector3(0, 0, Beam)).transform;
            var puff = new MeshKit();
            puff.Ellipsoid(Vector3.zero, Vector3.one, Pal.White, 10, 7);
            var mesh = puff.ToMesh("Smoke", out var subs);
            for (int i = 0; i < smoke.Length; i++) smoke[i] = Mats.Spawn("Smoke", mesh, subs, body).transform;
            foreach (var r in root.GetComponentsInChildren<Renderer>(true))
            {
                if (r.name != "Floor") life.Dress(r); // halının kendi dokusu var
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            foreach (var c in root.GetComponentsInChildren<Collider>(true)) c.enabled = false;
            foreach (var light in root.GetComponentsInChildren<Light>(true)) light.enabled = false;
        }

        internal void Show(bool visible, float clock, int visitors)
        {
            if (root.gameObject.activeSelf != visible) root.gameObject.SetActive(visible);
            if (!visible) { previous = -1; return; }
            if (previous >= 0 && previous < 3 && clock >= 3 && clock < 4)
            {
                RiverBoat.Whistle(horn);
                if (Hud.I) Hud.I.Toast(News, true);
            }
            previous = clock;
            var (offset, power, down) = Pose(clock, visitors);
            root.localPosition = pier.berth + offset;
            float sway = Settings.BoatSway ? power * Mathf.Sin(clock * 2) : 0;
            body.localRotation = Quaternion.Euler(.6f * sway, 0, 0);
            plank.localRotation = Quaternion.Euler(Mathf.Lerp(-85, 19, down), 0, 0);
            foreach (var wheel in vessel.wheels)
                wheel.transform.localRotation = Quaternion.Euler(0, 0, (30 - offset.x) / WheelR * Mathf.Rad2Deg);
            vessel.Lower();
            for (int i = 0; i < wake.Length; i++) wake[i].SetActive(power > .08f + i * .3f);
            for (int i = 0; i < smoke.Length; i++)
            {
                float t = Mathf.Repeat(clock * .48f + i * .1f, 1);
                float size = (.16f + t * .48f) * Mathf.Clamp01((1 - t) * 4) * (i < 4 ? 1 : power);
                smoke[i].localScale = Vector3.one * size;
                smoke[i].localPosition = new Vector3(FunnelX + t * (.6f + power * 5), 5.5f + t * 2.8f, i % 2 == 0 ? FunnelZ : -FunnelZ);
            }
        }
    }

    internal sealed class BoatBag : MonoBehaviour
    {
        Agent agent;
        float door;
        internal void Init(Agent a, float x) => (agent, door) = (a, x);
        void Update()
        {
            if (!agent || !agent.Inbound || agent.Pos.x >= door) Destroy(gameObject);
        }
    }
}

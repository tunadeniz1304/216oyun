using System.Collections.Generic;
using Casino.Tycoon;
using UnityEngine;

namespace Casino
{
    internal enum CarKind { OldSedan, Taxi, Bus, Van, Compact, Coupe, Luxury, Limo, Police }

    internal static class CarShapes
    {
        internal const float Ground = -.155f;
        static readonly (float length, float width, float front, float rear, float radius)[] sizes =
        {
            (2.5f, 1.08f, -.8f, .8f, .19f),
            (2.6f, 1.08f, -.84f, .84f, .19f),
            (4.6f, 1.34f, -1.48f, 1.35f, .27f),
            (2.8f, 1.14f, -.94f, .9f, .21f),
            (2.1f, 1.02f, -.68f, .7f, .17f),
            (2.55f, 1.16f, -.86f, .84f, .18f),
            (2.95f, 1.12f, -.98f, .96f, .2f),
            (3.7f, 1.12f, -1.32f, 1.3f, .2f),
            (2.6f, 1.08f, -.84f, .84f, .19f)
        };
        internal static (float length, float width, float front, float rear, float radius) Size(CarKind kind) => sizes[(int)kind];

        static readonly (CarKind a, CarKind b, CarKind c, Pal light, Pal dark)[] fleets =
        {
            (CarKind.OldSedan, CarKind.Taxi, CarKind.Bus, Pal.Cream, Pal.Teal),
            (CarKind.Compact, CarKind.Taxi, CarKind.Coupe, Pal.Teal, Pal.RedDark),
            (CarKind.Luxury, CarKind.Coupe, CarKind.Taxi, Pal.White, Pal.Navy)
        };

        internal static (CarKind kind, Pal paint) Pick(District district, int index, bool parked = false, bool vip = false)
        {
            var f = fleets[(int)district];
            var kind = vip ? (district == District.Coast ? CarKind.Luxury : CarKind.Coupe)
                : (index % 3) switch { 0 => f.a, 1 => f.b, _ => f.c };
            if (parked && kind == CarKind.Bus) kind = CarKind.Van;
            return (kind, kind == CarKind.Taxi ? Pal.Yellow : index % 2 == 0 ? f.light : f.dark);
        }

        static readonly Dictionary<(CarKind, Pal), (Mesh mesh, int[] subs)> bodies = new();
        static (Mesh mesh, int[] subs) wheel;

        internal static void Shape(Transform car, CarKind kind, Pal paint, System.Action<GameObject, bool> made)
        {
            if (kind == CarKind.Limo) paint = Pal.Black;
            if (kind == CarKind.Taxi) paint = Pal.Yellow;
            if (kind == CarKind.Police) paint = Pal.CarBlue;
            if (!bodies.TryGetValue((kind, paint), out var body) || !body.mesh)
            {
                var k = new MeshKit();
                k.Push(Vector3.up * Ground);
                Body(k, kind, paint, false);
                k.Pop();
                body.mesh = k.ToMesh("Body", out body.subs);
                bodies[(kind, paint)] = body;
            }
            if (!wheel.mesh)
            {
                var k = new MeshKit();
                k.Push(Vector3.zero, Quaternion.Euler(0, 0, 90));
                k.Lathe(new Vector2[] { new(0, -.07f), new(.55f, -.07f), new(1, -.055f), new(1, .055f), new(.55f, .07f), new(0, .07f) },
                    16, (i, angle) => i is 0 or 4 ? Mathf.Cos(5 * angle) > 0 ? Pal.SteelBright : Pal.SteelDark : Pal.Black);
                k.Pop();
                wheel.mesh = k.ToMesh("wheel", out wheel.subs);
            }
            made(Mats.Spawn("Body", body.mesh, body.subs, car), false);
            var d = Size(kind);
            for (int i = 0; i < 4; i++)
            {
                var p = Tire(kind, i) + Vector3.up * Ground;
                var g = Mats.Spawn("wheel", wheel.mesh, wheel.subs, car, p);
                g.transform.localScale = new Vector3(1, d.radius, d.radius);
                made(g, true);
            }
        }

        static Vector3 Tire(CarKind kind, int i)
        {
            var d = Size(kind);
            return new Vector3((i % 2 == 0 ? -1 : 1) * (d.width / 2 - .035f), d.radius, i < 2 ? d.front : d.rear);
        }

        internal static void Parked(MeshKit k, CarKind kind, Pal paint)
        {
            Body(k, kind, paint, true);
            float r = Size(kind).radius;
            var profile = new Vector2[] { new(r, -.06f), new(r, .065f), new(0, .065f) };
            for (int i = 0; i < 4; i++)
            {
                k.Push(Tire(kind, i), Quaternion.Euler(0, 0, i % 2 == 0 ? 90 : -90));
                k.Lathe(profile, 8, Pal.Black);
                k.Pop();
            }
        }

        // Ön -z. Parkta lambalar sönük, küçük ayrıntılar yok.
        static void Body(MeshKit k, CarKind kind, Pal paint, bool parked)
        {
            var d = Size(kind);
            float w = d.width, l = d.length, end = l / 2;
            bool bus = kind == CarKind.Bus, van = kind == CarKind.Van, coupe = kind == CarKind.Coupe;
            bool old = kind == CarKind.OldSedan, limo = kind == CarKind.Limo, luxury = kind == CarKind.Luxury, police = kind == CarKind.Police;
            Pal trim = bus && paint == Pal.Cream ? Pal.Teal : Pal.Cream;
            float belt = bus ? .86f : van ? .68f : coupe ? .44f : .55f;
            void Box(float y, float z, float width, float height, float depth, Pal color, float bevel = 0, float x = 0)
                => k.Box(new Vector3(x, y, z), new Vector3(width, height, depth), color, bevel);

            Box((belt + .16f) / 2, 0, w, belt - .16f, l - .06f, police ? Pal.White : paint, parked ? 0 : .055f);
            if (van)
            {
                Box(.93f, .47f, w, .96f, 1.76f, paint, parked ? 0 : .04f);
                Box(.91f, -.83f, w - .1f, .51f, .8f, Pal.Charcoal, .07f);
                Box(1.17f, -.8f, w - .08f, .08f, .79f, paint);
            }
            else
            {
                float z = bus ? 0 : coupe || luxury ? .24f : .1f;
                float span = bus ? l - .16f : limo ? 2.46f : luxury ? 1.6f : coupe ? 1.32f : kind == CarKind.Compact ? 1.63f : 1.43f;
                float h = bus ? .58f : coupe ? .29f : kind == CarKind.Compact ? .46f : .37f;
                float cab = w - (bus ? .04f : .14f);
                Box(belt + h / 2 - .02f, z, cab, h + .04f, span, Pal.Charcoal, parked ? 0 : old || coupe ? .15f : .065f);
                Box(belt + h, z, cab - (bus ? 0 : .08f), .09f, span - (bus ? 0 : .27f), bus || luxury ? trim : paint, parked ? 0 : .04f);
                int panes = bus ? (parked ? 4 : 8) : limo ? 5 : coupe ? 1 : 2;
                for (int i = 1; i < panes; i++)
                    Box(belt + h / 2, z + span * ((float)i / panes - .5f), cab + .012f, h, .055f, bus ? trim : paint);
                if (kind == CarKind.Taxi)
                {
                    var previous = k.S;
                    if (!parked) k.S = Sub.Glow;
                    Box(belt + h + .1f, z, .34f, .12f, .15f, parked ? Pal.Cream : Pal.GlowWarm);
                    k.S = previous;
                    if (!parked)
                        for (int i = 0; i < 8; i++)
                            for (int j = 0; j < 2; j++)
                                Box(.39f + j * .06f, (i - 3.5f) * .09f, w + .01f, .06f, .09f, (i + j) % 2 == 0 ? Pal.Black : Pal.White);
                }
                if (police)
                {
                    var previous = k.S;
                    if (!parked) k.S = Sub.Glow;
                    Box(belt + h + .1f, z - .04f, .28f, .1f, .14f, parked ? Pal.Red : Pal.GlowRed, 0, -.16f);
                    Box(belt + h + .1f, z - .04f, .28f, .1f, .14f, parked ? Pal.Blue : Pal.GlowBlue, 0, .16f);
                    k.S = previous;
                    Box(.42f, 0, w + .01f, .11f, .96f, Pal.CarBlue);
                }
            }

            if (!parked)
            {
                if (old)
                    for (int i = 0; i < 4; i++)
                        Box(.36f, Tire(kind, i).z, .15f, .13f, .56f, paint, .055f, Tire(kind, i).x);
                if (luxury || limo || bus)
                    Box(belt - .06f, 0, w + .012f, bus ? .13f : .035f, l - .18f, bus ? trim : Pal.SteelBright);
                if (luxury || limo)
                    for (int i = 0; i < 4; i++) Box(.32f + i * .047f, -end + .022f, .5f, .023f, .04f, Pal.SteelBright);
                if (old || luxury || limo)
                    for (int e = -1; e <= 1; e += 2) Box(.24f, e * (end - .04f), w, .08f, .08f, Pal.Steel);
            }

            var sub = k.S;
            if (!parked) k.S = Sub.Glow;
            for (int e = -1; e <= 1; e += 2)
            {
                float x = e * (w / 2 - .16f), y = Mathf.Min(.45f, belt - .11f);
                Box(y, -end + .03f, old ? .12f : .21f, coupe ? .05f : .1f, .06f, parked ? Pal.Cream : Pal.GlowWarm, 0, x);
                Box(y, end - .03f, .18f, .08f, .06f, parked ? Pal.Red : Pal.GlowRed, 0, x);
            }
            k.S = sub;
        }
    }
}

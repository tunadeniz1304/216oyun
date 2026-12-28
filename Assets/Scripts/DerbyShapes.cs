using System.Collections.Generic;
using Casino.Tycoon;
using UnityEngine;

namespace Casino
{
    public static partial class Shapes
    {
        /// Gövde tabanın ortasından bu kadar geride durur: öndeki tabureler tabanın içinde kalsın.
        public const float DerbyZ = .28f;
        static readonly Pal[] DerbySilks = { Pal.Red, Pal.Blue, Pal.Yellow, Pal.Leaf, Pal.Purple }, DerbyCoats = { Pal.Leather, Pal.LightGray, Pal.LeatherDark, Pal.White, Pal.Charcoal };

        /// Mekanik at yarışı (#932): oval pistte beş teneke at, arkada beş ampullü tabela, önde üç, uçlarda birer tabure.
        public static void Derby(Shape s)
        {
            var mid = V(0, 0, DerbyZ);
            NewModel(s, "derby", 1, 1, 1, mid);
            for (int i = 0; i < DerbyPack.Horses; i++)
            {
                int n = i;
                s.Part(DerbyRound.Horse(i), mid + DerbyRound.At(i, 0).at).Model(ModelFile.Get("derbyhorse"), c => c == "A" ? DerbySilks[n] : c == "Leather" ? DerbyCoats[n] : ModelColour(s, c));
                // tabelada atın rengi ve kazanınca yanan ampulü
                var spot = mid + V((i - 2) * .2f, .89f, .665f);
                s.k.Ellipsoid(spot, V(.045f, .045f, .02f), DerbySilks[i], 14, 8);
                var lamp = s.Part(DerbyRound.Lamp(i), spot);
                lamp.S = Sub.Glow;
                lamp.Ellipsoid(V(0, 0, -.004f), V(.062f, .062f, .024f), Pal.GlowWarm, 14, 8);
                lamp.S = Sub.Palette;
                lamp.Ellipsoid(V(0, 0, -.012f), V(.045f, .045f, .022f), DerbySilks[i], 14, 8);
            }

            Station(s, 0, mid + V(-.62f, 0, -.68f), 0);
            Station(s, 1, mid + V(0, 0, -.68f), 0);
            Station(s, 2, mid + V(.62f, 0, -.68f), 0);
            Station(s, 3, mid + V(1.1f, 0, 0), -90);
            Station(s, 4, mid + V(-1.1f, 0, 0), 90);
            s.o.bank = mid + V(0, .84f, 0);
            s.Light(mid + V(0, 1.7f, -.2f), Pal.GlowWarm, 2.2f, .9f);
            s.Foot(3.5f, 2.2f);
            s.o.nav = new List<Rect> { new(-1.18f, DerbyZ - .76f, 2.36f, 1.52f) };
            s.o.height = 1.3f;
        }

        /// Bir oyuncunun yeri: tabure, düğmelerin iki yanında jetonları ve kazanınca yanan çubuk. yaw: oyuncunun baktığı yön.
        static void Station(Shape s, int seat, Vector3 at, float yaw)
        {
            var turn = Quaternion.Euler(0, yaw, 0);
            Bets(s, seat, at + turn * V(-.145f, .792f, 0), at + turn * V(.145f, .792f, 0));
            var glow = s.Part(DerbyRound.Glow(seat), at + Vector3.up * .8f);
            glow.S = Sub.Glow;
            glow.Push(Vector3.zero, turn);
            glow.Box(V(0, .008f, .052f), V(.2f, .014f, .014f), Pal.GlowGreen, .003f);
            glow.Pop();
            var p = at + turn * V(0, 0, -.42f);
            Stool(s.k, p, yaw, Pal.RedDark, .44f);
            s.Seat(p, yaw, .45f, SeatKind.Slot);
        }
    }
}

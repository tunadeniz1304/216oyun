using System;
using System.Linq;
using UnityEngine;

namespace Casino
{
    /// Oyundaki her düz renk buradan gelir. Bir rengi değiştirmek için tablodaki hex kodunu
    /// değiştirip Casino > Kurulumu Yenile menüsünü çalıştırmak yeterli.
    public enum Pal
    {
        Black, Charcoal, DarkGray, Gray, LightGray, White, Cream, Beige, BeigeDark, SlabBrown,
        WallRed, WallNavy, WallGreen, WallPurple, WallCream, WallTeal, WallBlush, WallCharcoal,
        WoodDark, WoodMid, WoodLight, WoodBlack, WoodWhite, WoodRed,
        Gold, GoldDark, Steel, SteelDark,
        FeltGreen, FeltBlue, FeltRed, FeltPurple, FeltBlack, FeltTeal,
        Red, RedDark, Navy, Blue, Green, GreenDark, Purple, Teal, Orange, Yellow, Pink, Leaf, LeafDark, Leather, LeatherDark,
        Skin1, Skin2, Skin3, Skin4, Skin5, Hair1, Hair2, Hair3, Hair4, Hair5, Hair6, Eye, Blush,
        MirrorBlue, WheelRed, WheelBlack,
        GlowWarm, GlowRed, GlowBlue, GlowPink, GlowGreen, GlowWhite,
        Brick, BrickDark, Plaster, PlasterDark, Asphalt, RoadLine, Curb, Zinc, Iron, CarBlue,
        WallViolet, WallMidnight, WallMagenta, GlowPurple, // gece kulübü
        WallVelvet, WallIvory, // kumarhane
        Copper, // semaver
        BottleGreen, BottleAmber, BottleRed, BottleTeal, BottleYellow, BottleNavy, BottlePurple, GlassClear, Porcelain, SteelBright, // cam, sır ve çelikteki parıltı (#605)
        GrainDark, GrainMid, GrainLight, GrainBlack, GrainWhite, GrainRed, // ahşabın ikinci tonu; yeni renk hep sona eklenir, sonra Casino > Kurulumu Yenile
        Count
    }

    public static class Palette
    {
        public const int Size = 16;

        // renk, metalik, parlaklık
        static readonly (Pal p, string hex, float metal, float smooth)[] Table =
        {
            (Pal.Black,"#1F1D25",0,.3f),(Pal.Charcoal,"#33323D",0,.3f),(Pal.DarkGray,"#53545F",0,.3f),(Pal.Gray,"#8A8D98",0,.3f),(Pal.LightGray,"#C6C9D0",0,.3f),
            (Pal.White,"#F6F3EC",0,.25f),(Pal.Cream,"#EFE3CB",0,.2f),(Pal.Beige,"#E0D0B8",0,.15f),(Pal.BeigeDark,"#BFA98C",0,.15f),(Pal.SlabBrown,"#6B4637",0,.15f),
            (Pal.WallRed,"#A5283A",0,.12f),(Pal.WallNavy,"#2C4470",0,.12f),(Pal.WallGreen,"#2B6150",0,.12f),(Pal.WallPurple,"#5C3A73",0,.12f),
            (Pal.WallCream,"#E3D2B3",0,.12f),(Pal.WallTeal,"#2A7480",0,.12f),(Pal.WallBlush,"#D08C86",0,.12f),(Pal.WallCharcoal,"#3E3B49",0,.12f),
            (Pal.WoodDark,"#54302A",0,.35f),(Pal.WoodMid,"#7D4B35",0,.35f),(Pal.WoodLight,"#B67F52",0,.35f),(Pal.WoodBlack,"#2B2328",0,.4f),(Pal.WoodWhite,"#EFE8DC",0,.35f),(Pal.WoodRed,"#7A2E2B",0,.4f),
            (Pal.Gold,"#E0AE4E",.3f,.68f),(Pal.GoldDark,"#A87A32",.3f,.62f),(Pal.Steel,"#A9B3BF",.4f,.74f),(Pal.SteelDark,"#6C7785",.4f,.68f),
            (Pal.FeltGreen,"#2B7E56",0,.05f),(Pal.FeltBlue,"#2B5C94",0,.05f),(Pal.FeltRed,"#A32D3B",0,.05f),(Pal.FeltPurple,"#643E86",0,.05f),(Pal.FeltBlack,"#34323D",0,.05f),(Pal.FeltTeal,"#1F7F86",0,.05f),
            (Pal.Red,"#BF3340",0,.3f),(Pal.RedDark,"#86222F",0,.3f),(Pal.Navy,"#27385C",0,.25f),(Pal.Blue,"#3E76B5",0,.3f),(Pal.Green,"#4C9A62",0,.3f),(Pal.GreenDark,"#2C5C46",0,.3f),
            (Pal.Purple,"#76509C",0,.3f),(Pal.Teal,"#3B9AA0",0,.3f),(Pal.Orange,"#DC843B",0,.3f),(Pal.Yellow,"#EBC04F",0,.3f),(Pal.Pink,"#DE8199",0,.3f),
            (Pal.Leaf,"#4C9A4E",0,.25f),(Pal.LeafDark,"#357A41",0,.25f),(Pal.Leather,"#6A4034",0,.4f),(Pal.LeatherDark,"#472A26",0,.4f),
            (Pal.Skin1,"#F7D3B5",0,.15f),(Pal.Skin2,"#EDBB92",0,.15f),(Pal.Skin3,"#CC9166",0,.15f),(Pal.Skin4,"#99623F",0,.15f),(Pal.Skin5,"#6E432D",0,.15f),
            (Pal.Hair1,"#2A2328",0,.3f),(Pal.Hair2,"#55352A",0,.3f),(Pal.Hair3,"#8A5533",0,.3f),(Pal.Hair4,"#E4B75F",0,.3f),(Pal.Hair5,"#B4512F",0,.3f),(Pal.Hair6,"#A9A7AB",0,.3f),
            (Pal.Eye,"#231D24",0,.6f),(Pal.Blush,"#E89C86",0,.1f),
            (Pal.MirrorBlue,"#BFDDE6",.3f,.9f),(Pal.WheelRed,"#B92E3A",0,.45f),(Pal.WheelBlack,"#221F27",0,.45f),
            (Pal.GlowWarm,"#FFDC96",0,0),(Pal.GlowRed,"#FF5550",0,0),(Pal.GlowBlue,"#62C8FF",0,0),(Pal.GlowPink,"#FF7FB4",0,0),(Pal.GlowGreen,"#7DF29B",0,0),(Pal.GlowWhite,"#FFF6E2",0,0),
            (Pal.Brick,"#A65C44",0,.1f),(Pal.BrickDark,"#83473A",0,.1f),(Pal.Plaster,"#D8CBB2",0,.08f),(Pal.PlasterDark,"#B9A98E",0,.08f),(Pal.Asphalt,"#3A4350",0,.15f),(Pal.RoadLine,"#C8BE9C",0,.1f),(Pal.Curb,"#8D939C",0,.12f),(Pal.Zinc,"#BCC5CA",.25f,.6f),(Pal.Iron,"#33353D",.15f,.4f),(Pal.CarBlue,"#2C4F8E",.1f,.6f),
            (Pal.WallViolet,"#4B2F7C",0,.12f),(Pal.WallMidnight,"#262440",0,.12f),(Pal.WallMagenta,"#8A2E6E",0,.12f),(Pal.GlowPurple,"#A65BFF",0,0),
            (Pal.WallVelvet,"#6E1427",0,.12f),(Pal.WallIvory,"#E9D5A4",0,.12f),(Pal.Copper,"#C0693A",.25f,.6f),
            (Pal.BottleGreen,"#2F6B4A",0,.92f),(Pal.BottleAmber,"#D07A2C",0,.92f),(Pal.BottleRed,"#8E2433",0,.92f),(Pal.BottleTeal,"#3B9AA0",0,.92f),(Pal.BottleYellow,"#E6BC4E",0,.92f),(Pal.BottleNavy,"#2B4170",0,.92f),(Pal.BottlePurple,"#76509C",0,.92f),
            (Pal.GlassClear,"#D9E8EE",0,.92f),(Pal.Porcelain,"#F6F3EC",0,.88f),(Pal.SteelBright,"#D2DBE4",.4f,.85f),
            (Pal.GrainDark,"#633A32",0,.35f),(Pal.GrainMid,"#8C583F",0,.35f),(Pal.GrainLight,"#A8724A",0,.35f),(Pal.GrainBlack,"#372D32",0,.4f),(Pal.GrainWhite,"#E1D8C9",0,.35f),(Pal.GrainRed,"#8B3934",0,.4f),
        };

        static Color[] cols;
        static void Init()
        {
            if (cols != null) return;
            cols = new Color[(int)Pal.Count];
            foreach (var e in Table) { ColorUtility.TryParseHtmlString(e.hex, out var c); cols[(int)e.p] = c; }
        }

        public static Color Get(Pal p) { Init(); return cols[(int)p]; }
        public static Vector2 UV(Pal p) => new Vector2(((int)p % Size + .5f) / Size, ((int)p / Size + .5f) / Size);

        /// Ahşabın bir ton farklısı: aynı eşyanın çıtaları ve kuşakları tek renk durmasın. Ahşap değilse kendisi.
        public static Pal Grain(Pal wood) => wood switch
        {
            Pal.WoodDark => Pal.GrainDark, Pal.WoodMid => Pal.GrainMid, Pal.WoodLight => Pal.GrainLight, Pal.WoodBlack => Pal.GrainBlack, Pal.WoodWhite => Pal.GrainWhite, Pal.WoodRed => Pal.GrainRed, _ => wood,
        };
        /// Aynı rengin şişe camı: mat boya yerine parlar. Karşılığı yoksa kendisi.
        public static Pal Bottle(Pal drink) => drink switch
        {
            Pal.GreenDark => Pal.BottleGreen, Pal.Orange => Pal.BottleAmber, Pal.RedDark or Pal.Red => Pal.BottleRed, Pal.Teal => Pal.BottleTeal, Pal.Yellow => Pal.BottleYellow, Pal.Navy => Pal.BottleNavy, Pal.Purple => Pal.BottlePurple, _ => drink,
        };
        /// Kumaşın biyesi ve düğmesi: hep var olan bir renk, kumaştan seçilecek kadar farklı.
        public static Pal Seam(Pal fabric) => fabric switch
        {
            Pal.Red => Pal.RedDark, Pal.Navy => Pal.CarBlue, Pal.GreenDark => Pal.LeafDark, Pal.Purple => Pal.WallPurple, Pal.Teal => Pal.WallTeal, Pal.Orange => Pal.Copper, Pal.Cream => Pal.BeigeDark, Pal.Charcoal => Pal.Black, Pal.Leather => Pal.LeatherDark, _ => fabric,
        };

        public static Texture2D MakeColorTexture()
        {
            Init();
            var t = new Texture2D(Size, Size, TextureFormat.RGBA32, false);
            var px = new Color[Size * Size];
            for (int i = 0; i < px.Length; i++) px[i] = i < cols.Length ? cols[i] : Color.magenta;
            t.SetPixels(px); t.Apply();
            return t;
        }

        public static Texture2D MakeSurfaceTexture()
        {
            var t = new Texture2D(Size, Size, TextureFormat.RGBA32, false, true);
            var px = new Color[Size * Size];
            foreach (var e in Table) px[(int)e.p] = new Color(e.metal, e.metal, e.metal, e.smooth);
            t.SetPixels(px); t.Apply();
            return t;
        }

        // Arayüzdeki renk seçenekleri
        /// Rengin oyuncuya yazılan adı: "FeltGreen" -> "Green", "WoodDark" -> "Dark wood", "RedDark" -> "Dark red" (#1332).
        public static string NameOf(Pal p)
        {
            var words = System.Text.RegularExpressions.Regex.Matches(p.ToString(), "[A-Z][a-z]*").Select(m => m.Value).ToList();
            if (words.Count > 1)
            {
                if (words[0] is "Felt" or "Glow" or "Wall") words.RemoveAt(0);
                else if (words[0] == "Wood" || words[^1] == "Dark") words.Reverse();
            }
            string name = string.Join(" ", words).ToLowerInvariant();
            return char.ToUpperInvariant(name[0]) + name[1..];
        }

        public static readonly Pal[] Felts = { Pal.FeltGreen, Pal.FeltBlue, Pal.FeltRed, Pal.FeltPurple, Pal.FeltTeal, Pal.FeltBlack };
        public static readonly Pal[] Fabrics = { Pal.Red, Pal.Navy, Pal.GreenDark, Pal.Purple, Pal.Teal, Pal.Orange, Pal.Cream, Pal.Charcoal, Pal.Leather };
        public static readonly Pal[] Woods = { Pal.WoodDark, Pal.WoodMid, Pal.WoodLight, Pal.WoodRed, Pal.WoodBlack, Pal.WoodWhite };
        public static readonly Pal[] Walls = { Pal.WallRed, Pal.WallNavy, Pal.WallGreen, Pal.WallPurple, Pal.WallTeal, Pal.WallBlush, Pal.WallCream, Pal.WallCharcoal };
        /// Salonun duvarı: yukarıdakiler, kulüple ve kumarhaneyle gelenler. Kayıt sıra numarası tutar, yenisi sona eklenir. Hangisi nerede seçilir: GameMode.WallChoices.
        public static readonly Pal[] RoomWalls = { Pal.WallRed, Pal.WallNavy, Pal.WallGreen, Pal.WallPurple, Pal.WallTeal, Pal.WallBlush, Pal.WallCream, Pal.WallCharcoal, Pal.WallViolet, Pal.WallMidnight, Pal.WallMagenta, Pal.WallVelvet, Pal.WallIvory };
        public static readonly Pal[] Frames = { Pal.Gold, Pal.Steel, Pal.WoodDark, Pal.WoodBlack, Pal.WoodWhite };
        public static readonly Pal[] Machines = { Pal.Blue, Pal.Purple, Pal.Orange, Pal.Red, Pal.Teal, Pal.Green, Pal.Charcoal };
        public static readonly Pal[] Pots = { Pal.White, Pal.Gold, Pal.Red, Pal.Navy, Pal.Charcoal, Pal.WoodMid };
        public static readonly Pal[] Glows = { Pal.GlowWarm, Pal.GlowWhite, Pal.GlowRed, Pal.GlowPink, Pal.GlowBlue, Pal.GlowGreen };
    }
}

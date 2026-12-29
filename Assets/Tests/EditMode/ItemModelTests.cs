using System;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Casino.Tests
{
    /// Tools/make_item_models.py'nin yazdığı eşya modelleri (#949).
    public class ItemModelTests
    {
        static readonly string[] Names = { "samovar", "shuffler", "numberboard", "cleaningcart", "toolcabinet", "smokefilter", "doorscanner", "discoball", "pooltable", "decolamp", "mirrorcolumn", "pianogold", "carstand", "carcity", "carclassic", "carsport", "tulipsconce", "marbletable", "sunsetpainting",
            "sunburstclock", "retromic", "traveltrunk", "glassscreen", "speakers", "vinylwall", "synth", "mirrorwall", "banquette",
            "glassblocks", "ceilingfan", "crttv", "gumball", "sodafridge", "roulette", "roulettewheel", "blackjack", "poker",
            "hilo", "baccarat", "g_threecard", "craps", "autoroulette", "foosball", "airhockey", "arcade", "pinball", "cocktailarcade", "queuebench", "borne",
            "bellbutton", "moneycounter", "dummystock", "rotaryphone", "highcard", "tombala", "tombalacage", "coinpusher", "coinpushershelf", "derby", "derbyhorse",
            "umbrella", "dartboard", "birdcage", "shipwheel", "fishnet", "modelship", "boombox", "wallcal",
            "fountain", "aquarium", "goldpalm", "crystalcurtain", "telex", "pitstand", "changecart", "bingo", "bingoglobe",
            "lasers", "smokemachine", "bubblelamp", "lavalamp", "neonpalm", "neonarrow",
            "ticketkiosk", "changemachine", "jackpottotem",
            "atm", "photobooth", "cigmachine", "goldphone", "goldphonetable", "cigarcabinet", "champagne",
            "slotlamp", "slotbulbs", "slotdesk", "pokerlamp", "pokerfan", "pokerbulbs", "fortunewheel", "fortunestand" };

        [Test] public void The_file_is_whole([ValueSource(nameof(Names))] string name)
        {
            var m = ModelFile.Get(name);
            Assert.IsNotNull(m);
            Assert.AreEqual(m.corners.Length, m.colours.Length * 3);
            Assert.IsTrue(m.corners.All(c => c >= 0 && c < m.points.Length));
            Assert.IsTrue(m.colours.All(c => c < m.slots.Length));
            Assert.IsTrue(m.normals.All(n => Mathf.Abs(n.magnitude - 1) < .01f));
            foreach (var s in m.slots) if (s is not ("A" or "B" or "B2")) Assert.IsTrue(Enum.TryParse<Pal>(s, out _), s + " Palette'te yok");
        }

        [Test] public void Nothing_is_heavier_than_the_piano([ValueSource(nameof(Names))] string name)
            => Assert.LessOrEqual(ModelFile.Get(name).colours.Length, ModelFile.Get("piano").colours.Length);

        /// Yüzler dışa bakar: ters dönmüş üçgen oyunda görünmez.
        [Test] public void Faces_point_the_way_they_are_lit([ValueSource(nameof(Names))] string name)
        {
            var m = ModelFile.Get(name);
            int wrong = 0;
            for (int i = 0; i < m.corners.Length; i += 3)
            {
                Vector3 a = m.points[m.corners[i]], b = m.points[m.corners[i + 1]], c = m.points[m.corners[i + 2]];
                var light = m.normals[m.corners[i]] + m.normals[m.corners[i + 1]] + m.normals[m.corners[i + 2]];
                if (Vector3.Dot(Vector3.Cross(b - a, c - a), light) < 0) wrong++;
            }
            Assert.Less(wrong, m.colours.Length / 200f, "ters yüz");
        }

        /// Bilardo masasının çuhası ile ahşabı oyuncunun seçtiği renktir.
        [Test] public void The_pool_table_wears_the_chosen_cloth_and_wood()
        {
            Mesh Build(Pal cloth, Pal wood)
            {
                var k = new MeshKit();
                k.Model(ModelFile.Get("pooltable"), n => n switch { "A" => cloth, "B" => wood, "B2" => Palette.Grain(wood), _ => Enum.Parse<Pal>(n) });
                return k.ToMesh("pool", out _);
            }
            var red = Build(Pal.FeltRed, Pal.WoodLight).uv;
            Assert.IsTrue(red.Contains(Palette.UV(Pal.FeltRed)));
            Assert.IsTrue(red.Contains(Palette.UV(Pal.WoodLight)));
            Assert.IsFalse(Build(Pal.FeltBlue, Pal.WoodDark).uv.Contains(Palette.UV(Pal.FeltRed)));
        }
    }
}

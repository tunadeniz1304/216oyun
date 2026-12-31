using UnityEngine;

namespace Casino.Tycoon
{
    /// Yedek jeneratör (#1264): 3D Blender modelinden kurulur, şehir elektrik kesintisinde salonu ayakta tutar.
    public class GeneratorPack : ItemPack
    {
        public const string KeyName = "generator";

        public override string Key => KeyName;
        public override string EnglishName => "Backup generator";
        public override int Venue => 1;
        public override string Does => "Keeps your lights on during a city blackout and draws the dark street inside.";

        public override ItemDef MakeCard() => new()
        {
            cat = PackWords.Equipment,
            a = new Swatch(PackWords.Body, Palette.Machines, 2),
            build = Build
        };

        public override ItemStat MakeStats() => new()
        {
            price = 1200,
            nightly = 15,
            security = 1,
            breaks = true
        };

        static void Build(Shape s)
        {
            s.k.Model(ModelFile.Get(KeyName), name => Shapes.ModelColour(s, name));
            s.Light(new Vector3(.12f, .44f, -.32f), Pal.GlowGreen, 1.4f, .9f);
            s.Foot(.92f, .64f);
            s.o.height = 1f;
        }
    }
}

using System;
using UnityEngine;

namespace Casino.Tycoon
{
    /// Yeni oyunun üç zorluğu (#671). Kayda sayı olarak yazılır, sırası değişmez: alanı olmayan eski kayıt 0, yani Harbor'dır.
    public enum Level { Harbor, QuietStreet, HotSummer }

    /// Bir zorluğun değiştirdiği iki şey: gecelik ısı artışı ve kira. Başlangıç parası ve hedefler hepsinde aynıdır.
    public class LevelDef { public Level level; public string name, about, effect; public float heat = 1, rent = 1; }

    /// Seçilen zorluk ortak çarpanlara yazar. Kartların kendi ısısı değişmez: kartta yazan sayı her zorlukta doğru kalır.
    public class Difficulty : GameSystem
    {
        /// Menüdeki sıra. Çarpanlar öneridir, botla ölçüldü (docs/DENGE.md).
        public static readonly LevelDef[] All =
        {
            new() { level = Level.QuietStreet, name = "Quiet street", about = "The police take their time.", effect = "Nightly heat -30%", heat = .7f },
            new() { level = Level.Harbor, name = "Harbor", about = "The usual game.", effect = "Normal heat and rent" },
            new() { level = Level.HotSummer, name = "Hot summer", about = "The police watch closely and landlords want more.", effect = "Nightly heat +40%\nRent +25%", heat = 1.4f, rent = 1.25f },
        };
        public static LevelDef Of(Level level) => Array.Find(All, d => d.level == level) ?? Of(Level.Harbor);
        public static LevelDef Of(CoreData core) => Of(core?.difficulty ?? Level.Harbor);
        /// Açık oyunun zorluğu; oyun yoksa Harbor.
        public static LevelDef Now => Of(Game.I?.Core);

        public override void Mods(ModSheet m)
        {
            var d = Of(G.Core);
            m.Times(Mod.HeatGain, d.heat, d.name);
            m.Times(Building.RentTimes, d.rent, d.name);
        }

        public override void Dev(DevMenu m)
        {
            m.Row("Difficulty", () => Of(G.Core).name, ("Next", () => G.Core.difficulty = All[(Array.IndexOf(All, Of(G.Core)) + 1) % All.Length].level));
        }
    }
}

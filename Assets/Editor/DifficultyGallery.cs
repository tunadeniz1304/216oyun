using System.Collections;
using System.Linq;
using Casino.Tycoon;
using UnityEditor;
using UnityEngine.UIElements;
using static Casino.EditorTools.PlayGallery;

namespace Casino.EditorTools
{
    /// Yeni oyunun zorluk seçimini ve demonun sonunu (#671) gezer. Resimler Builds/level_*.png.
    /// Komut satırı: -executeMethod Casino.EditorTools.DifficultyGallery.Run (-quit olmadan).
    public static class DifficultyGallery
    {
        [MenuItem("Casino/Zorluk ve Demo Galerisi")]
        public static void Run() => PlayGallery.Run("ZORLUK", Walk);

        static Game G => Game.I;
        static void Shot(string name) => PlayGallery.Shot("level_" + name);
        static bool Says(string text) => Root.Query<Label>().ToList().Any(l => l.text == text);
        static VisualElement With(string cls, string text) => Root.Query(className: cls).ToList().Find(e => e.Query<Label>().ToList().Any(l => l.text == text));

        static IEnumerator Walk()
        {
            CheckText = true;
            yield return 10;
            Click(With("menu", "New game")); yield return 20;
            Shot("1_choice"); yield return 5;
            Check(Difficulty.All.All(d => Says(d.name)), "üç zorluk görünmüyor");
            Click(With("btn", "Cancel")); yield return 5;
            Check(G == null, "vazgeçince oyun açıldı");

            Click(With("menu", "New game")); yield return 5;
            Click(With("sv-level", "Hot summer")); yield return 20;
            Check(G?.Core.difficulty == Level.HotSummer, "seçilen zorluk açılmadı");
            Shot("2_hot_map"); yield return 5;
            Check(Says("$138 a night"), "haritada yüksek kira yazmıyor");

            // menüye dönüş: zorluk yuvada yazar, dolu yuvada silme sorusundan sonra yine sorulur
            GameRunner.I.ToMenu(); yield return 20;
            Click(With("menu", "Saves")); yield return 30;
            Shot("3_menu"); yield return 5;
            Check(Root.Query<Label>().ToList().Any(l => l.text.EndsWith("Hot summer")), "yuvada zorluk yazmıyor");
            Click(With("sv-act", "New")); yield return 5;
            Click(With("btn", "Erase and start new")); yield return 5;
            Check(Says("How hard?"), "silme onayından sonra zorluk sorulmadı");
            Click(With("btn", "Cancel")); yield return 5;
            Check(Saves.ReadSlot(1, out _, out _) != null, "vazgeçince eski kayıt silindi");

            GameRunner.I.ContinueSlot(1); yield return 10;
            SaveUI.CloseOverlay();
            Check(G?.Core.difficulty == Level.HotSummer, "kayıttan devam edince zorluk değişti");

            // ---------- demo ----------
            Demo.On = true;
            Check(G.Find<CityMap>().Buy(VenueDefs.Of(1)), "demoda ilk mekân alınamadı"); yield return 3;
            IntroStage.I.End(); G.Find<FirstNight>().Again(false); G.Find<FirstNight>().EndTour(); yield return 10;
            G.OpenMap(); yield return 20;
            Check(!Says(Demo.EndTitle), "şartlar dolmadan demo bitti");
            Shot("4_demo_locked"); yield return 5;
            G.Find<Goals>().ReadyForNext(); G.CloseMap(); yield return 40;
            Shot("5_demo_goals"); yield return 5;
            Check(Says(Demo.EndTitle), "hedef köşesinde demo sonu yazmıyor");
            G.OpenMap(); yield return 20;
            Shot("6_demo_end"); yield return 5;
            Check(Says(Demo.EndTitle) && Says(Demo.EndText), "kartta demo sonu yazmıyor");
            Check(Root.Q(className: "map-buy") == null, "demoda satın alma düğmesi var");
            Demo.On = false;
            G.CloseMap(); G.OpenMap(); yield return 10;
            Check(Root.Q(className: "map-buy") != null, "tam oyunda kulüp satılmıyor");
        }
    }
}

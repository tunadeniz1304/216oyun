using UnityEngine.UIElements;

namespace Casino.Tycoon
{
    /// Yeni arayüzün parçalarını oyunda gösteren deneme sayfası (#817). Oyuncu görmez, yalnız deneme menüsünden açılır.
    /// Parçaların kendisi UI/Kit.uss içindeki sınıflardır; ekranlar buraya değil o sınıflara bağlanır.
    public class UiKit : GameSystem
    {
        /// Mekânların ince kenarı, sırayla.
        public static readonly string[] Edges = { "kit-brass", "kit-copper", "kit-gold" };
        static readonly string[] States = { "", "kit-over", "kit-down" };

        public override void Dev(DevMenu m) => m.Button("Show the UI kit", () => TycoonHud.I.Sheet("UiKit", Fill));

        public static void Fill(VisualElement page)
        {
            var tray = TycoonHud.Box("kit-tray kit-show", page, true); tray.styleSheets.Add(UnityEngine.Resources.Load<StyleSheet>("UI/Tycoon/UiKit"));
            for (int i = 0; i < Edges.Length; i++)
            {
                var row = TycoonHud.Box("kit-show-row " + Edges[i], tray);
                foreach (var s in States[..2]) Text("34/60", TycoonHud.Box("kit-capsule kit-show-capsule " + s, row, true));
                foreach (var s in States) Text("Roulette", TycoonHud.Box("kit-card kit-show-card " + s, row, true));
                foreach (var s in States) Icon(Ico.People, TycoonHud.Box("kit-tile " + s, row, true));
                Icon(Ico.Tables, TycoonHud.Box("kit-tile kit-on", row, true));
            }
            var last = TycoonHud.Box("kit-show-row", tray);
            foreach (var s in States) Text("Open doors", TycoonHud.Box("kit-button kit-main kit-show-button " + s, last, true));
            foreach (var s in States) Text("1x", TycoonHud.Box("kit-button kit-show-small " + s, last, true));
            Text("2x", TycoonHud.Box("kit-capsule kit-on kit-show-small", last, true));
            Text("3x", TycoonHud.Box("kit-button kit-off kit-show-small", last, true));
            var close = TycoonHud.Box("kit-button kit-show-button kit-show-close", tray, true); Text("Close", close);
            close.RegisterCallback<ClickEvent>(_ => TycoonHud.I.CloseWindow());
        }
        static void Text(string t, VisualElement into) => into.Add(Hud.Text(t, "kit-show-text"));
        static void Icon(Ico i, VisualElement into) => into.Add(new Icon(i, 48));
    }
}

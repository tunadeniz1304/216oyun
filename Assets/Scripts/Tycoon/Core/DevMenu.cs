using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace Casino.Tycoon
{
    /// Ctrl+Shift+F1: deneme menüsü. Editörde ve deneme derlemesinde yalnız F1 de açar; teslim edilen oyunda tek tuşla açılmaz (#670). Her sistem Dev(m) içinde kendi düğmelerini ekler: m.Button("Raid now", StartRaid).
    [DefaultExecutionOrder(80)]
    public class DevMenu : MonoBehaviour
    {
        VisualElement layer, panel, list; string group; Game of; readonly List<(Label l, Func<string> value)> live = new();
        static Game G => Game.I;

        void Start()
        {
            layer = TycoonHud.Box("root", GetComponent<UIDocument>().rootVisualElement); layer.styleSheets.Add(Resources.Load<StyleSheet>("UI/Hud")); layer.styleSheets.Add(Resources.Load<StyleSheet>("UI/Tycoon/Core")); layer.style.unityFontDefinition = FontDefinition.FromFont(Resources.Load<Font>("UI/Inter-SemiBold"));
        }

        void Update()
        {
            if (Keyboard.current is { } kb && kb.f1Key.wasPressedThisFrame && Opens(kb.ctrlKey.isPressed && kb.shiftKey.isPressed, Trying)) Toggle();
            if (panel != null && G != of) Close(); // oyun kapandı ya da değişti: eski değerler okunmasın
            if (panel != null) foreach (var (l, value) in live) l.text = value();
        }
        static bool Trying =>
#if HOUSE_EDGE_TRIAL
            true;
#else
            Application.isEditor;
#endif
        /// both: Ctrl ve Shift basılı. trying: editör ya da deneme derlemesi.
        public static bool Opens(bool both, bool trying) => both || trying;
        public void Toggle() { if (panel != null) Close(); else Open(); }
        void Close() { panel?.RemoveFromHierarchy(); panel = null; live.Clear(); }

        void Open()
        {
            Close(); of = G; layer.BringToFront(); panel = TycoonHud.Box("panel he-dev", layer, true); panel.Add(Hud.Text("Dev menu (Ctrl+Shift+F1)", "side-title")); var scroll = new ScrollView(ScrollViewMode.Vertical) { horizontalScrollerVisibility = ScrollerVisibility.Hidden }; scroll.AddToClassList("he-list"); panel.Add(scroll); list = scroll.contentContainer;
            if (G != null)
            {
                group = "Gauges"; foreach (Stat s in Enum.GetValues(typeof(Stat))) { var st = s; float step = s == Stat.Cash ? 500 : 10; Row(s.ToString(), () => s == Stat.Cash ? Lang.Money(G.Cash) : G.Get(st).ToString("0"), ("−", () => G.Add(st, -step, "Dev menu")), ("+", () => G.Add(st, step, "Dev menu"))); }
                group = "Time"; Button("Skip this night", () => Skip(1)); Button("Skip 10 nights", () => Skip(10)); Button("Rain on/off", () => Rain.Force = Rain.Tonight == Sky.Rain ? Sky.Clear : Sky.Rain); Button("Snow on/off", () => Rain.Force = Rain.Tonight == Sky.Snow ? Sky.Clear : Sky.Snow); foreach (var s in G.Systems) { group = s.Id; s.Dev(this); }
            }
            if (G != null) { group = "River boat"; Button(RiverBoat.I ? "Back to my place" : "Look at the boat", () => { Close(); if (RiverBoat.I) RiverBoat.Hide(); else RiverBoat.Show(); }); Button("Take the boat out", () => { Close(); RiverBoat.Show(); RiverBoat.I.Sail(); }); }
            group = "Menus"; Row("Demo (back room only)", () => Demo.On ? "On" : "Off", ("Switch", () => Demo.On = !Demo.On)); if (G != null) Button("Pause menu", () => { Close(); PauseMenu.I.Open(); }); Button("Settings", () => { Close(); PauseMenu.I.OpenSettings(); }); Button("Look for Turkish on screen", FindTurkish);
            group = "Old modes"; Button("7 Nights", () => { Close(); GameRunner.I.OpenSevenNights(); }); Button("Back Room", () => { Close(); GameRunner.I.OpenBackRoom(); }); Button("Free Mode", () => { Close(); GameRunner.I.OpenFree(); }); if (GameMode.OldMenu) Button("House Edge", () => { Close(); GameRunner.I.BackToHouseEdge(); });
        }

        /// O an görünen bütün yazılara bakar. Salondaki tabelalar resimdir, onları göz denetler.
        void FindTurkish()
        {
            var found = LangCheck.In(layer.parent, true); foreach (var t in found) Debug.LogWarning("Türkçe yazı: " + t); Hud.I.Toast(found.Count == 0 ? "No Turkish on this screen" : $"{found.Count} left, first: {found[0]}", found.Count == 0);
        }

        /// Gece yarıda durduysa (baskın) menü kapanır, kart görünsün.
        void Skip(int n) { for (int i = 0; i < n; i++) { if (G.Phase == Phase.Report) G.NextDay(); if (G.Phase is Phase.Day or Phase.Night or Phase.Closing && !G.SkipNight()) { Close(); return; } } }

        // ---------- sistemlerin kullandıkları ----------
        public void Button(string text, Action act) { Head(); list.Add(Hud.Btn(null, text, act, null, "he-dev-btn")); }
        /// Canlı bir değer ve yanında düğmeler.
        public void Row(string name, Func<string> value, params (string text, Action act)[] buttons)
        {
            Head(); var r = TycoonHud.Box("he-row", list); r.Add(Hud.Text(name, "he-name")); var v = Hud.Text(value(), "he-value"); r.Add(v); live.Add((v, value)); foreach (var (t, act) in buttons) r.Add(Hud.Btn(null, t, act, null, "step"));
        }
        /// Başlık, grubun ilk satırıyla birlikte gelir: düğme eklemeyen sistem listede görünmez.
        void Head() { if (group == null) return; list.Add(Hud.Text(group, "group")); group = null; }
    }
}

using UnityEngine;
using UnityEngine.UIElements;

namespace Casino.Tycoon
{
    /// Yeni mekânın ilk gecesi: üstte birkaç saniyelik yazı, kulüpte neon titreyerek yanar. Oyunu durdurmaz, tıklamayı kesmez.
    /// Büyük açılış sahnesi #340'ın işi (Moving.OpeningNight).
    static class OpeningSign
    {
        const long Enter = 60, Stay = 3600, Gone = 4400; // milisaniye

        public static void Show(VenueData v)
        {
            if (!TycoonHud.I) return; // ekransız oyun
            ClubGlow.Flicker();
            var doc = TycoonHud.I.GetComponent<UIDocument>().rootVisualElement;
            var sign = TycoonHud.Box("root op-sign", doc);
            sign.styleSheets.Add(Resources.Load<StyleSheet>("UI/Hud"));
            sign.styleSheets.Add(Resources.Load<StyleSheet>("UI/Tycoon/Moving"));
            sign.style.unityFontDefinition = FontDefinition.FromFont(Resources.Load<Font>("UI/Inter-SemiBold"));
            var plate = TycoonHud.Box("op-plate", sign);
            plate.Add(Hud.Text("Opening night", "op-big"));
            plate.Add(Hud.Text(v.name, "op-small"));
            Sfx.Play("win");
            sign.schedule.Execute(() => sign.AddToClassList("show")).StartingIn(Enter);
            sign.schedule.Execute(() => sign.RemoveFromClassList("show")).StartingIn(Stay);
            sign.schedule.Execute(() => sign.RemoveFromHierarchy()).StartingIn(Gone);
        }
    }
}

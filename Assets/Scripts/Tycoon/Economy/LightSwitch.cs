using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace Casino.Tycoon
{
    /// Işık düğmesi ve L tuşu: gece, yalnız 1. mekânda. Devriye sokaktayken düğme uyarır, ışığı gördükçe altındaki çubuk dolar.
    public class LightSwitch : MonoBehaviour
    {
        enum Look { Lit, Dark, Police }

        Patrol patrol;
        Game game;
        VisualElement panel, button, seen;
        Look? shown;

        public static void Attach(TycoonHud hud, Patrol patrol, Game game)
        {
            var s = new GameObject("LightSwitch").AddComponent<LightSwitch>();
            s.patrol = patrol;
            s.game = game;
            s.panel = hud.Panel("Lights", Slot.Bottom, When.Night, "Police");
            s.panel.AddToClassList("police-lights");
            s.button = TycoonHud.Box("rig light", s.panel, true);
            s.button.RegisterCallback<ClickEvent>(_ => patrol.Switch());
            s.seen = TycoonHud.Box("meter-fill bad", TycoonHud.Box("meter police-seen", s.panel));
        }

        void Update()
        {
            if (Game.I != game) { Destroy(gameObject); return; }
            bool night = patrol.Here && game.Phase == Phase.Night;
            panel.EnableInClassList("police-none", !night || !patrol.Needed);
            if (!night) return;

            var kb = Keyboard.current;
            if (kb != null && Keymap.Pressed(kb, KeyAct.Lights) && !TycoonHud.I.Blocks && !Hud.I.Typing) patrol.Switch();
            Draw(game.LightsOff ? Look.Dark : Patrol.Outside || patrol.Soon ? Look.Police : Look.Lit);
            seen.style.width = Length.Percent(patrol.Seen * 100);
        }

        int keys;
        void Draw(Look now)
        {
            if (shown == now && keys == Keymap.Version) return;
            (shown, keys) = (now, Keymap.Version);
            button.EnableInClassList("off", now == Look.Dark);
            button.EnableInClassList("alert", now == Look.Police);
            button.Clear();
            button.Add(new Icon(now == Look.Dark ? Ico.BulbOff : Ico.Bulb, 30));
            button.Add(Hud.Text(now switch { Look.Dark => "Turn the lights on", Look.Police => "Police! Lights off", _ => "Lights off" }, "light-name"));
            button.Add(Hud.Text(Keymap.Hint(KeyAct.Lights), "key"));
        }
    }
}

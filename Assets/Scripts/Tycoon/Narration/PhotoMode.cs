using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace Casino.Tycoon
{
    /// Fotoğraf modu: oyuncu salonun istediği kareyi çeker ve PNG olarak kaydeder. P ile açılır.
    public class PhotoMode : GameSystem
    {
        /// Fotoğraf modu açık mı?
        public static bool On { get; private set; }
        static PhotoModeView view;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { On = false; view = null; }

        /// Fotoğraf modu şimdi açılabilir mi?
        public static bool CanOpen(Game g) => g != null && g.Venue != null && g.Phase is Phase.Day or Phase.Night or Phase.Closing && !PauseMenu.On && !Narrator.Busy && !VenueIntro.Playing && g.Find<Events>()?.Card == null;

        public static void Toggle() { if (On) Exit(); else Enter(); }

        public static void Enter()
        {
            if (!CanOpen(Game.I) || view == null) return;
            BuildController.I?.Cancel();
            BuildController.I?.Select(null);
            Decorating.Stop();
            TycoonHud.I?.CloseWindow();
            On = true;
            Hud.I?.SetPhotoHidden(true);
            TycoonHud.I?.SetPhotoHidden(true);
            UnityEngine.Cursor.visible = false;
            view.Show(Game.I);
            Sfx.Play("click");
        }

        public static void Exit()
        {
            if (!On) return;
            On = false;
            UnityEngine.Cursor.visible = true;
            Hud.I?.SetPhotoHidden(false);
            TycoonHud.I?.SetPhotoHidden(false);
            view?.Hide();
        }

        /// Fotoğrafın köşesindeki mekân ve gece yazısı.
        public static string StampText(string venueName, int night) => $"{(string.IsNullOrEmpty(venueName) ? "House Edge" : venueName).ToUpperInvariant()}  ·  NIGHT {Mathf.Max(1, night)}";

        public override void BuildUI(TycoonHud hud) => view = PhotoModeView.Attach(hud, G);

        public override void Dev(DevMenu m)
        {
            m.Button("Photo mode", () => { m.Toggle(); Toggle(); });
            m.Button("Save venue photo PNG", () =>
            {
                if (G.Venue == null) { Hud.I?.Toast("Move into a venue first"); return; }
                var p = PressPhoto.SaveVenuePhoto(G.Venue.Shown, G.Night, G.Venue.tier);
                Hud.I?.Toast(p != null ? "Photo saved: " + System.IO.Path.GetFileName(p) : "Could not save photo", p != null);
            });
        }
    }

    /// Fotoğraf modunun ekranı: ince çerçeve, mekân damgası, tuş ipucu ve kayıt bildirimi.
    [DefaultExecutionOrder(63)]
    public class PhotoModeView : MonoBehaviour
    {
        Game game;
        VisualElement layer, frame, stamp, hint, saved;
        Label stampText, savedText, keys;
        float savedUntil;

        public static PhotoModeView Attach(TycoonHud hud, Game game)
        {
            var v = new GameObject("PhotoModeView").AddComponent<PhotoModeView>();
            v.game = game;
            var doc = hud.GetComponent<UIDocument>().rootVisualElement;
            v.layer = TycoonHud.Box("root pm-root", doc);
            v.layer.styleSheets.Add(Resources.Load<StyleSheet>("UI/Hud"));
            v.layer.styleSheets.Add(Resources.Load<StyleSheet>("UI/Tycoon/PhotoMode"));
            v.layer.style.unityFontDefinition = FontDefinition.FromFont(Resources.Load<Font>("UI/Inter-SemiBold"));
            v.layer.style.display = DisplayStyle.None;

            v.frame = TycoonHud.Box("pm-frame", v.layer);
            v.frame.pickingMode = PickingMode.Ignore;
            v.stamp = TycoonHud.Box("pm-stamp", v.layer);
            v.stamp.Add(v.stampText = Hud.Text("", "pm-stamp-text"));
            v.hint = TycoonHud.Box("pm-hint", v.layer);
            v.hint.Add(v.keys = Hud.Text("", "pm-hint-text"));
            v.saved = TycoonHud.Box("pm-saved", v.layer);
            v.saved.Add(v.savedText = Hud.Text("", "pm-saved-text"));
            return v;
        }

        public void Show(Game g)
        {
            game = g;
            saved.RemoveFromClassList("show");
            savedUntil = 0;
            savedText.text = "";
            Refresh();
            layer.BringToFront();
            layer.style.display = DisplayStyle.Flex;
        }

        public void Hide()
        {
            if (layer != null) layer.style.display = DisplayStyle.None;
            if (saved != null) saved.RemoveFromClassList("show");
            savedUntil = 0;
        }

        void Refresh()
        {
            if (game == null) return;
            var venue = game.Venue;
            int tier = venue?.tier ?? 1;
            foreach (var (name, on) in new[] { ("venue-coffee", tier <= 1), ("venue-club", tier == 2), ("venue-casino", tier >= 3) })
            {
                layer.EnableInClassList(name, on);
                frame.EnableInClassList(name, on);
                stamp.EnableInClassList(name, on);
            }
            stampText.text = PhotoMode.StampText(venue?.Shown, game.Night);
            keys.text = $"{Keymap.Hint(KeyAct.FitHall)} Fit hall  ·  Enter Save PNG  ·  {Keymap.Hint(KeyAct.TurnLeft)}/{Keymap.Hint(KeyAct.TurnRight)} Turn  ·  Esc Exit";
        }

        void Update()
        {
            if (Game.I != game)
            {
                if (PhotoMode.On) PhotoMode.Exit();
                if (layer != null) layer.RemoveFromHierarchy();
                Destroy(gameObject);
                return;
            }
            if (game == null) { if (PhotoMode.On) PhotoMode.Exit(); return; }

            if (PhotoMode.On && (GameMode.FullScreen || PauseMenu.On || Narrator.Busy || game.Find<Events>()?.Card != null))
            {
                PhotoMode.Exit();
                return;
            }

            if (savedUntil > 0 && Time.unscaledTime >= savedUntil)
            {
                savedUntil = 0;
                saved.RemoveFromClassList("show");
            }

            var kb = DevMenu.Keys;
            if (kb == null) return;
            if (!PhotoMode.On)
            {
                if (!PauseMenu.On && !Narrator.Busy && TycoonHud.I != null && !TycoonHud.I.Blocks && !(Hud.I && Hud.I.Typing) && Keymap.Pressed(kb, KeyAct.Photo) && PhotoMode.CanOpen(game))
                    PhotoMode.Enter();
                return;
            }

            if (kb.escapeKey.wasPressedThisFrame || Keymap.Pressed(kb, KeyAct.Photo))
            {
                Sfx.Play("click");
                PhotoMode.Exit();
                return;
            }
            if (Keymap.Pressed(kb, KeyAct.FitHall))
            {
                IsoCamera.I?.Frame();
                Sfx.Play("click");
            }
            if (Keymap.Pressed(kb, KeyAct.TurnLeft)) IsoCamera.I?.Turn(-1);
            if (Keymap.Pressed(kb, KeyAct.TurnRight)) IsoCamera.I?.Turn(1);
            if (kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame)
            {
                string path = PressPhoto.SaveVenuePhoto(game.Venue?.Shown, game.Night, game.Venue?.tier ?? 1);
                Sfx.Play("click");
                ShowSaved(path);
            }
        }

        void ShowSaved(string path)
        {
            savedText.text = path != null ? "Saved PNG: " + Path.GetFileName(path) : "Could not save photo";
            saved.AddToClassList("show");
            savedUntil = Time.unscaledTime + 2.6f;
        }

        void OnDisable()
        {
            // Ekran kapansa da imleç görünmez kalmasın.
            if (PhotoMode.On) UnityEngine.Cursor.visible = true;
        }

        void OnDestroy()
        {
            if (PhotoMode.On) UnityEngine.Cursor.visible = true;
            if (layer != null) layer.RemoveFromHierarchy();
        }
    }
}

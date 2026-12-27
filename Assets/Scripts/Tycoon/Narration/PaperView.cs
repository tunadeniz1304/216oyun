using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace Casino.Tycoon
{
    /// Gazetenin ekranı: sabah her şeyden önce açılır, fotoğrafını da gece bu sınıf çeker. Kural yazmaz, yalnız Press'i gösterir.
    [DefaultExecutionOrder(62)] // salon ve arayüz tuşlarından sonra: gazeteyi kapatan tuş başka iş yapmasın
    public class PaperView : MonoBehaviour
    {
        public static PaperView I;

        /// Gecenin kaçıncı saniyesinde salonun fotoğrafı çekilir?
        public const float PhotoAt = Tuning.NightLength * .55f;

        Press press;
        Game game;
        TycoonHud hud;
        VisualElement layer, paper;
        int since; // açıldığı kare: raporu kapatan Enter gazeteyi de kapatmasın

        /// Gazete ekranda mı?
        public bool Open => paper != null;
        /// Gazete açılmak için sıra bekliyor mu?
        public bool Due => !Open && press.Fresh != null && game.Phase == Phase.Day;

        public static void Attach(TycoonHud hud, Press press, Game game)
        {
            var v = new GameObject("PaperView").AddComponent<PaperView>();
            v.hud = hud;
            v.press = press;
            v.game = game;
            v.layer = TycoonHud.Box("root", hud.GetComponent<UIDocument>().rootVisualElement);
            v.layer.styleSheets.Add(Resources.Load<StyleSheet>("UI/Hud"));
            v.layer.styleSheets.Add(Resources.Load<StyleSheet>("UI/Tycoon/Paper"));
            v.layer.style.unityFontDefinition = FontDefinition.FromFont(Resources.Load<Font>("UI/Inter-SemiBold"));
            game.PhaseChanged += v.PhaseChanged; // GameRunner'dan sonra bağlanır: arayüz sabaha geçmiş olur
            I = v;
        }

        void OnDestroy() { if (I == this) I = null; }

        void PhaseChanged()
        {
            if (Game.I != game) return;
            if (Open && game.Phase != Phase.Day) Hide(); // F1'den gece atlandı
            TryShow();
        }

        void Update()
        {
            if (Game.I != game) { layer.RemoveFromHierarchy(); Destroy(gameObject); return; }
            TryShow();
            Photograph();
            var kb = Keyboard.current;
            if (Open && Time.frameCount > since && kb != null && !PauseMenu.On && (kb.escapeKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame)) Close();
        }

        // ---------- fotoğraf ----------
        /// Salonun genel karesi, varsa soygunun ve kavganın kendisi. Açılışı ve baskını sahneleri çeker (Moments).
        void Photograph()
        {
            if (game.Phase != Phase.Night || game.Skipping || Narrator.Busy) return;
            if (game.Clock > PhotoAt && !PressPhoto.Has("")) PressPhoto.Take("", PressPhoto.BusiestTable(), 3.4f);
            foreach (var e in game.Find<Events>().Lives)
            {
                string story = e.what.Id switch { "4.3" => NewsTexts.Robbery, "1.2" => NewsTexts.Brawl, _ => null };
                if (story != null && e.left < e.what.Seconds - 2 && !PressPhoto.Has(story)) PressPhoto.Take(story, e.At, 2.4f);
            }
        }

        // ---------- gazete ----------
        /// Ara sahne, haciz penceresi ve açık olan her şey kapanınca.
        void TryShow()
        {
            if (!Due || hud.Blocks || VenueIntro.Playing || game.Find<Debt>()?.News == true || game.Find<Events>()?.Card != null) return;
            Show(press.Fresh);
        }

        void Show(Press.Page page)
        {
            BuildController.I.Cancel();
            BuildController.I.Select(null);
            since = Time.frameCount;
            layer.BringToFront();
            paper = TycoonHud.Box("np-dim", layer, true);
            var sheet = TycoonHud.Box("np", paper, true);
            sheet.Add(Hud.Text(NewsTexts.Masthead, "np-mast"));
            var rule = TycoonHud.Box("np-rule", sheet);
            rule.Add(Hud.Text("Morning edition", "np-small"));
            rule.Add(Hud.Text("No. " + page.morning, "np-small"));
            rule.Add(Hud.Text("25 cents", "np-small"));
            sheet.Add(Hud.Text(page.head, "np-head"));
            var photo = TycoonHud.Box("np-photo", sheet);
            photo.style.backgroundImage = PressPhoto.Shown;
            TycoonHud.Box("np-dots", photo); // baskı noktaları
            sheet.Add(Hud.Text(page.text, "np-text"));
            if (press.Tonight is { } tonight)
            {
                var corner = TycoonHud.Box("np-tonight", sheet);
                corner.Add(Hud.Text("TONIGHT", "np-tonight-name"));
                corner.Add(Hud.Text(tonight.text, "np-tonight-text"));
            }
            sheet.Add(Hud.Btn(null, "Continue", Close, null, "np-next"));
            sheet.schedule.Execute(() => sheet.AddToClassList("show")).StartingIn(30);
            Sfx.Play("paper");
        }

        /// Oyuncu okudu.
        public void Close()
        {
            if (!Open) return;
            Hide();
            press.Read();
        }

        void Hide()
        {
            paper.RemoveFromHierarchy();
            paper = null;
        }
    }
}

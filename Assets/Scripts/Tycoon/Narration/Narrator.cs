namespace Casino.Tycoon
{
    /// Anlatım ekranları (ara sahne ve gazete) sürüyor mu? Öteki ekranlar yalnız buraya sorar.
    public static class Narrator
    {
        /// Ekranda ara sahne ya da gazete var: salon, düğmeler ve tuşlar beklesin.
        public static bool Busy => ScenePlaying || PaperView.I && PaperView.I.Open || RaidMoment.On || WhaleLuckyMoment.On;
        public static bool ScenePlaying => SceneStage.I && SceneStage.I.Playing || TableLook.On;
        /// Ara sahne sırada ya da oynuyor: aynı şeyi anlatan pencere sahneden sonra açılsın.
        public static bool SceneDue => ScenePlaying || Game.I?.Find<Moments>()?.Due == true;
        /// Sabah kartı açılmadan önce bitmesi gerekenler: ara sahne, haciz penceresi, gazete.
        public static bool Due => Busy || SceneDue || PaperView.I && PaperView.I.Due || Game.I?.Find<Debt>()?.News == true;
    }
}

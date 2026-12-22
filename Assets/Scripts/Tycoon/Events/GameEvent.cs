namespace Casino.Tycoon
{
    /// Kartta seçilen işin sonucu.
    public enum Outcome
    {
        /// Sonuç yazısı gösterilir.
        Done,
        /// Tutmadı yazısı gösterilir.
        Failed,
        /// Tutmadı yazısı gösterilir, kalan seçenekler yeniden sorulur (5.4).
        Again,
        /// Yazı gösterilmez, sonucu günler sonra belli olur (6.6, 8.4).
        Later
    }

    /// Bir olay. Her olay CardEvent ya da InstantEvent'ten türeyen küçük bir sınıftır; Events onu kendiliğinden bulur.
    public abstract class GameEvent
    {
        internal Events owner;
        public Game G => owner.G;

        /// docs/OLAYLAR.md'deki numara, örn. "3.1". Yazıları EventTexts'te.
        public abstract string Id { get; }
        public EventText Text => EventTexts.Get(Id);

        public virtual int MinTier => 1;
        /// Rastgele olarak tekrar gelmeden önce geçecek gece.
        public virtual int Cooldown => 4;

        /// Rastgele gelmesinin şartı: oda, borç, sadakat...
        public virtual bool CanHappen() => true;
        /// Kişisini ya da yerini seçer. false: şu an olamaz. Elle çağırmada da sorulur.
        public virtual bool Prepare() => true;

        public virtual void Mods(ModSheet m) { }
        public virtual void NightEnd(NightReport report) { }
    }

    /// Oyunu durdurup seçenek soran olay.
    public abstract class CardEvent : GameEvent
    {
        public virtual float Weight => 1;
        /// true: gündüz, kapılar açılmadan sorulur (o geceki müşteriyi etkileyenler).
        public virtual bool Morning => false;

        /// {name}, {rival}, {cost} yerlerini doldurur.
        public virtual string Fill(string text) => text;
        /// Seçeneğin bedeli. Düğmede yazar, altyapı kasadan düşer.
        public virtual int Cost(string key) => 0;
        /// Seçenek neden kapalı? null: açık. "": EventTexts'teki "needs" yazısı gösterilir.
        public virtual string WhyNot(string key) => null;
        public virtual string SpeakerName => EventTexts.Name(Text.speaker);

        public abstract Outcome Choose(string key);
    }
}

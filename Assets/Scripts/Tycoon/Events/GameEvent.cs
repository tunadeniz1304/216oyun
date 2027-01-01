using System.Collections.Generic;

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
        public virtual EventText Text => EventTexts.Get(Id);

        public virtual int MinTier => 1;
        /// Rastgele olarak tekrar gelmeden önce geçecek gece; her gelişinde uzar (Events.Rested).
        public virtual int Cooldown => 4;

        /// Rastgele gelmesinin şartı: oda, borç, sadakat...
        public virtual bool CanHappen() => true;
        /// Kişisini ya da yerini seçer. false: şu an olamaz. Elle çağırmada da sorulur.
        public virtual bool Prepare() => true;

        public virtual void Mods(ModSheet m) { }
        public virtual void NightEnd(NightReport report) { }
    }

    public enum Urgency { Normal, Urgent }

    /// Oyunu durdurup seçenek soran olay.
    public abstract class CardEvent : GameEvent
    {
        public virtual Urgency Urgency => Urgency.Normal;
        public virtual string Default => null;
        // Peşin bedel Cost'ta. Başarısızlıkta kasanın net değişimi FailEffects'te.
        protected static readonly StatChange[] None = System.Array.Empty<StatChange>();
        protected static StatChange Change(Stat stat, float amount) =>
            new() { stat = stat, amount = (int)System.Math.Round(amount, System.MidpointRounding.AwayFromZero) };
        protected static StatChange Loyalty(Worker w, int amount) =>
            new() { stat = (Stat)(-1), label = $"{w?.name ?? "Bouncer"} loyalty", amount = amount };
        public virtual StatChange[] Effects(string key) => None;
        public virtual StatChange[] FailEffects(string key) => None;
        public virtual float? Chance(string key) => null;
        public virtual string Note(string key) => null;
        public virtual string FailNote(string key) => null;

        protected bool GuestsToday => G.Phase == Phase.Night && G.Find<NightShift>()?.Sim?.Guests.Count > 0;
        protected bool PlayedLastNight => G.Report is { } r && r.night >= G.Venue.moved &&
            r.lines.Exists(l => !l.day && l.stat == Stat.Cash && System.Array.Exists(HouseEdge.Games, game => game.name == l.why));

        // Plan kendi zarını kurar. Gerçek çarpanları, açık masaları ve koltuk sınırını iki kez aynı yoldan hesapla.
        protected const string FullAnyway = "Your room is full either way";
        protected string Forecast<T>(ref T field, T without, T withOption, float factor)
        {
            if (G.Phase != Phase.Day || G.Find<NightShift>() is not { } shift)
                return (factor >= 1 ? "+" : "-") + Odds(System.Math.Abs(factor - 1)) + " guests tonight";
            var (before, after) = shift.Compare(ref field, without, withOption);
            return before.guests == after.guests ? FullAnyway : $"About {after.guests} guests tonight instead of {before.guests}";
        }

        public virtual float Weight => 1;
        /// Gündüz, bu gecenin kart yuvaları ayrılırken sorulur: kart bu gece gelebilir mi?
        /// Şartı gecenin o anına bakan kart (salonda müşteri, boş koltuk) burada gündüzden belli olanı söyler; yoksa kendi yuvasını hiç açamaz (#1365).
        public virtual bool MayHappen() => CanHappen();
        /// true: gündüz, kapılar açılmadan sorulur (o geceki müşteriyi etkileyenler).
        public virtual bool Morning => false;

        /// true: konuşan karşımızda değil, telefonda (PhoneView).
        public virtual bool Phone => false;

        /// Kart ekrana gelince bir kere çağrılır. Etkisi olan iş Prepare'e değil buraya: Prepare iki kere sorulabilir.
        public virtual void Shown() { }
        /// Kartın ilk cümlesi. times: daha önce kaç kez geldi.
        public virtual string Intro(int times) => Text.Intro(times);
        /// {name}, {rival}, {cost} yerlerini doldurur.
        public virtual string Fill(string text) => text;
        /// Seçeneğin bedeli. Düğmede yazar, altyapı kasadan düşer.
        public virtual int Cost(string key) => 0;
        /// Kişi soran seçenekte seçilen kişinin bedeli. Yazılmazsa hepsininki aynıdır.
        public virtual int CostFor(string key, string who) => Cost(key);
        /// true: seçenek kartta hiç yazmaz.
        public virtual bool Hidden(string key) => false;
        /// Seçenek neden kapalı? null: açık. "": EventTexts'teki "needs" yazısı gösterilir.
        public virtual string WhyNot(string key) => null;
        /// true: parası yetmese de seçilir, kasa eksiye düşer. Kaçışı olmayan borç için: vergi cezası, kızdırılan çete.
        public virtual bool OnCredit(string key) => false;
        /// Yüzdeyi tam sayı göster.
        protected static string Odds(float chance) => UnityEngine.Mathf.RoundToInt(chance * 100) + "%";
        /// Bu seçenek önce bir kişi sorar: anahtar ve düğme yazısı. null: sormaz. Bedel kişi seçilince ödenir,
        /// Choose kişinin anahtarıyla çağrılır, sonuç yazısı soran seçeneğinkidir.
        public virtual List<(string key, string label)> Ask(string key) => null;
        /// Personelin ağzından konuşan kart, çalışan yoksa gelmez. Cevapsız kalamayanı (6.4: kazananın parası) Necmi söyler.
        public bool Unspoken => Text.speaker == Speaker.Staff && G.Find<Staff>() is { All: { Count: 0 } };
        Speaker Voice => Unspoken ? Speaker.Necmi : Text.speaker;
        public virtual string SpeakerName => EventTexts.Name(Voice);
        public virtual Look MakeFace() => EventFaces.Of(Voice);

        public abstract Outcome Choose(string key);
    }

    /// Gece salonda ikonla duran, süresi dolmadan bakılması gereken olay.
    public abstract class InstantEvent : GameEvent
    {
        static readonly Role[] none = new Role[0];

        public abstract Ico Icon { get; }
        /// Kişisi ya da eşyası olmayan olayda ikonun yerden yüksekliği; orada insan duruyorsa yükselt.
        public virtual float IconHeight => .6f;
        /// Bu süre bakılmazsa kaçar.
        public virtual float Seconds => 20;
        /// Gece başına gelme ihtimali (0-1). 0: yalnız başka bir sistem başlatır.
        public virtual float Chance => 0;
        /// true: personel yorulunca daha sık olur (Fatigue).
        public virtual bool Tiring => false;

        /// Bu işi yapabilecek personel, sırayla denenir.
        public virtual Role[] Helpers => none;
        /// Görevi bu olan roller: boştaysa biri simge çıkmadan kendisi halleder (#435).
        public virtual Role[] Duty => none;
        /// Uygun personel tıklanmadan kendisi gider.
        public virtual bool Alone => true;
        /// false: yalnız bilgi veren ikon. Tıklamak bir şey yapmaz, salondaki tıklama olaya sayılmaz.
        public virtual bool CanAttend => true;
        public virtual Act Work => Act.Idle;
        public virtual float WorkSeconds => 2;
        /// Görevlinin gideceği yer.
        public virtual UnityEngine.Vector3 Meet(Live e) => e.At;
        /// Tıklayınca ödenir; personel kendisi yaparsa bedel yoktur.
        public virtual int Cost(Live e) => 0;
        /// İkonun ipucu. Bedeli olan olay onu da yazar (Live.Told).
        public virtual string Hint(Live e) => Text.hint;

        /// Bakılmazsa aynı yerde başlayan anlık olay ("1.2") ya da açılan kart ("1.3").
        public virtual string GrowsInto => null;

        /// e.agent, e.item ya da e.spot'u doldurur; false: yer yok. Büyüyerek geldiyse zaten doludur.
        public virtual bool Place(Live e) => true;
        /// Her karede sorulur; zarla değil şartla gelen olay kendini buradan başlatır.
        public virtual void Watch() { }
        /// true: olayın sebebi kalmadı, ceza da ödül de olmadan sessizce kalkar.
        public virtual bool Over(Live e) => false;
        public virtual void Solved(Live e) { }
        /// Çözülünce ekranda çıkan söz.
        public virtual string SolvedText(Live e) => Text.solved;
        public virtual void Missed(Live e) { }
    }
}

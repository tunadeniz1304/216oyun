using UnityEngine;
using UnityEngine.UIElements;

namespace Casino.Tycoon
{
    /// Bütün oyun sistemlerinin temeli. Bu sınıftan türeyen her sınıfı oyun kendiliğinden bulur;
    /// Game.cs dosyasına satır eklemek gerekmez. Örnek: docs/TEMEL.md
    public abstract class GameSystem
    {
        /// İçinde bulunulan oyun.
        public Game G { get; internal set; }

        /// Kayıt dosyasındaki ad. Oyuna girdikten sonra değiştirme, eski kayıtlar bulamaz.
        public virtual string Id => GetType().Name;
        /// Küçük olan önce çalışır.
        public virtual int Order => 0;

        // ---------- akış ----------
        /// Yeni oyun başladı ya da bu sistem kayıtta hiç yok.
        public virtual void NewGame() { }
        /// Kayıt açıldı, Data dolu.
        public virtual void Loaded() { }
        /// Mekândan çıkılıyor, G.Venue hâlâ o. Orada kalması gerekeni old'a ya da kendi kaydına yaz (docs/TEMEL.md "Mekân değiştirme").
        public virtual void MovingOut(VenueData old) { }
        /// Yeni bir mekâna girildi (G.Venue).
        public virtual void MovedIn() { }
        /// Sabah. Her gün bir kere.
        public virtual void DayStart() { }
        /// Kapılar açıldı.
        public virtual void NightStart() { }
        /// Gece boyunca her kare. Duraklatınca çağrılmaz, hızlandırınca dt büyür.
        public virtual void Tick(float dt) { }
        /// Gece bitti, rapor açılmadan önce. Kira, maaş, ısı gibi gece sonu hesapları burada.
        public virtual void NightEnd(NightReport report) { }
        /// Bütün sistemlerin NightEnd'i bitti: gecenin gelirleri ve giderleri yazıldı, kasa belli. Yalnız kasanın son hâline bakan işler için (#687).
        public virtual void NightDone(NightReport report) { }

        // ---------- sorular ----------
        /// Ortak değerlere katkı: m.Add(Mod.Comfort, 5, "Cleaner").
        public virtual void Mods(ModSheet m) { }
        /// Gece açılamıyorsa nedeni, açılabiliyorsa null.
        public virtual string WhyClosed() => null;
        /// Gece açılabilir ama oyuncuya bir kere sorulacaksa nedeni, yoksa null.
        public virtual string AskFirst() => null;
        /// Eşyanın fiyatı. Karışmıyorsan null.
        public virtual float? PriceOf(ItemData d) => null;
        /// Eşyanın açıldığı mekân (1, 2, 3). 0: dükkânda yok. Karışmıyorsan null.
        public virtual int? TierOf(ItemDef d) => null;
        /// Şu an salonda kaç müşteri olmalı? Karışmıyorsan null.
        public virtual int? Guests() => null;
        /// Eşya bu gece neden çalışmıyor? "No dealer", "Broken", "No power". Çalışıyorsa ya da karışmıyorsan null.
        public virtual string OutOfUse(ItemData d) => null;
        /// Masadaki krupiyenin yeteneği (1-5). Karışmıyorsan null.
        public virtual int? DealerSkill(ItemData d) => null;

        // ---------- ekran ----------
        /// Oyun açılırken bir kere: panellerini kur (hud.Panel).
        public virtual void BuildUI(TycoonHud hud) { }
        /// Harita, rapor ya da son ekranını sen çiziyorsan page'i doldur ve true döndür.
        public virtual bool DrawPage(Phase phase, VisualElement page) => false;
        /// Taşınma ekranına, ödeme düğmesinin üstüne satır ekle: eski mekânın müdürü (#333) gibi. to: gidilen mekân, G.Venue hâlâ eskisi.
        public virtual void MovePanel(VenueDef to, VisualElement panel) { }
        /// Seçili eşyanın sağdaki paneline satır ekle.
        public virtual void ItemPanel(ItemData d, VisualElement panel) { }
        /// F1 menüsüne deneme düğmeleri: m.Button("Raid now", StartRaid).
        public virtual void Dev(DevMenu m) { }

        // ---------- salondan gelenler ----------
        /// Bir müşteri masada ya da makinede bir el oynadı.
        public virtual void Played(Agent guest, PlacedItem item) { }
        /// Gece bir insana ya da oyun masasına tıklandı. İşi aldıysan true.
        public virtual bool Clicked(Agent a) => false;
        public virtual bool Clicked(PlacedItem item) => false;

        // ---------- kayıt ----------
        internal virtual string SaveJson() => null;
        internal virtual void LoadJson(string json) { }
        internal virtual void ResetData() { }
    }

    /// Kaydedilecek verisi olan sistem. T: [Serializable] bir sınıf. Sözlük (Dictionary) kaydedilmez, liste kullan.
    public abstract class GameSystem<T> : GameSystem where T : class, new()
    {
        public T Data { get; private set; } = new();
        internal override string SaveJson() => JsonUtility.ToJson(Data);
        internal override void LoadJson(string json) => Data = JsonUtility.FromJson<T>(json) ?? new T();
        internal override void ResetData() => Data = new T();
    }
}

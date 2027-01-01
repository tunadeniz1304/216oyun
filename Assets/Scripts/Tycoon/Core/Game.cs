using System;
using System.Collections.Generic;
using UnityEngine;

namespace Casino.Tycoon
{
    /// House Edge'in kendisi: akış, göstergeler, ortak değerler ve kayıt.
    /// Ekranla ilgisi yoktur, bu yüzden testte de çalışır. Yeni özellik buraya değil, bir GameSystem dosyasına yazılır.
    public class Game
    {
        /// Açık olan oyun. Ana menüde ve eski modlarda null.
        public static Game I { get; private set; }

        public readonly List<GameSystem> Systems; public CoreData Core { get; private set; } = new();
        public Phase Phase { get; private set; } public float Clock { get; private set; }
        /// DevMenu geceyi atlarken true. Kart açma, ses çalma gibi işler bu sırada yapılmaz.
        public bool Skipping { get; private set; }
        /// Işıklar kapalıysa salondaki herkes susar. Her gece açık başlar.
        public bool LightsOff;
        /// Bu gece kapılar erken kapandı (Tuning.EarlyUntil öncesi): ısısı farklı hesaplanır.
        public bool ClosedEarly { get; private set; }

        public event Action PhaseChanged; public event Action<Stat, float, string> Changed;
        /// Ekran varsa müşterilerin çıkmasını bekletir. Kayıt da dışarıdan bağlanır.
        public Func<bool> RoomEmpty; public Action<SaveFile> OnSave;
        /// Kayıt yazma sonucunu döndürür (null: başarılı, dolu: hata metni). Bağlıysa OnSave yerine bu çalışır.
        public Func<SaveFile, string> OnSaveCheck;
        /// Son kayıt denemesinin hatası. Başarılıysa null.
        public string LastSaveError { get; private set; }
        /// Yeni mekânın ilk sabahı, OnSave'den hemen sonra. Kaybeden oyuncu buraya dönebilir (Saves.SecondChance).
        public Action<SaveFile> OnMovedIn;

        readonly List<SystemSave> unknown = new(); readonly Dictionary<Type, GameSystem> byType = new(); bool collecting;

        // ---------- açma ve kapama ----------
        public static Game Open(params GameSystem[] systems) => Open((IEnumerable<GameSystem>)systems);
        public static Game Open(IEnumerable<GameSystem> systems) { Close(); return I = new Game(systems); }
        public static void Close() { BossTributeScene.ForceClose(); I = null; }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Reset() => Close();

        Game(IEnumerable<GameSystem> systems)
        {
            Systems = new List<GameSystem>(systems); var order = new Dictionary<GameSystem, int>(); for (int i = 0; i < Systems.Count; i++) order[Systems[i]] = i;
            Systems.Sort((a, b) => a.Order != b.Order ? a.Order.CompareTo(b.Order) : order[a].CompareTo(order[b])); foreach (var s in Systems) { s.G = this; byType[s.GetType()] = s; }
        }

        /// Projedeki bütün sistemler, ada göre sıralı.
        public static List<GameSystem> FindSystems()
        {
            var all = new List<GameSystem>(); var types = new List<Type>(typeof(Game).Assembly.GetTypes()); types.Sort((a, b) => string.CompareOrdinal(a.FullName, b.FullName));
            foreach (var t in types) if (!t.IsAbstract && t.IsSubclassOf(typeof(GameSystem))) all.Add((GameSystem)Activator.CreateInstance(t)); return all;
        }

        /// Başka bir sisteme ulaşmak için: Game.I.Find<Staff>()
        public T Find<T>() where T : GameSystem
        {
            if (byType.TryGetValue(typeof(T), out var hit)) return (T)hit;
            foreach (var s in Systems) if (s is T t) { byType[typeof(T)] = t; return t; }
            return null;
        }

        // ---------- akış ----------
        public int Night => Core.night;
        /// Şu anki mekân. İlk mekân alınana kadar null.
        public VenueData Venue => Core.venue != null && Core.venue.tier > 0 ? Core.venue : null;
        /// Gemi gecesinde (#844) kapalı duran asıl mekân: Venue o sırada gemidir. Kayda hiç gemi yazılmaz.
        VenueData ashore;
        public bool OnBoat => ashore != null;
        /// Gemi gecesinde bile asıl mekân.
        public VenueData Home => ashore ?? Venue;
        void Board() { if (Venue == null || Find<BoatNight>() is not { Chosen: true } boat) return; ashore = Core.venue; Core.venue = boat.Board(ashore); }
        void Land() { if (ashore == null) return; Core.venue = ashore; ashore = null; Find<BoatNight>()?.Land(); }
        /// Son gecenin raporu. İlk gece bitene kadar null.
        public NightReport Report => Core.report != null && Core.report.night > 0 ? Core.report : null;
        /// Raporun altındaki çizgide kaç gece görünür?
        public const int WeekNights = 7;
        /// Oyunun neden bittiği. NightsDone ise oyuncu devam edebilir.
        public string Ending => string.IsNullOrEmpty(Core.ending) ? null : Core.ending;
        public const string NightsDone = "nights";

        public void NewGame(Level level = Level.Harbor) => NewGame(Environment.TickCount & 0x7fffffff, level);
        /// Aynı tohum, aynı seçimlerle hep aynı oyunu verir (denge botu, #343).
        public void NewGame(int seed, Level level = Level.Harbor)
        {
            Core = new CoreData { seed = seed, difficulty = level, stats = new[] { Tuning.StartCash, Tuning.StartReputation, Tuning.StartHeat, Tuning.StartSatisfaction, Tuning.StartTrust } };
            Core.today = NewPage(1); unknown.Clear(); foreach (var s in Systems) { s.ResetData(); s.NewGame(); } Go(Phase.Map); Save();
        }

        /// Haritadan mekân alır ve içine girer. Para yetmezse hiçbir şey değişmez.
        public bool MoveIn(VenueData venue, int price)
        {
            if (Phase != Phase.Map || price > Cash) return false; if (Venue is { } old) Leave(old);
            venue.moved = Night; Core.venue = venue; Add(Stat.Cash, -price, venue.name); foreach (var s in Systems) s.MovedIn(); EnterDay(false); if (Phase == Phase.Day) { var f = ToSave(); SaveNow(f); OnMovedIn?.Invoke(f); } return true;
        }

        /// Eski mekân olduğu gibi saklanır. Ona bağlı durumunu ayırmak isteyen sistem MovingOut içinde yapar.
        void Leave(VenueData old)
        {
            foreach (var s in Systems) s.MovingOut(old); old.left = Night; if (Report is { } r && r.night >= old.moved) old.last = r; Core.past.Add(old);
        }

        public void OpenMap() { if (Phase == Phase.Day) Go(Phase.Map); }
        public void CloseMap() { if (Phase == Phase.Map && Venue != null) Go(Phase.Day); }

        void EnterDay(bool save = true)
        {
            bool morning = Core.startedDay != Core.night; if (morning) { Core.startedDay = Core.night; foreach (var s in Systems) s.DayStart(); if (Ending != null) return; } Go(Phase.Day); if (save) Save();
        }

        /// Gece neden açılamıyor? Açılabiliyorsa null.
        public string WhyClosed() { foreach (var s in Systems) if (s.WhyClosed() is { } why) return why; return null; }

        
        /// Kapıları açmadan önce sorulacak şey: "No game tables yet". Yoksa null.
        public string AskFirst() { foreach (var s in Systems) if (s.AskFirst() is { } why) return why; return null; }
        string asked;
        /// Soru soruldu, ikinci basış bekleniyor. Sorulan şey düzelince unutulur.
        public bool Asked { get { if (asked != null && asked != AskFirst()) asked = null; return asked != null; } }
        /// "Open the doors" düğmesi: sorulacak bir şey varsa ilk basış sorar, ikincisi açar.
        public bool PressOpen() { if (Phase == Phase.Day && !Asked && WhyClosed() == null && AskFirst() is { } why) { asked = why; return false; } return OpenNight(); }

        public bool OpenNight() { if (Phase != Phase.Day || WhyClosed() != null) return false; StartNight(); return true; }
        void StartNight()
        {
            Save();
            eveningFile = null;
            eveningDirty = false;
            evening = (OnSave == null && OnSaveCheck == null) ? null : JsonUtility.ToJson(ToSave());
            Clock = 0; LightsOff = ClosedEarly = false; Board(); Go(Phase.Night); foreach (var s in Systems) { s.NightStart(); if (Phase != Phase.Night) return; }
        }

        /// Her kare çağrılır. dt = 0 ise oyun duraklatılmıştır.
        public void Tick(float dt)
        {
            if (dt <= 0) return;
            if (Phase == Phase.Night)
            {
                Clock += dt; foreach (var s in Systems) { s.Tick(dt); if (Phase != Phase.Night) return; }
                if (Clock >= Tuning.NightLength) CloseEarly();
            }
            else if (Phase == Phase.Closing) { Clock += dt; if (RoomEmpty == null || RoomEmpty() || Clock > Tuning.NightLength + Tuning.ClosingLimit) EndNight(); }
        }

        /// Kapıları şimdi kapatır: müşteriler çıkar, gece sonu işler her zamanki gibi bir kere yapılır (5.3). Olağan kapanış da buradan geçer.
        public void CloseEarly()
        {
            if (Phase != Phase.Night) return; ClosedEarly = Clock < Tuning.EarlyUntil;
            Clock = Math.Max(Clock, Tuning.NightLength); LightsOff = false; if (RoomEmpty == null || Skipping) EndNight(); else Go(Phase.Closing);
        }

        void EndNight()
        {
            if (Phase == Phase.Night) Go(Phase.Closing); var r = Core.today; foreach (var s in Systems) { s.NightEnd(r); if (Phase == Phase.Over) return; }
            foreach (var s in Systems) { s.NightDone(r); if (Phase == Phase.Over) return; }
            int profit = r.Profit; var c = Core.career; c.profit += profit; if (c.bestNightNo == 0 || profit > c.bestNight) { c.bestNight = profit; c.bestNightNo = Night; }
            Core.week.Add(profit); if (Core.week.Count > WeekNights) Core.week.RemoveAt(0);
            r.end = (float[])Core.stats.Clone(); Core.report = r; Core.today = NewPage(Night + 1); Land(); Go(Phase.Report); Save();
        }
        NightReport NewPage(int night) => new() { night = night, start = (float[])Core.stats.Clone() };

        /// Raporu kapatır, sabaha geçer. 60. gecede önce bekleyen haciz çözülür (#669).
        public void NextDay()
        {
            if (Phase != Phase.Report) return;
            if (FinalNight)
            {
                if (Find<Debt>() is { } debt && debt.ResolveSeizure() && Ending != null) return;
                Find<Memories>()?.LastCallDone();
                GameOver(NightsDone);
                return;
            }
            NextMorning();
        }
        void NextMorning() { Core.night++; EnterDay(); }

        /// 60. geceden sonra sınırsız devam.
        public void KeepPlaying() { if (Phase != Phase.Over || Ending != NightsDone) return; Core.ending = null; Core.endless = true; Core.phase = null; NextMorning(); }
        /// Veda gecesi (#942): bir kez, aynı kurallarla bir akşam daha. Raporundan sonra kariyer sayfası yeniden açılır.
        public void LastCall()
        {
            if (Find<CareerBook>() is not { CanLastCall: true } book) return;
            book.Data.lastCall = Night + 1; Core.ending = null; Core.phase = null; NextMorning();
        }
        /// Kaç gece kaldığı artık yazılmaz: sınırsız oyun ya da veda gecesi.
        /// Arkası gelmeyecek gece: 60. gece ya da veda gecesi. Borçlar bu gece kapanır (#1159).
        public bool FinalNight => Night >= Tuning.Nights && !Core.endless;
        public bool PastTheEnd => Core.endless || Night > Tuning.Nights;
        /// Oyunu bitirir. why: "raid", "debt" gibi kısa bir anahtar; son ekranı bunu okur.
        public void GameOver(string why) { if (Phase == Phase.Over) return; Land(); Core.ending = why; Go(Phase.Over); Save(); }

        /// Geceyi hızla oynatıp raporu açar. Yalnız denemek için. false: bir sistem geceyi durdurdu, oyuncunun cevabı bekleniyor.
        public bool SkipNight() { Skipping = true; try { if (Phase == Phase.Day) StartNight(); while (Skipping && Phase is Phase.Night or Phase.Closing) Tick(.1f); } finally { Skipping = false; } return Phase is not (Phase.Night or Phase.Closing); }
        /// Hızlı geçilen gece olduğu yerde gerçek hızına döner: atlanamayacak bir şey oldu (baskın).
        public void StopSkipping() => Skipping = false;

        void Go(Phase p) { Phase = p; asked = null; PhaseChanged?.Invoke(); }

        /// Oyunun saati, gün başından dakika: gece 21:00'den kapanışa (Tuning.MinutesOpen) onar onar, gündüz 21:00 (duvar saatinde dokuz). Duvar saati de bunu gösterir.
        public int Minutes => Tuning.Opens + (Phase == Phase.Day ? 0 : (int)(Tuning.MinutesOpen(Venue?.tier ?? 1) / 10 * Mathf.Clamp01(Clock / Tuning.NightLength)) * 10);
        public static string Hour(int minutes) => $"{minutes / 60 % 24:00}:{minutes % 60:00}";
        /// Şafak ne kadar söktü, 0-1. Erken kapanan gecede ve ilk mekânda sökmez.
        public float Dawn => (Venue?.tier ?? 1) < 2 || ClosedEarly || Phase is not (Phase.Night or Phase.Closing or Phase.Report) ? 0 : Mathf.InverseLerp(Tuning.NightLength - Tuning.DawnSeconds, Tuning.NightLength, Clock);
        public string ClockText => Hour(Minutes);

        // ---------- göstergeler ----------
        public int Cash => Mathf.RoundToInt(Core.stats[0]);
        public float Get(Stat s) => Core.stats[(int)s];
        public TrustLevel Trust => Get(Stat.Trust) < Tuning.TrustLow ? TrustLevel.Low : Get(Stat.Trust) < Tuning.TrustHigh ? TrustLevel.Medium : TrustLevel.High;

        /// Göstergeleri değiştirmenin tek yolu. why rapora yazılır, kısa ve İngilizce olsun: "Bribe", "Rent".
        /// Para tam dolara yuvarlanır ve eksiye düşebilir; diğerleri 0-100 arasında kalır.
        public void Add(Stat s, float amount, string why)
        {
            if (float.IsNaN(amount) || float.IsInfinity(amount)) { Debug.LogError($"{s} için bozuk sayı geldi: {why}"); return; }
            float old = Get(s), now = s == Stat.Cash ? old + Mathf.Round(amount) : Mathf.Clamp(old + amount, 0, 100), diff = now - old; if (diff == 0) return;
            Core.stats[(int)s] = now; Core.today.Write(s, diff, why, Phase is not (Phase.Night or Phase.Closing)); Changed?.Invoke(s, diff, why);
        }
        public void Set(Stat s, float value, string why) => Add(s, value - Get(s), why);

        /// Oyun boyu sayaç: Game.I.Count("fights"). Kariyer özeti ve hedefler okur.
        public void Count(string key, int n = 1) { var c = Core.career.counters.Find(x => x.key == key); if (c == null) Core.career.counters.Add(c = new Counter { key = key }); c.n += n; }
        public int CountOf(string key) => Core.career.counters.Find(x => x.key == key)?.n ?? 0;

        // ---------- ortak değerler ----------
        ModSheet Sheet()
        {
            if (collecting) throw new InvalidOperationException("Mods() içinde Game.Value sorulamaz: değerler birbirini beklerdi.");
            collecting = true; try { var m = new ModSheet(); foreach (var s in Systems) s.Mods(m); return m; } finally { collecting = false; }
        }
        public float Value(Mod mod) => Sheet().Total(mod);
        /// Değer, toplamına more eklenseydi ne olurdu? Alınmamış bir şeyin getirisini önceden yazmak için.
        public float ValueWith(Mod mod, float more) { var m = Sheet(); m.Add(mod, more, ""); return m.Total(mod); }
        /// Değerin nereden geldiği, panelde göstermek için.
        public List<ModLine> Explain(Mod mod) => Sheet().lines.FindAll(l => l.mod == mod);

        /// Fiyatı ilk cevap veren sistem belirler, kimse vermezse eski tablo geçerlidir.
        public float? PriceOf(ItemData d) { foreach (var s in Systems) if (s.PriceOf(d) is { } p) return p; return null; }
        public int TierOf(ItemDef d) { foreach (var s in Systems) if (s.TierOf(d) is { } t) return t; return 1; }
        public int? Guests() { foreach (var s in Systems) if (s.Guests() is { } n) return n; return null; }
        GameSystem[] outOfUseSystems;
        public string OutOfUse(ItemData d)
        {
            if (outOfUseSystems == null)
            {
                var list = new List<GameSystem>();
                foreach (var s in Systems)
                    if (s.GetType().GetMethod(nameof(GameSystem.OutOfUse), new[] { typeof(ItemData) })?.DeclaringType != typeof(GameSystem))
                        list.Add(s);
                outOfUseSystems = list.ToArray();
            }
            foreach (var s in outOfUseSystems) if (s.OutOfUse(d) is { } why) return why;
            return null;
        }
        public int? DealerSkill(ItemData d) { foreach (var s in Systems) if (s.DealerSkill(d) is { } n) return n; return null; }

        /// Bu geceye özel zar. Aynı kayıt, aynı gece ve aynı ad hep aynı sonucu verir; bir kere al ve elinde tut.
        public System.Random Dice(string name) => Dice(name, Night);
        /// Başka bir gecenin zarı: o gece çıkanı yeniden verir.
        public System.Random Dice(string name, int night) { uint h = 2166136261; foreach (char c in $"{Core.seed}/{night}/{name}") h = (h ^ c) * 16777619; return new System.Random((int)(h & 0x7fffffff)); }

        // ---------- kayıt ----------
        /// Gece sürerken kayıt alınmaz: oyunu gece kapatan, o akşamdan sürer. Yazma başarısızsa false.
        public bool Save() { if (Phase is Phase.Night or Phase.Closing) return true; return SaveNow(ToSave()); }
        bool SaveNow(SaveFile f)
        {
            if (OnSaveCheck != null) { LastSaveError = OnSaveCheck(f); return LastSaveError == null; }
            OnSave?.Invoke(f); LastSaveError = null; return true;
        }

        /// Kapılar açılırken alınan kaydın metni. Kayıt bağlı değilse null.
        string evening;
        SaveFile eveningFile;
        bool eveningDirty;
        /// Bu gecenin başındaki kayıt. Gece bırakılınca oyun buraya döner (#1155).
        public SaveFile Evening
        {
            get
            {
                if (evening == null || Phase is not (Phase.Night or Phase.Closing)) return null;
                if (eveningDirty && eveningFile != null) { evening = JsonUtility.ToJson(eveningFile); eveningDirty = false; }
                return JsonUtility.FromJson<SaveFile>(evening);
            }
        }
        /// Gece sürerken akşamın kaydında yalnız bu sistemin verisini değiştirir: oyun yine o akşamdan sürer ama gece verilen cevap unutulmaz (#544).
        internal bool AmendEvening(string id, Func<string, string> edit)
        {
            if (evening == null || Phase is not (Phase.Night or Phase.Closing)) return true;
            eveningFile ??= JsonUtility.FromJson<SaveFile>(evening);
            var s = eveningFile.systems.Find(x => x.id == id); if (s == null) return true;
            s.json = edit(s.json); eveningDirty = true; return SaveNow(eveningFile);
        }

        public SaveFile ToSave()
        {
            Core.phase = Phase.ToString(); var f = new SaveFile { version = Saves.Version, core = Core }; foreach (var s in Systems) if (s.SaveJson() is { } j) f.systems.Add(new SystemSave { id = s.Id, json = j });
            f.systems.AddRange(unknown); return f;
        }

        public void Load(SaveFile f)
        {
            ashore = null; Core = f.core; if (Core.week.Count == 0 && Report is { } last) Core.week.Add(last.Profit); // eski kayıtta liste yok
            unknown.Clear(); unknown.AddRange(f.systems); foreach (var s in Systems) { var d = unknown.Find(x => x.id == s.Id); if (d != null) { s.LoadJson(d.json); unknown.Remove(d); } else { s.ResetData(); s.NewGame(); } }
            var p = Enum.TryParse<Phase>(Core.phase, out var q) ? q : Phase.Day; if (Venue == null) p = Phase.Map; else if (p is Phase.Map or Phase.Night or Phase.Closing) p = Phase.Day; foreach (var s in Systems) s.Loaded(); Go(p);
        }

        // ---------- salondan gelenler ----------
        public void Played(Agent a, PlacedItem t) { foreach (var s in Systems) s.Played(a, t); }
        public bool Click(Agent a) { foreach (var s in Systems) if (s.Clicked(a)) return true; return false; }
        public bool Click(PlacedItem t) { foreach (var s in Systems) if (s.Clicked(t)) return true; return false; }
    }
}

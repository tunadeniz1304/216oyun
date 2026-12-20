# House Edge — Kod Mimarisi ve Paralel Çalışma Sözleşmesi

> Bu doküman `docs/MASTER.md` (tasarım) ve `docs/DECISIONS.md` (çelişmede üstün) üzerine kurulu **teknik sözleşmedir**. Birden fazla kodlayıcı ajanın aynı anda, çakışmadan çalışabilmesi için katmanlar, `GameState` şeması, ScriptableObject alanları, arayüzler ve iş bölümü burada sabitlenir.
>
> **D-29 durum notu (2026-12-19):** House Edge saf tycoon'dur; oyuncu kumar oynamaz. Bu dokümanda **"D-29 ile kaldırılacak"** diye işaretlenen yapılar (Street sahnesi ve WP9, `StreetState`, `StreetNightController`, `NightMode.Street` akışı, `PlayerState.CheatSkill`, sokak oyun oturumları, refleks/hile bileşeni, oyuncunun masaya oturması: `MiniGamePlayerHost` ve mini oyun view'ları, özel yüksek bahisli oyunlar, sokak kilometre taşları) artık tasarımın parçası değildir; kodda durdukları sürece yalnız silinmeyi bekleyen eski yapı olarak okunur. **Başlangıç akışı:** `MainMenu` → karakter yaratma → `CityMap` ($3.000 başlangıç sermayesiyle 1. basamak mekân seçimi) → `Venue`. Kaldırma işi, kayıt şeması v3 migrasyonu ve modül sırası: [`docs/MODULES.md`](MODULES.md) (M01). Mekân oyunlarının saf oturumları ve odds modelleri **kalır**; yalnız müşteri simülasyonu ve Monte Carlo için kullanılır.
>
> Kod isimleri, sınıf/alan adları ve oyun içi metinler **İngilizce**dir (D-18). Açıklamalar Türkçedir. Sayısal denge değerlerinin son hâli `docs/BALANCE.md` + `BalanceConfig` ScriptableObject'idir; bu doküman değerleri değil, **değerlerin nerede durduğunu ve hangi formülle kullanıldığını** sabitler.

## 0. Kodlayıcılar için değişmez kurallar

1. `Assets/_Project/Scripts/Core/Contracts/*.cs` dosyaları **WP0 sözleşmesidir**. İş paketleri bu dosyaları düzenlemez; değişiklik gereken bir alan/arayüz varsa önce mimari PR'ı açılır, sözleşme güncellenir, sonra herkes rebasing yapar.
2. Hiçbir saf katman dosyası (`Simulation`, `MiniGames` logic, `Contracts`) `UnityEngine` kullanmaz. Sahneden bağımsız test edilebilirlik bunun denetim ölçütüdür.
3. `GameState`'i yalnızca sahibi olan sistem değiştirir (bkz. §2.5 mutasyon sahipliği). UI doğrudan `GameState` alanına yazmaz; yönetici/servis API'sine ve `IResourceEffectApplier`'a başvurur.
4. Her ScriptableObject'in kararlı bir `Id` alanı (`snake_case` string) vardır. Kayıt dosyaları (save) asset referansı değil, **Id** saklar. Id bir kez yayımlandıktan sonra değiştirilemez.
5. Denge değeri koda gömülmez: formül katsayıları `BalanceConfigData`/SO alanlarından, içerik tabloları ilgili SO'dan okunur (D-03, D-04, D-09).
6. Sahne dosyalarını (`.unity` YAML) yalnızca sahibi düzenler (§9.3). Diğer iş paketleri prefab ve C# bileşeni teslim eder, sahneye yerleştirme sahip pakete aittir.
7. Rastgelelik her yerde `IGameRandom` üzerinden geçer. `UnityEngine.Random` ve doğrudan `new System.Random()` kullanımı yasaktır (test dışı). Tek istisna `SystemRandomSource` sarmalayıcısının kendisidir.
8. Oyun aynı koşullarda deterministik test edilebilir olmalıdır: aynı `MasterSeed` + aynı girdiler ⇒ aynı gece raporu (§1.3, §8).

---

## 1. Katmanlar, klasörler ve namespace'ler

### 1.1 Klasör → namespace → sorumluluk eşlemesi

Kurulumun oluşturduğu kök: `Assets/_Project/`, assembly'ler `HouseEdge.Runtime` (`Scripts/` altını kapsar), `HouseEdge.Editor` (`Scripts/Editor/`), `HouseEdge.Tests.EditMode` (`Tests/EditMode/`).

| Klasör | Namespace | Katman | Sorumluluk | UnityEngine? |
| --- | --- | --- | --- | --- |
| `Scripts/Core/Contracts/` | `HouseEdge.Core.Contracts` | Sözleşme (saf) | Enum'lar, `GameState` veri sınıfları, içerik DTO'ları, tüm arayüzler. **Implementasyon yok**, yalnızca derlenebilir sade C# (public field'lı `[Serializable]` veri sınıfları + interface'ler). | Hayır |
| `Scripts/Core/` (Contracts dışı) | `HouseEdge.Core` | Unity çekirdek | `GameSession` (kalıcı `GameState` sahibi MonoBehaviour), `SceneFlow`, `GameFlow` geçiş mantığı, `ResourceEffectApplier` uygulanışı bu pakete ait Unity tarafı. | Evet |
| `Scripts/Simulation/` | `HouseEdge.Simulation` | Saf simülasyon | `NightSimulator`, `EconomyCalculator`, `CustomerSpawner` mantığı, `PassiveVenueSimulator`, `StaffNightCalculator`, `EventSelector`/spawn hesabı, `DebtCalculator`, `MilestoneEvaluator`, `RivalSimulator`, `GridValidator`, `SeedMixer`, `SystemRandomSource`. Formüller burada yaşar. | Hayır |
| `Scripts/Data/` | `HouseEdge.Data` | Unity veri | ScriptableObject sınıfları (§3) ve her birinin `ToData()` dönüşümü; `ContentCatalog` (SO → DTO köprüsü, `IContentCatalog` uygulanışı). | Evet |
| `Scripts/MiniGames/` | `HouseEdge.MiniGames` | Saf mantık (+ view, D-29 ile kaldırılacak) | Saf oyun oturumları (`HiLoSession`, `BlackjackSession`, …) ve `IGameOddsModel` uygulanışları — müşteri simülasyonu için kalır. `ReflexChallengeSession`, `Street/` alt klasörü ve `Views/` (oyuncunun oynadığı masa görünümleri) **D-29 ile kaldırılacak**. Mantık dosyaları Unity kullanmaz. | Mantık: Hayır / View: Evet |
| `Scripts/Managers/` | `HouseEdge.Managers` | Unity yöneticiler | `NightController`, `StreetNightController` (**D-29 ile kaldırılacak**), `BuildManager`, `StaffManager`, `EventManager`, `MilestoneManager`, `DebtManager`, `RivalManager`, `RelocationManager`, `WardrobeManager`, `SaveManager`, `AudioManager`. Sahne/odaklı yaşam döngüsü burada. | Evet |
| `Scripts/UI/` | `HouseEdge.UI` | Unity sunum | HUD, paneller, gece raporu, olay kartı görünümü, karakter yaratma ekranı. Mini oyun oyuncu host'u (`MiniGamePlayerHost`, `UI/MiniGames/`) ve `UI/Street/` **D-29 ile kaldırılacak**. Asla ekonomiyi kendisi hesaplamaz. | Evet |
| `Scripts/Editor/` | `HouseEdge.Editor` | Editor | Katalog doğrulayıcı (benzersiz Id, eksik alan, aralık kontrolü), proje kurulum yardımcıları. | Editor |
| `Tests/EditMode/` | `HouseEdge.Tests` | Test | NUnit EditMode testleri (§8). | Test |

Bağımlılık yönü tek yönlüdür:

```
UI / Managers / Core(Unity)
        │  (GameState + DTO + arayüz okur)
        ▼
Simulation + MiniGames(mantık) ──► Core.Contracts ◄── Data (SO ──ToData()──► DTO)
Tests ──► Runtime (hepsi)          IContentCatalog ──► FakeContentCatalog (testlerde)
```

- `Simulation` ve mini oyun mantığı, ScriptableObject **bilemez**; içerik erişimi yalnızca `IContentCatalog` ve onun döndürdüğü `*Data` DTO'ları üzerinden olur. Bu, gece simülasyonunun elektronik tabloyla birebir karşılaştırılmasını ve Unity olmadan test edilmesini sağlar (D-04 uygulama notu).
- `Data` katmanı SO → DTO dönüşümünü yapar: her SO sınıfı kendi dosyasında `public XxxData ToData()` sunar. Dönüşüm anlık görüntüdür (snapshot); gece başında bir kez alınır, gece boyunca SO değişse bile simülasyon tutarlı kalır.

### 1.2 Saf C# katman vs Unity katmanı ayrımı

| Saf katman (`{Core.Contracts, Simulation, MiniGames mantık}`) | Unity katmanı (`{Core, Data, Managers, UI, MiniGames view}`) |
| --- | --- |
| `GameState`, DTO'lar, enum'lar | `GameSession`, yöneticiler, `NightController` zamanlayıcısı |
| `NightSimulator` formül + dilim hesabı | Dilimlerin gerçek zamanlı akışı, hız kontrolleri, sahne geçişi |
| Mini oyun oturumu (durum + kurallar) | Masa/makine görünümleri, kart animasyonları, ses |
| RNG sarmalayıcı (`SystemRandomSource`) | Input System bağlamaları, `Application.persistentDataPath` |
| Olay seçim/tetik koşulu hesabı | İkon spawn'ı, kart UI'ı, tıklama zamanlayıcısı |

Kural: **Hesap saf katmanda, zamanlama ve gösterim Unity katmanında.** Aynı mini oyun kuralı müşteri tarafında (odds modeli) ve Monte Carlo testinde aynı saf sınıflardan çalışır (oyuncu tarafı oturum barındırma D-29 ile kaldırılacak).

### 1.3 RNG sözleşmesi (`RandomContracts.cs`)

```csharp
public interface IGameRandom
{
    int NextInt(int minInclusive, int maxExclusive);
    float NextFloat();                 // [0,1)
    bool NextBool(float probability);
    void Shuffle<T>(IList<T> items);
}
```

- Uygulama: `HouseEdge.Simulation.SystemRandomSource` — `System.Random` sarmalayıcısı, kurucusu `int seed` alır. Başka hiçbir yerde `System.Random` örneği yaratılmaz.
- Tohumlama iki seviyelidir: `GameState.MasterSeed` (yeni oyunda bir kez üretilir, kayda yazılır) → her tüketim noktası `SeedMixer.Derive(masterSeed, streamId, nightNumber, sliceIndex, counter)` ile **kendi alt akışını** açar. Böylece kod sırası değişse bile aynı gece aynı sonuçları üretir; bir dilimdeki değişiklik başka dilimin zarını kaydırmaz.
- Sabit akış kimlikleri (`StreamIds`): `NightCustomers=1, NightEvents=2, Staff=3, Debt=4, Rivals=5, MiniGameCustomer=6, StreetCheat=7, BlackjackShoe=8`. Sabitleri WP2 `SeedMixer` içinde tanımlar; isimler bu dokümanda kilitlidir. `StreetCheat=7` D-29 ile kullanılmaz; numara diğer akışlar kaymasın diye yeniden atanmaz.
- Yeni oyun tohumu WP1 tarafından `Guid.NewGuid()` karmasından üretilir (zamanın kendisi oyuna girmez, tohum kayda yazıldıktan sonra her şey deterministiktir).

### 1.4 `GameState`'in evi ve yaşamı

- `GameState` tek bir nesnedir, `GameSession.State` alanında yaşar ve sahneler arası taşınır. Hiçbir sahne kendi `GameState` kopyasını tutmaz.
- `GameSession` `DontDestroyOnLoad` ile kalıcıdır ve `MainMenu` sahnesindeki tek bootstrap bileşenidir (önerilen sahne hiyerarşisi: `GameSession` kök objesi). Diğer yöneticiler sahneye özeldir ve `GameSession`'dan `State` + servisleri alır.
- Unity `JsonUtility` public **field** serialize eder; bu yüzden sözleşme veri sınıfları property değil alan kullanır ve sözlük (`Dictionary`) içermez (bayraklar `List<FlagState>` olarak tutulur). Bu bir tercih değil, kayıt formatının gereğidir (§6.5).

---

## 2. `GameState` şeması

Kanıt (source of truth) dosyalar: `Contracts/GameState.cs`, `VenueState.cs`, `PeopleState.cs`, `ProgressionState.cs`. Aşağıdaki tablolar bu dosyaların alan dökümüdür; çelişki olursa `.cs` dosyası esastır.

### 2.1 Kök (`GameState`)

| Alan | Tip | Anlam |
| --- | --- | --- |
| `SchemaVersion` | `int` (kodda =2; D-29 ile v3) | Kayıt şema sürümü; yüklemede WP1 migrasyonu bu değere bakar (§6.5). v2 → v3 sokak verilerini temizler (`docs/MODULES.md` M01). |
| `SaveId` | `string` | Oyun oturumu kimliği (GUID string), yeni oyunda üretilir. |
| `MasterSeed` | `int` | Tüm deterministik zarların kökü (§1.3). |
| `NightNumber` | `int` | **Şu an planlanan/oynanan gece** (1 tabanlı). Gece raporu + autosave tamamlandığında bir sonraki geceye geçer. 1. gece = ilk mekân gecesi (D-29). |
| `TotalNights` | `int` (=60) | Kariyer uzunluğu (D-01). `BalanceConfigData.TotalNights` yeni oyunda buraya yazılır. |
| `IsEndless` | `bool` | 60. gece kariyer özeti sonrası sınırsız devam işaretli mi. |
| `CurrentPhase` | `NightPhase` | `Plan/Open/DecisionEvent/Report` (§4). Kayıtta her zaman `Plan` olarak saklanır (autosave gece sonunda alınır). |
| `CurrentMode` | `NightMode` | `Venue`. `Street` değeri **D-29 ile kaldırılacak** (enum tamsayısı kayıt uyumu için silinmez, `[Obsolete]` olur; varsayılan `Venue`). |
| `CurrentWave` | `int` (=1) | **v2:** güncel oyun dalgası; içerik kilitleri (dalga kapıları) buradan okunur (WP5/WP6 türetmesi yerine). |
| `CurrentNeighborhood` | `Neighborhood` | Mekân seçilmeden önce başlangıç mahallesi (`Harbor`). Mekân sonrası **kaynak** aktif mekânın mahallesidir; bu alan aynasıdır ve her mekân değişiminde güncellenir. |
| `ActiveVenueInstanceId` | `string` | Aktif mekânın `InstanceId`'si; ilk mekân satın alınana kadar (CityMap) boş. `Venues` listesindeki aktif mekânla eşleşmelidir (WP1 invariant kontrolü). |
| `Player` | `PlayerState` | §2.2 |
| `Resources` | `ResourceState` | 5 ana kaynak (§2.3) |
| `Secondary` | `SecondaryState` | Komiser ilişkisi, kredi notu/limiti, prestij (D-02 görünür ikincil değerler) |
| `Career` | `CareerStatsState` | Kariyer özeti ve milestone sayaçları (§2.4) |
| `Street` | `StreetState` | **D-29 ile kaldırılacak** (§2.4) |
| `Venues` | `List<VenueInstanceState>` | Aktif + pasif (müdürlü) + satılmış mekânlar (§2.6, D-12) |
| `Staff` | `List<StaffMemberState>` | İşe alınmış personel (§2.7) |
| `PendingCandidates` | `List<StaffCandidateState>` | O an ekrandaki aday kartları (persiste edilir; gece sonunda çözülmüş olur) |
| `Debts` | `List<DebtState>` | Banka/tefeci borçları (§2.8) |
| `Milestones` | `List<MilestoneProgressState>` | Milestone ilerlemeleri (§2.8) |
| `Flags` | `List<FlagState>` | Genel bayraklar `{Key, BoolValue, IntValue}` — hikâye/olay koşulları buradan okunur |
| `UnlockedFeatureIds` | `List<string>` | Milestone ile açılan özellikler (`"city_map"`, `"full_grid"`, …) |
| `Rivals` | `List<RivalState>` | 3 rakip mekânın sayısal durumu |
| `RankHistory`, `LatestRankSnapshot` | `List<WeeklyRankSnapshotState>` / snapshot | Her 7 gecede bir alınan sıralama (D-14) |
| `ActiveInstantEvents` | `List<EventInstanceState>` | O an açık anlık olay ikonları (§6.1) |
| `PendingDecisionEventId/InstanceId` | `string` | Ekrandaki karar kartı (gece sonunda boş) |
| `TonightPlan` | `NightPlanState` | O gecenin planı (§4.1) |
| `IsGameOver`, `EndReason`, `CareerSummaryShown` | `bool` / `GameEndReason` | Haciz/baskınla erken bitiş, 60. gece özeti gösterildi mi |

### 2.2 Oyuncu (`PlayerState` + `AttributesState`)

| Alan | Tip | Not |
| --- | --- | --- |
| `DisplayName`, `Nickname` | `string` | Olay metinlerinde (`"*everyone in the street knows you as Joker*"`) `Nickname` kullanılır. |
| `Gender` | `CharacterGender` | D-11: karakter yaratmada erkek/kadın seçimi. |
| `HairId`, `FaceId`, `SkinToneId` | `string` | Görünüm seçenek Id'leri (Dalga 1: 4 saç, 3 yüz, 3 ten; seçenek setleri cinsiyete göre `Outfit` SO'larından gelir). |
| `EquippedOutfitIds`, `OwnedOutfitIds` | `List<string>` | Giyili ve sahip olunan kıyafet Id'leri (§6.6 prestij kaynağı). |
| `TitleIds` | `List<string>` | Kazanılan unvanlar (milestone ödülü, prestije eklenir). |
| `PerkIds` | `List<string>` | Yetenek kartları (Dalga 3 önceliği; taşınınca 3'ten 1 seçilir). |
| `Attributes.Charisma / StreetSmarts / Cool` | `int` 1–5 | Karizma: memnuniyet/rüşvet/pazarlık; Sokak Zekası: hileci/polis fark etme, masa hilesinin yakalanma riski; Soğukkanlılık: gözdağı ve baskın yönetimi ("bahis limiti" etkisi D-29 ile kaldırılacak). |
| `Attributes.UnspentPoints` | `int` | Başlangıç 2; taşınma ve bazı milestone'lar +1 ekler. WP10 karakter yaratma bu puanları harcatır. |
| `CheatSkill` | `int` 1–5 | **D-29 ile kaldırılacak** (sokak hilesi becerisi). Mekân masalarındaki hile (rigging) bundan bağımsızdır ve kalır. |

### 2.3 Kaynaklar 5'tir ve beşi de HUD'dadır (D-02)

`ResourceState`:

| Alan | Aralık | Not |
| --- | --- | --- |
| `Cash` | sınırsız (eksi olabilir) | Eksi ⇒ maaş ödenmez, sabah borçlanma seçimi zorunludur. |
| `Reputation` | 0–100 | Gelen müşteri sayısı/kalitesi. |
| `Heat` | 0–100 | 100 ⇒ baskın kararı (§4, §6.1). |
| `CustomerTrust` | 0–100 (başlangıç 50) | "Vicdan" etkileri buraya yazılır; ayrı sayaç yok (D-02). |
| `LastNightSatisfaction`, `TonightSatisfaction` | 0–100 | Gece ortalaması memnuniyet; `Tonight` gece içinde koşan ortalama, rapor sonrası `Last`'e kopyalanır. Sonraki gecenin itibarını belirler. |

`SecondaryState` (gizli değil, ilgili panelde görünür — D-02):

| Alan | Aralık | Not |
| --- | --- | --- |
| `CommissionerRelation` | 0–100 | Rüşvet panelinde görünür; rüşvet etkinliğini artırır. |
| `CreditScore` | 0–100 | Borç/kredi panelinde görünür; limit hesabının girdisi. |
| `CreditLimit` | `$` int | Önbelleklenmiş limit; `IDebtCalculator.CalculateCreditLimit` üretir, WP1 kaydeder. |
| `Prestige` | `$`/puan int | Giyilen kıyafet değeri + unvanlar; karakter panelinde görünür, `IPrestigeCalculator` hesaplar (§6.6). |

### 2.4 Sokak ve kariyer sayaçları

`StreetState` — **D-29 ile kaldırılacak.** Eski alanlar (`IsCityMapUnlocked`, `ClosedGameIds`, `ClosedUntilNight`, `CashEarnedTonight`, `HandsPlayedTonight`) yalnız v2 kayıtlarında bulunur; v3 migrasyonu bunları temizler. Şehir haritası baştan açıktır, harita kilidi yoktur.

`CareerStatsState`: `TotalProfitLifetime`, `BestSingleNightProfit`, `ConsecutiveRaidFreeNights`, `TotalCustomersServed`, `TotalWagesPaid`, `StaffHiredTotal`, `TotalRenovationsDone`, `WhalesServedTotal`, `RiggedTablesCaughtTotal`, `NightsPlayed`. `BiggestMiniGameWin`, `SuccessfulStreetCheats`, `StreetTimesCaught` **D-29 ile kaldırılacak** (oyuncu artık oynamaz).

### 2.5 Mutasyon sahipliği (çakışmasızlığın çekirdeği)

| Alan grubu | Kim yazar | Ne zaman |
| --- | --- | --- |
| `Resources`, `Secondary` (ekonomi kaynakları) | `NightSimulator.CompleteNight`, olay efektleri (`IResourceEffectApplier`), borç gece hesabı | Dilim/olay/gece sonu |
| `Resources.Satisfaction` koşan ortalaması | `NightSimulator` dilimleri | Open fazı |
| `Venues[].Rooms[].Placements` ve mekân metrikleri | `BuildManager` (Plan fazı), arıza/hile sonuçları `NightSimulator`/olaylar | Plan + gece |
| `Staff` listesi, moral/yorgunluk | `StaffManager` işe alma/kovma; `StaffNightCalculator` gece güncellemesi | Plan + gece sonu |
| `Debts` | `DebtManager` (borçlanma), `DebtCalculator.ApplyNight` (taksit/haciz) | Plan + gece sonu |
| `Milestones` ilerlemesi, ödüller | `MilestoneEvaluator` (Salt-okunur okur, ilerleme/ödülü yazar) | Her gece sonu + ilgili aksiyon sonrası |
| `Street` | — (**D-29 ile kaldırılacak**; eskiden `StreetNightController` + `IStreetNightCalculator`) | — |
| `Flags`, `UnlockedFeatureIds` | Olay seçim efektleri + milestone ödülleri | Olay/milestone anı |
| `Rivals`, sıralama snapshot'ları | `RivalSimulator` | Gece sonu (snapshot her 7 gecede) |

Kural: **Tek yazar prensibi.** İki sistem aynı alanı yazarsa, yazan sistem bu tabloya göre belirlidir; tabloda olmayan yazma, yeni bir WP0/mimari değişikliği gerektirir.

### 2.6 Mekânlar (`VenueInstanceState`)

| Alan | Tip | Not |
| --- | --- | --- |
| `InstanceId`, `VenueDefinitionId` | `string` | Örnek kimliği ve SO kimliği (D-13: mahalle başına tek satılık mekân tanımı). |
| `Tier`, `Neighborhood` | enum | Basamak atlanamaz: hedef basamak = aktif basamak + 1 (D-13). |
| `DisplayName` | `string` | Oyuncunun mekâna verdiği isim. |
| `SignColorId`, `SignSymbolId` | `string` | **v2 (WP10):** tabela rengi/sembolü seçimleri. |
| `Status` | `VenueStatus` | `Active` / `Passive` (müdürle çalışmaya devam eden, D-12) / `Sold`. |
| `ParavanLevel` | `int` | Paravan işletme yükseltme seviyesi; banka kredisini ve gizliliği etkiler. |
| `FullGridUnlocked` | `bool` | Milestone #4 ("ızgaranın tamamı açılır"). |
| `Rooms` | `List<RoomInstanceState>` | §2.6.1 |
| `CompletedRenovationIds` | `List<string>` | Mekân geneli tadilatlar (duvar, zemin, elektrik, su, boya). |
| `Metrics` | `VenueMetrics` | Beş ölçülebilir değer önbelleği: `Attraction/Comfort/Capacity/Security/Concealment`. **Kaynak yerleştirme listesidir**; metrikler her yerleşimde yeniden hesaplanır (stale kalması hata sayılır). |
| `ManagerStaffId` | `string` | Atanmış müdür (pasif mekân şartı, D-12). **Kaynak bu alandır**; `StaffMemberState.AssignedVenueInstanceId` aynasıdır, taşınma kararı bu alandan okunur. |
| `LastPassiveNetCash`, `LastPassiveHeatDelta`, `SoldPrice`, `SoldNight` | `int` | Rapor ve kariyer özeti girdileri. |
| `LastActiveGrossAverage` | `int` | **v2 (WP2):** son aktif gecelerin ortalama brüt geliri ($); BALANCE Bölüm 9 pasif formülünün girdisi. |
| `ElectricalInstalled`, `PlumbingInstalled` | `bool` | Oda bazlı tadilatın mekân geneli aynası (yetki: tadilat bittiğinde `BuildManager` setler). |

#### 2.6.1 Oda ve yerleştirme

`RoomInstanceState`: `RoomInstanceId`, `RoomDefinitionId`, `Kind` (`RoomKind`), `GridWidth/GridHeight` (SO'dan kopyalanır; kayıt sonrası SO değişirse eski kayıt bozulmaz), `Placements`, `BlockedCells` (`List<GridCellState>`, çöp yığınları temizlenince hücre açılır), `CompletedRenovationIds`, `ActiveTheme` (`ThemeKind`, aynı temadan ≥5 dekor + boya şartı — §3.7).

`ItemPlacementState`: `PlacementId`, `ItemDefinitionId`, `GameKind`, `Quality` (`ItemQuality`: Cheap/Standard/Luxury, fiyat çarpanları `BalanceConfigData`'da), `GridX/GridY`, `RotationQuarterTurns` (0–3), `WidthCells/HeightCells` (döndürülmüş ayak izi; validator tutarlılığı denetler), `Durability` 0–100, `IsBroken`, `IsRigged` (hile anahtarı: ev avantajına +maks. %10, yakalanma riski `RigRiskTier`), `RuleVariantId` (masa kuralı seçimi), `TargetRtp` (makine RTP kaydırıcısı, 0–1; kural oyunlarında 0), `AssignedDealerStaffId`, `ThemeKindId` (dekor teması).

Fiziksel **iki grid** yoktur: mekân içerisindeki her odanın kendi iç ızgarası vardır; oda yerleşimi mekân basamağının oda sınırıyla (`Venue.MaxRooms`) sınırlıdır. Yol bulma yoktur; müşteriler boş bir oyun noktasına yürür (görsel katman, WP8).

### 2.7 Personel (`StaffMemberState`, `StaffCandidateState`)

`StaffMemberState`: `StaffId`, `RoleDefinitionId`, `RoleKind` (10 rol: Dealer, Security, Waiter, Bartender, Technician, Cleaner, Doorman, Accountant, Manager, Artist), `DisplayName`, `Skill` 1–5, `Loyalty` 1–5, `WagePerNight` (anlaşılan maaş), `Morale` 0–100 (30 altı riskli), `Fatigue` 0–100 (80 üstü hatalı), `HiddenTrait` (`StaffTrait`: Unknown/Honest/LightFingers/Informant/Bruiser/Eager/Lazy), `TraitRevealed`, `IsOnLeaveTonight`, `LeaveRequested`, `NightsEmployed`, `ConsecutiveNightsWorked`, `AssignedVenueInstanceId`, `AssignedPlacementId` (krupiye-masa bağı).

`StaffCandidateState`: yukarıdakilerin aday alt kümesi (`CandidateId`, rol, isim, Skill, Loyalty, Wage, gizli trait, `GeneratedNight`). Aday kartı trait'i **göstermez**; trait işe alımdan birkaç gece sonra ortaya çıkar (WP5 §6.2).

### 2.8 Borç, milestone, rakip

`DebtState`: `DebtId`, `Source` (Bank/LoanShark), `Status`, `Principal`, `RemainingPrincipal`, `TotalInterestRate` (banka %10 / tefeci %30 — D-07 ölçeği, değerler `BalanceConfigData`'dan), `TermNights` (7 / 5 gece), `StartNight`, `InstallmentAmount` (borç anında hesaplanır ve dondurulur), `InstallmentsPaid`, `ConsecutiveMissed`, `NextDueNight`, `CollateralVenueInstanceId`.

`MilestoneProgressState`: `MilestoneId`, `CurrentValue` (metriğin anlık değeri), `IsCompleted`, `CompletedNight` (-1 = tamamlanmadı).

`RivalState`: `RivalId`, `DisplayName`, `Neighborhood`, `Tier`, `Attraction`, `Reputation`, `VenueValue`, `Cash`, `CustomersLastNight`, `Heat`, `Rank`.

`WeeklyRankSnapshotState`: `NightNumber` + `Entries{ Name, Value, Rank, IsPlayer }` (D-14: her 7 gecede bir).

`EventInstanceState`: `InstanceId`, `EventDefinitionId`, `Kind`, `Incident` (`IncidentKind`), `SpawnedNight/SliceIndex`, `SecondsToEscalate` (-1 = tırmanmaz), `EscalatesToEventId`, hedefler (`TargetPlacementId/StaffId/RoomInstanceId`), `IsResolved`, `AutoHandledBy` (personel otomatik çözdüyse rolü).

### 2.9 Değişmezler (invariant'lar)

WP1 `GameSession` yükleme ve yeni oyunda şunları denetler, bozuksa kayıt reddedilir/güvenli varsayılana dönülür:

1. 0–100 alanları aralık dışı olamaz (yazıcılar clamp uygular; clamp `IResourceEffectApplier` ve simülatörlerde tek noktadandır).
2. `ActiveVenueInstanceId` boş değilse `Venues` içinde `Status=Active` tek kayıt vardır.
3. Her `ItemPlacementState.WidthCells/HeightCells`, tanım ayak izi + rotasyonla uyumludur.
4. `NightNumber` ≥ 1; `IsGameOver=true` ise `EndReason != None`.
5. `Staff[].AssignedPlacementId` doluysa hedef placement o personelin mekânındadır.

---

## 3. ScriptableObject tanımları

Genel şablon: her SO sınıfı `HouseEdge.Data` namespace'inde, `Assets/_Project/ScriptableObjects/<Grup>/` altında asset'leri durur, `[CreateAssetMenu]` menüsü `House Edge/<Grup>` biçimindedir ve `ToData()` metodu DTO'ya çevirir. `OnValidate` editörde aralıkları clamp'ler (denge güvenliği). Aşağıdaki alan listeleri **SO sınıfının alanlarıdır**; DTO karşılıkları `Contracts/ContentDefinitions.cs`'tedir (bire bir aynı alanlar, `*Data` sonekli).

### 3.1 `GameType` (SO sınıfı adı `GameType`, dosya `GameType.cs`)

Enum ile çakışmaması için SO sınıfı adı `GameType`, oyun kimliği enum'u `GameKind`'dir.

| Alan | Tip | Not |
| --- | --- | --- |
| `Id` | `string` | örn. `"hi_lo"`, `"roulette"`, `"slot"` |
| `Kind` | `GameKind` | |
| `DisplayNameEn` | `string` | |
| `MinTier`, `Wave` | `int` | D-21: çelişmede **dalga listesi** esas alınır; basamak tablosu dalga ile çelişirse dalga uygunluğu kazanır. |
| `IsStreetGame`, `RequiresDealer`, `CanBeRigged`, `CanPlayerPlay` | `bool` | `RequiresDealer`, `CanBeRigged` kalır. `IsStreetGame` ve `CanPlayerPlay` **D-29 ile kaldırılacak** (sokak oyunu ve oyuncunun oynaması yok; `hi_lo` yalnız mekân masasıdır). |
| `RuleVariants` | `List<RuleVariantData>` | Masa oyunlarında kural seçimi: Hi-Lo eşit kartta ev kazanır (%5) / iade (%0); rulette Avrupa tek sıfır (%2,7) / Amerikan (%5,26); blackjack 3:2 (%0,5) / 6:5 (%2); video poker 9/6, 8/5, 6/5 ödeme tablosu. Her varyant: `Id, DisplayNameEn, HouseEdge, PayoutMultiplierOverride`. |
| `MinRtp`, `MaxRtp`, `DefaultRtp` | `float` (0–1) | Makinelerde kaydırıcı aralığı: slot %85–95, crash/mines %92–97. |
| `SlotSymbols` | `List<SlotSymbolData>` | `SymbolId, Weight, PayoutMultiplier` (D-09 Monte Carlo ile doğrulanır). |
| `WheelSlices` | `List<WheelSliceData>` | `LabelEn, Weight, PayoutMultiplier, ColorHex` (çark ev avantajı %10–20 dilim dağılımıyla). |

### 3.2 `Item` (+ kalite)

| Alan | Tip | Not |
| --- | --- | --- |
| `Id`, `DisplayNameEn` | `string` | |
| `Category` | `ItemCategory` | Game/Service/Comfort/Decor/Security/Infrastructure/Entertainment |
| `GameKind` | `GameKind` | Oyun eşyasındaysa ilgili oyun, değilse `None` |
| `PriceStandard` | `int $` | Ucuz ≈ ×0,6, lüks ≈ ×2 — çarpanlar `BalanceConfigData.QualityPriceMultiplier*` |
| `NightlyUpkeep` | `int $` | Gecelik gider kalemi (§4.3 gider kırılımı) |
| `WidthCells`, `HeightCells` | `int` | 1 kare = 1 slot makinesi, 2×2 = rulet masası |
| `Capacity` | `int` | Aynı anda oynayabilecek müşteri (D-04: kapasite sınırı **tüm oyun eşyalarının kapasiteleri toplamı**) |
| `Attraction`, `Comfort`, `Security`, `Concealment` | `int` | Mekânın beş değerine katkısı (Dekor = cazibe puanları toplamıdır, D-04) |
| `CanBreak`, `IsMachine`, `RequiresDealer` | `bool` | Dayanıklılık sistemi: gece başına düşüş + kalite çarpanı |
| `DurabilityLossPerNight` | `float` | Standart kalite düşüşü; ucuz daha hızlı düşer (çarpan Balance'da) |
| `MinTier`, `Wave` | `int` | |
| `Theme` | `ThemeKind` | Dekor eşyasında tema etiketi (`None` olabilir) |

Katalog MASTER.md eşya tablosundaki 17 satırdır (Hi-Lo masası $400 … müzik kutusu $800). Krupiyeli masalarda gecelik gider yerine personel maaşı geçer.

### 3.3 `Room` ve `Renovation`

`Room`: `Id, DisplayNameEn, Kind (RoomKind), InstallCost, NightlyRentIncrease, GridWidth, GridHeight, MinTier, Wave, AttractionBonus, ComfortBonus, SecurityBonus, ConcealmentBonus, CapacityBonus`.dokuz oda: Ana Salon (mekânla gelir), Paravan Ön Yüz, Tuvalet/Vestiyer, Bar, Slot Salonu, Kasa Odası, Gizli Giriş, VIP Oda, Sahne.

`Renovation`: `Id, DisplayNameEn, Kind (RenovationKind: TrashCleanup/WallRepair/Flooring/Electrical/Plumbing/PaintAndSignage), Cost, MinTier, Wave, IsPerTrashPile, IsRepeatablePerRoom, ComfortBonus, AttractionBonus, ConcealmentBonus, UnlocksFeatureId`. Kritik kapılar: Elektrik yoksa en fazla 2 makine; su yoksa tuvalet kurulamaz; boya/tabela yoksa tema uygulanamaz; duvar yoksa konfor tavanı düşük. Tadilatlar `VenueInstanceState.CompletedRenovationIds`'e yazılır.

### 3.4 `CustomerArchetype`

`Id, Kind, DisplayNameEn, BudgetMin, BudgetMax, RiskAppetite, HouseEdgeTolerance, SatisfactionSensitivity, Weight, MinTier, SpecialBehaviorCode`. Altı arşetip (MASTER tablosu): Mahalle Esnafı, Acemi/Turist, Kumarbaz, Hileci (2+), Sivil Polis (2+), Balina (3). Memnuniyet düşüş fonksiyonunun girdisidir (D-04: tolerans aşımında katsayılı düşüş; katsayı Balance'da).

### 3.5 `StaffRole` ve aday üretimi (`StaffCandidate` bir SO değildir)

`StaffRole` SO alanları: `Id, Kind, DisplayNameEn, WageMin, WageMax, HasRequiredRoom, RequiredRoomKind, MinTier, Wave, IsAvailableAtStart`. D-05: **Barmen Dalga 1'dedir, Teknisyen baştan açıktır** (milestone #6'dan teknisyen kilidi çıkarılmıştır).

Adaylar asset değildir; `IStaffGenerator.GenerateCandidates(state, catalog, rng, count)` (§6.2) çalışma anında üretir:

1. Uygunluk: rol `Wave`'i ≤ oyun dalgası, `MinTier` ≤ aktif basamak, gerekli oda mekânda var (örn. muhasebeci için kasa odası); mekân satın alınmadan personel üretimi yoktur.
2. Adet: `BalanceConfigData.CandidateCountDefault` (3); milestone #5 ile `CandidateCountMax` (4). Her alım turunda taze aday çekilir, seçilmeyenler tur sonunda düşer.
3. Skill/Loyalty 1–5: ağırlıklı zar. Kilitli olan **monotonluktur**: prestij ve basamak yükseldikçe ortalama Skill artar. Kesin ağırlık tablosu WP5'in denge detayıdır ve testle kilitlenir; tabloyu değiştirmek sözleşme değiştirmek değildir (yeni alan gerekirse WP0 değişikliği yapılır).
4. Maaş: yeteneğe göre artan; `Wage = clamp(round(lerp(WageMin, WageMax, 0.7*(Skill-1)/4 + 0.3*(Loyalty-1)/4)), WageMin, WageMax)`.
5. İsim: WP5'e ait deterministik isim havuzundan `rng` ile.
6. Gizli trait: rol uygunluk kümesinden rastgele (örn. Dealer → LightFingers/Honest; Security → Bruiser). Trait işe alımdan 2–4 gece sonra `TraitRevealed=true` olur.

### 3.6 `EventCard` (anlık + karar)

Tek SO sınıfı; türü `Kind` belirler (D-06: Dalga 1 = 13 anlık, Dalga 2 = 34 karar; Dalga 3'teki 6 özel yüksek bahisli oyun ve `Kind=SpecialGame` **D-29 ile kaldırılacak**).

| Alan | Not |
| --- | --- |
| `Id, TitleEn, BodyEn, SpeakerNameEn, PortraitId, IconId` | Oyun içi metin İngilizcedir (D-18); MASTER'daki Türkçe örnekler şablon, metin kaynağı değildir. |
| `Kind` (Instant/Decision/SpecialGame), `Timing` (DuringOpen/BetweenNights/OnEscalation), `Incident` | |
| `Wave, MinTier, MaxTier, Weight, CooldownNights` | `EventManager` yalnızca geçerli koşullu kartları havuza alır (örn. ilgili eşya yokken o anlık olay tetiklenmez). |
| `HasTargetItemCategory/TargetItemCategory`, `TargetGameKind` | Hedef seçimi (bozuk makine vb.) |
| `HasAutoResolveStaffRole/AutoResolveStaffRoleKind` | Hazırlık otomatikleştirir (teknisyen tamir eder, fedai müdahale eder) |
| `EscalatesToEventId, EscalationSeconds` | Tırmanma: ihmal edilen anlık olay karar kartına dönüşür |
| `HasRequiredFlag/RequiredFlagKey/RequiredFlagValue` | Tetik koşulu |
| `Choices: List<EventChoiceData>` | Her seçim: `Id, LabelEn, Effects (List<ResourceEffectData>), SetFlagKey/Value, Requirement*, RequiredStaffRoleId, RequiredRoomId`. **Vicdan/Korku kavramı yoktur** (D-02): etkiler doğrudan 8 `ResourceKind`'inden birine yazılır. |

### 3.7 `Milestone`, `Outfit`, `Venue`, `Theme`, `Perk`, `BalanceConfig`

`Milestone`: `Id, DisplayNameEn, DescriptionEn, Metric (MilestoneMetric), Threshold, LowerIsBetter` (örn. rank #1), `RequiredTier, Wave, IsSequential, RewardKind, RewardCash, RewardAttributePoints, RewardCheatSkill, RewardFeatureId, RewardTitleId`. D-29 sonrası MASTER tablosunda **11 milestone** vardır (eski #1–#2 sokak taşları ve `RewardCheatSkill` **D-29 ile kaldırılacak**; eski #3 "ilk mekân" ödülü mekân seçimine taşınır; yeni #3 = eski #6, ödülü D-05 gereği teknisyen kilidi içermez).

`Outfit`: `Id, DisplayNameEn, Slot (OutfitSlot), Gender, Price, PrestigeValue, RequiredTitleId, Wave, IsStarter`. D-11: Dalga 1 yaratma seti = cinsiyet + 4 saç + 3 yüz + 3 ten + 2 başlangıç kıyafeti; Dalga 2 mağaza = 6 parça × 2–3 varyant. Yüz/ten, giyilebilir eşya değil seçenek Id'sidir (`PlayerState.FaceId/SkinToneId`); saç `Outfit` olarak tutulur.

`Venue`: `Id, DisplayNameEn, ParavanNameEn, Tier, Neighborhood, PurchasePrice, BaseRentPerNight, MaxRooms, InitialRoomKinds, AllowedRoomDefinitionIds, InitialTrashPileCount, Wave`. D-07 para ölçeği: basamak 1 $1.500, 2 $6.000, 3 $15.000 ($500 harita eşiği D-29 ile kaldırılacak; başlangıç sermayesi $3.000). D-13: her mahallede tek satılık mekân; ilerleme 1→2→3.

`Theme`: `Id, Kind, DisplayNameEn, RequiredDecorCount (=5), AttractionBonus, BonusArchetype, MinTier, Wave`. Dört tema: Kahvehane, Neon Kulüp, Retro Las Vegas, Saray Lüksü.

`Perk`: `Id, DisplayNameEn, DescriptionEn, Code, Wave`. Kodlar (örn. `bargain_hunter` eşya %10 ucuz, `police_friend` rüşvet +%25) ilgili hesap noktasında `PlayerState.PerkIds` contains kontrolüyle okunur; merkezi perk servisi yoktur (sahiplik tablosu §2.5'e göre hesap sahibindedir).

`BalanceConfig` (tek SO asset, `BalanceConfigData` DTO'su): başlangıç değerleri, gece dilimi sayısı/süresi, basamak tabanları 8/14/22 (D-04), ısı katsayıları, kalite çarpanları, hile riskleri (%5/%12/%25), borç şartları, aday adetleri, moral/yorgunluk eşikleri, sıralama aralığı (7), taşınma oranları (satış %60 erken basamakta D-12, nakliye %10), tamir oranı (%20). Sokak alanları (`Street*`, `CityMapUnlockCash`, `StartingCheatSkill`) **D-29 ile kaldırılacak**; `StartingCash` $3.000 olur. Yeni denge sabiti gerektiğinde önce bu DTO'ya alan eklenir (WP0 değişikliği), sonra SO'ya yansıtılır.

**v2 eklemeleri (Contracts):** `BALANCE.md` Bölüm 16 yeni-alan önerilerinin tamamı eklendi (talep/memnuniyet/sokak/ısı/borç/pasif katsayıları, oyun ve eşya başına alanlar); değer farkları BALANCE lehine çekildi (`StartingCash` 200, konfor bonusu 0,25, pasif verimlilik 0,60, standart dayanıklılık kaybı 4, basamak-1 kira yer tutucusu 20). WP paketlerinden additive alanlar: WP2 adapter katsayıları, WP9 yakalanma/zamanlama katsayıları, `RelocationMoraleDrop`, personel yorgunluk ve kredi kapıları. Yeni tipler/değerler: `TitleDefinitionData` (+`PrestigeValue`), `MilestoneRewardKind.CommissionerRelation`, `DebtSource.IOU`. Eski kayıtlarda yeni alanlar varsayılanlarına düşer; şema sürümü değişmez.

---

## 4. Gece durum makinesi ve akış

### 4.1 Fazlar

```
Plan ──► Open ──(karar olayı)──► DecisionEvent ──► Open (kaldığı yerden)
  ▲        │                                        │
  │        └──(dilimler tamam)──► Report ──► (autosave) ──► Plan (sonraki gece)
  └───────────────────────────────────────────────────────┘
```

| Faz | Ne olur | Kim sürer |
| --- | --- | --- |
| `Plan` | Masa kuralı/RTP seçimi, hile anahtarı, personel izinleri, tadilat/temizlik, eşya alım/yerleştirme, rüşvet ödemesi kararları. Oyun durur (gerçek zaman akmaz). | Oyuncu UI'ı + yöneticiler |
| `Open` | **Gerçek zamanlı 60–90 sn**, duraklat/1x/2x/3x (Space, 1/2/3 — D-08). Gece, `BalanceConfigData.NightSliceCount` (varsayılan 4) dilime bölünür; her dilimde `NightSimulator.SimulateSlice` müşteri varışı, masa geliri, anlık olay zarı atar. Anlık olay ikonları bu fazda çıkar, oyun durmaz. | `NightController` |
| `DecisionEvent` | Kart açılır, **oyun durur** (hız ne olursa olsun). Seçim uygulanır, `Open` aynen devam eder. Gece arasında (rapor öncesi) açılanlar da bu fazdadır. | `EventManager` + UI kartı |
| `Report` | `CompleteNight`: gider kırılımı, kaynak değişimleri, borç taksitleri, personel yorgunluğu, ısı/haciz/baskın kontrolü, milestone değerlendirmesi, **autosave**, sonra sonraki gecenin `Plan`'ına geçiş. | `NightSimulator` + `SaveManager` |

### 4.2 `INightSimulator` sözleşmesi (saf)

```csharp
NightSimulationState BeginNight(GameState state, IContentCatalog catalog, IGameRandom rng);
NightSliceResult SimulateSlice(GameState state, NightSimulationState sim, IContentCatalog catalog, IGameRandom rng);
NightReport CompleteNight(GameState state, NightSimulationState sim, IContentCatalog catalog, IGameRandom rng);
```

- `BeginNight`: planı okur, `NightSimulationState` kümülatif sayaçlarını sıfırlar, gece `rng` alt akışlarını üretir.
- `SimulateSlice`: tek dilimin **toplu** hesabını yapar (müşteri sayısı formülü D-04: `min(Taban_basamak × (0,5 + İtibar/100) × (1+Dekor), toplam kapasite)`; masa geliri `Σ(Bütçe×Risk) × EvAvantajı × (1−KrupiyeKaybı)`). Ekonomik formüller dilimden bağımsızdır; dilimler yalnızca gerçek zamanlı akışı böler. Dilim, `GameState.Resources.TonightSatisfaction` koşan ortalamasını ve `sim` sayaçlarını günceller; nakit/ısı gibi gece sonu kaynakları bu aşamada değişmez (rapor görünürlüğü için).
- `CompleteNight`: tek mutate edici noktadır — geliri nakde yazar, 5 gider kalemini (`Rent, Wages, Electricity, Maintenance, Agreements`) ayrı ayrı düşer, itibar değişimini memnuniyet sapmasının onda biriyle uygular, ısı tablosunu (basamak tabanı × mahalle çarpanı, hileli masa başına, kâr başına, rüşvet indirimi, gizlilik freni, sakin gece −3) uygular, dayanıklılık düşürür/arızalandırır, personel yorulmadan sorumlu `StaffNightCalculator`'ı çağırır, pasif mekânları `IPassiveVenueSimulator` ile hesaplar, baskın (ısı ≥100) ve haciz sonuçlarını rapora işler. D-03 kabul ölçütü: 1. basamak ilk geceler ~$20–60 net kâr; MASTER örnek gecesinin −$101 sonucu geçersizdir.

### 4.3 Sokak gecesi varyantı — D-29 ile kaldırılacak

Sokak gecesi (`CurrentMode=Street`, oyuncunun dört sokak oyununu bizzat oynaması, `StreetNightController`, `$500` harita açılışı) **D-29 ile kaldırılacak**. Gece her zaman mekân gecesidir. `Open` fazında oyuncu oynamaz; anlık olaylara tıklar, personeli yönlendirir ve canlı yerleştirme yapar (D-29 karar 1; `docs/MODULES.md` M06).

### 4.4 Akış sahipleri (`GameFlow` / `SceneFlow`)

**`GameFlow` ayrı bir sınıf değildir**; faz geçiş mantığı `GameSession` (durum sahibi) ile `NightController` (zamanlayıcı) arasında bölünür (`StreetNightController` D-29 ile kaldırılacak). Yeni bir `GameFlow` MonoBehaviour'u eklenmez — gerekirse geçiş kuralları bu iki bileşene yazılır.

| Bileşen | Dosya/Namespace | Görev |
| --- | --- | --- |
| `GameSession` | `Core/GameSession.cs`, `HouseEdge.Core`, MonoBehaviour, `DontDestroyOnLoad` | Tek `GameState` sahibi. `IGameEventSource` olaylarını yayımlar (§7). Yeni oyun/yükleme giriş noktası. Catalog ve servis referanslarını Inspector'dan alır. |
| `SceneFlow` | `Core/SceneFlow.cs`, `HouseEdge.Core`, statik | Sahne sabitleri (`SceneNames`) + yükleme: `LoadCityMap()`, `LoadVenue()`, `LoadCareerSummary()`, `LoadMainMenu()` (`LoadStreet()` D-29 ile kaldırılacak). Async yükleme veya fade WP1'in iç kararıdır; arayüzü kilitlidir. |
| `NightController` | `Managers/NightController.cs` | Faz makinesi + hız/duraklat + dilim zamanlayıcısı. `Plan→Open→Report` geçişlerini ve autosave sırasını uygular; hesap yapmaz. |
| `StreetNightController` | `Managers/StreetNightController.cs` | **D-29 ile kaldırılacak.** |

Sahne listesi: `MainMenu, CityMap, Venue, CareerSummary` (`Street` D-29 ile kaldırılacak). **Başlangıç akışı:** yeni oyunda `MainMenu` → karakter yaratma → `CityMap` ($3.000 ile 1. basamak mekân seçimi; açılış ödülü burada verilir) → `Venue`. Kayıt yüklemede aktif mekân varsa `Venue`, yoksa `CityMap` açılır. Kariyer özeti 60. gece raporu sonrası **bir kez** gösterilir; oyuncu devam ederse `IsEndless=true` olur, oyun bitmeden önce haciz/baskın olursa erken özet gösterilir.

---

## 5. Mini oyun arayüzü

### 5.1 Tasarım ilkesi

> **D-29:** Oyuncu hiçbir oyunu oynamaz. Bu bölümdeki oturumlar yalnız müşteri simülasyonunun bot politikası (§5.4) ve Monte Carlo testleri için kalır. Oyuncu tarafı host ve view'lar (`MiniGamePlayerHost`, `MiniGames/Views/`), sokak oturumları (§5.3 son üç satır), özel yüksek bahisli oyunlar ve §5.5 refleks/hile bileşeni **D-29 ile kaldırılacak**.

Ortak arayüz **oturum (session)** bazlıdır: bahis konur, adım adım aksiyon alınır (vur, kart aç, hücre seç, nakitle çık), oturum ödeme ile kapanır. Her oyunun saf mantık sınıfı ayrıdır. Oturumları müşteri simülatörü bot politikasıyla sürer (§5.4).

### 5.2 `IMiniGameSession` (`MiniGameContracts.cs`)

```csharp
public interface IMiniGameSession
{
    GameKind Kind { get; }
    MiniGameSessionState State { get; }        // NotStarted/AwaitingAction/RunningTick/Resolved
    int Bet { get; }
    string RuleVariantId { get; }
    float TargetRtp { get; }
    float CurrentMultiplier { get; }           // nakit-çıkış çarpanı; uygunsuz oyunda 1
    MiniGameRoundResult Result { get; }        // Resolved olmadan null
    void StartRound(int bet, string ruleVariantId, float targetRtp, IGameRandom rng);
    IReadOnlyList<MiniGameActionDefinition> AvailableActions { get; }  // {ActionId, LabelEn, Enabled, RequiresKeyboard}
    MiniGameRoundResult Act(MiniGameAction action);                    // {ActionId, IntValue, FloatValue, StringValue}
    void Tick(float deltaSeconds);             // yalnızca zaman tabanlı oyunlar (Crash); diğerleri no-op
    int GetCashOutAmount();                    // şu an nakde çevrilirse brüt ödeme; yoksa 0
}
```

`MiniGameRoundResult`: `Kind, Bet, GrossPayout` (brüt, ana para dahil), `NetProfit = GrossPayout − Bet`, `Outcome` (Won/Lost/Pushed/CashedOut/Busted), `FinalMultiplier`, `EndReasonCode` (oyun içi kod, view İngilizce metne çevirir).

Ortak kurallar:

- Host (sahne denetleyicisi) bahsi, bakiyeyi ve bahis limitini doğrular; oturum yalnızca kuralı uygular. Oturum `StartRound` sonrası `State=Resolved` olana dek `AvailableActions` üzerinden ilerler.
- Her oyun sınıfı kendi action Id tablosunu bu dokümana uygun tutar (§5.3); view, `AvailableActions`'taki `LabelEn` metinleriyle buton üretir. Zamanlama aksiyonlarında `RequiresKeyboard=true` işaretlenir ve mouse devre dışıdır (D-08).
- **İnşa:** Çağıran somut sınıf bilmez; oturumu ve odds modelini `IMiniGameFactory.CreateSession(kind, definition)` / `GetOddsModel(kind, definition)` ile alır (`definition`, `IContentCatalog`'dan gelir; desteklenmeyen `GameKind` için `null` döner). Mekân oyunlarının factory'si WP3'e aittir; sokak factory'si (`StreetMiniGameFactory`, WP9) **D-29 ile kaldırılacak**.

### 5.3 Oyun başına oturum tasarımı

| Oyun (sınıf) | Adımlar / aksiyon Id'leri | Ödeme | Ev avantajı ayarı |
| --- | --- | --- | --- |
| `HiLoSession` | Açık kart görünür; `guess_high`, `guess_low`, `cashout`. Her doğru tahmin çarpanı günceller, yanlış veya eşit kart (kurala göre) eli bitirir. | Çarpanlar zincirin olasılıklarından: `ödeme = (1 − kenar)/kazanma_olasılığı` (7'de eşit → %5 kenarla 2,00). | `RuleVariant`: eşitlikte ev kazanır / iade. |
| `BlackjackSession` | `hit`, `stand`, `double_down`. Dağıtıcı elini gizler; `stand` sonrası açar. | Blackjack 3:2 veya 6:5 varyanta göre; beraberlikte iade (Pushed). | Kural seçimi (3:2 %0,5 / 6:5 %2). |
| `RouletteSession` | `place_bet` (`StringValue`: renk/sayı aralığı) → `spin`. | Çark gözü ödeme tablosu. | Avrupa %2,7 / Amerikan %5,26. |
| `WheelSession` | `spin` (tek adım). | Dilim ağırlıklarına göre. | %10–%20 dilim dağılımı. |
| `SlotSession` | `spin` (tek adım). Semboller `GameType.SlotSymbols` ağırlıklarından; 3 aynı sembol öder. | Sembol ödeme çarpanları, RTP kaydırıcısı ağırlıkları ölçekler. | RTP kaydırıcısı %85–95. |
| `CrashSession` | `Tick(dt)` ile çarpan büyür, `cashout` ile çıkılır (müşteri botu `TargetCashOutMultiplier` eşiğinde çıkar; oyuncu tarafı klavye refleksi D-29 ile kaldırılacak). Patlama çarpanı `StartRound`'da önceden çekilir: `P(B > m) = RTP/m` dağılımından (m ≥ 1). | Çıkış anındaki çarpan; patlarsa Lost/Busted. | RTP kaydırıcısı %92–97. |
| `MinesSession` | 5×5 ızgara; `reveal_cell` (`IntValue` = 0–24), `cashout`. Mayın sayısı RTP'den; her güvenli hücre çarpanı büyütür, mayın Lost. | Açılan hücre sayısına göre çarpan. | RTP kaydırıcısı %92–97 (mayın sayısı/sembol tablosu SO'da). |
| `VideoPokerSession` | `deal` → `hold_0..4` (her biri ilgili kartın tutulma durumunu çevirir) → `draw`. Jacks or Better eli ödeme tablosuyla puanlanır. | Tam ödeme tablosu SO verisidir. | 9/6 %0,5 / 8/5 %2,7 / 6/5 ~%5 tablosu. |
| `StreetCrapsSession` (sokak, **D-29 ile kaldırılacak**; mekân zar masası `CrapsTableSession` kalır) | `roll` (`StringValue`: `under_7` / `over_7`, tek adım zar atışı); mekândaki zar masası da aynı çekirdeği kullanır, fark bahis/hile katmanındadır (§5.5). | 7'nin altı/üstü ve kural varyantı: 7'de ev %16,7 / yarı iade %8,3. | Kural seçimi. |
| `ShellGameSession` (sokak, **D-29 ile kaldırılacak**) | `pick_0`, `pick_1`, `pick_2` ile izlenen konum tahmin edilir; yanlış seçim Lost. | Doğru konumda bahis × kural çarpanı (odds modeli tablosu). | Sokak oyunu (ev kenarı yok; hile §5.5). |
| `HighCardSession` (sokak, **D-29 ile kaldırılacak**) | `guess_high`, `guess_low` (tek adım; eşit kartta Pushed). | Kazanan tahminde bahis × kural çarpanı (odds modeli tablosu). | Sokak oyunu (hile §5.5). |

Saf mantık sınıfları ayrıca **güçlü tipli durum** sunar (`HiLoSession.CurrentCard`, `BlackjackSession.PlayerHand`, `MinesSession.RevealedCells`, `CrashSession.CurrentMultiplier`); eşleşen view sınıfı kendi oyununda tip güvenli cast ile okur. Host köprüsü yalnızca arayüzü kullanır.

### 5.4 `IGameOddsModel` — müşteriler ve Monte Carlo aynı kurallardan

```csharp
public interface IGameOddsModel
{
    GameKind Kind { get; }
    string DefaultRuleVariantId { get; }
    float GetHouseEdge(string ruleVariantId, float targetRtp);
    float GetExpectedRtp(string ruleVariantId, float targetRtp);
    int SimulateCustomerRoundPayout(int bet, string ruleVariantId, float targetRtp, MiniGamePlayerPolicy policy, IGameRandom rng);
    float GetCashOutProbabilityAtMultiplier(float multiplier, MiniGamePlayerPolicy policy);
}
```

- `SimulateCustomerRoundPayout` **içeride oturumu bot politikasıyla sürer** (yeni formül icat edilmez): politikadaki `TargetCashOutMultiplier` (Hi-Lo/crash/mines'te nakit eşiği), `Aggressiveness` (devam olasılığı), `DecisionSkill` (blackjack/video poker'da doğru karar olasılığı) kullanılır. Gece simülatörü beklenen değeri değil, bu Monte Carlo adımını masa başına uygular; dolayısıyla "ev her zaman kazanır" hissi gerçek kurallardan doğar.
- Turnuva dışı oyunlarda politika çarpana duyarsızdır; `GetCashOutProbabilityAtMultiplier` desteklemeyen oyunda 0 döner (çağıran taraf `TargetCashOutMultiplier` propagasyonunu kullanmaz).
- Özel yüksek bahisli oyunlar (MASTER 6 oyun) **D-29 ile kaldırılacak**.

### 5.5 Hile ve refleks bileşeni (D-08) — D-29 ile kaldırılacak

Bu alt bölümün sokak hilesi ve refleks bileşeni kısmı (aşağıdaki `IReflexChallengeSession`, `ResolveCheat`, yakalanma/dayak) **D-29 ile kaldırılacak**; tarihî kayıt olarak durur. Son paragraftaki **mekân masa hilesi (rigging) aynen geçerlidir.**

Eski tasarım: sokak hileleri ve tüm zamanlama oyunları **yalnızca klavye** ile oynanırdı:

```csharp
public interface IReflexChallengeSession
{
    ReflexKind Kind { get; }                 // TimingBar / TimingStopwatch / SequenceKeys / ReflexWindow
    ReflexResult Result { get; }
    void Start(ReflexChallengeConfig config);   // {TargetSeconds, Perfect/GoodWindowSeconds, SequenceLength, Difficulty}
    ReflexResult Submit(ReflexSubmission submission); // {TimingErrorSeconds, ReactionSeconds, EnteredSequence}
}
```

`ReflexResult`: `Grade` (Perfect/Good/Poor/Miss), `Quality` 0–1 (yakalanma hesabına giren tek sayı), `IsSuccess`. Ortak `ReflexChallengeSession` saf sınıftır; klavye görünümleri (`UI/MiniGames/Shared/`) Input System aksiyonlarını yalnızca klavye bağlamalarıyla kurar, mouse girdisini bu ekranlarda kabul etmez. Gece hızı kısayolları (`Space`, `1/2/3`) `NightController`'a aittir.

Hile çözümü `IStreetNightCalculator.ResolveCheat(state, StreetCheatInput{Kind, Bet, CheatSkill, OpponentAttention, ReflexQuality, GameDifficulty}, rng)`:

- Yakalanma riski: oyun zorluğu (eşikler MASTER kural kâğıdında: Hi-Lo 10, Craps 11, Üç Kâğıt 8, Yüksek Kart 11) + bahis büyüklüğü + dikkat ile artar; hile becerisi ve refleks kalitesi ile azalır. Katsayılar `BalanceConfigData` + WP9 hesap detayındadır.
- Refleks başarısızsa risk ani yükselir (kronometre testi başarısızsa eşik −3 kuralı).
- Yakalanma: `CalculateCaughtPenalty` = o gece o oyunda kazanılanın tamamı + ana paranın %5'i; oyun `CloseGameForNight` ile o gece kapanır, kısa dayak ara sahnesi view katmanıdır (şiddet gösterilmeden, D-20 büyük anlar).

Mekândaki masa hilesi (rigging) ayrı sistemdir: `ItemPlacementState.IsRigged` ev avantajına +%10 ekler, yakalanma gecelik `RigRiskTier` olasılığıyla (`BalanceConfigData.RigCatchChanceLow/Medium/High` = %5/%12/%25) `NightSimulator` tarafından zarlanır; yakalanırsa güven −20 ve "Masada kavga" karar olayı.

---

## 6. Alt sistem arayüzleri

### 6.1 Olay sistemi

İki katman (MASTER): **anlık** (gece akarken ikon, tek aksiyon, ihmalde sonuç kendiliğinden; hazırlık otomatikleştirir; tırmanabilir) ve **karar** (kart, oyun durur, 2–3 seçenek, doğru cevap yok).

```csharp
public interface IEventSelector        // saf seçim, WP6
{
    bool CanTrigger(EventDefinitionData definition, GameState state, IContentCatalog catalog);
    EventDefinitionData SelectDecisionEvent(GameState state, IContentCatalog catalog, IGameRandom rng, IReadOnlyList<string> alreadyShownTonight);
    IReadOnlyList<EventDefinitionData> RollInstantEvents(GameState state, NightSimulationState sim, IContentCatalog catalog, IGameRandom rng);
}
```

- Rastgelelik koşula bağlıdır: dayanıklılığı düşük makine sık bozulur, sadakati düşük krupiye sık çalar, güvenliği zayıf mekânda kavga sık çıkar. `RollInstantEvents` bu ağırlıkları uygular; `EventManager` (Unity) yalnızca ikon yaşam döngüsünü ve 20 sn sınıfı tırmanma sayaçlarını sürer.
- Dalga dağılımı D-06: 13 anlık Dalga 1; koşullar sağlanmadan kart havuza giremez (`CanTrigger`).
- Seçim etkisi: `IResourceEffectApplier.Apply(state, effects)` tek yazıcıdır; Vicdan→Güven, Korku kaldırıldı → bağlama göre Isı/Güven (D-02).
- Baskın olayı: kart açıldığında oyun durur; seçenekler nakdin yarısıyla rüşvet / gizli giriş kaçışı / avukat. Çözülemezse mekân mühürlenir → `GameEndReason.RaidSealed`.

### 6.2 Personel

```csharp
public interface IStaffGenerator { IReadOnlyList<StaffCandidateState> GenerateCandidates(GameState state, IContentCatalog catalog, IGameRandom rng, int count); }
public interface IStaffNightCalculator { StaffNightResult ApplyNight(GameState state, IContentCatalog catalog, IGameRandom rng); }
```

`StaffNightResult`: `WagesDue, WagesPaid, TheftAmount, UnpaidStaffIds, ResignedStaffIds, LeaveRequestedStaffIds, TraitRevealedStaffIds`.

- Gece güncellemesi: maaş ödeme (nakit yetmezse ödenmez → moral/sadakat düşüşü, istifa/hırsızlık ihtimali), yorgunluk birikimi (80+ hata ihtimali), izin isteği (her çalışan ~4–5 gecede bir; izinsiz çalıştırma moral düşürür; izin `IsOnLeaveTonight` yorgunluğu sıfırlar). Müdür (3. basamak) plan otomasyonunu ve moral düşüşünü yavaşlatmayı sağlar (WP5 arayüzü genişletmesi değil, hesap katsayısıdır).
- Krupiye hatası: `(5 − Skill) × %2` kayıp oranı olarak masa gelirinden düşülür; sadakat ve trait (LightFingers çalma, Informant ısı) gece hesabına girer.

### 6.3 İnşa / ızgara ve taşınma

```csharp
public interface IGridValidator { PlacementValidationResult Validate(...); }  // sınır, çakışma, çöp hücresi, güç limiti
public interface IRelocationCalculator
{
    bool CanRelocate(GameState state, VenueDefinitionData target, out string reasonCode);
    int CalculateSaleValue(VenueInstanceState oldVenue, VenueDefinitionData oldDefinition, BalanceConfigData balance);
    int CalculateTransportCost(GameState state, BalanceConfigData balance);
}
```

- Elektrik tadilatı yoksa makine sayısı `MaxMachinesWithoutElectrical` (2) ile sınırlıdır; validator `PowerLimitExceeded` döndürür.
- D-12: 1→2 geçişinde eski mekân değerin %60'ına satılır (`RelocationSaleRatioEarly`). 2→3 ve sonrasında müdür atanmışsa eski mekân **elde tutulur** (`Status=Passive`, basitleştirilmiş pasif hesap `IPassiveVenueSimulator`: pasif verimlilik × (kazanç−gider) + basamak başına ısı); müdür yoksa satış zorunludur (oran `RelocationSaleRatioLate`). Eşyalar taşınırsa nakliye eşya değerinin %10'u; itibar korunur, ısı yarıya iner, personelin morali bir gece düşer.

### 6.4 Borç, kredi ve haciz

```csharp
public interface IDebtCalculator
{
    int CalculateInstallment(int principal, DebtSource source, BalanceConfigData balance);
    int CalculateMaxBankLoan(GameState state, IContentCatalog catalog);
    int CalculateCreditLimit(GameState state, IContentCatalog catalog);
    DebtNightResult ApplyNight(GameState state, IContentCatalog catalog, IGameRandom rng);
}
```

- Kaynaklar: banka kredisi (mekân sahibi olma + temiz geçmiş şartı; limit = mekân değeri × %50 ve kredi notundan; koşul: paravan işletme üzerinden verilir) ve tefeci (şartsız), eşya satışı (değerin %50'si). Taksit: toplam faiz üzerinden eşit taksit (banka %10/7 gece, tefeci %30/5 gece).
- `ApplyNight`: vadesi gelen taksit ödenir; kaçırılırsa `ConsecutiveMissed` artar ve kredi notu düşer; zamanında ödeme notu ve limiti artırır. Nakit ekside maaş ödenmez (yukarıda).
- **Haciz sırası (D-16):** üst üste 3 kaçırılan taksitte eşyalar **en pahalıdan başlayarak** el konur; mekânın tamamı alınırsa oyun biter (`GameEndReason.Foreclosed`). Tefeci tahsilatı olay kartı (`EventCard`) üzerinden de tetiklenebilir.

### 6.5 Kilometre taşları ve kayıt

```csharp
public interface IMilestoneEvaluator { IReadOnlyList<MilestoneCompletionInfo> Evaluate(GameState state, IContentCatalog catalog); }
public interface ISaveManager
{
    string AutosavePath { get; }
    bool HasAutosave();
    void SaveNightEnd(GameState state);
    bool TryLoad(out GameState state);
    void DeleteAutosave();
}
```

- Milestone değerlendirmesi: sayaçlar `MilestoneMetric` ile okunur (örn. `BestNightProfit`, `CityRankNumber`; `SuccessfulStreetCheats` D-29 ile kaldırılacak); eşik aşılınca ödül uygulanır (`RewardKind` + `State.Player`/`UnlockedFeatureIds`/`Resources`), HUD'da aktif 2–3 hedef gösterilir. Görmezden gelmenin cezası yoktur.
- Kayıt (D-10): **tek slot, her gece sonunda otomatik kayıt, Dalga 1'de.** `SaveManager` (Unity, WP1) `SaveEnvelope{SchemaVersion, SavedNight, State}`'i `JsonUtility` ile (§1.4) JSON olarak `Application.persistentDataPath` altındaki tek dosyaya yazar; açılışta aynı slotu yükler. Çoklu slot Dalga 3'tedir ama envelope yapısı şimdiden slot alanına genişletilebilir bırakılır — Dalga 1'de tek slot kullanılır (yeni alan gerekirse WP0 değişikliği).
- Şema sürümü: `SaveEnvelope.SchemaVersion` ve `GameState.SchemaVersion` birlikte düşünülür; sürüm uyumsuzsa WP1 migrasyon fonksiyonu (eski alanı yenisine taşır) çalışır, migrasyon yoksa kayıt bozuk sayılır ve oyuncu yeni oyuna yönlendirilir (sessiz veri kaybı yok, log var). Mevcut migrasyon `SaveFileStore.Migrate1To2`'dir; D-29 ile **v2 → v3** (`Migrate2To3`) eklenir: sokak verileri silinir, mekânlı kayıt kaldığı yerden devam eder, sokak aşamasındaki kayıt $3.000 ile CityMap'ten başlar (DECISIONS D-29 ek karar 2; `docs/MODULES.md` M01).

### 6.6 Prestij, kıyafet ve kredi (görünür ikincil değerler)

`IPrestigeCalculator.CalculatePrestige(state, catalog)` = giyili kıyafetlerin `PrestigeValue` toplamı + kazanılan unvan bonusları (değerler Balance/unvan verisinde). Prestij; balina/VIP davetleri, ek olay seçenekleri (rüşvet/pazarlık/çete) ve aday kartı kalitesini etkiler. `WardrobeManager` (WP10) alım/giyim işlemlerini yapar ve her değişiklikte prestiji yeniden hesaplayıp `StateChanged` yayımlar.

### 6.7 Rakip ve sıralama

`IRivalSimulator { SimulateNight(...); TakeWeeklySnapshot(state, nightNumber); }`. Sıralama her 7 gecede bir alınır (D-14). **D-15 beklemede:** önerilen "ortak müşteri pazarı + lastik bant" modeli onaylanmadan nihai kural uygulanmaz; WP7 bu aşamada arayüzü ve snapshot mekanizmasını kurar, büyüme formülünü `BalanceConfigData` üzerinden takılabilir bırakır (basit model geçici yer tutucudur, nihai kabul kriterine yazılmaz).

---

## 7. Event bus / UI bağlama kararı

**Karar: ScriptableObject event channel KULLANILMAZ. Basit C# event'leri, `GameSession` üzerinden.**

```csharp
public interface IGameEventSource
{
    event Action StateChanged;                                  // UI, çek-pull modeliyle okur
    event Action<NightPhase, NightPhase> PhaseChanged;
    event Action<string> ToastRequested;                        // İngilizce hazır metin
    event Action<MilestoneCompletionInfo> MilestoneCompleted;
    event Action<string> GameEnded;
}
```

Gerekçe:

1. **Tek durum merkezi var.** `GameSession.StateChanged` sonrası UI `GameState`'i doğrudan okur (pull). Veri taşıyan kanal zincirleri (kaynak değişti → HUD güncelle → panel güncelle) yerine tek "durum değişti, yeniden oku" bildirimi hem daha az hata hem de testte takibi kolay bir model verir.
2. **Test edilebilirlik.** Saf katman event fırlatmaz; Unity katmanındaki event'ler NUnit/EditMode'da sahnesiz doğrulanabilir. SO channel asset'leri testte referans zinciri gerektirir.
3. **Asset yükü yok.** Her kanal bir SO asset + listener listesi demektir; ekip tek kişi (D-22), sahne başına bir sahip kuralı da uygulanmıyor — kanal sayısı büyüdükçe bağlantı hatası riski artar. C# event'leri derleyici tarafından denetlenir, unutulan abonelik derlemede değil incelemede görünür.
4. **Sıra kontrolü.** `PhaseChanged` ve `StateChanged` sırası `GameSession` içinde tek yerden yönetilir; channel asset'lerinde sıra Inspector sırasına kalır.

Kurallar: statik event **yasak** (sızıntı/sahne geçişi hatası); UI `OnEnable`'da abone olur, `OnDestroy`'da bırakır; yöneticiler sahne yaşam döngüsüne göredir, yalnızca `GameSession` persistent'tır ve event'lerini `OnDestroy`'da temizler. UI asla event payload'ından ekonomi hesaplamaz; metin yalnızca `ToastRequested` ile taşınır.

---

## 8. Test stratejisi

Assembly: `HouseEdge.Tests.EditMode` (NUnit), `Tests/EditMode/` altında, saf katmanı Unity yüklemeden test eder.

| Katman | Test türü | Örnek kontroller |
| --- | --- | --- |
| Sözleşme | EditMode birim | `GameState` varsayılanları (gece 1, 60 gece, başlangıç kaynakları), invariant denetimi; envelope JSON round-trip (JsonUtility EditMode'da çalışır). |
| Ekonomi | EditMode birim | D-04 formüllerinin elektronik tabloyla aynı sonucu (müşteri sayısı, masa geliri, memnuniyet fonksiyonu, ısı tablosu); D-03: basamak 1 ilk gece ~$20–60 net. |
| Mini oyunlar | EditMode birim + **Monte Carlo** (D-09) | Her oyun için sabit seed'li simülasyon: slot/crash/mines/rulet/çark ≥200k el, blackjack/video poker politika botuyla ≥50k el. Kabul: teorik RTP ile Monte Carlo ortalaması farkı ≤ max(1,5 yüzde puan, 4×standart hata) ve hedef aralıkta. Kategori `[Category("MonteCarlo")]`, CI'da ayrı koşu. |
| Gece simülasyonu | EditMode entegrasyon | Aynı seed + aynı başlangıç ⇒ birebir aynı `NightReport`; dilim sırası değişmeden sonuç değişmez (seed mixer garantisi). |
| Alt sistemler | EditMode birim | Aday üretimi aralıkları, borç taksit takvimi ve D-16 haciz sırası, milestone eşik/ödül, placement validator (çakışma/güç limiti), olay koşulu ve ağırlıklı seçim, taşınma hesabı (D-12). |
| Oynanabilirlik | PlayMode duman testi (manuel kabul) | Dalga 1 zinciri (D-29): karakter → CityMap ($3.000) → mekân al → temizlik/tadilat → ilk masa → gece (anlık olay müdahalesi) → gece raporu → autosave/load. |

- Test sahtecisi: `FakeContentCatalog` (WP2 üretir, herkes kullanır) — SO asset'lerine dokunmadan DTO tablolarını kodda tutar. Testler gerçek SO asset'lerini **kullanmaz**; böylece içerik değişimi testleri kırmaz, yalnızca Monte Carlo/denge testleri bilinçli güncellenir.
- Her WP kendi klasörünün testlerini `Tests/EditMode/<WP>/` altında yazar; başka WP'nin testine dokunmaz. Kırık test, paketin kabul kriteridir (§9).

---

## 9. Paralel iş bölümü

> **D-29 notu:** WP0–WP10 Dalga 1'in tarihî iş bölümüdür. D-29 sonrası iş, `docs/MODULES.md`'deki **M01–M12 modülleriyle** ve oradaki sırayla yürür. WP9 (sokak gecesi) tümüyle, WP3'ün refleks bileşeni ve WP8'in `MiniGamePlayerHost` kısmı **D-29 ile kaldırılacak**.

### 9.1 WP0 — Contracts (bu PR)

| | |
| --- | --- |
| Sahip | Mimari paketi (bu doküman + `Assets/_Project/Scripts/Core/Contracts/*.cs`) |
| Kapsam | §1–§8'deki tüm arayüz, enum ve veri şemaları, implementasyonsuz derlenebilir hâlde. |
| Bağımlılık | Yok (ilk birleşir). |
| Kabul | Contracts, Unity'siz geçici netstandard2.1 projesinde hatasız derlenir; doküman ↔ `.cs` alan dökümü uyumludur. |

### 9.2 Dalga 1 iş paketleri (WP1–WP10)

Her paket bir daldan (branch) PR ile gelir, `main`'e yalnızca WP0 birleştikten sonra açılır. "Sahip olunan" sütunundaki dosya/klasörler o paketin **münhasır** alanıdır; başka paket dokunmaz. Paylaşılan entegrasyon dosyaları tek istisnadır (§9.3).

| Paket | Sahip olduğu alan | Bağımlı olduğu arayüzler | Kabul kriterleri |
| --- | --- | --- | --- |
| **WP1 — Core/GameState + Save** | `Scripts/Core/` (Contracts hariç: `GameSession`, `SceneFlow`), `Scripts/Managers/SaveManager.cs`, `Scripts/Data/ContentCatalog.cs` (§9.3), `Scripts/Editor/CatalogValidator.cs`, `Tests/EditMode/WP1/` | WP0 (`GameState`, `ISaveManager`, `IGameEventSource`, `IContentCatalog`) | Yeni oyun varsayılanları D-03/D-04'e uygun; gece sonu autosave JSON round-trip; yüklemede invariant kontrolü; katalogda benzersiz Id doğrulaması. |
| **WP2 — Economy + NightSimulator** | `Scripts/Simulation/` (ekonomi, gece, müşteri, pasif mekân, `SeedMixer`, `SystemRandomSource`), `docs/BALANCE.md`, `Tests/EditMode/WP2/`, `Tests/EditMode/Fakes/FakeContentCatalog.cs` | WP0 (`INightSimulator`, `IEconomyCalculator`, `IPassiveVenueSimulator`, DTO'lar) | D-04 formülleri tabloyla birebir; aynı seed ⇒ aynı rapor; 5 gider kalemli rapor; D-03 ilk gece kâr aralığı. |
| **WP3 — MiniGames logic (Dalga 1 oyunları)** | `Scripts/MiniGames/` mantık + view: Hi-Lo, Rulet, Slot, Blackjack oturumları ve odds modelleri, `ReflexChallengeSession` (saf; D-29 ile kaldırılacak), `Scripts/MiniGames/Views/` (bu 4 oyun; D-29 ile kaldırılacak), `Assets/_Project/ScriptableObjects/Games/` (bu 4 oyun), `Tests/EditMode/WP3/` | WP0 (`IMiniGameSession`, `IGameOddsModel`, `IReflexChallengeSession`) | 4 oyunun oturumu + odds modeli; D-09 Monte Carlo RTP hedef aralıkta; klavye-only refleks bileşeni hazır. Diğer 5 oyun (craps, çark, crash, mines, video poker) aynı arayüzle sonraki dalga paketidir. |
| **WP4 — Build/Grid (+ taşınma hesabı)** | `Scripts/Simulation/Build*`, `Scripts/Simulation/GridValidator.cs`, `Scripts/Managers/BuildManager.cs`, `Scripts/Managers/RelocationManager.cs`, `Scripts/UI/Build/`, `Scripts/UI/CityMap/` + sahne `CityMap` (Dalga 1 minimal ilk-mekân seçimi; taşınma genişlemesi Dalga 2), `Scripts/Data/` SO sınıfları: `Item`, `Room`, `Renovation`, `Venue` (+ asset'leri), `Tests/EditMode/WP4/` | WP0 (`IGridValidator`, `IRelocationCalculator`) | Çöp/tadilat kapıları, elektrik limiti, oda sınırı; D-12/D-13 taşınma hesabı testleri; metrikler yerleştirmeden yeniden hesaplanır. |
| **WP5 — Staff** | `Scripts/Simulation/Staff*`, `Scripts/Managers/StaffManager.cs`, `Scripts/Data/StaffRole.cs` (+ 10 rol asset'i), `Tests/EditMode/WP5/` | WP0 (`IStaffGenerator`, `IStaffNightCalculator`) | D-05 (barmen + teknisyen açık); aday üretimi aralıkları, trait ortaya çıkışı, moral/yorgunluk/izin gece hesabı. |
| **WP6 — Instant events** | `Scripts/Simulation/Events*`, `Scripts/Managers/EventManager.cs` (anlık ikon yaşam döngüsü + tırmanma), `Scripts/Data/EventCard.cs` (+ Dalga 1 13 anlık asset), `Tests/EditMode/WP6/` | WP0 (`IEventSelector`, `EventCard` DTO) | 13 anlık olay koşullu havuzda; hazırlık otomatik çözünürlüğü; ihmalde tırmanma. Karar kartı UI WP8'indir. |
| **WP7 — Debt / Milestones / Rivals** | `Scripts/Simulation/Debt*`, `Milestone*`, `Rival*`, `Scripts/Managers/DebtManager.cs`, `MilestoneManager.cs`, `RivalManager.cs`, `Scripts/Data/Milestone.cs` (+ 14 asset), `Tests/EditMode/WP7/` | WP0 (`IDebtCalculator`, `IMilestoneEvaluator`, `IRivalSimulator`) | Taksit takvimi, D-16 haciz sırası, kredi notu/limiti; 14 milestone ödül akışı; her 7 gecede snapshot. D-15 nihai model bu paketin kabul kriteri değildir (§6.7). |
| **WP8 — UI / HUD** | `Scripts/UI/` (HUD, rapor, olay kartı, paneller, `MiniGamePlayerHost`), `Scripts/Managers/NightController.cs`, `Scripts/Managers/AudioManager.cs` (D-19 temel efektler), `Prefabs/UI/`, sahneler: `MainMenu`, `Venue`, `CareerSummary` | WP0 (DTO'lar, `IGameEventSource`, `IMiniGameFactory`), WP1 (`GameSession`), WP3 (mekân factory/oturum entegrasyonu) | 5 kaynak HUD'da (D-02); hız kontrolleri; 1920×1080 + 1280×720 ölçek (D-17); rapor 5 gider kalemiyle; `GameSession` prefab'ını sahnelere yerleştirir (WP1 üretir, WP8 yerleştirir). |
| **WP9 — Street night (D-29 ile kaldırılacak)** | `Scripts/Managers/StreetNightController.cs`, `Scripts/Simulation/Street*`, `Scripts/UI/MiniGames/Street/` (+ refleks görünümü paylaşımı WP3 ile §9.3), sokak oyunlarının saf oturumları (`StreetCrapsSession`, `ShellGameSession`, `HighCardSession`) ve sokak sarmalayıcıları (Hi-Lo oturumu WP3'ten), sahne: `Street` | WP0 (`IStreetNightCalculator`, `IMiniGameSession`, `IReflexChallengeSession`), WP3 oturumları (Hi-Lo, refleks) | 4 sokak oyunu + hile zinciri (klavye), yakalanma cezası/kapanan oyun, $500 harita açılışı; dayak ara sahnesi tetiği. |
| **WP10 — Character creation** | `Scripts/Managers/WardrobeManager.cs`, `Scripts/UI/CharacterCreation/`, `Scripts/Data/Outfit.cs` (+ Dalga 1 seti), `Scripts/Simulation/Character*` (prestij hesabı), `Tests/EditMode/WP10/` | WP0 (`IPrestigeCalculator`, `PlayerState`) | D-11 Dalga 1 seti cinsiyete göre; attribute dağıtımı (2 puan); prestij kıyafet+unvan toplamıyla değişir ve panele yansır. |

Paralellik: WP0 sonrası WP1, WP2, WP3, WP4, WP5, WP6, WP7, WP10 **birbirinden bağımsız** başlar (paylaştıkları tek şey WP0 sözleşmesidir). WP8, WP1'in `GameSession` event'lerine ve WP2'nin rapor DTO'suna teknik olarak bağımlıdır ama arayüzler WP0'da sabit olduğundan WP8 de koduna başlayabilir; entegrasyon WP1/WP2 merge'lerinden sonradır. WP9, WP3'ün refleks bileşenine bağımlıdır.

### 9.3 Paylaşılan dosyalar ve sahne sahipliği

- `Data/ContentCatalog.cs` tek entegrasyon dosyasıdır: her SO sınıfı kendi `ToData()`'sını kendi paketinde yazar; katalog listesine ekleme WP1 (veya entegrasyon PR'ını açan) tarafından yapılır. Paketler katalog dosyasına dokunmaz; gerekli listeyi PR açıklamasında bildirir.
- Sahne sahipleri: `MainMenu` → WP8, `Venue` → WP8, `CareerSummary` → WP8, `Street` → WP9 (D-29 ile kaldırılacak), `CityMap` → WP4 (Dalga 1 minimal ilk-mekân seçimi; taşınma genişlemesi Dalga 2). D-22 gereği "bir sahne bir sahip" ekip kuralı yoktur; buradaki sahiplik yalnızca YAML çakışmasını önlemek içindir.
- Refleks görünümü (**D-29 ile kaldırılacak**): saf `ReflexChallengeSession` WP3'indir; klavye görünümü bileşeni WP9 üretir, WP3/WP8 mekân oyunları gerekirse aynı prefab'ı kullanır (kopyalamaz).
- `FakeContentCatalog` (test) WP2'nindir; diğer paketler testlerinde kullanır, değiştirmez — eksik DTO tablosu gerekirse WP2'ye PR açılır.
- Klasör sahipliği ön-ek/alt klasör düzeyindedir ve genel klasör sahipliğini deler: `Scripts/Simulation/` altında `Build*`+`GridValidator.cs` (WP4), `Staff*` (WP5), `Events*` (WP6), `Debt*`/`Milestone*`/`Rival*` (WP7), `Street*` (WP9), `Character*` (WP10); WP2 yalnızca tabloda listelenen ekonomi/gece dosyalarına sahiptir. `Scripts/UI/` altında `Build/` (WP4), `MiniGames/Street/` ve `MiniGames/Shared/` (WP9), `CharacterCreation/` (WP10) WP8'in genel UI sahipliğinin dışındadır. `Scripts/MiniGames/Street/` alt klasörü (sokak oturumları + sokak factory'si) WP9'undur; `Scripts/MiniGames/` kalanı WP3'ündür.
- Kalan SO sınıflarının sahipleri: `Data/GameType.cs` → WP3, `Data/CustomerArchetype.cs` ve `Data/BalanceConfig.cs` → WP2, `Data/Theme.cs` → WP4, `Data/Perk.cs` → WP10, `Data/CharacterAppearance.cs` → WP10 (her sahip kendi `ToData()`'sını yazar).

### 9.4 Entegrasyon sırası

1. WP0 merge → herkes bu sözleşmeden branch açar.
2. WP1 + WP2 merge → temel akış (menü → plan → gece → rapor → kayıt) çalışır duruma gelir. (D-29 sonrası akış: menü → karakter → CityMap → mekân planı → gece → rapor → kayıt.)
3. WP3–WP7, WP10 paketleri kendi kabul testleriyle merge olur.
4. WP8 + WP9 sahne entegrasyonunu yapar; Dalga 1 "başı ve sonu olan oynanabilir oyun" kabulü (`CareerSummary` dahil) bu noktada verilir.

---

## 10. Bilinen açık noktalar (bu dokümanın çözmediği, sahipleri belli)

| Konu | Durum | Sahip / kaynak |
| --- | --- | --- |
| Rakip büyüme modeli (D-15) | **Onay bekliyor**; bu doküman `RivalState` alanlarını ve arayüzü kilitler, formülü kilitlemez. | Proje sahibi kararı → `BALANCE.md` → WP7 |
| Isı/baskın kalibrasyonu (K30) | Değerler `BalanceConfigData`'dadır; playtest sonrası ayarlanır, formül yapısı §4.2'de kilitlidir. | Paper playtest → WP2 |
| Milestone #6 yeni ödülü | Teknisyen kilidi kaldırıldı (D-05); ödül alanı boş bırakılabilir (`RewardKind=None`). | Sonraki DESIGN kararı |
| Konfor tavanı / memnuniyet katsayıları | Fonksiyon yapısı §3.4 + formül girdilerindedir; katsayılar `BalanceConfigData`. | `BALANCE.md` → WP2 |

---

## 11. SceneBuilder partial dosya haritası (RP-1…RP-5 ön koşulu)

Assets/_Project/Scripts/Editor/SceneBuilder.cs (HouseEdge.Editor.SceneBuilder, public static partial class) davranış değişikliği olmadan aynı klasörde aşağıdaki partial dosyalara bölünmüştür. Tüm dosyalar aynı namespace'i kullanır; ortak alanlar, sabitler (BuilderContext, renkler, HudTotalHeight, HudBottomOffset, VenueContentOffsetX) ve yardımcılar Core dosyasındadır.

| Dosya | Sorumluluk |
| --- | --- |
| SceneBuilder.cs (Core) | Menü girişi RebuildAllScenes, ortak alanlar/sabitler, font/sprite/ses yükleme, prefab ve panel/buton/metin oluşturucular, tema renkleri (UiTheme), ortak yerleşim yardımcıları (PlaceFixed, StretchTop, StretchCenter, StretchTopLeft, Section, PlaceSectionText vb.), sahne kurulum iskeleti (BuildScenes, BuildScene, CreateCanvas/CreateCamera/…, InstantiatePanel, FitBackgroundToCamera, UpdateBuildSettings) ve SetSerializedSpriteArray |
| SceneBuilder.Hud.cs | HUD paneli (BuildHudPanel) ve HUD çip/ikon/konum yardımcıları (MakeHudChip, MakeHudIcon, PlaceHudRect, PlaceInTopBar, FindTextObj, LegacyHudIconKey) |
| SceneBuilder.MainMenu.cs | Ana menü paneli, Credits paneli, MainMenu sahnesi |
| SceneBuilder.Modals.cs | Modal ve panel tanımları: gece raporu, anlık olay çubuğu, karar kartı, karakter yaratma ve önizleme, kıyafet mağazası/personel, sıralama, tema seti rozeti, kariyer özeti, pause/ayarlar, kayıt slotları, gazete/telefon/cutscene/anlatım yöneticisi, toast; CareerSummary sahnesi ve anlatım panelleri |
| SceneBuilder.Build.cs | Plan/Build/yerleştirme paneli (BuildPlanPanel) ve plan listesi yardımcıları (PlanListHeight, MakePlanHeading, AddPlanScrollContent, MakeIdentityRowOnPanel) |
| SceneBuilder.MiniGames.cs | **D-29 ile kaldırılacak.** Mini oyun host paneli (BuildMiniGameHostPanel), kart sprite doldurma, giriş metni |
| SceneBuilder.Street.cs | **D-29 ile kaldırılacak.** Sokak oynanış paneli, sokak görselleri/masaları/zamanlama çubuğu, Street sahnesi |
| SceneBuilder.Venue.cs | Venue sahnesi, arka plan/oda yerleşim asset doldurma (FillVenueItemAssets, FillVenueCrowdSprites, CollectCharacterSprites) ve olay kartı ataması |
| SceneBuilder.CityMap.cs | Şehir haritası paneli (BuildCityMapPanel) ve CityMap sahnesi |

**Rebuild uyarısı:** `Rebuild All Scenes` 22 UI prefab'ını ve her sahnedeki `Canvas`, `Systems`, `Main Camera`, `Global Light 2D`, `Grid`, `RoomsRoot`, `ItemsRoot`, `CustomersRoot`, `VenueBackground` vb. kökleri koddan yeniden kurar; bu köklere/prefab'lara elle yapılan değişiklikler silinir (`StableIdYaml` yalnız fileID'leri korur). Yerleşim, ışık ve color grading değişiklikleri koda yazılır. Ayrıntı: `docs/MODULES.md` M12.

**Sahiplik kuralı (RP-1…RP-5):** Her RP paketi yalnız kendi partial dosyasına yazar; başka paketin partial dosyasını düzenlemez. Ortak yardımcı eklemesi/değişikliği Core'a (SceneBuilder.cs) yalnız **RP-2** tarafından yapılır; diğer paketler Core'da değişiklik gerekiyorsa RP-2 ile koordine eder veya kendi partial'larında yerel yardımcı ekler. Yeni bir panel ilgili partial'a eklenir; mevcut metodun imzası/gövdesi paket sahibi tarafından bozulmaz.

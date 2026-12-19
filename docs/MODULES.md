# House Edge — Modül Planı (D-29 sonrası saf tycoon)

> Tarih: 2026-12-19. Teslim: **10 Ocak 2027 23:59**. Belge önceliği: `docs/DECISIONS.md` (özellikle D-29 ve ek kararları) → `docs/MASTER.md` → bu dosya → `docs/ARCHITECTURE.md` → `docs/BALANCE.md` → `docs/ART_REQUESTS.md`.
>
> **Çalışma kuralı:** İş **modül modül** yürür. Bir modül kabul kriterini geçmeden (testler yeşil + ayrı QA ajanının kare/log kanıtı) sıradaki modüle geçilmez. Asset'ler de modül bazında ele alınır: her modülün "Asset ihtiyacı" bölümü o modülün sanat paketi girdisidir. Modül içindeki iş paketleri `AGENTS.md` kuralına göre 3–5 dosyalık küçük paketlere bölünür.

## İçindekiler

| # | Modül | Durum | Sıra |
| --- | --- | --- | --- |
| M01 | Sokak ve oyuncu mini oyunlarını kaldırma + kayıt v3 migrasyonu | kaldırılacak | 1 |
| M02 | Başlangıç akışı ve karakter | kısmi | 2 |
| M03 | Şehir haritası, taşınma ve rakipler | kısmi | 11 |
| M04 | Mekân inşası ve yerleşim | kısmi | 6 |
| M05 | Gece simülasyonu ve ekonomi | tamam (D-29 ayarı eksik) | 3 |
| M06 | Gece fazı aktif yönetimi (D-29 karar 1) | eksik | 7 |
| M07 | Personel ve müşteriler | kısmi | 8 |
| M08 | Olaylar ve anlatı | kısmi | 9 |
| M09 | İlerleme, borç ve oyun sonu | kısmi | 10 |
| M10 | Arayüz, HUD ve erişilebilirlik | kısmi | 12 |
| M11a | Juice temeli (tween, para akışı, temel ses) | kısmi | 5 |
| M11b | Juice ileri (arka ¾ görünüş, partikül, cila) | kısmi | 13 |
| M12 | Sanat hattı normalizasyonu | kısmi | 4 |

Durum anlamları: **tamam** = D-29 sonrası oynanışta işlevi eksiksiz, yalnız regresyon kontrolü gerekir · **kısmi** = çalışan çekirdek var, D-29 uyarlaması veya eksik parça var · **eksik** = oynanışta henüz yok · **kaldırılacak** = D-29 ile koddan/sahneden çıkacak.

---

## Asset taramasının yöntemi

Bu dosyadaki asset sayıları 2026-12-19'da `docs/tycoon-pivot` dalında (`5d6576b`) yapılan dosya taramasından gelir; tahmin değildir. Tekrar üretmek için:

1. **Beklenen anahtarlar (kod + SO):** `Assets/_Project/Scripts/**/*.cs` içindeki string sabitlerinden ön eki `ui_, itm_, chr_, card_, icon_, rom_, mg_, bgd_, wrd_, dec_, cut_, map_, dice_, chip_, fx_, necmi_, report_, bg_, button_, star_, kenney_, art_` olanlar ile `Assets/_Project/ScriptableObjects/**/*.asset` içindeki aynı biçimli string alanları toplanır (küçük harfe çevrilir, `.png` atılır). Sonuç: **502 anahtar**.
2. **Diskteki dosyalar:** `Assets/_Project/Art/**` ve `Assets/_Project/Resources/**` altındaki `.png/.jpg` dosyalarının uzantısız adları. Sonuç: **705 dosya, 695 benzersiz ad** (`Resources/DecisionArt` 4 dosyası `Art/Generated` kopyasıdır).
3. **Eşleme:** anahtar diskte birebir varsa "var"; kod anahtarı önek olarak kurup sonek ekliyorsa (örn. `"chr_staff_dealer" + "_0" + n`, `"rom_door_t" + tier + "_a"`) ve diskte o önekle dosya varsa "var (önek)"; `SceneBuilder.FindSprite(ctx, a, b, …)` yedek ad zincirinde başka bir aday karşılanıyorsa "yedek ad". Kalanlar "eksik" sayılır ve tek tek kontrol edilir.
4. **İstek listesi:** `docs/ART_REQUESTS.md` içinde geçen `<anahtar>.png` adları (378 ad) diskle karşılaştırılır.
5. **Modüle atama:** önce dosya adı ön eki (örn. `itm_/rom_` → M04, `chr_staff/chr_customer/chr_guest` → M07, `map_` → M03), sonra anahtarı kullanan dosya (örn. `UI/Street/`, `MiniGames/` → M01). Sokak adları (`street`, `shell`, `highcard`, `operator`, `card_*`, `dice_*`, `chip_*`, `mg_*`) M01'e, yani "D-29 ile gereksiz" sınıfına düşer.

**Toplam sonuç:**

| | Sayı |
| --- | --- |
| Kod/SO anahtarı | 502: 446 var · 20 var (önek) · 5 yedek ad · 31 "eksik" |
| "Eksik" 31'in dağılımı | 21'i M01'de (sokak/oyuncu mini oyunu; D-29 ile gereksiz). Kalan 10'u gerçekte eksik değil: `rom_door_t`, `chr_staff_p` (dinamik önek), `button_bg`, `ui_newspaper_template_a` (eski yedek ad), `ui_g_card_round/dashed_frame/disc/frame/pill` (`UiGameCards` çalışma anında üretiyor), `report_shown` (öğretici tetik kimliği, sprite değil) |
| ART_REQUESTS'te istenip diskte olmayan | **28**: 2'si D-29 ile iptal (`bgd_street_plaza_a`, `card_faces_ai_sheet_a`), 1'inin yerine geçen dosya var (`ui_newspaper_template_a` → `ui_newspaper_blank_a`) → **açık istek 25** |
| D-29 ile doğan yeni ihtiyaç | **16**: 6 müşteri arşetipi + 10 personel rolü için arka ¾ görünüş (diskte arka görünüş yok; M11b) |
| **Toplam eksik asset** | **41** (25 açık istek + 16 yeni) |
| Diskte olup D-29 ile gereksiz kalan | **142** dosya adı (M01 listesi) |

Disk dağılımı (695 ad): M01 142 · M02 30 · M03 14 · M04 163 · M07 39 · M08 43 · M09 5 · M10 256 · M11a/M11b 3 (`fx_venue_*_sheet_a`; coin sayfası M11a'da, diğer ikisi M11b'de kullanılır).

---

## M01 — Sokak ve oyuncu mini oyunlarını kaldırma + kayıt v3 migrasyonu

- **Amaç:** D-29'un "Çıkanlar" listesini koddan, sahneden, prefab'dan, SO'dan ve testten temizlemek; oyunu MainMenu → karakter yaratma → CityMap akışıyla başlatmak ve eski kayıtları v3'e taşımak. Müşteri simülasyonunun kullandığı oturum/odds modelleri korunur.
- **MASTER bölümü:** Özet (D-29 değişenleri); Oyun yapısı ve ilerleme → Akış; Kumar içerikleri kataloğu (D-29 notu); DECISIONS D-29 + ek kararlar.
- **Silinecekler (dosya/klasör):**
  - Sahne: `Assets/_Project/Scenes/Street.unity` (+ `.meta`); `SceneFlow.LoadStreet()` ve `SceneNames.Street` (`Assets/_Project/Scripts/Core/SceneFlow.cs`, `Scripts/Core/Contracts/Enums.cs`); `SceneBuilder.AllScenes` içindeki `"Street"` (`Scripts/Editor/SceneBuilder.cs`).
  - Sokak kodu: `Scripts/Managers/StreetNightController.cs`; `Scripts/Simulation/Street*.cs` (7 dosya: `StreetBetChips`, `StreetCheatTiming`, `StreetGameRules`, `StreetNightCalculator`, `StreetNightFlow`, `StreetSequenceDisplay`, `StreetTimingBarModel`); `Scripts/MiniGames/Street/` (7 dosya); `Scripts/UI/Street/` (7 dosya); `Scripts/UI/MiniGames/Street/StreetNightPanel.cs`; `Scripts/Editor/SceneBuilder.Street.cs`.
  - Oyuncunun masaya oturması: `Scripts/UI/MiniGamePlayerHost.cs`; `Scripts/UI/MiniGames/VisualMiniGameViews.cs`; `Scripts/UI/MiniGames/Shared/` (3 refleks/klavye dosyası); `Scripts/MiniGames/Views/` (9 view); `Scripts/MiniGames/MiniGameVisualPlanner.cs`; `Scripts/MiniGames/ReflexChallengeSession.cs`; `Scripts/Editor/SceneBuilder.MiniGames.cs`; `HudController`'daki host çağrısı (`Scripts/UI/HudController.cs`).
  - Prefab: `Assets/_Project/Prefabs/UI/StreetPlayPanel.prefab`, `Assets/_Project/Prefabs/UI/MiniGameHostPanel.prefab` (ve `SceneBuilder.BuildPrefabs` içindeki iki `SavePrefab` satırı).
  - SO: `ScriptableObjects/Games/high_card.asset`, `shell_game.asset`, `street_craps.asset`; `ScriptableObjects/Milestones/cash_500_street.asset`, `street_cheats_3.asset`. `hi_lo.asset` **kalır** (mekân masası) ama `IsStreetGame` bayrağı kapanır. `first_venue.asset` kilometre taşı olmaktan çıkar, ödülü mekân seçimine taşınır (M02). `ContentAssetGenerator` (`Scripts/Editor/ContentAssetGenerator.cs`) ve `MiniGameDefaults.cs` içindeki sokak tanımları silinir ki `Generate All` onları geri üretmesin.
  - Ayarlar: `Scripts/UI/A11y/A11ySettings.cs` içindeki Cheat/Reflex Assist (`AssistKey`, `AssistLabels`) ve `Scripts/UI/PauseSettingsPanel.cs`'teki satırı.
  - Sözleşme alanları (`Scripts/Core/Contracts/GameState.cs`, `ContentDefinitions.cs`): `StreetState`, `PlayerState.CheatSkill`, `SuccessfulStreetCheats`, `StreetTimesCaught`, `BalanceConfigData.Street*` ve `CityMapUnlockCash`, `StartingCheatSkill`, `RewardCheatSkill`. **Enum değerleri silinmez** (`NightMode.Street = 0`, `GameKind.StreetCraps`, `DebtSource.IOU`, `MilestoneMetric.SuccessfulStreetCheats`, `ReflexKind`): `JsonUtility` enum'u tamsayı yazar; silmek eski kayıtlardaki sayıları kaydırır. `[Obsolete]` ile işaretlenir, `GameState.CurrentMode` varsayılanı `Venue` olur.
  - Sokağa bağlı paylaşılan kod (silinmez, sadeleştirilir): `Scripts/Simulation/NecmiTutorial.cs` (12 sokak referansı), `NarrativeTriggers.cs`, `GoalProgress.cs`, `EventsKeyMaps.cs`, `NightFlow.cs`, `NightSimulator.cs`, `StaffGenerator.cs`, `BuildCityMapService.cs`, `MilestoneEvaluator.cs`, `Scripts/Core/GameStateFactory.cs`, `GameStateValidator.cs`, `Scripts/Managers/NightController.cs`, `Scripts/UI/MainMenuController.cs`, `Scripts/UI/Saves/SaveSlotsPanel.cs`, `Scripts/UI/CareerSummaryPanel.cs`, `Scripts/Debug/AutoPlaySmokeDriver.cs` (227 sokak referansı; duman sürücüsü yeni akışa yeniden yazılır). `Scripts/UI/Effects/MiniGameJuice.cs`, `CoinFlyFx.cs`, `CoinBurst.cs` HUD/gece raporu da kullandığı için **kalır**.
  - Testler: `Assets/_Project/Tests` altında 79 dosyada sokak/oyuncu mini oyun referansı var. **Tümüyle silinecek 16 dosya:** `Tests/EditMode/WP9/` (12 dosya), `Tests/EditMode/RP5/StreetLayoutTests.cs`, `RP5/StreetVisualIntegrationTests.cs`, `UXDEF/IntStreetArtIntegrationTests.cs`, `UXDEF/StreetMiniTableCloseTests.cs`. **Güncellenecek 63 dosya** (örn. `WP1/SaveFileStoreTests.cs`, `WP1/GameStateFactoryTests.cs`, `WP8/NightFlowTests.cs`, `WP7/MilestoneEvaluatorTests.cs`, `UXDEF/NecmiTutorialTests.cs`, `WP5/ShellHudChipWaveTests.cs`, `UXDEF/Fix20ShellDecorTests.cs`, `WP3/ReflexAndOddsTests.cs`, `PlayMode/ClickabilityAuditTests.cs`, `PlayMode/ModalCloseMatrixTests.cs`, `Fakes/FakeContentCatalog.cs`). Liste `grep -rlE "Street|ShellGame|MiniGamePlayerHost|ReflexChallenge|CheatSkill|IsCityMapUnlocked|HighCard|MiniGameVisualPlanner|MiniGameHost" Assets/_Project/Tests` ile yeniden çıkarılır.
- **Başlangıç akışı (MainMenu → CityMap):** `MainMenuController` yeni oyunda karakter yaratma sonrası `SceneFlow.LoadStreet()` yerine `SceneFlow.LoadCityMap()` çağırır; yükleme dallarında (`MainMenuController`, `SaveSlotsPanel`, `NightController`, `CareerSummaryPanel`) "mekân yoksa Street" dalı "mekân yoksa CityMap" olur. `GameStateFactory` yeni oyunda `StartingCash = 3000` (BalanceConfig'ten), `CurrentMode = Venue`, harita kilidi yok.
- **Kayıt v3 migrasyonu (`Scripts/Core/SaveFileStore.cs`):** `SaveSchema.CurrentVersion = 3`; `Migrate1To2` desenindeki gibi statik `Migrate2To3(SaveEnvelope)` yazılır ve kurucuda `RegisterMigration(2, Migrate2To3)` ile kaydedilir. Kurallar (DECISIONS D-29 ek karar 2):
  1. Sokak verileri silinir/varsayılana döner: `Street` alanı boşaltılır, `CheatSkill`, `SuccessfulStreetCheats`, `StreetTimesCaught` sıfırlanır, `Debts` içinden `Source = IOU` kayıtları çıkarılır, `Milestones` içinden `cash_500_street`, `street_cheats_3`, `first_venue` kayıtları çıkarılır.
  2. `ActiveVenueInstanceId` doluysa kayıt kaldığı yerden devam eder (`CurrentMode = Venue`, gece numarası ve kaynaklar aynen).
  3. Mekân yoksa (sokak aşaması): `Resources.Cash = 3000`, gece sayacı `NightNumber = 1`'e döner, `CurrentMode = Venue` öncesi harita akışı, yüklemede CityMap açılır; yani oyuncu $3.000 ile şehir haritasından sıfırdan başlar (DECISIONS D-29 ek karar 2). Mekânı olan kayıtta (kural 2) gece sayacı **korunur**.
  4. Migrasyon sonrası `GameStateValidator` hatasız geçer; migrasyon başarısızsa mevcut davranış korunur (kayıt reddedilir, log yazılır).
- **Asset ihtiyacı:** Yeni asset yok. Bu modüle düşen **139 kod/SO anahtarı** (114 var, 2 önek, 2 yedek ad, 21 eksik — örn. `mg_die_1…6`, `mg_slot_bar`, `chip_stack_500_a`) ve diskte **142 dosya adı** (örn. `bgd_street_corner*`, `itm_street_prop_*`, `card_*` 57 kart yüzü, `mg_*`, `dice_face_*`, `chip_stack_*`, `chr_operator_*`, `ui_shell_cup_*`, `casino_shell_bg`) **D-29 ile gereksizdir**. ART_REQUESTS'teki 2 açık istek (`bgd_street_plaza_a`, `card_faces_ai_sheet_a`) iptal. Dosyalar bu modülde hemen silinmez: önce referanslar kalkar, sonra ayrı bir temizlik paketi `Art/Generated` ve `Art/Cards` altından siler (silmeden önce `ContentAssetGenerator` ve `CREDITS` kayıtları kontrol edilir). Masa üstü yakın plan görünümü ileride istenirse `card_*`/`dice_face_*` yeniden değerlendirilir.
- **Durum:** kaldırılacak.
- **Kabul kriteri:** `grep -rniE "StreetNight|StreetState|CheatSkill|ShellGame|HighCardSession|MiniGamePlayerHost|ReflexChallenge|LoadStreet" Assets/_Project/Scripts` yalnız `[Obsolete]` enum/alan bildirimlerini döndürür; `Street.unity`, `StreetPlayPanel.prefab`, `MiniGameHostPanel.prefab` ve 3 sokak oyunu + 2 sokak kilometre taşı asset'i yoktur; Unity derlemesi 0 hata, EditMode + PlayMode testleri yeşildir; `Rebuild All Scenes` iki kez koşulunca 0 diff verir ve Build Settings'te 4 sahne kalır; yeni oyun MainMenu → karakter → CityMap'e $3.000 ile gelir; elle hazırlanmış üç v2 kaydı (sokakta $450 ve 5. gece → $3.000 ve 1. gece; mekânlı 12. gece → 12. gece; mekânlı + açık IOU) için `SaveFileStoreTests` v3 migrasyon testleri yukarıdaki 4 kuralı doğrular.
- **Bağımlılıklar:** Yok (ilk modül). M02, M05, M06, M09, M11a bunu bekler.

## M02 — Başlangıç akışı ve karakter

- **Amaç:** Karakter yaratma (D-11) ve kıyafet/prestij sistemini D-29'a uydurmak: hileye bağlı attribute ve perk'leri temizlemek, eski kilometre taşı #3 ödülünü (unvan "Arka Oda Sahibi" + açılış gecesi sahnesi) ilk mekân satın alımına bağlamak.
- **MASTER bölümü:** Oyun yapısı → Akış (1. Başlangıç); Karakterler ve attribute'lar → Oyuncu karakteri; D-29 alt karar 2 ve 3.
- **Kapsam:** `Assets/_Project/Scripts/UI/CharacterCreation/`, `Scripts/UI/Wardrobe/`, `Scripts/Simulation/Character*.cs` (8 dosya), `Scripts/Managers/WardrobeManager.cs`, `Scripts/Data/Outfit.cs`, `Scripts/Data/CharacterAppearance.cs`, `Scripts/Data/Perk.cs`, `ScriptableObjects/Outfits/` (24), `ScriptableObjects/Perks/` (6; `perk_daredevil` "Gözü kara" mekân etkisine çevrilir), `ScriptableObjects/CharacterAppearance/`, `Prefabs/UI/CharacterCreationPanel.prefab`, `Prefabs/UI/WardrobeShopPanel.prefab`, `Scripts/Editor/SceneBuilder.MainMenu.cs`, sahne `Scenes/MainMenu.unity`; açılış ödülü için `Scripts/UI/CityMap/CityMapController.cs` ve `Scripts/UI/Narrative/CutscenePlayer.cs`.
- **Asset ihtiyacı:** 36 kod/SO anahtarı (35 var, 1 önek, **0 eksik**); diskte 30 dosya (`chr_player_*` katmanları, `wrd_*` aksesuarlar, `bgd_char_backstage_a`). ART_REQUESTS'te açık istek yok. D-29 ile gereksiz asset yok. Not: `chr_player_face_01…03` 30 KB altındadır (yer tutucu boyutunda olabilir; M12 kalite kapısında kontrol edilir).
- **Durum:** kısmi (sistem çalışıyor; Soğukkanlılık "bahis limiti", hile becerisi ve "Gözü kara" mini oyun etkisi D-29'a göre temizlenmedi; açılış ödülü hâlâ kilometre taşında).
- **Kabul kriteri:** Karakter yaratma ekranında yalnız Karizma / Sokak Zekası / Soğukkanlılık dağıtılır ve tooltip metinleri yalnız mekân etkisi anlatır (hile/bahis kelimesi geçmez); `perk_daredevil` açıklaması ve kodu mekân etkisi uygular (birim test); ilk mekân satın alındığı anda `TitleIds` "Arka Oda Sahibi"yi içerir ve açılış gecesi sahnesi bir kez oynar (EditMode testi + QA karesi); WP10 testleri yeşildir.
- **Bağımlılıklar:** M01.

## M03 — Şehir haritası, taşınma ve rakipler

- **Amaç:** Baştan açık şehir haritasında 1. basamak mekânı seçme/satın alma, sonraki basamaklara taşınma (D-12/D-13) ve rakip sıralamasını (D-14/D-15) çalışır tutmak.
- **MASTER bölümü:** Oyun yapısı → Akış (2–3), Mekân basamakları, Şehir sıralaması.
- **Kapsam:** `Scripts/UI/CityMap/`, `Scripts/Simulation/BuildCityMapService.cs`, `CityMapPins.cs`, `BuildRelocationCalculator.cs`, `Rival*.cs` (4 dosya), `Scripts/Managers/RelocationManager.cs`, `RivalManager.cs`, `Scripts/UI/Rivals/RankingPanel.cs`, `Scripts/Editor/SceneBuilder.CityMap.cs`, `Prefabs/UI/CityMapPanel.prefab`, `Prefabs/UI/RankingPanel.prefab`, `ScriptableObjects/Venues/` (3), sahne `Scenes/CityMap.unity`.
- **Asset ihtiyacı:** 25 kod/SO anahtarı (24 var, 1 önek, 0 eksik); diskte 14 dosya (`map_*`, pin'ler). ART_REQUESTS açık istek **2**: `bg_city_overview_night_a`, `map_pin_locked_a`. D-29 ile gereksiz: yok (harita kilidi kalktığı için `map_pin_locked_a` yalnız "basamak atlanamaz" kilidi için gerekir).
- **Durum:** kısmi (harita, satın alma, taşınma ve sıralama var; `IsCityMapUnlocked`/$500 kapısı M01'de kalkar; D-15 rakip modeli hâlâ onay bekliyor).
- **Kabul kriteri:** Yeni oyunda harita ilk açılışta 3 mahalleyi, yalnız Liman'ı satın alınabilir ve 2–3. basamağı kilitli gösterir; $3.000 ile Liman alınınca nakit $1.500 düşer ve Venue sahnesi açılır; taşınma testleri (`WP4/RelocationCalculatorTests`, `WP4/CityMapServiceTests`, `W2C/RelocationPreviewTests`) yeşil; 7. gece sonunda sıralama paneli 4 satır (oyuncu + 3 rakip) gösterir (QA karesi).
- **Bağımlılıklar:** M01, M02.

## M04 — Mekân inşası ve yerleşim

- **Amaç:** Oda + ızgara yerleştirme, döndürme (D-25: 0/180 = A, 90/270 = A flipX), temizlik/tadilat kapıları, temalar ve mekânın görsel kurulumu.
- **MASTER bölümü:** Mekan inşası, özelleştirme ve işletme (yerleştirme, ölçülebilir özellikler, harap başlangıç, odalar, eşya kataloğu, dekor temaları).
- **Kapsam:** `Scripts/Simulation/Build*.cs` (8 dosya), `GridValidator.cs`, `Venue*.cs` (yerleşim/duvar/dekor planlayıcıları), `Scripts/Managers/BuildManager.cs`, `Scripts/UI/Build/` (`BuildCatalogView`, `BuildPanelController`, `ItemPlacementView`, `PlacementModeController`, `VenuePlacementSync`, `VenueRoomRenderer`), `Scripts/UI/VenueBackgroundView.cs`, `Scripts/Data/Item.cs`, `ItemCatalogDefaults.cs`, `ItemSpriteFiles.cs`, `Room.cs`, `RoomTileSet.cs`, `Renovation.cs`, `Theme.cs`, `Venue.cs`, `ScriptableObjects/Items/` (38), `Rooms/` (9), `Renovations/` (6), `Themes/` (4), `Scripts/Editor/SceneBuilder.Venue.cs`, `SceneBuilder.Build.cs`, `Prefabs/UI/PlanPanel.prefab`, `Prefabs/UI/ThemeSetBadge.prefab`, sahne `Scenes/Venue.unity`, `Art/Generated/Items/`.
- **Asset ihtiyacı:** 103 kod/SO anahtarı (100 var, 2 yedek ad, 1 "eksik" `rom_door_t` = dinamik önek, `rom_door_t1/2/3_a` diskte var → **0 gerçek eksik**); diskte 163 dosya (çoğu `itm_*` ve `rom_*`; ayrıca `bgd_tier*`, `bgd_theme_wall_*`; sokak `itm_street_*` dosyaları M01'de sayılır). ART_REQUESTS açık istek **3**: `rom_stage_curtain_a`, `rom_wall_glass_t2_a`, `rom_wall_glass_t3_a`. D-29 ile gereksiz: `itm_street_*` ve `itm_shell_cup_a` (M01 listesinde sayıldı).
- **`Rebuild All Scenes` notu:** Eşya yerleşimleri sahnede değil `GameState`'tedir ve çalışma anında `VenuePlacementSync` ile kurulur; rebuild onları etkilemez. Ancak Venue sahnesindeki `Grid`, `RoomsRoot`, `ItemsRoot`, `CustomersRoot`, `VenueBackground`, `Global Light 2D`, `Main Camera`, `Canvas` kökleri her rebuild'de silinip koddan yeniden kurulur; bu köklerin altına **elle** konan dekor, ışık veya konum ayarı kaybolur (ayrıntı M12).
- **Durum:** kısmi (sistem ve testler var; 3 oda parçası eksik; Plan dışı fazda yerleştirme kapalı — canlı yerleştirme M06'nın işidir).
- **Kabul kriteri:** WP4 + RP1 + `WP8/VenueDepthSortingTests` testleri yeşil; QA karesinde 3 basamağın her birinde 4 temanın duvar/zemin seti ve 0/90/180/270 döndürmede doğru sprite (A / A flipX) görünür; açık 3 oda parçası teslim edilip M12 kalite kapısından geçer ya da kabul edilmiş yer tutucuyla işaretlenir; `Rebuild All Scenes` ×2 = 0 diff.
- **Bağımlılıklar:** M01, M12 (yeni sanat girişi için), M11a (satın alma/yerleştirme efekti ve buton tween'leri).

## M05 — Gece simülasyonu ve ekonomi

- **Amaç:** Dört fazlı gece makinesi, müşteri simülasyonu (odds modelleri + bot politikası), beş gider kalemli rapor, ısı/baskın ve pasif mekân hesabını D-29 başlangıç ekonomisine ($3.000) göre doğrulamak.
- **MASTER bölümü:** Çekirdek döngüler; Mekan yönetimi ve ekonomi (gece formülleri, ısı, hile/rigging, para/borç); Bir oyunun dengesi nasıl kurulur.
- **Kapsam:** `Scripts/Simulation/NightSimulator.cs`, `NightFlow.cs`, `EconomyCalculator.cs`, `EconomyBalanceDefaults.cs`, `CustomerSpawner.cs`, `PassiveVenueSimulator.cs`, `PassiveVenueReportLines.cs`, `VenueSnapshotCalculator.cs`, `SeedMixer.cs`, `SystemRandomSource.cs`; `Scripts/MiniGames/*Session.cs` + `MiniGameOddsModels.cs` (müşteri tarafı, mekân oyunları); `Scripts/Managers/NightController.cs`; `Scripts/Data/BalanceConfig.cs`, `GameType.cs`, `CustomerArchetype.cs`; `ScriptableObjects/BalanceConfig.asset`, `Games/` (9 mekân oyunu), `CustomerArchetypes/` (6); `docs/BALANCE.md`; `tools/balance/` (`night_sim.py`, `balance_config.py`, `example_night.py`, `minigames_mc.py`).
- **Asset ihtiyacı:** Yok (hesap modülü; görsel karşılıkları M04/M07/M11a/M11b'de).
- **Durum:** tamam (D-29 ayarı eksik): formüller, Monte Carlo ve D-03 örnek gecesi testli. Eksik olan: `StartingCash` 200 → 3000 (`BalanceConfig.asset`, `ContentDefinitions.cs` varsayılanı, `BALANCE.md` §1), `BALANCE.md` §3 sokak bölümünün "D-29 ile geçersiz" işaretlenmesi, §13 tempo simülasyonunun $3.000 ile yeniden koşulması, §16.3 sokak alanlarının kaldırılması. Bu, D-29 ek karar 1'in takip işidir.
- **Kabul kriteri:** `night_sim.py` 200 koşuda $3.000 başlangıçla: 1. gece Liman + Hi-Lo masası açılabilir, ilk 3 gecede iflas oranı %0, 2. basamağa medyan taşınma 18–24. gece, 3. basamağa 34–40. gece; sonuçlar `BALANCE.md` §13'e tabloyla yazılır; `BalanceConfig.asset` ve DTO varsayılanı aynı değeri taşır; WP2 + WP3 Monte Carlo testleri yeşil.
- **Bağımlılıklar:** M01 (sokak alanları kalkmış olmalı).

## M06 — Gece fazı aktif yönetimi (D-29 karar 1)

- **Amaç:** Mini oyunların boşalttığı 60–90 sn'lik Open fazını üç etkileşimle doldurmak: (1) anlık olaylara tıklayarak müdahale, (2) personeli sürükle-bırak ile olaya/bölgeye yönlendirme, (3) gece akarken canlı yerleştirme/taşıma/kalite yükseltme ve masa kuralı/RTP değişikliği.
- **MASTER bölümü:** Çekirdek döngüler (Faz 2 maddeleri); Olay sistemi → Anlık olaylar; D-29 alt karar 1.
- **Kapsam:** `Scripts/Managers/NightController.cs`, `EventManager.cs`, `BuildManager.cs`, `StaffManager.cs`; `Scripts/UI/InstantEventBar.cs`, `InstantEventCard.cs`; `Scripts/UI/Build/PlacementModeController.cs` (şu an `CurrentPhase != Plan` iken yerleştirmeyi iptal ediyor), `StaffView.cs`, `CustomerView.cs`, `VenueCrowdController.cs`, `VenueStatusBalloonView.cs`; `Scripts/Simulation/EventsLifecycle.cs`, `EventsEffectApplier.cs`, `StaffModifiers.cs`; `ScriptableObjects/Events/` (13 anlık olay: `instant_*`); `Prefabs/UI/InstantEventBar.prefab`, `Prefabs/UI/HudPanel.prefab`.
- **Asset ihtiyacı:** 13 anlık olayın 13 ikonu diskte (`icon_ai_event_*`, 0 eksik). Yeni ihtiyaç: sürükleme hedef işareti ve personel "görevde" rozeti — kodla çizilen UI (UiGameCards/UiTheme) ile karşılanır, yeni sprite istenmez. "Polis devriyesi yaklaşıyor" olayı ve görseli **ertelendi** (D-29 ek karar 3); bu modül yalnız mevcut `instant_plainclothes_officer_spotted` ile çalışır.
- **Durum:** eksik. Var olan: anlık olaylar listeden tıklanarak çözülebiliyor (`EventManager.ResolveInstantAction`, `InstantEventBar`) ve tırmanma (K41) çalışıyor. Yok olan: olay ikonunun **sahnede** (müşterinin/makinenin üstünde) tıklanması, personel sürükle-bırak (`Scripts` altında hiçbir `IDragHandler` yok), Open fazında yerleştirme/kural değişikliği.
- **Kabul kriteri:** Open fazında (1) sahnedeki her anlık olay ikonu tıklanınca `ResolveInstantAction` çağrılır ve ikon kaybolur; (2) bir fedai/garson/teknisyen/temizlikçi ilgili olayın üstüne sürüklenince olay o personelin rolüyle `AutoHandledBy` olarak kapanır ve personel sahnede hedefe yürür; (3) Open fazında eşya alınıp yerleştirilebilir, taşınabilir, kalite yükseltilebilir, masa kuralı/RTP değiştirilebilir; bedel Plan fazıyla aynıdır ve değişiklik bir sonraki dilimin hesabına girer (EditMode testi: aynı seed'de dilim 2'de eklenen masa dilim 3 gelirine yansır); 1x/2x/3x/duraklat'ta üç etkileşim de çalışır; karar kartı açıkken etkileşimler kilitlidir; QA duman testinde her etkileşim için kare + log vardır; playtest'te "gece fazında sıkıldım" işareti gece başına 1/5'in altında (MASTER P3).
- **Bağımlılıklar:** M01, M04 (yerleştirme), M05 (dilim hesabı), M11a (olay ikonu pop-in'i, uçan para/"+$" ve tıklama sesi bu yardımcılarla yapılır), M07 (personel görünümü yürüyüş hedefi için; paralel ilerleyebilir).

## M07 — Personel ve müşteriler

- **Amaç:** 10 personel rolünün işe alımı, moral/yorgunluk/izin ve gizli özellikleri ile 6 müşteri arşetipinin sahnedeki görünüşü ve davranışı.
- **MASTER bölümü:** Mekan inşası → Personel; Karakterler → Müşteri arşetipleri, Isı ve müşteri güveni.
- **Kapsam:** `Scripts/Simulation/Staff*.cs` (4 dosya), `CustomerSpawner.cs`, `VenueCrowdPlanner.cs`; `Scripts/Managers/StaffManager.cs`; `Scripts/UI/Staff/StaffPanel.cs`, `Scripts/UI/Build/StaffView.cs`, `CustomerView.cs`, `VenueCrowdController.cs`; `Scripts/UI/Effects/CrowdLife.cs`, `StaffLife.cs`; `Scripts/Editor/VenueCrowdSpriteBinder.cs`; `Scripts/Data/StaffRole.cs`, `CustomerArchetype.cs`; `ScriptableObjects/StaffRoles/` (10), `CustomerArchetypes/` (6); `Prefabs/UI/StaffPanel.prefab`.
- **Asset ihtiyacı:** 41 kod/SO anahtarı (30 var, 10 önek — `chr_staff_<rol>` + `_0n` dinamik, 1 "eksik" `chr_staff_p` = poz öneki → **0 gerçek eksik**); diskte 39 dosya (`chr_staff_*` 22, `chr_customer_*` 8, `chr_guest_p11/p12_*` 9). ART_REQUESTS açık istek **9**: `chr_customer_whale_sit_01`, `chr_guest_01…08` (P11/P12 poz setleri bunların bir kısmını karşılıyor olabilir; teslim paketi açılmadan önce Art Director ile teyit edilir). Arka ¾ görünüşler (16 sprite) M11b'dedir. D-29 ile gereksiz: `chr_operator_craps_01`, `chr_operator_shell_01` (M01).
- **Durum:** kısmi (sistem ve kalabalık yaşamı var; 4 yönlü görünüş ve personelin olaya yürümesi yok).
- **Kabul kriteri:** WP5 + RP5 kalabalık testleri yeşil; QA karesinde her basamakta 10 rolün işe alınabilen alt kümesi ve 6 arşetip sahnede ayırt edilebilir sprite ile görünür (Hileci ve Sivil Polis 2. basamaktan, Balina 3. basamaktan); personel panelinde izin işareti yorgunluğu sıfırlar (birim test); açık 9 istek teslim edilir ya da "P11/P12 ile karşılandı" diye ART_REQUESTS'te kapatılır.
- **Bağımlılıklar:** M01, M12, M11a (yürüyüş sallanması ve ortak tween'ler).

## M08 — Olaylar ve anlatı

- **Amaç:** 13 anlık + 34 karar olayının havuz/koşul/etki zinciri, karar kartı görselleri ve Kara Necmi'nin danışman rolü (öğretici, gece raporu yorumu, portre duyguları, "Kara Necmi'nin dersi" 1+ basamakta), gazete/telefon/ara sahne.
- **MASTER bölümü:** Olay sistemi; Tekrar eden karakterler; Dünya, anlatım ve sorumluluk; D-29 alt karar 3.
- **Kapsam:** `Scripts/Simulation/Events*.cs` (11 dosya), `NarrativeTriggers.cs`, `NecmiTutorial.cs`; `Scripts/Managers/EventManager.cs`; `Scripts/Editor/EventContentImporter.cs`; `Scripts/UI/DecisionEventCard.cs`, `Scripts/UI/Narrative/` (5 dosya), `Scripts/UI/Tutorial/TutorialController.cs`; `Scripts/Data/EventCard.cs`; `ScriptableObjects/Events/` (47); `Resources/DecisionArt/`; `Prefabs/UI/DecisionEventCard.prefab`, `NarrativeDirectorPanel.prefab`, `NewspaperPanel.prefab`, `PhoneCallPanel.prefab`, `CutscenePanel.prefab`.
- **Asset ihtiyacı:** 53 kod/SO anahtarı (50 var, 1 önek, 2 "eksik": `report_shown` öğretici tetik kimliği, `ui_newspaper_template_a` eski yedek ad → **0 gerçek eksik**); diskte 43 dosya (portreler, `necmi_emotion_*`, `cut_*`, `dec_*`, `icon_ai_event_*`). ART_REQUESTS açık istek **8** karar kartı görseli: `dec_bouncer_confrontation_a`, `dec_debt_collector_a`, `dec_health_inspector_a`, `dec_journalist_a`, `dec_police_raid_a`, `dec_rival_venue_a`, `dec_thief_caught_a`, `dec_vip_customer_a` (şu an `dec_placeholder_detective` + `dec_fallback_backdrop` yedeğiyle gösteriliyor); `ui_newspaper_template_a` istek listesinde açık ama yerini `ui_newspaper_blank_a` aldı → kapatılır. D-29 ile gereksiz: dayak ara sahnesi ve sokak öğretici görselleri (M01 sayımında).
- **Durum:** kısmi (olay ve anlatı altyapısı tam; `NecmiTutorial` adımları sokak akışına göre yazılı, "Kara Necmi'nin dersi" basamak koşulu ve 8 karar görseli eksik).
- **Kabul kriteri:** `NecmiTutorial` adımları CityMap → mekân seçimi → temizlik → ilk masa → ilk gece → rapor sırasını izler ve sokak adımı içermez (`UXDEF/NecmiTutorialTests` güncellenmiş hâliyle yeşil); 47 olayın hiçbiri `NightMode.Street` koşulu taşımaz (`CatalogValidator` uyarısız); 8 karar görseli teslim edilip M12 kapısından geçer ya da yer tutucu kabulü ART_REQUESTS'e yazılır; WP6 + W3 testleri yeşil.
- **Bağımlılıklar:** M01, M06 (anlık olay etkileşimi), M12.

## M09 — İlerleme, borç ve oyun sonu

- **Amaç:** Yeniden numaralanan 11 kilometre taşı, unvanlar, banka/tefeci borcu ve haciz (D-16), baskın sonu, 60. gece kariyer özeti ve kayıt slotları.
- **MASTER bölümü:** Hedefler: kilometre taşları; Oyun sonu; Başarısızlık; Para, borç ve kredi.
- **Kapsam:** `Scripts/Simulation/Milestone*.cs` (3 dosya), `GoalProgress.cs`, `Debt*.cs`; `Scripts/Managers/MilestoneManager.cs`, `DebtManager.cs`, `SaveManager.cs`; `Scripts/Core/SaveFileStore.cs` (v3 migrasyonu M01'de); `Scripts/UI/CareerSummaryPanel.cs`, `ObjectivesCardView.cs`, `Scripts/UI/Saves/SaveSlotsPanel.cs`; `Scripts/Data/Milestone.cs`; `ScriptableObjects/Milestones/` (14 → 11); `Prefabs/UI/CareerSummaryPanel.prefab`, `SaveSlotsPanel.prefab`; sahne `Scenes/CareerSummary.unity`.
- **Asset ihtiyacı:** 5 kod/SO anahtarı (5 var, 0 eksik); diskte 5 dosya. ART_REQUESTS açık istek **1**: `ui_ms_medals_sheet_a`. D-29 ile gereksiz: yok.
- **Durum:** kısmi (sistem çalışıyor; kilometre taşı sırası ve metinleri eski 14'lü tabloya göre; `GoalProgress` HUD hedefi hâlâ "$500 harita" eşiğini biliyor).
- **Kabul kriteri:** `ScriptableObjects/Milestones/` içinde MASTER tablosundaki 11 kilometre taşı vardır ve sıra/eşik/ödül tabloyla birebir aynıdır (`WP7/MilestoneEvaluatorTests` tabloyu satır satır doğrular); HUD hedef kartı 1. gecede yeni #1 kilometre taşını (mekânı temizle ve ilk tadilatı yap) gösterir; haciz ve baskın sonları kariyer özetini erken açar (EditMode testleri); 60. gece özeti bir kez gösterilir; kayıt slotları v3 kaydı yükler.
- **Bağımlılıklar:** M01, M02.

## M10 — Arayüz, HUD ve erişilebilirlik

- **Amaç:** 5 kaynaklı HUD (D-02), Plan paneli, gece raporu, toast/modal kuyruğu, ana menü, duraklat/ayarlar ve erişilebilirlik (metin boyu, hareket azaltma, renk körlüğü, odak gezinmesi); 1920×1080 ve 1280×720 (D-17).
- **MASTER bölümü:** Görsel stil, motor ve teknik temel; Tasarım hedefleri (P6 hedef görünürlüğü).
- **Kapsam:** `Scripts/UI/HudController.cs`, `HudLayout.cs`, `HudTextFormatter.cs`, `PlanPanelController.cs`, `PlanPanelSkin.cs`, `NightReportPanel.cs`, `ToastView.cs`, `PauseSettingsPanel.cs`, `MainMenuController.cs`, `UiGameBits.cs`, `UiGameCards.cs`, `UiLookup.cs`, `VenueChromeVisibility.cs`, `Scripts/UI/Theme/`, `Scripts/UI/A11y/`; `Scripts/Editor/SceneBuilder.cs`, `SceneBuilder.Hud.cs`, `SceneBuilder.Modals.cs`, `SceneBuilder.MainMenu.cs`, `UiSpriteImportPostprocessor.cs`; `Prefabs/UI/` (HUD, Plan, rapor, toast, menü, duraklat); `Art/UI/`, `Art/KenneyUI/`, `Art/Icons/`, `Art/Fonts/`.
- **Asset ihtiyacı:** 96 kod/SO anahtarı (84 var, 5 önek, 1 yedek ad, 6 "eksik": `button_bg` eski yedek ad, `ui_g_card_round/dashed_frame/disc/frame/pill` `UiGameCards` tarafından çalışma anında üretiliyor → **0 gerçek eksik**); diskte 256 dosya. ART_REQUESTS açık istek **2**: `ui_rep_decor_set_a`, `ui_report_room_illustration_a`. D-29 ile gereksiz: Cheat/Reflex Assist ayar satırının görselleri yoktur (yalnız metin), sokak HUD çipleri M01'de sayıldı.
- **Durum:** kısmi (HUD/paneller ve A11y dalgaları birleşik; sokak hedef metinleri ve Cheat/Reflex Assist kaldırılacak; QA18 görsel bulguları açık).
- **Kabul kriteri:** HUD'da 5 kaynak + gece/faz + hız kontrolleri 1920×1080 ve 1280×720'de kırpılmadan görünür (QA karesi, `UIS/ModalChromeClippingTests` yeşil); Ayarlar'da Cheat/Reflex Assist yoktur; hiçbir UI metninde "street", "cheat skill", "$500 map" geçmez (`grep` + EditMode metin testi); `PlayMode/ClickabilityAuditTests` ve `ModalCloseMatrixTests` yeşil; QA_EXIT_CRITERIA 1–11 maddeleri bu modül için işaretlenir.
- **Bağımlılıklar:** M01, M06 (gece fazı UI'ı), M09 (hedef kartı), M11a (HUD yukarı sayan sayaç ve buton sıkışma/zıplama tween'leri).

## M11a — Juice temeli (tween, para akışı, temel ses)

- **Amaç:** Oyun hissini erkenden ve ucuza kurmak (oyuncunun/ekibin en büyük şikâyeti oyun hissi): ortak tween yardımcıları (buton sıkışma/zıplama, panel/kart pop-in; PrimeTween kurulu), masadan HUD nakit çipine uçan para ve uçan "+$X" yazısı, yukarı sayan sayaç, eşya satın alma/yerleştirme efekti, temel SFX (D-19) ve kodla müşteri/personel yürüyüş sallanması (bob/sway; yeni asset gerektirmez). Sonraki modüller (M04, M06, M07, M10) yeni efekt yazmaz, bu yardımcıları çağırır. **Kesilemez.**
- **MASTER bölümü:** Görsel stil; Amaçlanan oyuncu deneyimi; `docs/FULL_GAME_ROADMAP.md` B1–B9, C5; `docs/FEEL_PASS_TIER1.md`; `docs/qa/GAME_FEEL_PX_STANDARD.md`.
- **Kapsam:** `Scripts/UI/Effects/` içinden `UiPopTween`, `UiPanelTween`, `UiCardLift`, `NumericPop`, `CoinFlyFx`, `CoinBurst`, `CrowdLife`, `StaffLife`, `MiniGameJuice` (yalnız HUD/gece raporu kullanan kısmı); `Scripts/UI/Build/CustomerView.cs`, `StaffView.cs` (yalnız bob/sway); `Scripts/UI/Build/ItemPlacementView.cs` (satın alma/yerleştirme efekti bağlantısı); `Scripts/Managers/AudioManager.cs`, `UiButtonSound.cs`; `Audio/SFX/`, `Audio/Kenney/`.
- **Asset ihtiyacı:** Yeni asset yok. Kullanılan: `fx_venue_coin_sheet_a` (diskte); ses için 214 dosyanın `Audio/SFX` (157) ve `Audio/Kenney` (55) kısmı. Müzik D-19 gereği backlog'dadır. D-29 ile gereksiz: mini oyun masa yakın plan juice'u (`MiniGameJuice`'un yalnız oyuncu host'una ait kısmı; M01'de kalkar).
- **Durum:** kısmi (tween/coin/numeric pop/idle bob/waddle bileşenleri var; ortak yardımcı API'si, her gelir diliminde para akışı, satın alma/yerleştirme efekti ve tutarlı SFX bağlantısı yok).
- **Kabul kriteri:** Tüm butonlar basılınca sıkışıp geri zıplar ve tık sesi çalar; paneller/kartlar pop-in ile açılır (ortak yardımcıdan; EditMode testi tween süre/ölçek değerlerini doğrular); her masa gelir dilimi sonunda masadan HUD nakit çipine uçan para + "+$X" görünür ve HUD nakit sayacı yukarı sayarak hedef değere ulaşır; eşya satın alınıp yerleştirilince efekt + ses oynar; yürüyen müşteri/personelde bob genliği 2–4 px, durunca sıfırlanır; "Reduce Motion" açıkken sallanma/zıplama kapanır ve sayaç anında hedef değeri gösterir; QA kare dizisi (en az 3 kare/sn) ve `UIS/JuiceFeedbackMathTests`, `UXDEF/UiG4JuiceTests` yeşil.
- **Bağımlılıklar:** M01 (`MiniGameJuice`'un oyuncu host kısmı kalkmış olmalı), M05 (gelir dilimi olayları; sırada önce biter). M04, M06, M07, M10 bunu bekler.

## M11b — Juice ileri (arka ¾ görünüş, partikül, cila)

- **Amaç:** M11a temelinin üstüne ileri cila: 4 yönlü müşteri/personel görünüşü (ön ¾ + arka ¾ + flipX), partiküller, büyük kazanç/jackpot anı, ortam katmanı ve ek ışık/atmosfer efektleri. **Zaman yetmezse ilk kesilecek kısım budur** (kesme sırası 1).
- **MASTER bölümü:** Görsel stil; Amaçlanan oyuncu deneyimi; `docs/FULL_GAME_ROADMAP.md` B1–B9, C5; `docs/FEEL_PASS_TIER1.md`; `docs/qa/GAME_FEEL_PX_STANDARD.md`.
- **Kapsam:** `Scripts/UI/Build/CustomerView.cs`, `StaffView.cs` (yön → sprite/flip seçimi); `Scripts/Editor/VenueCrowdSpriteBinder.cs`; `Scripts/UI/Effects/` içinden `TableLifeFx`, `VenueNightFx`, `TierLightRig`, `LightFlicker`, `AmbientHaze`, `ScreenVignette`, `RainOverlay`, `PoliceStrobeOverlay`; `Scripts/Simulation/VenueNightFxPlanner.cs`; `Audio/Ambience/`.
- **Asset ihtiyacı:** `fx_venue_betslip_sheet_a`, `fx_venue_light_pulse_sheet_a` (diskte). **Yeni ihtiyaç 16 sprite:** 6 müşteri arşetipi + 10 personel rolü için **arka ¾** görünüş (diskte arka görünüş yok; mevcut `chr_customer_*`/`chr_staff_*` ön ¾ kabul edilir; diğer iki yön flipX). Bu istek ART_REQUESTS'e M12 kalite kapısı kurulduktan sonra eklenir. Ses: `Audio/Ambience` 2 dosya.
- **Durum:** kısmi (tier ışık rig'i ve sprite sheet efektleri var; arka ¾ görünüş ve yöne göre sprite seçimi yok; partikül sistemi (`ParticleSystem`) kullanılmıyor).
- **Kabul kriteri:** Hareket eden her müşteri/personel hareket yönüne göre 4 görünümden birini gösterir (yukarı-sol/yukarı-sağ = arka ¾ ± flipX, aşağı-sol/aşağı-sağ = ön ¾ ± flipX; EditMode testi yön → sprite/flip eşlemesini doğrular); jackpot olayında ışık + partikül + ses 1,5 sn içinde biter; "Reduce Motion" açıkken ekran sarsıntısı ve partikül patlamaları kapanır; QA kare dizisi (en az 3 kare/sn) yeşil; M11a kabul kriterleri gerilemez.
- **Bağımlılıklar:** M11a (temel yardımcılar), M07 (görünüm bileşenleri), M12 (arka ¾ sprite'ların normalizasyonu), M06 (gece olay anları).

## M12 — Sanat hattı normalizasyonu

- **Amaç:** D-25 kararıyla (tüm oyun görselleri Nano Banana 3; 3D render yalnız kılavuz; eşyalar 2 yönlü) gelen teslimleri tek kurala bağlamak: boyut/pivot/PPU/palet normalizasyon scripti, otomatik kalite kapısı, ortak 2D ışık ve color grading. Sonraki modüllerin sanat paketleri bu hattan geçer.
- **MASTER bölümü:** Görsel stil, motor ve teknik temel → Görsel stil; DECISIONS D-24 (lisans/CREDITS), D-25; `docs/ART_REQUESTS.md` STYLE BLOCK v3; `docs/ASSET_SOURCES.md`; `docs/agents/art_director_pipeline_qa.md`.
- **Kapsam:** `tools/art/process_delivery.py` (mevcut teslim işleyici: anahtarlama, kırpma, yer tutucu tuvaline oturtma, pivot sözleşmesi) ve `tools/art/test_process_delivery.py`; `tools/placeholders/make_placeholders.py`; `Scripts/Editor/ItemSpriteImportPostprocessor.cs` (eşyalar PPU 128, pivot `pivots.json`'dan), `UiSpriteImportPostprocessor.cs`, `ContentAssetGenerator.cs` ("Configure Import Settings"); `Assets/_Project/Settings/` (`HouseEdge2DRenderer.asset`, `HouseEdgeURP2D.asset`, `SpriteLitDefault.mat`); `Assets/DefaultVolumeProfile.asset`; `Scripts/Editor/SceneBuilder.cs` (`CreateGlobalLight`); `Scripts/UI/Effects/TierLightRig.cs`; `Art/Generated/`, `Art/Generated/Items/`.
- **`Rebuild All Scenes` bulgusu (bu modülün kuralı):**
  - `House Edge > Build > Rebuild All Scenes` (`SceneBuilder.cs`, `RebuildAllScenes`) önce `BuildPrefabs` ile `Prefabs/UI/` altındaki 22 UI prefab'ının tamamını koddan yeniden üretir. `StableIdYaml` yalnız yerel fileID'leri eski dosyayla eşler (override referansları bayatlamasın diye); **değerler koddan gelir**, prefab'a Inspector'dan elle yapılan her değişiklik bir sonraki rebuild'de silinir.
  - Ardından `BuildScene` her sahnede `Canvas`, `EventSystem`, `Systems`, `Audio`, `GameSession`, `Main Camera`, `Global Light 2D`, `Grid`, `RoomsRoot`, `ItemsRoot`, `CustomersRoot`, `VenueBackground`, `StreetBackground`, `StreetSet` köklerini **silip koddan yeniden kurar**. Bu köklerin altındaki elle yerleşim, ışık rengi/şiddeti, kamera ayarı ve sahne seviyesindeki prefab override'ları kaybolur. Başka adla açılmış kökler korunur. Mekân eşyaları `GameState`'ten çalışma anında kurulduğu için etkilenmez.
  - `Global Light 2D` her rebuild'de varsayılan ayarla oluşturulur (`CreateGlobalLight`); projede `Volume`/color grading kullanan kod yoktur. Bu yüzden ortak ışık ve color grading **ya SceneBuilder kodunda** (tercih) **ya da rebuild'in silmediği bir kök/asset'te** (örn. `Settings/` altında bir Volume Profile + rebuild'in eklediği `Volume` bileşeni) tanımlanmalıdır; Inspector'dan elle ayarlamak kalıcı değildir.
  - `House Edge > Setup > Sahneleri Kur` (`ProjectSetup.cs`, `CreateScenes`) 5 sahneyi boş olarak yeniden yaratır; proje kurulumu dışında **çalıştırılmamalıdır**.
  - Kural: elle sahne/prefab düzenlemesi yapılmaz; yerleşim değişikliği ilgili `SceneBuilder.*.cs` partial'ında ya da veri (SO/JSON) olarak yapılır ve `Rebuild All Scenes` ×2 = 0 diff ile doğrulanır.
- **Asset ihtiyacı:** Bu modülün kendi asset'i yoktur; çıktı, tüm modüllerin asset'leri için tek bir normalizasyon ve kapı sözleşmesidir: kategori başına hedef tuval boyutu, pivot (ayak tabanı / merkez), PPU (eşya 128; karakter/oda için tek değer sabitlenir), palet (STYLE BLOCK v3 renk listesi) ve ışık. Kalite kapısının ilk girdisi: 41 eksik asset (25 açık istek + 16 arka ¾) ve 30 KB altındaki 3 yer tutucu boyutlu `chr_player_face_0n`.
- **Durum:** kısmi (`process_delivery.py` teslim başına anahtarlama/kırpma/pivot yapıyor, eşya importer'ı PPU ve pivotu sabitliyor; ortak palet normalizasyonu, karakter/oda için tek PPU, otomatik "geçti/kaldı" raporu, ortak 2D ışık ve color grading yok).
- **Kabul kriteri:** Tek komut (`python tools/art/process_delivery.py ...` ya da yeni eşdeğeri) bir teslim ZIP'ini işler ve her dosya için boyut, pivot, PPU, alfa kenarı, palet sapması (STYLE BLOCK paletine ΔE ortalaması eşik altı) ve ad sözleşmesi kontrollerini "PASS/FAIL" satırıyla `docs/qa/` altına rapor eder; testleri (`tools/art/test_process_delivery.py`) yeşil; Venue sahnesinde ortak Global Light 2D + color grading SceneBuilder kodundan kurulur ve `Rebuild All Scenes` ×2 = 0 diff verir; 3 basamağın QA karesinde karakter, eşya ve arka plan aynı ışık/renk dilindedir (Art Director ajanı değerlendirmesi `docs/qa/` altında).
- **Bağımlılıklar:** Yok (M01'den sonra başlar ki sokak asset'leri kapıya girmesin). M04, M07, M08, M11b'nin sanat paketleri bunu bekler (M11a yeni asset gerektirmez).

---

## İş sırası

Bugün 19 Aralık 2026 (Cumartesi); teslim 10 Ocak 2027 23:59 → **23 takvim günü**. Süreler tek kişilik ekip (D-22) + taze alt ajan modeline göre kabaca verilmiştir; her modülün sonunda ayrı QA ajanı kabul kriterini doğrular.

| Sıra | Modül | Tarih | Süre | Gerekçe |
| --- | --- | --- | --- | --- |
| 1 | M01 Sokak kaldırma + kayıt v3 | 19–21 Ara | 3 gün | Her modül bu temizliği bekler; sokak kodu kalırsa diğer modüllerin testleri ve kabul kriterleri iki akışı birden taşır. |
| 2 | M02 Başlangıç ve karakter | 22 Ara | 1 gün | Yeni akışın ilk 5 dakikası; açılış ödülü M03/M09'u besler. |
| 3 | M05 Gece simülasyonu ve ekonomi | 23 Ara | 1 gün | $3.000 başlangıçla tempo doğrulanmadan M06/M09 dengesi tartışılamaz (D-29 ek karar 1 takibi). |
| 4 | M12 Sanat hattı normalizasyonu | 24–25 Ara | 2 gün | Sanat üretimi modül modül ilerleyecek; kapı ve ortak ışık önce kurulmazsa her teslim yeniden elden geçer. Teslim paketleri bu tarihten sonra paralel üretilebilir. |
| 5 | M11a Juice temeli | 26 Ara | 1 gün | Oyuncunun/ekibin en büyük şikâyeti oyun hissi; temel ucuzdur ve yeni asset istemez. Sonraki modüller (M04, M06, M07, M10) bu yardımcıları kullanır; sonradan eklenirse her modül yeniden elden geçer. |
| 6 | M04 Mekân inşası ve yerleşim | 27 Ara | 1 gün | Büyük kısmı hazır; canlı yerleştirmeden (M06) önce sağlam taban; satın alma/yerleştirme efekti M11a'dan gelir. |
| 7 | M06 Gece fazı aktif yönetimi | 28 Ara–1 Oca | 5 gün | D-29'un asıl yeni oynanışı; en riskli ve en büyük modül, zaman tamponu bırakmak için ortada. |
| 8 | M07 Personel ve müşteriler | 2–3 Oca | 2 gün | M06'daki personel yönlendirmeyi görsel olarak tamamlar; sanat paketi M12'den geçer. |
| 9 | M08 Olaylar ve anlatı | 4 Oca | 1 gün | Öğretici yeni akışa göre yeniden yazılır; karar görselleri gelirse bağlanır. |
| 10 | M09 İlerleme, borç ve oyun sonu | 5 Oca | 1 gün | 11 kilometre taşı ve oyun sonu; "başı ve sonu olan oyun" kabulü için şart. |
| 11 | M03 Şehir haritası, taşınma, rakipler | 6 Oca | 1 gün | Çekirdeği çalışıyor; yalnız D-29 uyarlaması ve 2 görsel. |
| 12 | M10 Arayüz, HUD, erişilebilirlik | 7 Oca | 1 gün | Son metin/yerleşim cilası çekirdek modüller bittikten sonra bir kez yapılır (M11b UI metni/yerleşimi değiştirmez). |
| 13 | M11b Juice ileri | 8 Oca | 1 gün | Arka ¾ görünüş, partikül ve ek cila; sanat teslimine bağlı. Sonda durur ki zaman yetmezse kesilmesi başka modülü etkilemesin. |
| — | Tampon: tam QA turu, build + zip (Release Manager), teslim | 9–10 Oca | 2 gün | `AGENTS.md` QA turu 5 adım; exit kriter 12 (insan oynanışı). |

**Zaman yetmezse kesme sırası:**

1. **M11b** tümüyle kesilir: arka ¾ görünüş (16 sprite), partiküller ve ek cila yapılmaz; oyun M11a temeliyle (tween, para akışı, sayaç, bob/sway, temel ses) teslim edilir.
2. **M10 cilası** daraltılır: yalnız sokak metinleri ve Cheat/Reflex Assist kaldırılır, görsel QA bulguları backlog'a yazılır.
3. **M03'ün 3. basamak/rakip cilası** (D-15 nihai modeli, `bg_city_overview_night_a`) backlog'a kalır; basit rakip modeli ve mevcut harita görseliyle teslim edilir.
4. Son çare olarak **M06'nın sürükle-bırak etkileşimi** "personele tıkla → hedefe tıkla" biçimine indirilir (aynı işlev, daha az UI işi). M06'nın üç etkileşimi D-29 ile Dalga 1 çekirdeğidir; tümden kesilmez.

**Kesilmeyecekler:** M01, M02, M05, M06 (çekirdek), M09 (oyun sonu), M11a (oyun hissi temeli; sonraki modüller onu kullanır), M12'nin kalite kapısı (yoksa gelen sanat oyuna giremez).

## Açık sorular

1. "Polis devriyesi yaklaşıyor" ayrı anlık olay olacak mı? (D-29 ek karar 3 ile ertelendi; M06 bu olay olmadan kabul edilir.)
2. `chr_guest_01…08` istekleri P11/P12 poz setleriyle karşılanmış sayılıp ART_REQUESTS'te kapatılabilir mi? (M07 kabulünden önce Art Director teyidi.)

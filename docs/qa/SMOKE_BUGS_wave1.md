# House Edge — Dalga 1 Play Duman Testi Bug Listesi (Entegrasyon 2)

- Tarih: 2026-12-14, dal: `integration/wave1-playable` (main @ 39d5ce8)
- Yöntem: `House Edge/Debug/Auto Play Smoke` sürücüsü Play mode'da akışı uçtan uca sürdü; takılınan adımlarda debug kestirmeleriyle sonraki ekranlara geçildi. Her ekranın 1920×1080 görüntüsü `screenshots/` altında. Adım günlüğü: `screenshots/smoke.log`.
- Konsol notu: Play sırasında MCP konsolunda oyun kaynaklı Error kaydı görülmedi (yalnız MCP WebSocket uyarısı). `Logs/Editor.log` bu editör örneğinde büyümemiş/güncellenmemiş görünüyor (4238 bayt, 16:12) — stack trace'ler bu yüzden eklenemedi; aşağıdaki adım çıktıları smoke.log'dan birebir alınmıştır.

## Bloklayanlar

### BUG-01 (blocker) — Sokakta Hi-Lo eli panel üzerinden başlayamıyor
- Adım: Street → Hi-Lo seç, bahis 50, "Start hand".
- Beklenen: El başlar, aksiyon butonları çıkar.
- Gerçekleşen: `FAIL street Hi-Lo hand started | session null` (smoke.log). Panelin `ActiveSession`'ı null kaldı; el hiç başlamadı.
- Tahmini dosyalar: `Scripts/UI/Street/StreetPlayPanel.cs` (`OnStartHandClicked`), `Scripts/Managers/StreetNightController.cs` (`TryStartSession`, `BeginStreetNight`), `Scripts/Simulation/` StreetNightFlow `CanPlayGame`, `Scripts/Managers/NightController.cs` (`OpenStreetNight`).
- Hipotez: Sokak gecesi UI akışında hiç başlatılmıyor — panelde "geceyi başlat" adımı yok ve `CanPlayGame` başlamamış geceyi reddediyor olabilir. Sürücünün `NightController.OpenNight()` çağrısı da el başlatamadı; kök neden `OpenStreetNight`/`BeginStreetNight` zincirinden birinin sessizce null dönmesi olabilir (`IsConfigured` false ise _rng/_balance eksik demektir). Paneldeki toast nedeni ("Cannot play: ...") okunabilir şekilde loglanmalı.

### BUG-02 (blocker) — Sokak gecesi bitirilemiyor, gece raporu çıkmıyor
- Adım: Street → "End night".
- Beklenen: Sokak gece raporu paneli açılır, Continue ile CityMap'e geçilir.
- Gerçekleşen: `FAIL street night report | timeout 8s` — rapor paneli hiç görünmedi.
- Tahmini dosyalar: `Scripts/UI/Street/StreetPlayPanel.cs` (`OnEndNightClicked`), `Scripts/Managers/StreetNightController.cs` (`CompleteNight`), `Scripts/Managers/NightController.cs` (`CompleteStreetNight`), `Scripts/UI/GameBootstrap.cs` (rapor paneli `ShowStreet` aboneliği).
- Hipotez: BUG-01 ile aynı kök: gece hiç başlamadığı için `Flow.CompleteStreetNight` null döndürüyor ve akış raporu hiç üretmiyor. Ayrıca `NightReportPanel.ShowStreet` aboneliğinin bootstrap'ta kurulup kurulmadığı doğrulanmalı.

### BUG-03 (blocker) — Şehir haritasında mekân satın alma çalışmıyor
- Adım: CityMap → ilk mekân satırına tıkla ($1,500, nakit $3,200).
- Beklenen: Mekân alınır, Venue sahnesi Plan fazıyla yüklenir.
- Gerçekleşen: `FAIL venue scene | timeout 10s` — tıklama hiçbir şey yapmadı; sahne CityMap'te kaldı. Doğrudan `SelectVenue("venue_tier1_harbor", ...)` kestirmesi de sürücü tarafından çalıştırılamadı çünkü `CityMapController` bulunamadı bildirildi (`reason=noctrl`, bkz. BUG-08). Toast da görünmedi.
- Tahmini dosyalar: `Scripts/UI/CityMap/CityMapPanel.cs` (`SelectVenue`, `OnVenueSelected`), `Scripts/UI/CityMap/CityMapController.cs`, `Scripts/Managers/RelocationManager.cs`, `Scripts/UI/GameBootstrap.cs` (controller'a `relocationManager` alanının reflection ile yazılması).
- Hipotez: `CityMapController.relocationManager` alanı bootstrap'ta yanlış anda/başarısız atanıyor ya da `SelectVenue` satın alma koşullarından birinde (nakit/basamak/katalog) sessizce false dönüyor ve failure reason UI'a yansımıyor. Panel `LastFailureReason`'ı toast'lıyor; toast'ın görünmemesi tıklamanın dinleyiciye hiç ulaşmadığını da düşündürüyor.

### BUG-04 (major) — Venue Plan'da eşya kataloğu/yerleştirme çalışmıyor (BUG-03'ün devamı)
- Adım: Venue Plan → "Hi-Lo Table" satırına tıkla.
- Beklenen: Eşya satın alınır ve ızgara üzerinde görünür.
- Gerçekleşen: `FAIL venue place Hi-Lo table | placements=0`. Mekân satın alınamadığı için aktif mekân yok; plan paneli boş. Mekân varken akışın çalıştığı ayrıca doğrulanmalı.
- Tahmini dosyalar: `Scripts/UI/PlanPanelController.cs` (`RebuildItemButtons`, `BuyAndPlace`), `Scripts/Managers/BuildManager.cs`, `Scripts/UI/Build/VenuePlacementSync.cs` (yeni), `Scripts/UI/Build/ItemPlacementView.cs`.

### BUG-05 (major) — Personel adayları gelmiyor, işe alma denemesi sonuçsuz
- Adım: Venue Plan → "New candidates (3)" → aday satırına tıkla.
- Beklenen: Aday listesi dolar, tıklayınca personel işe alınır.
- Gerçekleşen: `FAIL venue hire staff | staff=0`; aday butonu bulunamadı, `state.PendingCandidates` 0. Doğrudan kestirme yol da `StaffManager` bulunamadığı için çalışmadı (BUG-08).
- Tahmini dosyalar: `Scripts/UI/PlanPanelController.cs` (`OnRefreshCandidatesClicked`, `RebuildCandidateButtons`), `Scripts/Managers/StaffManager.cs` (`RefreshCandidates`, `HireCandidate`), `Scripts/UI/GameBootstrap.cs` (StaffManager State/Catalog ataması).
- Hipotez: `RefreshCandidates` aday üretemiyor olabilir (rol/basamak filtreleri) ya da butonun `_nightController`/`_staffManager` referansları Bind ile gelmemiş olabilir. BUG-03 düzeldikten sonra mekânlı durumda tekrar doğrulanmalı.

### BUG-06 (major) — Mekân gecesi organik olarak tamamlanıp rapor üretemiyor
- Adım: Venue Plan gecesini aç (1x/3x, Space), gece sonunu bekle.
- Beklenen: Gece akar, sonunda gece raporu paneli açılır, Continue sonraki geceye götürür.
- Gerçekleşen: `FAIL venue night report shown | waited=45s`. Rapor yalnız sürücünün uydurma rapor kestirmesiyle gösterilebildi. Not: Bu koşuda aktif mekân olmadığı için gece zaten açılamıyor olabilir (BUG-03); mekânlı durumda ayrıca doğrulanmalı.
- Tahmini dosyalar: `Scripts/Managers/NightController.cs` (`OpenNight`, gece döngüsü), `Scripts/Simulation/NightFlow.cs`, `Scripts/Managers/EventManager.cs`, `Scripts/UI/GameBootstrap.cs` (rapor `NightFinished` aboneliği).

### BUG-07 (major) — Sokak gecesi sonunda otomatik kayıt oluşmuyor
- Adım: Sokak gecesini bitir, kayıt dosyasını kontrol et.
- Beklenen: Her gece sonunda tek slot autosave yazılır (D-10).
- Gerçekleşen: `FAIL autosave file exists` — gece Venue'a kestirmeyle geçildiği için kayıt yoktu; dosya ancak `GameSession.SaveNightEnd()` kestirmesiyle oluştu (`houseedge_autosave.json`, `AppData/LocalLow/216oyun/House Edge`). Organik gece sonu sonrası dosyayı bizzat kontrol edecek koşu yapılamadı (BUG-02).
- Tahmini dosyalar: `Scripts/Simulation/NightFlow.cs` (gece sonu sırası), `Scripts/Core/GameSession.cs` (`SaveNightEnd`), `Scripts/Managers/SaveManager.cs`.

### BUG-08 (minor — test altyapısı + potansiyel oyun kodu) — find-by-type yardımcıları yönetici bileşenlerini bulamıyor
- Gerçekleşen: Sürücünün `FindInScene<T>()` yardımcısı `StreetNightController`, `CityMapController`, `StaffManager` için null döndürdü; aynı bileşenlerin `.unity` sahne YAML'larında mevcut olduğu GUID ile doğrulandı (hepsi Systems kökünde). Aktif olmayan paneller (CharacterCreationPanel, MiniGamePlayerHost) aynı yardımcıyla bulundu.
- Tahmini dosyalar: `Scripts/Debug/AutoPlaySmokeDriver.cs` (`FindInScene`), `Scripts/UI/GameBootstrap.cs` (`FindInScene` — aynı desen oyun kodunda da kullanılıyor).
- Hipotez: Unity 6.7'de kullanımdan kaldırılan `FindObjectsByType<T>(FindObjectsInactive, FindObjectsSortMode)` aşırı yüklemesinin davranış farkı. `FindObjectsByType<T>(FindObjectsInactive.Include)` biçimine geçilmesi ve bootstrap'ın yönetici bulmalarının doğrulanması önerilir.

## Görsel / yerleşim (ekran görüntülerinden)

### BUG-09 (minor, görsel) — Karakter yaratma panelinin arkasından ana menü görünüyor
- `02_character.png`: Ana menü başlığı ve butonları, yaratma panelinin arkasında hayalet gibi görünüyor; panel arka planı opak değil ve ana menü paneli yaratma açılırken gizlenmiyor.
- Tahmini dosyalar: `Scripts/Editor/SceneBuilder.cs` (`BuildCharacterCreationPanel`, `PanelRoot`), `Scripts/UI/MainMenuController.cs` (`OnNewGameClicked` menüyü gizlemiyor), `Scripts/UI/CharacterCreation/CharacterCreationPanel.cs` (`Show`).

### BUG-10 (minor, görsel) — Karakter önizlemesi görünmüyor
- `02_character.png`: Görünüm adımında katmanlı karakter önizlemesi için ayrılmış alanda hiçbir sprite yok.
- Tahmini dosyalar: `Scripts/Editor/SceneBuilder.cs` (`BuildCharacterCreationPanel` — görünüm atamaları), `Scripts/UI/CharacterCreation/LayeredCharacterView.cs`, `Scripts/UI/CharacterCreation/CharacterCreationController.cs` (`RefreshPreview`), `Scripts/Data/CharacterAppearance.cs`.

### BUG-11 (minor, görsel) — CityMap başlığı mekân listesiyle üst üste biniyor
- `04_citymap.png`: "CITY MAP" başlığının üstünden mekân satırı geçiyor; HUD üst barı da panel başlığıyla çakışıyor. Panelin büyük bölümü boş.
- Tahmini dosyalar: `Scripts/Editor/SceneBuilder.cs` (`BuildCityMapPanel`, `BuildHudPanel`).

### BUG-12 (minor, görsel) — Venue Plan yerleşimi: başlık/HUD çakışması ve kenardan taşma
- `05_venue_plan.png`, `06_venue_night.png`: "PLAN" başlığı HUD metinleriyle çakışıyor; sağ kenardaki butonlar ("Open the night", "Tables") ekrana tam sığmıyor; hız butonları sağ altta kısmen kesik.
- Tahmini dosyalar: `Scripts/Editor/SceneBuilder.cs` (`BuildPlanPanel`, `BuildHudPanel`).

### BUG-13 (minor, görsel) — Venue arka planı çok karanlık
- `05_venue_plan.png`, `06_venue_night.png`: `bgd_tier1_room_ruined` arka planı neredeyse siyah görünüyor; ızgara ve eşyalar ayırt edilemiyor.
- Hipotez: Plan panelinin tam ekran yarı saydam arka plan görseli (`PanelColor` alfa 0.97'li kök) dünyayı karartıyor ya da Global Light 2D şiddeti düşük. Dosyalar: `Scripts/Editor/SceneBuilder.cs` (`PanelRoot`, `BuildPlanPanel`, `CreateGlobalLight`).

### BUG-14 (minor, görsel) — HUD nakit etiketi gece etiketiyle üst üste
- `03_street.png`, `04_citymap.png`, `05_venue_plan.png`: Sol üstte "$0 / Night 1/60" yazıları çakışıyor; HUD nakit alanı iki satırlık yerleşimi paylaşıyor.
- Tahmini dosyalar: `Scripts/Editor/SceneBuilder.cs` (`BuildHudPanel`, `PlaceInTopBar`).

### BUG-15 (minor, görsel) — Gece raporu paneli yarı saydam, arkadaki plan yazıları sızıyor
- `07_night_report.png` (uydurma raporla çekildi): Panel kenarlarından plan paneli yazıları ("Staff on the floor...", "Credit score...") görünüyor, başlık alanıyla çakışıyor.
- Tahmini dosyalar: `Scripts/Editor/SceneBuilder.cs` (`BuildNightReportPanel`).

### BUG-16 (minor, görsel) — Mini oyun panelinde durum tutarsızlığı
- `08_minigame.png`: El çözüldükten sonra da "Sit down" butonu görünür durumda; sonuç metni ile buton aynı anda aktif. Panel arkadaki plan yazılarını da geçiriyor.
- Tahmini dosyalar: `Scripts/UI/MiniGamePlayerHost.cs` (`RefreshTable`/sonuç gösterimi), `Scripts/Editor/SceneBuilder.cs` (`BuildMiniGameHostPanel`).

## Bu oturumda bulunup DÜZELTİLEN sorunlar (kapsam dışı değildir, oyun kodu düzeltmeleri PR'da)

1. **TMP metinleri hiç çizilmiyordu** — SDF font asset'lerinde atlas dokusu/materyal sub-asset olarak gömülü olmadığı için "Font Atlas Texture is missing" uyarısı ve görünmez metinler. Düzeltme: `ContentAssetGenerator.CreateFontAssets` artık `AssetDatabase.AddObjectToAsset` ile atlas+materyali gömüyor; fontlar yeniden üretildi; `UiFonts`/`UiFontRegistry` font atarken materyali de eşitliyor, SceneBuilder da öyle.
2. **Katalog referansı sahnelerde boştu** — `EditorSceneManager.OpenScene(Single)` bellekteki katalog asset'ini boşaltıp referansı sahte-null yapıyordu; hiçbir sahnede managers/paneller bağlanamıyordu (karakter paneli açılmıyor, New Game doğrudan sokaka atlıyordu). Düzeltme: `SceneBuilder.ReloadCatalogIfUnloaded` kullanım anında yeniden yüklüyor.
3. **İnaktif paneller bulunamıyordu** — `GameBootstrap` yalnız aktif nesneleri bulan aramayla karakter yaratma / gece raporu / mini oyun hostu panellerini kaçırıyordu. Düzeltme: inaktif-duyarlı `FindInScene` yardımcısı.
4. **İlk aktivasyonda kendini gizleyen paneller** — inaktif kurulan `CharacterCreationPanel` ve `DecisionEventCard`, ilk `SetActive(true)` sırasında çalışan `Awake`'in sonundaki `SetActive(false)` ile anında kapanıyordu (karakter yaratma açılamıyordu). Düzeltme: `_showRequested` bayrağı.

## Bilinen sınırlamalar (bug değil, bilgi)

- Eşya placeholder'ları (itm_*) ve oda placeholder'ları (rom_*) 1024px opak/gri fonlu tutucular olduğundan `out_v2` 000° render'ları (wheel için Sketchfab) aynı dosya adlarıyla kullanıldı; rom_* dosyaları `Art/Generated/Items/` altına olduğu gibi kopyalandı ve Room SO'larına `Floor/WallLeft/WallRightSprite` olarak bağlandı (sahnede boş etiketli karolar yerine `bgd_tier1_room_ruined` arka planı kullanılıyor).
- Akış, adım adım bloklanan yerlerde kestirmelerle tamamlandı: karaktersiz varsayılan yeni oyun → sokak (nakit hilesi) → CityMap kestirmesi → Venue Plan (mekânsız) → gece kestirmesi (uydurma rapor) → SaveNightEnd kestirmesi → Continue (CityMap'e doğru yönlendi). Mekân sahipliği ve organik gece akışı BUG-03/BUG-06 düzeldikten sonra yeniden doğrulanmalı.

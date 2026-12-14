# House Edge — Dalga 1 Duman Testi Yeniden Test Raporu (Tur 2)

- Tarih: 2026-12-14, dal: `qa/wave1-retest2` (main @ 1f7e11e, F1–F4 düzeltmeleri dahil)
- Yöntem: `House Edge/Debug/Auto Play Smoke` sürücüsü, RAPORLA-VE-GEÇ modunda gerçek akışla koşuldu (panel/HUD düğmeleri, InputSystem sanal klavye ile Space enjeksiyonu). Editör arka planda çalıştırıldı (`Application.runInBackground = true` sürücüde ayarlanır; pencere odaklama/fiziksel girdi simülasyonu kullanılmadı). Kesin koşu günlüğü: `smoke_r2_run5.log` (ekran görüntüsü klasöründe). Ekran görüntüleri (1920×1080) bu turda `screenshots_r2/` altına kopyalandı.
- Ön adımlar: derleme 0 hata; `House Edge/Content/Generate All` + `House Edge/Build/Rebuild All Scenes` sonrası konsol hatası 0 (sahneler/prefablar/fontlar yeniden kuruldu, bu dalda commit'li); EditMode testleri (Slow/Explicit MonteCarlo hariç) tamamı geçti.

## Koşu özeti (run5, smoke.log satırları)

| Adım | Sonuç |
|---|---|
| MainMenu → New Game | PASS |
| Karakter: cinsiyet/görünüm/kimlik/özellik/onay (gerçek düğmeler) | PASS, önizleme 4 sprite |
| Street: gece açık mı | FAIL — `phase=? isNightOpen=False streetConfigured=False` |
| Street Hi-Lo eli | FAIL — `session null` |
| Debug nakit tamamlama (izinli kestirme) | PASS (uygulandı, günlüklü) |
| Street raporu / autosave | FAIL — 8 sn timeout, kestirme |
| CityMap mekân satın alma | FAIL — tıklama sonrası sahne değişmedi, doğrudan deneme `reason=noctrl` |
| Venue Plan: Hi-Lo masası yerleştir | FAIL — `placements=0` |
| Venue Plan: aday/personel | FAIL — `staff=0`, `staffManager=False` |
| Venue Plan: tadilat (Clean trash) tıklama | PASS (tıklama ulaştı; etki doğrulanamadı) |
| Open the night + 1x/3x/Space | FAIL — `IsNightOpen false`, NightController/Flow yok |
| Anlık olay çubuğu | aktif (olay tetiklenmedi) |
| Mini oyun Hi-Lo (HUD "Tables") | PASS — açıldı, el çözüldü, `- $25` |
| Mini oyun Rulet | PASS — bahis→spin, `Won payout $50 net +$25` |
| Gece raporu (organik) | FAIL — 90 sn timeout, uydurma rapor kestirmesi |
| Sonraki gece / autosave | autosave FAIL → `SaveNightEnd` kestirmesi PASS |
| Ana menü → Continue | PASS — Continue etkin, yükleme doğru sahneye (CityMap) |

## Eski 16 bug'ın durumu

| Bug | Durum | Kanıt / not |
|---|---|---|
| BUG-01 Sokak Hi-Lo eli başlamıyor | DEVAM | `FAIL street Hi-Lo hand started \| session null`; `streetConfigured=False`. F1 düzeltmesi etkisiz — bkz. BUG-R2-01. |
| BUG-02 Sokak gecesi bitmiyor/rapor yok | DEVAM | `FAIL street night report \| timeout 8s`; `03b_street_report.png` üretilemedi. |
| BUG-03 CityMap satın alma çalışmıyor | DEVAM | Tıklama PASS ama sahne geçişi yok; doğrudan `SelectVenue=False reason=noctrl`. |
| BUG-04 Venue eşya yerleştirme | DEVAM | `placements=0`; aktif mekân yok (BUG-03) + BuildManager yok (BUG-R2-01). |
| BUG-05 Personel adayları/işe alma | DEVAM | `staff=0`, doğrudan yol `staffManager=False candidates=0`. |
| BUG-06 Mekân gecesi organik bitmiyor | DEVAM | `venue night opened=False`; 90 sn bekleme sonrası uydurma rapor. |
| BUG-07 Gece sonu autosave yok | DEVAM | `FAIL autosave file exists`; dosya ancak `SaveNightEnd` kestirmesiyle oluştu (`houseedge_autosave.json`). Continue'un kendisi çalışıyor (aşağıda). |
| BUG-08 find-by-type yönetici bulamıyor | DÜZELDİ | Sürücü `FindAnyObjectByType(Include)` kullanıyor; bu turda null dönen yöneticiler gerçekten yok edilmiş durumda (BUG-R2-01), yanlış-negatif bulma kalmadı. |
| BUG-09 Karakter arkasında ana menü hayaleti | DÜZELDİ | `02_character.png`: panel opak, menü görünmüyor. |
| BUG-10 Karakter önizlemesi görünmüyor | DÜZELDİ | `02_character.png`: katmanlı önizleme görünür (PLY-003); sürücü `sprites=4`. |
| BUG-11 CityMap başlık/HUD çakışması | DEVAM | `04_citymap.png`: mekân satırı artık başlığı kesmiyor ancak panel üstü HUD barını örtüyor ("Credit 50" kısmen kesik). |
| BUG-12 Venue Plan başlık/HUD + taşma | DEVAM | `05/06`: Plan paneli sağda boş siyah kutu; HUD "Com…" panel altında kesik. Hız butonları artık ekranda. |
| BUG-13 Venue arka planı çok karanlık | DÜZELDİ | `05/06`: BGD-001 oda arka planı net görünüyor. |
| BUG-14 HUD nakit/gece etiketi üst üste | DEVAM | Etiketler üst üste binmiyor ancak HUD ilk açılışta placeholder değerler gösteriyor (BUG-R2-02): nakit `$0`, faz etiketsiz. |
| BUG-15 Gece raporu yarı saydam | DÜZELDİ | `07_night_report.png`: rapor paneli opak, arkadan yazı sızmıyor (içerik kestirme raporu; organik yol BUG-06). |
| BUG-16 Mini oyun "Sit down" tutarsızlığı | DÜZELDİ | `08/08b`: el çözülünce Start/Sit-down görünmüyor, sonuç + Leave table var. |

## Yeni / kök bug'lar

### BUG-R2-01 (blocker, kök neden) — Yinelenen AudioManager, paylaşılan Systems kökünü yok ediyor

- Adım: MainMenu dışındaki her sahne yüklemesi (Street/CityMap/Venue).
- Beklenen: Sahnenin yöneticileri (NightController, StreetNightController, CityMapController, BuildManager, StaffManager…) kurulsun, GameBootstrap panelleri bağlasın.
- Gerçekleşen: Yöneticiler bulunamıyor (`noctrl`, `staffManager=False`, `NightController/Flow yok`, `streetConfigured=False`); BUG-01…06'nın tamamı bu yüzden sürüyor.
- Dosya/sınıf: `Scripts/Managers/AudioManager.cs` — `Awake()`: yinelenen örnekte `Destroy(gameObject)` (satır 59), ilk örnekte `DontDestroyOnLoad(gameObject)` (satır 63). `Scripts/Editor/SceneBuilder.cs` — `CreateSystems`: AudioManager + GameBootstrap + tüm yöneticiler **aynı** "Systems" GameObject'inde.
- Hipotez (doğrulandı): MainMenu'deki AudioManager+Systems kökü DDOL ile kalıcı olur. Sonraki sahnelerde yeni Systems'ın AudioManager'ı yinelenen sayılır ve `Destroy(gameObject)` ile **tüm Systems kökünü** (bootstrap + bütün yöneticiler) yok eder. GameBootstrap `[DefaultExecutionOrder(-50)]` ile önce çalışıp panelleri o an var olan yöneticilere Bind eder; kök kare sonunda yok olunca bağlanan referanslar sahte-null olur, tembel bulmalar da yok edilmiş nesneleri bulamaz. Sokak eli, satın alma, yerleştirme, personel ve gece açma bu yüzden zincirleme ölüyor.
- Öneri: Yinelenen AudioManager yalnızca bileşeni yok etsin (`Destroy(this)`) ya da AudioManager ayrı DDOL köküne alınsın; yöneticiler singleton-yok edicisiyle aynı GameObject'i paylaşmasın.

### BUG-R2-02 (major, görsel/durum) — HUD ilk açılışta placeholder değerler gösteriyor ($0, fazsız gece, "Street")

- Adım: Street/CityMap/Venue sahnelerinin yüklenmesi.
- Beklenen: HUD açılışta gerçek bakiye/fazı/konumu göstersin (örn. paneldeki `$200` ile aynı).
- Gerçekleşen: `03_street.png` panelde `Cash $200` yazarken HUD `$0` gösteriyor; `05/06` Venue ekranlarında HUD hâlâ `$0`, gece etiketi fazsız (`Night 1/60`), konum etiketi `Street`. İlk `StateChanged` sonrası (örn. mini oyun çözümü) HUD düzeliyor (`$3,175`, `Night 1/60 · Plan` — bkz. `08_minigame_hilo.png`).
- Dosya/sınıf: `Scripts/UI/HudController.cs` — `Bind()` (satır 39–47) anında `Refresh()` çağırır; `ResolveTexts()` yalnızca `Awake()`'te (satır 51) çalışır ve alanları çözer. GameBootstrap `[DefaultExecutionOrder(-50)]`, HUD varsayılan sırada olduğundan Bind, Awake'ten **önce** çalışır: ilk Refresh'te `_cashText` null → yazım sessizce no-op. `OnEnable()` (satır 65–69) abone olur ama Refresh çağırmaz.
- Hipotez: İlk Refresh boşa gidiyor; prefab placeholder metinleri (`$0` vb.) ilk StateChanged'a kadar ekranda kalıyor. "Street" konumu ayrıca aktif mekân olmadığı için `TierLabel()` (satır 140–142) gereği üretiliyor (satın alma BUG-03/R2-01 nedeniyle hiç gerçekleşemedi).
- Öneri: `ResolveTexts` sonrası veya `OnEnable` içinde bir `Refresh()`; ya da Bind'in alan çözümlenene kadar ertelenmesi.

### BUG-R2-03 (major, görsel) — Plan paneli içeriği boş: siyah boş kutu

- Adım: Venue Plan (`05_venue_plan.png`, `06_venue_night.png`).
- Beklenen: Özet satırları, eşya/oda/tadilat listeleri, personel adayları, kredi/rüşvet bilgisi, "Open the night" butonu.
- Gerçekleşen: Panel kökü sağda büyük siyah boş dikdörtgen olarak görünüyor; hiçbir metin/buton görünür değil (Clean Trash butonu hiyerarşide var ve tıklanabiliyor — sürücü PASS aldı — ancak ekranda görünmüyor).
- Dosya/sınıf: `Scripts/UI/PlanPanelController.cs` — `Refresh()` satır 124–144; `RebuildItemButtons/Room/Renovation` satır 159/229/250 erken çıkışları (`_buildManager == null` satır 162, 232, 253; `EnsureBuildManager` satır 52–60 tembel bulması yok edilmiş yöneticiyi bulamaz). `Bind` (satır 38) Awake öncesi alan referanslarıyla çalışır; Awake yorumunda (satır 80–83) bu sıralama kırılganlığı zaten not edilmiş.
- Hipotez: BUG-R2-01 sonrası yönetici referansları sahte-null → liste üreticileri erken çıkıyor; ayrıca Bind-öncesi-Awake nedeniyle ilk Refresh alanları çözümlenmeden çalışıyor ve sonraki Refresh'ler de yönetici yokluğunda içerik üretemiyor. Panel kökünün opak arka planı görünür, çocuklar boş/ölü kalıyor.
- Not: Bu bulgu BUG-04/BUG-12'nin görsel karşılığıdır; kök düzeltme BUG-R2-01 + Bind/Awake sıralamasıdır.

### BUG-R2-04 (minor, görsel) — Sokak paneli HUD üst barının üstüne biniyor

- Adım: Street sahnesi (`03_street.png`).
- Beklenen: HUD üst barı (Reputation/Heat/Trust/Credit) panel altında kesilmeden okunur.
- Gerçekleşen: Street paneli üst kenarı HUD barının ikinci satırını örtüyor; "Reputa…", "Str…" ve sağda "Credit 50" kısmen kesik.
- Dosya/sınıf: `Scripts/Editor/SceneBuilder.cs` (`BuildStreetPlayPanel` / `BuildHudPanel` çapa ve yükseklikleri), prefab: `StreetPlayPanel.prefab`, `HudPanel.prefab`.

### BUG-R2-05 (minor, görsel) — Sokak paneli hazır metni buton satırıyla üst üste

- Adım: Street, el başlamadan önce (`03_street.png`).
- Beklenen: "Pick a street game…" yardım metni butonlarla çakışmasın.
- Gerçekleşen: Yardım metni iki satır hâlinde Start hand / Cheat butonlarının üzerinden geçiyor, satır kesiliyor.
- Dosya/sınıf: `Scripts/UI/Street/StreetPlayPanel.cs` (`RefreshTableIdle` metni), `SceneBuilder` Street panel yerleşimi (TableText dikdörtgeni buton satırıyla çakışıyor).

### BUG-R2-06 (minor, sağlamlık) — Rulet host'u geçersiz aksiyon sırasında istisnası dışarı fırlatıyor

- Adım: Venue mini oyunu, rulette bahis koymadan spin (tur 1 koşusunda sürücü yanlış sırayla tıkladı).
- Beklenen: Arayüz, bahis koyulmadan spin'i devre dışı bıraksın ya da geçersiz aksiyonu toast ile reddetsin.
- Gerçekleşen (tur 1): `InvalidOperationException: Place a roulette bet with place_bet before spinning.` — `MiniGamePlayerHost.ActOnSession` içinde `session.Act(...)` doğrudan çağrılıyor; istisna buton dinleyicisinden dışarı çıkıp bir üst çağıranı (tur 1'de sürücü coroutine'ini) öldürdü.
- Dosya/sınıf: `Scripts/UI/MiniGamePlayerHost.cs` (`ActOnSession`, `RefreshTable` aksiyon butonu üretimi), `Scripts/MiniGames/RouletteSession.cs` (`Act` place_bet öncesi spin'i reddediyor).
- Not: Bu turda sürücü önce place_bet tıkladığı için akış temiz geçti (08b PASS); oyun tarafı hâlâ korumasız.

## Kapsam boşlukları (bu turda test edilemedi — BUG-R2-01 nedeniyle)

- Sokak hilesi (Cheat + Space zamanlama) ve yakalanma bandı: el hiç açılamadığı için koşulamadı.
- Mekân gecesi hız/duraklatma (1x/2x/3x butonları ve Space): gece açılamadığı için doğrulanamadı.
- Anlık olay çeşitleri ve karar kartı seçimi: çubuk aktifti ancak plan fazında olay tetiklenmedi.
- Tadilat etkisi (tıklandı, sonuç durumu doğrulanamadı), eşya yerleştirme görseli, personel işe alma sonrası durum: BUG-R2-01 engeli kalktıktan sonra yeniden koşulmalı.

## Bu dalda yapılan test-altyapı düzeltmeleri (oyun kodu değişikliği değildir)

- `AutoPlaySmokeDriver`: `ScreenshotDir` statik başlatıcısı tembel özelliğe çevrildi (alan yeniden yüklemesinde `Application.persistentDataPath` TypeInitializationException veriyordu).
- Sürücü artık `Application.runInBackground = true` ayarlıyor: Editör arka planda/odaksızken kare üretimi sürüyor, pencere odaklama gerekmeden akış kesintisiz akıyor (tur 5: ~2,5 dakikada baştan sona).
- Rulet akışı: önce place_bet, sonra spin; tüm mini oyun aksiyon tıklamaları güvenli sarmalayıcıyla (istisna günlüğe BUGCTX olarak işlenir, akış ölmez).
- Space enjeksiyonu: `Keyboard.current` yoksa `InputSystem.AddDevice<Keyboard>()` ile sanal cihaz (gerçek donanım girdisi kullanılmadı; bu turda sokak eli açılamadığı için kod yolu çalışmadı).

## Ekran görüntüleri ve değerlendirmeleri

| Dosya | Değerlendirme |
|---|---|
| `01_mainmenu.png` | Temiz menü; kayıt yokken Continue doğru gri. |
| `02_character.png` | Önizleme görünür, hayalet menü yok (BUG-09/10 düzeldi). |
| `03_street.png` | Panel içeriği hazır ancak HUD `$0`, panel HUD'u örtüyor, yardım metni butonlara biniyor; el açılamıyor. |
| `03b_street_report.png` | ÜRETİLEMEDİ — sokak raporu organik hiç açılmadı (BUG-02). |
| `04_citymap.png` | Liste/başlık görünür; HUD `$0` + panel HUD'u kesiyor; tıklama ölü. |
| `05_venue_plan.png` | Plan paneli boş siyah kutu (BUG-R2-03); HUD `$0` + "Street". |
| `06_venue_night.png` | 05 ile aynı kare — gece hiç açılamadı. |
| `07_night_report.png` | Rapor paneli opak ve okunaklı (BUG-15 düzeldi) ancak içerik sürücü kestirmesiyle üretildi. |
| `08_minigame_hilo.png` | Host akışı çalışıyor; sonuç sonrası bayat buton yok (BUG-16 düzeldi); nakit tutarlı. |
| `08b_minigame_roulette.png` | Bahis→spin→kazanç akışı ve nakit tutarlılığı PASS. |
| `09_continue.png` | Kayıt sonrası Continue etkin; Continue yüklemesi doğru sahneye yönlendi. |

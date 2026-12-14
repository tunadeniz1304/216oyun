# House Edge — Dalga 1 Duman Testi Yeniden Test Raporu (Tur 3)

- Tarih: 2026-12-14, dal: `qa/wave1-retest3` (main @ eec15b5, PR #33 "Düzeltme tur 2" squash merge dahil)
- Yöntem: `House Edge/Debug/Auto Play Smoke` sürücüsü, RAPORLA-VE-GEÇ modunda **gerçek akışla** koşuldu (panel/HUD düğmeleri `onClick.Invoke`, InputSystem sanal klavye ile Space enjeksiyonu; gerçek fare/klavye simülasyonu ve pencere odaklama kullanılmadı, editör arka planda `runInBackground` ile çalıştı). Debug nakit koşulsuz kestirme olarak kaldırıldı: yalnız organik sokak koşusu $500'e ulaşamadığında / kasa mekân+masa için yetersiz kaldığında, günlüklü top-up olarak kullanıldı (aşağıda Ekonomi gözlemi).
- Ön adımlar: derleme **0 hata** (Tundra build success, yalnız UAL uyarıları); `House Edge/Content/Generate All` + `House Edge/Build/Rebuild All Scenes` sonrası konsol hatası **0** (sahneler/prefablar/fontlar yeniden kuruldu, bu dalda commit'li; sahnelerde ayrı "Audio" kökü ve Plan `RectMask2D` grep ile doğrulandı); EditMode testleri (Slow MonteCarlo 2 sınıfı hariç) **555/555 geçti, 0 başarısız** (49 sınıf; toplu koşu MCP zaman aşımına takıldığından sınıflar tek tek koşuldu).
- Koşular: İki tam koşu yapıldı; sokak kartları iki koşuda da deterministik aynı sonucu verdi (gece RNG tohumlu), personel adayları ve anlık olay zarları koşudan koşuya değişti. Bu rapordaki koşu özeti ikinci (resmi) koşunun sürücü günlüğünden alınmıştır; ekran görüntüleri `screenshots_r3/` altındadır (1920×1080).

## Koşu özeti

| Adım | Sonuç |
|---|---|
| MainMenu → New Game | PASS |
| Karakter (cinsiyet/görünüm/kimlik/özellik/onay, gerçek düğmeler) | PASS, önizleme 4 sprite |
| Street: gece açık (`phase=Open`, `streetConfigured=True`) | PASS |
| Street Hi-Lo eli başladı, 4 el oynandı (`$200 → $150 → $100 → $50 → $0`) | PASS (el akışı çalışıyor; kasa tükendi) |
| Sokak hilesi (Cheat + sanal Space) | KISMEN — Cheat düğmesi tıklandı, Space refleksi bitirmedi (bkz. BUG-R3-02); el akıllı düğmelerle çözüldü |
| End night → sokak raporu → autosave | PASS (rapor opak, `houseedge_autosave.json` oluştu) |
| Sokak gecelerini organik $500'e oynama | **Ulaşılamadı** — 1. gece sonunda kasa $0 (min bahisin altı), döngü kırıldı; ekonomi bulgusu + debug top-up ile devam |
| CityMap → ilk mekân satın alma (Harbor Tier 1, $1,500) | PASS (top-up sonrası $3,000 ile) |
| Venue Plan: Hi-Lo masası yerleştir | PASS (`placements=1`, masa odada görünür) |
| Venue Plan: krupiye işe al | PASS (Lisa Costa · Dealer, staff=1) |
| Venue Plan: çöp temizle / tadilat tıklama | PASS (tıklama ulaştı; ayrı tadilat etkisi sınırlı doğrulandı — bkz. kapsam boşlukları) |
| Open the night (1x→3x; Pause düğmesi; Space resume) | PASS (Space enjeksiyonu etkisiz — BUG-R3-02; Pause düğmesi çalıştı) |
| Anlık olay ikonu | PASS (tıklandı, çözüldü; ikon görünümü bozuk — BUG-R3-03) |
| Gece raporu (organik, kestirme yok) | PASS (13,5 sn bekleme) |
| Continue → 2. gece (Plan fazı, NightNumber=4) | PASS |
| Ana menüye dön → Continue (yükleme) | PASS (Venue sahnesine yüklendi) |

## Eski bug'ların durumu (BUG-01…16 + BUG-R2-01…06)

| Bug | Durum | Kanıt / not |
|---|---|---|
| BUG-01 Sokak Hi-Lo eli başlamıyor | DÜZELDİ | 1. gece 4 el oynandı; el sonucu kasaya işlendi ($200→$0). |
| BUG-02 Sokak gecesi bitmiyor/rapor yok | DÜZELDİ | End night → opak sokak raporu + autosave PASS. |
| BUG-03 CityMap satın alma çalışmıyor | DÜZELDİ | Harbor Tier 1 satın alındı, Venue sahnesine geçildi (kasa top-up ile yeterliydi; bkz. Ekonomi). |
| BUG-04 Venue eşya yerleştirme | DÜZELDİ (yerleştirme) | `placements=1`, Hi-Lo masası sprite'ı odada görünür. Masanın geceye aktif yansıması için bkz. BUG-R3-01. |
| BUG-05 Personel adayları/işe alma | DÜZELDİ (işe alma) | Aday üretildi, krupiye işe alındı (staff=1). Masaya atama akışı yok — BUG-R3-01. |
| BUG-06 Mekân gecesi organik bitmiyor | DÜZELDİ | Gece açıldı, organik rapor 13,5 sn'de geldi (uydurma rapor kullanılmadı). |
| BUG-07 Gece sonu autosave yok | DÜZELDİ | Sokak gecesi ve mekân gecesi sonrası autosave PASS; Continue Venue yükledi. |
| BUG-08 find-by-type yönetici bulamıyor | DÜZELDİ (r2'de) | Bu turda yöneticilerin tamamı bulundu (`streetConfigured=True`). |
| BUG-09 Karakter arkasında ana menü hayaleti | DÜZELDİ (r2'de) | `02_character.png` opak panel. |
| BUG-10 Karakter önizlemesi görünmüyor | DÜZELDİ (r2'de) | `02_character.png` PLY-003 önizleme görünür (sprites=4). |
| BUG-11 CityMap başlık/HUD çakışması | KISMEN DÜZELDİ | Başlık artık HUD üst satırını kesmiyor; ancak CityMap paneli HUD ikinci satırının sağındaki "Credit" etiketini kısmen örtüyor (`04_citymap.png`), liste tek satır + büyük boş alan. |
| BUG-12 Venue Plan başlık/HUD + taşma | KISMEN DÜZELDİ | Plan içeriği artık görünür (RectMask2D), sıfırdan dolu; alt oda/tadilat bölümleri üst üste biniyor (BUG-R3-05) ve panel HUD sağ çiplerini örtüyor (`05_venue_plan_placed.png`). |
| BUG-13 Venue arka planı çok karanlık | DÜZELDİ (r2'de) | BGD-001 oda arka planı net. |
| BUG-14 HUD nakit/gece etiketi üst üste | DÜZELDİ | Açılışta gerçek değerler: sokakta `$200 · Night 1/60 · Open`, mekânda `$1,040 · Venue · Tier 1 · Back Room · Harbor` (placeholder yok). Merkez HUD etiketleri sokak panelinin arkasında kalıyor (bkz. BUG-R2-04 durumu). |
| BUG-15 Gece raporu yarı saydam | DÜZELDİ (r2'de) | Raporlar opak (`03b`, `07`). |
| BUG-16 Mini oyun "Sit down" tutarsızlığı | DÜZELDİ (r2'de) | Çözüm sonrası Leave table, bayat Start/Sit-down yok (`08`, `08b`). |
| BUG-R2-01 Yinelenen AudioManager Systems kökünü yok ediyor | DÜZELDİ | `streetConfigured=True`; Night/Street/CityMap/Build/Staff yöneticilerinin tamamı çalıştı (satın alma, yerleştirme, gece açma PASS). PR #33'teki `Destroy(this)` + ayrı Audio kökü sahne geçişlerinde sorunsuz. |
| BUG-R2-02 HUD ilk açılışta placeholder | DÜZELDİ | `03_street_hand.png`: `$200`, `Night 1/60 · Open`; konum etiketi mekânda doğru (`Venue · Tier 1 · Back Room · Harbor`). |
| BUG-R2-03 Plan paneli boş siyah kutu | DÜZELDİ (gövde) | Özet/eşya/oda/tadilat/aday/kredi bölümleri görünür, scroll en üstten başlıyor. Alt bölüm çakışması yeni bulgu BUG-R3-05. |
| BUG-R2-04 Sokak paneli HUD üst barının üstüne biniyor | KISMEN DÜZELDİ | Panel HUD üst barının altında başlıyor; üst satır etiketleri görünür ancak merkezdeki ikinci satır etiketleri panel gövdesinin arkasında kalıyor (`03_street_hand.png`). |
| BUG-R2-05 Sokak yardım metni butonlarla çakışıyor | DÜZELDİ | "Timing bar: press Space in the zone." panel altında, buton satırıyla çakışmıyor. |
| BUG-R2-06 Rulet bahissiz spin korumasız | DÜZELDİ | `RouletteTests` 14/14 (yeni `CanSpin` testi dahil) + bahis→spin akışı PASS. Bahissiz spin'in pasif buton hali duman akışında ayrıca tıklanmadı (sürücü bahisle başladı); koruma kod+test ile doğrulandı. |

## Yeni bug'lar

### BUG-R3-01 (blocker, ekonomi) — Krupiye masaya atanmadan masa geceye aktif girmiyor: ilk mekân gecesinde müşteri 0

- Adım: Venue Plan'da Hi-Lo masası yerleştir → krupiye işe al → Open the night.
- Beklenen: Yerleştirilmiş masa + işe alınmış krupiye ile gece müşterisi gelsin. Formül beklentisi: Tier 1 taban 8 × (0,5 + İtibar 20/100) × cazibe çarpanı (1 + 2×0,12) ≈ 7, kapasite 4 (Hi-Lo masası) ile sınırlı ≈ 4 müşteri.
- Gerçekleşen: `Customers served: 0`, toplam bahis $0; rapor neti -$82 (kira -$20, ücret -$41, hırsızlık -$21). Plan özeti `Attraction 2 · Capacity 4` gösterdiği hâlde geceye aktif masa girmedi. İki koşuda da tekrarlandı.
- Dosya/sınıf: `Scripts/Simulation/VenueSnapshotCalculator.cs` — `FindDealer` (satır 313–332) yalnızca `placement.AssignedDealerStaffId` veya `staff.AssignedPlacementId` eşleşmesi arar; mekâna atanmış ama masaya atanmamış krupiyeyi bulmaz. `Scripts/Simulation/CustomerSpawner.cs` — `GenerateCustomers` (satır 56) `ActiveGamePlacements` boşsa 0 müşteri döner. `Scripts/Managers/StaffManager.cs` — `AssignDealer` (satır 333) var ama UI'da **hiç çağrılmıyor**; `Scripts/UI/PlanPanelController.cs` işe alırken yalnızca `HireCandidate` çağırıyor. Konsol hatası yok, istisna yok (sessiz sıfır).
- Hipotez (koddan neredeyse kesin): Plan akışından masaya krupiye ataması yapılamadığı için dealer-gerektiren tüm masalar (Hi-Lo dahil) snapshot'ta pasif kalıyor; tek masalı ilk mekân gecesi bu yüzden hiç müşteri alamıyor. Öneri: ya Plan paneline "masaya krupiye ata" adımı eklenmeli ya da `FindDealer` mekândaki uygun krupiyeye otomatik eşleme (fallback) yapmalı — tasarım kararı fix ekibinin.

### BUG-R3-02 (minor, girdi) — Sanal Space enjeksiyonu iki tüketicide de etkisiz: sokak hile refleksi bitmiyor, gece Space ile devam etmiyor

- Adım: (1) Sokakta Cheat düğmesi + sanal Space. (2) Mekân gecesinde Pause düğmesiyle duraklat → sanal Space ile devam.
- Beklenen: (1) Refleks mücadelesi Space ile sonuçlansın (iyi/kötü/yakalanma). (2) Space duraklatmayı kaldırsın.
- Gerçekleşen: (1) Refleks tamamlanmadı, el normal düğmelerle çözüldü (yakalanma paneli de çıkmadı — sonuç belirsiz). (2) Pause düğmesi çalıştı; Space devam ettirmedi, akış Pause düğmesiyle sürdürüldü. İki koşuda tekrarlandı; basışı 3 kare tutma denemesi de sonucu değiştirmedi.
- Dosya/sınıf: Harness tarafı `Scripts/Debug/AutoPlaySmokeDriver.cs` — `PressSpaceKey` (InputSystem `QueueStateEvent` sanal klavye); oyun tarafı tüketiciler `Scripts/Managers/NightController.cs` — `HandleSpeedKeys` (`spaceKey.wasPressedThisFrame`) ve `Scripts/UI/` altındaki refleks adaptörü (`KeyboardReflexInputAdapter`). Konsol hatası yok.
- Hipotez: İki olasılık — (a) Editör odaksızken sanal cihaz durumu `wasPressedThisFrame` üretmiyor (test harness kısıtı), (b) oyun tarafı QueueStateEvent ile beslenen cihazı okumuyor. Gerçek klavye / standalone build ile doğrulanmadan oyun bug'ı ilan edilemez; **build'de manuel Space testi şart**. Bu yüzden hile kazancı ve Space-pause bu turda doğrulanamadı (kapsam boşluğu).

### BUG-R3-03 (major, görsel) — Anlık olay ikonu dikey ezik metin olarak görünüyor

- Adım: Mekân gecesi açıkken anlık olay spawn olunca ikon çubuğuna bakma (`06b_instant_event.png`).
- Beklenen: Okunabilir ikon/etiket ("Mess on the Floor" / "Burst Pipe"), tıklanabilir alan.
- Gerçekleşen: İkon düğmesi sol kenarda dar bir şeride çöküyor; etiket harfleri dikey diziliyor (iki koşuda da, iki farklı olayda tekrarlandı). Tıklama işlevsel olarak çalışıyor (olay çözüldü) ancak oyuncu ikonu okuyamaz/tanıyamaz.
- Dosya/sınıf: `Scripts/UI/InstantEventBar.cs` — `CreateIcon` (IconsRoot altına `UiLookup.CreateListButton` ile düğme üretimi); kök yerleşimi `Scripts/Editor/SceneBuilder.cs` — InstantEventBar kurulumu / `InstantEventBar.prefab` IconsRoot boyutları. İstisna yok.

### BUG-R3-04 (minor, muhasebe) — Gece raporu net kârı, anlık olay nakit etkisini içermiyor: rapor -$82, kasa -$232

- Adım: "Burst Pipe" anlık olayını ikon tıklamasıyla çözüp geceyi bitirme, raporu kasayla karşılaştırma.
- Beklenen: Rapor neti = gece kasa değişimi (veya olay gideri ayrı satır).
- Gerçekleşen: Rapor: Theft -$21 + Rent -$20 + Wages -$41 = Net -$82. Kasa: $1,040 → $808 (Δ -$232). Fark tam -$150 = Burst Pipe aksiyon etkisi (`ActionEffects Cash: -150`, `instant_plumbing_burst.asset`). (Karşı örnek: maliyetsiz "Mess on the Floor" koşusunda rapor neti ile kasa değişimi birebir tuttu.)
- Dosya/sınıf: `Scripts/Simulation/NightSimulator.cs` — `CompleteNight` rapor toplaması anlık olay nakit değişimini toplamıyor; `Scripts/Simulation/EventsEffectApplier.cs` gece ortası kasaya işliyor ama rapora yansımıyor. Oyuncu gece sonunda kasanın neden fazladan $150 eksildiğini rapordan anlayamaz.

### BUG-R3-05 (minor, görsel) — Plan paneli alt bölümleri (oda/tadilat listeleri) üst üste biniyor

- Adım: Venue Plan panelini açma (`05_venue_plan_placed.png`, `06`, `06b`, `07`).
- Beklenen: Oda butonları (MainHall / FrontParavan / ToiletCloakroom) ve tadilat butonları (TrashCleanup / WallRepair / Flooring) ayrı satırlarda okunabilir.
- Gerçekleşen: Panel gövdesi artık görünür (RectMask2D düzeltmesi çalışıyor) ancak alt bölümde oda butonları kendi aralarında ve tadilat sütunuyla aynı dikey bantta çakışıyor; etiketler üst üste binip okunaksızlaşıyor. Kaydırma ile üst bölümler sorunsuz.
- Dosya/sınıf: `Scripts/Editor/SceneBuilder.cs` — Plan scroll içerik bölüm yerleşimi (RoomButtonsRoot / RenovationButtonsRoot çapa/offsetleri); `Scripts/UI/PlanPanelController.cs` — `RebuildRoomButtons` / `RebuildRenovationButtons` liste üretimi. Tıklama akışları sürücüden ulaştı; sorun görsel katman.

## Ekonomi gözlemi

- **Sokak, $500'e kaç gecede? Ulaşılamadı.** Başlangıç kasası $200; sürücü 1. gece 4 Hi-Lo eli oynadı (oyuncu başına gece sınırı 4 el/oyun), bahis el başına sabit $50, seçimler olasılık yönü + 2 doğru tahmin sonrası Cash Out ile yapıldı. Dört elin dördü de kaybedildi: $200 → $150 → $100 → $50 → $0. Kasa $10 min bahisin altına inince organik döngü 1. gecede kırıldı (10-gece sınırına fiilen ulaşılmadan). Gece kart dizisi deterministik olduğundan iki koşu birebir aynı sonucu verdi — bu tek örneklem "sokak kazanılamaz" kanıtı değildir; ancak **$200 başlangıç kasasına karşı $50×4 bahis ölçeği tek kötü gecede iflas üretebiliyor** ve $500 eşiği +150% kasa artışı gerektiriyor. Ayrıca hile geliri bu turda hiç doğrulamaya girmedi (BUG-R3-02: Space refleksi koşmadı).
- **$500 eşiği satın almaya yetmiyor:** İlk mekân $1,500 + Hi-Lo masası $400 = en az ~$1,900 kasa gerekir. Eşiği aşan oyuncu bile sokakta oynamaya devam etmek zorunda; bu turda top-up köprüsüyle geçildi (günlüklü DEBUGCASH $0 → $3,000).
- **İlk mekân gecesi net kârı: -$82 (rapor) / kasa değişimi -$232.** Gelir kalemi tamamen $0 (müşteri 0, BUG-R3-01); giderler kira -$20, krupiye ücreti -$41, hırsızlık -$21 (müşterisiz gecede hırsızlık kesilmesi de not edildi), anlık olay (Burst Pipe) -$150 (raporda yok, BUG-R3-04). Masa+krupiye kurulu olmasına rağmen ilk gecenin negatif olması BUG-R3-01 düzeltilmeden mekân döngüsünü başlatılamaz yapıyor.

## Kapsam boşlukları (bu turda doğrulanamadı)

- **Gerçek Space davranışı:** Sanal enjeksiyon iki tüketicide de etkisiz kaldı (BUG-R3-02). Hile refleksinin zamanlama kalitesi/yakalanma bandı ve gece Space-pause'un gerçek klavyeyle çalışıp çalışmadığı build/manuel test ister.
- **Ayrı tadilat etkisi:** Clean trash düğmesi ve tadilat kökü tıklamasına ulaşıldı (rapor milestone'larında `first_renovation` tamamlandı görünüyor); ancak seçili tadilatın (örn. TrashCleanup $30 / WallRepair $300) gider-etki dönüşümü sürücüden net doğrulanamadı (ilk tadilat düğmesinin etiketi boş döndü).
- **Karar kartı (decision event):** Çubuk ve anlık olay doğrulandı; karar kartı bu koşuda tetiklenmedi.
- **Bahissiz rulet spin'inin pasif buton hali:** Kod + yeni unit test (`CanSpin`) ile doğrulandı; duman akışında görsel olarak tıklanmadı.
- **Sokak diğer oyunları** (Street Craps / Shell / High Card) ve **2. gece oynanışı**: 2. gece Plan fazına varıldığı doğrulandı, gece fiilen açılmadı.

## Bu dalda yapılan test-altyapı değişiklikleri (oyun kodu değişikliği değildir)

- `AutoPlaySmokeDriver` r3 akışına çevrildi: sokakta çok geceli organik döngü (en fazla 10 gece, $500 hedefi), `PlayStreetHandSmart` ile olasılık-yönlü Hi-Lo düğme seçimi, koşulsuz debug nakit kaldırıldı (yalnız bloklanma/ekonomi durumunda günlüklü top-up), ekonomi günlüğü satırları (gece bazında kasa izi, mekân gecesi neti), krupiye adayı arama döngüsü (en fazla 3 tazeleme), `CleanTrashButton` adımı, tadilat aramasının `RenovationButtonsRoot` ile sınırlandırılması, anlık olay ikonunu bekleme/tıklama adımı (06b), ekran adları (`03_street_hand`, `05_venue_plan_placed`, `06b_instant_event`, `08_minigame`), Space basışını 3 kare tutma denemesi.
- `Assets/_Project/Scripts/Editor/BuildTools.cs.meta` eklendi (repoda eksikti; GUID sabitliği için).

## Ekran görüntüleri ve değerlendirmeleri

| Dosya | Değerlendirme |
|---|---|
| `01_mainmenu.png` | Temiz menü; kayıt yokken Continue koyu/pasif görünüyor. |
| `02_character.png` | Panel opak, hayalet menü yok, PLY-003 önizleme görünür (BUG-09/10 düzeldi). |
| `03_street_hand.png` | El başladı (`HiLo · bet $50`, Higher/Lower aktif); HUD gerçek değerlerde (`$200`, `Night 1/60 · Open`) — BUG-R2-02 düzeldi. Yardım metni butonlardan ayrı (BUG-R2-05 düzeldi); merkez HUD etiketleri panel arkasında (BUG-R2-04 kısmi). |
| `03b_street_report.png` | Sokak raporu opak ve okunaklı: 4 el, net -$200, kasa $0. Autosave oluştu. |
| `04_citymap.png` | Başlık/HUD üst satırı ayrıldı; ikinci satır sağdaki Credit etiketi panel altında kısmen kesik; liste tek mekân satırı + geniş boş alan (BUG-11 kısmi). |
| `05_venue_plan_placed.png` | Plan içeriği görünür (BUG-R2-03 düzeldi): özet, eşya listesi, Clean trash/Open the night; Hi-Lo masası odada. Alt oda/tadilat satırları çakışık (BUG-R3-05); HUD konumu doğru (`Venue · Tier 1 · Back Room · Harbor`), panel sağ HUD çiplerini örtüyor. |
| `06_venue_night.png` | Gece açık (`Night 3/60 · Open`), hız 3x, geri sayım akıyor; Open the night pasif görünüyor. |
| `06b_instant_event.png` | **BUG-R3-03 kanıtı:** "Burst Pipe" ikonu sol kenarda dikey ezik metin. Olay tıklamayla çözüldü. |
| `07_night_report.png` | Rapor opak; Customers served 0, net -$82 (rapor) — kasa $808 ile arasındaki $150 fark BUG-R3-04. Milestones: cash_500_street, first_venue, first_renovation, first_staff. |
| `08_minigame.png` | Hi-Lo host akışı: sonuç `- $25` kasaya işlenmiş ($865), Leave table var; gece "Held" durumunda. |
| `08b_minigame_roulette.png` | Rulet bahis→spin→kazanç (+$25 → $890) tutarlı. |
| `09_continue.png` | Kayıt sonrası ana menü (Continue etkin görünümde); Continue tıklaması Venue yükledi (günlük PASS). |

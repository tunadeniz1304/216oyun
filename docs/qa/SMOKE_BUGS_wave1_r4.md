# House Edge — Dalga 1 Duman Testi Yeniden Test Raporu (Tur 4)

- Tarih: 2026-12-14, dal: `qa/wave1-retest4` (main @ e327781 "Düzeltme tur 3b" dahil)
- Yöntem: `House Edge/Debug/Auto Play Smoke` sürücüsü, RAPORLA-VE-GEÇ modunda gerçek akışla koşuldu (panel/HUD düğmeleri `onClick.Invoke`, InputSystem sanal klavye ile Space). Gerçek fare/klavye simülasyonu ve pencere odaklama kullanılmadı; editör arka planda `runInBackground` ile çalıştı.
- Ön adımlar: `git pull` sonrası derleme 0 hata (Tundra success, yalnız UAL uyarıları); `House Edge/Content/Generate All` + `House Edge/Build/Rebuild All Scenes` sonrası konsol hatası 0 (yalnız MCP soket hatası, oyun kodu hatası yok).
- EditMode testleri (Unity içinde, Slow/Explicit MonteCarlo hariç): **572/572 geçti, 0 başarısız** (49 sınıf; 2 MonteCarlo sınıfı hariç). dotnet harness'taki 61 "ortamsal" hatanın tamamı gerçek Unity'de geçti; Unity'de başarısız test olmadığından oyun kodu düzeltmesi gerekmedi.
- Duman koşuları: Sürücüde r4 için 3 test-altyapı düzeltmesi yapıldı ve koşu 3 kez tekrarlandı (ayrıntı aşağıda "Bu dalda yapılan sürücü değişiklikleri"). Bu rapordaki resmi özet **3. koşunundur**; ekran görüntüleri `screenshots_r4/` altındadır (1920x1080).

## Koşu özeti (resmi koşu)

| Adım | Sonuç |
|---|---|
| MainMenu → New Game | PASS |
| Karakter (görünüm/özellik/onay, gerçek düğmeler) | PASS, önizleme 4 sprite |
| Street: gece açık (`phase=Open`, `streetConfigured=True`) | PASS |
| Street Hi-Lo eli başladı; 1. gece 1. elde hile denemesi | PASS (Space bu koşuda refleksi bitirmedi; bkz. BUG-R3-02 durumu) |
| Street 8 gece organik (32 el, akıllı seçim) | $200 → $101 (tepe $340, 5. gece); $1.500'e ulaşılamadı |
| Sokak geceleri autosave + rapor | PASS (her gece) |
| Debug nakit top-up (yalnız 8 gece sonrası, $101 → $3.000) | PASS (kestirme, günlükli) |
| CityMap → ilk mekân satın alma (Harbor Tier 1, $1.500) | PASS |
| Venue Plan: Hi-Lo masası yerleştir | PASS (`placements=1`) |
| Venue Plan: krupiye işe al + **masaya otomatik atama** | PASS (Victor Sahin, Dealer, $69/gece; `assignedDealer` ve `assignedPlacement` dolu) |
| Çöp temizle / tadilat tıklama | PASS |
| Open the night → hız/duraklatma (Pause düğmesi + Space devam) | PASS (Space bu koşuda devam ettirdi) |
| Anlık olay ikonu ("Mess on the Floor") | PASS (tıklandı, çözüldü) |
| Müşteri + gelir | PASS (4 müşteri, toplam bahis $1.277, oyun geliri $64) |
| Gece raporu (organik) | PASS; net == kasa farkı (-$60) |
| 2. gece (Plan fazı, NightNumber=11) → Continue | PASS (Venue yüklendi) |

## Eski bug'ların durumu (r3 bulguları)

| Bug | Durum | Kanıt / not |
|---|---|---|
| BUG-R3-01 Krupiye atanmadan masa pasif, müşteri 0 | DÜZELDİ | Krupiye UI'dan işe alındı ve masaya otomatik atandı (`DEALERASSIGN` günlükleri); gece: 4 müşteri, $64 oyun geliri. Ayrıca "Assign dealer" satırı + `CycleDealerAssignment` yedeği panelde mevcut. |
| BUG-R3-02 Sanal Space etkisiz | KISMEN DÜZELDİ / aralıklı | Bu turda Space hem sokak hile refleksini (koşu 2: yakalanma) hem gece pause-devamını (koşu 2 ve 3: `space-resumed`) **bazen** çalıştırdı, bazen bitirmedi (resmi koşu: hile refleksi bitmedi). Harness tarafı değişkenliği sürüyor; gerçek klavye/build doğrulaması hâlâ önerilir. |
| BUG-R3-03 Anlık olay ikonu dikey ezik metin | DÜZELDİ | İkon artık 96x96 kare düğme + altında 2 satırlık okunabilir etiket (`06b_event_icon.png`: "Mess on the Floor", koşu 2'de "Robbery Attempt"). |
| BUG-R3-04 Rapor neti olay nakit etkisini içermiyor | DÜZELDİ (tasarım notuyla) | Rapor artık `Events` / `Other cash changes` / `Debt installments` satırlarını gösteriyor; olay nakit etkisi nete dahil (kod: `NightSimulator` + `NightReportPanel`). Resmi koşuda olayın nakit etkisi $0 olduğu için Events satırı çıkmadı; net == kasa farkı birebir tuttu (-$60). |
| BUG-R3-05 Plan alt bölümleri üst üste | DÜZELDİ | Plan tek sütun; Games/Furniture/Rooms/Renovation/Staff/Finance başlıkları ayrık satırlarda (`05_venue_plan.png`). Oda/tadilat bölümleri kaydırma altında, çakışma yok. |
| BUG-11 (kısmi) CityMap başlık/Credit kesişimi | DÜZELDİ (üst şerit) | HUD üst satırı artık panelin üstünde kesintisiz görünüyor (`04_citymap.png`); liste hâlâ tek satır + büyük boş alan (görsel seyrekliği sürüyor, işlevsel sorun yok). |
| BUG-12 (kısmi) Plan paneli HUD çiplerini örtüyor | DÜZELDİ (üst şerit) | `05_venue_plan.png`'de HUD 7 çipi + ikinci satır (Night/Venue/Tables) panelin üstünde okunuyor. |
| BUG-R2-04 (kısmi) Sokak paneli ikinci HUD satırını örtüyor | KISMEN DÜZELDİ | Üst satır okunuyor; sokak paneli merkezde ikinci satır etiketlerini kısmen arkada bırakıyor (`03_street.png`, "Street" etiketi panel dışında görünür). Hız düğmeleri (2x/3x/1x) panel kenarında kısmen kesik. |

## Yeni bug'lar

### BUG-R4-01 (major, görsel) — Masa sprite'ı rapor ve mini oyun panellerinin üstüne çiziliyor

- Adım: Mekân gecesi raporunu açma (`07_report.png`) ve gece içinde mini oyun açma (`08_minigame.png`).
- Beklenen: UI panelleri sahne sprite'larının üstünde olmalı.
- Gerçekleşen: Hi-Lo masası sprite'ı (yeşil masa) rapor panelinin ortasında "Milestones:" satırının bir bölümünü (`first_venue` metni) kapatıyor; mini oyun panelinde "Card: 8♥ · multiplier x…" metnini kapatıyor. İki koşuda da tekrarlandı.
- Dosya/sınıf: `Scripts/UI/Build/VenuePlacementSync.cs` (yerleşim sprite'ları) ile `NightReportPanel` / `MiniGamePlayerHost` Canvas sıralaması (`Scripts/Editor/SceneBuilder.cs` katman kurulumu). Konsol hatası yok.

## Ekonomi gözlemi

- **Sokak, $1.500'e kaç gecede? 8 gecede ulaşılamadı** (resmi koşu, akıllı seçim): başlangıç $200, gece gece kasa: 229 → 191 → 207 → 269 → 340 → 143 → 113 → 101 (32 el, 4 el/gece, bahis kasa tavanının altında). Tepe 5. gecede $340. Kasa tavanı (bankroll oranı) bahsi her elde küçülttüğü için büyüme yavaş; negatif beklenen değerde $200 → $1.500 (+%650) 8 gecede pratik olarak ulaşılamaz görünüyor. 8 gece sonunda kural gereği debug top-up ($101 → $3.000) ile devam edildi.
- **Para biterse Kara Necmi borcu çıkıyor mu? Evet.** Ara koşuda (sürücünün bahis-tavanı düzeltmesi sonrası) kasa 4. gece sonunda $6'ya inince Kara Necmi IOU borcu oluştu: `debts=1 [IOU/Active principal=100]` ve kasa $106'ya tamamlandı. Sonraki gecelerde taksitler raporlarda "Debt installments: -$20" satırıyla düşüldü (5 gecelik vade, faizsiz). Açık IOU varken yeni borç verilmemesi de doğrulandı (kasa $4'e inse bile ikinci borç oluşmadı; oyuncu o noktada organik döngüden çıkıp top-up gerektirdi — BUG-R4-02 adayı gözlem, bkz. aşağı).
- **İlk mekân gecesi neti: -$60** (resmi koşu): müşteri 4, toplam bahis $1.277, oyun geliri $64, hırsızlık -$35, kira -$20, ücret -$69 (Victor Sahin). Kasa $1.040 → $980; rapor neti kasa farkıyla birebir eşit. Gelir > 0 ancak kira+ücret+hırsızlık altında kaldığı için ilk gece negatif; maaş ($69, Skill 5) tek masa/kapasite 4 ölçeğinde ağır.

### BUG-R4-02 (minor, ekonomi) — Açık IOU varken kasa min bahsin altına inerse sokak kilidi

- Ara koşu gözlemi: 6. gece sonunda kasa $4, açık IOU ($100) nedeniyle yeni borç oluşmadı ve min bahis ($10) oynanamadığı için sokak organik döngüsü durdu. Oyuncu top-up yapmadan ilerleyemez. Tasarım gereği IOU sınırı bilinçli (D-26), ancak bu durumda oyuncuya gösterilen bir kurtarma yolu (örn. borç yapılandırma) yok. Bilgi amaçlı not; fix ekibinin tasarım kararı.

## Bu dalda yapılan sürücü değişiklikleri (oyun kodu değişikliği değildir)

`AutoPlaySmokeDriver` r4 akışına çevrildi:

- Sokak hedefi $500/10 gece → **$1.500/8 gece**; gece sonu borç özeti (`DebtSummary`: kaynak/durum/anapara) günlüklenir.
- Sokak bahsi sabit $50 yerine `StreetNightFlow.GetMaxBet` tavanına göre kısılır; `CanPlayGame` nedeni (örn. `game_closed_tonight`, `bet_above_limit`) [`why=...`] olarak günlüklenir. (Bu düzeltme öncesi koşuda $197 kasada $50 bahsin tavanı aştığı ve ellerin hiç açılmadığı görüldü — oyun davranışı doğru, sürücü hatası.)
- Akıllı Hi-Lo seçimi artık `StreetHiLoSession.Inner` üzerinden oyunun gerçek olasılıklarını okuyor (düz cast null dönüyordu ve seçim her zaman ilk düğmeye düşüyordu; ara koşuda 17/17 kayıp bu yüzdendi).
- Krupiye aday araması `StaffSection/CandidateButtonsRoot` içinde "Assign dealer" satırı hariç tutularak yapılır; doğrudan işe alma yedeği de artık ilk adayı değil Dealer rolündeki adayı alır.
- Krupiye atama durumu (`DEALERASSIGN`) ve tam rapor gövdesi günlüklenir.

## Ekran görüntüleri ve değerlendirmeleri

| Dosya | Değerlendirme |
|---|---|
| `01_mainmenu.png` | Temiz menü; kayıt yokken Continue diğer düğmelerle aynı renkte (pasif görünümü ayırt edilemiyor, BUG-09 sınıfı küçük not). |
| `02_character.png` | Panel opak, PLY-003 önizleme görünür. |
| `03_street.png` | El başladı (`HiLo · bet $50`); HUD gerçek değerlerde. Higher/Lower düğmeleri koşu anında koyu satırlar olarak görünüyor (pasif görünüm); hız düğmeleri panel kenarında kısmen kesik (BUG-R2-04 kısmi). |
| `04_citymap.png` | Başlık/HUD ayrıldı; tek mekân satırı + büyük boş alan sürüyor. |
| `05_venue_plan.png` | Tek sütun düzen, başlıklı bölümler, Hi-Lo masası odada; HUD üst şeridi kesintisiz. Staff bölümü kaydırma altında (bu görüntüde görünmüyor). |
| `06_venue_night_customers.png` | Gece açık (Open, 3x, geri sayım akıyor); müşteri sprite'ı yok (müşteriler simülasyonla sayılıyor, rapor 4 müşteri verdi). |
| `06b_event_icon.png` | **BUG-R3-03 düzeldi:** kare altın ikon + iki satır okunaklı etiket ("Mess on the Floor"). |
| `07_report.png` | Rapor opak; Customers 4, net -$60 kasa farkıyla eşit. **BUG-R4-01:** masa sprite'ı Milestones satırını kapatıyor. |
| `08_minigame.png` | Hi-Lo host: sonuç kasaya işlenmiş (-$25), Leave table var. **BUG-R4-01:** masa sprite'ı "multiplier" metnini kapatıyor. |

## Kapsam boşlukları

- **Events satırının sıfırdan farklı değeri:** Resmi koşuda anlık olayın nakit etkisi $0 (`Mess on the Floor`) olduğundan "Events:" satırı raporda görünmedi; satırın varlığı koddan doğrulandı (`NightReportPanel` `EventsCashDelta != 0` koşulu). Ara koşuda "Other cash changes: -$50" ve "Debt installments: -$20" satırları gözlendi.
- **Net içinde borç taksiti:** Kod yorumu ve ara koşu, taksitin nete dahil edilmediğini (ayrı satır) gösteriyor; kasa farkı = Net − Taksit olarak tutarlı. Oyuncu arayüzünde toplamı zihinden yapmak gerekiyor (küçük UX notu).
- **Karar kartı (decision event):** Bu koşuda tetiklenmedi.
- **Gerçek Space (build üzerinde):** Sanal enjeksiyon aralıklı sonuç verdi (bkz. BUG-R3-02 durumu); build/manuel doğrulama önerilir.
- **2. gece fiilen oynanmadı:** Plan fazına varıldığı doğrulandı (NightNumber=11), gece açılmadı.

## Windows build

- Menü: `House Edge/Build/Windows (Release)` (açık editörden, batchmode kullanılmadı).
- Sonuç: **Succeeded**, hata 0, uyarı 1, süre 266.6 sn, boyut 207.1 MB (`Builds/Windows/Release/build_report.txt`).
- Sürüm: 0.1.39 (build_report). Zip: `Builds/Windows/HouseEdge_v0.1.39_win64.zip` (48.510.485 bayt; `tools/build/build_windows.ps1` zip mantığı: log/rapor hariç tüm çıktı kökte). `HouseEdge.exe`, `HouseEdge_Data`, `UnityPlayer.dll` varlığı doğrulandı; build çalıştırılmadı.

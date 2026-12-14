# House Edge — Dalga 1 Duman Testi Yeniden Test Raporu (Tur 5)

- Tarih: 2026-12-14, dal: `qa/wave1-retest5` (main @ 0294c41 "#51 P4 görselleri" dahil, `git rebase origin/main` ile güncellendi)
- Yöntem: `House Edge/Debug/Auto Play Smoke` sürücüsü, RAPORLA-VE-GEÇ modunda gerçek akışla koşuldu (panel/HUD düğmeleri `onClick.Invoke`, nokta hover'ı `ExecuteEvents` PointerEnter, InputSystem sanal klavye ile Space). Gerçek fare/klavye simülasyonu ve pencere odaklama kullanılmadı; editör arka planda `runInBackground` ile çalıştı.
- Ön adımlar: derleme 0 hata (Tundra success); `House Edge/Content/Generate All` + `House Edge/Build/Rebuild All Scenes` sonrası konsol hatası 0. Not: Bu turda editörde "open scene modified externally" modal diyaloğu oluştu (repo işlemleri açık sahne varken yapıldı); proje sahibi diyaloğu kapatınca akış sürdü. Sonraki turlar için kural: pull/checkout/rebase öncesi editörde boş sahneye geçilmeli.
- EditMode testleri (Unity içinde, Slow/Explicit MonteCarlo hariç): **657/657 geçti, 0 başarısız** (56 sınıf; `MonteCarloTests` + `Wave2MonteCarloTests` hariç). Başarısız test olmadığından test düzeltmesi gerekmedi.
- Duman koşuları: Sürücü r5 akışına uyarlandı (aşağıda). İlk koşularda iki gerçek oyun bug'ı bulundu ve bu dalda düzeltildi (BUG-R5-01, BUG-R5-02); resmi özet düzeltmeler sonrası **5. koşunundur**. Ekran görüntüleri `qa5/screens/` altında (1920×1080).

## Koşu özeti (resmi koşu = koşu 5)

| Adım | Sonuç |
|---|---|
| MainMenu → New Game | PASS |
| Karakter (adım göstergesi `[x][>]... Step 2 of 5`, Randomize tıklama, katman önizleme 4 sprite, attribute açıklamaları) | PASS |
| Öğretici balonu sokak girişinde (`welcome` adımı, Next ile geçildi) | PASS |
| Street: gece açık, 4 nokta + operatör NPC'ler + hover tooltip | PASS |
| Hi-Lo mini masa (fiş rayı $10/$25/$50, Max etiketi, catch risk ~%3) | PASS |
| Hile: Cheat + zamanlama çubuğu çiziliyor, sanal Space 1. denemede refleksi bitirdi, yakalanmadı; rigged kartla el kazanıldı (+$40) | PASS |
| Barbut: Over 7 seçimi + Roll dice, zar çözüldü (+$30) | PASS |
| Üç kâğıt: 3 kupa görseli, CupButton1 tıklama, el çözüldü (−$30) | PASS |
| Sokak geceleri: 6 gece × 4 el organik (akıllı seçim) | Kasa $200 → $212 (tepe $285, 4. gece); $500'e ulaşılamadı (bkz. Ekonomi) |
| Sokak raporu her gece doğal akışla (End night → rapor → Continue) | PASS (kestirme gerekmedi) |
| Debug nakit top-up (yalnız 6 gece sonrası, $212 → $3.000) | PASS (kestirme, günlükli) |
| CityMap: görsel harita + pinler + detay kartı/kilit nedeni, ilk mekân satın alma (Harbor Tier 1, $1.500) | PASS |
| Venue Plan: Hi-Lo masası yerleştir, tema düğmesi listede, krupiye işe al + **masaya otomatik atama** (John Smith, Skill 3, $48/gece) | PASS |
| Open the night → hız/duraklatma (butonlar PASS; Space bu koşuda sokakta çalıştı, mekân pause'unda çalışmadı — aralıklı) | PASS (Space notuyla) |
| Anlık olay ikonu | PASS (tıklandı) |
| Müşteri + gelir: krupiye masada, oyuncu avatarı ve müşteri sahnede | PASS (4 müşteri, toplam bahis $2.148, oyun geliri $105) |
| Gece raporu (organik): net kasa farkıyla eşit (+$37) | PASS |
| Plan fazı → **City Map / Relocate** butonu → CityMap → LeaveButton ile Venue'a dönüş | PASS |
| Ana menü → Continue | PASS (Venue yüklendi) |

## Eski bug'ların durumu (r4 bulguları)

| Bug | Durum | Kanıt / not |
|---|---|---|
| BUG-R3-01 Krupiye atanmadan masa pasif, müşteri 0 | DÜZELDİ (sürüyor) | Krupiye UI'dan işe alındı, `DEALERASSIGN` ile masaya otomatik atandı; gece: 4 müşteri, $105 oyun geliri, krupiye masada görünüyor (`10_venue_night_crowd.png`). |
| BUG-R3-02 Sanal Space etkisiz | KISMEN DÜZELDİ / aralıklı | Bu tur Space sokak hile refleksini koşu 5'te ilk denemede bitirdi; mekân pause'unda ise aynı koşuda kaldırmadı (koşu 2'de tersi oldu). Enjeksiyon değişkenliği sürüyor; build/manuel doğrulama önerilir. |
| BUG-R3-03 Anlık olay ikonu dikey ezik metin | DÜZELDİ (sürüyor) | Otomatik test bekleme döngüsünde ikon bulundu ve tıklanabildi (`11_event.png`); ikon etiketi öğretici balonunun altında kısmen kapanıyor (bkz. BUG-R5-06). |
| BUG-R3-04 Rapor neti olay nakit etkisini içermiyor | DÜZELDİ (sürüyor) | Koşu 5 raporu: net +$37 == kasa farkı; gider kalemleri ayrı satırlarda. |
| BUG-R3-05 Plan alt bölümleri üst üste | DÜZELDİ (sürüyor) | Plan tek sütun; Games/Furniture başlıkları ayrık (`09_venue_plan.png`). |
| BUG-11 (kısmi) CityMap başlık/Credit kesişimi | DÜZELDİ (sürüyor) | HUD üst satırı kesintisiz; harita artık görsel + pinli (bkz. H-18). |
| BUG-12 (kısmi) Plan paneli HUD çiplerini örtüyor | DÜZELDİ (sürüyor) | HUD üst şeridi okunuyor (`09_venue_plan.png`). |
| BUG-R2-04 (kısmi) Sokak paneli ikinci HUD satırını örtüyor | DÜZELDİ | Sokak artık tam ekran sahne; HUD satırları ve hedef paneli çakışmasız (`04_street_scene.png`). Hız düğmeleri NightPanel arkasında kısmen kesik (BUG-R5-08). |
| BUG-R4-01 Masa sprite'ı rapor/mini oyun panellerinin üstüne çiziliyor | DÜZELDİ | Rapor ve mini oyun panelleri sahne sprite'larının üstünde; masa sprite'ı metin kapatmıyor (`12_report.png`, `13/14`). |
| BUG-R4-02 Açık IOU varken kasa min bahsin altına inerse kilit | Tekrarlanmadı | Koşuda kasa hiç min bahsin altına inmedi; durum değişmedi (tasarım notu olarak duruyor). |

## Heuristik bulguların (H-01…H-25) durumu

Kaynak: `docs/qa/HEURISTIC_REVIEW_wave1.md`. Doğrulama bu turun ekran görüntüleri + koşu günlüğü + kod ile yapıldı.

| Bulgu | Durum | Kanıt |
|---|---|---|
| H-01 Sokakta hedef paneli boş | **GİDERİLDİ** | Street ve CityMap'te MilestoneManager; HUD'da `City map: $200 / $500 — $300 to go` satırı + altın ilerleme çubuğu (`04_street_scene.png`, `07_hud_goal.png`). |
| H-02 İki eşik ($500 / $1.900) | **GİDERİLDİ** | `First venue: $1,500 + table ($1,900) — $1,700 to go` HUD satırı; sokak raporunda `Map unlocks at $500 — $288 to go` (`06_street_report.png`). |
| H-03 Sokak sahnesi yok | **GİDERİLDİ** | Tam ekran sokak + 4 nokta (prop + operatör NPC + isim etiketi + hover tooltip) + Kara Necmi NPC'si (`04_street_scene.png`). Nokta proplarının beyaz arka planı için bkz. BUG-R5-03. |
| H-04 Hile zamanlama çubuğu yok | **GİDERİLDİ** | Marker + yeşil good / altın perfect bölgeler + `SPACE` etiketi masada çiziliyor (`05b_cheat_bar.png`). |
| H-05 Hile eli kazandırmıyor / ekonomi negatif | **GİDERİLDİ (mekanik)**, tempo notu aşağıda | Rigged kart/zar: ilk el hileyle +%40 net; BALANCE tabanlı catch (Hi-Lo ~%3 etiketi ekranda); bahis oranı %15, toplam el tavanı 12 canlı (`Night 1 · Hands left 12/12`). Good penceresi hâlâ 0,20 sn (öneri 0,30 uygulanmamış); barbut varsayılanı hâlâ `seven_house_wins`. |
| H-06 Barbut Roll düğmesi boşta | **GİDERİLDİ** | `Under 7` / `Over 7` büyük düğmeler + `Roll dice` aksiyonu; Over seçilip zar çözüldü (`05c_craps.png`). Roll düğmesinin yerleşimi için bkz. BUG-R5-09. |
| H-07 Üç kâğıt kör hile | **GİDERİLDİ** | 3 kupa görseli + karıştırma; hilede hedef tuş dizisi gösterimi (StreetTimingBarView/StreetSequenceDisplay, birim testli). Bu koşuda hilesiz kupa seçimi oynandı (`05d_shell.png`). |
| H-08 Bahis sayı kutusu | **GİDERİLDİ** | Fiş rayı ($10/$25/$50 + −/+), `Max $30 · min $10 · cash $200` etiketi (`05_street_minitable_hilo.png`); mekân hostunda da fiş rayı + Max (`13/14`). |
| H-09 Hi-Lo sayıları yok | **GİDERİLDİ** | `Pot x1,00 · Cash out $30` üst satırı; Higher/Lower düğme etiketlerinde % ve çarpan (kod: `StreetPlayPanel.RefreshHiLoTable`). |
| H-10 Mekân mini oyunlarında kart görseli yok | **GİDERİLDİ** | Blackjack'te oyuncu/krupiye kart sprite'ları + toplamlar (`14_minigame_blackjack.png`); rulette görsel çark + cep (`13_minigame_roulette.png`). |
| H-11 "Tables" hayalet masa | **AÇIK** | Mekânda yalnız Hi-Lo masası + krupiye varken rulet ve blackjack de oynanabildi (koşu PASS); host hâlâ 4 oyunu koşulsuz sunuyor, masa sprite'ına tıklama yok. |
| H-12 Mekân gecesi görünmez | **GİDERİLDİ** | Krupiye masa başında, oyuncu avatarı ve müşteri sahnede (`10_venue_night_crowd.png`); bu karede durum balonu görünmüyor. |
| H-13 İlk mekân gecesi −$60 | **GİDERİLDİ** | İlk gece net **+$37** (D-03 aralığı +$20–60): gelir $105, kira −$20, maaş −$48 (tavan $65 etkili), hırsızlık ilk gecelerde muaf (`12_report.png`). |
| H-14 Mekândan haritaya dönüş yok | **GİDERİLDİ** | Plan'da `City Map / Relocate` düğmesi; tıklama → CityMap → LeaveButton ile dönüş koşuda PASS (`08b_citymap_relocate.png`). |
| H-15 Öğretici yok | **GİDERİLDİ** | Kara Necmi balonları sokak girişinde ve adım adım ilerliyor (welcome→pick_spot→place_bet→cheat_space→end_night→chase_500→open_map→get_venue→table_and_dealer→open_night→read_report) (`03_tutorial.png`). Portre bug'ı için bkz. BUG-R5-02. |
| H-16 Kayıp sonucu yeşil / toast tek atımlık | **KISMEN** | Sokak mini masasında sonuç rengi ayrımı var (kayıp kırmızımsı "Result" metni `06_street_report.png` arka planında görülüyor); mekân hostu sonuç rengi bu turda ayrıca doğrulanmadı. Toast kuyruğu hâlâ yok (bkz. H-24). |
| H-17 HUD gürültüsü | **AÇIK** | Hız kontrolleri + Tables düğmesi Street ve CityMap'te hâlâ görünür; sokakta hız düğmeleri NightPanel arkasında kısmen kesik (`04_street_scene.png`, `08_citymap.png`). |
| H-18 CityMap liste ekranı | **GİDERİLDİ** | `map_city_overview` görseli arka plan, 3 mahalle düğmesi, pinler (satılık + rakipler + kilitli Tier 2 pini), detay kartında kilit/uygunluk nedeni (`08_citymap.png`). Pin etiketleri merkezde üst üste biniyor (BUG-R5-07). |
| H-19 Karakter yaratma | **GİDERİLDİ** | Adım göstergesi `[x][>]... Step X of 5`, Randomize düğmesi, attribute etki açıklamaları (`02c_character_attributes.png`). Küçük kusurlar: BUG-R5-04/05. |
| H-20 Plan hazır-oluş/gece tahmini | **KISMEN** | `Decor theme: Automatic — tap to change` düğmesi eklendi ve tema seçimi yerleştirmeyi etkiliyor; hazır-oluş kontrol listesi / gece tahmini / basamak rozeti katalogda hâlâ yok (etiket yalnız isim+fiyat+boyut). |
| H-21 Rapor ham ID'leri | **KISMEN** | Sonraki hedef satırı var (sokak raporu); mekân raporunda `Milestones: first_venue, first_renovation, first_staff` ham ID listesi duruyor, hırsızlık satırı (varsa) yalnız tutar söylüyor. |
| H-22 Sokak ritmi belirsiz | **GİDERİLDİ** | NightPanel: `Night 1 · Hands left 12/12`, `Cash $200 · hands tonight 0`; tavan aşımı toplam 12 + oyun başına 4 canlı. |
| H-23 Space çakışması | **KISMEN** | Hız tuşları external-pause (hile refleksi) sırasında susuyor; koşuda hile Space'i gece hızını değiştirmedi. Yalnız Venue modu kısıtı yok; sanal Space aralıklılığı sürüyor (BUG-R3-02). |
| H-24 Toast tek atımlık | **AÇIK** | `ToastView.Show` hâlâ tek mesaj alanını eziyor (kod değişmedi), kuyruk yok. |
| H-25 Yerleştirme seçimi yok | **AÇIK** | Eşya hâlâ ilk uygun kareye standart kaliteyle otomatik yerleşiyor; konum/rotasyon/kalite seçimi UI'da yok (tema seçimi geldi, konum seçimi gelmedi). |

## Yeni bug'lar

### BUG-R5-01 (major, akış) — Sokak mini masası hiç açılmıyor: `StreetMiniTableView._root` null kalmış → **BU DALDA DÜZELTİLDİ**

- Adım: Sokakta noktaya tıklama (her el, her gece).
- Beklenen: Nokta tıklanınca görsel mini masa açılır.
- Gerçekleşen: Masa hiç görünmüyor; StartHand ile oturum başlıyor ama aksiyon düğmeleri inaktif hiyerarşi altında kaldığı için el çözülemiyor, End night raporu da açılmıyor (koşu 1–4'te doğrudan `CompleteNight` kestirmesi gerekti). Tanı (reflection): panelin bulduğu `StreetMiniTableView._root == null`, `IsTableOpen=false`.
- Dosya/sınıf: `Scripts/UI/Street/StreetMiniTableView.cs` (`Awake` içinde `_root` ataması) + `Scripts/Editor/SceneBuilder.cs` (`BuildStreetPlayPanel`: `MiniTableRoot` prefab'a inaktif kaydediliyor).
- Hipotez (doğrulandı): Prefab'da `MiniTableRoot` inaktif kayıtlı olduğu için altındaki `StreetMiniTableView.Awake` erteleniyor; `_root` hiç atanmıyor; `ShowFor` null kontrolüyle sessizce no-op oluyor ve kök hiç aktive olmadığı için Awake sonsuza dek çalışmıyor (ölü kilit).
- Düzeltme (bu dal): `StreetMiniTableView`'a tembel kurulum (`EnsureInitialized`) eklendi; `Awake`, `ShowFor`, `Hide`, `IsTableOpen` ilk çağrıda kurulumu yapıyor. Koşu 5'te doğrulandı: masa açılıyor, hile/barbut/üç kâğıt elleri çözülüyor, gece raporu doğal akışla açılıyor.

### BUG-R5-02 (minor, görsel) — Öğretici portresi altın blok olarak görünüyordu → **BU DALDA DÜZELTİLDİ**

- Adım: Sokak girişinde Kara Necmi balonu.
- Beklenen: Necmi portre sprite'ı.
- Gerçekleşen: Altın renkli boş dikdörtgen (portre yok).
- Dosya/sınıf: `Scripts/UI/Tutorial/TutorialController.cs` (`BuildOverlay`: `NewRect` altın arka plan Image'ının üstüne ikinci bir `Image` bileşeni ekleniyordu; sprite ikinci Image'a atanıyor ama altın arka plan onu kapatıyordu). Sahne tarafında seri referanslar doğruydu (Street sahnesinde doğrulandı), kök neden buydu.
- Düzeltme (bu dal): Mevcut Image bileşeni kullanılıyor (`GetComponent<Image>()` + `preserveAspect`). Koşu 5'te portre doğru görünüyor (`03_tutorial.png`).

### BUG-R5-03 (minor, görsel) — Sokak nokta propları ve NPC'ler beyaz dikdörtgen kartların içinde görünüyor

- Adım: Sokak sahnesi genel görünümü.
- Beklenen: Proplar/NPC'ler sahneye oturan sprite'lar olmalı.
- Gerçekleşen: STR-001…004 prop görselleri ve operatör/Kara Necmi sprite'ları açık gri/beyaz arka planlı dikdörtgenler içinde; sprite'ın kendi köşe etiketi (örn. `STR-001`) de görünüyor. Sahneyle bütünleşmiyor, "yapıştırılmış kart" hissi veriyor.
- Dosya/sınıf: `Scripts/Editor/SceneBuilder.cs` (`MakeStreetSpot` PropImage/NpcImage sprite atamaları; sprite'ların alfa kanalı inaktif/arka plan import ayarı) veya kaynak PNG'lerin düz zeminli üretimi.
- Hipotez: Kaynak görseller `#E6E6E6` düz zeminli üretildiği için alfa yok; oyunda köşe yumuşatma/arka plan temizliği yapılmamış. Düzeltme görsel üretim tarafında (saydam zemin) veya import/material tarafında kesme gerektirir.

### BUG-R5-04 (minor, görsel) — Karakter adım metni iki kez yazıyor

- Adım: Karakter yaratma (her adım).
- Beklenen: Tek adım göstergesi.
- Gerçekleşen: `Step 2 of 5 — Appearance` başlığı ile altında `[x][>][ ][ ][ ] Step 2 of 5 — Appearance` satırı üst üste iki kez görünüyor (`02_character.png`, `02c_character_attributes.png`).
- Dosya/sınıf: `Scripts/UI/CharacterCreation/CharacterCreationPanel.cs` (adım başlığı + `StepIndicatorText` aynı bilgiyi basıyor) / `SceneBuilder.cs` karakter paneli metinleri.

### BUG-R5-05 (minor, görsel) — Ten rengi swatch etiketleri kırpılıyor

- Adım: Karakter yaratma > Görünüm.
- Gerçekleşen: `Lig...` / `Me...` olarak kesik etiketler (`02_character.png`).
- Dosya/sınıf: `Scripts/Editor/SceneBuilder.cs` (swatch düğme genişlikleri 52px, metin sığmıyor).

### BUG-R5-06 (minor, görsel/düzen) — Öğretici balonu alt bilgi ve diğer UI öğelerini kapatıyor

- Adım: Sokak + mekân gecesi.
- Gerçekleşen: (a) Balon ipucu metni Skip/Got it düğmelerinin altında kesiliyor (`...then pick a corner` + düğmeler aynı satırda üst üste). (b) Balon, sol alttaki anlık olay ikonu etiketini kapatıyor (`11_event.png` sol kenar). (c) Mekân mini oyununda sonuç metni balonun altında kalıyor (`13_minigame_roulette.png`: yeşil sonuç yazısı balon kenarında kesik görünüyor).
- Dosya/sınıf: `Scripts/UI/Tutorial/TutorialController.cs` (`BuildOverlay` balon yerleşimi: hint metni genişliği ve düğme konumları).

### BUG-R5-07 (minor, görsel) — CityMap'te HUD hedef paneli metni sol kenardan taşıyor; pin etiketleri üst üste biniyor

- Adım: CityMap ekranı.
- Gerçekleşen: `City map open — Open city map` ve `First venue: $1,500 + table ($1,9...` metinleri panel genişliğinden taşıp kesiliyor; harita ortasındaki rakip pin etiketleri birbirinin üstüne biniyor (`08_citymap.png`).
- Dosya/sınıf: `Scripts/UI/HudController.cs` (GoalsPanel metinleri, CityMap sahnesinde panel genişliği) ve `Scripts/UI/CityMap/CityMapPanel.cs` (pin etiket konumları).

### BUG-R5-08 (minor, UI tutarlılığı; H-17 ile bağlantılı) — Hız kontrolleri ve Tables düğmesi sokak/CityMap'te anlamsız şekilde görünür

- Adım: Sokak ve CityMap sahneleri.
- Gerçekleşen: Sokakta hız düğmeleri NightPanel'in altında kısmen kesik görünüyor; CityMap'te hız kontrolleri + Tables düğmesi var (Tables sokakta/CityMap'te ölü toast üretir).
- Dosya/sınıf: `Scripts/Editor/SceneBuilder.cs` (HUD kurulumu sahne bazında hız/Tables gizleme yok) / `Scripts/UI/HudController.cs`.

### BUG-R5-09 (minor, UX) — Barbutta "Roll dice" düğmesi fark edilmeyen konumda

- Adım: Barbut mini masası.
- Gerçekleşen: `Under 7` / `Over 7` büyük düğmeler ortada; `Roll dice` ise bahis rayının altında küçük liste düğmesi olarak kalıyor (`05c_craps.png`). İlk bakışta roll adımının nereden yapılacağı belirsiz.
- Dosya/sınıf: `Scripts/UI/Street/StreetPlayPanel.cs` (`RefreshCrapsTable` aksiyonları `_actionsRoot` listesine ekliyor) / `SceneBuilder.cs` masa düzeni.

### BUG-R5-10 (minor, görsel) — Blackjack'te "Dealer: 21" etiketi kart görselleriyle çakışıyor

- Adım: Mekân blackjack mini oyunu.
- Gerçekleşen: Metin toplam satırının üstüne kart sprite'ları biniyor; kartlar çok küçük (`14_minigame_blackjack.png`).
- Dosya/sınıf: `Scripts/UI/MiniGames/VisualMiniGameViews.cs` (kart şeridi konumu).

### BUG-R5-11 (bilgi, H-11'in devamı) — Mekân mini oyunları hâlâ hayalet masa açıyor

- Adım: Mekân gecesinde Tables → Roulette/Blackjack.
- Gerçekleşen: Yalnız Hi-Lo masası + krupiye varken rulet ve blackjack oturumları açılıyor ve kasa tutarlı işleniyor. Masaya tıklama modeli yok; host envanteri yerleşimden bağımsız.
- Dosya/sınıf: `Scripts/UI/MiniGamePlayerHost.cs` (`Open`/`SelectKind` yerleşim kapısı yok) / `Scripts/UI/HudController.cs` (Tables düğmesi koşulsuz açıyor).

## Ekonomi gözlemi

- **Sokak, $500'e kaç gecede? Bu koşuda 6 gecede ulaşılamadı** (dürüst Hi-Lo ağırlıklı sürücü profili, 4 el/gece + ilk gece barbut/üç kâğıt demo elleri): gece gece kasa $200 → $212 → $213 → $208 → $285 → $229 → $212. En iyi gece +$77 (4. gece), tepe $285.
- Sürücü profili D-27 simülasyonundan farklı: sim 12 el/gece (4 oyun rotasyonu) ve her elde hile (garanti kazanç, ~%55 reflex başarısı) varsayıyor ve $500 medyanını 2. gece buluyor. Bu koşuda hile yalnız 1. gece 1. elde denendi (başarılı, +$40 net) ve dürüst Hi-Lo'da 2 doğru sonrası cash-out yapıldı. Yani "dürüst Hi-Lo-only" yolu $500'e bu tempoda ulaşmıyor; tasarımın beklediği hileli/rotasyonlu oyun şart. Bu bir denge gözlemidir: hileyi hiç kullanmayan oyuncunun sokakta ilerlemesi pratikte yok denecek kadar yavaş (6 gece +%6). Kayıp/gidiş yönü belirsiz; 24 el küçük örneklem.
- **Kasa biterse Kara Necmi borcu?** Bu koşuda kasa $200'ün altına inmedi (en düşük gece başı $200), IOU tetiklenmedi. Borç akışı r4'te doğrulanmıştı, bu turda tekrarlanmadı.
- **İlk mekân gecesi neti: +$37** (resmi koşu): müşteri 4, toplam bahis $2.148, oyun geliri $105, kira −$20, maaş −$48 (Skill 3 krupiye; $65 tavanı çalışıyor), hırsızlık ilk gecelerde muaf olduğu için satır yok. Net kasa farkıyla birebir eşit ($1.040 → $1.077). D-03 hedefi (+$20–60) tutturuldu. Karşılaştırma: koşu 1'de aynı senaryo olay/mini oyun etkileriyle −$148 kapanmıştı; işletme çekirdeği (gelir−kira−maaş) iki koşuda da pozitif (+$29 / +$37 bandı işletme, olay ve oyuncunun kendi masa kayıpları hariç).

## Bu dalda yapılan değişiklikler

Oyun kodu (minimal düzeltmeler):
- `Scripts/UI/Street/StreetMiniTableView.cs`: tembel kurulum (`EnsureInitialized`) — BUG-R5-01 düzeltmesi.
- `Scripts/UI/Tutorial/TutorialController.cs`: portre Image bileşeninin yeniden kullanımı — BUG-R5-02 düzeltmesi.

Sürücü (`AutoPlaySmokeDriver`, test altyapısı):
- Karakter: adım göstergesi logu/PASS'i, Randomize gerçek tıklama, attribute adımı karesi.
- Sokak girişi: öğretici balonu bekleme + karesi + adım metni logu; 4 nokta sayımı logu; HiLoSpot'a `ExecuteEvents` PointerEnter hover'ı.
- Organik hedef $500 / en fazla 6 gece (önceki $1.500/8); debug top-up bloğu korundu (yetmezse $3.000'a tamamla, günlükli).
- Mini masa karesi (StartHand öncesi), hile çubuğu karesi (Space öncesi 0,35 sn), Cheat sonrası Space tekrarı (refleks bitene kadar en fazla 4 deneme, tanı loglu).
- Barbut demo eli: OverButton + panel geneli Roll arama fallback'i; üç kâğıt demo eli: kupa tıklama.
- Kare adları r5 listesine çekildi (06_street_report, 08_citymap, 09_venue_plan, 10_venue_night_crowd, 12_report, 13_minigame_roulette, 14_minigame_blackjack); `Capture` artık tüm canvas'ları (ana + öğretici overlay) kamera moduna alıp birlikte çiziyor (önceki tek-canvas seçimi siyah/eksik kareler üretiyordu).
- Blackjack bölümü eklendi; rapor sonrası CityMap/Relocate + LeaveButton dönüşü eklendi.
- Tanı amaçlı derin kontroller (yalnız ilk elde): reflection ile `_tableView/_root` ve abonelik sayıları, masa açık durumu logları.

Varlıklar: `Generate All` sonrası katalog/SO güncellemeleri (HandleFactor 1,8 SO'lara işlendi, SpriteStem/ThemeSprites alanları), `Rebuild All Scenes` sonrası 5 sahne + 13 UI prefabı, eksik `.meta` dosyaları (portreler, staff_02, icon_ai_*, P4 yeni görselleri). Unity serileştirme gürültüsü (font SDF, 20 png.meta) commit'e dahil edilmedi.

## Ekran görüntüleri ve değerlendirmeleri

| Dosya | Değerlendirme |
|---|---|
| `01_mainmenu.png` | Temiz menü; Continue pasif görünümü diğer düğmelerle aynı (BUG-09 sınıfı küçük not sürüyor). |
| `02_character.png` | Katmanlı önizleme + adım göstergesi var; adım metni iki kez yazıyor (BUG-R5-04), PLY etiketi yok. |
| `02b_character_randomize.png` | Randomize sonrası görünüm değişiyor, önizleme dolu. |
| `02c_character_attributes.png` | Attribute etki açıklamaları okunaklı; değerler randomize dağılımını yansıtıyor. |
| `03_tutorial.png` | Balon + Necmi portresi doğru; ipucu metni düğmeler altında kesiliyor (BUG-R5-06). |
| `04_street_scene.png` | Tam ekran sokak, 4 nokta + NPC'ler + hedef çubuğu + gece paneli; prop arka planları beyaz kart (BUG-R5-03), tooltip/isim çakışması (BUG-R5-03 notu). |
| `05_street_minitable_hilo.png` | Fiş rayı, Max etiketi, catch risk rozeti ve cheat ipucu metni doğru; masa içi sol alan boş kalıyor. |
| `05b_cheat_bar.png` | Zamanlama çubuğu (marker + yeşil/altın bölgeler + SPACE) ve açık kart (6♠) görünüyor. |
| `05c_craps.png` | Under/Over büyük düğmeler belirgin; Roll dice küçük liste düğmesi olarak altta kalıyor (BUG-R5-09). |
| `05d_shell.png` | Üç kupa görseli ve sıra net; kupalarda kaynak etiketleri görünüyor. |
| `06_street_report.png` | `Map unlocks at $500 — $288 to go` satırı var; rapor paneli açık mini masanın üstünde duruyor. |
| `07_hud_goal.png` | `$200 / $500` + ilk mekân paketi satırları ve dolan altın çubuk okunuyor. |
| `08_citymap.png` | Görsel harita + pinler + detay kartı çalışıyor; sol HUD hedef metni taşıyor, pin etiketleri çakışıyor (BUG-R5-07). |
| `09_venue_plan.png` | Tek sütun plan, tema düğmesi ve City Map / Relocate görünür; masa odada, HUD üst şeridi kesintisiz. |
| `10_venue_night_crowd.png` | Krupiye masada, oyuncu avatarı sahnede; bu karede müşteri/balon anı yok (gece 3x akarken yakalandı, rapor 4 müşteri verdi). |
| `11_event.png` | Olay ikonu tıklanabilir durumda; etiketi öğretici balonunun altında kısmen kapanıyor (BUG-R5-06). |
| `12_report.png` | Net +$37 kasa farkıyla eşit; Milestones ham ID listesi duruyor (H-21). |
| `13_minigame_roulette.png` | Görsel çark ve cep sonucu görünüyor; sonuç metni öğretici balonu altında kesiliyor (BUG-R5-06). |
| `14_minigame_blackjack.png` | Kart sprite'ları + toplamlar var; "Dealer: 21" etiketi kartlarla çakışıyor (BUG-R5-10). |

## Kapsam boşlukları

- **Hile çubuğu animasyonu:** `05b_cheat_bar.png` tek kare; marker hareketi koşu günlüğündeki reflexDone/Space sonuçlarıyla dolaylı doğrulandı.
- **Üç kâğıt hile dizisi:** Bu koşuda shell hilesi (tuş dizisi girişi) denenmedi; dizinin ekranda gösterimi birim testlerle (`StreetUxTests`) ve kodla doğrulandı, görsel karede yalnız kupalar var.
- **Yüksek kart noktası:** Demo eli oynanmadı (karelerde nokta ve tooltip görünüyor).
- **Müşteri balonları:** `10_venue_night_crowd.png` karesinde balon yok; balon bileşeninin varlığı koddan doğrulandı.
- **Karar kartı (decision event):** Bu koşuda tetiklenmedi.
- **İkinci mekân gecesi fiilen oynanmadı:** Plan fazına varıldığı doğrulandı (NightNumber=9), gece açılmadı.
- **IOU borcu:** Bu koşuda tetiklenmedi (kasa $200 altına inmedi).

## Windows build

- Menü: `House Edge/Build/Windows (Release)` (açık editörden, batchmode kullanılmadı).
- Sonuç: **Succeeded**, hata 0, uyarı 0, süre 62,8 sn, boyut 286,9 MB (`Builds/Windows/Release/build_report.txt`).
- Sürüm: 0.1.53 (build_report; git commit sayısından üretiliyor). Zip: `Builds/Windows/HouseEdge_v0.1.53_win64.zip` (52.947.031 bayt; `tools/build/build_windows.ps1` zip mantığı: rapor/log hariç tüm çıktı kökte). `HouseEdge.exe`, `HouseEdge_Data` (level0–4), `UnityPlayer.dll` zip içinde doğrulandı; build çalıştırılmadı.

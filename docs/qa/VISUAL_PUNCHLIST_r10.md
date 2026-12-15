# House Edge — Görsel Punch List r10 (VP10-01…VP10-26)

> Tarih: 15 Aralık 2026 · Dayanak: `docs/qa/VISUAL_GATE_r10.md` (42 kare, 125/42 = 2,98; kalibre kapı v2: **28/42 GEÇTİ**) · Kareler: `%TEMP%\opencode\qa10\screens\*.png` (42) · Taban: `origin/main` @ `f7ada85`
> P0 = kapıyı otomatik kapatır / sahibe gösterilemez (boş/placeholder/kesik/çakışma veya okunamayan core içerik) · P1 = okunurluk, katman, boş panel, veri tutarlılığı, (b) metin kesiği · P2 = cila/piyasa dersi.
> **Sayım: P0 7 · P1 11 · P2 8 = 26 madde.** (VP9'dan devir: 6 AÇIK + 9 KISMEN; 12 KAPANDI — kapanış tablosu `VISUAL_GATE_r10.md` §4.)

## Sahip etiketleri (r10)

| Etiket | Kapsam | Durum |
|---|---|---|
| `[FIX-17]` | Modal sırası (karar/rapor), öğretici gövdesi, toast kuyruğu/dedup/temizlik | Bu commit'te yok; çalışma worktree'si `fix/r10-modal-order-tutorial-toast` |
| `[FIX-18]` | Instant olay pini/ikonu, personel aday viewport'u, ranking başlık/semantik | `fix/r10-instant-staff-ranking` |
| `[FIX-19]` | Karakter NAME girişi + origin kartları, özet satırı | `fix/r10-character-name-origin` |
| `[FIX-20]` | Shell kupa gölgesi, Tier3 DECOR ikonları/kartı/varsayılan dekor | `fix/r10-shell-shadow-tier-decor` |
| `[P7]` | `chip_stack_10_a` (9.469 B opak placeholder), `ui_newspaper_template_a` (dosya hâlâ `ui_newspaper_template.png`, 1152×1536, cornerA=255) | Teslim bekliyor |
| `[P8]` | Kart yüzleri (`card_faces`: K/Q/J/A), oyuncu katmanları, item sprite reframe, gazete/ara sahne | Teslim bekliyor |
| `[P9]` | `dec_*` anlatı illüstrasyonları (bouncer, polis, hırsız…), `itm_stage_curtain_a`, `itm_vip_rope_a`, PLAY balonu | Kısmi: repoda yalnız `dec_fallback_backdrop`, `dec_placeholder_detective`, `dec_gold_glow`, `dec_gold_vignette` var |
| `[YENİ-9]` | Blackjack toplam biçimi (`05` → `5`) | Yeni |
| `[YENİ-10]` | Metin taşma/kırpma + toast kutusu boyut taraması (panel sağ payı, ellipsis, boş kutu) | Yeni |
| `[YENİ-11]` | Karar kartı modal chrome'u (X düğmesi 44×44, kontrast) | Yeni |
| `[YENİ-12]` | Yerleştirme hayaleti sınır/geçerlilik vurgusu + duvar arkası chibi görünürlüğü | Yeni |
| `[YENİ-13]` | Tier3 varsayılan dekor seti (FIX-20 ile birleşik) ve gerçek gece kanıt karesi | Yeni |
| `[YENİ-14]` | Plan katalog etki çipleri + hover açıklaması (MR-05) | Yeni |
| `[YENİ-3]` (devir) | Mini oyun/çuha seçili fiş, çip rayı, boş alan, SPIN vurgusu | r9'dan devir |
| `[YENİ-4]` (devir) | Şehir/ranking kompozisyonu, sağ boş bant | r9'dan devir |
| `[YENİ-5]` (devir) | Rapor veri semantiği + sayac/kolon doluluğu | r9'dan devir |

---

## 0. P0 — Engelleyici (7)

### VP10-01 — Karar kartı gece raporunun üstüne biniyor (BUG-R10-01) — **P0** — `[FIX-17]`
- **Ekranlar:** `12_report` (gece sonu; QA run-1 karesi "Table Fight" kararı rapor üstünde). Teslim edilen 42'lik sette run-1 karesi **yok**; `12_report.png` ve `19_decision_card.png` temiz kareler.
- **Kanıt (kare + kod):** 42 karede 12/19 temiz görünüyor çünkü `19` diag ile elden önce zorlanmış, `12` run-2'de karar tetiklenmemiş. Aynı commit'te iki independent olay gece kapanışında yarışıyor: `GameBootstrap.cs:171` `nightController.NightFinished += reportPanel.Show;` ve `EventManager.cs:163-203` `OnNightEnded()` → `CollectNightEscalations()` → `HandleSpawnedInstance()` (`EventManager.cs:350-360`) → `RaiseDecisionRequested` → `DecisionEventCard.Show()` (`DecisionEventCard.cs:977-980`). `DecisionEventCard.Show()` rapor açıkken kuyruklamıyor, `NightReportPanel.Show` karar açıkken beklemiyor; ikisi de kendi canvas'ında en üste çiziliyor.
- **Somut çözüm:** Gece kapanışı için tek bir modal kuyruğu: `OnNightEnded` sırasında doğan/kuyrukta bekleyen kararları `Show()` etme, `NightReportPanel` kapanana (`OnContinueClicked` / `AdvanceAfterReport`) kadar `PendingDecision` olarak tut. `DecisionEventCard.Show` içinde `NightReportPanel.IsVisible` ise kuyruğa al; rapor `Show` içinde `DecisionEventCard.IsShowing` ise karar kartını raporun `Continue`'suna zincirle. Aynı yaklaşımı `NarrativeModalChrome`/`ToastView.IsModalRootName` ile merkezî tek modal sahibine bağla. Davranış testi: `NightEnded` aynı frame'de hem rapor hem escalation kararı ürettiğinde ekranda yalnız rapor; Continue → karar.
- **Kabul:** Aynı frame'de üretilen rapor+karar senaryosunda karede yalnız rapor görünür; rapor modali kapanmadan `CardPanel`/`DecisionEventCard` aktif olmaz; `12_report` karesi hiçbir koşulda üstünde karar kartı taşımaz.

### VP10-02 — Öğretici kartı gövdesi hiç çizilmiyor (TMP `maxVisibleLines = 0`) — **P0** — `[FIX-17]`
- **Ekranlar:** Mekân (tamamen boş krem kart): `06_venue_night`, `09_venue_plan`, `10_venue_night_crowd`, `15_placement_ghost`, `25_tier2_night`, `25b_tier2_plan`, `26b_tier3_plan`. Sokak (gövde yok, yalnız gri ipucu): `03_tutorial`, `04_street_scene`, `07_hud_goal`.
- **Kanıt (piksel):** `03_tutorial.png` sokak kartında gövde dikdörtgeni x 178–678, y 804–912 → **54.000 pikselin tamamı birebir `rgb(244,241,232)` Cream100 (std 0,0, min=max=Cream100)**; kartta yalnız `Kara Necmi` + `GOT IT`/`SKIP TUTORIAL` + alt satırdaki gri `HintText` ("Press Got it, then pick a corner game.") var. `06_venue_night.png` (20,880)-(600,1000) kırpımı: 560×94 krem kart, `Kara Necmi` + `SKIP TUTORIAL` dışında **tek glif yok** (venue'da `HintText` da kapalı). QA r10'un "sokakta metin var" dediği satır `HintText`'tir; `BodyText` 42 karenin hiçbirinde yok.
- **Kök neden:** `Assets/_Project/Scripts/UI/Tutorial/TutorialController.cs:679` (venue kompakt) ve `:717` (varsayılan) `_bodyText.maxVisibleLines = 0;`. `TMP_Text.maxVisibleLines` varsayılanı `99999`'dur (`Library/PackageCache/com.unity.ugui@…/Runtime/TMP/TMP_Text.cs:1245`); `TextMeshProUGUI.cs:5105-5120`'de köşe konumları `i < m_maxVisibleCharacters && … && currentLine < m_maxVisibleLines` koşuluyla uygulanır; `currentLine = 0 < 0` yanlış olduğu için **tüm glif köşeleri `Vector3.zero`'a çekilir** → gövde hiç çizilmez. Aynı satır r9'da da vardı (`c4be6b6` öncesi); R9 kapısı bu yüzden 03/04'e "gövde metni var" diye yanlış puan verdi.
- **Somut çözüm:** İki satırdaki `maxVisibleLines = 0` atamalarını kaldır (varsayılan 99999 kalsın; üst sınır gerekiyorsa `maxVisibleLines = 6`). Venue kompakt dalda `body` gerçekten boşsa kartı hiç gösterme (`hasText` kontrolü zaten var; `_hintText` yalnız `body` dolu ve tek satır sığmıyorsa gösterilsin). `TutorialController.ApplyBubbleLayout` gövde rektini `height - 34 - 8` ile hesaplıyor; 1 satırlık venue kartında (94 px) gövde 52 px yüksekliğinde → 18 px metin rahat sığar. Piksel testi ekle: `VenuePlanPolishTests` / yeni `TutorialBodyVisibleTests` — `BodyText` objesinin mesh vertex/alpha sayısı >0 veya ekran kırpımında Cream100 dışı piksel >200.
- **Kabul:** `03/04/07`'de 22 px'lik gövde paragrafı, `06/09/10/15/25/25b/26b`'de 18 px'lik tek satır (ör. "Open the night when ready." / "Tap a table to sit.") görünür; hiçbir venue karesinde boş krem kart yok. `SKIP TUTORIAL` ile çakışma yok (metin sütunu x=88..532, buton x=396? — venue buton `width-12-152 = 396`'da başlıyor; gövde genişliği 460 → 532'ye taşıyor; `ApplyBubbleLayout` gövde genişliğini `min(width-88-12, width-88-172)` = **300 px** yap ki sağdaki `SKIP TUTORIAL` üstüne binmesin; 2 satırlık metinler için kart yüksekliği `TutorialVenueBubbleHeightFor` zaten 3 satıra kadar 130 px).
- **Not:** Düzeltme `[FIX-17]` kapsamındadır; r10 karelerinde P0 nedeniyle kapıdan düşen 7 kare + sokak 3 kare aynı satırla açılır.

### VP10-03 — Toast kuyruğu: stale yığın + aynı mesaj dedup'ı yok (BUG-R10-02) — **P0** — `[FIX-17]`
- **Ekranlar:** `09_venue_plan` (3 satır: "Hired." / "Trash cleared." / "Renovation complete."), `25b_tier2_plan` (3 satır: "Placed Hi-Lo Table (Standard)." / "Hired." / "Trash cleared."), `26b_tier3_plan` (2 satır: "Hired." / "No trash piles to clean."), `16_wardrobe`, `16b_wardrobe_scrolled`, `17_staff_panel` (dim arkasında sol kenarda "Renovation complete." kutusu), `15_placement_ghost` (sol ortada kutu).
- **Kanıt (piksel):** `09/25b/26b` karelerinde krem toast kutusu birebir **322×159 px, (30,586)-(351,744)**; içinde 3 tek satır, satır araları ~36 px (kutu alanının ~%65'i boş). `16/16b/17`'de aynı kutu modal dim'inin **arkasında** sol kenarda görünür (x 30–351). Ölçüm: `09` ve `25b`'de 3 farklı olay mesajı yığılmış; QA sürücü log'una göre `BUG-R10-02` aynı placement mesajı ardışık tıklamalarda tekrar ediyor (42 karede aynı-metin kopyası yakalanmadı; yığın + stale görünür).
- **Kök neden:** `Assets/_Project/Scripts/UI/ToastView.cs` `ToastQueue.Enqueue` (`:66-79`) aynı metni dedup etmiyor; `MaxVisible = 3`; `EnqueueReplacement` yalnız placement geri bildirimi yolunda (`PlacementModeController.cs:1324-1327`) kullanılıyor. `WardrobeShopPanel`/`StaffPanel`/`PlanPanelController` açılışında `ToastView.Clear()` çağrılmıyor; modal açıkken toast yalnız "güvenli şeride" taşınıyor, gizlenmiyor (`ToastView.cs:166-183, 425-435`).
- **Somut çözüm:** (1) `ToastQueue.Enqueue`: son görünen/kuyruktaki mesajla aynıysa (2 sn pencere) yeni giriş ekleme, süreyi baştan başlat. (2) Sistem/placement mesajları için `MaxVisible = 1`; genel mesajlarda aynı anda en fazla 2 ve her biri tek satır; kutu içeriğe göre boyutlansın (159 px yerine ~48-92 px). (3) Plan paneli/modal açılınca (Wardrobe, Staff, Report, Decision, Ranking, Seçim/Satın alma) `ToastView.Clear()`; `IsBlockingModalOpen()` true iken toast'ı hiç çizdirme (dim arkasında stale kutu yok). (4) `PlanPanelController` `Toast()` çağrıları aynı anahtarla tekilleştir (ör. "Hired." + aynı ad → tek).
- **Kabul:** `09/25b/26b`'de en fazla 1 mesaj, kutu yüksekliği ≤64 px; `16/16b/17/15`'te modal arkasında/yanında toast pikseli yok; sürücüde ardışık invalid-placement tıklamalarında tek kutu ve tek satır.

### VP10-04 — `05_street_minitable_hilo`: boş çuha + bet/başlat ipucu yok; `$10` fişi kod fallback'inde — **P0** — `[YENİ-3]` + `[P7]`
- **Ekran:** `05_street_minitable_hilo` (yan kareler `05b/05c/05d` aynı çuha düzenini paylaşıyor).
- **Kanıt (piksel):** Çuha alanı (420–1500 × 280–540) 280.800 px içinde yeşil felt rengi `rgb(38,95,61)` ve ±45 komşuluğu **%89,9**; tek içerik `Next card` kartı (1116–1262 × 299–539; 147×241 px, alanın %7,9'u). Sol yarı ve orta **bomboş**. Üstte yalnız "Hi-Lo case · bet $10–$30 · catch risk Low (~3%)" başlığı var; oyuncuya "fiş seç / START HAND'e bas" diyen bağlamsal ipucu yok. Alt satırlar "Max $30 · min $10 · cash $200" ve "Cheat: time the bar…" 14–16 px; panelin alt ~150 px'i boş. Fişler: `$10` mavi ikon + `$10` etiketi (artık beyaz kare değil) ama asset `chip_stack_10_a.png` hâlâ **512×512 RGBA, 9.469 byte, %100 opak, cornerA=255**; ekrandaki ikon `StreetMiniTableView.cs:206-212` / `SceneBuilder.Street.cs:193-199` fallback'i.
- **Kök neden:** `StreetMiniTableView` el öncesi durumunda masaya yalnız `Next card` destesini koyuyor; oyuncu kartı/elleri, bahis ipucu katmanı ve operatör avatarları yok. P7 fişi gelmediği için `$10` prosedürel fallback.
- **Somut çözüm:** (1) Felt'in sol yarısına boş "your hand" yer tutucusu: "Pick a chip and press START HAND" (18 px, krem %80) + 3 fiş/ipucu satırı (min $10 · max $30 · cash). (2) Alt bilgi satırını (Max/min/cheat) felt altındaki sağ boşluğa taşı veya 3 sütunlu bir "nasıl oynanır" şeridi yap; panel alt boşluğunu 40 px'in altına indir. (3) `[P7]` `chip_stack_10_a` gerçek asseti gelince `IsPlaceholderFile`/`UseChipFallback` yolunu kapat ve aynı sprite'ı seçili fişte altın halka ile kullan. (4) Aynı boşluk şablonunu `05c/05d` için de doldur (bkz. VP10-15).
- **Kabul:** `05` çuhasında kullanıcı elini/başlangıç kartını ve tek satır ipucunu görür; yalın yeşil oranı <%60; `$10` için fallback yolu kapalı; alt boşluk <40 px.

### VP10-05 — `06b_instant_event`: dünya-uzayı olay pini/ikonu yok, ikon log satırında ~20 px — **P0** — `[FIX-18]`
- **Ekran:** `06b_instant_event` (ayrıca `10/25` EVENT LOG satırları).
- **Kanıt (piksel):** `06b` sahnesinde (420–1660 × 120–820) "Mess on the Floor" olayına ait hiçbir pin/ikon yok; `06_venue_night` ile fark yalnız EVENT LOG kartı (28–360 × 300–410), chibi animasyonu ve 1-2 küçük parlama. Log satırı ikonu `EVENT LOG` kartı içinde ~20×22 px gri/renkli çöp kovası; R-15'te olaylar büyük (56–64 px) kırmızı/turuncu daire pinleriyle masanın üstünde. EVENT LOG tek satır ("Mess on the Floor").
- **Kök neden:** `Assets/_Project/Scripts/UI/InstantEventBar.cs:159-260` `CreateIcon` yalnız `_iconsRoot` altında (EVENT LOG kartı) satır üretiyor; `ResolveIconSprite` (`:277-297`) kart ikonunu 26 px `Image`'a basıyor. Dünya-uzayı pin / `VenueCrowdController` bağlantısı yok (`IconsRoot` sahnede EventLogCard'ın altında).
- **Somut çözüm:** Olay tipine göre (`icon_ai_event_trash`/`trophy`/`pipe`) sahne üzerine 56×64 px altın halkalı pin ekle: hedef masa/oda üstünde 2 sn pulse + kırmızı halka; aynı `InstanceId` ile log satırına tıklayınca pin highlight olsun. Log satırı ikonunu 28 px ve tam doygun renge çıkar, satır yüksekliğini 40 px yap; olay yoksa kartı gizle. P0 sayılma nedeni: karede olayın nerede olduğu okunmuyor (R-15 ile karşılaştırıldığında işlev kaybı).
- **Kabul:** `06b`'de en az 1 görünür dünya pini (≥56 px) ve log satırı ikonu ≥28 px; pin ile log aynı olay adını taşıyor.

### VP10-06 — `17_staff_panel`: 2. aday satırı panel altında kesik, 3. aday yok, scroll ipucu kenarda kırpık — **P0 (b)** — `[FIX-18]`
- **Ekran:** `17_staff_panel`.
- **Kanıt (piksel):** Aday bölümü: 1. aday `Zeynep Demir · Cleaner` tam (y≈760–856); 2. aday `Olga Ricci · Waiter` y=760+? (kırpımda y≈850–900) **skill satırı y≈900'de panel alt çizgisinin dibinde kesik**; 3. aday hiç görünmüyor. `Scroll for assignments and locked roles below` yazısı panel alt altın çizgisi üzerinde/altında kırpık (crop 300,820–1620,960). Viewport içi `#223B4F` satır zemini y=900'de bitiyor, panel iç zemini `#1D1836` y≈910'da başlıyor.
- **Kök neden:** `Assets/_Project/Scripts/UI/Staff/StaffPanel.cs`: `ViewportHeight = 656f` (`:53`), `RosterRowHeight = 124` (`:29`), `CandidateRowHeight = 96` (`:30`), `ScrollHintTop = 782f` (`:54`); 3 çalışan + başlık + 3 aday içerik yüksekliği viewport'u aşıyor ve `scrollHint` viewport dışına sabit → hem row kesiliyor hem yazı çizgiye biniyor.
- **Somut çözüm:** Aday/çalışan satırlarını sıkıştır (`RosterRowHeight 124→108`, `CandidateRowHeight 96→84`, `HeadingHeight` 8 px azalt) veya modal panelini 40 px uzat (`ViewportHeight 656→700`); 3 adayın tamamı ilk açılışta görünsün; `ScrollHint`'i viewport'un altına, panel iç paydasına (y=panelHeight-40) taşı veya kaldır. `RectMask2D`'nin satır ortasında kesmesini engellemek için scroll kesme noktasını satır sınırına hizala (içerik yüksekliği viewport'un katı). Silah: `FormatScrollHint` yalnız `contentHeight > viewport + 0.5` ise ve gerçekten taşan bölüm varsa.
- **Kabul:** `17`'de 3 aday da tam görünür (veya kesik satır yok, temiz scrollbar); scroll ipucu hiçbir çizgiyle çakışmaz.

### VP10-07 — Yüz kartları ve As boş krem görünüyor (K♥, A♠) + `Dealer: 05 + ?` — **P0 (a)** — `[P8]` + `[YENİ-9]`
- **Ekranlar:** `14_minigame_blackjack`, `14b_blackjack_ten`.
- **Kanıt (piksel):** `14`: oyuncunun K♥ kartı (866–952 × 470–610) **düz krem dikdörtgen**, ortasında ~20 px `K♥`, köşe indeksi yok, kırmızı pip/figür yok. `14b`: `10♥` doğru (6+4 kupa pips, köşe indeksi 10), ama aynı elde A♠ kartı (866–952 × 470–610) düz krem + ortada ~18 px `A♠`. Üstte `Dealer: 05 + ?` (baştaki sıfır) ve `14b`'de `Dealer: 10 + ?`. (QA raporundaki "14b 10♣" etiketi yanlış; karede 10♥.) Kart asset'leri 256×360 RGBA %96,8 opak; 10'lar düzeldi, K/A (ve muhtemelen Q/J) yüzleri yarım.
- **Kök neden:** `Assets/_Project/Art/Cards/card_<suit>_<rank>.png` üretimi (`tools/art/generate_card_faces.py`, `card_faces_atlas_a.png`) sayı kartları için pip düzeni basıyor; yüz kartı/As için yalnız merkez glif bırakıyor. `MiniGamePlayerHost` `Dealer: " + total.ToString("00") + " + ?"` benzeri iki haneli format kullanıyor (`DealerTotalLabel` — `MiniGamePlayerHost.cs` içinde `Dealer:` metni).
- **Somut çözüm:** `[P8]` `card_faces` teslimi: K/Q/J için köşe indeksi + çift yönlü harf/rengi belli standart yüz şablonu (veya R-12/R-21'deki gibi sade kraliçe/vale/kral illüstrasyonu), A için büyük orta maça + köşe indeksi (mevcut sayı kartlarıyla aynı kenar payı, 256×360). `[YENİ-9]` Dealer toplamını `total.ToString()` (0–21, iki hane zorlaması yok; 1–9 arası tek hane) yap; `Dealer: 5 + ?` / `Dealer: 10 + ?`. Ayrıca `14`'teki K♥ + 3♥ toplamı "You: 13" ile tutarlı kalır.
- **Kabul:** 14/14b'de tüm kart yüzleri (A, 2–10, J/Q/K) köşe indeksi + pip/yüz okunur; krem boş kart yok; `Dealer: 5 + ?`/`Dealer: 10 + ?`; 10♥/10♠/10♣ doğru.

---

## 1. P1 — Okunurluk, katman, boş panel, veri (11)

### VP10-08 — `16_wardrobe` / `16b_wardrobe_scrolled`: "Quality: Standard" panel kenarında kesik (b) — **P1 (b)** — `[YENİ-10]`
- **Kanıt (piksel):** Sağ üst modal içi metin altın bbox'ı x=1380…**1577**, y=202–249; modalın sağ altın dikey kenarı x=**1572–1575** → metin panel çizgisini 5 px aşıyor, son `d` harfi kesik (`Standar|d`). 16 ve 16b'de birebir aynı. (b) metin kırpılması otomatik KALDI; bu yüzden iki kare de kapıdan düştü.
- **Kök neden:** `WardrobeShopPanel` başlık sağ metni (`Quality: Standard`) sabit genişlik/konumla panelin sağ iç paydasını hesaba katmadan yerleştiriliyor (`SceneBuilder.Modals.cs` içindeki wardrobe panel kurulumu + `WardrobeShopPanel.ApplyQuality` benzeri satır).
- **Çözüm:** Sağ üst metni `anchorMax=(1,1)` + `offsetMax=(-16, -18)` ile sağa hizala; `Quality: Standard` → `Quality: Standard` sığmıyorsa `Standard Quality` veya `Standard` kısalt; `preferredWidth` ölçümüyle panel iç genişliği - 16 px güvenli pay uygula. Benzer taşma taraması tüm modallar için yap (sağ kenar kontrolü testi).
- **Kabul:** `16/16b`'de metnin sağ ucu panel kenarından ≥12 px içeride; (b) temiz.

### VP10-09 — `26b_tier3_plan`: Tier3 DECOR `TH` monogramı, minik ikonlar, kesik açıklama, sahnede dekor yok — **P1** — `[FIX-20]` + `[P8/P9]`
- **Kanıt (piksel):** `26b`: DECOR sekmesi kartları: Theme kartı görsel alanında **`TH` monogramı 124×62 px**; Chandelier ikonu **31×45 px**, Neon Sign **69×74 px**, Plant **19×27 px** (kart görsel alanı 208×136). `Tap to change the decor th…` ellipsis (kart içi ikincil metin). Sahne (300–1120 × 150–860): kırmızı-altın baklava halı ✓, kırmızı lambri ✓, 3 yeşil masa + ~13 chibi; **bar tezgâhı, avize, sahne, VIP halatı yok** — Tier3 önizleme yalnız katalog kartlarında, sahnede değil.
- **Kök neden:** `PlanPanelController.cs:593-602`: `view.AddItemCard("DecorThemeCard", null, "TH", themeLabel, …)` → sprite yerine sabit `"TH"` monogramı; tıklama yalnız `_selectedDecorTheme = NextDecorTheme(...)` + `RaiseStateChanged()` (sahne önizlemesi yok). `PlanPanelController.cs:625` `view.ResolveItemSprite(item.Id)` 512×512 `itm_chandelier_standard_a.png` (opak bbox 56×78 = %1,7 doluluk), `itm_plant_standard_a.png` (36×46 = %0,6), `itm_neon_sign_standard_a.png` (120×131 = %5,6), `itm_bar_counter_standard_a.png` (103×78 = %3,1) gibi **küçük içerikli tuvalleri** gösteriyor; 256×256'sı %52–77 dolu olan `ui_rp3_card_chandelier/plant/neon_sign/bar_counter` kart görselleri kullanılmıyor. Açıklama `TextOverflowModes.Ellipsis` ile kesiliyor.
- **Çözüm:** (1) `DecorThemeCard` için `sprite` ver (tema ikonu/4’lü tema paleti veya `ui_rp3_card_*` tema kartı), `"TH"` monogramını kaldır (sprite yoksa palet şeridi çiz). (2) Katalog kartlarında `ResolveItemSprite` önce sıkı kırpılmış (tight-crop) item sprite'ını, yoksa `ui_rp3_card_<id>` illüstrasyonunu kullansın; 512 tuvalleri 256'ya kırp (asset tarafı `[P8]`). (3) Açıklamayı 2 satır wrap + ellipsis'siz ("Tap to change the decor theme" 32 karakter → sığar; başlık/kart genişliği 12 px azalt veya font 14). (4) `[FIX-20]` tier varsayılan dekoru: Tier3'te `bar_counter` + 2 tabure + `chandelier` + `stage_platform` + perde + VIP halatı **baştan yerleştirilmiş** olsun; DECOR sekmesinde karta basınca tema/parça sahada geçici hayalet/önizleme olarak 0,15 sn gösterilsin. (5) `26_tier3_night` için gerçek gece karesi (karar kartı olmadan) yeniden çekilsin `[YENİ-13]`.
- **Kabul:** `26b`'de Theme kartı monogramsız görsel; Chandelier ≥110 px, Plant/Neon ≥90 px; açıklama kesiksiz; `26`/`26b` sahnesinde bar + avize + sahne görünür.

### VP10-10 — `18_ranking`: başlık metni canlı tabloyla çelişiyor (BUG-R10-08) — **P1** — `[FIX-18]`
- **Kanıt:** `18`: Başlık `First ranking table opens on Night 7` (altın, 32 px) + alt metin `Live standings shown below — weekly tables post every 7 nights.`; hemen altında `CITY LEADERBOARD · WEEKLY TABLE` kartı `Posted night 7` ve 4 dolu satır (Golden Palace $15,000 / Velvet Club $6,000 / Harbor Coffee $1,500 / Lucky Tony (YOU) $0). HUD `NIGHT 8`.
- **Kök neden:** `RankingPanel.cs:44-46` `EmptyTitleText = "First ranking table opens on Night 7"` sabit başlık; `PrepareEmptyStateChrome`/`Show` canlı satır gösterse bile bu başlığı değiştirmiyor.
- **Çözüm:** `Show` içinde gece ≥7 ve tablo doluysa başlığı `City rankings — Week 1` / alt metni `Posted night 7 · updates every 7 nights` yap; boş-durum başlığı yalnız `Night < 7` için. `FIRST TABLE · NIGHT 7` butonunu da gece 8+ için `CLOSE` yap veya kaldır.
- **Kabul:** Night 8 karesinde başlık, alt metin, rozet (`Posted night 7`) ve tablo aynı durumu anlatır.

### VP10-11 — `02/02b/02c`: NAME girişi ve origin kartları hâlâ yok; özet satırı `Venue:` taşıyor — **P1** — `[FIX-19]`
- **Kanıt:** `02`: üstte yalnız `No name yet · Male · Hair 1/4 · Face 1/3 · Skin 2/3 · Outfit 1/2`. `02b`: `Jack Mercer "Velvet" · Male · Hair 3/4 · … · Outfit 1/2 · Venue: Blue Lantern`. `02c`: `Lucky Tony "Tony" · … · Outfit 1/2 · Venue: Harbor Lounge`. R-11'de üstte 360×56 `NAME: LUCKY TONY` giriş kutusu (kalem ikonu), sağda 4 origin kartı (Street Dealer/Club Manager/Smuggler/High Roller + etkileri) var. Sağ kart altı boş, `flat3 %77,8`.
- **Kök neden:** `SceneBuilder.Modals.cs` `BuildCharacterCreationPanel` adım 2/5'te input + origin kartlarını kurmuyor; `CharacterCreationPanel` yalnız özet metnini güncelliyor; `Venue:` etiketi özet biçimlendiricisine sonradan eklenmiş.
- **Çözüm:** Üst kapsülün altına 360×56 koyu lacivert input (krem metin, altın çerçeve, kalem ikonu) ve sağ karta 4 origin kartı (başlık + 1 satır etki + seçili altın çerçeve) ekle; `origin` seçimi `GameState` başlangıç bonusuna bağlansın. Özet satırından `Venue:` alanını çıkar (veya `Origin:` yap); ad girildikçe `No name yet` → girilen ad.
- **Kabul:** `02/02b/02c`'de düzenlenebilir NAME kutusu ve 4 origin kartı görünür; `02b` randomize adı özet + kutuya yansır.

### VP10-12 — `19`/`26` karar kartı X düğmesi 33×33 koyu kutu, düşük kontrast — **P1** — `[YENİ-11]`
- **Kanıt (piksel):** `19` (ve `26`) sağ üstte X düğmesi: kutu rgb(42,56,73) `#2A3849`, bbox **(1408,253)-(1440,285) = 33×33 px**; panel zemini rgb(29,24,54) `#1D1836` → kutu-zemin parlaklık farkı düşük; içindeki `x` ~12 px beyaz. Diğer modallar (`03_hand` X krem daire, 16/17 `Close` krem hap, 08b/24 krem buton) ile tutarsız; 44 px dokunma hedefinin altında.
- **Kök neden:** `DecisionEventCard.EnsureCloseButton` (`DecisionEventCard.cs:1454-1517`): `CloseSize = 38f` tasarım birimi (~33 px ekrana yansıyor), `image.color = UiTheme.GoldBorder` ama iç fill koyu; `NarrativeModalChrome` krem/gold daire dilini bu düğmeye uygulamıyor.
- **Çözüm:** 44×44 px krem/gold daire (veya `NarrativeModalChrome`'un diğer X düğmesiyle aynı sprite), koyu lacivert 18 px `×`, hover'da altın glow; `CloseButtonRect` testini 44 px'e göre güncelle.
- **Kabul:** `19/26`'da X düğmesi ≥44×44 px ve kutu/panel kontrastı ≥4,5:1; diğer x/Close düğmeleriyle aynı aile.

### VP10-13 — `15_placement_ghost`: hayalet ahşap odanın dışında/kenarında, geçerlilik vurgusu yok — **P1** — `[YENİ-12]`
- **Kanıt (piksel):** `15`: kırmızı yarı saydam Hi-Lo masası **(450–700 × 690–880)**; oda ahşap zemini bu noktada bitmiş, hayalet koyu dama desenli dış zemin/duvar dibinde asılı; döndürme sonrası `ghostValid=False ghostCell=(10,-3)` (log). Geçerli/geçersiz hücre outline/X yok, ızgara vurgusu yok.
- **Kök neden:** `PlacementModeController` (`PlacementModeController.cs:876-984`) `preview.IsValid == false` iken de aynı hayalet prefab'ını çiziyor; `IsometricGridMath.WorldToCell` sonucu oda grid sınırları dışında `(10,-3)` bile ghost'u kırpmıyor. Ayrıca `VenueRoomRenderer` duvar arkasındaki chibileri yarı saydam çiziyor (`06/26b`'de duvar içinden hayalet chibi görünüyor).
- **Çözüm:** `ghostValid=false` ise kırmızı X + hücre kırmızı outline; hücre oda sınırı dışındaysa hayaleti gizle veya opak kırmızı çerçeveye kırp (`RectMask2D` oda zemini). Geçerli hücrede yeşil hücre outline + yumuşak gölge. Duvar arkası chibi için maskeleme/opaklık: ya tam gizle ya da sabit %35 saydamlık yerine duvar arkasında hiç çizme (yalnız kapı/boşluk görünür).
- **Kabul:** `15`'te hayalet yalnız oda zemini sınırları içinde, hücre vurgusu görünür; `06/26b`'de duvar arkasından sızan yarı saydam chibi yok.

### VP10-14 — `05d_shell`: kupalarda temas gölgesi yok (VP9-11) — **P1** — `[FIX-20]`
- **Kanıt:** `05d`: 3 kupa (640/925/1210, 470–650) yeşil çuha üzerinde yüzüyor, altlarında elips gölge/kontak yok. İkinci kupa ekosu bu turda görülmedi.
- **Kök neden:** `VenueRoomRenderer`/`VisualMiniGameViews` shell kupa sprite'ı (`itm_shell_cup_a.png`) gölge katmanı olmadan tek `Image` olarak çiziliyor; `StreetMiniTableView`/shell görünümünde gölge eklenmemiş.
- **Çözüm:** Her kupanın altına 90×22 px, 0,45 alpha siyah elips (`ui_shadow_soft` veya runtime `Image`); kupa kalkarken gölge hafif büyüsün (scale 1,0→1,08). Tek kupa sprite'ı kullan (animasyon kopyası yok).
- **Kabul:** `05d`'de 3 kupa + 3 gölge; kupa altı zemine oturuyor.

### VP10-15 — `05b/05c/05d`: çuha alanı ve sağ üst toast kutusu boş; mini masa iskeleti çok seyrek — **P1** — `[YENİ-3]` + `[YENİ-10]`
- **Kanıt:** `05b`: sağ üst krem kutu ~**220×214 px**, içinde tek satır "Watch the marker – press Space in the zone." — %80 boş; çuha alt ~130 px boş. `05c`: çuhada yalnız "Pick under or over 7, then roll." + 2 kapsül; zar/alan yok, alt ~170 px boş. `05d`: 3 kupa + 1 satır ipucu; kupa altı ~150 px boş.
- **Kök neden:** `StreetMiniTableView` el öncesi/oyun içi durumlar için yalnız minimal eleman koyuyor (`SceneBuilder.Street.cs` çuha/alt panel); toast `Show` sabit yükseklik kutusu kullanıyor.
- **Çözüm:** `05b` talimatını çuhaya/üst şeride taşı veya kutuyu içeriğe göre 64 px'e indir. `05c`'ye zar tepsisi (2 zar yuvası + alt toplam satırı), `05d`'ye kupa altı gölge + kaldırma sonrası top/ipucu satırı ekle; alt panellerdeki `Max/min/cheat` üçlüsünü tek satır çip şeridine çevir.
- **Kabul:** Üç karede de çuha anlamlı dolu (yalın yeşil <%60); talimat kutusu içerik boyutunda; alt boşluk <40 px.

### VP10-16 — Mini oyunlarda seçili fiş vurgusu yok, `08c` SPIN düz sarı bar, alt bantlar boş — **P1** — `[YENİ-3]`
- **Kanıt:** `08c`: bet satırında 10/25/50/100/500 fişleri aynı koyu görünüm (seçili olan `BET $25` yalnız metin), `SPIN` düz sarı bar; alt ~70 px boş. `13/13b/14/14b`: seçili fiş yok; alt bantta çip rayı/CLEAR/REPEAT/DOUBLE yok (13b'de ~70 px). `08`: `PLAY AGAIN` yeşil ✓, previous kartlar ~54×72 küçük, alt 70 px boş.
- **Kök neden:** `MiniGamePlayerHost` bet satırı fişlerini tek stil ile basıyor, seçili fiş için altın halka/scale yok; slot SPIN görseli düz `Image` (pill sprite kullanılmıyor).
- **Çözüm:** Seçili fişe 2 px altın halka + 1,08 scale + hafif glow; `SPIN`'i `UiRoundedStyle` yeşil pill (R-21 `SPIN`) yap; alt banta 6 fişli ray + `CLEAR/REPEAT/DOUBLE` ikincil butonları; Hi-Lo previous kartlarını 72×100'e büyüt. `BET $25` metnini "BET $25 · 1 fiş" ile seçimi iki kez kodla.
- **Kabul:** Hangi fişin seçili olduğu tek bakışta; SPIN yeşil pill; alt bant doluluğu <40 px boşluk.

### VP10-17 — Gece sahneleri: kalabalık 8–10 chibi, oturan az, bar/avize/sahne yok; `26` gece karesi karar kartıyla örtülü — **P1** — `[P8]` + `[YENİ-13]`
- **Kanıt:** `06` ~8 chibi (2 masa + rulet/craps), `10` ~10 chibi (ayakta, masalarda oturan yok), `25` ~8 chibi (5 masa, mor neon, küçük tezgâh), `26b` arka plan ~13 chibi (3 masa, kırmızı halı). Hiçbirinde bar tezgâhı + tabure + şişe rafı, avize, sahne/perde, VIP halatı yok (R-17/R-16/R-20'de belirgin). `26_tier3_night.png` içeriği Commissioner Haydar karar kartı; doğrudan tier3 gece karesi yok.
- **Kök neden:** Item kataloğunda `bar_counter`, `chandelier`, `stage_platform` var (`ItemCatalogDefaults`), `TierLightRig` tanıyor; ama tier layout'larında varsayılan yerleştirilmiş değil ve PLAN varsayılan olarak GAMES sekmesini açıyor. Karar kartı gece karesini tetikleme zamanlaması QA sürücüsünde gece ortasına denk gelmiş.
- **Çözüm:** `[FIX-20]` + `[P8]` tier başına default decor set (Tier1: bar + 2 tabure + 2 ampul; Tier2: bar + oturma + neon; Tier3: bar + avize + sahne + perde + VIP halatı); ambient roller (bar 2, giriş 1, seyirci 2) + masaya oturan müşteri sprite'ı (`chr_customer_*_sit_01` mevcut!). `[YENİ-13]` `26_tier3_night` karesini karar kartı olmadan yeniden çek (19/26 diag sırası).
- **Kabul:** `06/10/25/26`'da bar + en az 2 tabure + avize/sahne; 10'da en az 3 oturan chibi; `26` gerçek gece görünümü.

### VP10-18 — `03/04/07` sokak öğretici kartı gövdesiz + `PLAY` hapı küçük etiket — **P1** — `[FIX-17]` + `[P9]`
- **Kanıt:** `03/04/07` kartları 860×226; gövde dikdörtgeni (178–678 × 804–912) 54.000 px birebir Cream100 (VP10-02); yalnız gri `HintText` satırı (Ink600, 18 px) var. `04`'te altın `PLAY` hapı yalnız "PLAY" (~64×28 px), R-18'deki altın balon "PLAY HI-LO" + oyun ikonu.
- **Kök neden:** VP10-02 ile aynı `maxVisibleLines = 0`; `PLAY` hapı `StreetSceneController` hover etiketi, R-18 balonu değil.
- **Çözüm:** `maxVisibleLines` düzeltmesiyle gövde 22 px görünür; hint'i 16 px Ink600'e sabitle. `PLAY` hapını "PLAY HI-LO" (16 px bold + ikon) ve alt balon şeklinde 18 px yap; diğer prop'lara da hover'da aynı balon. (Bu maddeki gövde kısmı VP10-02 kapanınca otomatik doğrulanır.)
- **Kabul:** `03/04/07`'de 2–3 satır gövde + 1 satır ipucu okunur; 04'te altın balon "PLAY HI-LO" tam ad.

---

## 2. P2 — Cila / piyasa dersleri (8)

### VP10-19 — Piyasa juice'u yok (MR-04/06/07/09/12/13) — **P2** — `[YENİ-3]` + `[YENİ-5]`
- **Kanıt:** `13b`'de `RESULT: WON · PAYOUT $50 · NET +$25` satırı var; kart üstü `+$25` pop, altın parçacık yok. `12` NET PROFIT statik. HUD değerleri statik. Masalarda diegetic `+$X` chip yok (`06/10/25`). Tier geçişinde ışık nabzı yok. Operatör 2-frame tepkisi yok.
- **Çözüm:** Sonuç anında `NumericPop`/`CoinBurst` (mevcut RP-5 altyapısı) tetikle; rapor NET değerine 0,4 sn count-up + kart 1,04→1,0 nabız; masa üstü `+$X` chip'i; tier geçişinde 1,2 sn light lerp.
- **Kabul:** Mini oyun kazanç karesinde en az 1 yüzen `+$X`/parçacık; rapor değeri animasyon sonu HUD ile mutabık.

### VP10-20 — Rapor kolonları seyrek (06/12 income 1 satır, %45–55 boş) — **P2** — `[YENİ-5]`
- **Kanıt:** `06`: INCOME'da yalnız "Won on the street +$18", EXPENSES "No expenses tonight"; sütunların ~%60'ı boş, alt "Hands played: 6". `12`: INCOME yalnız "Gaming revenue +$820"; EXPENSES 4 satır; sağ kolon karta göre dolu.
- **Kök neden:** `NightReportPanel` yalnız sıfır olmayan kalemleri listeliyor; R-09'daki 5+5 ikonlu kalem yapısı yok.
- **Çözüm:** Income/expense için sabit 5+5 satır (0 değerler %45 soluk + ikon); sokak raporuna "Street winnings / Tips / Side bets" iskeleti; boş sütun yerine 7-night chart veya notlar kutusu.
- **Kabul:** `06/12`'de modal zemin doluluğu ≤%60; her iki sütunda ≥4 satır.

### VP10-21 — `08b/24` sağ 520 px boş bant + `18` arkasında çifte harita — **P2** — `[YENİ-4]`
- **Kanıt:** 08b/24 harita panelleri x≈1400'de bitiyor; 1400–1920 düz slate. `18` arkasında şehir haritası ve `CITY MILESTONES`/`CITY LEADERBOARD` kartları soluk ama görünür.
- **Çözüm:** Relocate onayında sağ panele "Old vs New" karşılaştırma kartı (kira, kapasite, taşıma) veya haritayı 1920'ye genişlet; ranking modalı açıkken arka şehir panellerini karartma derecesini %85'e çıkar veya yalnız haritayı bırak.
- **Kabul:** 08b/24'te sağ bantta anlamlı içerik; `18`'de arka kartlar okunmaz.

### VP10-22 — `20/22` anlatı cilası: alıntı 2 satır, ara sahnede konuşmacı portresi yok — **P2** — `[P8]`
- **Kanıt:** `20` alıntı kutusu ~155×250, 2 satır + "— Old Docks Proverb"; `22` altyazı 20 px, sağ üst `1/3`, sol alt hoparlör portresi/isim kutusu yok (R-08'de `SERGEANT O'MALLEY` + portre). `22` r9 ile piksel-özdeş.
- **Çözüm:** Alıntıyı 4 satıra çıkar veya kutuyu 110 px'e kısalt; fotoğrafı 560×300'e büyüt. `22`'ye 96×96 portre + isim kutusu, altyazı 24 px (`CutscenePlayer` portre alanı ekle).
- **Kabul:** `20` alıntı kutusu ≥%70 dolu; `22`'de konuşmacı portresi + ad kutusu var.

### VP10-23 — `27_settings` onay dili tutarsız — **P2** — `[YENİ-10]`
- **Kanıt:** `27`: `Fullscreen` yanında boş gri kare, `Kara Necmi tips` yanında yeşil daire; ikisi de toggle. Panel arkasında logo `E`'si kesik.
- **Çözüm:** İkisini aynı 28×28 krem/altın çerçeveli toggle + yeşil onay işareti yap; panel arka planını %85 opak yap veya logoyu panel açıkken gizle.
- **Kabul:** İki toggle aynı görsel dil; arka logo kesiği yok.

### VP10-24 — PLAN paneli: etki çipleri/hover yok, sahneyi %27 kapatıyor — **P2** — `[YENİ-14]` + `[FIX-17]`
- **Kanıt:** `09/25b/26b` kartlarında `+4 Cap. +2 Att.` düz 16 px metin; hover'da tek satır açıklama/çip ikonu yok (R-19'da ikonlu çipler ve `$0/n` çipleri var); panel 520 px, plan fazında sahnenin sağ ~%27'sini kaplıyor.
- **Çözüm:** `+Cap/+Att/-Upkeep` için 20 px ikon + kapsül; hover'da 1 satır sembol açıklaması ("Charisma = daha iyi bahisler"); `QUALITY` çipini altın çerçeveyle belirginleştir; paneli `Tab` ile katlanabilir yap.
- **Kabul:** Kartta ≥2 etki çipi; hover açıklaması tek satır; klavye ile panel katlanabiliyor.

### VP10-25 — Sokak prop ölçek ve etiket dili — **P2** — `[P9]` + `[P8]`
- **Kanıt:** `03/04/07`: `High-card lamp` ~35×45 px yeşil levha; `Hi-Lo case`/`Barbut wall`/`Shell box` krem kapsülleri prop'tan büyük; 4 prop + 4 chibi sabit; R-18'de prop üstünde ikon+ad, hover'da `PLAY HI-LO` balonu.
- **Çözüm:** High-card lamp'ı 70×90 px'e büyüt veya masaya al; etiketi 24 px ikon + 14 px ad kapsülüne küçült; hover'da altın balon (VP10-18 ile aynı iş).
- **Kabul:** Etiket prop'u ezmiyor; 4 oyun noktası da hover balonlu.

### VP10-26 — Gece sahnelerinde duvar arkası chibi'lerin yarı saydam sızması + harita/kalabalık ince ayar — **P2** — `[YENİ-12]`
- **Kanıt:** `06` sağ alt odada duvar arkasında sarı şapkalı chibi yarı saydam görünüyor; `26b` sol altta benzer hayalet chibi; `08_citymap` leaderboard 4 satır (R-04: 5), footer 2. satır alt kenara sıkışık; `08b/24` `Sold for +$…` düşük vurgu.
- **Çözüm:** Duvar arkası chibi'leri ya tamamen maskele ya da opak `FadeOut` yerine yalnız görüş hattındaki odada çiz; haritada 5. leaderboard satırı ekle ve footer'ı 12 px yukarı al; relocate'ta `Sold for` satırını yeşil çip yap.
- **Kabul:** `06/26b`'de yarı saydam chibi yok; `08` footer alt kenardan ≥24 px; leaderboard 5 satır.

---

## 3. Önerilen düzeltme sırası

1. **`[FIX-17]` VP10-02 (`maxVisibleLines = 0`):** tek/iki satır düzeltme; 10 karede gövdeyi açar (7'si P0). En yüksek getiri. Aynı pakette VP10-01 (rapor/karar kuyruğu) ve VP10-03 (toast dedup + Clear + boyut).
2. **`[P8]` VP10-07 + `[YENİ-9]`:** K/Q/J/A kart yüzleri ve `Dealer: 5 + ?`; `14/14b` P0'ı kapanır.
3. **`[FIX-18]` VP10-06 + VP10-05 + VP10-10:** `17` aday viewport, `06b` dünya pini, `18` başlık metni.
4. **`[FIX-20]` VP10-09 + VP10-14 + `[YENİ-13]`:** Tier3 DECOR monogram/ikon/önizleme + shell gölgesi + `26` gerçek gece karesi.
5. **`[YENİ-10]` VP10-08 + VP10-15:** `16/16b` Quality kesiği (b) ve 05b toast kutusu; `16/16b` kapıya girer.
6. **`[FIX-19]` VP10-11:** NAME + origin kartları (`02/02b/02c`).
7. **`[YENİ-3]` VP10-04 + VP10-16 + VP10-15:** `05` çuha düzeni + mini oyun chip/SPIN/alt bant; `[P7]` `chip_stack_10_a` gelince fallback kapat.
8. **`[P9/P8]` + P2:** VP10-17/18/22/25/26/19-21/23/24 sırayla.

## 4. VP9 → VP10 devir özeti

| VP9 | r10 | VP10 bağlantısı |
|---|---|---|
| 01, 02, 04, 05, 06, 09, 13, 14, 17, 20, 23, 24 | **KAPANDI** | — |
| 03 (toast) | KISMEN | VP10-03 |
| 07 (öğretici gövde) | AÇIK (kök: TMP `maxVisibleLines=0`) | VP10-02, VP10-18 |
| 08 (katalog ikon/isim) | KISMEN | VP10-09 |
| 10 (hayalet) | AÇIK | VP10-13 |
| 11 (shell gölgesi) | AÇIK | VP10-14 |
| 12 (instant ikon) | AÇIK | VP10-05 |
| 15 (personel aday) | AÇIK | VP10-06 |
| 16 (ranking metin) | KISMEN | VP10-10 |
| 18 (tier3 zemin/dekor) | KISMEN | VP10-09, VP10-17 |
| 19 (NAME/origin) | AÇIK | VP10-11 |
| 21, 22 (fiş/SPIN/alt bant) | KISMEN | VP10-16 |
| 25 (gazete/cutscene) | KISMEN | VP10-22 |
| 26 (08b/24 sağ bant) | KISMEN | VP10-21 |
| 27 (sokak etiket/PLAY/kart) | KISMEN | VP10-18, VP10-25 |

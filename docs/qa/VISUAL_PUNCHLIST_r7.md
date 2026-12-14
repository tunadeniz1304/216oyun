# House Edge — Görsel Düzeltme Listesi Tur r7 (VISUAL PUNCHLIST r7)

> Tarih: 15 Aralık 2026 · Taban: `origin/main` @ `1911568` · Kareler: `references/out/onizleme/r7/` (35 PNG, QA r7 @ `2e6658b`)
> Dayanak: `docs/qa/VISUAL_GATE_r7.md` (bağımsız denetim), `docs/qa/MARKET_ADOPT.md`, `docs/qa/ART_INSCENE_AUDIT_r7.md`
> Amaç: r7 karelerindeki her görsel kusuru dosya + piksel + somut çözüm + sahip ile kapatmak. **Toplam 49 madde: P0 25 · P1 14 · P2 10.**

## Sahip etiketleri

| Etiket | Kapsam |
|---|---|
| **[FIX-1]** | Mini oyun hostu + sokak mini masaları (host yaşam döngüsü, görsel katmanlar, bahis rayı, çuha/kart) |
| **[FIX-2]** | Sokak sahnesi + öğretici kartı + ışık/atmosfer (kompozisyon, tooltip/etiket, lamba, Necmi) |
| **[FIX-3]** | HUD/toast/rapor/paneller (toast konumu, rapor satır-grafik, kayıt slotları, ayarlar panelleri, kart/buton dili) |
| **[FIX-4]** | Şehir haritası/ana menü/karakter yaratma (+ ranking, relocate, cutscene, gazete sahnelemesi) |
| **[ART-P8] / [ART-P9]** | Sanatçı revizyonu: P6/P3/P4/P5 takip dosyaları (chip_stack_10, shell cup, oyuncu katmanları, kart yüzleri, reframe) |
| **[YENİ-x]** | Bu 4 ajanın kapsamı dışında kalan yeni iş paketi (aşağıda paket tanımları) |
| **[ART-P7]** | P7 UI sanatı: şeffaf gazete şablonu, kart yüzleri, LAST NUMBERS şeridi |

**YENİ paket tanımları (kapsam dışı kalanlar):**
- **YENİ-1 — Rötuş turu (rapor/grafik + kayıt + ayarlar + relocate + gece kanıtı):** VP7-05, 12, 13, 14, 16, 17, 25, 27, 28, 30, 36, 37, 38.
- **YENİ-2 — Sokak kompozisyonu v2 (tam kanamalı diorama + etiket/pin sistemi + ışık dengesi):** VP7-07, 08, 09, 10, 35.
- **YENİ-3 — karakter yaratma v2 (R-11 birebir):** VP7-19, 33.
- **YENİ-4 — Anlatı sahnelemesi (gazete + ara sahne + P7 şablon):** VP7-15, 22, 34.
- **YENİ-5 — Host yaşam döngüsü regresyon testi (otomatik):** her turda 13 karede host kapalı + doğru görsel + beyaz kare yok assert'i.

---

## 1. P0 — Engelleyici (24 madde)

### VP7-01 — Mini oyun hostu 13 karede açık kalıp asıl ekranı kapatıyor · **P0** · `[FIX-1]`
- **Ekranlar:** `08b_citymap_relocate, 09_venue_plan, 15_placement_ghost, 10_venue_night_crowd, 06_venue_night, 06b_instant_event, 13_minigame_roulette, 14_minigame_blackjack, 08_minigame, 16_wardrobe, 17_staff_panel, 25_tier2_night, 26_tier3_night`.
- **Kanıt:** Host altın çerçevesi `(200,129)–(1624,899)` (farklı karelerde `(304,129)–(1625,660)` içerik); 13 karenin 13'ünde de sahne/panel hostun arkasında veya tamamen altında. `16_wardrobe`/`17_staff_panel` gardırop/personel paneli değil; `08b` taşınma onayı değil. `12_report` arkasında da plan paneli açık (VP7-14).
- **Kök neden:** `Assets/_Project/Scripts/UI/MiniGamePlayerHost.cs` — `Open()` (satır 415-441) `gameObject.SetActive(true)` + `_nightController.SetExternalPause(true)`; `Close()` (443-452) yalnız `CloseButton` ve açık `OnDisable` yolu (470-476) ile çağrılıyor; `OnEnable`/faz değişimi (`NightPhase` Plan/Closed, CityMap/Relocate, anlatı paneli açılışı) kapanış tetiklemiyor. `OnDisable`'da `IsOpen=false` yapıldığı için sürücünün "IsOpen false ise kapat" denemesi paneli kaldırmıyor (görünür ama `IsOpen=false` desenkronu).
- **Somut çözüm:** (1) `GameSession.PhaseChanged`/`NarrativeStarted` olaylarına abone ol; `Plan`, `Report`, `Relocate`, `Cutscene`, `Newspaper`, `GameOver` fazlarında `Close()` çağır. (2) `Close()`'da `SetActive(false)` yetmezse `CanvasGroup.alpha=0; blocksRaycasts=false` ekle; `OnEnable`'da `IsOpen==false` ise `gameObject.SetActive(false)` (tek doğruluk kaynağı `IsOpen`). (3) `CityMapController`/`RelocationManager`/`WardrobeShopPanel`/`StaffPanel` açılışında `FindAnyObjectByType<MiniGamePlayerHost>().Close()` çağır (veya merkezî `ModalStack` son açılanı tek tutar). (4) Sürücüye "kare öncesi `host.activeInHierarchy == false` değilse FAIL" assert'i ekle. (5) Host açıkken arka plan paneli (PlanPanel) `SetActive(false)`.
- **Kabul:** 13 karenin hiçbirinde host çerçevesi `(200..1624, 129..899)` yok; `09/15`'te plan+gerçek hayalet, `10/25/26`'ta gece dioraması + ≥8 chibi, `16/17`'te ilgili panel, `08b`'de relocate modalı, `13/14`'te doğru oyun görseli görünür.

### VP7-02 — Host başlığı/görseli uyumsuz; `13/14/08_minigame` içerik alanı boş · **P0** · `[FIX-1]`
- **Ekranlar:** `13_minigame_roulette, 14_minigame_blackjack, 08_minigame` (boş içerik + yalnız sonuç şeridi); `06, 06b, 10, 25, 26, 08b, 09, 15, 16, 17` (başlık `HI-LO MINI-GAME`, görsel rulet çarkı+ızgara).
- **Kanıt:** `13/14/08_minigame` içerik alanı `(304,245)–(1616,661)` tamamen lacivert; tek metin `RESULT: LOST · PAYOUT $0 · NET -$25`. `06`'da başlık x≈823–1065, y≈135–161 `HI-LO MINI-GAME` iken altında rulet çarkı + `1..36` ızgarası.
- **Kök neden:** `MiniGamePlayerHost.cs` `Open()`/`SelectKind()` (satır 428-429, 515-516) başlığı `_selectedKind`'tan yazıyor; `RefreshVisualsForCurrent()` (satır 182-196, 321-357) `VisualMiniGameViews.ShowForKind(kind)` çağırıyor ama oturum yokken `RefreshRoulette(null)`/`RefreshHiLo(null)` kökleri güncellemiyor; `SelectKind` sekme tıklamasında `_selectedKind`'ı değiştirirken oturum türünü değiştirmiyor. `VisualMiniGameViews.EnsureRouletteRoot/HiLoRoot` yalnız bir kez kuruluyor; `ShowForKind` yanlış kökü aktif bırakıyor.
- **Somut çözüm:** (1) Başlık ve görsel **tek kaynaktan**: `var kind = _activeSession != null ? _activeSession.Kind : _selectedKind;` `UiLookup.SetText(_titleText, KindTitle(kind)); _visuals.ShowForKind(kind);`. (2) `ShowForKind` içinde dört kök için `SetActive(kind == X)` + `RefreshHiLo(session as HiLoSession)`/`RefreshRoulette(session as RouletteSession)`/`RefreshBlackjack`/`RefreshSlot` çağır; oturum yoksa masa boş hâli (çuha + "SIT DOWN to deal" ipucu) çizilsin, düz lacivert boşluk kalmasın. (3) Sekme tıklamasında `SelectKind` görseli de anında `ShowForKind` ile değiştirsin. (4) `13/14` için R-21/R-12 referans görselleri: rulet çarkı+ızgara+çip rayı+`LAST NUMBERS`; blackjack masası (P7 `ui_blackjack_table` yoksa `card_back_ai_a` + 2×3 kart yuvası + `DEAL`).
- **Kabul:** 4 sekme × 4 oyun kombinasyonunda başlık=görsel; boş içerik alanı yok; `13`'te rulet çarkı ve ızgara, `14`'te blackjack masası, `08_minigame`'de Hi-Lo çuhası görünür.

### VP7-03 — `LAST NUMBERS` panelinde 100×100 saf beyaz kare · **P0** · `[FIX-1]`
- **Ekranlar:** `06_venue_night, 06b_instant_event, 10_venue_night_crowd, 25_tier2_night, 26_tier3_night, 08b_citymap_relocate, 09_venue_plan, 15_placement_ghost, 16_wardrobe, 17_staff_panel` (10 kare).
- **Kanıt:** `#FFFFFF` blok `(1427,375)–(1527,475)` = 10.000 px, her karede aynı yerde; panel `(1392,253)–(1562,615)` içinde ortada.
- **Kök neden:** `Assets/_Project/Scripts/UI/MiniGames/VisualMiniGameViews.cs` `EnsureRouletteRoot()` 864-899: `LastNumbersPanel` içinde `HistoryRow`/`Chip` için `chipBlankSprite` yokken/çözünürken `CreateImage(..., chipBlankSprite, ...)` beyaz varsayılan doku ile 100×100 çiziliyor; `RefreshRoulette` geçmiş yokken bu görseli gizlemiyor.
- **Somut çözüm:** (1) `LastNumbersPanel` içrece `HistoryPlaceholder` 100×100 görselini kaldır; satırlar `rowObj.SetActive(false)` iken `Chip` de kapalı olsun. (2) `chipBlankSprite == null` ise `CreatePanel(..., MiniGameUiStyle.Row, GoldBorder, ...)` kullan (beyaz Image yasak). (3) Geçmiş yokken panelde altın 12 px `LAST NUMBERS` başlığı + 18 px `—` / `No spins yet` yaz; 7 satırlık yer tutucu çerçeve çizme. (4) Panel genişliği 170→150, yükseklik 362→300.

### VP7-04 — Sekme etiketi `BLACJACK` + host başlık şeridi çerçeveye sıfır nefes · **P0** · `[FIX-1]`
- **Ekranlar:** `06, 06b, 08b, 09, 10, 13, 14, 15, 16, 17, 25, 26, 08_minigame`.
- **Kanıt:** 4. sekme karede `BLACJACK` okunuyor (`BLACKJACK` değil); başlık `HI-LO MINI-GAME` y≈135–161, üst altın çizgi y≈129–131 → başlık çizginin üstüne biniyor; `X` düğmesi `(1560..1608, 139..179)` sağ üst köşe çizgisinin üstünde.
- **Kök neden:** `Editor/SceneBuilder.MiniGames.cs:61-92`: `TitleText` `PlaceFixed(300, 8, 760, 44)` (panel üstünden 8 px); sekme `tabWidth=180`, font 19, otomatik küçültme `18-30`; `BLACKJACK` sıkışınca glif düşüyor/ellipsis. `CloseButton` `PlaceFixed(1296, 10, 48, 40)` 36 px panel iç boşluk payı yok.
- **Somut çözüm:** (1) `TitleText` y=14, `fontSize=26`, `characterSpacing=1.5`, `NoWrap`, `overflow=Overflow`; başlık şeridi için 56 px yüksek `Navy900` arka plan + alt 2 px altın çizgi (y=6..62). (2) Sekmeler `tabWidth=196`, `tabHeight=44`, font 18 **fixed** (`enableAutoSizing=false`), `BLACKJACK` tam sığar; toplam 4×196+3×10=814, başlangıç x=16; `CloseButton` `(1624-280-48=1296, y=12, 44×40)` panel içinde kalsın (panel 1360×840 → x 1296 + 48 = 1344 < 1360, 16 px pay). (3) Karede 4 sekme etiketi de tam okunmalı.

### VP7-05 — Toast host/bet rayını ve modal içeriğini kapatıyor · **P0** · `[FIX-3]` (+ `[FIX-1]` sıralama)
- **Ekranlar:** `13_minigame_roulette, 14_minigame_blackjack, 26_tier3_night, 16_wardrobe, 17_staff_panel, 09_venue_plan, 15_placement_ghost, 05b_cheat_bar`.
- **Kanıt:** Toast `(514,746)–(1406,921)` 892×175; `13`'te `Max $0` (x≈1515) ve bet rayı üstü; `26`'da host alt şeridi; `16/17`'de `Hired. / Trash cleared.` satırları Necmi kartının arkasında yarı gizli; `05b`'de zamanlama çubuğu (yalnız x 1408–1521 şeridi görünür).
- **Kök neden:** `Editor/SceneBuilder.cs` toast paneli merkez-alt sabit konum; `UI/ToastView.cs:218-281` 3 satıra kadar büyüyüp aynı paneli kullanıyor; z-sırası modalların üstünde.
- **Somut çözüm:** (1) Toast panelini `(1920/2-380, y=110)` üst-orta, HUD kapsülünün altına taşı (x 580–1340, y 104–168), tek satır + max 2 satır, font 18 px, genişlik 760. (2) Toast canvas sortingOrder'ı modallardan **küçük** olsun (modallar kapanmadan toast görünmesin veya modalın üst şeridine değil altına çizilsin). (3) Host açıkken toast'ı hostun `ResultBanner` içine yaz (`_session.ShowToast`), ayrı toast gösterme. (4) Aynı anda en fazla 1 toast; 3 satırlık yığın yerine kuyruk 1,8 sn arayla.

### VP7-06 — Sokak mini masası modalı: başlık/çerçeve, boş çuha, 68×64 kart, 12-13 px metin · **P0** · `[FIX-1]`
- **Ekranlar:** `03_street_hand, 05_street_minitable_hilo, 05b_cheat_bar, 05c_craps, 05d_shell`.
- **Kanıt:** Modal çerçevesi `(394,165)–(1526,896)` 1132×731; başlık `Hi-Lo case` y 167–190, altın üst çizgi y 161–166 (0–2 px); `X` `(1517,176)` köşe çizgisi üstünde. Çuha 850×270; kart 68×64 @(1052..1120, 268..332); alt panel y 560–896 (~%45) boş koyu lacivert; `Max $30 · min $10 · cash $200` 13 px; `J of spades`/`Next card` 12 px; `Higher %16 x6.69` düz yeşil dikdörtgen 14 px.
- **Kök neden:** `Editor/SceneBuilder.Street.cs:135-192` — `TablePanel` 1180×800 `PanelVariant.Navy`; `TitleText` `StretchTop(14,48)`; `CloseButton` `PlaceFixed(1104,14,56,48)`; `VisualRoot (40,106,1100,292)`; alt eylemler 452–616 arası; 616–800 arası boş. `UI/Street/StreetMiniTableView.cs` kart sprite'ını 68×64 gösteriyor; `BuildStreetVisuals` etiket fontları 12–14.
- **Somut çözüm:** (1) Panel 1180×720 (y merkezli `-360..360`), üstte 60 px `Navy900` başlık şeridi: başlık 34 px Bold `y=12..52`, alt 2 px altın; `X` 44×44 `(1120,8)`. (2) Çuha `(36,76)–(1144,420)` 1108×344, yeşil `#265F3E` dolgu %100 + altın iç çizgi; **büyük mevcut kart 170×236 @(150,196)** (R-13 oranı), sonraki kart 150×210 @(900,186); POT kapsülü 44 px yüksek; kart yüzü P7 `ART-CRD-01` yoksa 256 px sprite. (3) Bahis rayı y=436–500: `-` / `Bet $30` 24 px / 4 fiş 76×56 / `START HAND` (yeşil, koyu metin #1E2B3A) / `CHEAT (KEYBOARD)` 310×54 y=508; `Max $30…` ve `Cheat: …` 18 px `ModalMuted` (y=568, 596). (4) Alt 610–720: `Higher/Lower` butonları 220×52 kapsül yeşil/kırmızı + koyu/krem metin 20 px; modal yüksekliği içeriğe göre, boş lacivert blok yok. (5) Kart yuvası boşken `Place your bet` 22 px ipucu çizilsin; 05'te boş çuha görünmesin.

### VP7-07 — Sokak dioraması sağ yarıda pencere dikdörtgeni; kompozisyon yamuk · **P0** · `[FIX-2]`
- **Ekranlar:** `03_tutorial, 04_street_scene, 07_hud_goal`.
- **Kanıt:** Diyorama sert dikdörtgen: sağ kenar x≈1618, üst y≈171, alt y≈907; sol kenar ~x 300 (solda yalnız slate+HUD); `rows y=172` renk `#181E29` ↔ `#2A3949`; x=1620 `#293848`. Diorama ~1318×736 = ekranın %47'si, ekranın sağ-orta bölgesinde; etiketler `(409..1466, 532..793)`.
- **Kök neden:** `Editor/SceneBuilder.Street.cs:483-508`: `FitBackgroundToCamera(bgObj, bg, 9.0f)` + `streetCamera.orthographicSize = VenueLayoutDefaults.BaseOrthoSize` (6.6 → 10.0 wu yükseklik 1080 px) → sprite 9 wu yükseklik ~972 px? Kamera ortası `(0,0)`, arka plan `z=5`; `bgRenderer` boyutu ekran dışına taşmıyor; slate zemin `#2A3949` arka planı kenarlardan görünüyor ama **asimetrik**: HUD/panel sol payı için `VenueContentOffsetX` uygulanmamış, kamera merkezi kaydırılmamış.
- **Somut çözüm:** İki seçenek: **(A) tam kanamalı:** `FitBackgroundToCamera(bgObj, bg, 10.0f)` + `orthographicSize=5.0` (108 px/wu) veya `10.6f` (kenarlarda ≤40 px slate) ve sahne merkezi `(960,540)`; HUD kapsülleri üstte 100 px, OBJECTIVES sol üst 360×160, Necmi kartı sol alt 852×213 **dioramanın üstüne** ama yarı saydam koyu zeminle; spotlar `(±430, ±120)` yeniden ölçeklenir. **(B) kenar paylı:** `orthographicSize=6.6` korunur, kamera `x=+1.1 wu` sağa kaydırılır, arka plan 0.85 ölçekle ortalanır, sol yarıdaki boşluk OBJECTIVES + hava durumu/gece kartıyla doldurulur. Öneri: **(A)** — R-18/R-03 tam sahne dioramasıdır. Sert dikdörtgen kenarı veya simetrisiz boşluk kalmasın.
- **Kabul:** Diorama ekran genişliğinin ≥ %80'ini kapsar veya kenar payı simetrik ≤120 px; göz sol yarıda boş slate görmez.

### VP7-08 — Sokak lambası aşırı pozlama (beyaz delik) · **P0** · `[FIX-2]`
- **Ekranlar:** `03_tutorial, 04_street_scene, 07_hud_goal`.
- **Kanıt:** `(850..1250, 450..850)` kutusunda 40.338 px ortalama parlaklık >215, tepe 252; çekirdek "beyaz" leke ~200×200 px, lamba direği altı ve kaldırım fayansı tamamen yıkanıyor.
- **Kök neden:** `UI/Effects/TierLightRig.cs` `StreetProfile`: `GlowDiameter=3.4f`, `GlowAlpha=0.34f` + `SceneBuilder.Street.cs:526-533` `ConfigureAtmosphereRig(AtmosphereSceneKind.Street, true)` + `UI/Effects/LightFlicker.cs` + hüzme sprite'ı additive; `Light2D` yoğunluğu ve glow sprite ölçeği üst üste biniyor.
- **Somut çözüm:** `StreetProfile`: `GlowDiameter 3.4→2.4`, `GlowAlpha 0.34→0.16`, point light intensity 1.2→0.65, falloff 0.45; hüzme sprite'ı `Color(1,0.86,0.55,0.22)` ve tepe alfa ≤0.35; bloom yok et. Zemin aydınlatması `#F6D58A` sıcak sarı kalır, hiçbir piksel 230 üstüne çıkmaz (kabul: >220 parlak alan < 3.000 px).

### VP7-09 — Necmi chibi duvarın üstünde asılı + isim etiketi ayrık · **P0** · `[FIX-2]`
- **Ekranlar:** `03_tutorial, 04_street_scene, 07_hud_goal`.
- **Kanıt:** Necmi chibi `(685..735, 320..430)` = ikinci kat pencere hizası; sahne zemini ~y 760–790 → ~350 px havada. `Kara Necmi` etiketi `~(660..740, 440..460)` 20 px gri, çocuğun altında değil tooltip'in arkasında.
- **Kök neden:** `Editor/SceneBuilder.Street.cs:75-83` `StretchCenter(necmi.transform, -250f, 170f, 96f, 128f)` — y=+170 yukarı yönlü, sahne merkezine göre duvar cephesine düşüyor; etiket `88f` ayrı sabit.
- **Somut çözüm:** Ya Necmi'yi zemine indir: `(-250, -135)` (ayaklar y≈810, temas gölgesi elipsi 56×18 rgba(0,0,0,.35)); etiket `(-250, -190)` 18 px Bold koyu lacivert krem kapsül içinde; ancak kaldırıp öğretici kartındaki portreye bırakmak daha temiz. Diyaloğun ilk adımında balon kuyruğu Necmi'ye işaret etsin. **Kesinlikle duvar cephesinde asılı durmayacak.**

### VP7-10 — Sokak tooltip'i ve krem etiketler çakışıyor, 13 px; etiketler proptan kopuk · **P0** · `[FIX-2]`
- **Ekranlar:** `03_tutorial, 04_street_scene, 07_hud_goal`.
- **Kanıt:** Tooltip `(404,379)–(716,478)` 312×99, krem `#F4F2E7`; içindeki 4 satır (13–14 px) chibi operatörlerin (x≈205..300 kırpmada görünen) ve `Barbut wall`/`Kara Necmi` yazılarının altında; "Catch risk…" harf sonları chibiyle kapanıyor. `Hi-Lo case` etiketi tooltip'in altında kalıyor; öğretici kartı `(28,766)–(880,979)` etiketi kesiyor. Etiket kapsülleri 242–252×21 px — `High-card lamp` prop'u ~105×90 px'ten, `Shell box` masası ~154×82 px'ten büyük; `Attribute` etiketleri prop'un tepesinde değil 40–90 px kaymış.
- **Kök neden:** `Editor/SceneBuilder.Street.cs:287-300` `TooltipPanel` spot çocuğu düz `MakeCard`, `fontSize=19`; `MakeStreetSpot` etiketleri `y` sabit; `UI/Street/StreetSpotView.cs:77-84` hover'da `SetActive(true)`; öğretici kartı `TutorialController.cs:449-477` sol-alt 860×226, spotlardan bağımsız.
- **Somut çözüm:** (1) Tooltip'i 360×132 koyu lacivert `#162132` + 2 px altın kart yap, spotun **sağına** sabitle (Hi-Lo için x≈700..1060, y≈700..832; Barbut için sol tarafa), 22 px Bold `Hi-Lo case` + 18 px 3 satır (`$10–$30 · Catch risk: Low`, `Hands tonight: 0/12`, `Click to play`); asla chibi sprite üzerine gelmesin. (2) Etiket kapsüllerini 20 px Bold, yükseklik 34 px, prop tabanına yapışık `x=spot.x, y=spot.y-52`; genişlik metne göre (`wrap=Preferred`), 242 px sabit kapsül yasak. (3) `Hi-Lo case` etiketi öğretici kartının üstüne düşmesin: Hi-Lo spot merkezi ekran `y≤720`; öğretici kartı gösterilirken etiket/kepçe `sortingOrder` altta ve kartla 8 px boşluk. (4) Hover'da etiket kapsülü gizlensin, yalnız tooltip kalsın.

### VP7-11 — Necmi öğretici kartı harita/ranking/gazete/cutscene/etiketlerin üstüne biniyor · **P0** · `[FIX-2]` (+ `[FIX-4]` gizleme)
- **Ekranlar:** `04_street_scene, 07_hud_goal, 08_citymap, 18_ranking, 20_newspaper, 22_cutscene, 06_venue_night, 08_minigame, 09_venue_plan, 13/15/16/17`.
- **Kanıt:** Kart `(28,766)–(880,979)` 852×213. `08_citymap`: harita ve detay kartının altını kapatıyor; `18_ranking`: modal `(502,272)–(1418,837)` ile kesişim `378×71 = 26.838 px²`; `20`: kâğıdın sol altı + CONTINUE; `22`: kesit görselinin sol altı; `04`: `Hi-Lo case` etiketi. Sokak mini masalarında farklı geniş düzen `(424,952)–(1496,1063)` — akış ortasında boyut/konum zıplıyor.
- **Kök neden:** `Assets/_Project/Scripts/UI/Tutorial/TutorialController.cs:449-477` iki sabit düzen (sol-alt 24,92 / alt-orta 420,8), modal durumuna göre gizleme yok; panel canvas sırası modalların üstünde.
- **Somut çözüm:** (1) **Tek kural:** herhangi bir modal/panel açıkken (`MiniGamePlayerHost.IsOpen`, `NightReportPanel`, `CityMapPanel`, `RankingPanel`, `NewspaperPanel`, `CutscenePlayer`, `SaveSlotsPanel`, `WardrobeShopPanel`, `StaffPanel`, `PauseSettingsPanel`) öğretici kartı `SetActive(false)`; modal kapanınca geri gelir. (2) Sokakta tek düzen: `(24, 1000-213-70=) alt bar üstü` yerine `(24, 780–993)`; tooltip/etiketler bu dikdörtgene girmeyecek şekilde VP7-10'daki spot koordinatları. (3) `08_citymap`'te kart yalnız harita boştayken; harita açılışında `TutorialController.HideForModal()` çağır. (4) Kart genişliği 852 sabit kalsın, font gövde 18 px, ipucu 14 px → 16 px.

### VP7-12 — Raporlarda etiketsiz boş nokta satırları · **P0** · `[FIX-3]`
- **Ekranlar:** `06_street_report` (INCOME 6 nokta/1 satır, EXPENSES 8 nokta/0 satır), `12_report` (5+7 nokta).
- **Kanıt:** `06` INCOME sütunu x≈410–470, y≈300–450 arası 6 turuncu nokta, yalnız ilki `Won on the street $0`; EXPENSES x≈550–610, y≈300–490 8 nokta, hiç etiket yok. `12`'de 5 + 7 nokta.
- **Kök neden:** `Assets/_Project/Scripts/UI/NightReportPanel.cs:263-274` `FillRows` yalnız `labels[i]` ve `values[i]` GameObject'lerini kapatıyor; satır kökü (`IncomeRow{i}`/`ExpenseRow{i}`) ve madde işareti (`RowDot`/`Bullet`) açık kalıyor.
- **Somut çözüm:** `FillRows` içinde `labels[i].transform.parent` (satır kökü) varsa `rowRoot.gameObject.SetActive(has)`; değilse `labels[i].transform.parent.Find("Dot")` da kapat. Az satırda sütun yüksekliğini satır sayısına göre kısalt veya kalan alana 22 px `No expenses tonight` yaz. Boş satır yüksekliği 30 px, nokta çapı 10 px. **Kabul:** boş nokta = 0.

### VP7-13 — 7-gece grafiği iki turuncu yumurta lekesi · **P0** · `[FIX-3]`
- **Ekranlar:** `06_street_report`, `12_report`.
- **Kanıt:** Grafik alanı `(1340,500)–(1520,640)`; yalnız iki turuncu kapsül `(1394,562)–(1414,622)` ve `(1440,562)–(1460,622)` (20×60), altında `7`, `8` etiketleri; diğer 5 gece yok; çubuklar yuvarlak kenarlı (pill sprite) ve taban çizgisine oturmuyor.
- **Kök neden:** `Editor/SceneBuilder.Modals.cs` `BuildSevenNightChart` `ChartBar{i}` Image'ı yuvarlatılmış krem/altın sprite kullanıyor; `NightReportPanel.cs:300-333` `sizeDelta.y = height` (4–64 px) pivot merkez olduğu için çubuklar ortadan büyüyor ve `sizeDelta.x=20` kalıyor; `_streetHistory`/`_venueHistory` yalnız oturum içi → geçmiş geceler 0/az.
- **Somut çözüm:** (1) Çubuk Image sprite'ı `null` + düz renk (köşe yarıçapı 0) veya 4 px yuvarlatılmış `9-slice`; pivot `(0.5, 0)` taban `y=628`, genişlik 22, aralık 4, 7 yuva x=1344+i·26. (2) Sıfır/negatif gece: yükseklik `Mathf.Max(4, ...)`; negatif kırmızı `#E5483F`, pozitif koyu yeşil `#4AB16C`, güncel altın. (3) Geçmiş 7 gece `PlayerPrefs`/save'den okunur; yoksa o gece yuvası boş gri 6 px taban çizgisiyle gösterilir (etiket `7..14`). (4) Sol üstte 16 px `Net by night`; taban çizgisi 1 px `#3B4B60`.

### VP7-14 — `Total Cash` çerçeveye dayanıyor; rapor arkasında plan paneli sırıtıyor · **P0** · `[FIX-3]`
- **Ekranlar:** `06_street_report` (`Total Cash: $132` x≈1360–1532, altın çerçeve x≈1538; metin çerçeveye 2–6 px), `12_report` (rapor arkasında `OPEN NIGHT`, `DECOR/INFRASTRUCTURE`, `Street Craps Table`, `Wheel of Fortune` görünür).
- **Kök neden:** `NightReportPanel.cs` `_totalCashText` sağ-alt `anchoredPosition(-8, …)`; `SceneBuilder.Modals.cs` rapor açılırken `PlanPanel` kapatılmıyor, yalnız modal dim var.
- **Somut çözüm:** `_totalCashText` sağ-sol offset `-28 px`, `fontSize=24`; rapor açılışında `PlanPanelController.SetVisible(false)` / `BuildPanel` gizle, kapanışta geri getir; `AddModalDim` alfayı 0,72'ye çıkar. Aynı kural `NightReportPanel.ShowVenue/ShowStreet` içinde.

### VP7-15 — Gazete: 159.166 px `#E6E6E6` kâğıt, kesik manşet/gövde, boş foto, çift şablon · **P0** · `[FIX-3]` + `[ART-P7]` (`YENİ-4`)
- **Ekran:** `20_newspaper`.
- **Kanıt:** E6 blok `(440,160)–(1480,920)` 159.166 px. Manşet koyu piksel `x 1080–1499` (kâğıt iç kenarı ~1060–1454) iki yandan taşıyor; gövde 3 satır 13 px sağ kenardan kesik (`…worth knockin… on the boards`); foto çerçevesi `(1105..1380, 560..765)` içi boş lacivert; şablonun gri sahte metin blokları (alt yarı); arka planda host başlığı `HI-LO MINI-GAME` kâğıdın üstünden, sağda plan paneli; Necmi kartı kâğıdın sol altını kapatıyor; `CONTINUE` kâğıdın altında.
- **Kök neden:** `Editor/SceneBuilder.Modals.cs:1262-1287` `PanelVariant.Paper` + `ui_newspaper_template` (1152×1536, **cornerA=255**, opak E6) tüm sayfaya `Stretch`; `HeadlineText` 50 px `(40,40,960,150)` şablondaki basılı manşet kutusunun üstüne; `BodyText` 22 px `(64,264,912,320)` şablonun gazete kolonları/foto alanıyla çakışıyor; `RectMask2D` yok; `NewspaperPanel.Show` sırasında host/plan/tutorial gizlenmiyor.
- **Somut çözüm:** (1) **P7 (`ART-UI-09`)**: `ui_newspaper_template` şeffaf (`cornerA=0`) ve içi boş masthead + ince sütun çizgileri; veya `TemplateImage` kaldır, kâğıt `ui_card_cream_a` 9-slice 1040×760 `(440,160)` + ince koyu çerçeve. (2) Yerleşim: masthead bandı `(440..1480, 160..228)` `THE DAILY CHRONICLE` 28 px; manşet `(480,240,960,110)` font 44 px Bold, `wrap=true`, `autoSize 44→32`; alt başlık 24 px `(480,352,960,36)`; foto `(480,400,430,280)` gerçek görsel (venue kesiti) + `preserveAspect`; gövde `(940,400,460,280)` 22 px, 4 satır; alt bant 22 px italik alıntı `(480,700,960,40)`; `CONTINUE` `(800,850,260,56)` altın. (3) `RectMask2D` kâğıt dikdörtgenine. (4) `Show()`: host/PlanPanel/HUD/Objectives/Ranking/tutorial `SetActive(false)`; kapanışta geri getir. **Kabul:** E6 = 0, kırpık metin yok, gerçek foto var, arka sızma yok.

### VP7-16 — Kayıt slotları: `Autosave — Smoke` ile `LOAD GAME` iç içe, test adı, karanlık panel · **P0** · `[FIX-3]`
- **Ekran:** `23_save_slots`.
- **Kanıt:** Panel `(340,140)–(1580,940)` 1240×800; üst şeritte parlak piksel kutusu `(397..625, 174..200)` — `Autosave — Smoke` ve `LOAD GAME` aynı y koordinatında üst üste ("AutsaLOAD GAME Smoke"). Slot adlarında `Smoke` (test adı), `Smoke Tester` başlıkta yok ama kare adı; `Load/Delete` zeytin-kahve `#7A5A28` krem metin; L=7,2, düzlük %94, kenar 0,0099; `Back` dışında panelin alt %40'ı boş.
- **Kök neden:** `Editor/SceneBuilder.Modals.cs:1244-1256`: `AddModalHeader` 74 px yükseklikte `TitleText` (`offsetMin/Max = 0,0` sıfırlanmış → başlık şeridin dışına taşıyor); `CardsRoot` üst offset `-96` → ilk kart (Autosave) y≈96'dan başlıyor, başlıkla aynı banda düşüyor. `SaveSlotsPanel.cs:123-141` kart başlığı `AddFixedText(..., y=66)`; `SlotsPanel` `PanelVariant.Navy` (#1D1836) üstüne dim %?; `AddModalDim` yok/gri yok.
- **Somut çözüm:** (1) `CardsRoot` offset `(-32,-160)` alt `(+32,104)`; başlık `x=28, y=16..60`, 30 px Bold `#F4F1E8`, ikon 32 px; başlık şeridi `Navy900` 68 px + alt 2 px altın. (2) Panel `1240×720` `(340,180)`; arka plan `#1C2D3F`; `AddModalDim` %70. (3) Kartlar krem `#F4F1E8` satır (yükseklik 108, aralık 12): sol başlık 22 px `#1E2B3A`, alt bilgi 16 px `#56677A`, sağ `LOAD` yeşil `#4AB16C` koyu metin / `DELETE` kırmızı `#B8413A` krem metin, 140×44. (4) Test adı: sürücü/otomatik kayıt `Autosave` (boss adı `Smoke Tester` ise ekranda `Smoke` gösterme; `Smoke` yerine boss'un görünen adı). (5) Boş slotlar `Empty slot — 16 px #56677A`, `Load/Delete` pasif %40 opaklık.

### VP7-17 — Toast zamanlama çubuğunu kapatıyor (cheat bar) · **P0** · `[FIX-3]`
- **Ekran:** `05b_cheat_bar`.
- **Kanıt:** Toast `(514,746)–(1406,921)` 892×175; zamanlama çubuğu yalnız x 1408–1521 (sarı) / 1427–1509 (yeşil) şeridi kadar görünür; çubuğun asıl genişliği ~1010–1521; mesaj `Watch the marker — press Space in the zone.` 18 px.
- **Kök neden:** `SceneBuilder.Street.cs:384` `timingObj PlaceFixed(40,598,1100,126)` panel-içi; toast ayrı canvas'ta `(514,746)` ekran koordinatı → modal `(394,165)-(1526,896)` üstüne biniyor.
- **Somut çözüm:** Toast'ı modalların üstüne koyma; `ToastView` canvas'ını `MiniTableRoot`/`MiniGameHost` altına veya `sortingOrder` modallardan küçük yap; sokak cheat toast'ı için `StreetMiniTableView.ShowInlineToast(18 px)` ile `CheatHintText` satırına yaz (`y=700`). Alternatif: toast'ı `(560, 40)` üst-ortaya taşı (HUD altı) ve 760×64 tek satır. **Kabul:** timing bar kutusu `(1010..1521, 760..834)` hiçbir katmanla kesişmez.

### VP7-18 — Barbut `UNDER 7` / `OVER 7` kontrastı ~1,5:1 · **P0** · `[FIX-3]` (`UiTheme` buton varyantı)
- **Ekran:** `05c_craps`.
- **Kanıt:** Kapsül `(630,477)–(940,522)` ve `(980,477)–(1290,522)` 310×45; zemin `#4F3919`–`#39270D` gradyan, metin `#3A2C15` (ölçülen koyu %30 ortalama) → **~1,5:1**; karede yazı ancak yakından seçiliyor.
- **Kök neden:** `Editor/SceneBuilder.Street.cs` `BuildStreetVisuals` UNDER/OVER düğmeleri `ButtonVariant` eski kahve/altın koyu varyantı + koyu metin; `UiTheme` `ButtonTextColor #1E2B3A`.
- **Somut çözüm:** `UNDER 7` için krem `#F4F1E8` kapsül + `#1E2B3A` metin (13,8:1), `OVER 7` için altın `#F6C34E` + `#1E2B3A` (9,8:1); veya yeşil `#4AB16C` / kırmızı `#B8413A` (kırmızıda krem metin 5,2:1) — seçili oyunca altın çerçeve 3 px. Font 22 px Bold, yükseklik 52. Aynı düzeltme `CrapsTableView` içindeki `Roll dice` dışındaki tüm koyu kapsüller için.

### VP7-19 — Karakter yaratma: geliştirici artıkları, ham adım çubuğu, boş kartlar, 10–12 px metin · **P0** · `[FIX-4]`
- **Ekranlar:** `02_character`, `02b_character_randomize`, `02c_character_attributes`.
- **Kanıt:** Özet satırı `y≈128–142`: `02`'de `Unnamed "?" · Male · Hair 1/4 · Face 1/3 · Skin 2/3 · Outfit 1/2`; `02c`'de `Smoke Tester"Smoke" · Female … · Venue: Smoke Club` (x≈460–760). Adım göstergesi `[x][>][ ][ ][ ]` ham ASCII 12 px y≈112. `BOSS PROFILE` kartı `(1464,198)–(1876,726)` 412×528; içerik y 240–440, alt ~%55 boş; yardımcı metin 10–12 px, `Pick a look…` ~10 px. Üç kart y 198–726; ekranın y 730–1080 arası (~%32) boş koyu zemin.
- **Kök neden:** `Editor/SceneBuilder.Modals.cs:96-120` `SummaryText` 18 px `(410,146,1100,26)`; `CharacterCreationPanel.cs:279` `draft.DisplayName` boşsa `"Unnamed"` yazıyor, `02c`'de test `DisplayName = Smoke Tester`; `BuildCharacterCreationPanel` kartları 528 px yükseklikle sabit; step indicator metin olarak `[x][>]` basılıyor.
- **Somut çözüm:** (1) Özet satırı: `Unnamed "?"` yerine `Name your boss` placeholder veya `Lucky Tony`; test adı `Smoke Tester`/`Smoke`/`Venue: Smoke Club` asla görünmez → `Venue: —` veya venue yoksa hiç yazma; başlıkta yalnız `Female · Hair 2/4 · Face 1/3 · Skin 2/3 · Outfit 1/2` 16 px. (2) Adım göstergesi 5 adet 12×12 daire (aktif altın `#F6C34E`, geçmiş yeşil `#4AB16C`, gelecek `#56677A`), y=112, aralık 8. (3) Kartları y 198–900'e uzat: APPEARANCE kartı 420×650 satır yüksekliği 56, etiket 20 px, seçenek kutuları 40×36; yardımcı metin 14 px `#56677A`. (4) `BOSS PROFILE` kartına özet içerik: `ORIGIN: Street Dealer +10% table income`, `START: $200`, `LOOK: Hair 1 · Face 1 · Skin Medium · Tee/Jeans` satırları 18 px + küçük chibi baş önizlemesi; boş kart kalmaz. (5) Alt CTA çubuğu `y=930–990`: `BACK` / `RANDOMIZE` krem, `CANCEL` kırmızı metin, `NEXT` altın 240×56; 730–930 arası zemin `#1E2B3A` üstüne hafif sokak silüeti/spot ışığı. (6) `CharacterCreationPanel.cs:279` ve sürücü test verisini `Lucky Tony` yap.

### VP7-20 — Şehir haritası detay kartı: 2,88:1 soluk metin + kelime ortasında kesik satır · **P0** · `[FIX-4]`
- **Ekranlar:** `08_citymap, 18_ranking, 24_relocate_confirm_t2`.
- **Kanıt:** Detay kartı `(48,640)–(560,764)` 512×124 (görünür); gövde 13 px renk `#889097` krem `#F4F2E7` üzerine **2,88:1**; son satır `Harbor — cheap rooms, thin walls, cops on every` kartın sağında (560) kesiliyor, koyu piksel 599'a taşıyor.
- **Kök neden:** `Editor/SceneBuilder.CityMap.cs:349-376` `DetailCard 44,636,520,268`; `DetailBodyText` `CityMapPlace(18,46,376,122)` `CityMapText(..., 15f)` otomatik küçültme; `CityMapPanel.cs:668-680` gövdeye 5 satır koyuyor, `wrap` + boyut yetersiz; `DetailCardOverlayWidth=520/Height=268`.
- **Somut çözüm:** (1) `DetailBodyText` fontSize 18, renk `#3A4654` (kontrast ≥ 7:1), `autoSize 18→15` sadece taşmada, genişlik 396, yükseklik 150; gövde metnini 4 satıra sığdır: `Tier 1 · Back Room`, `Price $1,500 · Rent $20/night`, `Cash $3,000 → after $1,500`, `Trait: cheap rooms, thin walls` (uyarı kısa). (2) Kart `(44,600,520,300)` veya 560×300; alt buton `Buy venue` y=250; `DetailLockText` 14 px. (3) Uzun trait metni `TextOverflowModes.Ellipsis` + `NoWrap` değil, satır kırma; karede kesik kelime = 0. (4) Öğretici kartı bu kartın üstüne gelmeyecek (VP7-11).

### VP7-21 — Şehir sıralaması modalı ~%90 boş · **P0** · `[FIX-4]`
- **Ekran:** `18_ranking`.
- **Kanıt:** Modal `(502,272)–(1418,837)` 916×565; içinde `City rankings` + `No weekly ranking yet — the first table is taken on night 7.` (16 px) + `CLOSE` altın buton; parlak metin oranı modal alanının ~%3,6'sı.
- **Kök neden:** `UI/Rivals/RankingPanel.cs:207-263` veri yokken tek cümle yazıyor; `Editor/SceneBuilder.Modals.cs:1036-1050` panel 916×565 sabit.
- **Somut çözüm:** Boş durumda paneli `620×300` yap ve içine: 56 px madalya ikonu, 28 px `City rankings`, 20 px `No weekly table yet`, 18 px `First ranking opens on night 7 — 2 nights to go` (dinamik), altın `CLOSE` 200×52. Veri geldiğinde 916×565 tablo: 5 satır (sıra, patron adı, ★ puan, venue, haftalık gelir) 20 px, satır 72 px, ilk satır altın zemin. Ortadaki boş lacivert alan kalmasın.

### VP7-22 — Cutscene arka planı gizlemiyor: plan/host/Objectives kenarlardan sızıyor · **P0** · `[FIX-4]`
- **Ekran:** `22_cutscene`.
- **Kanıt:** Kesit görseli `(339..1556, 200..860)`; sol kenarda `OBJECTIVES / Clean Fingers 0/3` (x 28–200, y 100–170), sağda plan paneli `OPEN NIGHT / Street Craps Table $300 / Wheel of Fortune $1.000` (x 1640–1900), üst ortada hayalet `HI-LO MINI-GAME`; Necmi kartı `(28,766)–(880,979)` görselin sol altına biniyor; altyazı 16 px, `1/3` 12 px.
- **Kök neden:** `Editor/SceneBuilder.Modals.cs:1320-1360` `Blackout` rengi `new Color(0,0,0,0.96f)` (tam opak değil) ve `CutscenePanel` prefab kökü tam ekran stretch değilse `AddRect` yanlış ebeveyn boyutuna geriliyor; `CutscenePlayer` açılırken `PlanPanel/HUD/Host` kapatılmıyor; `BuildCutscenePanel` `TitleText 44`, `CaptionText 24` (ekranda 16 px'e küçülüyor).
- **Somut çözüm:** (1) `CutscenePanel` kökü `anchorMin=(0,0), anchorMax=(1,1), offsets=0`; `Blackout` alfa **1.0f**, tüm ekranı kaplasın. (2) `CutscenePlayer.Show`: `Hud`, `Objectives`, `PlanPanel`, `MiniGameHost`, `Tutorial` (kart) `SetActive(false)`; kapanışta geri yükle. (3) Görsel `1240×660` → `1344×756` (`y=+20`); üst bant 110 px: başlık 42 px Limelight/Barlow Bold krem; alt bant 130 px: altyazı 24 px krem satır yüksekliği 32, ilerleme 16 px, `SKIP >` krem kapsül 150×48. (4) Sol altta görsel üstüne konuşmacı portresi + isim (R-08 diyalog dili) — opsiyonel P1.

### VP7-23 — HUD etiketleri 12–13 px, OBJECTIVES satırları 14 px, ipucu 15 px · **P0** · `[FIX-3]`
- **Ekranlar:** `03_tutorial, 04_street_scene, 07_hud_goal, 06_venue_night, 08_citymap, 12_report` (tüm krem HUD'lı kareler).
- **Kanıt:** Kapsül grubu `(448,32)–(1472,92)` 1024×60; üst etiketler (`CASH`, `REPUTATION`, `HEAT METER`, `CUSTOMER TRUST`, `NIGHT`) cap yüksekliği ~9 px → font ~12–13 px (kapı ≥15 px Bold); değerler ~24–26 px (hedef ≥28); `OBJECTIVES` satırları `(58..340, 175..250)` ~14 px; ipucu kapsülü `(604,129)–(1316,153)` 15 px; `CITY RANK` alt yazı 11 px.
- **Kök neden:** `Editor/SceneBuilder.Hud.cs` `HudCapsuleGroup` hücre fontları 12–13/24; `ObjectivesCard` satır 14; `StreetPlayPanel` `HintText` `TextRole.BodyL` 22 tanımlı ama ekranda 15 px'e otomatik küçülüyor (kutu 700×46, `autoSize`).
- **Somut çözüm:** Kapsül yüksekliği 60→76, y=24..100; etiket 15 px Bold `#56677A` `characterSpacing=0.8`; değer 30 px Bold `#1E2B3A`; ikon 30 px; hücre ayırıcı 1 px `#D6D0C2`. `OBJECTIVES` kartı 380×170 `(26,116)`: başlık 22 px Bold, satırlar 18 px, onay kutusu 18 px, ilerleme çubuğu 10 px. `HintText` 18 px (`autoSize=false`, kutu 760×44). `CITY RANK` etiketi 13 px Bold. **Kabul:** HUD etiket ≥15, değer ≥28, satır ≥18.

### VP7-24 — `chip_stack_10_a` hâlâ opak `#E6E6E6` + `STR-008` placeholder; `$10` fişi beyaz kare · **P0** · `[ART-P8]` (`ART-P8-06`)
- **Ekranlar:** `03_street_hand` (bet satırı `$10` fişi beyaz kare zemin), `05b, 05c, 05d` (seçili `$10` fişi beyaz kare).
- **Kanıt:** Dosya `Assets/_Project/Art/Generated/chip_stack_10_a.png`: 512×512, `cornerA=255`, bbox %100×%100, doluluk %100, 9 KB; ekranda `$10` düğmesi diğer fişlerin (mavi/kırmızı/siyah) aksine beyaz kare arka planlı.
- **Kök neden:** P6 teslimi `chip_stack_25/50/100`'ü değiştirdi, `chip_stack_10_a` atlandı (`ART_SUITABILITY_AUDIT` #34).
- **Somut çözüm:** `chip_stack_10_a.png` → mavi `#4A6FA5` 10'luk fiş yığını, 512×512 şeffaf (`cornerA=0`), bbox %64×78, doluluk %35–45, 25/50/100 ile aynı düz renk + koyu kontur + beyaz kenar blokları; `ItemSpriteImportPostprocessor` gerekirse `alphaIsTransparency`. Bet düğmesi zemini krem kapsül (seçiliyken altın çerçeve), sprite yalnız ikon 40×40.

### VP7-49 — `Smoke Tester (YOU)` test adı şehir haritası / ranking / relocate leaderboard'unda görünüyor · **P0** · `[FIX-4]`
- **Ekranlar:** `08_citymap`, `18_ranking`, `24_relocate_confirm_t2` (3 karede de leaderboard 4. satır).
- **Kanıt:** `CITY LEADERBOARD` kartı `(1456,150)–(1904,480)` içinde 4. satır `Smoke Tester (YOU)` ve altı `Rating 1.0 · Venue $0`, yaklaşık `(1510–1700, 410–430)`; krem/altın satır zemininde net okunur. Aynı test profili `02c` özetinde `Smoke Tester"Smoke" · Venue: Smoke Club`, `23_save_slots`'ta `Autosave — Smoke` olarak da görünür.
- **Kök neden:** Sürücü/QA test profili `BossProfile.DisplayName = "Smoke Tester"`, takma ad `Smoke`, venue adı `Smoke Club` ile oluşturulup kare alınıyor; `CityMapPanel` leaderboard `You` satırını `state.Player.DisplayName` ile çiziyor (RivalManager/BuildCityMapService üzerinden); hiçbir yerde görünen ad filtresi yok. `CharacterCreationPanel.cs:279` boş adı `Unnamed` yapıyor; `Venue` satırı test venue adını basıyor.
- **Somut çözüm:** (1) QA sürücüsünde test profil adı `Lucky Tony`, takma ad `Tony`, venue adı `Back Room` (veya oyuncunun gerçekten girdiği ad) kullan; `Smoke`, `Smoke Tester`, `Smoke Club`, `Unnamed`, `first_venue` dizelerini `AutoPlaySmokeDriver.cs`'den temizle. (2) Savunma olarak `CityMapPanel`/`CharacterCreationPanel`/`MainMenuController` çalışma zamanı filtresi: bu dizeler görünürse `Boss` / `Player` ile değiştir (test adı üretim verisine sızmasın). (3) `YENİ-5`/`VP7-48` taramasına bu 3 dizeyi ekle. **Kabul:** 35 karenin hiçbirinde `Smoke`/`Unnamed`/`Smoke Club` yok.

---

## 2. P1 — Okunurluk, hizalama, boş panel, tutarsız ölçek (14 madde)

### VP7-25 — Sokak mini masaları içerik oranı/boşluk + fiş rayı düzeni · **P1** · `[FIX-1]`
- **Ekranlar:** `03_street_hand, 05, 05b, 05c, 05d`.
- **Kanıt:** Modal `1132×731`; içerik (çuha + kontroller) `y 165–616`; `616–896` ~280 px (~%20 modal) boş lacivert; fiş rayı 4×76 px + `-/+` 56 px, `START HAND`/`CHEAT` sağ dikey yığın; `Higher/Lower` yeşil/kırmızı düz dikdörtgenler 16 px.
- **Kök neden:** `SceneBuilder.Street.cs:149-192` sabit yerleşim; `StreetMiniTableView` fiş ve oran görselleri.
- **Çözüm:** VP7-06'daki 720 px yükseklikli düzene geç; fiş rayı tek yatay satır krem kapsül içinde (`$10 $25 $50 $100` 56 px daireler, seçili altın çerçeve); `Higher/Lower` 220×52 kapsül; `START HAND`/`CHEAT` 310×54 sağ blok; sonuç satırı `y=620` 24 px yeşil/kırmızı. Tüm gövde metinleri ≥18 px.

### VP7-26 — Ana menü: parlaklık 28,3; pasif `Continue` ayırt edilmiyor; caption 12 px · **P1** · `[FIX-4]`
- **Ekranlar:** `01_mainmenu`, `09_continue`.
- **Kanıt:** L=28,3 (hedef 60–110); sol üst (x 0–430, y 0–420) boş slate; sorumluluk yazısı `(1600..1895, 1045..1068)` ~12 px; `CONTINUE` (`y 300..326` sayfa yarısı → ekran `y≈608..652`) diğer krem kapsüllerle aynı renk/gölge; `09_continue` aynı sahnenin ışık farklı kopyası.
- **Kök neden:** `Editor/SceneBuilder.MainMenu.cs` `MenuDim`/background tinta; buton varyantı pasif yok (`ButtonDisabledColor`); `Continue` her zaman aktif.
- **Çözüm:** Arka plan parlaklığını +1 durak aç (diorama vitrin/ışık gücü; hedef kare L 55–65): `bg_menu_main` üstüne %10 sıcak overlay yok, mevcut tint `#1C2430` → `#2A3949`; `Continue` kayıt yoksa krem %40 opak + metin `#8C97A3`, hover yok, tıklanamaz; varsa altın çerçeveli; caption 16 px `#C9D2DB`; `v1.0` 14 px. Sol üst boşluğa hafif yağmur/neon tabela ışığı; logo 440 px genişlik korunur.

### VP7-27 — Ayarlar paneli: altın çerçeve yok, seçili çözünürlük belirsiz, 14 px · **P1** · `[FIX-3]` / `[YENİ-1]`
- **Ekran:** `27_settings`.
- **Kanıt:** Panel `(1233..1640, 140..900)` (yarı ölçek sayfa 1243..1640 → ekran 566..1360? Panel gerçekte `(566..1360, 280..?)` değil; karede sağ-orta); L=12,9, kenar 0,0192; başlık `SETTINGS` 18 px + tire; slider çizgileri 3 px sarı; `1920 x 1080` ve `1280 x 720` aynı `#253247` zemin; `Fullscreen` onay kutusu 20 px gri, `Kara Necmi tips` yeşil onay.
- **Kök neden:** `Editor/SceneBuilder.Modals.cs` `BuildPauseSettingsPanel` düz `PanelVariant.Navy`, `MakeButton` seçili durum yok; `PauseSettingsPanel.cs` seçili çözünürlük sınıfı atamıyor.
- **Çözüm:** `2 px #C9A45C` çerçeve + 56 px `Navy900` başlık şeridi `SETTINGS` 26 px Bold; satır yükseklikleri 72 px, etiket 18 px; slider rayı 8 px `#3B4B60`, dolgu altın, tutamaç 24 px krem; seçili çözünürlük altın `#F6C34E` + `#1E2B3A` metin, diğeri krem mat; onay kutusu 24 px ve işaretliyken altın tik; `RESUME` 240×56 altın. Panel genişliği 520, yüksekliği 560.

### VP7-28 — Relocate onayı: bilgi satırları düğme gibi, gövde 13–14 px, arkada `Relocate here` açık · **P1** · `[FIX-4]`
- **Ekran:** `24_relocate_confirm_t2`.
- **Kanıt:** Panel `(824..1222?)` ~400 px genişlik, gövde 4 satır 13–14 px; iki tam genişlik krem kapsül `Items: move (unfitting sold)` ve `Old venue: sold for $900`; arka planda `Relocate here` yeşil düğmesi ve detay kartı.
- **Kök neden:** `SceneBuilder.CityMap.cs` `BuildRelocateConfirmPanel` bilgi satırları için `MakeButton`/krem pill kullanıyor; panel 440 px dar; arka plan modalı kapanmıyor.
- **Çözüm:** Bilgi satırlarını krem **kart** yap (ikon + 18 px metin, düğme değil): `New venue: Old Depot — $6,000 + $90/night`, `Old venue: Back Room — sold for $900`, `Transport: -$40`, `Cash after: $24,880`; panel 560×520 `(680,240)`; `Confirm relocation` altın 240×56, `Cancel` krem 200×56; arka plan haritasını %70 karart ve `Relocate here` düğmesini gizle; satır fontu 18 px.

### VP7-29 — Host modal tipografisi ve alt boşluk · **P1** · `[FIX-1]`
- **Ekranlar:** Host açık kareler (`06, 08, 13, 14…`).
- **Kanıt:** `BET` 13 px, `$50` 24 px, `Max $0` 15 px, `SIT DOWN` 20 px; `ResultText` 22 px; alt `ActionsRoot` (654–710) çoğu zaman boş; 710–840 arası boş lacivert.
- **Kök neden:** `SceneBuilder.MiniGames.cs:130-154` sabit fontlar; `MiniGamePanelHeight=840`.
- **Çözüm:** `BET` 16 px Bold, `Max $X` 18 px; `ActionsRoot` butonları 44 px yükseklikte krem/altın; boş aksiyon satırını kaldırıp paneli 1360×760'a indir; `ResultText` 24 px kalın; `CashText` 22 px.

### VP7-30 — Mekân gecesi / tier2 / tier3 kare kanıtı yok (host kapanınca yeniden çekim + ambient kalabalık) · **P1** · `[YENİ-1]` (+ `[FIX-1]` bağımlılığı)
- **Ekranlar:** `06_venue_night, 06b_instant_event, 10_venue_night_crowd, 25_tier2_night, 26_tier3_night, 09_venue_plan, 15_placement_ghost, 16_wardrobe, 17_staff_panel, 08b_citymap_relocate, 13, 14`.
- **Kanıt:** 13 karede de sahne host altında; ekranlarda 0 chibi görünür; R-17 hedefi 12, R-15 22, R-16 20, R-20 25.
- **Kök neden:** VP7-01 + `VenueCrowdPlanner.cs` ambient rol azlığı.
- **Çözüm:** VP7-01 düzeltmesinden sonra aynı sürücüyle yeniden çekim; tier1 gecede ≥8 chibi (her masada ≥1 oturan + 2 bar + 1 giriş + krupiyeler), tier2 ≥14, tier3 ≥18 görünene kadar `PlacementModeController`/kamera/ızgara hizası ayarla; `EVENT LOG` kartı + olay pini + `PAUSED` etiketi karede görünsün. Kare adları korunur.

### VP7-31 — Plan katalog kartı görselleri minicik · **P1** · `[ART-P8]` / `[FIX-3]`
- **Ekranlar:** `12_report` (arka planda `Street Craps Table`, `Wheel of Fortune`), `06_venue_night` arka planı.
- **Kanıt:** Kart görsel alanı ~250×130 px pastel `#D5D6E2`; içindeki eşya görseli `Street Craps Table` ~40×25 px, `Wheel of Fortune` ~35×50 px (alanın ~%3–6'sı).
- **Kök neden:** Eşya sprite'ları 512 tuvalde %5–27 dolu (`itm_*` medyan %1,7); kart `Image.preserveAspect` ile tuvalin tamamını sığdırıyor.
- **Çözüm:** Katalog kartında eşya görselini `rect` içinde %78 dolduracak şekilde kırp/ölçekle (`Image` `preserveAspect` + `sprite` yerine `ItemSpriteFraming` ile bbox'a göre zoom, veya P8 dosyalarını %70–75 doluluğa reframe et — `ART-REQ` P8-24). Kart görsel alanı 250×120, ikon min 96 px yüksek.

### VP7-32 — `itm_shell_cup_a`: kupa yerine gri boya kovası · **P1** · `[ART-P8]`
- **Ekran:** `05d_shell`.
- **Kanıt:** Üç özdeş gri-metal silindir, yumuşak gradyan + parlak highlight + siyah sıçrama; `bbox %64×78`, `fill %33,9`, `sat 0,15`; yeşil çuha düz dikdörtgeninde yüzer, temas gölgesi yok.
- **Kök neden:** AUDIT #31: P6 kupa teslimi boyama/gradyanlı; stil sayfası düz iki ton + koyu kontur.
- **Çözüm:** Mat krem/kırmızı deri kupa (ters çevrilmiş fincan formu), iki düz ton, 4 px koyu kontur `#2B1B14`, highlight yok, sıçrama yok, 3 varyant ton (krem, altın, kırmızı) veya aynı; 512×512, bbox %64×78, doluluk %35–40; sahnede 3 kupanın altına 90×22 yumuşak elips gölge.

### VP7-33 — Oyuncu katmanları sahnedeki chibi diliyle çatışıyor · **P1** · `[ART-P8]` (`ART-P8-01`)
- **Ekranlar:** `02_character, 02b, 02c`.
- **Kanıt:** `chr_player_m_body_base` yumuşak gradyanlı cilt/kıyafet, ince kontur, slim oran, iri badem göz; sokak/cutscene chibileri (ör. `chr_staff_dealer_01`, `chr_operator_craps_01`) kalın koyu kontur + düz iki ton + kafa ~%45. `chr_player_m_hair_03` bbox %42×23, doluluk %4,2 (kask gibi).
- **Kök neden:** AUDIT #23: P1 katmanları anime oranlı boyama; `hair_03` yeniden çizilmeli.
- **Çözüm:** 17 katmanı düz iki ton + 4 px `#2B1B35` kontur + stil sayfası chibi oranına (kafa %42–45, gövde kısa) çek; `hair_03`ü sarı kask yerine taraklı/dağınık saç yap; yüz katmanları nokta göz + kaş. Ayrıca önizleme kutusu `#1E2B3A` + hafif spot ışığı, altın podyum tek parça (iki basamak yerine üst disk + gölge).

### VP7-34 — Gazete şablonu P7: şeffaf kâğıt + sütun çizgileri + gerçek foto alanı · **P1** · `[ART-P7]` (`ART-UI-09`)
- **Ekran:** `20_newspaper`.
- **Kanıt:** `Assets/_Project/Art/Generated/ui_newspaper_template.png` 1152×1536, `cornerA=255`, `fill=100%`; şablonun içinde basılı gri placeholder blokları ve boş manşet kutusu var; ekranda 159.166 px E6.
- **Çözüm:** P7 teslimi: 1152×1536 **şeffaf** zemin (alpha 0), kâğıt dokusu krem `#EFE6CE`, yalnız masthead çizgisi + ince sütun ayırıcı + 1px koyu çerçeve; hiçbir basılı başlık/foto/gri blok yok. Alternatif geçici: `TemplateImage` kapat, `ui_card_cream_a` 9-slice + kodla çizilen masthead. Foto için ayrı `ui_newspaper_photo_frame` 430×280 koyu çerçeve.

### VP7-35 — Etiket/başlık hiyerarşisi: krem etiket kapsülleri proplardan büyük ve kopuk · **P1** · `[FIX-2]`
- **Ekranlar:** `03_tutorial, 04_street_scene, 07_hud_goal`.
- **Kanıt:** `High-card lamp` etiketi 242×21 px vs prop ~105×90; `Barbut wall` 252×21; `Shell box` 252×21; etiketler prop tabanının 40–90 px üstünde/altında; etiket gövdesi 14–15 px.
- **Kök neden:** `SceneBuilder.Street.cs:63-72` `MakeStreetSpot(..., new Vector2(x,y), new Vector2(290,280))` sabit kutu; etiket `y` sabit `+size`.
- **Çözüm:** Etiketleri 20 px Bold, 34 px yükseklik, prop alt-orta noktasına 6 px mesafeye bağla; genişlik `Preferred`; prop ölçeklerini gerçek görünür genişliğe göre normalize et (masa 170–200 px, kasa 120–150 px, chibi 90–100 px); etiket ile prop arasına 2 px koyu leader/üçgen. Hover'da kapsül gizlenir (VP7-10).

### VP7-36 — Rapor gövde metinleri 12–14 px, sütun iç boşlukları dengesiz · **P1** · `[FIX-3]`
- **Ekranlar:** `06_street_report`, `12_report`.
- **Kanıt:** `Won on the street` 13 px; `KEY METRICS` satırları 12–13 px; `Total Cash` 22 px; `INCOME` sütunu 230 px genişlikte 1 satırla %80 boş; `NET LOSS -$68` 34 px; `Map unlocks at $500 — $368 to go` 13 px.
- **Kök neden:** `SceneBuilder.Modals.cs` `BuildNightReportPanel` fontları 13–16; `NightReportPanel` satır fabrikası.
- **Çözüm:** Sütun başlıkları 22 px Bold altın alt çizgili; satır etiketleri 18 px, değerler 18 px Bold; `Total Income/Expenses` 20 px; `KEY METRICS` 16 px; alt not 16 px; boş sütun yerine sütunları eşit yükseklikte tut ve `NET LOSS` kartını 260×110 yap. Rapor 1192×774 → 1240×800, iç padding 28 px.

### VP7-37 — Kayıt paneli görsel dili (krem satır kartları + doğru buton renkleri) · **P1** · `[YENİ-1]` (`[FIX-3]` tasarım)
- **Ekran:** `23_save_slots`.
- **Kanıt:** Panel düz `#1D1836`, kartlar `#211F33`, `Load/Delete` zeytin kahve; krem HUD diliyle kopuk.
- **Çözüm:** VP7-16'daki krem satır kartları + yeşil `LOAD` / kırmızı `DELETE`; slot başlığı 22 px, alt bilgi 16 px (`Night 11 · Hotel Basement · $7,804`), tarih sağ üst 14 px; panel 2 sütun değil tek sütun 4 kart (Autosave + 3 manuel), yükseklik 640, ortada `Back` altın değil krem ikincil.

### VP7-38 — Ayarlar/kayıt/gazete/rapor çerçeve tutarlılığı (24 px iç boşluk, 56 px başlık şeridi) · **P1** · `[FIX-3]`
- **Ekranlar:** `12_report, 23_save_slots, 27_settings, 24_relocate_confirm_t2, 18_ranking`.
- **Kanıt:** Rapor başlık şeridi 44 px, kayıt 74 px, ayarlar 18 px düz metin, ranking 26 px düz metin, relocate 24 px düz; sağ/sol padding 8–28 px arası değişken; `Total Cash` 6 px, `Close` 24 px.
- **Kök neden:** Her modal kendi kurulumunu yapıyor (`SceneBuilder.Modals.cs` içinde beş ayrı başlık yolu).
- **Çözüm:** Tek `ModalShell`: `2 px #C9A45C` çerçeve, `Navy900` 56 px başlık şeridi, başlık 28 px Bold `#EAF0F4` sol x=28, `X` 44×44 sağ x=width-64, içerik padding 28 px, alt buton bandı 76 px. Beş modalı bu şablona geçir.

---

## 3. P2 — Güzelleştirme / juice / piyasa dersleri (10 madde)

### VP7-39 — `[MR-04]` HUD değer rulmanı + kapsül pop (Balatro sayaç dersi) · **P2** · `[FIX-3]`
- **Kanıt:** HUD değerleri karelerde statik; RP-5 `NumericPop`/`UiPopTween` kodda var ama karede kanıt yok.
- **Çözüm:** `HudController` Cash/Reputation değişiminde 0,3 sn sayaç yuvarlama + kapsül `scale 1→1.06→1` (0,18 sn); değer ≥28 px. Kabul: iki ardışık karede ara değer (`$160→$163`) veya pop ölçeği görülür.

### VP7-40 — `[MR-06]` Kazanç anı: uçan `+$X` + altın parçacık + ses (mini masa & host) · **P2** · `[FIX-1]`
- **Kanıt:** `08_minigame` yalnız `RESULT: LOST · PAYOUT $0 · NET -$25` düz satır; `03_street_hand`/`05*` kazançta parıltı yok; R-13 `CASH OUT ($450)` parıltıları.
- **Çözüm:** Çuha üzerinde kazanan bölgeye `+$30` 36 px altın yükselen etiket (0,8 sn, yukarı 40 px, fade), 12 altın çubuk `CoinBurst`, kazançta `CashText` pulse; kayıpta kırmızı `-$30` sarsıntısız. Ses `coin` + `win` aynı anda.

### VP7-41 — `[MR-07]` NET PROFIT sayacı 0→değer 0,4 sn + kart nabzı · **P2** · `[FIX-3]`
- **Kanıt:** `06/12` `NET LOSS -$68/-$253` sabit; animasyon kanıtı yok.
- **Çözüm:** `NightReportPanel.SetNetResult`: TMP `NumericPop` ile 0'dan değere 0,4 sn ease-out, sonunda `+%8` pop; negatifte kırmızı flaş. Kabul: orta karede ara sayı görünür.

### VP7-42 — `[MR-10/MR-12]` Altın `PLAY HI-LO` balonu + operatör tepki karesi (Liar's Bar dersi) · **P2** · `[FIX-2]`
- **Kanıt:** Sokakta spot üstü `Hi-Lo case` krem kapsül; R-18 `PLAY HI-LO` sarı balonu yok; operatörler sabit.
- **Çözüm:** Hover/seçimde prop üstünde altın `#FFEBC4` balon `PLAY HI-LO` 24 px Bold + aşağı ok; kazanınca operatörde 2 karelik kafa eğme/göz kırpma (0,35 sn); sokakta 1 operatör + 2 oyuncu chibi (R-18).

### VP7-43 — `[MR-13]` Diegetic kazanç etiketi: masa/makine üstünde `+$120` chip'i · **P2** · `[FIX-1]`
- **Çözüm:** Gece sahnesinde her oynanabilir eşyanın üstünde 64×26 krem kapsül `+$120 tonight` 16 px, kazanç anında yeşil `#4AB16C` flash; HUD sayısı azalırken bilgi nesnede yaşar.

### VP7-44 — `[MR-05]` Katalog kartı hover'ında sembol açıklaması · **P2** · `[FIX-3]`
- **Kanıt:** `12_report` arka planda `+6 Cap. +2 Att.` çipleri var (uygulanmış); hover açıklaması yok.
- **Çözüm:** Karta hover'da alt kısımda 18 px tek satır: `+6 Capacity = aynı anda 6 müşteri daha`; 0,15 sn fade; klavye odakta da görünür.

### VP7-45 — `[MR-03]` Steam kapsül seti (231 px logo testi) · **P2** · `[YENİ-4]` / pazarlama
- **Çözüm:** `Assets/_Project/Art/Store/` altına `capsule_header_460x215.png`, `capsule_small_231x87.png`, `capsule_library_600x900.png`: gece sokağı + altın logo + Necmi/chibi yüz; 231 px'te logo okunur (Limelight ince harf yerine kalın altın logo varyantı). Ana menüyle aynı kompozisyon.

### VP7-46 — `[MR-09/MR-16]` Tier geçişi ışık nabzı + tier3 sahne figürü · **P2** · `[FIX-1]`/`[YENİ-1]`
- **Çözüm:** Tier yükselince `Global Light 2D` rengi 1,2 sn eski tondan yeni tona lerp + 0,4 sn altın flaş; tier3'te sahnede 1 performansçı chibi + ışık süpürmesi. Kabul: geçiş karesi (kare yarısı) kanıtı.

### VP7-47 — `[MR-11]` Harita rakip pinleri ikon-only; isim yalnız seçimde · **P2** · `[FIX-4]`
- **Kanıt:** `08_citymap` pinler ikonlu krem kapsül + isim (Old Depot · LOCKED, Back Room, Harbor Coffee, Velvet Club, Golden Palace, You (#3)); çakışma yok ama harita etiketlerle dolu.
- **Çözüm:** Rakip pinleri 48 px yuvarlak ikon; seçilince yanında 240×40 krem isim kapsülü açılır; `You` pininde altın `#3` rozeti kalır; kabul: seçimsiz karede etiket 0, pin-ikon çakışması 0.

### VP7-48 — `[MR-19/MR-20]` Piyasa kontrolü satırı + otomatik ID/test adı grep betiği · **P2** · `[YENİ-1]`
- **Kanıt:** r7'de hâlâ `Unnamed "?"`, `Smoke Tester"Smoke"`, `Venue: Smoke Club`, `Smoke`, `STR-008`, `$10` placeholder görünür; otomatik tarama yok.
- **Çözüm:** `tools/qa/visual_id_scan.py`: karelerden OCR'siz kaynak/string taraması + `git grep -nE 'Unnamed|Smoke Tester|Smoke Club|first_venue|STR-[0-9]{3}' Assets/_Project/Scripts Assets/_Project/Scenes` çıktısı boş değilse QA FAIL; kapı raporunda ekran başına "hangi piyasa oyunu gibi duruyor?" satırı zorunlu (bu turda `VISUAL_GATE_r7.md §5` ile başladı).

---

## 4. Düzeltme sırası (öneri)

1. **FIX-1 önce (VP7-01..04, 06, 24, 25, 29):** host kapanmadan 13 kare görsel olarak kanıtlanamaz; aynı anda `YENİ-5` regresyon assert'i eklenir.
2. **FIX-2 (VP7-07..11, 35):** sokak dioraması + öğretici kartı; `03/04/07` ve harita/cutscene/gazete karelerini açar.
3. **FIX-3 / YENİ-1 (VP7-05, 12..18, 23, 27, 36..38):** toast/rapor/kayıt/ayarlar/HUD tipografi.
4. **FIX-4 / YENİ-3 (VP7-19..22, 26, 28):** karakter yaratma, cutscene, ranking, menü.
5. **ART-P8 + P7 (VP7-24, 31..34):** chip_stack_10, shell cup, oyuncu katmanları, şablon.
6. **P2 (VP7-39..48):** juice ve piyasa dersleri; her biri düzeltme sonrası **yeni kare** ile kapıya girer.

## 5. r8 kapı ön koşulları (kare öncesi otomatik red)

- Host `activeInHierarchy` 13 karede `false`; `13/14/08_minigame`'de doğru oyun görseli.
- `LAST NUMBERS` panelinde saf beyaz (`>244`) > 1.000 px blok yok.
- `20_newspaper` E6 bileşeni = 0; manşet/gövde kırpık piksel = 0.
- `06/12` boş nokta = 0; grafik 7 yuva.
- `23_save_slots` başlık ve Autosave y kutusu kesişimi = 0; `Smoke`/`Smoke Tester`/`Unnamed`/`Venue: Smoke Club` metni yok.
- Öğretici kartı `(28,766)–(880,979)` ile açık modal dikdörtgeni kesişimi = 0.
- Sokakta `Hi-Lo case`/`Shell box`/`Barbut wall`/`High-card lamp` etiketleri ve tooltip hiçbir chibi/metinle kesişmiyor; >220 parlak alan < 3.000 px.
- `UNDER 7`/`OVER 7` kontrastı ≥ 4,5:1.

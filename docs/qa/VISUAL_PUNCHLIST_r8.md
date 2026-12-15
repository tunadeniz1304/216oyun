# House Edge — Görsel Düzeltme Listesi Tur r8 (VISUAL PUNCHLIST r8)

> Tarih: 15 Aralık 2026 · Taban: `origin/main` @ `08fca1b` · Kareler: `references/out/onizleme/r8/` = `%TEMP%\opencode\qa8\screens\` (35 PNG; `19_decision_card` ve `06b_instant_event` yok)
> Dayanak: `docs/qa/VISUAL_GATE_r8.md` (bağımsız denetim, ortalama 2,37; geçen 9/35), `docs/qa/ART_INSCENE_AUDIT_r8.md`, `docs/qa/MARKET_ADOPT_r8.md`, `docs/qa/SMOKE_BUGS_wave1_r8.md` (QA r8)
> Amaç: r8 karelerindeki her görsel kusuru ekran + piksel + kök neden (dosya/sınıf) + somut çözüm + sahip ile kapatmak. **Toplam 40 madde: P0 18 · P1 15 · P2 7.**

## Sahip etiketleri (r8 sürümü)

| Etiket | Kapsam |
|---|---|
| **[FIX-6]** | Mini oyun hostu + sokak mini masaları (host görsel katmanları, boş içerik, `Max $0`, kart/fiş/çuha, kazanç anı, `LAST NUMBERS`) |
| **[FIX-7]** | Mekân / ışık / plan: Tier1-3 oda kadrajı, bloom/ışık topları, kalabalık, PLAN paneli (açık kalma, başlık, tipografi, katalog), toast–PLAN çakışması, öğretici kartı bağlamı, gardırop/personel panelleri |
| **[FIX-8]** | Karakter yaratma / ana menü / kayıt / ayarlar (BOSS PROFILE taşma-kesilme, NAME alanı, Continue durumu, `09_continue` tekrarı, Load/Delete renkleri, seçili çözünürlük) |
| **[ART-P7]** | UI sanatı: `ui_newspaper_template_a` (şeffaf gazete), kart yüzleri, LAST NUMBERS şeridi, katalog eşya reframe iş birliği |
| **[ART-P8] / [ART-P9]** | P8 teslimleri: `chip_stack_10_a`, `chr_player_*`, `itm_street_highcard_lamp_a`, `itm_shell_cup_a`, `itm_*` doluluk/reframe; P9: ikincil eşya/ışık revizyonu |
| **[YENİ-1]** | Rapor + pano polish: `12_report` sızıntısı, rapor içerik derinliği, `24` çift bilgi, `18` doluluk, `08` metin hiyerarşisi + MR-04/06/07 sayaç/juice |
| **[YENİ-2]** | Sokak rötuş v2: High-card lamp prop, etiket kapsülü/leader, altın `PLAY …` balonu, operatör tepkisi (MR-10/12) |
| **[YENİ-3]** | Anlatı sahnelemesi: gazete P7 entegrasyonu + çift baskı temizliği, cutscene portre/altyazı |
| **[YENİ-4]** | Mağaza/Steam kapsül seti + 231 px logo testi (MR-03) |
| **[YENİ-5]** | Otomatik kare hijyen/QA betiği: 19_decision_card/06b zorunlu kare, commit/duplicate/ID taraması, host-boş/PLAN-E6 assert'leri |

---

## 1. P0 — Engelleyici (18 madde)

### VP8-01 — Dört mini oyun karesinde içerik alanı bomboş renk dikdörtgeni; başlık/sekme/oyun uyumsuz · **P0** · `[FIX-6]`
- **Ekranlar:** `08_minigame, 13_minigame_roulette, 14_minigame_blackjack, 08c_minigame_slot`.
- **Kanıt:** İçerik alanı `(312,282)-(1612,718)` = 1.321.280 px. `08_minigame` ve `13`: **%99,4 tek renk kahve rgb(90,61,42)**; `08c` ve `14`: **%99,9 tek renk mor rgb(29,24,54)**. `13` başlık `STREET HI-LO MINI-GAME` + **HI-LO sekmesi seçili** (kare adı roulette); `14` başlık `LUCKY SLOTS MINI-GAME` + **SLOT seçili** (kare adı blackjack; `08c` ile fark yalnız 1.172 px). `Max $0` dört karede de yanlış (kasa $190–$240). `08`/`13`'te Necmi kartı `(28,766)-(880,979)` hostun sol altını kesiyor.
- **Kök neden:** `UI/MiniGamePlayerHost.cs:757-796` `SelectKind`/`RefreshVisualsForCurrent` yalnız `_selectedKind`'ı çiziyor; oturum türü ile sekme eşlenmiyor, `Open()` sonrası `ShowForKind` çağrısı oturum yokken kökleri boş bırakıyor. `UI/MiniGames/VisualMiniGameViews.cs:400-433` `ShowForKind`: `RefreshHiLo(null)`/`RefreshRoulette(null)`/slot-blackjack köklerini `SetActive(kind==X)` yapmıyor, arka plan rengi kalıyor; `EnsureHiLoRoot` (451+) / `EnsureRouletteRoot` (860+) oturum yokken kart/çark çizmiyor. `MaxText` `_session==null` iken 0 basıyor.
- **Somut çözüm:** (1) `Open(kind, session)` türü **tek kaynak** yap: `_selectedKind = session.Kind`, sekme ve başlık bundan yazılsın; `14` blackjack karesi `GameKind.Blackjack` oturumu açsın. (2) `ShowForKind` dört kök için `root.SetActive(kind == X)`; oturum yoksa `RefreshHiLo(null)` "SIT DOWN to deal" + boş yeşil çuha + 2 kart yuvası; `RefreshRoulette(null)` P6 `roulette_mini_wheel_a` + ızgara + çip rayı; slot için R-12 kabin silueti + 3 makara yuvası; blackjack için `card_back_ai_a` + 2×3 yuva + `DEAL`. (3) `MaxText = state.Cash - committed` (asla 0 değil). (4) Host açıkken Necmi kartını gizle (`TutorialController.HideForModal()`), hostu `(320,96)-(1600,960)` veya kartı sağ alta al. (5) Kare başına assert: içerik alanı en sık renk payı **<%85**; ekran adı ↔ başlık ↔ seçili sekme aynı oyun.
- **Kabul:** `08/13`'te Hi-Lo çuhası+kartlar, `08c`'te slot kabini+3 makara, `14`'te blackjack masası; `Max $X>0`; Necmi kartı host kutusuyla kesişim 0 px².

### VP8-02 — `08b_citymap_relocate` hâlâ HI-LO hostu + `LAST NUMBERS` içinde 100×100 saf beyaz kare; taşınma onayı yok · **P0** · `[FIX-6]` + `[FIX-7]`
- **Ekran:** `08b_citymap_relocate`.
- **Kanıt:** Host `(283,140)-(1637,935)`, başlık `STREET HI-LO MINI-GAME`, `ROULETTE` sekmesi seçili + çark/ızgara çizili; `LAST NUMBERS` panelinde **`(1485,464)-(1585,564)` = 10.000 px `>244` saf beyaz kare**, arkasında `N…` metni kesik. Necmi kartı `(28,766)-(880,979)` hostun `SIT DOWN` satırını kesiyor; arka planda plan paneli + `OPEN NIGHT` + ROTATE/MOVE/DONE çubuğu; HUD `TIER 3 · SEASIDE` (kare taşınma onayı değil).
- **Kök neden:** `VisualMiniGameViews.cs:949-990` `LastNumbersPanel` içindeki `row.Chip = chipBlankSprite != null ? CreateImage(...) : null` — `chipBlankSprite` boşken beyaz varsayılan doku veya `LastNumbersPanel` placeholder görseli 100×100 kalıyor; `RefreshRoulette(null)` geçmiş yokken gizlemiyor. `MiniGamePlayerHost.cs:804-821` katalog/seçim yolu `ShouldStayOpen` kontrolünü aşıp `Open()` çağırıyor; `RelocationManager` açılışında host `Close()` çağırmıyor.
- **Somut çözüm:** (1) `EnsureRouletteRoot` içinde `HistoryPlaceholder`/100×100 `Chip` görselini kaldır; geçmiş yokken `LAST NUMBERS` altına 18 px `No spins yet` yaz, `chipBlankSprite==null` ise doku üretme (düz koyu panel). (2) `RelocationManager`/`CityMapController` `Relocate here` tıklamasında `MiniGamePlayerHost.Close()` + PlanPanel gizle; taşınma onay modalı tek modal olsun. (3) `RefreshVisualsForCurrent` başlık/sekme/görseli `session.Kind`'dan senkronla. (4) Kare: `08b`'de `IsOpen==false`, plan paneli yok, `Relocate to …` modalı görünür; `>244` blok = 0.
- **Kabul:** Beyaz kare 0 px; host çerçevesi yok; taşınma onayı başlığı + `Confirm/Cancel` görünür.

### VP8-03 — Gece/plan karelerinde PLAN paneli açık kalıyor; `#E6E6E6` 10.057 px + 4×26.697 px saf beyaz katalog alanı · **P0** · `[FIX-7]`
- **Ekranlar:** `06_venue_night, 09_venue_plan, 10_venue_night_crowd, 15_placement_ghost, 25_tier2_night, 26_tier3_night` (aynı panel `12_report` arkasında da var → VP8-13).
- **Kanıt:** PLAN paneli `(1384,140)-(1900,1015)` = 516×875 px (ekranın ~%22'si). E6 maskesi: `(1400,384)-(1640,428)` **10.057 px** + `(1648,384)-(1888,428)` 9.548 px + iki sekme daha (6.397/6.328 px). Saf beyaz `>244`: `(1400,576)-(1636,700)` **26.710 px**, `(1400,810)-(1636,934)` 26.427 px, `(1652,810)-(1888,934)` 26.096 px, `(1652,576)-(1888,700)` 25.984 px — katalog kartlarının görsel alanı. `06/10/25/26`'da gece `Running` iken panel açık, `OPEN NIGHT` pasif altın; `25`/`26`'da sağdaki odanın tamamı panelin altında.
- **Kök neden:** `UI/PlanPanelController.cs:282` `SetBuildChromeVisible(inPlan)` yalnız BUILD şeridini gizliyor; panel kökü `NightPhase.Running/Report` sırasında kapanmıyor. `Editor/SceneBuilder.Hud.cs`/`SceneBuilder.cs` PLAN sekmeleri `#E6E6E6`, kart görsel alanı `#FFFFFF` sert dolgu ile kuruluyor. `GetComponents`/`CanvasGroup` yok.
- **Somut çözüm:** (1) `PlanPanelController`: `state.CurrentPhase != NightPhase.Plan` iken `panelRoot.SetActive(false)` (veya `CanvasGroup.alpha=0; blocksRaycasts=false`), kapanışta gece sadece `SpeedCapsule` ve `EVENT LOG` kalsın; `09/15`'te panel görünür. (2) Sekme zeminleri `#EDEAE2`, kart görsel alanı krem `#F4F1E8`/pastel `#DCE6F2` yap; saf beyaz (`>244`) ve E6 bileşeni 0 px olsun. (3) Katalog kartı görsel alanını 236×124 yerine 250×96 yap veya ikonu büyüt (VP8-28). (4) Kare öncesi assert: `E6>2000 == 0` ve `white>244 > 2000 == 0`.
- **Kabul:** 6 karenin hiçbirinde E6 > 2.000 yok; `>244` > 2.000 yok; gece karelerinde PLAN paneli görünmez.

### VP8-04 — Mekân ışıkları patlamış: Tier1 sarı bloom chibileri yıkıyor, Tier2 mor sis, Tier3 üç dev altın top · **P0** · `[FIX-7]`
- **Ekranlar:** `06_venue_night, 10_venue_night_crowd, 25_tier2_night, 26_tier3_night`.
- **Kanıt:** `06/10`: merkez `(450..720, 200..600)` bölgesinde chibilerin gövdeleri beyaza kaymış, sadece kafaları seçiliyor; kare `>220` parlak piksel **777.314 / 767.915** (HUD+panel dahil; oda içi tepe 255), L=**111,8 / 110,3** (üst bant 110). `25`: `(500..1450, 180..760)` dev mor sis bulutları; görünen chibi ~6. `26`: üç ayrı altın disk `(330..580, 380..520)`, `(740..980, 330..480)`, `(1130..1370, 350..500)` duvar panosu gibi; tepe parlaklık 255.
- **Kök neden:** `Editor/SceneBuilder.Venue.cs` oda `Light2D` + `UI/Effects/TierLightRig.cs` `Tier1Profile GlowDiameter=2.6/GlowAlpha=0.22` (satır 106-166), `Tier2Profile 3.2/0.24`, `Tier3Profile 2.3/0.22` + additive glow sprite'ları + `LightFlicker` aynı koordinatlarda üst üste; `Atmosphere` vignette/glow katmanı bloom'u maskelemiyor. `26`'daki "toplar" avize/aplik yerine glow sprite'ının düz disk olarak çizilmesi.
- **Somut çözüm:** (1) `TierLightRig`: oturma/oyun alanında `GlowAlpha` 0.22→0.10, `GlowDiameter` 2.6→1.8; additive glow sprite'ı **screen** değil yumuşak radial alpha ile 0.25→0.12; `Tier2` mor sis `0.24→0.08`, bulut ölçeği 0.5×; `Tier3` glow'ları avize/aplik sprite'ına bağla (`itm_chandelier_*`/`itm_wall_sconce_*`), serbest disk yasak. (2) `Point Light2D` yoğunluğu 1.2→0.55, falloff 0.55; hiçbir oda pikseli >235 olmasın (HUD kremleri hariç); chibi yüzleri `#F6D58A` sıcak ışıkta okunur kalsın. (3) `Post/Global Volume` bloom eşiği 0.95, intensity 0.15. (4) Kare kabul: oda içi `>235` < 1.500 px, L 65–105, chibi başı %100 seçilir.
- **Kabul:** 06/10/25/26'da chibi gövde/kafaları kesintisiz görünür; disk bulut yok.

### VP8-05 — Toast PLAN panelinin sağ üstünü kapatıyor, `OPEN NIGHT`ı gizliyor; mesajlar çift ve ham `blocked_by_trash` ID'si basıyor · **P0** · `[FIX-7]`
- **Ekranlar:** `09_venue_plan, 15_placement_ghost, 06_venue_night, 10_venue_night_crowd, 25_tier2_night, 26_tier3_night, 16_wardrobe, 17_staff_panel` (arka planda).
- **Kanıt:** Toast kutusu `(1640,116)-(1900,330)` (ölçülen min>225 bbox `1600..1895, 116..359`), PLAN paneli `(1384,140)-(1900,1015)`; kesişim ~**260×190 px**. `09`'da plan metinleri `x 1398–1690` toast'ın altında: `…prepare the venue, then open the…`, `…use Cle…`, `Tonight's estimate…`, `Selected: Slot Machine…` kesik; `OPEN NIGHT` `(1740..1870, 144..176)` tamamen gizli. Toast içeriği: `Placed Hi-Lo Table (Standard).` + **`Cannot place here (blocked_by_trash). Press R to rotate or Esc to cancel.` iki kez** (ham ID + çift mesaj). `16/17/06`'da `Placed… Hired. Trash cleared. Renovation complete.`/`No trash piles to clean.` 3–4 satırla panelin üstüne biniyor.
- **Kök neden:** `UI/ToastView.cs:302-345` `HudLayout.ToastPlacementFor(sceneName, IsBlockingModalOpen())` "sağ üst güvenli köşe"yi `(1640,116)` olarak seçiyor; plan/gece karelerinde PLAN paneli o dikdörtgenin üzerinde; kuyruk aynı mesajı tekilleştirmiyor (`ToastView.Show`). Mesaj metinleri `PlanPanelController`/`PlacementModeController`/`BuildManager` içinden ham anahtar + insan cümlesi olarak üretiliyor.
- **Somut çözüm:** (1) `ToastView.ApplyLayout`: PLAN/gece bağlamında (`PlanPanel` görünür ve ya da `sceneName` venue) toast'ı **üst-orta** `(580,104)-(1340,176)` tek satıra al veya PLAN panelinin soluna `(10,104)-(380,?)`; sağ üstü serbest bırak. (2) Aynı mesajı 2 sn içinde kuyruğa ikinci kez ekleme; ham `blocked_by_trash` yerine `Blocked by trash` yaz (`BuildManager` hata kodu → kullanıcı metni eşlemesi). (3) Toast yüksekliği içeriğe göre 64–92 px (şu anki 214 px krem dikdörtgeni kaldır). (4) PL AN paneli açıkken toast paneli panelin altına değil ekranın boş sol/orta üstüne. (5) Kabul: toast bbox ∩ PLAN panel bbox = 0 px²; `blocked_by_trash` metni 0.
- **Kabul:** `09`'da `OPEN NIGHT` ve plan metni tam okunur; toast tek satır.

### VP8-06 — Öğretici kartı Plan/gece karelerinde sahnenin ortasında ve bağlamsız ipucu veriyor · **P0** · `[FIX-7]`
- **Ekranlar:** `09_venue_plan, 15_placement_ghost, 06_venue_night, 10_venue_night_crowd, 25_tier2_night, 26_tier3_night`.
- **Kanıt:** Kart `(28,766)-(880,979)` = 852×213 px; `26`'da sol alttaki 4–5 chibiyi, `06/10/25`'te odanın sol altını, `09/15`'te oda zeminini kapatıyor. İpuçları: `Tap a neighborhood pin on the city map.` — Plan/gece bağlamıyla ilgisiz; başlık `Kara Necmi`, `SKIP TUTORIAL` hâlâ görünür (oyun gecesi plan modunda değil).
- **Kök neden:** `UI/Tutorial/TutorialController.cs:449-477` kart yalnız modal listesine göre gizleniyor; `Plan`, `Running`, `Report` fazları için `HideForModal` çağrılmıyor; ipucu metni `step.HintEn` sabit akıştan geliyor, bağlama göre değişmiyor.
- **Somut çözüm:** (1) `Plan` ve `Running` fazlarında (`state.CurrentPhase != Street/Tutorial`) kartı `SetActive(false)`; yalnız ilk sokak öğreticisi + harita ilk açılışı için göster. (2) Gece/planda öğretici gerekiyorsa içeriği bağlama göre değiştir (`Build mode: pick a table from the catalog, click a grid cell.` / `Night is running: watch the tables, press END NIGHT when done.`) ve konumu `(28,766)` yerine PLAN paneliyle çakışmayan sol alt boş alana koy; gece `SKIP TUTORIAL` yerine `GOT IT`. (3) `12_report` gibi modallarda daima gizli. (4) Kabul: Plan/gece karelerinde Necmi kartı yok veya kompakt tek satır ipucu, chibi kesişimi 0.
- **Kabul:** `26_tier3_night`'ta 14 chibinin tamamı görünür.

### VP8-07 — PLAN başlığı üstten kesik; plan metni ~12 px ve 2,73:1 kontrast; alt footer araç çubuğuyla çakışıyor · **P0** · `[FIX-7]`
- **Ekranlar:** `09_venue_plan, 15_placement_ghost, 06_venue_night, 10_venue_night_crowd, 25_tier2_night, 26_tier3_night, 12_report` (arka plan).
- **Kanıt:** `PLAN` metni `(1398..1470, 148..174)` — panelin üst kenarı `y≈140`, harf üstleri kesik; sol altın çizgi `P` içinden geçiyor. Plan gövde satırları `x 1398–1690, y 186–320`; en koyu metin medyanı `rgb(146,147,145)`, zemin `rgb(229,227,220)` → **2,73:1** (eşik 4,5), yükseklik ~12–14 px. `QUALITY: STANDARD`/`CANCEL` şeridi `y 990–1013`; alttaki `DONE`/ROTATE barı `y 992–1046` ile aynı hizada, panelin alt köşesi ekranın altına taşıyor.
- **Kök neden:** `Editor/SceneBuilder.cs`/`SceneBuilder.Hud.cs` `PlanTitle` rect'i panelin iç `y` payı olmadan yerleştirilmiş; `PlanPanelController.cs:242-282` checklist/estimate metni `PlanReadinessChecker.FormatChecklist` düz `\n` string; font 12–13 px `ModalMuted`/gri; `PanelRoot` yüksekliği 875 px sabit, alt bar `y≈992`.
- **Somut çözüm:** (1) PLAN panelini `(1384, 130)-(1900, 972)` yap, başlık şeridi 56 px `Navy900` + `PLAN` 28 px Bold `#F4F1E8` (`x=24,y=8`), altın alt çizgi; alt footer `QUALITY`/`CANCEL` 970 altında kalmasın. (2) Checklist/estimate metni 16 px `#2A3644` (kontrast ≥ 8:1) ve satır yüksekliği 22 px; `[OK]` yeşil tik ikonu + kısa cümle (`Venue ready`, `2 tables placed`, `Dealer assigned`). (3) `Tonight's estimate` vurgulu 16 px kalın; `Selected:` satırı toast/panel altında tam görünsün. (4) Panel ile alt araç çubuğu arasında 8 px nefes.
- **Kabul:** `PLAN` başlığı tam okunur; plan metni ≥16 px ≥4,5:1; `QUALITY/CANCEL` kesilmez.

### VP8-08 — `02_character` sağ kartta nitelik değerleri kesik; yardım kutusu kartın dışına taşıyor · **P0** · `[FIX-8]`
- **Ekranlar:** `02_character, 02b_character_randomize` (`02c`'de değerler görünür).
- **Kanıt:** Değer `1`/`1`/`1` (02) ve `2`/`2`/`1` (02b) sağda `x≈1852–1866`; iç altın çerçeve `x≈1871` — rakamın sağ yarısı **kesik** (crop `02_vals.png`: yalnız `1`in sol gövdesi). Yardım kutusu `(1481,798)-(1858,913)`; kartın alt çerçevesi `y≈890` → **~23 px taşma**. `STARTING ATTRIBUTES` başlığı **doğru yazılı** (STARING hatası bu karede yok); sol altın çizgi `S` harfinin üstünden geçiyor.
- **Kök neden:** `Editor/SceneBuilder.Modals.cs:225-275` `Hint*ValueText` ve `HintHelpBox` rect'leri `BOSS PROFILE` iç çerçevesinin sağ/sol padding'ini hesaba katmıyor (`x + width` kart genişliğini aşıyor); `CharacterCreationPanel.cs` değer metinlerini sağa hizalıyor ama rect `offsetMax` dış payı yok; `HintStatsTitle` `x≈1495` ile iç çerçeve `x≈1481` arasında 14 px yok.
- **Somut çözüm:** (1) BOSS PROFILE iç içerik rect'ini `x=1508..1848` (iç pay 26 px) yap; değerleri sağdaki ayrı `x=1818..1848` sütununa al, `−`/`+` düğmelerini `02c`'deki gibi iç payla `x=1760/1810` yanında tut. (2) Yardım kutusunu kartın içine `y=760..860`'e sığdır (`height 96`, 2 satır 15 px) veya kartı `y=180..930`'a uzat. (3) `HintStatsTitle` `x=1508`'e, altın çizgi metne değmeyecek şekilde. (4) `HintCharismaValueText` 22 px Bold `#1E2B3A`. (5) Kabul: değer bbox ↔ çerçeve kesişimi 0 px²; help box kart bbox içinde.
- **Kabul:** `02/02b/02c` üç karede de sağ değerler tam ve kutu içeride.

### VP8-09 — `16_wardrobe`: son satır panel altında kesik; parça ikonları 18–22 px; Buy/Wear/Remove soluk zeytin; arka plan sızıntısı · **P0** · `[FIX-7]` + `[ART-P8]`
- **Ekran:** `16_wardrobe`.
- **Kanıt:** `Sunglasses (Glasses) · +30 prestige ·` satırı `(360..980, 880..913)` viewport/panel sınırında ortadan kesik; `Prestige 10 …` `(342..740, 225..243)` üst altın çizgi `y≈214`'e 4–6 px; parça ikonları `x≈370–385, y≈350–900` — **18–22 px**, Flat Cap ikonu yeşil leke. `Buy $600`/`Wear`/`Remove` `(995..1445, 840..893)` zemin `rgb(145,106,32)`/`rgb(102,78,49)` üzerine altın-soluk metin — pasif görünüyor. Sağda `(1600..1900)` arka planda plan paneli + toast görünür. Teknik metin: `Candidate quality: standard (needs 100+ / 300+ prestige)`, `Whale visits (VIP room): x1.03 weight`.
- **Kök neden:** `Editor/SceneBuilder.Modals.cs:578-660` `ListViewport (24,170,620,598)` yüksekliği 12 satıra yetmiyor (satır 58–62 px × 12 + 8 aralık ≈ 800+); ikon `WardrobeShopPanel.cs:229` 24×24 kutu; `BuyButton` varyantı `ButtonVariant.Primary` yerine koyu/olive; `AddModalDim` arkasında PlanPanel kapatılmıyor.
- **Somut çözüm:** (1) Panel `1280×820` `(320,130)`; liste viewport'unu `y=150..540` (390 px) veya satırları 54 px'e sıkıştır; son satır **tam** görünsün, scroll olduğunu belirten ince bar ekle. (2) İkon kutusu 64×64, sprite `preserveAspect` ile 52 px'e zoom (P8 `itm_*`/giysi ikonları reframe); satır metinleri 22 px (ad) + 18 px (prestige/fiyat). (3) `Buy` yeşil `#4AB16C` koyu metin, `Wear` altın `#F6C34E`, `Remove` kırmızı `#B8413A` krem metin, `yükseklik 48`, 200×48. (4) Üstteki teknik satırı `Prestige 10 · Cash $240` + sağda `Quality: Standard` ikon çipi yap; `Whale visits` satırını kaldır. (5) Açılışta PlanPanel/toast gizle, dim %72.
- **Kabul:** Hiçbir satır/ikon kesik değil; butonlar üç renkli; panel dışı sahne sadece karartılmış arka plan.

### VP8-10 — `17_staff_panel`: `Morale ######---- 70 · Fatigue ---------- 0` ASCII metre; ikinci aday panel altında kesik; butonlar zeytin · **P0** · `[FIX-7]`
- **Ekran:** `17_staff_panel`.
- **Kanıt:** `(485..900, 462..495)` metin: `Morale ######---- 70 · Fatigue ---------- 0`; Olga Brown satırı `(485..980, 880..913)` panelin alt çerçevesinde kesik; tüm butonlar `Leave/Bonus $25/Raise to $49/Assign table/Fire/Hire` zemin `rgb(83,61,28)` (pasif/kahve); `Generated night 8` 2 kez. Arka planda plan paneli + toast (`(1652,116)-(1894,322)`).
- **Kök neden:** `UI/Staff/StaffPanel.cs:411-423` `BuildMemberInfo` `StaffManager.FormatMeter(...)` ile `#`/`-` string basıyor; `Editor/SceneBuilder.Modals.cs` `BuildStaffPanel` viewport yüksekliği 2 aday + personel kartına yetmiyor; `CreateRowButton` koyu varyant kullanıyor; `AddModalDim` arkasında PlanPanel gizlenmiyor.
- **Somut çözüm:** (1) `FormatMeter` metnini kaldır; `StaffPanel` içinde 10 segmentli bar `Image` (dolu altın/yeşil, boş `#3B4B60`) + yanında `70` rakamı 18 px; `Fatigue` için ayrı ince bar. (2) Personel ve aday kartlarını 96 px satır yüksekliğine sıkıştır, panel `y 140..940` içinde 1 personel + 2 aday tam sığsın (veya aday listesine scroll bar + `2 more` çipi). (3) Buton varyantı: `Hire` yeşil `#4AB16C`, `Fire` kırmızı, diğerleri krem kapsül `#F4F1E8` koyu metin 18 px. (4) `Generated night 8` teknik metnini `Joined night 8` yap; açılışta PlanPanel/toast gizle.
- **Kabul:** `#`/`-` karakteri 0; Olga Brown satırı tam; butonlar renkli ve okunur.

### VP8-11 — `23_save_slots`: `Load`/`Delete` zeytin-kahve, aktif/boş ayrımı yok; meta satırı slot adının üstünde; L=10,7 · **P0** · `[FIX-8]`
- **Ekran:** `23_save_slots`.
- **Kanıt:** Aktif slot `Load`/`Delete` düğmeleri `(1175..1345, 366..410)` ve `(1355..1525, 366..410)` zemin **`rgb(83,61,28)`**; boş slot düğmeleri `y 628..672` koyu gri `rgb(52,51,54)`; ikisi de aynı "pasif" görünüm, yeşil/kırmızı yok. Meta satırı `Night 11 · Hotel Basement · $78028 · 2026-12-14 23:36 UTC` `y≈334–352`, slot adı `Autosave — Tony` `y≈374–392` — meta **üstte**. Panel `(348,184)-(1580,875)`; L=10,7; flat 52,5.
- **Kök neden:** `UI/Saves/SaveSlotsPanel.cs:172-186` `AddFixedButton` düz varsayılan buton prefab'ı (koyu/olive sprite) kullanıyor; `AddFixedButton` renk varyantı geçilmiyor. `SaveSlotsPanel` `AddFixedText` sırası başlık/meta yer değiştirmiş (meta `y=44`, ad `y=84`). Panel zemini `PanelVariant.Navy` + dim.
- **Somut çözüm:** (1) `LoadButton` `ButtonVariant.Success` (yeşil `#4AB16C`, koyu metin `#1E2B3A`), `DeleteButton` `ButtonVariant.Danger` (kırmızı `#B8413A`, krem metin) 150×46; boş slotta `interactable=false` + `alpha 0.35`. (2) Kart hiyerarşisi: ad 24 px Bold üstte (`y=28`), meta 16 px `#B9C2CC` altta (`y=64`); tarih sağ üstte 14 px. (3) Panel zemini `#1C2D3F`, kart zemin `#243A50`, başlık şeridi `Navy900` + altın 2 px; `AddModalDim` %70. (4) `Back` krem ikincil 220×52. (5) L hedefi ≥ 18–22 bu kare için (koyu modal kabul); karede en az bir yeşil + bir kırmızı buton.
- **Kabul:** Aktif slot düğmeleri yeşil/kırmızı; boş slot soluk; ad üstte.

### VP8-12 — `01_mainmenu` / `09_continue`: `CONTINUE` diğer krem kapsüllerle birebir; `09` menünün kopyası; L=23,7–23,9 · **P0** · `[FIX-8]`
- **Ekranlar:** `01_mainmenu, 09_continue`.
- **Kanıt:** `CONTINUE` kapsülü `(116,548)-(523,602)` zemin `rgb(251,250,245)`; `LOAD GAME`, `SETTINGS`, `CREDITS`, `QUIT` aynı rgb — hiçbir durum farkı yok (pasif tint/altın çerçeve/ikon yok); `01` L=**23,9**, `09` L=**23,7**; `01`↔`09` farkı 264.322 px yalnız yağmur/ışık animasyonu, tüm buton/logo birebir aynı konumda (bbox'lar aynı). `09`'da kayıt özeti/`Continue` vurgusu/son gece yok.
- **Kök neden:** `UI/MainMenuController.cs:32-43` `ContinueDisabledTint`/`ContinueDisabledTextColor` tanımlı ama `RefreshContinue()` (bkz. `Awake` sonrası) kayıt **varsa** `_continueButton` görselini diğer butonlarla aynı bırakıyor (aktif durum için altın çerçeve/ikon yok); `09_continue` sürücüsü aynı menü sahnesini farklı kare adıyla çekiyor; menü arka plan tint/parlaklık `#1C2430` altında.
- **Somut çözüm:** (1) `RefreshContinue`: kayıt yoksa `Continue` kapsülü `%45` krem + metin `#8C97A3` + `interactable=false`; kayıt varsa **altın çerçeve 3 px + sol `▶ RESUME NIGHT 11 · $78K` alt satırı** veya sağda `Night 11` çipi. (2) `09_continue` için gerçek durum: `Continue` altın çerçeveli + sağda kayıt özeti kartı (`Latest save: Night 11 · Hotel Basement · $78.028`) veya tek `CONTINUE` birinci sıraya altın; `01`'de kayıt yok senaryosu ayrı kare. (3) Arka plan vitrin/neon tabela vurgusunu +1 durak aç (L hedefi ≥ 40–55; gece için alt sınır esnetilebilir), alt caption 16 px. (4) `09`'da `NEW GAME` ikincil krem kalsın.
- **Kabul:** `01`'de pasif Continue açıkça soluk; `09`'da aktif Continue altın çerçeveli/özetli; iki kare arasında buton durumu farkı ölçülebilir.

### VP8-13 — `12_report` arkasında PLAN paneli + `BUILD MODE` kurdelesi + ROTATE/DONE çubuğu açık · **P0** · `[YENİ-1]`
- **Ekran:** `12_report`.
- **Kanıt:** Modal `(380,160)-(1552,908)`; sağında `x 1392–1896` PLAN paneli (krem sekmeler, `Street Craps Table`, `Wheel of Fortune`, `$300`/`$1.000`, `OPEN NIGHT`), üstte `BUILD MODE` kurdelesi `(820..1100, 126..155)`, altta `ROTATE/MOVE/SELL/DONE` çubuğu `(410..1510, 992..1046)`, sol altta `Wardrobe/Staff` düğmeleri. Düzlük/parlaklık: modal içi en sık renk %54,6, L=31,3.
- **Kök neden:** `UI/NightReportPanel.cs` `ShowVenue`/`Show` açılışında `PlanPanelController` ve `PlacementModeController` chrome'unu gizlemiyor; `Editor/SceneBuilder.Modals.cs` `AddModalDim` %? ve `PlanPanel` canvas sırası modalin arkasında kalıyor.
- **Somut çözüm:** (1) `NightReportPanel.ShowVenue/ShowStreet`: `PlanPanelController.SetVisible(false)`, `BuildModeBanner.SetActive(false)`, `PlacementActionBar.SetActive(false)`, `Wardrobe/Staff` düğmeleri ve HUD çubukları gizlenir; `Hide()`'da `ActivePhase`'e göre geri aç. (2) `AddModalDim` alfa `0.78` + modal dışı tüm UI `CanvasGroup.alpha=0.15`. (3) Rapor modalını 1240×800 `(340,140)`, iç padding 28 px. (4) Kabul: modal dışında plan paneli/katalog/araç çubuğu metni 0 px.
- **Kabul:** `12_report` = `06_street_report` gibi sade arka plan.

### VP8-14 — `20_newspaper`: masthead ve manşette çift baskı hayaleti; P7 şeffaf şablon yok · **P0** · `[ART-P7]` + `[YENİ-3]`
- **Ekran:** `20_newspaper`.
- **Kanıt:** `THE DAILY CHRONICLE` `(745..1175, 188..225)` ve `NEW CLUB LIGHTS UP THE HARBOR!` `(545..1375, 310..352)` harf altlarında 5–8 px kaymış ikinci soluk kopya (özellikle `DAILY`, `LIGHTS`, `HARBOR`); `TemplateImage`/dekor kaynaklı. `Assets/_Project/Art/Generated/ui_newspaper_template.png` hâlâ 1152×1536 **RGB, cornerA=255, %0 şeffaf** (eski opak şablon); `ui_newspaper_template_a.png` yok. Yan sütun gövdeleri 15–16 px.
- **Kök neden:** `Editor/SceneBuilder.Modals.cs:1736-1818` `FindSprite("ui_newspaper_template_a")` null olunca `PaperDecor` kuruluyor; `MakeDisplayText` (TitleFont Limelight + TMP materyali) `MastheadText`/`HeadlineText` için gölge/underlay veya ikinci dekor kopyası üretiyor; `NewspaperPanel.cs:114-117` `hasTemplate` kontrolü eski dosyayı devre dışı bıraksa da eski asset repoda/build kaynağında duruyor.
- **Somut çözüm:** (1) Masthead/Headline TMP materyalinde `Underlay`/`Shadow` kapat (`underlayStrength=0`), `Color` düz mürekkep `#171B24`; çift `MastheadText`/`decor` kopyası varsa tekleştir. (2) P7 teslimi `ui_newspaper_template_a.png`: **1152×1536 RGBA, cornerA=0**, krem `#EFE6CE` yalnız ince çerçeve + masthead/sütun çizgileri, basılı yazı/blok yok; `NewspaperPanel` `hasTemplate=true` yolunu kullan. (3) Yan sütun gövdesi 17–18 px, satır yüksekliği 22 px; `ALSO INSIDE` başlıkları 18 px Bold. (4) Eski `ui_newspaper_template.png` + `.meta` repodan kaldır (VP8-40).
- **Kabul:** Harflerde ikinci kopya 0; P7 şablonu `cornerA=0`; `ALSO INSIDE` gövdesi ≥17 px.

### VP8-15 — `chip_stack_10_a` hâlâ opak `#E6E6E6` + `STR-008` plakalı; `$10` fişi tüm mini masalarda beyaz kare · **P0** · `[ART-P8]`
- **Ekranlar:** `03_street_hand, 05_street_minitable_hilo, 05b_cheat_bar, 05c_craps, 05d_shell`.
- **Kanıt:** Asset `chip_stack_10_a.png`: 512×512, **cornerA=255, bbox %100×100, doluluk %100**, gri `#E6E6E6` zemin, yeşil fiş + sol altta siyah `STR-008` etiketi; ölçüm: `cornerA=255`, doluluk 100 (25/50/100: cornerA=0, bbox %61–65×78, doluluk %39–41). Ekranda `$10` düğmesi `(735..795, 620..680)` beyaz/kare ikon; `05`'te seçili fiş **boş krem daire**.
- **Kök neden:** P8 teslimi `chip_stack_10_a` dosyası hiç güncellenmemiş (25/50/100 güncellenmiş); `Editor/SceneBuilder.Street.cs` bet rayı düğmeleri sprite'ı kırpmadan gösteriyor; `StreetMiniTableView` seçili fişi `SetActive` ikonla çiziyor ama `$10` ikonu yok/boş.
- **Somut çözüm:** (1) `chip_stack_10_a.png` → mavi `#4A6FA5` 10'luk fiş yığını, 512×512 **şeffaf (cornerA=0)**, bbox %62×78, doluluk %38–42, 25/50/100 ile aynı kontur/beyaz kenar blokları; **`STR-008` etiketi kesinlikle yok**. (2) Bet rayındaki tüm fiş düğmeleri 64×64 yuvarlak buton + `preserveAspect` ikon 44×44; seçili fişte altın 3 px çerçeve + `$10` etiketi. (3) `05`'te ilk kart öncesi seçili fişi `$10` ikonuyla doldur; boş krem daire yasak.
- **Kabul:** 5 karede `$10` mavi yuvarlak fiş; `STR-` okunur metin 0 px; asset cornerA=0.

### VP8-16 — `24_relocate_confirm_t2`: aynı bilgi iki kez (düz satır + krem "düğme" satırları), başlık çerçeveye değiyor, arkada `Relocate here` açık · **P0** · `[YENİ-1]`
- **Ekran:** `24_relocate_confirm_t2`.
- **Kanıt:** Üstte 5 düz satır `(632..960, 345..468)` (`Old venue: sold for $900`, `Items moved: 2`); altta iki tam genişlik krem kapsül `(642..1285, 548..592)` = `Items: move (unfitting sold)` ve `(642..1285, 614..658)` = `Old venue: sold for $900` — **aynı iki bilgi tekrar**; başlık `Relocate to Old Depot` `y 286–315`, panel üst çizgisi `y≈283` → 3 px nefes. Arkada detay kartı `Relocate here` yeşil düğmesi `(70..280, 835..880)` ve harita leaderboard açık.
- **Kök neden:** `Editor/SceneBuilder.CityMap.cs` `BuildRelocateConfirmPanel`: bilgi satırları iki kez (üst metin bloğu + alt `MakeButton`/krem pill) eklenmiş; `RelocationManager`/`CityMapPanel` onay modalı açılırken arka plan detay kartı ve `Relocate here` düğmesini gizlemiyor/karartmıyor.
- **Somut çözüm:** (1) Üstteki düz 5 satırı kaldır; yalnız 4 ikonlu krem **kart satırı** bırak (`New venue: Old Depot — $6.000 + $90/night`, `Old venue: Back Room — sold for $900`, `Transport: −$40`, `Cash after: $24.780`), 18 px `#1E2B3A`, yükseklik 64. (2) Panel `(640,220)-(1280,760)`, başlık şeridi 56 px `Navy900` + başlık 28 px, 20 px nefes. (3) Onay açılırken arka harita dim %75 + detay kartı/`Relocate here` gizli; `Confirm relocation` altın 260×56, `Cancel` krem 200×56. (4) Kabul: aynı bilgi iki kez 0; başlık ↔ çerçeve ≥16 px.
- **Kabul:** `Old venue: sold for $900` tek kez; arkada yeşil `Relocate here` yok.

### VP8-17 — `Higher` butonu beyaz metin / yeşil zemin 2,70:1 kontrast · **P0** · `[FIX-6]`
- **Ekranlar:** `03_street_hand, 05b_cheat_bar` (`03` ve `05b`'de görünür; `05`'te ilk kart öncesi gizli).
- **Kanıt:** `Higher %63 x1,67` `(742..954, 808..872)` zemin `rgb(73,177,108)`, metin beyaz → **2,70:1** (eşik 4,5; büyük metin 3,0). `Lower %31 x3,35` `rgb(184,64,59)` / beyaz = 5,48:1 ✓. Butonlar düz dikdörtgen; `START HAND` / `CHEAT (KEYBOARD)` kapsül diliyle uyumsuz.
- **Kök neden:** `Editor/SceneBuilder.Street.cs:135-192` `StreetMiniTableView` `Higher` sonuç butonu `UiTheme` yeşil arka plan + `Light100` beyaz metin; `ButtonVariant.Success` koyu metin varyantı kullanılmamış; `Higher/Lower` düz `Image` + `Button` (kapsül sprite yok).
- **Somut çözüm:** `Higher` butonu `ButtonVariant.Success` (yeşil `#4AB16C` zemin + koyu `#1E2B3A` metin = 8,1:1) ve `Lower` `ButtonVariant.Danger` (kırmızı `#B8413A` + krem metin) olarak `MakeButton` kapsülüyle 220×52, font 22 px Bold; `START HAND`/`CHEAT` aynı kapsül dili.
- **Kabul:** Ölçülen kontrast ≥ 4,5:1 (yeşil üzeri koyu metin); iki buton da kapsül.

### VP8-18 — Mekân kalabalığı hedefin altında; `06_venue_night` ↔ `10_venue_night_crowd` aynı an; chibi duvar içinden kafa uzatıyor · **P0** · `[FIX-7]`
- **Ekranlar:** `06_venue_night, 10_venue_night_crowd, 25_tier2_night, 26_tier3_night`.
- **Kanıt:** `06`: görünen chibi ~5 (hedef R-17: 12+); `10`: ~6–7 (hedef "kalabalık"); `06`↔`10` fark yalnız 61.936 px (animasyon/ışık) — aynı sahne anı. `25`: ~6 chibi (hedef R-16: 20); bir chibi `(795..830, 500..545)` duvarın içinden yalnız kafasını uzatıyor. `26`: ~14 chibi (hedef 18–25) — en iyi kare. Hiçbir masada oturan müşteri yok; çoğu ayakta/duvar dibinde.
- **Kök neden:** `VenueCrowdPlanner` ambient slot/doluluk `Light` bağımlılığı; tier2/tier3 oda duvarları `Grid` hücrelerini kapatıyor; `CustomerSpawner`/`VenueCrowdPlanner` oturma maskesi kullanmıyor; gece `10` karesi aynı saatten çekiliyor (`SpeedCapsule` 21s/21s).
- **Somut çözüm:** (1) Tier1 ≥8, Tier2 ≥14, Tier3 ≥18 görünür chibi; her oyun masasında en az 1 **oturan** müşteri (`chr_customer_*_sit_01` sandalye üstünde, ayak hizalı), bar önü 2, giriş 1. (2) Duvar arkasında kalan chibileri görünür hücrelere taşı (`ShowThrough` yok); `10_venue_night_crowd` 25–30 sn ileride daha kalabalık an. (3) Kare assert: ekran içi chibi sayısı ≥ hedef × 0,75; `06 != 10` belirgin fark.
- **Kabul:** `06` ≥8, `10` ≥10, `25` ≥12, `26` ≥16 görünür chibi; duvar içinden kafa 0.

---

## 2. P1 — Okunurluk, hizalama, boş panel, tutarlılık (15 madde)

### VP8-19 — `06/12_report`: sütunlar 1–4 satırla boş; 14–16 px metin; 7-gece grafiği geçmişsiz · **P1** · `[YENİ-1]`
- **Kanıt:** `06`: INCOME 1 satır (`Won on the street $0`), EXPENSES `No expenses tonight`; sütunlar `y 295–470` ~%65 boş; KEY METRICS satırları 14 px; `Hands played: 6` 14 px; `Map unlocks at $500 — $386 to go` 14 px; grafikte 1 kırmızı çubuk + 6 yuva boş (`1` etiketi). `12`: 1 income + 4 expense satırı; metin 14–16 px; L 10,8/31,3.
- **Kök neden:** `UI/NightReportPanel.cs` gerçek oyunda INCOME/EXPENSES satırlarını yalnız dolu kalemlerden üretiyor; `_streetHistory`/`_venueHistory` oturum içi; `Editor/SceneBuilder.Modals.cs` font 14–16; boş satırlar için bilgi/ipucu yok.
- **Çözüm:** Raporu R-09 gibi 5+5 satırlık sabit şablon yap: 0 kalemler `0` değeri ve soluk ikonla görünsün (`Rent $20`, `Wages $44`, `Electricity $15`, `Other cash $75` hepsi listelenir); 6 geçmiş gece `SaveData`'dan okunur (yoksa `—` + gri 6 px taban); satır 18 px Bold değer, 18 px etiket; KEY METRICS 16 px; `NEXT NIGHT` 240×56; modal iç doluluk ≥ %45, zemin ≤ %60. `12` için VP8-13 sızıntı gizleme.
- **Kabul:** `06/12` satır ≥18 px; grafik 7 yuva etiketli; boş sütun yok.

### VP8-20 — Karakter yaratma: R-11'deki NAME alanı yok, düzlük %80, alt/orta boşluklar · **P1** · `[FIX-8]`
- **Ekranlar:** `02_character, 02b_character_randomize, 02c_character_attributes`.
- **Kanıt:** Üst `CREATE YOUR BOSS` kapsülü + `APPEARANCE` + 5 nokta + özet satırı; R-11'deki **NAME giriş kutusu** (isim + kalem ikonu) yok — isim yalnız tek satırlık özetin içinde (`No name yet` / `Lucky Tony "Tony"`). Kartlar `y 180–930`, orta podyum `x 720–1200`; düzlük **%80,0–80,1** (hedef <%65), ekran L 63–65. Sağ kart alt notu 2 satır; `BUILD YOUR LOOK` R-11'deki `CHOOSE ORIGIN` (4 kart) değil.
- **Kök neden:** `Editor/SceneBuilder.Modals.cs:52-400` `BuildCharacterCreationPanel` R-11 NAME/origin kartlarını içermiyor; kart zeminleri `#F4F1E8` ekranın ~%55'i; podyum arka planı tek düz koyu kutu.
- **Çözüm:** Orta üst `(800,110)-(1120,166)` krem `NAME: Lucky Tony` giriş kutusu ekle (kalem ikonu); sağ karta `CHOOSE ORIGIN` 3–4 seçenek karti (Street Dealer +%10, Club Manager, Smuggler; seçili altın çerçeve); zemin kontrastını artırmak için podyum arkasına sıcak yağmur/spot hüzmesi + zemin `#1E2B3A` hafif doku; kart genişliklerini 420→400 sabitle; `NEXT` altın.
- **Kabul:** R-11 ile yan yana 3 sütun + NAME + origin; düzlük < %65.

### VP8-21 — Sokak mini masaları (`05/05c/05d`) boş çuha ve boş alt panel; `05`'te seçili fiş boş · **P1** · `[FIX-6]`
- **Kanıt:** `05`: çuha `(406,272)-(1516,555)` içinde yalnız arka kart `(1120..1264, 268..500)`, sol ~700 px boş; seçili fiş `(406..470, 628..684)` bomboş krem daire. `05c`: çuha içinde 1 ipucu + 2 kapsül (y≈500–550), alt oda boş; `Roll dice` düz yeşil dikdörtgen `(747..1172, 805..872)`. `05d`: 3 kupa (y≈340–465), alt `700–870` boş lacivert (~%20 modal). L 18,5–21,2.
- **Kök neden:** `StreetMiniTableView` oturum öncesi masa durumları için iskelet çizmiyor; `05c` zar/alan, `05d` fincan altı temas gölgesi/ipucu yok; `Editor/SceneBuilder.Street.cs:135-192` modal 784 px yüksek, içerik 560 px'e sıkışmış.
- **Çözüm:** (1) Boş çuhada `Place your bet and press START HAND` 22 px ipucu + sol yarıya büyük kart yuvası silueti ve 2 kart arkası; `05`'te seçili fiş `$10` ikonu. (2) `05c`: 2 zar görseli (`dice_*` P6) + `7` çizgisi; `Roll dice` kapsül 260×56 yeşil koyu metin. (3) `05d`: 3 kupanın altına 90×22 yumuşak elips gölge + `Pick the cup` ipucu. (4) Modalı 1180×720'ye indir, alt boşluğu kaldır; tüm gövde ≥18 px.
- **Kabul:** Çuhada tek başına kart arkası/boş daire yok; alt 150 px boşluk yok.

### VP8-22 — `08_citymap`: `CITY LEADERBOARD`/`CITY MILESTONES` başlıkları çerçeve çizgisine biniyor; 13–14 px düşük vurgulu meta; board altı boş · **P1** · `[YENİ-1]`
- **Kanıt:** `CITY LEADERBOARD` `(1492..1770, 170..196)` başlığı panel üst çizgisi `y≈166–170` ile temas; aynı `CITY MILESTONES` `(1492..1770, 618..642)` vs `y≈614`. Satır alt yazıları `Rating 2.8 · Venue $15,000` ~13–14 px; footer `Live city rank #4…` `(1508..1870, 868..888)` 13 px; 4 satır `y 196–470`, altında `470–860` arası ~90 px boş + footer. Milestone açıklamaları 14 px (`Hold $500 in cash…`).
- **Kök neden:** `UI/CityMap/CityMapPanel.cs` başlık TMP rect'i panelin `y=0`'ına çakışacak şekilde; `Editor/SceneBuilder.CityMap.cs:349-376` satır meta font 13–14; leaderboard yuvası 5 satırlık ama sadece 4 rakip var, 5. satır boş.
- **Çözüm:** Başlıkları panel içine 12 px payla (`Navy900` 46 px şerit + başlık 22 px Bold, ikon 28 px); satır meta 16 px ve kontrast ≥ 4,5 (krem satırda `#3A4654`); footer 15 px; 4 satırı panel yüksekliğiyle ortala veya 5. `—` satırı ekle; milestone gövdesi 16 px, ödül rozeti 16 px. `Buy venue` düğmesi 48 px yüksek.
- **Kabul:** Başlık ↔ çizgi kesişimi 0; meta ≥16 px.

### VP8-23 — `18_ranking` boş durum modalı hâlâ ~%65 düz lacivert · **P1** · `[YENİ-1]`
- **Kanıt:** Modal kutusu `(502,210)-(1420,870)` = 918×660; içerik kupa `(945..1000, 325..385)`, başlık `y≈412`, 2 satır, 3 madde `y 505–635`, `FIRST TABLE · NIGHT 7` `(793..1132, 682..722)`, `CLOSE` `(830..1100, 797..845)`. Modal içi en sık renk payı **%65,3**; madde işaretleri 18 px, satırlar 20–22 px.
- **Kök neden:** `Editor/SceneBuilder.Modals.cs:1036-1050` panel 916×565 sabit ve boş durum tek blok; `UI/Rivals/RankingPanel.cs:207-263` veri yokken tablo iskeleti çizilmiyor.
- **Çözüm:** Boş durumda paneli 720×520'ye küçült veya 5 satırlık soluk `#1. —`, `#2. —` tablo iskeletini `Locked until night 7` çipiyle göster; madde işaretlerini altın kupa ikonlarına çevir; `FIRST TABLE · NIGHT 7` düğmesini `CLOSE` ile aynı satıra sağa al; iç doluluk ≥ %45.
- **Kabul:** Modal zemin doluluğu ≤ %60; panel boş görünmüyor.

### VP8-24 — `27_settings`: iki çözünürlük düğmesi birebir aynı (seçili durum yok); onay kutusu dili tutarsız; L=12,1 · **P1** · `[FIX-8]`
- **Kanıt:** `1920 x 1080` `(603..932, 650..706)` ve `1280 x 720` `(970..1300, 650..706)` ikisi de `#253247` zemin + ince altın çerçeve + beyaz metin — seçili olan ölçülemiyor. `Fullscreen` onay kutusu `(598..642, 505..548)` boş gri kare; `Kara Necmi tips` `(598..642, 569..612)` içinde yeşil daire. `SETTINGS` 28 px başlık ama panelin sol üstünde `HOUSE EDGE` logosunun `E`si `(558..560)` altında kesik. L=12,1, kenar 0,0166.
- **Kök neden:** `Editor/SceneBuilder.Modals.cs` `BuildPauseSettingsPanel` seçili çözünürlük için ayrı varyant/renk atamıyor; `PauseSettingsPanel.cs` `Refresh` seçili buton referansını tutmuyor; checkbox ikonları iki farklı sprite; arka plan ana menü tam karartılmıyor.
- **Çözüm:** Seçili çözünürlük `#F6C34E` dolgu + `#1E2B3A` metin + 3 px altın dış çerçeve; seçili olmayan `#243A50` + krem metin; `Fullscreen` ve `Kara Necmi tips` aynı 24×24 kare onay kutusu (işaretli altın tik, boş `#3B4B60`); modal arkasına %80 siyah dim + ana menü `CanvasGroup.alpha=0.25`; panel `(560,220)-(1360,860)`, başlık şeridi 56 px.
- **Kabul:** Seçili çözünürlük renkle ayırt edilir; iki onay kutusu aynı dilde.

### VP8-25 — `22_cutscene`: altyazı 20 px, ilerleme 14 px; R-08'deki konuşmacı portresi/isim kutusu yok; L=14,4 · **P1** · `[YENİ-3]`
- **Kanıt:** Altyazı `(162..880, 1004..1027)` 20 px; `1 / 3` `(1735..1765, 955..970)` 14 px; `SKIP >` 140×44. Görsel çerçevesi `(285,115)-(1635,885)`; üstte `Opening Night` 40 px; siyah bantlar nedeniyle L=14,4 (oda görseli dışında %55 siyah).
- **Kök neden:** `Editor/SceneBuilder.Modals.cs:1320-1360` `CaptionText 24` otomatik küçülüp 20 px'e iniyor; `CutscenePlayer.cs` R-08 portre/diyalog kutusu şablonunu uygulamıyor; siyah bant oranı yüksek.
- **Çözüm:** Alt banda 28 px krem altyazı (2 satır max) + sol alta 72 px yuvarlak konuşmacı portresi + isim (`SERGEANT O'MELLEY`/`KARA NECMİ`) krem kutu; `1 / 3` 16 px + 3 nokta göstergesi; görseli `1344×740` yapıp siyah bandı daralt (L ≥ 20); `Skip` 160×48.
- **Kabul:** Altyazı ≥24 px; portre/isim görünür.

### VP8-26 — Sokak rötuşları: `High-card lamp` prop'u okunmuyor, etiket kapsülleri hâlâ büyük, altın `PLAY …` balonu yok, `07` = `04` tekrarı · **P1** · `[YENİ-2]`
- **Kanıt:** `04_street_scene`: `High-card lamp` kapsülü `(425..645, 635..675)` ~220×40 px; prop lamba direğinin üstündeki yeşil tabela ~35×45 px (`(487..522, 555..600)`). `Hi-Lo case` kapsülü `(670..850, 705..745)` 180×40; `Kara Necmi` `(915..1115, 515..560)` 200×45; `Shell box` `(1255..1415, 890..930)`. Hiçbirinde R-18'deki altın `PLAY HI-LO` balonu ve aşağı oku yok. `07` ↔ `04` fark 27.573 px (aynı tooltip/aynı an).
- **Kök neden:** `Editor/SceneBuilder.Street.cs` spot etiketleri `MakeStreetSpot` sabit kapsül; `High-card lamp` P6 sprite'ı bbox %24×78, doluluk %7,2 (`itm_street_highcard_lamp_a.png`); hover balonu `StreetSpotView.cs` yalnız tooltip açıyor.
- **Çözüm:** (1) `High-card lamp` dosyasını P8'de reframe et (VP8-30) veya sahnede 1.4× büyüt + sıcak ampul glow'u; (2) etiket kapsüllerini 18 px Bold, yükseklik 30, genişlik `Preferred`, prop tabanına 6 px + ince koyu leader çizgi; hover'da kapsül gizlenip altın `PLAY HI-LO` balonu (24 px Bold `#FFEBC4` + aşağı ok) açılsın; (3) `07_hud_goal` için hedef vurgusu (ilk kez `Hi-Lo` tooltip'i veya `OBJECTIVES` bir satırının tamamlanması) farklı an çekilsin.
- **Kabul:** Etiket-genişlik ≥ prop genişliği değil; altın balon görünür; 07 ≠ 04.

### VP8-27 — `03_street_hand`: kart hâlâ 100×130 (R-13 170×236), yardımcı metinler 16–17 px, çuha altı boş şerit · **P1** · `[FIX-6]`
- **Kanıt:** `5 of spades` kartı `(684..782, 336..464)` = 98×128; arka kart `(1118..1264, 296..500)` = 146×204; `5 of spades` 18 px, `Max $30 · min $10 · cash $200` 17 px, `Cheat: time the bar…` 17 px; çuha `(406,272)-(1516,555)` altında `y 560–612` boş kahve şerit; alt `y 705–870` boş lacivert.
- **Kök neden:** `UI/Street/StreetMiniTableView.cs` kart sprite boyutu 98×128 sabit; `Editor/SceneBuilder.Street.cs` modal 784 px yükseklik ve 4 satırlık alt bilgi; R-13 oranı (kart %48 çuha yüksekliği) uygulanmamış.
- **Çözüm:** Mevcut kartı 160×210 (çuha yüksekliği 320 px) yap; arka kartı 180×226; P7 `ART-CRD-01` 256×360 kart yüzü gelince netleştir; yardımcı satırları 18 px (`ModalBodyText`), `Cheat` satırını 18 px ve sarı vurgulu; boş kahve şeridi kaldır, alt bloğu 120 px yukarı çek.
- **Kabul:** Kart ≥150×200; tüm gövde ≥18 px; boş şerit yok.

### VP8-28 — Katalog kartı eşya ikonları ~28–40 px (beyaz alanın ~%5'i); reframe/zoom · **P1** · `[ART-P8]` + `[FIX-7]`
- **Kanıt:** PLAN paneli kartları `(1404..1634, 480..700)` ve `(1656..1884, 480..700)`: `Hi-Lo Table` ikonu `(1495..1545, 536..570)` ≈ 50×34 px; `Street Craps Table` ≈ 44×28; `Slot Machine` `(1512..1540, 706..760)` ≈ 28×54; `Wheel of Fortune` ≈ 36×44 — kart görsel alanı 236×124 beyazın %4–8'i. `12_report` arka planında aynı ikonlar 35–45 px.
- **Kök neden:** `Assets/_Project/Art/Generated/itm_*` sprite'ları 512/1024 tuvalde %5–27 dolu; `PlanPanelController`/`SceneBuilder.Hud.cs` kart `Image.preserveAspect` tuvalin tamamını sığdırıyor.
- **Çözüm:** (1) Kod tarafı: kart ikonunu `ItemSpriteFraming` benzeri bbox kırpmasıyla alanın %78'ine büyüt (preserveAspect + rect 200×88, ikon min 84 px yüksek); (2) P8 toplu reframe: `itm_slot_machine_*`, `itm_wheel_of_fortune_*`, `itm_craps_table_*`, `itm_hilo_table_*` bbox %70–75, doluluk %35–45; (3) kart görsel alanı pastel `#DCE6F2` (saf beyaz değil); fiyat 26 px yeşil, bakım 22 px kırmızı, çipler 18 px.
- **Kabul:** İkon yüksekliği ≥84 px; beyaz blok 0.

### VP8-29 — `itm_shell_cup_a`: kupa düzeldi ama metalik teneke + siyah çizik; sahnede gölge yok · **P1** · `[ART-P8]`
- **Ekran:** `05d_shell`.
- **Kanıt:** Asset 512×512, `cornerA=0`, bbox %64×78, doluluk %33,9 — kırmızı şeritli gri teneke fincan; siyah yırtık/çizik `(35..185, 130..400)`; ekranda 3 kupa `(642..752, 342..464)`, `(927..1037, 342..464)`, `(1212..1322, 342..464)` altında gölge yok; çuha düz yeşil.
- **Kök neden:** P6 kupası boyama/gradyanlı metalik; `StreetMiniTableView` kupa altına gölge sprite'ı eklemiyor (`BuildStreetVisuals`).
- **Çözüm:** Kupayı mat krem/kırmızı deri fincan diline çek (iki düz ton + 4 px `#2B1B14` kontur, metalik highlight/siyah sıçrama yok; kırmızı şerit kalsın), doluluk %35–40; 3 kupanın altına 96×20 yumuşak siyah elips (alpha 0.28) + çuhaya hafif iç gölge.
- **Kabul:** Asset iki ton + kontur; sahnede her kupa zemine oturur.

### VP8-30 — `itm_street_highcard_lamp_a` (bbox %24×78, doluluk %7,2) ve `itm_street_craps_wall_a` serbest duvar parçası · **P1** · `[ART-P8]`
- **Ekranlar:** `03_tutorial, 04_street_scene, 07_hud_goal`.
- **Kanıt:** `highcard_lamp`: 768×1024, bbox %24×78, doluluk %7,2; sahnede yeşil tabela ~35×45 px. `craps_wall`: 1024×1024, bbox %61×78, doluluk %27,6; `04`'te `(1503..1640, 520..640)` tuğla duvar parçası yeşil masanın arkasında kaldırımda serbest duruyor, masanın ayakları kaldırımda; binaya bağlı değil.
- **Kök neden:** P6 teslimleri; `SceneBuilder.Street.cs` spot prop'ları 290×280 kutuya `preserveAspect` sığdırıyor, bbox dar olan prop küçülüyor.
- **Çözüm:** (1) `highcard_lamp`: tuvali kırp/reframe (bbox ~%68×78), yeşil abajur + sıcak ampul (kendi glow'u 36 px), düz iki ton + kalın kontur; sahnede 110×140 px. (2) `craps_wall`: ya duvar parçasını kaldır (yalnız katlanır barbut masası + 2 zar + gölge) ya da binanın zemin katı duvarına bitişik/aynı perspektifte tek parça yap; kaldırıma yaslanan serbest duvar olmasın; altına temas gölgesi.
- **Kabul:** İki prop da tanınıyor ve zemine/perspektife oturuyor.

### VP8-31 — Oyuncu katmanları (`chr_player_*`) stil uyumu: yumuşak gradyanlı anime chibi vs kalın konturlu sokak chibileri · **P1** · `[ART-P8]`
- **Ekranlar:** `02_character, 02b_character_randomize, 02c_character_attributes`.
- **Kanıt:** Önizlemede chibi büyük kafalı ve sevimli (kafa oranı ~%42, takım/beyaz tişört); ancak cilt/saç yumuşak gradyan + ince kontur, gölge hava fırçası; sokak/sahne chibileri (`chr_operator_*`, `chr_kara_necmi_*`) kalın koyu kontur + düz iki ton. `16_wardrobe` önizlemesi ve `22_cutscene` illüstrasyonu da aynı yumuşak oyuncu katmanlarını kullanıyor.
- **Kök neden:** `chr_player_*` 17 katman P1/P8 dosyaları; `LayeredCharacterView` bu katmanları birleştiriyor; P8 `ART-P8-01` revizyonu henüz uygulanmamış.
- **Çözüm:** 17 katmanı düz iki ton + 4 px `#2B1B35` kontur + kafa %42–45'e çek; `hair_03` kask görünümünü tara/topuz yap; yüz katmanları nokta göz + kaş; gölgeyi 1 ton koyu düz renkle ver; `02` podyum arkasına hafif spot hüzmesi.
- **Kabul:** `chr_player_m_body_base` ile `chr_staff_dealer_01` yan yana aynı çizgi kalınlığı/düz ton ailesinde.

### VP8-32 — P3/P4/P5 eşyaları sahnede hâlâ görünmüyor: bar tezgâhı, avize, lavabo, kamera, kanepe, sahne · **P1** · `[FIX-7]` + `[ART-P9]`
- **Ekranlar:** `06_venue_night, 10_venue_night_crowd, 25_tier2_night, 26_tier3_night` (`22_cutscene` illüstrasyonunda bar/avize görünüyor ama oyun içi odada yok).
- **Kanıt:** `06`: oda içinde yalnız 1 kutu/sandık, masa yok, bar yok; `26`: 3 yeşil oyun masası + duvar lambrileri + chibiler var; avize/sahne/bar/kanepe/lavabo/kamera görünmüyor (kadraj duvarları ve PLAN paneli kapatıyor; ışık topları da maskeliyor). `25`: rulet masası 1 adet, bar/slot/kanepe yok.
- **Kök neden:** `Editor/SceneBuilder.Venue.cs` oda kurulumu kamera zoom'u ve prop yerleşimi; PLAN paneli sağ %27'yi kapatıyor; eşyalar ya duvar arkasında ya da yerleştirilmemiş; P3/P4/P5 asset'leri sahnede test edilmemiş (r7'de host kapalıydı).
- **Çözüm:** (1) Oda kamerasını geri çek (`orthographicSize` +%15; diorama ekran genişliğinin %70'i, çevresinde slate pay) böylece bar/slot/kanepe/avize görünür; (2) P3/P4/P5'ten Tier1'e bar tezgâhı + 2 tabure + duvar aplikleri, Tier2'ye slot sırası + bar + kanepe, Tier3'e sahne/avize + VIP köşesi yerleştir; (3) PLAN paneli gece kapalı olunca (VP8-03) sağ %27 açılır; (4) `itm_chandelier_cheap_a` (bozuk asimetrik), `itm_chandelier_luxury_a` (kontursuz), `itm_toilet_sink_*`/`itm_security_camera_*` (hayalet), `itm_bar_counter_palace_a` (2× yüksek), `itm_sofa_set_*` (iki nesil) P9'a revizyon notu.
- **Kabul:** Tier1 gecede bar + ≥2 masa/makine, Tier2'de slot sırası + bar, Tier3'te avize/sahne görünür.

### VP8-33 — Kanıt hijyeni: `19_decision_card` ve `06b_instant_event` yok; `08c`≈`14`; QA tablosu karelerle uyuşmuyor · **P1** · `[YENİ-5]`
- **Kanıt:** Klasör 35 PNG; `19_decision_card` yok, `06b_instant_event` yok; QA r8 raporu "36 kare" diyor ve QA tablosunda `06b` (R-15) + `19` satırları var, `09_continue` satırı yok, `08c` var. `08c_minigame_slot` ↔ `14_minigame_blackjack` farkı **1.172 px** (yalnız Cash + saat + `$` işaretleri) — iki ayrı oyun kanıtı değil. `08_minigame` ↔ `13_minigame_roulette` farkı 200.446 px (sonuç/bet farkı dışında aynı boş kahve).
- **Kök neden:** `AutoPlaySmokeDriver` kare listesinde 19/06b yok/çekilemiyor; karar kartı tetiklenmiyor; slot/blackjack ayrı oturum açmıyor (VP8-01).
- **Çözüm:** Sürücüye zorunlu kare listesi (`35+19 = 36 ad`) + "eksikse FAIL"; `decision_raid` kartını tetikleyen deterministik senaryo; her mini oyun karesi kendi oturumuyla (Hi-Lo/roulette/slot/blackjack); kare adı ↔ başlık ↔ sekme assert'i; `tools/qa/visual_id_scan.py` (VP7-48) ve `E6>2000`/`white>244`/`#FFF` auto-FAIL betiği.
- **Kabul:** Sonraki turda 36/36 kare, eksiksiz, `19` dahil; `08c` ≠ `14`.

---

## 3. P2 — Güzelleştirme / piyasa dersleri (7 madde)

### VP8-34 — `[MR-06]` Kazanç anı: uçan `+$X`, altın parçacık, ses · **P2** · `[FIX-6]` + `[YENİ-1]`
- **Kanıt:** `13` `RESULT: LOST · PAYOUT $0 · NET -$25` düz satır; `03_street_hand` kazançta parıltı/uçan etiket yok; host boş olduğu için masa üstü beat hiç yok.
- **Çözüm:** Host + sokak masasında kazançta çuha üzerine `+$30` 36 px altın yükselen etiket (0,8 sn, +40 px, fade), 12 altın çubuk `CoinBurst`, `CashText` pulse, ses `coin`+`win`; kayıpta kırmızı `-$30` (sarsıntısız). İki ara kare kanıtı.
- **Kabul:** Kazanç karesinde en az 1 uçan etiket + parçacık görünür.

### VP8-35 — `[MR-04 + MR-07]` HUD Cash/Rep rulmanı + rapor `NET PROFIT` 0→değer · **P2** · `[YENİ-1]`
- **Kanıt:** Tüm HUD'larda para/rep değerleri statik; `06/12` `-$86` / `+$363` sabit; ara değer/pop karesi yok. `NumericPop`/`UiPopTween` kodda var (RP-5).
- **Çözüm:** Cash/Reputation değişince 0,3 sn sayaç yuvarlama + kapsül `1→1,06→1`; rapor açılışında NET sayısı 0,4 sn 0→değer + kart nabzı; 0,15 sn'de ara kare yakala.
- **Kabul:** İki ardışık karede ara değer veya pop ölçeği ölçülür.

### VP8-36 — `[MR-13]` Diegetic `+$120 tonight` chip'i · **P2** · `[FIX-7]`
- **Kanıt:** Gece karelerinde (06/10/25/26) masa/makine üstünde günlük kazanç etiketi yok.
- **Çözüm:** Her oynanabilir masa/makine üstüne 64×26 krem kapsül `+$120 tonight` 16 px; kazanç anında yeşil `#4AB16C` flash; HUD yerine nesnede yaşa.
- **Kabul:** Tier1 gecede ≥2 eşya üstünde chip.

### VP8-37 — `[MR-10 + MR-12]` Altın `PLAY …` balonu + operatör tepki karesi · **P2** · `[YENİ-2]`
- **Kanıt:** Sokakta hover'da lacivert tooltip var, altın `PLAY HI-LO` balonu yok; operatörler sabit (tepki karesi yok).
- **Çözüm:** Hover/seçimde prop üstünde altın `#FFEBC4` balon `PLAY HI-LO` 24 px Bold + aşağı ok; kazanınca operatörde 2 karelik kafa eğme/göz kırpma (0,35 sn); her masada 1 operatör + 2 oyuncu chibi.
- **Kabul:** Hover karesinde altın balon; tepki karesi 2 frame farkı.

### VP8-38 — `[MR-03]` Steam kapsül seti + 231 px logo testi · **P2** · `[YENİ-4]`
- **Kanıt:** Repo/karelerde kapsül yok; ana menü logo Limelight ince altın; 231 px testi yapılmamış.
- **Çözüm:** `Assets/_Project/Art/Store/` altına `capsule_header_460x215.png`, `capsule_small_231x87.png`, `capsule_library_600x900.png`; gece sokağı + kalın altın logo + Necmi/chibi; 231 px'te logo okunur; `capsule_small` 1:1 kırpımı README'de.
- **Kabul:** 3 dosya + 231 px okunurluk örneği.

### VP8-39 — `[MR-09]` Tier geçişi ışık nabzı kare kanıtı · **P2** · `[FIX-7]`
- **Kanıt:** Tier1→Tier2→Tier3 geçiş karesi yok; `25/26` geçiş anı değil, sabit gece.
- **Çözüm:** Tier yükselince `Global Light2D` rengi 1,2 sn eski→yeni ton lerp + 0,4 sn altın flaş; `25`/`26` için geçişin yarı anında birer kare (`*_gecis.png`).
- **Kabul:** Geçiş karesinde eski/yeni ton arası ölçülebilir fark.

### VP8-40 — `ui_newspaper_template.png` eski opak asset'in repodan temizliği + P7 `_a` sözleşmesi · **P2** · `[ART-P7]`
- **Kanıt:** `Assets/_Project/Art/Generated/ui_newspaper_template.png` 1152×1536 RGB, cornerA=255, %0 şeffaf, 1,22 MB + `.meta`; `SceneBuilder.Modals.cs:1736-1741` yorumu "eski opak şablon bilerek zincire alınmaz" diyor ama dosya hâlâ `Art/Generated`'ta ve `NewspaperPanel` eski adı kontrol ediyor.
- **Çözüm:** P7 `ui_newspaper_template_a` (RGBA, cornerA=0, boş masthead + sütun çizgileri, 1152×1536) teslim edilene kadar eski dosyayı `Art/Deprecated/` altına taşı veya `.meta` Import ayarını `alphaIsTransparency` ile belgele; `_a` gelince `NewspaperPanel`'de eski ad kontrolünü kaldır; `MakeDisplayText` TMP underlay/shadow'ını kapat (VP8-14).
- **Kabul:** `ui_newspaper_template.png` build zincirinde yok; `_a` yüklü ve çift baskı 0.

---

## 4. Düzeltme sırası (öneri)

1. **[FIX-6]:** VP8-01 (dört boş host), VP8-17 (Higher kontrast), VP8-15 (chip_stack_10 P8 ile), VP8-27/21 (sokak masaları), VP8-02 host kısmı.
2. **[FIX-7]:** VP8-03 (PLAN paneli gece kapan + E6/beyaz), VP8-04 (ışık), VP8-05 (toast), VP8-06 (öğretici kartı), VP8-07 (PLAN başlık/tipografi), VP8-18 (kalabalık), VP8-09/10 (gardırop/personel), VP8-32 (eşyalar).
3. **[FIX-8]:** VP8-08 (değer kesiği), VP8-11 (kayıt renkleri), VP8-12 (Continue/09), VP8-24 (ayarlar), VP8-20 (karakter).
4. **[YENİ-1]:** VP8-13 (12 sızıntı), VP8-16 (24 çift bilgi), VP8-19/22/23 (rapor/harita/ranking).
5. **[ART-P7/P8] + [YENİ-3]:** VP8-14/40 gazete, VP8-28/29/30/31 sanat, VP8-25 cutscene.
6. **[YENİ-5]:** VP8-33 oto hijyen; **[P2]:** VP8-34…39 juice/piyasa.

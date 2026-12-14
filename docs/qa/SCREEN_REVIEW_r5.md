# House Edge — r5 Ekran İncelemesi (SCREEN_REVIEW_r5)

> Tarih: 15 Aralık 2026 · İncelenen kareler: `references/out/onizleme/r5/*.png` (25 ad, 1920×1080; kaynak QA tur 5, main @ `0294c41` civarı — P6/P3f/P4f/P5f merge'lerinden **önce**).
> Yöntem: 25 karenin tamamı `read` ile tek tek açıldı; 12 referans + stil sayfası açıldı; ölçümler Pillow/numpy/scipy ile alındı (modal sınır kutuları, zemin doluluğu, `#E6E6E6` kart bileşenleri, metin sınır kutuları, kontrast, kare metrikleri, md5). Kod yerleşimleri `SceneBuilder.*.cs`, `TutorialController.cs`, `CityMapPanel.cs`, `HudController.cs`, `UiTheme.cs`'ten okundu.
> Kısıt: Unity açılmadı, oyun çalıştırılmadı, gerçek fare/klavye kullanılmadı.
> İlgili: `docs/qa/VISUAL_GATE.md` (kabul kapısı), `docs/qa/ART_SUITABILITY_AUDIT.md` (görsel uygunluk), `docs/qa/VISUAL_PUNCHLIST.md` (VP listesi).

---

## 0. Yönetici özeti

- **Kapı sonucu: 0 / 25 ekran GEÇTİ.** Puan ortalaması 1,24 (en yüksek 2: `02_character`, `02b_character_randomize`, `05_street_minitable_hilo`).
- **En rezil 10 görsel sorun:**
  1. **Sokakta opak `#E6E6E6` placeholder kartları + `STR-001…004/012` plakaları** (`03_tutorial`, `04_street_scene`, `07_hud_goal`; ekranın %6,94'ü; en büyük kart 305×284 px) — r5 sonrası P6 merge'i dosyaları değiştirdi, **yeni kareyle doğrulanmadı**.
  2. **Tutorial balonu ipucu metni "Skip tutorial" butonunun altında kalıyor** (`03_tutorial` x 211–626, y 994–1022 ↔ buton x 494–644, y 988–1032 → **132×28 px** çakışma; 7 ekranda tekrar ediyor).
  3. **Tutorial balonu modal/sonuç metnini ve olay ikonunu kesiyor:** `08_minigame`/`13_roulette` "Result: …" satırı, `11_event`/`06b` "Mess…" etiketi, `05b` "SPACE" etiketi balonun altında.
  4. **Mekân ekranı kocaman boş yakın plan resim:** `bgd_tier1_room_ruined` tam ekran; tek Hi-Lo masası ≈150×105 px (ekranın ~%2'si), 1–3 minik chibi, `rom_*` karolardan oda yok (`06_venue_night`, `09_venue_plan`, `10`, `11`).
  5. **Şehir haritası pin etiketleri birbirinin üstüne biniyor ve kesiliyor:** "Rival: Velvet Clu" ↔ "Rival: Golden Palace" ↔ "Rival: Harb…" ↔ "Harbor · Coffeeh…" (x≈508–1042, y≈425–500); "Old Depot · $6,000 (lo…" kesik.
  6. **Hedef paneli metinleri taşıyor/kesiliyor:** `08_citymap` paneli 340 px, "City map open — Open city map" ve "First venue: $1,500 + table ($1,5…" kesik; `06_street_report`/mini masa modalları hedef satırlarını kesiyor.
  7. **Rapor modalları neredeyse boş koyu kutu:** mekân raporu 960×880 panelde zemin doluluğu **%92,7**, sokak raporu **%88,8**; tek sütun 5–16 satır; ham ID `Milestones: first_venue, first_renovation, first_staff`.
  8. **Mini oyun modalları metin + minicik kart:** Hi-Lo %84,7, blackjack %83,4, rulet %81,9 boş; `14_blackjack` "Dealer: 21" iki kez yazılmış ve 50×70 px kart sprite'larının üstüne binmiş; rulet çarkı 128 px kod çizimi, kart arkası soluk mavi placeholder.
  9. **Sokakta/masada placeholder fişler ve kupalar:** `$10/$25/$50` butonlarında `STR-008` plakaları; `05d_shell` üç gri trapez kupa `STR-003b` plakalı `#E6E6E6` kartlarda (`chip_stack_10_a` bugün de hâlâ placeholder; `itm_shell_cup_a` P6'da geldi ama stili bozuk — audit P8-05).
  10. **Ana menü ve 4 ekran düz koyu kutu:** `01_mainmenu` ekranın %93,7'si tek renk `#14141C` (L=4,7); kodda var olan `bg_menu_main` ve `logo_house_edge` karede yok; `09_continue` bu karenin byte-özdeş kopyası.

- **Kare metrikleri (referans ortalaması: L 86, sat 0,36, düzlük ~%51, kenar ~0,032):**

| Ekran | L | sat | ilk-3 renk % | kenar yoğ. | Ekran | L | sat | ilk-3 renk % | kenar yoğ. |
|---|---:|---:|---:|---:|---|---:|---:|---:|---:|
| 01_mainmenu | 4,7 | 0,367 | 99,4 | 0,0097 | 08_citymap | 12,9 | 0,390 | 62,5 | 0,0637 |
| 02_character | 5,2 | 0,422 | 93,8 | 0,0170 | 08b_citymap_relocate | 10,4 | 0,370 | 71,7 | 0,0499 |
| 02b_randomize | 5,1 | 0,422 | 93,5 | 0,0189 | 08_minigame | 12,7 | 0,382 | 61,8 | 0,0556 |
| 02c_attributes | 4,3 | 0,422 | 97,8 | 0,0220 | 09_continue | 4,7 | 0,367 | 99,4 | 0,0097 |
| 03_street_hand | 12,5 | 0,386 | 67,5 | 0,0549 | 09_venue_plan | 36,6 | 0,359 | 35,0 | 0,0795 |
| 03_tutorial | 33,4 | 0,312 | 36,2 | 0,1132 | 10_venue_night_crowd | 36,8 | 0,358 | 35,1 | 0,0819 |
| 04_street_scene | 33,4 | 0,313 | 34,1 | 0,1135 | 11_event | 36,8 | 0,358 | 35,1 | 0,0819 |
| 05_minitable_hilo | 10,3 | 0,393 | 73,3 | 0,0486 | 12_report | 12,7 | 0,379 | 59,8 | 0,0550 |
| 05b_cheat_bar | 12,7 | 0,383 | 69,6 | 0,0544 | 13_minigame_roulette | 13,1 | 0,383 | 60,6 | 0,0591 |
| 05c_craps | 9,5 | 0,397 | 69,8 | 0,0474 | 14_minigame_blackjack | 13,5 | 0,381 | 61,2 | 0,0577 |
| 05d_shell | 11,1 | 0,382 | 70,8 | 0,0464 | 06_street_report | 6,1 | 0,422 | 75,7 | 0,0396 |
| 06_venue_night | 36,8 | 0,358 | 35,1 | 0,0815 | 06b_instant_event | 36,8 | 0,358 | 35,1 | 0,0819 |
| 07_hud_goal | 33,4 | 0,313 | 34,1 | 0,1135 | | | | | |

- **Byte-özdeş kopyalar (md5):** `01_mainmenu = 09_continue`, `04_street_scene = 07_hud_goal`, `06b_instant_event = 11_event`.
- **Modal zemin doluluğu (panel rengi `#161622`):** `06_street_report` 960×880 @(480,100) → **%88,8**; `12_report` 960×880 @(480,100) → **%92,7**; `08_minigame` 1161×800 @(380,140) → **%84,7**; `13_roulette` → **%81,9**; `14_blackjack` → **%83,4**.
- **Kontrast ölçümleri:** krem metin `#F2EBD1` / açık ten swatch `#F2C9A0` = **1,29:1**; / orta ten `#CF9A5F` = **2,08:1**; / koyu ten `#8D5A33` = 4,83:1; ipucu `#B8B8C7` / balon `#120F1A` = 9,67:1; krem metin / modal `#161622` = 15,0:1; krem metin / kahve buton `#523D1A` = 8,61:1.

---

## 1. Ekran ekran inceleme (25 ekran)

> Her ekran için: eşleşen referans, puan (1–5), kapı sonucu. Bulgular `VR-xx` kimliğiyle; ciddiyet: **4 kritik**, **3 yüksek**, **2 orta**, **1 düşük**. Sahip: `RP-1` (mekân/oda/kamera/sokak yerleşimi), `RP-2` (UI teması/HUD/menü/rapor/tutorial), `RP-3` (build + mini oyun yüzeyleri), `RP-4` (şehir haritası), `RP-5` (atmosfer/kalabalık/juice), `P6-sonrası düzeltildi` (dosya P6 merge'iyle değişti, yeni kare bekliyor), `P7/P8 görseli bekliyor`, `YIP-n` (yeni iş paketi — punchlist'te).

### 1. `01_mainmenu.png` — Referans: R-11 (`44.jpeg`), R-01 · Puan **1** · **KALDI**
Kare: düz `#14141C` zemin (ekranın %93,7'si), ortada krem Limelight "HOUSE EDGE" (≈660–1260, 195–275), altında gri tek satır uyarı, 4 kahve buton (`#543C1C`, 420×63 @ x750, y548/632/716/800). İllüstrasyon, logo sprite'ı, krem/altın buton, HUD yok.
- **VR-01 (4) — Ana menü düz koyu kutu; `bg_menu_main` + logo karede yok.** Kanıt: L=4,7; `#14141C` %93,7; ilk-3 renk %99,4; `bg_menu_main.png` (L=ikili sahne, 1920×1080) ve `logo_house_edge.png` repoda var, `UiTheme.MenuBackgroundKey = "bg_menu_main"`, ancak `Assets/_Project/Scenes/MainMenu.unity` içinde `bg_menu_main` guid'i (`f2a88aad…`) yok; ekrandaki başlık sprite değil TMP Limelight. Kök neden: RP-2 sahne bağlama eksik / Rebuild sonrası sprite referansı yazılmamış. Sahip: **RP-2** (doğrulama YIP-3).
- **VR-02 (2) — "Continue" pasif durumu diğerleriyle birebir aynı.** Kanıt: 4 buton aynı renk/boyut; `07_hud_goal`'daki gibi aktif/pasif ayrımı yok. Kök neden: RP-2 tema. Sahip: **RP-2**.

### 2. `02_character.png` — Referans: R-11 · Puan **2** · **KALDI**
Kare: 1120×840 koyu panel @(400,120); başlık "CREATE YOUR CHARACTER" (Limelight); adım metni **iki kez**; satırlar Hair/Face/Skin tone/Starter outfit + 44×44 kahve ok butonları; sağda 500×330 `#242434` önizleme kutusu içinde ~200 px boyunda chibi (beyaz tişört, mavi kot); altta 4 kahve buton (Back/Cancel/Randomize/Next, y 890–950); panelin alt ~250 px'i boş.
- **VR-03 (3) — Adım göstergesi iki kez yazılıyor.** Kanıt: "Step 2 of 5 — Appearance" (y≈205–230) ve hemen altında `[x][>][ ][ ][ ] Step 2 of 5 — Appearance` (y≈235–258). Kök neden: başlık metni + `StepIndicatorText` aynı bilgiyi basıyor (`CharacterCreationPanel.cs` / `SceneBuilder.Modals.cs`). Sahip: **YIP-2** (yeni iş paketi; BUG-R5-04 devamı).
- **VR-04 (3) — Ten tonu swatch etiketleri kırpık ve aktif swatch okunmuyor.** Kanıt: "Lig…" @(818–860, 482–505), "Me…" @(890–922, 482–505), "Dark" tam; aktif açık ton `#F2C9A0` üstünde krem metin → **1,29:1**; orta ton 2,08:1. Kök neden: swatch genişliği 52 px, krem metin tüm tonlarda (contrast hesabı: `ART_DIRECTION_REVIEW` §4.5 benzeri). Sahip: **YIP-2** (BUG-R5-05 devamı).
- **VR-05 (3) — `Unnamed "?"` test/placeholder adı ekranda.** Kanıt: x≈658–760, y≈268–290. Kök neden: isim alanı boş/veri sızıntısı (sürücü testi). Sahip: **YIP-2**.
- **VR-06 (3) — R-11 üç sütunlu "podyum + APPEARANCE kartı + ATTRIBUTES kartı" düzeni yok; panelin alt yarısı boş.** Kanıt: panel 1120×840 (ekranın %34'ü) ama içerik y 205–628 arası (üst %60); y 630–880 arası tamamen boş `#161622`; önizleme zemini düz kutu; butonlar düz kahve. Kök neden: RP-2 karakter ekranı kompozisyonu. Sahip: **RP-2**.

### 3. `02b_character_randomize.png` — Referans: R-11 · Puan **2** · **KALDI**
Randomize sonrası kız chibi (at kuyruğu, kiremit tişört, kot) düzgün önizleniyor; düzen VR-03…VR-06 ile aynı.
- **VR-07 (3) — Aktif "Dark" swatch'ında etiket beyaza dönüp kırpılıyor ("Da…").** Kanıt: swatch #3 (x≈898–942, y 470–515) açık krem zemin + koyu metin yerine açık metin; "Dark" yalnız ilk iki harf görünür. Kök neden: seçili swatch'ta metin rengi ters çevriliyor ama genişlik 52 px. Sahip: **YIP-2**.

### 4. `02c_character_attributes.png` — Referans: R-11 · Puan **1** · **KALDI**
Adım 4/5 Attributes: 3 özellik satırı (Charisma 3, StreetSmarts 1, Cool 1) + −/+ kahve kareler; "Unspent points: 0" (y≈620); alt yarı (y 640–880) boş.
- **VR-08 (3) — Test adı "Smoke Tester "Smoke"" başlık altında görünüyor.** Kanıt: x≈470–860, y≈272–294. Kök neden: QA sürücüsü verisi ekrana basılıyor. Sahip: **YIP-2**.
- **VR-09 (3) — Alt yarı tamamen ölü alan; R-11'deki ATTRIBUTES kartı/bar/`START GAME` altın butonu yok.** Kanıt: içerik y 340–630; panel 1120×840'ın y 640–880'i boş; düğmeler düz kahve; toplam 4 buton aynı genişlik. Kök neden: RP-2. Sahip: **RP-2** (boşluk), **YIP-2** (adım başlığı).

### 5. `03_street_hand.png` — Referans: R-13 (`44 (2)`) · Puan **1** · **KALDI**
Sokak karesi (dim) üzerinde Hi-Lo mini masa modalı 1160×800 @(380,140); solda 6♠ kartı 120×160 (x 683–797, y 313–447), sağda soluk mavi kart arkası 86×135 (x 1145–1231, y 315–450); "Bet $30", −/+ ve `$10 $25 $50` butonları (x 737–996, y 602–643), sağda iki kahve buton (Start hand / Cheat, x 1203–1503).
- **VR-10 (4) — `$10/$25/$50` butonlarında placeholder fiş sprite'ları ve `STR-008` plakaları.** Kanıt: üç buton içinde minik yazı plakaları (x≈737–813, 832–908, 920–996; y≈602–643); P6 merge'i 25/50/100'ü gerçek görselle değiştirdi, **10'luk hâlâ placeholder** (`chip_stack_10_a.png` 9 KB, opak `#E6E6E6`, `STR-008`). Kök neden: görsel (dosya) + r5 karesi eski. Sahip: **P6-sonrası düzeltildi** (25/50/100), **P7/P8 görseli bekliyor** (`chip_stack_10_a`, P8-06).
- **VR-11 (3) — Kart yüzü 64 px Kenney görseli 120×160'a büyütülmüş; "6 of spades" ters/9 gibi okunan maça pilleri; kart arkası soluk mavi placeholder.** Kanıt: kart yüzü x 683–797, y 313–447; arka x 1145–1231, y 315–450 (repoda `card_back_ai_a.png` lacivert-altın var ama karede yok). Kök neden: RP-3/RP-ART kart atlası (ART-CRD-01) gelmedi. Sahip: **P7 görseli bekliyor** (ART-CRD-01) + **RP-3** bağlama.
- **VR-12 (3) — Modal arkasındaki hedef paneli ve sokak etiketleri modal kenarında kesiliyor.** Kanıt: "First venue: $1,500 + table ($1,900" x≈16–378'de kesik (modal x=380'de başlıyor); sağda "arbut wall"/"Hi-lo case" etiketlerinin yarısı modal arkasında (x≈1540). Kök neden: modal 1160 px genişlik + arka plan HUD/etiketler gizlenmiyor; `TutorialController` balon katmanı. Sahip: **RP-2** (modal katmanı) + **RP-1** (sokak etiket boyutu).
- **VR-13 (3) — Sola yaslanmış boş soru alanı.** Kanıt: modal içi 380..1540; üst-sol bölge (x 420–1080, y 200–560) yalnız kart + etiket; sağ üst tamamen boş. Kök neden: RP-3 mini oyun yüzeyi. Sahip: **RP-3**.

### 6. `03_tutorial.png` — Referans: R-18 (`44 (7)`) · Puan **1** · **KALDI**
Sokak köşesi (`bgd_street_corner` tam kareye yakın), 6 beyaz kart, 2 operatör + Kara Necmi chibi'leri, sol altta Necmi balonu 820×224 @(24,832). **Proje sahibinin "fotoğraf üstüne yapıştırılmış gibi rezil" dediği kare.**
- **VR-14 (4) — Opak `#E6E6E6` placeholder kartları ve `STR-` plakaları (YAPIŞTIRILMIŞLIK).** Kanıt (ölçüldü): `#E6E6E6`±8 piksel ekranın **%6,94'ü**, 5 büyük bileşen + 2 operatör kartı: Barbut duvarı 305×284 @(1482,209) `STR-002`; Shell box 290×274 @(1357,564) `STR-003`; Hi-Lo kasası 256×256 @(262,514) `STR-001`; lamba 117×156 @(241,274) `STR-004`; Necmi 105×140 @(547,265) `STR-005`; operatör kartları ≈85×110 @(1690,345) `STR-012` ve @(560,655). Kartların içi düz gri, prop'lar basit vektör çizim; sahnedeki binayla hiçbir ışık/ölçek/perspektif ilişkisi yok. Kök neden: **görsel dosyalar** r5 anında placeholder'dı; `cad3934` (P6) aynı adlı PNG'leri gerçek görsellerle değiştirdi (`itm_street_*` 512–569 KB, `chr_operator_*` 272–303 KB) ve `SceneBuilder.Street.cs` 6 satır değişti. Sahip: **P6-sonrası düzeltildi (dosyalar) — yeni kareyle doğrulanacak** (YIP-6); P6 görsellerinin kendi stili için audit P8-01…05.
- **VR-15 (4) — Tutorial ipucu metni "Skip tutorial" butonunun altında kalıyor (KESİLME/ÇAKIŞMA).** Kanıt (ölçüldü): ipucu metni pikseli x **211–626**, y **994–1022**; Skip butonu x **494–644**, y **988–1032**; kesişim **132×28 px** → "Press Got it, then pick a corner" ifadesinin son ~6 harfi butonun altında. Kök neden: `TutorialController.cs` — balon (24,24,820×224), ipucu yerel (186,34,430×34) → ekranda x 210–640; Skip butonu yerel (470,24,150×44) → ekranda x 494–644; ayrıca ipucu fontu **21 px** (< 22). Sahip: **YIP-1** (yeni iş paketi — tutorial balonu).
- **VR-16 (3) — Balon sokak etiketini ve prop'ları kapatıyor.** Kanıt: balon (24,832)-(844,1056); "Hi-lo case" etiketi (y≈790–815) operatör kartı (560–640, 655–765) ve balonla birleşip kesik; sağda "Barbut wall" etiketi (x≈1524–1690, y≈487–515) operatör kartına bitişik/kesik; "Shell box" etiketi (x≈1415–1565, y≈830–855) altında kalıyor. Kök neden: `StreetSpotView` etiket genişliği + balon konumu. Sahip: **RP-1** + **YIP-1**.
- **VR-17 (3) — HUD üst şeridi 7 koyu çip (16–20 px), krem kapsül/rozet yok; hedef paneli (0,96)-(750,248) yarı saydam koyu, sahnenin üstüne biniyor.** Kanıt: çipler x 16..1908, y 4–44; ikinci satır y 44–88; "Tables" (1744–1908, 52–80). Referans R-18: krem kapsül 1032×92 ortada, LICENSED 219×92, OBJECTIVES 339×142. Kök neden: RP-2. Sahip: **RP-2**.

### 7. `04_street_scene.png` — Referans: R-18 · Puan **1** · **KALDI**
`03_tutorial` ile aynı sahne; balon "See those corners? …" metniyle; ekstra olarak Hi-Lo noktasının hover tooltip'i açık.
- **VR-18 (4) — Hover tooltip'i nokta etiketinin üstüne biniyor.** Kanıt: tooltip koyu kutusu ≈x 220–535, y ≈370–465 ("Higher or Lower / Hands here tonight: 0/4"); "High-card lamp" etiketi x 195–414, y 435–477 → **≈180×32 px** üst üste; ekranda "High-card lamp" ve "Higher or Lower" iç içe okunuyor (x 195–420, y 392–470). Kök neden: `SceneBuilder.Street.cs` TooltipPanel konumu etiketin üstüne sabitlenmiş. Sahip: **RP-1**.
- **VR-19 (4) — VR-14, VR-15, VR-16, VR-17 aynen burada da geçerli** (beyaz kartlar %5,3–6,9; ipucu "Click a street game, then set yo…" Skip butonu altında kesik; hedef paneli sahne üstünde).
- **VR-20 (3) — Operatörler prop kartlarının üstüne yapışık duruyor, gölge/çapa yok.** Kanıt: barbut operatörü (560–640, 655–765) Hi-Lo kartının sağ kenarına, kupa operatörü (1690–1775, 345–455) barbut kartının sağ altına bitişik; karakterlerin altında temas gölgesi yok. Kök neden: **RP-1** yerleşim + sprite bağlama (P6 sonrası operatör dosyaları değişti). Sahip: **RP-1** + **P6-sonrası doğrula**.

### 8. `05_street_minitable_hilo.png` — Referans: R-13 · Puan **2** · **KALDI**
Hi-Lo masa modalı; üstte başlık + "catch risk Low (~3%)"; iki kart, +/− bahis, `$10 $25 $50`, sağda Start hand/Cheat; sol altta balon "Good. Now the part where money gets brave…".
- **VR-21 (3) — Sol kart alanı boş (henüz kart yok) ve modalın üst-orta bölgesi ölü.** Kanıt: x 420–1100, y 200–560 arası yalnız "Next card" arka kartı (x 1145–1231); sol yarı boş `#161622`. Kök neden: RP-3 mini oyun yüzeyi. Sahip: **RP-3**.
- **VR-22 (4) — Balon ipucu cümlesi modalın üstünde/altında kesiliyor: "Type a bet and press Start han…" Skip butonu altında.** Kanıt: ipucu x 211–~500, y 994–1012; buton x 494–644 → kesişim; ayrıca balon (24,832)-(844,1056) modalın (380,140)-(1540,940) sol alt köşesini kapatıyor. Kök neden: `TutorialController` katman sırası + geometri. Sahip: **YIP-1**.
- **VR-23 (3) — `$10/$25/$50` butonlarında `STR-008` plakalı placeholder fişler (VR-10 ile aynı).** Sahip: **P6-sonrası düzeltildi** (25/50/100) / **P8** (10'luk).

### 9. `05b_cheat_bar.png` — Referans: R-13 · Puan **1** · **KALDI**
Cheat tetiklendikten sonra: 6♠ + Next card, altta zamanlama çubuğu (x 413–1506, y 780–825) yeşil/altın bölgeler, marker; "SPACE" etiketi çubuğun altında.
- **VR-24 (3) — "SPACE" etiketi tutorial balonunun altında kalıyor.** Kanıt: "SPACE" y≈840–870, x≈920–990; balon y 832–1056, x 24–844 → etiketin sol yarısı balonla kesişiyor (ekranda yalnız sağ kısmı görünür). Kök neden: `StreetMiniTableView` / overlays; tutorial overlay `sortingOrder` en üstte. Sahip: **YIP-1** + **YIP-4**.
- **VR-25 (3) — Zamanlama çubuğu modalın en altına sıkışmış (y 780–825), hedef bölge ~70 px sağa itilmiş; "SPACE" kısayolu 20 px gri.** Kanıt: bar x 413–1506; yeşil-iyi bölge x 1288–1352, altın x 1352–1418; balon ipucu yine "Start a hand, press Cheat, then … zone." Skip altında kesik. Kök neden: RP-3 + YIP-1. Sahip: **RP-3** / **YIP-1**.

### 10. `05c_craps.png` — Referans: R-13/R-12 · Puan **1** · **KALDI**
Barbut masası: "Pick under or over 7, then roll."; iki büyük kahve buton (Under 7 / Over 7, x 625–948, 973–1293, y 473–527); altta bahis satırı ve "Roll dice" ince liste satırı (y 740–780); sağda Start hand/Cheat.
- **VR-26 (3) — "Roll dice" aksiyonu liste satırı olarak en altta kaybolmuş; Under/Over ile Start hand aynı anda aktif görünüyor (akış belirsiz).** Kanıt: Roll dice satırı (x 420–1503, y 740–780) 20 px gri metin; Under/Over y 473–527. Kök neden: `StreetPlayPanel.RefreshCrapsTable` aksiyon listesi + RP-3. Sahip: **RP-3** + **YIP-4**.
- **VR-27 (3) — Zar/kart görseli yok; masa yüzeyi boş metin ("Pick under or over 7").** Kanıt: modal merkezi y 290–470 boş; R-12/R-13'teki gibi masa/zar illüstrasyonu yok. Kök neden: RP-3 yüzeyi. Sahip: **RP-3**.
- **VR-28 (3) — Balon "Press End night when you're do…" Skip butonu altında kesik; hedef paneli modal kenarında kesik (VR-12).** Kanıt: ipucu x 211–~500, y 996–1014 ↔ Skip x 494–644. Sahip: **YIP-1**.

### 11. `05d_shell.png` — Referans: R-13/R-18 · Puan **1** · **KALDI**
Üç kupa oyunu: üç gri trapez kupa, her biri kendi `#E6E6E6` kartının içinde; altta `STR-003b` plakaları; alt satırda bahis, sağda Start hand/Cheat.
- **VR-29 (4) — Üç kupa placeholder kartı: gri trapez + `STR-003b` plakası (YAPIŞTIRILMIŞLIK).** Kanıt: kartlar ≈150×150 @(603,297), (880,297), (1165,297); plaka y≈438–452; kart zemini `#E6E6E6`; kupalar birbirinin kopyası ve gölgesiz. Kök neden: r5'te `itm_shell_cup_a.png` placeholder'dı; P6 gerçek dosyayı getirdi (115 KB, şeffaf) **ama** gerçek dosya da parlak boya kovası gibi (audit #31, P8-05). Sahip: **P6-sonrası düzeltildi (dosya değişti) — yeni kare + P8-05 revizyonu**.
- **VR-30 (3) — Balon yine ipucunu kesiyor; modal alt yarısı boş.** Kanıt: "Press End night when you're do…" Skip altında; y 460–560 arası boş. Sahip: **YIP-1** + **RP-3**.

### 12. `06_street_report.png` — Referans: R-09 (`43 (8)`) · Puan **1** · **KALDI**
960×880 koyu modal @(480,100); sol üstte 5 satır: Hands played 6 / Won $42 / Net +$12 / Cash $212 / Map unlocks… (x 516–890, y 190–322); sağ altta Continue (x 1046–1406, y 900–956).
- **VR-31 (4) — Rapor modali %88,8 boş koyu panel; R-09'daki üç sütun, net kâr kartı, metrikler, grafik, altın buton yok.** Kanıt: panel (480,100)-(1440,980), zemin rengi doluluğu **%88,8**; içerik 5 satır ≈%8; sağ %55 ve alt %65 boş. Kök neden: RP-2 rapor düzeni. Sahip: **RP-2**.
- **VR-32 (3) — Modal arkasından eski içerik sızıyor/kesiliyor: kırmızı "Result" kelimesi panelin solundan taşmış (x≈410, y≈565) ve hedef paneli "First venue: $1,500 + table ($1,900" x=480'de kesik; altta "Keep playing the street corner… cash reaches $500." ipucu Skip altında kesik.** Kanıt: kırmızı `Result` (x 408–475, y 555–578); hedef paneli (0,96)-(410,248 → modal x480'de keser); ipucu x 211–500, y 994–1038 ↔ Skip x 494–644. Kök neden: modal arkası mini masa/panel gizlenmiyor + tutorial balonu. Sahip: **RP-2** (katman/rapor) + **YIP-1**.

### 13. `06_venue_night.png` — Referans: R-17 (`44 (6)`) · Puan **1** · **KALDI**
Mekân (Tier 1): `bgd_tier1_room_ruined` yakın plan tam ekran; ortada tek Hi-Lo masası (x 770–915, y 595–700) ve yanında oyuncu chibi'si; sağda PLAN paneli (x 1264–1890, y 100–985); sol altta Necmi balonu; üstte HUD; sağ altta hız çubuğu ("3x 3x … 50s").
- **VR-33 (4) — Oda dev, boş ve yakın plan; oynanış içeriği (1 masa ~150 px, 1 chibi) ekranın ~%2'sinde kayboluyor; `rom_*` karoları/çok odalı diorama yok.** Kanıt: `bgd_tier1_room_ruined` 1920×1080 tam kare; masa kutusu ≈145×105 px; oda alanının büyük kısmı boş duvar/zemin boyaması (kare düzlüğü %35); R-17'de oda ekranın %58×76'sı içinde 4 masa + 2 slot + 12 chibi. Kök neden: RP-1 (kamera ortho 5.0, bg tam ekran, `rom_*` çizilmiyor, mantıksal ızgara 6×4). Sahip: **RP-1**.
- **VR-34 (4) — Plan paneli düz kahve metin listesi; katalog kartı/görsel/sekme/altın seçili sekme/alt aksiyon çubuğu/BUILD MODE kurdelesi yok.** Kanıt: panel 626 px genişlik; 10+ satır `Hi-Lo Table — $400 (2x2)` (43 px yükseklik, 20 px metin); üstte 3 kahve buton (Clean trash / Open the night / City Map / Relocate); R-19'da krem panel + 2 sütun görselli kart + sekmeler. Kök neden: RP-3. Sahip: **RP-3**.
- **VR-35 (3) — Tutorial balonu oda alanının sol altını kapatıyor ve ipucu "Skim the night report, then pre…" Skip altında kesiliyor.** Kanıt: balon (24,832)-(844,1056) → oda görünür alanının (x<1264) %16'sı; ipucu x 211–~500 ↔ Skip 494–644. Kök neden: `TutorialController`. Sahip: **YIP-1**.
- **VR-36 (2) — Hız çubuğunda "3x" iki kez yan yana (x≈1590–1665, y 1015–1053) ve yanında "50s" sayacı (x≈1855, y 1034); HUD üst şeridi 7 koyu çip.** Kök neden: `HudController` hız durumu + RP-2. Sahip: **RP-2** + **YIP-3**.

### 14. `06b_instant_event.png` — Referans: R-15 (`44 (4)`), R-17 · Puan **1** · **KALDI**
`06_venue_night` ile aynı kare + sol üstte ikinci bir chibi (x 292–335, y 405–475). Alt solda olay ikonu/etiketi balonun altında.
- **VR-37 (3) — Anlık olay ikonu/etiketi balonun altında kalıyor; yalnız "Mess…" kelimesi görünüyor (x≈25–70, y≈955–970).** Kanıt: balon (24,832)-(844,1056) olay kartını/etiketi tamamen örtüyor; R-15'te olay pinleri sahne üstünde, EVENT LOG krem kartı sol üstte. Kök neden: `InstantEventBar` sol alt + tutorial overlay. Sahip: **RP-2** (EVENT LOG'a taşı) + **YIP-1**.
- **VR-38 (3) — Olay pinleri/uyarı işaretleri sahnede yok; 2 chibi dışında kalabalık yok (VR-33/VR-34/VR-35 burada da geçerli).** Sahip: **RP-5** + **RP-1**.

### 15. `07_hud_goal.png` — Referans: R-18 · Puan **1** · **KALDI**
`04_street_scene.png` ile **byte-özdeş** (aynı md5, aynı 1.584.563 bayt).
- **VR-39 (3) — Ekran kopya; "hedef çubuğu" adına ayrı bir durum kanıtlanmıyor.** Kanıt: md5 eşit; karede tooltip ve "See those corners?" balonu var; hedef panelindeki altın çubuk dolu görünse de bu kare 04'ün aynısı. Kök neden: QA sürücüsü aynı kareyi iki adla kaydetmiş. Sahip: **YIP-3** (ekran görüntüsü hijyeni) — kapıda otomatik KALDI.

### 16. `08_citymap.png` — Referans: R-04 (`43 (3)`) · Puan **1** · **KALDI**
Koyu panel (≈x 330–1610, y 88–900); "CITY MAP"; harita 760×472 @(383,240); üstte 3 mahalle butonu (Harbor/Market/Seaside); harita üstünde 5 pin etiketi üst üste; sağda 388×472 metin detay kartı (Harbor · Tier 1 · Back Room); altta "Buy venue" (x 1217–1484, y 640–698) ve "Back" (1320–1540, 795–855); sol altta Necmi balonu.
- **VR-40 (4) — Pin etiketleri birbirinin üstüne biniyor ve kırpılıyor.** Kanıt: "Back Room · $1,500" altın kapsül ≈(455–650, 393–438); "Harbor · Coffeeh…" ≈(540–800, 434–470) altında kalıyor; "Rival: Harb…" ≈(508–745, 460–500); "Rival: Velvet Clu" ≈(629–825, 425–467); "Rival: Golden Palace" ≈(824–1042, 425–467) → aynı 75 px yüksekliğinde 5 etiket iç içe, 3'ü kesik ("Velvet Clu", "Harbor · Coffeeh…", "Rival: Harb…"). Kök neden: `CityMapPanel` pin etiket konumları/`CityMapPins` normalize pinler birbirine yakın + etiket genişliği sabit. Sahip: **RP-4**.
- **VR-41 (3) — Hedef paneli 340 px'e sıkışmış, metinler panelden taşıp kesiliyor.** Kanıt: panel (0,96)-(340,248); "City map open — Open city map" x 16–346 (panel dışına 6 px taşıyor, kesik); "First venue: $1,500 + table ($1,5" x 16–340'da kesik. Kök neden: `SceneBuilder.Hud.cs` GoalsPanel 760 px iken CityMap sahnesinde 340 px'e daraltılmış; metin kısaltma/sarma yok. Sahip: **RP-2**.
- **VR-42 (4) — Harita 760×472'ye sıkıştırılmış (ekranın %17'si), koyu paneller ekranın %62'sini dolduruyor; R-04'teki tam ekran diorama, CITY LEADERBOARD, CITY MILESTONES, altın RETURN TO CASINO yok.** Kanıt: harita (383,240)-(1143,712); R-04'te diorama 1024×576'da ≈685×485 (%58 ekran); burada %17,3; detay kartı düz metin listesi (x 1160–1543, y 240–712); panelin sağ/alt büyük kısmı boş. Kök neden: RP-4. Sahip: **RP-4**.
- **VR-43 (3) — Tutorial balonu ipucunu kesiyor ("Select a for-sale venue, check… press Buy." Skip altında) ve sol altı kapatıyor.** Kanıt: ipucu x 211–~500, y 996–1038 ↔ Skip 494–644. Sahip: **YIP-1**.

### 17. `08b_citymap_relocate.png` — Referans: R-04 · Puan **1** · **KALDI**
İkinci şehir haritası durumu (Night 9, $1,077): "Your venue" yeşil kapsül, "Tier 3 · $15,000 (locked)", "Old Depot · $6,000 (lo…" (x≈676–898, y≈495–533) kesik; sağda Market · Tier 2 · Old Depot detayı + kırmızı "Need $6,000 — your venue sale is included." + kilitli "Locked" butonu; geri kalan tüm düzen 08_citymap ile aynı.
- **VR-44 (3) — VR-40/VR-41/VR-42/VR-43 burada da geçerli; ek olarak "Old Depot · $6,000 (lo…" etiketi "(lo…" olarak kesik ve "Rival: Golden Palace" yine diğer etiketlerin üstünde.** Kanıt: "Old Depot · $6,000 (lo…" x 676–898, y 495–533; "Your venue" (455–613, 390–438) ↔ "Old Depot" (676–898, 495–533) ↔ "Rival:" satırları (508–1042, 425–500). Kök neden: RP-4 pin etiket kısaltma/çakışma çözümü. Sahip: **RP-4**.

### 18. `08_minigame.png` — Referans: R-13 (`44 (2)`) · Puan **1** · **KALDI**
Mekân mini oyun hostu: 1161×800 koyu modal @(380,140); üstte 4 sekme (Hi-Lo seçili olmasına rağmen hepsi aynı kahve); "Bet 25" + −/+ + renkli çip butonları ($10 yeşil, $25 mavi, $50 kırmızı, $100 koyu, $500 altın); sol altta 60×110 7♦ kartı (x 442–503, y 639–750); "HiLo · bet $25 / Card: 7♦ · multiplier x2,42"; "Multiplier x2,42" ortada; sağ altta Leave table.
- **VR-45 (4) — Modalın %84,7'si boş; oyun yüzeyi metin + minicik kart.** Kanıt: panel zemin doluluğu **%84,7**; kart 61×111 px (hedef 180×252); "Multiplier x2,42" yalnız 24 px metin; R-13'te büyük kart + HIGHER/LOWER + POT + CASH OUT + önceki kartlar şeridi. Kök neden: RP-3. Sahip: **RP-3**.
- **VR-46 (4) — Sonuç satırı tutorial balonunun altında kalıyor.** Kanıt: yeşil "Result: You get payout $50, net +$25" satırı ≈y 885–900, x 420–740; balon (24,832)-(844,1056) bu satırı örtüyor; ekranda yalnız üst yarısı "Result: …" silik görünüyor. Kök neden: overlay sırası (`TutorialController.OverlaySortingOrder` en üstte) + sonuç metni konumu (modal sol alt). Sahip: **YIP-1** + **YIP-4**.
- **VR-47 (3) — Sekmelerin hepsi aynı kahve (seçili Hi-Lo ayırt edilmiyor); `$10…$500` çip butonları düz renkli kareler, çip sprite'ı değil; "Bet 25" kutusu düz koyu.** Kanıt: sekmeler x 425–1203, y 272–320 (hepsi `#523D1A`/benzeri); çipler x 769–1089, y 400–450. Kök neden: RP-3. Sahip: **RP-3**.

### 19. `09_continue.png` — Referans: R-11/R-01 · Puan **1** · **KALDI**
`01_mainmenu.png` ile **byte-özdeş** (md5 aynı, 81.160 bayt).
- **VR-48 (3) — "Continue" ekranı ana menünün kopyası; ayrı kare yok.** Kanıt: md5 eşit; VR-01/VR-02 aynen geçerli. Kök neden: QA sürücüsü. Sahip: **YIP-3** (ekran görüntüsü hijyeni) + **RP-2** (menü).

### 20. `09_venue_plan.png` — Referans: R-19 (`44 (8)`) · Puan **1** · **KALDI**
`06_venue_night`/`10_venue_night_crowd` ile aynı oda; Plan paneli "Plan — prepare the venue, then open the night."; tek Hi-Lo masası odada, chibi yok; sol altta balon "Now we play landlord… Press Open the night in the Pla…" (Skip altında kesik).
- **VR-49 (3) — RP-1/RP-3 bulguları burada da geçerli (VR-33, VR-34, VR-35); ek olarak hiçbir karakter/plan önizlemesi yok, oda tamamen boş görünüyor.** Kanıt: masa (770–915, 595–700) dışında x<1264 oda alanı boş; R-19'da ızgara + hayalet + "+$3,500" etiketi + 10+ chibi. Sahip: **RP-1** + **RP-3**.

### 21. `10_venue_night_crowd.png` — Referans: R-17/R-15 · Puan **1** · **KALDI**
Gece açık, "The night is running. (Open)"; odada yalnız 2 chibi görünüyor: solda duvar dibinde bir karakter (x 455–510, y 480–565), masada oyuncu avatarı (x 835–870, y 545–595); Hi-Lo masası (770–915, 595–700); balon "Skim the night report, then pre…" kesik.
- **VR-50 (3) — Kalabalık yok denecek kadar az: 4 müşteri servis edildiği rapor edilmişken karede 2 chibi var, masada oturan müşteri/krupiye yok, zemin ~%65 boş.** Kanıt: chibi kutuları ≈(455,480)-(510,565) ve (835,545)-(870,595); 1080p chibi hedefi 82–110 px; R-17'de 12 chibi. Kök neden: `VenueCrowdPlanner` kapasite eşya slotlarından türüyor (1 masa → az müşteri) + zamanlama; RP-1/RP-5. Sahip: **RP-1** + **RP-5** (doğrulama gerekli).
- **VR-51 (3) — Balon oda alanının sol altını kapatıyor ve ipucu kesik ("…then pre…").** Kanıt: balon (24,832)-(844,1056). Sahip: **YIP-1**.

### 22. `11_event.png` — Referans: R-15 · Puan **1** · **KALDI**
`06b_instant_event.png` ile **byte-özdeş** (md5 aynı, 1.686.462 bayt).
- **VR-52 (3) — Olay ekranı kopya; tıklanmış olay / olay ikonu durumu kanıtlanmıyor; olay etiketi balon altında "Mess…" olarak kesik.** Kanıt: md5 eşit; (25–70, 955–970) "Mess…" sliver; VR-37/VR-38 burada da geçerli. Sahip: **YIP-3** + **YIP-1** + **RP-2**.

### 23. `12_report.png` — Referans: R-09 · Puan **1** · **KALDI**
Gece 8 mekân raporu: 960×880 koyu modal @(480,100); tek sütun 16 satır (x 516–900, y 185–612): Customers served 4, Total bets $2,148, … Net profit +$37, … Cash on hand $1,077, "Milestones: first_venue, first_renovation, first_staff"; sağ altta Continue (1046–1406, 900–956).
- **VR-53 (4) — Rapor modalinin %92,7'si boş koyu zemin; R-09 kompozisyonu (üç sütun, yeşil NET PROFIT kartı, metrikler, 7 gece grafiği, LOAN REMINDER, altın NEXT NIGHT) yok.** Kanıt: panel (480,100)-(1441,980), zemin rengi doluluğu **%92,7**; içerik sağ %58 ve alt %35'te yok. Kök neden: RP-2. Sahip: **RP-2**.
- **VR-54 (3) — Ham milestone ID'leri ekranda: "Milestones: first_venue, first_renovation, first_staff" (x 516–968, y 596–618).** Kanıt: satır metni birebir; kullanıcıya dönük isim değil. Kök neden: `NightReportPanel`/H-21. Sahip: **RP-2**.
- **VR-55 (2) — Modal arkasındaki Plan paneli sağda x=1440'ta kesiliyor ("…pare the venue, then open the night.", "sh", "…Comfort 0…" yarım kelimeler); Continue butonu modalın sağ altına yaslanmış.** Kanıt: x 1440–1460 arası kesik metinler; buton x 1046–1406, y 900–956. Sahip: **RP-2**.

### 24. `13_minigame_roulette.png` — Referans: R-21 (`45.jpeg`) · Puan **1** · **KALDI**
Rulet hostu: aynı 1161×800 modal; "Roulette bet (red, black, even, odd, 17…)" üstünde düz koyu input kutusu (x 729–1063, y 514–553) içinde "red"; sol altta soluk mavi kart arkası 66×122 (x 442–508, y 642–764); yanında 128×128 kahve kare içinde kodla çizilmiş rulet çarkı (x 584–712, y 642–770): kırmızı/siyah çizgiler, yeşil 0, sarı işaretçi, ortada "14"; "Pocket 14 (red) · Bet: red"; sağ altta Leave table.
- **VR-56 (4) — Rulet çarkı 128 px kod çizimi; R-21'deki büyük ahşap çark + yeşil çuha bahis ızgarası + son sayılar şeridi + çip rayı yok.** Kanıt: çark (584,642)-(712,770); modal zemin doluluğu **%81,9**; P6 `roulette_mini_wheel_a.png` 1024×1024 gerçek çark repoda var ama bağlı değil; P7 `ui_roulette_wheel_ai_a`/`ui_roulette_felt_a` bekleniyor. Kök neden: RP-3 + görsel eksik. Sahip: **RP-3** + **P7 görseli bekliyor** (ART-MG-01/02) — P6 çarkı için audit #35/P8-22.
- **VR-57 (3) — "red" bahsi düz koyu input kutusunda; sol taraftaki soluk mavi kart arkası (66×122) bu oyunda anlamsız ve placeholder gibi.** Kanıt: input (729–1063, 514–553); kart arkası (442–508, 642–764). Sahip: **RP-3**.
- **VR-58 (3) — Sonuç satırı tutorial balonunun altında: yeşil "Result: Won, payout $50, net +$25" y≈885–900, x≈420–720; balon (24,832)-(844,1056) örtüyor; ipucu "Skim the night report, then pre…" Skip altında; sağ altta "Held · 40s".** Kök neden: overlay + RP-3. Sahip: **YIP-1** + **YIP-4** + **RP-3**.

### 25. `14_minigame_blackjack.png` — Referans: R-13/R-12 · Puan **1** · **KALDI**
Blackjack hostu: aynı modal; solda soluk mavi kart arkası 66×122 (x 442–508, y 642–764); ortada metin "Blackjack · bet $25 / You: 6♥ 10♠ (16) / Dealer: A♣ 10♠ (21) / Dealer: 21 / You: 16" (x 580–930, y 562–700) ve minik kart sprite'ları: krupiye kartları ≈43×68 @(578–622, 655–730) ve (633–678, 663–730); oyuncu kartları ≈43×68 @(580–622, 755–815) ve (633–678, 760–815).
- **VR-59 (4) — "Dealer: 21" ve "You: 16" etiketleri iki kez yazılmış ve kart sprite'larının üstüne biniyor.** Kanıt: metin satırları "Dealer: 21" (y≈632–662) ve "You: 16" (y≈688–700); kart sprite'ları (578–678, 655–730) → **≈50×40 px** çakışma; ekranda "Dealer: 2̶1̶" kartların arkasında/üstünde okunmuyor. Kök neden: `VisualMiniGameViews.cs` kart şeridi konumu + toplam satırı. Sahip: **YIP-4** (yeni iş paketi) + **RP-3**.
- **VR-60 (4) — Kartlar 43×68 px (hedef ≥150×210); modal %83,4 boş; bahis/aksiyon butonları (Hit/Stand/Double) görünmüyor, yalnız Leave table var.** Kanıt: panel zemin doluluğu **%83,4**; kart kutuları yukarıda; sağ-alt Leave table (1324–1503, 840–888). Kök neden: RP-3. Sahip: **RP-3**.
- **VR-61 (3) — Sol alttaki soluk mavi kart arkası ve sonuç satırı/balon çakışması (VR-57/VR-58 benzeri); "Held · 39s" sayacı.** Sahip: **RP-3** + **YIP-1**.

---

## 2. r5 bulgularının durum özeti (BUG-R5 / H maddeleriyle ilişki)

| r5 bulgusu | Bu incelemedeki VR | Durum / sahip |
|---|---|---|
| BUG-R5-03 sokak nokta propları beyaz kart | VR-14, VR-19 | Dosyalar P6 (`cad3934`) ile değişti → **yeni kareyle doğrula** (YIP-6); P6 görsellerinin stili için P8-01…04 |
| BUG-R5-04 adım metni iki kez | VR-03 | Açık — YIP-2 |
| BUG-R5-05 swatch etiketleri kırpık | VR-04, VR-07 | Açık — YIP-2 (kontrast 1,29:1 eklendi) |
| BUG-R5-06 balon ipucu/düğme ve olay ikonu kesme | VR-15, VR-16, VR-22, VR-24, VR-32, VR-35, VR-37, VR-43, VR-46, VR-51, VR-58 | Açık — YIP-1 |
| BUG-R5-07 CityMap hedef taşması + pin etiketleri | VR-40, VR-41, VR-44 | Açık — RP-4 / RP-2 |
| BUG-R5-08 hız/Tables görünürlüğü | VR-36 | Açık — YIP-3 / RP-2 |
| BUG-R5-09 Roll dice konumu | VR-26 | Açık — RP-3 / YIP-4 |
| BUG-R5-10 "Dealer: 21" kart çakışması | VR-59 | Açık — YIP-4 |
| H-21 ham milestone ID | VR-54 | Açık — RP-2 |
| H-17 HUD gürültüsü | VR-17, VR-36, VR-39 | Açık — RP-2 |
| H-11 hayalet masa | VR-50 (dolaylı) | Açık — RP-3/RP-1 (bu dokümanın konusu değil) |

---

## 3. Sonuç

- 25 ekranın tamamı kapıdan kaldı; en az **61 ayrı görsel bulgu (VR-01…VR-61)** kayda geçti. Bunların büyük kısmı tek bir kök nedene bağlı: **RP-1 (mekân/sokak kompozisyonu), RP-2 (krem UI/HUD/menü/rapor/tutorial), RP-3 (kart ızgarası + mini oyun yüzeyleri), RP-4 (şehir haritası)** ve **YIP-1 (tutorial balonu geometrisi/katmanı)**, **YIP-2 (karakter yaratma artıkları)**, **YIP-3 (ekran görüntüsü hijyeni)**, **YIP-4 (mini oyun kart/sonuç düzeni)**.
- Görsel kaynaklı (P6/P7/P8) kalanlar: `chip_stack_10_a` (placeholder), P6 kupa/prop/oturan müşteri stilleri, portreler, kart yüzleri/çark (P7), eski Blender kanepeler, P4f/P5f sorunlu dosyalar.
- Düzeltme sırası ve sahipler: `docs/qa/VISUAL_PUNCHLIST.md`; yeniden kapıya giriş kuralları: `docs/qa/VISUAL_GATE.md`.

# House Edge — Görsel Düzeltme Listesi (VISUAL_PUNCHLIST)

> Tarih: 15 Aralık 2026 · Kaynak: `docs/qa/SCREEN_REVIEW_r5.md` (VR-01…VR-61), `docs/qa/ART_SUITABILITY_AUDIT.md`, `docs/qa/VISUAL_GATE.md`.
> Kural: Her maddenin bir sahibi vardır; **sahipsiz madde kalmaz.** Öncelik: **P0** = r6 kapısından geçmeden oyun sahibe gösterilemez; **P1** = r6'da düzeltilmesi beklenir; **P2** = cila.
> Sahip kodları: `RP-1`…`RP-5` = `ART_DIRECTION_REVIEW.md` §12 paketleri · `P6-sonrası doğrula` = dosya P6 merge'iyle değişti, yeni kare kanıtı gerekli · `P7` = P7_reference görselleri (ART-MG/CRD/UI) · `P8` = `ART_SUITABILITY_AUDIT.md` §5 görsel revizyonları · `YIP-n` = aşağıdaki **yeni iş paketleri**.

## Yeni iş paketleri (RP-1…RP-5 kapsamına girmeyen işler) — 6 paket

| Paket | Ad | Kapsam | Neden ayrı? |
|---|---|---|---|
| **YIP-1** | **Tutorial balonu ve overlay katmanı** | `TutorialController.cs`: balon/ipucu/buton geometrisi, overlay `sortingOrder` (modal ve sonuç satırının altına), olay ikonu/etiket çakışması | RP-2 tutorial'ı temalıyor ama kabul kriterlerinde balon çakışması yok; 11 ekranda tekrar eden somut hata. |
| **YIP-2** | **Karakter yaratma ekranı artıkları** | Adım metni tekrarı, `Unnamed "?"`/test adı, swatch etiket kırpılması + aktif swatch kontrastı, alt boşluk | RP-2 kompozisyonu kapsıyor; bunlar ayrı bug düzeltmeleri. |
| **YIP-3** | **Ekran görüntüsü hijyeni + HUD görünürlük temizliği** | Duplicate kare yasağı, `Hash`+`_ESKI` etiketi, hız çubuğu çift "3x"/sayaç, sokak/CityMap'te hız+Tables görünürlüğü | QA sürücüsü + `HudController` sahne bazlı görünürlük; RP kapsamı dışı. |
| **YIP-4** | **Mini oyun kart/sonuç yerleşimi** | Blackjack "Dealer: 21" çakışması, Hi-Lo/Rulet/Blackjack sonuç satırı ve kart boyutları (RP-3 yüzeyinden bağımsız ara düzeltme) | RP-3 tam yüzey yenilemesi gelene kadar ekranlar okunur olsun. |
| **YIP-5** | **Görsel kapı araç desteği** | Hash/duplicate, `#E6E6E6` maskesi, modal doluluk, bbox çakışma, kontrast ölçüm betikleri + `_gate/` klasörü üretimi | QA verimliliği; oyun kodu değil. |
| **YIP-6** | **P6/P3f/P4f/P5f entegrasyon doğrulaması** | Merge sonrası yeni kare turu; sokak prop/NPC bağlama kontrolü, `STR-` plakası 0 kontrolü, `chip_stack_10` takibi | r5 kareleri merge öncesi; "düzeldi" iddiası kanıt ister. |

---

## 0. Özet tablo

| VP | Öncelik | Ekran(lar) | Sorun (kısa) | Sahip |
|---|---|---|---|---|
| VP-01 | P0 | 03_tutorial, tüm balonlu ekranlar | İpucu metni Skip/Got it butonlarının altında (132×28 px), font 21 px | YIP-1 |
| VP-02 | P0 | 08/13/14, 05b, 11/06b, 06_street_report | Balon modal/sonuç/etiket/ikon üstüne biniyor; overlay sırası yanlış | YIP-1 |
| VP-03 | P0 | 03/04/07, 05*, 06_street_report | `#E6E6E6` placeholder kartları + `STR-` plakaları (r5); P6 sonrası doğrulama | YIP-6 + RP-1 |
| VP-04 | P0 | 03/04/07 sokak | Sokak kompozisyonu: diorama %60, prop 240×240, NPC 96–128, etiket/tooltip çakışması | RP-1 |
| VP-05 | P0 | 06/09/10/11 mekân | Oda tam ekran yakın plan; 1 minik masa; `rom_*` diorama yok | RP-1 |
| VP-06 | P0 | 06/09/10 | Plan paneli metin listesi; katalog kartı/sekme/aksiyon çubuğu yok | RP-3 |
| VP-07 | P0 | HUD tüm ekranlar | Koyu 7 çip, krem kapsül/rozet/hedef kartı/toolbar yok | RP-2 |
| VP-08 | P0 | 08_citymap, 08b | Hedef paneli 340 px'te taşıyor/kırpılıyor | RP-2 |
| VP-09 | P0 | 01_mainmenu, 09_continue | Menü düz `#14141C`; `bg_menu_main`+logo bağlı değil | RP-2 |
| VP-10 | P0 | 12_report, 06_street_report | Rapor modalları %92,7 / %88,8 boş; R-09 düzeni yok; ham ID | RP-2 |
| VP-11 | P0 | 08_citymap, 08b | Pin etiketleri üst üste + kesik; harita %17 ekran; leaderboard/milestones yok | RP-4 |
| VP-12 | P0 | 08_minigame, 13, 14 | Mini oyun modalı %82–85 boş; metin + 43×68 kart; çark 128 px kod çizimi | RP-3 + YIP-4 (+P7) |
| VP-13 | P0 | 05_street_minitable, 05b, 05c, 05d | Masa yüzeyi yok; Roll dice gömülü; sol yarı boş; kart arkası soluk mavi | RP-3 |
| VP-14 | P0 | 03/04/05/08/13/14 | Sonuç satırı ve "SPACE"/olay etiketi balon altında | YIP-1 + YIP-4 |
| VP-15 | P0 | 02_character, 02c, 12_report | Geliştirici adı `Unnamed "?"`, `Smoke Tester "Smoke"`, ham `first_venue` | YIP-2 / RP-2 |
| VP-16 | P0 | 02_character, 02b | Adım metni iki kez; swatch "Lig…/Me…/Da…" kırpık; kontrast 1,29–2,08:1 | YIP-2 |
| VP-17 | P0 | 05*, 03_street_hand, 08 | `chip_stack_10_a` hâlâ `STR-008` placeholder | P8-06 → P6 entegrasyonu |
| VP-18 | P1 | 02_character, 02b, 02c | Karakter ekranı R-11 üç sütun değil; alt %30–40 boş; kahve butonlar | RP-2 |
| VP-19 | P1 | 01..14 (tema) | `UiTheme` koyu; açık krem + navy + altın/green/red değerleri | RP-2 |
| VP-20 | P1 | 06/09/10/11 | Kalabalık yok (2 chibi); temas gölgesi/ayak gölgesi yok | RP-1 + RP-5 |
| VP-21 | P1 | 06/09/10/11 | Hız çubuğu çift "3x", "50s/42s/45s/40s/39s" sayaçları; sokak/CityMap'te anlamsız hız+Tables | YIP-3 + RP-2 |
| VP-22 | P1 | 03/04/07, 03_street_hand, 06_street_report, 08_citymap | Sokak vurgu/marker ve tutorial balonunun konumu | RP-5 + RP-2 |
| VP-23 | P1 | 05*, 08, 13, 14, 06_venue | Sahne arkasındaki HUD/panel/etiketler modal kenarında kesik görünüyor | RP-2 |
| VP-24 | P1 | 13_minigame_roulette | Rulet çarkı/çuha/çip rayı P7 görselleri gelene kadar geçici düzeltme | RP-3 + P7 |
| VP-25 | P1 | 03_street_hand, 08, 13, 14 | Kart yüzleri/arkası düşük çözünürlük/soluk; ART-CRD-01 | P7 + RP-3 |
| VP-26 | P1 | tüm ekranlar (görsel) | P8 görsel revizyonları (oyuncu katmanları, sokak prop'ları, kupa, oturan müşteri, portreler, kanepeler, avize, lavabo, kamera, saray bar, neon, saat çerçeveleme) | P8 |
| VP-27 | P1 | tüm ekranlar (ölçek) | Eşya sprite'ları tuvalin %0,3–11'ini dolduruyor → reframe + PPU 128→320 | RP-1 + P8-24 |
| VP-28 | P1 | 03_tutorial, 04_street_scene | Tutorial balonu + beyaz kartlar + etiketler sahibe gösterilecek halde değil; **r6 kareleri zorunlu** | YIP-6 |
| VP-29 | P2 | 08_citymap, 08b | "City Map" başlığı tipografisi ve "Back" butonunun kart altında yüzen konumu | RP-4 |
| VP-30 | P2 | 02_character, 02b | Karakter önizleme kutusu `#242434` düz kutu; zemin/panel ilişkisi | RP-2 |
| VP-31 | P2 | 06_street_report, 12_report, 08 | Koyu modal `#161622`'de altın çerçeve/başlık bandı yok (düz kutu) | RP-2 |
| VP-32 | P2 | 01_mainmenu, 09_continue | "Continue" pasif durumu ayırt edilmiyor | RP-2 |
| VP-33 | P2 | 05c_craps, 08, 13, 14 | "Held/42s" sayaçları ve test durumu göstergeleri kullanıcıya anlamsız | RP-2 / RP-3 |
| VP-34 | P2 | 06b/11_event, 10_venue | Olay pini/bildirim bandı (R-15) ve `PAUSED` etiketi yok | RP-5 |

---

## 1. P0 maddeleri (r6 kapısı için zorunlu)

### VP-01 — Tutorial balonu: ipucu metni butonların altında kalıyor · **P0** · `YIP-1`
- **Ekran/lar:** `03_tutorial`, `03_street_hand`, `05_street_minitable_hilo`, `05c_craps`, `05d_shell`, `06_street_report`, `06_venue_night`, `08_citymap`, `09_venue_plan`, `10_venue_night_crowd`, `13_minigame_roulette` (hepsi balonlu).
- **Sorun:** `TutorialController.cs` içinde balon 820×224 @(24,24); ipucu (HintText) yerel (186,34) 430×34 → ekranda x **210–640**, y 994–1022; Skip butonu yerel (470,24) 150×44 → ekranda x **494–644**, y 988–1032. Çakışma **132×28 px**; ölçülen ipucu piksel kutusu `03_tutorial`'da (211,994)-(626,1022). Font 21 px (<22).
- **Somut çözüm:**
  - Balonu `820×248` yap (x=24, y ekran tepesinden 808 → alt 1056). İpucu satırı: yerel (186, 66), genişlik **280 px** (x 210–466; Skip 494'te başlar → **kesişim 0**), 2 satıra sarma, font **22 px**, renk `#B8B8C7`.
  - Butonlar: Skip (470, 20) 150×44, Got it (636, 20) 150×44. Veya alternatif: butonlar sağ üste (660, 176)/(510, 176) ve ipucu tam genişlik 604 px yerel (186, 34).
  - Kabul ölçütü: ipucu piksel kutusu `x1 < 494` **veya** `y` buton bandından ayrık; `ipucu ↔ Skip` kesişimi = 0 px²; ipucu fontu ≥ 22 px.

### VP-02 — Tutorial overlay katmanı: balon modal/sonuç satırının/olay ikonunun üstüne biniyor · **P0** · `YIP-1`
- **Ekran/lar:** `08_minigame`, `13_minigame_roulette`, `14_minigame_blackjack` (yeşil "Result: …" satırı y≈885–900, x≈420–760 balonun (24,832)-(844,1056) altında); `05b_cheat_bar` ("SPACE" y≈840–870, x≈920–990'un sol yarısı); `06b_instant_event`/`11_event` ("Mess…" sliver x≈25–70, y≈955–970); `05_street_hand` (modal sol alt köşesi).
- **Sorun:** `TutorialController` overlay canvas'ı ScreenSpaceOverlay + en yüksek `sortingOrder` ile modallerin üstünde çiziliyor; balon konumu sabit (sol alt).
- **Somut çözüm:**
  - Modallar açıkken (street mini masa, plan/minigame, rapor, citymap) balonu **modal dışına** taşı: mini oyun modali (380,140)-(1540,940) olduğundan balon ya üstte y=**92–316** bandına (HUD altı, modal üstü) ya da ekranın sağ üst boş alanına; modal içi sonuç satırı ise **x=420, y=770** (balon bandının dışı) sabitlensin.
  - Alternatif mimari: `OverlaySortingOrder` modal canvas'ının **altına** alınır; balon modal açıkken otomatik gizlenir (adım metni modal başlık altında tek satır gösterilir).
  - `InstantEventBar` sol alttan çıkarılıp R-15'teki gibi **üst-sol krem `EVENT LOG` kartına** (26, 128) taşınır (Hedef kartı ile çakışmasın diye hedef kartının altına veya sağ üste).
  - Kabul ölçütü: `balon ∩ sonuç satırı = 0`, `balon ∩ "SPACE" = 0`, `balon ∩ olay etiketi = 0`; 3 mini oyun karesinde sonuç metni tamamen okunur; 11_event'te olay ikonu+etiketi tam görünür.

### VP-03 — Sokak placeholder kartları: P6 sonrası doğrulama + `STR-` = 0 kuralı · **P0** · `YIP-6` + `RP-1`
- **Ekran/lar:** `03_tutorial`, `04_street_scene`, `07_hud_goal`; `05d_shell`; `05*` çipler.
- **Sorun (r5 kanıtı):** `#E6E6E6` kartları ekranın %6,94'ü / %5,3'ü; sınır kutuları: (1482,209)-(1787,493) 305×284, (1357,564)-(1647,838) 290×274, (262,514)-(518,770) 256×256, (241,274)-(358,430) 117×156, (547,265)-(652,405) 105×140, operatör kartları ≈(1690,345)-(1775,455) ve (560,655)-(640,765); `STR-001…005/012` plakaları.
- **Kök neden/durum:** `cad3934` (P6) aynı adlı PNG'leri gerçek şeffaf görsellerle değiştirdi + `SceneBuilder.Street.cs`'te 6 satır güncellendi. `chip_stack_25/50/100` değişti; **`chip_stack_10_a` değişmedi** (aşağıda VP-17).
- **Somut çözüm:**
  - `House Edge/Build/Rebuild All Scenes` sonrası sokak sahnesinden yeni kare al; `#E6E6E6`±8 maskesinde **>2.000 px bileşen sayısı = 0**; karede `STR-` string'i geçmemeli.
  - Prop kutuları: 4 nokta prop'u **240×240 px**, operatör/Kara Necmi **96–128 px** boy; her biri `bgd_street_corner` dioramasındaki zeminle temas edecek şekilde konumlandırılır (ayak tabanı çapa).
  - `05d_shell` kupaları: `itm_shell_cup_a.png` (P6) bağlanır ama stil için P8-05 revizyonu şart.
  - Sol alttaki `05*` çip butonlarında sprite olarak `chip_stack_25/50` + **P8-06 sonrası** `chip_stack_10` kullanılır; plaka içeren sprite kullanılmaz.

### VP-04 — Sokak sahnesi kompozisyonu, tooltip/etiket çakışması · **P0** · `RP-1`
- **Ekran/lar:** `03_tutorial`, `04_street_scene`, `07_hud_goal`, `03_street_hand`.
- **Sorun:** (i) `bgd_street_corner` (1920×1080, kenar paylı diorama) karede neredeyse tam ekrana gerilmiş, köşe bina ~%75 genişlik; (ii) tooltip kutusu ≈(220,370)-(535,465) ile "High-card lamp" etiketi (195,435)-(414,477) **≈180×32 px** üst üste (04_street_scene); (iii) etiketler kart/operatör arkasında kesik: "Barbut wall" (1524–1690, 487–515), "Hi-lo case" (y 790–815), "Shell box" (1415–1565, 830–855).
- **Somut çözüm:**
  - `bgd_street_corner`'ı **contain** ölçekle: diorama ekran genişliğinin **%58–62'si** (≈1120–1190 px), slate kenarlar görünür; `bgd_street_corner` üzerinde 4 nokta aynı perspektifte: Hi-Lo sol-alt, Barbut sağ-üst, Shell sağ-alt, Yüksek kart sol-üst (r5 görselindeki yerlere yakın).
  - Etiketler: font ≥ 22 px Bold, `#F2EBD1`, koyu yarı saydam kapsül (padding 12×6, radius 10); genişlik içerik kadar; prop kartının/diğer etiketin altında kalmayacak şekilde (x, y+16) konum.
  - Tooltip: etiketin **üstünde 56 px boşlukla** veya sağında açılır; `TooltipPanel` boyutu 320×84, içerik iki satır; etiketle kesişim = 0 px². Tooltip açıkken nokta etiketi gizlenir.

### VP-05 — Mekân: `rom_*` karolardan çok odalı diorama + kamera · **P0** · `RP-1`
- **Ekran/lar:** `06_venue_night`, `06b_instant_event`, `09_venue_plan`, `10_venue_night_crowd`, `11_event`, `08_minigame`/`13`/`14` arka planı.
- **Sorun:** `bgd_tier1_room_ruined` 1920×1080 tam ekran yakın plan (boş duvar/zemin); tek Hi-Lo masası ≈145×105 px (770,595)-(915,700) ekranın ~%2'si; chibi 1–3; `rom_*` hiç çizilmiyor; kamera ortho 5.0 (108 px/wu).
- **Somut çözüm:**
  - `camera.orthographicSize` **6.6** (1 wu = 81,8 px; tile 82×41 px).
  - Tier 1: en az 4 oda (`main_hall` 10×8, `bar` 4×4, `front_paravan` 4×3, `toilet_cloakroom` 3×3) `rom_floor_*` + `rom_wall_{left,right}_t1_*` + `rom_door_t1_a` ile; diorama ekran genişliğinin **%65–75'i** (≈1250–1440 px), etrafında slate `#2A3949` zemin. `bgd_tier1_room_ruined` yalnız sahne dışı/atmosfer katmanı (veya hiç kullanılmaz).
  - Plan paneli açıkken diorama **görünür alanın** (x 0–1264) merkezine alınır: `VenueContentOffsetX` buna göre hesaplanır.
  - Görünür hedefler: 2×2 masa **150–170 px** genişlik, slot **55–75×90–110 px**, bar **120–150 px**, chibi **82–110 px** boy; tier'e göre ≥6 eşya (tier1) ve ≥10 chibi (RP-5 ile).
  - Kabul: ekran görüntüsünde ≥4 oda (tier1), ≥6 eşya, ≥8–10 chibi; diorama %65–80 genişlik; tek başına dev masa yok.

### VP-06 — Plan paneli: krem katalog kart ızgarası + sekmeler + aksiyon çubuğu · **P0** · `RP-3`
- **Ekran/lar:** `06_venue_night`, `09_venue_plan`, `10_venue_night_crowd`, `11_event`.
- **Sorun:** Sağdaki 626 px panel düz `#161622`; 10+ satır 43 px yükseklikte 20 px metin; görsel yok, sekmeler yok, BUILD MODE kurdelesi yok, 3 kahve buton.
- **Somut çözüm:**
  - Sağ panel **510 px** genişlik (x 1386–1896), krem `#F4F1E8` (9-slice `ui_panel_frame_ai_a`, 36 px) veya R-19 navy+altın çerçeve; üstte 5 sekme (`GAMES` seçili altın `#F6C34E`, `COMFORT`, `DECOR`, `SECURITY`, `INFRASTRUCTURE` krem) — en az `GAMES/COMFORT/ROOMS/STAFF` karşılığı.
  - 2 sütun kart: **236×180 px** (görsel alanı 236×104 `#EEF2F4` içinde eşya sprite'ı 84×84; isim 18 px Bold `#1E2B3A`; fiyat 20 px Bold yeşil `#1B6E45`; bakım kırmızı `#B8413A`; etki çipleri) — `Roulette Table $3,000`, `Blackjack Table $1,500` vb.
  - Alt aksiyon çubuğu (krem 1040×64, alt orta): `ROTATE [R]`, `MOVE [M]`, `SELL [S]`, `NIGHTLY UPKEEP $…`, yeşil `DONE` `#4AB16C`.
  - HUD altında altın `BUILD MODE` kurdelesi (360×56, `ui_build_mode_ribbon_a`).
  - Kabul: ekran görüntüsünde en az 6 görselli kart, 1 altın seçili sekme, alt çubuk, yeşil DONE; metin satırı listesi kalmamış.

### VP-07 — HUD: krem kapsül + rozetler + hedef kartı + toolbar + hız kapsülü · **P0** · `RP-2`
- **Ekran/lar:** Tüm oyun içi ekranlar (25 karenin 22'si).
- **Sorun:** 7 koyu çip (262×40, x 16+i·271, y 4–44; ikinci satır y 44–88), 16–20 px etiketler, siyah/desatüre ikonlar; hedef paneli (0,96)-(760,248) koyu; LICENSED/City Rank/toolbar yok; referans R-17/R-19'daki krem kapsül 1032×92, LICENSED 219×92, City Rank 219×73, OBJECTIVES 339×142.
- **Somut çözüm (`UiTheme` değerleri ile):**
  - `UiTheme.PanelColor → #F4F1E8`, `PanelSpriteKey → "ui_panel_frame_ai_a"` (tint yok), `ModalPanelColor → #1C2D3F`, `ModalPanelSpriteKey → "ui_panel_frame_ai_dark"`, `TextColor/TitleColor → #1E2B3A`, `DimTextColor → #56677A`, `AccentGold → #F6C34E`, `GoldDeep → #E7A24A`, `GoldBorder → #C9A45C`, `Success → #4AB16C`, `Danger → #B8413A`, `ModalText → #EAF0F4`, `ModalMuted → #A9B7C4`.
  - Üst orta `HudCapsuleGroup`: **1032×88 px @ (444, 14)**, 5 hücre (CASH, REPUTATION ★, HEAT/AUDIT, TRUST, NIGHT); değer **34 px Bold** `#1E2B3A`, etiket **15 px uppercase** `#56677A`; hücre ayırıcı 1 px `#D6D0C2`; krem 9-slice radius 44; alt gölge `0 4 12 rgba(0,0,0,.28)`.
  - `LicensedBadge` (21,21) **219×92**; `CityRankBadge` (1680,21) **219×73**.
  - `ObjectivesCard` (26,128) **339×~142** (krem, başlık 24 px Bold, satır 20 px, yeşil bar 10 px) — genişlerse içerik kadar büyür, metin asla taşmaz.
  - `BottomToolbar` (21,1000) **380×58** krem kapsül (BUILD altın aktif, HIRE, FINANCE, STATS, ekip); `SpeedBar` (1603,1009) **287×56** krem kapsül (II, 1x, 2x, 3x, saat; seçili yeşil) + kırmızı `PAUSED` etiketi.
  - Eski `TopBar` ve 7 çip kaldırılır; `Commissioner/Credit/Last night` kapsüle konmaz (FINANCE/ilişkiler).
  - Kabul: hiçbir ekranda kahve `#523D1A` buton, koyu `#171421` çip kalmamış; tüm gövde metni ≥22 px, HUD değer ≥28 px; kontrast ≥4,5:1 (krem üstü koyu metin 12,7:1).

### VP-08 — CityMap/rapor modallarında hedef paneli taşması · **P0** · `RP-2`
- **Ekran/lar:** `08_citymap`, `08b_citymap_relocate`, `06_street_report`, `13/14` (arka plan).
- **Sorun:** `08_citymap`'te GoalsPanel (0,96)-(340,248) = **340 px**; "City map open — Open city map" x 16–346 → sağdan taşıp kesik; "First venue: $1,500 + table ($1,5" x=340'ta kesik. `06_street_report`'ta aynı panel modal x=480'de kesiliyor.
- **Somut çözüm:**
  - Tek genişlik kuralı: `ObjectivesCard` sabit **339 px** (26,128); metinler kısa format: "City map: open", "First venue: $1,500 + table ($1,900) — $1,700 to go" → **satar** (2 satır, 20 px, `TextWrappingModes.Normal`, `overflowMode = Overflow` değil `Truncate` yasak; satır başına max 28 karakter).
  - `HudController`'da hedef metni için `preferredWidth` ile ölçülür; panel yüksekliği satır sayısına göre büyür (min 142, her ek satır +26 px), genişlik 339'u aşmaz.
  - Modal açıkken HUD/GoalsPanel **karartılır veya gizlenir** (street mini masa, rapor, minigame, citymap detay); modal kenarında kesik metin kalmaz.
  - Şehir haritası detay paneli için ayrı genişlik (aşağıda VP-11); hedef paneli CityMap'te aynı 339 px karttır.

### VP-09 — Ana menü: `bg_menu_main` + logo + krem/altın butonlar · **P0** · `RP-2`
- **Ekran/lar:** `01_mainmenu`, `09_continue`.
- **Sorun:** Ekranın %93,7'si tek renk `#14141C` (L=4,7); ne arka plan ne logo görünüyor; 4 düz kahve buton (420×63 @ x 750, y 548/632/716/800). `MainMenu.unity` içinde `bg_menu_main` guid'i yok.
- **Somut çözüm:**
  - `UiTheme.MenuBackgroundKey = "bg_menu_main"` sprite'ını sahneye bağla (Rebuild All Scenes sonrası `MainMenu.unity`'de `f2a88aad…` guid'i doğrulanır); `BackgroundImage` tam ekran `preserveAspect=false`; üzerine `MenuDim` (0,18 siyah) + sol `LeftShade` 640 px.
  - `logo_house_edge.png` (1920×1080 tuval, gerçek logo) sol üst/orta; başlık TMP Limelight yalnız yedek.
  - Butonlar: `ui_button_ai_a` altın 9-slice (52 px) 420×62, koyu metin `#291F2E` (kontrast 7,14:1); ikincil (Continue pasif/Settings) krem `#F4F1E8` 2 px `#C9BFA8` çerçeve + `#1E2B3A` metin; buton aralığı 21 px.
  - Kabul: menü karesi L 60–100 bandında, tek renk oranı < %45, illüstrasyon + logo + krem/altın buton görünür.

### VP-10 — Rapor modalları (mekân + sokak): R-09 üç sütun düzeni · **P0** · `RP-2`
- **Ekran/lar:** `12_report`, `06_street_report`.
- **Sorun:** 960×880 koyu modal @(480,100); zemin doluluğu **%92,7 / %88,8**; tek sütun 16 / 5 satır sol üstte; ham `Milestones: first_venue, first_renovation, first_staff`; buton düz kahve sağ altta.
- **Somut çözüm (R-09 ölçüleri 1920 için):**
  - Panel **1200×765 @ (360,158)**, navy gövde `#1C2D3F`, başlık şeridi `#162132` 40 px, 2 px altın çerçeve `#C9A45C`, başlık "END OF NIGHT 8 REPORT" 32–34 px Bold (Limelight değil).
  - Üç sütun: INCOME (x 40–380), EXPENSES (x 400–740), sağ panel (x 760–1160): yeşil `NET PROFIT +$37` kartı (font 52–56 px Bold), KEY METRICS (Reputation/Heat/Trust + delta okları), 7-NIGHT PERFORMANCE bar grafiği (7 bar, 24 px genişlik), LOAN REMINDER şeridi.
  - Alt: altın `NEXT NIGHT →` butonu 180×56 (x 500–680, y 690–746) + sağda "Total cash: $1.077".
  - Sokak raporu aynı şablon: INCOME = Sokak kazançları, EXPENSES = kayıplar, NET PROFIT kartı; "Map unlocks at $500" hedefi yeşil progress olarak sağ kartta.
  - Ham milestone ID'leri yerine kullanıcı adı ("First Venue", "First Renovation", "First Staff") — `MilestoneDefinitions` görünen ad haritası.
  - Modal içi zemin oranı **≤ %55** hedefi; butonlar altın `ui_button_ai_a` + koyu metin.

### VP-11 — Şehir haritası: R-04 düzeni + pin etiket çakışma çözümü · **P0** · `RP-4`
- **Ekran/lar:** `08_citymap`, `08b_citymap_relocate`.
- **Sorun:** Harita 760×472 @(383,240) (ekranın %17,3'ü); 5 pin etiketi x 455–1042, y 393–500 aralığında iç içe ("Velvet Clu", "Harbor · Coffeeh…", "Rival: Harb…", "Old Depot · $6,000 (lo…" kesik); sağ detay kartı düz metin; leaderboard/milestones/altın CTA yok; kare düzlüğü %62–72.
- **Somut çözüm:**
  - Harita: **16:9, 1380×776 px @ (24,150)** veya en az 1240×698 (ekranın ≥ %65 genişliği), `preserveAspect=true` (ezilme yok); dış slate `#1B1F2A`.
  - Pinler: `ui_pin_casino/club/dice/breeze_a` 64×80 + altında krem `ui_pill_bg_a` etiket kapsülü (18 px Bold `#1E2B3A`), `ui_pin_you_a` altın "YOU (#1)". Etiketler tek satır, max 22 karakter ("Velvet Club", "Golden Palace", "Harbor Coffeehouse", "Old Depot").
  - **Çakışma çözümü:** her pinin etiketi pin çapasına göre 4 yönden birine (üst/sağ/alt/sol) otomatik yerleşir; aynı x bandında 2 etiket y < 48 px aralıkla üst üste gelemez; seçili olmayan rakip etiketleri **yalnız ikon** (48×60) olarak gösterilir, isim yalnız hover/seçimde açılır; kilitli pin etiketi "Tier 3 · $15,000" kısaltmasız ("kilitli" ibaresi kartta). Kabul: tüm etiket sınır kutuları arasında kesişim 0 px².
  - Sağ sütun 460 px (x 1436–1896, y 150–840): üstte `CITY LEADERBOARD` (5 satır, #1 altın zemin), altta `CITY MILESTONES` (3 krem satır + rozet); sağ alt altın `RETURN TO CASINO` 300×60 + krem `WORLD STATS` 190×60; sol üst başlık 34 px Bold "CITY OVERVIEW: HARBOR BAY"; sol alt "MAP ZOOM: 100% | VIEW: CASINO VENUES" kapsülü.
  - Detay kartı (seçili pin): krem veya navy+altın; "Buy venue" yeşil `#4AB16C` 200×52, kilit notu `#B8413A`.

### VP-12 — Mini oyun hostu: illüstratif oyun yüzeyi + kart/sonuç düzeni · **P0** · `RP-3` + `YIP-4` (+ `P7`)
- **Ekran/lar:** `08_minigame` (Hi-Lo), `13_minigame_roulette`, `14_minigame_blackjack`.
- **Sorun:** 1161×800 modal @(380,140), zemin doluluğu %81,9–84,7; kartlar 43×68 / 61×111; `14_blackjack` "Dealer: 21" ve "You: 16" iki kez + kart sprite'larıyla ≈50×40 px çakışma (x 578–678, y 655–730); `13_roulette` 128 px kod çarkı (584,642)-(712,770); sekmelerin hepsi aynı kahve; "Result: …" balon altında (y≈885–900).
- **Somut çözüm (RP-3 hedefi):**
  - Modal **1360×820 @ (280,130)** navy `#1C2D3F` + 2 px altın çerçeve; üstte 4 sekme (Hi-Lo/Rulet/Slot/Blackjack) — seçili altın `#F6C34E` + koyu metin, diğerleri krem; başlık 40 px Bold.
  - **Hi-Lo:** sol büyük kart **180×252 px** (x 360–540), sağda yeşil `HIGHER ▲ %55 x1,73` (220×64 `#4AB16C`) ve kırmızı `LOWER ▼ %39 x2,42` (220×64 `#B8413A`), üstte POT kapsülü, altında altın `CASH OUT` (280×60), altta önceki kartlar şeridi (5×72×100); bahis rayı (çipler `chip_stack_*` sprite'ları 56×56: $10, $25, $50, $100, $500).
  - **Rulet:** `ui_roulette_wheel_ai_a` 300 px çark + `ui_roulette_felt_a` bahis ızgarası (hücre overlay) + sağda LAST NUMBERS dikey şeridi + altın `SPIN` yeşil değilse `#4AB16C` 220×56, krem `CLEAR BETS/REPEAT/DOUBLE` + çip rayı (6 çip). P7 görselleri gelene kadar geçici: mevcut 128 px kod çarkı en az **260 px**'e büyütülür ve koyu kare zemin kaldırılır.
  - **Blackjack:** çuha yüzeyi + oyuncu/krupiye elleri **150×210 px** kartlarla (kart yüzleri ART-CRD-01) — kartlar (x 360–900, y 360–700), toplam etiketleri kartların **altında** tek satır ("You 16" / "Dealer 21"), **tekrar yok**; `HIT/STAND/DOUBLE` yeşil/krem/altın butonlar.
  - **Sonuç satırı:** modal içi sabit şerit (x 420–1180, y 760–808), 26 px Bold; yeşil `#4AB16C` kazanç / kırmızı `#B8413A` kayıp; balonla kesişim 0.
  - Kabul: modal zemin oranı ≤ %60; kartlar ≥ 150×210; "Dealer: 21" tek kez; 4 sekmede seçili sekme altın; sonuç tamamen okunur.

### VP-13 — Sokak mini masaları (Hi-Lo, Cheat, Barbut, Üç kâğıt) yüzeyi · **P0** · `RP-3`
- **Ekran/lar:** `03_street_hand`, `05_street_minitable_hilo`, `05b_cheat_bar`, `05c_craps`, `05d_shell`.
- **Sorun:** 1160×800 koyu modal; R-13'teki ahşap çerçeveli yeşil çuha yüzeyi yok; kart arkası soluk mavi (x 1145–1231 / 442–508); Hi-Lo'da sol kart alanı boş; Barbut'ta zar yok, "Roll dice" 20 px liste satırı (y 740–780); Üç kâğıt kupaları koyu zeminde 3 ayrı kart; bahis `$10/$25/$50` düz butonlar.
- **Somut çözüm:**
  - Masa yüzeyi: ahşap çerçeve `#8B6445` 16 px + yeşil çuha `#265F3E` (9-slice veya `ui_table_felt_hilo_a` P7 gelene kadar düz renk + iç gölge); modal 1160×800 içinde oyun alanı x 420–1500, y 300–700.
  - Kartlar: mevcut `card_back_ai_a` (lacivert-altın) ve 128×180 ön yüz (ART-CRD-01 gelene kadar Kenney 128 px'e net ölçeklenmiş, pixelated değil); Hi-Lo'da sol kart her zaman dolu (bahis öncesi kapalı kart 150×210 + "Bet" CTA).
  - Barbut: ortada iki büyük zar (160×160, `dice_face_*`) ve altında tek yeşil `Roll dice` butonu 240×60 `#4AB16C`; `Under 7`/`Over 7` seçimi iki büyük segment (320×64).
  - Üç kâğıt: üç kupa 160×160 `itm_shell_cup_a` (P8-05 sonrası) doğrudan çuha üzerinde, kart zemini yok; "3 kupa" 320×420 alan.
  - Çipler: `chip_stack_10/25/50` 56×56 sprite butonlar (10'luk P8-06 sonrası) veya `$10 $25 $50` krem kapsül buton.
  - Zamanlama çubuğu (05b): y 520–560, x 420–1500, 24 px yükseklik; "SPACE" etiketi çubuğun **üstünde** (y 488–514) ortada, balonla çakışmaz.
  - Kabul: her masada çuha + kart/zar/kupa görünür; boş sol yarı yok; sonuç/aksiyon metinleri okunur.

### VP-14 — Sonuç/ipucu metinleri balon altında kalmasın (ara düzeltme) · **P0** · `YIP-1` + `YIP-4`
- **Ekran/lar:** `08_minigame`, `13_minigame_roulette`, `14_minigame_blackjack`, `05b_cheat_bar`, `06b_instant_event`, `11_event`.
- **Sorun:** Bkz. VP-02 kanıtları.
- **Somut çözüm:** RP-3 yüzeyi gelene kadar sonuç satırı modalın **sağ üst** alanına (x 420, y 760 yerine y 300–340 veya başlık altı 220) taşınır; balon açıkken `InstantEventBar` etiketi balonun x aralığı dışında (x > 860) veya üstte gösterilir. "SPACE" etiketi çubuğun üstüne alınır. Kabul: 6 ekranda `balon ∩ metin = 0`.

### VP-15 — Geliştirici/test artığı metinler · **P0** · `YIP-2` / `RP-2`
- **Ekran/lar:** `02_character`, `02c_character_attributes`, `12_report`.
- **Sorun:** `Unnamed "?"` (x 658–760, y 268–290); `Smoke Tester "Smoke"` (x 470–860, y 272–294); `Milestones: first_venue, first_renovation, first_staff` (x 516–968, y 596–618).
- **Somut çözüm:** İsim alanı boşsa "Boss" / rastgele üretilmiş gerçek ad (ör. "Lucky Tony") göster; `AutoPlaySmokeDriver` adını yalnızca debug modda yaz veya sabit bir oyun içi isim kullan; milestone ID'lerini `MilestoneDefinitions` görünen adlarla değiştir ("First Venue", "First Renovation", "First Staff") — 12_report sağ sütunundaki MILESTONES listesine.

### VP-16 — Karakter yaratma: adım tekrarı, kırpık swatch, kontrast · **P0** · `YIP-2`
- **Ekran/lar:** `02_character`, `02b_character_randomize`, `02c_character_attributes`.
- **Sorun:** "Step 2 of 5 — Appearance" iki kez (y 205–230 ve 235–258); swatch etiketleri `Lig…`/`Me…`/`Da…` (52 px buton); aktif açık swatch metni krem → 1,29:1, orta 2,08:1.
- **Somut çözüm:**
  - `CharacterCreationPanel`: başlık satırı yalnız adım adı ("Appearance"), `StepIndicatorText` yalnız `[x][>][ ][ ][ ] Step 2 of 5`; ikinci tekrarı kaldır (tek satır, 22 px).
  - Swatch butonları **84×48 px**, aralarında 8 px; etiketler tam: "Light", "Medium", "Dark", 20 px Bold.
  - Metin rengi her swatch için sabit **koyu `#1E2B3A`** (açık `#F2C9A0` üstünde 9,0:1; orta `#CF9A5F` üstünde 5,0:1; koyu `#8D5A33` üstünde 2,4:1 → koyu swatch'ta krem `#F2EBD1` ile 4,83:1). Seçili swatch'ta 3 px altın çerçeve `#F6C34E` + ✓, metin rengi değişmez.
  - Test: swatch metni `preferredWidth` ≤ 84−12 px; sınır kutusu taşması 0.

### VP-17 — `chip_stack_10_a.png` hâlâ `STR-008` placeholder · **P0** · `P8-06` → `P6/P8 entegrasyonu`
- **Ekran/lar:** `03_street_hand`, `05_street_minitable_hilo`, `05b`, `05c`, `05d`, `08_minigame`, `13`, `14`.
- **Sorun:** Dosya 9 KB, 512×512, `cornerA=255`, opak `#E6E6E6`, `STR-008` plakası, `fill=100%`. P6 paketi 25/50/100'ü değiştirdi, 10'u atladı.
- **Somut çözüm:** P8-06 ile mavi `#4A6FA5` 10'luk fiş yığını üretilir (25/50/100 ile aynı perspektif, şeffaf, %40–47 doluluk, plaka yok); `Generated/chip_stack_10_a.png` üzerine yazılır; `.meta` sprite ayarı korunur. Kabul: `cornerA=0`, `#E6E6E6` bileşeni 0, karede `STR-` yok.

---

## 2. P1 maddeleri (r6'da beklenen)

### VP-18 — Karakter yaratma R-11 kompozisyonu · **P1** · `RP-2`
- **Ekran/lar:** `02_character`, `02b`, `02c`.
- **Sorun:** Panel 1120×840 @(400,120); içerik üst %60; alt ~215–250 px boş; önizleme düz `#242434` kutu (1000–1500, 298–628); butonlar düz kahve (y 890–950); R-11'deki üç sütun + altın podyum + spotlight + krem APPEARANCE/ATTRIBUTES kartları + altın `START GAME →` yok.
- **Somut çözüm:** R-11 düzeni: sol krem `APPEARANCE` kartı (x 40–330; Hair/Face/Outfit/Hat/Glasses satırları + renk noktaları), orta podyum (ahşap/altın elips 340×90, üstünde chibi 240 px, arkada radyal spotlight), sağ `IDENTITY` + `ATTRIBUTES` krem kartları, sağ alt altın `NEXT →` 220×56 + krem `BACK` 150×56. Panel yüksekliği içerikle eşit (840 → ~760) veya içerik dikey ortalanır; alt boşluk < 80 px. Önizleme zemini koyu slate `#1E2B3A` düz kutu değil, yumuşak spot ışığı gradyanı.

### VP-19 — `UiTheme` açık krem + navy modal değerleri · **P1** · `RP-2`
- **Tüm ekranlar:** `UiTheme.cs` şu an `PanelColor=(0.086,0.075,0.180)`, `PanelSpriteKey="ui_panel_frame_ai_dark"`, `PanelTint=(0.32,0.28,0.52)`, `ButtonSolidColor=(0.55,0.40,0.10)`. Yeni değerler VP-07'deki tablo; `MakeButton` altın birincil (`ui_button_ai_a`, koyu metin `#291F2E`), `Secondary` krem `#F4F1E8` + 2 px `#C9BFA8`, `Success` `#4AB16C` + `#1E2B3A`, `Danger` `#B8413A` + `#F4F1E8`, `Ghost` altın metin. `PanelVariant.Cream/Navy/Paper`. `PanelTint` kaldırılır. Modal başlık şeridi `#162132` 40 px + 2 px altın `#C9A45C` çerçeve.

### VP-20 — Mekân kalabalığı + temas/ayak gölgesi · **P1** · `RP-1` + `RP-5`
- **Ekran/lar:** `06_venue_night`, `06b`, `09_venue_plan`, `10_venue_night_crowd`, `11_event`.
- **Sorun:** `10` karesinde yalnız 2 chibi (455–510, 480–565 ve 835–870, 545–595); masada oturan müşteri/krupiye yok; ayak gölgesi yok; 4 müşteri servis edildiği raporla çelişiyor gibi görünüyor.
- **Somut çözüm:** `VenueCrowdPlanner`'a ambient roller: tier1 minimum **8–12 chibi** (2–3 masada krupiye + 2–3 müşteri, bar 2–3, giriş 1–2, güvenlik/temizlik); chibi boyu 0.95 → **1.05–1.15 wu** (ekranda 86–94 px); her karakterin altına yumuşak elips gölge (0.5 alpha, genişlik 0.45 wu, sortingOrder karakter−1); oturan müşteriler `chr_customer_*_sit_01` (P8-07/21 sonrası) sandalyede. Kabul: ekran görüntüsünde ≥8 chibi, en az 1 masada 3 kişi.

### VP-21 — Hız çubuğu ve bağlamsız kontroller · **P1** · `YIP-3` + `RP-2`
- **Ekran/lar:** `06_venue_night`, `06b`, `09_venue_plan`, `10`, `11` ("3x 3x", "50s/42s/45s"); `08_citymap`, `08b` (hız 1x/2x/3x + Tables); sokak kareleri (Tables + altta yarı kesik hız butonları).
- **Sorun:** Hız çubuğunda seçili "3x" iki kez görünüyor (x 1590–1665, y 1015–1053) + sağda gereksiz saniye sayacı; sokak/CityMap'te hız ve Tables anlamsız/işlevsiz.
- **Somut çözüm:** Hız kapsülü 287×56: `II`, `1x`, `2x`, `3x`, saat ikonu — seçili yeşil kapsül (tek "3x"); ham saniye sayacı kaldırılır veya `NIGHT 42` saat ikonuna devredilir. Sokak ve CityMap sahnelerinde `SpeedBar` ve `Tables` **gizlenir** (`HudController` sahne modu), `End night`/`NightPanel` sağ altta kalır. Kabul: çift "3x" yok, sokakta hız butonu yok.

### VP-22 — Sokak vurgu/marker ve balon konumu · **P1** · `RP-5` + `RP-2`
- **Ekran/lar:** `03_tutorial`, `04_street_scene`, `07_hud_goal`, `03_street_hand`.
- **Sorun:** Sokakta hedef noktalar için sıcak ışık havuzu/işaret yok (R-18'de lamba havuzu + "PLAY HI-LO" altın balonu); Necmi balonu (24,832)-(844,1056) sahnenin sol altını kapatıyor.
- **Somut çözüm:** Noktalara 1 sıcak point light + `ui_glow_radial_a` 220 px; seçili noktaya altın kapsül balon ("PLAY HI-LO", `#FFEBC4`, 18 px Bold `#1E2B3A`) — tutorial balonu açıkken alanın sol altına değil, üst-orta boşluğa (x 260–1080, y 100–... HUD altı) veya karşı köşeye taşınır; kabul: balon hiçbir prop/etiketin üstünde değil.

### VP-23 — Modal arkasındaki HUD/etiketlerin kesik görünmesi · **P1** · `RP-2`
- **Ekran/lar:** `06_street_report` ("Result" x 408–475, y 555–578; hedef paneli x=480'de kesik), `12_report` (Plan panel metinleri x=1440'ta kesik), `03_street_hand`, `08_minigame`, `13`, `14`.
- **Sorun:** Modal açıkken arka plandaki paneller/etiketler kısmen görünüp modal kenarında kesiliyor; R-09'da modal arkası yalnızca karartılmış sahne.
- **Somut çözüm:** Modal açılırken `GoalsPanel`, `PlanPanel`, `TooltipPanel`, sokak etiketleri ve alt paneller **gizlenir** (veya tam ekran %65 karartma + blur-altı; kenarda yarım metin kalmaz). `AddModalDim` sonrası sıralama: dim → modal → HUD (istersen dim'li) → tutorial (en altta, VP-02). Kabul: modal dışında yarım metin yok.

### VP-24 — Rulet görselleri (P7) gelene kadar geçici çark · **P1** · `RP-3` + `P7`
- **Ekran:** `13_minigame_roulette`.
- **Sorun:** 128 px kod çarkı (584,642)-(712,770) + koyu kare zemin; soluk mavi kart arkası 66×122 (442–508, 642–764).
- **Somut çözüm:** `ART-MG-01 ui_roulette_wheel_ai_a` (1024×1024) ve `ART-MG-02 ui_roulette_felt_a` gelene kadar: kod çarkı en az 260 px, kare zemin kaldırılmış (şeffaf çizim), kırmızı/siyah cepler 18–24 segment, `#265F3E` çuha paneli; kart arkası `card_back_ai_a`. Kabul: çark ≥260 px, alan dolu, sonuç satırı okunur (VP-02).

### VP-25 — Kart yüzü/arkası (ART-CRD-01) · **P1** · `P7` + `RP-3`
- **Ekran/lar:** `03_street_hand`, `08_minigame`, `13`, `14`.
- **Sorun:** Kenney 64×64 kart 120×160'a büyütülmüş, piller ters/yanlış okunuyor; kart arkası bazı yerlerde `card_back_ai_a` (08_minigame solda görünen `7♦` Kenney) bazı yerlerde soluk mavi placeholder.
- **Somut çözüm:** P7 `card_faces_ai_sheet_a.png` (ART-CRD-01) gelince 13×4 atlas bağlanır; gelene kadar kart arkası her yerde `card_back_ai_a`; kart ön yüzleri en az 128×180, piller doğru yönde, "6 of spades" 6 pik. Kabul: ekranda 64 px kart sprite'ı yok.

### VP-26 — P8 görsel revizyonları · **P1** · `P8`
- **Ekran/lar:** Tümü (02b, 03_tutorial, 04, 05d, 06/09/10, 08).
- **Sorun:** Audit §5'teki 24 madde (oyuncu katmanları boyamalı + `hair_03`; P6 sokak prop'ları doluluk/stil; `itm_shell_cup_a`; oturan müşteriler; Haydar/Necmi portreleri; kanepe 7 dosya; avize ucuz/lüks; lavabo; kamera; saray bar; neon tabela; saat çerçeveleme; `roulette_mini_wheel_a`; boyamalı 4 eşya).
- **Somut çözüm:** `ART_SUITABILITY_AUDIT.md` §5 P8-01…P8-24 maddeleri `docs/ART_REQUESTS.md`'ye P8 bölümü olarak eklenir; üretim teslimi `Generated/` üzerine aynı adla yazılır; her dosya kapıda `cornerA=0`, `fill ≥ %60–75`, `dark ≥ %8–10` (kontur) ile doğrulanır.

### VP-27 — Eşya ölçeği/çerçeveleme normalizasyonu · **P1** · `RP-1` + `P8-24`
- **Ekran/lar:** Mekân ekranları (06, 09, 10, 11), sokak (proplar), minigame çip rayı.
- **Sorun:** 122 `itm_*` dosyasında doluluk medyanı %1,7, 119/122 <%10; bbox genişlik medyanı %16,6; sandalye %0,8, masa %6,6 (8× fark).
- **Somut çözüm:** Reframe aracı: her sprite'ın alfa bbox'ı kırpılıp içerik tuvalin **%72–78'ini** dolduracak şekilde yeniden çerçevelenir (kaynak yedekli); `ItemsPixelsPerUnit` 128 → **320** (veya hedef görünür boyut tablosu: masa 150–170 px, slot 55–75×90–110 px, bar 120–150 px, chibi 82–110 px). Aynı türün tüm kalite/tema varyantları aynı bbox oranında. Kabul: `VisualAssetLinter` doluluk ≥ %0,70 (rom_* ve sheet hariç); karede hiçbir eşya 100 px'lik hedefin altında/üstünde sıçramıyor.

### VP-28 — P6/P3f/P4f/P5f sonrası yeni kare turu ve sahibe gösterim · **P1** · `YIP-6`
- **Ekran/lar:** Tüm 25 ekran.
- **Sorun:** r5 kareleri 23:33 P6 merge'inden önce alındı; P6 gerçek sokak görselleri hiçbir karede görülmüyor.
- **Somut çözüm:** Ortam sahibi/QA: `git rev-parse HEAD`, Rebuild All Scenes, 25 kare (1920×1080, tekil md5), `VISUAL_GATE.md` uygulanır; kapıdan geçmeyenlere `_ESKI` + kırmızı şerit. Sahibe yalnız GEÇTİ veya "ESKİ/EKSİK — KAPIDAN GEÇMEDİ" etiketli kareler gider.

---

## 3. P2 maddeleri (cila)

| VP | Ekran | Sorun | Somut çözüm | Sahip |
|---|---|---|---|---|
| VP-29 | `08_citymap`, `08b` | "CITY MAP" başlığı serif-bold, Limelight değil; "Back" butonu (1320–1540, 795–855) detay kartının altında yüzen kahve dikdörtgen | Başlık R-04 gibi sol üstte 34 px Bold; `Back`/`RETURN TO CASINO` sağ alt sütun içinde hizalı, altın/krem kapsül | RP-4 |
| VP-30 | `02_character`, `02b` | Önizleme zemini düz `#242434` kutu (1000–1500, 298–628) panelden keskin dikdörtgenle ayrılıyor | Zemin `#1E2B3A` + hafif vinyet/spotlight; kutu kenarlığı 1 px `#2E3D52`; karakter altına podyum gölgesi | RP-2 |
| VP-31 | `06_street_report`, `12_report`, `08`, mini oyunlar | Modallar düz koyu `#161622`, altın çerçeve/başlık bandı yok | `ui_panel_frame_ai_dark` 9-slice + başlık şeridi `#162132` + 2 px `#C9A45C`; krem metin `#EAF0F4` | RP-2 |
| VP-32 | `01_mainmenu`, `09_continue` | Pasif "Continue" aktif "New Game" ile birebir aynı | `ButtonDisabledColor` %45 gri + krem metin değil soluk metin; kilitliyse tıklanamaz | RP-2 |
| VP-33 | `06/09/10/11`, `08`, `13`, `14`, `05b` | "50s/42s/45s/40s/39s" ve "Held" gibi test/sayaç metinleri | Sayaçlar kaldırılır veya `NIGHT 42` saatine bağlanır; "Held" yalnız gerçekten duraklatıldıysa | RP-2 / RP-3 |
| VP-34 | `06b/11_event`, `10_venue` | Olay pini/EVENT LOG kartı ve `PAUSED` etiketi yok (R-15) | Sol üst krem `EVENT LOG` kartı (26,128 altı, 24 px Bold başlık, 18 px satırlar), sahnede yuvarlak olay pini 56 px; sağ alt kırmızı `PAUSED` etiketi | RP-5 |

---

## 4. Kapıya giriş için r6 kontrol listesi (kısa)

- [ ] `chip_stack_10_a` gerçek mi (`cornerA=0`, `STR-` yok)?
- [ ] Sokak karelerinde `#E6E6E6` bileşeni >2.000 px = 0 mı? `STR-001…012` yok mu?
- [ ] Tutorial ipucu sınır kutusu Skip/Got it butonlarıyla kesişmiyor mu (0 px²), font ≥22 px mi?
- [ ] Mini oyun/rapor/citymap karelerinde balon hiçbir metin/ikonun üstünde değil mi?
- [ ] Rapor modallarında zemin doluluğu ≤ %60, en az 3 bölge var mı? Ham ID yok mu?
- [ ] CityMap pin etiketlerinde kesişim 0 px², kesik kelime yok mu? Harita ekranın ≥ %65 genişliğinde mi?
- [ ] Hedef paneli metinleri panel içinde mi (taşma 0 px)?
- [ ] Ana menüde illüstrasyon + logo + krem/altın buton var mı, tek renk oranı < %45 mi?
- [ ] Hiçbir kare tekrar değil mi (25 tekil md5)?
- [ ] Tüm kareler aynı commit'ten mi, `hash.txt` + `_gate/` klasörü hazır mı?
- [ ] P8'e giden dosyalar için `docs/ART_REQUESTS.md` P8 bölümü açıldı mı?

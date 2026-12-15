# House Edge — Yeni Sanatın Oyunda Duruşu (ART_INSCENE_AUDIT r8)

> Tarih: 15 Aralık 2026 · Taban: `origin/main` @ `08fca1b` · Kareler: `references/out/onizleme/r8/` = `%TEMP%\opencode\qa8\screens\` (35 PNG)
> Soru: **P6 sokak seti, P3/P4/P5 eşyaları/odaları, oyuncu katmanları ve gazete şablonu r8 karelerinde sahnede nasıl duruyor? Eski placeholder kaldı mı?**
> Yöntem: Kareler tam çözünürlük kırpmalarla (`%TEMP%\opencode\vis8\crops\`) açılıp bakıldı; `Assets/_Project/Art/Generated` dosyaları Pillow ile ölçüldü (çözünürlük, cornerA, bbox %, doluluk %); önceki denetim: `docs/qa/ART_INSCENE_AUDIT_r7.md`, `docs/qa/ART_SUITABILITY_AUDIT.md`. **Görünmeyen dosya/eşya için "sahnede görülemedi" denildi.**
> İlgili: `docs/qa/VISUAL_GATE_r8.md`, `docs/qa/VISUAL_PUNCHLIST_r8.md` (VP8-14, 15, 28, 29, 30, 31, 32, 40), `docs/ART_REQUESTS.md` (P8/P7 istekleri).

---

## 0. Özet — hangi sanat hangi karede gerçekten göründü?

| Sanat grubu | r8'de göründüğü kareler | Sahnede durum |
|---|---|---|
| **P6 sokak prop'ları** (`itm_street_*`) | `03_tutorial, 04_street_scene, 07_hud_goal` | **Yerleşim büyük ölçüde düzeldi:** tam kanama diorama, `hilo_case` sol ortada net (~160×130), `shell_box` sağ altta kaldırımda masa+3 fincan, `craps_wall` sağda artık 2. kat cephesinde değil, kaldırımda masa+duvar parçası olarak duruyor. **Zayıf kalan:** `highcard_lamp` hâlâ lamba direğindeki küçük yeşil tabela (~35×45 px, bbox %24×78, doluluk %7,2); `craps_wall` serbest duvar parçası binaya bağlı değil; etiket kapsülleri hâlâ prop'lardan geniş. |
| **P6 operatörler + Necmi** (`chr_operator_*`, `chr_kara_necmi_fullbody_teasing_a`) | `03, 04, 07` chibi; `03/04` Necmi portresi | **İyi:** Necmi ve 3 operatör/oyuncu **zeminde**, 4 prop'un başında; chibi ailesi (kalın kontur, düz ton, ~90 px) sokakla uyumlu. Necmi portresi diyalog kartında net. Bilinen not: tooltip/etiketler artık chibi'lerin üstünde değil. |
| **P6 kupa** (`itm_shell_cup_a`) | `05d_shell` | **İyileşti:** gri boya kovası gitti → kırmızı şeritli teneke fincan (3 eşit aralıkta). Hâlâ metalik gradyan + siyah yırtık/çizik; sahnede temas gölgesi yok. P8 revizyonu sürüyor. |
| **P6 fişler** (`chip_stack_25/50/100_a`, `chip_stack_10_a`) | `03_street_hand, 05, 05b, 05c, 05d` | 25/50/100 yuvarlak mavi/kırmızı/siyah fişler düzgün; **`chip_stack_10_a` hâlâ 512×512 cornerA=255, %100 dolu, `#E6E6E6` zemin + `STR-008` plakalı yeşil fiş** → `$10` düğmesi beyaz kare (P0, P8). `05`'te seçili fiş bomboş krem daire. |
| **P6 rulet çarkı** (`roulette_mini_wheel_a`, 1024×1024 %77×73, %48,9 dolu) | Yalnız `08b_citymap_relocate`'te kod çizimi çark; `13_minigame_roulette` boş | **Hâlâ kullanılmıyor.** Host boş içerikte P6 dosyası devrede değil; `08b`'deki çark `VisualMiniGameViews` kod çarkı ve `LAST NUMBERS` içinde 100×100 beyaz kare var. |
| **P3f/P4f/P5f eşyaları + oda** | `06_venue_night, 10_venue_night_crowd, 25_tier2_night, 26_tier3_night, 09_venue_plan, 15_placement_ghost, 12_report, 22_cutscene` | **İlk kez oyun içi odada görünür:** Tier1 ahşap zemin + duvar sıvaları + 1 sandık; Tier2 mor neon şeritler + rulet masası; Tier3 kırmızı lambri + 3 yeşil masa + chibiler. **Görünmeyenler:** bar tezgâhı, avize, lavabo, güvenlik kamerası, kanepe, slot sırası (25'te yok), VIP/sahne; ışık patlamaları ve açık PLAN paneli odayı/kadrajı maskeliyor. `12_report` arka planında katalog kartı eşyaları 28–45 px (kartın %4–8'i). |
| **Oyuncu katmanları** (`chr_player_*`) | `02_character, 02b, 02c, 16_wardrobe` önizleme | **Stil çatışması sürüyor (orta):** oranlar chibi'ye yakın (büyük kafa, kısa gövde) ama cilt/saç yumuşak gradyan + ince kontur; sokak chibileri kalın koyu kontur + düz iki ton. P8 `ART-P8-01` uygulanmamış (dosyalar r7'den aynı). |
| **Gazete şablonu** (`ui_newspaper_template`) | `20_newspaper` | Eski dosya `ui_newspaper_template.png` hâlâ `Art/Generated`'ta (1152×1536 **RGB**, cornerA=255, %0 şeffaf); `SceneBuilder.Modals.cs` artık `ui_newspaper_template_a` arıyor (yok → kod çizimi `PaperDecor`). Sahnedeki gazete krem tek sayfa ve metinler okunur; ancak masthead/manşette **çift baskı hayaleti** var (P7 + TMP gölge). |
| **Karakter/kart arkası/portreler** | `03_street_hand, 05b, 03/04` | `card_back_ai_a` 145×204 net, altın madalyon okunur; P6 kart yüzü 5♠ ~98×128 (R-13 170×236'nın %55'i, P7 `ART-CRD-01` bekliyor). Eski yarı gerçekçi portreler yok; Necmi chibi portresi iyi. |

---

## 1. P6 sokak seti — sahnede tek tek (r8)

### 1.1 `itm_street_hilo_case_a` (Hi-Lo çantası)
- **Dosya:** 1024×1024, cornerA=0, bbox %59×78, doluluk %26,3.
- **Sahnede:** `03/04/07` sol-orta `(680..850, 510..670)` açık ahşap çanta, yeşil çuha + iskambil kartları + yanında tebeşir tahtası; operatör chibi sağda `(860..910, 600..700)`. Etiket `Hi-Lo case` `(670..850, 705..745)` çantanın hemen altında. Tooltip artık `(890,360)-(1240,475)` koyu lacivert/altın ve chibi üstünde değil.
- **Hüküm:** **Kabul, iyi.** P8 notu (opsiyonel): sahnede %10 büyüt + sıcak rim ışık.

### 1.2 `itm_street_craps_wall_a` (Barbut duvarı + masa)
- **Dosya:** 1024×1024, cornerA=0, bbox %61×78, doluluk %27,6.
- **Sahnede:** `04` sağ üst `(1503..1640, 520..640)` tuğla duvar parçası + yeşil çuha masa + 2 zar; operatör `(1650..1705, 610..720)` kaldırımda.
- **Sorun:** r7'deki "ikinci kat cephesinde havada" hali **bitti** (zemine indi, masanın ayakları kaldırımda). Ancak duvar parçası binadan kopuk, kaldırımda serbest duran bir duvar dilimi gibi; masa ayakları altında temas gölgesi zayıf; perspektif binanın cephesiyle tam hizalı değil.
- **Paket:** `[ART-P8]` (VP8-30) — ya duvarı kaldır (yalnız katlanır barbut masası + 2 zar + gölge) ya binanın zemin katı duvarına bitişik tek parça yap; temas gölgesi. `[YENİ-2]` etiket kapsülü prop'a göre.

### 1.3 `itm_street_shell_box_a` (Üç kâğıt masası)
- **Dosya:** 1024×1024, cornerA=0, bbox %78×74, doluluk %20,8.
- **Sahnede:** `04` sağ alt `(1215..1385, 645..755)` katlanır masa + karton kutu + kâğıtlar + 3 küçük fincan; kupa operatörü `(1405..1455, 700..780)`; etiket `Shell box` `(1255..1415, 890..930)`.
- **Sorun:** Masa artık kaldırımda ve zemine oturuyor; üç fincan hâlâ küçük (~12–16 px) ve dağınık kutu/kâğıtlar odak çalıyor; `05d`'deki büyük kupalarla aynı tasarım değil.
- **Paket:** `[ART-P8]` — kutuyu/kâğıtları sadeleştir, 3 fincanı 28–34 px yap, `itm_shell_cup_a` tasarımıyla (kırmızı şerit) birleştir; `[YENİ-2]` etiket.

### 1.4 `itm_street_highcard_lamp_a` (Yüksek kart lambası)
- **Dosya:** 768×1024, cornerA=0, bbox **%24×78**, doluluk **%7,2** (katalogun en düşük dolgusu).
- **Sahnede:** `04` sol-üst `(487..522, 555..600)` lamba direğine asılmış yeşil tabela gibi ~35×45 px; hemen sağında operatör chibi `(565..620, 555..660)`. Etiket `High-card lamp` `(425..645, 635..675)` 220×40 px — prop'un ~5× genişliği.
- **Sorun:** "Lamba" okunmuyor; yeşil tabela/prop koyu gece paletinde kayboluyor. Sahnede duruş konumu doğru (direk yanında) ama siluet zayıf.
- **Paket:** `[ART-P8]` (VP8-30) — dosyayı reframe et (bbox ~%68×78), şişe yeşili abajur + sıcak ampul (36 px glow), düz iki ton + kalın kontur; sahnede 110×140 px hedef. `[YENİ-2]` etiketi prop genişliğine indir, hover'da altın `PLAY …` balonu.

### 1.5 P6 operatörler ve Necmi
- **Dosyalar:** `chr_operator_craps_01` (%61×82, %28,8), `chr_operator_shell_01` (%47×82, %26,4), `chr_operator_hilo_*`/oyuncu chibileri, `chr_kara_necmi_fullbody_teasing_a` (%52×82, %29,0).
- **Sahnede:** Necmi `(985..1045, 585..695)` meydanın ortasında **zeminde** + etiketi `(915..1115, 515..560)` üstünde; barbutçu `(1650..1705, 610..720)` sağda; shell operatörü `(1405..1455, 700..780)`; Hi-Lo operatörü `(860..910, 600..700)`; High-card operatörü `(565..620, 555..660)`.
- **Hüküm:** **Çizim + ölçek + duruş iyi** (r7'nin "duvarda asılı Necmi" hatası kapandı). Yüz ifadeleri 90 px'te seçiliyor; chibiler gece tintinde biraz koyu (rim ışık opsiyonel). Ölçek: 90–110 px aralığında, birbirine yakın.
- **Paket:** `[ART-P9]` (P2) opsiyonel rim ışık + 2 karelik idle/tepki; `[YENİ-2]` her masa başına 1 operatör + 2 oyuncu (şu an 4 chibi toplam; R-18'de 4 chibi bir masada).

### 1.6 `05d_shell` kupaları
- **Dosya:** `itm_shell_cup_a.png` 512×512, cornerA=0, bbox %64×78, doluluk %33,9; çizim: kırmızı şeritli gri teneke fincan + sol yanda siyah yırtık/çizik, metalik gradyan.
- **Sahnede:** 3 kupa `(642..752, 342..464)`, `(927..1037, 342..464)`, `(1212..1322, 342..464)`; yeşil çuha düz dikdörtgen; altlarında gölge/oturma izi yok.
- **Hüküm:** r7'deki "gri boya kovası" **iyileşti**; hâlâ "teneke kutu" hissi ve siyah sıçrama stil sayfasına aykırı.
- **Paket:** `[ART-P8]` (VP8-29) — mat krem/kırmızı deri fincan, iki ton + 4 px koyu kontur, highlight/sıçrama yok; sahnede altına 96×20 elips gölge (`StreetMiniTableView`).

### 1.7 Işık ve etiketlerin P6 sanatına etkisi
- Sokakta aşırı poz **kapandı**: `03/04/07` L=61,4–61,5, flat %36, oda içi gibi beyaz delik yok; sıcak lamba havuzu dengeli, prop detayları okunuyor.
- Etiket kapsülleri hâlâ büyük: `High-card lamp` 220×40, `Kara Necmi` 200×45, `Hi-Lo case` 180×40, `Shell box` 160×40 — prop'lar 100–160 px iken kapsüller neredeyse onlar kadar; R-18'deki altın `PLAY HI-LO` balonu yok. `[YENİ-2]` VP8-26.

---

## 2. P3/P4/P5 eşyaları ve mekân — r8'de ilk kez sahnede

- **Görünenler (oyun içi oda):**
  - **Tier1 (`06, 10, 09, 15, 12, 22` illüstrasyonu):** ahşap zemin/duvar sıvaları, kapı, 1 sandık (`06` sol), az sayıda chibi; `22_cutscene` illüstrasyonunda bar tezgâhı + şişe rafı + 4 bar taburesi + 6 ampul + yeşil masa + kırmızı halı + 10 chibi net çizilmiş (ama bu bir illüstrasyon, oyun içi oda değil).
  - **Tier2 (`25`):** mor neon şeritli çok odalı duvarlar, 1 rulet masası + chibi, mor sis bulutları; başka eşya seçilemiyor.
  - **Tier3 (`26`):** kırmızı lambri duvarlar, altın detaylar, 3 yeşil oyun masası (üzerinde kart/ızgara çizgileri), ~14 chibi; `EVENT LOG · Jackpot`. Avize/sahne/bar/kanepe yok; duvardaki 3 altın "top" ışık sprite'ı, avize değil.
- **Görünmeyen / kanıtsız kalanlar:** bar tezgâhı (oyun içi), avizeler, lavabolar, güvenlik kamerası, kanepe setleri, slot sırası (Tier2/Tier3), VIP cam oda, sahne/piyano, TV bahis köşesi, neon tabela, halı yolları — hiçbiri r8 oyun içi karede görünmüyor (ya duvar arkasında/kadraj dışında ya yerleştirilmemiş ya ışık/PLAN paneli altında). Bu dosyalar için **sahnede hüküm verilmedi.**
- **Kadraj sorunu:** Oda ekranı doldurup kenarlardan taşıyor (Tier1 sol/alt/üst kesik, sağ %27 PLAN paneli altında); R-17/R-16/R-20 referanslarındaki gibi çevresinde slate nefes payı yok. Kamera `orthographicSize` büyütülmeli, oda ekran genişliğinin ~%70'i olmalı `[FIX-7]` VP8-32.
- **Katalog kartındaki eşya izleri:** `12_report` arkası ve `09/15/06/10/25/26` PLAN panelinde 4 kart: `Hi-Lo Table`, `Street Craps Table`, `Slot Machine`, `Wheel of Fortune` ikonları 28–50 px, 236×124 beyaz alanın %4–8'i. `[ART-P8]` reframe (VP8-28) + `[FIX-7]` kod zoom.
- **P9 revizyon listesi (r7'den devam, sahnede hâlâ görülemedi):** `itm_chandelier_cheap_a` (bozuk asimetrik), `itm_chandelier_luxury_a` (kontursuz), `itm_toilet_sink_*`/`itm_security_camera_*` (hayalet gibi), `itm_bar_counter_palace_a` (2× yüksek kutu), `itm_sofa_set_*` (iki çizim nesli), `chr_customer_*_sit_01` (ayaktaki karşılıklarıyla aynı karakter değil; ayrıca karelerde oturan müşteri yok), `chr_customer_whale_sit_01` ve `map_pin_locked_a` eksik. Tier3 eşyaları görünür olunca yeniden ölçülmeli.

---

## 3. Oyuncu karakteri ve stil uyumu

- **Sahnede:** `02_character` (erkek, beyaz tişört + kot), `02b` (aynı erkek takım elbiseli — randomize sonrası), `02c` (Lucky Tony, takım elbiseli), `16_wardrobe` önizlemesi (takım elbiseli).
- **İyi:** Oranlar chibi'ye yaklaşmış (kafa ~%42, kısa gövde, koyu gözler); podyum altın tek disk + arka sıcak spotlight glow; krem kart/podyum kompozisyonu R-11'e yakın. BOSS PROFILE kartı artık dolu (BUILD YOUR LOOK / STARTING ATTRIBUTES açıklamaları + ipucu kutusu).
- **Sorun:** Hâlâ yumuşak gradyanlı cilt/saç + ince kontur + hava fırçası gölge; sokak chibileri ve `22_cutscene` chibileri kalın koyu kontur + düz iki ton. `chr_player_m_body_base` 768×1024 bbox %47×81 doluluk %26,3; `hair_03` ince taralı sarı saç değil, koyu hacimli saç (eski "kask" hissi azalmış ama dosya aynı). Takım elbise (siyah ceket, kırmızı kravat, beyaz gömlek) ve beyaz tişört/kot dışında seçenek yok (R-11'de saç 4 stil, şapka, gözlük, 4 gömlek/ceket).
- **Hüküm:** Çizim kalitesi iyi, **aile uyumu orta** — yan yana konunca oyuncu chibi'si sokak chibilerinden bir ton "yumuşak/boyalı" duruyor. `[ART-P8]` `ART-P8-01` (17 katman: düz iki ton + 4 px `#2B1B35` kontur + kafa %42–45, `hair_03` yeniden, yüz nokta göz/kaş); `[FIX-8]` VP8-08/20 (kesik değer, taşan kutu, NAME alanı, origin kartları).

---

## 4. Eski placeholder / artık kalanlar

| Öğe | Dosya | Nerede (kare, konum) | Durum | Paket |
|---|---|---|---|---|
| `chip_stack_10_a` | `Art/Generated/chip_stack_10_a.png` 512×512 **cornerA=255**, bbox %100×100, doluluk %100, `STR-008` + yeşil fiş | `03_street_hand, 05, 05b, 05c, 05d` bet rayı `$10` düğmesi: beyaz kare ikon `(735..795, 620..680)` | **Hâlâ opak placeholder** (P8 teslim edilmedi; r7 ile aynı dosya) | `[ART-P8]` VP8-15 |
| `LAST NUMBERS` saf beyaz kare | `VisualMiniGameViews` rulet `LastNumbersPanel` (asset değil, kod) | `08b_citymap_relocate` `(1485,464)-(1585,564)` **10.000 px >244**; diğer 10 karede (06/09/10/15/16/17/25/26) yok | **Kısmen kapandı** — 1 karede sürüyor | `[FIX-6]` VP8-02 |
| Mini oyun içerik alanı boş | `VisualMiniGameViews`/`MiniGamePlayerHost` | `08_minigame, 13` %99,4 kahve; `14, 08c` %99,9 mor; `Max $0` | **Kod placeholder'ı** (4 kare) | `[FIX-6]` VP8-01 |
| `itm_shell_cup_a` | 512×512 cornerA=0, %64×78, %33,9 | `05d_shell` 3 kırmızı şeritli teneke fincan; siyah yırtık + metalik highlight, gölge yok | Çizim iyileşti, stil revizyonu sürüyor | `[ART-P8]` VP8-29 |
| `itm_street_highcard_lamp_a` | 768×1024, bbox %24×78, doluluk %7,2 | `03/04/07` lamba direği yanında ~35×45 px yeşil tabela | Çizim/doluluk zayıf | `[ART-P8]` VP8-30 |
| `itm_street_craps_wall_a` | 1024×1024, %61×78, %27,6 | `04` sağda kaldırımda serbest duvar + masa | İkinci kat hatası gitti; serbest duvar sürüyor | `[ART-P8]` VP8-30 |
| `ui_newspaper_template` | `ui_newspaper_template.png` 1152×1536 **RGB**, cornerA=255, %0 şeffaf, 1,22 MB | `20_newspaper`'da kod çizimi kullanılıyor; eski dosya `Art/Generated`'ta duruyor; `ui_newspaper_template_a` **yok** | **Artık build zincirinde değil** (SceneBuilder `_a` arıyor, yok); ama asset repoda + sahnede masthead/manşet çift baskı hayaleti sürüyor | `[ART-P7]` VP8-14/40 |
| `roulette_mini_wheel_a` | 1024×1024, %77×73, %48,9 dolu | `13`'te yok (host boş); `08b`'de kod çizimi çark | **Hâlâ kullanılmıyor** | `[FIX-6]`/`[ART-P8]` VP8-01 |
| `03_street_hand` 5♠ kart yüzü | P6/P7 kart sprite | `(684..782, 336..464)` 98×128 px; nokta pip, düşük çözünürlük | Küçük; P7 `ART-CRD-01` yok | `[ART-P7]`/`[FIX-6]` VP8-27 |
| `chr_player_*` 17 katman | `Art/Generated/chr_player_*` | `02/02b/02c/16` önizleme | Stil çatışması (AUDIT #23) | `[ART-P8]` VP8-31 |
| Eski `STR-001…004, 012` sokak plakaları | P6 yeni dosyalar | `03/04/07` | **Yok — temiz** ✓ | — |
| Eski `STR-008` fiş (25/50/100) | `chip_stack_25/50/100_a` | `03_street_hand, 05*` | **Yok — temiz** ✓ | — |
| Yarı gerçekçi Necmi/Haydar portreleri | `chr_kara_necmi_portrait_*` | `03/04` diyalog | **Chibi portre — temiz** ✓ | — |
| `Smoke`/`Smoke Tester`/`Unnamed`/`Smoke Club` | sürücü/test verisi (sanat değil) | `02` `No name yet`, `02c` `Lucky Tony "Tony" … Harbor Lounge`, `08/18/23/24` `Lucky Tony / Tony` | **Temiz** ✓ (sadece `chip_stack_10` içindeki `STR-008` kaldı) | — |
| Oturan müşteri sprite'ları | `chr_customer_*_sit_01` | `06/25/26` gecede oturan yok, tüm chibiler ayakta | Sahnede oturma kanıtı yok | `[FIX-7]` VP8-18 / `[ART-P8]` |
| P3/P4/P5 eşyaları | `itm_bar_*`, `itm_chandelier_*`, `itm_sofa_*`, `itm_toilet_sink_*`, `itm_security_camera_*` | `06/10/25/26` oyun içi odada görünmüyor; `22` illüstrasyonunda bar/ampuller var | Sahnede denetlenemedi | `[FIX-7]` VP8-32 / `[ART-P9]` |

---

## 5. P7 / P8 / P9 revizyon notları (sanatçı için tek sayfa)

| Dosya / iş | Şu an sahnede | İstenen | Paket | Öncelik |
|---|---|---|---|---|
| `chip_stack_10_a` | Opak E6 zemin + `STR-008`, %100 dolu; `$10` beyaz kare | Mavi `#4A6FA5` 10'luk fiş yığını, 512×512 şeffaf (cornerA=0), bbox %62×78, doluluk %38–42; plaka yok | P8 (`ART-P8-06`) | P0 |
| `ui_newspaper_template_a` | **Yok**; sahnede kod çizimi krem kâğıt + çift baskı hayaleti | 1152×1536 RGBA cornerA=0, krem `#EFE6CE` yalnız masthead/sütun çizgileri, basılı yazı/blok yok; eski `ui_newspaper_template.png` repodan çıksın | P7 (`ART-UI-09`) | P0 |
| `roulette_mini_wheel_a` | Host boş (13) / kod çarkı (08b) | Host rulet görünümüne bağla veya P7 `ui_roulette_wheel_ai_a` | P8/P7 + FIX-6 | P0 |
| `itm_street_highcard_lamp_a` | ~35×45 px yeşil tabela gibi | Bbox %68×78, yeşil abajur + sıcak ampul, düz iki ton + 4 px kontur; sahnede 110×140 px | P8 | P1 |
| `itm_street_craps_wall_a` | Kaldırımda serbest duvar + masa | Duvarı kaldır (masa + 2 zar + gölge) veya bina zemin katına bitişik; doluluk %45–50 | P8 | P1 |
| `itm_shell_cup_a` | Kırmızı şeritli metalik teneke + siyah yırtık; gölgesiz | Mat krem/kırmızı deri fincan, iki ton + 4 px `#2B1B14` kontur, highlight/sıçrama yok; sahnede 96×20 elips gölge | P8 | P1 |
| `itm_street_shell_box_a` | Dağınık kutu/kâğıt, 3 küçük fincan (12–16 px) | Sade masa + `itm_shell_cup_a` dilinde 3 belirgin fincan (28–34 px) + gölge | P8 | P1 |
| `itm_street_hilo_case_a` | Sahnede iyi (~160×130) | Dosya kabul; sahnede %10 büyüt + sıcak rim (opsiyonel) | P8 (not) | P2 |
| Eşya reframe (katalog + kart) | `Hi-Lo Table` 50×34, `Slot Machine` 28×54, `Wheel` 36×44; tuval doluluğu %5–27 | Tüm `itm_*` bbox %70–75, doluluk %35–45 + kartta kod zoom (%78) | P8 (`ART-P8-24`) + FIX-7 | P1 |
| `chr_player_*` (17 dosya) | Yumuşak gradyanlı anime chibi, ince kontur | Düz iki ton + 4 px `#2B1B35` kontur + kafa %42–45; `hair_03` yeniden; yüz nokta göz/kaş; ek kıyafet/şapka/gözlük | P8 (`ART-P8-01`) | P1 |
| Kart yüzleri (5♠ vb.) | 98×128 px düşük çözünürlüklü, nokta pip | 256×360 net kart yüzü, büyük köşe index; sahnede 160×210 | P7 (`ART-CRD-01`) | P1 |
| `itm_chandelier_cheap/luxury`, `itm_toilet_sink_*`, `itm_security_camera_*`, `itm_bar_counter_palace_a`, `itm_sofa_set_*`, `chr_customer_*_sit_01`, `chr_customer_whale_sit_01`, `map_pin_locked_a` | Sahnede görünmüyor (kadraj/PLAN/ışık) | Tier1-3 oda kamerası açıldıktan sonra sahnede yeniden denetle; oturan müşteri ayakta olanla aynı karakter olsun; eksikler üretilsin | P9 | P1 (r9) |
| Avize/aplik ışıkları | Tier3'te 3 dev altın disk; Tier1'de sarı bloom | Işık sprite'ları avize/aplik prop'una bağlı, alfa düşük, disk görünmez | P9 + FIX-7 | P1 |
| `chr_operator_*`, `chr_kara_necmi_*` | Uyumlu, zeminde; 90–110 px | Kabul; opsiyonel sıcak rim + 2 kare tepki | P9 | P2 |

**Tek cümle:** r8'de **yerleşim ve çizim** cephesinde en net kazanım P6 sokak seti (Necmi/operatörler zeminde, Hi-Lo/Shell/Craps kaldırımda, kupa teneke fincana döndü, gazete krem kâğıda geçti) ve P3/P4/P5 odalarının ilk kez görünmesi (Tier3 ~14 chibi ile en zengin); **kalan sanat borcu** `chip_stack_10_a` (`STR-008`, P8), gazete P7 `_a` şablonu + çift baskı, `highcard_lamp` reframe, oyuncu katmanlarının kalın kontur ailesine çekilmesi ve oyun içi odada görünmeyen bar/avize/kanepe/sahne eşyalarının kadraj açılınca doğrulanması.

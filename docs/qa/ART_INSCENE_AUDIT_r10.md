# House Edge — Sanatın Sahnede Duruşu (In-Scene Audit r10)

> Tarih: 15 Aralık 2026 · Dayanak: `%TEMP%\opencode\qa10\screens\*.png` (42 kare) · Taban: `origin/main` @ `f7ada85` · İlgili: `VISUAL_GATE_r10.md`, `VISUAL_PUNCHLIST_r10.md`, `ART_DIRECTION_REVIEW.md`, `ART_REQUESTS.md`
> Yöntem: Sahnede görünen her sanat öğesi (sokak prop'ları, mekân eşyaları, chibiler, kart/fiş, karar kartı illüstrasyonu) referanslarla (R-13/R-17/R-18/R-19/R-20/R-21) yan yana açıldı; kırpımlar tam çözünürlükte incelendi; asset ölçümleri Pillow + numpy ile alındı (boyut, byte, alfa, opaklık, opak bbox, doluluk %). Unity açılmadı; yalnız kareler ve asset dosyaları okundu. P7/P8/P9 teslimleri henüz repoda yok; FIX-17/18/19/20 çalışmaları bu commit'te değil.

---

## 0. Tek cümle

**Sahne r10'da görünür biçimde iyileşti** (gece PLAN kapandı, ışık/kalabalık oturdu, tier3 kırmızı halı, altın `PLAY` hapı, 10'lu kartlar, bouncer illüstrasyonu) **ama "sahnede sanat" hâlâ teslim paketlerine bağlı**: dekor kataloğu sahnede önizlenmiyor, oyuncu kalabalıkta kimliksiz, yüz kartları/As yarım, mekân eşya sprite'ları 512 tuvalde %0,6–5,6 dolu olduğu için kartta 19–45 px kalıyor. **P7 = malzeme (fiş, gazete), P8 = kart yüzleri/oyuncu katmanı/eşya reframe, P9 = anlatı illüstrasyonu.**

---

## 1. Sahnede ne var, ne yok (özet)

| Sahne | İyi duran | Sırıtan | Paket |
|---|---|---|---|
| `03_tutorial`, `04`, `07` (sokak) | Tam kanama plaza, 4 prop + 4 chibi + Necmi, sıcak lamba havuzu, krem etiket dili; `04`'te yeni altın `PLAY` hapı + Hi-Lo tooltip | Öğretici kartı gövdesi hiç çizilmiyor (yalnız gri ipucu); `High-card lamp` ~35×45 px; etiket kapsülleri prop'tan büyük; `PLAY` hapı "PLAY HI-LO" tam balon değil | **P9** (balon) + **P8** (prop ölçek) + **[FIX-17]** (TMP) |
| `03_street_hand`, `05`, `05b`, `05c`, `05d` | Temiz modal + X, yeşil çuha, altın çerçeve, mavi `$10` ikonu, A♠ kartı güzel, 3 kupa | `05` çuhasının %89,9'u yalın yeşil, ipucu yok; `$10` kod fallback'i (P7 placeholder 9.469 B); kupalar gölgesiz; `05b` talimat kutusu 220×214 tek satır | **P7** (fiş) + **P8** (kupa gölgesi) + **[YENİ-3]** |
| `06`, `10` (Tier1 gece) | PLAN kapalı + tam genişlik + altın `PLAN`; ~8–10 chibi, 2 yeşil masa + rulet/craps, sıcak ampul; 10'da kalabalık | Bar/avize/sahne yok; duvar arkası chibi yarı saydam sızıyor; öğretici kartı boş krem; 10'da masada oturan yok | **P8** (eşya/oturma) + **[FIX-17]** |
| `25`, `25b` (Tier2) | PLAN kapalı/açık düzeni; mor neon şeritler, ~8 chibi, 5 masa, `EVENT LOG: Fight Starting (20s)`; `25b` 4 kart + OPEN NIGHT | Bar/oturma/VIP yok, neon mobilyaya düşmüyor; alt orta zemin boş; boş öğretici + 3 satırlık toast (`25b`) | **P8** + **[FIX-17]** |
| `26`, `26b` (Tier3) | Kırmızı-altın baklava halı (mavi karo gitti ✓), kırmızı lambri, ~13 chibi, DECOR sekmesi 4 kart; `26` komiser portresi güçlü | `26` gece salonu değil karar kartı overlay'i; sahnede bar/avize/sahne yok; `TH` monogramı; Chandelier 31×45, Neon 69×74, Plant 19×27 px; "Tap to change the decor th…" ellipsis; boş öğretici + stale toast | **[FIX-20]** + **P9/P8** + **[FIX-17]** |
| `13/13b/14/14b/08c/08` (mini oyun) | Rulet RED etiketi okunur, 3 satır LAST NUMBERS, SPIN AGAIN; Hi-Lo 10♠ doğal; `14b` 10♥ pips; host chrome temiz | `14` K♥ ve `14b` A♠ boş krem (minik merkez glif), `Dealer: 05 + ?`; seçili fiş yok, `08c` SPIN düz sarı bar, alt bantlar boş | **P8** (yüz kartları) + **[YENİ-9]** + **[YENİ-3]** |
| `19`, `26` (karar kartı) | Gerçek illüstrasyon (bouncer / komiser portresi), altın çerçeve + vignette, S yok, PLAN/toast/HUD sızıntısı yok | `19` mevcut chibi+bgd montajı (P9 final değil); X düğmesi 33×33 koyu kutu, düşük kontrast | **P9** (final `dec_*`) + **[YENİ-11]** |

---

## 2. Bulgu A — P6 sokak eşyaları (03/04/07): `PLAY` geldi, ölçek ve gövde sorunu sürüyor

- **Kare kanıtı:** `03_tutorial`, `04_street_scene`, `07_hud_goal`: plaza tam kanama; 4 oyun noktası (`High-card lamp`, `Hi-Lo case`, `Barbut wall`, `Shell box`) + 4 chibi + Kara Necmi; yağmur çizgileri, sıcak ampul havuzu. `04`'te Hi-Lo hover tooltip'i + **altın `PLAY` hapı** (yeni) görünür; `04` MAD 7,68 (r9'a göre kart/ipucu değişimi).
- **Sırıtan:** (1) `High-card lamp` hâlâ ~35×45 px yeşil tabela; yanındaki `Hi-Lo case` / `Barbut wall` / `Shell box` krem kapsülleri (ör. `Hi-Lo case` 116×26 px) prop'un 3–4 katı. (2) `PLAY` hapı 64×28 px ve yalnız "PLAY"; R-18'de altın balon `PLAY HI-LO` + ikon. (3) **Öğretici kartı gövdesiz**: 860×226 kartta yalnız `Kara Necmi`, `GOT IT`, `SKIP TUTORIAL`, gri ipucu satırı; gövde dikdörtgeni 54.000 px birebir Cream100 (TMP `maxVisibleLines=0`, ayrıntı `VISUAL_GATE_r10.md` §5 / VP10-02).
- **Paket notu:** **P8:** `High-card lamp` 70×90 px'e büyüt veya masaya al; etiket kapsülü 24 px ikon + 14 px ad, prop altına 6 px pay. **P9:** altın `PLAY HI-LO` balonu (krem zemin, altın ok, 16–18 px bold, hover 0,15 sn fade) — 4 noktaya da. **[FIX-17]:** gövde görünürlüğü.

---

## 3. Bulgu B — Mekân eşyaları: bar/avize/sahne neden hâlâ yok? Tier3 önizleme 26b'de gerçekten göründü mü?

**Kısa cevap:** Hayır — `26b_tier3_plan` yalnız **DECOR kataloğunu** gösteriyor; sahnenin kendisinde bar, avize, sahne veya VIP halatı yok ve bir karta basmak sahada önizleme üretmiyor. Görünen "önizleme" 4 kart (Theme / Chandelier / Neon Sign / Plant) + arka planda kırmızı-altın halı ve 13 chibi.

- **Kare kanıtı:**
  - `06_venue_night`: PLAN kapalı, tam genişlik; 2 yeşil Hi-Lo/craps benzeri masa + kavisli rulet masası + yeşil craps masası; ~8 chibi; **bar tezgâhı, tabure, şişe rafı, avize, sahne yok.** Sağ alt odada duvar arkasında yarı saydam sarı şapkalı chibi sızıyor. (06b aynı sahnenin olay anı.)
  - `10_venue_night_crowd`: aynı oda + 2 ziyaretçi (~10 chibi, ayakta); bar/avize yok.
  - `25_tier2_night` / `25b_tier2_plan`: mor neon şeritler, ~8 chibi, 5 masa (3 farklı oyun), üstte küçük bir tezgâh + 1 figür; bar-şişe rafı, oturma köşesi, VIP yok; neon ışığı mobilyaya düşmüyor.
  - `26b_tier3_plan`: kırmızı-altın baklava desenli halı (r9'daki mavi-beyaz karo gitmiş ✓), kırmızı lambri/altın detay, 3 yeşil masa, ~13 chibi (bir kısmı duvar arkasından yarı saydam); **avize/bar/sahne yok.**
  - `26_tier3_night`: kare **"Commissioner Haydar and His Offer" karar kartı**; arka plan koyu, tier3 salonu yalnız konturlarla görünüyor. Bu kare tier3 gece görünümünün kanıtı değil.
- **Kök neden (kod + ölçüm):**
  1. Eşyalar katalogda var (`bar_counter`, `chandelier`, `stage_platform` vb. `ItemCatalogDefaults.cs`), `TierLightRig` bunları tanıyor; ancak tier layout'larında **varsayılan yerleştirilmiş değil**, PLAN ilk açılışta GAMES sekmesini açıyor.
  2. **Dekor kartları sahnede önizleme yapmıyor:** `PlanPanelController.cs:593-602` `DecorThemeCard` tıklaması yalnız `_selectedDecorTheme = NextDecorTheme(...)` + `RaiseStateChanged()`; `PlanPanelController.cs:735-740` yalnız bir sonraki satın almaya `themeArg` geçiriyor. Yani karta basmak sahada geçici bir avize/neon göstermiyor.
  3. **İkonlar minik:** kart `view.ResolveItemSprite(item.Id)` kullanıyor (`PlanPanelController.cs:625`). Asset ölçümleri:
     | Asset | Tuval | Dosya | Opak bbox | Doluluk |
     |---|---:|---:|---|---:|
     | `itm_chandelier_standard_a.png` | 512×512 | 11.066 B | 56×78 (x 227–282, y 222–300) | **%1,7** |
     | `itm_plant_standard_a.png` | 512×512 | 6.208 B | 36×46 (x 237–272, y 262–310) | **%0,6** |
     | `itm_neon_sign_standard_a.png` | 512×512 | 23.967 B | 120×131 | %5,6 |
     | `itm_bar_counter_standard_a.png` | 512×512 | 12.819 B | 103×78 | %3,1 |
     | `itm_stage_platform_standard_a.png` | 512×512 | 64.636 B | 272×182 | %17,7 |
     Buna karşılık **kullanılmayan** kart görselleri `ui_rp3_card_chandelier.png` (256×256, %58,1 dolu), `ui_rp3_card_plant.png` (%59,2), `ui_rp3_card_neon_sign.png` (%77,2), `ui_rp3_card_bar_counter.png` (%61,6) ve `ui_rp3_card_stage_platform.png` (%51,7) mevcut.
  4. **Ekranda ölçülen ikon boyutları (26b):** Theme `TH` monogramı **124×62 px**; Chandelier **31×45 px**; Neon Sign **69×74 px**; Plant **19×27 px** (kart görsel alanı 208×136). Açıklama `Tap to change the decor th…` ellipsis (32 karakterlik metin 208 px karta sığmıyor).
  5. `TH` monogramı sahte değil, **literal:** `PlanPanelController.cs:596` `view.AddItemCard("DecorThemeCard", null, "TH", themeLabel, …)` — sprite yok, monogram `"TH"` sabit.
- **Paket notu:**
  - **[FIX-20]:** `DecorThemeCard` için `ui_rp3_card_*` tema/ikon sprite'ı; `ResolveItemSprite` için `ui_rp3_card_<id>` fallback'i; açıklama wrap/ellipsis'siz; tier varsayılan dekor seti (Tier1 bar+2 tabure+2 ampul; Tier2 bar+oturma+neon; Tier3 bar+chandelier+stage+perde+VIP halatı) baştan yerleşik; karta basınca sahnede 0,15 sn hayalet önizleme.
  - **[P8]:** 512 tuvalleri sıkı kırpılmış 256×256'ya yeniden ihraç (doluluk ≥%55); `itm_stage_platform_*` zaten %18 ama 272×182 → kırpınca ~%70.
  - **[P9]:** `itm_stage_curtain_a` (1024×512) ve `itm_vip_rope_a` (512×512) büyük parçalar; `26` için karar kartı olmadan gerçek gece karesi (`[YENİ-13]`).

---

## 4. Bulgu C — Oyuncu katmanları (02/02b/02c sahnede var, gecede kimliksiz — P8)

- **Kare kanıtı:**
  - `02_character`: kahverengi saç + beyaz tişört + mavi pantolon, altın podyum, mor çerçeve — katmanlı önizleme çalışıyor.
  - `02b_character_randomize`: sarı saç + koyu ten + beyaz tişört (Jack Mercer "Velvet"); değerler 2/1/2.
  - `02c_character_attributes`: sarı saç + koyu ten (Lucky Tony "Tony"), kırmızı kravatlı takım **gardırop** önizlemesinde (`16`: Classic Charcoal Suit + kırmızı kravat + sarı saç).
  - Gece sahneleri: `10`'da sarı şapkalı/turkuaz gömlekli figürler, `25`'te aynı şapkalı figür, `26b`'de sarı şapkalı + 12 başka figür; **hiçbirinde altın rim, isim etiketi veya oyuncuya özgü silüet yok.** `26b`'de sarı şapkalı figür masanın dibinde ama kalabalıktan ayrışmıyor.
- **Asset durumu:** `chr_player_m/f_body_base`, `hair_01..04`, `outfit_01..02` katmanları repoda var (ör. `chr_player_f_outfit_02.png` 192.813 B; `chr_player_m_hair_04.png` 148.378 B; `chr_player_face_01..03.png` 19–23 KB). Yani malzeme var; gece prefab'ı `LayeredCharacterView` kullanmıyor, statik müşteri chibileri (`chr_customer_*`) dönüyor. Oturan varyantlar da mevcut (`chr_customer_gambler_sit_01.png`, `chr_customer_tourist_sit_01.png` — 206–207 KB) ama 06/10/25/26b'de oturan müşteri görünmüyor.
- **Neden sahneye oturmuyor:** Chibi stili tutarlı (kalın kontur, düz gölge) ama oyuncu NPC ile aynı silüet dilinde; kamera uzaklaşınca kimlik kayboluyor. Gardırop değişimi yalnız 16'daki önizlemeye yansıyor, gece karesine yansımıyor.
- **Paket notu [P8]:** (1) Oyuncuya 2 px altın dış çizgi + 26–28 px altın isim etiketi (`Lucky Tony` / girilen ad); (2) gece sahnesinde en az saç+ceket katmanını kullanan `LayeredCharacterView`; (3) masada oturanlar için `*_sit_01` sprite'ları (kalabalık hedefi: 06 ≥8, 10 ≥10 **ve ≥3 oturan**, 25 ≥12, 26 ≥18); (4) gardırop değişimi sonraki gece karesinde görünür.
- **Kabul:** `10` ve `26`/`26b`'de oyuncu tek bakışta seçilir; 16'da giyilen takım ertesi gece karesinde görünür.

---

## 5. Bulgu D — Karar kartı illüstrasyonu: mevcut görsellerden montaj (P9 finali bekliyor)

- **Kare kanıtı (19):** Sol panel (473–719 × 268–610): güneş gözlüklü, siyah takım elbiseli, kravatlı tam boy chibi bouncer; arka planda bina cepheleri + kaldırım karoları; altın çerçeve + iç vignette/glow; altta `STAFF DECISION` plakası; `S` yok. Sağ panel: `Your Bouncer Went Too Far` + 4 satır gövde + 3 seçenek (maliyet/etki renk kodlu). Arka plan dim'li salon, PLAN/toast/HUD yok.
- **Köken (kod):** `DecisionEventCard.ResolveArtSpec` + `ApplyIllustration` (`DecisionEventCard.cs:291-575, 995-1075`): bouncer kategorisi `CharacterKey = "chr_staff_security_01"` (kadro güvenlik chibi'si) + `BackdropKey = "bgd_tier1_room_renovated"` / `bgd_street_corner`; glow `dec_gold_glow.png`, vignette `dec_gold_vignette.png`, halo `ui_glow_radial_a`. Yani **montaj**: chibi tam boy + sahne arka planı + altın çerçeve/vignette. Karede arka planda iç mekân/masa görünümü var (venue arka planı), karakter chibi oranında büyütülmüş.
- **Karşılaştırma (26):** Commissioner Haydar kartı `chr_commissioner_haydar_portrait_neutral.png` (697.372 B portre) + `bgd_tier1_room_renovated` kullanıyor; omuz üstü portre + yüz ifadesi R-14 diline çok daha yakın. `19` aynı seviyeye gelmeli.
- **P9 paket notu:** Repoda `dec_*` olarak yalnız 4 asset var: `dec_fallback_backdrop.png` (97.995 B), `dec_placeholder_detective.png` (121.686 B), `dec_gold_glow.png` (5.476 B), `dec_gold_vignette.png` (5.409 B). Asıl 8–10 illüstrasyon (r9 `ART_INSCENE_AUDIT` tablosu: bouncer_confrontation, police_raid, thief_caught, journalist, rival_venue, vip_customer, health_inspector, debt_collector, staff_hire, city_rival — 768×1024 RGBA) **henüz commit edilmemiş.** `bouncer` için öncelik: belden yukarı, bar kapısı önünde kravatlı bouncer + yırtık yakalı müşteri + meraklı kalabalık, sıcak ampul, düz cel gölge, `#29202B` kontur, metinsiz; 300×400 sol panele kırpılacak.
- **X düğmesi:** 19 ve 26'da 33×33 px koyu kutu (rgb(42,56,73) / panel rgb(29,24,54)); diğer modalların krem/gold dairesiyle tutarsız → `[YENİ-11]` 44×44 px krem/gold daire + 18 px koyu `×`.
- **Kabul:** `19` sol panelinde R-14 kalitesinde belden yukarı insan illüstrasyonu (`dec_bouncer_confrontation_a.png`), `dec_placeholder_detective` yalnız asset yoksa 48 px köşe rozeti; X ≥44 px.

---

## 6. Bulgu E — Kart atlası: 10 düzeldi mi? Evet (sayı kartları), yüz kartları/As hayır

- **Kare kanıtı:**
  - `14b_blackjack_ten`: Dealer açık kartı **10♥** (kırmızı kupa, 6+4 pips düzeni, köşe indeksi `10` iki yönde okunur) — 10 değeri **düzeldi**. QA raporundaki "10♣" etiketi yanlış; karede kupa (♥) var. `Dealer: 10 + ?`, `You: 15` (4♥+A♠) tutarlı.
  - `14_minigame_blackjack`: Dealer `05 + ?` + **5♣** (5 maça pips, net); oyuncu 3♥ (net) + **K♥ boş krem dikdörtgen** (yalnız ortada ~20 px `K♥`, köşe indeksi/figür yok).
  - `14b`: ikinci oyuncu kartı **A♠ boş krem** (ortada ~18 px `A♠`).
  - `03_street_hand`: A♠ (aynı asset `card_spades_01.png`) büyük boyutta (~153×217) düzgün görünüyor — çünkü büyük kartta ortadaki glif büyük; ama köşe indeksi yok, blackjack'te 78×110 boyutunda boş kart gibi okunuyor.
  - `08_minigame`: current kart **10♠** büyük ve doğal (6+4 maça, köşe indeksi), arkada krem yapıştırma yok; previous kartlar (10♠, 4♦) ~54×72 minik ama okunur.
- **Asset ölçümleri:** `Assets/_Project/Art/Cards/card_<suit>_<rank>.png` 52 dosya, **256×360 RGBA**, opaklık %96,8; `card_clubs_10.png` 18.196 B, `card_hearts_10.png` 15.826 B, `card_spades_10.png` 17.490 B, `card_clubs_05.png` 20.493 B. 10 değerleri pip'li ve doğru; K/A (ve büyük olasılıkla Q/J) üretim şablonu yalnız merkez glif basıyor (r9'daki 64×64 `0` sorunundan farklı, yeni bir "yarım deste" durumu).
- **Paket notu [P8]:** `card_faces` teslimi 52 kartın yüzlerini tamamlasın: A = büyük orta maça/kupa + köşe indeksi; J/Q/K = köşe indeksi + çift yönlü harf + sade court illüstrasyonu (veya en azından renkli büyük harf arması + çerçeve); 2–10 mevcut şablon korunur. `tools/art/generate_card_faces.py` + `card_faces_atlas_a.png` güncellenir; `MiniGamePlayerHost` / `StreetMiniTableView` aynı atlası kullanır. Ayrıca `[YENİ-9]` `Dealer: 05` → `Dealer: 5`.
- **Kabul:** 78×110 px kartta K♥, Q♣, J♦, A♠ net okunur; 10♥/10♣/10♠ pips korunur; 14/14b'de boş krem kart yok.

---

## 7. Bulgu F — Eksik / placeholder listesi ve paket notları

| Öğe | Kanıt (dosya / kare) | Sahnede etki | Paket | Not |
|---|---|---|---|---|
| `chip_stack_10_a.png` | `Art/Generated`: **512×512 RGBA, 9.469 B, alfa min=max=255, %100 opak, cornerA=255**; kardeşleri 25/50/100 → 176–190 KB, cornerA=0, %39–47 opak | `05/05b/05c/05d`: `$10` prosedürel mavi fallback ile çiziliyor (`StreetMiniTableView.cs:206-212`, `SceneBuilder.Street.cs:193-199`); beyaz kare kalmadı ama P7 asset'i hâlâ placeholder | **P7** | `chip_stack_10_a`: 512×512 RGBA, cornerA=0, %65–75 doluluk, mavi `#4A6FA5` gövde + beyaz kenar blokları + altın `$10`; teslimde `IsPlaceholderFile`/`UseChipFallback` kapanır, seçili fişte altın halka |
| `ui_newspaper_template_a` | Repoda `ui_newspaper_template.png` var: **1152×1536, 1.221.197 B, alfa min=max=255, cornerA=255** (tamamen opak; `_a` son eki yok) | `20_newspaper` karede iyi görünüyor (4 puan) ama şablon asset'i P7 teslimi değil, gazete bileşenleri kodla kuruluyor | **P7** | RGBA şablon, cornerA=0, ayrı `_a` dosya adıyla; mevcut kare bozulmasın |
| `card_faces` (K/Q/J/A) | `Art/Cards`: 256×360 RGBA, sayı kartları ✓, K♥ (14) ve A♠ (14b) boş krem + merkez glif | `14/14b` (a) P0; `03_hand` A♠ büyük boyutta kabul edilebilir | **P8** | §6; `[YENİ-9]` Dealer formatı |
| `dec_*` illüstrasyonları | `Art/Generated`: yalnız 4 dosya (`dec_fallback_backdrop`, `dec_placeholder_detective`, `dec_gold_glow`, `dec_gold_vignette`) | `19` bouncer = `chr_staff_security_01` + bgd montajı; `26` = `chr_commissioner_haydar_portrait_neutral` gerçek portre | **P9** | 10 illüstrasyon 768×1024 RGBA (r9 listesi); `dec_placeholder_detective` yalnız son çare |
| `chr_player_*` katmanları | `Art/Generated`: `chr_player_m/f_body_base`, `hair_01..04`, `outfit_01..02`, `face_01..03` mevcut | Gece sahnelerinde kullanılmıyor; oyuncu kalabalıkta kimliksiz (`10`, `25`, `26b`); oturan müşteri yok (`chr_customer_*_sit_01` mevcut, kullanılmıyor) | **P8** | §4; altın rim + isim etiketi + katmanlı gece görünümü |
| Mekân item sprite'ları (`itm_chandelier_*`, `itm_plant_*`, `itm_neon_sign_*`, `itm_bar_counter_*`) | 512×512, opak bbox %0,6–5,6 (§3 tablosu) | `26b` DECOR kartlarında 19–45 px ikonlar | **P8/P9** | Sıkı kırpma + `ui_rp3_card_*` (256, %52–77 dolu) kartlarda kullanım |
| Shell kupa gölgesi | `05d`: 3 kupa, gölge yok | **P8/FIX-20** | `[FIX-20]` elips gölge (VP10-14) |
| `itm_stage_curtain_a`, `itm_vip_rope_a` | Yok | Tier3 sahne/VIP yok | **P9** | `[P9]` opsiyonel büyük parça; P8 default decor set ile birlikte |
| `PLAY HI-LO` balonu | `04`: yalnız küçük "PLAY" hapı | Sokak hover dili R-18'in gerisinde | **P9** | Altın balon, 4 nokta |

---

## 8. Paket bazlı iş listesi

| Paket | İş | Öncelik | Kapı/durum etkisi |
|---|---|---|---|
| **P7** | `chip_stack_10_a` gerçek asset (RGBA, cornerA=0, %70) | P0 | VP10-04; `05` P0'ındaki malzeme ayağı; fallback kapanır |
| **P7** | `ui_newspaper_template_a` RGBA şablon | P1 | `20` korunur, gelecekte gazete varyantları |
| **P8** | `card_faces`: K/Q/J/A yüzleri + `[YENİ-9]` `05→5` | P0 | `14/14b` P0 → GEÇTİ |
| **P8** | Oyuncu altın rim + isim etiketi + gece katmanlı görünüm + oturan müşteri | P1 | VP10-17; `10/26b` kimlik |
| **P8** | Item sprite reframe (512→sıkı 256) + `ui_rp3_card_*` kartlarda | P1 | VP10-09; `26b` ikonları |
| **P8** | Shell kupa gölgesi (`FIX-20` ile) | P1 | VP10-14; `05d` P1 |
| **P9** | 10 karar illüstrasyonu (`dec_bouncer_confrontation_a` öncelik) | P0 | `19` montaj → gerçek illüstrasyon; `26` zaten iyi |
| **P9** | `itm_stage_curtain_a`, `itm_vip_rope_a`, altın `PLAY HI-LO` balonu | P2 | VP10-17/18/25 |
| **FIX-20** | Tier3 default decor set + DECOR önizleme + `TH` kartı | P1 | VP10-09/17; `26b` |
| **FIX-17** | Öğretici gövdesi (`maxVisibleLines=0`), toast, karar/rapor kuyruğu | P0 | VP10-01/02/03; 10 kare |

---

## 9. Sonuç

- **Sahne kompozisyonu ve ışık r10'da hedef bantta:** gece PLAN'ı kapandı, tier3 halısı tek dile döndü, `10/26b` kalabalığı Tavern Master kesitine yaklaştı; sokak hâlâ Two Point/Cult "tam kanama diorama" liginde duruyor.
- **Sanatın eksikliği artık "çizilmedi" değil, "bağlanmadı + kırpılmadı":** P7 fişi, P8 kart yüzleri/oyuncu katmanı/item reframe'i, P9 `dec_*` illüstrasyonları ve `FIX-17` tek satırlık TMP düzeltmesi; bunlar geldiğinde bugünkü 28/42, P1'lerle birlikte 34–38/42 bandına çıkar.
- **En kritik 5 dosya:** (1) `Assets/_Project/Scripts/UI/Tutorial/TutorialController.cs` (`maxVisibleLines=0` → 10 karede gövde), (2) `Assets/_Project/Art/Cards/card_hearts_13.png` / `card_spades_01.png` (K/Q/J/A yüzleri — `card_faces`), (3) `Assets/_Project/Art/Generated/chip_stack_10_a.png` (9.469 B opak placeholder → P7), (4) `Assets/_Project/Scripts/UI/PlanPanelController.cs` + `ui_rp3_card_chandelier/plant/neon_sign.png` (DECOR `TH`/minik ikon/default decor), (5) `Assets/_Project/Art/Generated/dec_placeholder_detective.png` → beklenen `dec_bouncer_confrontation_a.png` (P9 final illüstrasyon; mevcut 19 montajı).

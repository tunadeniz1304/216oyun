# House Edge — Yeni Sanatın Oyunda Duruşu (ART_INSCENE_AUDIT r7)

> Tarih: 15 Aralık 2026 · Taban: `origin/main` @ `1911568` (P6 sokak, P3f/P4f/P5f takipleri merge; P8 yalnız istek paketi) · Kareler: `references/out/onizleme/r7/` (35 PNG)
> Soru: **Yeni teslim edilen sanat (P6 sokak; P3/P4/P5 eşyaları; karakter katmanları) r7 karelerinde sahnede nasıl duruyor? Eski placeholder kaldı mı?**
> Yöntem: Kareler tam çözünürlük kırpmalarla (`%TEMP%\opencode\vis7\crops\`) açılıp bakıldı; dosyalar `Assets/_Project/Art/Generated` altından Pillow ile ölçüldü (bbox/doluluk/cornerA); önceki denetim: `docs/qa/ART_SUITABILITY_AUDIT.md`. **Görünmeyen dosya için sahnede hüküm verilmedi** — aşağıda "sahnede görülemedi" diye açıkça yazıldı.
> İlgili: `docs/qa/VISUAL_GATE_r7.md`, `docs/qa/VISUAL_PUNCHLIST_r7.md` (VP7-xx), `docs/ART_REQUESTS.md` (P8 istekleri).

---

## 0. Özet — hangi sanat hangi karede gerçekten göründü?

| Sanat grubu | r7'de göründüğü kareler | Sahnede durum |
|---|---|---|
| **P6 sokak prop'ları** (`itm_street_*`) | `03_tutorial, 04_street_scene, 07_hud_goal` | Dördü de sahnede ama **küçük, karanlık, etiketlerinden küçük**; `craps_wall` ikinci kat cephesinde **havada asılı**, `highcard_lamp` ~105×90 px kaybolmuş, `shell_box` masa gibi okunuyor, `hilo_case` yarısı öğretici kartının altında. |
| **P6 operatörler + Necmi** (`chr_operator_*`, `chr_kara_necmi_fullbody_teasing_a`) | `03, 04, 07` (chibi); `03/04` Necmi portresi (diyalog) | Operatör chibiler chibi ailesiyle uyumlu (boy ~81–93 px); ama `Necmi` chibi **duvarın üstünde asılı** (685–735, 320–430; zemin ~780), isim etiketi 20 px gri ve tooltip altında. Diyalog portresi chibi diline geçmiş — **iyi**. |
| **P6 kupa** (`itm_shell_cup_a`) | `05d_shell` | Üç özdeş **gri-metal boya kovası**; çuha üzerinde gölgesiz yüzüyor. Sahne için uygun değil (P8). |
| **P6 fişler** (`chip_stack_25/50/100_a`) | `03_street_hand, 05b, 05c, 05d` (bet rayı) | 25/50/100 renkli/konturlu fiş olarak iyi; **10'luk `chip_stack_10_a` hâlâ opak `#E6E6E6` + `STR-008`** → `$10` düğmesi beyaz kare zeminli (P0, P8). |
| **P6 rulet çarkı** (`roulette_mini_wheel_a`) | — | Sahnede yok: `13_minigame_roulette` boş host, `06/08b/…` karelerindeki çark kod-çizimi `VisualMiniGameViews` ruleti (P6 dosyası kullanılmıyor). |
| **P3f/P4f/P5f eşyaları** (masa, bar, avize, lavabo, kamera, kanepe, saat…) | Yalnız `12_report` arkasındaki plan paneli kart minyatürlerinde (`Street Craps Table`, `Wheel of Fortune`); gece/plan sahneleri host altında | **Sahnede görülemedi** — 13 karede mekân dioraması hostla kapalı. Kart minyatürlerinde eşya ~35–45 px, pastel alanın %3–6'sı (VP7-31). Sahnede duruş denetimi r8'e kaldı. |
| **P3f/P4f/P5f ROM karoları / oda** | `12_report` arkasında kırıntı (zemin+duvar), `22_cutscene` görseli `cut_opening_night_tier1` (AI kesit) | Oda kurulumu karede kanıtlanamadı; kesit görseli referans diline yakın ve güzel. |
| **Oyuncu katmanları** (`chr_player_*`) | `02_character, 02b, 02c` | Boyama/gradyanlı anime chibi; sokak + kesit chibileriyle **stil çatışması** sürüyor; `hair_03` kask gibi; yüz katmanları ince (P8). |
| **Gazete şablonu** (`ui_newspaper_template`) | `20_newspaper` | Opak `#E6E6E6` 1040×760 blok, içinde basılı placeholder blokları; yapıştırılmış kâğıt (P7). |
| **Kart arkası** (`card_back_ai_a`) | `03_street_hand`, `05b` | 90×140 px net, altın madalyon okunur — **uygun** (kart yüzü J♠ 68×64 px fazla küçük). |

---

## 1. P6 sokak seti — sahnede tek tek

### 1.1 `itm_street_hilo_case_a` (Hi-Lo çantası)
- **Dosya:** `Art/Generated/itm_street_hilo_case_a.png` (1024×1024, `cornerA=0`, bbox %59×78, doluluk %26,3).
- **Sahnede nerede:** `04_street_scene` sol-alt, ~(680–840, 640–760); altta operatör chibi'si; "Hi-Lo case" etiketi ~(430–680, 745–780) öğretici kartı `(28,766)–(880,979)` tarafından kesiliyor; hover tooltip `(404,379)–(716,478)` üstüne biniyor.
- **Sorun:** Çanta açık yeşil çuha + iskambil kartlarıyla çok küçük (görünür ~160×120 px), karanlıkta yeşil zemin kayboluyor; hover tooltip ve öğretici kartı prop'u ve etiketi iki yandan kesiyor. Çizim kendi başına sevimli ve doğru perspektifte.
- **Paket:** `[FIX-2]` VP7-07/10/11 (yerleşim, tooltip, öğretici kartı); `[ART-P8]` doluluk %26→%50 hedefi opsiyonel (props 290×280 kutuda 160 px görünüyor) — **P7/P8 revizyon notu: dosya kabul, sahnede %15 büyüt + hafif sıcak rim ışık**.

### 1.2 `itm_street_craps_wall_a` (Barbut duvarı + masa)
- **Dosya:** `itm_street_craps_wall_a.png` (1024×1024, `cornerA=0`, bbox %61×78, doluluk %27,6).
- **Sahnede nerede:** `04_street_scene` sağ-üst: tuğla duvar parçası + yeşil çuha masa ~(1331–1438, 329–491); operatör chibi ~(1425–1481, 398–491); zemin/kaldırım o bölgede ~y 600–650.
- **Sorun (kritik):** Duvarla birlikte kesilmiş parça **binanın ikinci kat cephesine yapışmış, masanın ayakları havada** duruyor; altında zemin yok, temas gölgesi yok. "Barbut wall" (1259–1511, 537–558) etiketi boşlukta, masanın 50–70 px altında. İki farklı perspektif (bina cephesi ↔ izometrik masa) aynı karede çakışıyor — "kes-yapıştır" hissinin en net örneği.
- **Paket:** `[FIX-2]` VP7-09/10 ile birlikte spot `y`-konumu zemin çizgisine (~y 620) indirilmeli; duvar parçası ya kaldırılıp masa açık havada sokağa konsun ya da duvar cephenin **zemin katına** otursun. `[ART-P8]`: duvar parçası olmadan yalnız masa + iki zar (veya duvarı binanın alt kat köşesine uyumlu tek parça yap), temas gölgesi eklenmeli. **P7: avize/kupa gibi bu dosya da "sahnede kullanıma uygun değil" — P8 revizyonu şart.**

### 1.3 `itm_street_shell_box_a` (Üç kâğıt masası)
- **Dosya:** `itm_street_shell_box_a.png` (1024×1024, `cornerA=0`, bbox %78×74, doluluk %20,8).
- **Sahnede nerede:** `04_street_scene` sağ-alt: katlanır masa ~(1246–1400, 566–648), üstünde karton kutu, kâğıtlar, üç küçük gri fincan; operatör (önlüklü) ~(1381–1431, 629–710); etiket `Shell box` (1214–1466, 772–793) masanın 120 px altında.
- **Sorun:** Katlanır masa sıradan bir kamp masası gibi; üç küçük gri fincan oyunun ana objesi olmasına rağmen 12–16 px kalıyor, ne olduğu seçilmiyor. Karton kutu/kâğıt dağınıklığı dikkat dağıtıyor. Masa ayakları zeminde ama gölge yok, pastel havada duruyor.
- **Paket:** `[FIX-2]` etiket konumu + `05d_shell` ile aynı fincan dili; `[ART-P8]` masayı sadeleştir (kutu/kâğıt yok), üç fincanı büyüt (görünür 28–34 px) ve renk/kontrast ver; `[ART-P8]` fincanlar `itm_shell_cup_a` ile aynı tasarıma geçsin.

### 1.4 `itm_street_highcard_lamp_a` (Yüksek kart lambası/çantası)
- **Dosya:** `itm_street_highcard_lamp_a.png` (768×1024, `cornerA=0`, bbox %24×78, doluluk %7,2 — katalogun en düşük dolgusu).
- **Sahnede nerede:** `04_street_scene` sol-orta: yeşil çantalı küçük sehpa ~(485–590, 555–645), yanında müşteri chibi'si (~640–700, 600–700); `High-card lamp` etiketi (409–651, 532–553) prop'un 2× genişliğinde.
- **Sorun:** Görünür gövde ~105×90 px; "lamp" (lamba) hiç okunmuyor, katlanır yeşil çanta/sehpaya benziyor; koyu gece paletinde yeşil+gri kayboluyor. Bbox %24 genişlik → tuvalin dörtte üçü boş.
- **Paket:** `[ART-P8]` dosyayı baştan reframe et: görünür genişlik %60–70 (bbox ~%70×78), **şişe yeşili abajur/ampul** silueti güçlü, sıcak ampul parıltısı (kendi glow'u 40 px), düz iki ton + kalın kontur. Sahnede 120–140 px genişlik hedefi. `[FIX-2]` etiketi 20 px Bold ve prop'a yapışık.

### 1.5 P6 operatörler ve Necmi
- **Dosyalar:** `chr_operator_craps_01.png` (768×1024, bbox %61×82, doluluk %28,8), `chr_operator_shell_01.png` (%47×82, %26,4), `chr_kara_necmi_fullbody_teasing_a.png` (%52×82, %29,0).
- **Sahnede nerede:** Barbutçu (kasket+yelek) ~(1425–1481, 398–491) — havada duran masanın yanında, ayakları yine havada sayılır (masa 2. kat, zemin yok); kupa operatörü (önlüklü) ~(1381–1431, 629–710); Necmi ~(685–735, 320–430) **pencere hizasında duvarda**; Hi-Lo operatörü öğretici kartının arkasında yarı gizli; tooltip'teki 2 chibi daha (oyuncular) tooltip metninin altında.
- **Sorun:** Karakter çizimi/ölçek kendi içinde tutarlı ve chibi ailesiyle uyumlu (kafa oranı, kontur, sıcak renk). Sahne sorunları: (1) Necmi duvarda asılı + isim etiketi 20 px gri, tooltip altında; (2) chibi'ler gece tintinden çok koyu, yüz ifadeleri 90 px'te zor okunuyor — hafif rim ışık gerekli; (3) operatörlerin yanında oyuncu/seyirci yok (her masa boş, R-18'de 4 chibi bir arada); (4) kesilme yok (sprite alfa temiz).
- **Paket:** `[FIX-2]` VP7-09 (Necmi zemin), VP7-10 (tooltip'i chibi üstünden kaldır); `[ART-P8]` Necmi portresi diyalog kartında çok iyi — **değiştirme**, chibi'de küçük 2 karelik nefes/kafa salınımı (idle) opsiyonel; operatörlere 1'er sıcak rim ışık katmanı `[FIX-2]` ışık paketiyle.

### 1.6 Işık / öğretici kartı / etiketlerin P6 sanatına etkisi
- `04/03/07`: `(850–1250, 450–850)` penceresinde 40.338 px ortalama >215 → **P6 `highcard_lamp` prop'u ve Hi-Lo çantası tam da bu patlamanın yanında**, detayları yıkanıyor. `[FIX-2]` VP7-08.
- Krem etiket kapsülleri 242–252×21 px; P6 propları 105–160 px görünürken etiketler daha baskın — göz sanata değil kapsüllere gidiyor. `[FIX-2]` VP7-35.

---

## 2. P3/P4/P5 eşyaları ve mekân

- **Sahnede duruş:** `06_venue_night, 06b, 10, 25, 26, 09_venue_plan, 15_placement_ghost, 16_wardrobe, 17_staff_panel, 08b, 13, 14, 08_minigame` karelerinin tamamında mini oyun hostu `(200,129)–(1624,899)` sahneleri kapatıyor. Dolayısıyla:
  - Tier1 oda (RP-1 `rom_*` karoları + P3/P4/P5 eşyaları + chibi kalabalık) → **görsel kanıt yok**.
  - Tier2 (neon kulüp) ve Tier3 (saray) odaları → **görsel kanıt yok** (karelerde `25_tier2_night`/`26_tier3_night` host yığını).
  - Bar tezgâhları, avizeler, kanepeler, lavabolar, kameralar, saatler, saha/sahne platformu → **hiçbiri karede yok**.
- **Görünen tek P3/P4/P5 izi:** `12_report` arkasındaki plan paneli (dimli) kartları: `Street Craps Table` kart görseli ~40×25 px, `Wheel of Fortune` ~35×50 px, pastel `#D5D6E2` 250×130 px alan içinde (doluluk ~%3–6). Eşya çizimi kendi başına tanınmıyor; **kart ölçeğinde eşya %60–70 dolulukta olmalı** → `[ART-P8]` reframe + `[FIX-3]` VP7-31 kart zoom.
- **P8 notu (önceki denetimden devam):** `itm_chandelier_cheap_a` bozuk asimetrik, `itm_chandelier_luxury_a` kontursuz, `itm_toilet_sink_*` ve `itm_security_camera_*` hayalet gibi, `itm_bar_counter_palace_a` 2× yüksek kutu, `itm_sofa_set_*` iki çizim nesli, `chr_customer_*_sit_01` ayaktaki karşılıklarıyla aynı karakter değil, `chr_customer_whale_sit_01` ve `map_pin_locked_a` eksik — bu dosyaların hiçbiri r7 karesinde **görünür değil**, r8'de host kapandıktan sonra sahnede tekrar denetlenmeli. `[ART-P8]` / `[ART-P9]`.

---

## 3. Karakter katmanları (`chr_player_*`)

- **Sahnede nerede:** `02_character` (erkek, beyaz tişört + mavi kot), `02b_character_randomize` (bayan, at kuyruğu, turuncu tişört), `02c_character_attributes` (aynı bayan).
- **Ölçümler:** `chr_player_m_body_base.png` 768×1024, bbox %47×81, doluluk %26,3; `chr_player_m_hair_03.png` bbox %42×23, doluluk **%4,2** (izole saç tutamı).
- **Görünen sorun:** Karakter temiz ve okunaklı; ancak stil **sokak/cutscene chibilerinden farklı**: yumuşak gradyanlı cilt/saç, ince kontur, ince bacaklar, büyük badem göz — referans R-11 ve oyunun kendi `chr_operator_*`/`chr_staff_*` ailesi düz iki ton + kalın koyu kontur + %45 kafa. Yüz katmanı (kaş/göz) baz kafanın üstüne biniyor; `hair_03` sarı kask gibi; kıyafet seçenekleri (2 tişört + 2 kot) referanstaki takım elbise/şapka/gözlük çeşitliliğinin çok altında (P8 kapsamı).
- **Podyum/ortam:** Koyu mor `#241C3A` düz kutu (380×380) + iç altın çerçeve + iki basamaklı altın podyum; yanlarda kahverengi yarım daire "ok" sekmeleri (`02_char` kırpmasında sol/sağda) dekoratif ama tuhaf. Referans R-11'de sıcak spotlight hüzmesi + yuvarlak tek basamak var. Zemin/kutu düz koyu; chibi'nin altında gölge yok.
- **Hüküm:** Çizim kalitesi iyi, **stil uyumu düşük** — sahaya çıktığında oyuncu karakteri diğer chibilerle aynı oyundan gelmiyor gibi duracak. `[ART-P8]` `ART-P8-01` (17 katman: düz iki ton + 4 px koyu kontur + kafa %42–45, `hair_03` yeniden çizim, yüz katmanları nokta göz); `[FIX-4]` VP7-19/33 podyum spot + kutuyu `#1E2B3A`/sıcak hüzme yap.

---

## 4. Eski placeholder / artık kalanlar

| Öğe | Dosya | Nerede (kare, konum) | Durum | Paket |
|---|---|---|---|---|
| `LAST NUMBERS` beyaz karesi | `VisualMiniGameViews` rulet `LastNumbersPanel` (asset değil, kod) | `06, 08b, 09, 15, 16, 17, 25, 26` → `(1427,375)–(1527,475)` 100×100 `#FFFFFF` | **Kod placeholder'ı** (10 kare) | `[FIX-1]` VP7-03 |
| `chip_stack_10_a` | `Art/Generated/chip_stack_10_a.png` 512×512 `cornerA=255`, `STR-008` | `03_street_hand, 05b, 05c, 05d` bet rayı `$10` düğmesi beyaz kare zemin | **Hâlâ opak placeholder** (P8 teslim edilmedi) | `[ART-P8]` `ART-P8-06` VP7-24 |
| `ui_newspaper_template` | `ui_newspaper_template.png` 1152×1536 `cornerA=255`, %100 dolu | `20_newspaper` `(440,160)–(1480,920)` 159.166 px `#E6E6E6`; içinde gri sahte metin blokları | **Opak E6 kâğıt + placeholder bloklar** | `[ART-P7]` `ART-UI-09` VP7-15/34 |
| `itm_shell_cup_a` | `itm_shell_cup_a.png` 512×512, %64×78, doluluk %33,9 | `05d_shell` üç gri-metal boya kovası | Çizim "uygun değil" (AUDIT #31) — sahnede doğrulandı | `[ART-P8]` VP7-32 |
| `itm_street_craps_wall_a` | yukarıda 1.2 | `04` sağ-üst, ikinci katta havada | Sahne uygun değil (duruş) | `[FIX-2]` + `[ART-P8]` |
| `chr_player_*` | yukarıda §3 | `02/02b/02c` | Stil çatışması (AUDIT #23) | `[ART-P8]` |
| `roulette_mini_wheel_a` | 1024×1024, %77×73, doluluk %48,9 | **Hiçbir karede yok** (host boş / kod-çizimi çark) | Kullanılmıyor | `[ART-P8]`/`[FIX-1]` — entegre et veya P7 çarkıyla değiştir |
| Eski `STR-001…004, 012` sokak plakaları | `itm_street_*`, `chr_operator_*` yeni dosyalar | `03/04/07` | **Yok — temizlendi** ✓ | — |
| Eski `STR-008` fiş (25/50/100) | `chip_stack_25/50/100_a` | `03_street_hand, 05*` | **Yok — temizlendi** ✓ | — |
| Eski gri trapez kupalar | `itm_shell_cup_a` ile değişti | `05d` | Gri kupa gitti; yerine **gri kova** geldi (iyileşme değil) | `[ART-P8]` |
| Yarı gerçekçi Necmi/Haydar portreleri | `chr_kara_necmi_portrait_*` | `03/04` diyalog | Sokakta **chibi Necmi portresi** görünüyor — temiz ✓ (Haydar paneli karede yok) | — |
| Eski Blender kanepeler, bozuk avize, lavabolar | `itm_*` | Hiçbir r7 karesinde görünmez | Sahnede denetlenemedi | `[ART-P8]` |
| `Smoke`/`Smoke Tester`/`Unnamed` | kod/test verisi (sanat değil) | `02, 02c, 08, 18, 23, 24` | **Geliştirici/test artığı** | `[FIX-4]` VP7-19/49 |

---

## 5. P7 / P8 / P9 revizyon notları (sanatçı için tek sayfa)

| Dosya / iş | Şu an sahnede | İstenen | Paket | Öncelik |
|---|---|---|---|---|
| `itm_street_craps_wall_a` | 2. katta havada duvar+masa | Duvar parçasını kaldır (yalnız masa+2 zar, zemin gölgeli) veya bina zemin katına oturt; doluluk %50 | P8 | P0 |
| `chip_stack_10_a` | Opak E6 + `STR-008`, `$10` beyaz kare | Mavi `#4A6FA5` 10'luk yığın, şeffaf, 25/50/100 ailesi | P8 (`ART-P8-06`) | P0 |
| `itm_street_highcard_lamp_a` | 105×90 px, lamba okunmuyor | Bbox %70×78, yeşil abajur + sıcak ampul, düz iki ton | P8 | P1 |
| `itm_street_shell_box_a` | Dağınık kamp masası, 3 küçük fincan | Sade masa + belirgin 3 fincan (28–34 px), gölgeli | P8 | P1 |
| `itm_shell_cup_a` | Gri-metal boya kovası | Mat krem/kırmızı fincan, iki ton + 4 px kontur | P8 | P1 |
| `itm_street_hilo_case_a` | Sevimli, biraz küçük (160×120) | Dosya kabul; sahnede %15 büyüt + sıcak rim | P8 (not) | P2 |
| `chr_player_*` (17 dosya) | Yumuşak gradyanlı anime chibi | Düz iki ton + 4 px kontur + %42–45 kafa; `hair_03` yeniden | P8 (`ART-P8-01`) | P1 |
| `ui_newspaper_template` | Opak E6 + gri placeholder bloklar | Şeffaf zemin, boş masthead + sütun çizgileri | P7 (`ART-UI-09`) | P0 |
| Kart yüzleri (J♠ vb.) | 68×64 px düşük çözünürlük, nokta pip | 256×360 net kart yüzü, köşe index büyük | P7 (`ART-CRD-01`) | P1 |
| `roulette_mini_wheel_a` | Kullanılmıyor | Host rulet görünümüne bağla veya P7 `ui_roulette_wheel_ai_a` | P8/P7 | P1 |
| Eşya reframe (katalog) | Kart minyatürleri %3–6 doluluk | Tüm `itm_*` %70–75 doluluk + kart zoom | P8 (`ART-P8-24`) | P1 |
| `chr_customer_*_sit_01`, `chr_rival_*`, `chr_commissioner_*` | r7'de görünmedi | r8'de sahnede/personel kartlarında denetle; oturan müşteriler ayaktakiyle aynı karakter olsun | P8/P9 | P1 (r8) |
| Avize/lavabo/kamera/saray bar/kanepe | r7'de görünmedi | AUDIT #19/20/37/38/40/41/43 listesine göre düzelt; r8'de sahnede doğrula | P8 | P1 (r8) |
| `chr_kara_necmi_fullbody_teasing_a` + `chr_kara_necmi_portrait_*` | Chibi sprite+portre iyi; duvarda asılı duruyor (yerleşim) | Sprite/portre kabul; yerleşim `[FIX-2]` | — | — |
| `chr_operator_craps_01`, `chr_operator_shell_01` | Uyumlu, koyu | Kabul; opsiyonel rim ışık + 2 kare tepki (P8/P9) | P9 | P2 |

**Tek cümle:** P6'daki **çizim kalitesi** (operatörler, Necmi, kupa dışındaki prop'lar) iyi ve stil ailesine yakın; r7'de P6'yı rezil eden şey **sahne yerleşimi** (`craps_wall` ikinci katta, Necmi duvarda, etiket/tooltip/öğretici kartı üstünde) ve **kalan iki P8/P7 dosyası** (`chip_stack_10_a`, `ui_newspaper_template`). P3/P4/P5 eşyaları ve ROM odaları host hatası yüzünden **hiç görülemedi**; bu dosyalar hakkında r7 karelerinden hüküm verilemez.

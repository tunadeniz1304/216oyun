# House Edge — Sanat Uygunluk Denetimi (ART_SUITABILITY_AUDIT)

> Tarih: 15 Aralık 2026 · Kapsam: `origin/main` @ `abb0ceb` ("Görseller: P4 ve P5 takip teslimleri" dahil; P6 sokak, P3 takip, P4 takip, P5 takip ve önceki P1–P5 partileri).
> Soru: **"Teslim edilen/merge olmuş her görsel grubu oyuna uygun mu?"** Ölçüt: `references/*.jpeg` (21 referans), `references/out/style_sheet_v01.png`, `docs/ART_REQUESTS.md` STYLE BLOCK v3, `docs/qa/ART_DIRECTION_REVIEW.md` ve `references/out/guides/angle_*` açı şablonları.
> Kısıt: Unity açılmadı, oyun çalıştırılmadı; yalnızca dosyalar `read` ile açılıp görüldü ve Pillow/numpy/scipy ile ölçüldü (betikler oturumun geçici klasöründe tutuldu). **Görülmeyen dosya hakkında karar yazılmadı;** ölçüm alınan ama tek tek açılmayan dosyalar "ölçümle" etiketlendi.
> İlgili: `docs/qa/VISUAL_GATE.md`, `docs/qa/SCREEN_REVIEW_r5.md`, `docs/qa/VISUAL_PUNCHLIST.md`.

---

## 1. Yöntem — ne açıldı, ne ölçüldü

**Doğrudan açılıp bakılanlar**
- Referanslar: 21 jpeg'in 12'si tam kare (`43 (1)`, `43 (3)`, `43 (4)`, `43 (8)`, `44.jpeg`, `44 (1)`, `44 (2)`, `44 (5)`, `44 (6)`, `44 (7)`, `44 (8)`, `44 (9)`, `45.jpeg`) + `references/out/style_sheet_v01.png` (2720×1530).
- İletişim sayfaları: `P6_contact.png`, `P3f_contact.png`, `P45f_contact.png` (5 dikey kesit hâlinde).
- `Assets/_Project/Art/Generated` içinden 100+ dosya 7 denetim sayfasında (şeffaf zemin damalı) tek tek görüldü: oyuncu katmanları, müşteri/personel/operatör/portreler, tüm P6 sokak seti, tüm P3 takip seti, tüm P4/P5 takip setleri, ROM duvar/zemin/kapılar, çekirdek eşya katalogu, arka planlar, UI/ikon/kart/logo, ara sahneler, gazete/telefon şablonları, `Generated/style_sheet_v01.png`.
- `ui_phone_template`, `ui_newspaper_template`, `ui_timing_bar_template_a`, `wrd_ring_01/02`, 4 tema duvarı, `cut_foreclosure`, `cut_rank_one`, 6 portre örneği ayrıca açıldı.

**Yalnız ölçümle değerlendirilenler (görsel sayfada küçük/örneklenen)**
- `chr_staff_*` 14 dosyanın tamamı ölçüldü (bbox, doygunluk, düzlük, kontur); 3'ü yakın planda görüldü.
- `itm_*` katalogunun kalanı 122 dosyanın tamamı için CSV metrikleri (doluluk, bbox, doygunluk, parlaklık, yumuşak-gradyan oranı, koyu-kontur oranı, kuantize renk sayısı) ile tarandı; ~60'ı sayfalarda görüldü.

**Ölçülen göstergeler**
| Gösterge | Anlamı | Neden |
|---|---|---|
| `bbox W×H` / `fill` | Alfa sınır kutusunun tuvale oranı / opak pikselin tuvale oranı | STYLE BLOCK v3 hedefi **%75–80 doluluk**; küçükse oyunda eşya kaybolur |
| `cornerA` | Köşe alfası | 255 = opak `#E6E6E6` zemin (yapıştırılmış kart) |
| `sat` / `L` | Ortalama doygunluk / parlaklık (0–100) | Referans doygunluğu ~0,36; koyu sahnede okunurluk |
| `smooth` | İç pikselde komşu farkı 2–14 olan çift oranı (%) | Yüksek = yumuşak gradyan/boyama (düz renk + tek gölge değil) |
| `dark` | Koyu (parlaklık < 70) piksel oranı (%) | Koyu kontur varlığı; %0–5 = kontursuz/soluk |
| `uniq` | 16'şar kuantalanmış benzersiz renk sayısı | Düz renk az; boyama/3B çok |
| Yan yana | Aynı sayfada eski/yeni varyant ve komşu türlerle karşılaştırma | Stil çatışması, ölçek/ölçü tutarsızlığı |

---

## 2. Ölçüm özeti (neden "grupça uygun değil" dediğimiz)

- **Eşya çerçevelemesi (tüm P1–P5 katalogu):** 122 `itm_*` dosyasının doluluk medyanı **%1,7** (min %0,3, max **%11,0**); **119/122 dosya %10'un altında**, hiçbiri %70'e yaklaşmıyor. Görünür genişlik medyanı tuvalin **%16,6'sı**. STYLE BLOCK v3 "%75–80" istiyor. Kontur/ölçek normalizasyonu (PPU 128 → hedef görünür boyut) ve reframe şart.
  - Grup doluluk ortalamaları: avize **%0,5** (bbox %11×15), güvenlik kamerası **%0,4** (%8,8×6,4), lavabo **%0,7** (%10,9×13,5), saksı **%0,4**, sandalye **%0,8**, bar tezgâhı **%2,0** (%18–21×14–15), kanepe **%3,4** (%31,6×22,7), duvar resmi %0,7, neon tabela %3,4.
  - `wrd_watch_01/02`: 768×1024 tuvalde içerik **%17,4×10,4** / **%21,5×12,9** (doluluk %1,2 / %1,8) → saat devasa tuvalde minicik.
- **Ölçek çatışması:** Aynı katalogda kanepe %3,4 doluyken `itm_stage_platform_standard_a` tuvalin ~%30'unu dolduruyor; `itm_bar_counter_palace_a` yükseklik olarak diğer 6 tezgâhın 2 katı (bbox %21×27 vs %20×15).
- **Ölçülemeyen ama görülen stil çatışmaları:** P3f/P4f/P5f takip turları bazı dosyaları iyileştirdi (kadran, duvar perspektifi, düz bar tezgâhları) ama bir kısmı **kontursuz/soluk** (lavabo `dark` %0,8–3,0; avize lüks %1,6; kamera `smooth` %32–42) veya **bozuk** (avize ucuz asimetrik, saray bar tezgâhı kutu) çıktı. Eski Blender kalıntısı kanepeler (`standard/luxury/cheap`) hâlâ katalogda; P3f'nin yeni 4 kanepesi onların yanında daha açık renkli ve ince detaylı.
- **Hâlâ placeholder olan tek dosya:** `chip_stack_10_a.png` — `cornerA=255`, opak `#E6E6E6`, `STR-008` plakası, `fill=100%`. P6 teslimi `chip_stack_25/50/100_a` dosyalarını gerçek görselle değiştirdi; 10'luk fişi atlamış (contact sheet'te kırmızı "RET ölçek").
- **P6 tesliminde eksik/reddedilen:** `chr_customer_whale_sit_01.png`, `map_pin_locked_a.png` repoda yok (`P6_contact.png`'de kırmızı "RET").
- **r5 kareleriyle karışıklık:** r5 ekran görüntüleri P6 merge'inden (`cad3934`, 23:33) önce alındı; r5'te görülen `STR-001…` kartları artık diskte gerçek P6 görselleriyle değişmiş durumda (`itm_street_*` 512–569 KB, `chr_operator_*` 272–303 KB). Buna karşın `chip_stack_10_a.png` ve `ui_timing_bar_template_a.png` P6 sonrası da yerinde.

---

## 3. Grup grup karar tablosu

Karar ölçütü: **UYGUN** = olduğu gibi oyuna girebilir (küçük notlar kabul); **DÜZELTİLMELİ** = neden + dosya + yönü yazılı; P8 takip listesine işlenir.

| # | Grup | Dosyalar | Karar | Kanıt / gerekçe |
|---:|---|---|---|---|
| 1 | Stil çapası | `references/out/style_sheet_v01.png` (STY-001) | **UYGUN** | Düz iki tonlu gölge, ince koyu kontur (#29202B), chibi oran ~%45 kafa, kesit oda ve 4 renk kartelası; tüm çalışmaların ölçütü. |
| 2 | Generated stil sayfası kopyası | `Generated/style_sheet_v01.png` (24 KB, 1920×1080 opak, 49 renk) | **DÜZELTİLMELİ** | Gerçek stil sayfasının kendisi değil, düz renkli placeholder kopya; oyunda kullanılmıyor ama `Generated` altında durduğu için denetim/linter yanıltıyor → kaldır veya gerçek dosyayla değiştir. |
| 3 | Ara sahneler | `cut_first_raid`, `cut_foreclosure`, `cut_opening_casino_tier3`, `cut_opening_club_tier2`, `cut_opening_night_tier1`, `cut_rank_one` | **UYGUN** | Referans R-16/17/20 diorama diliyle birebir: slate zemin, çok odalı kesit, sıcak/mor/altın ışık; 1920×1080 opak; oyunun en referansa yakın görselleri. |
| 4 | Anahtar görseller | `bg_menu_main`, `map_city_overview`, `bg_career_summary`, `logo_house_edge` | **UYGUN** | `bg_menu_main` gece sokak dioraması (slate + sıcak vitrin); `map_city_overview` liman adası (R-04 dioraması); `bg_career_summary` kumarhane girişi + chibi; logo altın-mor. (r5'te menüde kullanılmadıkları için ekran KALDI — bkz. VR-44.) |
| 5 | Sokak arka planı | `bgd_street_corner` (1920×1080 opak) | **UYGUN** | Köşe dioraması, slate kenar payı, sıcak lamba havuzu; R-18/R-03 ruhunda. Sorun görselde değil, oyunda tam kareye gerilip yakınlaştırılmasında (RP-1). |
| 6 | Tema duvarları | `bgd_theme_wall_coffeehouse / neonclub / palace / vegas` | **UYGUN** | Dört diorama oda: kahve sıcak, neon mor, saray kırmızı-altın, vegas turkuaz-krem; düz renk + iki duvar kesiti; slate pay var. `neonclub` çok koyu (L=18,5, koyu piksel %94,7) ama tier2 gece paletine uygun. |
| 7 | Üst basamak oda arka planları | `bgd_tier2_room_worn`, `bgd_tier2_room_renovated`, `bgd_tier3_room_luxury` | **UYGUN** | Diorama kesit + slate pay; P3f'te tier3 duvarları tam yükseklik/büyük kapıya çevrilmiş (BGD-006 yeni). Koyu ama gece paleti; RP-1'de dış arka plan olarak kullanılmalı. |
| 8 | Tier1 oda arka planları | `bgd_tier1_room_ruined`, `bgd_tier1_room_renovated` | **DÜZELTİLMELİ** | 1920×1080 **tam kareye yakın plan, boş oda** (duvar/boş zemin; 1 masa bile sığmıyor, %100 ekranı kaplıyor). Diorama değil; oynanış zemini olarak ölçek/kompozisyon uyumsuz (RP-1 `rom_*` kurmalı, bu görseller yalnız dış/atmosfer olabilir). |
| 9 | UI çerçeve/butonları | `ui_button_ai_a`, `ui_panel_frame_ai_a`, `ui_panel_frame_ai_dark` | **UYGUN** | Altın buton (`#DDA226` merkez, üst `#F8CD57`), krem panel (`#F0E9D6` + altın iç çizgi), lacivert panel (`#1D1836` + altın çerçeve); referans krem/navy+altın dili. |
| 10 | HUD + olay ikonları | `icon_ai_*` ×22 (9 HUD + 13 olay) | **UYGUN** | Kalın koyu konturlu, düz renkli, 512×512 şeffaf; koyu zeminde net okunur (para, yıldız, alev, kalp, kalkan, el sıkışma, kart; olay ikonları). Tek istisna eski `icon_ai_card_a` P3f'te açık maviye çevrilerek düzeltilmiş (aşağıda #17). |
| 11 | Kart arkası | `card_back_ai_a` (840×1200) | **UYGUN** | Lacivert zemin + altın geometrik kafes + oval madalyon; R-21 kart arkası dili; `cornerA=0`, doluluk %99,7. |
| 12 | Telefon / zamanlama çubuğu şablonları | `ui_phone_template`, `ui_timing_bar_template_a` | **UYGUN** | Telefon: koyu lacivert 80'ler tuğla telefon, sade düz çizim. Zamanlama çubuğu: krem-çerçeveli kapsül + yeşil/altın segment; metinsiz, TMP ile etiketlenebilir. |
| 13 | Gazete şablonu | `ui_newspaper_template` (1152×1536) | **DÜZELTİLMELİ** | Krem kâğıt iyi ama çevresinde **opak `#E6E6E6` dikdörtgen zemin** var (`cornerA=255`); koyu sahnede "yapıştırılmış kart" gibi durur → şeffaf sürüm (ART-UI-09 / P7). |
| 14 | ROM duvarları — tier1 | `rom_wall_left_t1_{solid,painted,damaged}_a`, `rom_wall_right_t1_{solid,painted,damaged}_a` | **UYGUN** | Krem sıva + tuğla + ahşap lambri; 2:1 izometrik, 1024×1024, şeffaf; aynı aile içinde tutarlı; açı şablonuyla uyumlu. |
| 15 | ROM duvarları — tier2 (P3f) | `rom_wall_{left,right}_t2_{solid,painted,damaged}_a` | **UYGUN** | Koyu mor/gunmetal panel + mor neon şerit (`#B563F5`), hasarlıda tuğla/sıva; perspektif t1 ile aynı; tek gölge + kontur; R-16 neon dili. |
| 16 | ROM duvarları — tier3 | `rom_wall_{left,right}_t3_{solid,painted,damaged}_a` | **UYGUN** | Kırmızı kadife paneller + altın çerçeve + süpürgelik; R-20 lüks dili; perspektif ve kadraj kardeş dosyalarla aynı. |
| 17 | ROM zeminleri (P5f) | `rom_floor_{wood,tile,carpet,concrete}_a` (1024×512) | **UYGUN** | Ahşap parke, damalı açık mavi-krem fayans, altın bordürlü kırmızı halı, çatlaklı beton; düz renk + tek gölge; doluluk %87–100. Halı koyu doygun (sat 0,73, L 28) ama tier3 paletine uygun. |
| 18 | ROM kapıları (görülen 4) | `rom_door_t1_a`, `rom_door_t2_a`, `rom_door_t3_a`, `rom_vault_door_a` | **UYGUN** | Sıcak ahşap t1, mor neon çerçeveli çelik t2, kırmızı-altın t3, perçinli mavi-lacivert kasa kapısı; düz renk, kontur, perspektif doğru. (`rom_secret_door_bookshelf_a`, `rom_window_boarded_a` bu turda açılmadı — kapsam dışı.) |
| 19 | Kanepe — eski aile | `Items/itm_sofa_set_standard_a`, `_luxury_a`, `_cheap_a` | **DÜZELTİLMELİ** | Üçü de eski **Blender/3B görünümlü koyu bordo kanepe** (soluk, tek düze silüet); `PLACEHOLDER_AUDIT.md`'de "Blender render kalıntısı" olarak işaretli 4 dosyanın kardeşleri; yeni 4 varyantla aynı katalogda stil çatışması → P8: P3f diline yeniden üret. |
| 20 | Kanepe — yeni temalar (P3f) | `Items/itm_sofa_set_coffeehouse_a`, `_neonclub_a`, `_vegas_a`, `_palace_a` | **DÜZELTİLMELİ** | Çizimler sevimli (krem, mor, turkuaz, kırmızı-altın); ancak eski 3 kanepeye göre **daha açık renkli, daha ince detaylı ve yumuşak gölgeli** (vegas `uniq=279`, coffeehouse `L=58,7`); aynı rafta iki ayrı çizim nesli → P8: ölçek/kontur/ton eşitle. |
| 21 | P3f masa/makine güncellemeleri | `itm_blackjack_table_standard/luxury`, `itm_craps_table_standard/luxury`, `itm_video_poker_machine_standard/cheap_a` | **UYGUN** | Yeşil çuha + ahşap/altın çerçeve; kalite basamakları (ucuz/standart/lüks) ayırt edilebilir; kendi ailesi içinde tutarlı düz çizim. (Doluluk sorunu tüm katalogda ortak — #29.) |
| 22 | Kredi kartı ikonu (P3f) | `icon_ai_card_a` | **UYGUN** | Eski koyu lacivert kart koyu HUD'da kayboluyordu; yenisi açık mavi-gri gövde + koyu şerit + kalın kontur; koyu zeminde net (doluluk %36,6). |
| 23 | Oyuncu katmanları (P1) | `chr_player_{m,f}_body_base`, `chr_player_{m,f}_hair_01..04`, `chr_player_face_01..03`, `chr_player_{m,f}_outfit_01..02` (17 dosya) | **DÜZELTİLMELİ** | Katmanlar birbirine oturuyor (r5 `02_character`'da giyinik chibi doğru çıktı) **ama stil**: stil sayfası/R-11 düz iki ton + nokta göz chibi iken bunlar **yumuşak gradyanlı, anime oranlı, kalın kaşlı/göz çizgili** boyama chibi (`smooth` %13–24, `uniq` 115–191); ayrıca `chr_player_m_hair_03` sarı **kask/bowl** gibi duruyor (`dark` %15, diğer saçlar %88–92) ve `chr_player_face_*` yalnız kaş/göz (baz kafanın "boş yüz"üne biniyor). P8: düz tona indir, saç_03'ü yeniden çiz. |
| 24 | Müşteriler (ayakta) | `chr_customer_{cheat,gambler,shopkeeper,tourist,undercover,whale}_01` | **UYGUN** | 768×1024 şeffaf, bbox ~%45–52×73–78, koyu kontur; 6'sı kendi içinde tutarlı modern chibi ailesi (iri gözler stil sayfasındaki nokta gözden farklı ama oyun içi 100 px'te okunur ve sevimli). 5'i sayfada görüldü, `undercover` ölçümle. |
| 25 | Personel | `chr_staff_*` ×14 (`_01/_02`) | **UYGUN** | Aynı chibi ailesi: bbox %39–46×61–79, koyu kontur (`dark` %26–76), doygunluk 0,19–0,39; rol kıyafetleri (krupiye, barmen, garson, güvenlik, temizlik, teknisyen, muhasebe, müdür, kapıcı, performansçı) ilk bakışta ayrışıyor. (Dealer_01, bartender_01 yakın planda; kalanı ölçüm + sayfa.) |
| 26 | Sokak operatörleri + Kara Necmi tam boy (P6) | `chr_operator_craps_01`, `chr_operator_shell_01`, `chr_kara_necmi_fullbody_teasing_a` | **UYGUN** | Chibi ailesiyle aynı dil: bbox %47–61×82, şeffaf, koyu kontur; barbutçu kasketli/yelekli, kupa operatörü önlüklü, Necmi kasket+atkı. Sıcak-samimi, R-18 sokak tezgâhı karakterlerine uygun. |
| 27 | Oturan müşteriler (P6) | `chr_customer_gambler_sit_01`, `chr_customer_tourist_sit_01` | **DÜZELTİLMELİ** | Ayakta duran karşılıkları (gambler: kahverengi ceket + dik saç; tourist: sarı şapka + gömlek) ile bunlar (düz siyah saçlı, nokta göz, sade mavi tulum) **aynı karakter gibi durmuyor**; gölgeleme çok daha düz (`smooth` %9–10 vs ayakta %17–24), baş/kafa oranı ve yüz çizgisi farklı; taburede ayaklar havada/kesik → P8: ayakta duran sürümlerin oturan kopyası olarak yeniden üret. `chr_customer_whale_sit_01` hiç teslim edilmedi (P6 contact "RET kucuk"). |
| 28 | Chibi portreler | `chr_rival_{a,b,c}_portrait_*` ×6, `chr_hasan_amca_portrait_{gentle,downcast}`, `chr_tefeci_riza_portrait_{cold,friendly}` | **UYGUN** | Stil sayfasının 2. paneli gibi iri kafa, sade yüz, düz gölge, koyu kontur; ifadeler okunaklı (özür dileyen Hasan, öfkeli rakip B, soğuk Rıza). |
| 29 | Yarı gerçekçi portreler | `chr_commissioner_haydar_portrait_{neutral,angry}` ×2, `chr_kara_necmi_portrait_{neutral,serious,teasing}` ×3 | **DÜZELTİLMELİ** | Boyalı, kırışık/benek dokulu, yarı gerçekçi karikatür (Haydar'da omuz apoletleri, deri gölgelemeler; Necmi'de kırışık cilt, bıyık gölgesi). Aynı ekranda chibi rakip portreleri ve düz vektör arayüzle **stil çatışması** (r5 tutorial balonundaki Necmi portresi düz krem/mor arayüzün içinde "başka oyundan" duruyor) → P8: chibi portre ailesine çevir. |
| 30 | Sokak prop'ları (P6) | `itm_street_hilo_case_a`, `itm_street_craps_wall_a`, `itm_street_shell_box_a`, `itm_street_highcard_lamp_a` | **DÜZELTİLMELİ** | Çizim kalitesi yüksek, şeffaf, perspektif doğru; **ama** (i) doluluk **%21–28** (hedef %75–80), `highcard_lamp` bbox %24×78; (ii) stil flat değil: kalın kontur + çok tonlu sıcak kahve boyama, ahşap dokusu, highlight (`smooth` %19–28, `uniq` 256–443; stil sayfası 49 renk); (iii) koyu sokakta zemin (L 23,6) üzerinde okunmazlık riski: prop parlaklıkları L=33,8–49,6 (lamba L=33,8) → P8: daha açık/az doygun sıcak palet, tek gölge, %75–80 doluluk, lambada güçlü ampul vurgusu. |
| 31 | Üç kâğıt kupa (P6) | `itm_shell_cup_a` | **DÜZELTİLMELİ** | Şeffaf, %63,7×77,5 iyi kadraj; **ama** parlak **boya kovası/bucket** gibi: gövdede siyah sıçrama, yumuşak gradyan gölgeler, parlama lekeleri (sat 0,15, L 65, `uniq` 192). Flat renk + tek gölge + koyu kontur değil → P8: mat fincan, iki düz ton, sıçrama yok. |
| 32 | Zar yüzleri (P6) | `dice_face_1..6` (512×512) | **UYGUN** | Krem fildişi zemin, koyu yuvarlak noktalar, ince kahve kenar; bbox %77,5, L 76–85 (koyu zeminde parlak ve okunur), düz renk (`smooth` %2,4–5,0). 512 teslim (brief 256) zararsız. |
| 33 | Fiş yığınları (P6) | `chip_stack_25_a`, `chip_stack_50_a`, `chip_stack_100_a` | **UYGUN** | Şeffaf, bbox %61–68×77,5, doluluk %39–47; mavi (25) / kırmızı (50) / siyah-altın (100) düz renkli, beyaz kenar blokları; R-21 çip dili. 4'lü setin 3'ü tamam. |
| 34 | 10'luk fiş yığını | `chip_stack_10_a` | **DÜZELTİLMELİ** | **Hâlâ placeholder:** `cornerA=255`, 512×512 opak `#E6E6E6`, `STR-008` plakası, `fill=100%`, 9 KB. P6 tesliminde değişmemiş; r5'te olduğu gibi ekranda plakalı kart. P8: mavi `#4A6FA5` 10'luk yığın, 25/50/100 ile aynı aile, şeffaf. |
| 35 | Rulet mini çarkı (P6) | `roulette_mini_wheel_a` (1024×1024) | **DÜZELTİLMELİ** | Şeffaf, %77×73 doluluk; **ama** 3B render gibi zengin ahşap oyma, parlama, 366 renk (`smooth` %18,9) — stil sayfasının düz vektör diliyle çatışıyor; ayrıca oyun çarkı kodla çiziyor (kullanılmıyor). P7 `ui_roulette_wheel_ai_a` hedefiyle uyumlu tek dile çekilmeli. |
| 36 | Harita mekân pini (P6) | `Items/map_pin_venue_a` | **UYGUN** | Seçilebilir mekân dioraması (kırmızı-mavi bina + bahçe, şeffaf 512×512, %45 doluluk, düz renk + kontur). `map_pin_locked_a` teslim edilmedi → P8. |
| 37 | Avize — ucuz (P4f) | `itm_chandelier_cheap_a` | **DÜZELTİLMELİ** | **Bozuk:** gövde eğri, sağ kollar eksik/yamuk, tek ampul aşağı sarkmış, sol kollar farklı açıda; simetri yok. Ayrıca 512 tuvalde %0,3 doluluk (bbox %8,4×15,0), L=34,9. P8: simetrik 5 kollu basit demir avize. |
| 38 | Avize — lüks (P4f) | `itm_chandelier_luxury_a` | **DÜZELTİLMELİ** | Çok ince dallı, kontursuz, soluk altın; `dark` %1,6 (neredeyse hiç koyu kontur yok), 249 renk, `smooth` %30,6; koyu zeminde kaybolur, ölçek %0,7 doluluk. P8: dalları kalınlaştır, kontur ekle, düz altın + gölge. |
| 39 | Avize — diğer 5 | `itm_chandelier_standard/coffeehouse/neonclub/palace/vegas_a` | **UYGUN** | Simetrik kollu, koyu demir + sıcak ampul; tema renkleriyle (kahve, neon mor, saray, vegas) ayrışıyor; hepsi aynı boy (bbox ~%11×15). (Doluluk tüm katalog gibi düşük — ortak reframe notu.) |
| 40 | Lavabolar (P4f) | `itm_toilet_sink_{cheap,standard,luxury}_a` | **DÜZELTİLMELİ** | Neredeyse tamamen beyaz/açık mavi, **kontur yok** (`dark` %0,8–3,0), `L` 73–76, `sat` 0,08–0,11, yumuşak sulu boya gradyanı (`smooth` %42–44), bbox %10,7–10,9×11,7–13,9 (doluluk %0,6–0,7). Aydınlık duvarda/zeminde görünmez; "hayalet" gibi. P8: koyu kontur, doygun gölge, %70+ doluluk. |
| 41 | Güvenlik kameraları (P4f) | `itm_security_camera_{cheap,standard,luxury}_a` | **DÜZELTİLMELİ** | Yumuşak hava fırçası gradyanı (`smooth` %32,5–41,8), ince/silik konturlar (`dark` %11,5–12,3 ama L 60–66), düşük doygunluk; 512 tuvalde %8,8×6,4 (doluluk %0,3–0,4) minicik. P8: kalın kontur, düz 2 ton, beyaz gövde + koyu lens, %70 doluluk. |
| 42 | Bar tezgâhları — 6 varyant (P5f) | `itm_bar_counter_{cheap,standard,luxury,coffeehouse,neonclub,vegas}_a` | **UYGUN** | Düz U→düz 3×1 düzeltmesi yapılmış: ahşap gövde, panel çerçeveleri, altın süpürgelik; temalar (kahve krem panelli, neon mor ışıklı, vegas turkuaz panelli) net; hepsi aynı perspektif ve ölçek (bbox %18–21×14–16). (Doluluk %1,5–1,7 — ortak reframe notu.) |
| 43 | Bar tezgâhı — saray (P5f) | `itm_bar_counter_palace_a` | **DÜZELTİLMELİ** | Diğer 6 tezgâh düz 3×1 iken bu **küp/dolap** gibi (bbox %21,1×26,8, yükseklik 2×); yalnız ön yüzde tek panel, tezgâh yüzeyi yok; saray teması altın-krem kutu. Oyun içinde 3×1 hücreye oturmaz, yanındaki tezgâhlarla ölçek çatışır → P8: 3×1 düz tezgâh, altın-kadife. |
| 44 | Saatler (P4f) | `wrd_watch_01`, `wrd_watch_02` | **DÜZELTİLMELİ** | Çizim iyileşmiş: büyük kadran, temiz akrep/yelkovan, düz renk + kalın kontur, altın/çelik kordon (beğenildi). **Ama** 768×1024 tuvalde içerik yalnız **%17,4×10,4** / **%21,5×12,9** (doluluk %1,2/%1,8) — gardırop UI'ında tüm tuval gösterilirse minicik kalır → P8: tuvali 512×512'ye sıkıştır veya içerik %70'i doldursun. |
| 45 | Yüzükler (P5f) | `wrd_ring_01`, `wrd_ring_02` | **UYGUN** | Sade altın/gümüş bantlar, koyu kontur, şeffaf; gardırop ikonu olarak okunur. (Küçük tuval doluluğu ortak not.) |
| 46 | P5f tek eşyalar | `itm_hilo_table_cheap`, `itm_mines_machine_cheap`, `itm_chair_luxury`, `itm_steel_safe_cheap` | **UYGUN** | Baseline aileyle aynı çizim dili (yeşil çuha Hi-Lo, mavi-kırmızı arcade, kırmızı sandalye, gri-metal kasa); P45f contact'ta "teslim edilmedi" denen bu 4 dosya repoda gerçek ve tutarlı. |
| 47 | Baseline eşya katalogu (P1–P3) | `Items/itm_*.png` kalanı (~100 dosya, `table_props_sheet_a` hariç) | **DÜZELTİLMELİ** | Çizim dili büyük ölçüde uyumlu (yeşil çuha masalar, slot makineleri, kasa, bankolar, bitkiler, halılar) **ama çerçeveleme sistematik bozuk:** doluluk medyanı %1,7, 119/122 <%10; sandalye/bitki/klima/radyo %0,4–0,8; ölçek varyansı (masa 6,6% vs sandalye 0,8%). Ayrıca birkaç dosya daha boyama: `itm_stage_platform_*`, `itm_trash_pile_*`, `itm_broken_furniture_a` (`smooth` %40–49, çok tonlu çöp/sahne). P8/P1: toplu reframe (doluluk ≥%60) + bu 5 dosyaya düz renk geçişi. |
| 48 | P6 teslim edilmeyenler | `chr_customer_whale_sit_01`, `map_pin_locked_a` | **DÜZELTİLMELİ** | Repoda yok; `P6_contact.png`'de kırmızı RET (balina oturan çok küçük, kilitli pin silüeti). P8: yeniden üret. |
| 49 | (Not) Ölçüm dışı kapsam | `wrd_wallet/hat/glasses/jacket/suit` (8), `rom_secret_door_bookshelf_a`, `rom_window_boarded_a` | **KAPSAM DIŞI** | Bu turda açılıp görülmedi; karar verilmedi (sayıma dahil değil). Sonraki turda aynı yöntemle bakılmalı. |

### Sayım
- **UYGUN: 28 grup** (#1, 3, 4, 5, 6, 7, 9, 10, 11, 12, 14, 15, 16, 17, 18, 21, 22, 24, 25, 26, 28, 32, 33, 36, 39, 42, 45, 46)
- **DÜZELTİLMELİ: 20 grup** (#2, 8, 13, 19, 20, 23, 27, 29, 30, 31, 34, 35, 37, 38, 40, 41, 43, 44, 47, 48; #48 eksik teslim)
- **KAPSAM DIŞI: 1 grup** (#49)

### En önemli 8 dosya (önce bunlar)
1. `chr_player_*` — 17 oyuncu katmanı (ana karakter; boyamalı anime chibi, `hair_03` sarı kask, yüz katmanları ince).
2. `itm_street_{hilo_case,craps_wall,shell_box,highcard_lamp}_a` — P6 sokak prop'ları (doluluk %21–28, ağır kahve boyama, koyu sokakta okunmazlık).
3. `itm_shell_cup_a` — P6 kupa (parlak boya kovası görünümü).
4. `chr_customer_gambler_sit_01`, `chr_customer_tourist_sit_01` (+ eksik `whale_sit`) — oturan müşteriler ayakta duranlarla aynı karakter değil.
5. `chr_commissioner_haydar_portrait_*` (2) + `chr_kara_necmi_portrait_*` (3) — yarı gerçekçi boyama portreler chibi aileyle çatışıyor.
6. `chip_stack_10_a` — hâlâ `STR-008` plakalı opak placeholder.
7. `itm_sofa_set_*` (7 dosya) — eski Blender 3 kanepe + yeni boyamalı 4 kanepe aynı rafta.
8. `itm_chandelier_cheap_a` + `itm_chandelier_luxury_a` — biri bozuk/asimetrik, diğeri kontursuz/soluk; ardından `itm_toilet_sink_*` (3) ve `itm_security_camera_*` (3) kontursuz/soluk.

---

## 4. Şüpheliler — tek tek notlar

- **`chr_player_m_hair_03.png`:** Sarı "buzz crop" sarı bir kask/kase gibi; alın hattı düz kesik, doku yok; `dark` %15 (kontur yok denebilir) vs diğer saçlar %88–92. Ölçüm: bbox %41,8×23,2, `uniq` 124.
- **`chr_player_m_outfit_01.png` / `chr_player_f_outfit_01.png`:** Beyaz tişört ve kot pantolonda yumuşak gölge kıvrımları var (stil sayfasındaki düz tek gölge değil); oyun içi boyutta kabul edilebilir ama stil sayfasıyla yan yana koyunca "daha modern" duruyor.
- **`chr_player_face_01/02/03.png`:** Yalnız iki kaş + iki göz (bbox %26×13, doluluk %0,7); baz kafanın üstüne doğru biniyor ama yüz ifadesi çizgi kalınlığı giysilerle aynı değil.
- **`chr_kara_necmi_portrait_teasing.png`:** Şapkalı yaşlı adam, kırışık cilt, bıyık, gerçekçi ışık; r5 `03_tutorial`'da krem/mor düz balonun içinde ilk göze çarpan stil kırılması.
- **`chr_commissioner_haydar_portrait_angry.png`:** Lacivert polis üniforması, sarı arma, omuz apoletleri, benekli cilt; yarı gerçekçi. Chibi değil.
- **`itm_street_highcard_lamp_a.png`:** 768×1024 tuvalde bbox %24,3×77,6; içerik ince uzun bir lamba direği; L=33,8, `dark` %41,3; 290 renk. 240 px prop kutusuna sığdırılınca lamba ~30 px genişliğinde bir çizgi olur.
- **`itm_street_hilo_case_a.png` / `_shell_box_a.png` / `_craps_wall_a.png`:** Bbox %59–78×74–78 (iyi); ama `uniq` 256–443, `smooth` %19–28, sıcak kahve paleti; P6_contact'ta siyah zeminde çok güzel duruyor, oyunun koyu mavi-gri sokak zemininde daha karanlık ve kirli okunacak.
- **`itm_shell_cup_a.png`:** 63,7×77,5 bbox, `sat` 0,15, `L` 65,1; gövdede siyah boya sıçraması + yumuşak gölge; üç kupa yan yana gelince "üç plastik kova" gibi.
- **`chip_stack_10_a.png`:** 9 KB; 25/50/100 gerçek P6 görselleri 176–190 KB. Tek başına bu dosya (a) maddesini tetikler.
- **`itm_chandelier_cheap_a.png`:** 6,6 KB (minimum); kollar asimetrik; P45f_contact "YENİ" örneğinde de açıkça eğri/eksik.
- **`itm_chandelier_luxury_a.png`:** 11,8 KB; ince tel görünümü, kontur yok (`dark` %1,6), L=59,8 → açık renk, koyu zeminde silik.
- **`itm_toilet_sink_luxury_a.png` / `_standard_a.png` / `_cheap_a.png`:** 8,6–9,6 KB; `dark` %0,8–3,0; `L` 73–76; `smooth` %42–44; bbox %10,7–10,9×11,7–13,9.
- **`itm_security_camera_standard_a.png` / `_luxury_a.png` / `_cheap_a.png`:** 5,2–5,4 KB; bbox %8,8×6,4; `smooth` %32,5–41,8; hava fırçası gradyanı.
- **`itm_bar_counter_palace_a.png`:** 79 KB (diğerleri 11–15 KB), `L` 56,1, `smooth` %8,3, `uniq` 44, bbox %21,1×26,8; küp/dolap.
- **`itm_sofa_set_coffeehouse_a.png`:** `L` 58,7 (standart kanepe 25,6; lüks 23,6) — açık renkli, yeni aile.
- **`itm_stage_platform_standard_a.png`:** 64 KB, `smooth` yüksek, ahşap platform + kırmızı püskül; P1 katalogunda en "boyama" duran eşyalardan.
- **`wrd_watch_01/02.png`:** 768×1024, içerik %17×10 ve %21×13; çizim iyi, kadraj bozuk.

---

## 5. P8 (P7 ek) takip listesi — `docs/ART_REQUESTS.md`'ye eklenecek maddeler

> Tam prompt değil; kısa revizyon notu. Her madde STYLE BLOCK v3 (düz renk + tek gölge + ince koyu kontur #29202B) altında uygulanır; ortak kural: **teslim PNG şeffaf RGBA, içerik tuvalin %70–80'i, metin/plaka yok.**

| ID | Dosya(lar) | Revizyon notu |
|---|---|---|
| P8-01 | `itm_street_hilo_case_a.png` | Sokak tezgâhı: kahve tonlarını aç, ahşap dokusunu azalt, tek gölge; 1024 tuvalde %75–80 doluluk; koyu zeminde 240 px'te okunan net silüet + sıcak ampul vurgusu. |
| P8-02 | `itm_street_craps_wall_a.png` | Tuğla duvar + tezgâh: daha parlak kiremit/tuğla, tek gölge, %78 doluluk; duvarın kopuk/dağınık kenarlarını sadeleştir. |
| P8-03 | `itm_street_shell_box_a.png` | Tahta tezgâh/kasa: düz ahşap, düşük detay, tek gölge; masadaki fazla ıvır zıvırı azalt; %78 doluluk. |
| P8-04 | `itm_street_highcard_lamp_a.png` | Sokak lambası + altındaki sehpa: gövdeyi kalınlaştır ve açıklaştır (L≥50), tuvalde yatay %45–55 yer kapla, sıcak ampul havuzu ekle; koyu zeminde okunur olsun. |
| P8-05 | `itm_shell_cup_a.png` | Kupa: parlak boya kovası görünümünü kaldır; mat açık gri/krem kupa + geniş kırmızı bant, 2 düz ton + kalın koyu kontur, siyah sıçrama/parlama yok. |
| P8-06 | `chip_stack_10_a.png` | 10 fişi: mavi `#4A6FA5` gövde + beyaz kenar blokları, 25/50/100 ile aynı aile, 512 RGBA şeffaf, %40–47 doluluk, plaka yok (dosya şu an `STR-008` placeholder). |
| P8-07 | `chr_customer_whale_sit_01.png` | Takım elbiseli balina müşterinin oturan hâli; `chr_customer_whale_01` ile aynı yüz/saç/kıyafet, taburede oturur, 768×1024, ayaklar taburenin altında görünür; P6'da "RET kucuk" idi. |
| P8-08 | `map_pin_locked_a.png` | Kilitli mekân pini: `map_pin_venue_a` ile aynı diorama dili, gri/çelik ton + asma kilit; silüet net, 512 RGBA. |
| P8-09 | `wrd_watch_01.png`, `wrd_watch_02.png` | Kadran ve kordon çizimi iyi; tuvali 512×512 yap (içerik %70–80 dolsun), saat orta-sol eğikliğini korusun. |
| P8-10 | `itm_bar_counter_palace_a.png` | 3×1 düz bar tezgâhı (diğer 6 tezgâhla aynı perspektif/oran/yükseklik); kutu değil; saray teması = kırmızı kadife panel + altın çerçeve + mermer tezgâh; %75 doluluk. |
| P8-11 | `itm_chandelier_cheap_a.png` | Simetrik, tam kollu (şu an sağ kollar eksik/eğri, bir ampul sarkık) ucuz avize: koyu demir 5 kol + mum ampuller, düz 2 ton, kontur; tuvali %70 doldur. |
| P8-12 | `itm_chandelier_luxury_a.png` | Altın avize: dalları kalınlaştır, koyu kontur ekle (`dark` ≥%10), düz altın + tek gölge; ince tel/ızgara görünümü olmasın; diğer avizelerle aynı kadraj. |
| P8-13 | `itm_toilet_sink_standard_a.png`, `_luxury_a.png`, `_cheap_a.png` | Koyu kontur ve kontrast ekle (şu an neredeyse kontursuz beyaz, `L` 73–76); açık gri gölge, mavi-beyaz porselen, altın musluk (lüks); %70–75 doluluk. |
| P8-14 | `itm_security_camera_standard_a.png`, `_luxury_a.png`, `_cheap_a.png` | Hava fırçası gradyanını kaldır: kalın kontur, düz krem/beyaz gövde + koyu lens, tek gölge; duvar bağlantısı standart; %70 doluluk. |
| P8-15 | `itm_sofa_set_coffeehouse_a.png`, `_neonclub_a.png`, `_vegas_a.png`, `_palace_a.png` | Yeni 4 kanepenin rengini/tonunu eski standart kanepeyle aynı parlaklık bandına çek (fazla pastel/açık olmasın), kontur kalınlığını eşitle; düz renk + tek gölge. |
| P8-16 | `itm_sofa_set_standard_a.png`, `_luxury_a.png`, `_cheap_a.png` | Blender/3B görünümlü koyu bordo kanepeleri P3f diline yeniden üret: 3 kişilik klasik kanepe, kalite farkı (kumaş/süs) görünür; 512'de %70+ doluluk. |
| P8-17 | `itm_neon_sign_standard_a.png`, `_cheap_a.png`, `_luxury_a.png` | Koyu kutu/tablet değil gerçek neon tabela: parlak pembe/mor/turkuaz boru + sıcak glow, koyu arka panel, R-05'teki "WIN" tabelası gibi okunur; %65+ doluluk. |
| P8-18 | `chr_player_m_hair_03.png` + `chr_player_face_01..03.png` | `hair_03` sarı kask görünümünden çıkar: kısa asker tıraşı, saç çizgisi/alın hattı ve doku; yüz katmanları daha kalın ve karakterli (kalın kaş, göz bebeği), tenle aynı çizgi dili. |
| P8-19 | `chr_player_{m,f}_body_base`, `chr_player_*_outfit_01/02` | Boyamalı gradyanları düz iki tona indir (stil sayfası gibi), konturu koyulaştır; oranlar (kafa %45) korunur, katman hizaları bozulmaz. |
| P8-20 | `chr_commissioner_haydar_portrait_neutral/angry`, `chr_kara_necmi_portrait_neutral/serious/teasing` | Chibi portre ailesine çevir (rival/Hasan gibi iri kafa, sade yüz, düz gölge, koyu kontur); yarı gerçekçi cilt dokusu/kırışık/benek yok; ifade yine net okunsun. |
| P8-21 | `chr_customer_gambler_sit_01`, `chr_customer_tourist_sit_01` | Ayakta duran sürümlerin oturan hâli olarak yeniden üret: aynı yüz, saç, kıyafet, renk; taburede oturur, ayaklar görünür; aynı kontur kalınlığı; ölçek ayakta sürümle aynı yükseklikte. |
| P8-22 | `roulette_mini_wheel_a.png` | 3B ahşap render görünümünden düz vektör rulet çarkına indir (R-21): kırmızı/siyah cepler, yeşil 0, pirinç top, tek gölge, kalın kontur; 1024 RGBA %75. |
| P8-23 | `itm_stage_platform_standard_a.png`, `itm_trash_pile_v1/v2_a.png`, `itm_broken_furniture_a.png` | Boyamalı/çok tonlu görünümü düz renk + tek gölgeye indir; standart eşya doluluk hedefi (~%60–75) için reframe. |
| P8-24 | Tüm `Items/itm_*.png` (ortak karar) | Toplu reframe: her eşya tuvalin %60–75'ini doldursun, aynı tür varyantları aynı bbox'ta olsun; `ItemsPixelsPerUnit` 128→320 ile birlikte uygulanır (RP-1). |

> Not: P8 listesi 24 madde / 50+ dosya; P8-06 ve P8-07/08 aynı zamanda r6'da hâlâ placeholder/eksik görünecek maddelerdir (öncelik P0).

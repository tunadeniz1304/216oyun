# House Edge — Sanatın Sahnede Duruşu (In-Scene Audit r9)

> Tarih: 15 Aralık 2026 · Dayanak: `%TEMP%\opencode\qa9\screens\*.png` (37 kare) · Taban: `origin/main` @ `1ffdc79` · İlgili: `VISUAL_GATE_r9.md`, `VISUAL_PUNCHLIST_r9.md`, `ART_DIRECTION_REVIEW.md`, `ART_REQUESTS.md`
> Yöntem: Sahnede görünen her sanat öğesi (sokak prop'ları, mekân eşyaları, chibiler, kart/fiş, karar kartı) referansla (R-13/R-17/R-18/R-19/R-20/R-21) yan yana açıldı; ölçüm Pillow ile alındı. Unity açılmadı; yalnız kareler ve asset dosyaları okundu.

---

## 0. Tek cümle

Sanat **sahneye girmiş** ama hâlâ **sahnenin parçası olmamış**: sokak dioraması ve gece ışığı iyi; buna karşılık fiş/kart/eşya katmanları ya placeholder (P7), ya eksik (P8), ya da hiç üretilmemiş (P9). Üç paketin iş bölümü net: **P7 = malzeme, P8 = sahne içi ölçek/katman, P9 = anlatı illüstrasyonu.**

---

## 1. Sahnede ne var, ne yok (özet)

| Sahne | İyi duran | Sırıtan | Paket |
|---|---|---|---|
| `03_tutorial`, `04`, `07` (sokak) | Tam kanama plaza, 4 prop, 4 chibi, sıcak lamba havuzu, krem etiket dili | `High-card lamp` ~35×45 px yeşil tabela; etiket kapsülleri prop'tan büyük; altın `PLAY` balonu yok | **P8** (prop ölçek) + **P9** (balon dili) |
| `03_street_hand`, `05`, `05b`, `05c`, `05d` (sokak masası) | Yeşil çuha, büyük modal, altın çerçeve, net başlık | `$10` fişi beyaz kare, seçili `$30` boş daire; kartlar 64 px atlas; kupalar gölgesiz; çuha %60 boş | **P7** (fiş) + **P8** (kart/kupa) |
| `06`, `10` (Tier1 gece) | Ampul sıcaklığı, 9–10 chibi, 3 masa, ahşap zemin | Bar/avize/sahne yok; PLAN açık; öğretici gövdesi boş; sağ oda boş | **P8** (eşya) + **FIX-11** (panel) |
| `25` (Tier2 gece) | Mor neon şeritler, 8 chibi, 5 masa, çok odalı kesit | Bar/oturma köşesi/VIP yok; alt orta zemin boş; neon ışığı mobilyaya düşmüyor | **P8** |
| `26` (Tier3 gece) | Kırmızı lambri, altın detay, 13 chibi, 3 masa | Mavi-beyaz karo zemin; bar/sahne/VIP/avize yok; duvarlar çıplak | **P8** + **P9** |
| `13/14/08c/08` (mini oyun) | Çark+ızgara, kart eli, kabin+paytable, felt+POT | Seçili fiş yok; 10 kartı bozuk; SPIN düz bar; çip rayı yok | **P8** (kart) + **YENİ-3** |
| `19` (karar kartı) | Metin/3 seçenek/altın çerçeve | Sol 300×400 düz lacivert + dev `S`; bouncer illüstrasyonu yok | **P9** (FIX-12) |

---

## 2. Bulgu A — `chip_stack_10_a` hâlâ P7 placeholder (P0/P1)

- **Kanıt:** `Assets/_Project/Art/Generated/chip_stack_10_a.png` **512×512 RGBA, 9.469 byte**; köşe alfa **255**, opak oran **%100**, ortalama RGB `(189,7; 202,5; 193,3)`. Kardeşleri: 25/50/100 = 176–190 KB. Ekranda `05` (720,632)-(772,684) beyaz kare + yeşil `$10`; `03/05b/05c/05d` aynı.
- **Neden sahneye oturmuyor:** Fiş yığını sahnenin ışığını almıyor; beyaz kare çuhanın yeşilinde delik gibi duruyor. Diğer fişler yuvarlak ve renkli; 10 tek başına "kes-yapıştır".
- **P7 paket notu:** `ART-STR-10` dörtlü seti tamamla: `chip_stack_10_a.png` 512×512 RGBA, cornerA=0, %70 doluluk, mavi `#4A6FA5`, beyaz kenar blokları, altın `$10` etiketi. Teslim sonrası `StreetMiniTableView` ve `SceneBuilder.Street.cs` aynı adı kullanıyor; kod değişikliği gerekmiyor.
- **P8 ek not:** Seçili fiş boş daire (395,635)-(463,704) ayrı bir UI binding hatası; P7 teslimi bunu tek başına çözmez. `StreetMiniTableView` seçili fişte `chip_stack_<bet>` sprite'ı + altın halka kullanmalı.
- **Kapı etkisi:** `05` a (placeholder) + b (Wardrobe); P7 gelmeden geçemez.

---

## 3. Bulgu B — Oyuncu katmanları sahnede kimliksiz (P8)

- **Kanıt:** `02c`'de oyuncu sarı kıvırcık saç + mor ceket + siyah pantolon; `16`'da aynı karakter takım elbiseyle önizleniyor. Buna karşılık `10`'da sol altta siyah takım/şapkalı figür, `26`'da sol altta 5–6 kişilik kalabalık içinde hangisinin oyuncu olduğu okunmuyor. Sahnede altın isim etiketi/rim/ayak izi yok.
- **Neden sahneye oturmuyor:** Chibi stili tutarlı (kalın kontur, düz gölge) ama oyuncu ile NPC aynı silüet dilinde; kamera uzaklaşınca kimlik kayboluyor. `LayeredCharacterView` yalnız 02/16 önizlemesinde çalışıyor; sahne prefab'ı statik chibi kullanıyor.
- **P8 paket notu:** (1) Oyuncuya 2 px altın dış çizgi + 28 px altın isim etiketi (`Lucky Tony`); (2) sahnede katmanlı görünümü kullan (en az saç/ceket katmanı), böylece gardırop değişimi gece karesine yansısın; (3) oturan/yürüyen poz varyantları (STR-010) aynı iskeletle. Ölçek hedefi 82–110 px; `10`'daki figürler ~95 px, uygun.
- **Kabul:** `10` ve `26`'da oyuncu tek bakışta seçilir; gardırop değişimi sonraki gece karesinde görünür.

---

## 4. Bulgu C — Bouncer/karar kartı illüstrasyonu yok (P9 — FIX-12)

- **Kanıt:** `19_decision_card` sol alan (473,268)-(719,610) **300×400 düz lacivert**, ortada 64 px `S`. R-14'te aynı alan polis komiseri portresi (altın çerçeve, 260×372) ve olayın tonunu taşıyan yüz ifadesi.
- **Neden sahneye oturmuyor:** Karar kartı bir "an" kartı; metin güçlü ama görsel yok. `S`, kategori monogramı (`CategoryMonogram("staff")`) — sanat değil, fallback.
- **P9 paket notu:** FIX-12 worktree'sinde `dec_placeholder_detective.png`, `dec_fallback_backdrop.png`, `dec_gold_glow.png`, `dec_gold_vignette.png` hazır ama commit edilmemiş. Öncelik: bu dört asset'i bağla, sonra aşağıdaki 8 illüstrasyonu üret.
- **Kabul:** `19`'da sol panelde insan/olay illüstrasyonu; `S` yok; kart açılışında 0,25 sn altın glow pulse.

### P9 illüstrasyon istek listesi (6–10 öneri)

| # | Dosya | Boyut | Sahne | Referans |
|---|---|---|---|---|
| 1 | `dec_bouncer_confrontation_a.png` | 768×1024 RGBA | Bar kapısında kravatlı bouncer, yakası yırtık müşteri, arkada meraklı kalabalık; sıcak ampul, gölge | R-14 portre dili + R-17 bar |
| 2 | `dec_police_raid_a.png` | 768×1024 | Komiser/çevik kuvvet, neon `CLOSED` tabelası, el feneri huzmesi, yağmur | R-08 baskın + R-15 |
| 3 | `dec_thief_caught_a.png` | 768×1024 | Kasa önünde yakalanmış hırsız, açık para çantası, krupiye şaşkın | R-17 kasa/masa |
| 4 | `dec_journalist_a.png` | 768×1024 | Fotoğraf makinesi ve defterli gazeteci, arka planda gazete manşeti | R-07 |
| 5 | `dec_rival_venue_a.png` | 768×1024 | Rakip mekân sahibi, altın saat, arkasında rakip cephe/neon | R-16/R-20 |
| 6 | `dec_vip_customer_a.png` | 768×1024 | Kürk/payetli VIP müşteri, şampanya, VIP halatı | R-20 VIP |
| 7 | `dec_health_inspector_a.png` | 768×1024 | Önlüklü denetçi, klasör, mutfak/bar arkası | R-05 dükkân dili |
| 8 | `dec_debt_collector_a.png` | 768×1024 | Tefeci, makas/IOU defteri, loş masa | R-10/R-14 |
| 9 | `dec_staff_hire_a.png` | 768×1024 | Üç aday silüeti, `HIRE` masası, sıcak ışık | R-10 |
| 10 | `dec_city_rival_a.png` | 768×1024 | Şehir silüeti üzerinde iki mekân sahibi el sıkışırken, arkada leaderboard | R-04 |

**Ortak stil:** düz renk + tek cel gölge, kalın `#29202B` kontur, 1980'ler liman paleti; yüz ifadesi okunur, arka plan 2 katman (figür + sahne), metin/logo yok. Karar kartı sol paneli 300×400'e kırpılacağı için figür belden yukarı ve merkezde.

---

## 5. Bulgu D — Sokak etiketleri prop'u eziyor, PLAY balonu yok (P9/P8)

- **Kanıt:** `03/04` krem kapsüller: `Hi-Lo case` (674,648)-(790,674), `Barbut wall` (1506,696)-(1662,722), `Shell box` (1258,900)-(1386,926); `High-card lamp` prop'u (459,500)-(492,545) yalnız ~33×45 px yeşil tabela. Etiket kapsülü prop'un 3–4 katı. R-18'de prop üstünde küçük ikon+ad, hover'da altın `PLAY HI-LO` balonu var.
- **Neden sahneye oturmuyor:** Etiketler UI katmanı gibi davranıyor; prop'un kimliğini değil, UI'ın kimliğini taşıyor. `PLAY` balonu olmadığı için "tıkla" hissi zayıf.
- **P8/P9 paket notu:** P8: `High-card lamp`'ı 70×90 px'e büyüt veya prop'u masa üstüne al; etiket kapsülünü 24 px ikon + 14 px ad, prop'un altına 6 px payla yerleştir. P9: altın `PLAY HI-LO` balonu (krem zemin, altın ok, 18 px) hover'da 0,15 sn fade; R-18'deki gibi.
- **Kabul:** 03/04'te etiket prop'u kapatmıyor; hover'da altın balon görünüyor.

---

## 6. Bulgu E — Mekân eşyaları: bar/avize/sahne neden sahnede yok? (P8/P9)

- **Kanıt:** `06/10/25/26` gece karelerinde masa/krupiye/sandalye var; bar tezgâhı, avize, sahne, VIP halatı, tabure yok. R-17'de bar + 2 tabure + şişe rafı; R-16'da bar + oturma + slot salonu; R-20'de sahne + piyano + VIP oda.
- **Kök neden (kod kanıtı):** Eşyalar katalogda **var**: `bar_counter` (`ItemCatalogDefaults.cs:61`), `chandelier` (`:66`), `stage_platform` (`:81`); `TierLightRig` bu ID'leri tanıyor (`TierLightRig.cs:234-238`). Ama (1) PLAN varsayılan olarak **GAMES** sekmesini açıyor, bar `Service`, avize `Decor`, sahne `Entertainment`; (2) hiçbir tier layout'unda bu eşyalar **varsayılan yerleştirilmiş** değil; (3) oda renderer'ı yalnız duvar/zemin/masa çiziyor, sabit bar/sahne geometrisi yok.
- **Yani:** "Sanatçı çizmedi" değil; **seçim/yerleştirme + varsayılan dekor** eksik. P8 paketi: tier başına "default decor set" (Tier1: bar_counter + 2 stool + 2 ampul; Tier2: bar + oturma + neon; Tier3: bar + chandelier + stage_platform + perde + VIP halatı) ve PLAN'da COMFORT/DECOR sekmelerine ilk açılışta bir "Recommended" rozeti.
- **P9 paket notu:** Sahne perdesi/piyano, VIP koltuk takımı, bar şişe rafı gibi büyük parçalar ayrı illüstrasyon değil; P8 eşya sprite'ları yeterli. Yalnız `stage_platform` için 1 adet `itm_stage_curtain_a` (1024×512) ve `itm_vip_rope_a` (512×512) P9'a eklenebilir.
- **Kabul:** 06/25/26'da en az bar + 2 tabure + 1 avize/sahne görünür; ışık rig'i bu fixture'lara bağlı.

---

## 7. Bulgu F — Tier3 zemin dekoru placeholder gibi (P8)

- **Kanıt:** `26` (760,340)-(1320,740) mavi-beyaz karo zemin; solda kırmızı halı + ahşap. Aynı karede iki farklı zemin dili; karo deseni `RoomTileSet`'in `FloorCarpet`/`FloorWood` karışımından geliyor. R-20'de tek renk kırmızı halı + altın bordür.
- **Neden sahneye oturmuyor:** Karo, "dış mekân/boşluk" hissi veriyor; tier3 lüks salonun sıcaklığını kırıyor. Duvar panelleri de çıplak.
- **P8 paket notu:** Tier3 `RoomTileSet` → kırmızı halı (`#6B1F2A`) + altın bordür; kenar odalarda ahşap; mavi karo yalnız "inşaat/renovation" durumunda kalsın. Duvarlara 2 tablo + 2 aplik; zemin halısına 1 büyük madalyon.
- **Kabul:** 26'da tek zemin dili; mavi karo yok; duvarlarda en az 2 dekor.

---

## 8. Paket bazlı iş listesi

| Paket | İş | Öncelik | Kapı etkisi |
|---|---|---|---|
| **P7** | `chip_stack_10_a` 512 RGBA, cornerA=0, %70 doluluk; dörtlü set tamam | P0 | `05` (a) + `03/05b/c/d` (b) |
| **P7** | `ui_newspaper_template_a` (RGBA, cornerA=0) — gazete için | P1 | `20` (şu an 4, asset yok) |
| **P8** | 52 kart yüzü 256/512 px; 10 glyph net | P0 | `03/14` (P0-04) |
| **P8** | Oyuncu altın rim + isim etiketi + katmanlı görünüm | P1 | `10/26` kimlik |
| **P8** | Tier default decor: bar, tabure, avize, sahne, VIP halatı | P1 | `06/25/26` doluluk |
| **P8** | Tier3 kırmızı halı + altın bordür; mavi karo kaldır | P1 | `26` |
| **P8** | Shell kupa gölgesi + tek kupa | P1 | `05d` |
| **P8** | Sokak prop ölçek: high-card lamp 70×90, etiket 24+14 px | P2 | `03/04` |
| **P9** | 8–10 karar kartı illüstrasyonu (yukarıdaki tablo) | P0 | `19` |
| **P9** | Altın `PLAY` balonu + sokak hover dili | P2 | `03/04/07` |
| **P9** | `itm_stage_curtain_a`, `itm_vip_rope_a` | P2 | `26` |

---

## 9. Sonuç

- Sokak ve ışık **P8'in ölçek** işiyle "yayınlanmış oyun" ligine yaklaşıyor; eksik olan sanat hacmi değil, **sahne içi yerleşim**.
- Karar kartı **P9'un anlatı** işi; FIX-12 asset'leri hazır, bağlanmayı bekliyor.
- Fiş/kart **P7/P8 malzeme** işi; 10 fişi ve 64 px kart atlası, tüm mini masa algısını aşağı çekiyor.
- Bu üç paket kapandığında `03/05/06/10/13/14/16/19/25/26`'nın en az 8'i yeni kapıdan geçebilir; VATKA (sanat) ile kapı arasındaki mesafe ilk kez ölçülebilir hale gelir.

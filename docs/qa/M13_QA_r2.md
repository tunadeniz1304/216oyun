# M13 Aşama 1 QA raporu — 2. tur (issue #202)

Bu rapor yalnız bulgu yazar; kod, sahne ve asset düzeltmesi içermez. Ayrı bir QA oturumunda, düzeltmeleri yapanlardan bağımsız hazırlandı. Kararlar kare, piksel ölçümü, log, test sonucu ve kod okumasına dayanır.

## Sonuç

| | GEÇTİ | KISMEN | KALDI |
| --- | --- | --- | --- |
| Kabul maddeleri (a)–(h) | 6 | 2 (a, b) | 0 |
| Önceki bulgular QA-01…07 | 6 | 1 (QA-03) | 0 |

- Yeni bulgu: 5 (0 yüksek, 2 orta, 3 düşük).
- **#203 önerisi: insan kapısına geçilebilir.** Engelleyen (yüksek) bulgu yok. Kapı boşluğu PR #293 ile `main`'e girdi. Proje sahibine QA-09 (konuklar eşyanın içinden yürüyor) ve QA-10 (koltuk takımı ayak izinden taşıyor) önceden söylenmeli; ikisi de kapı senaryosunda görülür. QA-09'un kapıdan önce düzeltilmesi daha iyi olur.
- (a) için karar gerekiyor: eski duvar ve zemin sabitlerinin 2. ve 3. basamak için "M13 devam" sonuna kadar kalması kabul mü?

## Koşu bilgileri

| Konu | Değer |
| --- | --- |
| Sınanan kod | PR #293'ün dalı `issue-201-gk-door`, commit `92627a2`; `main` `f12d359`'un tamamını içerir. #293 koşudan sonra birleşti (`f21effa`) |
| Koşudan sonraki fark | #293'e birleşmeden önce tek kod değişikliği eklendi: `0933d53`, müşterinin kapıda belirme mesafesi 0,3 → 0,1 wu (`CustomerView.cs`). Bu raporun sonuçlarını değiştirmez; kareler bu değişiklikten öncedir |
| Unity | 6000.7.0f1, derleme 0 hata, Generate All katalog geçerli |
| Rebuild All Scenes ×2 | İkinci koşunun fark özeti birincisiyle bayt bayt aynı. Yalnız bilinen gürültü değişti (TMP font SDF'leri, URP global settings, PackageManagerSettings); sahne/prefab/SO farkı yok |
| EditMode Run All | 1653 test: 1634 geçti, 0 kaldı, 19 atlandı (19'u da WP3 Monte Carlo testleri) |
| PlayMode Run All | 13/13 |
| Kit betiği testleri | 24/24 (Python). QA oturumunda ayrıca yeniden koşuldu: 24/24 |
| Duman testi | 65 geçti, 2 kaldı; ikisi de 3. basamakta üst basamak olmadığı için taşınmanın kapalı olması (bilinen) |
| QA kareleri | 1920×1080 (16:9), yeni oyun (seed 7), Liman, 1. basamak, 10×10 ana salon. Commit'lenmeyen geçici bir Play aracıyla çekildi. Yerleştirme `PlacementModeController` üzerinden; nakde $200.000 eklendi; kayıt 3. yuvada denendi. İki koşuda da Unity hatası 0 |

## Kabul maddeleri

| Madde | Sonuç | Kanıt |
| --- | --- | --- |
| (a) Tek duvar yüksekliği | **KISMEN** | **Kit yolu tamam:** yükseklik `VenueGridKitMetrics`'ten gelir (147 px, anma 1,15 wu); çizim ve kamera bunu kullanır. Karede iki duvar da ~155 px = 1,15 wu ([03](m13_r2/03_bos_uisiz.png)). `Metrics_MatchGridKitContract`, `PivotsJson_MatchesMetricsConstants` ve `Framing_UsesGridKitWallHeightNotLegacy` yeşil. **Eksik:** maddenin "ayrım kalkar" kısmı karşılanmıyor. `VenueWallMetrics.WallRenderHeight` (1,85) ve `VenueLayoutDefaults.WallHeightWorld` (1,9) duruyor; `VenueRoomRenderer`'da zemin türüne özgü dört ölçek sabiti (`FloorScaleWood/Carpet/Tile/Concrete`) duruyor. 2. ve 3. basamak bunlarla çiziliyor ([T2 karesi](m13_r2/smoke_25_tier2_night.png)). `docs/MODULES.md` M13 "Asset ihtiyacı" bu tabloyu M13 devam sonuna kadar yer tutucu saydığı için madde metniyle çelişiyor |
| (b) Kit betiği ve testleri | **KISMEN** | 24/24 yeşil; iki ayrı üretim bayt bayt aynı; depodaki 24 parça PNG'si betiğin çıktısıyla piksel piksel aynı; renkler tek `SKINS` sözlüğünden. Duvar yüzü köşede tek dikey çizgide buluşuyor, pah yok. **Eksik:** "dikiş yok" köşe kapağında sağlanmıyor (QA-08). Test bu kalıntıyı biliyor ve 8 piksele kadar kabul ediyor (`test_bilinear_seam_invisible_vs_old_geometry`) |
| (c) Ana salon yalnız kitle | **GEÇTİ** (1. basamak, yalnız ana salon) | Logda başlangıçta ve üç stilde `gridKit=True`. Karelerde iki arka duvar, dört katman (kapak, yüz, lambri, süpürgelik), ızgara zemin, tek dikdörtgen oda; neon ve doku yok ([03](m13_r2/03_bos_uisiz.png)). Sol ve sağ parça ayrı sprite, kit çiziminde flipX kullanılmıyor. **Kapsam notu:** kod okumasına göre 1. basamakta ikinci bir oda açılınca (`OwnsOnlyMainHall`) ana salon da eski çizime döner; karesi yok |
| (d) Yerleştirme, taşıma, döndürme, sıralama | **GEÇTİ** | Dört dönüş: 0/180 düz, 90/270 flipX (log + [04](m13_r2/04_dort_donus.png)). Taşıma: masa (4,4) → (6,2) ([önce](m13_r2/07_mod_yok.png), [sonra](m13_r2/07d_tasindi.png)). Çöplü hücreye yerleştirme reddedildi (`blocked_by_trash`); eşya çakışması testlerle kapsanıyor. Önde/arkada sıralama doğru ([10_gece_10](m13_r2/10_gece_10.png), [11_kapi_02](m13_r2/11_kapi_02.png)). `VenueDepthSortingTests` 4/4, `VenueGridKitPlannerTests` 47/47, `PlacementPlanTests` 21/21, `BuildServiceTests` 25/25, `GridValidatorTests` 11/11. Eşya içinden yürüme ayrı bulgudur: QA-09 |
| (e) Kayıtlı yerleşimler | **GEÇTİ** | 4 masa + 4 koltuk takımı: `KAYIT: yaz=True oku=True ayni=True`; yüklenen oda aynı ([05](m13_r2/05_kayit_yuklendi.png)). `SaveFileStoreTests` 32/32, `SaveSlotTests` 15/15, `SurfaceStyleRecordTests` 7/7 (stil alanı olmayan eski kayıt dahil). Eski sürümden kalma gerçek bir kayıt dosyası denenmedi |
| (f) Testler, Rebuild, bayat asset | **GEÇTİ** | WP4 119/119, RP1 181/181, `VenueDepthSortingTests` 4/4, `StaleGeneratedAssetGuardTests` 4/4. Rebuild ×2 sonucu koşu bilgisine dayanır; ayrı logu kanıt klasöründe yok |
| (g) Lisans/atıf | **GEÇTİ** | Parçalar kendi betiğimizden; `CREDITS.md`'de duvar/zemin için harici paket kaydı yok ve gerekmiyor |
| (h) Ayrı QA karesi + log | **GEÇTİ** | Bu rapor, 20 kare, iki QA logu, duman testi logu ve NUnit sonuçları |

## Önceki tur bulguları

| No | Sonuç | Beklenen | Gerçek (bu tur) |
| --- | --- | --- | --- |
| M13-QA-01 garson oda dışında | **GEÇTİ** | Personel oda içinde | 14 gece karesinin hepsinde garson bar yanında ve oda içinde, hücre ~(5,8) ([10_gece_10](m13_r2/10_gece_10.png)). Logdaki dört "DISARIDA" işareti ölçüm kaymasıdır; ayak noktasına göre kişiler (1,1) ve (5,0) hücresinde, yani içeride. Duvara bitişik bar durumu karede yok; `VenueStaffConfinementTests` 6/6 ile kapsanıyor |
| M13-QA-02 kamera yan payı | **GEÇTİ** | Oda kenarı kırpılmaz, pay kalır | Panel açık: solda ~40 px, sağda panele ~36 px ([01](m13_r2/01_bos_panel_acik.png)). Panel kapalı: solda 270, sağda 272 px; üstte HUD'a 28 px, altta 122 px ([02](m13_r2/02_bos_panel_kapali.png)). Yalnız 16:9 |
| M13-QA-03 dikiş ve gölge bandı | **KISMEN** | Dikiş yok, tabanda sert gölge yok | **Düzelen:** duvar yüzü boyunca parlaklık sapması 0,00, lambride ≤0,07 (üç stilde); hücre dikişi yok. Süpürgeliğin altında zemin birkaç px içinde kendi rengine (195,152,99) dönüyor, gölge bandı yok. **Kalan:** köşe kapağındaki ince çizgi (QA-08, [03c](m13_r2/03c_bos_kose_yakin.png)) |
| M13-QA-04 `dark_slate` kontrastı | **GEÇTİ** | Zemin ve duvar arka plandan ayrışır | Arka plana göre: zemin 2,9:1, sol yüz 2,0:1, sağ yüz 2,4:1, kapak 8,1:1. Yüz/lambri 2,0–2,2:1, lambri/zemin 2,7–3,0:1 ([kare](m13_r2/08_stil_dark_slate.png)). Oda ve katmanlar rahat okunuyor. Kalan zayıf nokta: QA-12 |
| M13-QA-05 Kara Necmi balonu | **GEÇTİ** | Metin düğmenin altında kırpılmaz | Metin iki satır, düğmenin ~10 px altında başlıyor, balonun içinde bitiyor ([01](m13_r2/01_bos_panel_acik.png)). Görülen dört metnin hiçbirinde kırpılma yok. Alt boşluk ~6 px; üç satırlık bir metin sığmaz, böylesi görülmedi |
| M13-QA-06 yerleştirme modunda kararma | **GEÇTİ** | Oda ve kişiler kararmaz | Mod kapalı/açık ([07](m13_r2/07_mod_yok.png) / [07b](m13_r2/07b_yerlestirme_modu.png)): zemin, iki duvar ve lambri değerleri birebir aynı. Hayalet, ipucu ve kişi bölgesi dışında ortalama parlaklık 78,40 → 78,41 (%0 kararma) |
| M13-QA-07 kapı boşluğu | **GEÇTİ** | Kapı çizilir, müşteri oradan girer | Sağ duvarda söve ve lentolu açıklık var ([03b](m13_r2/03b_bos_kapi_yakin.png)), üç stilde de çiziliyor. Çizilen kapı ile rota kapısı aynı hücre: (5,0). Önü kapanınca ikisi birlikte (4,0)'a geçiyor ([06](m13_r2/06_kapi_onu_dolu.png)), satılınca (5,0)'a dönüyor. Müşteri eşikte (2,75 / −1,125) doğuyor. Kapı hücresindeki kişi duvarın önünde, doğru sırada ([10_gece_11](m13_r2/10_gece_11.png)) |

## Yeni bulgular

| No | Önem | Kare | Beklenen | Gerçek |
| --- | --- | --- | --- | --- |
| **M13-QA-08** Köşe kapağında dikiş | Düşük | [03c](m13_r2/03c_bos_kose_yakin.png), [03](m13_r2/03_bos_uisiz.png) | Kapak bandı köşede tek parça okunur | İç köşeden sağ üste giden ~15 px'lik ince koyu çizgi. Parlaklık 215 → ~189 (yaklaşık %12). Üç stilde ve normal yakınlıkta da var. Köşe parçası ile ilk sağ segmentin birleşiminde |
| **M13-QA-09** Gezinen konuklar eşyanın içinden yürüyor | Orta | [10_gece_09](m13_r2/10_gece_09.png), [10_gece_02](m13_r2/10_gece_02.png) | Kişi eşyanın önünden ya da arkasından dolaşır | 09: konuğun ayağı masanın 2×2 ayak izinin içinde, hücre (3,4); masanın içinde duruyor gibi. 02: bir konuk koltuğun üstünde, biri barın içinde (başı barın arkasında, ayağı önünde). Sıralama hatası değil: ortam konukları hedefe düz çizgide gidiyor (`CustomerView.WalkTo`), yalnız hedef hücre eşyadan kaçınıyor. Müşteri rotalarında görülmedi. M13 öncesinden kalmış olabilir; eski sürümle karşılaştırılmadı |
| **M13-QA-10** Koltuk takımı ayak izinden büyük | Orta | [04](m13_r2/04_dort_donus.png) | Eşya ayak izine ve zemine sığar | Genişlik ~242 px, 2×1 ayak izi ~203 px (yaklaşık %20 fazla). Ön kenarda 90/270 dönüşte koltuk zemin kenarının ~20 px altına taşıyor, ayakları boşlukta. Bitişik takımlar iç içe geçiyor |
| **M13-QA-11** Dünya etiketleri okunmuyor | Düşük | [07](m13_r2/07_mod_yok.png), [08 kapı](m13_r2/08_stil_dark_slate_kapi.png) | "Closed · no dealer" okunur | 1920×1080'de yazı ~20×2 px; ancak yakın çekimde seçiliyor. Gece "+$" gelir etiketi de çok küçük ([11_kapi_02](m13_r2/11_kapi_02.png)). Turuncu "!" işareti görünür. M13 kaynaklı olduğu doğrulanamadı |
| **M13-QA-12** `dark_slate`'te kapı açıklığı lambriye karışıyor | Düşük | [08 kapı](m13_r2/08_stil_dark_slate_kapi.png) | Açıklığın sağ kenarı seçilir | Açıklık/lambri kontrastı 1,12:1 (`warm_wood` 1,7:1, `mint_teal` 2,8:1). Açıklığın alt sağ kenarı lambriyle birleşiyor; söve tarafı net (4,1:1). Stil seçme arayüzü bu dilimde olmadığından etkisi sınırlı |

**Numara verilmeyen gözlemler**

- Zemin çizgileri ince (`warm_wood`): çizgi boyunca kontrast medyanı 1,16:1, çizgi uzunluğunun ~%10'unda 1,05'in altında. Izgara yine de okunuyor. Çizgi ayrıca çizilmiyor, parça kenarının yumuşatılmasından doğuyor; görünürlüğü çözünürlüğe göre değişebilir.
- Kapı açıklığı (söveyle ~51 px) bazı kişilerden dar (şapkalı turist ~62 px); boyu yetiyor.
- Masa ışığı masanın ve öndeki kişilerin rengini belirgin açıyor. Bilinçli tercih olabilir.

## #203 insan kapısı ön kontrolü

| Kapı maddesi | Ön kontrol | Not |
| --- | --- | --- |
| İki arka duvar katmanlı, aynı yükseklikte, köşe kare, dikişsiz | Hazır, bir küçük kusurla | Yükseklik eşit (~155 px), dört katman seçiliyor, köşe düz. Kapakta ince çizgi: QA-08 ([03c](m13_r2/03c_bos_kose_yakin.png)) |
| Zemin ızgara olarak okunuyor | Hazır | Hücreler seçiliyor; çizgiler ince ([01](m13_r2/01_bos_panel_acik.png), [mint_teal](m13_r2/08_stil_mint_teal.png)) |
| Yerleştir / taşı / döndür | Hazır | Üçü de çalıştı ([04](m13_r2/04_dort_donus.png), [07b](m13_r2/07b_yerlestirme_modu.png), [07d](m13_r2/07d_tasindi.png)). Koltuk ön kenara konursa QA-10 görülür |
| Müşteri masanın önünde ve arkasında doğru sırada | Hazır, uyarıyla | Önde/arkada sıra doğru ([10_gece_10](m13_r2/10_gece_10.png), [11_kapi_02](m13_r2/11_kapi_02.png)). Gezinen konuk masanın içinden geçerse QA-09'dur |

## Kareler (`docs/qa/m13_r2/`)

| Kare | Gösterdiği |
| --- | --- |
| [01_bos_panel_acik](m13_r2/01_bos_panel_acik.png) | Panel açık: yan pay, balon metni |
| [02_bos_panel_kapali](m13_r2/02_bos_panel_kapali.png) | Panel kapalı: yan pay |
| [03_bos_uisiz](m13_r2/03_bos_uisiz.png) | Duvar katmanları, eşit yükseklik |
| [03b_bos_kapi_yakin](m13_r2/03b_bos_kapi_yakin.png) | Kapı boşluğu |
| [03c_bos_kose_yakin](m13_r2/03c_bos_kose_yakin.png) | Köşe ve kapaktaki çizgi (QA-08) |
| [04_dort_donus](m13_r2/04_dort_donus.png) | Dört dönüş, koltuk taşması (QA-10) |
| [05_kayit_yuklendi](m13_r2/05_kayit_yuklendi.png) | Kayıt yüklendikten sonra aynı yerleşim |
| [06_kapi_onu_dolu](m13_r2/06_kapi_onu_dolu.png) | Kapı (4,0)'a geçti |
| [07_mod_yok](m13_r2/07_mod_yok.png) | Yerleştirme modu kapalı; küçük etiket (QA-11) |
| [07b_yerlestirme_modu](m13_r2/07b_yerlestirme_modu.png) | Yerleştirme modu açık, kararma yok |
| [07d_tasindi](m13_r2/07d_tasindi.png) | Masa taşındı |
| [08_stil_dark_slate](m13_r2/08_stil_dark_slate.png) | `dark_slate` kontrastı |
| [08_stil_dark_slate_kapi](m13_r2/08_stil_dark_slate_kapi.png) | Kapı/lambri karışması (QA-12) |
| [08_stil_mint_teal](m13_r2/08_stil_mint_teal.png) | `mint_teal` stili |
| [10_gece_02](m13_r2/10_gece_02.png) | Koltuk üstünde ve bar içinde konuk (QA-09) |
| [10_gece_09](m13_r2/10_gece_09.png) | Masa içinde konuk (QA-09) |
| [10_gece_10](m13_r2/10_gece_10.png) | Masanın önünde/arkasında kişiler, garson içeride |
| [10_gece_11](m13_r2/10_gece_11.png) | Kapı hücresindeki kişi |
| [11_kapi_02](m13_r2/11_kapi_02.png) | Müşteri krupiye ve masanın arkasından geçiyor |
| [smoke_25_tier2_night](m13_r2/smoke_25_tier2_night.png) | 2. basamak eski çizimde |

## Sınırlar

- Yalnız 16:9 (1920×1080) sınandı.
- Yerleştirme denetleyici üzerinden yapıldı; elle fare ve klavye kullanılmadı. Dönüşler yerleştirme anında denendi, yerleşmiş eşyayı döndürme yalnız testle kapsandı.
- Müşterinin eşikten geçtiği an karede görünmüyor. Sınanan kodda müşteri eşikte saydam başlayıp ilk 0,3 wu'da beliriyordu; kareler bu ana denk gelmedi. `0933d53` bu mesafeyi 0,1 wu'ya indirdi, yeni hali bu turda karelenmedi (#201 raporunda oyunda doğrulandığı yazıyor). Giriş, log konumlarından ve sonraki karelerden doğrulandı.
- 1. basamakta ek oda açılınca eski çizime dönüş kareyle sınanmadı.
- Arayüzlü karelerde canvas'lar kamera moduna alındığı için canvas'lar arası üst üste binme gerçek oyundan farklı olabilir. İpucu kutusunun yeri ve gece karelerinde oda dışında görünen jeton efekti bu yüzden bulgu yazılmadı: doğrulanamadı.
- Duvar dibindeki çöp yığını M15'te kalkacak ayrı iştir (D-30 A), bulgu sayılmadı.
- Ölçümler JPG karelerden alındı; birkaç seviyelik sapma olabilir.

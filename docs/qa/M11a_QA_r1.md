# M11a QA raporu — 1. tur (issue #225)

Bu rapor yalnız bulgu yazar; kod, sahne ve asset düzeltmesi içermez. Kararlar kare, piksel ölçümü, log, test sonucu ve kod okumasına dayanır. Kriter metni `docs/MODULES.md` M11a'dan aynen alındı ve kelimesine göre değerlendirildi.

## Sonuç

| | GEÇTİ | KISMEN | KALDI |
| --- | --- | --- | --- |
| Kabul maddeleri (a)–(i) | 4 (e, f, h, i) | 4 (a, b, c, g) | 1 (d) |

- Bulgu: 10 (1 yüksek, 5 orta, 4 düşük).
- **M11a bu haliyle kabul kriterini karşılamıyor.** Engelleyen madde (d): gelir dilimi bitince HUD nakit sayacı yukarı saymıyor (QA-01).
- (d) için karar gerekiyor: nakit kasaya yalnız gece sonunda yazılıyor. Kriter mi değişecek, HUD'un gece içi davranışı mı?
- (g) için karar gerekiyor: "kapanır" tam sıfır mı demek? `docs/FEEL_PASS_TIER1.md` "≥%80 azalır ya da kapanır" diyor, M11a kriteri yalnız "kapanır" diyor.

## Koşu bilgileri

| Konu | Değer |
| --- | --- |
| Sınanan kod | PR #302'nin dalı `issue-223-m11a-coinfly`, commit `0f6dc17`. Bu rapor yazılırken birleşmemişti |
| Oturumlar | Kareleri #223'ü yapan oturum çekti, değerlendirme bu işi yapmamış ayrı bir QA oturumunda yapıldı |
| Unity | 6000.7.0f1; iki QA koşusunda da Unity hatası 0 |
| EditMode Run All | 1674 test: 1655 geçti, 0 kaldı, 19 atlandı (19'u da WP3 Monte Carlo). NUnit XML'i okundu |
| PlayMode Run All | 13/13. Koşan kişinin beyanı; XML yok, bağımsız doğrulanamadı |
| Generate All + Rebuild ×2 | İkinci koşunun farkı aynı, sahne/prefab/SO farkı yok. Beyan; log yok, bağımsız doğrulanamadı |
| QA kareleri | 1920×1080, 29 dizi, 1223 kare. Yeni oyun (seed 7), Liman, 1. basamak; 2 masa, 1 koltuk takımı, 2 krupiye, 1 garson. Commit'lenmeyen geçici bir Play aracıyla çekildi |
| Gece | 4 gelir dilimi (0–3). Dilim 0 filme alınmadı. Dilim 1 ve 3 Reduce Motion kapalı, dilim 2 açık. Dilimler 3x hızda, yürüyüş 1x hızda çekildi |

## Kabul maddeleri

"RM" = Reduce Motion. Ölçekler dinlenme ölçeğine göredir.

| Madde | Sonuç | Kanıt |
| --- | --- | --- |
| (a) Tüm butonlar basılınca sıkışıp geri zıplar ve tık sesi çalar | **KISMEN** | **Sıkışma:** 96 farklı etkin düğmenin 87'si küçülüp geri dönüyor (en küçük 0,92–0,977). 9'unda ölçek hiç değişmiyor (1,000..1,000): QA-04. "Tüm" karşılanmıyor. **Ses:** 25 gerçek tıklamanın 25'inde ses çaldı; `UiButtonSound` olan 72 düğmenin hepsinde ses tetiği çalıştı. Ses için ölçülmeyen 9 düğme var (3 yazı boyu, kayıt Load/Delete, 3 harita pini, Barbut kartı); kodlarında `AudioManager.Click()` çağrısı duruyor. Pasif 14 düğme sınanmadı ([01](m11a_r1/01_buton_tiklama.jpg), [13](m11a_r1/13_sikismayan_dugmeler.jpg)) |
| (b) Paneller/kartlar pop-in ile açılır (ortak yardımcıdan; test süre/ölçek değerlerini doğrular) | **KISMEN** | **Var:** SETTINGS, STAFF, WARDROBE 0,900 → 1,010 → 1,000, ~0,2 s, ortak `UiPanelTween` ([02](m11a_r1/02_panel_personel.jpg)). LOAD GAME 0,980 → 1,000, taşma yok, ortak `UiPopTween`. **Yok:** City rankings ve karakter yaratma ilk karede tam boy; PLAN kendi koduyla kayıyor ([03](m11a_r1/03_panel_popin_yok.jpg)). Kartlarda açılış ölçeği hiç görülmedi: QA-03. Gece raporunda kodda var, karede görünmüyor: QA-09. **Test:** `UiJuiceTests` 11/11; süre ve ölçek sabitlerini (0,22 s, 0,9, 0,92, 1,06 …) doğruluyor |
| (c) Her masa gelir dilimi sonunda masadan HUD nakit çipine uçan para + "+$X" | **KISMEN** | **Dilim 1:** iki masanın ikisinden de 4'er jeton çıkıyor, 0,6–0,8 s'de CASH çipine varıyor; "+$12" ve "+$11" ~1,2 s okunuyor ([04](m11a_r1/04_dilim1_masadan_para.jpg)). **Dilim 3:** jetonlar uçuyor ama masalar ve "+$39" yazıları bir kare sonra raporun altında kalıyor: QA-02 ([07](m11a_r1/07_dilim3_gece_raporu.jpg)). **Dilim 2 (RM açık):** yalnız yazı var, jeton yok ([06](m11a_r1/06_dilim2_reduce_motion.jpg)). **Dilim 0:** kare yok, doğrulanamadı. `CoinFlyPlanTests` 6/6 |
| (d) HUD nakit sayacı yukarı sayarak hedef değere ulaşır | **KALDI** | Dilim 1 ve 2'de HUD hep $4,500. Dilim 3'te $4,500 → $4,572 tek karede atlıyor, sayım yok: QA-01 ([05](m11a_r1/05_dilim1_hud_sayac.jpg), [07](m11a_r1/07_dilim3_gece_raporu.jpg)). Sayaç mekanizması çalışıyor: elle +$2,500 eklenince 36 ara değerle 0,91 s'de $4,000'a ulaştı ([08](m11a_r1/08_hud_sayac_2500.jpg)). Gelir diliminde bu mekanizma hiç devreye girmiyor |
| (e) Eşya satın alınıp yerleştirilince efekt + ses | **GEÇTİ** | Hi-Lo masası ve koltuk takımı: ölçek 0,900 → 1,010 → 1,000, ~0,22 s; ikişer ses (0–0,05 s). RM açıkken Barbut masası: ölçek 1,000 sabit, yine 2 ses ([09](m11a_r1/09_yerlestirme.jpg)). Kasa doğru düştü (6500 → 6100 → 4900 → 4500). İlk karedeki küçük kusur: QA-08 |
| (f) Yürüyende bob 2–4 px, durunca sıfır | **GEÇTİ** | **Müşteri:** yürüyen 9 kişinin hepsinde en çok 3,4 px. Dururken 53.177 örneğin hepsinde 0,00 px. **Garson:** 4 devriye parçasında en çok 3,2–3,6 px (konumdan hesaplandı) ([10](m11a_r1/10_yuruyus.jpg)). `WalkBobTests` 6/6. **Not:** duran kişide ayrı bir nefes hareketi sürüyor (±2 px, 1,8 s). Bu, yürüme bob'u değil, eskiden beri olan efekt. Kriter "tamamen hareketsiz" demekse karşılanmıyor |
| (g) RM açıkken sallanma/zıplama kapanır, sayaç anında hedefi gösterir | **KISMEN** | **Sayaç: tamam.** $4,000 → $6,500 ilk karede (0,002 s) ([08](m11a_r1/08_hud_sayac_2500.jpg)). **Kapanan:** düğme ölçeği (ana menüde 6/6 düğmede 1,000), yerleştirme, yürüme bob'u, nefes hareketi, uçan jeton, yazının yükselmesi. **Kapanmayan:** dönen jeton + ışık halkası, olay işaretinin nabzı, panel ölçeği (0,980 → 1,002), yürüyüş yalpası (±0,4°): QA-05 ([12](m11a_r1/12_reduce_motion_kalan_hareket.jpg)) |
| (h) QA kare dizisi en az 3 kare/sn | **GEÇTİ** | 29 dizinin en yavaşı 12,2 kare/sn; iki kare arası en çok 0,115 s. Tablo aşağıda |
| (i) `UIS/JuiceFeedbackMathTests`, `UXDEF/UiG4JuiceTests` yeşil | **GEÇTİ** | 17/17 ve 12/12 (NUnit XML) |

## Bulgular

| No | Önem | Kanıt | Beklenen | Gerçek |
| --- | --- | --- | --- | --- |
| **M11a-QA-01** HUD nakit sayacı gelir diliminde saymıyor | **Yüksek** | [05](m11a_r1/05_dilim1_hud_sayac.jpg), [07](m11a_r1/07_dilim3_gece_raporu.jpg) | Jetonlar varınca nakit yukarı sayar | Dilim 1'de jetonlar çipe varıyor, çip yeşil parlayıp büyüyor ama sayı $4,500 kalıyor; oyuncuya "para geldi" deyip aynı sayıyı gösteriyor. Dilim 2'de de değişmiyor. Dilim 3'te sayaç 72 doları tek karede atlıyor. Masalardaki yazılar da kasayla eşleşmiyor: dilim 1–3'te toplam +$146 yazıyor, gece sonunda kasa +$72 artıyor (gelir $203, gider $131). Olası neden: gelir kasaya yalnız gece sonunda yazılıyor (`NightSimulator.cs:264`); para gelmemişse HUD yalnız parlıyor (`HudController.cs:546`); rapor açılırken sayaç doğrudan son değere çekiliyor (`NightReportPanel.cs:1063`) |
| **M11a-QA-02** Son dilimde "+$X" raporun altında kalıyor | Orta | [07](m11a_r1/07_dilim3_gece_raporu.jpg) | Son dilimde de para akışı görülür | "+$39" yazıları yalnız bir karede, zaten soluklaşmış ekranda görünüyor; 0,045 s'de rapor iki masayı da örtüyor. Jetonlar raporun arkasından çıkıp kararmış HUD'a gidiyor |
| **M11a-QA-03** Bazı panel ve kartlarda pop-in yok | Orta | [03](m11a_r1/03_panel_popin_yok.jpg) | Hepsi ortak yardımcıyla pop-in açılır | City rankings ve karakter yaratma ekranında hiç geçiş yok (ölçek ve saydamlık ilk karede son değerinde). PLAN sağdan 576 px kayıyor, ölçek değişmiyor, `PlanPanelSkin`'in kendi eğrisini kullanıyor. LOAD GAME'in açılışı %2, zor seçiliyor. PLAN katalog kartlarında ölçek oynamıyor. Kod okumasına göre gazete, telefon, kariyer özeti ve anlık olay kartı da ortak yardımcıyı çağırmıyor (kareyle sınanmadı). `UiJuice.PopIn`'i yalnız `ItemPlacementView` çağırıyor |
| **M11a-QA-04** 9 düğme basınca sıkışmıyor | Orta | [13](m11a_r1/13_sikismayan_dugmeler.jpg) | Tüm düğmeler sıkışıp geri zıplar | SETTINGS'te Fullscreen, Kara Necmi's tips, Reduce Motion ve Colorblind satırları ile 100/115/130% düğmeleri; STAFF'ta Assignments satırları; WARDROBE'da liste satırları. Ölçek 1,000..1,000. Hepsi oyun çalışırken kodla kuruluyor ve `UiButtonSound` taşımıyor; `AllButtonsJuiceTests` yalnız prefab'lara baktığı için yakalamıyor. Dört ayar satırı görünmez tıklama alanıdır; orada sıkışması beklenen parça görünen anahtardır |
| **M11a-QA-05** RM açıkken süren hareketler | Orta | [12](m11a_r1/12_reduce_motion_kalan_hareket.jpg), [02](m11a_r1/02_panel_personel.jpg) | Sallanma/zıplama kapanır | **Hiç azalmayan:** gece jetonunun dönmesi ve ışık halkasının patlaması; masadaki olay işaretinin nabzı (≈%7, ≈2 s). `VenueNightFx.cs` ve `InstantEventBar.cs:1014` RM ayarına bakmıyor. **Azalan ama kapanmayan:** SETTINGS/STAFF/WARDROBE ölçeği 0,980 → 1,002 (karede 1227 px panelde ≤5 px), yürüyüş yalpası ±0,4° (kapalıyken ±4°), krupiye salınımı ±0,15°. PLAN paneli RM'de de kayıyor (koda göre 115 px). Azalanlar gözle zor seçiliyor |
| **M11a-QA-06** Gece jeton efekti odanın dışında oynuyor | Orta | [11](m11a_r1/11_oda_disi_efekt.jpg) | Efekt odanın içinde, masaların yakınında | Dönen jeton ve ışık halkası odanın sağ altındaki boş koyu zeminde. Yürüyüş (RM açık), dilim 1 ve dilim 3 öncesi karelerde görüldü. Dünya nesnesidir, canvas'ın kameraya alınmasıyla ilgisi yok. Olası neden: konum yeni odadan değil, basamağın eski oda düzeninden seçiliyor (`VenueNightFxPlanner.BuildCyclePlacements`) |
| **M11a-QA-07** Sıkışma çok hafif, geri zıplama taşması yok | Düşük | [01](m11a_r1/01_buton_tiklama.jpg) | Basış elle hissedilir, düğme geri zıplar | 73 düğme `UiButtonHover`'ın hafif eğrisini kullanıyor: gerçek tıklamada en küçük 0,982–0,988, 405 px'lik SETTINGS'te ~7 px. Geri dönüşte taşma yok, hover boyuna (1,03) yumuşak dönüyor; SETTINGS'te tek karede 1,000'a atladı. Ortak yardımcının 0,92 → 1,06 eğrisi yalnız 12 düğmede. His farkı insan kapısında bakılmalı |
| **M11a-QA-08** Yerleşen eşya önce tam boy, sonra küçük görünüyor | Düşük | [09](m11a_r1/09_yerlestirme.jpg) | Eşya doğrudan pop-in'le belirir | Eşya bir kare 1,000 ölçekte çiziliyor, sonraki karede 0,900'a düşüp büyüyor. İki RM kapalı yerleştirmede de var. Olası neden: efekt bir kare sonra başlıyor (`ItemPlacementView.Update`) |
| **M11a-QA-09** Gece raporunun pop-in'i görünmüyor | Düşük | [07](m11a_r1/07_dilim3_gece_raporu.jpg) | Rapor 0,9'dan büyüyerek açılır | Panelin göründüğü ilk karede genişlik zaten 1202 px (son 1200 px). Son dilim anında ~0,18 s'lik takılma var; 0,22 s'lik açılış bunun içinde geçiyor. Editörde ve kare çekerken ölçüldü; build'de doğrulanamadı |
| **M11a-QA-10** Rapor kapanırken alttaki eski çerçeve görünüyor | Düşük | [14](m11a_r1/14_rapor_kapanis.jpg) | Panel tek parça söner | Panel saydamlaşınca altından ikinci bir çerçeve (ampuller, zil, para destesi) çıkıyor; ~0,07 s sürüyor |

**Numara verilmeyen gözlemler**

- Masa yerleştirilince odadaki konuk bir karede başka yere ışınlanıyor; ilk karede yeni masanın içinde duruyor ([09](m11a_r1/09_yerlestirme.jpg), birinci sıra).
- Konuklar sık sık üst üste biniyor; dört kişi tek noktada toplanabiliyor ([10](m11a_r1/10_yuruyus.jpg), ikinci sıra).
- Yürüyen kişi durunca bob 3,4 px'ten tek karede sıfıra iniyor. Yürüyüşün ilk ~0,2 s'sinde nefes hareketi de eklendiği için toplam 5,3 px'i buluyor.
- SETTINGS (mekân): "Save & return to menu" yazısı panelin alt çerçeve çizgisinin üstüne biniyor. WARDROBE: "Buy $600" düğmenin sağ kenarına, "brings more VIPs." kutunun altına dayanıyor ([15](m11a_r1/15_diger_gorsel_kusurlar.jpg)).
- WARDROBE açılırken Necmi balonu ~0,1 s panelin üstünde kalıp birden kayboluyor ([15](m11a_r1/15_diger_gorsel_kusurlar.jpg)). Canvas'lar kameraya alındığı için gerçek oyunda farklı olabilir.
- Uçan jetonların kendi sesi yok (`CoinFlyFx`'te ses çağrısı yok). Kriter ses istemiyor.

## Kare dizileri

Ham kareler büyük olduğu için depoya eklenmedi; her diziden seçilen kareler aşağıdaki montajlarda. "En uzun ara" iki kare arasındaki en uzun süredir.

| Dizi | RM kapalı: kare / hız / en uzun ara | RM açık: kare / hız / en uzun ara |
| --- | --- | --- |
| Ana menü SETTINGS tıklaması | 38 / 40,5 kare/sn / 0,038 s | 39 / 41,7 / 0,054 s |
| LOAD GAME paneli | 22 / 37,8 / 0,062 s | 18 / 36,1 / 0,059 s |
| Karakter yaratma | 18 / 30,6 / 0,057 s | 15 / 30,2 / 0,072 s |
| City rankings | 24 / 41,0 / 0,063 s | 18 / 37,5 / 0,070 s |
| PLAN paneli | 17 / 27,6 / 0,070 s | 17 / 34,1 / 0,044 s |
| STAFF paneli (boş) | 27 / 46,0 / 0,040 s | 18 / 37,1 / 0,044 s |
| STAFF paneli (3 personel) | 20 / 34,2 / 0,058 s | 15 / 29,6 / 0,063 s |
| WARDROBE paneli | 23 / 39,1 / 0,044 s | 20 / 40,5 / 0,054 s |
| SETTINGS paneli (mekân) | 22 / 36,6 / 0,063 s | 19 / 39,2 / 0,062 s |
| Nakit +$2,500 | 69 / 42,4 / 0,056 s | 42 / 40,2 / 0,077 s |
| Masa yerleştirme | 36 / 35,5 / 0,075 s | 41 / 40,0 / 0,066 s |
| Koltuk yerleştirme | 42 / 40,3 / 0,055 s | — |
| Yürüyüş | 74 / 12,2 / 0,115 s | 50 / 12,4 / 0,086 s |
| Gelir dilimi 1 | 94 / 41,8 / 0,031 s | — |
| Gelir dilimi 2 | — | 88 / 39,3 / 0,030 s |
| Gelir dilimi 3 + rapor | 207 / 41,0 / 0,045 s | — |
| Rapor kapanışı | 90 / 44,0 / 0,028 s | — |

## Kareler (`docs/qa/m11a_r1/`)

| Montaj | Gösterdiği | RM |
| --- | --- | --- |
| [01_buton_tiklama](m11a_r1/01_buton_tiklama.jpg) | SETTINGS düğmesine tıklama, ölçülen ölçekler | kapalı + açık |
| [02_panel_personel](m11a_r1/02_panel_personel.jpg) | STAFF panelinin pop-in'i, genişlik ölçümü | kapalı + açık |
| [03_panel_popin_yok](m11a_r1/03_panel_popin_yok.jpg) | Pop-in'i olmayan üç panel (QA-03) | kapalı |
| [04_dilim1_masadan_para](m11a_r1/04_dilim1_masadan_para.jpg) | İki masadan jeton ve "+$X" | kapalı |
| [05_dilim1_hud_sayac](m11a_r1/05_dilim1_hud_sayac.jpg) | Jeton varınca değişmeyen sayı (QA-01) | kapalı |
| [06_dilim2_reduce_motion](m11a_r1/06_dilim2_reduce_motion.jpg) | Jetonsuz dilim, yerinde duran yazı | açık |
| [07_dilim3_gece_raporu](m11a_r1/07_dilim3_gece_raporu.jpg) | Son dilim ve rapor (QA-01, 02, 09) | kapalı |
| [08_hud_sayac_2500](m11a_r1/08_hud_sayac_2500.jpg) | Sayacın sayması ve RM'de anında yazması | kapalı + açık |
| [09_yerlestirme](m11a_r1/09_yerlestirme.jpg) | Üç yerleştirme, eşya ölçeği (QA-08) | kapalı + açık |
| [10_yuruyus](m11a_r1/10_yuruyus.jpg) | Yürüyen konuk, bob ve yalpa değerleri | kapalı + açık |
| [11_oda_disi_efekt](m11a_r1/11_oda_disi_efekt.jpg) | Oda dışındaki jeton ve ışık halkası (QA-06) | kapalı + açık |
| [12_reduce_motion_kalan_hareket](m11a_r1/12_reduce_motion_kalan_hareket.jpg) | RM açıkken süren efektler (QA-05) | açık |
| [13_sikismayan_dugmeler](m11a_r1/13_sikismayan_dugmeler.jpg) | Sıkışmayan 9 düğme (QA-04) | kapalı |
| [14_rapor_kapanis](m11a_r1/14_rapor_kapanis.jpg) | Kapanışta görünen eski çerçeve (QA-10) | kapalı |
| [15_diger_gorsel_kusurlar](m11a_r1/15_diger_gorsel_kusurlar.jpg) | Kriter dışı metin ve balon kusurları | kapalı |

## Sınırlar

- Dilim 0 filme alınmadı. Raporun toplam geliri $203, dilim 1–3 toplamı $146; yani dilim 0'da da gelir vardı ($57) ama efekti görülmedi.
- Son dilim ve rapor RM açıkken çekilmedi.
- Ses "çalma komutu verildi" diye sayıldı; kulakla dinlenmedi. Ses türü (tık mı, başka mı) ayırt edilmedi.
- Tıklamalar olay zinciriyle verildi, elle fare ve klavye kullanılmadı. Gerçek tıklamada 10 düğme tıklama anında yeniden kurulduğu için geri dönüşü ölçülemedi.
- Personelden yalnız garson yürüdü. RM açık dizide garson yürümedi; o durum yalnız kod ve testle kapsanıyor. Barmen ve güvenlik bu koşuda yoktu.
- Karar kartı, anlık olay kartı, gazete, telefon ve kariyer özeti açılışları filme alınmadı.
- Yalnız 1920×1080, 1. basamak ve Editör sınandı; build sınanmadı.
- Arayüz canvas'ları kameraya alınarak çekildi; canvas'lar arası üst üste binme gerçek oyunda farklı olabilir. QA-02'de jetonlar ve raporun sırası bundan etkilenebilir, raporun masaları örtmesi etkilenmez.
- Piksel ölçümleri JPG karelerden alındı; ±1 px sapma olabilir.

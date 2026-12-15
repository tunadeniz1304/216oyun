# House Edge — QA Tur 8 Raporu (Görsel Kapı v2 Doğrulaması)

- Tarih: 2026-12-15, dal: `qa/wave1-retest8` (main @ 08fca1b: FIX-1…FIX-5 + RP-1…RP-5 + D-28)
- Yöntem: VISUAL_GATE.md v1 kriterleri + bağımsız denetim (`VISUAL_GATE_r7.md`, ortalama 1,66) ve VP7 düzeltme listesi (`VISUAL_PUNCHLIST_r7.md`, P0=25 madde) esas alındı. Kareler aynı commit'ten, duplicate kontrolü temiz (36 kare, byte-özdeş yok; `11_event` kasıtlı kopya silindi, kanıt `06b_instant_event`).
- Derleme 0 hata; `Generate All` + `Rebuild All Scenes` sonrası konsol temiz (1 bilgilendirme uyarısı: decision_raid weight 0).
- EditMode: **935/935 geçti** (76 sınıf, MonteCarlo hariç; main'deki 916 geçen + yeni RP sınıfları).
- Duman: resmi koşu ana menü → karakter (Lucky Tony profili) → öğretici → sokak → CityMap → mekân (ara sahne+gazete) → Plan (yerleştirme modu) → gardırop/personel → gece → tier2/tier3 debug taşınma+geceler → manuel slot kaydı → slot panelinden yükleme. Kareler: `qa8/screens/` + `references/out/onizleme/r8/`.

## Bu turda düzeltilenler (bu dalda)

- **HUD ısı etiketi:** `HEATLABEL` bitişik yazısı → `HEAT METER` (`SceneBuilder.Hud.cs` fazladan argüman kaldırıldı). Karelerde doğrulandı.
- **Ana menü:** Kapsül başlık metni yanlış üst öğedeydi (ekran ortasında hayalet `HOUSE EDGE` + üstte boş kapsül) → kapsülün içine bağlandı; QUIT hayalet varyanttan standart kapsüle çevrildi. `01_mainmenu.png`'de doğrulandı.
- **Sokak çipleri:** Çip sprite'ı düğme Image'ını tamamen kaplıyordu (kapı (a) bileşeni 3.258 px); küçük çocuk ikona taşındı, ölçümde bileşen kalktı.
- r7'den korunan düzeltmeler doğrulandı: 4 anlatı panelinde tembel kurulum (slot/gazete/ara sahne açılıyor), gazete koyu mürekkep metinler.

## Görsel kapı tablosu (r7 bağımsız puan → r8 kapı puanı)

r7 puanı: bağımsız denetimdeki tavansız benzerlik puanı. r8 puanı: bu turdaki kapı puanı ((a)/(b) kalırsa 1; (e)/(f)/(g) kalırsa en fazla 2). **Geçen: 0/36. Kapı puanı ortalaması: 1,53** (r7 QA kapı ortalaması 1,35; bağımsız benzerlik ortalaması r7'de 1,66 → r8'de ~2,5).

| Ekran | Ref | r7 | r8 puan | Sonuç | Bulgular |
|---|---|---|---|---|---|
| 01_mainmenu | R-11 | 3 | 2 | KALDI | (f) parlaklık 23,9; (e) sorumluluk notu ~17 px. Dikiş/hayalet yazı düz center, kapsül başlık ve QUIT kapsülü doğru. |
| 02_character | R-11 | 2 | 1 | KALDI | (a) `Unnamed "?"` artığı sürüyor; (g) BOSS PROFILE kartı ~%80 boş; (f) düzlük %80. Üç sütun + podyum + tam swatch etiketleri doğrulandı. |
| 02b_randomize | R-11 | 2 | 2 | KALDI | (f)(g) aynı notlar; artıksız. |
| 02c_attributes | R-11 | 2 | 2 | KALDI | (f)(g) aynı notlar. |
| 03_tutorial | R-18 | 2 | 1 | KALDI | (b) `Hi-Lo case` spot etiketi balonun üst kenarı altında kesik; (e) gövde 20 px/ipucu 17 px. Sokak tam kanama + dengeli ışık doğrulandı. |
| 04_street_scene | R-18 | 2 | 1 | KALDI | (b) hover tooltip metni operatör chibisiyle çakışıyor ("Catch risk" kesik). Necmi/operatörler zeminde, lamplı havuz dengeli. |
| 07_hud_goal | R-18 | 2 | 1 | KALDI | 04 ile aynı durumun tekrarı (tooltip çakışması). |
| 03_street_hand | R-13 | 2 | 1 | KALDI | (b) `Hi-Lo case` başlığı üst çerçeveye kesik. |
| 05_minitable_hilo | R-13 | 2 | 1 | KALDI | (b) başlık kesik; (a) temiz (çip bileşeni kalktı). |
| 05b_cheat_bar | R-13 | 1 | 2 | KALDI | Çubuk artık görünür (toast güvenli köşede, FIX-3 çalışıyor); (f) parlaklık 25,7. |
| 05c_craps | R-13 | 2 | 2 | KALDI | UNDER/OVER krem kapsül + koyu metin düzeldi (kontrast geçer); (f) 21,2. |
| 05d_shell | R-13 | 2 | 2 | KALDI | (f) 18,5. Kupalar temiz, sonuç şeridi akışı çalışıyor. |
| 06_street_report | R-09 | 2 | 2 | KALDI | (g) boş nokta satırları sürüyor; (f) 10,8. Üç sütun + net kartı + grafik var. |
| 12_report | R-09 | 2 | 2 | KALDI | (g) boş nokta satırları; (f) 31,3. DisplayName + Next goal doğru. |
| 08_citymap | R-04 | 3 | 2 | KALDI | (e) detay/milestone ince soluk metinler (~2,9:1). Diorama+liderlik+milestonlar+pinler güçlü; pin çakışması yok. |
| 08b_citymap_relocate | R-04 | 1 | 2 | KALDI | (f) 49,3. Taşınma detayı göründü (kesik kare düzeldi). |
| 09_venue_plan | R-19 | 1 | 1 | KALDI | (b) toast kutusu PLAN başlığını ve OPEN NIGHT köşesini kapatıyor. Host artık kapalı; BUILD MODE + kart kataloğu + hazırlık listesi görünür. |
| 15_placement_ghost | R-19 | 1 | 2 | KALDI | Hayalet kırmızı masa görünür oldu (host kapalı); (e) hazırlık metinleri ~12 px, (f) katalog kart görselleri minik. |
| 10_venue_night_crowd | R-17 | 1 | 2 | KALDI | Host kapalı, kalabalık görünür (~7 chibi); (c) merkez lamba parlaması figürleri yıkıyor; parlaklık 110 sınırda. |
| 06_venue_night | R-17 | 1 | 2 | KALDI | 10 ile aynı sahne anı; aynı (c) notu. |
| 06b_instant_event | R-15 | 1 | 1 | KALDI | (b) host/balon baskısı sürüyor; EVENT LOG kartı görünür oldu. |
| 13_minigame_roulette | R-21 | 1 | 1 | KALDI | (b) başlık doğru (HI-LO) ama görsel alan boş kahve; rulet preview çizilmiyor, eski RESULT satırı kalıyor. |
| 14_minigame_blackjack | R-12 | 1 | 1 | KALDI | (b/g) blackjack görseli yok (pasif sekme); host boş lacivert alan. |
| 08c_minigame_slot | R-12 | — | 1 | KALDI | Başlık/sekme doğru (`LUCKY SLOTS`, SLOT seçili) ama kabin görseli çizilmiyor; `Max $0` hatalı (kasa $215). |
| 08_minigame | R-13 | 1 | 1 | KALDI | (b/g) Hi-Lo oturumu görsel alanı boş kahve; kartlar görünmüyor. |
| 16_wardrobe | W2b | 1 | 1 | KALDI | (b) `CLOTHING SHOP` başlığı üstte kesik; toast kuyruğu öğe/Buy satırını kapatıyor. |
| 17_staff_panel | R-10 | 1 | 1 | KALDI | (b) toast panel köşesini kapatıyor; Candidates düğmesi artık satırla çakışmıyor (düzeldi). Morale çubuğu ASCII `#######---` olarak basılıyor. |
| 18_ranking | R-04 yard. | 2 | 2 | KALDI | (g) boş durum paneli %85 boş; (f) 23,8. |
| 19_decision_card | R-14 | 1 | 1 | KALDI | Final koşuda kart hiç çıkmadı (kanıt yok). Önceki koşuda host arkasında kaldığı loglandı. |
| 20_newspaper | R-07 | 1 | 1 | KALDI | (a) E6 ölçümü %0'a indi (yeni krem ton) ama (b) şablon basılı manşetiyle dinamik manşet çift yazıyor; tek kolon + foto + alıntı kutusu güçlü. Krem tek kolon FIX-5 doğrulandı. |
| 22_cutscene | R-08 | 2 | 2 | KALDI | Altın çerçeve + güvenli altyazı + SKIP doğrulandı (arka plan sızıntısı yok); (f) parlaklık 14,4 (tasarım gereği siyah bantlar). |
| 23_save_slots | R-11 yard. | 2 | 2 | KALDI | Başlık/kart ayrıldı, yarı saydam arka plan var; (f) parlaklık 10,7, düzlük %52,5, panel alt bandı boş. |
| 24_relocate_confirm_t2 | R-04 yard. | 2 | 2 | KALDI | (f) 28,9. İçerik temiz ve eksiksiz. |
| 25_tier2_night | R-16 | 1 | 2 | KALDI | Neon mor çok odalı gece görünür; kalabalık ~6-8 figür (hedef 20 ambient'in bir kısmı duvar arkasında); (f) 27,1. EVENT LOG kartı var. |
| 26_tier3_night | R-20 | 1 | 1 | KALDI | (b) toast kutusu PLAN başlığını/OPEN NIGHT köşesini kapatıyor; lüks kırmızı salon + ~10 figür görünür. |
| 27_settings | R-11 yard. | 2 | 2 | KALDI | (f) parlaklık 12,1 / kenar 0,0167. Panel yerleşimi temiz. |

## VP7 P0 kapanış tablosu

| VP7 | Konu | Durum (r8 kanıtı) |
|---|---|---|
| VP7-01 | Host 13 karede açık kalıp ekranı kapatıyor | **KISMEN KAPANDI** — faz kapısı çalışıyor (Plan/gece karelerinde host kapalı), ama katalog tıklaması hâlâ host önizlemesini gece boyunca açık bırakabiliyor (BUG-R8-01). |
| VP7-02 | Başlık/görsel uyumsuzluğu + boş içerik | **AÇIK** — Başlık/sekme senkronu düzeldi, ama Hi-Lo/slot/blackjack görsel alanları boş çiziliyor (BUG-R8-02). |
| VP7-03 | LAST NUMBERS beyaz kare | **KAPANDI** — Beyaz kare yok; panel boş durumda koyu alan (rulet önizlemesi oturumsuz). |
| VP7-04 | `BLACJACK` yazım hatası + başlık nefessizliği | **KAPANDI** (yazım) / başlık kesikliği sürüyor (BUG-R8-04). |
| VP7-05 | Toast host/bet rayını kapatıyor | **KISMEN KAPANDI** — Toast güvenli köşeye taşındı (05b çubuğu görünür), ama PLAN başlığını ve gardırop satırlarını hâlâ kapatıyor (BUG-R8-03). |
| VP7-06 | Sokak mini masa modalı | **KISMEN KAPANDI** — Çipler ve başlık düzeldi; başlık kesikliği sürüyor. |
| VP7-07 | Sokak dioramasının pencere dikdörtgeni | **KAPANDI** — Tam kanama diorama (03/04). |
| VP7-08 | Lamba aşırı pozlama | **KISMEN KAPANDI** — Havuz hâlâ parlak ama mekân okunuyor; tier1 merkez figürleri yıkıyor. |
| VP7-09 | Necmi duvar üstünde asılı | **KAPANDI** — Necmi/operatörler zeminde (04). |
| VP7-10 | Tooltip/etiket çakışması | **AÇIK** — Tooltip boyutu düzeldi (360×132) ama hover metni chibi'lerle çakışıyor (04/07). |
| VP7-11 | Balon modal/ekran üstüne biniyor | **KISMEN KAPANDI** — Modal açıkken kompakt balon alt şeritte; ipucu çakışması kalktı; spot etiketi ve cutscene altyazısı hâlâ balon altında (BUG-R8-06). |
| VP7-12 | Raporda boş nokta satırları | **AÇIK** — Nokta satırları sürüyor. |
| VP7-13 | 7-gece grafiği yumurta lekeleri | **KISMEN KAPANDI** — Düz çubuk grafik var (iki çubuk görünür); boş nokta satırları sürüyor. |
| VP7-14 | Total Cash çerçeveye dayanıyor, arkada plan | **KISMEN KAPANDI** — Total Cash hizalı; rapor arkasında plan paneli görünür durumda (modal karartma yetersiz). |
| VP7-15 | Gazete E6 kağıt/kesik manşet/boş foto | **KISMEN KAPANDI** — Tek kolon krem, foto+alıntı dolu, E6 %0; basılı manşet çifti sürüyor. |
| VP7-16 | Kayıt başlık çakışması + test adı + karanlık panel | **KISMEN KAPANDI** — Başlık ayrıldı, yarı saydam arka plan var; panel altı boş ve çok karanlık. |
| VP7-17 | Toast zamanlama çubuğunu kapatıyor | **KAPANDI** — Çubuk görünür (05b). |
| VP7-18 | UNDER/OVER kontrast ~1,5:1 | **KAPANDI** — Krem kapsül + koyu metin (05c). |
| VP7-19 | Karakter geliştirici artıkları/boş kartlar/küçük metin | **KISMEN KAPANDI** — `Unnamed "?"` ve BOSS PROFILE boşluğu sürüyor; adım tekrarı ve swatch kesikliği düzeldi. |
| VP7-20 | Harita detay kartı kontrast/kesik | **KISMEN KAPANDI** — Kesik satır kalktı; soluk ince metin kontrastı sürüyor. |
| VP7-21 | Ranking modalı boş | **AÇIK** — Boş durum mesajı panelin ~%85'i boş (içerik yokken de kart görünümü korunuyor). |
| VP7-22 | Cutscene arka plan sızıntısı | **KAPANDI** — Altın çerçeve + tam karartma + güvenli altyazı (22). |
| VP7-23 | HUD 12-13 px etiketler | **KISMEN KAPANDI** — Ana HUD etiketleri büyüdü; detay/milestone ikincil metinleri hâlâ küçük. |
| VP7-24 | chip_stack_10_a placeholder | **KISMEN KAPANDI** — Düğme zemini artık sprite ile dolmuyor; çip ikonlarının kendi açık zemini küçük kareler olarak seçiliyor. |
| VP7-49 | `Smoke Tester (YOU)` liderlikte | **KAPANDI** — Profil `Lucky Tony / Tony / Harbor Lounge`; liderlikte `Smoke Tester` yerine gerçek ad görünüyor (08: `YOU (#4)`/detail kartları temiz). |
| VP7-30 (P1) | Gece/tier kanıtı | **KISMEN KAPANDI** — Tier2/tier3 geceleri kareleri var; host baskısı ve kalabalık sayısallığı sürüyor. |

## Yeni/açık bug'lar (BUG-R8)

- **BUG-R8-01 (major, b)** — Host önizleme paneli Plan/gece sırasında açık kalıp içeriği kapatıyor; `IsOpen=false` iken görünür panel (katalog tıklaması/seçim yolu `Open()` dışından aktive ediyor olabilir). Etkilenen: `09`, `15`, `10`, `25`, `26`, karar kartı. Dosya: `MiniGamePlayerHost.cs`, `BuildCatalogView.cs`.
- **BUG-R8-02 (major, g)** — Host görsel alanları boş: Hi-Lo kahve boşluk, Slot lacivert boşluk, Blackjack açılamıyor (görsel çizilmiyor). Başlık/sekme senkronu doğru ama görsel katman (kartlar/kabin) render edilmiyor. Dosya: `VisualMiniGameViews.cs`, `MiniGamePlayerHost.cs` (`RefreshVisualsForCurrent`).
- **BUG-R8-03 (moderate, b)** — Toast kutusu PLAN başlığını/OPEN NIGHT köşesini (09/26), gardırop Buy satırını (16) kapatıyor. Dosya: `ToastView.cs` konumu.
- **BUG-R8-04 (moderate, b)** — Panel başlıkları üst çerçeveye kesiliyor: sokak masası, host, gardırop. Dosya: `SceneBuilder.Street.cs`, `SceneBuilder.MiniGames.cs`, gardırop panel yerleşimi.
- **BUG-R8-05 (moderate, g)** — Raporlarda etiketsiz boş nokta satırları; grafik çubukları yalnız sağ kenarda iki leke. Dosya: `NightReportPanel.cs`.
- **BUG-R8-06 (moderate, b)** — Balon çakışmaları: spot etiketi (03), cutscene altyazısı (22), detay kartı altı (08). Dosya: `TutorialController.cs`.
- **BUG-R8-07 (minor, e)** — İkincil metinler küçük/soluk: harita detay+milestone, personel morale ASCII çubuğu, slot kartları meta satırları. Dosya: `CityMapPanel.cs`, `StaffPanel.cs`, `SaveSlotsPanel.cs`.
- **BUG-R8-08 (minor, a/g)** — Karakterde `Unnamed "?"` artığı; BOSS PROFILE kartı boş; gazete şablon basılı manşet çifti.
- **BUG-R8-09 (minor, b)** — `Max $0` hostta kasa varken bile sıfır yazıyor (13/14/08c); bet üst sınırı görüntülenmiyor.
- **BUG-R8-10 (bilgi)** — Karar kartı ve telefon paneli bu turda görsel kanıtlanamadı (karar: final koşuda çıkmadı; telefon: ısı eşiği dolmadı).

## P6 / RP doğrulama notları

- **STR plakaları/gri kartlar:** Sokakta yok (P6 propları entegre). Kalan yazılar sahne tabelası niteliğinde.
- **chip_stack_10_a:** Düğme zemini düzeldi; ikonun kendi açık zemini küçük kare olarak seçiliyor (P7/P8 görsel işi).
- **RP-1 kamera/kadraj:** Tier1 diorama ekranın ~%65'i, çok odalı kesit hissi var; duvar yükseklikleri ve kapı/pencere oranları tutarlı. Tier2 mor neon / tier3 kırmızı-altın dil ayrımı görünür.
- **RP-5 ışıklar:** UI kararmıyor, krem HUD okunaklı; sokak lamba havuzu hâlâ parlak (merkez figürleri yıkıyor). Polis strobu bu koşuda tetiklenmedi (ısı düşük). Yağmur sokak+menüde görünür.
- **RP-2 krem HUD:** Okunurluk büyük ölçüde düzeldi; ikincil soluk metinler kaldı.
- **RP-4 pinler:** Çakışma yok, seçili pin altın; detay kartı kesik satır düzeldi.
- **RP-3 katalog/rulet:** Kart ızgarası + alt çubuk çalışıyor; rulet görseli (önizlemede) güçlü ama oturumda görsel alan boşalıyor (BUG-R8-02).

## Ekonomi gözlemi

- Sokak (final koşu): 6 gecede $200 → $163 (gece gece 229 → 259* → 198 → 374 → 433 → 388 → 163; *IOU/kredi ara adımları günlükde). Koşular arası $75–$526 bandı; dürüst Hi-Lo-only varyans yüksek.
- Tier1 ilk mekân gecesi: **net −$253** (gelir $57, kira −$20, maaş −$65, olay −$150, mini oyun −$75). Önceki koşularda +$45/+37/−$60/−$86 ölçüldü; tek gece neti olay+mini oyun kaybına duyarlı.
- Tier2 debug: −$55. Tier3 debug: −$106 (önceki koşuda −$23.749 karar varyansı). Ayar yapılmadı.

## Ekran görüntüleri (tek cümle)

| Dosya | Not |
|---|---|
| `01_mainmenu.png` | Menü düzeltmeleri doğrulandı; parlaklık ve küçük sorumluluk yazısı kapı altında. |
| `02_character.png` | RP2 üç sütun güçlü; `Unnamed ?` artığı ve boş sağ kart kapıdan bırakıyor. |
| `02b_character_randomize.png` | Randomize sonrası görünüm dolu; sağ kart boşluğu sürüyor. |
| `02c_character_attributes.png` | Açıklamalar okunaklı; aynı boşluk notları geçerli. |
| `03_tutorial.png` | Tam kanama sokak + dengeli ışık iyi; Hi-Lo etiketi balon altında kesik. |
| `04_street_scene.png` | Diorama ve tooltip boyutu iyi; tooltip metni chibi ile çakışıyor. |
| `07_hud_goal.png` | 04'ün tekrarı; tooltip çakışması sürüyor. |
| `03_street_hand.png` | El görünür; başlık üstte kesik. |
| `05_street_minitable_hilo.png` | Çuha ve fişler temiz; başlık kesik. |
| `05b_cheat_bar.png` | Çubuk görünür oldu; toast güvenli köşede. |
| `05c_craps.png` | UNDER/OVER krem kapsül okunaklı; Roll düğmesi belirgin. |
| `05d_shell.png` | Kupalar temiz; parlaklık düşük. |
| `06_street_report.png` | Üç sütun + net kartı var; boş nokta satırları sürüyor. |
| `12_report.png` | Aynı aile; boş satırlar ve grafik yerleşimi kusurlu. |
| `08_citymap.png` | Diorama+liderlik+milestonlar güçlü; soluk ince metinler kontrast altında. |
| `08b_citymap_relocate.png` | Harita dönüşü temiz; kare karanlık. |
| `24_relocate_confirm_t2.png` | Onay paneli net; bilgi satırları buton gibi görünüyor. |
| `09_venue_plan.png` | BUILD MODE + kart kataloğu görünür; toast PLAN başlığını kapatıyor. |
| `15_placement_ghost.png` | Kırmızı hayalet masa görünür; hazırlık metinleri küçük. |
| `10_venue_night_crowd.png` | Kalabalık görünür (~7 figür); merkez parlama figürleri yıkıyor. |
| `06_venue_night.png` | Gece sahnesi görünür; 10 ile aynı anın tekrarı. |
| `06b_instant_event.png` | Olay ikonu ve EVENT LOG görünür; balon/host baskısı sürüyor. |
| `13_minigame_roulette.png` | Başlık doğru ama görsel alan boş kahve; eski sonuç satırı kalıyor. |
| `14_minigame_blackjack.png` | Blackjack görseli yok; pasif sekme kanıtı. |
| `08c_minigame_slot.png` | Başlık/sekme doğru; kabin görseli çizilmiyor, `Max $0` hatalı. |
| `08_minigame.png` | Hi-Lo oturumu görsel alanı boş; kartlar görünmüyor. |
| `16_wardrobe.png` | Dükkân listesi var; başlık kesik, toast taşıyor. |
| `17_staff_panel.png` | Kadro+adaylar çalışıyor; aday düğmesi düzeldi, toast köşeyi kapatıyor. |
| `18_ranking.png` | Boş durum mesajı doğru; panelin çoğu boş. |
| `20_newspaper.png` | Tek kolon krem gazete güçlü; basılı manşet çifti sürüyor. |
| `22_cutscene.png` | Altın çerçeve + güvenli altyazı temiz; parlaklık kapı altında (bantlar). |
| `23_save_slots.png` | Kartlar doğru sıralı; başlık ayrıldı, panel altı boş ve çok karanlık. |
| `25_tier2_night.png` | Mor neon gece + EVENT LOG görünür; kalabalık kısmen duvar arkasında. |
| `26_tier3_night.png` | Lüks salon + ~10 figür görünür; toast PLAN köşesini kapatıyor. |
| `27_settings.png` | Panel temiz; parlaklık/kenar kapı altında. |

## Windows build

- Menü: `House Edge/Build/Windows (Release)`.
- Sonuç: **Succeeded**, hata 0, uyarı 92, 52,4 sn, 474,0 MB.
- Sürüm: 0.1.87. Zip: `Builds/Windows/HouseEdge_v0.1.87_win64.zip` (85.621.145 bayt). Exe çalıştırılmadı.

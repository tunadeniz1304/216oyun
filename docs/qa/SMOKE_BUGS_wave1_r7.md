# House Edge — QA Tur 7 Raporu (Görsel Kapı İlk Uygulaması)

- Tarih: 2026-12-15, dal: `qa/wave1-retest7` (main @ 1fbf297: RP-1…RP-5 + D-28 + QA r6 düzeltmeleri)
- Yöntem: `House Edge/Debug/Auto Play Smoke` sürücüsü r7 akışlarına uyarlandı; düğmeler `onClick.Invoke`, hover `ExecuteEvents`, yerleştirme sanal fare + `PlacementModeController.HandleCellClick`, hile InputSystem sanal klavye Space. Gerçek fare/klavye/pencere odağı kullanılmadı. Önce boş sahne (`TempEmpty_qa7`) açıldı; `unityyamlmerge` config yolu doğrulandı/düzeltildi (yalnız `.git/config`).
- Derleme: 0 hata. `Generate All` + `Rebuild All Scenes` sonrası konsol: 0 hata, 1 uyarı (decision_raid weight 0 bilgilendirmesi).
- EditMode testleri (MonteCarlo hariç): **885/885 geçti** (73 sınıf).
- Duman: 4 koşu yapıldı; resmi sonuç, küçük düzeltmeler (menü/HUD yazısı/çip görseli/sürücü host kapatma) sonrası **son koşunundur** (tier1+tier2+tier3 geceleri, slot yükleme dahil tam akış). Ekranlar: `qa7/screens/` (34 kare, duplicate yok) + kopyaları `references/out/onizleme/r7/`.

## Bu turda düzeltilenler (bu dalda)

- **BUG-R7-01 (major) — Anlatı/slot panelleri:** r6'da bulunan ertelenmiş-Awake öz-gizleme hatası #63 merge'ünde zaten düzelmişti; bu turda doğrulandı (slot paneli, ara sahne, gazete doğru açılıyor). Ek olarak gazete metinleri koyu mürekkebe çekildi (r6 BUG-R6-02, bu dalda korundu/doğrulandı).
- **Hud HEATLABEL yazısı:** `SceneBuilder.Hud.cs` ısı etiketi çağrısındaki fazladan `"HeatLabel"` bağımsız değişkeni etiketi `HEAT METER` yerine nesne adıyla basıyordu; kaldırıldı (`HEAT METER` artık doğru, karelerde doğrulandı).
- **Ana menü caption/QUIT:** Kapsül başlık metni yanlış üst öğeye (kolon) bağlıydı (ekran ortasında hayalet `HOUSE EDGE` + üstte boş kapsül); kapsüle bağlandı. QUIT hayalet varyanttan standart kapsüle çevrildi. Karede doğrulandı (`01_mainmenu.png`).
- **Sokak çip simgeleri:** Çip sprite'ı düğme Image'ını tamamen değişiyordu (açık zeminli dolgu, kapı (a) bileşeni 3.258 px); küçük çocuk ikona taşındı. Ölçümde E6 bileşeni kalktı.

## Görsel kapı sonucu (VISUAL_GATE.md v1)

Ölçümler: duplicate hash (temiz), `#E6E6E6` maskesi, parlaklık/doygunluk/düzlük/kenar yoğunluğu (bkz. `gate_measure.py` çıktısı özeti raporda), kod dikdörtgenlerinden + karelerden çakışma hesabı. (a)/(b) kalırsa puan 1; diğer (e)/(f)/(g) kalırsa puan en fazla 2. Benzerlik (tavansız) ortalaması ~2,4; kapı puanı ortalaması **1,35**. **Geçen: 0 / 34.**

| Ekran | Ref | r6 | r7 puan | Sonuç | Bulgular (kanıt) |
|---|---|---|---|---|---|
| 01_mainmenu | R-11 | 2 | 2 | KALDI | (f) parlaklık 28,3 <60; (e) sorumluluk notu 17 px. Caption/QUIT düzeltildi, hayalet yazı yok. |
| 02_character | R-11 | 2 | 1 | KALDI | (a) `Unnamed "?"` geliştirici artığı görünür; (g) sağ kart ~%80 boş; (f) 52,1 <60. RP2 üç sütun/podium/swatch düzeltmeleri doğrulandı. |
| 02b_character_randomize | R-11 | 2 | 2 | KALDI | (g) sağ kart boşluğu; (f) 51,5 <60. |
| 02c_character_attributes | R-11 | 2 | 2 | KALDI | (g) boşluk; (f) 51,2 <60. |
| 03_tutorial | R-18 | 2 | 1 | KALDI | (b) Hi-Lo case etiketi balonun altında kesik (neon glow alanının solunda); (e) gövde 20 px, ipucu 17 px (sınır). (a) temiz: gri kart yok, plakalar yok. |
| 04_street_scene | R-18 | 2 | 1 | KALDI | (b) hover tooltip metni lamba/NPC sprite'larıyla çakışıyor ("Catch risk" kesik); Necmi NPC duvar üstünde duruyor hissi. (a/c için prop yerleşimi büyük ölçüde düzeldi.) |
| 07_hud_goal | R-18 | 2 | 1 | KALDI | 04 ile aynı durumların tekrarı (tooltip çakışması); ayrı kanıt zayıf. |
| 03_street_hand | R-13 | 2 | 1 | KALDI | (b) `Hi-Lo case` başlığı panel üst çerçevesinde yarı kesik. |
| 05_street_minitable_hilo | R-13 | 2 | 1 | KALDI | (b) başlık kesikliği; (f) 31,4 <60. (a) artık temiz (çip düzeltmesi). |
| 05b_cheat_bar | R-13 | 2 | 1 | KALDI | (b) toast kutusu zamanlama çubuğunu kapatıyor (yalnız sağ kenar görünür). |
| 05c_craps | R-13 | 2 | 2 | KALDI | (e) UNDER/OVER koyu düğmede düşük kontrast (~2:1); (f) 31,0 <60. Roll dice artık büyük yeşil düğme. |
| 05d_shell | R-13 | 2 | 2 | KALDI | (f) 30,6 <60. Kupalar temiz, çakışma yok. |
| 06_street_report | R-09 | 2 | 2 | KALDI | (g) INCOME/EXPENSES sütunlarında etiketsiz boş nokta satırları; (f) 23,2 <60. NET kartı + 7-gece grafiği var. |
| 12_report | R-09 | 2 | 2 | KALDI | (g) boş nokta satırları (özellikle EXPENSES altı); (f) 31,9 <60. DisplayName milestone + Next goal doğrulandı. |
| 08_citymap | R-04 | 2 | 2 | KALDI | Benzerlik 4'e yükseldi (diorama+liderlik+milestonlar) ama (e) detay/milestone küçük soluk metinler kontrast sınır altında; puan tavanı 2. |
| 08b_citymap_relocate | R-04 | 2 | 2 | KALDI | (f) 30,5 <60 (karartılmış harita karesi). |
| 09_venue_plan | R-19 | 1 | 1 | KALDI | (b) host önizleme paneli planı kapatıyor; hayalet/katalog görünmüyor. |
| 15_placement_ghost | R-19 | 1 | 1 | KALDI | (b) host paneli hayaleti kapatıyor; ghostValid=False (fare merkezi oda dışı, sürücü sınırı). |
| 10_venue_night_crowd | R-17 | 2 | 1 | KALDI | (b) host paneli kalabalığı kapatıyor; tier1 kalabalık karede doğrulanamadı. |
| 06_venue_night | R-17 | 2 | 1 | KALDI | (b) host paneli açık. |
| 06b_instant_event | R-15 | 1 | 1 | KALDI | (b) host paneli + balon çakışması; olay ikonu görünür durumda karelenemedi. |
| 13_minigame_roulette | R-21 | 1 | 1 | KALDI | (b) başlık "HI-LO MINI-GAME" altında rulet görseli (tür/görsel uyumsuzluğu) + toast kapsıyor. Rulet görseli (çark+ızgara) güçlü. |
| 14_minigame_blackjack | R-12 | 1 | 1 | KALDI | (b) aynı host desenkronu; blackjack görseli bu karede yok (sekme pasif kanıtı). |
| 16_wardrobe | — (W2b) | — | 1 | KALDI | (b) başlık üstte kesik; toast kuyruğu öğe/Buy satırlarını kapatıyor. |
| 17_staff_panel | R-10 | 3 | 1 | KALDI | (b) Candidates düğmesi ilk aday satırıyla, balon atama satırıyla çakışıyor; toast paneli ortalıyor. |
| 18_ranking | R-04 yardımcı | — | 2 | KALDI | (g) boş durum paneli ~%85 boş; (f) 37,6 <60. Haritadaki liderlik kartı tam çalışıyor. |
| 19_decision_card | R-14 | 1 | 1 | KALDI | Final koşuda kart çıkmadı (önceki koşuda host paneli arkasında kaldı, görsel kanıt yok). |
| 20_newspaper | R-07 | 3 | 1 | KALDI | (a) kağıt şablonu E6 bileşeni 159.166 px (kasıtlı kağıt; kapı harfiyle ihlal); (b) şablon basılı manşetiyle dinamik manşet çift, gövde fotoğraf altında. Koyu mürekkep düzeltmesi doğrulandı. |
| 22_cutscene | R-08 | 3 | 1 | KALDI | (b) öğretici balonu altyazının sol kısmını kapatıyor. Kare görseli güçlü. |
| 23_save_slots | R-11 yardımcı | — | 1 | KALDI | (b) başlık ilk kart satırıyla çakışıyor; (f) parlaklık 7,2, düzlük %94, kenar 0,0099. |
| 24_relocate_confirm_t2 | R-04 yardımcı | — | 2 | KALDI | (f) 28,8 <60. Panel içeriği temiz (fiyat/kira/satış/nakliye). |
| 25_tier2_night | R-16 | 1 | 1 | KALDI | (b) host paneli açık; tier2 kalabalığı (hedef 20) karede doğrulanamadı. EVENT LOG kartı görünür. |
| 26_tier3_night | R-20 | 1 | 1 | KALDI | (b) host paneli açık; tier3 kalabalığı doğrulanamadı. |
| 27_settings | R-11 yardımcı | — | 2 | KALDI | (f) parlaklık 12,9, kenar 0,0193 <0,020. Panel yerleşimi temiz. |

**Ortalama kapı puanı: 1,35 / 5. Geçen ekran: 0 / 34.** (Tavansız benzerlik ortalaması ~2,4; düşüşün ana nedeni (b) çakışmalar ve (f) parlaklık alt sınırıdır.)

## Kalan sorunlar (BUG-R7, önem sırasıyla)

1. **BUG-R7-01 (major, b) — Mini oyun hostu gece/plan sırasında kendiliğinden açık kalıp sahneyi kapatıyor.** Katolog kartı tıklaması/seçili yerleşim, gece açılışında host önizlemesini açık bırakıyor; kalabalık, karar kartı ve hayalet onun altında kalıyor (`09`, `10`, `15`, `19`, `25`, `26`). Sürücü kapatma denemesi de paneli kaldırmadı (IsOpen false iken görünür panel — önizleme yolu `Open()` dışında aktivasyon yapıyor olabilir). Dosya: `MiniGamePlayerHost.cs` (`OnPlacementViewClicked`/`Open`) + `BuildCatalogView.cs` kart tıklama yolu. Sahip: RP-3 devamı / HB.
2. **BUG-R7-02 (major, b) — Host başlık/görsel tür uyumsuzluğu.** Başlık `HI-LO MINI-GAME` iken rulet çuha görseli görünüyor (`13`, `14`, `25`). Dosya: `VisualMiniGameViews.cs` (tür seçiminde görsel katmanların gizlenmesi), `MiniGamePlayerHost.cs` (`RefreshVisualsForCurrent`).
3. **BUG-R7-03 (major, b) — Toast paneli içerikleri kapatıyor.** 3 satırlık krem toast kutusu zamanlama çubuğunu (`05b`), gardırop Buy satırını (`16`) ve host altını (`13`) kapatıyor. Dosya: `ToastView.cs` konumu + `SceneBuilder` toast paneli.
4. **BUG-R7-04 (moderate, b) — Panel başlıkları üst çerçeveye kesiliyor.** Sokak mini masa + host + gardırop başlıkları panel üst kenarında yarı kesik (`03_street_hand`, `05`, `13`, `16`). Dosya: `SceneBuilder.Street.cs`/`SceneBuilder.MiniGames.cs` başlık konumları.
5. **BUG-R7-05 (moderate, b/g) — Raporlarda etiketsiz boş nokta satırları.** INCOME/EXPENSES sütunlarında yalnız bullet noktaları kalan boş satırlar (`06`, `12`). Dosya: `NightReportPanel.cs` satır kurulumu (StreetNightPanel/venue raporu veri besleme).
6. **BUG-R7-06 (moderate, b) — Balon çakışmaları sürüyor.** Öğretici balonu: spot etiketini (`03_tutorial` Hi-Lo case), cutscene altyazısını (`22`), slot detay kartı altını (`08`) kapatıyor. Dosya: `TutorialController.cs` balon konumu.
7. **BUG-R7-07 (moderate, b) — Personel aday düğmesi çakışması.** `Candidates (3)` düğmesi ilk aday satırının üstünde (`17`). Dosya: `StaffPanel.cs`/`SceneBuilder` personel paneli düzeni.
8. **BUG-R7-08 (minor, a/g) — Slot paneli başlık çakışması + koyu boşluk.** `LOAD GAME` başlığı ilk kartla aynı satırda; panel dışı alan tamamen siyah (parlaklık 7,2). Dosya: `SceneBuilder.cs` `BuildSaveSlotsPanel`.
9. **BUG-R7-09 (minor, e) — Koyu butonlarda düşük kontrast.** Barbut UNDER/OVER koyu kapsül üzerinde koyu metin (`05c`); harita detay/milestone ince soluk metinler (`08`). Dosya: `UiTheme.cs` buton varyantları / `CityMapPanel.cs`.
10. **BUG-R7-10 (minor, a) — Karakterde `Unnamed "?"` artığı.** Görünüm adımında isim girilmeden görünen yer tutucu metin kapı §2.5'e göre KALDI nedeni (`02`). Dosya: `CharacterCreationPanel.cs` özet metni.
11. **BUG-R7-11 (minor, g) — Boyut/ölçek:** Karakter önizleme ~340 px (referans ~180-200 px bandının üstünde, ama oyun dili açısından kabul edilebilir); BOSS PROFILE kartı ~%80 boş. Sokak lamba parlaması merkezde aşırı pozlanmış beyaz leke (`03/04`) — RP-5 ışık şiddeti gözden geçirilmeli.
12. **BUG-R7-12 (bilgi) — Karar kartı/telefon görsel kanıtı yok:** Karar kartı önceki koşuda host arkasında kaldı, final koşuda hiç çıkmadı; telefon ısı eşiğine ulaşılmadı. İki panel de kod+testle mevcut, görsel kapıdan geçemez (kanıt yok = KALDI).

## P6 / RP doğrulama notları

- **STR plakaları ve gri kartlar:** Sokak sahnesinde beyaz kartlar ve `STR-001/004/012` plakaları artık yok (P6 propları entegre). Kalan yazılar sahne içi tabelalar (kabul edilebilir).
- **chip_stack_10_a:** Sokak masasında çip ikonları küçük çocuk görselleri olarak görünüyor; düğme zemini artık sprite ile dolmuyor (E6 bileşeni ölçümde kalktı). Çip sprite'larının kendi açık zeminleri hâlâ küçük kareler olarak seçiliyor (cosmetic, küçük).
- **RP-1 kamera/kadraj:** Tier1 oda dioraması ekranı dolduruyor; çok odalı kesit hissi var ama host paneli kareleri kapattığı için kalabalık (11/20/25 hedefleri) görsel olarak doğrulanamadı — planlayıcı sayıları kod/testle mevcut (`VenueCrowdPlanner.AmbientTargetTotal`), kare kanıtı eksik.
- **RP-5 atmosfer:** Yağmur sokakta görünür; lamba hüzmesi güçlü (merkezde pozlanmış beyaz alan — şiddet azaltılabilir). Polis strobu bu koşuda tetiklenmedi (ısı düşük). UI etkilenmesi: ışıklar UI'ı karartmıyor (krem HUD okunaklı).
- **RP-2 krem HUD:** Okunurluk büyük ölçüde düzeldi (koymu lacivert ana metinler). Kalanlar: soluk ikincil metinler ve koyu kapsül etiketleri (BUG-R7-09).
- **RP-4 harita:** Diorama + yüzen pinler + liderlik/milestone kartları + RETURN TO CASINO çalışıyor; pin etiketleri artık çakışmıyor (r6'ya göre düzeldi). Kalan: detay kartı soluk metinler ve balon altında kalan alt satırlar.
- **RP-3 katalog/yerleştirme:** Kartlar (isim+fiyatlar+etki) ve alt aksiyon çubuğu (ROTATE/MOVE/SELL/DONE) görünür; hayalet footprint host paneli arkasında kaldığı için karede doğrulanamadı (mekanik kod+testle mevcut).
- **Rulet görseli:** Çark + bahis ızgarası güçlü (R-21'e benzerlik arttı) ama başlık/görsel uyumsuzluğu ve pasif sekme durumu nedeniyle kapıdan kalıyor (BUG-R7-02).
- **"Dealer: 21" çakışması:** Blackjack bu turda koltuksuz olduğu için açılamadı; r5'teki çakışma bu turda tekrar kanıtlanamadı (host desenkronu altında).

## Ekonomi gözlemi

- Sokak (final koşu): $200 → $163 (6 gece; gece gece 229 → 259 → 198 → 374 → 433 → 388 → 163; tepe $433 5. gecede). Önceki koşularda $75–$526 aralığı görüldü; dürüst Hi-Lo-only profilin varyansı yüksek.
- İlk mekân gecesi (tier1): **net −$253** (gelir $57, kira −$20, maaş −$65, olay −$150 "Burst Pipe" ilk seçenek, diğer −$75 mini oyun kayıpları). Önceki koşularda aynı senaryo +$45 / +$37 / −$60 / −$86 ölçüldü; tek gecelik net, olay ve kendi masa kayıplarına çok duyarlı.
- Tier2 debug gecesi: net −$55 (bir önceki koşuda +$14; bir koşuda −$7.323 — karar olayı seçimi). Tier3 debug gecesi: −$106 (bir önceki koşuda −$23.749). Karar kartı seçenekleri sonuçları aşırı oynatıyor; sürücü ilk seçeneği körü körüne seçiyor, bu yüzden tier netleri oyuncu karar kalitesini yansıtmıyor — veri olarak kaydedildi, ayar yapılmadı.
- IOU: kasa $58 altına inmediği için tetiklenmedi (önceki turda $75 görüldü).

## Ekran görüntüleri (tek cümle)

| Dosya | Not |
|---|---|
| `01_mainmenu.png` | Menü düzeltmeleri doğrulandı; parlaklık ve küçük sorumluluk yazısı kapıdan kalıyor. |
| `02_character.png` | RP2 üç sütun düzeni güçlü; `Unnamed ?` artığı ve boş sağ kart kapıdan bırakıyor. |
| `02b_character_randomize.png` | Randomize sonrası görünüm dolu; sağ kart boşluğu sürüyor. |
| `02c_character_attributes.png` | Açıklamalar okunaklı; aynı boşluk/parlaklık notları geçerli. |
| `03_tutorial.png` | Balon ve HUD düzeni temiz; Hi-Lo etiketi balon altında kesik. |
| `04_street_scene.png` | Sokak dioraması ve yağmur başarılı; hover tooltip sprite'larla çakışıyor. |
| `07_hud_goal.png` | 04 ile aynı durum; tooltip çakışması sürüyor. |
| `03_street_hand.png` | El ve fişler görünür; başlık üstte kesik. |
| `05_street_minitable_hilo.png` | Çuha alan ve renkli CTA'lar iyi; başlık kesik. |
| `05b_cheat_bar.png` | Çubuk toast kutusunun arkasında kalmış. |
| `05c_craps.png` | UNDER/OVER koyu kapsüller düşük kontrastlı; Roll artık belirgin. |
| `05d_shell.png` | Kupalar temiz; çakışma yok, parlaklık düşük. |
| `06_street_report.png` | Üç sütun + net kartı + grafik var; boş nokta satırları bozuk görünüyor. |
| `12_report.png` | Aynı rapor ailesi; boş satırlar ve grafik yerleşimi kusurlu. |
| `08_citymap.png` | Diorama+liderlik+milestonlar güçlü; soluk ince metinler kontrast altında. |
| `08b_citymap_relocate.png` | Harita dönüşü temiz; kare karanlık (modal karartma). |
| `24_relocate_confirm_t2.png` | Onay paneli net ve eksiksiz; parlaklık kapı altı. |
| `09_venue_plan.png` | Host paneli planı kapatıyor; katalog kenardan seçiliyor. |
| `15_placement_ghost.png` | Hayalet host arkasında; çubuk ve liste görünür. |
| `10_venue_night_crowd.png` | Host açık; kalabalık doğrulanamıyor. |
| `06_venue_night.png` | Host/karartma baskın; sahne zayıf kanıt. |
| `06b_instant_event.png` | Olay ikonu host gölgesinde; balon çakışması sürüyor. |
| `13_minigame_roulette.png` | Rulet görseli güçlü ama başlık yanlış oyun diyor ve toast kapatıyor. |
| `14_minigame_blackjack.png` | Blackjack görseli yok; pasif sekme kanıtı olarak kaldı. |
| `16_wardrobe.png` | Dükkân zengin; başlık kesik + toast taşması var. |
| `17_staff_panel.png` | Kadro+adaylar çalışıyor; düğme/satır çakışmaları var. |
| `18_ranking.png` | Boş durum mesajı doğru; panelin çoğu boş (haftalık tablo yok). |
| `20_newspaper.png` | Koyu metin düzeltmesi sonrası okunaklı; çift manşet sürüyor. |
| `22_cutscene.png` | Opening Night karesi güçlü; altyazı balon altında. |
| `23_save_slots.png` | Kartlar doğru; başlık çakışması + koyu boşluk kapıdan bırakıyor. |
| `25_tier2_night.png` | Host paneli açık; tier2 kalabalığı karede yok. |
| `26_tier3_night.png` | Host paneli açık; tier3 kalabalığı karede yok. |
| `27_settings.png` | Panel temiz; kare genelinde parlaklık/kenar kapı altında. |

## Windows build

- Menü: `House Edge/Build/Windows (Release)`.
- Sonuç: **Succeeded**, hata 0, uyarı 52, 54,0 sn, 472,4 MB.
- Sürüm: 0.1.78. Zip: `Builds/Windows/HouseEdge_v0.1.78_win64.zip` (83.504.525 bayt). Exe çalıştırılmadı.

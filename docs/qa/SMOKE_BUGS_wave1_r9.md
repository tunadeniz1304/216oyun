# House Edge — QA Tur 9 Raporu (r8 düzeltme dalgası doğrulaması)

- Tarih: 2026-12-15, dal: `qa/wave1-retest9` (main @ `1ffdc79`: FIX-6…FIX-10 + TOOL-1; r8 tanılama ve eksik kareler main'de)
- Yöntem: `VISUAL_GATE.md` (a)–(g) + `VISUAL_PUNCHLIST_r8.md` (VP8, 40 madde). Kareler aynı commit'ten (`1ffdc79` + bu daldaki toast düzeltmesi), 37 kare 1920×1080, byte-özdeş yok; lint zorunlu koşuldu (`docs/qa/SCREENSHOT_LINT_r9.md`).
- Derleme 0 hata (ilk denemede yeni `UiRoundedStyle.cs` import edilmediği için 12 CS0103; Assets/Refresh sonrası temiz). `Generate All` + `Rebuild All Scenes` sonrası konsol temiz (1 bilgilendirme uyarısı: `decision_raid` weight 0).
- EditMode: **982/982 geçti** (97 sınıf listesinde 84 test sınıfı + 13 yardımcı; MonteCarlo/Explicit sınıfları hariç kendi listemle). Bildirilen 963 sayısından fark: koşulan kümede MonteCarlo-dışı 19 test daha var; başarısız yok.
- Duman: yeni menü → karakter → öğretici → sokak (organik 6 gece) → CityMap → mekân (ara sahne+gazete) → Plan (yerleştirme) → gardırop/personel → gece → **dört mini oyun oturumu da gerçek koltuklarla** (diag modu: rulet/blackjack masası yerleştirildi, krupiyeler otomatik atandı; dördü de `session=True`, `seatGated=False`) → karar kartı zorlandı → instant olay zorlandı → tier2/tier3 debug taşınma+geceler → manuel slot kaydı → slot paneli. Kareler: `qa9/screens/` + `references/out/onizleme/r9/`.

## Bu turda doğrulanan ana düzeltmeler (main FIX-6…FIX-10)

- **FIX-6 host:** Dört oturumda da içerik dolu (Hi-Lo felt+kart+POT+geçmiş, rulet çark+ızgara+LAST NUMBERS, slot kabin+paytable, blackjack kartlar); başlık artık `HI-LO MINI-GAME` (STREET yok); `Max $1.440/$1.415` doğru; host prefab kapalı başlıyor (Play probu: Awake sonrası kökler tek aktif, slot kökü var).
- **FIX-7 ışık/PLAN:** Nokta yoğunluk/glow düşüşü karelerde net: mekân geceleri parlaklık bandında (06: 80,5 · 10: 81,3 · 25: 79,8 · 26: 77,9), sarı bulut/disk yok, chibi'ler okunaklı. PLAN paneli 520 genişlikte, durum metni 16 px iki sütun, katalog ikonları ~110 px.
- **FIX-8 karakter/menü/kayıt/ayarlar:** `STARTING ATTRIBUTES` + değerler kesintisiz (02/02b/02c), yardım kutusu kart içinde; kayıt yokken pasif CONTINUE + `NO SAVE YET` kapsülü (01, menü reload ile çekildi); Load krem / Delete kırmızı, boş slotlar gri pasif; seçili çözünürlük altın (27).
- **FIX-9 gardırop/personel/sıralama/taşınma:** Gardırop 7 tam satır + 68px'e yakın ikonlar + yeşil/krem/kırmızı düğmeler (16); personel 10 segmentli Morale/Fatigue barları + 3 aday (17); sıralama yapısal boş durum (18); taşınma onayı tek 5 satırlı özet, çift bilgi yok (08b/24).
- **FIX-10 gazete/ara sahne:** Tek manşet baskısı (çift baskı hayaleti yok), foto+alıntı+yan sütun dolu (20); ara sahne portre görseli + büyük altyazı + 1/3 göstergesi (22).
- **Rapor gizleme (FIX-7):** `12_report` arkasında PLAN/BUILD MODE/DONE şeridi yok; yalnız karartılmış sahne görünüyor.

## Bu dalda düzeltilenler

- **BUG-R9-01 (major) Toast ↔ PLAN:** Toast, PLAN panelinin sağ üstünü (OPEN NIGHT dahil) kapatıyordu (09/25/26, run-1…3 kanıtı). Kök neden: `ToastView.CurrentPlacement` modal sayılan başka bir kök nedeniyle Venue'da bile sağ şeridi (ModalColumn) seçiyordu. Düzeltme: PLAN paneli görünürken host dışında sağ şerit seçilmez, toast sol sütuna gider (`Assets/_Project/Scripts/UI/ToastView.cs`). Kanıt: run-5 `09/25/26` karelerinde toast sol sütunda (26,582), OPEN NIGHT pill'i tam görünür. `HudToastReportTests` 27/27 yeşil.
- Sürücü (yalnız Debug): 07 karesi 2. gece başına alındı, 10 gece sonuna ertelendi, 01 için kayıtsız menü durumu reload ile kanıtlandı, 08b tier3 onayından çekildi.

## Görsel kapı tablosu (r8 bağımsız → r9)

Puanlama: **tavansız** = benzerlik olgunluğu (bağımsız denetimin r8 yöntemi); **kapı** = (a)/(b) kalırsa 1, (e)/(f)/(g) kalırsa en çok 2 (QA r8 yöntemiyle aynı). Sonuç sıkı kapıya göredir (tümü geçmeli). **Sıkı geçen: 0/37. Kapı ortalaması: 1,97** (r8 QA: 1,53). **Tavansız benzerlik ortalaması: 3,08** (r8 bağımsız: 2,37; geçen-benzerlik ≥3 ve majör a/b yok: 35/37 — 05 fişi (a) ve 06b zayıf kanıtı hariç).

| Ekran | Ref | r8 bağ. | r9 tavansız | r9 kapı | Sonuç | Bulgular |
|---|---|---:|---:|---:|---|---|
| 01_mainmenu | R-11 | 3 | 3 | 2 | KALDI | (f) parlaklık 23,1. Pasif CONTINUE + NO SAVE YET kapsülü görünür (reload kanıtı). |
| 09_continue | R-11 | 2 | 3 | 2 | KALDI | (f) 24,3. 01'den farklı durum kanıtlı (etkin Continue). |
| 02_character | R-11 | 2 | 3 | 2 | KALDI | (e) küçük yardımcı metinler; (f) düzlük %79,9. Değerler artık kesilmiyor. |
| 02b_randomize | R-11 | 2 | 3 | 2 | KALDI | (e)(f) aynı. Randomize karakter (Rosa Vale) + STARTING ATTRIBUTES tam. |
| 02c_attributes | R-11 | 3 | 3 | 2 | KALDI | (e)(f) aynı. −/+ denetimleriyle değerler tam. |
| 03_tutorial | R-18 | 4 | 4 | 2 | KALDI | (e) balon/ipucu ~19px. Etiket kesikleri yok; bağlam metni doğru. |
| 04_street_scene | R-18 | 4 | 4 | 2 | KALDI | (e) tooltip/ipucu ~17px. Tooltip tam, çakışma yok. |
| 07_hud_goal | R-18 | 3 | 4 | 2 | KALDI | (e) aynı. 2. gece durumu (kasa $395, hedef satırı) — 04'ten içerikçe farklı. |
| 03_street_hand | R-13 | 3 | 3 | 2 | KALDI | (e) Higher beyaz/yeşil 2,70:1 (VP8-17 açık) + yardımcı satır 17px. |
| 05_minitable_hilo | R-13 | 2 | 2 | 1 | KALDI | (a) $10 fişleri boş krem oval (chip_stack_10_a P8 gelmedi); (e). |
| 05b_cheat_bar | R-13 | 3 | 3 | 2 | KALDI | (e) yardımcı 17px. Zamanlama çubuğu görünür, toast güvenli köşede. |
| 05c_craps | R-13 | 3 | 3 | 2 | KALDI | (e) yardımcı 17px. UNDER/OVER krem kapsüller okunaklı. |
| 05d_shell | R-13 | 3 | 3 | 2 | KALDI | (e); (c) kupalarda temas gölgesi yok. |
| 06_street_report | R-09 | 3 | 3 | 2 | KALDI | (e)(f) 10,8 (g) grafik tek çubuk. Boş nokta satırları yok. |
| 12_report | R-09 | 2 | 3 | 2 | KALDI | (e)(f)(g) grafik geceleri 1–4 "−". Arka sızıntı (PLAN/BUILD/DONE) yok. |
| 08_citymap | R-04 | 4 | 4 | 2 | KALDI | (e) ikincil metinler ince/soluk; (b) not: leaderboard footer 2. satırı panel alt kenarında sıkışık. |
| 08b_citymap_relocate | R-04 | 1 | 3 | 2 | KALDI | (f) düzlük %72,7. Gerçek tier3 onay kartı; host/beyaz kare yok. |
| 24_relocate_confirm_t2 | R-04 | 2 | 3 | 2 | KALDI | (f) aynı. Tek 5 satırlı özet; çift bilgi yok. |
| 09_venue_plan | R-19 | 2 | 3 | 2 | KALDI | (e) plan gövdesi 16px<22. Toast artık sol sütunda (bu dal), OPEN NIGHT açık. |
| 15_placement_ghost | R-19 | 2 | 3 | 2 | KALDI | (e) aynı. Kırmızı hayalet görünür; balon hayalete köşeden değiyor (küçük). |
| 06_venue_night | R-17 | 2 | 3 | 2 | KALDI | (e) plan 16px. Işık düzeldi; chibi'ler okunaklı; host kapalı. |
| 10_venue_night_crowd | R-17 | 2 | 3 | 2 | KALDI | (e) aynı. GECE SONU kalabalığı (masalarda oturanlar görünür). |
| 06b_instant_event | R-15 | — | 2 | 2 | KALDI | (e)(f WARN %20,8). EVENT LOG "Burst Pipe" görünür; instant ikonu karede ayırt edilemiyor (BUG-R9-05). |
| 13_minigame_roulette | R-21 | 1 | 3 | 2 | KALDI | (f) 20,4. Gerçek rulet içeriği + Max $1440. |
| 14_minigame_blackjack | R-12 | 1 | 3 | 2 | KALDI | (f) 21,8. Gerçek blackjack (Dealer K+arka, You:11). |
| 08c_minigame_slot | R-12 | 1 | 3 | 2 | KALDI | (f) 20,8. Kabin+paytable+makaralar, Max $1440. |
| 08_minigame | R-13 | 1 | 3 | 2 | KALDI | (f) 21,2. Başlık HI-LO MINI-GAME; felt+kart+POT+geçmiş dolu. |
| 16_wardrobe | R-05 | 2 | 3 | 2 | KALDI | (f) 26,0. 7 satır tam, renkli düğmeler, başlık kesiksiz. |
| 17_staff_panel | R-10 | 2 | 3 | 2 | KALDI | (g) 2. aday satırı panel altında kırpık (scroll). 10 segment barlar + renkli düğmeler. |
| 18_ranking | R-04 | 3 | 3 | 2 | KALDI | (f)(g) boş durum tablosu iskeleti var; panel hâlâ ~%55 koyu. |
| 19_decision_card | R-14 | — | 3 | 2 | KALDI | (f) 32,2. Gerçek tetiklenmiş kart (Your Bouncer Went Too Far); host kapalı. |
| 20_newspaper | R-07 | 3 | 4 | 2 | KALDI | (e) yan sütun gövdeleri ~15px. Tek baskı; çift hayalet yok; foto/alıntı/hava kutusu dolu. |
| 22_cutscene | R-08 | 3 | 3 | 2 | KALDI | (e) altyazı ~20px; (f) siyah bantlar. Portre sahnesi + SKIP + 1/3 göstergesi. |
| 23_save_slots | R-11 | 2 | 3 | 2 | KALDI | (f) 12,5; (e) meta satırı. Load krem/Delete kırmızı, boş slotlar pasif gri. |
| 25_tier2_night | R-16 | 2 | 3 | 2 | KALDI | (e) plan 16px. Mor neon çok odalı gece; toast sol sütunda. |
| 26_tier3_night | R-20 | 2 | 3 | 2 | KALDI | (e) aynı. Kırmızı-altın salon, ~13 figür; toast sol sütunda. |
| 27_settings | R-11 | 3 | 3 | 2 | KALDI | (f) 13,1 · kenar 0,017. Seçili çözünürlük altın dolgu ile seçiliyor. |

Sıkı kapının 0/37 kalmasının sistemik nedeni: (e) gövde ≥22px eşiği (panel içi metinler 14–19px) ve (f) parlaklık bandı 60–110 (koyu modal/menü tasarımları 12–26). İçerik artık dolu; kalan fark tipografi/ton basamağıdır.

## VP8 kapanış tablosu

| VP8 | Konu | Durum (r9 kanıtı) |
|---|---|---|
| VP8-01 | Host içeriği/başlık/Max | **KAPANDI** — dört oturum da gerçek içerikli; başlık HI-LO; Max kasa ile güncel. |
| VP8-02 | 08b host+beyaz kare | **KAPANDI** — 08b gerçek taşınma onayı; host yok; lint beyaz blok 0. |
| VP8-03 | PLAN gece açık + E6/beyaz katalog | **KISMEN** — E6/beyaz lint (±4) temiz; panel gece açık kalması FIX-7 tasarımı (panel artık 520px yan panel, gece durum metniyle). ±8 maskede krem sekmeler hâlâ ~7.720px bileşen veriyor (BUG-R9-09). |
| VP8-04 | Işık patlaması | **KAPANDI** — gece parlaklıkları 75–90 bandında; disk bulut yok; yalnız 09/06b'de %20–22 L>238 WARN (krem panel). |
| VP8-05 | Toast PLAN'ı kapatıyor | **KISMEN** — yerleşim bu dalda düzeltildi (sol sütun kanıtı 09/25/26); aynı mesajın iki kez görünmesi (dedup) hâlâ açık (BUG-R9-02). Ham ID metni yok. |
| VP8-06 | Öğretici kartı bağlamı | **KISMEN** — kompakt tek satır balon (portre+SKIP), yükseklik ~90px; plan/gece karelerinde chibi kapatma azaldı. Bağlam metni sahne balonunda doğru. |
| VP8-07 | PLAN başlık/tipografi/footer | **KAPANDI** — başlık tam; durum metni 16px iki sütun; footer çubukla çakışmıyor. (Sıkı (e) ≥22px hedefi hâlâ altında.) |
| VP8-08 | Karakter değer kesikleri | **KAPANDI** — değerler 02/02b/02c'de tam; yardım kutusu kart içinde. |
| VP8-09 | Gardırop | **KAPANDI** — 7 tam satır, büyük ikonlar, üç renkli düğmeler, başlık kesiksiz. |
| VP8-10 | Personel | **KISMEN** — 10 segment barlar + renkli düğmeler var; 2. aday satırı panel altında kırpık (scroll davranışı). |
| VP8-11 | Kayıt slotları | **KISMEN** — Load krem/Delete kırmızı + boşslot pasif gri tamam; meta satırı hâlâ adın üstünde. |
| VP8-12 | Menü Continue / 09 kopyası | **KISMEN** — pasif CONTINUE + NO SAVE YET kapsülü kodda ve reload kanıtında var; 01≠09 içerik farkı kanıtlı. |
| VP8-13 | 12_report sızıntısı | **KAPANDI** — arkada PLAN/BUILD MODE/DONE yok. |
| VP8-14 | Gazete çift baskı | **KAPANDI** — tek manşet baskısı; masthead temiz. (Yan sütunlar ~15px — (e) notu.) |
| VP8-15 | chip_stack_10_a | **AÇIK** — P8 teslimi yok; $10 fişleri 05 karelerinde boş oval (BUG-R9-03). |
| VP8-16 | Taşınma onayı çift bilgi | **KAPANDI** — tek 5 satırlı özet; arkada Relocate here yok (dim). |
| VP8-17 | Higher kontrast 2,70:1 | **AÇIK** — yeşil/beyaz aynen duruyor (BUG-R9-04). |
| VP8-18 | Kalabalık sayısı | **KISMEN** — 06 ~9, 10 ~10 (gece sonu), 25 ~11, 26 ~13 görünür figür; hedeflerin (8/10/12/16) altında/kıyısında. Duvar-kafası anomalisi görülmedi. |
| VP8-19 | Rapor doluluk/grafik | **KISMEN** — satırlar dolu; 12 grafiğinde 1–4. geceler "−" (sokak geceleri venue grafiğinde yok). |
| VP8-20 | NAME/origin alanları | **AÇIK** — NAME giriş kutusu ve origin kartları hâlâ yok (özet satırı var). |
| VP8-21 | Sokak masası boş alanları | **KISMEN** — ipucu/kart içerikleri var; alt boşluk ve zar görseli (05c) hâlâ zayıf. |
| VP8-22 | CityMap başlık/meta | **KISMEN** — başlıklar panel içinde; ikincil metinler hâlâ ~13–16px. |
| VP8-23 | Ranking boş modal | **KISMEN** — tablo iskeleti + butonlar var; doluluk ~%45 sınırında. |
| VP8-24 | Ayarlar seçili durumu | **KAPANDI** — seçili çözünürlük altın dolgu. |
| VP8-25 | Cutscene portre/altyazı | **KISMEN** — portre sahnesi var; altyazı ~20px (hedef 24), konuşmacı isim kutusu yok. |
| VP8-26 | Sokak etiket/PLAY balonu | **AÇIK** — kapsüller büyük; altın PLAY balonu yok; 07 artık farklı an (2. gece). |
| VP8-27 | Sokak eli kart boyutu | **KISMEN** — kart hâlâ ~100×130; yardımcı metinler 17px. |
| VP8-28 | Katalog ikon boyutu | **KAPANDI** — ikonlar ~110px genişlikte. |
| VP8-29 | Shell kupası gölge/stil | **AÇIK** — kupalar teneke görünümde, temas gölgesi yok. |
| VP8-30 | Lamp/craps-wall prop'ları | **AÇIK** — high-card lamp işareti küçük; barbut duvarı serbest parça olarak duruyor. |
| VP8-31 | Oyuncu katman stili | **AÇIK** — gradyanlı chibi vs kalın konturlu sokak karakterleri ayrımı sürüyor. |
| VP8-32 | Mekân eşyaları (bar/avize…) | **KISMEN** — masalar/krupiyeler görünür; bar/avize/sahne oyun sahnesinde hâlâ seçilmiyor. |
| VP8-33 | Kanıt hijyeni | **KAPANDI** — 19+06b dahil 37/37 kare; TOOL-1 lint zorunlu ve raporda. |
| VP8-34…39 | P2 juice/piyasa maddeleri | **AÇIK** — kazanç anı/hud rulmanı/diegetic chip/PLAY balonu/kapsül seti/tier geçiş nabzı yok. |
| VP8-40 | Eski gazete asset temizliği | **KISMEN** — çift baskı kodla giderildi; `ui_newspaper_template_a` asset teslimi yok, eski dosyanın akıbeti belirsiz. |

## Lint özeti

`python -I tools/qa/screenshot_lint.py qa9/screens --profile qa` → **37 kare | ERROR=14 | WARN=3 | eksik=0 | duplicate çift=7**.
ERROR'ların tamamı aynı sahne durum çiftleri (içerik farkları raporda tek tek kanıtlı; `docs/qa/SCREENSHOT_LINT_r9.md` QA değerlendirmesi bölümü). E6/saf beyaz/siyah/düz kare ERROR'ı yok. WARN: 06b profil-dışı (profil r8 listesi), 06b %20,8 ve 09 %21,5 aşırı pozlama (krem panel; gece kareleri artık WARN almıyor).

## Yeni bug'lar (BUG-R9)

| ID | Ciddiyet | Ekran | Kanıt (piksel) | Kök neden | Dosya | Durum |
|---|---|---|---|---|---|---|
| BUG-R9-01 | major | 09/25/26 | Toast (1648,112) ModalColumn dikdörtgeninde PLAN köşesini kapatıyordu (run-1…3) | `CurrentPlacement` modal eşleşmesinde PLAN panelini tanımıyordu | `UI/ToastView.cs` | **Bu dalda düzeltildi** (run-5 kareleri: toast sol sütunda, OPEN NIGHT açık) |
| BUG-R9-02 | minor | 09/25/26 | Aynı "Cannot place here (overlap)…" mesajı toast'ta 2 kez (run-5 sol sütun) | Toast kuyruğunda dedup yok; sürücü tekrar tıklaması | `UI/ToastView.cs` / `ToastQueue` | Açık |
| BUG-R9-03 | minor | 05 ailesi | $10 fişleri boş krem oval (05: ~(420..470,628..684)) | `chip_stack_10_a` P8 teslimi gelmedi (VP8-15 devamı) | `Art/Generated/chip_stack_10_a.png` | Açık (P8) |
| BUG-R9-04 | minor | 03_street_hand | Higher yeşil `rgb(73,177,108)` üzerine beyaz metin ≈2,70:1 | Success varyantı koyu metin kullanılmıyor (VP8-17 devamı) | `SceneBuilder.Street.cs` / `StreetMiniTableView.cs` | Açık |
| BUG-R9-05 | minor | 06b_instant_event | İkon düğmesi tıklanabilir (log PASS) ama karede ikonu ayırt edilemiyor; EVENT LOG kaydı görünür | İkon sprite/ölçek/alfa sorunu olabilir | `InstantEventBar.cs` | Açık (ek inceleme gerekli) |
| BUG-R9-06 | minor | 02/02b/02c | "YOU ARE" sol kart çerçevesine ~4px (kenar payı <8px) | Etiket rect'i iç payı hesaba katmıyor | `SceneBuilder.Modals.cs` (karakter paneli) | Açık |
| BUG-R9-07 | minor | 17_staff_panel | 2. aday (John Wilson) satırı panel alt kenarında kırpık | Aday listesi viewport yüksekliği | `UI/Staff/StaffPanel.cs` | Açık (VP8-10 kısmi) |
| BUG-R9-08 | minor | 08_citymap | Leaderboard footer 2. satırı panel alt sınırında sıkışık/kısmen kırpık | Footer rect panel yüksekliğine göre | `UI/CityMap/CityMapPanel.cs` | Açık |
| BUG-R9-09 | info | 06/09/10/15/25/26 | Krem sekme/kart bileşenleri ±8 maskede 7.720px (1412,392)-(1640,428); lint ±4 temiz | Sekme zemini `#EDEAE2` E6 bandında | `SceneBuilder.Build.cs` (PLAN) | Açık (bilgi) |
| BUG-R9-10 | minor | (sürücü) | Slot-load tıklamasında coroutine `MissingReferenceException` (yok edilmiş host) ile ölüyor; özet adımı yazılamıyor, kareler etkilenmiyor | Scene unload sırasında handler'ın yok edilmiş host'a erişimi | `Debug/AutoPlaySmokeDriver.cs` (slot load adımı) | Açık (harness) |

## Ekonomi gözlemi (ayar yapılmadı)

- Sokak organik (run-5, dürüst Hi-Lo eli): $200 → gece sonları **175 → 306 → 374 → 204 → 196 → 182** (6 gece, hedef $500'e ulaşılamadı; sürücü mekân alımı için DEBUGCASH ile $3.000'e tamamladı — kasa bitmesi/IOU olmadı, debts=0).
- Tier1 ilk mekân gecesi (diag ile 4 masa): başlangıç $1.440 → **net +$75** (önceki koşular +$358/+$473; oyuncu mini oyun sonuçları varyansı yüksek).
- Tier2 debug gecesi: net **+$718**. Tier3 debug gecesi: net **+$597**. (Tier geçişlerinde debug top-up kullanıldı; netler gece raporu gövdesinden.)

## Ekran görüntüleri (tek cümle)

| Dosya | Not |
|---|---|
| `01_mainmenu.png` | Kayıtsız menü: pasif CONTINUE + NO SAVE YET kapsülü görünür (reload kanıtı). |
| `02_character.png` | Görünüm adımı: STARTING ATTRIBUTES değerleri tam, yardım kutusu kart içinde. |
| `02b_character_randomize.png` | Randomize sonrası kadın karakter + değerler 2/2/1 tam. |
| `02c_character_attributes.png` | Nitelik harcama adımı: −/+ düğmeleri ve değerler kesiksiz. |
| `03_tutorial.png` | 1. gece öğretici ilk adımı; spot etiketleri kesiksiz. |
| `04_street_scene.png` | Hi-Lo tooltip tam açık; çakışma yok. |
| `07_hud_goal.png` | 2. gece HUD durumu: kasa $395, hedef $395/$500 — 04'ten içerikçe farklı. |
| `03_street_hand.png` | Sokak Hi-Lo eli: 5♣, Pot, Higher/Lower (kontrast notu BUG-R9-04). |
| `05_street_minitable_hilo.png` | Mini masa açılışı: kart arkası + bahis rayı ($10 fişleri boş oval, BUG-R9-03). |
| `05b_cheat_bar.png` | Zamanlama çubuğu + işaretçi görünür; toast çubuğu kapatmıyor. |
| `05c_craps.png` | Barbut: UNDER/OVER kapsülleri okunaklı, Roll dice hazır. |
| `05d_shell.png` | Shell box: 3 kupa çuhada (gölge yok, VP8-29). |
| `06_street_report.png` | Gece raporu: boş satırlar yok, grafik tek çubuk (1. gece). |
| `06_venue_night.png` | Tier1 gece açılışı: ışık dengeli, host kapalı, PLAN yan panel açık. |
| `06b_instant_event.png` | EVENT LOG "Burst Pipe" görünür; ikon düğmesi karede ayırt edilemiyor (BUG-R9-05). |
| `10_venue_night_crowd.png` | Gece sonu kalabalığı: masalarda oturan müşteriler + krupiyeler. |
| `12_report.png` | Gece raporu: arkada PLAN/BUILD MODE/DONE yok, yalnız karartılmış sahne. |
| `08_citymap.png` | Harbor dioraması + liderlik + dönüm noktaları; ikincil metinler ince. |
| `08b_citymap_relocate.png` | Gerçek tier3 taşınma onayı (Hotel Basement, tek özet); host/beyaz kare yok. |
| `24_relocate_confirm_t2.png` | Tier2 taşınma onayı (Old Depot, tek özet). |
| `08c_minigame_slot.png` | Slot oturumu: kabin, 3 makara, paytable; Max $1440. |
| `08_minigame.png` | Host Hi-Lo: başlık HI-LO MINI-GAME, felt+kart+POT+geçmiş dolu. |
| `13_minigame_roulette.png` | Host rulet: çark+ızgara+LAST NUMBERS (32/25 RED), Max $1440. |
| `14_minigame_blackjack.png` | Host blackjack: Dealer K+arka, You:11, HIT/STAND/DOUBLE DOWN. |
| `09_continue.png` | Kayıtlı menü dönüşü: CONTINUE etkin (01'den durum farkı kanıtlı). |
| `09_venue_plan.png` | PLAN paneli tam: OPEN NIGHT açık, toast sol sütunda (BUG-R9-01 düzeltme kanıtı). |
| `15_placement_ghost.png` | Kırmızı hayalet masa görünür; host kapalı. |
| `16_wardrobe.png` | 7 tam satır + önizleme; Buy yeşil/Wear krem/Remove kırmızı. |
| `17_staff_panel.png` | 10 segment barlar + 3 personel; 2. aday satırı altta kırpık. |
| `18_ranking.png` | Boş durum: NO WEEKLY TABLE YET + tablo iskeleti + FIRST TABLE düğmesi. |
| `19_decision_card.png` | Gerçek karar kartı (Bouncer): 3 seçenek etki satırlarıyla; host kapalı. |
| `20_newspaper.png` | Tek baskı gazete: masthead/manşet temiz, foto+alıntı+hava kutusu dolu. |
| `22_cutscene.png` | Ara sahne: portre illüstrasyonu, altyazı, SKIP, altın çerçeve. |
| `23_save_slots.png` | Load krem/Delete kırmızı; boş slotlar pasif gri. |
| `25_tier2_night.png` | Mor neon çok odalı gece; toast sol sütunda, PLAN köşesi açık. |
| `26_tier3_night.png` | Kırmızı-altın lüks salon, kalabalık masalarda; toast sol sütunda. |
| `27_settings.png` | Ayarlar: seçili çözünürlük altın dolgu ile ayrılıyor. |

## Windows build

- Menü: `House Edge/Build/Windows (Release)`.
- Sonuç: **Succeeded**, hata 0, uyarı 56, 59,4 sn, 475,7 MB.
- Sürüm: 0.1.95. Zip: `Builds/Windows/HouseEdge_v0.1.95_win64.zip` (86.011.318 bayt). Exe çalıştırılmadı.

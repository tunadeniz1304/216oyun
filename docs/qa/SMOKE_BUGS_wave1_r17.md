# House Edge — QA Tur 17 Raporu (FİNAL TUR: GAMEART-1 + GAMEART-2 doğrulaması)

- Tarih: 2026-12-15, dal: `qa/wave1-retest17` (main @ `e02e196`: GAMEART-1 sokak mini masaları v2 + GAMEART-2 PLAN paneli v3)
- Yöntem: `VISUAL_GATE.md` v2. Kanıt prosedürü: her kareden sonra `CAPTUREMETA` (dosya, sahne, gece, faz/mod, kasa, rapor satırları+Total Cash, aktif kökler+sibling). Resmi kanıt koşusu **run-4** günlüğüdür (`logs/smoke_r17.log`); tier geceleri run-4'te açıldı. **Açıklama:** `14b_blackjack_ten` ve `14c_blackjack_faces` r17 koşularında avlanamadığı için r16 setinden alındı (venue mini-oyun host ekranı r16→r17 değişmemistir — GAMEART-1 sokak masaları, GAMEART-2 PLAN panelidir; bkz. BUG-R17-05). Diğer 71 kare run-4 CAPTUREMETA'larıyla eşleşir.
- Derleme 0 hata (yalnızca bilinen UAL0010/13 uyarıları + `decision_raid` weight-0 notu). EditMode: **1221/1221 geçti** (120 sınıf, MonteCarlo hariç kendi koşumum; bildirilen 1202/19 ECall ile fark koşulan kümedeki 19 testten gelir, başarısız yok).
- Duman (resmi koşu run-4): isim/köken → sokak (yeni Hi-Lo/Barbut/Üç kâğıt masaları oynandı) → mekân → gardırop/personel → gece → venue mini oyunları (slot kazancı 23 spinde; blackjack ana akışı) → **karar→rapor kuyruğu venue1/zarar/tier2/tier3 gecelerinde loglandı** → negatif rapor (12b) + Wages raporları (12d/12e) → tier plan/gece → hafta sıralaması → slot kaydı/yükleme. `Rapor açıldıktan sonra kare` CAPTUREMETA rapor metniyle birebir.

## Bu turda doğrulanan yenilemeler

- **GAMEART-1 Üç kâğıt v2 (05d/05e/05f):** kadife yeşil arka fon + altın çerçeve, ahşap üst kuşak, "SHELL GAME / 3 CUPS · ONE PEARL" kurdelesi, 3 büyük kupa belirgin temas gölgeleriyle (VP10-14 görsel olarak kapandı; r16 ölçümünde koyulaşma yoktu, şimdi gölge sprite'ları görünür), ahşap bahis rayında 5 gerçek fiş (10/25/50/100/500), yeşil START HAND + kırmızı-bronz CHEAT (KEYBOARD), 3 mini bilgi kartı (3 CUPS / 3.15× Right cup / 0 Wrong cup + CHEAT). 05e seçim anında "-$25" yüzen etiketi + sonuç şeridi ("Result: Lost · payout $0 · net -$25") görünür; doğru kupa kaldırma anı bu koşuda denk gelmedi (kupa seçimi kayıp oldu — sonuç kareleri kanıtlı). Modal 1180×800 HUD kartlarıyla çakışmıyor.
- **GAMEART-1 Barbut v2 (05c/05h):** ahşap zar tepsisi + yeşil çuha, krem UNDER 7 / altın OVER 7 seçimi ("Over 7 chosen — roll!"), büyük yeşil Roll dice. Zarların kendisi koşu karelerinde zar öncesi durumda yakalandığı için 64px zar/38px toplam kanıtı yok (BUG-R17-04, kanıt eksikliği).
- **GAMEART-1 Hi-Lo v2 (05/05g):** ahşap+çuha+altın çerçeve, sağ üstte CHIP RAIL kutusu, 3 adımlı bilgi kartları ("1 Pick a chip / 2 Press START HAND / 3 Call Higher or Lower"), Higher/Lower hapları yüzdelerle. Minör: çarpanlar virgüllü ondalık ("x1,22") — BUG-R17-03.
- **GAMEART-2 PLAN v3 (09/09e/09f/26b/26c/26d):** 560×872 karton kabuk + altın madalyonlu PLAN başlığı + parlak altın OPEN NIGHT; 5 hazırlık karosu (yeşil tik/amber ünlem: "Back Room · T1", "No table placed", "No dealer needed", "2 piles to clean", "Renovation optional"); 3 pastel istatistik madalyonu (0 guests / $0 REVENUE / -$61 NET); lacivert seçili eşya şeridi ("Pick a card below, then click a cell to place it."); hap sekmeler 2 sıra (GAMES/COMFORT/DECOR + SECURITY/INFRASTRUCTURE) + alt sekme satırı (ROOMS/RENOVATE/STAFF/FINANCE/CITY MAP); 236×208 pastel kartlar: 112px ürün görseli, tip rozeti (TABLE/SLOT/DECOR), 19px Bold ad, coinli altın fiyat, renkli etki çipleri (+4 Cap/+2 Att). DECOR sekmesinde pastel pembe vitrin (09f: Theme swatch, Chandelier, Neon Sign, Plant). QUALITY: STANDARD çipi panel içinde tam payla. Tier3'te de aynı v3 (26d). Taşma/kesilme/çakışma yok; yeni panelin kartları sürücüde katalog tıklamasını ilk-TMP-rozeti yüzünden zorlaştırdı (sürücü düzeltildi, oyun sorunu değil — BUG-R17-05 notu).
- **FIX-24 Wages (run-4 kanıtı):** 12b'de Wages $0 + "Unpaid wages: -$20"; 12d'de Wages -$38; 12e'de Wages -$67. Venue raporları run-4'te aritmetik olarak tutarlı (örn. 12b: +$70 - $40,035 = -$39,965).
- **VP10-06 personel kırpığı:** 17 karesinde 3 aday + atamalar varsayılan görünümde tam (Omar Carter üstte, Hassan/Nadia/John adaylar, 4 atama satırı) — bu koşuda kırpık yok.
- **UI-G2b toggle:** 27b ilk karede Fullscreen topuzu artık açık görünüyor (yeşil ray, sağda topuz) — r16'daki ilk-kare senkron gecikmesi bu koşuda görülmedi.

## Bu dalda düzeltilenler (yalnızca sürücü/lint)

- Sürücü (Debug): PLAN v3 kartlarının ilk TMP etiketi rozet olduğu için katalog düğmesi araması tüm TMP metinlerini tarayacak şekilde düzeltildi (tier1/tier2/tier3 yerleştirme + Chandelier); tier3 Esc sonrası pause açılırsa kapatma koruması; sokak EndNight raporu ilk tıklamada açılmazsa modal kapat + yeniden tıklama denemesi (gece 2/3'te çalıştı, gece 1'de direct CompleteNight ile açıldı); blackjack avı öncesi oturum kurtarma denemesi; 05e/05f/05g/05h, 09e/09f, 26d kanıt kareleri.
- `tools/qa/screenshot_lint.py`: r17 zorunlu adları eklendi (05e/05f/05g/05h, 09e/09f, 26d, 08c_minigame_slot_win). Lint kendi testi: **OK**.
- Oyun kodu değiştirilmedi.

## Görsel kapı tablosu (r16 puan → r17, v2) — 73 kare

| Ekran | r16 | r17 | Sonuç | Bulgular |
|---|---:|---:|---|---|
| 01_mainmenu | 3 | 3 | GEÇTİ (WARN f) | Pasif CONTINUE + NO SAVE YET. |
| 01b_mainmenu_hover | 3 | 3 | GEÇTİ (WARN f) | NEW GAME hover vurgusu. |
| 09_continue | 3 | 3 | GEÇTİ (WARN f) | Etkin CONTINUE. |
| 02_character | 3 | 3 | GEÇTİ (WARN e,f) | NAME + köken kartları. |
| 02b_randomize | 3 | 3 | GEÇTİ (WARN e,f) | İsim/köken dolu. |
| 02c_attributes | 3 | 3 | GEÇTİ (WARN e,f) | Nitelik madalyonları tam. |
| 02d_character_attributes | 3 | 3 | GEÇTİ (WARN e,f) | UNSPENT 0 durumu. |
| 03_tutorial | 4 | 4 | GEÇTİ | Öğretici gövdesi dolu. |
| 04_street_scene | 4 | 4 | GEÇTİ | PLAY hapı + tooltip tam. |
| 07_hud_goal | 4 | 4 | GEÇTİ | 2. gece HUD (koşu-4'te sokak döngüsü 4 gece sürdü). |
| 03_street_hand | 3 | 3 | GEÇTİ (WARN e) | Hi-Lo el durumu (v2 masa). |
| 05_minitable_hilo | 2 | 3 | GEÇTİ | v2: adım kartları + CHIP RAIL + placeholder kart; el-öncesi boşluk doldu. |
| 05b_cheat_bar | 3 | 3 | GEÇTİ | Hile zamanlama çubuğu. |
| 05c_craps | 3 | 3 | GEÇTİ | Barbut v2 tepsi + UNDER/OVER; zarlar öncesi kare (BUG-R17-04). |
| 05d_shell | 3 | 4 | GEÇTİ | Üç kâğıt v2 tam tasarım; kupa gölgeleri görünür (VP10-14 kapandı). |
| 05e_shell_pick | — | 3 | GEÇTİ (WARN not) | Seçim sonrası "-$25" etiketi + sonuç şeridi; "Pick a cup" ipucu eski (BUG-R17-08). |
| 05f_shell_result | — | 3 | GEÇTİ (WARN not) | Sonuç şeridi sabit; doğru-kupa kaldırma anı yakalanmadı. |
| 05g_hilo_new | — | 3 | GEÇTİ (WARN not) | Hi-Lo v2 el durumu; çarpan virgülü (BUG-R17-03). |
| 05h_craps_new | — | 3 | GEÇTİ | OVER 7 seçili altın; "Over 7 chosen — roll!". |
| 06_street_report | 3 | 2 | KALDI | NET LOSS -$49 iken satırlar $0/$0 ve grafik etiketi -$56 (BUG-R17-01). |
| 12_report | 3 | 3 | GEÇTİ (WARN g) | Venue raporu; run-4 +$241 gövde/kart uyumlu. |
| 12b_report_loss | 3 | 3 | GEÇTİ (WARN g) | NET LOSS -$39,965; Wages $0 + Unpaid wages -$20; aritmetik tutarlı. |
| 12c_after_decision | 3 | 3 | GEÇTİ | Karar sonrası aynı rapor (kök listesi kanıtı). |
| 12d_report_wages | 3 | 3 | GEÇTİ | Tier2: NET +$628, Wages -$38; satırlar toplama uyumlu. |
| 12e_report_milestones | 3 | 3 | GEÇTİ (WARN g) | Tier3: NET -$456, Wages -$67; başlıkta gece no yok (BUG-R17-07). |
| 08_citymap | 4 | 4 | GEÇTİ (WARN e) | Diorama+liderlik tam. |
| 08b_citymap_relocate | 3 | 3 | GEÇTİ (WARN f) | Tier3 onay kartı. |
| 24_relocate_confirm_t2 | 3 | 3 | GEÇTİ (WARN f) | Tier2 onay kartı. |
| 09_venue_plan | 3 | 4 | GEÇTİ | PLAN v3 tam: karton kabuk, hazırlık karoları, istatistikler, hap sekmeler, pastel kartlar. |
| 09b_toast_rows | 3 | 3 | GEÇTİ | Üç ikonlu toast satırı. |
| 09c_toast_dedup | 3 | 3 | GEÇTİ (WARN b-minor) | Dedup tek satır; satır sonu kırpık sürüyor. |
| 09d_toast_overlap_full | 3 | 3 | GEÇTİ | Overlap mesajı 2 satır tam. |
| 09e_plan_v3 | — | 4 | GEÇTİ | PLAN v3 GAMES sekmesi (sekme dönüşü sonrası). |
| 09f_plan_v3_decor | — | 4 | GEÇTİ | DECOR sekmesi: pastel pembe vitrinler + tema swatch'ı. |
| 15_placement_ghost | 3 | 3 | GEÇTİ (WARN e) | Hayalet + ipucu pili; v3 panel arkada. |
| 06_venue_night | 3 | 3 | GEÇTİ | Gece açılışı panel kapalı. |
| 10_venue_night_crowd | 3 | 3 | GEÇTİ | Gece kalabalığı. |
| 06b_instant_event | 3 | 3 | GEÇTİ | Dünya pini kırmızı ünlem, masa üstünde görünür; log targetRef=finalRef. |
| 06c_event_pin_clicked | 3 | 3 | GEÇTİ | Pin tıklanmış, satır temiz. |
| 13_minigame_roulette | 3 | 3 | GEÇTİ (WARN f) | Seçili RED; SPIN AGAIN. |
| 13b_roulette_multi | 3 | 3 | GEÇTİ (WARN f) | LAST NUMBERS dolu. |
| 14_minigame_blackjack | 3 | 3 | GEÇTİ (WARN f) | Atlas kartları (run-4 ana akış). |
| 14b_blackjack_ten | 3 | 3 | GEÇTİ* | *r16 karesi (host değişmedi); BUG-R17-05. |
| 14c_blackjack_faces | 3 | 3 | GEÇTİ* | *r16 karesi (host değişmedi); BUG-R17-05. |
| 08c_minigame_slot | 3 | 3 | GEÇTİ (WARN f) | Kabin + paytable çipleri. |
| 08c_minigame_slot_win | 3 | 3 | GEÇTİ (WARN f) | Kazanç çizgisi (run-4: 23 spinde). |
| 08_minigame | 3 | 3 | GEÇTİ (WARN f) | Host Hi-Lo. |
| 16_wardrobe | 3 | 3 | GEÇTİ (WARN kenar) | Quality kenar payı notu sürüyor. |
| 16b_wardrobe_scrolled | 3 | 3 | GEÇTİ | Alt satırlar tam. |
| 16c_wardrobe_filter | 3 | 3 | GEÇTİ | Hats filtresi; çipler tam metin. |
| 16d_wardrobe_row_locked | 3 | 3 | GEÇTİ | Kilit çipi tam metin. |
| 16e_wardrobe_buy_1000 | 3 | 3 | GEÇTİ (WARN not) | $1,000 satırı katalogda yok (kanıt notu r16'dan). |
| 17_staff_panel | 1 | 3 | GEÇTİ | Bu koşuda 3 aday + atamalar tam görünür; kırpık yok (VP10-06 gözlemi). |
| 17b_staff_scrolled | 3 | 3 | GEÇTİ | Scroll tam liste. |
| 17c_staff_assignment_card | 3 | 3 | GEÇTİ | Atama kartları. |
| 18_ranking | 3 | 3 | GEÇTİ (WARN metin) | Erken başlık çelişkisi sürüyor (BUG-R16-07). |
| 18b_ranking_after_week | 3 | 3 | GEÇTİ | Dinamik hafta başlığı. |
| 19_decision_card | 3 | 3 | GEÇTİ | Karar kartı; kök listesinde yalnız karar. |
| 10b_night_decision_queue | 3 | 3 | GEÇTİ | Karar açık, rapor köklerde yok. |
| 20_newspaper | 4 | 4 | GEÇTİ | Tek baskı. |
| 22_cutscene | 3 | 3 | GEÇTİ (WARN e) | Portre + altyazı. |
| 23_save_slots | 3 | 3 | GEÇTİ (WARN f) | Slot kartları tam. |
| 23b_save_slots_empty | 3 | 3 | GEÇTİ | EMPTY çipleri tam (4 satır). |
| 23c_save_slots_slot1 | 2 | 2 | KALDI | Pause-load hâlâ açılamadı (kanıt eksikliği, BUG-R16-10). |
| 25_tier2_night | 3 | 3 | GEÇTİ | Panel kapalı gece. |
| 25b_tier2_plan | 3 | 3 | GEÇTİ | Tier2 PLAN v3 açık kare. |
| 26_tier3_night | 3 | 3 | GEÇTİ | Tier3 gece panel kapalı. |
| 26b_tier3_plan | 3 | 3 | GEÇTİ (WARN g) | Tier3 DECOR v3. |
| 26c_tier3_decor_selected | 3 | 3 | GEÇTİ (WARN g) | Chandelier seçili + ipucu. |
| 26d_tier3_plan_v3 | — | 3 | GEÇTİ (WARN not) | Tier3 GAMES v3; istatistik aralığı çift tire (BUG-R17-06). |
| 27_settings | 3 | 3 | GEÇTİ (WARN f) | Ayarlar tam. |
| 27b_settings_toggle | 3 | 3 | GEÇTİ (WARN f) | Fullscreen topuzu ilk karede doğru (yeşil/açık). |
| 27c_settings_reopen | 3 | 3 | GEÇTİ (WARN f) | Kapat-aç sonrası seçim korunuyor. |

**Ortalama (kapı puanı): 226 / 73 = 3,10.** **GEÇTİ (v2): 71/73** (kalanlar: 06 sokak raporu aritmetiği, 23c kanıt eksikliği).

## VP10 kalan durumu (özet)

- **KAPANDI:** VP10-04 (05 v2 dolu), VP10-06 (17 bu koşuda kırpıksız), VP10-14 (kupa gölgeleri görünür), VP10-23 (27b topuz senkronu doğru) + r16'da kapananlar (02/05-pin/07/11/12/13/18).
- **KISMEN:** VP10-01 karar→rapor (run-4 kuyruk logları doğru; tier2'de organik karar temizliği gerekti — yarış bütünüyle kapandı denemez), VP10-03 toast (dedup+tam metin çalışıyor, satır kırpığı minör), VP10-08 gardırop Quality kenar payı (PLAN çipi içerde tam), VP10-20 rapor (venue tutarlı; sokak raporu aritmetiği BUG-R17-01), VP10-10 ranking erken metni.
- **AÇIK (P2 devam):** praise juice kanıtı yok, duvar arkası show-through, anlatı isim kutusu.

## Lint özeti

**73 kare | ERROR=42 | WARN=64 | eksik=0 | duplicate çift=21.** Gerekçeler `docs/qa/SCREENSHOT_LINT_r17.md` ekinde (host kabuğu tekrarı, sokak üçlemesi, tier gece çiftleri vb. — tamamı aynı-sahne farklı-durum; byte-özdeş md5 yok, E6/siyah/düz yok). Yeni kareler aile kuralıyla WARN'a düştü; ERROR kalanlar farklı aileler arası aynı-sahne çiftleridir.

## Yeni bug'lar (BUG-R17)

| ID | Ciddiyet | Ekran | Kanıt | Kök neden | Dosya | Durum |
|---|---|---|---|---|---|---|
| BUG-R17-01 | major | 06 | NET LOSS -$49; satırlar "Won on the street $0" + "No expenses" ($0/$0); grafik etiketi -$56; HUD/Total Cash $144 (200-56) — NET kartı üçünden de ayrışıyor | Sokak raporu net hesabı ile satır/grafik hesabı ayrışıyor | `NightReportPanel.cs` / street report builder | Açık |
| BUG-R17-02 | minor | (sokak sonu) | 4 koşunun tümünde EndNight ilk tıklaması raporu 8 sn içinde açmadı; yeniden deneme (gece2/3) veya direct CompleteNight (gece1) gerekliydi. r16 resmi koşusunda da aynı desen vardı — r17 regresyonu değil, süregelen sürücü/oyun sınırı | EndNight tıklama yolu (onClick.Invoke ile) sokak gece sonunu başlatmıyor olabilir; gerçek fare tıklamasıyla doğrulanmadı | `NightController` street end / sürücü | Açık (araştırılacak) |
| BUG-R17-03 | minor | 05g | Çarpanlar virgüllü: "Higher %8 x13,39", "Lower %86 x1,22" — İngilizce arayüzde ondalık virgülü | Çarpan biçimi CurrentCulture ile formatlanıyor | `StreetMiniTableView.cs` (Hi-Lo kapsül etiketi) | Açık |
| BUG-R17-04 | minor (kanıt) | 05c/05h | Barbut tepsisi karelerde zar öncesi boş; 64px zarlar ve 38px toplam hiç karelenmedi | Sürücü kareleri roll öncesi alıyor | sürücü (kanıt) | Açık (kanıt) |
| BUG-R17-05 | minor (kanıt/harness) | 14b/14c | r17'nin 4 koşusunda da blackjack avı oturumu açılamadı/hunt sessiz kırıldı; 14b/14c r16 kareleriyle tamamlandı (host değişmedi) | Hunt prelude'unda Start sonrası session null kalıyor | sürücü (kanıt) | Açık (kanıt) |
| BUG-R17-06 | minor | 26d | İstatistik madalyonu "-$175--$52" çift tireli aralık gösteriyor | Negatif aralık biçimi (aralık ayracı + negatif işareti üst üste) | `PlanPanelController.cs` (istatistik metni) | Açık |
| BUG-R17-07 | minor | 12e | Tier3 rapor başlığı "END OF NIGHT REPORT" (gece numarası yok); diğer raporlar "END OF NIGHT 6 REPORT" biçiminde | Başlık biçimi akışı farklı | `NightReportPanel.cs` | Açık |
| BUG-R17-08 | minor | 05e/05f | Sonuç sonrası bile "Pick a cup to lift." ipucu duruyor | Sonuç durumunda ipucu metni güncellenmiyor | `StreetMiniTableView.cs` (shell ipucu) | Açık |

Run-1 venue raporu notu (BUG-R16-13 devamı): run-1'de tier1 raporu satırları +$515/$0 iken NET +$120 gösteriyordu; run-4 venue raporları (12/12b/12d/12e) toplama uyumlu. Sokak raporundaki BUG-R17-01 aynı aileden.

Sarkan minörler: BUG-R16-01 (karar yarışı — run-4'te kuyruk logları temiz, tier2'de bir temizlik gerekti; açık izlemede), BUG-R16-02 (09c satır kırpığı), BUG-R16-07 (18 erken başlık), BUG-R16-08 (16 Quality kenar payı), BUG-R16-10 (23c pause-load), BUG-R9-06 ("YOU ARE" kenar payı).

## Ekonomi gözlemi (ayar yapılmadı)

- Sokak organik (run-4): $200 → gece sonları $144 / $109 / $64 / $91 (4 gece, debts=0; gece-içi `reached500=True` kaydı var ama gece sonu kasa geriliyor — bot oynaması varyansı). Mekân alımı DEBUGCASH top-up ile.
- Tier1 ilk mekân gecesi (run-4): $1.440 → **net +$241** (slot avı 23 spin dahil).
- Zarar gecesi (debug gider −$40.000): **NET LOSS -$39,965** (12b; Wages $0 + Unpaid wages -$20).
- Tier2 gecesi: **net +$628** (12d, Wages -$38). Tier3 gecesi: **net -$456** (12e, Wages -$67). Ayar yapılmadı.

## Ekran görüntüleri (özet)

73 kare `references/out/onizleme/r17/` ve kanıt kopyaları `qa17/screens/` altında; dosya bazında tek-cümle notlar kapı tablosundadır. Yeni tasarımlar: 05d/05e/05f (Üç kâğıt v2), 05g (Hi-Lo v2), 05h (Barbut v2 seçim), 09e/09f (PLAN v3 + DECOR), 26d (Tier3 PLAN v3). Eski tasarım kalıntısı yok: sokak masaları ve PLAN paneli yeni sprite'larla çiziliyor.

## Windows build

- Sürüm: **0.1.131** (`ProjectSettings.bundleVersion` 0.1.130 → 0.1.131; build raporu sürümü git-sayacı override ile 0.1.137 yazdı). Menü: `House Edge/Build/Windows (Release)` — Succeeded, hata 0, uyarı 72, 71,7 sn, 518,6 MB. Zip: `Builds/Windows/HouseEdge_v0.1.131_win64.zip` (93.560.668 bayt; v0.1.130'dan farklı boyut/tarih; exe+level0-3 doğrulandı). Exe çalıştırılmadı.

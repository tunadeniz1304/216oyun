# House Edge — QA Tur 12 Raporu (r11 düzeltme dalgası doğrulaması)

- Tarih: 2026-12-15, dal: `qa/wave1-retest12` (main @ `b87b136`: FIX-24…FIX-26)
- Yöntem: `VISUAL_GATE.md` v2 + `VISUAL_PUNCHLIST_r10.md` (VP10). Kareler aynı commit'ten, 51 kare 1920×1080, byte-özdeş yok; lint zorunlu koşuldu (`docs/qa/SCREENSHOT_LINT_r12.md`, profil yeni kare adlarıyla güncellendi).
- Derleme 0 hata. `Generate All` + `Rebuild All Scenes` sonrası konsol temiz (yalnız bilinen `decision_raid` weight-0 notu).
- EditMode: **1123/1123 geçti** (109 sınıf; MonteCarlo/Explicit hariç kendi listemle. Bildirilen 1104/19 ECall farkı koşulan kümedeki 19 testten gelir; başarısız yok).
- Duman (diag koşusu, 4 tekrar): isim "Lucky Tony" + Dock Rat kökeni → sokak (organik 2 gece) → CityMap → mekân → Plan (hayalet ilk geçerli hücrede) → gardırop (scroll dahil) → personel (scroll dahil) → gece → dört mini oyun oturumu (rulet çoklu spin, blackjack As/yüzlü + 10'lu kartlar) → **gece-içi karar (10b) → karar sonrası rapor (12c) → negatif net raporu (12b)** → tier2 (kuyruk günlüğü + Wages raporu 12d) / tier3 (kuyruk günlüğü) → hafta sıralaması (18b) → slot kaydı/yükleme. Kareler: `qa12/screens/` + `references/out/onizleme/r12/`.

## Bu turda doğrulanan ana düzeltmeler (main FIX-24…FIX-26)

- **FIX-24 tek modal kuyruğu:** Gece-içi karar açıkken rapor görünmüyor; seçim sonrası rapor aynı akışta açılıyor (10b → 12c kanıtı; tier2/tier3 gecelerinde de kuyruk günlüğü + rapor akışı izlendi). **Ama:** ilk koşuda karar kartı gece-sonu raporunun **üstüne** bindi (BUG-R12-01) — kuyruk gece-sonu spawn yarışını kapatmıyor.
- **FIX-24 rapor:** NET LOSS kırmızı kart −$39,105, Total Cash HUD ile mutabık (12b); tier2 raporunda Wages satırı −$155 görünür (12d). Zarar gecesinde Wages satırı yok (BUG-R12-06).
- **FIX-25 personel/toast/kupa/pin/gardırop:** Personel paneli scroll ile tam (17b: adaylar+atamalar+kilitli roller); 1280×876 varsayılanında 3 personel görünür ama 2. aday hâlâ alt kenarda kırpık (17, VP10-06 sürüyor). Toast metinleri insan dili; aynı mesaj tekrarı hâlâ dedup'suz (BUG-R12-02). Shell ipucu şeridi var (05d), gölge yok (BUG-R12-04). EVENT LOG satırında ikon plakası var (06b); tıklama sonrası log temizleniyor (06c). Gardırop sağ iç payı iyileşti; "Quality: Standard" hâlâ kenara dayanıyor (BUG-R12-09).
- **FIX-26 placement/dekor/ranking:** Hayalet ilk geçerli hücrede yeşil ayak-izi çerçevesiyle + "Click to place · R rotate · Esc cancel" ipucu pili, sahne karartması yok (15). Tier3 sahnesinde bar/avize/sahne önizlemeleri görünür (26); DECOR tema kartı swatch önizlemeli, seçili Chandelier kartı altın çerçeveli (26b/26c). Ranking başlığı dinamik: hafta sonrası "Week 1 live standings" + LIVE·WEEK 1 düğmesi (18b).

## Bu dalda düzeltilenler

- Oyun kodu değişmedi. Sürücüye (yalnız Debug) r12 kanıt akışları eklendi: 14c As/yüzlü kart avı, 17b personel scroll, 26c dekor seçimi + Escape, 10b gece-içi karar + 12c/12b zarar raporu gecesi, tier gece kareleri öncesi karar temizliği, 18b hafta sıralaması (CityMap kestirmesi), 06c pin tıklama sonrası kare.
- `tools/qa/screenshot_lint.py` profili r10–r12 zorunlu kare adlarıyla tamamlandı.
- Build sürümü: `ProjectSettings.bundleVersion` 1.0 → **0.1.117** (yalnız sürüm alanı); yeni zip adı `HouseEdge_v0.1.117_win64.zip`.

## Görsel kapı tablosu (r11 bağımsız → r12, v2)

| Ekran | r11 bağ. | r12 puan | Sonuç | Bulgular |
|---|---:|---:|---|---|
| 01_mainmenu | 3 | 3 | GEÇTİ (WARN f) | Pasif CONTINUE + NO SAVE YET. |
| 09_continue | 3 | 3 | GEÇTİ (WARN f) | Etkin CONTINUE; 01'den farklı duruma kanıtlı. |
| 02_character | 3 | 3 | GEÇTİ (WARN e,f) | NAME alanı + CHOOSE ORIGIN (Dock Rat seçili); "YOU ARE" kenara ~4px (sürüyor). |
| 02b_randomize | 3 | 3 | GEÇTİ (WARN e,f) | İsim/köken alanları dolu. |
| 02c_attributes | 3 | 3 | GEÇTİ (WARN e,f) | Nitelik denetimleri tam; köken kartları görünür. |
| 03_tutorial | 4 | 4 | GEÇTİ | Balon gövde metni dolu; etiket kesikleri yok. |
| 04_street_scene | R-13 | 4 | 4 | GEÇTİ | Altın PLAY hapı + tooltip tam. |
| 07_hud_goal | 3 | 4 | GEÇTİ | 2. gece HUD durumu; 04'ten farklı an. |
| 03_street_hand | 3 | 3 | GEÇTİ (WARN e) | 10♠ atlas kartı; Higher/Lower koyu metinli. |
| 05_minitable_hilo | 2 | 2 | KALDI | El öncesi sol çuha boş baskın; $10 fişi mavi ikonlu. |
| 05b_cheat_bar | 3 | 3 | GEÇTİ | Zamanlama çubuğu + SPACE etiketi. |
| 05c_craps | 3 | 3 | GEÇTİ | UNDER/OVER kapsülleri okunaklı. |
| 05d_shell | 3 | 3 | GEÇTİ (WARN c) | "Pick a cup to lift." ipucu var; temas gölgesi yok (BUG-R12-04). |
| 06_street_report | 3 | 3 | GEÇTİ (WARN f,g) | Satırlar dolu; grafik tek çubuk (2. gece doğal). |
| 12_report | 3 | 3 | GEÇTİ (WARN e,g) | NET +$576 yeşil; Total Cash mutabık; arkada sızıntı yok. |
| 12b_report_loss | — | 3 | GEÇTİ (WARN g) | NET LOSS −$39,105 kırmızı; HUD==Total Cash; Wages satırı yok (BUG-R12-06). |
| 12c_after_decision | — | 3 | GEÇTİ | Karar kapanınca rapor açılıyor (kuyruk kanıtı). |
| 12d_report_wages | — | 3 | GEÇTİ | Tier2 raporu: Wages −$155 satırı + NET LOSS −$256 kırmızı. |
| 08_citymap | 4 | 4 | GEÇTİ (WARN e) | Diorama+liderlik+dönüm noktaları tam. |
| 08b_citymap_relocate | 3 | 3 | GEÇTİ (WARN f) | Tier3 onay kartı tek özet; host/beyaz kare yok. |
| 24_relocate_confirm_t2 | 3 | 3 | GEÇTİ (WARN f) | Tier2 onayı tek özet. |
| 09_venue_plan | 3 | 3 | GEÇTİ (WARN e) | Panel açık; OPEN NIGHT altın; toast sol sütunda. |
| 15_placement_ghost | 2 | 3 | GEÇTİ | Yeşil ayak-izi çerçevesi ilk geçerli hücrede + ipucu pili; sahne aydınlık. |
| 06_venue_night | 3 | 3 | GEÇTİ | Panel kapalı + PLAN düğmesi; öğretici 2 satır metinli. |
| 10_venue_night_crowd | 3 | 3 | GEÇTİ | Gece sonu kalabalığı masalarda. |
| 06b_instant_event | 2 | 2 | KALDI | EVENT LOG ikon plakası var; dünya pini karede belirgin değil (BUG-R12-03). |
| 06c_event_pin_clicked | — | 3 | GEÇTİ | Pin tıklanmış: log satırı temizlenmiş, pin noktası (yeşil) görünür. |
| 13_minigame_roulette | 3 | 3 | GEÇTİ | Seçili RED altın vurgulu; SPIN AGAIN. |
| 13b_roulette_multi | 3 | 3 | GEÇTİ | LAST NUMBERS 3 satır (22/8/29 BLACK). |
| 14_minigame_blackjack | 2 | 3 | GEÇTİ | Yüz kartları atlas pip'leriyle dolu. |
| 14b_blackjack_ten | 2 | 3 | GEÇTİ | Dealer açık kartı 10♣; "Dealer: 10 + ?" biçimi doğru. |
| 14c_blackjack_faces | — | 3 | GEÇTİ | Dealer A♦ açık; oyuncu K♦+10♣; seçili $25 fişi halkalı. |
| 08c_minigame_slot | 3 | 3 | GEÇTİ | Kabin+makaralar+paytable tam. |
| 08_minigame | 3 | 3 | GEÇTİ | HI-LO MINI-GAME; PLAY AGAIN aktif. |
| 16_wardrobe | 3 | 3 | GEÇTİ (WARN kenar) | 7 satır tam; Quality metni sağ kenara dayanıyor (BUG-R12-09). |
| 16b_wardrobe_scrolled | 3 | 3 | GEÇTİ | Alt satırlar tam görünür. |
| 17_staff_panel | 3 | 1 | KALDI | (b) 2. aday satırı panel altında kırpık (VP10-06 P0 sürüyor). |
| 17b_staff_scrolled | — | 3 | GEÇTİ | Scroll ile adaylar/atamalar/kilitli roller tam. |
| 18_ranking | 3 | 3 | GEÇTİ (WARN metin) | Canlı değerler dolu; erken başlık metni hâlâ "opens Night 7" (BUG-R12-08). |
| 18b_ranking_after_week | — | 3 | GEÇTİ | "Week 1 live standings" dinamik başlık; YOU #1 canlı değerlerle. |
| 19_decision_card | 3 | 3 | GEÇTİ | Bouncer illüstrasyonu; X altın halkalı ~44px; HUD hapları gizli. |
| 10b_night_decision_queue | — | 3 | GEÇTİ | Gece-içi karar açık (Commissioner); rapor henüz yok (kuyruk kanıtı). |
| 20_newspaper | 4 | 4 | GEÇTİ | Tek baskı; foto/alıntı/hava kutusu dolu. |
| 22_cutscene | 3 | 3 | GEÇTİ (WARN e) | Portre sahnesi + altyazı + 1/3 göstergesi. |
| 23_save_slots | 3 | 3 | GEÇTİ (WARN f) | Ad üstte/meta altta; Load krem/Delete kırmızı. |
| 25_tier2_night | 3 | 3 | GEÇTİ | Panel kapalı + PLAN düğmesi; mor zemin dokusu. |
| 25b_tier2_plan | 3 | 3 | GEÇTİ | Tier2 plan açık kare; OPEN NIGHT altın. |
| 26_tier3_night | 3 | 3 | GEÇTİ | Panel kapalı; sahnede avize/sahne/bar önizlemeleri görünür. |
| 26b_tier3_plan | 3 | 3 | GEÇTİ (WARN g) | DECOR sekmesi: tema önizleme swatch'ı + dekor kartları. |
| 26c_tier3_decor_selected | — | 3 | GEÇTİ (WARN g) | Chandelier seçili (altın çerçeve) + yerleştirme ipucu pili. |
| 27_settings | 3 | 3 | GEÇTİ (WARN f) | Seçili çözünürlük altın dolgu. |

**Ortalama: 154 / 51 = 3,02** (r11 bağımsız 2,98/42). **GEÇTİ (v2 kapı): 48/51** (kalanlar: 05, 06b, 17). (e)/(f) WARN'ları v2'de kapıyı kapatmıyor; puanlara yansıtıldı.

## VP10 kapanış tablosu

| VP10 | Konu | Durum (r12 kanıtı) |
|---|---|---|
| VP10-01 | Karar raporun üstüne biniyor | **AÇIK** — run-1'de karar raporun üstünde açıldı (BUG-R12-01); run-3/4'te kuyruk doğru çalıştı (10b→12c, tier günlükleri). Yarış koşulu sürüyor. |
| VP10-02 | Öğretici gövdesi çizilmiyor | **KAPANDI** — balon gövde metinleri tüm karelerde dolu (maxVisibleLines düzeltmesi). |
| VP10-03 | Toast stale/dedup | **KISMEN** — ham ID/stale yok; aynı mesaj tekrarı (dedup) hâlâ yok (BUG-R12-02). |
| VP10-04 | 05 boş çuha/ipucu | **KISMEN** — 05b/05c/05d iskeletleri dolu; 05 el-öncesi sol çuha hâlâ boş baskın (puan 2). |
| VP10-05 | 06b dünya pini yok | **KISMEN** — log/icon plakası görünür (06b/06c); dünya pini karede zayıf (BUG-R12-03). |
| VP10-06 | 17 aday kırpığı | **AÇIK** — varsayılan görünümde 2. aday kırpık sürüyor (17); scroll tam gösteriyor (17b). (b) P0. |
| VP10-07 | Yüz/As boş krem + Dealer:05 | **KAPANDI** — atlas pip yüzleri (14c: A♦/K♦/10♣); "Dealer: A + ?" biçimi doğru. |
| VP10-08 | 16 Quality kesik (b) | **KISMEN** — sağ iç pay iyileşti; metin hâlâ kenara dayanıyor (BUG-R12-09). |
| VP10-09 | 26b TH monogramı/ikonlar | **KISMEN** — tema önizleme swatch'ı var, DECOR ikonları 26c'de büyük; sahne dekoru 26'da görünür. |
| VP10-10 | Ranking başlık çelişkisi | **KISMEN** — hafta sonrası dinamik başlık doğru (18b); erken görünümde eski metin sürüyor (18, BUG-R12-08). |
| VP10-11 | NAME/origin yok | **KAPANDI** — isim alanı + 3 köken kartı (02 ailesi). |
| VP10-12 | X düğmesi küçük/koyu | **KAPANDI** — X altın halkalı ~44px belirgin (19/10b). |
| VP10-13 | Hayalet oda dışı/vurgusuz | **KAPANDI** — ilk geçerli hücrede yeşil ayak-izi + ipucu pili, sahne aydınlık (15). |
| VP10-14 | Shell gölgesi yok | **AÇIK** — 05d kupalarında temas gölgesi hâlâ yok (BUG-R12-04). |
| VP10-15 | Mini masa iskeleti seyrek | **KISMEN** — 05b barı/05c kapsülleri/05d ipucu dolu; 05 el-öncesi iskelet zayıf. |
| VP10-16 | Seçili fiş/SPIN vurgusu | **KISMEN** — seçili fiş altın halkalı (14c), SPIN AGAIN kapsülü (13b); alt bant koyu şerit sürüyor. |
| VP10-17 | Kalabalık/dekor yokluğu | **KISMEN** — kalabalık 10–14 figür; Tier3'te bar/avize/sahne sahnede görünür (26); oturan müşteri az. |
| VP10-18 | Sokak öğretici gövdesiz | **KAPANDI** — gövde metinleri dolu; PLAY hapı var. |
| VP10-19 | Piyasa juice (P2) | **AÇIK** — kazanç anı uçan etiket/parçacık kanıtı yok. |
| VP10-20 | Rapor seyrek kolonlar | **KISMEN** — 12/12d satırları dolu (Wages −$155 12d'de); 12b Wages satırı kayıp (BUG-R12-06), grafik geçmişi seyrek. |
| VP10-21 | 08b/24 sağ boş bant (P2) | **KISMEN** — modal merkezde, sağda karartılmış harita (tasarım). |
| VP10-22 | Anlatı cila (P2) | **KISMEN** — cutscene portre sahnesi var; konuşmacı isim kutusu yok. |
| VP10-23 | Ayarlar onay dili (P2) | **KISMEN** — seçili çözünürlük altın; onay kutusu dili sürüyor. |
| VP10-24 | PLAN hover/etki çipleri (P2) | **AÇIK** — hover/etki çipi kanıtı yok. |
| VP10-25 | Sokak prop/etiket dili (P2) | **KISMEN** — etiketler kompakt + PLAY hapı; lamp işareti küçük. |
| VP10-26 | Duvar arkası yarı saydam chibi (P2) | **KISMEN** — 25'te duvar arkası figürler yarı saydam sızıyor (show-through sürüyor). |

## Lint özeti

**51 kare | ERROR=44 | WARN=5 | eksik=0 | duplicate çift=22.** ERROR'ların tamamı aynı sahne durum çiftleri (02 adımları ×3, sokak üçlüsü ×3, rapor üçlüsü ×3 (12/12b/12c), blackjack üçlüsü ×3 (14/14b/14c), gece üçlüsü (06/06c/10), rulet/gardırop/ranking çiftleri, 08b~24, 03hand~05b, 05c~05d); E6/saf beyaz/siyah/düz ERROR yok. WARN: 5 aşırı pozlama (yalnız PLAN-açık kareler). Gerekçeler `docs/qa/SCREENSHOT_LINT_r12.md` ekinde.

## Yeni bug'lar (BUG-R12)

| ID | Ciddiyet | Ekran | Kanıt | Kök neden | Dosya | Durum |
|---|---|---|---|---|---|---|
| BUG-R12-01 | major | 12_report (run-1) | Karar kartı ("Table Fight") END OF NIGHT raporunun üstünde (run-1 karesi); run-3/4'te kuyruk doğru çalıştı (10b→12c, tier günlükleri) | Gece-sonu karar spawn'ı rapor modalıyla yarışıyor; FIX-24 kuyruğu bu yarışı kapatmıyor | EventManager zamanlaması / NarrativeModalCoordinator | Açık (VP10-01 devamı) |
| BUG-R12-02 | minor | 09/25b/26c | Aynı placement mesajı toast'ta tekrar basılıyor | Toast kuyruğunda dedup yok | `UI/ToastView.cs` | Açık |
| BUG-R12-03 | minor | 06b/06c | EVENT LOG ikon plakası var; dünya pini karede belirgin değil (06c'de log temizlenmiş) | Pin sprite/ölçek/konum | `InstantEventBar.cs` | Açık |
| BUG-R12-04 | minor | 05d | Kupaların altında temas gölgesi yok | Gölge sprite'ı eklenmemiş | `StreetMiniTableView.cs` | Açık |
| BUG-R12-05 | minor=(b) | 17 | 2. aday satırı varsayılan görünümde panel altında kırpık; scroll tam gösteriyor (17b) | Aday viewport yüksekliği = panel dışı kırpma | `UI/Staff/StaffPanel.cs` | Açık (VP10-06) |
| BUG-R12-06 | minor | 12b | Expenses'ta Wages satırı yok (−$40,000 debug gideri Other cash altında; 12d'de Wages −$155 var) | WagesDue koşullu basımı / gider şeması | `NightReportPanel.cs` | Açık |
| BUG-R12-07 | minor | 18 | Başlık "First ranking table opens on Night 7" canlı değer tablosunun üstünde | Erken durum metni canlı veriyle çelişiyor | `RankingPanel.cs` (BuildHeader) | Açık |
| BUG-R12-08 | minor | 16 | "Quality: Standard" sağ iç kenara dayanıyor | Sağ iç pay yetersiz | `WardrobeShopPanel.cs` | Açık |
| BUG-R12-09 | minor | 26b/26c | DECOR ikonları küçük (avize 26b'de ~30px; 26c seçili kartta büyük) | Katalog ikon içerik kutusu (DECOR) | `SceneBuilder.Build.cs` / item sprite'ları | Açık (kısmi iyileşme) |
| BUG-R12-10 | minor | (sürücü) | Slot-load tıklamasında coroutine MissingReferenceException ile ölüyor (her koşu) | Unload sırasında yok edilmiş host erişimi | `Debug/AutoPlaySmokeDriver.cs` | Açık (harness) |

Önceki turlardan sarkanlar: BUG-R11-02 (toast dedup, yukarıda), BUG-R11-06 (02 "YOU ARE" kenar payı — 02 karesinde sürüyor), BUG-R11-08 (08 footer sıkışıklığı — sürüyor).

## Ekonomi gözlemi (ayar yapılmadı)

- Sokak organik (run-4): $200 → gece sonları **198 → 170** (2 gecede `$500` gece-içi aşıldı (reached500=True), final $170; mekân alımı DEBUGCASH top-up ile).
- Tier1 ilk mekân gecesi (diag 4 masa): $1.440 → **net +$451**.
- Zarar gecesi (debug gider −$40.000 ile): NET LOSS −$39,105 (12b); tier2 gecesi de organik NET LOSS −$256 ile kapandı (12d, Wages −$155 satırıyla).
- Tier2 debug gecesi (run-4): **net +$225**. Tier3 debug gecesi: **net −$22,914** (olumsuz olay varyansı; rapor kuyruk günlüğüyle birlikte).

## Ekran görüntüleri (tek cümle)

| Dosya | Not |
|---|---|
| `01_mainmenu.png` | Kayıtsız menü: pasif CONTINUE + NO SAVE YET. |
| `09_continue.png` | Kayıtlı dönüş: CONTINUE etkin. |
| `02_character.png` | NAME alanı "Lucky Tony" + Dock Rat kökeni seçili. |
| `02b_randomize.png` | Randomize karakter; isim/köken dolu. |
| `02c_attributes.png` | Nitelik denetimleri + köken seçimi görünür. |
| `03_tutorial.png` | Öğretici ilk adım; gövde metni dolu. |
| `04_street_scene.png` | Tooltip + altın PLAY hapı; çakışma yok. |
| `07_hud_goal.png` | 2. gece HUD durumu (farklı kasa/hedef). |
| `03_street_hand.png` | 10♠ atlas kartı; Higher/Lower koyu metinli. |
| `05_street_minitable_hilo.png` | El öncesi masa; sol çuha boş baskın. |
| `05b_cheat_bar.png` | Zamanlama çubuğu + SPACE etiketi. |
| `05c_craps.png` | UNDER/OVER kapsülleri + Roll dice. |
| `05d_shell.png` | "Pick a cup to lift." ipucu var; gölge yok. |
| `06_street_report.png` | Sokak raporu: satırlar dolu, tek çubuk grafik (2. gece). |
| `06_venue_night.png` | Gece açılışı: PLAN kapalı + PLAN düğmesi; öğretici metni dolu. |
| `06b_instant_event.png` | EVENT LOG "Burst Pipe" ikon plakası; dünya pini zayıf. |
| `06c_event_pin_clicked.png` | Pin tıklanmış: log satırı temizlenmiş, pin noktası görünür. |
| `10_venue_night_crowd.png` | Gece sonu kalabalığı masalarda; panel kapalı. |
| `12_report.png` | NET +$576 yeşil kart; Total Cash mutabık. |
| `12b_report_loss.png` | NET LOSS −$39,105 kırmızı kart; Wages satırı yok. |
| `12c_after_decision.png` | Karar sonrası aynı zarar raporu (kuyruk kanıtı). |
| `12d_report_wages.png` | Tier2 raporu: Wages −$155 satırı + NET LOSS −$256. |
| `08_citymap.png` | Harbor dioraması + liderlik + dönüm noktaları tam. |
| `08b_citymap_relocate.png` | Tier3 onay kartı tek özet; host/beyaz kare yok. |
| `24_relocate_confirm_t2.png` | Tier2 onay kartı tek özet. |
| `08c_minigame_slot.png` | Kabin+makaralar+paytable tam. |
| `08_minigame.png` | Host Hi-Lo: atlas kartı + PLAY AGAIN. |
| `13_minigame_roulette.png` | Seçili RED altın vurgulu; tek LAST NUMBERS kaydı. |
| `13b_roulette_multi.png` | LAST NUMBERS 3 satır dolu; SPIN AGAIN aktif. |
| `14_minigame_blackjack.png` | Atlas kartları net; etiketler büyük. |
| `14b_blackjack_ten.png` | Dealer açık kartı 10♣. |
| `14c_blackjack_faces.png` | Dealer A♦ açık; oyuncu K♦+10♣; seçili fiş halkalı. |
| `09_venue_plan.png` | PLAN açık; OPEN NIGHT altın; toast sol sütunda. |
| `15_placement_ghost.png` | Yeşil ayak-izi çerçevesi + ipucu pili; sahne aydınlık. |
| `16_wardrobe.png` | 7 satır tam; Quality metni kenara dayanıyor. |
| `16b_wardrobe_scrolled.png` | Alt satırlar tam görünür. |
| `17_staff_panel.png` | 3 personel + barlar; 2. aday altta kırpık. |
| `17b_staff_scrolled.png` | Scroll: adaylar/atamalar/kilitli roller tam. |
| `18_ranking.png` | Canlı değerler dolu; başlık eski metinle çelişiyor. |
| `18b_ranking_after_week.png` | "Week 1 live standings" dinamik başlık; YOU #1 canlı değerlerle. |
| `19_decision_card.png` | Bouncer illüstrasyonu tam; X belirgin. |
| `10b_night_decision_queue.png` | Gece-içi karar (Commissioner); rapor henüz yok. |
| `20_newspaper.png` | Tek baskı gazete; foto/alıntı/hava kutusu dolu. |
| `22_cutscene.png` | Portre sahnesi + altyazı + 1/3 göstergesi. |
| `23_save_slots.png` | Ad üstte/meta altta; Load krem/Delete kırmızı. |
| `25_tier2_night.png` | Tier2 gece: panel kapalı + PLAN düğmesi; mor zemin. |
| `25b_tier2_plan.png` | Tier2 plan açık kare. |
| `26_tier3_night.png` | Tier3 gece: avize/sahne/bar önizlemeleri sahnede görünür. |
| `26b_tier3_plan.png` | DECOR sekmesi: tema önizlemesi + dekor kartları. |
| `26c_tier3_decor_selected.png` | Chandelier seçili (altın çerçeve) + yerleştirme ipucu pili. |
| `27_settings.png` | Seçili çözünürlük altın dolgu. |

## Windows build

- Menü: `House Edge/Build/Windows (Release)`.
- Sonuç: **Succeeded**, hata 0, uyarı 73, 62,3 sn, 498,3 MB.
- Sürüm: **0.1.117** (`ProjectSettings.bundleVersion` bu turda 1.0 → 0.1.117 yapıldı; build script git sayısından da üretebiliyor). Zip: `Builds/Windows/HouseEdge_v0.1.117_win64.zip` (89.472.537 bayt). Exe çalıştırılmadı.

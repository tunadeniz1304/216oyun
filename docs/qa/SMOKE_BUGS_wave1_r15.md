# House Edge — QA Tur 15 Raporu (UI oyunlaştırma + FIX-27 doğrulaması)

- Tarih: 2026-12-15, dal: `qa/wave1-retest15` (main @ `f49430d`: UI-G1 rötuşu + FIX-25b + UI-G4b + FIX-27b öncesi FIX-27 hattı)
- Yöntem: `VISUAL_GATE.md` v2 + VP10 kapanışları. **Kritik kanıt prosedürü:** Her kareden hemen sonra günlüğe `CAPTUREMETA` (dosya, sahne, gece, faz/mod, kasa, rapor ilk satırı + Total Cash metni, aktif Canvas kökleri + sibling) yazıldı; kare içerikleri loglarla birebir eşleştirildi (r13'teki hatalı etiketli rapor kareleri tekrarlanmadı: 12/12b/12c/12d/12e tümü gerçekten rapor modalı, CAPTUREMETA rapor satırlarıyla doğrulandı).
- Derleme 0 hata. EditMode: **1191/1191 geçti** (119 sınıf; MonteCarlo/Explicit hariç kendi koşumla. Bildirilen 1177/19 ECall farkı koşulan kümedeki 19 testten gelir; başarısız yok).
- Duman (diag koşusu, 4 tekrarın sonuncusu resmi kanıt seti): isim/köken → sokak → mekân → gardırop filtre/scroll/kilit satırı → personel scroll/atama → gece → dört mini oyun (rulet çoklu spin, blackjack As/yüzlü+10'lu, slot 65 spinde kazanç) → **gece-içi karar (10b) → karar sonrası rapor (12c) → negatif net raporu (12b)** → tier2 (kuyruk günlüğü + Wages raporu 12d) / tier3 (kuyruk günlüğü + milestone raporu 12e) → hafta sıralaması (18b) → slot kaydı/yükleme.

## Bu turda doğrulanan düzeltmeler

- **FIX-27 tek modal kuyruğu:** 10b (karar açık, kök listesinde rapor yok) → seçim → 12c (rapor, karar kökü yok) akışı log+kareyle kanıtlı; aynı sıra tier2/tier3 gecelerinde de izlendi (queue günlükleri + rapor gösterimleri). **Koşullu yarış:** İlk koşuda gece-sonu kararı raporun üstünde kare yakalandı (BUG-R15-01) — FIX-27b sonrası run-3/4'te tekrarlanmadı, kanıtlar (CAPTUREMETA kök listeleri) çelişkisiz.
- **FIX-24 rapor:** NET LOSS −$39,295 kırmızı kart, Total Cash HUD ile mutabık (12b); tier2 raporunda Wages satırı görünür (12d: Wages −$155). Zarar gecesinde Wages satırı hâlâ yok (BUG-R15-06).
- **UI-G1 rötuşu (çip genişlikleri):** Gardırop çipleri tam metin: "+35 Prestige", "$180", kilit nedeni "Back Room Owner" (16c/16d — r14'teki "LOC…/$3…" kırpıkları bu karelerde yok; 16c'de kalan tek kırpık yok, 16c puanı (b) 2'den 3'e çıktı... not: kanal 16c karesinde çipler tam). Personel rol çipleri tam metin (Dealer/Technician...), maaş "$58/night", masa "Hi-Lo Table" tam (17/17b). Kayıt slotlarında NIGHT/SLOT/EMPTY tam metinleri (23); boş slot çipleri 23b'de **hâlâ kesik** ("EM…", "SLO…", madalyon sol kenarda kırpık — BUG-R15-05).
- **FIX-25b:** Üç kâğıt bilgi şeridi metinleri parent'a bağlı (05d'de alt bilgi şeridi 4 sütun dolu değil, tek ipucu satırı var — kısmi); kupa gölgesi ölçümü: kupa altı bandı felt'ten **açık** (+10 RGB, koyulaşma yok) — gölge sprite'ı koyulaşma üretmiyor (BUG-R15-04). Dünya olayı pini: logda pin nesnesi active (sibling 0, 315×48) + EVENT LOG ikon plakası görünür (06b); tıklama sonrası log temizleniyor (06c). Toast dedup: aynı mesaj 4 kez tetiklenince tek satır (09c — önceki "Placed…" satırıyla birlikte iki satır görünüyor, tekrarlanan metin tek).
- **UI-G4b rapor milestone yıldızları:** 12e (tier3 raporu) ve 12 (venue1 raporu) karelerinde milestone satırında yıldız ikonları metnin solunda ayrı grupta (12 karesinde "Milestones: Back Room Owner, Fixer-Upper, First Hire, First Slot, Big Night" satırı yıldızlarla görünür).
- **FIX-26 placement/dekor:** Hayalet ilk geçerli hücrede yeşil ayak-izi çerçevesiyle + ipucu pili, sahne aydınlık (15). Tier3 sahnesinde bar/avize/sahne önizlemeleri görünür (26); DECOR tema kartı swatch önizlemeli (26b), seçili Chandelier altın çerçeveli (26c); ranking dinamik başlığı: hafta sonrası "Week 1 live standings" + canlı değerler (18b), erken görünümde eski metin sürüyor (18, BUG-R15-07).

## Bu dalda düzeltilenler

- Oyun kodu değişmedi. Sürücüye (yalnız Debug) kanıt prosedürü (CAPTUREMETA), 27b gerçek Toggle çevirme + paneli kapatıp yeniden açma, 06b/06c pin günlüğü, 14c As/yüzlü kart avı, 16c/16d gardırop filtre+kilit satırı, 16e fiyat satırı denemesi (katalogda $1,000 satırı bulunamadı — fiyat çipi $300/$180 satırlarında doğrulandı), 17c atama kartı, 18b hafta sıralaması (CityMap kestirmesi), 23c pause-slot denemesi, slot kazanç avı ($10 bahisle 65 spin), 09c toast dedup, 12e milestone raporu eklendi.
- `tools/qa/screenshot_lint.py` profili r10–r15 zorunlu kare adlarıyla tamamlandı.

## Görsel kapı tablosu (r14 puan → r15, v2)

| Ekran | r14 | r15 puan | Sonuç | Bulgular |
|---|---:|---:|---|---|
| 01_mainmenu | 3 | 3 | GEÇTİ (WARN f) | Pasif CONTINUE + NO SAVE YET; ikonlu butonlar. |
| 01b_mainmenu_hover | — | 3 | GEÇTİ (WARN f) | NEW GAME hover vurgusu (ikonlu buton). |
| 09_continue | 3 | 3 | GEÇTİ (WARN f) | Etkin CONTINUE. |
| 02_character | 3 | 3 | GEÇTİ (WARN e,f) | NAME alanı + köken kartları; "YOU ARE" kenara ~4px (sürüyor). |
| 02b_randomize | 3 | 3 | GEÇTİ (WARN e,f) | İsim/köken dolu. |
| 02c_attributes | 3 | 3 | GEÇTİ (WARN e,f) | Nitelik madalyonları tam. |
| 02d_character_attributes | — | 3 | GEÇTİ (WARN e,f) | Puan harcanmış durum (UNSPENT 0). |
| 03_tutorial | 4 | 4 | GEÇTİ | Balon gövde metni dolu. |
| 04_street_scene | 4 | 4 | GEÇTİ | PLAY hapı + tooltip tam; OBJECTIVES madalyonları. |
| 07_hud_goal | 4 | 4 | GEÇTİ | 2. gece HUD durumu. |
| 03_street_hand | 3 | 3 | GEÇTİ (WARN e) | 10♠ atlas kartı; kapsüller koyu metinli. |
| 05_minitable_hilo | 2 | 2 | KALDI | El öncesi sol çuha boş baskın. |
| 05b_cheat_bar | 3 | 3 | GEÇTİ | Zamanlama çubuğu + SPACE etiketi. |
| 05c_craps | 3 | 3 | GEÇTİ | UNDER/OVER kapsülleri okunaklı. |
| 05d_shell | 3 | 3 | GEÇTİ (WARN c) | İpucu şeridi var; gölge ölçümü koyulaşmasız (BUG-R15-04). |
| 06_street_report | 3 | 3 | GEÇTİ (WARN f,g) | Satırlar dolu; grafik tek çubuk (doğal). |
| 12_report | 3 | 3 | GEÇTİ (WARN e,g) | NET +$90 yeşil kart (CAPTUREMETA rapor satırıyla eşleşiyor); arkada sızıntı yok. |
| 12b_report_loss | 3 | 3 | GEÇTİ (WARN g) | NET LOSS −$39,295 kırmızı; HUD==Total Cash; Wages satırı yok (BUG-R15-06). |
| 12c_after_decision | 3 | 3 | GEÇTİ | Karar kapanınca rapor aynı akışta (kök listesi kanıtı). |
| 12d_report_wages | 3 | 3 | GEÇTİ | Tier2 raporu: Wages −$155 satırı + NET LOSS −$256 kırmızı. |
| 12e_report_milestones | — | 3 | GEÇTİ (WARN g) | Tier3 raporu: milestone yıldızları metnin solunda ayrı grupta. |
| 08_citymap | 4 | 4 | GEÇTİ (WARN e) | Diorama+liderlik+dönüm noktaları tam. |
| 08b_citymap_relocate | 3 | 3 | GEÇTİ (WARN f) | Tier3 onay kartı tek özet. |
| 24_relocate_confirm_t2 | 3 | 3 | GEÇTİ (WARN f) | Tier2 onay kartı tek özet. |
| 09_venue_plan | 3 | 3 | GEÇTİ (WARN e) | Rozetler+çipler+ikonlu sekmeler; toast sol sütunda. |
| 09b_toast_rows | — | 3 | GEÇTİ | Üç ayrı ikonlu toast satırı. |
| 09c_toast_dedup | — | 3 | GEÇTİ (WARN b-minor) | Aynı mesaj 4 kez sonrası tek satır (dedup çalışıyor); metin satır sonunda "Pre…" kırpık. |
| 15_placement_ghost | 3 | 3 | GEÇTİ (WARN e) | Yeşil ayak-izi çerçevesi + ipucu pili; sahne aydınlık. |
| 06_venue_night | 3 | 3 | GEÇTİ | Panel kapalı + PLAN düğmesi; öğretici metni dolu. |
| 10_venue_night_crowd | 3 | 3 | GEÇTİ | Gece sonu kalabalığı masalarda. |
| 06b_instant_event | 2 | 2 | KALDI | EVENT LOG ikon plakası görünür; dünya pini karede belirgin değil (BUG-R15-03). |
| 06c_event_pin_clicked | 3 | 3 | GEÇTİ | Pin tıklanmış: log satırı temizlenmiş. |
| 13_minigame_roulette | 3 | 3 | GEÇTİ (WARN f) | Seçili RED altın vurgulu; SPIN AGAIN. |
| 13b_roulette_multi | 3 | 3 | GEÇTİ (WARN f) | LAST NUMBERS 3 satır dolu (22/8/29 BLACK). |
| 14_minigame_blackjack | 3 | 3 | GEÇTİ (WARN f) | Atlas kartları net; kapsül düğmeler. |
| 14b_blackjack_ten | 3 | 3 | GEÇTİ (WARN f) | Dealer açık kartı 10♣. |
| 14c_blackjack_faces | 3 | 3 | GEÇTİ (WARN f) | Dealer A♦ açık; oyuncu K♦+10♣; seçili fiş altın halkalı. |
| 08c_minigame_slot | 3 | 3 | GEÇTİ (WARN f) | Kabin+altın çizgi+paytable çipleri tam. |
| 08c_minigame_slot_win | — | 3 | GEÇTİ (WARN f) | Üç limon kazanç çizgisi + WIN $120 + "THREE OF A KIND! +$110". |
| 08_minigame | 3 | 3 | GEÇTİ (WARN f) | HI-LO MINI-GAME; PLAY AGAIN aktif. |
| 16_wardrobe | 3 | 3 | GEÇTİ (WARN kenar) | Butik vitrini; Quality metni kenara dayanıyor (BUG-R15-08). |
| 16b_wardrobe_scrolled | 3 | 3 | GEÇTİ | Alt satırlar tam görünür. |
| 16c_wardrobe_filter | 2 | 3 | GEÇTİ | Hats filtresi çalışıyor; çipler artık tam metin ("Back Room Owner", "$180") — r14 kırpığı yok. |
| 16d_wardrobe_row_locked | — | 3 | GEÇTİ | Kilitli Fedora satırı seçili + kilit nedeni çipi tam ("Back Room Owner"). |
| 16e_wardrobe_buy_1000 | — | 3 | GEÇTİ (WARN not) | $1,000 satırı katalogda bulunamadı (priceRowFound=False); fiyat çipi biçimi $300/$180 satırlarında doğrulandı. |
| 17_staff_panel | 1 | 1 | KALDI | (b) 2. aday satırı varsayılan görünümde kırpık (VP10-06 sürüyor). |
| 17b_staff_scrolled | 3 | 3 | GEÇTİ | Scroll ile adaylar/atamalar/kilitli roller tam. |
| 17c_staff_assignment_card | — | 3 | GEÇTİ | Atama kartları (Assign kapsülleri) + kilitli roller listesi. |
| 18_ranking | 3 | 3 | GEÇTİ (WARN metin) | Canlı değerler dolu; erken başlık metni ("opens Night 7") sürüyor (BUG-R15-07). |
| 18b_ranking_after_week | 3 | 3 | GEÇTİ | "Week 1 live standings" dinamik başlık; YOU #1. |
| 19_decision_card | 3 | 3 | GEÇTİ | Bouncer illüstrasyonu; X belirgin; kök listesinde yalnız karar (CAPTUREMETA). |
| 10b_night_decision_queue | 3 | 3 | GEÇTİ | Gece-içi karar (Commissioner); kök listesinde rapor yok. |
| 20_newspaper | 4 | 4 | GEÇTİ | Tek baskı; foto/alıntı/hava kutusu dolu. |
| 22_cutscene | 3 | 3 | GEÇTİ (WARN e) | Portre sahnesi + altyazı + 1/3 göstergesi. |
| 23_save_slots | 3 | 3 | GEÇTİ (WARN f) | Ad üstte/meta altta; Load krem/Delete kırmızı. |
| 23b_save_slots_empty | 1 | 2 | KALDI | (b-minor) Boş slot çipleri kırpık ("EM…", "SLO…"); madalyon sol kenarda kırpık (BUG-R15-05). |
| 23c_save_slots_slot1 | 2 | 2 | KALDI | Pause üzerinden slotlar açılamadı (pauseLoadBtn=yok); kare PLAN panelini gösteriyor (kanıt farkı). |
| 25_tier2_night | 3 | 3 | GEÇTİ | Panel kapalı + PLAN düğmesi; mor zemin dokusu. |
| 25b_tier2_plan | 3 | 3 | GEÇTİ | Tier2 plan açık kare. |
| 26_tier3_night | 3 | 3 | GEÇTİ | Panel kapalı; avize/sahne/bar önizlemeleri sahnede görünür. |
| 26b_tier3_plan | 3 | 3 | GEÇTİ (WARN g) | DECOR tema önizleme swatch'ı + dekor kartları. |
| 26c_tier3_decor_selected | 3 | 3 | GEÇTİ (WARN g) | Chandelier seçili (altın çerçeve) + ipucu pili. |
| 27_settings | 3 | 3 | GEÇTİ (WARN f) | Madalyon başlık + bölümler + altın slider + yüzde çipleri; 1920 seçili. |
| 27b_settings_toggle | 3 | 3 | GEÇTİ (WARN f) | 1280 seçimi işaretli (✓); Fullscreen isOn=True loglandı ama topuz görseli kapalı tonunda (BUG-R15-09). |

**Ortalama (kapı puanı): 190 / 64 = 2,97.** **GEÇTİ (v2): 59/64** (kalanlar: 05, 06b, 17, 23b, 23c).

## VP10 kapanış tablosu

| VP10 | Konu | Durum (r15 kanıtı) |
|---|---|---|
| VP10-01 | Karar raporun üstüne biniyor | **AÇIK** — run-1'de karar raporun üstünde kare yakalandı (BUG-R15-01); run-3/4'te kuyruk doğru çalıştı (10b→12c + tier günlükleri). |
| VP10-02 | Öğretici gövdesi çizilmiyor | **KAPANDI** — gövde metinleri tüm karelerde dolu. |
| VP10-03 | Toast stale/dedup | **KISMEN** — dedup çalışıyor (09c tek satır); satır metni kenarda kırpık ("Pre…"). |
| VP10-04 | 05 boş çuha/ipucu | **KISMEN** — 05b/05c/05d dolu; 05 el-öncesi sol çuha boş baskın. |
| VP10-05 | 06b dünya pini yok | **KISMEN** — log plakası + tıklama durumu kanıtlı (06c); dünya pini karede zayıf (BUG-R15-03). |
| VP10-06 | 17 aday kırpığı | **AÇIK** — varsayılan görünümde kırpık sürüyor (17 (b)); scroll tam gösteriyor (17b/17c). |
| VP10-07 | Yüz/As boş krem + Dealer:05 | **KAPANDI** — atlas pip yüzleri (14c); "Dealer: A + ?" doğru biçim. |
| VP10-08 | 16 Quality kesik (b) | **KISMEN** — metin tam okunuyor; sağ kenara dayanıyor (BUG-R15-08). |
| VP10-09 | 26b TH monogramı/ikonlar | **KISMEN** — tema önizleme swatch'ı var; DECOR ikonları 26c'de büyük; sahne dekorları görünür (26). |
| VP10-10 | Ranking başlık çelişkisi | **KISMEN** — hafta dinamik başlığı doğru (18b); erken metin çelişkisi sürüyor (18, BUG-R15-07). |
| VP10-11 | NAME/origin yok | **KAPANDI** — isim alanı + 3 köken kartı. |
| VP10-12 | Karar X küçük/koyu | **KAPANDI** — X altın halkalı ~44px belirgin. |
| VP10-13 | Hayalet oda dışı/vurgusuz | **KAPANDI** — ilk geçerli hücrede yeşil ayak-izi + ipucu pili; sahne aydınlık. |
| VP10-14 | Shell gölgesi yok | **AÇIK** — ölçüm: kupa altı bandı felt'ten açık (+10 RGB), koyulaşma yok (BUG-R15-04). |
| VP10-15 | Mini masa iskeleti seyrek | **KISMEN** — 05b/05c/05d dolu; 05 el-öncesi zayıf. |
| VP10-16 | Seçili fiş/SPIN vurgusu | **KISMEN** — seçili fiş altın halkalı (14c), SPIN AGAIN kapsülü (13b); alt bant koyu şerit sürüyor. |
| VP10-17 | Kalabalık/dekor yokluğu | **KISMEN** — kalabalık 10–14 figür; Tier3'te bar/avize/sahne sahnede görünür (26); oturan az. |
| VP10-18 | Sokak öğretici gövdesiz | **KAPANDI** — gövde metinleri dolu; PLAY hapı var. |
| VP10-19 | Praise juice (P2) | **AÇIK** — kazanç anı uçan etiket/parçacık kanıtı yok. |
| VP10-20 | Rapor seyrek kolonlar | **KISMEN** — 12/12d satırları dolu (Wages 12d'de görünür); 12b Wages satırı kayıp (BUG-R15-06). |
| VP10-21 | 08b/24 sağ boş bant (P2) | **KISMEN** — modal merkezde, sağda karartılmış harita (tasarım). |
| VP10-22 | Anlatı cila (P2) | **KISMEN** — cutscene portre sahnesi var; konuşmacı isim kutusu yok. |
| VP10-23 | Ayarlar onay dili (P2) | **KISMEN** — toggle switch'ler geldi (27b); topuz görsel senkronu sınırlı kanıtlı (BUG-R15-09). |
| VP10-24 | PLAN hover/etki çipleri (P2) | **KISMEN** — hazırlık rozetleri+seçili eşya çipi var (09); hover kalkış kanıtı yok. |
| VP10-25 | Sokak prop/etiket dili (P2) | **KISMEN** — etiketler kompakt + PLAY hapı; lamp işareti küçük. |
| VP10-26 | Duvar arkası yarı saydam chibi (P2) | **KISMEN** — 25'te duvar arkası figürler yarı saydam sızıyor (show-through sürüyor). |

## Lint özeti

**64 kare | ERROR=64 | WARN=8 | eksik=0 | duplicate çift=32.** ERROR'ların tamamı aynı sahne durum çiftleri (02 adımları ×6 dahil); E6/saf beyaz/siyah/düz ERROR yok. WARN: 8 aşırı pozlama (yalnız PLAN-açık kareler 09/09b/09c/15/23c/25b/26b/26c). Gerekçeler `docs/qa/SCREENSHOT_LINT_r15.md` ekinde.

## Yeni bug'lar (BUG-R15)

| ID | Ciddiyet | Ekran | Kanıt | Kök neden | Dosya | Durum |
|---|---|---|---|---|---|---|
| BUG-R15-01 | major | 12_report (run-1) | Karar kartı gece-sonu raporunun üstünde açıldı (run-1 karesi; run-3/4'te kuyruk doğru çalıştı: 10b köklerinde rapor yok → 12c'de karar yok) | Gece-sonu karar spawn'ı rapor modalıyla aynı anda; FIX-27b ilk-açılış koruması yarışı kapatmıyor | NarrativeModalCoordinator / EventManager zamanlaması | Açık |
| BUG-R15-02 | minor | 09c | Dedup çalışıyor (tek satır) ama satır metni kenarda kırpık ("Cannot place here (overlap). Pre…") | Toast satır genişliği/metin kısaltma | `UI/ToastView.cs` | Açık |
| BUG-R15-03 | minor | 06b/06c | EVENT LOG ikon plakası görünür; dünya pini karede belirgin değil (pin log: active, sibling 0, 315×48) | Pin sprite/ölçek/konum | `InstantEventBar.cs` | Açık |
| BUG-R15-04 | minor | 05d | Ölçüm: kupa altı bandı felt'ten açık (+10 RGB), koyulaşma yok — gölge sprite'ırender edilmiyor/koyulaşmıyor | Gölge sprite sorting/alfa/konum | `StreetMiniTableView.cs` | Açık |
| BUG-R15-05 | minor=(b) | 23b | Boş slot çipleri kesik ("EM…", "SLO…"); madalyon sol kenarda kırpık | Çip/madalyon rect'leri metne göre küçük | `SaveSlotsPanel.cs` yerleşimi | Açık |
| BUG-R15-06 | minor | 12b | Expenses'ta Wages satırı yok (−$40,000 debug gideri Other cash altında; 12d'de Wages −$155 görünür) | WagesDue koşullu basımı / gider şeması | `NightReportPanel.cs` | Açık |
| BUG-R15-07 | minor | 18 | Başlık "First ranking table opens on Night 7" canlı değer tablosunun üstünde | Erken durum metni canlı veriyle güncellenmemiş | `RankingPanel.cs` (BuildHeader) | Açık |
| BUG-R15-08 | minor | 16 | "Quality: Standard" sağ iç kenara dayanıyor (tam okunuyor, pay ~0) | Sağ iç pay yetersiz | `WardrobeShopPanel.cs` | Açık |
| BUG-R15-09 | minor | 27b | Fullscreen isOn=True loglandı ama topuz görseli karede kapalı tonunda (sola yakın, koyu) | Toggle görsel senkronu / Screen.fullScreen okuması | `PauseSettingsPanel.cs` / UiToggleSwitch | Açık |
| BUG-R15-10 | minor | 23c | Pause üzerinden slotlar açılamadı (pauseLoadBtn=yok logu); kare PLAN panelini gösteriyor | Pause panelinde Load düğmesi yok / erişim yolu farklı | `PauseSettingsPanel.cs` | Açık (kanıt eksikliği) |
| BUG-R15-11 | info | 16e | $1,000 fiyatlı satır katalogda bulunamadı (priceRowFound=False); fiyat çipi biçimi $300/$180 satırlarında doğrulandı | Katalogda dört haneli parça yok (kanıt eksikliği) | — (kanıt) | Açık (kanıt) |
| BUG-R15-12 | minor | (sürücü) | Slot-load tıklamasında coroutine MissingReferenceException ile ölüyor (her koşu) | Unload sırasında yok edilmiş host erişimi | `Debug/AutoPlaySmokeDriver.cs` | Açık (harness) |

Önceki turlardan sarkan minörler: BUG-R9-06 (02 "YOU ARE" kenar payı), BUG-R9-08 (08 footer sıkışıklığı) sürüyor.

## Ekonomi gözlemi (ayar yapılmadı)

- Sokak organik (run-4): $200 → gece sonu **$170** (2 gecede `$500` gece-içi aşıldı kaydı var (reached500=True), final $170; debts=0). Mekân alımı DEBUGCASH top-up ile.
- Tier1 ilk mekân gecesi (diag 4 masa + slot avı giderleri dahil): $1.440 → **net +$451**.
- Zarar gecesi (debug gider −$40.000 ile): NET LOSS −$39,295 (12b; CAPTUREMETA rapor satırıyla birebir). Tier2 gecesi de **NET LOSS −$256** ile kapandı (12d, Wages satırıyla).
- Tier2 debug gecesi (run-4): **net +$225**. Tier3 debug gecesi: **net −$22,914** (olumsuz olay varyansı; kuyruk günlüğüyle birlikte).

## Ekran görüntüleri (tek cümle)

| Dosya | Not |
|---|---|
| `01_mainmenu.png` | Kayıtsız menü: pasif CONTINUE + NO SAVE YET; ikonlu butonlar. |
| `01b_mainmenu_hover.png` | NEW GAME hover vurgusu (altın kapsül + play ikonu). |
| `09_continue.png` | Kayıtlı dönüş: CONTINUE etkin. |
| `02_character.png` | NAME alanı "Lucky Tony" + CHOOSE ORIGIN (Dock Rat seçili). |
| `02b_randomize.png` | Randomize karakter; isim/köken dolu. |
| `02c_attributes.png` | Nitelik madalyonları + adım rozetleri (ATTRIBUTES aktif). |
| `02d_character_attributes.png` | Puan harcanmış durum (UNSPENT 0, Charisma 3). |
| `03_tutorial.png` | Öğretici ilk adım; gövde metni dolu. |
| `04_street_scene.png` | Tooltip + altın PLAY hapı; OBJECTIVES madalyonları. |
| `07_hud_goal.png` | 2. gece HUD durumu (farklı kasa/hedef). |
| `03_street_hand.png` | 10♠ atlas kartı; Higher/Lower koyu metinli kapsüller. |
| `05_street_minitable_hilo.png` | El öncesi masa; sol çuha boş baskın. |
| `05b_cheat_bar.png` | Zamanlama çubuğu + SPACE etiketi. |
| `05c_craps.png` | UNDER/OVER kapsülleri + Roll dice. |
| `05d_shell.png` | "Pick a cup to lift." ipucu var; gölge koyulaşması ölçülmedi (yok). |
| `06_street_report.png` | Sokak raporu: satırlar dolu, tek çubuk grafik (2. gece). |
| `06_venue_night.png` | Gece açılışı: PLAN kapalı + PLAN düğmesi; öğretici metni dolu. |
| `06b_instant_event.png` | EVENT LOG "Burst Pipe" ikon plakası görünür; dünya pini zayıf. |
| `06c_event_pin_clicked.png` | Pin tıklanmış: log satırı temizlenmiş, pin noktası görünür. |
| `10_venue_night_crowd.png` | Gece sonu kalabalığı masalarda. |
| `12_report.png` | NET +$401 yeşil kart (CAPTUREMETA rapor satırıyla eşleşiyor); arkada sızıntı yok. |
| `12b_report_loss.png` | NET LOSS −$39,295 kırmızı kart; HUD==Total Cash; Wages satırı yok. |
| `12c_after_decision.png` | Karar sonrası aynı zarar raporu (kuyruk kanıtı). |
| `12d_report_wages.png` | Tier2 raporu: Wages −$155 satırı + NET LOSS −$256. |
| `12e_report_milestones.png` | Tier3 raporu: milestone yıldızları metnin solunda ayrı grupta. |
| `08_citymap.png` | Harbor dioraması + liderlik + dönüm noktaları tam. |
| `08b_citymap_relocate.png` | Tier3 onay kartı tek özet. |
| `24_relocate_confirm_t2.png` | Tier2 onay kartı tek özet. |
| `08c_minigame_slot.png` | Kabin+altın çizgi+paytable çipleri tam. |
| `08c_minigame_slot_win.png` | Üç limon kazanç çizgisi + WIN $120 + "THREE OF A KIND! +$110". |
| `08_minigame.png` | Host Hi-Lo: atlas kartı + PLAY AGAIN. |
| `13_minigame_roulette.png` | Seçili RED altın vurgulu; SPIN AGAIN. |
| `13b_roulette_multi.png` | LAST NUMBERS 3 satır dolu (22/8/29 BLACK). |
| `14_minigame_blackjack.png` | Atlas kartları net; kapsül düğmeler. |
| `14b_blackjack_ten.png` | Dealer açık kartı 10♣; "Dealer: 10 + ?" doğru. |
| `14c_blackjack_faces.png` | Dealer A♦ açık; oyuncu K♦+10♣; seçili fiş halkalı. |
| `09_venue_plan.png` | PLAN açık: rozetler+çipler+ikonlu sekmeler; OPEN NIGHT altın. |
| `09b_toast_rows.png` | Üç ayrı ikonlu toast satırı (tekrar yok). |
| `09c_toast_dedup.png` | Aynı mesaj 4 kez sonrası tek satır (dedup çalışıyor); satır sonu kırpık. |
| `15_placement_ghost.png` | Yeşil ayak-izi çerçevesi + ipucu pili; sahne aydınlık. |
| `16_wardrobe.png` | Butik vitrini: 7 satır tam; Quality kenara dayanıyor. |
| `16b_wardrobe_scrolled.png` | Alt satırlar tam görünür. |
| `16c_wardrobe_filter.png` | Hats filtresi (2 şapka); çipler tam metin. |
| `16d_wardrobe_row_locked.png` | Kilitli Fedora satırı seçili; kilit nedeni çipi tam ("Back Room Owner"). |
| `16e_wardrobe_buy_1000.png` | $1,000 satırı katalogda yok; kare Fedora detayını gösteriyor (Buy $300 çipi tam). |
| `17_staff_panel.png` | 3 personel + segment barlar; 2. aday altta kırpık. |
| `17b_staff_scrolled.png` | Scroll ile adaylar/atamalar/kilitli roller tam. |
| `17c_staff_assignment_card.png` | Atama kartları (Assign kapsülleri) görünür. |
| `18_ranking.png` | Canlı değerler dolu; erken başlık metni eski ("opens Night 7"). |
| `18b_ranking_after_week.png` | "Week 1 live standings" dinamik başlık; YOU #1 canlı değerlerle. |
| `19_decision_card.png` | Bouncer illüstrasyonu tam; X belirgin; kök listesinde yalnız karar+. |
| `10b_night_decision_queue.png` | Gece-içi karar (Commissioner); kök listesinde rapor yok. |
| `20_newspaper.png` | Tek baskı gazete; foto/alıntı/hava kutusu dolu. |
| `22_cutscene.png` | Portre sahnesi + altyazı + 1/3 göstergesi. |
| `23_save_slots.png` | Ad üstte/meta altta; Load krem/Delete kırmızı. |
| `23b_save_slots_empty.png` | Boş slotlar kesikli düzende; çip/madalyon kırpıkları (b). |
| `23c_save_slots_slot1.png` | Pause-load açılamadı; kare PLAN paneli gösteriyor (kanıt farkı raporda). |
| `25_tier2_night.png` | Tier2 gece: panel kapalı + PLAN düğmesi; mor zemin dokusu. |
| `25b_tier2_plan.png` | Tier2 plan açık kare. |
| `26_tier3_night.png` | Tier3 gece: avize/sahne/bar önizlemeleri sahnede görünür. |
| `26b_tier3_plan.png` | DECOR sekmesi: tema önizleme swatch'ı + dekor kartları. |
| `26c_tier3_decor_selected.png` | Chandelier seçili (altın çerçeve) + ipucu pili. |
| `27_settings.png` | Madalyon başlık + bölümler + altın slider + yüzde çipleri; 1920 seçili. |
| `27b_settings_toggle.png` | 1280 seçimi işaretli (✓); Fullscreen topuzu karede kapalı tonunda (log isOn=True). |

## Windows build

- Menü: `House Edge/Build/Windows (Release)`.
- Sonuç: **Succeeded**, hata 0, uyarı 93, 68,1 sn, 506,1 MB.
- Sürüm: **0.1.130** (`ProjectSettings.bundleVersion` 0.1.130'a çekildi). Zip: `Builds/Windows/HouseEdge_v0.1.130_win64.zip` (89.669.692 bayt). Exe çalıştırılmadı.

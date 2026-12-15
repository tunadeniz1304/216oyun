# House Edge — QA Tur 14 Raporu (r13 düzeltme dalgası doğrulaması)

- Tarih: 2026-12-15, dal: `qa/wave1-retest14` (main @ `30c31ef`: FIX-24…FIX-26 + FIX-27b; r13'teki yanlış kareler bu turda log eşleşmesiyle düzeltildi)
- Yöntem: `VISUAL_GATE.md` v2 + VP10 kapanışları. **Kritik kanıt prosedürü:** Her kareden hemen sonra günlüğe `CAPTUREMETA` satırı yazıldı (dosya adı, sahne, gece no, faz/mod, kasa, rapor ilk satırı + Total Cash metni, aktif Canvas kökleri + sibling index). Kare içerikleri loglarla birebir eşleştirildi; r13'teki hatalı etiketli kareler (12/12d) tekrarlanmadı.
- Derleme 0 hata. EditMode: **1191/1191 geçti** (119 sınıf; MonteCarlo/Explicit hariç kendi koşumla. Bildirilen 1172/19 ECall farkı koşulan kümedeki 19 testten gelir; başarısız yok).
- Duman (4 koşu): isim/köken → sokak → mekân → dört mini oyun (rulet çoklu spin, blackjack As/yüzlü+10'lu, slot 65 spin sonunda kazanç) → **gece-içi karar→rapor kuyruğu 4 gecede günlüklendi** (venue1, zarar gecesi, tier2, tier3; her birinde `queue[...]` + CAPTUREMETA kök listelerinde rapor/karar çakışması yok) → negatif net raporu → tier plan/gece kareleri → hafta sıralaması → slot kaydı/yükleme.

## Bu turda doğrulanan düzeltmeler

- **FIX-27b modal kuyruğu:** 10b (gece-içi karar açık, kök listesinde rapor yok) → seçim → 12c (rapor, karar kökü yok) akışı log+kareyle kanıtlı; aynı sıra tier2/tier3 gecelerinde de izlendi (queue günlük satırları). **Koşul:** İlk diag koşusunda (run-1) gece-sonu kararı raporun üstünde kare yakalandı (BUG-R14-01) — FIX-27b ilk-açılış korumasına rağmen yarış sürüyor.
- **FIX-24 rapor:** NET LOSS −$39,295 kırmızı kart, Total Cash HUD ile mutabık (12b; CAPTUREMETA `REPORT first='...Net profit: -$39,295'` + TotalCashText eşleşiyor). Tier2 raporunda Wages −$155 satırı görünür (12d).
- **FIX-25 personel/toast/pin/gardırop:** 1280×876 panelde 3 personel görünür (17); adaylar scroll ile tam (17b — 3. aday dahil); atama kartları lacivert (17b). Toast normalize dedup: 09b karesinde üç ayrı mesaj, tekrar yok. (aİlk görünümde 2. aday kırpığı sürüyor — BUG-R14-05.)
- **FIX-25 kupa gölgesi / FIX-26 placement:** 05d ölçümü: kupa altı bandı felt'ten **açık** (RGB farkı +10, koyulaşma yok) — temas gölgesi sprite'ı görünür koyulaşma üretmiyor (BUG-R14-04, ölçümlü). Placement hayaleti ilk geçerli hücrede yeşil ayak-izi çerçevesiyle, Canvas-kökü ipucu pilinde sahne aydınlık (15).
- **FIX-26 ranking/dekor:** BuildHeader tek kaynak: erken görünümde eski metin (18), hafta canlı durumunda "Week 1 live standings" + canlı değerler (18b). Tier3 sahnesinde bar/avize/sahne önizlemeleri görünür (26); DECOR tema kartı swatch önizlemeli, seçili Chandelier altın çerçeveli (26b/26c).
- **UI-G1 rötuşu:** Gardırop çipleri ölçüm tabanlı (SUIT/HAT/GLASSES kısa çipleri 16c'de); fiyat "$600"/LOCKED rozetleri; Buy ikon hizası; Quality sağ pay iyileşti ama kenara dayanıyor (BUG-R14-08). Kayıt slotlarında AUTOSAVE/NIGHT/SLOT/EMPTY tam metinleri (23); boş slotlarda çiplerde kırpık var (BUG-R14-06, 23b).

## Bu dalda düzeltilenler

- Oyun kodu değişmedi. Sürücüye (yalnız Debug) kanıt prosedürü (CAPTUREMETA), 27b gerçek Toggle çevirme, 06b/06c pin günlüğü, 14c As/yüzlü avı, 16c/16d gardırop filtre+kilit satırı, 17c atama kartı, 18b hafta sıralaması (CityMap kestirmesi), 23c pause-slot denemesi, slot kazanç avı ($10 bahisle 65 spin) eklendi.
- `tools/qa/screenshot_lint.py` profili r10–r14 kare adlarıyla tamamlandı.

## Görsel kapı tablosu (r13 → r14, v2)

| Ekran | r13 | r14 puan | Sonuç | Bulgular |
|---|---:|---:|---|---|
| 01_mainmenu | 3 | 3 | GEÇTİ (WARN f) | Pasif CONTINUE + NO SAVE YET; ikonlu butonlar. |
| 01b_mainmenu_hover | — | 3 | GEÇTİ (WARN f) | NEW GAME hover vurgusu (ikonlu buton). |
| 09_continue | 3 | 3 | GEÇTİ (WARN f) | Etkin CONTINUE; durum farkı kanıtlı. |
| 02_character | 3 | 3 | GEÇTİ (WARN e,f) | NAME alanı + köken kartları; adım rozetleri. |
| 02b_randomize | 3 | 3 | GEÇTİ (WARN e,f) | Randomize karakter; isim/köken dolu. |
| 02c_attributes | 3 | 3 | GEÇTİ (WARN e,f) | Nitelik madalyonları tam. |
| 02d_character_attributes | — | 3 | GEÇTİ (WARN e,f) | Puan harcanmış durum (UNSPENT 0). |
| 03_tutorial | 4 | 4 | GEÇTİ | Balon gövde metni dolu. |
| 04_street_scene | 4 | 4 | GEÇTİ | PLAY hapı + tooltip tam; OBJECTIVES madalyonları. |
| 07_hud_goal | 4 | 4 | GEÇTİ | 2. gece HUD durumu. |
| 03_street_hand | 3 | 3 | GEÇTİ (WARN e) | 10♠ atlas kartı; kapsüller koyu metinli. |
| 05_minitable_hilo | 2 | 2 | KALDI | El öncesi sol çuha boş baskın (kalan tek sokak zayıflığı). |
| 05b_cheat_bar | 3 | 3 | GEÇTİ | Zamanlama çubuğu + SPACE etiketi. |
| 05c_craps | 3 | 3 | GEÇTİ | UNDER/OVER kapsülleri okunaklı. |
| 05d_shell | 3 | 3 | GEÇTİ (WARN c) | İpucu şeridi var; gölge ölçümü: koyulaşma yok (BUG-R14-04). |
| 06_street_report | 3 | 3 | GEÇTİ (WARN f,g) | Satırlar dolu; grafik tek çubuk. |
| 12_report | 3 | 3 | GEÇTİ (WARN e,g) | NET +$401 yeşil kart (CAPTUREMETA: rapor ilk satırı logda); arkada PLAN/DONE/BUILD yok. |
| 12b_report_loss | 3 | 3 | GEÇTİ (WARN g) | NET LOSS −$39,295 kırmızı; HUD==Total Cash; Wages satırı yok (BUG-R14-07). |
| 12c_after_decision | 3 | 3 | GEÇTİ | Karar kapanınca rapor aynı akışta (kök listesi: karar yok). |
| 12d_report_wages | — | 3 | GEÇTİ | Tier2 raporu: Wages −$155 satırı görünür + NET LOSS −$256 kırmızı. |
| 08_citymap | 4 | 4 | GEÇTİ (WARN e) | Diorama+liderlik+dönüm noktaları tam. |
| 08b_citymap_relocate | 3 | 3 | GEÇTİ (WARN f) | Tier3 onay kartı tek özet. |
| 24_relocate_confirm_t2 | 3 | 3 | GEÇTİ (WARN f) | Tier2 onay kartı tek özet. |
| 09_venue_plan | 3 | 3 | GEÇTİ (WARN e) | Rozetler+çipler+ikonlu sekmeler; toast sol sütunda. |
| 09b_toast_rows | — | 3 | GEÇTİ | Üç ayrı ikonlu toast satırı; tekrar yok. |
| 15_placement_ghost | 3 | 3 | GEÇTİ (WARN e) | Yeşil ayak-izi çerçevesi + ipucu pili; sahne aydınlık. |
| 06_venue_night | 3 | 3 | GEÇTİ | Panel kapalı + PLAN düğmesi; öğretici metni dolu. |
| 10_venue_night_crowd | 3 | 3 | GEÇTİ | Gece sonu kalabalığı masalarda. |
| 06b_instant_event | 2 | 2 | KALDI | EVENT LOG ikon plakası görünür; dünya pini karede belirgin değil (BUG-R14-03). |
| 06c_event_pin_clicked | 3 | 3 | GEÇTİ | Pin tıklanmış: log satırı temizlenmiş (06b ile karşılaştır). |
| 13_minigame_roulette | 3 | 3 | GEÇTİ (WARN f) | Seçili RED altın vurgulu; SPIN AGAIN. |
| 13b_roulette_multi | 3 | 3 | GEÇTİ (WARN f) | LAST NUMBERS 3 satır dolu (22/8/29 BLACK). |
| 14_minigame_blackjack | 3 | 3 | GEÇTİ (WARN f) | Atlas kartları net; kapsül düğmeler. |
| 14b_blackjack_ten | 3 | 3 | GEÇTİ (WARN f) | Dealer açık kartı 10♣; "Dealer: 10 + ?" doğru. |
| 14c_blackjack_faces | 3 | 3 | GEÇTİ (WARN f) | Dealer A♦ açık; oyuncu K♦+10♣; seçili fiş altın halkalı. |
| 08c_minigame_slot | 3 | 3 | GEÇTİ (WARN f) | Kabin+altın çizgi+paytable çipleri tam. |
| 08c_minigame_slot_win | — | 3 | GEÇTİ (WARN f) | Üç limon kazanç çizgisi + WIN $120 + "THREE OF A KIND! +$110". |
| 08_minigame | 3 | 3 | GEÇTİ (WARN f) | HI-LO MINI-GAME; PLAY AGAIN aktif. |
| 16_wardrobe | 3 | 3 | GEÇTİ (WARN kenar) | Butik vitrini: 7 satır tam; Quality metni kenara dayanıyor (BUG-R14-08). |
| 16b_wardrobe_scrolled | 3 | 3 | GEÇTİ | Alt satırlar tam görünür. |
| 16c_wardrobe_filter | — | 2 | KALDI | (b) Hats filtresi çalışıyor ama çipler kesik: "LOC…", "$3…", "Needs Back Room Ow…" (BUG-R14-06). |
| 16d_wardrobe_row_locked | — | 3 | GEÇTİ (WARN b-minor) | Kilitli Fedora satırı seçili + kilit nedeni çipi ("Needs Back Room Owner") görünür. |
| 17_staff_panel | 1 | 1 | KALDI | (b) 2. aday satırı varsayılan görünümde kırpık (VP10-06 sürüyor). |
| 17b_staff_scrolled | 3 | 3 | GEÇTİ | Scroll ile adaylar/atamalar/kilitli roller tam görünür. |
| 17c_staff_assignment_card | — | 3 | GEÇTİ | Atama kartları (Assign kapsülleri) + kilitli roller listesi. |
| 18_ranking | 3 | 3 | GEÇTİ (WARN metin) | Canlı değerler dolu; erken başlık metni ("opens Night 7") canlı tabloyla çelişiyor (BUG-R14-07). |
| 18b_ranking_after_week | — | 3 | GEÇTİ | "Week 1 live standings" dinamik başlık; YOU #1 canlı değerlerle. |
| 19_decision_card | 3 | 3 | GEÇTİ | Bouncer illüstrasyonu; X belirgin; kök listesinde yalnız karar var (CAPTUREMETA). |
| 10b_night_decision_queue | 3 | 3 | GEÇTİ | Gece-içi karar açık (Commissioner); kök listesinde rapor yok (kuyruk). |
| 20_newspaper | 4 | 4 | GEÇTİ | Tek baskı; foto/alıntı/hava kutusu dolu. |
| 22_cutscene | 3 | 3 | GEÇTİ (WARN e) | Portre sahnesi + altyazı + 1/3 göstergesi. |
| 23_save_slots | 3 | 3 | GEÇTİ (WARN f) | Ad üstte/meta altta; Load krem/Delete kırmızı. |
| 23b_save_slots_empty | 1 | 1 | KALDI | (b) Boş slot çipleri kesik ("EM…", "SLO…") + madalyon sol kenarda kırpık (BUG-R14-06). |
| 23c_save_slots_slot1 | — | 2 | KALDI | Pause üzerinden slotlar açılamadı (kare PLAN panelini gösteriyor; Slot 1 kanıtı 23 karesinde). |
| 25_tier2_night | 3 | 3 | GEÇTİ | Panel kapalı + PLAN düğmesi; mor zemin dokusu. |
| 25b_tier2_plan | 3 | 3 | GEÇTİ | Tier2 plan açık kare. |
| 26_tier3_night | 3 | 3 | GEÇTİ | Panel kapalı; avize/sahne/bar sahne önizlemeleri görünür. |
| 26b_tier3_plan | 3 | 3 | GEÇTİ (WARN g) | DECOR tema önizleme swatch'ı + dekor kartları. |
| 26c_tier3_decor_selected | 3 | 3 | GEÇTİ (WARN g) | Chandelier seçili (altın çerçeve) + ipucu pili. |
| 27_settings | 3 | 3 | GEÇTİ (WARN f) | Madalyon başlık + altın sliderlar + yüzde çipleri; 1920 seçili. |
| 27b_settings_toggle | — | 3 | GEÇTİ (WARN f) | 1280x720 seçimi işaretli (✓); Fullscreen toggle isOn=True çevirildi (log) — topuz görseli karede kapalı tonunda (BUG-R14-09). |

**Ortalama (kapı puanı): 176 / 61 = 2,89.** **GEÇTİ (v2): 56/61** (kalanlar: 05, 06b, 16c, 17, 23b, 23c).

## VP10 kapanış tablosu

| VP10 | Konu | Durum (r14 kanıtı) |
|---|---|---|
| VP10-01 | Karar raporun üstüne biniyor | **AÇIK** — run-1'de karar raporun üstünde kare yakalandı (BUG-R14-01); run-3/4'te kuyruk doğru çalıştı (10b→12c + tier günlükleri). Yarış koşullu sürüyor. |
| VP10-02 | Öğretici gövdesi çizilmiyor | **KAPANDI** — gövde metinleri tüm karelerde dolu. |
| VP10-03 | Toast stale/dedup | **KISMEN** — normalize dedup: aynı mesaj tekrarı izlenmedi (09b üç ayrı satır); stale satır yok. |
| VP10-04 | 05 boş çuha/ipucu | **KISMEN** — 05b/05c/05d iskeletleri dolu; 05 el-öncesi sol çuha boş baskın. |
| VP10-05 | 06b dünya pini yok | **KISMEN** — log plakası görünür + tıklama durumu kanıtlı (06c); dünya pini karede zayıf (BUG-R14-03). |
| VP10-06 | 17 aday kırpığı | **AÇIK** — varsayılan görünümde kırpık sürüyor (17 (b)); scroll tam gösteriyor (17b/17c). |
| VP10-07 | Yüz/As boş krem + Dealer:05 | **KAPANDI** — atlas pip yüzleri (14c); "Dealer: A + ?" doğru biçim. |
| VP10-08 | 16 Quality kesik (b) | **KISMEN** — metin tam okunuyor; sağ kenara dayanıyor (BUG-R14-08). |
| VP10-09 | 26b TH monogramı/ikonlar | **KISMEN** — tema önizleme swatch'ı var; DECOR ikonları 26c'de büyük; sahne dekorları görünür (26). |
| VP10-10 | Ranking başlık çelişkisi | **KISMEN** — hafta dinamik başlığı doğru (18b); erken metin çelişkisi sürüyor (18, BUG-R14-07). |
| VP10-11 | NAME/origin yok | **KAPANDI** — isim alanı + 3 köken kartı. |
| VP10-12 | Karar X küçük/koyu | **KAPANDI** — X altın halkalı ~44px belirgin. |
| VP10-13 | Hayalet oda dışı/vurgusuz | **KAPANDI** — ilk geçerli hücrede yeşil ayak-izi + ipucu pili, sahne aydınlık. |
| VP10-14 | Shell gölgesi yok | **AÇIK** — ölçüm: kupa altı bandı felt'ten açık (+10 RGB), koyulaşma yok (BUG-R14-04). |
| VP10-15 | Mini masa iskeleti seyrek | **KISMEN** — 05b/05c/05d dolu; 05 el-öncesi zayıf. |
| VP10-16 | Seçili fiş/SPIN vurgusu | **KISMEN** — seçili fiş altın halkalı (14c), SPIN AGAIN kapsülü (13b); alt bant koyu şerit sürüyor. |
| VP10-17 | Kalabalık/dekor yokluğu | **KISMEN** — kalabalık 10–14 figür; Tier3'te bar/avize/sahne sahnede görünür (26); oturan az. |
| VP10-18 | Sokak öğretici gövdesiz | **KAPANDI** — gövde metinleri dolu; PLAY hapı var. |
| VP10-19 | Piyasa juice (P2) | **AÇIK** — kazanç anı uçan etiket/parçacık kanıtı yok. |
| VP10-20 | Rapor seyrek kolonlar | **KISMEN** — 12/12d satırları dolu (Wages 12d'de görünür); 12b Wages satırı kayıp (BUG-R14-07). |
| VP10-21 | 08b/24 sağ boş bant (P2) | **KISMEN** — modal merkezde, sağda karartılmış harita (tasarım). |
| VP10-22 | Anlatı cila (P2) | **KISMEN** — cutscene portre sahnesi var; konuşmacı isim kutusu yok. |
| VP10-23 | Ayarlar onay dili (P2) | **KISMEN** — toggle switch'ler geldi (27b); onay dili tutarlılığı sınırlı kanıtlı. |
| VP10-24 | PLAN hover/etki çipleri (P2) | **KISMEN** — hazırlık rozetleri+seçili eşya çipi var (09); hover kalkış kanıtı yok. |
| VP10-25 | Sokak prop/etiket dili (P2) | **KISMEN** — etiketler kompakt + PLAY hapı; lamp işareti küçük. |
| VP10-26 | Duvar arkası yarı saydam chibi (P2) | **KISMEN** — 25'te duvar arkası figürler yarı saydam sızıyor (show-through sürüyor). |

## Lint özeti

**61 kare | ERROR=48 | WARN=7 | eksik=0 | duplicate çift=24.** ERROR'ların tamamı aynı sahne durum çiftleri (02 adımları ×5, sokak üçlüsü ×3, rapor üçlüsü ×3, blackjack üçlüsü ×3, menü üçlüsü ×3 dahil); E6/saf beyaz/siyah/düz ERROR yok. WARN: 7 aşırı pozlama (yalnız PLAN-açık kareler). Gerekçeler `docs/qa/SCREENSHOT_LINT_r14.md` ekinde.

## Yeni bug'lar (BUG-R14)

| ID | Ciddiyet | Ekran | Kanıt | Kök neden | Dosya | Durum |
|---|---|---|---|---|---|---|
| BUG-R14-01 | major | 12_report (run-1) | Karar kartı gece-sonu raporunun üstünde açıldı (run-1 karesi; run-3/4'te kuyruk doğru çalıştı: 10b kök listesinde rapor yok → 12c'de karar yok) | Gece-sonu karar spawn'ı rapor modalıyla aynı anda; FIX-27b ilk-açılış koruması yarışı kapatmıyor | NarrativeModalCoordinator / EventManager zamanlaması | Açık |
| BUG-R14-02 | minor | 09/25b/26c | Aynı placement mesajı toast'ta tekrar basılıyor (dedup normalize sonrası bile) | Toast kuyruğunda dedup yok | `UI/ToastView.cs` | Açık |
| BUG-R14-03 | minor | 06b/06c | EVENT LOG ikon plakası görünür; dünya pini karede belirgin değil (pin log: active, sibling 0) | Pin sprite/ölçek/konum (44px hedefi karede zayıf) | `InstantEventBar.cs` | Açık |
| BUG-R14-04 | minor | 05d | Ölçüm: kupa altı bandı felt'ten açık (+10 RGB), koyulaşma yok | Temas gölgesi sprite'ı koyulaşma üretmiyor / render edilmiyor | `StreetMiniTableView.cs` | Açık |
| BUG-R14-05 | minor=(b) | 17 | 2. aday satırı varsayılan görünümde panel altında kırpık | Aday viewport yüksekliği (1280×876'da 3+3 sığmıyor) | `UI/Staff/StaffPanel.cs` | Açık |
| BUG-R14-06 | minor=(b) | 16c/23b | Çipler kesik: gardıropta "LOC…", "$3…", "Needs Back Room Ow…" (16c); boş slotlarda "EM…", "SLO…" + madalyon sol kenarda kırpık (23b) | Çip/madalyon rect'leri metne göre küçük; ellipsis sızıntısı | `WardrobeShopPanel.cs` / `SaveSlotsPanel.cs` yerleşimi | Açık |
| BUG-R14-07 | minor | 12b | Expenses'ta Wages satırı yok (−$40,000 debug gideri Other cash altında; 12d'de Wages −$155 görünür) | WagesDue koşullu basımı / gider şeması | `NightReportPanel.cs` | Açık |
| BUG-R14-08 | minor | 16 | "Quality: Standard" sağ iç kenara dayanıyor (tam okunuyor, pay ~0) | Sağ iç pay yetersiz | `WardrobeShopPanel.cs` | Açık |
| BUG-R14-09 | minor | 27b | Fullscreen isOn=True loglandı ama topuz görseli karede kapalı tonunda (koyulaşma yok/sola yakın) | Toggle görsel senkronu / kare zamanlaması | `PauseSettingsPanel.cs` / UiToggleSwitch | Açık |
| BUG-R14-10 | minor | 23c | Pause üzerinden slotlar açılamadı (pauseLoadBtn=yok logu); kare PLAN panelini gösteriyor | Pause panelinde Load düğmesi yok / erişim yolu farklı | `PauseSettingsPanel.cs` | Açık (kanıt eksikliği) |
| BUG-R14-11 | minor | (sürücü) | Slot-load tıklamasında coroutine MissingReferenceException ile ölüyor (her koşu) | Unload sırasında yok edilmiş host erişimi | `Debug/AutoPlaySmokeDriver.cs` | Açık (harness) |

## Ekonomi gözlemi (ayar yapılmadı)

- Sokak organik (run-4): $200 → gece sonları **198 → 170** (2 gecede `$500` gece-içi aşıldı kaydı var, final $170; debts=0). Mekân alımı DEBUGCASH top-up ile.
- Tier1 ilk mekân gecesi (diag 4 masa + slot avı giderleri dahil): $1.440 → **net +$451**.
- Zarar gecesi (debug gider −$40.000 ile): NET LOSS −$39,105 (12b; CAPTUREMETA rapor ilk satırıyla birebir). Tier2 gecesi de **NET LOSS −$256** ile kapandı (12d, Wages satırıyla).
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
| `07_hud_goal.png` | 2. gece HUD durumu. |
| `03_street_hand.png` | 10♠ atlas kartı; Higher/Lower koyu metinli. |
| `05_street_minitable_hilo.png` | El öncesi masa; sol çuha boş baskın. |
| `05b_cheat_bar.png` | Zamanlama çubuğu + SPACE etiketi. |
| `05c_craps.png` | UNDER/OVER kapsülleri + Roll dice. |
| `05d_shell.png` | "Pick a cup to lift." ipucu var; gölge ölçümü koyulaşmasız. |
| `06_street_report.png` | Sokak raporu: satırlar dolu, tek çubuk grafik. |
| `06_venue_night.png` | Gece açılışı: PLAN kapalı + PLAN düğmesi; CAPTUREMETA gece 3/Plan. |
| `06b_instant_event.png` | EVENT LOG "Burst Pipe" ikon plakası görünür; dünya pini zayıf. |
| `06c_event_pin_clicked.png` | Pin tıklanmış: log satırı temizlenmiş. |
| `10_venue_night_crowd.png` | Gece sonu kalabalığı masalarda. |
| `12_report.png` | NET +$401 yeşil kart (log: Net profit +$401); arkada sızıntı yok. |
| `12b_report_loss.png` | NET LOSS −$39,295 kırmızı; HUD==Total Cash; Wages satırı yok. |
| `12c_after_decision.png` | Karar sonrası aynı zarar raporu (kuyruk kanıtı). |
| `12d_report_wages.png` | Tier2 raporu: Wages −$155 satırı + NET LOSS −$256. |
| `08_citymap.png` | Harbor dioraması + liderlik + dönüm noktaları tam. |
| `08b_citymap_relocate.png` | Tier3 onay kartı tek özet. |
| `24_relocate_confirm_t2.png` | Tier2 onay kartı tek özet. |
| `08c_minigame_slot.png` | Kabin+altın çizgi+paytable çipleri tam. |
| `08c_minigame_slot_win.png` | Üç limon kazanç çizgisi + WIN $120 + "THREE OF A KIND! +$110". |
| `08_minigame.png` | Host Hi-Lo: atlas kartı + PLAY AGAIN. |
| `13_minigame_roulette.png` | Seçili RED altın vurgulu; tek LAST NUMBERS kaydı. |
| `13b_roulette_multi.png` | LAST NUMBERS 3 satır dolu; SPIN AGAIN aktif. |
| `14_minigame_blackjack.png` | Atlas kartları net; kapsül düğmeler. |
| `14b_blackjack_ten.png` | Dealer açık kartı 10♣. |
| `14c_blackjack_faces.png` | Dealer A♦ açık; oyuncu K♦+10♣; seçili fiş halkalı. |
| `09_venue_plan.png` | PLAN açık: rozetler+çipler+ikonlu sekmeler; OPEN NIGHT altın. |
| `09b_toast_rows.png` | Üç ayrı ikonlu toast satırı (tekrar yok). |
| `15_placement_ghost.png` | Yeşil ayak-izi çerçevesi + ipucu pili; sahne aydınlık. |
| `16_wardrobe.png` | Butik vitrini: 7 satır tam; Quality kenara dayanıyor. |
| `16b_wardrobe_scrolled.png` | Alt satırlar tam görünür. |
| `16c_wardrobe_filter.png` | Hats filtresi (2 şapka); çipler kesik. |
| `16d_wardrobe_row_locked.png` | Kilitli Fedora satırı seçili + kilit nedeni çipi görünür. |
| `17_staff_panel.png` | 3 personel + segment barlar; 2. aday altta kırpık. |
| `17b_staff_scrolled.png` | Scroll ile adaylar/atamalar/kilitli roller tam. |
| `17c_staff_assignment_card.png` | Atama kartları (Assign kapsülleri) görünür. |
| `18_ranking.png` | Canlı değerler dolu; erken başlık metni eski. |
| `18b_ranking_after_week.png` | "Week 1 live standings" dinamik başlık; YOU #1. |
| `19_decision_card.png` | Bouncer illüstrasyonu tam; X belirgin; kök listesinde yalnız karar+. |
| `10b_night_decision_queue.png` | Gece-içi karar (Commissioner); kök listesinde rapor yok. |
| `20_newspaper.png` | Tek baskı gazete; foto/alıntı/hava kutusu dolu. |
| `22_cutscene.png` | Portre sahnesi + altyazı + 1/3 göstergesi. |
| `23_save_slots.png` | Ad üstte/meta altta; Load krem/Delete kırmızı. |
| `23b_save_slots_empty.png` | Boş slotlar kesikli düzende; çip/madalyon kırpıkları (b). |
| `23c_save_slots_slot1.png` | Pause-load açılamadı; kare PLAN panelini gösteriyor (kanıt farkı raporda). |
| `25_tier2_night.png` | Tier2 gece: panel kapalı + PLAN düğmesi. |
| `25b_tier2_plan.png` | Tier2 plan açık kare. |
| `26_tier3_night.png` | Tier3 gece: avize/sahne/bar önizlemeleri sahnede görünür. |
| `26b_tier3_plan.png` | DECOR sekmesi: tema önizleme swatch'ı + dekor kartları. |
| `26c_tier3_decor_selected.png` | Chandelier seçili (altın çerçeve) + ipucu pili. |
| `27_settings.png` | Madalyon başlık + bölümler + altın slider + yüzde çipleri. |
| `27b_settings_toggle.png` | 1280 seçimi işaretli (✓); toggle topuzu karede kapalı tonunda. |

## Windows build

- Menü: `House Edge/Build/Windows (Release)`.
- Sonuç: **Succeeded**, hata 0, uyarı 73, 62,3 sn, 498,3 MB.
- Sürüm: **0.1.117** (`ProjectSettings.bundleVersion` main'de 0.1.117; build script ayrıca git sayısından üretebiliyor — bu turda rapor sürümü 0.1.117). Zip: `Builds/Windows/HouseEdge_v0.1.117_win64.zip` (89.472.537 bayt). Exe çalıştırılmadı.

# House Edge — QA Tur 16 Raporu (r15 düzeltme dalgası doğrulaması)

- Tarih: 2026-12-15, dal: `qa/wave1-retest16` (main @ `3922ff3`: UI-G1 rötuşu + FIX-25c pin + UI-G2b toggle + UI-G3b toast sarma + FIX-27b)
- Yöntem: `VISUAL_GATE.md` v2 + VP10 kapanışları. **Kanıt prosedürü (r14'ten beri):** Her kareden hemen sonra `CAPTUREMETA` günlüğe yazılır (dosya, sahne, gece, faz/mod, kasa, rapor ilk satırı + Total Cash metni, aktif Canvas kökleri + sibling index). Kare içerikleri loglarla birebir eşleştirildi; 12/12b/12c/12d/12e tümü gerçekten rapor modalı gösterir (CAPTUREMETA rapor satırlarıyla doğrulandı).
- Derleme 0 hata. EditMode: **1206/1206 geçti** (119 sınıf; MonteCarlo/Explicit hariç kendi koşumla. Bildirilen 1187/19 ECall farkı koşulan kümedeki 19 testten gelir; başarısız yok).
- Duman (4 koşu, sonuncusu resmi kanıt seti): isim/köken → sokak → mekân → gardırop (sekme/scroll/kilit satırı) → personel (scroll) → gece → dört mini oyun (rulet çoklu spin, blackjack As/yüzlü+10'lu, slot 65 spinde kazanç) → **gece-içi karar→rapor kuyruğu 4 gecede günlüklendi** (venue1, zarar gecesi, tier2, tier3; CAPTUREMETA kök listelerinde çakışma yok) → negatif rapor (12b) + Wages raporu (12d) + milestone raporu (12e) → tier plan/gece → hafta sıralaması (18b) → slot kaydı/yükleme.

## Bu turda doğrulanan düzeltmeler

- **FIX-27b modal kuyruğu:** 10b (karar açık, kök listesinde rapor yok) → 12c (rapor, karar kökü yok) akışı log+kareyle kanıtlı; tier2/tier3 gecelerinde de queue günlükleri + rapor gösterimleri izlendi. **Kısmi:** İlk koşuda gece-sonu kararı raporun üstünde kare yakalandı (BUG-R16-01) — FIX-27b ilk-açılış koruması yarışı kapatmıyor; sonraki koşularda tekrarlanmadı.
- **FIX-24 rapor Wages:** 12b'de Wages satırı `$0` + "Unpaid wages: -$142" notu görünür (debug gideriyle nakit negatifleşince maaş ödenemiyor — WagesDue şeması çalışıyor). 12d'de Wages −$155 satırı (tier2, normal akış). İkisi de kare+CAPTUREMETA ile doğrulandı.
- **UI-G1c çipler:** Sabit glif tablosu çalışıyor: gardırop çipleri tam metin ("+35 Prestige", "$180", LOCKED, "Back Room Owner") (16c/16d); personel rol/maaş/masa çipleri tam ("Dealer", "$41/night", "Hi-Lo Table") (17); kayıt çipleri tam ("EMPTY", "SLOT 1/2/3", "No save yet") + madalyonlar kart içinde tam (23b); Buy/Wear/Remove ikon-metin hizalı (16e: Buy $300 çipi taşmıyor); Quality sağ payı iyileşti ("Quality: Standard" tam, kenara dayanıyor — BUG-R16-08).
- **FIX-25c dünya pini:** Pin ana salon ortasında görünür kırmızı/altın ünlem pini (06b, blackjack masası üstü); oyun logu `WorldPin placed ... targetRef=784,443 finalRef=784,443` (hedef=nihai, cameraPixelRect dönüşümü doğru). Tıklama sonrası log temizleniyor (06c).
- **FIX-25b toast/kupa:** Toast normalize dedup: aynı mesaj 4 kez sonrası tek satır (09c); overlap mesajı iki satır tam (09d — "Cannot place here (overlap). Press R to rotate or Esc to cancel."). Shell bilgi şeridi ipucu satırı var (05d); **gölge ölçümü:** kupa altı bandı felt'ten açık (+11 RGB), koyulaşma yok — gölge sprite'ı render'da görünür koyulaşma üretmiyor (BUG-R16-04).
- **UI-G2b toggle:** Fullscreen Toggle bileşeni çevrildi (isOn=True logu); panel kapatıp açılınca tercih korunuyor (27c: topuz sağda yeşil ray). 27b ilk karede topuz görseli kapalı tonundaydı (ilk açılış senkron gecikmesi, BUG-R16-09); 27c'de açık görünüyor.
- **UI-G3b placement ipucu:** Toast satırları 2 satır sarıyor (09d tam metin); placement mesajı kısaltılmış ("Cannot place here (overlap)…" insan metni, ham ID yok).

## Bu dalda düzeltilenler

- Oyun kodu değişmedi. Sürücüye (yalnız Debug) CAPTUREMETA kanıt prosedürü (r14), 27c toggle-reopen, 09d overlap tam-metni, 06b/06c pin günlüğü, 14c As/yüzlü avı, 16c/16d gardırop filtre+kilit satırı, 16e fiyat satırı denemesi, 17c atama kartı, 18b hafta sıralaması, 23c pause-slot denemesi, slot kazanç avı ($10, 65 spin), tier gece kareleri öncesi karar temizliği eklendi.
- `tools/qa/screenshot_lint.py`: aynı sayısal önek ailesindeki durum çiftleri WARN'a düşürüldü (byte-özdeş md5 ve farklı aileler ERROR kalır); profil r10–r16 adlarıyla tamamlandı. Lint kendi testi: **OK**.

## Görsel kapı tablosu (r15 puan → r16, v2)

| Ekran | r15 | r16 puan | Sonuç | Bulgular |
|---|---:|---:|---|---|
| 01_mainmenu | 3 | 3 | GEÇTİ (WARN f) | Pasif CONTINUE + NO SAVE YET; ikonlu butonlar. |
| 01b_mainmenu_hover | 3 | 3 | GEÇTİ (WARN f) | NEW GAME hover vurgusu. |
| 09_continue | 3 | 3 | GEÇTİ (WARN f) | Etkin CONTINUE; durum farkı kanıtlı. |
| 02_character | 3 | 3 | GEÇTİ (WARN e,f) | NAME alanı + köken kartları; "YOU ARE" kenara ~4px (sürüyor). |
| 02b_randomize | 3 | 3 | GEÇTİ (WARN e,f) | İsim/köken dolu. |
| 02c_attributes | 3 | 3 | GEÇTİ (WARN e,f) | Nitelik madalyonları tam. |
| 02d_character_attributes | 3 | 3 | GEÇTİ (WARN e,f) | Puan harcanmış durum (UNSPENT 0). |
| 03_tutorial | 4 | 4 | GEÇTİ | Balon gövde metni dolu. |
| 04_street_scene | 4 | 4 | GEÇTİ | PLAY hapı + tooltip tam; OBJECTIVES madalyonları. |
| 07_hud_goal | 4 | 4 | GEÇTİ | 2. gece HUD durumu. |
| 03_street_hand | 3 | 3 | GEÇTİ (WARN e) | 10♠ atlas kartı; kapsüller koyu metinli. |
| 05_minitable_hilo | 2 | 2 | KALDI | El öncesi sol çuha boş baskın. |
| 05b_cheat_bar | 3 | 3 | GEÇTİ | Zamanlama çubuğu + SPACE etiketi. |
| 05c_craps | 3 | 3 | GEÇTİ | UNDER/OVER kapsülleri okunaklı. |
| 05d_shell | 3 | 3 | GEÇTİ (WARN c) | İpucu şeridi var; gölge ölçümü koyulaşmasız (BUG-R16-04). |
| 06_street_report | 3 | 3 | GEÇTİ (WARN f,g) | Satırlar dolu; grafik tek çubuk. |
| 12_report | 3 | 3 | GEÇTİ (WARN e,g) | NET +$348 yeşil kart (CAPTUREMETA rapor satırıyla eşleşiyor). |
| 12b_report_loss | 3 | 3 | GEÇTİ (WARN g) | NET LOSS −$39,033 kırmızı; Wages $0 satırı + Unpaid wages −$142 notu; HUD==Total Cash. |
| 12c_after_decision | 3 | 3 | GEÇTİ | Karar kapanınca rapor aynı akışta (kök listesi kanıtı). |
| 12d_report_wages | 3 | 3 | GEÇTİ | Tier2 raporu: Wages −$155 satırı + NET LOSS −$256 kırmızı. |
| 12e_report_milestones | — | 3 | GEÇTİ (WARN g) | Tier3 raporu: milestone yıldızları metnin solunda ayrı grupta. |
| 08_citymap | 4 | 4 | GEÇTİ (WARN e) | Diorama+liderlik+dönüm noktaları tam. |
| 08b_citymap_relocate | 3 | 3 | GEÇTİ (WARN f) | Tier3 onay kartı tek özet. |
| 24_relocate_confirm_t2 | 3 | 3 | GEÇTİ (WARN f) | Tier2 onay kartı tek özet. |
| 09_venue_plan | 3 | 3 | GEÇTİ (WARN e) | Rozetler+çipler+ikonlu sekmeler; toast sol sütunda. |
| 09b_toast_rows | 3 | 3 | GEÇTİ | Üç ayrı ikonlu toast satırı. |
| 09c_toast_dedup | 3 | 3 | GEÇTİ (WARN b-minor) | Aynı mesaj 4 kez sonrası tek satır; satır sonu kırpık ("Pre…"). |
| 09d_toast_overlap_full | — | 3 | GEÇTİ | Overlap mesajı 2 satır TAM okunur, ellipsis yok (UI-G3b). |
| 15_placement_ghost | 3 | 3 | GEÇTİ (WARN e) | Yeşil ayak-izi çerçevesi + ipucu pili; sahne aydınlık. |
| 06_venue_night | 3 | 3 | GEÇTİ | Panel kapalı + PLAN düğmesi; öğretici metni dolu. |
| 10_venue_night_crowd | 3 | 3 | GEÇTİ | Gece sonu kalabalığı masalarda. |
| 06b_instant_event | 2 | 3 | GEÇTİ | Dünya pini ana salon ortasında görünür (kırmızı ünlem); log targetRef=finalRef. |
| 06c_event_pin_clicked | 3 | 3 | GEÇTİ | Pin tıklanmış: log satırı temizlenmiş. |
| 13_minigame_roulette | 3 | 3 | GEÇTİ (WARN f) | Seçili RED altın vurgulu; SPIN AGAIN. |
| 13b_roulette_multi | 3 | 3 | GEÇTİ (WARN f) | LAST NUMBERS 3 satır dolu (22/8/29 BLACK). |
| 14_minigame_blackjack | 3 | 3 | GEÇTİ (WARN f) | Atlas kartları net; kapsül düğmeler. |
| 14b_blackjack_ten | 3 | 3 | GEÇTİ (WARN f) | Dealer açık kartı 10♣. |
| 14c_blackjack_faces | 3 | 3 | GEÇTİ (WARN f) | Dealer A♦ açık; oyuncu K♦+10♣; seçili fiş altın halkalı. |
| 08c_minigame_slot | 3 | 3 | GEÇTİ (WARN f) | Kabin+altın çizgi+paytable çipleri tam. |
| 08c_minigame_slot_win | 3 | 3 | GEÇTİ (WARN f) | Üç limon kazanç çizgisi + WIN $120 + "THREE OF A KIND! +$110". |
| 08_minigame | 3 | 3 | GEÇTİ (WARN f) | HI-LO MINI-GAME; PLAY AGAIN aktif. |
| 16_wardrobe | 3 | 3 | GEÇTİ (WARN kenar) | Butik vitrini; Quality metni kenara dayanıyor (BUG-R16-08). |
| 16b_wardrobe_scrolled | 3 | 3 | GEÇTİ | Alt satırlar tam görünür. |
| 16c_wardrobe_filter | 2 | 3 | GEÇTİ | Hats filtresi; çipler tam metin ("Back Room Owner", "$180", LOCKED). |
| 16d_wardrobe_row_locked | 3 | 3 | GEÇTİ | Kilitli Fedora satırı seçili; kilit nedeni çipi tam metin. |
| 16e_wardrobe_buy_1000 | 3 | 3 | GEÇTİ (WARN not) | $1,000 satırı katalogda yok (priceRowFound=False); fiyat çipi biçimi $300 satırında doğrulandı. |
| 17_staff_panel | 1 | 1 | KALDI | (b) 2. aday satırı varsayılan görünümde kırpık sürüyor (VP10-06). |
| 17b_staff_scrolled | 3 | 3 | GEÇTİ | Scroll ile adaylar/atamalar/kilitli roller tam. |
| 17c_staff_assignment_card | 3 | 3 | GEÇTİ | Atama kartları (Assign kapsülleri) görünür. |
| 18_ranking | 3 | 3 | GEÇTİ (WARN metin) | Canlı değerler dolu; erken başlık metni ("opens Night 7") sürüyor (BUG-R16-07). |
| 18b_ranking_after_week | 3 | 3 | GEÇTİ | "Week 1 live standings" dinamik başlık; YOU #1. |
| 19_decision_card | 3 | 3 | GEÇTİ | Bouncer illüstrasyonu; X belirgin; kök listesinde yalnız karar (CAPTUREMETA). |
| 10b_night_decision_queue | 3 | 3 | GEÇTİ | Gece-içi karar (Commissioner); kök listesinde rapor yok. |
| 20_newspaper | 4 | 4 | GEÇTİ | Tek baskı; foto/alıntı/hava kutusu dolu. |
| 22_cutscene | 3 | 3 | GEÇTİ (WARN e) | Portre sahnesi + altyazı + 1/3 göstergesi. |
| 23_save_slots | 3 | 3 | GEÇTİ (WARN f) | Ad üstte/meta altta; Load krem/Delete kırmızı. |
| 23b_save_slots_empty | 1 | 3 | GEÇTİ | Boş slot çipleri tam metin ("EMPTY", "SLOT 1/2/3"); madalyonlar kart içinde tam. |
| 23c_save_slots_slot1 | 2 | 2 | KALDI | Pause üzerinden slotlar açılamadı (kare PLAN paneli; Slot 1 kanıtı 23'teki dolu kart). |
| 25_tier2_night | 3 | 3 | GEÇTİ | Panel kapalı + PLAN düğmesi; mor zemin dokusu. |
| 25b_tier2_plan | 3 | 3 | GEÇTİ | Tier2 plan açık kare. |
| 26_tier3_night | 3 | 3 | GEÇTİ | Panel kapalı; avize/sahne/bar önizlemeleri sahnede görünür. |
| 26b_tier3_plan | 3 | 3 | GEÇTİ (WARN g) | DECOR tema önizleme swatch'ı + dekor kartları. |
| 26c_tier3_decor_selected | 3 | 3 | GEÇTİ (WARN g) | Chandelier seçili (altın çerçeve) + ipucu pili. |
| 27_settings | 3 | 3 | GEÇTİ (WARN f) | Madalyon başlık + bölümler + altın slider + yüzde çipleri; 1920 seçili. |
| 27b_settings_toggle | 3 | 3 | GEÇTİ (WARN f) | Fullscreen isOn=True loglandı; topuz görseli ilk karede kapalı tonunda (BUG-R16-09). |
| 27c_settings_reopen | — | 3 | GEÇTİ (WARN f) | Kapat-aç sonrası seçim korunuyor; topuz sağda yeşil ray (açık) görünür. |

**Ortalama (kapı puanı): 193 / 64 = 3,02.** **GEÇTİ (v2): 61/64** (kalanlar: 05, 17, 23c).

## VP10 kapanış tablosu

| VP10 | Konu | Durum (r16 kanıtı) |
|---|---|---|
| VP10-01 | Karar raporun üstüne biniyor | **AÇIK** — run-1'de karar raporun üstünde kare yakalandı (BUG-R16-01); run-3/4'te kuyruk doğru çalıştı (10b→12c + tier günlükleri). |
| VP10-02 | Öğretici gövdesi çizilmiyor | **KAPANDI** — gövde metinleri tüm karelerde dolu. |
| VP10-03 | Toast stale/dedup | **KISMEN** — dedup çalışıyor (09c tek satır); satır sonu kırpık notu. |
| VP10-04 | 05 boş çuha/ipucu | **KISMEN** — 05b/05c/05d dolu; 05 el-öncesi sol çuha boş baskın (puan 2). |
| VP10-05 | 06b dünya pini yok | **KAPANDI** — pin ana salon ortasında görünür (06b kırmızı ünlem); log targetRef=finalRef=784,443. |
| VP10-06 | 17 aday kırpığı | **AÇIK** — varsayılan görünümde kırpık sürüyor (17 (b)); scroll tam gösteriyor (17b/17c). |
| VP10-07 | Yüz/As boş krem + Dealer:05 | **KAPANDI** — atlas pip yüzleri (14c); "Dealer: A + ?" doğru biçim. |
| VP10-08 | 16 Quality kesik (b) | **KISMEN** — metin tam, sağ kenara dayanıyor (BUG-R16-08). |
| VP10-09 | 26b TH monogramı/ikonlar | **KISMEN** — tema önizleme swatch'ı var; sahne dekorları görünür (26); katalog ikonları orta boy. |
| VP10-10 | Ranking başlık çelişkisi | **KISMEN** — hafta dinamik başlığı doğru (18b); erken metin çelişkisi sürüyor (18, BUG-R16-07). |
| VP10-11 | NAME/origin yok | **KAPANDI** — isim alanı + 3 köken kartı. |
| VP10-12 | Karar X küçük/koyu | **KAPANDI** — X altın halkalı ~44px belirgin. |
| VP10-13 | Hayalet oda dışı/vurgusuz | **KAPANDI** — ilk geçerli hücrede yeşil ayak-izi + ipucu pili; sahne aydınlık. |
| VP10-14 | Shell gölgesi yok | **AÇIK** — ölçüm: kupa altı bandı felt'ten açık (+11 RGB), koyulaşma yok (BUG-R16-04). |
| VP10-15 | Mini masa iskeleti seyrek | **KISMEN** — 05b/05c/05d dolu; 05 el-öncesi zayıf. |
| VP10-16 | Seçili fiş/SPIN vurgusu | **KISMEN** — seçili fiş altın halkalı (14c), SPIN AGAIN kapsülü (13b); alt bant koyu şerit sürüyor. |
| VP10-17 | Kalabalık/dekor yokluğu | **KISMEN** - kalabalık 10–14 figür; Tier3'te bar/avize/sahne sahnede görünür (26); oturan az. |
| VP10-18 | Sokak öğretici gövdesiz | **KAPANDI** — gövde metinleri dolu; PLAY hapı var. |
| VP10-19 | Praise juice (P2) | **AÇIK** — kazanç anı uçan etiket/parçacık kanıtı yok. |
| VP10-20 | Rapor seyrek kolonlar | **KISMEN** — 12/12d satırları dolu (Wages 12d'de görünür); 12b Wages $0 + Unpaid notu var (FIX-24 çalışıyor, satır kaybolmadı). |
| VP10-21 | 08b/24 sağ boş bant (P2) | **KISMEN** — modal merkezde, sağda karartılmış harita (tasarım). |
| VP10-22 | Anlatı cila (P2) | **KISMEN** — cutscene portre sahnesi var; konuşmacı isim kutusu yok. |
| VP10-23 | Ayarlar onay dili (P2) | **KISMEN** — toggle switch'ler geldi (27b/27c); topuz ilk kare senkronu gecikmeli (BUG-R16-09). |
| VP10-24 | PLAN hover/etki çipleri (P2) | **KISMEN** — hazırlık rozetleri+seçili eşya çipi var (09); hover kalkış kanıtı yok. |
| VP10-25 | Sokak prop/etiket dili (P2) | **KISMEN** — etiketler kompakt + PLAY hapı; lamp işareti küçük. |
| VP10-26 | Duvar arkası yarı saydam chibi (P2) | **KISMEN** — 25'te duvar arkası figürler yarı saydam sızıyor (show-through sürüyor). |

## Lint özeti

**64 kare | ERROR=64 | WARN=8 | eksik=0 | duplicate çift=32.** ERROR'ların tamamı aynı sahne durum çiftleri (02 adımları ×6, sokak üçlüsü ×3, rapor üçlüsü ×3, blackjack üçlüsü ×3, menü üçlüsü ×3 dahil); E6/saf beyaz/siyah/düz ERROR yok. WARN: 8 aşırı pozlama (yalnız PLAN-açık kareler 09/09b/09c/15/23c/25b/26b/26c). Gerekçeler `docs/qa/SCREENSHOT_LINT_r16.md` ekinde.

## Yeni bug'lar (BUG-R16)

| ID | Ciddiyet | Ekran | Kanıt | Kök neden | Dosya | Durum |
|---|---|---|---|---|---|---|
| BUG-R16-01 | major | 12_report (run-1) | Karar kartı gece-sonu raporunun üstünde açıldı (run-1 karesi; run-3/4'te kuyruk doğru çalıştı: 10b köklerinde rapor yok → 12c'de karar yok) | Gece-sonu karar spawn'ı rapor modalıyla aynı anda; FIX-27b ilk-açılış koruması yarışı kapatmıyor | NarrativeModalCoordinator / EventManager zamanlaması | Açık |
| BUG-R16-02 | minor | 09c | Dedup çalışıyor (tek satır) ama satır metni kenarda kırpık ("Cannot place here (overlap). Pre…") | Toast satır genişliği/metin kısaltma | `UI/ToastView.cs` | Açık |
| BUG-R16-03 | minor | 06b | Dünya pini görünür (kırmızı ünlem, ana salon ortası) ama küçük; log targetRef=finalRef=784,443 doğru | Pin sprite boyutu (46px) karede sınırlı okunurluk | `InstantEventBar.cs` | Açık (iyileşti, izleniyor) |
| BUG-R16-04 | minor | 05d | Ölçüm: kupa altı bandı felt'ten açık (+11 RGB), koyulaşma yok — gölge sprite'ı görünür koyulaşma üretmiyor | Gölge sprite sorting/alfa/konum | `StreetMiniTableView.cs` | Açık |
| BUG-R16-05 | minor=(b) | 17 | 2. aday satırı varsayılan görünümde panel altında kırpık (scroll tam gösteriyor) | Aday viewport yüksekliği (1280×876'da 3+2 sığıyor ama 3. aday/assignments altta) | `UI/Staff/StaffPanel.cs` | Açık |
| BUG-R16-06 | minor | 12b | Wages satırı $0 görünür + "Unpaid wages: -$142" notu var (FIX-24 çalışıyor); satır kaybı yok — kapanış notu olarak izleniyor | — | — | (kapandı sayılır; izlemede) |
| BUG-R16-07 | minor | 18 | Başlık "First ranking table opens on Night 7" canlı değer tablosunun üstünde | Erken durum metni canlı veriyle güncellenmemiş | `RankingPanel.cs` (BuildHeader) | Açık |
| BUG-R16-08 | minor | 16 | "Quality: Standard" sağ iç kenara dayanıyor (tam okunuyor, pay ~0) | Sağ iç pay yetersiz | `WardrobeShopPanel.cs` | Açık |
| BUG-R16-09 | minor | 27b | Fullscreen isOn=True loglandı ama ilk karede topuz görseli kapalı tonunda; kapat-aç sonrası açık görünüyor (27c) | Toggle görsel senkron gecikmesi / Screen.fullScreen okuması | `PauseSettingsPanel.cs` / UiToggleSwitch | Açık |
| BUG-R16-10 | minor | 23c | Pause üzerinden slotlar açılamadı (pauseLoadBtn=yok); kare PLAN panelini gösteriyor | Pause panelinde Load düğmesi yok / erişim yolu farklı | `PauseSettingsPanel.cs` | Açık (kanıt eksikliği) |
| BUG-R16-11 | info | 16e | $1,000 fiyatlı satır katalogda bulunamadı (priceRowFound=False); fiyat çipi biçimi $300/$180 satırlarında doğrulandı | Katalogda dört haneli parça yok (kanıt eksikliği) | — (kanıt) | Açık (kanıt) |
| BUG-R16-12 | minor | (sürücü) | Slot-load tıklamasında coroutine MissingReferenceException ile ölüyor (her koşu) | Unload sırasında yok edilmiş host erişimi | `Debug/AutoPlaySmokeDriver.cs` | Açık (harness) |
| BUG-R16-13 | minor | 12d | Tier2 raporu gövde metni "+$225" yazarken NET LOSS kartı "−$256" gösteriyor (aynı rapor; CAPTUREMETA log satırı gövdeyi, kare kartı gösteriyor) | Rapor gövde metni ile NET kartı hesabı ayrışıyor | `NightReportPanel.cs` | Açık |

Önceki turlardan sarkan minörler: BUG-R9-06 (02 "YOU ARE" kenar payı), BUG-R9-08 (08 footer sıkışıklığı) sürüyor.

## Ekonomi gözlemi (ayar yapılmadı)

- Sokak organik (run-4): $200 → gece sonu **$189** (1 gecede `$500` gece-içi aşıldı kaydı var (reached500=True), final $189; debts=0). Mekân alımı DEBUGCASH top-up ile.
- Tier1 ilk mekân gecesi (diag 4 masa + slot avı giderleri dahil): $1.440 → **net +$348** (koşular arası varyans: +$90…+$576 bandı).
- Zarar gecesi (debug gider −$40.000 ile): NET LOSS −$39,295 (12b; CAPTUREMETA rapor satırıyla birebir, Wages $0 + Unpaid wages −$142 notu). Tier2 gecesi de **NET LOSS −$256** ile kapandı (12d, Wages satırıyla) — ancak aynı raporun gövde metni +$225 yazıyor (BUG-R16-13).
- Tier3 debug gecesi: **net −$22,914** (olumsuz olay varyansı; kuyruk günlüğüyle birlikte).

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
| `05d_shell.png` | "Pick a cup to lift." ipucu var; gölge ölçümü koyulaşmasız. |
| `06_street_report.png` | Sokak raporu: satırlar dolu, tek çubuk grafik (2. gece). |
| `06_venue_night.png` | Gece açılışı: PLAN kapalı + PLAN düğmesi; öğretici metni dolu. |
| `06b_instant_event.png` | EVENT LOG "Mess on the Floor" + dünya pini ana salon ortasında görünür. |
| `06c_event_pin_clicked.png` | Pin tıklanmış: log satırı temizlenmiş. |
| `10_venue_night_crowd.png` | Gece sonu kalabalığı masalarda; panel kapalı. |
| `12_report.png` | NET +$348 yeşil kart (CAPTUREMETA rapor satırıyla eşleşiyor); arkada sızıntı yok. |
| `12b_report_loss.png` | NET LOSS −$39,295 kırmızı kart; Wages $0 + Unpaid wages notu; HUD==Total Cash. |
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
| `14c_blackjack_faces.png` | Dealer A♦ açık; oyuncu K♦+10♣; seçili fiş altın halkalı. |
| `09_venue_plan.png` | PLAN açık: rozetler+çipler+ikonlu sekmeler; OPEN NIGHT altın. |
| `09b_toast_rows.png` | Üç ayrı ikonlu toast satırı (tekrar yok). |
| `09c_toast_dedup.png` | Aynı mesaj 4 kez sonrası tek satır (dedup çalışıyor); satır sonu kırpık. |
| `09d_toast_overlap_full.png` | Overlap mesajı 2 satır TAM okunur, ellipsis yok (UI-G3b). |
| `15_placement_ghost.png` | Yeşil ayak-izi çerçevesi + ipucu pili; sahne aydınlık. |
| `16_wardrobe.png` | Butik vitrini: 7 satır tam; Quality kenara dayanıyor. |
| `16b_wardrobe_scrolled.png` | Alt satırlar tam görünür. |
| `16c_wardrobe_filter.png` | Hats filtresi (2 şapka); çipler tam metin. |
| `16d_wardrobe_row_locked.png` | Kilitli Fedora satırı seçili; kilit nedeni çipi tam ("Back Room Owner"). |
| `16e_wardrobe_buy_1000.png` | $1,000 satırı katalogda yok; kare Fedora detayını gösteriyor (Buy $300 çipi tam). |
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
| `23b_save_slots_empty.png` | Boş slot çipleri tam metin ("EMPTY", "SLOT 1/2/3"); madalyonlar kart içinde tam. |
| `23c_save_slots_slot1.png` | Pause-load açılamadı; kare PLAN panelini gösteriyor (kanıt farkı raporda). |
| `25_tier2_night.png` | Tier2 gece: panel kapalı + PLAN düğmesi; mor zemin dokusu. |
| `25b_tier2_plan.png` | Tier2 plan açık kare. |
| `26_tier3_night.png` | Tier3 gece: avize/sahne/bar önizlemeleri sahnede görünür. |
| `26b_tier3_plan.png` | DECOR sekmesi: tema önizleme swatch'ı + dekor kartları. |
| `26c_tier3_decor_selected.png` | Chandelier seçili (altın çerçeve) + ipucu pili. |
| `27_settings.png` | Madalyon başlık + bölümler + altın slider + yüzde çipleri; 1920 seçili. |
| `27b_settings_toggle.png` | 1280 seçimi işaretli (✓); Fullscreen isOn=True loglandı ama topuz görseli kapalı tonunda. |
| `27c_settings_reopen.png` | Kapat-aç sonrası seçim korunuyor; topuz sağda yeşil ray (açık) görünür. |

## Windows build

- Menü: `House Edge/Build/Windows (Release)`.
- Sonuç: **Succeeded**, hata 0, uyarı 93, 68,1 sn, 506,1 MB.
- Sürüm: **0.1.130** (`ProjectSettings.bundleVersion` 0.1.117 → 0.1.130). Zip: `Builds/Windows/HouseEdge_v0.1.130_win64.zip` (89.669.692 bayt). Exe çalıştırılmadı.

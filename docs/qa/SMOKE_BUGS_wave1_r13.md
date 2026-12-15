# House Edge — QA Tur 13 Raporu (UI oyunlaştırma dalgası + FIX-27 doğrulaması)

- Tarih: 2026-12-15, dal: `qa/wave1-retest13` (main @ `a03fb5f`: UI-G1…G4 + FIX-27)
- Yöntem: `VISUAL_GATE.md` v2 + `VISUAL_PUNCHLIST_r10.md` (VP10; r11/r12 kapanışları dahil). Kareler aynı commit'ten, 58 kare 1920×1080, byte-özdeş yok; lint zorunlu koşuldu (`docs/qa/SCREENSHOT_LINT_r13.md`, profil yeni kare adlarıyla tamamlandı).
- Derleme 0 hata. `Generate All` + `Rebuild All Scenes` sonrası konsol temiz (yalnız bilinen `decision_raid` weight-0 notu).
- EditMode: **1181/1181 geçti** (118 sınıf listesi; MonteCarlo/Explicit hariç kendi koşumla. Bildirilen 1162/19 ECall farkı koşulan kümedeki 19 testten gelir; başarısız yok).
- Duman (4 koşu): isim ("Lucky Tony") + köken (Dock Rat) → karakter adımları (rozetler/nitelik madalyonları) → sokak → CityMap → mekân → Plan (hayalet ilk geçerli hücrede) → gardırop (sekme filtresi + scroll) → personel (scroll) → gece → dört mini oyun oturumu (rulet çoklu spin, blackjack As/yüzlü+10'lu, slot 16 spin denemesi kazançsız bitti — sonuç durumu kareli) → **gece-içi karar (10b) → karar sonrası rapor (12c) → negatif net raporu (12b)** → tier2/tier3 (kuyruk günlükleri + Wages raporu 12d) → hafta sıralaması (18b) → slot kaydı/yükleme. Kareler: `qa13/screens/` + `references/out/onizleme/r13/`.

## Bu turda doğrulanan ana düzeltmeler (main UI-G1…G4 + FIX-27)

- **FIX-27 tek modal kuyruğu:** Gece-içi karar açıkken rapor görünmüyor; karar kapanınca rapor aynı akışta açılıyor (10b → 12c; tier2/tier3 gecelerinde de "karar açık, rapor kuyrukta" günlükleri + rapor gösterimleri). **Ama:** ilk koşuda gece-sonu kararı raporun **üstüne** bindi (12 karesi) — yarış koşulu sürüyor (BUG-R13-01).
- **FIX-24 rapor:** NET LOSS kırmızı kart −$39,105, Total Cash HUD ile mutabık (12b); tier2 raporunda Wages −$155 satırı görünür (12d).
- **UI-G1 gardırop/personel/kayıt:** İkon madalyonları, Prestige/fiyat çipleri, OWNED/LOCKED rozetleri, All/Suits/Hats/Accessories sekmeleri çalışıyor (16/16c); personel portre madalyonu + segment metreler + tek satır eylemler (17/17b); kayıt kartlarında slot madalyonu + SLOT rozeti + AUTOSAVE kurdelesi yerine kesikli boş slot düzeni (23/23b — çip kırpıkları: BUG-R13-05).
- **UI-G2 ayarlar/karakter/menü:** Madalyonlu SETTINGS başlığı, bölümler, altın slider + yüzde çipleri, 52×28 toggle switch'ler, 16:9 segment çözünürlük kartları (27/27b — 1280 seçimi işaretli; Fullscreen toggle tıklaması karede doğrulanamadı, anahtar OFF görünüyor); karakterde ikon+etiketli adım rozetleri, chevron'lar, nitelik çubuk/madalyonları, podyum vinyet/ışık (02d); ana menüde EST. 1987 şeridi + ikonlu butonlar (01/01b).
- **UI-G3 PLAN/OBJECTIVES/toast:** Hazırlık rozetleri iki sütun + istatistik çipleri + seçili eşya çipi (09); ICON'lu sekmeler; OBJECTIVES ikon madalyonları + ilerleme barı (04); toast ikonlu satırlar (09b — üç ayrı mesaj, tekrar yok).
- **UI-G4 mini oyunlar/rapor:** Slot camı + altın çizgi + SPIN AGAIN (08c); rulet seçili RED altın hapı + LAST NUMBERS dolu (13b); blackjack PAYS 3:2 tabelası + kart gölgeleri + kapsül düğmeler (14c); rapor NET kartı + 7-gece grafiği etiketleri (12/12b).
- **FIX-25/26:** Personel scroll ile adaylar/atamalar tam (17b); dünya olay pini log plakası (06b) + tıklama sonrası log temizliği (06c); gardırop sağ iç payı iyileşti; placement ipucu pili Canvas kökünde, sahne aydınlık (15); Tier3'te bar/sahne/avize sahne önizlemeleri görünür (26), DECOR tema kartı swatch önizlemeli (26b/26c).

## Bu dalda düzeltilenler

- Oyun kodu değişmedi. Sürücüye (yalnız Debug) r13 kanıt akışları eklendi: 01b hover, 23b boş slotlar, 27b toggle/çözünürlük etkileşimi, 02d puan harcama, 09b üçlü toast, 16c Hats filtresi, 08c slot kazanç avı (16 spin, kazanç çıkmadı — sonuç durumu kareli), 14c As/yüzlü kart avı, tier gece kareleri öncesi karar temizliği, 18b hafta sıralaması (CityMap kestirmesi).
- `tools/qa/screenshot_lint.py` profili r10–r13 zorunlu kare adlarıyla tamamlandı (unexpected-frame WARN'ı kapandı; lint kendi testi OK).

## Görsel kapı tablosu (r12 puan → r13, v2)

| Ekran | r12 | r13 puan | Sonuç | Bulgular |
|---|---:|---:|---|---|
| 01_mainmenu | 3 | 3 | GEÇTİ (WARN f) | Pasif CONTINUE + NO SAVE YET; EST. 1987 şeridi, ikonlu butonlar. |
| 01b_mainmenu_hover | — | 3 | GEÇTİ (WARN f) | NEW GAME hover durumu (ikonlu buton vurgusu). |
| 09_continue | 3 | 3 | GEÇTİ (WARN f) | Etkin CONTINUE; 01'den durum farkı kanıtlı. |
| 02_character | 3 | 3 | GEÇTİ (WARN e,f) | NAME alanı + köken kartları; adım rozetleri (GENDER/LOOK/IDENTITY kanıtlı). |
| 02b_randomize | 3 | 3 | GEÇTİ (WARN e,f) | İsim/köken dolu; randomize karakter. |
| 02c_attributes | 3 | 3 | GEÇTİ (WARN e,f) | Nitelik madalyonları + çubuklar; değerler tam. |
| 02d_character_attributes | — | 3 | GEÇTİ (WARN e,f) | 1 puan harcanmış durum (UNSPENT 0, Charisma 3). |
| 03_tutorial | 4 | 4 | GEÇTİ | Balon gövde metni dolu; etiket kesikleri yok. |
| 04_street_scene | 4 | 4 | GEÇTİ | OBJECTIVES ikon madalyonları; altın PLAY hapı; tooltip tam. |
| 07_hud_goal | 4 | 4 | GEÇTİ | 2. gece HUD durumu (farklı kasa/hedef). |
| 03_street_hand | 3 | 3 | GEÇTİ (WARN e) | 10♠ atlas kartı; Higher/Lower koyu metinli kapsüller. |
| 05_minitable_hilo | 2 | 2 | KALDI | El öncesi sol çuha boş baskın; $10 fişi mavi ikonlu. |
| 05b_cheat_bar | 3 | 3 | GEÇTİ | Zamanlama çubuğu + SPACE etiketi. |
| 05c_craps | 3 | 3 | GEÇTİ | UNDER/OVER kapsülleri; zarlar el öncesi yok. |
| 05d_shell | 3 | 3 | GEÇTİ (WARN c) | "Pick a cup to lift." ipucu var; kupa gölgesi yok (BUG-R13-04). |
| 06_street_report | 3 | 3 | GEÇTİ (WARN f,g) | Satırlar dolu; grafik tek çubuk (natural). |
| 12_report | 3 | 3 | GEÇTİ (WARN e,g) | NET +$576 yeşil kart; Total Cash mutabık. |
| 12b_report_loss | — | 3 | GEÇTİ (WARN g) | NET LOSS −$39,105 kırmızı; HUD==Total Cash; Wages satırı yok (BUG-R13-06). |
| 12c_after_decision | — | 3 | GEÇTİ | Karar kapanınca rapor açılıyor (kuyruk kanıtı). |
| 12d_report_wages | — | 3 | GEÇTİ | Tier2 raporu: Wages −$155 satırı görünür + NET LOSS kırmızı. |
| 08_citymap | 4 | 4 | GEÇTİ (WARN e) | Diorama+liderlik+dönüm noktaları tam. |
| 08b_citymap_relocate | 3 | 3 | GEÇTİ (WARN f) | Tier3 onay kartı tek özet. |
| 24_relocate_confirm_t2 | 3 | 3 | GEÇTİ (WARN f) | Tier2 onay kartı tek özet. |
| 09_venue_plan | 3 | 3 | GEÇTİ (WARN e) | Rozetler+çipler+ikonlu sekmeler; OPEN NIGHT altın; toast sol sütunda. |
| 09b_toast_rows | — | 3 | GEÇTİ | Üç ayrı ikonlu toast satırı; tekrar yok. |
| 15_placement_ghost | 3 | 3 | GEÇTİ (WARN e) | Yeşil ayak-izi çerçevesi ilk geçerli hücrede + ipucu pili; sahne aydınlık. |
| 06_venue_night | 3 | 3 | GEÇTİ | Panel kapalı + PLAN düğmesi; öğretici 2 satır metinli. |
| 10_venue_night_crowd | 3 | 3 | GEÇTİ | Gece sonu kalabalığı masalarda. |
| 06b_instant_event | 2 | 2 | KALDI | EVENT LOG ikon plakası var; dünya pini karede belirgin değil (BUG-R13-03). |
| 06c_event_pin_clicked | 3 | 3 | GEÇTİ | Pin tıklanmış: log temizlenmiş, pin noktası görünür. |
| 13_minigame_roulette | 3 | 3 | GEÇTİ (WARN f) | Seçili RED altın vurgulu; tek LAST NUMBERS kaydı. |
| 13b_roulette_multi | 3 | 3 | GEÇTİ (WARN f) | LAST NUMBERS 3 satır dolu; SPIN AGAIN aktif. |
| 14_minigame_blackjack | 3 | 3 | GEÇTİ (WARN f) | Atlas kartları net; kapsül düğmeler. |
| 14b_blackjack_ten | 3 | 3 | GEÇTİ (WARN f) | Dealer açık kartı 10♣; "Dealer: 10 + ?" doğru biçim. |
| 14c_blackjack_faces | — | 3 | GEÇTİ (WARN f) | Dealer A♦ açık; oyuncu K♦+10♣; seçili fiş altın halkalı. |
| 08c_minigame_slot | 3 | 3 | GEÇTİ (WARN f) | Kabin+altın çizgi+paytable çipleri tam. |
| 08c_minigame_slot_win | — | 3 | GEÇTİ (WARN f) | Sonuç durumu kareli (16 spin denemesinde kazanç çıkmadı; WIN $0 + SPIN AGAIN). |
| 08_minigame | 3 | 3 | GEÇTİ (WARN f) | HI-LO MINI-GAME; PLAY AGAIN aktif. |
| 16_wardrobe | 3 | 3 | GEÇTİ (WARN kenar) | Butik vitrini: madalyonlar + Prestige/fiyat çipleri; Quality metni kenara dayanıyor. |
| 16b_wardrobe_scrolled | 3 | 3 | GEÇTİ | Alt satırlar tam görünür. |
| 16c_wardrobe_filter | — | 2 | KALDI | (b) Çipler kesik: "LOC…", "$3…", "Needs Back Room Ow…" ellipsis ile basılıyor (BUG-R13-05). |
| 17_staff_panel | 1 | 1 | KALDI | (b) 2. aday satırı varsayılan görünümde kırpık (VP10-06 sürüyor). |
| 17b_staff_scrolled | 3 | 3 | GEÇTİ | Scroll ile adaylar/atamalar/kilitli roller tam görünür. |
| 18_ranking | 3 | 3 | GEÇTİ (WARN metin) | Canlı değerler dolu; erken başlık metni ("opens Night 7") sürüyor. |
| 18b_ranking_after_week | — | 3 | GEÇTİ | "Week 1 live standings" dinamik başlık; YOU #1 canlı değerlerle. |
| 19_decision_card | 3 | 3 | GEÇTİ | Bouncer illüstrasyonu; X altın halkalı ~44px. |
| 10b_night_decision_queue | 3 | 3 | GEÇTİ | Gece-içi karar açık (Commissioner); rapor henüz yok. |
| 20_newspaper | 4 | 4 | GEÇTİ | Tek baskı; foto/alıntı/hava kutusu dolu. |
| 22_cutscene | 3 | 3 | GEÇTİ (WARN e) | Portre sahnesi + altyazı + 1/3 göstergesi. |
| 23_save_slots | 3 | 3 | GEÇTİ (WARN f) | Ad üstte/meta altta; Load krem/Delete kırmızı. |
| 23b_save_slots_empty | — | 1 | KALDI | (b) Boş slot çipleri kesik ("EM…", "SLO…"); madalyon sol kenarda kırpık (BUG-R13-05). |
| 25_tier2_night | 3 | 3 | GEÇTİ | Panel kapalı; mor zemin dokusu. |
| 25b_tier2_plan | 3 | 3 | GEÇTİ | Tier2 plan açık kare. |
| 26_tier3_night | 3 | 3 | GEÇTİ | Panel kapalı; avize/sahne/bar sahne önizlemeleri görünür. |
| 26b_tier3_plan | 3 | 3 | GEÇTİ (WARN g) | DECOR tema önizleme swatch'ı + kartlar. |
| 26c_tier3_decor_selected | 3 | 3 | GEÇTİ (WARN g) | Chandelier seçili (altın çerçeve) + yerleştirme ipucu pili. |
| 27_settings | 3 | 3 | GEÇTİ (WARN f) | Madalyon başlık + bölümler + altın sliderlar + yüzde çipleri; 1920 seçili. |
| 27b_settings_toggle | — | 3 | GEÇTİ (WARN f) | 1280 seçimi işaretli (✓); Fullscreen anahtarı karede kapalı görünüyor (tık hedefi şüphesi). |

**Ortalama (kapı puanı): 173 / 58 = 2,98** (r12 kapı ortalaması 3,02/51). **GEÇTİ (v2): 54/58** (kalanlar: 05, 06b, 16c, 17, 23b).

## VP10 kapanış tablosu

| VP10 | Konu | Durum (r13 kanıtı) |
|---|---|---|
| VP10-01 | Karar raporun üstüne biniyor | **AÇIK** — run-1'de karar raporun üstündeydi; run-3/4'te kuyruk doğru çalıştı (10b→12c + tier günlükleri). BUG-R13-01. |
| VP10-02 | Öğretici gövdesi çizilmiyor | **KAPANDI** — gövde metinleri tüm karelerde dolu. |
| VP10-03 | Toast stale/dedup | **KISMEN** — ham ID yok; aynı mesaj tekrarı dedup'suz sürüyor (BUG-R13-02). |
| VP10-04 | 05 boş çuha/ipucu | **KISMEN** — 05b/05c/05d dolu; 05 el-öncesi sol çuha boş baskın. |
| VP10-05 | 06b dünya pini yok | **KISMEN** — log plakası + tıklama durumu kanıtlı (06c); dünya pini karede zayıf (BUG-R13-03). |
| VP10-06 | 17 aday kırpığı | **AÇIK** — varsayılan görünümde kırpık sürüyor (17 (b)); scroll tam gösteriyor (17b). |
| VP10-07 | Yüz/As boş krem + Dealer:05 | **KAPANDI** — atlas pip yüzleri (14c); "Dealer: A + ?" biçimi doğru. |
| VP10-08 | 16 Quality kesik (b) | **KISMEN** — metin tam okunuyor ama sağ kenara dayanıyor (BUG-R13-09). |
| VP10-09 | 26b TH monogramı/ikonlar | **KISMEN** — tema önizleme swatch'ı var; DECOR ikonları katalogda küçük (BUG-R13-06), sahne dekorları görünür (26). |
| VP10-10 | Ranking başlık çelişkisi | **KISMEN** — hafta sonrası dinamik başlık doğru (18b); erken görünümde eski metin sürüyor (18, BUG-R13-07). |
| VP10-11 | NAME/origin yok | **KAPANDI** — isim alanı + 3 köken kartı (02 ailesi). |
| VP10-12 | Karar X küçük/koyu | **KAPANDI** — X altın halkalı ~44px belirgin (19/10b). |
| VP10-13 | Hayalet oda dışı/vurgusuz | **KAPANDI** — ilk geçerli hücrede yeşil ayak-izi + ipucu pili, sahne aydınlık (15). |
| VP10-14 | Shell gölgesi yok | **AÇIK** — 05d kupalarında temas gölgesi hâlâ yok (BUG-R13-04). |
| VP10-15 | Mini masa iskeleti seyrek | **KISMEN** — 05b/05c/05d dolu; 05 el-öncesi iskelet zayıf. |
| VP10-16 | Seçili fiş/SPIN vurgusu | **KISMEN** — seçili fiş altın halkalı (14c), SPIN AGAIN kapsülü (13b); alt bant koyu şerit sürüyor. |
| VP10-17 | Kalabalık/dekor yokluğu | **KISMEN** — kalabalık 10–14 figür; Tier3'te bar/avize/sahne sahnede görünür (26); oturan az. |
| VP10-18 | Sokak öğretici gövdesiz | **KAPANDI** — gövde metinleri dolu; PLAY hapı var. |
| VP10-19 | Piyasa juice (P2) | **AÇIK** — kazanç anı uçan etiket/parçacık kanıtı yok. |
| VP10-20 | Rapor seyrek kolonlar | **KISMEN** — 12/12d satırları dolu (Wages 12d'de görünür); 12b Wages satırı kayıp (BUG-R13-06). |
| VP10-21 | 08b/24 sağ boş bant (P2) | **KISMEN** — modal merkezde, sağda karartılmış harita (tasarım). |
| VP10-22 | Anlatı cila (P2) | **KISMEN** — cutscene portre sahnesi var; konuşmacı isim kutusu yok. |
| VP10-23 | Ayarlar onay dili (P2) | **KISMEN** — toggle switch'ler geldi (27/27b); onay dili tutarlılığı karede sınırlı kanıtlı. |
| VP10-24 | PLAN hover/etki çipleri (P2) | **KISMEN** — hazırlık rozetleri+seçili eşya çipi var (09); hover kalkış kanıtı yok. |
| VP10-25 | Sokak prop/etiket dili (P2) | **KISMEN** — etiketler kompakt + PLAY hapı; lamp işareti küçük. |
| VP10-26 | Duvar arkası yarı saydam chibi (P2) | **KISMEN** — 25'te duvar arkası figürler yarı saydam sızıyor (show-through sürüyor). |

## Lint özeti

**58 kare | ERROR=46 | WARN=7 | eksik=0 | duplicate çift=23.** ERROR'ların tamamı aynı sahne durum çiftleri (02 adımları ×5, sokak üçlüsü ×3, rapor üçlüsü ×3, blackjack üçlüsü ×3, menü üçlüsü ×3 dahil); E6/saf beyaz/siyah/düz ERROR yok. WARN: 7 aşırı pozlama (yalnız PLAN-açık kareler). Gerekçeler `docs/qa/SCREENSHOT_LINT_r13.md` ekinde.

## Yeni bug'lar (BUG-R13)

| ID | Ciddiyet | Ekran | Kanıt | Kök neden | Dosya | Durum |
|---|---|---|---|---|---|---|
| BUG-R13-01 | major | 12_report (run-1) | Karar kartı ("Table Fight") END OF NIGHT raporunun üstünde (run-1 karesi); run-3/4'te kuyruk doğru çalıştı (10b→12c + tier günlükleri) | Gece-sonu karar spawn'ı rapor modalıyla aynı anda; tek kuyruk bu yarışı kapatmıyor | NarrativeModalCoordinator / EventManager zamanlaması | Açık |
| BUG-R13-02 | minor | 09/25b/26c | Aynı placement mesajı toast'ta tekrar basılıyor | Toast kuyruğunda dedup yok | `UI/ToastView.cs` | Açık |
| BUG-R13-03 | minor | 06b/06c | EVENT LOG ikon plakası var; dünya pini karede belirgin değil (06c'de log temizlenmiş) | Pin sprite/ölçek/konum | `InstantEventBar.cs` | Açık |
| BUG-R13-04 | minor | 05d | Kupaların altında temas gölgesi yok | Gölge sprite'ı eklenmemiş | `StreetMiniTableView.cs` | Açık |
| BUG-R13-05 | minor=(b) | 16c/23b | Çipler kesik: gardıropta "LOC…", "$3…", "Needs Back Room Ow…" (16c); boş slotlarda "EM…", "SLO…" + madalyon sol kenarda kırpık (23b, (b) KESME) | Çip/madalyon rect'leri metne göre küçük; ellipsis sızıntısı | `WardrobeShopPanel.cs` / `SaveSlotsPanel.cs` yerleşimi | Açık |
| BUG-R13-06 | minor | 12b | Expenses'ta Wages satırı yok (debug gideri Other cash altında; 12d'de Wages −$155 görünür) | WagesDue koşullu basımı / gider şeması | `NightReportPanel.cs` | Açık |
| BUG-R13-07 | minor | 18 | Başlık "First ranking table opens on Night 7" canlı değer tablosunun üstünde | Erken durum metni canlı veriyle güncellenmemiş | `RankingPanel.cs` (BuildHeader) | Açık |
| BUG-R13-08 | minor | 27b | Fullscreen toggle tıklaması karede doğrulanamadı (anahtar kapalı görünüyor; çözünürlük 1280 seçimi işaretli) | Toggle tıklama hedefi (switch vs etiket) | `PauseSettingsPanel.cs` | Açık (kanıt eksikliği) |
| BUG-R13-09 | minor | 16 | "Quality: Standard" sağ iç kenara dayanıyor (tam okunuyor) | Sağ iç pay yetersiz | `WardrobeShopPanel.cs` | Açık |
| BUG-R13-10 | minor | (sürücü) | Slot-load tıklamasında coroutine MissingReferenceException ile ölüyor (her koşu) | Unload sırasında yok edilmiş host erişimi | `Debug/AutoPlaySmokeDriver.cs` | Açık (harness) |
| BUG-R13-11 | info | 08c_win | 16 spin denemesinde kazanç çizgisi yakalanamadı (kare sonuç durumu: WIN $0 + SPIN AGAIN) | Slot kazanç olasılığı düşük; kanıt eksikliği (kod yolu aynı) | — (kanıt) | Açık (kanıt) |

Önceki turlardan sarkan minörler: BUG-R12-05 (=BUG-R13-05 ailesi dedup), BUG-R9-06 (02 "YOU ARE" kenar payı — 02d karesinde sürüyor).

## Ekonomi gözlemi (ayar yapılmadı)

- Sokak organik (run-4): $200 → gece sonu **$170** (2. gece sonunda; gece-içi $500 aşıldı kaydı var, final $170; debts=0). Mekân alımı DEBUGCASH top-up ile.
- Tier1 ilk mekân gecesi (diag 4 masa): $1.440 → **net +$451**.
- Zarar gecesi (debug gider −$40.000): NET LOSS −$39,105 (12b) — Total Cash mutabık; tier2 gecesi de **NET LOSS −$256** ile kapandı (12d, Wages satırıyla).
- Tier2 debug gecesi (run-4): **net +$225**. Tier3 debug gecesi: **net −$22,914** (olumsuz olay varyansı; kuyruk günlüğüyle birlikte).

## Ekran görüntüleri (tek cümle)

| Dosya | Not |
|---|---|
| `01_mainmenu.png` | Kayıtsız menü: pasif CONTINUE + NO SAVE YET; ikonlu butonlar. |
| `01b_mainmenu_hover.png` | NEW GAME hover durumu (altın kapsül + ikon). |
| `09_continue.png` | Kayıtlı dönüş: CONTINUE etkin. |
| `02_character.png` | NAME alanı "Lucky Tony" + CHOOSE ORIGIN (Dock Rat seçili). |
| `02b_randomize.png` | Randomize karakter; isim/köken dolu. |
| `02c_attributes.png` | Nitelik madalyonları + adım rozetleri (ATTRIBUTES aktif). |
| `02d_character_attributes.png` | 1 puan harcanmış durum (UNSPENT 0, Charisma 3). |
| `03_tutorial.png` | Öğretici ilk adım; balon gövde metni dolu. |
| `04_street_scene.png` | Tooltip + altın PLAY hapı; OBJECTIVES ikonları. |
| `07_hud_goal.png` | 2. gece HUD durumu (farklı kasa/hedef). |
| `03_street_hand.png` | 10♠ atlas kartı; Higher/Lower koyu metinli. |
| `05_street_minitable_hilo.png` | El öncesi masa; sol çuha boş baskın. |
| `05b_cheat_bar.png` | Zamanlama çubuğu + SPACE etiketi. |
| `05c_craps.png` | UNDER/OVER kapsülleri + Roll dice. |
| `05d_shell.png` | "Pick a cup to lift." ipucu var; gölge yok. |
| `06_street_report.png` | Sokak raporu: satırlar dolu, tek çubuk grafik. |
| `06_venue_night.png` | Gece açılışı: PLAN kapalı + PLAN düğmesi; öğretici metni dolu. |
| `06b_instant_event.png` | EVENT LOG ikon plakası görünür; dünya pini zayıf. |
| `06c_event_pin_clicked.png` | Pin tıklanmış: log temizlenmiş. |
| `10_venue_night_crowd.png` | Gece sonu kalabalığı masalarda. |
| `12_report.png` | NET +$576 yeşil kart; Total Cash mutabık. |
| `12b_report_loss.png` | NET LOSS −$39,105 kırmızı kart; Wages satırı yok. |
| `12c_after_decision.png` | Karar sonrası rapor (aynı zarar raporu, kuyruk kanıtı). |
| `12d_report_wages.png` | Tier2 raporu: Wages −$155 satırı + NET LOSS −$256. |
| `08_citymap.png` | Harbor dioraması + liderlik + dönüm noktaları tam. |
| `08b_citymap_relocate.png` | Tier3 onay kartı tek özet. |
| `24_relocate_confirm_t2.png` | Tier2 onay kartı tek özet. |
| `08c_minigame_slot.png` | Kabin+altın çizgi+paytable çipleri tam. |
| `08c_minigame_slot_win.png` | Sonuç durumu (WIN $0, SPIN AGAIN) — kazanç çizgisi yakalanamadı. |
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
| `16c_wardrobe_filter.png` | Hats filtresi (2 şapka); çipler kesik (BUG-R13-05). |
| `17_staff_panel.png` | 3 personel + segment barlar; 2. aday altta kırpık. |
| `17b_staff_scrolled.png` | Scroll ile adaylar/atamalar/kilitli roller tam. |
| `18_ranking.png` | Canlı değerler dolu; erken başlık metni eski. |
| `18b_ranking_after_week.png` | "Week 1 live standings" dinamik başlık; YOU #1. |
| `19_decision_card.png` | Bouncer illüstrasyonu tam; X belirgin. |
| `10b_night_decision_queue.png` | Gece-içi karar (Commissioner); rapor yok (kuyruk). |
| `20_newspaper.png` | Tek baskı gazete; foto/alıntı/hava kutusu dolu. |
| `22_cutscene.png` | Portre sahnesi + altyazı + 1/3 göstergesi. |
| `23_save_slots.png` | Ad üstte/meta altta; Load krem/Delete kırmızı. |
| `23b_save_slots_empty.png` | Boş slotlar kesikli düzende; çip/madalyon kırpıkları (BUG-R13-05). |
| `25_tier2_night.png` | Tier2 gece: panel kapalı + PLAN düğmesi. |
| `25b_tier2_plan.png` | Tier2 plan açık kare. |
| `26_tier3_night.png` | Tier3 gece: avize/sahne/bar önizlemeleri sahnede görünür. |
| `26b_tier3_plan.png` | DECOR sekmesi: tema önizlemesi + dekor kartları. |
| `26c_tier3_decor_selected.png` | Chandelier seçili (altın çerçeve) + ipucu pili. |
| `27_settings.png` | Madalyon başlık + bölümler + altın slider + yüzde çipleri. |
| `27b_settings_toggle.png` | 1280 seçimi işaretli; toggle switch'ler görünür (Fullscreen kapalı karede). |

## Windows build

- Menü: `House Edge/Build/Windows (Release)`.
- Sonuç: **Succeeded**, hata 0, uyarı 73, 62,3 sn, 498,3 MB.
- Sürüm: **0.1.117** (`ProjectSettings.bundleVersion` 0.1.117; build script repo sayısından da üretebiliyor). Zip: `Builds/Windows/HouseEdge_v0.1.117_win64.zip` (89.472.537 bayt). Exe çalıştırılmadı.

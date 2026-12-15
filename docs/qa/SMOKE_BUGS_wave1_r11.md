# House Edge — QA Tur 11 Raporu (r10 düzeltme dalgası doğrulaması)

- Tarih: 2026-12-15, dal: `qa/wave1-retest11` (main @ `0d67cdc`: FIX-14…FIX-23 + TOOL-1; r10 tanılama/lint main'de)
- Yöntem: `VISUAL_GATE.md` **v2** + `VISUAL_PUNCHLIST_r10.md` (VP10, 26 madde). Kareler aynı commit'ten, 48 kare 1920×1080, byte-özdeş yok; lint zorunlu koşuldu (`docs/qa/SCREENSHOT_LINT_r11.md`, profil yeni kare adlarıyla güncellendi).
- Derleme 0 hata (Refresh sonrası; ilk denemede import bekleyen yeni dosyalar için CS hataları görüldü, Refresh ile çözüldü). `Generate All` + `Rebuild All Scenes` sonrası konsol temiz (yalnız bilinen `decision_raid` weight-0 notu).
- EditMode: **1098/1098 geçti** (109 sınıf listesinde ~90 test sınıfı + yardımcılar; MonteCarlo/Explicit hariç kendi listemle. Bildirilen 1079/19 ECall farkı koşulan kümedeki 19 testten gelir; başarısız yok).
- Duman (diag koşusu): menü (isim alanı "Lucky Tony" + Dock Rat kökeni) → karakter → öğretici → sokak → CityMap → mekân → Plan (hayalet ilk geçerli hücrede ayak-izı çerçevesiyle) → gardırop (kaydırma dahil) → personel (scroll dahil) → gece → dört mini oyun oturumu (rulette çoklu spin + LAST NUMBERS dolu; blackjack'te 10'lu ve As/yüzlü kart kareleri) → karar kartı (gerçek illüstrasyon, belirgin X) → **ikinci mekân gecesi: gece-içi karar (10b) → karar sonrası rapor (12c) → negatif net raporu (12b)** → tier2/tier3 plan+gece kareleri → slot kaydı/yükleme. Kareler: `qa11/screens/` + `references/out/onizleme/r11/`.

## Bu turda doğrulanan ana düzeltmeler (main FIX-14…FIX-23)

- **FIX-19 karakter:** Üstte NAME giriş alanı ("Lucky Tony" yazılı), sağ kartta CHOOSE ORIGIN üç kartı (Dock Rat seçili ✓); özet satırı artık Venue taşımıyor (02/02b/02c).
- **FIX-17 modal kuyruğu + öğretici:** Gece-içi karar (10b) kapanınca rapor açılıyor (12c) — karar→rapor sırası kare kanıtlı. Öğretici balonu gövde metni artık çiziliyor (sokak bağlam metinleri, gece "Night is running…" 2 satır) (03/04/06b/15).
- **FIX-12/23 karar kartı:** İllüstrasyon tam; X düğmesi altın halkalı ~44px belirgin (19/10b).
- **FIX-11 plan:** Gece karelerinde PLAN paneli kapalı + sağ üst PLAN düğmesi (06/10/25/26); plan açıkken durum iki sütun, OPEN NIGHT altın hap; hayalet ilk geçerli hücrede yeşil ayak-izi çerçevesi + "Click to place · R rotate · Esc cancel" ipucu pili (15).
- **FIX-13/21 sokak masası + kartlar:** Higher/Lower koyu metinli kapsüller; $10 fişi mavi ikon+etiket, seçili fişte altın halka; kartlar atlas pip yüzleriyle (10♠ sokakta, 10♣/A♦/K♦ blackjack'te); Dealer etiketi "Dealer: A + ?" (baştaki sıfır yok).
- **FIX-15 rulet:** Seçili RED hapı altın; LAST NUMBERS 3 satır dolu (22/8/29 BLACK); SPIN AGAIN/OSCAR aktif (13b).
- **FIX-16 rapor:** NET LOSS kırmızı kart −$39,105; Total Cash −$9,105 == HUD Cash (SnapTo mutabakatı); grafik gece 3 kırmızı çubuk.
- **FIX-18/20/22/23:** Instant log satırında ikon plakası (06b); personel scroll ile adaylar/atamalar tam görünür (17b); ranking canlı değer tablosu (18); Tier3 DECOR önizleme teması + büyük dekor ikonları (26c); gardırop kaydırılmış alt satırlar tam (16b).

## Bu dalda düzeltilenler

- Oyun kodu değişmedi. Sürücüye (yalnız Debug) r11 kanıt kareleri için diag akışları eklendi: 14c As/yüzlü kart avı, 17b personel scroll, 26c dekor seçimi, 10b gece-içi karar + 12c/12b zarar raporu gecesi (debug gider ile negatif net), tier gece kareleri öncesi karar temizliği.
- `tools/qa/screenshot_lint.py` profiline yeni zorunlu kare adları eklendi (06b, 13b, 14b, 16b, 25b, 26b, 10b, 12b, 12c, 14c, 17b, 26c) — unexpected-frame WARN'ları kapandı.

## Görsel kapı tablosu (r10 bağımsız → r11, v2)

| Ekran | Ref | r10 bağ. | r11 puan | Sonuç | Bulgular |
|---|---:|---:|---:|---|---|
| 01_mainmenu | R-11 | 3 | 3 | GEÇTİ (WARN f) | Pasif CONTINUE + NO SAVE YET. |
| 09_continue | R-11 | 3 | 3 | GEÇTİ (WARN f) | Etkin CONTINUE; 01'den farklı duruma kanıtlı. |
| 02_character | R-11 | 3 | 3 | GEÇTİ (WARN e,f) | NAME alanı + origin kartları var; "YOU ARE" sol kenara ~4px (BUG-R9-06 devam). |
| 02b_randomize | R-11 | 3 | 3 | GEÇTİ (WARN e,f) | İsim alanı dolu, Dock Rat seçili. |
| 02c_attributes | R-11 | 3 | 3 | GEÇTİ (WARN e,f) | Nitelik denetimleri tam. |
| 03_tutorial | R-18 | 4 | 4 | GEÇTİ | Balon gövde metni var; etiketler kesiksiz. |
| 04_street_scene | R-18 | 4 | 4 | GEÇTİ | Altın PLAY hapı + tooltip tam. |
| 07_hud_goal | R-18 | 3 | 4 | GEÇTİ | 2. gece HUD durumu; 04'ten içerikçe farklı. |
| 03_street_hand | R-13 | 3 | 3 | GEÇTİ (WARN e) | Higher/Lower koyu metinli; 10♠ atlas kartı. |
| 05_minitable_hilo | R-13 | 2 | 2 | KALDI | El öncesi sol çuha boş (içerik zayıf); $10 fişi artık mavi ikonlu. |
| 05b_cheat_bar | R-13 | 3 | 3 | GEÇTİ | Zamanlama çubuğu + SPACE etiketi görünür. |
| 05c_craps | R-13 | 3 | 3 | GEÇTİ | UNDER/OVER kapsülleri okunaklı. |
| 05d_shell | R-13 | 3 | 3 | GEÇTİ (WARN c) | "Pick a cup to lift." ipucu var; temas gölgesi zayıf (BUG-R11-04). |
| 06_street_report | R-09 | 3 | 3 | GEÇTİ (WARN f,g) | Satırlar dolu; grafik tek çubuk (1. gece doğal). |
| 12_report | R-09 | 3 | 3 | GEÇTİ (WARN e,g) | NET +$576 yeşil kart; Total Cash mutabık; arkada sızıntı yok. |
| 12b_report_loss | R-09 | — | 3 | GEÇTİ (WARN g) | NET LOSS −$39,105 kırmızı kart; HUD==Total Cash; Wages satırı yok (BUG-R11-07). |
| 12c_after_decision | R-09 | — | 3 | GEÇTİ | Karar kapanınca rapor açılıyor (kuyruk kanıtı, 10b ile birlikte). |
| 08_citymap | R-04 | 4 | 4 | GEÇTİ (WARN e) | Liderlik+dönüm noktaları tam; footer sıkışık (BUG-R9-08 sürüyor). |
| 08b_citymap_relocate | R-04 | 3 | 3 | GEÇTİ (WARN f) | Tier3 onay kartı tek özet; host/beyaz kare yok. |
| 24_relocate_confirm_t2 | R-04 | 3 | 3 | GEÇTİ (WARN f) | Tier2 onayı tek özet. |
| 09_venue_plan | R-19 | 3 | 3 | GEÇTİ (WARN e) | Panel açık; OPEN NIGHT altın; toast sol sütunda (r9 düzeltmesi sürüyor). |
| 15_placement_ghost | R-19 | 2 | 3 | GEÇTİ (WARN e) | Hayalet ilk geçerli hücrede yeşil ayak-izi çerçevesiyle; ipucu pili görünür. |
| 06_venue_night | R-17 | 3 | 3 | GEÇTİ | Panel kapalı + PLAN düğmesi; öğretici gövde metni dolu (2 satır). |
| 10_venue_night_crowd | R-17 | 3 | 3 | GEÇTİ | Gece sonu kalabalığı masalarda; panel kapalı. |
| 06b_instant_event | R-15 | 2 | 2 | KALDI | EVENT LOG ikon plakası görünür; dünya-uzayı olay pini karede belirgin değil (BUG-R11-03). |
| 13_minigame_roulette | R-21 | 3 | 3 | GEÇTİ | Seçili RED altın vurgulu; SPIN AGAIN. |
| 13b_roulette_multi | R-21 | 3 | 3 | GEÇTİ | LAST NUMBERS 3 satır dolu (22/8/29 BLACK). |
| 14_minigame_blackjack | R-12 | 2 | 3 | GEÇTİ | Yüz kartları atlas pip'leriyle dolu. |
| 14b_blackjack_ten | R-12 | 2 | 3 | GEÇTİ | Dealer açık kartı 10♣; "Dealer: 10 + ?" biçimi doğru. |
| 14c_blackjack_faces | R-12 | — | 3 | GEÇTİ | Dealer A♦ açık; oyuncu K♦+10♣ (You: 20); seçili $25 fişi altın halkalı. |
| 08c_minigame_slot | R-12 | 3 | 3 | GEÇTİ | Kabin+makaralar+paytable tam. |
| 08_minigame | R-13 | 3 | 3 | GEÇTİ | HI-LO MINI-GAME; PLAY AGAIN aktif. |
| 16_wardrobe | R-05 | 3 | 3 | GEÇTİ (WARN kenar) | 7 satır tam; "Quality: Standard" sağ kenara dayanıyor (BUG-R11-09). |
| 16b_wardrobe_scrolled | R-05 | 3 | 3 | GEÇTİ | Alt satırlar (…Sport Watch) tam görünür. |
| 17_staff_panel | R-10 | 3 | 1 | KALDI | (b) 2. aday satırı panel altında kırpık (VP10-06 P0(b) sürüyor). |
| 17b_staff_scrolled | R-10 | — | 3 | GEÇTİ | Scroll ile adaylar/atamalar/kilitli roller tam görünür. |
| 18_ranking | R-04 | 3 | 3 | GEÇTİ (WARN metin) | Canlı değerler dolu; başlık "opens Night 7" ile canlı tablo çelişkisi (BUG-R11-08). |
| 19_decision_card | R-14 | 3 | 3 | GEÇTİ | İllüstrasyon tam; X altın halkalı ~44px; HUD hapları gizli. |
| 10b_night_decision_queue | R-14 | — | 3 | GEÇTİ | Gece-içi karar açıkken rapor yok (kuyruk kanıtı, 12c ile birlikte). |
| 20_newspaper | R-07 | 4 | 4 | GEÇTİ | Tek baskı; foto/alıntı/hava kutusu dolu. |
| 22_cutscene | R-08 | 3 | 3 | GEÇTİ (WARN e) | Portre sahnesi + altyazı + 1/3 göstergesi. |
| 23_save_slots | R-11 | 3 | 3 | GEÇTİ (WARN f) | Ad üstte/meta altta; Load krem/Delete kırmızı. |
| 25_tier2_night | R-16 | 3 | 3 | GEÇTİ | Panel kapalı + PLAN düğmesi; mor zemin dokusu. |
| 25b_tier2_plan | R-16 | 3 | 3 | GEÇTİ | Tier2 plan açık kare; OPEN NIGHT altın. |
| 26_tier3_night | R-20 | 3 | 3 | GEÇTİ | Panel kapalı; kırmızı salon + kalabalık masalarda. |
| 26b_tier3_plan | R-20 | 3 | 3 | GEÇTİ (WARN g) | DECOR sekmesi: tema önizlemesi + dekor kartları. |
| 26c_tier3_decor_selected | R-20 | — | 3 | GEÇTİ (WARN g) | Chandelier seçili (altın çerçeve) + yerleştirme ipucu pili; DECOR ikonları daha büyük. |
| 27_settings | R-11 | 3 | 3 | GEÇTİ (WARN f) | Seçili çözünürlük altın dolgu. |

**Ortalama: 145 / 48 = 3,02** (r10 bağımsız 2,98/42). **GEÇTİ: 45/48** (kalan: 05, 06b, 17). (e)/(f) WARN'ları v2'de kapıyı kapatmıyor; puanlara yansıtıldı.

## VP10 kapanış tablosu

| VP10 | Konu | Durum (r11 kanıtı) |
|---|---|---|
| VP10-01 | Karar raporun üstüne biniyor | **AÇIK** — run-1 12_report karesinde karar raporun üstündeydi (BUG-R11-01); run-3'te kuyruk doğru çalıştı (10b→12c) ama yarış koşulu sürüyor. |
| VP10-02 | Öğretici gövdesi çizilmiyor | **KAPANDI** — balon gövde metinleri tüm karelerde dolu (maxVisibleLines düzeltmesi). |
| VP10-03 | Toast stale/dedup | **KISMEN** — ham ID ve stale satır yok; aynı mesaj tekrarı (dedup) hâlâ yok (BUG-R11-02). |
| VP10-04 | 05 boş çuha + ipucu yok | **KISMEN** — 05b/05c/05d'de iskelet+ipucu var; 05 el-öncesi sol çuha hâlâ boş baskın (puan 2). |
| VP10-05 | 06b dünya pini yok | **KISMEN** — EVENT LOG ikon plakası görünür; dünya-uzayı pin karede belirgin değil (BUG-R11-03). |
| VP10-06 | 17 2. aday kırpık | **AÇIK** — varsayılan görünümde kırpık sürüyor (17); scroll tam gösteriyor (17b). (b) P0. |
| VP10-07 | Yüz/As boş krem + Dealer:05 | **KAPANDI** — atlas pip yüzleri (14c: A♦, K♦, 10♣); "Dealer: A + ?" biçimi doğru. |
| VP10-08 | 16 Quality kesik (b) | **KISMEN** — sağ iç pay iyileşti; metin hâlâ kenara dayanıyor (BUG-R11-09). |
| VP10-09 | 26b TH monogramı/minik ikon | **KISMEN** — tema önizleme kartı + büyük dekor ikonları (26c); sahneye yerleştirilmiş dekor yok. |
| VP10-10 | Ranking başlık çelişkisi | **AÇIK** — canlı değerler var ama başlık hâlâ "opens on Night 7" (BUG-R11-08). |
| VP10-11 | NAME/origin yok | **KAPANDI** — isim alanı + 3 köken kartı (02/02b/02c). |
| VP10-12 | Karar X küçük/koyukutu | **KAPANDI** — X altın halkalı belirgin ~44px (19/10b). |
| VP10-13 | Hayalet oda dışı/geçerlilik | **KAPANDI** — ilk geçerli hücrede yeşil ayak-izi çerçevesi + ipucu pili (15). |
| VP10-14 | Shell gölgesi yok | **AÇIK** — 05d kupalarında temas gölgesi hâlâ yok (BUG-R11-04). |
| VP10-15 | Mini masa iskeleti seyrek | **KISMEN** — 05b barı, 05c kapsüller, 05d ipucu dolu; 05 el-öncesi iskelet zayıf. |
| VP10-16 | Seçili fiş/SPIN vurgusu | **KISMEN** — seçili fiş altın halkalı (14c $25), SPIN AGAIN kapsülü var (13b); alt bant koyu şerit sürüyor. |
| VP10-17 | Kalabalık/dekor yokluğu | **KISMEN** — kalabalık 10–13 figür, oturanlar var; bar/avize oyun sahnesinde hâlâ seçilmiyor. |
| VP10-18 | Sokak öğretici gövdesiz + PLAY hapı | **KAPANDI** — gövde metinleri dolu; PLAY hapı var (04). |
| VP10-19 | Piyasa juice'u (P2) | **AÇIK** — kazanç anı uçan etiket/parçacık kanıtı yok. |
| VP10-20 | Rapor seyrek kolonlar | **KISMEN** — 12 satırları dolu; 12b'de Wages satırı kayıp (BUG-R11-07), grafik geçmişi seyrek. |
| VP10-21 | 08b/24 sağ boş bant (P2) | **KISMEN** — modal merkezde, sağda karartılmış harita (tasarım). |
| VP10-22 | Anlatı cila (P2) | **KISMEN** — cutscene portre sahnesi var; konuşmacı isim kutusu hâlâ yok. |
| VP10-23 | Ayarlar onay dili (P2) | **KISMEN** — seçili çözünürlük altın; onay kutusu dili (boş kare vs yeşil daire) sürüyor. |
| VP10-24 | PLAN hover/etki çipleri (P2) | **AÇIK** — hover/etki çipi kanıtı yok. |
| VP10-25 | Sokak prop/etiket dili (P2) | **KISMEN** — etiketler kompakt, PLAY hapı var; high-card lamp işareti küçük. |
| VP10-26 | Duvar arkası yarı saydam chibi (P2) | **KISMEN** — 25'te duvar arkası figürler yarı saydam sızıyor (show-through davranışı sürüyor). |

## Lint özeti

**48 kare | ERROR=34 | WARN=5 | eksik=0 | duplicate çift=17.** ERROR'ların tamamı aynı sahne durum çiftleri (02 adımları ×3, sokak üçlüsü ×3, rapor üçlüsü ×3, blackjack üçlüsü ×3, rulet çifti, gardırop çifti, 06b~10, 08b~24, 03hand~05b); E6/saf beyaz/siyah/düz ERROR yok. WARN: 5 aşırı pozlama (yalnız PLAN-açık kareler 09/15/25b/26b/26c). Gerekçeler `docs/qa/SCREENSHOT_LINT_r11.md` ekinde.

## Yeni bug'lar (BUG-R11)

| ID | Ciddiyet | Ekran | Kanıt | Kök neden | Dosya | Durum |
|---|---|---|---|---|---|---|
| BUG-R11-01 | major | 12_report (run-1) | Karar kartı ("Table Fight") END OF NIGHT raporunun üstünde açıldı (run-1 karesi; run-3'te kuyruk doğru çalıştı: 10b→12c) | Gece-sonu karar spawn'ı rapor modalıyla yarışıyor; tek kuyruk bu yarışı engellemiyor | EventManager karar zamanlaması / DecisionEventCard + NightReportPanel z-sırası | Açık (VP10-01 devamı) |
| BUG-R11-02 | minor | 09/25b/26c | Aynı placement mesajı toast'ta tekrar basılıyor | Toast kuyruğunda dedup yok | `UI/ToastView.cs` | Açık |
| BUG-R11-03 | minor | 06b | EVENT LOG ikon plakası var; dünya-uzayı olay pini karede belirgin değil | Pin sprite/ölçek/konum | `InstantEventBar.cs` | Açık |
| BUG-R11-04 | minor | 05d | Kupaların altında temas gölgesi yok | Gölge sprite'ı eklenmemiş | `StreetMiniTableView.cs` | Açık |
| BUG-R11-05 | minor | 17 | 2. aday satırı varsayılan görünümde panel altında kırpık (17b scroll tam gösteriyor) | Aday viewport yüksekliği / snap davranışı | `UI/Staff/StaffPanel.cs` | Açık (VP10-06 (b)) |
| BUG-R11-06 | minor | 26b/26c | DECOR ikonları küçük (avize ~30px 26b'de; 26c'de büyüdü); Neon Sign ikonu eğik levha | Katalog ikon reframe (DECOR) | item sprite'ları / `SceneBuilder.Build.cs` | Açık (kısmi iyileşme) |
| BUG-R11-07 | minor | 12b | Expenses'ta Wages satırı yok (diğer gecelerde var); debug gideri "Other cash" altında | Maaş gideri satırının rapor şemasında koşullu basılması | `NightReportPanel.cs` / gider kaynakları | Açık |
| BUG-R11-08 | minor | 18 | Başlık "First ranking table opens on Night 7" canlı değer tablosunun üstünde | Boş-durum metni canlı veriyle güncellenmemiş | `RankingPanel.cs` | Açık |
| BUG-R11-09 | minor | 16 | "Quality: Standard" metni panelin sağ iç kenarına dayanıyor | Sağ iç pay yetersiz | `WardrobeShopPanel.cs` yerleşimi | Açık |
| BUG-R11-10 | minor | (sürücü) | Slot-load tıklamasında coroutine MissingReferenceException ile ölüyor (her koşu) | Unload sırasında yok edilmiş host erişimi | `Debug/AutoPlaySmokeDriver.cs` | Açık (harness) |

Önceki turlardan sarkanlar: BUG-R9-06 (02 "YOU ARE" kenar payı), BUG-R9-08 (08 footer sıkışıklığı), BUG-R9-09 (krem sekme ±8 E6 bandı — r11'de ±8 ölçümde de bileşen kalmadı, kapandı sayılır).

## Ekonomi gözlemi (ayar yapılmadı)

- Sokak organik (run-3): $200 → 1. gece sonunda **$317** (gece içi $500 aşıldı, final $317; reached500=True ile tek gecede bitti) — debug hile akışı dahil dürüst el akışı.
- Tier1 ilk mekân gecesi (diag 4 masa): $1.440 → **net +$492** (koşular: +$75/+$473/+$576/+384 varyans).
- Zarar gecesi (debug gider −$40.000 ile): NET LOSS −$39,105 (kasa −$9,105) — rapor mutabakatı tutarlı.
- Tier2 debug gecesi: **net −$6,758** (olumsuz gece; olay/gider varyansı). Tier3 debug gecesi: **net +$448**.

## Ekran görüntüleri (tek cümle)

| Dosya | Not |
|---|---|
| `01_mainmenu.png` | Kayıtsız menü: pasif CONTINUE + NO SAVE YET. |
| `09_continue.png` | Kayıtlı dönüş: CONTINUE etkin. |
| `02_character.png` | NAME alanı "Lucky Tony" + CHOOSE ORIGIN kartları (Dock Rat seçili). |
| `02b_randomize.png` | Randomize karakter; isim/origin alanları dolu. |
| `02c_attributes.png` | Nitelik denetimleri + origin seçimi görünür. |
| `03_tutorial.png` | Öğretici ilk adım; balon gövde metni dolu. |
| `04_street_scene.png` | Hi-Lo tooltip + altın PLAY hapı; çakışma yok. |
| `07_hud_goal.png` | 2. gece HUD durumu (farklı kasa/hedef). |
| `03_street_hand.png` | 10♠ atlas kartı; Higher/Lower koyu metinli kapsüller. |
| `05_street_minitable_hilo.png` | El öncesi masa; sol çuha boş baskın. |
| `05b_cheat_bar.png` | Zamanlama çubuğu + SPACE etiketi. |
| `05c_craps.png` | UNDER/OVER kapsülleri + Roll dice. |
| `05d_shell.png` | 3 kupa + "Pick a cup to lift." ipucu (gölge yok). |
| `06_street_report.png` | Sokak raporu: satırlar dolu, grafik tek çubuk (1. gece). |
| `06_venue_night.png` | Gece: PLAN kapalı + PLAN düğmesi; öğretici gövde metni dolu. |
| `06b_instant_event.png` | EVENT LOG "Burst Pipe" ikon plakası görünür; dünya pini belirsiz. |
| `10_venue_night_crowd.png` | Gece sonu kalabalığı masalarda; panel kapalı. |
| `12_report.png` | NET +$576 yeşil kart; Total Cash mutabık; arkada sızıntı yok. |
| `12b_report_loss.png` | NET LOSS −$39,105 kırmızı kart; HUD==Total Cash. |
| `12c_after_decision.png` | Karar sonrası rapor: karar kapanınca rapor açılıyor (kuyruk kanıtı). |
| `08_citymap.png` | Harbor dioraması + liderlik + dönüm noktaları tam. |
| `08b_citymap_relocate.png` | Tier3 taşınma onayı tek özet. |
| `24_relocate_confirm_t2.png` | Tier2 taşınma onayı tek özet. |
| `08c_minigame_slot.png` | Slot kabin+makaralar+paytable tam. |
| `08_minigame.png` | Host Hi-Lo: atlas kartı + PLAY AGAIN. |
| `13_minigame_roulette.png` | Rulet: seçili RED altın vurgulu, tek LAST NUMBERS kaydı. |
| `13b_roulette_multi.png` | LAST NUMBERS 3 satır dolu; SPIN AGAIN aktif. |
| `14_minigame_blackjack.png` | Blackjack temel el: atlas kartları net. |
| `14b_blackjack_ten.png` | Dealer açık kartı 10♣ ("Dealer: 10 + ?"). |
| `14c_blackjack_faces.png` | Dealer A♦ açık; oyuncu K♦+10♣ (20); seçili fiş halkalı. |
| `09_venue_plan.png` | PLAN açık: OPEN NIGHT altın, ikonlar büyük, toast solda. |
| `15_placement_ghost.png` | Yeşil ayak-izi çerçevesi ilk geçerli hücrede + ipucu pili. |
| `16_wardrobe.png` | 7 satır tam; Quality metni sağ kenara dayanıyor. |
| `16b_wardrobe_scrolled.png` | Kaydırılmış alt satırlar tam. |
| `17_staff_panel.png` | 3 personel + 10-seg barlar; 2. aday altta kırpık. |
| `17b_staff_scrolled.png` | Scroll ile adaylar/atamalar/kilitli roller tam görünür. |
| `18_ranking.png` | Canlı değer tablosu dolu; başlık metni eski ("opens Night 7"). |
| `19_decision_card.png` | Bouncer illüstrasyonu tam; X belirgin; HUD hapları gizli. |
| `10b_night_decision_queue.png` | Gece-içi karar (Commissioner): rapor henüz yok (kuyruk kanıtı). |
| `20_newspaper.png` | Tek baskı gazete; foto/alıntı/hava kutusu dolu. |
| `22_cutscene.png` | Ara sahne portresi + altyazı + 1/3 göstergesi. |
| `23_save_slots.png` | Ad üstte/meta altta; Load krem/Delete kırmızı. |
| `25_tier2_night.png` | Tier2 gece: panel kapalı + PLAN düğmesi; mor zemin. |
| `25b_tier2_plan.png` | Tier2 plan açık kare. |
| `26_tier3_night.png` | Tier3 gece: panel kapalı; kalabalık masalarda. |
| `26b_tier3_plan.png` | Tier3 DECOR sekmesi: tema önizleme kartı + dekor ikonları. |
| `26c_tier3_decor_selected.png` | Chandelier seçili (altın çerçeve) + yerleştirme ipucu pili. |
| `27_settings.png` | Seçili çözünürlük altın dolgu ile seçiliyor. |

## Windows build

- Menü: `House Edge/Build/Windows (Release)`.
- Sonuç: **Succeeded**, hata 0, uyarı 73, 61,6 sn, 498,3 MB.
- Sürüm: 0.1.104. Zip: `Builds/Windows/HouseEdge_v0.1.104_win64.zip` (87.934.261 bayt). Exe çalıştırılmadı.

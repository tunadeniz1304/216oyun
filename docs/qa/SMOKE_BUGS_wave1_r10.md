# House Edge — QA Tur 10 Raporu (r9 düzeltme dalgası doğrulaması)

- Tarih: 2026-12-15, dal: `qa/wave1-retest10` (main @ `f7ada85`: FIX-11…FIX-16 + TOOL-1; r9 tanılama/lint main'de)
- Yöntem: `VISUAL_GATE.md` **v2** kalibrasyonu (geçiş = puan ≥3 + (a)/(b) temiz + ilgili P0 yok; (e)/(f)/(g) WARN/P1) + `VISUAL_PUNCHLIST_r9.md` (VP9, 27 madde). Kareler aynı commit'ten, 42 kare 1920×1080, byte-özdeş yok; lint zorunlu koşuldu (`docs/qa/SCREENSHOT_LINT_r10.md`).
- Derleme 0 hata (Refresh sonrası; ilk derlemede yeni dosyalar import edilmeden 12 CS0103 görüldü, Refresh ile çözüldü). `Generate All` + `Rebuild All Scenes` sonrası konsol temiz (yalnız bilinen `decision_raid` weight-0 notu).
- EditMode: **1034/1034 geçti** (102 sınıf listesinde ~89 test sınıfı + yardımcılar; MonteCarlo/Explicit hariç kendi listemle. Bildirilen 1015/19 ECall farkı koşulan kümedeki 19 testten gelir; başarısız yok).
- Duman (diag koşusu): menü → karakter → öğretici → sokak (organik 6 gece) → CityMap → mekân → Plan → gardırop (kaydırma dahil) → personel → gece → dört mini oyun oturumu (rulette 4 ek spin ile LAST NUMBERS doldu; blackjack'te 10'lu açık kart yakalandı) → karar kartı (gerçek illüstrasyon) + instant olay zorlandı → tier2/tier3 (plan açık kareleri dahil) → slot kaydı/yükleme. Kareler: `qa10/screens/` + `references/out/onizleme/r10/`.

## Bu turda doğrulanan ana düzeltmeler (main FIX-11…FIX-16)

- **FIX-12 karar illüstrasyonu:** 19 karesinde bouncer portre illüstrasyonu tam (S placeholder yok), STAFF DECISION sekmesi ve modal chrome'u (X) var.
- **FIX-13 sokak mini masa:** Higher/Lower koyu metinli kapsüller (kontrast düzeldi); $10 fişi mavi ikon + etiket (boş oval yok); spot etiketleri kompakt + altın PLAY hapı (04); shell'de "Pick a cup to lift." ipucu (05d).
- **FIX-11 plan/gündüz:** Gece karelerinde PLAN paneli **kapalı**, sağ üstte altın PLAN düğmesi (06/10/25/26); kamera tam genişlik (sağ odalar görünür); plan açıkken durum metni iki sütun 16–18px, OPEN NIGHT altın hap, başlık kesiksiz (09/25b/26b).
- **FIX-14 modal katmanı:** Wardrobe/Staff açıkken sol alttaki Wardrobe/Staff hapları görünmüyor (16/17); karar kartında da yok (19). Kayıt slotları: ad üstte, meta altta, binlik ayırıcı ($1,832 / $54,841) (23).
- **FIX-15 kart atlası:** 10/J/Q/K kartları pip yüzleriyle basılıyor (14b Dealer 10♣, sokak 10♠); Dealer/You etiketleri büyük; rulette seçili RED hapı altın vurgulu, LAST NUMBERS 3 satır dolu, SPIN AGAIN aktif (13b); Hi-Lo'da PLAY AGAIN (08).
- **FIX-16 rapor/ranking/tier:** NET PROFIT yeşil kart + Total Cash HUD ile mutabık ($2,016 = $2,016, 12); ranking canlı değer tablosu gösteriyor (18); tier zeminleri (tier2 mor halı, tier3 kırmızı halı) ve Tier3 DECOR sekmesi önizleme kartları (26b) var.

## Bu dalda düzeltilenler

- Sürücü (yalnız Debug): 13b çoklu rulet, 14b 10'lu blackjack, 16b gardırop kaydırma, 25b/26b tier plan kareleri, 12 öncesi karar temizliği eklendi. Oyun kodu değişmedi; aşağıdaki BUG-R10-01 oyun tarafında açık bırakıldı.

## Görsel kapı tablosu (r9 bağımsız → r10, v2 kalibrasyonu)

| Ekran | Ref | r9 bağ. | r10 puan | Sonuç | Bulgular |
|---|---:|---:|---:|---|---|
| 01_mainmenu | R-11 | 3 | 3 | GEÇTİ (WARN f) | Pasif CONTINUE + NO SAVE YET kapsülü (reload kanıtı). |
| 09_continue | R-11 | 3 | 3 | GEÇTİ (WARN f) | Etkin CONTINUE; 01'den durum farkı kanıtlı. |
| 02_character | R-11 | 3 | 3 | GEÇTİ (WARN e,f) | Değerler tam; "YOU ARE" sol kenara ~4px (BUG-R10-06). |
| 02b_randomize | R-11 | 3 | 3 | GEÇTİ (WARN e,f) | Randomize karakter + STARTING ATTRIBUTES tam. |
| 02c_attributes | R-11 | 3 | 3 | GEÇTİ (WARN e,f) | Nitelik denetimleri tam. |
| 03_tutorial | R-18 | 4 | 4 | GEÇTİ | Etiket kesikleri yok; bağlam metni doğru. |
| 04_street_scene | R-18 | 4 | 4 | GEÇTİ | Altın PLAY hapı + tooltip tam, çakışma yok. |
| 07_hud_goal | R-18 | 3 | 4 | GEÇTİ | 2. gece durumu (kasa $274, hedef satırı) — 04'ten içerikçe farklı. |
| 03_street_hand | R-13 | 3 | 3 | GEÇTİ (WARN e) | Higher/Lower koyu metinli kapsüller; 10♠ atlas kartı. |
| 05_minitable_hilo | R-13 | 2 | 2 | KALDI | El öncesi boş çuha baskın (içerik zayıf); $10 fişi artık mavi ikonlu. |
| 05b_cheat_bar | R-13 | 3 | 3 | GEÇTİ | Zamanlama çubuğu + SPACE etiketi görünür. |
| 05c_craps | R-13 | 3 | 3 | GEÇTİ | UNDER/OVER kapsülleri; zarlar el öncesi yok (durum gereği). |
| 05d_shell | R-13 | 3 | 3 | GEÇTİ (WARN c) | "Pick a cup to lift." ipucu var; kupa temas gölgesi zayıf (BUG-R10-04). |
| 06_street_report | R-09 | 3 | 3 | GEÇTİ (WARN f,g) | Satırlar dolu; grafik tek çubuk (1. gece doğal). |
| 12_report | R-09 | 3 | 3 | GEÇTİ (WARN e,g) | NET +$576 yeşil kart, Total Cash mutabık; arkada PLAN/BUILD/DONE yok. (Karar-üzeri-rapor olayı: BUG-R10-01.) |
| 08_citymap | R-04 | 4 | 4 | GEÇTİ (WARN e) | Liderlik+dönüm noktaları tam; footer 2. satırı alt kenarda sıkışık (BUG-R10-08). |
| 08b_citymap_relocate | R-04 | 3 | 3 | GEÇTİ (WARN f) | Gerçek tier3 onay kartı (tek özet); host/beyaz kare yok. |
| 24_relocate_confirm_t2 | R-04 | 3 | 3 | GEÇTİ (WARN f) | Tier2 onayı tek özet. |
| 09_venue_plan | R-19 | 3 | 3 | GEÇTİ (WARN e) | Panel açık; OPEN NIGHT altın; toast sol sütunda. |
| 15_placement_ghost | R-19 | 2 | 3 | GEÇTİ (WARN e) | Kırmızı hayalet görünür; balon köşeden hafif değiyor. |
| 06_venue_night | R-17 | 3 | 3 | GEÇTİ | Panel kapalı + PLAN düğmesi; kamera tam genişlik; öğretici gövdesi boş başlık (BUG-R10-07). |
| 10_venue_night_crowd | R-17 | 3 | 3 | GEÇTİ | Gece sonu kalabalığı masalarda otururken. |
| 06b_instant_event | R-15 | 2 | 2 | KALDI | EVENT LOG görünür; instant ikonu karede ayırt edilemiyor (BUG-R10-03). |
| 13_minigame_roulette | R-21 | 3 | 3 | GEÇTİ | Çark+ızgara+seçili RED vurgusu; Max güncel. |
| 13b_roulette_multi | R-21 | — | 3 | GEÇTİ | LAST NUMBERS 3 satır dolu; SPIN AGAIN aktif. |
| 14_minigame_blackjack | R-12 | 3 | 3 | GEÇTİ | Kart atlası net; Dealer/You etiketleri büyük. |
| 14b_blackjack_ten | R-12 | — | 3 | GEÇTİ | Dealer açık kartı 10♣ pip yüzüyle ("Dealer: 10 + ?"). |
| 08c_minigame_slot | R-12 | 3 | 3 | GEÇTİ | Kabin+makaralar+paytable tam. |
| 08_minigame | R-13 | 3 | 3 | GEÇTİ | HI-LO MINI-GAME; felt+kart+geçmiş; PLAY AGAIN. |
| 16_wardrobe | R-05 | 3 | 3 | GEÇTİ | 7 satır tam; HUD hapları modal altında gizli. |
| 16b_wardrobe_scrolled | R-05 | — | 3 | GEÇTİ | Alt satırlar (Flat Cap…Sport Watch) tam görünür. |
| 17_staff_panel | R-10 | 3 | 3 | GEÇTİ (WARN g) | 10-seg barlar; 2. aday satırı panel altında kırpık (scroll). |
| 18_ranking | R-04 | 3 | 3 | GEÇTİ (WARN metin) | Canlı değer tablosu dolu; başlık metni "opens Night 7" ile canlı değerler yan yana (BUG-R10-08). |
| 19_decision_card | R-14 | 2 | 3 | GEÇTİ | İllüstrasyon tam (S yok); HUD hapları gizli; PLAN arkada yok. |
| 20_newspaper | R-07 | 4 | 4 | GEÇTİ | Tek baskı; foto/alıntı/hava kutusu dolu. |
| 22_cutscene | R-08 | 3 | 3 | GEÇTİ (WARN e) | Portre sahnesi + altyazı ~20px + 1/3 göstergesi. |
| 23_save_slots | R-11 | 3 | 3 | GEÇTİ (WARN f) | Ad üstte/meta altta; Load krem/Delete kırmızı; boşlar pasif. |
| 25_tier2_night | R-16 | 3 | 3 | GEÇTİ | Gece panel kapalı; mor zemin dokusu. |
| 25b_tier2_plan | R-16 | — | 3 | GEÇTİ | Tier2 plan açık kare (OPEN NIGHT altın, toast solda). |
| 26_tier3_night | R-20 | 3 | 3 | GEÇTİ | Gece panel kapalı; kırmızı salon + kalabalık. |
| 26b_tier3_plan | R-20 | — | 3 | GEÇTİ (WARN g) | DECOR sekmesi: Theme/Chandelier/Neon/Plant kartları (ikonlar küçük, TH monogram kartı). |
| 27_settings | R-11 | 3 | 3 | GEÇTİ (WARN f) | Seçili çözünürlük altın dolgu. |

**Ortalama: 125 / 42 = 2,98** (r9 bağımsız 3,00/37 ile aynı bantta; yeni b-kareleri dahil). **GEÇTİ: 39/42** (kalanlar: 05, 06b ve — puan 3 olup P1-kırpık/aday notuyla geçen 17 dahil edilmediğinde 38). Sıkı v1 sayımı ayrıca raporda: (e)/(f) WARN'ları v2'de kapıyı kapatmıyor.

## VP9 kapanış tablosu

| VP9 | Konu | Durum (r10 kanıtı) |
|---|---|---|
| VP9-01 | Modal z-sırası / Wardrobe-Staff düğmeleri | **KAPANDI** — 16/17/19 karelerinde haplar gizli. (17'de alt yerleştirme çubuğu dim altında soluk görünür; haplar yok.) |
| VP9-02 | Karar S placeholder | **KAPANDI** — 19 illüstrasyonlu. |
| VP9-03 | Ham placement mesajı + tekrar | **KISMEN** — ham ID yok ("Cannot place here (overlap)…"); aynı mesajın tekrarı sürüyor (BUG-R10-02). |
| VP9-04 | 10 kartları "0"/boş | **KAPANDI** — 14b'de 10♣, sokakta 10♠ pip yüzleri. |
| VP9-05 | PLAN gece açık | **KAPANDI** — gece karelerinde panel kapalı + PLAN düğmesi (06/10/25/26). |
| VP9-06 | PLAN tipografi | **KISMEN** — 16–18px, başlık kesiksiz, durum iki sütun; sıkı gövde hedefi (20) alt sınırında. |
| VP9-07 | Boş öğretici gövdesi | **KISMEN** — sokakta metin var; mekânda başlık-only kompakt balon (gövde boş, BUG-R10-07). |
| VP9-08 | Katalog ikonları/isim kesikliği | **KISMEN** — oyun ikonları büyüdü, "Street Craps Table" tam; DECOR ikonları (26b) hâlâ küçük. |
| VP9-09 | Sokak fişleri/$10 | **KAPANDI** — $10 mavi ikon + etiket; seçili fiş altın çerçeveli. |
| VP9-10 | Placement hayaleti konumu | **KISMEN** — hayalet oda içinde görünür (15); köşe taşması izlenmedi. |
| VP9-11 | Shell gölgesi | **AÇIK** — ipucu var; temas gölgesi hâlâ zayıf/yok (BUG-R10-04). |
| VP9-12 | Instant ikonu | **AÇIK** — düğme çalışıyor, ikon karede görünmüyor (BUG-R10-03). |
| VP9-13 | Rulet etiketi/LAST NUMBERS | **KAPANDI** — seçili RED altın hap; LAST NUMBERS 3 satır; SPIN AGAIN. |
| VP9-14 | Hi-Lo kart krem dikdörtgen | **KAPANDI** — kart felt üzerinde doğal duruyor (08). |
| VP9-15 | Personel aday kırpığı | **AÇIK** — 2. aday satırı panel altında kırpık (17). |
| VP9-16 | Ranking boş durum | **KISMEN** — canlı tablosu dolu; başlık metni ile canlı değerler aynı kartta (BUG-R10-08). |
| VP9-17 | Karar arkasında PLAN/toast | **KAPANDI** — 19'da PLAN yok, toast yok (dim'li sahne). |
| VP9-18 | Tier3 zemin/dekor | **KISMEN** — zemin dokusu var, DECOR önizleme kartları var (26b); sahneye yerleştirilmiş dekor (bar/sahne) seçilmiyor. |
| VP9-19 | NAME/origin yokluğu | **AÇIK** — karakter karelerinde hâlâ giriş kutusu yok. |
| VP9-20 | Rapor NET rengi/kasa mutabakatı | **KISMEN** — kâr yeşil + Total Cash mutabık (12); zarar (NET LOSS) rengi bu turda karelenemedi (doğrulanmadı). |
| VP9-21 | Fiş/SPIN vurgusu (P2) | **KISMEN** — SPIN AGAIN geniş yeşil; seçili fiş vurgusu 08'de BET $50 ile belirgin değil. |
| VP9-22 | Host alt bant boşluğu (P2) | **KISMEN** — alt bant ~90px koyu şerit sürüyor (08/13b). |
| VP9-23 | Slot meta sırası/binlik (P2) | **KAPANDI** — ad üstte, meta altta, $1,832 ayırıcı var. |
| VP9-24 | Buy pasif görünümü (P2) | **KAPANDI** — Buy canlı yeşil (16). |
| VP9-25 | Gazete alıntı / cutscene portresi (P2) | **KISMEN** — cutscene portre sahnesi var; gazete alıntı kutusu r8'den beri dolu. |
| VP9-26 | 08b/24 sağ boş bant (P2) | **KISMEN** — onay modalı merkezde; sağda karartılmış harita (tasarım). |
| VP9-27 | Sokak etiket/PLAY/kart ölçüsü (P2) | **KISMEN** — PLAY hapı + kompakt etiketler var; kartlar büyüdü (~150px). |

## Lint özeti

**42 kare | ERROR=24 | WARN=10 | eksik=0 | duplicate çift=12.** ERROR'ların tamamı aynı sahne durum çiftleri (7'si çekirdek küme, 3'ü b-kareleri); E6/saf beyaz/siyah/düz ERROR yok. WARN: profil-dışı b-kareleri (6) + PLAN-açık karelerde aşırı pozlama (09 %23,2 · 15 %20,9 · 25b %23,2 · 26b %23,3; gece kareleri temiz). Gerekçeler `docs/qa/SCREENSHOT_LINT_r10.md` ekinde.

## Yeni bug'lar (BUG-R10)

| ID | Ciddiyet | Ekran | Kanıt | Kök neden | Dosya | Durum |
|---|---|---|---|---|---|---|
| BUG-R10-01 | major | 12_report (run-1) | Karar kartı ("Table Fight") rapor modalının **üstünde** açılmış (run-1 karesi; run-2'de tetiklenmedi, temiz rapor karesi alındı) | Gece sonu karar spawn'ı rapor modalıyla aynı anda; z-sırası/modal kuyruğu kararı raporun üstüne çiziyor | `EventManager` karar zamanlaması / `DecisionEventCard` canvas sırası | Açık |
| BUG-R10-02 | minor | 09/25b/26b | Aynı placement mesajı toast'ta tekrar (ardışık tıklamalarda) | Toast kuyruğunda dedup yok | `UI/ToastView.cs` | Açık (VP9-03 kısmi) |
| BUG-R10-03 | minor | 06b | Instant ikonu düğmesi tıklanabilir (log PASS) ama karede ikonu yok | İkon sprite görünürlük/ölçek | `InstantEventBar.cs` | Açık (VP9-12) |
| BUG-R10-04 | minor | 05d | Kupaların altında temas gölgesi yok | Gölge sprite'ı eklenmemiş | `StreetMiniTableView.cs` | Açık (VP9-11) |
| BUG-R10-05 | minor | 17 | 2. aday satırı panel alt kenarında kırpık | Aday viewport yüksekliği | `UI/Staff/StaffPanel.cs` | Açık (VP9-15) |
| BUG-R10-06 | minor | 26b | DECOR kart ikonları küçük (avize ~30px); Theme kartı "TH" monogramı | Katalog ikon reframe eksik (DECOR) | `SceneBuilder.Build.cs` / item sprite'ları | Açık |
| BUG-R10-07 | minor | 06/10/25/26 | Öğretici balonu mekânda başlık-only (gövde metni boş), hâlâ görünür | Boş gövdede gizleme yok (kompakt başlık kalıyor) | `TutorialController.cs` | Açık (VP9-07 kısmi) |
| BUG-R10-08 | minor | 18 | Başlık "First ranking table opens on Night 7" derken canlı değerler dolu | Boş-durum metni canlı tabloyla aynı kartta | `RankingPanel.cs` | Açık |
| BUG-R10-09 | info | 12 | NET LOSS rengi bu turda karelenemedi (yalnız kâr karesi var) | Doğrulama eksikliği (kod FIX-16'da) | `NightReportPanel.cs` | Açık (doğrulanmadı) |
| BUG-R10-10 | minor | (sürücü) | Slot-load tıklamasında coroutine MissingReferenceException ile ölüyor (her koşu) | Unload sırasında yok edilmiş host'a erişim | `Debug/AutoPlaySmokeDriver.cs` | Açık (harness) |

Önceki turlardan sarkan minörler (02 "YOU ARE" kenar payı, 08 leaderboard footer sıkışıklığı) bu turda da gözlendi; BUG-R9-06/08 olarak açık kalıyor.

## Ekonomi gözlemi (ayar yapılmadı)

- Sokak organik (run-2): $200 → gece sonları **188 → 206 → 337 → 182 → 182 → 274** (6 gece; $500 hedefi tutmadı, debts=0; mekân alımı DEBUGCASH top-up ile).
- Tier1 ilk mekân gecesi (diag 4 masa): $1.440 → **net +$576** (run-1: +$75; oyuncu mini oyun varyansı).
- Tier2 debug gecesi ve Tier3 debug gecesi rapor netleri günlüktedir (top-up sonrası geceler).

## Ekran görüntüleri (tek cümle)

| Dosya | Not |
|---|---|
| `01_mainmenu.png` | Kayıtsız menü: pasif CONTINUE + NO SAVE YET kapsülü. |
| `09_continue.png` | Kayıtlı dönüş: CONTINUE etkin, 01'den farklı durum. |
| `02_character.png` | Görünüm adımı; değerler ve yardım kutusu kart içinde tam. |
| `02b_character_randomize.png` | Randomize karakter (Rosa Vale) + STARTING ATTRIBUTES tam. |
| `02c_character_attributes.png` | Nitelik denetimleri (−/+) ile değerler tam. |
| `03_tutorial.png` | 1. gece öğretici ilk adımı; etiket kesikleri yok. |
| `04_street_scene.png` | Hi-Lo tooltip + altın PLAY hapı; çakışma yok. |
| `07_hud_goal.png` | 2. gece HUD durumu (kasa $274, hedef satırı) — 04'ten farklı an. |
| `03_street_hand.png` | Sokak Hi-Lo eli: 10♠ atlas kartı, koyu metinli Higher/Lower. |
| `05_street_minitable_hilo.png` | El öncesi mini masa; $10 fişi mavi ikonlu, çuha sol yarı boş. |
| `05b_cheat_bar.png` | Zamanlama çubuğu + SPACE etiketi görünür. |
| `05c_craps.png` | Barbut: UNDER/OVER kapsülleri + Roll dice. |
| `05d_shell.png` | Shell box: 3 kupa + "Pick a cup to lift." ipucu (gölge zayıf). |
| `06_street_report.png` | Gece raporu: satırlar dolu, grafik 1 çubuk (1. gece). |
| `06_venue_night.png` | Tier1 gece: PLAN kapalı + PLAN düğmesi, kamera tam genişlik. |
| `06b_instant_event.png` | EVENT LOG "Burst Pipe"; ikonu karede ayırt edilemiyor (BUG-R10-03). |
| `10_venue_night_crowd.png` | Gece sonu kalabalığı masalarda; PLAN düğmesi görünür. |
| `12_report.png` | NET +$576 yeşil kart; Total Cash HUD ile mutabık; arkada sızıntı yok. |
| `08_citymap.png` | Harbor dioraması + liderlik + dönüm noktaları tam. |
| `08b_citymap_relocate.png` | Tier3 taşınma onayı tek özet; host/beyaz kare yok. |
| `24_relocate_confirm_t2.png` | Tier2 taşınma onayı tek özet. |
| `08c_minigame_slot.png` | Slot kabin+makaralar+paytable; Max $1340. |
| `08_minigame.png` | Host Hi-Lo: atlas kartı + geçmiş + PLAY AGAIN. |
| `13_minigame_roulette.png` | Rulet: çark+ızgara, seçili RED altın vurgulu. |
| `13b_roulette_multi.png` | LAST NUMBERS 3 satır dolu; SPIN AGAIN aktif. |
| `14_minigame_blackjack.png` | Blackjack: atlas kartları, etiketler büyük. |
| `14b_blackjack_ten.png` | Dealer açık kartı 10♣ pip yüzüyle görünür. |
| `09_venue_plan.png` | PLAN açık: OPEN NIGHT altın, toast sol sütunda, ikonlar büyük. |
| `15_placement_ghost.png` | Kırmızı hayalet masa oda içinde; host kapalı. |
| `16_wardrobe.png` | 7 tam satır; Buy yeşil/Wear krem/Remove kırmızı. |
| `16b_wardrobe_scrolled.png` | Kaydırılmış alt satırlar tam görünür. |
| `17_staff_panel.png` | 10-seg barlar + 3 personel; 2. aday altta kırpık. |
| `18_ranking.png` | Canlı değer tablosu dolu; başlık metni eski ("opens Night 7"). |
| `19_decision_card.png` | Karar illüstrasyonu tam ("S" yok); HUD hapları gizli. |
| `20_newspaper.png` | Tek baskı gazete; foto/alıntı/hava kutusu dolu. |
| `22_cutscene.png` | Ara sahne portresi + altyazı + 1/3 göstergesi. |
| `23_save_slots.png` | Ad üstte/meta altta; Load krem/Delete kırmızı. |
| `25_tier2_night.png` | Tier2 gece: PLAN kapalı + PLAN düğmesi, mor zemin. |
| `25b_tier2_plan.png` | Tier2 plan açık kare; OPEN NIGHT altın. |
| `26_tier3_night.png` | Tier3 gece: PLAN kapalı + PLAN düğmesi, kalabalık masalarda. |
| `26b_tier3_plan.png` | Tier3 DECOR sekmesi: Theme/Chandelier/Neon/Plant kartları. |
| `27_settings.png` | Seçili çözünürlük altın dolgu ile seçiliyor. |

## Windows build

- Menü: `House Edge/Build/Windows (Release)`.
- Sonuç: **Succeeded**, hata 0, uyarı 73, 61,6 sn, 498,3 MB.
- Sürüm: 0.1.104. Zip: `Builds/Windows/HouseEdge_v0.1.104_win64.zip` (87.934.261 bayt). Exe çalıştırılmadı.

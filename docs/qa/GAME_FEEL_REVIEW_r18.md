# House Edge — Game Feel / PX Değerlendirmesi (Tur r18)

> **Tarih:** 18 Aralık 2026 · **Değerlendirici:** Game Feel / PX Analyst (taze oturum, salt okunur) · **Standart:** `docs/qa/GAME_FEEL_PX_STANDARD.md` v1
> **Kare seti:** `references/out/onizleme/r18/` — 68 PNG, 1920×1080, 17 Ara 23:38–23:46 retesti (`qa/wave1-retest18` @ `6459b6e`; loglar `qa18/logs/smoke_r18_retest.log`, `qa18/smoke_retest_notes.md`, `qa18/lint_r18_summary.md`)
> **Kod/asset incelemesi:** `origin/main` ağacı (P10/P11/P12 entegrasyonları dahil; inceleme anı `7a83447`; güncel `origin/main` `1a9333b` farkı yalnız `docs/qa/*` dosyaları)
> **Çakışma politikası:** HCI/görsel bulgular tekrar açılmadı; V-ID ve HCI grup ID'leri (`HCI-A-xx`, `HCI-B-xx`, `HCI-C-xx`) linklendi. Ayrıntılar `docs/qa/HCI_REVIEW_r18.md` (sentez), `docs/qa/VISUAL_AUDIT_2026-12-17.md` ve `qa18/hci/*.md` dosyalarında.
> **Delta:** İlk PX raporu — **temel çizgi (baseline)**; önceki `GAME_FEEL_REVIEW_r17.md` yok.

| Ölçüt | Değer |
|---|---:|
| Puanlanan PX boyutu | 14 / 14 |
| Ağırlıklı PX skoru (0–100) | **61,7** (~62/100 — "yeterli temel, belirgin iyileştirme alanı") |
| Boyut ortalaması / aralık | 1,86 / 3 · aralık 1–2 |
| Karşılanıyor / Kısmen / Karşılanmıyor / Kanıt yetersiz | 0 / 12 / 2 / 0 |
| En güçlü 3 boyut | PX-06 İlerleme & anlamlı seçimler · PX-03 Feedback & Juice · PX-10 Sahne canlılığı & atmosfer (hepsi 2/3) |
| En zayıf 3 boyut | PX-08 Pacing & downtime (1) · PX-14 Erişilebilir/rahat oynanış (1) · PX-05 Ödül tatmini & ritmi (2; 2'ler arasında en kırılgan) |
| Öncelikli PX bulgusu | 7 (`PX18-01`…`PX18-07`) |
| `[Canlı/Playtest gerekli]` | 14/14 boyutta en az 1 doğrulama notu; 7/7 bulguda canlı/playtest doğrulaması (%100) |
| İnsan playtest notu | `docs/qa/PLAYTEST_NOTES_r18.md` **yok** — "fun" için kanıt boşluğu; `PLAYTEST_CHECKLIST_r18.md` insan kapısı bekliyor |

**Tek cümlelik sonuç:** Temel döngü (sokak → PLAN → 60 sn gece → rapor → `NEXT NIGHT`) ve sanat yönü güçlü, kısa vadeli VFX/SFX altyapısı orta seviyede çalışıyor; ancak **mini oyun sonuçlarında beklenti (anticipation) ritmi yok, kazanç büyüklüğü kademelenmiyor, milestone/ödül kutlaması 3,5 sn'lik toast'a sıkışmış, dürüst sokak yolu ilk büyük ödülü hedefin gerisine atıyor ve mekân gecesi işitsel kimlikten yoksun** — yani "oynanabilir ve yer yer keyifli bir temel var", fakat "oyun hissi" henüz kendi çıtasına ulaşmamış durumda.

---

## 1. Kapsam ve Kanıt Seti

### 1.1 Kullanılan kanıtlar

| Kanıt | Ne sağladı | Sınırı |
|---|---|---|
| `references/out/onizleme/r18/` (68 PNG) | Sokak, PLAN, gece, rapor, karar, gazete, ara sahne, harita, personel, gardırop kareleri | Hareket/ses/tempo kareyle ölçülemez; 5 kare eksik, bazı kareler örtük/yanlış ekran (aşağıda) |
| Doğrudan açılan 16 kare | `01_mainmenu`, `04_street_scene`, `05d_shell`, `06_venue_night`, `08_citymap`, `09f_plan_v3_decor`, `10b_night_decision_queue`, `12d_report_wages`, `12e_report_milestones`, `16_wardrobe`, `17_staff_panel`, `18b_ranking_after_week`, `19_decision_card`, `20_newspaper`, `22_cutscene`, `26_tier3_night` | Diğer kareler için `qa18/lint_r18_summary.md`, `qa18/smoke_retest_notes.md`, `qa18/hci/*.md` ve kod kullanıldı |
| `qa18/smoke_retest_notes.md` + `logs/smoke_r18_retest.log` | 139 adım, 135 PASS / 4 FAIL, 8 dk 21 sn toplam; FAIL'ler: `street organic reach $500` (nights=6 cash=123), `venue night report shown` (90 sn), rapor kestirmesi, `citymap via relocate` (15 sn) | Otomasyon sürücüsü programatik tıklıyor; sağlıklı "organik" gece akışı ve gerçek oyuncu hissedişi değil |
| `qa18/lint_r18_summary.md` | 33 ERROR (5 eksik + 14 duplicate çift), 67 WARN; Pillow 68/68 geçerli PNG | Lint hissiyat ölçmez |
| `qa18/hci/A_giris_kimlik.md`, `B_sokak_minioyun.md`, `C_mekan_rapor_harita.md` | HCI bulguları, kare ölçümleri, kapsama boşlukları | HCI kullanılabilirlik/mantık katmanı; PX etkisi bu raporda yorumlandı, bulgular tekrar açılmadı |
| Kod/asset incelemesi | `NightFlow`, `NightController`, `MiniGameJuice`, `CoinBurst`, `UiPopTween`, `MiniGamePlayerHost`, `VisualMiniGameViews`, `VenueNightFxPlanner`, `CrowdLife`, `AudioManager`, `SceneBuilder.Venue`, `NightReportPanel`, `MilestoneManager`, `HudController`, `StreetMiniTableView`, `StreetCheatTiming` | Mekanizma/süre kanıtı; hissedilen etki `[Canlı/Playtest]` |
| `docs/BALANCE.md` §3, §10, §13 + `tools/balance` çıktıları | Sokak dürüst/hileli profiller, tempo simülasyonu, RTP/ödeme tabloları | Simülasyon varsayımları gerçek oyuncu davranışı değil |
| `docs/BACKLOG.md` | Müzik/dinamik ses hissiyatı planı (D-19: müzik backlog) | Henüz ürün değil |

### 1.2 Eksik, bozuk, örtük kareler (PX kapsamı açısından)

| Durum | Kareler | PX etkisi |
|---|---|---|
| **Eksik (r17'ye göre 5)** | `12_report`, `12b_report_loss`, `12c_after_decision`, `14b_blackjack_ten`, `14c_blackjack_faces` | Kazanç/kayıp raporu varyantları, karar sonrası ekran ve blackjack el bitişi görülemez |
| **Bozuk/regresyon** | `02_character`, `02b`, `02c`, `02d` (layout ekran dışı — HCI-A-01) | İlk oturum akışı bloke; PX-01/PX-02/PX-13 değerlendirmesi tasarım niyeti + HCI kanıtıyla sınırlı |
| **Örtük (Burst Pipe modalı)** | `08_minigame`, `08c_minigame_slot`, `08c_minigame_slot_win`, `13_minigame_roulette`, `13b_roulette_multi`, `14_minigame_blackjack`, `10_venue_night_crowd`, `10b_night_decision_queue` | Mini oyun ve gece kalabalığı görsel kanıtı yok; PX yorumu kod + eski `ahmet` kareleri + HCI notlarıyla |
| **Yanlış sekme** | `13_minigame_roulette`, `13b_roulette_multi` (HI-LO sekmesi), `14_minigame_blackjack` (SLOT sekmesi) | Blackjack ve rulet güncel kare kanıtı yok (V56–V58 retest bekliyor) |
| **Yanlış/geçersiz ekran** | `17c_staff_assignment_card` (atama kartı değil), `23c_save_slots_slot1` (PLAN), `26d_tier3_plan_v3` (placement bayat), `09e_plan_v3` (hata toast'ı artığı) | Personel atama ve temiz PLAN v3 hissi doğrulanamaz |
| **Hiç yakalanmamış deneyim anları** | `21_phone` (r18'de yok), High-card el/sonuç kareleri, Shell kazanma karesi, gazete diğer varyantları, cutscene 2/3–3/3, 1280×720 seti, hareket/ses kaydı | Bu alanlarda PX iddiaları `[Kod]`/`[Canlı/Playtest]` düzeyinde |

**Sonuç:** PX oranı `[Canlı/Playtest gerekli]` = **14/14 boyut, 7/7 bulgu**. İnsan playtesti olmadan "fun" yargısı kurulmadı; tüm "keyif/his" ifadeleri kanıta bağlı "güçlü/zayıf işaret" olarak yazıldı.

---

## 2. PX Boyut Puan Tablosu

Ağırlıklar `GAME_FEEL_PX_STANDARD.md` §4.1'den; ağırlıklı skor = `Σ(w×p/3)` = (2×85 + 1×15)/3 = **61,7**.

| ID | Boyut (ağırlık) | Puan | Karar | Kısa gerekçe | Ana kanıt | Canlı/Playtest notu |
|---|---|---:|---|---|---|---|
| PX-01 | Core loop netliği (8) | 2 | Kısmen | Döngü ekranlarında hedef/CTA net (Objectives, READY TO OPEN?, NEXT NIGHT); ancak tutorial tekrarı ve r18 karakter oluşturma regresyonu ilk adımı gölgeliyor | `04_street_scene`, `09f_plan_v3_decor`, `12d/12e`, `18b`, `03_tutorial`; HCI-A-01, HCI-B-04 | `[Playtest]` ilk 10 dk "ne yapacağım" duraksaması |
| PX-02 | Time-to-Fun / ilk anlamlı kazanç (7) | 2 | Kısmen | İlk el ve ilk kazanç hızlı ($10–$30 bahis, tek ekran); ancak ilk büyük eşik ($500 / ilk mekân) dürüst profilde 8–10 gece | `05d_shell`, `04_street_scene`; D-28 `street_sim` medyan 8 gece; BALANCE §13 ilk mekân medyan 9 | `[Playtest]` ilk 10 dk hissi, dürüst yol süresi |
| PX-03 | Feedback & Juice (10) | 2 | Kısmen | Çalışan bir kısa-VFX/SFX katmanı var (0.24–0.75 sn sayaç/parlama/coin, 16 parçacık, sonuç şeridi, sokak tablosu burst/vignette, P11A flash/konfeti); ancak sonuç anında beklenti animasyonu yok, kazanç kademesi yok, müzik yok | `MiniGameJuice.cs:36-45`, `CoinBurst.cs:12-24`, `VisualMiniGameViews.cs:923-958`, `StreetMiniTableView.cs:3259-3297`; r18 mini oyun kareleri örtük | `[Canlı]` akıcılık/ses dengesi; `[Playtest]` heyecan |
| PX-04 | Gerilim/heyecan/adalet (8) | 2 | Kısmen | Hi-Lo çarpan/olasılık, cash-out ve hile zamanlaması (2 sn tur, Good 0.35 sn, Perfect 0.05 sn) gerilim üretiyor; Barbut kuralı karar anında kayboluyor, Shell prompt'u yanlış, ondalık format bozuk | `03_street_hand`, `05c_craps`, `05h_craps_new`, `05d_shell`; `StreetCheatTiming.cs:11-19`; HCI-B-07/08/09/15 | `[Playtest]` hile heyecanı ve ceza adaleti (P1/P5) |
| PX-05 | Ödül tatmini & ritmi (8) | 2 | Kısmen | El kazancı ve rapor kârı güzel kutlanıyor (P12 damga/ikon, 0.5 sn sayaç, 12 coin); ancak milestone/unvan/ilk mekân yalnız 3,5 sn toast veya soluk "Next goal" satırı | `12d/12e`; `NightReportPanel.cs:829-847,1537-1567`; `MilestoneManager.cs:26-36`; `ToastView.cs:32`; HCI-C-08/V32 | `[Playtest]` milestone anı duygusu |
| PX-06 | İlerleme & anlamlı seçimler (8) | 2 | Kısmen | Karar kartı (portre + etki ikonlu seçenekler), PLAN v3 tema/katalog kartları, personel/gardırop/şehir haritası güçlü bir "patronluk" çerçevesi kuruyor; seçim sonrası sonuç geri bildirimi ve birkaç kararın bedeli belirsiz | `19_decision_card`, `09f_plan_v3_decor`, `17_staff_panel`, `16_wardrobe`, `08_citymap`; HCI-C-03/04/09/10/11/12/16 | `[Playtest]` P1 (5 sn düşünme, farklı seçim), P4 |
| PX-07 | Ekonomi okunabilirliği & güven (7) | 2 | Kısmen | Rapor aritmetiği ve gider dökümü tutuyor (12d 886−241=645; 12e 878−366=512; sokak raporu net = cash delta), Key Metrics artık delta; PLAN net tahmininde sabit gider dökümü yok, sokak raporu delta etiketsiz | `12d/12e`, `09f`, `08_citymap`; `NightReportPanel.cs`; HCI-C-03, HCI-B-10, HCI-A-02 | `[Playtest]` "para neden böyle değişti?" sorusu (P2/P5) |
| PX-08 | Pacing & downtime (9) | **1** | Karşılanmıyor | Mekân gecesi 60 sn (1x) / 20 sn (3x) ve hız kontrolü iyi; ancak dürüst sokak yolu $500'e medyan 8 gece (p90 14), ilk mekân simülasyonda 9. gece — MASTER sokak 1–5 ve P3 ilk mekân 4–7 hedefinin gerisinde; 12 el/gece tekrarı | D-28 `street_sim.py` tablosu; BALANCE §13; `NightFlow.cs:20-38,155-164`; `NightSliceSeconds=15`, 4 dilim; r18 smoke organic FAIL | `[Playtest]` sıkılma işareti ve gece başına süre |
| PX-09 | "Bir gece daha" & oturum (9) | 2 | Kısmen | Gece kısa ve `NEXT NIGHT` altın CTA net; rapor "yeni hedef"i soluk ve küçük, milestone kutlanmıyor; bir sonraki gece için merak/ödül zayıf | `12d/12e`; `NightReportPanel`; D-28/BALANCE §13 eğrisi | `[Playtest]` arka arkaya gece sayısı, bırakma anı; oturum ~90 dk hedefi |
| PX-10 | Sahne canlılığı & 1980ler Harbor City atmosferi (6) | 2 | Kısmen | Ana menü yağmurlu liman, sokak tabelaları/prop'ları ve cutscene illüstrasyonu güçlü dönem hissi veriyor; gece mekânında duvarlar/podyum örtmesi, konuk kümeleşmesi ve müzik/ambiyans eksikliği "işleyen kumarhane" hissini kesiyor | `01_mainmenu`, `04_street_scene`, `22_cutscene`, `06_venue_night`, `26_tier3_night`; `VenueNightFxPlanner.cs:43-50`, `CrowdLife.cs:14-21`; HCI-C-07/V01/V02/V05/V06 | `[Canlı]` 60 sn gece izlenebilirliği |
| PX-11 | Karakter/anlatı çekiciliği & mizah/ton (5) | 2 | Kısmen | Karar kartı bouncer hikâyesi ve seçenek tonu, Necmi portresi, gazete manşeti ve cutscene cümlesi dönem/mizah dilini yakalıyor; gazetede boş şablon/bitmemiş his, cutscene statik sunum ve yalnız SKIP görünürlüğü büyük anları zayıflatıyor | `19_decision_card`, `20_newspaper`, `22_cutscene`, `04_street_scene`; HCI-C-14/15, HCI-B-11/12/13 | `[Playtest]` karakter/şaka hatırlanması |
| PX-12 | Keşif/varyasyon/tekrar oynanabilirlik (4) | 2 | Kısmen | 4 sokak oyunu, 9 mekân oyunu, 3 basamak, temalar, personel/adaylar, kararlar/olaylar içerik olarak var; tema kartlarının 2'si (Automatic, Retro Vegas) prosedürel, gece kompozisyonu/görsel çeşitlilik sınırlı | `08_citymap`, `09f`, `17_staff_panel`, `16_wardrobe`; P11/P12 revizyon listesi; BALANCE §13 | `[Playtest]` uzun oturum tekrar hissi (60 gece) |
| PX-13 | Hata/kayıp sonrası toparlanma & kontrol (5) | 2 | Kısmen | Kayıp telafisi (Necmi IOU, borç), pause/1x/2x/3x ve net hata toast'ları güçlü; ancak gazete CONTINUE ekran dışı (ilk mekân dead-end, HCI-C-01), Fire onaysız (HCI-C-11), placement durumu bayat (HCI-C-05) kontrol hissini zedeliyor | BALANCE §8, D-26; `20_newspaper`, `17_staff_panel`, `26d_tier3_plan_v3`; HCI-C-01/C-05/C-11, HCI-A-01/A-03/A-04 | `[Playtest]` yanlış tıklama/çıkış senaryoları |
| PX-14 | Erişilebilir/rahat oynanış (6) | **1** | Karşılanmıyor | Pause/1x/2x/3x ve etki ikonları rahatlık sağlıyor; ancak hile zamanlama/dizisi yalnız klavye ve yardım ayarı yok, mikro metinler/kontrast zayıf, 1280×720 kare seti yok | HCI-B-16 (D-08), HCI-B-04, HCI-C-18; `StreetCheatTiming.cs`; `PauseSettingsPanel` | `[Playtest]` 720p okunabilirlik, motor/klavye erişimi |

**Güçlü yanlar (öne çıkanlar):**
1. **Döngü mimarisi sağlam:** Sokak → PLAN → gece → rapor → `NEXT NIGHT` zinciri her fazda görünür CTA ve net hedef panelleriyle kurulmuş; gece 60 sn / 3x'te 20 sn olması "kısa oturum" hissini destekliyor (`06_venue_night` sayaç 50s, 3x seçili; `26_tier3_night` 44s).
2. **Son tur sanatı hissi yukarı taşıdı:** Ana menü (yağmurlu Harbor City, polis arabası, sıcak kapı), sokak tabelaları/prop'ları, P10/P11A oyun kabukları/VFX'leri, P12 rapor çerçevesi/damgası ve karar kartı kâğıt dokusu tek başına "dönem + kumarhane" kimliğini güçlü taşıyor (`01_mainmenu`, `04_street_scene`, `12d`, `19_decision_card`).
3. **Kısa-VFX altyapısı gerçekten kodda:** `FloatingCashText` 0.75 sn/58 px, `CoinBurst` 16 altın parçacık 0.5–0.7 sn, rapor sayacı 0.5 sn, sonuç şeridi nabzı 0.24 sn, sokak tablosu kazanç burst 0.55 sn / kayıp vinyet 0.62 sn; P11A flash/konfeti/coin/star/chip 0.35–0.62 sn; rapor net kartında 12 coin; bunlar "juice yok" değil, "juice'ın beklenti ve kademe katmanı eksik" demek.
4. **Ekonomi güveni rapor tarafında toparlanmış:** `12d`/`12e` gelir−gider=net, PROFIT damgası, ikonlu gider satırları, delta Key Metrics; sokak raporu net = cash delta.

**En büyük hissiyat / pacing / juice boşlukları:**
- **Anticipation yok:** Mini oyun sonucu tek aksiyon çağrısında anında çözülüyor; makara/çark/kart/zar için bekleme animasyonu yok (PX18-01).
- **Ödül ritmi düz:** Her kazanç aynı 0.38–0.62 sn flash/konfeti; milestone/ilk mekân 3,5 sn toast veya soluk satır (PX18-02, PX18-07).
- **Dürüst erken oyun yavaş:** $500 / ilk mekân medyan 8–10 gece; P3 hedefi 4–7 (PX18-03).
- **İşitsel kimlik yok:** Müzik backlog'da; mekân gecesinde ambiyans yok; `win_jingle` doğrudan çağrılmıyor; `foghorn` atıl (PX18-04).
- **Gece sahnesi yarı canlı:** P12 light/coin/betslip + müşteri balonları kodda var ama duvar/podyum örtmesi ve masa dışı kümeleşme sahneyi "izlenen kumarhane" olmaktan çıkarıyor (PX18-06, HCI-C-07).
- **Karar sonrası his yok:** Kart güçlü, seçim sonrası onay/sonuç kartı ve raporda etkiyi hissettiren sunum zayıf (PX18-05).

---

## 3. Yeni Sanat Paketlerinin (P10/P11/P12) PX'e Katkısı

| Paket / alan | PX'e **kattığı** | PX'e **katmadığı / açık kalan** | İlgili PX |
|---|---|---|---|
| **P10/P11A mini oyun kabuk, amblem, arka plan, kart/rulet/slot/barbut sanatı, VFX sayfaları** (`643b1fd`) | Oyun başına sahne kimliği: casino shell/background, marquee çerçeve, 4 amblem, J-Q-K portreleri, slot kabini + semboller, rulet çarkı/top/göbek, barbut zarları/tepsisi; kazançta 0.38 sn flash + 0.62 sn konfeti/coin/star, kayıpta 0.35 sn flash + 0.6 sn chip; "gerçek bir masa" hissi belirgin arttı | Spin/roll/wheel/card-deal **beklenti animasyonu** yok; kazanç büyüklüğüne göre VFX kademesi yok; r18'de mini oyun kareleri Burst Pipe modalı altında / yanlış sekmede olduğu için güncel görsel doğrulama tamamlanamadı (V56–V58 retest bekliyor); sonuç anına bağlı yeni jingle/ducking yok | PX-03, PX-04, PX-10 |
| **P11B/P12 rapor çerçevesi, damga, ikonlar, dekor** (`0cc4a7c`) | Rapor "ödeme makbuzu/defter" gibi okunuyor: bordo-altın çerçeve, PROFIT damgası, banknot/para torbası/makbuz ikonları, madalya/dekor, Key Metrics delta; net sayacı 0.5 sn + 12 coin + 0.45 sn parlama; güven ve ödül görünümü güçlü | Milestone/rozet/ilerleme şeridi yok; tamamlanan milestone yalnız düz metin satırı (`NightReportPanel.cs:1537-1567`), "Next goal" soluk ve 12–14 px; damga statik (pop/ses yok); `12_report`/`12b`/`12c` r18'de eksik | PX-05, PX-07, PX-09 |
| **P11C/P12 gazete + ara sahne** (`5ceb20e`) | Dönem gazetesi masthead/manşet/halftone liman fotoğrafı/çift sütun; Opening Night illüstrasyonu sıcak arka oda, bar, blackjack masası, konuklar; büyük an vaadi güçlü, `22_cutscene` atmosferi en iyi karelerden | Gazetede CONTINUE butonu ekran dışı (HCI-C-01 → ödül anı dead-end'e dönüşüyor); boş ikon yuvaları/drop-cap/kesik "ALSO INSIDE" (HCI-C-15) "bitmemiş şablon" hissi; ara sahne statik slayt, yalnız SKIP görünür, tıkla/Space ilerleme ipucu ve sayfa noktaları yok (HCI-C-14); 2/3–3/3 kareleri r18'de yok | PX-05, PX-11 |
| **P12 PLAN tema kartları** (`87c4dfa`) | Coffeehouse / Neon Club / Palace Luxury tema illüstrasyonları dekor seçimine kimlik kattı; PLAN v3 katalog kartları (chandelier, neon, plant, tema) "benim mekânım" hissini güçlendiriyor | Automatic ve Retro Las Vegas tema kartları hâlâ prosedürel (ART-REV-04/05, V09); placement modunda hayalet görünmüyor, sahne aşırı karartılmış (HCI-C-04/V03) → inşa tatmini tam aksiyon anında kesiliyor; `26d` bayat placement karesi temiz PLAN kanıtı vermiyor | PX-06, PX-12 |
| **P12 gece mekânı dekor/poz/VFX + sokak/menü sanatı** (`40336f2`, `3d807d1`, `d4faf02`) | Ana menü ve sokak ilk bakışta dönemini yakalıyor; gece T1/T3 odaları zenginleşti (avize, bar rafları, podyum, konuk varyasyonu); kodda P12 light pulse/coin/betslip (0.8/0.95 sn, 3.0–6.4 sn aralık) ve müşteri win balloon'ları (3.5–7 sn aralık, 1.05 sn ömür) | Duvarlar/podyum örtmesi ve konukların masa yerine sıra hâlinde kümelenmesi sürüyor (HCI-C-07/V01/V02/V05/V06); sahnede sanatçı/gösteri hareketi yok; mekân gecesi ambiyans/müzik yok; bu VFX'ler statik karede ölçülemiyor (`[Canlı]`) | PX-10, PX-06 |
| **Karar kartı / personel / gardırop sanatı** (`0cc4a7c`) | Karar kartında kâğıt dokusu + karakter portresi + ikonlu renkli etki chip'leri (Cash/Rep/Trust/Heat) "yazılı bir karar" hissi veriyor; personel rol/trait/stat ikonları, gardırop detayı zenginleşti | Seçim sonrası onay/sonuç kartı yok (PX18-05); "Trait ?"/"Prestige/Quality" açıklaması yok (HCI-C-09/10); Fire onaysız (HCI-C-11); `17c` atama kartı karesi geçersiz | PX-06, PX-11, PX-13 |

**Özet:** P10/P11/P12 **"görsel kimlik ve ödül ambalajı"** katmanını belirgin yükseltti (menü, sokak, mini oyun kabukları, rapor, karar kartı, gazete/ara sahne illüstrasyonu); ancak **"hareket, ritim, ses ve kutlama"** katmanına dokunmadı. Bu yüzden oyun bugün "güzel görünen ama bekleyen/kutlayan sesi ve jesti eksik" bir deneyim gibi okunuyor.

---

## 4. Öncelikli PX Bulguları

### PX18-01 — Mini oyun sonuçları tek tıkta anında açıklanıyor: makara/çark/kart/zar için beklenti (anticipation) ritmi yok
- **Boyut:** PX-03 (yan: PX-04, PX-09) · **Öncelik:** Yüksek · **Sınıf:** sistemik · **Zorluk:** M
- **Etiket:** `[Kod]` + `[Canlı/Playtest gerekli]` (r18 mini oyun kareleri örtük/yanlış sekme)
- **Kanıt:** `MiniGamePlayerHost.cs:1468-1490` aksiyonu çağırır, oturum aynı çağrıda `Resolved` olur ve `Settle` aynı karede çalışır (`:1493-1531`). `UI/MiniGames` altında coroutine/`WaitForSeconds` yok; `VisualMiniGameViews.cs` içindeki tek zaman tabanlı güncelleme `PulseResult` (0.45 sn) ve makara "oturma" popu (`:658-660`, `:720-737`); slot land popu yalnız oturum çözüldükten sonra başlar (`:2599-2603`), 0.22 sn + 0.06 sn kademe. Rulet çarkı/topu için zaman tabanlı dönüş animasyonu kodda bulunamadı (refresh statik yerleşim). Kazanç/kayıp VFX'leri sonuçtan sonra 0.35–0.62 sn (`:923-958`). Eski `ahmet` slot kareleri spin öncesi/sonrası durumu gösteriyor; r18'de `08c_minigame_slot*`/`13*`/`14*` Burst Pipe modalı veya yanlış sekmede.
- **Oyuncu etkisi:** Bahis→sonuç arasındaki "ne çıkacak?" gerilimi oluşmadan sonuç geliyor; VFX'ler kısa olduğu için kazanç "patlamıyor", kayıp "oturmuyor". Balatro/Luck be a Landlord referansındaki "kısa el içinde yükselen gerilim + anî patlama" beklentisi karşılanmıyor; PX-04 gerilimi ve PX-03 tatmini aynı anda zayıflıyor.
- **Öneri:** Yalnız **sunum katmanına** kısa bir reveal fazı ekle (hesap/para mutasyonu değişmeden): slot 0.9–1.4 sn makara akışı + sırayla oturma (3×~0.28 sn); rulet 1.2–1.8 sn ease-out çark dönüşü + topun kazanan cebe oturması; blackjack kartları ~0.12–0.2 sn arayla dağıtma; Hi-Lo kart çevirme ~0.25 sn. Sonuç/settle reveal bitince uygulanır, input kilitlenir, tıklama/boşluk ile atlanabilir. Kabul: aynı bahis/sonuçla spin→sonuç arası görünür bekleme ≥0.8 sn; atlama çalışıyor; mevcut state/resource testleri değişmiyor.
- **Doğrulama:** Canlı zaman damgası logu (aksiyon→reveal→settle), kare dizisi/ekran kaydı; `[Playtest]` heyecan puanı (1–5) ve "sonucu bekledim" geri bildirimi.
- **İlişki:** V57 (rulet çarkı/top görsel doğruluğu), V56/V58 (sonuç tutarlılığı); Balatro / Luck be a Landlord referansı.

### PX18-02 — Milestone ve büyük ödül anları kutlanmıyor: "Milestone complete" 3,5 sn toast'a düşüyor, raporda rozet/şerit yok
- **Boyut:** PX-05 (yan: PX-09, PX-06) · **Öncelik:** Yüksek · **Sınıf:** sistemik (ilk hızlı adım quick win) · **Zorluk:** M
- **Etiket:** `[Kare]` + `[Kod]` + `[Canlı/Playtest gerekli]`
- **Kanıt:** `MilestoneManager.cs:26-36` her tamamlanmada yalnız `ToastRequested("Milestone complete: " + ad)` yayıyor; toast ömrü `ToastView.cs:32` 3.5 sn. `HudController.cs:224-227` milestone olayında yalnız `Refresh()` çağırıyor. `12d_report_wages` ve `12e_report_milestones` karelerinde rapor yüzeyinde milestone rozeti/şeridi yok; sağ altta yalnız soluk 12–14 px "Next goal: Clean Fingers (0 / 3)" satırı var (`NightReportPanel.cs:1537-1567` düz metin; tamamlananlar da yalnız metin satırı olarak ekleniyor). Rapor kutlaması yalnız net kartında 0.5 sn sayaç + 0.45 sn flash + 12 coin (`NightReportPanel.cs:829-847`), damga `ApplyResultStamp` (`:801-808`) statik. `PlayWinJingle` metodu hiçbir yerden çağrılmıyor.
- **Oyuncu etkisi:** "İlk $500", "Back Room Owner", ilk mekân ve unvan gibi MASTER'ın "gurur" (P6) ve "her oturumda bir sonraki büyük adımı merak" hedeflerini taşıyan anlar, sıradan bir bildirim gibi geçiyor; oyuncu büyük eşiği aştığını fark etmediğinde "bir gece daha" dürtüsü ve kariyer ilerleme hissi sönüyor.
- **Öneri:** Rapora kalıcı "Milestones" şeridi ekle: yeni tamamlanan için rozet + tik + ödül etiketi (parlayan kart), sıradaki hedef için ikon + başlık + ilerleme çubuğu (0/3) + ödül önizlemesi; `MilestoneCompleted` anında `win_jingle` + 1.2–1.8 sn stamp/coin kutlaması; ilk mekân/`Back Room Owner` için gazete/ara sahne öncesi kısa kutlama şeridi; şehir haritasındaki tamamlanan milestone kartı kısa süre vurgulansın. Kabul: yeni milestone tamamlanan raporda rozetli şerit görünür ve ses çalar; "Next goal" çubuklu. (V32/HCI-C-08 görsel-UI kısmını ayrıca takip ediyor; burada PX etkisi ve ritim önerisi eklendi.)
- **Doğrulama:** Yeni rN `12d/12e` kareleri + `MilestoneCompleted` için EditMode/PlayMode olay testi; `[Playtest]` ilk $500 / ilk mekân anındaki tepki ve "Az önce ne kazandım?" sorusu.
- **İlişki:** HCI-C-08, V32; MASTER P6; Game Dev Tycoon / Two Point referansı.

### PX18-03 — Dürüst sokak yolu erken oyun temposunu eritiyor: $500 / ilk mekân medyan 8–10 gece; "ilk 10 dakika" vaadi gecikiyor
- **Boyut:** PX-08 (yan: PX-02, PX-09) · **Öncelik:** Yüksek · **Sınıf:** insan playtesti · **Zorluk:** L
- **Etiket:** `[Simülasyon]` + `[Kod]` + `[Canlı/Playtest gerekli]`
- **Kanıt:** `BALANCE.md` §3 (D-28): 1.000 koşuluk `street_sim.py` dürüst profilde $500'e ulaşma **medyan 8. gece** (p90 14, 13. geceye kadar %86,8), hileli profilde medyan 2. gece. `BALANCE.md` §13 (200 koşu, `night_sim.py`): ilk mekân paketi medyan 8. gece, mekân alımı medyan **9. gece** (p25 7, p75 10), 2. basamak 30. gece, 3. basamak 44. gece. Hedefler: MASTER sokak fazı **1–5. geceler**, P3 ilk mekân **4–7. geceler**, "her 2–3 dakikada yeni bir şey". r18 smoke retest'te de `street organic reach $500 | nights=6 cash=123` FAIL (`qa18/smoke_retest_notes.md`). Sokak gecesi tavanı 12 el (`BALANCE.md` §3, `streetHandsPerNight`); hiç hile yapmayan oyuncu için tekrarlayan el sayısı 6–8 gece boyunca birikiyor.
- **Oyuncu etkisi:** Dürüst oyuncu (veya refleks/klavye hilesini kullanmayan oyuncu) aynı 4 noktada onlarca el oynayıp ilk mekân/yeni içerik açılmadan 20–30 dakika geçirebiliyor; bu PX-08 "sıkılma" riskini ve PX-02 "ilk anlamlı kazanç" gecikmesini doğrudan büyütüyor. Hileli yol ise 2 gecede açıyor — iki oyuncu profili arasında deneyim uçurumu var.
- **Öneri:** Sayıları sessizce değiştirmeden önce **yalnız-dürüst insan playtesti** koş; hedef dürüst medyan $500 = 4–6 gece, p90 ≤ 9 ve ilk mekân 4–7. Araçlar: (1) görünür geçici ilerleme — "Necmi'nin ufak işleri" eşiği (6 el) ve +$30 ödülü raporda/HUD'da açıkça gösterilsin (HCI-B-10'daki etiketsiz satırla birlikte); (2) dürüst EV'yi bozmadan $500 eşiği/ilk hedef bandı veya el başına ödül ritmi gözden geçirilsin; (3) ilk 2 geceye kısa bölge olayı/ipucu (hile dışı da hikâye) eklenebilir. Kabul: `street_sim.py` dürüst profil hedef bandında; playtestte "sıkıldım" işareti < 1/5 (P3).
- **Doğrulama:** `tools/balance/street_sim.py` + `night_sim.py` yeni çıktı; `[Playtest]` dürüst profilde $500'e ulaşma gecesi ve "sıkıldım" kaydı (PLAYTEST_NOTES_r18 T1/T9).
- **İlişki:** MASTER P3/P6, D-28; HCI-B-10; r18 smoke organic FAIL.

### PX18-04 — İşitsel kimlik eksik: müzik yok, mekân gecesinde ambiyans yok, zafer jingle'ı doğrudan çağrılmıyor, liman düdüğü atıl
- **Boyut:** PX-03 (yan: PX-10, PX-09) · **Öncelik:** Orta · **Sınıf:** quick win (ses bağlama) + sistemik (dinamik müzik) · **Zorluk:** S–L (kademeli)
- **Etiket:** `[Kod]` + `[Canlı/Playtest gerekli]`
- **Kanıt:** D-19 ve `docs/BACKLOG.md` müziği bilinçli olarak backlog'a bırakmış; üründe müzik klibi yok. `AudioManager.cs` 17 `SfxKind` tanımlıyor; `SceneBuilder.Venue.cs:495-507` atmosfer kliplerini bağlıyor (coin, win_jingle, error_001, confirmation_001, open_001, close_001, select_001, siren, card-place-1, chip-lay-1). `PlayWinJingle()` tanımlı ama kodda çağrısı yok; normal kazanç `PlayChip` (`MiniGamePlayerHost.cs:1515-1518`), jackpot `PlayJackpot` (jackpot klibi yoksa `win_jingle`'a düşüyor, `AudioManager.cs:186`), rapor sonu `PlayCashRegister` (`NightController.cs:374`). Ambiyans: yağmur yalnız ana menü ve sokak gecesinde başlatılıyor (`MainMenuController.cs:602-604`, `NightController.cs:204`) ve sokak gecesi kapanınca durduruluyor (`NightController.cs:209-214`); mekân PLAN/gece/rapor akışı için hiçbir ambiyans veya müzik başlatılmıyor. `Assets/_Project/Audio/Ambience/foghorn.mp3` ve `rain_loop.ogg` mevcut; `foghorn` hiçbir scriptte referanslanmıyor. Karelerde ses yok; `[Canlı]` dinleme gerekli.
- **Oyuncu etkisi:** En büyük duygusal anlar (jackpot dışı büyük kazanç, rapor kârı, milestone) jenerik chip/register sesiyle geçiyor; 60 sn'lik mekân gecesinde kulakta hiçbir atmosfer yok — görsel olarak zenginleşen P12 mekânı sessiz bir diorama gibi kalıyor. VA-11 Hall-A / Two Point referanslarındaki "mood + mizah + mekân yaşıyor" hissi eksik kalıyor.
- **Öneri:** Hızlı kazançlar (tek oturumda yapılabilir): `win_jingle`'ı milestone, rapor kârı (> eşik) ve büyük kazançlara bağla; jackpot/büyük kazançta kısa müzik ducking; mekân gecesi/PLAN için düşük seviyeli ambiyans yatağı (kalabalık uğultusu, uzak liman düdüğü — `foghorn.mp3` en azından menü/liman geçişinde) ekle; SFX seviyelerini master/sfx ayarına saygılı tut. Sistemik: `BACKLOG.md`'deki basamak/ısı katmanlı müzik kimliğini planla (sokak yağmur+minimal synth; T1 caz; T2/T3 kulüp; ısı yükselince gerilim katmanı). Kabul: milestone/rapor büyük kâr duyulur jingle alır; mekân gecesinde kesintisiz ambiyans/müzik vardır; ses ayarı kısılabiliyor.
- **Doğrulama:** `[Canlı]` 60 sn'lik mekân gecesi ses kaydı/dinleme, SFX tetikleme logu; `[Playtest]` "sessiz mi, rahatsız edici mi, atmosferi taşıyor mu?" (1–5).
- **İlişki:** D-19, `BACKLOG.md`; VA-11 Hall-A / Two Point referansı.

### PX18-05 — Karar kartı güçlü bir "seçim anı" kuruyor, ancak seçim sonrası etki hissi ve raporda karar sonucu zayıf
- **Boyut:** PX-06 (yan: PX-05, PX-09) · **Öncelik:** Orta · **Sınıf:** quick win (anlık onay) + sistemik (rapor sonuç kartı) · **Zorluk:** S–M
- **Etiket:** `[Kare]` + `[Kod]` + `[Canlı/Playtest gerekli]`
- **Kanıt:** `19_decision_card` güçlü: bouncer portresi, "STAFF DECISION", 3 seçenek, ikonlu etki chip'leri (Cash −$150 / Reputation +2 / Trust +6; Heat +3 / Reputation −6 / Trust −10; Reputation +1 / Trust +4), Heat artışı kırmızı. Ancak seçim sonrası anlık onay/geri bildirim kodu kareyle doğrulanamıyor; `12c_after_decision` r18'de eksik. Raporda kararlar `NightReportPanel.cs:1547-1548` düz metin satırı ("Decisions: …") olarak basılıyor; `10b_night_decision_queue` "EVENT · IGNORED" sonuç kartı etkileri genel ("Satisfaction −8", "Affected room closed tonight" — HCI-C-06). 3. seçenek alt çerçeveye sıfır (HCI-C-16/V53) karar anının ciddiyetini bir miktar zedeliyor.
- **Oyuncu etkisi:** P1'in istediği "5 sn düşünme / aynı olayda farklı seçim" anı kartta güçlü kuruluyor; ancak seçim tıklanınca "ne oldu?" hissi anında gelmiyor, rapora kadar kayboluyor. Oyuncu seçiminin gerçekten bir iz bıraktığını hissetmezse anlamlı seçim algısı ve bir sonraki geceye merak zayıflar.
- **Öneri:** Tıklama anında 0.6–1.0 sn'lik onay (seçilen seçenek üzerinde mühür/damga + `confirmation_001` sesi + HUD'da etkilenen kaynaklarda `NumericPop`) göster; rapora "Decisions"ı ikonlu sonuç kartı/satırı olarak ekle: seçilen aksiyon adı + etki chip'leri + tek cümle sonuç (V31'in PX karşılığı). Event "ignored" kartında etkilenen oda adı ve tanımlı metrik kullanılsın (HCI-C-06'daki UI düzeltmesiyle birlikte). Kabul: seçim anında görsel/işitsel onay ve kaynak değişimi görünür; raporda karar, seçilen aksiyon ve etkileriyle okunur.
- **Doğrulama:** Yeni rN `12c_after_decision` + karar tıklama anı karesi; `[Playtest]` T2: karar süresi, seçenek dağılımı, "Bu karar zor muydu?" (1–5), ertesi gece kararın hatırlanması.
- **İlişki:** HCI-C-06, HCI-C-16/V53, V31; MASTER P1; Papers Please referansı.

### PX18-06 — Gece mekânı "işleyen kumarhane" gibi değil: P12 ışık/coin/fiş ve müşteri balonları kodda var, ancak duvarlar/podyum ve masa dışı kümeleşme sahneyi öldürüyor
- **Boyut:** PX-10 (yan: PX-06, PX-09) · **Öncelik:** Yüksek · **Sınıf:** sistemik · **Zorluk:** M–L
- **Etiket:** `[Kare]` + `[Kod]` + `[Canlı/Playtest gerekli]`
- **Kanıt:** `06_venue_night` (T1): 7 konuğun çoğu alt-orta/sağ alanda sırt sırta kümelenmiş, iki masada yalnız birkaç figür var; sağ üstte mobilyasız oda, zemine oturmayan/odayı kesen duvar panelleri duruyor. `26_tier3_night`: büyük kapı/duvar paneli podyumun yarısını örtüyor, podyumda figür/performans yok; konukların bir kısmı masalarda olsa da önemli bölümü podyum önünde sıra/küme hâlinde. Kodda canlılık var: `VenueNightFxPlanner.cs:43-50` ışık nabzı 0.8 sn (4.2–6.4 sn aralık, ilk 1.2–1.8 sn), coin/betslip 0.95 sn (3.0–4.8 sn aralık, ilk 2.0–2.6 sn); `CrowdLife.cs:14-21` misafir bob ±2 px/1.8 sn, oturma salınımı 1.4°, win balonu 3.5–7 sn aralıkla 1.05 sn; `VenueCrowdController.cs:247` bu bileşenleri konuklara ekliyor. Kare statik olduğu için VFX görünmüyor; `[Canlı]` gerekli. Ayrıntılı görsel/uzamsal bulgular HCI-C-07 ve V01/V02/V05/V06'da.
- **Oyuncu etkisi:** 60 sn'lik gece, oyuncunun "kendi kurduğu mekânın çalışmasını izleme" ödülüdür (Tavern Master/Two Point referansı, P2/P4). Bugün sahne statik bir diorama + ara sıra beliren VFX gibi okunuyor; konukların masalarda kazanıp kaybetmesi, garsonun/işletmenin döndüğü hissi yok. Geceyi 3x'e alıp geçmek cazip hale gelir; bu da PX-09'u zayıflatır.
- **Öneri:** (1) Podyumu örten/kapı ve duvar panellerini kaldır veya cutaway/x-ray yap; (2) konukları masa/bar/podyum çevresine oturt ve derinlik sıralamasını ayarla; (3) P12 token VFX'lerini rastgele odalar yerine **dolu masa/bar çevresine** bağla; her dilimde en az 1–2 masada görünür kazanç/kayıp tepkisi (coin floater + win balloon + isteğe bağlı çan sesi) garanti et; (4) T3'te podyuma sanatçı figürü + spot/ışık nabzı ekle; (5) mekân ambiyansıyla senkronla (PX18-04). Kabul: her gece karesinde en az bir masa/bar/podyum çevresinde konuk görünür; `[Canlı]` 60 sn kayıtta en az 4 görünür kazanç/VFX tepkisi izlenir.
- **Doğrulama:** Yeni rN `06/25/26*_night` + `[Canlı]` 60 sn ekran kaydı (1x ve 3x); `[Playtest]` "geceyi izledim / 3x'e aldım" oranı, `PLAYTEST_NOTES_r18` akış F.
- **İlişki:** HCI-C-07, V01/V02/V05/V06; Tavern Master / Two Point referansı.

### PX18-07 — Kazanç büyüklüğüne göre geri bildirim kademesi yok: $10 kâr ile büyük kazanç aynı flash/konfeti/coin paketini alıyor
- **Boyut:** PX-03 (yan: PX-05, PX-09) · **Öncelik:** Yüksek · **Sınıf:** quick win · **Zorluk:** S–M
- **Etiket:** `[Kod]` + `[Canlı/Playtest gerekli]`
- **Kanıt:** `VisualMiniGameViews.cs:923-958`: `net > 0` olan her sonuç aynı `PlayWinFx()`: 0.38 sn flash + 0.62 sn konfeti + 0.62 sn coin + 0.5 sn yıldız; `net < 0` aynı 0.35 sn kayıp flash + 0.6 sn chip. `:1011-1046`: coin burst sayısı türe göre 16 (slot) / 14 (Hi-Lo, blackjack), kazanç büyüklüğünden bağımsız. `MiniGamePlayerHost.cs:1507-1530`: büyüklük farkı yalnız `IsJackpotWin` eşiğinde `PlayJackpot` + 0.45 sn `PulseResult`; normal kazançta ses `PlayChip`. Sonuç şeridi nabzı her kazançta 0.24 sn / %3,5 (`MiniGameJuice.cs:44-45`). Rapor kutlaması da kâr büyüklüğünden bağımsız sabit 12 coin (`NightReportPanel.cs:840-847`). Sokak tablosu kazancı 0.55 sn burst / 0.62 sn kayıp vinyet (`StreetMiniTableView.cs:3259-3297`).
- **Oyuncu etkisi:** Küçük ama sık kazançlarla nadir büyük/ jackpot kazançları aynı hisse sahip; oyuncunun "büyük vurdu" anısı oluşmuyor. Balatro/Luck be a Landlord'da heyecanın motoru olan **değişken ödül kademesi** (küçük tık → orta kutlama → büyük patlama) eksik; bu da "bir spin daha" dürtüsünü ve PX-05 ödül ritmini zayıflatıyor.
- **Öneri:** Net/bahis oranına göre 3 kademeli sunum (hesap değişmeden): **Küçük** (net > 0, < 3×bahis): mevcut 0.6–0.75 sn; **Büyük** (net ≥ 3×bahis veya ≥ $100): 1.0–1.2 sn + 24 coin + altın banner + `win_jingle`, uçan `+$X` sayaçla artsın; **Jackpot** (`IsJackpotWin`): 1.4–1.8 sn konfeti + ekran kenarı altın flaş + büyük pul + jingle, tıklayınca atlanabilir. Rapor kârı büyükse coin/parlama süresi 0.5→0.9 sn ve coin 12→24 artsın. `WinTier(net, bet)` saf fonksiyonu + testler. Kabul: aynı bahisle üç farklı kazanç kademesi görsel/işitsel olarak ayırt edilir.
- **Doğrulama:** `WinTier` EditMode testleri; üç kademe için `[Canlı]` kare dizisi/kayıt; `[Playtest]` "küçük/büyük kazanç ne kadar farklı hissettirdi?" (1–5) ve jackpot tepkisi.
- **İlişki:** V15/V18 (eski mini oyun sunum bulguları; P11A VFX bunu kısmen kapattı), `MiniGameVisualPlanner.IsJackpotWin`; Balatro / Luck be a Landlord referansı.

### İzleme listesi (HCI/V-ID ile örtüşen, tekrar açılmayan PX notları)

| Konu | PX etkisi | İlgili ID |
|---|---|---|
| Mini oyun modalı açıkken dış HUD/Objectives/araç çubuğu parlak ve tıklanabilir | Dikkat yarışı; el sırasında yanlış tıklama riski akışı böler | HCI-B-05, V25 |
| Karakter oluşturma layout regresyonu | İlk oturum fiilen başlamıyor; ana menü/atmosfer yatırımı boşa gidiyor | HCI-A-01, V34/V38–V41 |
| Gazete CONTINUE butonu ekran dışı | İlk mekân ödül anı dead-end'e dönüşüyor | HCI-C-01, V49 |
| Tutorial aynı talimatı 2–3 kez veriyor + statik kapsül | İlk 10 dk bilişsel gürültü, "ne yapacağım" hissi körelir | HCI-B-04, V14/V65 |
| Toast ikon semantiği (başarı "!" ile) + konuk üstüne binme | Başarı hissi yanlış kodlanıyor; gece bağlamı karışıyor | HCI-C-17, V67 |
| Chip seçici çelişkisi / BET $30 iken $25 halkalı / 6. çip "50" | Bahis koyma anında güvensizlik, yanlış miktar hissi | HCI-B-07, V66 |
| Shell prompt "Pick a cup to lift." (el öncesi kilitli) | Tıklanınca tepkisizlik "oyun bozuk" hissi | HCI-B-08, V60 |
| Barbut kuralı karar anında kayboluyor | Risk/ödül okunmuyor → gerilim yerine kumar hissi | HCI-B-09 |
| Telefon $100 IOU belirsizliği / yanlış portre (attempt1 kanıtı; r18'de kare yok) | Kayıp anındaki yardım hissi güveni sarsılıyor | HCI-B-11/12/13 |
| `1280×720` kare seti yok | Küçük ekranda okunurluk/konfor doğrulanamıyor | HCI-B-16, HCI-C-18 |

---

## 5. "Ne Yapılırsa Oyun Belirgin Biçimde Daha Keyifli Olur" (öncelik sırasıyla)

1. **Her elde 0.7–1.4 sn'lik beklenti anı ekle** (makara/çark/kart/zar; tıkla-atla). En yüksek his/emek oranı; PX18-01.
2. **Kazançları kademelendir** (küçük / büyük / jackpot) ve büyük kazanca `win_jingle` + daha uzun konfeti ver; PX18-07.
3. **Milestone ve ilk mekân/unvan anlarını kutla:** raporda rozet/ilerleme şeridi + damga animasyonu + jingle; "Next goal"u soluk satırdan çıkar; PX18-02.
4. **Sesi hayata geçir:** mekân gecesi/PLAN için ambiyans yatağı, menü/sokak için liman+yağmur+uzak synth, `win_jingle`'ı doğru anlara bağla; müzik katmanlarını BACKLOG planına göre başlat; PX18-04.
5. **Dürüst sokak yolunu 4–6 gecede $500'e indirecek şekilde playtest et/aarla** (hileli yol hızlı kalsın); ilk mekân 4–7. gecede gelsin; PX18-03.
6. **Gece sahnesini "çalışan kumarhane" yap:** podyumu örten duvarı kaldır, konukları masaya oturt, P12 coin/fiş/ışık VFX'lerini dolu masalara bağla, her dilimde görünür kazanç tepkisi ver; PX18-06.
7. **Karar sonrası anlık mühür/onay + raporda karar sonuç kartı** ekle; PX18-05.
8. **Hata/çıkış noktalarını kapat** (gazete CONTINUE, Fire onayı, placement hayaleti) — HCI-C-01/C-04/C-11 düzeltmeleri PX-13 ve PX-06'yı doğrudan yukarı çeker.

---

## 6. Dürüstlük, `[Canlı/Playtest gerekli]` Listesi ve HCI/Görsel Örtüşmesi

- **Fun iddiası yok:** `docs/qa/PLAYTEST_NOTES_r18.md` henüz yok; `PLAYTEST_CHECKLIST_r18.md` insan doğrulama kapısı bekliyor. Bu rapor "kanıta dayalı uzman PX değerlendirmesi"dir; oyuncuların ne hissedeceği ancak playtestle kesinleşir.
- **Canlı/playtest doğrulama listesi:**

| No | Ne doğrulanacak | Bağlı bulgu/boyut | Senaryo / ölçüm |
|---|---|---|---|
| L-PX-01 | Mini oyun reveal süresi ve heyecanı: aksiyon→sonuç algısı, "bekledim" hissi | PX18-01, PX-03/PX-04 | Slot spin / rulet spin / blackjack el / Hi-Lo kart açılışı; kronometre + sesli düşünme; heyecan 1–5 |
| L-PX-02 | Küçük/büyük/jackpot kazanç ayrımı | PX18-07, PX-03/PX-05 | Aynı bahisle üç kazanç senaryosu (test fixture); "ne kadar farklı hissettirdi?" 1–5 |
| L-PX-03 | İlk $500 / ilk mekân / milestone tepkisi | PX18-02, PX-05/PX-09 | İlk kez $500'e ulaşma ve ilk mekân satın alma anı; "ne kazandın?" sorusu; `NEXT NIGHT`'a tıklama süresi |
| L-PX-04 | Müzik/ambiyans varlığı ve ses dengesi | PX18-04, PX-03/PX-10 | Menü, sokak, PLAN, 60 sn mekân gecesi, rapor; ses açık/kısık; rahatsız edicilik 1–5 |
| L-PX-05 | Dürüst sokak yolunda $500 süresi ve sıkılma | PX18-03, PX-02/PX-08 | Hilesiz oynayan testçi: hangi gece $500, hangi gecede "sıkıldım" işareti (MASTER T1/T9) |
| L-PX-06 | 60 sn gece izlenebilirliği (1x/2x/3x), VFX ve konuk tepkileri fark ediliyor mu | PX18-06, PX-10/PX-09 | Gece boyunca göz takibi: izledi mi / 3x'e aldı mı; olay pinini/balonu fark etti mi; ekran kaydı |
| L-PX-07 | Karar kartı: 5 sn düşünme, farklı seçim, sonucun hatırlanması | PX18-05, PX-06 | Karar süresi, seçenek dağılımı, "zor muydu?" 1–5, ertesi gece "geçen gece ne seçmiştin?" |

- **HCI/görsel ile örtüşme:** Örtüşen tüm maddeler İzleme listesi ve bulgu kartlarında V/HCI ID'lerine bağlandı; HCI'nın S1 blokerleri (HCI-A-01 karakter oluşturma, HCI-C-01 gazete) bu raporda **yeni bulgu olarak açılmadı**, yalnız PX-01/PX-05/PX-13 puanlarına ve exit yorumuna etkisi yazıldı. HCI sentezi `docs/qa/HCI_REVIEW_r18.md` ile çapraz okunmalıdır.

---

## 7. Delta

- İlk PX raporu; karşılaştırılacak önceki `GAME_FEEL_REVIEW_r17.md` yok. Bu rapor **r18 temel çizgisidir**: ağırlıklı PX skoru **61,7/100**, boyut ortalaması **1,86/3**, 7 açık PX bulgusu, 2 "Karşılanmıyor" boyutu (PX-08, PX-14).
- Sonraki turda (r19 veya fix paketi sonrası) her boyut aynı kanıt türleriyle yeniden puanlanacak; `PX18-01`…`PX18-07` için "açık / kısmen / kapandı (kanıt)" takibi yapılacak.

---

## 8. Sonuç: Genel PX Değerlendirmesi ve Exit/QA Etkisi

- **Genel tablo:** **Temel döngü güçlü ve okunur; sanat/atmosfer kimliği güçlü; kısa-VFX/SFX altyapısı orta; beklenti-ritmi, kazanç kademesi, ödül kutlaması ve işitsel kimlik zayıf; erken oyun temposu (dürüst yol) hedefin gerisinde.** Ağırlıklı PX skoru 61,7/100 "yeterli temel, belirgin iyileştirme alanı" bandındadır; standart §4.4 bilgilendirici bayrağı (`PX skoru < 50` veya `Karşılanmıyor ≥ 3`) tetiklenmemiştir.
- **Exit/QA kararına etkisi (bilgilendirici):** PX raporu exit tablosunda Pass/Fail maddesi değildir; `QA_EXIT_CRITERIA.md` §2 madde 12'deki **insan doğrulama kapısını ikame etmez**. Bununla birlikte r18'de HCI-A-01 (karakter oluşturma) ve HCI-C-01 (gazete CONTINUE) gibi S1 blokerleri PX-01/PX-05/PX-13'ü fiilen baskıladığı için exit raporunda "deneyim kapısı: insan playtesti bekliyor; PX baseline 61,7" notu düşülmelidir. PX skoru ve `PX18-xx` bulguları, insan playtesti (`PLAYTEST_CHECKLIST_r18.md` → `PLAYTEST_NOTES_r18.md`) ve fix önceliklendirmesi için girdi olarak kullanılmalıdır.
- **İnsan playtestinde öncelikli bakılacak 5 şey:**
  1. **İlk 10 dakika:** Karakter oluşturma düzeltildikten sonra yeni oyuncu nereye tıklayacağını bulabiliyor mu; ilk kazanç ve ilk $500 ne kadar sürüyor (dürüst profilde)?
  2. **El heyecanı:** Spin/kart/zar sonucunu beklemek gerilim katıyor mu; küçük ve büyük kazançlar farklı hissediliyor mu; "bir daha" dürtüsü hangi anda geliyor?
  3. **60 sn gece:** Oyuncu geceyi izliyor mu yoksa 2x/3x'e alıp geçiyor mu; masalarda kazanç/olay ankrajları fark ediliyor mu?
  4. **Karar kartı:** 5 sn düşünme/tartışma oluyor mu, seçenekler dağılıyor mu, seçim sonrası etki hissi ve ertesi gece hatırlanması var mı?
  5. **Ödül ve ses:** İlk $500 / ilk mekân / milestone anında tepki ne; müzik/ambiyans var olmadığı için oyun "sessiz" mi geliyor; `NEXT NIGHT`'a sormadan basılıyor mu (bir gece daha)?

### Öz-denetim
- [x] 14 PX boyutu puanlandı; ağırlıklı skor ve karar etiketleri standartla uyumlu (0–3, ağırlık toplamı 100).
- [x] 7 bulguda kanıt (kare/kod/sayı) + oyuncu etkisi + sınıf + zorluk + öneri + doğrulama var; PX18 ID formatı kullanıldı.
- [x] `[Canlı/Playtest gerekli]` oranı sayıyla verildi (14/14 boyut, 7/7 bulgu); insan playtest notu yokluğu açıkça yazıldı; kesin "fun" iddiası yok.
- [x] V-ID ve HCI bulguları tekrar açılmadı, linklendi; eksik/örtük kareler kapsam bölümünde listelendi.
- [x] Kod/asset değişikliği, Unity kullanımı, başka dosyalara dokunma yok; yalnız bu rapor ve standart dosyası eklendi. AI/model atfı yok.

# House Edge — HCI Değerlendirmesi (Tur r18) — Sentez

- **Tarih / sentez:** 18 Aralık 2026 · HCI-S (taze oturum, salt okunur değerlendirme; yalnız bu doküman)
- **Commit / kare seti:** `6459b6e` retest kareleri `references/out/onizleme/r18/` (68 PNG, 1920×1080, 23:38–23:46). `r18_attempt1/` yalnız `21_phone.png` (r18'de yok), gerileme karşılaştırması ve eski kare notları için; `ahmet/` ve `r17/` yalnız `_ESKI` V-ID referansı için kullanıldı.
- **Girdiler:** `HCI_GAME_UX_STANDARD.md` (v1), `QA_EXIT_CRITERIA.md`, A/B/C değerlendirici raporları (`qa18/hci/A_giris_kimlik.md`, `B_sokak_minioyun.md`, `C_mekan_rapor_harita.md`), `qa18/smoke_retest_notes.md`, `qa18/logs/smoke_r18_retest.log`, `qa18/lint_r18_summary.md`, `qa18/diagnose_smoke.md`, `docs/qa/VISUAL_AUDIT_2026-12-17.md`.
- **Yöntem:** A+B+C ham bulguları dedupe → `HCI18-01…39` (S1 → S2 → S3, akış sırası) → B'nin r18 kareleriyle teyidi (kareler `read` ile açıldı) → V-ID/lint/smoke eşleme → yanlış pozitif filtresi → fix paketleri + kapsama boşlukları. Etkileşim/kod çıkarımları `[Canlı]` / `[Kod]` etiketli.
- **Not — QA18 retest fix süreci:** InstantEventCard modalı, venue raporu, relocate timeout, `02_character` layout, organic `$500` ve `09e/26d` kare temizliği düzeltme sürecindedir. Bunlar raporda **`DÜZELTME SÜRECİNDE`** işaretlendi; **kapanmış sayılmadı**.

## 1. Özet Sayılar

| Ölçüt | Ham (A+B+C) | Dedupe sonrası |
|---|---:|---:|
| Bulgu | 42 (A 6 · B 18 · C 18) | **39** |
| S1 (şiddet 3–4) | 2 (A 1 · B 0 · C 1) | **2** |
| S2 (şiddet 2) | 32 (A 3 · B 15 · C 14) | **29** |
| S3 (şiddet 1) | 8 (A 2 · B 3 · C 3) | **8** |
| HRS toplamı (0–36) | A 10 · B 21 · C 22 | **24** (yüksek risk bandı) |
| En yüksek ERP | 4 | **4** (KALDI) |
| KAPANDI / GEÇERSİZ (bulgu düzeyi) | — | **0** (yalnız 1 alt iddia geçersiz: B-07 "6. çip '50'") |
| DÜZELTME SÜRECİNDE | — | **3** (HCI18-01, HCI18-22, HCI18-23) |
| AÇIK | — | **36** |
| `[Canlı]` / retest gereken | — | **14** bulgu + §6 canlı listesi |

**Dedupe birleştirmeleri:** A-01 → `HCI18-01` (lint `dominant-color` + smoke notes #1 + smoke PASS maskesi); C-01 + C-15 → `HCI18-02` (gazete dead-end + şablon kusurları aynı ekran/kök); B-11 + B-12 + B-13 → `HCI18-16` (telefon paneli: yanlış portre + metin çakışması/kontrast + belirsiz `$100` teklifi); C-06 + lint/`InstantEventCard@21` (9 kare) → `HCI18-23` (anlık olay modalı + sonuç kartı). B'nin `L-07` notu (Venue mini oyunları) bulgu değil kapsama boşluğu olarak §6'ya taşındı.

**HCI-B r18 doğrulama özeti:** 18 ham bulgudan **14'ü r18 kareleriyle doğrulandı** (B-07 ve B-15 kısmen; alt iddia düzeltmeleri aşağıda), **3'ü (telefon: B-11/12/13) r18'de kare yok — kapatılmadı, `[Canlı/retest gerekli]`**, **0'ı tamamen düştü/kapandı**. B-07'nin "6. altın çip '50' yazıyor" alt iddiası r18'de geçersizdir (r18 CHIP RAIL `$500` gösteriyor; alt sıradaki 6. çip soluk/etiketsiz). B'nin `r18_attempt1` + `ahmet` `_ESKI` karelerine dayanan saha/venue mini oyun yorumları r18 kareleriyle yeniden kontrol edildi.

| B-ID | HCI18 | r18 sonucu | Not |
|---|---|---|---|
| B-01 | 06 | `[r18 doğrulandı]` | 4 nokta ayrık (x≈500/735/1290/1570); Barbut duvarı kopuk, Shell masa, High-card fener küçük → V69 kısmen giderildi |
| B-02 | 07 | `[r18 doğrulandı]` | Tooltip (750–1105) kuyruğu x≈928; Hi-Lo prop merkezi x≈735 → boş kaldırıma bakıyor |
| B-03 | 08 | `[r18 doğrulandı]` | 5 özdeş plaket; Kara Necmi tıklanamaz, PLAY yalnız hover'da |
| B-04 | 09 | `[r18 doğrulandı]` | 03'te 3 tekrar; `07_hud_goal` (Night 2) ve 04'te statik "Pick a corner to play." duruyor |
| B-05 | 10 | `[r18 doğrulandı]` | Tüm masa karelerinde HUD/Objectives/alt bar tam parlaklıkta (04 ile aynı RGB) |
| B-06 | 11 | `[r18 doğrulandı]` | 03_street_hand'da el açıkken START HAND parlak yeşil; 05c/05h'de Roll dice koyu-yeşil/düşük kontrast |
| B-07 | 12 | `[r18 doğrulandı — kısmen]` | BET $30 + $25 halkası + çift CHIP RAIL doğrulandı; "6. çip '50'" **r18'de yok** (rail `$500`) |
| B-08 | 13 | `[r18 doğrulandı]` | 05d el öncesi "Pick a cup to lift." + START HAND; kod idle metni farklı |
| B-09 | 14 | `[r18 doğrulandı]` | 05c/05h'de "Pays 2x, a 7 refunds" yok; Under/Over oransız |
| B-10 | 15 | `[r18 doğrulandı]` | 06_street_report: KEY METRICS 0.0/0%/0% ↔ HUD 1.0/0%/50%; "Necmi odd jobs +$30" açıklamasız |
| B-11 | 16 | `[r18'de yok — kapatılmadı]` | r18'de `21_phone` yok (telefon tetiklenmedi); yalnız `r18_attempt1/21_phone.png` + kod |
| B-12 | 16 | `[r18'de yok — kapatılmadı]` | Aynı kare; metin telefon görseli üstünde, alt satır ~2:1 |
| B-13 | 16 | `[r18'de yok — kapatılmadı]` | Aynı kare + kod; tetik `< $100` vs IOU `< $10` |
| B-14 | 34 | `[r18 doğrulandı]` | Tutorial/04 "craps" ↔ "Barbut wall" ↔ başlık "BARBUT" ↔ katalog "Street Craps Table" |
| B-15 | 35 | `[r18 doğrulandı — kısmen]` | "Pot x1,00", "x1,91", "x2,68" r18'de var; "Cheat fizzled (Poor) — play it honest." sürüyor |
| B-16 | 17 | `[Kod + r18 ayarlar]` | 27*'de yalnız ses/görüntü/tips; hile hız/alternatif ayarı yok (D-08) |
| B-17 | 36 | `[r18 doğrulandı]` | 05d: "3.15× Right cup", "0 Wrong cup", CHEAT kartı ipucunu tekrar ediyor |
| B-18 | 18 | `[r18 doğrulandı]` | 03/04/07'de "Clean Fingers 0/3"; mekanik 3 başarılı hile |

## 2. Heuristik Bazında Özet (Dedupe Sonrası)

| HCI | Ad | Bulgu | S1 | S2 | S3 | En yüksek şiddet | HRS (0–3) | Öne çıkan ekran(lar) |
|---|---|---:|---:|---:|---:|---:|---:|---|
| HCI-01 | Mekânsal tutarlılık & gerçek-dünya mantığı | 2 | 0 | 2 | 0 | 2 | 2 | `04_street_scene`, `06/25/26_*night` |
| HCI-02 | Keşfedilebilirlik & affordance | 9 | 1 | 6 | 2 | **4** | **3** | `02*`, `04`, `15`, `26c/d`, `08b/24`, `22`, `19` |
| HCI-03 | Görünürlük & geri bildirim | 3 | 0 | 2 | 1 | 2 | 2 | `05d_shell`, `26d`, `09_continue` |
| HCI-04 | Öğrenilebilirlik & tutorial | 1 | 0 | 1 | 0 | 2 | 2 | `03_tutorial`, `04`, `07_hud_goal` |
| HCI-05 | Tutarlılık & standartlar | 7 | 0 | 4 | 3 | 2 | 2 | `27*`, `21_phone`, `16*`, `17*`, `05*` |
| HCI-06 | Kullanıcı kontrolü & özgürlük | 2 | 1 | 1 | 0 | **4** | **3** | `20_newspaper`, `03_street_hand`, `05c/d` |
| HCI-07 | Hata önleme & kurtarma | 4 | 0 | 4 | 0 | 2 | 2 | `09_continue`, `05*`, `15/09_venue_plan`, `17` |
| HCI-08 | Bilişsel yük & bilgi mimarisi | 2 | 0 | 2 | 0 | 2 | 2 | `03/04/07`, `18_ranking` |
| HCI-09 | Ekonomi şeffaflığı & güven | 6 | 0 | 5 | 1 | 2 | 2 | `23_save_slots`, `05c/05h`, `06_street_report`, `09_venue_plan`, `10b` |
| HCI-10 | Oyun döngüsü & anlamlı seçimler | 1 | 0 | 1 | 0 | 2 | 2 | `12d/12e_report` |
| HCI-11 | Erişilebilirlik & kapsayıcılık | 2 | 0 | 1 | 1 | 2 | 2 | `05b/d`, `16*`, `09f` |
| HCI-12 | Anlatı / ton tutarlılığı | 0 | 0 | 0 | 0 | 0 | 0 | Telefon/zaman çizgisi bulguları HCI-05/09 altında |
| **Toplam** | | **39** | **2** | **29** | **8** | **4** | **24** | ERP 4 → **KALDI** |

## 3. Bulgu Kartları

### S1 — Bloklayan (şiddet 3–4)

### HCI18-01 — Karakter oluşturma ekranı ekran dışına kaymış: NEW GAME akışı bloke (regresyon)
- **HCI:** HCI-02 (yan: HCI-06, HCI-08, HCI-11) · **Şiddet:** 4 (S1) · **Durum:** DÜZELTME SÜRECİNDE (QA18 retest fix) · **Etiket:** `[Kare]` `[r18 doğrulandı]` `[Kod]`
- **Kare/kanıt:** `r18/02_character.png`, `02b`, `02c`, `02d` — dört karede ekranın ~%84'ü düz `#203040`; içerik `x=910–1919, y=490–1079`'a sıkışmış; başlık "CREATE YOUR…" sağdan kesik; `APPEARANCE` kartı alttan kesik (Skin tone/Starter outfit yok); `NAME | Lucky Tony` sağdan kesik; 4/5 adımı, `BOSS PROFILE`, `BACK/RANDOMIZE/CANCEL/NEXT/START GAME` görünmüyor. `r18_attempt1/02_character.png` doğruydu → `6459b6e` prefab yeniden üretimi gerilemesi. Lint: 4 karede `dominant-color` (%83) + düşük kenar; smoke notları #1; smoke PASS'leri programatik `onClick` ile maskelenmiş.
- **Etki/öneri:** `NEW GAME`'e basan oyuncu fareyle oyuna başlayamaz (ilk oturum akışı dead-end). **Öneri türü:** Kod + UI — `CharacterCreationPanel.prefab` kök RectTransform stretch onarımı + `SceneBuilder` yeniden üretim + görünürlük/bbox EditMode testi. **Doğrulama:** r19 `02/02b/02c/02d` üç kolonlu düzende + `[Canlı]` fareyle Randomize→Next×4→Start Game. **Alias/İlişki:** HCI-A-01; lint `dominant-color`; smoke notları #1; V34/V38–V41 yeniden doğrulanacak.

### HCI18-02 — Gazete modalı: CONTINUE ekran dışında ve kapatma yolu yok (dead-end) + basılmamış şablon
- **HCI:** HCI-06 (yan: HCI-02, HCI-03, HCI-11, HCI-12) · **Şiddet:** 4 (S1) · **Durum:** AÇIK · **Etiket:** `[Kare]` `[r18 doğrulandı]` `[Kod]` `[Canlı/retest gerekli]`
- **Kare/kanıt:** `r18/20_newspaper.png` — sayfa `x≈645–1275, y≈80–920`; beklenen `ContinueRectOnScreen (820,970,280×56)` bölgesinde buton yok (düz koyu scrim); prefab kökü `100×100`/merkez anchor olduğundan `CloseButton (820,−970)` ekran dışında; `NewspaperPanel.cs`'de `StretchRoot`/ESC/Space/sayfa kapatma yok. Şablon kusurları aynı karede: sağ sütunda 4–6 boş ikon yuvası, boş drop-cap karesi, "ALSO INSIDE" üst çizgiyle kesik, "Late fog warning" çerçeve kutusuna sıkışmış. Lint hızlı kontrol #8; smoke `DismissNarrative` programatik kapattığı için görünmemiş.
- **Etki/öneri:** İlk mekân satın alımında oyuncu gazetede kilitli kalır, PLAN'a geçemez. **Öneri türü:** Kod + UI + Sanat — `CutscenePlayer.StretchRoot` eşdeğeri/tam ekran prefab + `Escape/Space/Enter` kapatma; boş yuvaları doldur/kaldır, drop-cap ve ALSO INSIDE hizası. **Doğrulama:** r19 `20_newspaper` (buton görünür, şablon temiz) + `[Canlı]` ilk mekân satın alımında fareyle kapatma + EditMode kapatma testi. **Alias/İlişki:** HCI-C-01 + HCI-C-15; V49; lint #8.

### S2 — Şiddet 2 (29 bulgu)

### HCI18-03 — Ana menüden açılan ayarlarda kapatma etiketi "RESUME / ESC · RESUME"
- **HCI:** HCI-05 (yan: HCI-02, HCI-06) · **Şiddet:** 2 (S2) · **Durum:** AÇIK · **Etiket:** `[Kare]` `[r18 doğrulandı]`
- **Kare/kanıt:** `r18/27_settings.png`, `27b`, `27c` — başlık `SETTINGS`, sağ üst `ESC · RESUME`, altta altın `RESUME`; arka plan ana menü (`MainMenuPanel`), duraklatılmış oyun yok; aynı panel oyun içi pause'da da kullanılıyor.
- **Etki/öneri:** Oyuncu "ne devam edecek?" tereddüdü yaşar. **Öneri türü:** UI + Kod + Metin — ana menüde `CLOSE/DONE` (`ESC · CLOSE`), oyun içi pause'da `RESUME`. **Doğrulama:** r19 `27*` (menü) + oyun içi pause karesi `[Canlı]`. **Alias/İlişki:** HCI-A-03; V43.

### HCI18-04 — Kayıt yuvalarında negatif bakiye pozitifle aynı yeşil "ödül" çipinde
- **HCI:** HCI-09 (yan: HCI-05, HCI-11) · **Şiddet:** 2 (S2) · **Durum:** AÇIK · **Etiket:** `[Kare]` `[r18 doğrulandı]`
- **Kare/kanıt:** `r18/23_save_slots.png` — AUTOSAVE `Hotel Basement · $78,102` yeşil çip; SLOT 1 `Back Room · -$9,672` aynı yeşil çip, aynı coin ikonu; `SaveSlotsPanel.BuildCard` her zaman `ChipTone.Green`.
- **Etki/öneri:** Borçlu kayıt ilk bakışta olumlu görünür, yanlış slot seçilebilir. **Öneri türü:** Kod + UI — `cash < 0` için kırmızı/turuncu çip + uyarı ikonu/`DEBT`. **Doğrulama:** r19 `23_save_slots` + EditMode negatif değer testi. **Alias/İlişki:** HCI-A-02; V42.

### HCI18-05 — Kayıt varken ana menüde birincil CTA hâlâ NEW GAME; otomatik kayıt uyarısız ezilme riski
- **HCI:** HCI-07 (yan: HCI-02, HCI-08) · **Şiddet:** 2 (S2) · **Durum:** AÇIK · **Etiket:** `[Kare]` `[r18 doğrulandı]` `[Kod]` `[Canlı]`
- **Kare/kanıt:** `r18/09_continue.png` — `CONTINUE` krem/outline ikincil, en güçlü ağırlık dolgun altın `NEW GAME`'de; `NEW GAME` doğrudan karakter oluşturmayı açıyor, otomatik kayıt uyarısı/onayı yok; `GameSession.StartNewGame` kayıt silmiyor, `SaveNightEnd` otomatik kaydı eziyor.
- **Etki/öneri:** Kayıtlı oyuncu alışkanlıkla NEW GAME'e basıp ilerlemesini kaybedebilir. **Öneri türü:** Kod + UI + Metin — kayıt varken `CONTINUE` birincil; NEW GAME'de "autosave overwritten at next night; manual slots safe" onayı. **Doğrulama:** r19 `09_continue` + `[Canlı]` mevcut autosave'le New Game → gece bitir → kart karşılaştır. **Alias/İlişki:** HCI-A-04; yeni.

### HCI18-06 — Sokak noktaları ayrıştı ama prop'lar hâlâ "yapıştırılmış diorama"; Barbut duvarı kopuk, Shell masa, High-card feneri küçük
- **HCI:** HCI-01 (yan: HCI-02, HCI-12) · **Şiddet:** 2 (S2) · **Durum:** AÇIK · **Etiket:** `[Kare]` `[r18 doğrulandı]`
- **Kare/kanıt:** `r18/04_street_scene.png` (aynı: `03_tutorial`, `07_hud_goal`) — noktalar x≈500/735/1290/1570 (aralar 235–545 px; V69 "aynı dar köşe" büyük ölçüde aşıldı); ancak Barbut duvarı binadan kopuk tuğla levha + küçük masa (zemine temas gölgesi yok), "Shell box" sandık değil katlanır masa, High-card lambası asma dekoratif tabelalar arasında küçük yeşil fener; dört oyun aynı kaldırımda.
- **Etki/öneri:** Yön bulma etiketlerle çalışıyor; sokak hâlâ "karton fon üstüne panayır" okunuyor. **Öneri türü:** Sanat + Kod — Barbut duvarını cepheye bitişik niş yap, Shell prop/etiketini eşle, High-card'a kendi standı, dekoratif tabelaları uzaklaştır. **Doğrulama:** r19 `04_street_scene` + V69 kapanış karesi. **Alias/İlişki:** HCI-B-01; V69 (kısmen giderildi), V10, V11, V13; pilot HCI-P-01.

### HCI18-07 — Hi-Lo tooltip kuyruğu prop'tan ~195 px sağda boş kaldırıma bakıyor
- **HCI:** HCI-02 (yan: HCI-01, HCI-08) · **Şiddet:** 2 (S2) · **Durum:** AÇIK · **Etiket:** `[Kare]` `[r18 doğrulandı]` `[Kod]`
- **Kare/kanıt:** `r18/04_street_scene.png` — tooltip kartı `(755,375)–(1105,497)`, elmas kuyruk `(928,500)`; Hi-Lo case prop merkezi x≈735; kuyruk Hi-Lo ile Kara Necmi arasındaki boşluğa düşüyor. Kod: `TooltipRect x=750` (merkez 930), `propGroundX=735`.
- **Etki/öneri:** Bilgi kartı yanlış prop'a/Necmi'ye bağlanır; hover–seçim bağı zayıflar. **Öneri türü:** Kod — tooltip'i `PropVisibleRect.center.x − TooltipWidth/2` ile hesapla (Hi-Lo x≈555). **Doğrulama:** r19 `04_street_scene` + `|kuyruk−prop merkez| ≤ 24 px` layout testi. **Alias/İlişki:** HCI-B-02; V12.

### HCI18-08 — Tıklanabilir oyun noktaları ile tıklanamayan Kara Necmi plaketi aynı dilde; tıklanabilirlik yalnız hover'da
- **HCI:** HCI-02 (yan: HCI-11) · **Şiddet:** 2 (S2) · **Durum:** AÇIK · **Etiket:** `[Kare]` `[r18 doğrulandı]` `[Kod]` `[Canlı]`
- **Kare/kanıt:** `r18/04_street_scene.png`, `03_tutorial` — beş özdeş lacivert-altın plaket: dördü oyun noktası, "Kara Necmi" tıklanamayan NPC; kalıcı oyun ikonu/PLAY yalnız hover edilen Hi-Lo'da; `StreetSpotView` yalnız `IPointerEnter/Exit`, klavye odağı yok.
- **Etki/öneri:** Oyuncu Necmi'ye tıklayıp tepki alamayabilir; klavye kullanıcısı noktalara ulaşamaz. **Öneri türü:** UI + Kod — oyun noktalarına kalıcı ikon/rozet, NPC plaketini farklı ikon/renk, görünür focus + Tab/1–4. **Doğrulama:** r19 `04_street_scene` + `[Canlı]` hover/focus/tıklama. **Alias/İlişki:** HCI-B-03; V12, V14.

### HCI18-09 — Tutorial aynı yönergeyi 2–3 kez veriyor; statik "Pick a corner to play." kapsülü bağlamdan bağımsız kalıyor
- **HCI:** HCI-04 (yan: HCI-05, HCI-11) · **Şiddet:** 2 (S2) · **Durum:** AÇIK · **Etiket:** `[Kare]` `[r18 doğrulandı]`
- **Kare/kanıt:** `r18/03_tutorial.png`: kapsül "Pick a corner to play." + Necmi "Press Got it, then pick a corner game."; `r18/04_street_scene.png`: aynı kapsül + gövde + alt ipucu "Click a street game, then set your bet." → aynı adım 3 kez; `r18/07_hud_goal.png` (Night 2) kapsül hâlâ duruyor; ipucu 18 px açık gri krem üzerinde baskın piksel ~2.9:1 (720p'de 12 px).
- **Etki/öneri:** Hangi satırın aktif yönerge olduğu belirsiz; ilk 10 dk gürültülü. **Öneri türü:** UI + Metin — panel açıkken statik kapsülü gizle, tek cümle, `GOT IT` ile birebir yazım, yardımcı satırı koyulaştır, tutorial sonrası kapsülü kaldır. **Doğrulama:** r19 `03_tutorial`, `07_hud_goal`. **Alias/İlişki:** HCI-B-04; V14, V65 (kısmen), pilot HCI-P-02.

### HCI18-10 — Mini masa modalı açıkken üst HUD, Objectives ve alt araç çubuğu tam parlaklıkta ve tıklanabilir
- **HCI:** HCI-06 (yan: HCI-08) · **Şiddet:** 2 (S2) · **Durum:** AÇIK · **Etiket:** `[Kare]` `[r18 doğrulandı]` `[Kod]` `[Canlı]`
- **Kare/kanıt:** `r18/03_street_hand`, `05_street_minitable_hilo`, `05c_craps`, `05d_shell`, `05h_craps_new` — modal açıkken HUD/Objectives/alt bar zeminleri `04_street_scene` ile aynı RGB; END NIGHT görünmüyor (iyi), ancak `NarrativeModalChrome.CanvasRootOrder` HUD'ı modal üstüne taşıyor, `HudController` handler'larında modal koruması yok.
- **Etki/öneri:** El sürerken araç çubuğundan yanlış panel/toast açma riski; görsel ağırlık yarışı. **Öneri türü:** Kod + UI — modal açıkken HUD/Objectives/araç çubuğunu scrim altında soluklaştır + raycast kapat. **Doğrulama:** r19 `05d_shell` + `[Canlı]` modal açıkken araç çubuğu tıklama. **Alias/İlişki:** HCI-B-05; V25; pilot HCI-P-04.

### HCI18-11 — Pasif butonlar aktif gibi: el açıkken START HAND, çağrı öncesi Roll dice yeşil; tıklama sessizce yutuluyor
- **HCI:** HCI-02 (yan: HCI-03, HCI-07) · **Şiddet:** 2 (S2) · **Durum:** AÇIK · **Etiket:** `[Kare]` `[r18 doğrulandı]` `[Kod]` `[Canlı]`
- **Kare/kanıt:** `r18/03_street_hand.png` — el açık (6♣, Higher/Lower görünür, çipler soluk) ama `START HAND` parlak yeşil; `r18/05c_craps.png` ve `05h_craps_new.png` — `START HAND` yanında `Roll dice` yeşil/düşük kontrast; kod `OnStartHandClicked` el açıkken sessiz `return`, Roll dice `interactable=false` iken geri bildirim yok.
- **Etki/öneri:** Oyuncu parlak butona basar, hiçbir şey olmaz; hangi CTA aktif belirsiz. **Öneri türü:** Kod + UI — el açıkken START HAND gizli/pasif "HAND IN PROGRESS"; Roll dice çağrı öncesi belirgin disabled + tıklamada ipucu/toast. **Doğrulama:** r19 `03_street_hand`, `05c`, `05h` + `[Canlı]`. **Alias/İlişki:** HCI-B-06; V66 (kısmen).

### HCI18-12 — Çipler "seç" değil "bahse ekle"; BET $30 iken $25 halkalı, Hi-Lo'da çift seçim göstergesi
- **HCI:** HCI-07 (yan: HCI-02, HCI-05, HCI-09) · **Şiddet:** 2 (S2) · **Durum:** AÇIK · **Etiket:** `[Kare]` `[r18 doğrulandı]` `[Kod]`
- **Kare/kanıt:** `r18/05_street_minitable_hilo.png`, `03_street_hand`, `05c`, `05d` — alt sıra `+ $10 $25(altın halka) $50 $100 + altın çip`, `BET $30`; sağda `CHIP RAIL` aynı set ve yine `$25` halkalı, `raycastTarget=false`; rehber "1 Pick a chip"; kod ekleme yapıyor, halka `bet`'ten küçük/eşit en büyük çip. **r18 notu:** CHIP RAIL `$500` yazıyor; eski "6. çip '50'" iddiası r18'de geçersiz.
- **Etki/öneri:** Oyuncu tıkladığı çipi bahis sanar; tavan kırpması/niyet dışı bahis; iki panel arasında etkileşimli olan belirsiz. **Öneri türü:** Kod + UI — "seç" davranışı ya da açık "+$X ekle" etiketi, halkayı son eklenen çipe bağla; rail'i kaldır/salt bilgi yap. **Doğrulama:** r19 `05_street_minitable_hilo` + EditMode bet testi + `[Canlı]`. **Alias/İlişki:** HCI-B-07; V66; alt iddia geçersiz.

### HCI18-13 — Shell el öncesi "Pick a cup to lift." diyor ama kupalar START HAND'e kadar kilitli
- **HCI:** HCI-03 (yan: HCI-02, HCI-07) · **Şiddet:** 2 (S2) · **Durum:** AÇIK · **Etiket:** `[Kare]` `[r18 doğrulandı]` `[Kod]` `[Canlı]`
- **Kare/kanıt:** `r18/05d_shell.png` — el öncesi (`START HAND` görünür, `BET $21`, cash $145): kupa çukurunun üstünde "Pick a cup to lift."; kodda idle metin `"Choose a bet and press START HAND."`, kupalar `SetCupsPlayable(false)` ve `OnCupClicked` el yokken `return`.
- **Etki/öneri:** Oyuncu prompt'un dediğini yapar, tepki alamaz; "oyun bozuk" izlenimi. **Öneri türü:** Kod + UI — açılışta idle prompt'un gerçekten basılmasını garanti et, el öncesi kupa alanına hafif scrim/ipucu, tıklamada toast. **Doğrulama:** r19 `05d_shell` + `[Canlı]` kupa tıklama. **Alias/İlişki:** HCI-B-08; V60 (kısmi).

### HCI18-14 — Barbut'ta "Pays 2x, a 7 refunds" kuralı karar anında kayboluyor; Under/Over butonlarında oran yok
- **HCI:** HCI-09 (yan: HCI-04) · **Şiddet:** 2 (S2) · **Durum:** AÇIK · **Etiket:** `[Kare]` `[r18 doğrulandı]` `[Kod]`
- **Kare/kanıt:** `r18/05c_craps.png` — "Pick under or over 7, then roll.", `UNDER 7`/`OVER 7` oransız, bilgi şeridi boş; `r18/05h_craps_new.png` — "Over 7 chosen — roll!", 2× ödeme/7 iadesi hiçbir yerde yok; kural metni yalnız `handOpen=false` iken gösteriliyor.
- **Etki/öneri:** Oyuncu risk/ödülü karar anında göremez; 7 gelince iade mi kayıp mı belirsiz. **Öneri türü:** Metin + UI — kural/ödeme satırını el içinde kalıcı tut, butonlara kısa oran etiketi, aktif varyantı yaz. **Doğrulama:** r19 `05c`, `05h`. **Alias/İlişki:** HCI-B-09; yeni.

### HCI18-15 — Sokak raporu "KEY METRICS" HUD ile çelişiyor (delta mı seviye mi belirsiz); "Necmi odd jobs +$30" açıklamasız
- **HCI:** HCI-09 (yan: HCI-05, HCI-03, HCI-08) · **Şiddet:** 2 (S2) · **Durum:** AÇIK · **Etiket:** `[Kare]` `[r18 doğrulandı]` `[Kod]`
- **Kare/kanıt:** `r18/06_street_report.png` — KEY METRICS Reputation `0.0`, Heat `0%`, Customer Trust `0%`; arkadaki HUD `1.0 / 0% / 50%`; kod deltaları `+/−` veya "değişim" etiketsiz basıyor; "Necmi odd jobs +$30" görünür iş olmadan ≥6 el otomatik stipend'i, nedeni yazmıyor. (Grafik/banner animasyon ara değeri −$40; log/net −$86; aritmetik tutuyor.)
- **Etki/öneri:** Oyuncu Trust'ın %50→%0 düştüğünü sanar; "+$30 nereden?" yanıtsız. **Öneri türü:** UI + Kod + Metin — başlık "CHANGES TONIGHT (Δ)", sıfır "±0/no change", odd jobs alt açıklama/tooltip. **Doğrulama:** r19 `06_street_report` + hesap testi. **Alias/İlişki:** HCI-B-10; V54 (kapandı), V63, V30.

### HCI18-16 — Telefon paneli: yanlış portre (komiser), metin telefon görselinin üstünde (~2:1), `$100` teklifi belirsiz ve mekanikle uyumsuz
- **HCI:** HCI-05 (yan: HCI-06, HCI-09, HCI-11, HCI-12) · **Şiddet:** 2 (S2) · **Durum:** AÇIK — r18'de kare yok · **Etiket:** `[r18'de yok — kapatılmadı]` `[r18_attempt1 + Kod]` `[Canlı/retest gerekli]`
- **Kare/kanıt:** Yalnız `r18_attempt1/21_phone.png` (r18'de telefon tetiklenmedi; `PhoneCallPanel` kodu değişmedi): başlık "Kara Necmi" ama portre üniformalı komiser (prefab varsayılanı; `Resources.Load` null), metin telefon üstüne biniyor, alt satır ~1.97:1, tek buton `HANG UP`, kabul/ret yok; tetik Cash < $100 iken açılıyor, IOU yalnız gece sonu Cash < $10 ise oluşuyor. HUD $3,000 top-up artefaktı (`diagnose_smoke.md`).
- **Etki/öneri:** Mentor polis olarak görünür, teklif okunmaz/anlaşılmaz, akış zorunlu duraklamaya girer. **Öneri türü:** Sanat + Kod + UI + Metin — portre sözlüğü doğru sprite, ayrı koyu metin alanı ≥4.5:1, açık `Take/Decline` veya otomatik IOU koşulunu yaz, X/ESC, tetik–sonuç eşle. **Doğrulama:** r19 `21_phone` + `[Canlı]` Cash $50/$5 gecesi + rapor satırı. **Alias/İlişki:** HCI-B-11 + B-12 + B-13; pilot HCI-P-05; V69 dışı.

### HCI18-17 — Hile mekanikleri yalnız klavye + zamanlama/dizi; hız/yardım ayarı veya fare alternatifi yok
- **HCI:** HCI-11 (yan: HCI-06) · **Şiddet:** 2 (S2) · **Durum:** AÇIK (D-08 tasarım kararı gözden geçirilmeli) · **Etiket:** `[Kare]` `[Kod]` `[Canlı]`
- **Kare/kanıt:** `r18/05b_cheat_bar` (SPACE barı), `05d_shell` ("Cheat: type 3 N R 9"), `05c_craps` ("stop the sweep"); `r18/27_settings` yalnız ses/fullscreen/tips içeriyor; `StreetCheatTiming` taban 0.35 sn, fare alternatifi/ayar yok.
- **Etki/öneri:** Motor/klavye erişimi kısıtlı oyuncular sokak ekonomisinin merkezindeki hile yolunu kullanamaz. **Öneri türü:** Kod + UI (tasarım kararı) — Ayarlar'a Assist: geniş pencere/yavaş mod/dizi tekrarı veya fare alternatifi. **Doğrulama:** ayar karesi + `[Canlı]` hile erişilebilirlik testi. **Alias/İlişki:** HCI-B-16; D-08.

### HCI18-18 — Objectives'te "Clean Fingers 0/3" yanıltıcı ve açıklamasız: aslında 3 başarılı hile
- **HCI:** HCI-08 (yan: HCI-04, HCI-05, HCI-09) · **Şiddet:** 2 (S2) · **Durum:** AÇIK · **Etiket:** `[Kare]` `[r18 doğrulandı]` `[Kod]`
- **Kare/kanıt:** `r18/03_tutorial`, `04_street_scene`, `07_hud_goal` — Objectives üçüncü satır "Clean Fingers 0/3"; kod mileston "Pull off 3 street cheats without getting caught" (ödül `CheatSkill`); isim hile yapmamayı çağrıştırıyor, tooltip/açıklama yok.
- **Etki/öneri:** Oyuncu hedefi nasıl ilerleteceğini anlamaz veya "hile yapmayacağım" diye yorumlar. **Öneri türü:** Metin + UI + Veri — etiketi mekanikle uyumlu yap veya kısa tooltip ("pull off 3 cheats uncaught") + ödül ipucu. **Doğrulama:** r19 `03_tutorial`. **Alias/İlişki:** HCI-B-18; yeni.

### HCI18-19 — PLAN "READY TO OPEN?" uyarılarıyla `OPEN NIGHT` aktif görünümü çelişiyor; uyarı yalnız geçici toast'a düşüyor
- **HCI:** HCI-07 (yan: HCI-03, HCI-02, HCI-05) · **Şiddet:** 2 (S2) · **Durum:** AÇIK · **Etiket:** `[Kare]` `[r18 doğrulandı]` `[Kod]` `[Canlı]`
- **Kare/kanıt:** `r18/15_placement_ghost.png` — "No table placed" + "4 piles to clean" + "$0 REVENUE / −$20 NET" iken `OPEN NIGHT` tam altın; `09_venue_plan`, `09e`, `09f` — "2 need dealer" + "2 piles to clean" iken aynı altın buton; `25b`, `26b`, `26d` aynı; kod `OnOpenNightClicked` engelde toast, krupiyesizde gece açılıyor + 3.5 sn `WarnToast`; "2 tables active" ↔ "2 need dealer" çelişkisi.
- **Etki/öneri:** Oyuncu boşa tıklar veya eksik masayla gece başlatır; gelir beklenenin altında kalır. **Öneri türü:** Kod + UI — `CanOpenNight=false` iken butonu belirgin disabled + tooltip (veya "OPEN ANYWAY" onayı), başlığı "NOT FULLY READY", masa çiplerini tek kaynaktan türet. **Doğrulama:** r19 `15`, `09_venue_plan` + `[Canlı]` iki durumda tıklama. **Alias/İlişki:** HCI-C-02; yeni (H-20 davranışı).

### HCI18-20 — PLAN net tahmini ile gelir arasındaki fark (gizli sabit giderler) ve "NIGHTLY UPKEEP" etiketi açıklanmıyor
- **HCI:** HCI-09 (yan: HCI-05, HCI-08) · **Şiddet:** 2 (S2) · **Durum:** AÇIK · **Etiket:** `[Kare]` `[r18 doğrulandı]` `[Kod]`
- **Kare/kanıt:** `r18/09_venue_plan` — "$134–$404 REVENUE" → "$51–$321 NET", alt bar yalnız "NIGHTLY UPKEEP $15"; fark $83; `25b` fark $241 (12d: Rent 130 + Wages 96 + Electricity 15); `26b/26d` fark $366 (12e: 220+131+15); kod `FixedExpenses = Rent+Wages+Electricity+Agreements`, `NightlyUpkeep` yalnız eşya bakımı.
- **Etki/öneri:** Oyuncu neti doğrulayamaz; maaş/kira etkisini görmeden yatırım yapar. **Öneri türü:** Kod + UI — tahmin kartına sabit gider dökümü/tooltip, "Item upkeep" etiketi, tek kaynak. **Doğrulama:** r19 `09_venue_plan`, `25b`, `26b` + `TonightEstimate` testi. **Alias/İlişki:** HCI-C-03; yeni.

### HCI18-21 — Placement modunda hayalet nesne görünmüyor, sahne aşırı karartılmış; döndürme yalnız R tuşunda
- **HCI:** HCI-02 (yan: HCI-11, HCI-01, HCI-03) · **Şiddet:** 2 (S2) · **Durum:** AÇIK · **Etiket:** `[Kare]` `[r18 doğrulandı]` `[Kod]` `[Canlı]`
- **Kare/kanıt:** `r18/15_placement_ghost.png` — "Placing Hi-Lo Table", "Click to place · R rotate · Esc cancel"; sahnede yalnız yeşil eşkenar dörtgen (`x≈530–725, y≈430–500`), masa hayaleti ayırt edilemiyor, mekân ~%30 parlaklıkta; `26c` avize hayaleti yok; `26d` aynı karanlık; kod döndürme yalnız `rKey`; `09e/09f`'de "Cannot place here (overlap)" toast'ı.
- **Etki/öneri:** Oyuncu nesneyi nereye/hangi yönde koyacağını göremez; fare kullanıcısı döndüremez. **Öneri türü:** Kod + UI + Sanat — overlay ~%50, yarı saydam tam renkli hayalet + gölge, geçerli/geçersiz hücre rengi, tıklanabilir Rotate. **Doğrulama:** r19 `15`, `26c` + `[Canlı]` fareyle döndürme. **Alias/İlişki:** HCI-C-04; V03, V04; QA18 fix'te 09e/26d kare temizliği.

### HCI18-22 — Placement durumu sekme/pause sonrası bayat: GAMES sekmesinde "Placing Chandelier" sürüyor
- **HCI:** HCI-03 (yan: HCI-05, HCI-02) · **Şiddet:** 2 (S2) · **Durum:** DÜZELTME SÜRECİNDE (kare temizliği QA18 fix'te; ürün davranışı AÇIK) · **Etiket:** `[Kare]` `[r18 doğrulandı]` `[Kod]`
- **Kare/kanıt:** `r18/26c_tier3_decor_selected.png` → `r18/26d_tier3_plan_v3.png` — DECOR/Chandelier seçiliyken pause/Esc dönüşü sonrası `26d`'de GAMES sekmesi ve GAMES kataloğu açık, ama üstte "Placing Chandelier / PLACING", ipucu "Click to place · R rotate · Esc cancel" ve sahne karartılmış; lint `15_placement_ghost ~= 26d` duplicate; smoke notları #6 "dekor seçimi placement modunu kapatmıyor".
- **Etki/öneri:** Oyuncu GAMES kartına tıkladığını sanırken hâlâ avize yerleştirir. **Öneri türü:** Kod + UI — sekme değişimi/dekor dışı kategori placement'ı iptal etsin, panel açılışında state tek kaynaktan kurulsun. **Doğrulama:** r19 `26d` (temiz GAMES + placement yok) + `[Canlı]` DECOR→GAMES→Esc. **Alias/İlişki:** HCI-C-05; V08; lint duplicate.

### HCI18-23 — Anlık olay kartı (Burst Pipe): modal kapanmıyor / mini oyun–mekân sahnelerini örtüyor; Ignored sonuç kartı tanımsız metrik ve isimsiz oda gösteriyor
- **HCI:** HCI-09 (yan: HCI-06, HCI-05, HCI-10) · **Şiddet:** 2 (S2) · **Durum:** DÜZELTME SÜRECİNDE (QA18 retest fix — modal kısmı; içerik kısmı AÇIK) · **Etiket:** `[Kare]` `[r18 doğrulandı]` `[Kod]` `[Canlı]`
- **Kare/kanıt:** `r18/06c_event_pin_clicked`, `10_venue_night_crowd`, `08_minigame`, `13_minigame_roulette`, `13b`, `08c`, `08c_win`, `14_minigame_blackjack`, `10b` — `InstantEventCard@21` "Burst Pipe / Call an emergency plumber + X" ortada duruyor, mini oyun/SLOT/HI-LO ve mekân sahnesi arkasında kalıyor (lint 9 kare); `10b` Ignored sonuç kartı "Satisfaction −8" (HUD'da yok) ve "Affected room closed tonight" (oda adı yok); EVENT LOG "RESOLVED" yazıyor; tek zorunlu aksiyon + X'in "Ignore" anlamı açık değil.
- **Etki/öneri:** Oyuncu olay etkisini/odayı izleyemez; minigame örtüldüğünde oynanabilirlik kanıtlanamaz; tek seçenekli kart vergi gibi. **Öneri türü:** Kod + UI + Sanat — modalın X/aksiyonla güvenilir kapanması + mini oyun öncesi oto-kapatma; sonuç kartında oda adı ve tanımlı metrik ("Guest satisfaction −8" veya HUD karşılığı); alternatif maliyet/ignore açıklaması. **Doğrulama:** r19 `06c`, `08_minigame`, `08c`, `13`, `14`, `10b` + `[Canlı]` X ile kapatma. **Alias/İlişki:** HCI-C-06 + lint `InstantEventCard@21` (9 kare); V59; smoke notları #2–#4.

### HCI18-24 — Gece açık fazı: duvar panelleri sahneyi/podyumu örtüyor, konuklar masa dışında kümeleniyor; kapalı masa/etkileşim belirsiz
- **HCI:** HCI-01 (yan: HCI-02, HCI-08) · **Şiddet:** 2 (S2) · **Durum:** AÇIK · **Etiket:** `[Kare]` `[r18 doğrulandı]`
- **Kare/kanıt:** `r18/06_venue_night.png` — T1'de konuklar alt-merkezde sırt sırta (`x≈620–910`), craps masası boş, zemine bağlanmayan dik duvar panelleri (`x≈1330–1540`), ortada odayı kesen duvar (`x≈1020–1160`) ve ayrı mozaik zemin adası; `25_tier2_night` benzer duvar/konuk sıkışması; `26_tier3_night` — podyum/mikrofon önünde dev kapı paneli (`x≈990–1150`) podyumun yarısını örtüyor; HUD'da "2 need dealer" olmasına rağmen sahada kapalı masa etiketi yok; PLAN/Wardrobe/Staff parlak.
- **Etki/öneri:** "İşleyen kumarhane" fantezisi zayıflar; hangi masanın kapalı olduğu/neye tıklanacağı belirsiz. **Öneri türü:** Sanat + Kod + UI — duvarları cutaway/x-ray yap, T3 kapı panelini kaldır, konukları masa çevresine dağıt, kapalı masaya "Closed · no dealer" ikonu, etkileşimli konuk/olaya hafif pin/nabız, PLAN/Wardrobe/Staff'ı ikincilleştir. **Doğrulama:** r19 `06`, `25`, `26` kareleri. **Alias/İlişki:** HCI-C-07; V01, V02, V05, V06.

### HCI18-25 — Gece raporunda milestone/ilerleme şeridi yok; soluk "Next goal: Clean Fingers (0 / 3)" ve bağlamsız "Events" satırı
- **HCI:** HCI-10 (yan: HCI-08, HCI-05) · **Şiddet:** 2 (S2) · **Durum:** AÇIK · **Etiket:** `[Kare]` `[r18 doğrulandı]` `[Kod]`
- **Kare/kanıt:** `r18/12d_report_wages.png` (Night 10), `12e_report_milestones.png` (Night 11) — yeni rapor çerçevesi/damga/ikonlar güçlü; ancak milestone şeridi/rozeti yok, sağ altta soluk 12–14px "Events: Table Fight" ve "Next goal: Clean Fingers (0 / 3)" düz metin; `12e` dosya adına rağmen ödül/kutlama/ilerleme çubuğu içermiyor; kod milestone satırları yalnız tamamlanan varsa metin, kalıcı bileşen yok.
- **Etki/öneri:** İlerleme hissi raporun en motive edici anında kaybolur; ödül ve hedef görünmez. **Öneri türü:** UI + Kod — kalıcı "Milestones / Next goal" bileşeni: tamamlanan rozet + tik, sıradaki hedef ikon + başlık + ilerleme çubuğu + ödül etiketi; olayları ikon + ad + etki satırına çevir. **Doğrulama:** r19 `12d`, `12e`. **Alias/İlişki:** HCI-C-08; V32, V30/V33.

### HCI18-26 — Gardıropta "Prestige 10 / +80 Prestige / Quality: Standard" açıklanmıyor; PLAN'daki "QUALITY: STANDARD" ile kelime çakışıyor
- **HCI:** HCI-05 (yan: HCI-09, HCI-08) · **Şiddet:** 2 (S2) · **Durum:** AÇIK · **Etiket:** `[Kare]` `[r18 doğrulandı]` `[Kod]`
- **Kare/kanıt:** `r18/16_wardrobe`, `16b`–`16e` — başlıkta "Prestige 10 · Cash $1,440", sağ üstte "Quality: Standard"; kartlarda "+80 Prestige", "+120 Prestige"; HUD'da Prestige metriği yok; kod `QualityLabelForPrestige` aday kalitesi (100 Boosted, 300 Strong); `09_venue_plan` alt bar "QUALITY: STANDARD" (yerleştirme kalitesi) aynı kelimeyi farklı kavramla kullanıyor.
- **Etki/öneri:** Oyuncu pahalı kıyafeti neden alacağını/Quality'nin neyi etkilediğini bilemez. **Öneri türü:** UI + Metin + Kod — Prestige tooltip'i (eşikler: 0–99 Standard, 100–299 Boosted, 300+ Strong), "Candidate quality" etiketi, PLAN'da "Install quality". **Doğrulama:** r19 `16_wardrobe` + tooltip karesi. **Alias/İlişki:** HCI-C-09; yeni (V44/V45 düzeldi).

### HCI18-27 — Personel paneli: "Trait ?" / "Hidden trait" yer tutucuları ve belirsiz aksiyon etiketleri ("Table", "New candidates (3)")
- **HCI:** HCI-05 (yan: HCI-08, HCI-10) · **Şiddet:** 2 (S2) · **Durum:** AÇIK · **Etiket:** `[Kare]` `[r18 doğrulandı]` `[Kod]`
- **Kare/kanıt:** `r18/17_staff_panel.png`, `17b_staff_scrolled.png` — Igor Ahmed "Trait ?"; üç adayda "★ Hidden trait" (açılma koşulu/ipucu yok); Igor satırında 5 aksiyon `Leave · Bonus $25 · Raise $53 · Table · Fire`; "Table" ne yapacağını söylemiyor; adaylar bölümünde "New candidates (3)" altın buton, maliyet/sonuç belirsiz (`17c` geçersiz).
- **Etki/öneri:** Oyuncu trait'lerin etkisini/açılma anını ve "Table"/"New candidates" sonucunu kestiremez. **Öneri türü:** UI + Veri — "Reveals at Night X / on first shift" + tooltip, "Assign table", "Search for 3 candidates" + ücret/tooltip, aksiyonları birincil + "⋯" menüsüne indir. **Doğrulama:** r19 `17_staff_panel` + gerçek `17c` atama kartı + `[Canlı]` tooltip. **Alias/İlişki:** HCI-C-10; V47, V51 (düzeldi), V48 (kare).

### HCI18-28 — "Fire" butonu onaysız anında işten çıkarıyor; beş aksiyon yan yana yanlış tıklama riski yüksek
- **HCI:** HCI-07 (yan: HCI-02) · **Şiddet:** 2 (S2) · **Durum:** AÇIK · **Etiket:** `[Kare]` `[Kod]` `[Canlı]`
- **Kare/kanıt:** `r18/17_staff_panel.png` — Igor satırında aynı yükseklikte 5 buton (`x≈966–1510, y≈310–342`); "Fire" en sağda, "Table" hemen solunda (~74 px); `StaffPanel.cs:1314-1318` `Fire` doğrudan `FireStaff` çağırıyor, onay/geri al yok, yalnız "Fired." toast'ı; `Leave` toggle, `Fire` kalıcı.
- **Etki/öneri:** Yanlış tıklama çalışanı ve masa atamasını anında kaybettirir. **Öneri türü:** Kod + UI — Fire için onay modalı/toast ("Fire Igor Ahmed? …") veya basılı tutma, "Fire"ı "⋯" menüsüne taşı/24 px ayır. **Doğrulama:** `[Canlı]` Fire tıklama + onay/iptal; EditMode onay testi. **Alias/İlişki:** HCI-C-11; yeni.

### HCI18-29 — Relocate "SWITCH" kapsülü neyi değiştirdiğini söylemiyor; "Move items ↔ Sell all items" seçeneği keşfedilemiyor
- **HCI:** HCI-02 (yan: HCI-09, HCI-05) · **Şiddet:** 2 (S2) · **Durum:** AÇIK · **Etiket:** `[Kare]` `[r18 doğrulandı]` `[Kod]` `[Canlı]`
- **Kare/kanıt:** `r18/08b_citymap_relocate.png`, `24_relocate_confirm_t2.png` — "Items Move 5 items [SWITCH]" / "Move 4 items [SWITCH]"; SWITCH 86×28 küçük altın kapsül, etiket gibi; kod `ItemHandling` `TransportItems ↔ SellItems` dönüyor; Sell modunda "Sell all items +$X" ve taşıma ücreti (−$610 / −$570) düşüyor; 08b'de sağ `x≈1410–1920` boş lacivert, SEASIDE sekmesi seçiliyken harita Harbor (V23); QA18 fix'te relocate timeout ayrı (kapsam).
- **Etki/öneri:** Oyuncu satış seçeneğini keşfedemez, gereksiz $610 taşıma ücreti öder. **Öneri türü:** Kod + UI — "Move items (−$610) / Sell items (+$X)" segment toggle, Cash after anında güncellensin, "SWITCH" kalkmasın kullanılmasın; boşluk/sekme uyumu. **Doğrulama:** r19 `08b`, `24` + `[Canlı]` iki mod Cash after. **Alias/İlişki:** HCI-C-12; V23 (kısmen), V29.

### HCI18-30 — Sıralama modalı: başlık üç kez tekrar ediyor, iki eşit altın buton ve "LIVE · WEEK 2" belirsiz aksiyon
- **HCI:** HCI-08 (yan: HCI-02, HCI-05) · **Şiddet:** 2 (S2) · **Durum:** AÇIK · **Etiket:** `[Kare]` `[r18 doğrulandı]`
- **Kare/kanıt:** `r18/18_ranking.png`, `18b_ranking_after_week.png` — üst bar "Week 2 live standings", iç kartta aynı başlık, tablo başlığı "CITY LEADERBOARD · LIVE STANDINGS"; altta iki aynı altın birincil buton: "LIVE · WEEK 2" (`x≈1150–1330`) ve "CLOSE" (`x≈1430–1610`); "Live · night 8/12" durum etiketi; V64 VALUE/REP tutarsızlığı bu sette yok (yalnız Venue Value/Weekly).
- **Etki/öneri:** Oyuncu hangi butonun kapatacağını/kapsayacağını bilemez; eylemsiz buton hayal kırıklığı yaratır. **Öneri türü:** UI + Kod — tek başlık, tek birincil `CLOSE`, "Live · Week 2" bilgi chip'i/sekme; tabloyu büyüt. **Doğrulama:** r19 `18_ranking`, `18b`. **Alias/İlişki:** HCI-C-13; V24, V64 (düzeldi).

### HCI18-31 — Ara sahne: görünür tek kontrol "SKIP"; ilerlemek için tıklama/Space olduğu ipucu yok, "1 / 3" küçük ve soluk
- **HCI:** HCI-02 (yan: HCI-06, HCI-11) · **Şiddet:** 2 (S2) · **Durum:** AÇIK · **Etiket:** `[Kare]` `[r18 doğrulandı]` `[Kod]` `[Canlı]`
- **Kare/kanıt:** `r18/22_cutscene.png` — "Opening Night" illüstrasyonu `x≈280–1640, y≈115–890`; altta sol cümle, sağda "1 / 3" (~13px gri) ve "SKIP >" pill; görünür "Next"/sayfa noktası/tıkla-Space ipucu yok; kod sol tık veya Space `Advance()`, `Skip()` tüm sahneyi kapatıyor.
- **Etki/öneri:** Oyuncu ya hikâyeyi tamamen atlar ya bekleyip kalır; 2/3–3/3 kareleri görülmez. **Öneri türü:** UI + Kod — "Click / Space — Next" ipucu + sayfa noktaları/Next butonu, SKIP'i ikincilleştir, "1/3"ü büyüt/kontrastla. **Doğrulama:** r19 `22_cutscene` + `[Canlı]` 1→2→3. **Alias/İlişki:** HCI-C-14; V50 (kısmen).

### S3 — Şiddet 1 (8 bulgu)

### HCI18-32 — Ana menüde Continue hangi kaydı yükleyeceğini göstermiyor
- **HCI:** HCI-03 (yan: HCI-04) · **Şiddet:** 1 (S3) · **Durum:** AÇIK · **Etiket:** `[Kare]` `[r18 doğrulandı]`
- **Kare/kanıt:** `r18/09_continue.png` — `CONTINUE` yalnız etiket + saat ikonu; `23_save_slots.png` aynı autosave için "Night 12 · Hotel Basement · $78,102 · 2026-12-17 20:46 UTC" kartını gösteriyor; kod `ContinueInternal` her zaman `Autosave` yükler.
- **Etki/öneri:** Manuel slot kullanan oyuncu hangi ilerlemeye döneceğini göremez. **Öneri türü:** UI + Kod — CONTINUE altına/sağına gece+mekân+kasa özeti (SaveSlotsPanel formatı paylaşılsın). **Doğrulama:** r19 `09_continue` (dolu/boş autosave). **Alias/İlişki:** HCI-A-05; yeni.

### HCI18-33 — Kayıt yokken Continue pasif + "NO SAVE YET" iken Load Game aktif ve boş modala götürüyor
- **HCI:** HCI-02 (yan: HCI-05, HCI-07) · **Şiddet:** 1 (S3) · **Durum:** AÇIK · **Etiket:** `[Kare]` `[r18 doğrulandı]` `[Kod]`
- **Kare/kanıt:** `r18/01_mainmenu.png`, `01b_mainmenu_hover.png`, `23b_save_slots_empty.png` — CONTINUE gri/pasif + "NO SAVE YET"; LOAD GAME aynı krem/aktif stilde ve tıklanabilir; tıklayınca 4 satır "EMPTY / Empty slot / No save yet", Load/Delete pasif, tek çıkış Back; ilk satırda SLOT/AUTOSAVE etiketi yok; `RefreshContinue` `ResolveSlotsPanel()!=null` yüzünden `_loadButton.interactable=true`.
- **Etki/öneri:** Oyuncu "yüklenebilir kayıt var" sanıp boş modala girer. **Öneri türü:** Kod + UI — kayıt yokken LOAD GAME'i de pasifleştir veya tek akışta birleştir; boş satırı sadeleştir. **Doğrulama:** r19 `01_mainmenu` + `[Canlı]` tıklama. **Alias/İlişki:** HCI-A-06; V42 (boş satır).

### HCI18-34 — Aynı sokak oyunu dört farklı adla: "craps", "Barbut wall", "BARBUT", "Street Craps Table"
- **HCI:** HCI-05 · **Şiddet:** 1 (S3) · **Durum:** AÇIK · **Etiket:** `[Kare]` `[r18 doğrulandı]` `[Kod]`
- **Kare/kanıt:** `r18/04_street_scene.png` ("Cards, craps, shells, high card."), `05c/05h` başlık "BARBUT" + "Barbut wall", `04` etiket "Barbut wall", katalog "Street Craps Table" (`ItemCatalogDefaults.cs:53`); İngilizce arayüzde Türkçe "Barbut" ve "craps" eşanlamlı açıklanmıyor.
- **Etki/öneri:** Oyuncu tutorial'daki "craps" ile "Barbut wall"u eşleştiremeyebilir. **Öneri türü:** Metin/Veri — tek görünen ad (öneri: "Barbut" tüm oyuncu metinlerinde). **Doğrulama:** r19 `03_tutorial`, `04`, `05c`. **Alias/İlişki:** HCI-B-14; yeni.

### HCI18-35 — İngilizce arayüzde ondalık virgül ("x1,00", "x1,91", "x2,68") ve "Poor" iç jargonu
- **HCI:** HCI-05 (yan: HCI-11) · **Şiddet:** 1 (S3) · **Durum:** AÇIK · **Etiket:** `[Kare]` `[r18 doğrulandı]` `[Kod]`
- **Kare/kanıt:** `r18/03_street_hand.png`: "Pot x1,00 · Ties lose", "Higher 55% x1,91", "Lower 39% x2,68"; `05g_hilo_new.png`: "Cheat fizzled (Poor) — play it honest."; kod `ToString("0.00")` kültürsüz (tr-TR virgül); aynı build'de HUD/rapor nokta formatlı.
- **Etki/öneri:** "x1,91" yanlış okunabilir; "Poor" derecelendirme jargonu kafa karıştırır. **Öneri türü:** Kod + Metin — `CultureInfo.InvariantCulture`; "Poor" yerine oyuncu dili. **Doğrulama:** r19 `03_street_hand`, `05g` + tr-TR birim testi. **Alias/İlişki:** HCI-B-15; V27.

### HCI18-36 — Shell bilgi şeridi: "0 / Wrong cup" ödeme mi sıfır yanlış kupa mı belirsiz; cheat ipucu dizi bilgisini tekrar ediyor
- **HCI:** HCI-09 (yan: HCI-08) · **Şiddet:** 1 (S3) · **Durum:** AÇIK · **Etiket:** `[Kare]` `[r18 doğrulandı]`
- **Kare/kanıt:** `r18/05d_shell.png` — "3 CUPS / Pick one cup", "3.15× / Right cup", "0 / Wrong cup", "CHEAT / Type the sequence"; "0" yanında `$0`/`0×` yok, "3.15×" bahsin katını söylemiyor; üstteki "Cheat: type 3 N R 9 to mark the cup." satırı CHEAT kartını tekrar ediyor; kazanma karesi yok.
- **Etki/öneri:** Ödeme tablosu ilk bakışta net değil. **Öneri türü:** Metin + UI — "Right cup — pays 3.15×", "Wrong cup — pays 0×"; CHEAT kartı/ipucu birleştir. **Doğrulama:** r19 `05d_shell` + kazanma karesi. **Alias/İlişki:** HCI-B-17; V60 (kısmi).

### HCI18-37 — Karar kartı: 3. seçenek alt iç çerçeveye sıfır; hover/klavye odağı ve kısayol ipucu yok
- **HCI:** HCI-02 (yan: HCI-11, HCI-08) · **Şiddet:** 1 (S3) · **Durum:** AÇIK · **Etiket:** `[Kare]` `[r18 doğrulandı]` `[Canlı]`
- **Kare/kanıt:** `r18/19_decision_card.png` — 3. seçenek ("Fire the bouncer") alt çizgisi panel alt iç çerçevesiyle birleşiyor (`x≈862–1462, y≈760–840`), ilk iki kartta 10–12 px boşluk; "STAFF" kapsülü üst kenara taşıyor/kesiliyor; seçeneklerde 1/2/3 kısayol rozeti ve odak halkası yok; renk semantiği (Heat kırmızı, negatif kırmızı, pozitif yeşil) ve ikonlar düzelmiş.
- **Etki/öneri:** 3. seçenek kesik/erişilemez izlenimi verir; klavye odağı belirsiz. **Öneri türü:** UI + Kod — modalı +16–24 px veya eşit satır yüksekliği; "STAFF" kapsülünü içeride tut; 1/2/3 rozeti + hover/focus. **Doğrulama:** r19 `19_decision_card` + `[Canlı]` Tab/1-2-3. **Alias/İlişki:** HCI-C-16; V53, V25.

### HCI18-38 — Toast ikon semantiği tutarsız ve stack konukların üstüne biniyor
- **HCI:** HCI-05 (yan: HCI-02, HCI-11) · **Şiddet:** 1 (S3) · **Durum:** AÇIK · **Etiket:** `[Kare]` `[r18 doğrulandı]`
- **Kare/kanıt:** `r18/09b_toast_rows`, `09c_toast_dedup`, `09d_toast_overlap_full` — "Trash cleared.", "Placed Hi-Lo Table (Standard).", "Hired." yeşil daire içinde yukarı-ok; "Renovation complete." lacivert daire "!"; hata kırmızı X; `09d` stack (`x≈30–355, y≈590–730`) konukların (`x≈330–440`) üstüne biniyor; metinler net.
- **Etki/öneri:** Başarı mesajı "!" ile uyarı gibi görünür; toast konuk yüzünü örter. **Öneri türü:** UI + Kod + Sanat — başarı=check, bilgi="i", uyarı="!", hata=X; stack'i sol alt Necmi kartı üstü/sağ üste taşı. **Doğrulama:** r19 `09b–d`. **Alias/İlişki:** HCI-C-17; V67.

### HCI18-39 — PLAN/gardırop mikro metinleri: düşük kontrast/küçük yardımcı satırlar, iç çerçeveye sıfır footer ipucu, Hats filtresinde boş panel
- **HCI:** HCI-11 (yan: HCI-08, HCI-05) · **Şiddet:** 1 (S3) · **Durum:** AÇIK · **Etiket:** `[Kare]` `[r18 doğrulandı]`
- **Kare/kanıt:** `r18/09f_plan_v3_decor`, `09_venue_plan`, `09e`, `25b`, `26b`, `26d` — Theme kartı altı "Tap to change the decor theme" ~13 px soluk; "NIGHTLY UPKEEP" ~11 px gri; katalog `$0/n`, `−$15/n` 12–13 px soluk; `CANCEL` soluk; `16*` — footer "Showing 7 of 12 pieces — scroll for more"/"End of clothing list — 12 pieces"/"All 2 pieces shown" ~14 px gri ve altın iç çerçeveye sıfır (16c/16d'de kesik); Hats filtresinde 2 satır + ~420 px boş lacivert blok.
- **Etki/öneri:** 720p'de ~9–10 px'e düşer, ipuçları görülmez; boş panel "yükleniyor" izlenimi verir. **Öneri türü:** UI + Kod — yardımcı metin ≥14–15 px/kontrast ≥4.5:1, footer'a 16–20 px padding, Hats listesini içeriğe daralt veya doldur. **Doğrulama:** r19 `09f`, `16c`, `16d` + 1280×720 kare. **Alias/İlişki:** HCI-C-18; V52, V09.

## 4. Lint / Smoke → HCI ve V-ID Eşlemesi

| Kaynak bulgu | HCI18 | V-ID / not |
|---|---|---|
| Lint `dominant-color` (%83) + düşük kenar `02*`; smoke notları #1; smoke PASS maskesi | HCI18-01 | V34/V38–V41 yeniden doğrulanacak (r18'de içerik ekran dışı) |
| Lint `InstantEventCard@21` 9 karede içeriği örtüyor; `14_minigame_blackjack` = SLOT, `08/13/13b` = HI-LO sekmesi; `10_venue_night_crowd` kalabalık değil | HCI18-23 | V56/V57/V58 güncel kareyle doğrulanamadı |
| `09e_plan_v3` overlap toast'ı; `26d_tier3_plan_v3` placing modunda; lint `15 ~= 26d` duplicate | HCI18-21, HCI18-22 | V03/V08; QA18 kare temizliği sürüyor |
| `20_newspaper` boş yuvalar/kesik başlık (lint hızlı kontrol #8) | HCI18-02 | V49 |
| `06_street_report` KEY METRICS ↔ HUD; `Necmi odd jobs +$30` | HCI18-15 | V54 (kapandı), V63 |
| `21_phone` attempt1: yanlış portre/üst üste metin/tek HANG UP; diagnose top-up artefaktı | HCI18-16 | Pilot HCI-P-05; r18'de kare yok |
| Lint duplicate `23c ~= 09c/09d/09e`; `23c` PLAN ekranı | QA kapsama (§6) | V35 hâlâ açık |
| Smoke `street organic reach $500` FAIL (6 gece $123) | Ürün dengesi/QA (HCI dışı) | `diagnose_smoke.md`; QA18 retest fix kapsamında |
| Smoke `venue night report shown` FAIL → `12_report/12b/12c` yok | QA kapsama (§6) | QA18 retest fix kapsamında |
| Smoke `citymap via relocate button` timeout → `18b` kestirme | QA kapsama (§6); UI kısmı HCI18-29 | QA18 retest fix kapsamında |
| Lint `missing-frame` 5; `duplicate` 14 çift; `overexposed` 9 | QA/lint (bulgu değil) | Kapsama boşluğu; `overexposed` WARN'ları raporda gerekçeli |

## 5. Fix Paketi Önerisi

Her paket taze ajanla küçük kapsamda (3–5 dosya veya tek ekran/sorun demeti) yapılabilir. QA18 retest fix kapsamında olanlar `[QA18-fix]` işaretli; kapanmış sayılmaz.

| Paket | Öncelik | ID'ler | Hedef (tek cümle) | Öneri türü | Kabul kriteri | Bağımlılık |
|---|---|---|---|---|---|---|
| FIX-HCI18-01 | **P0** | HCI18-01 | Karakter oluşturma prefab/yerleşimini onar + görünürlük regresyon testi ekle `[QA18-fix]` | Kod + UI | r19 `02–02d` üç kolon, tüm kontroller görünür; New Game→Start Game→Street `[Canlı]` | — |
| FIX-HCI18-02 | **P0** | HCI18-02 | Gazeteyi kapatılabilir yap (`StretchRoot`/Esc/Space/tıkla) + şablon boşluklarını kapat | Kod + UI + Sanat | r19 `20_newspaper`'da CONTINUE görünür, boş yuva/drop-cap yok, "ALSO INSIDE" kesilmez; fareyle kapanır `[Canlı]` | — |
| FIX-HCI18-03 | P1 | HCI18-16 | Telefon paneli: doğru portre, okunur ayrı metin alanı, net `$100` IOU akışı | Sanat + Kod + UI + Metin | `21_phone`'da başlık–portre–replik aynı kişi; alt satır ≥4.5:1; teklif/IOU koşulu ve tetik–sonuç tutarlı; X/ESC | — |
| FIX-HCI18-04 | P1 | HCI18-06, 07, 08, 09, 18 | Sokak sahnesi & tutorial: tooltip anchor, plaket ayrımı, tek yönerge, statik pill, "Clean Fingers" | Sanat + UI + Kod + Metin | Tooltip kuyruğu ±24 px; NPC plaketi farklı; aynı talimat bir kez; HintPill tutorial dışında yok; Clean Fingers açıklamalı | V69 görsel WP'siyle koordineli |
| FIX-HCI18-05 | P1 | HCI18-10, 11, 13 | Mini masa modal odak kilidi + pasif buton görünümü + Shell el öncesi prompt | Kod + UI | Modal açıkken HUD/araç çubuğu pasif+tıklanamaz; START HAND el içinde pasif/gizli; Roll dice belirgin pasif; Shell idle prompt doğru | FIX-06 ile ortak dosyalar |
| FIX-HCI18-06 | P1 | HCI18-12, 14, 34, 35, 36 | Çip semantiği, Barbut ödeme/risk metni, Shell bilgi şeridi, Barbut adı + ondalık/Poor formatı | Kod + UI + Metin | BET/halka çelişmiyor, tek çip seçici; Barbut 2×/7 iade el içinde görünür; Shell kartları ödeme birimli; tüm oranlarda nokta ondalık; tek oyun adı | FIX-05 (ortak dosyalar) |
| FIX-HCI18-07 | P1 | HCI18-19, 20, 39 | PLAN hazırlık/OPEN NIGHT durumu + sabit gider dökümü + mikro metin/footer/Hats boşluğu | Kod + UI + Veri | Engelliyken buton pasif/açıklamalı; Revenue−(görünür sabit gider)=NET; yardımcı metin ≥14 px; footer çizgiye değmez; Hats'ta >200 px boşluk yok | — |
| FIX-HCI18-08 | P1 | HCI18-21, 22 | Placement hayalet/döndürme geri bildirimi + sekme/pause durum senkronu `[QA18-fix: 09e/26d kare temizliği]` | Kod + UI + Sanat | Hayalet net, geçerli/geçersiz hücre renkli, fareyle döndürme; GAMES sekmesinde "Placing Chandelier" yok | WP-7/V03 ile koordineli |
| FIX-HCI18-09 | P1 | HCI18-23 | InstantEventCard güvenilir kapanış + Ignored sonuç kartı metrik/oda adı `[QA18-fix: modal]` | Kod + UI + Sanat | X/aksiyon modalı kapatır, minigame/venue önünde kalmaz; sonuç kartı oda adı + tanımlı metrik gösterir | — |
| FIX-HCI18-10 | P1 | HCI18-24 | Gece sahnesi okunabilirliği: duvarlar podyumu örtmez, konuklar masa çevresinde, kapalı masa etiketli | Sanat + Kod + UI | T1–T3'te duvar podyumu/masayı örtmez; her konuk masa/bar/podyum çevresinde; kapalı masa "Closed · no dealer" | WP-1/WP-10 koordineli |
| FIX-HCI18-11 | P2 | HCI18-15, 25 | Sokak raporu delta dili + "Necmi odd jobs" açıklaması + gece raporu milestone şeridi | UI + Kod + Metin | KEY METRICS Δ işaretli, sıfır "±0"; odd jobs alt açıklamalı; `12d/12e`'de ilerleme çubuğu + ödül önizlemesi | — |
| FIX-HCI18-12 | P2 | HCI18-03, 04, 05, 32, 33 | Ana menü/kayıt/ayarlar: CLOSE/DONE, negatif kasa rengi, CONTINUE birincil+özet, NEW GAME onayı, kayıtsız Load pasif | Kod + UI + Metin | Menüde RESUME yok; negatif kırmızı/turuncu; kayıt varken CONTINUE birincil + özet; NEW GAME uyarısı; kayıt yokken Load pasif | FIX-01 (New Game akışı) |
| FIX-HCI18-13 | P2 | HCI18-26, 27, 28 | Gardırop/personel terimleri (Prestige/Candidate quality, Trait koşulu, aksiyon adları) + Fire onayı | UI + Kod + Veri | Prestige etkisi tek satırda; trait açılma koşulu; "Assign table"/"Search for 3 candidates"; Fire tek tıkla uygulanmaz | — |
| FIX-HCI18-14 | P2 | HCI18-29, 30 | Relocate "SWITCH" → açık Move/Sell toggle; sıralama modalı tek başlık/tek CLOSE | UI + Kod | İki modun Cash after'ı önceden okunur; "SWITCH" yok; modalde tek başlık, tek birincil kapatma | — |
| FIX-HCI18-15 | P2 | HCI18-31, 37, 38 | Ara sahne ilerleme ipucu + karar kartı 3. seçenek padding/kısayol + toast ikon semantiği/konumu | UI + Kod + Sanat | Next/Space ipucu + sayfa noktaları; 3 seçenek eşit padding + 1/2/3; başarı toast'ı check ikonlu, konuk yüzünü örtmez | — |
| FIX-HCI18-16 | P2 | HCI18-17 | Hile erişilebilirliği: ayarlanabilir zamanlama/dizi veya fare alternatifi (D-08 gözden geçirme) | Kod + UI (tasarım kararı) | En az bir genişletilmiş pencere/yavaş mod veya fare alternatifi ayarlardan açılabiliyor | D-08 karar onayı |

**QA18 retest fix kapsamı (ürün HCI paketlerinden ayrı):** `02_character` layout (FIX-01), InstantEventCard modalı (FIX-09), venue raporu (`12_report/12b/12c` kapsaması), relocate timeout (`18b` kestirme), organic `$500` (denge/QA), `09e/26d` kare temizliği (FIX-08) — tümü **düzeltme sürecinde**, kapanış için r19 kare/log kanıtı gerekir.

## 6. Kapsama ve Kanıt Boşlukları

1. **r18 eksik 5 zorunlu kare (lint `missing-frame`):** `12_report`, `12b_report_loss`, `12c_after_decision` (venue night report FAIL; `10b` kestirme/ignored kartı), `14b_blackjack_ten`, `14c_blackjack_faces` (blackjack adımları çekilmemiş). Bu nedenle ilk mekân raporu, kayıp raporu, karar sonrası rapor durumu ve blackjack sonuç durumları **değerlendirilemedi** (HCI18-25 yalnız `12d/12e`'ye dayanır).
2. **Yanlış/geçersiz kareler:** `23c_save_slots_slot1.png` = PLAN ekranı (V35; Save Game modalı hiç yakalanmadı); `17c_staff_assignment_card.png` = kaydırılmış liste (atama kartı yok, V48); `08_minigame`, `13_minigame_roulette`, `13b_roulette_multi` HI-LO sekmesinde ve Burst Pipe modalı arkasında; `14_minigame_blackjack` SLOT sekmesinde ve modal arkasında; `08c_minigame_slot/win` modal arkasında; `10_venue_night_crowd` kalabalık değil Burst Pipe modalı; `10b` "decision queue" değil ignored sonuç kartı; `18b` kestirme; `09e/26d` placement artığı/placing durumunda; `16e` adı `buy_1000` ama $180 Flat Cap alımı (QA adlandırma).
3. **`21_phone` yalnız `r18_attempt1`:** r18'de telefon tetiklenmediği için HCI18-16 karesel olarak doğrulanamadı; kod değişmedi, bulgu açık. Aynı şekilde düşük kasa gecesi, komiser/Rıza aramaları ve IOU rapor satırı `[Canlı]`.
4. **Venue mini oyunları (V56/V57/V58):** Güncel r18 kareleri modal/sekme nedeniyle kanıt değeri taşımıyor; slot bet/payout (V56), rulet çarkı/kazanan hücre (V57), blackjack sonuç bandı (V58) **retest gerekli** — "düzeldi" denemez. Slot/rulet/blackjack kazanma-kayıp ve Hi-Lo `Caught cheating!` sonuçları da kapsam dışı.
5. **Diğer eksik senaryolar:** High-card eli/sonuç kareleri (`05i` yok); Barbut atış sonrası (7/under/over), Hi-Lo Cash out/yanlış tahmin, Shell kazanma karesi; `06_b/06_c` güncel (r18 06c Burst Pipe modalı; olay pin tıklama sonrası sonuç/oda kapanışı sahada görülmedi); gazete diğer varyantları (`rank_changed`, `raid`, `foreclosure` vb.); cutscene 2/3–3/3; 1280×720 kare seti (tüm ölçümler 1920×1080'den oransal); 720p okunabilirlik; klavye odak sırası/focus halkası, Esc modal matrisi, modal arkası raycast, hover/pressed, ses/timing.
6. **Kapanış için retest/canlı gereken bulgular:** HCI18-01 (r19 `02–02d` + fareyle akış), HCI18-02 (yeni `20_newspaper` + fareyle kapatma), HCI18-05 (autosave ezilme senaryosu), HCI18-08/10/11/12/13/17/19/21/22/23/28/29/31/37 (`[Canlı]` etiketli), HCI18-16 (r19 `21_phone` + düşük kasa gecesi), HCI18-25 (`12d/12e` yeni kare), HCI18-03/04/32/33 (r19 menü/kayıt/ayarlar kareleri), HCI18-06/07/08/09/18 (r19 `04`, `03`, `07` kareleri), HCI18-14/15 (r19 `05c/05h`, `06_street_report`), HCI18-19/20/39 (r19 `09_venue_plan`, `15`, `09f`, `16*`), HCI18-24 (r19 `06/25/26`), HCI18-26/27 (r19 `16*`, `17*`), HCI18-30/31/38 (r19 `18*`, `22`, `09b–d`).
7. **`[Canlı]` doğrulama listesi (özet):** Tab/Enter/ok tuşları focus; modal arkası tıklama (ayar, mini masa, gazete, telefon, olay kartı); Esc matrisi (R-A-01); 1280×720+fullscreen uygulama/kalıcılık; oyun içi pause/ayarlar; Save Game/Overwrite/Delete/Sure/Damaged; NEW GAME → autosave overwrite; hover/pressed; Shell kupa tıklama; çip tıklama (`$10`→`$25`); Fire onayı; Relocate Move/Sell Cash after; Cutscene tıkla/Space; telefon X/ESC; olay X ile kapatma.
8. **Olumlu/r18'de doğrulanan iyileşmeler (bulgu değil):** V54 sokak raporu aritmetiği (net = cash delta, ham anahtar yok); V55 HUD cash = modal cash (03 $200/$200, 05c $170/$170, 05d $145/$145); V60 kısmen (START HAND görünür, Shell cheat dizisi ve sonuç promptu var); V62 Hi-Lo durumları temiz (05g fizzle sonrası butonlar); V64 sıralamada VALUE/REP tutarsızlığı yok; V65 kısmen ($500 ilerleme/komut var, statik pill sürüyor); V66 kısmen (rail pasif, alt sıra soluklaşıyor; halka/etiket çelişkisi sürüyor); V44/V45/V46, V51, V47 kısmen; sokak 4 nokta artık ayrık (V69 büyük ölçüde giderildi).

## 7. Exit Durumu — HCI Kapısı

`QA_EXIT_CRITERIA.md` §2 satır 8: **"HCI & oyun UX: matris tam; şiddet 3–4 açık bulgu yok; şiddet 1–2 bulgular fix ya da gerekçeli kabul/erteleme kararına bağlı; ekran görüntüsüyle doğrulanamayan etkileşim maddeleri ayrı listelenmiş ve canlı/Unity smoke kanıtı ya da açık kabul notuyla kapatılmış."**

| Koşul | Durum | Kanıt |
|---|---|---|
| Matris ve kapsam tam | Kısmi | 39 bulgu + matris tam; 5 zorunlu kare eksik, 23c/17c geçersiz, 21_phone yok, venue minigame kareleri kanıt dışı |
| Şiddet 3–4 açık bulgu yok | **FAIL** | HCI18-01 (S1, DÜZELTME SÜRECİNDE) ve HCI18-02 (S1, AÇIK) kapanmadı |
| Şiddet 1–2 fix veya gerekçeli kabul/erteleme | **FAIL** | 29 S2 + 8 S3'ün 36'sı AÇIK, 3'ü düzeltme sürecinde; kabul/erteleme kararı yok |
| Etkileşim maddeleri canlı/smoke kanıtıyla kapalı | **FAIL** | 14 `[Canlı]` bulgu + §6 listesi açık; smoke 4 FAIL ve telefon/rapor/relocate kapsama boşlukları sürüyor |

**Sonuç: HCI kapısı KALDI (GEÇTİ değil).** Bloklayanlar: **HCI18-01** (karakter oluşturma dead-end'i; düzeltme sürecinde olsa da r19 karesiyle kapanmadı) ve **HCI18-02** (gazete dead-end'i, henüz fix kapsamında değil). Ayrıca HCI18-16 (telefon) r18'de kanıtlanamadığı için kapanmış sayılamaz; venue raporu/`12_report` eksikliği ve venue mini oyun kareleri HCI kapsamını tamamlamıyor.

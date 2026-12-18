# House Edge — QA18 Kapanış Handoff Notu (r18 / retest13)

Tarih: 18 Aralık 2026. Bu dosya QA18 dalgasının kapanış durumunu ve sıradaki adımları bir sonraki oturuma/ajana aktarır.

> **Güncel main:** `git log -1 origin/main` ile doğrula. Bu not `qa/wave1-retest18` dalında yazıldı ve PR ile `main`'e merge edildi; merge hash'i ve PR URL'si masaüstü/temp kopyalarında (`HANDOFF_r18_retest13.md`) ayrıca yazılıdır.

---

## 1. Amaç ve değişmeyen kurallar

- **Oyun:** House Edge — 2.5D izometrik 1980'ler casino tycoon (kurgusal liman şehri, chibi karakterler). Unity 6000.7.0f1, Windows, URP 2D, Input System, uGUI + TextMeshPro. Repo: `C:\Users\tuna9\projects\216oyun` (GitHub `tunadeniz1304/216oyun`, private, ana dal `main`).
- **Dil:** Kullanıcıyla her zaman **Türkçe** konuşulur; raporlar kısa tutulur.
- **Değişmeyen kurallar:**
  - **Tek Unity, tek Blender** (aynı anda yalnız biri açık olabilir).
  - **Gerçek fare/klavye/pencere odağı YASAK** (ajanlar gerçek girdi simülasyonu yapamaz; Unity içi girdi `Button.onClick.Invoke` / InputSystem sanal cihazı; pencere modalı `PostMessage BM_CLICK` ile kapatılabilir). **Exe çalıştırma YASAK** (kullanıcı açıkça isterse orkestratör başlatır).
  - **Commit/PR/merge metinlerinde AI/model atfı YOK**: "Co-Authored-By", "Generated with", Claude/AI/model adı yazılmaz. Kullanıcının mevcut atıflarına dokunulmaz.
  - **`opencode.jsonc` commit'lenmez.** Log/Temp/build/zip gitignore'lıdır, commit'lenmez.
  - **QA/Review/test/denetim/HCI ajanları kod/asset/prefab düzeltmez, commit/push etmez** — yalnız bulgu + kanıt dosyası (kare/log yolu, `docs/qa/*_rN.md` ya da `Temp\opencode\qaN\*` raporu) üretir. Düzeltme ayrı ve taze **fix** ajanındadır; fix ajanı önce bulgu dosyasını (gerekirse kare/log kanıtını) okur, yalnız kapsamındaki bulguları düzeltir, PR'da bulgu ID'lerine (Vxx/HCI-xx/WP-x) atıf yapar. Aynı ajan hem QA hem fix yapmaz; fix sonrası doğrulama ayrı QA/doğrulama ajanındadır (fix ajanı kendi PR testleri dışında "görsel doğrulandı" diyemez). Ayrıntı: `AGENTS.md`.
  - **Ana klasörde `git pull`/`checkout` öncesi Unity'de boş sahneye geçilmeli** ("The open scene(s) have been modified externally" modalı Editor'ü kilitler). Unity şu an açık (MainMenu, Edit mode) — dokunma; worktree'lerde çalış.
  - **Build/zip yalnız kullanıcı isterse** (Release Manager rolü, `docs/agents/release_manager_build_engineer.md`). Kullanıcı **yeni Windows build + zip istedi**, henüz alınmadı.
  - **Exit kriter 12** = insan serbest oynanış kapısı (kullanıcı yapacak; `docs/qa/PLAYTEST_CHECKLIST_r18.md` → `PLAYTEST_NOTES_r18.md`). Exit kriterleri: `docs/qa/QA_EXIT_CRITERIA.md`.
  - Git akışı: dal → PR → inceleme → merge. Orkestratör işi kendisi yapmaz, taze alt ajanlara küçük paketlerle verir.
  - Belge önceliği: `docs/DECISIONS.md` (MASTER'a üstün) → `docs/MASTER.md` → `docs/ARCHITECTURE.md` → `docs/BALANCE.md` → `docs/ART_REQUESTS.md` (STYLE BLOCK v3) → `docs/qa/*`. Roller: `docs/agents/*`.

---

## 2. Güncel durum

- **Dal:** `qa/wave1-retest18` @ `a12b3d3` → bu PR ile `main`'e merge edilecek (merge sonrası `git log -1 origin/main` ile doğrula). `origin/main` docs commit'leri (`d17993c` ve öncesi 7 commit: `84a56a2`, `73888e6`, `59aa087`, `7a83447`, `f64e4d6`, `1a9333b`, `642b814`, `d17993c`; toplam 8 doküman/rol commit'i) dala merge edildi (çakışma yok; merge commit `ea65a83`).
- **`origin/fix/mekan-gorsel-hareket`:** Yalnız `3d9b346` (VEN-M-03) cherry-pick edildi (`9e73fb4`). `18ee711` rapor commit'i alınmadı (isteğe bağlı).
- **Worktree'ler** (hepsi merge edildi; `git worktree list` / temizlik ileride): `C:\Users\tuna9\AppData\Local\Temp\opencode\wt\{bal18,a11y-cheap,ui-polish,a11y-big,p13,premerge-a11ybig}`.
- **Unity / MCP:** Unity PID değişebilir; MCP helper `C:\Users\tuna9\AppData\Local\Temp\opencode\qa5\wsreq.cjs` (port 8090). Pencere modal kapatma örneği: `C:\Users\tuna9\AppData\Local\Temp\opencode\qa18\fix_c5_win_click.ps1`. Unity şu an açık MainMenu Edit mode — dokunma.
- **Hesap/otomasyon:** `opencode-go` aktif hesap **hesap1** (hesap2 haftalık limiti doldu). Watchdog: `C:\Users\tuna9\AppData\Local\Temp\opencode\limit_watchdog.ps1`; otomasyon `aut_285e42803001PwhiGSoIBsM2iL`. LAN sunucusu kapalı.
- **Son build (eski):** `Builds\Windows\HouseEdge_v0.1.131_win64.zip` — güncel değil; yeni build + zip kullanıcı isteğiyle henüz alınmadı.

---

## 3. Tamamlanan işler (commit'ler)

- **T1 `2136737`:** SavePrefab idempotent/StableIdYaml, bayat override 66→0, prefab drift, Console test izolasyonu, CAPTUREMETA night.
- **C5 `52e0ec3`**
- **C6 `b2fc072`**
- **C7 `52fba44`:** VenueWallMetrics gerçek alpha bbox + oda sınırı farkındaki duvar segmentleri/sahiplik + T2/T3 kompakt ayak izi + konuk/giriş/door + 24 pill + 26c/15 hayalet ipucu rect.
- **Entegrasyon 1 `4e39de4`:** VEN-M-03 `9e73fb4`, UI `849d7a1`, P13 `c5ccb99`, A11Y ucuz `9b2d994`, BAL18 `6841662`.
- **Entegrasyon 2 `9f4932b` + `a12b3d3`:** A11Y büyük merge: FocusNavigator/ModalFocusScope/UiFocusRing, Ayarlar ACCESSIBILITY [Text size, Reduce Motion, Colorblind, Cheat/Reflex Assist], `he_a11y_*`, 720p UiA11y; PauseSettingsPanel 840×964.
- **BAL18 özeti:** Hi-Lo 2 adım tavanı (adım kenarı −0,0247); kademeli Necmi `$5×min(el,6)`; hile risk/ceza (yakalama tabanları 0,040/0,030/0,065/0,025; ceza %25 bahis + o gecenin tüm sokak neti); Blackjack varsayılan 6:5; Manager MinTier 3→2; ROI fiyat/handle/upkeep (Barbut $1.200/handle 1,6; Slot $1.000/upkeep 45; Çark $2.200; Crash $900; Mines $800); bar $18/garson ×1,25; PLAN sabit gider dökümü + `ITEM UPKEEP ONLY`. **Ertelenen:** Rulet/Blackjack `MinTier 1→2` (smoke diag T1).
- **P13 sanat teslimi:**
  - `C:\Users\tuna9\Downloads\P13_teslim.zip` → QC `KISMEN KABUL` (25/25 ad doğru; hepsi büyük geldi; 4 keying: 3 Necmi PNG + `rom_wall_left_t3_painted` + `ui_newspaper_blank_a`; alpha=0 RGB sıfırlandı) → `...\qa18\p13_processed\` → worktree `qa/wave1-p13` `6319107` ile entegre.
  - Entegre edilenler: 12 T2/T3 duvar PNG (Neon Club/Palace), `itm_bar_counter_palace_a`, `ui_newspaper_blank_a`, `report_decor_frame`, 5 pin, `ui_plan_theme_card_automatic_a`/`vegas_a`, `necmi_emotion_pleased/neutral/angry.png` + `NightReportPanel` duygu eşlemesi (`P13ArtIntegrationTests` 9 test).
  - İstek/paket: `docs/art/P13_ART_REQUEST.md`, `C:\Users\tuna9\Desktop\P13_teslim_paketi.zip`, `C:\Users\tuna9\Desktop\P13_ISTEK_LISTESI.txt`.

---

## 4. Doğrulama kanıtları

- **EditMode tam suite:** **1524/1524 PASS** (129 sınıf) — `...\qa18\fix_integration2_tests_full_classes_final.log`.
- **Console Error:** 0 — `...\qa18\fix_integration2_console_err.log`.
- **`Rebuild All Scenes` ×2:** idempotent (0 diff). **`Generate All` ×2** yapıldı.
- **`Fix18VenueGeometryTests`:** 12/12.
- **`VenueWallMetrics`:** P13 duvar PNG'lerine göre güncel (ölçüm `fix_int_measure_walls.py`, rapor `fix_integration_wall_metrics_report.md`).
- **Retest13 (smoke):** `...\qa18\logs\smoke_r18_retest13.log` → **156 PASS / 0 FAIL / 0 timeout**, **74/74 kare** `references\out\onizleme\r18\` (retest12 arşivi `r18_attempt13\`). CAPTUREMETA night doğru: `06_street_report=1, 12_report=8, 12b/c=9, 12d=10, 12e=11`. Notlar: `...\qa18\smoke_retest13_notes.md`.
- **Lint:** `...\qa18\lint_r18_retest13\` → 0 gerçek ERROR (2 ERROR = `15_placement_ghost ≈ 26c` aHash yanlış-pozitifi; allowlist/istisna düzeltilmeli), 69 WARN.
- **Kırpmalar/sheet:** `...\qa18\crops_retest13\`, `...\qa18\screens_retest13_sheets\`.

---

## 5. Retest13 sonuç değerlendirmesi

**Temiz / doğrulananlar:**
- **C7 duvarlar:** S1 yok (06b bindirmesi bitti; T1/T2/T3 duvarlar sürekli, ön kesen yok, zeminsiz konuk yok, `24` pill temiz, `26c`/`15` hayalet görünür).
- **VEN-M-03:** ✓ canlı mekân kart arkasında.
- **P13:** duvarlar/bar/pin/Automatic kart/Necmi duygu ✓.

**RETEST13 YENİ S2 REGRESYONLARI (düzeltilecek — retest12'de temizdi; S1 yok):**
- **PLAN paneli:** boş readiness / değerler / sabit gider satırı yok / `Placing Chandelier` yok / sekmeler kırpık; 25b kart yazıları yok; 26c aşırı karanlık.
- **Raporlar:** gider etiketleri yok; `12b` `+$40,000` eksisiz; KEY METRICS üst üste; `Gaming re…`.
- **Gazete:** 4 kutu boş / alıntı-gövde kesik / `WEAT` / künye yok.
- **Ayarlar:** AUDIO/DISPLAY/GAMEPLAY/ACCESSIBILITY başlıkları ve ses/çözünürlük yazıları yok (`Nor…`); 27 ACCESSIBILITY 4 satır görünür ama başlık/etiket eksik.
- **Gardırop:** çipler üst üste / açıklama kesik / `Rem…`.
- **Personel:** `L… Bon… Rais… F…` üst üste (17c temiz).
- **Şehir haritası + sıralama:** 18/18b tamamen boş, liderlik adları yok, alt bar kapsülleri üst üste.
- **`02_character`:** sağ panel okunamaz.
- **`24`:** etiketler kesik / `Sell items` boş.
- **`23`:** `AUTOSAVE` çakışık.
- **Sokak:** `HAND IN PROGR…`, `$…`, `05d–f` seçim yazıları yok.
- **`21_phone`:** paragraf kesik / HUD üst üste.
- **`13`:** rulet başlık çakışması.
- **`06c`/`19`:** gövde kesik.
- **`CHEAT (KEYBO…)`:** kırpık.
- **S3:** menü `NO SAVE YET`/`OVERWRITES SAVE` wrap, footer/versiyon wrap, slogan yok.
- **BAL18:** PLAN sabit gider dökümü hiçbir karede görünmüyor; Blackjack masa yazısı `3:2` ama varsayılan varyant 6:5 (metin/veri çelişkisi).
- **P13:** gazete içeriği bozuk, rapor çerçeve layout bozuk; Vegas tema kartı bu sette görünmüyor (smoke tema döngüsü açmıyor); T3 perde arkası 1 baş, T2 raf arkası figür, T1 dama matı devam ediyor.

**Muhtemel kaynak:** `4e39de4`/`a12b3d3` entegrasyonları — özellikle A11Y büyük `UiA11y`/runtime metin ölçeği/CanvasScaler veya `SceneBuilder`/panel runtime kurucularının statik TMP metinlerini/element boyutlarını ezmesi. Önce `git diff b2fc072..a12b3d3` içinde UI text/font/layout değişikliklerine bak; retest13 kareleriyle hızlı karşılaştır. Düzeltme `main`'den yeni dalda (öneri: `qa/wave1-retest14`) taze fix ajanıyla.

---

## 6. Sıradaki adımlar (öncelik sırası)

1. **Retest13 S2 layout regresyonlarını düzelt** + BAL18 PLAN gider dökümü/Blackjack metin çelişkisi + Vegas tema kartı görünürlüğü + smoke/QA.
2. **Paralel QA:**
   - Lint (allowlist düzeltmesi: `15_placement_ghost ≈ 26c` aHash istisnası).
   - HCI retest (yeni S2/S3 + A11Y büyük kontrol listesi).
   - Görsel kapı v2 retest (puan/kapı).
   - **720p (1280×720) ayrı kare seti** (27_settings, 09f, 16c/d, 17, 23, 19, 20, 05c/d/g, cutscene; plan `retest13_kit\retest13_notes_expected.md`).
   - Canlı klavye/odak + Esc matrisi + Reduce Motion/Colorblind doğrulaması (`[Canlı]`).
3. **Blocker çıkarsa** fix→retest döngüsü (worktree'lerde paralel hazırlık mümkün; tek Unity sıralı doğrular).
4. **QA raporlarını `docs/qa/` altına commit** + `origin/main` senkronu + PR.
5. **Reviewer 2. tur + Regression/Exit Criteria test ajanı** → `docs/qa/QA_REVIEW_r18.md` / `docs/qa/QA_EXIT_CHECK_r18.md` (exit kriterleri `docs/qa/QA_EXIT_CRITERIA.md`).
6. **Yeni Windows build + zip** (kullanıcı istedi; Release Manager/ayrı build adımı; build/zip gitignore — commit'leme; önceki `Builds/Windows/HouseEdge_v0.1.131_win64.zip` eski).
7. **Kullanıcı serbest oynanışı:** `docs/qa/PLAYTEST_CHECKLIST_r18.md` → `PLAYTEST_NOTES_r18.md` (exit kriter 12).
8. `origin/fix/mekan-gorsel-hareket`'in `18ee711` rapor commit'i alınmadı (isteğe bağlı).

---

## 7. Bilinen tuzaklar

- Unity reimport/`Rebuild` bazı `*.png.meta` (importer `script:` satırı) + font `.asset` dosyalarını yeniden yazıp `P12*/P11C*ArtIntegrationTests`'i kırabilir → beklenmeyen churn'ü `git restore` et; yalnız gerçek yeni asset `.meta`'ları commit'le.
- Tam EditMode suite tek MCP çağrısında 10 sn timeout verebilir → per-sınıf/parçalı koş, logları birleştir.
- `Generate All` ve `Rebuild All Scenes` beklenmedik asset drift/prefab churn riski → ikinci koşu 0 diff doğrula.
- Unity modal'ları (Save Scene / modified externally) `PostMessage BM_CLICK` ile kapatılabilir (`fix_c5_win_click.ps1`).
- Smoke tetik: `House Edge/Debug/Auto Play Smoke (QA8 Diag)`, ~6 dk, 74 kare, `wsreq.cjs`; tetik başarısızsa 60 sn'de `stop` + tekrar.
- P13 `VenueWallMetrics` sprite PNG'leri değişirse yeniden ölçülmeli.
- Ana klasörde `git pull`/`checkout` öncesi Unity boş sahnede olmalı; `opencode.jsonc` commit'lenmez.

---

## 8. Dosya yolları

- **QA raporları:** `C:\Users\tuna9\AppData\Local\Temp\opencode\qa18\` — `smoke_retest13_notes.md`, `lint_r18_retest13\` (özet yoksa klasör), `visual_gate_retest12.md`, `wall_audit_retest12.md`, `hci\retest12_verification.md`, `roles\*.md`, `review\QA_REVIEW_r18.md`, `retest13_kit\`, `p13_processed\`, `prep_*_report.md`, `fix_*` logları.
- **Kareler:** `references\out\onizleme\{r18 (retest13), r18_attempt13 (retest12), r17}`.
- **Karşılaştırma paketi:** `references\out\onizleme\karsilastirma\` + Desktop `HouseEdge_Oynanis_Once_Sonra_r18\`.
- **P13 paketi:** `C:\Users\tuna9\Downloads\P13_teslim.zip`, `C:\Users\tuna9\Desktop\P13_teslim_paketi.zip`, `C:\Users\tuna9\Desktop\P13_ISTEK_LISTESI.txt`, `...\qa18\p13_processed\`.
- **Handoff kopyaları:** `docs/HANDOFF.md` (repo), `C:\Users\tuna9\Desktop\HANDOFF_r18_retest13.md`, `C:\Users\tuna9\AppData\Local\Temp\opencode\qa18\HANDOFF_r18_retest13.md`.
- **Araçlar:** MCP helper `...\opencode\qa5\wsreq.cjs` (port 8090), modal kapatma `...\qa18\fix_c5_win_click.ps1`, limit watchdog `...\opencode\limit_watchdog.ps1`, duvar ölçüm `...\qa18\fix_int_measure_walls.py`.

---

## 9. Tarihsel bağlam (önceki handoff'tan korunanlar)

- **Referans stili kararı (14.12.2026):** Oyun `references\*.jpeg` referans stiline benzemeli: açık krem yuvarlak kartlar, üstte ortalanmış kaynak kapsülleri, sol üst rozet, sağ üst City Rank, sol alt ikon araç çubuğu, sağ alt hız düğmeleri; build modunda sekmeli görselli kart ızgarası ve alt aksiyon çubuğu; çok odalı `rom_*` duvar/zemin kesiti, kalabalık masalar, izometrik şehir dioraması + liderlik/milestone kartları, sıcak lambalar/neon/URP 2D ışıklar. Her QA turunda referansla yan yana karşılaştırma yapılır. (Eski `bgd_*` tek resim yaklaşımı ve koyu UiTheme geride kaldı.)
- **Görsel üretim akışı:** Kullanıcı ekibi Nano Banana 3 ile üretir; paketler `references\out\packages\` altında (README + prompts.txt + referanslar, zip ≤25 MB); teslim zip'leri `Downloads`'a gelir, `tools/art/process_delivery.py` ile işlenir (eşleştirme, QC, şeffaflaştırma, placeholder üzerine yazma; `.meta` dosyalarına dokunulmaz). Git LFS kullanılmıyor; Sketchfab S3 indirmeleri çalışmıyor.
- **Ortam:** Geçici dosyalar `C:\Users\tuna9\AppData\Local\Temp\opencode\`. Unity'ye ihtiyaç duymayan işler worktree'lerde paralel yürür.

---

## 10. Ajan çalışma yöntemi

- Ayrıntı ve keskin kurallar proje kökündeki `AGENTS.md`'dedir; her ajan işine başlamadan önce okur. Özel roller `docs/agents/README.md` altındadır; her çağrıda taze ajan + rol dosyası kullanılır.
- Her iş için taze alt ajan açılır; uzun ömürlü ajan onlarca iş boyunca tekrar kullanılmaz. Oturum ID'siyle devam yalnız aynı dosyada çok kısa ek iş içindir. Context şişerse görev kesilir ve iş dosya + çıktı referansıyla yeni ajana devredilir.
- İşler küçük paketlere bölünür: en fazla 3–5 dosya ya da tek ekran/tek sorun demeti, tek kabul kriteri. Prompt; amaç + ilgili dosyalar + kabul kriteri + çalışma komutları + kısa rapor formatını içerir; geçmiş sohbet taşınmaz.
- QA turu tek ajana verilmez: (1) senkron + Rebuild + testler, (2) duman testi + kare çekimi, (3) lint + görsel kapı, (4) build + zip, (5) rapor + PR. Her adım durumunu dosyadan okur (`docs/qa/*`, `Temp\opencode\qaN\*`).
- Merge kuyruğu tek uzun ajana verilmez; PR başına/küçük partide taze ajan açılır.
- Bilgi ajan hafızasıyla değil dosyayla akar (`docs/qa/SMOKE_BUGS_*`, bu dosya, `VISUAL_PUNCHLIST_*`, ekran klasörleri). Rapor kısadır (PR URL, değişen dosyalar, test sonucu, açık kalanlar); önceki raporlardan madde kopyalanmaz, her bulgu güncel kare/log ile doğrulanır.

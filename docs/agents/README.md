# House Edge — Oyun Geliştirme Alt Ajan Rolleri Kataloğu

Bu klasördeki dosyalar House Edge'de taze alt ajanlara verilecek **kalıcı rol tanımlarıdır**. Tek uzun ömürlü oturum değildir: her çağrıda **taze ajan + ilgili rol dosyası + görev bağlamı (dosya/kare/log yolları)** verilir; ajan önceki sohbeti taşımaz, yalnızca repodaki kanıtı okur. Rol dosyası ajanın "kim" olduğunu, görev promptu ise "ne" yapacağını tanımlar.

Kurallar `AGENTS.md` ve `docs/qa/QA_EXIT_CRITERIA.md` ile uyumludur; çelişkide bu belgeler esas alınır. Bu katalogda **Ethics/Compliance & Age-Rating Reviewer rolü yoktur** (bilinçli kapsam kararı).

## 1. Katalog tablosu

| Rol | Dosya | Ne zaman çağrılır / sıklık | Tipik çıktı dosyası & bulgu ID prefix'i | Exit/QA etkisi | Öncelik |
|---|---|---|---|---|---|
| **Economy & Balance Analyst** | `economy_balance_analyst.md` | Denge/ekonomi değişikliği, yeni mekân/upgrade/personel/mini oyun sonrası; QA turunda rapor aritmetiği için; orta sıklık | `docs/qa/BALANCE_REVIEW_rN.md` · `BAL18-01` | Genelde bilgilendirici; kanıtlı ekonomi tutarsızlığı S1 ise gate adayı (HCI-09 / exit #8) | Orta |
| **Test Designer / QA Automation** | `test_designer_qa_automation.md` | Feature/fix sonrası test kapsamı, QA turu başı, AutoPlaySmoke senaryosu, exit öncesi matris; sık | `docs/qa/TEST_PLAN_rN.md` · `TEST18-01` | Gate'e girdi sağlar (exit #2/#3/#5); kapsam boşlukları gate riski olarak raporlanır | Yüksek |
| **Art Director / Art Pipeline QA** | `art_director_pipeline_qa.md` | Sanat teslimi (`art_inbox`/zip), referans uyum incelemesi, yeni sanat paketi spec'i, QA turu görsel kontrol; sık | `docs/qa/ART_PIPELINE_REVIEW_rN.md` + `references/out/packages/...` · `ART18-01` | Teslim QC ve VISUAL_GATE v2 girdisi; S1/P0 görsel bulgu gate adayı (exit #6) | Yüksek |
| **Narrative & Copy / Localization Editor** | `narrative_copy_localization_editor.md` | Yeni UI metni/olay/gazete/telefon/karar kartı, QA turu metin taraması; orta sıklık | `docs/qa/COPY_EDIT_rN.md` · `COPY18-01` | Bilgilendirici; kritik tutarsızlık HCI-05/12 altında gate'e bağlanır | Orta |
| **Systems / Game Designer** | `systems_game_designer.md` | Yeni feature/mechanic/karar/milestone tasarımı, kural/edge-case netleştirme; feature başına bir kez | `docs/qa/DESIGN_SPEC_<feature>.md` · `DES18-01` | Bilgilendirici; uygulama öncesi tasarım onay kapısı (kullanıcı/orkestratör) | Orta |
| **Accessibility Specialist** | `accessibility_specialist.md` | UI/akış değişikliği, yeni ekran, QA turu (kare seti), kontrast/klavye/ses ayarı; orta sıklık | `docs/qa/A11Y_REVIEW_rN.md` · `A11Y18-01` | Ölçülebilir AA ihlali S1 ise gate adayı (exit #8 / HCI-11); diğerleri bilgilendirici | Yüksek |
| **Performance & Optimization Analyst** | `performance_optimization_analyst.md` | Smoke/rebuild süresi artışı, büyük sanat/atlas değişimi, gece akışı hitch şüphesi; seyrek | `docs/qa/PERF_REVIEW_rN.md` · `PERF18-01` | Genelde bilgilendirici; timeout/hitch S1 ise gate adayı | Düşük–Orta |
| **Technical Architect / Code Quality** | `technical_architect_code_quality.md` | Fix PR diff incelemesi, büyük refactor/veri kataloğu değişimi, QA turu kod sağlığı; orta sıklık | `docs/qa/TECH_REVIEW_rN.md` (PR için `_rN.k.md`) · `TECH18-01` | Bilgilendirici; P0/P1 mimari/veri/güvenlik bulgusu gate adayı (Reviewer'ı besler) | Orta |
| **Audio Director / SFX Auditor** | `audio_director_sfx_auditor.md` | Ses/müzik kapsama denetimi, müzik adayı araştırması, yeni olay/ekran sesi; seyrek–orta | `docs/qa/AUDIO_REVIEW_rN.md` · `AUDIO18-01` | Bilgilendirici (ses şu an backlog); sesin çalışmaması S1 ise gate adayı | Düşük |
| **Release Manager / Build Engineer** | `release_manager_build_engineer.md` | **Yalnız kullanıcı build/zip/sürüm açıkça istediğinde**; çok nadir | `docs/qa/RELEASE_NOTES_v<ver>.md` + `Builds/Windows/HouseEdge_v<ver>_win64.zip` · `REL18-01` | Tetiklendiğinde gate (exit #11); tetiklenmezse N/A | Çok düşük |

> ID prefix'lerindeki `18` tur numarasıdır (`r18` → `18`); yeni turda `r19` → `BAL19-01` vb. kullanılır. Aynı turda farklı dosya/alt iterasyon varsa `_rN.k` son eki kullanılır.

## 2. Mevcut rollerle ilişki

Bu katalog mevcut rolleri **tekrar tanımlamaz, tamamlar**:

| Mevcut rol | Kaynak | Bu katalogdaki karşılığı |
|---|---|---|
| **HCI Evaluator** | `docs/qa/HCI_GAME_UX_STANDARD.md` (HCI-01…HCI-12, `HCI-RN-xx`) | Erişilebilirlik Specialist HCI-11'in ölçüm tarafını derinleştirir ve **tekrar bulgu açmaz**; Copy Editor metin/ton bulgularını HCI-05/12'ye bağlar; QA/Reviewer çıktıları HCI raporunun yerine geçmez. |
| **Game Feel / PX Analyst** | `docs/qa/GAME_FEEL_PX_STANDARD.md` (yürürlüğe girdiğinde) | Systems/Game Designer tasarım niyetini, Test Designer ölçülebilir senaryoyu sağlar; his/feedback bulguları PX'in alanında kalır. |
| **Reviewer / Regression / Exit Tester** | `docs/qa/QA_EXIT_CRITERIA.md` | Technical Architect PR diff incelemesi yapar ama Reviewer'ın `ONAY`'ı yerine geçmez; Test Designer matrisi Exit Test Runner'ın kanıtını besler; Release Manager exit #11'i işletir. |
| **Fix Ajanları** | `AGENTS.md`, `QA_EXIT_CRITERIA.md` §4 | Tüm bu rollerin bulguları ayrı ve taze fix ajanına gider; fix ajanı bulgu ID'sine atıf yapar, rol ajanı düzeltme yapmaz. |
| **Orkestratör** | `AGENTS.md` | Hangi rolün hangi tetikleyiciyle çağrılacağına karar verir, çıktıları dosyadan okur, kullanıcı onayı gereken kararları (denge değişikliği, build, müzik lisansı, tasarım kapsamı) kullanıcıya sorar. |

## 3. Ortak rol kuralları

- **Kanıtsız bulgu yok:** Her bulgu kare (`references/out/onizleme/rN/*.png` + koordinat/kırpma), kod (`dosya:satır`), log (`Temp\opencode\qaN\logs\*`) veya simülasyon çıktısı (`tools/balance/*.py` seed + çıktı) ile desteklenir; desteklenemeyen iddia "Doğrulanamayanlar / `[Canlı]`" listesine gider, bulgu sayılmaz.
- **Etiket:** `[Kare]` (ekrandan ölçülebilir), `[Kod]` (kaynaktan çıkarıldı, canlı teyit gerekli), `[Canlı]` (etkileşim/zamanlama/klavye/ses — Unity oynatma veya smoke kaydı gerekir). Playtest/gözlem verisi ayrı `[Playtest]` etiketiyle ve kaynağıyla yazılır.
- **Salt okunur rol:** Bu rollerin hiçbiri kod/asset/prefab/sahne düzeltmez, commit/push/merge yapmaz; yalnız rapor/bulgu dosyası (veya `references/out/...` altında gitignore'lu staging paketi) yazar. İstisna: içerik/prompt/revizyon paketleri staging'e (`references/out/...`, `Temp\opencode\...`) yazılabilir; kod değişikliği ayrı taze fix ajanının işidir.
- **Build yasağı:** Build/zip yalnız kullanıcı açıkça istediğinde Release Manager ile alınır; diğer roller build tetiklemez. `.exe` çalıştırma, gerçek fare/klavye/pencere odağı ve otomatik Unity/BLender başlatma yasaktır.
- **Bulgu kartı:** ID, ekran/kare, şiddet (S1/S2/S3 veya P0–P3), etiket, kanıt, kullanıcı/geliştirici etkisi, öneri (tür + tek cümle + kabul kriteri), ilişki (V/HCI/REV/WP/D-xx), doğrulama yöntemi. Kısa rapor: özet tablo + bulgu kartları + doğrulanamayanlar; önceki turdan madde kopyalanmaz.
- **Dil:** Rapor ve ajan iletişimi Türkçe; oyun içi alıntılar İngilizce orijinaliyle. Commit/PR/rapor metinlerinde AI/model atfı yoktur.
- **Çıktı yolları:** Kalıcı raporlar `docs/qa/*_rN.md` (veya role özel `docs/qa/DESIGN_SPEC_<feature>.md`); büyük kare/kırpma/staging çıktıları `references/out/...` (gitignore'lu) veya `C:\Users\tuna9\AppData\Local\Temp\opencode\qaN\`; build çıktısı `Builds/` (gitignore'lu, commit'lenmez).
- **Tek Unity / tek Blender:** Unity gerektiren ölçümler (yalnız Performance Analyst ve istisnai olarak Test Designer/Accessibility) orkestratör koordinasyonuyla yapılır; aynı anda ikinci Editor açılmaz. Çoğu rol dosya/kare/log üzerinden çalışır.
- **Yeni tur kuralı:** Önceki raporlardan madde kopyalanmaz; her bulgu güncel kare/log/sim ile doğrulanır. Çakışan V-ID/HCI-ID tekrar açılmaz, linklenir.

## 4. Çağrı matrisi

| Tetikleyici | Paralel çağrılan roller | Sıralı bağımlılık |
|---|---|---|
| **Feature / mechanic tasarımı** | Systems/Game Designer (lider) · Economy & Balance Analyst (denge taslağı/sim) · Narrative & Copy (metin iskeleti) · Accessibility Specialist (erişilebilirlik tasarım notu) | Technical Architect mimari uygunluk notunu taslak sonrası verir; tasarım kullanıcı/orkestratör onayına gider |
| **Fix PR'ı / kod değişikliği** | Technical Architect (diff incelemesi) · varsa ilgili rol (UI metni → Copy, UI/panel → Accessibility, ekonomi → Balance, görsel → Art Director) | Reviewer `ONAY`'ı ayrı süreçtir; roller onun yerine geçmez |
| **Sanat teslimi** (`art_inbox`, zip) | Art Director / Art Pipeline QA (teslim QC + referans hizalama) | QC'den geçen asset staging'e girer; entegrasyon ayrı fix ajanı; kontrast etkisi varsa Accessibility sonradan kareyle bakar |
| **QA turu (rN)** | Kare seti hazır olunca paralel: Test Designer (kapsam/eksik kare/flaky matris) · Accessibility (kontrast/ölçüm) · Art Director (referans hizalama/stil) · Copy Editor (kare metin taraması) · Economy & Balance (rapor aritmetiği + sim) · Technical Architect (kod/diff sağlığı) · Audio (kapsama haritası) — mevcut HCI evaluator'lar ve Game Feel/PX ile birlikte | Görsel kapı/lint sonrası sentez; Exit Test Runner ve Reviewer orkestratör katmanında |
| **Büyük içerik değişimi** (olay/katalog/milestone/dalga) | Systems + Narrative/Copy + Economy & Balance + Accessibility (paralel) · Audio (ses ihtiyaç listesi) | Technical Architect veri bütünlüğü (catalog/orphan/save) kontrolünü içerik dalı sonrası; Test Designer senaryoları günceller |
| **Ses/müzik ihtiyacı veya araştırması** | Audio Director / SFX Auditor (tek; web araştırması + aday tablosu) | Kullanıcı onayı → ayrı fix/integration ajanı |
| **Release (yalnız kullanıcı isteğiyle)** | Release Manager (tek) + Test Designer (release smoke checklist) | Önce QA exit/Reviewer onayı → Release Manager build/zip/sürüm notu → QA/Reviewer akışına kanıt |

**Paralellik ilkesi:** Birbirinin çıktısını girdi olarak okumayan işler beklemeden paralel açılır (ör. kopya taraması ile ekonomi simülasyonu). Gerçek bağımlılık varsa (sanat teslimi → entegrasyon, tasarım → uygulama, build → release notu) sıralı ilerlenir. Her rol çağrısı ayrı taze ajandır; aynı ajan iki rolü birden üstlenmez (ör. hem evaluator hem fix).

## 5. Build politikası

- Build/zip yalnız kullanıcı **açıkça** istediğinde alınır; proaktif/otomatik build yoktur. QA turlarında exit kriteri 11 onay yoksa `N/A` işlenir (`QA_EXIT_CRITERIA.md` §2).
- Release Manager yalnız bu tetikleyicide çağrılır; `ProjectSettings.asset` içindeki `bundleVersion` artışı, `House Edge/Build/Windows (Release)` menüsü (veya `tools/build/build_windows.ps1`), `Builds/Windows/HouseEdge_v<ver>_win64.zip`, sürüm notu ve `gitignore`/atıf kontrolleri onun sorumluluğudur. `.exe` çalıştırılmaz; doğrulama build log'u + Unity içi smoke + kare kanıtıyla yapılır.
- Build/paketler gitignore'ludur, commit'lenmez; `opencode.jsonc` commit'lenmez.

## 6. Kullanım adımı (orkestratör için)

1. Tetikleyiciyi çağrı matrisinden seç; ilgili rol dosyasını ve gerekli kanıt yollarını topla.
2. Taze alt ajana rol dosyasını + görev promptunu (rol dosyasındaki "Kopyala-yapıştır ajan promptu" şablonunu doldurarak) ver; geçmiş sohbeti yedirme.
3. Çıktı dosyasını (`docs/qa/*_rN.md`) veya staging klasörünü yükle; bulgu ID'lerini fix paketlerine dağıt.
4. Kullanıcı onayı gereken kararları (denge değişikliği, lisanslı müzik, build, kapsam) tek maddede sor; diğer işleri durdurmadan devam et.

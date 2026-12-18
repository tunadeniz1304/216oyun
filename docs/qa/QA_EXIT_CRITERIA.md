# House Edge — QA Exit Criteria ve Reviewer / Regression / Fix Döngüsü Protokolü

> Tarih: 17 Aralık 2026 · Durum: Yürürlükteki süreç tanımı · Kapsam: her QA turu (r18, r19, …)
> İlgili belgeler: `AGENTS.md`, `docs/HANDOFF.md`, `docs/qa/VISUAL_GATE.md` (v2), `docs/qa/VISUAL_AUDIT_2026-12-17.md`, `docs/qa/ART_REQUESTS.md`, `docs/art/P11_P12_REVISION_LIST.md`, `docs/qa/HCI_GAME_UX_STANDARD.md`, `docs/qa/OYNA_VE_TEST_ET.md`, `tools/qa/screenshot_lint.py`, `tools/art/process_delivery.py`.
> Bu doküman süreç tanımıdır; kod/asset değiştirmez, Unity veya git işlemi başlatmaz.

## 1. Amaç ve roller

**Amaç:** Bir QA turu ancak aşağıdaki exit criteria maddelerinin tamamı **Pass** ve taze Reviewer **ONAY** verdiğinde kapanır. Döngü; review → regresyon/exit testleri → fix → tekrar review sırasıyla, kullanıcı kararı gerektiren bir engel yoksa exit'e kadar sürer.

| Rol | Yapar | Yapmaz |
|---|---|---|
| **QA / Evaluator** | Kare alır, smoke/log toplar, lint, görsel kapı, HCI değerlendirmesi yapar; bulguları kanıt dosyalarına yazar. | Kod/asset/prefab düzeltmez, commit/push etmez. |
| **Reviewer** | Fix PR diff'ini, bulgu kapanışını, test/kanıt doğruluğunu inceler; `ONAY` veya `DEĞİŞİKLİK İSTE` verir. | Kod/asset düzeltmez; kendi düzeltmesini onaylamaz. |
| **Regression / Exit Test Runner** | Tüm kapıları bağımsız koşar, exit tablosunu kanıtla doldurur. | Bulgu düzeltmez; test sonucu olmadan Pass yazmaz. |
| **Fix Ajanı** | Yalnız kapsamındaki bulguları düzeltir, gerekli regresyon testini ekler, PR açar. | QA/review yapmaz; kendi PR'ına "görsel doğrulandı" yazamaz. |
| **Orkestratör** | İşi paketlere böler, taze ajan atar, dosya durumunu okur, kullanıcıya rapor verir. | İşi kendisi yapmaz; kullanıcı onayı gereken kararı kendi vermez. |

**Kurallar (AGENTS.md ile uyumlu):**
- Her rol **taze oturum** açar; aynı ajan hem QA hem fix yapmaz. Uzun ömürlü ajan tekrar kullanılmaz.
- QA/Reviewer/Test ajanı yalnız **bulgu + kanıt dosyası** yazar (log, kare, Markdown); kod/asset düzeltmez, commit etmez.
- Fix ayrı ve taze ajanındır; bulgu dosyasını (ve gerekirse kare/log kanıtını) önce okur, PR başlığında/açıklamasında bulgu ID'sine (Vxx / HCI-xx / WP-x / BUG-Rxx-xx / REV-xx) atıf yapar.
- Gerçek fare/klavye/pencere odağı ve `.exe` çalıştırma yasaktır. Girdi yalnız Unity içi `Button.onClick.Invoke` veya InputSystem sanal cihazıyla verilir.
- Commit/PR/merge metinlerinde **AI/model atfı yoktur** ("Co-Authored-By", "Generated with", Claude/AI/model adı yazılmaz).
- Ana klasörde `git pull`/`checkout` öncesi Unity'de boş sahneye geçilir; tek Unity, tek Blender.
- Bilgi ajan hafızasıyla değil dosyayla aktarılır; her bulgu güncel kare/log ile doğrulanır, önceki rapordan kopyalanmaz.

### Çıktı dosyası konvansiyonları

| Çıktı | Yol | Sahip |
|---|---|---|
| QA tur raporu | `docs/qa/SMOKE_BUGS_wave1_rN.md` | QA ajanı |
| Ekran görüntüsü lint | `docs/qa/SCREENSHOT_LINT_rN.md` | QA ajanı |
| Görsel kapı | `docs/qa/VISUAL_GATE_rN.md` (+ `VISUAL_PUNCHLIST_rN.md`) | QA ajanı |
| HCI değerlendirmesi | `docs/qa/HCI_REVIEW_rN.md` | HCI değerlendiricisi |
| Reviewer raporu | `docs/qa/QA_REVIEW_rN.md` (alt iterasyon: `QA_REVIEW_rN.k.md`) | Reviewer |
| Exit kontrol tablosu | `docs/qa/QA_EXIT_CHECK_rN.md` (alt iterasyon: `QA_EXIT_CHECK_rN.k.md`) | Test runner |
| Çalışma kanıtları | `C:\Users\tuna9\AppData\Local\Temp\opencode\qaN\logs\*`, `qaN\screens\*` | QA/Test |
| Resmi kare seti | `references/out/onizleme/rN/` (gitignore'lu, 1920×1080) | QA |

Alt iterasyon adı `rN.k` (ör. `r18.1`, `r18.2`): aynı ana tur içindeki fix→review→exit test döngüsüdür; ana tur `rN` yeni smoke/kare setini temsil eder. Fix PR'ı yalnız etkilenen ekranların yeniden karelenmesini gerektiriyorsa kareler `references/out/onizleme/rN/` altında güncel commit ile değiştirilir; tam yeni tur gerekirse `r(N+1)` açılır.

## 2. Exit criteria (ölçülebilir Pass/Fail)

| # | Kriter | Eşik / ölçüm | Kanıt dosyası / komut | Durum |
|---:|---|---|---|---|
| 1 | **Derleme & Unity Console** | Unity 6000.7.0f1 derleme **0 hata**; `Rebuild All Scenes` + temiz açılış sonrası Console'da **0 hata**; yalnız kabul edilmiş uyarı listesi (r17: UAL0010/13, `decision_raid` weight-0 notu) ve **yeni uyarı yok**. | `qaN/logs/rebuild*.log`, Unity Console çıktısı, `SMOKE_BUGS_wave1_rN.md` | ☐ |
| 2 | **Unity EditMode testleri** | `Slow`/`Explicit` + `Category("MonteCarlo")` sınıfları (`MonteCarloTests`, `Wave2MonteCarloTests`) hariç set **%100 pass / 0 fail / 0 skip**; hariç tutulan sınıf/test sayısı raporda açıkça yazılır. | Unity Test Runner EditMode; `qaN/testresults.json`, `SMOKE_BUGS_wave1_rN.md` | ☐ |
| 3 | **Headless / logic testleri** | `net8`/NUnit harness'ta logic kaynaklı **yeni fail yok**; bilinen ortam ECall/prefab fail listesi baseline (r17) ile **birebir aynı**; yeni regresyon testleri eklenmiş ve yeşil. | `qaN/logs/runtests.log` veya `testresults.json`; baseline karşılaştırması | ☐ |
| 4 | **Regresyon** | Daha önce kapatılan P0 WP-1…WP-9 ve önceki QA bulguları (BUG-R*, VP*, HCI*) yeniden açılmamış; etkilenen kritik akışlar regresyonsuz: sokak → oyunlar → gece raporu → mekân/PLAN → gece → rapor → karar → citymap → kayıt/ayarlar → gazete/ara sahne. | `SMOKE_BUGS_wave1_rN.md` regresyon bölümü, smoke log, `QA_EXIT_CHECK_rN.md` | ☐ |
| 5 | **Smoke koşusu** | `House Edge/Debug/Auto Play Smoke (QA8 Diag)` resmi koşusu **0 FAIL / 0 timeout**; beklenen tüm kareler eksiksiz (eksik/fazla/0 bayt/siyah/boş/yanlış ekran yok); `smoke.log` + `CAPTUREMETA` (dosya, sahne, gece, mod, kasa, rapor) tutarlı; duman akışında `PhoneCallPanel`/`TablePanel` gibi modal bloklaması yok. | `qaN/logs/smoke_rN.log`, `qaN/screens/` (73 kare r17 seti), `SCREENSHOT_LINT_rN.md` | ☐ |
| 6 | **Görsel kapı (VISUAL_GATE v2)** | (a) yapıştırılmışlık ve (b) kesilme/çakışma otomatik maddeleri temiz; **kritik auto-fail yok** (yapıştırılmış/üst üste binme/kırpma/taşma); puan **≥ 3** ve P0 yok; S1/P0 görsel bulgular ya kapanmış ya kullanıcı onayıyla ertelenmiş; P10/P11/P12 yeni sanatı karelerde görünür, bozuk/placeholder değil. | `docs/qa/VISUAL_GATE_rN.md`; `references/out/onizleme/rN/` + `_gate/` | ☐ |
| 7 | **Ekran görüntüsü lint** | `--profile qa` ile **0 ERROR** (çıkış kodu 0); eksik zorunlu kare 0; byte-özdeş duplicate 0; `duplicate-state`/`overexposed` WARN'ları raporda tek tek gerekçelenir. | `python -I tools/qa/screenshot_lint.py <qaN/screens> --profile qa --out docs/qa/SCREENSHOT_LINT_rN.md` | ☐ |
| 8 | **HCI & oyun UX** | `docs/qa/HCI_GAME_UX_STANDARD.md` tam değerlendirmesi; ekran×heuristik matrisi ve kapsam listesi tam; **şiddet 3–4 açık bulgu yok**; şiddet 1–2 bulgular fix ya da gerekçeli kabul/erteleme kararına bağlı; ekran görüntüsüyle doğrulanamayan etkileşim maddeleri ayrı listelenmiş ve canlı/Unity smoke kanıtı ya da açık kabul notuyla kapatılmış. | `docs/qa/HCI_REVIEW_rN.md`, `qaN/logs/*` | ☐ |
| 9 | **Reviewer onayı** | Taze Reviewer raporunda **blocking (REV-P0/P1) açık bulgu yok**; diff kapsam/doğruluk/test kalitesi/güvenlik-gizli regresyon/atıf kuralı (`Co-Authored-By` yok) kontrolü tamam; karar **ONAY**. | `docs/qa/QA_REVIEW_rN(.k).md` | ☐ |
| 10 | **Depo & süreç** | Tüm fix PR'ları `main`'e merge; `origin/main` son commit'leri QA raporlarıyla uyumlu; ana klasör senkron; `opencode.jsonc` yerel ayarı korunmuş/commit'lenmemiş; build/paketler `.gitignore`'da ve commit'siz; `SMOKE_BUGS_wave1_rN.md` + lint/HCI/review/exit-check dosyaları yazılmış ve commit'li. | `git log origin/main`, `git status`, `gh pr list`, dosya kontrolü | ☐ |
| 11 | **Build + zip (opsiyonel kapı)** | Yalnız kullanıcı onayıyla: `House Edge/Build/Windows (Release)` başarılı; `Builds/Windows/HouseEdge_v<version>_win64.zip` üretilmiş; `bundleVersion` artışı ve sürüm notu tutarlı. Exe çalıştırılmaz; doğrulama Unity içi smoke + build log/raporu ile yapılır. Onay yoksa **N/A** işlenir, Fail sayılmaz. | `Builds/Windows/build_report.txt`, zip boyut/tarih, `SMOKE_BUGS_wave1_rN.md` | ☐ |
| 12 | **Serbest oynanış / insan doğrulama kapısı (son kapı)** | Kullanıcı veya yetkili insan oyuncuyla en az ~20–30 dk yönlendirmesiz serbest oynanış; kritik akışlar baştan sona tamamlanır; ölü son/bloklayıcı (S1) yok; `[Canlı]` HCI maddeleri doğrulanır; bulgular `docs/qa/PLAYTEST_NOTES_r18.md` (veya kullanıcı notu) olarak kaydedilir. Makine kapıları PASS olsa bile bu kapı PASS olmadan exit sayılmaz; durum `BEKLEMEDE (kullanıcı)` olarak izlenir. | `docs/qa/PLAYTEST_CHECKLIST_r18.md`, `docs/qa/PLAYTEST_NOTES_r18.md`, ekran görüntüleri/loglar | ☐ BEKLEMEDE (kullanıcı) |

**Kural:** Her madde `Pass`, `Fail` veya (yalnız 11 için) `N/A` olarak kanıt bağlantısıyla doldurulur. `Fail` veya boş madde varken tur kapanmaz. 12. madde makine kapılarından bağımsız olarak kullanıcı/yetkili insan oyuncu tarafından yürütülür; makine kapıları (1–11) PASS olsa bile 12 PASS olmadan exit sayılmaz ve tabloda/raporda `BEKLEMEDE (kullanıcı)` olarak izlenir.

## 3. Reviewer iş tanımı ve checklist

**İnceler:**
1. **Fix PR diff'i:** Değişen dosyalar bulgu kapsamıyla sınırlı mı; ilgisiz refactor, asset/prefab değişimi, `opencode.jsonc` veya build/paket commit'i var mı?
2. **Bulgu kapanışı:** PR'ın atıf yaptığı her ID (Vxx/HCI-xx/WP-x/BUG-Rxx-xx) gerçekten kök nedenden mi çözülmüş; semptom gizleme/teslimi gevşetme var mı?
3. **Testlerin kanıtı:** Yeni/regresyon testi gerçek davranışı mı sınıyor; skip/ignore/gevşetilmiş eşik yok mu; rapordaki test sayıları log ile uyumlu mu?
4. **UI/asset entegrasyonu:** Sprite/prefab/sahne referansları doğru; eksik/placeholder/bozuk atlas veya 9-slice yok; yeni sanat (P10/P11/P12) ilgili ekranda bağlı.
5. **Kapsam kayması ve regresyon riski:** Ortak modal kuyruğu, kayıt şeması, gece/rapor akışı, ekonomi, sahne geçişleri gibi paylaşılan yüzeylere dokunulduysa etkilenen kritik akışlar listelenmiş mi?
6. **Kural ihlalleri:** Commit/PR/diff'te AI/model atfı (`Co-Authored-By`, `Generated with` vb.) yok; exe çalıştırma, gerçek fare/klavye kullanımı, `opencode.jsonc` commit'i yok.
7. **Doküman/QA kaydı:** Bulgu dosyası, lint/HCI/exit-check kayıtları güncel ve commit'li; kapanan maddeler kanıtla eşleşiyor.

**Çıktı formatı (`docs/qa/QA_REVIEW_rN.k.md`):**

```markdown
# QA Review — rN.k
- İncelenen PR: #... · Base/Head commit: `<hash>` → `<hash>`
- Kapsam: değişen dosyalar (özet)
- Karar: ONAY / DEĞİŞİKLİK İSTE
- Retest gereken alanlar: ...

| REV | Şiddet | Blocking | Dosya:satır | Kanıt / gerekçe | Beklenen düzeltme |
|---|---|---|---|---|---|
| REV-01 | P1 | Evet | `path:42` | ... | ... |
```

**Karar kuralı:** Açık `REV-P0/P1` varsa karar `DEĞİŞİKLİK İSTE`'dir; yalnız `P2/P3` (blocking değil) varsa `ONAY` verilebilir, maddeler takip listesine yazılır. Reviewer kod/asset düzeltmez, yalnız bulgu ve kanıt yazar.

## 4. Döngü protokolü (adım adım)

1. **Fix ajanı (taze):** Bulgu dosyalarındaki (SMOKE_BUGS / HCI_REVIEW / QA_REVIEW / VISUAL_PUNCHLIST) kapsamı düzeltir; küçük paket (dosya grubu/sorumluluk başına en fazla 3–5 dosya ya da tek ekran/sorun demeti) halinde ilerler; gerekli regresyon testini ekler; PR açar (bulgu ID atıflı, atıfsız commit metni).
2. **Reviewer (taze):** PR'ı §3 checklist'iyle inceler; `QA_REVIEW_rN.k.md` yazar; `ONAY` veya `DEĞİŞİKLİK İSTE` verir. PR merge edilmeden önce review tamamlanır.
3. **Regression + Exit Test ajanı (taze):** Tüm kapıları (§2) bağımsız koşar; smoke + kare + lint + görsel kapı + HCI/regresyon kontrollerini yapar; `QA_EXIT_CHECK_rN.k.md` tablosunu Pass/Fail + kanıtla doldurur. Reviewer'ın `ONAY`'ını beklemeden test koşmaz; sıra: önce review, sonra test.
4. **Karar:** Review'da blocking bulgu **veya** exit tablosunda herhangi bir `Fail` varsa: yeni ve taze fix ajanı review + test bulgularıyla görevlendirilir → **2. adıma** dönülür; alt iterasyon numarası `rN.(k+1)` artar.
5. **Kapanış:** Tüm maddeler `Pass` (opsiyonel 11: `Pass` veya `N/A`) ve Reviewer `ONAY` verene kadar döngü sürer. Kullanıcı kararı gereken kapsam değişikliği, dış sanat teslimi (ör. `P11_P12_REVISION_LIST.md` ART-REV-01…05) veya ortam engeli çıkarsa kanıtıyla raporlanır ve yalnız o madde için kullanıcıya sorulur; diğer maddelerin döngüsü devam eder.
6. **Exit:** Final QA raporu (`SMOKE_BUGS_wave1_rN.md` + `SCREENSHOT_LINT_rN.md` + `HCI_REVIEW_rN.md` + `QA_REVIEW_rN.md` + `QA_EXIT_CHECK_rN.md`, varsa `VISUAL_GATE_rN.md`) commit'lenir; rapor PR'ı taze reviewer'dan geçer ve merge edilir; kullanıcı onay verdiyse build + zip alınır (exe çalıştırılmaz).

**3 deneme istisnası:** Aynı kök nedenle üst üste **3 başarısız fix denemesi** olursa kör tekrar yapılmaz: fix ajanı/orkestratör kök neden analizini (deneneler, log/kare kanıtı, neden başarısız) yazıp kullanıcıya seçenek sunar (kapsamı daralt, tasarım/veri kararı al, dış teslim bekle, kabul edilmiş istisna). Bu istisna dışında döngü exit'e kadar sürer.

## 5. Hazır tablolar

### 5.1 Exit criteria tablosu (exit-check dosyasına kopyalanır)

| Kriter | Eşik / ölçüm | Kanıt dosyası / komut | Durum |
|---|---|---|---|
| 1 Derleme & Console | 0 hata; yeni uyarı yok | ... | ☐ Pass / Fail |
| 2 Unity EditMode | %100 pass / 0 fail / 0 skip (MonteCarlo/Slow/Explicit hariç) | ... | ☐ |
| 3 Headless/logic | Yeni logic fail yok; baseline aynı; yeni test yeşil | ... | ☐ |
| 4 Regresyon | WP-1…WP-9 ve kritik akışlar açık değil | ... | ☐ |
| 5 Smoke | 0 FAIL / 0 timeout; kareler tam; modal bloklaması yok | ... | ☐ |
| 6 Görsel kapı v2 | (a)/(b) temiz, puan ≥3, P0 yok, S1 kapanmış/onaylı | ... | ☐ |
| 7 Lint | `--profile qa` 0 ERROR; eksik/byte-özdeş duplicate 0 | ... | ☐ |
| 8 HCI | Matris tam; şiddet 3–4 açık yok; 1–2 bağlı | ... | ☐ |
| 9 Reviewer | Blocking REV yok; karar ONAY | ... | ☐ |
| 10 Depo & süreç | PR'lar merge; main senkron; raporlar commit'li | ... | ☐ |
| 11 Build + zip (opsiyonel) | Kullanıcı onayı; build başarılı; zip + sürüm tutarlı | ... | ☐ Pass / N/A |
| 12 Serbest oynanış / insan doğrulama (son kapı) | ≥20–30 dk serbest oynanış; kritik akışlar tamam; S1/bloklayıcı yok; `[Canlı]` maddeler doğrulandı | `PLAYTEST_NOTES_r18.md` + kare/log | ☐ BEKLEMEDE (kullanıcı) / Pass / Koşullu / Fail |

### 5.2 Reviewer bulgu şablonu

| REV | Şiddet | Blocking | Dosya:satır | Kanıt | Beklenen düzeltme | Durum |
|---|---|---|---|---|---|---|
| REV-01 | P0/P1/P2/P3 | Evet/Hayır | `...` | log/kare/diff satırı | ... | Açık / Kapandı |

### 5.3 İterasyon durum takibi

| İterasyon | Fix PR | Review | Testler | Kalan blocking |
|---|---|---|---|---|
| r18.1 | #... / — | ONAY / DEĞİŞİKLİK İSTE | Pass / Fail (kriter no) | REV-xx, #kriter |
| r18.2 |  |  |  |  |

## 6. QA18 mevcut durumu (başlangıç notu, 17 Aralık 2026)

> Bu bölüm tur ilerledikçe güncellenir; aşağısı r18 başlangıcındaki anlık fotoğraftır. Kanıt: `docs/qa/SMOKE_BUGS_wave1_r18.md` (hazırlanıyor), `C:\Users\tuna9\AppData\Local\Temp\opencode\qa18\`.

| Kapı | Durum | Not / kanıt |
|---|---|---|
| 1 Derleme & Console | Açık | Yeni sanat (P10/P11/P12) entegrasyonu sonrası sahne/prefab yeniden üretimi (`e212aaf`); rebuild/console doğrulaması sürüyor. |
| 2–3 Testler | Açık | Son Unity koşusunda 2 EditMode fail; headless harness'ta 9 fail (yeni sanat `.meta` importer beklentisi + truncating label). |
| 4 Regresyon | Açık | Fix PR'ları merge edildikçe WP-1…WP-9 ve kritik akış smoke'u yeniden koşulacak. |
| 5 Smoke | Başarısız (düzeltme sürüyor) | Resmi koşu 104 PASS / **28 FAIL** (`qa18/logs/smoke_r18.log`); 20 FAIL tek zincirde (`PhoneCallPanel` top-up sonrası kapanmıyor, rapor kuyruğa giriyor); teşhis `qa18/diagnose_smoke.md`. 55 kare var, r17'deki 73'lük setten 18 kare eksik. |
| 6 Görsel kapı | Koşulmadı | Kare seti tamamlanmadan ve smoke düzelmeden yapılmaz; P11C/P12 gazete + ara sahne ve Venue/minigame sanatı eksik kareler nedeniyle henüz doğrulanamadı. |
| 7 Lint | Koşulmadı | Tam kare seti üzerinde `--profile qa` koşturulacak. |
| 8 HCI | Bekliyor | `docs/qa/HCI_GAME_UX_STANDARD.md` üzerinden tam değerlendirme (`HCI_REVIEW_r18.md`) henüz yapılmadı. |
| 9 Review | Yok | Fix PR'ları açıldıkça `QA_REVIEW_r18.k.md` üretilecek. |
| 10 Depo & süreç | Devam | r18 dalı `qa/wave1-retest18`; `opencode.jsonc` yerel değişikliği commit'lenmemeli. |
| 11 Build + zip | Kullanıcı onayı bekliyor | Otomatik çalıştırılmaz; onay verilirse exit'e dahil edilir. |
| 12 Serbest oynanış / insan doğrulama | **BEKLEMEDE (kullanıcı)** | Makine kapıları PASS olsa bile exit için zorunlu son kapı; ajanlar gerçek fare/klavye/pencere odağı ve exe çalıştıramaz. Kontrol listesi: `docs/qa/PLAYTEST_CHECKLIST_r18.md`; bulgular: `docs/qa/PLAYTEST_NOTES_r18.md`. |

## 12. Serbest Oynanış / İnsan Doğrulama Kapısı (son kapı)

**İlke:** Otomatik testler, smoke koşusu, kare seti, lint ve HCI incelemesi **destekleyici katmandır**; asıl doğrulama gerçek bir oyuncu gibi **serbest (keşifsel) oynanıştır**. Programatik `Button.onClick` çağıran smoke sürücüsü görünür hedefi olmayan butonu, tıklanabilirliği bozulmuş modalı, kilitli kalan ekranı veya "hissi" bozuk bir akışı geçmiş sayabilir (r18 örnekleri: karakter ekranı dışarı kaymışken smoke PASS, gazetede CONTINUE ekran dışındayken smoke kapatmış saydı). Bu yüzden son söz insan oyuncunundur.

**Kim yürütür:** `AGENTS.md` gereği ajanlar **gerçek fare/klavye/pencere odağı kullanamaz ve exe çalıştıramaz**. Bu kapı kullanıcı veya yetkili bir insan oyuncu tarafından yürütülür; kullanıcı bu kısıtı açıkça kaldırmadıkça ajanlar adına "oynadım" diyemez. Ajanların görevi hazırlık (`docs/qa/PLAYTEST_CHECKLIST_r18.md`), bulguların kaydı ve exit tablosunda durumun `BEKLEMEDE (kullanıcı)` olarak izlenmesidir. Kullanıcı kısıtı açıkça kaldırırsa kapı ayrı yetkilendirilmiş bir oturumda, aynı kriter ve kayıt formatıyla koşulur.

**Kriterler:**
1. **Süre ve özgürlük:** En az ~20–30 dakika, yönlendirme olmadan, oyuncunun kendi seçtiği sırada serbest/keşifsel oynanış (checklist akışları yol haritasıdır; sıra ve ara keşifler serbesttir).
2. **Kritik akışların baştan sona tamamlanması:** İlk açılış/menü → karakter oluşturma → sokak oyunları → ilk sokak raporu → ilk mekân/PLAN/gece → rapor/karar → şehir haritası → kayıt/yükleme/ayarlar → gazete/ara sahne. Her akış baştan sona, gerçek fare/klavye girdisiyle bitirilebilmelidir.
3. **Ölü son / bloklayıcı yok:** İlerlemeyi durduran çıkışsız ekran/modal (örn. kapatılamayan gazete), crash/hang, kayıt kaybı veya yanlış ekonomi/veri gösteren S1 bulgu yok.
4. **`[Canlı]` HCI maddelerinin doğrulanması:** `docs/qa/HCI_REVIEW_r18.md` ve değerlendirici raporlarındaki `[Canlı]` / `[Canlı/retest gerekli]` etiketli maddeler ve canlı doğrulama listeleri (L-xx) checklist'teki `[Canlı]` tablosuyla tek tek denenir; sonuç (doğrulandı / sorun var / denenemedi + neden) yazılır.
5. **Bulgu kaydı:** Her bulgu `docs/qa/PLAYTEST_NOTES_r18.md` (veya kullanıcı notu) dosyasına şu alanlarla yazılır: ekran adı, ne yaptığın, ne beklediğin, ne olduğu, şiddet (S1–S3), kare/log yolu (varsa). Bulgular ajanlara fix için bu dosya üzerinden aktarılır.
6. **Karar:** Aşağıdaki PASS / KOŞULLU / FAIL ölçütünden biri gerekçesiyle verilir.

**PASS / KOŞULLU / FAIL ölçütü:**

| Karar | Ölçüt | Exit'e etkisi |
|---|---|---|
| **PASS** | ≥20–30 dk serbest oynanış yapıldı; kritik akışların tamamı baştan sona tamamlandı; S1/bloklayıcı/ölü son yok; `[Canlı]` maddeleri denendi ve yalnız kozmetik/S3 notlar kaldı; bulgular kaydedildi. | 12. madde `Pass`; makine kapıları da Pass ise tur exit edebilir. |
| **KOŞULLU** | Akışlar tamamlandı, S1 yok; ancak en az bir S2 veya doğrulanamayan `[Canlı]` maddesi var. Kalan her madde için gerekçeli kabul/erteleme ya da küçük fix + kısa tekrar oynanış kaydı gerekir. | 12. madde `KOŞULLU`; koşullar yazılı kapanmadan/ kullanıcı kalan maddeleri açıkça kabul etmeden exit sayılmaz. |
| **FAIL** | Herhangi bir S1 / bloklayıcı bulgu (çıkışsız modal, ilerlemeyi durduran dead-end, crash/hang, kayıt kaybı), kritik akışlardan birinin baştan sona tamamlanamaması veya 20–30 dk'lık oturumun yapılmaması. | 12. madde `Fail`; tur kapanmaz; fix ajanı düzeltir, ardından insan kapısı yeniden yürütülür. |

**İzleme:** Makine kapıları (1–11) PASS olsa bile bu kapı PASS olmadan QA turu exit sayılmaz. `QA_EXIT_CHECK_rN.md`, ana rapor ve ekrandaki durum satırında bu madde, insan oturumu tamamlanana kadar **`BEKLEMEDE (kullanıcı)`** olarak yazılır; oturum sonunda `PASS` / `KOŞULLU` / `FAIL` + `PLAYTEST_NOTES_r18.md` bağlantısıyla güncellenir.

**İlgili dosyalar:** `docs/qa/PLAYTEST_CHECKLIST_r18.md` (kullanıcının uygulayacağı kontrol listesi), `docs/qa/PLAYTEST_NOTES_r18.md` (bulgu kaydı; oturumda oluşturulur), `docs/qa/HCI_REVIEW_r18.md` (`[Canlı]` maddeleri), `AGENTS.md` (girdi/odağa dair kural).

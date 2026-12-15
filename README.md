# House Edge

Sokak kumarbazından yeraltı patronuna: 60 gece boyunca kendi kumarhanesini kuran 2.5D izometrik kumarhane tycoon oyunu.

`Unity 6000.7.0f1` · `URP 2D` · `Windows (PC)` · `Sürüm 0.1.131` · `C#`

## Proje Özeti

House Edge, 1980'lerin sonunda kurgusal bir liman şehri olan **Harbor City**'de geçen 2.5D izometrik bir kumarhane yönetim/tycoon oyunudur. Oyuncu sokak oyunlarıyla başlar, biriken parayla şehir haritasından bir mekân açar, mekânı temizleyip inşa eder; masa, makine ve personelle donatarak üç basamak boyunca büyütür. Görsel dil; düz renkli çok odalı kesit mekânlar, chibi karakterler, ortografik kamera ve krem/lacivert-altın arayüzdür.

- **Hedef platform:** PC / Windows (64-bit, fare ağırlıklı yönetim; mini oyun ve sokak hilelerindeki zamanlama/refleks anları yalnızca klavyeyle).
- **Oturum:** 60 gece (gece başına 2–3 dakika), ardından sınırsız devam.
- **Dil:** Oyun içi metinler İngilizcedir (bkz. `docs/DECISIONS.md` D-18); kaynak kodu, dokümanlar ve commit mesajları Türkçedir.

> **Kurgu ve sorumluluk notu:** House Edge tamamen kurgusal bir oyundur; gerçek parayla kumar, satın alma, mikro ödeme veya loot box içermez ve gerçek kumarı teşvik etmez. Oyunun odak noktası, "ev" tarafını işletmenin ve ev avantajının nereden geldiğini deneyimlemenin anlatımıdır.

## Öne Çıkan Özellikler

- **Sokak oyunları ve hile mekaniği:** Hi-Lo, Barbut (street craps), Üç Kâğıt (shell game) ve Yüksek Kart (high card); klavye zamanlama/refleks tabanlı hile girişimleri, yakalanma riski ve Kara Necmi'nin borç/öğretici rolü.
- **Mekân yönetimi:** Çok odalı karolardan kesit mekân, inşa modu (hayalet önizleme, döndürme, kalite seçimi), 36 eşyalık katalog ve 3 basamak (Liman, Çarşı, Sahil) ile 4 dekor teması (Kahvehane, Neon Kulüp, Retro Las Vegas, Saray Lüksü).
- **Mini oyunlar:** Mekânda oynanabilir Hi-Lo, rulet, slot ve blackjack masaları/makineleri; her oyunun kuralları, olasılıkları ve ev avantajı ayrı tanımlanır.
- **Ekonomi ve gece döngüsü:** Beş ana kaynak (Nakit, İtibar, Isı, Memnuniyet, Müşteri Güveni), gerçek zamanlı gece akışı (duraklat / 1x / 2x / 3x), 13 anlık olay, 34 karar olayı, gider kalemleri ayrıştırılmış gece raporu, borç/haciz ve rüşvet mekanikleri.
- **İlerleme:** İzometrik şehir haritası, basamaklı mekân satın alma/taşınma, üç rakip mekân, her 7 gecede güncellenen şehir sıralaması, kilometre taşları ve unvanlar.
- **Anlatı:** Gazete başlıkları, telefon görüşmeleri, ara sahneler ve Kara Necmi ipuçları; hikâye olaylar ve kısa sahneler üzerinden ilerler.
- **Kayıt sistemi:** Her gece sonunda otomatik kayıt ve 3 manuel kayıt yuvası; kayıtlar kararlı içerik kimliklerini saklar.
- **Karakter ve personel:** Kıyafet mağazası (gardırop) ile görünüm ve prestij; personel adayları, işe alım ve masa/oda atamaları.
- **Arayüz:** Krem/lacivert-altın tema, 1920×1080 referans çözünürlük ve 1280×720 desteği, tam ekran/çözünürlük/ses düzeyi ayarları, okunabilirlik ve kontrast kontrolleri, ses efektleri ve ambiyans.

## Oynanış Döngüsü

1. **Sokak:** Bir oyun noktası seçilir, bahis konur ve el oynanır; hile girişimi yapılabilir ancak yakalanma riski vardır. Her gece en fazla 12 el oynanabilir.
2. **$500 hedefi:** Kasa $500'e ulaştığında şehir haritası açılır; harita üzerinden ilk mekân ($1.500) satın alınır.
3. **Plan ve inşa:** Mekân temizlenir, odalar yenilenir; eşya kataloğundan masa, makine ve dekor yerleştirilir, personel işe alınıp atanır.
4. **Gece:** Mekân açılır; akış duraklatılabilir veya hızlandırılır, anlık olaylara müdahale edilir ve karar kartları yanıtlanır.
5. **Rapor ve yükseltme:** Gece raporu gelirleri, giderleri ve kaynak değişimlerini gösterir; otomatik kayıt alınır. Sonraki gece için yatırım yapılır, üst basamağa taşınılır veya yeni hedefe ilerlenir.

## Teknoloji Yığını

| Bileşen | Seçim | Not |
| --- | --- | --- |
| Oyun motoru | Unity 6000.7.0f1 | `ProjectSettings/ProjectVersion.txt` içinde sabitlidir. |
| Render hattı | URP 2D (`com.unity.render-pipelines.universal` 17.7.0) | 2D Renderer, ortografik kamera. |
| Girdi | Input System (`com.unity.inputsystem` 6.7.0) | Fare + klavye; Space duraklatır, 1/2/3 hız seçer. |
| Arayüz | uGUI (`com.unity.ugui` 2.7.0) + TextMeshPro | 1920×1080 referans, 1280×720 uyumlu. |
| Dil | C# | Saf simülasyon ve mini oyun mantığı Unity görünümlerinden ayrıdır. |
| Testler | Unity Test Framework (`com.unity.test-framework` 1.9.0) | EditMode; Monte Carlo testleri ayrı kategori. |
| Yardımcı araçlar | Python 3.11 + Pillow + numpy | Denge simülasyonları, görsel teslim işleme, QA lint, placeholder üretimi. |
| Sürüm kontrolü | Git (düz blob'lar) | Git LFS kullanılmaz; tüm dosyalar normal Git ile gelir. |

## Depo Yapısı

```text
.
├── Assets/_Project/
│   ├── Scripts/                 # Runtime katmanları (Core, Simulation, Data, MiniGames, Managers, UI, Debug) ve Editor araçları
│   ├── Scripts/Editor/          # İçerik üretme, sahne kurma, doğrulama ve build menüleri
│   ├── Tests/EditMode/          # NUnit EditMode testleri ve sahte içerik kataloğu
│   ├── Art/                     # Kart, font, ikon, UI ve üretilmiş görseller
│   ├── Audio/                   # Ses efektleri ve ambiyans dosyaları
│   ├── Scenes/                  # MainMenu, Street, CityMap, Venue, CareerSummary sahneleri
│   ├── Prefabs/                 # Sahne ve panel prefab'ları
│   ├── ScriptableObjects/       # Eşya, oyun, olay, mekân, tema, personel ve denge varlıkları
│   ├── Resources/               # Çalışma zamanında yüklenen içerikler (ör. Credits)
│   └── Settings/                # URP ve proje ayar varlıkları
├── content/                     # Olay, anlatı ve öğretici JSON verileri
├── docs/                        # Tasarım, karar, mimari, denge, sanat ve devir dokümanları
├── docs/qa/                     # QA tur raporları, görsel kapı, lint ve punch list kayıtları
├── tools/balance/               # Ekonomi ve mini oyun Monte Carlo simülasyonları (Python)
├── tools/art/                   # Görsel teslim işleme ve iskambil kartı üretimi
├── tools/qa/                    # Ekran görüntüsü lint aracı ve testleri
├── tools/blender/               # İzometrik render kılavuz/pipeline betikleri ve belgeleri
├── tools/build/                 # Windows batchmode build sarmalayıcısı
├── tools/placeholders/          # Eksik görseller için placeholder üretici
├── references/                  # 21 stil referans görseli; out/ gitignore'lıdır
├── art_inbox/                   # Görsel teslim kutusu (gitignore'lı)
├── CREDITS.md                   # Üçüncü taraf varlık ve lisans kayıtları
├── AGENTS.md                    # Ajan çalışma kuralları
└── README.md
```

## Kurulum ve Çalıştırma

### Gereksinimler

- Unity Hub ve **Unity 6000.7.0f1** (proje bu sürüme sabitlidir; yükseltilmemelidir).
- Windows 10 veya Windows 11 (64-bit).
- Git (Git LFS gerekmez).
- İsteğe bağlı: Python 3.11 + Pillow + numpy (`tools/balance`, `tools/art`, `tools/qa` araçları için).

### Klonlama ve ilk açılış

```bash
git clone https://github.com/tunadeniz1304/216oyun.git house-edge
cd house-edge
```

Unity Hub'da **Add → Add project from disk** ile klonlanan klasör seçilir ve proje 6000.7.0f1 ile açılır. İlk açılışta `Library/` yeniden oluşturulur ve paketler `Packages/manifest.json` üzerinden çözülür; süre donanıma göre değişir ve birkaç dakika sürebilir. `Library/` ve `Temp/` gitignore kapsamındadır.

### İlk kurulum menüleri

Editör derlemesi tamamlandıktan sonra içerik varlıkları sırayla üretilir:

1. `House Edge/Content/Generate All` — içerik ScriptableObject'lerini ve olay verilerini üretir.
2. `House Edge/Build/Rebuild All Scenes` — prefab'ları ve sahneleri yeniden oluşturur.

İlgili diğer menüler: `House Edge/Content/Configure Import Settings`, `House Edge/Content/Create Font Assets`, `House Edge/Content/Import Events`, `House Edge/Content/Reimport Item Sprites`, `House Edge/Validate Content Catalog`, `House Edge/UI/Reimport UI Sprites`.

### Çalıştırma ve build

- **Editörde oynama:** `Assets/_Project/Scenes/MainMenu.unity` sahnesi açılır ve oynatılır. Ayrıntılı oynama ve kayıt senaryoları `docs/qa/OYNA_VE_TEST_ET.md` dosyasındadır (dosya öncelikle macOS notları içerir; Windows'ta Unity menüleri aynıdır).
- **Windows build (Editör açıkken):** `House Edge/Build/Windows (Release)` veya `House Edge/Build/Windows (Development)`. Çıktı `Builds/Windows/Release/HouseEdge.exe` (Release) altında, özet `build_report.txt` içinde; Release build ayrıca `Builds/Windows/HouseEdge_v<version>_win64.zip` olarak paketlenir.
- **Headless build:** Editör kapalıyken repo kökünden `.\tools\build\build_windows.ps1` (geliştirme için `-Configuration Development`). Açık editör varken batchmode build kilit dosyası nedeniyle durdurulur.

## Test ve Kalite

### EditMode testleri

Testler `Assets/_Project/Tests/EditMode/` altında 113 dosyada toplanmıştır ve `[Test]`/`[TestCase]` öznitelikleriyle 1273 test vakası tanımlar. Çalıştırma: **Window → General → Test Runner → EditMode → Run All**. Monte Carlo testleri `MonteCarlo` kategorisinde ayrı tutulur.

Bu depodaki son koşumda (QA r17, `main` @ `e02e196`) EditMode testlerinin **1221/1221**'i geçmiştir (120 sınıf; Monte Carlo hariç koşum). Unity'ye özgü veya ortam kaynaklı birkaç düzine ECall/serialization testi headless ortamda koşmaz; bu testler Unity Editor'de doğrulanır.

### QA duman sürücüsü ve ekran görüntüsü lint'i

- **Duman sürücüsü:** `House Edge/Debug/Auto Play Smoke (QA8 Diag)` menüsü `MainMenu` sahnesini açar, Play moduna girer ve `AutoPlaySmokeDriver` ile akışı (karakter oluşturma, sokak, mekân, mini oyunlar, karar/rapor, kayıt) uçtan uca dolaşıp ekran görüntülerini toplar. Sürücü `#if UNITY_EDITOR` ile korunur ve oyuncu build'ine dahil olmaz. Son turda (r17) 73 kare üretilmiştir.
- **Lint:** Ekran görüntüsü hijyeni ve tekrar/parlaktık kontrolleri için:

```bash
python -I tools/qa/screenshot_lint.py <kare_klasoru> --out <rapor.md> --profile qa
```

- **Raporlar:** Turlar `docs/qa/SMOKE_BUGS_wave1_r1.md` … `SMOKE_BUGS_wave1_r17.md`, `docs/qa/SCREENSHOT_LINT_r*.md`, `docs/qa/VISUAL_GATE*.md` ve `docs/qa/VISUAL_PUNCHLIST*.md` dosyalarında tutulur. Görsel kabul kriterleri `docs/qa/VISUAL_GATE.md` (v2) içindedir.

### Test harness notu

Unity açmadan saf C# katmanları üzerinde çalışmak için `netstandard2.1` + `net8` NUnit harness'ı kullanılır; gerekli paket DLL'leri `Library\ScriptAssemblies` klasöründen salt okunur alınır. Unity Editor'e bağlı testler ve sahne doğrulamaları yalnızca Unity içinde koşulmalıdır.

## Araçlar

- **Ekonomi simülasyonları (`tools/balance/`):** `docs/BALANCE.md` değerlerini doğrulayan deterministik Python betikleri.

```bash
python tools/balance/minigames_mc.py      # mini oyun RTP Monte Carlo (~60 sn)
python tools/balance/minigames_mc.py --quick
python tools/balance/night_sim.py         # 60 gecelik tempo simülasyonu
python tools/balance/street_sim.py        # sokak ekonomisi profilleri
python tools/balance/example_night.py     # örnek gece dökümü
```

- **Görsel teslim işleme (`tools/art/process_delivery.py`):** Ekip tarafından üretilen teslim ZIP'lerini güvenli biçimde açar; P1–P9 manifestlerine ve `prompts.txt` dosyalarına göre dosyaları eşler, arka planını temizler, placeholder ölçülerine hizalar ve QC kurallarını (boyut, alfa, katman hizası, 9-slice, karar kartı güvenli alanı vb.) uygular. Mevcut `.meta` dosyalarına dokunmaz.

```bash
python tools/art/process_delivery.py --zip <teslim.zip> --package P7
```

- **İskambil kartı üretimi (`tools/art/generate_card_faces.py`):** 52 kart yüzünü 256×360 RGBA olarak yeniden üretir, atlası günceller ve mevcut `.meta` sprite dikdörtgenlerini korur.

```bash
python tools/art/generate_card_faces.py           # üret ve meta güncelle
python tools/art/generate_card_faces.py --check   # yalnızca doğrula
```

- **QA lint (`tools/qa/screenshot_lint.py`):** Zorunlu kare listesi, boyut, siyah/düz/boş kare, placeholder, tekrar ve aşırı pozlama denetimi yapar; en az bir ERROR varsa çıkış kodu 1 döner. Kendi testleri `tools/qa/test_*.py` altındadır.
- **Diğer araçlar:** `tools/placeholders/make_placeholders.py` (ART_REQUESTS'tan placeholder PNG üretimi), `tools/blender/` (izometrik açı kılavuzları/pipeline; oyunda 3D render kullanılmaz, bkz. D-24/D-25).

## Dokümantasyon

| Belge | İçerik |
| --- | --- |
| [`docs/MASTER.md`](docs/MASTER.md) | Oyun konsepti, tasarım hedefleri, döngüler, ekonomi, katalog ve dalga kapsamı (v0.3). |
| [`docs/DECISIONS.md`](docs/DECISIONS.md) | D-01–D-28 tasarım kararları; çelişkide MASTER'dan üstündür. |
| [`docs/ARCHITECTURE.md`](docs/ARCHITECTURE.md) | Katmanlar, namespace'ler, `GameState` şeması, sözleşme ve test stratejisi. |
| [`docs/BALANCE.md`](docs/BALANCE.md) | Sayısal denge değerlerinin tek kaynağı; kira, maaş, olasılıklar, katsayılar. |
| [`docs/ART_REQUESTS.md`](docs/ART_REQUESTS.md) | Görsel ihtiyaç listesi, stil bloğu ve P1–P9 üretim paketleri. |
| [`docs/HANDOFF.md`](docs/HANDOFF.md) | Oturum devir notu ve çalışma yöntemi özeti (tarihsel kayıt). |
| [`docs/ASSET_SOURCES.md`](docs/ASSET_SOURCES.md) | Ücretsiz varlık kaynakları araştırması ve lisans politikası. |
| [`docs/BACKLOG.md`](docs/BACKLOG.md) | Kapsam dışı/ertelenen işler (ör. dinamik müzik, ek sahneler). |
| [`AGENTS.md`](AGENTS.md) | Ajan çalışma talimatları ve değişmeyen proje kuralları. |
| [`CREDITS.md`](CREDITS.md) | Kullanılan üçüncü taraf varlıkların lisans ve atıf kayıtları. |
| [`content/events/README.md`](content/events/README.md) | Olay JSON şeması ve varsayımları. |
| [`docs/qa/SMOKE_BUGS_wave1_r17.md`](docs/qa/SMOKE_BUGS_wave1_r17.md) | En güncel QA turu (r17): duman testi, görsel kapı, açık bug'lar, build. |
| [`docs/qa/SCREENSHOT_LINT_r17.md`](docs/qa/SCREENSHOT_LINT_r17.md) | r17 ekran görüntüsü lint sonuçları ve gerekçeleri. |
| [`docs/qa/VISUAL_GATE.md`](docs/qa/VISUAL_GATE.md) | Görsel kabul kapısı kuralları (v2). |
| [`docs/qa/VISUAL_PUNCHLIST_r10.md`](docs/qa/VISUAL_PUNCHLIST_r10.md) | Görsel punch list kaydı (VP10). |
| [`docs/qa/OYNA_VE_TEST_ET.md`](docs/qa/OYNA_VE_TEST_ET.md) | Elle oynama, kayıt ve otomatik kontrol adımları. |
| [`docs/qa/HEURISTIC_REVIEW_wave1.md`](docs/qa/HEURISTIC_REVIEW_wave1.md) | Dalga 1 oynanış heuristik değerlendirmesi. |

## Yol Haritası ve Bilinen Durum

- **Dalga 1–3 tamamlandı:** Sokak ve mekân döngüsü, ekonomi, mini oyunlar, ilerleme/rakipler, kayıt yuvaları, anlatı panelleri, gardırop ve personel sistemleri `main` üzerindedir.
- **Sanat teslimleri:** P7–P9 görsel paketleri ekip üretim sürecindedir; paketler ve ara çıktılar repoda tutulmaz (`references/out/` ve `art_inbox/` gitignore'lıdır). Mevcut placeholder'lar aynı dosya adlarıyla değiştirilir.
- **Bilinen açıklar:** Son QA turu r17'de 73 karenin 71'i görsel kapıyı geçmiştir; kalan maddeler (ör. sokak raporu aritmetiği BUG-R17-01, pause-load kanıt eksikliği 23c ve minör görsel notlar) [`docs/qa/SMOKE_BUGS_wave1_r17.md`](docs/qa/SMOKE_BUGS_wave1_r17.md) raporunda listelenmiştir.
- **Kapsam dışı/backlog:** Dinamik müzik ve ertelenen diğer maddeler [`docs/BACKLOG.md`](docs/BACKLOG.md) dosyasındadır; taahhüt değildir.

## Katkı ve Çalışma Düzeni

- **Akış:** Konu dalı → pull request → inceleme → `squash merge` (`main`'e doğrudan commit atılmaz). Dal adları konuya göre `feature/<konu>`, `docs/<konu>`, `fix/<konu>`, `qa/<konu>`, `tools/<konu>` biçimindedir.
- **Çalışma kuralları:** Ajan ve katkı ölçütleri [`AGENTS.md`](AGENTS.md) dosyasındadır; her katkı sahibi işe başlamadan önce bu dosyayı okur.
- **Dil ve atıf politikası:** Commit, PR ve merge metinleri Türkçedir; yeni commit ve PR metinlerinde "Co-Authored-By", "Generated with" veya herhangi bir Claude/AI/model atfı bulunmaz.
- **Commit dışı bırakılanlar:** `AGENTS.md` gereği `opencode.jsonc`, build çıktıları ve görsel/dağıtım paketleri commit edilmez. `Builds/`, `art_inbox/`, `references/out/`, `Library/` ve `Temp/` `.gitignore` kapsamındadır.
- **Dokümantasyon:** Davranış, denge veya içerik değişikliklerinde ilgili `docs/` belgesi (gerekiyorsa `BALANCE.md`, `DECISIONS.md`, `ARCHITECTURE.md` veya `docs/qa/` raporu) aynı PR içinde güncellenir.

## Lisans ve Yasal Not

Bu depoda açık kaynak lisans dosyası bulunmamaktadır; tüm hakları saklıdır. Üçüncü taraf varlıklar kendi lisanslarına tabidir ve kullanılanlar [`CREDITS.md`](CREDITS.md) dosyasında kayıt altına alınır (CC0, CC BY, SIL OFL vb.).

House Edge kurgusal bir oyundur; gerçek para, bahis veya kumar hizmeti sunmaz, gerçek kumarı teşvik etmez. Oyundaki mekânlar, karakterler ve olaylar tamamen hayal ürünüdür.

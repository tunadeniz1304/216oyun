<a id="readme-top"></a>

<!-- BANNER -->
<div align="center">
  <a href="https://github.com/tunadeniz1304/216oyun">
    <img src="docs/media/banner.jpg" alt="House Edge — sokak kumarbazından yeraltı patronuna" width="100%">
  </a>

  <h1 align="center">House Edge</h1>

  <p align="center">
    Sokak kumarbazından yeraltı patronuna: 60 gece boyunca kendi kumarhanesini kuran 2.5D izometrik kumarhane tycoon oyunu.
    <br />
    <a href="docs/MASTER.md"><strong>Tasarım dokümanlarını incele »</strong></a>
    <br />
    <br />
    <a href="https://github.com/tunadeniz1304/216oyun/issues">Hata Bildir</a>
    &middot;
    <a href="https://github.com/tunadeniz1304/216oyun/issues">Özellik İste</a>
  </p>
</div>

<p align="center">
  <img src="https://img.shields.io/badge/Unity-6000.7-000000?style=for-the-badge&logo=unity&logoColor=white" alt="Unity 6000.7"> <img src="https://img.shields.io/badge/Windows-PC-0078D6?style=for-the-badge&logo=windows&logoColor=white" alt="Windows PC"> <img src="https://img.shields.io/badge/s%C3%BCr%C3%BCm-0.1.131-C9A227?style=for-the-badge" alt="Sürüm 0.1.131"> <img src="https://img.shields.io/badge/durum-Active%20Development-2EA043?style=for-the-badge" alt="Durum: Active Development"> <img src="https://img.shields.io/badge/lisans-All%20rights%20reserved-8B0000?style=for-the-badge" alt="Lisans: All rights reserved">
</p>

<!-- TABLE OF CONTENTS -->
<details>
  <summary>İçindekiler</summary>
  <ol>
    <li><a href="#proje-hakkinda">Proje Hakkında</a>
      <ul>
        <li><a href="#ekran-goruntuleri">Ekran Görüntüleri</a></li>
        <li><a href="#one-cikan-ozellikler">Öne Çıkan Özellikler</a></li>
      </ul>
    </li>
    <li><a href="#teknoloji-yigini">Teknoloji Yığını</a></li>
    <li><a href="#baslarken">Başlarken</a>
      <ul>
        <li><a href="#gereksinimler">Gereksinimler</a></li>
        <li><a href="#kurulum">Kurulum</a></li>
      </ul>
    </li>
    <li><a href="#kullanim">Kullanım</a>
      <ul>
        <li><a href="#oynanis-dongusu">Oynanış Döngüsü</a></li>
        <li><a href="#test-ve-kalite">Test ve Kalite</a></li>
        <li><a href="#araclar">Araçlar</a></li>
        <li><a href="#dokumantasyon">Dokümantasyon</a></li>
        <li><a href="#depo-yapisi">Depo Yapısı</a></li>
      </ul>
    </li>
    <li><a href="#yol-haritasi">Yol Haritası</a></li>
    <li><a href="#katki">Katkı</a></li>
    <li><a href="#lisans">Lisans</a></li>
    <li><a href="#iletisim">İletişim</a></li>
    <li><a href="#tesekkurler">Teşekkürler</a></li>
  </ol>
</details>

<!-- ABOUT THE PROJECT -->
<a id="proje-hakkinda"></a>
## Proje Hakkında

House Edge, 1980'lerin sonunda kurgusal bir liman şehri olan **Harbor City**'de geçen 2.5D izometrik bir kumarhane yönetim/tycoon oyunudur. Oyuncu sokak oyunlarıyla başlar, biriken parayla şehir haritasından bir mekân açar, mekânı temizleyip inşa eder; masa, makine ve personelle donatarak üç basamak boyunca büyütür. Görsel dil; düz renkli çok odalı kesit mekânlar, chibi karakterler, ortografik kamera ve krem/lacivert-altın arayüzdür.

- **Hedef platform:** PC / Windows (64-bit, fare ağırlıklı yönetim; mini oyun ve sokak hilelerindeki zamanlama/refleks anları yalnızca klavyeyle).
- **Oturum:** 60 gece (gece başına 2–3 dakika), ardından sınırsız devam.
- **Dil:** Oyun içi metinler İngilizcedir (bkz. `docs/DECISIONS.md` D-18); kaynak kodu, dokümanlar ve commit mesajları Türkçedir.

> **Kurgu ve sorumluluk notu:** House Edge tamamen kurgusal bir oyundur; gerçek parayla kumar, satın alma, mikro ödeme veya loot box içermez ve gerçek kumarı teşvik etmez. Oyunun odak noktası, "ev" tarafını işletmenin ve ev avantajının nereden geldiğini deneyimlemenin anlatımıdır.

<p align="right">(<a href="#readme-top">başa dön</a>)</p>

<!-- SCREENSHOTS -->
<a id="ekran-goruntuleri"></a>
### Ekran Görüntüleri

Aşağıdaki kareler QA r17 duman turunda (sürüm 0.1.131, `main`) 1920×1080 çözünürlükte alınmıştır.

<table>
  <tr>
    <td width="50%" valign="top"><img src="docs/media/screenshots/01_ana_menu.jpg" alt="House Edge ana menü" width="100%"><br><strong>Ana Menü</strong> — Sokak sahnesi, ana butonlar ve sürüm bilgisi.</td>
    <td width="50%" valign="top"><img src="docs/media/screenshots/02_sokak.jpg" alt="Harbor City sokak sahnesi" width="100%"><br><strong>Sokak</strong> — Oyun noktaları, hedefler ve Kara Necmi'nin ipuçları.</td>
  </tr>
  <tr>
    <td width="50%" valign="top"><img src="docs/media/screenshots/03_uc_kagit.jpg" alt="Üç Kâğıt sokak oyunu" width="100%"><br><strong>Üç Kâğıt</strong> — Bardak seçimi ve hile çubuğu.</td>
    <td width="50%" valign="top"><img src="docs/media/screenshots/04_barbut.jpg" alt="Barbut sokak masa oyunu" width="100%"><br><strong>Barbut</strong> — Street craps masası, zar sonucu ve bahis paneli.</td>
  </tr>
  <tr>
    <td width="50%" valign="top"><img src="docs/media/screenshots/05_plan_paneli.jpg" alt="Mekân plan paneli" width="100%"><br><strong>Plan Paneli</strong> — Pastel kartlar ve hap sekmelerle eşya yerleştirme.</td>
    <td width="50%" valign="top"><img src="docs/media/screenshots/06_mekan_gecesi.jpg" alt="Mekân gecesi" width="100%"><br><strong>Mekân Gecesi</strong> — Kesit mekân, masalar, görevler ve gece hızı kontrolleri.</td>
  </tr>
  <tr>
    <td width="50%" valign="top"><img src="docs/media/screenshots/07_slot_makinesi.jpg" alt="Lucky Slots mini oyunu" width="100%"><br><strong>Lucky Slots</strong> — Mini oyun penceresi: slot makinesi, ödeme tablosu ve bahis.</td>
    <td width="50%" valign="top"><img src="docs/media/screenshots/08_sehir_haritasi.jpg" alt="Harbor City şehir haritası" width="100%"><br><strong>Şehir Haritası</strong> — İzometrik Harbor City, mekânlar ve şehir sıralaması.</td>
  </tr>
  <tr>
    <td width="50%" valign="top"><img src="docs/media/screenshots/09_karar_karti.jpg" alt="Gece karar kartı" width="100%"><br><strong>Karar Kartı</strong> — Gece sırasında gelen karar olayı ve seçenekleri.</td>
    <td width="50%" valign="top"><img src="docs/media/screenshots/10_gazete.jpg" alt="The Daily Chronicle gazetesi" width="100%"><br><strong>Gazete</strong> — The Daily Chronicle'da mekânın açılış haberi.</td>
  </tr>
  <tr>
    <td width="50%" valign="top"><img src="docs/media/screenshots/11_ara_sahne.jpg" alt="Açılış gecesi ara sahnesi" width="100%"><br><strong>Ara Sahne</strong> — Açılış gecesi anlatısı ve kesit mekân.</td>
    <td width="50%" valign="top"><img src="docs/media/screenshots/12_gece_raporu.jpg" alt="Gece sonu raporu" width="100%"><br><strong>Gece Raporu</strong> — Gelirler, giderler ve kaynak değişimleri.</td>
  </tr>
</table>

<p align="right">(<a href="#readme-top">başa dön</a>)</p>

<!-- FEATURES -->
<a id="one-cikan-ozellikler"></a>
### Öne Çıkan Özellikler

- **Sokak oyunları ve hile mekaniği:** Hi-Lo, Barbut (street craps), Üç Kâğıt (shell game) ve Yüksek Kart (high card); klavye zamanlama/refleks tabanlı hile girişimleri, yakalanma riski ve Kara Necmi'nin borç/öğretici rolü.
- **Mekân yönetimi:** Çok odalı karolardan kesit mekân, inşa modu (hayalet önizleme, döndürme, kalite seçimi), 36 eşyalık katalog ve 3 basamak (Liman, Çarşı, Sahil) ile 4 dekor teması (Kahvehane, Neon Kulüp, Retro Las Vegas, Saray Lüksü).
- **Mini oyunlar:** Mekânda oynanabilir Hi-Lo, rulet, slot ve blackjack masaları/makineleri; her oyunun kuralları, olasılıkları ve ev avantajı ayrı tanımlanır.
- **Ekonomi ve gece döngüsü:** Beş ana kaynak (Nakit, İtibar, Isı, Memnuniyet, Müşteri Güveni), gerçek zamanlı gece akışı (duraklat / 1x / 2x / 3x), 13 anlık olay, 34 karar olayı, gider kalemleri ayrıştırılmış gece raporu, borç/haciz ve rüşvet mekanikleri.
- **İlerleme:** İzometrik şehir haritası, basamaklı mekân satın alma/taşınma, üç rakip mekân, her 7 gecede güncellenen şehir sıralaması, kilometre taşları ve unvanlar.
- **Anlatı:** Gazete başlıkları, telefon görüşmeleri, ara sahneler ve Kara Necmi ipuçları; hikâye olaylar ve kısa sahneler üzerinden ilerler.
- **Kayıt sistemi:** Her gece sonunda otomatik kayıt ve 3 manuel kayıt yuvası; kayıtlar kararlı içerik kimliklerini saklar.
- **Karakter ve personel:** Kıyafet mağazası (gardırop) ile görünüm ve prestij; personel adayları, işe alım ve masa/oda atamaları.
- **Arayüz:** Krem/lacivert-altın tema, 1920×1080 referans çözünürlük ve 1280×720 desteği, tam ekran/çözünürlük/ses düzeyi ayarları, okunabilirlik ve kontrast kontrolleri, ses efektleri ve ambiyans.

<p align="right">(<a href="#readme-top">başa dön</a>)</p>

<!-- BUILT WITH -->
<a id="teknoloji-yigini"></a>
## Teknoloji Yığını

<p>
  <img src="https://img.shields.io/badge/Unity-6000.7.0f1-000000?style=flat-square&logo=unity&logoColor=white" alt="Unity 6000.7.0f1"> <img src="https://img.shields.io/badge/URP-2D%2017.7.0-4B8BBE?style=flat-square" alt="URP 2D 17.7.0"> <img src="https://img.shields.io/badge/C%23-239120?style=flat-square&logo=csharp&logoColor=white" alt="C#"> <img src="https://img.shields.io/badge/Python-3.11%2B%20%C2%B7%20Pillow%20%C2%B7%20numpy-3776AB?style=flat-square&logo=python&logoColor=white" alt="Python 3.11+ Pillow numpy">
</p>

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

<p align="right">(<a href="#readme-top">başa dön</a>)</p>

<!-- GETTING STARTED -->
<a id="baslarken"></a>
## Başlarken

<a id="gereksinimler"></a>
### Gereksinimler

- Unity Hub ve **Unity 6000.7.0f1** (proje bu sürüme sabitlidir; yükseltilmemelidir).
- Windows 10 veya Windows 11 (64-bit).
- Git (Git LFS gerekmez).
- İsteğe bağlı: Python 3.11 + Pillow + numpy (`tools/balance`, `tools/art`, `tools/qa` araçları için).

<a id="kurulum"></a>
### Kurulum

#### Klonlama ve ilk açılış

```bash
git clone https://github.com/tunadeniz1304/216oyun.git house-edge
cd house-edge
```

Unity Hub'da **Add → Add project from disk** ile klonlanan klasör seçilir ve proje 6000.7.0f1 ile açılır. İlk açılışta `Library/` yeniden oluşturulur ve paketler `Packages/manifest.json` üzerinden çözülür; süre donanıma göre değişir ve birkaç dakika sürebilir. `Library/` ve `Temp/` gitignore kapsamındadır.

#### İlk kurulum menüleri

Editör derlemesi tamamlandıktan sonra içerik varlıkları sırayla üretilir:

1. `House Edge/Content/Generate All` — içerik ScriptableObject'lerini ve olay verilerini üretir.
2. `House Edge/Build/Rebuild All Scenes` — prefab'ları ve sahneleri yeniden oluşturur.

İlgili diğer menüler: `House Edge/Content/Configure Import Settings`, `House Edge/Content/Create Font Assets`, `House Edge/Content/Import Events`, `House Edge/Content/Reimport Item Sprites`, `House Edge/Validate Content Catalog`, `House Edge/UI/Reimport UI Sprites`.

#### Çalıştırma ve build

- **Editörde oynama:** `Assets/_Project/Scenes/MainMenu.unity` sahnesi açılır ve oynatılır. Ayrıntılı oynama ve kayıt senaryoları `docs/qa/OYNA_VE_TEST_ET.md` dosyasındadır (dosya öncelikle macOS notları içerir; Windows'ta Unity menüleri aynıdır).
- **Windows build (Editör açıkken):** `House Edge/Build/Windows (Release)` veya `House Edge/Build/Windows (Development)`. Çıktı `Builds/Windows/Release/HouseEdge.exe` (Release) altında, özet `build_report.txt` içinde; Release build ayrıca `Builds/Windows/HouseEdge_v<version>_win64.zip` olarak paketlenir.
- **Headless build:** Editör kapalıyken repo kökünden `.\tools\build\build_windows.ps1` (geliştirme için `-Configuration Development`). Açık editör varken batchmode build kilit dosyası nedeniyle durdurulur.

<p align="right">(<a href="#readme-top">başa dön</a>)</p>

<!-- USAGE -->
<a id="kullanim"></a>
## Kullanım

<a id="oynanis-dongusu"></a>
### Oynanış Döngüsü

1. **Sokak:** Bir oyun noktası seçilir, bahis konur ve el oynanır; hile girişimi yapılabilir ancak yakalanma riski vardır. Her gece en fazla 12 el oynanabilir.
2. **$500 hedefi:** Kasa $500'e ulaştığında şehir haritası açılır; harita üzerinden ilk mekân ($1.500) satın alınır.
3. **Plan ve inşa:** Mekân temizlenir, odalar yenilenir; eşya kataloğundan masa, makine ve dekor yerleştirilir, personel işe alınıp atanır.
4. **Gece:** Mekân açılır; akış duraklatılabilir veya hızlandırılır, anlık olaylara müdahale edilir ve karar kartları yanıtlanır.
5. **Rapor ve yükseltme:** Gece raporu gelirleri, giderleri ve kaynak değişimlerini gösterir; otomatik kayıt alınır. Sonraki gece için yatırım yapılır, üst basamağa taşınılır veya yeni hedefe ilerlenir.

<p align="right">(<a href="#readme-top">başa dön</a>)</p>

<a id="test-ve-kalite"></a>
### Test ve Kalite

#### EditMode testleri

Testler `Assets/_Project/Tests/EditMode/` altında 113 dosyada toplanmıştır ve `[Test]`/`[TestCase]` öznitelikleriyle 1273 test vakası tanımlar. Çalıştırma: **Window → General → Test Runner → EditMode → Run All**. Monte Carlo testleri `MonteCarlo` kategorisinde ayrı tutulur.

Bu depodaki son koşumda (QA r17, `main` @ `e02e196`) EditMode testlerinin **1221/1221**'i geçmiştir (120 sınıf; Monte Carlo hariç koşum). Unity'ye özgü veya ortam kaynaklı birkaç düzine ECall/serialization testi headless ortamda koşmaz; bu testler Unity Editor'de doğrulanır.

#### QA duman sürücüsü ve ekran görüntüsü lint'i

- **Duman sürücüsü:** `House Edge/Debug/Auto Play Smoke (QA8 Diag)` menüsü `MainMenu` sahnesini açar, Play moduna girer ve `AutoPlaySmokeDriver` ile akışı (karakter oluşturma, sokak, mekân, mini oyunlar, karar/rapor, kayıt) uçtan uca dolaşıp ekran görüntülerini toplar. Sürücü `#if UNITY_EDITOR` ile korunur ve oyuncu build'ine dahil olmaz. Son turda (r17) 73 kare üretilmiştir.
- **Lint:** Ekran görüntüsü hijyeni ve tekrar/parlaktık kontrolleri için:

```bash
python -I tools/qa/screenshot_lint.py <kare_klasoru> --out <rapor.md> --profile qa
```

- **Raporlar:** Turlar `docs/qa/SMOKE_BUGS_wave1_r1.md` … `SMOKE_BUGS_wave1_r17.md`, `docs/qa/SCREENSHOT_LINT_r*.md`, `docs/qa/VISUAL_GATE*.md` ve `docs/qa/VISUAL_PUNCHLIST*.md` dosyalarında tutulur. Görsel kabul kriterleri `docs/qa/VISUAL_GATE.md` (v2) içindedir.

#### Test harness notu

Unity açmadan saf C# katmanları üzerinde çalışmak için `netstandard2.1` + `net8` NUnit harness'ı kullanılır; gerekli paket DLL'leri `Library\ScriptAssemblies` klasöründen salt okunur alınır. Unity Editor'e bağlı testler ve sahne doğrulamaları yalnızca Unity içinde koşulmalıdır.

<p align="right">(<a href="#readme-top">başa dön</a>)</p>

<a id="araclar"></a>
### Araçlar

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

<p align="right">(<a href="#readme-top">başa dön</a>)</p>

<a id="dokumantasyon"></a>
### Dokümantasyon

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

<p align="right">(<a href="#readme-top">başa dön</a>)</p>

<a id="depo-yapisi"></a>
### Depo Yapısı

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
├── docs/media/                  # README banner'ı ve oyun ekran görüntüleri
├── docs/qa/                     # QA tur raporları, görsel kapı, lint ve punch list kayıtları
├── tools/balance/               # Ekonomi ve mini oyun Monte Carlo simülasyonları (Python)
├── tools/art/                   # Görsel teslim işleme ve iskambil kartı üretimi
├── tools/qa/                    # Ekran görüntüsü lint aracı ve testleri
├── tools/blender/               # İzometrik render kılavuz/pipeline betikleri ve belgeleri
├── tools/build/                 # Windows batchmode build sarmalayıcısı
├── tools/placeholders/          # Eksik görseller için placeholder üretici
├── references/                  # 21 stil referans görseli; out/ gitignore'lıdır
├── art_inbox/                   # Görsel teslim kutusu (gitignore'lı)
├── LICENSE                      # Tescilli lisans (tüm hakları saklıdır)
├── CREDITS.md                   # Üçüncü taraf varlık ve lisans kayıtları
├── AGENTS.md                    # Ajan çalışma kuralları
└── README.md
```

<p align="right">(<a href="#readme-top">başa dön</a>)</p>

<!-- ROADMAP -->
<a id="yol-haritasi"></a>
## Yol Haritası

- [x] **Dalga 1–3 tamamlandı:** Sokak ve mekân döngüsü, ekonomi, mini oyunlar, ilerleme/rakipler, kayıt yuvaları, anlatı panelleri, gardırop ve personel sistemleri `main` üzerindedir.
- [ ] **Sanat teslimleri:** P7–P9 görsel paketleri ekip üretim sürecindedir; paketler ve ara çıktılar repoda tutulmaz (`references/out/` ve `art_inbox/` gitignore'lıdır). Mevcut placeholder'lar aynı dosya adlarıyla değiştirilir.
- **Bilinen açıklar:** Son QA turu r17'de 73 karenin 71'i görsel kapıyı geçmiştir; kalan maddeler (ör. sokak raporu aritmetiği BUG-R17-01, pause-load kanıt eksikliği 23c ve minör görsel notlar) [`docs/qa/SMOKE_BUGS_wave1_r17.md`](docs/qa/SMOKE_BUGS_wave1_r17.md) raporunda listelenmiştir.
- **Kapsam dışı/backlog:** Dinamik müzik ve ertelenen diğer maddeler [`docs/BACKLOG.md`](docs/BACKLOG.md) dosyasındadır; taahhüt değildir.

Önerilen özellikler ve açık işler için [GitHub Issues](https://github.com/tunadeniz1304/216oyun/issues) sayfası kullanılabilir.

<p align="right">(<a href="#readme-top">başa dön</a>)</p>

<!-- CONTRIBUTING -->
<a id="katki"></a>
## Katkı

Katkılar projenin gelişimine değer katar. Öneri veya hata bildirimi için issue açabilir ya da aşağıdaki akışla pull request gönderebilirsiniz:

1. Depoyu fork'layın veya konu dalı açın (`docs/<konu>`, `feature/<konu>`, `fix/<konu>`, `qa/<konu>`, `tools/<konu>`).
2. Değişikliği ilgili `docs/` belgesi ve testlerle birlikte hazırlayın.
3. Commit mesajlarını Türkçe yazın; "Co-Authored-By", "Generated with" veya herhangi bir Claude/AI/model atfı eklemeyin.
4. Pull request açın; inceleme sonrası `squash merge` ile `main`'e alınır (`main`'e doğrudan commit atılmaz).

- **Akış:** Konu dalı → pull request → inceleme → `squash merge`.
- **Çalışma kuralları:** Ajan ve katkı ölçütleri [`AGENTS.md`](AGENTS.md) dosyasındadır; her katkı sahibi işe başlamadan önce bu dosyayı okur.
- **Dil ve atıf politikası:** Commit, PR ve merge metinleri Türkçedir; yeni commit ve PR metinlerinde "Co-Authored-By", "Generated with" veya herhangi bir Claude/AI/model atfı bulunmaz.
- **Commit dışı bırakılanlar:** `AGENTS.md` gereği `opencode.jsonc`, build çıktıları ve görsel/dağıtım paketleri commit edilmez. `Builds/`, `art_inbox/`, `references/out/`, `Library/` ve `Temp/` `.gitignore` kapsamındadır.
- **Dokümantasyon:** Davranış, denge veya içerik değişikliklerinde ilgili `docs/` belgesi (gerekiyorsa `BALANCE.md`, `DECISIONS.md`, `ARCHITECTURE.md` veya `docs/qa/` raporu) aynı PR içinde güncellenir.

<p align="right">(<a href="#readme-top">başa dön</a>)</p>

<!-- LICENSE -->
<a id="lisans"></a>
## Lisans

Bu depo tescilli lisansla korunmaktadır; **tüm hakları saklıdır**. Lisans koşullarının tamamı depo kökündeki [`LICENSE`](LICENSE) dosyasında yer alır. Üçüncü taraf varlıklar kendi lisanslarına tabidir ve kullanılanlar [`CREDITS.md`](CREDITS.md) dosyasında kayıt altına alınır (CC0, CC BY, SIL OFL vb.); bu lisans onların lisanslarının yerine geçmez.

House Edge kurgusal bir oyundur; gerçek para, bahis veya kumar hizmeti sunmaz, gerçek kumarı teşvik etmez. Oyundaki mekânlar, karakterler ve olaylar tamamen hayal ürünüdür.

<p align="right">(<a href="#readme-top">başa dön</a>)</p>

<!-- CONTACT -->
<a id="iletisim"></a>
## İletişim

- **Proje sahibi:** [@tunadeniz1304](https://github.com/tunadeniz1304)
- **Depo:** [github.com/tunadeniz1304/216oyun](https://github.com/tunadeniz1304/216oyun)
- **Sorunlar ve öneriler:** [GitHub Issues](https://github.com/tunadeniz1304/216oyun/issues)

<p align="right">(<a href="#readme-top">başa dön</a>)</p>

<!-- ACKNOWLEDGMENTS -->
<a id="tesekkurler"></a>
## Teşekkürler

- Üçüncü taraf varlık ve lisans kayıtları için [`CREDITS.md`](CREDITS.md) dosyasına göz atın.
- README yapısı [othneildrew/Best-README-Template](https://github.com/othneildrew/Best-README-Template) şablonu temel alınarak hazırlanmıştır.
- Projeye katkı sağlayan tüm ekip üyelerine ve Unity, URP, TextMeshPro ile Python/Pillow/numpy araçlarını geliştiren topluluklara teşekkürler.

<p align="right">(<a href="#readme-top">başa dön</a>)</p>

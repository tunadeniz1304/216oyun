# House Edge — Görsel İhtiyaç Listesi (Hazır Asset'ler + Yapay Zekâ İstekleri)

> Bu doküman iki katmanlıdır: önce her görsel ihtiyacına **hazır ücretsiz asset** aranır (Bölüm 1); uygun hazır asset bulunamayan ihtiyaçlar burada tanımlanan ortak stil bloğuyla **Nano Banana 3 ile üretilecek** şekilde listelenir (Bölüm 2). Oyun içi metinler İngilizcedir (D-18); bu dokümanın açıklamaları Türkçedir, üretim prompt'ları İngilizcedir. Çizim tekniği ve renk dili `docs/MASTER.md` ve `docs/DECISIONS.md`'deki gibidir; eşya sprite'ları (masa, makine, bar, mobilya) bu listenin konusu değildir, Blender'da sabit izometrik kamerayla render edilir (D-24).

## Nasıl kullanılır?

- Üretilen her görsel, repo kökündeki **`art_inbox/`** klasörüne **tam dosya adıyla** (aşağıdaki dosya adı birebir) konur; dosyalar sohbete de atılabilir, o durumda adlandırma bizde yapılır.
- Format **PNG**. Her istek **tek görsel = tek çağrı** ile üretilir; bir çağrının çıktısı başka bir isteğin yerine geçmez.
- Arka plan, aksi belirtilmedikçe **düz tek renk açık gri (#E6E6E6)** olmalıdır. Nano Banana şeffaflık verebiliyorsa şeffaf da kabul edilir; **yeşil chroma istenmez** (kıyafet/göz renkleriyle karışır). Arka plan temizleme, kırpma, hizalama, tint ve Unity import işleri bizdedir — bu yüzden gri üzerinde tam boy ve kırpıksız teslim yeterlidir.
- Görseller gelene kadar oyun, aynı dosya adlarıyla **placeholder** kullanır. Placeholder dosyalar bu listedeki adlarla Unity'ye girer; gerçek görsel gelince aynı adla değiştirilir.
- Stil sayfası (STY-001) onaylanmadan Batch 1'e başlanmaz. Her çağrıda önce stil sayfası, sonra Bölüm 0'daki seçili 3 referans görseli referans olarak eklenir; prompt metni (STYLE BLOCK + Subject) aynen yapıştırılır. Sıralı üretim gereken işlerde (katmanlar, aynı karakterin ikinci ifadeleri, aynı odanın ikinci hâli) bir önceki çıktı da ek referans olarak istenir — ilgili isteğin "Referanslar" satırında yazar.
- Animasyon karesi **istenmez**: karakterler şimdilik tek idle poz üretilir; yürüme/bob hareketi Unity tarafında basit tween ile yapılır.
- Görsellerde dinamik metin (olay başlığı, gazete yazısı, rakamlar, düğme yazıları) **olmaz**; oyundaki tüm dinamik metinler Unity'de TextMeshPro ile yazılır. İstisnalar yalnız LOG-001 (logo yazısı) ve hazır ikon/kartlardaki standart sembollerdir.
- Hazır asset'ler (Bölüm 1) bu görevde **indirilmez**, sadece listelenir; indirme ve entegrasyon ayrı görevdir. Lisanslar bu dokümanda yazıldığı gibi `CREDITS.md`'ye işlenir. Seçilen hazır asset'lerin hiçbirinde NC/ND/SA kısıtı yoktur (CC0, Apache-2.0, MIT, OFL).

## Bölüm 0 — Stili sabitleyen referanslar ve ortak kurallar

### Referans görsellerin özeti (`references/` — 21 görselin tamamı incelendi)

`references/` altındaki 21 görselin tamamına bakıldı. Ortak dil: koyu lacivert-gri boşluk üzerinde yüzen izometrik **kesit (cutaway)** mekânlar ve ada (diorama) sokak/harita sahneleri; düz renkler + tek gölge tonu; ince koyu kontur; ekranın yaklaşık 1/20'si boyunda, büyük yuvarlak kafalı, nokta gözlü **chibi** karakterler; sıcak ampul havuzları (1. basamak), mor neon (2. basamak), altın/kırmızı lüks (3. basamak) ve soğuk mavi-gri sokak paleti; krem renkli yuvarlak köşeli UI panelleri. Referanslardaki bazı içerik unsurları oyunun kararlarıyla çelişir ve **kopyalanmaz**: "LICENSED" rozetleri (mekân hep yasadışıdır), karakter yaratmadaki origin seçimi (kaldırıldı), büyük para rakamları. Bunlar referans olarak verilirken yalnız çizgi/oran/renk dili alınır, içerik alınmaz. Referans görseller oyun varlığı olarak kullanılmaz (D-24).

### Tüm çağrılarda verilecek seçili referanslar (sabit üçlü)

| Kod | Dosya | Neden |
|---|---|---|
| REF-A | `WhatsApp Image 2026-12-11 at 19.11.44.jpeg` | Tam boy chibi oranı ve katmanlı giyim düzeni (origin paneli yok sayılır). |
| REF-B | `WhatsApp Image 2026-12-11 at 19.11.44 (6).jpeg` | 1. basamak sıcak oda, masa ölçeği ve küçük karakterler. |
| REF-C | `WhatsApp Image 2026-12-11 at 19.11.44 (5).jpeg` | Kesit mekân düzeni ve üst basamak mor neon paleti. |

Her yapay zekâ isteğinde referans olarak `style_sheet_v01.png` (STY-001 çıktısı) + REF-A + REF-B + REF-C verilir; isteğe özel ek referans, o isteğin satırında ayrıca yazılır.

### Ortak üretim kuralları (STYLE BLOCK'a ek olarak her istekte geçerli)

- Karakterler: 3/4 önden, hafif yukarıdan izometrik açı; aynı kafa/gövde oranı; aynı çizgi kalınlığı; ayakta idle poz; merkezde; tam boy, kesik yok.
- Katman görselleri (PLY/WRD): kişi çizilmez, yalnız katmanın kendisi şablon konumunda görünür; hizalama kabul aşamasında baz gövde üstüne bindirilerek denetlenir.
- Basamak renk dili: sokak soğuk mavi/gri, 1. basamak sarı ampul, 2. basamak mor neon, 3. basamak altın/kırmızı.
- Çağrı sırası bağımlılıkları: STY-001 → PLY-001/002 bazlar → saç/yüz/kıyafet katmanları (baz çıktısı ek referans); POR-001 → POR-002/003; BGD-001 → BGD-002; BGD-004 → BGD-005; her portre çiftinde ilki → ikincisi.

## Bölüm 1 — Hazır bulunanlar (indirilmez, ayrı görevde entegre edilir)

Yöntem: Kenney (kenney.nl), Iconify API (MDI/Tabler setleri ve lisansları set bazından), game-icons.net havuzu, OpenGameArt, itch.io etiket sayfaları (chibi/isometric/casino/office/city), Google Fonts (OFL metinleri) tarandı. Linkler 14 Aralık 2026'da gerçekten açıldı; ikonların SVG uçları HTTP 200 ile, paket/font sayfaları açılıp lisans metinleri okunarak doğrulandı. Hiçbir asset bu görevde indirilmedi. İndirme görevinde dosya listeleri tekrar doğrulanır.

### Hazır asset ile karşılanan ihtiyaçlar

| ID | İhtiyaç | Asset | Lisans | Yazar / kaynak | Format | Gereken düzenleme |
|---|---|---|---|---|---|---|
| HUD-001 | Nakit ikonu | [mdi:cash-multiple](https://icon-sets.iconify.design/mdi/cash-multiple) | Apache-2.0 | Pictogrammers (Material Design Icons) | SVG → PNG 512px, şeffaf | Tek renk glif; Unity'de yeşil-altın tint. Banknot detayları tek renkte sadeleşir, 64px HUD'da okunaklı. |
| HUD-002 | İtibar ikonu | [mdi:star](https://icon-sets.iconify.design/mdi/star) | Apache-2.0 | Pictogrammers | SVG → PNG 512px, şeffaf | Altın tint; ince koyu outline PNG aşamasında eklenir. |
| HUD-003 | Isı ikonu | [mdi:fire](https://icon-sets.iconify.design/mdi/fire) | Apache-2.0 | Pictogrammers | SVG → PNG 512px, şeffaf | Turuncu-kırmızı tint; HUD hapı içinde ısı çubuğuyla birlikte kullanılır. |
| HUD-004 | Memnuniyet ikonu | [mdi:heart](https://icon-sets.iconify.design/mdi/heart) | Apache-2.0 | Pictogrammers | SVG → PNG 512px, şeffaf | Pembe/kırmızı tint; gerekirse üzerine küçük gülümseme Unity şekliyle eklenir, glifin kendisi yeterli kabul edilir. |
| HUD-005 | Müşteri Güveni — düşük | [mdi:shield-outline](https://icon-sets.iconify.design/mdi/shield-outline) | Apache-2.0 | Pictogrammers | SVG → PNG 512px, şeffaf | Gri tint; düşük seviye için boş kalkan. Orta/yüksek ile aynı aileden, seviye geçişi renkten de okunur. |
| HUD-006 | Müşteri Güveni — orta | [mdi:shield-half-full](https://icon-sets.iconify.design/mdi/shield-half-full) | Apache-2.0 | Pictogrammers | SVG → PNG 512px, şeffaf | Amber tint; yarım dolu kalkan. |
| HUD-007 | Müşteri Güveni — yüksek | [mdi:shield-check](https://icon-sets.iconify.design/mdi/shield-check) | Apache-2.0 | Pictogrammers | SVG → PNG 512px, şeffaf | Yeşil tint; tikli kalkan. |
| HUD-008 | Komiser ilişkisi ikonu | [mdi:handshake](https://icon-sets.iconify.design/mdi/handshake) | Apache-2.0 | Pictogrammers | SVG → PNG 512px, şeffaf | Komiser/rüşvet panelinde kullanılır; lacivert-altın tint. Rozet biçiminden (EVT-010) ayrı tutuldu. |
| HUD-009 | Kredi notu ikonu | [mdi:credit-card](https://icon-sets.iconify.design/mdi/credit-card) | Apache-2.0 | Pictogrammers | SVG → PNG 512px, şeffaf | Borç/kredi panelinde; mavi tint, rakam/metin içermez. |
| EVT-001 | Anlık olay: Makine arızası | [mdi:wrench](https://icon-sets.iconify.design/mdi/wrench) | Apache-2.0 | Pictogrammers | SVG → PNG 512px, şeffaf | Beyaz glif; Unity'de kırmızı daire rozet üstüne konur (MASTER ikon dili). |
| EVT-002 | Anlık olay: Rulet çarkı kaydı | [tabler:roulette](https://icon-sets.iconify.design/tabler/roulette) | MIT | Paweł Kuna (Tabler Icons) | SVG → PNG 512px, şeffaf | Çizgi (stroke) ikon; stroke kalınlaştırılır. Uyarı üçgeni ayrıca mdi:alert glifiyle küçük katman olarak üstüne eklenir (ikisi de hazır, biri indirme görevinde eklenecek destek glifi). |
| EVT-003 | Anlık olay: Elektrik kesintisi | [mdi:power-off](https://icon-sets.iconify.design/mdi/power-off) | Apache-2.0 | Pictogrammers | SVG → PNG 512px, şeffaf | Alternatif aday mdi:power-plug-off da doğrulandı; kesinti için power-off daha evrensel okunur. |
| EVT-004 | Anlık olay: Tesisat patlaması | [mdi:pipe-leak](https://icon-sets.iconify.design/mdi/pipe-leak) | Apache-2.0 | Pictogrammers | SVG → PNG 512px, şeffaf | Su damlası yerine boru/sızıntı glifi olayı doğrudan anlatır; mavi tint rozet. |
| EVT-005 | Anlık olay: Kirlilik | [mdi:trash-can-outline](https://icon-sets.iconify.design/mdi/trash-can-outline) | Apache-2.0 | Pictogrammers | SVG → PNG 512px, şeffaf | Taşan çöp bidonu; kahverengi/gri tint. Temizlik aksiyonu için alternatif mdi:broom da doğrulandı. |
| EVT-006 | Anlık olay: Kapıda kuyruk | [mdi:queue](https://icon-sets.iconify.design/mdi/queue) | Apache-2.0 | Pictogrammers | SVG → PNG 512px, şeffaf | Sıra/bekleme glifi; mor tint rozet. |
| EVT-007 | Anlık olay: Sarhoş müşteri | [mdi:bottle-wine](https://icon-sets.iconify.design/mdi/bottle-wine) | Apache-2.0 | Pictogrammers | SVG → PNG 512px, şeffaf | Şişe glifi MASTER'daki şişe ikonunun aynısı; amber tint. |
| EVT-008 | Anlık olay: Kavga başlıyor | [mdi:boxing-glove](https://icon-sets.iconify.design/mdi/boxing-glove) | Apache-2.0 | Pictogrammers | SVG → PNG 512px, şeffaf | Yumruk yerine boks eldiveni; kavga/şiddet riski sembolik kalır, kırmızı tint rozet. |
| EVT-009 | Anlık olay: Hileci şüphesi | [mdi:eye](https://icon-sets.iconify.design/mdi/eye) | Apache-2.0 | Pictogrammers | SVG → PNG 512px, şeffaf | Göz glifi; kamera/güvenlik vurgusu mor tintle. |
| EVT-010 | Anlık olay: Sivil polis fark edildi | [mdi:police-badge](https://icon-sets.iconify.design/mdi/police-badge) | Apache-2.0 | Pictogrammers | SVG → PNG 512px, şeffaf | Rozet glifi; HUD-008'den (el sıkışma) ayrılır. |
| EVT-011 | Anlık olay: VIP geldi | [mdi:star-four-points](https://icon-sets.iconify.design/mdi/star-four-points) | Apache-2.0 | Pictogrammers | SVG → PNG 512px, şeffaf | Dört köşeli yıldız; MASTER'daki kapı yıldızı dili. Altın tint rozet. |
| EVT-012 | Anlık olay: Jackpot | [mdi:trophy](https://icon-sets.iconify.design/mdi/trophy) | Apache-2.0 | Pictogrammers | SVG → PNG 512px, şeffaf | Kupa glifi; altın tint + Unity ışık efektiyle jackpot anı. Rakam içermez (777 yazılmaz). |
| EVT-013 | Anlık olay: Soygun girişimi | [mdi:alarm-bell](https://icon-sets.iconify.design/mdi/alarm-bell) | Apache-2.0 | Pictogrammers | SVG → PNG 512px, şeffaf | Alarm zili; kırmızı tint rozet, kasa odası üstünde belirir. |
| CRD-001 | Kart yüzleri (52'lik deste) | [Board Game Pack](https://kenney.nl/assets/boardgame-pack) | CC0 1.0 | Kenney | PNG (490 dosyalık paket) | Önce büyük boy PNG'ler; köşe yarıçapı/ölçek Unity sprite ayarıyla. Üretimde 52 kartı tek tek üretmek yerine hazır deste kullanılır. |
| CRD-002 | Kart arka yüzü | [Playing Cards Pack](https://kenney.nl/assets/playing-cards-pack) | CC0 1.0 | Kenney | PNG (270 dosyalık paket) | Arka desenler düz renkli; lacivert-altın tint ile House Edge arka yüzüne türetilebilir. Board Game Pack arka yüzleri de yedek. |
| FON-001 | Başlık fontu (80'ler tabela hissi) | [Limelight](https://fonts.google.com/specimen/Limelight) | SIL OFL 1.1 | Sorkin Type Co | TTF (ofl/limelight) | Art-deco tiyatro/casino tabela harfleri; logo dışı başlıklarda. OFL.txt fontun yanında saklanır, CREDITS.md'ye işlenir. |
| FON-002 | Gövde fontu (okunaklı) | [Barlow](https://fonts.google.com/specimen/Barlow) | SIL OFL 1.1 | The Barlow Project Authors | TTF (ofl/barlow) | UI gövde/rakam metinleri; TMP font asset'i yapılır. OFL.txt yanında saklanır. |
| UIX-001 | UI panelleri ve düğmeler | [UI Pack](https://kenney.nl/assets/ui-pack) | CC0 1.0 | Kenney | PNG (430 dosyalık paket, 9-slice) | Krem/lacivert/altın tint ile referans UI diline yaklaştırılır; metinler her zaman TMP ile üstüne yazılır. |
| DEC-005 | Tema amblemi: Kahvehane | [mdi:coffee](https://icon-sets.iconify.design/mdi/coffee) | Apache-2.0 | Pictogrammers | SVG → PNG 512px, şeffaf | Dekor teması mağaza amblemi; sıcak kahve tonu tint. |
| DEC-006 | Tema amblemi: Neon kulüp | [mdi:moon-and-stars](https://icon-sets.iconify.design/mdi/moon-and-stars) | Apache-2.0 | Pictogrammers | SVG → PNG 512px, şeffaf | Mor neon tint; gece kulübü teması rozeti. |
| DEC-007 | Tema amblemi: Retro Las Vegas | [mdi:dice-5](https://icon-sets.iconify.design/mdi/dice-5) | Apache-2.0 | Pictogrammers | SVG → PNG 512px, şeffaf | Zar amblemi; turkuaz/krem tint. |
| DEC-008 | Tema amblemi: Saray lüksü | [mdi:crown](https://icon-sets.iconify.design/mdi/crown) | Apache-2.0 | Pictogrammers | SVG → PNG 512px, şeffaf | Taç amblemi; altın tint. |

İkon notu: MDI ve Tabler glifleri tek renklidir. HUD hapları ve olay rozetlerinde (Unity'de daire üstüne beyaz glif) renk Unity tarafında verilir; PNG aşamasında ince koyu outline eklenir ve 512px şeffaf PNG'ye çevrilir (SVG Unity'de doğrudan kullanılmaz).

### Arandı, uygun bulunamadı (bu yüzden yapay zekâya kaldı)

| Aday | URL | Lisans / durum | Neden elendi |
|---|---|---|---|
| Pixel Character Creator 8-Dir — Modular Chibi Characters (CozyRic) | https://cozyric.itch.io/pixel-character-creator-8-dir-modular-chibi-characters | Sayfada CC0 metni var ancak paket **ücretli** ($5.84) | Ücretsiz değil; 48×48 piksel, 8-yön top-down seti — düz renkli 3/4 ön idle ve katman hizalama diliyle uyuşmuyor. |
| Isometric Character Asset Pack (Supernova Files) | https://supernovafiles.itch.io/isometric-asset-pack | CC0, "name your own price" | Tek genel piksel karakter (prototip amaçlı, hâlâ geliştirme aşamasında); rol kostümleri, portreler ve katmanlı giyim yok. |
| Isometric People (FLAG) | https://opengameart.org/content/isometric-people | CC-BY 3.0 (atıf) | Piksel karakter sayfası; düşük çözünürlük ve rol/tema kostümleri yok. |
| Town Environments — 196 Pixel Art Tiles (PtDesigns) | https://ptdesigns.itch.io/town-environments-pixel-art-tiles | CC0 (ücretsiz) | Piksel tile seti; sokak/harita için blokout olarak düşünülebilir ama final düz-vektör gece sahnesi değildir. |
| Isometric Tiles Buildings / City (Kenney) | https://kenney.nl/assets/isometric-tiles-buildings | CC0 (128 varlık) | Gündüz, genel şehir binası parçaları; monte edilmiş gece casino sokağı/haritası (boş tabela, 3 mahalle düzeni, liman) bu pakette yoktur. Parça yedeği olarak not edildi, sahne ihtiyacı yapay zekâda kaldı. |
| Sheet of Old Paper (yd) | https://opengameart.org/content/sheet-of-old-paper-0 | CC0 | Yalnız kâğıt dokusu; gazete şablon düzeni (manşet/fotoğraf çerçevesi) içermez. İstenirse gazete arka plan dokusu olarak ayrıca kullanılabilir. |

itch.io ve OpenGameArt tarafında "chibi + isometric + casino/office" aramalarının üst sonuçları da piksel sprite paketleri, ücretli araçlar veya platform oyunu (side-view) setleriydi; 1980'ler casino-yeraltı temasında, düz renk ve ince konturla, katmanlı karakter üretimine uygun CC0/CC-BY bir set bulunamadı. Bu yüzden karakterler, portreler ve tematik arka planlar Bölüm 2'de yapay zekâ istekleri olarak kaldı.

## Bölüm 2 — Yapay zekâ ile üretilecekler

Aşağıdaki her istek tek görsel = tek çağrıdır. Prompt kutuları tek parça kopyalanabilir metindir: önce ortak **STYLE BLOCK**, sonra o görsele özel **Subject** cümlesi gelir, ikisi bir çağrıda yapıştırılır.

### STYLE BLOCK (her prompt'a aynen eklenir)

```text
Flat-color 2.5D isometric PC tycoon game art set in a late-1980s fictional harbor city underground casino. Clean vector-like rounded shapes, flat color fills with only one simple cel-shadow tone, thin dark outline (#29202B), no gradients, no photorealism, no 3D-render look and no painterly texture. When a character appears, draw a chibi standing idle in 3/4 front view from slightly above: oversized round head about 45% of total height, small body, simple dot or minimal facial features, arms relaxed, full body centered with generous margin and nothing cropped. When a portrait is requested, show the same chibi character head-and-shoulders with the face clearly readable. When a room appears, draw an isometric cutaway interior from slightly above with two walls visible. When the Subject line asks for a single wardrobe layer, show only that layer and no person. Keep silhouettes simple and readable at very small size. Use one solid flat light-grey background (#E6E6E6), no floor, shadow or props, unless the Subject line says 'full-scene background'. No text, letters, numbers, logos, UI or watermark unless the Subject line explicitly requests the words HOUSE EDGE or a blank UI template. One subject only; no extra characters.
```

### Batch 0 — yapay zekâ istekleri (1 görsel)

Önce tek stil sayfası üretilir ve onaylanır; bu görsel sonraki tüm çağrılara referans olarak girer. Bu yüzden bu batch'in prompt'unda stil sayfasının kendisi referans verilemez — yalnız REF-A/B/C üçlüsü kullanılır.

#### Stil çapası

##### STY-001 — “Stil sayfası (tüm üretimlerin çapası)”

- **Dosya:** `style_sheet_v01.png`
- **Oran / hedef boyut:** 16:9 — en az 1920×1080 sınıfı çıktı
- **Kullanım:** Bundan sonraki her üretim çağrısına referans olarak eklenecek tek görsel; tutarlılığın kaynağı. Önce bu üretilip onaylanmadan Batch 1'e geçilmez.
- **Referanslar:** REF-A + REF-B + REF-C (bkz. Bölüm 0; stil sayfasının kendisi henüz yok)
- **Kabul:** Dört panel de okunaklı; 1 ve 2. paneldeki karakter aynı kişi (aynı saç/kıyafet); kafa oranı gövdenin ~%45'i; renk bloklarında etiket/harf yok; panel aralarında geniş gri boşluk. Bu görsel onaylanırsa dosya adı sabitlenir, sonraki tüm çağrılarda ilk referans olur.
- **Prompt:**

```text
Flat-color 2.5D isometric PC tycoon game art set in a late-1980s fictional harbor city underground casino. Clean vector-like rounded shapes, flat color fills with only one simple cel-shadow tone, thin dark outline (#29202B), no gradients, no photorealism, no 3D-render look and no painterly texture. When a character appears, draw a chibi standing idle in 3/4 front view from slightly above: oversized round head about 45% of total height, small body, simple dot or minimal facial features, arms relaxed, full body centered with generous margin and nothing cropped. When a portrait is requested, show the same chibi character head-and-shoulders with the face clearly readable. When a room appears, draw an isometric cutaway interior from slightly above with two walls visible. When the Subject line asks for a single wardrobe layer, show only that layer and no person. Keep silhouettes simple and readable at very small size. Use one solid flat light-grey background (#E6E6E6), no floor, shadow or props, unless the Subject line says 'full-scene background'. No text, letters, numbers, logos, UI or watermark unless the Subject line explicitly requests the words HOUSE EDGE or a blank UI template. One subject only; no extra characters. Subject: one clean style sheet on the grey background, divided into four unlabeled panels separated by wide grey gaps: (1) a full-body chibi placeholder boss in 3/4 front view wearing a dark vest and shirt, (2) a head-and-shoulders portrait detail of the same character, (3) a miniature isometric cutaway back-room interior with cream walls, warm yellow hanging bulbs and a wooden floor, empty of people and furniture, (4) a row of four flat unlabeled color swatch blocks in cold street blue-grey, warm bulb yellow, purple neon and casino gold-red. Use the exact same character proportions, outline weight and flat shading in every panel. No text, numbers, letters, logos, UI, watermark or extra characters in any panel.
```

### Batch 1 — yapay zekâ istekleri (36 görsel)

#### Oyuncu karakteri katmanları (D-11)

D-11 katman düzeni: baz gövde (2) + saç (2 cinsiyet × 4 = 8) + yüz (3, ortak kafa boyutunda iki bazda da aynı) + başlangıç kıyafeti (2 tasarım × 2 cinsiyet uyumu = 4) = 17 görsel. Ten rengi için ayrıca görsel **istenmez**: baz gövdeler tek orta tonda üretilir; üç ten tonu (açık #F2C9A0, orta #CF9A5F, koyu #8D5A33) Unity/import aşamasında yalnız deri pikselleri renklendirilerek (tint) uygulanır — yüz katmanında deri olmadığı için etkilenmez. Katmanlar aynı canvas boyutunda ve aynı pozda istendiğinden üst üste bindirilerek hizalama denetlenir; tutmayan katman yeniden üretilir.

##### PLY-001 — “Erkek baz gövde (kel, boş yüz)”

- **Dosya:** `chr_player_m_body_base.png`
- **Oran / hedef boyut:** 3:4 — en az 768×1024
- **Kullanım:** Karakter yaratma ve oyun içi oyuncu sprite'ının altında kalan baz katman; saç/yüz/kıyafet bunun üstüne biner.
- **Referanslar:** `style_sheet_v01.png` (STY-001) + REF-A + REF-B + REF-C
- **Kabul:** Kel ve tamamen boş yüz; ayaklar/hands tam görünür, kırpık yok; kafa canvas üst-orta bölgesinde. Tam boy, kırpık yok; metin/rakam/harf/filigran yok; düz açık gri #E6E6E6 arka plan (şeffaflık verilirse o da kabul). Ten rengi ayrıca üretilmez (bkz. bölüm notu), tek orta ton yeterlidir.
- **Prompt:**

```text
Flat-color 2.5D isometric PC tycoon game art set in a late-1980s fictional harbor city underground casino. Clean vector-like rounded shapes, flat color fills with only one simple cel-shadow tone, thin dark outline (#29202B), no gradients, no photorealism, no 3D-render look and no painterly texture. When a character appears, draw a chibi standing idle in 3/4 front view from slightly above: oversized round head about 45% of total height, small body, simple dot or minimal facial features, arms relaxed, full body centered with generous margin and nothing cropped. When a portrait is requested, show the same chibi character head-and-shoulders with the face clearly readable. When a room appears, draw an isometric cutaway interior from slightly above with two walls visible. When the Subject line asks for a single wardrobe layer, show only that layer and no person. Keep silhouettes simple and readable at very small size. Use one solid flat light-grey background (#E6E6E6), no floor, shadow or props, unless the Subject line says 'full-scene background'. No text, letters, numbers, logos, UI or watermark unless the Subject line explicitly requests the words HOUSE EDGE or a blank UI template. One subject only; no extra characters. Subject: the male player base-body template only, a bald chibi man in 3/4 front view from slightly above, standing idle facing the viewer, arms relaxed at his sides, feet together hip-width apart, oversized round head about 45% of his height, completely blank smooth face with no eyes, eyebrows, nose or mouth and no hair, medium warm tan skin (#CF9A5F) on head, ears, neck and hands, plain matte light-grey blank torso, arms, legs and shoes covering the body so clothing layers can be placed over it. Head, hands and feet sit in the exact center of the canvas with wide empty margin on all sides. No facial features, no hair, no clothing details, no logos.
```

##### PLY-002 — “Kadın baz gövde (kel, boş yüz)”

- **Dosya:** `chr_player_f_body_base.png`
- **Oran / hedef boyut:** 3:4 — en az 768×1024
- **Kullanım:** Kadın oyuncu sprite'ının baz katmanı; erkek bazla birebir aynı ölçü/pozda olmalı.
- **Referanslar:** `style_sheet_v01.png` (STY-001) + REF-A + REF-B + REF-C + chr_player_m_body_base.png (hizalama şablonu)
- **Kabul:** PLY-001 ile üst üste konduğunda kafa/ayak konumları birebir çakışmalı; kel ve boş yüz. Tam boy, kırpık yok; metin/rakam/harf/filigran yok; düz açık gri #E6E6E6 arka plan (şeffaflık verilirse o da kabul).
- **Prompt:**

```text
Flat-color 2.5D isometric PC tycoon game art set in a late-1980s fictional harbor city underground casino. Clean vector-like rounded shapes, flat color fills with only one simple cel-shadow tone, thin dark outline (#29202B), no gradients, no photorealism, no 3D-render look and no painterly texture. When a character appears, draw a chibi standing idle in 3/4 front view from slightly above: oversized round head about 45% of total height, small body, simple dot or minimal facial features, arms relaxed, full body centered with generous margin and nothing cropped. When a portrait is requested, show the same chibi character head-and-shoulders with the face clearly readable. When a room appears, draw an isometric cutaway interior from slightly above with two walls visible. When the Subject line asks for a single wardrobe layer, show only that layer and no person. Keep silhouettes simple and readable at very small size. Use one solid flat light-grey background (#E6E6E6), no floor, shadow or props, unless the Subject line says 'full-scene background'. No text, letters, numbers, logos, UI or watermark unless the Subject line explicitly requests the words HOUSE EDGE or a blank UI template. One subject only; no extra characters. Subject: the female player base-body template only, a bald chibi woman in 3/4 front view from slightly above, standing idle facing the viewer, arms relaxed at her sides, feet together hip-width apart, oversized round head about 45% of her height with a slightly softer jaw and shoulders but exactly the same total height, head size, head position, hand positions and foot positions as a male template, completely blank smooth face with no eyes, eyebrows, nose or mouth and no hair, medium warm tan skin (#CF9A5F) on head, ears, neck and hands, plain matte light-grey blank torso, arms, legs and shoes covering the body so clothing layers can be placed over it. No facial features, no hair, no clothing details, no logos.
```

##### PLY-003 — “Erkek saç 1 — kısa yan ayrımlı”

- **Dosya:** `chr_player_m_hair_01.png`
- **Oran / hedef boyut:** 3:4 — en az 768×1024
- **Kullanım:** Karakter yaratma saç katmanı (erkek seti). Baz gövdenin üstüne aynı canvas'ta biner.
- **Referanslar:** `style_sheet_v01.png` (STY-001) + REF-A + REF-B + REF-C + chr_player_m_body_base.png (hizalama şablonu)
- **Kabul:** Sadece saç görünmeli; kafa şablonu (PLY-001) üstüne konduğunda saç tam kafaya oturmalı. Tam boy, kırpık yok; metin/rakam/harf/filigran yok; düz açık gri #E6E6E6 arka plan (şeffaflık verilirse o da kabul).
- **Prompt:**

```text
Flat-color 2.5D isometric PC tycoon game art set in a late-1980s fictional harbor city underground casino. Clean vector-like rounded shapes, flat color fills with only one simple cel-shadow tone, thin dark outline (#29202B), no gradients, no photorealism, no 3D-render look and no painterly texture. When a character appears, draw a chibi standing idle in 3/4 front view from slightly above: oversized round head about 45% of total height, small body, simple dot or minimal facial features, arms relaxed, full body centered with generous margin and nothing cropped. When a portrait is requested, show the same chibi character head-and-shoulders with the face clearly readable. When a room appears, draw an isometric cutaway interior from slightly above with two walls visible. When the Subject line asks for a single wardrobe layer, show only that layer and no person. Keep silhouettes simple and readable at very small size. Use one solid flat light-grey background (#E6E6E6), no floor, shadow or props, unless the Subject line says 'full-scene background'. No text, letters, numbers, logos, UI or watermark unless the Subject line explicitly requests the words HOUSE EDGE or a blank UI template. One subject only; no extra characters. Subject: a hair-only wardrobe layer for the player template. Do NOT draw a person, head, face, skin, ears or body. Show ONLY this hairstyle floating in the exact position and scale where it sits on the template head, in the upper-center of the canvas: neat short side-parted hair, dark brown, thin dark outline, one simple shadow tone. Everything else is empty solid light-grey background. No hair accessories, no face, no body.
```

##### PLY-004 — “Erkek saç 2 — dalgalı hacimli”

- **Dosya:** `chr_player_m_hair_02.png`
- **Oran / hedef boyut:** 3:4 — en az 768×1024
- **Kullanım:** Karakter yaratma saç katmanı (erkek seti). Baz gövdenin üstüne aynı canvas'ta biner.
- **Referanslar:** `style_sheet_v01.png` (STY-001) + REF-A + REF-B + REF-C + chr_player_m_body_base.png (hizalama şablonu)
- **Kabul:** Sadece saç görünmeli; kafa şablonu (PLY-001) üstüne konduğunda saç tam kafaya oturmalı. Tam boy, kırpık yok; metin/rakam/harf/filigran yok; düz açık gri #E6E6E6 arka plan (şeffaflık verilirse o da kabul).
- **Prompt:**

```text
Flat-color 2.5D isometric PC tycoon game art set in a late-1980s fictional harbor city underground casino. Clean vector-like rounded shapes, flat color fills with only one simple cel-shadow tone, thin dark outline (#29202B), no gradients, no photorealism, no 3D-render look and no painterly texture. When a character appears, draw a chibi standing idle in 3/4 front view from slightly above: oversized round head about 45% of total height, small body, simple dot or minimal facial features, arms relaxed, full body centered with generous margin and nothing cropped. When a portrait is requested, show the same chibi character head-and-shoulders with the face clearly readable. When a room appears, draw an isometric cutaway interior from slightly above with two walls visible. When the Subject line asks for a single wardrobe layer, show only that layer and no person. Keep silhouettes simple and readable at very small size. Use one solid flat light-grey background (#E6E6E6), no floor, shadow or props, unless the Subject line says 'full-scene background'. No text, letters, numbers, logos, UI or watermark unless the Subject line explicitly requests the words HOUSE EDGE or a blank UI template. One subject only; no extra characters. Subject: a hair-only wardrobe layer for the player template. Do NOT draw a person, head, face, skin, ears or body. Show ONLY this hairstyle floating in the exact position and scale where it sits on the template head, in the upper-center of the canvas: wavy swept-back hair with light 1980s volume, black, thin dark outline, one simple shadow tone. Everything else is empty solid light-grey background. No hair accessories, no face, no body.
```

##### PLY-005 — “Erkek saç 3 — kısa asker tıraşı”

- **Dosya:** `chr_player_m_hair_03.png`
- **Oran / hedef boyut:** 3:4 — en az 768×1024
- **Kullanım:** Karakter yaratma saç katmanı (erkek seti). Baz gövdenin üstüne aynı canvas'ta biner.
- **Referanslar:** `style_sheet_v01.png` (STY-001) + REF-A + REF-B + REF-C + chr_player_m_body_base.png (hizalama şablonu)
- **Kabul:** Sadece saç görünmeli; kafa şablonu (PLY-001) üstüne konduğunda saç tam kafaya oturmalı. Tam boy, kırpık yok; metin/rakam/harf/filigran yok; düz açık gri #E6E6E6 arka plan (şeffaflık verilirse o da kabul).
- **Prompt:**

```text
Flat-color 2.5D isometric PC tycoon game art set in a late-1980s fictional harbor city underground casino. Clean vector-like rounded shapes, flat color fills with only one simple cel-shadow tone, thin dark outline (#29202B), no gradients, no photorealism, no 3D-render look and no painterly texture. When a character appears, draw a chibi standing idle in 3/4 front view from slightly above: oversized round head about 45% of total height, small body, simple dot or minimal facial features, arms relaxed, full body centered with generous margin and nothing cropped. When a portrait is requested, show the same chibi character head-and-shoulders with the face clearly readable. When a room appears, draw an isometric cutaway interior from slightly above with two walls visible. When the Subject line asks for a single wardrobe layer, show only that layer and no person. Keep silhouettes simple and readable at very small size. Use one solid flat light-grey background (#E6E6E6), no floor, shadow or props, unless the Subject line says 'full-scene background'. No text, letters, numbers, logos, UI or watermark unless the Subject line explicitly requests the words HOUSE EDGE or a blank UI template. One subject only; no extra characters. Subject: a hair-only wardrobe layer for the player template. Do NOT draw a person, head, face, skin, ears or body. Show ONLY this hairstyle floating in the exact position and scale where it sits on the template head, in the upper-center of the canvas: very short buzz crop closely following the head, sandy blond, thin dark outline, one simple shadow tone. Everything else is empty solid light-grey background. No hair accessories, no face, no body.
```

##### PLY-006 — “Erkek saç 4 — uzun dalgalı arka (mullet)”

- **Dosya:** `chr_player_m_hair_04.png`
- **Oran / hedef boyut:** 3:4 — en az 768×1024
- **Kullanım:** Karakter yaratma saç katmanı (erkek seti). Baz gövdenin üstüne aynı canvas'ta biner.
- **Referanslar:** `style_sheet_v01.png` (STY-001) + REF-A + REF-B + REF-C + chr_player_m_body_base.png (hizalama şablonu)
- **Kabul:** Sadece saç görünmeli; kafa şablonu (PLY-001) üstüne konduğunda saç tam kafaya oturmalı. Tam boy, kırpık yok; metin/rakam/harf/filigran yok; düz açık gri #E6E6E6 arka plan (şeffaflık verilirse o da kabul).
- **Prompt:**

```text
Flat-color 2.5D isometric PC tycoon game art set in a late-1980s fictional harbor city underground casino. Clean vector-like rounded shapes, flat color fills with only one simple cel-shadow tone, thin dark outline (#29202B), no gradients, no photorealism, no 3D-render look and no painterly texture. When a character appears, draw a chibi standing idle in 3/4 front view from slightly above: oversized round head about 45% of total height, small body, simple dot or minimal facial features, arms relaxed, full body centered with generous margin and nothing cropped. When a portrait is requested, show the same chibi character head-and-shoulders with the face clearly readable. When a room appears, draw an isometric cutaway interior from slightly above with two walls visible. When the Subject line asks for a single wardrobe layer, show only that layer and no person. Keep silhouettes simple and readable at very small size. Use one solid flat light-grey background (#E6E6E6), no floor, shadow or props, unless the Subject line says 'full-scene background'. No text, letters, numbers, logos, UI or watermark unless the Subject line explicitly requests the words HOUSE EDGE or a blank UI template. One subject only; no extra characters. Subject: a hair-only wardrobe layer for the player template. Do NOT draw a person, head, face, skin, ears or body. Show ONLY this hairstyle floating in the exact position and scale where it sits on the template head, in the upper-center of the canvas: longer wavy hair reaching the collar at the back, auburn brown, thin dark outline, one simple shadow tone. Everything else is empty solid light-grey background. No hair accessories, no face, no body.
```

##### PLY-007 — “Kadın saç 1 — kısa bob”

- **Dosya:** `chr_player_f_hair_01.png`
- **Oran / hedef boyut:** 3:4 — en az 768×1024
- **Kullanım:** Karakter yaratma saç katmanı (kadın seti). Baz gövdenin üstüne aynı canvas'ta biner.
- **Referanslar:** `style_sheet_v01.png` (STY-001) + REF-A + REF-B + REF-C + chr_player_f_body_base.png (hizalama şablonu)
- **Kabul:** Sadece saç görünmeli; kafa şablonu (PLY-002) üstüne konduğunda saç tam kafaya oturmalı. Tam boy, kırpık yok; metin/rakam/harf/filigran yok; düz açık gri #E6E6E6 arka plan (şeffaflık verilirse o da kabul).
- **Prompt:**

```text
Flat-color 2.5D isometric PC tycoon game art set in a late-1980s fictional harbor city underground casino. Clean vector-like rounded shapes, flat color fills with only one simple cel-shadow tone, thin dark outline (#29202B), no gradients, no photorealism, no 3D-render look and no painterly texture. When a character appears, draw a chibi standing idle in 3/4 front view from slightly above: oversized round head about 45% of total height, small body, simple dot or minimal facial features, arms relaxed, full body centered with generous margin and nothing cropped. When a portrait is requested, show the same chibi character head-and-shoulders with the face clearly readable. When a room appears, draw an isometric cutaway interior from slightly above with two walls visible. When the Subject line asks for a single wardrobe layer, show only that layer and no person. Keep silhouettes simple and readable at very small size. Use one solid flat light-grey background (#E6E6E6), no floor, shadow or props, unless the Subject line says 'full-scene background'. No text, letters, numbers, logos, UI or watermark unless the Subject line explicitly requests the words HOUSE EDGE or a blank UI template. One subject only; no extra characters. Subject: a hair-only wardrobe layer for the player template. Do NOT draw a person, head, face, skin, ears or body. Show ONLY this hairstyle floating in the exact position and scale where it sits on the template head, in the upper-center of the canvas: smooth chin-length bob with a side part, dark brown, thin dark outline, one simple shadow tone. Everything else is empty solid light-grey background. No hair accessories, no face, no body.
```

##### PLY-008 — “Kadın saç 2 — yüksek at kuyruğu”

- **Dosya:** `chr_player_f_hair_02.png`
- **Oran / hedef boyut:** 3:4 — en az 768×1024
- **Kullanım:** Karakter yaratma saç katmanı (kadın seti). Baz gövdenin üstüne aynı canvas'ta biner.
- **Referanslar:** `style_sheet_v01.png` (STY-001) + REF-A + REF-B + REF-C + chr_player_f_body_base.png (hizalama şablonu)
- **Kabul:** Sadece saç görünmeli; kafa şablonu (PLY-002) üstüne konduğunda saç tam kafaya oturmalı. Tam boy, kırpık yok; metin/rakam/harf/filigran yok; düz açık gri #E6E6E6 arka plan (şeffaflık verilirse o da kabul).
- **Prompt:**

```text
Flat-color 2.5D isometric PC tycoon game art set in a late-1980s fictional harbor city underground casino. Clean vector-like rounded shapes, flat color fills with only one simple cel-shadow tone, thin dark outline (#29202B), no gradients, no photorealism, no 3D-render look and no painterly texture. When a character appears, draw a chibi standing idle in 3/4 front view from slightly above: oversized round head about 45% of total height, small body, simple dot or minimal facial features, arms relaxed, full body centered with generous margin and nothing cropped. When a portrait is requested, show the same chibi character head-and-shoulders with the face clearly readable. When a room appears, draw an isometric cutaway interior from slightly above with two walls visible. When the Subject line asks for a single wardrobe layer, show only that layer and no person. Keep silhouettes simple and readable at very small size. Use one solid flat light-grey background (#E6E6E6), no floor, shadow or props, unless the Subject line says 'full-scene background'. No text, letters, numbers, logos, UI or watermark unless the Subject line explicitly requests the words HOUSE EDGE or a blank UI template. One subject only; no extra characters. Subject: a hair-only wardrobe layer for the player template. Do NOT draw a person, head, face, skin, ears or body. Show ONLY this hairstyle floating in the exact position and scale where it sits on the template head, in the upper-center of the canvas: high ponytail with a smooth top, black, thin dark outline, one simple shadow tone. Everything else is empty solid light-grey background. No hair accessories, no face, no body.
```

##### PLY-009 — “Kadın saç 3 — kısa kıvırcık perm”

- **Dosya:** `chr_player_f_hair_03.png`
- **Oran / hedef boyut:** 3:4 — en az 768×1024
- **Kullanım:** Karakter yaratma saç katmanı (kadın seti). Baz gövdenin üstüne aynı canvas'ta biner.
- **Referanslar:** `style_sheet_v01.png` (STY-001) + REF-A + REF-B + REF-C + chr_player_f_body_base.png (hizalama şablonu)
- **Kabul:** Sadece saç görünmeli; kafa şablonu (PLY-002) üstüne konduğunda saç tam kafaya oturmalı. Tam boy, kırpık yok; metin/rakam/harf/filigran yok; düz açık gri #E6E6E6 arka plan (şeffaflık verilirse o da kabul).
- **Prompt:**

```text
Flat-color 2.5D isometric PC tycoon game art set in a late-1980s fictional harbor city underground casino. Clean vector-like rounded shapes, flat color fills with only one simple cel-shadow tone, thin dark outline (#29202B), no gradients, no photorealism, no 3D-render look and no painterly texture. When a character appears, draw a chibi standing idle in 3/4 front view from slightly above: oversized round head about 45% of total height, small body, simple dot or minimal facial features, arms relaxed, full body centered with generous margin and nothing cropped. When a portrait is requested, show the same chibi character head-and-shoulders with the face clearly readable. When a room appears, draw an isometric cutaway interior from slightly above with two walls visible. When the Subject line asks for a single wardrobe layer, show only that layer and no person. Keep silhouettes simple and readable at very small size. Use one solid flat light-grey background (#E6E6E6), no floor, shadow or props, unless the Subject line says 'full-scene background'. No text, letters, numbers, logos, UI or watermark unless the Subject line explicitly requests the words HOUSE EDGE or a blank UI template. One subject only; no extra characters. Subject: a hair-only wardrobe layer for the player template. Do NOT draw a person, head, face, skin, ears or body. Show ONLY this hairstyle floating in the exact position and scale where it sits on the template head, in the upper-center of the canvas: short curly perm with soft round curls, honey blond, thin dark outline, one simple shadow tone. Everything else is empty solid light-grey background. No hair accessories, no face, no body.
```

##### PLY-010 — “Kadın saç 4 — uzun düz”

- **Dosya:** `chr_player_f_hair_04.png`
- **Oran / hedef boyut:** 3:4 — en az 768×1024
- **Kullanım:** Karakter yaratma saç katmanı (kadın seti). Baz gövdenin üstüne aynı canvas'ta biner.
- **Referanslar:** `style_sheet_v01.png` (STY-001) + REF-A + REF-B + REF-C + chr_player_f_body_base.png (hizalama şablonu)
- **Kabul:** Sadece saç görünmeli; kafa şablonu (PLY-002) üstüne konduğunda saç tam kafaya oturmalı. Tam boy, kırpık yok; metin/rakam/harf/filigran yok; düz açık gri #E6E6E6 arka plan (şeffaflık verilirse o da kabul).
- **Prompt:**

```text
Flat-color 2.5D isometric PC tycoon game art set in a late-1980s fictional harbor city underground casino. Clean vector-like rounded shapes, flat color fills with only one simple cel-shadow tone, thin dark outline (#29202B), no gradients, no photorealism, no 3D-render look and no painterly texture. When a character appears, draw a chibi standing idle in 3/4 front view from slightly above: oversized round head about 45% of total height, small body, simple dot or minimal facial features, arms relaxed, full body centered with generous margin and nothing cropped. When a portrait is requested, show the same chibi character head-and-shoulders with the face clearly readable. When a room appears, draw an isometric cutaway interior from slightly above with two walls visible. When the Subject line asks for a single wardrobe layer, show only that layer and no person. Keep silhouettes simple and readable at very small size. Use one solid flat light-grey background (#E6E6E6), no floor, shadow or props, unless the Subject line says 'full-scene background'. No text, letters, numbers, logos, UI or watermark unless the Subject line explicitly requests the words HOUSE EDGE or a blank UI template. One subject only; no extra characters. Subject: a hair-only wardrobe layer for the player template. Do NOT draw a person, head, face, skin, ears or body. Show ONLY this hairstyle floating in the exact position and scale where it sits on the template head, in the upper-center of the canvas: long straight hair falling past the shoulders, chestnut brown, thin dark outline, one simple shadow tone. Everything else is empty solid light-grey background. No hair accessories, no face, no body.
```

##### PLY-011 — “Yüz 1 — dostane kendinden emin”

- **Dosya:** `chr_player_face_01.png`
- **Oran / hedef boyut:** 3:4 — en az 768×1024
- **Kullanım:** Karakter yaratma yüz katmanı (iki cinsiyet bazında da aynı kafa boyutunda kullanıldığı için ortak 3 varyant).
- **Referanslar:** `style_sheet_v01.png` (STY-001) + REF-A + REF-B + REF-C + chr_player_m_body_base.png (hizalama şablonu), chr_player_f_body_base.png (hizalama şablonu)
- **Kabul:** Sadece yüz özellikleri görünmeli; PLY-001/002 üstüne konduğunda gözler ve ağız kafa merkezine oturmalı. Tam boy, kırpık yok; metin/rakam/harf/filigran yok; düz açık gri #E6E6E6 arka plan (şeffaflık verilirse o da kabul).
- **Prompt:**

```text
Flat-color 2.5D isometric PC tycoon game art set in a late-1980s fictional harbor city underground casino. Clean vector-like rounded shapes, flat color fills with only one simple cel-shadow tone, thin dark outline (#29202B), no gradients, no photorealism, no 3D-render look and no painterly texture. When a character appears, draw a chibi standing idle in 3/4 front view from slightly above: oversized round head about 45% of total height, small body, simple dot or minimal facial features, arms relaxed, full body centered with generous margin and nothing cropped. When a portrait is requested, show the same chibi character head-and-shoulders with the face clearly readable. When a room appears, draw an isometric cutaway interior from slightly above with two walls visible. When the Subject line asks for a single wardrobe layer, show only that layer and no person. Keep silhouettes simple and readable at very small size. Use one solid flat light-grey background (#E6E6E6), no floor, shadow or props, unless the Subject line says 'full-scene background'. No text, letters, numbers, logos, UI or watermark unless the Subject line explicitly requests the words HOUSE EDGE or a blank UI template. One subject only; no extra characters. Subject: a face-features-only wardrobe layer for the player template. Do NOT draw a head outline, skin, hair, ears or body. Show ONLY these facial features in simple dark shapes (#29202B) placed in the exact center of the template head area in the upper-center of the canvas, with the same spacing a chibi face would have: softly raised eyebrows, simple dot eyes glancing slightly to the viewer's left, a small relaxed confident smile, a tiny nose hint. Everything else is empty solid light-grey background.
```

##### PLY-012 — “Yüz 2 — keskin/ ciddi”

- **Dosya:** `chr_player_face_02.png`
- **Oran / hedef boyut:** 3:4 — en az 768×1024
- **Kullanım:** Karakter yaratma yüz katmanı (iki cinsiyet bazında da aynı kafa boyutunda kullanıldığı için ortak 3 varyant).
- **Referanslar:** `style_sheet_v01.png` (STY-001) + REF-A + REF-B + REF-C + chr_player_m_body_base.png (hizalama şablonu), chr_player_f_body_base.png (hizalama şablonu)
- **Kabul:** Sadece yüz özellikleri görünmeli; PLY-001/002 üstüne konduğunda gözler ve ağız kafa merkezine oturmalı. Tam boy, kırpık yok; metin/rakam/harf/filigran yok; düz açık gri #E6E6E6 arka plan (şeffaflık verilirse o da kabul).
- **Prompt:**

```text
Flat-color 2.5D isometric PC tycoon game art set in a late-1980s fictional harbor city underground casino. Clean vector-like rounded shapes, flat color fills with only one simple cel-shadow tone, thin dark outline (#29202B), no gradients, no photorealism, no 3D-render look and no painterly texture. When a character appears, draw a chibi standing idle in 3/4 front view from slightly above: oversized round head about 45% of total height, small body, simple dot or minimal facial features, arms relaxed, full body centered with generous margin and nothing cropped. When a portrait is requested, show the same chibi character head-and-shoulders with the face clearly readable. When a room appears, draw an isometric cutaway interior from slightly above with two walls visible. When the Subject line asks for a single wardrobe layer, show only that layer and no person. Keep silhouettes simple and readable at very small size. Use one solid flat light-grey background (#E6E6E6), no floor, shadow or props, unless the Subject line says 'full-scene background'. No text, letters, numbers, logos, UI or watermark unless the Subject line explicitly requests the words HOUSE EDGE or a blank UI template. One subject only; no extra characters. Subject: a face-features-only wardrobe layer for the player template. Do NOT draw a head outline, skin, hair, ears or body. Show ONLY these facial features in simple dark shapes (#29202B) placed in the exact center of the template head area in the upper-center of the canvas, with the same spacing a chibi face would have: straight lowered eyebrows, simple dot eyes looking straight ahead, a straight calm mouth line, a tiny nose hint. Everything else is empty solid light-grey background.
```

##### PLY-013 — “Yüz 3 — neşeli/kibar”

- **Dosya:** `chr_player_face_03.png`
- **Oran / hedef boyut:** 3:4 — en az 768×1024
- **Kullanım:** Karakter yaratma yüz katmanı (iki cinsiyet bazında da aynı kafa boyutunda kullanıldığı için ortak 3 varyant).
- **Referanslar:** `style_sheet_v01.png` (STY-001) + REF-A + REF-B + REF-C + chr_player_m_body_base.png (hizalama şablonu), chr_player_f_body_base.png (hizalama şablonu)
- **Kabul:** Sadece yüz özellikleri görünmeli; PLY-001/002 üstüne konduğunda gözler ve ağız kafa merkezine oturmalı. Tam boy, kırpık yok; metin/rakam/harf/filigran yok; düz açık gri #E6E6E6 arka plan (şeffaflık verilirse o da kabul).
- **Prompt:**

```text
Flat-color 2.5D isometric PC tycoon game art set in a late-1980s fictional harbor city underground casino. Clean vector-like rounded shapes, flat color fills with only one simple cel-shadow tone, thin dark outline (#29202B), no gradients, no photorealism, no 3D-render look and no painterly texture. When a character appears, draw a chibi standing idle in 3/4 front view from slightly above: oversized round head about 45% of total height, small body, simple dot or minimal facial features, arms relaxed, full body centered with generous margin and nothing cropped. When a portrait is requested, show the same chibi character head-and-shoulders with the face clearly readable. When a room appears, draw an isometric cutaway interior from slightly above with two walls visible. When the Subject line asks for a single wardrobe layer, show only that layer and no person. Keep silhouettes simple and readable at very small size. Use one solid flat light-grey background (#E6E6E6), no floor, shadow or props, unless the Subject line says 'full-scene background'. No text, letters, numbers, logos, UI or watermark unless the Subject line explicitly requests the words HOUSE EDGE or a blank UI template. One subject only; no extra characters. Subject: a face-features-only wardrobe layer for the player template. Do NOT draw a head outline, skin, hair, ears or body. Show ONLY these facial features in simple dark shapes (#29202B) placed in the exact center of the template head area in the upper-center of the canvas, with the same spacing a chibi face would have: raised friendly eyebrows, wide simple dot eyes, a small open cheerful smile, a tiny nose hint. Everything else is empty solid light-grey background.
```

##### PLY-014 — “Erkek başlangıç kıyafeti 1 — sokak”

- **Dosya:** `chr_player_m_outfit_01.png`
- **Oran / hedef boyut:** 3:4 — en az 768×1024
- **Kullanım:** Karakter yaratma kıyafet katmanı (2 başlangıç kıyafeti × 2 cinsiyet uyumu).
- **Referanslar:** `style_sheet_v01.png` (STY-001) + REF-A + REF-B + REF-C + chr_player_f_body_base.png (hizalama şablonu)
- **Kabul:** Kıyafet, baz gövde üstüne konduğunda gövdeyi tam kaplamalı; ayakkabılar ayak konumuna oturmalı. Tam boy, kırpık yok; metin/rakam/harf/filigran yok; düz açık gri #E6E6E6 arka plan (şeffaflık verilirse o da kabul).
- **Prompt:**

```text
Flat-color 2.5D isometric PC tycoon game art set in a late-1980s fictional harbor city underground casino. Clean vector-like rounded shapes, flat color fills with only one simple cel-shadow tone, thin dark outline (#29202B), no gradients, no photorealism, no 3D-render look and no painterly texture. When a character appears, draw a chibi standing idle in 3/4 front view from slightly above: oversized round head about 45% of total height, small body, simple dot or minimal facial features, arms relaxed, full body centered with generous margin and nothing cropped. When a portrait is requested, show the same chibi character head-and-shoulders with the face clearly readable. When a room appears, draw an isometric cutaway interior from slightly above with two walls visible. When the Subject line asks for a single wardrobe layer, show only that layer and no person. Keep silhouettes simple and readable at very small size. Use one solid flat light-grey background (#E6E6E6), no floor, shadow or props, unless the Subject line says 'full-scene background'. No text, letters, numbers, logos, UI or watermark unless the Subject line explicitly requests the words HOUSE EDGE or a blank UI template. One subject only; no extra characters. Subject: an outfit-only wardrobe layer for the player template. Do NOT draw a person, head, face, hair or skin. Show ONLY a plain cream crew-neck T-shirt, blue jeans and white sneakers covering torso, arms, legs and feet in the template pose on an invisible template body, as if worn by the template figure in its idle pose with arms relaxed and feet together. No skin, no head, no visible hands or fingers, no logos or text on the clothes.
```

##### PLY-015 — “Erkek başlangıç kıyafeti 2 — şık başlangıç”

- **Dosya:** `chr_player_m_outfit_02.png`
- **Oran / hedef boyut:** 3:4 — en az 768×1024
- **Kullanım:** Karakter yaratma kıyafet katmanı (2 başlangıç kıyafeti × 2 cinsiyet uyumu).
- **Referanslar:** `style_sheet_v01.png` (STY-001) + REF-A + REF-B + REF-C + chr_player_f_body_base.png (hizalama şablonu)
- **Kabul:** Kıyafet, baz gövde üstüne konduğunda gövdeyi tam kaplamalı; ayakkabılar ayak konumuna oturmalı. Tam boy, kırpık yok; metin/rakam/harf/filigran yok; düz açık gri #E6E6E6 arka plan (şeffaflık verilirse o da kabul).
- **Prompt:**

```text
Flat-color 2.5D isometric PC tycoon game art set in a late-1980s fictional harbor city underground casino. Clean vector-like rounded shapes, flat color fills with only one simple cel-shadow tone, thin dark outline (#29202B), no gradients, no photorealism, no 3D-render look and no painterly texture. When a character appears, draw a chibi standing idle in 3/4 front view from slightly above: oversized round head about 45% of total height, small body, simple dot or minimal facial features, arms relaxed, full body centered with generous margin and nothing cropped. When a portrait is requested, show the same chibi character head-and-shoulders with the face clearly readable. When a room appears, draw an isometric cutaway interior from slightly above with two walls visible. When the Subject line asks for a single wardrobe layer, show only that layer and no person. Keep silhouettes simple and readable at very small size. Use one solid flat light-grey background (#E6E6E6), no floor, shadow or props, unless the Subject line says 'full-scene background'. No text, letters, numbers, logos, UI or watermark unless the Subject line explicitly requests the words HOUSE EDGE or a blank UI template. One subject only; no extra characters. Subject: an outfit-only wardrobe layer for the player template. Do NOT draw a person, head, face, hair or skin. Show ONLY a charcoal blazer over a white shirt with a small red tie, charcoal slacks and brown dress shoes covering torso, arms, legs and feet in the template pose on an invisible template body, as if worn by the template figure in its idle pose with arms relaxed and feet together. No skin, no head, no visible hands or fingers, no logos or text on the clothes.
```

##### PLY-016 — “Kadın başlangıç kıyafeti 1 — sokak”

- **Dosya:** `chr_player_f_outfit_01.png`
- **Oran / hedef boyut:** 3:4 — en az 768×1024
- **Kullanım:** Karakter yaratma kıyafet katmanı (2 başlangıç kıyafeti × 2 cinsiyet uyumu).
- **Referanslar:** `style_sheet_v01.png` (STY-001) + REF-A + REF-B + REF-C + chr_player_f_body_base.png (hizalama şablonu)
- **Kabul:** Kıyafet, baz gövde üstüne konduğunda gövdeyi tam kaplamalı; ayakkabılar ayak konumuna oturmalı. Tam boy, kırpık yok; metin/rakam/harf/filigran yok; düz açık gri #E6E6E6 arka plan (şeffaflık verilirse o da kabul).
- **Prompt:**

```text
Flat-color 2.5D isometric PC tycoon game art set in a late-1980s fictional harbor city underground casino. Clean vector-like rounded shapes, flat color fills with only one simple cel-shadow tone, thin dark outline (#29202B), no gradients, no photorealism, no 3D-render look and no painterly texture. When a character appears, draw a chibi standing idle in 3/4 front view from slightly above: oversized round head about 45% of total height, small body, simple dot or minimal facial features, arms relaxed, full body centered with generous margin and nothing cropped. When a portrait is requested, show the same chibi character head-and-shoulders with the face clearly readable. When a room appears, draw an isometric cutaway interior from slightly above with two walls visible. When the Subject line asks for a single wardrobe layer, show only that layer and no person. Keep silhouettes simple and readable at very small size. Use one solid flat light-grey background (#E6E6E6), no floor, shadow or props, unless the Subject line says 'full-scene background'. No text, letters, numbers, logos, UI or watermark unless the Subject line explicitly requests the words HOUSE EDGE or a blank UI template. One subject only; no extra characters. Subject: an outfit-only wardrobe layer for the player template. Do NOT draw a person, head, face, hair or skin. Show ONLY a rust-orange plain T-shirt, blue jeans and white sneakers covering torso, arms, legs and feet in the template pose on an invisible template body, as if worn by the template figure in its idle pose with arms relaxed and feet together. No skin, no head, no visible hands or fingers, no logos or text on the clothes.
```

##### PLY-017 — “Kadın başlangıç kıyafeti 2 — şık başlangıç”

- **Dosya:** `chr_player_f_outfit_02.png`
- **Oran / hedef boyut:** 3:4 — en az 768×1024
- **Kullanım:** Karakter yaratma kıyafet katmanı (2 başlangıç kıyafeti × 2 cinsiyet uyumu).
- **Referanslar:** `style_sheet_v01.png` (STY-001) + REF-A + REF-B + REF-C + chr_player_f_body_base.png (hizalama şablonu)
- **Kabul:** Kıyafet, baz gövde üstüne konduğunda gövdeyi tam kaplamalı; ayakkabılar ayak konumuna oturmalı. Tam boy, kırpık yok; metin/rakam/harf/filigran yok; düz açık gri #E6E6E6 arka plan (şeffaflık verilirse o da kabul).
- **Prompt:**

```text
Flat-color 2.5D isometric PC tycoon game art set in a late-1980s fictional harbor city underground casino. Clean vector-like rounded shapes, flat color fills with only one simple cel-shadow tone, thin dark outline (#29202B), no gradients, no photorealism, no 3D-render look and no painterly texture. When a character appears, draw a chibi standing idle in 3/4 front view from slightly above: oversized round head about 45% of total height, small body, simple dot or minimal facial features, arms relaxed, full body centered with generous margin and nothing cropped. When a portrait is requested, show the same chibi character head-and-shoulders with the face clearly readable. When a room appears, draw an isometric cutaway interior from slightly above with two walls visible. When the Subject line asks for a single wardrobe layer, show only that layer and no person. Keep silhouettes simple and readable at very small size. Use one solid flat light-grey background (#E6E6E6), no floor, shadow or props, unless the Subject line says 'full-scene background'. No text, letters, numbers, logos, UI or watermark unless the Subject line explicitly requests the words HOUSE EDGE or a blank UI template. One subject only; no extra characters. Subject: an outfit-only wardrobe layer for the player template. Do NOT draw a person, head, face, hair or skin. Show ONLY a plum blazer over a cream blouse, charcoal trousers and dark shoes covering torso, arms, legs and feet in the template pose on an invisible template body, as if worn by the template figure in its idle pose with arms relaxed and feet together. No skin, no head, no visible hands or fingers, no logos or text on the clothes.
```

#### Personel — Dalga 1 (D-05: barmen dahil)

##### STF-001 — “Krupiye”

- **Dosya:** `chr_staff_dealer_01.png`
- **Oran / hedef boyut:** 3:4 — en az 768×1024
- **Kullanım:** Dalga 1 personel tam boy sprite'ı; aday kartlarında ve mekân sahnesinde kullanılır.
- **Referanslar:** `style_sheet_v01.png` (STY-001) + REF-A + REF-B + REF-C
- **Kabul:** Rol kıyafetten okunmalı; eller boş, tam boy kırpıksız, diğer personelle aynı ölçek. Tam boy, kırpık yok; metin/rakam/harf/filigran yok; düz açık gri #E6E6E6 arka plan (şeffaflık verilirse o da kabul).
- **Prompt:**

```text
Flat-color 2.5D isometric PC tycoon game art set in a late-1980s fictional harbor city underground casino. Clean vector-like rounded shapes, flat color fills with only one simple cel-shadow tone, thin dark outline (#29202B), no gradients, no photorealism, no 3D-render look and no painterly texture. When a character appears, draw a chibi standing idle in 3/4 front view from slightly above: oversized round head about 45% of total height, small body, simple dot or minimal facial features, arms relaxed, full body centered with generous margin and nothing cropped. When a portrait is requested, show the same chibi character head-and-shoulders with the face clearly readable. When a room appears, draw an isometric cutaway interior from slightly above with two walls visible. When the Subject line asks for a single wardrobe layer, show only that layer and no person. Keep silhouettes simple and readable at very small size. Use one solid flat light-grey background (#E6E6E6), no floor, shadow or props, unless the Subject line says 'full-scene background'. No text, letters, numbers, logos, UI or watermark unless the Subject line explicitly requests the words HOUSE EDGE or a blank UI template. One subject only; no extra characters. Subject: one full-body chibi staff character standing idle, a chibi female casino dealer wearing a dark green vest over a white shirt with a small bow tie and black trousers, confident posture, empty hands. The outfit alone must tell the role at very small size. No held props, no furniture, no other characters.
```

##### STF-002 — “Güvenlik / fedai”

- **Dosya:** `chr_staff_security_01.png`
- **Oran / hedef boyut:** 3:4 — en az 768×1024
- **Kullanım:** Dalga 1 personel tam boy sprite'ı; aday kartlarında ve mekân sahnesinde kullanılır.
- **Referanslar:** `style_sheet_v01.png` (STY-001) + REF-A + REF-B + REF-C
- **Kabul:** Rol kıyafetten okunmalı; eller boş, tam boy kırpıksız, diğer personelle aynı ölçek. Tam boy, kırpık yok; metin/rakam/harf/filigran yok; düz açık gri #E6E6E6 arka plan (şeffaflık verilirse o da kabul).
- **Prompt:**

```text
Flat-color 2.5D isometric PC tycoon game art set in a late-1980s fictional harbor city underground casino. Clean vector-like rounded shapes, flat color fills with only one simple cel-shadow tone, thin dark outline (#29202B), no gradients, no photorealism, no 3D-render look and no painterly texture. When a character appears, draw a chibi standing idle in 3/4 front view from slightly above: oversized round head about 45% of total height, small body, simple dot or minimal facial features, arms relaxed, full body centered with generous margin and nothing cropped. When a portrait is requested, show the same chibi character head-and-shoulders with the face clearly readable. When a room appears, draw an isometric cutaway interior from slightly above with two walls visible. When the Subject line asks for a single wardrobe layer, show only that layer and no person. Keep silhouettes simple and readable at very small size. Use one solid flat light-grey background (#E6E6E6), no floor, shadow or props, unless the Subject line says 'full-scene background'. No text, letters, numbers, logos, UI or watermark unless the Subject line explicitly requests the words HOUSE EDGE or a blank UI template. One subject only; no extra characters. Subject: one full-body chibi staff character standing idle, a broad-shouldered chibi male bouncer wearing a plain black suit with dark sunglasses and a small earpiece, heavy calm stance, empty hands. The outfit alone must tell the role at very small size. No held props, no furniture, no other characters.
```

##### STF-003 — “Garson”

- **Dosya:** `chr_staff_waiter_01.png`
- **Oran / hedef boyut:** 3:4 — en az 768×1024
- **Kullanım:** Dalga 1 personel tam boy sprite'ı; aday kartlarında ve mekân sahnesinde kullanılır.
- **Referanslar:** `style_sheet_v01.png` (STY-001) + REF-A + REF-B + REF-C
- **Kabul:** Rol kıyafetten okunmalı; eller boş, tam boy kırpıksız, diğer personelle aynı ölçek. Tam boy, kırpık yok; metin/rakam/harf/filigran yok; düz açık gri #E6E6E6 arka plan (şeffaflık verilirse o da kabul).
- **Prompt:**

```text
Flat-color 2.5D isometric PC tycoon game art set in a late-1980s fictional harbor city underground casino. Clean vector-like rounded shapes, flat color fills with only one simple cel-shadow tone, thin dark outline (#29202B), no gradients, no photorealism, no 3D-render look and no painterly texture. When a character appears, draw a chibi standing idle in 3/4 front view from slightly above: oversized round head about 45% of total height, small body, simple dot or minimal facial features, arms relaxed, full body centered with generous margin and nothing cropped. When a portrait is requested, show the same chibi character head-and-shoulders with the face clearly readable. When a room appears, draw an isometric cutaway interior from slightly above with two walls visible. When the Subject line asks for a single wardrobe layer, show only that layer and no person. Keep silhouettes simple and readable at very small size. Use one solid flat light-grey background (#E6E6E6), no floor, shadow or props, unless the Subject line says 'full-scene background'. No text, letters, numbers, logos, UI or watermark unless the Subject line explicitly requests the words HOUSE EDGE or a blank UI template. One subject only; no extra characters. Subject: one full-body chibi staff character standing idle, a chibi male waiter wearing a white shirt, black apron and black trousers, neat side-parted hair, upright polite posture, empty hands and no tray. The outfit alone must tell the role at very small size. No held props, no furniture, no other characters.
```

##### STF-004 — “Teknisyen (baştan açık)”

- **Dosya:** `chr_staff_technician_01.png`
- **Oran / hedef boyut:** 3:4 — en az 768×1024
- **Kullanım:** Dalga 1 personel tam boy sprite'ı; aday kartlarında ve mekân sahnesinde kullanılır.
- **Referanslar:** `style_sheet_v01.png` (STY-001) + REF-A + REF-B + REF-C
- **Kabul:** Rol kıyafetten okunmalı; eller boş, tam boy kırpıksız, diğer personelle aynı ölçek. Tam boy, kırpık yok; metin/rakam/harf/filigran yok; düz açık gri #E6E6E6 arka plan (şeffaflık verilirse o da kabul).
- **Prompt:**

```text
Flat-color 2.5D isometric PC tycoon game art set in a late-1980s fictional harbor city underground casino. Clean vector-like rounded shapes, flat color fills with only one simple cel-shadow tone, thin dark outline (#29202B), no gradients, no photorealism, no 3D-render look and no painterly texture. When a character appears, draw a chibi standing idle in 3/4 front view from slightly above: oversized round head about 45% of total height, small body, simple dot or minimal facial features, arms relaxed, full body centered with generous margin and nothing cropped. When a portrait is requested, show the same chibi character head-and-shoulders with the face clearly readable. When a room appears, draw an isometric cutaway interior from slightly above with two walls visible. When the Subject line asks for a single wardrobe layer, show only that layer and no person. Keep silhouettes simple and readable at very small size. Use one solid flat light-grey background (#E6E6E6), no floor, shadow or props, unless the Subject line says 'full-scene background'. No text, letters, numbers, logos, UI or watermark unless the Subject line explicitly requests the words HOUSE EDGE or a blank UI template. One subject only; no extra characters. Subject: one full-body chibi staff character standing idle, a chibi female technician wearing teal overalls over a grey T-shirt with an empty tool belt and her hair in a neat bun, empty hands and no tools. The outfit alone must tell the role at very small size. No held props, no furniture, no other characters.
```

##### STF-005 — “Barmen”

- **Dosya:** `chr_staff_bartender_01.png`
- **Oran / hedef boyut:** 3:4 — en az 768×1024
- **Kullanım:** Dalga 1 personel tam boy sprite'ı; aday kartlarında ve mekân sahnesinde kullanılır.
- **Referanslar:** `style_sheet_v01.png` (STY-001) + REF-A + REF-B + REF-C
- **Kabul:** Rol kıyafetten okunmalı; eller boş, tam boy kırpıksız, diğer personelle aynı ölçek. Tam boy, kırpık yok; metin/rakam/harf/filigran yok; düz açık gri #E6E6E6 arka plan (şeffaflık verilirse o da kabul).
- **Prompt:**

```text
Flat-color 2.5D isometric PC tycoon game art set in a late-1980s fictional harbor city underground casino. Clean vector-like rounded shapes, flat color fills with only one simple cel-shadow tone, thin dark outline (#29202B), no gradients, no photorealism, no 3D-render look and no painterly texture. When a character appears, draw a chibi standing idle in 3/4 front view from slightly above: oversized round head about 45% of total height, small body, simple dot or minimal facial features, arms relaxed, full body centered with generous margin and nothing cropped. When a portrait is requested, show the same chibi character head-and-shoulders with the face clearly readable. When a room appears, draw an isometric cutaway interior from slightly above with two walls visible. When the Subject line asks for a single wardrobe layer, show only that layer and no person. Keep silhouettes simple and readable at very small size. Use one solid flat light-grey background (#E6E6E6), no floor, shadow or props, unless the Subject line says 'full-scene background'. No text, letters, numbers, logos, UI or watermark unless the Subject line explicitly requests the words HOUSE EDGE or a blank UI template. One subject only; no extra characters. Subject: one full-body chibi staff character standing idle, a chibi male bartender wearing a dress shirt with rolled-up sleeves, a dark vest and a short apron, a small moustache, empty hands and no bottle or glass. The outfit alone must tell the role at very small size. No held props, no furniture, no other characters.
```

#### Müşteri arşetipleri (6)

##### CST-001 — “Mahalle esnafı”

- **Dosya:** `chr_customer_shopkeeper_01.png`
- **Oran / hedef boyut:** 3:4 — en az 768×1024
- **Kullanım:** Müşteri arşetipi tam boy sprite'ı (MASTER arşetip tablosu); mekân sahnesinde ve arşetip ikonları yerine kullanılır.
- **Referanslar:** `style_sheet_v01.png` (STY-001) + REF-A + REF-B + REF-C
- **Kabul:** Arşetip siluet/kıyafetten ayırt edilebilmeli; ölçek personel sprite'larıyla aynı. Tam boy, kırpık yok; metin/rakam/harf/filigran yok; düz açık gri #E6E6E6 arka plan (şeffaflık verilirse o da kabul).
- **Prompt:**

```text
Flat-color 2.5D isometric PC tycoon game art set in a late-1980s fictional harbor city underground casino. Clean vector-like rounded shapes, flat color fills with only one simple cel-shadow tone, thin dark outline (#29202B), no gradients, no photorealism, no 3D-render look and no painterly texture. When a character appears, draw a chibi standing idle in 3/4 front view from slightly above: oversized round head about 45% of total height, small body, simple dot or minimal facial features, arms relaxed, full body centered with generous margin and nothing cropped. When a portrait is requested, show the same chibi character head-and-shoulders with the face clearly readable. When a room appears, draw an isometric cutaway interior from slightly above with two walls visible. When the Subject line asks for a single wardrobe layer, show only that layer and no person. Keep silhouettes simple and readable at very small size. Use one solid flat light-grey background (#E6E6E6), no floor, shadow or props, unless the Subject line says 'full-scene background'. No text, letters, numbers, logos, UI or watermark unless the Subject line explicitly requests the words HOUSE EDGE or a blank UI template. One subject only; no extra characters. Subject: one full-body chibi customer character standing idle, a middle-aged neighborhood shopkeeper wearing a flat cap, a cardigan over a shirt and an apron tied at the waist, kind tired expression, empty hands. The silhouette and clothing alone must identify the archetype at very small size. No held props except the explicitly worn items described, no other characters.
```

##### CST-002 — “Acemi / turist”

- **Dosya:** `chr_customer_tourist_01.png`
- **Oran / hedef boyut:** 3:4 — en az 768×1024
- **Kullanım:** Müşteri arşetipi tam boy sprite'ı (MASTER arşetip tablosu); mekân sahnesinde ve arşetip ikonları yerine kullanılır.
- **Referanslar:** `style_sheet_v01.png` (STY-001) + REF-A + REF-B + REF-C
- **Kabul:** Arşetip siluet/kıyafetten ayırt edilebilmeli; ölçek personel sprite'larıyla aynı. Tam boy, kırpık yok; metin/rakam/harf/filigran yok; düz açık gri #E6E6E6 arka plan (şeffaflık verilirse o da kabul).
- **Prompt:**

```text
Flat-color 2.5D isometric PC tycoon game art set in a late-1980s fictional harbor city underground casino. Clean vector-like rounded shapes, flat color fills with only one simple cel-shadow tone, thin dark outline (#29202B), no gradients, no photorealism, no 3D-render look and no painterly texture. When a character appears, draw a chibi standing idle in 3/4 front view from slightly above: oversized round head about 45% of total height, small body, simple dot or minimal facial features, arms relaxed, full body centered with generous margin and nothing cropped. When a portrait is requested, show the same chibi character head-and-shoulders with the face clearly readable. When a room appears, draw an isometric cutaway interior from slightly above with two walls visible. When the Subject line asks for a single wardrobe layer, show only that layer and no person. Keep silhouettes simple and readable at very small size. Use one solid flat light-grey background (#E6E6E6), no floor, shadow or props, unless the Subject line says 'full-scene background'. No text, letters, numbers, logos, UI or watermark unless the Subject line explicitly requests the words HOUSE EDGE or a blank UI template. One subject only; no extra characters. Subject: one full-body chibi customer character standing idle, a young tourist wearing a loud short-sleeve patterned shirt with no text, a cap and a small camera hanging on a neck strap, curious wide-eyed expression, empty hands. The silhouette and clothing alone must identify the archetype at very small size. No held props except the explicitly worn items described, no other characters.
```

##### CST-003 — “Kumarbaz”

- **Dosya:** `chr_customer_gambler_01.png`
- **Oran / hedef boyut:** 3:4 — en az 768×1024
- **Kullanım:** Müşteri arşetipi tam boy sprite'ı (MASTER arşetip tablosu); mekân sahnesinde ve arşetip ikonları yerine kullanılır.
- **Referanslar:** `style_sheet_v01.png` (STY-001) + REF-A + REF-B + REF-C
- **Kabul:** Arşetip siluet/kıyafetten ayırt edilebilmeli; ölçek personel sprite'larıyla aynı. Tam boy, kırpık yok; metin/rakam/harf/filigran yok; düz açık gri #E6E6E6 arka plan (şeffaflık verilirse o da kabul).
- **Prompt:**

```text
Flat-color 2.5D isometric PC tycoon game art set in a late-1980s fictional harbor city underground casino. Clean vector-like rounded shapes, flat color fills with only one simple cel-shadow tone, thin dark outline (#29202B), no gradients, no photorealism, no 3D-render look and no painterly texture. When a character appears, draw a chibi standing idle in 3/4 front view from slightly above: oversized round head about 45% of total height, small body, simple dot or minimal facial features, arms relaxed, full body centered with generous margin and nothing cropped. When a portrait is requested, show the same chibi character head-and-shoulders with the face clearly readable. When a room appears, draw an isometric cutaway interior from slightly above with two walls visible. When the Subject line asks for a single wardrobe layer, show only that layer and no person. Keep silhouettes simple and readable at very small size. Use one solid flat light-grey background (#E6E6E6), no floor, shadow or props, unless the Subject line says 'full-scene background'. No text, letters, numbers, logos, UI or watermark unless the Subject line explicitly requests the words HOUSE EDGE or a blank UI template. One subject only; no extra characters. Subject: one full-body chibi customer character standing idle, a wiry gambler wearing an open worn leather jacket over a plain T-shirt, tousled hair and an intense hopeful grin, empty hands. The silhouette and clothing alone must identify the archetype at very small size. No held props except the explicitly worn items described, no other characters.
```

##### CST-004 — “Hileci”

- **Dosya:** `chr_customer_cheat_01.png`
- **Oran / hedef boyut:** 3:4 — en az 768×1024
- **Kullanım:** Müşteri arşetipi tam boy sprite'ı (MASTER arşetip tablosu); mekân sahnesinde ve arşetip ikonları yerine kullanılır.
- **Referanslar:** `style_sheet_v01.png` (STY-001) + REF-A + REF-B + REF-C
- **Kabul:** Arşetip siluet/kıyafetten ayırt edilebilmeli; ölçek personel sprite'larıyla aynı. Tam boy, kırpık yok; metin/rakam/harf/filigran yok; düz açık gri #E6E6E6 arka plan (şeffaflık verilirse o da kabul).
- **Prompt:**

```text
Flat-color 2.5D isometric PC tycoon game art set in a late-1980s fictional harbor city underground casino. Clean vector-like rounded shapes, flat color fills with only one simple cel-shadow tone, thin dark outline (#29202B), no gradients, no photorealism, no 3D-render look and no painterly texture. When a character appears, draw a chibi standing idle in 3/4 front view from slightly above: oversized round head about 45% of total height, small body, simple dot or minimal facial features, arms relaxed, full body centered with generous margin and nothing cropped. When a portrait is requested, show the same chibi character head-and-shoulders with the face clearly readable. When a room appears, draw an isometric cutaway interior from slightly above with two walls visible. When the Subject line asks for a single wardrobe layer, show only that layer and no person. Keep silhouettes simple and readable at very small size. Use one solid flat light-grey background (#E6E6E6), no floor, shadow or props, unless the Subject line says 'full-scene background'. No text, letters, numbers, logos, UI or watermark unless the Subject line explicitly requests the words HOUSE EDGE or a blank UI template. One subject only; no extra characters. Subject: one full-body chibi customer character standing idle, a shifty cheat wearing a dark hoodie with the hood down and a cap pulled low, nervous sideways glance, both thumbs hooked in his hoodie pocket, no cards or props in hand. The silhouette and clothing alone must identify the archetype at very small size. No held props except the explicitly worn items described, no other characters.
```

##### CST-005 — “Sivil polis”

- **Dosya:** `chr_customer_undercover_01.png`
- **Oran / hedef boyut:** 3:4 — en az 768×1024
- **Kullanım:** Müşteri arşetipi tam boy sprite'ı (MASTER arşetip tablosu); mekân sahnesinde ve arşetip ikonları yerine kullanılır.
- **Referanslar:** `style_sheet_v01.png` (STY-001) + REF-A + REF-B + REF-C
- **Kabul:** Arşetip siluet/kıyafetten ayırt edilebilmeli; ölçek personel sprite'larıyla aynı. Tam boy, kırpık yok; metin/rakam/harf/filigran yok; düz açık gri #E6E6E6 arka plan (şeffaflık verilirse o da kabul).
- **Prompt:**

```text
Flat-color 2.5D isometric PC tycoon game art set in a late-1980s fictional harbor city underground casino. Clean vector-like rounded shapes, flat color fills with only one simple cel-shadow tone, thin dark outline (#29202B), no gradients, no photorealism, no 3D-render look and no painterly texture. When a character appears, draw a chibi standing idle in 3/4 front view from slightly above: oversized round head about 45% of total height, small body, simple dot or minimal facial features, arms relaxed, full body centered with generous margin and nothing cropped. When a portrait is requested, show the same chibi character head-and-shoulders with the face clearly readable. When a room appears, draw an isometric cutaway interior from slightly above with two walls visible. When the Subject line asks for a single wardrobe layer, show only that layer and no person. Keep silhouettes simple and readable at very small size. Use one solid flat light-grey background (#E6E6E6), no floor, shadow or props, unless the Subject line says 'full-scene background'. No text, letters, numbers, logos, UI or watermark unless the Subject line explicitly requests the words HOUSE EDGE or a blank UI template. One subject only; no extra characters. Subject: one full-body chibi customer character standing idle, an undercover police officer in plain clothes wearing a dark plain jacket, a discreet earpiece and a small badge mostly hidden clipped at the belt, watchful neutral expression, empty hands, absolutely no uniform, cap or visible police clothing. The silhouette and clothing alone must identify the archetype at very small size. No held props except the explicitly worn items described, no other characters.
```

##### CST-006 — “Balina”

- **Dosya:** `chr_customer_whale_01.png`
- **Oran / hedef boyut:** 3:4 — en az 768×1024
- **Kullanım:** Müşteri arşetipi tam boy sprite'ı (MASTER arşetip tablosu); mekân sahnesinde ve arşetip ikonları yerine kullanılır.
- **Referanslar:** `style_sheet_v01.png` (STY-001) + REF-A + REF-B + REF-C
- **Kabul:** Arşetip siluet/kıyafetten ayırt edilebilmeli; ölçek personel sprite'larıyla aynı. Tam boy, kırpık yok; metin/rakam/harf/filigran yok; düz açık gri #E6E6E6 arka plan (şeffaflık verilirse o da kabul).
- **Prompt:**

```text
Flat-color 2.5D isometric PC tycoon game art set in a late-1980s fictional harbor city underground casino. Clean vector-like rounded shapes, flat color fills with only one simple cel-shadow tone, thin dark outline (#29202B), no gradients, no photorealism, no 3D-render look and no painterly texture. When a character appears, draw a chibi standing idle in 3/4 front view from slightly above: oversized round head about 45% of total height, small body, simple dot or minimal facial features, arms relaxed, full body centered with generous margin and nothing cropped. When a portrait is requested, show the same chibi character head-and-shoulders with the face clearly readable. When a room appears, draw an isometric cutaway interior from slightly above with two walls visible. When the Subject line asks for a single wardrobe layer, show only that layer and no person. Keep silhouettes simple and readable at very small size. Use one solid flat light-grey background (#E6E6E6), no floor, shadow or props, unless the Subject line says 'full-scene background'. No text, letters, numbers, logos, UI or watermark unless the Subject line explicitly requests the words HOUSE EDGE or a blank UI template. One subject only; no extra characters. Subject: one full-body chibi customer character standing idle, an elegant wealthy whale customer wearing a perfectly tailored dark suit with a gold tie and pocket square, slicked hair, calm confident expression, polished black shoes, empty hands. The silhouette and clothing alone must identify the archetype at very small size. No held props except the explicitly worn items described, no other characters.
```

#### Tekrar eden karakter — Kara Necmi (Dalga 1)

##### POR-001 — “Kara Necmi portresi — yol gösterici (ana kimlik)”

- **Dosya:** `chr_kara_necmi_portrait_neutral.png`
- **Oran / hedef boyut:** 3:4 — en az 768×1024
- **Kullanım:** Öğretici ve sokak olaylarında portre alanı. Tanıtıcı/ana portre. 2 ve 3. ifadeler bu görsel referans alınarak üretilir, önce bu onaylanmalı.
- **Referanslar:** `style_sheet_v01.png` (STY-001) + REF-A + REF-B + REF-C
- **Kabul:** Üç portrede aynı yüz/yaş/sakal/şapka; ifade farkı sadece kaş/ağızda. Tam boy, kırpık yok; metin/rakam/harf/filigran yok; düz açık gri #E6E6E6 arka plan (şeffaflık verilirse o da kabul).
- **Prompt:**

```text
Flat-color 2.5D isometric PC tycoon game art set in a late-1980s fictional harbor city underground casino. Clean vector-like rounded shapes, flat color fills with only one simple cel-shadow tone, thin dark outline (#29202B), no gradients, no photorealism, no 3D-render look and no painterly texture. When a character appears, draw a chibi standing idle in 3/4 front view from slightly above: oversized round head about 45% of total height, small body, simple dot or minimal facial features, arms relaxed, full body centered with generous margin and nothing cropped. When a portrait is requested, show the same chibi character head-and-shoulders with the face clearly readable. When a room appears, draw an isometric cutaway interior from slightly above with two walls visible. When the Subject line asks for a single wardrobe layer, show only that layer and no person. Keep silhouettes simple and readable at very small size. Use one solid flat light-grey background (#E6E6E6), no floor, shadow or props, unless the Subject line says 'full-scene background'. No text, letters, numbers, logos, UI or watermark unless the Subject line explicitly requests the words HOUSE EDGE or a blank UI template. One subject only; no extra characters. Subject: head-and-shoulders portrait of an elderly street-gambling mentor in his late sixties: flat cap, short grey stubble beard, weathered kind face with deep smile lines, a worn jacket over a scarf, warm knowing neutral-friendly smile, looking at the viewer. Face large and readable, shoulders at the bottom edge, nothing cropped at the top of the head. No props, no text, no other characters.
```

##### POR-002 — “Kara Necmi portresi — ciddi uyarı”

- **Dosya:** `chr_kara_necmi_portrait_serious.png`
- **Oran / hedef boyut:** 3:4 — en az 768×1024
- **Kullanım:** Öğretici ve sokak olaylarında portre alanı. Hile yakalanma/uyarı anlarında olay kartı portresi. Kimlik referansı POR-001 çıktısıdır.
- **Referanslar:** `style_sheet_v01.png` (STY-001) + REF-A + REF-B + REF-C + chr_kara_necmi_portrait_neutral.png (kimlik referansı)
- **Kabul:** Üç portrede aynı yüz/yaş/sakal/şapka; ifade farkı sadece kaş/ağızda. Tam boy, kırpık yok; metin/rakam/harf/filigran yok; düz açık gri #E6E6E6 arka plan (şeffaflık verilirse o da kabul).
- **Prompt:**

```text
Flat-color 2.5D isometric PC tycoon game art set in a late-1980s fictional harbor city underground casino. Clean vector-like rounded shapes, flat color fills with only one simple cel-shadow tone, thin dark outline (#29202B), no gradients, no photorealism, no 3D-render look and no painterly texture. When a character appears, draw a chibi standing idle in 3/4 front view from slightly above: oversized round head about 45% of total height, small body, simple dot or minimal facial features, arms relaxed, full body centered with generous margin and nothing cropped. When a portrait is requested, show the same chibi character head-and-shoulders with the face clearly readable. When a room appears, draw an isometric cutaway interior from slightly above with two walls visible. When the Subject line asks for a single wardrobe layer, show only that layer and no person. Keep silhouettes simple and readable at very small size. Use one solid flat light-grey background (#E6E6E6), no floor, shadow or props, unless the Subject line says 'full-scene background'. No text, letters, numbers, logos, UI or watermark unless the Subject line explicitly requests the words HOUSE EDGE or a blank UI template. One subject only; no extra characters. Subject: head-and-shoulders portrait of the exact same elderly mentor as the reference image (same face, flat cap, grey stubble beard, jacket and scarf): furrowed brows, stern warning expression, mouth a straight firm line, looking at the viewer. Face large and readable, shoulders at the bottom edge, nothing cropped at the top of the head. No props, no text, no other characters.
```

##### POR-003 — “Kara Necmi portresi — takılma/gülme”

- **Dosya:** `chr_kara_necmi_portrait_teasing.png`
- **Oran / hedef boyut:** 3:4 — en az 768×1024
- **Kullanım:** Öğretici ve sokak olaylarında portre alanı. Şaka/ders anlarında olay kartı portresi. Kimlik referansı POR-001 çıktısıdır.
- **Referanslar:** `style_sheet_v01.png` (STY-001) + REF-A + REF-B + REF-C + chr_kara_necmi_portrait_neutral.png (kimlik referansı)
- **Kabul:** Üç portrede aynı yüz/yaş/sakal/şapka; ifade farkı sadece kaş/ağızda. Tam boy, kırpık yok; metin/rakam/harf/filigran yok; düz açık gri #E6E6E6 arka plan (şeffaflık verilirse o da kabul).
- **Prompt:**

```text
Flat-color 2.5D isometric PC tycoon game art set in a late-1980s fictional harbor city underground casino. Clean vector-like rounded shapes, flat color fills with only one simple cel-shadow tone, thin dark outline (#29202B), no gradients, no photorealism, no 3D-render look and no painterly texture. When a character appears, draw a chibi standing idle in 3/4 front view from slightly above: oversized round head about 45% of total height, small body, simple dot or minimal facial features, arms relaxed, full body centered with generous margin and nothing cropped. When a portrait is requested, show the same chibi character head-and-shoulders with the face clearly readable. When a room appears, draw an isometric cutaway interior from slightly above with two walls visible. When the Subject line asks for a single wardrobe layer, show only that layer and no person. Keep silhouettes simple and readable at very small size. Use one solid flat light-grey background (#E6E6E6), no floor, shadow or props, unless the Subject line says 'full-scene background'. No text, letters, numbers, logos, UI or watermark unless the Subject line explicitly requests the words HOUSE EDGE or a blank UI template. One subject only; no extra characters. Subject: head-and-shoulders portrait of the exact same elderly mentor as the reference image (same face, flat cap, grey stubble beard, jacket and scarf): mischievous grin, one eyebrow raised, head tilted very slightly, looking at the viewer. Face large and readable, shoulders at the bottom edge, nothing cropped at the top of the head. No props, no text, no other characters.
```

#### Ekran ve mekân görselleri — Dalga 1

##### SCR-001 — “Ana menü / yükleme illüstrasyonu”

- **Dosya:** `bg_menu_main.png`
- **Oran / hedef boyut:** 16:9 — en az 1920×1080
- **Kullanım:** Ana menü arka planı ve yükleme ekranı aynı görseli kullanır; logo katmanı Unity'de üstüne biner.
- **Referanslar:** `style_sheet_v01.png` (STY-001) + REF-A + REF-B + REF-C + WhatsApp Image 2026-12-11 at 19.11.44.jpeg (dış cephe/sokak ölçeği)
- **Kabul:** Üst üçte bir koyu ve boş (logo alanı); soğuk sokak / sıcak kapı karşıtlığı belirgin; tabelalarda harf/uydurma yazı yok; metin yok.
- **Prompt:**

```text
Flat-color 2.5D isometric PC tycoon game art set in a late-1980s fictional harbor city underground casino. Clean vector-like rounded shapes, flat color fills with only one simple cel-shadow tone, thin dark outline (#29202B), no gradients, no photorealism, no 3D-render look and no painterly texture. When a character appears, draw a chibi standing idle in 3/4 front view from slightly above: oversized round head about 45% of total height, small body, simple dot or minimal facial features, arms relaxed, full body centered with generous margin and nothing cropped. When a portrait is requested, show the same chibi character head-and-shoulders with the face clearly readable. When a room appears, draw an isometric cutaway interior from slightly above with two walls visible. When the Subject line asks for a single wardrobe layer, show only that layer and no person. Keep silhouettes simple and readable at very small size. Use one solid flat light-grey background (#E6E6E6), no floor, shadow or props, unless the Subject line says 'full-scene background'. No text, letters, numbers, logos, UI or watermark unless the Subject line explicitly requests the words HOUSE EDGE or a blank UI template. One subject only; no extra characters. Subject: full-scene background, a cinematic isometric night street corner in a fictional late-1980s harbor city viewed from slightly above: a shabby two-storey brick building along the back edge with one doorway glowing warm yellow, a small chibi player silhouetted in the left foreground holding up a glowing key toward the doorway, one elderly mentor silhouette watching nearby, cold blue-grey misty street and cobblestones contrasting the warm doorway light, one tiny distant police car with red-blue lights far down the right side of the street, all sign boards completely blank with no letters, and a large dark uncluttered sky in the upper third reserved for a logo overlay. No text, UI or watermark anywhere.
```

##### LOG-001 — “Logo — HOUSE EDGE”

- **Dosya:** `logo_house_edge.png`
- **Oran / hedef boyut:** 16:9 — en az 1920×1080 (canvas)
- **Kullanım:** Ana menü logosu; Unity'de SCR-001 üstüne ortalanır. Bu istekte harf dizgisi (HOUSE EDGE) görselin kendisindedir; bunun dışındaki tüm dinamik metinler oyunda TMP ile yazılır.
- **Referanslar:** `style_sheet_v01.png` (STY-001) + REF-A + REF-B + REF-C
- **Kabul:** Yazım denetimi: HOUSE␣EDGE harf harf doğru, ekstra kelime/rakam yok; kenarlarda kırpma için boşluk var.
- **Prompt:**

```text
Flat-color 2.5D isometric PC tycoon game art set in a late-1980s fictional harbor city underground casino. Clean vector-like rounded shapes, flat color fills with only one simple cel-shadow tone, thin dark outline (#29202B), no gradients, no photorealism, no 3D-render look and no painterly texture. When a character appears, draw a chibi standing idle in 3/4 front view from slightly above: oversized round head about 45% of total height, small body, simple dot or minimal facial features, arms relaxed, full body centered with generous margin and nothing cropped. When a portrait is requested, show the same chibi character head-and-shoulders with the face clearly readable. When a room appears, draw an isometric cutaway interior from slightly above with two walls visible. When the Subject line asks for a single wardrobe layer, show only that layer and no person. Keep silhouettes simple and readable at very small size. Use one solid flat light-grey background (#E6E6E6), no floor, shadow or props, unless the Subject line says 'full-scene background'. No text, letters, numbers, logos, UI or watermark unless the Subject line explicitly requests the words HOUSE EDGE or a blank UI template. One subject only; no extra characters. Subject: a single wide horizontal logo lockup centered on the grey background with wide empty margins: the exact words HOUSE EDGE in large bold retro casino lettering, flat gold letters with a thin dark outline and a subtle purple neon glow stroke underneath, one small diamond suit symbol on each side of the words, absolutely no other words, numbers, tagline, emblem or characters. The spelling must be exactly H-O-U-S-E, one space, E-D-G-E.
```

##### BGD-001 — “1. basamak oda — harap hali”

- **Dosya:** `bgd_tier1_room_ruined.png`
- **Oran / hedef boyut:** 16:9 — en az 1920×1080
- **Kullanım:** 1. basamak mekânın devralındığı andaki boş oda zemini; eşya sprite'ları (Blender) bunun üstüne yerleşir. Çöp yığınları oyun mantığıyla ayrı katman olarak gelir, bu arka plana çizilmez.
- **Referanslar:** `style_sheet_v01.png` (STY-001) + REF-A + REF-B + REF-C + WhatsApp Image 2026-12-11 at 19.11.43 (1).jpeg (harap oda düzeni)
- **Kabul:** Zemin tamamen boş (ızgara üstüne eşya konacak); pencere tahtalı, duvar çatlak; insan/eşya/metin yok; karenin tamamı sahne.
- **Prompt:**

```text
Flat-color 2.5D isometric PC tycoon game art set in a late-1980s fictional harbor city underground casino. Clean vector-like rounded shapes, flat color fills with only one simple cel-shadow tone, thin dark outline (#29202B), no gradients, no photorealism, no 3D-render look and no painterly texture. When a character appears, draw a chibi standing idle in 3/4 front view from slightly above: oversized round head about 45% of total height, small body, simple dot or minimal facial features, arms relaxed, full body centered with generous margin and nothing cropped. When a portrait is requested, show the same chibi character head-and-shoulders with the face clearly readable. When a room appears, draw an isometric cutaway interior from slightly above with two walls visible. When the Subject line asks for a single wardrobe layer, show only that layer and no person. Keep silhouettes simple and readable at very small size. Use one solid flat light-grey background (#E6E6E6), no floor, shadow or props, unless the Subject line says 'full-scene background'. No text, letters, numbers, logos, UI or watermark unless the Subject line explicitly requests the words HOUSE EDGE or a blank UI template. One subject only; no extra characters. Subject: full-scene background, an empty isometric cutaway back-room interior viewed from slightly above with two walls visible. Fixed layout: cracked cream plaster walls, one boarded-up window on the left wall, one simple doorway in the back wall, worn brown square tile floor in simple large isometric rows extending to the front cut edge, one bare yellow bulb hanging from the ceiling as the only light source, peeling paint and a water stain on the wall. The entire floor must be completely empty. No furniture, people, junk piles, props, text or signs of any kind.
```

##### BGD-002 — “1. basamak oda — tadilatlı hali”

- **Dosya:** `bgd_tier1_room_renovated.png`
- **Oran / hedef boyut:** 16:9 — en az 1920×1080
- **Kullanım:** Temizlik/tadilat sonrası aynı oda; BGD-001 ile aynı kamera/düzen sayesinde geçişler çakışır.
- **Referanslar:** `style_sheet_v01.png` (STY-001) + REF-A + REF-B + REF-C + WhatsApp Image 2026-12-11 at 19.11.43 (1).jpeg (oda düzeni), bgd_tier1_room_ruined.png (aynı düzen şablonu)
- **Kabul:** BGD-001 ile kamera/duvar/kapı konumu birebir aynı olmalı; fark sadece temizlik/boya/ışık durumu; zemin boş.
- **Prompt:**

```text
Flat-color 2.5D isometric PC tycoon game art set in a late-1980s fictional harbor city underground casino. Clean vector-like rounded shapes, flat color fills with only one simple cel-shadow tone, thin dark outline (#29202B), no gradients, no photorealism, no 3D-render look and no painterly texture. When a character appears, draw a chibi standing idle in 3/4 front view from slightly above: oversized round head about 45% of total height, small body, simple dot or minimal facial features, arms relaxed, full body centered with generous margin and nothing cropped. When a portrait is requested, show the same chibi character head-and-shoulders with the face clearly readable. When a room appears, draw an isometric cutaway interior from slightly above with two walls visible. When the Subject line asks for a single wardrobe layer, show only that layer and no person. Keep silhouettes simple and readable at very small size. Use one solid flat light-grey background (#E6E6E6), no floor, shadow or props, unless the Subject line says 'full-scene background'. No text, letters, numbers, logos, UI or watermark unless the Subject line explicitly requests the words HOUSE EDGE or a blank UI template. One subject only; no extra characters. Subject: full-scene background, the exact same empty isometric cutaway back-room interior with the exact same camera angle, wall shapes, doorway position and floor tile layout as the ruined-room reference image, now renovated: clean fresh cream walls with warm wood wainscoting, one clean window with a plain curtain in the same window position, tidy worn-brown tiles, two working warm yellow hanging bulbs, cozy clean warm light. The entire floor must be completely empty. No furniture, people, props, plants, pictures, text or signs of any kind.
```

##### BGD-003 — “Sokak sahnesi arka planı”

- **Dosya:** `bgd_street_corner.png`
- **Oran / hedef boyut:** 16:9 — en az 1920×1080
- **Kullanım:** Sokak oyunları sahnesinin statik arka planı; karakterler ve sokak oyunu eşyaları (Blender/sprite) üstüne biner.
- **Referanslar:** `style_sheet_v01.png` (STY-001) + REF-A + REF-B + REF-C
- **Kabul:** Merkez kaldırım tamamen boş; soğuk mavi-gri palet; insan/araç/metin yok; bina cephesi statik dekor olarak kabul edilir.
- **Prompt:**

```text
Flat-color 2.5D isometric PC tycoon game art set in a late-1980s fictional harbor city underground casino. Clean vector-like rounded shapes, flat color fills with only one simple cel-shadow tone, thin dark outline (#29202B), no gradients, no photorealism, no 3D-render look and no painterly texture. When a character appears, draw a chibi standing idle in 3/4 front view from slightly above: oversized round head about 45% of total height, small body, simple dot or minimal facial features, arms relaxed, full body centered with generous margin and nothing cropped. When a portrait is requested, show the same chibi character head-and-shoulders with the face clearly readable. When a room appears, draw an isometric cutaway interior from slightly above with two walls visible. When the Subject line asks for a single wardrobe layer, show only that layer and no person. Keep silhouettes simple and readable at very small size. Use one solid flat light-grey background (#E6E6E6), no floor, shadow or props, unless the Subject line says 'full-scene background'. No text, letters, numbers, logos, UI or watermark unless the Subject line explicitly requests the words HOUSE EDGE or a blank UI template. One subject only; no extra characters. Subject: full-scene background, an empty isometric street-corner diorama at night viewed from slightly above in a cold blue-grey palette: a shabby two-storey brick building facade along the back edge with blank dark windows and dark doorways, cracked pavement sidewalk and cobbled road in the foreground, one warm street lamp as static scenery, dark blue misty void beyond the diorama edges. The central pavement area must be completely empty for characters and street games. No people, vehicles, furniture, playable props, signs with text or UI.
```

### Batch 2 — yapay zekâ istekleri (37 görsel)

#### Personel — Dalga 2 (kalan roller)

##### STF-006 — “Temizlikçi”

- **Dosya:** `chr_staff_cleaner_01.png`
- **Oran / hedef boyut:** 3:4 — en az 768×1024
- **Kullanım:** Dalga 2 personel tam boy sprite'ı; aday kartları ve mekân sahnesinde kullanılır.
- **Referanslar:** `style_sheet_v01.png` (STY-001) + REF-A + REF-B + REF-C
- **Kabul:** Rol kıyafetten okunmalı; tam boy kırpıksız, önceki personelle aynı ölçek. Tam boy, kırpık yok; metin/rakam/harf/filigran yok; düz açık gri #E6E6E6 arka plan (şeffaflık verilirse o da kabul).
- **Prompt:**

```text
Flat-color 2.5D isometric PC tycoon game art set in a late-1980s fictional harbor city underground casino. Clean vector-like rounded shapes, flat color fills with only one simple cel-shadow tone, thin dark outline (#29202B), no gradients, no photorealism, no 3D-render look and no painterly texture. When a character appears, draw a chibi standing idle in 3/4 front view from slightly above: oversized round head about 45% of total height, small body, simple dot or minimal facial features, arms relaxed, full body centered with generous margin and nothing cropped. When a portrait is requested, show the same chibi character head-and-shoulders with the face clearly readable. When a room appears, draw an isometric cutaway interior from slightly above with two walls visible. When the Subject line asks for a single wardrobe layer, show only that layer and no person. Keep silhouettes simple and readable at very small size. Use one solid flat light-grey background (#E6E6E6), no floor, shadow or props, unless the Subject line says 'full-scene background'. No text, letters, numbers, logos, UI or watermark unless the Subject line explicitly requests the words HOUSE EDGE or a blank UI template. One subject only; no extra characters. Subject: one full-body chibi staff character standing idle, a chibi male janitor wearing grey-blue overalls and a matching cap with a cleaning cloth tucked at the belt, tired good-natured expression, empty hands and no mop or broom. The outfit alone must tell the role at very small size. No held props, no furniture, no other characters.
```

##### STF-007 — “Kapı görevlisi”

- **Dosya:** `chr_staff_doorkeeper_01.png`
- **Oran / hedef boyut:** 3:4 — en az 768×1024
- **Kullanım:** Dalga 2 personel tam boy sprite'ı; aday kartları ve mekân sahnesinde kullanılır.
- **Referanslar:** `style_sheet_v01.png` (STY-001) + REF-A + REF-B + REF-C
- **Kabul:** Rol kıyafetten okunmalı; tam boy kırpıksız, önceki personelle aynı ölçek. Tam boy, kırpık yok; metin/rakam/harf/filigran yok; düz açık gri #E6E6E6 arka plan (şeffaflık verilirse o da kabul).
- **Prompt:**

```text
Flat-color 2.5D isometric PC tycoon game art set in a late-1980s fictional harbor city underground casino. Clean vector-like rounded shapes, flat color fills with only one simple cel-shadow tone, thin dark outline (#29202B), no gradients, no photorealism, no 3D-render look and no painterly texture. When a character appears, draw a chibi standing idle in 3/4 front view from slightly above: oversized round head about 45% of total height, small body, simple dot or minimal facial features, arms relaxed, full body centered with generous margin and nothing cropped. When a portrait is requested, show the same chibi character head-and-shoulders with the face clearly readable. When a room appears, draw an isometric cutaway interior from slightly above with two walls visible. When the Subject line asks for a single wardrobe layer, show only that layer and no person. Keep silhouettes simple and readable at very small size. Use one solid flat light-grey background (#E6E6E6), no floor, shadow or props, unless the Subject line says 'full-scene background'. No text, letters, numbers, logos, UI or watermark unless the Subject line explicitly requests the words HOUSE EDGE or a blank UI template. One subject only; no extra characters. Subject: one full-body chibi staff character standing idle, a large chibi male doorkeeper wearing a long dark overcoat and a small earpiece, broad shoulders, stern but polite expression, empty hands. The outfit alone must tell the role at very small size. No held props, no furniture, no other characters.
```

##### STF-008 — “Muhasebeci”

- **Dosya:** `chr_staff_accountant_01.png`
- **Oran / hedef boyut:** 3:4 — en az 768×1024
- **Kullanım:** Dalga 2 personel tam boy sprite'ı; aday kartları ve mekân sahnesinde kullanılır.
- **Referanslar:** `style_sheet_v01.png` (STY-001) + REF-A + REF-B + REF-C
- **Kabul:** Rol kıyafetten okunmalı; tam boy kırpıksız, önceki personelle aynı ölçek. Tam boy, kırpık yok; metin/rakam/harf/filigran yok; düz açık gri #E6E6E6 arka plan (şeffaflık verilirse o da kabul).
- **Prompt:**

```text
Flat-color 2.5D isometric PC tycoon game art set in a late-1980s fictional harbor city underground casino. Clean vector-like rounded shapes, flat color fills with only one simple cel-shadow tone, thin dark outline (#29202B), no gradients, no photorealism, no 3D-render look and no painterly texture. When a character appears, draw a chibi standing idle in 3/4 front view from slightly above: oversized round head about 45% of total height, small body, simple dot or minimal facial features, arms relaxed, full body centered with generous margin and nothing cropped. When a portrait is requested, show the same chibi character head-and-shoulders with the face clearly readable. When a room appears, draw an isometric cutaway interior from slightly above with two walls visible. When the Subject line asks for a single wardrobe layer, show only that layer and no person. Keep silhouettes simple and readable at very small size. Use one solid flat light-grey background (#E6E6E6), no floor, shadow or props, unless the Subject line says 'full-scene background'. No text, letters, numbers, logos, UI or watermark unless the Subject line explicitly requests the words HOUSE EDGE or a blank UI template. One subject only; no extra characters. Subject: one full-body chibi staff character standing idle, a chibi female accountant wearing a dark suit jacket over a blouse, slim glasses and a neat bun hairstyle, serious helpful expression, empty hands. The outfit alone must tell the role at very small size. No held props, no furniture, no other characters.
```

##### STF-009 — “Müdür”

- **Dosya:** `chr_staff_manager_01.png`
- **Oran / hedef boyut:** 3:4 — en az 768×1024
- **Kullanım:** Dalga 2 personel tam boy sprite'ı; aday kartları ve mekân sahnesinde kullanılır.
- **Referanslar:** `style_sheet_v01.png` (STY-001) + REF-A + REF-B + REF-C
- **Kabul:** Rol kıyafetten okunmalı; tam boy kırpıksız, önceki personelle aynı ölçek. Tam boy, kırpık yok; metin/rakam/harf/filigran yok; düz açık gri #E6E6E6 arka plan (şeffaflık verilirse o da kabul).
- **Prompt:**

```text
Flat-color 2.5D isometric PC tycoon game art set in a late-1980s fictional harbor city underground casino. Clean vector-like rounded shapes, flat color fills with only one simple cel-shadow tone, thin dark outline (#29202B), no gradients, no photorealism, no 3D-render look and no painterly texture. When a character appears, draw a chibi standing idle in 3/4 front view from slightly above: oversized round head about 45% of total height, small body, simple dot or minimal facial features, arms relaxed, full body centered with generous margin and nothing cropped. When a portrait is requested, show the same chibi character head-and-shoulders with the face clearly readable. When a room appears, draw an isometric cutaway interior from slightly above with two walls visible. When the Subject line asks for a single wardrobe layer, show only that layer and no person. Keep silhouettes simple and readable at very small size. Use one solid flat light-grey background (#E6E6E6), no floor, shadow or props, unless the Subject line says 'full-scene background'. No text, letters, numbers, logos, UI or watermark unless the Subject line explicitly requests the words HOUSE EDGE or a blank UI template. One subject only; no extra characters. Subject: one full-body chibi staff character standing idle, an elegant chibi female manager wearing a tailored dark suit with a small gold brooch, confident calm posture, empty hands. The outfit alone must tell the role at very small size. No held props, no furniture, no other characters.
```

##### STF-010 — “Sanatçı”

- **Dosya:** `chr_staff_performer_01.png`
- **Oran / hedef boyut:** 3:4 — en az 768×1024
- **Kullanım:** Dalga 2 personel tam boy sprite'ı; aday kartları ve mekân sahnesinde kullanılır.
- **Referanslar:** `style_sheet_v01.png` (STY-001) + REF-A + REF-B + REF-C
- **Kabul:** Rol kıyafetten okunmalı; tam boy kırpıksız, önceki personelle aynı ölçek. Tam boy, kırpık yok; metin/rakam/harf/filigran yok; düz açık gri #E6E6E6 arka plan (şeffaflık verilirse o da kabul).
- **Prompt:**

```text
Flat-color 2.5D isometric PC tycoon game art set in a late-1980s fictional harbor city underground casino. Clean vector-like rounded shapes, flat color fills with only one simple cel-shadow tone, thin dark outline (#29202B), no gradients, no photorealism, no 3D-render look and no painterly texture. When a character appears, draw a chibi standing idle in 3/4 front view from slightly above: oversized round head about 45% of total height, small body, simple dot or minimal facial features, arms relaxed, full body centered with generous margin and nothing cropped. When a portrait is requested, show the same chibi character head-and-shoulders with the face clearly readable. When a room appears, draw an isometric cutaway interior from slightly above with two walls visible. When the Subject line asks for a single wardrobe layer, show only that layer and no person. Keep silhouettes simple and readable at very small size. Use one solid flat light-grey background (#E6E6E6), no floor, shadow or props, unless the Subject line says 'full-scene background'. No text, letters, numbers, logos, UI or watermark unless the Subject line explicitly requests the words HOUSE EDGE or a blank UI template. One subject only; no extra characters. Subject: one full-body chibi staff character standing idle, a chibi male stage performer wearing a sequined plum stage jacket over a ruffled shirt front, slicked hair, theatrical confident smile, empty hands and no microphone or instrument. The outfit alone must tell the role at very small size. No held props, no furniture, no other characters.
```

#### Tekrar eden karakter portreleri (her birine 2 ifade)

##### POR-004 — “Komiser Haydar — otoriter/nötr”

- **Dosya:** `chr_commissioner_haydar_portrait_neutral.png`
- **Oran / hedef boyut:** 3:4 — en az 768×1024
- **Kullanım:** Komiser Haydar karakterinin olay kartı portresi. İkinci ifadede kimlik referansı bir önceki portre çıktısıdır.
- **Referanslar:** `style_sheet_v01.png` (STY-001) + REF-A + REF-B + REF-C + WhatsApp Image 2026-12-11 at 19.11.44 (3).jpeg (komiser portre dili)
- **Kabul:** Çiftin iki görselinde aynı yüz/yaş/kıyafet; ifade farkı net. Tam boy, kırpık yok; metin/rakam/harf/filigran yok; düz açık gri #E6E6E6 arka plan (şeffaflık verilirse o da kabul).
- **Prompt:**

```text
Flat-color 2.5D isometric PC tycoon game art set in a late-1980s fictional harbor city underground casino. Clean vector-like rounded shapes, flat color fills with only one simple cel-shadow tone, thin dark outline (#29202B), no gradients, no photorealism, no 3D-render look and no painterly texture. When a character appears, draw a chibi standing idle in 3/4 front view from slightly above: oversized round head about 45% of total height, small body, simple dot or minimal facial features, arms relaxed, full body centered with generous margin and nothing cropped. When a portrait is requested, show the same chibi character head-and-shoulders with the face clearly readable. When a room appears, draw an isometric cutaway interior from slightly above with two walls visible. When the Subject line asks for a single wardrobe layer, show only that layer and no person. Keep silhouettes simple and readable at very small size. Use one solid flat light-grey background (#E6E6E6), no floor, shadow or props, unless the Subject line says 'full-scene background'. No text, letters, numbers, logos, UI or watermark unless the Subject line explicitly requests the words HOUSE EDGE or a blank UI template. One subject only; no extra characters. Subject: head-and-shoulders portrait of an older police commissioner with a grey moustache wearing a peaked police cap with a blank badge and a dark uniform with shoulder boards, stern authoritative expression with a slight frown, looking at the viewer. Face large and readable, top of the head not cropped. No props, text, logos or other characters.
```

##### POR-005 — “Komiser Haydar — şüpheli/öfkeli”

- **Dosya:** `chr_commissioner_haydar_portrait_angry.png`
- **Oran / hedef boyut:** 3:4 — en az 768×1024
- **Kullanım:** Komiser Haydar karakterinin olay kartı portresi. İkinci ifadede kimlik referansı bir önceki portre çıktısıdır.
- **Referanslar:** `style_sheet_v01.png` (STY-001) + REF-A + REF-B + REF-C + chr_commissioner_haydar_portrait_neutral.png (kimlik referansı), WhatsApp Image 2026-12-11 at 19.11.44 (3).jpeg (komiser portre dili)
- **Kabul:** Çiftin iki görselinde aynı yüz/yaş/kıyafet; ifade farkı net. Tam boy, kırpık yok; metin/rakam/harf/filigran yok; düz açık gri #E6E6E6 arka plan (şeffaflık verilirse o da kabul).
- **Prompt:**

```text
Flat-color 2.5D isometric PC tycoon game art set in a late-1980s fictional harbor city underground casino. Clean vector-like rounded shapes, flat color fills with only one simple cel-shadow tone, thin dark outline (#29202B), no gradients, no photorealism, no 3D-render look and no painterly texture. When a character appears, draw a chibi standing idle in 3/4 front view from slightly above: oversized round head about 45% of total height, small body, simple dot or minimal facial features, arms relaxed, full body centered with generous margin and nothing cropped. When a portrait is requested, show the same chibi character head-and-shoulders with the face clearly readable. When a room appears, draw an isometric cutaway interior from slightly above with two walls visible. When the Subject line asks for a single wardrobe layer, show only that layer and no person. Keep silhouettes simple and readable at very small size. Use one solid flat light-grey background (#E6E6E6), no floor, shadow or props, unless the Subject line says 'full-scene background'. No text, letters, numbers, logos, UI or watermark unless the Subject line explicitly requests the words HOUSE EDGE or a blank UI template. One subject only; no extra characters. Subject: head-and-shoulders portrait of the exact same older police commissioner as the reference portrait (same grey moustache, peaked cap, uniform and shoulder boards): suspicious angry expression, narrowed eyes and tight mouth, looking at the viewer. Face large and readable, top of the head not cropped. No props, text, logos or other characters.
```

##### POR-006 — “Tefeci Rıza — sahte dostane”

- **Dosya:** `chr_tefeci_riza_portrait_friendly.png`
- **Oran / hedef boyut:** 3:4 — en az 768×1024
- **Kullanım:** Tefeci Rıza karakterinin olay kartı portresi. İkinci ifadede kimlik referansı bir önceki portre çıktısıdır.
- **Referanslar:** `style_sheet_v01.png` (STY-001) + REF-A + REF-B + REF-C
- **Kabul:** Çiftin iki görselinde aynı yüz/yaş/kıyafet; ifade farkı net. Tam boy, kırpık yok; metin/rakam/harf/filigran yok; düz açık gri #E6E6E6 arka plan (şeffaflık verilirse o da kabul).
- **Prompt:**

```text
Flat-color 2.5D isometric PC tycoon game art set in a late-1980s fictional harbor city underground casino. Clean vector-like rounded shapes, flat color fills with only one simple cel-shadow tone, thin dark outline (#29202B), no gradients, no photorealism, no 3D-render look and no painterly texture. When a character appears, draw a chibi standing idle in 3/4 front view from slightly above: oversized round head about 45% of total height, small body, simple dot or minimal facial features, arms relaxed, full body centered with generous margin and nothing cropped. When a portrait is requested, show the same chibi character head-and-shoulders with the face clearly readable. When a room appears, draw an isometric cutaway interior from slightly above with two walls visible. When the Subject line asks for a single wardrobe layer, show only that layer and no person. Keep silhouettes simple and readable at very small size. Use one solid flat light-grey background (#E6E6E6), no floor, shadow or props, unless the Subject line says 'full-scene background'. No text, letters, numbers, logos, UI or watermark unless the Subject line explicitly requests the words HOUSE EDGE or a blank UI template. One subject only; no extra characters. Subject: head-and-shoulders portrait of a middle-aged loan shark with slicked black hair wearing a heavy dark overcoat over a patterned shirt, a fake-friendly salesman smile showing one small gold tooth, looking at the viewer. Face large and readable, top of the head not cropped. No props, text, logos or other characters.
```

##### POR-007 — “Tefeci Rıza — soğuk/tehditkâr”

- **Dosya:** `chr_tefeci_riza_portrait_cold.png`
- **Oran / hedef boyut:** 3:4 — en az 768×1024
- **Kullanım:** Tefeci Rıza karakterinin olay kartı portresi. İkinci ifadede kimlik referansı bir önceki portre çıktısıdır.
- **Referanslar:** `style_sheet_v01.png` (STY-001) + REF-A + REF-B + REF-C + chr_tefeci_riza_portrait_friendly.png (kimlik referansı)
- **Kabul:** Çiftin iki görselinde aynı yüz/yaş/kıyafet; ifade farkı net. Tam boy, kırpık yok; metin/rakam/harf/filigran yok; düz açık gri #E6E6E6 arka plan (şeffaflık verilirse o da kabul).
- **Prompt:**

```text
Flat-color 2.5D isometric PC tycoon game art set in a late-1980s fictional harbor city underground casino. Clean vector-like rounded shapes, flat color fills with only one simple cel-shadow tone, thin dark outline (#29202B), no gradients, no photorealism, no 3D-render look and no painterly texture. When a character appears, draw a chibi standing idle in 3/4 front view from slightly above: oversized round head about 45% of total height, small body, simple dot or minimal facial features, arms relaxed, full body centered with generous margin and nothing cropped. When a portrait is requested, show the same chibi character head-and-shoulders with the face clearly readable. When a room appears, draw an isometric cutaway interior from slightly above with two walls visible. When the Subject line asks for a single wardrobe layer, show only that layer and no person. Keep silhouettes simple and readable at very small size. Use one solid flat light-grey background (#E6E6E6), no floor, shadow or props, unless the Subject line says 'full-scene background'. No text, letters, numbers, logos, UI or watermark unless the Subject line explicitly requests the words HOUSE EDGE or a blank UI template. One subject only; no extra characters. Subject: head-and-shoulders portrait of the exact same loan shark as the reference portrait (same slicked hair, overcoat, patterned shirt and gold tooth): cold threatening stare, flat straight mouth, looking at the viewer. Face large and readable, top of the head not cropped. No props, text, logos or other characters.
```

##### POR-008 — “Hasan Amca — kibar/umutlu”

- **Dosya:** `chr_hasan_amca_portrait_gentle.png`
- **Oran / hedef boyut:** 3:4 — en az 768×1024
- **Kullanım:** Hasan Amca karakterinin olay kartı portresi. İkinci ifadede kimlik referansı bir önceki portre çıktısıdır.
- **Referanslar:** `style_sheet_v01.png` (STY-001) + REF-A + REF-B + REF-C
- **Kabul:** Çiftin iki görselinde aynı yüz/yaş/kıyafet; ifade farkı net. Tam boy, kırpık yok; metin/rakam/harf/filigran yok; düz açık gri #E6E6E6 arka plan (şeffaflık verilirse o da kabul).
- **Prompt:**

```text
Flat-color 2.5D isometric PC tycoon game art set in a late-1980s fictional harbor city underground casino. Clean vector-like rounded shapes, flat color fills with only one simple cel-shadow tone, thin dark outline (#29202B), no gradients, no photorealism, no 3D-render look and no painterly texture. When a character appears, draw a chibi standing idle in 3/4 front view from slightly above: oversized round head about 45% of total height, small body, simple dot or minimal facial features, arms relaxed, full body centered with generous margin and nothing cropped. When a portrait is requested, show the same chibi character head-and-shoulders with the face clearly readable. When a room appears, draw an isometric cutaway interior from slightly above with two walls visible. When the Subject line asks for a single wardrobe layer, show only that layer and no person. Keep silhouettes simple and readable at very small size. Use one solid flat light-grey background (#E6E6E6), no floor, shadow or props, unless the Subject line says 'full-scene background'. No text, letters, numbers, logos, UI or watermark unless the Subject line explicitly requests the words HOUSE EDGE or a blank UI template. One subject only; no extra characters. Subject: head-and-shoulders portrait of a gentle elderly regular, mostly bald with hair at the sides, wearing a cable-knit cardigan over a shirt, kind hopeful soft smile, respectful tired eyes, looking at the viewer. Face large and readable, top of the head not cropped. No props, text, logos or other characters.
```

##### POR-009 — “Hasan Amca — üzgün/çekingen”

- **Dosya:** `chr_hasan_amca_portrait_downcast.png`
- **Oran / hedef boyut:** 3:4 — en az 768×1024
- **Kullanım:** Hasan Amca karakterinin olay kartı portresi. İkinci ifadede kimlik referansı bir önceki portre çıktısıdır.
- **Referanslar:** `style_sheet_v01.png` (STY-001) + REF-A + REF-B + REF-C + chr_hasan_amca_portrait_gentle.png (kimlik referansı)
- **Kabul:** Çiftin iki görselinde aynı yüz/yaş/kıyafet; ifade farkı net. Tam boy, kırpık yok; metin/rakam/harf/filigran yok; düz açık gri #E6E6E6 arka plan (şeffaflık verilirse o da kabul).
- **Prompt:**

```text
Flat-color 2.5D isometric PC tycoon game art set in a late-1980s fictional harbor city underground casino. Clean vector-like rounded shapes, flat color fills with only one simple cel-shadow tone, thin dark outline (#29202B), no gradients, no photorealism, no 3D-render look and no painterly texture. When a character appears, draw a chibi standing idle in 3/4 front view from slightly above: oversized round head about 45% of total height, small body, simple dot or minimal facial features, arms relaxed, full body centered with generous margin and nothing cropped. When a portrait is requested, show the same chibi character head-and-shoulders with the face clearly readable. When a room appears, draw an isometric cutaway interior from slightly above with two walls visible. When the Subject line asks for a single wardrobe layer, show only that layer and no person. Keep silhouettes simple and readable at very small size. Use one solid flat light-grey background (#E6E6E6), no floor, shadow or props, unless the Subject line says 'full-scene background'. No text, letters, numbers, logos, UI or watermark unless the Subject line explicitly requests the words HOUSE EDGE or a blank UI template. One subject only; no extra characters. Subject: head-and-shoulders portrait of the exact same elderly regular as the reference portrait (same bald head with side hair and cable-knit cardigan): downcast ashamed expression with lowered eyes and a small sad mouth, respectful and quiet, looking down. Face large and readable, top of the head not cropped. No props, text, logos or other characters.
```

##### POR-010 — “Rakip patron A (Altın Saray tipi) — kendinden emin”

- **Dosya:** `chr_rival_a_portrait_confident.png`
- **Oran / hedef boyut:** 3:4 — en az 768×1024
- **Kullanım:** Rakip patron A (isimler tasarım netleşince güncellenir; görsel kimlik bu tarifle sabitlenir) karakterinin olay kartı portresi. İkinci ifadede kimlik referansı bir önceki portre çıktısıdır.
- **Referanslar:** `style_sheet_v01.png` (STY-001) + REF-A + REF-B + REF-C
- **Kabul:** Çiftin iki görselinde aynı yüz/yaş/kıyafet; ifade farkı net. Tam boy, kırpık yok; metin/rakam/harf/filigran yok; düz açık gri #E6E6E6 arka plan (şeffaflık verilirse o da kabul).
- **Prompt:**

```text
Flat-color 2.5D isometric PC tycoon game art set in a late-1980s fictional harbor city underground casino. Clean vector-like rounded shapes, flat color fills with only one simple cel-shadow tone, thin dark outline (#29202B), no gradients, no photorealism, no 3D-render look and no painterly texture. When a character appears, draw a chibi standing idle in 3/4 front view from slightly above: oversized round head about 45% of total height, small body, simple dot or minimal facial features, arms relaxed, full body centered with generous margin and nothing cropped. When a portrait is requested, show the same chibi character head-and-shoulders with the face clearly readable. When a room appears, draw an isometric cutaway interior from slightly above with two walls visible. When the Subject line asks for a single wardrobe layer, show only that layer and no person. Keep silhouettes simple and readable at very small size. Use one solid flat light-grey background (#E6E6E6), no floor, shadow or props, unless the Subject line says 'full-scene background'. No text, letters, numbers, logos, UI or watermark unless the Subject line explicitly requests the words HOUSE EDGE or a blank UI template. One subject only; no extra characters. Subject: head-and-shoulders portrait of a luxurious older rival casino boss with silver slicked hair wearing a charcoal suit, gold tie and pocket square, confident pleased superior smile, looking at the viewer. Face large and readable, top of the head not cropped. No props, text, logos or other characters.
```

##### POR-011 — “Rakip patron A — kızgın/hor”

- **Dosya:** `chr_rival_a_portrait_irritated.png`
- **Oran / hedef boyut:** 3:4 — en az 768×1024
- **Kullanım:** Rakip patron A (isimler tasarım netleşince güncellenir; görsel kimlik bu tarifle sabitlenir) karakterinin olay kartı portresi. İkinci ifadede kimlik referansı bir önceki portre çıktısıdır.
- **Referanslar:** `style_sheet_v01.png` (STY-001) + REF-A + REF-B + REF-C + chr_rival_a_portrait_confident.png (kimlik referansı)
- **Kabul:** Çiftin iki görselinde aynı yüz/yaş/kıyafet; ifade farkı net. Tam boy, kırpık yok; metin/rakam/harf/filigran yok; düz açık gri #E6E6E6 arka plan (şeffaflık verilirse o da kabul).
- **Prompt:**

```text
Flat-color 2.5D isometric PC tycoon game art set in a late-1980s fictional harbor city underground casino. Clean vector-like rounded shapes, flat color fills with only one simple cel-shadow tone, thin dark outline (#29202B), no gradients, no photorealism, no 3D-render look and no painterly texture. When a character appears, draw a chibi standing idle in 3/4 front view from slightly above: oversized round head about 45% of total height, small body, simple dot or minimal facial features, arms relaxed, full body centered with generous margin and nothing cropped. When a portrait is requested, show the same chibi character head-and-shoulders with the face clearly readable. When a room appears, draw an isometric cutaway interior from slightly above with two walls visible. When the Subject line asks for a single wardrobe layer, show only that layer and no person. Keep silhouettes simple and readable at very small size. Use one solid flat light-grey background (#E6E6E6), no floor, shadow or props, unless the Subject line says 'full-scene background'. No text, letters, numbers, logos, UI or watermark unless the Subject line explicitly requests the words HOUSE EDGE or a blank UI template. One subject only; no extra characters. Subject: head-and-shoulders portrait of the exact same luxurious rival boss as the reference portrait (same silver slicked hair, charcoal suit, gold tie and pocket square): irritated contemptuous frown, looking at the viewer. Face large and readable, top of the head not cropped. No props, text, logos or other characters.
```

##### POR-012 — “Rakip patron B (Kadife Kulüp tipi) — kendini beğenmiş”

- **Dosya:** `chr_rival_b_portrait_smug.png`
- **Oran / hedef boyut:** 3:4 — en az 768×1024
- **Kullanım:** Rakip patron B (isimler tasarım netleşince güncellenir; görsel kimlik bu tarifle sabitlenir) karakterinin olay kartı portresi. İkinci ifadede kimlik referansı bir önceki portre çıktısıdır.
- **Referanslar:** `style_sheet_v01.png` (STY-001) + REF-A + REF-B + REF-C
- **Kabul:** Çiftin iki görselinde aynı yüz/yaş/kıyafet; ifade farkı net. Tam boy, kırpık yok; metin/rakam/harf/filigran yok; düz açık gri #E6E6E6 arka plan (şeffaflık verilirse o da kabul).
- **Prompt:**

```text
Flat-color 2.5D isometric PC tycoon game art set in a late-1980s fictional harbor city underground casino. Clean vector-like rounded shapes, flat color fills with only one simple cel-shadow tone, thin dark outline (#29202B), no gradients, no photorealism, no 3D-render look and no painterly texture. When a character appears, draw a chibi standing idle in 3/4 front view from slightly above: oversized round head about 45% of total height, small body, simple dot or minimal facial features, arms relaxed, full body centered with generous margin and nothing cropped. When a portrait is requested, show the same chibi character head-and-shoulders with the face clearly readable. When a room appears, draw an isometric cutaway interior from slightly above with two walls visible. When the Subject line asks for a single wardrobe layer, show only that layer and no person. Keep silhouettes simple and readable at very small size. Use one solid flat light-grey background (#E6E6E6), no floor, shadow or props, unless the Subject line says 'full-scene background'. No text, letters, numbers, logos, UI or watermark unless the Subject line explicitly requests the words HOUSE EDGE or a blank UI template. One subject only; no extra characters. Subject: head-and-shoulders portrait of a flamboyant rival nightclub boss with a thick moustache wearing a purple velvet blazer over a black turtleneck, smug self-satisfied grin, looking at the viewer. Face large and readable, top of the head not cropped. No props, text, logos or other characters.
```

##### POR-013 — “Rakip patron B — öfkeli”

- **Dosya:** `chr_rival_b_portrait_furious.png`
- **Oran / hedef boyut:** 3:4 — en az 768×1024
- **Kullanım:** Rakip patron B (isimler tasarım netleşince güncellenir; görsel kimlik bu tarifle sabitlenir) karakterinin olay kartı portresi. İkinci ifadede kimlik referansı bir önceki portre çıktısıdır.
- **Referanslar:** `style_sheet_v01.png` (STY-001) + REF-A + REF-B + REF-C + chr_rival_b_portrait_smug.png (kimlik referansı)
- **Kabul:** Çiftin iki görselinde aynı yüz/yaş/kıyafet; ifade farkı net. Tam boy, kırpık yok; metin/rakam/harf/filigran yok; düz açık gri #E6E6E6 arka plan (şeffaflık verilirse o da kabul).
- **Prompt:**

```text
Flat-color 2.5D isometric PC tycoon game art set in a late-1980s fictional harbor city underground casino. Clean vector-like rounded shapes, flat color fills with only one simple cel-shadow tone, thin dark outline (#29202B), no gradients, no photorealism, no 3D-render look and no painterly texture. When a character appears, draw a chibi standing idle in 3/4 front view from slightly above: oversized round head about 45% of total height, small body, simple dot or minimal facial features, arms relaxed, full body centered with generous margin and nothing cropped. When a portrait is requested, show the same chibi character head-and-shoulders with the face clearly readable. When a room appears, draw an isometric cutaway interior from slightly above with two walls visible. When the Subject line asks for a single wardrobe layer, show only that layer and no person. Keep silhouettes simple and readable at very small size. Use one solid flat light-grey background (#E6E6E6), no floor, shadow or props, unless the Subject line says 'full-scene background'. No text, letters, numbers, logos, UI or watermark unless the Subject line explicitly requests the words HOUSE EDGE or a blank UI template. One subject only; no extra characters. Subject: head-and-shoulders portrait of the exact same flamboyant rival boss as the reference portrait (same thick moustache, purple velvet blazer and black turtleneck): furious shouting expression with open mouth, looking at the viewer. Face large and readable, top of the head not cropped. No props, text, logos or other characters.
```

##### POR-014 — “Rakip patron C (Liman Kahvesi tipi) — neşeli”

- **Dosya:** `chr_rival_c_portrait_hearty.png`
- **Oran / hedef boyut:** 3:4 — en az 768×1024
- **Kullanım:** Rakip patron C (isimler tasarım netleşince güncellenir; görsel kimlik bu tarifle sabitlenir) karakterinin olay kartı portresi. İkinci ifadede kimlik referansı bir önceki portre çıktısıdır.
- **Referanslar:** `style_sheet_v01.png` (STY-001) + REF-A + REF-B + REF-C
- **Kabul:** Çiftin iki görselinde aynı yüz/yaş/kıyafet; ifade farkı net. Tam boy, kırpık yok; metin/rakam/harf/filigran yok; düz açık gri #E6E6E6 arka plan (şeffaflık verilirse o da kabul).
- **Prompt:**

```text
Flat-color 2.5D isometric PC tycoon game art set in a late-1980s fictional harbor city underground casino. Clean vector-like rounded shapes, flat color fills with only one simple cel-shadow tone, thin dark outline (#29202B), no gradients, no photorealism, no 3D-render look and no painterly texture. When a character appears, draw a chibi standing idle in 3/4 front view from slightly above: oversized round head about 45% of total height, small body, simple dot or minimal facial features, arms relaxed, full body centered with generous margin and nothing cropped. When a portrait is requested, show the same chibi character head-and-shoulders with the face clearly readable. When a room appears, draw an isometric cutaway interior from slightly above with two walls visible. When the Subject line asks for a single wardrobe layer, show only that layer and no person. Keep silhouettes simple and readable at very small size. Use one solid flat light-grey background (#E6E6E6), no floor, shadow or props, unless the Subject line says 'full-scene background'. No text, letters, numbers, logos, UI or watermark unless the Subject line explicitly requests the words HOUSE EDGE or a blank UI template. One subject only; no extra characters. Subject: head-and-shoulders portrait of a burly harbor-cafe owner rival boss with a full beard wearing an open work shirt with rolled sleeves, hearty friendly laugh, looking at the viewer. Face large and readable, top of the head not cropped. No props, text, logos or other characters.
```

##### POR-015 — “Rakip patron C — şüpheci”

- **Dosya:** `chr_rival_c_portrait_suspicious.png`
- **Oran / hedef boyut:** 3:4 — en az 768×1024
- **Kullanım:** Rakip patron C (isimler tasarım netleşince güncellenir; görsel kimlik bu tarifle sabitlenir) karakterinin olay kartı portresi. İkinci ifadede kimlik referansı bir önceki portre çıktısıdır.
- **Referanslar:** `style_sheet_v01.png` (STY-001) + REF-A + REF-B + REF-C + chr_rival_c_portrait_hearty.png (kimlik referansı)
- **Kabul:** Çiftin iki görselinde aynı yüz/yaş/kıyafet; ifade farkı net. Tam boy, kırpık yok; metin/rakam/harf/filigran yok; düz açık gri #E6E6E6 arka plan (şeffaflık verilirse o da kabul).
- **Prompt:**

```text
Flat-color 2.5D isometric PC tycoon game art set in a late-1980s fictional harbor city underground casino. Clean vector-like rounded shapes, flat color fills with only one simple cel-shadow tone, thin dark outline (#29202B), no gradients, no photorealism, no 3D-render look and no painterly texture. When a character appears, draw a chibi standing idle in 3/4 front view from slightly above: oversized round head about 45% of total height, small body, simple dot or minimal facial features, arms relaxed, full body centered with generous margin and nothing cropped. When a portrait is requested, show the same chibi character head-and-shoulders with the face clearly readable. When a room appears, draw an isometric cutaway interior from slightly above with two walls visible. When the Subject line asks for a single wardrobe layer, show only that layer and no person. Keep silhouettes simple and readable at very small size. Use one solid flat light-grey background (#E6E6E6), no floor, shadow or props, unless the Subject line says 'full-scene background'. No text, letters, numbers, logos, UI or watermark unless the Subject line explicitly requests the words HOUSE EDGE or a blank UI template. One subject only; no extra characters. Subject: head-and-shoulders portrait of the exact same burly rival boss as the reference portrait (same beard and open work shirt with rolled sleeves): suspicious glare with heavy lowered brows, looking at the viewer. Face large and readable, top of the head not cropped. No props, text, logos or other characters.
```

#### Şehir haritası ve üst basamak mekânları

##### MAP-001 — “Şehir haritası (3 mahalle)”

- **Dosya:** `map_city_overview.png`
- **Oran / hedef boyut:** 16:9 — en az 1920×1080
- **Kullanım:** Şehir haritası ekranı arka planı; mahalle/mekân adları ve rakip göstergeleri Unity'de TMP/ikon katmanıyla yazılır.
- **Referanslar:** `style_sheet_v01.png` (STY-001) + REF-A + REF-B + REF-C + WhatsApp Image 2026-12-11 at 19.11.43 (3).jpeg (ada harita dili)
- **Kabul:** Üç mahalle birbirinden ayrılmalı (liman/çarşı/sahil); tabelalar tamamen boş; etiket alanları boş bırakılmış; metin/rakam yok.
- **Prompt:**

```text
Flat-color 2.5D isometric PC tycoon game art set in a late-1980s fictional harbor city underground casino. Clean vector-like rounded shapes, flat color fills with only one simple cel-shadow tone, thin dark outline (#29202B), no gradients, no photorealism, no 3D-render look and no painterly texture. When a character appears, draw a chibi standing idle in 3/4 front view from slightly above: oversized round head about 45% of total height, small body, simple dot or minimal facial features, arms relaxed, full body centered with generous margin and nothing cropped. When a portrait is requested, show the same chibi character head-and-shoulders with the face clearly readable. When a room appears, draw an isometric cutaway interior from slightly above with two walls visible. When the Subject line asks for a single wardrobe layer, show only that layer and no person. Keep silhouettes simple and readable at very small size. Use one solid flat light-grey background (#E6E6E6), no floor, shadow or props, unless the Subject line says 'full-scene background'. No text, letters, numbers, logos, UI or watermark unless the Subject line explicitly requests the words HOUSE EDGE or a blank UI template. One subject only; no extra characters. Subject: full-scene background, an isometric miniature harbor-city overview diorama viewed from slightly above on a dark blue-grey void: three clearly separated districts on one city slab, a dock district with piers, small boats and warehouses along the water edge, a dense central market district of small streets and flat rooftops, and a seaside district with a curved beach and hotel blocks on the opposite edge; exactly three empty glowing venue plots with completely blank sign boards and three smaller rival casino rooftops with completely blank signs; large empty flat areas on the three venue plots reserved for Unity labels and pins. No people, no logos, no text, numbers, legend or UI anywhere.
```

##### BGD-004 — “2. basamak oda — yarı harap (varış hali)”

- **Dosya:** `bgd_tier2_room_worn.png`
- **Oran / hedef boyut:** 16:9 — en az 1920×1080
- **Kullanım:** 2. basamak mekânın taşınma anındaki durumu; eşya sprite'ları bunun üstüne yerleşir.
- **Referanslar:** `style_sheet_v01.png` (STY-001) + REF-A + REF-B + REF-C + WhatsApp Image 2026-12-11 at 19.11.44 (5).jpeg (üst basamak kesit dili)
- **Kabul:** Zemin tamamen boş; mor neon tek ışık; yarı harap ama okunaklı; insan/eşya/metin yok.
- **Prompt:**

```text
Flat-color 2.5D isometric PC tycoon game art set in a late-1980s fictional harbor city underground casino. Clean vector-like rounded shapes, flat color fills with only one simple cel-shadow tone, thin dark outline (#29202B), no gradients, no photorealism, no 3D-render look and no painterly texture. When a character appears, draw a chibi standing idle in 3/4 front view from slightly above: oversized round head about 45% of total height, small body, simple dot or minimal facial features, arms relaxed, full body centered with generous margin and nothing cropped. When a portrait is requested, show the same chibi character head-and-shoulders with the face clearly readable. When a room appears, draw an isometric cutaway interior from slightly above with two walls visible. When the Subject line asks for a single wardrobe layer, show only that layer and no person. Keep silhouettes simple and readable at very small size. Use one solid flat light-grey background (#E6E6E6), no floor, shadow or props, unless the Subject line says 'full-scene background'. No text, letters, numbers, logos, UI or watermark unless the Subject line explicitly requests the words HOUSE EDGE or a blank UI template. One subject only; no extra characters. Subject: full-scene background, an empty isometric cutaway old harbor warehouse room viewed from slightly above with two walls visible. Fixed layout: high industrial windows on the left wall, one wide sliding door in the back wall, stained dark concrete floor in large square tiles, peeling plum-grey walls with water stains, one dull purple neon tube without letters as the only light source, semi-dilapidated and dusty. The entire floor must be completely empty. No furniture, people, crates, props, text or signs.
```

##### BGD-005 — “2. basamak oda — tadilatlı hali”

- **Dosya:** `bgd_tier2_room_renovated.png`
- **Oran / hedef boyut:** 16:9 — en az 1920×1080
- **Kullanım:** Tadilat sonrası aynı depo-kulüp odası; BGD-004 ile aynı kamera sayesinde geçiş çakışır.
- **Referanslar:** `style_sheet_v01.png` (STY-001) + REF-A + REF-B + REF-C + bgd_tier2_room_worn.png (aynı düzen şablonu)
- **Kabul:** BGD-004 ile kamera/pencere/kapı konumu birebir aynı; fark temizlik/renk/ışık; zemin boş.
- **Prompt:**

```text
Flat-color 2.5D isometric PC tycoon game art set in a late-1980s fictional harbor city underground casino. Clean vector-like rounded shapes, flat color fills with only one simple cel-shadow tone, thin dark outline (#29202B), no gradients, no photorealism, no 3D-render look and no painterly texture. When a character appears, draw a chibi standing idle in 3/4 front view from slightly above: oversized round head about 45% of total height, small body, simple dot or minimal facial features, arms relaxed, full body centered with generous margin and nothing cropped. When a portrait is requested, show the same chibi character head-and-shoulders with the face clearly readable. When a room appears, draw an isometric cutaway interior from slightly above with two walls visible. When the Subject line asks for a single wardrobe layer, show only that layer and no person. Keep silhouettes simple and readable at very small size. Use one solid flat light-grey background (#E6E6E6), no floor, shadow or props, unless the Subject line says 'full-scene background'. No text, letters, numbers, logos, UI or watermark unless the Subject line explicitly requests the words HOUSE EDGE or a blank UI template. One subject only; no extra characters. Subject: full-scene background, the exact same empty isometric warehouse room with the exact same camera angle, industrial windows, sliding door and floor tile layout as the worn reference image, now renovated: fresh deep-plum walls, clean polished dark wood floor tiles, clean windows, bright purple neon tube strips along the upper walls with no letters, glossy clean surfaces. The entire floor must be completely empty. No furniture, people, bar, props, text or signs.
```

##### BGD-006 — “3. basamak oda — temiz/lüks varış hali”

- **Dosya:** `bgd_tier3_room_luxury.png`
- **Oran / hedef boyut:** 16:9 — en az 1920×1080
- **Kullanım:** Otel bodrumu kumarhanenin temiz geldiği hali; eşya sprite'ları üstüne yerleşir.
- **Referanslar:** `style_sheet_v01.png` (STY-001) + REF-A + REF-B + REF-C + WhatsApp Image 2026-12-11 at 19.11.44 (9).jpeg (altın/kırmızı dil)
- **Kabul:** Temiz/lüks varış hali; duvara bağlı pilasterler dışında dekor yok; zemin boş; insan/metin yok.
- **Prompt:**

```text
Flat-color 2.5D isometric PC tycoon game art set in a late-1980s fictional harbor city underground casino. Clean vector-like rounded shapes, flat color fills with only one simple cel-shadow tone, thin dark outline (#29202B), no gradients, no photorealism, no 3D-render look and no painterly texture. When a character appears, draw a chibi standing idle in 3/4 front view from slightly above: oversized round head about 45% of total height, small body, simple dot or minimal facial features, arms relaxed, full body centered with generous margin and nothing cropped. When a portrait is requested, show the same chibi character head-and-shoulders with the face clearly readable. When a room appears, draw an isometric cutaway interior from slightly above with two walls visible. When the Subject line asks for a single wardrobe layer, show only that layer and no person. Keep silhouettes simple and readable at very small size. Use one solid flat light-grey background (#E6E6E6), no floor, shadow or props, unless the Subject line says 'full-scene background'. No text, letters, numbers, logos, UI or watermark unless the Subject line explicitly requests the words HOUSE EDGE or a blank UI template. One subject only; no extra characters. Subject: full-scene background, an empty isometric cutaway hotel-basement casino room viewed from slightly above with two walls visible: deep red paneled walls with thin gold trim, fixed classical pilasters attached to the walls, one arched doorway in the back wall, dark polished marble floor in large square tiles, warm gold wall sconces as light sources, perfectly clean and luxurious. The entire floor must be completely empty. No furniture, people, movable decor, props, text or signs.
```

#### Kıyafet mağazası parçaları (6 parça × 2 varyant)

6 parça (takım elbise, deri ceket, şapka, gözlük, yüzük, saat) × 2 varyant = 12 görsel. Hazır ikonlarda takım elbisenin karşılığı bulunamadı; aksesuar glifleri de giyilebilir katman konumunda durmadığı için bu ihtiyaç hazır sayılmadı (bkz. Bölüm 1'deki arama notu). Parçalar görünmez şablon gövde üzerinde istenir; mağaza kartında baş/gövde bölgesi kırpılarak kullanılır. Saat kadranında rakam yazılmaz (sembol/harf yasağıyla uyumlu).

##### WRD-001 — “Takım elbise 1 — klasik füme”

- **Dosya:** `wrd_suit_01.png`
- **Oran / hedef boyut:** 3:4 — en az 768×1024
- **Kullanım:** Dalga 2 kıyafet mağazası parça görseli: mağaza kartında ilgili bölgesi kırpılarak kullanılır; preview katmanı import aşamasında bu kaynaktan türetilir.
- **Referanslar:** `style_sheet_v01.png` (STY-001) + REF-A + REF-B + REF-C
- **Kabul:** Parça tek başına tam görünür, kişi yok; etiket/metin yok. Tam boy, kırpık yok; metin/rakam/harf/filigran yok; düz açık gri #E6E6E6 arka plan (şeffaflık verilirse o da kabul).
- **Prompt:**

```text
Flat-color 2.5D isometric PC tycoon game art set in a late-1980s fictional harbor city underground casino. Clean vector-like rounded shapes, flat color fills with only one simple cel-shadow tone, thin dark outline (#29202B), no gradients, no photorealism, no 3D-render look and no painterly texture. When a character appears, draw a chibi standing idle in 3/4 front view from slightly above: oversized round head about 45% of total height, small body, simple dot or minimal facial features, arms relaxed, full body centered with generous margin and nothing cropped. When a portrait is requested, show the same chibi character head-and-shoulders with the face clearly readable. When a room appears, draw an isometric cutaway interior from slightly above with two walls visible. When the Subject line asks for a single wardrobe layer, show only that layer and no person. Keep silhouettes simple and readable at very small size. Use one solid flat light-grey background (#E6E6E6), no floor, shadow or props, unless the Subject line says 'full-scene background'. No text, letters, numbers, logos, UI or watermark unless the Subject line explicitly requests the words HOUSE EDGE or a blank UI template. One subject only; no extra characters. Subject: a single clothing piece for the wardrobe shop, shown on an invisible chibi template body in the same idle pose, proportions, hand and foot positions as the player base template. Do NOT draw a person, head, face, hair or skin. Show ONLY a classic charcoal suit: tailored suit jacket and trousers over a white shirt with a small red tie and black dress shoes, covering torso, arms, legs and feet exactly where the template body is. No visible hands or fingers, no logos or text.
```

##### WRD-002 — “Takım elbise 2 — krem smokin ceketi”

- **Dosya:** `wrd_suit_02.png`
- **Oran / hedef boyut:** 3:4 — en az 768×1024
- **Kullanım:** Dalga 2 kıyafet mağazası parça görseli: mağaza kartında ilgili bölgesi kırpılarak kullanılır; preview katmanı import aşamasında bu kaynaktan türetilir.
- **Referanslar:** `style_sheet_v01.png` (STY-001) + REF-A + REF-B + REF-C
- **Kabul:** Parça tek başına tam görünür, kişi yok; etiket/metin yok. Tam boy, kırpık yok; metin/rakam/harf/filigran yok; düz açık gri #E6E6E6 arka plan (şeffaflık verilirse o da kabul).
- **Prompt:**

```text
Flat-color 2.5D isometric PC tycoon game art set in a late-1980s fictional harbor city underground casino. Clean vector-like rounded shapes, flat color fills with only one simple cel-shadow tone, thin dark outline (#29202B), no gradients, no photorealism, no 3D-render look and no painterly texture. When a character appears, draw a chibi standing idle in 3/4 front view from slightly above: oversized round head about 45% of total height, small body, simple dot or minimal facial features, arms relaxed, full body centered with generous margin and nothing cropped. When a portrait is requested, show the same chibi character head-and-shoulders with the face clearly readable. When a room appears, draw an isometric cutaway interior from slightly above with two walls visible. When the Subject line asks for a single wardrobe layer, show only that layer and no person. Keep silhouettes simple and readable at very small size. Use one solid flat light-grey background (#E6E6E6), no floor, shadow or props, unless the Subject line says 'full-scene background'. No text, letters, numbers, logos, UI or watermark unless the Subject line explicitly requests the words HOUSE EDGE or a blank UI template. One subject only; no extra characters. Subject: a single clothing piece for the wardrobe shop, shown on an invisible chibi template body in the same idle pose, proportions, hand and foot positions as the player base template. Do NOT draw a person, head, face, hair or skin. Show ONLY an evening outfit: cream dinner jacket, black trousers, black bow tie and black dress shoes, covering torso, arms, legs and feet exactly where the template body is. No visible hands or fingers, no logos or text.
```

##### WRD-003 — “Deri ceket 1 — siyah biker”

- **Dosya:** `wrd_leather_jacket_01.png`
- **Oran / hedef boyut:** 3:4 — en az 768×1024
- **Kullanım:** Dalga 2 kıyafet mağazası parça görseli: mağaza kartında ilgili bölgesi kırpılarak kullanılır; preview katmanı import aşamasında bu kaynaktan türetilir.
- **Referanslar:** `style_sheet_v01.png` (STY-001) + REF-A + REF-B + REF-C
- **Kabul:** Parça tek başına tam görünür, kişi yok; etiket/metin yok. Tam boy, kırpık yok; metin/rakam/harf/filigran yok; düz açık gri #E6E6E6 arka plan (şeffaflık verilirse o da kabul).
- **Prompt:**

```text
Flat-color 2.5D isometric PC tycoon game art set in a late-1980s fictional harbor city underground casino. Clean vector-like rounded shapes, flat color fills with only one simple cel-shadow tone, thin dark outline (#29202B), no gradients, no photorealism, no 3D-render look and no painterly texture. When a character appears, draw a chibi standing idle in 3/4 front view from slightly above: oversized round head about 45% of total height, small body, simple dot or minimal facial features, arms relaxed, full body centered with generous margin and nothing cropped. When a portrait is requested, show the same chibi character head-and-shoulders with the face clearly readable. When a room appears, draw an isometric cutaway interior from slightly above with two walls visible. When the Subject line asks for a single wardrobe layer, show only that layer and no person. Keep silhouettes simple and readable at very small size. Use one solid flat light-grey background (#E6E6E6), no floor, shadow or props, unless the Subject line says 'full-scene background'. No text, letters, numbers, logos, UI or watermark unless the Subject line explicitly requests the words HOUSE EDGE or a blank UI template. One subject only; no extra characters. Subject: a single clothing piece for the wardrobe shop, shown on an invisible chibi template body in the same idle pose, proportions, hand and foot positions as the player base template. Do NOT draw a person, head, face, hair or skin. Show ONLY a black leather biker jacket over a plain dark T-shirt, dark jeans and black boots, covering torso, arms, legs and feet exactly where the template body is. No visible hands or fingers, no logos or text on the clothes.
```

##### WRD-004 — “Deri ceket 2 — kahve bomber”

- **Dosya:** `wrd_leather_jacket_02.png`
- **Oran / hedef boyut:** 3:4 — en az 768×1024
- **Kullanım:** Dalga 2 kıyafet mağazası parça görseli: mağaza kartında ilgili bölgesi kırpılarak kullanılır; preview katmanı import aşamasında bu kaynaktan türetilir.
- **Referanslar:** `style_sheet_v01.png` (STY-001) + REF-A + REF-B + REF-C
- **Kabul:** Parça tek başına tam görünür, kişi yok; etiket/metin yok. Tam boy, kırpık yok; metin/rakam/harf/filigran yok; düz açık gri #E6E6E6 arka plan (şeffaflık verilirse o da kabul).
- **Prompt:**

```text
Flat-color 2.5D isometric PC tycoon game art set in a late-1980s fictional harbor city underground casino. Clean vector-like rounded shapes, flat color fills with only one simple cel-shadow tone, thin dark outline (#29202B), no gradients, no photorealism, no 3D-render look and no painterly texture. When a character appears, draw a chibi standing idle in 3/4 front view from slightly above: oversized round head about 45% of total height, small body, simple dot or minimal facial features, arms relaxed, full body centered with generous margin and nothing cropped. When a portrait is requested, show the same chibi character head-and-shoulders with the face clearly readable. When a room appears, draw an isometric cutaway interior from slightly above with two walls visible. When the Subject line asks for a single wardrobe layer, show only that layer and no person. Keep silhouettes simple and readable at very small size. Use one solid flat light-grey background (#E6E6E6), no floor, shadow or props, unless the Subject line says 'full-scene background'. No text, letters, numbers, logos, UI or watermark unless the Subject line explicitly requests the words HOUSE EDGE or a blank UI template. One subject only; no extra characters. Subject: a single clothing piece for the wardrobe shop, shown on an invisible chibi template body in the same idle pose, proportions, hand and foot positions as the player base template. Do NOT draw a person, head, face, hair or skin. Show ONLY a brown leather bomber jacket over a plain shirt, khaki trousers and brown boots, covering torso, arms, legs and feet exactly where the template body is. No visible hands or fingers, no logos or text on the clothes.
```

##### WRD-005 — “Şapka 1 — fedora”

- **Dosya:** `wrd_hat_01.png`
- **Oran / hedef boyut:** 3:4 — en az 768×1024
- **Kullanım:** Dalga 2 kıyafet mağazası parça görseli: mağaza kartında ilgili bölgesi kırpılarak kullanılır; preview katmanı import aşamasında bu kaynaktan türetilir.
- **Referanslar:** `style_sheet_v01.png` (STY-001) + REF-A + REF-B + REF-C
- **Kabul:** Parça tek başına tam görünür, kişi yok; etiket/metin yok. Tam boy, kırpık yok; metin/rakam/harf/filigran yok; düz açık gri #E6E6E6 arka plan (şeffaflık verilirse o da kabul).
- **Prompt:**

```text
Flat-color 2.5D isometric PC tycoon game art set in a late-1980s fictional harbor city underground casino. Clean vector-like rounded shapes, flat color fills with only one simple cel-shadow tone, thin dark outline (#29202B), no gradients, no photorealism, no 3D-render look and no painterly texture. When a character appears, draw a chibi standing idle in 3/4 front view from slightly above: oversized round head about 45% of total height, small body, simple dot or minimal facial features, arms relaxed, full body centered with generous margin and nothing cropped. When a portrait is requested, show the same chibi character head-and-shoulders with the face clearly readable. When a room appears, draw an isometric cutaway interior from slightly above with two walls visible. When the Subject line asks for a single wardrobe layer, show only that layer and no person. Keep silhouettes simple and readable at very small size. Use one solid flat light-grey background (#E6E6E6), no floor, shadow or props, unless the Subject line says 'full-scene background'. No text, letters, numbers, logos, UI or watermark unless the Subject line explicitly requests the words HOUSE EDGE or a blank UI template. One subject only; no extra characters. Subject: a single shop item only. Do NOT draw a person, head, face, hair or body. Show ONLY one brown fedora hat floating in the exact position and scale where it sits on the template head, in the upper-center of the canvas, as a clean catalog item. No other objects, no text or logos.
```

##### WRD-006 — “Şapka 2 — kasket (flat cap)”

- **Dosya:** `wrd_hat_02.png`
- **Oran / hedef boyut:** 3:4 — en az 768×1024
- **Kullanım:** Dalga 2 kıyafet mağazası parça görseli: mağaza kartında ilgili bölgesi kırpılarak kullanılır; preview katmanı import aşamasında bu kaynaktan türetilir.
- **Referanslar:** `style_sheet_v01.png` (STY-001) + REF-A + REF-B + REF-C
- **Kabul:** Parça tek başına tam görünür, kişi yok; etiket/metin yok. Tam boy, kırpık yok; metin/rakam/harf/filigran yok; düz açık gri #E6E6E6 arka plan (şeffaflık verilirse o da kabul).
- **Prompt:**

```text
Flat-color 2.5D isometric PC tycoon game art set in a late-1980s fictional harbor city underground casino. Clean vector-like rounded shapes, flat color fills with only one simple cel-shadow tone, thin dark outline (#29202B), no gradients, no photorealism, no 3D-render look and no painterly texture. When a character appears, draw a chibi standing idle in 3/4 front view from slightly above: oversized round head about 45% of total height, small body, simple dot or minimal facial features, arms relaxed, full body centered with generous margin and nothing cropped. When a portrait is requested, show the same chibi character head-and-shoulders with the face clearly readable. When a room appears, draw an isometric cutaway interior from slightly above with two walls visible. When the Subject line asks for a single wardrobe layer, show only that layer and no person. Keep silhouettes simple and readable at very small size. Use one solid flat light-grey background (#E6E6E6), no floor, shadow or props, unless the Subject line says 'full-scene background'. No text, letters, numbers, logos, UI or watermark unless the Subject line explicitly requests the words HOUSE EDGE or a blank UI template. One subject only; no extra characters. Subject: a single shop item only. Do NOT draw a person, head, face, hair or body. Show ONLY one olive tweed flat cap floating in the exact position and scale where it sits on the template head, in the upper-center of the canvas, as a clean catalog item. No other objects, no text or logos.
```

##### WRD-007 — “Gözlük 1 — güneş gözlüğü”

- **Dosya:** `wrd_glasses_01.png`
- **Oran / hedef boyut:** 3:4 — en az 768×1024
- **Kullanım:** Dalga 2 kıyafet mağazası parça görseli: mağaza kartında ilgili bölgesi kırpılarak kullanılır; preview katmanı import aşamasında bu kaynaktan türetilir.
- **Referanslar:** `style_sheet_v01.png` (STY-001) + REF-A + REF-B + REF-C
- **Kabul:** Parça tek başına tam görünür, kişi yok; etiket/metin yok. Tam boy, kırpık yok; metin/rakam/harf/filigran yok; düz açık gri #E6E6E6 arka plan (şeffaflık verilirse o da kabul).
- **Prompt:**

```text
Flat-color 2.5D isometric PC tycoon game art set in a late-1980s fictional harbor city underground casino. Clean vector-like rounded shapes, flat color fills with only one simple cel-shadow tone, thin dark outline (#29202B), no gradients, no photorealism, no 3D-render look and no painterly texture. When a character appears, draw a chibi standing idle in 3/4 front view from slightly above: oversized round head about 45% of total height, small body, simple dot or minimal facial features, arms relaxed, full body centered with generous margin and nothing cropped. When a portrait is requested, show the same chibi character head-and-shoulders with the face clearly readable. When a room appears, draw an isometric cutaway interior from slightly above with two walls visible. When the Subject line asks for a single wardrobe layer, show only that layer and no person. Keep silhouettes simple and readable at very small size. Use one solid flat light-grey background (#E6E6E6), no floor, shadow or props, unless the Subject line says 'full-scene background'. No text, letters, numbers, logos, UI or watermark unless the Subject line explicitly requests the words HOUSE EDGE or a blank UI template. One subject only; no extra characters. Subject: a single shop item only. Do NOT draw a person, head, face, hair or body. Show ONLY one pair of black sunglasses floating in the exact position and scale where glasses sit on the template face, in the upper-center of the canvas, as a clean catalog item. No other objects, no text or logos.
```

##### WRD-008 — “Gözlük 2 — yuvarlak çerçeve”

- **Dosya:** `wrd_glasses_02.png`
- **Oran / hedef boyut:** 3:4 — en az 768×1024
- **Kullanım:** Dalga 2 kıyafet mağazası parça görseli: mağaza kartında ilgili bölgesi kırpılarak kullanılır; preview katmanı import aşamasında bu kaynaktan türetilir.
- **Referanslar:** `style_sheet_v01.png` (STY-001) + REF-A + REF-B + REF-C
- **Kabul:** Parça tek başına tam görünür, kişi yok; etiket/metin yok. Tam boy, kırpık yok; metin/rakam/harf/filigran yok; düz açık gri #E6E6E6 arka plan (şeffaflık verilirse o da kabul).
- **Prompt:**

```text
Flat-color 2.5D isometric PC tycoon game art set in a late-1980s fictional harbor city underground casino. Clean vector-like rounded shapes, flat color fills with only one simple cel-shadow tone, thin dark outline (#29202B), no gradients, no photorealism, no 3D-render look and no painterly texture. When a character appears, draw a chibi standing idle in 3/4 front view from slightly above: oversized round head about 45% of total height, small body, simple dot or minimal facial features, arms relaxed, full body centered with generous margin and nothing cropped. When a portrait is requested, show the same chibi character head-and-shoulders with the face clearly readable. When a room appears, draw an isometric cutaway interior from slightly above with two walls visible. When the Subject line asks for a single wardrobe layer, show only that layer and no person. Keep silhouettes simple and readable at very small size. Use one solid flat light-grey background (#E6E6E6), no floor, shadow or props, unless the Subject line says 'full-scene background'. No text, letters, numbers, logos, UI or watermark unless the Subject line explicitly requests the words HOUSE EDGE or a blank UI template. One subject only; no extra characters. Subject: a single shop item only. Do NOT draw a person, head, face, hair or body. Show ONLY one pair of round tortoiseshell spectacles floating in the exact position and scale where glasses sit on the template face, in the upper-center of the canvas, as a clean catalog item. No other objects, no text or logos.
```

##### WRD-009 — “Yüzük 1 — altın mühür yüzüğü”

- **Dosya:** `wrd_ring_01.png`
- **Oran / hedef boyut:** 3:4 — en az 768×1024
- **Kullanım:** Dalga 2 kıyafet mağazası parça görseli: mağaza kartında ilgili bölgesi kırpılarak kullanılır; preview katmanı import aşamasında bu kaynaktan türetilir.
- **Referanslar:** `style_sheet_v01.png` (STY-001) + REF-A + REF-B + REF-C
- **Kabul:** Parça tek başına tam görünür, kişi yok; etiket/metin yok. Tam boy, kırpık yok; metin/rakam/harf/filigran yok; düz açık gri #E6E6E6 arka plan (şeffaflık verilirse o da kabul).
- **Prompt:**

```text
Flat-color 2.5D isometric PC tycoon game art set in a late-1980s fictional harbor city underground casino. Clean vector-like rounded shapes, flat color fills with only one simple cel-shadow tone, thin dark outline (#29202B), no gradients, no photorealism, no 3D-render look and no painterly texture. When a character appears, draw a chibi standing idle in 3/4 front view from slightly above: oversized round head about 45% of total height, small body, simple dot or minimal facial features, arms relaxed, full body centered with generous margin and nothing cropped. When a portrait is requested, show the same chibi character head-and-shoulders with the face clearly readable. When a room appears, draw an isometric cutaway interior from slightly above with two walls visible. When the Subject line asks for a single wardrobe layer, show only that layer and no person. Keep silhouettes simple and readable at very small size. Use one solid flat light-grey background (#E6E6E6), no floor, shadow or props, unless the Subject line says 'full-scene background'. No text, letters, numbers, logos, UI or watermark unless the Subject line explicitly requests the words HOUSE EDGE or a blank UI template. One subject only; no extra characters. Subject: a single shop item only. Do NOT draw a person, hand, finger or body. Show ONLY one chunky gold signet ring, large and clearly readable, placed in the right-middle area of the canvas where the template's left hand would be, as a clean catalog item. No other objects, no text or logos.
```

##### WRD-010 — “Yüzük 2 — taşlı gümüş yüzük”

- **Dosya:** `wrd_ring_02.png`
- **Oran / hedef boyut:** 3:4 — en az 768×1024
- **Kullanım:** Dalga 2 kıyafet mağazası parça görseli: mağaza kartında ilgili bölgesi kırpılarak kullanılır; preview katmanı import aşamasında bu kaynaktan türetilir.
- **Referanslar:** `style_sheet_v01.png` (STY-001) + REF-A + REF-B + REF-C
- **Kabul:** Parça tek başına tam görünür, kişi yok; etiket/metin yok. Tam boy, kırpık yok; metin/rakam/harf/filigran yok; düz açık gri #E6E6E6 arka plan (şeffaflık verilirse o da kabul).
- **Prompt:**

```text
Flat-color 2.5D isometric PC tycoon game art set in a late-1980s fictional harbor city underground casino. Clean vector-like rounded shapes, flat color fills with only one simple cel-shadow tone, thin dark outline (#29202B), no gradients, no photorealism, no 3D-render look and no painterly texture. When a character appears, draw a chibi standing idle in 3/4 front view from slightly above: oversized round head about 45% of total height, small body, simple dot or minimal facial features, arms relaxed, full body centered with generous margin and nothing cropped. When a portrait is requested, show the same chibi character head-and-shoulders with the face clearly readable. When a room appears, draw an isometric cutaway interior from slightly above with two walls visible. When the Subject line asks for a single wardrobe layer, show only that layer and no person. Keep silhouettes simple and readable at very small size. Use one solid flat light-grey background (#E6E6E6), no floor, shadow or props, unless the Subject line says 'full-scene background'. No text, letters, numbers, logos, UI or watermark unless the Subject line explicitly requests the words HOUSE EDGE or a blank UI template. One subject only; no extra characters. Subject: a single shop item only. Do NOT draw a person, hand, finger or body. Show ONLY one silver ring with one large teal gemstone, large and clearly readable, placed in the right-middle area of the canvas where the template's left hand would be, as a clean catalog item. No other objects, no text or logos.
```

##### WRD-011 — “Saat 1 — altın klasik”

- **Dosya:** `wrd_watch_01.png`
- **Oran / hedef boyut:** 3:4 — en az 768×1024
- **Kullanım:** Dalga 2 kıyafet mağazası parça görseli: mağaza kartında ilgili bölgesi kırpılarak kullanılır; preview katmanı import aşamasında bu kaynaktan türetilir.
- **Referanslar:** `style_sheet_v01.png` (STY-001) + REF-A + REF-B + REF-C
- **Kabul:** Parça tek başına tam görünür, kişi yok; etiket/metin yok. Tam boy, kırpık yok; metin/rakam/harf/filigran yok; düz açık gri #E6E6E6 arka plan (şeffaflık verilirse o da kabul).
- **Prompt:**

```text
Flat-color 2.5D isometric PC tycoon game art set in a late-1980s fictional harbor city underground casino. Clean vector-like rounded shapes, flat color fills with only one simple cel-shadow tone, thin dark outline (#29202B), no gradients, no photorealism, no 3D-render look and no painterly texture. When a character appears, draw a chibi standing idle in 3/4 front view from slightly above: oversized round head about 45% of total height, small body, simple dot or minimal facial features, arms relaxed, full body centered with generous margin and nothing cropped. When a portrait is requested, show the same chibi character head-and-shoulders with the face clearly readable. When a room appears, draw an isometric cutaway interior from slightly above with two walls visible. When the Subject line asks for a single wardrobe layer, show only that layer and no person. Keep silhouettes simple and readable at very small size. Use one solid flat light-grey background (#E6E6E6), no floor, shadow or props, unless the Subject line says 'full-scene background'. No text, letters, numbers, logos, UI or watermark unless the Subject line explicitly requests the words HOUSE EDGE or a blank UI template. One subject only; no extra characters. Subject: a single shop item only. Do NOT draw a person, arm, hand or body. Show ONLY one elegant gold wristwatch with a plain white face, two hands and no numerals, large and clearly readable, placed in the right-lower-middle area of the canvas where the template's left wrist would be, as a clean catalog item. No other objects, no text, numbers or logos.
```

##### WRD-012 — “Saat 2 — spor”

- **Dosya:** `wrd_watch_02.png`
- **Oran / hedef boyut:** 3:4 — en az 768×1024
- **Kullanım:** Dalga 2 kıyafet mağazası parça görseli: mağaza kartında ilgili bölgesi kırpılarak kullanılır; preview katmanı import aşamasında bu kaynaktan türetilir.
- **Referanslar:** `style_sheet_v01.png` (STY-001) + REF-A + REF-B + REF-C
- **Kabul:** Parça tek başına tam görünür, kişi yok; etiket/metin yok. Tam boy, kırpık yok; metin/rakam/harf/filigran yok; düz açık gri #E6E6E6 arka plan (şeffaflık verilirse o da kabul).
- **Prompt:**

```text
Flat-color 2.5D isometric PC tycoon game art set in a late-1980s fictional harbor city underground casino. Clean vector-like rounded shapes, flat color fills with only one simple cel-shadow tone, thin dark outline (#29202B), no gradients, no photorealism, no 3D-render look and no painterly texture. When a character appears, draw a chibi standing idle in 3/4 front view from slightly above: oversized round head about 45% of total height, small body, simple dot or minimal facial features, arms relaxed, full body centered with generous margin and nothing cropped. When a portrait is requested, show the same chibi character head-and-shoulders with the face clearly readable. When a room appears, draw an isometric cutaway interior from slightly above with two walls visible. When the Subject line asks for a single wardrobe layer, show only that layer and no person. Keep silhouettes simple and readable at very small size. Use one solid flat light-grey background (#E6E6E6), no floor, shadow or props, unless the Subject line says 'full-scene background'. No text, letters, numbers, logos, UI or watermark unless the Subject line explicitly requests the words HOUSE EDGE or a blank UI template. One subject only; no extra characters. Subject: a single shop item only. Do NOT draw a person, arm, hand or body. Show ONLY one chunky silver-and-navy sports wristwatch with a plain dark face, two hands and no numerals, large and clearly readable, placed in the right-lower-middle area of the canvas where the template's left wrist would be, as a clean catalog item. No other objects, no text, numbers or logos.
```

#### Dekor temaları — duvar/zemin kimliği (mobilya Blender'da)

Dekor eşyalarının kendileri Blender sprite'ıdır (D-24) ve bu listede değildir. Yapay zekâdan yalnız tema kimliğini taşıyan **duvar/zemin katmanı** istenir; tema amblemleri (DEC-005..008) hazır ikonlarla karşılandı (Bölüm 1).

##### DEC-001 — “Tema duvarı: Kahvehane”

- **Dosya:** `bgd_theme_wall_coffeehouse.png`
- **Oran / hedef boyut:** 16:9 — en az 1920×1080
- **Kullanım:** Tema uygulandığında odanın duvar/zemin kimlik katmanı; mobilya ve dekor eşyaları Blender sprite'larıyla üstüne gelir (D-24). Tema amblemleri DEC-005..008 hazır ikonlardır, bu yüzden burada istenmez.
- **Referanslar:** `style_sheet_v01.png` (STY-001) + REF-A + REF-B + REF-C
- **Kabul:** Sadece duvar/zemin tedavisi; boş çerçeveler/tabela şekilleri tamamen boş; eşya/insan/metin yok.
- **Prompt:**

```text
Flat-color 2.5D isometric PC tycoon game art set in a late-1980s fictional harbor city underground casino. Clean vector-like rounded shapes, flat color fills with only one simple cel-shadow tone, thin dark outline (#29202B), no gradients, no photorealism, no 3D-render look and no painterly texture. When a character appears, draw a chibi standing idle in 3/4 front view from slightly above: oversized round head about 45% of total height, small body, simple dot or minimal facial features, arms relaxed, full body centered with generous margin and nothing cropped. When a portrait is requested, show the same chibi character head-and-shoulders with the face clearly readable. When a room appears, draw an isometric cutaway interior from slightly above with two walls visible. When the Subject line asks for a single wardrobe layer, show only that layer and no person. Keep silhouettes simple and readable at very small size. Use one solid flat light-grey background (#E6E6E6), no floor, shadow or props, unless the Subject line says 'full-scene background'. No text, letters, numbers, logos, UI or watermark unless the Subject line explicitly requests the words HOUSE EDGE or a blank UI template. One subject only; no extra characters. Subject: full-scene background, one empty isometric cutaway wall-and-floor segment viewed from slightly above with two walls and a floor strip, showing only a decorative theme treatment: warm wood paneling on the lower wall, clean cream plaster above it, one thin line of small square tile trim, three completely blank framed rectangles on the upper wall, worn warm-brown floor strip at the bottom. Absolutely no furniture, people, movable decor, bottles, plants, pictures with content, text or signs with letters.
```

##### DEC-002 — “Tema duvarı: Neon kulüp”

- **Dosya:** `bgd_theme_wall_neonclub.png`
- **Oran / hedef boyut:** 16:9 — en az 1920×1080
- **Kullanım:** Tema uygulandığında odanın duvar/zemin kimlik katmanı; mobilya ve dekor eşyaları Blender sprite'larıyla üstüne gelir (D-24). Tema amblemleri DEC-005..008 hazır ikonlardır, bu yüzden burada istenmez.
- **Referanslar:** `style_sheet_v01.png` (STY-001) + REF-A + REF-B + REF-C
- **Kabul:** Sadece duvar/zemin tedavisi; boş çerçeveler/tabela şekilleri tamamen boş; eşya/insan/metin yok.
- **Prompt:**

```text
Flat-color 2.5D isometric PC tycoon game art set in a late-1980s fictional harbor city underground casino. Clean vector-like rounded shapes, flat color fills with only one simple cel-shadow tone, thin dark outline (#29202B), no gradients, no photorealism, no 3D-render look and no painterly texture. When a character appears, draw a chibi standing idle in 3/4 front view from slightly above: oversized round head about 45% of total height, small body, simple dot or minimal facial features, arms relaxed, full body centered with generous margin and nothing cropped. When a portrait is requested, show the same chibi character head-and-shoulders with the face clearly readable. When a room appears, draw an isometric cutaway interior from slightly above with two walls visible. When the Subject line asks for a single wardrobe layer, show only that layer and no person. Keep silhouettes simple and readable at very small size. Use one solid flat light-grey background (#E6E6E6), no floor, shadow or props, unless the Subject line says 'full-scene background'. No text, letters, numbers, logos, UI or watermark unless the Subject line explicitly requests the words HOUSE EDGE or a blank UI template. One subject only; no extra characters. Subject: full-scene background, one empty isometric cutaway wall-and-floor segment viewed from slightly above with two walls and a floor strip, showing only a decorative theme treatment: dark plum walls with two horizontal plain purple neon tube strips near the top (simple glowing tubes with no letters or shapes), glossy dark floor tiles at the bottom. Absolutely no furniture, people, movable decor, bottles, plants, pictures with content, text or signs with letters.
```

##### DEC-003 — “Tema duvarı: Retro Las Vegas”

- **Dosya:** `bgd_theme_wall_vegas.png`
- **Oran / hedef boyut:** 16:9 — en az 1920×1080
- **Kullanım:** Tema uygulandığında odanın duvar/zemin kimlik katmanı; mobilya ve dekor eşyaları Blender sprite'larıyla üstüne gelir (D-24). Tema amblemleri DEC-005..008 hazır ikonlardır, bu yüzden burada istenmez.
- **Referanslar:** `style_sheet_v01.png` (STY-001) + REF-A + REF-B + REF-C
- **Kabul:** Sadece duvar/zemin tedavisi; boş çerçeveler/tabela şekilleri tamamen boş; eşya/insan/metin yok.
- **Prompt:**

```text
Flat-color 2.5D isometric PC tycoon game art set in a late-1980s fictional harbor city underground casino. Clean vector-like rounded shapes, flat color fills with only one simple cel-shadow tone, thin dark outline (#29202B), no gradients, no photorealism, no 3D-render look and no painterly texture. When a character appears, draw a chibi standing idle in 3/4 front view from slightly above: oversized round head about 45% of total height, small body, simple dot or minimal facial features, arms relaxed, full body centered with generous margin and nothing cropped. When a portrait is requested, show the same chibi character head-and-shoulders with the face clearly readable. When a room appears, draw an isometric cutaway interior from slightly above with two walls visible. When the Subject line asks for a single wardrobe layer, show only that layer and no person. Keep silhouettes simple and readable at very small size. Use one solid flat light-grey background (#E6E6E6), no floor, shadow or props, unless the Subject line says 'full-scene background'. No text, letters, numbers, logos, UI or watermark unless the Subject line explicitly requests the words HOUSE EDGE or a blank UI template. One subject only; no extra characters. Subject: full-scene background, one empty isometric cutaway wall-and-floor segment viewed from slightly above with two walls and a floor strip, showing only a decorative theme treatment: teal and cream walls with simple geometric starburst pattern shapes painted flat on the wall, one large completely blank rounded sign panel shape mounted on the wall with no letters, cream floor strip at the bottom. Absolutely no furniture, people, movable decor, bottles, plants, pictures with content, text or signs with letters.
```

##### DEC-004 — “Tema duvarı: Saray lüksü”

- **Dosya:** `bgd_theme_wall_palace.png`
- **Oran / hedef boyut:** 16:9 — en az 1920×1080
- **Kullanım:** Tema uygulandığında odanın duvar/zemin kimlik katmanı; mobilya ve dekor eşyaları Blender sprite'larıyla üstüne gelir (D-24). Tema amblemleri DEC-005..008 hazır ikonlardır, bu yüzden burada istenmez.
- **Referanslar:** `style_sheet_v01.png` (STY-001) + REF-A + REF-B + REF-C
- **Kabul:** Sadece duvar/zemin tedavisi; boş çerçeveler/tabela şekilleri tamamen boş; eşya/insan/metin yok.
- **Prompt:**

```text
Flat-color 2.5D isometric PC tycoon game art set in a late-1980s fictional harbor city underground casino. Clean vector-like rounded shapes, flat color fills with only one simple cel-shadow tone, thin dark outline (#29202B), no gradients, no photorealism, no 3D-render look and no painterly texture. When a character appears, draw a chibi standing idle in 3/4 front view from slightly above: oversized round head about 45% of total height, small body, simple dot or minimal facial features, arms relaxed, full body centered with generous margin and nothing cropped. When a portrait is requested, show the same chibi character head-and-shoulders with the face clearly readable. When a room appears, draw an isometric cutaway interior from slightly above with two walls visible. When the Subject line asks for a single wardrobe layer, show only that layer and no person. Keep silhouettes simple and readable at very small size. Use one solid flat light-grey background (#E6E6E6), no floor, shadow or props, unless the Subject line says 'full-scene background'. No text, letters, numbers, logos, UI or watermark unless the Subject line explicitly requests the words HOUSE EDGE or a blank UI template. One subject only; no extra characters. Subject: full-scene background, one empty isometric cutaway wall-and-floor segment viewed from slightly above with two walls and a floor strip, showing only a decorative theme treatment: deep red paneled walls with thin gold trim lines, fixed classical pilaster shapes attached to the wall, dark marble floor strip at the bottom. Absolutely no furniture, people, movable decor, bottles, plants, pictures with content, text or signs with letters.
```

### Batch 3 — yapay zekâ istekleri (9 görsel)

#### Anlatım araçları (D-20)

##### NWS-001 — “Gazete manşeti şablonu (boş)”

- **Dosya:** `ui_newspaper_template.png`
- **Oran / hedef boyut:** 3:4 — en az 1152×1536
- **Kullanım:** Gece arası haber ekranının statik şablonu; manşet/gövde/fotoğraf altı yazıları Unity'de TMP ile üstüne yazılır. Kağıt dokusu istenirse hazır aday (OpenGameArt, yd — 'Sheet of Old Paper', CC0) ayrıca değerlendirilebilir; şablon düzeni bu görselle sabitlenir.
- **Referanslar:** `style_sheet_v01.png` (STY-001) + REF-A + REF-B + REF-C + WhatsApp Image 2026-12-11 at 19.11.43 (6).jpeg (gazete sayfa dili)
- **Kabul:** Tek bir harf/rakam/uydurma satır bile yok; fotoğraf çerçevesi içi tek koyu renk ve boş; tüm alanlar TMP yerleşimine uygun büyüklükte.
- **Prompt:**

```text
Flat-color 2.5D isometric PC tycoon game art set in a late-1980s fictional harbor city underground casino. Clean vector-like rounded shapes, flat color fills with only one simple cel-shadow tone, thin dark outline (#29202B), no gradients, no photorealism, no 3D-render look and no painterly texture. When a character appears, draw a chibi standing idle in 3/4 front view from slightly above: oversized round head about 45% of total height, small body, simple dot or minimal facial features, arms relaxed, full body centered with generous margin and nothing cropped. When a portrait is requested, show the same chibi character head-and-shoulders with the face clearly readable. When a room appears, draw an isometric cutaway interior from slightly above with two walls visible. When the Subject line asks for a single wardrobe layer, show only that layer and no person. Keep silhouettes simple and readable at very small size. Use one solid flat light-grey background (#E6E6E6), no floor, shadow or props, unless the Subject line says 'full-scene background'. No text, letters, numbers, logos, UI or watermark unless the Subject line explicitly requests the words HOUSE EDGE or a blank UI template. One subject only; no extra characters. Subject: a blank vintage newspaper front-page template graphic shown straight-on, portrait orientation, centered and filling most of the canvas on the grey background: one cream aged paper sheet with thin dark border rules, one empty wide masthead band at the top, one large empty headline area below it, one large empty dark-blue rectangular photo frame, several empty pale-grey column rectangles and one small empty quote box, every area completely blank. No letters, words, numbers, fake text lines, handwriting, logos, people or photographs anywhere. Leave clear empty space inside every frame for Unity text overlays.
```

##### PHN-001 — “Telefon ekranı şablonu (boş)”

- **Dosya:** `ui_phone_template.png`
- **Oran / hedef boyut:** 3:4 — en az 1152×1536
- **Kullanım:** Telefon görüşmesi anlatım ekranının cihaz gövdesi; konuşma balonları ve düğme yazıları Unity'de (Kenney UI Pack parçaları + TMP) üstüne kurulur.
- **Referanslar:** `style_sheet_v01.png` (STY-001) + REF-A + REF-B + REF-C + WhatsApp Image 2026-12-11 at 19.11.43 (5).jpeg (kişi/ilişki paneli dili)
- **Kabul:** Dönem cihazı hissi (kalın tuğla telefon); ekran ve tuşlarda tek glif yok; metin yok.
- **Prompt:**

```text
Flat-color 2.5D isometric PC tycoon game art set in a late-1980s fictional harbor city underground casino. Clean vector-like rounded shapes, flat color fills with only one simple cel-shadow tone, thin dark outline (#29202B), no gradients, no photorealism, no 3D-render look and no painterly texture. When a character appears, draw a chibi standing idle in 3/4 front view from slightly above: oversized round head about 45% of total height, small body, simple dot or minimal facial features, arms relaxed, full body centered with generous margin and nothing cropped. When a portrait is requested, show the same chibi character head-and-shoulders with the face clearly readable. When a room appears, draw an isometric cutaway interior from slightly above with two walls visible. When the Subject line asks for a single wardrobe layer, show only that layer and no person. Keep silhouettes simple and readable at very small size. Use one solid flat light-grey background (#E6E6E6), no floor, shadow or props, unless the Subject line says 'full-scene background'. No text, letters, numbers, logos, UI or watermark unless the Subject line explicitly requests the words HOUSE EDGE or a blank UI template. One subject only; no extra characters. Subject: a single chunky late-1980s brick mobile phone shown straight-on in front view, centered on the grey background with wide margins: thick dark navy casing with gold trim, one large completely blank cream screen in the upper half, neat rows of blank round physical buttons below the screen, one small blank speaker grille near the top. Absolutely no letters, numbers, icons, symbols, app shapes or text on the screen, buttons or casing. The screen interior must be completely empty for Unity UI overlays.
```

#### Büyük an ara sahneleri (D-20; çizgi roman yok)

##### CUT-001 — “Ara sahne: 1. basamak açılış gecesi”

- **Dosya:** `cut_opening_night_tier1.png`
- **Oran / hedef boyut:** 16:9 — en az 1920×1080
- **Kullanım:** Siyah bantlı kısa ara sahnenin (CutscenePlayer) arka planı; replikler Unity'de TMP ile yazılır, siyah bantlar Unity'de eklenir.
- **Referanslar:** `style_sheet_v01.png` (STY-001) + REF-A + REF-B + REF-C
- **Kabul:** Sahne 16:9 tam bleed; metin/UI/siyah bant yok; şiddet/abartı yok; karakterler küçük ve okunaklı.
- **Prompt:**

```text
Flat-color 2.5D isometric PC tycoon game art set in a late-1980s fictional harbor city underground casino. Clean vector-like rounded shapes, flat color fills with only one simple cel-shadow tone, thin dark outline (#29202B), no gradients, no photorealism, no 3D-render look and no painterly texture. When a character appears, draw a chibi standing idle in 3/4 front view from slightly above: oversized round head about 45% of total height, small body, simple dot or minimal facial features, arms relaxed, full body centered with generous margin and nothing cropped. When a portrait is requested, show the same chibi character head-and-shoulders with the face clearly readable. When a room appears, draw an isometric cutaway interior from slightly above with two walls visible. When the Subject line asks for a single wardrobe layer, show only that layer and no person. Keep silhouettes simple and readable at very small size. Use one solid flat light-grey background (#E6E6E6), no floor, shadow or props, unless the Subject line says 'full-scene background'. No text, letters, numbers, logos, UI or watermark unless the Subject line explicitly requests the words HOUSE EDGE or a blank UI template. One subject only; no extra characters. Subject: full-scene background, a cinematic wide isometric view inside the small warm tier-1 back room on its opening night: a tiny chibi player character standing proudly near the entrance holding up a key ring, a few tiny customers seated at plain tables, clean cream walls and glowing yellow bulbs, hopeful cozy mood, no text, UI, letterbox bars or watermark.
```

##### CUT-002 — “Ara sahne: Kulüp açılışı”

- **Dosya:** `cut_opening_club_tier2.png`
- **Oran / hedef boyut:** 16:9 — en az 1920×1080
- **Kullanım:** Siyah bantlı kısa ara sahnenin (CutscenePlayer) arka planı; replikler Unity'de TMP ile yazılır, siyah bantlar Unity'de eklenir.
- **Referanslar:** `style_sheet_v01.png` (STY-001) + REF-A + REF-B + REF-C
- **Kabul:** Sahne 16:9 tam bleed; metin/UI/siyah bant yok; şiddet/abartı yok; karakterler küçük ve okunaklı.
- **Prompt:**

```text
Flat-color 2.5D isometric PC tycoon game art set in a late-1980s fictional harbor city underground casino. Clean vector-like rounded shapes, flat color fills with only one simple cel-shadow tone, thin dark outline (#29202B), no gradients, no photorealism, no 3D-render look and no painterly texture. When a character appears, draw a chibi standing idle in 3/4 front view from slightly above: oversized round head about 45% of total height, small body, simple dot or minimal facial features, arms relaxed, full body centered with generous margin and nothing cropped. When a portrait is requested, show the same chibi character head-and-shoulders with the face clearly readable. When a room appears, draw an isometric cutaway interior from slightly above with two walls visible. When the Subject line asks for a single wardrobe layer, show only that layer and no person. Keep silhouettes simple and readable at very small size. Use one solid flat light-grey background (#E6E6E6), no floor, shadow or props, unless the Subject line says 'full-scene background'. No text, letters, numbers, logos, UI or watermark unless the Subject line explicitly requests the words HOUSE EDGE or a blank UI template. One subject only; no extra characters. Subject: full-scene background, a cinematic wide isometric view at the opening of a purple-neon warehouse club: a tiny chibi player character cutting a plain red ribbon at a wide doorway with both hands raised, purple neon glow on dark walls, a small crowd of tiny silhouetted customers applauding, festive but simple shapes, no text, UI, letterbox bars or watermark.
```

##### CUT-003 — “Ara sahne: Kumarhane açılışı”

- **Dosya:** `cut_opening_casino_tier3.png`
- **Oran / hedef boyut:** 16:9 — en az 1920×1080
- **Kullanım:** Siyah bantlı kısa ara sahnenin (CutscenePlayer) arka planı; replikler Unity'de TMP ile yazılır, siyah bantlar Unity'de eklenir.
- **Referanslar:** `style_sheet_v01.png` (STY-001) + REF-A + REF-B + REF-C
- **Kabul:** Sahne 16:9 tam bleed; metin/UI/siyah bant yok; şiddet/abartı yok; karakterler küçük ve okunaklı.
- **Prompt:**

```text
Flat-color 2.5D isometric PC tycoon game art set in a late-1980s fictional harbor city underground casino. Clean vector-like rounded shapes, flat color fills with only one simple cel-shadow tone, thin dark outline (#29202B), no gradients, no photorealism, no 3D-render look and no painterly texture. When a character appears, draw a chibi standing idle in 3/4 front view from slightly above: oversized round head about 45% of total height, small body, simple dot or minimal facial features, arms relaxed, full body centered with generous margin and nothing cropped. When a portrait is requested, show the same chibi character head-and-shoulders with the face clearly readable. When a room appears, draw an isometric cutaway interior from slightly above with two walls visible. When the Subject line asks for a single wardrobe layer, show only that layer and no person. Keep silhouettes simple and readable at very small size. Use one solid flat light-grey background (#E6E6E6), no floor, shadow or props, unless the Subject line says 'full-scene background'. No text, letters, numbers, logos, UI or watermark unless the Subject line explicitly requests the words HOUSE EDGE or a blank UI template. One subject only; no extra characters. Subject: full-scene background, a cinematic wide isometric view at the opening of a luxurious gold-and-red basement casino: a tiny elegant chibi player character standing on a small red carpet before a grand arched doorway, gold wall sconces glowing, tiny well-dressed customers entering, opulent but clean flat shapes, no text, UI, letterbox bars or watermark.
```

##### CUT-004 — “Ara sahne: İlk polis baskını”

- **Dosya:** `cut_first_raid.png`
- **Oran / hedef boyut:** 16:9 — en az 1920×1080
- **Kullanım:** Siyah bantlı kısa ara sahnenin (CutscenePlayer) arka planı; replikler Unity'de TMP ile yazılır, siyah bantlar Unity'de eklenir.
- **Referanslar:** `style_sheet_v01.png` (STY-001) + REF-A + REF-B + REF-C + WhatsApp Image 2026-12-11 at 19.11.43 (7).jpeg (baskın sahne dili)
- **Kabul:** Sahne 16:9 tam bleed; metin/UI/siyah bant yok; şiddet/abartı yok; karakterler küçük ve okunaklı.
- **Prompt:**

```text
Flat-color 2.5D isometric PC tycoon game art set in a late-1980s fictional harbor city underground casino. Clean vector-like rounded shapes, flat color fills with only one simple cel-shadow tone, thin dark outline (#29202B), no gradients, no photorealism, no 3D-render look and no painterly texture. When a character appears, draw a chibi standing idle in 3/4 front view from slightly above: oversized round head about 45% of total height, small body, simple dot or minimal facial features, arms relaxed, full body centered with generous margin and nothing cropped. When a portrait is requested, show the same chibi character head-and-shoulders with the face clearly readable. When a room appears, draw an isometric cutaway interior from slightly above with two walls visible. When the Subject line asks for a single wardrobe layer, show only that layer and no person. Keep silhouettes simple and readable at very small size. Use one solid flat light-grey background (#E6E6E6), no floor, shadow or props, unless the Subject line says 'full-scene background'. No text, letters, numbers, logos, UI or watermark unless the Subject line explicitly requests the words HOUSE EDGE or a blank UI template. One subject only; no extra characters. Subject: full-scene background, a cinematic wide isometric view of a police raid inside a casino room: three tiny chibi police officers with flashlights entering through a doorway, tiny customers frozen in surprise at tables, the tiny chibi player character calmly raising both empty hands, dramatic beams of flashlight in dark air, tense but completely non-violent with no weapons visible, no text, UI, letterbox bars or watermark.
```

##### CUT-005 — “Ara sahne: Haciz”

- **Dosya:** `cut_foreclosure.png`
- **Oran / hedef boyut:** 16:9 — en az 1920×1080
- **Kullanım:** Siyah bantlı kısa ara sahnenin (CutscenePlayer) arka planı; replikler Unity'de TMP ile yazılır, siyah bantlar Unity'de eklenir.
- **Referanslar:** `style_sheet_v01.png` (STY-001) + REF-A + REF-B + REF-C
- **Kabul:** Sahne 16:9 tam bleed; metin/UI/siyah bant yok; şiddet/abartı yok; karakterler küçük ve okunaklı.
- **Prompt:**

```text
Flat-color 2.5D isometric PC tycoon game art set in a late-1980s fictional harbor city underground casino. Clean vector-like rounded shapes, flat color fills with only one simple cel-shadow tone, thin dark outline (#29202B), no gradients, no photorealism, no 3D-render look and no painterly texture. When a character appears, draw a chibi standing idle in 3/4 front view from slightly above: oversized round head about 45% of total height, small body, simple dot or minimal facial features, arms relaxed, full body centered with generous margin and nothing cropped. When a portrait is requested, show the same chibi character head-and-shoulders with the face clearly readable. When a room appears, draw an isometric cutaway interior from slightly above with two walls visible. When the Subject line asks for a single wardrobe layer, show only that layer and no person. Keep silhouettes simple and readable at very small size. Use one solid flat light-grey background (#E6E6E6), no floor, shadow or props, unless the Subject line says 'full-scene background'. No text, letters, numbers, logos, UI or watermark unless the Subject line explicitly requests the words HOUSE EDGE or a blank UI template. One subject only; no extra characters. Subject: full-scene background, a cinematic wide isometric view of a somber foreclosure inside a dim empty casino room: two tiny debt-collector silhouettes carrying one covered slot machine toward a doorway, one tiny chibi player character watching sadly with lowered head, stacked cardboard boxes and one blank paper notice taped to the closed door with no writing on it, cold blue-grey palette, quiet and respectful mood, no violence, no text, UI, letterbox bars or watermark.
```

##### CUT-006 — “Ara sahne: Şehir sıralamasında 1 numara”

- **Dosya:** `cut_rank_one.png`
- **Oran / hedef boyut:** 16:9 — en az 1920×1080
- **Kullanım:** Siyah bantlı kısa ara sahnenin (CutscenePlayer) arka planı; replikler Unity'de TMP ile yazılır, siyah bantlar Unity'de eklenir.
- **Referanslar:** `style_sheet_v01.png` (STY-001) + REF-A + REF-B + REF-C
- **Kabul:** Sahne 16:9 tam bleed; metin/UI/siyah bant yok; şiddet/abartı yok; karakterler küçük ve okunaklı.
- **Prompt:**

```text
Flat-color 2.5D isometric PC tycoon game art set in a late-1980s fictional harbor city underground casino. Clean vector-like rounded shapes, flat color fills with only one simple cel-shadow tone, thin dark outline (#29202B), no gradients, no photorealism, no 3D-render look and no painterly texture. When a character appears, draw a chibi standing idle in 3/4 front view from slightly above: oversized round head about 45% of total height, small body, simple dot or minimal facial features, arms relaxed, full body centered with generous margin and nothing cropped. When a portrait is requested, show the same chibi character head-and-shoulders with the face clearly readable. When a room appears, draw an isometric cutaway interior from slightly above with two walls visible. When the Subject line asks for a single wardrobe layer, show only that layer and no person. Keep silhouettes simple and readable at very small size. Use one solid flat light-grey background (#E6E6E6), no floor, shadow or props, unless the Subject line says 'full-scene background'. No text, letters, numbers, logos, UI or watermark unless the Subject line explicitly requests the words HOUSE EDGE or a blank UI template. One subject only; no extra characters. Subject: full-scene background, a cinematic wide isometric celebration scene inside a gold-and-red casino hall: a tiny chibi player character standing proudly on a small podium, simple confetti shapes falling, a tiny cheering crowd of customers around, one plain gold trophy cup beside the podium with no numbers or letters on it, warm golden light, no text, UI, letterbox bars or watermark.
```

##### SCR-002 — “Kariyer özeti illüstrasyonu”

- **Dosya:** `bg_career_summary.png`
- **Oran / hedef boyut:** 16:9 — en az 1920×1080
- **Kullanım:** 60. gece ve erken bitişlerde gösterilen kariyer özeti ekranı arka planı; istatistikler Unity'de TMP ile üstüne yazılır.
- **Referanslar:** `style_sheet_v01.png` (STY-001) + REF-A + REF-B + REF-C + WhatsApp Image 2026-12-11 at 19.11.43 (8).jpeg (gece sonu ekran dili)
- **Kabul:** Üst yarı koyu ve tamamen boş (istatistik alanı); oyuncu karakteri alt yarıda; metin/rakam yok.
- **Prompt:**

```text
Flat-color 2.5D isometric PC tycoon game art set in a late-1980s fictional harbor city underground casino. Clean vector-like rounded shapes, flat color fills with only one simple cel-shadow tone, thin dark outline (#29202B), no gradients, no photorealism, no 3D-render look and no painterly texture. When a character appears, draw a chibi standing idle in 3/4 front view from slightly above: oversized round head about 45% of total height, small body, simple dot or minimal facial features, arms relaxed, full body centered with generous margin and nothing cropped. When a portrait is requested, show the same chibi character head-and-shoulders with the face clearly readable. When a room appears, draw an isometric cutaway interior from slightly above with two walls visible. When the Subject line asks for a single wardrobe layer, show only that layer and no person. Keep silhouettes simple and readable at very small size. Use one solid flat light-grey background (#E6E6E6), no floor, shadow or props, unless the Subject line says 'full-scene background'. No text, letters, numbers, logos, UI or watermark unless the Subject line explicitly requests the words HOUSE EDGE or a blank UI template. One subject only; no extra characters. Subject: full-scene background, a celebratory isometric night scene viewed from slightly above: a lone elegant chibi player character in his best outfit standing proudly before a grand gold-and-red casino entrance, simple confetti shapes in the air, distant harbor lights, warm golden light against a deep dark blue night, with the entire upper half of the image left as dark uncluttered empty sky reserved for statistics text overlay. No text, numbers, UI, watermark or extra characters.
```

## Özet — ihtiyaçlar hazır asset / yapay zekâ dağılımı

| Batch | Toplam ihtiyaç | Hazır asset ile karşılanan | Yapay zekâ ile üretilecek |
|---|---:|---:|---:|
| Batch 0 | 1 | 0 | 1 |
| Batch 1 | 63 | 27 | 36 |
| Batch 2 | 41 | 4 | 37 |
| Batch 3 | 9 | 0 | 9 |
| **Toplam** | **114** | **31** | **83** |

Batch ayrıntıları:

- **Batch 0 (stil çapası):** 1 yapay zekâ görseli (STY-001).
- **Batch 1 (Dalga 1 zorunlu):** 27 hazır ihtiyaç — HUD ikonları (9), 13 anlık olay ikonu, kart yüzleri ve arka yüzü (2 paket ihtiyacı), başlık ve gövde fontu (2), UI panel seti (1) — ve 36 yapay zekâ görseli: oyuncu katmanları (17), Dalga 1 personeli (5), müşteri arşetipleri (6), Kara Necmi portreleri (3), ana menü/yükleme illüstrasyonu (1), logo (1), 1. basamak oda arka planları (2) ve sokak sahnesi (1).
- **Batch 2 (Dalga 2):** 4 hazır ihtiyaç — 4 tema amblemi — ve 37 yapay zekâ görseli: diğer personel rolleri (5), tekrar eden karakter portreleri (12; Komiser Haydar, Tefeci Rıza, Hasan Amca ve 3 rakip patron × 2 ifade), şehir haritası (1), 2. ve 3. basamak arka planları (3), kıyafet mağazası parçaları (12), tema duvar katmanları (4).
- **Batch 3 (Dalga 3):** 0 hazır ihtiyaç ve 9 yapay zekâ görseli: gazete şablonu (1), telefon şablonu (1), büyük an ara sahneleri (6), kariyer özeti illüstrasyonu (1).

Destek (yardımcı) hazır glifler: EVT-002'deki uyarı üçgeni için mdi:alert glifi de aynı Iconify MDI setindendir ve indirme görevinde 512px PNG olarak eklenecektir; sayacı değiştirmez, EVT-002'nin bileşenidir.

Kapanış notları:

- Animasyon kareleri istenmedi; karakterler tek idle poz + Unity tween/bob ile canlandırılır.
- Dinamik metinler (olay kartları, gazete yazıları, telefon balonları, istatistikler) görsellerde yer almaz; Unity TextMeshPro ile yazılır. LOG-001'deki logo yazısı tek istisnadır.
- İkonların/tema amblemlerinin renkleri ve kart arka yüzü tint'i import aşamasında uygulanır; hazır asset'lerin lisans kayıtları `CREDITS.md`'ye Bölüm 1'deki yazar/lisans bilgisiyle işlenir.

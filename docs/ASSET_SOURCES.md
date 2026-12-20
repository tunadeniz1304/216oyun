# Ücretsiz Asset Kaynakları — Referans Dokümanı (Unity / Casino Temalı 3D Oyun)

> **Durum:** Araştırma notu, 14 Aralık 2026'da hazırlanmıştır.
> **Kapsam:** 3D model, PBR doku/materyal, HDRI/skybox, 2D/UI/ikon, ses efekti,
> müzik, font, karakter rig/animasyonu ve VFX/partikül için ücretsiz
> kaynaklar. Ticari satış **şu an yok**; ancak lisanslar yine de her asset
> için kayıt altına alınmalıdır (`CREDITS.md` + lisans metni arşivi), çünkü
> oyun ileride ücretli/paralı içerik barındırabilir.
>
> **Test yöntemi:** Bu dokümandaki "Test" notları yalnızca küçük GET
> istekleriyle (boyutu sınırlamak için yer yer `Range` başlıklı) doğrulanmıştır.
> Hiçbir asset indirilip çalıştırılmamış, projeye eklenmemiştir. HTTP kodları
> ve dönen alanlar test sırasında gözlemlenen gerçek cevaplardır.

## Genel ilkeler

1. **Lisans asset bazlıdır.** Kaynak sitenin adı tek başına yeterli değildir:
   Sketchfab, OpenGameArt, Poly Pizza, itch.io, CGTrader, Fab ve Freesound'da
   aynı sitedeki iki model farklı lisanslara sahip olabilir. Lisansı indirme
   sayfasından/lisans dosyasından aynen kaydedin.
2. **Varsayılan filtre:** `CC0`, `CC-BY` (atıfla) ve OFL/Apache font lisansları
   kabul edilebilir. `CC-BY-SA`, `CC-BY-NC`, `CC-BY-ND` ve "editorial use only"
   işaretli içerikler **varsayılan olarak kullanılmaz** (ticari kullanım,
   türev üretme ve yeniden dağıtım koşulları risklidir).
3. **Mağaza lisansları ≠ açık lisans.** Unity Asset Store, Fab, CGTrader,
   TurboSquid ve Mixamo'daki "ücretsiz" içerikler genelde "oyunun içine
   gömülü kullan, dosyayı tek başına dağıtma" koşulludur. Açık kaynak kodlu
   (CC0/CC-BY) içeriklerden farklı yönetilirler.
4. **Unity tarafında format:** FBX/OBJ doğrudan açılır. GLB/glTF için
   [glTFast](https://github.com/atteneder/glTFast) paketi (MIT) önerilir.
   SVG Unity tarafından doğrudan desteklenmez; PNG'ye çevrilmesi gerekir.
   Fontta TTF tercih edin (WOFF2 kullanılmaz).
5. **Casino boşluğu:** Araştırmada CC0 lisanslı, tam bir "rulet + slot +
   poker masası + fiş + kart" paketi bulunamadı. Hazır casino sahneleri
   Sketchfab/CGTrader/TurboSquid/Fab'da parça parça ve çoğu ücretli/parça
   lisanslı. Gerçekçi strateji: basit geometriyi (rulet çarkı, masa, slot
   gövdesi, fiş, zar) Blender'da prosedürel modellemek, yüzeylere CC0 PBR
   (Poly Haven / ambientCG) uygulamak, kartları/dice ikonlarını Kenney ve
   game-icons.net'ten almak, sesleri Kenney'nin casino SFX paketinden
   başlatmaktır.

---

## 1. 3D Modeller

| Kaynak | Tipik lisans | Hesap / token | Otomatik indirme (test sonucu) | Formatlar | Casino uygunluğu |
|---|---|---|---|---|---|
| [Sketchfab](https://sketchfab.com) | Model bazlı: CC0, CC-BY, editorial vb. (özel "AI ile eğitmeyin" kısıtı da olabilir) | Arama: yok. İndirme: Sketchfab hesabı + kişisel API token gerekir | **Arama anonim çalışır:** `GET https://api.sketchfab.com/v3/search?type=models&q=casino&downloadable=true&count=2` → HTTP 200, ilk sonuç "Gameready Casino scene" (`isDownloadable=true`). **İndirme endpoint'i tokensiz 401** döndü (`GET /v3/models/{uid}/download` → "Authentication credentials were not provided"). Dokümana göre token ile bu endpoint imzalı glTF/USDZ indirme URL'leri JSON olarak döner — dosyayı indirmedik, yalnız endpoint davranışını doğruladık. Token bu projede `C:\Users\tuna9\.sketchfab_token` dosyasından okunacaktır (bkz. "Token/hesap" bölümü; dosya bu test anında makinede bulunamadı) | glTF/glb arşivi, USDZ (modelden modele değişir), önizleme görselleri | **En iyi hazır casino kaynağı:** rulet, blackjack/craps masası, slot makinesi modellere (ör. "Toy French Roulette", "Lucky Slot Machine", Casino Roulette serileri) arama sonuçlarında rastlandı. Her modelde lisans + indirilebilirlik tek tek doğrulanmalı; CC0/CC-BY filtreleyin |
| [Poly Haven](https://polyhaven.com) | **CC0** (tüm asset'ler; API kullanımı ayrı API koşullarına tabidir) | Yok | **Mükemmel:** `GET https://api.polyhaven.com/assets?t=models` → 200. `GET /files/{id}` → 200 ve model için `blend`, `gltf`, `fbx`, `usd` + doku haritalarını (1k/2k/4k) nesne olarak döner (`ArmChair_01` id'sinde doğrulandı). İmzalı URL gerekmez; dönen `url` alanları doğrudan dosyaya gider | glTF, FBX, Blend, USD + PBR dokular (PNG/JPG) | Kütüphane küçük ve mobilya ağırlıklı (koltuk, masa, lamba…). Casino salonu dekoru ve masa/sandalye için uygun; rulet/slot modeli pratikte yok |
| [Kenney](https://kenney.nl/assets) (3D kitler) | **CC0** — atıf gerekmez (istenirse "Kenney.nl" yazılır) | Yok | Orta zorlukta, doğrulandı: Sayfa HTML'i tarayıcı User-Agent ile 200 (varsayılan curl UA 403 verdi). İndirme butonu, sayfadaki `data-download-id` ile `GET https://kenney.nl/download-link/{id}` çağırır. Aynı oturumun çerezi + Referer olmadan 403 JSON döndü; sayfa + çerez + Referer ile 200 ve içinde imzalı `/download/{id}/{hash}` URL'i olan JSON alındı (URL/hash bu dokümana kopyalanmadı). Otomasyon: sayfayı UA'li çek → id'yi bul → aynı oturumla download-link → imzalı URL'den zip | Pakete göre: FBX, OBJ, glTF (3D kitler); PNG (2D); OGG (ses kitleri). Zip paketler | 3D kitlerin çoğu mimari/prop temalı (City, Furniture, Nature…). "Board Game Pack" (490 asset) ve "Playing Cards Pack" (270 asset, kart + zar) 2D'dir. Casino'ya özel 3D set yok; genel prop/çevre için çok uygun |
| [Quaternius](https://quaternius.com/) | **CC0** (paket sayfalarında belirtilir) | Yok (bazı paketler itch.io'da "name your own price", 0 USD ile alınabilir; Pro/Source katmanları isteğe bağlı ücretli) | API yok. Site HTML 200 (test edildi). Zip'ler paket sayfalarından / itch.io / Google Drive bağlantılarından / OpenGameArt aynalarından alınır. Sayfa kazıma ile bağlantılar bulunabilir ama resmi API yoktur | FBX, OBJ, Blend, glTF (pakete göre) | Ortaçağ/sci-fi/rpg prop'ları ve karakterler ağırlıklı. Casino'ya doğrudan uygun set yok; krupiye karakteri ve genel prop için karakter/animasyon tarafında değerli (bkz. Animasyon) |
| [KayKit](https://kaylousberg.itch.io/) (Kay Lousberg) — ek kaynak | **CC0** | Yok (itch.io sayfasından indirilir; itch bazen giriş isteyebilir) | API yok; itch sayfaları HTTP 200 (test). Paketler OpenGameArt ve Godot Asset Library'de de aynalanır | OBJ, FBX, glTF | Furniture Bits (mobilya), Dungeon/Medieval Builder gibi paketler salon dekoruna kısmen uyarlanabilir; casino'ya özel değil |
| [Poly Pizza](https://poly.pizza) | Model bazlı: CC0 ve CC-BY ağırlıklı; CC-BY-SA / NC / ND modeller de var — **alanı kontrol edin** | **Ücretsiz hesap + API anahtarı gerekir** (`X-Auth-Token` başlığı) | Anahtarsız test: `GET https://api.poly.pizza/v1.1/search/casino` ve `/v1/search/casino` → **401** "You need an API key to do that dingus". Anahtar ile arama + model başına `licence` alanı döner (dokümanlar üçüncü taraf kaynaklarda anlatılmakta; resmi docs sayfası doğrulanamadı) | glb/glTF ağırlıklı (Google Poly mirası) | Düşük poligonlu model deposu (~10.000+ model). Casino aramasında sonuç sınırlı olabilir; denemeye değer ama 3D casino için ana kaynak olmamalı |
| [OpenGameArt](https://opengameart.org) (3D) | Asset bazlı: CC0, OGA-BY, CC-BY, CC-BY-SA, GPL vb. karışık | İndirme: yok. Yükleme: hesap | Resmi API bulunamadı (`/api/v1/search` denemesi 404). Arama HTML sayfası 200, RSS 200 (test). İçerik sayfasındaki dosya bağlantıları doğrudan dosya URL'leridir; kazıma mümkündür | FBX, OBJ, Blend, glTF (yükleyene göre) | 3D casino içeriği seyrek. Buna karşılık Kenney/Quaternius/KayKit paketlerinin faydalı aynaları burada durur; ayrıca "54 casino sound effects" (Kenney, CC0, OGG) gibi casino'ya özel işler 2D/ses tarafında bulunur |
| [itch.io](https://itch.io/game-assets/free) | **Her yayıncının kendi koşulları** — tek tip lisans yok. Sıklıkla: "oyununda kullan, tek başına dosyaları satma/dağıtma" | Paket başına değişir (çoğu girişsiz, bazıları hesap ister) | Resmi, belgelenmiş public arama/indirme API'si yok (butler, yükleme aracıdır). Ücretsiz asset listesi ve tag sayfaları HTML olarak 200 döndü (test: `/game-assets/free`, `/games/tag-casino`). Otomasyon ancak sayfa kazıma düzeyindedir; paket lisansı sayfada tek tek okunmalı | Yayıncıya göre değişken (FBX/glb/zip paketleri yaygın) | Casino tag'li ücretli/ücretsiz paketler vardır ama lisans heterojendir; KayKit ve Kenney paketlerinin itch sürümleri CC0 olarak özellikle işaretlidir |
| [Unity Asset Store](https://assetstore.unity.com) (ücretsizler) | Standart Unity EULA veya "Restricted Asset"/özel lisans; Unity'nin kendi paketinde Unity Companion License | **Unity ID hesabı gerekir** | Otomatik indirme yok (desteklenmeyen yollar dışında). Paket sayfası testte 301 (slug'a yönlendirme) döndü; gerçek indirme Unity Editor içindeki Asset Store/Package Manager üzerinden, lisans kabulüyle olur | Unity dokümanlarıyla gömülü `.unitypackage` içeriği (FBX, prefab, doku, shader…) | Envanter geniş; ücretsiz VFX ve ortam paketleri mevcut. Lisans, asset'i oyunun **içine gömülü** kullanımına izin verir; ham dosyaları ayrı dağıtmak/izole çıkarmak yasaktır. Otomasyon hattına uygun değildir, elle seçim için saklanmalı |
| [Fab (Epic)](https://www.fab.com) | Kategori bazlı: Standard (ücretsiz/satılık) ve CC-BY (ücretsiz) lisans tipleri; ayrıca Epic'in kendi ücretsiz içerikleri | **Epic Games hesabı gerekir** | Public API doğrulanamadı (`/api/seller/v1/search` denemesi 404; site HTML'i 200 döndü). Ücretsiz lisansı kütüphaneye "Add to My Library" ile eklemek gerekir. Motor kısıtı olabileceğinden (CC-BY katmanının Unreal'a özgü olduğuna dair notlar var) Unity'de kullanmadan önce her asset'in lisans tipini kaydetmek şarttır | FBX, glTF/glb, Unreal paketi vb. (listeye göre) | Casino/mağaza içi setler ve Megascans gibi taranmış PBR varlıklar mevcut; ancak lisans tipi başına motor kısıtı riski nedeniyle CC0/CC-BY kaynaklardan geride planlanmalı |
| [BlenderKit](https://www.blenderkit.com) | **Royalty Free** veya **CC0** — asset başına değişir, lisans bilgisi asset ile saklanmalıdır | Ücretsiz planda addon üzerinden kullanım; ücretli Full plan ek içeriğe erişim verir | Resmi belgelenmiş public API bulunamadı: denenen `/api/v3/models/?search=casino` ve `/api/v3/search/?search=casino` → 404 HTML. Asıl yol Blender addon'udur (site üzerinden doğrudan dosya indirilemez). Blender sahnesinden FBX/glTF dışa aktarımı otomasyonun parçası olur | Native `.blend`; diğer uygulamalara dönüşüm (örn. glb) eklentiyle | Masa, sandalye, lamba, iç mekan prop'ları için geniş katalog; materyal/HDRI tarafı da zengin (bkz ilgili bölümler). Casino'ya özel set beklenmemeli |
| [CGTrader (free)](https://www.cgtrader.com/free-3d-models) | Model bazlı: Royalty-Free, CC (çoğu CC-BY; CC-BY-NC modelleri de var), editorial işaretliler | **Hesap gerekir** | API yok; bot koruması testte seçim sayfası 202 (boş içerik) döndü. Otomasyon için uygun değil | FBX, OBJ, Blend, glTF/glb (modele göre) | Casino koleksiyonları ("Casino Collection 3D", "Casino Interior Asset Pack", poker fişi/rulet setleri) ağırlıklı **ücretli**. Ücretsiz tarafta tekil parçalar (örn. poker fişi) var; lisansı model sayfasından kaydetmek şart |
| [TurboSquid (free)](https://www.turbosquid.com) | Model bazlı royalty-free/editorial; ücretsiz modellerde de "ince gömülü kullanım" koşulları geçerli | **Hesap gerekir** | API yok; bot koruması testte 403 döndü. Otomasyon için uygun değil | FBX, OBJ, 3DS, C4D vb. | Casino koleksiyonları mevcut ancak ağırlıklı ücretli; ücretsiz casino parçaları sınırlı. Elle seçim kaynağı olarak not edin |
| [Smithsonian Open Access 3D](https://3d.si.edu) | Medya dosyası sağlanan öğelerde **CC0** (bazı öğelerde yalnızca metin CC0'dır, medya yoktur; üçüncü taraf haklar ayrıca saklı olabilir) | **API anahtarı gerekir** (api.si.edu / api.data.gov kaydı) | Test: `GET https://api.si.edu/openaccess/api/v1.0/search?q=casino&api_key=demo` → **403** `API_KEY_INVALID` (demo anahtarı geçersiz). Anahtar alınırsa arama + medya URL'leri döner; 3D görüntüleyici sayfası bot korumasında (403) | glTF, GLB, OBJ (150k ve tam çözünürlük varyantları) | Casino ile doğrudan ilgisiz; tarihi eserler/müze objeleri. Arka plan prop'u veya doku referansı olarak niş kullanım |
| [NASA 3D Resources](https://nasa3d.arc.nasa.gov) | **CC0 etiketi değil** — NASA medya kullanım yönergeleri geçerli (genelde telifsiz; NASA amblemi/endorsement kısıtı var) | Yok | Resmi NASA 3D API'si bulunamadı. En iyi otomasyon yolu GitHub aynası: `GET https://api.github.com/repos/nasa/NASA-3D-Resources/contents/` → 200, klasör/dosya yapısı JSON. `images-api.nasa.gov` ayrıca fotoğraf araması için anahtarsız çalışır (`q=casino` araması Las Vegas gece fotoğrafını döndürdü — 2D tarafında not edilmiştir) | Model başına değişken: glb/stl/fbx/obj/zip (sitede belirtilir) | Casino ile ilgisiz (uzay araçları vb.). Yalnızca uzay temalı bir slot/oyun istenirse veya doku referansı için |
| [Khronos glTF Sample Assets](https://github.com/KhronosGroup/glTF-Sample-Assets) — ek kaynak | **Model bazlı** (çoğu CC-BY 4.0, bazısı CC0); her modelin kendi `metadata.json` ve repo kökündeki `.reuse/reuse.spdx` dosyası lisansı verir | Yok | **GitHub üzerinden tam otomasyon:** `GET https://api.github.com/repos/KhronosGroup/glTF-Sample-Assets/contents/Models` → 200; dosyalar raw URL ile çekilebilir | glTF, GLB | Casino'ya özel değil; kadeh/şişe gibi sahne objeleri ve "doğru glTF örneği" testleri için. Lisans klasör bazında değiştiği için örnek seçiminde dikkat |

## 2. Dokular / PBR Materyaller

| Kaynak | Tipik lisans | Hesap / token | Otomatik indirme (test sonucu) | Formatlar | Casino uygunluğu |
|---|---|---|---|---|---|
| [Poly Haven](https://polyhaven.com/textures) | **CC0** | Yok | 1. bölümdeki API: `assets?t=textures` + `files/{id}` → harita başına 1k/2k/4k URL'leri (testte model tarafında doğrulandı; doku tarafı aynı şema) | PNG/JPG haritalar: albedo, normal (DX/GL), roughness, metalness, displacement vb. | **Birinci tercih:** ahşap (masa kenarı), mermer (lobi/zemin), deri (koltuk), kumaş/halı, pirinç/metal (rulet çarkı detayları) aramaları `tags` ile API'den yapılabilir |
| [ambientCG](https://ambientcg.com) | **CC0** | Yok | **Mükemmel:** `GET https://ambientcg.com/api/v2/full_json?id=wood098&include=downloadData` → 200; kayıtta `downloadFolders` ve `maps` (color, displacement, normal, roughness) alanları var. v1 bakımsız; v2 önerilir. v3 denemesinde `assets` uç noktası `include` verilmezse yalnızca id listesi döndürdü (200). Unity için hazır olmayan importer (üçüncü taraf) projeleri mevcut | PNG/JPG haritalar (çözünürlüğe göre), yer yer EXR | **Birinci tercih (Poly Haven ile eşdeğer):** ahşap, mermer, deri, metal, kumaş/halı greni poker masası keçesine prosedürel olarak en yakın sonucu verir; arama API üzerinden `category`/`q` ile yapılabilir |
| [BlenderKit (materials)](https://www.blenderkit.com) | Royalty Free veya CC0 (asset başına) | Ücretsiz plan + Blender addon | Otomatik API yok; addon üzerinden `.blend` materyal + addon ile indirilir, Blender'dan doku dışa aktarımı manuel adımdır | Mix/procedural + görsel haritalar (`.blend` içinde) | Geniş materyal kataloğu; casino yüzeyi aramasında aday ama otomasyon hattına girmesi maliyetli |
| [OpenGameArt (textures)](https://opengameart.org) | Asset bazlı (CC0/CC-BY/CC-BY-SA…) | Yok | Sayfa HTML + RSS (test 200); dosya URL'leri içerik sayfalarında doğrudan | PNG/JPG/TGA | Küçük doku aramalarında yedek kaynak; lisans tek tek kontrol edilmeli |
| [Texture.com / textures başlıca alternatifler](https://www.textures.com) — not | Çoğu içerik "kendi projenizde kullanın, yeniden dağıtmayın" tipi kısıtlı lisans | Hesap gerekir (ücretsiz katman sınırlı) | Lisans koşulları CC0/CC-BY olmadığı için varsayılan listeye alınmadı; yalnız lisansı sayfasında açıkça izin veren içerikler ayrıca değerlendirilebilir | PNG/JPG | Bu dokümanda otomasyon hattı olarak önerilmez; lisans riski |
| [Smithsonian / Met / Cleveland (fotoğraf dokular)](https://www.si.edu/openaccess) | Çoğu CC0 (öğe başına doğrulanmalı) | Smithsonian: API anahtarı. Met/Cleveland: anahtar yok | Met `v1.1/search` anahtarsız 200 (164 sonuç casino anahtar kelimesinde; eski v1 ucu 410 ile emekli). Cleveland anahtarsız 200 ve kayıtta `share_license_status: "CC0"` görüldü (2026-12-14 testleri) | JPG (baskı/tarama fotoğrafları) | 3D dokudan çok referans görseli olarak: eski kumarhane fotoğrafları, kart desteleri, tarihi objeler. Oyun içi doku kaynağı olarak ikincil |

## 3. HDRI / Skybox

| Kaynak | Tipik lisans | Hesap / token | Otomatik indirme (test sonucu) | Formatlar | Casino uygunluğu |
|---|---|---|---|---|---|
| [Poly Haven (HDRI)](https://polyhaven.com/hdris) | **CC0** | Yok | `GET https://api.polyhaven.com/assets?t=hdris` → 200 (büyük JSON). `files/{id}` → `hdri` altında 1k…24k bağlantıları + `tonemapped`/`colorchart` (test: `aarfontein_dawn`) | EXR/HDR (+ tonemapped JPG önizleme) | İç mekan HDRI'ları lobi/arkaplan için sınırlı; casino genelde kapalı sahne kurar. Dış çekim/çevresel ışık veya mağaza vitrini sahnesinde yararı olur |
| [BlenderKit (HDRI)](https://www.blenderkit.com) | Royalty Free / CC0 (asset başına) | Ücretsiz plan + addon | API yok; addon üzerinden | EXR/HDR | HDRI kataloğu geniş; salon ışıklandırması için aday ama otomasyon zayıf |
| [ambientCG](https://ambientcg.com) | **CC0** | Yok | v2 API ile aynı yol (katalogda HDRI türü) | EXR | HDRI tarafında Poly Haven'a yedek; önceliği PBR dokulardadır |

## 4. 2D / UI / İkon

| Kaynak | Tipik lisans | Hesap / token | Otomatik indirme (test sonucu) | Formatlar | Casino uygunluğu |
|---|---|---|---|---|---|
| [game-icons.net](https://game-icons.net) | **CC BY 3.0** — yazar bazlı atıf gerekir ("Icons made by {yazar}, game-icons.net") | Yok | İki yol: (a) Site icon URL'leri renklendirilerek üretilebilir; (b) **GitHub repo en güvenilir otomasyondur:** `https://raw.githubusercontent.com/game-icons/icons/master/{yazar}/{icon}.svg` — test: `lorc/ace.svg` Range GET → 206, `image/svg+xml`. Repo kökünde sanatçı klasörleri ve `license.txt` var (içerik API ile doğrulandı) | SVG (repo), PNG (siteden üretilen boyutlar) | **Çok yüksek:** zar, iskambil suitleri, jeton, taç/kupa, kart oyunları ikonları teması sitenin uzmanlığı. Dosya adlarıyla GitHub API'den (`contents/{yazar}`) listelenip seçilebilir |
| [Iconify](https://iconify.design) — ek kaynak | **Set bazlı** (çoğunlukla MIT/Apache-2.0/CC0 setler; lisans API cevabında set bilgisiyle gelir) | Yok | **Mükemmel:** `GET https://api.iconify.design/search?query=casino&limit=5` → 200 JSON; ilk sonuçlar `material-symbols:casino`, `mdi:casino` vb. Tekil ikon: `/{prefix}/{icon}.svg`. Lisansı set bazında filtreleyin (ör. MIT/CC0 setler) | SVG (dinamik renk/boyut), PNG türetilebilir | **Çok yüksek ve otomasyonda en kolay:** UI butonları, para/jeton/zar ikonları, ayarlar simgeleri. Unity'de SVG→PNG çevirimi gerekir |
| [Kenney (2D/UI paketleri)](https://kenney.nl/assets) | **CC0** | Yok | Bölüm 1'deki aynı UA + çerezli download-link yolu (test ile doğrulandı) | PNG (ve kaynaklarda SVG), sprite sheet | UI Pack / Panel / Button setleri casino arayüzüne çok uygun. "Playing Cards Pack" (270 asset) ve "Board Game Pack" (490 asset) kart+zar görselleri içerir; 3D oyunda kart yüzü dokusu olarak kullanılabilir |
| [OpenGameArt (2D/UI)](https://opengameart.org) | Asset bazlı (çoğu CC0/CC-BY) | Yok | Sayfa kazıma + RSS (200 test). Klasik 4 renk poker destesi SVG gibi casino'ya özel içerikler burada bulunur | PNG, SVG, JPG | Kart destesi, fiş/UI parçaları için yedek kaynak; her asset'te lisans kontrolü şart |
| [Openverse](https://api.openverse.org/v1) — ek kaynak | Kaynak bazlı: CC0, CC-BY, CC-BY-SA, NC türevleri karışık (Flickr vb.) | Anonim hafif kullanım; yoğun kullanımda kayıtlı anahtar önerilir | **Anahtarsız test başarılı:** `GET /v1/images/?q=casino&page_size=2` → 200, `result_count: 240`. **Dikkat:** ilk sonuç CC BY-NC-SA idi — lisans filtresi (`license=cc0` / `license=by` gibi) zorunlu | JPG foto, ses (kaynağa göre) | Casino fotoğrafları/doku referansları için; oyun içi asset olarak lisans filtresi sonrası sınırlı kullanım |
| [Wikimedia Commons](https://commons.wikimedia.org) — ek kaynak | Dosya bazlı: CC0/Public Domain/CC-BY/CC-BY-SA | Yok | MediaWiki API anahtarsız: `w/api.php?action=query&list=search&...` → 200 (testte sorgu 0 sonuç döndü; API'in kendisi çalışıyor). `generator=search` + `imageinfo` ile görsel URL'leri topluca alınabilir | JPG/PNG/SVG, OGG/MP3 | Tarihi casino/kart fotoğrafları ve kamuya açık görsel referanslar için; oyun içi dokudan çok araştırma/referans katmanı |

## 5. Ses Efektleri

| Kaynak | Tipik lisans | Hesap / token | Otomatik indirme (test sonucu) | Formatlar | Casino uygunluğu |
|---|---|---|---|---|---|
| [Kenney — "54 Casino Sound Effects" (OpenGameArt aynası)](https://opengameart.org/content/54-casino-sound-effects-cards-dice-chips) | **CC0** | Yok | İçerik sayfası 200 (test). Dosya, OpenGameArt'ın doğrudan dosya URL'sinden alınır (kazıma ile) | OGG | **Doğrudan hedef:** 23 kart karıştırma/dağıtma, 19 fiş, 12 zar sesi. Casino ses hattının başlangıç seti budur |
| [Freesound](https://freesound.org) | Ses bazlı: **CC0 / CC-BY / CC-BY-NC** (eski kayıtlar Sampling Plus olabilir) | **Hesap + API token** (arama) ve **OAuth2** (özgün dosyayı indirme) gerekir | Test: `GET https://freesound.org/apiv2/search/text/?query=casino&page_size=1` tokensiz → **401** "Authentication credentials were not provided". Token ile arama + lisans filtresi (`license:"Creative Commons 0"` gibi) yapılabilir; cevapta önizleme (preview-hq) URL'leri bulunur, özgün dosyalar OAuth2 ister | WAV (özgün), OGG/MP3 (önizleme) | **Çok yüksek potansiyel:** kart, fiş, rulet topu, slot kolu, alkış/kalabalık sesleri CC0 filtreyle bulunabilir. Lisans her ses için ayrı kaydedilmeli |
| [ZapSplat](https://www.zapsplat.com) — ek kaynak | Standard License: ücretsiz üyede **atıf gerekir** (CC0 etiketli seslerde gerekmez); premium üyelik atıfı kaldırır. Bağımsız dosya olarak yeniden dağıtım yok | **Ücretsiz hesap gerekir** | API yok; lisans sayfası bot korumasında 403 verdi (test). Elle/açıklama ile seçim | WAV/MP3 | Kart dizi/fiş/kasa sesleri için güçlü katalog; atıf listesi tutmak kaydıyla yedek kaynak |
| [Sonniss GDC Bundle](https://sonniss.com/gameaudiogdc) — ek kaynak | Paketin içindeki lisans metnine tabidir ("royalty-free"; son yıllarda AI eğitimi yasağı gibi ek koşullar görüldü — paket içindeki PDF'yi saklayın), atıf genellikle gerekmez | Yok (sayfadan büyük zip/torrent) | API yok; bir kez indirilen dev arşiv yerel katalog olur. Sayfa yönlendirmesi 301 (test). Yıllık sürümler | WAV (büyük paket) | Kalabalık ambiyansı, kağıt/metal/UI sesleri, ortam sesleri için hacimli yedek arşiv. Doğrudan "casino" etiketi yoktur |
| [BBC Sound Effects](https://sound-effects.bbcrewind.co.uk) — ek kaynak, **dikkat** | **RemArc Lisansı: kişisel/eğitim/araştırma amaçlı ücretsiz.** Ticari kullanım Pro Sound Effects üzerinden ücretli lisans ister | BBC hesabı/indirme sayfası akışı | Otomasyona uygun kanal doğrulanmadı; bu dokümana "dikkat" amacıyla alındı | WAV | Satış yapılmayan prototipte bile oyun ileride monetize olursa lisans doğmaz. **Oyun içi kalıcı asset için tercih etmeyin**; yalnız lisans kaydı tutulmuş referans dinlemesi için |
| [Pixabay (sound effects)](https://pixabay.com/sound-effects) | Pixabay Content License (atıf gerekmez; ticari kullanım serbest; marka/kişi hakları sayfada ayrıca saklıdır; tek başına yeniden satış yasak) | **API anahtarı gerekir** (ücretsiz hesap) | Test: `GET https://pixabay.com/api/?q=casino&...` anahtarsız → **400** "Invalid or missing API key". Anahtarla arama API'sı çalışır (görsel/video/müzik uçları; SFX için web arayüzü + anahtarlı API dokümanı birlikte okunmalı) | MP3 (SFX/müzik) | Kart/jeton/UI sesleri aranabilir; lisans tek tip olduğu için Freesound'a göre yönetim kolaydır |

## 6. Müzik

| Kaynak | Tipik lisans | Hesap / token | Otomatik indirme (test sonucu) | Formatlar | Casino uygunluğu |
|---|---|---|---|---|---|
| [Incompetech (Kevin MacLeod)](https://incompetech.com/music/royalty-free/) | **CC BY** (site güncel sayfalarda 4.0; bazı parçalarda 3.0 etiketi — parça sayfasındaki lisansa bakın). **Atıf zorunlu:** "Parça adı, Kevin MacLeod (incompetech.com)" | Yok | **Mükemmel:** Katalog `GET https://incompetech.com/music/royalty-free/pieces.json` → JSON (title, filename, length, genre, bpm…). Ses dosyası öngörülebilir: `.../mp3-royaltyfree/{filename}` — testte "Chee Zee Jungle.mp3" Range GET → 206 ve ID3 başlığı doğrulandı. Şarkı isimlerindeki boşluklar URL-encode edilir | MP3 | **Yüksek:** caz, lounge, swing, big band arşivi casino/lounge atmosferine birebir uygun. Atıf kaydını CREDITS'e yazmak yeterli |
| [Pixabay Music](https://pixabay.com/music) | Pixabay Content License (atıfsız, ticari serbest; tek başına yeniden satış yok) | **API anahtarı gerekir** | Test: `GET https://pixabay.com/api/music/?q=jazz&per_page=3` anahtarsız → **400** (uç tanınıyor, anahtar istiyor). Anahtarla arama yapılabilir | MP3 | Caz/lounge araması için Incompetech'in atıfsız alternatifi |
| [Freesound (music)](https://freesound.org) | Ses bazlı CC0/CC-BY/CC-BY-NC | Token + OAuth2 (5. bölümle aynı) | `tags:`/`filter:` ile müzik aranabilir | MP3/OGG/WAV | Uzun döngü müzik CC0 filtresiyle bulunabilir; lisans kaydı şart |
| [OpenGameArt (music)](https://opengameart.org) | Asset bazlı (CC0/CC-BY) | Yok | Sayfa kazıma (200 test) | MP3/OGG | Yedek kaynak; özellikle döngülenebilir kısa müzikler için taranabilir |

## 7. Fontlar

| Kaynak | Tipik lisans | Hesap / token | Otomatik indirme (test sonucu) | Formatlar | Casino uygunluğu |
|---|---|---|---|---|---|
| [Google Fonts](https://fonts.google.com) | Çoğunluk **SIL Open Font License 1.1**; bazı aileler Apache-2.0; istisnai olarak Ubuntu Font License | CSS/GitHub yolu: yok. Webfonts REST API: Google Cloud anahtarı | **Üç yol doğrulandı:** (a) CSS: `GET https://fonts.googleapis.com/css2?family=Roboto:wght@400;700&display=swap` → 200, `@font-face` içinde gstatic TTF URL'leri. (b) GitHub: `raw.githubusercontent.com/google/fonts/main/ofl/{aile}/...ttf` — testte Roboto değişken font Range GET → 206; aynı klasörde `OFL.txt` bulunur. (c) REST: `www.googleapis.com/webfonts/v1/webfonts` anahtarsız → 403 (bu yol için anahtar gerekir; a/b yolları yeterli) | TTF (Unity/TMP için doğru seçim), WOFF2 (CSS yolunda; Unity'de kullanmayın) | **Çok yüksek:** lüks casino başlığı için Cinzel/Playfair Display/Marcellus sınıfı, rakamlar için tabular rakam destekleyen aileler seçilmeli; lisans OFL ise gömme serbesttir, OFL metnini fontun yanına arşivleyin |
| [Fontsource](https://fontsource.org) — ek kaynak | Aile bazında (çoğu Google Fonts ile aynı: OFL-1.1 vb.); API cevabında `license` alanı var | Yok | **Mükemmel:** `GET https://api.fontsource.org/v1/fonts/roboto` → 200 JSON (`license: "OFL-1.1"`, ağırlık/altküme listesi). CDN: `cdn.jsdelivr.net/fontsource/fonts/{id}@{version}/...-{weight}-normal.woff2` (ve ttf varyantları) — Unity için TTF ucu seçilmeli | WOFF2/WOFF/TTF | Google Fonts'un CDN'li aynası; sürüm sabitlemesi (örn. `@{version}`) tekrarlanabilir build'ler için avantajlı |

## 8. Animasyon (Karakter Rig + Animasyon)

| Kaynak | Tipik lisans | Hesap / token | Otomatik indirme (test sonucu) | Formatlar | Casino uygunluğu |
|---|---|---|---|---|---|
| [Mixamo](https://www.mixamo.com) | Ücretsiz; karakter/animasyon royalty-free olarak **projeye gömülü** kullanılabilir; asset'lerin tek başına yeniden satışı/dağıtımı yasaktır. Kullanım koşulları Adobe ToS'a tabidir, zaman içindeki değişimi not edin | **Adobe ID hesabı gerekir** | Public API yok; site HTML'i anonim 200 döndü ancak indirme girişi + oturum ister, yoğun indirmede hız sınırı bildirilmiştir. Otomasyona uygun değildir; elle seçilen animasyonlar FBX olarak alınır | FBX (biped insan iskeleti; Unity Humanoid ile retarget) | **Krupiye/misafir karakter animasyonları için güçlü:** kart dağıtma, oturma, selamlama, kutlama animasyonları hazır kütüphanede. Rigli karakter de Mixamo'dan alınabilir. "Maintenance mode" izlenimi veren güncel raporlar olduğundan, kritik karakter animasyonlarını erkenden indirip lisans/koşul kaydıyla arşivleyin |
| [Quaternius — Universal Animation Library 1 & 2](https://quaternius.com/packs/universalanimationlibrary.html) | **CC0** (standart sürüm ücretsiz; Pro/Source katmanları isteğe bağlı ücretli) | Yok / itch'te 0 USD seçeneği | API yok; sayfa 200 (test), zip itch/Quaternius bağlantılarından. Standart zip'ler küçük (UAL ≈13 MB, UAL2 ≈9.7 MB — üçüncü taraf bilgi) | OBJ, FBX, glTF (aynı iskelet ailesi) | Yürüyüş, oturma, el hareketi gibi jenerik animasyonlar krupiye/salon figüranları için; Mixamo iskeletleriyle de uyumlu olduğu belirtilir. CC0 oluşu otomasyon/güven açısından Mixamo'dan üstündür |
| [Quaternius / KayKit karakter paketleri](https://quaternius.com) | CC0 | Yok | Paket sayfası kazıma (API yok) | FBX/glTF + rig | Hazır rigli düşük poligon karakterler; kart masası sahnesi için figüranlar sağlar |
| [Mesh2Motion](https://github.com/Mesh2Motion/Mesh2MotionApp) — ek kaynak (araç) | Açık kaynak araç (repo lisansına bakın) | Yok | Araç masaüstünde çalışır; API yoktur | Rig + animasyon aktarımı (çeşitli) | Mixamo alternatifi olarak yeni hayvan/özel rig senaryolarında değerlendirilebilir; bu projede öncelik değildir, **test edilmedi** |

## 9. VFX / Partikül

| Kaynak | Tipik lisans | Hesap / token | Otomatik indirme (test sonucu) | Formatlar | Casino uygunluğu |
|---|---|---|---|---|---|
| [Kenney — Particle Pack](https://kenney.nl/assets/particle-pack) | **CC0** | Yok | Bölüm 1'deki doğrulanmış UA+çerezli yol. Sayfa 200 + download-link akışı test edildi; sayfada "80 assets, 512×512, CC0" bilgisi var | PNG sprite'lar (duman, kıvılcım, ışık, yıldız vb.) | **Birinci tercih:** slot kazancı parıltısı, rulet topu izi, jeton parıltısı, konfeti için hazır sprite'lar; Unity ParticleSystem'de doku olarak doğrudan kullanılır |
| [Kenney — Splat Pack / Smoke Particles / Light Masks](https://kenney.nl/assets) | **CC0** | Yok | Aynı yol | PNG | Konfeti/boya sıçrama efektleri, duman, ışık maskeleri büyük ikramiye sekansına uyarlanabilir |
| [Unity Particle Pack (resmi, ücretsiz)](https://assetstore.unity.com/packages/vfx/particles/particle-pack-127325) | **Unity Companion License** (Asset Store standart EULA değil — lisansı sayfasından arşivleyin) | **Unity ID gerekir** | Editor üzerinden; paket sayfası testte 301 döndü | Unity ParticleSystem prefab/doku paketi | Hazır sistemler (ateş, büyü, parıltı aileleri) casino efektlerine uyarlanabilir; Unity'ye özgü oluşu entegrasyonu kolaylaştırır, dağıtım Unity projesine gömülü kalır |
| [OpenGameArt (particles/VFX)](https://opengameart.org) | Asset bazlı (CC0/CC-BY ağırlıklı) | Yok | Sayfa kazıma (bölüm 1 ile aynı) | PNG sprite/spec sheet | Kenney dışı efekt sprite'ları için yedek havuz |

---

## Duvar/zemin Aşama 1 adayları (D-30 E, Ek 7) — karar PoC sonrası

Durum (2026-12-20): **henüz seçilmiş paket yoktur.** Aşağıdaki kayıtlar adaydır; karar, proof-of-concept sonucu proje sahibine sunulduktan sonra verilir. Projeye hiçbir dosya eklenmemiştir; kullanıma girince `CREDITS.md` kaydı (kaynak URL, lisans, indirme tarihi, değişiklik notu) ve final rapor kaydı zorunludur.

| Aday | Lisans | Kullanım planı | Durum |
|---|---|---|---|
| [Kenney Furniture Kit](https://kenney.nl/assets) (3D modeller) | **CC0** (paket sayfasında ve zip içindeki `License.txt`'te doğrulandı); atıf zorunlu değil, `CREDITS.md`'ye yine yazılır | Blender'da modeller bizim 2:1 ızgaramıza (128 × 64 px hücre, PPU 128) göre düz renkli 2D PNG'ye render edilir; **yalnız mimari parçalar**: duvar, zemin, kapı, pencere, köşe. Mobilya, oyun eşyaları ve karakterler Nano Banana'da kalır (D-25). Oyun 2D kalır; 3D yalnız "stüdyo maketi" | **Aday.** PoC yürütülüyor (Blender render + mevcut mekânla yan yana karşılaştırma) |
| Alternatif yol: koddan çizilen parçalar | Kendi üretimimiz (Nano Banana yüzey dokusu + parça dönüştürme script'i) | Duvar/zemin parçaları paralelkenar + doku olarak koddan çizilir; kapı/pencere gibi ayrıntılar için Kenney | Yedek yol |
| Buggy Studio paketi | **Doğrulanamadı** | Yedek | Kullanılmadan önce yazardan lisans teyidi şart |

Not: Bu, D-25'teki "Blender 3D render'ları oyunda kullanılmaz" ifadesini **mimari parçalar için** değiştirebilir (render → 2D PNG); PoC onaylanmadan yürürlüğe girmez.

## Otomasyona En Uygun Kaynaklar (Öncelik Sırası)

Script/API ile doğrudan, hesap derdi olmadan veya tek token ile beslenebilenler:

1. **Poly Haven API** — CC0; HDRI/texture/3D + `files/{id}` ile dosya URL'leri. Anahtar yok. `https://api.polyhaven.com/assets?t={hdris|textures|models}` ve `/files/{id}`.
2. **ambientCG API v2** — CC0; `full_json?include=downloadData` ile `downloadFolders` + `maps`. Anahtar yok.
3. **Incompetech kataloğu** — CC BY; `pieces.json` + öngörülebilir MP3 URL deseni. Anahtar yok. (Atıf zorunlu.)
4. **Google Fonts (css2 + GitHub raw)** ve **Fontsource API/CDN** — OFL/Apache; TTF uçları Unity TMP için hazır. Anahtar yok (REST yolu anahtar ister, gerekmez).
5. **Iconify API** — set başına MIT/Apache/CC0 filtreyle SVG ikon üretimi (`/search` + `/{prefix}/{icon}.svg`). Anahtar yok.
6. **game-icons.net GitHub repo** — CC BY 3.0; yazar klasörleri ve dosya adlarından toplu seçim; yazar atıfları repo yapısından türetilir.
7. **Kenney (kenney.nl)** — CC0; tarayıcı UA + aynı oturumun çerezi + Referer ile `download-link/{id}` → imzalı URL. Script'te çerezli oturum gerekir; id sayfa HTML'inden alınır. (Particle/Playing Cards/Board Game/UI paketleri + itch aynaları.)
8. **Sketchfab Data API** — arama anonim; indirme token ile (`/v3/models/{uid}/download`). Casino modelleri bakımından rakipsiz olduğu için listedeki yeri yüksektir ama lisans filtresi (CC0/CC-BY) script'te zorunlu olmalı.
9. **Openverse (anonim) ve Wikimedia Commons API** — lisans filtresi şartıyla fotoğraf/ses referansı. Anahtar yok/hafif kullanım serbest.
10. **Freesound API v2** — token ile arama kolay; özgün dosya OAuth2 istediği için script akışı yarı otomasyondur. CC0 filtresiyle casino sesleri için çok değerli.
11. **Poly Pizza API** — tek statik anahtar (`X-Auth-Token`) ile arama; model lisansı cevaptan alınır.
12. **Khronos glTF Sample Assets / NASA 3D (GitHub)** — GitHub API/raw ile tam erişim; casino içeriği sınırlı olduğundan niş kullanım.

## Token / Hesap Gerektirenler

| Kaynak | Gereken | Not |
|---|---|---|
| **Sketchfab (indirme)** | Kişisel API token — **bu projede `C:\Users\tuna9\.sketchfab_token` dosyasından okunacaktır.** | Test anında (14.12.2026) bu dosya **bulunamadı** (`Test-Path` → False). Dosya yerleştirildiğinde script, içeriği trimleyip `Authorization` başlığıyla kullanmalı; token **asla** repoya/log'a yazılmamalıdır. Arama anonim çalışmaya devam eder; yalnız download endpoint'i (401) token ister. Ayrıca model "downloadable" olmalı ve sahibinin indirme izni bulunmalıdır |
| Poly Pizza | Ücretsiz hesap + API anahtarı (`X-Auth-Token`) | Anahtarsız test 401 döndürdü |
| Freesound | Hesap + API token (arama); özgün dosya için OAuth2 | Tokensiz test 401 |
| Pixabay (foto/video/müzik API) | Ücretsiz hesap + API anahtarı | Anahtarsız test 400 (görsel ve `/api/music/` uçları) |
| Smithsonian Open Access | api.si.edu / api.data.gov anahtarı | `demo` anahtarı testte 403 `API_KEY_INVALID` |
| Google Fonts **REST API** (`webfonts.googleapis.com`) | Google Cloud API anahtarı | Anahtarsız test 403; css2/GitHub/Fontsource yolları anahtarsız olduğu için gerekmez |
| Openverse | Anonim hafif kullanım; yoğun kullanımda kayıtlı anahtar | Filtresiz casino aramasında CC BY-NC-SA sonuç görüldü |
| Unity Asset Store (ücretsizler dahil) | Unity ID | Lisans kabulü + Editor indirmesi; otomasyon hattı dışı |
| Fab (Epic) | Epic Games hesabı | "Add to My Library" akışı; lisans tipi motor kısıtı içerebilir |
| Mixamo | Adobe ID | FBX indirme girişi ister; API yok |
| BlenderKit | Ücretsiz plan (+ isteğe bağlı ücretli Full) | Asıl yol Blender addon'ı; public API doğrulanamadı (denenen uçlar 404) |
| CGTrader / TurboSquid | Hesap (indirme için) | Bot koruması otomasyon karşıtı (test: 202 / 403) |
| itch.io | Paket bazlı değişken | Resmi search/download API'si yok; lisans paket sayfasında |
| ZapSplat | Ücretsiz hesap | Atıfsız premium katman ayrıca ücretlidir |
| BBC Sound Effects | BBC akışı | RemArc: ticari kullanım ücretsiz değildir (bkz. risk notu) |

## Lisans Risk Notları (Kısa Liste)

- **CC-BY-SA / CC-BY-NC / CC-BY-ND:** İnşa hattında otomatik filtreye takılmalı; SA türev koşulu ve NC'nin ticari yasağı, ileride ücretli sürümde sorun çıkarır.
- **"Editorial only" modelleri** (Sketchfab/CGTrader/TurboSquid/Fab'da rastlanır): ticari oyunda kullanılmaz.
- **Mağaza (Unity/Fab/CGTrader) lisansları** ham dosyaların bağımsız redistribütasyonunu yasaklar; asset oyuna gömülü kalmalıdır. Proje dosyalarının herkese açık repoda paylaşılması da ayrıca değerlendirilmelidir.
- **Marka/kişi hakları:** Lisans CC0 olsa bile gerçek marka logoları, tanınabilir kişilerin fotoğrafları (Openverse/Wikimedia tarafı) oyunda kullanılmadan önce ayrıca temizlenmelidir. NASA amblemi kurallarına da dikkat.
- **AI eğitim kısıtları:** Bazı Sketchfab/Fab/Sonniss içerikleri AI/ML eğitiminde kullanımını yasaklar; bu proje kapsamında asset'ler eğitim verisi yapılmayacaktır, ama lisans metninde varsa yine de kaydedin.

## CREDITS.md Şablonu

Kural: **Asset eklenen her klasör için** bir kayıt; CC0'da atıf zorunlu değildir ama bu projede yine yazılır (izlenebilirlik için). CC-BY'de yazar + eser adı + lisans + kaynak URL linki zorunludur. Lisans metinlerini `references/licenses/` altına (varsa) tarih damgalı kopyalayın.

```markdown
# Credits / Üçüncü Taraf Kaynaklar

Bu dosya, projede kullanılan her üçüncü taraf asset'in lisans kaydını tutar.
Satır biçimi:
- **{Asset adı}** — {Yazar/Sanatçı} — {Kaynak URL} — Lisans: {CC0 | CC-BY 4.0 | OFL-1.1 | ...} — İndirme tarihi: YYYY-MM-DD — Değiştirildi mi: Evet/Hayır (açıklama)

## 3D Modeller / Doku / HDRI
- Gameready Casino scene — (Sketchfab kullanıcısı: profil URL) — https://sketchfab.com/3d-models/...-685736a30da846b4ad7f2ddb3b9a56fc — Lisans: {model sayfasındaki aynen lisans} — İndirme tarihi: YYYY-MM-DD — Değiştirildi mi: Hayır
- ArmChair_01 (Poly Haven) — Kirill Sannikov — https://polyhaven.com/a/ArmChair_01 — Lisans: CC0 — İndirme tarihi: YYYY-MM-DD
- Wood098 (ambientCG) — ambientCG — https://ambientcg.com/view?id=Wood098 — Lisans: CC0 1.0 — İndirme tarihi: YYYY-MM-DD

## 2D / UI / İkon
- ace (game-icons.net) — Lorc — https://game-icons.net/1x1/lorc/ace.html — Lisans: CC BY 3.0 — İndirme tarihi: YYYY-MM-DD — Değiştirildi mi: PNG'ye çevrildi
- casino (Iconify, mdi seti) — {set yazarı} — https://iconify.design/mdi/casino — Lisans: MIT — İndirme tarihi: YYYY-MM-DD

## Ses / Müzik
- Chee Zee Jungle — Kevin MacLeod — https://incompetech.com/ — Lisans: CC BY 4.0 — İndirme tarihi: YYYY-MM-DD
  (Atıf biçimi: "Chee Zee Jungle, Kevin MacLeod (incompetech.com)")
- {Freesound ses adı} — {kullanıcı adı} — https://freesound.org/sounds/{id}/ — Lisans: {CC0/CC-BY aynen} — İndirme tarihi: YYYY-MM-DD

## Font
- Roboto (Google Fonts) — Christian Robertson — https://fonts.google.com/specimen/Roboto — Lisans: Apache-2.0 — İndirme tarihi: YYYY-MM-DD
- {Aile adı} — {yazar} — {URL} — Lisans: OFL-1.1 (OFL.txt, font klasöründe saklanır)

## VFX / Animasyon
- Particle Pack (Kenney) — Kenney — https://kenney.nl/assets/particle-pack — Lisans: CC0 — İndirme tarihi: YYYY-MM-DD
- Universal Animation Library (Quaternius) — Quaternius — https://quaternius.com/packs/universalanimationlibrary.html — Lisans: CC0 — İndirme tarihi: YYYY-MM-DD
```

Atıf ipuçları:
- **game-icons.net:** "Icons made by {yazar}. Available on https://game-icons.net" kalıbı sitede önerilir; yazar adı GitHub repo klasöründen (örn. `lorc`) alınır.
- **Incompetech:** Parça bazında "Title, Kevin MacLeod (incompetech.com)"; oyun içi Credits ekranında da aynı satır kalmalıdır.
- **Freesound CC-BY sesler:** Sesin sayfa URL'si + kullanıcı adı + lisans adı birlikte yazılmalı.
- **Oyun içi Credits ekranı**, `CREDITS.md` ile aynı listeyi görüntülemelidir; CC-BY içerikler için oyun içinden de erişilebilir atıf şartını karşılar.

## Kaynakça Notu

Lisans özetleri kaynakların resmi sayfalarından (Poly Haven license,
Kenney support, Sketchfab Download API dokümanları, ambientCG
API docs, Freesound API docs, Pixabay API docs, Fab documentation,
Smithsonian Open Access, NASA yönergeleri) ve API GET testlerinden
derlenmiştir. Lisansların nihai metinleri her zaman asset sayfasındaki /
asset ile gelen lisans dosyasındaki metindir; bu doküman bir hukuk
görüşü yerine geçmez.

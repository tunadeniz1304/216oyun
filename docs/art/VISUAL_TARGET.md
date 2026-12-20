# House Edge — Görsel Hedef Spesifikasyonu (mekân)

> **Durum:** 2026-12-20, **proje sahibi kararlarıyla güncellendi** (D-30 Ek 10–12: Kenney bırakıldı, kolon yok, katmanlı duvar, küçük Aşama 1 dilimi, tek duvar yüksekliği, seçilebilir stil). Yalnız doküman ve ölçüm; kod, sahne ve asset değişmedi. Bu dosya M13 (mekân ızgara sistemi) ve M14 (arayüz) için girdidir; ölçüler başlangıç değeridir (oynayarak ayarlanır).
>
> **Konu:** Proje sahibi Kenney denemesindeki duvar/zemin görünümünü beğenmedi (iç köşede çapraz pah; duvar, kapı ve pencereler çok uzun; "çok zor bir şey istemiyorum") ve hedef görünümü bir konsept görselle gösterdi. Bu dosya o görseli ölçer, parça setine ve üretim yoluna çevirir.
>
> **Konsept görsel yalnız bir ÖRNEK/yön göstergesidir (D-30 Ek 10 g):** rengi (mor neon vb.) ve hangi basamağa ait olduğu proje sahibi için önemli değil, bağlayıcı değildir. Aşağıdaki renk ve basamak ifadeleri ölçüm kaydıdır, karar değildir.
>
> **Onaylanan kararlar (D-30 Ek 10):** (1) **Kenney bırakıldı**; kendi basit kutu-geometri kitimiz, saf 2D betik (Pillow). (2) **Kolon yok**; iç köşe düz ve kare, köşe kapağı parçası + uç parçaları. (3) **Katmanlı duvar:** kalın kapak, yüz, lambri, süpürgelik; Aşama 1'de düz renkli yer tutucu (tek palet sözlüğü), **yüzey dokuları ve neon sonraki aşama**. (4) **Aşama 1 kapsamı:** yalnız iki arka duvar + ızgara zemin, tek dikdörtgen oda; kendi objelerini Build Mode ile yerleştirme. (5) **Duvar yüksekliği tek sabit, başlangıç 1,15 wu**; karakter ölçeği ayrı karar. (6) **Mekân özelleştirilebilir:** aynı geometriyle çoklu yüzey stili (skin), oyuncu seçer; seçim arayüzü sonraki dilim.
>
> **Kaynak görsel:** `docs/art/concept/venue_concept_r19.png` (2000×1125 PNG, 1,8 MB). **Dikkat:** teslim edilen özgün dosya 2720×1530'dur (istek metnindeki 2000×1125 değil); depo kopyası 2 MB sınırı için 2000×1125'e küçültüldü (×0,735). Tüm ölçümler **özgün 2720×1530** üzerinde yapıldı; tablolarda önce 2720 px, parantezde 2000 px (depo kopyası) yazılır. Oranlar (hücre, karakter boyu) çözünürlükten bağımsızdır.

## 0. Ölçümün güvenilirliği (önce bunu oku)

- Konsept **tek bir yapay zekâ illüstrasyonudur**, render değil. Aynı görselde duvar yüksekliği yer yer **123 px ile 178 px** arasında değişiyor (batı köşesi ~125; apeks, kolonlar ve slot odasının sol ucu ~165–178). Bu yüzden tablodaki değerler "orta tahmin ± aralık"tır; **mutlak ölçü değil, oran ve his hedefidir**.
- Izgara hücresi görselde çizili değil; **hücre genişliği W ≈ 137 px (±10)** slot makinelerinin duvar boyunca aralığından türetildi (makineler 1×1 kabul edilirse komşu makine arası yatay adım 70 px = W/2). Yuvarlak masa elipsi (~90 px ≈ 0,66 W) bu tahminle çelişmiyor. Tablolardaki "wu" sütunu **W = 1,0 wu** kabulüyle yazılmıştır (oyunda hücre 128×64 px = 1,0 × 0,5 wu).
- Karakter boyu ayakta duran 5 figürden ölçüldü: 97, 114, 117, 120 ve ~110 px; **orta 110 px (97–120)**.
- Ölçüm yöntemi: 2×–2,4× büyütülmüş, 20–25 px ızgaralı kırpmalar (alan alan) ve piksel profilleri (Pillow); renkler bölge medyanı ya da en sık kuantize renktir. Kayıt: ölçüm betikleri oturum geçici klasöründe tutuldu, depoya eklenmedi.

## 1. Konsept ne gösteriyor

### 1.1 Açı
Kamera **2:1 dimetrik**. Duvar tepe çizgisi ve neon şeritlerden ölçülen eğim: sol-arka duvar 0,509, sağ-arka duvar 0,506, neon 0,507 (hedef 0,500; oyun kodu 0,488–0,522 toleransında). Yani oyunun mevcut 128×64 px elmasıyla **aynı açı**; ızgara matematiği (`BuildIsometricGridMath.cs`) değişmez.

### 1.2 Kesit (cutaway) mantığı — en önemli kural
- **Arka (kuzey-batı ve kuzey-doğu) duvarlar tam yükseklikte** ve iç yüzleri görünür (mor duvar, lambri, neon). Bunlar odanın "sahne arkası"dır.
- **Öndeki (güney-batı ve güney-doğu) duvarlar alçak "kesit" korkuluğudur:** krem renkli kalın kapak + krem dış yüz, toplam ~**68 px (0,50 wu)**; altında diorama zemin döşemesinin ahşap kenarı (~45 px, 0,33 wu). Karakterleri ve eşyaları örtmez.
- Çok odalı planda (L biçimli ana salon + slot odası + küçük slot girişi) **bölme duvarları** da aynı mantığı izler: kameraya bakan yüz alçak krem kesit, uzak yüz mor/lambri.
- **Kapılar alçak duvarın içine değil üstüne oturur:** cam çift kapı (112 px) çevresindeki alçak duvardan (68 px) yüksek; çerçevesi duvarın kapağından yukarı taşar.

### 1.3 Duvar katmanları (arka duvar, yukarıdan aşağıya; batı köşesindeki temiz ölçümle ~125–130 px toplam)
| Katman | Ölçü (2720 px) | Oran | Not |
| --- | --- | --- | --- |
| Kapak (üst yüz + ön kenar) | ~13 px görünür bant (12–15) | ~%10 | Krem `#CEC0B0`; ince koyu kontur. Duvar kalınlığı **~0,21 hücre** (uç yüz genişliği 14,6 px) |
| Neon şerit | ~6 px kalın, kapak altından ~14 px aşağıda | — | Mor/lila (renk bağlayıcı değil); konseptte kolonlarda kesilir. **Oyunda sonraki aşama (Ek 10 d)**; Aşama 1'de yok |
| Mor duvar yüzü | ~75 px | ~%58 | `#3F3347`–`#4B374E` (slot odasında daha doygun `#4B2C5A`); hafif doku, neon çevresinde parlama |
| Ahşap lambri (panel + üst çıta) | ~40 px | ~%31 | Orta kahve `#5C3A2F`, üst çıta açık `#B38F79`; dikdörtgen çukur paneller |
| Süpürgelik | ~5–6 px | — | Lambrinin alt çıtası içinde |

### 1.4 Köşe ve birleşim: konseptte kolonlar (oyunda kolonsuz, Ek 10 c)
- **Gözlem (konsept):** Duvar parçaları birbirine **kare kesitli ahşap kolonlarla** bağlanır; **pahlı çapraz geçiş yoktur**. Kolon duvar yüzünden **içeri doğru taşar** (kesit yaklaşık 0,3 × 0,3 hücre), üstte ve altta açık renk bant (başlık/kaide), gövdede dikdörtgen çukur panel taşır.
- Ölçü: ~48 px genişlik (yakın + yan yüz) × ~178 px yükseklik (taşma payı ~13 px düşülünce ~165 px ≈ duvar yüksekliği + küçük bir üst bant); yani kolon ≈ **0,35 wu × 1,2 wu**.
- Dış köşe ve bölme duvarı uçları **kapakla kapanan düz kesit yüzdür** (dikdörtgen uç, pahsız).
- Konseptte Kenney denemesindeki pahlı iç köşe sorununu kolon çözüyor. **Proje sahibi kolon istemedi (Ek 10 c):** oyunda köşe **düz, kare, pahsız ve kolonsuz** çözülür: **köşe kapağı parçası + uç parçaları** (§3). Bu bölümdeki kolon ölçüleri yalnız konsept gözlemidir.

### 1.5 Işık
Tek "ana" ışık yönü yok; ışık **kaynaktan** gelir: neon şeritlerin mor parlaması duvara, **duvar lambalarının (aplik) sıcak sarı halesi** ve masa lambalarının turuncu havuzu zemine/duvara yayılır; kenarlarda hafif vinyet. Yüzlerde **sol-arka duvar yüzü sağ-arka duvardan koyu** (sol yüz gölge, sağ yüz aydınlık; Kenney POC'taki kuralla aynı), kapak üst yüzü en açık. Nesne altlarında **yumuşak gölge lekesi** var.

### 1.6 Renk paleti (görselden örneklendi; STYLE BLOCK v3 konturu `#29202B` ile uyumlu: ölçülen kontur `#1F1F21`–`#302128`)
| Rol | Hex (ölçülen) | Not |
| --- | --- | --- |
| Boşluk / arka plan | `#2A3E4E` | Lacivert-çelik; mevcut oyun arka planıyla aynı aile |
| Duvar üst yüzü (kapak) | `#CEC0B0` (açık `#D8CABA`, gölge `#9F9487`) | Krem |
| Duvar yüzü (mor) | `#3F3347` gölge / `#4B374E` aydınlık; slot odası `#4B2C5A` | |
| Neon | çekirdek `#FCC1FF`, gövde `#DDA1E7`, parlama `#84488E` | Lila-mor |
| Lambri / kolon ahşap | panel `#5C3A2F`, orta `#664134`, çıta `#B38F79`, kolon yüz ışığı `#AC7F68` | |
| Ana salon halısı | `#5B4055` | Pas pembesi eflatun |
| Slot odası halısı | `#71384E` | Şarap/magenta; ana salondan **bilinçli farklı** |
| Bar parke | tahta `#916048` / açık `#B17A50` / koyu `#664234` | Tahtalar bar boyunca uzanır |
| Kırmızı yürüyüş halısı | `#A53645`; giriş paspası `#A43948` + krem/altın kenar şeridi | |
| Kordon direği / pirinç | `#B28C4D`, ışık `#E7BF7F` | |
| Cam çift kapı | cam `#6C788A` yarı saydam, çerçeve açık gri metal | İki dikey kulp |
| Kesit korkuluk dış yüzü | `#BAA995`–`#C5B5A6` | Krem |
| Zemin döşemesi kenarı | koyu ahşap `#5E453A` | Diorama tabanı |
| Tabure / koltuk | `#B1514C` kırmızı, koltuk bordo | |
| Rulet feltı | yeşil (yaklaşık `#2F7A47`; örnekleme kirli, göz kestirmesi) | |
| HUD paneli | `#E5EDF0` (en açık `#F8FEFE`), metin koyu lacivert | Bkz. §6.2 |

### 1.7 Ölçek ilişkileri (konseptte)
- Karakter ≈ **0,80 W**; duvar ≈ **1,1 W**; yani **duvar ≈ 1,36 karakter boyu** (aralık 1,1–1,6). Karakter ekran yüksekliğinin **~1/14'ü** (MASTER "~1/20" diyor; oyunun mevcut ekran karesinde ~1/11–1/12).
- Slot makinesi (~165 px, işaret lambası dahil) duvarla **aynı yükseklikte**; yani makine ≈ 1,2 W ≈ 1,5 karakter.
- Konseptteki odanın hücre sayısı oyundaki ana salondan (10×8) büyüktür; karakterler **odaya göre küçüktür** (karakter/oda genişliği %5,4; REF-B 1. basamak odasında ~%8). Konseptin "ferah" hissi büyük ölçüde buradan gelir, yalnız duvardan değil.

### 1.8 Repodaki diğer konsept görseller (taranan: `references/`, `docs/media/`, `docs/art/`, PDF)
`references/` altındaki 21 WhatsApp görseli (11 Ara 2026) bu dosyanın girdisi için yeniden tarandı:

| Görsel (`WhatsApp Image 2026-12-11 at 19.11.`…) | İçerik | Yeni konseptle uyum |
| --- | --- | --- |
| `43`, `43 (1)`, `44 (7)` | Sokak/liman dioraması, "SOLD" tabelalı bina, sokak lambası | Konu dışı (sokak D-29 ile kalktı) |
| `44 (4)` | **Aynı çok odalı mor kesit kumarhane** (olay günlüğü, olay balonları, aynı HUD) | **Yeni konseptin doğrudan öncülü**; tam uyumlu |
| `44 (5)` (**REF-C**), `43 (7)` | Aynı mor neon kesit salon (olay günlüksüz; polis baskını karesi) | Uyumlu (aynı aile ve plan) |
| `44 (6)` (**REF-B**) | 1. basamak arka oda: tuğla+sıva duvar, ahşap lambri ve kirişler, sarkan ampuller | **Kısmen uyumsuz:** duvar/karakter oranı çok farklı (duvar ≈ 2,5–3 karakter boyu, kaba ölçüm); 1. basamak doku/eşya kaynağı olarak değerli (§5.4) |
| `44 (8)`, `44 (9)` | Yeşil masalı, kırmızı-yeşil çok odalı kesit (inşa modu paneli dahil) | Yapı uyumlu, palet farklı; 3. basamak/kart masaları için yedek referans |
| `44` (**REF-A**) | Karakter yaratma ekranı | Konu dışı (karakter oranı için: kafa ~%45) |
| `43 (2)`–`43 (9)`, `44 (1)`–`44 (3)`, `45` | Şehir haritası, mağaza, kişiler, gazete, polis ara sahnesi, gece raporu, personel alımı, mini oyun ve karar ekranları | Mekân dışı; arayüz referansı (§6.2, M14) |
| `docs/media/screenshots/*` | Mevcut oyun kareleri | Karşılaştırma tabanı (§2) |
| `docs/House Edge — Oyun Konsepti….pdf` | Metin konsept | Görsel hedef içermez |

Not: `44 (4)` ve `44 (5)` ile birlikte çok odalı mor kesit artık **üç kez** referanstır; yeni görsel yalnız daha yüksek çözünürlüklü, daha okunaklı ve HUD'u mevcut oyunla neredeyse bire bir olan sürümdür. Referans görseller D-24 uyarınca oyun varlığı değildir.

## 2. Ölçü tablosu (konsept ↔ kod ↔ Kenney ↔ öneri)

Birimler: **wu** (1 hücre kenarı yatay = 1,0 wu = 128 px, PPU 128; 2:1 elmas 128×64 px); **kb** = karakter boyu (oyunda 1,05 wu; önerilen yeni değer 0,85 wu).

| Ölçü | Konsept 2720 px (2000 px) | Konsept W / kb | Mevcut kod | Kenney POC | **Önerilen (wu / px@128)** |
| --- | --- | --- | --- | --- | --- |
| Zemin elması | ≈137×69 (≈101×51) | 1,0 W | 128×64 px | 128×64 | **128×64 (değişmez)** |
| Duvar tam yükseklik (kapak dahil) | **150** (123–178) (110; 90–131) | **1,09 W** (0,90–1,30) / 1,36 kb (1,1–1,6) | `WallRenderHeight` 1,85 wu (237 px) ve `WallHeightWorld` 1,9 wu (iki ayrı sabit) | 237 px = 1,85 wu | **1,15 wu = 147 px** (tek sabit) |
| Duvar yüzü (kapak hariç) | ~137 | 1,0 W | — | ~234 | 1,04 wu (133 px) |
| Kapak görünür bandı | ~13 (~10) | 0,095 W | — | ~6 px (0,1 birim kalınlık) | **0,11 wu (14 px)**; duvar kalınlığı **0,20 hücre** |
| Mor yüz + lambri | ~75 + ~40 | %58 + %31 | tek parça sprite | tek renk yüz | üst yüz **0,68 wu**, lambri **0,36 wu** (süpürgelik 0,06 dahil) |
| Neon şerit | 6 px kalın, kapak altından 14 px | 0,045 W / 0,10 W | yok | yok | **Sonraki aşama (Ek 10 d):** 0,05 wu kalın; üst kenarı kapak altından 0,10 wu; Aşama 1'de yok |
| Alçak kesit duvar (ön) | ~68 (~50) | 0,50 W | yok (ekran karesinde öndeki duvarlar yarı saydam) | yok | **0,50 wu (64 px)** |
| Diorama zemin kenarı | ~45 (~33) | 0,33 W | yok | yok | **0,30 wu (38 px)** (isteğe bağlı kozmetik) |
| Kolon | 48×178 (35×131) | 0,35 W × 1,3 W | yok | yok | **Kullanılmaz (Ek 10 c).** Konsept ölçüsü yalnız bilgi; köşe kapağı duvar yüksekliğinde (1,15 wu), kesit duvar kalınlığı (0,20 hücre) |
| Kapı (cam çift), yükseklik / genişlik | 112 / ~100 (82 / ~74) | 0,82 W / 1,5 hücre | kapı sprite'ı 1,85 wu duvarla ölçekli | 2 hücrelik panelde kapı (~duvar boyu) | **0,92 wu açıklık (0,23 wu lento üstünde); çift kapı 2 hücre genişlik (1,5 cam + 0,25 söve ×2), tek kapı 1 hücre** |
| Kapı / karakter | 112 / 110 | **~1,0–1,06 kb** | ~1,4–1,7 kb (kapı yüksekliği ölçülmedi; duvar boyuna göre kestirme) | ~1,4–1,7 kb (aynı kestirme) | **1,08 kb** (0,92 / 0,85) |
| Çerçeve / tablo | ~75 genişlik × ~48 yükseklik (55×35) | 1,1 hücre × 0,35 W | `painting` 1×1 **zemin** eşyası | yok | **1 hücre × 0,35 wu; merkezi zeminden 0,60 wu** (duvar boyunun ~%52'si) |
| Duvar lambası (aplik) | ~28×34 | 0,2×0,25 W | `neon_sign` 1×1 zemin eşyası | yok | **0,20×0,25 wu; merkez 0,62 wu** |
| Karakter (ayakta) | **110** (97–120) (81) | **0,80 W** | `targetHeight` 1,05 wu (134 px) | — | **0,85 wu (109 px)** |
| Duvar / karakter oranı | 150 / 110 | **1,36** (1,1–1,6) | **1,76** | **1,77** | **1,35** (1,15 / 0,85) |
| Slot makinesi | ~67×165 (49×121) | 0,49×1,2 W | `itm_slot_machine_standard_a`: içerik 85×152 px = 0,66×1,19 wu, 1×1 | — | **1×1; ~0,5–0,65 × 1,2 wu (zaten uyumlu)** |
| Rulet masası | ~385×215 (283×158) | **yaklaşık 3–4×2 hücre** | 2×2 | — | konseptte oyundan büyük; oyunda 2×2 kalabilir (§4) |
| Yuvarlak masa (elips) / sandalye | ~90 / ~60×90 | 0,66 W / 0,45×0,65 W | `vip_lounge_table` 1×1; `chair` 0,39×0,59 wu | — | masa 1×1, sandalye 1×1 (set 2×2) |
| Bar tezgâhı | ~340 px boyunca, derinlik 1 hücre | ≈5×1 | `bar_counter` 2×1 (modüler) | — | 2×1 modüller zincirlenir |
| Tabure | 38 genişlik, 50 yükseklik | 0,28×0,37 W | `bar_stool` 1×1 | — | 1×1 |
| Bitki | ~108 yükseklik | ~0,8 W ≈ 1 kb | `plant` içerik ~0,27×0,37 wu | — | 1×1; yükseklik 0,8 wu hedefi |

### 2.1 Kenney denemesindeki 237 px duvar konsepte göre ne kadar uzun?
- Aynı hücre genişliğinde (128 px) konsept duvarı **~140 px** (=1,09 W × 128; aralık 115–166). Kenney 237 px → **~1,7 kat uzun (1,4–2,1 kat)**.
- Duvar/karakter oranıyla bakıldığında fark küçük görünür (konsept 1,36; Kenney ve mevcut oyun ~1,77) çünkü **karakterler konseptte hücreye göre %24 küçük** (0,80 W; oyunda 1,05 W). Yani şikâyetin iki kökü var: **duvar çok yüksek** ve **karakterler çok büyük**. İkisi birlikte düzeltilirse konseptin hissi gelir; yalnız duvarı alçaltmak (karakter 1,05'te kalırsa duvar ~1,43–1,55 wu) oranı tutturur ama oda yine "sıkışık" okunur.
- Kenney'de kapı/pencere 2 hücrelik panelin dikeyde 1,17× esnetilmiş hâliydi; konsept yüksekliğine inmek için aynı panelin ~0,59× sıkıştırılması gerekir (kulp ve çerçeve bozulur). Bu yüzden Kenney'i alçaltmak yerine kendi kitimizi öneriyorum (§7).

### 2.2 Yeni sabitler (Ek 10 f: duvar tek sabit, başlangıç 1,15 wu, ayarlanabilir; karakter ölçeği ayrı karar)
- `WallRenderHeight` ve `WallHeightWorld` → **tek sabit, başlangıç 1,15 wu** (tam yükseklik; `VenueLayoutDefaults` MaxY hesabı bunu kullanır). Değer oynayarak ayarlanır.
- **Karakter ölçeği ayrı karardır (oynayarak ayarlanır; M13 Aşama 1 diliminde dokunulmaz).** Öneri: karakter hedef boyu 1,05 → **0,85 wu** (`CustomerView.targetHeight` ve personel görünümü; gölge, olay balonu ve masaya oturma ofsetleri buna bağlı yeniden doğrulanır). Karakter sprite'ı yeniden üretilmez, yalnız ölçek değişir.
- **Seçenek B (karakter 1,05'te kalırsa):** duvar 1,45 wu, kapı 1,15 wu; oda konseptten daha sıkışık okunur. **Önerilmez**, ama kod değişikliği en küçük yoldur.
- Eşya sprite ölçekleri (1,0 / 1,38 / 1,70) bu görevde incelenmedi; mevcut `itm_slot_machine_standard_a` ölçülerine göre eşyalar zaten konsept ölçeğine yakın (slot 1,19 wu ≈ duvar 1,15 wu).

## 3. Parça seti: kendi kutu-geometri duvar kitimiz (Kenney bırakıldı, kolon yok; Ek 10)

Tüm parçalar **eksen hizalı kutulardır** (zemin elması, duvar bir ince kutu, köşe kapağı kare kesitli kutu, kapak üstte düz bant). Her parça 128×64 px ızgarada **tam sayı piksel ofsetleriyle** yerleşir; zemin alfası ikili (binary) olur (Kenney POC'un dikişsizlik kuralı). Boyutlar §2'den; px değerleri 128-px hücrede, yaklaşık (betik kesin canvası hesaplar). **Aşama 1 diliminde yalnız #1, #2, #3 ve #4 (köşe kapağı/uç) üretilir; renkler düz yer tutucudur (tek palet/stil sözlüğü).** #5–#9 M13 devam'dadır.

| # | Parça | Tanım | Ölçü (wu / yaklaşık px) |
| --- | --- | --- | --- |
| 1 | **Zemin parçası** | 1 hücre elmas; doku: halı / parke / fayans; aile başına 2–3 doku, dikişsiz | 1,0×0,5 wu = 128×64 px |
| 2 | **Sol (kuzey-batı) duvar segmenti, 1 hücre** | **Katmanlı:** kalın kapak + yüz + lambri + süpürgelik (neon sonraki aşama); kenar eğimi 0,5 | 1 hücre = 64 px yatay, tepe 32 px alçalır; yükseklik 1,15 wu (147 px); tuval ≈ 96×192 px, pivot taban köşesi |
| 3 | **Sağ (kuzey-doğu) duvar segmenti** | Sol parçanın aynası **değil, ayrı üretilir** (ışık yönü: sağ yüz sol yüzden ~%10 açık; D-25 flipX burada ışığı bozar) | aynı |
| 4 | **Köşe kapağı ve uç parçaları (kolon yok)** | **Kolonsuz** köşe çözümü: (a) **iç köşe kapağı:** iki arka duvarın birleştiği düz, kare, pahsız köşe; kapak bandı köşede kesintisiz döner; (b) **uç parçası:** dış köşe, bölme duvarı ucu ve T-birleşimde kapakla kapanan düz dikdörtgen kesit (§1.4 son madde). Duvarlar kafes köşelerine oturur, parça o noktaya yerleşir | kesit = duvar kalınlığı (0,20 hücre); yükseklik duvarla aynı 1,15 wu |
| 5 | **Kapı boşluğu segmenti** | Duvar parçası + açıklık (1 veya 2 hücre) + lento (0,23 wu) | açıklık 0,92 wu yükseklik |
| 6 | **Alçak kesit duvar segmenti** (ön/bölme) | Kapak + krem dış yüz | 0,50 wu (64 px) |
| 7 | **Diorama kenarı** (isteğe bağlı) | Zemin döşemesi koyu ahşap kenar | 0,30 wu |
| 8 | **Cam çift kapı** (duvar nesnesi) | Çerçeve + yarı saydam cam + 2 kulp; kapı boşluğu segmentine takılır | 2 hücre genişlik, 0,92 wu yükseklik; sol/sağ yüz ayrı |
| 9 | **Duvar nesnesi slotları** | Çerçeve, ayna, aplik, raf, saat, neon tabela, kamera; duvar yüzü düzlemine hizalı (sol: eğim −0,5, sağ: +0,5) | **Alçak** slot: lambri çıtası (0,20–0,36 wu), **Orta**: merkez 0,60 wu (çerçeve 1×0,35, aplik 0,20×0,25), **Yüksek**: merkez 0,90 wu (tabela, saat, kamera) |

**Neden kolonsuz köşe kapağı:** konseptte ve REF-B'de birleşimleri kolon/kiriş çözüyor; **proje sahibi kolon istemedi (Ek 10 c)** ama "köşe kare olsun, çapraz geçiş olmasın" şartı aynen geçerli. Kolonsuz çözüm: iki duvar parçası + **tek köşe kapağı** (iç köşe) ve **tek uç parçası** (dış köşe, bölme ucu, T); pah yoktur.

**Stil (skin) kaydı (Ek 10 h):** parça geometrisi stilden bağımsızdır; yüzey (kapak/yüz/lambri/süpürgelik/zemin renkleri, Aşama 2'de doku) bir **stil kaydıdır** (stil kimliği + katman renkleri). Kit aynı geometriyle çoklu stil üretir; oyuncu duvar/zemin stilini seçer. Aşama 1'de tek varsayılan stil çalışır, veri yapısı çoklu stile hazırdır; seçim arayüzü sonraki dilimdir.

### 3.1 Üretim yöntemi karşılaştırması

| Ölçüt | (a) Blender'da parametrik kutu geometrisi + doku | (b) Saf 2D betik (Pillow: paralelkenar yüzler, kapak, köşe kapağı, doku eşleme, kontur) |
| --- | --- | --- |
| İş | Kutu üretimi kolay; doku için kutu/dünya projeksiyonu gerekir (Kenney UV'si uygun değildi, kutular için kolay); ışık, Freestyle kontur ve 4× süper-örnekleme ayarı ve tutarlılığı | Her yüz bir afin (kayma) dönüşümüdür: sol yüz sol eğim, sağ yüz sağ eğim, kapak paralelkenar; kolon 3 dörtgen. Gölge tonu yüz başına çarpan |
| Dikiş / örtüşme | Dikişsizlik kanıtı Kenney POC'ta var (sıfır boşluk) ama panel birleşiminde 1 px koyu çizgi çıktı | İnşa gereği kusursuz: tam sayı ofset, ikili alfa, boşluk yok |
| Bağımlılık | Tek Blender kuralı: Blender meşgulken üretim bekler; EEVEE/Freestyle sürümüne bağlı | Yalnız Python (Pillow); `tools/art/` altındaki mevcut betik ve test düzenine uyar; CI'da birim testi mümkün |
| Parametre değişimi (duvar yüksekliği, duvar kalınlığı) | Betik + yeniden render | Betik + yeniden çalıştır; saniyeler |
| Risk | Orta (kontur kalınlığı çözünürlükle oynar; doku projeksiyonu; Blender durumu) | **Düşük** (deterministik); risk: Pillow'da afin örneklemenin kenar yumuşatması (4× süper-örnekleme + sonra küçültme ile çözülür), kapı/pencere çukur derinliği için ek elle çizilen dörtgenler |
| Kapı/pencere derinliği (söve içe girintisi) | Ücretsiz (gerçek derinlik) | Elle iki ek dörtgen (söve içi); küçük iş |
| Doku zenginliği | Doku → kutu yüzü | Doku → afin yüz; aynı sonuç |

**Karar (Ek 10 b): (b).** Gerekçe: bütün parçalar ince kutular olduğu için gerçek 3D'ye gerek yok; saf 2D betik **deterministik, Blender bağımlılığı olmayan, test edilebilir ve dikişsizliği yapısı gereği garantileyen** yoldur. Blender yalnız **doğrulama referansı** (aynı odayı tek render alıp karşılaştırma; Kenney POC'taki "truth.png" yöntemi) ya da cam kapı gibi derinlikli tek tük parçalar için yedek olur. Yüzey dokuları **sonraki aşamada** (Aşama 2) Nano Banana'dan (**lambri ahşabı, duvar kâğıdı, parke, halı**; renkler bağlayıcı değil), geometri ve neon şeridi (düz renk + parlama) betikten; Aşama 1'de tüm yüzeyler düz renk yer tutucudur; D-30 E ("Nano Banana yalnız yüzey dokusu, script dönüştürür") ile birebir uyumludur.

## 4. Nesne envanteri

Sınıf: **Z** = zemin nesnesi (ayak izi + derinlik), **D** = duvar nesnesi (duvar yüzü + slot), **K** = karakter, **F** = efekt/ek katman. "Oyunda var mı": `Assets/_Project/Art/Generated/Items` ve `ScriptableObjects/Items` içinde salt-okunur arandı. Basamak: 1 = arka oda, 2 = depo kulüp, 3 = otel bodrumu (1/2/3 sütunu: ✓ kullanılır, — kullanılmaz, ± varyantla).

| Nesne (konsept) | Sınıf | Ayak izi (hücre) | Oyunda karşılığı | 1 / 2 / 3 |
| --- | --- | --- | --- | --- |
| Rulet masası (krupiyeli, oval, çark + felt) | Z | konseptte ~3–4×2; oyun 2×2 | `roulette_table` 2×2 (cheap/standard/luxury) ✓ | — / ✓ / ✓ |
| Slot makinesi (mavi, sarı, mor varyantlar, kırmızı işaret lambası) | Z | 1×1 | `slot_machine` ✓ (3 kalite); **renk varyantları yok** | — / ✓ / ✓ |
| Arızalı slot (duman + alev) | Z + F | 1×1 | yok (`CanBreak` var, görsel arıza hâli yok) | — / ✓ / ✓ |
| Bar tezgâhı (L/uzun, ahşap) | Z | konseptte ≈5×1 → 2×1 modül ×2–3 | `bar_counter` 2×1 ✓ (7 tema) | ± / ✓ / ✓ |
| Arka bar rafları (3 katlı şişe dolabı) | Z (duvara dayalı, yüksek) | 2×1, yükseklik ~1,1 wu | `bar_shelf_bottles` 2×1 ✓ | ± / ✓ / ✓ |
| Neon tabela (bar arkası, yazısız çizgi) | D | duvar slotu (yüksek, 1–2 hücre) | `neon_sign` var ama **zemin** eşyası 1×1 | — / ✓ / ✓ |
| Menü tahtası (duvarda küçük çerçeveli) | D | duvar slotu (orta) | yok | ± / ✓ / ✓ |
| Tabure (kırmızı, bar ve slot) | Z | 1×1 | `bar_stool` ✓ | ✓ / ✓ / ✓ |
| Yuvarlak masa + masa lambası + 2–4 sandalye | Z (set) | masa 1×1 + sandalye 1×1 ×2–4 → set ≈2×2 | `vip_lounge_table` 1×1 (T2), `chair` ✓; **yuvarlak masa seti yok** | ± / ✓ / ✓ |
| Tekli koltuk (bordo) | Z | 1×1 | yok | — / ± / ✓ |
| Kanepe (bordo, 2'li) | Z | 2×1 | `seat_set`/`sofa_set` 2×1 ✓ (7 tema) | ± / ✓ / ✓ |
| Sehpa (alçak ahşap) | Z | 2×1 küçük | yok | — / — / ✓ |
| Bitki (palmiye, beyaz saksı; 2 boy) | Z | 1×1 | `plant` ✓ (7 tema) | ✓ / ✓ / ✓ |
| Kordon direkleri + kırmızı ip | Z | 1×1 direk, ip bağlantılı zincir | yok | — / ✓ / ✓ |
| Kırmızı yürüyüş halısı | Z (zemin kaplaması) | ~2×5 | `rug` yalnız 1×1 | — / ± / ✓ |
| Giriş paspası + alçak sahanlık | Z | 2×1 | yok | ± / ✓ / ✓ |
| Resepsiyon / kasa masası (ahşap) | Z | 2×1 | `cash_register` 1×1; masa yok | ± / ✓ / ✓ |
| Kasa/terminal (slot odasında siyah masa) | Z | 1×1 | `cash_register` yakın | — / ± / ✓ |
| Duvar lambaları (aplik, sıcak sarı) | D | duvar slotu (orta) + halka ışık | yok (ışık 2D light ile yapılabilir) | ✓ / ✓ / ✓ |
| Çerçeveli tablo / koyu ayna | D | duvar slotu (orta), 1 hücre | `wall_painting` (7 tema) var ama **zemin** 1×1 eşyası | ± / ✓ / ✓ |
| Ahşap kapı (bar arkası koyu kapı) | D (yapısal açıklık) | duvar boşluğu 1 hücre | `rom_door_t1..t3` ✓ | ✓ / ✓ / ✓ |
| **Cam çift kapı** | D (yapısal açıklık) | duvar boşluğu 2 hücre | **açık istek:** `rom_wall_glass_t2_a`, `rom_wall_glass_t3_a` (ART_REQUESTS) | — / ✓ / ✓ |
| ~~Ahşap kolonlar~~ | — | — | **Kullanılmaz (Ek 10 c):** köşe kapağı + uç parçaları (§3 #4) | — |
| Su birikintisi (zemin lekesi) | F (zemin kaplaması) | 1–2 hücre | yok (olay "Kirlilik" var, görsel leke yok) | ✓ / ✓ / ✓ |
| Olay balonu (yuvarlak, beyaz halka, kuyruklu; yumruk/şişe/anahtar/damla/yıldız) | F | dünya üstü | ikonlar var: `icon_ai_event_glove/bottle/wrench/pipe/vipstar_a`; **balon kabı yok** (`VenueStatusBalloonView` düz renkli daire + "!") | ✓ / ✓ / ✓ |
| Sahne | Z | 2×2 | `stage_platform` T3 — **konseptte görünmüyor** | — / — / ✓ |
| Pencere | D | — | `rom_window_boarded` — **konseptte yok** | ± / ± / ± |
| Karakterler: krupiye (yelek+papyon), barmen, garson (siyah-beyaz), oturan misafir (arkadan, yandan), ayakta misafir | K | 1×1 ayak çapası | `chr_staff_*`, `chr_guest_*`, `chr_customer_*_sit_*` ✓; **arkadan ¾ oturma yok** (M11b) | ✓ / ✓ / ✓ |
| Gözlüklü takım elbiseli figürler (3 adet) | K | — | **D-30 Ek 3: dekor güvenlik figürü kaldırıldı**; konsepttekiler **üretilmez** | — |

## 5. Üretim yolu ve iş bölümü

### 5.1 Stil çapası ile nesne üretimi
Konsept görsel her çağrıda **ek referans** olarak verilir; STYLE BLOCK v3 (`docs/ART_REQUESTS.md`, satır 136–140) metni şablonun başına **aynen** yapıştırılır, ardından açı şablonu (`angle_<WxD>_<low|tall>.png`) ve konsept eklenir. Konsept yalnız **tasarım dili, palet, çizgi ve oran** içindir; kopyalanacak parça seçilir ("bu görseldeki X").

**Kopyala-yapıştır şablon (İngilizce; köşeli parantezleri doldur):**
```text
[Paste STYLE BLOCK v3 here verbatim.]
Reference images: (1) the concept image of the cutaway casino (style anchor), (2) the angle template angle_[W]x[D]_[low|tall].png.
Subject: Draw ONLY the [OBJECT] that appears in the concept image at [LOCATION IN IMAGE], as a single isometric object sprite in the exact same art style, outline weight, palette and 2:1 dimetric angle as the concept. Front facing toward the lower-left. Show the COMPLETE object even where it is partly hidden or occupied in the concept (no people, no props that are not part of it). Same flat colours and one cel-shadow tone; NO glow halos, NO light pools, NO floor shadow, NO gradients, NO background elements. Use the angle template only for camera angle, footprint ([W]x[D] cells) and overall height. The object fills about 75-80% of the canvas, centered, on a perfectly flat solid #E6E6E6 background, nothing cropped. Details: [DETAILS]. No text, letters, numbers, logos or watermark.
```
**Örnek 1 — slot makinesi (sarı):** `[OBJECT]` = "slot machine, yellow-and-red cabinet with a red beacon light on top, three reels, glowing cash-out tray"; `[LOCATION]` = "second machine from the left in the slot room (right side of the image)"; şablon `angle_1x1_tall.png`; `[DETAILS]` = "cabinet width about half a cell, height about 1.2 cell widths, rounded top marquee, yellow trim outline".
**Örnek 2 — bar tezgâhı (2×1 modül):** `[OBJECT]` = "wooden bar counter module with a lighter counter top and darker front panel, no stools, no bottles, no people"; `[LOCATION]` = "the long bar in the upper right"; şablon `angle_2x1_low.png`; `[DETAILS]` = "dark wood front with recessed panels, a thin foot rail, counter top at about 0.5 cell widths high".
**Örnek 3 — cam çift kapı (duvar nesnesi):** `[OBJECT]` = "glass double door in a thin grey metal frame with two vertical handles, as a WALL object seen on the left (north-west) wall face, door height slightly taller than a standing chibi, no surrounding wall, no carpet"; `[LOCATION]` = "the entrance door at the bottom left"; şablon: duvar yüzü şablonu (yukarıdaki kit parçası #8'in sol yüz kılavuzu; önce betikle üretilir); `[DETAILS]` = "semi-transparent blue-grey glass, light grey frame, slight frame thickness visible on the right side".

Çıkan görseller M12 normalize betiğinden (`tools/art/process_delivery.py`: arka plan anahtarlama, kırpma, tuval, pivot) ve PASS/FAIL kapısından geçer.

### 5.2 Bu yol neden stil tutarlılığı verir, riskleri
- **Neden:** tek ortak görsel tüm nesneler için aynı çizgi kalınlığını, paleti, "kesit mekân" oranını ve gölge dilini taşır; model yeni stil uydurmak yerine bu görseli örnek alır. Konseptin açısı ölçüldü (0,506–0,509, 2:1) ve oyun ızgarasıyla aynı; açı şablonu ayrıca sabitler.
- **Riskler:** (1) *Çözünürlük:* konseptte bir slot ~165 px, masa ~90 px; model bunu "yeniden çizer", ayrıntı bozulabilir. (2) *Oklüzyon:* nesneler karakter/masa arkasında yarım; "tam çiz" talimatı gerekir, yine de hayal edilen kısım tutarsız olabilir. (3) *Pişmiş ışık:* konseptteki parlamalar, yumuşak gölgeler ve vinyet nesneye sızabilir; STYLE BLOCK "gradyan yok, gölge yok" der, şablon bunu açıkça yasaklar. (4) *Palet kayması* ve nesnelerin birbirine göre ölçeği: M12 normalizasyonu ayak izine göre ölçekler. (5) *Konseptin kendi ölçek tutarsızlığı* (duvar 123–178 px) nesneye de geçebilir; footprint şablonu bu yüzden zorunludur. (6) Konseptteki metinli parçalar ("Neon" yazısı) STYLE BLOCK ile çakışır; yazısız çizim istenir.

### 5.3 Konsept = örnek yön (Ek 10 g)
Konsept bir **örnek/yön göstergesidir**; hangi basamağa ait okunduğu ve renk dili (mor neon vb.) proje sahibi için önemli değildir ve bağlayıcı değildir. **"Konsept 2. mi 3. mü basamak" sorusu kapandı.** Yön olarak geçerli olanlar: alçak kesit duvarlar (ön/bölme), katmanlı duvar, yoğun dekor, olay balonları, sade parlak HUD. Basamak farkları (renk/doku/dekor yoğunluğu) stil kayıtlarıyla (Ek 10 h) ve eşya kalitesiyle verilir; kararı M13/M04 spesifikasyonları ve oynanış verir, bu belge vermez.

### 5.4 1. basamak (arka oda) aynı kitten nasıl türetilir
Aynı geometri (kutu kiti, 128×64, kolonsuz), farklı yüzey seti (stil kaydı): duvar **tuğla + sıva + çatlak** (REF-B ve mevcut oyun dokusu), lambri **işlenmemiş ahşap**, neon yerine **sarkan ampul/aplik sarı ışık**, halı yerine **çıplak parke ve eski beton**, hasarlı/boyalı/sağlam üç durum (mevcut `damaged/painted/solid` mantığı). Eşyalar **cheap** varyantlarda; oyun sayısı 2 (Hi-Lo + barbut); kordon, cam kapı, kırmızı halı, neon yok. Yeni parça gerekmez; yalnız stil kaydı (renk, sonra doku) değişir (M13 "aynı parça seti farklı stillerle 3 basamak" ilkesi). Tuğla/sıva/çatlak dokuları Aşama 2'dedir.

### 5.5 Sizden gerekenler
**Şimdi başlayabilirsiniz (D-30 Ek 12; karar beklemeden):**
1. **Pilot nesne seti** (5–6 görsel; asset üretimi sizin işiniz; konsept stil çapası olarak verilir, boyutlar M12 normalize betiğiyle eşitlenir): sarı slot, bar tezgâhı 2×1, yuvarlak masa + sandalye seti, tekli koltuk, bitki, kordon direği. Amaç: stil çapası yolunun tutarlı çıktı verdiğini görmek. Nesnelerin ölçeği bu belgenin ölçüleriyle zaten uyumlu; duvar yüksekliği kararına bağlı değil.
2. ~~Konsepti nihai hedef olarak onaylayın~~ **Kapandı (Ek 10 f, g):** konsept yalnız örnek yöndür; duvar tek sabit **1,15 wu** (başlangıç); karakter ölçeği (0,85 wu önerisi) ayrı karardır ve oynayarak ayarlanır.
3. ~~Konsepti 2. mi 3. mü basamak sayacağız~~ **Kapandı (Ek 10 g):** bağlayıcı değil (§5.3).

**Bekleyin (bağımlı):**
- Duvar/zemin **doku setleri** (duvar kâğıdı, lambri ahşabı, parke, halı, tuğla; sonraki aşama): önce yukarıdaki geometri sabitleri ve kit (betik) onaylanmalı; ardından 1024×1024 dikişsiz doku şartnamesi yazılır.
- **Cam çift kapı, duvar nesneleri (aplik, çerçeve):** (M13 devam) önce duvar kiti geometrisi (betik prototipi) çıkmalı; kılavuz yüz şablonu olmadan istek yazılamaz.
- **Arkadan ¾ oturma karakterleri** (konsept slot önünde oturanlar): M11b/M07'nin karakter sınıfı kararından sonra.
- **Arayüz görselleri:** M14 örnek sayfa onayından sonra (D-30 Ek 2).

## 6. Konsept ile STYLE BLOCK v3 / D-30 / D-25 uyumu

### 6.1 Çelişen noktalar ve çözüm
| Konu | Konsept | Kural | Çözüm |
| --- | --- | --- | --- |
| Kontur | İnce koyu kontur (`#1F1F21`–`#302128` ölçüldü) | STYLE BLOCK: `#29202B` | **Uyumlu**; renk betikte `#29202B`'ye sabitlenir |
| Gölge/ışık | Yumuşak gölge lekesi, neon ve aplik parlaması, ışık havuzu, vinyet | "Tek hücre gölge tonu, gradyan yok, nesne altında gölge yok" | **Sprite'lara pişirilmez;** parlama, ışık havuzu ve gölge Unity'de (M12 ortak 2D ışık, eklemeli parlama sprite'ı, mevcut `_shadow` lekeleri) |
| Gradyan | Duvarda neon çevresi, halıda hafif doku, HUD'da hafif gradyan | Gradyan yok | Duvar yüzü **düz renk + tek gölge tonu**; doku katmanı Nano Banana dokusu olarak düz dolgudan "hafif benek"e kadar serbest (D-30 E doku-yalnız); neon parlaması Unity |
| Parça üretimi | Duvar ayrıntısı (çukur panel, kaide, başlık) çok | D-25/D-30: duvar-zeminde yapay zekâ yalnız doku | Ayrıntı **betik geometrisi** (çukur paneller düz renk bantlarıyla) ve doku katmanıyla; Nano Banana duvar yüzü çizmez |
| Eşya yönü | Işık sabit değil | D-25: 2 yön + flipX | Kabul; eşyada tek gölge tonu sol-altta, flipX ışığı ters çevirir (bilinen sınır). **Duvar parçaları için flipX kullanılmaz** (§3, #3) |
| Rozet | "LICENSED" rozeti | ART_REQUESTS: "mekân hep yasadışıdır; LICENSED kopyalanmaz" | Konsept HUD'unda var, mevcut oyun HUD'unda da var; içerik kararı bu belgede **değil** (M14) |
| Gözlüklü figürler | 3 dekor güvenlik/kapıcı | D-30 Ek 3: kaldırıldı | Üretilmez; "Güvenlik / fedai" personel rolü ve kapıcı rolü bu karardan etkilenmez |
| Metin | "Neon" yazısı, olay günlüğü, rakamlar | STYLE BLOCK: sprite'ta metin yok | Metinler Unity/TMP; tabela yazısız çizgi |

### 6.2 Konsept HUD'u (M14 için referans)
Konseptteki HUD **mevcut oyun HUD'uyla yapısal olarak neredeyse aynıdır** (1920×1080'e indirgenince üst panel ~1030×75 px, mevcutta 1027×80 px; sol üst rozet, sağ üst "city rank", sol alt 5 ikon, sağ alt hız düğmeleri). Yapı farkları:

| Öğe | Konsept | Mevcut oyun | Alınmalı mı (Ton A ile uyum) |
| --- | --- | --- | --- |
| Genel ton | Açık, soğuk gri-mavi (`#E5EDF0`), yuvarlak köşeli, hafif gölge, beyaz iç parlama | Krem/ten, ahşap çerçeveli, pul pul | **Evet, ton olarak:** parlak/sade Ton A ile örtüşüyor; renk (soğuk açık gri) M14 örnek sayfasında test edilir |
| Üst istatistik paneli | Etiket (küçük, büyük harf, gri) üstte; değer (iri, kalın) altta; ince bölücü çizgiler; **ısı çubuğu gradyanlı (kırmızı→turuncu→sarı) ve işaretçi üçgeni, yüzde yok** | Etiket + değer; ısı gri hap + "%0" | **Evet:** etiket-değer düzeni ve ısı çubuğu işaretçisi |
| Olay günlüğü | Sol panel, 5 satır, renkli uyarı üçgeni/yıldız simgesi | "Objectives" paneli + Necmi öğretici kutusu | **Evet, ek olarak** (görev listesi ayrı kalır): olaylar tek bakışta okunur |
| Dünya olay balonları | Yuvarlak, beyaz halkalı, kuyruklu, **büyük renkli glif** (yumruk, şişe, anahtar, damla, yıldız) | Masa üstü küçük renkli daire + "!" | **Evet** (M06/M13): ikon seti (`icon_ai_event_*`) hazır; balon kabı yeni |
| Alt araç çubuğu | 5 **ayrı beyaz yuvarlak-kare düğme** (çekiç, kişi, jeton, grafik, kişiler), ~52 px @1080 | Krem hap içinde küçük ikon | **Evet:** büyük ikon + ayrı düğme (Ton A "büyük ikonlar") |
| Hız düğmeleri | Duraklat, 1×, **2× aktif: yeşil dolgu + sarı halka**, 3×, saat | Aynı, aktif yeşil daire | **Evet:** aktif durum daha net; saat/zaman göstergesi korunur |
| Plan/Wardrobe/Staff altın hap düğmeler | Yok (çekiç = inşa) | Var (PLAN, Wardrobe, Staff) | Ton A "tek ana buton" ilkesine göre **ayrı karar** (M14/M10) |
| Panel kenara yapışma | Alt çubukları ekran kenarına taşar | Yüzer | Opsiyonel |
| Para formatı | `$1,450,250` | `$1,440` | Gösterim, oyun içeriği; M14'te sayaç yazısı kararı |

Not: proje sahibi önceki arayüzleri beğenmedi; **örnek sayfa onayı (D-30 Ek 2)** burada da geçerlidir. Bu tablo yalnız yapı önerisidir.

## 7. Kenney kararı (Ek 10 a: bırakıldı)
- **Köşe pahı:** Kenney'in `wallCorner` parçası pahlı geometriye sahip; iç köşede ~6 px çentik üstte kalıyor. Parçanın modeli düzenlenmeden kare köşe çıkmaz; ayrıca dış köşe ve T-birleşim kitte yok (POC raporu).
- **Yükseklik:** kit duvarı 1,29 hücre yüksekliğinde; 237 px yüz için dikeyde **1,17× esnetildi**; kapı/pencere yalnız 2 hücrelik panelde var (1 hücrelikte esneme 2,3×). Konsept yüksekliğine (~140 px) inmek için ~0,59× sıkıştırma gerekir; kapı/pencere bozulur.
- **Doku:** kit UV'si bizim dokumuza uygun değil (POC sorun #1); konseptin lambri, mor duvar kâğıdı ve neonu zaten kit dışı katmanlar.
- **Karar (Ek 10 a):** **Kenney duvar/zemin hattından çıkarıldı** (referans bile gerekmez; öneri "yalnız referans" idi, proje sahibi bunu da gereksiz buldu) (POC hattı ve ölçüm kanıtı arşivde kalır). Yerine §3'teki **kendi kutu-geometri kitimiz** (parça #1–#9, kolonsuz) gelir. Gerekçe: şikâyetin iki kökü de (pah ve yükseklik) kit geometrisinden geliyor; kendi kitimizde duvar yüksekliği bir sayı, köşe düz bir köşe kapağı parçası. Bu kararla D-30 Ek 7 ("Kenney Furniture Kit adayı") **reddedildi**; D-30 Ek 7'deki "alternatif yol: parçaları koddan çizmek (paralelkenar + Nano Banana dokusu)" doğrudan seçilmiş olur. Kenney Furniture Kit kullanılmadığı için `CREDITS.md`'ye işlenmez. **Karar proje sahibi tarafından verildi (D-30 Ek 10).**

## 8. Gerçekçilik notu: konsepti oyunda yakalamak

| Unsur | Durum | Neden / mevcut kod |
| --- | --- | --- |
| 2:1 kesit diorama, alçak ön duvar, tam arka duvar | **Yakalanabilir** | Mevcut ızgara ve duvar sistemi 2:1; kit + sabitler (§2–3) yeterli |
| Kare köşeli, **kolonsuz** katmanlı duvar kiti | **Yakalanabilir** | Saf 2D betik; M13 Aşama 1 dilimi (düz renk) |
| Duvar yüzeyi, lambri, neon dili (renk bağlayıcı değil) | **Yakalanabilir, sonraki aşama** | Doku + betik; neon parlaması Unity 2D ışık; Aşama 1'de düz renk |
| Duvar lambası, çerçeve, tablo (duvar slotu) | **Yakalanabilir** (yeni sınıf) | D sınıfı M13'te tasarlanacak; bugün zemin eşyası |
| Yoğun dekor (bitki, kordon, halı, sehpa, koltuk) | **Yakalanabilir, çok asset** | ~15 yeni nesne; Nano Banana + M12; dekor katalog işi |
| Olay balonları (glifli yuvarlak balon) | **Yakalanabilir** | İkonlar var (`icon_ai_event_*`); `VenueStatusBalloonView` düz daire; yeni balon kabı (M06/M14) |
| Oturan müşteriler (slot önünde, masada) | **Kısmen var** | Oturma sprite'ları ve koltuk yuvaları var (`SeatedSpriteKey`, `VenueCrowdPlanner.BuildSlots`); **arkadan ¾ oturma yok** (M11b) |
| Masa canlılığı (çark dönüşü, makine nabzı, zar, +$ etiketi) | **Var** | `TableLifeFx` |
| Kavga, tartışma, kusan müşteri animasyonu | **Zor** | Konseptte poz + balon; kod yalnız yürüme/oturma ve masa efektleri; özel poz seti (M11b) |
| Duman/alev, su birikintisi | **Yakalanabilir, kod yok** | Parçacık efekti ve zemin leke sprite'ı yok |
| ~35–40 karakterlik kalabalık | **Zor** (ayar + denge) | Kalabalık planlayıcı (`VenueCrowdPlanner`) var; yoğunluk ve performans M07 ayarı; ilk basamakta imkânsız (mekân küçük, oyun sayısı 2) |
| Konseptteki oda büyüklüğü (3 oda, L biçimli) | **Basamağa bağlı** | 1. basamak 3 oda sınırında ama oda boyutları (4×4…) konseptten küçük; 2. basamakta 6 oda |
| Yumuşak ışık havuzları, vinyet | **Yakalanabilir** | M12 ortak 2D ışık/color grading (henüz yok: M12 durumu "kısmi") |
| Illüstrasyon mükemmelliği (tutarlı ışık, mükemmel oran) | **Zor** | Konsept tek illüstrasyon ve kendi içinde tutarsız (§0); hedef his ve oran, piksel birebirliği değil |

## 9. M13/M14'e yansıtılanlar (D-30 Ek 10–12 ile onaylandı; DECISIONS/MODULES güncellendi)

**M13 (mekân ızgara görsel sistemi)**
1. Duvar yüksekliği **tek sabit, başlangıç 1,15 wu** (ayarlanabilir); karakter ölçeği (0,85 wu önerisi) **ayrı karar, oynayarak**; Seçenek B (1,45/1,05) yedek. İki ayrı duvar sabiti ve zemin türü ölçekleri tek değere iner.
2. **Kesit kuralı:** arka duvarlar tam (1,15 wu), ön/bölme duvarları alçak 0,50 wu; diorama kenarı (0,30 wu) isteğe bağlı.
3. **Köşe/T-birleşim = köşe kapağı + uç parçası; kolon yok** (proje sahibi istemedi); pahlı geçiş yok. Parça seti §3'teki #1–#9; Aşama 1 diliminde #1–#4.
4. Üretim: **saf 2D betik** (Pillow, afin yüz, 4× süper-örnekleme, ikili zemin alfası, tam sayı ofset); Blender yalnız doğrulama referansı. Sol/sağ duvar ayrı üretilir (flipX yok).
5. Duvar nesnesi sınıfı: slotlar **alçak / orta (0,60) / yüksek (0,90)**; çerçeve, aplik, raf, saat, kamera, neon tabela, cam çift kapı (2 hücre).
6. **Kenney bırakıldı** (Ek 10 a); D-30 Ek 7 geçersiz.
7. Konsept **örnek yön**; renk ve basamak eşlemesi bağlayıcı değil (§5.3). Basamaklar aynı kitin farklı **stil kayıtlarıdır** (§5.4).
8. Eksik nesne listesi (§4): yuvarlak masa seti, tekli koltuk, sehpa, kordon, kırmızı yürüyüş halısı (çok hücreli), giriş paspası, resepsiyon masası, aplik, menü tahtası, cam çift kapı (açık istek `rom_wall_glass_t2/t3_a`), arızalı slot hâli, su lekesi.
9. **Mekân stili (skin) seçilebilir** (Ek 10 h): kit aynı geometriyle çoklu stil; stil kaydı = kimlik + katman renkleri; seçim arayüzü M13 devam.
10. **Aşama 1 kapsamı:** yalnız iki arka duvar + ızgara zemin, tek dikdörtgen oda, düz renkli katmanlı duvar (kalın kapak, yüz, lambri, süpürgelik); yüzey dokuları ve neon sonraki aşama; çoklu oda, bölme/alçak kesit duvar, duvar nesnesi slotları, cam çift kapı, kapı boşluğu ve harap varyantlar M13 devam.

**M14 (arayüz)**
1. Konsept HUD yapısı referanstır (§6.2): etiket-değer üst panel, ısı çubuğu işaretçisi, olay günlüğü paneli, ayrı beyaz araç düğmeleri, belirgin hız aktif durumu, glifli olay balonları.
2. Örnek sayfa kuralı (D-30 Ek 2) geçerli; renk (soğuk açık gri) örnek sayfada test edilir, doğrudan benimsenmez (konsept rengi bağlayıcı değil).

## 10. Belirsizlikler
- Hücre genişliği W≈137 px tahmini (±10); tüm "wu" değerleri buna bağlıdır. Oranlar (kb, duvar/W) daha sağlamdır ama konseptin kendi iç tutarsızlığı (duvar 123–178 px) yüzünden ±%20 pay vardır.
- Karakter boyu 5 figürden (97–120 px); konsept karakterleri aynı derinlikte değil.
- Rulet masası ayak izi (3–4×2) ve bar uzunluğu (≈5×1) piksel genişliğinden kestirildi.
- Rulet feltı rengi örnekleme kirli olduğu için göz kestirmesi.
- REF-B duvar/karakter oranı (2,5–3) kaba ölçüm (görsel 1024 px, kırpma yok).
- Konseptin yüksek çözünürlüğü (2720×1530) depoya küçültülerek (2000×1125) konuldu; özgün dosya oturum geçici klasöründe (`…\scratchpad\vt\orig.png`) ve proje sahibinin yükleme klasöründe duruyor; ölçümü yeniden yapmak gerekirse özgünden yapılmalı.
- Oyunda `wall_painting`, `neon_sign` gibi öğelerin bugün **zemin** eşyası olması ve `VenueOpeningKind` ile kapı/pencere çizilmesi koddan okunan bilgidir; duvar nesnesi sınıfına geçişin kayıt uyumluluğu bu belgede değerlendirilmedi (M13 Aşama 0).

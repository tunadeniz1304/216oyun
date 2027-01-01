> Bu doküman "docs/House Edge — Oyun Konsepti ve Milestone 2 Rehberi.pdf" dosyasının Markdown dönüşümüdür. Çelişki olursa PDF esastır; ancak `docs/DECISIONS.md` kararlarıyla (özellikle **D-29: saf tycoon'a geçiş**, 2026-12-19, ve **D-30: oynanış revizyonu**, 2026-12-20) güncellenen bölümlerde bu Markdown ve `DECISIONS.md` esastır.

# House Edge — Tasarım Dokümanı v0.3

Dec 11, 2026 · Berke

## Özet

> **Ekip kararı (22 Aralık 2026):** Bu dökümanın hangi kısımlarının uygulanacağı `KARARLAR.md` dosyasında; çelişkide o dosya geçerlidir (D-31). Metinden hiçbir şey silinmedi. Aşağıda **Rafta** yazan kısımlar şimdilik yapılmıyor, sonra geri alınabilir. Olay listesi `OLAYLAR.md`, iş listesi `ISLER.md`.

Bu sürüm ekibin kararlarına göre yazılmıştır. 46 kararın 45'i verildi; yalnızca ısı ve baskın ayarı (K30) paper playtest'e bırakıldı. Kararların tamamı sondaki "Karar kaydı" tablosunda.

Çalışma fikri: House Edge, oyuncunun küçük bir başlangıç sermayesiyle şehir haritasından derme çatma bir paravan mekan seçerek başladığı ve zamanla daha güvenli, daha büyük mekanlara taşınarak yeraltının en büyük kumarhanesini kurduğu, 2.5D chibi tarzında saf bir kumarhane tycoon oyunudur. Oyuncu kumar oynamaz; kumarı tasarlar ve işletir: masaların ev avantajını ayarlar, mekanı tadilat eder, düzenler, makine, masa ve personelle donatır, gece boyunca krizlere müdahale eder, para kazanır ve polisten kaçar. Olay örgülü bir hikaye yoktur; dünya olaylar, tekrar eden karakterler ve büyük anlardaki kısa sahnelerle anlatılır.

D-29 ile değişenler (2026-12-19, tycoon pivotu):

- Sokak perdesi (1–5. geceler), sokak oyunları, hile mini oyunları, yakalanma/dayak sahnesi ve oyuncunun masaya oturması kaldırıldı. 9 kumar oyunu yalnız müşterilerin oynadığı mekan eşyaları olarak kalır.
- Oyun başlangıç sermayesiyle doğrudan şehir haritasından, 1. basamak mekan seçimiyle başlar.
- Gecenin açık fazı aktif yönetimle dolar: tıklanarak çözülen anlık olaylar, personeli sürükleyerek yönlendirme, gece sırasında canlı yerleştirme ve yükseltme.
- Çekirdek döngü iki katmana (gece + meta) indi; kilometre taşları yeniden numaralandı. Kara Necmi danışman karakteri olarak kalır.

D-30 ile değişenler (2026-12-20, r19 oynanış geri bildirimi):

- Çöp temizleme oyun içi akıştan kalktı: mekân alınınca kısa bir ilk-giriş ara sahnesi (işçiler, toz, öncesi-sonrası) oynar ve oyun temiz bir odayla başlar; tadilat yükseltmeleri satın alma olarak kalır.
- İlk mekânla ücretsiz bir çırak krupiye gelir; ilk gece yönlendirmelidir (masa → krupiye → "Geceyi Aç") ve oyuncu para harcayıp kilitlenemez.
- 1. basamakta yalnız 2 oyun açıktır (Hi-Lo masası + barbut, $1.200); ikisi başlangıçta birlikte alınamaz ($400 + $1.200 = $1.600 > kalan $1.500; bilinçli ilk karar, M05'te doğrulanır); slot ve çarkıfelek 2. basamaktadır.
- Ek kararlar (D-30 Ek 1–12, 2026-12-20): görsel yön 2D chibi sprite olarak onaylandı; arayüz tonu parlak, sade, okunaklı sosyal oyun stilidir (CarTown/CityVille/Game Dev Tycoon) ve toplu üretimden önce proje sahibi tek bir örnek sayfayı onaylar; mekânda dekor güvenlik figürü ve oyuncu avatarı şimdilik yoktur; ilk-giriş ara sahnesi 2. ve 3. basamakta da (kısa) oynar; duvar/zemin Aşama 1 **kendi basit kutu-geometri kitimizle, saf 2D betikle** yapılır (Kenney bırakıldı; kolon yok, katmanlı düz renkli duvar, tek dikdörtgen oda dilimi, duvar yüksekliği tek sabit ~1,15 wu); oyuncu duvar/zemin stilini (skin) seçebilir (Ek 10–12).
- Mekân duvar ve zeminleri ızgara parçalarından kurulur (doku yalnız yüzeydir); arayüz ortak bir tasarım sistemine göre yeniden yapılır. `perk_daredevil` kaldırıldı.

v0.2'den v0.3'e değişenler (tarihî kayıt; sokakla ilgili maddeler D-29 ile geçersizdir):

- Mekan hep yeraltında kalır; ruhsat ve yasallaşma yolu kaldırıldı. Güvenlik paravan mekan ve taşınmayla artar.
- Mekanlar arası ilerleme şehir haritasıyla olur; oyuncu ilk mekanından daha iyi mekanlara taşınabilir, her mekan kendi içinde de büyür.
- ~~Sokak perdesi zamanlama ve refleks tabanlı hileli kumar oyunlarıyla yeniden tasarlandı; yakalanmanın bedeli var.~~ (D-29 ile kaldırıldı)
- Mekan oyunu sayısı 9'a çıktı (crash, arcade roket makinesi olarak 1980'lere uyarlandı); D-29 sonrası bunları yalnız müşteriler oynar.
- Karakter geçmişi (origin) kaldırıldı; karakter sade başlar, kıyafet ve aksesuarlar satın alınır ve prestiji etkiler.
- Personelde 10 rolün tamamı, moral ve yorgunluk var; 4 dekor teması var; mekan ilk girişte kendiliğinden toparlanır, yükseltmeler tadilatla yapılır (D-30).
- Para birimi $. Oyun Unity'de sıfırdan yazılıyor; ders kitabındaki tutorial'lar temel alınmıyor.
- Takvim: Syllabus'taki tarihler M2 için 18 Kasım, M3 için 16 Aralık, final teslim için 10 Ocak 2027 23:59. Güncel tarihleri ekip, hocanın sözlü açıklamasına göre takip ediyor.

## Milestone 2 gereksinimleri ve karşılıkları

Syllabus'taki her M2 maddesi aşağıdaki bölümlerle karşılanır. Teslim paketini bu tablodan kontrol edin.

| Syllabus maddesi | Bu dokümandaki bölüm | Kitap bağlantısı |
| --- | --- | --- |
| Hedef oyuncu, amaçlanan deneyim | Oyun konsepti | Ch. 8 |
| Çekirdek oyun döngüsü | Çekirdek döngüler | Ch. 2 (MDA), Ch. 7 |
| Hedefler (objectives) ve kurallar | Oyun yapısı; Kural kâğıdı | Ch. 2–3 (formal elements, inscribed layer) |
| Gerçekçi kapsam | Kapsam ve takvim | Ch. 7 (scope management) |
| Oyuncu odaklı tasarım hedefleri | Tasarım hedefleri | Ch. 8 |
| Paper prototype / düşük çözünürlüklü temsil | Paper prototype kiti | Ch. 9 |
| Kural kâğıdı | Kural kâğıdı | Ch. 9 |
| Playtest: sorular, katılımcı geri bildirimi, gözlemler, önceliklendirilmiş revizyonlar | Playtest planı | Ch. 10 |

Not: Rapor puanını artıran şey kavramları adlarıyla kullanmaktır. Örneğin "Isı göstergesi, başarıya karşı bir negatif geri besleme döngüsüdür (Ch. 11)" veya "Kumar teması kültürel katmanda bir tasarımcı sorumluluğu doğurur (Ch. 6)" gibi cümleler, değerlendiriciye dersi uyguladığınızı gösterir.

## Oyun konsepti

High concept (tek cümle): Kahvehanenin arka odasından şehrin en büyük yeraltı kumarhanesine yükselirken, her gece kâr, itibar ve polisin dikkati arasında risk dengesi kurduğun bir tycoon oyunu; sen evsin, ev her zaman kazanır ve bedelini birileri öder.

| Alan | Karar |
| --- | --- |
| Çalışma adı | House Edge (alternatif: "Arka Odadan Saraya") |
| Tür | Saf yönetim / tycoon: inşa, özelleştirme, personel ve gece boyunca canlı kriz yönetimi (oyuncu kumar oynamaz; 9 kumar oyunu müşterilerin oynadığı mekan eşyalarıdır) |
| Platform | PC (Windows build), fare ile oynanır |
| Oturum süresi | Yaklaşık 90 dk (60 gece) + sınırsız devam; bir gece 2–3 dk |
| Görsel ton | 2.5D izometrik, chibi karakterler, sade ve düz renkli; mekan seviyesine göre değişen renk dili |
| Referanslar | Game Dev Tycoon (ilerleme ve ekran düzeni), Two Point Hospital (mekanı yerleştirerek kurma, canlı kriz yönetimi), Papers, Please (gece sonu raporu, ahlaki ödünleşimler), Reigns (kart tabanlı olay kararları) |
| Ayırt edici özellik (USP) | Oyuncu masaya oturmaz, masayı kurar: her oyunun ev avantajını kural seçimi ve RTP ile kendisi ayarlar, hile anahtarını açıp açmamaya kendisi karar verir ve gece boyunca krizleri canlı yönetir. Risk kartta değil mekan kararlarındadır; oyuncu evin neden kazandığını evin tarafından öğrenir (bkz. D-29) |

### Tasarım sütunları (pillars)

Her özellik bu üç sütundan en az birine hizmet etmeli; etmiyorsa kapsam dışıdır.

1. Risk senin kararın, ama masada değil mekanda. Ev avantajını ne kadar açacağın, hangi masayı hileleyeceğin, kime rüşvet vereceğin, ne kadar borçlanacağın ve gece krizine kimi göndereceğin para, itibar ve ısı (polis dikkati) arasında bir takastır; güvenli seçenek hep vardır ama yavaştır.
2. Arka odadan saraya. İlerleme gözle görülür: mekan her seviyede görsel olarak değişir, yeni masa, müşteri ve olaylar açılır.
3. Ev kazanır, ama bedeli var. Hile, rüşvet ve bağımlı müşteri gibi olaylar kazanılan paranın kimden geldiğini sessizce hatırlatır; mekanın namı oyuncunun nasıl bir patron olduğunu yansıtır.

### Hedef oyuncu

Birincil: 18–30 yaş, PC'de yönetim ve strateji oyunları oynayan (Game Dev Tycoon, Two Point Hospital, Papers, Please) oyuncular. Haftada birkaç kez 30–60 dakikalık oturumlar oynar, sayılarla uğraşmaktan keyif alır, kendi kurduğu bir şeyin büyümesini izlemekten keyif alır.

İkincil: Kumarhane temasını ve kart/masa oyunlarını (blackjack, rulet, pişti) sevenler. Tanıdık oyunları bu kez evin gözünden görürler: kural seçimi ve RTP'nin kâra nasıl döndüğünü izlemek onların giriş kapısıdır.

Hedef olmayan: Gerçek parayla kumar arayan kullanıcılar. Oyunda gerçek para, mikro ödeme veya loot box yoktur; bu bilinçli bir karardır (bkz. Dünya, anlatım ve sorumluluk).

### Amaçlanan oyuncu deneyimi

Oyuncu ilk 10 dakikada kısıtlı sermayeyle eski bir arka odayı devralan (ilk girişte işçilerin hızlıca toparladığı) acemi bir patron gibi hissetmeli: her dolar ve her gece krizi önemlidir, ilk masayı nereye koyacağı ve ev avantajını ne kadar açacağı gerçek bir risktir. Ortada, sistemi çözdüğünü hissettiği bir "patronluk" hazzı yaşar: mekanı düzenler, personel tutar, rüşvet dağıtır, krizleri bastırır. Uzun vadede ise kendi tasarladığı kumarhaneye bakıp gurur duyar; her yeni oda, unvan ve sıralama basamağı bir ödüldür. Duygu eğrisi: gerilim → ustalık → gurur.

MDA çerçevesinde (Ch. 2) hedeflenen estetikler: Challenge (kaynak dengesi ve gece krizlerine canlı müdahale), Fantasy (yeraltı patronu olmak), Expression (mekanı kendi zevkine göre kurmak), Discovery (yeni odalar, oyunlar ve olaylar). Narrative bilinçli olarak geri plandadır: anlatı, olayların içindeki kısa sahnelerle verilir.

## Tasarım hedefleri

Her hedef, kitabın Ch. 8'deki oyuncu odaklı hedef başlıklarından birine bağlanır ve playtest'te ölçülebilir bir başarı ölçütü taşır. Hedefi ölçülebilir yazmak, playtest sorularını da kendiliğinden üretir.

### Oyuncu odaklı hedefler

| # | Hedef | Kitaptaki kavram | Playtest'te başarı ölçütü |
| --- | --- | --- | --- |
| P1 | Her gece en az bir anlamlı karar olmalı: belirgin bir artısı ve eksisi olan, "doğru cevabı" tek olmayan seçim. | Interesting decisions | Oyuncuların %70'i bir olay kartında karar verirken en az 5 sn düşünür veya sesli tartışır; 4 oyuncudan en az 2'si aynı olayda farklı seçim yapar. |
| P2 | Oyuncu kumarın riskini ve evin avantajını kendi deneyimiyle, evin tarafından anlamalı: ev avantajını değiştirip müşterilerin kazanıp kaybetmesini ve gece raporunu izleyerek. | Experiential understanding | Test sonrası "Mekan neden uzun vadede kazanıyor?" sorusunu oyuncuların çoğu kendi cümleleriyle açıklayabilir. |
| P3 | Zorluk, oyuncunun ustalığıyla birlikte artmalı; ne erken sıkılmalı ne de bunalmalı. | Flow | İlk mekan gecesi 1. gecedir ve ilk geceler küçük kârla kapanır (D-03); hiçbir testçi 5. geceden önce iflas etmez; gece fazında "sıkıldım" işareti gece başına 1/5'in altında kalır. |
| P4 | Oyuncu mekanının kendi kararlarının ürünü olduğunu hissetmeli. | Empowerment (performative) | İki farklı testçinin 10. gecedeki mekanı (masa dizilimi, personel, ısı seviyesi) belirgin biçimde farklıdır. |
| P5 | Gerilim, açık kurallar ve rakiplerle (polis, çete, rakip mekan) yapılandırılmış olmalı. | Structured conflict | Oyuncu kaybettiğinde nedenini doğru söyleyebilir ("ısıyı 100'e çıkardım"). |
| P6 | Oyuncu her oturumda bir sonraki büyük adımı (oda, unvan, mekan seviyesi) merak etmeli. | Attention and involvement | Testçilerin çoğu oturum sonunda bir sonraki hedefini kendiliğinden söyler ("Kulübe geçmek için 2.000 lazım"); olay sahneleri 20 sn'yi geçmez. |

### Tasarımcı odaklı hedefler (ekip için)

- Daha iyi tasarımcı olmak: Birbirine bağlı bir ekonomiyi kurmayı ve elektronik tabloyla dengelemeyi öğrenmek (Ch. 11 hazırlığı).
- Kişisel ifade / mesaj: Kumarın cazibesini ve bedelini ahlak dersi vermeden, mekaniklerle anlatmak.
- Teslim edilebilirlik: Unity'de sıfırdan, ekibin kendi mimarisiyle teslim edilebilir bir oyun çıkarmak.

## Çekirdek döngüler

> **Ekip kararı (22 Aralık 2026):** Hile anahtarı, izinler, personeli sürükleme ve gece canlı yerleştirme **Rafta**. Olaya tıklanınca en yakındaki uygun personel kendisi gider. Eşya yalnız gündüz konur.

Oyun iç içe iki döngüden oluşur: 2–3 dakikalık gece ve 60 gecelik ilerleme (D-01). Gece döngüsü meta döngüyü besler: her gecenin kârı, itibarı ve ısısı bir sonraki büyüme adımını belirler. (v0.3'teki üçüncü katman, oyuncunun oynadığı Hi-Lo mikro döngüsü, D-29 ile kaldırıldı; Hi-Lo artık müşterilerin oynadığı bir masadır.)

[Görsel: Her gece aynı dört adım; para mekanı büyütür, mekan yeni kararlar açar — çekirdek döngüler diyagramı. Diyagram D-29'a göre yeniden çizilecek.]

Diyagram metni (D-29 sonrası):

- **Meta döngü · sıfırdan büyüme (60 gece):** Nakit biriktir → Mekanı yükselt (eşya, oda, tadilat, personel) → Yeni içerik açılır → Kilometre taşı → Gerektiğinde daha büyük mekana taşın (Kilometre taşından Nakit biriktir'e geri dönüş oku; diyagramdan aşağı "her gece" etiketiyle gece döngüsüne iniş)
- **Gece döngüsü · 2–3 dakika:**
  - 1 · Plan — Masa, ev avantajı (kural/RTP), hile anahtarı, personel, izinler (ilk gecede yönlendirmeli: masa → krupiye → "Geceyi Aç", D-30 D)
  - 2 · Gece açılır — Müşteriler gelir, masalar işler; oyuncu canlı yönetir: anlık olaylara tıklar, personeli sürükleyerek yönlendirir, gerekirse eşya yerleştirir/yükseltir
  - 3 · Olay kartı — 2–3 seçenekli zor karar
  - 4 · Gece raporu — Kaynaklar ve borç sayacı güncellenir; Kara Necmi geceyi yorumlar
  - (1 → 2 → 3 → 4 → 1 döngüsü)
  - Ev avantajı müşterilerin oynadığı masalarda doğar: her elin sonucu rastgeledir ama kural seçimi ve RTP uzun vadede evi kazandırır; oyuncu bunu gece raporunda görür.

*çekirdek döngüler · meta ve gece*

Gece döngüsü oyunun kalbidir ve Unity'de dört fazlı bir durum makinesi olarak kurulur. Gecenin açık olduğu 2. faz 60–90 saniyelik gerçek zamanlı bir akıştır (duraklat / 1x / 2x / 3x). Bu faz oyuncunun aktif olduğu yerdir (D-29, karar 1):

- **Anlık olaylara müdahale:** sorunlu müşteri (sarhoş, kavga, hileci), arızalı makine, polis yaklaşıyor (sivil polis) gibi olaylar ikonla çıkar; oyuncu tıklayarak çözer. Çözülmeyen olay tırmanır (K41).
- **Personeli yönlendirme:** fedaiyi kavgaya, garsonu kuyruğa, teknisyeni arızaya, temizlikçiyi kirliliğe sürükle-bırak ile gönderir.
- **Canlı yerleştirme ve yükseltme:** gece akarken eşya yerleştirebilir, taşıyabilir, kalitesini yükseltebilir, masa kuralını veya RTP'yi değiştirebilir; bedel ve giderler Plan fazıyla aynıdır.

Mekan büyüdükçe hazırlık (teknisyen, fedai, jeneratör, müdür) bu müdahalelerin bir kısmını otomatikleştirir; oyuncu tek tek tıklamaktan personel ve yerleşim kararlarına geçer (bkz. Olay sistemi). Bu, ustalıkla artan zorluğun (Ch. 8, Flow) tycoon içindeki karşılığıdır.

## Oyun yapısı ve ilerleme

Oyunun omurgası **sıfırdan büyümedir**: kahvehanenin harap arka odasından şehrin en büyük yeraltı kumarhanesine. Oyun 60 gece sürer (yaklaşık 90 dakika); yönü kilometre taşları, unvanlar ve şehir sıralaması verir. Mekan hiçbir zaman yasal olmaz: polisten korunmanın yolu paravan işletme, güvenlik yatırımları ve daha iyi bir mekana taşınmaktır.

### Akış: başlangıç → şehir haritası → mekanlar

> **Ekip kararı (22 Aralık 2026):** Karakter yaratma **Rafta**, oyuncu görünmez. Oyun $3.000 ile doğrudan haritadan başlar.

1. **Başlangıç:** Oyuncu karakterini yaratır (D-11) ve **$3.000** başlangıç sermayesi alır (D-29 ek kararı ile onaylandı; playtest ince ayarı için deneme aralığı $2.500–3.500). Sokak perdesi yoktur (D-29).
2. **Şehir haritası (baştan açık):** Haritada üç mahalle, her mahallede bir satılık mekan (D-13) ve rakip mekanlar görünür. Oyuncu 1. basamak mekanı (Liman, $1.500) buradan seçip satın alır; unvan "Arka Oda Sahibi" ve açılış gecesi sahnesi bu anda verilir. Aynı anda **ilk-giriş ara sahnesi** oynar (D-30 A: işçiler odayı temizler ve toparlar, toz, öncesi-sonrası) ve oyun temiz bir odayla başlar; ilk mekanla birlikte **ücretsiz bir çırak krupiye** gelir (D-30 B). 1. gece, ilk mekan gecesidir ve **yönlendirmelidir** (D-30 D: masa → krupiye → "Geceyi Aç").
3. **Mekan:** Oyuncu seçtiği mekanı tadilat eder (duvar, zemin, boya, tesisat), oda oda genişletir; temizlik oyuncunun işi değildir (ilk-giriş ara sahnesi yapar). Mekanın sınırına ulaşınca haritaya dönüp daha güvenli ve daha büyük bir mekana taşınabilir. Yani büyüme iki katmanlıdır: mekan içinde genişleme ve mekan değiştirme.

### Mekan basamakları

> **Ekip kararı (22 Aralık 2026):** Sıradaki mekân için üç şart birden gerekir: o mekânın hedefleri, yeterli itibar ve para. Yeni mekân boş başlar; para ve itibar gelir, itibar biraz düşer. Eşya taşıma **Rafta**. Eski mekân müdürle çalışıp gelir getirir; müdür 2. basamakta açılır.

Rakamlar ilk tahmindir, paper playtest'te ayarlanacak.

| Basamak | Örnek mekan ve paravanı | Mahalle | Satın alma / taşınma bedeli ($) | Güvenlik | Oda sınırı | Açılanlar |
| --- | --- | --- | --- | --- | --- | --- |
| 1 | Kahvehanenin arka odası (paravan: kahvehane) | Liman | 1.500 (başlangıç sermayesinden ödenir) | Düşük: ince duvar, tek kapı | 3 oda | **Yalnız 2 oyun (D-30 C, Ek 4): Hi-Lo masası + barbut ($1.200; ikisi başlangıçta birlikte alınamaz, M05'te doğrulanır)**; tadilat yükseltmeleri. Slot ve çarkıfelek 2. basamakta. Bazı eşya ve oyunlar kilitli |
| 2 | Eski liman deposu (paravan: gece kulübü) | Çarşı | 6.000 | Orta: kapı görevlisi, gizli giriş yapılabilir | 6 oda | Slot, çarkıfelek (D-30 C), rulet, blackjack, crash makinesi, mines, VIP oda, bar |
| 3 | Otel bodrumu (paravan: otel) | Sahil | 15.000 | Yüksek: kalın duvar, birden çok çıkış | 9 oda | Poker, video poker, sahne, tüm temalar, balina müşteriler |

İlk-giriş ara sahnesi 1. basamak için tanımlıdır; 2. ve 3. basamak mekânlarda da **(kısa) oynar** (D-30 Ek 5). 1. basamakta yalnız 2 oyun açık olduğu için ilk büyüme adımı 2. basamağın oyunlarını beklemeden "ikinci oyun + yükseltme" kararlarıdır.

Taşınma kuralları (öneri): Eşyalar yeni mekana taşınır (nakliye bedeli eşya değerinin %10'u) ya da satılır. İtibar korunur; ısı yeni adres sayesinde yarıya iner. Personel gelir, ama moralleri bir gece düşer. Eski mekan satılabilir.

Mahalleler: Liman ucuzdur ama polis sık devriye atar (ısı hızlı artar) ve müşteri bütçesi düşüktür. Çarşı orta yoldur. Sahil pahalıdır ama turist ve balina getirir.

### Hedefler: kilometre taşları

> **Ekip kararı (22 Aralık 2026):** 1, 3, 6, 7, 9, 10 ve 11 kalıyor. 2, 4, 5 ve 8 **Rafta**. Ödüllerin son hali `KARARLAR.md` dosyasında.

Ekranın köşesinde aktif 2–3 hedef durur; tamamlanan hedef bir ödül verir ve yenisini açar. Hedefleri görmezden gelmenin cezası yoktur.

Oyunun açılışı (mekan seçimi) bir kilometre taşı değildir: eski #3 "İlk mekanını al" ödülü (unvan: Arka Oda Sahibi, açılış gecesi sahnesi) mekan seçildiğinde verilir. Eski #1 ve #2 (sokak) D-29 ile kaldırıldı; tablo yeniden numaralandı (eski → yeni eşleme D-29'da). D-30 ile yeni #1–#3'ün tanımları çöp temizliğine, ilk personel alımına ve slot makinesine bağlı olmaktan çıktı; kesin metin, eşik ve ödül M09'dadır.

| # | Kilometre taşı | Aşama | Ödül |
| --- | --- | --- | --- |
| 1 | İlk tadilatı yap (duvar onarımı, zemin döşeme ya da boya ve tabela) *(D-30: çöp temizliği kalktı; ızgara baştan açık; ödül yeniden belirlenecek, M09)* | 1 | Yeni ödül belirlenecek |
| 2 | İlk deneyimli krupiyeni işe al *(D-30 B: çırak ücretsiz gelir; kilometre taşı tanımı M09'da kesinleşir)* | 1 | Aday sayısı 3 → 4 |
| 3 | İkinci oyun masanı koy *(D-30 C: slot 2. basamağa taşındı; ikinci oyun seçilince metin kesinleşir, M09)* | 1 | Yeni ödül belirlenecek (D-05: teknisyen baştan açık) |
| 4 | Bir gecede $1.000 kâr et | 1 | +1 attribute puanı |
| 5 | İtibarı 50'ye çıkar | 1–2 | Turist kafileleri gelmeye başlar |
| 6 | Kulübe taşın | 2 | Unvan: Kulüp Patronu |
| 7 | 5 gece üst üste baskınsız işlet | 2 | Komiserle ilişki iyileşir |
| 8 | Bir dekor temasını tamamla | 2 | Temaya özel müşteri tipi gelir |
| 9 | İlk balinayı ağırla | 2–3 | VIP olayları açılır |
| 10 | Kumarhaneye taşın | 3 | Unvan: Kumarhane Baronu |
| 11 | Şehir sıralamasında 1 numara ol | 3 | Unvan: Liman'ın Kralı, kutlama sahnesi |

Unvanlar karakterin prestijine eklenir ve yeni kıyafetleri satın alınabilir hale getirir (bkz. Karakterler).

### Şehir sıralaması

> **Ekip kararı (22 Aralık 2026):** Rekabet 1. geceden sona kadar sürer ve küçük yan olaylarla desteklenir (`OLAYLAR.md`, 8. grup). Rakip büyüme modeli D-15 onaylandı: rakipler ve oyuncu aynı müşterileri paylaşır, oyuncu güçlenince rakipler küçülür.

Şehirde 3 rakip mekan vardır (örneğin Altın Saray, Kadife Kulüp, Liman Kahvesi). Rakipler oynanmaz, yalnızca sayıdır: her gece müşteri sayıları ve itibarları basit bir formülle büyür. Haritada görünürler ve haftalık bir tabloda sıralanırlar. Hamleleri "Rakip ve pazar" olaylarını tetikler.

### Oyun sonu

Oyun 60. gecede bir kariyer özeti gösterir: unvan, mekan değeri, sıralama, toplam kâr, müşteri güveni, en büyük an. Ardından oyuncu isterse sınırsız devam eder.

### Başarısızlık

> **Ekip kararı (22 Aralık 2026):** Baskın yalnız ısı 100 olunca gelmez. Her gece şansa bağlıdır, ısı bu şansı artırır. Şans tablosu `KARARLAR.md` dosyasında.

Nakit bittiğinde oyun bitmez; oyuncu borçlanma sistemine girer (bkz. Para, borç ve kredi). Oyun yalnızca iki durumda biter:

1. Haciz: Borç taksitleri üst üste 3 kez ödenmezse alacaklı en değerli eşyalara el koyar; mekanın tamamı alınırsa oyun biter.
2. Baskın: Isı 100'e ulaşır ve oyuncu baskını rüşvetle veya gizli girişten müşterileri kaçırarak atlatamazsa mekan mühürlenir ve oyun biter.

Her iki durumda da kariyer özeti erken gösterilir.

### Tempo planı

| Geceler | Aşama | Oyuncunun odaklandığı şey | Yeni açılan |
| --- | --- | --- | --- |
| 1–20 | Basamak 1 | Mekan seçimi, yönlendirmeli ilk gece (öğretici), tadilat, Hi-Lo + barbut, personel, gece krizlerine canlı müdahale | Şehir haritası, yerleştirme, anlık olaylar, personel yönlendirme, arıza, ısı, kredi |
| 21–40 | Basamak 2 | Genişleme, tema, kriz yönetimi | Rulet, crash, VIP, hileci, çete, rakipler |
| 41–60 | Basamak 3 | Sıralamada zirve, balinalar | Sahne, poker, video poker, VIP olayları |

Tablo ortalama bir oyuncuya göredir; oyuncu daha erken veya daha geç taşınabilir. D-29 ile sokak perdesi kalktığı için 1. basamak 1. geceden başlar; `BALANCE.md` Bölüm 13 tempo simülasyonu yeni başlangıç sermayesiyle yeniden koşulacaktır. Ritim kuralı: her 2–3 dakikada bir yeni bir şey görülmeli (kilometre taşı, eşya, olay türü veya unvan).

## Kumar içerikleri kataloğu

Oyundaki tüm kumar içerikleri mekana yerleştirilen ve **yalnız müşterilerin oynadığı** eşyalardır. Oyuncu hiçbir oyunu bizzat oynamaz; her oyunun ev avantajını, kuralını ve hile anahtarını ayarlar (D-29). Oyunların olasılık tabloları müşteri simülasyonunu besler (D-09).

> **D-29 ile kaldırıldı:** v0.3'teki "Sokak oyunları ve hile" bölümü (sokakta oyuncunun oynadığı 4 oyun, zamanlama/refleks hile mini oyunları, yakalanma ve dayak ara sahnesi, hile becerisi) geçersizdir. Mekandaki masa/makine hilesi (bkz. Mekan yönetimi ve ekonomi: Hile) ayrı bir mekan yönetimi kararıdır ve aynen geçerlidir.

### Mekan oyunları

> **Ekip kararı (22 Aralık 2026):** 9 oyunun hepsi yapılacak. Ev avantajı masada kural, makinede yüzde ile ayarlanır.

> **Güncelleme (27 Aralık 2026):** Kumarhaneye özel poker masası (#611) onuncu oyun oldu.

Aşağıdaki 10 oyunun hepsi mekana yerleştirilebilir ve hepsini müşteriler oynar. Ev avantajı masalarda kural seçimiyle, makinelerde RTP kaydırıcısıyla ayarlanır (RTP: oyuncuya geri dönen pay; ev avantajı = 100 − RTP).

| Oyun | Tür | Ev avantajı nasıl ayarlanır | Basamak | Not |
| --- | --- | --- | --- | --- |
| Hi-Lo masası | Kart masası | Kural: eşit kartta ev kazanır (%5) veya bahis iade (%0) | 1+ | Kahvehane müdavimlerinin tanıdık oyunu; açılış masası |
| Street craps masası (barbut) | Zar masası | Kural: 7'de ev kazanır (%16,7) veya 7'de yarısı iade (%8,3) | 1+ *(D-30 C, Ek 4: 1. basamağın ikinci oyunu, karar verildi)* | Kalabalık ve düşük bütçeli müşteri |
| Slot makinesi | Makine | RTP kaydırıcısı %85–%95 | 2+ *(D-30 C)* | Yalnız gelen müşteri |
| Çarkıfelek | Çark | Kural: dilim dağılımı (%10–%20) | 2+ *(D-30 C)* | Acemi ve turist |
| Rulet | Masa | Kural: Avrupa, tek sıfır (%2,7) veya Amerikan, çift sıfır (%5,26) | 2+ | Kumarhane hissinin simgesi |
| Blackjack | Kart masası | Kural: blackjack 3:2 öder (%0,5) veya 6:5 öder (%2) | 2+ | Turist, kumarbaz |
| Crash ("Roket" arcade makinesi) | Makine | RTP kaydırıcısı %92–%97 | 2+ | Aşağıdaki nota bakın |
| Mines (mayın tarlası) | Makine | RTP kaydırıcısı %92–%97 | 2+ | 5×5 ızgarada mayına basmadan kutu aç, her kutu çarpanı büyütür |
| Poker | Kart masası | Kural: masanın payı düşük (%3), orta (%5) veya yüksek (%8) | 3 | Kumarhaneye özel; kumarbaz çeker |
| Video poker (tek kişilik) | Makine | Ödeme tablosu seçimi: 9/6 (%0,5), 8/5 (%2,7), 6/5 (~%5) | 3 | Jacks or Better kuralları |

Crash'in 1980'lere uyarlanması: Crash günümüz online kumarına ait olduğu için oyunda bir arcade makinesi olarak görünür. Ahşap kasalı, tüplü ekranlı, üstünde neon "ROKET" yazısı olan bir makine düşünün. Ekranda piksel bir roket kalkar ve çarpan sayısı yükselir; müşteri roket patlamadan kolu çekerek parayı alır.

Bilinçli olarak dışarıda: Hayvan dövüşü ve benzeri içerikler; gerçek parayla oynanan hiçbir mekanik; oyuncunun bizzat kumar oynaması (D-29).

### Bir oyunun dengesi nasıl kurulur

Tüm oyunlarda aynı kural kullanılır: ödeme = (1 − ev avantajı) / kazanma olasılığı. Bu hesaplar müşteri simülasyonunun ve mekan gelirinin temelidir. Hi-Lo'da açık kart 7 ise yüksek ve alçak olasılığı eşittir (%47,1) ve çarpan %5 avantajla 2,00 olur. Açık kart 3 ise "yüksek" %78,4 ile 1,20, "alçak" %15,7 ile 6,05 öder. Rulette aynı kural 37 gözle, slot ve mines'ta sembol veya mayın olasılıklarıyla, crash'te patlama noktasının dağılımıyla uygulanır. Bu hesaplar Ch. 11'in elektronik tablo çalışmasına doğrudan girer.

## Mekan inşası, özelleştirme ve işletme

Oyuncunun en çok vakit geçireceği yer burası olmalı: mekanı istediği gibi düzenlemek, genişletmek, makine ve masa almak, personel tutmak. Her alımın bir satın alma bedeli ve bir gecelik gideri vardır; böylece büyümek her zaman bir risk olur.

### Yerleştirme: oda + ızgara

> **Ekip kararı (22 Aralık 2026):** Eşya yalnız gündüz konur. Görsel 3D olduğu için sprite ve ızgara parçası kuralları uygulanmaz, şimdiki yerleştirme sistemi kalır.

Mekan odalardan oluşur; oyuncu oda içindeki ızgaraya eşyaları serbestçe yerleştirir, döndürür ve taşır. Izgara kare boyutu sabittir (1 kare = 1 slot makinesi, 2×2 = rulet masası). Duvar ve zemin de aynı ızgaranın parçalarından kurulur; yerleştirilen şeyler beş sınıftır: zemin parçaları, duvar parçaları (sol/sağ yüz), zemin üstünde duran nesneler (ayak izi hücreleri), duvarda duran nesneler (duvar yüzü + slot) ve zemin üstünde duran karakterler (D-30 E; geometri sabitleri `docs/DECISIONS.md` D-30'dadır). Yeni oda açmak mekan içinde büyümedir; oda sayısının sınırı mekan basamağına bağlıdır (bkz. Oyun yapısı). Yol bulma gerekmez; müşteriler boş bir oyun noktasına doğru yürür.

### Mekanın ölçülebilir özellikleri

Yerleştirilen her eşya mekanın beş değerinden birini veya birkaçını değiştirir. Oyuncu mekanı bu değerleri dengelemek için düzenler.

| Değer | Ne yapar | Artıran örnekler |
| --- | --- | --- |
| Cazibe | Gelen müşteri sayısı ve kalitesi | Dekor, avize, sahne, neon tabela, yeni oyun türleri |
| Konfor | Müşteri memnuniyeti ve kalma süresi | Koltuk, klima, tuvalet, bar, garson, tadilat |
| Kapasite | Aynı anda oynayabilecek müşteri | Masa, makine, yeni oda |
| Güvenlik | Hileci, kavga ve soygunları azaltır | Fedai, kamera, kasa odası, kapı görevlisi |
| Gizlilik | Isı artışını yavaşlatır | Paravan işletmenin kalitesi, gizli giriş |

Cazibe ile gizlilik birbirine ters çalışır: parlak neon tabela müşteri çeker ama polisin de dikkatini çeker.

### Başlangıç tadilatı ve yükseltmeler (D-30 A)

Mekân eski ve yıpranmış devralınır, ama oyuncu ilk girişte çöple uğraşmaz: mekân satın alınınca **kısa bir ara sahne** oynar (işçiler odayı temizler ve toparlar, toz kalkar, öncesi-sonrası gösterilir) ve oyun temiz bir odayla başlar. Çöp yığını, yığın başına temizlik maliyeti ve "N piles to clean" hazırlık koşulu yoktur. Bu, ilk geceyi yönlendirmeli öğreticiye (masa → krupiye → "Geceyi Aç") hemen başlatır. Ara sahne 2. ve 3. basamak mekânlarda da (kısa) oynar (D-30 Ek 5).

Tadilatlar **yükseltme** olarak kalır; oyuncu paraya göre sırasını seçer. Başlangıç duvar/zemin yüzey durumu (hasarlı mı sade mi) ızgara görsel sisteminin spesifikasyonunda belirlenir (D-30 E).

| İş | Bedel ($) | Etkisi | Yapılmazsa |
| --- | --- | --- | --- |
| ~~Çöp yığınını temizle~~ *(D-30 ile kaldırıldı; ilk-giriş ara sahnesi yapar)* | — | — | — |
| Duvar onarımı | 300 | Konfor +5, ses yalıtımı (komşu şikayeti azalır) | Konfor tavanı düşük |
| Zemin döşeme | 400 | Cazibe +4 | Ucuz görünüm |
| Elektrik tesisatı | 600 | Makine sınırı kalkar, kesinti riski azalır | En fazla 2 makine; sık kesinti |
| Su tesisatı | 500 | Tuvalet kurulabilir, patlama riski azalır | Tuvalet yok, konfor tavanı düşük |
| Boya ve tabela | 200 | Cazibe +3; tema için gerekli | Tema setleri uygulanamaz |

### Odalar

| Oda | En erken basamak | Kurulum ($) | Gecelik kira artışı ($) | Açtığı şey |
| --- | --- | --- | --- | --- |
| Ana salon | 1 | Mekanla gelir | — | Masa ve makine yerleştirme |
| Paravan ön yüz (kahvehane, gece kulübü, otel) | 1 | Mekanla gelir; yükseltme 500–3.000 | 10–50 | Gizlilik; banka kredisi bu işletme üzerinden verilir |
| Tuvalet ve vestiyer | 1 | 600 | 15 | Konfor; yoksa memnuniyet tavanı düşük |
| Bar | 1 | 1.200 | 40 | İçki geliri, konfor, barmen |
| Slot salonu | 2 | 2.500 | 80 | Makineler için ayrı oda; gürültü ana salonu rahatsız etmez |
| Kasa odası / arka ofis | 2 | 2.000 | 30 | Güvenlik, muhasebeci; soygun riski düşer |
| Gizli giriş | 2 | 1.800 | 20 | Gizlilik; baskında müşterileri kaçırma seçeneği |
| VIP oda | 2 | 6.000 | 200 | Balina müşteriler, özel oyunlar |
| Sahne | 3 | 4.000 | 120 | Sanatçı, büyük cazibe artışı |

### Eşya kataloğu

> **Ekip kararı (22 Aralık 2026):** Üç kalite seviyesi **Rafta**. Her eşyanın tek kalitesi olur, tablodaki standart fiyat geçerlidir. Jeneratör de **Rafta**, çünkü elektrik kesintisi yok.

Her eşyanın üç kalite seviyesi vardır: ucuz, standart, lüks. Ucuz olan daha sık bozulur ve daha az cazibe verir; lüks olan pahalıdır ama dayanıklıdır. Tabloda standart fiyatlar var; ucuz yaklaşık %60'ı, lüks yaklaşık iki katıdır.

| Eşya | Kategori | Fiyat ($) | Gecelik gider ($) | Etki | Bozulur mu? |
| --- | --- | --- | --- | --- | --- |
| Hi-Lo masası | Oyun | 400 | Krupiye gerekir | Kapasite 4, cazibe +2 | Hayır |
| Street craps masası | Oyun | 1.200 *(BAL18-07; D-30 Ek 4)* | Krupiye gerekir | Kapasite 6, cazibe +2 | Hayır |
| Slot makinesi | Oyun | 800 | 15 | Kapasite 1, cazibe +2 | Evet |
| Çarkıfelek | Oyun | 1.000 | 5 | Kapasite 4, cazibe +3 | Evet |
| Rulet masası | Oyun | 3.000 | Krupiye gerekir | Kapasite 6, cazibe +6 | Çark ayarı kayar |
| Blackjack masası | Oyun | 1.500 | Krupiye gerekir | Kapasite 5, cazibe +4 | Hayır |
| Roket (crash) makinesi | Oyun | 1.200 | 20 | Kapasite 1, cazibe +4, genç müşteri çeker | Evet |
| Mines makinesi | Oyun | 1.000 | 15 | Kapasite 1, cazibe +3 | Evet |
| Poker masası | Oyun | 4.000 | Krupiye gerekir | Kapasite 12, cazibe +7, kumarbaz çeker | Hayır |
| Video poker makinesi | Oyun | 900 | 15 | Kapasite 1, cazibe +2, kumarbaz çeker | Evet |
| Bar tezgahı | Hizmet | 900 | 10 | İçki geliri, konfor +5 | Hayır |
| Klima | Konfor | 700 | 25 | Konfor +6 | Evet |
| Koltuk takımı | Konfor | 400 | 0 | Konfor +3, müşteri daha uzun kalır | Hayır |
| Avize | Dekor | 1.200 | 10 | Cazibe +5 | Hayır |
| Neon tabela | Dekor | 600 | 10 | Cazibe +6, gizlilik −4 | Evet |
| Bitki, tablo, halı | Dekor | 100–500 | 0 | Cazibe +1 ile +3 | Hayır |
| Güvenlik kamerası | Güvenlik | 900 | 10 | Güvenlik +5, hilecileri gösterir | Evet |
| Çelik kasa | Güvenlik | 1.500 | 0 | Soygun kaybı yarıya iner | Hayır |
| Jeneratör | Altyapı | 1.200 | 15 | Elektrik kesintisini etkisiz kılar | Evet |
| Müzik kutusu | Eğlence | 800 | 10 | Cazibe +3, konfor +2 | Evet |

### Dekor temaları

> **Ekip kararı (22 Aralık 2026):** Bu bölümün tamamı **Rafta**.

Aynı temadan en az 5 dekor eşyası bir odaya konursa set bonusu açılır: cazibe artışı ve temaya özel müşteri akışı. Tema uygulamak için odanın boya ve tabela tadilatının yapılmış olması gerekir.

| Tema | Getirdiği müşteri | En uygun basamak |
| --- | --- | --- |
| Kahvehane | Esnaf ve yaşlı müdavimler | 1 |
| Neon kulüp | Genç kalabalık, crash ve slot oyuncuları | 2 |
| Retro Las Vegas | Turistler | 2–3 |
| Saray lüksü | Balinalar | 3 |

### Personel

> **Ekip kararı (22 Aralık 2026):** 10 rolün hepsi var. 3 aday yetenek, maaş ve sadakatle gelir; sadakati düşük olan kasadan çalabilir. Gizli özellikler, moral, yorgunluk ve izin **Rafta**.

İlk mekânla birlikte oyuncuya **deneyimsiz, ucuz bir çırak krupiye** verilir (işe alım bedeli yok, Yetenek 1; kesin değerler `BALANCE.md`'de); böylece ilk gece açılması için personel kararı gerekmez ve "Assign a dealer first" kilitlenmesi oluşmaz (D-30 B, D). Daha iyi personel sonradan işe alınır.

Personel, her alımda çekilen 3 aday arasından seçilir. Her adayda iki görünür değer (Yetenek ve Sadakat, 1–5), bir maaş ve gizli bir özellik vardır. Maaş yeteneğe göre artar.

| Rol | Gereklilik | Etkisi | Gecelik maaş ($) |
| --- | --- | --- | --- |
| Krupiye | Her masaya 1 | Masa açılır; yetenek hatayı, sadakat hırsızlığı belirler. **İlk mekânla ücretsiz bir çırak krupiye gelir (D-30 B)** | 30–80 (çırak: aralığın altında, `BALANCE.md`'de) |
| Güvenlik / fedai | 15 müşteriye 1 önerilir | Kavga, hileci ve soygun olaylarını çözer | 40–90 |
| Garson | 10 müşteriye 1 | Konfor ve içki geliri | 20–45 |
| Barmen | Bar varsa 1 | İçki geliri × yetenek | 25–60 |
| Teknisyen | 6 makineye 1 önerilir | Arıza ihtimalini ve tamir süresini düşürür | 35–70 |
| Temizlikçi | Mekan büyüklüğüne göre | Kirlilik konforu düşürmesin | 15–30 |
| Kapı görevlisi | 2. basamaktan itibaren | Sivil polis ve hilecileri kapıda eler | 30–60 |
| Muhasebeci | Kasa odası varsa | Giderleri düşürür, rüşvetleri gizler | 60–120 |
| Müdür | 3. basamak | Plan fazını ve izin planlamasını otomatikleştirir, moral düşüşünü yavaşlatır | 100–200 |
| Sanatçı | Sahne varsa | Gece başına büyük cazibe artışı | 150–400 |

Gizli özellikler birkaç gece sonra ortaya çıkar: Dürüst, Eli uzun (kasadan çeker), Muhbir (polise bilgi verir), Kabadayı (kavgayı bitirir ama müşteri korkutur), Hevesli (hızlı gelişir), Tembel (çabuk yorulur).

Moral (0–100): Zamanında ödenen maaş, prim ve iyi giden geceler artırır; ödenmeyen maaş, kavga, taşınma ve fazla mesai düşürür. Moral 30'un altına inerse hırsızlık ve istifa ihtimali artar, hizmet kalitesi düşer.

Yorgunluk (0–100): Çalışılan her gece artar; 80'in üstünde krupiye hataları ve kaza ihtimali yükselir. Personel panelinde bir çalışanı o gece için "izinli" işaretlemek yorgunluğu sıfırlar. Her çalışan yaklaşık 4–5 gecede bir izin ister; izinsiz çalıştırılırsa morali düşer. Yönetim yükünü geç oyunda müdür hafifletir.

### Giderler ve arızalar

> **Ekip kararı (22 Aralık 2026):** Dayanıklılık sistemi tam uygulanır, tek kaliteyle.

Gecelik gider beş kalemin toplamıdır: kira (oda sayısına bağlı), maaşlar, elektrik (makine ve klima başına), bakım fonu ve anlaşmalar (rüşvet, harç). Gece raporu bu beş kalemi ayrı ayrı gösterir; oyuncu nereden kaybettiğini görmeli.

Bozulabilen her eşyanın 0–100 arası bir dayanıklılık değeri vardır ve her gece düşer (ucuz kalitede daha hızlı). Dayanıklılık 30'un altına inince arıza ihtimali başlar. Bozulan eşya çalışmaz; tamir bedeli fiyatının yaklaşık %20'sidir. Teknisyen veya "bakım fonu" ayarı bu ihtimali düşürür. Bu sistem, oyuncunun ucuz eşyayla hızlı büyümesine doğal bir fren koyar.

## Mekan yönetimi ve ekonomi

Ekonomi dört kaynak üzerine kuruludur ve her karar en az ikisini zıt yönde etkiler. Kaynak sayısını dörtte tutmak bilinçlidir: paper prototype'ta takip edilebilir, Unity'de tek bir UI çubuğuna sığar.

| Kaynak | Aralık | Ne işe yarar | Nasıl artar | Nasıl azalır |
| --- | --- | --- | --- | --- |
| Nakit ($) | Sınırsız | Yükseltme, maaş, rüşvet, borç | Masa ve makine geliri, bar, bazı olaylar | Giderler, maaş, olaylar |
| İtibar | 0–100 | Gelen müşteri sayısı ve kalitesi | Memnun müşteri, temiz geceler | Yakalanan hile, kavga, kötü hizmet |
| Isı (polis dikkati) | 0–100 | 100'de baskın | Büyüme, hile, kavga, yüksek kâr | Rüşvet, sakin geceler, bazı olay seçimleri |
| Memnuniyet | 0–100 (gece ortalaması) | Ertesi gecenin itibarını belirler | Bar, dekor, iyi krupiye, düşük ev avantajı | Yüksek ev avantajı, bekleme, kavga |
| Müşteri güveni | 0–100 | Gelen müşterinin kalitesi (balina mı, hileci mi) | Adil masalar, ödenen büyük kazançlar | Hile, ödenmeyen jackpot, bağımlıyı sömürmek |

### Gece simülasyonu: çekirdek formüller

Gelen müşteri sayısı, mekan seviyesinin taban değeri ile itibarın çarpımıdır ve masa kapasitesiyle (masa başına 4 kişi) sınırlıdır:

```
Müşteri = \min\left(Taban_{seviye} \cdot \left(0{,}5 + \frac{İtibar}{100}\right) \cdot (1 + Dekor),\; 4 \cdot MasaSayısı\right)
```

Bir masanın gecelik geliri, o masadaki müşterilerin toplam bahsi ile ev avantajının çarpımıdır; krupiyenin hatası ve hırsızlığı bundan düşülür:

```
Gelir_{masa} = \sum_{müşteri} (Bütçe \cdot Riskİştahı) \cdot EvAvantajı \cdot (1 - KrupiyeKaybı)
```

Müşteri memnuniyeti, ev avantajı müşterinin toleransını aştığında hızla düşer. Gecenin itibar değişimi, ortalama memnuniyetin 50'den sapmasının onda biridir (örneğin ortalama 70 → itibar +2).

### Isı kuralları (her gece sonu)

> **Ekip kararı (22 Aralık 2026):** "Hileli masa" satırı **Rafta**. Kalan kurallar geçerli. Isı 100 baskını kesin getirmez, yalnız şansını artırır.

Rakamlar başlangıç değerleridir; kesin ayar paper playtest'te yapılacak (K30).

| Kaynak | Isı etkisi |
| --- | --- |
| Mekan basamağı (taban) | Basamak 1: +2 · Basamak 2: +4 · Basamak 3: +6 |
| Mahalle | Liman ×1,5 · Çarşı ×1 · Sahil ×0,8 |
| Hileli masa | Masa başına +6 |
| Kavga veya polis vakası | +5 ile +15 arası (olaya göre) |
| Gecelik kâr | Her $1.000 kâr için +1 |
| Rüşvet | Her $200 için −5 (komiserle ilişki iyiyse −7) |
| Paravan ve gizlilik | Gizlilik değeri yüksekse gecelik artış %50'ye kadar azalır |
| Hilesiz ve kavgasız gece | −3 |
| Daha iyi mekana taşınma | Isı yarıya iner |

### Hile (rigging)

> **Ekip kararı (22 Aralık 2026):** Bu bölümün tamamı **Rafta**. Hileci müşteri ayrı konudur, o oyunda var.

Her masada ve makinede gizli bir "hile" anahtarı vardır: ev avantajına +%10 ekler ve müşteri bunu hemen fark etmez. Yakalanma riski ekranda düşük / orta / yüksek olarak görünür; arka planda gecelik yaklaşık %5 / %12 / %25 ihtimale karşılık gelir. Risk, güvenlik kamerası ve yeteneği yüksek krupiyeyle düşer (D-29 ile kaldırılan sokak hilesinden ve oyuncunun hile becerisinden bağımsızdır). Yakalanırsa müşteri güveni −20 ve bir "Masada kavga" olayı tetiklenir. Hile ayrıca her gece ısıyı artırır.

### Geri besleme döngüleri (Ch. 11)

Pozitif döngü (büyüme): itibar → daha çok müşteri → daha çok para → dekor ve masa → daha yüksek memnuniyet → daha yüksek itibar. Oyuncuya ilerleme hissi verir.

Negatif döngü 1 (ısı): büyüme ve kâr ısıyı artırır; ısıyı düşürmek para ister. Kartopu etkisini frenler.

Negatif döngü 2 (gider): her seviye kirayı ve maaşları artırır; büyük mekan kötü bir gecede daha çok kaybeder.

Yakalama mekanizması (catch-up): Nakit azaldığında oyun bitmez; borçlanma seçenekleri açılır (aşağıda). Oyuncuyu kurtarır ama gelecekteki kârı ipotek altına sokar.

### Para, borç ve kredi

> **Ekip kararı (22 Aralık 2026):** Banka, tefeci ve eşya satışı var. Maaş ödenmezse yalnız sadakat düşer, moral **Rafta**.

İflasın yerini borçlanma alır. Nakit sıkıştığında oyuncunun üç yolu vardır; her birinin bedeli farklıdır.

| Kaynak | Şart | Ne kadar | Bedeli | Ödenmezse |
| --- | --- | --- | --- | --- |
| Banka kredisi | Mekan sahibi olmak; banka paravan işletmeye kredi verir. Temiz kredi geçmişi | Mekan değerinin %50'si | %10 faiz, 7 gecelik eşit taksit | İlk kaçırılan taksitte uyarı, üçüncüde haciz: en değerli eşyalara el konur |
| Tefeci | Şart yok | Neredeyse sınırsız | %30 faiz, 5 gece | Adamları gelir: kavga, kırılan eşya, korkan müşteri; sonunda haciz |
| Eşya satışı | Herhangi bir eşya | Değerinin %50'si | Kapasite ve cazibe düşer | — |

Kredi notu: Zamanında ödenen her taksit banka limitini artırır, kaçırılan her taksit düşürür. Paravan işletmeyi yükseltmek de banka limitini artırır.

Nakit eksiye düşerse: Mekan açık kalır ama personel maaş alamaz: moral ve sadakat her gece düşer, istifa ve hırsızlık ihtimali artar. Ertesi sabah oyuncu yukarıdaki kaynaklardan birini seçmeye zorlanır.

### Örnek gece (1. basamak, 7. gece)

2 Hi-Lo masası, itibar 40, ev avantajı %5, dekor yok. Taban 8 müşteri × 0,9 = 7 müşteri gelir. Müşteri başına ortalama bahis $150 × risk 1,5 = $225; toplam $1.575 bahis × %5 = $79 gelir. Gider: kira $100 + iki krupiye $80 = gece kârı −$101. Bu sonuç bilinçli olarak zararlıdır ve playtest'in ilk sorusunu doğurur: ilk mekanda oyuncu ilk gecelerde zarar mı etmeli, yoksa küçük ama güvenli bir kâr mı görmeli? Bu rakamları bir elektronik tabloda tutup playtest'ten sonra ayarlayın.

## Karakterler ve attribute'lar

Karakter sistemi üç katmandan oluşur: oyuncu karakteri (kalıcı gelişim), personel (işe alınan ve kaybedilebilen) ve müşteri arşetipleri (simülasyonu çeşitlendirir). Tüm değerler 1–5 aralığındadır; küçük aralık paper prototype'ta zarla, Unity'de ScriptableObject ile kolay yönetilir.

### Oyuncu karakteri

> **Ekip kararı (22 Aralık 2026):** Bu bölümün tamamı **Rafta**: görünüm, kıyafet, prestij, attribute'lar ve perk'ler. Unvanlar kalıyor. Karizma isteyen pazarlıklar itibara bağlanır.

Herkes aynı koşullarda başlar; başlangıç geçmişi (origin) yoktur. Karakter sade başlar ve oyuncu büyüdükçe görünüşü de büyür.

Kimlik: İsim ve lakap (olay metinlerinde kullanılır: "Liman'da herkes seni Joker diye bilir"). Oyuncu mekanına da isim verir, tabelanın rengini ve sembolünü seçer.

Görünüm (3 katman): Saç, yüz ve kıyafet. Karakter varsayılan bir tişört ve pantolonla başlar.

Kıyafet ve aksesuar mağazası: Takım elbise, deri ceket, şapka, gözlük, yüzük, saat gibi parçalar parayla alınır. Bazı parçalar yalnızca belirli unvanlardan sonra satışa çıkar.

Prestij: Giyilen kıyafet ve aksesuarların değeri ile kazanılan unvanlar karakterin prestijini oluşturur. Prestij şunları etkiler:

- VIP ve balina müşterilerin gelme ihtimali,
- rüşvet, pazarlık ve çete olaylarında açılan ek seçenekler,
- işe alma aday kartlarının kalitesi.

Böylece kıyafete harcanan para kozmetik olmaktan çıkar; ama mekana yatırım yapmakla rekabet eden gerçek bir karar olur.

Attribute'lar (1–5): Karizma (memnuniyet, rüşvet ve pazarlık), Sokak Zekası (hileci ve polisi fark etme, masalardaki hilenin yakalanma riski), Soğukkanlılık (gözdağı seçenekleri, baskın yönetimi, gece krizlerinde ek seçenekler). Hepsi yalnız mekan yönetimini etkiler (D-29). Oyuncu başta 2 puan dağıtır, her taşınmada ve bazı kilometre taşlarında 1 puan daha kazanır.

Hile becerisi: D-29 ile kaldırıldı (oyuncu sokak hilesi yapmaz).

Yetenek kartları (perk, ikinci öncelik): Her taşınmada 3 karttan biri seçilir. 5 perk vardır; "Gözü kara" (bahis tavanı) D-30 ile kaldırıldı ve yerine yenisi konup konmayacağı açık sorudur. Örnekler: Pazarlıkçı (eşyalar %10 ucuz), Tamirci (arıza ihtimali %30 az), Polis dostu (rüşvetin etkisi +%25), Tatlı dil (sinirli müşteri olaylarında ek seçenek), Muhasebe kafası (gece raporunda gelecek gece tahmini).

### Isı ve müşteri güveni

Mekan hep yasadışı olduğu için "temiz mekan" diye bir şey yoktur; ama yasadışı bir mekan da "masaları dürüst, kazanana öderler" diye ün yapabilir. Bu yüzden iki ayrı değer vardır.

| Değer | Kimin gözünde | Neyi ölçer | Ne artırır | Ne düşürür | Ekranda |
| --- | --- | --- | --- | --- | --- |
| Isı | Polis | Yasadışılığın görünürlüğü | Büyüme, neon tabela, kavga, yüksek kâr, hile | Rüşvet, gizli giriş, paravan işletme, sakin geceler, taşınma | Sayısal gösterge |
| Müşteri güveni (0–100, başlangıç 50) | Kumarbazlar | Masaların adil olup olmadığı | Adil masalar, ödenen büyük kazançlar, bağımlı müşteriyi korumak | Hile, ödenmeyen jackpot, bağımlıyı sömürmek, şiddet | Düşük / orta / yüksek ikon |

Güven yüksekse büyük bahisçiler ve balinalar gelir. Güven düşükse hileciler ve düşük bütçeli bağımlılar gelir, yeraltı teklifleri (kara para, çalıntı makine) artar. İkisi de oynanabilir yollardır; kariyer özeti oyuncunun nasıl bir patron olduğunu yazar. Olay tablolarında "Vicdan" olarak geçen etkiler müşteri güvenine yazılır.

### Müşteri arşetipleri

> **Ekip kararı (22 Aralık 2026):** 6 tipin hepsi var. Hile olmadığı için sivil polis, kavga ya da sarhoş görürse ısıyı artırır.

| Arşetip | Bütçe ($) | Risk iştahı | Ev avantajı toleransı | Özel davranış | Seviye |
| --- | --- | --- | --- | --- | --- |
| Mahalle esnafı | 50–150 | 1,0 | %8'e kadar | Sadıktır; memnunsa ertesi gece arkadaş getirir | 1+ |
| Acemi / turist | 100–300 | 1,5 | %6'ya kadar | Çabuk kaybederse kötü söz yayar (itibar −1) | 1+ |
| Kumarbaz | 100–400 | 2,0 | %12'ye kadar | Kaybetse de gelir; Hasan Amca bu tiptendir | 1+ |
| Hileci | 200–400 | 1,0 | — | Yakalanmazsa masadan para çeker | 2+ |
| Sivil polis | 100–200 | 0,5 | — | Hileli masada oynarsa Isı +15 | 2+ |
| Balina | 2.000–6.000 | 1,5 | %5'e kadar | Memnunsa itibar +5; VIP olaylarını tetikleyebilir | 3 |

### Tekrar eden karakterler

Olay örgüsü yok ama dünyayı canlı tutan, olaylarda tekrar tekrar karşılaşılan bir avuç karakter var. Her birinin kendi 3D modelinden alınan bir portresi bulunur; Komiser Haydar ile olan ilişki değeri ise rüşvet ve baskınlarda takip edilir.

| Karakter | Rolü | Hangi olaylarda görünür |
| --- | --- | --- |
| Kara Necmi | Yaşlı kumarbaz, danışman | Öğretici (tutorial), gece raporu yorumları ve duyguları, ipuçları, "Kara Necmi'nin dersi" (D-29) |
| Komiser Haydar | Rüşvetçi polis | Rüşvet, baskın söylentisi, baskın |
| Tefeci Rıza | Borç kaynağı | Kredi teklifi, tahsilat, adamları kapıda |
| Hasan Amca | Bağımlı müdavim | "Yine geldi" olayı, masa replikleri |
| Rakip patronlar (3) | Şehir sıralamasındaki rakipler | Fiyat savaşı, söylenti, transfer |

## Olay sistemi

> **Ekip kararı (22 Aralık 2026):** Buradaki 47 olaydan 40'ı ve 3 ek rakip olayı yapılacak; son hali `OLAYLAR.md` dosyasında. Şu 7 olay **Rafta**: elektrik kesintisi, kaymış rulet çarkı kartı, hileci yakalandı, ucuz mobilya, işe girmek isteyen sivil polis, çalıntı slotlar, mezat. Komiserle aylık anlaşma da **Rafta**. Soygunda güvenlik yalnız engelleme şansını artırır.

Olay sistemi iki katmandan oluşur. Ayırma ölçütü basittir: olayın doğru bir cevabı varsa anlık olaydır; gerçek bir ikilem varsa karar olayıdır.

|  | Anlık olaylar | Karar olayları |
| --- | --- | --- |
| Ne zaman | Gece boyunca, mekan çalışırken rastgele | Gece arasında veya oyun durdurularak |
| Ekranda | Eşyanın, müşterinin veya odanın üstünde ikon (anahtar, yumruk, su damlası) | Ekranın ortasında kart, sahne metni ve 2–3 seçenek |
| Oyuncu ne yapar | İkona tıklar, tek aksiyon (tamir et, fedai gönder) | Seçeneklerden birini seçer |
| Müdahale edilmezse | Sonuç kendiliğinden gerçekleşir (makine kapalı kalır, kavga büyür) | Oyun karar verilmeden devam etmez |
| Neyi test eder | Dikkat, önceliklendirme, mekanın hazırlığı (teknisyen, fedai, jeneratör) | Değerler arası takas: para, itibar, ısı, vicdan |
| Örnek | Slot makinesi bozuldu | Krupiye kasadan çekiyor |

Rastgele ama koşula bağlı. Her iki katmanda da olaylar rastgele gerçekleşir ama olasılıkları oyuncunun kararlarına bağlıdır: dayanıklılığı düşük makine daha sık bozulur, sadakati düşük krupiye daha sık çalar, güvenliği zayıf mekanda kavga daha sık çıkar. Böylece rastgele olaylar bile oyuncunun kendi hazırlığının sonucu gibi hissedilir.

Hazırlık otomatikleştirir. Teknisyen varsa arızaları kendisi tamir eder, fedai varsa kavgalara kendisi müdahale eder, jeneratör varsa kesinti hissedilmez. Mekan büyüdükçe oyuncu tıklamaktan çıkıp personel ve eşya kararları vermeye geçer; bu hem doğal bir ilerleme hissi verir hem de büyük mekanda ikon yağmurunu önler.

Tırmanma. Bazı anlık olaylar ihmal edilirse karar olayına dönüşür. Örnek: kavga ikonuna 20 saniye içinde tıklanmazsa kavga büyür ve "Masada kavga" kartı açılır; artık polis çağırmak ya da hasarı ödemek gibi bedelli seçimler vardır.

Gece gerçek zamanlı akar. Gecenin açık olduğu faz 60–90 saniye sürer (duraklat / 1x / 2x / 3x); anlık olaylar bu sırada ikonla çıkar. Ekonomi formülleri aynıdır, yalnızca gecenin dilimlerine bölünür. Paper prototype'ta bu, geceyi 4 "saat"e bölüp her saatte bankacının anlık olay zarı atmasıyla taklit edilir.

Olay sıklığı: Her gece rastgele 0–2 karar olayı çıkar; anlık olayların sayısı mekanın büyüklüğüne ve hazırlığına bağlıdır. Aşağıdaki havuzun tamamı (yaklaşık 50 olay) ilk sürüme girer.

### Anlık olaylar (mekan içinde, ikonla)

| Olay | Ne zaman olur | Ekranda | Oyuncunun aksiyonu | Müdahale edilmezse |
| --- | --- | --- | --- | --- |
| Makine arızası | Dayanıklılık 30'un altındayken artan ihtimalle | Makinede kırmızı anahtar ikonu, makine durur | Tıkla, tamir et (fiyatın ~%20'si); teknisyen varsa otomatik | Makine gece boyu kapalı, cazibe düşer |
| Rulet çarkı kaydı | Rulet dayanıklılığı düşükken | Masada sarı uyarı ikonu | Kalibre et | Birkaç gece sonra karar olayı açılır (aşağıda) |
| Elektrik kesintisi | Düşük ihtimal, fırtınalı gecelerde yüksek | Ekran kararır, makineler durur | Jeneratör varsa otomatik; yoksa "mum yak" veya "erken kapat" | Makineler gelir üretmez, konfor düşer |
| Tesisat patlaması | Düşük ihtimal, ucuz binada yüksek | Odada su damlası ikonu | Acil tamirci çağır | Oda gecenin geri kalanında kapalı |
| Kirlilik | Müşteri yoğunluğu yüksek, temizlikçi yoksa | Yerde çöp ikonu | Temizlikçiyi yönlendir | Konfor düşer |
| Kapıda kuyruk | Kapasite dolu | Kapıda kalabalık balonu | Bara yönlendir veya boş masa aç | Müşteri gider, itibar düşer |
| Sarhoş müşteri | Bar varsa, içki satışı yüksekse | Müşteride şişe ikonu | Garson veya fedai gönder | Bir süre sonra kavga başlar |
| Kavga başlıyor | Sarhoş, çok kaybeden kumarbaz, yakalanan hileci | Yumruk ikonu | Fedai gönder; fedai yoksa kendin ayır | Büyür, "Masada kavga" karar olayı açılır |
| Hileci şüphesi | Kamera veya güvenlik varsa işaretlenir | Müşteride göz ikonu | Yakala | Masadan para çeker; yakalanırsa "Hileci yakalandı" karar olayı |
| Sivil polis fark edildi | Kapı görevlisi veya Sokak Zekası ≥ 3 ise | Müşteride rozet ikonu | Hileli masaları tek tıkla "dürüst" moda al | Hileli masada oynarsa Isı +15 |
| VIP geldi | İtibar yüksekse | Kapıda yıldız ikonu | Karşıla ve VIP odaya yönlendir | Sıradan müşteri gibi oynar, bonus kaçar |
| Jackpot | Slot rastgele sayı üreteci | Makinede ışık ve ses | Otomatik ödenir | — (kasada para yetmezse karar olayı açılır) |
| Soygun girişimi | Güvenlik düşük ve kasada çok nakit varken | Alarm, kasa odasında ikon | Güvenlik varsa otomatik engellenir; yoksa "polisi ara" (Isı +) | Nakdin %30'u gider |

### Karar olayları (kartla)

Kart açıldığında oyun durur. Bir kısmı gece arasında (sabah raporundan önce), bir kısmı anlık bir olay tırmandığında gece ortasında açılır.

#### Personel olayları

| Olay | Seviye | Seçenekler |
| --- | --- | --- |
| Krupiye kasadan çekiyor | 1+ | Kov · maaşını artır, sadakat +2 · görmezden gel · kamera varsa delille polise ver |
| Krupiye müşteriyle ortaklık kurmuş (masada hile) | 2+ | Kov ve müşteriyi yasakla · ikisini de "kendi adamın" yap (Vicdan −) |
| Personel zam istiyor | 1+ | Kabul et · reddet (sadakat −2) · prim ver (tek seferlik) |
| Fedai müşteriyi fazla hırpaladı | 2+ | Özür ve tazminat · arkasında dur (itibar −, korku +) · kov |
| Teknisyen yedek parça için avans istiyor | 2+ | Ver: bu hafta arızalar yarıya iner · reddet |
| Rakip mekan en iyi krupiyeni transfer etmek istiyor | 2+ | Karşı teklif · bırak gitsin · tehdit et (Vicdan −, Isı +) |

#### Müşteri olayları

| Olay | Seviye | Seçenekler |
| --- | --- | --- |
| Masada kavga (anlık olaydan tırmandı) | 1+ | Polisi ara (Isı +) · hasarı öde, tarafları barıştır · iki tarafı da yasakla (itibar −) |
| Hileci yakalandı | 1+ | Parayı al, kapı dışarı · polise teslim · kendi adamın yap |
| Jackpot büyük, kasada para yetmiyor | 1+ | Borçlan ve öde (cazibe +) · "makine bozuktu" de (itibar −−, Vicdan −) · taksitle öde |
| Hasan Amca yine geldi (bağımlı müdavim) | 1+ | Oynat (+$, güven −) · geri çevir · ona iş ver |
| Ünlü biri mekana geldi | 2+ | VIP ağırla (gider, cazibe ++) · fotoğrafını gazeteye sızdır (cazibe +, Isı +) · normal davran |
| Müşteri borç senedi ile oynamak istiyor | 2+ | Kabul (ileride tahsilat olayı) · reddet |
| Turist kafilesi | 2+ | Grup indirimi · ev avantajını yükselt (kısa vadeli kazanç, itibar −) |

#### Mekan karar olayları

| Olay | Seviye | Seçenekler |
| --- | --- | --- |
| Rulet çarkı kaymış, bir sayı fazla geliyor (kalibre edilmeyen çarktan) | 2+ | Kalibre ettir · gizlice bırak (avantaj +, yakalanma riski, Vicdan −) |
| Komşular gürültüden şikayetçi | 1+ | Ses yalıtımı al · komşulara hediye · görmezden gel (Isı +) |
| Ucuz mobilya satıcısı | 1+ | Ucuz kalitede eşyalar %50 indirimle · reddet |
| Bina sahibi kirayı artırmak istiyor | 2+ | Kabul · pazarlık (Karizma) · binayı satın almayı teklif et |

#### Polis ve yasa olayları

| Olay | Seviye | Seçenekler |
| --- | --- | --- |
| Rüşvetçi komiser | 1+ | Aylık anlaşma · tek seferlik · reddet (Isı +, Vicdan +) |
| Baskın söylentisi | 2+ | Bu gece hilesiz çalış · komisere öde · riske at |
| Baskın! | Isı 100 | Rüşvet (nakdin yarısı) · gizli girişten müşterileri kaçır (gizli giriş gerekir) · avukat tut (pahalı, kesin) |
| Vergi müfettişi (paravan işletmeye) | 2+ | Defterleri düzelt (muhasebeci gerekir) · rüşvet · ceza öde |
| Sivil polis işe girmek istiyor | 2+ | İşe al (fark edersen muhbir olarak kullan) · reddet |

#### Yeraltı ve çete olayları

| Olay | Seviye | Seçenekler |
| --- | --- | --- |
| Harç isteyen çete | 1+ | Öde · pazarlık (Karizma) · diren (fedai gerekir) |
| Kara para aklama teklifi | 2+ | Kabul: büyük gelir, Isı ++, Vicdan − · reddet |
| Çalıntı slot makineleri ucuza | 2+ | Al (yarı fiyat, polis olayı riski) · reddet |
| Tefecinin adamları kapıda (borç gecikmişse) | Borçlu | Öde · süre iste (faiz +) · fedaiyle karşıla (kavga) |

#### Rakip ve pazar olayları

| Olay | Seviye | Seçenekler |
| --- | --- | --- |
| Rakip mekan fiyat indirdi | 2+ | Sen de indir · reklam · sabotaj |
| Rakip sahte "hileli mekan" söylentisi yayıyor | 2+ | Gazeteye dürüst masa ilanı · karşı söylenti · görmezden gel |
| Mahallede futbol derbisi var | 1+ | Bu gece müşteri azalır (herkes maçı izliyor) · dev ekran kirala, müşteri normale döner |
| Yeni açılan otel turist getiriyor | 3 | Otelle anlaşma (komisyon) · ücretsiz servis aracı |

#### Fırsat ve şans olayları

| Olay | Seviye | Seçenekler |
| --- | --- | --- |
| Gazeteci soru soruyor | 2+ | Röportaj (cazibe +, Isı +) · sustur · kapı döşür |
| Mezat: eski kumarhanenin eşyaları satılıyor | 2+ | Lüks eşyalara teklif ver (açık artırma mini olayı) · geç |
| Kara Necmi'nin dersi | 1+ | Öde, attribute +1 · reddet |
| Bayram / yılbaşı gecesi | Her seviye | Müşteri iki katı; personel ek ücret ister |

### Özel yüksek bahisli oyunlar (D-29 ile kaldırıldı)

Oyuncunun bizzat katıldığı davetli oyunlar (balina düellosu dahil 6 oyun) D-29 ile kaldırıldı. Ödüllerinden para dışı olanlar (nadir eşya, "Saray" dekor seti, yatırımcı kredisi) ileride karar olaylarına veya kilometre taşlarına taşınabilir; bkz. `docs/BACKLOG.md`.

Olay kartı kalıbı: başlık, iki satırlık sahne metni, tetiklenme koşulu, seçenekler ve her seçeneğin kaynağa etkisi. Bu kalıp Unity'de bir ScriptableObject'e birebir dönüşür; tasarımcı kod yazmadan yeni olay ekleyebilir.

## Dünya, anlatım ve sorumluluk

> **Ekip kararı (22 Aralık 2026):** Olay kartı, gazete, telefon ve ara sahne var. Müşteri konuşma balonları **Rafta**. Oyun metinleri İngilizce.

Oyunda olay örgülü bir hikaye yoktur; Game Dev Tycoon'da olduğu gibi hikaye oyuncunun kendi büyüme serüvenidir. Dünya ise dört anlatım katmanıyla canlı tutulur. Hepsi olay sisteminin üstüne kurulur; ayrı bir hikaye sistemi yazılmaz.

| Katman | Ne zaman | Ekranda nasıl | Örnek |
| --- | --- | --- | --- |
| Müşteri replikleri | Sürekli, gece boyunca | Müşterinin üstünde 2–3 saniyelik konuşma balonu; tıklama gerekmez | Hasan Amca: "Bu sefer kesin dönecek…" |
| Karar olayları | Kart açıldığında | Sahne kararır; karakter portresi, kısa diyalog ve seçenekler | Komiser Haydar rüşvet teklifiyle gelir |
| Gece arası haberleri | Kilometre taşı veya büyük olaydan sonra | Tam ekran gazete manşeti veya telefon görüşmesi, tek görsel + bir paragraf | "Liman'da yeni kulüp gözlerden kaçmıyor" |
| Büyük anlar | Nadir, oyunun en önemli olaylarında | Kısa ara sahne: kamera izometrik sahnede yakınlaşır, siyah bantlar, 2–4 replik; veya 3–4 kareli çizgi roman sayfası | Polis baskını, açılış gecesi, ilk balina, haciz, "Liman'ın Kralı" kutlaması |

Büyük an listesi (öneri, en fazla 5–6 tane): Arka Oda'nın açılış gecesi, Kulüp açılışı, Kumarhane açılışı, ilk polis baskını, haciz, şehir sıralamasında 1 numara. Kamera yakınlaşmalı ara sahneler yeni çizim gerektirmez; sahnedeki karakterler ve portreler yeterlidir. Çizgi roman sayfaları ise ek sanat işidir ve zaman daralırsa ilk kesilecek şeydir.

### Ortam ve dönem

Oyun kurgusal bir liman şehrinde, 1980'lerin sonunda geçer: neon tabelalar, kasetler, jetonlu telefonlar, tüplü ekranlı arcade makineleri. Şehir gerçek bir yere ya da kuruma işaret etmez; para birimi $'dır. Günümüze ait kumar türleri (crash, mines, video poker) döneme uygun makine görünümleriyle oyuna girer.

### Tasarımcı sorumluluğu (kültürel katman, Ch. 6)

Kumar teması raporda açıkça ele alınmalıdır; bu hem dersin öğrenme çıktısı 3'e hizmet eder hem de projenizi savunulabilir kılar.

- Oyunda gerçek para, satın alım, loot box veya slot makinesi ödül döngüsü yoktur.
- Oyuncu her zaman "ev" tarafındadır ve hiçbir oyunu bizzat oynamaz (D-29); oyun kazanma stratejisi değil, evin neden kazandığını öğretir.
- Bağımlılık mizah konusu yapılmaz; Hasan Amca karakteri saygıyla yazılır.
- Açılış ekranında kısa bir not: "Bu oyun kurgudur ve gerçek kumarı teşvik etmez."

## Görsel stil, motor ve teknik temel

Motor: Unity, C#; oyun sıfırdan yazılır. Ders kitabındaki Part III tutorial'ları temel alınmaz; hocanın sözlü açıklaması bu yönde. Ekip tüm proje boyunca tek bir Unity LTS sürümünü sabitler ve yükseltmez.

### Görsel stil

> **Ekip kararı (22 Aralık 2026):** Oyun şimdiki **düz renkli 3D** tarzıyla devam ediyor. Aşağıdaki 2D sprite kuralı geçersiz; renk dili (sarı ampul, mor neon, altın ve kırmızı) geçerli.

Teknik: 2D izometrik sprite'lar, ortografik kamera. Gerçek 3D yoktur. **Görsel yön olarak 2D chibi sprite stili onaylanmıştır** (D-30 Ek 1; 3D, piksel ve gerçek 3D alternatifleri elendi: sorun stilde değil tutarlılıktadır). İstisna yoktur: mimari parçalar (duvar, zemin, kapı, pencere, köşe) için düşünülen Kenney Furniture Kit + Blender render yolu bırakıldı (D-30 Ek 10); bu parçalar saf 2D betikle üretilir.

Sanat yönü: Chibi karakterler (büyük yuvarlak kafa, küçük gövde, nokta gözler), düz renkler ve tek gölge tonu, sade ve okunaklı eşyalar. Oyun içi karakterler ekranın yaklaşık 1/20'si boyundadır; detay yerine okunabilirlik önceliklidir. Detaylı illüstrasyonlar yalnızca açılış ve yükleme ekranlarında kullanılır.

Sanat kaynağı: İnternetteki hazır asset'ler araştırılır ve yapay zekayla stile uygun hale getirilir; gerektiği yerde ekibin yapay zekayla ürettiği modeller kullanılır. D-30 ile iki daraltma vardır: (1) **duvar ve zeminde** yapay zekâ yalnız yüzey dokusu üretir, parçaya dönüştürmeyi bir script yapar; önce kendi basit kutu-geometri kitimizle (saf 2D betik, düz renkli katmanlı duvar; Kenney bırakıldı, D-30 Ek 10) sistem kurulur, sonra yüzey dokuları (Aşama 2) eklenir; (2) **arayüzde** görseller ve ikonlar önce ortak bir tasarım sistemine bağlanır, ikon kaynağı olarak lisanslı setler (game-icons, Iconify, Kenney) değerlendirilir. **Arayüz tonu (D-30 Ek 2): parlak, sade, okunaklı sosyal oyun stili** (CarTown / CityVille / Game Dev Tycoon referansları: iri, yuvarlak köşeli, renkli düğmeler; büyük ikonlar; üstte sayaçlar, altta kategori çubuğu; pencerelerde tek belirgin renkli ana buton); toplu üretimden önce tek bir örnek sayfa (düğme, panel çerçevesi, HUD çubuğu, ikon örnekleri) proje sahibince onaylanır. Oyun içi referans görseller hazırdır. Kullanılan her hazır asset'in lisansı ve yapay zeka kullanımı final raporunda belirtilir.

Odalar: Her oda düz bir arka plan üstünde kesit (cutaway) olarak çizilir; duvarlar ve zemin ortak geometrili ızgara parçalarıdır (tek parça boyutu, tek izometrik açı; kenarlar kesintisiz birleşir, ortak gölge/ışık), eşyalar ayrı sprite'lardır ve ızgaraya yerleşir; duvara asılan nesneler duvar yüzü + slot ile, karakterler ayak çapasıyla yerleşir. Zemin üstünde duran nesneler (ayak izi) ile duvarda duran nesneler (duvar yüzü + slot) ayrı sınıflardır ve baştan ayrı tasarlanır (D-30 E). Mekânda şimdilik dekor güvenlik figürü ve oyuncu avatarı yoktur (D-30 Ek 3; oyuncunun mekânda görünmesi BACKLOG'da ertelendi); plan fazında tek bir ambient misafir kalıp kalmayacağı açık sorudur (varsayılan: kalsın). Duvar/zemin stili (skin) oyuncu tarafından seçilebilir; kit aynı geometriyle çoklu yüzey stilini destekler (D-30 Ek 10 h). Derinlik hissi sıralama katmanları (sorting layers) ve hafif gölgelerle verilir.

Renk dili: Şehir haritası soğuk mavi ve gri; 1. basamak (kahvehane arkası) sarı ampul ışığı; 2. basamak (depo kulüp) mor neon; 3. basamak (otel bodrumu) altın ve kırmızı. Isı yükseldikçe ekran kenarlarına kırmızı-mavi polis ışığı yansır; bu, Ch. 12'deki dolaylı yönlendirmenin (görsel tasarım) bir örneğidir.

### Kod mimarisi (taslak)

Sahneler: MainMenu, CityMap (şehir haritası; oyunun başlangıcı), Venue (yönetim), CareerSummary. Street sahnesi D-29 ile kaldırıldı.

GameState: Gece, mekan basamağı, mahalle, kaynaklar, attribute'lar (hile becerisi yok), prestij, müşteri güveni, borçlar, bayraklar. Tek bir yerde tutulur, sahneler arasında taşınır.

Veri (ScriptableObject): GameType, Item (kalite seviyeleriyle), Room, Renovation, CustomerArchetype, StaffCandidate, EventCard, Milestone, Outfit, Venue (basamak ve mahalle bilgisiyle). Tasarımcı sayıları Inspector'dan değiştirir.

NightSimulator: MonoBehaviour olmayan saf bir C# sınıfı. Ekonomi formüllerini gecenin dilimlerinde çalıştırır; aynı formüller elektronik tabloda da tutulur ve sonuçlar uyuşmalıdır.

Mekan oyunları: Her oyunun saf olasılık/oran modeli (ev avantajı, RTP, kural varyantı) müşteri simülasyonuna hizmet eder; müşteriler bu modelleri bot politikasıyla oynar. Oyuncunun oynadığı mini oyun oturumu (IMiniGame ile oyuncu oynaması), sokak hilesi zamanlama/refleks bileşeni ve Ayarlar'daki Cheat/Reflex Assist D-29 ile kaldırıldı.

Yöneticiler: BuildManager (ızgara, tadilat, gece içi canlı yerleştirme/yükseltme), StaffManager (moral, yorgunluk, izin, gece içi sürükle-bırak yönlendirme), EventManager (anlık ve karar olayları, tıklanarak çözülen gece müdahaleleri), MilestoneManager, WardrobeManager (kıyafet ve prestij), RelocationManager (taşınma), UIManager.

Git: Unity için hazır .gitignore, büyük sanat dosyaları için Git LFS, sahne çakışmalarını önlemek için "bir sahne = bir sahip" kuralı.

## Kapsam ve takvim

> **Ekip kararı (22 Aralık 2026):** Yapım sırası artık `ISLER.md` dosyasında. Aşağıdaki dalga ve sprint planı eski plandır.

Kararlarla birlikte kapsam genişledi; bu yüzden kapsam "ne var, ne yok" yerine üretim sırası olarak tutulur. Dalga 1 tek başına oynanabilir, başı ve sonu olan bir oyundur; sonraki dalgalar onun üstüne eklenir. Zaman yetmezse kesilecek olan son dalgadır, çekirdek değil.

| Dalga | İçerik |
| --- | --- |
| 1. Çekirdek | Gerçek zamanlı gece döngüsü ve gece içi aktif yönetim (tıkla-çöz anlık olaylar, personeli sürükleyerek yönlendirme, canlı yerleştirme/yükseltme) · başlangıç sermayesi ve şehir haritasından 1. basamak mekan seçimi · 1. basamak mekan, oda + ızgara, ilk-giriş tadilat ara sahnesi ve tadilat yükseltmeleri, yönlendirmeli ilk gece, ücretsiz çırak krupiye · Hi-Lo masası · rulet, slot, blackjack (basamak kapısı: 1. basamakta yalnız Hi-Lo + barbut, D-30 C ve Ek 4) · ekonomi, ısı, baskın, haciz · banka, tefeci, eşya satışı · krupiye, güvenlik, garson, teknisyen · anlık olaylar · kilometre taşları ve kariyer özeti · karakter yaratma (3 katman) |
| 2. Genişleme | Taşınma, 2. ve 3. basamak · street craps, çarkıfelek, crash, mines, video poker · kalan 6 personel rolü, moral ve yorgunluk · karar olayları · kıyafet mağazası ve prestij · 4 tema · 3 rakip ve sıralama |
| 3. Cila | Konuşma balonları, gazete manşetleri, büyük an ara sahneleri · yetenek kartları (perk) · ses efektleri · kayıt/yükleme · olay havuzunun tamamı (~50) |
| Yok | Oyuncunun bizzat kumar oynaması: sokak perdesi, sokak oyunları, hile mini oyunları, masaya oturma, özel yüksek bahisli oyunlar (D-29) · Gerçek 3D · karakteri yürütme veya yol bulma · ruhsat ve yasallaşma · çok oyunculu · seslendirme · gerçek para veya satın alım · mobil sürüm |

Uyarı: Bu kapsam, final teslimine kalan 4 haftaya ve sınav dönemine göre iddialıdır. Her dalganın sonunda oynanabilir bir build alınmalı; böylece zaman biterse elde her zaman teslim edilebilir bir oyun olur.

### Sprint planı (14 Aralık → 10 Ocak)

1. Sprint 1, 14–20 Aralık: Gece döngüsü ve durum makinesi, ızgara yerleştirme, 1. basamak mekan ve tadilat, Hi-Lo masası, ekonomi ve NightSimulator.
2. Sprint 2, 21–27 Aralık: Rulet, slot, blackjack; personel ve anlık olaylar; borç sistemi; kilometre taşları ve kariyer özeti. Sonunda Dalga 1 tamam.
3. Sprint 3, 28 Aralık–3 Ocak: Taşınma, gece içi aktif yönetimin cilası (personel yönlendirme, canlı yükseltme), kalan mekan oyunları, karar olayları, kıyafet ve prestij. 30 Aralık sınıf içi demo için kararlı build.
4. Sprint 4, 4–10 Ocak: Dalga 3'ten yetişenler, demo ve akran yorumlarına göre revizyonlar, İngilizce final raporu; 10 Ocak 23:59 teslim.

Her sprint sonunda bir build alın ve en az bir kişiye oynatın. Bu, final raporunda istenen geliştirme günlüğü ve playtest'e dayalı revizyon kanıtlarını kendiliğinden üretir.

## Paper prototype kiti

> **D-29 ile geçersiz (tarihî kayıt):** Bu bölüm M2 paper prototipine aittir ve sokak perdesini, sokak hilesini ve oyuncunun Hi-Lo oynamasını içerir. D-29 sonrası dijital oyun için kaynak değildir; yalnız M2 teslim kanıtı olarak korunur. D-30 ile ayrıca çöp yığını/temizlik satırları ve 1. basamak oyun listesi güncel değildir.

M2 için iki ayrı paper prototype hazırlayın, çünkü farklı sorulara cevap verirler. Kitabın Ch. 9'daki ayırımı budur: paper prototype kuralları, ekonomiyi ve arayüz anlaşılabilirliğini test etmek için idealdir; zamanlama, refleks ve fizik için uygun değildir. Bizim oyunumuz zaten sıra tabanlı olduğu için kağıda çok iyi taşınır.

Prototip A, sistem prototipi: Masa oyunu olarak oynanan kısaltılmış oyun. Ekonominin temposunu, olay kararlarının ilginçliğini ve Hi-Lo'nun gerilimini test eder.

Prototip B, arayüz prototipi: Üç ekranın kağıt eskizi. Oyuncunun ekranda neyi anlayıp neyi anlamadığını test eder.

### Prototip A: malzeme listesi

| Bileşen | Adet | Nasıl yapılır |
| --- | --- | --- |
| Standart iskambil destesi | 2 | Hi-Lo, üç kâğıt, yüksek kart ve masa oyunları için |
| 6'lık zar | 4 | Street craps, yakalanma ve anlık olay zarları |
| Telefon kronometresi | 1 | Sokak hilesinin zamanlama testi (kural kâğıdına bakın) |
| Şehir haritası (A4) | 1 | 3 mahalle; her mahallede 1–2 mekan kartı ve bir rakip mekan |
| Mekan tahtası (A3 kareli kâğıt) | 2 | 1. basamak için 3 oda, 2. basamak için 6 oda çizili; kenarlarda Gece (1–12), İtibar, Isı ve Güven (0–100, 5'er adım) izleri |
| Çöp yığını jetonları | 8 | 1. basamak tahtasının bazı karelerini kapatır; temizlenince kaldırılır |
| Eşya kartları | ~25 | Izgaraya sığacak boyutta kesilmiş; üstünde fiyat, gider, etki ve kalite seviyesi |
| Tadilat kartları | 6 | Duvar, zemin, elektrik, su, boya-tabela, temizlik |
| Müşteri kartları | 24 | Arşetip, gecelik bahis ($), tolerans (%) |
| Personel aday kartları | 12 | Rol, yetenek, sadakat, maaş; gizli özellik arkada; moral ve yorgunluk için ataçla işaretlenen 3 kademe |
| Anlık olay tablosu | 1 | 2d6 sonuç tablosu (kural kâğıdında) |
| Karar olayı kartları | 15 | Olay havuzundan seçilmiş, 1. ve 2. basamak olayları |
| Kilometre taşı kartları | 14 | Ön yüzde hedef, arkada ödül |
| Oyun parası | 1 set | Monopoly parası veya kesilmiş kâğıt ($10, $50, $100, $500) |
| Oyuncu kartı | 1 | 3 attribute, hile becerisi, prestij |
| Bankacı tablosu | 1 laptop | Gece sonu hesabı, borç taksitleri, gizli zar sonuçları |

### Kısaltılmış paper sürüm parametreleri

Tam oyun 60 gece sürer; bir playtest oturumu ise 30–40 dakikayı geçmemeli. Paper sürüm bu yüzden 12 gecedir ve yalnızca 1. ve 2. basamak oynanır: ilk mekan $800, 2. basamağa taşınma $2.500. Oranlar tam oyunla aynı tutulur, böylece sonuçlar dijital sürüme çevrilebilir.

### Roller

- Oyuncu (testçi): Deniz'i oynar, tüm kararları verir.
- Bankacı / "insan bilgisayar" (ekipten 1 kişi): Kart çeker, krupiyeyi oynar, gece sonu hesabını yapar, Vicdan'ı gizlice tutar. Konuşmaz, yalnızca kuralları uygular. Dijital oyunun yapacağı her şeyi o yapar.
- Gözlemci (ekipten 1–2 kişi): Hiç müdahale etmez; gözlem formunu doldurur ve süre tutar.

### Prototip B: arayüz eskizleri

A4'e dört ekran çizin, düğmeler ve paneller için yapışkan not kullanın. Testçi parmağıyla "tıklar", ekipten biri ilgili kağıdı değiştirir.

1. Sokak hile ekranı: açık kart, yüksek ve alçak düğmeleri, çarpanlar, "Hile yap" düğmesi ve zamanlama çubuğu, yakalanma riski göstergesi.
2. Şehir haritası: üç mahalle, satılık mekanlar ve fiyatları, rakip mekanlar, "Taşın" düğmesi.
3. Mekan paneli: oda görünümü ve ızgara, üstte kaynak çubuğu, sağda eşya kataloğu, altta tadilat ve personel düğmeleri, sağ altta hız düğmeleri.
4. Gece raporu: gelir-gider dökümü, kaynak değişimleri, borç taksiti hatırlatması, personel moral ve yorgunluk uyarıları.

Test görevi örneği: "Bu geceki ısıyı düşürmek için ne yaparsın?" Testçinin ilk nereye baktığını ve kaç denemede bulduğunu not edin.

Fotoğraf ve video: Her iki prototipi de fotoğraflayın; bir oturumu (katılımcının izniyle) kaydedin. M2 teslimindeki "paper prototype" maddesi için fotoğraflar, final raporundaki "how the prototype evolved" bölümü için ise video çok değerlidir.

## Kural kâğıdı (paper sürüm, v0.2)

> **D-29 ile geçersiz (tarihî kayıt):** "Sokak gecesi" bölümü, hile becerisi ve $500 harita eşiği dahil bu kural kâğıdı M2 paper sürümüne aittir; dijital oyunun akışı için D-29 ve bu belgenin güncel bölümleri esastır.

Bu bölüm teslim edilecek kural kâğıdının kendisidir (v0.2, ekip kararlarına göre). Her playtest'ten sonra sürüm numarasını artırın ve değişiklikleri not edin.

Amaç: 12 gecenin sonunda mümkün olan en yüksek kariyer puanına ulaş: nakit + eşyaların değeri − borçlar. 2. basamağa taşınmak bonus 1.000 puan verir. Haciz veya atlatılamayan bir baskın oyunu bitirir.

### Kurulum

1. Oyuncu $100, İtibar 20, Isı 0, Güven 50 ile başlar.
2. Karizma, Sokak Zekası ve Soğukkanlılık 1'den başlar; oyuncu 2 puanı istediği gibi dağıtır. Hile becerisi 1'dir.
3. Bankacı müşteri, karar olayı ve personel destelerini ayrı ayrı karıştırır.
4. Kara Necmi'nin tanıtım kartı okunur ve ilk 3 kilometre taşı açılır.

### Sokak gecesi

1. En fazla 4 el oyna; her elde dört sokak oyunundan birini seç (Hi-Lo, street craps, üç kâğıt, yüksek kart). Bahis $10 ile $50 × Soğukkanlılık arasındadır.
2. Hile (isteğe bağlı): Elden önce "hile" de. Telefon kronometresini çalıştır ve tam 2,00 saniyede durdurmaya çalış. Hedefe ±0,20 sn (+ hile becerisi başına 0,05 sn) yakınlıktaysan hile başarılıdır ve el kazanılır.
3. Yakalanma: Hile yapılan her elden sonra 2d6 at. Sonuç eşik değerine eşit veya yüksekse yakalandın. Eşikler: Hi-Lo 10, street craps 11, üç kâğıt 8, yüksek kart 11. Kronometre testi başarısızsa eşik 3 düşer.
4. Yakalanırsan: Bankacı dayak sahnesini bir cümleyle anlatır. O gece sokakta kazandığın paranın tamamını ve ana paranın %5'ini kaybedersin; o oyun ertesi gece kapalıdır.
5. Bir sokak olayı kartı çek ve bir seçenek seç.
6. Nakdin $500'e ulaşınca şehir haritası açılır. $800 ile Liman'daki 1. basamak mekanı alabilirsin; ertesi gece mekan gecesi kuralları geçerlidir.

### Mekan gecesi

1. Plan: Çöp yığını temizle ($30) veya tadilat yap. Eşya kartlarını kareli tahtaya yerleştir. Her masanın kuralını ve her makinenin RTP'sini seç. İstersen eşya kartını "Hile" yüzüne çevir (+%10). Personel almak için 3 aday kartı çek, birini seç. Yorgun personele izin ver. Krupiyesi olmayan masa açılmaz.
2. Gece (4 saat): Müşteri sayısı = taban (1. basamak 4, 2. basamak 8) + İtibar / 20. Bankacı kartları 4 saate dağıtır; oyuncu her müşteriyi bir oyuna oturtur. Her saatin sonunda 2d6 anlık olay zarı atılır: 2–3 arıza, 4 sarhoş, 5 kavga, 11 VIP, 12 soygun girişimi; diğer sonuçlarda olay yok. Oyuncu olayı personelle veya parayla çözer; çözmezse sonuç gerçekleşir.
3. Gelir: Her müşteri için gelir = kartındaki gecelik bahis × oyunun ev avantajı. Krupiye kaybını düş: (5 − Yetenek) × %2.
4. Memnuniyet ve güven: Ev avantajı müşterinin toleransına eşit veya altındaysa müşteri memnun, üstündeyse küs sayılır. İtibar += (memnun − küs) × 2. Hileli her eşya için 2d6 at: düşük riskte 12, orta riskte 11–12, yüksek riskte 10–12 gelirse yakalandın: Güven −20 ve kavga olayı.
5. Giderler: Kira (1. basamak $100, 2. basamak $250) ve maaşlar ödenir. Nakit yetmezse maaşlar ödenmez ve her çalışanın morali bir kademe düşer.
6. Isı: "Isı kuralları" tablosu uygulanır. 100'e ulaşırsa baskın: nakdin yarısıyla rüşvet ver ya da gizli giriş varsa müşterileri kaçır; ikisi de mümkün değilse oyun biter.
7. Karar olayı: 1d6 at: 1–2 olay yok, 3–5 bir kart, 6 iki kart.
8. Gece sonu: Varsa borç taksitini öde (üç kez üst üste ödenmezse haciz). Çalışan her personelin yorgunluğu bir kademe artar; üçüncü kademede izin zorunludur. $2.500'ün varsa Çarşı'daki 2. basamak mekana taşınabilirsin (+1 attribute puanı). Tamamlanan kilometre taşı kartlarını çevir ve ödüllerini al.

Oyun sonu: 12. gecenin sonunda bankacı kariyer özetini okur: kariyer puanı, unvan, müşteri güveni.

Paper sürüm müşteri kartları (gecelik toplam bahis / tolerans): Esnaf $300 / %10 · Acemi $600 / %5 · Kumarbaz $900 / %15 · Hileci $600 / %10 · Sivil polis $300 / %10. Paper sürümde bahisler tam oyundan yüksektir, çünkü 60 gecelik ilerlemenin bir kısmı 12 geceye sığdırılmaktadır.

## Playtest planı ve şablonlar

> **D-29 notu:** T3 ve T8 (oyuncunun Hi-Lo oynaması, sokak hilesi) ile gözlem şablonundaki Hi-Lo örneği M2 paper sürümüne aittir ve dijital oyun için geçersizdir; yerine T10 kullanılır.

En az iki tur playtest yapın: ilk turdan sonra kural kâğıdını güncelleyip ikinci turda değişikliğin işe yarayıp yaramadığını görün. Bir döngüyü kapatmak, syllabus'taki "evidence-based design decisions" ifadesinin ta kendisidir.

### Testçi seçimi

Kitabın Ch. 10'daki testçi çemberlerini kullanın: ilk tur için ekip dışından ama tanıdık kişiler (başka gruptan sınıf arkadaşları), ikinci tur için oyunu hiç duymamış biri. Ekip üyeleri testçi sayılmaz; kuralları zaten bilirler. Hedef: 4–6 testçi, her biri 30–40 dakika.

### Oturum protokolü

1. Hazırlık (2 dk): "Test edilen sensin değil, oyun" de. Sesli düşünmesini iste. Kural kâğıdını ver, açıklama yapma.
2. Ön anket (1 dk): Yaş aralığı, haftalık oyun süresi, oynadığı yönetim/kart oyunları.
3. Oyun (25–30 dk): Gözlemci müdahale etmez. Testçi takılırsa "Sence ne olmalı?" diye sorulur, cevap verilmez. Bankacı kuralları kendinden yorumlamaz; kural kâğıdında olmayan bir durum çıkarsa not edilir.
4. Son görüşme (5–8 dk): Aşağıdaki sorular. Önce açık uçlu, sonra ölçekli sorular sorulur.
5. Ekip içi (5 dk): Gözlemler hemen tabloya işlenir; savunmaya geçmeden yalnızca ne görüldüğü yazılır.

### Test soruları (tasarım hedeflerine bağlı)

| # | Soru | Bağlı hedef | Nasıl ölçülür |
| --- | --- | --- | --- |
| T1 | Ekonominin temposu doğru mu? Arka Oda kaçıncı gece alınıyor, Kulüp'e geçiliyor mu? | P3 Flow | Bankacı kaydı: satın alma gecesi, gece sonu nakit |
| T2 | Olay kararları ilginç mi, yoksa "doğru cevabı" belli mi? | P1 | Karar süresi; seçenek dağılımı; "Bu karar zor muydu?" (1–5) |
| T3 | ~~Hi-Lo'da cash-out gerilimi hissediliyor mu?~~ (D-29 ile geçersiz) | P1, P2 | El başına devam/cash-out oranı; yüz ifadesi ve yorumlar |
| T4 | Oyuncu ev avantajını ve ısıyı anlıyor mu? | P2, P5 | Son görüşmede kendi cümlesiyle açıklama |
| T5 | Hile anahtarı kullanılıyor mu, ne zaman? | P1, Vicdan sistemi | Hileli masa sayısı / gece |
| T6 | Kilometre taşları bir sonraki hedefi net gösteriyor mu? | P6 | Testçi bir sonraki hedefini kendiliğinden söyledi mi |
| T7 | Arayüz eskizlerinde kaynak çubukları ve rapor anlaşılır mı? | Prototip B | Görev süresi ve deneme sayısı |
| T8 | ~~Sokak hilesi heyecanlı mı, yakalanma bedeli adil mi?~~ (D-29 ile geçersiz) | P1, P5 | Hile denenen el oranı; yakalandıktan sonra yeniden deneme; "Ceza adil miydi?" (1–5) |
| T9 | Taşınma kararı anlamlı mı, temizlik ve tadilat sıkıcı mı? | P3, P4 | Taşınma gecesi; taşınmadan önce kaç gece düşündü; tadilat sırasında sıkılma işareti |
| T10 | Gece fazında oyuncu meşgul mü? Anlık olaylara müdahale, personel yönlendirme ve canlı yerleştirme 60–90 sn'yi doldurabiliyor mu? (D-29) | P1, P3, P6 | Gece başına müdahale sayısı ve tepki süresi; tırmanan olay oranı; "sıkıldım"/"bunaldım" işaretleri |

### Son görüşme soruları

- Oyunu bir arkadaşına tek cümleyle nasıl anlatırsın?
- En zor karar hangisiydi, neden?
- Ne zaman sıkıldın veya kafan karıştı?
- Mekan neden uzun vadede kazanıyor?
- Bir şeyi değiştirebilseydin ne olurdu?
- 1–5: Eğlence, kararların anlamlılığı, kuralların anlaşılırlığı, tekrar oynama isteği.

### Gözlem kaydı şablonu

| Zaman | Gece | Ne oldu (davranış) | Testçi ne dedi (alıntı) | Yorumumuz |
| --- | --- | --- | --- | --- |
| 06:40 | 3 | Örnek: Hi-Lo'da 7'de iki kez "alçak" dedi, çarpanlara bakmadı | "Bu sayılar ne demek?" | Çarpan gösterimi anlaşılmıyor |

### Bulgu ve revizyon tablosu (önceliklendirme)

Öncelik = Etki (1–3) × Sıkılık (kaç testçide görüldü, 1–3). 6–9 = P1 (hemen düzelt), 3–4 = P2 (bir sonraki sürüm), 1–2 = P3 (not al).

| Bulgu | Kanıt | Etki | Sıklık | Öncelik | Planlanan değişiklik | Test edildi mi? |
| --- | --- | --- | --- | --- | --- | --- |
| Örnek: Arka Oda'nın ilk gecelerinde zarar ediliyor | 4 testçinin 3'ü 6. gecede eksiye düştü | 3 | 3 | P1 (9) | 1. basamak kirası $100 → $60 | v0.2'de |

Tablodaki örnek satırlar yalnızca biçim göstermek içindir; teslimde gerçek oturumlarınızın verisini yazın.

## Sektörde dokümanlar ve teslim paketi

Sektörde tek bir dev GDD yerine, projenin aşamasına göre büyüyen kısa belgeler kullanılır. M2, "konsept" aşamasına denk gelir; bu yüzden 40 sayfalık bir GDD yazmayın, 4–6 sayfalık net bir konsept belgesi ve tek sayfalık bir özet poster daha profesyonel görünür.

| Belge | Ne zaman | Uzunluk | İçerik |
| --- | --- | --- | --- |
| High concept / pitch | Fikir aşaması | 1 paragraf + 1 görsel | Tek cümle, tür, referanslar, ayırt edici özellik |
| One-page design | Konsept ve prototip | 1 sayfa, diyagram ağırlıklı | Çekirdek döngü, kaynaklar, ekran düzeni; ekip duvara asar |
| Game concept document | Konsept onayı (M2) | 4–6 sayfa | Hedef oyuncu, deneyim, sütunlar, döngü, kurallar, kapsam, riskler |
| GDD (canlı belge) | Üretim (M3 ve sonrası) | Bölüm bölüm büyür | Sistem detayları, sayılar, içerik listeleri; bu doküman onun çekirdeğidir |
| Teknik tasarım belgesi | Üretim | 2–4 sayfa | Mimari, veri yapıları, araçlar, git akışı |
| Denge tablosu | Prototipten itibaren | Elektronik tablo | Formüller, olasılıklar, simülasyon (Ch. 11) |

### M2 teslim paketi

Teslim belgeleri İngilizce hazırlanır (K5).

- [ ] 2.1 Game Concept & Design Goals Brief (PDF, 4–6 sayfa): High concept, hedef oyuncu, amaçlanan deneyim, sütunlar, çekirdek döngü diyagramı, hedefler ve kaybetme koşulları, MoSCoW kapsamı, oyuncu odaklı tasarım hedefleri tablosu, kültürel katman notu.
- [ ] 2.2a Paper Prototype (PDF + fotoğraflar): Prototip A ve B'nin fotoğrafları, bileşen listesi, kart örnekleri.
- [ ] 2.2b Rules Sheet (1–2 sayfa): Kural kâğıdının son sürümü ve sürüm geçmişi (v0.1 → v0.2).
- [ ] 2.3 Playtest Record & Revision Plan (PDF, 3–5 sayfa): Test soruları, katılımcı profilleri (isimsiz), gözlem kayıtları, puan ortalamaları, bulgu ve revizyon tablosu, ikinci turda neyin değiştiği.
- [ ] Ek: Denge tablosu (Hi-Lo çarpanları ve gece simülasyonu) ve git deposu bağlantısı.

## Karar kaydı

Ekip 14 Aralık'ta tüm kararları verdi; yalnızca K30 (ısı ve baskın ayarı) paper playtest'e ertelendi. Dokümanın v0.3 metni bu tabloya göre yazılmıştır. Bir karar değiştiğinde önce bu tabloyu, sonra ilgili bölümü güncelleyin.

| # | Alan | Karar | Seçenekler | Öneri | Verilen karar | Sorumlu | Durum |
| --- | --- | --- | --- | --- | --- | --- | --- |
| K1 | Kapsam | Must listesinin onayı (öncelikli) | v0.2 Must · v0.1 Must · ikisinin arası | Arası: v0.2'den ızgara ve karakter yaratma, v0.1'den tek oynanabilir oyun + rulet | İkisinin arası |  | Karar verildi |
| K2 | Kapsam | Teknik temel tutorial (öncelikli) | Prospector Solitaire · Dungeon Delver · ikisinin parçaları | Prospector | Tutorial baz alınmayacak; oyun Unity'de sıfırdan yazılacak |  | Karar verildi |
| K3 | Kapsam | Görsel yaklaşım | 2D izometrik sprite · low-poly 3D + ortografik kamera | 2D izometrik sprite | 2D izometrik sprite |  | Karar verildi |
| K4 | Kapsam | Sanat kaynağı | Ekip çizer · CC0 hazır paketler · karışık | Karışık: karakterler ekipten, eşyalar paketten | Hazır asset'ler araştırılıp yapay zekayla iyileştirilecek; gerektiğinde ekibin AI ile ürettiği modeller; oyun içi referans görseller hazır |  | Karar verildi; D-30: duvar/zeminde önce ücretsiz paket, sonra yapay zekâ dokusu; arayüzde ortak tasarım sistemi |
| K5 | Kapsam | Teslim belgelerinin dili | Türkçe · İngilizce | Hocaya sorulacak; muhtemelen İngilizce | İngilizce |  | Karar verildi |
| K6 | Ekip | Rol dağılımı | Tasarım/denge · Unity/C# · UI/sanat · olay yazımı/playtest | Her alana bir sorumlu, repo'da kişisel commit | Şimdilik tek kişilik planlanacak |  | Karar verildi |
| K7 | Oynanış | Oyun süresi ve sonu (öncelikli) | 60 gece + kariyer özeti + devam · unvanla tamamlanır + devam · tamamen sonsuz | 60 gece (~90 dk), kariyer özeti, sonra sınırsız devam | 60 gece + kariyer özeti + sınırsız devam |  | Karar verildi |
| K8 | İlerleme | Kilometre taşları ve ödülleri (öncelikli) | Tablodaki 12 taştan seçim · yeni taşlar ekleme | İlk sürümde 8–10 taş, 3–4 unvan | 14 taşın tamamı |  | Karar verildi |
| K9 | İlerleme | Şehir sıralaması ve rakip mekanlar | 3–4 sayısal rakip · rakip yok | 3 sayısal rakip, haftalık sıralama tablosu | 3 sayısal rakip |  | Karar verildi |
| K10 | Anlatım | Anlatım katmanları ve büyük an sayısı | Replik · portreli karar kartı · gazete · kamera ara sahnesi · çizgi roman | Replik + portre + gazete; 5–6 büyük an kamera ara sahnesiyle; çizgi roman Could | Dört katmanın hepsi: balonlar, portreli kartlar, gazete, büyük an ara sahneleri |  | Karar verildi |
| K11 | Dünya | Ortam ve dönem | Kurgusal liman 1980'ler · 1970'ler kozmopolit · günümüz Akdeniz | Kurgusal liman, 1980'ler | Kurgusal liman şehri, 1980'ler |  | Karar verildi |
| K12 | Dünya | Para birimi | ₺ · kurgusal birim · çip | Kurgusal birim veya çip | $ |  | Karar verildi |
| K13 | Oynanış | Başarısızlık durumu | Haciz + baskın · düşüş ve geri dönüş · klasik oyun sonu | Haciz + baskın | Haciz + baskın |  | Karar verildi |
| K14 | Kumar | Oynanabilir mini oyun paketi (öncelikli) | A minimum · B önerilen · C geniş | B; M3'e yalnızca Hi-Lo | Hi-Lo, rulet, slot, blackjack + street craps, crash, mines, çarkıfelek, tek kişilik video poker |  | Karar verildi; D-29: bu oyunları yalnız müşteriler oynar |
| K15 | Kumar | İşletilebilir içerik listesi | Katalogdaki 14 içerikten seçim | Hi-Lo, barbut, tavla salonu, slot, rulet, blackjack, çarkıfelek, TV bahis | K14'teki oyunların hepsi mekana konabilir; sokak oyunları ayrı (K16) |  | Karar verildi; D-30 C ve Ek 4: 1. basamakta yalnız Hi-Lo + barbut, slot ve çarkıfelek 2. basamakta |
| K16 | Kumar | Sokakta para kazanma yolu | Deste takibi · üç kağıt · ayak işleri | Deste takibi + ayak işleri | Sokak oyunları: Hi-Lo, street craps/barbut, üç kâğıt, yüksek kart/yazı-tura. Zamanlama ve refleks tabanlı hile becerileri; zorluğa göre yakalanma riski; yakalanınca dayak ara sahnesi, o oyunda kazanılan para + ana paranın küçük bir yüzdesi (ör. %5) kaybedilir |  | D-29 ile geçersiz |
| K17 | Kumar | Ev avantajı nasıl ayarlanır | Kaydırıcı (%) · oyun kuralı seçimi (örn. Avrupa/Amerikan rulet, 3:2/6:5) | Kural seçimi; daha gerçekçi ve öğretici | İkisi birden: masalarda kural seçimi, slotlarda RTP kaydırıcısı |  | Karar verildi |
| K18 | Kumar | Hile mekaniği | Var, yakalanma sayısal · var, düşük/orta/yüksek · yok | Var, düşük/orta/yüksek | Var, risk düşük/orta/yüksek görünür |  | Karar verildi |
| K19 | Mekan | Yerleştirme yaklaşımı (öncelikli) | A sabit slot · B serbest ızgara · C oda + ızgara | C | Oda + ızgara |  | Karar verildi |
| K20 | Mekan | Oda listesi | Tablodaki 9 odadan seçim | Ana salon, bar, tuvalet, slot salonu, kasa odası, VIP | 6'lı set + paravan kafe + gizli giriş + sahne |  | Karar verildi |
| K21 | Mekan | Eşya kalite seviyeleri | Ucuz/standart/lüks · tek kalite | Üç seviye (tek veri alanı) | Ucuz / standart / lüks |  | Karar verildi |
| K22 | Mekan | Tema setleri | 4 tema · 2 tema · yok | 2 tema ile başla | 4 tema |  | Karar verildi |
| K23 | Mekan | Arıza sistemi | Dayanıklılık · rastgele arıza · yok | Dayanıklılık | Dayanıklılık değeri |  | Karar verildi |
| K24 | Personel | Personel morali / yorgunluk | Var · yok | Yok (Could) | Moral + yorgunluk |  | Karar verildi |
| K25 | Personel | İşe alma yöntemi | 3 aday kartı · sabit liste · ilan + bekleme | 3 aday kartı | 3 aday kartı |  | Karar verildi |
| K26 | Personel | Rol listesi | Tablodaki 10 rolden seçim | Krupiye, güvenlik, garson, teknisyen (+ barmen Should) | 10 rolün hepsi |  | Karar verildi |
| K27 | Ekonomi | Kaynak ve mekan değerleri | 4 kaynak + 5 mekan değeri · sadeleştirilmiş (3 + 3) | Playtest ile karar | Hepsi kalsın |  | Karar verildi |
| K28 | Ekonomi | Borç kaynakları | Banka, esnaf kredisi, tefeci, rehinci, ortak, dost, eşya satışı | Banka + tefeci + eşya satışı (Must); rehinci + ortak (Should) | Banka + tefeci + eşya satışı |  | Karar verildi |
| K29 | Ekonomi | Nakit eksiye düşerse | Maaş ödenmez · otomatik tefeci · 3 gece uyarı | Maaş ödenmez | Maaşlar ödenmez |  | Karar verildi |
| K30 | Ekonomi | Isı ve baskın kalibrasyonu | Mevcut tablo · daha sert · daha yumuşak | Paper playtest ile | Paper playtest'te ayarlanacak |  | Ertelendi |
| K31 | Karakter | Görünüm özelleştirme derinliği | 3 katman · 6 katman · hazır avatar seçimi | 3 katman (saç, yüz, kıyafet) ile başla | 3 katman (saç, yüz, kıyafet); karakter varsayılan tişört ve pantolonla başlar, kıyafet ve aksesuarlar parayla alınır ve prestiji etkiler |  | Karar verildi |
| K32 | Karakter | Geçmiş (origin) sayısı | 0 · 2 · 4 | 2–4 | Geçmiş yok |  | Karar verildi |
| K33 | Karakter | Yetenek kartları (perk) | Var · yok | Var (Should) | Var, ikinci öncelik |  | Karar verildi; D-30: "Gözü kara" kaldırıldı, 5 perk |
| K34 | Karakter | Müşteri güveni ekranda görünür mü | Gizli · ün göstergesi · açık sayı | Gizli | Basit gösterge (düşük/orta/yüksek) |  | Karar verildi |
| K35 | Olaylar | Gece başına olay sayısı | 1 sabit · seviyeye göre 1–2 · rastgele 0–2 | Seviyeye göre | Rastgele 0–2 |  | Karar verildi |
| K36 | Olaylar | İlk sürümde olay sayısı (anlık + karar) | 20 · 30 · 40 | Anlık 8 + karar 15 (Must); anlık 12 + karar 25 (Should) | Havuzun tamamı (~50) |  | Karar verildi |
| K37 | Olaylar | Özel yüksek bahisli oyunlar | Tablodaki 6 oyundan seçim | Liman deposu + balina düellosu | 6 özel oyunun hepsi |  | D-29 ile geçersiz |
| K38 | Sorumluluk | Kumar temasının sınırları | Açılış notu, bağımlılık temsili, slot ödül efektlerinin dozu | Not var; slot efektleri sade; bağımlılık mizah konusu değil | Açılışta 'kurgudur' notu + gerçek para/satın alım yok |  | Karar verildi |
| K39 | Playtest | Paper prototipin test edeceği kararlar | Herhangi bir alt küme | K13, K19, K27, K29, K30 ve ekonomi temposu | Ekonomi temposu, yerleştirme ve tadilat, ısı ve baskın, sokak hilesi ve yakalanma |  | Karar verildi; sokak hilesi maddesi D-29 ile geçersiz |
| K40 | Oynanış | Gece nasıl işler (öncelikli) | Gerçek zamanlı akış (duraklat/1x/2x/3x) · tek seferde hesap + rapor | Gerçek zamanlı, 60–90 sn; anlık olaylar bunu gerektirir | Gerçek zamanlı, 60–90 sn |  | Karar verildi |
| K41 | Olaylar | Anlık olayların tırmanması | Tırmanma yok · sabit süre (örn. 20 sn) · olaya göre | Olaya göre; yalnızca kavga, sarhoş, hileci ve çark kayması tırmanır | Olaya göre |  | Karar verildi |
| K42 | Oynanış | Mekanın yasal durumu (öncelikli) | A hep yeraltı · B yeraltından yasala (paravan, ruhsat) · C yasal dünya | B; doküman şu an B'ye göre yazılı | A: Hep yeraltı |  | Karar verildi |
| K43 | Oynanış | Sokaktan mekana geçiş (öncelikli) | A aynı sokak, tek sahne · B şehir haritası · C ayrı sahneler + geçiş kartı | A; "SATILIK" tabelalı bina baştan görünür, satın alınca kamera içeri girer | B: Şehir haritası |  | D-29 ile değişti: sokak yok, oyun şehir haritasından başlar |
| K44 | Mekan | Seviye atlama: taşınma mı genişleme mi (öncelikli) | Yeni binaya taşınma · aynı binayı oda oda büyütme · ikisi birden | Aynı binayı büyütme; seviye = eşik (ör. Kulüp = 4 oda + rulet) | İkisi birden: ilk mekan düşük güvenlikli, geliştirme seçenekleri kısıtlı bir paravan mekan; oyuncu belirli ücret seviyelerinde daha güvenli ve daha çok geliştirme sunan mekanlara taşınabilir |  | Karar verildi |
| K45 | Kapsam | Sanat yönü | Chibi, sade, düz renkli oyun içi stil · detaylı illüstrasyon | Chibi stil; detaylı görsel yalnızca açılış ve yükleme ekranında | Chibi, sade, düz renkli |  | Karar verildi |
| K46 | Mekan | Harap mekan başlangıcı | Çöp yığınları temizlendikçe ızgara açılır · hazır boş oda | Temizleme; aynı zamanda öğretici adım | Çöp temizleme + tadilat (duvar, zemin, elektrik vb.) |  | Karar verildi; D-30 A ile değişti: çöp temizleme kalktı, ilk girişte otomatik tadilat ara sahnesi, tadilat yükseltmeleri kalır |

Karar kaydı, final raporundaki tasarım gerekçesi (design rationale) bölümü için hazır bir kanıttır: her kararın alternatifleri ve seçilen yol burada kayıtlıdır.


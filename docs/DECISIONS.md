# House Edge — Tasarım Kararları

> Bu dosya `MASTER.md`'deki çelişki/boşluklar için proje sahibinin verdiği kararları içerir; `MASTER.md` ile çelişirse bu dosya geçerlidir.

`MASTER.md` oyunun temel konsept belgesi olarak kalır. Bu dosyadaki kararlar, `MASTER.md` metnindeki birbirleriyle çelişen ifadeleri, tanımsız formül boşluklarını ve dalga kapsamındaki farkları giderir. Her kararın altında ilgili `MASTER.md` bölümü/sorunu, kararın kendisi ve hangi sistem veya ScriptableObject'i etkileyeceği (`Uygulama notu`) verilmiştir.

Sayısal denge değerlerinin tek kaynağı bu dosya değildir: kira, maaş, olasılık tabloları ve benzeri değerler `docs/BALANCE.md` dosyasında tutulacaktır. Tek istisna **D-15**'tir: rakip büyüme modeli öneri aşamasındadır ve **onay beklemektedir**.

| ID | Konu | Durum |
| --- | --- | --- |
| D-01 | Oyun süresi: 60 gece | Yürürlükte |
| D-02 | Ana kaynaklar: 5, hepsi HUD'da | Yürürlükte |
| D-03 | Erken oyunda küçük kâr | Yürürlükte |
| D-04 | Formül boşluklarının doldurulması | Yürürlükte |
| D-05 | Barmen Dalga 1'de, teknisyen baştan açık | Yürürlükte |
| D-06 | Olayların dalgalara dağılımı | Kısmen geçersiz (özel yüksek bahisli oyunlar D-29 ile kalktı) |
| D-07 | Para ölçeği: dijital tablo geçerli | Kısmen geçersiz ($500 harita eşiği D-29 ile kalktı) |
| D-08 | Kontroller: fare + klavye ile zamanlama | Kısmen geçersiz (mini oyun/hile klavye maddesi D-29 ile kalktı) |
| D-09 | Mini oyun olasılık tabloları ve Monte Carlo doğrulama | Yürürlükte |
| D-10 | Kayıt: gecelik otomatik tek slot, Dalga 1 | Yürürlükte |
| D-11 | Karakter yaratma seçenekleri | Yürürlükte |
| D-12 | Taşınma ve eski mekânın elde tutulması | Yürürlükte |
| D-13 | Harita: mahalle başına bir satılık mekân, basamak atlanamaz | Yürürlükte |
| D-14 | Haftalık sıralama: her 7 gecede bir | Yürürlükte |
| D-15 | Rakip büyüme modeli (ortak müşteri pazarı) | ~~Onay bekliyor~~ Onaylandı (D-31, 22 Aralık 2026) |
| D-16 | Haciz sırası | Yürürlükte |
| D-17 | Ekran çözünürlüğü ve fontlar | Yürürlükte |
| D-18 | Oyun içi metin dili: İngilizce | Yürürlükte |
| D-19 | Ses efektleri Dalga 1'de, müzik backlog'da | Yürürlükte |
| D-20 | Anlatım: ara sahne, gazete, telefon; çizgi roman en sonda | Yürürlükte |
| D-21 | Çelişmede dalga listesi esas alınır | Yürürlükte |
| D-22 | Ekip: tek kişi | Yürürlükte |
| D-23 | Teknik temel: Unity 6.7 LTS, URP 2D, yeni Input System, Git LFS | Yürürlükte |
| D-24 | Sanat hattı: Blender render sprite'lar + görsel üretim | Kısmen geçersiz (eşya maddesi D-25 ile değişti; oda/duvar/zemin yüzeyleri ve UI D-30 ile değişti) |
| D-25 | Tüm oyun görselleri Nano Banana 3 ile; 3D render'lar yalnız kılavuz; eşyalar 2 yönlü («A» + flipX) | Kısmen daraldı (oda yüzeyleri için "tüm görseller" ifadesi D-30 ile doku-yalnız şekline indi; eşya/karakter maddeleri ve 2 yön kuralı yürürlükte) |
| D-26 | Sokak ekonomi tabanı: %25 bahis tavanı + Kara Necmi IOU borcu | Geçersiz (D-29) |
| D-27 | Wave1 ekonomi ayarı: hedef görünürlüğü + sokak/mekân sayıları | Kısmen geçersiz (sokak ve $500 eşiği maddeleri D-29 ile kalktı; mekân maddeleri yürürlükte) |
| D-28 | Sokak dürüst yolu: hafif pozitif EV oranları + Necmi ufak işleri | Geçersiz (D-29) |
| D-29 | Saf tycoon'a geçiş: sokak perdesi ve oyuncunun kumar oynaması kaldırıldı | Yürürlükte ("Gözü kara" perk'ü ve çöp temizliği maliyeti notları D-30 ile değişti) |
| D-30 | Oynanış revizyonu (r19): otomatik ilk tadilat, ücretsiz çırak krupiye, 1. basamakta 2 oyun, yönlendirmeli ilk gece, ızgara tabanlı mekân görseli, arayüz tasarım sistemi (+ Ek kararlar 1–13: 2D chibi onayı, arayüz tonu A, barbut, duvar/zemin Aşama 1 kararları: Kenney bırakıldı, kolonsuz katmanlı duvar, küçük dilim, seçilebilir stil; sıra değişikliği; nesne üretimi, dünya ölçeği 0,85) | Yürürlükte |
| D-31 | Ekip kapsam kararları (22 Aralık 2026): hikâyesiz tycoon, 3D görsel, hile/kalite/tema/moral/karakter rafta, 43 olay seçildi, baskın şansa bağlı. Ayrıntı `KARARLAR.md` | Yürürlükte |

---

### D-01 — Oyun süresi 60 gece

- **İlgili MASTER.md bölümü / sorun:** "Çekirdek döngüler" bölümünde meta döngünün süresi "30 gecelik ilerleme" olarak yazılmış; belgenin geri kalanı (Oyun konsepti tablosu, "Oyun yapısı ve ilerleme", "Oyun sonu", K7) oyunun 60 gece sürdüğünde hemfikirdir. 30 gece ifadesi yazım hatasıdır.
- **Karar:** Oyun süresi **60 gecedir**. 60. gecenin sonunda kariyer özeti gösterilir; oyuncu isterse ardından sınırsız devam eder.
- **Uygulama notu:** `GameState` içindeki toplam gece sayısı ve oyun sonu koşulu 60'a ayarlanır. "Tempo planı" tablosundaki 1–5 / 6–20 / 21–40 / 41–60 aralıkları geçerliliğini korur; "30 gecelik ilerleme" ifadesi kullanılmaz.

### D-02 — Ana kaynaklar 5'tir ve hepsi görünürdür

- **İlgili MASTER.md bölümü / sorun:** "Mekan yönetimi ve ekonomi" bölümü metin olarak "dört kaynak" derken tabloda beş kaynak listeler (Nakit, İtibar, Isı, Memnuniyet, Müşteri Güveni). Olay tablolarında ayrıca "Vicdan" ve "Korku" etkileri geçer; komiser ilişkisi, kredi notu ve prestijin ekranda nasıl görüneceği tanımsızdır (K27 "hepsi kalsın" der, müşteri güveninin gösterimi K34'te ikon ile sınırlıdır).
- **Karar:**
  - Ana kaynaklar **5 tanedir: Nakit, İtibar, Isı, Memnuniyet, Müşteri Güveni**. Beşi de HUD'da görünür.
  - Olaylardaki **"Vicdan" etkileri doğrudan Müşteri Güveni'ne yazılır**; ayrı bir vicdan sayacı yoktur.
  - **"Korku" kaldırıldı.** Olaylarda geçtiği yerde, bağlama göre **Isı'ya veya Müşteri Güveni'ne** çevrilir.
  - **Komiser ilişkisi** ve **kredi notu** gizli değerler değildir; ilgili panellerde (komiser/rüşvet ve borç/kredi panelleri) görünür ikincil değerlerdir.
  - **Prestij** görünür bir değerdir; giyilen kıyafet ve aksesuarların değeri ile kazanılan unvanlardan hesaplanır.
- **Uygulama notu:** `GameState` kaynak alanları ve HUD (`UIManager`) beş ana kaynağı gösterir. `EventCard` ScriptableObject'lerindeki etki alanlarında Vicdan/Korku tanımlı olmaz; eski olay metinlerindeki "Vicdan −" ifadeleri Güven değişimine, "korku +" ifadeleri bağlamına göre Isı veya Güven değişimine çevrilir. Komiser ilişkisi ve kredi notu ilgili panellerden okunur. Prestij, `WardrobeManager`'daki kıyafet değerleri ve unvan listesi (`Milestone`/unvan verisi) üzerinden hesaplanıp karakter panelinde gösterilir.

### D-03 — Erken oyunda küçük kârlılık

- **İlgili MASTER.md bölümü / sorun:** "Örnek gece (1. basamak, 7. gece)" −$101 sonuçla kapanır ve gider kalemlerinden biri tabloların hiçbirinde tanımlı olmayan $100 kirayı kullanır. Bu, P3 (Flow) hedefiyle ve "ilk mekanda oyuncu zarar mı etmeli?" sorusuyla çelişir.
- **Karar:** 1. basamak mekânda ilk geceler **küçük kârla (~$20–60 net)** kapanacak şekilde kira, maaşlar ve taban müşteri sayısı ayarlanır. `MASTER.md`'deki örnek gecenin −$101 sonucu ve tabloda olmayan $100 kira **geçersizdir**.
- **Uygulama notu:** Bu değerlerin hiçbiri kodda sabitlenmez; kira (`Venue`/basamak ScriptableObject'i), personel maaş aralıkları (`StaffRole` ScriptableObject'i) ve taban müşteri sayısı tek bir denge kaynağından (`BALANCE.md` ve karşılığı denge ayarı) okunur. Örnek gece, yeni değerlerle elektronik tabloda yeniden hesaplanır.

### D-04 — Ekonomi formüllerindeki boşluklar

- **İlgili MASTER.md bölümü / sorun:** Gece simülasyonu formülündeki `Taban_{seviye}` ve `Dekor` değişkenleri tanımsızdır; kapasite sınırı `4 × MasaSayısı` makineleri hesaba katmaz; memnuniyet düşüşü yalnızca nitel olarak tarif edilmiştir ("tolerans aşılınca hızla düşer").
- **Karar:**
  - Taban müşteri sayısı basamağa göre: **8 / 14 / 22** (basamak 1 / 2 / 3).
  - **Dekor = cazibe puanı**, yani yerleştirilmiş eşyaların cazibe puanlarının toplamı.
  - Her eşyanın **kendi kapasitesi** vardır (ör. slot makinesi 1, Hi-Lo masası 4, rulet masası 6; kesin değerler `BALANCE.md`'de).
  - Müşteri formülü **makineleri de sayar**: kapasite sınırı, yerleştirilmiş tüm oyun eşyalarının kapasiteleri toplamıdır.
  - Memnuniyet düşüşü, arşetip toleransına göre sayısal bir fonksiyonla tanımlanır (fonksiyon ve katsayılar `BALANCE.md`'de).
- **Uygulama notu:** `NightSimulator` bu tanımlarla çalışır. Taban müşteri (`VenueTier` ScriptableObject'i), eşya cazibe ve kapasitesi (`Item` ScriptableObject'i), arşetip toleransı ve duyarlılığı (`CustomerArchetype` ScriptableObject'i) Inspector'dan ayarlanır; hiçbir denge değeri koda gömülmez. Elektronik tablo ile Unity sonuçları bire bir uyuşmalıdır.

### D-05 — Barmen Dalga 1'de; teknisyen baştan açık

- **İlgili MASTER.md bölümü / sorun:** Dalga 1 personel listesi krupiye, güvenlik, garson ve teknisyeni içerir ama barmeni içermez; buna karşın bar odası 1. basamaktadır ve barmen gerektirir. Kilometre taşı #6 ("İlk slot makinesini koy") ödülü teknisyen rolünün açılmasıdır; teknisyen Dalga 1'de zaten açıkken bu ödül çelişir.
- **Karar:** **Barmen Dalga 1'e alınır.** **Teknisyen oyun başından açıktır.** 6. kilometre taşından teknisyen kilidi çıkarılmıştır; o kilometre taşının yeni ödülü `BALANCE.md`/sonraki bir kararla yeniden belirlenecektir.
- **Uygulama notu:** `StaffRole` ScriptableObject'lerindeki açılış koşulları (dalga/basamak) buna göre düzenlenir; barmen ve teknisyen aday havuzları Dalga 1'de açıktır. `Milestone` ScriptableObject'inde #6'nın ödül alanı yenisi belirlenene kadar teknisyen kilidi içermez.

### D-06 — Olayların dalgalara dağılımı

- **İlgili MASTER.md bölümü / sorun:** Belge, olay havuzunun tamamının (~50 olay) ilk sürüme gireceğini söylerken (K36 ve Dalga 3 tanımı) hangi olayın hangi dalgada geleceğini ayırmaz. Anlık olayların bir kısmı yalnızca belirli eşya/oda/basamak varken anlamlıdır.
- **Karar:**
  - **Dalga 1: 13 anlık olay** (Dalga 1 eşya ve odalarıyla çalışanlar).
  - **Dalga 2: 34 karar olayı.**
  - **Dalga 3: 6 özel yüksek bahisli oyun** ve havuzu ~50'ye tamamlayan ek olaylar.
  - 2. basamak koşullu anlık olaylar, koşul sağlanana kadar (örn. ilgili masa/makine veya oda mekânda yokken) tetiklenmez.
- **Uygulama notu:** Her `EventCard` ScriptableObject'i olay türünü (anlık / karar / özel yüksek bahisli), dalgasını ve tetiklenme koşulunu taşır. `EventManager`, gece boyunca yalnızca o an geçerli koşullara uyan olayları havuza alır.
- **Durum notu (D-29):** "Dalga 3: 6 özel yüksek bahisli oyun" maddesi geçersizdir; oyuncu bizzat oynamadığı için bu tür kaldırılmıştır. Anlık ve karar olaylarının dağılımı aynen geçerlidir.
- **Durum notu (Dalga 2a, 2026-12-14):** 34 karar olayı oyuna açıldı (`DecisionEventsEnabled=true`, dalga 2). Zamanlama: yalnızca tier ≥ 1 mekânda, gece başına 0–2 kart (1d6: 6'da iki, 3–5'te bir), kartlar gece ortasına yayılmış dilimlerde açılır ve seçim boyunca gece durur; seçim sonrası sonuç metni gösterilip gece sürer. **Onboarding muafiyeti:** oyuncunun ilk 2 mekân gecesinde karar kartı planlanmaz (tamamlanan mekân gecesi sayısı kalıcı sayaçta; özellik öncesi kayıtlarda sayaç 0'dan başlar, yani iki muafiyet gecesi daha tanınır). Seçenekler etki önizlemesi gösterir; gereksinimi tutmayan seçenek pasiftir ve nedeni yazar. Çözülen kararlar gece raporuna veri olarak eklenir; rapor satırları `NightReportPanel`'de "Decisions tonight:" altında basılır (HC bağlaması). Tırmanmayla gelen karar kartları (örn. kavga → masa kavgası) Dalga 1'deki gibi bayraktan bağımsız açılır.

### D-07 — Para ölçeği: dijital tablo geçerli

- **İlgili MASTER.md bölümü / sorun:** Mekan basamağı tablosu dijital ölçeği verirken (harita $500, basamak 1 $1.500, basamak 2 $6.000, basamak 3 $15.000), paper prototip ve kural kâğıdı farklı rakamlar kullanır (ilk mekan $800, 2. basamağa taşınma $2.500).
- **Karar:** Dijital tablodaki ölçek geçerlidir: **şehir haritası $500'de açılır, basamak 1 $1.500, basamak 2 $6.000, basamak 3 $15.000**. Paper prototip rakamları dijital sürüme aktarılmaz, yok sayılır.
- **Uygulama notu:** Fiyatlar `Venue` ScriptableObject'lerinden ve kilometre taşı #1'den ($500'de harita açılır) okunur. Paper kural kâğıdındaki kira, bahis ve taşınma rakamları dijital dengeye kaynaklık etmez (bkz. D-03).
- **Durum notu (D-29):** "Şehir haritası $500'de açılır" maddesi ve kilometre taşı #1 geçersizdir; harita oyunun başından açıktır. Basamak fiyatları ($1.500 / $6.000 / $15.000) aynen geçerlidir.

### D-08 — Kontroller: fare oyunu, klavye ile zamanlama

- **İlgili MASTER.md bölümü / sorun:** Platform "fare ile oynanır" olarak tanımlanmıştır; ancak sokak hileleri (kart değiştirme zamanlaması, zar güç/bırakma zamanlaması, üç kâğıt tuş dizisi, yüksek kart gözcü refleksi) fare tıklamasıyla tarif edilir. Gece fazının duraklat/hız kısayolları tanımsızdır.
- **Karar:** Oyun **fare ile oynanır**. Ancak refleks ve zamanlama tabanlı **tüm mini oyun ve hile etkileşimleri yalnızca klavye tuşlarıyla yapılır** (kart değiştirme zamanlaması, zar güç/bırakma anı, üç kâğıt dizisi girişi, yüksek kart gözcü refleksi vb.). Ek kısayollar: **Space = duraklat/devam, 1/2/3 = hız**.
- **Uygulama notu:** Yeni Input System aksiyon haritalarında mini oyun zamanlama etkileşimleri yalnızca klavye bağlamalarıyla tanımlanır, bu etkileşimlerde fare girdisi devre dışıdır. Gece döngüsü kontrolü Space ve 1/2/3 kısayollarını `NightController` üzerinden işler. Ortak zamanlama bileşeni tüm mini oyunlarda aynı klavye sözleşmesini kullanır.
- **Durum notu (D-29):** Oyuncu artık mini oyun ve hile oynamadığından klavye-only zamanlama/refleks maddesi geçersizdir. Oyun fare ile oynanır; Space = duraklat/devam ve 1/2/3 = hız kısayolları aynen geçerlidir.

### D-09 — Mini oyun olasılık tabloları

- **İlgili MASTER.md bölümü / sorun:** Oyun katalogunda ev avantajı aralıkları (slot RTP %85–95, crash/mines RTP %92–97, çark %10–20 vb.) ve ödeme formülü verilir ama somut olasılık tabloları (slot sembol ağırlıkları, mines mayın sayıları, crash patlama dağılımı, çark dilimleri, video poker ödeme tabloları) hesaplanmamıştır.
- **Karar:** Tüm mini oyun olasılık tabloları, `MASTER.md`'deki RTP/ev avantajı aralıklarına (%85–97 bandı ve oyun bazlı seçenekler) uyacak şekilde hesaplanır, **Monte Carlo simülasyonlarıyla doğrulanır** ve `docs/BALANCE.md`'ye yazılır.
- **Uygulama notu:** Slot sembol ağırlığı/ödemesi, mines ızgara ve mayın sayısı/çarpanları, crash patlama dağılımı, çark dilim ödemeleri ve video poker tam ödeme tabloları ayrı ScriptableObject verisi olarak tutulur. Kabul ölçütü teorik RTP ile Monte Carlo ortalamasının uyumu ve hedef aralığın içinde kalmasıdır; tablonun son hâli `BALANCE.md`'dedir.

### D-10 — Kayıt: gecelik otomatik tek slot (Dalga 1)

- **İlgili MASTER.md bölümü / sorun:** Kayıt/yükleme Dalga 3'te tanımlıdır; oysa Dalga 1'in "başı ve sonu olan oynanabilir oyun" olması her gece sonunda kalıcı durum gerektirir. Çoklu kayıt slotu kapsama alınmamıştır.
- **Karar:** **Her gece sonunda otomatik kayıt alınır, tek slot kullanılır; bu Dalga 1'e alınır.** Çoklu kayıt slotu Dalga 3 işidir.
- **Uygulama notu:** `SaveManager`, gece sonu fazında `GameState`'in kalıcı özetini tek dosyaya yazar ve açılışta aynı slotu yükler. Slot kavramı Dalga 3'te çoklu slota genişletilebilecek şekilde tasarlanır ama Dalga 1'de tek slot kullanılır.

### D-11 — Karakter yaratma

- **İlgili MASTER.md bölümü / sorun:** Görünüm 3 katman (saç, yüz, kıyafet) olarak tanımlıdır ama seçenek sayıları ve cinsiyet seçimi yoktur; kıyafet mağazasının kapsamı belirsizdir.
- **Karar:**
  - **Dalga 1:** cinsiyet seçimi (erkek/kadın) + **4 saç + 3 yüz + 3 ten rengi + 2 başlangıç kıyafeti**. Saç ve kıyafet seçenekleri cinsiyete göre ayrı setler olabilir.
  - **Dalga 2:** kıyafet mağazasında **6 parça × 2–3 varyant**.
- **Uygulama notu:** Karakter yaratma seçenekleri cinsiyete göre gruplandırılmış `Outfit`/görünüm ScriptableObject listelerinden beslenir; `WardrobeManager` başlangıç kıyafetlerini buradan atar. Dalga 2 mağaza kataloğu aynı veriye parça/varyant olarak eklenir.

### D-12 — Taşınma ve eski mekânın elde tutulması

- **İlgili MASTER.md bölümü / sorun:** Taşınma önerisi eşyaların taşınmasını/satılmasını ve eski mekânın satılabileceğini söyler ama satış oranını ve mekânın elde tutularak çalıştırılmasını tanımlamaz. Müdür rolü yalnızca plan otomasyonu olarak tarif edilmiştir.
- **Karar:**
  - Erken basamaklarda (**1→2**), eski mekân değerinin **%60'ına satılır**.
  - İleri basamaklarda (**2→3 ve sonrası**), eski mekâna **Müdür atanmışsa** mekân satılmak yerine **elde tutulabilir ve otomatik çalışmaya devam eder** (pasif gelir/gider + ısı etkisi; verimlilik ve kurallar `BALANCE.md`'de).
  - Müdür yoksa satış zorunludur; elde tutma seçeneği yoktur.
- **Uygulama notu:** `RelocationManager`, taşınma anında eski mekâna atanmış bir Müdür olup olmadığına bakar. Elde tutulan mekânlar pasif mekân listesinde tutulur; gecelik pasif gelir/gider ve ısı etkisi `NightSimulator`'dan ayrı basitleştirilmiş bir hesapla uygulanır. Satış ve pasif çalışma değerleri `BALANCE.md`'den okunur.

### D-13 — Harita: mahalle başına bir satılık mekân

- **İlgili MASTER.md bölümü / sorun:** Şehir haritasında her mahallede "satılık veya kiralık mekânlar" olduğu söylenir ama mekân sayısı ve basamak atlanıp atlanamayacağı belirsizdir.
- **Karar:** Her mahallede (Liman, Çarşı, Sahil) **bir satılık mekân** bulunur. **Basamak atlanamaz**; ilerleme 1→2→3 sırasıyla olur.
- **Uygulama notu:** `CityMap` verisi her mahalle için basamağı tanımlı tek `Venue` ScriptableObject'i içerir. `RelocationManager`, hedef mekânın basamağının mevcut basamağın bir fazlası olduğunu doğrular.

### D-14 — Haftalık sıralama

- **İlgili MASTER.md bölümü / sorun:** Rakip sıralamasının "haftalık bir tabloda" gösterildiği söylenir ama haftanın hangi gecede güncelleneceği tanımsızdır.
- **Karar:** Şehir sıralaması **her 7 gecede bir** güncellenir.
- **Uygulama notu:** Sıralama anlık görüntüsü gece sonunda, gece sayısı 7'nin katı olduğunda alınır ve bir sonraki güncellemeye kadar harita üzerindeki tabloda gösterilir. Hesap, rakip mekanların o anki değerlerine dayanır (bkz. D-15).

### D-15 — Rakip büyüme modeli (öneri, onay bekliyor)

- **İlgili MASTER.md bölümü / sorun:** Rakiplerin her gece "basit bir formülle" büyüdüğü söylenir; bu yaklaşım, oyuncunun hamleleriyle ilişkisiz ve ekonomisizdir.
- **Karar — ÖNERİ (ONAY BEKLİYOR):** Basit "sabit oran + rastgele" büyüme modeli **reddedildi**. Önerilen model **ortak müşteri pazarıdır**:
  - Her mahallenin sabit bir müşteri havuzu vardır; rakipler ve oyuncu bu havuzu **cazibe/itibar oranına göre** paylaşır.
  - Rakip geliri pazar payından gelir; rakip, gelirinin bir kısmını yeniden yatırır (büyüme rakibin kendi ekonomisinden doğar).
  - **Lastik bant:** sıralamada oyuncunun çok önündeki rakip daha temkinli, çok gerisindeki daha agresif yatırım yapar.
  - Rakipler oyuncunun hamlelerine tepki verir: ısısı yüksek rakip baskın yiyip geriler; oyuncu güçlendikçe personel ayartma / fiyat kırma olayları tetiklenir.
- **Uygulama notu:** Bu model proje sahibi onayına sunulmuştur; onaylanmadan nihai rakip büyüme kuralı olarak uygulanmaz. Onaylanırsa `RivalManager` her mahalle havuzunu cazibe/itibar ağırlıklarıyla böler, rakip gelirini ve yeniden yatırımını buna bağlar, lastik bant katsayılarını uygular ve tetiklenen rakip olaylarını `EventManager` koşullarına bağlar. Katsayılar `BALANCE.md`'de tutulur.
- **Durum notu (D-31, 2026-12-22):** Ekip bu modeli onayladı. Yukarıdaki "onay bekliyor" ifadeleri artık geçerli değildir.

### D-16 — Haciz sırası

- **İlgili MASTER.md bölümü / sorun:** Hacizde "en değerli eşyalara el konur" denir ama eşyaların hangi sırayla alınacağı tanımsızdır.
- **Karar:** Hacizde eşyalar **en pahalı eşyadan başlanarak** alınır.
- **Uygulama notu:** Borç/haciz mantığı, mekândaki eşya örneklerini o anki değerine göre azalan sırayla dizer ve el koymayı bu sıradan uygular. Mekânın tamamının alınması oyun sonunu tetikler (`MASTER.md`'deki başarısızlık koşulu korunur).

### D-17 — Ekran ve fontlar

- **İlgili MASTER.md bölümü / sorun:** Referans çözünürlük, pencere/tam ekran davranışı ve font seçimi tanımlı değildir.
- **Karar:** Referans çözünürlük **1920×1080 (16:9)**; oyun **pencere ve tam ekran** modlarını destekler, UI **1280×720'ye kadar ölçeklenir** ve bu çözünürlükte de kullanılabilir kalır. Font olarak 80'ler hissinde, ücretsiz ve OFL lisanslı bir Google Font (başlık) ile okunabilir bir gövde fontu kullanılır.
- **Uygulama notu:** PlayerSettings varsayılan çözünürlüğü 1920×1080'dir; Canvas ölçekleyici 1920×1080 referansıyla ve 1280×720'de kullanılabilir olacak şekilde ayarlanır. Başlık ve gövde fontları TextMeshPro font asset'i olarak eklenir, OFL lisans metinleri fontların yanında tutulur ve `CREDITS.md`'ye işlenir. Font ailelerinin kesin seçimi bu kararla sabitlenmez.

### D-18 — Oyun içi metin dili İngilizce

- **İlgili MASTER.md bölümü / sorun:** Teslim belgelerinin dili İngilizcedir (K5) ama oyun içi metinlerin (olay kartları, gazete, diyalog, arayüz) dili belirtilmemiştir; `MASTER.md` örnekleri Türkçedir.
- **Karar:** **Oyun içi tüm metinler İngilizcedir.** Belgeler Türkçe kalabilir.
- **Uygulama notu:** Arayüz etiketleri, `EventCard` başlık/seçenek metinleri, gazete ve telefon ekranları, ara sahne replikleri ve öğretici metinler İngilizce yazılır; `MASTER.md`'deki Türkçe olay örnekleri şablon olarak kullanılır, oyun metni olarak kopyalanmaz.

### D-19 — Ses efektleri Dalga 1'de; müzik backlog'da

- **İlgili MASTER.md bölümü / sorun:** Ses efektleri Dalga 3'e aittir; oysa kart, zar, slot ve jackpot sesleri çekirdek hissiyatın parçasıdır. Müziğin kapsamı tanımsızdır.
- **Karar:** Efektler Kenney casino ses paketi (CC0) vb. ücretsiz kaynaklardan gelir; **temel sesler (kart, zar, slot, jackpot) Dalga 1'de** bulunur. Müzik backlog işidir (bkz. `docs/BACKLOG.md`).
- **Uygulama notu:** `AudioManager` bir ses kataloğundan (ScriptableObject liste) çalar; Dalga 1 paketine yalnızca temel efektler girer. Kaynak lisansları `CREDITS.md`'ye işlenir.

### D-20 — Anlatım araçları

- **İlgili MASTER.md bölümü / sorun:** Anlatım dört katmanla tarif edilir ve çizgi roman sayfaları da öneriler arasındadır (K10); uygulamada hepsinin aynı öncelikle yapılması, özellikle çizgi romanların ek sanat yükü doğurur.
- **Karar:** **Siyah bantlı kısa ara sahneler, gazete manşetleri ve telefon ekranları** anlatımın ana araçlarıdır. **Çizgi roman sayfaları en sona bırakılır** (zaman kalırsa).
- **Uygulama notu:** `CutscenePlayer` (siyah bantlı kısa sahne), gazete ekranı ve telefon ekranı bileşenleri oyun akışına bağlanır. Çizgi roman sayfaları backlog'da tutulur ve büyük anlara ancak zaman kalırsa eklenir.

### D-21 — Çelişmede dalga listesi esas alınır

- **İlgili MASTER.md bölümü / sorun:** Mekân basamağı tablosu rulet ve blackjack'i 2. basamağa bağlarken Dalga 1 listesi bu oyunları içerir. İki tanım arasında öncelik belirtilmemiştir.
- **Karar:** **Dalga listesi esastır.** `MASTER.md`'deki mekân basamağı tablosuyla çelişilirse dalga listesi kazanır (örnek: rulet ve blackjack Dalga 1'dedir).
- **Uygulama notu:** İçerik uygunluk verisi (eşya/oyun için dalga alanı) kaynak kabul edilir; basamak tablosundaki açılış ifadeleri dalga listesiyle çeliştiği yerde devre dışıdır. `BuildManager` katalog filtrelemesi dalga uygunluğunu temel alır.

### D-22 — Ekip: tek kişi

- **İlgili MASTER.md bölümü / sorun:** Belge bir ekip varsayımıyla yazılmıştır; rol dağılımı ve "bir sahne = bir sahip" kuralı (Git) tanımlıdır (K6 geçici olarak tek kişilik planlamadan söz etse de metin bunu uygulamaya dönüştürmez).
- **Karar:** Ekip **tek kişidir**. **"Bir sahne bir sahip" kuralı ve rol dağılımı uygulanmaz.**
- **Uygulama notu:** Bu, süreç kararıdır; sahne sahipliği veya rol atamasına dayalı hiçbir adım planlamaya girmez. `MASTER.md`'deki ekip/rol ifadeleri bu karara göre okunur.

### D-23 — Teknik temel

- **İlgili MASTER.md bölümü / sorun:** Belge tek bir LTS sürümünün sabitleneceğini söyler ama sürüm numarasını, render hattını ve girdi sistemini belirtmez; Git LFS yalnızca büyük dosyalar için genel olarak anılır.
- **Karar:** **Unity 6000.7.0f1 (6.7 LTS) sürümünde sabitlenmiştir** ve yükseltilmez. Render hattı **URP (2D Renderer)**, girdi **yeni Input System**'dir. **Git LFS**, büyük sanat ve ses dosyaları için kullanılır.
- **Uygulama notu:** `ProjectVersion.txt` bu sürümü gösterir. Projede URP 2D Renderer ve yeni Input System paketlerinin eklenmesi ile LFS izleme kurallarının (`.gitattributes`) tanımlanması bu kararın uygulama adımlarıdır; sürüm değişikliği yeni bir karar gerektirir.
- **Not (uygulama, 2026-12-14):** Git LFS bu geliştirme ağında çalışmıyor (GitHub LFS API'sine ulaşılsa da `github-cloud.s3.amazonaws.com` depolama ucuna PUT bağlantıları zaman aşımına uğruyor). Bu yüzden LFS projeden kaldırıldı; asset'ler normal git blob'ları olarak saklanıyor (toplam ~5 MB, dosya başına küçük). Ağ erişimi düzelirse LFS'e dönüş ayrı bir kararla değerlendirilir.

### D-24 — Sanat hattı

- **İlgili MASTER.md bölümü / sorun:** Sanat kaynağı "hazır asset'ler araştırılır, yapay zekâ ile stile uygun hâle getirilir" genel ifadesiyle tanımlıdır; eşya görsellerinin nasıl üretileceği, karakter/portrelerin kaynağı ve kaynak öncelik sırası yoktur.
- **Karar:**
  - **Eşyalar** (masa, makine, bar vb.) ücretsiz 3D modellerden **Blender'da sabit izometrik ortografik kamerayla render edilip sprite'a çevrilir**; üretim hattı boyunca tutarlı açı korunur.
  - **Chibi karakterler, portreler ve UI görselleri yapay zekâ görsel üretimiyle** yapılır. `references/` klasörü yalnızca stil referansıdır, üretim varlığı kaynağı değildir.
  - Asset kaynak önceliği: **Poly Haven, Kenney, OpenGameArt**; **Sketchfab yedek** kaynaktır (ağdan S3 erişim sorunu nedeniyle).
  - **Her asset `CREDITS.md`'ye işlenir.**
- **Uygulama notu:** Blender render sahnesi tek bir sabit ortografik izometrik kamera ve ölçeğiyle şablonlanır; sprite içe aktarma ayarları tüm eşyalarda aynıdır. Kaynak seçimi `docs/ASSET_SOURCES.md`'deki öncelik ve lisans politikasına göre yapılır; lisans kaydı (`CREDITS.md`) olmadan hiçbir asset projeye girmez.
- **Durum notu:** Eşya maddesi D-25 ile geçersiz kılınmıştır; karakter/portre/UI maddesi ve lisans kuralı aynen geçerlidir.
- **Durum notu (D-30):** UI görselleri maddesi daraldı: arayüz görselleri tek bir ortak tasarım sistemine göre yeniden yapılır, ikonlar için lisanslı setler (`docs/ASSET_SOURCES.md`: game-icons, Iconify, Kenney) önce değerlendirilir (D-30 F). Oda yüzeyleri (duvar/zemin) için yapay zekâ yalnız doku üretir (D-30 E). Lisans/`CREDITS.md` kuralı aynen geçerlidir.
- **Durum notu (D-30 Ek 7, Ek 10 ile geçersiz):** Mimari parçalar (duvar, zemin, kapı, pencere, köşe) için düşünülen Kenney Furniture Kit adayı **bırakıldı** (Ek 10); bu parçalar kendi basit kutu-geometri kitimizle, saf 2D betikle (Pillow) üretilir. Kaynak önceliğindeki Kenney maddesi diğer alanlar (UI, kart, ses, parçacık) için geçerlidir.

### D-25 — Tüm oyun görselleri Nano Banana 3 ile; 3D render'lar yalnız kılavuz; eşyalar 2 yönlü

- **İlgili MASTER.md / D-24 bölümü / sorun:** D-24 eşyaların Blender render'ı ile sprite'a çevrilmesini öngörüyordu. Proje sahibi yeni kararla tüm oyun görsellerinin Google Gemini "Nano Banana 3" ile üretilmesine karar verdi; eşya listesi beş kişiye bölünüp ürettirilecektir.
- **Karar:**
  - **Oyundaki tüm görseller Google Gemini "Nano Banana 3" ile üretilir — eşyalar dahil.** Blender 3D render'ları oyunda **kullanılmaz**; yalnız **açı/ölçek kılavuzu** olarak referans verilir (geçici placeholder kullanımı hariç). Kılavuz görseller, şeffaf arka planı düz #E6E6E6'ya çevrilmiş ve altına 2:1 izometrik ızgara footprint elması çizilmiş render'lardır (`references/out/guides/guide_<id>.png`); üretim promptu kılavuzun açı/footprint/oranlarına birebir uymayı, çizimde stil sayfasının düz chibi dilini ister. Kılavuz seçimi: yalnız `wheel_of_fortune` için Sketchfab render'ı; zar/kart/fiş için footprint-fit prosedürel önizlemeler; diğer eşyalar için prosedürel (`out_v2`) render'lar.
  - **Eşyalar 2 yönlü üretilir:** «A» yönü = ön yüz sol-aşağıya (kameraya göre sağ-ön çapraz) bakan izometrik görünüm; diğer yön, A'nın **yatay aynasıdır** (Unity'de flipX ile elde edilir). **Arka yüz görünümleri yoktur; döndürme 2 yönle sınırlıdır.**
  - **WP4'teki 4 yön rotasyon mantığı bozulmaz:** rotasyon durumu (0/90/180/270°) aynen kalır, yalnız sprite eşlemesi değişir: **0° ve 180° = «A» görseli, 90° ve 270° = «A»nın yatay aynası (flipX)**. Dikdörtgen footprint'te doluluk takası (W↔D) eskisi gibi rotasyona göre uygulanır; sprite dosyası konumu/pivotu değiştirmez.
  - D-24'ün eşya maddesi geçersizdir; D-24'ün karakter/portre/UI ve lisans (`CREDITS.md`) maddeleri aynen geçerlidir. Tek metin istisnası Batch 2E'deki ROKET marquee yazısıdır.
- **Durum notu (D-30):** "Oyundaki tüm görseller Nano Banana 3 ile üretilir" maddesi **oda yüzeyleri için doku-yalnız şekline daraldı**: duvar ve zemin parçaları artık tek ortak geometriyle (ızgara parçaları) kurulur; Nano Banana yalnız **yüzey dokusunu** (ahşap, tuğla, halı, duvar kâğıdı vb.) üretir, parçaya dönüştürmeyi bir script yapar. Önce ücretsiz bir izometrik paketle sistem kurulur, sonra paket görselleri bu dokulardan üretilen parçalarla değiştirilir (D-30 E, iki aşama). Eşya ve karakter maddeleri, 2 yönlü üretim ve "0°/180° = A, 90°/270° = A flipX" eşlemesi aynen geçerlidir; D-30 E bu eşlemeyi duvarda duran nesnelere (sol/sağ duvar yüzü) ve karakterlere genişletir.
- **Durum notu (D-30 Ek 7 → Ek 10):** "Blender 3D render'ları oyunda kullanılmaz; yalnız kılavuz" ifadesi **mimari parçalar için de aynen geçerlidir**: Ek 7'deki Kenney Furniture Kit + Blender render istisnası Ek 10 ile bırakıldı. Mimari parçalar saf 2D betikle (Pillow) üretilir; mobilya, oyun eşyaları ve karakterler için D-25 aynen geçerlidir.
- **Ek karar (M14, 22 Aralık 2026, proje sahibi onayı):** Eşya/dekor görselleri Nano Banana hattıyla üretilir; D-25 değişmez. Lisansı uygun (CC0, MIT/Apache, atıflı CC-BY) hazır paketler yalnız **geçici yer tutucu** olarak oyunda durabilir; her biri 'geçici' etiketlidir ve Nano Banana çıktısı gelince değiştirilir.
  - **Kullanılmaz:** CC-BY-SA, ücretli, açık lisansı olmayan ve yeniden dağıtımı yasak paketler. Kullanılan her paket `docs/ASSET_SOURCES.md`'ye eklenir; lisans kullanımdan önce kaynak sayfada doğrulanır.
  - Aynı oturumda onaylanan M14 arayüz kararları (S1–S8): ayrıntı issue #245 yorumunda; ilgili iş #246.
- **Uygulama notu:** Eşya sprite'ları `docs/ART_REQUESTS.md` Batch 1E/2E/1R altında `itm_<id>_<kalite>_a.png` / `rom_<parça>_a.png` adlarıyla istenir; kılavuz render'lar placeholder olarak geçici süre kullanılabilir. Unity tarafında eşya rotasyonu sprite değiştirerek değil yukarıdaki eşlemeyle (0/180 → A, 90/270 → A flipX) karşılanır. Üretim, ART_REQUESTS.md'deki P1–P5 paketleriyle beş kişiye bölünür.

### D-26 — Sokak ekonomi tabanı

- **İlgili sorun:** D-03 erken oyunda iflası istemez; oysa $200 başlangıçtan $50×4 el tek kötü gecede kasayı $0'a indirip oyunu kilitliyordu (min bahis $10'un altı).
- **Karar:** Sokak bahis üst sınırı kasanın %25'iyle sınırlanır (`StreetBetFractionOfBankroll`, BALANCE Bölüm 3). Sokak gecesi sonunda kasa min bahsin altındaysa Kara Necmi (rehber) $100 faizsiz IOU borç verir (5 gecelik vade, ilk taksit sonraki gece); toast + raporda "Loan from Kara Necmi" satırı görünür.
- **Uygulama notu:** Tavan `StreetNightFlow.GetMaxBet`'tedir (Soğukkanlılık tavanı ve `StreetBetMax` ile birlikte en küçüğü); kasa min bahsi karşılıyorsa tavan min bahsin altına inmez ($40 altı kasada kilitlenme olmasın diye $10 tabanı). Borç `DebtCalculator` IOU kaynağındadır (faiz %0, vade 5 gece). **Sınır:** açık (aktif) IOU varken yenisi verilmez (en fazla bir açık IOU) — her gece yeni $100 ile iflasın sonsuza ertelenmesi engellenir; temerrüde düşmüş IOU açık sayılmaz, ancak yeni alım için üç kaçırılan taksit ve temerrüt (kredi notu/haciz sonucu) gerekir. Haciz WP7 genel sırasındadır: sokakta mekân yoksa borç temerrüde düşer (oyun bitmez), mekân varsa genel haciz uygulanır.
- **Durum notu (D-29):** Sokak perdesi kaldırıldığı için bu karar tümüyle geçersizdir (sokak bahis tavanı ve Kara Necmi IOU borcu yoktur). Nakit sıkışmasında MASTER'daki banka/tefeci/eşya satışı yolları geçerlidir.

### D-27 — Wave1 ekonomi ayarı ve hedef görünürlüğü

- **İlgili sorun:** Heuristik inceleme (Dalga 1, H-01/H-02/H-05/H-13/H-14): sokak ve harita sahnelerinde hedef paneli boştu; $500 harita eşiği ile fiilen mekân almaya yarayan kasa arasındaki ikinci eşik yazılı değildi; mekândan haritaya dönüş yolu UI'da yoktu; sokak ekonomisi negatif beklenen değerdeydi ve ilk mekân gecesi D-03 hedefinin altında kapanıyordu.
- **Karar:**
  - **Görünürlük:** Sokak ve CityMap sahnelerine `MilestoneManager` eklenir; HUD ilk mekân alınmadan önce her sahnede "City map: $X / $500" ilerlemesini ve ikinci eşiği ("First venue: $1.500 + table ($1.900)") gösterir, eşik aşılınca "Open city map" çağrısı çıkar. Sokak gece raporu "Map unlocks at $500 — $X to go" / sonraki hedef satırını yazar. Hesap tek kaynaktadır (`GoalProgress`); HUD, yönetici olmayan sahnede de kasadan üretir.
  - **Mekândan haritaya:** Plan panelinde "City Map / Relocate" butonu vardır; yalnızca Plan fazında, aktif mekân varken ve bir üst basamak mekân varken açılır (D-12/D-13 taşınma kuralları CityMap/Relocation tarafında uygulanır; basamak atlanamaz).
  - **Sokak:** bahis oranı %25 → **%15** (`StreetBetFractionOfBankroll`, D-26'nın oranı bu karar ile değişir; IOU tabanı aynen kalır); gece toplam el tavanı $12 (`StreetHandsPerNight`) oyun başına 4 ile birlikte gerçekten uygulanır; yakalanma riski BALANCE oyun-bazlı tabanlarına bağlanır (başlangıç: Hi-Lo %2,5 · Barbut %2,0 · Üç kâğıt %4,5 · Yüksek kart %1,5; BAL18-04 ile güncel tabanlar %4,0 / %3,0 / %6,5 / %2,5 ve Shell'de ×1,2875 ödeme ölçeği; bahis/kalite çarpanlarıyla, `StreetNightCalculator`).
  - **Mekân:** Hi-Lo `handleFactor` 1,2 → **1,8**; krupiye maaş tavanı $80 → **$65**; hırsızlık maaşın %15–35'i (eski %30–70) ve yeni personelin ilk 2 çalışma gecesi muaf.
- **Uygulama notu:** Değerler `BalanceConfig`/`BalanceConfigData`, `EconomyBalanceDefaults`, `StreetNightCalculator`, `StaffRoleDefaults` (ve üretilen katalog asset'leri) ile `docs/BALANCE.md` Bölüm 3/4/6/11/13'te birlikte tutulur; `tools/balance/` simülasyonları aynı sabitlerle koşulur (200 koşu: $500 medyanı 3. gece, $1.900 paketi medyanı 8. gece; tek-masa örnek gecesi +$28,43 ile D-03 aralığında). Hile akışının garanti-kazanç onarımı ve sokak sahnesi görselleştirmesi bu kararın dışındadır (ayrı iş paketleri). UX-B birleşik doğrulaması (400 koşu, dört oyunlu rotasyon): $500 medyanı 2. gece, $1.900 paketi 3.--4. gece; el kilidi ve sayaç yalnız başarılı refleksde işlediği için bu kararın taban/catch katsayıları ayrıca değiştirilmedi (ayrıntı BALANCE Bölüm 3).
- **Durum notu (D-29):** "Görünürlük" maddesindeki sokak/harita hedefleri ($500 ve $1.900 eşikleri) ve "Sokak" maddesi geçersizdir. "Mekândan haritaya" maddesi ile "Mekân" maddesi (Hi-Lo `handleFactor` 1,8, krupiye maaş tavanı $65, hırsızlık oranları) aynen geçerlidir.

### D-28 — Sokak dürüst yolu: hafif pozitif EV oranları + Necmi ufak işleri

- **İlgili sorun:** QA r5 ekonomi gözlemi (`docs/qa/SMOKE_BUGS_wave1_r5.md`): hiç hile yapmayan oyuncu sokakta 6 gecede $200 → $212 (tepe $285) ilerledi, $500 harita eşiğine ulaşamadı. D-27 oranlarıyla dürüst yol negatif beklenen değerdeydi; tasarımın beklediği hileli oyun dışında ilerleme pratikte yoktu. Proje sahibi dürüst yolun medyan 8–10 gecede $500'e ulaşmasını onayladı (p90 ≤ 13, düşük iflas hedefiyle).
- **Karar:**
  - **Sokak oranları dürüst oyuncuya hafif pozitif EV verir** (yerleşiklerin "sokak kurnazlığı" fedası): sokak Hi-Lo varyantı `street_standard` 2 adım tavanıyla (BAL18-01: 2. doğru tahminde zorunlu Cash Out; adım kenarı 1−√1,05 ≈ **−0,0247**, 2 adımda RTP **%105**, tek adımda ~%102,47), yüksek kart kenarı %5 → **−%5** (%105), üç kâğıt ödemesi 3x → **3,15x** (%105), sokak barbutunda yedi yarı iade → **tam iade** (`seven_full_refund`, %100). Mekân masalarının oranları (Hi-Lo %5 kenar, barbut yarı iade vb.) ve ilk mekân gecesi ekonomisi (D-03) aynen kalır; sokak Hi-Lo'su mekân Hi-Lo'sundan ayrı varyantla oynanır.
  - **Necmi'nin ufak işleri (BAL18-03):** kademeli ödeme — o gece oynanan el başına **$5**, 6 elde tavan **$30** (`StreetGameRules.CalculateNecmiOddJobCash`; 4 el $20, 0 el $0). Ödeme IOU (D-26) ve $500 açılışı kontrollerinden önce işlenir; gece raporunda `NecmiOddJobCash` alanı taşır. El oynamadan gece kapatmak ödemeyi farm'layamaz.
  - **Hile riski/cezası (BAL18-04):** yakalanma tabanları Hi-Lo 0,040 · Barbut 0,030 · Üç kâğıt 0,065 (×1,2875 ödeme ölçeği) · Yüksek kart 0,025; yakalanınca ceza **o gecenin tüm sokak oyunlarındaki pozitif neti + bahsin %25'i** (`StreetCaughtStakeLossRatio`). Böylece hileli medyan 2–4 gecede kalırken beklenen gece neti belirgin düşer ve yüksek bahisli denemede yakalanma hissedilir (BALANCE §3.4).
  - **Korunanlar:** sokak bahis tavanı kasanın %15'i, gece 12 el / oyun başına 4 el ve IOU tabanı D-27'deki gibidir. Hile yollarının ödemeleri (garanti kazanç çarpanları) oranların %105'e çıkmasıyla oransal aynı kalır; hile hızlı yol olmayı sürdürür (medyan 2), ancak risk/ceza maliyeti anlamlıdır.
- **Uygulama notu:** Değerler `MiniGameDefaults`/`ContentAssetGenerator` sokak tanımları, sokak oturum sabitleri (`HiLoMath.StreetStandardStepHouseEdge`/2 adım tavanı, `HighCardSession.DefaultHouseEdge`, `ShellGameSession.DefaultStreetMultiplier`, `StreetCrapsSession` tam iade varyantı), `StreetNightCalculator` yakalanma tabanları/cezası, `BalanceConfigData.StreetNightStipendCash`/`StreetCaughtStakeLossRatio` ve `StreetNightFlow` gece kapanışında tutulur; üretilen katalog asset'leri (hi_lo/street_craps/shell_game/high_card + ContentCatalog + BalanceConfig) generator kaynağıyla birlikte güncellenir. Ödeme rapor satırının UI'da gösterilmesi bu kararın dışındadır (UI işi; veri `StreetNightReport.NecmiOddJobCash`'tedir, net değişim zaten raporda görünür). `tools/balance/street_sim.py` ile 1.000 koşu (dürüst profil: kasanın %5'i bahis, EV sıralı oyunlar, Hi-Lo 2 adım tavanı; hileli profil: refleks %55, tavan bahis, tüm gece neti cezası; iflas = $500 öncesi gece sonunda kasanın $10 altına düşmesi):

  | Profil | $500'e ulaşma | Medyan | p90 | İflas |
  | --- | --- | --- | --- | --- |
  | Dürüst (D-28 + BAL18-01/03) | %100,0 | **8. gece** | 15. gece | %0,0 |
  | Dürüst (4 el/gece, kademeli $20) | %100,0 | 13. gece | 25. gece | %0,0 |
  | Hileli (BAL18-04 risk/ceza) | %100,0 | **2. gece** | 4. gece | %0,0 |
  | Dürüst (eski oranlar, işsiz) | %7,5 | — (koşullu 17) | — (koşullu 44) | %83,7 |

  Dürüst medyan hedef banda (8–10) oturdu; p90 hedefi (≤13–14) 1 gece sapmayla tutturulamadı (2 adımlı Hi-Lo varyansı; koşulların %86,6'sı 13. geceye kadar ulaşıyor). Hileli medyan D-27'deki ~2. gecede kaldı; BAL18-04 ceza/risk değişikliği hileli gecenin beklenen netini ~$143'ten ~$63'e indirdi. Mekân tarafı: BAL18-05 (Blackjack varsayılanı 6:5), BAL18-06 (Manager MinTier 2) ve BAL18-07/09 (ROI/bar) güncellendi; Bölüm 11 tek-masa örnek gecesi **+$28,43** (D-03 aralığında) korunur, Bölüm 13 tempo baseline'ı BALANCE'da yeni değerlerle not düşülmüştür (T2/T3 kalibrasyonu BAL18-10 açık kararı; sokak ölçümü `street_sim.py`'dedir).

- **Durum notu (D-29):** Sokak perdesi kaldırıldığı için bu karar geçersizdir. Mekân tarafı BAL18 değişiklikleri (BAL18-05 Blackjack 6:5 varsayılanı, BAL18-06 Manager MinTier 2, BAL18-07/09 ROI/bar) `BALANCE.md`'de aynen kalır.

### D-29 — Saf tycoon'a geçiş: sokak perdesi ve oyuncunun kumar oynaması kaldırıldı

- **Tarih:** 2026-12-19. **Karar veren:** proje sahibi.
- **İlgili MASTER.md bölümü / sorun:** MASTER v0.3 oyunu iki rollü kurmuştu: oyuncu 1–5. gecelerde sokakta bizzat (gerekirse hileyle) kumar oynayarak sermaye biriktirir, sonra mekân işletirken de istediği masaya oturabilir. Uygulamada bu iki rol, iki ayrı oyunun yükünü getirdi: sokak ekonomisi üç ayrı kararla (D-26, D-27, D-28) yamandı, hile/refleks mini oyunları ve yakalanma zinciri ayrı bir sahne, ayrı bir girdi sözleşmesi (D-08) ve ayrı bir denge simülasyonu gerektirdi; oyunun asıl vaadi olan mekân yönetimi ise ilk mekâna kadar (medyan 8–10. gece) ertelendi. Ayrıca oyuncunun bizzat kumar oynaması, "oyuncu evin tarafındadır" tasarımcı sorumluluğu ilkesini (Ch. 6) zayıflatıyordu.
- **Karar:** House Edge **saf bir tycoon / yönetim oyunudur.** Oyuncu kumar oynamaz; kumarı tasarlar ve işletir. Kumarhane teması ve mekâna yerleştirilen 9 oyun kalır, ama **yalnız müşterilerin oynadığı eşyalar** olarak.
  - **Çıkanlar:**
    - Street sahnesi ve sokak perdesi (1–5. geceler), sokak gecesi akışı.
    - 4 sokak oyunu (Hi-Lo, street craps/barbut, üç kâğıt, yüksek kart/yazı-tura) ve hile mini oyunları (zamanlama/refleks/tuş dizisi).
    - Yakalanma kuralları ve dayak ara sahnesi.
    - Oyuncunun masaya oturması (oyuncu tarafından oynanan `IMiniGame`/mini oyun oturumları) ve Hi-Lo mikro döngüsü.
    - Balina düellosu ve "özel yüksek bahisli oyunlar" (6 oyunun tamamı).
    - Oyuncu karakterinin **hile becerisi** attribute'u ve ona bağlı ödüller.
    - Kilometre taşı #1 ("Sokakta $500 biriktir") ve #2 ("Sokakta 3 hileyi yakalanmadan yap"); $500 harita eşiği.
    - Ayarlar'daki Cheat/Reflex Assist seçeneği.
    - Sokak ekonomisi kararları: D-26 ve D-28 tümüyle, D-27'nin sokak maddeleri, D-08'in mini oyun klavye maddesi, D-06'nın özel yüksek bahisli oyun maddesi, D-07'nin $500 harita eşiği.
  - **Kalanlar:**
    - 9 mekân oyunu (Hi-Lo masası, barbut, slot, çarkıfelek, rulet, blackjack, crash/Roket, mines, video poker); ev avantajı, RTP kaydırıcısı ve kural seçimi aynen durur (K17, D-09). Olasılık tabloları müşteri simülasyonunu besler.
    - **Mekânda masa/makine hilesi (rigging)** bir mekân yönetimi kararı olarak aynen kalır (MASTER "Hile (rigging)", K18). Kaldırılan sokak hilesiyle karıştırılmaz.
    - Gece döngüsünün 4 fazı (Plan → Gece açılır → Olay kartı → Gece raporu), olay sistemi, ekonomi, ısı/baskın, borç, personel, taşınma, şehir haritası, rakipler, kariyer özeti.
    - Karakter yaratma (D-11), prestij (D-02), Karizma / Sokak Zekası / Soğukkanlılık attribute'ları (yalnız mekân etkileriyle).
  - **Değişenler:**
    - Çekirdek döngü 3 katmandan **2 katmana** iner: gece döngüsü (2–3 dk) + meta döngü (60 gece).
    - USP ve sütun 1: risk masadan mekân kararlarına taşınır (ev avantajı, hile anahtarı, rüşvet, borç, gece krizlerine müdahale).
    - Kilometre taşları yeniden numaralanır (eski #3'ün ödülü oyun açılışına, eski #4–#14 yeni #1–#11'e kayar; eşleme aşağıda).
    - Tempo planı 1. geceden 1. basamakla başlar.
- **Onaylanan 3 alt karar:**
  1. **Gece fazında oyuncu etkileşimi.** Mini oyunların boşalttığı 60–90 sn'lik gece fazı (Faz 2) aktif yönetimle dolar:
     - **Tıklanarak çözülen anlık olaylar:** sorunlu müşteri (sarhoş, kavga, hileci), arızalı makine, polis yaklaşıyor (sivil polis/devriye) vb. Mevcut anlık olay havuzu ve tırmanma kuralı (K41) temel alınır.
     - **Personeli sürükleyerek yönlendirme:** fedaiyi kavgaya, garsonu kuyruğa, teknisyeni arızaya, temizlikçiyi kirliliğe sürükle-bırak ile gönderme.
     - **Gece sırasında canlı yerleştirme/yükseltme:** gece akarken eşya yerleştirme, taşıma, kalite yükseltme ve masa kuralı/RTP değiştirme (bedel ve gider kuralları Plan fazıyla aynıdır).
     Bu üç etkileşim Dalga 1 çekirdeğine girer; anlık olayların "Müdahale edilmezse" sonuçları ve hazırlıkla otomatikleşme (teknisyen, fedai, jeneratör) aynen geçerlidir.
  2. **Başlangıç.** Oyuncu karakterini yarattıktan sonra bir **başlangıç sermayesiyle doğrudan şehir haritasından** başlar ve 1. basamak mekânını (Liman, D-13) seçip satın alır. Harita baştan açıktır. Eski kilometre taşı #3'ün ödülü (unvan: Arka Oda Sahibi + açılış gecesi sahnesi) bu seçimde verilir.
     - **Başlangıç sermayesi: $3.000 (onaylandı, bkz. aşağıdaki "Ek kararlar")**; playtest ince ayarı için deneme aralığı $2.500–3.500 not olarak kalır. Gerekçe (`BALANCE.md` §1, §4, §5, §11, §13): mekân $1.500 + açılıştaki 4 çöp yığını × $30 = $120 + Hi-Lo masası $400 → asgari açılış $2.020; tek masalı gece gideri ~$70 (kira $20 + krupiye $50), D-03 örnek gecesi +$28,43. $3.000 ile oyuncuya ~$980 serbest pay kalır: ikinci masa, boya/tabela ($200) ya da duvar onarımı ($300) arasında ilk anlamlı seçimi yapar ve 2–3 gecelik gider tamponu tutar (P4). Bölüm 13 tempo simülasyonu mekânı zaten "$3.000 hazır kasa" ile alır; bu baseline mekân alımından itibaren sayıldığında 2. basamak ~22. gece, 3. basamak ~36. gece civarına düşer, yani MASTER tempo planının 1–20 / 21–40 / 41–60 hedefleriyle uyumludur.
     - Başlangıç itibar/ısı/güven/kredi notu değerleri (`BALANCE.md` §1) aynen kalır; yalnız `startingCash` ($200 → $3.000) değişir.
  3. **Kara Necmi ve karakter.** Kara Necmi **danışman/ipucu karakteri** olarak kalır: öğretici, gece raporu yorumları ve duyguları (portre ifadeleri), ipuçları ve "Kara Necmi'nin dersi" olayı (artık 1+ basamakta). Sokak rehberliği, IOU borcu ve ufak işleri kalkar. **Karakter yaratma kalır** (D-11); hileye bağlı attribute'lar çıkar: hile becerisi kaldırılır, Soğukkanlılık'tan "bahis limiti" etkisi çıkar (gözdağı ve baskın yönetimi kalır), Sokak Zekası mekân etkileriyle (hileci/polis fark etme, masa hilesinin yakalanma riski) aynen kalır. "Gözü kara" perk'ü mini oyun bahis limiti yerine mekân etkisine çevrilir.
- **Kilometre taşı eşlemesi (eski → yeni):** #1 ve #2 → kaldırıldı · #3 → oyun açılışı (ödül mekân seçiminde) · #4 → #1 · #5 → #2 · #6 → #3 · #7 → #4 · #8 → #5 · #9 → #6 · #10 → #7 · #11 → #8 · #12 → #9 · #13 → #10 · #14 → #11. D-05'teki "6. kilometre taşı" yeni numarayla #3'tür.
- **Etkilenen MASTER.md bölümleri:** Özet; Oyun konsepti (high concept, tür, referanslar, USP, tasarım sütunları, hedef oyuncu, amaçlanan deneyim); Tasarım hedefleri (P2, P3); Çekirdek döngüler; Oyun yapısı ve ilerleme (akış, mekân basamakları, kilometre taşları, tempo planı); Kumar içerikleri kataloğu; Mekan yönetimi ve ekonomi (kaynak tablosu, hile, tefeci); Karakterler ve attribute'lar; Tekrar eden karakterler; Olay sistemi (Kara Necmi'nin dersi, özel yüksek bahisli oyunlar); Dünya, anlatım ve sorumluluk (tasarımcı sorumluluğu); Görsel stil (renk dili); Kod mimarisi (taslak); Kapsam ve takvim; Paper prototype kiti, Kural kâğıdı ve Playtest planı (yalnız "D-29 ile geçersiz" notu); Karar kaydı (K14, K16, K37, K39, K43 durumları).
- **Uygulama notu:** Bu karar yalnız dokümanı değiştirir; kod, sahne ve asset değişikliği ayrı iş paketleridir. Takip edilecekler: `docs/ARCHITECTURE.md` (Street sahnesi, `StreetNightController`/WP9, `StreetState`, `CheatSkill`, `NightMode.Street`, oyuncu `MiniGamePlayerHost`/refleks bileşeni, milestone metrikleri), `docs/BALANCE.md` (`startingCash`, Bölüm 3 sokak fazı, Bölüm 13 tempo baseline'ı yeni başlangıçla yeniden koşulur, Bölüm 16.3 sokak alanları), `docs/ART_REQUESTS.md` (sokak/dayak/hile görselleri), kayıt şeması (sokak modundaki eski kayıtların göçü). Müşteri simülasyonunun kullandığı oturum/odds modelleri (`IGameOddsModel`, bot politikası) korunur; yalnız oyuncu tarafı oturum barındırma ve sokak/refleks katmanı kaldırılır.
- **Ek kararlar (2026-12-19, proje sahibi):**
  1. **Başlangıç sermayesi $3.000 onaylandı.** Artık öneri değildir; yukarıdaki $2.500–3.500 deneme aralığı yalnız playtest ince ayarı içindir. `BALANCE.md` güncellemesi (`startingCash`, Bölüm 13 tempo baseline'ının yeni başlangıçla yeniden koşulması) **ayrı pakettir** (takip işi: `docs/MODULES.md` M05).
  2. **Eski kayıtlar taşınır (silinmez).** Kayıt şeması **v2 → v3** migrasyonu yazılır; desen `Assets/_Project/Scripts/Core/SaveFileStore.cs` içindeki mevcut `Migrate1To2`'dir (`RegisterMigration(2, Migrate2To3)`). Kurallar:
     - Sokak verileri silinir/varsayılana döner: `StreetState`, `PlayerState.CheatSkill`, sokak kariyer sayaçları (`SuccessfulStreetCheats`, `StreetTimesCaught`), Kara Necmi IOU borçları (`DebtSource.IOU`) ve kaldırılan kilometre taşlarının (#1 sokakta $500, #2 sokakta 3 hile) ilerleme kayıtları.
     - **Mekânı olan kayıt** (`ActiveVenueInstanceId` dolu) kaldığı yerden devam eder; gece sayacı (`NightNumber`) **korunur**; yalnız kilometre taşı kimlikleri yeni numaralamaya eşlenir.
     - **Hâlâ sokak aşamasındaki kayıt** (mekân yok) **$3.000 nakitle şehir haritasından** başlar (`CurrentMode = Venue` öncesi harita akışı; harita kilidi yoktur) ve gece sayacı (`NightNumber`) **1'e döner**: oyuncu sıfırdan başlamış sayılır.
     - Uygulama ayrıntısı ve kabul kriteri `docs/MODULES.md` M01'dedir.
  3. **"Polis devriyesi yaklaşıyor" ayrı anlık olay sorusu ertelendi** — açık sorudur. Karar verilene kadar karar 1'deki "polis yaklaşıyor (sivil polis/devriye)" maddesi yalnız mevcut "sivil polis fark edildi" anlık olayı (`instant_plainclothes_officer_spotted`, `IncidentKind.UndercoverSpotted`) ile karşılanır; yeni devriye olayı, görseli ve dengesi iş paketine alınmaz.
- **Durum notu (D-30, 2026-12-20):** (1) Alt karar 3'teki "Gözü kara perk'ü mekân etkisine çevrilir" maddesi geçersizdir; `perk_daredevil` kaldırılır (D-30, Perk). (2) Alt karar 2'nin gerekçesindeki "açılıştaki 4 çöp yığını × $30 = $120" kalemi geçersizdir: çöp temizleme oyun içi akıştan kalktı (D-30 A); $3.000 başlangıç sermayesinin yeniden doğrulanması M05'tedir. (3) "Oyuncu seçtiği mekânı temizler" ifadesi (MASTER Akış 3) ilk-giriş ara sahnesiyle değişti.

### D-30 — Oynanış revizyonu (r19): otomatik ilk tadilat, ücretsiz çırak, 1. basamakta 2 oyun, yönlendirmeli ilk gece, ızgara tabanlı mekân görseli, arayüz tasarım sistemi

- **Tarih:** 2026-12-20 (aynı gün **Ek kararlar 1–12**: aşağıda "Ek kararlar"). **Karar veren:** proje sahibi (r19 elle oynanış geri bildiriminden sonra; kaynak ve ham bulgular `docs/qa/PLAYTEST_NOTES_r19.md`, `PT19-01…11`).
- **İlgili MASTER.md bölümü / sorun:** D-29 sonrası ilk elle oynanışta (`feature/m01-tycoon-gecis` @ `e6fbd4e`) oyun tatmin etmedi: mekân alınınca oyuncu çöp yığınlarıyla ve personel/masa/krupiye yönetimiyle başbaşa kaldı, para harcayıp geceyi açamaz hâle geldi ("NOT READY · Assign a dealer first", PT19-10); mekân ve arayüz görselleri tutarsız ve kalitesiz bulundu (PT19-05/06/07); perk listesinde kumarla ilgili bir seçenek kaldı (PT19-01). Proje sahibinin hedefi **her modülü kusursuz tamamlamaktır**; bu karar plana zaman baskısı dili değil, bağımlılık sırası, zorluk ve kullanıcı girdisi ekler (bkz. `docs/MODULES.md`).
- **Karar (özet):** A) ilk girişte otomatik tadilat/temizlik, çöp mekaniği kalkar · B) ilk mekânla ücretsiz çırak krupiye · C) 1. basamakta yalnız 2 oyun · D) yönlendirmeli ilk gece ve soft-lock'un imkânsızlığı · E) ızgara parçalarından kurulan, nesne sınıfları baştan tasarlanmış mekân görsel sistemi (iki aşamalı) · F) ortak arayüz tasarım sistemi · Perk: `perk_daredevil` kaldırılır · **Ek kararlar 1–12** (2D chibi onayı, arayüz tonu A, mekânda figür/avatar yok, ikinci oyun barbut, ara sahne 2./3. basamakta, Done düzeltmesi, Kenney Furniture Kit adayı [Ek 10 ile bırakıldı], playtest durumları, kapanan sorular, **duvar/zemin Aşama 1 kararları (Ek 10), sıra değişikliği (Ek 11), nesne üretimi (Ek 12)**).

#### A — İlk girişte otomatik tadilat (çöp temizleme mekaniği kalkar)

- **Karar:** Çöp temizleme (çöp yığını, yığın başına temizlik maliyeti, "N piles to clean" hazırlık koşulu, çöpün altındaki karelerin kilidi) **oyun içi akıştan kalkar**. Mekân satın alınınca bir kez **kısa bir ara sahne** oynar (işçiler, toz, öncesi-sonrası) ve oyun **temiz bir odayla** başlar. Mekân yükseltmeleri (duvar onarımı, zemin döşeme, elektrik, su, boya-tabela) **satın alma olarak kalır** (MASTER "Harap başlangıç" tablosunun çöp dışındaki satırları).
- **Kapsam sınırı:** Kaldırılan şey yalnız açılıştaki çöp yığınları ve temizlik koşuludur. Gece içi "Kirlilik" anlık olayı ve temizlikçi personeli (MASTER Olay sistemi, Personel) bu karardan etkilenmez.
- **Gerekçe:** Facebook tarzı oyunlarda ilk giriş akışı oyuncuyu hemen oyuna sokar; çöp temizliği öğretici değeri olmayan, yalnız engel olan bir adımdı (PT19-02, kare: "4 piles to clean" çipi gece açılışını bloklayan koşullardan biri).
- **Açık sorular:** (1) ~~2. ve 3. basamak mekânlara da aynı ilk-giriş ara sahnesi uygulanacak mı?~~ **Kapandı (Ek 5): evet, kısa** (MASTER'da 2. basamak "yarı harap", 3. basamak "temiz" idi; ara sahne, mekânın tadilat öncesi/sonrası görünümünü birlikte gösterir). (2) Tadilat bedeli mekân fiyatına dahil mi, ayrıca düşülür mü? **Öneri: dahil** (D-29'daki $120 çöp kalemi kalkar); `docs/BALANCE.md` §1/§11 yeniden hesabı M05'tedir. (3) İlk-giriş sonrası duvar/zemin başlangıç yüzey durumu (hasarlı mı sade mi): Aşama 1 dilimi **temiz ve sade** başlar (Ek 10); hasarlı/boyalı/sağlam varyantlar M13 devam spesifikasyonunda belirlenir.
- **Etkilenen bölümler:** MASTER: Özet, Akış (3), Harap başlangıç, Kilometre taşları (#1), Tempo planı, Kapsam/Dalga 1, K46. Kod izi (silinecek/sadeleşecek): `Venue.InitialTrashPileCount`, `Renovation.IsPerTrashPile`, `PlanPanelController` "pile(s) to clean" ve `CleanTrashButton`, hazırlık sonucunda `TrashPileCount`, `ItemPlacementView.BlockedByTrash`, `itm_trash_pile_v1/v2_a`, `AutoPlaySmokeDriver`'daki `CleanTrash` eylemi, `NecmiTutorial` temizlik adımı. Modül: M15 (kaldırma + ara sahne), M04 (tadilat satın alımları), M05 (denge), M09 (kilometre taşı), M08 (öğretici metinleri).

#### B — Ücretsiz çırak krupiye

- **Karar:** İlk mekânla birlikte oyuncuya **deneyimsiz, ucuz bir çırak krupiye** gelir; daha iyi personel sonradan işe alınır (MASTER "Personel" aday kartı akışı aynen). Çırak, "Assign a dealer first" kilitlenmesinin (PT19-10) kök nedenini ortadan kaldırır.
- **Gerekçe:** PT19-08: küçük mekânı başta ücretli personel olmadan işletmek ya da tecrübesiz/ucuz eleman almak istendi. Çırak ikisini birleştirir: oyuncu geceyi hemen açabilir, personel kararı ise sonraya kalır.
- **Önerilen değerler (kesinleşmesi M05'te, `BALANCE.md`):** işe alım bedeli yok; Yetenek 1; maaş krupiye aralığının ($30–65) altında; gizli özellik "Dürüst" (öğretici güvenli kalsın). D-03 gece ekonomisi ($20–60 net) ve D-27'deki "yeni personelin ilk 2 gecesi hırsızlıktan muaf" kuralıyla birlikte yeniden doğrulanır.
- **Etkilenen bölümler:** MASTER: Personel (krupiye satırı ve çırak notu), Kilometre taşları (#2 "İlk personelini işe al" yeniden düşünülür), Tempo planı. Modül: M15 (verilme ve ilk-gece atama adımı), M05 (maaş), M07 (çırak görünümü), M09 (kilometre taşı).

#### C — 1. basamakta yalnız 2 oyun

- **Karar:** 1. basamakta yalnız **2 oyun** açıktır: **Hi-Lo masası** ve **barbut** (ikinci oyun; Ek 4 ile kesinleşti). **Slot makinesi ve çarkıfelek 2. basamağa** (`MinTier` = 2) alınır. Diğer oyunların basamakları değişmez (rulet, blackjack, crash, mines: 2; video poker: 3).
- **Gerekçe (PT19-09):** Giriş seviyesi sadeleşir; "ilk hâli bitik mekânda her şey sıfırdan" hissi korunur ve oyuncuya basamak atlamak için somut bir ödül verilir.
- **İkinci oyun: Barbut (`streetCrapsTable`, $1.200) — karar verildi (Ek 4).** `BALANCE.md` verisine göre (§4 ve BAL18-07 ROI notu): Barbut $1.200, kapasite 6, krupiye ister (Hi-Lo ile aynı kavram: tek bir öğretim adımı), geri ödeme ~6,5–7,1 gece; Çarkıfelek $2.200, kapasite 4, krupiye istemeyen makine, geri ödeme ~6,0 gece (başlangıçta fiyatı fazla yüksek); Slot $1.000 ama zaten 2. basamağa alınıyor. Not: başlangıçta mekândan sonra kalan $1.500, Hi-Lo ($400) + Barbut ($1.200) = $1.600'ü karşılamaz; bu **bilinçli bir ilk karardır** (ikisi başlangıçta birlikte alınamaz; barbut ilk büyüme adımıdır) ve M05 simülasyonuyla doğrulanır (Ek 4). Fiyat $1.200 olarak kalır (BAL18-07'de $300'dan $1.200'e çıkarılmıştı); "ucuz" ifadesi "basit" olarak okunur.
- **Not:** Daha sonra başka basit/ucuz oyunlar da eklenebilir (`docs/BACKLOG.md`).
- **D-21 ile ilişki:** D-21 "dalga listesi basamak tablosuna üstündür" der. Bu karar açıkça **basamak kapısı kararıdır** ve sonradan verildiği için slot/çarkıfelek için geçerlidir; dalga listesi (üretim sırası) değişmez.
- **Etkilenen bölümler:** MASTER: Mekan basamakları (1. ve 2. basamak "Açılanlar"), Mekan oyunları tablosu ("Basamak" sütunu), Eşya kataloğu notu. `BALANCE.md` §4 "En erken" sütunu, `ItemCatalogDefaults`/oyun SO'larında `MinTier`. Modül: M05 (basamak kapısı, denge), M04 (katalog filtresi).

#### D — Yönlendirmeli ilk gece ve soft-lock'un imkânsızlığı

- **Karar:** **İlk gece açılana kadar harcamalar kısıtlanır**; oyun sırayla zorunlu adımlar verir: **masa → krupiye (çırak ataması) → "Geceyi Aç"**. "Geceyi Aç" pasifse **nedenini ve ne yapılacağını** gösterir (tek tıkla ilgili adıma götürür). **Para harcayıp kilitlenme (soft-lock) imkânsız olmalıdır.**
- **İnvaryant (test edilebilir):** İlk gece açılana kadar ulaşılabilen her oyun durumunda, nakitle karşılanabilen bir eylem dizisi geceyi açar. Bu EditMode'da tarama testiyle (olası harcama dizileri → "Geceyi Aç" erişilebilir mi) doğrulanır.
- **Önerilen mekanizma:** (1) *Birincil:* kısıtlı harcama — öğretici adımları dışındaki sekmeler ("Rooms/Renovate/Decor/Staff/…" harcamaları) ilk gece açılana kadar kilitli ya da bir "açılış rezervi"ni (kalan zorunlu adımların maliyeti + bir gecelik gider) bozamaz; kilitli düğme nedenini yazar. (2) *İkincil — kurtarma yolu:* mevcut sistem incelendi: **eşya satışı** (`BuildManager.TrySellItem`, değerin %50'si, `DebtCalculator.ItemSaleRatio`), **banka kredisi** (mekân değerinin %50'si, `VenueValueForBankRatio`, asgari kredi notu 30) ve **tefeci** (D-29 ile Kara Necmi IOU borcu kalktı). Ek güvenlik olarak M15 spesifikasyonu önce bankanın ilk gece penceresinde gerçekten kullanılabildiğini doğrular (mekân değeri $1.500 → ~$750 limit); kullanılamıyorsa **tek seferlik, faizsiz "açılış avansı"** önerilir. Karar M15 spesifikasyonunda verilir; bu karar yalnız "kurtarma yolu olmalı" ilkesini kayda geçirir.
- **Gerekçe:** PT19-10 (kare: nakit $450, "NOT READY · Assign a dealer first", görevler tamamlanamıyor) — oyuncu geceyi nasıl açacağını bulamadı.
- **Etkilenen bölümler:** MASTER: Çekirdek döngüler (Faz 1), Amaçlanan oyuncu deneyimi, Başarısızlık/Para-borç, Tempo planı (1–20 gece satırı), Kilometre taşları. `NecmiTutorial` adımları (M08'den M15'e). Modül: M15 (asıl iş), M08 (Necmi metinleri), M10 (pasif düğme nedeni UI'ı), M09 (borç yolları).

#### E — Izgara tabanlı mekân görsel sistemi (CarTown / Baking Life tarzı)

- **Karar:** Duvar ve zemin **ızgara parçalarından** oluşur; **tek ortak geometri** (aynı parça boyutu ve izometrik açı) kullanılır. Oyuncu nesneleri serbestçe yerleştirir. **Nano Banana yalnız yüzey dokusu** (ahşap, tuğla, halı, duvar kâğıdı vb.) üretir; bir **script dokuları kusursuz kalıplı parçalara dönüştürür** (kenarlar kesintisiz birleşir, ortak gölge/ışık). Aynı parça seti farklı dokularla 3 basamağı kapsar. **Güncelleme (Ek 10):** parçalar kendi kutu-geometri kitimizle saf 2D betikle üretilir; kapsam, kolonsuz katmanlı duvar, tek sabit duvar yüksekliği ve seçilebilir stil Ek 10'da yazılıdır.
- **Gerekçe (PT19-05, PT19-07):** Mevcut mekân tek tek üretilmiş sprite'lara dayanıyor: `VenueWallMetrics.cs` 18 duvar sprite'ı için ayrı içerik genişliği, yüz yüksekliği ve taban eğimi tablosu tutuyor; `VenueRoomRenderer.cs` zemin türü başına ayrı ölçek sabitleri kullanıyor (0,1262 / 0,1432 / 0,1397 / 0,126); `ItemPlacementView.cs` eşya boyutuna göre ayrı ölçekler (1,0 / 1,38 / 1,70) uyguluyor. Yani parçalar ortak bir geometriye değil, ölçüme bağlı: bu, "duvarlar birbirinden farklı, zemin alakasız" bulgusunun kod karşılığıdır.
- **Beş nesne sınıfı başından tasarlanır** (her sınıf için geometri, sıralama ve kabul M13 spesifikasyonunda yazılır):

  | # | Sınıf | Tanım | Geometri / sıralama (mevcut koddan) |
  | --- | --- | --- | --- |
  | 1 | **Zemin parçaları** | Oda ızgarasındaki her hücreye 1 parça; kesintisiz birleşen 2:1 elmas | 1 hücre = 1,0 × 0,5 wu = 128 × 64 px elmas; sıralama `VenueSorting.FloorOrder (−1500) + (gx + gy)` |
  | 2 | **Duvar parçaları (sol/sağ yüz)** | Odanın iki arka kenarındaki duvar; sol (kuzey-batı) ve sağ (kuzey-doğu) yüz ayrı parçadır | 1 hücre kenarı ekranda 0,5 wu yatay × 0,25 wu dikey (2:1, eğim 0,5); duvar yüksekliği şu an iki ayrı sabitte (aşağıya bakın); sıralama `VenueSorting.WallOrder(gx + gy) = −1000 + 10·(gx+gy) − 6` (ilk sıra eşyaların arkasında) |
  | 3 | **Zemin üstünde duran nesneler** | Masa, makine, koltuk vb.; **ayak izi hücreleri** (w × h) + **derinlik sıralaması** | Sprite merkezi footprint merkezinde (`FootprintCenterToWorld`); sıralama footprint'in en ön köşe hücresinden: `GetSortingOrder = 10·(farX + farY) + DiagonalTieBreak`; D-25 döndürme eşlemesi (0°/180° = A, 90°/270° = A flipX, W↔D takası) |
  | 4 | **Duvarda duran nesneler** | Tablo, raf, pencere, kapı, saat, kamera, neon tabela vb.; **duvar yüzü + slot**, **sol/sağ yüz varyantı** | Zemin ayak izi yoktur; duvar hücresi + yükseklik slotu ile adreslenir; sıralama `WallOrder + küçük ofset` (duvarın önünde, ilk sıra zemin nesnelerinin arkasında); sol/sağ yüz eğimi ±0,5 olduğundan sağ yüz, sol yüzün yatay aynası olarak üretilir (D-25'in «A + flipX» ilkesi); ışık/gölge yönü ortak kurala bağlanır. Mevcut `VenueOpeningKind` (kapı/pencere/kasa kapısı/gizli geçit) bu sınıfın **yapısal açıklık** alt türüdür; oyuncunun taşıyıp taşıyamayacağı M13'te karara bağlanır |
  | 5 | **Zemin üstünde duran karakterler** | Müşteri, personel (ve varsa oyuncu avatarı) | **Ayak çapası** sprite'ın alt-ortasıdır (`CustomerView.FootBottomFraction` = 0,10; görünür yükseklik 0,75); yürürken `VenueSorting.WalkingOrder(footY)` (diyagonal = −2·footY / 0,5, ×10, +3), otururken masa footprint'ine göre `PersonOrder`; kabul: karakter bir nesnenin önünden/arkasından geçerken doğru sırada çizilir, hücre sınırında sıçrama olmaz |

- **Geometri sabitleri (tek kaynak; spesifikasyon bunlara dayanır, yeni sabit uydurulmaz):**

  | Sabit | Değer | Kaynak (ana kod, salt-okunur incelendi) |
  | --- | --- | --- |
  | Hücre boyutu (dünya) | X = 1,0 · Y = 0,5 | `Assets/_Project/Scripts/Simulation/BuildIsometricGridMath.cs` (`IsometricGridMath.CellSizeX/Y`) |
  | Hücre (piksel) / PPU | 128 × 64 px · PPU 128 (2:1 dimetrik; `tile_px / cellSize.x = PPU`) | aynı dosya (`TilePixelWidth/Height`, `PixelsPerUnit`) |
  | Izgara → dünya | `worldX = (x − y)·0,5`, `worldY = −(x + y)·0,25` | aynı dosya (`GridCellCenterToWorld`, Unity Isometric Grid ile bire bir) |
  | Footprint merkezi | `((gx + (w−1)/2) − (gy + (h−1)/2))·0,5`, `−(… + …)·0,25` | aynı dosya (`FootprintCenterToWorld`, `RoomFootprintCenterToWorld`) |
  | Sıralama | köşe diyagonali × 10 (`SortingOrderPerDiagonal`), aynı diyagonalde `DiagonalTieBreak` | aynı dosya (`GetSortingOrder`) |
  | Katman tabanları | Background −2000 · Floor −1500 · WorldBase −1000 · UiCanvas 1000; `WallOrder`, `ItemOrder`, `PersonOrder`, `WalkingOrder`, `BalloonOrder` (+6) | `Scripts/Simulation/VenueCrowdPlanner.cs` (`VenueSorting`) |
  | Duvar yüksekliği | `WallRenderHeight` = 1,85 wu (panel çizimi, 1024 px tuval) **ve** `WallHeightWorld` = 1,9 wu (yerleşim sınırı) — iki ayrı sabit | `Scripts/Simulation/VenueWallMetrics.cs`, `Scripts/Simulation/VenueLayoutDefaults.cs` |
  | Mevcut tuval boyutları | Eşya 512 × 512 (PPU 128), zemin 1024 × 512, duvar/kapı/pencere 1024 × 1024, karakter 768 × 1024 | `Art/Generated` dosya başlıkları; `Scripts/Editor/ItemSpriteImportPostprocessor.cs` |
  | Oda boyutları | Ana salon 10 × 8, paravan 5 × 4, tuvalet 4 × 4, bar 6 × 5, slot salonu 8 × 8, kasa 5 × 5, gizli giriş 4 × 4, VIP 6 × 6, sahne 8 × 6 | `Scripts/Simulation/VenueLayoutDefaults.cs` (`CanonicalSize`) |

- **İki aşamalı yol (proje sahibinin ek kararı):**
  - **Aşama 1 — kendi kitimiz, düz renkli yer tutucu (Ek 10 ile yeniden yazıldı):** Harici paket kullanılmaz (Kenney bırakıldı). Önce **kendi basit kutu-geometri kitimizle, saf 2D betikle (Pillow)** yalnız **iki arka duvar + ızgara zemin, tek dikdörtgen oda** kurulur; duvar katmanlıdır (kalın kapak, yüz, lambri, süpürgelik) ama **düz renklidir**; ızgara sistemi, beş nesne sınıfı ve yerleştirme bu kitle çalışır hâle getirilir. Kalan Aşama 1 parçaları (çoklu oda, bölme/alçak kesit duvar, duvar nesnesi slotları, cam çift kapı, kapı boşluğu, harap varyantlar, stil seçimi arayüzü) **M13 devam**'dadır (Ek 10, Ek 11).
  - **Aşama 2 — yüzey dokuları ve neon:** Sistem oturunca **aynı parça geometrisi korunarak** yüzey dokuları (Nano Banana dokusu + parça dönüştürme betiği) ve neon şerit eklenir; stil kayıtları (Ek 10 h) dokuyla genişler.
  - **Gerekçe:** Geometri sabitleri tek yerde (yukarıdaki tablo ve kod) tutulur; stil değişince yalnız renk/doku değişir, kod ve yerleştirme aynı kalır. Böylece sistem, doku üretimini beklemeden denenir ve doğrulanır.
  - **Kapandı (Ek 10): paket geometrisi–ızgara uyumu sorusu.** Harici paket kullanılmadığı için sorun yoktur: kit, koddaki ızgara sabitlerine (128 × 64 px, PPU 128, 2:1) göre üretilir; ızgara değişmez.
  - **Lisans ve atıf:** Kit kendi üretimimiz olduğu için Aşama 1'de paket lisansı/atıf görevi yoktur; Aşama 2'de Nano Banana yüzey dokuları D-24 lisans/`CREDITS.md` kuralına ve yapay zekâ kullanımı bildirimine tabidir.
- **D-24 / D-25 ile ilişkisi (neyi değiştirir):** D-25'in "oyundaki tüm görseller Nano Banana 3 ile" maddesi **oda yüzeyleri için doku-yalnız şekline daralır**; eşyalar ve karakterler için D-25 aynen geçerlidir (Nano Banana, 2 yön + flipX). D-25'in 2 yön/flipX mantığı duvarda duran nesnelere (sol/sağ yüz) ve karakterlere genişletilir; D-25'in "3D render yalnız kılavuz" maddesi etkilenmez. D-24'ün "eşya Blender render" maddesi zaten D-25 ile geçersizdi; D-24'ün lisans/`CREDITS.md` kuralı aynen geçer. Mevcut `rom_wall_*`/`rom_floor_*` sprite'ları ve `VenueWallMetrics` ölçüm tablosu Aşama 1 kabulüne kadar yer tutucudur; sonra ayrı temizlik paketiyle kaldırılır.
- **Etkilenen bölümler:** MASTER: Görsel stil ("Odalar", "Sanat kaynağı"), Yerleştirme (oda + ızgara), Dekor temaları. Modül: M13 (yeni), M04 (yerleştirme mantığı ve tadilat durumları), M12 (kalite kapısı ve ışık; oda/eşya normalizasyonu M13'e taşındı), M07 (karakter çapası), M11b (arka ¾ görünüş: karakter sınıfı spesifikasyonuna uyar).

#### F — Arayüz tasarım sistemi

- **Karar:** HUD, paneller ve ikonlar için **önce ortak tasarım ilkeleri** (çerçeve/9-slice, ikon boyutu ve ızgarası, renk, yazı, boşluk), **sonra üretim**. Kırpılmış/kaymış mevcut arayüz görselleri bu sisteme göre yeniden yapılır. **İlkeler proje sahibiyle birlikte belirlenir** (referans toplama gerekir); arayüz tasarımı yapay zekâya tek başına bırakılmaz.
- **Gerekçe (PT19-06):** Mevcut arayüz görselleri tutarsız: `Assets/_Project/Art` ve `Resources` altında UI/ikon dosyaları aynı sistemden gelmiyor (boyut envanteri `docs/art/UI_DESIGN_PRINCIPLES.md`'de; örn. ikon benzeri dosyalar beş ayrı ailede ve 64, 68–128, 112–256, 256 px gibi farklı boyutlarda; PLAN paneli `Generated/ui_plan_*` 17 dosya 8 farklı boyutta).
- **İkon kaynağı:** `docs/ASSET_SOURCES.md`'deki lisanslı setler önce değerlendirilir: **game-icons.net** (CC BY 3.0, yazar bazlı atıf; projede HUD için zaten Lorc/Delapouite vb. 32 ikon kullanılıyor, `CREDITS.md`), **Iconify** (set bazlı lisans; MIT/Apache/CC0 setler filtrelenir), **Kenney UI** (CC0). Tek bir set/stil ailesi tercih edilir; karar ilkeler belirlendikten sonra.
- **Etkilenen bölümler:** MASTER: Görsel stil (arayüz paragrafı). Modül: M14 (yeni: ilkeler + üretim), M10 (uygulama, erişilebilirlik, 1920×1080 / 1280×720 kırpılmama), D-17 (font) aynen geçerli.

#### Perk — `perk_daredevil` kaldırılır

- **Karar:** Kumarla ilgili perk(ler) şimdilik kaldırılır. Kod incelemesine göre 6 perkten yalnız **`perk_daredevil` ("Gözü kara": mini oyunlarda bahis limiti iki katı)** kumarla ilgilidir; **diğer 5 perk kalır** (`perk_bargain_hunter`, `perk_handyman`, `perk_police_friend`, `perk_sweet_talker`, `perk_accountant_mind`). Yerine yeni bir perk konması **açık sorudur** (sonra karar verilir). Kodlanması ayrı fix paketinde yürütülüyor; bu belge yalnız kararı kaydeder.
- **Gerekçe:** PT19-01; D-29'un "oyuncu kumar oynamaz" ilkesi.
- **Etkilenen bölümler:** MASTER: Karakterler → Yetenek kartları (örnek listesi 6 → 5). D-29 alt karar 3'ün "Gözü kara mekân etkisine çevrilir" maddesi geçersiz. M02 kabul kriteri güncellendi.

#### Gözlüklü karakter — kapandı (Ek 3)

- Ekran görüntüsündeki gözlüklü, siyah takım elbiseli karakter (PT19-04) **dekor "ambient" güvenlik figürüydü** (`chr_staff_security_0N`, `VenueCrowdPlanner.BuildAmbientAssignments`); gerçek personel de oyuncu avatarı da değildi. Figür kaldırıldı; oyuncunun mekânda görünmesi ertelendi (Ek 3, `docs/BACKLOG.md`).

#### Ek kararlar (2026-12-20, proje sahibi onayı)

D-30'un A–F önerilerinin onayı ve ek yönlendirmeler. Aşağıdaki maddeler yukarıdaki bölümlerle çelişirse **bu bölüm geçerlidir**. Proje sahibi ayrıca zaman uyarısı istemediğini, amacın her modülü kusursuz tamamlamak olduğunu ve zor/zaman alan kısımların (örn. asset üretimi) açıkça belirtilmesini istediğini bildirdi; `docs/MODULES.md` bu dilde yazılıdır.

1. **Görsel yön: 2D chibi sprite onaylandı.** 3D'ye geçiş (hibrit), piksel sanat ve gerçek 3D alternatifleri değerlendirilip elendi. Gerekçe: mevcut sorun **stilde değil tutarlılıktadır** (ortak geometri, ortak ışık, ortak arayüz sistemi: D-30 E ve F bunu çözer); oyun içi karakterler ekranın yaklaşık 1/20'si boyundadır (MASTER "Görsel stil") ve 3D'ye geçmek modül planını (M07 karakterleri, M11b'nin 16 arka ¾ sprite'ı, M12 normalizasyonu, M13 ızgarası, D-25'in 2 yön + flipX mantığı) çöpe atar. MASTER "Görsel stil" ve D-30 E bununla tutarlıdır. İstisna yoktur: mimari parçalar için düşünülen 3D-render-ile-2D-PNG yolu (Ek 7) Ek 10 ile bırakıldı; her şey 2D'dir.
2. **Arayüz tonu: A (parlak, sade, okunaklı sosyal oyun stili).** Referanslar CarTown, CityVille ve Game Dev Tycoon arayüzleridir: iri, yuvarlak köşeli, renkli düğmeler; büyük ikonlar; üstte sayaçlar; altta kategori çubuğu; pencerelerde tek belirgin renkli ana buton. `docs/art/UI_DESIGN_PRINCIPLES.md` ilgili soruları (ton, köşe dili) bu yönde **yanıtlanmış** olarak işler; ölçülebilir değerler (hex, px, 9-slice) hâlâ M14 Kapı 1'indedir (D-30 F: ilkeler proje sahibiyle belirlenir). **Proje sahibi daha önce üretilen arayüzleri beğenmediğini belirtti; bu nedenle M14'ün insan kapısına şu kural eklenir:** toplu üretimden önce **tek bir örnek sayfa** (düğme, panel çerçevesi, HUD çubuğu, ikon örnekleri) hazırlanır ve proje sahibi onaylamadan **hiçbir ekran toplu yeniden üretilmez**.
3. **Mekânda dekor güvenlik figürü ve oyuncu avatarı şimdilik yok.** Ekran görüntüsündeki gözlüklü, siyah takım elbiseli karakter (PT19-04) **dekor "ambient" güvenlik figürüydü** (`chr_staff_security_0N`, `VenueCrowdPlanner.BuildAmbientAssignments`); gerçek personel de oyuncu da değildi. Figür **kaldırıldı** (PT19-04, `fix/m01-playtest-r19` dalında; Unity doğrulaması bekliyor). Oyuncunun kendi karakterinin mekânda görünmesi **ertelendi** (`docs/BACKLOG.md`); M15 kapsamında yoktur. Not: "Güvenlik / fedai" personel **rolü** ve oyun etkisi bu karardan etkilenmez; kaldırılan yalnız işe alınmamış dekor figürüdür. D-30'daki "Gözlüklü karakter — araştırılıyor" notu kapatıldı. **Açık küçük soru:** plan (inşa) fazında tek bir ambient misafir figürü kalsın mı? Varsayılan: **kalsın** (mekân boş görünmesin); proje sahibi aksini söylerse kaldırılır.
4. **1. basamağın ikinci oyunu: barbut** (`streetCrapsTable`, $1.200). Hi-Lo ($400) + barbut ($1.200) = $1.600, mekân sonrası kalan $1.500'ü aşar; yani **ikisi başlangıçta birlikte alınamaz**. Bu **bilinçli bir ilk karardır** (barbut ilk büyüme adımıdır: başlangıç parasıyla Hi-Lo alınır, barbut sonradan alınır). M05'e "doğrula" maddesi eklendi: simülasyonla bu akışın ilk gecelerde tıkanmadığı ve D-03 aralığını bozmadığı doğrulanır. Çarkıfelek ve slot makinesi **2. basamakta** (D-30 C ile tutarlı). Daha sonra başka basit/ucuz oyunlar eklenebilir (BACKLOG). D-30 C'deki "ucuz = fiyat mı basitlik mi" sorusu bununla kapanır (barbut, fiyatı $1.200 olarak kalır; sayısal yeniden ayar M05'tedir).
5. **İlk giriş ara sahnesi 2. ve 3. basamak mekânlarda da oynar (kısa).** D-30 A açık sorusu (1) kapandı; M15 buna göre yazıldı (süre/atlanabilirlik M15 spesifikasyonunda).
6. **"Done (Exit build)" sonrası BUILD MODE kurdelesi ve alt eylem çubuğu birlikte kapanır** (PT19-03). Kök neden: `PlanPanelController.OnDoneRequested` yalnız yerleştirmeyi iptal ediyordu, çubuğu kapatan yol yoktu. Düzeltme `fix/m01-playtest-r19` dalında (`68b5da6`); Unity doğrulaması bekliyor.
7. **[Ek 10 ile geçersiz: Kenney bırakıldı; tarihî kayıt olarak durur.] Kenney Furniture Kit (CC0, 3D modeller) — duvar/zemin Aşama 1 için ADAY; karar henüz verilmedi.** Fikir: parçalar Blender'da bizim 2:1 ızgaramıza göre düz renkli 2D PNG'ye render edilir; **oyun 2D kalır**, 3D yalnız "stüdyo maketi"dir. Yalnız **mimari parçalar** (duvar, zemin, kapı, pencere, köşe) için; mobilya, oyun eşyaları ve karakterler Nano Banana'da kalır (D-25). **Bir proof-of-concept yürütülüyor** (Blender render + mevcut mekânla yan yana karşılaştırma); sonuç proje sahibinin onayına sunulur ve karar o zaman yazılır. Alternatif yol: parçaları koddan çizmek (paralelkenar + Nano Banana dokusu), kapı/pencere gibi ayrıntılar için Kenney. Lisans: CC0 (paket sayfasında ve zip içindeki `License.txt`'te doğrulandı), atıf zorunlu değil ama `CREDITS.md`'ye yine yazılır. **Buggy Studio paketinin lisansı doğrulanamadı**; yedek olarak tutulur ve kullanılmadan önce yazardan teyit edilir. Etki: D-25'in "Blender 3D render'ları oyunda kullanılmaz" ifadesi **mimari parçalar için** değişir (render → 2D PNG, aday); karar kesinleşene kadar M13 ve D-30 E "PoC sonrası karar" olarak okunur, paket adı "Kenney (aday)" yazılır.
8. **r19 oynanış notlarının durumu** (`docs/qa/PLAYTEST_NOTES_r19.md`): PT19-01 (perk), PT19-03 (Done) ve PT19-04 (güvenlik figürü) **fix dalında, Unity doğrulaması bekliyor** (dal `fix/m01-playtest-r19`, commit'ler `ee9c983`, `68b5da6`, `51cb6d2`); PT19-04'ün karakter sorusu kapandı (Ek 3). **M01-QA2-01** (2 PlayMode kapat-düğmesi testi): kök neden **kanıtlanamadı**; ana hipotez `FocusNavigator.TrapBackground`'ın kapat düğmesini `interactable=false` bırakmasıdır (**kanıtsız hipotez**); Unity'de eklenen tanı mesajı ile netleşecek. MODULES M01 buna göre yazıldı.
9. **Cevaplanan açık sorular kapatıldı:** ara sahne 2./3. basamak (Ek 5), ikinci oyun (Ek 4), gözlüklü karakter (Ek 3). Yeni açık soru: plan fazında ambient misafir (Ek 3). `docs/BACKLOG.md` ve `docs/MODULES.md` "Açık sorular" listeleri buna göre güncellendi.
10. **Duvar/zemin Aşama 1 kararları (proje sahibi, konsept görseli `docs/art/concept/venue_concept_r19.png` ve Kenney denemesini inceledikten sonra).** **Konsept görsel yalnız bir ÖRNEK/yön göstergesidir; rengi (mor neon vb.) ve hangi basamağa ait olduğu bağlayıcı değildir.** Alt kararlar (ölçüler ve parça seti: `docs/art/VISUAL_TARGET.md`; modül kapsamı: `docs/MODULES.md` M13):
    - **(a) Kenney bırakıldı** (referans bile gerekmez). Gerekçe: denemede iç köşe pahlı/çapraz geçişliydi, duvar konsepte göre ~1,7 kat uzundu, kapı ve pencere esnetilmiş panellerdi (`VISUAL_TARGET.md` §2.1, §7). Ek 7 ve D-24/D-25 durum notları buna göre güncellendi. Kenney Furniture Kit hiç kullanılmadığı için `CREDITS.md`/`ASSET_SOURCES.md` kaydı gerekmez; Kenney UI, kart, ses ve parçacık paketleri başka alanlarda aynen geçerlidir.
    - **(b) Yöntem:** duvar ve zemin **kendi basit kutu-geometri kitimizle**, **saf 2D betikle (Pillow)** üretilir (`VISUAL_TARGET.md` §3.1 yöntem b): deterministik, Blender gerektirmez, tam sayı piksel ofsetli, ikili zemin alfası, kusursuz birleşim.
    - **(c) Kolon YOK.** İç köşe düz ve kare, pahsız ve çapraz geçişsizdir. Kolonla çözülecek köşe/T-birleşim/bölme ucu sorunları kolonsuz çözülür: **köşe kapağı parçası** (iki duvarın kapak bandı köşede düz kapanır) ve **uç parçaları** (kapakla kapanan düz dikdörtgen kesit). `VISUAL_TARGET.md` §3 ve §9'daki kolon önerisi "proje sahibi istemedi" diye güncellendi.
    - **(d) Katmanlı duvar isteniyor:** kalın kapak, duvar yüzü, lambri, süpürgelik. Aşama 1'de **düz renkli yer tutucu**; renkler proje sahibi için önemsizdir (mevcut 1. basamağın sıcak ahşap/krem tonlarından seçilir) ve **tek bir palet sözlüğünde** değiştirilebilir. **Yüzey dokuları ve neon şerit sonraki aşamadır** (M13 Aşama 2).
    - **(e) Aşama 1 kapsamı küçültüldü:** yalnız **iki duvar (arka sol + arka sağ) + ızgara zemin; tek dikdörtgen oda**. Proje sahibi bu odaya kendi objelerini mevcut Build Mode ile yerleştirebilir. **Sonraki dilimler (M13 devam):** çoklu oda, bölme/alçak kesit duvar, duvar nesnesi slotları, cam çift kapı, kapı boşluğu ve harap mekân varyantları.
    - **(f) Duvar yüksekliği tek sabit, ayarlanabilir:** önerilen başlangıç **1,15 wu**. Bugün iki ayrı sabit var (`WallRenderHeight` 1,85 ve `WallHeightWorld` 1,9); tek değere indirilir. **Karakter ölçeği** (1,05 → 0,85 wu önerisi) **ayrı karardır ve oynayarak ayarlanır**; bu işte karakter ölçeğine dokunulmaz.
    - **(g) Konsept = örnek yön:** "alçak kesit duvarlar, katmanlı duvar, yoğun dekor, olay balonları, sade parlak HUD" yön olarak geçerlidir; renk ve basamak eşlemesi bağlayıcı değildir. "Konsept 2. mi 3. mü basamak" sorusu **kapandı** (`VISUAL_TARGET.md` §5.3 ve açık sorular listeleri güncellendi).
    - **(h) Mekân özelleştirilebilir: stil (skin) seçilebilir.** Oyuncu duvar/zemin stilini seçer; kit **aynı geometriyle çoklu yüzey stili** destekler. Bu yüzden palet sözlüğü baştan bir **stil kaydı** olarak tasarlanır (stil kimliği + kapak/yüz/lambri/süpürgelik/zemin renkleri; Aşama 2'de doku girişi eklenir). Aşama 1'de tek (varsayılan) stil çalışır ama veri yapısı çoklu stile hazırdır; **stil seçimi arayüzü sonraki dilimdir** (M13 devam; M14 arayüz sistemi ve M04 tadilat satın alımlarıyla ilişkisi M13 spesifikasyonunda yazılır). Seçilen stil kimliğinin kayıtta tutulması M13 Aşama 0 kararıdır (kayıt uyumluluğu).
11. **İş sırası değişikliği.** Yeni sıra: **M01 (doğrulama + PR) → M12 → M13 Aşama 1 dilimi → M02 → M05 → M11a → M13 devam → M14 → M04 → M15 → M06 → M07 → M08 → M09 → M03 → M10 → M13 Aşama 2 → M11b** (M13 Aşama 1 dilimi ve M12 öne alındı; kalanı mevcut sırayla). Gerekçe: proje sahibinin kendi objelerini yerleştirip değerlendirmesi görsel temele bağlıdır; objeler normalize edilmezse yine rastgele boyutlu görünür. `docs/MODULES.md` sıra tablosu, bağımlılıklar ve "Sizden gerekenler" buna göre güncellendi.
12. **Nesne üretimi.** Proje sahibi konsepti **stil çapası** vererek nesneleri Nano Banana'dan üretmeye şimdi başlayabilir (`VISUAL_TARGET.md` §5.1 şablonu; pilot set §5.5). Nesne boyutları M12 normalize betiğiyle eşitlenir; konseptin rengi ve basamağı bağlayıcı değildir (Ek 10 g).
13. **Dünya ölçeği 0,85 (2026-12-20, proje sahibi onayı).** Proje sahibi 1,00 / 0,85 / 0,70 karşılaştırma karelerinden **0,85**'i seçti. `VenueWorldScale.DefaultFactor` 1 → **0,85** olur; ölçek **karakter ve eşyada birlikte** uygulanır (tek faktör, ayak noktası/pivot sabit; zemin ve duvar ölçüleri etkilenmez). **Kamera varyantı yoktur:** boy farkı kamera yakınlığıyla değil yalnız bu faktörle verilir. Eski boyutlar QA için `VenueWorldScale.Override = 1f` ile elde edilir. Ek 10 f'deki "karakter ölçeği ayrı karardır" notu bununla kapanır. Not: ambient misafirler önbellekten yeniden kurulmadığı için ölçek değişince eski boyutta kalıyordu (HE-23 kök neden); artık `VenueWorldScale.Changed` ile yeniden kurulurlar. Sahnede o an yürüyen müşteri ve personel yeni ölçeği bir sonraki doğuşta (gece başı) alır.

#### Açık sorular (D-30)

Kapanan: A (ara sahne 2./3. basamak: evet, Ek 5), C (ikinci oyun: barbut, Ek 4), gözlüklü karakter (Ek 3), E paket/PoC ve geometri uyumu (Ek 10), konseptin 2./3. basamak eşlemesi (Ek 10 g).

1. Perk: `perk_daredevil`'in yerine yeni bir perk?
2. ~~E: Duvar/zemin paketi — Kenney PoC'si, geometri uyumu.~~ **Kapandı (Ek 10): Kenney bırakıldı; kendi kutu-geometri kitimiz, saf 2D betik.**
3. D: İlk gece kurtarma yolu — mevcut banka yeterli mi, yoksa tek seferlik "açılış avansı" mı? (M15 spesifikasyonu.)
4. Plan (inşa) fazında tek bir ambient misafir figürü kalsın mı? (Varsayılan: kalsın; Ek 3.)

#### Uygulama notu

Bu karar (Ek 10–12 dahil) yalnız dokümanı değiştirir; kod, sahne ve asset değişikliği ayrı iş paketleridir (`docs/MODULES.md`: M13, M14, M15 yeni; M02, M04, M05, M08, M09, M10, M12 güncellendi). Yeniden koşulacaklar: `BALANCE.md` §1/§4/§11/§13 (çırak maaşı, basamak kapıları, çöp kaleminin çıkması, $3.000 başlangıcın doğrulanması). Paper prototype kiti ve kural kâğıdı (MASTER sonu) tarihî kayıttır; çöp/temizlik satırları D-30 ile geçersizdir.

### D-31 — Ekip kapsam kararları

- **Tarih:** 2026-12-22. **Karar veren:** ekip (üç karar formu).
- **Karar:** Kararların tamamı `KARARLAR.md` dosyasındadır. Bu dosyayla ya da `MASTER.md` ile çelişirse `KARARLAR.md` geçerlidir. "Rafta" denen konular silinmez, sonra geri alınabilir.
- **Önceki kararlara etkisi:**

| Karar | Yeni durum |
| --- | --- |
| D-02 | Yürürlükte, prestij hariç (rafta) |
| D-06 | Değişti: 43 olay seçildi, bkz. `OLAYLAR.md` |
| D-11 | Rafta: karakter yaratma ve kıyafet mağazası yok |
| D-12 | Değişti: eski mekân her basamakta müdürle elde tutulabilir; müdür yoksa %60'a satılır |
| D-13 | Yürürlükte, ek şartla: hedefler + itibar + para |
| D-15 | Onaylandı: ortak müşteri pazarı |
| D-18 | Yürürlükte: oyun metinleri İngilizce |
| D-22 | Geçersiz: ekip birlikte çalışıyor, herkes kendi branch'i ve PR'ı |
| D-23 | Değişti: sürüm ve Input System aynı, 2D Renderer yerine 3D sahne |
| D-24, D-25 | Geçersiz: görseller şimdiki oyunun 3D tarzında |
| D-29 | Kısmen: hile anahtarı, personeli sürükleme, gece canlı yerleştirme, karakter ve attribute'lar rafta |
| D-30 | Kısmen: A, B, C ve D (ilk giriş, çırak, 2 oyun, yönlendirmeli gece) yürürlükte; 2D görsel maddeleri geçersiz |

- **Uygulama notu:** Bu karar yalnız dökümanları değiştirir. Koda başlanmadı; iş sırası `ISLER.md` dosyasındadır.

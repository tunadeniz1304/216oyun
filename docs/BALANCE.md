# House Edge — Denge Dokümanı (BALANCE)

Bu doküman oyunun sayısal dengesinin tek kaynağıdır. Kira, maaş, olasılık
tabloları, eşya kapasiteleri ve benzeri değerlerin son hâli buradadır;
Unity tarafında bu değerler `BalanceConfig` ScriptableObject'ine aynı
anahtar adlarıyla taşınır. Bu dokümanla `tools/balance/` altındaki Python
hesapları aynı sayıları tutar; birini değiştirirken diğerini de güncelleyin.

Kaynak önceliği: çelişkide `docs/DECISIONS.md`, ardından `docs/MASTER.md`
geçerlidir. Bu doküman özellikle şu kararları uygular:

- **D-01:** Oyun süresi 60 gecedir.
- **D-02:** Ana kaynaklar 5'tir ve hepsi HUD'da görünür (Nakit, İtibar, Isı,
  Memnuniyet, Müşteri Güveni). "Vicdan" etkileri Müşteri Güveni'ne yazılır.
- **D-03:** 1. basamak mekânda ilk geceler küçük kârla (~$20–60 net) kapanır.
  Aşağıdaki örnek gece bu aralığı doğrular.
- **D-04:** Taban müşteri basamağa göre 8 / 14 / 22'dir. Dekor, cazibe
  puanlarının toplamıdır. Her eşyanın kendi kapasitesi vardır ve kapasite
  sınırı tüm oyun eşyalarının kapasiteleri toplamıdır. Memnuniyet düşüşü
  arşetip toleransına göre sayısal fonksiyonla tanımlanmıştır (Bölüm 2.5).
- **D-07:** Para ölçeği dijital tablodur: şehir haritası $500'de açılır,
  basamak fiyatları $1.500 / $6.000 / $15.000'dir.
- **D-09:** Mini oyun olasılık tabloları Bölüm 10'dadır; tamamı Monte Carlo
  ile doğrulanmıştır (Bölüm 12).
- **D-12:** 1→2 taşınmada eski mekân değerinin %60'ına satılır. 2→3 ve
  sonrasında Müdür atanmışsa eski mekân elde tutulup pasif çalıştırılabilir;
  Müdür yoksa satış zorunludur. Pasif verimlilik önerisi Bölüm 9'dadır.
- **D-13:** Her mahallede bir satılık mekân vardır; basamak atlanamaz.
- **D-16:** Hacizde eşyalar en pahalı eşyadan başlanarak alınır (Bölüm 8).

Çalıştırma (seed sabittir, çıktılar tekrar üretilebilir):

```
python tools/balance/minigames_mc.py        (~60 sn, Bölüm 12'deki tablo)
python tools/balance/night_sim.py           (200 koşu + ilk koşu izi)
python tools/balance/street_sim.py          (1.000 koşu; dürüst+hileli sokak profilleri, Bölüm 3)
python tools/balance/example_night.py       (Bölüm 11'deki örnek gece)
python tools/balance/minigames_mc.py --quick   (kısa deneme, 20.000 tur/el)
```

Anahtar adlandırma: tüm anahtarlar camelCase İngilizcedir. Unity
tarafındaki karşılıkları `BalanceConfigData` (PascalCase) ve ilgili tanım
DTO'larındadır; adlar bire bir aynı değildir — eşleme Bölüm 16'dadır.
Para birimi $'dır, süreler gece başına, yüzdeler bu dokümanda `%`
işaretiyle, kesirler hesap tablolarında `0,05` biçiminde gösterilir.

---

## 1. Genel sabitler ve mekân basamakları

| Anahtar | Değer | Açıklama |
| --- | --- | --- |
| `totalNights` | 60 | Toplam gece sayısı (D-01). 60. gecede kariyer özeti, sonra sınırsız devam. |
| `startingCash` | $3.000 | Oyuncunun başlangıç kasası (D-29 ek karar 1). Oyun şehir haritasından başlar, sokak fazı yoktur. |
| `startingReputation` | 20 | Başlangıç itibarı (0–100). |
| `startingHeat` | 0 | Başlangıç ısısı (0–100). |
| `startingCustomerTrust` | 50 | Başlangıç müşteri güveni (0–100). |
| `startingCreditScore` | 50 | Başlangıç kredi notu (0–100, Bölüm 8). |
| `baseCustomersByTier[1]` | 8 | 1. basamak taban müşterisi (D-04). |
| `baseCustomersByTier[2]` | 14 | 2. basamak taban müşterisi (D-04). |
| `baseCustomersByTier[3]` | 22 | 3. basamak taban müşterisi (D-04). |
| `venueAcquisitionPrice[1]` | $1.500 | 1. basamak mekân bedeli (D-07). |
| `venueAcquisitionPrice[2]` | $6.000 | 2. basamak mekân bedeli (D-13: sırayla). |
| `venueAcquisitionPrice[3]` | $15.000 | 3. basamak mekân bedeli. |
| `venueBaseRentPerNight[1]` | $20/gece | 1. basamak taban kira (temel cephe kirası dâhil). |
| `venueBaseRentPerNight[2]` | $90/gece | 2. basamak taban kira. |
| `venueBaseRentPerNight[3]` | $220/gece | 3. basamak taban kira. |
| `maxRoomsByTier` | 3 / 6 / 9 | Basamağa göre oda sınırı. |
| `venueHeatMultiplier` | 1,5 / 1,0 / 0,8 | Mahalle ısı çarpanı: Liman / Çarşı / Sahil. |
| `venueBudgetMultiplier` | 0,9 / 1,0 / 1,15 | Mahalle bütçe çarpanı (müşteri bütçesine uygulanır). |
| `venueBaseSecurity` | 5 / 15 / 25 | Basamağın kabuk güvenliği (duvar, çıkış vb.). |
| `venueBasePrivacy` | 5 / 12 / 20 | Basamağın kabuk gizliliği (paravan kalitesi dahil değildir, cephe odasına eklenir). |
| `attractionDemandPerPoint` | 0,12 | Cazibe puanının talebe etkisi (Bölüm 2.1'deki ölçekleme notu). |
| `attractionDemandFactorCap` | 3,2 | Cazibe çarpanı tavanı. |

Basamak–mahalle eşlemesi: 1 = Liman (kahvehane arkası), 2 = Çarşı (eski liman
deposu / gece kulübü), 3 = Sahil (otel bodrumu). Mahalle başına tek satılık
mekân vardır (D-13).

### 1.1 Açılış bütçesi (D-29, D-30)

| Adım | Tutar | Kalan kasa |
| --- | --- | --- |
| Başlangıç | – | $3.000 |
| Liman mekânı (temiz oda dâhil) | −$1.500 | $1.500 |
| Hi-Lo masası | −$400 | $1.100 |

- **İlk tadilat mekân fiyatına dâhildir** (D-30 A önerisi, *proje sahibi
  onayı bekliyor*). Eski $120 çöp temizliği kalemi kalkar.
- Hi-Lo ($400) ve barbut ($1.200) birlikte $1.600 tutar; mekândan sonra
  kalan $1.500 ile **ikisi birden alınamaz**. Bu bilinçli ilk karardır
  (D-30 Ek 4): önce Hi-Lo, barbut ilk büyüme adımı.
- **Açılış rezervi (D-30 D):** kalan zorunlu adımların bedeli + 1 gecelik
  gider. Gece gideri kira $20 + çırak $20 = $40'tır.

| An | Rezerv | Serbest harcama |
| --- | --- | --- |
| Mekân alındı, masa yok | $400 + $40 = $440 | $1.060 |
| Hi-Lo masası alındı | $40 | $1.060 |

Rezerv iki durumda da kasanın altındadır, yani $3.000 başlangıçla çelişmez.
Barbut rezerv korunurken ilk gece açılmadan alınamaz.

---

## 2. Gece formülleri

### 2.1 Talep ve kapasite

```
cazibe          = yerleştirilmiş eşya + oda + tadilat cazibe puanlarının toplamı
talepÇarpanı    = min(1 + cazibe × attractionDemandPerPoint, attractionDemandFactorCap)
talep           = tabanMüşteri[basamak] × (0,5 + itibar/100) × talepÇarpanı
kapasite        = açık oyun eşyalarının kapasiteleri toplamı
gelenMüşteri   = min(round(talep), kapasite)
```

Ölçekleme notu: MASTER formülündeki `(1 + Dekor)` çarpanı, Dekor puan
cinsinden olduğundan doğrudan uygulanırsa ilk masada bile talebi katlar.
Bu dokümanda çarpan puan başına `attractionDemandPerPoint` (0,12) ile
ölçeklenir ve `attractionDemandFactorCap` (3,2) ile tavanlanır. Bu iki
sayı tempo simülasyonunun ayar düğmeleridir; playtest sonrası ilk
değiştirilecek değerler bunlardır.

Kapasite: yalnız oyun eşyaları kapasiteye katılır (bar tezgâhı, dekor ve
konfor eşyaları katılmaz). Krupiye atanmamış masa, elektrik sınırı dışına
çıkan makine ve o gece bozulan eşya açık sayılmaz. Elektrik tadilatı
yapılmamışken aynı anda en fazla `machineLimitWithoutElectrical` = 2 makine
çalışır (makine sayılan eşyalar: slot, çarkıfelek, crash, mines, video poker).

### 2.2 Gelir

Her müşteri için, oynadığı oyunun hacim çarpanı ve tavanı uygulanır:

```
müşteriHacmi   = min(bütçe × riskİştahı × handleFactor[oyun], handleCapPerCustomer[oyun])
masaGeliri     = Σ müşteriHacmi × evAvantajı[oyun] × (1 − krupiyeKaybı)
krupiyeKaybı   = (5 − krupiyeYeteneği) × dealerLossPerSkillPoint (0,01)
```

`handleFactor`, bir müşterinin o oyunda o gece çevirdiği toplam bahsin,
(`bütçe × risk`) tabanına oranıdır; tur sayısı ve ortalama bahis büyüklüğünü
birleştiren ayar düğmesidir (Bölüm 4). `handleCapPerCustomer`, tek müşterinin
bir gecede bir oyunda çevirebileceği tutarın tavanıdır; özellikle balinanın
makinelerde çevireceği tutarı sınırlar.

Bar geliri (bar odası + bar tezgâhı + barmen varsa):

```
barGeliri = gelenMüşteri × barGrossSpendPerCustomer ($18) × barNetMarginFraction (0,60)
garson varsa × 1,25
```

BAL18-09 notu: brüt harcama $14→$18, garson çarpanı 1,10→1,25, bar odası kirası
$40→$25 ve bar tezgâhı gideri $10→$5 yapıldı; başabaş 10,95 müşteriden ~6,7
müşteriye indi (T1 8 müşteri artık hafif kârlı, T2 14+ müşteride anlamlı).

### 2.3 Gider kalemleri (gece raporundaki beş kalem)

| Kalem | Hesap |
| --- | --- |
| Kira | `venueBaseRentPerNight[basamak]` + oda kira artışları toplamı (Bölüm 5). Temel cephe kirası taban kiraya dâhildir. |
| Maaşlar | O gece çalışan tüm personelin `salary` toplamı + masalara bağlı krupiyelerin maaşları. |
| Elektrik ve işletme | Eşya başına `nightlyOperatingCost` toplamı (Bölüm 4; makine ve klima başına elektrik dâhil). |
| Bakım | O gece bozulan eşyaların onarım gideri: `repairCostFractionOfPrice` (0,20) × eşya fiyatı. Teknisyen varsa × 0,8 ve arıza şansı × 0,4. |
| Anlaşmalar | O gece ödenen rüşvetler (Bölüm 7). Muhasebeci varsa kira + işletme giderinden `accountantExpenseDiscountFraction` (0,05) indirim uygulanır. |

### 2.4 Müşteri arşetipleri

| Anahtar | Arşetip | Bütçe ($) | Risk | Ev avantajı toleransı | Tolerans aşımında her %1 için memnuniyet kaybı | En erken basamak |
| --- | --- | --- | --- | --- | --- | --- |
| `local` | Mahalle esnafı | 50–150 | 1,0 | %8 | 3,5 puan | 1 |
| `tourist` | Acemi / turist | 100–300 | 1,5 | %6 | 5,0 puan | 1 |
| `gambler` | Kumarbaz | 100–400 | 2,0 | %12 | 2,5 puan | 1 |
| `cheater` | Hileci | 200–400 | 1,0 | %8 (tasarım değeri) | 3,0 puan | 2 |
| `plainclothes` | Sivil polis | 100–200 | 0,5 | %6 (tasarım değeri) | 4,0 puan | 2 |
| `whale` | Balina | 2.000–6.000 | 1,5 | %5 | 6,0 puan | 2 (yalnız VIP oda) |

Basamağa göre karışım (`archetypeMixByTier`):

| Basamak | local | tourist | gambler | cheater | plainclothes | whale |
| --- | --- | --- | --- | --- | --- | --- |
| 1 | 0,35 | 0,25 | 0,40 | – | – | – |
| 2 | 0,25 | 0,20 | 0,35 | 0,15 | 0,05 | – (VIP oda açılırsa 0,04 eklenir) |
| 3 | 0,16 | 0,22 | 0,34 | 0,11 | 0,09 | 0,08 |

Balina yalnız VIP oda varken karışımda yer alır; yoksa payı diğer
arşetiplere oranlı dağıtılır. Beklenen `(bütçe × risk)` değerleri:
esnaf $100, turist $300, kumarbaz $500, hileci $300, sivil polis $75,
balina $6.000 (ortalama bütçe × risk).

### 2.5 Memnuniyet, itibar ve güven

```
artanPP        = max(0, (evAvantajı × 100) − toleransYüzdesi[arşetip])
cömertlikPP    = max(0, toleransYüzdesi[arşetip] − (evAvantajı × 100))
cömertlikBonus = min(cömertlikPP × generosityBonusPerPercentPoint (1,5), generosityBonusCap (8))
konforBonus    = min(konforPuanı × comfortBonusPerPoint (0,25), comfortBonusCap (10))
yetenekBonus   = (krupiyeYeteneği − 3) × dealerSkillSatisfactionBonusPerPoint (1,5)  [yalnız masalarda]
hizmetBonus    = 2 (bar açık ve barmen çalışıyorsa)

memnuniyet = clamp(satisfactionBase (80) + konforBonus + cömertlikBonus
                   + yetenekBonus + hizmetBonus − artanPP × sensitivityPerPercentPoint,
                   satisfactionFloor (5), satisfactionCeiling (95))

itibarDeğişimi  = (geceOrtalamaMemnuniyet − 50) / reputationChangeDivisor (10)
güvenDeğişimi  = (geceOrtalamaMemnuniyet − 70) × 0,1
```

Konfor puanı: eşya `comfort` değerleri + tuvalet odası (4) + duvar onarımı
(5) + temizlikçi yeteneği toplamıdır. Kavga olan gecede itibar ayrıca
−2 puan alır (Bölüm 7). İtibar ve güven 0–100 aralığında tutulur.

---

## 3. Sokak fazı (D-29 ile geçersiz)

> **Geçersiz, tarihî kayıt.** Sokak fazı D-29 ile oyundan kalktı; oyun
> $3.000 ile şehir haritasından başlar (Bölüm 1.1). Bu bölümdeki değerler
> yeni işlerde kullanılmaz ve koda taşınmaz.

Mekân açılışı için gerekli kasa eşiği:

| Anahtar | Değer | Açıklama |
| --- | --- | --- |
| `streetVenueReadyCash` | $3.000 | Mekân $1.500 + 2 Hi-Lo masası $800 + çöp temizliği $120 + ilk genişleme (barbut masası) $300 + yedek. İlk mekân paketi göstergesi ayrıca $1.900'dür ($1.500 mekân + $400 ilk masa; H-02). Not: BAL18-07 ile barbut masası $1.200 olduğundan bu referans eşiğin yeniden hesaplanması BAL18-12 kullanıcı kararına bırakıldı. |
| `streetHandsPerNight` | 12 | Bir sokak gecesinde toplam el tavanı (D-27: oyun başına 4 tavanıyla birlikte uygulanır). |
| `streetBetFractionOfBankroll` | 0,15 | El başına bahsin kasaya oranı (D-27: 0,25 → 0,15). |
| `streetBetMin` | $10 | En küçük sokak bahsi. |
| `streetBetMax` | $400 | En büyük sokak bahsi. |
| `streetHiLoHouseEdge` | −0,024695 | BAL18-01: sokak Hi-Lo varyantı (`street_standard`, eşitlikte ev) en fazla **2 adım** oynanır (2. doğru tahminde zorunlu Cash Out); adım kenarı 1 − √1,05 ≈ −%2,47. **El RTP'si politikaya bağlıdır:** 2 adımda tam %105, tek adımda ≈%102,47. Mekân Hi-Lo'su %5'te kalır (Bölüm 10.1). |
| `streetHiLoMaxSteps` | 2 | Sokak Hi-Lo adım tavanı (HiLoMath.StreetStandardMaxCorrectGuesses). |
| `streetHighCardHouseEdge` | −0,05 | D-28: yüksek kart kenarı; beraberlik iadesiyle RTP %105. |
| `streetShellPayoutMultiplier` | 3,15 | D-28: üç kâğıt doğru kupada 3,15x öder (3x yerine; RTP %105). |
| `streetCrapsSevenRefundFraction` | 1,0 | D-28: sokak barbutunda yedi gelirse bahsin tamamı iade (yarısı yerine; RTP %100). Mekân barbut masası yarı iadede kalır (Bölüm 10.2). |
| `streetNightStipendCash` | $30 | D-28 + BAL18-03: Kara Necmi'nin ufak işleri — kademeli ödeme el başına $5, 6 elde bu tavana ulaşır (4 el $20). |
| `streetNightStipendMinHands` | 6 | Tam stipend için el sayısı (el oynamadan gece kapatmak ödeme vermez). |
| `streetCheatSuccessChance` | 0,72 | Hi-Lo'da hile zamanlamasının tutma şansı (Bölüm kabulünde oyuncu becerisiyle ölçeklenir). |
| `streetCheatCatchChancePerAttempt` | 0,04 | BAL18-04: başarılı hile denemesi başına yakalanma tabanı (Hi-Lo; Shell'de ödeme ölçeği ×1,2875). |
| `streetCheatGoodBaseSeconds` | 0,35 sn | Hile Good zamanlama penceresi tabanı (Perfect tabanı 0,05 sn korunur; beceri ölçeğiyle genişler). Eski 0,20 sn çok dardı (HB paketi, H-05 kalanı). |
| `streetCatchPenaltyStakeFraction` | 0,25 | BAL18-04: yakalanınca ana paranın kaybı oranı (eski %5); cezaya o gecenin **tüm sokak oyunlarındaki pozitif neti** dahil edilir. |

Oyun bazında başlangıç değerleri (tasarım önerisi; tempo simülasyonu
Hi-Lo kullanır, diğerleri oyun içi ayar tablosuna bu değerlerle girer):

| Sokak oyunu | `streetCheatSuccessByGame` | `streetCheatCatchChanceByGame` |
| --- | --- | --- |
| Hi-Lo (`hiLo`) | 0,72 | 0,040 |
| Barbut (`streetCraps`) | 0,75 | 0,030 |
| Üç kâğıt (`threeCard`) | 0,60 | 0,065 (×1,2875 ödeme ölçeği) |
| Yüksek kart / yazı-tura (`highCardFlip`) | 0,80 | 0,025 |

Yakalanma şansı oyunun zorluğu, karşı tarafın dikkati ve bahis büyüklüğüyle
artar; hile becerisiyle azalır (MASTER kuralı). D-27 + BAL18-04 ile canlı formula
(`StreetNightCalculator`) bu tabanlara bağlanır:

```
risk = taban(oyun) × ödemeÖlçeği(Shell ×1,2875) × (1 + bahis/250)
       × kaliteÇarpanı × dikkat × beceri × zorluk
  taban: Hi-Lo 0,040 · Barbut 0,030 · Üç kâğıt 0,065 · Yüksek kart 0,025
  kalite: Perfect ×0,85 · Good ×1,15 · Poor ×2,2 + 0,06
  nötr düzeltmeler: dikkat 0,5 → ×1,0 · beceri 3 → ×1,0 · oyun zorluğu → ×1,0
  (dikkat/beceri/zorluk oyun zorluğu ve karşı dikkatle monoton ölçeklenir)
```

Örnek ($25 bahis, beceri 1, Good): Hi-Lo ~%5,8 · Barbut ~%4,4 · Üç kâğıt
~%12,2 · Yüksek kart ~%3,6; $100 bahiste sırasıyla ~%9,3 / %7,4 / %16,7 /
%5,6. Bu kombinasyon (yeni tabanlar + %25 bahis kaybı + tüm gece neti cezası)
hileli gecenin beklenen netini $25 bahiste ~$143'ten ~$63'e düşürürken hileli
$500 medyanını 2. gecede korur. Yakalanınca yakalanılan nokta o gece kapanır.
Şehir haritası $500'de açılır (D-07); mekân alımı yukarıdaki eşik
dolunca yapılır (Bölüm 14'teki varsayıma bakınız).

Birleşik doğrulama (UX-B sokak sahnesiyle birlikte, 400 koşu, dört oyunlu
rotasyon, bahis kasanın %15'i, gece 12 el): başarılı refleksde hile eli
garanti kazandırır (barbut +1× bahis, üç kâğıt +2×, Hi-Lo/yüksek kart
çoğunluk yönü çarpanı); başarısız refleksde el dürüst oynanır, yakalanma
riski yine de atılır ve sayaç/beceri artmaz. Sonuç: $500 medyanı 2. gece
(Soğukkanlılık 2'de de 2), $1.900 paketi 3.--4. gece, $3.000 hazır kasa
4.--5. gece; ilk mekân gecesi P3'ün 4--7 aralığındadır. Kilit yalnız
başarılı refleksde uygulanır (`StreetPlayPanel.OnReflexCompleted` kapısı +
`StreetNightFlow.ResolveCheatAndApply(..., reflexSucceeded)` sayaç kapısı);
kapısız varyant $500 medyanını 1. geceye indirirdi.

**D-28 dürüst yol ayarı (QA r5 ekonomi gözlemi).** Hiç hile yapmayan oyuncu
eski oranlarla ($200 başlangıç, Hi-Lo %95 RTP) $500'e pratikte ulaşamıyordu.
Sokak masaları artık yerleşiklere hafif pozitif EV verir: Hi-Lo sokak
varyantı 2 adım tavanıyla (2 adımda %105, tek adımda ~%102,47), yüksek kart
−%5 kenarla %105 RTP, üç kâğıt 3,15x (%105), barbut yedide tam iade (%100).
Gerekçe kurgusaldır: sokak operatörleri düzenliyi cazip oranlarla içeride
tutar; çoğunluk yönünü seçen oyuncu bu "sokak kurnazlığı" payını toplar.
**El RTP'si politikaya bağlıdır:** Hi-Lo'da 2 adım (tavan) oynayan oyuncu
%105 alır, ilk doğru tahminde çıkan ~%102,47 alır; eski sınırsız zincirdeki
(1,05)^k büyümesi tavanla kaldırılmıştır (BAL18-01). Mekân masalarının
oranları (Hi-Lo %5, barbut yarı iade vb.) ve ilk mekân gecesi ekonomisi
(D-03, örnek gece +$28,43) değişmez. Ayrıca Kara Necmi'nin ufak işleri
kademelidir: o gece oynanan el başına $5, 6 elde tavan $30 (4 el $20;
BAL18-03). Ödeme IOU ve harita açılışı kontrollerinden önce işlenir,
rapor alanına `NecmiOddJobCash` olarak yazılır. Bahis tavanı (%15) ve gece
el sayısı (12) D-27'deki gibi kalır.

Ölçüm `tools/balance/street_sim.py` (1.000 koşu, seed 20261214; dürüst
profil: kasanın %5'i bahis, EV sıralı oyunlar, Hi-Lo 2 adım tavanı; hileli
profil: refleks %55, tavan bahis, tüm gece neti cezalı BALANCE yakalanma
formülü; iflas = $500'den önce gece sonunda kasanın $10 altına düşmesi):

| Profil | $500'e ulaşma | Medyan | p90 | 13. geceye kadar | İflas |
| --- | --- | --- | --- | --- | --- |
| Dürüst (D-28 + BAL18-01/03; 12 el) | %100,0 | 8. gece | 15. gece | %86,6 | %0,0 |
| Dürüst (4 el/gece; kademeli $20) | %100,0 | 13. gece | 25. gece | %54,7 | %0,0 |
| Hileli (BAL18-04 risk/ceza) | %100,0 | 2. gece | 4. gece | %100,0 | %0,0 |
| Dürüst (eski oranlar, işsiz; aynı profil) | %7,5 | 17. gece* | 44. gece* | %2,9 | %83,7 |

*Medyan/p90, ulaşan %7,5'lik dilim üzerinden (koşullu) verilmiştir; eski
dürüst yolun fiilî medyanı yoktur. Dürüst 12-el profili hedef banda
(medyan 8–10) oturur; p90 hedefi (≤13–14) 1 gece sapmayla tutturulamaz
(2 adımlı Hi-Lo varyansı; tek adımlı oyuncu ~%102,47 RTP ile daha düşük
oynaklıkta kalır). Hileli yol medyan 2. gecede kalır; ancak yeni risk/ceza
kombinasyonu beklenen gece netini belirgin düşürür (Bölüm 3.4). Bölüm 13
tempo simülasyonunun sokak fazı D-27'nin basitleştirilmiş Hi-Lo hile
modeliyle bilinçli olarak değiştirilmedi; sokak ölçümü bu bölümdeki simdir.

---

## 4. Eşya kataloğu

Fiyatlar standart kalitedir. Kalite çarpanları: ucuz fiyat ×0,6 / etki ×0,7 /
dayanıklılık kaybı 8 puan/gece; standart ×1,0 / ×1,0 / 4 puan; lüks ×2,0 /
×1,3 / 2 puan (`qualityPriceMultiplier`, `qualityEffectMultiplier`,
`durabilityDecayPerNight`). Dayanıklılık `breakageThresholdDurability`
(30) altına inen eşya her gece artan şansla bozulur; onarım
`repairCostFractionOfPrice` (0,20) kadardır.

| Anahtar | Eşya | Fiyat ($) | Gece gideri ($) | Kapasite | Cazibe | Konfor | Güvenlik | Gizlilik | `handleFactor` | `handleCapPerCustomer` ($) | Krupiye | Bozulur | Ayak izi | En erken |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| `hiLoTable` | Hi-Lo masası | 400 | 0 | 4 | +2 | 0 | 0 | 0 | 1,8 | 800 | Evet | Hayır | 2x2 | 1 |
| `streetCrapsTable` | Barbut masası | 1.200 | 0 | 6 | +2 | 0 | 0 | 0 | 1,6 | 1.500 | Evet | Hayır | 2x2 | 1 |
| `slotMachine` | Slot makinesi | 1.000 | 45 | 1 | +2 | 0 | 0 | 0 | 7,5 | 2.500 | Hayır | Evet | 1x1 | 2 |
| `wheelOfFortune` | Çarkıfelek | 2.200 | 5 | 4 | +3 | 0 | 0 | 0 | 3,6 | 2.000 | Hayır | Evet | 2x2 | 2 |
| `rouletteTable` | Rulet masası | 3.000 | 0 | 6 | +6 | 0 | 0 | 0 | 9,5 | 5.000 | Evet | Evet (ayar kayar) | 2x2 | 2 |
| `blackjackTable` | Blackjack masası | 1.500 | 0 | 5 | +4 | 0 | 0 | 0 | 11,0 | 6.000 | Evet | Hayır | 2x2 | 2 |
| `crashMachine` | Roket (crash) | 900 | 20 | 1 | +4 | 0 | 0 | 0 | 9,5 | 4.000 | Hayır | Evet | 1x1 | 2 |
| `minesMachine` | Mines makinesi | 800 | 15 | 1 | +3 | 0 | 0 | 0 | 7,5 | 4.000 | Hayır | Evet | 1x1 | 2 |
| `videoPokerMachine` | Video poker | 900 | 15 | 1 | +2 | 0 | 0 | 0 | 9,0 | 4.000 | Hayır | Evet | 1x1 | 3 |
| `barCounter` | Bar tezgâhı | 900 | 5 | 0 | +1 | +5 | 0 | 0 | – | – | Hayır | Hayır | 2x1 | 1 |
| `airConditioner` | Klima | 700 | 25 | 0 | 0 | +6 | 0 | 0 | – | – | Hayır | Evet | 1x1 | 1 |
| `seatSet` | Koltuk takımı | 400 | 0 | 0 | 0 | +3 | 0 | 0 | – | – | Hayır | Hayır | 2x1 | 1 |
| `chandelier` | Avize | 1.200 | 10 | 0 | +5 | +1 | 0 | 0 | – | – | Hayır | Hayır | 1x1 | 1 |
| `neonSign` | Neon tabela | 600 | 10 | 0 | +6 | 0 | 0 | −4 | – | – | Hayır | Evet | 1x1 | 1 |
| `plant` | Bitki | 150 | 0 | 0 | +1 | +1 | 0 | 0 | – | – | Hayır | Hayır | 1x1 | 1 |
| `painting` | Tablo | 300 | 0 | 0 | +2 | +1 | 0 | 0 | – | – | Hayır | Hayır | 1x1 | 1 |
| `rug` | Halı | 500 | 0 | 0 | +3 | +2 | 0 | 0 | – | – | Hayır | Hayır | 1x1 | 1 |
| `securityCamera` | Güvenlik kamerası | 900 | 10 | 0 | 0 | 0 | +5 | 0 | – | – | Hayır | Evet | 1x1 | 1 |
| `steelSafe` | Çelik kasa | 1.500 | 0 | 0 | 0 | 0 | +3 | 0 | – | – | Hayır | Hayır | 1x1 | 1 |
| `generator` | Jeneratör | 1.200 | 15 | 0 | 0 | 0 | 0 | 0 | – | – | Hayır | Evet | 1x1 | 1 |
| `jukebox` | Müzik kutusu | 800 | 10 | 0 | +3 | +2 | 0 | 0 | – | – | Hayır | Evet | 1x1 | 1 |
| `barStool` | Bar taburesi | 150 | 0 | 0 | 0 | +1 | 0 | 0 | – | – | Hayır | Hayır | 1x1 | 1 |
| `chair` | Sandalye | 100 | 0 | 0 | 0 | +1 | 0 | 0 | – | – | Hayır | Hayır | 1x1 | 1 |
| `stagePlatform` | Sahne platformu | 2.500 | 20 | 0 | +8 | 0 | 0 | 0 | – | – | Hayır | Hayır | 2x2 | 3 |
| `vipLoungeTable` | VIP masa | 900 | 0 | 0 | +3 | +2 | 0 | 0 | – | – | Hayır | Hayır | 1x1 | 2 |
| `coatRack` | Vestiyer (paltoluk) | 200 | 0 | 0 | +1 | +1 | 0 | 0 | – | – | Hayır | Hayır | 1x1 | 1 |
| `toiletSink` | Lavabo / WC | 350 | 5 | 0 | 0 | +2 | 0 | 0 | – | – | Hayır | Evet | 1x1 | 1 |
| `cashRegister` | Yazar kasa | 450 | 0 | 0 | 0 | 0 | +2 | 0 | – | – | Hayır | Hayır | 1x1 | 1 |
| `payphone` | Jetonlu telefon | 250 | 5 | 0 | +1 | 0 | 0 | +1 | – | – | Hayır | Evet | 1x1 | 1 |
| `crtTv` | Tüplü TV | 400 | 10 | 0 | +2 | +1 | 0 | 0 | – | – | Hayır | Evet | 1x1 | 1 |
| `cassetteRadio` | Kasetli radyo | 200 | 5 | 0 | +1 | +1 | 0 | 0 | – | – | Hayır | Evet | 1x1 | 1 |

Eşyaların varsayılan kural/ev avantajları Bölüm 10'da oyun oyun tanımlıdır
(örn. slot varsayılanı RTP %90, blackjack varsayılanı 6:5, video poker
varsayılanı 6/5 tablosu). Cazibe–gizlilik takası: neon tabela cazibeyi
artırırken gizliliği düşürür.

**BAL18-07 ROI dengesi notu:** T1 tam kapasite (ağırlıklı bütçe×risk $279,
krupiye yetenek 1 $30 / yetenek 3 $50, onarım amortize) geri ödeme geceleri
hedef 6–12 bandına çekildi: Barbut ~6,5–7,1 · Slot ~6,6 · Çarkıfelek ~6,0 ·
Crash ~9,4–9,1 · Mines ~10,6–10,3 · Hi-Lo 6,0–8,3 · Video Poker 8,4–8,1 ·
Rulet 8,7–9,0 · Blackjack (6:5) ~5,2–5,4 (bandın alt sınırında). Barbut fiyat
$300→$1.200 ve handleFactor 2,2→1,6; Slot $800/$15→$1.000/$45; Çarkıfelek
$1.000→$2.200; Crash $1.200→$900; Mines $1.000→$800. Hi-Lo (D-03 örnek
gecesi) ve Rulet/VP/Blackjack değerleri bilinçli olarak korunmuştur. Dekorasyon
cazibe etkisi (0,12/puan) bu turda değiştirilmedi (geniş etkili; kullanıcı
kararı). **D-30 C:** 1. basamakta yalnız Hi-Lo ve barbut vardır; slot ve
çarkıfelek 2. basamakta açılır, fiyat ve geri ödeme değerleri değişmedi.
Yeni `night_sim` baseline'ı Bölüm 13'tedir: T1 gelir düşüşü T2/T3
temposunu Bölüm 13 hedeflerinin gerisine taşır (BAL18-10 kalibrasyonu).

### 4.1 Katalog genişlemesi — sprite aileleri (2026-12-14)

`Art/Generated/Items/` altındaki her `itm_*` dosya ailesi artık katalogda
bir eşya girdisine bağlıdır (toplam 31 satış eşyası + 5 prop girdisi).
İlk 21 satırın değerleri MASTER/BALANCE'ın mevcut değerleridir; yeni 10
satır (`barStool` … `cassetteRadio`) bu bölümde tanımlanan **yeni
önerilerdir** ve playtest'te kalibre edilir. Gerekçe ölçekleri: dönem
detayları (payphone, crtTv, cassetteRadio, cashRegister) bitki (150$) /
tablo (300$) zümresinde düşük cazibeli dekor-hizmet eşyasıdır;
`vipLoungeTable` VIP oda (6.000$) ve saray teması ölçeğinde 900$,
cazibe +3 / konfor +2'dir; `stagePlatform` sahne odasının (4.000$,
cazibe +10) eşya karşılığı olarak 2.500$, cazibe +8, en erken 3.
basamaktır; `barStool`/`chair`/`coatRack`/`toiletSink` koltuk takımı
(400$, konfor +3, 2x1) ölçeğinin altında tekil konfor eşyalarıdır.
Yeni eşyaların ayak izleri `docs/ART_REQUESTS.md` Batch 1E/2E
tablolarındandır (1x1; stagePlatform 2x2).

Prop girdileri (satış listesinde yok, Category=None katalog kaydı):
`brokenFurniture` (kırık mobilya, -1/-1), `cardboardBoxes` (karton
kutular, konfor -1), `toolbox` (alet çantası, etkisiz), `trashPile`
(çöp yığını v1/v2, 2x2, -2/-2; asıl çöp hâli BlockedCells üzerinden
`trashCleanup` tadilatıdır, bu girdi sprite ailesinin kaydıdır) ve
`tablePropsSheet` (kırpılacak masa üstü prop sayfası; yerleştirilebilir
eşya değildir). Ucuz spritelı dönem detayları kalite zinciriyle
standart'a düşer; prop ailelerinde tekil dosya standart yerine geçer.

Tema sprite'ları: tema setindeki altı eşya (`seatSet` = sofa_set,
chandelier, painting = wall_painting, rug, plant, barCounter) her biri
dört tema dosyasına (`itm_<stem>_<coffeehouse|neonclub|vegas|palace>_a`)
sahiptir. Eşya bir temayla yerleştirildiğinde (Plan panelinde seçilen
tema, yoksa odanın aktif teması, yoksa tanım teması) o temanın sprite'ı
kullanılır; set bonusu kuralı değişmez (aynı temadan ≥5 dekor + boya ve
tabela şartı). `seatSet`'in sprite stem'i bu genişlemeyle eski `chair`
dosyasından `sofa_set` ailesine alındı (BALANCE 2x1 ayak iziyle
uyumlu); `chair` ayrı tekil eşya olarak eklendi.

Ayak izi notu (önceden var olan fark): mevcut 21 eşyada bu tablodaki
BALANCE ayak izleri geçerlidir ve değiştirilmedi. `ART_REQUESTS.md`
açı şablonlarının tile boyutları üretim kılavuzudur; bazı eşyalarda
denge tablosundan farklıdır (örn. hilo_table şablonu 2x1, denge 2x2;
rug şablonu 2x2, denge 1x1). Farkın giderilmesi ayrı denge kararıdır.

---

## 5. Odalar ve tadilatlar

| Anahtar | Oda / tadilat | Kurulum ($) | Gece kira artış ($) | Etki | En erken |
| --- | --- | --- | --- | --- | --- |
| `mainHall` | Ana salon | Mekânla gelir | 0 | Masa ve makine yerleştirme | 1 |
| `facade` | Paravan ön yüz | Basamaka göre 500 / 1.500 / 3.000 (yükseltme) | 10 / 30 / 50 (yükseltmede) | Gizlilik +5 / +10 / +15; banka kredisi bu işletmeyle verilir | 1 |
| `toilet` | Tuvalet ve vestiyer | 600 | 15 | Konfor +4 | 1 |
| `bar` | Bar | 1.200 | 25 | Bar tezgâhı ve içki geliri (BAL18-09: kira 40→25) | 1 |
| `slotSalon` | Slot salonu | 2.500 | 80 | Cazibe +3 | 2 |
| `cashOffice` | Kasa odası | 2.000 | 30 | Güvenlik +5 | 2 |
| `hiddenEntrance` | Gizli giriş | 1.800 | 20 | Gizlilik +8; baskından kaçış | 2 |
| `vipRoom` | VIP oda | 6.000 | 200 | Balina müşteriler | 2 |
| `stage` | Sahne | 4.000 | 120 | Cazibe +10 | 3 |
| `trashPile` | Çöp yığını temizliği | 30/yığın (aralık 20–50) | – | Altındaki kareleri açar | 1 |
| `wallRepair` | Duvar onarımı | 300 | – | Konfor +5 | 1 |
| `flooring` | Zemin döşeme | 400 | – | Cazibe +4 | 1 |
| `electrical` | Elektrik tesisatı | 600 | – | 2 makine sınırını kaldırır | 1 |
| `plumbing` | Su tesisatı | 500 | – | Tuvaleti açar | 1 |
| `paintAndSign` | Boya ve tabela | 200 | – | Cazibe +3; tema ön şartı | 1 |

**D-30 A:** Açılıştaki çöp yığınları ve temizlik bedeli kalktı; mekân temiz
odayla açılır. `trashPile` satırı ve aşağıdaki yığın sayıları, kod M15'te
silinene kadar kayıt olarak durur.

Açılışta mekânla gelen çöp yığını sayısı
`openingTrashPilesByTier` = 4 / 2 / 0 (basamak 1 yarı harap, 2 yarı harap,
3 temiz). Temel cephe mekân fiyatına dâhildir; `facade` kurulum ve kira
değerleri cephenin yükseltilmesi içindir. Taşınmada odalar ve tadilatlar
yeni mekâna geçmez; sıfırdan kurulur (Bölüm 9).

---

## 6. Personel

Maaş aralıkları MASTER tablosundandır. Aday kartında yetenek ve sadakat
1–5, maaş aralığın içinden gelir; yetenek ile maaş tam bağlı değildir
(ucuz ve yetenekli aday çıkabilir). Aşağıdaki `dealerSalaryBySkill`
tablosu varsayılan stratejinin örnek seçimleridir.

| Anahtar | Rol | Maaş aralığı ($/gece) | `dealerSalaryBySkill` ve varsayılan işe alımlar | Etki (sayısal) |
| --- | --- | --- | --- | --- |
| `dealer` | Krupiye | 30–65 | Yetenek 1–5 → 30 / 38 / 50 / 62 / 65 | Masa başına 1 kişi. Kayıp oranı yeteneğe göre %4 / %3 / %2 / %1 / %0. (Tavan D-27 ile $80 → $65.) |
| `security` | Güvenlik / fedai | 40–90 | Varsayılan (3, $60) | Güvenlik skoruna yetenek×2 ekler; kavga şansını düşürür. 15 müşteriye 1 önerilir. |
| `waiter` | Garson | 20–45 | Varsayılan (2, $32) | Bar geliri ×1,25 (BAL18-09). 10 müşteriye 1 önerilir. |
| `bartender` | Barmen | 25–60 | Varsayılan (3, $42) | Barın açık olması için gerekli (Dalga 1, D-05). |
| `technician` | Teknisyen | 35–70 | Varsayılan (3, $52) | Arıza şansı ×0,4, onarım bedeli ×0,8. Başından açık (D-05). 6 makineye 1 önerilir. |
| `cleaner` | Temizlikçi | 15–30 | Varsayılan (2, $22) | Konfora yetenek kadar puan ekler. |
| `doorman` | Kapı görevlisi | 30–60 | Varsayılan (3, $45) | Güvenlik +yetenek×2, ısı artışı ×0,9. Basamak 2+. |
| `accountant` | Muhasebeci | 60–120 | Varsayılan (3, $90) | Kira+işletme giderinde %5 indirim; rüşveti gizler (Bölüm 7). Kasa odası varken. |
| `manager` | Müdür | 100–200 | Varsayılan (4, $160) | Pasif mekân yönetimi (Bölüm 9). Bu dokümanda basamak 2'den itibaren alınabilir (gerekçe Bölüm 9). |
| `performer` | Sanatçı | 150–400 | Varsayılan (4, $240) | Sahne varken cazibe +15 (`performerAttractionPerNight`). |

**Çırak krupiye (D-30 B).** İlk mekânla ücretsiz gelir (işe alım bedeli
yok), Yetenek 1, gizli özelliği "Dürüst"; hırsızlık muafiyeti her yeni
personeldeki gibi ilk 2 gecedir. **Önerilen maaş: $20/gece**
(`apprenticeSalary`, *proje sahibi onayı bekliyor*).

Açılış gecesi (1 Hi-Lo masası, 4 müşteri, brüt $96,42, kira $20):

| Çırak maaşı | Beklenen net | D-03 aralığında mı ($20–60) |
| --- | --- | --- |
| $0 | +$76 | Üstünde |
| $10 | +$66 | Üstünde |
| $15 | +$61 | Sınırın hemen üstünde |
| **$20** | **+$56** | **Evet** |
| $25 | +$51 | Evet |
| $30 (normal Yetenek 1 krupiye) | +$46 | Evet |

$20 aralığın içinde kalan en düşük yuvarlak değerdir ve normal krupiyeden
belirgin ucuzdur. Kavga ve müşteri dağılımı tek geceyi oynatır; dağılım
Bölüm 13'teki koşuyla verilir.

Mekân skorları: güvenlik = `venueBaseSecurity` + eşya/oda güvenlik
puanları + güvenlik ve kapı görevlisi yetenek katkıları; gizlilik =
`venueBasePrivacy` + eşya/oda gizlilik puanları toplamıdır.

Personel durumu (tasarım sabitleri; tempo simülasyonunda basitleştirilmiştir):

- Moral 0–100: zamanında maaş +2/gece, ödenmeyen maaş −10/gece,
  taşınma −5 (o gece), kavga gecesi −5. Moral 30 altında
  (`staffMoraleDropBelowThreshold`) hırsızlık ve istifa şansı artar.
- Yorgunluk 0–100: çalışılan her gece +12; 80 üstünde krupiye kaybı
  2 katına çıkar. İzinli işaretlemek yorgunluğu 0'a çeker; her çalışan
  yaklaşık 4–5 gecede bir izin ister.
- Hırsızlık (D-27): eli uzun personel maaşın %15–35'ini çalabilir
  (eski aralık %30–70 idi); yeni personelin ilk 2 çalışma gecesi
  muaftır — gizli özellik ortaya çıkmadan ceza uygulanmaz.

---

## 7. Isı ve baskın

Isı her gece sonunda güncellenir (K30 kalibrasyonu için başlangıç değerleri):

| Kaynak | Anahtar / kural | Değer |
| --- | --- | --- |
| Basamak tabanı | `heatTierBasePerNight` | Basamak 1: +2, 2: +4, 3: +6 (mahalle çarpanından önce) |
| Mahalle | `venueHeatMultiplier` | Liman ×1,5 · Çarşı ×1,0 · Sahil ×0,8 |
| Gizlilik indirimi | `privacyHeatReductionPerPoint` (0,02), `privacyHeatReductionCap` (0,50) | Gizlilik puanı başına artış %2 azalır, en fazla %50 |
| Hileli oyun | `heatPerRiggedItemPerNight` | Oyun başına +6/gece |
| Kavga / polis vakası | – | +5 ile +15 arası (olaya göre) |
| Gece kârı | `heatPerThousandProfit` | Her $1.000 net kâr için +1 |
| Sakin gece | `cleanNightHeatDecay` | Hilesiz ve kavgasız gecede −3 |
| Rüşvet | `heatBribeCashPerFiveHeat` | Her $200 → −5 ısı; komiser ilişkisi iyiyse her $200 → −7 ısı (`heatBribeGoodRelationCashPerSevenHeat`) |
| Taşınma | `relocationHeatHalving` | Isı yarıya iner |

Baskın eşiği `raidHeatThreshold` = 100. Isı 100'e ulaşırsa baskın olur:
nakdin yarısı rüşvet (`raidBribeCashFraction` = 0,5) verilebilir; gizli
giriş varsa müşteriler kaçırılır (tasarım: itibar −5, ısı 60'a iner);
ikisi de yoksa mekân mühürlenir ve oyun biter. Varsayılan strateji ısı
`preventiveBribeHeatTrigger` (70) üstündeyken önleyici rüşvet öder
(simülasyonda 20 ısı düşürmek için $800).

Hile (rigging): her masa/makinede gizli hile ev avantajına +%10 ekler.
Yakalanma riski ekranda düşük/orta/yüksek görünür; arka planda gece başına
yaklaşık %5 / %12 / %25. Güvenlik kamerası ve yüksek yetenekli personel
riski düşürür. Yakalanırsa müşteri güveni −20 ve "Masada kavga" olayı
tetiklenir; hile her gece ısıyı da artırır (yukarıdaki tablo).

---

## 8. Para, borç, kredi ve haciz

Nakit eksiye düşerse mekân açık kalır ama maaşlar ödenemez: moral ve
sadakat her gece düşer, istifa ve hırsızlık şansı artar. Ertesi sabah
oyuncu aşağıdaki kaynaklardan birini seçmek zorunda kalır.

| Kaynak | Şart | Limit | Bedel | Ödenmezse |
| --- | --- | --- | --- | --- |
| Banka kredisi (`bank*`) | Mekân sahibi olmak (cephe işletmesi) ve kredi notu | Bölüm 8.1 formülü | %10 faiz, 7 gecede eşit taksit (7 taksit × anapara×1,10/7) | 3 üst üste kaçırma → haciz |
| Tefeci (`loanShark*`) | Şart yok (sokakta da) | Pratikte sınırsız | %30 faiz, 5 gecede eşit taksit (5 taksit × anapara×1,30/5) | Gecikmede kavga/kırılan eşya; sonunda haciz |
| Eşya satışı | Herhangi bir eşya | Değerinin %50'si (`itemSaleFraction`) | Kapasite ve cazibe düşer | – |

### 8.1 Kredi notu ve banka limiti

Kredi notu `creditScoreMin`–`creditScoreMax` (0–100) aralığındadır,
başlangıcı 50'dir. Zamanında ödenen taksit başına +2
(`creditScoreOnTimePayment`), kaçırılan taksit başına −6
(`creditScoreOnMissedPayment`), cephe yükseltmesi başına +3
(`creditScorePerFacadeUpgrade`).

```
mekanDeğeri(banka için) = venueAcquisitionPrice[basamak] + sahip olunan eşyaların standart fiyatları toplamı
bankaLimiti             = mekanDeğeri × bankLoanMaxFractionOfVenueValue (0,50)
                          × (bankLimitCreditScoreBase (0,5) + krediNotu/100)
```

Kredi notu 50 iken limit mekân değerinin %50'sidir (MASTER kuralı);
not 100 olunca %75'e, 0 olunca %25'e çıkar.

### 8.2 Haciz sırası (D-16)

Borç taksitleri üst üste
`missedInstallmentsBeforeSeizure` (3) kez ödenmezse haciz olur. Eşyalar
o anki değerine göre **en pahalı eşyadan başlanarak** alınır; el konulan
eşya için ödeme yapılmaz. Mekânın oyun eşyalarının tamamı alınırsa oyun
biter ve kariyer özeti gösterilir.

---

## 9. Taşınma ve pasif mekân

Taşınma kuralları: eşyalar yeni mekâna toplam eşya değerinin %10'u
(`itemMovingCostFraction`) bedelle taşınır; itibar korunur; ısı yarıya
iner; personel yeni mekâna gelir, morali o gece −5 düşer. Odalar ve
tadilatlar eski mekânda kalır, yeni mekânda sıfırdan kurulur.

| Anahtar | Değer | Açıklama |
| --- | --- | --- |
| `earlyRelocationSaleFraction` | 0,60 | 1→2 taşınmada eski mekân bedelinin %60'ına satılır (D-12). 2→3'te Müdür yoksa aynı oran uygulanır (2. basamakta $3.600). |
| `itemMovingCostFraction` | 0,10 | Eşyaların yeni mekâna taşınma bedeli (eşya değerleri toplamının %10'u). |
| `passiveVenueEfficiency` | 0,60 | Pasif mekânın verimliliği: son 7 gecenin ortalama brüt gelirinin bu oranı pasif brüt gelir olur. |
| `passiveVenueRentFraction` | 1,0 | Pasif mekân kirasının tamamı ödenmeye devam eder. |
| `passiveVenueUpkeepFraction` | 0,30 | Son aktif gecenin işletme giderinin %30'u bakım olarak ödenir. |
| `passiveVenueWageFraction` | 0,40 | Son aktif gecenin maaş faturasının %40'ı iskelet kadro gideri olur. Müdür maaşı ana mekân giderinde ayrıca yazılır. |
| `passiveVenueHeatFraction` | 0,5 | Pasif mekânın taban ısı artışı ana mekâna yarı hızla eklenir. |
| `passiveVenueReputationEffect` | 0,0 | Pasif mekân itibarı değiştirmez. |

```
pasifNet = son7GeceOrtalamaBrüt × passiveVenueEfficiency
           − kira × passiveVenueRentFraction
           − işletmeGideri × passiveVenueUpkeepFraction
           − maaşlar × passiveVenueWageFraction
```

Pasif net 3 gece üst üste negatif olursa oyuncuya mekânı %60 oranla satma
seçeneği sunulur (tasarım önerisi). Not: MASTER personel tablosu Müdürü
3. basamağa bağlar; ancak D-12'nin elde tutma kuralı 2→3 taşınmasında
Müdür ister. Bu çelişkiyi gidermek için Müdür bu dokümanda basamak 2'den
itibaren alınabilir tanımlanmıştır (`manager` en erken basamak 2).

---

## 10. Mini oyunlar: genel kural ve tablolar

Tüm oyunlarda aynı kural kullanılır (MASTER):

```
ödeme (toplam dönüş) = (1 − evAvantajı) / kazanmaOlasılığı
RTP = oyuncuya geri dönen pay; ev avantajı = 1 − RTP
```

Masalarda ev avantajı kural seçimiyle, makinelerde RTP kaydırıcısıyla
ayarlanır. Hedefler MASTER aralıklarıdır: slot %85–95, crash/mines %92–97,
çark ev avantajı %10–20, rulet %2,7 / %5,26, blackjack %0,5 / %2,0,
video poker %0,5 / %2,7 / ~%5. Video poker 9/6 tablosu bu bandın dışındadır
(MASTER'ın bilinçli "dürüst masa" istisnası, Bölüm 10.9).

Ölçüm sonuçları Bölüm 12'dedir.

### 10.1 Hi-Lo

Açık kart sonrası deste 51 karttır: yüksek kartlar `(13−rank)×4`, alçak
kartlar `(rank−1)×4`, eşit kart 3 (`hilo_counts`). Oyuncu olasılığı yüksek
yönü seçer. İki eşitlik kuralı vardır:

- Eşit kartta ev kazanır (%5 avantaj): `ödeme = 0,95 / pKazanma`
- Eşit kartta bahis iade (%0 avantaj): `ödeme = (1 − 3/51) / pKazanma`,
  eşitlikte bahis geri verilir.

| Açık kart | Yüksek olasılık | Alçak olasılık | Ödeme (ev kazanır) | Ödeme (iade) |
| --- | --- | --- | --- | --- |
| 1 | 48/51 (%94,1) | 0 | 1,01 | 1,00 |
| 3 | 40/51 (%78,4) | 8/51 (%15,7) | 1,21 (yüksek) / 6,06 (alçak) | 1,20 / 6,00 |
| 7 | 24/51 (%47,1) | 24/51 (%47,1) | 2,02 | 2,00 |
| 10 | 12/51 (%23,5) | 36/51 (%70,6) | 1,35 (alçak) | 1,33 |
| 13 | 0 | 48/51 (%94,1) | 1,01 | 1,00 |

(Ödemeler iki ondalığa yuvarlanır; yuvarlatılmış çarpanlarla teorik RTP
ev kuralında %94,99, iade kuralında %99,92'dir.) Zincir oynamada her adım
avantaj çarpanını yeniden uygular; k adım sonra beklenen dönüş
`(1 − avantaj)^k` olur. Ölçüm tek adımlık oyundadır (Bölüm 12).
D-28 + BAL18-01 notu: sokakta Hi-Lo ayrı `street_standard` varyantıyla
oynanır (eşitlikte ev; 2 adım tavanı, adım kenarı 1 − √1,05 ≈ −%2,47).
**El RTP'si politikaya bağlıdır:** 2 adımda tam %105, tek adımda ≈%102,47.
Mekân masası yukarıdaki %5 kenarlı kuralda kalır ve adım tavanı yoktur;
Bölüm 11 örnek gecesi bu yüzden değişmez.

### 10.2 Sokak barbutu / street craps

İki zar toplamı 7'nin altı (%41,7, 15/36) veya üstü (%41,7) tahmin edilir;
toplam dönüş 2,00'dir.

| Toplam | 2 | 3 | 4 | 5 | 6 | 7 | 8 | 9 | 10 | 11 | 12 |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| Olasılık (36 üzerinden) | 1 | 2 | 3 | 4 | 5 | 6 | 5 | 4 | 3 | 2 | 1 |

| Kural seçimi | 7'de sonuç | RTP | Ev avantajı |
| --- | --- | --- | --- |
| Ev kazanır | Bahis gider | %83,33 | %16,67 |
| Yarısı iade | Bahsin yarısı geri | %91,67 | %8,33 |

Varsayılan masa kuralı `houseEdgeDefault` = 1/12 (yarı iade). Sokak barbutunda varsayılan varyant D-28 ile tam iadedir (`seven_full_refund`, RTP %100); yarı iade mekân masasının varsayılanıdır, ev kazanır varyantı yalnız açık seçimde kullanılır (HB paketi, H-05 kalanı).

### 10.3 Slot (`slotMachine`, RTP kaydırıcısı %85–95)

Üç makara bağımsızdır ve üçü de aynı ağırlıkları kullanır. Ödeme yalnız
üç aynı sembolde verilir. Kaydırıcı kesiklidir: üç hazır ağırlık setinden
birini seçer (arada değer üretilmez); varsayılan konum %90 setidir
(`SLOT_DEFAULT_PRESET`).

Ödeme tablosu (toplam dönüş, bahsin katı):

| Sembol | CHERRY | LEMON | BELL | BAR | SEVEN | DIAMOND |
| --- | --- | --- | --- | --- | --- | --- |
| 3 aynı sembol ödemesi | 8 | 12 | 20 | 50 | 120 | 800 |

Ağırlık setleri (her makarada 100 üzerinden):

| Kaydırıcı konumu | CHERRY | LEMON | BELL | BAR | SEVEN | DIAMOND | Teorik RTP |
| --- | --- | --- | --- | --- | --- | --- | --- |
| %85 | 37 | 27 | 19 | 10 | 5 | 2 | %85,00 |
| %90 (varsayılan) | 30 | 29 | 19 | 17 | 4 | 1 | %90,00 |
| %95 | 35 | 26 | 16 | 18 | 2 | 3 | %95,00 |

Kaydırıcının ağırlıkları nasıl değiştirdiği: %85→%90 geçişinde ağırlık
CHERRY ve DIAMOND/SEVEN'den BAR'a kayar (BAR üçlüsünün RTP katkısı
%5,0'ten %24,6'ya çıkar); %90→%95 geçişinde CHERRY ve DIAMOND'un payı
artar (CHERRY katkısı %21,6→%34,3, DIAMOND %0,1→%2,2). Setler tek
sembolle değil birlikte ayarlanmıştır; her setin teorik RTP'si bağımsız
hesaplanır (katkılar `minigames_mc.py` çıktısında da basılır).

### 10.4 Çarkıfelek (`wheelOfFortune`, 20 dilim)

Dilimler eşit olasılıklıdır. Çarpanlar toplam dönüş olarak yazılır:
0 kayıp, 1 bahis iadesi (kârsız), 2 ve üzeri net kazanç.

| Kural seçimi | Dilim dağılımı (çarpan × adet) | Teorik RTP | Ev avantajı |
| --- | --- | --- | --- |
| RTP %85 | 0×12, 1×5, 2×2, 8×1 | %85,00 | %15 |
| RTP %90 (varsayılan) | 0×12, 1×6, 2×1, 10×1 | %90,00 | %10 |

İki seçim de MASTER'ın %10–20 ev avantajı aralığındadır.

### 10.5 Crash / Roket (`crashMachine`, RTP kaydırıcısı %92–97)

Patlama noktası `C` şu dağılımla üretilir:

```
P(C >= x) = R / x        (x >= 1; R hedef RTP, örn. 0,95)
örnekleme: C = R / (1 − U), U ~ Düzenli(0,1); C < 1 ise C = 1,00
tavan: C en fazla 100,00 (CRASH_CAP)
```

x = 1 sınırında `1 − R` olasılıkla anında patlama vardır. Oyuncu m
çarpanda çıkarsa kazanma olasılığı `R/m`, ödeme m ve beklenen dönüş
her m için R'nin kendisidir.

| m | 1,5 | 2,0 | 3,0 | 5,0 | 10,0 |
| --- | --- | --- | --- | --- | --- |
| P(çıkış başarısı), R=0,95 | 0,633 | 0,475 | 0,317 | 0,190 | 0,095 |

Varsayılan kaydırıcı konumu R = 0,95 (`crashRtpDefault`); konumlar
0,92 / 0,95 / 0,97 olarak R'yi değiştirir, dağılım biçimi aynıdır.

### 10.6 Mines (`minesMachine`, RTP kaydırıcısı %92–97)

5×5 ızgarada M mayın vardır. Oyuncu mayına basmadan karo açar ve istediği
an çıkar. k güvenli açılış sonrası adil çarpan kombinatoriktir:

```
adilÇarpan(M,k) = C(25,k) / C(25−M,k) = Π_{i=0..k−1} (25−i) / (25−M−i)
uygulananÇarpan = adilÇarpan(M,k) × RTP (varsayılan ×0,95)
```

RTP çarpanı her k için aynı olduğundan beklenen dönüş, oyuncunun hangi
k'da çıktığından bağımsız RTP'ye eşittir. Mayın sayısı seçenekleri
M = 3 (düşük risk), 5 (standart, varsayılan), 10 (yüksek risk)'tur.

Uygulanan çarpanlar (RTP ×0,95 ile):

| Mayın | k=1 | k=3 | k=5 | k=8 | k=10 |
| --- | --- | --- | --- | --- | --- |
| 3 | 1,08 | 1,42 | 1,92 | 3,21 | 4,80 |
| 5 | 1,19 | 1,92 | 3,26 | 8,16 | 16,81 |
| 10 | 1,58 | 4,80 | 16,81 | 159,67 | 1.034,07 |

### 10.7 Rulet (`rouletteTable`)

| Kural seçimi | Göz sayısı | Tek sayı ödemesi | Kırmızı/siyah ödemesi | Teorik RTP | Ev avantajı |
| --- | --- | --- | --- | --- | --- |
| Avrupa (tek sıfır) | 37 | 35'e 1 (toplam 36) | 1'e 1 (toplam 2) | %97,30 | %2,70 |
| Amerikan (çift sıfır) | 38 | 35'e 1 (toplam 36) | 1'e 1 (toplam 2) | %94,74 | %5,26 |

Tüm bahis türlerinde RTP aynıdır: `kazanmaOlasılığı × toplamÖdeme`.
Varsayılan masa kuralı Avrupa'dır. Ölçüm kırmızı bahsiyle yapılmıştır
(Bölüm 12); tek sayı bahsi aynı RTP'yi daha yüksek dağılımla verir.

### 10.8 Blackjack (`blackjackTable`)

Basit kural seti: 6 deste; dağıtıcı soft 17'de durur; surrender yok;
double ilk iki kartta ve temel stratejiye göre (sert 9–11'de, yumuşak
13–18'de dağıtıcı 3–6 gösterirken); split oyun içinde serbesttir.
Ödeme seçimi ev avantajını belirler:

| Ödeme seçimi | Blackjack ödemesi | Tasarım ev avantajı (split dahil temel strateji) |
| --- | --- | --- |
| 3:2 (varsayılan dürüst masa) | 3/2 | ~%0,5 |
| 6:5 | 6/5 | ~%2,0 |

Mekân ekonomisinde masanın varsayılan kuralı 6:5'tir
(`houseEdgeDefault` = 0,02; BAL18-05: katalog ve `MiniGameDefaults`
varyant sırası da 6:5 ilk sırada olacak şekilde hizalandı, 3:2 açık seçim
olarak ikinci sırada kalır). Monte Carlo ölçümü split'siz basit
stratejiyle koşulmuştur; bu, RTP'nin alt sınırıdır (Bölüm 12).
Temel strateji tablosu `minigames_mc.py` içindeki `bj_decide`
fonksiyonundadır (sert/yumuşak toplamlara göre dur/çek/iki kat).

### 10.9 Video poker (`videoPokerMachine`, Jacks or Better)

Birim bahis başına tam ödeme tabloları (diğer tüm kategoriler üç tabloda
aynıdır; fark yalnızca Full House ve Flush satırlarındadır):

| El | 9/6 | 8/5 | 6/5 |
| --- | --- | --- | --- |
| Royal Flush | 800 | 800 | 800 |
| Straight Flush | 50 | 50 | 50 |
| Four of a Kind | 25 | 25 | 25 |
| Full House | **9** | **8** | **6** |
| Flush | **6** | **5** | **5** |
| Straight | 4 | 4 | 4 |
| Three of a Kind | 3 | 3 | 3 |
| Two Pair | 2 | 2 | 2 |
| Jacks or Better | 1 | 1 | 1 |
| Diğer | 0 | 0 | 0 |

Royal Flush ödemesi için iki gösterim vardır: tek jetonda 800; en yüksek
bahiste gerçek makinelerdeki gibi 4.000. MASTER'ın verdiği RTP'ler
(%0,5 / %2,7 / ~%5 ev avantajı) 4.000'lik gösterimledir. Bu dokümanın
oyun içi tablosu 800'lük gösterimi kullanır; fark
`3200 × P(royal) ≈ %0,49` puandır.

| Tablo | Başvuru RTP (royal 4.000) | Başvuru RTP (royal 800) | Ev avantajı (800 ile) |
| --- | --- | --- | --- |
| 9/6 | %99,54 | %99,05 | %0,95 |
| 8/5 | %97,29 | %96,80 | %3,20 |
| 6/5 | %95,00 | %94,51 | %5,49 |

Mekân ekonomisinde makinenin varsayılan tablosu 6/5'tir
(`houseEdgeDefault` ≈ 0,0556). Ölçümde kullanılan strateji öncelik
sıralı yaklaşık-optimal tutma listesidir (pat el > 4'lü royal > 3 as >
4'lü straight flush > 3'lü royal > üçlü > 4'lü flush > iki çift >
J-üzeri çift > 3'lü straight flush > açık sıra > düşük çift > yüksek
kartlar); ayrıntısı `vp_decide_hold` fonksiyonundadır.

---

## 11. Örnek gece (D-03 doğrulaması)

Senaryo (D-27 açılışı): 1. basamak, ilk mekân paketindeki 1 Hi-Lo masası,
1 krupiye (yetenek 3, $50/gece), itibar 40, ev avantajı %5, başka eşya yok.
`tools/balance/example_night.py` çıktısı birebir:

```
Adım 1 - Talep:
  taban müşteri (basamak 1)       = 8
  itibar çarpanı 0,5+40/100       = 0,90
  cazibe puanı (1 masa × +2)      = 2
  cazibe çarpanı 1+2×0,12         = 1,24
  ham talep                       = 8,93
  kapasite (1 masa × 4)           = 4
  gelen müşteri                   = 4

Adım 2 - Müşteri başına bahis hacmi:
  esnaf payı %35, ort bütçe $100 × risk 1,0 = $100
  turist payı %25, ort bütçe $200 × risk 1,5 = $300
  kumarbaz payı %40, ort bütçe $250 × risk 2,0 = $500
  ağırlıklı ortalama (bütçe × risk)  = $310
  Liman bütçe çarpanı 0,90           = $279
  Hi-Lo hacim çarpanı 1,8            = $502 / müşteri
  toplam bahis hacmi                 = 4 × $502 = $2.009

Adım 3 - Gelir:
  ev avantajı (eşit kartta ev)    = %5
  krupiye kaybı (yetenek 3)       = %2
  brüt gelir = $2.009 × %5 × 0,98 = $98,43

Adım 4 - Gider:
  kira (basamak 1 taban)          = $20
  maaş (1 krupiye × $50)          = $50
  işletme gideri (Hi-Lo masası)   = $0
  toplam gider                    = $70

NET KÂR = $98,43 − $70 = $28,43     (D-03 aralığı $20–$60 içinde)
```

Duyarlılık (aynı formüller, itibar 20, Liman ×0,9, ev %5): 1 masa yetenek 1
krupiye ($30) → +$46; 1 masa yetenek 3 krupiye ($55) → +$23; 2 masa
yetenek 3 krupiye ($55) ×2 → yaklaşık +$67 (erken genişleme ödülü, kapasite 8'e
çıktığı için D-03'ün tek-masa açılış aralığının üstüne taşar); yetenek 5
krupiye ($65 tavan, D-27) tek masada kârı yemez. Talep 1 masada kapasitenin
(4) üstünde kaldığından itibar yaklaşık 20'ye inse de gelen müşteri
değişmez.
MASTER'daki eski örnek gecenin −$101 sonucu bu değerlerle geçerliliğini
yitirmiştir (D-03).

---

## 12. Monte Carlo sonuçları

Yöntem: `tools/balance/minigames_mc.py`, seed `20261214`, yalnızca Python
standart kitaplığı. Slot, çarkıfelek, crash, mines, rulet, Hi-Lo ve sokak
barbutu 1.000.000 tur; blackjack ve video poker 200.000 el koşulmuştur.
Blackjack ölçümü split'siz basit stratejiyle, video poker öncelik sıralı
yaklaşık-optimal tutma stratejisiyle yapılmıştır. Aynı komut aynı sonucu
üretir.

| Oyun | Düzen / strateji | Hedef (teorik/başvuru) RTP | Ölçülen RTP | Fark (puan) |
| --- | --- | --- | --- | --- |
| Slot, %90 seti | 3 makara, 3 aynı sembol | %90,00 | %90,04 | +0,04 |
| Çarkıfelek, %90 seti | 20 dilim | %90,00 | %90,55 | +0,55 |
| Crash | çıkış 2,00×, R=0,95 | %95,00 | %95,03 | +0,03 |
| Mines | 5 mayın, 5. açılışta çıkış | %95,00 | %94,89 | −0,11 |
| Rulet Avrupa | kırmızı bahsi | %97,30 | %97,27 | −0,03 |
| Rulet Amerikan | kırmızı bahsi | %94,74 | %94,83 | +0,09 |
| Hi-Lo | eşitlikte ev (tek adım) | %94,99 | %94,97 | −0,01 |
| Hi-Lo | eşitlikte iade (tek adım) | %99,92 | %99,88 | −0,03 |
| Sokak barbutu | 7'de ev (2,00 ödeme) | %83,33 | %83,32 | −0,01 |
| Sokak barbutu | 7'de yarısı iade | %91,67 | %91,65 | −0,01 |
| Blackjack 3:2 | split'siz basit strateji | %99,40 (başvuru) | %98,69 | −0,71 |
| Blackjack 6:5 | split'siz basit strateji | %98,00 (başvuru) | %97,34 | −0,66 |
| Video poker 9/6 | yaklaşık-optimal tutma, royal 800 | %99,05 (başvuru) | %99,00 | −0,05 |
| Video poker 8/5 | yaklaşık-optimal tutma, royal 800 | %96,80 (başvuru) | %96,86 | +0,06 |
| Video poker 6/5 | yaklaşık-optimal tutma, royal 800 | %94,51 (başvuru) | %94,55 | +0,04 |

Yorumlar:

- Çarkıfelekteki +0,55 puan sapma örnekleme gürültüsüdür: dilim
  ödemelerinin standart sapması tur başına yaklaşık 2,17 olduğundan
  1.000.000 turda standart hata yaklaşık 0,22 puandır; sapma bunun
  yaklaşık 2,5 katıdır ve tek tohumda görülebilir.
- Blackjack farkının ana nedeni strateji basitleştirmesidir: split ve
  surrender yoktur. Split dahil temel strateji literatür değerleri
  3:2 için ~%99,4, 6:5 için ~%98,0 RTP'dir; oyun içi tasarım avantajları
  (%0,5 / %2,0) bu değerlere dayanır, ölçüm alt sınırdır.
- Video poker gecikmeli nadir eller (Royal Flush 800, Straight Flush 50)
  nedeniyle yüksek dağılımlıdır; 200.000 elde ortak hata yaklaşık
  ±0,8 puandır. Ölçülen değerlerin başvuruya bu kadar yakın çıkması,
  tutma stratejisinin yaklaşık-optimal olduğunu destekler.
- Crash'te `P(crash ≥ 10)` ölçümü 0,0956, teorik 0,0950'dir.

---

## 13. Tempo simülasyonu (60 gece)

> **Yeniden koşulacak.** Aşağıdaki sonuçlar sokak fazıyla başlayan eski
> akışa aittir. $3.000 başlangıçlı ve çıraklı 200 koşuluk tablo,
> `night_sim.py` yeni akışa uyarlanınca (#214) buraya yazılır.

Yöntem: `tools/balance/night_sim.py`, seed `20261214`, 200 koşu. Her koşu
60 gecedir; ilk koşunun gece gece izi script çıktısında basılır.

Varsayılan oyuncu stratejisi:

1. Sokak fazında Hi-Lo hilesiyle bahsi kasanın %15'i (en az $10, en fazla
   $400; D-27) olarak 12 el oynar; kasa $3.000'a ulaşınca mekânı alır. İlk iki
   mekan gecesinde yalnız açılıştaki 2 Hi-Lo masası çalışır (D-03'teki
   küçük kâr başlangıcı); genişleme alımları 3. geceden başlar.
2. Alım sırası: barbut masası, boya/tabela, çarkıfelek, zemin, slot,
   neon, slot, elektrik, slot, avize, duvar, tuvalet (1. basamak);
   elektrik, blackjack, rulet, crash, mines, boya/tabela, zemin,
   teknisyen, slot, çarkıfelek, crash, mines (2. basamak); video poker,
   sahne, sanatçı ve diğer personel/odalar (3. basamak). Bar, VIP oda,
   kasa odası gibi büyük harcamalar 3. basamağa bırakılır. Pahalı
   roller yalnız kasa eşiklerinin üstündeyse alınır.
3. Her alımdan sonra en az bir gecelik sabit giderin %75'i kadar yedek
   bırakılır. Taşınma eşiğinin $2.500 altına gelince yeni alımlar durur
   (elektrik tadilatı dışında) ve para taşınmaya biriktirilir.
4. Isı 70'i bulunca 20 ısı düşürmek için $800 önleyici rüşvet ödenir.
   1→2 taşınması ilk eşik gecesinde yapılır; eski mekân %60'ına satılır.
   2→3 taşınmasında Müdür atanır ve eski mekân pasif bırakılır
   (Bölüm 9). Borç yalnız kasa eksiye düştüğünde Bölüm 8 kurallarıyla
   alınır; 200 koşunun hiçbirinde gerek olmamıştır.

Sonuçlar (200 koşu, BAL18-07 ROI değişiklikleri öncesi baseline):

| Ölçü | Ortalama | Medyan | p25 | p75 | Min | Maks |
| --- | --- | --- | --- | --- | --- | --- |
| $500 şehir haritası açılış gecesi | 3,7 | 3 | 3 | 4 | 1 | 9 |
| İlk mekân paketi ($1.900) gecesi | 7,7 | 8 | 6 | 9 | 3 | 14 |
| Mekân alım gecesi (sokak fazı sonu, $3.000 hazır kasa) | 8,8 | 9 | 7 | 10 | 4 | 14 |
| 2. basamak ilk gecesi | 30,2 | 30 | 28 | 32 | 24 | 36 |
| 3. basamak ilk gecesi | 43,8 | 44 | 41 | 46 | 37 | 51 |
| 60. gecede kasadaki para ($) | 62.759 | 63.101 | 52.324 | 73.397 | 19.897 | 103.151 |

D-27 doğrulaması (200 koşu, aynı tohum): $500 medyanı **3. gece**
(2–5 aralığında), ilk mekân paketi ($1.900) medyanı 8. gece.
- İlk mekân gecesi = alım + 1; medyan 10. gece, koşuların %13'ünde
  4–7 aralığındadır. Simülasyon stratejisi $3.000 hazır kasayı beklediği
  için P3 hedefinin (ilk mekân 4–7. gece) gerisindedir; oyuncu $1.500
  mekân + $400 masa paketini medyan 8. gecede alabilir. Dört oyunlu
  sokak rotasyonu bu basitleştirilmiş Hi-Lo-only simden hızlıdır
  (inceleme Bölüm 6'daki Monte Carlo: $1.500 medyanı 4–6. gece).
- 2. basamak: medyan 30. gece. `~20` hedefine göre yaklaşık 10 gece
  geridedir; ancak MASTER tempo planındaki 2. basamak faz penceresi
  (21–40. geceler) içindedir. 18–22 aralığında olma oranı %0'dır.
- 3. basamak: medyan 44. gece. `~40` hedefine göre yaklaşık 4 gece
  geridedir; koşuların %33'ü 38–42 aralığındadır.
- İflas/oyun sonu (baskın veya haciz): **0/200**. Kasa eksiye düşen ve
  borç alan koşu: **0/200**.

İlk koşunun kilometre taşları: $500 3. gece, ilk mekân paketi 7. gece,
mekân alımı 8. gece, ilk mekân gecesi 9, 2. basamak 26. gece,
3. basamak 39. gece. Simülasyon açılışı (2 masa, yetenek 1 krupiye)
ilk iki mekân gecesinde izde +$93 ve +$46 yazar; D-03'ün tek-masalı
açılış senaryosu Bölüm 11'dedir (+$28,43).

**BAL18-07/01/03 sonrası yeni baseline (200 koşu, aynı tohum):** $500 açılış
medyanı 4. gece (p25 3, p75 5), $1.900 paketi medyanı 9. gece (p25 7, p75 11),
mekân alımı medyanı 10. gece; 2. basamak ilk gecesi medyan **59** (p25 58,
p75 60, min 55, maks 60), 3. basamak 60 gecede veri yok; 60. gece kasa medyanı
~$2.537 (p25 ~$1.576, p75 ~$4.192). Yani ROI bandına çekilen T1 eşyaları
(özellikle Barbut geliri ve Slot gideri) eski varsayılan alım sırasında
birikimi yavaşlatır ve T2/T3 hedefleri 60 geceye sığmaz. Bu, yukarıdaki
tablonun yerine geçen yeni gerçekliktir; tempo hedeflerine dönüş için
T1/T2 gelir kaldıraçlarının (`attractionDemandPerPoint`, erken `handleFactor`
veya taşınma eşiği) yeniden kalibre edilmesi gerekir (BAL18-10 — kullanıcı
kararı).

Kalan gecikmenin nedeni aritmetiktir: 2. basamağa taşınma $6.000 bedel
artı yaklaşık $6.000'lik ilk yatırım demektir; itibar ve talep ilk
gecelerden itibaren ancak kademeli büyür. Bu boşluğu kapatmanın
kaldıraçları `handleFactor`, `attractionDemandPerPoint` ve alım sırasıdır;
ancak bunlar geç oyunda kasanın gereğinden hızlı büyümesine yol açar
(60. gece medyan kasa $63.101). Bu dokümandaki değerler bu takası bilerek
seçer: tempo hedeflerinin faz pencereleri içinde kalınır, iki eşik de
hedefin bir miktar gerisindedir. Playtest sonrası düzeltme istenirse ilk
bakılacak yer `attractionDemandPerPoint` ve erken oyun
`handleFactor` değerleridir.

---

## 14. Varsayımlar ve basitleştirmeler

1. **Cazibe ölçekleme:** MASTER formülündeki `(1 + Dekor)` çarpanı puan
   başına 0,12 ve tavan 3,2 ile ölçeklenmiştir (Bölüm 2.1). D-04'ün
   tanımı (Dekor = cazibe puanı) korunur, ölçek bu dokümanda tanımlanır.
2. **Mahalle bütçe çarpanı:** Liman 0,9 / Çarşı 1,0 / Sahil 1,15. MASTER
   Liman'ın bütçesinin düşük, Sahil'in turist ve balina getirdiğini
   söyler; sayısal çarpan bu dokümanın önerisidir.
3. **Hacim çarpanları ve tavanlar:** `handleFactor` oyunun tur sayısı ve
   ortalama bahsini birleştirir; `handleCapPerCustomer` tek gecede tek
   müşterinin çevirebileceği tutarı sınırlar. MASTER formülündeki
   `bütçe × risk` tabanı Hi-Lo'da D-27 ile 1,8 çarpanıyla korunur; örnek gece
   bu tabanla hesaplanır.
4. **Bar geliri:** müşteri başına $18 brüt harcama ve %60 net pay,
   garsonla %25 artış (BAL18-09; önceki $14 / %10). MASTER barın içki geliri
   verdiğini söyler, tutarı vermez.
5. **Sokak fazı:** el sayısı (12), bahis oranı (%15, D-27) ve hile başarı/
   yakalanma şansları bu dokümanın ayar değerleridir. Tempo simülasyonunda
   (Bölüm 13) yalnız Hi-Lo oynanır; D-28 sokak oranları ve Necmi ödemesi
   Bölüm 3'teki `street_sim.py` ile dört oyunlu dürüst/hileli profillerde
   ölçülür. Oyun içi yakalanma şansı bahis büyüklüğü ve dikkatle
   ölçeklenir (MASTER kuralı); tempo simülasyonunda sabittir.
6. **Açılış:** mekân alındığında 4 çöp yığını ($120) olduğu varsayılır ve
   2 krupiye yetenek 1, $30 ile başlar. İlk iki gece genişleme alınmaz.
7. **Olaylar (simülasyon):** kavga şansı
   `clamp(0,06 + müşteri×0,001 − güvenlik×0,002, 0,01, 0,25)`, kavga hasarı
   $50 ve ısısı 5–15; soygun şansı kasada $1.000 üstü ve güvenlik 20
   altındayken %1,5, kaybı kasanın %10'u (kasayla yarı yarıya). Dayanıklılık
   standart kalitede 4 puan/gece düşer. Bu olay sayıları tempo
   simülasyonunun basitleştirmesidir; oyun içi olay tablolarının
   (MASTER Bölüm "Olay sistemi") yerini almaz, gece ekonomisinin ortalama
   yükünü temsil eder.
8. **Personel durumu:** moral/yorgunluk sayıları (Bölüm 6) tasarım
   sabitidir; tempo simülasyonu moral ve yorgunluğu işletmez, kadro
   giderleri ve krupiye kaybı üzerinden hesaplar.
9. **Taşınma:** odalar ve tadilatlar yeni mekâna geçmez. Satış geliri
   1→2'de bedelin %60'ı kadardır. 2→3'te Müdür atanırsa satış yapılmaz;
   pasif net Bölüm 9 formülüyle hesaplanır ve son 7 gecenin ortalama brüt
   geliri taban alınır.
10. **Borç:** banka limiti için mekân değeri, alım bedeli ve sahip olunan
   eşyaların standart fiyatları toplamıdır. Simülasyonda varsayılan
   strateji borca hiç düşmemiştir; borç kuralları (Bölüm 8) yine de
   tasarım tablosu olarak tam verilir.
11. **Blackjack ölçümü:** Monte Carlo split'siz basit strateji koşar.
   Oyun içi masa split'e izin verir; tasarım ev avantajları split dahil
   literatür değerleridir (Bölüm 10.8). Video poker ölçümü
   yaklaşık-optimal tutma listesiyle ve royal 800 gösterimiyle yapılır.
12. **Kredi ve ısı ilişkisi:** komiser ilişkisi iyi olduğunda rüşvetin
   $200 başına 7 ısı düşürdüğü varsayılır; tempo simülasyonu ilişkiyi
   sabit (kötü) tutup $200/5 ısı uygular. İlişki değeri komiser panelinde
   görünür ikincil değerdir (D-02).

---

## 15. Scriptler

| Dosya | İş | Varsayılan koşu |
| --- | --- | --- |
| `tools/balance/balance_config.py` | Bu dokümanın Python karşılığı sabitler; diğer scriptler bunu okur. | – |
| `tools/balance/minigames_mc.py` | Teorik RTP'ler ve Monte Carlo (1.000.000 tur / 200.000 el). `--quick` kısa deneme, `--games slot,wheel` kısmi koşu, `--seed` / `--rounds` / `--hands` ayarı. | ~60 sn |
| `tools/balance/night_sim.py` | 60 gecelik tempo simülasyonu (200 koşu özeti + ilk koşu izi). `--runs`, `--seed` ayarı. | ~30 sn |
| `tools/balance/street_sim.py` | Sokak fazı dürüst/hileli profil simülasyonu, $500'e gece sayısı (varsayılan 1.000 koşu). `--runs`, `--seed`, oran/bahis aşımları (`--stipend 0` vb. D-27 öncesi taban için). | ~5 sn |
| `tools/balance/example_night.py` | D-03 örnek gecesini adım adım basar. | anında |

Üç script de `python tools/balance/<isim>.py` biçiminde çalışır ve
yalnızca Python standart kitaplığını kullanır.

---

## 16. BalanceConfigData eşleme tablosu

Bu dokümandaki camelCase anahtarların Unity tarafındaki karşılıkları
`Assets/_Project/Scripts/Core/Contracts/ContentDefinitions.cs` içindeki
`BalanceConfigData` ve ilişkili tanım DTO'larına (PascalCase) göre aşağıda
listelenir. Durum işaretleri: **✓** alan var ve değer aynı; **⚠** alan var
ama değer/birim/model farkı var (notta belirtilir); **→** alan
`BalanceConfigData`'da değil, belirtilen tanım DTO'sundadır; **✚ yeni
alan önerisi** — karşılığı yoktur, `docs/ARCHITECTURE.md` kuralı gereği
yeni denge sabiti önce `BalanceConfigData`'ya (eşya/oyun başına ise ilgili
tanım DTO'suna) alan olarak eklenir, sonra SO'ya yansıtılır. Eşya, oda,
personel, arşetip ve oyun anahtarları (örn. `hiLoTable`, `dealer`) alan
değil içerik `Id`'leridir; karşılıkları tabloda alan bazında verilmiştir.

### 16.1 Genel, mekân ve talep sabitleri (Bölüm 1–2)

| BALANCE anahtarı | Karşılık | Durum |
| --- | --- | --- |
| `totalNights` | `BalanceConfigData.TotalNights` | ✓ 60 |
| `startingCash` | `BalanceConfigData.StartingCash` | ✓ 3.000 |
| `startingReputation` | `BalanceConfigData.StartingReputation` | ✓ 20 |
| `startingHeat` | `BalanceConfigData.StartingHeat` | ✓ 0 |
| `startingCustomerTrust` | `BalanceConfigData.StartingCustomerTrust` | ✓ 50 |
| `startingCreditScore` | `BalanceConfigData.StartingCreditScore` | ✓ 50 |
| `baseCustomersByTier[1..3]` | `BalanceConfigData.BaseCustomersTier1/2/3` | ✓ 8 / 14 / 22 (dizi yerine üç alan) |
| `venueAcquisitionPrice[tier]` | `VenueDefinitionData.PurchasePrice` | → mekân başına (1.500 / 6.000 / 15.000) |
| `venueBaseRentPerNight[tier]` | `VenueDefinitionData.BaseRentPerNight` | → ⚠ DTO yer tutucu varsayılanı 60; mekân başına 20 / 90 / 220 yazılmalı |
| `maxRoomsByTier` | `VenueDefinitionData.MaxRooms` | → 3 / 6 / 9 |
| `venueNeighborhood` | `VenueDefinitionData.Neighborhood` | → Liman=`Harbor`, Çarşı=`Market`, Sahil=`Seaside` |
| `venueHeatMultiplier[1..3]` | `BalanceConfigData.HeatMultiplierHarbor/Market/Seaside` | ✓ 1,5 / 1,0 / 0,8 |
| `venueBudgetMultiplier` | — | ✚ yeni alan önerisi: `VenueBudgetMultiplierHarbor/Market/Seaside` (0,9 / 1,0 / 1,15) |
| `venueBaseSecurity` | — | ✚ yeni alan önerisi: `BaseSecurityTier1/2/3` (5 / 15 / 25) |
| `venueBasePrivacy` | — | ✚ yeni alan önerisi: `BaseConcealmentTier1/2/3` (5 / 12 / 20; Contracts gizliliğe `Concealment` der) |
| `attractionDemandPerPoint` | — | ✚ yeni alan önerisi: `AttractionDemandPerPoint` (0,12; Bölüm 2.1 ölçeklemesi) |
| `attractionDemandFactorCap` | — | ✚ yeni alan önerisi: `AttractionDemandFactorCap` (3,2) |
| `machineLimitWithoutElectrical` | `BalanceConfigData.MaxMachinesWithoutElectrical` | ✓ 2 |
| `machineItemKeys` | `ItemDefinitionData.IsMachine` | → liste yerine eşya işareti |
| `openingTrashPilesByTier` | `VenueDefinitionData.InitialTrashPileCount` | → 4 / 2 / 0 (D-30 A ile geçersiz; kod M15'te silinir) |

### 16.2 Arşetipler, memnuniyet ve bar (Bölüm 2.2, 2.4, 2.5)

| BALANCE anahtarı | Karşılık | Durum |
| --- | --- | --- |
| `budgetMin` / `budgetMax` | `CustomerArchetypeData.BudgetMin` / `BudgetMax` | → ⚠ DTO yer tutucu varsayılanı yalnız esnaf içindir; Bölüm 2.4 tablosu arşetip başına yazılmalı |
| `riskAppetite` | `CustomerArchetypeData.RiskAppetite` | → |
| `tolerancePercent` | `CustomerArchetypeData.HouseEdgeTolerance` | → ⚠ birim farkı: BALANCE % (8), DTO kesir (0,08) |
| `sensitivityPerPercentPoint` | `CustomerArchetypeData.SatisfactionSensitivity` | → ⚠ DTO varsayılanı 1,0; BALANCE arşetip başına 2,5–6,0 ister (aşağıdaki global alanla da çakışır) |
| `archetypeMixByTier` | `CustomerArchetypeData.Weight` | → oranlar ağırlığa çevrilir (örn. basamak 1: 35/25/40); balina VIP koşulu `MinTier`/`SpecialBehaviorCode` ile |
| `satisfactionBase` | — | ✚ yeni alan önerisi: `SatisfactionBase` (80) |
| `satisfactionFloor` / `satisfactionCeiling` | — | ✚ yeni alan önerisi: `SatisfactionFloor` (5) / `SatisfactionCeiling` (95) |
| `comfortBonusPerPoint` | `BalanceConfigData.SatisfactionComfortBonusPerPoint` | ⚠ DTO 0,4; BALANCE 0,25 (DTO'daki `SatisfactionSecurityBonusPerPoint`=0,2'nin BALANCE formülünde karşılığı yoktur) |
| `comfortBonusCap` | — | ✚ yeni alan önerisi: `SatisfactionComfortBonusCap` (10) |
| `generosityBonusPerPercentPoint` | — | ✚ yeni alan önerisi: `SatisfactionGenerosityBonusPerPercentPoint` (1,5) |
| `generosityBonusCap` | — | ✚ yeni alan önerisi: `SatisfactionGenerosityBonusCap` (8) |
| `dealerSkillSatisfactionBonusPerPoint` | — | ✚ yeni alan önerisi: `SatisfactionDealerSkillBonusPerPoint` (1,5) |
| `reputationChangeDivisor` | — | ✚ yeni alan önerisi: `ReputationChangeDivisor` (10) |
| `barGrossSpendPerCustomer` | `BalanceConfigData.BarGrossSpendPerCustomer` | ✓ 18 (BAL18-09) |
| `barNetMarginFraction` | — | ✚ yeni alan önerisi: `BarNetMarginFraction` (0,60) |

### 16.3 Sokak fazı (Bölüm 3)

D-29 ile kaldırıldı. `BalanceConfigData` ve `BalanceConfig.asset` içinde
sokak alanı yoktur; Bölüm 3'teki anahtarlar için yeni alan açılmaz.

### 16.4 Eşya, oda, tadilat ve personel alanları (Bölüm 4–6)

| BALANCE anahtarı | Karşılık | Durum |
| --- | --- | --- |
| `price` | `ItemDefinitionData.PriceStandard` | → |
| `nightlyOperatingCost` | `ItemDefinitionData.NightlyUpkeep` | → |
| `capacity` | `ItemDefinitionData.Capacity` | → |
| `attraction` / `comfort` / `security` | `ItemDefinitionData.Attraction` / `Comfort` / `Security` | → |
| `privacy` | `ItemDefinitionData.Concealment` | → (neon -4 dahil) |
| `handleFactor` | — | ✚ yeni alan önerisi: `ItemDefinitionData.HandleFactor` (Bölüm 2.2 hacim çarpanı; mimari formülde henüz yoktur) |
| `handleCapPerCustomer` | — | ✚ yeni alan önerisi: `ItemDefinitionData.HandleCapPerCustomer` |
| `houseEdgeDefault` | `RuleVariantData.HouseEdge` / `GameDefinitionData.DefaultRtp` | → masa kuralında kesir, makinede RTP olarak yazılır |
| `requiresDealer` | `ItemDefinitionData.RequiresDealer` | → |
| `breakable` | `ItemDefinitionData.CanBreak` | → |
| `minTier` | tanımlı DTO'nun `MinTier` alanı | → (`ItemDefinitionData`, `RoomDefinitionData`, `RenovationDefinitionData`, `StaffRoleData`, `CustomerArchetypeData`) |
| `footprint` | `ItemDefinitionData.WidthCells` / `HeightCells` | → "2x2" iki alana ayrılır |
| `qualityPriceMultiplier` | `BalanceConfigData.QualityPriceMultiplierCheap/Standard/Luxury` | ✓ 0,6 / 1,0 / 2,0 |
| `qualityEffectMultiplier` | — | ✚ yeni alan önerisi: `QualityEffectMultiplierCheap/Standard/Luxury` (0,7 / 1,0 / 1,3) |
| `durabilityDecayPerNight` | `ItemDefinitionData.DurabilityLossPerNight` | → ⚠ tek değer (DTO 5); BALANCE kalite bazlı 8/4/2 ister — standart değer 4 olmalı veya kalite bazlı alan eklenmeli |
| `repairCostFractionOfPrice` | `BalanceConfigData.RepairCostRatio` | ✓ 0,20 |
| `breakageThresholdDurability` | — | ✚ yeni alan önerisi: `BreakageThresholdDurability` (30) |
| `setupCost` | `RoomDefinitionData.InstallCost` / `RenovationDefinitionData.Cost` | → (çöp yığını: `IsPerTrashPile` + `Cost`) |
| `rentIncreasePerNight` | `RoomDefinitionData.NightlyRentIncrease` | → (basamaklı `facade` değerleri basamak başına ayrı tanım ister) |
| oda/tadilat etki alanları (`attraction`, `comfort`, `security`, `privacy`) | `RoomDefinitionData.*Bonus` / `RenovationDefinitionData.*Bonus` | → (`ConcealmentBonus` gizlilik içindir) |
| `salaryMin` / `salaryMax` | `StaffRoleData.WageMin` / `WageMax` | → ✓ WP5 `StaffRoleDefaults` aralıkları Bölüm 6 ile aynı |
| `dealerSalaryBySkill` | — | simülasyon stratejisi örneğidir; DTO alanı önerilmez (aday maaşı aralıktan çekilir) |
| `apprenticeSalary` | — | ✚ yeni alan önerisi: `ApprenticeWagePerNight` (20; onaydan sonra #217) |
| `dealerLossRateBySkill` / `dealerLossPerSkillPoint` | — | ✚ yeni alan önerisi: `DealerLossPerSkillPoint` (0,01) |
| `staffMoraleDropBelowThreshold` | `BalanceConfigData.LowMoraleThreshold` | ✓ 30 |
| `defaultStaffHires` | — | simülasyon stratejisidir; DTO alanı önerilmez |
| `performerAttractionPerNight` | — | ✚ yeni alan önerisi: `PerformerAttractionPerNight` (15) |
| `accountantExpenseDiscountFraction` | — | ✚ yeni alan önerisi: `AccountantExpenseDiscountFraction` (0,05) |
| `fightDamageCash` | — | ✚ yeni alan önerisi: `FightDamageCash` (50; Bölüm 14/7 simülasyon olayı) |

Personel kimlik notu: BALANCE/`balance_config.py` anahtarı `performer` olan
rol, WP5 `StaffRoleDefaults`'ta `artist` (`StaffRoleKind.Artist`) olarak
tanımlıdır; `manager` rolü ise BALANCE'da basamak 2'den itibaren alınabilir
(Bölüm 9, D-12 gerekçesi), WP5 tablosunda `MinTier`=3'tür — iki tanımdan
biri güncellenmelidir.

### 16.5 Isı, borç, taşınma ve pasif mekân (Bölüm 7–9)

| BALANCE anahtarı | Karşılık | Durum |
| --- | --- | --- |
| `heatTierBasePerNight` | `BalanceConfigData.BaseHeatTier1/2/3` | ✓ 2 / 4 / 6 |
| `heatPerRiggedItemPerNight` | `BalanceConfigData.HeatPerRiggedTable` | ✓ 6 (masa ve makine) |
| `heatPerThousandProfit` | `BalanceConfigData.HeatPerThousandProfit` | ✓ 1 |
| `heatPerFightOrPoliceIncident` (5–15 aralığı) | — | ✚ yeni alan önerisi: `HeatPerIncidentMin` (5) / `HeatPerIncidentMax` (15) |
| `heatBribeCashPerFiveHeat` | `BalanceConfigData.BribeCashPerHeatReductionPoint` + `BribeHeatReductionPerStep` | ✓ $200/5 ısı = $40/puan, adım 5 |
| `heatBribeGoodRelationCashPerSevenHeat` | `BalanceConfigData.BribeHeatReductionGoodRelation` | ✓ $200 başına 7 |
| `cleanNightHeatDecay` | `BalanceConfigData.HeatReductionCalmNight` | ✓ büyüklük 3 (BALANCE −3 yazar) |
| `privacyHeatReductionPerPoint` | — | ✚ yeni alan önerisi: `ConcealmentHeatReductionPerPoint` (0,02) |
| `privacyHeatReductionCap` | `BalanceConfigData.ConcealmentMaxHeatReductionRatio` | ✓ 0,50 |
| `raidHeatThreshold` | — | ✚ yeni alan önerisi: `RaidHeatThreshold` (100) |
| `raidBribeCashFraction` | — | ✚ yeni alan önerisi: `RaidBribeCashFraction` (0,5) |
| `preventiveBribeHeatTrigger` | — | simülasyon stratejisi eşiğidir (70); oyun içi politika alanı önerilmez |
| `relocationHeatHalving` | `BalanceConfigData.RelocationHeatRatio` | ✓ 0,5 |
| `bankLoanMaxFractionOfVenueValue` | — | ✚ yeni alan önerisi: `BankLoanMaxFractionOfVenueValue` (0,50) |
| `bankLoanInterestRatePerTerm` | `BalanceConfigData.BankTotalInterestRate` | ✓ 0,10 |
| `bankLoanTermNights` | `BalanceConfigData.BankTermNights` | ✓ 7 |
| `bankLoanInstallments` | `BalanceConfigData.BankTermNights` | → ayrı alan gereksiz (taksit sayısı süreden türetilir) |
| `loanSharkInterestRatePerTerm` | `BalanceConfigData.LoanSharkTotalInterestRate` | ✓ 0,30 |
| `loanSharkTermNights` | `BalanceConfigData.LoanSharkTermNights` | ✓ 5 |
| `loanSharkInstallments` | `BalanceConfigData.LoanSharkTermNights` | → ayrı alan gereksiz |
| `creditScoreMin` / `creditScoreMax` | — | ✚ yeni alan önerisi: `CreditScoreMin` (0) / `CreditScoreMax` (100) |
| `creditScoreOnTimePayment` | — | ✚ yeni alan önerisi: `CreditScoreOnTimePayment` (+2) |
| `creditScoreOnMissedPayment` | — | ✚ yeni alan önerisi: `CreditScoreOnMissedPayment` (−6) |
| `creditScorePerFacadeUpgrade` | — | ✚ yeni alan önerisi: `CreditScorePerFacadeUpgrade` (+3) |
| `bankLimitCreditScoreBase` | — | ✚ yeni alan önerisi: `BankLimitCreditScoreBase` (0,5) |
| `missedInstallmentsBeforeSeizure` | — | ✚ yeni alan önerisi: `MissedInstallmentsBeforeSeizure` (3) |
| `itemSaleFraction` | — | ✚ yeni alan önerisi: `ItemSaleFraction` (0,50) |
| `earlyRelocationSaleFraction` | `BalanceConfigData.RelocationSaleRatioEarly` | ✓ 0,6 (müdürsüz 2→3 satışında da aynı oran; ayrı BALANCE anahtarı yoktur) |
| `itemMovingCostFraction` | `BalanceConfigData.ItemTransportCostRatio` | ✓ 0,10 |
| `passiveVenueEfficiency` | `BalanceConfigData.PassiveVenueIncomeRatio` | ⚠ DTO 0,5; BALANCE 0,60 — ayrıca mimari pasif formülü (verimlilik × (kazanç−gider)) ile Bölüm 9 formülü (brütten gider payları) farklıdır, biri seçilmelidir |
| `passiveVenueRentFraction` | — | ✚ yeni alan önerisi: `PassiveVenueRentFraction` (1,0) |
| `passiveVenueUpkeepFraction` | — | ✚ yeni alan önerisi: `PassiveVenueUpkeepFraction` (0,30) |
| `passiveVenueWageFraction` | — | ✚ yeni alan önerisi: `PassiveVenueWageFraction` (0,40) |
| `passiveVenueHeatFraction` | `BalanceConfigData.PassiveHeatPerTier1/2` | → ⚠ DTO basamak başına sabit ısı (1/2) kullanır, BALANCE taban ısının yarısını; basamak 3 alanı DTO'da yoktur |
| `passiveVenueReputationEffect` | — | değeri 0,0'dır ("etki yok" kuralı); alan önerilmez |

### 16.6 Mini oyun varsayılanları (Bölüm 10)

| BALANCE anahtarı | Karşılık | Durum |
| --- | --- | --- |
| `slotRtpDefault` | `GameDefinitionData.DefaultRtp` (slot tanımında) | → 0,90 |
| `crashRtpDefault` | `GameDefinitionData.DefaultRtp` (crash tanımında) | → 0,95 |
| `minesRtpDefault` | `GameDefinitionData.DefaultRtp` (mines tanımında) | → 0,95 |
| `wheelRtpDefault` | `GameDefinitionData.DefaultRtp` / `RuleVariantData.HouseEdge` | → 0,90 (çark kural seçimiyle ayarlanır) |
| `blackjackPayoutDefault` | `RuleVariantData` (6:5 varyantı, `HouseEdge` 0,02) | → BALANCE mekân varsayılanı 6:5'tir; 3:2 "dürüst masa" seçeneğidir (Bölüm 10.8) |

### 16.7 Değer farkları ve ters notlar

Alanların var olup BALANCE değerleriyle çeliştiği noktalar (öncelik:
çelişmede bu dokümandaki değerler — D-03/D-04/D-09 uygulama notları
gereği denge kaynağı BALANCE'dır; `BalanceConfigData` varsayılanları
bunlara göre güncellenmelidir):

- `comfortBonusPerPoint`: BALANCE 0,25, DTO `SatisfactionComfortBonusPerPoint` 0,4.
- Memnuniyet düşüşü: DTO'da hem `SatisfactionDropPerToleranceExcess`=6
  (tek global değer) hem arşetip başına `SatisfactionSensitivity`
  (varsayılan 1,0) vardır; BALANCE yalnızca arşetip başına katsayıyı
  (2,5–6,0) kullanır — global alan kullanılmayacaksa kaldırılması ya da
  arşetip değerleriyle uyumlu yapılması gerekir.
- `venueBaseRentPerNight`: DTO yer tutucusu (60), BALANCE basamak değerleri
  (20 / 90 / 220) mekân tanımlarına yazılmalıdır.
- `durabilityDecayPerNight`: DTO tek değer (5), BALANCE kalite bazlı (8/4/2).
- `passiveVenueEfficiency`: BALANCE 0,60, DTO `PassiveVenueIncomeRatio` 0,5
  ve pasif formülü de farklıdır (16.5'e bakınız).

Ters yönde (DTO'da alanı olup BALANCE'da anahtarı olmayan, değerleri
Bölüm metinleriyle aynı olanlar): `CityMapUnlockCash` (500, D-07),
`RigHouseEdgeBonus` (0,10) ve `RigCatchChanceLow/Medium/High`
(0,05/0,12/0,25) Bölüm 7 metnindeki +%10 ve %5/%12/%25 ile;
`StartingCommissionerRelation` (20, D-02 ikincil değeri) Bölüm 14/12 ile;
`CandidateCountDefault/Max` (3/4), `HighFatigueThreshold` (80),
`StaffLeaveIntervalMin/MaxNights` (4/5) Bölüm 6 metniyle;
`WeeklyRankIntervalNights` (7, D-14) ve `NightSliceCount` /
`NightSliceSeconds` (4 / 15 sn) mimari sabitlerle aynıdır. Bu anahtarların
BALANCE dizinine eklenmesi gerekmez; değer değişirse iki taraf da
güncellenir.

---

## Ek A. BalanceConfig anahtar dizini

BALANCE anahtarları (Unity `BalanceConfigData`/DTO karşılıkları Bölüm 16'dadır):

- Genel: `totalNights`, `startingCash`, `startingReputation`,
  `startingHeat`, `startingCustomerTrust`, `startingCreditScore` (Bölüm 1)
- Basamaklar: `baseCustomersByTier`, `maxRoomsByTier`,
  `venueAcquisitionPrice`, `venueBaseRentPerNight`,
  `venueHeatMultiplier`, `venueBudgetMultiplier`, `venueBaseSecurity`,
  `venueBasePrivacy`, `venueNeighborhood` (Bölüm 1)
- Talep: `attractionDemandPerPoint`, `attractionDemandFactorCap`
  (Bölüm 2.1)
- Arşetipler: `archetypeMixByTier` ve arşetip başına `budgetMin`,
  `budgetMax`, `riskAppetite`, `tolerancePercent`,
  `sensitivityPerPercentPoint` (Bölüm 2.4)
- Memnuniyet: `satisfactionBase`, `satisfactionFloor`,
  `satisfactionCeiling`, `comfortBonusPerPoint`, `comfortBonusCap`,
  `generosityBonusPerPercentPoint`, `generosityBonusCap`,
  `dealerSkillSatisfactionBonusPerPoint`, `reputationChangeDivisor`
  (Bölüm 2.5)
- Sokak (D-29 ile geçersiz): `streetHandsPerNight`, `streetBetFractionOfBankroll`,
  `streetBetMin`, `streetBetMax`, `streetCheatSuccessChance`,
  `streetCheatCatchChancePerAttempt`, `streetCatchPenaltyStakeFraction`,
  `streetVenueReadyCash`, `streetCheatSuccessByGame`,
  `streetCheatCatchChanceByGame`, `streetHiLoHouseEdge`,
  `streetHighCardHouseEdge`, `streetShellPayoutMultiplier`,
  `streetCrapsSevenRefundFraction`, `streetNightStipendCash`,
  `streetNightStipendMinHands` (Bölüm 3)
- Eşyalar: eşya başına `price`, `nightlyOperatingCost`, `capacity`,
  `attraction`, `comfort`, `security`, `privacy`, `handleFactor`,
  `houseEdgeDefault`, `requiresDealer`, `breakable`, `minTier`,
  `footprint`; ayrıca `handleCapPerCustomer`,
  `qualityPriceMultiplier`, `qualityEffectMultiplier`,
  `durabilityDecayPerNight`, `repairCostFractionOfPrice`,
  `breakageThresholdDurability` (Bölüm 4)
- Odalar/tadilat: `setupCost`, `rentIncreasePerNight` ve basamaklı
  karşılıkları, `RENOVATIONS` maliyet/etki değerleri,
  `openingTrashPilesByTier` (Bölüm 5)
- Personel: rol başına `salaryMin`, `salaryMax`, `minTier`;
  `dealerSalaryBySkill`, `apprenticeSalary`, `dealerLossRateBySkill`,
  `dealerLossPerSkillPoint`, `staffMoraleDropBelowThreshold`,
  `defaultStaffHires`, `performerAttractionPerNight`,
  `accountantExpenseDiscountFraction` (Bölüm 6)
- Bar: `barGrossSpendPerCustomer`, `barNetMarginFraction` (Bölüm 2.2)
- Isı: `heatTierBasePerNight`, `heatPerRiggedItemPerNight`,
  `heatPerThousandProfit`, `heatBribeCashPerFiveHeat`,
  `heatBribeGoodRelationCashPerSevenHeat`, `cleanNightHeatDecay`,
  `privacyHeatReductionPerPoint`, `privacyHeatReductionCap`,
  `raidHeatThreshold`, `raidBribeCashFraction`,
  `preventiveBribeHeatTrigger` (Bölüm 7)
- Borç: `bankLoanMaxFractionOfVenueValue`, `bankLoanInterestRatePerTerm`,
  `bankLoanTermNights`, `bankLoanInstallments`,
  `loanSharkInterestRatePerTerm`, `loanSharkTermNights`,
  `loanSharkInstallments`, `creditScoreMin`, `creditScoreMax`,
  `creditScoreOnTimePayment`, `creditScoreOnMissedPayment`,
  `creditScorePerFacadeUpgrade`, `bankLimitCreditScoreBase`,
  `missedInstallmentsBeforeSeizure`, `itemSaleFraction` (Bölüm 8)
- Taşınma: `earlyRelocationSaleFraction`, `itemMovingCostFraction`,
  `passiveVenueEfficiency`, `passiveVenueRentFraction`,
  `passiveVenueUpkeepFraction`, `passiveVenueWageFraction`,
  `passiveVenueHeatFraction`, `passiveVenueReputationEffect`,
  `relocationHeatHalving` (Bölüm 9)
- Makine sınırı: `machineItemKeys`, `machineLimitWithoutElectrical`
  (Bölüm 2.1)
- Mini oyun varsayılanları: `slotRtpDefault`, `crashRtpDefault`,
  `minesRtpDefault`, `wheelRtpDefault`, `blackjackPayoutDefault`
  (Bölüm 10)

## Ek B. Değişiklik kaydı

- v1: Bu doküman. D-03 örnek gecesi, D-04 formül boşlukları, D-09 olasılık
  tabloları ve Monte Carlo doğrulamaları, D-12 taşınma/pasif mekân
  değerleri, tempo simülasyonu sonuçları ilk kez yazıldı.
- v2: Bölüm 16 `BalanceConfigData` eşleme tablosu eklendi (eşleşenler, başka
  DTO'daki karşılıklar ve yeni alan önerileri). Bölüm 10.1 Hi-Lo alçak
  ödemesi 6,06 olarak düzeltildi; Bölüm 11 duyarlılık notu Bölüm 2.1
  formülüyle uyumlu hâle getirildi.
- v3 (D-28): Sokak oranları dürüst oyuncuya hafif pozitif EV verecek şekilde
  ayarlandı (Hi-Lo/yüksek kart %105 RTP, üç kâğıt 3,15x, barbut yedide tam
  iade); gece başına ≥6 el için $30 Necmi ufak işleri ödemesi eklendi.
  `street_sim.py` dürüst/hileli 1.000 koşuluk ölçümü Bölüm 3'e işlendi;
  mekân oranları ve Bölüm 13 tempo sayıları değişmedi.
- v4 (BAL18 dalgası): Sokak Hi-Lo 2 adım tavanı + adım kenarı 1−√1,05
  (BAL18-01); Necmi ödemesi kademeli $5×min(el,6) (BAL18-03); hile risk
  tabanları, Shell ödeme ölçeği, %25 bahis kaybı ve tüm gece neti cezası
  (BAL18-04); T1 eşya ROI ayarları, bar parametreleri (BAL18-07/09); Blackjack
  varsayılan 6:5 sırası ve Barbut katalog varsayılanı (BAL18-05); Manager
  MinTier 2 (BAL18-06); PLAN sabit gider dökümü (BAL18-08). Yeni tempo
  baseline'ı Bölüm 13'te; T2/T3 kalibrasyonu açık (BAL18-10).
- v5 (D-29/D-30, #216): `startingCash` $3.000; açılış bütçesi ve açılış
  rezervi (Bölüm 1.1); sokak fazı geçersiz işaretlendi (Bölüm 3) ve DTO
  eşlemesi kaldırıldı (16.3); slot ve çarkıfelek "En erken" 2 (Bölüm 4);
  çöp kalemi kalktı (Bölüm 5); çırak krupiye ve önerilen $20 maaş
  (Bölüm 6). Bölüm 13 koşusu #214'ü bekliyor.

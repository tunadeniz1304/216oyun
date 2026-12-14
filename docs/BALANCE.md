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
python tools/balance/example_night.py       (Bölüm 11'deki örnek gece)
python tools/balance/minigames_mc.py --quick   (kısa deneme, 20.000 tur/el)
```

Anahtar adlandırma: tüm anahtarlar camelCase İngilizcedir ve Unity
`BalanceConfig` alan adlarıyla bire bir aynıdır. Para birimi $'dır,
süreler gece başına, yüzdeler bu dokümanda `%` işaretiyle, kesirler
hesap tablolarında `0,05` biçiminde gösterilir.

---

## 1. Genel sabitler ve mekân basamakları

| Anahtar | Değer | Açıklama |
| --- | --- | --- |
| `totalNights` | 60 | Toplam gece sayısı (D-01). 60. gecede kariyer özeti, sonra sınırsız devam. |
| `startingCash` | $200 | Oyuncunun başlangıç kasası (sokak fazı). |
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
barGeliri = gelenMüşteri × barGrossSpendPerCustomer ($14) × barNetMarginFraction (0,60)
garson varsa × 1,10
```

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

## 3. Sokak fazı

Mekân açılışı için gerekli kasa eşiği:

| Anahtar | Değer | Açıklama |
| --- | --- | --- |
| `streetVenueReadyCash` | $3.000 | Mekân $1.500 + 2 Hi-Lo masası $800 + çöp temizliği $120 + ilk genişleme (barbut masası) $300 + yedek. |
| `streetHandsPerNight` | 12 | Bir sokak gecesinde oynanan el sayısı (simülasyon varsayımı). |
| `streetBetFractionOfBankroll` | 0,25 | El başına bahsin kasaya oranı. |
| `streetBetMin` | $10 | En küçük sokak bahsi. |
| `streetBetMax` | $400 | En büyük sokak bahsi. |
| `streetCheatSuccessChance` | 0,72 | Hi-Lo'da hile zamanlamasının tutma şansı (Bölüm kabulünde oyuncu becerisiyle ölçeklenir). |
| `streetCheatCatchChancePerAttempt` | 0,025 | Başarılı hile denemesi başına yakalanma şansı (Hi-Lo). |
| `streetCatchPenaltyStakeFraction` | 0,05 | Yakalanınca ana paranın kaybı oranı (MASTER kuralı: o gece kazanılanların tamamı + ana paranın %5'i). |

Oyun bazında başlangıç değerleri (tasarım önerisi; tempo simülasyonu
Hi-Lo kullanır, diğerleri oyun içi ayar tablosuna bu değerlerle girer):

| Sokak oyunu | `streetCheatSuccessByGame` | `streetCheatCatchChanceByGame` |
| --- | --- | --- |
| Hi-Lo (`hiLo`) | 0,72 | 0,025 |
| Barbut (`streetCraps`) | 0,75 | 0,020 |
| Üç kâğıt (`threeCard`) | 0,60 | 0,045 |
| Yüksek kart / yazı-tura (`highCardFlip`) | 0,80 | 0,015 |

Yakalanma şansı oyunun zorluğu, karşı tarafın dikkati ve bahis büyüklüğüyle
artar; hile becerisiyle azalır (MASTER kuralı). Simülasyonda sabit değer
kullanılır. Yakalanınca o sokak noktası o gece kapanır. Şehir haritası
$500'de açılır (D-07); mekân alımı yukarıdaki eşik dolunca yapılır
(Bölüm 14'teki varsayıma bakınız).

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
| `hiLoTable` | Hi-Lo masası | 400 | 0 | 4 | +2 | 0 | 0 | 0 | 1,2 | 800 | Evet | Hayır | 2x2 | 1 |
| `streetCrapsTable` | Barbut masası | 300 | 0 | 6 | +2 | 0 | 0 | 0 | 2,2 | 1.500 | Evet | Hayır | 2x2 | 1 |
| `slotMachine` | Slot makinesi | 800 | 15 | 1 | +2 | 0 | 0 | 0 | 7,5 | 2.500 | Hayır | Evet | 1x1 | 1 |
| `wheelOfFortune` | Çarkıfelek | 1.000 | 5 | 4 | +3 | 0 | 0 | 0 | 3,6 | 2.000 | Hayır | Evet | 2x2 | 1 |
| `rouletteTable` | Rulet masası | 3.000 | 0 | 6 | +6 | 0 | 0 | 0 | 9,5 | 5.000 | Evet | Evet (ayar kayar) | 2x2 | 2 |
| `blackjackTable` | Blackjack masası | 1.500 | 0 | 5 | +4 | 0 | 0 | 0 | 11,0 | 6.000 | Evet | Hayır | 2x2 | 2 |
| `crashMachine` | Roket (crash) | 1.200 | 20 | 1 | +4 | 0 | 0 | 0 | 9,5 | 4.000 | Hayır | Evet | 1x1 | 2 |
| `minesMachine` | Mines makinesi | 1.000 | 15 | 1 | +3 | 0 | 0 | 0 | 7,5 | 4.000 | Hayır | Evet | 1x1 | 2 |
| `videoPokerMachine` | Video poker | 900 | 15 | 1 | +2 | 0 | 0 | 0 | 9,0 | 4.000 | Hayır | Evet | 1x1 | 3 |
| `barCounter` | Bar tezgâhı | 900 | 10 | 0 | +1 | +5 | 0 | 0 | – | – | Hayır | Hayır | 2x1 | 1 |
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

Eşyaların varsayılan kural/ev avantajları Bölüm 10'da oyun oyun tanımlıdır
(örn. slot varsayılanı RTP %90, blackjack varsayılanı 6:5, video poker
varsayılanı 6/5 tablosu). Cazibe–gizlilik takası: neon tabela cazibeyi
artırırken gizliliği düşürür.

---

## 5. Odalar ve tadilatlar

| Anahtar | Oda / tadilat | Kurulum ($) | Gece kira artış ($) | Etki | En erken |
| --- | --- | --- | --- | --- | --- |
| `mainHall` | Ana salon | Mekânla gelir | 0 | Masa ve makine yerleştirme | 1 |
| `facade` | Paravan ön yüz | Basamaka göre 500 / 1.500 / 3.000 (yükseltme) | 10 / 30 / 50 (yükseltmede) | Gizlilik +5 / +10 / +15; banka kredisi bu işletmeyle verilir | 1 |
| `toilet` | Tuvalet ve vestiyer | 600 | 15 | Konfor +4 | 1 |
| `bar` | Bar | 1.200 | 40 | Bar tezgâhı ve içki geliri | 1 |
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
| `dealer` | Krupiye | 30–80 | Yetenek 1–5 → 30 / 38 / 50 / 62 / 75 | Masa başına 1 kişi. Kayıp oranı yeteneğe göre %4 / %3 / %2 / %1 / %0. |
| `security` | Güvenlik / fedai | 40–90 | Varsayılan (3, $60) | Güvenlik skoruna yetenek×2 ekler; kavga şansını düşürür. 15 müşteriye 1 önerilir. |
| `waiter` | Garson | 20–45 | Varsayılan (2, $32) | Bar geliri ×1,10. 10 müşteriye 1 önerilir. |
| `bartender` | Barmen | 25–60 | Varsayılan (3, $42) | Barın açık olması için gerekli (Dalga 1, D-05). |
| `technician` | Teknisyen | 35–70 | Varsayılan (3, $52) | Arıza şansı ×0,4, onarım bedeli ×0,8. Başından açık (D-05). 6 makineye 1 önerilir. |
| `cleaner` | Temizlikçi | 15–30 | Varsayılan (2, $22) | Konfora yetenek kadar puan ekler. |
| `doorman` | Kapı görevlisi | 30–60 | Varsayılan (3, $45) | Güvenlik +yetenek×2, ısı artışı ×0,9. Basamak 2+. |
| `accountant` | Muhasebeci | 60–120 | Varsayılan (3, $90) | Kira+işletme giderinde %5 indirim; rüşveti gizler (Bölüm 7). Kasa odası varken. |
| `manager` | Müdür | 100–200 | Varsayılan (4, $160) | Pasif mekân yönetimi (Bölüm 9). Bu dokümanda basamak 2'den itibaren alınabilir (gerekçe Bölüm 9). |
| `performer` | Sanatçı | 150–400 | Varsayılan (4, $240) | Sahne varken cazibe +15 (`performerAttractionPerNight`). |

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
| 3 | 40/51 (%78,4) | 8/51 (%15,7) | 1,21 (yüksek) / 6,05 (alçak) | 1,20 / 6,00 |
| 7 | 24/51 (%47,1) | 24/51 (%47,1) | 2,02 | 2,00 |
| 10 | 12/51 (%23,5) | 36/51 (%70,6) | 1,35 (alçak) | 1,33 |
| 13 | 0 | 48/51 (%94,1) | 1,01 | 1,00 |

(Ödemeler iki ondalığa yuvarlanır; yuvarlatılmış çarpanlarla teorik RTP
ev kuralında %94,99, iade kuralında %99,92'dir.) Zincir oynamada her adım
avantaj çarpanını yeniden uygular; k adım sonra beklenen dönüş
`(1 − avantaj)^k` olur. Ölçüm tek adımlık oyundadır (Bölüm 12).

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

Varsayılan masa kuralı `houseEdgeDefault` = 1/12 (yarı iade).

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
(`houseEdgeDefault` = 0,02). Monte Carlo ölçümü split'siz basit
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

Senaryo: 1. basamak, 2 Hi-Lo masası, 2 krupiye (yetenek 1, $30/gece),
itibar 40, ev avantajı %5, başka eşya yok. `tools/balance/example_night.py`
çıktısı birebir:

```
Adım 1 - Talep:
  taban müşteri (basamak 1)       = 8
  itibar çarpanı 0,5+40/100       = 0,90
  cazibe puanı (2 masa × +2)      = 4
  cazibe çarpanı 1+4×0,12         = 1,48
  ham talep                       = 10,66
  kapasite (2 masa × 4)           = 8
  gelen müşteri                   = 8

Adım 2 - Müşteri başına bahis hacmi:
  esnaf payı %35, ort bütçe $100 × risk 1,0 = $100
  turist payı %25, ort bütçe $200 × risk 1,5 = $300
  kumarbaz payı %40, ort bütçe $250 × risk 2,0 = $500
  ağırlıklı ortalama (bütçe × risk)  = $310
  Liman bütçe çarpanı 0,90           = $279
  Hi-Lo hacim çarpanı 1,2            = $335 / müşteri
  toplam bahis hacmi                 = 8 × $335 = $2.678

Adım 3 - Gelir:
  ev avantajı (eşit kartta ev)    = %5
  krupiye kaybı (yetenek 1)       = %4
  brüt gelir = $2.678 × %5 × 0,96 = $128,56

Adım 4 - Gider:
  kira (basamak 1 taban)          = $20
  maaş (2 krupiye × $30)          = $60
  işletme gideri (Hi-Lo masası)   = $0
  toplam gider                    = $80

NET KÂR = $128,56 − $80 = $48,56     (D-03 aralığı $20–$60 içinde)
```

Duyarlılık: aynı senaryoda krupiyeler yetenek 3 ($50) olursa brüt gelir
$131,22, toplam gider $120 ve net kâr $11,22 olur; itibar 20 olursa
talep 6 müşteriye düşer ve net kâr $16,42 olur. Yani ilk gecelerin
kârı, ucuz krupiye bulmaya ve itibarın 30'un üstünde olmasına bağlıdır.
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

Yöntem: `tools/balance/night_sim.py`, seed `20261214`, 200 koşu. Her koşu
60 gecedir; ilk koşunun gece gece izi script çıktısında basılır.

Varsayılan oyuncu stratejisi:

1. Sokak fazında Hi-Lo hilesiyle bahsi kasanın %25'i (en az $10, en fazla
   $400) olarak 12 el oynar; kasa $3.000'a ulaşınca mekânı alır. İlk iki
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

Sonuçlar (200 koşu):

| Ölçü | Ortalama | Medyan | p25 | p75 | Min | Maks |
| --- | --- | --- | --- | --- | --- | --- |
| Mekân alım gecesi (sokak fazı sonu) | 6,2 | 6 | 5 | 7 | 3 | 13 |
| 2. basamak ilk gecesi | 30,2 | 30 | 28 | 32 | 22 | 40 |
| 3. basamak ilk gecesi | 44,3 | 44 | 42 | 46 | 37 | 54 |
| 60. gecede kasadaki para ($) | 57.951 | 58.691 | 48.320 | 69.047 | 10.447 | 94.803 |

- İlk mekân gecesi = alım + 1; medyan 7. gece, koşuların %61,5'inde
  4–7 aralığındadır. **P3 hedefi (ilk mekân 4–7. gece) sağlanır.**
- 2. basamak: medyan 30. gece. `~20` hedefine göre yaklaşık 10 gece
  geridedir; ancak MASTER tempo planındaki 2. basamak faz penceresi
  (21–40. geceler) içindedir. 18–22 aralığında olma oranı %0,5'tir.
- 3. basamak: medyan 44. gece. `~40` hedefine göre yaklaşık 4 gece
  geridedir; koşuların %31,5'i 38–42 aralığındadır.
- İflas/oyun sonu (baskın veya haciz): **0/200**. Kasa eksiye düşen ve
  borç alan koşu: **0/200**.

İlk koşunun kilometre taşları: mekân alımı 5. gece, ilk mekân gecesi 6,
2. basamak 27. gece, 3. basamak 41. gece. İlk iki mekan gecesinin net
kârı izde $56 ve $50'dir (D-03 aralığında).

Kalan gecikmenin nedeni aritmetiktir: 2. basamağa taşınma $6.000 bedel
artı yaklaşık $6.000'lik ilk yatırım demektir; itibar ve talep ilk
gecelerden itibaren ancak kademeli büyür. Bu boşluğu kapatmanın
kaldıraçları `handleFactor`, `attractionDemandPerPoint` ve alım sırasıdır;
ancak bunlar geç oyunda kasanın gereğinden hızlı büyümesine yol açar
(60. gece medyan kasa $58.691). Bu dokümandaki değerler bu takası bilerek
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
   `bütçe × risk` tabanı Hi-Lo'da çarpansız (1,2 ile) korunur; örnek gece
   bu tabanla hesaplanır.
4. **Bar geliri:** müşteri başına $14 brüt harcama ve %60 net pay,
   garsonla %10 artış. MASTER barın içki geliri verdiğini söyler, tutarı
   vermez.
5. **Sokak fazı:** el sayısı (12), bahis oranı (%25) ve hile başarı/
   yakalanma şansları bu dokümanın ayar değerleridir. Simülasyonda yalnız
   Hi-Lo oynanır; diğer sokak oyunları için oyun bazında değerler
   Bölüm 3'teki tabloda öneri olarak verilir. Oyun içi yakalanma şansı
   bahis büyüklüğü ve dikkatle ölçeklenir (MASTER kuralı); simülasyonda
   sabittir.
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
| `tools/balance/example_night.py` | D-03 örnek gecesini adım adım basar. | anında |

Üç script de `python tools/balance/<isim>.py` biçiminde çalışır ve
yalnızca Python standart kitaplığını kullanır.

---

## Ek A. BalanceConfig anahtar dizini

Unity `BalanceConfig` alanları (bu dokümdaki bölüm karşılıklarıyla):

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
- Sokak: `streetHandsPerNight`, `streetBetFractionOfBankroll`,
  `streetBetMin`, `streetBetMax`, `streetCheatSuccessChance`,
  `streetCheatCatchChancePerAttempt`, `streetCatchPenaltyStakeFraction`,
  `streetVenueReadyCash`, `streetCheatSuccessByGame`,
  `streetCheatCatchChanceByGame` (Bölüm 3)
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
  `dealerSalaryBySkill`, `dealerLossRateBySkill`,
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

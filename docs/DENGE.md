# Denge ölçümü

Dört bot, oyunu ekransız ama gerçek kurallarla oynadı: her biri 200 oyun, oyun başına 60 gece. İlk ayar [#343](https://github.com/tunadeniz1304/216oyun/issues/343), ikincisi [#391](https://github.com/tunadeniz1304/216oyun/issues/391), son ayar [#450](https://github.com/tunadeniz1304/216oyun/issues/450). Botlar artık erken kapatmayı, ünlü şarkıcıyı, salon genişletmeyi ve kumarhanenin yeni hedeflerini de oynuyor.

**Ölçülen sürüm:** `a895796` (24 Aralık 2026). İçinde main `b995988` var. Sonradan gelenler bu tabloda yoktur.

## Temkinli ve açgözlü oyuncu (#500)

**Ölçülen sürüm:** `7cc5351` (24 Aralık 2026), bot başına 100 oyun. "Önce" aynı günün [#499](https://github.com/tunadeniz1304/216oyun/issues/499) ölçümüdür (100 oyun, aynı tohumlar). Aşağıdaki bölümler daha eski, 200 oyunluk #450 ölçümüdür; temkinli botun oradaki sütunu eski oynayışıdır.

| | Temkinli, önce | Temkinli, sonra | Dengeli, önce | Dengeli, sonra | Açgözlü, önce | Açgözlü, sonra |
| --- | --- | --- | --- | --- | --- | --- |
| 2. mekâna geçen | %61 | **%98** | %96 | %96 | %99 | %99 |
| 2. mekâna geçiş, ortanca gece | 50 | **25** | 24 | 24 | 22 | 22 |
| 3. mekâna geçen | %35 | **%90** | %87 | %87 | %35 | %36 |
| 3. mekâna geçiş, ortanca gece | - | 44 | 43 | 43 | - | - |
| 60 geceyi bitiren | %97 | %95 | %90 | %90 | %36 | %43 |
| Baskınla biten | %3 | %4 | %9 | %9 | %64 | **%57** |
| Hacizle biten (iflas) | %0 | %1 | %1 | %1 | %0 | %0 |
| Gece başına kâr, 1. mekân | $160 | $469 | $471 | $471 | $500 | $500 |
| Son kasa, ortanca | $8.487 | $53.394 | $70.094 | $82.551 | $3.922 | $5.221 |

**Oyunun hiçbir sayısı değişmedi, temkinli botun oynayışı değişti.** Dengeli ve açgözlünün farkı arada main'e giren işlerden ve şanstan gelir.

- **Neden yavaştı?** İlk gecenin sonunda kasada yaklaşık $1.150 olur, ikinci masa (barbut) $900'dır. Bot yaklaşık $390 yedek tuttuğu için masayı kıl payı alamıyor, gecede $30 dolayında kazanan tek masayla haftalarca bekliyordu.
- **Ne değişti?** Dört masası olana kadar yalnız bir gecelik gideri (ve gerekiyorsa baskın parasını) yedekte tutuyor. Banka sınırının yarısına kadar borç alabiliyor, tefeciye gitmiyor. Yeni mekânı fiyatının %50 değil %25 fazlası birikince alıyor.
- **Borç almayan temkinli oyuncu yavaş kalır.** Yalnız masa kuralıyla, borçsuz, 30. geceye kadar oyunların yarısından azı geçti. İlk mekânda büyümenin yolu bankadan geçiyor; oyuncuya bunu hissettirmek gerekir.

### Kulübün fiyatı neden inmedi?

Fiyatı düşürmek denendi, geçişi biraz hızlandırdı ama oyunu zorlaştırdı: ucuza geçen oyuncu kulübe daha az parayla varıyor ve ilk baskında rüşvet veremiyor. Dengeli bot, 100'er oyun:

| Kulübün fiyatı | Ortanca gece | Baskınla biten (hedef en çok %10) |
| --- | --- | --- |
| **$6.000** | 24 | %9 |
| $5.000 | 22 | %15 |
| $4.000 | 22 | %15 |
| $3.500 | 22 | %25 |

İtibar şartını 45'ten 40'a indirmek de fark etmedi: oyuncuyu bekleten itibar değil para.

Açgözlü botun yarıdan çoğu baskınla bitiyor, neredeyse hepsi 2. mekânda. Isıyı umursamamanın ve parasız gezmenin bedeli budur; bu işte değiştirilmedi.

## Önce ve sonra: dengeli bot (#450)

"Önce" [#391](https://github.com/tunadeniz1304/216oyun/issues/391) ölçümüdür (`1c202cc`): inceleme işlerinden önceki kurallar ve eski bot. Yani fark hem yeni kurallardan, hem yeni bottan, hem aşağıdaki sayılardan gelir.

| | Önce | Sonra |
| --- | --- | --- |
| 2. mekâna geçiş, ortanca gece | 24 | **25** |
| 3. mekâna geçiş, ortanca gece | 40 | **42** |
| 60 geceyi bitiren | %89 | %91 |
| Baskınla biten | %10 | **%7** |
| Hacizle biten (iflas) | %2 | %3 |
| Gece başına kâr, 1. mekân | $471 | $455 |
| Gece başına kâr, 2. mekân | $2.686 | $2.874 |
| Gece başına kâr, 3. mekân | $10.604 | $11.636 |
| Şehrin bir numarası olan | %82, ortanca gece 49 | %80, ortanca gece 42 |
| Son kasa, ortanca | $128.584 | **$79.405** |

Kasanın %10-%90 aralığı $7.389-$190.926: para biriktiren oyun hâlâ var, ama ortancası artık harcayacak yer buluyor.

## Sonuç (#450)

| | Temkinli | Dengeli | Açgözlü | Dikkatsiz |
| --- | --- | --- | --- | --- |
| 2. mekâna geçen | %63 | %96 | %90 | %1 |
| 2. mekâna geçiş, ortanca gece | 51 | **25** | 25 | - |
| Geçenlerin %10-%90 aralığı | 26-55 | 19-35 | 20-35 | 20-34 |
| 3. mekâna geçen | %40 | %87 | %31 | %0 |
| 3. mekâna geçiş, ortanca gece | - | **42** | - | - |
| Geçenlerin %10-%90 aralığı | 38-58 | 33-51 | 39-54 | - |
| Şehrin bir numarası olan | %31 | %80 | %27 | %0 |
| Olanlarda ortanca gece | 49 | 42 | 49 | - |
| 60 geceyi bitiren | %98 | %91 | %38 | %0 |
| Baskınla biten | %3 | %7 | %62 | %76 |
| Hacizle biten (iflas) | %0 | %3 | %0 | %24 |
| Oyun başına baskın | 0,5 | 2,6 | 3,6 | 0,9 |
| Oyun başına erken kapatılan gece | 3,3 | 6,7 | 0 | 0 |
| Gece başına kâr, 1. mekân | $164 | $455 | $498 | $9 |
| Gece başına kâr, 2. mekân | $2.394 | $2.874 | $3.701 | -$92 |
| Gece başına kâr, 3. mekân | $7.606 | $11.636 | $9.238 | - |
| Kumarhanede sahneli gece | %41 | %57 | %92 | - |
| Kumarhanede balinalı gece | %29 | %48 | %0 | - |
| Balina başına kasaya kalan | $1.092 | $1.133 | - | - |
| Oyun başına ünlü şarkıcı | 0 | 0,9 | 0,5 | - |
| Salonu genişleten | %9 | %50 | %20 | - |
| Son kasa, ortanca | $5.942 | $79.405 | $3.350 | $100 |
| Bittiği gece, ortanca | 60 | 60 | 35 | 11 |

Ortanca geçiş gecesi bütün oyunlar üzerindendir, hiç geçemeyen en sona sayılır. Yarıdan azı geçtiyse ortanca yoktur. Yüzdeler yuvarlandığı için toplam 100'den bir fazla çıkabilir.

Kumarhanenin yeni hedefleri, dengeli bot: 7 gece birinci kalan %69, 3 balina ağırlayan %71, sığan bütün odaları açan %71.

## Hedefler

| Hedef | Durum |
| --- | --- |
| Dengeli bot 2. mekâna 15-25. gecede geçer | Tutuyor ama tam sınırda: ortanca 25 (#500 ölçümünde 24) |
| Temkinli bot 2. mekâna 15-25. gecede geçer (#500) | Tutuyor ama tam sınırda: ortanca 25 |
| Dengeli bot 3. mekâna 35-45. gecede geçer | Tutuyor: ortanca 42 |
| Dengeli oyunun en çok %10'u baskınla biter | Tutuyor: %7. Taşınırken baskın parasını ayırmak şart, aşağıda |
| Dengeli botun son kasası eskisinden belirgin az | Tutuyor: $128.584'ten $79.405'e |
| Dikkatsiz bot çoğunlukla kaybeder | Tutuyor ama sert: 200 oyunun hepsini kaybetti, ortanca 11. gecede |
| Temkinli bot nadiren kaybeder | Tutuyor: %4 (#500 ölçümü) |
| Tek kazanan yol olmasın | Tutuyor: hiçbir mekânda tek masa türü karışık salonu açıkça geçmiyor, aşağıda |

**60 geceyi elle oynama daha yapılmadı.** Yukarıdakilerin hepsi bot sonucudur.

### Parasız taşınmak

Rüşvet artık kasanın yarısı değil sabit tutar (#414), yani parası olmayan rüşvet veremez. Aynı dengeli bot, aynı sayılarla, yeni mekânın baskın parasını ayırmadan taşınınca oyunların **%19'u** baskınla bitti; ayırınca **%7'si**. Geçiş geceleri neredeyse aynı kaldı (24 ve 41'e karşı 25 ve 42).

Oyuncu bunu bilmiyor: satın alma penceresi taşındıktan sonra kasada kalanın bir baskına yetip yetmeyeceğini söylemez. Elle denemede ilk buna bakılmalı.

## Tek kazanan oyun var mı?

Dengeli bot, 1. mekânda yalnız bir masa türü alabilseydi (100'er oyun, 40 gece):

| 1. mekânda | 2. mekâna geçen | Ortanca gece | Gece başına kâr, 1. mekân |
| --- | --- | --- | --- |
| Serbest | %94 | 23 | $466 |
| Yalnız barbut | %95 | 25 | $491 |
| Yalnız Hi-Lo | %69 | 33 | $301 |

İlk ayarda yalnız barbut 22, serbest 25, yalnız Hi-Lo 46. gecede geçiyordu.

Doğrudan o mekânda başlayan bot (28'er oyun, 16 gece; az oyun olduğu için kaba):

| Masalar | 2. mekân, gecede kâr | 3. mekân, gecede kâr |
| --- | --- | --- |
| Karışık | $3.499 | $4.781 |
| Yalnız barbut | $3.600 | $3.684 |
| Yalnız Hi-Lo | $2.995 | $2.148 |
| Yalnız blackjack | - | $1.851 |
| Yalnız rulet | - | $926 |

Makineler hepsinde serbesttir. 2. mekânda barbutun %3 öndeliği bu kadar az oyunda fark sayılmaz. 3. mekândaki kâr yukarıdaki tablodan düşüktür, çünkü bu oyunlar orada az parayla başlar ve yalnız 16 gece sürer. 2. mekânda rulet ve blackjack ölçülmedi: bot onları $6.000 ile başlayınca almıyor.

Dengeli botun masaları:

| Mekân | Oyun | Masa başına gece geliri | Fiyatını kaç gecede çıkarır |
| --- | --- | --- | --- |
| 1 | Barbut | $259 | 3,5 |
| 1 | Hi-Lo | $161 | 2,5 |
| 2 | Rulet (çoğu VIP odada) | $1.661 | 1,8 |
| 2 | Blackjack | $420 | 3,6 |
| 2 | Barbut | $378 | 2,4 |
| 2 | Slot (sıra) | $354 | 6,8 |
| 2 | Çarkıfelek | $293 | 3,4 |
| 2 | Hi-Lo | $230 | 1,7 |
| 2 | Mayın | $200 | 5,0 |
| 2 | Roket | $174 | 6,9 |
| 3 | Rulet | $633 | 4,7 |
| 3 | Barbut | $364 | 2,5 |
| 3 | Blackjack | $346 | 4,3 |
| 3 | Slot (sıra) | $292 | 8,2 |
| 3 | Çarkıfelek | $252 | 4,0 |
| 3 | Hi-Lo | $226 | 1,8 |
| 3 | Mayın | $171 | 5,8 |
| 3 | Roket | $168 | 7,1 |
| 3 | Video poker | $117 | 6,0 |

Gelirden maaş ve elektrik düşülmemiştir. Ucuz masa parasını çabuk çıkarır, pahalı masa aynı yere daha çok para sığdırır.

## Değişen sayılar: son ayar (#450)

| Sayı | Dosya | Eski | Yeni | Neden |
| --- | --- | --- | --- | --- |
| Kumarhanenin her gece gelen müşterisi (`BaseGuests`, 3. mekân) | `Economy/NightNumbers.cs` | 22 | 15 | Kumarhanede para harcanacak yerden hızlı birikiyordu |
| Kumarhanenin kirası (`Rent`, 3. mekân) | `Economy/Costs.cs` | $600 | $1.000 | Aynı neden |
| Sahil rakibinin müşteri başına geliri (`Spend`) | `Economy/Rivals.cs` | $165 | $190 | "Şehirde bir numara ol" kumarhaneye geçer geçmez bitmesin |
| Salon genişletme (`WiderPrice`) | `Venue/Rooms.Wider.cs` | $100.000 | $80.000 | Oyunların yarısı 60 gecede görebilsin |

Baskın, rüşvet ve avukat sayılarına dokunulmadı.

## Değişen sayılar: ikinci ayar (#391)

| Sayı | Dosya | Eski | Yeni | Neden |
| --- | --- | --- | --- | --- |
| Mahallenin zenginliği (`Wealth`) | `Economy/NightNumbers.cs` | 1,35 / 1,5 / 2,2 | 1,4 / 1,7 / 1,6 | 2. mekânda para geç birikiyor, 3. mekân onun beş katı kazandırıyordu |
| İtibarın yavaşlığı (`ReputationStep`), küçüldükçe hızlanır | `Economy/NightNumbers.cs` | 10 | 8,5 | Parası olan oyuncu itibar 70'i bekleyip 2. mekânda takılıyordu |
| Bir içkinin fiyatı (`DrinkMin`-`DrinkMax`) | `Economy/NightNumbers.cs` | $6-15 | $8-18 | Bar ilk mekânda da işe yarasın |
| Mekânın kirası (`Rent`) | `Economy/Costs.cs` | $70 / $200 / $600 | $110 / $200 / $600 | Hi-Lo güçlenince ilk gece D-03'teki $20-60 kârda kalsın |
| Hi-Lo, bir eldeki bahis (`stake`) | `Economy/HouseEdge.cs` | 0,12 | 0,15 | Barbutun yanında zayıftı |
| Barbut, `stake` ve fiyat | `Economy/HouseEdge.cs`, `Venue/ItemStats.cs` | 0,16 ve $1.200 | 0,13 ve $900 | Her mekânda en iyi masaydı. Ucuz ama az kazandıran masa oldu, ilk geceler de hızlandı |
| Rulet / blackjack, `stake` | `Economy/HouseEdge.cs` | 0,19 / 0,25 | 0,25 / 0,3 | Pahalıydılar, fiyatlarını geç çıkarıyorlardı |
| Çarkıfelek / roket / mayın, `stake` | `Economy/HouseEdge.cs` | 0,1 / 0,11 / 0,1 | 0,11 / 0,14 / 0,13 | Makineler zayıftı |
| Video poker, `stake` ve fiyat | `Economy/HouseEdge.cs`, `Venue/ItemStats.cs` | 0,08 ve $900 | 0,11 ve $700 | Aşağıdakiyle birlikte |
| Video poker, şans düzeltmesinin yumuşaklığı (`leash`, yeni sayı) | `Economy/HouseEdge.cs` | 7 (herkesle aynı) | 60 | Panelde %5 yazan makine gecede %0,5 bırakıyordu, şimdi %4,4 |
| Turistin "çabuk kaybettim" sınırı (`FastLoss`) | `People/Guests.cs` | %30 | %40 | Bahisler büyüyünce itibar cezası arttı |
| Balinanın cebinden kalan (`Pocket`) | `People/Whale.cs` | 0,6 | 0,5 | Bahisler büyüdü, kasayı sallasın ama batırmasın |
| Çarşı ve Sahil rakibinin müşteri başına geliri (`Spend`) ve gideri (`Fixed`) | `Economy/Rivals.cs` | $70 / $105 ve $870 / $2.650 | $95 / $165 ve $1.200 / $4.200 | "Şehirde bir numara ol" kumarhaneden 2 gece sonra bitiyordu, şimdi yaklaşık 9 |

KARARLAR'daki sayılara dokunulmadı: mekân fiyatları, itibar şartları, baskın ve rüşvet şansları aynı. Barbut ve video pokerin fiyatı MASTER'ın eşya tablosundan ayrılıyor.

Barbut $900 olunca Hi-Lo ile birlikte ($1.300) ilk günün parasına ($1.500) yetiyordu, oysa DECISIONS D-30 Ek 4 ikisi başta birlikte alınamasın diyor. Bunu artık fiyat değil ilk gece sağlıyor: ikinci masa ilk geceden sonra alınır. Fiyatı $1.150-1.200'da tutmak da denendi (84'er oyun, altı ayar): 2. mekâna geçen %98'den %88-90'a indi, iflas %1'den %5-7'ye çıktı. Botlar ilk gün zaten tek masa aldığı için yukarıdaki tablolar değişmez.

İlk gece hâlâ D-03 aralığında: ortanca kâr $54 (`CostsTests`).

Balina, masa başına 3.000 gece: rulet ve blackjack'te ortalama $1.350-1.750, Hi-Lo'da $400 bırakır. Dört gecede bir kasadan kazanarak çıkar, rulet ve blackjack'te on gecenin birinde $3.000-3.700'den fazlasını götürür.

## Değişen sayılar: ilk ayar (#343)

| Sayı | Dosya | Eski | Yeni | Neden |
| --- | --- | --- | --- | --- |
| Mahallenin zenginliği (`Wealth`) | `Economy/NightNumbers.cs` | 1,1 / 2 / 3,5 | 1,35 / 1,5 / 2,2 | 1. mekân çok yavaş, sonrakiler çok hızlı kazandırıyordu |
| Cazibenin müşteriyi en çok katlaması (`AppealMost`) | `Economy/NightNumbers.cs` | 3,2 | 2,6 | Dolu salon sınırsız büyüyordu |
| Mekânın kirası (`Rent`) | `Economy/Costs.cs` | $50 / $90 / $220 | $70 / $200 / $600 | Büyük mekân gider de getirsin; 1. mekânda ilk gece sınırda kalsın |
| Barbut, bir eldeki bahis (`stake`) | `Economy/HouseEdge.cs` | 0,11 | 0,16 | $1.200'lık masa kendini 6-7 gecede çıkarıyordu |
| Rulet, `stake` ve iki el arası (`pace`) | `Economy/HouseEdge.cs` | 0,12 ve 1,8 sn | 0,19 ve 1,3 sn | $3.000'a hiçbir bot almıyordu |
| Blackjack, `stake` ve `pace` | `Economy/HouseEdge.cs` | 0,14 ve 1,6 sn | 0,25 ve 1,2 sn | Hiçbir bot almıyordu |
| Slot / roket / mayın, `stake` | `Economy/HouseEdge.cs` | 0,07 / 0,08 / 0,07 | 0,09 / 0,11 / 0,1 | Makineler fiyatını geç çıkarıyordu |
| Turistin "çabuk kaybettim" sınırı (`FastLoss`) | `People/Guests.cs` | %20 | %30 | Kalabalık salonda itibar 70'e çıkamıyordu |
| Bir gecede kötü söz yayan turist (`HurtMost`) | `People/Guests.cs` | 3 | 2 | Aynı neden |

Aynı botlar aynı kodda eski sayılarla (20'şer oyun, kaba): dengeli 2. mekâna ortanca 39. gecede geçti, temkinlinin yalnız %5'i geçebildi. 3. mekânda dengeli gecede $12.887 kazanıyordu.

## Hangi sayı nerede?

Sayılar her sistemin kendi dosyasındadır, ortak bir dosya yoktur (`Assets/Scripts/Tycoon/`):

| Konu | Dosya |
| --- | --- |
| Müşteri tipleri, talep, zenginlik, keyif, VIP müşteri | `Economy/NightNumbers.cs` |
| Oyunların kasa payı, bahsi, hızı | `Economy/HouseEdge.cs` |
| Kira | `Economy/Costs.cs`; odalarınki `Venue/RoomDefs.cs` |
| Eşya fiyatı, elektriği, etkisi | `Venue/ItemStats.cs` |
| Tadilat ve mekânın değerleri | `Venue/VenueNumbers.cs` |
| Mekân fiyatı ve şartları | `Venue/VenueDefs.cs` |
| Yıpranma ve bina | `Venue/Wear.cs`, `Venue/BuildingEvents.cs` |
| Maaş ve personel olayları | `People/StaffTuning.cs`, `Events/StaffEvents.cs` |
| Turist ve esnafın tepkisi, hileci | `People/Guests.cs`, `People/HiddenGuests.cs` |
| Isı, baskın, soygun | `Economy/Heat.cs` |
| Borç, eski mekân, rakipler | `Economy/Debt.cs`, `Economy/OldVenues.cs`, `Economy/Rivals.cs` |
| Salon, şehir ve özel müşteri olayları | `Events/HallEvents.cs`, `Events/CityEvents.cs`, `Events/GuestEvents.cs` |

## Botlar

| Bot | Nasıl oynar |
| --- | --- |
| Temkinli | Kasada pay ve baskın parası bırakır, ısı 60 olunca erken kapatır, bankadan küçük borç alır ama tefeciye gitmez, adil ve dikkatli kartları seçer, iki fedai tutar, VIP masasını balinaya göre kurar |
| Dengeli | Büyük alışverişin eksiğini bankadan tamamlar, baskın parasını ayırır (taşınırken de), ısı 80 olunca erken kapatır, adil ve cömert kartları seçer, VIP masasını balinaya göre kurar |
| Açgözlü | Kasa payını yükseltir (balina bu yüzden hiç gelmez), borçla hızlı büyür, açgözlü ve gözü kara kartları seçer |
| Dikkatsiz | Kartı okumadan seçer, rastgele alır, tefeciden borçlanır, gece ikonlarının çoğunu kaçırır |

- Bot yalnız oyuncunun yapabildiklerini yapar: mekân, oda, eşya, personel, tadilat, ev avantajı, borç, tamir ve bütün kartlar. Yeni oyun, eşya, oda, mekân ve kartı oyunun tablolarından kendisi görür; kart seçimi `CareerNumbers.Choices` tablosundaki huya bakar.
- Aynı tohum hep aynı oyunu verir. Oyuncunun kaydına ve ayarlarına yazmaz.
- **Gerçekten farkı:** salonda yürüme yoktur, personel işe hemen yetişir. Devriyenin geçişi sokak kurallarıyla taklit edilir. Süs seçimi kabadır (türünden en çok iki tane). Sonuçlar elle oynanarak doğrulanmadı.

## Çalıştırmak

Unity'de **Casino > Denge Botu**: hızlı (20 oyun) ya da tam (200 oyun). Komut satırından, Unity kapalıyken:

```
Unity.exe -batchmode -nographics -quit -projectPath . -executeMethod Casino.EditorTools.BalanceReport.Batch -bot balanced -runs 20
```

- `-bot careful,balanced,greedy,careless`, `-runs 200`, `-first 0` (ilk tohum), `-only barbut` (1. mekânda tek masa türü), `-at 3` (oyun o mekânda başlar, `-only` orada geçerli olur), `-nights 20`, `-diary` (tek oyunun gece gece defteri).
- Sonuç `Builds/denge/` klasörüne yazılır, depoya girmez. 20 oyun bot başına en çok bir buçuk dakika; 200 oyunun tamamı yaklaşık 30 dakika sürer (dengeli tek başına 13-18). Bir sayıyı denerken `-runs 20` yeter.
- Bot `Assets/Editor/BalanceBot.cs`, eşya yerleştirmesi `BotHall.cs`, tablo `BalanceReport.cs`.

# Denge ölçümü

Dört bot, oyunu ekransız ama gerçek kurallarla oynadı: her biri 200 oyun, oyun başına 60 gece. İlk ayar [#343](https://github.com/tunadeniz1304/216oyun/issues/343), son ayar [#391](https://github.com/tunadeniz1304/216oyun/issues/391). Botlar artık kumarhaneyi, sahneyi, sanatçıları ve balinayı da oynuyor.

**Ölçülen sürüm:** `1c202cc` (23 Aralık 2026). İçinde main `9446cad` var. Sonradan gelenler bu tabloda yoktur.

## Sonuç

| | Temkinli | Dengeli | Açgözlü | Dikkatsiz |
| --- | --- | --- | --- | --- |
| 2. mekâna geçen | %60 | %97 | %94 | %0 |
| 2. mekâna geçiş, ortanca gece | 51 | **24** | 23 | - |
| Geçenlerin %10-%90 aralığı | 28-53 | 19-30 | 19-35 | - |
| 3. mekâna geçen | %35 | %89 | %35 | %0 |
| 3. mekâna geçiş, ortanca gece | - | **40** | - | - |
| Geçenlerin %10-%90 aralığı | 42-58 | 34-46 | 40-58 | - |
| Şehrin bir numarası olan | %19 | %82 | %27 | %0 |
| Olanlarda ortanca gece | 56 | 49 | 49 | - |
| 60 geceyi bitiren | %99 | %89 | %58 | %0 |
| Baskınla biten | %1 | %10 | %42 | %50 |
| Hacizle biten (iflas) | %0 | %2 | %1 | %51 |
| Oyun başına baskın | 0,4 | 3,4 | 4,9 | 1,2 |
| Gece başına kâr, 1. mekân | $146 | $471 | $538 | $4 |
| Gece başına kâr, 2. mekân | $2.315 | $2.686 | $3.748 | - |
| Gece başına kâr, 3. mekân | $7.671 | $10.604 | $10.089 | - |
| Kumarhanede sahneli gece | %35 | %61 | %73 | - |
| Kumarhanede balinalı gece | %18 | %42 | %0 | - |
| Balina başına kasaya kalan | $299 | $657 | - | - |
| Son kasa, ortanca | $7.374 | $128.584 | $48.539 | $4 |
| Bittiği gece, ortanca | 60 | 60 | 60 | 13 |

Ortanca geçiş gecesi bütün oyunlar üzerindendir, hiç geçemeyen en sona sayılır. Yarıdan azı geçtiyse ortanca yoktur. Yüzdeler yuvarlandığı için toplam 100'den bir fazla çıkabilir.

## Hedefler

| Hedef | Durum |
| --- | --- |
| Dengeli bot 2. mekâna 15-25. gecede geçer | Tutuyor: ortanca 24 |
| Dengeli bot 3. mekâna 35-45. gecede geçer | Tutuyor: ortanca 40 (ilk ayarda 47) |
| Dikkatsiz bot çoğunlukla kaybeder | Tutuyor ama sert: 200 oyunun hepsini kaybetti, ortanca 13. gecede |
| Temkinli bot nadiren kaybeder | Tutuyor: %1. Bedeli yavaşlık, %40'ı 2. mekânı hiç göremiyor |
| Tek kazanan yol olmasın | Tutuyor: hiçbir mekânda tek masa türü karışık salonu açıkça geçmiyor, aşağıda |

Üç kişinin elle oynayıp doğrulaması daha yapılmadı.

## Tek kazanan oyun var mı?

Dengeli bot, 1. mekânda yalnız bir masa türü alabilseydi (100'er oyun, 40 gece):

| 1. mekânda | 2. mekâna geçen | Ortanca gece | Gece başına kâr, 1. mekân |
| --- | --- | --- | --- |
| Serbest | %97 | 24 | $484 |
| Yalnız barbut | %97 | 24 | $502 |
| Yalnız Hi-Lo | %75 | 30 | $318 |

İlk ayarda yalnız barbut 22, serbest 25, yalnız Hi-Lo 46. gecede geçiyordu.

Doğrudan o mekânda başlayan bot (28'er oyun, 16 gece; az oyun olduğu için kaba):

| Masalar | 2. mekân, gecede kâr | 3. mekân, gecede kâr |
| --- | --- | --- |
| Karışık | $2.563 | $7.671 |
| Yalnız barbut | $2.385 | $7.365 |
| Yalnız Hi-Lo | $2.478 | $6.396 |
| Yalnız blackjack | - | $4.841 |
| Yalnız rulet | - | $4.237 |

Makineler hepsinde serbesttir. 2. mekânda rulet ve blackjack ölçülmedi: bot onları $6.000 ile başlayınca almıyor.

Dengeli botun masaları:

| Mekân | Oyun | Masa başına gece geliri | Fiyatını kaç gecede çıkarır |
| --- | --- | --- | --- |
| 1 | Barbut | $269 | 3,3 |
| 1 | Hi-Lo | $160 | 2,5 |
| 2 | Rulet (çoğu VIP odada) | $1.640 | 1,8 |
| 2 | Barbut | $336 | 2,7 |
| 2 | Blackjack | $334 | 4,5 |
| 2 | Çarkıfelek | $268 | 3,7 |
| 2 | Hi-Lo | $212 | 1,9 |
| 2 | Mayın | $190 | 5,3 |
| 2 | Slot (sıra) | $190 | 9,3 |
| 2 | Roket | $162 | 7,4 |
| 3 | Rulet | $556 | 5,4 |
| 3 | Blackjack | $347 | 4,3 |
| 3 | Barbut | $335 | 2,7 |
| 3 | Slot (sıra) | $318 | 7,6 |
| 3 | Çarkıfelek | $258 | 3,9 |
| 3 | Hi-Lo | $217 | 1,8 |
| 3 | Roket | $180 | 6,7 |
| 3 | Mayın | $172 | 5,8 |
| 3 | Video poker | $139 | 5,1 |

Gelirden maaş ve elektrik düşülmemiştir. Ucuz masa parasını çabuk çıkarır, pahalı masa aynı yere daha çok para sığdırır.

## Değişen sayılar: son ayar (#391)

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
| Temkinli | Kasada pay bırakır, borç almaz, adil ve dikkatli kartları seçer, iki fedai tutar, VIP masasını balinaya göre kurar |
| Dengeli | Büyük alışverişin eksiğini bankadan tamamlar, adil ve cömert kartları seçer, VIP masasını balinaya göre kurar |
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
- Sonuç `Builds/denge/` klasörüne yazılır, depoya girmez. 20 oyun bot başına en çok bir buçuk dakika; 200 oyunun tamamı yaklaşık 21 dakika sürer (dengeli tek başına 12). Bir sayıyı denerken `-runs 20` yeter.
- Bot `Assets/Editor/BalanceBot.cs`, eşya yerleştirmesi `BotHall.cs`, tablo `BalanceReport.cs`.

# Denge ölçümü

Dört bot, oyunu ekransız ama gerçek kurallarla oynadı: her biri 200 oyun, oyun başına 60 gece ([#343](https://github.com/tunadeniz1304/216oyun/issues/343)). Bu ilk ayardır. 3. mekânın kendisi, sahne, balina ve son ayar [#391](https://github.com/tunadeniz1304/216oyun/issues/391)'de.

**Ölçülen sürüm:** `82d2c8f` (23 Aralık 2026). İçinde main `3ffedb2` var: 2. mekânın odaları (#332), özel müşteri olayları (#336) ve sesler (#342). Sonradan gelenler bu tabloda yoktur.

## Sonuç

| | Temkinli | Dengeli | Açgözlü | Dikkatsiz |
| --- | --- | --- | --- | --- |
| 2. mekâna geçen | %59 | %94 | %71 | %0 |
| 2. mekâna geçiş, ortanca gece | 52 | **25** | 35 | - |
| Geçenlerin %10-%90 aralığı | 32-53 | 20-32 | 23-47 | - |
| 3. mekâna geçen | %26 | %81 | %4 | %0 |
| 3. mekâna geçiş, ortanca gece | - | 47 | - | - |
| 60 geceyi bitiren | %99 | %79 | %82 | %0 |
| Baskınla biten | %1 | %20 | %18 | %55 |
| Hacizle biten (iflas) | %0 | %2 | %0 | %46 |
| Oyun başına baskın | 0,3 | 2,6 | 5,5 | 1,1 |
| Gece başına kâr, 1. mekân | $153 | $460 | $508 | $7 |
| Gece başına kâr, 2. mekân | $1.956 | $2.479 | $3.372 | - |
| Gece başına kâr, 3. mekân | $7.910 | $8.265 | $8.675 | - |
| Son kasa, ortanca | $6.188 | $80.994 | $42.113 | $40 |
| Bittiği gece, ortanca | 60 | 60 | 60 | 13 |

Ortanca geçiş gecesi bütün oyunlar üzerindendir, hiç geçemeyen en sona sayılır. Yarıdan azı geçtiyse ortanca yoktur. Yüzdeler yuvarlandığı için toplam 100'den bir fazla çıkabilir.

## Hedefler

| Hedef | Durum |
| --- | --- |
| Dengeli bot 2. mekâna 15-25. gecede geçer | Tutuyor ama sınırda: ortanca 25. Oyunların yaklaşık yarısı 25. geceden sonra geçiyor |
| Dikkatsiz bot çoğunlukla kaybeder | Tutuyor, hatta sert: 200 oyunun hepsini kaybetti, ortanca 13. gecede |
| Temkinli bot nadiren kaybeder | Tutuyor: %1. Bedeli yavaşlık, %41'i 2. mekânı hiç göremiyor |
| Tek kazanan yol olmasın | **1. mekânda tutmuyor**, aşağıda |
| Dengeli bot 3. mekâna 35-45. gecede geçer | #391'in hedefi. Şu an ortanca 47 |

## Tek kazanan oyun var mı?

Dengeli bot 1. mekânda yalnız bir masa türü alabilseydi (60'ar oyun; sonraki mekânlarda serbest):

| 1. mekânda | 2. mekâna geçen | Ortanca gece | Gece başına kâr, 1. mekân |
| --- | --- | --- | --- |
| Serbest | %94 | 25 | $460 |
| Yalnız barbut | %100 | 22 | $568 |
| Yalnız Hi-Lo | %78 | 46 | $211 |

1. mekânda satılan iki masadan barbut açıkça iyi: parası yeten hep barbut almalı. Hi-Lo ucuz başlangıç masası olarak kalıyor. Barbutun gelirini kısmak bunu düzeltirdi ama 2. mekâna geçişi 25'in ötesine iterdi; o yüzden zorlanmadı. #391 için not: Hi-Lo'yu güçlendirmek ilk gecenin $20-60 kâr sınırına (D-03) takılıyor.

2. ve 3. mekânda tek kazanan yok. Dengeli botun masaları:

| Mekân | Oyun | Masa başına gece geliri | Fiyatını kaç gecede çıkarır |
| --- | --- | --- | --- |
| 1 | Barbut | $308 | 3,9 |
| 1 | Hi-Lo | $121 | 3,3 |
| 2 | Rulet | $1.459 | 2,1 |
| 2 | Barbut | $372 | 3,2 |
| 2 | Çarkıfelek | $222 | 4,5 |
| 2 | Blackjack | $186 | 8,1 |
| 2 | Slot (sıra) | $177 | 7,5 |
| 2 | Hi-Lo | $159 | 2,5 |
| 2 | Mayın | $109 | 9,2 |
| 2 | Roket | $101 | 11,9 |
| 3 | Barbut | $628 | 1,9 |
| 3 | Rulet | $533 | 5,6 |
| 3 | Slot (sıra) | $424 | 5,5 |
| 3 | Blackjack | $404 | 3,7 |
| 3 | Çarkıfelek | $352 | 2,8 |
| 3 | Hi-Lo | $253 | 1,6 |
| 3 | Mayın | $189 | 5,3 |
| 3 | Roket | $179 | 6,7 |
| 3 | Video poker | $62 | 14,5 |

Gelirden maaş ve elektrik düşülmemiştir. 2. mekânda ruletin yüksek geliri büyük olasılıkla VIP odadan: bot oraya rulet koyuyor, VIP odası olmayan 3. mekânda aynı masa $533 getiriyor. VIP masaları ayrıca ölçülmedi. Video poker zayıf, #391'de bakılmalı.

## Değişen sayılar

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

KARARLAR'daki sayılara dokunulmadı: mekân fiyatları, itibar şartları, baskın ve rüşvet şansları aynı.

Aynı botlar aynı kodda eski sayılarla (20'şer oyun, kaba): dengeli 2. mekâna ortanca 39. gecede geçti, temkinlinin yalnız %5'i geçebildi. 3. mekânda dengeli gecede $12.887 kazanıyordu.

İlk gece hâlâ D-03 aralığında: ortanca kâr $55 (`CostsTests`).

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
| Temkinli | Kasada pay bırakır, borç almaz, adil ve dikkatli kartları seçer, iki fedai tutar |
| Dengeli | Büyük alışverişin eksiğini bankadan tamamlar, adil ve cömert kartları seçer |
| Açgözlü | Kasa payını yükseltir, borçla hızlı büyür, açgözlü ve gözü kara kartları seçer |
| Dikkatsiz | Kartı okumadan seçer, rastgele alır, tefeciden borçlanır, gece ikonlarının çoğunu kaçırır |

- Bot yalnız oyuncunun yapabildiklerini yapar: mekân, oda, eşya, personel, tadilat, ev avantajı, borç, tamir ve bütün kartlar. Yeni oyun, eşya, oda, mekân ve kartı oyunun tablolarından kendisi görür; kart seçimi `CareerNumbers.Choices` tablosundaki huya bakar.
- Aynı tohum hep aynı oyunu verir. Oyuncunun kaydına ve ayarlarına yazmaz.
- **Gerçekten farkı:** salonda yürüme yoktur, personel işe hemen yetişir. Devriyenin geçişi sokak kurallarıyla taklit edilir. Süs seçimi kabadır (türünden en çok iki tane). Sonuçlar elle oynanarak doğrulanmadı.

## Çalıştırmak

Unity'de **Casino > Denge Botu**: hızlı (20 oyun) ya da tam (200 oyun). Komut satırından, Unity kapalıyken:

```
Unity.exe -batchmode -nographics -quit -projectPath . -executeMethod Casino.EditorTools.BalanceReport.Batch -bot balanced -runs 20
```

- `-bot careful,balanced,greedy,careless`, `-runs 200`, `-first 0` (ilk tohum), `-only barbut` (1. mekânda tek masa türü), `-diary` (tek oyunun gece gece defteri).
- Sonuç `Builds/denge/` klasörüne yazılır, depoya girmez. 20 oyun bot başına en çok bir buçuk dakika; 200 oyunun tamamı yaklaşık 21 dakika sürer (dengeli tek başına 12). Bir sayıyı denerken `-runs 20` yeter.
- Bot `Assets/Editor/BalanceBot.cs`, eşya yerleştirmesi `BotHall.cs`, tablo `BalanceReport.cs`.

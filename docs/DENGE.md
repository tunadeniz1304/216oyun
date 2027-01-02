# Denge ölçümü

Beş bot, oyunu ekransız ama gerçek kurallarla oynadı; ölçümler 100 ya da 200 oyun, oyun başına 60 gece. İlk ayar [#343](https://github.com/tunadeniz1304/216oyun/issues/343), ikincisi [#391](https://github.com/tunadeniz1304/216oyun/issues/391), üçüncüsü [#450](https://github.com/tunadeniz1304/216oyun/issues/450), son ayar [#562](https://github.com/tunadeniz1304/216oyun/issues/562). [#652](https://github.com/tunadeniz1304/216oyun/issues/652) ölçümünden sonra [#685](https://github.com/tunadeniz1304/216oyun/issues/685), [#688](https://github.com/tunadeniz1304/216oyun/issues/688) ve son ölçüm [#696](https://github.com/tunadeniz1304/216oyun/issues/696). Botlar erken kapatmayı, ünlü şarkıcıyı, salon genişletmeyi, kumarhanenin yeni hedeflerini, geç hedefleri, gala gecesini, parselleri, oda basamaklarını, afişi ve gece hamlelerini de oynuyor.

## Geçerli ölçüm: çift ödül düzeldi (#1377)

2 Ocak 2027. Bot başına 30 oyun, 60 gece, tohumlar 0-29; main `39c662990` ve #1377. **Oyuncu tipleri için geçerli tablo budur.** Aşağıdaki bölümler ve [EKSIKLER](EKSIKLER.md) kendi günlerinin ölçümüdür.

| Ölçü | Borçsuz temkinli | Temkinli | Dengeli | Açgözlü | Dikkatsiz |
| --- | --- | --- | --- | --- | --- |
| 2. mekâna geçen | %97, gece 18 | %100, gece 19 | %100, gece 18 | %97, gece 14 | %7 |
| 3. mekâna geçen | %97, gece 34 | %100, gece 34 | %93, gece 32 | %20 | %0 |
| Şehrin bir numarası olan | %23 | %33 | %33 | %20 | %0 |
| 60 geceyi bitiren | %87 | %97 | %97 | %23 | %3 |
| Baskınla biten | %13 | %3 | %3 | %77 | %80 |
| Hacizle biten | %0 | %0 | %0 | %0 | %17 |
| Gece başına kâr, 1. mekân | $665 | $849 | $868 | $1.293 | $140 |
| Gece başına kâr, 2. mekân | $2.446 | $3.072 | $2.888 | $6.285 | -$159 |
| Gece başına kâr, 3. mekân | $3.859 | $5.349 | $6.265 | $10.574 | - |
| Son kasa, ortanca | $38.604 | $41.308 | $40.718 | $4.670 | $178 |
| Sonda müşteri güveni | 6 | 3 | 4 | 8 | 24 |

### Kaymanın sebebi

#1365'in bulduğu erken geçişin sebebi #1337'ydi (PR #1345). 1. mekâna kâr hedefi eklenirken `LateGoals.CompleteCurrent` içinde bir `return` unutulmuş: her hedef kendi ödülüne ek olarak kumarhanenin ödülünü de veriyordu (ilkinde $250 yerine $2.750). Ödül ve hedef sayılarının hiçbiri değişmedi.

| Dengeli bot | 30 Aralık (#1234) | Çift ödülle (#1365) | Düzelince (#1377) | Hedef |
| --- | --- | --- | --- | --- |
| 2. mekâna geçiş | gece 19 | gece 10 | gece 18 | 15-25 |
| 3. mekâna geçiş | gece 37 | gece 26 | gece 32 | 35-45 |
| Gece başına kâr, 1. mekân | $843 | $2.192 | $868 | - |

### Hedefin dışında kalanlar

- **3. mekâna geçiş** üç gece erken. #1131'de de 33'tü, eski bir sapma.
- **Açgözlü fazla baskın yiyor:** %77, hedef %20-35. Fazla para bunu örtüyormuş, sebebi bulunamadı. Denenenler (açgözlü, aynı tohumlar):
  - 30 Aralık main'i (`7a5247c9d`) %50; #1288 sonrası (`2ac47aa98`) %50; 31 Aralık sonu (`b9a9c126b`) %90. Artış bu son ikisinin arasında.
  - Kaçakçı teklifi (13.4) açıkken %78, kapalıyken %70 (60'ar oyun). Fark şanstan da çıkabilir, tek başına açıklamıyor.
  - 1. mekân hedeflerinin itibarı kapalıyken 2. mekâna geçiş 14'ten 26. geceye kaydı, baskın %70'te kaldı.
- **Müşteri güveni dibe yapışıyor:** dengeli botta oyun sonunda 4, #1234'te 93'tü. #1277 güvenin 100'e yapışmasını önlemek için kazancı yarıya indirdi ve "Tourists felt burned" cezasını ekledi. Kumarhanede balinalı gece bu arada %21'den %1'e indi (güven düşükken balina gelmez). Güven sayıları geri alınıp denenmedi.

## Eski ölçüm: beş oyuncu tipi (#1365)

1 Ocak 2027. Bot başına 30 oyun, 60 gece, tohumlar 0-29; main `0b778b11e` (#1364 içinde) ve #1365. Bu tablo çift ödül hatasıyla ölçüldü, geçerli tablo yukarıda (#1377).

| Ölçü | Borçsuz temkinli | Temkinli | Dengeli | Açgözlü | Dikkatsiz |
| --- | --- | --- | --- | --- | --- |
| 2. mekâna geçen | %97, gece 11 | %100, gece 10 | %100, gece 10 | %97, gece 14 | %10 |
| 3. mekâna geçen | %90, gece 30 | %93, gece 28 | %100, gece 26 | %47 | %0 |
| Şehrin bir numarası olan | %43 | %63 | %73 | %33 | %0 |
| 60 geceyi bitiren | %87 | %97 | %93 | %47 | %0 |
| Baskınla biten | %13 | %3 | %7 | %53 | %83 |
| Hacizle biten | %0 | %0 | %0 | %0 | %17 |
| Gece başına kâr, 1. mekân | $2.024 | $1.878 | $2.192 | $3.123 | $157 |
| Gece başına kâr, 2. mekân | $2.842 | $3.549 | $6.069 | $7.521 | -$195 |
| Gece başına kâr, 3. mekân | $4.856 | $6.359 | $17.214 | $11.210 | - |
| Son kasa, ortanca | $43.966 | $58.843 | $261.173 | $8.860 | $185 |

### Hedefin dışında kalanlar

- **2. mekâna geçiş erken:** hedef 15-25. gece, temkinli ve dengeli 10'da, borçsuz 11'de. #1234'te 18-19 idi.
- **3. mekâna geçiş erken:** hedef 35-45, dengeli 26'da.
- **Açgözlü fazla baskın yiyor:** %53, hedef %20-35. #1234'te %37 idi. Son kasası dengelininkinin 0,03 katı, hedef 1-2 katı.
- **Borçsuz temkinli** oyunların %13'ünü baskınla bitiriyor.
- **Bunlar #1365'ten gelmiyor.** Aynı botlar aynı main'de #1365 olmadan da ölçüldü (aşağıda). Değişim 30 Aralık ile 1 Ocak arasında birleşen işlerden. Erken geçişin sebebi #1377'de bulundu, bu iş hiçbir gelir sayısını değiştirmedi.

### #1365'in etkisi

| Ölçü | Temkinli, önce → sonra | Dengeli | Açgözlü |
| --- | --- | --- | --- |
| 2. mekâna geçen | gece 10 → 10 | gece 10 → 10 | gece 14 → 14 |
| 3. mekâna geçen | %93 → %93 | %100 → %100 | %53 → %47 |
| 60 geceyi bitiren | %93 → %97 | %93 → %93 | %43 → %47 |
| Baskınla biten | %7 → %3 | %7 → %7 | %57 → %53 |
| Gece başına kart (45. geceye kadar / sonra) | 1,48 / 1,79 → 1,49 / 1,80 | 1,50 / 1,80 → 1,50 / 1,82 | 1,55 / 2,03 → 1,55 / 2,02 |
| 12.1 gelen oyun | %87 → %43 | %77 → %53 | %60 → %57 |
| 12.2 gelen oyun | %83 → %0 | %73 → %0 | %60 → %0 |
| 13.1 gelen oyun | %40 → %60 | %37 → %50 | %43 → %50 |
| 9.4 bayram, oyun başına | 2,90 → 3,90 | 2,90 → 3,90 | 1,73 → 2,30 |

- 12.1 artık çalışan VIP odası ve masası, 12.2 kasa bankosu ister: eskiden ikisi de bunlar yokken geliyordu, azalmalarının sebebi bu. Bu botlar banko kurmaz, 12.2 onlara hiç gelmez. Kasiyer tutan temkinli botta (15 oyun) 12.2 oyunların %93'ünde, oyun başına 1,73 kez geldi.
- Ölçümden sonra bulundu: 12.1 ve 12.2 bedeli iki kez kesiyordu, artık bir kez kesiyor. Tablolar iki kez kesen kodla ölçüldü; yalnız 12.1 etkiler (oyun başına en çok 1 kez), yeniden ölçülmedi.
- Farkların çoğu şanstan da çıkar: 30 oyunda bir oyun %3 eder.

## Olay bedelleri yeni ölçeğe çekildi (#1234)

30 Aralık 2026. Bot başına 30 oyun, 60 gece, tohumlar 0-29. **Önce:** main `749a03e66`. **Sonra:** #1234 dalı; arada main'e giren #1232, #1233, #1236, #1237, #1239, #1241 ve #1242 de içinde, yani fark yalnız bu işin değildir.

| Ölçü | Temkinli | Dengeli | Açgözlü |
| --- | --- | --- | --- |
| 2. mekâna geçen | %100, gece 20 → 18 | %93, gece 18 → %97, gece 19 | %83, gece 29 → %87, gece 35 |
| 3. mekâna geçen | %93, gece 37 → %97, gece 34 | %93, gece 35 → %90, gece 37 | %20 → %17 |
| Şehrin bir numarası olan | %43 → %47 | %37 → %37 | %17 → %10 |
| 60 geceyi bitiren | %87 → %83 | %87 → %93 | %50 → %63 |
| Baskınla biten | %13 → %17 | %13 → %7 | %50 → %37 |
| Gece başına kâr, 1. mekân | $824 → $827 | $880 → $843 | $1.002 → $977 |
| Gece başına kâr, 2. mekân | $3.135 → $3.365 | $3.288 → $3.331 | $7.926 → $7.946 |
| Gece başına kâr, 3. mekân | $8.990 → $7.418 | $8.902 → $9.947 | $14.681 → $15.048 |
| Son kasa, ortanca | $40.513 → $43.652 | $62.440 → $51.258 | $31.042 → $51.476 |

- **Bozulan bir şey görünmüyor.** Farklar botlara göre iki yöne de gidiyor. 30 oyunda bir oyun %3 eder; bu kadar fark şanstan da çıkar.
- **3. mekânın ölçeği eskimiş görünüyor.** Tutarlar #1010 ölçümünün $18.918'ine göre yazıldı (#1162 ve #1234 böyle istedi). Dengeli botun kârı ise #1234'ten önce de $8.902 çıktı, 2. mekânda $4.122 yerine $3.288. Yani 3. mekânda bedellerin gerçek payı yazılanın yaklaşık iki katı, Necmi'nin "iyi gece" sınırı ($12.500) da ortalama gecenin üstünde. Bütün tablolar aynı ölçekte olduğu için burada yalnız bir kısmı indirilmedi; 100 oyunluk yeni bir ölçümle hepsi birlikte ele alınmalı.
- Ev sahibi kartı (2.8) dengeli botta oyun başına 1,30'dan 0,90'a indi: sınırı artık kâra oranlı.

## Düzeltmelerden sonra (#1131)

29 Aralık 2026. Bot başına 100 oyun, 60 gece, tohumlar 0-99; #1126, #1128, #1129 ve #1010 içinde. **Oyunun hiçbir sayısı değişmedi**, nedeni aşağıda.

| Ölçü | Borçsuz temkinli | Temkinli | Dengeli | Açgözlü | Dikkatsiz |
| --- | --- | --- | --- | --- | --- |
| 2. mekâna geçen | %100, gece 19 | %100, gece 19 | %100, gece 17 | %93, gece 31 | %7 |
| 3. mekâna geçen | %96, gece 37 | %97, gece 33 | %99, gece 33 | %25 | %0 |
| Şehrin bir numarası olan | %54 | %86 | %80 | %14 | %0 |
| 60 geceyi bitiren | %93 | %98 | %99 | %74 | %1 |
| Baskınla biten | %7 | %2 | %1 | %26 | %69 |
| Son kasa, ortanca | $55.827 | $104.502 | $178.816 | $73.734 | $130 |
| 1. mekânda en çok bekleten şart, oyun başına gece | Para 17,7, itibar 11,9 | Para 16,2, itibar 10,8 | Para 15,5, itibar 11,0 | **İtibar 31,6**, para 14,7 | Para 12,7, hedefler 11,0 |

Sonuçlar #1010 ölçümüyle aynı: #1129 yalnız kasiyeri değiştirdi, bu botlar kasiyer tutmaz. İşin 30 oyunluk ölçümünde sınırı aşan iki baskın satırı 100 oyunda hedefin içinde.

### Baskın şansı gece içinde değişince (#1161)

29 Aralık 2026. Aynı tohumlar, bot başına 100 oyun, 60 gece; #1162'nin yeni fiyatlarından önce. Şans artık gecenin başındaki ısıya değil o anki ısıya bakar, bankodaki uyarı bahis çarpanlarını sayar, gözcü rüşveti her yerde düşürür.

| Ölçü | Dengeli, önce | Dengeli, sonra | Açgözlü, önce | Açgözlü, sonra |
| --- | --- | --- | --- | --- |
| 2. mekâna geçen | %100, gece 17 | %99, gece 17 | %93, gece 31 | %95, gece 31 |
| 3. mekâna geçen | %99, gece 33 | %98, gece 33 | %25 | %28 |
| Şehrin bir numarası olan | %80 | %80 | %14 | %17 |
| 60 geceyi bitiren | %99 | %97 | %74 | %71 |
| Baskınla biten | %1 | %3 | %26 | %29 |
| Son kasa, ortanca | $178.816 | $169.817 | $73.734 | $60.164 |

- Baskın iki botta da biraz arttı, ikisi de hedefin içinde: dengelide en çok %10, açgözlüde %20-35.
- **Yüksek limitin ısısı 1, 2 ve 4 olarak kaldı.** Dengeli bot oyunda 25,8, açgözlü 32,5 kez bastı. Isı artık aynı gece baskın getirebildiği için hamlenin bedeli gerçek oldu, ayrıca artırmaya gerek yok.

### Hedefin dışında kalan üç satır

Her satır için en çok bir sayı denendi, ikisi de geri alındı:

| Denenen (dengeli, 100 oyun) | 3. mekâna geçiş | Son kasa | Neden bırakıldı |
| --- | --- | --- | --- |
| Bugünkü oyun | 33 | $178.816 | |
| İtibarın yavaşlığı (`ReputationStep`) 8,5 → 9,5 | 34 | $219.373 | Yalnız bir gece geciktirdi, kasa azalmadı |
| Kumarhanenin zenginliği (`Wealth`) 2,5 → 2,2 | 33 | $119.338 | Hedefe yetmedi. "Hot summer"da baskınla biten dengeli oyun %15'ten %25'e çıktı, bir numara olan %25'ten %13'e indi |

- **3. mekâna iki gece erken geçiliyor.** 2. mekânda para (10,5 gece) ve itibar (9,8) neredeyse eşit bekletiyor. İtibarı yavaşlatınca oyuncu o gecelerde para biriktiriyor, geçiş az oynuyor.
- **Dengelinin son kasası yüksek ve çok dağınık:** oyunların onda biri $46.459'un altında, onda biri $611.411'in üstünde bitiyor. Erken büyüyen salon kazancını katlıyor, tek sayı bunu düzeltmiyor.
- **Açgözlünün son kasası dengelininkinin 0,41 katı.** Oyunların ancak dörtte biri kumarhaneyi görüyor, büyük kazanç orada. Kumarhanenin zenginliği bu yüzden açgözlüyü neredeyse etkilemiyor ($77.252).

### Tek masa türüyle oynamak

Dengeli bot, 100'er oyun. 1. mekân 40 gecelik oyundan; 2. ve 3. mekân doğrudan orada başlayan 16 gecelik oyundan. Gece başına kâr:

| Krupiyeli masalar | 1. mekân | 2. mekân | 3. mekân |
| --- | --- | --- | --- |
| Karışık | $850 | $5.040 | $4.061 |
| Yalnız barbut | $843 | $5.571 | $2.031 |
| Yalnız Hi-Lo | $658 | $2.735 | - |
| Yalnız Under and over 7 | $783 | - | - |
| Yalnız poker | - | - | $3.934 |
| Yalnız blackjack | - | - | $1.105 |
| Yalnız rulet | - | - | $963 |

2. mekânda barbutun önde oluşu eskiden 28 oyunda %3'tü, şimdi 100 oyunda %11. Makineler hepsinde serbesttir.

### Açgözlü neden geç geçiyor?

| Açgözlü, 100 oyun | 2. mekâna geçiş | 1. mekânda itibar beklenen gece | 3. mekâna geçen | Son kasa |
| --- | --- | --- | --- | --- |
| Bugünkü oyun | 31 | 31,6 | %25 | $73.734 |
| Yeni oyunlar kapalı (`-off games`) | 26 | 25,3 | %36 | $61.293 |
| Yeni eşyalar kapalı (`-off extras`) | 29 | 32,0 | %15 | $130.281 |
| İkisi de kapalı | 26 | 24,2 | %34 | $136.263 |

- Yedi gecelik gecikmenin beşi yeni oyunlardan geliyor. Bot 1. mekânda Hi-Lo yerine "Under and over 7" alıyor. Memnun müşteriden gelen itibar 10 gecede 14,0'dan 12,0'a iniyor, geçişi de itibar bekletiyor.
- Dengeli ve temkinli bot aynı masayı alıyor ama gecikmiyor. Masaya dokunulmadı.

### Kasiyer tutan neden geride?

Dengeli bot, 100'er oyun:

| | Son kasa | Kumarhanede rulet masası, masa-gece |
| --- | --- | --- |
| Kasiyer yok | $178.816 | 26.092 |
| 1 kasiyer | $97.932 | 20.203 |
| Banko var, kasiyer yok | $106.915 | 22.399 |
| Banko geç alınır (4 masadan sonra, para bolken) | $108.679 | 19.529 |
| Banko bedava, kasiyer yok | $182.818 | 25.301 |

- Fark 100-199 tohumlarında da var: $203.792'ye karşı $122.755.
- **Neden bankonun fiyatı.** $600 masalara gitmeyince salon daha yavaş büyüyor, fark 60 gecede katlanıyor. Maaş, bankonun yeri ve kasa sırası değil: banko bedava olunca fark kapanıyor.
- #1129'daki tahmin (banko erken alındığı için) tutmadı: geç alınca da aynı kasa kalıyor.
- Son üç satır bota geçici eklenen seçeneklerle ölçüldü, depoda yok. Bedava banko yalnız bir kez, 0-99 tohumlarıyla ölçüldü.
- Bankonun fiyatına dokunulmadı: hedefler tablosunda bir satırı yok, ucuzlatmak ekibin kararı.

## Atmosfer turunun fiyatları (#1010)

29 Aralık 2026. Bot başına 100 oyun, 60 gece, tohumlar 0-99. **Önce:** bu tur başlamadan (`c6d8e6f2`, o günkü botlarla). **Sonra:** `f50aa055`; #1126 ve #1128 içinde, #1129 değil. Botlar artık yeni oyunları, odaları ve eşyaları alıyor, Craps'a iki krupiye veriyor. 100 oyunda 5-6 oyunluk fark rastlantı olabilir.

| Ölçü | Borçsuz temkinli | Temkinli | Dengeli | Açgözlü | Dikkatsiz |
| --- | --- | --- | --- | --- | --- |
| 2. mekâna geçen | %99, gece 18 → %100, gece 19 | %100, gece 18 → 19 | %100, gece 18 → 17 | %96, gece 24 → %93, gece 31 | %5 → %7 |
| 3. mekâna geçen | %94 → %96, gece 37 | %100, gece 32 → %97, gece 33 | %95, gece 32 → %99, gece 33 | %23 → %25 | %0 |
| Şehrin bir numarası olan | %46 → %54 | %86 | %75 → %80 | %17 → %14 | %0 |
| 60 geceyi bitiren | %92 → %93 | %99 → %98 | %97 → %99 | %79 → %74 | %0 → %1 |
| Baskınla biten | %8 → %7 | %1 → %2 | %3 → **%1** | %21 → %26 | %64 → %69 |
| Gece başına kâr, 1. mekân | $578 → $610 | $756 → $805 | $805 → $850 | $963 → $1.006 | $45 → $72 |
| Gece başına kâr, 2. mekân | $2.821 → $3.236 | $3.720 → $3.734 | $3.791 → $4.122 | $7.406 → $8.668 | $91 → −$2 |
| Gece başına kâr, 3. mekân | $9.102 → $8.681 | $15.292 → $14.276 | $20.096 → $18.918 | $14.414 → $13.733 | - |
| Son kasa, ortanca | $49.874 → $55.827 | $143.559 → $104.502 | $220.136 → $178.816 | $133.473 → $73.734 | $46 → $130 |
| Sonda itibar / ısı / güven | 96 / 44 / 90 → 96 / 42 / 90 | 98 / 41 / 94 → 98 / 40 / 88 | 97 / 64 / 93 → 98 / 60 / 91 | 49 / 81 / 9 → 47 / 81 / 4 | 32 / 79 / 18 → 37 / 84 / 25 |

- **Tur oyunu bozmadı.** Geçiş geceleri ve baskınlar aynı düzeyde. Son kasa dengelide %19, temkinlide %27 azaldı, 3. mekânda kâr %5-7 düştü.
- **Hiçbir yeni oyun baskın değil.** En çok kazandıran Under and over 7, 1. mekândaki oyun kazancının %27'si. 2. ve 3. mekânda yeni oyunların hiçbiri %5'i geçmiyor. Eski oyunlar ağır basmayı sürdürüyor: 2. mekânda Street craps %72-76, 3. mekânda rulet %69-75 (açgözlüde ikisi de daha az).
- **Açgözlü 2. mekâna yedi gece geç geçiyor** ve son kasası neredeyse yarıya indi. Nedeni #1131'de: çoğu yeni oyunlar.

### Değişen sayılar (#1010)

| Sayı | Dosya | Taslak | Yeni | Neden |
| --- | --- | --- | --- | --- |
| Baccarat | `Baccarat.cs` | $6.000 | $3.000 | Salonda bedelini 20 gecede çıkarmıyordu, kimi gece zarar ettiriyordu |
| Craps | `Craps.cs` | $5.000 | $3.000 | İki krupiye ister, kasa payı %1,4: dolu salonda öteki masalardan müşteri alır |
| Giant slot | `BigSlotKeno.cs` | $4.000 | $2.500 | Sıradan slottan ($2.400) az getiriyor |
| Sic Bo | `SicBo.cs` | $1.800 | $900 | Aynı yere konan blackjack'in altında kalıyor |
| Three card poker | `ThreeCard.cs` | $1.700 | $1.200 | Blackjack'in ($1.500) yaklaşık yarısını getiriyordu |
| Glass block bar | `PackClubRoom.cs` | $1.900 | $3.000, kumarhanede $6.000 | Oda istemeden bar odasıyla aynı içkiyi satar. Oda ve tezgâh kulüpte yaklaşık $3.900, kumarhanede $8.100 |
| Cash machine | `PackClubMoney.cs` | $1.200 | $600 | Gecede $20-$115 |
| Photo booth, Karaoke corner | `PackClubMoney.cs` | $950, $1.300 | $300, $400 | Gecede $20 ve $26: bedeli 50 geceyi buluyordu, kulüpte ise yaklaşık 16 gece geçiyor |
| Cigarette machine, Popcorn cart | `PackClubMoney.cs` | $450, $300 | $150, $120 | Gecede $10 ve $8 |
| `WithdrawTrust` | `PackClubMoney.cs` | 0,5 | 0,1 | Aşağıda |

**Para çekme makinesi tuzaktı.** Her çekişte güven 0,5 düşüyordu, kumarhanede gecede yaklaşık 2 puan. Güveni artıran her şeyin toplamı ise gecede 1 puanı biraz geçiyor. Kısa ölçümlerde (8-24 oyun) temkinli ve dengeli bot oyunu 90 yerine 41-56 güvenle bitirdi. Güvenin 40 puanı müşterinin cebinden yaklaşık %10 eksiltir (`NightNumbers.Pocket`): $18.000'lık gecede $1.800. Makine ise en çok $225 kazandırıyordu. Şimdi gecede 0,4 puandan az düşürüyor.

### Aynı yere hangi oyun konsa?

Temkinli ve dengeli bot, 10'ar oyun, on gecede bir (`-worths`). Salondaki ilk krupiyeli masanın yerine sırayla her oyun konup aynı akşam on tohumla hesaplandı. Masanın şansı karışmasın diye bahislerin kasa payı toplandı; krupiye maaşı ve elektrik düşüldü. Kalın yazılanlar bu turun oyunları.

| Mekân | Oyun | Fiyat | Salonda, gecede | Bedelini kaç gecede çıkarır | VIP odada, gecede |
| --- | --- | --- | --- | --- | --- |
| 1 | Street craps | $600 | $143 | 4,2 | - |
| 1 | **Under and over 7** | $500 | $96 | 5,2 | - |
| 1 | **Tombala** | $450 | $55 | 8,1 | - |
| 1 | Hi-Lo | $400 | $42 | 9,6 | - |
| 1 | **High card** | $500 | $22 | 23,2 | - |
| 2 | Slots | $2.400 | $497 | 4,8 | - |
| 2 | Street craps | $600 | $411 | 1,5 | $2.247 |
| 2 | Blackjack | $1.500 | $291 | 5,2 | $1.677 |
| 2 | Wheel of fortune | $1.000 | $281 | 3,6 | - |
| 2 | Roulette | $3.000 | $250 | 12,0 | $1.849 |
| 2 | **Derby machine** | $1.800 | $197 | 9,1 | - |
| 2 | **Three card poker** | $1.200 | $177 | 6,8 | $1.865 |
| 2 | Hi-Lo | $400 | $175 | 2,3 | $1.453 |
| 2 | **Bingo** | $2.000 | $152 | 13,1 | $748 |
| 2 | Rocket | $1.200 | $126 | 9,5 | - |
| 2 | Plinko | $1.100 | $117 | 9,4 | - |
| 2 | Mines | $1.000 | $111 | 9,0 | - |
| 2 | **Coin pusher** | $900 | $98 | 9,2 | - |
| 2 | **Sic Bo** | $900 | −$43 | - | $1.054 |
| 3 | Poker | $4.000 | $1.632 | 2,5 | $3.821 |
| 3 | Street craps | $1.500 | $898 | 1,7 | $4.042 |
| 3 | **Electronic roulette** | $3.200 | $826 | 3,9 | - |
| 3 | Slots | $2.400 | $821 | 2,9 | - |
| 3 | **Derby machine** | $1.800 | $547 | 3,3 | - |
| 3 | **Giant slot** | $2.500 | $522 | 4,8 | - |
| 3 | Blackjack | $1.500 | $521 | 2,9 | $3.036 |
| 3 | Roulette | $2.250 | $420 | 5,4 | $2.989 |
| 3 | Wheel of fortune | $1.500 | $414 | 3,6 | - |
| 3 | Hi-Lo | $800 | $393 | 2,0 | $2.644 |
| 3 | **Keno** | $1.500 | $336 | 4,5 | - |
| 3 | **Baccarat** | $3.000 | $173 | 17,4 | $1.683 |
| 3 | Plinko | $1.100 | $143 | 7,7 | - |
| 3 | Rocket | $1.200 | $87 | 13,8 | - |
| 3 | Mines | $1.000 | $82 | 12,2 | - |
| 3 | Video poker | $700 | $66 | 10,6 | - |
| 3 | **Craps** | $3.000 | −$380 | - | $457 |

- Salon doluyken sayı küçük, hatta eksi çıkabilir: yeni masa müşterinin bir bölümünü daha çok kazandıran masadan alır. Sic Bo ve Craps salonda böyle; VIP odada ikisi de kazandırır.
- **Botlar Baccarat, Craps, Sic Bo ve Bingo'yu ucuzlayınca da neredeyse hiç almıyor**, çünkü en çok kazandıranı seçiyorlar. Onları oyuncu görünüşü ve çeşidi için alır.
- Oyalayan eşyalar (bilardo, langırt, pinball), bilet kiosku, bozuk para makinesi ve ikramiye kulesi bu hesapta $0 çıktı: bot salonunda yer bekleyen ya da kasada kuyruk az. Fiyatlarına dokunulmadı.
- Odalar kendi işlerinde ölçüldü: mutfak (#1005) ve bahis salonu (#1008), ikisi de aşağıda ve KARARLAR'da. Fiyatları değişmedi.

## İçki geliri ve düşük güven (#786)

**Ölçülen sürüm:** `755e13b0` üstüne bu iş (27 Aralık 2026). Bot başına 60 oyun, tohumlar 0-59. Bu kadar oyunda 3-4 oyunluk fark (%5-7) rastlantı olabilir.

**Botun oynayışı da değişti:** artık getireceği içki parası maaşını geçtikçe garson ve barmen alıyor. Eskiden tek garsonda kalıyordu, elle oynayanın bulduğu açık bu yüzden ölçümlerde görünmüyordu. "Önce" yeni botun eski kurallarla oynadığı oyundur; o yüzden sayılar #746'dan biraz farklı.

**Ne değişti?**

| Kural | Eski | Yeni |
| --- | --- | --- |
| Garson ve barmenin içkiye katkısı | Birbirinin üstüne çarpılıyordu: altı garson ve iki barmen, hepsi 5 yetenek, ×6,7 | Toplanıyor, hepsi birlikte en çok +%150 (×2,5) |
| Müşteri güveni "Low" (34'ün altı) | Yalnız bütçe biraz küçülüyordu | Müşteri de azalıyor (sıfırda −%20) |
| Aynı durumda itibar, gecede | 0 | 2. mekânda en çok −0,4, 3. mekânda en çok −0,8 |

| Ölçü | Borçsuz temkinli | Temkinli | Dengeli | Açgözlü | Dikkatsiz |
| --- | --- | --- | --- | --- | --- |
| 2. mekâna geçen | %98, gece 18 → %100, gece 18 | %100, gece 17 | %100, gece 18 | %98, gece 22 → %100, gece 24 | %3 |
| 3. mekâna geçen | %95, gece 38 → %97, gece 38 | %100, gece 35 → %98, gece 35 | %100, gece 32 → %98, gece 32 | %33 → %17 | %0 |
| Şehrin bir numarası olan | %33, gece 49 | %58, gece 49 → %53, gece 42 | %80, gece 42 → %73, gece 42 | %32, gece 56 → %13, gece 56 | %0 |
| 60 geceyi bitiren | %92 → %93 | %95 | %93 → %90 | %73 → %63 | %0 |
| Baskınla biten | %8 → %7 | %5 | %7 → %10 | %27 → %37 | %70 → %67 |
| Gece başına kâr, 2. mekân | $2.521 → $2.534 | $2.874 → $2.849 | $3.825 → $3.652 | $9.127 → $7.438 | $88 |
| Gece başına kâr, 3. mekân | $7.839 → $7.068 | $11.822 → $11.037 | $17.395 → $16.162 | $19.130 → $16.550 | - |
| Gece başına müşteri, 3. mekân | 52 → 50 | 77 → 75 | 100 | 83 → 73 | - |
| Son kasa, ortanca | $38.441 | $69.047 → $60.992 | $194.329 → $128.866 | $162.678 → $121.207 | $58 → $55 |
| Sonda itibar / ısı / güven | 96 / 52 / 90 → 98 / 53 / 92 | 97 / 52 / 96 → 98 / 50 / 96 | 97 / 58 / 93 → 97 / 56 / 91 | 54 / 81 / 7 → 44 / 82 / 8 | 32 / 93 / 14 → 32 / 92 / 14 |

- **Dengelinin son kasası üçte bir azaldı**, açgözlüyle aralarındaki fark kapandı. Baskınla biten %10, tam sınırda; fark iki oyun.
- **Temkinliler az etkilendi:** borçsuz temkinlinin son kasası aynı, temkinlininki %12 az, baskınları aynı.
- **Açgözlü bedel ödüyor:** 2. mekânda gecelik kârı beşte bir azaldı, kumarhaneye geçişi yarılandı. Baskınla biten %37, bandın (%20-35) bir oyun üstünde.
- **Dengeli kumarhaneye hâlâ 32. gecede geçiyor** (bant 35-45). Onu para değil itibar bekletiyor, bu iş o yüzden yavaşlatmadı.

### 2. mekânın zenginliği neden değişmedi?

İş, 2. mekânın `Wealth` değerini de (2,25) kısmayı istiyordu. Denendi ve bırakıldı: dengeliyi yavaşlatmadı, borçsuz temkinliyi kumarhaneye parasız götürüp batırdı. Hepsi yeni kurallarla, borçsuz temkinli, 60 oyun:

| 2. / 3. mekân zenginliği | Baskınla biten | 60 geceyi bitiren | Gece başına kâr, 3. mekân | Son kasa, ortanca |
| --- | --- | --- | --- | --- |
| 2,1 / 2,5 | %18 | %82 | $4.617 | $33.458 |
| 2,15 / 2,65 | %13 | %87 | $8.943 | $37.674 |
| **2,25 / 2,5 (kalan)** | %7 | %93 | $7.068 | $38.441 |
| 2,25 / 2,6 | %10 | %90 | $8.189 | $45.751 |

Dengelide 2,1 ile kumarhaneye geçiş yine 33. gecedeydi. Elle oynayanın 2. mekândaki erken zenginliği, dolu bar kadrosu düzeldikten sonra yeniden bakılacak bir konu.

## Araba çekilişi (#987)

Kart 3. mekânda bir kez, kasada en az $16.000 varken gelir. Dengeli bot, 3. mekânda başlayan 60 oyun, 22 gece; her ölçümde hep aynı araba seçildi (30 Aralık 2026, #1235):

| Araba | Fiyat | İhtimal | Müşteri, tutarsa / tutmazsa | Tutan hafta | Tutmayan hafta | Hırsızların payı | Beklenen kâr |
| --- | --- | --- | --- | --- | --- | --- | --- |
| Küçük şehir arabası | $4.000 | kesin | +%10 | $6.443 (56 oyun) | - | - | $2.443 |
| Mavi klasik | $8.000 | %60 | +%30 / +%5 | $16.316 (36 oyun) | $3.233 (20 oyun) | $828 | $2.255 |
| Kırmızı spor araba | $12.000 | %50 | +%60 / +%5 | $28.372 (29 oyun) | $2.933 (27 oyun) | $1.597 | $2.055 |

- Beklenen kâr = ihtimalle ağırlıklı getiri - fiyat - hırsızların payı. Hırsızların payı, arabanın eklediği soygun şansının beklenen zararıdır.
- Üçünün beklenen kârı yakın, riski farklıdır: tutan spor araba $14.775 kazandırır, tutmayan $10.664 kaybettirir.
- Eskiden şehir arabası $5.000'dı ve üç araba da soygun şansını aynı oranda artırıyordu. Beklenen kâr $1.503 / $1.654 / $3.405'ti, spor araba açık ara öndeydi (o ölçümde hırsızlar sayılmamıştı).
- Spor araba $13.000 olunca beklenen kârı $1.055'e iniyordu, fiyatı değişmedi.
- "Getirdiği" para, gecenin müşteri gelirinin çekiliş için gelen müşteri payıdır; rapordaki satırla aynı hesap.
- **İlk ölçümde üç araba da neredeyse parasının tamamını kaybettiriyordu** (haftada $165-$1.057): 3. mekânda salon çoğu gece dolu, müşteri çarpanı dolu salonda bir işe yaramıyordu. Araba artık salonun tavanını da aynı oranda yükseltir (şarkıcı gecesindeki gibi, bakana masa gerekmez).
- Kart $12.000 varken gelirse daha küçük salonlara denk geliyor ve üç araba da zarar ettiriyordu; sınır bu yüzden $16.000.

## Oyun kimi çağırır (#893)

Açık her oyun türü, onu seven müşteri tipini %4 çağırır, tip başına en çok %20. Aynı tohumlarla 30 oyun, kural kapalı ve açık:

| | Dengeli, kapalı | Dengeli, açık | Temkinli, kapalı | Temkinli, açık |
| --- | --- | --- | --- | --- |
| 2. mekâna geçiş, ortanca gece | 18 | 18 | 18 | 19 |
| 3. mekâna geçiş, ortanca gece | 32 | 33 | 31 | 31 |
| Şehrin bir numarası olan | %80 | %70 | %83 | %80 |
| Baskınla biten | %0 | %0 | %0 | %3 |
| Gece başına kâr, 1. mekân | $781 | $730 | $766 | $785 |
| Gece başına kâr, 2. mekân | $3,904 | $3,719 | $4,032 | $3,688 |
| Gece başına kâr, 3. mekân | $20,049 | $21,653 | $16,601 | $15,173 |

- Kural müşteri sayısını değil karışımını oynatır. Kazançtaki fark iki botta ters yöne gidiyor, ilerleme hızı aynı. Ayar değişmedi.
- 30 oyunda bir numara ve baskın farkı birkaç oyundur, kesin sonuç sayılmaz.

## Bu turun son ölçümü: yorgunluk ve kasa sırası (#850)

28 Aralık 2026. Bot başına 30 oyun, 60 gece. Önce: bu tur başlamadan (703e2617). Sonra: yorgunluk ve kasa sırası dahil hepsi.

| | Temkinli | Dengeli | Açgözlü |
| --- | --- | --- | --- |
| Son kasa, ortanca | $70.745 → $211.175 | $142.944 → $257.880 | $159.263 → $139.575 |
| 60 geceyi bitiren | %97 → %100 | %97 → %100 | %67 → %90 |
| Baskınla biten | %3 → %0 | %3 → %0 | %33 → %10 |
| 3. mekâna geçen | %97 → %100 | %100 → %97 | %27 → %40 |
| Gece başına kâr, 1. mekân | $731 → $766 | $753 → $781 | $946 → $983 |
| Gece başına kâr, 2. mekân | $2.838 → $4.032 | $3.693 → $3.904 | $8.551 → $7.764 |
| Gece başına kâr, 3. mekân | $8.451 → $16.601 | $15.598 → $20.049 | $19.481 → $12.805 |

- Dikkatli oynayan rahatladı, açgözlü daha az kazanıyor ama daha az batıyor.
- Yukarıdaki botlar kasiyer tutmaz. Kasa sırası ayrıca ölçüldü (`-tellers`), son kasa ortancası:

| 2. mekândan sonra | Temkinli | Dengeli |
| --- | --- | --- |
| 2 kasiyer | $84.937 | $86.683 |
| 2 kasiyer, sıranın cezası kapalı | $88.564 | $62.157 |

- Sıranın cezası sonucu bozmuyor: kapatınca kasa belirgin artmadı.
- Üçüncü kasiyer ölçülemedi: bot tek banko koyuyor, bankoda üçüncü kişiye yer yok. Sonuç iki kasiyerle aynı çıktı.
- Kasiyer tutan bot tutmayandan çok geride. Bot kasiyeri getirisine bakmadan alıyor; farkın nedeni #1131'de ölçüldü: bankonun fiyatı.

## Evin tarzı (#849)

27 Aralık 2026. Bot başına 30 oyun, 60 gece, 2. ve 3. mekânda hep aynı tarz (`-way high`, `full`, `back`).

| Ölçü | Bot | High table | Full house | Back door |
| --- | --- | --- | --- | --- |
| Son kasa, ortanca | Temkinli | $169.321 | $70.114 | $168.592 |
| | Dengeli | $220.437 | $244.874 | $282.775 |
| | Açgözlü | $179.298 | $197.804 | $140.419 |
| Gece başına kâr, 2. mekân | Temkinli | $3.787 | $3.086 | $3.694 |
| | Dengeli | $4.626 | $4.181 | $4.296 |
| | Açgözlü | $7.668 | $8.472 | $7.347 |
| 60 geceyi bitiren | Temkinli / dengeli / açgözlü | %93 / %100 / %83 | %90 / %97 / %80 | %100 / %100 / %83 |

- Üç tarz da bitirilebiliyor. Her botta başka tarz önde, hepsinde öne çıkan yok. Full house temkinli oyuncuya zayıf kalıyor: küçük salonu fazla müşteriyi oturtamıyor.
- İlk sayılarda (High bahis x1,2; Full bahis x0,9, içki x1,3) temkinlide High $233.372, Full $56.309'du; aralık daraltıldı. 30 oyunda uçlar geniştir.

## Gemi gecesi (#844)
Gemi gecesi oyundan kalktı (#936), ölçüm kayıt olarak durur.

27 Aralık 2026. Bot başına 12 oyun, 30 gece, davete hep "gemi" cevabı (`-boat board`). İyi gece: salon gecelerinin en iyi dörtte birinin başladığı yer.

| Başlangıç, bot | Gemi: ortanca | Gemi: kötü ve iyi uç (%10, %90) | Salon: ortanca | Salon: iyi gece |
| --- | --- | --- | --- | --- |
| 2. mekân, temkinli | $5.477 | -$1.300, $9.057 | $3.914 | $6.473 |
| 2. mekân, dengeli | $4.711 | -$2.712, $10.452 | $4.250 | $8.982 |
| 2. mekân, açgözlü | $4.335 | -$1.652, $10.268 | $8.122 | $11.612 |
| 3. mekân, temkinli | $6.617 | -$11.290, $20.169 | $6.864 | $18.991 |
| 3. mekân, dengeli | $7.590 | -$5.477, $21.859 | $8.606 | $23.085 |
| 3. mekân, açgözlü | $7.840 | -$415, $21.320 | $12.314 | $21.153 |

Bahis katı önce 1,5 ve 3'tü: gemi salonun çok altında kaldı ($1.163-$4.387), 3 ve 5 seçildi. Az masada büyük bahis olduğu için gemi salondan daha oynaktır.

## Risk ve olay kartları (#742)

**Ölçülen sürüm:** "Önce" `90d09557`, "Sonra" `dec2d022` (27 Aralık 2026). Bot başına 30 oyun, tohumlar 0-29. Bu kadar oyunda 1-2 oyunluk fark (%3-7) rastlantı olabilir.

| Ölçü | Temkinli | Dengeli | Açgözlü |
| --- | --- | --- | --- |
| 3. mekâna geçen | %100 → %100 | %100 → %100 | %33 → %27 |
| Şehrin bir numarası olan | %77 → %80 | %87 → %80 | %27 → %23 |
| 60 geceyi bitiren | %100 → %100 | %97 → %90 | %73 → %67 |
| Baskınla biten | %0 → %0 | %3 → %10 | %27 → %33 |
| Gece başına kâr, 2. mekân | $2.888 → $2.905 | $3.616 → $3.604 | $7.126 → $8.551 |
| Gece başına kâr, 3. mekân | $10.350 → $10.661 | $13.857 → $14.514 | $19.614 → $19.481 |
| Son kasa, ortanca | $85.671 → $87.723 | $125.078 → $101.798 | $149.211 → $159.263 |

- **Baskın hedefleri:** dengeli tam sınırda (en çok %10), açgözlü bandın içinde (%20-35). İkisinde de fark iki oyun. Gerçek bir artış olup olmadığına #746'nın 100 oyunluk ölçümünde bakılmalı.
- **Otel servisi (9.6):** küçük salonda pay gecede $17, dolu salonda servis gecede $113 daha iyi. İki yolun eşitlendiği turist başı ücret küçük salonda $11,5, dolu salonda $19,2; seçilen $15.

## 7. tur sonrası son ölçüm (#746)

**Ölçülen sürüm:** `38302496` (27 Aralık 2026, #743 dahil; yol haritası 10'un sonradan giren işleri yok). Bot başına 100 oyun, tohumlar 0-99. "Önce" #696'nın sonucudur. Bu işte oyunun hiçbir sayısı değişmedi, yalnız bot artık neyi beklediğini yazıyor.

| Ölçü | Borçsuz temkinli | Temkinli | Dengeli | Açgözlü | Dikkatsiz |
| --- | --- | --- | --- | --- | --- |
| 2. mekâna geçen | %100, gece 18 → %100, gece 18 | %100, gece 18 → %99, gece 18 | %100, gece 18 → %100, gece 18 | %99, gece 21 → %98, gece 23 | %3 → %3 |
| 3. mekâna geçen | %94, gece 35 → %93, gece 38 | %97, gece 35 → %97, gece 35 | %98, gece 33 → %100, gece 33 | %39 → %24 | %0 → %0 |
| Şehrin bir numarası olan | %62, gece 35 → %28, gece 49 | %78, gece 35 → %56, gece 49 | %93, gece 35 → %79, gece 42 | %32, gece 56 → %12, gece 49 | %0 → %0 |
| 60 geceyi bitiren | %95 → %93 | %96 → %96 | %97 → %98 | %75 → %68 | %0 → %0 |
| Baskınla biten | %5 → %7 | %4 → %4 | %3 → %2 | %25 → %32 | %64 → %63 |
| Gece başına kâr, 1. mekân | $557 → $594 | $697 → $691 | $724 → $726 | $925 → $951 | $16 → $23 |
| Gece başına kâr, 2. mekân | $2.755 → $2.476 | $3.042 → $2.837 | $3.622 → $3.655 | $7.528 → $8.833 | -$178 → -$152 |
| Gece başına kâr, 3. mekân | $8.907 → $5.887 | $11.658 → $9.049 | $15.106 → $15.598 | $17.725 → $16.883 | - |
| Son kasa, ortanca | $65.032 → $35.544 | $89.145 → $63.315 | $100.944 → $153.013 | $122.486 → $144.285 | $44 → $56 |
| Sonda itibar / ısı / güven | 98 / 49 / 91 → 97 / 52 / 91 | 98 / 49 / 92 → 97 / 48 / 92 | 97 / 56 / 93 → 98 / 56 / 94 | 56 / 78 / 7 → 51 / 83 / 7 | 32 / 86 / 14 → 31 / 90 / 13 |

- **Birincilik yarışı uzadı** (#743): dengeli birinciliği 35 yerine 42. gecede alıyor. Bedelini iki temkinli ödüyor, borçsuz temkinlinin birinci olması %62'den %28'e indi.
- **Dengelinin son kasası yine büyüdü** ($153.013). Tutmayan hedef budur; 2. mekânın kârına [#786](https://github.com/tunadeniz1304/216oyun/issues/786) bakacak.

### Açgözlü neden kumarhaneye geçemiyor?

#696'da nedeni bulunamamıştı. Bot artık 2. mekânda her gece hangi şartın eksik olduğunu ve itibarı neyin değiştirdiğini yazıyor.

- **Onu itibar durduruyor, para değil.** Oyun başına 23,6 gece itibar 70'in altında, yalnız 6,6 gece para eksik. Dengelide itibar 9,2 gece eksik.
- **En büyük kayıp "Unfair games":** kasa payı %10'u geçen gecelerin itibar cezası (#652), 10 gecede −9,2. Sonra "Tourist lost too fast" (−5,6) ve kötü geçen baskınlar (−4,0) geliyor. Mutlu misafirler ise yalnız +16,8 veriyor.
- **Kanıt:** aynı 100 tohum, yalnız bu itibar cezası kapalı:

| Açgözlü | Ceza var | Ceza yok |
| --- | --- | --- |
| 3. mekâna geçen | %24 | %68 |
| Şehrin bir numarası olan | %12 | %61 |
| Baskınla biten | %33 | %25 |
| Son kasa, ortanca | $143.754 | $132.506 |

- **Neden değiştirilmedi?** Bu bir hata değil, payı bilerek yükseltmenin bedeli. Açgözlü yine de 2. mekânda gecede $8.833 kazanıyor, dengelinin 2,4 katı; ceza kalkarsa adil oynamanın anlamı azalır. Oyuncu payı %10'un altına indirince ceza hemen durur, raporda da nedeni yazar.
- **Güven 7'yken ne oluyor?** Müşteri dengelideki 94 güvene göre yaklaşık %23 az parayla gelir (`NightNumbers.Pocket`) ve balina hiç gelmez. Kâr yine yüksek kaldığı için bu ceza da ağırlaştırılmadı.
- **Takılanlar:** 100 oyunun 74'ü 2. mekânda kaldı: 45'i geceleri bitirdi (35'inde yalnız itibar eksikti), 29'u baskınla bitti. Tohumları `Casino > Denge Botu` tablosunda yazıyor.
- Aynı 100 oyun iki kez koşunca oranlar birkaç puan oynadı (baskın %32 ve %33). Küçük farklara anlam yüklenmemeli.

## 6. tur sonrası son ölçüm (#696)

**Ölçülen sürüm:** "Önce" #688 ölçümünün sonrası (`cef79e90`), "Sonra" `0e0b1741` (26 Aralık 2026). Bot başına 100 oyun, tohumlar 0-99.

Bu ölçümde **botların oynayışı da değişti**: artık parsel alıyor, oda basamağı açıyor (#684), afiş asıyor ve gece hamlelerini yapıyor (#689). "Önce" bunları hiç oynamayan bottur. Yeni sistemler kapatılınca (`-off`) dengeli bot #688'deki sonucu birebir verdi, yani aradaki fark yalnız yeni sistemlerden ve aşağıdaki ayardan gelir. Dikkatsizin "önce"si de böyle ölçüldü.

### Ayardan önce ne oldu?

Temkinli bot, 20 oyun, tohumlar 0-19, her seferinde tek sistem açık. Sayılar ayardan öncekidir.

| Açık olan | Kumarhanede gecelik kâr | Şehrin bir numarası | Son kasa, ortanca |
| --- | --- | --- | --- |
| Hiçbiri | $8.496 | %75 | $63.287 |
| Parseller | $9.543 | %75 | $66.404 |
| Oda basamakları | $10.931 | %70 | $80.488 |
| Afişler | $13.965 | %90 | $214.896 |
| Gece hamleleri | $18.827 | %100 | $347.650 |

Parsel ve basamak dengeyi bozmuyordu. Afiş ve hamleler bedavaya yakındı: dördü birden açıkken temkinlinin son kasası 100 oyunda $331.221 oldu (#688'de $81.770) ve hiçbir oyun baskınla bitmedi. Bu ilk ölçümlerde bot sakin saati ısı 20'yi geçince yapıyor, afişte içki fiyatının mekânla arttığını bilmiyordu; son ölçümden önce ikisi de düzeltildi.

### Değişen sayılar (#696)

| Sayı | Eski | Yeni | Neden |
| --- | --- | --- | --- |
| "Raise the limit" ısısı | 0 | +1, basınca | Bedeli yoktu, her gece basmak hep doğruydu |
| "High table" bahsi | x1,2 | x1,1 | Dolu salonda müşteri kaybı bahis artışını karşılamıyordu |
| "Two for one" konforu | +2 | +1 | Etkisi yarılansa da botlar gecelerin yarısından çoğunda onu asıyordu |

- **Yazan bedel gerçek bedeldir:** yüksek limitin ısısı sakin geceyi bozmaz (`Heat.cs`). Bozsaydı gecenin −3'ü de gider, düğmede +1 yazarken 4 ısı gelirdi. Isı #1128'den beri mekâna göredir: 1, 2 ve 4.
- **Neden daha pahalı değil?** +2 ısıyla borçsuz temkinlinin şehrin bir numarası olması %38'e, temkinlinin son kasası $58.164'e indi: yeni araçları kullanan bot, kullanmayandan geri kaldı.

### Önce ve sonra

| Ölçü | Borçsuz temkinli | Temkinli | Dengeli | Açgözlü | Dikkatsiz |
| --- | --- | --- | --- | --- | --- |
| 2. mekâna geçen | %99, gece 24 → %100, gece 18 | %99, gece 19 → %100, gece 18 | %99, gece 20 → %100, gece 18 | %99, gece 21 → %99, gece 21 | %3 → %3 |
| 3. mekâna geçen | %86, gece 41 → %94, gece 35 | %98, gece 35 → %97, gece 35 | %96, gece 35 → %98, gece 33 | %55, gece 57 → %39 | %0 → %0 |
| Şehrin bir numarası olan | %50, gece 42 → %62, gece 35 | %83, gece 42 → %78, gece 35 | %75, gece 35 → %93, gece 35 | %44, gece 49 → %32, gece 56 | %0 → %0 |
| 60 geceyi bitiren | %91 → %95 | %98 → %96 | %95 → %97 | %76 → %75 | %0 → %0 |
| Baskınla biten | %9 → %5 | %1 → %4 | %5 → %3 | %24 → %25 | %79 → %64 |
| Gece başına kâr, 1. mekân | $414 → $557 | $576 → $697 | $571 → $724 | $774 → $925 | $32 → $16 |
| Gece başına kâr, 2. mekân | $2.224 → $2.755 | $2.687 → $3.042 | $2.743 → $3.622 | $6.856 → $7.528 | -$17 → -$178 |
| Gece başına kâr, 3. mekân | $7.449 → $8.907 | $10.015 → $11.658 | $10.538 → $15.106 | $17.237 → $17.725 | - |
| Gece başına müşteri, 2. mekân | 42 → 45 | 46 → 44 | 47 → 50 | 41 → 45 | 6 → 6 |
| Gece başına müşteri, 3. mekân | 61 → 63 | 80 → 83 | 81 → 102 | 100 → 86 | - |
| Salonu genişleten | %22, gece 57 → %23, gece 55 | %42, gece 53 → %37, gece 53 | %40, gece 52 → %51, gece 52 | %50, gece 53 → %25, gece 55 | - |
| Son kasa, ortanca | $45.755 → $65.032 | $81.770 → $89.145 | $82.731 → $100.944 | $153.461 → $122.486 | $92 → $44 |
| Sonda itibar / ısı / güven | 96 / 54 / 85 → 98 / 49 / 91 | 97 / 63 / 90 → 98 / 49 / 92 | 96 / 66 / 90 → 97 / 56 / 93 | 61 / 75 / 7 → 56 / 78 / 7 | 34 / 86 / 22 → 32 / 86 / 14 |

| Oyun başına | Borçsuz temkinli | Temkinli | Dengeli | Açgözlü | Dikkatsiz |
| --- | --- | --- | --- | --- | --- |
| "High table" afişi | 9,4 | 6,1 | 8,4 | 2,5 | 3,1 |
| "Two for one" afişi | 39,9 | 34,2 | 28,4 | 10,2 | 3,1 |
| "Neighbours' night" afişi | 2,2 | 5,2 | 5,2 | 31,9 | 3,1 |
| Limiti yükseltme | 36,2 | 34,6 | 27,4 | 28,3 | 3,5 |
| Sakin saat | 12,3 | 13,4 | 16,0 | 11,5 | 3,5 |
| İkram | 0,2 | 0,1 | 0,2 | 4,1 | 3,5 |

- **Tutan hedefler:** borçsuz temkinli 2. mekâna 18. gecede geçiyor (15-25), oyunların %94'ünde kumarhaneye ulaşıyor (en az %80). Dengelide baskınla biten %3 (en çok %10), açgözlüde %25 (%20-35). Açgözlünün son kasası dengelininkinin 1,2 katı (1-2).
- **#688'in bıraktığı bedeller:** borçsuz temkinlide baskınla biten %9'dan %5'e indi, şehrin bir numarası olan %50'den %62'ye çıktı. Kumarhanedeki gecelik kâr iki temkinlide de yeniden yükseldi. Borç alan temkinli iki sayıda biraz geriledi: baskınla biten %1 → %4, şehrin bir numarası olan %83 → %78.
- **Tutmayan hedef:** dengeli bot kumarhaneye 33. gecede geçiyor, bant 35-45. Yeni araçlar oyuncuyu iki gece öne aldı.
- **Açık kalan:** açgözlü kumarhaneye %55 yerine %39 oyunda ulaşıyor. Aynı 60 tohumda dört sistem de kapalıyken %62; basamak ve parsel, afiş ya da hamleler tek başına kapatılınca %37-42. Yani tek bir kural değil, nedeni bulunamadı.
- **Dikkatsiz** hâlâ her oyunu kaybediyor; baskın azaldı, iflas arttı (%21 → %36).
- **Botun sınırı:** "Two for one" iki temkinli botta gecelerin yarısından çoğunda asılıyor. Bot afişi tahminine göre seçer, tahmini de kabadır. Oyuncunun bunu fazla iyi bulup bulmadığına elle oynarken bakılmalı.

## Baskın, soygun ve kart bedelleri (#688)

**Ölçülen sürüm:** "Önce" #685 ölçümünün sonrası (`f7b48509`), "Sonra" `cef79e90` (26 Aralık 2026). Bot başına 100 oyun, tohumlar 0-99. Botların oynayışı değişmedi.

| Ölçü | Borçsuz temkinli | Temkinli | Dengeli | Açgözlü |
| --- | --- | --- | --- | --- |
| 2. mekâna geçen | %98, gece 24 → %99, gece 24 | %100, gece 19 → %99, gece 19 | %100, gece 20 → %99, gece 20 | %99, gece 21 → %99, gece 21 |
| 3. mekâna geçen | %89, gece 41 → %86, gece 41 | %100, gece 35 → %98, gece 35 | %98, gece 35 → %96, gece 35 | %71, gece 48 → %55, gece 57 |
| Şehrin bir numarası olan | %63, gece 42 → %50, gece 42 | %88, gece 42 → %83, gece 42 | %83, gece 42 → %75, gece 35 | %67, gece 49 → %44, gece 49 |
| 60 geceyi bitiren | %98 → %91 | %98 → %98 | %97 → %95 | %75 → %76 |
| Baskınla biten | %2 → %9 | %2 → %1 | %3 → %5 | %25 → %24 |
| Gece başına kâr, 1. mekân | $407 → $414 | $582 → $576 | $568 → $571 | $787 → $774 |
| Gece başına kâr, 2. mekân | $2.328 → $2.224 | $2.797 → $2.687 | $2.846 → $2.743 | $7.150 → $6.856 |
| Gece başına kâr, 3. mekân | $8.668 → $7.449 | $11.624 → $10.015 | $10.019 → $10.538 | $17.255 → $17.237 |
| Gece başına müşteri, 2. mekân | 45 → 42 | 46 → 46 | 48 → 47 | 40 → 41 |
| Gece başına müşteri, 3. mekân | 68 → 61 | 90 → 80 | 79 → 81 | 107 → 100 |
| Salonu genişleten | %23, gece 56 → %22, gece 57 | %51, gece 53 → %42, gece 53 | %39, gece 51 → %40, gece 52 | %68, gece 50 → %50, gece 53 |
| Son kasa, ortanca (%10-%90) | $52.922 → $45.755 | $109.364 → $81.770 | $69.309 → $82.731 | $161.314 → $153.461 |
| Sonda itibar / ısı / güven | 96 / 53 / 86 → 96 / 54 / 85 | 99 / 61 / 92 → 97 / 63 / 90 | 96 / 65 / 90 → 96 / 66 / 90 | 64 / 77 / 7 → 61 / 75 / 7 |

- **Hedefler:** borçsuz temkinli 2. mekâna 24. gecede geçiyor, oyunların %86'sında kumarhaneye ulaşıyor (en az %80). Dengelide baskınla biten oyun %5 (en çok %10), açgözlüde %24 (%20-35). Açgözlünün son kasası dengelininkinin 1,9 katı: #685'te 2,3'e çıkmıştı, 2 kat sınırı yeniden tutuyor.
- **Bedeli:** temkinli iki bot kumarhanede gecede %14 daha az kazanıyor. Borçsuz temkinlide baskınla biten oyun %2'den %9'a, şehrin bir numarası olan %63'ten %50'ye geldi. Açgözlü kumarhaneye %71 yerine %55 oyunda ulaşıyor. Sonraki denge işi bunlara bakmalı.

### Hangi kural etkiliyor

Borçsuz temkinli, aynı 60 oyun, her seferinde tek kural kapalı.

| Kural | Kumarhanede gecelik kâr | Şehrin bir numarası | Baskınla biten |
| --- | --- | --- | --- |
| Hepsi açık, polise verilen hırsız 6 ısı | $7.269 | %45 | %10 |
| Polise verilen hırsız ısı getirmiyor | $8.768 | %67 | %5 |
| Uyarılan krupiye gücenmiyor | $7.316 | %45 | %10 |
| Baskında tutmayan deneme bedava, avukat da 60'a indiriyor | $7.282 | %45 | %10 |

Kart (3.2) sık geldiği için 6 ısı birikiyordu. 2'ye indirildi: geri gelen para ile o ısının komiserdeki bedeli üç mekânda da birbirine yakın (`FairChoicesTests`).

## Kumarhane fiyatları, oda ve tadilat puanları (#685)

**Ölçülen sürüm:** "Önce" `d053991f`, "Sonra" `f7b48509` (26 Aralık 2026). Bot başına 100 oyun, tohumlar 0-99. Botların oynayışı değişmedi.

### Neden

Eşit koşulda (salonda tek masa, kapıda yeri dolduracak müşteri, krupiye maaşı düşülmüş; `VenuePriceTests`) masaların bedelini kaç gecede çıkardığı:

| Kumarhanede | Önce | Sonra |
| --- | --- | --- |
| Hi-Lo | $400, 1,9 gece | $800, 3,9 gece |
| Barbut | $600, 1,0 gece | $1.500, 2,6 gece |
| Çarkıfelek | $1.000, 1,8 gece | $1.500, 2,7 gece |
| Blackjack | $1.500, 3,5 gece | aynı |
| Poker | $4.000, 6,2 gece | aynı |
| Rulet | $3.000, 15,9 gece | $2.250, 12,0 gece |

Rulet tek başına zayıf görünür ama turistler, VIP oda ve balina onu seçer: botların gerçek oyununda 3,1 yerine 2,3 gecede çıkarıyor. Orada artık krupiyeli bütün masalar 2-3 gece arasında; önce barbut 0,9, Hi-Lo 1,1 geceydi.

### Önce ve sonra

| Ölçü | Borçsuz temkinli | Temkinli | Dengeli | Açgözlü |
| --- | --- | --- | --- | --- |
| 2. mekâna geçen | %98, gece 24 → %98, gece 24 | %100, gece 19 → %100, gece 19 | %100, gece 20 → %100, gece 20 | %99, gece 21 → %99, gece 21 |
| 3. mekâna geçen | %89, gece 41 → %89, gece 41 | %100, gece 35 → %100, gece 35 | %98, gece 35 → %98, gece 35 | %76, gece 46 → %71, gece 48 |
| Şehrin bir numarası olan | %65, gece 42 → %63, gece 42 | %90, gece 42 → %88, gece 42 | %86, gece 42 → %83, gece 42 | %73, gece 49 → %67, gece 49 |
| 60 geceyi bitiren | %99 → %98 | %97 → %98 | %95 → %97 | %78 → %75 |
| Baskınla biten | %1 → %2 | %3 → %2 | %5 → %3 | %22 → %25 |
| Gece başına kâr, 1. mekân | $407 → $407 | $582 → $582 | $568 → $568 | $787 → $787 |
| Gece başına kâr, 2. mekân | $2.329 → $2.328 | $2.797 → $2.797 | $2.846 → $2.846 | $7.428 → $7.150 |
| Gece başına kâr, 3. mekân | $8.220 → $8.668 | $11.134 → $11.624 | $10.485 → $10.019 | $16.840 → $17.255 |
| Gece başına müşteri, 2. mekân | 45 → 45 | 46 → 46 | 48 → 48 | 40 → 40 |
| Gece başına müşteri, 3. mekân | 79 → 68 | 100 → 90 | 93 → 79 | 103 → 107 |
| Salonu genişleten | %24, gece 56 → %23, gece 56 | %57, gece 54 → %51, gece 53 | %43, gece 52 → %39, gece 51 | %73, gece 49 → %68, gece 50 |
| Son kasa, ortanca (%10-%90) | $57.245 → $52.922 | $104.724 → $109.364 | $87.859 → $69.309 | $175.018 → $161.314 |
| Sonda itibar / ısı / güven | 97 / 49 / 87 → 96 / 53 / 86 | 99 / 61 / 90 → 99 / 61 / 92 | 99 / 63 / 91 → 96 / 65 / 90 | 61 / 76 / 6 → 64 / 77 / 7 |

- **Hedefler:** borçsuz temkinli 2. mekâna 24. gecede geçiyor ve oyunların %89'unda kumarhaneye ulaşıyor, ikisi de aynı kaldı. Dengeli botta baskınla biten oyun %3, sınır %10. Açgözlünün %25'i baskınla bitiyor, bant %20-35.
- **Tutmayan hedef:** açgözlünün son kasası dengelininkinin 2,3 katı, sınır 2. Önce 2,0 katıydı, yani zaten sınırdaydı. Dengelinin gecelik kârı kumarhanede %4 düştü, son kasası daha çok. Bu sayı oyundan oyuna çok oynuyor, sonraki denge işinde yine bakılmalı.
- **Çeşit:** botlar kumarhanede barbutu neredeyse bıraktı, yerine rulet ve blackjack koyuyor.

### Denenip bırakılanlar

İlki 100, ötekiler aynı tohumlarla 60 oyun.

| Deneme | Sonuç |
| --- | --- |
| Ucuz oyunlar 2. mekânda da pahalı (orada Hi-Lo $800, barbut $1.500; kumarhanede $1.200 ve $2.400) | Borçsuz temkinli kumarhaneye %89 yerine %39 oyunda ulaştı, temkinli %100 yerine %68. Taşınanın kasası boştur, ilk masalarını bunlarla kurar. |
| Yalnız kumarhanede pahalı, rulet aynı ($800-1.200, $1.500-2.400) | Kumarhanede gecelik kâr %8-15 düştü. Daha yumuşağı ($600, $1.200) da kurtarmadı. |
| Yalnız yeni oda ve tadilat puanları, fiyatlar aynı | Fark yok: puan dengeyi bozmuyor. |

## 5. tur sonrası son ölçüm (#652)

**Ölçülen sürüm:** "Önce" `269877ac`, 5. turun ([#636](https://github.com/tunadeniz1304/216oyun/issues/636)) bütün ekonomi, hedef ve olay işleri içinde. "Sonra" `637584d8`, üstüne [#652](https://github.com/tunadeniz1304/216oyun/issues/652) ayarı (25 Aralık 2026). Bot başına 100 oyun, tohumlar 0-99. Botların oynayışı değişmedi.

### Değişen sayılar (#652)

- **Haksız oyunun bedeli (yeni kural, `Heat.cs`):** o gece oynanan ellerin ortalama kasa payı %10'u geçerse her puanı ısı getirir, itibar götürür. 2. mekânda 0,3 ısı ve 0,25 itibar, kumarhanede 0,5 ısı ve 1 itibar; 1. mekânda bedeli yok. Hiçbir oyunun ilk ayarı sınırı geçmez, gece raporu nedenini yazar.
- **Kart bedelleri ve ödülleri:** hepsi dengeli botun gecelik kârına göre yeniden yazıldı. Her birinin gecelik kâra oranı üç mekân arasında en çok 1,15 kat oynar (`PoliceTaxCardsTests`).

| Bedel ya da ödül | Eski (1./2./3. mekân) | Yeni | Gecelik kârın yaklaşık payı |
| --- | --- | --- | --- |
| Avukat | $900 / $6.000 / $24.000 | $1.200 / $5.400 / $24.000 | 2 katı |
| Haydar, vergi cezası | $100 / $600 / $2.400 | $120 / $550 / $2.400 | %21 |
| Haraç | $150 / $600 / $2.500 | $120 / $570 / $2.500 | %21 |
| Kavga hasarı | $40 / $250 / $1.000 | $50 / $230 / $1.000 | %9 |
| Doktor | $60 / $350 / $1.400 | $70 / $325 / $1.400 | %12 |
| Yedek parça | $75 / $450 / $1.800 | $90 / $420 / $1.800 | %16 |
| Tesisatçı, komşuya hediye | $50 / $300 / $1.200 | $60 / $270 / $1.200 | %10 |
| Ses yalıtımı | $200 / $1.200 / $4.800 | $230 / $1.100 / $4.800 | %41 |
| Büyük ikramiye | $600 / $1.500 / $5.000 | $400 / $1.900 / $8.500 | %72 |
| Ünlüye ikram | $150 / $400 / $1.000 | $90 / $400 / $1.800 | %16 |
| Senet | $100 / $250 / $800 | $50 / $250 / $1.100 | %9 |
| Kafile indirimi | $60 / $150 / $450 | $35 / $160 / $700 | %6 |
| Hasan Amca'nın parası | $60 / $120 / $200 | $40 / $190 / $850 | %7 |
| Fiyat kırma, derbi ekranı | $50 / $300 / $1.200 | $60 / $270 / $1.200 | %10 |
| Rakibe karşı reklam | $200 / $1.200 / $4.800 | $240 / $1.100 / $4.800 | %42 |
| Günlük kampanya, gazeteciyi susturma | $100 / $600 / $2.400 | $120 / $550 / $2.400 | %21 |
| "Orası hileli" ilanı | $60 / $350 / $1.400 | $70 / $325 / $1.400 | %12 |
| Haftanın iddiası | $150 / $900 / $3.600 | $180 / $820 / $3.600 | %31 |
| Bedava çay (1. ve 2. mekân) | $40 / $250 | $55 / $270 | %10 |

### Hedefler

| Hedef | Önce | Sonra | |
| --- | --- | --- | --- |
| Borçsuz temkinli 2. mekâna 15-25. gecede geçer (ortanca) | 24 | 24 | tuttu, üst sınıra yakın |
| Borçsuz temkinli 3. mekâna en az %80 geçer | %93 | %87 | tuttu |
| Dengeli botta baskınla biten oyun en çok %10 | %4 | %1 | tuttu |
| Açgözlünün son kasası (ortanca) dengelininkinin 1-2 katı (yeni) | 3,1 katı | 1,6 katı | tuttu |
| Açgözlünün %20-35'i baskınla biter (yeni) | %28 | %24 | tuttu |

Açgözlü bandının anlamı: yüksek pay hâlâ daha çok kazandırır ama oyunların yaklaşık dörtte biri baskınla biter. Kazancı 2 katı geçerse adil oynamanın anlamı kalmaz, dengelinin altına inerse riski göze almanın.

### Önce ve sonra

Her hücre: önce → sonra.

| Ölçü | Borçsuz temkinli | Temkinli | Dengeli | Açgözlü | Dikkatsiz |
| --- | --- | --- | --- | --- | --- |
| 2. mekâna geçen | %100 → %99 | %100 → %100 | %99 → %100 | %100 → %99 | %6 → %5 |
| 2. mekâna geçiş, ortanca gece | 24 → 24 | 20 → 19 | 20 → 20 | 21 → 21 | - |
| 2. mekâna geçiş, sonra (%10-%90) | 16-45 | 16-26 | 15-29 | 16-27 | 22-57 |
| 3. mekâna geçen | %93 → %87 | %97 → %98 | %93 → %95 | %80 → %72 | %0 → %0 |
| 3. mekâna geçiş, ortanca gece | 41 → 42 | 35 → 34 | 35 → 36 | 39 → 49 | - |
| 3. mekâna geçiş, sonra (%10-%90) | 30-50 | 27-42 | 28-46 | 36-52 | - |
| Şehrin bir numarası olan | %73 → %68 | %83 → %90 | %80 → %87 | %74 → %68 | %0 → %0 |
| 60 geceyi bitiren | %98 → %96 | %98 → %99 | %96 → %99 | %72 → %76 | %1 → %1 |
| Baskınla biten | %2 → %4 | %2 → %1 | %4 → %1 | %28 → %24 | %72 → %71 |
| Baskınla biten, sonra (1./2./3. mekân) | %0/%1/%3 | %0/%0/%1 | %0/%0/%1 | %1/%22/%1 | %67/%4/%0 |
| Hacizle biten (iflas) | %0 → %0 | %0 → %0 | %0 → %0 | %0 → %0 | %27 → %28 |
| Oyun başına erken kapatılan gece | 4,8 → 4,9 | 7,0 → 7,2 | 8,3 → 8,6 | 0,0 → 0,0 | 0,0 → 0,0 |
| Oyun başına baskın | 0,7 → 0,6 | 1,2 → 1,0 | 1,5 → 1,7 | 5,1 → 5,6 | 1,2 → 1,0 |
| Gece başına kâr, 1. mekân | $423 → $390 | $587 → $589 | $568 → $559 | $782 → $786 | $72 → $51 |
| Gece başına kâr, 2. mekân | $2.458 → $2.400 | $2.710 → $2.915 | $2.691 → $2.788 | $7.721 → $7.196 | -$121 → $7 |
| Gece başına kâr, 3. mekân | $7.788 → $8.184 | $10.612 → $11.868 | $12.109 → $10.996 | $23.701 → $16.482 | - |
| Kumarhanede sahneli gece | %16 → %18 | %29 → %35 | %34 → %29 | %92 → %92 | - |
| Kumarhanede balinalı gece | %14 → %15 | %29 → %33 | %30 → %28 | %0 → %0 | - |
| Ünlü şarkıcı, oyun başına | 0,3 → 0,4 | 0,7 → 0,8 | 0,9 → 0,8 | 2,4 → 1,9 | - |
| Gala, son 15 gece (yapan) | %72 → %69 | %77 → %81 | %74 → %79 | %72 → %76 | - |
| Geç hedef, son 15 gece (açılan) | %100 → %98 | %100 → %100 | %98 → %100 | %72 → %76 | - |
| Geç hedef, son 15 gece (bitiren) | %97 → %93 | %100 → %100 | %95 → %100 | %72 → %76 | - |
| Salonu genişleten | %23 → %22 | %48 → %59 | %51 → %46 | %72 → %69 | - |
| Son kasa, ortanca | $54.849 → $57.598 | $93.967 → $125.953 | $95.297 → $95.406 | $295.334 → $151.333 | $84 → $68 |
| Son kasa, sonra (%10-%90) | $16.454 - $198.702 | $44.308 - $345.152 | $32.632 - $379.284 | $2.173 - $304.985 | -$79 - $432 |
| Sonda itibar / ısı / güven, sonra | 97 / 51 / 85 | 100 / 61 / 94 | 99 / 63 / 92 | 61 / 77 / 8 | 33 / 87 / 20 |

### 12 anlık olay

Oyun başına salonda çıkan simge, "sonra" ölçümü. Personelin çözdüğü iş sayılmaz.

| Olay | Borçsuz temkinli | Temkinli | Dengeli | Açgözlü | Dikkatsiz |
| --- | --- | --- | --- | --- | --- |
| 1.1 sarhoş | 1,39 | 3,32 | 3,48 | 6,65 | 0,12 |
| 1.2 kavga | 4,04 | 4,51 | 6,08 | 5,85 | 0,69 |
| 1.4 kuyruk | 3,28 | 7,79 | 8,93 | 0,07 | 0,00 |
| 1.5 çöp | 7,10 | 5,37 | 5,75 | 12,38 | 0,85 |
| 2.1 bozuk makine | 0,19 | 0,33 | 0,42 | 1,85 | 0,19 |
| 2.2 takılan çark | 0,48 | 1,52 | 1,27 | 0,68 | 0,00 |
| 2.5 patlayan boru | 1,70 | 2,85 | 2,75 | 3,14 | 0,15 |
| 4.1 hileci | 0,00 | 0,02 | 0,61 | 0,00 | 0,00 |
| 4.3 soygun | 2,10 | 1,79 | 3,37 | 4,23 | 0,24 |
| 5.2 tanınan polis | 13,54 | 20,88 | 0,00 | 0,00 | 0,00 |
| 6.2 kapıda VIP | 2,55 | 8,59 | 6,66 | 8,40 | 0,00 |
| 6.3 büyük ikramiye | 0,14 | 0,36 | 0,35 | 2,67 | 0,00 |

On ikisi de geliyor. #612'de 2.1 neredeyse, 2.2 hiç çıkmıyordu; 5. turun işlerinden sonra ikisi de görünüyor.

### 6.4 "Big win, little cash"

| 6.4 kartı | Borçsuz temkinli | Temkinli | Dengeli | Açgözlü | Dikkatsiz |
| --- | --- | --- | --- | --- | --- |
| Geldiği oyun | %2 → %1 | %14 → %9 | %3 → %3 | %5 → %5 | %0 → %0 |
| Şartı tutan oyun | %100 → %99 | %100 → %100 | %99 → %100 | %100 → %99 | %6 → %5 |
| Oyun başına kaç kez | 0,03 → 0,01 | 0,20 → 0,12 | 0,05 → 0,04 | 0,06 → 0,05 | 0,00 → 0,00 |

### Göze çarpanlar

- **Açgözlünün kaybı kumarhanede:** 3. mekânda gecelik kârı $23.701'den $16.482'ye indi, sondaki itibarı 84'ten 61'e. 2. mekândaki kârı ($7.196) hâlâ dengelininkinin 2,6 katı; onu orada baskın durduruyor (%22).
- **Cezanın sertliği ölçülerek seçildi:** aynı itibar kaybı 1. mekânda da işleyince açgözlü bot 2. mekâna geçemedi (40 oyunda %30, daha sert ayarda %0). O yüzden ilk mekânda bedeli yok.
- **Borçsuz temkinli yine sınıra yakın:** 24. gece, üst sınır 25. 3. mekâna geçişi %93'ten %87'ye indi. 1. mekânı zorlaştıran her değişiklikten sonra bu bot yeniden ölçülmeli.
- **Dengelinin son kasası arttı:** #612'de $72.534 idi, şimdi $95.406. Artış #652 ayarından önce de vardı ($95.297). #450'nin "kasa eskisinden az olsun" hedefi böylece tutmuyor; bu işte dokunulmadı.
- **6.4 seyrek:** şart neredeyse her oyunda tutuyor ama kart oyunların en çok %9'unda geliyor.
- **Şansın payı var:** tohumlar aynı olsa da bir bedel değişince oyunun devamı da değişir. Küçük farklar (birkaç puan) ayarın etkisi sayılmamalı.

## 4. tur sonrası ölçüm (#612)

**Ölçülen sürüm:** `8df7b70` (25 Aralık 2026), bot başına 100 oyun, tohumlar 0-99. 4. turun ([#589](https://github.com/tunadeniz1304/216oyun/issues/589)) ekonomi, hedef, personel, bar, tadilat ve reklam işleri içinde. Kumarhanenin poker masası (#611) da ölçümde. "Önce", aynı tohumlarla alttaki #562 ölçümünün "Sonra" tablosudur.

**Değişen tek sayı:** poker masasının bahis payı 0,25'ten 0,12'ye indi (`HouseEdge.cs`). 0,25'te dengeli bot pokerden gecede yaklaşık $2.460, ruletten $926 kazanıyordu; son kasası da $329.518'e çıkmıştı. Poker böyle kumarhanenin kazandıran tek masası oluyordu. 0,12'de poker gecede $1.379, rulet $959. Poker yine en kazançlı masa ama kasayı tek başına şişirmiyor. Botlar aynı kaldı.

İncelemenin 10 oyunluk koşusunda (`6f09b2e`) borçsuz temkinli 2. mekâna 28. gecede geçiyor, 3. mekâna oyunların %60'ında ulaşıyordu. 100 oyunda bu gecikme yok.

### Hedefler

| Hedef | Önce (#562) | Sonra (#612) | |
| --- | --- | --- | --- |
| Borçsuz temkinli 2. mekâna 15-25. gecede geçer (ortanca) | 24 | 24 | tuttu, üst sınıra yakın |
| Borçsuz temkinli 3. mekâna en az %80 geçer | %82 | %88 | tuttu |
| Dengeli botta baskınla biten oyun en çok %10 | %8 | %3 | tuttu |

### Önce ve sonra

Her hücre: önce → sonra.

| Ölçü | Borçsuz temkinli | Temkinli | Dengeli | Açgözlü | Dikkatsiz |
| --- | --- | --- | --- | --- | --- |
| 2. mekâna geçen | %99 → %100 | %100 → %100 | %99 → %100 | %99 → %100 | %3 → %5 |
| 2. mekâna geçiş, ortanca gece | 24 → 24 | 19 → 19 | 20 → 20 | 21 → 22 | - |
| 2. mekâna geçiş, sonra (%10-%90) | 17-39 | 16-29 | 16-30 | 20-35 | 22-43 |
| 3. mekâna geçen | %82 → %88 | %99 → %99 | %93 → %93 | %72 → %77 | %1 → %0 |
| 3. mekâna geçiş, ortanca gece | 44 → 42 | 36 → 36 | 38 → 37 | 51 → 44 | - |
| 3. mekâna geçiş, sonra (%10-%90) | 31-54 | 28-47 | 29-46 | 35-50 | - |
| Şehrin bir numarası olan | %24 → %50 | %53 → %77 | %70 → %73 | %64 → %75 | %0 → %0 |
| 60 geceyi bitiren | %86 → %93 | %94 → %98 | %92 → %97 | %76 → %75 | %2 → %0 |
| Baskınla biten | %14 → %7 | %6 → %2 | %8 → %3 | %24 → %25 | %77 → %70 |
| Baskınla biten, sonra (1./2./3. mekân) | %0/%2/%5 | %0/%0/%2 | %0/%1/%2 | %0/%20/%5 | %65/%5/%0 |
| Hacizle biten (iflas) | %0 → %0 | %0 → %0 | %0 → %0 | %0 → %0 | %21 → %30 |
| Oyun başına erken kapatılan gece | 6,7 → 7,0 | 12,2 → 10,3 | 12,5 → 10,8 | 0,0 → 0,0 | 0,0 → 0,0 |
| Oyun başına baskın | 1,1 → 0,8 | 1,5 → 1,3 | 2,2 → 1,9 | 6,0 → 5,3 | 1,3 → 1,1 |
| Gece başına kâr, 1. mekân | $397 → $413 | $627 → $568 | $603 → $565 | $750 → $734 | $54 → $49 |
| Gece başına kâr, 2. mekân | $2.069 → $2.214 | $2.757 → $2.886 | $3.034 → $2.857 | $6.464 → $7.393 | $2.223 → $11 |
| Gece başına kâr, 3. mekân | $2.426 → $4.641 | $5.225 → $9.768 | $10.242 → $9.735 | $25.196 → $24.509 | -$1.354 → - |
| Kumarhanede sahneli gece | %2 → %7 | %10 → %25 | %25 → %24 | %85 → %89 | - |
| Kumarhanede balinalı gece | %1 → %5 | %9 → %22 | %21 → %22 | %0 → %0 | - |
| Ünlü şarkıcı, oyun başına | 0,0 → 0,1 | 0,2 → 0,6 | 0,6 → 0,5 | 1,4 → 1,8 | - |
| Gala, son 15 gece (yapan) | %4 → %12 | %18 → %42 | %40 → %42 | %69 → %75 | - |
| Geç hedef, son 15 gece (açılan) | %81 → %100 | %99 → %100 | %91 → %99 | %70 → %75 | - |
| Geç hedef, son 15 gece (bitiren) | %37 → %80 | %72 → %91 | %76 → %90 | %67 → %75 | - |
| Salonu genişleten | %1 → %7 | %14 → %34 | %32 → %35 | %54 → %68 | - |
| Son kasa, ortanca | $17.856 → $40.860 | $33.222 → $79.008 | $46.168 → $72.534 | $108.488 → $257.656 | $74 → $59 |

Dengeli botun son kasasının %10-%90 aralığı $24.915-$311.682.

### 12 anlık olay

Oyun başına salonda çıkan simge. Personelin çözdüğü iş sayılmaz: ekransız ölçümde simge çıkmadan biter.

| Olay | Borçsuz temkinli | Temkinli | Dengeli | Açgözlü | Dikkatsiz |
| --- | --- | --- | --- | --- | --- |
| 1.1 sarhoş | 1,19 | 2,73 | 3,41 | 6,83 | 0,14 |
| 1.2 kavga | 3,80 | 4,42 | 5,86 | 6,35 | 0,81 |
| 1.4 kuyruk | 4,41 | 8,29 | 9,58 | 0,19 | 0,00 |
| 1.5 çöp | 7,08 | 5,76 | 5,91 | 12,08 | 0,91 |
| 2.1 bozuk makine | 0,02 | 0,00 | 0,00 | 0,00 | 0,04 |
| 2.2 takılan çark | 0,00 | 0,00 | 0,00 | 0,00 | 0,00 |
| 2.5 patlayan boru | 1,80 | 2,66 | 2,81 | 3,10 | 0,14 |
| 4.1 hileci | 0,04 | 0,02 | 0,59 | 0,00 | 0,00 |
| 4.3 soygun | 2,07 | 1,98 | 3,31 | 4,25 | 0,21 |
| 5.2 tanınan polis | 9,68 | 15,86 | 0,00 | 0,00 | 0,00 |
| 6.2 kapıda VIP | 0,79 | 5,73 | 5,43 | 9,67 | 0,00 |
| 6.3 büyük ikramiye | 0,03 | 0,39 | 0,22 | 2,50 | 0,00 |

On biri geliyor. 2.2 (takılan çark) 500 oyunun hiçbirinde çıkmadı: botlar eşyayı o kadar yıpratmadan onarıyor. 5.2'yi yalnız kapıcı tutan iki bot görüyor.

### Göze çarpanlar

- **Borçsuz temkinli sınıra yakın:** 24. gece, üst sınır 25. 1. mekânı zorlaştıran her değişiklikten sonra bu bot yeniden ölçülmeli.
- **Gala borçsuz oyuncuya uzak:** galayı son 15 gecede oyunların %12'sinde yapıyor. Geç hedefler ise her oyunda açılıyor.
- **2.1 çok seyrek, 2.2 hiç yok:** botlar eşyayı bozulmadan onarıyor. Onarmayan oyuncunun ne kadar gördüğü bu ölçümden çıkmaz.
- **Açgözlünün son kasası 2,4 katına çıktı** ($108.488 → $257.656). Oyunlarının dörtte biri yine baskınla bitiyor. Hedefi olmadığı için dokunulmadı.

## Güvenlik odası (#993)

Temkinli bot, 30 oyun, baştan sona. Üç ölçümde de aynı tohumlar.

| Ölçü | Odayı erken alan | Odayı para bollaşınca alan | Odayı hiç almayan |
| --- | --- | --- | --- |
| Gece başına kâr, 2. mekân | $3,639 | $3,768 | $3,768 |
| Gece başına kâr, 3. mekân | $11,693 | $13,453 | $13,555 |
| 60 geceyi bitiren | %97 | %97 | %97 |

- Erken alan bot 3. mekânda slot salonunu ya da sahneyi açamadı: oda, 8 odalık sınırdan ve duvardan yer yiyordu. Odasız aynı ölçüm $15,202 idi (main'in o günkü hâli), yani kayıp gecede $3,500.
- Bu yüzden oda sınırı güvenlik odası için bir arttı.
- Tablo slot salonu satıştan kalkmadan (#960) önce ölçüldü. Şimdi sınır 2. mekânda 7, 3. mekânda 8; odaların hepsi tablodaki boylarıyla yan yana sığar (2. mekânda güvenlik odası 2 m).
- Son iki sütun sınır değiştikten ve #972, #995, #969 geldikten sonra ölçüldü, ilk sütunla kuruşu kuruşuna karşılaştırılmaz.
- Bot odayı kaç oyunda aldığını yazmaz.

## Üç zorluk (#671)

Zorluk başına 100 oyun, aynı tohumlar 0-99 (#1131, 29 Aralık 2026). Çarpanlar `Difficulty.cs` içinde.

| Dengeli | Quiet street | Harbor | Hot summer |
| --- | --- | --- | --- |
| Çarpanlar | ısı 0,7 | 1 | ısı 1,4, kira 1,25 |
| 60 geceyi bitiren | %100 | %99 | %85 |
| Baskınla biten | %0 | %1 | %15 |
| 2. mekâna geçen | %100, gece 18 | %100, gece 17 | %99, gece 19 |
| 3. mekâna geçen | %100, gece 30 | %99, gece 33 | %88, gece 40 |
| Şehrin bir numarası olan | %94, gece 35 | %80, gece 42 | %25, gece 42 |
| Kumarhanede gecelik kâr | $26.581 | $18.918 | $6.015 |
| Son kasa, ortanca | $396.050 | $178.816 | $45.131 |

| Temkinli | Quiet street | Harbor | Hot summer |
| --- | --- | --- | --- |
| 60 geceyi bitiren | %99 | %98 | %90 |
| Baskınla biten | %1 | %2 | %10 |
| 2. mekâna geçen | %100, gece 19 | %100, gece 19 | %100, gece 18 |
| 3. mekâna geçen | %100, gece 31 | %97, gece 33 | %97, gece 39 |
| Şehrin bir numarası olan | %96, gece 42 | %86, gece 42 | %19, gece 49 |
| Kumarhanede gecelik kâr | $18.838 | $14.276 | $4.636 |
| Son kasa, ortanca | $232.480 | $104.502 | $45.655 |

2. mekâna üçünde de aşağı yukarı aynı gecede geçiliyor: zorluk asıl kulüpten sonra hissediliyor.

## Önce ve sonra: orta ve son oyun (#743)

Bot başına 30 oyun (tohum 0-29), normal zorluk. Yeni sabit geceler, zayıflayan afiş ve birinciliği savunan sahil rakibi birlikte ölçüldü.

| | Dengeli | Borçsuz temkinli | Açgözlü |
| --- | --- | --- | --- |
| Şehrin bir numarası olan | %97 → %83 | %50 → %30 | %23 → %20 |
| Birinci olduğu ortanca gece | 35 → **42** | 42 → 56 | 56 → 56 |
| Kumarhaneye geçtiği ortanca gece | 31 → 31 | 37 → 37 | geçen %27 → %20 |
| Baskınla biten | %3 → %3 | %27 → %13 | %33 → %27 |
| Kumarhanede gecelik kâr | $15.598 → $17.172 | $6.046 → $4.415 | $19.481 → $20.399 |
| Son kasa, ortanca | $142.944 → $236.998 | $38.738 → $41.240 | $159.263 → $181.290 |
| Oyun başına bayram (9.4) | 1,9 → 3,9 | 1,7 → 3,8 | 1,4 → 3,3 |

- **Yarış uzadı:** dengeli oyuncu birinciliği taşındıktan 4 gece sonra alıyordu, şimdi 11 gece sürüyor.
- **Bedeli:** temkinli oyuncunun üçte ikisinden fazlası birinci olamadan bitirir ("Stay first" %40 → %10). Bitirme oranı ise arttı.
- **Çözülmeyenler:** dengeli botun son kasası küçülmedi, büyüdü. 6.4 kartı botlarda hâlâ çok seyrek (%0-3): kart ikramiyeyle kasanın dar olmasını aynı anda ister, bot kasasını dar bırakmaz.
- 30 oyunda yüzdeler ±9 puana kadar oynar. Quiet street'in yeni ısı sayısı bu turda botla ölçülmedi.

## Borçsuz temkinli oyuncu ve bot ölçümü (#562)

**Ölçülen sürüm:** `d059256` üstüne #562 ayarı (25 Aralık 2026), bot başına 100 oyun, aynı tohumlar 0-99. "Önce" [#543](https://github.com/tunadeniz1304/216oyun/issues/543) geç hedefler/gala ve [#547](https://github.com/tunadeniz1304/216oyun/issues/547) oda/personel/ceza ölçeğinden sonra, #562 ayarından önceki ölçümdür. Aşağıdaki #500 ve daha eski bölümler önceki ölçümlerdir.

### Önce (#543 ve #547 sonrası)

| Ölçü | Borçsuz temkinli | Temkinli | Dengeli | Açgözlü | Dikkatsiz |
| --- | --- | --- | --- | --- | --- |
| 2. mekâna geçen | %83 | %99 | %97 | %97 | %1 |
| 2. mekâna geçiş, ortanca gece (%10-%90) | 31 (21-46) | 25 (20-36) | 25 (20-40) | 22 (18-29) | - |
| 3. mekâna geçen | %20 | %28 | %32 | %28 | %0 |
| 3. mekâna geçiş, ortanca gece (%10-%90) | - (47-58) | - (44-58) | - (40-58) | - (39-53) | - |
| Şehrin bir numarası olan | %0 | %11 | %19 | %25 | %0 |
| 60 geceyi bitiren | %80 | %67 | %68 | %23 | %0 |
| Baskınla biten (1./2./3. mekân) | %20 (%0/%18/%2) | %32 (%0/%27/%5) | %30 (%1/%25/%4) | %75 (%1/%66/%8) | %73 (%72/%1/%0) |
| Hacizle biten (iflas) | %0 | %1 | %2 | %2 | %27 |
| Gece başına kâr, 1. mekân | $264 | $467 | $433 | $509 | $9 |
| Gece başına kâr, 2. mekân | $774 | $944 | $1.293 | $3.242 | - |
| Gece başına kâr, 3. mekân | -$28 | $1.516 | $3.188 | $11.770 | - |
| Kumarhanede sahneli / balinalı gece | %0 / %0 | %0 / %0 | %0 / %0 | %48 / %0 | - |
| Ünlü şarkıcı, oyun başına | 0,0 | 0,0 | 0,0 | 0,3 | - |
| Gala gecesi, son 15 gece (yapan / oyun başına) | %0 / 0,0 | %0 / 0,0 | %0 / 0,0 | %15 / 0,2 | - |
| Geç hedef, son 15 gece (açılan / bitiren / oyun başına) | %20 / %0 / 0,0 | %27 / %6 / 0,1 | %32 / %15 / 0,3 | %26 / %23 / 0,7 | - |
| Son kasa, ortanca | $2.581 | $5.234 | $10.135 | $2.651 | $70 |

### Sonra (#562 ayarı sonrası)

| Ölçü | Borçsuz temkinli | Temkinli | Dengeli | Açgözlü | Dikkatsiz |
| --- | --- | --- | --- | --- | --- |
| 2. mekâna geçen | %99 | %100 | %99 | %99 | %3 |
| 2. mekâna geçiş, ortanca gece (%10-%90) | 24 (18-42) | 19 (16-24) | 20 (15-29) | 21 (18-31) | - (27-60) |
| 3. mekâna geçen | %82 | %99 | %93 | %72 | %1 |
| 3. mekâna geçiş, ortanca gece (%10-%90) | 44 (35-52) | 36 (32-43) | 38 (30-46) | 51 (38-56) | - (59-59) |
| Şehrin bir numarası olan (ortanca gece) | %24 (49) | %53 (42) | %70 (35) | %64 (49) | %0 |
| 60 geceyi bitiren | %86 | %94 | %92 | %76 | %2 |
| Baskınla biten (1./2./3. mekân) | %14 (%0/%0/%14) | %6 (%0/%0/%6) | %8 (%1/%1/%6) | %24 (%1/%19/%4) | %77 (%76/%1/%0) |
| Hacizle biten (iflas) | %0 | %0 | %0 | %0 | %21 |
| Oyun başına erken kapatılan gece | 6,7 | 12,2 | 12,5 | 0,0 | 0,0 |
| Oyun başına baskın | 1,1 | 1,5 | 2,2 | 6,0 | 1,3 |
| Gece başına kâr, 1. mekân | $397 | $627 | $603 | $750 | $54 |
| Gece başına kâr, 2. mekân | $2.069 | $2.757 | $3.034 | $6.464 | $2.223 |
| Gece başına kâr, 3. mekân | $2.426 | $5.225 | $10.242 | $25.196 | -$1.354 |
| Kumarhanede sahneli / balinalı gece | %2 / %1 | %10 / %9 | %25 / %21 | %85 / %0 | %0 / %0 |
| Ünlü şarkıcı, oyun başına | 0,0 | 0,2 | 0,6 | 1,4 | 0,0 |
| Gala gecesi, son 15 gece (yapan / oyun başına) | %4 / 0,1 | %18 / 0,3 | %40 / 0,8 | %69 / 1,7 | %0 / 0,0 |
| Geç hedef, son 15 gece (açılan / bitiren / oyun başına / toplam) | %81 / %37 / 0,6 / 0,7 | %99 / %72 / 1,8 / 2,1 | %91 / %76 / 2,5 / 3,2 | %70 / %67 / 3,1 / 3,6 | %1 / %0 / 0,0 / 0,0 |
| Salonu genişleten | %1 | %14 | %32 | %54 | %0 |
| Hedefler (7 gece 1. / 3 balina / tüm odalar) | %12 / %2 / %4 | %37 / %21 / %18 | %56 / %39 / %38 | %44 / %0 / %61 | %0 / %0 / %0 |
| Son kasa, ortanca (%10-%90) | $17.856 ($4.600-$54.795) | $33.222 ($9.925-$131.295) | $46.168 ($7.541-$277.481) | $108.488 ($3.138-$368.399) | $74 (-$60-$477) |

Borçsuz temkinli bot da 2. mekâna ortanca 24. gecede geçiyor; 60 geceyi bitirenlerin oranı %80'den %86'ya, 3. mekâna geçenlerin oranı %20'den %82'ye çıktı. Dengeli bot 2. mekâna 20, 3. mekâna 38. gecede geçiyor ve baskınla biten oyunlar %8'de kaldı. Son 15 gecede geç hedefler ve gala gecesi çalışıyor.

### Değişen sayılar (#562)

| Sayı | Dosya | Eski | Yeni | Neden |
| --- | --- | --- | --- | --- |
| Barbut fiyatı | `Venue/ItemStats.cs` | $900 | $600 | Borçsuz temkinli oyuncu 2. günde kredi çekmeden 2. masayı alabilsin. İlk gece kuralı (`FirstNight`) 1. günde iki masa alınmasını hâlâ engeller; ilk gecenin tek Hi-Lo kârı değişmez. |
| 1. mekân taban müşterisi (`BaseGuests[0]`) | `Economy/NightNumbers.cs` | 8 | 11 | Tek masalı ilk gece koltuk sınırından (6 müşteri) dolayı aynı kalır; 2+ masada borçsuz oyuncunun 2. mekâna birikimi hızlanır. |
| Mahalle zenginliği (`Wealth`, 2. ve 3. mekân) | `Economy/NightNumbers.cs` | 1,7 / 1,6 | 2,25 / 2,5 | #547 ile büyüyen personel maaşı (2x/4x), oda fiyatları/kiraları ve sabit olay cezaları sonrası 2. ve 3. mekân kârlarını hedef bandına ($3.000 ve $10.000+) geri taşır. |
| Bot değişiklikleri | `Assets/Editor/BalanceBot.cs`, `BalanceReport.cs` | - | - | `Borçsuz temkinli` (`nodebt`) stili ve `LateGoals`/gala gecesi tutma+ölçümü eklendi; taşınma sonrası yarıya inen ısı, gizli çıkış ve tek olay cezası payıyla baskın bütçesi düzeltildi; satılan/bozuk masanın krupiyesi boşa çıkarılıp yalnız paranın yettiği aday işe alındı. |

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

**Ölçülen sürüm:** `a895796` (24 Aralık 2026). İçinde main `b995988` var. Sonradan gelenler bu tabloda yoktur.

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

Durum sütunu #1131 ölçümünündür (29 Aralık 2026). Bugünkü durum en üstte, #1365 bölümünde.

| Hedef | Durum |
| --- | --- |
| Dengeli bot 2. mekâna 15-25. gecede geçer | Tutuyor: ortanca 17 (#1131) |
| Temkinli bot 2. mekâna 15-25. gecede geçer | Tutuyor: ortanca 19 (#1131) |
| Borçsuz temkinli bot 2. mekâna 15-25. gecede geçer | Tutuyor: ortanca 19 (#1131) |
| Dengeli bot 3. mekâna 35-45. gecede geçer | **İki gece erken:** ortanca 33 (#1131), #746'da da 33. İtibarı yavaşlatmak yetmedi |
| Dengeli oyunun en çok %10'u baskınla biter | Tutuyor: %1 (#1131) |
| Açgözlünün son kasası (ortanca) dengelininkinin 1-2 katı | **Tutmuyor:** 0,41 katı, $73.734 ve $178.816 (#1131); #746'da 0,94, #696'da 1,2 katı idi. Açgözlünün yalnız %25'i kumarhaneye varıyor |
| Açgözlünün %20-35'i baskınla biter | Tutuyor: %26 (#1131) |
| Dengeli botun son kasası eskisinden belirgin az | **Tutmuyor:** ortanca $178.816 (#1131); #746'da $153.013, #696'da $100.944, hedef yazılırken $82.551 idi. Kumarhaneyi yoksullaştırmak yetmedi, "Hot summer"ı da bozdu |
| Son 15 gecede geç hedefler açılıyor ve bitiyor | Tutuyor (#1131): Dengeli'de %99 açılıp %98 bitiyor (oyun başına toplam 12,5); borçsuz temkinli %99 / %93, Temkinli %99 / %99, Açgözlü %70 / %70 |
| Son 15 gecede gala gecesi yapılıyor | Tutuyor (#1131): Dengeli'nin %74'ü gala yapıyor (oyun başına 1,5); Açgözlü %69 (2,2), Temkinli %68 (1,3), borçsuz temkinli %51 (0,8) |
| Dikkatsiz bot çoğunlukla kaybeder | Tutuyor (#1131): 60 geceyi bitiren %1, %69'u baskınla, %30'u iflasla biter |
| Temkinli bot nadiren kaybeder | Tutuyor (#1131): Temkinli'nin %2'si, borçsuz temkinlinin %7'si baskınla biter, iflas %0 |
| Tek kazanan yol olmasın | **2. mekânda sınırda** (#1131): yalnız barbut karışık salondan %11 çok kazandırıyor ($5.571 ve $5.040). 1. ve 3. mekânda tek masa türü karışığı geçmiyor |

**60 geceyi elle oynama daha yapılmadı.** Yukarıdakilerin hepsi bot sonucudur.

### Parasız taşınmak

Rüşvet artık kasanın yarısı değil sabit tutar (#414), yani parası olmayan rüşvet veremez. Aynı dengeli bot, aynı sayılarla, yeni mekânın baskın parasını ayırmadan taşınınca oyunların **%19'u** baskınla bitti; ayırınca **%7'si**. Geçiş geceleri neredeyse aynı kaldı (24 ve 41'e karşı 25 ve 42).

Oyuncu bunu bilmiyor: satın alma penceresi taşındıktan sonra kasada kalanın bir baskına yetip yetmeyeceğini söylemez. Elle denemede ilk buna bakılmalı.

## Tek kazanan oyun var mı?

Yeni ölçüm yukarıda, #1131 bölümünde. Eski ölçüm: dengeli bot, 1. mekânda yalnız bir masa türü alabilseydi (100'er oyun, 40 gece):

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
| Borçsuz temkinli | Temkinli gibi oynar: kasada pay ve baskın parası bırakır, ısı 60 olunca erken kapatır, adil ve dikkatli kartları seçer, iki fedai tutar, VIP masasını balinaya göre kurar; hiç borç almaz, bankaya da tefeciye de gitmez |
| Temkinli | Kasada pay ve baskın parası bırakır, ısı 60 olunca erken kapatır, bankadan küçük borç alır ama tefeciye gitmez, adil ve dikkatli kartları seçer, iki fedai tutar, VIP masasını balinaya göre kurar |
| Dengeli | Büyük alışverişin eksiğini bankadan tamamlar, baskın parasını ayırır (taşınırken de), ısı 62 olunca erken kapatır, adil ve cömert kartları seçer, VIP masasını balinaya göre kurar |
| Açgözlü | Kasa payını yükseltir (balina bu yüzden hiç gelmez), borçla hızlı büyür, açgözlü ve gözü kara kartları seçer |
| Dikkatsiz | Kartı okumadan seçer, rastgele alır, tefeciden borçlanır, gece ikonlarının çoğunu kaçırır |

- Bot yalnız oyuncunun yapabildiklerini yapar: mekân, oda, eşya, personel, tadilat, ev avantajı, borç, tamir ve bütün kartlar. Yeni oyun, eşya, oda, mekân ve kartı oyunun tablolarından kendisi görür; kart seçimi `CareerNumbers.Choices` tablosundaki huya bakar.
- Yeni sistemler (#696): afişi o günkü tahminine göre seçer. Kasası yetiyorsa ve ısı erken kapatma sınırının 15 altındaysa limiti yükseltir, sınıra yaklaşınca sakin saat yapar. Parseli yer bulamayan masanın kazancına, basamağı etkisinin kirasına göre alır; kumarhanede boşta para varsa ikisini de alır.
- Aynı tohum hep aynı oyunu verir. Oyuncunun kaydına ve ayarlarına yazmaz.
- **Gerçekten farkı:** salonda yürüme yoktur, personel işe hemen yetişir. Devriyenin geçişi sokak kurallarıyla taklit edilir. Süs seçimi kabadır (türünden en çok iki tane). Sonuçlar elle oynanarak doğrulanmadı.

## Deniz gören lokanta (#935)

28 Aralık 2026. Dengeli bot, 3. mekânda başlayan 40 oyun, oyun başına 30 gece, aynı tohumlar (`-at 3 -nights 30`, lokantasız ölçüm `-off restaurant`).

| Ölçü | Lokantasız | Lokantayla |
| --- | --- | --- |
| Gece başına kâr, 3. mekân | $12.326 | $12.475 |
| Son kasa, ortanca | $90.424 | $90.424 |
| Sonda itibar | 94 | 94 |

Kirası çıktıktan sonra fark %1: güçlü değildir. Botların kaçının ve kaçıncı gecede aldığı ayrıca sayılmadı.

### Mutfağa bağlanınca (#1164)

29 Aralık 2026. Lokanta artık yalnız mutfakla çalışır, zengin müşteri çarpanı 1,25'ten 1,4'e çıktı ve yukarıda yiyen her zengin $40 bırakır. Aynı 1.500 gece, lokantasız ve lokantalı: 3. mekân, mutfak, dört masa, VIP odada bir rulet.

| İtibar | VIP müşteri | Masa ve içki | Yemek | Masa parası | Kira çıkınca net | $6.000 kaç gecede döner |
| --- | --- | --- | --- | --- | --- | --- |
| 40 | 4 → 5 | $3.395 → $3.499 | $208 → $625 | $200 | $371 | 16 |
| 60 | 4 → 6 | $3.395 → $3.793 | $208 → $712 | $240 | $793 | 8 |
| 80 | 5 → 6 | $3.310 → $3.793 | $213 → $712 | $240 | $872 | 7 |
| 95 | 6 → 6 | $3.846 → $3.793 | $221 → $712 | $240 | $328 | 18 |

- Hedef 25-30 geceden önceydi: dört durumda da tutuyor. Mutfağın kendi bedeli ($7.000) bu hesapta yoktur.
- İtibar 95'te VIP masası lokantasız da dolu: kazanç yalnız yemekten gelir. İkinci VIP masası koyan daha çok kazanır.
- Dengeli botun 40 oyununda (`-at 3 -nights 30`) lokanta satıştayken gece başına kâr $9.579, satışta değilken $9.820; son kasa ikisinde de $41.797. Bot lokantayı seyrek ve geç aldığı için (önce mutfak ister) bu ölçüm lokantanın değerini değil, yalnız oyunun genel dengesinin bozulmadığını gösterir.

## Kulübün kiralık masası (#938)

28 Aralık 2026. Dengeli bot, 30'ar oyun, oyun başına 24 gece: bir kez 2. mekânda, bir kez 3. mekânda başlayarak. Her üç gecede bir, aynı akşam aynı tohumla iki kez hesaplandı: masa evdeyken ve kulüpteyken (`-at 2` ve `-at 3`, `-nights 24 -leases -club no`).

| Mekân | Ölçüm | Masa kulüpteyken evin kaybettiği, gece | Kira ve kulübün barı, gece |
| --- | --- | --- | --- |
| 2 | 997 | $473 | $300 + yaklaşık $160 |
| 3, 2'den taşınarak | 549 | $1.091 | $500 + yaklaşık $210 |
| 3, orada başlayarak | 1.737 | $323 | $500 + yaklaşık $210 |

2. mekânda ortalamada başa baştır. 3. mekânda aynı masanın değeri salona çok bağlı çıktı, kira iki sonucun arasına kondu: kalabalık salonda kiralamak zarar, masası bol salonda kârdır. Bu yüzden "hep kabul et" doğru cevap değildir. Masaya göre de ayrılır: poker iki ölçümde de ($2.316 ve $1.151) kiradan fazla getirir; 2. mekânda barbut ($518) kira ve barın üstünde, hi-lo ($268) altındadır. Kart masanın son ortalamasını yazar, oyuncu buna bakıp karar verir.

## Mutfak (#1005)

28 Aralık 2026. Dengeli bot, 3. mekânda başlayan 30 oyun, oyun başına 30 gece. Her üç gecede bir aynı akşam aynı tohumla iki kez hesaplandı, 245 gece (`-at 3 -nights 30 -meals`).

| Ölçü, gece başına | Mutfaksız | Mutfakla |
| --- | --- | --- |
| Masa, içki ve yemek | $20.311 | $21.742 |
| Bunun yemeği | - | $584 (11,9 tabak) |
| Oynanan el | 1.451 | 1.495 |

Kazancın %7'si: üçte biri yemekten, üçte ikisi kalıp oynayandan. Kirası ($250) çıkınca bedeli ($7.000) yaklaşık 6 gecede döner; bir müşteri ortalama kalışına %3 el ekler.
- Botun 30 oyunu, mutfaklı ve `-off kitchen`: 3. mekânda gece başına kâr $12,377 / $12,114; sonda itibar 92 / 92, ısı 43 / 44, güven 68 / 68. Fark oyunların doğal oynaklığı içindedir.

## Gemi günü (#940)

28 Aralık 2026. Temkinli ve dengeli bot, 2. ve 3. mekânda başlayarak 8'er oyun, oyun başına 24 gece. Her üç gecede bir aynı akşam gemisiz ve 3, 4, 5 gemi turistiyle hesaplandı, her biri on tohumla (`-nights 24 -cruises`). Masadaki şans turistlerin etkisini örttüğü için kazanılan para yerine beklenen kazanç toplandı: bahislerin kasa payı, içki ve yemek.

| Bot | Mekân | Ölçülen gece | Gemisiz, gece | 3 turist | 4 turist | 5 turist |
| --- | --- | --- | --- | --- | --- | --- |
| Temkinli, 2. mekândan başladı | 2 | 33 | $5.353 | +$270 | +$330 | +$404 |
| Temkinli, 2. mekândan başladı | 3 | 31 | $6.682 | +$371 | +$481 | +$588 |
| Temkinli, 3. mekândan başladı | 3 | 41 | $7.487 | +$291 | +$373 | +$470 |
| Dengeli, 2. mekândan başladı | 2 | 28 | $7.844 | +$250 | +$354 | +$494 |
| Dengeli, 2. mekândan başladı | 3 | 36 | $6.530 | +$326 | +$423 | +$528 |
| Dengeli, 3. mekândan başladı | 3 | 46 | $11.852 | +$382 | +$411 | +$585 |

Gemi gecesi kazancı %3 ile %9 artırır, haftada bir kez. 3-5 turist kaldı.

## İkram (#1128)

Kalış +10 saniyeden +3'e indi, bedel müşteri başına $2/$4/$6'dan $4/$6/$8'e çıktı.

Tek gece hesabı: dolu ve mutlu salon, 35. saniye, mekân başına 300 gece. Kazanç yerine bahislerin kasa payı toplandı.

| Mekân | Müşteri başına getiri, eski | Eski bedel | Müşteri başına getiri, yeni | Yeni bedel |
| --- | --- | --- | --- | --- |
| 1 | $13,5 | $2 | $4,7 | $4 |
| 2 | $25,7 | $4 | $8,0 | $6 |
| 3 | $31,6 | $6 | $10,4 | $8 |

Dengeli bot, 30 oyun, 60 gece, aynı tohumlar (#1126 da içinde):

| Ölçü | Hiç ikram etmeyen | Yalnız keyif düşükken | Her gece |
| --- | --- | --- | --- |
| Gece başına kâr, 2. mekân | $4.431 | $4.695 | $3.346 |
| Gece başına kâr, 3. mekân | $22.234 | $22.226 | $22.121 |
| 3. mekâna geçen | %100 | %100 | %90 |
| Son kasa, ortanca | $311.964 | $311.964 | $289.884 |

- Her gece ikram artık kazandırmıyor, 2. mekânda biraz yavaşlatıyor.
- Keyif +12 aynı kaldı. Etkisi birkaç elde söner; gece sonu ortalamasını yarım puan kadar oynatır.

## Çalıştırmak

Unity'de **Casino > Denge Botu**: hızlı (20 oyun) ya da tam (200 oyun). Komut satırından, Unity kapalıyken:

```
Unity.exe -batchmode -nographics -quit -projectPath . -executeMethod Casino.EditorTools.BalanceReport.Batch -bot balanced -runs 20
```

- `-bot careful,nodebt,balanced,greedy,careless`, `-runs 200`, `-first 0` (ilk tohum), `-only barbut` (1. mekânda tek masa türü), `-at 3` (oyun o mekânda başlar, `-only` orada geçerli olur), `-nights 20`, `-diary` (tek oyunun gece gece defteri).
- `-car city,classic,sport,no` içinden biri: araba çekilişinde hep o seçilir (#987).
- `-club lease` ya da `no`: kulübün masa kartında hep o seçilir. `-leases`: kiralanan masanın eve kaç dolara mal olduğunu ölçer (#938).
- `-tellers 1`: 2. mekândan sonra banko alıp o kadar kasiyer tutar; yazılmazsa kasiyer yok.
- `-packs`: bot taşınmadan önce salondaki her şeyi kutular, yeni mekânda sığanı çıkarır (#985).
- `-worths`: her on gecede bir, dükkândaki her yeni eşya için aynı geceyi onunla ve onsuz hesaplar. Salondaki ve VIP odadaki ilk krupiyeli masanın yerine de sırayla her oyunu koyar (#1010).
- `-meals`: kumarhanede aynı geceyi mutfaklı ve mutfaksız hesaplar (#1005).
- `-cruises`: 2. mekândan sonra aynı geceyi gemisiz ve 3, 4, 5 gemi turistiyle hesaplar (#940).
- `-level QuietStreet` ya da `HotSummer` (zorluk), `-off parcels,steps,posters,moves,security,restaurant,kitchen,racebook,terrace,extras,games` (botun oynamayacağı yeni sistemler; `extras`: paketle gelen bütün yeni eşyalar; `games`: paketle gelen yeni oyunlar; tek hamle için `round`, `raise`, `quiet`; tek garsonla kalan eski bar kadrosu için `barstaff`), `-to _ek` (sonuç dosyasının adına ek).
- Sonuç `Builds/denge/` klasörüne yazılır, depoya girmez. Yeni sistemlerle 20 oyun bot başına 2-4 dakika, 100 oyun 8-21 dakika sürer (iki Unity yan yana çalışırken). Bir sayıyı denerken `-runs 20` yeter.
- Bot `Assets/Editor/BalanceBot.cs`, eşya yerleştirmesi `BotHall.cs`, tablo `BalanceReport.cs`.

# House Edge: eksikler raporu

23 Aralık 2026, sürüm `47b6936`. Koda, botların oynadığı oyunlara ve ekran görüntülerine bakılarak yazıldı. Elle oynayan birinin görüşü değildir.

**Kısaca:** Oyun baştan sona çalışıyor, 43 olayın hepsi geliyor. Eksikler üç yerde toplanıyor: oyun bazı şeyleri anlatmıyor, bazı seçimlerin karşılığı yok, son 10-20 gece boş kalıyor.

**Boy:** S küçük, M orta, L büyük iş.

## Önce bunlar

| Sıra | Ne | Boy | Aşağıda |
| --- | --- | --- | --- |
| 1 | Göstergelerin ne olduğunu anlat | S | Madde 1 |
| 2 | F1 menüsü, kare hızı ve ikon | S | Küçük düzeltmeler |
| 3 | Süs eşyaları büyük salonda da işe yarasın | S | Madde 3 |
| 4 | Geceyi erken kapatma düğmesi | S | Madde 5 |
| 5 | Kaybedene ikinci şans | M | Madde 9 |
| 6 | Kumarhaneye yeni hedefler ve büyük harcamalar | M | Madde 6 ve 7 |

İlk ikisi oyunun dengesine dokunmaz, sunumdan önce en güvenli olanlar onlar. 3, 4 ve 6 kazancı ya da riski değiştirir, sonrasında denge yeniden ölçülmeli.

## Oyunun anlatmadıkları

### 1. Göstergeler açıklanmıyor (S)
Heat, Satisfaction ve Customer Trust ekranda hep duruyor ama ne oldukları yazmıyor. Üzerine gelince ya da tıklayınca bir şey çıkmıyor. "?" yardımı yalnız amacı ve tuşları anlatıyor.

**Öneri:** Üzerine gelince tek cümle. Örnek: "Heat: how much the police notice you. High heat brings raids."
**Yer:** `Core/TycoonHud.cs`, `Bar` ve `HelpRows`.

### 2. Rehber ilk geceyle bitiyor (M)
2. mekânda yeni odalar, rulet, blackjack, makineler, VIP ve müdür birlikte açılıyor. Oda kartlarında kısa ipuçları var ama sırayı gösteren yok.

**Öneri:** Yeni mekânın ilk gününde iki üç adımlık kısa rehber.
**Yer:** `Venue/FirstNight.cs`, `Venue/GuideView.cs`. **Yapıldı (#438):** iki mekânda üç adım, atlanabilir. Gerçek oyuncuyla denenmedi.

## Karşılığı olmayan seçimler

### 3. Süs bir yerden sonra müşteri getirmiyor (S)
Cazibe (Appeal) müşteri sayısını en çok 2,6 katına çıkarıyor. Buna yaklaşık 13 puanda ulaşılıyor. Yeni zemin, boya ve dört masa zaten 15 puan ediyor. Sonra alınan avize, tablo ve halının cazibesi müşteri sayısını değiştirmiyor, ama panel hâlâ "More guests come to your door" diyor.

**Öneri:** Tavan mekâna göre büyüsün ya da fazlası müşterinin keyfine eklensin. En azından panelde "Full" yazsın.
**Yer:** `Economy/NightNumbers.cs`, `AppealStep` ve `AppealMost`.

### 4. Farklı masa koymanın ödülü yok (M)
Müşteri boş masalardan birini rastgele seçiyor, yalnız kasa payına bakıyor. Kimsenin sevdiği oyun yok. Bu yüzden bot kumarhaneyi yan yana aynı rulet masalarıyla doldurabiliyor.

**Öneri:** Her müşteri tipinin sevdiği iki oyun olsun, bulunca daha mutlu oynasın.
**Yer:** `Economy/NightSim.cs`, `Choose`. **Yapıldı (#641):** her tipin sevdiği iki oyun var, onu 1,5 kat sık seçiyor ve orada daha keyifli oynuyor. Masa panelinde yazıyor.

### 5. Isıyı düşürmek oyuncunun elinde değil (S)
Isı olaysız gecede 3 düşüyor, bir de Komiser Haydar gelirse ödeyerek düşüyor. Kumarhanede her gece 6, her $1.000 kâr için de 1 artıyor. Gizlilik bunu en çok yarıya indiriyor. İlk mekândaki ışık kapatma dışında, ısı yükselince o gece basılacak bir düğme yok.

**Öneri:** Gece boyunca duran "Close early" düğmesi: daha az para, daha az risk. Kodu hazır, şu an yalnız baskın söylentisi kartında kullanılıyor.
**Yer:** `Core/Game.cs`, `CloseEarly`. **Yapıldı (#432):** düğme var, gizlilik tavanı mekânla büyüyor (%50, %60, %70).

## Oyunun sonu

### 6. Son hedeften sonra yapılacak bir şey kalmıyor (M)
Dengeli bot şehrin bir numarası olduğunda ortanca 49. gecede. Panelde "Every goal is done." yazıyor ve geriye 11 gece kalıyor. 60'tan sonraki sınırsız devamda da yeni hedef yok.

**Öneri:** Kumarhaneye üç dört hedef: üç balina ağırla, birinciliği 7 gece koru, bütün odaları aç.
**Yer:** `Economy/Goals.cs`.

### 7. Para birikiyor, harcanacak yer yok (M)
Kumarhanede gecede yaklaşık $10.600 kâr kalıyor. En pahalı masa $3.000, en pahalı oda $6.000. Dengeli botun oyun sonundaki ortanca kasası $128.584.

**Öneri:** Bir iki büyük alım: salonu genişletme, ünlü şarkıcı gecesi, rakibi satın alma.

### 8. Kumarhanenin kendi masa oyunu yok (L, önce karar)
3. mekânda yeni gelen tek oyun video poker. Sahne, sanatçılar ve balina güzel ama masalar 2. mekândakilerle aynı.

**Öneri:** Poker masası. Şekli eski 7 Gece modunda var, kuralı yazılmalı. DECISIONS oyun sayısını 9 diye yazdığı için ekip karar vermeli.

## Kaybetmek ve tekrar

### 9. Tek baskın bütün oyunu bitirebiliyor (M)
Atlatılamayan baskından sonra yalnız "Main menu" var, yeniden başlayan 1. geceye dönüyor. Dengeli botun oyunlarının %10'u, açgözlününkilerin %42'si baskınla bitti.

**Öneri:** Son ekrana "Try again": bulunduğu mekâna taşındığı sabahtan devam. Bir oyunda bir kez.
**Yer:** `Core/Saves.cs`, `Core/CareerPage.cs`.

### 10. Aynı küçük işler çok sık geliyor (S)
Dengeli bot oyun başına ortalama 173 olay görüyor. Bunların %44'ü üç ikon: kapıda kuyruk (29), yerde çöp (25), şüpheli hileci (23). 43 olayın ise ortalama 30'u çıkıyor. Makineleri hep tamir edene arıza olayları (2.1, 2.2) hiç gelmiyor.

**Öneri:** Bu üçü kumarhanede seyrekleşsin ya da personel çoğunu kendisi halletsin. Bakımlı makinede de küçük bir arıza şansı olsun.

### 11. Yeni oyuncuya sert olabilir (ölçülmeli)
Dikkatsiz bot 200 oyunun hepsini kaybetti, ortanca 13. gecede. Temkinli botun %40'ı 2. mekânı hiç göremedi. Gerçek oyuncuda böyle mi, ancak elle oynayınca belli olur.

## Teslimden önce küçük düzeltmeler

| Ne | Neden | Boy |
| --- | --- | --- |
| F1 deneme menüsü teslim sürümünde açık | Tek tuşla para verip gece atlatıyor. Sunumda işe yarar, o yüzden silmek yerine Ctrl+Shift+F1 yapılabilir | S |
| Kare hızının sınırı yok | Bilgisayar gereksiz yere tam güç çalışabilir, dizüstünde fan sesi olur | S |
| Oyunun ikonu yok | `.exe` Unity'nin ikonuyla duruyor | S |
| Hepsini tamir et düğmesi yok | Teknisyen yoksa eşyalar tek tek tıklanıyor | S |

Açık duran üç küçük kayıt: [#402](https://github.com/tunadeniz1304/216oyun/issues/402) (böyle bırakıldı), [#403](https://github.com/tunadeniz1304/216oyun/issues/403) ve [#404](https://github.com/tunadeniz1304/216oyun/issues/404) (karar bekliyor).

## Eksik sayılmayanlar

Müzik, müşteri konuşma balonları, dekor temaları, personel morali, karakter yaratma ve mekânın hile yapması [KARARLAR.md](KARARLAR.md) içinde rafta. Eski mekâna dönülememesi de karar: orayı müdür işletiyor. Rafta olanlardan biri geri gelecekse ilk sırayı müzik alır, sunumda en çok onun yokluğu duyulur.

## Bilmediklerimiz

- Üç kişi 60 geceyi elle oynamadı. Sıkıcı ya da zor gelen yeri botlar söyleyemez.
- Oyun, Unity kurulu olmayan bir bilgisayarda açılmadı.
- Kalabalık kumarhanede aynı anda çok sayıda para yazısı ve simge çıkıyor. Göz yoruyor mu, oynarken bakılmalı.

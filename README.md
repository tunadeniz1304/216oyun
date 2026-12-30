<p align="center">
  <img src="docs/gorseller/kapak.jpg" alt="Dolu bir gecede kumarhane: rulet ve blackjack masaları, slot makineleri, bar ve sahnede bir şarkıcı. Üstte saat, kasa, itibar ve polis göstergeleri">
</p>

# House Edge

1980'ler, bir liman şehri. Bir kahvehanenin arka odasında 3.000 dolarla başlayıp şehrin en büyük kumarhanesini kuruyorsunuz.

House Edge, Unity ile yapılmış izometrik bir işletme oyunu. Tek kişilik, tarayıcıda oynanır: **[house-edge-webgl.vercel.app](https://house-edge-webgl.vercel.app)**. Oyunun dili İngilizce.

## In English

House Edge is a single-player casino management game set in a harbor city in the 1980s. Start with $3,000 in the back room of a coffee house, set the rules of the tables, hire staff, survive police raids and build the biggest casino in the city.

- **Play in the browser:** [house-edge-webgl.vercel.app](https://house-edge-webgl.vercel.app), in Chrome on a computer.
- **Windows build, if you make one:** open its folder and run `HouseEdge.exe`. Unity is not needed. Keep the whole folder together. If Windows shows a warning, choose "More info", then "Run anyway".
- **Start:** choose New game. The first night is guided. Buy a table, give it to your apprentice dealer and press OPEN DOORS.
- **Controls:** left click selects and places, Space pauses, 1 / 2 / 3 change the speed, WASD or right-drag moves the camera, the wheel zooms, Esc opens the menu. The **?** button in the game lists all keys.
- **Open the project:** Unity 6000.7.0f1, scene `Assets/Scenes/Casino.unity`, press Play.
- **More:** [ReadMe.txt](ReadMe.txt), [design summary](docs/DESIGN_SUMMARY.md), [credits and use of AI](CREDITS.md).

## Kısaca

- **3 mekân:** liman kahvesinin arka odası, çarşıdaki gece kulübü, sahildeki otelin altındaki kumarhane.
- **60 gece.** Sonunda bir veda gecesi (`Last call`) var, isteyen aynı salonla sınırsız devam ediyor.
- **25 oyun:** barbuttan ve tombaladan bakaraya, plinko duvarından mekanik at yarışına.
- **15 oda:** bar, VIP oda, sahne, kasa dairesi, mutfak, deniz gören lokanta, teras ve diğerleri.
- **52 olay.** Çete haraç ister, komiser zarf bekler, balina gelir, araba çekilişi yapılır. Çoğunda karar sizin.

## Bir gün nasıl geçer

- **Gündüz** masa ve makine alır, oda açar, tadilat yapar, personel tutarsınız.
- **Gece** kapılar açılır. Kavga, arıza, sarhoş, hileci: çıkan ikona tıklarsınız, en yakındaki çalışan gider. Üst sınırı yükseltebilir, içki ısmarlayabilir ya da erken kapatabilirsiniz.
- **Gece bitince** Kara Necmi'nin defteri ne kazandığınızı ve neden kaybettiğinizi söyler.

Oyunlar size çalışır, ama masanın kuralını siz seçersiniz. Çok açgözlü olursanız müşteri kaçar. Çok göze batarsanız polis gelir. Atlatamadığınız bir baskın oyunu bitirir.

## Görüntüler

![Arka oda, gece kulübü ve kumarhane yan yana, üçü de gece ve dolu](docs/gorseller/uc-mekan.jpg)

*Arka oda, gece kulübü, kumarhane. Her mekân yeni odalar ve oyunlar açar.*

![Gündüz gece kulübü: üç masa birlikte seçili, altta fiyatlarıyla masa vitrini](docs/gorseller/dukkan.jpg)

*Gündüz salonu kurarsınız. Birkaç eşya birlikte seçilip taşınır, kopyalanır ya da kutuya kaldırılır.*

| ![Personel ekranı: krupiye kartları, her birinde portre, maaş, beceri ve sadakat](docs/gorseller/personel.jpg) | ![İşe alma ekranı: on bir meslek ve üç krupiye adayı](docs/gorseller/ise-alim.jpg) |
| :---: | :---: |
| *Ekibiniz. Becerikli krupiye daha çok kazandırır, sadakati düşük olan çalabilir.* | *İşe alma. 11 meslek var, bazıları önce bir oda ister.* |

![Şehir haritası: liman, çarşı ve sahil; bizim mekânlar ve üç rakip](docs/gorseller/harita.jpg)

*Şehir haritası. Sıradaki mekân için hedef, itibar ve para birlikte gerekir. Üç rakip aynı müşterilerin peşinde.*

![Kumarhanenin sahnesi: şarkıcı, piyano, onları dinleyen müşteriler ve bar](docs/gorseller/sahne.jpg)

*Kumarhanenin sahnesi. Şarkıcı ve piyanist salona müşteri çeker.*

![Polis baskını: gece kulübü kırmızı ışıkta, Kara Necmi iyi viskiyi sakladığını söylüyor](docs/gorseller/baskin.jpg)

*Baskın. Rüşvet, gizli çıkış ya da avukat: biri tutmalı.*

| ![Olay kartı: mahallenin çetesi harç istiyor, üç seçenek var](docs/gorseller/olay-karti.jpg) | ![Sabah gazetesi: "Casino opens under the seaside hotel"](docs/gorseller/gazete.jpg) |
| :---: | :---: |
| *Olay kartı. Oyun durur, karar sizindir.* | *Büyük geceler ertesi sabah gazeteye çıkar.* |

![Salonda yan yana duran eşyalar: sigara makinesi, para makineleri, fotoğraf kabini, atari, langırt, hava hokeyi, tilt ve şampanya kulesi](docs/gorseller/modeller.jpg)

*Dönemin eşyaları. Modeller Blender'da kodla çizildi.*

![Ana menü: solda Continue, New game, Saves, Settings; sağda dolu bir salon](docs/gorseller/ana-menu.jpg)

*Ana menü.*

## Nasıl açılır

**Oynamak için** (Unity gerekmez): derlenmiş oyunun klasörünü açın, `HouseEdge.exe` dosyasını çalıştırın. Klasörün tamamı gerekir, yalnız `.exe` yetmez. Windows "bilgisayarınızı korudu" derse "Ek bilgi", sonra "Yine de çalıştır".

**Projeyi açmak için:**

1. Unity Hub'dan **Unity 6000.7.0f1** kurun.
2. Depoyu indirin, klasörü Unity Hub'a ekleyip açın.
3. `Assets/Scenes/Casino.unity` sahnesini açıp Play'e basın.

**Derlemek için** Unity'de:

| Menü | Sonuç |
| --- | --- |
| **Casino > Windows Derlemesi** | `Builds/HouseEdge-Windows/`, oyunun tamamı |
| **Casino > Windows Demo Derlemesi** | `Builds/HouseEdge-Demo/`, yalnız arka oda |

## Kayıt

Üç kayıt yuvası var, ana menüdeki **Saves** ile açılır. Oyun her sabah, geceden hemen önce, gece bitince, menüye dönünce ve oyundan çıkınca kendini kaydeder. Gece kapatırsanız o akşamdan sürer.

## Tuşlar

Oyunun içinde aynı liste **?** düğmesindedir.

| Tuş | Ne yapar |
| --- | --- |
| Sol tık | Eşya koyar, seçer. Gece ikonlara, insanlara ve makinelere bakar |
| Boşluk | Durdurur, sürdürür |
| 1 / 2 / 3 | Oyunun hızı. Kart açıkken seçenekler |
| Esc | Menü ve ayarlar |
| H | Isı haritası: kazanç, sıkılan müşteri, kameranın görmediği yer |
| P | Fotoğraf modu |
| L | Gece ışıkları kapatır, yalnız ilk mekânda |

Kamera:

| Tuş | Ne yapar |
| --- | --- |
| WASD, ok tuşları, sağ ya da orta tuşla sürükleme | Kaydırır |
| Fare tekerleği | Yakınlaştırır, uzaklaştırır |
| Z / X | Çevirir |
| F | Salonun tamamını gösterir |
| V | Duvarları indirir, kaldırır |

Eşya yerleştirirken:

| Tuş | Ne yapar |
| --- | --- |
| Boş zeminde sürükleme | Birkaç eşyayı birlikte seçer |
| Q / E | Çevirir. Shift ile ince ince |
| Shift + tık | Aynı eşyadan art arda koyar |
| Ctrl + D | Seçili eşyanın aynısını koyar |
| Delete | Seçili eşyayı satar |
| Ctrl + Z / Ctrl + Y | Geri alır, yineler |
| G | Izgaraya oturtmayı açar, kapatır |

Seçili eşyanın yanındaki kutu düğmesi onu satmadan kaldırır. Kutudakiler üst şeridin sağındaki karton kutuda durur, taşınırken sizinle gelir.

**Ctrl + Shift + F1** deneme panelini açar: mekân ve gece atlar, istenen olayı çağırır, parayı değiştirir. Geliştirme içindir. Unity editöründe yalnız F1 yeter.

## Geliştirme

Koda başlamadan önce [AGENTS.md](AGENTS.md) dosyasını okuyun. Yeni bir sistemin nasıl eklendiği [docs/TEMEL.md](docs/TEMEL.md) içinde.

| Belge | İçinde ne var |
| --- | --- |
| [docs/DESIGN_SUMMARY.md](docs/DESIGN_SUMMARY.md) | Tasarım özeti, İngilizce |
| [docs/KARARLAR.md](docs/KARARLAR.md) | Ekibin kararları. Başka belgeyle çelişirse bu geçerli |
| [docs/OLAYLAR.md](docs/OLAYLAR.md) | 52 olay ve seçenekleri |
| [docs/DENGE.md](docs/DENGE.md) | Oyunu kendi oynayan botların ölçümleri |
| [docs/MASTER.md](docs/MASTER.md) | Tasarım dokümanı |
| [CREDITS.md](CREDITS.md) | Ses, yazı tipi ve görsellerin kaynağı, yapay zekâ kullanımı |

İşlerin sırası [yol haritasında](https://github.com/tunadeniz1304/216oyun/issues/1153), şu anki durumu [haritada](https://house-edge-yol.vercel.app). Buradaki görüntüler Unity'de **Casino > README Görselleri**, **README Ekran Görselleri** ve **README Menü Görselleri** ile yeniden çekilir.

## Ekip

| Kişi | Neler yaptı |
| --- | --- |
| **Ahmet Karakoyun** | Oyunun çekirdeği ve kaydı, gece hesabı ve raporu, ısı ve baskın, balinalar, bakara, craps ve elektronik rulet, lokanta ve bahis salonu, liman çevresi, personel ekranı, F1 paneli, denge ölçümleri |
| **Berke Kuş** | İnsanlar ve personel, olay sistemi ve metinleri, borç, rakipler, kumarhane, bingo, tombala, high card, jeton itici ve at yarışı, mutfak, cadde ve otopark, eşya modellerinin üretim hattı |
| **Tuna Deniz** | İlk gece, şehir haritası, eşyalar, odalar, tadilat, arızalar, hedefler, gece kulübü, sic bo, üç kart pokeri ve 7 altı üstü, kulüp makineleri, lobi süsleri, masa ve makine sesleri, denge botu |
| **Berke Önç** | Borç ve kredi notu, eski mekânlar, kapanış ve veda gecesi, hava ve mevsimler, güvenlik odası ve teras, slot, video poker ve şans çarkının modelleri, büyük kazanç anları, hileci yakalama, araba çekilişi, gemi günü |
| **Barış Taylan Ayduğan** | İngilizce arayüz ve ayarlar, sesler, gazete ve ara sahneler, sahne odası, yeni tema, ana menü ve üst şerit, plinko, Berke ile keno ve dev slot, servis eşyaları ve küçük makinelerin modelleri |

## Teşekkür

Oyunu deneyip notlarını paylaşan **Emir, Ecren, Yaren ve Can**'a teşekkür ederiz. 42 maddelik notları ve 8 fotoğrafları 12 işe dönüştü, hepsi bitti.

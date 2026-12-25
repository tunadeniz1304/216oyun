<p align="center">
  <img src="docs/gorseller/kapak.jpg" alt="Dolu bir gecede kumarhane: rulet ve blackjack masaları, slot makineleri, bar ve sahnede bir şarkıcı">
</p>

# House Edge

Bir kahvehanenin arka odasında, 3.000 dolarla başlayıp şehrin en büyük kumarhanesini kurduğunuz bir işletme oyunu.

Windows için, Unity ile yapıldı. Oyunun dili İngilizce.

## Oyunda ne yaparsınız

Oyun 60 gece sürer, sonra isterseniz sınırsız devam eder.

- **Gündüz** masa ve makine alır, oda açar, tadilat yapar, personel tutarsınız.
- **Gece** kapılar açılır. Kavga, arıza, sarhoş, hileci: çıkan ikona tıklarsınız, en yakındaki çalışan gider.
- **Gece bitince** Kara Necmi'nin defteri ne kazandığınızı ve neden kaybettiğinizi söyler.

Oyunlar size çalışır, ama masanın kuralını siz seçersiniz. Çok açgözlü olursanız müşteri kaçar, çok göze batarsanız polis gelir. Atlatamadığınız bir baskın oyunu bitirir.

## Görüntüler

![Aynı işin üç hâli yan yana: arka oda, gece kulübü ve kumarhane](docs/gorseller/uc-mekan.jpg)

*Arka oda, gece kulübü, kumarhane. Her mekân yeni odalar ve oyunlar açar.*

![Şehir haritası: üç mahalle, bizim mekânlar ve üç rakip](docs/gorseller/harita.jpg)

*Şehir haritası. Sıradaki mekân için hedef, itibar ve para birlikte gerekir. Üç rakip aynı müşterilerin peşinde.*

![Kumarhanenin sahnesi: şarkıcı, piyanist, onları dinleyen müşteriler ve bar](docs/gorseller/sahne.jpg)

*Kumarhanenin sahnesi. Şarkıcı ve piyanist salona müşteri çeker.*

![Polis baskını: kırmızı ışıkta Komiser Haydar ve polisler gece kulübünde](docs/gorseller/baskin.jpg)

*Baskın. Rüşvet, gizli çıkış ya da avukat: biri tutmalı.*

| ![Olay kartı: mahallenin çetesi harç istiyor](docs/gorseller/olay-karti.jpg) | ![Sabah gazetesi: "Casino opens under the seaside hotel"](docs/gorseller/gazete.jpg) |
| :---: | :---: |
| *Olay kartı. Oyun durur, karar sizindir.* | *Büyük geceler ertesi sabah gazeteye çıkar.* |

## Nasıl açılır

**Oynamak için** (Unity gerekmez): derlenmiş oyunun klasörünü açın, `HouseEdge.exe` dosyasını çalıştırın. Klasörün tamamı gerekir, yalnız `.exe` yetmez. Windows "bilgisayarınızı korudu" derse "Ek bilgi", sonra "Yine de çalıştır".

**Projeyi açmak için:**

1. Unity Hub'dan **Unity 6000.7.0f1** kurun.
2. Depoyu indirin, klasörü Unity Hub'a ekleyip açın.
3. `Assets/Scenes/Casino.unity` sahnesini açıp Play'e basın.

**Windows derlemesi almak için:** Unity'de **Casino > Windows Derlemesi**. Sonuç `Builds/HouseEdge-Windows/` klasörüne yazılır.

Oyun her sabah, geceden hemen önce, gece bitince ve çıkışta kendini kaydeder. Gece kapatırsanız o akşamdan sürer.

## Tuşlar

| Tuş | Ne yapar |
| --- | --- |
| Sol tık | Eşya koyar, seçer; gece ikonlara, insanlara ve makinelere bakar |
| Sağ ya da orta tuşla sürükleme, WASD, ok tuşları | Kamerayı kaydırır |
| Fare tekerleği | Yakınlaştırır, uzaklaştırır |
| Z / X | Kamerayı çevirir |
| F | Salonun tamamını gösterir |
| V | Duvarları indirir, kaldırır |
| Boşluk | Durdurur, sürdürür |
| 1 / 2 / 3 | Oyunun hızı; kart açıkken seçenekler |
| Esc | Menü ve ayarlar |
| L | Işıkları kapatır (yalnız ilk mekânda, gece) |

Eşya yerleştirirken:

| Tuş | Ne yapar |
| --- | --- |
| Q / E | Çevirir (Shift ile ince ince) |
| Shift + tık | Aynı eşyadan art arda koyar |
| Delete | Seçili eşyayı satar |
| Ctrl + D | Seçili eşyanın aynısını koyar |
| Ctrl + Z / Ctrl + Y | Geri alır, yineler |
| G | Izgaraya oturtmayı açar, kapatır |

Ctrl + Shift + F1 deneme menüsünü açar: geceyi atlar, istenen olayı çağırır, parayı değiştirir. Geliştirme içindir. Unity editöründe yalnız F1 de yeter.

## Geliştirme

Koda başlamadan önce [AGENTS.md](AGENTS.md) dosyasını okuyun. Yeni bir sistemin nasıl eklendiği [docs/TEMEL.md](docs/TEMEL.md) içinde.

| Belge | İçinde ne var |
| --- | --- |
| [docs/KARARLAR.md](docs/KARARLAR.md) | Ekibin kararları. Başka belgeyle çelişirse bu geçerli |
| [docs/OLAYLAR.md](docs/OLAYLAR.md) | 47 olay ve seçenekleri |
| [docs/DENGE.md](docs/DENGE.md) | Oyunu kendi oynayan botların ölçümleri |
| [docs/MASTER.md](docs/MASTER.md) | Tasarım dokümanı |
| [CREDITS.md](CREDITS.md) | Ses, yazı tipi ve görsellerin kaynağı |

İşlerin sırası [yol haritasında](https://github.com/tunadeniz1304/216oyun/issues/306), şu anki durumu [haritada](https://house-edge-yol.vercel.app). README'deki görüntüler **Casino > README Görselleri** ile yeniden çekilir.

## Ekip

| Kişi | Neler yaptı |
| --- | --- |
| **Ahmet Karakoyun** | Oyunun çekirdeği ve kaydı, gece hesabı, gece raporu, ısı ve baskın, özel müşteri olayları, balina, kariyer özeti, son denge ayarı |
| **Berke Kuş** | İnsanlar ve personel, olay sistemi ve olayların metinleri, müşteri tipleri, borç, rakipler, eski mekânlar, kumarhane |
| **Tuna Deniz** | İlk gece, şehir haritası, eşyalar, odalar, tadilat, arızalar, hedefler, makineler, gece kulübü ve odaları, denge botu |
| **Barış Taylan Ayduğan** | İngilizce arayüz ve ayarlar, sesler, gazete ve ara sahneler, sahne odası, kumarhanenin açılışı |

# Son deneme

[#344](https://github.com/tunadeniz1304/216oyun/issues/344). Bu aşamada yeni fikir eklenmez, not alınır.

**Sürüm:** `47b6936`, 23 Aralık 2026.

## Durum

| Ne | Durum |
| --- | --- |
| 43 olayın hepsi oyunda geliyor | Tamam, liste aşağıda |
| #390 listesinde "sürüyor" yazanlar | Tamam: son denge ayarı (#391) main'de |
| README | Tamam |
| Windows derlemesi | Tamam: 0 hata, 123 MB. `.exe` içinde üç mekânda da birer gece oynandı, kayıttan devam çalıştı |
| Unity kurulu olmayan bilgisayar | **Denenmedi** |
| Üç kişi 60 geceyi baştan sona oynar | **Yapılmadı** |
| Açık hatalar | #402, #403, #404: düzeltilecek mi, bilerek mi bırakılacak? |

## Bu denemede bulunanlar

| Ne | Durum |
| --- | --- |
| Barbut ucuzlayınca iki masa ilk gün birden alınabiliyordu | Düzeltildi (#406): ikinci masa ilk geceden sonra alınıyor |
| F1 menüsü açıkken oyun kapanırsa menü her karede hata yazıyor (`DevMenu.cs:33`) | Düzeltildi (#670): oyun değişince menü kapanır |
| İlk Gece galerisi oyun penceresi 1280×720 değilse sahte sorun veriyor | Düzeltildi (#670): galeri ekranı resimle aynı boya getirir |

## Elle deneme

Derlenmiş oyunla, F1 kullanmadan oynayın. Satırınızı doldurun.

| Kim | Bitirdiği gece | 2. / 3. mekâna geçtiği gece | Son para | Takıldığı ya da garip bulduğu yer |
| --- | --- | --- | --- | --- |
| | | | | |
| | | | | |
| | | | | |

Botların ortancası 2. mekân için 24, 3. mekân için 40. gece. Çok uzağında kaldıysanız yazın.

Oynarken bakın:
- İlk geceyi yardımsız açabildiniz mi?
- Neden para kaybettiğinizi gece raporundan anladınız mı?
- Kamera, ses, tam ekran ve Esc menüsü düzgün mü?
- Oyunu gündüz ve gece kapatıp açın: kaldığınız yerden sürmeli.
- 60. geceden sonra kariyer özeti çıkmalı, oyun sürebilmeli.

## 43 olay

Dört bot 40'ar oyunu baştan sona, olay çağırmadan oynadı. Son sütun, olayın 160 oyunun kaçında kendiliğinden geldiği. Sayım `8bc2521` ile; #406 botların oyununu değiştirmiyor.

| No | Olay | Tür | Oyun |
| --- | --- | --- | --- |
| 1.1 | Sarhoş müşteri | Anlık | 91 |
| 1.2 | Kavga başlıyor | Anlık | 136 |
| 1.3 | Masada kavga | Kart | 56 |
| 1.4 | Kapıda kuyruk | Anlık | 83 |
| 1.5 | Kirlilik | Anlık | 138 |
| 2.1 | Makine arızası | Anlık | 32 (tamir etmeyen botla) |
| 2.2 | Rulet çarkı kaydı | Anlık | 23 (tamir etmeyen botla) |
| 2.5 | Tesisat patlaması | Anlık | 78 |
| 2.6 | Komşular gürültüden şikâyetçi | Kart | 154 |
| 2.8 | Bina sahibi kirayı artırıyor | Kart | 65 |
| 3.1 | Personel zam istiyor | Kart | 153 |
| 3.2 | Krupiye kasadan çekiyor | Kart | 117 |
| 3.3 | Krupiye bir müşteriyle ortak | Kart | 38 |
| 3.4 | Fedai müşteriyi fazla hırpaladı | Kart | 41 |
| 3.5 | Teknisyen avans istiyor | Kart | 25 |
| 4.1 | Hileci şüphesi | Anlık | 54 |
| 4.3 | Soygun girişimi | Anlık | 103 |
| 5.1 | Rüşvetçi komiser | Kart | 160 |
| 5.2 | Sivil polis fark edildi | Anlık | 19 |
| 5.3 | Baskın söylentisi | Kart | 47 |
| 5.4 | Baskın! | Kart | 115 |
| 5.5 | Vergi müfettişi | Kart | 70 |
| 6.1 | Hasan Amca yine geldi | Kart | 160 |
| 6.2 | VIP geldi | Anlık | 71 |
| 6.3 | Jackpot | Anlık | 25 |
| 6.4 | Jackpot büyük, kasa yetmiyor | Kart | 10 |
| 6.5 | Ünlü biri geldi | Kart | 76 |
| 6.6 | Müşteri borçla oynamak istiyor | Kart | 50 |
| 6.7 | Turist kafilesi | Kart | 48 |
| 7.1 | Harç isteyen çete | Kart | 159 |
| 7.2 | Tefecinin adamları kapıda | Kart | 30 |
| 7.3 | Kara para aklama teklifi | Kart | 69 |
| 8.1 | Rakip fiyat indirdi | Kart | 74 |
| 8.2 | Rakip “orası hileli” diyor | Kart | 67 |
| 8.3 | Rakip en iyi krupiyeni istiyor | Kart | 74 |
| 8.4 | Haftanın iddiası | Kart | 158 |
| 8.5 | Rakip müşterini çekiyor | Kart | 154 |
| 8.6 | Rakibi polis bastı | Kart | 155 |
| 9.1 | Derbi gecesi | Kart | 160 |
| 9.2 | Gazeteci soru soruyor | Kart | 73 |
| 9.3 | Kara Necmi'nin dersi | Kart | 153 |
| 9.4 | Bayram ve yılbaşı gecesi | Kart | 109 |
| 9.6 | Yeni otel turist getiriyor | Kart | 38 |

2.1 ve 2.2 yalnız eskiyen makineyi tamir etmeyene geliyor. Botlar vaktinde tamir ettiği için ayrıca tamir etmeyen botlarla bakıldı.

Bot ekranı görmez: ikonun, yazının ve kişinin doğru göründüğüne elle oynarken bakın.

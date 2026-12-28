# Tuna'nın cevapları

Her incelemeden önce okunur. Yeni cevap geldikçe tek satır eklenir.

## İnşa ve özelleştirme, 23 Aralık 2026 (sürüm e8e2640)
17 bulgunun 17'si doğru bulundu. Not düştükleri:

- DOĞRU, masa boyu: boy ayarı kalksın. Kalacak sabit boy **en küçük değil, orta** olsun. "Width ve scale komple kalksın, her şey sabit boyut olsun."
- DOĞRU, küçük süs: boy ayarı süste de kalksın. Aynı süsün ikincisi daha az etki versin.
- DOĞRU, koltuk ayarı: oyuncu seçmesin, sabit bir değer olsun.

Çıkan zevk: ölçü ve sayı ince ayarı istemiyor, hazır ve doğru boyda eşya istiyor. Mekânı kişileştirmeyi (zemin, oda, yerleşim) derinleştirmek istiyor.
Dikkat: hepsine "doğru" denmesi eşiğin doğru olduğunu tek başına göstermez, "yanlış" örneği henüz yok.

## Görsel zevk ve canlılık, 23 Aralık 2026
Tuna'nın kötü bulduğu ve denetimin yakalaması gereken yerler:

- Çay ocağı, çay bardakları ve arkasındaki raflar: detayı az.
- Barlar: şişeler tek tip, detay düşük.
- Tuvalet: bölmesiz yan yana klozet ve lavabo, gerçekçi değil.
- İnsan modelleri kötü. (Blender'da denenen yeni gövdeyi de beğenmemişti, o deneme yeniden önerilmez; neyin kötü durduğu parça parça yazılır.)
- Rulette top ayrı dönüp düşmüyor, müşteri bahis yaparken fiş koymuyor, blackjack ve pokerde kart dağıtılmıyor.
- Genel yön: modeller gerçekçiliğe gitsin ama oyunun dokusu ve renkleri aynı kalsın.

## İkinci tur, 24 Aralık 2026 (sürüm b995988)
9 bulgunun 8'i doğru bulundu, birine not düşüldü. "Rakibe baskın kartı ilk mekânda da geliyor" bulgusu sayfada yoktu, cevaplanmadı.

- DOĞRU: yardim-wasd-yok, rakip-treat-show-bos, kira-basarisiz-secim-sessiz-zam, rakibin-kasasi-hic-okunmuyor, son-geceler-bos, kartlar-hic-gelmiyor, bot-tipleri, slot-sirada-tek-tip.
- NOT, Wall wood bedava görünüyor: kare kare boyarken ve geliştirme yaparken ne kadar para gittiği ekranda görünsün.

Sonradan (24 Aralık): 26 yeni bulgu ve daha önce cevaplanmayan "rakibe baskın" ile "Wall wood" da DOĞRU. Toplam 36/36, işler #492 altında.

## Üçüncü tur, 24 Aralık 2026 (sürüm e5b3dd1)
91 bulgunun tamamı kabul edildi (90 işaretli DOĞRU + "hepsini kabul ediyorum"). Toplam 91/91, 26 paralel/sıralı iş #536 altında (#537–#562, [103]–[128]). Henüz "yanlış" örneği yok.

## Dördüncü tur, 25 Aralık 2026 (sürüm 6f09b2e)
71 bulgunun tamamı kullanıcı talimatıyla onaylanmış sayıldı (HTML üretilmeden doğrudan işlere bölündü). Toplam 71/71, 23 iş (21 paralel + 2 sıralı) #589 altında (#590–#612, [129]–[151]). Henüz "yanlış" örneği yok.

## Beşinci tur, 25 Aralık 2026 (sürüm 87090cb)
56 bulgunun tamamı kullanıcı talimatıyla onaylanmış sayıldı (ikinci kontrol ve HTML olmadan doğrudan işlere bölündü). Toplam 56/56, 16 iş (13 paralel + 3 sıralı) #636 altında (#637–#652, [152]–[167]). Henüz "yanlış" örneği yok.


## Altıncı tur + PDF tasarım + Dış HTML, 25 Aralık 2026 (sürüm ce951ba)
129 maddenin 117'si DOĞRU, 12'si YANLIŞ bulundu. İşler Yol haritası 7 altında ([168]–[195], 28 iş).

Reddedilenler (YANLIŞ — sonraki incelemelerde tekrar önerme):
- YANLIŞ, kumarhane-bos-duzen-angaryasi: Yeni mekâna geçince zaten parası yok, hazır kumarhane düzeni gerekmiyor.
- YANLIŞ, odayi-kopyala-sablon: Oda şablonu kopyalama istenmiyor.
- YANLIŞ, personel-kiyafeti: İleride ayrıca halledilecek, şimdilik önerme.
- YANLIŞ, oyun-kolu-destegi: Şimdilik gerek yok.
- YANLIŞ, uc-kisi-bastan-sona-test: Şimdilik gerek yok (backlog).
- YANLIŞ, musteri-defteri-album: Müşteri tipi listesi sonra çoğaltılacak, şimdilik gerek yok.
- YANLIŞ, ad-arastirmasi / ai-bildirimi-pegi-18 / magaza-sayfasi-fragman: Yayın/mağaza maddeleri bu turda istenmiyor.
- YANLIŞ, insan-olcegi-mobilyaya-gore-kisa / personel-eski-basit-model: İnsan modelleri ekipçe ayrıca yenilenecek, şimdilik atla.
- YANLIŞ, kumarhane-slot-duvari-kesintisiz-sira: Sorun sayılmadı.

Özel kullanıcı tercihleri (DOĞRU notları):
- NOT, sadakat-son-kalp-uyarisi: Para çalma şans faktörüyle ve loyalty ile ters orantılı çalışsın.
- NOT, olay-karti-yeni-duzen: Olay kartında zaman sayacı olsun (sonsuz bekleme olmasın).
- NOT, defter-gazete-bitter-fontu: Defter ve gazeteye 80'ler havası verilsin.
- NOT, sahne-piyano-ve-mikrofon-duz-kutu & liman-dis-cevre-durgun: Blender ile daha gerçekçi yapılsın ama oyunun ana görsel temasından sapıp sırıtmamalı.
- NOT, kasiyer-hic-musteri-gormuyor: Kasa bankosuna bedava eleman yerine personel atama (assign) mantığı gelsin.
- NOT, on-esya-uc-seviye & muzik-ekip-karari: İkisi de kullanıcı tarafından onaylandı (Karar 22 ve Karar 38 güncellenecek).

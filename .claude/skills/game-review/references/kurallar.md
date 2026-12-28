# Kurallar

HCI kurallarının oyuna çevrilmiş hali. **İşlem** sütunu kurala ne yapıldığını söyler: *aynen* alındı, oyuna
*çevrildi*, ya da yalnız arayüz için geçerli olacak biçimde *sınırlandı*. Örnekler başka oyunlardandır; bu oyunun
bulgusu diye kopyalanmaz.

## O. Oyuna özel kurallar

HCI'da karşılığı olmayan ya da yetersiz kalan sorular. **Döküm satırlarının hepsi bunlardan geçer.**

| Kod | Soru | Nasıl denenir | Örnek |
|---|---|---|---|
| O1 | **Bu kontrol oyuncuda olmalı mı?** Oyuncunun rolüne ve oyunun vaadine ait mi, yoksa geliştirici ayarı mı? | "Bu işi yapan gerçek bir kişi bunu karar olarak verir mi?" Hayır ise ve oyun bunu bilerek abartmıyorsa şüphelidir | Otobüs şirketi oyununda direksiyonun yarıçapını seçtirmek |
| O2 | **Seçimin sonucu var mı?** | Değeri okuyan kodu bul. İki uçta da oyna. Yalnız görünüşse sorun değildir, ama görünüş için de fark göze çarpmalı | Hepsi aynı hasarı veren on kılıç |
| O3 | **Kontrol doğru ölçekte mi?** | Oyuncu bunu tek parça, grup, oda, bütün mekân ölçeklerinin hangisinde düşünür? Oyundaki ölçekle karşılaştır | Çiftlikte bütün tarlalara tek ürün seçtirmek; ya da her fidanı ayrı sulatmak |
| O4 | **Tek doğru cevap var mı?** | Bir seçenek her durumda en iyiyse geri kalanı seçim değildir | En ucuz birimin aynı zamanda en güçlü olması |
| O5 | **Bedeli var mı?** | Para, zaman, yer, risk. Bedelsiz ve kazançlı ayar hep sonuna çekilir. Fiyatın sonuçla orantısını da dene | Ücretsiz büyütülen depo |
| O6 | **Sistem kötüye kullanılabiliyor mu?** | Uç değerleri birlikte dene; al sat, geri al, tekrar koy | Ucuza alıp boyayıp pahalıya satmak |
| O7 | **Türün alışkanlığına uyuyor mu?** | En az üç benzer oyunda aynı iş nasıl yapılıyor? Farklıysa bilerek mi? | İnşa oyununda sağ tıkla döndürememek |
| O8 | **Emeği değer mi?** | Tıklama sayısını say, oyun boyunca kaç kez yapılacağıyla çarp, karşılığıyla kıyasla | Her gece elle yakılan otuz lamba |
| O9 | **Oyunun gerçekliğine uyuyor mu?** | Uç değerdeki halini fotoğrafla. İnandırıcılığı bozuyor mu, yanındaki şeylerle uyumlu mu? | Kapıdan büyük köpek |
| O10 | **Kendini ifade etme payı var mı?** | Kurma oyununda iki oyuncunun mekânı birbirinden ne kadar farklı olabilir? Farklılık nereden geliyor? | Her oyuncunun şehrinin aynı görünmesi |
| O11 | **Risk adil mi?** | Kötü sonuçtan önce oyuncu riski görüyor, karşı hamle yapabiliyor mu? | Habersiz gelen oyun sonu |
| O12 | **Büyüdükçe tutuyor mu?** | Aynı işi oyunun başında ve sonunda yap. Emek mekânla birlikte katlanıyor mu? | Beş kişide hoş, elli kişide angarya olan maaş ekranı |

## H. Nielsen'in on kuralı

| Kod | Kural | İşlem | Oyunda sorulacak |
|---|---|---|---|
| H1 | Durum görünür | çevrildi | Para, müşteri, risk değişince **neden** değiştiği o anda ya da gün sonunda anlaşılıyor mu? |
| H2 | Gerçek dünyaya uyum | çevrildi | Adlar, simgeler ve sayılar temanın diliyle mi konuşuyor? Birimler oyuncuya bir şey diyor mu? |
| H3 | Kontrol ve özgürlük | sınırlandı | Arayüz hatası geri alınır (yanlış yere koymak). Oyun kararı geri alınmak zorunda değil, ama kesinleştiği belli olmalı |
| H4 | Tutarlılık | aynen | Benzer şeyler benzer ayarlanıyor mu? Aynı tuş her ekranda aynı işi mi yapıyor? Aynı kavramın tek adı mı var? |
| H5 | Hatayı önle | sınırlandı | Kazayla satma, silme, para harcama önlenir. Kötü strateji önlenmez, sonucu öğretir |
| H6 | Hatırlatma, göster | aynen | Oyuncu fiyatı, etkiyi, şartı başka ekrandan akılda tutmak zorunda mı? |
| H7 | Esneklik ve hız | çevrildi | Bir işi yirminci kez yaparken kısayolu, kopyası, topluca uygulaması var mı? |
| H8 | Sadelik | çevrildi | Ekrandaki her ayar bu anda gerekli mi? Az kullanılan ayar sık kullanılanla aynı ağırlıkta mı? |
| H9 | Hatayı anlat | aynen | "Olmaz" derken ne olduğu, nedeni ve ne yapılacağı yazıyor mu? |
| H10 | Yardım | çevrildi | Yeni kavram ilk gerektiği anda mı öğretiliyor? Sonradan nereye bakılır? |

## D. Dix ilkeleri

Öğrenilebilirlik: **D1** tahmin edilebilirlik (aynı işlem aynı sonuç) · **D2** etkisi görünme (değişikliğin izi) ·
**D3** tanıdıklık (tür bilgisi işe yarıyor mu, O7) · **D4** genelleme (birinde öğrenilen diğerinde geçiyor mu) · **D5** tutarlılık (H4).

Esneklik: **D6** başlatan kim (oyun oyuncunun sözünü kesiyor mu) · **D7** iki işi birden yürütme ·
**D8** işi devretme (tekrar eden iş personele ya da otomatiğe bırakılabiliyor mu) · **D9** aynı işe birden çok yol ·
**D10** özelleştirme (oyunda iki ayrı şeydir: arayüzü ayarlamak ve mekânı kişileştirmek; ikincisi O3 ve O10 ile tartılır).

Sağlamlık: **D11** gözlenebilirlik (H1) · **D12** kurtarma (H3) · **D13** hız: tıklama 0,1 saniyede, işlem 1 saniyede
karşılık verir · **D14** göreve uygunluk (kontrol oyuncunun o anki amacına yarıyor mu, O1).

## B. Zihin yükü

| Kod | Kural | Oyunda sorulacak |
|---|---|---|
| B1 | Aynı anda dikkat isteyen şey sayısı (Miller 7±2) | Ekranda aynı anda yanıp sönen, uyaran, cevap bekleyen kaç şey var? Ham düğme sayısı değil, yarışanlar sayılır |
| B2 | Seçenek sayısı (Hick–Hyman) | Bir anda karşılaştırılan seçenek çoksa gruplanmış mı, sırayla mı açılıyor? Stratejik çeşitlilik sorun değildir, dağınık sunumu sorundur |
| B3 | Hedefin boyu ve uzaklığı (Fitts) | Sık basılan düğme büyük ve yakın mı? Seçilen eşyanın ayarı ekranın öbür ucunda mı? |
| B4 | Gruplama (Gestalt) | Birlikte kullanılan ayarlar yan yana mı? Aynı görünen iki şey aynı işi mi yapıyor? |
| B5 | Ne yapılabileceği belli (affordance) | Tıklanabilen tıklanabilir görünüyor mu? Dünyadaki eşya ile süs ayırt ediliyor mu? |
| B6 | Önceden haber (feedforward) | Basmadan önce fiyat, etki, risk görünüyor mu? Kapalı düğme nedenini söylüyor mu? |
| B7 | Sonradan karşılık (feedback) | Her eylemin sesi, hareketi ya da sayısı var mı? |

Sayı uydurma: Hick ve Fitts için süre hesaplanmaz, yalnız ilişki kullanılır.

## R. Renk ve görünürlük

| Kod | Kural | Eşik |
|---|---|---|
| R1 | Yazı kontrastı | 4,5:1; büyük yazı (24 px ya da 19 px kalın) 3:1 |
| R2 | Düğme kenarı, simge, seçili işareti | 3:1 |
| R3 | Anlam yalnız renkle verilmez | Kırmızı/yeşil yanında simge ya da yazı. Gri tonda da ayırt edilmeli |
| R4 | Vurgu tektir | Ekranda en parlak şey, o an yapılması gereken şeydir |
| R5 | Yazı boyu | 1080p'de en az 18 px, 720p'de okunur. Ekranda ölçülür |
| R6 | Tıklama hedefi | Fareyle en az 24×24 px, sık kullanılan 44 px |
| R7 | Dünyada seçilirlik | Önemli eşya ve kişi arka plandan ayrılıyor mu, duvarın arkasında kalıyor mu? |

Kontrast fotoğraftan ölçülür (iki rengi oku, hesapla), gözle söylenmez.

## Y. Yazılar

**Y1** düğme ne yapacağını söyler ("Open the doors"; "OK" değil) · **Y2** engel mesajı ne oldu, neden, ne yapmalı der ·
**Y3** aynı şeyin tek adı vardır · **Y4** kısa ve taranır · **Y5** suçlamaz · **Y6** boş liste neden boş olduğunu söyler ·
**Y7** para, saat, sayı her yerde aynı biçimde. Oyun metinleri İngilizcedir; öneri de İngilizce yazılır.

## A. Aldatıcı tasarım

Tema gereği oyundaki kumarhane müşterisini kandırabilir; **oyun oyuncuyu kandıramaz.** Bak: **A1** gizli maliyet
(bedel basınca ortaya çıkıyor) · **A2** olumsuz seçeneğin saklanması · **A3** yanlış ya da eksik oran gösterme ·
**A4** sahte aciliyet · **A5** reddedilen isteğin ısrarla sorulması.

## Alınmayanlar
Form, parola, çerez, ödeme, telefon düzeni, sağdan sola yazı, ekran okuyucu ve web yapısı kuralları bilgisayarda
oynanan oyunda karşılık bulmaz. Oyun başka platforma çıkarsa kaynak dosyadan geri alınır. Rapor sayfası web
olduğu için ona hepsi uygulanır (`sayfa-kontrolu.md`).

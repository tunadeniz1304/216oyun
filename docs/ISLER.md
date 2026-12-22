# House Edge: iş listesi

22 Aralık 2026. **Güncel iş listesi GitHub'da: [yol haritası #306](https://github.com/tunadeniz1304/216oyun/issues/306).** Orada 38 iş var; kim yapıyor, neyi bekliyor ve kim denetliyor yazıyor. Aşağıdaki 18 satır ilk taslak, numaraları GitHub'dakilerle aynı değil. Kararlar [KARARLAR.md](KARARLAR.md), olaylar [OLAYLAR.md](OLAYLAR.md) dosyasında.

Her satır ayrı bir iş: kendi branch'i ve PR'ı olur, ekip denetleyip onaylayınca birleşir. Sıra önemli, alttaki iş üsttekine dayanıyor. "Bitti" demek için son sütundakini oyunda kendiniz görmelisiniz.

| No | İş | İçinde ne var | Nasıl denetlersiniz |
| --- | --- | --- | --- |
| 1 | İskelet | Tek mod, İngilizce metin, 5 gösterge, gece döngüsü, kayıt | Yeni oyun açın, bir gece oynayın, kapatıp açın: kaldığınız yerden sürmeli |
| 2 | Harita ve ilk mekân | $3.000 ile başlama, harita, ilk mekânı alma, ara sahne, bedava çırak, yönlendirmeli ilk gece | Oyunu hiç bilmeyen biri yardımsız ilk geceyi açabilmeli |
| 3 | Personel | 10 rol, 3 aday, yetenek, maaş, sadakat | Üç aday gelmeli, pahalı olan daha az hata yapmalı |
| 4 | Olay altyapısı | İkon, kart, süre, kavganın büyümesi, sabit ve rastgele geceler, **deneme menüsü** | Deneme menüsünden istediğiniz olayı çağırabilmelisiniz |
| 5 | Salon krizleri | Olaylar 1.1, 1.2, 1.3, 1.4, 1.5 | OLAYLAR.md, 1. grup |
| 6 | Odalar ve tadilat | 1. mekânın odaları, tadilatlar, cazibe, konfor, kapasite, güvenlik, gizlilik | Tuvalet yapınca müşteri memnuniyeti artmalı |
| 7 | Dayanıklılık, arızalar ve bina | Yıpranma, tamir, olaylar 2.1, 2.2, 2.5, 2.6, 2.8 | OLAYLAR.md, 2. grup |
| 8 | Personel olayları | Olaylar 3.1, 3.2, 3.3, 3.4, 3.5 | OLAYLAR.md, 3. grup |
| 9 | Isı, polis ve soygun | Isı kuralları, devriye, şansa bağlı baskın, olaylar 5.1, 5.2, 5.3, 5.4, 5.5, 4.3 | OLAYLAR.md, 4. ve 5. grup |
| 10 | Borç ve yeraltı | Banka, tefeci, eşya satışı, haciz, olaylar 7.1, 7.2, 7.3 | OLAYLAR.md, 7. grup. Ayrıca 3 taksiti kaçırınca eşyalara el konmalı |
| 11 | Hedefler ve rakipler | 7 hedef, unvanlar, ortak müşteri pazarı, haftalık sıralama, olaylar 8.1, 8.2, 8.3, 8.4, 8.5, 8.6 | OLAYLAR.md, 8. grup. Siz müşteri kazanınca rakibin sayısı düşmeli |
| 12 | 1. mekânın kalan olayları | Olaylar 6.1, 9.1, 9.3, 9.4 | Hasan Amca 2. gece, derbi 5. gece gelmeli |
| | **1. mekân tamam** | Baştan sona oynanan sürüm | Ekip birlikte 20 gece oynar |
| 13 | Gece kulübü | 2. mekân ve odaları, slot, çarkıfelek, rulet, blackjack, Roket, mayın, müdürle çalışan eski mekân | Üç şart dolmadan alınamamalı, eski mekân her sabah gelir yazmalı |
| 14 | Hileci müşteri | Hileci, kamera, kasa odası, kapı görevlisi, olay 4.1 | OLAYLAR.md, 4. grup |
| 15 | Özel müşteriler | VIP oda, olaylar 6.2, 6.3, 6.4, 6.5, 6.6, 6.7 | OLAYLAR.md, 6. grup |
| | **2. mekân tamam** | | Ekip birlikte oynar |
| 16 | Kumarhane | 3. mekân, video poker, sahne, sanatçı, balina, olay 9.6 | Sanatçı çıkınca salon dolmalı, balina gelmeli |
| 17 | Anlatım | Gazete, telefon, büyük an sahneleri, olay 9.2 | Mekân açılınca ertesi sabah gazetede çıkmalı |
| 18 | Bitiş ve denge | Kariyer özeti, sınırsız devam, sesler, fiyat ve şans ayarı | 60 gece sonunda özet çıkmalı, oyun sürebilmeli |

Bazı olaylar 2. ya da 3. mekânda başlıyor. Onlar işi yapılırken yazılır, deneme menüsünden denetlenir, oyunda ise mekânı gelince görünür.

**Demo için:** liste sırayla gider, böylece demo günü hangi satırda olursak olalım elde çalışan bir oyun olur. En az hedefimiz "1. mekân tamam" satırı.

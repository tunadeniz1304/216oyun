# House Edge — Tam Oyuna Giden Geliştirme Listesi

Tarih: 18 Aralık 2026 · Kaynak: r18 build kareleri, build oynanışı, smoke videoları ve kod incelemesi (orkestratör).
Emek: **S** = birkaç saat/1 ajan paketi · **M** = 1–3 gün / 2–4 paket · **L** = 1 hafta+ / sanat veya tasarım gerektirir.

## Teşhis: neden ne oyun ne kumarhane gibi hissettiriyor

1. **Gece pasif.** Mekân gecesi oyuncunun izlediği ~30 saniyelik otomatik bir simülasyon; gece boyunca yapılacak anlamlı bir şey yok. Oyunun kalbi "seyir".
2. **Kumarhane ekranda değil, panellerin arkasında.** PLAN paneli ekranın ~1/3'ünü sürekli kaplıyor; mini oyunlar sahneden kopuk tam ekran paneller. Fantezi (kalabalık, ışık, masa) arka planda küçük kalıyor.
3. **Hareket ve ses yok.** Kalabalık heykel gibi, personel kıpırdamıyor, masalarda oyun görünmüyor; ses katmanı fiilen yok.
4. **Ödül anları yok.** Büyük kazanç, jackpot, baskın, rakip hamlesi gibi "an"lar tablo/toast olarak geçiyor; sahnede patlamıyor.
5. **Görsel dil karışık.** Yumuşak ışıklı AI illüstrasyon arka planlar + düz UI + küçültülmüş bulanık ikonlar → "fotoğrafın üstüne etiket" hissi.

## A. Çekirdek döngü ve oyuncu etkisi (oyun hissi) — en kritik

| # | Geliştirme | Emek |
|---|---|---|
| A1 | **Canlı gece:** gece gerçek zamanlı ve hızlandırılabilir (1x/2x/4x) aksın; oyuncu gece sırasında karar versin: masa limitini canlı değiştir, VIP'e ikram ver, şüpheli müşteriyi güvenliğe gönder, arızalı slotu tamir ettir, krupiye değiştir | L |
| A2 | **Müşteri tipleri ve ihtiyaçları:** turist, gedikli, balina (high roller), hileci, sivil polis, rakip casusu — görünüşü ve davranışı farklı, üstünde ihtiyaç ikonu (içki, masa, tuvalet) | L |
| A3 | **Gece içi mini olaylar:** kavga çıkıyor, biri büyük kazanıyor, polis kapıda, elektrik gidiyor → sahnede görünür, tıklanıp çözülür (şimdiki instant event'ler sahneye taşınsın) | M |
| A4 | **Yerleşimin anlamı:** müşteri akışı yollara/kapıya göre değişsin; bar yakını masa daha dolu, tuvaletsiz oda memnuniyeti düşürür — düzen kararları sahnede görülsün | M |
| A5 | **Gerilim ve risk:** Heat yükseldikçe sokakta polis arabası, kapıda memur, baskın sekansı; borç/tefeci; rakip sabotajı — kaybetme ihtimali hissedilsin | M |
| A6 | **Kısa–orta–uzun hedefler:** gece hedefi (ör. "bu gece $500 net"), hafta hedefi (sıralama), kariyer hedefi (Tier 3 saray); hedef tamamlanınca tören | S–M |
| A7 | **Oyuncu karakteri sahnede:** patron (yarattığın karakter) mekânda dolaşsın, tıklanınca etkileşim menüsü; şu an karakter oluşturma sonrası neredeyse görünmüyor | M |
| A8 | **Zorluk eğrisi ve denge:** ilk 3 gece öğretici tempo, sonra açılan sistemler; ekonomi simülasyonu ile kilitlenme durumları taranmalı (çöp ücreti örneği) | M |
| A9 | **Son ve kariyer özeti:** CareerSummary sahnesini anlamlı bir finale bağla (saray açılışı, rakip yenilgisi, polis baskını sonu gibi birden fazla son) | M |

## B. Kumarhane atmosferi

| # | Geliştirme | Emek |
|---|---|---|
| B1 | **Ses katmanı:** kalabalık uğultusu döngüsü, tier'a göre müzik (T1 kirli caz → T3 swing big band), fiş/kart/zar/slot sesleri, kasa "ka-ching", kazanç tezahüratı, jackpot sireni (FP-6 başladı) | M |
| B2 | **Canlı kalabalık:** gezinme, masaya oturma, kazanınca sevinme, kaybedince başını tutma, bara gidip içki alma, kapıdan giriş-çıkış akışı (FP-1/1b başladı) | M |
| B3 | **Masalarda oyun görünsün:** krupiye kart dağıtıyor, rulet dönüyor, slot makarası ışıkla dönüyor, fişler kayıyor, masa üstünde "+$X" (FP-2/FP-4) | M |
| B4 | **Jackpot / büyük kazanç anı:** ışıklar yanıp söner, slotun üstünde konfeti, kalabalık o makineye toplanır, kamera hafif yaklaşır | M |
| B5 | **Işık ve neon:** tabelalar nabız atar, masa üstü sıcak ışık havuzları, sigara dumanı, T3'te avize parıltısı (FP-5 başladı) | S–M |
| B6 | **VIP ve balinalar:** takım elbiseli, korumalı, girince herkes bakar; VIP salonu kapısında ip ve fedai | M |
| B7 | **Tier kimliği:** T1 arka oda (loş, kirli, gizli) → T2 kulüp (neon, kalabalık) → T3 saray (altın, avize, smokin) — müzik, ışık, kalabalık kıyafeti ve personel üniforması tier'la değişsin | M |
| B8 | **Para akışını göster:** gelir anında masalardan kasaya uçan jetonlar, HUD sayacının yuvarlanması, gece sonu kasanın dolması animasyonu | S |
| B9 | **Ortam sesi uzamsal:** kameraya yakın masa daha yüksek duyulsun | S |

## C. Oyun hissi (juice) ve sunum

| # | Geliştirme | Emek |
|---|---|---|
| C1 | **Sahne önde, panel geride:** PLAN paneli katlanabilir/yan sekme olsun; gece boyunca tüm paneller kapanıp kumarhane tam ekran görünsün | M |
| C2 | **Kamera:** mekânda yakınlaştırma/kaydırma, olay olunca kameranın oraya kayması, gece açılışında kapıdan içeri süzülen giriş çekimi | M |
| C3 | **Mini oyunlar sahnenin içinde:** masaya tıklayınca kamera masaya yaklaşsın, panel masanın üstünde açılsın; arkada kalabalık ve ses devam etsin | M |
| C4 | **Gerilim anları:** slot makarası yavaşlayarak durur, rulet topu seker, blackjack'te krupiye kartı yavaş açılır, "neredeyse" (near-miss) anları | S–M |
| C5 | **Geri bildirim kalıpları:** buton basınca ezilip zıplama, panel açılış/kapanış tween'i, büyük kazançta ekran sarsıntısı + flaş, kayıpta kısa kararma (PrimeTween kuruldu) | S |
| C6 | **Sahne geçişleri:** sokak → harita → mekân arası kısa geçiş animasyonu ve ses | S |
| C7 | **Hile mekaniği gerilimi:** hile anında zaman yavaşlar, nabız sesi, yakalanma riski göstergesi | S |

## D. Görsel tutarlılık ve arayüz

| # | Geliştirme | Emek |
|---|---|---|
| D1 | **Tek görsel kural:** arka plan, karakter ve UI aynı çizgi kalınlığı / gölge / ışık diliyle; AI arka planların gömülü yumuşak ışığı azaltılsın ya da UI ona yaklaştırılsın | L |
| D2 | **İkonlar gösterildikleri boyutta keskin** (UI-1 başladı) | S |
| D3 | **Tutarlı UI kiti** (Kenney UI Pack ile HUD denemesi, sonra tüm paneller) | M |
| D4 | **Gerçek yürüme animasyonu:** Unity 2D Animation ile parçalı chibi iskeleti; tek rig tüm müşteri varyantlarında | L |
| D5 | **Tipografi hiyerarşisi:** başlık/değer/etiket boyutları sabit, para değerleri her yerde aynı stil | S |
| D6 | **Okunurluk:** panel yoğunluğunu azalt, sayıları ikon + renkle özetle, ayrıntı tooltip'te | M |

## E. Mini oyunlar

| # | Geliştirme | Emek |
|---|---|---|
| E1 | Her mini oyuna kendi ses seti ve kazanma anı | S |
| E2 | Seri/kombo çarpanları, kazanç serisinde ses ve ışık yükselmesi | S |
| E3 | Mekân mini oyunlarında kendi masanda oynarken müşterilerin seni izlemesi | M |
| E4 | Yeni oyun: poker masası (müşteriler arası, ev komisyon alır) | L |
| E5 | Sokak oyunlarında polis/rakip baskısı (oyun yarıda kesilebilir) | M |

## F. Dünya ve anlatı

| # | Geliştirme | Emek |
|---|---|---|
| F1 | Kara Necmi, Komiser Haydar, rakip patronlar sahnede görünen karakterler olsun; mekâna gelip konuşsunlar | M |
| F2 | Gazete oyuncunun gerçek kararlarına göre manşet atsın (baskın, büyük kazanç, kavga) | M |
| F3 | Şehir haritası canlı: araçlar, yanıp sönen tabelalar, rakip mekânlarda ışık/kalabalık | M |
| F4 | Telefon ve ara sahnelerde seslendirme (ElevenLabs ile, kredi onayıyla) | M |
| F5 | Gece–gündüz: sokak sahnesi akşamdan gece yarısına kararır | S |

## G. Teknik, test, yayın

| # | Geliştirme | Emek |
|---|---|---|
| G1 | Gerçek girdi testleri: tıklanabilirlik denetimi + kapatma/Esc matrisi + sıkı smoke (başladı; PT263-01/02/03 düzeltmeleri bekliyor) | M |
| G2 | Smoke'u build'de koşturma + oyun içi video (yapıldı); renk düzeltmesi (yapıldı, entegre bekliyor) | S |
| G3 | Ekonomi simülasyonu ile "kilitlenme" taraması (nakit, borç, gece açılamama) | M |
| G4 | Performans: kalabalık + parçacık + ses ile 60 FPS hedefi | S |
| G5 | Kayıt sağlamlığı, ayarların kalıcılığı, pencere boyutu/çözünürlük (PT263-04) | S |
| G6 | Türkçe yerelleştirme (oyun içi metin şu an İngilizce) | M |
| G7 | Ses ayarları: Müzik / Efekt / Ortam ayrı kaydırıcılar | S |

## Önerilen sıra

1. **Şimdi (dikey dilim, Tier 1 gece):** B1 ses, B2 kalabalık, B3 masa hayatı, B5 ışık, C1 sahne önde, C5 juice, B8 para akışı, D2 ikonlar. → önce/sonra videosu.
2. **Sonra (çekirdek döngü):** A1 canlı gece + A3 sahne olayları + A2 müşteri tipleri. Oyunun "oyun" olması buradan gelir.
3. **Derinlik:** A4, A5, A6, B4, B6, B7, C2, C3, C4.
4. **Dünya ve son:** F1–F5, A9, E4.
5. **Yayın:** G3–G7, D1 görsel birleştirme, D4 gerçek animasyon.

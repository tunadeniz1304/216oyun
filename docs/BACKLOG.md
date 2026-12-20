# House Edge — Backlog

Bu dosya, dalga kapsamına (bkz. `MASTER.md` "Kapsam ve takvim" ve `docs/DECISIONS.md`) girmeyen, ertelenen veya onay/zaman bekleyen işleri toplar. Buradaki maddeler taahhüt değildir; öncelik, zaman kaldıkça ve ilgili kararlar onaylandıkça netleşir.

---

## Müzik ve ses hissiyatı — öneriler

Kapsam notu: Temel ses efektleri (kart, zar, slot, jackpot) D-19 ile Dalga 1'dedir. Bu bölüm yalnızca **müziği ve dinamik ses hissiyatını** kapsar; müzik bilerek backlog'dadır.

### Mekân basamağına göre müzik kimliği

Müzik kimliği, mekânın basamağına (ve şehir haritasına) göre değişir; oyuncu taşındığında veya mekân değiştiğinde parça seti çapraz geçişle (crossfade) yenilenir.

| Yer | Kimlik | Önerilen içerik |
| --- | --- | --- |
| Şehir haritası / liman (açılış; sokak perdesi D-29 ile kalktı) | Soğuk ve minimal | Yağmur sesi, liman düdüğü, uzak trafik ambiyansı üzerine minimal synth |
| 1. basamak — kahvehane arka oda | Dumanlı ve sıcak | Caz/lounge döngüleri; akustik bağlama dokunuşlu enstrümantal parçalar |
| 2. basamak — neon kulüp | Enerjik, dönem hissi | 1980'ler synthwave / italo-disco tarzı parçalar |
| 3. basamak — otel bodrumu | Lüks ve gösterişli | Big band / swing ve lüks caz parçaları |

### Isı'ya göre dinamik katman

Müzik tek bir düz döngü değildir; Isı (polis dikkati) yükseldikçe gerilim katmanları devreye girer:

- Isı düşükken yalnızca basamak kimliğinin ana parçası çalar.
- Isı arttıkça ana parçanın üstüne **gerilim perküsyonu ve bas katmanı** eklenir.
- **Isı 80 ve üzerine çıkınca siren stinger'ı** çalar (tek seferlik uyarı vurgusu).
- **Baskın anında müzik kesilir ve tek ton** kalır; baskın çözüldükten sonra uygun katman geri döner.

Uygulama önerisi: Her basamak seti desen (stem) katmanlarıyla tutulur; `AudioManager`, Isı eşiğine göre katman kazançlarını günceller. Baskın kesintisi bilinçli ve ani olmalıdır; onun dışında parçalar arası ani kesme yapılmamalıdır.

### Olay / an stinger'ları

Kısa, tek vuruşluk sesler büyük anları işaretler; çalarken ana müziği kısa süreliğine kısar:

| An | Stinger önerisi |
| --- | --- |
| Jackpot | Kazanç vurgusu (jeton/arp benzeri kısa motif) |
| Hileli masa yakalandı | Sert başarısızlık vuruşu |
| Haciz | Kapanış hissi veren tek vuruş |
| Açılış gecesi | Yeni mekân açılışına uygun kısa fanfar/motif |

### Menü teması

Ana menü için basamak kimliklerinden bağımsız, sakin ve döngülenebilir tek bir tema önerilir (minimal synth ve lounge dokunuşu). Menüden oyuna geçerken tema, mekânın basamak kimliğine çapraz geçişle bağlanır.

### Kaynak seçenekleri (lisans notlarıyla)

Her parçanın lisansı indirme sayfasından aynen kaydedilir ve `CREDITS.md`'ye işlenir. Genel politika `docs/ASSET_SOURCES.md`'deki gibidir: CC0, CC-BY ve OFL kabul edilir; CC-BY-SA / CC-BY-NC / CC-BY-ND ve "editorial use only" içerikler varsayılan olarak kullanılmaz.

| Kaynak | Lisans notu | Kullanım |
| --- | --- | --- |
| Incompetech (Kevin MacLeod) | Parça sayfasındaki CC-BY sürümü (tipik 4.0/3.0) geçerlidir, **atıf zorunludur** ("Parça adı, Kevin MacLeod (incompetech.com)") | Caz, lounge, swing ve big band arşivi basamak kimliklerine birebir uygundur; atıf `CREDITS.md`'ye ve oyun içi credits ekranına yazılır |
| FreePD | CC0 olarak sunulan parçalar; atıf gerekmez | Atıfsız katalog alternatifi; her parçada sayfadaki lisans ayrıca doğrulanır |
| OpenGameArt | Lisans asset bazlıdır (çoğu CC0/CC-BY); site adı tek başına yeterli değildir | Yedek kaynak; parça başına lisans kaydı şarttır |
| Pixabay Music | Pixabay Content License: atıfsız kullanım ve ticari kullanım serbesttir, tek başına yeniden satış yasaktır; marka/kişi hakları ayrıca saklıdır | Incompetech'e atıfsız alternatif olarak caz/lounge araması |
| Kendi üretim / yapay zekâ müziği | Üretim aracının lisans/koşulları geçerlidir | Proje final raporunda belirtilir, `CREDITS.md`'ye üretim aracı ve tarih işlenir |

`CREDITS.md` kayıt biçimi her parça için: parça adı — sanatçı — kaynak URL — lisans (sayfadaki aynen) — indirme tarihi — değiştirildi mi (varsa açıklama). Döngülenebilirlik (sorunsuz loop) seçim ölçütüdür; parçalar Unity'ye uygun ses formatına çevrilerek eklenir.

### Kabul ölçütleri (öneri)

- Basamaklar arası geçişte çift çalma veya ani kopma olmaz; parçalar sorunsuz döngülenir.
- Isı katmanları yalnızca eşiklerde belirginleşir; 80+ siren stinger'ı tekrarlanarak oyuncuyu boğmaz.
- Baskında müzik bilinçli olarak kesilip tek tona iner.
- Kullanılan her parçanın `CREDITS.md` kaydı eksiksizdir.

---

## Diğer backlog

| Madde | Durum | Not |
| --- | --- | --- |
| Çizgi roman sayfaları | Zaman kalırsa (D-20) | Siyah bantlı ara sahneler, gazete manşetleri ve telefon ekranlarından sonra gelir; yalnızca büyük anlar için ve ek sanat zamanı kaldığında üretilir |
| Çoklu kayıt slotu | Dalga 3 (D-10) | Dalga 1'de her gece sonunda tek slot otomatik kayıt yeterlidir. Slot listesi, kayıt formatı tek slot varsayımıyla kilitlenmeden tasarlanır ki Dalga 3'te çoklu slota genişletmek `GameState` veri yapısını yeniden yazmayı gerektirmesin |
| Sokak perdesi ve oyuncunun kumar oynaması | **Kaldırıldı (D-29)** | Street sahnesi, 4 sokak oyunu, hile mini oyunları, yakalanma/dayak sahnesi, oyuncunun masaya oturması, Hi-Lo mikro döngüsü, balina düellosu ve 6 özel yüksek bahisli oyun, hile becerisi, kilometre taşı (eski) #1–#2, Ayarlar'daki Cheat/Reflex Assist. Backlog'a geri alınmaz; yeniden açılması yeni bir karar gerektirir |
| Özel oyun ödüllerinin yeniden dağıtımı | Fikir (D-29 sonrası) | Kaldırılan özel yüksek bahisli oyunların para dışı ödülleri (nadir eşya, "Saray" dekor seti, yatırımcı kredisi, mahalle tavla turnuvası itibarı) karar olaylarına veya kilometre taşlarına taşınabilir; olay sayıları D-06 ile birlikte değerlendirilir |
| D-29 takip dokümanları | Açık | `ARCHITECTURE.md` (Street sahnesi, WP9, `StreetState`, `CheatSkill`, oyuncu mini oyun barındırma), `BALANCE.md` (`startingCash` $3.000 önerisi, Bölüm 3 ve 16.3 sokak alanları, Bölüm 13 tempo yeniden koşusu), `ART_REQUESTS.md` (sokak/dayak/hile görselleri) D-29'a göre güncellenecek |
| D-15 rakip modeli onayı | **Onay bekliyor** | Önerilen ortak müşteri pazarı modeli (D-15) proje sahibi onayına sunulmuştur. Onay gelene kadar basit "sabit oran + rastgele" model de kullanılmaz, nihai rakip büyüme kuralı uygulanmaz; onay sonrası katsayılar `docs/BALANCE.md`'ye işlenir ve `RivalManager` buna göre yazılır |
| Ek basit/ucuz oyunlar | Fikir (D-30 C; proje sahibi onayladı, not alındı) | 1. basamak yalnız 2 oyunla (Hi-Lo + barbut) başlar; daha sonra başka basit/ucuz oyunlar da eklenebilir. Her ek oyun kendi ev avantajı/RTP tablosu, `MinTier` değeri ve görseliyle `BALANCE.md`'ye girer (D-09 Monte Carlo kuralı). Taahhüt değildir; core modüller (M13–M15 dahil) bittikten sonra değerlendirilir |
| `perk_daredevil` yerine yeni perk | Açık soru (D-30 Perk) | Kaldırılan "Gözü kara"nın yerine tycoon'a uygun (kumar oynamayla ilgisiz) yeni bir perk önerisi sonra karar verilir; 5 perk bu arada geçerlidir |
| İlk gece kurtarma yolu biçimi | Açık soru (D-30 D) | Mevcut banka kredisi ilk gece penceresinde kullanılabiliyorsa ek sistem gerekmez; değilse tek seferlik faizsiz "açılış avansı". M15 spesifikasyonunda karara bağlanır |
| Duvar/zemin sonraki dilimler ve stil seçimi | Planlandı (D-30 Ek 10, MODULES M13 devam / Aşama 2) | **Kenney bırakıldı;** duvar/zemin kendi kutu-geometri kitimizle, saf 2D betikle yapılır. M13 Aşama 1 dilimi yalnız iki arka duvar + ızgara zemin, tek dikdörtgen oda, düz renkli katmanlı duvar; sonraki dilimler: çoklu oda, bölme/alçak kesit duvar, duvar nesnesi slotları, cam çift kapı, kapı boşluğu, harap varyantlar (M13 devam), yüzey dokuları ve neon şerit (M13 Aşama 2). **Stil (skin) seçimi:** kit çoklu yüzey stilini destekler, oyuncu duvar/zemin stilini seçer; seçim arayüzü M13 devam'dadır. Karakter ölçeği (1,05 → 0,85 wu önerisi) ayrı karardır, oynayarak ayarlanır |
| Oyuncu avatarının mekânda görünmesi | **Ertelendi** (D-30 Ek 3) | Mekânda şimdilik oyuncunun kendi karakteri yoktur (dekor güvenlik figürü de kaldırıldı). Gerekirse sonra karar verilir; M13 karakter sınıfı (5) ayak çapası/sıralama kuralı avatar için de geçerli olacak şekilde yazılır, M15 kapsamında değildir |
| Plan fazında ambient misafir | Açık soru (D-30 Ek 3) | Plan (inşa) fazında mekânda tek bir ambient misafir figürü kalsın mı? Varsayılan: kalsın (mekân boş görünmesin); proje sahibi aksini söylerse kaldırılır |
| r19 düzeltmeleri Unity doğrulaması | Bekliyor (PT19-01/03/04) | `fix/m01-playtest-r19` dalı (`ee9c983`, `68b5da6`, `51cb6d2`) Unity'de doğrulanacak; M01-QA2-01 (2 PlayMode kapat-düğmesi testi) kök nedeni kanıtlanamadı (ana hipotez `FocusNavigator.TrapBackground`, kanıtsız), Unity tanı mesajıyla netleşecek |
| D-30 takip dokümanları | Açık | `BALANCE.md` (§1/§4/§11/§13: çırak maaşı, `MinTier` değişiklikleri, çöp kaleminin çıkması), `ARCHITECTURE.md` (çöp mekaniği ve mekân görsel sistemi), `ART_REQUESTS.md` (`rom_*`, `ui_*` istekleri M13/M14'e göre yeniden düzenlenecek), `ASSET_SOURCES.md` (Kenney adayı kaldırıldı; Aşama 2 doku kaydı), `docs/art/UI_DESIGN_PRINCIPLES.md` (ilkeler proje sahibiyle doldurulacak; ton A onaylandı, örnek sayfa onayı toplu üretimden önce şart) |

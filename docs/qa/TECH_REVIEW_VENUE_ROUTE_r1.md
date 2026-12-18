# P-B · Mekân kapısı ve müşteri rotaları

Çalışma ağacı, `3d9b346` üzerine. Salt okunur teknik inceleme, Reviewer kararı içermez. P0 yok, P1 bir, P2 bir. Kapsam VEN-M-02/05/15 ve VEN-V-16. Mimari dayanak `ARCHITECTURE.md` §0, §2.5, §8 ve §9.

## TECH1-ROUTE-01 · P1 · [Kod] [Kayıt] Kapalı giriş bütün gerçek müşterileri gizliyor

**VEN-M-02, VEN-V-16, VEN-V-12.** Güncel `%USERPROFILE%/AppData/LocalLow/216oyun/House Edge/houseedge_autosave.json:10,95–98,121–223,235–242` içinde 7. gece ana salon 10 hücre genişliğinde. `bar_counter` (4,0) konumunda 2×1 alan kaplıyor. Çizili kapı (5,0) bu alanın içinde kalıyor (`VenueWallPlanner.cs:132–139`). `GridValidator.cs:53–101` yeni yerleşimlerde de kapıyı ve tek iç komşu (5,1) hücresini korumuyor.

`VenueSnapshotCalculator.cs:218–234` aktif oyun kapasitesini sayarken `VenueCrowdPlanner.cs:838–850,970–977` giriş doluysa koltuk atamadan dönüyor. Eşik doluysa duvarlar yüzünden arama kapıdan öteye ilerleyemiyor. `VenueCrowdPlanner.cs:247–259` ve `VenueCrowdController.cs:188–196,294–297` sonucunda tüm gece gerçek müşteri sayısı sıfır kalıyor. `VenueVisualPlannerTests.cs:167–177` engelde boş listeyi özellikle bekliyor.

**WP-TECH-01 kabulü.** Yeni alım ve taşımada kapı ile iç eşiği koru. Eski kayıtta eşyayı veya kayıt verisini değiştirmeden, çizim ve rota için aynı erişilebilir alternatif kapı hücresini seç. Gece 7 düzeninin kopyasında katalogdan alınmış aktif masa ve pozitif talep ile en az bir müşteri üretilmeli. Giriş ve ters çıkış çizilen kapıya en fazla 0,3 wu uzaklıkta olmalı. Hiçbir açıklık erişilebilir değilse güvenli kuyruk korunmalı. Kapalı ve alternatifli durumları ayrı test et.

## TECH1-ROUTE-02 · P2 · [Kod] Aynı uzunluktaki çıkış rotaları birleşince müşteriler üst üste yürüyor

**VEN-M-15.** Giriş 0,45 sn aralıklı, çıkışta ise `VenueCrowdController.cs:301–311` tüm müşterileri aynı karede başlatıyor. `VenueCrowdPlanner.cs:852–868,925–936` tek öncül ağacını kullanıyor. Eşit adım sayısında oturmuş iki müşteri aynı hızla ters yönde yürüyünce en geç (5,1) hücresinde birleşiyor ve kapıya kadar aynı konumda kalıyor (`CustomerView.cs:17,123–175`). **WP-TECH-02 kabulü.** Ortak koridorda aynı anda aynı konuma düşen iki müşteri için çıkış zamanını ayır. İki eşit uzunlukta rota ve ortak son iki hücreyle doğrula.

## Diğer kontroller

Boş eşikte hücre merkezi ile kapı tabanı arasındaki uzaklık 0,280 wu (`VenueRoomRenderer.cs:915–920,953`, `BuildIsometricGridMath.cs:35–39`, `Venue.unity:4276–4295`). Ayak ve gölge sırası anlık diyagonali izliyor (`CustomerView.cs:166–171`, `VenueCrowdPlanner.cs:33–37`). Rota ağacı kare başına kurulmuyor. Gece planı açılışta, dekoratif plan ise değişiklikte hesaplanıyor (`VenueCrowdController.cs:211–226,288–297`). [Canlı] Kare, performans ölçümü ve test koşumu bu incelemeye dahil edilmedi.

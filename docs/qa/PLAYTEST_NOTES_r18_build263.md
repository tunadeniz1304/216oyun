# Oynanış Testi — build v0.1.263 (r18)

Tarih: 18 Aralık 2026 · Build: `Builds\Windows\HouseEdge_v0.1.263_win64.zip` (`qa/wave1-retest18` `92f0f49` + commit'lenmemiş Unity .meta/font asset yeniden yazımları), 17:14'te batchmode ile alındı (0 hata, 10 uyarı).
Yöntem: Exe çalıştırılıp gerçek fare/klavye ile oynandı (kullanıcı izniyle), 1920×1080 tam ekran (Alt+Enter). Kayıtlar önceden yedeklendi: `C:\Users\tuna9\AppData\Local\Temp\opencode\qa18\save_backup_before_playtest\`.
Kapsam: Ana menü → New Game → karakter oluşturma (5 adım) → sokak → Hi-Lo (2 el). Masadan çıkılamadığı için test burada kesildi.

## Ana sonuç

- **Editor smoke'taki metin ölçeği hatası (VR13-01) build'de görünmüyor.** Ana menü, karakter oluşturma, sokak HUD'u ve Hi-Lo paneli normal punto ile, kırpılmadan render ediliyor ("CHEAT (KEYBOARD)", "Hair 1/4", "Night 1 · Hands left 12/12" tam). VR13 bulguları Editor/smoke ortamına özgü olabilir; fix öncesi kök neden bu farka göre yeniden değerlendirilmeli (font SDF asset'leri 17:03'te Unity tarafından yeniden yazıldı, build bu hâlleri içeriyor).
- **Smoke bu turdaki tıklama hatalarını yakalayamaz:** `AutoPlaySmokeDriver` butonlara kodla basıyor ve başarısız olursa `host.Close()` ile paneli doğrudan kapatıyor (`AutoPlaySmokeDriver.cs:1637`, `:1665`, `:1811`, `:1897`).

## Bulgular

| ID | Şiddet | Yer | Bulgu | Kanıt |
|---|---|---|---|---|
| PT263-01 | **S1 (blocker)** | Sokak mini masası (Hi-Lo) | Masa kapatılamıyor: sağ üst X tıklaması, Escape ve panel dışına tıklama sonuçsuz. Oyuncu ilk sokak masasında sıkışıyor; END NIGHT'a ulaşılamıyor. START HAND / Higher / Lower / Cash out çalışıyor. | Canlı; X merkezi ≈ (1124,161)/1456×819 çerçevede, mouse down/up ayrı ayrı da denendi. `StreetMiniTableView.cs:1488` StyleCloseButton (44×44 hedef, raycastTarget=true) |
| PT263-02 | S1 | Karakter oluşturma → ATTRIBUTES | Nitelik `+` ve `−` butonları tıklamaya tepki vermiyor (hover vurgusu görünüyor, değer değişmiyor). UNSPENT POINTS: 2 harcanamıyor → NEXT "Spend your remaining attribute points to continue." ile bloklu. Yalnız RANDOMIZE ile geçilebiliyor. | Canlı; Charisma/Street Smarts/Cool `+` ve Charisma `−` denendi |
| PT263-03 | S2 | Hi-Lo chip rail / bahis satırı | `$25` çipine tıklama bahsi değiştirmedi (BET $15 kaldı; limit $29). Küçük `+` bahis butonu ise çalıştı ($10→$15). | Canlı |
| PT263-04 | S2 | İlk açılış | Pencereli modda oyun penceresi ekrandan büyük açılıyor; karakter oluşturmanın alt butonları (BACK/NEXT/RANDOMIZE) görev çubuğunun altında kalıyor. Alt+Enter ile tam ekranda düzeliyor. | Canlı, 1920×1080 @132% ölçek |
| PT263-05 | S3 | Karakter oluşturma | RANDOMIZE cinsiyeti Female'e çevirdi ama isim "Tony" kaldı; tüm puanları Charisma'ya verdi (3/2/1). LOOK adımı sol paneli GENDER ile aynı gösteriyor. Sağ üst adım sayacı (`1/5`) sekme şeridinin arkasında kesik. | Canlı |

## Ek doğrulama (17:25)

- Ana menü → SETTINGS build'de eksiksiz: AUDIO/DISPLAY/GAMEPLAY/ACCESSIBILITY başlıkları, "Master volume"/"Effects volume" + "100%" değerleri, çözünürlük kartları "1920 × 1080 Full HD · 16:9" / "1280 × 720 HD · 16:9" görünüyor. **VR13-02 build'de YOK** → VR13 metin ölçeği bulguları Editor smoke ortamına özgü; görsel doğrulama bundan sonra build karelerinden (`references/out/onizleme/r18_build/`) yapılmalı.
- Escape Ayarlar panelini kapatıyor → PT263-01'deki Esc sorunu sokak mini masasına özgü.

## Çalışanlar

New Game akışı, FILL BLANKS + eksik isim doğrulaması, CONFIRM özeti, START GAME → sokak sahnesi + Kara Necmi öğreticisi (GOT IT), Hi-Lo el akışı ve oran/ödeme hesabı (Higher 63% ×1.63 → Cash out $16, net +$6; "Ace is low" kuralı doğru uygulandı), HUD nakit güncellemesi, Player.log'da Exception/Error yok.

## Test edilemeyenler

Geceyi bitirme/sokak raporu, şehir haritası, mekân PLAN/gece/karar/rapor, kayıt/yükleme, ayarlar, gazete/telefon/cutscene — PT263-01 nedeniyle ulaşılamadı.

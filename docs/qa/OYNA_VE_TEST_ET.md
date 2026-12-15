# House Edge’i oyna ve test et

## Mac’te çift tıklayarak oyna

Finder’da proje klasöründen **Builds → macOS → Release** yolunu aç ve **House Edge.app** dosyasına çift tıkla. Unity kapalıyken de oynayabilirsin. Ana menüden **New Game** ile başla.

Uygulama Git’e eklenmez. Dosya yoksa veya yeni kodu oyuna almak istiyorsan Unity’de Play modundan çıkıp **House Edge → Build → macOS (Release)** seç. Derleme bitince aynı klasördeki `build_report.txt` dosyasında sonucu kontrol edebilirsin.

## Unity editöründe başlat

1. Unity Hub’da `216oyun` projesini Unity **6000.7.0f1** ile aç. Editör zaten açıksa derleme ve içe aktarma işlemlerinin bitmesini bekle.
2. Project penceresinde `Assets/_Project/Scenes/MainMenu.unity` dosyasına çift tıkla. Sahne dışarıdan değişti uyarısı gelirse kendi kaydedilmemiş düzenlemelerini koruyarak diskteki güncel sahneyi aç.
3. Üstte **▶ Play** düğmesine bas. Game görünümünde **16:9** seç. Klavye komutları için Game penceresine bir kez tıkla.
4. **New Game → Randomize → Next → Start Game** yolunu izle. Start Game görünene kadar Next ile ilerle. Elle karakter oluşturuyorsan isimleri doldur ve özellik puanlarının hepsini dağıt.

**Mevcut kaydın varsa** yeni bir gece bitirmeden önce saklamak istediğin oyunu planlama aşamasında boş bir manuel yuvaya kaydet. Her gece sonunda otomatik kayıt güncellenir. Unity’de Play’i durdurmak yeni kayıt oluşturmaz.

## Sokaktan ilk mekâna

1. Sokakta bir oyun noktasını seç. İlk denemede **High Card** veya **Hi-Lo** ile başla. 10 dolarlık fişi seç, **Start Hand** ile eli başlat ve ekrandaki hamleyi tamamla.
2. Bir oyunda en fazla 4 el, bir gecede toplam 12 el oynayabilirsin. Başka bir masayı da dene. En az 6 el tamamladığın sokak gecesinde Necmi 30 dolar öder.
3. **End Night** ile raporu aç. Kazançlardan kayıpları, cezaları ve varsa taksitleri çıkar. Ödül ve borç girişlerini eklediğinde net değişimle aynı tutarı görmelisin. **Next Night** ile ilerle.
4. 500 dolara ulaştığında şehir haritası açılır. Para biriktirmeye devam etmek için **Return to Street** seç. İlk mekân 1.500 dolar, standart Hi-Lo masası 400 dolar. Maaş ve işletme giderleri için de pay bırak.
5. Haritada **Harbor → Back Room → Buy venue** yolunu izle. Plan ekranında **Games** sekmesinden Hi-Lo masasını seç. Yeşil alana tıklayarak yerleştir. **R** döndürür, **Esc** yerleştirmeyi iptal eder.
6. **Staff → New candidates** ile adayları getir. İlk mekânda krupiye gerektiren masan varsa ve henüz krupiyen yoksa üç kişilik listenin başında **Dealer** görünür. İşe al ve masaya atandığını kontrol et.
7. **Open Night** ile mekânı aç. **1 / 2 / 3** hız seçer, **Space** duraklatır veya devam ettirir. Karar kartı gelirse seçimini yap. Raporda müşteri sayısını, maaşları ve kasayı kontrol et.

## Kaydı ve geçişleri sına

| Deneme | Beklenen sonuç |
|---|---|
| Plan aşamasında Esc → Save Game | Üç manuel yuva görünür. Boş yuvaya kayıt yapılır. Dolu yuvaya yazmak ikinci onayı gerektirir. |
| Açık mekân gecesinde Esc | Gece sayacı durur. Resume ile devam eder. Aktif eli ve simülasyonu kaydedemezsin. Menüye kaydetmeden dönmek ikinci onayı gerektirir. |
| Plan aşamasında Save & return to menu → Continue | Son otomatik kayıt yüklenir. |
| Ana menüde Load Game | Seçtiğin manuel kaydın gecesi, kasası, masası ve personeli geri gelir. Silmeyi deneyeceksen yalnızca deneme kaydı kullan. |
| Gece sonu | Rapor ile HUD aynı kasayı gösterir. Next Night gece numarasını yalnızca bir kez ilerletir. |

## Otomatik kontroller

Play modundan çık. **Window → General → Test Runner** penceresinde **EditMode → Run All** seç. Hızlı kontrol için arama alanında `GeneratedPanelTests`, `SaveFileStoreTests`, `NightFlowTests`, `StreetNightFlowTests` ve `StaffGeneratorTests` sınıflarını ayrı ayrı çalıştırabilirsin. Özel olarak işaretlenen uzun simülasyonlar normal koşuda atlanabilir.

Bir sorunla karşılaşırsan sahne adını, gece numarasını ve son tıkladığın düğmeyi not et. Console penceresindeki ilk kırmızı hatanın ayrıntıları ve Game ekranının görüntüsü sorunu yeniden üretmeyi kolaylaştırır.

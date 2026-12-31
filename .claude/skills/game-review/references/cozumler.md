# Doğrulanmış Çözüm Hafızası

`game-review` turlarında sık yakalanan hata türleri ve House Edge'de doğrulanmış çözüm kalıpları. Yeni issue açarken veya düzeltme yaparken tekrar aynı hataya düşmemek için başvurulur.

1. **Tek tıkla geri alınamaz işlem:** Para harcayan, eşya satan, dolu kayıt yuvasının üstüne yazan veya geceyi yarıda bırakan düğmeler mutlaka iki adımlı onay (veya ayrı onay penceresi) ister; onay düğmesi ilk tıkla aynı konumda bırakılmaz.
2. **Kontrast ve 1280×720 hedef boyutu:** Metin/arka plan kontrastı WCAG AA (en az 4.5:1) altında kalmaz; hover durumunda yazı rengi arka planla karışmaz. Tıklanabilir düğmeler 1280×720'de en az 32×32 px (en dar durumda 24 px üstü) tutulur.
3. **Kayıt güvenliği:** `Save` yapısına yalnız yeni alan eklenir, eski alan silinmez/adı değişmez. Elle başka yuvaya kaydederken sabah geri dönüş dosyası da taşınır; yazma hatasında sessizce menüye dönülmez.
4. **F1 Dev Panel ve Esc çakışması:** F1 paneli açıkken `Esc` önce F1 panelini kapatır, arkadaki Pause menüsünü açmaz. F1 mekân geçişleri mevcut personeli ve düzeni silmez.
5. **Gece sonu ve taksit sırası:** Son gece borç kapatma / ikramiye / kira kesintisi sırası taksit yoklamasından önce tutarlı yürür; kasadan kapanacak borç "kaçtı" yazılıp haciz tetiklemez.
6. **3D model ve Blender tutarlılığı:** Yeni eklenen yapı, araç ve eşyalar kutu/ilkel mesh bırakılmaz; Blender ile oyunun 1980'ler renk paleti ve ölçeğine uygun modellenir.

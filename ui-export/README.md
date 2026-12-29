# House Edge arayüzü, tarayıcıda

`index.html` dosyasına çift tıkla. Unity, kurulum ve internet gerekmez; klasörü olduğu gibi paylaşabilirsin. Chrome ya da Edge kullan.

Soldan ekran seçilir. Üstte boy, yazı boyu, gündüz/gece ve ısı var. **Oyundaki hâli** kolu, sayfanın üstüne oyundan çekilmiş gerçek görüntüyü getirir.

## Prototip

`index.html` tıklanabilir bir prototiptir: ekranlar düğmelerle gezilir, para/gece/mekân/ısı gibi sayılar hafif bir mock durumdan gelir.

- Üst çubuktaki **Prototype** düğmesi durum özetini ve `Gündüz / Gece / Geceyi bitir / Menü / Sıfırla` kısayollarını açar.
- Örnek akış: Main menu → New game → zorluk → ilk gün → kart al → OPEN DOORS → gece → olay şeridi → seçim → Continue → rapor → Next day.
- Gündüz HUD'ında sol ray pencereleri açar, sekmeler dükkân sekmesini değiştirir, kartlar eşya panelini açar, OPEN DOORS geceyi başlatır; rapor `Next day` ile sonraki güne geçer. `Esc` duraklatır/kapatır, `Boşluk` hızı duraklatır, `1 / 2 / 3` hızı değiştirir.
- Sol ekran listesi ham ekranı olduğu gibi gösterir; ilk prototip tıklamasında görünen HUD sayılarından durum kurulur. Boy, yazı boyu, gündüz/gece, ısı ve **Oyundaki hâli** kolu eskisi gibi çalışır; kolun yüzdesi yanında yazar.
- Sol listedeki 37 ekran **Kategori** seçicisiyle süzülür (Oyun, Dükkân, Pencereler, Giriş, Harita ve son, Ayarlar). Prototip başka kategoriden bir ekrana geçince süzgeç o kategoriye döner; tek uzun kuyruk yerine en çok 12 satır görünür.
- Durumu sıfırlamak için **Prototype → Sıfırla** ya da sayfayı yenile.
- Kabuk HCI kurallarına göre kuruldu: atlama bağlantısı, tek `h1`, görünür odak, en az 44 px basılan yer (rahat fare hedefi); pencere 860 px altına inince yatay kaydırmayan tek sütun yedeği; `prefers-contrast: more`, `forced-colors` ve `prefers-reduced-motion` karşılıkları var. Prototype paneli açılınca odağı içine alır, `Esc` ile kapanır ve odağı düğmesine geri verir. Bildirim `role="status"` ile ekran okuyucuya duyurulur. Oyun masaüstü oyunudur; mobil öncelikli düzen hedeflenmez.

Prototip yalnız tarayıcıda kalır: `prototip.js`, `prototip.css` ve `kabuk.js` / `sahne.js` içindeki kancalar oyuna taşınmaz. `styles/`, `screens/`, `mock/` ve `assets/` değişmez.

## Ne nerede

| Yer | İçinde | Düzenlenir mi |
| --- | --- | --- |
| `styles/` | Oyunun stil dosyaları, bire bir. Renk ve ölçü adları `Tokens.css` içinde | Evet, oyuna geri taşınır |
| `mock/` | Ekranlardaki örnek yazı ve sayılar | Evet, yalnız denemek için |
| `screens/` | Oyundan alınan ekran ağaçları. `_large` olanlar büyük yazılı hâli | Denemek için. Kalıcısı C# tarafında yapılır, yeri `MAP.md` içinde |
| `assets/` | Yazı tipleri, simgeler, portreler, eşya resimleri | Hayır |
| `oyun/` | Karşılaştırma için oyun görüntüleri | Hayır |
| `styles/_unity.css`, `styles/_sprites.css`, `kabuk.*`, `sahne.js`, `prototip.*` | Tarayıcıyı Unity'ye benzeten kısım, önizleme ve prototip | Hayır |

Hangi ekranın hangi stil ve kod dosyasından geldiği [MAP.md](MAP.md) içinde, sınıf sınıf karşılığı `migration-map.json` içinde yazar.

## Düzenlerken

- Yalnız Unity'nin bildiği stiller kullanılır: flex, `var(--…)`, piksel ve yüzde. `grid`, `box-shadow`, `backdrop-filter`, `z-index`, `gradient`, `calc`, `@keyframes`, `rem` olmaz.
- Yalnız tarayıcıda dursun istediğin bir şeyi `/* web-only */` ile `/* /web-only */` arasına yaz. Denetçi de geri taşıma da orayı atlar. `styles/Core.css` sonundaki azaltılmış saydamlık yedeği (`prefers-reduced-transparency`) böyle bir bloktur; `export_ui.py` stilleri Unity'den yeniden yazarken bu blok silinir, gerekiyorsa yeniden eklenir.
- Renk ve boşluk `Tokens.css`'ten gelir. Yeni renk eklemeden önce oradakilere bak.
- Yazı tipi ikidir: başlıkta Bitter, geri kalanında Inter.

### Yapma

Renk geçişi, parlama, cam efekti, her şeyi kart içine koyma, süs için simge, büyük harfli küçük üst başlık, uzun açıklama yazısı. Oyundaki yazılar İngilizce, kısa ve sadedir.

### Bakılacaklar (feza-hci)

- Yazı ile zemin arası en az 4,5:1.
- Basılan yer 1280×720'de en az 32 piksel.
- Seçili, kapalı ve üstüne gelinen hâl yalnız renkle ayrılmaz.
- Ekranda tek ana düğme olur, o da yakuttur. Kehribar seçili olanı ve fiyatı gösterir.
- Sonuç basmadan önce görünür: fiyat, etki, neden kapalı olduğu.
- Büyük yazıda da taşma ve kesilme yok.

## Değişikliği oyuna taşıma

Depo içinde, `CasinoTycoon` klasöründe:

```
python Tools/check_ui_export.py
python Tools/export_ui.py geri
python Tools/export_ui.py geri --yaz
```

İlki Unity'de çalışmayacak satırları söyler (taşınmamış fark varken onları da listeler), ikincisi farkı gösterir, üçüncüsü `.uss` dosyalarına yazar.

- [ ] `geri` çıktısında yalnız istediğin satırlar var
- [ ] `geri --yaz` çalıştı, `git diff` yalnız `.uss` dosyalarını gösteriyor
- [ ] `screens/` içinde değişen bir yapı varsa C# tarafında elle yapıldı
- [ ] Ekran oyunda 1280×720, 1920×1080 ve büyük yazıyla açıldı
- [ ] `check_ui_export.py` temiz

## Oyun değişince yenileme

Unity'de **Casino > Arayüzü Web'e Aktar** (yaklaşık 3 dakika, oyunu kendisi gezer), sonra `python Tools/export_ui.py`. Python'da `pillow` ve `numpy` gerekir. Yeni bir ekran için `Assets/Editor/UiExport.cs` içindeki `Walk`'a bir `See` satırı eklenir.

Yalnız `.uss` değiştiyse Unity gerekmez, `python Tools/export_ui.py` yeter.

## Bilinen farklar

- Unity saydam renkleri başka karıştırır: pencere arkasındaki karartma tarayıcıda biraz daha koyudur.
- Satır yüksekliği yuvarlandığı için bazı öğeler birkaç piksel kayar.
- Kontürlü yazı (haritadaki semt adları) tarayıcıda biraz daha kalındır.
- Simge, portre ve çizelgeler oyunda kodla çizilir, burada resimdir: rengi stilden değişmez.

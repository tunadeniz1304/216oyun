# Oyunu oynatmak ve fotoğraf çekmek

`Assets/Editor/ReviewWalk.cs` adım dosyasını okur, oyunu açar, oynar ve çeker. Oyuncunun kaydına dokunmaz.
Oyun zaten yeni oyunla, haritada başlar.

```bash
mkdir -p Builds/inceleme/full/kararlar
python -X utf8 .claude/skills/game-review/scripts/oyna.py Builds/inceleme/full/kararlar/adim1.json
```

Proje klasöründen çalışır. Unity meşgulse sırasını bekler, bitince sorunlu adımları yazar. Bir tur bir iki dakikadır; tur başına
en çok 400 saniye. Çok fotoğraflı işi iki adım dosyasına böl. Unity doğrudan çağrılmaz, açık bir Unity kapatılmaz.
Komutu arka planda ya da uzun süre sınırıyla çalıştır: sıra beklerken on dakikayı bulabilir.

**Denge botu:** `python -X utf8 .claude/skills/game-review/scripts/oyna.py --is Casino.EditorTools.BalanceReport.Batch -quit -runs 10 -bot balanced`
Tablo `Builds/denge/<bot>.md` dosyasına yazılır. `-diary` gece gece günlük verir (`<bot>_<tohum>.txt`): tempo ve olay sıklığı için.
Botlar: `careful`, `balanced`, `greedy`, `careless`. Büyük ölçüm hazırsa (`docs/DENGE.md`) önce onu oku, yalnız eksik olanı koş.

Sonuç `Builds/inceleme/<output>/` içinde: `*.png` ve her adımın para, gösterge, sorun ve işaret yerini taşıyan
`cekim-<adım dosyasının adı>.json`. **Her turdan sonra `problem` dolu mu bak.**

## Adım dosyası

```json
{"output":"insa","steps":[
  {"op":"venue","tier":2,"furnish":true},
  {"op":"select","type":"plant"},
  {"op":"texts"},
  {"op":"shot","name":"saksi","markType":"plant"},
  {"op":"shot","name":"panel","mark":"Direction"}
]}
```

| Adım | Alanlar | Ne yapar |
|---|---|---|
| `venue` | `tier` 1-3, `furnish` | Mekâna geçer, kasaya 80.000 koyar. `furnish` 2 ve 3'te salonu doldurur, 1'de tadilatları yapar |
| `cash` | `value` | Kasayı ayarlar |
| `size` | `width`, `height` | Ekran boyu (başta 1600×900) |
| `place` | `type`, `x`, `z`, `rot` | Eşyayı parayla alıp koyar, ödenen `detail`'e yazılır |
| `place` (duvar eşyası) | `value` -1..-4 duvar, `x` duvardaki yer, `z` yükseklik | Süsü duvara asar |
| `copy`, `move`, `rotate` | `x`, `z` / `value` -1 ya da 1, `count` | Seçili eşyayı kopyalar, taşır, çevirir |
| `tip` | `text` = düğmenin ipucu | Yazısız düğmeye basar: `Help`, `Undo (Ctrl+Z)` |
| `hover` | `text` = görünen yazı, ipucu ya da eleman adı (`gauge Heat`), `index` | Fareyi üstünde tutar, çıkan ipucunu `detail`'e yazar. Ardından `shot` ile çekilir; ipucu çıkmazsa ya da eleman başka bir şeyin altındaysa `problem` dolar |
| `unhover` | | Fareyi çeker, ipucu kapanır. Yeni `hover` öncekini kendisi kapatır |
| `card` / `cancel` | `type` | Dükkândan eline alır / bırakır |
| `select` | `type`, `index` | Koyulmuş eşyayı seçer, sağ panel açılır |
| `click` | `text`, `index`, `count` | Üstünde bu yazı olan düğmeye basar. Ekranda `texts` ne diyorsa o |
| `set` | `group`, `index`, `count` | Sağ paneldeki ayar. Artı eksilide `index` 0 azaltır, 1 artırır; seçmelide kaçıncı seçenek |
| `undo`, `delete` | | Geri alır, seçiliyi siler |
| `dealers` | | Masalara krupiye bulur |
| `open`, `until`, `speed` | `value` | Kapıları açar, gecenin o saniyesine kadar oynar, hız |
| `skipnight`, `nextday` | | Geceyi geçer, sabaha çıkar |
| `map`, `closemap` | | Şehir haritası |
| `event`, `autocards` | `text` = olay no | Kartı açar ve açık bırakır / kartları yine kendisi cevaplar |
| `camera`, `frame`, `turn` | `x`, `z`, `size` / `value` | Kamera |
| `ui` | `value` 0 ya da 1 | Arayüzü gizler, gösterir |
| `closeup` | `type`, `index`, `size` | Eşyaya yaklaşır. 2,2 oyuncunun en yakın mesafesi |
| `person` | `text` = `Guest`, `Dealer`, `Bartender`..., `index` | Kişiye yaklaşır ve izler |
| `table` | `type` | Müşterisi olan masaya yaklaşır |
| `film` | `name`, `count`, `value` = kareler arası (30 = 1 saniye) | Arka arkaya çeker: `<name>_00.png` ... |
| `wait` | `value` kare | Bekler |
| `texts` | | O an görünen bütün yazıları `detail`'e yazar |
| `shot` | `name`, `mark` ya da `markType` + `index` | Çeker. `mark`: ekrandaki yazı ya da ayar adı; `markType`: salondaki eşya |

Eşya adları `Assets/Scripts/Catalog.cs` içindeki `key` değerleridir. Yetmeyen bir adım gerekirse `ReviewWalk.cs`'e
eklenir, başka oyun dosyası değişmez.

Bilinmesi gerekenler:
- `open` kamerayı baştan ayarlar, `camera` ondan sonra gelir.
- `venue` ilk gece rehberini atlar. İlk günün kısıtlarını görmek için `venue` kullanma, haritadan `click` ile başla.
- `venue`'den sonraki "GOAL DONE" kutuları fotoğrafa girer: çekmeden önce `wait` 300.
- Para sayacı kayarak değişir. Kasanın okunacağı fotoğraftan önce `wait` 90.
- Sonuçları okuyan betiği `python -X utf8` ile çalıştır.

- Yakın çekimden önce `ui` 0. Yeni gece ya da mekân arayüzü geri getirir.
- Filmde altı kareyi tek resme dizip bak: `PIL` ile 3×2.

### Deterministik A/B Kıyaslama ve Telemetri
- Kritik sahneleri (1. mekân liman, 2. mekân kulüp, 3. mekân kumarhane, gece raporu, Staff ekranı) mümkünse aynı sabit kayıt/seed ve aynı kamera açısıyla çek; önceki turun fotoğrafıyla yan yana kıyaslayıp "gerçekten düzeldi mi, başka bir yeri bozdu mu?" kontrolü yap.
- Playtest sırasında loglanan FPS düşüşü, GC takılması, kasa/ısı eğrisi veya hata sayısı varsa bunu bulguya sayısal telemetri kanıtı olarak ekle.

Bu yol gerçek fareyi ve sesi denemez (`hover` yalnız fare olayını gönderir): sürükleme hissi, imleç, ses ve akıcılık `sor` listesine yazılır.

Başka oyunda: aynı işi yapan küçük bir oynatıcı kurulur ya da oyun masaüstünde açılıp ekran görüntüsü alınır.
Rapor adımı değişmez.

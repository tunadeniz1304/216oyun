# Blender → 2:1 dimetrik sprite pipeline'ı

3D modeli (GLB/GLTF/FBX/OBJ) Unity'deki 2:1 izometrik ızgara ile bire bir
örtüşen 2D sprite'lara çevirir: **2:1 dimetrik** projeksiyon, **1 tile =
128×64 px**, **512×512 px** şeffaf canvas, **4 yön** (0/90/180/270°), her
eşya için pixel + normalize **pivot JSON**'ı. Varsayılan stil **toon**
(2 ton + Freestyle kontur); `flat` (Workbench) seçenek olarak durur.

## Kurulum

- **Blender 5.2** (test edilen sürüm):
  `C:\Program Files\Blender Foundation\Blender 5.2\blender.exe`
  (başka yere kurduysanız komutlardaki yolu değiştirin).
- Doğrulama scripti sistem Python'u ister: `pip install Pillow`
- Blender her zaman **tek oturumda** çalıştırılır (RAM sınırı). Scriptler
  Blender'ın kendi Python'uyla koşar; ayrıca paket kurmak gerekmez.

## Tek model

```
"C:\Program Files\Blender Foundation\Blender 5.2\blender.exe" -b --factory-startup --disable-autoexec -P tools\blender\render_iso.py -- --input model.glb --output out\rulet --footprint 2x2 --size 512 --tile-px 128
```

Çıktı (`out\rulet\`):

- `rulet_000.png`, `rulet_090.png`, `rulet_180.png`, `rulet_270.png`
  (tek stil render edilirse stil adı dosyaya yazılmaz; `--style both`
  ise adlar `rulet_toon_000deg.png` / `rulet_flat_000deg.png` olur)
- `rulet_iso.json` — pivot, footprint köşeleri, alpha bbox, normalize bilgisi

`-b --factory-startup --disable-autoexec` zorunlu: güvenilmeyen modellerin
içindeki driver/script'ler çalışmaz, model sadece içe aktarılır. Script
ayrıca factory reset sonrasında autoexec tercihini açıkça kapatır
(savunma derinliği; bayrak unutulsa bile içe aktarma sırasında gömülü
script/driver çalışmaz). Batch manifestindeki `id` / `output_name`
değerleri tek bir yol bileşeni olacak şekilde temizlenir: yol
ayırıcıları ve Windows'ta geçersiz karakterler değiştirilir, `.` / `..`
gibi değerler çıktı kökünden dışarı taşamaz.

Builtin test objeleri de vardır: `--input builtin:cube`,
`--input builtin:tile2x2`, `--input builtin:texturedcube`
(procedürel dama desenli texture'lı küp — texture koruma yolunu test eder).

## Toplu (batch) render

Tüm eşyalar **tek Blender oturumunda sırayla** render edilir; hata veren
eşya atlanır, işlenmeye devam edilir ve sonunda özet basılır
(ayrıca `<out>\batch_summary.json` yazılır).

```
"C:\Program Files\Blender Foundation\Blender 5.2\blender.exe" -b --factory-startup --disable-autoexec -P tools\blender\render_iso.py -- --batch manifest.json --output out
```

Her eşya için çıktı: `<out>/<id>/<id>_<000|090|180|270>.png` +
`<id>_iso.json`.

### Manifest şeması

Üst düzey: `{"output": ..., "defaults": {...}, "items": [...]}` veya düz
dizi `[...]`. Göreli `input` yolları **manifest dosyasının** klasörüne
göre çözülür. Öncelik: eşya alanı > `defaults` > CLI > yerleşik varsayılan.

| Alan | Zorunlu | Açıklama |
|---|---|---|
| `id` | evet | Klasör ve dosya adı kökü (örn. `rulet`) |
| `input` | evet | Model yolu (.glb/.gltf/.fbx/.obj) veya `builtin:...`; alias: `path` |
| `footprint` | hayır | `"WxD"` tile cinsinden, örn. `"2x2"` (varsayılan `2x2`) |
| `scale` | hayır | Footprint'e sığdırdıktan sonra ek uniform ölçek çarpanı (varsayılan 1.0) |
| `rotation_offset_deg` | hayır | Tüm yön açılarına eklenen derece (alias: `rotation_deg`, `rotation`) |
| `tint` / `color` | hayır | Renk çarpanı: `"#RRGGBB"` veya `[r,g,b]` (0..1); baz rengi/texture'ı çarpar. Alias: `color_override` |
| `fit` | hayır | `footprint` (varsayılan): model footprint'e sığdırılır. `real`: model birimi metre kabul edilir, **normalize edilmez** (bkz. Ölçek kuralı) |
| `real_scale` | hayır | Sadece `fit: "real"`: model birimini metreye çeviren çarpan (varsayılan 1.0). Birimi yanlış modelde hedef metre boyutu / ölçülen bbox boyutudur, örn. 0.47 birimlik sandalye 0.9 m olacaksa `1.9149` |
| `tint_material` / `tint_materials` | hayır | Tek materyale renk: `{"carpet": "#074218"}` veya `["carpet=#074218"]`. İsim materyal adında büyük/küçük harf duyarsız **altstring** olarak eşleşir; eşleşen materyalin baz rengi bu renkle **değiştirilir**, diğer materyaller/global tint etkilenmez. CLI karşılığı: `--tint-material carpet=#074218` (tekrarlanabilir) |
| `keep_largest_component` | hayır | `true` ise içe aktarma sonrası yalnızca en büyük uzamsal bağlantılı mesh kümesi kalır (dünya bbox'ları kesişen objeler bir küme; puan: toplam vertex). İki üniteli tarama modellerinde tek ünite için |
| `table_prop` | hayır | `true`: masa üstü prop işareti (bilgi amaçlı; render davranışını değiştirmez, JSON'a yazılır). Bu tür proplar genelde `fit: "footprint"` + `scale: 0.5` ile ~yarım tile boyutta render edilir |
| `solid_color` | hayır | Baz rengi/texture yerine geçen katı renk: `"#RRGGBB"` veya `[r,g,b]` |
| `saturation` | hayır | Doygunluk çarpanı (toon): 1.0 normal, >1 canlı, 0 gri (bkz. Kalite) |
| `style` | hayır | `toon` (varsayılan) / `flat` / `both` |
| `output_name` | hayır | Dosya adı kökü; verilmezse `id` kullanılır (klasör her zaman `id`) |
| `size` / `tile_px` | hayır | Canvas px (varsayılan 512) / tile elması genişliği (varsayılan 128) |
| `tile_guide` | hayır | `true` ise footprint elması zemine çizilir (hizalama kontrolü, varsayılan kapalı) |
| `directions` | hayır | Örn. `[0,90,180,270]` veya `"0,90,180,270"` |

Çalışan örnek: `batch.example.json`.

## Geometri, eksenler ve pivot

- **Kamera:** ortografik, azimut 45° (+X+Y kadranı), elevation 30°.
  1 tile'lık karenin projeksiyonu genişlik 1.414 birim, yükseklik 0.707
  birim = **2:1** (oran = 1/sin30°). Gerçek izometrik (35.26°) 1.73:1
  verir ve 2:1 Unity ızgarasıyla örtüşmez.
- **Ölçek kuralı:** 1 tile = 1 Blender birimi; model footprint'e
  sığacak şekilde uniform ölçeklenir, x/y'de merkezlenir, tabanı z=0.
  Ortho scale otomatik kalibre edilir: 1 tile elması tam `--tile-px`
  (128 px) genişliktedir → tüm eşya/yönler aynı px/birimdedir. Canvas
  `--size` büyütülse bile tile px sabit kalır (büyük footprint'te
  taşma uyarısı basılır).
- **`--fit real` (gerçek ölçek):** `--fit footprint` modeli her zaman
  footprint'e doldurduğu için gerçek oranlar bozulur (1x1'deki sandalye
  2x1'deki masadan büyük çıkar). `fit: "real"` modunda model birimi
  **metre** sayılır (`real_scale` çarpanıyla): 1 tile = 1 m, model
  normalize edilmez; yalnızca taban z=0'a ve footprint merkezine
  hizalanır. Böylece tüm eşyalar birbirine göre gerçek boyuttadır
  (sandalye ~0.9 m, masa ~0.75 m, arcade ~1.7 m; karakter ~1.6 m).
  Model footprint'ten taşarsa boyut korunur ve konsola + JSON'a
  (`normalization.warnings`, `footprint_overflow`) uyarı yazılır;
  taşma otomatik küçültülmez. Birimi cm/inç/keyfi olan modellerde
  `real_scale` = hedef metre boyutu / ölçülen bbox boyutu (önce
  bounding box ölçülür). Masa üstü proplar (zar, kart destesi, fiş
  yığını) gerçek ölçekte görünmez derecede küçük kalacağından bunlarda
  `fit: "footprint"` + `scale: 0.5` + `table_prop: true` kalıbı önerilir.
- **Eksenler (pivot'tan px/birim):** Blender **+X sol-aşağı** (-64,-32),
  **+Y sağ-aşağı** (+64,-32), **+Z yukarı** (0,+78.4). Unity
  Grid-Isometric +X'i sağ-aşağı çizdiğinden eksen etiketleri takas
  edilir (Blender +Y ↔ Unity grid X); PNG **asla mirror'lanmaz**
  (yön/metin bozulurdu). Dikdörtgen footprint'te doluluk W↔D takası
  buna göre düşünülmelidir.
- **Pivot:** her PNG için JSON'da `pivot_px_from_top_left`,
  `pivot_px_from_bottom_left` ve `pivot_norm_from_bottom_left`
  (Unity Sprite pivot'una doğrudan verilir) bulunur. Pivot, footprint
  merkezinin zemin seviyesindeki (0,0,0) projeksiyonudur ve 4 yönde
  de sabittir — yön değişince sprite dosyasını değiştirin, konumu değil.

## Kalite opsiyonları

- `--saturation 1.4` (sadece toon): baz rengin/texture'ın üzerine
  Hue/Saturation düğümü ekler. Mesh'te tek renk olan büyük yüzeyler
  (dolap önleri, kapılar) toon'da birbirine yapışır; doygunluğu
  artırmak bu yüzeyleri okunabilir yapar. `--tint` aynı zincirde çarpar,
  `--solid-color` texture'ı tamamen değiştirir. `flat` Workbench
  düğüm ağaçlarını yok saydığı için bu üçü flat'te uygulanmaz
  (`solid_color` flat'te diffuse rengiyle uygulanır).
- `--tile-guide`: footprint elmasını (magenta düzlem) modelin altına
  çizer — sprite ızgaraya oturuyor mu diye bakmak için. **Varsayılan
  kapalı**; açıksa kılavuz PNG'nin parçasıdır (alpha bbox'a girer),
  üretim sprite'larında kullanmayın.
- `--tint-material NAME=#RRGGBB` (tekrarlanabilir): yalnızca adı NAME
  içeren (büyük/küçük harf duyarsız altstring) materyallerin baz rengini
  verilen renkle değiştirir; doygunluk/global tint o materyallere
  uygulanmaz, örn. masa örtüsü materyalini yeşil yapmak için
  `--tint-material carpet=#074218`. Eşleşen materyal adları loglanır;
  hiçbiri eşleşmezse uyarı basılır. **Renk konvansiyonu:** hex,
  mevcut `--tint` gibi ham (linear) değer olarak shader'a girer;
  Standard görünüm transformu görüntüyü sRGB'ye çevirdiği için
  ekranda görünen renk daha açık çıkar. Ekranda belirli bir sRGB
  hedefi isteniyorsa hex, hedefin linear karşılığı yazılmalıdır
  (örn. görünen `#2E8B57` için ham `#074218`, görünen `#6B2E2E`
  için ham `#250707`).
- `--keep-largest-component`: içe aktarma sonrası yalnızca en büyük
  uzamsal bağlantılı mesh kümesini tutar (iki dış ünite içeren klima
  taraması gibi modellerde tek ünite bırakmak için; manifestte
  `keep_largest_component: true`).
- Texture'lı modeller: toon, texture kaynağını korur (düğüm zincirinde
  `TEX_IMAGE` aynen kalır). GLB/GLTF/FBX/OBJ texture'lı içe aktarım
  yolları `builtin:texturedcube` + üretilmiş texture'lı test modelleriyle
  (GLB/FBX/OBJ) doğrulanmıştır. Toon metalik/şeffaflığı yok sayar
  (baz renk → Emission); şeffaf parçalı modellerde alpha korunmaz.

## Doğrulama

```
python tools\blender\verify_outputs.py out
```

Her `*_iso.json` için PNG varlığı/boyutu, alpha bbox tutarlılığı, pivot'un
tüm yönlerde sabitliği ve footprint elması genişliğinin
`tile_px * (W + D) / 2` (yükseklik = genişlik/2) olmasını denetler;
dominant renkleri ve opak piksel renk sayısını basar. Hata varsa
çıkış kodu 1 olur.

## Unity import ayarları

- Sprite import: Texture Type = **Sprite (2D and UI)**, Mesh Type =
  **Full Rect** (pivot kaymasını önler), Compression = None,
  Filter = Bilinear (512 canvas'ta 4x supersample var; Point yalnızca
  nihai çözünürlükte render edilirse).
- **PPU = 128** (grid cell size `(1, 0.5)` ise). Genel kural:
  `PPU = tile_px / cellSize.x`.
- **Pivot:** her sprite'a JSON'daki `pivot_norm_from_bottom_left`
  (örn. rulet: `(0.5, 0.435)`) custom pivot olarak atanır.
- 2×2 (veya daha büyük) eşya tek Tilemap tile'ı olamaz: her eşya ayrı
  `SpriteRenderer` ile **footprint merkezinin** izometrik dünya
  konumuna yerleştirilir, doluluk grid verisinde tutulur. Yön
  değişince sprite dosyası değişir, doluluk dikdörtgende W↔D takas edilir.
- **Sorting:** eşyalar ve karakterler aynı Sorting Layer'da;
  Transparency Sort Axis = Y (varsayılan sıralama izometrikte doğru
  çalışır) veya elle `sortingOrder ∝ (gridX + gridY) * 10`.
  Sıralama sprite merkezinden değil footprint hücresinden gelmelidir.

## Süreler / sınırlar

- Blender başlangıcı + ilk EEVEE derlemesi baskındır; sonraki
  render'lar ucuzdur (toon yön başına ~1-2.5 sn, Freestyle dahil).
  Batch tek oturumda koştuğu için bu maliyet eşya başına amorti edilir.
- Freestyle ara sıra kısa fazladan çentikler bırakabilir; renklerde
  ±1 LSB (TAA) dalgalanması olabilir — pratikte iki ton olarak okunur.
- Canvas'a sığmayan footprint'lerde uyarı basılır: `--size` büyütün
  (tile-px sabit tutulur, pivot doğruluğu bozulmaz).

# normalize_sprite.py (M12): nesne sprite'ını ızgaraya oturtma

Ham, tek nesneli görseli (düz #E6E6E6, düz yeşil ya da şeffaf arka plan) oyuna girmeden önce
**boyut, ayak izi, pivot ve PPU** açısından ızgaraya oturtur; kurala uymayanı reddeder.
`process_delivery.py`'ye dokunmaz; onun `key_out_bg`, `flood_from_edges`, `alpha_bbox`,
`safe_extract`, `load_font` fonksiyonlarını `importlib` ile içe aktarır.

## Gereksinimler

Python 3.11+, Pillow, numpy (pytest isteğe bağlı). Global kurulum yerine sanal ortam önerilir:

```
python -m venv .venv_art
.venv_art\Scripts\python -m pip install pillow numpy pytest
```

## Kullanım

```
python -I tools/art/normalize_sprite.py --in <klasör|zip> --manifest <objects.json> --out <çıktı klasörü>
    [--bg auto|e6e6e6|green|transparent] [--code-scale none|legacy]
    [--merge-pivots <mevcut pivots.json>] [--rule KEY=VALUE ...] [--strict] [--check-only] [--no-sheet]
    [--report-md <yol.md>]
python -I tools/art/test_normalize_sprite.py          # birim testleri
```

`--rule` bir `DEFAULT_RULES` sayısını yalnız o koşu için değiştirir, tekrarlanabilir (ör. `--rule floor_width_fill=0.70 --rule pivot_depth=0.5`); manifestin `defaults` değerini ezer, nesne bazındaki değeri ezmez (`legacy_code_scale` ve `bg_flat_fraction` değiştirilemez). Kullanılan değerler `report.json` içindedir.

`--report-md docs/qa/art_gate_<ad>.md` kalite kapısı raporunu Markdown olarak da yazar: üstte sayılar, onay durumu ve kural parametreleri, altta her girdi dosyası için tek satır (`| dosya | sonuç | boyut | ayak izi | pivot | nedenler |`). Dosya varsa üzerine yazılır; zaman damgası ve yerel yol içermez. `--check-only` ile birlikte verilirse yalnız bu rapor yazılır.

Çıkış kodu: `0` hepsi geçti, `1` en az bir RED (ya da `--strict` ile uyarı), `2` manifest/girdi/kural/rapor yolu hatası.
ZIP girdisi `safe_extract` ile güvenli açılır (yalnız görüntü dosyaları, yol kaçışı reddedilir).

Manifesti elle yazmak yerine katalogdan üret: `python -I tools/art/export_normalize_manifest.py --out references/out/m12/objects.json` (`ItemCatalogDefaults.cs` içindeki `width`/`height` + `spriteStem` ve diskteki `itm_*.png`; yalnız stdlib; `itm_chandelier_*` için `allow_translucent` yazar; yol bayrakları `--catalog`, `--items-dir`).
Çıkış kodu: `0` tamam, `1` kökü kataloğa eşlenmeyen dosya var (listelenir, manifest yazılmaz), `2` katalog/klasör okunamadı. Test: `python -I tools/art/test_export_normalize_manifest.py`.
Üretilen manifesti `normalize_sprite.py --check-only` ile denerken `--in`'e yalnız `itm_*.png` dosyalarını (geçici bir klasöre kopyalayarak) ver: `Items` klasöründe `itm_` olmayan dosyalar da var ve `bad_name` ile düşer.

Çıktı klasörü:

| Dosya | İçerik |
| --- | --- |
| `<id>.png` | normalize sprite (512x512 RGBA); yalnız PASS/WARN olanlar |
| `normalized_manifest.json` | nesne başına nihai boyut, bbox, ölçek, pivot (0-1 ve piksel), onay bloğu |
| `pivots.json` | `{id: [x, y]}` (Unity normalize, sol-alt kökenli; `ItemSpriteImportPostprocessor` biçimi). `--merge-pivots` ile mevcut dosya okunup **bozulmadan** birleştirilir (yalnız yeniden işlenen kimlikler güncellenir) |
| `report.json` | sayılar, kural parametreleri, ölçek formülü, nesne başına ret/uyarı nedenleri |
| `contact_sheet.png` | sol: ham görsel; sağ: sprite 1:1 ayak izi elması üstünde (mavi kontur = elmas, kırmızı artı = çapa/pivot); RED olanlar nedeniyle |
| `rejected/` | RED dosyanın kopyası + `<id>.reasons.txt` (her çalıştırmada sıfırdan yazılır) |

Çıktılar bayt bayt tekrarlanabilirdir (zaman damgası yok, sabit PNG sıkıştırması).

## Manifest şeması (JSON)

```json
{
  "schema": 1,
  "approval_status": "PENDING_ART_DIRECTOR_APPROVAL",
  "defaults": { "category": "floor_object", "pivot_depth": 0.75,
                "name_pattern": "^itm_[a-z0-9_]+_a\\.png$" },
  "objects": {
    "itm_slot_machine_standard_a": { "footprint": [1, 1] },
    "itm_bar_counter_standard_a":  { "footprint": [2, 1] },
    "itm_chandelier_standard_a":   { "footprint": [1, 1], "allow_translucent": true },
    "itm_wall_painting_standard_a": { "footprint": [1, 1], "category": "wall_object" }
  }
}
```

Nesne alanları: `footprint` **[W, D]** hücre (1..8 tamsayı, zorunlu); `category` `floor_object` (varsayılan)
ya da `wall_object` (W = duvar boyunca hücre, D yok sayılır); `pivot_depth` 0..1; `height_class`
`auto|low|tall`; `max_width_wu` / `max_height_wu` (kutuyu nesne bazında ezer); `allow_multi`;
`allow_translucent`. Bilinmeyen anahtar ya da geçersiz değer `ManifestError` (çıkış kodu 2).
Dosya adı (uzantısız) = manifest kimliği. Tam örnek: `tools/art/normalize_manifest.example.json`.

## Geometri ve formüller

Hücre elması 128x64 px (PPU 128; `BuildIsometricGridMath`). W x D ayak izi elması **(W+D)*64 px genişlik,
(W+D)*32 px yükseklik**, çapa = merkezi; çapadan alt köşeye (W+D)*16 px.

Floor nesnesi:

```
w_cap  = (W+D) * 64 * 0.80                      (elmas genişliğinin %80'i)
h_cap  = low:  0.35 * (W+D) wu * 128            (1x1 0,70 / 2x1 1,05 / 2x2 1,40 wu)
         tall: (1,20 + 0,20 * (W+D-2)) wu * 128 (1x1 1,20 / 2x1 1,40 / 2x2 1,60 wu)
         sınıf: manifest ya da auto (alfa bbox yükseklik/genişlik >= 1,30 ise tall)
scale  = min(w_cap / bbox_w, h_cap / bbox_h)    (oran korunur, LANCZOS)
```

`--code-scale legacy`: oyun `ItemPlacementView` 1,0 (1x1) / 1,38 (2x2) / 1,70 (2x1, 1x2) ile ek
çarpıyorsa kutular bu değere bölünür (M13 ölçekleri tek değere indirirse `none` kalır, bu varsayılandır).

Pivot (floor): x = bbox merkezi; alfa'nın **son opak satırının alt kenarı çapanın `pivot_depth * (W+D) * 16` px
altındadır** (1x1 için 24 px). Pivot ölçülen çıktı bbox'ından hesaplanır:
`pivot_y = (512 - (taban_kenarı - derinlik)) / 512`. Wall nesnesi: `w_cap = W*64*0,90`, `h_cap = 0,70 wu`,
pivot = bbox merkezi.

Tuval: **sabit 512x512 RGBA**. Gerekçe: mevcut 125 `itm_*` ile aynı sözleşme (importer, `pivots.json`,
FullRect); pivot normalize olduğundan tuval boyutu oyun tarafını etkilemez. En büyük kutu (2x2 tall) 205 px,
yani tuval cömert; `256` yeterli olurdu ama mevcut varlıklarla karışmasın diye değiştirilmedi. Floor
nesnesinin tabanı tuval altından 64 px içeridedir.

## Kalite kapısı (RED = FAIL, çıktıya yazılmaz)

| Kod | Düzey | Koşul |
| --- | --- | --- |
| `bg_not_flat` / `bg_mismatch` | FAIL | kenar şeridinin %70'inden azı medyana yakın (gradyan/doku); `--bg` zorlaması tutmuyor |
| `bg_not_cleared` / `empty` | FAIL | kenar şeridinin >%50'si opak, bbox >%95 kapsama; ya da neredeyse hiç opak piksel yok |
| `cut_off` | FAIL | opak piksel görüntü kenarına değiyor (nesne kesik) |
| `multiple_objects` | FAIL | ana nesnenin >=%8'i büyüklüğünde ikinci ayrık bileşen (`allow_multi` ile izin) |
| `halo` | FAIL / WARN | kenar halkası arka plan rengine yakın ve nesne içinden belirgin farklı (FAIL >=%50, WARN >=%30) |
| `source_too_small` | FAIL | kısa kenar < 512 px |
| `extreme_scale` | FAIL | nesne ayak izi kutusuna sığmak için x2'den fazla büyütülmeli |
| `translucent` | FAIL | iç bölgede yarı saydam piksel >%15 (pişmiş gölge/cam; `allow_translucent`) |
| `canvas_overflow` | FAIL | ölçekli nesne tuvale sığmıyor |
| `not_in_manifest`, `bad_name`, `unreadable` | FAIL | ayak izi bilinmiyor / ad deseni / dosya bozuk |
| `shadow_suspect`, `aspect_mismatch`, `small_parts` | WARN | taban satırlarında yumuşak gri; nesne kutuya göre çok ince; küçük ayrık parçalar |

Yeşil arka planda kenar bandında yeşil taşma (spill) otomatik giderilir (G kanalı `max(R,B)`'ye kırpılır).
Yeşil yapraklı nesneler için yeşil arka plan **önerilmez** (#E6E6E6 kullan). Alfa 128 eşiğinde ikiliye
çevrilir (cam için `allow_translucent` alfa'yı korur); küçültme sırasında kenarlar doğal yumuşar.

## ONAY BEKLEYEN VARSAYILANLAR (Art Director)

Aşağıdakiler ölçüm + VISUAL_TARGET §2/§4'ten türetilmiş **varsayılanlardır, onaylı değildir**. Konsol çıktısı,
`report.json` ve `normalized_manifest.json` (`approval`) bunları her çalıştırmada işaretler:

- `floor_width_fill` 0,80 ve yükseklik kutuları (low 0,35·(W+D) wu; tall 1,20 + 0,20·(W+D-2) wu)
- `pivot_depth` 0,75 ((W+D)·16 px'in %75'i; mevcut medyan ≈ %44)
- `wall_width_fill` 0,90 / `wall_height_wu` 0,70, `bottom_margin_px` 64, `canvas` 512

Değerler `DEFAULT_RULES` içinde tek yerdedir; manifestte nesne bazında (`pivot_depth`, `max_*_wu`) ezilebilir.

## process_delivery.py ile ortak modül değerlendirmesi

Ortak fonksiyonları `art_common.py`'ye taşımak yapılmadı: `test_process_delivery.py` mevcut aracı dosya yoluyla
yüklüyor, taşıma testleri ve P-manifest akışını riske atar. Şimdilik import ile yeniden kullanım; bağımlılık
yönü tek yönlüdür (`normalize_sprite` -> `process_delivery`). `process_delivery.py` yeniden adlandırılır ya da
`key_out_bg`/`safe_extract` imzaları değişirse bu araç testlerle (keying/zip) hemen kırılır.

## Bilinen sınırlar

- Duvar nesnesi için duvar düzlemine kesme (skew) yapılmaz; görsel zaten uygun açıyla üretilmelidir.
- Gölge ve halo tespiti sezgiseldir; gerçek Nano Banana teslimleriyle eşikler (`DEFAULT_RULES`) ayarlanmalıdır.
- Ayak izi tek kaynaktan (Item SO / `ItemCatalogDefaults.cs`) okunmaz; manifest elle ya da dışa aktarımla verilir.

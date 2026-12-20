# House Edge — Arayüz Tasarım İlkeleri (iskelet)

> **Durum:** İSKELET, 2026-12-20. İlkeler henüz **belirlenmedi**; bu dosya proje sahibiyle birlikte doldurulacak. Karar: `docs/DECISIONS.md` D-30 F; modül: `docs/MODULES.md` M14 (üretim) ve M10 (uygulama). Kaynak bulgu: `docs/qa/PLAYTEST_NOTES_r19.md` PT19-06 ("Çoğu kırpılmış, AI üretimi arayüzde ikonlar yerinden kaymış; Claude'a bırakılmadan, ekibin ihtiyacına göre ortak bir tasarım prensibinde buluşulup hepsinin ona göre yeniden yapılması isteniyor").
>
> **Güncelleme (2026-12-20, D-30 Ek 2):** Arayüz **tonu A** onaylandı (Bölüm 0). Proje sahibi daha önce üretilen arayüzleri beğenmediğini belirtti; bu yüzden ek kural: **toplu üretimden önce tek bir örnek sayfa hazırlanır ve proje sahibi onaylamadan hiçbir ekran toplu yeniden üretilmez** (Bölüm 0.2).
>
> **Kural:** Bu dosyadaki ilkeler onaylanmadan hiçbir arayüz görseli (ikon, çerçeve, düğme, panel parçası) üretilmez ya da yeniden üretilmez. Üretim, onaylı ilkelere göre yapılır ve otomatik kontrolden (boyut, alfa kenarı, palet; M12 kapısı) geçer.

## 0. Onaylanan ton (D-30 Ek 2, 2026-12-20)

### 0.1 Ton A — parlak, sade, okunaklı sosyal oyun stili

Referanslar: CarTown, CityVille, Game Dev Tycoon. Somut yön:

- iri, yuvarlak köşeli, renkli düğmeler;
- büyük, okunaklı ikonlar;
- üstte sayaçlar (HUD), altta kategori çubuğu;
- pencerelerde **tek belirgin renkli ana buton** (diğer eylemler sönük);
- parlak ve sade; mekânın dönem diline (1980'ler liman kumarhanesi) bağlı karanlık/neon bir panel dili değil.

Bu, Bölüm 2'deki **2.1/3 (mekânla aynı dil mi, ayrı sade panel mi)** ve **2.2/4 (köşe dili)** sorularının yönünü yanıtlar (aşağıda işaretli). Ölçülebilir değerler (hex, px, 9-slice kenarları, ikon tuvali, yazı ölçeği) **hâlâ doldurulacaktır** (Bölüm 3) ve M14 Kapı 1'inde onaylanır; ton, ilkelerin yerini tutmaz.

### 0.2 Örnek sayfa kuralı

İlkeler yazıldıktan sonra, toplu üretimden önce **tek bir örnek sayfa** hazırlanır: düğme (ana/ikincil/pasif), panel çerçevesi, HUD çubuğu ve ikon örnekleri. **Proje sahibi onaylamadan hiçbir ekran toplu yeniden üretilmez** (M14 insan kapısı 1; `docs/MODULES.md`).

## 1. Süreç

1. **Referans toplama** (proje sahibi, şimdi başlayabilir): beğendiğiniz oyun/uygulama arayüzü ekran görüntüleri; her birinin yanına "neyi beğendim" notu (bkz. Bölüm 2.1).
2. **Soruların yanıtlanması** (Bölüm 2): somut seçimler.
3. **İlkelerin yazılması** (Bölüm 3'ün doldurulması): her ilke ölçülebilir kural olarak yazılır (piksel, hex, oran). **Örnek sayfa** (Bölüm 0.2) hazırlanır. **Proje sahibi kapısı 1: ilkeler ve örnek sayfa onayı.**
4. **Üretim** (M14): ikon seti, çerçeve ailesi, prefab parça kütüphanesi; eski görsellerin yerine geçmesi.
5. **Uygulama ve doğrulama** (M10): 1920×1080 ve 1280×720'de ekran ekran; **proje sahibi kapısı 2: elle gezme ve onay.**

## 2. Proje sahibine sorular

Her soruya mümkünse bir referans görseli ya da somut örnek eşlik etsin. "Bilmiyorum / referansa bakıp seçerim" geçerli bir yanıttır; bu durumda seçenekler yan yana kare olarak gösterilir.

### 2.1 Referans oyunlar ve arayüzler
1. *(Kısmen yanıtlandı: CarTown, CityVille, Game Dev Tycoon; hangi ekranlarının örnek alınacağı örnek sayfa aşamasında netleşir.)* En çok sevdiğiniz 3–5 oyun/arayüz hangileri? (Tycoon/yönetim oyunları dahil: Game Dev Tycoon, Two Point Hospital, Papers, Please, Reigns MASTER'da referans; CarTown / Baking Life tarzı Facebook oyunları mekân tarafında referans.) Hangi ekranlarını (HUD, envanter/katalog, rapor, kart) örnek alalım?
2. Bunlardan **kaçınmak** istediğiniz bir arayüz var mı (örn. "çok karışık", "çok çocuksu")?
3. Arayüz mekânın görsel diliyle (1980'ler liman kumarhanesi, neon, sarı ampul) aynı mı konuşmalı, yoksa mekândan ayrı, sade bir "yönetim paneli" mi olmalı?
   - **Yanıtlandı (ton A):** mekândan ayrı, parlak ve sade sosyal oyun arayüzü (CarTown/CityVille/Game Dev Tycoon). Mekân renk dilinin (basamağa göre sarı/mor/altın) arayüz vurgularında kullanılıp kullanılmayacağı Soru 8'de kalır.

### 2.2 Köşe ve kontur dili
4. Köşeler: keskin, hafif yuvarlak, tam yuvarlak (hap/çip)? Bugünkü çerçeveler ve düğmeler için hangisi doğru?
   - **Yanıtlandı (ton A):** iri, yuvarlak köşeli düğmeler; çerçevelerde yarıçap değeri Bölüm 3'te ölçülebilir değerle yazılır.
5. Kontur: kontursuz düz dolgu, ince kontur, kalın "çizgi film" kontur? Gölge: yok / sert alt gölge / yumuşak?
6. Derinlik: tamamen düz mü, hafif kabartma (gloss/gradient) mu? (Bugün Kenney paketlerinden `button_*_flat`, `_gloss`, `_gradient`, `_depth_flat` varyantları bir arada duruyor.)

### 2.3 Renk
7. Ana renk ve vurgu rengi? (Bugün: sarı/altın düğmeler, krem paneller, koyu mavi arka plan.) Tek vurgu mu, durum renkleri de mi (başarı/uyarı/tehlike)?
8. Dönem/mekân basamağına göre arayüz rengi değişsin mi (1. basamak sarı, 2. mor neon, 3. altın-kırmızı; MASTER'daki renk dili), yoksa arayüz sabit mi kalsın?
9. Karanlık/açık panel tercihi? Erişilebilirlik için asgari kontrast hedefi (öneri: WCAG AA, 4,5:1 metin)?

### 2.4 İkon stili
10. İkon stili: dolu siluet (game-icons tarzı), çizgi (outline), renkli çip/rozet içinde mi? Tüm ikonlar tek stilde mi?
11. İkon kaynağı: lisanslı hazır set mi (game-icons.net CC BY 3.0 — projede 32 ikon zaten kullanılıyor; Iconify'dan MIT/Apache/CC0 bir set; Kenney UI CC0), yoksa yapay zekâ üretimi mi? Tek set/tek yazar tutarlılığı mı, kapsam genişliği mi öncelik? (`docs/ASSET_SOURCES.md`)
12. Gerekli ikon listesi bu dosyanın Bölüm 5'te toplanacak; eksik/fazla var mı?
13. Renk: tek renk (tint edilebilir) mi, çok renkli mi?

### 2.5 Yazı tipi
14. Başlık: Limelight (mevcut, 80'ler hissi, OFL) kalsın mı? Gövde: Barlow (mevcut: Regular/SemiBold/Bold) kalsın mı? (D-17: ücretsiz, OFL, 1280×720'de okunur.)
15. Sayılar (nakit, ısı, itibar) için ayrı bir "sayaç" yazısı (tabular/monospace) ister misiniz?
16. Asgari yazı boyutu (öneri: 1280×720'de gövde ≥ 14 px eşdeğeri)?

### 2.6 Çerçeve ailesi ve boşluk
17. Panel çerçevesi tek bir aile mi olsun (aynı 9-slice, aynı köşe), yoksa HUD/panel/kart/modal için ayrı mı? Kaç aile (öneri: en çok 3)?
18. Boşluk ölçeği (spacing): öneri 4/8/16/24 px kademesi; ikon–metin aralığı, panel iç boşluğu. Uygun mu?
19. Yoğunluk: PLAN paneli bugün sekmeli ve yoğun (r19 karesi: 6 sekme, çipler, katalog kartları). Daha sade (az sekme, büyük kart) mı, yoğun mu tercih?
20. Durum geri bildirimi: pasif düğme gri + neden metni (D-30 D "Geceyi Aç" kuralı) gibi durumların (pasif, basılı, hover, odak) görünümü ortak olsun mu?

## 3. İlkeler (doldurulacak)

Her satır onaydan sonra ölçülebilir değerle yazılır; "karar bekliyor" yazan hücreler boştur.

| Alan | İlke | Değer |
| --- | --- | --- |
| Çerçeve / 9-slice | Aile sayısı, kenar (border) değerleri, köşe yarıçapı | karar bekliyor |
| Düğme | Boyut kademeleri (S/M/L), durumlar (normal/hover/basılı/pasif/odak) | karar bekliyor |
| İkon | Tuval boyutu(ları), güvenli alan/dolgu oranı, stil, renk modeli | karar bekliyor |
| İkon ızgarası | Hücre boyutu (örn. 32/48/64), hizalama (taban çizgisi/merkez) | karar bekliyor |
| Renk | Ana, vurgu, durum renkleri (hex), metin/zemin kontrastı | karar bekliyor |
| Yazı | Başlık/gövde/sayaç aileleri, ölçek (px), satır aralığı | karar bekliyor |
| Boşluk | Spacing kademeleri, panel iç boşluğu, ikon–metin aralığı | karar bekliyor |
| Yerleşim | HUD bölgeleri, 1920×1080 ↔ 1280×720 ölçekleme (D-17), kırpılmama kuralı | karar bekliyor |
| Hareket | Tween süreleri (M11a), "Reduce Motion" davranışı | karar bekliyor |

## 4. Mevcut kod/sözleşme sabitleri (değişmeyenler)

- Referans çözünürlük **1920×1080**, **1280×720'ye kadar** ölçeklenir ve kullanılabilir kalır (D-17).
- Mekân sahnesinde sağdaki PLAN paneli: genişlik 560 px, sağ boşluk 16 px; kamera, içeriği sol 20 px ile panelden 16 px solundaki güvenli alana sığdırır (`Scripts/Simulation/VenueLayoutDefaults.cs`, `PanelWidthPx` vb.). Ana HUD kapsülü yüksekliği 102 px, alt çubuk 984 px'te biter.
- Oyun içi metin dili İngilizcedir (D-18).
- Mevcut yazı tipi asset'leri: `Assets/_Project/Art/Fonts/` (Barlow Regular/SemiBold/Bold, Limelight Regular; TMP SDF).
- Kullanılan ikon kaynakları ve atıflar: `CREDITS.md` (Kenney UI Pack CC0; game-icons.net ikonları Lorc, Delapouite, Carl Olsen, Andy Meneely, Sbed — CC BY 3.0).

## 5. Mevcut arayüz görselleri envanteri

Yöntem: `Assets/_Project` altındaki PNG dosyalarının başlıkları (genişlik × yükseklik) ve dosya boyutları okundu (2026-12-20, ana klasör salt-okunur; Python standart kütüphanesi, Pillow gerekmedi). "Farklı boyut" aynı grupta kaç ayrı (genişlik, yükseklik) çifti olduğunu gösterir. Grup adları dosya ön ekidir; bazı gruplar (örn. `ui_tbl_*`, `ui_shell_*`, `ui_slot_*`, `ui_roulette_*`, `ui_timing_*`) D-29 ile kalkan oyuncu mini oyunlarına/sokağa ait olabilir (M01 temizlik listesi); yeniden üretim kapsamı M14 spesifikasyonunda ayrıştırılır.

### 5.1 Arayüz klasörleri

| Klasör / grup | Dosya | Genişlik | Yükseklik | Boyut (KB) | Farklı boyut |
| --- | --- | --- | --- | --- | --- |
| `Art/UI` (Kenney UI Pack alt kümesi) | 20 | 16–192 | 16–96 | 0–1 | 9 |
| `Art/UI/Extra` | 7 | 34–192 | 4–64 | 0 | 5 |
| `Art/KenneyUI` (Original/Grey, Red, Yellow) | 14 (7 + alt klasörler) | 128–384 | 120–128 | 0–4 | 3 |
| `Art/Icons` (game-icons, 256 px'e yeniden boyutlandı) | 32 | 256 | 256 | 2–17 | 1 |
| `Art/Cards` (iskambil; D-29 ile gereksiz olabilir) | 56 | 64–256 | 64–360 | 0–93 | 2 |

### 5.2 `Art/Generated` içindeki UI/ikon aileleri

| Ön ek | Dosya | Genişlik | Yükseklik | Boyut (KB) | Farklı boyut |
| --- | --- | --- | --- | --- | --- |
| `icon_*` (olay/oyun ikonları) | 27 | 68–128 | 68–128 | 1–25 | 2 |
| `ui_g_*` (oyun UI parçaları) | 19 | 64–128 | 64–128 | 0–10 | 3 |
| `ui_icon_*` | 3 | 64 | 64 | 4–6 | 1 |
| `ui_rp3_*` | 34 | 128–256 | 112–256 | 1–81 | 3 |
| `ui_rep_*` (itibar/rapor) | 11 | 128–256 | 128–256 | 14–76 | 2 |
| `ui_ms_*` (madalya) | 4 | 128 | 128 | 20–23 | 1 |
| `ui_plan_*` (PLAN paneli) | 17 | 48–1024 | 48–768 | 0–1120 | 8 |
| `ui_staff_*` | 21 | 64–1024 | 64–640 | 4–440 | 2 |
| `ui_decision_*` | 7 | 64–512 | 64–512 | 5–225 | 2 |
| `ui_button_*` | 4 | 1024 | 263 | 2–219 | 1 |
| `ui_panel_*` | 2 | 1024 | 702 | 46–551 | 1 |
| `ui_pin_*` (harita) | 5 | 128–192 | 64–160 | 0–1 | 2 |
| `ui_glow_*` | 2 | 256–300 | 256–1080 | 11–12 | 2 |
| `ui_newspaper_*`, `ui_phone_*` | 6 + 1 | 1152–1200 | 800–1536 | 572–2466 | 2 + 1 |
| `ui_settings_*` | 3 | 480 | 270 | 218–257 | 1 |
| `ui_tbl_*` (masa/mini oyun; M01 listesinde olabilir) | 31 | 48–1180 | 48–800 | 0–1341 | 15 |
| `ui_shell_*`, `ui_slot_*`, `ui_roulette_*`, `ui_timing_*` (mini oyun; M01 listesinde olabilir) | 9 + 2 + 2 + 1 | 256–1536 | 256–1300 | 18–1174 | 3 + 2 + 2 + 1 |
| Diğer `ui_*` (`ui_build`, `ui_card`, `ui_pill`, `ui_table`, `ui_vignette`, `ui_char`) | 1 + 1 + 1 + 1 + 1 + 3 | 360–1080 | 56–1024 | 1–971 | — |
| `Prefabs/UI/` | 20 prefab | — | — | — | — |

### 5.3 Tutarsızlıkların sayılarla özeti

- **İkon benzeri küçük görseller beş ayrı ailede ve çok sayıda farklı boyutta:** `Art/Icons` 256×256 (32), `Generated/icon_*` 68–128 px (27, 2 boyut), `ui_g_*` 64–128 px (19, 3 boyut), `ui_rp3_*` 112–256 px (34, 3 boyut), `ui_icon_*` 64×64 (3). Tek bir ikon ızgarası yok; kaynaklar 64, 68–128, 112–256 ve 256 px'e dağılıyor.
- **Çerçeve/panel parçaları üç farklı kaynaktan:** Kenney Pack (`Art/UI`, `Art/KenneyUI`: 128×128 ve 384×128 çerçeveler), `ui_panel_*` ve `ui_button_*` (1024 px genişlikte yapay zekâ üretimi), `ui_plan_*` (8 farklı boyut, 48–1024 px). 9-slice kenar değerleri ortak bir kurala bağlı değil.
- **Ölçek farkı büyük:** aynı `Art/Generated` ön eklerinde 48 px ile 1920 px aynı klasörde; kırpılma ve kayma riskinin kaynağı, görsellerin hedef boyuta değil kaynak tuvale göre üretilmiş olması.
- **Dosya boyutu:** UI dosyaları 0 KB ile 2,5 MB arasında (gazete 2,4 MB); yapay zekâ üretimi `ui_button_*` dosyaları 219 KB'a, Kenney çerçeveleri ise 0–4 KB'a kadar.

(Bu tablo ham envanterdir; hangi dosyaların silineceği, saklanacağı ve yeniden üretileceği M14 spesifikasyonunda karara bağlanır.)

## 6. İkon kaynak adayları (`docs/ASSET_SOURCES.md`)

| Kaynak | Lisans | Not |
| --- | --- | --- |
| game-icons.net | CC BY 3.0 (yazar bazlı atıf) | Projede 32 ikon var; SVG (GitHub deposu) tek yazar filtresiyle stil tutarlılığı sağlanabilir; atıf `CREDITS.md`'ye zorunlu |
| Iconify | Set bazlı (MIT/Apache/CC0 filtrelenir) | Kapsam geniş, otomasyonu kolay; set içi stil tutarlıdır; SVG → PNG dönüştürme gerekir |
| Kenney UI | CC0 | Çerçeve/düğme için uygun; atıf gerekmez |
| Yapay zekâ üretimi (Nano Banana) | Üretim aracı koşulları | Yalnız ilkeler onaylandıktan sonra ve ilke ölçülerine göre; tek başına stil kaynağı olarak bırakılmaz |

## 7. Onay kontrol listesi (kapı 1)

- [x] Ton seçildi: A (Bölüm 0; 2026-12-20).
- [ ] Bölüm 2'deki sorular yanıtlandı (referans görselleriyle); 2.1/3 ve 2.2/4 ton A ile yanıtlandı, kalanlar açık.
- [ ] Örnek sayfa (düğme, panel çerçevesi, HUD çubuğu, ikon örnekleri) hazırlandı ve onaylandı; onaylanmadan toplu üretim yok.
- [ ] Bölüm 3 tablosu ölçülebilir değerlerle dolduruldu.
- [ ] İkon kaynağı (set/üretim) ve lisans/atıf politikası seçildi.
- [ ] Gerekli ikon listesi (Bölüm 5 envanterinden çıkarılarak) onaylandı.
- [ ] Proje sahibi "bu benim arayüz dilim" dedi (tarih/commit buraya yazılır).

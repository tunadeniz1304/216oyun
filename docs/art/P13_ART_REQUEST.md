# P13 — Sanat Revizyon + Yeni Tema Kitleri İstek Paketi

> Tarih: 18 Aralık 2026 · Yalnız sanat istek paketi dokümanı; kod/asset entegrasyonu yapılmadı, Unity kullanılmadı, commit/push yok.
> Dağıtım paketi (staging): `references/out/packages/P13_paket/` (`OKUBENI.txt` + `P13_art/{README.txt, prompts.txt, refs/}`)
> Zip: `references/out/packages/P13_teslim_paketi.zip` + masaüstü kopyası `C:\Users\tuna9\Desktop\P13_teslim_paketi.zip` (gitignore'lu, commit edilmez).
> Masaüstü kısa liste: `C:\Users\tuna9\Desktop\P13_ISTEK_LISTESI.txt`.
> Teslim adı: `P13_teslim.zip` (25 istek / 25 dosya; dosya adları `prompts.txt` ile birebir).

## Kapsam

r18 sanat yönetimi değerlendirmesi (`qa18/roles/art_director_r18.md`, ART18-01…15), görsel kapı (`qa18/visual_gate_r18.md`), `docs/qa/VISUAL_AUDIT_2026-12-17.md` ve entegrasyon sonrası açık kalan revizyonlar kapsamında **P13 sanat istek paketi**. Görsel yön: P12 STYLE BLOCK (P10 batch1 + r17/ahmet el çizimi cartoon; düz renk + TEK sert cel gölge + koyu `#29202B` kontur). Toplam **25 istek / 25 dosya** (19 zorunlu + 6 opsiyonel: P13-R02 rapor çerçevesi + P13-R03…R07 5 harita pini) 6 öncelik grubunda. Her istekte ID, sıra, dosya adı, oran/boyut/şeffaflık, hedef ekran/bulgu, referans görseller, kompozisyon/güvenli alan, stil notu, ana + yedek İngilizce Nano Banana 3 promptu (devralınan 01-05 bloklarında tek prompt — P11_P12_revizyon'daki haliyle aynen), negatif unsurlar ve QC kabul kriteri vardır.

## Önceki paketlerle ilişki

- **P11A/B/C ve P12'nin kabul edilen diğer maddeleri tekrar istenmez.** P10 batch1, P11A/B/C, P12 ve P11_P12_revizyon'da kabul edilen dosyalar bu pakette yoktur; ilgili olanlar yalnız referanstır.
- **Devralınan 5 revizyon (ART-REV-01…05):** P11_P12_revizyon/prompts.txt'teki bloklar **metinleri değiştirilmeden aynen** P13'ün 1. grubuna taşındı; refs aynı adlarla kopyalandı. Bunlar önceki teslimde reddedilen/eksik oldukları için P13 ile istenir:
  - `necmi_emotion_pleased.jpg`, `necmi_emotion_neutral.jpg`, `necmi_emotion_angry.jpg` — P12'de teslim edilen 3 portre mevcut `chr_kara_necmi_portrait_*` karakteriyle uyuşmadığı ve nötr portre alttan kesik olduğu için entegre edilmedi; hedef ad/oran/düz `#E6E6E6` zemin P10/P12 sözleşmesiyle aynı.
  - `ui_plan_theme_card_automatic_a.png`, `ui_plan_theme_card_vegas_a.png` — P12'de 3 tema kartı (Coffeehouse, Neon Club, Palace Luxury) entegre edildi; Automatic (ThemeKind.None varsayılanı; PLAN dekor tema düğmesinin varsayılanı) ve Retro Las Vegas (Tier 2, Tourist) kartlarının illüstrasyonu hiç üretilmediği için prosedürel palet önizlemesi kalıyordu.
- **P13-A (ART18-01):** Mevcut `rom_wall_{left,right}_t{2,3}_{damaged,painted,solid}_a.png` (1024×1024 RGBA, 12 dosya) T1'in hasarlı sıva/tuğla diliyle kirlendiği için T2 Neon Club ve T3 Palace Luxury tema-özel setlerine revize edilir (aynı adlar; sol/sağ aynı setin simetriği; damaged→painted→solid okunur ilerleme).
  - **bgd_theme_wall_neonclub.png / bgd_theme_wall_palace.png (1920×1080 RGB) incelendi:** mevcut halleri tema paletiyle uyumlu ve hasarsız yüzeylere sahip (Neon Club: koyu plum duvar + magenta neon hat + mor karo zemin; Palace: bordo-altın boiserie panelli duvar + mermer zemin). Revizyon gerekmiyor; P13-A için palet/atmosfer referansıdır. T2'deki lila pus `fx_venue_light_pulse`/overlay yoğunluğu (kod) konusudur.
- **P13-E (ART18-10):** T3 bar odasında P11C `itm_bar_shelf_bottles_a` artık görünür; ancak önündeki krem/salmon `itm_bar_counter_palace_a` (512×512 RGBA) saray paletine yabancıdır. Bordo kadife/altın/koyu ceviz, alçak, rafı kapatmayan tezgahla revize edilir. `itm_bar_stool_luxury_a` (kırmızı kadife oturak + krom ayak) korunur; tezgah onunla uyumlu olmalıdır.
- **P13-R01 (ART18-05 / HCI18-02 sanat ayağı):** `ui_newspaper_blank_a.png` (1152×1536 RGBA) sağ sütundaki 4 boş kutu + 3. madde arkasındaki büyük boş kutu ve gövde başındaki boş drop-cap karesi kaldırılmış, 4 madde için çerçevesiz sepia ikon-madalyon/başlık yuvalarına dönüşmüş revizyon. Metin yok; drop-cap kodla basılmadığı için kaldırılır.
- **P13-R02 (ART18-04, opsiyonel):** `report_decor_frame.png` (1344×756 RGB) köşe süsleri (makbuz, yelpaze+paralar, zil, banknot+altın) tuvalin dış %12 köşe bölgesine sıkıştırılır; merkez %76 ve kenar orta bantları boşaltılır.
- **P13-R03…R07 (ART18-07, opsiyonel):** `map_pin_iso_{venue,rival,event,milestone,you}_a.png` (128×128 RGBA) renk kodlu gövde + kalın glyph ile 36-44 px görüntüde okunur hale getirilir (venue altın, rival kırmızı, event turuncu/mor, milestone yeşil, you mavi).
- **Kapsam dışı (bilinçli):** `ui_decision_card_paper_a` / ART18-09 (sorun kodun koyu multiply tint'i — `ChoicePaperUsableTint (0.185,0.255,0.375)`, `PaperBackdropTint (0.135,0.19,0.29)`; tint kaldırılınca mevcut krem kağıt + altın köşeler P12 niyetiyle doğru çalışır, sanat revizyonu istenmez), personel ikonları ART18-08 (kod ölçeği + ayrı sadeleştirme işi), olay kartı illüstrasyonları ART18-12 (P13-B), barbut masası ART18-02, sokak tabela yerleşimi ART18-03 (kod/yerleşim), gece mobilyaları ART18-11 (ayrı kit).

## İstek grupları (öncelik sırası)

| # | Grup | ID aralığı | Dosya | Hedef / bulgu | Dosya adları |
|---|---|---|---:|---|---|
| 1 | Devralınan revizyonlar (P11_P12_revizyon'dan aynen) | ART-REV-01…05 | 5 | Gece raporu (WP-14; V30, V31); PLAN tema kartı (WP-20; V09); ART18-06 | `necmi_emotion_pleased.jpg`, `necmi_emotion_neutral.jpg`, `necmi_emotion_angry.jpg`, `ui_plan_theme_card_automatic_a.png`, `ui_plan_theme_card_vegas_a.png` |
| 2 | P13-A — T2 Neon Club / T3 Palace tema duvar karo seti | P13-A01…A12 | 12 | Gece mekânı + PLAN odaları (25_tier2_night, 25b, 26_tier3_night, 26b); ART18-01 | `rom_wall_{left,right}_t2_{damaged,painted,solid}_a.png` (6), `rom_wall_{left,right}_t3_{damaged,painted,solid}_a.png` (6) |
| 3 | P13-E — T3 Palace bar tezgahı | P13-E01 | 1 | T3 bar odası (26_tier3_night, 26b/26d); ART18-10 | `itm_bar_counter_palace_a.png` |
| 4 | P13-R01 — Gazete A şablonu revizyonu | P13-R01 | 1 | Gazete modalı (20_newspaper); ART18-05; HCI18-02 | `ui_newspaper_blank_a.png` |
| 5 | P13-R02 — Rapor dekor çerçevesi güvenli alan (opsiyonel) | P13-R02 | 1 | Gece raporu (12e_report_milestones, 12d_report_wages); ART18-04 | `report_decor_frame.png` |
| 6 | P13-R03…R07 — Harita pin okunurluğu (opsiyonel) | P13-R03…R07 | 5 | Şehir haritası (08_citymap, 08b, 24); ART18-07 | `map_pin_iso_venue_a.png`, `map_pin_iso_rival_a.png`, `map_pin_iso_event_a.png`, `map_pin_iso_milestone_a.png`, `map_pin_iso_you_a.png` |

## İstek tablosu (ID / dosya / hedef)

| Sıra | ID | Dosya adı | Boyut / şeffaflık | Hedef / bulgu | Tür |
|---:|---|---|---|---|---|
| 01 | ART-REV-01 | `necmi_emotion_pleased.jpg` | 3:4 768×1024 JPEG RGB, düz #E6E6E6 | Memnun Necmi portresi; 12_report/12b/12c — WP-14; V30/V31 | Zorunlu (devralınan) |
| 02 | ART-REV-02 | `necmi_emotion_neutral.jpg` | 3:4 768×1024 JPEG RGB, düz #E6E6E6 | Nötr Necmi portresi; WP-14; V30/V31 | Zorunlu (devralınan) |
| 03 | ART-REV-03 | `necmi_emotion_angry.jpg` | 3:4 768×1024 JPEG RGB, düz #E6E6E6 | Öfkeli Necmi portresi; WP-14; V30/V31 | Zorunlu (devralınan) |
| 04 | ART-REV-04 | `ui_plan_theme_card_automatic_a.png` | 4:3 1024×768 opak PNG | PLAN tema kartı Automatic (ThemeKind.None); WP-20; V09; ART18-06 | Zorunlu (devralınan) |
| 05 | ART-REV-05 | `ui_plan_theme_card_vegas_a.png` | 4:3 1024×768 opak PNG | PLAN tema kartı Retro Las Vegas; WP-20; V09; ART18-06 | Zorunlu (devralınan) |
| 06 | P13-A01 | `rom_wall_left_t2_damaged_a.png` | 1024×1024 RGBA şeffaf | T2 Neon Club sol duvar, hasarlı; 25_tier2_night/25b; ART18-01 | Zorunlu |
| 07 | P13-A02 | `rom_wall_right_t2_damaged_a.png` | 1024×1024 RGBA şeffaf | T2 Neon Club sağ duvar, hasarlı; ART18-01 | Zorunlu |
| 08 | P13-A03 | `rom_wall_left_t2_painted_a.png` | 1024×1024 RGBA şeffaf | T2 Neon Club sol duvar, boyalı; ART18-01 | Zorunlu |
| 09 | P13-A04 | `rom_wall_right_t2_painted_a.png` | 1024×1024 RGBA şeffaf | T2 Neon Club sağ duvar, boyalı; ART18-01 | Zorunlu |
| 10 | P13-A05 | `rom_wall_left_t2_solid_a.png` | 1024×1024 RGBA şeffaf | T2 Neon Club sol duvar, sağlam; ART18-01 | Zorunlu |
| 11 | P13-A06 | `rom_wall_right_t2_solid_a.png` | 1024×1024 RGBA şeffaf | T2 Neon Club sağ duvar, sağlam; ART18-01 | Zorunlu |
| 12 | P13-A07 | `rom_wall_left_t3_damaged_a.png` | 1024×1024 RGBA şeffaf | T3 Palace Luxury sol duvar, hasarlı; 26_tier3_night/26b; ART18-01 | Zorunlu |
| 13 | P13-A08 | `rom_wall_right_t3_damaged_a.png` | 1024×1024 RGBA şeffaf | T3 Palace Luxury sağ duvar, hasarlı; ART18-01 | Zorunlu |
| 14 | P13-A09 | `rom_wall_left_t3_painted_a.png` | 1024×1024 RGBA şeffaf | T3 Palace Luxury sol duvar, boyalı; ART18-01 | Zorunlu |
| 15 | P13-A10 | `rom_wall_right_t3_painted_a.png` | 1024×1024 RGBA şeffaf | T3 Palace Luxury sağ duvar, boyalı; ART18-01 | Zorunlu |
| 16 | P13-A11 | `rom_wall_left_t3_solid_a.png` | 1024×1024 RGBA şeffaf | T3 Palace Luxury sol duvar, sağlam; ART18-01 | Zorunlu |
| 17 | P13-A12 | `rom_wall_right_t3_solid_a.png` | 1024×1024 RGBA şeffaf | T3 Palace Luxury sağ duvar, sağlam; ART18-01 | Zorunlu |
| 18 | P13-E01 | `itm_bar_counter_palace_a.png` | 512×512 RGBA şeffaf | T3 bar tezgahı; 26_tier3_night/26b/26d; ART18-10 | Zorunlu |
| 19 | P13-R01 | `ui_newspaper_blank_a.png` | 1152×1536 RGBA (dış köşeler şeffaf) | Gazete A şablonu; 20_newspaper; ART18-05; HCI18-02 | Zorunlu |
| 20 | P13-R02 | `report_decor_frame.png` | 1344×756 RGB opak | Rapor dekor çerçevesi; 12e/12d; ART18-04 | Opsiyonel |
| 21 | P13-R03 | `map_pin_iso_venue_a.png` | 128×128 RGBA şeffaf | Harita pini — mekân (altın); 08_citymap; ART18-07 | Opsiyonel |
| 22 | P13-R04 | `map_pin_iso_rival_a.png` | 128×128 RGBA şeffaf | Harita pini — rakip (kırmızı); ART18-07 | Opsiyonel |
| 23 | P13-R05 | `map_pin_iso_event_a.png` | 128×128 RGBA şeffaf | Harita pini — olay (turuncu/mor); ART18-07 | Opsiyonel |
| 24 | P13-R06 | `map_pin_iso_milestone_a.png` | 128×128 RGBA şeffaf | Harita pini — milestone (yeşil); ART18-07 | Opsiyonel |
| 25 | P13-R07 | `map_pin_iso_you_a.png` | 128×128 RGBA şeffaf | Harita pini — sen (mavi); ART18-07 | Opsiyonel |

## Kod anahtarları ve metin kuralı

- **Kodda doğrulanan anahtarlar (salt okuma):**
  - Duvarlar: `RoomTileSet.WallFileName` → `rom_wall_{left,right}_t{tier}_{damaged,painted,solid}_a`; `Assets/_Project/Art/Generated/Items/` altında 1024×1024 RGBA, PPU 128; `VenueRoomRenderer` sol/sağ duvar parçalarını `wallLeft/wallRight` dizisinden seçer (solda içerik ~688 px, sağda ~449 px referans sabitleri).
  - T3 bar: `VenueLayoutDefaults.Tier3BarCounterSprite = "itm_bar_counter_palace_a"` (2×1 karo, ölçek 2.00), `Tier3BarStoolSprite = "itm_bar_stool_luxury_a"` (ölçek 1.75); `VenueDecorPlanner.BarShelfSpriteKey = "itm_bar_shelf_bottles_a"` (2,0; ölçek 0.86). Mevcut `itm_bar_counter_palace_a.png` 512×512 RGBA; alfa bbox 110×139 px (~%21×%27, ortada) — bu yüzden yeni tezgah da küçük ortalanmış ayak izini korumalıdır (oyun 2× büyütür).
  - Tema duvar arka planları: `VenueBackgroundKeys` → `bgd_theme_wall_neonclub` / `bgd_theme_wall_palace` (1920×1080 RGB); `VenueBackgroundView` tema aktifse basamak arka planı yerine bunları kullanır.
  - Gazete: `NewspaperPanel.TemplateSpriteKey = "ui_newspaper_blank_a"` (1152×1536 RGBA); sağ sütun metinleri sabit 4 madde (`SideTitle1..4`), drop-cap kodla basılmaz.
  - Rapor: `NightReportPanel.DecorFrameKey = "report_decor_frame"` (1344×756 RGB); sağ-alt için kod tarafında koyu güvenli zemin (`SafeBackdropRect`) vardır.
  - Pinler: `CityMapPanel` `pinIso*` → `map_pin_iso_{venue,rival,event,milestone,you}_a` (128×128 RGBA).
  - Karar kartı (kapsam dışı): `DecisionEventCard.PaperTextureKey = "ui_decision_card_paper_a"` 9-slice + `ChoicePaperUsableTint` / `PaperBackdropTint` koyu multiply tint.
- **Metin kuralı:** 25 görselin hiçbirinde yazı/harf/rakam/para birimi/logo/watermark yoktur (devralınan 5 blok dahil). Tabela, kart, gazete, makbuz, banknot, fiş yüzeyleri boş bırakılır; yazılar oyun kodu TMP katmanından basılır.
- **Şeffaflık:** P13-A, P13-E, P13-R03…07 şeffaf RGBA PNG (alternatif düz `#E6E6E6` zemin kabul, teslimde keying); P13-R01 mevcut RGBA (dış köşeler şeffaf); P13-R02, tema kartları ve Necmi JPG'leri opak/tam kanama.
- `process_delivery.py` için `P13_MANIFEST` teslimde eklenecektir (öneri: `rom_wall_*` mevcut duvar karosu; `itm_bar_counter_palace_a` item sprite keying; `ui_newspaper_blank_a` ui; `report_decor_frame` rapor çerçevesi; `map_pin_iso_*` ui pin; `necmi_emotion_*` / `ui_plan_theme_card_*` P11_P12_revizyon sözleşmesi). Mevcut `.meta` dosyalarına dokunulmaz.

## Paket içeriği ve doğrulama

- `references/out/packages/P13_paket/OKUBENI.txt` — kök kullanım notu (teslim adı, öncelik, P11/P12 ilişkisi).
- `references/out/packages/P13_paket/P13_art/README.txt` — Türkçe UTF-8 kurallar, öncelik listesi, QC özeti, kapsam dışı notları.
- `references/out/packages/P13_paket/P13_art/prompts.txt` — 25 blok (01–05 P11_P12_revizyon'dan metin olarak birebir aynen; 06–25 P12 formatında Türkçe başlık/özet + ana ve yedek İngilizce prompt + negatif + QC). Tüm bloklarda dosya adı, ana prompt, negatif ve QC vardır; 06–25'te yedek prompt da vardır.
- `references/out/packages/P13_paket/P13_art/refs/` — 55 optimize referans: P11_P12_revizyon'dan aynen taşınan 12 ref, mevcut 12 T2/T3 duvar karosu (768 px PNG), mevcut `bgd_theme_wall_neonclub/palace`, 8 r18 ekran karesi, 9 kırpma, 5 bar asset'i, mevcut gazete şablonu, rapor dekor çerçevesi ve 5 mevcut pin (Pillow JPEG q82-88 / PNG optimize, toplam ~7,1 MB). `prompts.txt`'te geçen tüm `refs/...` yolları mevcuttur; kullanılmayan ref yoktur.
- Zip: `references/out/packages/P13_teslim_paketi.zip` **6,82 MB** (58 giriş: `OKUBENI.txt`, `P13_art/README.txt`, `P13_art/prompts.txt`, 55 ref), ≤25 MB hedefi içinde. Masaüstü kopyası `C:\Users\tuna9\Desktop\P13_teslim_paketi.zip` birebir aynıdır (MD5 `1e04a3c2d8a1e1f8426f53890bf855f4`); `C:\Users\tuna9\Desktop\P13_ISTEK_LISTESI.txt` 25 maddelik kısa Türkçe listedir.
- `references/out/` gitignore'lu olduğundan staging/zip commit edilmez; repoda yalnız bu doküman (`docs/art/P13_ART_REQUEST.md`) yenidir.

# P11/P12 Entegrasyon Sonrası Sanat Revizyon Listesi (Mini Paket)

> Tarih: 17 Aralık 2026 · Yalnız doküman + staging/zip; oyun kodu ve asset değiştirilmedi, Unity/git ana checkout kullanılmadı.
> Teslim adı: `P11_P12_revizyon_teslim.zip` (5 istek / 5 dosya: 3 JPG + 2 PNG; dosya adları `prompts.txt` ile birebir).
> Staging: `references/out/packages/P11_P12_revizyon/` (`README.txt`, `prompts.txt`, `refs/` — 12 optimize referans)
> Zip: `references/out/packages/P11_P12_revizyon_paketi.zip` + masaüstü kopyası `C:\Users\tuna9\Desktop\P11_P12_revizyon_paketi.zip` (gitignore'lu, commit edilmez).

## 1. Entegrasyon özeti

- `origin/main` son commit `5ceb20e` (PR #155–#161): P11A/B/C ve P12 sanat entegrasyonları tamamlandı; dosyalar `Assets/_Project/Art/Generated/` altında normalize edildi. P11A/B/C ve P12'nin diğer maddeleri için ek revizyon istenmiyor. P11C/P12 gazete dosyaları tarafımızca düzeltildi (B şablonu boş çerçeveye çevrildi) — tekrar istenmez.
- **Mevcut Necmi portreleri:** `chr_kara_necmi_portrait_neutral.png`, `chr_kara_necmi_portrait_serious.png`, `chr_kara_necmi_portrait_teasing.png` — 768×1024 RGBA PNG. P12-02/03/04 (`necmi_emotion_pleased/neutral/angry`) QC'de karakter uyumsuzluğu (anime gözler, açık gri/farklı kasket, iri beyaz sakal, farklı ceket, daha genç yüz), tutarsız ölçek/kadraj ve nötr portrenin alttan kesik olması nedeniyle entegre edilmedi. Bu 3 dosya bu pakette yeniden istenir.
- **P12 tema kartları (entegre):** `ui_plan_theme_card_coffeehouse_a.png`, `ui_plan_theme_card_neonclub_a.png`, `ui_plan_theme_card_palace_a.png` — 1024×768 opak PNG (`87c4dfa`).
- **Kodda doğrulanan tema listesi** (`ThemeKind`, `ContentAssetGenerator.GenerateThemes`): **Coffeehouse** (Tier 1, LocalRegular, +5, 5 dekor), **Neon Club** (Tier 2, Gambler, +6, 5 dekor), **Retro Las Vegas** (Tier 2, Tourist, +5, 5 dekor), **Palace Luxury** (Tier 3, Whale, +5, 5 dekor).
- **Automatic** ayrı bir `Theme` varlığı değildir; PLAN dekor tema düğmesindeki varsayılan `ThemeKind.None` durumudur (`PlanPanelController.DecorThemeDisplayName` → `"Automatic"`; döngü: Automatic → Coffeehouse → Neon Club → Retro Las Vegas → Palace Luxury → Automatic) ve yerleşim çoğunluğuna göre tema otomatik çözülür (`BuildMetricsCalculator.ResolveActiveTheme`). Paleti (`BuildCatalogView.ThemePreviewPalette("automatic")`): duvar `#2F3D56`, zemin `#222D42`, vurgu `#F6C34E`.
- **Eksik illüstrasyonlar:** `PlanPanelSkin.ThemeArtSpriteKey` yalnız Coffeehouse / NeonClub / PalaceLuxury için sprite döndürür; **Automatic** ve **Retro Las Vegas** P12'de illüstrasyonu olmadığı için prosedürel palet önizlemesine düşer (V09). Hedef adlar `BuildCatalogView.ThemePreviewKey` anahtarlarıyla uyumludur ("automatic" / "vegas"): `ui_plan_theme_card_automatic_a.png`, `ui_plan_theme_card_vegas_a.png`.
- **Retro Las Vegas kavramı (koddan):** kart paleti duvar `#6C2630` (bordo), zemin `#7C2B28` (koyu kırmızı), vurgu `#F2C14E` (altın) (`BuildCatalogView.ThemePreviewPalette("vegas")`); tema eşyaları teal `#2A7F86` + krem `#E3D3B0` yüzeyler + altın yıldız patlaması/diamond süsleme `#E3B341`, oyuncu vintage Vegas hissi (`docs/ART_REQUESTS.md` ITM-102/106/110/114/118/122, P8-15); mevcut `bgd_theme_wall_vegas.png` teal/krem duvar panelleri + altın yıldız motifleri. Mor/macenta neon Neon Club'a aittir.

## 2. Zorunlu revizyon istekleri (5)

| ID | Başlık | Hedef dosya | Köken |
|---|---|---|---|
| ART-REV-01 | Necmi duygu portresi — memnun | `necmi_emotion_pleased.jpg` | P12-02 yeniden üretim |
| ART-REV-02 | Necmi duygu portresi — nötr | `necmi_emotion_neutral.jpg` | P12-03 yeniden üretim |
| ART-REV-03 | Necmi duygu portresi — öfkeli | `necmi_emotion_angry.jpg` | P12-04 yeniden üretim |
| ART-REV-04 | PLAN tema kartı — Automatic | `ui_plan_theme_card_automatic_a.png` | Eksik illüstrasyon (P12-20…22 kardeşi; V09) |
| ART-REV-05 | PLAN tema kartı — Retro Las Vegas | `ui_plan_theme_card_vegas_a.png` | Eksik illüstrasyon (P12-20…22 kardeşi; V09) |

Paket refs/ (12 dosya): `mevcut_chr_kara_necmi_portrait_neutral/serious/teasing.jpg` (3 mevcut portre — sıkı karakter referansı), `p12_kotu_ornek_necmi_pleased/neutral/angry.jpg` (3 P12 kötü örneği, küçük — NE KOPYALANMAZ), `mevcut_ui_plan_theme_card_coffeehouse/neonclub/palace_a.jpg` (3 mevcut kart — stil referansı), `mevcut_bgd_theme_wall_vegas.jpg` (Vegas duvarı), `ekran_09f_plan_v3_decor.jpg`, `style_sheet_v01.jpg`.

### Necmi portreleri — ortak karakter/kadraj bloğu (ART-REV-01…03)

Mevcut 3 portre **sıkı karakter referansı**; P12 teslimindeki 3 kötü örneğin promptta açıkça "negative examples only" olduğu belirtilir. Aynı yaşlı adam, aynı koyu zeytin-gri düz kasket (açık gri/farklı form değil), kır saç/kaş/bıyık/sakal (iri kabarık beyaz sakal değil), zeytin-kahve ceket, bordo atkı + koyu kırmızı yelek/krem gömlek, sade koyu gözler (parlak anime iris/highlight yok), düz #E6E6E6 zemin, 3:4 3/4 büst; kafa+kasket+omuzlar+üst gövde tuval içinde tam (~%91 en × %97 boy doluluk), hiçbir kenara değmez — özellikle alt kenarda temiz zemin payı (kesik yok).

#### ART-REV-01 — Necmi duygu portresi: memnun

- **Hedef dosya:** `necmi_emotion_pleased.jpg` (P12-02 yeniden üretim)
- **Boyut / format:** 768×1024 (3:4) JPEG RGB; düz `#E6E6E6` zemin (P10/P12 sözleşmesi; işlemede aynı adla şeffaf `necmi_emotion_pleased.png` 768×1024 RGBA keyed üretilir).
- **Referanslar:** `refs/mevcut_chr_kara_necmi_portrait_neutral.jpg`, `_serious.jpg`, `_teasing.jpg` (sıkı karakter/kadraj); `refs/p12_kotu_ornek_necmi_pleased.jpg`, `_neutral.jpg`, `_angry.jpg` (negatif örnek — kopyalanmaz); `refs/style_sheet_v01.jpg`.
- **Kompozisyon / ifade:** Mevcut portrelerle aynı karakter, palet, çizgi, poz ve kadraj/ölçek. İfade memnun: sıcak kapalı ağız gülümseme, hafif kalkık/rahat kaşlar, sevinçli sade koyu gözler (parlak highlight yok).
- **Prompt (ana, İngilizce):**

```
Using the attached existing Kara Necmi portrait references (mevcut_chr_kara_necmi_portrait_neutral, mevcut_chr_kara_necmi_portrait_serious, mevcut_chr_kara_necmi_portrait_teasing) as the strict character, outfit, palette, line-weight and framing guide, draw a chibi head-and-shoulders portrait of Kara Necmi. The attached P12 bad examples (p12_kotu_ornek_necmi_pleased, p12_kotu_ornek_necmi_neutral, p12_kotu_ornek_necmi_angry) are NEGATIVE examples only: do NOT copy their glossy anime eyes, big sparkly iris highlights, light-grey cap, different cap shape, oversized fluffy white beard, younger face, brown coat, different framing or inconsistent proportions. Character must match the existing references exactly: the same elderly Turkish man with a dark olive-grey flat cap (same shape and dark olive-grey color as the existing portraits), grey hair at the temples, grey bushy eyebrows, short grey goatee and moustache, warm tan skin with gentle wrinkle lines, simple plain dark eyes with minimal white sclera and NO glossy anime iris highlights, olive-brown coat, burgundy scarf over a dark red vest and cream shirt, clean dark plum-charcoal ink outline (#29202B), flat cel shading with subtle painted grain, hand-drawn cartoon game-art style. Same three-quarter front bust pose and the same framing and scale as the existing reference portraits: head, cap, face, shoulders and upper chest fully inside the canvas, filling about 91% of the width and 97% of the height, centered, with a small clean background margin on every side — nothing cropped, shoulders not cut off, bust not touching or crossing the bottom edge; leave a clean flat #E6E6E6 margin at the bottom. Background is a perfectly flat solid light-grey (#E6E6E6) with no shadow, no gradient and no pattern. Expression: pleased and satisfied — warm, friendly closed-mouth smile with lifted cheeks, relaxed slightly raised grey eyebrows, happy gentle eyes with soft crinkle lines at the corner of the eye, calm proud mood, while keeping the same plain dark eyes without sparkle highlights. Keep the exact same cap, beard, scarf, coat and colors as the existing reference portraits. No text, no letters, no logo, no watermark.
```

- **Negatif unsurlar:** Anime/parlak gözler, büyük ışıltılı iris highlight'ları, kirpik; açık/farklı gri kasket, farklı kasket formu; iri kabarık beyaz sakal, daha genç yüz, kahverengi ceket, farklı atkı; farklı karakter veya çizim stili; üç portre arasında tutarsız oran; kırpık kafa/kasket, kesik omuz, tuval alt kenarına değen/taşan büst; alttan kesik görüntü; gradyan/desen/koyu zemin, zemin gölgesi; 3B render, fotogerçekçilik; açık ağız/diş; öfke ifadesi; metin, harf, logo, watermark.
- **QC kabul kriteri:** 768×1024 (3:4) JPEG RGB; zemin tam düz `#E6E6E6` (kenar medyanı ~230, std <1.2); mevcut portrelerle aynı karakter/kasket/sakal/göz/ceket/atkı ve aynı kadraj-ölçek (~%91×%97 doluluk); baş+kasket+omuzlar+büst eksiksiz, kenarlara değmiyor, alt kenarda temiz zemin payı var (kesik yok); ifade net memnun (kapalı ağız sıcak gülümseme); yazı/logo/watermark yok; keyed PNG temiz kesim, halo yok.

#### ART-REV-02 — Necmi duygu portresi: nötr

- **Hedef dosya:** `necmi_emotion_neutral.jpg` (P12-03 yeniden üretim)
- **Boyut / format:** 768×1024 (3:4) JPEG RGB; düz `#E6E6E6` zemin (işlemede şeffaf `necmi_emotion_neutral.png` 768×1024 RGBA keyed).
- **Referanslar:** ART-REV-01 ile aynı 7 dosya (3 mevcut portre + 3 P12 kötü örneği + `style_sheet_v01.jpg`).
- **Kompozisyon / ifade:** Aynı karakter/kadraj/ölçek; ifade sakin nötr: düz/rahat kaşlar, sakin bakış, kısa düz kapalı ağız; ne gülümseme ne öfke. Alt kenar özellikle kontrol edilir (P12-03'te gövde/atkı tuvalin altından taşıyordu).
- **Prompt (ana, İngilizce):**

```
Using the attached existing Kara Necmi portrait references (mevcut_chr_kara_necmi_portrait_neutral, mevcut_chr_kara_necmi_portrait_serious, mevcut_chr_kara_necmi_portrait_teasing) as the strict character, outfit, palette, line-weight and framing guide, draw a chibi head-and-shoulders portrait of Kara Necmi. The attached P12 bad examples (p12_kotu_ornek_necmi_pleased, p12_kotu_ornek_necmi_neutral, p12_kotu_ornek_necmi_angry) are NEGATIVE examples only: do NOT copy their glossy anime eyes, big sparkly iris highlights, light-grey cap, different cap shape, oversized fluffy white beard, younger face, brown coat, different framing or inconsistent proportions. Character must match the existing references exactly: the same elderly Turkish man with a dark olive-grey flat cap (same shape and dark olive-grey color as the existing portraits), grey hair at the temples, grey bushy eyebrows, short grey goatee and moustache, warm tan skin with gentle wrinkle lines, simple plain dark eyes with minimal white sclera and NO glossy anime iris highlights, olive-brown coat, burgundy scarf over a dark red vest and cream shirt, clean dark plum-charcoal ink outline (#29202B), flat cel shading with subtle painted grain, hand-drawn cartoon game-art style. Same three-quarter front bust pose and the same framing and scale as the existing reference portraits: head, cap, face, shoulders and upper chest fully inside the canvas, filling about 91% of the width and 97% of the height, centered, with a small clean background margin on every side — nothing cropped, shoulders not cut off, bust not touching or crossing the bottom edge; leave a clean flat #E6E6E6 margin at the bottom. Background is a perfectly flat solid light-grey (#E6E6E6) with no shadow, no gradient and no pattern. Expression: calm and neutral — relaxed level grey eyebrows, steady plain dark eyes looking calmly at the viewer, short straight closed mouth with no smile and no frown, composed attentive mood. Keep the exact same cap, beard, scarf, coat and colors as the existing reference portraits. No text, no letters, no logo, no watermark.
```

- **Negatif unsurlar:** ART-REV-01 negatifleri (anime/parlak gözler, açık/farklı gri kasket, iri kabarık beyaz sakal, genç yüz, farklı ceket, tutarsız oran, kırpık/kesik omuz, alt kenara değen büst, gradyan/desen/koyu zemin, 3B, metin/logo/watermark) + **gülümseme veya öfke ifadesi, açık ağız/diş**.
- **QC kabul kriteri:** ART-REV-01 teknik/kadraj kriterleri; ifade net nötr (ne gülümseme ne öfke, düz kapalı ağız); özellikle alt kenarda temiz `#E6E6E6` payı (kesik/taşma yok); yazı/logo/watermark yok; keyed PNG temiz, halo yok.

#### ART-REV-03 — Necmi duygu portresi: öfkeli

- **Hedef dosya:** `necmi_emotion_angry.jpg` (P12-04 yeniden üretim)
- **Boyut / format:** 768×1024 (3:4) JPEG RGB; düz `#E6E6E6` zemin (işlemede şeffaf `necmi_emotion_angry.png` 768×1024 RGBA keyed).
- **Referanslar:** ART-REV-01 ile aynı 7 dosya.
- **Kompozisyon / ifade:** Aynı karakter/kadraj/ölçek; ifade öfkeli: kaşlar çatık/içe aşağı çekik, sert bakış, aşağı kavisli kapalı ağız, gergin çene, hafif kızarmış yüz; damar işareti yok veya çok hafif; hâlâ cartoon ve şiddetsiz.
- **Prompt (ana, İngilizce):**

```
Using the attached existing Kara Necmi portrait references (mevcut_chr_kara_necmi_portrait_neutral, mevcut_chr_kara_necmi_portrait_serious, mevcut_chr_kara_necmi_portrait_teasing) as the strict character, outfit, palette, line-weight and framing guide, draw a chibi head-and-shoulders portrait of Kara Necmi. The attached P12 bad examples (p12_kotu_ornek_necmi_pleased, p12_kotu_ornek_necmi_neutral, p12_kotu_ornek_necmi_angry) are NEGATIVE examples only: do NOT copy their glossy anime eyes, big sparkly iris highlights, light-grey cap, different cap shape, oversized fluffy white beard, younger face, brown coat, different framing or inconsistent proportions. Character must match the existing references exactly: the same elderly Turkish man with a dark olive-grey flat cap (same shape and dark olive-grey color as the existing portraits), grey hair at the temples, grey bushy eyebrows, short grey goatee and moustache, warm tan skin with gentle wrinkle lines, simple plain dark eyes with minimal white sclera and NO glossy anime iris highlights, olive-brown coat, burgundy scarf over a dark red vest and cream shirt, clean dark plum-charcoal ink outline (#29202B), flat cel shading with subtle painted grain, hand-drawn cartoon game-art style. Same three-quarter front bust pose and the same framing and scale as the existing reference portraits: head, cap, face, shoulders and upper chest fully inside the canvas, filling about 91% of the width and 97% of the height, centered, with a small clean background margin on every side — nothing cropped, shoulders not cut off, bust not touching or crossing the bottom edge; leave a clean flat #E6E6E6 margin at the bottom. Background is a perfectly flat solid light-grey (#E6E6E6) with no shadow, no gradient and no pattern. Expression: clearly angry and stern — thick grey eyebrows pulled sharply down toward the bridge of the nose, stern glare with the same plain dark eyes, deep downturned frowning closed mouth, tense jaw, slightly flushed reddened cheeks and nose; no vein mark or at most a very faint subtle stylized anger mark; still cartoonish and not violent. Keep the exact same cap, beard, scarf, coat and colors as the existing reference portraits. No text, no letters, no logo, no watermark.
```

- **Negatif unsurlar:** ART-REV-01 negatifleri + **belirgin kırmızı damar/öfke işareti, kan, şiddet, gerçekçi öfke, silah; gülümseme**.
- **QC kabul kriteri:** ART-REV-01 teknik/kadraj kriterleri; ifade net öfkeli ve cartoon (çatık kaşlar, sert bakış, aşağı kavisli kapalı ağız, hafif kızarmış yüz; damar yok/çok hafif); yazı/logo/watermark yok; keyed PNG temiz, halo yok.

### Tema kartları — ortak stil bloğu (ART-REV-04…05)

P12 STYLE BLOCK + mevcut 3 tema kartı referansı; 4:3 tam kanama opak PNG 1024×768, üst %78 zengin mini izometrik kesit oda, alt %22 (y≈599–768 px) tek parça/sakin/tek düze koyu bilgi bandı (oda zemini/duvarı/objesi banda taşmaz), metin/insan/karakter/logo/UI yok, boş yüzeyler yazısız.

Ortak stil öneki (promptların başında birebir yer alır):

```
Flat-color 2.5D isometric PC tycoon game art set in a late-1980s fictional harbor city underground casino, matching the hand-drawn cartoon style of the reference screenshots and the P10 batch: clean vector-like rounded shapes, flat color fills with ONE hard cel-shadow tone, clean dark plum-charcoal ink outline (#29202B) of medium-thick weight, subtle flat painted grain allowed, rich 1980s palette (deep navy #141C2B, burgundy #6B1F2A, gold #F6C34E, brass #C9A45C, cream #F4EFE3, emerald felt #1C4E33, crimson #B82A28, warm amber lamp light). NO gradients, NO airbrush, NO photorealism, NO 3D-render look, NO painterly texture. Characters are chibi: oversized round head about 45% of total height, small body, simple dot eyes, minimal facial features. Isometric object sprites use a 2:1 dimetric view from slightly above (camera 30° above horizon, 45° rotated), front facing toward the lower-left, filling about 75-80% of the canvas, centered, with clean edges. Unless the Subject says 'full-bleed scene', 'full-bleed opaque', 'texture' or 'sprite sheet', use a perfectly flat solid light-grey background (#E6E6E6) or transparent RGBA, no floor, no cast shadow, no props. No text, letters, numbers, logos, UI or watermark anywhere; where a sign, card, label or panel needs writing, leave that area blank because the game code prints the text on a separate layer. Only draw the elements the Subject lists.
```

#### ART-REV-04 — PLAN tema kartı: Automatic (eksik)

- **Hedef dosya:** `ui_plan_theme_card_automatic_a.png`
- **Boyut / format:** 1024×768 (4:3) RGBA PNG, opak (alfa 255), tam kanama.
- **Referanslar:** `refs/mevcut_ui_plan_theme_card_coffeehouse_a.jpg`, `_neonclub_a.jpg`, `_palace_a.jpg` (stil/kadraj/bant); `refs/ekran_09f_plan_v3_decor.jpg`; `refs/style_sheet_v01.jpg`.
- **Kompozisyon / kavram (koddan):** "Automatic" = sabit tema yok, varsayılan nötr oda (`ThemeKind.None`; palet duvar `#2F3D56`, zemin `#222D42`, vurgu `#F6C34E`). Koyu lacivert-slate duvarlar + sade ahşap lambri, koyu lacivert zemin + küçük düz halı, sade yeşil çuha kart masası + ahşap sandalyeler, saksı bitki, boş krem duvar tabelası/çerçevesi, 2–3 sıcak amber asma ampul, küçük pirinç/altın vurgular. Belirgin Coffeehouse/Neon/Palace/Vegas kimliği yok; her temaya dönüşebilecek sakin başlangıç odası. Üst %78 sahne; alt %22 tek düze koyu lacivert (`#222D42`) bant.
- **Prompt (ana, İngilizce):** Ortak stil öneki + aşağıdaki Subject:

```
Subject: A full-bleed opaque 4:3 illustration for the PLAN screen Theme card representing the Automatic (no fixed theme, default neutral) state of a late-1980s harbor-city underground casino, matching the three reference theme cards in camera angle, scale, outline and layout. A calm miniature 2.5D isometric cutaway room in a neutral, unthemed default look: deep navy-slate walls (#2F3D56) with simple wooden wainscot and plain panel lines, a dark navy floor (#222D42) with a small plain patterned rug, one simple green-felt card table with plain wooden chairs, a small potted plant, a blank cream wall sign frame with no letters, and two or three warm glowing amber hanging bulbs; restrained brass and gold (#F6C34E) accents only as tiny trims and lamp glow so the room reads as a blank-slate default space that could become any theme. Palette: deep navy-slate, dark navy, emerald felt green, cream, brass, small gold accents, warm amber lamp light. Composition: the rich room vignette sits entirely in the upper 78% of the canvas and ends cleanly above the band; the bottom 22% is a single calm, uniform, flat, low-contrast deep-navy (#222D42) band with no scene elements, no pattern and no busy detail for the game's caption text. No people, no characters, no text, no letters, no numbers, no logos, no UI widgets, no watermark, flat cel with subtle painted grain.
```

- **Negatif unsurlar:** Metin, harf, rakam, logo, watermark, insan/karakter, UI widget, parlak/desenli alt bant, sahne öğelerinin/oda zemininin alt %22 banda taşması, bantta yoğun detay; mor/macenta neon (Neon Club), sıcak kahvehane paleti, bordo-altın saray ihtişamı, teal-krem Vegas yıldız motifleri; gradyan, 3B render, fotogerçekçilik; dama/çizgili arka plan.
- **QC kabul kriteri:** 1024×768 opak PNG (alfa 255), 4:3 tam kanama; alt %22 bant (y≈599–768 px) tek parça, sakin, tek düze ve düşük kontrast — sahne taşması yok, bant merkezi std ≤ 15 hedefi (Neon kartı referansı luma 37,2 / std 11,8); nötr varsayılan oda okunur (lacivert-slate duvar `#2F3D56` + koyu lacivert zemin `#222D42` + yeşil çuha + küçük altın/amber vurgu); belirgin Coffeehouse/Neon/Palace/Vegas kimliği yok; boş tabela/çerçeve yazısız; insan/karakter/logo/UI/watermark yok; 3 mevcut tema kartıyla aynı izometrik kesit dili/ölçeği/çizgisi.

#### ART-REV-05 — PLAN tema kartı: Retro Las Vegas (eksik)

- **Hedef dosya:** `ui_plan_theme_card_vegas_a.png`
- **Boyut / format:** 1024×768 (4:3) RGBA PNG, opak (alfa 255), tam kanama.
- **Referanslar:** `refs/mevcut_ui_plan_theme_card_coffeehouse_a.jpg`, `_neonclub_a.jpg`, `_palace_a.jpg` (stil/kadraj/bant); `refs/mevcut_bgd_theme_wall_vegas.jpg` (teal/krem paneller + altın yıldız patlaması); `refs/ekran_09f_plan_v3_decor.jpg`; `refs/style_sheet_v01.jpg`.
- **Kompozisyon / kavram (koddan):** Retro Las Vegas tema köşesi: teal (`#2A7F86`) + krem (`#E3D3B0`) duvar panelleri, ahşap lambri, altın yıldız patlaması/diamond motifleri (`#E3B341`/`#F2C14E`), bordo-kırmızı vurgular (`#6C2630`/`#7C2B28`); sıcak ahşap zemin + teal-krem-altın desenli halı; altın yıldız detaylı yeşil çuha kart masası + 2 teal-krem koltuk/sandalye, altın yıldız motifli krem-teal booth kanepe, sıcak amber ampullü parlak vintage jukebox, boş marquee tarzı duvar tabelası çerçevesi (ampullü, yazısız), sıcak altın lamba havuzu. Mor/macenta neon yok. Üst %78 sahne; alt %22 tek düze koyu bordo-lacivert bant.
- **Prompt (ana, İngilizce):** Ortak stil öneki + aşağıdaki Subject:

```
Subject: A full-bleed opaque 4:3 illustration for the PLAN screen Theme card representing the Retro Las Vegas theme, matching the three reference theme cards in camera angle, scale, outline and layout and the game's vintage Vegas theme wall. A playful miniature 2.5D isometric cutaway room of a late-1980s harbor-city casino corner with a Retro Las Vegas makeover: teal (#2A7F86) and warm sand-cream (#E3D3B0) wall panels with wooden trim and bold gold starburst and diamond star ornaments (#E3B341 / #F2C14E), deep burgundy-red (#6C2630) accents and dark red-brown (#7C2B28) floor areas, a warm wooden floor with a teal-cream-gold patterned rug, a classic green-felt card table with gold starburst trim and two teal-and-cream upholstered chairs with gold star motifs, a cream-and-teal booth sofa, a glossy vintage jukebox with warm amber bulbs and chrome trim, a blank marquee-style wall sign frame ringed with small warm bulbs (no letters), and warm golden lamp glow. No magenta or purple neon anywhere. Palette: teal, sand-cream, gold, brass, burgundy red, wood brown, deep navy shadows, warm amber lamp light. Composition: the rich room vignette sits entirely in the upper 78% of the canvas and ends cleanly above the band; the bottom 22% is a single calm, uniform, flat, low-contrast dark burgundy-navy band with no scene elements, no pattern and no busy detail for the game's caption text. No people, no characters, no text, no letters, no numbers, no logos, no UI widgets, no watermark, flat cel with subtle painted grain.
```

- **Negatif unsurlar:** Metin, harf, rakam, logo, watermark, okunur neon/tabela yazısı, insan/karakter, UI widget, parlak/desenli alt bant, sahne öğelerinin/oda zemininin alt %22 banda taşması, bantta yoğun detay; mor/macenta neon, Neon Club koyu plum duvarı, saray avizesi/bordo-altın saray ihtişamı; gradyan, 3B render, fotogerçekçilik; zar üzerinde rakam; dama/çizgili arka plan.
- **QC kabul kriteri:** 1024×768 opak PNG (alfa 255), 4:3 tam kanama; alt %22 bant (y≈599–768 px) tek parça, sakin, tek düze ve düşük kontrast — sahne taşması yok, bant merkezi std ≤ 15 hedefi (Neon kartı referansı luma 37,2 / std 11,8); Retro Las Vegas teması okunur (teal `#2A7F86` + krem `#E3D3B0` + altın yıldız patlaması `#E3B341`/`#F2C14E` + bordo `#6C2630`/`#7C2B28` + ahşap; jukebox/booth/yeşil çuha masa/yıldız motifleri); mor-macenta neon yok; boş marquee/tabela yazısız; insan/karakter/logo/UI/watermark yok; 3 mevcut kart ve `bgd_theme_wall_vegas` ile uyumlu.

## 3. Opsiyonel notlar (zorunlu değil, ek revizyon istenmiyor)

- **P11B ART-P11B-17 (`art_street_props_sheet_a.png`, 5. öğe):** Açık tip ankesörlü telefon (başlıklı ayaklı, boş başlık + ahize) kabul edildi; kapalı kulübe istenirse ileride opsiyonel iyileştirme olabilir — bu pakette zorunlu değil.
- **P12 ART-P12-19 (`ui_staff_assign_card_bg_a.png`):** Atama kartı arka planı 9-slice 64 güvenli değil; entegrasyonda düz doku olarak kullanılıyor/kabul edildi. 9-slice kullanımı gerekirse ileride ayrı revizyon; bu pakette zorunlu değil.
- **P12 ART-P12-14/15 (`ui_shell_cup_empty_a.png`, `ui_shell_cup_fx_sheet_a.png`):** Yeni krem/kırmızı bant/altın kenar kulplu fincan tasarımı mevcut `itm_shell_cup_a` (gri metal konik, kulpsuz) ile aile uyumu zayıf; kabul edildi, ileride aile uyumu opsiyonel — bu pakette zorunlu değil.

## 4. Paket ve çalışma notları

- `references/out/packages/P11_P12_revizyon/README.txt` — Türkçe kurallar, öncelik, refs açıklaması, teslim adı.
- `references/out/packages/P11_P12_revizyon/prompts.txt` — 5 blok; Türkçe başlık/özet + ana İngilizce prompt + negatif + QC.
- `references/out/packages/P11_P12_revizyon/refs/` — 12 optimize referans (3 mevcut Necmi portresi, 3 P12 kötü örneği küçük, 3 mevcut tema kartı, `mevcut_bgd_theme_wall_vegas.jpg`, `ekran_09f_plan_v3_decor.jpg`, `style_sheet_v01.jpg`; Pillow JPEG optimize, toplam ≤15 MB).
- Zip: `references/out/packages/P11_P12_revizyon_paketi.zip` + masaüstü kopyası `C:\Users\tuna9\Desktop\P11_P12_revizyon_paketi.zip`; `references/out/` gitignore'lu olduğundan staging/zip commit edilmez. Teslim adı: `P11_P12_revizyon_teslim.zip`.

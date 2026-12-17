# P10 — `agy` CLI ile doğrudan görsel üretimi: Batch 1

> Tarih: 2026-12-17 · Yalnız sanat paketi ve rapor; oyun kodu/asset entegrasyonu yapılmadı.
> Teslim paketi: `references/out/packages/P10_agy_batch1/` (+ `P10_agy_batch1.zip`, masaüstü kopyası `C:\Users\tuna9\Desktop\P10_agy_batch1.zip`; `.gitignore` kapsamında, commit edilmedi).
> Önizleme: `references/out/onizleme/p10/` (`contact_sheet.jpg`, `contact_sheet_keyed.jpg` + kopyalar).

## Özet

| Kategori | İstenen | Üretilen (nihai) | Durum |
|---|---|---|---|
| Sokak köşeleri (High-card lamp, Hi-Lo case, Shell box, Barbut wall) | 4 | 4 | Tamam |
| Mini-game casino kabuğu (ortak arka plan + 4 amblem + marquee çerçeve) | 5–7 | 6 (4 amblem ayrıca şeffaf PNG) | Tamam |
| Gece raporu (PROFIT/LOSS damgası, para/fiş/altın, dekor çerçevesi, Necmi 3 duygu) | 4–6 | 2 | Kısmi — 4 görsel kota nedeniyle beklemede |
| **Toplam** | 12–16 | **12** (+5 şeffaf PNG) | 17 çağrı: 12 başarılı, 5 HTTP 429 |

`agy usage`: öncesi Gemini Weekly %98 / Five Hour %98 → sonrası **Weekly %93 / Five Hour %73**.
Görsel üretim modeli (image-generator) ise 2026-12-17 ~17:18'de **HTTP 429 `RESOURCE_EXHAUSTED`** verdi (mesajda ~4s42d reset); bu yüzden `report_stamp_profit` ve 3 Necmi varyantı üretilemedi. Kalite retry'si yapılmadı (0); 5 başarısız çağrı = 4 paralel + 1 tek retry.

## Üretilen görseller

### 1) Sokak köşeleri — 16:9, 1344×756 JPEG RGB
Referanslar: `04_street_scene.png` (kompozisyon), `bgd_street_corner.png` (HUD'suz mimari), ilgili `itm_street_*_a.png` prop'u (slate zemin üzerine kompozit) ve ilgili mini oyun ekranı.

- `street_corner_highcard_lamp.jpg` — Sol köşe: siyah dökme demir sokak lambası, yeşil çuha high-card masası, boş A-frame tabela, sandık; sıcak amber ışık havuzu ve ıslak yansımalar.
- `street_corner_hilo_case.jpg` — Sol-orta: açık deri köşeli ahşap Hi-Lo çantası, X-ayaklı stand, yeşil çuha, kartlar/fişler, boş krem A-frame tabela, tabure, sandık.
- `street_corner_shell_box.jpg` — Alt-orta/bordür: metal ayaklı katlanır masa, karton kutu, kırmızı bantlı 3 teneke kupa, banknot/para/bezler, sandık, rögar kapağı.
- `street_corner_barbut_wall.jpg` — Sağ köşe (yakın plan): kırık tuğla duvar + sıva, telden sarkan çıplak ampul, X-ayaklı masa üzerinde yeşil çuha + zar kabı + 2 zar, sandık.

**QC:** Dördü de metinsiz/UI'siz, referans stil ve ışık diliyle uyumlu, zemin temas gölgeleri ve yansımalar mevcut, artefakt/watermark yok. Barbut duvarı diğer üçünden farklı olarak yakın plan çerçevelendi (daha güçlü "sokağa gömülü" his; cut-in/backdrop olarak uygun). Dört köşe tek bir sahnede eşzamanlı istenirse bu görsel için geniş diorama çerçeveli 1 alternatif gerekir.
**Entegrasyon:** 16:9 tam kanama köşe arka planları; 1920×1080 için ~1.43× ölçek. Mevcut `StreetLayout` tıklama/etiket/tooltip koordinatları ve prop/karakter sprite'ları aynen kalabilir; tabelalar boş olduğundan TMP ile üzerine yazı konabilir. Oyun kodu değiştirilmedi.

### 2) Mini-game casino kabuğu
- `casino_shell_bg.jpg` — 1344×756 JPEG. Bordo kadife perde/tufted duvar, lacivert-yeşil mermer sütun, altın art-deco kuşak, üst kemerli marquee ampulleri, desenli halı. Orta alan ölçümü: parlaklık ort. 34.5/255, std 7.6 (UI panelleri için sakin). Metin/logo/karakter yok.
- `mg_emblem_hilo.jpg` / `.png` — 1024×1024; "HI-LO" yazısı tam/net, A♠/K♥ kart yelpazesi, altın yukarı / kırmızı aşağı chevron.
- `mg_emblem_roulette.jpg` / `.png` — "ROULETTE"; üstten rulet çarkı (rakamsız kırmızı/siyah cepler, beyaz top).
- `mg_emblem_lucky_slots.jpg` / `.png` — "LUCKY SLOTS"; kiraz / altın zil / elmas makara sembolleri.
- `mg_emblem_blackjack.jpg` / `.png` — "BLACKJACK"; A♠ kartı ve kırmızı/siyah fişler.
- `mg_marquee_panel_frame.jpg` — 1344×756; boş lacivert merkez (std 0.7), kadife+altın+ampul çerçevesi; metin/ikon yok.

**QC:** Tüm yazılar net ve doğru yazılmış; bozuk harf, watermark veya artefakt yok. Dört amblem ile LOSS damgasının zemini tam düz `#E6E6E6` (kenar medyanı 230,230,230; std <1.2) geldi; `tools/art/process_delivery.py:key_out_bg` ile aynı 1024×1024 tuvalde şeffaf PNG üretildi (`*_keyed` görseli `contact_sheet_keyed.jpg`'de lacivert ve shell arka planı üzerinde doğrulandı).
**Entegrasyon:** `casino_shell_bg.jpg` tüm mini-game modallarının arkasına 16:9 cover; ortası koyu olduğundan mevcut lacivert paneller/metinler okunur kalır. `mg_marquee_panel_frame.jpg` merkez panel kaplaması (veya ~170 px köşelerle 9-slice) olarak kullanılabilir. Amblem PNG'leri başlık/sekme/rozet olarak ölçeklenir.

### 3) Gece raporu
- `report_stamp_loss.jpg` / `.png` — 1024×1024; "LOSS" kırmızı lastik damga (yıldızlı çift çerçeve), kıvrık makbuz şeridi (yalnız dalgalı çizgiler) ve para kesesi + iki bakır para. Şeffaf PNG %15.2 opak, temiz kesim.
- `report_decor_frame.jpg` — 1344×756; kadife+altın marquee çerçevesi; sol üstte kıvrık makbuz, sağ altta banknot destesi + altın paralar, sol altta pirinç zil; orta alan sakin (parlaklık 34.6, std 3.9), okunur metin yok.

**Beklemede (kota 429):** `report_stamp_profit.jpg` (yeşil-altın "PROFIT" damgası + banknot/altın), `necmi_emotion_pleased.jpg`, `necmi_emotion_neutral.jpg`, `necmi_emotion_angry.jpg` (3:4, mevcut Necmi portreleriyle aynı tasarım, düz `#E6E6E6` zemin → keyed PNG). Promptlar `references/out/packages/P10_agy_batch1/prompts.md` içinde hazır; kota açıldığında aynı komut şablonuyla tek çağrıda üretilebilir.
**Entegrasyon:** `report_decor_frame.jpg` rapor modalı arka plan/çerçevesi, `report_stamp_loss.png` NET LOSS kartı/başlığı için damga. Bekleyen görseller aynı sözleşmeyle eklenir.

## `agy` komut notu

- Binary: `C:\Users\tuna9\AppData\Local\agy\bin\agy.EXE` (PATH'te).
- Non-interaktif çağrı (cwd repo dışı temp klasör; referanslar repo dışı temp `refs/` kopyalarından):
  `agy -p "<ana ajana talimat>" --add-dir <refs klasörü>`
- Ana ajan `invoke_subagent(TypeName: "image-generator")` çağırır; alt ajan referansları `read_file` ile görür ve `generate_image(Prompt, AspectRatio, ImageName, ImagePaths)` aracını **bir kez** çağırır. Çıktı `C:\Users\tuna9\.gemini\antigravity-cli\brain\<konuşmaId>\<ImageName>_<zaman>.jpg` altına düşer; hedef yola kopyalanır (~60–105 sn/görsel).
- `--add-dir` yalnız referans klasörü için verildi; çalışma klasörü `%TEMP%\opencode\p10\work`. Repo içinde `agy` çalıştırılmadı, ana klasörde checkout/yazma yapılmadı (yalnız `references/out/` staging/önizleme ve masaüstü zip).
- Not: `agy usage` görsel modeli kotasını ayrı göstermez; 12 görselden sonra eşzamanlı 4'lü denemede image-generator HTTP 429 verdi. Sonraki partilerde eşzamanlılığı 2–3'te tutmak ve kotayı erken kontrol etmek önerilir.
- Yedek olarak denenen OpenCode `generate_image` (muse-image-2.0) bakiye yetersizliği nedeniyle çalışmadı; başka model zorlanmadı.

## Değişen dosyalar

- `docs/art/P10_AGY_BATCH1.md` (bu doküman).
- Görseller ve zip `references/out/` altındadır (`.gitignore` kapsamında); commit edilmedi.

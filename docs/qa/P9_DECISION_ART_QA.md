# P9 - Karar Kartı İllüstrasyonları QA Notu

> Tarih: 15 Aralık 2026 · Kapsam: P9 karar kartı illüstrasyon paketi (8 dosya, `ART-P9-01..08`) · Kaynaklar: `docs/qa/ART_INSCENE_AUDIT_r9.md` §4 (Bulgu C), `docs/qa/VISUAL_PUNCHLIST_r9.md` VP9-02 (FIX-12, P0), `docs/qa/VISUAL_GATE.md` v2, `docs/ART_REQUESTS.md` "P9 - Karar kartı illüstrasyonları".
> Paket: `references/out/packages/P9_decisions.zip` (README.txt + prompts.txt + refs/); teslim adı `P9_decisions_teslim.zip`.

## 1. Teslim kabul kriterleri (P9 geldiğinde ilk bakılacaklar)

1. **8 dosya, adlar birebir:** `dec_bouncer_confrontation_a.png`, `dec_police_raid_a.png`, `dec_thief_caught_a.png`, `dec_journalist_a.png`, `dec_rival_venue_a.png`, `dec_vip_customer_a.png`, `dec_health_inspector_a.png`, `dec_debt_collector_a.png`.
2. **Biçim:** 768×1024, 3:4 dikey, RGBA PNG, **opak tam kanama** (alfa 255; şeffaf arka plan ve düz `#E6E6E6` zemin kabul edilmez).
3. **Çizgi dili:** STYLE BLOCK v3 — düz renk + tek sert cel gölge + kalın `#29202B` kontur (8-10 px); gradyan bulanık parlama, 3B render, fotoğrafik/painterly doku yok. Palet lacivert-altın kart çerçevesi + sıcak amber ampul; mor neon yalnız ART-P9-05 rakip cephesinde.
4. **Metin yok:** harf, rakam, kelime, logo, harfli tabela/rozet/banknot/gazete, UI, çerçeve, watermark yok. Gazete/defter/IOU/rozet/tabela/banknot yalnız boş şekil veya soyut gri çubuk. (R-07/R-14 referanslarındaki yazı ve UI kopyalanmaz.)
5. **Kırpım güvenli alanı (kritik):** kartın sol paneli 360×480'dir (iç görsel alanı 344×456, 3:4 cover); denetimde güvenli alan 300×400'tür. Yüzler, eller ve ana prop'lar **dikey alanın ortadaki %70'inde** (üstten %15 - alttan %85) ve **yatayda kenarlardan en az %10 içeride** olmalı; **hiçbir yüz, el, kafa veya ana prop 300×400 kırpımda kesilmemeli.** Alttaki %15 sakin koyu lacivert alan `CategoryPlate` için boş kalmalı; üst %10 sade arka plan olmalı.
6. **Kare kontrolü:** teslim bağlandıktan sonra `19_decision_card` taze karesinde sol panelde insan/olay illüstrasyonu görünmeli, tek harf `S` veya düz lacivert panel kalmamalı (VISUAL_GATE v2, VP9-02).

## 2. `DecisionEventCard.ArtSpriteKeys` ve FIX-12 eşlemesi

- FIX-12 kartı ve bağlama mekanizması hazırdır: `SceneBuilder.BuildDecisionCard`, `DecisionEventCard.ArtSpriteKeys` listesindeki her anahtarı `Assets/_Project/Art/Generated/<key>.png` dosyasından bulup prefab'a gömer; `DecisionEventCard` anahtarı `artSprites` / `Resources/DecisionArt` üzerinden çözer, bulamazsa mevcut kompozit yedeğe (`dec_fallback_backdrop` + `chr_*` + `dec_placeholder_detective`) düşer.
- **Mevcut durum:** `ArtSpriteKeys` tablosunda 8 `dec_*_a` anahtarı **henüz yok** (tablo `bgd_*`, `cut_*`, `chr_*`, `icon_*` ve `dec_fallback_backdrop` / `dec_placeholder_detective` / `dec_gold_vignette` / `dec_gold_glow` ile sınırlı). `DecisionCardArtTests.ArtSpriteKeyTableIsUniqueAndBackedByGeneratedArt` testi tablodaki **her anahtarın** `Art/Generated` altında dosyası olmasını zorunlu kılar; bu yüzden anahtarlar P9 dosyaları gelmeden eklenemez.
- **Teslimden sonra yapılacak:** (1) `process_delivery.py --package P9_decisions` ile 8 PNG'yi `Art/Generated`'e yaz; (2) 8 anahtarı (`dec_*_a`, uzantısız) `ArtSpriteKeys`'e ekle; (3) `ResolveArtSpec` içinde ilgili olay/portre ID'lerini bu anahtarlara bağla (FIX-12 şu an `chr_*`/`bgd_*` anahtarlarını döndürür); (4) `DecisionCardArtTests` + `SceneBuilder` yeniden üret ve `19_decision_card` karesini al.

## 3. `tools/art/process_delivery.py` P9 manifesti

- `P9_MANIFEST`: 8 dosya, `kind: decision_art`, hedef `768×1024`, `dec_` öneki (`ART-P9-01..08`). `DELIVERY_MANIFEST` = P7 + P8 + P9 (dosya kümeleri ayrık).
- `decision_art` işleme: arka plan temizlenmez, kırpılmaz; tuval yalnız tam kanama `768×1024`'e ölçeklenir, RGBA korunur.
- QC: `decision_size_not_768x1024`, `decision_not_rgba`, `decision_transparent_bg`, `decision_cover_crop_cuts` (300×400 3:4 cover kırpımı tuvalin <%98'ini tutuyorsa), `decision_plate_band_busy` (alt %15 luma >140 veya kenar yoğunluğu >0,12). Rapora `panel_crop_box`, `panel_crop_kept`, `safe_band_y`, `plate_band_luma`, `plate_band_edge` yazılır.
- Komut: `python tools/art/process_delivery.py --zip P9_decisions_teslim.zip --package P9_decisions` (prompts `references/out/packages/P9_decisions/prompts.txt` içinden okunur).
- Testler: `python -I tools/art/test_process_delivery.py` (9 test: 8 dosyalık P9 manifest/QC/işleme + P7/P8 regresyon). Sentetik 8 dosyalık teslim dry-run: 8/8 `OK`, 0 uyarı; gerçek işleme (geçici klasör): 8 dosya 768×1024 RGBA opak.

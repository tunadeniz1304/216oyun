# Build Görsel İnceleme — r18 (gerçek player build)

Tarih: 18 Aralık 2026 · Build: `Builds\Windows\Smoke\HouseEdge.exe` (Smoke/Development, `HOUSEEDGE_SMOKE`, v0.1.264, `qa/wave1-retest18` + `207f989` madde 4) · Çalıştırma: `-autoplaysmoke -screen-fullscreen 1 -screen-width 1920 -screen-height 1080`.
Kareler: `references/out/onizleme/r18_build/` (**36 kare**, yalnız 17:29 sonrası build çıktısı) + `smoke.log` (yalnız build koşusu). Sheet'ler: `C:\Users\tuna9\AppData\Local\Temp\opencode\qa18\screens_r18_build_sheets\`.
Not: Editor ve build aynı `persistentDataPath\AutoPlaySmoke\screenshots` klasörünü kullanıyor; build yalnız üzerine yazdığı kareleri yeniler. Eski Editor kareleri ayıklandı. Player'da diag modu kapalı olduğu için `b/c` varyant kareleri (01b, 09b–f, 12b–e, 13b, 14b–c, 16b–e, 17b–c, 23b–c, 26b–d, 27b–c) çekilmedi.

## Sonuç

- **VR13 metin ölçeği bulgularının tamamı build'de YOK.** PLAN sekmeleri/readiness satırları/sabit gider satırı, Ayarlar başlıkları + ses/çözünürlük yazıları, sıralama listesi, gazete (ikonlar, alıntı, künye, hava), personel paneli butonları, gardırop, rapor KEY METRICS — hepsi okunur ve hizalı. → `VISUAL_PUNCHLIST_r18_retest13.md` VR13-01…14 Editor smoke'a özgü (muhtemelen diag koşusunda ayar/A11y adımından sonra Editor oturumunda metin ölçeği birikiyor); oyuncuyu etkilemiyor. Editor tarafı ayrı, düşük öncelikli iş.
- Build smoke: **100 PASS / 9 FAIL** (Editor retest13: 156/0). FAIL'ler mekân gecesinde toplanıyor.

## Yeni bulgular

| ID | Şiddet | Kare / log | Bulgu |
|---|---|---|---|
| RB18-01 | S1 | `10_venue_night_crowd`, `06_venue_night`, `08_minigame`; log `FAIL night prep ready [tier1-night1]` | Gece 1 açılamıyor: PLAN "NOT READY · Clean the trash first", "1 pile to clean"; zeminde görünür çöp yığını yok, smoke `clean_trash` ×3 denedi, `trash: 1 pile(s) block cells`. Sonuç: `venue night opened` FAIL → mekân mini oyunları (Hi-Lo/Roulette/Slot/Blackjack `selected=False session=False`), instant event ikonu, gece raporu (90 sn bekleme) FAIL. Editor'de bu adım geçiyordu → build/Editor farkı veya zamanlama. |
| RB18-02 | S2 | log `FAIL night speed/pause controls` | Gece hız/duraklat kontrolleri: `3x=False pauseBtn=False` (RB18-01'in yan etkisi olabilir; gece açıldıktan sonra yeniden doğrulanmalı). |
| RB18-03 | S3 (bilgi) | `09_venue_plan`, `10` | Fiyatlar r18_attempt13'e göre yükselmiş (Barbut $1,200, Slot $1,000/-$45, Prize Wheel $2,200) — VR13-17 ile aynı; BAL18 kasıtlı mı doğrulanmalı. |

Önceki canlı oynanış bulguları (PT263-01 masa kapanmıyor, PT263-02 nitelik +/−, PT263-03 çip) `PLAYTEST_NOTES_r18_build263.md`'de; smoke bunları kodla tıkladığı için bu koşuda görünmez (madde 2 ile düzeltiliyor).

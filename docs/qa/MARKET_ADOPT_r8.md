# House Edge — Piyasa Görsel Dersleri Benimseme Durumu (MARKET_ADOPT r8)

> Tarih: 15 Aralık 2026 · Kaynak: `docs/qa/MARKET_VISUAL_RESEARCH.md` (MR-01…MR-20) · Kare kanıtı: `references/out/onizleme/r8/` = `%TEMP%\opencode\qa8\screens\` (35 PNG; `19_decision_card` yok) · Dayanak: `docs/qa/VISUAL_GATE_r8.md`, `docs/qa/VISUAL_PUNCHLIST_r8.md` (VP8-01…40)
> Durum ölçütü (r7 ile aynı): **UYGULANMIŞ** = karede görülüp ölçütü karşılıyor · **KISMEN** = kod/parça var, karede eksik/kanıtsız · **YOK** = karede yok veya etkisiz.

## 1. MR-01…MR-20 durum tablosu (r8 karelerine göre)

| ID | Öneri (kısa) | Durum | r8 kanıtı | Punch list |
|---|---|---|---|---|
| MR-01 | Modal zemin doluluğu ≤ %55–60 kuralı | **KISMEN** | `06/12_report` sütunları ~%65 boş; `18_ranking` modal içi en sık renk **%65,3**; `23_save_slots` L=10,7; buna karşılık `03_street_hand`, `05b`, `16/17`, `27` yapı olarak doldu | VP8-19, VP8-23, VP8-11 |
| MR-02 | Mekânda ambient kalabalık (≥8 chibi; tier2 ≥14, tier3 ≥18; her masada ≥1 oturan) | **KISMEN** | r7'de 0 chibi → r8: `06` ~5, `10` ~6–7, `25` ~6 (biri duvar içinden), `26` ~14; hiçbir masada oturan figür yok; hedeflerin altında | VP8-18, VP8-04 |
| MR-03 | Steam kapsül seti (231 px logo testi) | **YOK** | Repo/karelerde kapsül yok; ana menü logosu 231 px'te test edilmemiş | VP8-38 |
| MR-04 | HUD değer rulmanı + kapsül pop | **KISMEN** | `NumericPop`/`UiPopTween` kodda; r8 kareleri statik, ara değer/pop kanıtı yok (HUD 01–27) | VP8-35 |
| MR-05 | Katalog kartı etki çipleri + hover sembol açıklaması | **KISMEN** | PLAN kataloğunda `$400 · +4 Cap. +2 Att.` çipleri **var** (09/15/06/10/25/26); hover açıklaması yok; eşya ikonları 28–50 px | VP8-28, VP8-22 |
| MR-06 | Kazanç anı: uçan `+$X` + parçacık + ses | **YOK** | `13` düz `RESULT: LOST · PAYOUT $0 · NET -$25`; host içerikleri boş; uçan etiket/parıltı hiçbir karede yok | VP8-34, VP8-01 |
| MR-07 | NET PROFIT 0→değer sayacı + kart nabzı | **KISMEN** | `06/12` `-$86` / `+$363` sabit ve okunur; sayaç animasyonu kanıtı yok | VP8-35 |
| MR-08 | Sokak masasında el/kart yakın planı (Card Shark) | **KISMEN** | `03_street_hand` kartı 68×64→**98×128** büyüdü (R-13 170×236'nın %55'i); operatör eli/parmak beat'i yok | VP8-27, VP8-21 |
| MR-09 | Tier geçişinde ışık/zemin nabzı | **YOK** | Tier geçiş karesi yok; `25/26` sabit gece | VP8-39 |
| MR-10 | Sokakta altın `PLAY …` balonu + operatör kadrosu | **KISMEN** | 4 chibi + krem etiket var (r7'ye göre zeminde, temiz); altın `PLAY HI-LO` balonu yok; etiket kapsülleri hâlâ prop'tan büyük | VP8-26, VP8-37 |
| MR-11 | Harita rakip pinleri ikon-only; isim yalnız seçimde | **KISMEN** | `08_citymap` pinleri ikon+isim kapsülü birlikte (çakışma yok, `YOU (#4)` altın); 6 etiket haritayı dolduruyor | VP8-22 |
| MR-12 | Operatör tepkisi (kafa eğme/göz kırpma) | **YOK** | Operatörler sabit; tepki karesi yok | VP8-37 |
| MR-13 | Diegetic makine/masa üstü `+$120` chip'i | **YOK** | Gece karelerinde (06/10/25/26) eşya üstü etiket yok | VP8-36 |
| MR-14 | Telefon bildirim kartı (gece özeti) | **YOK** | Karede yok; araştırmada "SONRA" | — (SONRA) |
| MR-15 | Karakter podyum spot nabzı + karton hover zoom | **KISMEN** | `02*` podyum altın disk + arka sıcak spot glow var; nabız/hover zoom yok; BOSS PROFILE artık dolu | VP8-20 |
| MR-16 | Tier3 sahne performansı | **YOK** | `26_tier3_night`'ta ~14 chibi + 3 masa var; sahne/piyano/performansçı figürü ve ışık süpürmesi yok | VP8-32, VP8-18 |
| MR-17 | Yağmur + neon yansıma | **KISMEN** | `01/09/03/04/07` yağmur ve ıslak sokak görünür; neon yansıma/parıltı yok; `04` tooltip/lamba dengesi iyi | VP8-26 |
| MR-18 | Kapsül A/B testi | **YOK** | Kapsül üretilmemiş | — (SONRA) |
| MR-19 | Kapı raporuna "piyasa kontrolü" satırı | **UYGULANMIŞ** | `VISUAL_GATE_r8.md §5` her aile için "hangi piyasa oyunu gibi duruyor?" satırı içerir | VP8-33 (oto betik) |
| MR-20 | Otomatik ID/test adı grep taraması | **KISMEN** | Test adları temizlendi (`Lucky Tony / Tony`, `02` `No name yet`, `23` `Autosave — Tony`); `chip_stack_10_a` içinde `STR-008` sürüyor; grep/assert betiği yok | VP8-15, VP8-33 |

**Sayım:** UYGULANMIŞ **1** (MR-19) · KISMEN **11** (MR-01, 02, 04, 05, 07, 08, 10, 11, 15, 17, 20) · YOK **8** (MR-03, 06, 09, 12, 13, 14, 16, 18). r7'ye göre: `MR-02` YOK→KISMEN, `MR-08` YOK→KISMEN, `MR-06` KISMEN→YOK (host boş kaldı), `MR-15` KISMEN (aynı).

## 2. Önümüzdeki turlar için ilk 8 (YOK/KISMEN → punch list)

| # | MR | İş | Öncelik | Punch list bağı | Sahip / paket |
|---:|---|---|---|---|---|
| 1 | MR-02 | Mekân gecesi kalabalık + ışık: tier1 ≥8, tier2 ≥14, tier3 ≥18 görünür chibi, her masada ≥1 oturan; bloom/sis/ışık topu temizliği | **P0** | VP8-18, VP8-04 | [FIX-7] |
| 2 | MR-01 | Modal doluluk disiplini: `12_report` plan sızıntısı, `18_ranking` %65 düz, `23_save_slots` koyu/boş, `06/12` sütunları 5+5 satır | **P0** | VP8-13, VP8-23, VP8-11, VP8-19 | [YENİ-1] + [FIX-8] |
| 3 | MR-06 + MR-08 | Kazanç anı paketi: uçan `+$X`, 12 altın çubuk, Cash pulse, ses; sokak masasında kart 160×210 + operatör eli beat'i | **P0** | VP8-34, VP8-27 | [FIX-6] + [YENİ-1] |
| 4 | MR-04 + MR-07 | HUD Cash/Rep rulmanı (0,3 sn) + kapsül pop; rapor `NET PROFIT` 0→değer 0,4 sn + kart nabzı; ara kare kanıtı | **P1** | VP8-35 | [YENİ-1] |
| 5 | MR-10 + MR-12 | Altın `PLAY HI-LO` balonu + prop'a bağlı etiketler + her masada 1 operatör/2 oyuncu + operatör tepki karesi | **P1** | VP8-26, VP8-37 | [YENİ-2] |
| 6 | MR-05 + MR-13 | Katalog kartı hover sembol açıklaması + eşya reframe (%78 zoom); gece eşya üstü diegetic `+$120 tonight` chip'i | **P1** | VP8-28, VP8-36 | [ART-P8] + [FIX-7] |
| 7 | MR-03 | Steam kapsül seti (460×215, 231×87, 600×900) + 231 px logo okunurluk testi | **P1** | VP8-38 | [YENİ-4] |
| 8 | MR-20 + MR-09 | `tools/qa/visual_id_scan.py` (STR-/Smoke/Unnamed/first_ + E6/white assert) + tier geçiş ışık nabzı kare kanıtı | **P1** | VP8-33, VP8-39, VP8-15 | [YENİ-5] + [FIX-7] |

> **Sıra gerekçesi:** 1–2 olmadan gece/rapor kareleri kapıya giremez (E6/white + sızıntı + ışık); 3–4 Balatro/ref R-09/R-13 dersinin en ucuz somut karşılığıdır (`CoinBurst`/`NumericPop` altyapısı var, host görünümleri VP8-01 ile açılınca anında görünür); 5–8 sahne/ürün/otomasyon katmanıdır. MR-11 (ikon-only pin), MR-16 (tier3 sahne), MR-17 (neon yansıma), MR-14/15/18 bir sonraki tura (r9) bırakıldı; punch list'te P1/P2 olarak duruyor.

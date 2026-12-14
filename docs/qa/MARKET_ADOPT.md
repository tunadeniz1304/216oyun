# House Edge — Piyasa Görsel Dersleri Benimseme Durumu (MARKET_ADOPT)

> Tarih: 15 Aralık 2026 · Kaynak: `docs/qa/MARKET_VISUAL_RESEARCH.md` (MR-01…MR-20) · Kare kanıtı: `references/out/onizleme/r7/` (35 kare) · Dayanak: `docs/qa/VISUAL_GATE_r7.md`, `docs/qa/VISUAL_PUNCHLIST_r7.md`
> Durum ölçütü: **UYGULANMIŞ** = karede görülüp ölçütü karşılıyor · **KISMEN** = kod/parça var, karede eksik/kanıtsız · **YOK** = karede yok veya etkisiz.

## 1. MR-01…MR-20 durum tablosu (r7 karelerine göre)

| ID | Öneri (kısa) | Durum | r7 kanıtı | Punch list |
|---|---|---|---|---|
| MR-01 | Modal zemin doluluğu ≤ %55–60 kuralı | **KISMEN** | Kural `VISUAL_GATE.md` (g) ve `VISUAL_GATE_r7.md` §2'de ölçülüyor; uygulama zayıf: `18_ranking` ~%90 boş, host/kayıt/mini masa panelleri ~%50–65 boş | VP7-21, VP7-25, VP7-37 |
| MR-02 | Mekânda ambient kalabalık (≥8 chibi, her masada ≥1 figür) | **YOK** | `06, 06b, 10, 25, 26` karelerinde host sahneyi kapatıyor; ekranlarda **0 chibi** görünür — kare kanıtı yok | VP7-01, VP7-30 |
| MR-03 | Steam kapsül seti (231 px logo testi) | **YOK** | Repo/karelerde kapsül yok; ana menü 231 px'te test edilmemiş | VP7-45 |
| MR-04 | HUD değer rulmanı + kapsül pop | **KISMEN** | `NumericPop`/`UiPopTween`/`CoinBurst` kodda var; r7 kareleri statik, iki kare arası ara değer/pop kanıtı yok | VP7-39 |
| MR-05 | Katalog kartı etki çipleri + hover sembol açıklaması | **KISMEN** | `12_report` arkasındaki plan kartlarında `+6 Cap. +2 Att.` çipleri görünür; hover açıklaması yok, kart görselleri ~%3–6 doluluk | VP7-44, VP7-31 |
| MR-06 | Kazanç anı: uçan `+$X` + parçacık + ses | **KISMEN** | `08_minigame`'de yalnız düz `RESULT: LOST · PAYOUT $0 · NET -$25`; uçan etiket/parıltı karede yok (GÖRÜNMEZ) | VP7-40 |
| MR-07 | NET PROFIT 0→değer sayacı + kart nabzı | **KISMEN** | `06/12`'de `- $68 / -$253` sabit; animasyon kanıtı yok | VP7-41 |
| MR-08 | Sokak masasında el/kart yakın planı (Card Shark) | **YOK** | Kart 68×64 px düz J♠, el/parmak beat'i yok | VP7-06 (kart büyütme), YENİ-2 (P1 öneri) |
| MR-09 | Tier geçişinde ışık/zemin nabzı | **YOK** | Tier geçiş karesi yok; tier1/2/3 sahnesi host altında | VP7-46 |
| MR-10 | Sokakta altın `PLAY …` balonu + operatör kadrosu | **KISMEN** | Operatör chibileri + krem etiket var; altın balon yok, etiket kapsülleri 242–252 px prop'tan büyük; her masa boş | VP7-10, VP7-42, VP7-35 |
| MR-11 | Harita rakip pinleri ikon-only; isim yalnız seçimde | **KISMEN** | `08_citymap` pinleri ikonlu kapsül + isim birlikte; çakışma yok (iyi) ama 6 etiket haritayı dolduruyor | VP7-47 |
| MR-12 | Operatör tepkisi (kafa eğme/göz kırpma) | **YOK** | Operatörler sabit; kazanç anı karesi yok | VP7-42 |
| MR-13 | Diegetic makine/masa üstü `+$120` chip'i | **YOK** | Hiçbir karede masa üstü etiket yok (mekân gecesi de görünmüyor) | VP7-43 |
| MR-14 | Telefon bildirim kartı (gece özeti) | **YOK** | Karede yok; araştırmada "SONRA" | — (SONRA) |
| MR-15 | Karakter podyum spot nabzı + karton hover zoom | **KISMEN** | `02*` altın podyum var; spotlight/animasyon yok, BOSS PROFILE kartı boş | VP7-19, VP7-33 |
| MR-16 | Tier3 sahne performansı | **YOK** | `26_tier3_night` host yığını; ne sahne ne figür görünür | VP7-46 |
| MR-17 | Yağmur + neon yansıma | **KISMEN** | `03/04/07`'de yağmur çizgileri ve ıslak sokak görünür; neon yansıma/parlamaları yok (lamba aşırı poz) | VP7-08 |
| MR-18 | Kapsül A/B testi | **YOK** | Kapsül üretilmemiş | — (SONRA) |
| MR-19 | Kapı raporuna "piyasa kontrolü" satırı | **UYGULANMIŞ** | `VISUAL_GATE_r7.md §5` her ekran ailesi için piyasa karşılığı satırı içerir; kabul ölçütü r8'de zorunlu kılınmalı | VP7-48 |
| MR-20 | Otomatik ID/test adı grep taraması | **YOK** | r7 karelerinde hâlâ `Unnamed "?"` (02), `Smoke Tester"Smoke"`/`Venue: Smoke Club` (02c), `Smoke Tester (YOU)` (08, 18, 24), `Smoke` (23); betik yok | VP7-48, VP7-49, VP7-19 |

**Sayım:** UYGULANMIŞ **1** (MR-19) · KISMEN **9** (MR-01, 04, 05, 06, 07, 10, 11, 15, 17) · YOK **10** (MR-02, 03, 08, 09, 12, 13, 14, 16, 18, 20).

## 2. Bu döngüde yapılması gereken ilk 8 (YOK/KISMEN → punch list)

| # | MR | İş | Öncelik | Punch list bağı | Sahip / paket |
|---:|---|---|---|---|---|
| 1 | MR-02 | Mekân gecesinde ambient kalabalık (tier1 ≥8, tier2 ≥14, tier3 ≥18 chibi; her masada oturan) + kare kanıtı | **P0** | VP7-01, VP7-30 | FIX-1 (host) → YENİ-1 (kalabalık) |
| 2 | MR-20 | Test/geliştirici adı taraması ve temizliği (`Unnamed`, `Smoke Tester`, `Smoke Club`, `Smoke`, `STR-`) + otomatik FAIL betiği | **P0** | VP7-48, VP7-49, VP7-19 | FIX-4 + YENİ-1 |
| 3 | MR-06 | Kazanç anı paketi: uçan `+$X` etiketi + 12 altın çubuk + cash pulse + ses (mini masa ve host) | **P0** | VP7-40 | FIX-1 |
| 4 | MR-04 | HUD Cash/Reputation sayaç yuvarlama (0,3 sn) + kapsül pop (1→1,06→1) | **P0** | VP7-39 | FIX-3 |
| 5 | MR-07 | Rapor `NET PROFIT` 0→değer 0,4 sn + kart nabzı (ara kare kanıtı) | **P0** | VP7-41 | FIX-3 |
| 6 | MR-13 | Mekân masa/makine üstü diegetic `+$120 tonight` chip'i (host kapanınca görünür) | **P1** | VP7-43 | FIX-1 / YENİ-1 |
| 7 | MR-10 + MR-12 | Altın `PLAY HI-LO` balonu + operatör tepki karesi (2 kare kafa/göz) + her masada 1 operatör + 2 oyuncu chibi | **P1** | VP7-42, VP7-10 | FIX-2 |
| 8 | MR-03 | Steam kapsül seti (460×215, 231×87, 600×900) + 231 px logo okunurluk testi | **P1** | VP7-45 | YENİ-4 / pazarlama |

> Sıra gerekçesi: 1–2 olmadan hiçbir mekân/gece karesi kapıya giremez ve test adı `a` ihlali sürer; 3–5 Balatro/ref R-09/R-13 dersinin en ucuz somut karşılığıdır (kod altyapısı `NumericPop`/`CoinBurst` zaten var); 6–8 sahne/ürün katmanıdır. MR-08 (el yakın planı), MR-09 (tier ışık nabzı), MR-14/16/18 (telefon, sahne figürü, kapsül A/B) bir sonraki tura bırakıldı; MR-11/15/17 cila maddeleri punch list'te P2 olarak duruyor.

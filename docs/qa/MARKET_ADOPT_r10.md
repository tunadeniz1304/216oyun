# House Edge — Piyasa Dersi Uyarlama Tablosu r10 (MARKET ADOPT)

> Tarih: 15 Aralık 2026 · Kaynak: `docs/qa/MARKET_VISUAL_RESEARCH.md` (MR-01…MR-20) · Kare kanıtı: `%TEMP%\opencode\qa10\screens\*.png` (42) · Dayanak: `VISUAL_GATE_r10.md`, `VISUAL_PUNCHLIST_r10.md`, `ART_INSCENE_AUDIT_r10.md`
> Durum: **UYGULANMIŞ** = karede ölçülebilir; **KISMEN** = yapı var, dersin özü yok; **YOK** = karede iz yok.

## 1. MR-01…MR-19 durumu (r10 karelerine göre)

| MR | Ders (kısa) | r9 | **r10** | Kanıt / neden |
|---|---|---|---|---|
| MR-01 | Modal zemin doluluğu ≤%60, "no fat" | KISMEN | **KISMEN** | `06` NET LOSS kırmızı + kasa mutabık, `12` NET PROFIT yeşil + mutabık, `18` tablo 4 gerçek satırla dolu; buna karşılık `06/12` INCOME hâlâ 1 satır + %45–55 boş, `09/25b/26b` toast kutusu 322×159 (3 tek satır). VP10-20. |
| MR-02 | Her masada ≥1 oturan + ambient kalabalık (tier1 ≥8) | KISMEN | **KISMEN** | `06` ~8, `10` ~10, `25` ~8, `26b` ~13 chibi; PLAN kapalı olduğu için sahne ilk kez tam görünür. Oturan müşteri yok (`*_sit_01` sprite'ları kullanılmıyor), bar/giriş rolleri yok; 26 gece karesi karar kartıyla örtülü. VP10-17. |
| MR-03 | Steam kapsül seti (460×215 + 231×87 + hero), tek yüz + logo | YOK | **YOK** | `01` tek ekran; kapsül/kit yok. |
| MR-04 | HUD değer rulmanı (Cash 0,3 sn sayarak) | YOK | **YOK** | `06/12` statik değer; animasyon izi yok. VP10-19. |
| MR-05 | Katalog kartı etki çipleri + hover açıklaması | KISMEN | **KISMEN** | `09/25b` kartları 224×196, görsel ~%57, adlar tam (`Street Craps Table`), fiyat/bakım okunur; ama `+4 Cap. +2 Att.` hâlâ düz metin, ikon/çip/hover açıklaması yok; `26b` DECOR kartları minik ikon + `TH` (VP10-09/24). |
| MR-06 | Kazanç paketi: kart üstü `+$X`, parçacık, ses | KISMEN | **KISMEN** | `13b` `RESULT: WON · PAYOUT $50 · NET +$25` satırı + `13/13b` `TOTAL WIN +$25`; kart pop/parçacık/çip animasyonu yok. VP10-19. |
| MR-07 | Rapor NET PROFIT sayacı + kart nabzı | YOK | **YOK** | `12` NET PROFIT kartı yeşil ve kasa mutabık; sayan değer/nabız yok. |
| MR-08 | Sokak mini masada operatör eli yakın plan | KISMEN | **KISMEN** | `03_hand` kartı ~153×217 (R-13 150×210 hedefi ✓), A♠ net, Higher/Lower okunur; operatör eli/parmak beat'i ve `05` boş çuha düzeni yok. |
| MR-09 | Tier geçişinde 1,2 sn ışık nabzı | YOK | **YOK** | `25/26` geçiş karesi yok; sabit rig. |
| MR-10 | Sokakta altın `PLAY HI-LO` balonu | YOK | **UYGULANMIŞ** | `04_street_scene`: Hi-Lo hover'ında altın `PLAY` hapı + tooltip; R-18'deki "PLAY HI-LO" tam balon/ikon değil (P9 cila VP10-18/25). |
| MR-11 | Şehir pinleri ikon-only, isim yalnız seçimde | YOK | **YOK** | `08` 6 pin + sürekli isim kapsülü; `08` r9 ile piksel-özdeş. |
| MR-12 | Operatör tepkisi (kafa eğme/göz kırpma) | YOK | **YOK** | Statik chibi; 2-frame reaksiyon yok. |
| MR-13 | Diegetic makine/masa kazanç etiketi | YOK | **YOK** | Masaların üstünde `+$120` chip'i yok; `EVENT LOG` UI'da; `06b` dünya pini bile yok (VP10-05). |
| MR-14 | Telefon bildirim kartı | YOK | **YOK** | Telefon UI yok; gazete var. |
| MR-15 | Podyum spot nabzı + karton hover zoom | YOK | **YOK** | `02/02b/02c` statik podyum/karton. |
| MR-16 | Tier3 sahnede performans figürü | YOK | **YOK** | `26b`'de sahne/avize/bar yok (DECOR katalogda; P8/FIX-20). |
| MR-17 | Yağmur + neon yansıması | KISMEN | **KISMEN** | `03/04/07` yağmur çizgileri + ıslak sokak var; neon yansıması yok. |
| MR-18 | Kapsül A/B testi | YOK | **YOK** | Kapsül seti yok. |
| MR-19 | Kapı raporunda piyasa karşılaştırma satırı | UYGULANMIŞ | **UYGULANMIŞ** | `VISUAL_GATE_r10.md` §8 + bu tablo. |

**Sayım (MR-01…MR-19): UYGULANMIŞ 2 (MR-10, MR-19) · KISMEN 6 (MR-01, 02, 05, 06, 08, 17) · YOK 11 (03, 04, 07, 09, 11, 12, 13, 14, 15, 16, 18).**
MR-20 (ham ID/test adı taraması): **UYGULANMIŞ** — `blocked_by_trash`/`STR-`/`Smoke`/`first_` karelerde yok; lint 42 karede eksik/duplicate-dışı ERROR üretmedi; buna karşılık stale toast ve boş öğretici kartı metin hijyeni değil UI hijyeni olarak VP10-02/03'te açık.
r9'a göre değişen: MR-10 YOK→UYGULANMIŞ; MR-01/02/05/06/17 KISMEN (aynı bant, kanıt güçlendi); geri kalanı aynı.

## 2. Sıradaki ilk 6 öneri ve [YENİ] bağlantısı

| # | MR | Somut ilk adım | [YENİ]/paket | Kapıya etkisi |
|---:|---|---|---|---|
| 1 | MR-01 | `06/12` income+expense'i sabit 5+5 satıra çıkar (0 değerler soluk), `18` başlığını gece 8'de "Week 1 · Posted night 7" yap; rapor+karar tek modal kuyruğu | **[YENİ-5]** + **[FIX-18]** + **[FIX-17]** | VP10-01, VP10-10, VP10-20; `06/12/18` P2/P1 |
| 2 | MR-06 | Sonuç satırına kart üstü `+$X` etiket + 0,3 sn altın parçacık + çip sesi (`NumericPop`/`CoinBurst` altyapısı mevcut); seçili fişi altın halkayla vurgula | **[YENİ-3]** | VP10-16, VP10-19; `13/13b/14/08c/08` P1/P2 |
| 3 | MR-05 | Katalog kartına 20 px etki ikonu + kapsül; hover'da tek satır açıklama ("Charisma = daha iyi bahisler"); DECOR kartlarında `ui_rp3_card_*` görselleri + `TH` yerine tema sprite'ı | **[YENİ-14]** + **[FIX-20]** | VP10-09, VP10-24; `09/25b/26b` P2/P1 |
| 4 | MR-07 | `NET PROFIT` değerini 0→değer 0,4 sn count-up + kart scale 1,04→1,00; `NET LOSS` kırmızıda aynı nabız | **[YENİ-5]** | `12/06` cila; P2 |
| 5 | MR-02 + MR-13 | Tier başına ambient roller (bar 2, giriş 1, seyirci 2) + `*_sit_01` oturan müşteriler + masa üstü diegetic `+$X` chip; Tier3 default bar/avize/sahne | **[P8]** + **[FIX-20]** | VP10-17, VP10-19; `06/10/25/26` doluluk |
| 6 | MR-10 | Sokak hover'ını "PLAY" hapından tam altın `PLAY HI-LO` balonuna (ikon + 16–18 px bold + ok) yükselt; etiket kapsüllerini 24+14 px'e küçült, High-card lamp'ı büyüt | **[P9]** + **[P8]** | VP10-18, VP10-25; `03/04/07` P1/P2 |

**Sıra gerekçesi:** 1–4 hem görsel kapı P0/P1'lerini (rapor/karar kuyruğu, ranking metni, 26b DECOR, mini oyun seçili fiş) hem piyasa hissini aynı anda düzeltir; 5–6 P8/P9 asset teslimlerine bağlı ve daha pahalı. MR-03/18 (kapsül) ile MR-14/15/16 (telefon/podyum/sahne) P9/P8 işi bittiğinde yeniden değerlendirilir.

## 3. Tek cümlelik piyasa hükmü

- `08_citymap` Two Point overlay disiplinine, `20_newspaper` Dave/Cassette nesne metaforuna, `26b` (13 chibi + kırmızı halı) Tavern Master kalabalığına en yakın; `13/13b/14/14b/08c` hâlâ Balatro'nun "her şey bir nesne + juice" disiplinine uzak (yüz kartları yarım, seçili fiş yok, SPIN düz bar); `03/04` Liar's Bar'ın masa yakın planına altın `PLAY` hapı ve 153×217 kartla bir adım yaklaştı, öğretici gövdesi olmadan tam olmuyor.

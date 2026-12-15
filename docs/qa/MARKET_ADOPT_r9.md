# House Edge — Piyasa Dersi Uyarlama Tablosu r9 (MARKET ADOPT)

> Tarih: 15 Aralık 2026 · Kaynak: `docs/qa/MARKET_VISUAL_RESEARCH.md` (MR-01…MR-20) · Kare kanıtı: `%TEMP%\opencode\qa9\screens\*.png` (37) · Dayanak: `VISUAL_GATE_r9.md`, `VISUAL_PUNCHLIST_r9.md`, `ART_INSCENE_AUDIT_r9.md`
> Durum: **UYGULANMIŞ** = karede ölçülebilir; **KISMEN** = yapı var, dersin özü yok; **YOK** = karede iz yok.

## 1. MR-01…MR-20 durumu (r9 karelerine göre)

| MR | Ders (kısa) | Durum r9 | Kanıt / neden |
|---|---|---|---|
| MR-01 | Modal zemin doluluğu ≤%60, "no fat" | **KISMEN** | `12` income 1 satır + ~55% boş; `18` tablo iskeleti + alt %35 boş; `06` income 1 satır; buna karşılık `03/05b/16/17/27` yapısal olarak dolu |
| MR-02 | Her masada en az 1 oturan + ambient kalabalık (tier1 ≥8) | **KISMEN** | 06 ~9, 10 ~10, 25 ~8, 26 ~13; 25/26 hedefin altında; bar/giriş rolleri yok |
| MR-03 | Steam kapsül seti (460×215 + 231×87 + hero), tek yüz + logo | **YOK** | `01` tek ekran; kapsül/kit yok; logo sprite var, kapsül kompozisyonu yok |
| MR-04 | HUD değer rulmanı (Cash 0,3 sn sayarak) | **YOK** | `01/06/12` statik değer; animasyon izi yok |
| MR-05 | Katalog kartı etki çipleri + hover açıklaması | **KISMEN** | Kartlarda `+6 Cap. +2 Att.` düz metin; ikon/çip/hover yok |
| MR-06 | Kazanç paketi: kart üstü `+$X`, parçacık, ses | **KISMEN** | `13` `RESULT: WON · PAYOUT $50 · NET +$25` satırı var; kart pop/parçacık/çip animasyonu yok |
| MR-07 | Rapor NET PROFIT sayacı + kart nabzı | **YOK** | `12` statik `+$75`; sayan değer yok |
| MR-08 | Sokak mini masada operatör eli yakın plan | **KISMEN** | `03` kart ~100×145 (R-13 170×236); el/parmak beat'i yok |
| MR-09 | Tier geçişinde 1,2 sn ışık nabzı | **YOK** | `25/26` geçiş karesi yok; sabit rig |
| MR-10 | Sokakta altın `PLAY HI-LO` balonu | **YOK** | `03/04` krem kapsül + tooltip; altın balon yok |
| MR-11 | Şehir pinleri ikon-only, isim yalnız seçimde | **YOK** | `08` 6 pin + sürekli isim kapsülü; çakışma yok ama gürültü var |
| MR-12 | Operatör tepkisi (kafa eğme/göz kırpma) | **YOK** | Statik chibi; 2-frame reaksiyon yok |
| MR-13 | Diegetic makine/masa kazanç etiketi | **YOK** | Masaların üstünde `+$120` chip'i yok; `EVENT LOG` UI'da |
| MR-14 | Telefon bildirim kartı | **YOK** | Telefon UI yok; gazete var |
| MR-15 | Podyum spot nabzı + karton hover zoom | **YOK** | `02/02b/02c` statik podyum/karton |
| MR-16 | Tier3 sahnede performans figürü | **YOK** | `26`'da sahne yok (P8 eşya) |
| MR-17 | Yağmur + neon yansıması | **KISMEN** | `03/04` yağmur çizgileri var; neon yansıması yok |
| MR-18 | Kapsül A/B testi | **YOK** | Kapsül seti yok |
| MR-19 | Kapı raporunda piyasa karşılaştırma satırı | **UYGULANMIŞ** | `VISUAL_GATE_r9.md` §5 + bu tablo |
| MR-20 | Rapor öncesi ham ID/test adı taraması | **KISMEN** | Lint + `(a)` var; `blocked_by_trash` hâlâ 5 karede (VP9-03) |

**Sayım (MR-01…19): UYGULANMIŞ 1 · KISMEN 6 · YOK 12.** MR-20 ayrıca KISMEN.
r8'e göre: MR-02 KISMEN (aynı), MR-05 KISMEN (etki metni geldi), MR-06 KISMEN (sonuç satırı), MR-17 KISMEN (aynı), MR-19 UYGULANMIŞ (aynı). MR-03/04/07/09/10/11/12/13/14/15/16/18 hâlâ YOK.

## 2. İlk 8 öneri ve paket bağlantısı

| # | MR | Somut ilk adım | Paket | Kapıya etkisi |
|---:|---|---|---|---|
| 1 | MR-01 | `12` income/expense'i 5+5 sabit satıra çıkar; `18` tabloyu Night 8'de doldur; `06` kasa mutabakatı | **[YENİ-5]** + **[YENİ-4]** | VP9-16, VP9-20; `06/12/18` P1 |
| 2 | MR-02 | Tier başına ambient rolleri (bar 2, giriş 1, seyirci 2); 25'e +4, 26'ya +3 chibi | **[P8]** | `25/26` doluluk; VP9-18 |
| 3 | MR-05 | Katalog kartına 24 px etki ikonu + kapsül; hover'da tek satır açıklama | **[FIX-11]** | VP9-08; `09/15` P1 |
| 4 | MR-06 | Sonuç satırına `+$X` kart üstü etiket + 0,3 sn altın parçacık + çip sesi | **[YENİ-3]** | VP9-21; `08/13/14/08c` |
| 5 | MR-07 | `NET PROFIT` 0→değer 0,4 sn count-up + kart scale 1,04→1,00 | **[YENİ-5]** | `12` cila; P2 |
| 6 | MR-10 | Sokak hover'ında altın `PLAY HI-LO` balonu; etiketi 24+14 px'e küçült | **[P9]** + **[FIX-13]** | VP9-27; `03/04/07` |
| 7 | MR-11 | Şehir pinlerinde isim yalnız seçimde; ikon-only + tooltip | **[YENİ-4]** | `08` P2; pin gürültüsü |
| 8 | MR-13 | Masa/makine üstüne diegetic `+$X` chip'i; HUD azaldıkça nesnede yaşasın | **[YENİ-3]** | `06/10/25/26` P2 |

**Sıra gerekçesi:** İlk 4 madde hem görsel kapıyı (P0/P1) hem piyasa hissini aynı anda düzeltiyor; 5–8 daha ucuz cila. MR-03/18 (kapsül) ve MR-14/15/16 (telefon/podyum/sahne) P9/P8 asset'lerine bağlı olduğu için sonraya bırakıldı.

## 3. Tek cümlelik piyasa hükmü

- `08_citymap` Two Point disiplinine, `20_newspaper` Dave/Cassette nesne metaforuna, `26_tier3` Tavern Master kalabalığına en yakın; `13/14/08c` Balatro'nun "her şey bir nesne" disiplinine, `03/04` ise Liar's Bar'ın masa yakın planına hâlâ uzak.

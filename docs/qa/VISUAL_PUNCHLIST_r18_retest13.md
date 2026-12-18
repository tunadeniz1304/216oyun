# Görsel Punchlist — r18 / retest13

Tarih: 18 Aralık 2026 · Dal: `qa/wave1-retest18` (`92f0f49`) · Kaynak kareler: `references/out/onizleme/r18/` (74 kare, 1920×1080), sheet'ler `C:\Users\tuna9\AppData\Local\Temp\opencode\qa18\screens_retest13_sheets\`.
İnceleyen: orkestratör (görsel analiz). Bu dosya yalnız bulgudur; düzeltme ayrı fix ajanındadır.

## Özet

Sahne/karakter/mini oyun sanatı sağlam. Neredeyse tüm UI panellerinde metin **tasarlanandan ~1.2–1.3× büyük** render ediliyor; sonuç: kırpılma, üst üste binme, sabit genişlikli kutulardan taşma ve bazı etiketlerin hiç görünmemesi (muhtemelen sığmadığı için gizlenen/0 yüksekliğe düşen TMP). Tek ortak kök neden şüphesi: `b2fc072..a12b3d3` aralığında A11Y büyük entegrasyonu (`UiA11y` / runtime metin ölçeği / CanvasScaler / `UiTheme`) — Text size ayarı `100%` seçiliyken bile ölçek uygulanıyor gibi.

## Bulgular

| ID | Şiddet | Ekran / kare | Bulgu |
|---|---|---|---|
| VR13-01 | S1 | Tüm paneller | **Ortak kök:** metin ölçeği büyük. Kanıt: `09_venue_plan` PLAN sekmeleri ve kart başlıkları ("TABLE", "SLOT") dev punto; `17_staff_panel` isim/rol/maaş satırları satır yüksekliğini aşıyor; `27_settings` Text size = 100% seçili. |
| VR13-02 | S1 | `27_settings`, `27b`, `27c` | AUDIO/DISPLAY/GAMEPLAY/ACCESSIBILITY bölüm başlıkları yok (yalnız ikon + çizgi). Ses kaydırıcı etiketleri (Master/Music vb.) ve değer kutuları boş. Çözünürlük/görüntü kartlarında yazı yok. Fullscreen satırı var. |
| VR13-03 | S1 | `09_venue_plan`, `09b–09f`, `15`, `25b`, `26b`, `26d` | PLAN "READY TO OPEN?" altındaki 5 kontrol satırı yalnız ikon + boş bar; metin yok. Sekmeler kırpık: `COMFOR`, `INFRASTRUCTU`, `ROO`, `RENOV`, `STA`, `FINAI`, `CITY MAI`. "GUESTS/REVENUE/NET" etiketleri kutudan taşıyor, değer yok. |
| VR13-04 | S1 | `18_ranking`, `18b_ranking_after_week` | "Week 2 live standings" listesi tamamen boş (yalnız renkli şeritler); rakip/sıra/değer metni yok. |
| VR13-05 | S2 | `12`, `12b`, `12c`, `12d`, `12e`, `06_street_report` | KEY METRICS bloğu: "TONIGHT" başlığı ile "Reputation/Heat/Customer Trust" satırları üst üste; değerler ("No change", "+2%") hizasız. Gider kalemleri yalnız ikon, etiket yok. Gelir satırı `Gaming re…` kırpık. `12b` `$40,000` gider kaleminin adı yok. |
| VR13-06 | S2 | `17_staff_panel`, `17b`, `17c` | Aksiyon butonları `L…`, `Bon…`, `Rais…`, `As…`, `F…`; maaş `$42/night` kutudan taşıyor; "Candidates (2)" başlığında sayı metnin üstüne biniyor; "Assi" (Assign) kırpık; masa etiketi `Hi-Lo T` kesik. |
| VR13-07 | S2 | `20_newspaper` | 4 boş ikon kutusu (sağ sütun), alıntı `"The harbor n…` kesik, gövde metni kesik, `WEAT` (weather) kırpık, künye/tarih yok. |
| VR13-08 | S2 | `16_wardrobe`, `16b–16e` | Satır fiyat/prestij rozetleri `+20 Pre`, `+35 Pre` kırpık; sağ detay metni `In your …`, `Needs B…` kesik; alt butonlar `Lock…`, `Rem…`. |
| VR13-09 | S2 | Mini oyunlar `03_street_hand`, `05*`, `05b`, `05c`, `05g`, `05h` | `CHEAT (KEYBO…`, `HAND IN PROG…` kırpık; ipucu satırı `Pays 2×, a 7 refunds. Pick a side an…` kesik. |
| VR13-10 | S2 | `01_mainmenu`, `09_continue`, `27*` | "NO SAVE YET" rozeti iki satıra bölünüp kutudan taşıyor; alt uyarı "This game is fiction…" ve sürüm `v0.1.13` + `1` iki satıra bölünmüş, kutu dışına taşıyor. |
| VR13-11 | S2 | `03_tutorial`, `04_street_scene`, `21_phone` | Sağ alt "Night 1 · Hands left 12/12" etiketi ikinci satırla üst üste. |
| VR13-12 | S2 | `02_character`, `02b–02d` | Sol panel değerleri `Hai…`, `Fac…`, `Ski…`, `Out…`; sekmeler `GEN…`, `IDEN…`, `ATTR…`, `CON…`; sağ "BOSS PROFILE" açıklama satırları üst üste. |
| VR13-13 | S2 | `08_citymap`, `08b`, `24` | Alt "VIEW" sekmeleri `CA… / MA… / SE…` kırpık; hedef kartları `Hold $500 in ca…`, `Pull off 3 street…`; `24` satırları `New ve…`, `Transp…`, `Cash a…`. |
| VR13-14 | S2 | `23_save_slots`, `23c` | Satır rozetleri üst üste (`NIGHT` + isim + mekân + para); `23c` SETTINGS paneli arkada SAVED TO SLOT ile çakışıyor. |
| VR13-15 | S3 | `13`, `13b`, `14*` | Blackjack masası "BLACKJACK PAYS 3:2" — HANDOFF'a göre varsayılan varyant 6:5 (metin/veri çelişkisi, BAL18). Rulet "WINNING / BET / TOTAL" etiketi `WINNINGBETTOTAL W` olarak birleşik/kırpık. |
| VR13-17 | S3 (bilgi) | `09_venue_plan` vs `r18_attempt13/09_venue_plan` | Fiyatlar retest12'ye göre değişmiş: Barbut $300→$1,200, Slot $800→$1,000 (upkeep -$15→-$45/n), Prize Wheel $1,000→$2,200; ITEM UPKEEP $15→$45. BAL18 kasıtlı denge değişikliği mi, doğrulanmalı (metin ölçeği fix'inin kapsamı DEĞİL). |
| VR13-16 | S3 | `26c_tier3_decor_selected` | Dekor yerleştirme modunda mekân neredeyse tamamen kararıyor (ghost dışında sahne görünmüyor). |

## Fix için kabul kriteri (VR13-01 kök)

- Text size = 100% iken metin ölçeği 1.0 olmalı; panel metinleri retest12 (`references/out/onizleme/r18_attempt13/`) karelerindeki boyuta dönmeli.
- VR13-02/03/04 etiketleri yeniden görünür olmalı.
- 115%/130% seçimi çalışmaya devam etmeli; mevcut EditMode testleri geçmeli.
- Doğrulama ayrı QA adımında yeni smoke + kare ile yapılır.

# House Edge — Görsel Kapı Bağımsız Denetimi (Tur r10)

> Tarih: 15 Aralık 2026 · Rol: bağımsız sanat yönetmeni / UI denetçisi (dördüncü ölçüm; kalibre kapı **v2**)
> Taban: `origin/main` @ `f7ada85` (FIX-11…FIX-16 + TOOL-1) · Kareler: `%TEMP%\opencode\qa10\screens\*.png` (**42 PNG**, 1920×1080; QA r10 turu; byte-özdeş çift yok)
> Yöntem: 42 karenin tamamı `read` ile açılıp gözlendi; 14 kritik bölge tam çözünürlükte kırpılıp tekrar bakıldı; 16 referans (R-04/05/07/08/09/10/11/12/13/14/15/16/17/18/19/20/21) yan yana karşılaştırıldı; ölçümler Pillow + numpy + scipy ile bu kareler üzerinde alındı (L, doygunluk, düz3, kenar, `#E6E6E6` en büyük bileşen, saf beyaz blok, r9→r10 MAD, bölgesel maskeler, metin/panel sınır kutuları). Unity açılmadı; gerçek fare/klavye kullanılmadı. Kök nedenler `origin/main` @ `f7ada85` kaynak dosyalarından + paket kaynağından okundu.
> İlgili: `VISUAL_PUNCHLIST_r10.md` (VP10-01…26), `ART_INSCENE_AUDIT_r10.md`, `MARKET_ADOPT_r10.md`, `SMOKE_BUGS_wave1_r10.md`, `SCREENSHOT_LINT_r10.md` (qa dalı), `VISUAL_GATE.md` (v2 kalibrasyon).
> Not: P7/P8/P9 teslimleri henüz gelmedi (chip_stack_10, ui_newspaper_template_a, card_faces, dec_* illüstrasyonları, chr_player katmanları beklemede); FIX-17/18/19/20 çalışmaları bu commit'te yok. Kapsamlarına giren maddeler punch list'te etiketlendi.

---

## 0. Yönetici özeti

- **Puan ortalamam: 125 / 42 = 2,98 / 5.** Ortak 37 karede 111 / 37 = **3,00** (r9 bağımsız 3,00 ile aynı). Yeni 5 b-kare: 14 / 5 = 2,80 (`13b` 3, `14b` 2, `16b` 3, `25b` 3, `26b` 3).
- **Kalibre kapı v2: 28 / 42 GEÇTİ (%66,7).** r9'da 16 / 37 (%43) idi; **ortak 37 karede 16 → 27 (+11 net)**. QA r10'un kendi v2 sayımı 39/42; fark 11 karede benim ek bulgularım + 7 karede öğretici boşluğunu P0 saymam (aşağıda §5'te tek tek).
- **P0: 7 · P1: 11 · P2: 8 = 26 madde.** P0'lar: (1) karar kartının gece raporu üstüne binmesi (BUG-R10-01), (2) öğretici kartı gövdesinin **hiç çizilmemesi** (TMP `maxVisibleLines=0`; mekânda 7 karede boş krem kart), (3) toast stale yığını + dedup yok (BUG-R10-02), (4) `05` boş çuha/ipucu yok + P7 fiş placeholder, (5) `06b` dünya olay pini yok, (6) `17` aday satırı kırpık, (7) K♥/A♠ kart yüzleri boş krem + "Dealer: 05 + ?".
- **En büyük gerçek kazanım (kare kanıtlı):** gece PLAN paneli kapandı ve kamera tam genişliğe döndü (`06/10/25`, MAD 54–56); `09` PLAN paneli tipografi/kart/OPEN NIGHT ile düzeldi; `19` karar illüstrasyonu geldi (2→3); `06` rapor NET LOSS kırmızı + kasa mutabık; `13/13b` RED etiketi + LAST NUMBERS; `03_hand/05*/08/08c/13/14` modal katmanı temiz; `14b` 10 değeri düzeldi.
- **En büyük hayal kırıklığı / ölçüm düzeltmesi:** (i) **Öğretici kartı gövdesi hiçbir karede render edilmiyor** — r9'dan beri süren bir TMP hatası (`maxVisibleLines = 0`); QA r10'un "sokakta metin var" dediği satır aslında `HintText` (küçük gri ipucu). (ii) `14b`'de açık kart **10♥** (kırmızı kupa), QA raporundaki "10♣" etiketi yanlış; aynı karede A♠ kartı boş krem. (iii) `16/16b`'de "Quality: Standard" panel kenarında kesik — yeni (b) ihlali. (iv) `26_tier3_night` karesi gece salonu değil, Commissioner Haydar karar kartı overlay'i.

---

## 1. 42 ekran tablosu

Puan: tavansız gerçek benzerlik/olgunluk (1–5). Kalibre: **a** = placeholder/yapıştırılmışlık, **b** = kesilme/çakışma (a/b otomatik KALDI); **e** tipografi, **f** palet/parlaklık, **g** boşluk, **h** zemin teması/ölçek/sanat uyumu → WARN/P1. Hüküm (v2): **GEÇTİ = puan ≥3 + a/b temiz + P0 yok**. `✓` temiz, `•` WARN, `✗` ihlal.

| # | Ekran | Ref | r9 puanı | **r10 puanım** | Δ | v2 kalibre kapı + kalibre (a/b/e/f/g/h) | En büyük 3 fark (kanıt) | Hüküm |
|---:|---|---|---:|---:|---|---|---|---|
| 1 | `01_mainmenu` | R-11 | 3 | **3** | = | a✓ b✓ e• f• g• h✓ | 1) r9 ile piksel-özdeş (MAD 0,04): gece sokağı + altın `HOUSE EDGE` + tek sütun krem kapsül. 2) Pasif `CONTINUE` + `NO SAVE YET` kapsülü korunuyor. 3) Sağ üst ~480×300 koyu alan boş; sorumluluk satırı 16 px; L=62,3. | **GEÇTİ** (e,f,g WARN) |
| 2 | `09_continue` | R-11 | 3 | **3** | = | a✓ b✓ e• f• g• h✓ | 1) `CONTINUE` altın çerçeveli/aktif; 01'den fark %21,2 piksel. 2) Kayıt özeti yok (son gece/mekân/kasa) — menünün tekrarı. 3) L=62,0. | **GEÇTİ** |
| 3 | `02_character` | R-11 | 3 | **3** | = | a✓ b✓ e• f• g• h• | 1) 3 sütun, podyum, 1/1/1 değerler tam; MAD 0,00 (değişmemiş). 2) **NAME girişi ve 4 origin kartı yok**; özet "No name yet · Male · Hair 1/4…" [FIX-19]. 3) Sağ kart alt yarısı boş; düz3 %77,8; L=93,9. | **GEÇTİ** (P1 NAME) |
| 4 | `02b_character_randomize` | R-11 | 3 | **3** | = | a✓ b✓ e• f• g• h• | 1) Randomize yeni karakter (Jack Mercer "Velvet", sarı saç, 2/1/2); özet satırında ad + `Venue: Blue Lantern` (yeni metin, MAD 2,12). 2) NAME/origin yok; `Venue:` etiketi karakter yaratmada bağlamsız [FIX-19]. 3) Alt yarı düz koyu; düz3 %77,8. | **GEÇTİ** (P1 NAME) |
| 5 | `02c_character_attributes` | R-11 | 3 | **3** | = | a✓ b✓ e• f• g• h• | 1) `ATTRIBUTES 4/5`, −/+ ile 2/1/2, `Unspent points: 0`; özet "Lucky Tony 'Tony' … Venue: Harbor Lounge". 2) NAME/origin yok. 3) Alt şerit boş; düz3 %77,7. | **GEÇTİ** |
| 6 | `03_tutorial` | R-18 | 4 | **4** | = | a✓ b✓ e• f• g• h• | 1) Tam kanama plaza, 4 prop + 4 chibi + Necmi; sıcak havuz dengeli. 2) Öğretici kartı `(24,762)-(884,988)`: yalnız `Kara Necmi` + `GOT IT`/`SKIP TUTORIAL` + gri ipucu "Press Got it…"; **gövde kutuları (178–678 × 804–912) 54.000 px birebir Cream100 — gövde hiç çizilmiyor** (VP10-02, `TMP maxVisibleLines=0`). 3) R-18'deki altın PLAY balonu yok (04'te var). | **GEÇTİ** (P1 gövde; a/b yok) |
| 7 | `04_street_scene` | R-18 | 4 | **4** | = | a✓ b✓ e• f• g• h• | 1) Hi-Lo tooltip (lacivert+altın, 4 satır) + **altın `PLAY` hapı** (yeni) çakışmasız; MAD 7,68. 2) Kart gövdesi yok, yalnız ipucu satırı; `PLAY` hapı R-18'deki "PLAY HI-LO" tam etiketli değil. 3) `High-card lamp` hâlâ ~35×45 px yeşil levha. | **GEÇTİ** (HEDEFE YAKIN; P1 gövde) |
| 8 | `07_hud_goal` | R-18 | 3 | **3** | = | a✓ b✓ e• f• g• h• | 1) 2. gece durumu (kasa $188, hedef $312) — 04'ten içerikçe farklı. 2) Tooltip/PLAY yok; öğretici kartı gövdesiz. 3) L=103,2. | **GEÇTİ** |
| 9 | `03_street_hand` | R-13 | 3 | **3** | = | a✓ b✓ e• f• g• h• | 1) **Modal temiz**: `Wardrobe`/`Staff` yok, X köşede; A♠ kartı düzgün (köşe indeksi + büyük maça). 2) Kart ~153×217 (R-13 150×210 hedefi ✓); `A of spades`, Higher %94 / Lower %0. 3) Çuha altı/orta boş; alt panel 2 açıklama satırı 14–16 px. | **GEÇTİ** (r9 KALDI → GEÇTİ) |
| 10 | `05_street_minitable_hilo` | R-13 | 2 | **2** | = | a✓ b✓ e• f• g✗ h• **P0** | 1) `$10` fişi mavi ikonlu kapsülde (P7 placeholder'ı kod fallback'iyle maskelenmiş), 25/50/100 ikonlu. 2) **Çuha alanının %89,9'u yalın yeşil**; içerik yalnız `Next card` (1116–1262 × 299–539), sol %60 bomboş; "bet seç / START HAND" ipucu yok. 3) Alt bilgi satırı + cheat satırı dışında panel boş. | **KALDI** (P0 VP10-04; g) |
| 11 | `05b_cheat_bar` | R-13 | 3 | **3** | = | a✓ b✓ e• f• g• h• | 1) Zamanlama çubuğu (394–1496, 833–871) + yeşil hedef + beyaz işaretçi + `SPACE` tam; `Wardrobe` yok. 2) Sağ üst kutu ~220×214, tek satır "Watch the marker – press Space in the zone." — %80 boş (P1 VP10-15). 3) Alt panel boş; L=65,6. | **GEÇTİ** (r9 KALDI → GEÇTİ) |
| 12 | `05c_craps` | R-13 | 3 | **3** | = | a✓ b✓ e• f• g• h• | 1) `UNDER 7`/`OVER 7` krem kapsül + koyu metin; yeşil `Roll dice` hapı; `Wardrobe` yok. 2) Çuhada zar/alan yok; 1 ipucu + 2 kapsül, alt ~170 px boş. 3) L=59,0. | **GEÇTİ** (r9 KALDI → GEÇTİ) |
| 13 | `05d_shell` | R-13 | 3 | **3** | = | a✓ b✓ e• f• g• h✗ | 1) 3 kupa eşit aralıkta, kırmızı şeritli; "Pick a cup to lift." var; `Wardrobe` yok. 2) **Kupalarda temas gölgesi yok** (P1 VP10-14, `[FIX-20]`); ikinci siluet artefaktı görülmedi. 3) L=56,6. | **GEÇTİ** (r9 KALDI → GEÇTİ; P1 gölge) |
| 14 | `06_street_report` | R-09 | 3 | **3** | = | a✓ b✓ e• f• g• h✓ | 1) **NET LOSS −$12 kırmızı kart** (r9 yeşildi); HUD `Cash $188` = `Total Cash: $188`; arkada PLAN/Wardrobe yok. 2) INCOME 1 satır, EXPENSES boş sütun (~%50 panel boş); 7-night tek çubuk. 3) L=42,7. | **GEÇTİ** (r9 KALDI → GEÇTİ; VP9-20 KAPANDI) |
| 15 | `12_report` | R-09 | 3 | **3** | = | a✓ b✓ e• f• g• h✓ | 1) NET PROFIT +$576 yeşil kart; `Total Cash: $2,016` = HUD `$2,016`; PLAN/BUILD/Wardrobe yok. 2) INCOME 1 satır + ~%45 boş; EXPENSES 4 satır; 7 çubuk. 3) Metin 14–16 px; L=53,0. | **GEÇTİ** (r9 KALDI → GEÇTİ) |
| 16 | `08_citymap` | R-04 | 4 | **4** | = | a✓ b✓ e• f• g• h✓ | 1) r9 ile **piksel-özdeş** (MAD 0,00): liman adası, 6 pin, YOU (#4), 4 satır leaderboard, 3 milestone. 2) Leaderboard 4 satır (R-04: 5); patron sayısı yok; footer 2. satır sıkışık. 3) L=103,9; edge 0,023 (en iyi). | **GEÇTİ** |
| 17 | `08b_citymap_relocate` | R-04 | 3 | **3** | = | a✓ b✓ e• f• g• h• | 1) Tek özet `Relocate to Hotel Basement`, 5 satır, Confirm/Cancel; host/beyaz kare yok; r9 ile ~özdeş (MAD 0,07). 2) Sağ 520 px bant boş; modal alt yarısı boş. 3) L=53,6. | **GEÇTİ** |
| 18 | `24_relocate_confirm_t2` | R-04 | 3 | **3** | = | a✓ b✓ e• f• g• h• | 1) Old Depot $6.000 / Move 4 / Cash after $24.330 hesap tutuyor; tek özet (MAD 0,05). 2) Aynı sağ boş bant. 3) L=53,6. | **GEÇTİ** |
| 19 | `09_venue_plan` | R-19 | 3 | **3** | = | a✓ b✓ e• f• g✗ h• **P0** | 1) **PLAN paneli düzeldi**: başlık tam, iki sütun hazırlık, `OPEN NIGHT` altın hap, 4 oyun kartı büyük görselli ve adlar tam ("Street Craps Table"), ham ID yok, 16–18 px okunur. 2) **Öğretici kartı gövdesiz** (Kara Necmi + SKIP, 560×94 boş krem) → P0 VP10-02; **3 satırlık stale toast** (30,586)-(351,744): "Hired. / Trash cleared. / Renovation complete." → P0 VP10-03. 3) Toast kutusu 322×159; PLAN sahnenin sağ %27'sinde; statü satırları 16–18 px (20 hedefi altında). | **KALDI** (P0; a/b temiz) |
| 20 | `15_placement_ghost` | R-19 | 2 | **2** | = | a✓ b✓ e• f• g• h✗ **P0** | 1) Kırmızı Hi-Lo hayaleti var; PLAN başlığı tam. 2) **Hayalet (450–700, 690–880) ahşap odanın dışındaki koyu dama zeminde/duvar dibinde**; geçerli/geçersiz hücre vurgusu yok (VP10-13). 3) Öğretici gövdesiz (P0) + solda stale toast. | **KALDI** (P0 + puan 2) |
| 21 | `06_venue_night` | R-17 | 3 | **3** | = | a✓ b✓ e• f• g• h• **P0** | 1) **PLAN kapalı**, tam genişlik kamera (MAD 56,3), sağ üstte altın `PLAN` düğmesi; ~8 chibi, 2 yeşil masa + rulet/craps, sıcak ampul, sağ odalar görünür. 2) **Öğretici kartı gövdesiz** (560×94 boş krem) → P0 VP10-02; başka a/b yok. 3) Bar/avize/sahne yok; duvar arkasında bir chibi yarı saydam sızıyor; L=86,9. | **KALDI** (P0; gece paneli kanıtlı düzeldi) |
| 22 | `10_venue_night_crowd` | R-17 | 3 | **3** | = | a✓ b✓ e• f• g• h• **P0** | 1) Gece sonu kalabalığı ~10 chibi, PLAN kapalı/tam kamera, `PLAN` düğmesi; zaman 25s. 2) Öğretici kartı gövdesiz → P0. 3) Masalarda oturan yok; bar yok, sağ oda boş; L=87,2. | **KALDI** (P0; r9 GEÇTİ → P0 nedeniyle KALDI) |
| 23 | `06b_instant_event` | R-15 | 2 | **2** | = | a✓ b✓ e• f• g✗ h• **P0** | 1) `EVENT LOG` "Mess on the Floor" satırı (~20 px gri çöp ikonu); PLAN kapalı/tam kamera. 2) **Sahne üzerinde olay pin/ikonu yok** (R-15 büyük pinleri); ikon yalnız minik log satırında → P0 VP10-05. 3) Öğretici gövdesiz (P0); log kartı 1 satır. | **KALDI** (P0; puan 2) |
| 24 | `13_minigame_roulette` | R-21 | 3 | **3** | = | a✓ b✓ e• f• g• h• | 1) Çark + 37 ızgara; **seçili RED altın hap, koyu "RED" okunur** (dolgu rgb(242,191,74)); `LAST NUMBERS 22 BLACK`; yeşil `SPIN AGAIN`; host chrome temiz, `Wardrobe/Staff` yok. 2) Chip rayı / CLEAR-REPEAT-DOUBLE yok; LAST NUMBERS 1 hücre. 3) Alt bantta ~70 px boş, sağ sütun altı boş; L=60,4. | **GEÇTİ** (r9 KALDI → GEÇTİ) |
| 25 | `13b_roulette_multi` | R-21 | — | **3** | — | a✓ b✓ e• f• g• h• | 1) `LAST NUMBERS` 3 renkli satır (1 RED, 29 BLACK, 22 BLACK) + `RESULT: WON … NET +$25` + `SPIN AGAIN`. 2) Chip rayı yok, alt boşluk aynı. 3) `13` ile neredeyse aynı (MAD 0,30 — aynı oturum farklı spin; lint duplicate). | **GEÇTİ** |
| 26 | `14_minigame_blackjack` | R-12 | 3 | **2** | ▼ | **a✗** b✓ e• f• g• h• **P0** | 1) Host temiz; 5♣ pip yüzü okunur, `Dealer`/`You` etiketleri büyük, HIT/STAND/DOUBLE DOWN net. 2) **K♥ kartı neredeyse boş krem dikdörtgen; ortada minik `K♥`, köşe indeksi/yüz sanatı yok** → (a) + P0 VP10-07. 3) **`Dealer: 05 + ?`** baştaki sıfır hatası; yeşil alan geniş. | **KALDI** (a + P0) |
| 27 | `14b_blackjack_ten` | R-12 | — | **2** | — | **a✗** b✓ e• f• g• h• **P0** | 1) **10 düzeldi**: açık kart **10♥** (kırmızı kupa pips 6+4), QA raporundaki "10♣" etiketi yanlış. 2) **A♠ kartı boş krem + ortada minik `A♠`**, köşe indeksi yok → (a) + P0 VP10-07. 3) `Dealer: 10 + ?`, `You: 15` tutarlı. | **KALDI** (a + P0) |
| 28 | `08c_minigame_slot` | R-12 | 3 | **3** | = | a✓ b✓ e• f• g• h• | 1) Host temiz; kabin + 3 makara + ikonlu paytable (7→x120 … elmas→x800), WIN/BET, Max $1390. 2) `SPIN` düz sarı bar; seçili fiş vurgusu yok; "Choose a bet and press SPIN" yardımı var. 3) Alt ~70 px boş; L=56,9. | **GEÇTİ** (r9 KALDI → GEÇTİ) |
| 29 | `08_minigame` | R-13 | 3 | **3** | = | a✓ b✓ e• f• g• h• | 1) `HI-LO MINI-GAME`; 10♠ kartı büyük ve doğal (krem yapıştırma yok), POT/Multiplier/HOW TO PLAY/previous cards/result dolu; `PLAY AGAIN`. 2) Previous kartlar ~54×72 küçük. 3) Alt bant boş; L=62,1. | **GEÇTİ** (r9 KALDI → GEÇTİ) |
| 30 | `16_wardrobe` | R-05 | 3 | **3** | = | a✓ **b✗** e• f• g• h• | 1) `Wardrobe/Staff` hapları modal altında gizli; 7 satır + ikonlar, seçili satır vurgusu, yeşil/krem/kırmızı düğmeler. 2) **Sağ üst "Quality: Standard" son harfi panel altın çizgisinde kesik** — metin bbox x≤1577, panel kenarı x=1572–1575 (5 px taşma) → **b** VP10-08. 3) Dim arkasında stale toast "Renovation complete." sol kenarda görünür; L=64,5. | **KALDI** (b) |
| 31 | `16b_wardrobe_scrolled` | R-05 | — | **3** | — | a✓ **b✗** e• f• g• h• | 1) Kaydırılmış alt satırlar (Flat Cap…Sport Watch) 7 tam satır; kaydırma kanıtı (MAD 1,83 lint). 2) **Aynı "Quality: Standard" kırpığı** (b); sağ detay hâlâ `Classic Charcoal Suit` gösteriyor (seçim listede yok). 3) Stale toast dim arkasında. | **KALDI** (b) |
| 32 | `17_staff_panel` | R-10 | 3 | **3** | = | a✓ **b✗** e• f• g• h• **P0** | 1) `Wardrobe/Staff` gizli; 3 çalışan + 10 segment bar, 3 aday verisi, renkli Leave/Fire/Hire. 2) **2. aday `Olga Ricci · Waiter` satırı y≈900'de panel alt kenarında kesik** (skill satırı çizgiye biniyor); 3. aday görünmez; **"Scroll for assignments…" ipucu panel kenarı üzerinde kırpık** → b + P0 VP10-06. 3) Header 14 px; dim arkasında stale toast. | **KALDI** (b + P0) |
| 33 | `18_ranking` | R-04 | 3 | **3** | = | a✓ b✓ e• f• g• h• | 1) Canlı 4 satır gerçek ad/değerlerle dolu (Golden Palace, Velvet Club, Harbor Coffee, Lucky Tony) — gri placeholder bar yok. 2) **Başlık "First ranking table opens on Night 7" + "weekly tables post every 7 nights" derken tablo "Posted night 7" ve dolu** (BUG-R10-08 → P1 VP10-10). 3) Arka planda şehir haritası; L=58,3. | **GEÇTİ** (v2; P1 metin; r9 KALDI → GEÇTİ) |
| 34 | `19_decision_card` | R-14 | 2 | **3** | ▲ | a✓ b✓ e• f• g• h• | 1) **İllüstrasyon tam**: güneş gözlüklü takım elbiseli bouncer + bina/kaldırım arka planı + altın çerçeve/vignette; dev `S` yok; HUD/PLAN/toast yok, dim'li sahne. 2) **X düğmesi 33×33 koyu kutu** (rgb(42,56,73) / panel rgb(29,24,54)), 44 px altı, düşük kontrast → P1 VP10-12. 3) İllüstrasyon mevcut chibi+bgd montajı; R-14 portre dili için P9 final beklenir; 3. seçenek alt kenara ~8 px. | **GEÇTİ** (r9 KALDI → GEÇTİ; P1 X) |
| 35 | `20_newspaper` | R-07 | 4 | **4** | = | a✓ b✓ e• f• g• h✓ | 1) Tek baskı; masthead/manşet/foto/alıntı/yan sütun/hava kutusu dolu; foto iç mekân kesiti; r9 ile ~özdeş (MAD 0,25). 2) Alıntı kutusu ~155×250, 2 satır + imza. 3) Yan sütun 14–16 px; L=96,8. | **GEÇTİ** (HEDEFTE) |
| 36 | `22_cutscene` | R-08 | 3 | **3** | = | a✓ b✓ e• f• g• h• | 1) Sinema çerçevesi, altın çerçeveli tier1 bar+avize+10 chibi kesiti, altyazı, `1/3`, `SKIP`; r9 ile piksel-özdeş (MAD 0,00). 2) Konuşmacı portresi/isim kutusu yok (R-08'de var). 3) Siyah bantlar geniş; L=41,2. | **GEÇTİ** |
| 37 | `23_save_slots` | R-11 | 3 | **3** | = | a✓ b✓ e• f• g• h• | 1) Ad üstte/meta altta; binlik ayırıcı `$78,153`; Load krem/Delete kırmızı; boşlar pasif. 2) Meta 13–14 px; zemin koyu. 3) L=50,0; MAD 1,09 (FIX-14 korunmuş). | **GEÇTİ** |
| 38 | `25_tier2_night` | R-16 | 3 | **3** | = | a✓ b✓ e• f• g• h• **P0** | 1) **PLAN kapalı**, tam kamera (MAD 54,8), mor neon şeritler, ~8 chibi, 5 masa, `EVENT LOG: Fight Starting (20s)`. 2) Öğretici kartı gövdesiz → P0; bar/oturma/VIP yok, neon mobilyaya düşmüyor. 3) Alt orta zemin boş; L=75,5. | **KALDI** (P0) |
| 39 | `25b_tier2_plan` | R-16 | — | **3** | — | a✓ b✓ e• f• g✗ h• **P0** | 1) PLAN açık: OPEN NIGHT altın, 4 kart okunur, `BUILD MODE` şeridi, tam kamera. 2) **Öğretici gövdesiz** (P0) + **3 satırlık stale toast** (30,586)-(351,744): "Placed Hi-Lo Table (Standard). / Hired. / Trash cleared." (P0). 3) Tier2 mor zemin görünür; L=120,6. | **KALDI** (P0) |
| 40 | `26_tier3_night` | R-20 | 3 | **3** | = | a✓ b✓ e• f• g• h• | 1) Kare **"Commissioner Haydar and His Offer" karar kartı**: portre illüstrasyonu (altın çerçeve), 3 seçenek, dim'li tier3 salonu (kırmızı lambri), HUD/PLAN/toast yok. 2) X 33×33 koyu kutu (P1 VP10-12); **kare `26_tier3_night` gece salonunun doğrudan kanıtı değil** (gece doluluğu 26b arka planından okunuyor). 3) L=41,3 (koyu). | **GEÇTİ** (kanıt niteliği kısmi; P1 X) |
| 41 | `26b_tier3_plan` | R-20 | — | **3** | — | a✓ b✓ e• f• g✗ h✗ **P0** | 1) Kırmızı-altın baklava halı (mavi karo gitti), kırmızı lambri, ~13 chibi, DECOR sekmesi 4 kart tanımlı. 2) **Tema kartı "TH" monogramı; Chandelier 31×45, Neon 69×74, Plant 19×27 px** (kaynak asset 512 karede %0,6–5,6 dolu); **"Tap to change the decor th…" ellipsis**; **sahnede bar/avize/sahne yok** (P1 VP10-09). 3) Öğretici gövdesiz (P0) + stale toast "Hired./No trash piles to clean."; L=117,4. | **KALDI** (P0) |
| 42 | `27_settings` | R-11 | 3 | **3** | = | a✓ b✓ e• f• g• h• | 1) Seçili `1920×1080` altın dolgu, slider'lar/`RESUME` düzenli; r9 ile piksel-özdeş (MAD 0,01). 2) `Fullscreen` boş gri kare, `Kara Necmi tips` yeşil daire — onay dili tutarsız (P2). 3) L=42,7; edge 0,0072. | **GEÇTİ** |

**Puan ortalamam: 125 / 42 = 2,98 / 5.** Dağılım: 4 → 4 ekran (`03_tutorial`, `04_street_scene`, `08_citymap`, `20_newspaper`); 3 → 33; 2 → 5 (`05`, `06b`, `14`, `14b`, `15`); 1 → 0.
**Ortak 37 kare: 111 / 37 = 3,00** (r9: 111/37 = 3,00). Yeni 5 kare: 14/5 = 2,80.
**Kalibre kapı v2: 28 / 42 GEÇTİ**, **14 / 42 KALDI**.
- Geçen 28: `01, 09_continue, 02, 02b, 02c, 03_tutorial, 04, 07, 03_street_hand, 05b, 05c, 05d, 06_street_report, 12_report, 08_citymap, 08b, 24, 13, 13b, 08c, 08_minigame, 18_ranking, 19_decision_card, 20, 22, 23, 26_tier3_night, 27`.
- Kalan 14 + neden: `05` (P0+g, puan 2); `09_venue_plan` (P0 tutorial+toast); `15_placement_ghost` (P0+puan 2); `06_venue_night`, `10_venue_night_crowd`, `25_tier2_night`, `25b_tier2_plan`, `26b_tier3_plan` (P0 tutorial; 25b/26b ayrıca toast); `06b_instant_event` (P0+puan 2); `14`, `14b` (a + P0); `16`, `16b` (b); `17` (b + P0).

---

## 2. Otomatik ölçüm tablosu (Pillow + numpy + scipy; bu 42 kare)

L = ortalama parlaklık (Rec.601, 0–255) · düz3 = 5-bit kuantize en kalın 3 rengin payı (%) · kenar = ortalama gradyan/255 · E6 = `#E6E6E6` ±8 en büyük **bağlantılı bileşen** (px) · W250 = ≥250 saf beyaz en büyük bileşen (px) · MAD9 = r9 karesine ortalama mutlak fark (yoksa —).

| Ekran | L | Doyg. | Düz3 % | Kenar | E6 top | W250 top | MAD9 | Not |
|---|---:|---:|---:|---:|---:|---:|---:|---|
| 01_mainmenu | 62,3 | 0,293 | 13,8 | 0,0105 | 614 | 0 | 0,04 | değişmedi |
| 02_character | 93,9 | 0,351 | 77,8 | 0,0096 | 494 | 3 | 0,00 | değişmedi |
| 02b_randomize | 93,8 | 0,352 | 77,8 | 0,0097 | 494 | 3 | 2,12 | özet satırı |
| 02c_attributes | 93,9 | 0,353 | 77,7 | 0,0090 | 494 | 3 | 2,15 | özet satırı |
| 03_tutorial | 102,7 | 0,241 | 26,9 | 0,0155 | 293 | 143 | 7,63 | kart/ipucu |
| 04_street_scene | 102,1 | 0,248 | 27,3 | 0,0160 | 293 | 143 | 7,68 | PLAY hapı |
| 07_hud_goal | 103,2 | 0,240 | 27,3 | 0,0155 | 293 | 143 | 7,78 | 2. gece |
| 03_street_hand | 59,8 | 0,400 | 41,7 | 0,0117 | 124 | 496 | 7,88 | temiz modal |
| 05_minitable_hilo | 57,0 | 0,407 | 44,4 | 0,0110 | 124 | 496 | 5,54 | boş çuha |
| 05b_cheat_bar | 65,6 | 0,386 | 38,7 | 0,0121 | 124 | 496 | 7,66 | bar+toast |
| 05c_craps | 59,0 | 0,402 | 43,3 | 0,0103 | 17 | 496 | 6,48 | çuha boş |
| 05d_shell | 56,6 | 0,405 | 44,5 | 0,0100 | 19 | 496 | 6,52 | gölgesiz |
| 06_street_report | 42,7 | 0,379 | 53,0 | 0,0069 | 21 | 0 | 3,79 | NET LOSS kırmızı |
| 12_report | 53,0 | 0,381 | 61,1 | 0,0089 | 21 | 0 | 2,78 | NET PROFIT yeşil |
| 08_citymap | 103,9 | 0,346 | 38,7 | 0,0230 | 68 | 195 | 0,00 | değişmedi |
| 08b_relocate | 53,6 | 0,446 | 60,2 | 0,0080 | 18 | 0 | 0,07 | değişmedi |
| 24_relocate_t2 | 53,6 | 0,446 | 60,1 | 0,0079 | 15 | 0 | 0,05 | değişmedi |
| 09_venue_plan | 130,4 | 0,248 | 25,0 | 0,0190 | 19 | 143 | 7,70 | panel+boş kart |
| 15_placement_ghost | 125,8 | 0,262 | 23,1 | 0,0198 | 19 | 143 | 8,84 | hayalet dışarıda |
| 06_venue_night | 86,9 | 0,306 | 32,0 | 0,0140 | 241 | 143 | **56,27** | PLAN kapalı |
| 10_venue_night_crowd | 87,2 | 0,306 | 32,1 | 0,0144 | 241 | 143 | **53,70** | PLAN kapalı |
| 06b_instant_event | 89,7 | 0,302 | 31,9 | 0,0143 | 241 | 143 | **56,17** | pin yok |
| 13_roulette | 60,4 | 0,432 | 42,5 | 0,0163 | 17 | 1 | 2,53 | RED etiketli |
| 13b_roulette_multi | 60,6 | 0,431 | 41,7 | 0,0165 | 17 | 1 | — | 3 satır last |
| 14_blackjack | 65,7 | 0,441 | 53,5 | 0,0110 | 122 | 0 | 3,57 | K♥ boş görünüm |
| 14b_blackjack_ten | 65,7 | 0,441 | 53,7 | 0,0110 | 122 | 0 | — | 10♥ + boş A♠ |
| 08c_slot | 56,9 | 0,431 | 53,1 | 0,0134 | 22 | 0 | 1,56 | SPIN düz bar |
| 08_minigame | 62,1 | 0,436 | 52,6 | 0,0118 | 196 | 0 | 3,80 | 10♠ doğal |
| 16_wardrobe | 64,5 | 0,358 | 39,5 | 0,0125 | 21 | 1 | 3,11 | Quality kesik |
| 16b_wardrobe_scrolled | 64,4 | 0,363 | 41,8 | 0,0122 | 21 | 53 | — | alt 7 satır |
| 17_staff_panel | 73,3 | 0,377 | 46,3 | 0,0145 | 20 | 0 | 5,46 | aday kesik |
| 18_ranking | 58,3 | 0,386 | 52,8 | 0,0111 | 21 | 0 | 2,67 | başlık çelişkisi |
| 19_decision_card | 42,7 | 0,389 | 52,0 | 0,0106 | 12 | 1 | **43,95** | illüstrasyon |
| 20_newspaper | 96,8 | 0,395 | 55,7 | 0,0104 | 2 | 0 | 0,25 | değişmedi |
| 22_cutscene | 41,2 | 0,335 | 53,5 | 0,0111 | 20 | 1 | 0,00 | değişmedi |
| 23_save_slots | 50,0 | 0,398 | 44,1 | 0,0073 | 17 | 0 | 1,09 | binlik ayırıcı |
| 25_tier2_night | 75,5 | 0,373 | 40,3 | 0,0146 | 241 | 143 | **54,84** | PLAN kapalı |
| 25b_tier2_plan | 120,6 | 0,293 | 26,4 | 0,0204 | 17 | 143 | — | PLAN açık |
| 26_tier3_night | 41,3 | 0,428 | 59,1 | 0,0106 | 17 | 1 | **89,33** | karar kartı |
| 26b_tier3_plan | 117,4 | 0,337 | 28,8 | 0,0210 | 17 | 143 | — | DECOR sekmesi |
| 27_settings | 42,7 | 0,367 | 41,4 | 0,0072 | 21 | 0 | 0,01 | değişmedi |

**Notlar:** 42/42 karede `#E6E6E6` en büyük bağlantılı bileşen **≤614 px** (eşik 2.000) ve ≥250 beyaz en büyük blok **≤496 px** (90×90=8.100 eşiği çok altında) → (a) yapıştırılmışlık/blok temiz. Görünür büyük değişimler: `26` (96,9% piksel), `25` (65,4%), `06/06b/10` (57–59%), `19` (51,3%), `09_continue` (21,2%), `15` (18,7%), `09` (13,4%). Puan dışı kural: (e)/(f)/(g) WARN'ları kapıyı kapatmaz; a/b kapatır.

---

## 3. r9 → r10 gerçek kazanımlar (en büyük 5)

1. **Gece PLAN paneli kapandı, sahne tam genişliğe döndü: `06/10/25` (3,00 korunuyor; kapı +3 kare kazanacaktı).** `06` MAD 56,3, `25` 54,8, `10` 53,7; sağ üstte altın `PLAN` düğmesi, kamera panel payı olmadan tüm odaları gösteriyor (`c4be6b6`). `26_tier3_night` karesi artık karar kartı overlay'i (MAD 89,3) — PLAN/gece karışıklığı yok. P0 öğretici gövdesi kapanmadan bu kareler kapıdan geçemiyor.
2. **`09_venue_plan` paneli (2→3, KALDI→hâlâ P0'lı):** başlık kesiği ve ham `blocked_by_trash` gitti; 16–18 px iki sütun, altın `OPEN NIGHT`, 224×196 kartlar, tam adlar (`Street Craps Table`), ikonlar kartın ~%57'si. Kalan: boş öğretici kartı + 3 satırlık stale toast.
3. **`19_decision_card` 2→3 ve GEÇTİ:** dev `S` yerine gerçek illüstrasyon (bouncer + bina/kaldırım + altın çerçeve/vignette); PLAN/toast/HUD sızıntısı yok. Fotoğraf değil ama mevcut asset'lerden iyi bir montaj; X düğmesi P1.
4. **Modal katmanı + rapor/rulet/kart düzeltmeleri 12 kareyi kapıya soktu:** `Wardrobe/Staff` haplarının 03_hand, 05*, 06sr, 12, 13, 08c, 08, 16/17, 19, 26'dan temizlenmesi (`03_hand, 05b, 05c, 05d, 06sr, 12, 13, 08c, 08, 18, 26` + `19`); `06_street_report` NET LOSS kırmızı + kasa mutabık; `13/13b` RED etiketi koyu metinle okunur + 3 satır LAST NUMBERS + SPIN AGAIN; `08` Hi-Lo kartı doğal; `14b` 10 değeri okunur (10♥); `08c/13/14` sunucu chrome'u tutarlı.
5. **`03_street_hand` 3 → GEÇTİ ve `18_ranking` 3 → GEÇTİ:** sokak eli modalı temiz + A♠ düzgün; ranking'de gri placeholder barlar gitti, 4 satır gerçek ad/değer (`FIX-16`). `16b` kaydırma kanıtı ve `13b/14b/25b/26b` yeni durum kareleri geldi (14b 10♥; 26b DECOR kartları).

**Kazanım sayılmayanlar / ölçüm düzeltmesi:** `01, 02, 08_citymap, 08b, 24, 20, 22, 23, 27` fiilen değişmedi (MAD 0–1,1). `14/14b` kazancı yalnız 10 değeri; yüz kartları/As hâlâ bozuk. `26b` "Tier3 dekor önizleme" katalogda var, sahnede yok.

---

## 4. VP9 kapanış doğrulaması (kare kanıtı)

| VP9 | Konu | r10 durumu | Kare kanıtı |
|---|---|---|---|
| 01 | Modal üstü `Wardrobe/Staff` | **KAPANDI** | 16/16b/17/19/26, 03_hand, 05*, 13/14/08c/08'de sol alt (25,781)-(359,819) bölgesinde kapsül yok; 06/10/25'te gece HUD'unda normal (modal değil). |
| 02 | Karar kartı `S` placeholder | **KAPANDI** | 19: bouncer illüstrasyonu tam; 26: komiser portresi. |
| 03 | Ham placement ID + tekrar | **KISMEN** | Ham `blocked_by_trash` yok; insan dili var. Ama 09/25b/26b'de 3 satırlık stale toast kutusu (30,586)-(351,744) sürüyor; aynı mesaj dedup'ı QA log'unda yok (BUG-R10-02). → VP10-03. |
| 04 | 10 değerli kart `0`/boş | **KAPANDI (10 için)** | 14b'de 10♥ net (6+4 kupa pips); 03_hand A♠, 08'de 10♠ net. K♥/A♠ yüzleri için yeni VP10-07. |
| 05 | PLAN gece açık | **KAPANDI** | 06/10/25: panel yok, `PLAN` düğmesi; 26'da karar kartı arkasında yok. |
| 06 | PLAN tipografi | **KAPANDI** | 09/25b/26b: başlık tam, 16–18 px, iki sütun, `OPEN NIGHT` altın; 20 px hedefi altında (P2). |
| 07 | Öğretici gövdesi boş | **AÇIK** (kök neden bulundu) | 06/09/10/15/25/25b/26b: 560×94 boş krem kart; 03/04/07'de yalnız gri ipucu satırı; gövde 42 karede hiç çizilmiyor. → VP10-02 P0. |
| 08 | Katalog ikonları/isim kesikliği | **KISMEN** | 09/25b oyun kartları büyük + `Street Craps Table` tam; 26b DECOR: 31×45 / 69×74 / 19×27 px ikonlar, `TH` monogramı. → VP10-09. |
| 09 | Sokak fişleri / `$10` | **KAPANDI (ekranda)** | 05/05b/05c/05d: `$10` mavi ikon + etiket; beyaz kare yok. Asset `chip_stack_10_a` hâlâ 9.469 B opak placeholder (P7 notu). |
| 10 | Placement hayaleti | **AÇIK** | 15: kırmızı hayalet (450–700, 690–880) ahşap odanın dışındaki koyu dama zeminde; geçerlilik hücresi yok. → VP10-13. |
| 11 | Shell gölgesi | **AÇIK** | 05d: 3 kupa temas gölgesiz. → VP10-14. |
| 12 | Instant ikonu | **AÇIK** | 06b: sahne üzerinde pin yok; log satırında ~20 px gri ikon. → VP10-05. |
| 13 | Rulet etiketi / LAST NUMBERS | **KAPANDI** | 13/13b: RED altın hap + koyu yazı; LAST NUMBERS 1/3 satır; SPIN AGAIN yeşil. |
| 14 | Hi-Lo krem dikdörtgen | **KAPANDI** | 08: 10♠ kartı doğal, arkasında krem kutu yok. |
| 15 | Personel aday kırpığı | **AÇIK** | 17: Olga Ricci satırı y≈900'de kesik; 3. aday yok; scroll ipucu panel kenarında. → VP10-06. |
| 16 | Ranking boş durum | **KISMEN** | 18: gerçek 4 satır var; başlık "opens on Night 7" + "Posted night 7" çelişkisi. → VP10-10. |
| 17 | Karar arkası PLAN/toast | **KAPANDI** | 19/26: yalnız karar kartı + dim'li sahne. |
| 18 | Tier3 zemin/dekor | **KISMEN** | 26b: kırmızı-altın halı (mavi karo gitti) + DECOR kartları; sahnede dekor yok, `TH`, minik ikonlar. → VP10-09. |
| 19 | NAME/origin | **AÇIK** | 02/02b/02c: giriş kutusu/origin kartı yok; özet satırı ad + `Venue:` taşıyor. → VP10-11. |
| 20 | Rapor NET rengi/kasa | **KAPANDI** | 06: NET LOSS kırmızı + Total Cash $188 = HUD; 12: NET PROFIT yeşil + $2,016 = HUD. |
| 21 | Fiş/SPIN vurgusu | **KISMEN** | 13b/08'de SPIN AGAIN yeşil; 08c'de SPIN düz sarı bar, seçili fiş vurgusu yok. → VP10-16. |
| 22 | Alt bant boşluğu | **KISMEN** | 08/13/14/08c'de 70–120 px boşluk sürüyor. → VP10-16. |
| 23 | Slot meta sırası/binlik | **KAPANDI** | 23: ad üstte, meta altta, `$78,153`. |
| 24 | Buy pasif görünümü | **KAPANDI** | 16: Buy yeşil, Wear krem, Remove kırmızı. |
| 25 | Gazete alıntı / cutscene portresi | **KISMEN** | 20 alıntı 2 satır; 22'de konuşmacı portresi/isim kutusu yok. → VP10-22 (P2). |
| 26 | 08b/24 sağ boş bant | **KISMEN** | 08b/24: sağ 520 px boş slate sürüyor. → VP10-21 (P2). |
| 27 | Sokak etiket/PLAY/kart | **KISMEN** | 04: altın `PLAY` hapı geldi (küçük, "PLAY HI-LO" değil); 03_hand kartı ~153×217 hedefte; High-card lamp ~35×45 hâlâ minik. → VP10-18/25. |

**Kapanış: 12 KAPANDI · 9 KISMEN · 6 AÇIK.** (KAPANDI: 01,02,04,05,06,09,13,14,17,20,23,24; KISMEN: 03,08,16,18,21,22,25,26,27; AÇIK: 07,10,11,12,15,19 → gövde hiç çizilmediği için 07 "KISMEN" değil AÇIK.)

---

## 5. QA r10 sayımıyla farklar (neden 39/42 değil 28/42?)

1. **Öğretici boş gövde P0 sayıldı (−7 kare):** `06, 10, 25, 25b, 26b, 09, 15`. QA bunu `BUG-R10-07` minor/P1 olarak geçirmiş; karede 560×94 boş krem kart var, sahibe "çalışıyor" diye gösterilemez. (Sokak 03/04/07'de gri ipucu satırı olduğu için P1.)
2. **`16/16b` yeni (b) ihlali (−2):** "Quality: Standard" sağ panel kenarında 5 px taşıp kesiliyor; QA "GEÇTİ" demiş.
3. **`17`'de aday kırpığı (b) sürüyor (−1):** QA bunu not edip WARN ile geçirmiş; v2'de metin kırpılması otomatik KALDI.
4. **`14/14b` yüz kartı/As + "05" hatası (−2):** QA 10 değerini doğru bulmuş ama (a) boş görünen K♥/A♠ kartlarını ve "Dealer: 05 + ?" biçimini not etmemiş; ayrıca 14b kartı 10♣ değil 10♥.
5. **Duyarlılık:** Öğretici boşluğu P1 sayılsaydı geçen **34/42** olurdu (kalanlar: 05, 06b, 14, 14b, 15, 16, 16b, 17). QA'nın 39/42'si bu P0 farkı + 16/17/14/14b ek bulgularıyla açıklanıyor.

---

## 6. Doğrulanan öne çıkanlar / eksik kalanlar

**Doğrulandı (kare kanıtlı):**
- `09` PLAN paneli: tipografi (16–18 px, kesiksiz), 224×196 kartlar, tam adlar, `OPEN NIGHT` altın hap — **evet**; ancak boş öğretici kartı ve 3 satırlık toast bu kareyi P0'da tutuyor.
- `06` gece: PLAN kapalı, tam genişlik dolu sahne (~8 chibi, 3+ masa), sağ üstte `PLAN` düğmesi — **evet** (MAD 56,3).
- `19` karar kartı illüstrasyonu — **evet** (bouncer montajı, S yok); X düğmesi P1.
- `13b` rulet: seçili RED etiketi (koyu yazı), 3 satır LAST NUMBERS, SPIN AGAIN — **evet**.
- `15`/`14b` 10 değeri: **10♥** doğru (pips 6+4); QA'nın "10♣" etiketi düzeltilmeli; aynı karede A♠ bozuk.
- `26b` Tier3 dekor: DECOR kartları geldi, halı kırmızı-altın — **kısmen** (sahnede önizleme yok, `TH` monogram, minik ikonlar, ellipsis).
- `16b` gardırop: alt 7 satır (Flat Cap…Sport Watch) tam — **evet**; `Quality: Standard` kesiği (b) yüzünden kare KALDI.

**Eksik kalanlar (kanıtlı):**
- Öğretici kartı gövdesiz: **tüm karelerde gövde yok** (06/09/10/15/25/25b/26b'de kart tamamen boş; 03/04/07'de yalnız ipucu).
- Toast: 09/25b/26b'de 3 satırlık stale kutu; 16/16b/17'de dim arkasında; QA log'unda aynı placement mesajı tekrarı.
- `05` boş çuha (%89,9 yalın yeşil), bet/başlat ipucu yok; `$10` kod fallback'i (asset P7 placeholder).
- `06b` olay pini yok; yalnız log satırında ~20 px ikon.
- `17` 2. aday kırpık, 3. aday yok, scroll ipucu çizgide.
- `26b` `TH` monogramı + 19–45 px dekor ikonları + kesik açıklama + sahnede dekor yok.
- `14/14b` K♥/A♠ boş krem; `16/16b` Quality kesik; `18` başlık çelişkisi; `02*` NAME/origin yok; `15` hayalet oda dışında; `05d` gölge yok.

---

## 7. Hâlâ utanç verici (12 madde, öncelik sırasıyla)

1. **Öğretici kartı gövdesi hiç çizilmiyor** — mekânda 7 karede boş krem kart ("Kara Necmi + SKIP"), sokakta yalnız ipucu; tek satırlık TMP hatası (`maxVisibleLines = 0`).
2. **Karar kartı gece raporunun üstüne binebiliyor** (BUG-R10-01) — run-1 karesi 42'lik sette yok ama `EventManager.OnNightEnded → CollectNightEscalations → RaiseDecisionRequested` ile `NightFinished → reportPanel.Show` aynı anda; arada kuyruk/öncelik yok.
3. **Toast yığını** — 09/25b/26b'de 3 tek satır (Hired./Trash cleared./Renovation complete.), 16/17'de modal arkasında stale; dedup yok, panel açılışında temizlenmiyor.
4. **`14/14b` yüz kartı ve As boş krem** — K♥ ve A♠ köşe indekssiz, ortada minik harf; `Dealer: 05 + ?` baştaki sıfır. 10 düzeldi ama deste yarım.
5. **`05` boş çuha** — 1080×260 alanın %89,9'u yalın yeşil; ipucu yok; `$10` arkasında 9.469 B opak placeholder.
6. **`16/16b` "Quality: Standard" panel kenarında kesik** — yeni (b) ihlali, 5 px taşma.
7. **`17` aday kırpığı** — Olga Ricci y≈900'de kesik, 3. aday görünmez, scroll ipucu alt çizgi üstünde kırpık.
8. **Tier3 DECOR** — `TH` monogramı, 19×27 px plant / 31×45 avize, kesik "Tap to change the decor th…", sahnede bar/avize/sahne yok.
9. **`06b` olay ikonu** — sahnede pin yok, log satırında ~20 px gri çöp ikonu, EVENT LOG tek satır.
10. **`15` placement hayaleti** — ahşap odanın dışındaki koyu dama zeminde; geçerli/geçersiz hücre vurgusu yok.
11. **Mini oyun/çuha fakirliği** — 05d kupalar gölgesiz; 08c/08/13/14'te seçili fiş yok, 08c SPIN düz sarı bar, alt bantlar 70–120 px boş.
12. **Metin/veri tutarsızlıkları** — `18` "First ranking table opens on Night 7" + dolu tablo "Posted night 7"; `02*` NAME/origin yok + özette `Venue:`; `26` gece karesi karar kartıyla örtülü.

---

## 8. Piyasa durumu (tek cümle, MR-19)

- `03/04`: Two Point/Cult "tam kanama diorama + krem HUD" liginde, altın `PLAY` hapıyla R-18'e bir adım daha yakın; öğretici kartı gövdesiz.
- `13/13b/14/14b/08c`: "çalışan ama düz" erken erişim mini oyunu — rulet etiketi ve 10 düzeldi, 14'te yüz kartları boş; Balatro nesne disiplinine uzak.
- `26_tier3`/`26b`: Tavern Master kesit kalabalığına (13 chibi, kırmızı halı) yaklaştı; bar/sahne/avize ve gerçek gece karesi olmadan ligi tutmuyor.
- `20_newspaper`: Dave/Cassette nesne metaforu sağlam, R-07 kompozisyonuna yakın.
- `08_citymap`: Two Point overlay disiplinine en yakın, "yayınlanmış oyun" duran kare.

Ayrıntı ve MR tablosu: `MARKET_ADOPT_r10.md`.

---

## 9. Sonraki tur kabul ölçütü

1. **VP10 P0 (7) kapansın:** tek satır `maxVisibleLines` düzeltmesi 9 kareyi (03/04/07/09/06/10/25/25b/26b + 15) görsel olarak açar; karar/rapor kuyruğu, toast dedup+temizlik, `05` felt düzeni, `06b` dünya pini, `17` viewport, K/A kart yüzleri + "05" formatı.
2. `16/16b/17` (b) temizliği: metin taşma taraması (panel sağ kenarı - 16 px güvenli pay).
3. 42 kare aynı commit'ten taze çekilsin; hedef **≥34/42** (P0'lar kapanınca bugünkü karelerle 34/42; 16/17/14/14b de kapanırsa 38/42).
4. P7/P8/P9 teslimleri geldikçe `05`, `14/14b`, `06/10/25/26`, `19/26` yeniden ölçülsün; `chip_stack_10_a`/`ui_newspaper_template_a`/`card_faces`/`dec_*` paket notları `ART_INSCENE_AUDIT_r10.md` §7'de.

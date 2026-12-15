# House Edge — Görsel Kapı Bağımsız Denetimi (Tur r9)

> Tarih: 15 Aralık 2026 · Rol: bağımsız sanat yönetmeni / UI denetçisi (üçüncü ölçüm; QA r9 tablosundan bağımsız)
> Taban: `origin/main` @ `1ffdc79` (FIX-6…FIX-10 + TOOL-1) · Kareler: `%TEMP%\opencode\qa9\screens\*.png` (37 PNG, 1920×1080; byte-özdeş çift yok)
> Yöntem: 37 karenin tamamı `read` ile açılıp gözlendi; **21 referansın tamamı** (R-01…R-21) yan yana karşılaştırıldı; 17 kritik bölge tam çözünürlükte kırpılıp tekrar bakıldı; ölçümler Pillow + numpy + scipy ile bu kareler üzerinde alındı (L, doygunluk, düzlük, kenar, `#E6E6E6` bileşenleri, `>244` beyaz alan, kontrast, piksel kutuları). Unity açılmadı; gerçek fare/klavye kullanılmadı. Kök nedenler `origin/main` @ `1ffdc79` kaynak dosyalarından okundu.
> İlgili: `VISUAL_PUNCHLIST_r9.md` (VP9-01…27), `ART_INSCENE_AUDIT_r9.md`, `MARKET_ADOPT_r9.md`, `SMOKE_BUGS_wave1_r9.md`, `SCREENSHOT_LINT_r9.md`, `VISUAL_GATE.md` (v2 kalibrasyon).

---

## 0. Yönetici özeti

- **Puan ortalamam: 111 / 37 = 3,00 / 5.** r8 bağımsız ortalaması 2,37 → **+0,63**.
- **Yeni kalibrasyonlu kapı: 16 / 37 GEÇTİ.** Eski (v1) eşiklerle aynı kareler **0 / 37** veriyordu; QA r9 da sıkı kapıda 0/37 diyor. Aradaki fark, gerçek kusurları değil 22 px gövde ve 60–110 parlaklık dayatmasını ölçüyordu. Ayrıntı §6.
- **P0: 4 · P1: 16 · P2: 7.** P0'lar: (1) modal/dim üstünde kalan `Wardrobe/Staff` düğmeleri, (2) `19` karar kartındaki dev `S` placeholder, (3) ham `blocked_by_trash` + üç kez basılan placement toast'u, (4) 10 değerli kartın `0`/boş yüz basması.
- **En büyük gerçek kazanım:** `08b`/`24` taşınma onayı, `09` PLAN'ın ışık/toast düzeni, gece ışıkları, gardırop/personel, menü Continue durumu. **En büyük hayal kırıklığı:** dört mini oyun ve gece sahneleri "gerçek içerik" oldu ama hâlâ aynı katman/ham metin hatalarıyla vitrinde.
- **Kalibrasyon sonrası kapı anlamlı çalışıyor:** `20_newspaper` (4, a/b yok) geçiyor; `03_street_hand` (3) 10♥ kartı ve modal üstündeki Wardrobe yüzünden kalıyor; `09_venue_plan` (3) ham ID + üçlü toast + kesik başlık yüzünden kalıyor. Yani parlaklık değil, **gerçek kusur** kapıyı kapatıyor.

---

## 0.1 Ölçüm düzeltmesi (r8 tablosu ve QA r9 ile uyuşmazlık)

Üç noktayı kanıtla düzeltiyorum; bunlar r9 yorumunu doğrudan etkiliyor:

1. **r8'in "boş mini oyun" puanları fiilî r8 PNG'leriyle çelişiyor.** `qa8/screens/13_minigame_roulette.png`, `14_minigame_blackjack.png`, `08c_minigame_slot.png`, `08_minigame.png` ve `19_decision_card.png` klasörde **vardı** ve dördünde de gerçek oyun yüzeyi (çark+ızgara, kartlar, kabin+makaralar, Hi-Lo masası) görünüyordu. `VISUAL_GATE_r8.md` bunlara 1 vermiş, `19` için "kanıt yok" demiş. Bu tur r9'da bu ekranların "1→3 kazanımı" diye yazılması doğru değil; **ölçüm düzeltmesidir**, görsel kazanım değildir. r8 ortalaması 2,37 tarihsel taban olarak korunuyor; kazanım listesi fiilî diff'lere göre yazıldı.
2. **`Higher` kontrastı 2,70:1 değil.** r9 `03_street_hand` kırpımında metin **koyu lacivert `rgb(28,42,59)`**, zemin `rgb(73,177,108)` → **6,38:1 (WCAG AA ✓)**. "Beyaz metin 2,70:1" ölçümü yanlış örnekten alınmış. `VP8-17` kapanmıştır; `FIX-13` kapsamındaki "Higher kontrastı" maddesi ölçüm hatasıdır. `FIX-13`'ün gerçek işi sokak fiş etiketleri ve seçili fiş olmalı.
3. **`08_citymap` r8 ile piksel-özdeş** (MAD 0,00). Bu ekran bu turda hiç değişmemiş; 4 puanı korunuyor. Buna karşılık `05`, `05c`, `03_tutorial`, `04`, `06_street_report`, `05b`, `05d`, `23`, `27` de neredeyse hiç değişmemiş (MAD 0,10–2,24). r9'un gerçek değişimi 06/09/10/12/15/16/17/18/24/25/26 ve 08b'de.
4. **Ortalama farkının yaklaşık +0,27'si ölçüm düzeltmesidir.** `13/14/08c/08` için r8'in 1'leri fiilî karelerle uyuşmuyor; bunları 3'e çekmek (+8 puan) ve `19`'un artık kanıtlı olması (+2 puan) 10/37 = +0,27 eder. **Gerçek görsel kazanım ~+0,36**; yine de r8→r9 yönü pozitif ve en büyük pay 08b/09/16/17/25/26'da.

---

## 1. 37 ekran tablosu

Puan: tavansız gerçek benzerlik/olgunluk (1–5). "Kalan" yeni kalibrasyona göredir: **a/b = otomatik KALDI**, `P0/P1/P2` punch listesi, `WARN e/f/g` puanı düşürür ama tek başına kapatmaz. Hüküm: GEÇTİ = puan ≥3 + a/b yok + P0 yok.

| # | Ekran | Ref | r8 | QA r9 tavansız | **Benim** | Δ | Kalan (yeni kalibrasyon) | En büyük 3 fark (kanıt) | Hüküm |
|---:|---|---|---:|---:|---:|---|---|---|---|
| 1 | `01_mainmenu` | R-11 | 3 | 3 | **3** | = | WARN e,g | 1) Gece sokağı + altın `HOUSE EDGE` + tek sütun krem kapsül; R-01/R-11 dili güçlü. 2) `CONTINUE` pasif gri, yanında `NO SAVE YET` kapsülü — r8'in "birebir aynı" kusuru kapandı. 3) Sağ üst ~520×300 koyu alan boş; sorumluluk satırı 16 px; L=62,2 (bant içi). | **GEÇTİ** (İYİ YOLDA) |
| 2 | `09_continue` | R-11 | 2 | 3 | **3** | ▲ | WARN e,g | 1) `CONTINUE` artık altın çerçeve/glow ile aktif; 01'den durum farkı net. 2) Hâlâ kayıt özeti yok (son gece, mekân, kasa); sadece menü tekrarı. 3) L=62,1; sahne dışında yeni bilgi yok. | **GEÇTİ** |
| 3 | `02_character` | R-11 | 2 | 3 | **3** | ▲ | P1-15, WARN e,f,g | 1) Sağ kart değerleri (`1/1/1`) artık kesiksiz; yardım kutusu kart içinde. 2) `NAME` giriş kutusu ve origin kartları yok; yalnız `No name yet` özet satırı (R-11'de ad kutusu var). 3) Sağ kart alt yarısı boş; açıklamalar 15–16 px; düzlük %61,3; alt şerit düz koyu. | **GEÇTİ** (NAME P1) |
| 4 | `02b_character_randomize` | R-11 | 2 | 3 | **3** | ▲ | P1-15, WARN e,f,g | 1) Randomize kadın karakter + `2/2/1` değerleri tam görünür. 2) Aynı NAME/origin eksiği. 3) Alt yarı düz koyu; sağ kart üstü boş; düzlük %61,1. | **GEÇTİ** |
| 5 | `02c_character_attributes` | R-11 | 3 | 3 | **3** | = | WARN e,f,g | 1) `Unspent points: 0` + 3 nitelik + `−/+` düğmeleri; değerler kesiksiz. 2) `+` düğmeleri kart iç çerçevesine ~2 px; açıklamalar 15–16 px. 3) Alt şerit boş; R-11'in origin/name blokları yok. | **GEÇTİ** |
| 6 | `03_tutorial` | R-18 | 4 | 4 | **4** | = | WARN e,g | 1) Tam kanama izometrik plaza; 4 prop + 4 figür + Necmi zeminde; sıcak lamba havuzu dengeli. 2) Öğretici kartı (28,766)-(880,979) hiçbir etiketi kesmiyor; gövde metni var. 3) `High-card lamp` prop'u ~35×45 px yeşil tabela gibi; kart gövdesinin ~%35'i boş. | **GEÇTİ** (HEDEFTE) |
| 7 | `04_street_scene` | R-18 | 4 | 4 | **4** | = | WARN e,g | 1) Tooltip (890,360)-(1240,475) koyu lacivert + altın; 4 satır okunur, çakışma yok. 2) `High-card lamp` hâlâ okunmuyor; `Barbut wall` serbest duvar gibi. 3) Sol alt öğretici kartı boş kaldırımı kaplıyor; L=102,8. | **GEÇTİ** (HEDEFTE) |
| 8 | `07_hud_goal` | R-18 | 3 | 4 | **3** | = | WARN e,g | 1) 2. gece durumu (kasa $175, `$175/$500`) — 04'ten içerikçe farklı, tekrar değil. 2) Hedef/HUD vurgusu yok; `OBJECTIVES` aynı. 3) Tooltip yok; öğretici kartı yine sol altı kaplıyor. | **GEÇTİ** |
| 9 | `03_street_hand` | R-13 | 3 | 3 | **3** | = | **b**, P0-04, WARN e,g | 1) 10♥ kartı **`0` + taç, pip yok** (x≈684-784, y≈296-492) — 10 değeri yanlış basılıyor; oyuncu eli yanlış okur. 2) `Wardrobe` kapsülü dim overlay üstünde (25,781)-(177,819) duruyor; modal dışında asılı. 3) `Higher`/`Lower` kontrastı aslında **6,38:1 / 5,46:1** (düzeltme); kart ~100×145, alt 130 px boş; fişlerin ilki boş krem. | **KALDI** (b + P0) |
| 10 | `05_street_minitable_hilo` | R-13 | 2 | 2 | **2** | = | **a,b**, P0-01, P1-05, WARN e,g | 1) Seçili `$30` fişi **bomboş krem daire** (395,635)-(463,704); `$10` fişi **beyaz kare** (720,632)-(772,684). 2) Çuha 1100×280 içinde yalnız 1 arka kart; sol %60 boş, "bet" ipucu yok. 3) `Wardrobe` modal dışında; alt panel 700–870 boş; L=58,1. | **KALDI** (a+b) |
| 11 | `05b_cheat_bar` | R-13 | 3 | 3 | **3** | = | **b**, P0-01, WARN e,g | 1) Zamanlama çubuğu tam görünür (394–1496, 833–871); yeşil hedef + beyaz işaretçi + `SPACE`. 2) Toast (1648,112)-(1900,326) 252×214, içinde 2 satır; alt ~130 px boş. 3) `Wardrobe` modal dışında; alt panel boş; L=64,9. | **KALDI** (b) |
| 12 | `05c_craps` | R-13 | 3 | 3 | **3** | = | **b**, P0-01, WARN e,g | 1) `UNDER 7`/`OVER 7` krem kapsül + koyu metin, okunur; `Roll dice` net. 2) Çuhada yalnız 1 ipucu + 2 kapsül; zar yüzeyi/alan yok, alt 170 px boş. 3) `Wardrobe` modal dışında; L=60,8. | **KALDI** (b) |
| 13 | `05d_shell` | R-13 | 3 | 3 | **3** | = | **b**, P0-01, P1-07, WARN c,e,g | 1) 3 kupa eşit aralıkta, kırmızı şeritli; teneke görünüm düzeldi. 2) Temas gölgesi yok; orta kupanın arkasında ikinci soluk kupa ekosu (x≈880-1010, 380-480). 3) `Wardrobe` modal dışında; çuha/alt panel boş; L=57,5. | **KALDI** (b) |
| 14 | `06_street_report` | R-09 | 3 | 3 | **3** | = | **b**, P1-16, WARN e,g | 1) Boş nokta satırları yok; `Won on the street +$25`, `No expenses tonight`, NET LOSS −$25, 7-night tek çubuk. 2) INCOME sütunu 1 satır + ~300 px boş; R-09'un 5 satırlık ikonlu dengesi yok. 3) **HUD Cash $183, altta `Total Cash: $175`**; `Wardrobe` dim üstünde; L=43,1. | **KALDI** (b + veri) |
| 15 | `12_report` | R-09 | 2 | 3 | **3** | ▲ | **b**, WARN e,g | 1) PLAN/BUILD/DONE sızıntısı **yok**; rapor arkası temiz. 2) INCOME 1 satır (Gaming revenue +$961), EXPENSES 5 satır; gelir sütunu ~%55 boş; 2–7. geceler `−` (geçmiş veri yok). 3) `Wardrobe/Staff` düğmeleri dim üstünde; metin 14–16 px; L=54,2. | **KALDI** (b) |
| 16 | `08_citymap` | R-04 | 4 | 4 | **4** | = | WARN e,g | 1) İzometrik liman adası, 6 pin + isim, `YOU (#4)`, 4 satırlık leaderboard, 3 milestone; R-04 kompozisyonu güçlü. 2) `CITY LEADERBOARD`/`CITY MILESTONES` başlıkları altın çizgiye değiyor (dekoratif temas — b-minor WARN); leaderboard 4 satır (R-04: 5), patron sayısı yok. 3) Alt satırlar 12–14 px; 4 satır altında ~100 px boş. | **GEÇTİ** (HEDEFTE) |
| 17 | `08b_citymap_relocate` | R-04 | 1 | 3 | **3** | ▲ | WARN g | 1) Artık **gerçek taşınma onayı**: `Relocate to Hotel Basement`, 5 satır, `Confirm relocation`/`Cancel`; host ve 100×100 beyaz kare **yok**. 2) Harita x=1400'de bitiyor; sağda 520 px boş koyu alan (kompozisyon). 3) `Sold for +$3,600` yeşil-soluk; modal alt yarısı boş; L=54,0. | **GEÇTİ** |
| 18 | `24_relocate_confirm_t2` | R-04 | 2 | 3 | **3** | ▲ | WARN g | 1) Tek 5 satırlık özet; `Old venue`/`Items` çift yazımı **kapandı**; hesap tutuyor (30.000−6.000−570+900=24.330). 2) Aynı sağ 520 px boş bant. 3) `Sold for +$900` düşük vurgu; buton çift kenar gölgesi; L=54,1. | **GEÇTİ** |
| 19 | `09_venue_plan` | R-19 | 2 | 3 | **3** | ▲ | **a,b**, P0-03, P1-01, P1-02, P1-03, P1-04, WARN e,f,g | 1) Bloom **gitti**, `BUILD MODE` ve `OPEN NIGHT` görünür; toast sol sütuna taşındı. 2) Toast'ta **ham `blocked_by_trash`** + 3 mesaj üst üste (28,563)-(356,704); `PLAN` başlığının üstü ~5 px kesik. 3) Gövde 16 px TMP (görsel ~13 px) / **2,73:1**; katalog ikonları ~110×70 px, `Street Craps Ta...` kesik; sağ panel %27. | **KALDI** (a+b) |
| 20 | `15_placement_ghost` | R-19 | 2 | 3 | **2** | = | **b**, P0-01, P1-02, P1-06, WARN c,g | 1) Kırmızı hayalet görünür; ancak **(460,780)-(700,880)** arasında odanın zemini/dışına taşmış, duvarın altında asılı. 2) Izgara hücresi vurgusu yok; yerleşimin geçerli/geçersiz olduğu okunmuyor. 3) `PLAN` başlığı kesik; `Wardrobe/Staff` dim üstünde; öğretici kartı boş; L=126,5. | **KALDI** (b + P1) |
| 21 | `06_venue_night` | R-17 | 2 | 3 | **3** | ▲ | **b**, P1-01, P1-02, P1-03, WARN e,g | 1) Işık patlaması **yok**; ~9 chibi, 3 masa, sıcak ampuller; R-17 havasına yaklaştı. 2) PLAN paneli gece boyunca açık (%27); `Hired.` **üç kez** üst üste krem kutuda (28,563)-(356,736). 3) Öğretici kartı gövdesi boş; bar/yemeklik yok; sağ oda boş; L=125,0. | **KALDI** (b) |
| 22 | `10_venue_night_crowd` | R-17 | 2 | 3 | **3** | ▲ | P1-01, P1-03, WARN e,g | 1) ~10 chibi, masalarda oturanlar; gece sonu kalabalığı R-17'ye yakın. 2) PLAN paneli açık; öğretici kartı boş; sağ/ön plan geniş boş. 3) Bar/avize/sahne yok; L=122,3 (krem HUD nedeniyle bant üstü). | **GEÇTİ** (gece planı P1) |
| 23 | `06b_instant_event` | R-15 | — | 2 | **2** | = | **a,b**, P1-03, P1-08, WARN g | 1) `EVENT LOG` (Jackpot, Mess on the Floor) görünür; olay ikonu karede **ayırt edilemiyor**. 2) PLAN açık; `Renovation complete.` toast'u 350×190 krem kutuda tek satır, gövde boş. 3) Öğretici kartı boş; R-15'in 20+ chibi/olay pinleri yok; L=127,3. | **KALDI** (a+b) |
| 24 | `13_minigame_roulette` | R-21 | 1 | 3 | **3** | ▲ | **b**, P1-09, WARN e,g | 1) Gerçek çark + 37'lik ızgara + `LAST NUMBERS` + sonuç; R-21'in yapısı var. 2) Seçili **RED bahsi boş altın oval** (958,596)-(1040,628), "RED" yazısı yok; last numbers tek satır. 3) Alt 120 px boş, sağ sütun boş; `Staff` kapsülü modal kenarında kesik; L=60,8. | **KALDI** (b) |
| 25 | `14_minigame_blackjack` | R-12 | 1 | 3 | **3** | ▲ | **a,b**, P0-04, WARN e,g | 1) Gerçek blackjack: Dealer 8 + arka, `You: 18`, HIT/STAND/DOUBLE DOWN. 2) **10♣ kartı boş krem `0♣`** (866,528)-(952,650); pipsiz, okunmuyor. 3) Yeşil alanın ~%70'i boş; `Staff` kapsülü kesik; L=66,9. | **KALDI** (a+b) |
| 26 | `08c_minigame_slot` | R-12 | 1 | 3 | **3** | ▲ | **b**, WARN e,g | 1) Gerçek kabin + paytable + 3 makara + WIN/BET + SPIN; R-12 yapısı var. 2) Seçili fiş yok (10/25/50/100 hepsi koyu); SPIN düz sarı bar. 3) Alt ~90 px boş; `Staff` kapsülü modal kenarında kesik; L=57,6. | **KALDI** (b) |
| 27 | `08_minigame` | R-13 | 1 | 3 | **3** | ▲ | **a,b**, P1-10, WARN e,g | 1) `HI-LO MINI-GAME` doğru başlık; felt + POT + HOW TO PLAY + previous cards + result dolu. 2) Current card 2♣ **eğik krem dikdörtgen üstünde** (kart zemini kesilmemiş, yapıştırılmış); previous card minik. 3) Alt 100 px boş; `Staff` kapsülü kesik; L=63,1. | **KALDI** (a+b) |
| 28 | `16_wardrobe` | R-05 | 2 | 3 | **3** | ▲ | **b**, P0-01, P2-04, WARN e,g | 1) 7 kompakt satır, 7/12 göstergesi, `Buy $600` yeşil / `Wear` krem / `Remove` kırmızı — **zeytin düğme kapandı**. 2) Stale placement toast'u **3 kez** solda (28,563)-(356,736); arkada PLAN+`OPEN NIGHT` açık. 3) `Buy` soluk adaçayı (pasif görünüm); satır ikonları ~34 px; L=65,2. | **KALDI** (b) |
| 29 | `17_staff_panel` | R-10 | 2 | 3 | **3** | ▲ | **b**, P1-11, WARN e,g | 1) 3 çalışan, 10 segmentli Morale/Fatigue, 3 aday, renkli Leave/Fire/Hire; ASCII metre **kapandı**. 2) 2. aday (`Deniz Larsen`) panel altında kesik (800–880); `Scroll for assignments…` aday metnine biniyor. 3) Stale toast 3 kez solda; arkada PLAN; L=75,9. | **KALDI** (b) |
| 30 | `18_ranking` | R-04 | 3 | 3 | **3** | = | **a**, P1-12, WARN e,g | 1) Haftalık tablo iskeleti + sıra/venue/value/weekly/rep sütunları var; boş durum metni net. 2) **Night 8'de "NO WEEKLY TABLE YET"** — tablo 7. gecede açılmalı; satır adları gri placeholder barları. 3) Arkada şehir leaderboard'u ikinci kez görünüyor; alt %35 boş; L=58,5. | **KALDI** (a + state) |
| 31 | `19_decision_card` | R-14 | — | 3 | **2** | — | **a,b**, P0-02, P1-13, WARN g | 1) Kart metni/3 seçenek okunur; başlık `Your Bouncer Went Too Far`. 2) Sol illüstrasyon alanı **300×400 düz lacivert + dev `S`** (595,440) — R-14'ün polis portresi gibi bir görsel yok. 3) Arkada PLAN açık, `Trash cleared. Renovation complete.` stale toast'u solda; L=74,6. | **KALDI** (a+b) |
| 32 | `20_newspaper` | R-07 | 3 | 4 | **4** | ▲ | WARN e,g | 1) Tek baskı; çift hayalet **yok**; masthead/manşet/foto/alıntı/yan sütun/`CONTINUE` dolu. 2) Alıntı kutusu ~155×250, yalnız 2 satır + imza; %60 boş. 3) Foto 465×250 (R-07 oranına yakın), yan sütun gövdesi 14–16 px; L=97,1. | **GEÇTİ** (HEDEFTE) |
| 33 | `22_cutscene` | R-08 | 3 | 3 | **3** | = | WARN e,g | 1) Temiz sinema çerçevesi; altın çerçeveli tier1 kesiti (bar, avize, 10 chibi), altyazı, `1/3`, `SKIP`. 2) Konuşmacı portresi/isim kutusu yok (R-08'de var); altyazı 20 px. 3) Sağ/sol siyah bantlar geniş; L=40,9; sızıntı yok. | **GEÇTİ** |
| 34 | `23_save_slots` | R-11 | 2 | 3 | **3** | ▲ | WARN e,g | 1) `Load` krem / `Delete` kırmızı; boş slotlar gri pasif — ayrım kapandı. 2) Meta satırı (`Night 11 · Hotel Basement · $78187 · …`) slot adının **üstünde**; hiyerarşi ters. 3) 4 satırın 2'si boş; binlik ayırıcı yok; L=50,2. | **GEÇTİ** |
| 35 | `25_tier2_night` | R-16 | 2 | 3 | **3** | ▲ | **b**, P0-03, P1-01, P1-03, WARN e,g | 1) Mor neon okunur; ~8 chibi, 5 masa, çok odalı kesit; R-16'ya yaklaştı. 2) PLAN açık (%27) + **3 stale toast** solda (`Cannot place…` ×2 + `Placed Hi-Lo Table`). 3) Bar/sahne/oturma köşeleri yok; alt orta zemin boş; L=115,9. | **KALDI** (b) |
| 36 | `26_tier3_night` | R-20 | 2 | 3 | **3** | ▲ | **b**, P1-01, P1-03, P1-14, WARN e,g,h | 1) Kırmızı lambri + altın detay + ~13 chibi; R-20'nin salon havası var. 2) PLAN + 3 stale toast solda; **mavi-beyaz karo zemin** (760,340)-(1320,740) ahşapla çelişiyor. 3) Sahne/bar/VIP odası yok; duvar panelleri çıplak; L=112,2. | **KALDI** (b) |
| 37 | `27_settings` | R-11 | 3 | 3 | **3** | = | WARN f,g | 1) Seçili çözünürlük **altın dolgu**; slider'lar/`RESUME` düzenli. 2) `Fullscreen` boş gri kare, `Kara Necmi tips` yeşil daire — onay dili tutarsız. 3) L=42,4 (eski bant dışı; yeni WARN), panel arkasında logo `E`si kesik; kenar 0,0073. | **GEÇTİ** |

**Puan ortalamam: 111 / 37 = 3,00 / 5.** Dağılım: 4 → 4 ekran (`03_tutorial`, `04`, `08`, `20`); 3 → 29; 2 → 4 (`05`, `06b`, `15`, `19`); 1 → 0.
**Yeni kapıya göre geçen: 16 / 37** (`01, 09_continue, 02, 02b, 02c, 03_tutorial, 04, 07, 08_citymap, 08b, 24, 10_venue_night_crowd, 20, 22, 23, 27`).
**Kalan 21:** 9, 10, 11, 12, 13, 14, 15, 19, 20, 21, 23, 24, 25, 26, 27, 28, 29, 30, 31, 35, 36 (tablo sıra numaraları).
**a/b otomatik taşıyan kare sayısı: 21.** Bunların 16'sı tek bir kök nedene bağlı: modal/dim üstünde kalan `Wardrobe/Staff` düğmeleri; 6'sı stale/üçlü toast; 3'ü placeholder (S, boş fiş, gri isim barları); 2'si yanlış kart yüzü.

---

## 2. Otomatik ölçüm tablosu (Pillow; yeni bant yalnız WARN)

| Ekran | L | Doygunluk | Düzlük % | Kenar | E6 en büyük bileşen | `>244` px | Not |
|---|---:|---:|---:|---:|---:|---:|---|
| 01_mainmenu | 62,2 | 0,293 | 16,8 | 0,0105 | <1.500 | 52.289 | koyu menü, bant içi |
| 09_continue | 62,1 | 0,294 | 17,0 | 0,0104 | <1.500 | 62.378 | koyu menü |
| 02_character | 93,7 | 0,351 | 61,3 | 0,0096 | <1.500 | 37.485 | krem kartlar |
| 02b_randomize | 93,0 | 0,354 | 61,1 | 0,0098 | <1.500 | 37.311 | krem kartlar |
| 02c_attributes | 93,1 | 0,355 | 61,1 | 0,0090 | <1.500 | 38.759 | krem kartlar |
| 03_tutorial | 103,5 | 0,240 | 15,3 | 0,0157 | <1.500 | 71.096 | krem HUD |
| 04_street_scene | 102,8 | 0,246 | 15,3 | 0,0162 | <1.500 | 71.057 | krem HUD |
| 07_hud_goal | 104,0 | 0,238 | 15,4 | 0,0156 | <1.500 | 71.077 | krem HUD |
| 03_street_hand | 60,0 | 0,405 | 41,0 | 0,0116 | <1.500 | 6.574 | modal; L sınırda |
| 05_minitable | 58,1 | 0,407 | 42,3 | 0,0108 | <1.500 | 4.906 | boş fiş |
| 05b_cheat_bar | 64,9 | 0,387 | 37,9 | 0,0119 | <1.500 | 7.038 | toast obez |
| 05c_craps | 60,8 | 0,402 | 40,8 | 0,0102 | <1.500 | 684 | iskelet çuha |
| 05d_shell | 57,5 | 0,405 | 42,2 | 0,0098 | <1.500 | 684 | gölgesiz kupa |
| 06_street_report | 43,1 | 0,378 | 32,8 | 0,0072 | <1.500 | 371 | koyu modal |
| 12_report | 54,2 | 0,383 | 35,5 | 0,0095 | <1.500 | 371 | koyu modal |
| 08_citymap | 104,3 | 0,346 | 22,0 | 0,0231 | <1.500 | 67.808 | en iyi kare |
| 08b_relocate | 54,0 | 0,445 | 40,1 | 0,0080 | <1.500 | 4.433 | modal |
| 24_relocate_t2 | 54,1 | 0,446 | 40,1 | 0,0079 | <1.500 | 4.433 | modal |
| 09_venue_plan | 131,0 | 0,241 | 20,0 | 0,0198 | <1.500 | 134.938 | krem panel |
| 15_ghost | 126,5 | 0,253 | 21,2 | 0,0196 | <1.500 | 134.753 | krem panel |
| 06_venue_night | 125,0 | 0,245 | 23,4 | 0,0177 | <1.500 | 139.875 | ışık düzeldi |
| 10_night_crowd | 122,3 | 0,249 | 24,0 | 0,0180 | <1.500 | 139.873 | kalabalık |
| 06b_instant | 127,3 | 0,238 | 23,0 | 0,0175 | <1.500 | 139.957 | olay ikonu yok |
| 13_roulette | 60,8 | 0,429 | 35,5 | 0,0161 | <1.500 | 249 | gerçek çark |
| 14_blackjack | 66,9 | 0,442 | 29,4 | 0,0107 | <1.500 | 7.264 | 10♣ boş |
| 08c_slot | 57,6 | 0,428 | 35,9 | 0,0134 | <1.500 | 24.259 | kabin |
| 08_minigame | 63,1 | 0,434 | 31,2 | 0,0111 | <1.500 | 12.898 | kart yapıştırma |
| 16_wardrobe | 65,2 | 0,357 | 40,3 | 0,0134 | <1.500 | 1.581 | kompakt liste |
| 17_staff | 75,9 | 0,367 | 30,4 | 0,0152 | <1.500 | 1.394 | aday kesik |
| 18_ranking | 58,5 | 0,386 | 28,6 | 0,0120 | <1.500 | 0 | gri barlar |
| 19_decision | 74,6 | 0,330 | 35,2 | 0,0139 | <1.500 | 5 | dev S |
| 20_newspaper | 97,1 | 0,395 | 32,9 | 0,0104 | **12** | 42 | E6 temiz |
| 22_cutscene | 40,9 | 0,335 | 25,7 | 0,0112 | <1.500 | 2.684 | siyah bant |
| 23_save_slots | 50,2 | 0,397 | 34,2 | 0,0078 | <1.500 | 0 | koyu |
| 25_tier2 | 115,9 | 0,278 | 20,6 | 0,0204 | <1.500 | 139.567 | neon |
| 26_tier3 | 112,2 | 0,327 | 25,4 | 0,0215 | <1.500 | 139.582 | karo zemin |
| 27_settings | 42,4 | 0,367 | 40,0 | 0,0073 | <1.500 | 0 | koyu |

**Notlar:** r9'da `#E6E6E6` ±8 **hiçbir bağlantılı bileşen 1.500 px'i geçmiyor**; eski 10.057 px'lik PLAN sekme şeridi parçalanmış (BUG-R9-09 artık bilgi). `>244` sayıları krem HUD/panel yüzeyidir; lint'in "≥90×90 saf beyaz (≥250)" kuralını ihlal eden blok yok. Kontrast: `Higher` koyu metin/yeşil **6,38:1**, `Lower` beyaz/kırmızı **5,46:1**; PLAN gövdesi `rgb(146,147,145)` / `rgb(229,227,220)` **2,73:1**; `OPEN NIGHT` krem/olive **~4,7:1** (okunur, sadece soluk); `16 Buy` koyu/pale green **~6,1:1**.

---

## 3. r8 → r9 gerçek kazanımlar (en büyük 5)

1. **Taşınma onayı düzeldi: `08b` 1→3, `24` 2→3.** `08b` artık gerçek `Relocate to Hotel Basement` kartı; HI-LO hostu ve 100×100 saf beyaz kare yok. `24` tek 5 satırlık özet; çift bilgi ve arka `Relocate here` yok; hesap tutuyor. (MAD 57,3 / 28,8 — turun en büyük iki değişimi.)
2. **`09_venue_plan` 2→3: ışık ve katman.** Sarı bloom gitti, `BUILD MODE` kurdelesi ve `OPEN NIGHT` ilk kez tam görünür; toast sağ üstten sol sütuna taşındı. Buna karşın ham `blocked_by_trash` ve üçlü tekrar aynen duruyor (P0-03).
3. **Gece ışıkları: `06/10/25/26` 2→3.** Tier1 merkez patlaması, Tier2 mor sis ve Tier3 altın topları yok; chibiler okunur (06 ~9, 10 ~10, 25 ~8, 26 ~13). Sahne hâlâ PLAN'ın %27'sini kaybediyor ve eşya/bar eksik.
4. **`16/17` 2→3: gerçek panel dili.** Gardırop 7 kompakt satır + yeşil/krem/kırmızı düğmeler + `Showing 7 of 12`; personel 10 segmentli barlar + 3 çalışan + 3 aday. ASCII metre ve zeytin düğmeler kapandı. Stale toast + kesik aday açık.
5. **Menü Continue ve rapor/gazete/ara sahne:** `01` pasif `CONTINUE` + `NO SAVE YET`, `09_continue` altın çerçeveli aktif Continue ile ayrıştı (09 2→3). `12` PLAN sızıntısı temizlendi (2→3); `20` çift baskı hayaleti gitti (3→4); `18` tablo iskeleti geldi (3); `22` portre sahnesi/`SKIP` korundu (3).

**Kazanım sayılmayanlar (ölçüm düzeltmesi):** `13/14/08c/08` fiilî r8 karelerinde de doluydu; r9'daki değişim yalnız sonuç sayıları/başlık. `08_citymap` piksel-özdeş. `05/05b/05c/05d/06_street_report/03_tutorial/04/23/27` neredeyse hiç değişmedi.

---

## 4. Hâlâ utanç verici (12 madde, öncelik sırasıyla)

1. **`Wardrobe`/`Staff` düğmeleri modal/dim üstünde kalıyor** — 03_hand, 05 ailesi, 06/12 rapor, 13/14/08c/08, 16/17, 19, 25/26, 09/15. Aynı koordinat (25,781)-(359,819); `Staff` çoğu modalda kenardan kesik. Tek bir sorting-order hatası 16 kareyi kapıdan düşürüyor.
2. **`19` karar kartında dev `S`** — 300×400 illüstrasyon alanı düz lacivert, ortada 64 px `S` (kategori monogramı). R-14'ün portre/illüstrasyon dili yok; FIX-12 asset'leri (`dec_*`) henüz bağlanmamış.
3. **Ham `blocked_by_trash` + üç kez toast** — 09/15/16/17/25/26'da `Cannot place here (blocked_by_trash)…` ve aynı mesajın 2–3 kopyası; toast panel açılınca temizlenmiyor, kuyruk dedup etmiyor.
4. **10 değerli kart yüzü `0`/boş** — `03_street_hand` 10♥ → `0` + taç, pip yok; `14` 10♣ → boş krem `0♣`. Oyuncu eli yanlış okur; 10 değeri oyunun core'una dokunuyor.
5. **PLAN gece açık ve okunmuyor** — sağ %27, gövde 16 px TMP (~13 px görsel) / 2,73:1, başlığın üstü ~5 px kesik; gece için küçültme/açma düğmesi yok.
6. **Öğretici kartı gövdesi boş** — 06/09/10/25/26'da `Kara Necmi` + `SKIP TUTORIAL` var, gövde metni yok; 160×70 krem boşluk.
7. **Sokak fişleri** — `$10` beyaz kare (720,632), seçili `$30` boş krem daire (395,635); 05 çuhasının %60'ı boş, alt panel 700–870 ölü.
8. **Katalog** — ikonlar 208×124 kartta ~110×70; `Street Craps Ta...` ellipsis; etki çipleri yok, sadece `+6 Cap. +2 Att.` düz metin.
9. **Rulet** — seçili RED hücresi yazısız altın oval; `LAST NUMBERS` tek satır; alt 120 px ve sağ sütun boş; çip rayı yok.
10. **Ranking** — Night 8'de `NO WEEKLY TABLE YET`; isimler gri placeholder barı; arkada şehir leaderboard'u ikinci kez; 4 satır (R-04: 5).
11. **Tier3 zemin/mekân** — mavi-beyaz karo zemin (760,340)-(1320,740) ahşapla çelişiyor; bar/sahne/VIP/avize yok; 25 dekoratif olarak seyrek.
12. **Rapor/kayıt/karakter cilası** — 06'da NET LOSS yeşil kart + `Total Cash $175` vs HUD `$183`; 23'te meta adın üstünde; 02'de NAME/origin yok; 13/14/08c'de seçili fiş yok.

---

## 5. Piyasa durumu (tek cümle, MR-19)

- `03/04_street`: Two Point/Cult "tam kanama diorama + krem HUD" liginde; R-18 ile aynı sahnede duruyor, oyun yüzeyi R-13'ün gerisinde.
- `13/14/08c`: Balatro ölçüsünde masa/kabin değil; "çalışan ama düz" erken erişim mini oyunu.
- `26_tier3`: Tavern Master kesit kalabalığına en yakın kare; bar/sahne ve zemin dokusu olmadan o ligi tutmuyor.
- `20_newspaper`: Dave/Cassette nesne metaforu doğru; R-07 kompozisyonuna yaklaştı, alıntı kutusu boş.
- `08_citymap`: Two Point overlay disiplinine en yakın, "yayınlanmış oyun" duran kare.

Ayrıntı ve MR tablosu: `MARKET_ADOPT_r9.md`.

---

## 6. Kalibrasyon — VISUAL_GATE v2 (gerekçeli eşik değişikliği)

### 6.1 Eski (v1) eşikler neden yanıltıcıydı?

- **(e) "gövde ≥ 22 px"**: 37/37 karede en az bir gövde/ikincil metin 22 px altında. PLAN gövdesi **bilerek 16 px TMP** (`BuildCatalogRules.StatusFontSize = 16f`); görsel cap-height ~13 px. Rapor satırları 14–16, gazete yan sütunu 14–16, HUD etiketleri 14–15. Bu eşik tasarım kararını değil, "her metin 22 px olsun" gibi okunaksız bir dayatmayı ölçüyordu. 22 px gövde 520 px panelde iki satıra sığmaz; sonuç sistematik 0/37.
- **(f) "parlaklık 60–110"**: 18/37 kare bant dışı: `05` 58,1 · `05d` 57,5 · `06_street_report` 43,1 · `06_venue` 125,0 · `06b` 127,3 · `08b` 54,0 · `08c` 57,6 · `12` 54,2 · `18` 58,5 · `22` 40,9 · `23` 50,2 · `24` 54,1 · `25` 115,9 · `26` 112,2 · `27` 42,4 · `15` 126,5 · `09` 131,0 · `10` 122,3. Koyu modal/menü tasarımları (22, 23, 27, 06_street, 12) ile krem HUD'lı aydınlık sahneler (09/15/06/10/25/26) aynı banda sığmıyor. Dahası **gerçek kusurları kaçırıyor**: `19`'daki dev `S`, `09`'daki ham ID, `03`'teki boş fiş parlaklık bandındaydı.
- **(e) kontrast ölçümü** tek örnek piksele dayanıyordu; `Higher` için "beyaz/yeşil 2,70" yanlıştı (gerçek: koyu/yeşil 6,38). Eşik doğru, örnekleme yanlıştı.
- Sonuç: QA r9 "0/37" teknik olarak doğru, **ama ayırt edici değil**. Aynı kapı `19`'daki `S` ile `20`'deki temiz gazeteyi aynı sonuca (KALDI) düşürüyor.

### 6.2 Yeni değerler (VISUAL_GATE v2)

| Kontrol | v1 | v2 | Otomatik mi? |
|---|---|---|---|
| (a) yapıştırılmışlık / placeholder / ham ID / E6 / saf beyaz blok / modal üstünde HUD | KALDI | **KALDI** (aynı) | **Evet** |
| (b) kesilme / metin-metin çakışma / buton kapanması / aynı bilgi iki kez / modal üstünde HUD | KALDI | **KALDI** (aynı) | **Evet** |
| (b-minor) dekoratif çizginin başlığa değmesi | KALDI | **WARN** (P1) | Hayır |
| (e) gövde | ≥22 px, kontrast ≥4,5 | **≥18 px (hedef 20), ikincil ≥14 px (hedef 16), buton ≥18, HUD değer ≥28, HUD etiket ≥14; kontrast gövde ≥4,5 / büyük ≥3,0; başlık ≥ gövde+4; panelde en çok 3 tipografik basamak; birincil ad/tutar asla ellipsis değil** | **Hayır — WARN/P1** |
| (f) parlaklık | 60–110, otomatik | **40–130 öneri; koyu modal/menü 10–60 kabul (kontrast şartıyla); 3 ton basamağı zorunlu** | **Hayır — WARN** |
| (f) düzlük | >%65 KALDI | >%65 WARN, >%80 P1 (modal arka planı hariç) | Hayır |
| (f) kenar | sahne ≥0,020 | sahne ≥0,018; düz menü/modal muaf | Hayır |
| (g) boşluk | modal zemin ≤%60 | aynı; **%75 üstü P1**, gece PLAN paneli açıkken sahne ≥%70 görünür olmalı | Hayır — WARN/P1 |
| (c)/(d)/(h) | puan kırar | aynı; zemin teması/ölçek/sanat uyumu WARN | Hayır |

**Yeni geçiş kuralı:** `GEÇTİ = puan ≥ 3` **ve** `a/b yok` **ve** `P0 yok`. `e/f/g` tek başına kapatmaz; P1 olarak punch list'e girer. Böylece kapı "her ekran 22 px" demiyor, **gerçek kopukluğu** (ham ID, üst üste toast, boş fiş, kesik başlık, modal üstü HUD) yakalıyor.

### 6.3 Kalibrasyonun etkisi

- Eski v1: **0 / 37**. Yeni v2: **16 / 37**.
- Aynı yeni kuralla r8 kareleri yeniden puanlansa geçen ~10/35 olurdu (01, 02c, 03_tutorial, 04, 07, 08, 18, 20, 22, 27). Yani r9'un gerçek kazancı **+6 kare**; "0'dan 16'ya" büyük kısmı ölçüm düzeltmesidir, dürüstçe böyle yazıyorum.
- Örnek 3 ekran:
  - **`20_newspaper` → GEÇTİ (4).** a/b yok; L=97; yan sütun 14–16 px → `e` WARN; alıntı kutusu %60 boş → `g` WARN. Eski kapı 15 px metin yüzünden kalıyordu; yeni kapı görselin gerçekten iyi olduğunu söylüyor.
  - **`03_street_hand` → KALDI (3).** L=60 (eski bant içi) ama 10♥ `0` basıyor (P0-04) ve `Wardrobe` modal dışında (b). Yeni kapı parlaklık yüzünden değil, **kart ve katman** yüzünden kalıyor.
  - **`09_venue_plan` → KALDI (3).** L=131 (eski bant dışı) ama ham `blocked_by_trash` (a), üçlü toast + kesik başlık (b), 2,73:1 gövde (P1-02). Yeni kapı "aydınlık diye kaldı" demiyor; **ham ID ve okunurluk** diyor.

---

## 7. Sahibe gösterilebilir kareler

- **Gösterilebilir (16):** `01_mainmenu`, `09_continue`, `02_character`, `02b_character_randomize`, `02c_character_attributes`, `03_tutorial`, `04_street_scene`, `07_hud_goal`, `08_citymap`, `08b_citymap_relocate`, `24_relocate_confirm_t2`, `10_venue_night_crowd`, `20_newspaper`, `22_cutscene`, `23_save_slots`, `27_settings`.
- **Gösterilemez (21):** `03_street_hand`, `05`, `05b`, `05c`, `05d`, `06_street_report`, `12_report`, `09_venue_plan`, `15_placement_ghost`, `06_venue_night`, `06b_instant_event`, `13_minigame_roulette`, `14_minigame_blackjack`, `08c_minigame_slot`, `08_minigame`, `16_wardrobe`, `17_staff_panel`, `18_ranking`, `19_decision_card`, `25_tier2_night`, `26_tier3_night`.
- Not: `10_venue_night_crowd` yeni kapıdan geçiyor ama PLAN paneli/boş öğretici P1 olarak açık; sahibe "geçti" diye gösterilirken bu iki madde yazılı olarak belirtilmeli.

---

## 8. Kanıt hijyeni ve lint

- 37/37 kare 1920×1080; md5 çifti yok; 7 "neredeyse aynı" çift aynı sahnenin farklı anları (02/02b, 02b/02c, 03/04, 03/07, 04/07, 05/05d, 08b/24) — içerik farkları raporda tek tek kanıtlı.
- Lint: 14 ERROR (tamamı duplicate), 3 WARN (06b profil-dışı, 06b %20,8 ve 09 %21,5 aşırı pozlama). E6 bileşeni >1.500 px yok; saf beyaz blok yok.
- Ham ID taraması: `blocked_by_trash` 5 karede (09, 15, 25, 26, 16/17 stale kopya) görünür — (a) ihlali. `STR-`, `Smoke`, `first_` yok.
- Kadraj dışı kanıt yok; `19` bu turda var, `06b` var. "Görmediğim ekran" yok.

## 9. Sonraki tur kabul ölçütü

1. VP9 P0'lar (4) kapansın; `Wardrobe/Staff` layer'ı ve toast kuyruğu tek bir düzeltmeyle 16 kareyi açabilir.
2. 37 kare aynı commit'ten yeniden çekilsin; yeni kapıda hedef **≥24/37**.
3. PLAN gece için kapalı/açılır durum ve 20 px gövde; 10-kart atlası; rulet RED etiketi; ranking gece 8 durumu.
4. Kapı raporunda e/f WARN'ları P1 olarak listelensin; "0/37" gibi ayırt etmeyen sonuç üretilmesin.

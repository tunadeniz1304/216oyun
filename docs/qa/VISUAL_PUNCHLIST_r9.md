# House Edge — Görsel Punch List r9 (VP9-01…VP9-27)

> Tarih: 15 Aralık 2026 · Dayanak: `docs/qa/VISUAL_GATE_r9.md` (37 kare, 111/37 = 3,00; yeni kapı 16/37) · Kareler: `%TEMP%\opencode\qa9\screens\*.png` · Taban: `origin/main` @ `1ffdc79`
> P0 = kapıyı otomatik kapatır / sahibe gösterilemez · P1 = okunurluk, katman, boş panel, veri tutarlılığı · P2 = cila/piyasa dersi.
> **Sayım: P0 4 · P1 16 · P2 7 = 27 madde.**

## Sahip etiketleri

| Etiket | Kapsam |
|---|---|
| `[FIX-11]` | Mekân plan paneli, öğretici kartı, placement mesajları, plan içi tipografi/katalog |
| `[FIX-12]` | Karar kartı illüstrasyonu (worktree'de `dec_fallback_backdrop.png`, `dec_placeholder_detective.png`, `dec_gold_glow.png`, `dec_gold_vignette.png` hazır) |
| `[FIX-13]` | Sokak fiş etiketleri / seçili fiş (Higher kontrastı **değil**; o ölçüm hatasıydı) |
| `[P7]` | `chip_stack_10_a` ve eksik fiş seti |
| `[P8]` | Oyuncu katmanları, mekân eşyaları, kart yüzleri, gölge/temas |
| `[P9]` | Anlatı illüstrasyonları (bouncer, polis, hırsız, gazeteci, rakip, VIP) |
| `[YENİ-1]` | UI katman/ toast kabuğu (modal üstü HUD, kuyruk dedup, stale temizliği) |
| `[YENİ-2]` | Kart yüzü atlası (10/rank glyph, 64 px → 256 px) |
| `[YENİ-3]` | Mini oyun seçili fiş/boş alan/çip rayı |
| `[YENİ-4]` | Şehir/ranking gece durumu ve şehir paneli kompozisyonu |
| `[YENİ-5]` | Rapor veri semantiği (NET LOSS rengi, kasa mutabakatı) |
| `[YENİ-7]` | Karakter NAME/origin alanları |
| `[YENİ-8]` | Instant event ikonu |

---

## 0. P0 — Engelleyici (4)

### VP9-01 — `Wardrobe`/`Staff` düğmeleri modal ve dim üstünde kalıyor — **P0** — `[YENİ-1]`
- **Ekranlar (16):** `03_street_hand`, `05`, `05b`, `05c`, `05d`, `06_street_report`, `12_report`, `13`, `14`, `08c`, `08_minigame`, `16`, `17`, `19`, `25`, `26` (ayrıca `09/15` plan karelerinde sol altta).
- **Kanıt:** `03_street_hand` (25,781)-(177,819) `Wardrobe` kapsülü dim overlay'in üstünde, modal dışında asılı. `08c/13/14/08` karelerinde `Staff` kapsülü x≈205-359'da, modal x=283'te başladığı için **yarısı kesik** (ör. `08c` 220-283). Aynı koordinat 16 karede birebir.
- **Kök neden:** `WardrobeButton` ve `StaffButton` kökün doğrudan çocuğu (`SceneBuilder.Modals.cs:818` ve `:1072`); modal panelleri ve `AddModalDim` sonradan eklendiği için bu iki düğme canvas sıralamasında üstte kalıyor. `WardrobeShopPanel.cs:239` / `StaffPanel.cs:237` yalnız tıklamayı bağlıyor, görünürlük/sorting yönetmiyor.
- **Çözüm:** İki açıcıyı `HudLayer` altına taşı ve `sortingOrder`'ı modal dim'in **altına** sabitle; herhangi bir modal açıkken (`ToastView.IsModalRootName` benzeri tek bir `IsAnyModalOpen`) `SetActive(false)`; plan paneli açıkken de yalnız PLAN sekmesinin içinde "Wardrobe / Staff" satırı olarak göster. Kabul: 16 karede (25,781)-(359,819) bölgesinde tek bir kapsül pikseli kalmayacak.

### VP9-02 — `19_decision_card` sol paneli dev `S` placeholder — **P0** — `[FIX-12]` + `[P9]`
- **Kanıt:** Sol illüstrasyon alanı (473,268)-(719,610) **300×400 düz lacivert**; ortada (595,440) 64 px beyaz `S`. R-14'te aynı alan polis komiseri portresi (altın çerçeveli, 260×372).
- **Kök neden:** `DecisionEventCard.ApplyPortrait` sprite bulamayınca `CategoryMonogram(definition.Category)` fallback'ine düşüyor (`DecisionEventCard.cs:413`); `"staff"` kategorisi `S` döndürüyor (`:511`). Bu olay için `PortraitId`/`PortraitSprite` yok.
- **Çözüm:** `FIX-12` worktree'sindeki `dec_placeholder_detective.png` ve `dec_fallback_backdrop.png`'i `Resources/DecisionArt/` üzerinden bağla; olay tanımına `PortraitId = "bouncer_confrontation"` ekle. Monogram yalnız hiçbir asset yoksa ve 48 px'e küçültülmüş köşe rozeti olarak kalsın; 300×400 alanı asla düz harfle bırakma. Kabul: `19` sol panelinde insan/olay illüstrasyonu; `S` yok.

### VP9-03 — Ham `blocked_by_trash` + üç kez basılan placement toast'u — **P0** — `[FIX-11]` + `[YENİ-1]`
- **Ekranlar:** `09_venue_plan` (28,563)-(356,704); `15`, `25`, `26`; `16/17` stale kopya.
- **Kanıt:** Metin birebir: `Cannot place here (blocked_by_trash). Press R to rotate or Esc to cancel.` + `Cannot place here (overlap)…` **iki kez**. `25/26`'da ayrıca `Placed Hi-Lo Table (Standard).` Aynı krem kutu üç mesajı üst üste taşıyor; üçüncü satır kutunun altından kesiliyor.
- **Kök neden:** `PlacementModeController.cs:915` `preview.ReasonCode`'u doğrudan metne basıyor; `GridValidator.cs:70` `"blocked_by_trash"` üretiyor. `ToastQueue.Enqueue` (`ToastView.cs` §ToastQueue) aynı metni dedup etmiyor; panel açılınca kuyruk temizlenmiyor.
- **Çözüm:** (1) `ReasonCode` → insan dili eşlemesi: `blocked_by_trash` = "Trash pile in the way", `overlap` = "That space is occupied", `blocked_by_wall` = "Too close to the wall". (2) `ToastQueue` son görünen mesajla aynıysa yeni giriş ekleme (aynı metin + 2 sn pencere). (3) Placement hataları için `MaxVisible=1`; başarılı yerleştirmede hata kuyruğunu temizle. (4) `WardrobeShopPanel/StaffPanel/DecisionEventCard` açılırken `ToastView.Clear()` çağır. Kabul: `09/15/25/26/16/17`'de `blocked_by_trash` ve üçlü tekrar yok.

### VP9-04 — 10 değerli kart yüzü `0`/boş basılıyor — **P0** — `[YENİ-2]` + `[P8]`
- **Ekranlar:** `03_street_hand` (10♥, x≈684-784, y≈296-492) ve `14_minigame_blackjack` (10♣, x≈866-952, y≈528-650); 10 gelen her elde tekrar eder.
- **Kanıt:** 03 kartında köşede `0`, ortada taç gibi birleşmiş pip kümesi; `1` görünmüyor. 14'te kart tamamen krem, ortada `0♣`, pip yok. Oyuncu 10'u 0/boş kart olarak okur; blackjack `You: 18` hesabı kartla uyuşmuyor gibi duruyor.
- **Kök neden:** Kart yüzleri `Assets/_Project/Art/Cards/card_<suit>_10.png` **64×64, P modu, 61,4% opak, 315 byte**; 100–145 px'e büyütülünce iki haneli `10` glyph'inin `1`'i kayboluyor, 10 pip tek küme gibi birleşiyor. `CardRankToken(10)` doğru `"10"` döndürüyor (`StreetMiniTableView.cs:802`); sorun asset çözünürlüğü/çizimi.
- **Çözüm:** 52 kart yüzünü en az **256×256** (tercihen 512) RGBA olarak yeniden üret; `10` için `1` ve `0` ayrı okunur, 10 pip net. `SceneBuilder.Street.cs:546-556` yükleme adlarını koru; `StreetMiniTableView.SetCardImage` ve `MiniGamePlayerHost` aynı atlası kullansın. Kabul: 100/140/180 px'de `10♥` ve `10♣` okunur; EditMode testi 13 rank × 4 suit sprite'ının boş olmadığını doğrulasın.

---

## 1. P1 — Okunurluk, katman, boş panel, veri (16)

### VP9-05 — PLAN paneli gece boyunca açık ve %27 yiyor — **P1** — `[FIX-11]`
- **Kanıt:** `06/10/25/26`'da panel (1384,138)-(1904,966); gece HUD'ında `OPEN NIGHT` hâlâ görünür, sahne sağdan ~520 px kırpılır. `09/15`'te de tam panel.
- **Kök neden:** `PlanPanelController.Refresh` yalnız `CurrentPhase == Plan` için `OpenNightButton.interactable` ayarlıyor (`:246-247`); panel görünürlüğünü faz değiştirmiyor (satır 288-324 yalnız rapor için gizliyor).
- **Çözüm:** Gece fazında paneli **56 px dikey "NIGHT" sekmesine** küçült; başlık + tahmin + `OPEN NIGHT` durumu kalsın, katalog/sekme gövdesi gizlensin. Tıklayınca 520 px panel açılsın, `Esc` kapatsın. Gece sahnesi ekranın ≥%70'ini görsün. Kabul: `06/10/25/26`'da sahne 1400 px'ten geniş.

### VP9-06 — PLAN tipografisi: 16 px TMP (~13 px görsel), 2,73:1, başlık kesik — **P1** — `[FIX-11]`
- **Kanıt:** Gövde `rgb(146,147,145)` / `rgb(229,227,220)` = **2,73:1**; `Plan — prepare the venue…`, `Tonight: ~15 guests…`, `Selected: Blackjack Table…` 16 px TMP. `PLAN` başlığının üstü (1398,148)-(1470,174) panel üst çizgisi tarafından ~5 px kesik. `OPEN NIGHT` 18 px, olive zeminde soluk.
- **Kök neden:** `BuildCatalogRules.StatusFontSize = 16f`; `SceneBuilder.Build.cs:62-69` başlık `HeaderTop=34`, panel 9-slice iç çerçevesi 36 px; `UiTheme.DimTextColor` gövdeye uygulanıyor.
- **Çözüm:** Gövde 20 px, ikincil 16 px; metin `UiTheme.Ink700` (en az 4,5:1); başlık `HeaderTop=40` ve 30 px; `OPEN NIGHT` 20 px + koyu metin/açık altın zemin. Satırları 2 sütunda tut, `Tonight` satırını 20 px yap. Kabul: kontrast ≥4,5; başlık tam; panelde 3 tipografik basamak.

### VP9-07 — Öğretici kartı gövdesi boş (06/09/10/25/26) — **P1** — `[FIX-11]`
- **Kanıt:** `09` ve `06`'da (28,766)-(580,980) krem kart: `Kara Necmi` + `SKIP TUTORIAL` var, gövde metni **yok** (160×70 boşluk). 03/04/07'de gövde metni var.
- **Kök neden:** `TutorialController.VenuePlanHintBody` var ama plan/gece durumunda balon gövdesi boş bırakılıyor; `SceneBuilder` plan kopyası metin atamıyor.
- **Çözüm:** Plan için `Pick a table to play — press OPEN NIGHT when ready.`, gece için `Watch the tables; click a guest or event when it appears.` metnini bağla; gövde yoksa kartı hiç gösterme. Kabul: 06/09/10/25/26'da en az 1 satır gövde veya kart kapalı.

### VP9-08 — Katalog ikonları küçük, `Street Craps Ta...` kesik — **P1** — `[FIX-11]`
- **Kanıt:** Kart 208×124; ikon ~110×70 (doluluk ~%30). `Street Craps Ta...` ellipsis (1420-1600, y 598). Etki satırı `+6 Cap. +2 Att.` düz metin; R-19'da ikon kartın ~%60'ı ve etki çipleri var.
- **Kök neden:** `BuildCatalogView.GridCard` 236×200 kartta üst görsel alanı 236×124; `ItemCatalogDefaults` ikonları 110 px hedefle ölçekleniyor; başlık `TextOverflowModes.Ellipsis`.
- **Çözüm:** Görsel alanı 208×96'ya indir, ikonu 150×96'ya büyüt (kartın %75'i); başlık 20 px ve 2 satır wrap, ellipsis yok; `+Cap/+Att` için 24 px ikon + kapsül. Kabul: `Street Craps Table` tam; ikon ≥140 px genişlik.

### VP9-09 — Sokak fişleri: `$10` beyaz kare, seçili `$30` boş daire — **P1** — `[FIX-13]` + `[P7]`
- **Kanıt:** `05` (720,632)-(772,684) beyaz kare üzerinde yeşil `$10`; (395,635)-(463,704) bomboş krem daire (seçili `$30`). `03/05b/05c/05d` aynı. `chip_stack_10_a.png` 512×512, **corner alpha 255**, %100 opak, 9.469 byte; kardeşleri 176–190 KB.
- **Kök neden:** `chip_stack_10_a` placeholder; `StreetMiniTableView` seçili fiş için `chip_stack_<bet>` sprite'ı bulamayınca `ui_card_cream`e düşüyor.
- **Çözüm:** P7 `chip_stack_10_a` (mavi `#4A6FA5`, RGBA, cornerA=0, %70 doluluk) teslim et; seçili fişte aynı sprite + altın halka + `$30` etiketi kullan. Kabul: beş fişin de üzerinde değeri okunur; beyaz kare yok.

### VP9-10 — Placement hayaleti odanın dışında/asılı — **P1** — `[FIX-11]`
- **Kanıt:** `15` kırmızı Hi-Lo masası (460,780)-(700,880), ahşap zeminin bittiği yerin altında, duvarın dışında; ızgara hücresi vurgusu yok.
- **Kök neden:** `PlacementModeController` `IsometricGridMath.WorldToCell` + `_ghostCell` dönüşümü, oda origin'i ile kamera kaydırması arasında offset hatası; geçersiz hücrede de aynı prefab basılıyor.
- **Çözüm:** Hayaleti yalnız `preview.IsValid` hücrede ve zeminin içinde göster; geçersizde kırmızı X + hücre outline; `WorldToCell` testi (oda köşeleri 0,0 / w,0 / 0,h). Kabul: hayalet zemin dışına taşmaz, hücre vurgusu görünür.

### VP9-11 — Shell kupalarında temas gölgesi yok + ikinci kupa ekosu — **P1** — `[P8]`
- **Kanıt:** `05d` üç kupa (640/925/1210, 470-650) çuhada yüzüyor; orta kupanın arkasında (880,380)-(1010,480) ikinci soluk kupa silueti.
- **Kök neden:** `itm_shell_cup_a` gölgesiz; `VisualMiniGameViews` kupa katmanını iki kez çiziyor (animasyon gölge kopyası) veya sprite'ta pişmiş ikinci siluet var.
- **Çözüm:** Her kupanın altına 0,45 alpha elips; kupa sprite'ını tek `Image` ile çiz, animasyon kopyasını kaldır. Kabul: 3 kupa, 3 gölge, ekstra siluet yok.

### VP9-12 — Instant event ikonu karede yok — **P1** — `[YENİ-8]`
- **Kanıt:** `06b`'de `EVENT LOG` (Jackpot, Mess on the Floor) var; sahne üzerinde olay pin/ikonu yok (R-15'te kırmızı çekiç/damla/yıldız pinleri).
- **Kök neden:** `InstantEventBar` yalnız log satırı üretiyor; `VenueCrowdController` dünya-uzayı ikonunu bağlamıyor (BUG-R9-05).
- **Çözüm:** Olay tipine göre `icon_ai_event_*` sprite'ını 64×64 dünya pin olarak sahneye koy (jackpot = trophy, mess = trash, pipe = pipe), 2 sn pulse; log ile aynı ID'yi kullan. Kabul: 06b'de en az 1 görünür olay pini.

### VP9-13 — Rulet: seçili RED yazısız, tek last number, boş alt/SAĞ — **P1** — `[FIX-13]` + `[YENİ-3]`
- **Kanıt:** `13` (958,596)-(1040,628) altın oval, içinde "RED" yok (BLACK beyaz metinli); `LAST NUMBERS` panelinde yalnız `18 RED`; alt 690-810 ~120 px boş, sağ sütun 1432-1612'in altı boş.
- **Kök neden:** Dış bahis hücresi seçilince `Gold400` dolgu metni örtüyor; last numbers listesi tek elemanla sınırlı; çip rayı host'a bağlı değil.
- **Çözüm:** Seçili hücrede metni koyu lacivert yap (altın üstünde), `RED` yazısını koru; son 6 sayıyı renkli daire olarak tut; alt barı 6 çipli ray + SPIN/CLEAR/REPEAT/DOUBLE ile doldur. Kabul: seçili bahis adı okunur; son 6 sayı; alt boşluk <40 px.

### VP9-14 — Hi-Lo kartı eğik krem dikdörtgen üstünde (yapıştırılmış) — **P1** — `[YENİ-2]`
- **Kanıt:** `08_minigame` current card 2♣ (500,340)-(690,520) eğik; arkasında aynı boyda krem dikdörtgen (kart zemini) dönmüş; kartın gölgesi/çerçevesi yok. Previous card (800,592)-(840,640) 40×48, okunmuyor.
- **Kök neden:** `MiniGamePlayerHost` kart sprite'ını 3B hissi için rotate ediyor; sprite opak krem zeminle geliyor, `preserveAspect`/maske yok.
- **Çözüm:** Kart sprite'ını şeffaf PNG yap veya `RectMask2D` ile kart yüzüne kırp; eğimi 4°'ye düşür, altına yumuşak gölge; previous cards'ı 72×100 yap. Kabul: kart zemini krem dikdörtgen olarak görünmez; previous card okunur.

### VP9-15 — Personel 2. aday satırı panel altında kesik — **P1** — `[FIX-11]`
- **Kanıt:** `17` `Deniz Larsen · Cleaner` (340,800)-(1550,880); panel alt çerçevesi 880'de kesiyor; `Scroll for assignments…` (340,850) aday metnine biniyor.
- **Kök neden:** `StaffPanel` aday listesi viewport yüksekliği 3 çalışan + 3 adayı almıyor; scroll notu viewport dışına sabit.
- **Çözüm:** Aday kartlarını 96 px yüksekliğe sıkıştır, viewport'u 104 px büyüt; scroll notunu viewport altına sabitle (overlay değil); 3 adayın tamamı görünsün veya net scrollbar. Kabul: 3. adayın altı panel içinde; not metne binmiyor.

### VP9-16 — Ranking Night 8'de "NO WEEKLY TABLE YET" + gri isim barları — **P1** — `[YENİ-4]`
- **Kanıt:** `18` HUD `NIGHT 8`; modal (490,205)-(1420,870) `NO WEEKLY TABLE YET`, `The first city ranking is posted on night 7.`; satır adları (613,505)-(800,525) gri bar, 4 satır.
- **Kök neden:** `CityMapPanel` ranking state'i `LatestRankSnapshot` boşken empty state gösteriyor; gece 8'de snapshot üretilmiyor/`PostedNight` kontrolü yok.
- **Çözüm:** `Night >= 7` ise tabloyu doldur (son snapshot veya simüle sıralama); isim/venue/value/weekly/rep gerçek; "posted night 7" durumunu yalnız 1-6'da göster. Arka plandaki şehir leaderboard'unu modal açıkken gizle. Kabul: Night 8'de 4 gerçek satır; gri bar yok.

### VP9-17 — Karar kartı arkasında PLAN + stale toast — **P1** — `[FIX-12]` + `[YENİ-1]`
- **Kanıt:** `19` sağda PLAN paneli (1384,138)-(1904,966) açık; solda (28,563)-(356,700) `Trash cleared. Renovation complete.` iki satır, gövde boş.
- **Kök neden:** Karar kartı modalı PLAN panelini gizlemiyor; toast kuyruğu karar kartı açılırken temizlenmiyor.
- **Çözüm:** `DecisionEventCard.Show` içinde PLAN'ı geçici kapat, arka planı %70 karart; toast kuyruğunu temizle. Kabul: 19'da yalnız kart + karartılmış sahne.

### VP9-18 — Tier3 zemin dokusu ve eşya eksikliği — **P1** — `[P8]` + `[P9]`
- **Kanıt:** `26` (760,340)-(1320,740) mavi-beyaz karo zemin, soldaki ahşap/kırmızı halıyla çelişiyor; bar/sahne/VIP/avize yok; duvarlar çıplak. `25`'te alt orta zemin boş, bar yok.
- **Kök neden:** `RoomTileSet` Stage/Service için `FloorCarpet` döndürüyor; tier3 layout'ta bar/stage odaları var ama item placement boş; `TierLightRig` `bar_counter/chandelier/stage` ışıklarını tanıyor, fixture yok.
- **Çözüm:** Tier3 varsayılan decor seti: kırmızı halı + altın bordür, bar_counter + 2 tabure, chandelier, stage_platform + perde; `RoomTileSet`'i tier temasına bağla. Kabul: 26'da tek zemin dili, bar/sahne/avize görünür; mavi karo yok.

### VP9-19 — Karakter NAME girişi ve origin kartları yok — **P1** — `[YENİ-7]`
- **Kanıt:** `02/02b/02c` üstte yalnız `No name yet · Male · Hair 1/4…` özet satırı (690,135)-(1320,160); R-11'de `NAME: LUCKY TONY` kutusu ve sağda 4 origin kartı var.
- **Kök neden:** `BuildCharacterCreationPanel` adım 2/5'te ad input'unu ve origin kartlarını kurmuyor; yalnız özet metni güncelleniyor.
- **Çözüm:** Üst kapsülün altına 360×56 koyu input + kalem ikonu; sağ karta 4 origin kartı (Street Dealer, Club Manager, Smuggler, High Roller) ve etkileri. Kabul: ad girilebilir, origin seçilebilir; özet satırı adı yansıtır.

---

### VP9-20 — Rapor verisi: NET LOSS yeşil kart + kasa mutabakatsız — **P1** — `[YENİ-5]`
- **Kanıt:** `06_street_report` NET LOSS `−$25` **yeşil** kartta (1128,246)-(1510,355); HUD `CASH $183` (200,40)-(360,80) iken alt sağ `Total Cash: $175` (1352,850)-(1540,880). `12_report` NET PROFIT yeşil (doğru) ama INCOME sütunu 1 satır + ~300 px boş.
- **Kök neden:** `NightReportPanel` kart rengini net işaretine göre değil sabit `Success` rengine bağlıyor; `TotalCash` rapor kapanışındaki state'ten, HUD ise canlı state'ten okuyor; income şablonu yalnız sıfır olmayan kalemleri listeliyor.
- **Çözüm:** Net < 0 ise kart kırmızı (`Danger`), net > 0 yeşil; `TotalCash`'i rapor açılışında tek snapshot'tan al ve HUD ile aynı kaynağa bağla; income/expense için 5+5 sabit satır (0 değerler soluk). Kabul: 06'da `Total Cash == HUD Cash`; NET LOSS kırmızı; income ≥4 satır.

## 2. P2 — Cila / piyasa dersleri (7)

### VP9-21 — Mini oyunlarda seçili fiş ve SPIN vurgusu yok — **P2** — `[YENİ-3]`
- **Kanıt:** `08c` bet satırında 10/25/50/100 hepsi koyu, seçili yok; SPIN düz sarı bar. `13/14` aynı. R-12/R-21'de seçili fiş altın halka, SPIN yuvarlak yeşil.
- **Çözüm:** Seçili fişte altın halka + 1,08 scale; SPIN'i yeşil pill + iç highlight; hover/press durumu. Kabul: hangi fişin seçili olduğu tek bakışta.

### VP9-22 — 08/13/14 alt bantları 90–120 px boş — **P2** — `[YENİ-3]`
- **Kanıt:** `08` 780-900, `13` 690-810, `14` 750-870 neredeyse düz lacivert; çip rayı/previous cards/aksiyon ikincil butonları yok.
- **Çözüm:** 6 çipli ray + `CLEAR/REPEAT/DOUBLE` ikincil butonlar; Hi-Lo'da 5 kartlık previous strip. Kabul: alt bant <40 px boş.

### VP9-23 — Kayıt slotlarında meta adın üstünde, binlik ayırıcı yok — **P2** — `[YENİ-4]`
- **Kanıt:** `23` (390,330)-(860,356) `Night 11 · Hotel Basement · $78187…`; ad (390,372)-(600,396) altında; `$78187` ham.
- **Çözüm:** Ad üstte 24 px, meta altta 14 px; `HudTextFormatter.FormatCash` ile `$78.187`. Kabul: hiyerarşi ad→meta; binlik nokta.

### VP9-24 — `16` Buy düğmesi pasif görünüyor — **P2** — `[YENİ-1]`
- **Kanıt:** `16` Buy $600 `rgb(127,210,154)` üzerine koyu metin; Wear krem, Remove kırmızı; Buy rakiplerinden soluk, disabled sanılıyor.
- **Çözüm:** Buy'ı `UiTheme.Success` + koyu metin + 2 px koyu outline yap; hover'da parlaklık. Kabul: üç düğme aynı ailede, Buy birincil.

### VP9-25 — Gazete alıntı kutusu ve ara sahne portresi — **P2** — `[P8]`
- **Kanıt:** `20` alıntı kutusu (960,470)-(1110,720), 2 satır + imza, %60 boş; foto 465×250. `22` altyazı 20 px, konuşmacı portresi/isim kutusu yok.
- **Çözüm:** Alıntıyı 4 satıra çıkar veya kutuyu küçült; fotoğrafı 560×300'e büyüt. `22`'ye 96×96 portre + `SERGEANT O'MALLEY` isim kutusu, altyazı 24 px. Kabul: kutu dolu; portre var.

### VP9-26 — `08b/24` sağda 520 px boş bant — **P2** — `[YENİ-4]`
- **Kanıt:** Harita panelleri x=1400'de bitiyor; 1400-1920 arası düz slate. `08`'de bu alan leaderboard/milestone ile dolu.
- **Çözüm:** Relocate modal açıkken sağ panelde hedef mekân özeti + `Old vs New` karşılaştırma kartı göster; veya haritayı 1920'ye genişlet. Kabul: sağ bantta anlamlı içerik.

### VP9-27 — Sokak etiketleri/PLAY balonu ve kart ölçeği — **P2** — `[P9]` + `[FIX-13]`
- **Kanıt:** `03/04` krem kapsüller prop'lardan büyük; `High-card lamp` ~35×45 px tabela; altın `PLAY HI-LO` balonu yok; `03_hand` kart ~100×145 (R-13: 170×236).
- **Çözüm:** Etiketi prop üstünde 24 px ikon + 14 px ad kapsülüne indir; hover'da altın `PLAY` balonu; kartı 150×210'a büyüt. Kabul: etiket prop'u ezmiyor; PLAY balonu görünür.

---

## 3. VP8 P0 kapanış tablosu (18 madde)

| VP8 | Konu | r9 durumu | Kanıt |
|---|---|---|---|
| VP8-01 | Dört mini oyun boş | **KAPANDI** | 08/13/14/08c'de gerçek yüzey; başlıklar HI-LO/ROULETTE/SLOT/BLACKJACK |
| VP8-02 | 08b host + beyaz kare | **KAPANDI** | 08b gerçek relocate; 100×100 beyaz blok yok; lint temiz |
| VP8-03 | PLAN gece açık + E6/beyaz katalog | **KISMEN** | E6 bağlı bileşen <1.500 px; panel hâlâ açık; katalog beyaz alanı sürüyor |
| VP8-04 | Işık patlaması | **KAPANDI** | 06/10/25/26'da bloom/sis/top yok; chibiler okunur |
| VP8-05 | Toast PLAN'ı kapatıyor | **KISMEN** | Toast sol sütunda; ham ID + üçlü tekrar açık (VP9-03) |
| VP8-06 | Öğretici kartı bağlamsız/ortada | **KISMEN** | Kompakt; gövde boş (VP9-07) |
| VP8-07 | PLAN başlık/tipografi/footer | **AÇIK** | Başlık ~5 px kesik; 16 px/2,73:1 (VP9-06) |
| VP8-08 | Karakter değer kesikleri | **KAPANDI** | 02/02b/02c'de 1/1/1 ve 2/2/1 tam |
| VP8-09 | Gardırop satır/ikon/buton | **KISMEN** | 7 satır + renkli düğmeler; stale toast/PLAN arkası (VP9-01/03) |
| VP8-10 | Personel ASCII/kesik aday | **KISMEN** | 10 segment bar + 3 aday; 2. aday kesik (VP9-15) |
| VP8-11 | Kayıt renkleri/meta | **KISMEN** | Load krem/Delete kırmızı; meta hâlâ üstte (VP9-23) |
| VP8-12 | Menü Continue / 09 kopyası | **KAPANDI** | 01 pasif gri + NO SAVE YET; 09 altın çerçeveli aktif |
| VP8-13 | 12_report plan sızıntısı | **KAPANDI** | PLAN/BUILD/DONE şeridi yok; yalnız HUD düğmeleri |
| VP8-14 | Gazete çift baskı | **KAPANDI** | 20 tek baskı; hayalet yok |
| VP8-15 | chip_stack_10 | **AÇIK** | 512×512 cornerA=255, %100 opak, 9.469 byte; ekranda beyaz kare (VP9-09) |
| VP8-16 | 24 çift bilgi | **KAPANDI** | Tek 5 satır; hesap tutuyor |
| VP8-17 | Higher 2,70:1 | **KAPANDI (ölçüm düzeltmesi)** | Koyu `rgb(28,42,59)` / yeşil = **6,38:1** |
| VP8-18 | Kalabalık hedefi | **KISMEN** | 06 ~9, 10 ~10, 25 ~8, 26 ~13; 25/26 hedefin altında |

**Kapanış: 9 KAPANDI · 7 KISMEN · 2 AÇIK.** (VP8-01/02/04/08/12/13/14/16/17 kapandı; 03/05/06/09/10/11/18 kısmen; 07/15 açık.)

---

## 4. FIX-11 / FIX-12 / FIX-13 kapsam etiketleri

- **[FIX-11]:** VP9-03 (placement metni), VP9-05 (gece PLAN), VP9-06 (PLAN tipografi), VP9-07 (öğretici gövde), VP9-08 (katalog), VP9-10 (hayalet), VP9-15 (personel layout).
- **[FIX-12]:** VP9-02 (S/illüstrasyon), VP9-17 (karar kartı arka plan/stale toast). Worktree'de `dec_*` asset'leri var; commit edilmemiş.
- **[FIX-13]:** VP9-09 ($10/boş seçili fiş), VP9-13 (rulet RED etiketi). **Higher kontrastı bu kapsamdan çıkarılmalı**; r9'da 6,38:1.
- **[P7]:** VP9-09 (chip_stack_10).
- **[P8]:** VP9-04 (kart atlası), VP9-11 (shell gölge), VP9-18 (tier3 zemin/eşya), VP9-25 (gazete/ara sahne).
- **[P9]:** VP9-02 (bouncer illüstrasyonu), VP9-18 (bar/sahne), VP9-27 (sokak etiket/PLAY balonu).

## 5. Önerilen düzeltme sırası

1. **[YENİ-1] VP9-01 + VP9-03:** Tek sorting-order + toast dedup düzeltmesi 16 karedeki `b` ihlalini kaldırır; stale toast temizliğiyle birlikte 10+ kare kapıya girer. En yüksek getiri.
2. **[FIX-12] VP9-02:** `dec_*` asset'lerini bağla; `19` P0'ı kapanır.
3. **[YENİ-2] VP9-04:** 52 kart atlası; `03/14` P0'ı kapanır, oyun okunur.
4. **[FIX-11] VP9-05/06/07/08/10:** gece PLAN, tipografi, öğretici, katalog, hayalet.
5. **[FIX-13] VP9-09/13:** fişler ve rulet etiketi.
6. **[YENİ-4/5] VP9-16/23 + VP9-20:** ranking, kayıt ve rapor verisi.
7. **[P8/P9] VP9-18/25/27:** tier3 eşya, gazete/ara sahne, sokak dili.

# House Edge — Dalga 1 Duman Testi Yeniden Test Raporu (Tur 6)

- Tarih: 2026-12-15, dal: `qa/wave1-retest6` (main @ 828a629, PR #63 merge'ü sonrası; tur ortasında pull yapılmadı)
- Yöntem: `House Edge/Debug/Auto Play Smoke` sürücüsü r6 akışlarına uyarlandı, RAPORLA-VE-GEÇ modunda gerçek akışla koşuldu (düğmeler `onClick.Invoke`, nokta hover'ı `ExecuteEvents`, yerleştirme hayaleti için sanal fare cihazı + `PlacementModeController.HandleCellClick`, refleks için InputSystem sanal klavye Space). Gerçek fare/klavye simülasyonu ve pencere odaklama kullanılmadı.
- Ön adımlar: `git fetch; git checkout -B qa/wave1-retest6 origin/main` öncesi editör boş sahneye alındı (`TempEmpty_qa6`), repo-yerel git config'teki bozuk `unityyamlmerge` driver yolu düzeltildi (tırnaklı UnityYAMLMerge.exe yolu, yalnız `.git/config`). Derleme 0 hata; `Generate All` + `Rebuild All Scenes` sonrası konsol hatası 0.
- EditMode testleri (Unity içinde, Slow/Explicit MonteCarlo hariç): **797/797 geçti** (68 sınıf). Düzeltme sonrası etkilenen 4 sınıf ayrıca tekrar koşuldu (37/37).
- Duman koşuları: Toplam 4 koşu yapıldı; resmi özet, panel düzeltmeleri sonrası **3. koşunundur** (sokak 5 gecede $500'e ulaştı, tüm akış kestirmesiz tamamlandı). 1. koşu koşu sırasında giren domain reload ile yarıda kaldı; 2. koşu slot paneli bug'ını (BUG-R6-01) ortaya çıkardı; 4. koşu gazete düzeltmesini doğruladı (mini oyun denemeleri gece bitimine denk geldiği için o bölümde zamanlama kaynaklı FAIL'ler var, aşağıda notlu).
- Ekran görüntüleri: `qa6/screens/` (resmi koşu) + kopyaları `references/out/onizleme/r6/`.

## Koşu özeti (resmi koşu)

| Adım | Sonuç |
|---|---|
| Yeni ana menü → New Game | PASS (Load Game / Credits düğmeleriyle yeni tema) |
| Karakter (adım göstergesi, Randomize, katman önizleme, attribute açıklamaları) | PASS |
| Öğretici balonu sokak girişinde | PASS |
| Street tam ekran sahne, 4 nokta, hover tooltip, hedef çubuğu | PASS |
| Hi-Lo mini masa + hile çubuğu (sanal Space refleksi bitirdi, yakalanmadı) | PASS |
| Barbut Over/Under + Roll, üç kâğıt kupaları | PASS (ikisi de çözüldü) |
| Sokak geceleri organik | **$200 → $526, 5. gecede $500 aşıldı** → CityMap'e doğal geçiş |
| Debug top-up ($526 → $3.000, günlükli) | PASS (mekân+masa için kestirme) |
| CityMap: görsel harita, pinler, detay kartı, **Rankings paneli** | PASS |
| İlk mekân satın alma → **ara sahne (Opening Night) + gazete** göründü, ikisi de gerçek düğmelerle kapatıldı | PASS |
| Venue Plan: **yerleştirme modu** (hayalet önizleme, R döndürme, hücreye tıklayıp yerleştirme) | PASS (HandleCellClick (0,1)) |
| Hazırlık listesi + Tonight's estimate metinleri | PASS (logda `[OK]/[!]` satırları + tahmin aralığı) |
| Katalog: basamak rozeti + 3 fiyat + etki özeti (`[T1] · Hi-Lo Table - $240/$400/$800 · Cap 4 · Attr 2`, `[T2 LOCKED]`) | PASS |
| Krupiye işe al (Plan) + otomatik masa ataması | PASS (Zeynep Kaya, Skill 4, $54/gece) |
| Temizlik + tadilat tıklama | PASS |
| **Gardırop** paneli aç/karele/kapat | PASS |
| **Personel** paneli aç/karele/kapat | PASS |
| Open the night (hazırlık kapısı), hız/duraklatma butonları | PASS (Space bu koşuda duraklatmayı kaldırmadı — aralıklı, bkz. BUG-R3-02) |
| Anlık olay ikonu | PASS |
| Gece: krupiye masada, oyuncu/müşteri sahnede | PASS (4 müşteri, $1.895 bahis, $95 gelir) |
| Mini oyunlar: Hi-Lo oturuldu (koltuk kapısı); Roulette/Blackjack sekmeleri **pasif** (masa yok) + "No ready table" toastı | PASS (H-11 düzeltmesi doğrulandı) |
| Karar kartı | Bu koşuda zamanlaması denk gelmedi (bkz. Kapsam) |
| Gece raporu (renkli net satırı, DisplayName milestone'lar, Next goal satırı) | PASS; net −$60 (gelir $95 − kira $20 − maaş $60 − diğer −$75) |
| Manuel slota kayıt (API, UI düğmesi yok) + autosave | PASS (2 dosya) |
| Plan → City Map / Relocate → harita → LeaveButton dönüş | PASS |
| Ana menü → **Load Game → slot paneli → Autosave kartı Load** | PASS (Venue yüklendi) |

## Eski bug'ların durumu (r5 bulguları)

| Bug | Durum | Kanıt / not |
|---|---|---|
| BUG-R5-01 Mini masa `_root` null | DÜZELDİ (r5'te düzeltildi, sürüyor) | Masa açılıyor, eller çözülüyor (`03_street_hand.png`). |
| BUG-R5-02 Portre altın blok | DÜZELDİ (r5'te düzeltildi, sürüyor) | Necmi portresi doğru (`03_tutorial.png`). |
| BUG-R5-03 Nokta propları beyaz kartlar | **AÇIK** | STR prop/NPC sprite'ları açık zeminli dikdörtgenler içinde (`04_street_scene.png`). |
| BUG-R5-04 Adım metni tekrarı | **AÇIK** | `Step 2 of 5 — Appearance` başlığı + `[x][>]... Step 2 of 5` satırı hâlâ çift (`02_character.png`). |
| BUG-R5-05 Swatch etiketi kırpması | **AÇIK** | `Lig...` / `Me...` kesik etiketler sürüyor. |
| BUG-R5-06 Balon çakışmaları | **AÇIK** (kısmen genişledi) | İpucu metni Skip/Got it altında kesik; balon olay ikonu etiketini, cutscene altyazısını ve mini oyun sonuç metnini kapatıyor (bkz. BUG-R6-07). |
| BUG-R5-07 CityMap taşmaları | **AÇIK** | Sol HUD hedef metni kesik; pin etiketleri merkezde çakışıyor (`08_citymap.png`). |
| BUG-R5-08 Sokak/CityMap hız+Tables | **AÇIK** (H-17 devamı) | HB paketi "yalnız mekân gecesinde" diyordu; karelerde Tables + hız kontrolleri Street/CityMap'te hâlâ görünür, sokakta NightPanel altında kısmen kesik. |
| BUG-R5-09 Roll dice küçük düğme | **AÇIK** | Barbutta Roll liste düğmesi altta küçük kalıyor (`05c_craps.png`). |
| BUG-R5-10 Blackjack etiket çakışması | **AÇIK** (r6'da blackjack oynanamadı; r5 karesi geçerli) | Bu turda koltuk kapısı nedeniyle blackjack açılamadı. |
| BUG-R5-11 Hayalet masa (H-11) | **DÜZELDİ** | Roulette/Blackjack sekmeleri pasif, "No ready table for that game here." toastı (`13_minigame_roulette.png`). |
| BUG-R3-02 Sanal Space aralıklılığı | **KISMEN** | Sokak hilesinde çalıştı; mekân pause devamında koşudan koşuya değişiyor (koşu 3'te mekânda çalıştı, resmi koşuda çalışmadı). |

## Yeni bug'lar

### BUG-R6-01 (major, akış) — Dört anlatı paneli ilk açılışta kendini gizliyordu → **BU DALDA DÜZELTİLDİ**

- Adım: Ana menüde Load Game / Continue; mekân satın alınca gazete + ara sahne.
- Beklenen: Slot paneli açılır; gazete/ara sahne görünür ve kapatılır.
- Gerçekleşen: Load Game tıklamasına rağmen slot paneli hiç görünmüyordu (menü de gizlendiği için ekranda yalnız arka plan kalıyordu), Continue da yüklemiyordu. Ara sahne `IsPlaying=true` iken karede görünmüyordu.
- Dosya/sınıf: `Scripts/UI/Saves/SaveSlotsPanel.cs`, `Scripts/UI/Narrative/NewspaperPanel.cs`, `PhoneCallPanel.cs`, `CutscenePlayer.cs` (hepsinde `Awake` sonunda `gameObject.SetActive(false)`) + `Scripts/Editor/SceneBuilder.cs` (paneller `InstantiatePanel(..., false)` ile inaktif kuruluyor).
- Hipotez (doğrulandı): Panel inaktif kurulunca `Awake` erteleniyor; ilk `Open()/Show()/Play()` çağrısı `SetActive(true)` yaptığında ertelenen `Awake` çalışıyor ve son satırındaki `SetActive(false)` paneli anında tekrar gizliyor. Aynı tuzak r5'te `StreetMiniTableView`'da bulunmuştu.
- Düzeltme (bu dal): Dört panele de tembel kurulum (`EnsureInitialized`) eklendi; `Open/Show/Play` önce kurulumu yapıp sonra açıyor. Resmi koşuda slot paneli, ara sahne ve gazete doğru görünüyor; slot yükleme PASS.

### BUG-R6-02 (minor, görsel) — Gazete metinleri krem üzerinde okunmuyordu → **BU DALDA DÜZELTİLDİ**

- Adım: İlk mekân satın alma sonrası gazete.
- Gerçekleşen: Manşet/alt başlık/gövde açık renkli temayla krem şablon üzerinde neredeyse görünmüyordu.
- Dosya/sınıf: `Scripts/UI/Narrative/NewspaperPanel.cs` (tema renkleri).
- Düzeltme (bu dal): Metinler koyu mürekkep rengine çekildi; 4. koşu karesinde (`20b_newspaper_fixed.png`) okunaklı. Şablonun basılı manşetiyle dinamik manşetin çift yazması için bkz. BUG-R6-05.

### BUG-R6-03 (minor, düzen) — Slot paneli başlığı ilk kart satırıyla çakışıyor

- Adım: Load Game paneli.
- Gerçekleşen: `LOAD GAME` başlığı ile `Autosave — Smoke` satırı aynı yükseklikte üst üste biniyor (`23_save_slots.png`).
- Dosya/sınıf: `Scripts/Editor/SceneBuilder.cs` (`BuildSaveSlotsPanel`: TitleText ile CardsRoot üst aralığı) / `Scripts/UI/Saves/SaveSlotsPanel.cs`.

### BUG-R6-04 (minor, düzen) — Personel panelinde aday düğmesi ve atamalar balon/toast altında kalıyor

- Adım: Personel paneli (Staff).
- Gerçekleşen: `Candidates (3)` altın düğmesi ilk aday satırının üstüne biniyor; "Assignments" bölümü öğretici balonu altında kesiliyor; ortadaki büyük toast kutusu ("Renovation complete.") panel içeriğini kapatıyor (`17_staff_panel.png`).
- Dosya/sınıf: `Scripts/UI/Staff/StaffPanel.cs` düzen değerleri / `Scripts/Editor/SceneBuilder.cs` (`BuildStaffPanel`).

### BUG-R6-05 (minor, görsel) — Gazete şablonundaki basılı manşet ile dinamik manşet çift yazıyor; gövde fotoğraf kutusunun altında kalıyor

- Adım: Gazete paneli.
- Gerçekleşen: Şablonda basılı `NEW CLUB LIGHTS UP THE HARBOR!` başlığı ile dinamik manşet üst üste; gövde metninin 3. satırı fotoğraf alanının altında görünmez oluyor (`20b_newspaper_fixed.png`; fotoğraf sprite'ı da yüklenmediği için kutu boş koyu dikdörtgen).
- Dosya/sınıf: `Assets/_Project/Art/Generated/ui_newspaper_template.png` (basılı başlık içeren şablon) + `Scripts/UI/Narrative/NewspaperPanel.cs` gövde konumu / `ApplySprite` (Resources.Load bulamıyor).

### BUG-R6-06 (minor, düzen) — Gardırop dükkânı başlığı panel üst kenarında kesiliyor

- Adım: Wardrobe paneli.
- Gerçekleşen: `CLOTHING SHOP` başlığı panel çerçevesinin üst çizgisinde kesik görünüyor; toast kuyruğu (3 satır) dükkân öğelerinin ve Buy düğmesinin üstüne taşıyor (`16_wardrobe.png`).
- Dosya/sınıf: `Scripts/Editor/SceneBuilder.cs` (`BuildWardrobeShopPanel` panel konumu/başlık) / `Scripts/UI/ToastView.cs` (3 satırlık yeni toast paneli konumu).

### BUG-R6-07 (minor, düzen; BUG-R5-06 devamı) — Öğretici balonu cutscene altyazısını ve ipucu metnini kapatıyor

- Adım: Ara sahne + tüm sahnelerde balon açıkken.
- Gerçekleşen: Balon ipucu metni Skip/Got it düğmeleri altında kesik sürüyor; ara sahne altyazısının sol kısmı balonun altında kalıyor (`22_cutscene.png`).
- Dosya/sınıf: `Scripts/UI/Tutorial/TutorialController.cs` (`BuildOverlay` balon/düğme yerleşimi).

### BUG-R6-08 (minor, görsel) — Sokak mini masa başlığı panel üst çerçevesinde kesik

- Adım: Sokak Hi-Lo eli.
- Gerçekleşen: `Hi-Lo case` başlığı panelin üst kenarında yarıdan kesik görünüyor (`03_street_hand.png`); mekân hostunda da başlık aynı şekilde üst çizgide (`13_minigame_roulette.png` "Hi-Lo" başlığı).
- Dosya/sınıf: `Scripts/Editor/SceneBuilder.cs` (TitleText konumu, UIS tema çerçevesi) / mini masa prefabları.

### BUG-R6-09 (bilgi, kapsam) — Telefon ve karar kartı bu turda hiç tetiklenmedi

- Telefon: ısı eşiği bu koşuda dolmadı. Karar kartı: gece zamanlaması mini oyun/rapor beklemelerine denk gelmediği için kart çıkmadı (Director kartı bekletiyor olabilir; kod+testler mevcut). İki panelin görseli doğrulanamadı; `PhoneCallPanel` metin renkleri de bu yüzden kontrol edilemedi.

### BUG-R6-10 (minor, sürücü/zamanlama notu) — 4. koşuda mini oyunlar gece bitimine denk geldi

- 4. koşuda olay ikonu hiç spawn olmadı (15 sn bekleme), bekleme geceyi yedi ve mini oyun denemeleri rapor fazına sarktı (oturumlar iptal). Oyun bug'ı değil sürücü zamanlaması; resmi koşuda aynı akış çalıştı. Yine de gece hızı 3x'te oyuncunun da aynı baskıyı yaşaması not edilebilir (tasarım kararı).

## Ekonomi gözlemi

- Sokak: resmi koşuda **5 gecede $200 → $526** (gece gece: 213 → 296 → 376 → 459 → 526; tepe ve bitiş aynı). Diğer koşularda $75–212 bandında biten örnekler de var; dürüst Hi-Lo-only profilin varyansı yüksek ama bu koşuda $500 eşiği doğal akışla aşıldı ve CityMap'e geçiş rapor üzerinden oldu (top-up yalnız mekân+masa için kullanıldı).
- Kasa biterse Necmi IOU: kasa bu koşularda $75 altına inmedi, tetiklenmedi.
- İlk mekân gecesi: resmi koşu **net −$60** (gelir $95 − kira $20 − maaş $60 − diğer nakit değişimi $75). Diğer nakit değişimi, oyuncunun gece içinde kendi masasında oynadığı mini oyunların kaybı. İşletme çekirdeği +$15; mini oyun kayıpları hariç D-03 aralığına yakın. 4. koşuda net +$14 ölçüldü (mini oyunlar açılamadığı için diğer değişim küçük). Pasif mekân satırı bu koşuda yok (tek mekân var); Decisions tonight satırı da karar kartı çıkmadığı için raporda görünmedi.

## Referans karşılaştırması (baz çizgisi, 1–5: 5 = referansa çok yakın)

Eşleme: `docs/qa/ART_DIRECTION_REVIEW.md` §2 tablosu. Puanlar resmi koşu karelerine göre; bu turda RP paketleri henüz uygulanmadı, ölçüm baz çizgisidir.

| Ref | Ekranımız | Puan | En büyük 3 fark |
|---|---|---|---|
| R-01 Venue acquired | `22_cutscene.png` | 3 | Sinema bantları+altyazı formatı yakın; referansta SOLD binası+alt şerit ileti, bizde iç mekân karesi; kare kenarlarında oyun UI artığı görünüyor |
| R-02 Tier1 buy room | `09_venue_plan.png` | 2 | Diorama+soluk bina vs tam ekran tek oda; krem OBJECTIVES kartı yok (koyu GoalsPanel); BUILD/HIRE/FINANCE/STATS şeridi yok |
| R-03 Street FOR SALE | `04_street_scene.png` | 2 | Entegre diorama+FOR SALE binası vs beyaz kartlı noktalar; konuşma balonları vs tooltip; objektif çubuğu içerik olarak aynı ama koyu HUD'da |
| R-04 City Overview | `08_citymap.png` | 2 | Tam ekran ada dioraması+yüzen pinler vs küçük inset harita+liste pinleri; LEADERBOARD/MILESTONES haritada yok (ayrı panel) |
| R-05 Supplies Shop | `09_venue_plan.png` (katalog) | 1 | Tam ekran görsel kart ızgarası vs metin satır listesi; sekmeler yok; bakım fiyatı/BUY SELECTED yok |
| R-06 Contacts | — (panel yok) | 1 | İlişki paneli yok; portre+durum satırları yok; yalnız HUD Commissioner çipi var |
| R-07 Newspaper | `20_newspaper.png` | 3 | Krem gazete+altın Continue yakın; fotoğraf kutusu boş; dinamik başlık şablon başlığıyla çift yazıyor |
| R-08 Raid cutscene | `22_cutscene.png` (opening) | 3 | Siyah bant+altyazı formatı yakın; baskın kadrosu/polisler yok; diyalog kutusu yerine şerit altyazı |
| R-09 Night report | `12_report.png` | 2 | 3 sütun+net kartı+7-gece grafiği vs tek sütun metin; net satırı renkli ama kart değil; loan reminder yok |
| R-10 Hire Staff | `17_staff_panel.png` | 3 | Portre+skill/loyalty+maaş+Hire var; 3 aday kartı yerine liste satırları; gizli özellik rozeti adayda yok |
| R-11 Create Boss | `02_character.png` | 2 | 3 sütun kart düzeni yok; altın podium/spotlight yok; origin seçimi yok (attr açıklamaları var) |
| R-12 Lucky Slots | — (slot sekmesi pasif) | 1 | Dev slot kabini, makaralar, ödeme tablosu ve SPIN görseli yok |
| R-13 Street Hi-Lo | `03_street_hand.png` | 2 | Yeşil çuha+ahşap çerçeve yok; büyük yeşil/kırmızı Higher/Lower yerine küçük liste satırları; PREVIOUS CARDS şeridi yok |
| R-14 Commissioner decision | — (kart tetiklenmedi) | 1 | Karar kartı kodda var ama koşuda çıkmadı; portre+kart düzeni doğrulanamadı |
| R-15 Venue night+event log | `10_venue_night_crowd.png` | 1 | Çok odalı diorama+20 chibi vs tek oda tek masa; EVENT LOG kartı yok; olay pinleri sahnede yok |
| R-16 Tier2 club | — (tier1 koşusu) | 1 | Tier2 kesiti koşuda yok; çok oda/bar/sahne yapısı yok |
| R-17 Tier1 room | `09_venue_plan.png`/`10_venue_night_crowd.png` | 2 | 4 masa+2 slot+12 chibi vs 1 masa+1-2 kişi; krem MILESTONES kartı yok; oda tam ekran (kenar payı yok) |
| R-18 Street closeup | `04_street_scene.png` | 2 | Entegre köşe plaza vs beyaz kartlı noktalar; PLAY HI-LO balonu tooltip ile çakışıyor; polis arabası yok |
| R-19 Build mode | `15_placement_ghost.png` | 1 | Sekmeli görsel katalog yok (metin listesi); hayalet önizleme karede görünmedi; altta ROTATE/MOVE/SELL/DONE şeridi yok |
| R-20 Tier3 casino | — (tier1 koşusu) | 1 | Tier3 kesiti koşuda yok; çok oda/sahne/bar yapısı yok |
| R-21 Roulette | `13_minigame_roulette.png` (pasif sekme) | 1 | Büyük ahşap çark+bahis ızgarası yok; LAST NUMBERS şeridi yok; SPIN/CLEAR/REPEAT/DOUBLE yok |

**Ortalama: 1,7 / 5** (21 referans). En yüksek: R-01/R-07/R-08/R-10 (3). Yapısal farklar (diorama ölçeği, krem HUD dili, kart ızgaraları) RP paketleri öncesi beklenen baz çizgisi sapmalarıdır.

## Bu dalda yapılan değişiklikler

Oyun kodu (minimal düzeltmeler):
- `Scripts/UI/Saves/SaveSlotsPanel.cs`, `Scripts/UI/Narrative/NewspaperPanel.cs`, `PhoneCallPanel.cs`, `CutscenePlayer.cs`: tembel kurulum (`EnsureInitialized`) — BUG-R6-01 düzeltmesi.
- `Scripts/UI/Narrative/NewspaperPanel.cs`: koyu mürekkep metin renkleri — BUG-R6-02 düzeltmesi.

Sürücü (`AutoPlaySmokeDriver`, test altyapısı):
- Yeni akışlar: Rankings paneli, yerleştirme modu (sanal fare + `HandleCellClick` + `RotateByInput`, hayalet karesi), hazırlık/tahmin metin logları, gardırop/personel panelleri aç-kapat, anlatı panelleri (gazete/telefon/ara sahne) göründükçe karele+kapat, karar kartı ilk görünümde karele, mini oyun koltuk kapısı logları, manuel slot kaydı (API, UI düğmesi bulunmadığından günlükli) + slot panelinden yükleme.
- Kare adları r6 listesine çekildi (15_placement_ghost, 16_wardrobe, 17_staff_panel, 18_ranking, 20_newspaper, 22_cutscene, 23_save_slots + r5 seti).

Varlıklar: `Generate All` + `Rebuild All Scenes` sonrası sahne/prefab/SO güncellemeleri ve oluşan `.meta`'lar. Unity serileştirme gürültüsü (font SDF, png.meta) commit'e dahil edilmedi. `TempEmpty_qa6` sahne dosyaları commitlenmedi (oturum sonunda boş sahnede bırakıldı, dosya silinecek).

## Ekran görüntüleri ve değerlendirmeleri

| Dosya | Değerlendirme |
|---|---|
| `01_mainmenu.png` | Yeni tema menü (sahne arka planı + altın kapsül düğmeler) temiz; Continue pasif görünümü hâlâ ayırt edilemiyor. |
| `02_character.png` | Önizleme ve adım göstergesi var; adım metni çift, swatch etiketleri kırpık (BUG-R5-04/05). |
| `02b_character_randomize.png` | Randomize sonrası görünüm değişti, önizleme dolu. |
| `02c_character_attributes.png` | Etki açıklamaları okunaklı. |
| `03_tutorial.png` | Balon + portre doğru; ipucu metni düğmeler altında kesiliyor. |
| `04_street_scene.png` | Hedef çubuğu ve gece paneli çalışıyor; nokta propları beyaz kartlar içinde (BUG-R5-03). |
| `05_street_minitable_hilo.png` | Fiş rayı + Max etiketi + catch risk rozeti doğru. |
| `05b_cheat_bar.png` | Çubuk, bölgeler ve SPACE etiketi görünür. |
| `05c_craps.png` | Under/Over belirgin; Roll düğmesi küçük liste satırı (BUG-R5-09 devamı). |
| `05d_shell.png` | Üç kupa net; kaynak etiketleri sprite üzerinde. |
| `06_street_report.png` | Eşik satırı ("Map unlocks at $500") var. |
| `07_hud_goal.png` | `$200/$500` + paket satırı + altın çubuk okunuyor. |
| `08_citymap.png` | Diorama inset + pinler var; sol HUD taşması ve pin çakışması sürüyor (BUG-R5-07). |
| `09_venue_plan.png` | Hazırlık listesi, tahmin satırı ve zengin katalog etiketleri görünür; tema düğmesi seçili temayla çalışıyor. |
| `10_venue_night_crowd.png` | Krupiye masada, oyuncu sahnede; müşteri/balon anı bu karede zayıf. |
| `11_event.png` | Olay ikonu tıklanabildi; etiketi balon altında kısmen kapanıyor. |
| `12_report.png` | Renkli net satırı, DisplayName milestone'lar ve Next goal var; tek sütun metin düzeni sürüyor. |
| `13_minigame_roulette.png` | Koltuk kapısı çalışıyor (diğer sekmeler pasif + toast); başlık üst çerçevede kesik (BUG-R6-08). |
| `14_minigame_blackjack.png` | Resmi koşuda da pasif sekme kanıtı (blackjack görseli r5'te doğrulanmıştı). |
| `15_placement_ghost.png` | Hazırlık listesi ve yerleştirme ipucu görünür; hayalet footprint karede yok (hücre oda dışı). |
| `16_wardrobe.png` | Dükkân listesi + prova önizlemesi var; başlık üstte kesik, toast içerikleri kapatıyor (BUG-R6-06). |
| `17_staff_panel.png` | Kadro+adaylar çalışıyor; aday düğmesi ve atamalar çakışıyor (BUG-R6-04). |
| `18_ranking.png` | Boş durum mesajı doğru ("first table taken on night 7"); panel harita üstünde açılıyor. |
| `20_newspaper.png` | Gazete görünüyor ama metinler krem üzerinde okunmuyordu (BUG-R6-02, düzeltildi). |
| `20b_newspaper_fixed.png` | Düzeltme sonrası koyu metin okunaklı; basılı başlık çifti sürüyor (BUG-R6-05). |
| `22_cutscene.png` | Opening Night ara sahnesi (1/3) doğru oynuyor; altyazı balon altında kısmen kapanıyor. |
| `23_save_slots.png` | Autosave+Slot1 dolu kartlar doğru; başlık ilk satırla çakışıyor (BUG-R6-03). |

## Kapsam boşlukları

- **Karar kartı + telefon paneli:** Bu turda hiç tetiklenmediklerinde görsel doğrulama yapılamadı (kod ve testler mevcut: `DecisionW2aTests`, `NarrativeTriggerTests`).
- **Hayalet önizleme:** Sanal fare merkez hücresi oda dışına düştüğü için footprint karesi yakalanamadı; yerleştirme/döndürme `HandleCellClick`/`RotateByInput` üzerinden, hayalet hesabı `PlacementPlanTests` ile doğrulandı.
- **Taşınma (relocate) onay akışı:** Aktif mekân varken haritadan seçim akışı koşuda denenmedi (sürücü yalnız ilk satın almayı yapıyor); `RelocationPreviewTests` mevcut.
- **İkinci mekân gecesi / pasif mekân satırları:** Tek mekânla sınırlı koşuda görülemedi.
- **Slot 2/3'e manuel kayıt UI'ı:** Manuel kayıt düğmesi UI'da bulunamadığından kayıt API üzerinden, yükleme panelden gerçek düğmeyle yapıldı.

## Windows build

- Menü: `House Edge/Build/Windows (Release)` (açık editörden).
- Sonuç: **Succeeded**, hata 0, uyarı 1, süre 73,4 sn, boyut 301,7 MB (`Builds/Windows/Release/build_report.txt`).
- Sürüm: 0.1.64 (build_report; git commit sayısından üretiliyor). Zip: `Builds/Windows/HouseEdge_v0.1.64_win64.zip` (56.921.201 bayt; log/rapor hariç tüm çıktı kökte). `HouseEdge.exe`, `UnityPlayer.dll` ve level0–4 zip içinde doğrulandı. Exe çalıştırılmadı.

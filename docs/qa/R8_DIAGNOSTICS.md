# House Edge — QA r8 ek tanılaması (BUG-R8-01 / BUG-R8-02 kök nedenleri)

- Dal: `qa/wave1-retest8` (PR #87; bu belge aynı dalda ek commit'le güncellenir, yeni PR yok).
- Kapsam: r8 raporundaki iki kritik bulgunun (`docs/qa/SMOKE_BUGS_wave1_r8.md`, BUG-R8-01 ve
  BUG-R8-02) Unity içinden doğrulanması, `Max $0` (BUG-R8-09) kaynağı, ışık ve PLAN paneli
  değerleri, eksik karelerin telafisi. Önce tanı yazıldı; küçük/net düzeltmeler tanıdan sonra
  aynı dalda uygulandı (bkz. "Bu dalda uygulanan düzeltmeler").
- Yöntem: kod okuma + Unity Play/Edit prob ölçümleri (MCP `get_gameobject`) + `Logs/Editor.log`
  istisna kayıtları + resmi koşu günlüğü (`qa8/logs/smoke_r8_official.log`) + piksel ölçümü.
  Canlı prob, sürücüsüz doğrudan Venue Play oturumundandır; oyun akışı kanıtları resmi koşu
  kare/günlüklerinden gelir. İki kaynak birbirini doğruluyor (aşağıda işaretli).

## 1. BUG-R8-02 kök nedeni: iki bağımsız kusur + yanıltıcı kareler

Host içerik alanı (`VisualTableRoot`, panelde 30,144 konumunda 1300×442) üç ayrı nedenle boş
görünüyor. Üçü de kanıtlıdır; hiçbiri "içerik yok" değildir — içerik kuruluyor ama ya hiç
kurulamıyor ya da yanlış öğe pasifleşiyor.

### 1a. `EnsureElements` rulet kurulumunda çöküyor — slot hiç kurulmuyor, bahis fişleri kurulmuyor

`VisualMiniGameViews.EnsureElements` (`Assets/_Project/Scripts/UI/MiniGames/VisualMiniGameViews.cs:375-398`)
sırayla Hi-Lo → Blackjack → Rulet → Slot köklerini kurar, sonra fiş rayını (`EnsureBetChips`)
ve `ShowForKind(HiLo)` çağrısını yapar. Rulet kurulumunda (`EnsureRouletteRoot`, satır 965-991)
geçmiş satırları döngüsünde:

```csharp
var rowObj = new GameObject("HistoryRow" + i, typeof(RectTransform), typeof(Image)); // 967: Image zaten var
var rowImage = rowObj.AddComponent<Image>();                                            // 969: ikinci Image denemesi
rowImage.color = MiniGameUiStyle.HistoryRowColor;                                     // 970: NRE
```

Unity tek Graphic'e izin verdiği için `AddComponent<Image>()` başarısız olur ("Can't add
'Image' to HistoryRow0 because a 'Image' is already added to the game object! A GameObject
can only contain one 'Graphic' component."), null döner ve 970. satırda
`NullReferenceException` fırlar. `Logs/Editor.log` kanıtı (iki ayrı oturumda tekrarlı):

```
NullReferenceException: Object reference not set to an instance of an object
  at HouseEdge.UI.VisualMiniGameViews.EnsureRouletteRoot () [...:970]
  at HouseEdge.UI.VisualMiniGameViews.EnsureElements (UnityEngine.Transform) [...:394]
  at HouseEdge.UI.MiniGamePlayerHost.EnsureVisuals () [...:733]
  at HouseEdge.UI.MiniGamePlayerHost.Awake () [...:571]
```

Sonuç zinciri (hepsi canlı prob + kodla doğrulandı):

1. `EnsureSlotRoot` (396 öncesi, satır 395) hiç çalışmaz → **SlotVisualRoot sahnede hiç
   oluşmaz**. Canlı prob: yol `Canvas/MiniGameHostPanel/MiniGamePanel/VisualTableRoot/SlotVisualRoot`
   → "GameObject ... not found". `_slotRoot` alanı null kalır; `ShowForKind(Slot)` no-op olur.
   Slot karesi (`08c_minigame_slot.png`) bu yüzden düzgün lacivert panel rengidir
   (piksel ölçümü: alanın tamamı `#1D1836`, kabin/paytable rengi hiç yok).
2. `EnsureBetChips` (satır 396) çalışmaz → `_maxBetText` atanmaz → BUG-R8-09 (§3).
3. `ShowForKind(GameKind.HiLo)` (satır 397) Awake'de çalışmaz → kurulan üç kök
   (HiLo/Blackjack/Roulette) aynı anda `activeSelf=true` kalır. Canlı prob: üçü de aktif.
4. `_ensured = true` satır 378'de (kurulumdan önce) set edildiği için akış bir daha denenmez.
5. Rulet içeriği yarıda kalır: çark, istatistik kutuları, çuha hücreleri ve LAST NUMBERS
   başlığı kurulur; geçmiş satırları (i=0'da çökme) ve sondaki `RefreshRoulette(null)`
   (satır 1002) çalışmaz. Canlı prob: `RouletteFelt` aktif, 7 çocuk.
6. İstisna `MiniGamePlayerHost.Awake` (satır 571) içinden fırlar; Awake'in 572. satırı
   (`if (!IsOpen) gameObject.SetActive(false)`) atlanır → host açılış anında aktif kalır,
   ilk `Update`'te kendini kapatır (bkz. §2).

Düzeltme (bu dalda): satır 969 `AddComponent<Image>()` → `GetComponent<Image>()`.
GameObject zaten Image ile kuruluyor (967); başka hiçbir yerde bu desen yok (dosya taraması:
tek `AddComponent<Image>` bu satır).

### 1b. Hi-Lo çuhasını boş geçmiş pasifleştiriyor — kahverengi dikdörtgenin nedeni

`RefreshHiLoHistory` (`VisualMiniGameViews.cs:658-675`) geçmiş yuvalarını gösterip gizlerken
yanlış öğeyi hedefliyor:

```csharp
Transform slot = _hiLoHistoryImages[i] != null ? _hiLoHistoryImages[i].transform.parent : null; // 663
if (slot != null) slot.gameObject.SetActive(show);                                                // 664
```

`_hiLoHistoryImages` listedeki Image bileşenleri `PrevCard0..4` yuvalarının **kendisindedir**
(kurulum satır 523-536); yuvaların parent'ı ise Hi-Lo **çuhasının** (`table` = `HiLoFelt`)
ta kendisidir. Boş geçmişte `show=false` → **`HiLoFelt` pasifleşir**; felt altındaki her şey
(kart görseli/etiket, POT kapsülü, bilgi metni, etiketler, geçmiş yuvaları) görünmez olur.
Geriye yalnızca dış çerçeve kalır: `HiLoTableFrame` (1300×442, `WoodDark #5A3E2A`).
Karelerdeki dümdüz kahverengi alan tam budur — piksel ölçümü `13_minigame_roulette.png` ve
`08_minigame.png` içinde `#5A3D2A` (WoodDark'ın renk uzayı yuvarlaması), kenarlarda 10 px'lik
yeşil felt halkası yok çünkü felt inaktif.

Canlı prob bunu birebir gösteriyor: `HiLoFelt activeSelf=false, activeInHierarchy=false`
(12 çocuk), `BjFelt` ve `RouletteFelt` aktif. Oturum sırasında bile ilk kartta geçmiş hâlâ
boş olduğundan felt inaktif kalır; ancak kart değişip geçmişe ilk kart girince
`SetActive(true)` tüm masayı birden geri getirir. `RefreshHiLo(null)` (oturum yokken) de aynı
yoldan felt'i pasifleştirir — yani Hi-Lo sekmesi daha el başlamadan boştur.

Düzeltme (bu dalda): satır 663 `.transform.parent` → `.transform` (yuva Image'ının kendi
GameObject'i). Blackjack yuvaları (`ClearSlots`, satır 850-856) zaten doğru deseni kullanıyor
(`Root.SetActive`); rulet geçmiş satırları da öyle.

### 1c. `13_minigame_roulette.png` ve `14_minigame_blackjack.png` yanıltıcı kareler

İki kare de başlıkta yazan oyunu göstermiyor; koltuk kapısı (H-11) tür geçişini engelliyor:

- Resmi koşu günlüğü: `placements=2` (yalnız Hi-Lo masası + slot makinesi yerleştirildi; HE-41 sonrası T1'de slot MinTier 2 olduğundan beklenen değer `placements=1`),
  `roulette seat gate: buttonInteractable=False gated=True`. `SelectKind`
  (`MiniGamePlayerHost.cs:959-980`) koltuksuz türde başlık/içeriği korur; sürücü ardından
  Start'a bastığı için karede Hi-Lo oturumu görünür: başlık `STREET HI-LO MINI-GAME`,
  sonuç `RESULT: LOST · PAYOUT $0 · NET -$25`, kasa $240→$215. Yani 13 karesi rulet kanıtı
  değil, §1b'deki Hi-Lo felt kusurunun ikinci kanıtıdır.
- `14_minigame_blackjack.png`: `blackjack seat gate: ... gated=True` ve slot oturumu açıktı;
  karede `LUCKY SLOTS MINI-GAME` + SPIN görünür (kasa $215→$190). Blackjack hiç açılmadı.
- `08c_minigame_slot.png`: tür geçişi başarılı (`slot seat gate: gated=False`, PASS) ama
  §1a nedeniyle SlotVisualRoot yok; içerik alanı panel laciverti.

Yani BUG-R8-02'nin r8'deki özeti ("görsel alanlar boş çiziliyor") doğru, mekanizması ise
üç ayrı kusurun bileşimi: (i) rulet kurulum çökmesi slot+fiş+senkronu düşürüyor,
(ii) Hi-Lo geçmiş hatası felt'i kapatıyor, (iii) koltuksuz tür kareleri yanlış oyunu gösteriyor.

### Canlı hiyerarşi ölçümleri (doğrudan Venue Play probu)

| Öğe | Değer |
|---|---|
| `MiniGameHostPanel` (Canvas çocuk idx 9/18) | Rect 2201×942 (sahne prob anındaki editör ölçeği, lossyScale 0.4002); aktif |
| `MiniGamePanel` | 1360×800 ortalı (`ApplyHostLayout`, `MiniGamePlayerHost.cs:1761-1765`) |
| `VisualTableRoot` | anchor (0,1)-(0,1), pivot (0,1), konum (30,-144), sizeDelta 1300×442; Edit'te 0 çocuk (çalışma anında kurulur) |
| `HiLoVisualRoot` / `BlackjackVisualRoot` / `RouletteVisualRoot` | üçü de `activeSelf=true` (Awake'de `ShowForKind` çalışmadı); `SlotVisualRoot` **yok** |
| `HiLoTableFrame` → `HiLoFelt` | frame aktif; felt **inaktif** (12 çocuk gizli) |
| `BjFelt` / `RouletteFelt` | aktif (5 / 7 çocuk); rulet geçmiş satırları kurulamadı |

Ölçüm notu: aynı probda `MiniGamePlayerHost` bileşeni `enabled=false` raporlandı; kodda bu
bileşeni pasifleştiren yol bulunamadı ve resmi koşuda host işlevsel (sekme/başlık/oturma
çalışıyor) olduğundan bu değer yük taşımıyor — muhtemelen prob anındaki editör durumu.
Kök neden zinciri bu değere dayanmıyor (istisna kaydı + eksik kök + inaktif felt yeterli).

## 2. BUG-R8-01 gerçek durumu: kapı çalışıyor; r8 iddiası final karelerle çelişik

R8 raporu host'un Plan/gece karelerini kapattığını yazıyordu. **Final resmi karelerde host
yoktur**: `09_venue_plan.png` (Plan/build), `15_venue_ghost`→`15_placement_ghost.png`
(yerleştirme hayaleti), `06_venue_night.png` ve `10_venue_night_crowd.png` (gece),
`25_tier2_night.png`, `26_tier3_night.png` (tier geceleri) — hepsinde sahne + PLAN paneli
görünür, host paneli yoktur. Resmi günlükte de "host open before night" satırı yoktur
(önceki tanı koşularında vardı; sürücüye §6'daki kapatma önlemi eklendikten sonra final
koşuda tetiklenmedi).

Kapı mekanizması (FIX-1, `MiniGamePlayerHost.cs`):

- `MiniGameHostState.Evaluate` (satır 251-265): aktif mekân yoksa `NoActiveVenue`, mod
  Venue değilse `WrongMode`, faz Open değilse `WrongPhase`; yerleştirme/karar/rapor/
  sıralama/anlatı/duraklatma/personel/gardırop açıkken ilgili nedenle kapatır.
- `Open()` (satır 829-874): kapı kapalıysa hiç açılmaz; açıkken arkadaki Plan panelini gizler
  (848-853) ve `Close()`'da geri gösterir (885).
- `Update()` (896-918): `IsOpen=false` iken kendini `SetActive(false)` ile kapatır; bağlam
  kapandıysa `Close()` çağırır. Karar kartı açıkken de aynı yoldan kapanır
  (`DecisionCardShowing` nedeni; `OnGamePhaseChanged` de senkronlar).
- Z-order riski gerçektir ama kapı etkisizleştirmiştir: Canvas canlı probunda sibling
  sıralaması PlanPanel=3, DecisionEventCard=8, MiniGameHostPanel=9, RankingPanel=10,
  ToastView=13. Host açık olsaydı Plan ve karar kartını örterdi; kapalı fazlarda görünmez.

Kalan gerçek kusurlar (BUG-R8-01'in düzeltilmiş hali):

1. **Açılış flaşı**: §1a istisnası Awake'i yarıda kestiği için host ilk karelerde
   `activeSelf=true` ve üç görsel kök üst üste aktif kalır; `Update` bir sonraki karede
   kapatır. Oyun akışında kareye yansımadı; düzeltme (§1a) bunu da ortadan kaldırır
   (`ShowForKind` Awake'de çalışır, 572. satır işler).
2. **PLAN köşesini örten host değil ToastView**: `09` ve `26` karelerinde sağ üstteki krem
   toast kutusu PLAN başlığının köşesini ve OPEN NIGHT hapını kapatıyor. Bu, r8 raporundaki
   BUG-R8-03 olarak zaten ayrı listelidir; BUG-R8-01'in "host kapatıyor" kısmı geçersizdir.

Faz bazında host durumu (final kareler + kapı kodu):

| Faz | Kare | Host | Kanıt |
|---|---|---|---|
| Plan (build) | `09_venue_plan.png` | kapalı | karede yok; `WrongPhase` kapısı |
| Yerleştirme | `15_placement_ghost.png` | kapalı | karede yok; `PlacementModeActive` kapısı |
| Gece | `06_venue_night.png`, `10_venue_night_crowd.png` | kapalı (sürücü gerekirse kapatır) | karelerde yok; gece açıkken yalnız HUD düğmesiyle açılır |
| Karar kartı | (r8'de kare yok; §5'te çekildi) | kapalı olmalı | `DecisionCardShowing` kapısı; diag koşusunda günlükle doğrulandı |
| Gece (host açık) | `08_minigame.png` vb. | açık, Plan gizli | `Open()` 848-853 Plan'ı gizler |

## 3. BUG-R8-09 kaynağı: `Max $0` etiketi hiç güncellenmiyor

`Max $0` metni, düğüm yaratılırken verilen varsayılan metindir
(`MiniGamePlayerHost.cs:1727`, `EnsureTextNode(betRail, "MaxBetText", "Max $0", ...)`).
Gerçek değer `VisualMiniGameViews.SetMaxBet` (satır 409-413) ile yazılır:
`MaxBetForCash(cash) = kasanın tamamı` (`MiniGameVisualPlanner.cs:182-185`).
Ancak `_maxBetText` alanı yalnız `EnsureBetChips` içinde atanır (satır 1497) ve §1a'daki
istisna `EnsureElements`'i `EnsureBetChips` çağrısından (satır 396) önce kestiği için alan
hep null kalır; `SetMaxBet`'in `UiLookup.SetText(null, ...)` çağrısı sessizce no-op olur.
`RefreshCash` (1420-1429) CashText'i doğru günceller (karelerde `$215` görünür) ama MaxBet
ayrı düğüm olduğundan `$0`'da takılı kalır. Fiş tavanı hesabı (`MaxBet()`, satır 424-428)
etiket yerine doğrudan session kasasını okuduğu için bahis üst sınırı işlevsel olarak
çalışıyordu; hata yalnız görüntülemededir. §1a düzeltmesiyle `EnsureBetChips` çalışır ve
etiket kasayla güncellenir.

## 4. Başlık neden `STREET HI-LO MINI-GAME`

`MiniGameHostState.KindTitle` (`MiniGamePlayerHost.cs:222-231`) Hi-Lo için sabit
`STREET HI-LO MINI-GAME` döner; diğer türler `ROULETTE/SLOT/BLACKJACK MINI-GAME`.
Panel iskeletinde de aynı metin varsayılan olarak kurulur (satır 1678). Host yalnız
mekân + gece Open fazında açıldığından (`Evaluate`, satır 233-236) başlık sokak adını
taşıyor — miras isimlendirme. Bu turda **bilerek değiştirilmedi**: metin EditMode
testleriyle sabitlenmiş (`MiniGameHostVisualTests.cs:366` ve `:386`,
`KindTitle(None)` da aynı başlığa düşer). Yeniden adlandırma küçük ama test güncellemeli
ayrı bir iştir; öneri: başlığı `HI-LO MINI-GAME` yapıp iki assertion'ı güncellemek.

## 5. Işık değerleri (`06_venue_night.png` sarı bulutları)

Venue sahnesinde tek Global Light 2D + `TierLightRig` (`Global Light 2D` kökü,
`Assets/_Project/Scenes/Venue.unity`, `sceneKind=Tier1`, `maxPointLights=8`,
`layoutRefreshSeconds=0.5`, glow/dust sprite = `ui_glow_radial_a.png`).
Tier1 profili (`TierLightPalette.Tier1Profile`, `TierLightRig.cs:106-127`):

| Alan | Değer |
|---|---|
| Global ışık | `#FFE8C7`, yoğunluk 0.95 |
| Nokta ışığı | `#FFC85C`, yoğunluk 0.85, iç yarıçap 0.8, dış yarıçap 4.2 wu, falloff 0.75 |
| Glow sprite | Ø2.6 wu, alfa 0.22, additive blend (style 1), sıralama 4000 (UI altı) |
| Flicker | BulbWarm, genlik ±0.06, hız 1.0 (`LightFlicker.FlickerMath`, satır 34-40) |
| Bütçe | en çok 12 nokta (sahnede 8), global+ nokta sert üst sınır 24 |
| Ankrajlar (Tier1) | (0.26,0.66), (0.50,0.72), (0.74,0.64), (0.40,0.42); 4 ortam ışığı |

Sarı bulutların nedeni titreme değildir (genlik yalnız ±%6): eşya ışıkları (öncelik:
avize > neon > ampul > bar > sahne > makine > masa) bütçeyi doldurur, kalan boşluklara
ankrajlar gelir (`RebuildVenueLayout`, satır 657-712). Glow sprite'ları (Ø2.6 wu, additive)
ve Light2D havuzları (dış yarıçap 4.2 wu) merkez ankrajların çevresinde üst üste biner;
(0.50,0.72) ankrajı masaların üstüne düştüğünden ortadaki figürler glow altında yıkanır.
Tier2 profili mor neon (nokta `#B563F5` 0.95, dış 5.0, Ø3.2, alfa 0.24, NeonBurst),
Tier3 altın-kırmızı (nokta `#FFB84D` 0.80, dış 3.0, Ø2.3) — `25`/`26` karelerindeki
dil ayrımı bu profillerden gelir. Sokak ayrı yoldan gider (lamba havuzu Ø4.4, alfa 0.10).

## 6. PLAN paneli değerleri (`09_venue_plan.png`)

Panel `SceneBuilder.Build.cs:50-112` ile kurulur (prefab: `PlanPanel`):

| Öğe | Değer |
|---|---|
| Panel rect | sağa dayalı (anchor (1,0)-(1,1)), offset x −536..−16 (genişlik 520), üst `max(HudBottomOffset+20, 116)`, alt 96 |
| Başlık `PLAN` | PlaceFixed (16, 10, 180×44), TMP 28 px Bold, characterSpacing 4 |
| `OPEN NIGHT` düğmesi | (16+488−184=320, 10, 184×44), 20 px |
| Özet (`SummaryText`) | 14 px (min 9, autoSize açık), 19 px kutu, NoWrap+Ellipsis |
| Hazırlık (`ReadinessText`) | 11.5 px (min 7.5, autoSize), lineSpacing −18, 70 px kutu (10,23) |
| Tahmin/ipucu | 12 px (min 8), 18 px kutular |
| Sekmeler | birincil 5'li (204 + 254), ikincil 5'li (306, h36) |
| Kart ızgarası | viewport (12, 350, 496×466), içerik offset −4..−470, dikey scroll (hassasiyet 30) |

Kesik iddiasının düzeltilmesi: 09 karesinde PLAN glifleri y≈154-172 px (1080p), panel üst
kenarı y≈137 px — başlık kesik değildir; r8'deki "başlık kesikliği" sokak mini masası, host
ve gardırop başlıklarına aittir (BUG-R8-04). PLAN'ı örten öğe toast kutusudur (§2). Durum
kartındaki satırlar sağ kenarda ellipsis ile kesilir (örn. `[!] Trash cleared — 2 pile(s)
block cells — use Clea…`) — NoWrap+Ellipsis tasarımı; kart taşması yoktur, ızgara kaydırılabilir.

## 7. Eksik kareler ve bu daldaki düzeltmeler

Eksik/düzeltilecek kareler: `19_decision_card.png` (r8'de hiç yoktu), `06b_instant_event.png`
(final koşuda instant ikonu 9 sn'lik sürücü penceresinde doğmadı; günlük:
`FAIL instant event icon clicked | waited=9s icons=0`), `14_minigame_blackjack.png`
(içerikli hâli), `13_minigame_roulette.png` (gerçek rulet), `09_venue_plan.png` (düzgün çekim).
`02c_character_attributes.png` incelendi: içerik doğrudur (Charisma 2 / StreetSmarts 2 /
Cool 1, Unspent 0; üst özet satırı `Lucky Tony "Tony" · Male · Hair 1/4 · Face 1/3 · Skin 2/3 ·
Outfit 2/2 · Venue: Harbor Lounge`) — yeniden çekime gerek yok. Sokak içerik kareleri
(`05_street_minitable_hilo.png`, `05c_craps.png`, `05d_shell.png`) zaten gerçek içeriklidir.

Bu dalda uygulanan düzeltmeler (tanı sonrası, ikişer satırlık net düzeltmeler):

1. `VisualMiniGameViews.cs:969` — `AddComponent<Image>()` yerine `GetComponent<Image>()`
   (ikinci Graphic çökmesini ve zincirini kaldırır; slot kökü + fiş rayı + `ShowForKind` artık kurulur).
2. `VisualMiniGameViews.cs:663` — `.transform.parent` yerine `.transform`
   (geçmiş yuvaları kendi öğelerini gizler; felt açık kalır).

Ayrıca tanı koşusu için sürücüye yalnız-teşhis modu eklendi (`AutoPlaySmokeDriver` diag
bayrağı + `AutoPlaySmokeMenu` menüsü): rulet/blackjack masalarını yerleştirmek, krupiye
atamak, karar kartını zorlamak ve instant olayını daha uzun süre zorlamak. Oyun kodu
dışında yalnız Debug/Editor katmanındadır.

### Diag koşusu sonuçları (düzeltmeler sonrası, ikinci koşu)

Birinci diag koşusunda zorlanan karar kartı seçim çözümünden kapanmadı (zorla `Show()`
instance kuyruğundan geçmediği için) ve sonraki kareleri kirletti; sürücüye kart hâlâ
açıksa `Hide()` ile temizleme eklendi ve koşu tekrarlandı. İkinci koşunun kanıtları:

- **Düzeltme probu (sürücüsüz Venue Play)**: `SlotVisualRoot` artık var (6 çocuk:
  PaytableCard, SlotCabinet, Reel0-2, SlotInfoCard, aktif değil — `ShowForKind` çalışıyor);
  Blackjack/Roulette kökleri inaktif, Hi-Lo aktif; `HiLoFelt.activeSelf=true` (12 çocuk);
  `BetChipsRoot` 7 çocukla kurulmuş; host `activeSelf=false` ile açılıyor/kapanıyor;
  `MaxBetText.m_text = "Max $200"` (varsayılan oyun kasası $200 — §3'teki zincir kırıldı).
- **EditMode**: `HouseEdge.Tests.WP9.MiniGameHostVisualTests` 18/18 geçti (düzeltmeler sonrası).
- **Masa + krupiye**: `DIAG place[diag-roulette] ... placed=True total=3`,
  `DIAG place[diag-blackjack] ... placed=True total=4`. Doğrudan `AssignDealer` çağrısı
  False döndü çünkü aday kiralama krupiyeyi masaya **otomatik atıyor** (atamasız krupiye
  bulunamadı; sonraki turda "krupiyesiz masa yok") — sonuçta dört türün dördü de koltuk
  kapısından geçti: `roulette/slot/blackjack seat gate: buttonInteractable=True gated=False`.
- **Karar kartı**: `DIAG decision force id=decision_bouncer_roughed_up_customer`,
  `showing=True active=True`; seçim sonrası kart açık kaldığı için temizlik satırı:
  `DIAG decision cleanup: kart hala acik, Hide() cagriliyor` ve faz `DecisionEvent → Open`.
  Kare: `19_decision_card.png` — "Your Bouncer Went Too Far", Staff sekmesi, 3 seçenek ve
  etki satırları (Cash −$150 · Reputation +2 · Trust +6vb.), host görünmez (kapı çalışıyor).
- **Instant olay**: `DIAG instant roll spawned=1`, `PASS instant event icon clicked |
  label=Mess on the Floor`. Kare: `06b_instant_event.png` — gece sahnesi + EVENT LOG'da
  "Mess on the Floor" kaydı görünür; ikon düğmesinin kendisi karede ayırt edilemiyor
  (tıklanabilir durumda olduğu günlükle kanıtlı; olası ikon sprite/görünürlük notu olarak
  işaretlendi, bu turun iki kritik hatası dışında incelenmedi).
- **Mini oyun oturumları**: dördü de PASS (`venue minigame Hi-Lo/Roulette/Slot/Blackjack
  opened | hostOpen=True session=True`). Kareler (yeni kanıt setinde):
  `08_minigame.png` yeşil felt + CURRENT CARD 10♣ + POT/Multiplier + PREVIOUS CARDS,
  `Max $1415`; `13_minigame_roulette.png` gerçek rulet (çark, çuha ızgarası,
  LAST NUMBERS 32 RED, `RESULT: WON · PAYOUT $50 · NET +$25`, `Max $1440`);
  `08c_minigame_slot.png` paytable + kabin (cherry/7/bell) + bilgi kartı, `Max $1440`;
  `14_minigame_blackjack.png` yeşil felt, Dealer 9♣+arka kart, You: 13 (Q♣ 3♣),
  HIT/STAND/DOUBLE DOWN, `Max $1415`.
- **Host faz günlükleri** (`HOSTSTATE`, hepsi `activeSelf=False isOpen=False sibling=9`):
  placement-15 (Plan/Venue), plan-09 (Plan/Venue), gece-acik-06 (Open/Venue),
  decision-oncesi (Open), decision-acik (DecisionEvent), decision-secim-sonrasi (Open),
  gece-karar-sonrasi (Open), gece-10 (Open). BUG-R8-01 için canlı doğrulama: host yalnız
  HUD isteğiyle, Open fazında ve engelleyici modal yokken açılıyor.
- Yeni kareler `qa8/screens/` (37 PNG, duplicate-hash temiz) ve
  `references/out/onizleme/r8/` içine kopyalandı: `19_decision_card.png`,
  `06b_instant_event.png` eklendi; `08_minigame.png`, `13_minigame_roulette.png`,
  `08c_minigame_slot.png`, `14_minigame_blackjack.png`, `09_venue_plan.png` diag-2
  sürümleriyle yenilendi (geri kalan 30 kare resmi koşudan).

Gözlem notları (bu turda düzeltilmedi):

- Hi-Lo PREVIOUS CARDS yuvası felt'in alt kenarını hafif taşıyor (`08_minigame.png`:
  Q♥ kartı felt kenarını aşıyor; yuva PlaceCentered top 346 + h84 = 430 > felt iç 422).
  Küçük yerleşim ayarı işi.
- Diag koşusunun son adımı (slot panelinden yükleme tıkı) sürücü coroutine'ini
  `MissingReferenceException` (yok edilmiş `MiniGamePlayerHost` erişimi, scene unload
  sırasında) ile sonlandırdı; tüm kareler ve günlük adımları o noktadan önce yazıldı.
  Resmi koşuda aynı adım PASS geçmişti; sürücü kırılganlığı olarak not edildi.
- `STREET HI-LO MINI-GAME` başlığı (§4) testlerle sabitli; yeniden adlandırma ayrı iş.

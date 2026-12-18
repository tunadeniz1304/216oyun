# FP-6 Ses Denetimi — AudioManager Kurulumu, Clip Bağlama ve Olay Haritası

> Tarih: 18 Aralık 2026 · Kapsam: `Assets/_Project/Scripts/Managers/AudioManager.cs`, `SceneBuilder*.cs`, ses çağrı noktaları, `Assets/_Project/Audio/**` · Unity açılmadı / exe çalıştırılmadı; derleme Roslyn (`csc`) ile Unity 6000.7.0f1 referanslarına karşı doğrulandı, işitsel doğrulama `[Canlı]`.

## 1. Özet

- **Kurulum:** `AudioManager` 5 sahnenin (MainMenu, CityMap, Street, Venue, CareerSummary) hepsinde `SceneBuilder.CreateSystems` içinde ayrı **"Audio"** GameObject'ine eklenir (`Assets/_Project/Scripts/Editor/SceneBuilder.cs:1205-1215`), `ApplyAudioClips` klipleri bağlar (`SceneBuilder.cs:372-378`). `Awake`'te `DontDestroyOnLoad` edilir; yinelenen kopya yalnız bileşenini yok eder (`AudioManager.cs:125-151`).
- **Sahne çağrıları:** MainMenu (`SceneBuilder.MainMenu.cs:412`), CityMap (`SceneBuilder.CityMap.cs:765`), Street (`SceneBuilder.Street.cs:926`), Venue (`SceneBuilder.Venue.cs:124`), CareerSummary (`SceneBuilder.Modals.cs:4254`).
- **Ses envanteri:** 159 ses dosyası — 54 Kenney Casino (`SFX/Casino`), 100 Interface (`SFX/Interface`), 3 kök SFX (`coin`, `siren`, `win_jingle`), 2 ambiyans (`Ambience/rain_loop.ogg`, `Ambience/foghorn.mp3`). `Audio/Music` boş (D-19: müzik backlog). `foghorn.mp3` hiçbir kodda referanslanmıyor.
- **FP-6 öncesi kritik bulgular:**
  1. Tüm sahnelerde `slotSpinClip`, `jackpotClip`, `cashRegisterClip` **boş** (`{fileID: 0}`); `GetClip` bunları sırasıyla `chipStackClip`, `winJingleClip`, `coinClip`'e düşürüyordu (sessiz değil, ama yanlış/tek klip).
  2. Tek SFX `AudioSource` + `PlayOneShot`; **pitch varyasyonu yok**, varyasyon havuzu yok, aynı anda çalan sesler birbirini kesebiliyor.
  3. Mini oyun host'unda bahis/fiş koyma, kart koyma/kaydırma, karıştırma, zar atma/çalkalama ve ödeme (payout) için **hiç çağrı yok**; yalnız el başlangıcı, kazanç/jackpot sesi vardı.
  4. **Mekân gecesinde hiç ambiyans yok**; `StartAmbience(StreetRain)` yalnız ana menü ve sokak gecesinde çağrılıyor.
  5. `PlayWinJingle`, `PlayConfirm`, `PlayOpen`, `PlayClose`, `PlayCardPlace`, `PlayChipLay` tanımlı ama FP-6 öncesi hiçbir çağrı noktası yok.
- **FP-6 sonrası:** Kenney paketi `Assets/_Project/Audio/Kenney/CasinoAudio/` altına kopyalandı (+ `License.txt`, CC0 1.1); `AudioManager`'a olay başına 2-6 kliplik varyasyon havuzu, ±%6 pitch, 4 kanallı one-shot havuzu ve Venue Open'a özel 3-8 sn aralıklı düşük sesli masa ambiyansı eklendi; mini oyun host'u ve sokak üç-kâğıt karıştırma çağrıları bağlandı.

## 2. AudioManager yapısı

| Konu | Kanıt | Durum |
|---|---|---|
| Sahne kurulumu (ayrı "Audio" kökü, DontDestroyOnLoad) | `SceneBuilder.cs:1205-1215`, `AudioManager.cs:125-151` | Çalışıyor |
| Klip yükleme (isim bazlı, deterministik) | `SceneBuilder.cs:331-370`, `SceneBuilder.Venue.cs:495-513` | FP-6'da isimle deterministik yapıldı; aynı adlı klipte `Kenney/CasinoAudio` tercih edilir |
| Varyasyon havuzları (Serialize edilen `SfxClipPool[] sfxPools`) | `AudioManager.cs:47-53,104-105,317-369`, `SceneBuilder.cs:382-423` | `Rebuild All Scenes` sonrası sahnelere yazılır; öncesinde tek klibe düşer |
| Rastgele seçim + ±%6 pitch | `AudioManager.cs:72,247-256,371-377` | Çalışıyor |
| 4 one-shot SFX kaynağı (üst üste binme/kesilme azaltma) | `AudioManager.cs:125-151,371-377` | Çalışıyor |
| Ambiyans kaynağı (loop, Streaming) | `AudioManager.cs:146-149`; `ContentAssetGenerator.cs:897` | Sokak yağmuru |
| Venue masa ambiyansı (3-8 sn, düşük ses, yalnız Venue Open) | `AudioManager.cs:153-155,379-424` | FP-6'da eklendi |
| Master/Effects volume | `PauseSettingsPanel.cs:817-832`, `AudioManager.cs:163-175,437-448`, PlayerPrefs `he_vol_master`/`he_vol_sfx` | Master × SFX tüm one-shot ve ambiyans kaynaklarına uygulanır |
| Reduce Motion | `A11ySettings.cs:71-78` | Sesle ilgili değil; ses kodu Reduce Motion okumaz |

## 3. SfxKind → sahne alanı → klip (tüm 5 sahnede aynı GUID'ler)

Sahne kanıtı: `Venue.unity:3286-3305` (`AudioManager` bloğu); boş alan satırları: `MainMenu.unity:793-800`, `CityMap.unity:283-290`, `Street.unity:293-300`, `Venue.unity:3286-3293`, `CareerSummary.unity:1129-1136`.

| SfxKind | Alan | Sahne GUID → dosya | FP-6 öncesi durum | FP-6 sonrası |
|---|---|---|---|---|
| CardDeal (0) | `cardDealClip` | `b8a5…` → `SFX/Casino/cards-pack-take-out-2.ogg` | Çalıyor (tek klip) | `card-slide-1..4` + `card-place-1..2` havuzu (6) |
| DiceRoll (1) | `diceRollClip` | `f952…` → `dice-throw-3.ogg` | Çalıyor (tek klip) | `dice-throw-1..3` + `die-throw-1..3` havuzu (6) |
| ChipStack (2) | `chipStackClip` | `e5e7…` → `chips-stack-6.ogg` | Çalıyor (tek klip) | `chips-stack-1..6` havuzu (6) |
| SlotSpin (3) | `slotSpinClip` | `{fileID: 0}` → fallback `chipStackClip` | **Boş** (fallback `chips-stack-6`) | `chips-handle-1..3` havuzu (3), tekil alan `chips-handle-1` |
| Jackpot (4) | `jackpotClip` | `{fileID: 0}` → fallback `winJingleClip` | **Boş** (fallback `win_jingle`) | Teşhis: `win_jingle`; jackpotta ayrıca payout havuzu |
| UiClick (5) | `uiClickClip` | `8f21…` → `Interface/click_005.ogg` | Çalıyor (tek klip) | Çalıyor (pitch ±%6) |
| CashRegister (6) | `cashRegisterClip` | `{fileID: 0}` → fallback `coinClip` | **Boş** (fallback `coin`) | Teşhis: `coin` (fallback ile aynı) |
| Coin (8) | `coinClip` | `4702…` → `SFX/coin.ogg` | Çalıyor | Çalıyor |
| WinJingle (9) | `winJingleClip` | `fa1f…` → `SFX/win_jingle.ogg` | **Bağlı değil** (çağrı yok; jackpot fallback'i) | Değişmedi; jackpot/payout üzerinden duyulur |
| Error (10) | `errorClip` | `ec28…` → `Interface/error_001.ogg` | Çalıyor (sokak kaybı/üç-kâğıt) | Çalıyor |
| Confirm (11) | `confirmClip` | `cb7b…` → `confirmation_001.ogg` | **Bağlı değil** (çağrı yok) | Değişmedi |
| Open (12) | `openClip` | `a67b…` → `open_001.ogg` | **Bağlı değil** (çağrı yok) | Değişmedi |
| Close (13) | `closeClip` | `51d7…` → `close_001.ogg` | **Bağlı değil** (çağrı yok) | Değişmedi |
| Select (14) | `selectClip` | `a587…` → `select_001.ogg` | Çalıyor (hover, `UiButtonSound.cs:24`) | Çalıyor |
| Siren (15) | `sirenClip` | `2b6f…` → `SFX/siren.ogg` | Çalıyor (`PoliceStrobeOverlay.cs:144`) | Çalıyor |
| CardPlace (16) | `cardPlaceClip` | `c7af…` → `card-place-1.ogg` | **Bağlı değil** (çağrı yok) | `card-place-1..4` havuzu (4); mini oyun + ambiyans |
| ChipLay (17) | `chipLayClip` | `e29b…` → `chip-lay-1.ogg` | **Bağlı değil** (çağrı yok) | `chip-lay-1..3` + `chips-handle-1..3` havuzu (6); bahis + ambiyans |
| CardSlide (18) | — (yeni) | Kenney `card-slide-1..6` | Yok | `card-slide-1..6` havuzu (6); `STAND` hamlesi |
| CardShuffle (19) | — (yeni) | Kenney `card-shuffle`, `card-fan-1..2` | Yok | 3 klip; el başı + üç-kâğıt karıştırma (`StreetMiniTableView.cs:3618`) |
| ChipHandle (20) | — (yeni) | Kenney `chips-handle-1..6` | Yok | 6 klip; bahis adımı, cash-out, slot |
| ChipCollide (21) | — (yeni) | Kenney `chips-collide-1..4` | Yok | 4 klip; payout havuzu ve ambiyans |
| Payout (22) | — (yeni) | Kenney `chips-stack-1..3` + `chips-collide-1..3` | Yok | 6 klip; mini oyun kazancı/ödeme |
| DiceShake (23) | — (yeni) | Kenney `dice-shake-1..3` | Yok | 3 klip; rulet spin/zar çalkalama |
| DiceThrow (24) | — (yeni) | Kenney `dice-throw-1..3` + `die-throw-1..3` | Yok | 6 klip; `DiceRoll` ile aynı havuz |

> Not: Tablodaki "FP-6 sonrası" havuzları `SceneBuilder.ApplyVariationAudioClips` (`SceneBuilder.cs:382-410`) ile **`House Edge > Build > Rebuild All Scenes` çalıştırıldığında** sahne YAML'ine yazılır. Bu commit'te Unity açılmadığı için mevcut 5 sahne dosyası hâlâ eski 15 dolu + 3 boş alanlı hâliyle durur; yeniden kurulum olmadan da `GetLegacyClip` (`AudioManager.cs:258-290`) sayesinde temel sesler tek klipten çalar, ancak varyasyon havuzları devreye girmez.

## 4. Olay → clip → durum

| Olay | Tetikleyici (dosya:satır) | Clip / havuz | Durum |
|---|---|---|---|
| Buton tıklamaları (menü, HUD, paneller, sekmeler) | `AudioManager.Click()` → örn. `HudController.cs:102-161`, `MainMenuController.cs:266-576`, `PauseSettingsPanel.cs:835`, `MiniGamePlayerHost.cs:809,1172,1195,1316` | `UiClick` → `click_005` | Çalıyor |
| Buton hover | `UiButtonSound.cs:24` | `Select` → `select_001` | Çalıyor |
| HUD nakit popu / coin patlaması | `CoinBurst.cs:153` | `Coin` → `coin` | Çalıyor |
| Polis baskını sireni | `PoliceStrobeOverlay.cs:144` | `Siren` → `siren` | Çalıyor |
| Ana menü yağmur ambiyansı | `MainMenuController.cs:707-709` | `StreetRain` → `rain_loop` (loop) | Çalıyor |
| Sokak gecesi başlangıç/bitiş yağmuru | `NightController.cs:204-205`, `:213-214` | `StreetRain` → `rain_loop` | Çalıyor |
| Gece raporu kasaya gelir | `NightController.cs:374-375`, `CityMapPanel.cs:1810-1811` | `CashRegister` → **boş** → fallback `coin` | Fallback ile çalıyor; rebuild sonrası `coin` tekil |
| Sokak mini oyun el başlangıcı | `StreetPlayPanel.cs:906-915` | Craps `DiceRoll`, Shell `ChipStack`, diğer `CardDeal` | Çalıyor (tek klip → FP-6 havuzu) |
| Sokak mini oyun kazancı | `StreetPlayPanel.cs:635` | `ChipStack` → `chips-stack` | Çalıyor |
| Sokak zar sonucu | `StreetMiniTableView.cs:3573` | `DiceRoll` | Çalıyor (FP-6: 6'lı havuz) |
| Üç kâğıt kupa seçimi | `StreetMiniTableView.cs:3691` | `CardDeal` | Çalıyor |
| Üç kâğıt karıştırma | `StreetMiniTableView.cs:3615-3618` | `CardShuffle` → `card-shuffle`, `card-fan-1..2` | FP-6'da bağlandı |
| Sokak kazanç/kayıp (kart, zar, kupa) | `StreetMiniTableView.cs:3347,3353,3715,3722` | `Coin` / `Error` | Çalıyor |
| Mini oyun (Venue host) el başlangıcı: HiLo/Blackjack | `MiniGamePlayerHost.cs:1758-1763` | `CardShuffle` + `CardPlace` (FP-6 öncesi `CardDeal`) | FP-6'da varyasyonlu |
| Mini oyun el başlangıcı: Rulet | `MiniGamePlayerHost.cs:1764-1766` | `ChipLay` (FP-6 öncesi `DiceRoll`) | FP-6'da bağlandı |
| Mini oyun el başlangıcı: Slot | `MiniGamePlayerHost.cs:1767-1769` | `SlotSpin` → boş fallback `chips-stack`; FP-6 `chips-handle-1..3` | Fallback / rebuild sonrası havuz |
| Mini oyun bahis fişi / adım / rulet çuhası | `MiniGamePlayerHost.cs:552,559,586` | `ChipLay` / `ChipHandle` | FP-6'da bağlandı (öncesi yalnız `UiClick`) |
| Mini oyun hamleleri (hit, higher/lower, double, draw) | `MiniGamePlayerHost.cs:1499-1510` | `CardPlace` | FP-6'da bağlandı |
| Mini oyun `stand` | `MiniGamePlayerHost.cs:1515-1518` | `CardSlide` | FP-6'da bağlandı |
| Mini oyun `spin` (rulet/wheel) | `MiniGamePlayerHost.cs:1523-1527` | `DiceShake`; slot → `SlotSpin` | FP-6'da bağlandı |
| Mini oyun `roll` (zar) | `MiniGamePlayerHost.cs:1528-1531` | `DiceRoll` (`dice-throw`+`die-throw`) | FP-6'da varyasyonlu |
| Mini oyun `cashout` | `MiniGamePlayerHost.cs:1532-1535` | `ChipHandle` | FP-6'da bağlandı |
| Mini oyun kazancı / ödeme | `MiniGamePlayerHost.cs:1560-1569` | `Payout` → `chips-stack-1..3` + `chips-collide-1..3` | FP-6'da bağlandı |
| Mini oyun jackpot | `MiniGamePlayerHost.cs:1560-1564` | `Jackpot` → boş fallback `win_jingle` + `Payout` | Fallback + payout çalıyor |
| Venue gecesi masa ambiyansı | `AudioManager.cs:153-155,379-424` (`GameSession.Instance.State.CurrentMode == Venue && CurrentPhase == Open`) | `CardPlace/CardSlide/ChipLay/ChipHandle/ChipStack/ChipCollide` havuzlarından rastgele, 3-8 sn, ses 0.16-0.28 | FP-6'da eklendi |
| WinJingle / Confirm / Open / Close | Çağrı yok (`AudioManager.cs:203-207` yalnız tanım) | `win_jingle`, `confirmation_001`, `open_001`, `close_001` | **Bağlı değil** (kapsam dışı bırakıldı; alanlar dolu) |

## 5. Kenney CC0 paketi ve lisans

- Kaynak: `C:\Users\tuna9\AppData\Local\Temp\opencode\downloads\kenney_casino_audio\x\Audio\*.ogg` (54 dosya) + `License.txt`.
- Hedef: `Assets/_Project/Audio/Kenney/CasinoAudio/` — 54 `.ogg` + `License.txt` + her dosya için yeni GUID'li `.meta` (mevcut `SFX/Casino` kopyalarıyla GUID çakışması olmaması için). `Preview.ogg` ve `.url` dosyaları kopyalanmadı/açılmadı.
- Lisans: Kenney Casino Audio 1.1, Creative Commons Zero (CC0 1.0) — `Assets/_Project/Audio/Kenney/CasinoAudio/License.txt`.
- Eski `Assets/_Project/Audio/SFX/Casino/` klasörü (aynı 54 dosya, sahne GUID'leri buna bağlı) korundu; `SceneBuilder` yeniden kurulumda `Kenney/CasinoAudio` kopyasını tercih eder (`SceneBuilder.cs:340-345`).

## 6. Açık kalanlar / doğrulanamayanlar

- **`[Canlı]` dinleme yapılmadı** (Unity açma/exe yasak). Ses seviyeleri, kliplerin süre/kesilme hissi ve Venue gecesi ambiyans yoğunluğu kulakla doğrulanmalı.
- **Sahne YAML'leri bu commit'te yeniden üretilmedi:** `sfxPools` dizileri ve boş `slotSpinClip`/`jackpotClip`/`cashRegisterClip` alanlarının dolması için `House Edge > Build > Rebuild All Scenes` gerekir. Rebuild öncesi oyun tek klipli fallback ile susturmaz, ancak varyasyon (2-6 dosya) yalnız rebuild sonrası aktifleşir.
- **`win_jingle`, `confirm`, `open`, `close` hâlâ çağrısız:** Bu paket kapsamındaki olaylara bağlanmadı (kapsam dışı; ileride milestone/rapor kazancı için `PlayWinJingle` bağlanabilir).
- **Sürekli kalabalık/müzik döngüsü yok:** Yeni müzik dosyası indirilmedi; Venue gecesi hissi 3-8 sn'lik rastgele masa ambiyansı ile verildi (FP-4 masa olayları gelene kadar).
- **Derleme:** Değişen runtime ve editor dosyaları Unity 6000.7.0f1 referans derlemelerine karşı Roslyn ile 0 hata derlendi; Unity içi import/test/smoke çalıştırılmadı.

# VENUE_VISUAL_REVIEW_r1 — Mekân gecesi görseli + dekor/eşya yerleştirme (salt bulgu)

- **Tarih:** 2026-12-18 · **Dal:** `fix/mekan-gorsel-hareket` · **HEAD:** `d17993c` · **Rol:** salt-bulgu QA (Art Director / Pipeline QA + HCI yerleşim). Kod/asset/sahne değiştirilmedi.
- **Kare:** `references/out/onizleme/kullanici_r1/mekan_gecesi_kullanici.png` (kullanıcı kaynaklı pencere yakalaması, 2000×1144; oyun alanı (52,51)–(1972,1131) = 1920×1080). Build: `Builds/Windows/Release/HouseEdge.exe` 2026-12-18 10:49 (Venue.unity son commit 5cbfdb7, 12-15; çalışma ağacında sahne değişikliği yok → kare güncel sahneyi yansıtır).
- **Kayıt:** `%USERPROFILE%/AppData/LocalLow/216oyun/House Edge/houseedge_autosave.json` (gece 7, Tier1; sahip olunan odalar: main_hall, front_paravan, bar; Tuvalet sahipsiz). Player.log'da hata yok.
- **Canlı sorgu:** Unity Editor `ready` (port 7800). Yalnız salt-okunur `script eval` (statik planlayıcı çağrıları + Venue.unity metin/GUID çözümü; açık sahne MainMenu, sahneye dokunulmadı). Betikler: `C:\Users\ahmet\AppData\Local\Temp\claude\s\541293095009\scratchpad\VenueProbe.cs`, `...\scratchpad\CrowdProbe.cs` (geçici).
- **Skill ölçütleri:** `craft-game-floors` (visual-scorecard 2D çapa seti, placeholder-assets doktrini), `unity-tilemap-2d` (izometrik grid, açık sıralama/seam kontrolü).

## Kare ↔ dünya eşlemesi (kanıt yöntemi)

T1 çerçeve (panel kapalı, `VenueLayoutDefaults.ComputeCameraFraming`): ortho 5.2 → 103.85 px/wu, merkez (1.75, −1.896).
`wx = 1.75 + (sx − 1012)/103.85`, `wy = −1.896 − (sy − 591)/103.85`; hücre merkezi `((x−y)/2, −(x+y)/4)`.
Doğrulama: ana salon sağ duvar ucu öngörü (1349,628) ↔ karede ~(1345,625); Bar sağ duvar ucu (1713,758) ↔ (1710,760); Tuvalet sol duvarı (1298,810)→(1090,913) ↔ karedeki yalnız duvar tabanı birebir. Masa merkezleri (kayıttaki GridX/Y) karedeki masalarla ±10 px örtüşüyor.

## craft-game-floors skor tahtası (yalnız değerlendirme, 2D çapa seti)

- palette: 1/5 — anında KALDI: varsayılan beyaz placeholder sprite'lar renk tintiyle sahnede (VEN-V-01).
- style: 2/5 — chibi/eşya dili tutarlı; düz dikdörtgenler, hücre konturlu zemin karoları ve koyu kabuk oda stili kırıyor.
- lighting(2D: kontur/ışık disiplini): 2/5 — `TierLightRig` T1'de global 0.92 + zayıf (0.34) nokta ışıkları kuruyor; karede ışık havuzu okunmuyor, lamba sprite'ı yok.
- silhouette: 3/5 — karakterler okunuyor; ancak duvar bazı karakterleri yarıdan kesiyor (VEN-V-05).
- ui: 3/5 — krem HUD stilli; OBJECTIVES boşluğu, yüzen yan düğmeler.
- feedback: 2/5 — masa üstünde yalnız küçük turuncu nokta; masalarda oturan müşteri/ödeme geri bildirimi bu karede yok.

VISUAL_GATE v2: (a) yapıştırılmışlık/placeholder ve (b) kesilme/çakışma bu karede **var → OTOMATİK KALDI**.

---

## Bulgu kartları

### VEN-V-01 · Düz renkli dikdörtgenler = kalabalık placeholder'ı (P11C/P12 sprite'ları sahneye bağlanmamış)
- **Şiddet:** P0 · **Etiket:** [Kare][Kod][Canlı]
- **Kanıt:** Tan dikdörtgenler (176,131,80): (435–507, 655–800) ve (≈473–545, 520–665, paravan duvarı arkasında kısmen); mavi (86,143,184): (1416–1488, 518–662). Üçü de 72×145 px = 1:2 oran = 16×32 placeholder dokusu. Renk oranı ≈ ArchetypeTint/ambient tan (0.72,0.55,0.35) ve StaffTint Bartender (0.35,0.6,0.8) × aynı sıcak global ton. Mavi; Bar odası arka kenarı hücre (11,−1) üzerinde (ambient barmen).
  Canlı: `CrowdProbe.cs` → havuzdaki 23 anahtarın **13'ü Venue.unity dizilerinde yok** (hepsi diskte VAR): `chr_guest_p11_*`(3), `chr_guest_p12_*`(3), `chr_staff_p11_bartender_stand_01`, `chr_staff_p11_dealer_stand_01`, `chr_staff_p12_dealer_*`(4), `chr_staff_p11_performer_stand_01`. T1 ambient misafir seçimlerinin **256/480 (%53)**, barmen seçimlerinin **70/200 (%35)**, krupiye seçimlerinin **149/200 (%75)** placeholder'a düşüyor.
- **Kök neden:** `Assets/_Project/Scenes/Venue.unity:1809-1831` (customerSprites 6, staffSprites 15 öğe; 3d807d1 entegrasyonundan sonra sahne yeniden üretilmemiş) · `Assets/_Project/Scripts/Editor/SceneBuilder.Venue.cs:260-270` (doğru: `chr_guest_` de toplanıyor ama çalıştırılmamış) · `Assets/_Project/Scripts/UI/Build/VenueCrowdController.cs:534-549` (yalnız `_0N→_01` geri düşüşü; poz anahtarından rol taban sprite'ına düşmüyor) · `:551-561` beyaz 16×32 doku, `:169/:572/:580` tint.
- **Öneri:** Venue sahnesini SceneBuilder ile yeniden üret + `ResolveSprite` poz anahtarını rol tabanına (`chr_staff_bartender_01`, `chr_customer_*`) düşürsün; placeholder yalnız Editor'de.
  **Kabul:** EditMode testi: `VenueCrowdPlanner` tüm havuz anahtarları (Guest/Dealer/Bartender/Artist/Seated) Venue.unity dizilerinde çözülür; Play'de `GetPlaceholderSprite` kullanan renderer sayısı 0.
- **Dosyalar:** `Scenes/Venue.unity` (SceneBuilder ile), `UI/Build/VenueCrowdController.cs`, yeni test `Tests/EditMode/...`.

### VEN-V-02 · Zeminin ortasında tek başına duran kırık duvar = sahipsiz Tuvalet kabuğu + T1 yerleşim boşluğu
- **Şiddet:** P0 · **Etiket:** [Kare][Kod][Canlı]
- **Kanıt:** Yalnız duvar paneli taban (1090,913)–(1298,810), tepe ~202 px yukarı; altında koyu mavi dama zemin (57,71,82) (1100–1500, 810–1010). Duvarın solunda/arkasında koyu boşluk (≈1040–1085, 760–900, (38,47,60)). Canlı: `VenueProbe.cs` T1 runs → `ToiletCloakroomL(13,4)x4`. Kayıt: Tuvalet sahipsiz.
  Simülasyon aynı kök nedeni T2/T3'te de gösteriyor: T2 `BarL(12,8)x5`, T3 `CashOfficeR(14,14)x5` iç/serbest duvar.
- **Kök neden:** `Assets/_Project/Scripts/Simulation/VenueLayoutDefaults.cs:514` Tuvalet (13,4) ana salona (x≤9) bitişik değil → x10–12, y4–7 hücreleri boş; `Simulation/VenueWallPlanner.cs:75` "komşu hücre boş = dış duvar" kuralı iç boşluğa bakan kenarı da duvar sayıyor; `UI/Build/VenueRoomRenderer.cs:360-366, 390-397` sahipsiz odaların duvarları tam boy (ShellWallTint, hasarlı) çiziliyor (yalnız açıklıklar `:403`'te atlanıyor).
- **Öneri:** T1–T3 oda kökleri bitişik ve dış hatta hizalı olsun (ör. T1: Bar (10,0), Tuvalet (10,5), Ön Paravan (0,8)) ve sahipsiz kabuk duvar sprite'ı üretmesin (zemin konturu + kilit/fiyat rozeti).
  **Kabul:** EditMode testi: T1–T3 her duvar run'ı dış silüette (aynı hat üzerinde arkasında dolu hücre yok), sahipsiz odaya ait wall sprite 0.
- **Dosyalar:** `Simulation/VenueLayoutDefaults.cs`, `Simulation/VenueWallPlanner.cs`, `UI/Build/VenueRoomRenderer.cs`, `Tests/EditMode/RP1/VenueWallPlanTests.cs`.

### VEN-V-03 · Ön Paravan 2 hücre kayık → paravan duvarı ana salonun sol duvar ucunu, pencereyi ve karakterleri kesiyor
- **Şiddet:** P1 · **Etiket:** [Kare][Kod]
- **Kanıt:** Paravan sol duvarı taban (311,732)–(519,628); arkasında ana salon sol duvar ucu (415,576'da biten) ve tahta pencere (445–545, 370–515) kesik/üst üste; ikinci bir duvar başlığı/direği paravan duvarının üstünden taşıyor (≈392–450, 462–520). Ana salon hücreleri (0,6),(0,7),(1,7) ekranda paravan duvarının arkasında kalıyor.
- **Kök neden:** `Simulation/VenueLayoutDefaults.cs:515` `Room(RoomKind.FrontParavan, 2, 8)` (ana salon sol hattı x=0); paravanın NW duvarı x=2 hattında yükselip ana salonun ön-sol köşesini örtüyor. Testler (`VenueWallPlanTests.cs:37-80`) yalnız "komşu boş" koşulunu doğruluyor, ekran-örtme koşulunu değil.
- **Öneri:** Paravanı x=0 hattına hizala (sol duvar ana salonla tek düz hat).
  **Kabul:** VEN-V-02 testiyle aynı paket: T1 sol duvar run'ları tek X hattında (GridX=0).
- **Dosyalar:** VEN-V-02 paketiyle aynı.

### VEN-V-04 · Bar basamağı (GridY=−1) → arka duvar silüetinde boşluk, arka plan görünüyor
- **Şiddet:** P1 · **Etiket:** [Kare][Kod][Canlı]
- **Kanıt:** Ana salon sağ duvarı (1349,628)'de bitiyor, Bar duvarı (1401,602)'de başlıyor; arada duvar yüksekliği boyunca arka plan (40,51,64) görünüyor (örn. (1375,480/540/580)). Canlı: T1 runs'ta `Bar` için L run yok (1 hücrelik yüz `MinWallRunLength=3` altı).
- **Kök neden:** `Simulation/VenueLayoutDefaults.cs:513` `Room(RoomKind.Bar, 10, -1)`; `Simulation/VenueWallPlanner.cs:58, 83-94, 111-123` 3'ten kısa açık kenarlar hiç çizilmiyor (ne duvar ne köşe başlığı). T2'de 1–2 hücrelik boşluklar (FrontParavan, CashOffice), T3'te FrontParavan/CashOffice aynı.
- **Öneri:** Bar'ı y=0 hattına hizala; kalan kısa açık arka kenarlar için kısa duvar/köşe direği çiz.
  **Kabul:** VEN-V-02 testi + "dış NW/NE kenarında duvarsız hücre yok" assert'i.
- **Dosyalar:** VEN-V-02 paketiyle aynı.

### VEN-V-05 · Duvar parçası sıralaması parça MERKEZ hücresinden → arka sıradaki karakter/eşya duvarın arkasına düşüyor
- **Şiddet:** P1 · **Etiket:** [Kare][Kod]
- **Kanıt:** Sol duvar dibinde (550–590, 480–520) yalnız bacakları görünen karakter; gövdesi ana salon sol duvar panelinin arkasında. Hesap: ana salon sol duvarı 8 hücre → 2 parça (her biri 4 hücre); 2. parça `cellIndex=6` → `WallOrder(6) = −946`; (0,5) hücresindeki kişi `PersonOrder(50,1) = −949` → duvar üstte. Ambient kalabalık kenar hücreleri tercih ediyor (`VenueCrowdPlanner.cs:976`).
- **Kök neden:** `UI/Build/VenueRoomRenderer.cs:889-915` (parça çok hücreyi kaplıyor, sıra `floor(s*length)` merkez hücreden) · `Simulation/VenueCrowdPlanner.cs` `VenueSorting.WallOrder` (diag*10−6). Aynı kök neden VEN-V-12'deki gizli kapıya da yol açıyor.
- **Öneri:** Arka duvar parçası kapsadığı ilk (min diag) hücreyle sıralansın (veya arka duvarlar oda içeriğinin altında ayrı sıralama bandında).
  **Kabul:** EditMode testi: T1–T3 her duvar parçasının sortingOrder'ı, aynı odanın kapsadığı her hücredeki kişi/eşya sırasından küçük.
- **Dosyalar:** `UI/Build/VenueRoomRenderer.cs`, `Simulation/VenueCrowdPlanner.cs` (VenueSorting), yeni test.

### VEN-V-06 · Masalar iç içe (rulet–Hi-Lo, blackjack–bar tezgâhı): boşluk kuralı yok + sanat footprint'i %100 dolduruyor
- **Şiddet:** P1 · **Etiket:** [Kare][Kod]
- **Kanıt:** Kayıt: rulet (6,2) 2×2 ↔ Hi-Lo (8,1) 2×2 kenar komşu; blackjack (3,1) 2×2 ↔ bar_counter (4,0) 2×1 kenar komşu. Karede rulet çarkı (~1080–1110, 570–600) Hi-Lo bacağının altında; blackjack sırtı ve krupiye bar tezgâhının (1000–1130, 435–535) içine giriyor. Ölçüm: tablo sprite içerik genişliği ~182–186 px @PPU128 × 1.38 = **1.96–2.0 wu = 2×2 elmasın tam genişliği**; rulet ve Hi-Lo sprite kutuları yatayda 0.44 wu (~46 px) kesişiyor. Masa üstü footprint merkezinin 1.12 wu üstüne çıkıyor (pivot y 0.444) → arka komşunun alanına giriyor. Krupiye masa merkezinin +0.62 wu arkasında (komşu footprint'e taşıyor); koltuk ofsetleri ±1.4 wu yanlara.
- **Kök neden:** `Simulation/GridValidator.cs:62-83` yalnız hücre çakışması (boşluk/servis şeridi yok) · `Simulation/BuildOccupancyMap.cs:41-60` · `UI/Build/ItemPlacementView.cs:119, 277-286` (ScaleSquareLarge 1.38 → tam footprint) · `Simulation/VenueCrowdPlanner.cs:186-194, 647-648` (koltuk/krupiye footprint dışı).
- **Öneri:** Oyun masaları ve bar/servis eşyaları arasında 1 hücre boşluk (veya koltuk tarafı serbest) kuralı + masa ölçeğini footprint'in ~%85–90'ına indir.
  **Kabul:** EditMode testi: geçerli sayılan hiçbir masa/bar çiftinin sprite AABB'si kesişmez; bitişik masa denemesi yeni neden kodu ("too_close") ile reddedilir.
- **Dosyalar:** `Simulation/GridValidator.cs`, `UI/Build/ItemPlacementView.cs` (ölçek + PlacementFeedback metni), yeni test.

### VEN-V-07 · Zemin: hücre başına konturlu/kalınlıklı karo → her yerde ızgara; uyumsuz malzemeler, eşik yok
- **Şiddet:** P1 · **Etiket:** [Kare][Asset][Kod]
- **Kanıt:** Karede ahşap zeminde her hücrede koyu elmas çizgi; ahşap (161,110,74) ↔ beton (152,159,167) ↔ kabuk dama (57,71,82) sert kesişim, eşik/süpürgelik yok. `rom_floor_wood_a.png` 1024×512: elmas 1007×~470 px (2.14:1, 2:1 değil) + koyu kontur + ~18 px kalınlık bandı; kenar/iç parlaklık 95/117 → ölçek 0.1262 ile hücre başına 0.463 wu yükseklik (hücre 0.5) → satırlar arası ~4 px boşluk/çizgi. `rom_floor_tile_a` 909×459 dama. Odalar yalnız tek tek SpriteRenderer (T1'de 146 adet), Tilemap yok; diorama taban kalınlığı yok (referans R-17'de var).
- **Kök neden:** `UI/Build/VenueRoomRenderer.cs:102-105, 444-471` (tek-hücre karo + sabit ölçek) · `Data/RoomTileSet.cs:45-56, 98-101` (T1: Paravan=beton, Tuvalet=dama, tint yok) · asset `Assets/_Project/Art/Generated/Items/rom_floor_*_a.png` (tam döşeme "slab" çizimi, tekrar eden karo değil) · `:130, :360` kabuk tinti.
- **Öneri:** Kenarsız, 2:1 dikişsiz karo seti (veya oda başına tek zemin sprite'ı/izometrik Tilemap), oda geçişlerinde eşik şeridi, dış kenarda diorama tabanı; ızgara yalnız Plan modunda overlay.
  **Kabul:** Gece karesinde hücre kenarı/iç parlaklık farkı ≤%5 ve her oda birleşiminde eşik görünür.
- **Dosyalar:** `docs/ART_REQUESTS.md` (yeni karo isteği), `UI/Build/VenueRoomRenderer.cs`, `Data/RoomTileSet.cs`.

### VEN-V-08 · Plan: imleç→hücre `Floor` ile → hücre alanının ~%75'inde yanlış hücre; footprint sol-üst köşeden
- **Şiddet:** P1 · **Etiket:** [Kod][Canlı]
- **Kanıt:** Canlı: (3,2) hücre elmasının içinden 240 örnek → `WorldToCell` yalnız **61/240 (%25)** doğru. Hücre merkezleri tamsayı ızgarada (`BuildIsometricGridMath.cs:35-40`) ama `WorldToCell` `Math.Floor` kullanıyor (`:102-108`); testler yalnız tam merkezleri deniyor (`Tests/EditMode/WP4/IsometricGridMathTests.cs:52-64`, `PlacementPlanTests.cs:185-193`). Hayalet footprint'i imleç hücresini sol-üst köşe kabul ediyor (`PlacementModeController.cs:1000-1005, 1443-1450`) → 2×2 masa imlecin altına/önüne kayıyor.
- **Kök neden:** `Simulation/BuildIsometricGridMath.cs:106-107` · `UI/Build/PlacementModeController.cs:175-179, 986`.
- **Öneri:** `Math.Floor(g + 0.5)` (yuvarlama) ve footprint'i imleç hücresine merkezle.
  **Kabul:** Test: hücre elmasının içindeki her örnek o hücreyi verir; imleç hücresi = hayalet merkezi = tıklama hücresi.
- **Dosyalar:** `Simulation/BuildIsometricGridMath.cs`, `UI/Build/PlacementModeController.cs`, `Tests/EditMode/WP4/IsometricGridMathTests.cs`, `PlacementPlanTests.cs`.

### VEN-V-09 · Plan: yalnız `Rooms[0]` (ana salon) düzenlenebiliyor — sahip olunan Bar/Ön Paravan hep boş
- **Şiddet:** P1 · **Etiket:** [Kod][Kare]
- **Kanıt:** Karede Bar (1300–1700, 600–870) ve Ön Paravan (310–770, 630–860) boş zemin; kayıtta bu odaların `Placements` listesi boş, tüm 8 eşya main_hall'da. Hayalet/tıklama hep `FirstRoom()` ve `ItemsRoot` (ana salon) orijini.
- **Kök neden:** `UI/Build/PlacementModeController.cs:1784-1789` (`venue.Rooms[0]`), `:995, 1021, 1217, 1355` · `UI/PlanPanelController.cs:1562` · ghost kökü `:1526-1528` ana salon orijini.
- **Öneri:** İmlecin altındaki sahip olunan odayı (layout oda kökleri) bul, hücreyi o odaya göre çevir, hayaleti o oda orijinine taşı.
  **Kabul:** EditMode testi: Bar odası hücresine düşen dünya noktasıyla `HandleCellClick` yerleşimi Bar odasına yazar.
- **Dosyalar:** `UI/Build/PlacementModeController.cs`, `UI/PlanPanelController.cs`, test.

### VEN-V-10 · Plan: seçim footprint hücresiyle → masa üstüne tıklayınca arkadaki eşya seçiliyor
- **Şiddet:** P2 · **Etiket:** [Kod]
- **Kanıt:** Masa sprite'ı footprint merkezinin 1.12 wu üstüne kadar çiziliyor (VEN-V-06 ölçümü); Plan'da seçim `FindPlacementAtCell(room, cellX, cellY)` ile (`PlacementModeController.cs:1310`) → masa yüzeyinin üst ~0.6 wu'luk kısmına tıklama arkadaki hücreye (ör. blackjack → bar_counter) düşüyor; VEN-V-08 kaymasıyla birleşiyor.
- **Kök neden:** `UI/Build/PlacementModeController.cs:1310-1314`; sprite collider'ı (`ItemPlacementView.cs:209-223`) Plan seçiminde kullanılmıyor.
- **Öneri:** Plan seçiminde önce sprite collider (en yüksek sortingOrder) isabeti, yoksa hücre.
  **Kabul:** Test: masa sprite merkezine düşen nokta o masayı seçer.
- **Dosyalar:** VEN-V-08 paketiyle aynı (`PlacementModeController.cs`).

### VEN-V-11 · Plan: geçersiz hover'da neden yok; hayalet "son geçerli hücre"de kalırken tık başka hücreye
- **Şiddet:** P2 · **Etiket:** [Kod]
- **Kanıt:** `UpdateGhostHint(bool valid)` `valid`'i yok sayıp hep "Click to place · R rotate · Esc cancel" yazıyor (`PlacementModeController.cs:1658-1667`); neden (overlap/out_of_bounds/power) yalnız tıktan sonra toast. İmleç oda dışındayken hayalet son oda hücresinde kalıyor (`:996-1006`) ama tık imleç hücresiyle değerlendiriliyor (`:1011, 1225-1239`) → yeşil hayalet + "Outside the room" toast'ı. HCI-07 ("Cannot place here toast'ının nedenini söylememesi").
- **Öneri:** Kırmızı hayalette ipucu pili neden metnini göstersin; tık her zaman görünen hayalet hücresini kullansın.
  **Kabul:** Geçersiz hover'da ipucu metni `PlacementFeedback.ForInvalidPlacement(reason)` ile aynı; tık hücresi = `_visualGhostX/Y`.
- **Dosyalar:** VEN-V-08 paketiyle aynı.

### VEN-V-12 · Açıklıklar: pencere sol duvarda aynalanmamış; Ön Paravan kapısı kendi duvarının arkasında; kapılar duvara gömülmüyor
- **Şiddet:** P2 · **Etiket:** [Kare][Kod][Canlı]
- **Kanıt:** Tüm açıklık sprite'ları (pencere/kapı/kasa/gizli) sağ (NE) duvar yönünde çizilmiş; pencere sol duvarda (cell (0,6)) ters eğimle duvardan dışarı taşıyor (445–545, 370–515). Canlı: T1 openings `FrontParavan:DoorL(2,9)`; kapı sırası `WallOrder(11)+2 = −894`, tek duvar parçası `WallOrder(12) = −886` → kapı gizli, yalnız kasa tepesi (≈392–450, 462–520) duvar üstünden görünüyor. Ana kapı (5,0) bar_counter (4–5,0) tarafından kapatılmış (1065–1165, 300–500 ↔ tezgâh 1000–1130, 435–535).
- **Kök neden:** `UI/Build/VenueRoomRenderer.cs:932-972` (`flipX = opening.Left` yok; sıra açıklık hücresi diag+2, duvar parçası merkez diag) · `Simulation/GridValidator.cs` kapı önü hücresini engellemiyor.
- **Öneri:** Sol duvar açıklıklarında flipX; açıklık sırası, kapsayan duvar parçasının üstünde; kapı önü hücresi yerleşime kapalı.
  **Kabul:** Test: her açıklığın sortingOrder'ı > kapsayan duvar parçası ve Left açıklıkta flipX=true.
- **Dosyalar:** `UI/Build/VenueRoomRenderer.cs` (VEN-V-05 paketiyle), `Simulation/GridValidator.cs` (kapı önü, VEN-V-06 paketiyle).

### VEN-V-13 · T1 "solid" (tamir edilmiş) duvar sanatı hâlâ hasarlı okunuyor
- **Şiddet:** P2 · **Etiket:** [Kare][Asset]
- **Kanıt:** Kayıt: main_hall `wall_repair, flooring` + mekân `electrical, plumbing` → `RenovationLevel=4` → StateSolid (`Data/RoomTileSet.cs:125-130`). Karede tüm duvarlarda soyulmuş sıva + açık tuğla. `rom_wall_left_t1_solid_a.png` / `rom_wall_right_t1_solid_a.png` de tuğla lekesi ve yırtık sıva içeriyor (damaged/painted/solid görsel farkı zayıf).
- **Kök neden:** Asset `Assets/_Project/Art/Generated/Items/rom_wall_{left,right}_t1_solid_a.png`.
- **Öneri:** T1 solid = temiz sıva + lambri; tadilat görünür ödül vermeli (ART revizyon paketi).
  **Kabul:** T1 solid sprite'ta açık tuğla/yırtık sıva yok; damaged↔solid yan yana karede ayırt edilir.
- **Dosyalar:** `docs/ART_REQUESTS.md` revizyon maddesi + 2 PNG (sanat üretimi kullanıcıda).

### VEN-V-14 · Işık/diorama: T1 ışık rig'i var ama karede okunmuyor; asılı lamba sprite'ı ve taban kalınlığı yok
- **Şiddet:** P2 · **Etiket:** [Kare][Kod]
- **Kanıt:** Venue.unity'de `TierLightRig` var (`Scenes/Venue.unity:4306-4321`, sceneKind=1, maxPointLights=8); çalışma anında T1 profili: global `FFF2DE` × 0.92, 3 ortam nokta ışığı `FFC45C` yoğunluk **0.34**, dış yarıçap 2.4, ekran-oranı çapaları (0.24/0.50/0.76, ~0.6) + fikstür ışıkları (masa TableGlow ×0.5 → ~0.17, bar BarGlow ×0.75) (`UI/Effects/TierLightRig.cs:116-136, 186-190, 231-246, 252-320`). Sahnedeki serileştirilmiş Light2D değeri (beyaz, i=1, `Venue.unity:4330`) çalışma anında profil tarafından ezilir. Karede ayırt edilebilir ışık havuzu/sıcak-soğuk kontrastı, asılı lamba/aplik sprite'ı yok; zemin kenarı arka plana düz kesiliyor. `ART_REQUESTS.md:24` "sıcak ampul havuzları (1. basamak)"; R-17 (`references/WhatsApp Image 2026-12-11 at 19.11.44 (6).jpeg`) asılı lambalar + diorama zemin kenarı.
- **Kök neden:** `UI/Effects/TierLightRig.cs:116-136` (T1 nokta yoğunluğu, global 0.92'ye karşı çok düşük; ışıklar fikstür sprite'ına bağlı değil, ekran oranına çapalı) · `UI/Build/VenueRoomRenderer.cs` taban kenarı çizmiyor.
- **Öneri:** T1 nokta ışıklarını görünür asılı lamba sprite'larına bağla, global'i düşürüp (~0.7) nokta yoğunluğunu artır (~0.8–1.0); dış zemin kenarına slab şeridi.
  **Kabul:** T1 gece karesinde ≥2 ışık havuzu, havuz merkezi ile köşe zemin parlaklık farkı ≥%20; görünür zemin kalınlığı.
- **Dosyalar:** `UI/Effects/TierLightRig.cs`, `docs/ART_REQUESTS.md` (lamba sprite'ı), `UI/Build/VenueRoomRenderer.cs` (slab; VEN-V-07 paketiyle).

### VEN-V-15 · OBJECTIVES kartı sabit 3 satır yüksekliğinde → tek hedefte büyük boşluk
- **Şiddet:** P2 · **Etiket:** [Kare][Kod]
- **Kanıt:** Kart (80–415, 180–345) ≈166 px; yalnız "Back Room Owner 1/1" satırı; ~72 px boş. Event Log `EventLogTop=300` sabit.
- **Kök neden:** `UI/HudLayout.cs:201-203` (`ObjectivesHeight(ObjectivesMaxRows)`), `Scripts/Editor/SceneBuilder.Hud.cs:196-200`; `UI/ObjectivesCardView.cs:142-151` satırı gizliyor ama kartı küçültmüyor; `HudLayout.cs:102`.
- **Öneri:** Kart yüksekliği aktif satır sayısına göre; Event Log kartın altına 12 px boşlukla otursun.
  **Kabul:** 1 aktif hedefte kart yüksekliği = `ObjectivesHeight(1)` ve Event Log üstü = kart altı + 12 px.
- **Dosyalar:** `UI/HudLayout.cs`, `UI/ObjectivesCardView.cs`, `Scripts/Editor/SceneBuilder.Hud.cs`, ilgili HUD testi.

### VEN-V-16 · Müşteri giriş/çıkış noktası duvarların dışında sabit; çizili kapıyla tutarsız
- **Şiddet:** P2 · **Etiket:** [Kod] (hareket kapsamına komşu)
- **Kanıt:** `UI/Build/VenueCrowdController.cs:256` kapıyı `DoorOffset (−3.4, 0.7)` sabitinden alıyor → ekranda ≈(477,321), ana salon sol duvarının dışı (ızgara (−4.8,−2)); planlayıcıdaki `EntryPoint`/`EntranceWorldPosition` (`VenueCrowdPlanner.cs:286-295`, `VenueLayoutDefaults.cs:440-451`, ön kenar (5,7)) kullanılmıyor; çizili ana kapı ise arka sağ duvarda (5,0). Müşteriler duvarın içinden geçerek geliyor/gidiyor.
- **Öneri:** Giriş/çıkış tek kaynaktan: çizili ana kapı hücresi.
  **Kabul:** Test: müşteri spawn/çıkış noktası `BuildOpenings` ana kapı hücresine ≤0.3 wu.
- **Dosyalar:** `UI/Build/VenueCrowdController.cs`, `Simulation/VenueCrowdPlanner.cs`, test.

### VEN-V-17 · "LICENSED" rozeti sanat kararına aykırı
- **Şiddet:** P2 · **Etiket:** [Kare][Kod]
- **Kanıt:** Sol üst "LICENSED · TIER 1 · HARBOR" (75–290, 75–160). `docs/ART_REQUESTS.md:24`: "LICENSED rozetleri (mekân hep yasadışıdır) kopyalanmaz".
- **Kök neden:** `Scripts/Editor/SceneBuilder.Hud.cs:145` sabit metin.
- **Öneri:** Ürün kararı gerekli (ör. "BACK ROOM · TIER 1"); karar sonrası metin değişir.
  **Kabul:** HUD'da "LICENSED" metni yok.
- **Dosyalar:** `Scripts/Editor/SceneBuilder.Hud.cs`, sahneler (yeniden üretim).

### VEN-V-18 · Wardrobe/Staff düğmeleri sahnenin üstünde yüzüyor (araç çubuğundan kopuk)
- **Şiddet:** P3 · **Etiket:** [Kare][Kod]
- **Kanıt:** (80–435, 830–875); alt araç çubuğu (75–450, 1055–1105); Paravan zemin kenarına ~37 px.
- **Kök neden:** `UI/HudLayout.cs:316-337` (`SideChromeBottom = 256`; VenueSideChrome bu tek kaynaktan yerleşir).
- **Öneri:** Yan düğmeleri alt araç çubuğu grubuna taşı veya sol kolon kartlarının altına hizala.
  **Kabul:** Düğmeler araç çubuğuyla aynı hizada/grupta; sahne zemini ile ≥48 px boşluk.
- **Dosyalar:** `UI/HudLayout.cs`, `UI/VenueChromeVisibility.cs` (VenueSideChrome), `UI/Build/PlacementModeController.cs:715-716` aynı rect'leri okuyor (VEN-V-15 paketine eklenebilir).

### VEN-V-19 · Aynı diyagoneldeki eşyalar eşit sortingOrder → belirsiz çizim sırası
- **Şiddet:** P3 · **Etiket:** [Kod]
- **Kanıt:** Kayıt: slot_machine (0,2) ve steel_safe (1,1) → ikisi de `GetSortingOrder=20` (`BuildIsometricGridMath.cs:114-128`); 1 wu genişlikli sprite'lar komşu olduğunda sıra Unity'ye kalıyor (bu karede çakışma yok).
- **Öneri:** Eşitlikte `x−y` (ekranda sağdaki önde) ile ikincil kırıcı.
  **Kabul:** Test: farklı hücrelerdeki iki eşyanın sırası asla eşit değil.
- **Dosyalar:** `Simulation/BuildIsometricGridMath.cs` (VEN-V-05 paketiyle).

---

## Fix paketleri (bağımsız, paket başı ≤5 dosya, tek kabul kriteri)

Öncelik sırası yukarıdan aşağı. **Aynı dosyaya dokunan paketler sırayla** (paralel değil): B→C→G (`VenueRoomRenderer.cs`), E→F (`PlacementModeController.cs`), A→J (`VenueCrowdController.cs`), D↔C (`GridValidator.cs` kapı önü).

| Paket | Bulgular | Dosyalar | Tek kabul kriteri |
|---|---|---|---|
| **FP-A** (P0) Kalabalık sprite bağlama | VEN-V-01 | `Scenes/Venue.unity` (SceneBuilder ile), `UI/Build/VenueCrowdController.cs`, yeni EditMode testi | Tüm `VenueCrowdPlanner` havuz anahtarları sahnede çözülür; Play'de placeholder renderer = 0 |
| **FP-B** (P0) Oda yerleşimi + duvar planı | VEN-V-02, 03, 04 | `Simulation/VenueLayoutDefaults.cs`, `Simulation/VenueWallPlanner.cs`, `UI/Build/VenueRoomRenderer.cs` (kabuk duvarı), `Tests/EditMode/RP1/VenueWallPlanTests.cs` | T1–T3: her duvar run'ı dış silüette, dış NW/NE kenarda duvarsız hücre yok, sahipsiz oda duvar sprite'ı 0 |
| **FP-C** (P1) Derinlik sıralaması + açıklıklar | VEN-V-05, 12, 19 | `UI/Build/VenueRoomRenderer.cs`, `Simulation/VenueCrowdPlanner.cs` (VenueSorting), `Simulation/BuildIsometricGridMath.cs`, yeni test | Duvar parçası sırası < odadaki her kişi/eşya sırası < açıklık sırası değil (açıklık > kapsayan duvar), Left açıklık flipX |
| **FP-D** (P1) Masa aralığı + ölçek | VEN-V-06 (+12 kapı önü) | `Simulation/GridValidator.cs`, `UI/Build/ItemPlacementView.cs`, yeni test | Geçerli hiçbir masa/bar çiftinin sprite AABB'si kesişmez |
| **FP-E** (P1) Plan imleç doğruluğu + seçim + geri bildirim | VEN-V-08, 10, 11 | `Simulation/BuildIsometricGridMath.cs`, `UI/Build/PlacementModeController.cs`, `Tests/EditMode/WP4/IsometricGridMathTests.cs`, `PlacementPlanTests.cs` | İmleç hücresi = hayalet hücresi = tık hücresi (elmas içi tüm örneklerde) |
| **FP-F** (P1) Çok odalı yerleştirme | VEN-V-09 | `UI/Build/PlacementModeController.cs`, `UI/PlanPanelController.cs`, test | Bar odasındaki hücreye tık, yerleşimi Bar odasına yazar |
| **FP-G** (P1) Zemin malzemesi + taban | VEN-V-07 (+14 slab) | `docs/ART_REQUESTS.md`, `UI/Build/VenueRoomRenderer.cs`, `Data/RoomTileSet.cs` | Gece karesinde hücre kenarı/iç parlaklık farkı ≤%5, oda birleşimlerinde eşik |
| **FP-I** (P2) HUD sol kolon | VEN-V-15, 18 | `UI/HudLayout.cs`, `UI/ObjectivesCardView.cs`, `Scripts/Editor/SceneBuilder.Hud.cs`, `UI/VenueChromeVisibility.cs` | Kart yüksekliği = `ObjectivesHeight(aktif satır)`; altındaki öğeler 12 px aralıkla dizilir |
| **FP-J** (P2) Müşteri giriş kapısı | VEN-V-16 | `UI/Build/VenueCrowdController.cs`, `Simulation/VenueCrowdPlanner.cs`, test | Spawn/çıkış = çizili ana kapı hücresi (≤0.3 wu) |
| **FP-H** (P2) Işık + T1 solid duvar sanatı | VEN-V-13, 14 | `UI/Effects/TierLightRig.cs`, `docs/ART_REQUESTS.md` (+2 duvar PNG + lamba sprite'ı, üretim kullanıcıda), ilgili ışık testi | T1 gece karesinde ≥2 sıcak ışık havuzu (≥%20 parlaklık farkı) ve tuğlasız solid duvar |
| **FP-K** (P2, ürün kararı) LICENSED rozeti | VEN-V-17 | `Scripts/Editor/SceneBuilder.Hud.cs`, sahneler | HUD'da "LICENSED" yok (önce kullanıcı kararı) |

Not: Fix ajanı "görsel doğrulandı" diyemez; her paket sonrası ayrı QA ajanı yeni 1920×1080 kare (mekân gecesi + Plan modu hayalet/geçersiz/R) ile doğrular.

## Doğrulanamayanlar

- **Plan modu kareleri yok:** hayalet önizleme, R döndürme, kırmızı/yeşil geri bildirim ve imleç kayması yalnız koddan + statik `WorldToCell` örneklemesinden doğrulandı; gerçek Plan karesi çekilmedi (Play/sahne değişikliği kapsam dışı). `docs/media/screenshots/05_plan_paneli.jpg` 12-15 tarihli eski yerleşimi gösteriyor, kanıt olarak kullanılmadı.
- **Karedeki üç placeholder'ın birebir anahtarı:** canlı durum okunmadı; tint değerleri + eksik anahtar listesi + konum (Bar arka kenarı = ambient barmen; Paravan/ana salon = ambient misafir) ile çıkarım. Krupiye havuzundaki %75 placeholder riski bu karede gözlenmedi (karede krupiye placeholder'ı yok).
- **Işık havuzu ölçümü:** VEN-V-14'teki "havuz okunmuyor" yargısı görsel ve kod değerlerine dayanıyor; karede piksel bazlı parlaklık gradyanı ölçülmedi (eşya/karakterler ölçümü karıştırıyor). Rig'in o karede kaç nokta ışık kurduğu canlı okunmadı.
- **Önerilen T1 oda koordinatları** (Bar (10,0), Tuvalet (10,5), Paravan (0,8)) yalnız duvar planı simülasyonuyla denendi; kamera çerçevesi, müşteri yolları ve olay/oda testleri üzerindeki etkisi fix paketinde doğrulanmalı.
- **Kabuk odaların görünür olması** bir tasarım kararı mı (DECISIONS'ta açık madde bulunamadı) — FP-B öncesi kısa ürün onayı önerilir.
- Çalışma ağacındaki 198 adet `.png.meta` değişikliği (nPOTScale/textureCompression, Editor yeniden içe aktarması) bu bulgulara etki etmiyor gibi görünüyor ama build'in o ayarlarla mı alındığı doğrulanmadı.

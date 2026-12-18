# VENUE_FLOW_REVIEW_r1 — Mekân gecesi: hareket, gece açılışı, mini oyun

- **Dal / commit:** `fix/mekan-gorsel-hareket` @ `d17993c`
- **Tür:** Yalnız bulgu (QA). Kod, asset, prefab ve sahne değişmedi. Unity Editor sürülmedi, exe çalıştırılmadı, build alınmadı.
- **Kapsam:** Kullanıcının "berbatın ötesinde" dediği üç alan:
  1. **Hareket:** müşteri ve personel yürümesi, oturma, yol, animasyon.
  2. **Gece açılışı:** Open Night, gece akışı, hız.
  3. **Mini oyun:** mekânda masaya tıklayıp oynama.
- **Kanıt kaynağı:** kullanıcı karesi `references/out/onizleme/kullanici_r1/mekan_gecesi_kullanici.png` (2000×1144; HUD'da Night 6, 3x, "9s" kaldı) ve kod okuması.
- **Kare kırpmaları:** `C:\Users\ahmet\AppData\Local\Temp\claude\s\541293095009\scratchpad\crops\` (geçici klasör).
- **Standart:** `docs/qa/GAME_FEEL_PX_STANDARD.md`. Kanıt etiketleri:
  - `[Kare]` görselde ölçüldü.
  - `[Kod]` kod satırından çıkarıldı.
  - `[Canlı]` oynatarak doğrulanması gerekiyor.
- **Önceki rapor bağlantıları** (burada tekrarlanmadı, yalnız atıf yapıldı):
  - `GAME_FEEL_REVIEW_r18.md`: PX18-01, PX18-04, PX18-06, PX18-07.
  - `HCI_REVIEW_r18.md`: HCI-C-07.

## Okunan referanslar

- Skill `craft-game-floors`: `references/character-motion.md`, `references/playable-loop.md`, `references/game-feel.md`.
- Skill `unity-csharp-scripting` SKILL.md: lifecycle, GC uyarısı, `?.` tuzağı.
- `Library/PackageCache/com.unity.inputsystem@c9ac0c56aede/Documentation~/detect-clicks-on-gameobjects.md:36`: `OnMouseDown`, Unity 6.4+ sürümünde Input System ile çalışıyor.
- Proje dokümanları: `docs/MASTER.md:246` ("yol bulma gerekmez"), `docs/DECISIONS.md` (D-08, D-19, D-25), `docs/agents/systems_game_designer.md`.

## Dosya kısaltmaları

| Kısaltma | Yol |
|---|---|
| VCC | `Assets/_Project/Scripts/UI/Build/VenueCrowdController.cs` |
| CV | `Assets/_Project/Scripts/UI/Build/CustomerView.cs` |
| SV | `Assets/_Project/Scripts/UI/Build/StaffView.cs` |
| CL | `Assets/_Project/Scripts/UI/Effects/CrowdLife.cs` |
| VCP | `Assets/_Project/Scripts/Simulation/VenueCrowdPlanner.cs` |
| VLD | `Assets/_Project/Scripts/Simulation/VenueLayoutDefaults.cs` |
| VWP | `Assets/_Project/Scripts/Simulation/VenueWallPlanner.cs` |
| VRR | `Assets/_Project/Scripts/UI/Build/VenueRoomRenderer.cs` |
| NF | `Assets/_Project/Scripts/Simulation/NightFlow.cs` |
| NC | `Assets/_Project/Scripts/Managers/NightController.cs` |
| NS | `Assets/_Project/Scripts/Simulation/NightSimulator.cs` |
| HUD | `Assets/_Project/Scripts/UI/HudController.cs` |
| PPC | `Assets/_Project/Scripts/UI/PlanPanelController.cs` |
| PMC | `Assets/_Project/Scripts/UI/Build/PlacementModeController.cs` |
| SBV | `Assets/_Project/Scripts/UI/Build/VenueStatusBalloonView.cs` |
| VNF | `Assets/_Project/Scripts/UI/Effects/VenueNightFx.cs` |
| AM | `Assets/_Project/Scripts/Managers/AudioManager.cs` |
| TUT | `Assets/_Project/Scripts/UI/Tutorial/TutorialController.cs` |
| IPV | `Assets/_Project/Scripts/UI/Build/ItemPlacementView.cs` |
| MGH | `Assets/_Project/Scripts/UI/MiniGamePlayerHost.cs` |
| MVP | `Assets/_Project/Scripts/MiniGames/MiniGameVisualPlanner.cs` |
| VMV | `Assets/_Project/Scripts/UI/MiniGames/VisualMiniGameViews.cs` |
| MSB | `Assets/_Project/Scripts/MiniGames/MiniGameSessionBase.cs` |

## Floor skoru (özet)

- **character-motion floor: 0–1 / 5.**
  - Yürüyen karakter sabit pozla kayıyor. Floor'un tanımıyla "chess piece".
  - Gait bob, uzuv salınımı, eğilme ve settle yok.
  - Oturan müşterinin bob'u iptal oluyor (VEN-M-14).
  - Dekoratif kalabalık tamamen donuk.
- **game-feel ("100 ms'de görünür ve duyulur cevap") ihlalleri:**
  - Open Night tıklaması: ses, afiş ve ışık değişimi yok.
  - Host dışı masa tıklaması: hiçbir cevap yok.
  - Mini oyunda kayıp: ses yok.
  - Rulet kazancı: efekt yok.
  - Gece sonu: geçişsiz.
- **playable-loop:** Gece akışının iki sahibi var. NightFlow faz makinesi ile VenueCrowdController'ın kendi `_nightActive` bayrağı birbirinden sapıyor (VEN-M-03).

## Özet tablo

| ID | Şiddet | Alan | Başlık |
|---|---|---|---|
| VEN-M-01 | P0 | Hareket | Dekoratif kalabalık donuk, duvara yapışık, ışınlanıyor ve Plan fazında da dolu |
| VEN-M-02 | P0 | Hareket | Müşteri duvarın üstündeki boşlukta doğuyor, duvar ve masaların içinden düz çizgiyle yürüyor |
| VEN-M-03 | P0 | Gece açılışı | Karar kartı geceyi bitmiş sayıyor: personel silinip yeniden çıkıyor, müşteriler çıkıp yeniden giriyor |
| VEN-M-04 | P1 | Hareket | Yürüyüş animasyonu yok, karakterler kayıyor |
| VEN-M-05 | P1 | Hareket | Yürüyen müşteri hedef koltuğun derinliğiyle çiziliyor |
| VEN-M-06 | P1 | Hareket | Oturunca kimlik değişiyor (başka bir kişinin sprite'ı) |
| VEN-M-07 | P1 | Hareket | Personel statik, anında belirip kayboluyor, servis döngüsü yok |
| VEN-M-08 | P1 | Gece açılışı | Açılış anı yok: ses, afiş, ışık ve kalabalık değişimi yok |
| VEN-M-09 | P1 | Gece açılışı | Varış zamanlaması mekânı hiç kalabalıklaştırmıyor |
| VEN-M-10 | P1 | Gece açılışı | Krupiyesiz masalarla gece açılabiliyor; uyarı 9 px'lik amber nokta; görünür müşteri tavanı düşüyor |
| VEN-M-11 | P1 | Gece açılışı | Gece içi para akışı görünmüyor; +$ balonları sahte |
| VEN-M-12 | P1 | Mini oyun | Host'un açamadığı oyun türlerine tıklamak sessiz kalıyor |
| VEN-M-13 | P1 | Mini oyun | El ortasında Close, eli sonuçlandırmadan siliyor |
| VEN-M-14 | P2 | Hareket | Oturan müşterinin nefes/bob animasyonu her karede iptal oluyor |
| VEN-M-15 | P2 | Hareket | Kapıda yığılma; koltuk 0 ve 5 üst üste; dekoratif figürler koltuk ve kapıyı yok sayıyor |
| VEN-M-16 | P2 | Hareket | Tepki pozları rastgele ve gece boyu sabit |
| VEN-M-17 | P2 | Gece açılışı | 2x/3x dünyayı hızlandırmıyor; sayaç sim saniyesi gösteriyor; hız her gece sıfırlanıyor |
| VEN-M-18 | P2 | Gece açılışı | Pause dünyayı durdurmuyor |
| VEN-M-19 | P2 | Gece açılışı | Gece sonu ani: rapor aynı karede açılıyor, personel yok oluyor, sahne sert yükleniyor |
| VEN-M-20 | P2 | Gece açılışı | Kavga gibi olayların sahnede karşılığı yok |
| VEN-M-21 | P2 | Mini oyun | Pencere giriş/çıkış sürekliliği yok; kayıpta ses yok; rulette kazanç efekti yok |
| VEN-M-22 | P2 | Mini oyun | Masalarda hover yok; tutorial "misafire dokun" diyor ama misafir tıklanamıyor |
| VEN-M-23 | P2 | Hareket | Her karede plan kuruluyor ve liste ayrılıyor (GC) |
| VEN-M-24 | P3 | Mini oyun | OnMouseDown UI arkasından ve üst üste binen collider'lardan tetikleniyor |
| VEN-M-25 | P3 | Hareket | Karakterlerin yalnız önden sprite'ı var; oturma yönü yaklaşma yönünden bağımsız |

**Sayım:** P0 = 3 · P1 = 10 · P2 = 10 · P3 = 2 · toplam 25.

---

## Hareket

### VEN-M-01 — Dekoratif kalabalık donuk, duvara yapışık, ışınlanıyor ve Plan fazında da dolu
- **Alan:** Hareket · **Şiddet:** P0 · **Etiket:** [Kare] [Kod]
- **Kanıt:**
  - [Kare] Hiçbir masada oturan müşteri yok. Görünen figürlerin çoğu duvar diplerinde ayakta duruyor:
    - (1150,430) beyaz gömlekli figür, ana kapının önünde, NE duvara yapışık.
    - (1235,530) gözlüklü güvenlik, duvar dibinde.
    - (1615,680) garson, sağ odada duvar dibinde.
    - (560–590, 470–520) bir figürün üst gövdesi duvar tarafından kesiliyor; yalnız bacakları görünüyor.
  - [Kod] VCC 141–175 `RebuildAmbient`:
    - Dekoratif figürlere `CrowdIdleBob` ve `CrowdWinBalloon` eklenmiyor (gerçek müşteride 247, personelde 304 ekleniyor).
    - 170 `view.Configure(100000+i, …, pos, pos, …)`: kapı ve hedef aynı nokta, yani figür hiç yürümüyor.
  - [Kod] VCC 123–139 `SyncAmbient`: sayı değişince tüm dekoratif figürler silinip yeniden kuruluyor.
  - [Kod] VCP 800–832 `AmbientCountFor = hedef − gerçek müşteri − gerçek personel`. Her müşteri varışında sayı değişiyor ve figürler yeniden kuruluyor.
  - [Kod] VCP 906–909: Security rolü yalnız `count >= 6` iken ekleniyor. Bu eşik aşıldığında indeks kayıyor ve tüm misafirlerin hücresi ve sprite'ı değişiyor (ışınlanma).
  - [Kod] VCP 962–991 `PickAmbientCell`, 976–979: kenar hücreler önce seçiliyor (kenar 0 puan, iç hücre 100000 puan). Personel için `preferBackEdge` y==0.
  - [Kod] VCC 107–109: dekoratif kalabalık Plan fazında da görünüyor. Bu yüzden Open Night'ta kalabalık farkı oluşmuyor (bkz. VEN-M-08).
- **Kök neden:** VCC 123–175 ile VCP 800–832, 906–909 ve 962–991 birlikte. Dekoratif kalabalık "gerçek kalabalığın eksiğini dolduran sayı" olarak tasarlanmış. Konumları sayıya bağlı hash'ten türetiliyor ve hücre seçimi kenarı ödüllendiriyor.
- **Önerilen düzeltme:** Dekoratif figürlere gece boyu sabit kimlik ve hücre ver (hash'e sayıyı değil slot indeksini koy). Kenar ödülünü kaldırıp duvar, kapı ve oyun koltuklarından en az 1 hücre uzak iç hücreleri seç. Idle canlılık (bob + bakış dönüşü) ekle; Plan fazında sayıyı düşür.
- **Kabul kriteri:**
  - Bir gece boyunca hiçbir dekoratif figür konum veya sprite değiştirmeden yeniden doğmuyor.
  - Hiçbir figürün ayak noktası duvar hücresinde veya kapı hücresinin 1 hücre yakınında değil.
  - Plan fazındaki dekoratif sayı, Open fazındakinin en fazla yarısı.
- **Dokunulacak dosyalar:** VCP, VCC, (CL)

### VEN-M-02 — Müşteri duvarın üstündeki boşlukta doğuyor, duvar ve masaların içinden düz çizgiyle yürüyor
- **Alan:** Hareket · **Şiddet:** P0 · **Etiket:** [Kod] [Canlı]
- **Kanıt:**
  - [Kod] VCC 256: `door = origin + new Vector3(VenueCrowdPlanner.DoorOffsetX, DoorOffsetY, 0f)`. Değerler VCP 183–184'te sabit: (−3.4, 0.7).
  - [Kod] Geometri hesabı:
    - Spawn noktası ızgarada ≈ (−4.8, 2.0) hücresine düşüyor; NW duvarının dışında.
    - O x değerinde duvar tabanı y = −1.45, duvar tepesi y = 0.5 (VLD 193 `WallHeightWorld = 1.9`).
    - Spawn noktasının ayak y'si 0.7, yani duvar tepesinin 0.2 wu üstünde, boşlukta.
  - [Kod] Ortada birbirinden bağımsız **üç ayrı kapı** var:
    1. Render edilen ana kapı: VWP 146–151, NE duvarının orta hücresi (5,0), dünya ≈ (2.75, 0.125).
    2. Planner girişi: VCP 286–295 `EntryPoint` ve VLD 440–451 `EntranceWorldPosition`, Tier1 için (−1.0, −3.0). VCP 212–217 `plan.DoorX/DoorY` değerini hesaplıyor ama VCC bunu kullanmıyor.
    3. VCC 256'daki sabit spawn noktası.
  - [Kod] CV 9–10 yorumu: "Yol bulma yoktur: kapı konumundan koltuğa düz tween". CV 119: `MoveTowards` ile düz çizgi.
  - [Kod] CV 95 `transform.position = doorPosition + CharacterLift()`: müşteri kapıda pop-in ile beliriyor, fade yok.
- **Kök neden:** VCC 256 ve VCP 183–184, render edilen kapıyı (VWP 146–151) ve planner girişini (VCP 286–295) yok sayıyor. CV 112–148 engellerden kaçınmadan doğrusal hareket ediyor.
- **Önerilen düzeltme:** Tek bir kapı kaynağı tanımla: VWP'deki render edilen kapı hücresi; planner ve controller ikisi de bunu kullansın. Müşteriyi kapı eşiğinde fade-in ile doğur. Kapı → koridor → koltuk önü şeklinde ızgara hücreleri üzerinden 2–4 noktalı bir rota (masa footprint'lerini atlayan basit L/izometrik rota) ile yürüt.
- **Kabul kriteri:**
  - Tier1/2/3 düzenlerinde, her müşterinin doğum noktası render edilen kapı hücresinin 0.5 wu yakınında.
  - Rota üzerindeki hiçbir ara nokta duvar hücresinde veya bir item footprint'inde değil (EditMode testiyle).
- **Dokunulacak dosyalar:** VCP, VCC, CV, VLD (VWP yalnız okunur)
- **[Canlı] doğrulama gerekli:** Duvar içinden geçişin oyunda nasıl göründüğü.

### VEN-M-04 — Yürüyüş animasyonu yok, karakterler kayıyor
- **Alan:** Hareket · **Şiddet:** P1 · **Etiket:** [Kod]
- **Kanıt:**
  - CV 146–147: yalnız `flipX` ve doğrusal konum değişiyor.
  - CV 18 `moveSpeed = 1.9f`.
  - Yürüyüş kare dizisi yok; tüm `chr_*` sprite'ları tek poz (D-25: sprite'lar 2 yönlü).
  - character-motion floor'u: "translates in fixed pose reads as chess piece".
- **Kök neden:** CV 112–148. Hareket sırasında prosedürel yürüyüş (adım bob'u, gövde eğimi, squash) yok.
- **Önerilen düzeltme:** CV'ye hıza bağlı prosedürel yürüyüş ekle. Örnek değerler:
  - Adım frekansı ≈ 2.2 Hz.
  - Dikey bob ≈ 0.035 wu.
  - Hareket yönüne ±4° eğim.
  - Durunca 0.15 sn settle (hafif squash).
- **Kabul kriteri:**
  - Hareket eden her CustomerView'ın sprite local-y değeri yürürken periyodik değişiyor (genlik ≥ 0.025 wu).
  - Hedefe varınca 0.2 sn içinde sıfıra iniyor, ani kesilme yok.
- **Dokunulacak dosyalar:** CV, CL

### VEN-M-05 — Yürüyen müşteri hedef koltuğun derinliğiyle çiziliyor
- **Alan:** Hareket · **Şiddet:** P1 · **Etiket:** [Kod] [Canlı]
- **Kanıt:**
  - VCC 258: sorting = koltuğun sorting order'ı.
  - VCP 276: `SortingOrder` koltuğa göre hesaplanıyor.
  - Yürüyüş boyunca order sabit kalıyor; izometrik formül (`BuildIsometricGridMath.cs` 25–129, `SortingOrderPerDiagonal` = 10) anlık konuma göre yeniden hesaplanmıyor.
- **Kök neden:** VCC 258 ve CV Update içinde dinamik sorting yok.
- **Önerilen düzeltme:** CV LateUpdate'te, yürürken sorting order'ı anlık ayak konumunun diyagonaline göre `VenueSorting.PersonOrder` ile her karede güncelle; oturunca koltuk değerine geç.
- **Kabul kriteri:**
  - Masanın arkasından geçen müşteri masanın arkasında, önünden geçen önünde çiziliyor.
  - Test: kapıdan koltuğa olan rotada order, diyagonalle monoton değişiyor.
- **Dokunulacak dosyalar:** CV, VCC

### VEN-M-06 — Oturunca kimlik değişiyor (başka bir kişinin sprite'ı)
- **Alan:** Hareket · **Şiddet:** P1 · **Etiket:** [Kod]
- **Kanıt:**
  - VCP 268–270: arşetipin yürüme sprite'ı ile oturma sprite'ı bağımsız seçiliyor.
  - VCP 470–475: `PickSeatedSpriteKey` arşetipten bağımsız.
  - CV 152–162 `ApplySeatedSprite`: oturunca sprite'ı tamamen değiştiriyor.
- **Kök neden:** VCP 470–475. Oturma sprite'ı yürüyen kişinin arşetip ailesinden seçilmiyor.
- **Önerilen düzeltme:** Oturma pozunu yürüyen arşetipin kendi seated/varyant ailesinden seç. Aile yoksa yürüme sprite'ını koru ve yalnız y-ofseti ile "oturma" çöküşü uygula.
- **Kabul kriteri:** Her müşteri için yürüme ve oturma sprite anahtarları aynı arşetip önekini taşıyor (EditMode testi, tüm arşetipler).
- **Dokunulacak dosyalar:** VCP, CV

### VEN-M-07 — Personel statik, anında belirip kayboluyor, servis döngüsü yok
- **Alan:** Hareket · **Şiddet:** P1 · **Etiket:** [Kare] [Kod]
- **Kanıt:**
  - [Kare] Garson (1615,680) ve güvenlik (1235,530) duvar dibinde sabit duruyor.
  - [Kod] SV (89 satır): Update yok, konum statik.
  - [Kod] VCC 196 `SpawnStaff` anında belirtiyor; VCC 206 `ClearStaff` anında yok ediyor.
  - [Kod] VCP 723: garson bir çapa noktasına sabitlenmiş; servis rotası yok.
- **Kök neden:** SV'de davranış yok. VCC 188–216 personeli gece başında anında yaratıp gece sonunda anında siliyor.
- **Önerilen düzeltme:**
  - Garsona bar ↔ dolu masa arasında 8–12 sn'lik servis döngüsü ver.
  - Güvenliğe kapı çevresinde 2 noktalı devriye ver.
  - Krupiyelere idle "deal" hareketi ekle.
  - Tüm personel kapıdan girsin/çıksın ya da 0.25 sn fade ile belirip kaybolsun.
- **Kabul kriteri:** Open fazında 30 sn içinde garson en az 2 farklı hedefe yürüyor; personel belirirken/kaybolurken alfa 0→1 / 1→0 geçişi ≥ 0.2 sn.
- **Dokunulacak dosyalar:** SV, VCC, VCP

### VEN-M-14 — Oturan müşterinin nefes/bob animasyonu her karede iptal oluyor
- **Alan:** Hareket · **Şiddet:** P2 · **Etiket:** [Kod]
- **Kanıt:**
  - CL 112–131 `CrowdIdleBob.LateUpdate`, 118–124: bob konuma delta olarak ekleniyor.
  - CV 120–122: hedefe yakınsa `transform.position = goal` ile her karede konumu sabitliyor ve bir önceki karenin bob delta'sını siliyor.
  - Ekrandaki etkin genlik ≈ 0.1 px; yalnız sway çalışıyor. Personelde (CV yok) bob çalışıyor.
- **Kök neden:** CV 120–122 ile CL 118–124 aynı transform'a yazıyor.
- **Önerilen düzeltme:** Bob'u parent transform'a değil, görsel child'a (sprite transform) local-offset olarak uygula, ya da CV'nin oturmuşken goal'a yeniden yazmasını durdur.
- **Kabul kriteri:** Oturan müşterinin sprite local-y genliği ≥ 0.02 wu ve periyodik (EditMode/PlayMode testi).
- **Dokunulacak dosyalar:** CV, CL

### VEN-M-15 — Kapıda yığılma; koltuk 0 ve 5 üst üste; dekoratif figürler koltuk ve kapıyı yok sayıyor
- **Alan:** Hareket · **Şiddet:** P2 · **Etiket:** [Kod] [Canlı]
- **Kanıt:**
  - VCC 256: tüm müşteriler aynı noktadan doğuyor ve dilim sınırında toplu geliyor (NS 548–562). Sonuç: aynı noktada üst üste sprite yığını.
  - VCP 186–194: koltuk 0 (0, −0.62) ile koltuk 5 (0, −0.98) aynı x'te. Ölçek 0.85 + 0.2·span; rulet/craps (kapasite 6) masasında iki müşteri dikeyde üst üste biniyor.
  - VCP 962–991: dekoratif hücre seçimi oyun koltuklarını ve kapı hücresini dışlamıyor.
- **Kök neden:** VCC 256 (tek nokta + jitter yok), VCP 186–194 (koltuk tablosu), VCP 962–991 (rezervasyon yok).
- **Önerilen düzeltme:**
  - Doğumları 0.4–0.8 sn aralıkla sıraya koy, kapı eşiğinde ±0.15 wu yanal jitter ver.
  - 6 kişilik masada koltuk 5'i yan konuma taşı.
  - Dekoratif hücre seçiminde koltuk ve kapı hücrelerini rezerve et.
- **Kabul kriteri:**
  - Aynı kare içinde iki müşterinin doğum noktaları arasında ≥ 0.15 wu mesafe var.
  - Herhangi iki koltuk ofseti arasında ≥ 0.25 wu mesafe var.
  - Hiçbir dekoratif figür koltuk veya kapı hücresinde değil.
- **Dokunulacak dosyalar:** VCC, VCP

### VEN-M-16 — Tepki pozları rastgele ve gece boyu sabit
- **Alan:** Hareket · **Şiddet:** P2 · **Etiket:** [Kod]
- **Kanıt:**
  - VCP 530–539: krupiye havuzunda cheer/sad/deal pozları var; VCP 558–574 hash ile seçiliyor. Yani bütün gece üzgün kalan krupiye mümkün.
  - VCP 773–786: misafir havuzunda react_win/lose/cheer/sad pozları var, statik seçiliyor.
  - CL 153 `Amounts = {5,10,15,20,25,50}`: tepki olayla tetiklenmiyor.
- **Kök neden:** VCP 558–574 ve 773–786. Duygu pozu bir oyun olayına değil kimlik hash'ine bağlı.
- **Önerilen düzeltme:** Varsayılan pozu nötr yap. Win/lose pozlarını yalnız simülasyon kayıtlarına (NS 564–586 ApplyRecord) bağlı 1.5–2 sn'lik geçici tepki olarak göster.
- **Kabul kriteri:** Kayıt yokken hiçbir karakter react/cheer/sad pozunda değil; bir kazanç kaydından sonra 2 sn içinde ilgili masadaki bir müşteri win pozuna geçip geri dönüyor.
- **Dokunulacak dosyalar:** VCP, CL, VCC

### VEN-M-23 — Her karede plan kuruluyor ve liste ayrılıyor (GC)
- **Alan:** Hareket · **Şiddet:** P2 · **Etiket:** [Kod] [Canlı]
- **Kanıt:**
  - VCC 102–106: `SyncCustomers` her karede çalışıyor; içinde VCC 229 `VenueCrowdPlanner.BuildPlan` çağrılıyor (yeni plan ve listeler).
  - VCC 270–286 `PruneArrivedCustomers`: her karede yeni `List` ayırıyor.
  - unity-csharp-scripting skill'i: "hot path builds a list every tick → periodic GC hitch".
- **Kök neden:** VCC 102–106, 229 ve 270–286. Plan yalnız girdi (desired, snapshot) değişince değil, her karede kuruluyor.
- **Önerilen düzeltme:** Planı yalnız `desired`, snapshot veya gece numarası değişince yeniden kur; geçici listeleri alan olarak tutup `Clear()` ile yeniden kullan.
- **Kabul kriteri:** Open fazında, desired sabitken VCC.Update kare başına 0 B GC.Alloc yapıyor (Profiler veya PlayMode `Recorder` testi).
- **Dokunulacak dosyalar:** VCC, VCP
- **[Canlı] doğrulama gerekli:** Takılmanın oyunda hissedilip hissedilmediği.

### VEN-M-25 — Karakterlerin yalnız önden sprite'ı var; oturma yönü yaklaşma yönünden bağımsız
- **Alan:** Hareket · **Şiddet:** P3 · **Etiket:** [Kod]
- **Kanıt:**
  - CV 146: yalnız `flipX` var.
  - D-25: sprite'lar 2 yönlü.
  - Oturma sprite'ı masaya bakış yönünü değil, son yürüme yönünün flip'ini koruyor (CV 152–162).
- **Kök neden:** CV 146–162. Oturunca yön masaya göre yeniden hesaplanmıyor.
- **Önerilen düzeltme:** Oturunca flipX değerini koltuk ofsetinin masa merkezine göre yönünden türet (masaya bakacak şekilde).
- **Kabul kriteri:** Her oturan müşteri masa merkezine bakıyor: koltuk x < masa x ise yüz sağa, değilse sola.
- **Dokunulacak dosyalar:** CV, VCP

---

## Gece açılışı

### VEN-M-03 — Karar kartı geceyi bitmiş sayıyor: personel silinip yeniden çıkıyor, müşteriler çıkıp yeniden giriyor
- **Alan:** Gece açılışı · **Şiddet:** P0 · **Etiket:** [Kod] [Canlı]
- **Kanıt:**
  - VCC 91–100:
    - `open = Venue && Phase==Open && !_nightActive`.
    - `isOpen = Phase==Open`.
    - `_nightActive && !isOpen` ise `EndNightVisuals`.
    - Sonuç: `NightPhase.DecisionEvent` fazı gece sonu gibi işleniyor.
  - VCC 202–216 `EndNightVisuals`: `ClearStaff()` personeli anında siliyor, tüm müşteriler `BeginExit` ile kapıya yürüyor, `_sliceCustomersAccumulated = 0`.
  - Karar kapanıp faz Open'a dönünce VCC 188–200 `BeginNightVisuals` çalışıyor:
    - `ClearCrowd(instant:true)`.
    - `SpawnStaff` personeli anında yeniden çıkarıyor.
    - `SyncCustomers(DesiredCustomers())` o ana kadar gelen tüm müşterileri kapıdan yeniden yürütüyor.
  - Bu, NF 254–268 (karar fazı) ile `EventsDecisionSchedule.cs` 14–30'a göre ilk 2 mekân gecesinden sonra **her gece 0–2 kez** yaşanıyor. Kullanıcının karesi Night 6.
- **Kök neden:** VCC 91–100. Gece görselinin yaşam döngüsü `Phase==Open` ile eşleniyor; doğru eşleme "Open veya DecisionEvent" iken ve gece Report'a geçene kadar sürmeli. playable-loop floor'unun ihlali: tek run-state sahibi yok.
- **Önerilen düzeltme:** `EndNightVisuals` yalnız Report/Plan fazına geçişte çalışsın. DecisionEvent'te kalabalık yerinde donsun (veya yavaşlasın); dönüşte `BeginNightVisuals` yeniden kurulum yapmasın.
- **Kabul kriteri:** Open → DecisionEvent → Open döngüsünde CustomerView ve StaffView örneklerinin kimlikleri (instanceID) ve konumları korunuyor; hiçbir müşteri BeginExit'e girmiyor (PlayMode testi).
- **Dokunulacak dosyalar:** VCC (+ PlayMode testi)

### VEN-M-08 — Açılış anı yok: ses, afiş, ışık ve kalabalık değişimi yok
- **Alan:** Gece açılışı · **Şiddet:** P1 · **Etiket:** [Kod]
- **Kanıt:**
  - NC 153–187 `OpenNight`: SFX, ambiyans, afiş/banner yok. NC 169–175 yalnız krupiyesiz masa toast'ı.
  - NC 203–204: sokak gecesi yağmur ambiyansını başlatıyor; mekân hiçbir şey başlatmıyor. AM 30–34 `AmbienceKind` yalnız None/StreetRain (D-19: müzik backlog'da; PX18-04'e bkz.).
  - `TierLightRig.cs`: fazdan hiç etkilenmiyor (faz araması boş).
  - VCC 107–109: dekoratif kalabalık Plan'da da dolu, yani açılışta "kapılar açıldı" farkı yok.
  - PPC 516–546 `ApplyPanelVisibility`, 527–528: plan paneli anında gizleniyor, geçiş yok.
  - game-feel floor'u: oyuncunun tetiklediği en büyük durum değişimi 100 ms içinde görsel ve işitsel cevap almıyor.
- **Kök neden:** NC 153–187 açılış akışında sunum katmanı yok. VCC 107–109 kalabalık kontrastını öldürüyor.
- **Önerilen düzeltme:** Open Night'a 1.2–1.8 sn'lik açılış anı ekle:
  - Panel 0.25 sn slide-out.
  - "DOORS OPEN · Night N" banner'ı.
  - Işık rig'inde loş → tam geçiş.
  - Kapı sting SFX'i ve mekân kalabalık ambiyansı.
  - İlk müşteri dalgasının kapıdan girişi.
- **Kabul kriteri:** Open Night tıklamasından sonra 100 ms içinde bir SFX ve banner başlıyor; 2 sn içinde ışık yoğunluğu ölçülebilir şekilde değişiyor; Open fazında mekân ambiyansı çalıyor.
- **Dokunulacak dosyalar:** NC, PPC, AM, TierLightRig (+ yeni banner view)

### VEN-M-09 — Varış zamanlaması mekânı hiç kalabalıklaştırmıyor
- **Alan:** Gece açılışı · **Şiddet:** P1 · **Etiket:** [Kod] [Canlı]
- **Kanıt:**
  - NS 548–562 `NextChunkSize`: varışlar yalnız dilim sınırlarında sayılıyor (4 dilim × 15 sn, `BalanceConfig.asset`).
    - İlk 15 sn boyunca gerçek müşteri yok.
    - Son dilimin varışları NF 286–292'de aynı tick'te gece bittiği için hiç görünmüyor.
  - VCC 218–224: `DesiredCustomers = max(CustomersArrived, accumulated)`. Dilim sınırında toplu artış oluyor; müşteriler kapıdan aynı anda yığın halinde çıkıyor.
  - VCP 800–832: gerçek müşteri arttıkça dekoratif sayı 1:1 azalıyor. Ekrandaki toplam kafa sayısı gece boyunca sabit kalıyor; mekân hiç dolmuyor.
  - VCP 231–234: `visible = min(desired, TotalSeatCapacity)` (yalnız aktif oyunlar). `QueuedCustomerCount` hiç gösterilmiyor.
- **Kök neden:** NS 548–562 (dilim ayrıklığı) + VCC 218–224 (zaman içinde yaymama) + VCP 800–832 (dekoratif sayının erimesi).
- **Önerilen düzeltme:**
  - Dilimin beklenen varışlarını dilim süresine Poisson/düzgün dağıt (görsel katmanda, sim'e dokunmadan); ilk dalgayı açılışın ilk 2 sn'sine koy.
  - Dekoratif figürleri gerçek müşteri gelince eritme; "toplam = dekoratif tabanı + gerçek" yap.
  - Kapasite fazlasını bar/ayakta kuyruk olarak göster.
- **Kabul kriteri:**
  - Open'ın ilk 3 sn'sinde en az 1 müşteri kapıdan giriyor.
  - Herhangi bir 1 sn penceresinde en fazla 3 doğum oluyor.
  - Ekrandaki toplam figür sayısı gece boyunca monoton artıyor (dilim 4 sonu ≥ dilim 1 sonu × 1.5).
- **Dokunulacak dosyalar:** VCC, VCP, (NS yalnız okunur)

### VEN-M-10 — Krupiyesiz masalarla gece açılabiliyor; uyarı 9 px'lik amber nokta; görünür müşteri tavanı düşüyor
- **Alan:** Gece açılışı · **Şiddet:** P1 · **Etiket:** [Kare] [Kod]
- **Kanıt:**
  - [Kare] 5 amber balon (RGB ≈ 241,158,28 = `ColorFor(NoDealer)` 0.95/0.62/0.12) şu konumlarda: (932,421), (725,472), (1037,524), (881,550), (1192,550). 6 masa türünden 5'i krupiyesiz, yani kapalı; yalnız slot (724,343) yeşil/Active.
  - [Kare] Balon çapı ~9 px; "!" işareti okunmuyor.
  - [Kare] (725,440): sol masanın "!" balonu slot önündeki müşterinin göğsüne biniyor.
  - [Kod] SBV 47 ölçek 0.34; SBV 105: 32 px sprite, PPU 100 → çap ≈ 0.109 wu ≈ 8–9 px. SBV 50–52 "!" işareti.
  - [Kod] PMC 466–474: hazırlık listesinde "dealers" maddesi `IsBlocking = false`.
  - [Kod] NC 169–175: gece yalnız bir toast ile açılıyor.
  - [Kod] Item verisi (`ScriptableObjects/Items`): blackjack/hilo/roulette/street_craps krupiye istiyor (kapasite 5/4/6/6); slot/crash/mines/video_poker kapasite 1.
  - [Kod] VCP 231–234: görünür müşteri sayısı aktif koltuk kapasitesiyle sınırlı. Krupiyesiz gecede mekân en fazla 1–4 kişi gösteriyor; "neden boş" sorusunun cevabı bu.
  - [Kod] Balon sorting'i `BalloonOrder = owner + 6`; karakter order'ları masa order'ından yüksek olabildiği için çakışma çözülmüyor.
- **Kök neden:** PMC 466–474 (bloklamayan uyarı) + SBV 47/105 (okunamaz boyut) + VCP 231–234 (kapalı masa = görünmez müşteri, açıklamasız).
- **Önerilen düzeltme:**
  - Krupiyesiz masa varken Open Night'ta "N table(s) closed — no dealer" onay diyaloğu göster (veya maddeyi bloklayıcı yap).
  - Balonu ≥ 28 px ekran çapına ve ikonlu hale getir, masa üstü sabit bir yuvaya koy.
  - Kapalı masanın üstüne "CLOSED" tabelası ve karartma ekle.
- **Kabul kriteri:**
  - Krupiyesiz masa varken Open Night tıklaması onay istiyor.
  - 1920×1080'de durum balonu ≥ 28 px çapında.
  - Hiçbir balon bir karakter sprite'ının üst gövdesiyle %20'den fazla örtüşmüyor (kare ölçümü).
- **Dokunulacak dosyalar:** SBV, PMC, PPC, NC

### VEN-M-11 — Gece içi para akışı görünmüyor; +$ balonları sahte
- **Alan:** Gece açılışı · **Şiddet:** P1 · **Etiket:** [Kare] [Kod]
- **Kanıt:**
  - [Kare] HUD'daki Cash $835,483, gece ortasında (9s kala) bir gelir akışı göstermiyor. Nakit yalnız gece sonunda değişiyor (NS 564–586).
  - [Kod] `GrossRevenueThisSlice` UI'da kullanılmıyor (HUD'da referans yok).
  - [Kod] CL 153 `Amounts = {5,10,15,20,25,50}` ve CL 220 rastgele tutar: müşterinin üstündeki "+$" balonu simülasyon gelirinden bağımsız.
  - PX18-06 ("işleyen kumarhane" hissi yok) ve PX18-07 (kazanç kademesi yok) ile ilişkili; burada kök neden kod satırıyla gösteriliyor.
- **Kök neden:** CL 153/220 (sahte tutar) + HUD'da dilim geliri gösterimi yok.
- **Önerilen düzeltme:** Her dilim kaydında (NS ApplyRecord) masa başına gerçek net tutarı o masanın üstünde +$/−$ uçan sayı olarak göster. HUD'da "Tonight: +$X" sayacını dilim sonunda tween'le artır.
- **Kabul kriteri:** Ekranda görünen +$ toplamı, gece sonu rapordaki brüt gelirle ±%1 tutarlı; HUD gece sayacı her dilim sonunda 0.5 sn içinde güncelleniyor.
- **Dokunulacak dosyalar:** CL, VCC, HUD

### VEN-M-17 — 2x/3x dünyayı hızlandırmıyor; sayaç sim saniyesi gösteriyor; hız her gece sıfırlanıyor
- **Alan:** Gece açılışı · **Şiddet:** P2 · **Etiket:** [Kare] [Kod] [Canlı]
- **Kanıt:**
  - [Kod] NC 96–97 ve NF 280: hız çarpanı yalnız sim tick'ine (`unscaledDeltaTime × çarpan`) uygulanıyor; `Time.timeScale` değişmiyor.
  - [Kod] Dünya hızı çarpanı takip etmiyor: CV 119 `moveSpeed * Time.deltaTime`, CL 117/193/210 `Time.deltaTime`, VNF 114 `Time.deltaTime`. 3x'te müşteri koltuğa varamadan dilim bitiyor.
  - [Kare] HUD "9s" gösteriyor ve 3x seçili. [Kod] HUD 188–199 ve `HudTextFormatter.FormatTimeRemaining` 201–205 sim saniyesi gösteriyor; 3x'te sayaç gerçek zamanın 3 katı hızla iniyor.
  - [Kod] NF 147: `Configure` her gece `Speed = Normal` yapıyor. NF 201–203'teki yorum "seçimler sonraki gecede de korunur" diyor (çelişki).
- **Kök neden:** NF 280 ile görsel katmanın `Time.deltaTime` kullanması (CV 119, CL, VNF 114) ayrışıyor; NF 147 hızı sıfırlıyor.
- **Önerilen düzeltme:** Görsel katman için tek bir `VenueClock.DeltaTime` (= unscaled × hız çarpanı × (pause ? 0 : 1)) kullan; hız seçimini gece arasında koru.
- **Kabul kriteri:** 3x'te müşteri yürüme süresi 1x'in 1/3'ü (±%10); bir gece 3x ile bitirildiğinde sonraki gece 3x başlıyor.
- **Dokunulacak dosyalar:** CV, CL, VNF, NF

### VEN-M-18 — Pause dünyayı durdurmuyor
- **Alan:** Gece açılışı · **Şiddet:** P2 · **Etiket:** [Kod] [Canlı]
- **Kanıt:** Pause yalnız sim tick'ini durduruyor (NC 90–106). Şunlar `Time.deltaTime` ile çalışmaya devam ediyor:
  - CV 119: müşteriler yürüyor.
  - CL 117: bob.
  - CL 182–212: +$ balonları.
  - VNF 114: efektler.
  - Mini oyun bağlam pause'u (MGH 1049 `ApplyContextPause(true)`) da aynı kaçağı taşıyor.
- **Kök neden:** VEN-M-17 ile aynı: görsel katmanın tek bir saat kaynağı yok.
- **Önerilen düzeltme:** VEN-M-17'deki `VenueClock` pause'u da kapsasın.
- **Kabul kriteri:** Pause'da 2 sn boyunca hiçbir CustomerView, balon veya FX transform'u değişmiyor (PlayMode testi).
- **Dokunulacak dosyalar:** CV, CL, VNF (VEN-M-17 ile aynı paket)

### VEN-M-19 — Gece sonu ani: rapor aynı karede açılıyor, personel yok oluyor, sahne sert yükleniyor
- **Alan:** Gece açılışı · **Şiddet:** P2 · **Etiket:** [Kod] [Canlı]
- **Kanıt:**
  - NF 286–292: son dilim aynı tick'te bitiriliyor.
  - NF 365–402 `FinishVenueNight`, 384–387: Report ve Plan aynı karede açılıyor.
  - VCC 206 `ClearStaff`: personel anında siliniyor.
  - NC 217–236 `AdvanceAfterReport`, 233: `SceneFlow.LoadVenue()` (Core/SceneFlow.cs 38–46, senkron `SceneManager.LoadScene`), fade yok.
- **Kök neden:** NF 365–402 (kapanış ritmi yok) + NC 233 (geçişsiz senkron yükleme).
- **Önerilen düzeltme:** Gece sonuna 1.5–2 sn'lik kapanış ekle:
  - "LAST CALL" banner'ı.
  - Müşterilerin çıkışı, personelin fade-out'u.
  - Işık kısma.
  - Ardından rapor.
  - Sahne geçişini 0.3 sn fade ile sar.
- **Kabul kriteri:** Son dilim bitişi ile rapor panelinin açılışı arasında ≥ 1.2 sn var ve bu sürede çıkış animasyonları görünüyor; sahne yüklemesi siyah fade arkasında oluyor.
- **Dokunulacak dosyalar:** NF, NC, VCC (+ NightReportPanel)

### VEN-M-20 — Kavga gibi olayların sahnede karşılığı yok
- **Alan:** Gece açılışı · **Şiddet:** P2 · **Etiket:** [Kare] [Kod]
- **Kanıt:**
  - [Kare] Olay günlüğünde "Fight Starting · RESOLVED" yazıyor; sahnede hiçbir karakterde tepki, balon veya güvenlik hareketi yok.
  - [Kod] `DecisionEventCard.cs` 966 `TryEnterDecisionEvent`: olay yalnız UI kartı. VCC'de olay → sahne bağlantısı yok (olay tipine göre arama sonucu boş).
- **Kök neden:** Olay sistemi ile VCC arasında köprü yok.
- **Önerilen düzeltme:** Olay tipine göre sahnede 2–3 sn'lik bir gösterim yap. Örnek: kavgada iki müşteri kırmızı "!" + sarsılma, güvenlik oraya yürüyor.
- **Kabul kriteri:** "Fight" olayı tetiklendiğinde 0.5 sn içinde sahnede en az bir karakter görünür tepki veriyor; olay çözülünce normal duruma dönüyor.
- **Dokunulacak dosyalar:** VCC, CL, DecisionEventCard (okuma/olay yayını)

---

## Mini oyun

### VEN-M-12 — Host'un açamadığı oyun türlerine tıklamak sessiz kalıyor
- **Alan:** Mini oyun · **Şiddet:** P1 · **Etiket:** [Kod]
- **Kanıt:**
  - MVP 466–470 `IsHostGameKind`: yalnız HiLo/Roulette/Slot/Blackjack.
  - Craps, Crash, Mines, VideoPoker ve Wheel için session sınıfları var ama host'ta açılamıyor.
  - MVP 555–566 `PlacementBlockReason` bu durumda "not_game" dönüyor.
  - MGH 1013–1015: yalnız "dealer" ve "broken" için toast var; "not_game" sessiz kalıyor.
  - Sonuç: oyuncu masaya tıklıyor ve hiçbir şey olmuyor (game-feel 100 ms kuralı ihlali).
- **Kök neden:** MGH 1013–1015 + MVP 466–470.
- **Önerilen düzeltme:** Kısa vadede "not_game" için "Coming soon — watch the guests play" toast'ı ve masa üstünde hafif pulse göster. Uzun vadede mevcut session'ları host'a bağla.
- **Kabul kriteri:** Mekândaki her oyun item'ına tıklama 100 ms içinde ya mini oyun penceresini açıyor ya da bir toast/sarsıntı veriyor; sessiz tıklama yok (EditMode testi: tüm item türleri için `PlacementBlockReason` → mesaj eşlemesi).
- **Dokunulacak dosyalar:** MGH, MVP

### VEN-M-13 — El ortasında Close, eli sonuçlandırmadan siliyor
- **Alan:** Mini oyun · **Şiddet:** P1 · **Etiket:** [Kod] [Canlı]
- **Kanıt:**
  - MGH 1082–1094 `Close()`: `_activeSession = null; _settled = false;` ile `Settle` çağrılmadan oturum atılıyor.
  - MGH 1102–1116: bağlam kapanınca (örneğin faz değişimi) Close otomatik çağrılıyor.
  - MSB 41–52: `StartRound` bahsi düşmüyor. Dolayısıyla:
    - Kaybedecek el kapatılırsa bahis kaybedilmiyor (exploit).
    - HiLo'da biriken kazanç (HiLoSession 200/229 CashOut) kapatınca kayboluyor (ilerleme kaybı).
- **Kök neden:** MGH 1082–1094; Close yolunda settle veya forfeit kuralı yok.
- **Önerilen düzeltme:** Aktif el varken Close şöyle davransın: ya "Forfeit hand?" onayı istesin ve bahsi kayıp olarak settle etsin, ya da HiLo gibi cash-out'lu oyunlarda biriken tutarı otomatik cash-out etsin. Bağlam kaynaklı otomatik kapanışta da aynı kural uygulansın.
- **Kabul kriteri:** EditMode testi: bahis verilmiş ama sonuçlanmamış bir elde Close çağrısı sonrası nakit ya bahis kadar azalmış ya da cash-out tutarı kadar artmış; nakit değişmeden kapanma yok.
- **Dokunulacak dosyalar:** MGH, MSB (+ EditMode testi)

### VEN-M-21 — Pencere giriş/çıkış sürekliliği yok; kayıpta ses yok; rulette kazanç efekti yok
- **Alan:** Mini oyun · **Şiddet:** P2 · **Etiket:** [Kod]
- **Kanıt:**
  - MGH 1051 `PlayPanelIntro` ve MGH 1553–1559: 0.18 sn intro var. Ama pencere masanın sahnedeki konumundan açılmıyor (merkezden beliriyor).
  - MGH 1093: `SetActive(false)` anında kapanıyor, outro yok.
  - MGH 1493–1532 `Settle`, 1508–1519: jackpot sesi var, kazançta chip sesi var, **kayıpta ses yok**.
  - VMV 970–993 `RefreshVisuals`, 989–990: rulet `ObserveJuice` almıyor; +$X ve CoinBurst yok (VMV 1002–1048 diğer oyunlarda var).
  - PX18-01 (beklenti ritmi) ile ilişkili ama ayrı: burada süreklilik ve eksik geri bildirim var.
- **Kök neden:** MGH 1093 (outro yok), MGH 1508–1519 (kayıp dalı sessiz), VMV 989–990 (rulet juice'a bağlı değil).
- **Önerilen düzeltme:**
  - Pencereyi tıklanan masanın ekran konumundan scale-in ile aç, 0.15 sn scale-out ile kapat.
  - Kayba yumuşak bir "lose" SFX'i ekle.
  - Ruleti `ObserveJuice` zincirine bağla.
- **Kabul kriteri:**
  - Her settle (kazanç/kayıp/beraberlik) 100 ms içinde bir SFX çalıyor.
  - Rulet kazancında +$X ve CoinBurst görünüyor.
  - Close'ta panel ≥ 0.12 sn'lik outro oynatıyor.
- **Dokunulacak dosyalar:** MGH, VMV, AM

### VEN-M-22 — Masalarda hover yok; tutorial "misafire dokun" diyor ama misafir tıklanamıyor
- **Alan:** Mini oyun · **Şiddet:** P2 · **Etiket:** [Kod]
- **Kanıt:**
  - IPV 197–223: `BoxCollider2D` var, IPV 203–207 `OnMouseDown` var, ama `OnMouseEnter/Exit` (hover vurgusu) yok. Oyuncu hangi masanın oynanabilir olduğunu göremiyor.
  - PPC 505: "tap a table to sit" ipucu yalnız Plan panelinde; Open fazında panel kapalı (PPC 287–296).
  - TUT 34 `VenueOpenHintBody`: "...tap a guest or event when it appears". Ama misafirlerde collider yok; `OnMouseDown` yalnız IPV 203 ve VRR 65'te var.
- **Kök neden:** IPV'de hover yok. TUT 34 metni, mevcut olmayan bir etkileşimi vaat ediyor.
- **Önerilen düzeltme:**
  - Oynanabilir masalara hover'da outline/parlama ve "Play" etiketi ekle.
  - Open fazında ilk gecede masaların üstünde bir kez "Tap to play" ipucu göster.
  - TUT 34 metnini gerçek etkileşime ("tap a table to play") çevir.
- **Kabul kriteri:** Open fazında oynanabilir bir masanın üstüne gelince 100 ms içinde görsel vurgu çıkıyor; tutorial metni yalnız mevcut etkileşimleri anlatıyor.
- **Dokunulacak dosyalar:** IPV, TUT, (PPC)

### VEN-M-24 — OnMouseDown UI arkasından ve üst üste binen collider'lardan tetikleniyor
- **Alan:** Mini oyun · **Şiddet:** P3 · **Etiket:** [Kod] [Canlı]
- **Kanıt:**
  - IPV 203–207 `OnMouseDown`. Input System dokümanına göre (`detect-clicks-on-gameobjects.md:36`) 6.4+ sürümünde çalışıyor ama EventSystem UI engellemesini dikkate almıyor.
  - HUD "Tables" düğmesi (HUD 84–91) veya olay kartı altındaki bir masaya tıklama hem UI'ı hem masayı tetikleyebilir.
  - IPV 197–223: collider sprite sınırından kurulduğu için bitişik masaların kutuları örtüşebilir; seçim sırası belirsiz.
- **Kök neden:** IPV 203–207; UI ve dünya tıklaması tek bir raycast önceliğinden geçmiyor.
- **Önerilen düzeltme:** Dünya tıklamasını `EventSystem.current.IsPointerOverGameObject()` kontrolüyle koru (veya Physics2DRaycaster + IPointerClickHandler kullan); örtüşmede en yüksek sorting order'ı seç.
- **Kabul kriteri:** UI elemanının üstündeki tıklama hiçbir masa view'ını tetiklemiyor; örtüşen iki masada her zaman önde çizilen seçiliyor (PlayMode testi).
- **Dokunulacak dosyalar:** IPV
- **[Canlı] doğrulama gerekli:** Gerçek tıklama geçişinin oyunda oluşup oluşmadığı.

---

## Kapsam dışı gözlemler (ID verilmedi; dekor/sanat ajanına not)

- Mavi düz renk dörtgen: (1415–1485, 520–660), RGB (86,143,184), %96.7 tek renk. Placeholder sprite izlenimi veriyor.
- Kahverengi düz dörtgenler: (435–505, 655–800) ve (495–545, 520–665), RGB ≈ (177,131,80).
- Ön bölme duvarı (1085–1305, 640–915) zemini ve karakterleri örtüyor; ön duvar kesme/şeffaflık yok.

## Fix paketleri

Her paket tek kabul kriteri taşır ve en fazla 3–5 dosyaya dokunur. **Aynı dosyaya dokunan paketler sırayla** yapılmalı. Bu dosyalar başta VCC, VCP ve CV.

| Paket | Bulgular | Tek kabul kriteri | Dosyalar |
|---|---|---|---|
| **P-A Gece yaşam döngüsü** | VEN-M-03 | Open↔DecisionEvent döngüsünde kalabalık ve personel kimlik/konumu korunuyor (PlayMode testi) | VCC (+ test) |
| **P-B Tek kapı + rota + derinlik** | VEN-M-02, M-05, M-15 (kapı/koltuk kısmı) | Tüm tier'larda doğum noktası render edilen kapıda; rota noktaları duvar/footprint dışında; yürürken order diyagonalle değişiyor | VCP, VCC, CV, VLD |
| **P-C Dekoratif kalabalık** | VEN-M-01, M-15 (dekoratif kısmı) | Gece boyu dekoratif figürler ışınlanmıyor; duvar/kapı/koltuk hücresinde figür yok; Plan'da ≤ Open'ın yarısı | VCP, VCC, CL |
| **P-D Prosedürel yürüme/oturma/kimlik** | VEN-M-04, M-06, M-14, M-25 | Yürürken bob ≥ 0.025 wu; oturunca aynı arşetip; oturan bob ≥ 0.02 wu; masaya bakıyor | CV, CL, VCP |
| **P-E Açılış anı + varış yayılımı** | VEN-M-08, M-09 | Tıklamadan sonra 100 ms'de SFX+banner; ilk 3 sn'de müşteri girişi; toplam figür monoton artıyor | NC, VCC, PPC, AM, TierLightRig |
| **P-F Kapalı masa uyarısı** | VEN-M-10 | Krupiyesiz masa varken Open Night onay istiyor; balon ≥ 28 px | SBV, PMC, PPC, NC |
| **P-G Tempo/pause saati** | VEN-M-17, M-18 | 3x'te yürüme 1/3 süre; pause'da 2 sn hiçbir görsel değişmiyor; hız geceler arası korunuyor | CV, CL, VNF, NF |
| **P-H Para akışı** | VEN-M-11 | Ekrandaki +$ toplamı rapordaki brütle ±%1 | CL, VCC, HUD |
| **P-I Mini oyun erişimi + hover** | VEN-M-12, M-22, M-24 | Her oyun item'ı tıklaması 100 ms'de pencere veya mesaj veriyor; hover vurgusu var; UI üstü tıklama masayı tetiklemiyor | MGH, MVP, IPV, TUT |
| **P-J El bütünlüğü** | VEN-M-13 | Açık elde Close nakdi değiştiriyor (forfeit veya cash-out) — EditMode testi | MGH, MSB (+ test) |
| **P-K Mini oyun juice** | VEN-M-21 | Her settle 100 ms'de SFX; rulet +$X/CoinBurst; ≥ 0.12 sn outro | MGH, VMV, AM |
| **P-L Personel canlılığı** | VEN-M-07, M-16 | 30 sn'de garson ≥ 2 hedefe yürüyor; personel fade ile belirip kayboluyor; tepki pozları yalnız olayla | SV, VCC, VCP, CL |
| **P-M Gece kapanışı + olay sahnesi** | VEN-M-19, M-20 | Son dilim → rapor arası ≥ 1.2 sn çıkış görünüyor; "Fight" olayına 0.5 sn'de sahne tepkisi | NF, NC, VCC, DecisionEventCard |
| **P-N Performans** | VEN-M-23 | desired sabitken VCC.Update 0 B GC.Alloc/kare | VCC, VCP |

## Öncelik sırası

1. **P-A** (P0, tek dosya, en ucuz; diğer kalabalık işlerinin önkoşulu)
2. **P-C**, ardından **P-B** (P0; VCP/VCC çakışması yüzünden sırayla)
3. **P-D** (karakterin "satranç taşı" görünümünü kaldırır)
4. **P-E**, ardından **P-F** (gece açılışı hissi ve "neden boş" sorusu)
5. **P-I** ve **P-J** (mini oyun; VCC'ye dokunmadıkları için 1–4 ile paralel yapılabilir)
6. **P-G**, **P-H**
7. **P-L**, **P-M**, **P-K**
8. **P-N** (P-A/B/C sonrası VCC zaten değişmiş olacak; en sonda ölçülerek)

**Paralel yapılabilir:**
- P-I, P-J ve P-K mini oyun dosyalarında (MGH ortak olduğu için kendi aralarında sırayla).
- P-F, P-I ile (PPC ortaksa sırayla).

## Doğrulanamayanlar ([Canlı] — oynatarak doğrulama gerekli)

- VEN-M-02: duvarın içinden yürümenin ve boşlukta doğmanın oyundaki görünümü.
- VEN-M-03: karar kartı sonrası personelin yeniden belirmesi ve müşterilerin kapıdan yeniden girmesi (kod yolu kesin, görsel geçiş görülmedi).
- VEN-M-05/M-15: yürürken yanlış derinlik ve kapıdaki yığılmanın karedeki etkisi.
- VEN-M-09: ilk 15 sn boşluk ve son dilimin görünmemesi (sim zamanlaması koddan kesin).
- VEN-M-13: el ortasında kapatmanın oyuncu tarafından tetiklenebilir yolları.
- VEN-M-17/M-18: 3x tempo hissi ve pause sızıntısının görünürlüğü.
- VEN-M-23: GC takılmasının hissedilir olup olmadığı (Profiler gerekli).
- VEN-M-24: OnMouseDown'ın UI arkasından gerçekten tetiklenip tetiklenmediği.
- Tek görsel kanıt kullanıcı karesi. `references/out/onizleme/` altında karşılaştırma karesi yok; Plan fazı ve karar kartı anı için kare çekilmedi.

# House Edge — Heuristik Oynanış Değerlendirmesi (Dalga 1)

- Tarih: 2026-12-14 · Dal: `docs/heuristic-review` (main @ 6fdef42)
- Yöntem: Yalnız kod + doküman + ekran görüntüleri üzerinden heuristik inceleme. Oyun çalıştırılmadı, Unity açılmadı, fare/klavye simülasyonu yapılmadı.
- Kaynaklar: `docs/MASTER.md`, `docs/DECISIONS.md` (D-01…D-26), `docs/BALANCE.md`, `docs/qa/SMOKE_BUGS_wave1.md` (r1), `SMOKE_BUGS_wave1_r2.md` (r2), `SMOKE_BUGS_wave1_r3.md` (r3); ekran görüntüleri `screenshots_r4/` (9 kare), `screenshots_r3/` (12 kare) ve proje sahibinin build görüntüsü (`images/3.jpg`, sokak 2. gece). Not: r4 turunun yazılı bug raporu bu dalda (origin/main) yoktur; r4'e ait sayılar (sokakta 8 gecede $500'e ulaşılamaması, ilk mekân gecesi net −$60) proje sahibinin bildirimi ve `screenshots_r4/07_report.png` ile doğrulanmıştır.
- Ciddiyet ölçeği (Nielsen): 0 sorun değil · 1 kozmetik · 2 küçük · 3 büyük · 4 felaket/bloklayan.

---

## 1. Yönetici özeti

Oyunun **sistem katmanı** (gece döngüsü, ekonomi formülleri, kayıt, kilometre taşları) çalışıyor; **sunum ve yönlendirme katmanı** tasarım niyetinin gerisinde. Üç ana kırılma var:

1. **Hedef görünmez — "Harita nerede?" sorusu haklı.** Sokak ve CityMap sahnelerinde `MilestoneManager` bileşeni sahnede kurulu değildir; HUD'un hedef paneli (`HudController.RefreshGoals`, `HudController.cs:181-201`) yönetici yokken boş liste üretir. Sonuç: oyuncu sokakta `$500` eşiğini, ilerlemesini ve sonraki hedefi **hiçbir yerde göremez** (kanıt: `images/3.jpg`, `screenshots_r4/03_street.png` — hedef paneli boş). Mekân sahnesinde yönetici olduğu için hedefler orada görünür (`r4/05_venue_plan.png`). Ayrıca $500 (harita açılır) ile fiilen mekân almaya yarayan ~$1.900–3.000 kasası arasındaki ikinci eşik de hiçbir ekranda yazılı değildir.
2. **Hile ve sokak ekonomisi tasarım varsayımından sapmış — $500'e ulaşılamaması talihsizlik değil, yapısal.** `BALANCE.md` tempo simülasyonu, hilenin tutması hâlinde eli **garanti kazandırır** ve yakalanmayı %2,5 sayar (`tools/balance/night_sim.py:150-159`). Kodda ise (a) hile başarısı kart/zar sonucunu değiştirmez — panel yakalanılmadıysa ilk aksiyonu körlemesine kendi kendine seçer (`StreetPlayPanel.cs:198-228`, Hi-Lo'da hep "Higher"), (b) fiilî yakalanma formülü %9–25 bandındadır (`StreetNightCalculator.cs:22-38`), (c) BALANCE'ın hile başarı/yakalanma alanları Unity tarafında hiç okunmayan ölü veridir. Bu üçüyle sokak, beklenen değerde **negatif** bir kumardır: basitleştirilmiş Monte Carlo'muzda (4.000 koşu) mevcut kod kurallarıyla 12 gecede $500'e ulaşma oranı dürüst oyunda ~%3, hileli oyunda ~%9–12; $1.500'e ulaşma ~%0'dır.
3. **Sokak gecesi sokak değildir — düz metin menüsüdür.** Sokak sahnesi, ortasında 1.120px genişliğinde opak bir panel duran boş bir arka plandan ibarettir: 4 oyun noktası, NPC, oyuncu avatarı yoktur; kart/zar görselleşmez, bahis serbest metin kutusudur, hile zamanlama çubuğu ekranda **hiç çizilmez** (bar konumu hesaplanır ama hiçbir görsele bağlanmaz). Proje sahibinin "neden direkt bir masa/menü üzerinden oynatıyor?" sorusu, kod karşılığı olan bir tasarım sapmasıdır: `MASTER.md` sokak oyunlarını sahnedeki noktalar ve görünür kart/zar ile tarif eder (bkz. H-03 bölümü). Önerilen yön (tam ekran sokak + 4 tıklanabilir nokta + görsel mini masa + köşede ilerleme çubuğu) Bölüm 5'te somutlaştırıldı.

Bunlara ek olarak: ilk mekân gecesi −$60 kapanır (D-03 hedefi net +$20–60); mekân gecesinde müşteri/krupiye ekranda görünmez (gece "sayılarla" akar, boş oda izlenir); mekân mini oyunları yerleştirilmiş masadan bağımsız hayalet menü açar; mekândan haritaya dönüş yolu UI'da yoktur (taşınma ulaşılamaz); Kara Necmi öğreticisi kodda yoktur (yalnız borç toast'ı vardır). Olumlu taraflar: menü/kayıt akışı, gece raporunun 5 gider kalemi, ses geri bildirimi (kart/zar/fiş) ve tur 3b sonrası olay ikonu (`r4/06b_event_icon.png`) çalışır durumdadır.

**Öncelik sırası:** H-01/H-02 (hedef görünürlüğü, S) → H-05/H-13 ekonomi düzeltmesi (Bölüm 6, S–M) → H-04/H-06/H-07 hile akışı onarımı (M) → Bölüm 5 sokak sahnesi yeniden tasarımı (L) → mekân görselleştirmesi (L). Detay Bölüm 7'de.

---

## 2. Oyuncu yolculuğu

Her adımda: oyuncunun **gördüğü**, ne yapması gerektiğini **nasıl anladığı**, aldığı **geri bildirim** ve `MASTER.md`'deki **tasarım niyeti** (sapma varsa işaretlendi).

| # | Adım | Oyuncu ne görüyor | Ne yapacağını nasıl anlıyor | Geri bildirim | Tasarım niyeti / sapma |
|---|---|---|---|---|---|
| 1 | Açılış / ana menü (`r4/01_mainmenu.png`) | `HOUSE EDGE` başlığı, sorumluluk notu, New Game / Continue / Settings / Quit butonları. Arka plan düz koyu renk. | Buton etiketlerinden. | Continue kayıt yoksa pasif (r3'te koyu); tıklama sesi. | K38 sorumluluk notu ✓. Oyunun tonu (1980'ler yeraltısı, `bg_menu_main` görseli mevcut) menüde kullanılmıyor — ilk izlenim boş. 1 küçük sapma. |
| 2 | Karakter yaratma (`r4/02_character.png`) | 5 adım: cinsiyet → görünüm → kimlik → attribute → onay. Görünüm adımında `< >` döngü butonları ve sağda önizleme; önizleme kutusunda `PLY-003` üretim etiketi görünür. | Adım başlığı metni. Saç/yüz seçeneklerinin neye benzediğini görmeden döngüyle ilerler; hangi adımda kaçıncı adımda olduğunu söyleyen gösterge yok. | Önizleme anında güncellenir (`CharacterCreationPanel.cs:235`). | D-11 seçenek sayıları ✓. MASTER attribute tanımları (Karizma/Sokak Zekası/Soğukkanlılık etkileri, satır 453) oyuncuya hiç gösterilmez — oyuncu 2 puanını kör dağıtır; bkz. H-19. |
| 3 | İlk sokak gecesi girişi (`images/3.jpg`) | HUD (7 kaynak çipi + gece + Tables + hız kontrolleri) ve ekranın ortasını kaplayan koyu panel: 4 oyun butonu, `Bet ($10+)` sayı kutusu, Start hand / Cheat butonları, altta "Timing bar: press Space in the zone." ipucu, sağ altta End night. Arka plan sokak görselinin yalnız kenarları görünür; oyuncu avatarı, NPC, oyun noktası yok. | "Pick a street game, set a bet, start a hand." metni (panel içi). **Hedef ($500) ve ilerleme hiçbir yerde yok** (H-01). | Başlangıç kasası panel başlığında tekrarlanır. | MASTER: ilk 10 dk "çaresiz ama kurnaz sokak oyuncusu" hissi (satır 73), sokak 4 oyun noktası + NPC'ler + Kara Necmi rehber (satır 487). Sapma büyük: bkz. H-03, H-15. |
| 4 | Sokak eli — dürüst oyun (`r4/03_street.png`) | `HiLo · bet $50 · x1,00` metni ve Higher/Lower butonları. **Açık kart görseli yok** (metin bile yok; kart yalnız tahmin sonrası sonuç metninde geçer). | Higher/Lower butonlarından; olasılık, çarpan ve cash-out tutarı gösterilmez (H-09). | Sonuç tek satır metin: `Result: Lost · payout $0 · net -$25` — kayıp da kazanç rengiyle (yeşil) basılır (H-16). | MASTER mikro döngüsü (satır 113): "Bahis koy → Kart açılır → Yüksek/alçak? → Pot büyür → Al ya da devam." Kartın açılması ve potun büyümesi görsel iken oyunda ikisi de metne indirgenmiş. |
| 5 | Hile (Cheat) | Cheat butonuna basınca toast: "Watch the marker — press Space in the zone." **Marker/hedef bölge ekranda yoktur**; ekran hiçbir şekilde değişmez. Üç kâğıt oyununda hedef tuş dizisi de gösterilmez. | Yalnız toast metninden; zamanlamayı kör tahmin eder (bar 2 sn'de bir tur atar, hedef konum 0,9). | Sonuç: yakalanırsa `Caught cheating!` + siyah bantlı panel; yakalanmazsa "Cheat landed (Good)." ve el **kendiliğinden** ilk aksiyonla çözülür — oyuncunun tahmin seçimi devre dışı kalır. | D-08 (klavye refleksi) ✓ tuş sözleşmesi var ama **görsel sözleşme yok** (H-04, H-07). MASTER Prototip B: hile ekranında açık kart, çarpanlar, zamanlama çubuğu ve yakalanma riski göstergesi olmalıydı (satır 745). Risk hiçbir yerde gösterilmez. |
| 6 | Gece sonu / sokak raporu (`r3/03b_street_report.png`) | El sayısı, sokakta kazanılan, net değişim, kasa. $500'e ulaşıldıysa "The city map is open" satırı. | Rapor satırlarından. | Kasa eksiye/min bahsin altına indiyse Kara Necmi $100 IOU satırı + toast (D-26, r3 sonrası eklendi). | Rapor okunaklı ✓. Ama rapor bir sonraki hedefi söylemez ("$500'e $X kaldı / mekân için $1.500 gerekli"); oyuncu gecelerce amaçsız çeviriyor hissini yaşar (H-02, H-22). |
| 7 | $500 sonrası → harita | Gece bitiminde Continue otomatik CityMap'e götürür (yalnız o gece eşiği aşan oyuncu için akış bunu söyler). Gece ortasında **haritaya giden düğme yoktur**; oyuncu $500'ü aştığını ancak gece bitince öğrenir. | Rapor satırı + sahne geçişi. | — | MASTER:146 "Ekranın köşesinde aktif 2–3 hedef durur" — sokakta bu panel boş olduğu için köprü hiç kurulmuyor (H-01). |
| 8 | CityMap — mekân satın alma (`r4/04_citymap.png`) | `CITY MAP` başlığı ve tek satır: `Harbor · Tier 1 · Back Room · $1,500`. Panelin kalanı boş; mahalleler, rakip mekânlar, sıralama, harita görseli yok. | Satıra tıklayınca satın alınır (nakit yetmezse ham hata kodlu toast: "Cannot take this venue (…)" — `CityMapPanel.cs:122`). | Satın almada kasa sesi + Venue sahnesi. | MASTER:127 haritada 3 mahalle + satılık mekânlar + rakip mekanlar; D-13 mahalle başına bir mekân, D-14 haftalık sıralama. `map_city_overview.png` hazır ama sahnede arka plan bile değil (H-18). |
| 9 | Mekân Plan fazı (`r4/05_venue_plan.png`) | Sol yarıda harap oda + yerleştirilmiş masa sprite'ı; sağda PLAN paneli: Clean trash / Open the night, özet metin (Attraction/Capacity…), eşya listesi (fiyat + boyut), aşağı kaydırınca mobilya/oda/tadilat/personel/kredi/rüşvet. | "Plan — prepare the venue, then open the night." tek cümlesi. **Hazır-oluş kontrol listesi yok**: masada krupiye yokken gece yine açılır, uyarı yalnız açılış anında toast ile gelir (`NightController.cs:164-170`). | Eşyaya tıklayınca ilk boş kareye otomatik yerleşir (`PlanPanelController.cs:284-314`); toast "Placed …". | MASTER:246 serbest yerleştirme + döndürme; kodda konum/rotasyon/kalite seçimi UI'da yok, hep standart kalite ilk uygun kare (H-20/H-25). Liste basamak filtresi olmadan rulet ($3.000) gibi 2. basamak eşyaları da gösterir. |
| 10 | Mekân gecesi (`r4/06_venue_night_customers.png`) | Aynı oda; üstte `Night 10/60 · Open`, sağ altta hız + geri sayım (50s). **Müşteri yok, krupiye yok, oyuncu yok** — gece boyunca ekranda hiçbir şey hareket etmez. Anlık olay çıkarsa sol altta ikon (r4'te düzeldi). | Hız butonları / Space (D-08); "Tables" butonuyla masaya oturma seçeneği. | Olay ikonu tıklanabilir; hız değişimi metinle. | MASTER:246 "müşteriler boş bir oyun noktasına doğru yürür", 628 müşteri balonları, 512 gecenin 60–90 sn gerçek zamanlı akışı. Simülasyon sayısal olarak akar ama görsel geri bildirim sıfırdır (H-12). |
| 11 | Masaya oturma (`r4/08_minigame.png`) | HUD "Tables" → modal metin paneli: oyun sekmeleri (Hi-Lo/Roulette/Slot/Blackjack), Bet sayı kutusu, metin özet (`Card: 8♥ · multiplier …`), yeşil masa ikonu metnin üstüne biner. **Kart görseli çıkmaz.** | Sekme + sayı kutusu; maddi karar için gerekli tablolar (blackjack toplamları hariç) metin satırlarıyla. | Sonuç satırı (yine yeşil), Leave table. Gece "Held"e alınır (jargon). | MASTER USP: oyuncu aynı masaya bizzat oturur (satır 53). Ama menü yerleştirilmiş eşyadan bağımsızdır: yalnız Hi-Lo varken rulet oynanabilir (H-11 — r3'te kanıtlı). |
| 12 | Gece raporu → sonraki gece (`r4/07_report.png`) | 5 gider kalemi ayrı satır, net kâr, kaynak değişimleri, "Milestones: cash_500_st…" ham ID'leri (kesik, masa sprite'ı üstüne biner). Continue. | Rapor satırlarından; hırsızlık satırının nedeni (kim çaldı?) yazmaz. | Kasa tutarlı (r3-04 düzeltmesi sonrası olay etkisi de raporda). | Papers, Please tarzı rapor ✓ iskelet doğru; sunum ham (H-21). |
| 13 | Taşınma (tier 2) | — | — | — | **Ulaşılamaz:** Venue sahnesinde haritaya giden hiçbir düğme yok; `LoadCityMap` çağrıları yalnız sokak-gece-sonu sonucu, ana yükleme rotası ve kariyer özetindedir. Çekirdek döngünün ikinci katmanı (mekân değiştirme, MASTER:128) UI'dan kapalıdır (H-14). |
| 14 | 60. gece / kariyer özeti | Kariyer özeti paneli (kod mevcut). | — | — | D-01 ✓ iskelet var; bu incelemede ekran görüntüsü yok, yalnız koddan doğrulandı. |

---

## 3. Bulgular

### H-01 — Sokakta hedef paneli boş: $500 eşiği ve ilerleme görünmüyor
- **Ciddiyet: 4** · Heuristik: Sistem durumunun görünürlüğü; net hedef/ilerleme (oyun heuristiği)
- **Ekran/adım:** Sokak geceleri (adım 3–6), CityMap (adım 8)
- **Kanıt:** `docs/qa/...` değil, kod: `SceneBuilder.BuildStreetScene` Systems köküne yalnız `StreetNightController` + `NightController` ekler (`SceneBuilder.cs:1672-1678`); `BuildCityMapScene` yalnız `RelocationManager` + `CityMapController` (`SceneBuilder.cs:1699-1705`). `MilestoneManager` yalnız Venue sahnesinde kurulur (`SceneBuilder.cs:1754`). `GameBootstrap.WirePanels` yöneticiyi sahneden arar, bulamazsa `null` bağlar (`GameBootstrap.cs:136-141`); `HudController.RefreshGoals` yönetici yokken hedef üretmez (`HudController.cs:181-201`). Ekran kanıtı: `images/3.jpg` ve `screenshots_r4/03_street.png` — HUD altında hedef satırı yoktur; oysa mekân ekranında vardır (`r4/05_venue_plan.png`, sol üst "Goal: First $500…").
- **Tasarım niyeti:** MASTER:146 "Ekranın köşesinde aktif 2–3 hedef durur"; kilometre taşı #1 "Sokakta $500 biriktir → Şehir haritası açılır" (satır 150); hedef P6 (satır 90) oyuncunun bir sonraki hedefini kendiliğinden söyleyebilmesini ister.
- **Öneri:** (1) `MilestoneManager`'ı Street ve CityMap sahnelerinin Systems köküne de ekle (tek satır ×2, `SceneBuilder.cs`). (2) Sokak HUD'una hedef için ilerleme çubuğu ekle (Bölüm 5.5): `$340 / $500 — City Map` dolan bar + kalan tutar. (3) `$500` aşılınca çubuk ikinci kademeye geçer (H-02).
- **Efor: S** · **ART:** yok (mevcut HUD ikonları yeterli).

### H-02 — İki eşik karmaşası: $500 haritayı açar ama mekân $1.500+ ister; ara hedef gösterilmiyor
- **Ciddiyet: 3** · Heuristik: Sistem durumunun görünürlüğü; dolaylı yönlendirme eksikliği
- **Ekran/adım:** Sokak raporu sonrası (adım 6–8)
- **Kanıt:** `CityMapUnlockCash = 500` (`BalanceConfig.asset:30`) ama ilk mekân bedeli $1.500 (`ContentAssetGenerator.cs:589` civarı venue tanımı; `BALANCE.md:61`) ve üzerine masa ($400) + krupiye ücreti gerekir. `streetVenueReadyCash = $3.000` (BALANCE Bölüm 3, `BALANCE.md:193`) iç dengede tanımlı ama oyuncuya hiç gösterilmez. Kilometre taşları sıralı çalışır (`MilestoneDefinitions.cs:45-47`): $500 tamamlanınca HUD'da sonraki hedef "Back Room Owner (0/1)" olur; arada "önce $1.500 biriktir" ara adımı yoktur. Oyuncu $600 ile haritada $1.500 mekân görür, alamaz, sokakta ne kadar kalacağını bilemez.
- **Öneri:** Sokak ilerleme çubuğunu iki kademeli yap: kademe 1 `$500 → Harita Açık` (dolunca tik), kademe 2 `$1.900 → İlk Mekân Paketi` ($1.500 mekân + $400 ilk masa; işçilik BALANCE'taki $3.000 hazır-kasa eşiğine çekilebilir, bkz. Bölüm 6). Gece raporuna "Sıradaki hedef: $X / $Y" satırı (H-21 ile birlikte).
- **Efor: S** · **ART:** yok.

### H-03 — Sokak sahnesi yok: tam ekranı kaplayan menü paneli, noktasız/NPC'siz sokak
- **Ciddiyet: 4** · Heuristik: Gerçek dünya ile eşleşme; dolaylı yönlendirme (Ch. 12); duygu eğrisi/fantezi
- **Ekran/adım:** Sokak gecesi (adım 3–5)
- **Kanıt:** Sokak paneli ekran ortasında −560…+560 px, HUD altına kenetli yapay paneldir (`SceneBuilder.cs:1283-1284`); sahnede arka plan sprite'ı (var) + panelden ibaret kurulur (`SceneBuilder.cs:1679-1696`). Hiçbir oyun noktası, NPC, oyuncu avatarı sahneye eklenmez. Ekran: `images/3.jpg` (arka planın yalnız sol/sağ kenar dilimleri görünür), `r4/03_street.png` (platform köşeleri panelin arkasında kalır).
- **Tasarım niyeti:** MASTER:666 sahneler listesinde `Street (sokak oyunları)`; 201-214 sokak oyunları sahnedeki masalar/tezgâhlar olarak tarifli; 662 renk dili sokak için "soğuk mavi ve gri" + polis ışığı dolaylı yönlendirmesi. Proje sahibi geri bildirimi de aynı yöndedir.
- **Öneri:** Bölüm 5'teki yeniden tasarım: tam ekran sokak + 4 tıklanabilir oyun noktası + NPC operatörler + Kara Necmi + oyuncu avatarı; noktaya tıklayınca görsel mini masa.
- **Efor: L** · **ART:** STR-001…STR-005 istekleri (Bölüm 5.7) — nokta propları ve Necmi gövde sprite'ı.

### H-04 — Hile zamanlama çubuğu ekranda yok: oyuncu körlemesine Space'e basıyor
- **Ciddiyet: 4** · Heuristik: Sistem durumunun görünürlüğü; hata önleme; D-08 kontrol tutarlılığı
- **Ekran/adım:** Sokak hilesi (adım 5)
- **Kanıt:** `ReflexKeyboardView.Update` bar konumunu ve zamanlayıcıyı hesaplar (`ReflexKeyboardView.cs:46-84`) ama **hiçbir görseli sürmez** (marker/hedef bölge Image'ı yoktur; `BarPosition01` yalnız property). Sahne kurulumu ReflexViewRoot altına yalnız ipucu metni koyar (`SceneBuilder.cs:1320-1325`). Panel toast'ı "Watch the marker" der (`StreetPlayPanel.cs:176`) — marker yoktur. Üç kâğıt oyununda hedef tuş dizisi de aynı şekilde üretilip (`ReflexChallengeSession.cs:189-216`) hiç gösterilmeden oyuncudan girilmesi beklenir.
- **Tasarım niyeti:** MASTER Prototip B sokak hile ekranı: "açık kart, tahmin düğmeleri, çarpanlar, 'Hile yap' düğmesi ve zamanlama çubuğu, yakalanma riski göstergesi" (satır 745). D-08 zamanlamanın klavyeyle yapılmasını ister — tuş sözleşmesi doğru, görsel sözleşme eksik.
- **Öneri:** Mini masa redesign'ında (Bölüm 5.3) çubuğu masanın alt kenarına koy: ilerleyen marker, perfect (altın) / good (yeşil) bölgeler, `SPACE` etiketi; üç kâğıtta dizi + girilen harfler göstergesi. Hile öncesi yakalanma riski rozeti (Düşük/Orta/Yüksek, K18).
- **Efor: M** (Bölüm 5 mini masa ile birlikte) · **ART:** gerekirse STR-006 zamanlama çubuğu şablonu; kodla Image rect'leri yeterli.

### H-05 — Hile eli kazandırmıyor ve yakalanma formülü BALANCE'tan kopuk: sokak ekonomisi yapısal olarak negatif
- **Ciddiyet: 4** · Heuristik: Risk-ödül görünürlüğü; nedensellik/öğrenilebilirlik (P2, P5); ekonomi tutarlılığı
- **Ekran/adım:** Sokak geceleri (adım 4–6)
- **Kanıt:** (1) Hile yakalanmayla sonuçlanmazsa panel eli kendi kendine çözüp ilk aksiyonu seçer (`StreetPlayPanel.cs:179-228`): Hi-Lo'da cash-out ilk elde kapalı olduğu için **hep "Higher"** tahmin edilir; yön oyuncunun seçimi değildir, kart değişimi yoktur. (2) Yakalanma riski formülü: Hi-Lo'da zorluk 0,075 + bahis + dikkat 0,075 − kalite ≈ %9 (perfect) ile %24 (fail) bandındadır (`StreetNightCalculator.cs:22-38`); BALANCE Bölüm 3'teki oyun bazlı değerler (Hi-Lo %2,5, shell %4,5) ve `StreetCheatSuccessChance`/`StreetCatchChancePerAttempt` alanları (`GameType.cs:29-30`, `BalanceConfig` klonu) hiçbir hesapta okunmaz — ölü veridir. (3) BALANCE tempo simülasyonu tersini varsayar: "cheat True ise oyuncu zamanlamayı tutturur ve eli kazanır" (`tools/balance/night_sim.py:150-159`), bahis kasanın %25'i tavan $400 (Soğukkanlılık tavanı yok), el sayısı 12/gece. Kodda ise toplam el, oyun başına 4 tavanı var (`StreetGameRules.cs:15`, `StreetNightFlow.cs:82`) ve bahis Soğukkanlılık × $50 ile de sınırlı (`StreetNightFlow.cs:86-119`).
- **Simülasyon (bu inceleme, basitleştirilmiş Monte Carlo, 4.000 koşu):** Mevcut kod kuralları (hile = kör ilk aksiyon, fiilî catch formülü): yalnız Hi-Lo dürüst → 12 gecede $500'e ulaşma %3, iflas (kasa <$10) %22; hile her elde → $500 %9, iflas %75. Dört oyunu döndürerek: dürüst %12/$500, iflas %93. BALANCE varsayımı (garanti hile kazanışı, %25 bahis, 12 el, cool tavansız): $500 medyan 5. gece. Yani QA'da gözlenen "8 gecede $500 yok" sonucu şanssızlık değil, kodun fiilî beklenen değeridir.
- **Öneri:** Bölüm 6: (a) reflex başarısında oyuncunun seçtiği yön **garanti** doğru karta/zara/sonuca bağlansın; (b) catch formülünü BALANCE oyun-bazlı tabanlarına bağla (hedef: Hi-Lo perfect ~%3, shell ~%5); (c) toplam el tavanını `StreetHandsPerNight` olarak gerçekten uygula; (d) bahis oranını %25 → %15'e çek (tempoyu garanti kazançla dengelemek için).
- **Efor: M** · **ART:** yok (Bölüm 5 görselleştirmesiyle birleşir).

### H-06 — Street Craps sokak panelinden oynanamaz (Roll düğmesi hiçbir şey yapmaz)
- **Ciddiyet: 3** · Heuristik: Hata önleme; sistem durumunun görünürlüğü
- **Ekran/adım:** Barbut noktası (adım 4)
- **Kanıt:** Oturum `under_7`/`over_7` tahminini `StringValue` ile ister (`StreetCrapsSession.cs:68-72`), panelin ürettiği tek aksiyon "Roll" butonudur ve `Act` çağrısında StringValue hiç set edilmez (`StreetPlayPanel.cs:262-275`) → oturum her seferinde `null` döner, el kilitlenir, oyuncu yalnız yeni el başlatıp kurtulabilir. Ekran: `images/3.jpg`'de StreetCraps seçili idle durumu.
- **Öneri:** Barbut mini masasında tahmin iki ayrı büyük düğme (7 Altı / 7 Üstü) olarak sorulsun; zarlar görsel (Bölüm 5.3). Kısa vadede panelde tahmin seçim butonları.
- **Efor: S** (panel düzeltmesi) / M (mini masa ile) · **ART:** STR-007 zar yüzleri.

### H-07 — Üç kâğıt (shell) hilesi kör: hedef dizi gösterilmiyor, kupalar yok
- **Ciddiyet: 4** · Heuristik: Sistem durumunun görünürlüğü; öğrenilebilirlik
- **Kanıt:** Bkz. H-04 (hedef dizi `ReflexChallengeSession.TargetSequence`, UI'da okunmaz) + shell oyunu yalnız "Left/Middle/Right cup" metin butonlarıdır (`ShellGameSession.cs:47-64`, panel aksiyonları `StreetPlayPanel.cs:243-259`); kupa/bardak görseli ve karıştırma animasyonu yoktur.
- **Öneri:** Bölüm 5.3'teki üç-kâğıt mini masası: 3 kupa sprite'ı, karıştırma animasyonu sırasında dizi göstergesi.
- **Efor: M** · **ART:** STR-003 üç kâğıt kutusu + STR-001'e bağlı kupa sprite'ları.

### H-08 — Bahis serbest sayı kutusu: fiş, +/- ve tavan göstergesi yok; geçersiz giriş sessizce yutuluyor
- **Ciddiyet: 3** · Heuristik: Hata önleme; sistem durumunun görünürlüğü; anlamlı seçim
- **Kanıt:** Bahis yalnız TMP_InputField'dır (`SceneBuilder.cs:1300-1305`; mekân hostunda da aynı, `SceneBuilder.cs:1225-1230`). Parse edilemeyen giriş sessizce 20'ye düşer (`StreetPlayPanel.cs:321-326`). Tavan aşımında toast limiti söylemez: "bet above your street limit." (`StreetPlayPanel.cs:357`). Fiilî tavan (min(Soğukkanlılık×50, kasanın %25'i, $400), `StreetNightFlow.cs:86-119`) UI'a hiç yazılmaz — oyuncu 50 yazıp 40 tavanıyla karşılaşmayı deneme-yanılmayla öğrenir. Aynı desen mekân hostunda da var (`MiniGamePlayerHost.cs:482-487`, geçersiz girişte 0 → "Enter a bet amount.").
- **Öneri:** Fiş rayı ($10/$25/$50/$100) + `−`/`+` düğmeleri + "Max $X" etiketi + kasanın % gösterimi; giriş alanı yalnız step'li seçim. Bkz. Bölüm 5.4.
- **Efor: S** · **ART:** STR-008 fiş görselleri (isteğe bağlı; renkli dikdörtgenler de olur).

### H-09 — Hi-Lo kararında sayı yok: olasılık/çarpan/cash-out tutarı gösterilmiyor
- **Ciddiyet: 3** · Heuristik: Anlamlı seçim; risk-ödül görünürlüğü; P1 ilginç kararlar
- **Kanıt:** `StreetPlayPanel.RefreshTable` yalnız `bet · x{multiplier:0.00}` yazar (`StreetPlayPanel.cs:230-241`); mekân hostu `Card: 8♥ · multiplier x…` ekler (`MiniGamePlayerHost.cs:341-348`) ama `HiLoSession.CurrentProbabilities` (PHigh/PLow/FactorHigh/FactorLow, `HiLoSession.cs:139-148`) UI katmanında **hiç okunmaz** (yalnız debug sürücüsü ve odds modeli okur). Cash Out düğmesi tutar göstermez; oyuncu "Al ya da devam" kararını (MASTER mikro döngüsü, satır 113) kör verir.
- **Öneri:** Düğme etiketleri: `Higher %78 ×1,21` / `Lower %16 ×6,05` / `Cash out $63`. Aynı bilgi barbutta tahminlerin ödemesi, yüksek kartta kartın kendisiyle (görsel kart) verilmeli.
- **Efor: S** · **ART:** kart sprite'ları mevcut (Kenney `card_*` dosyaları); bkz. H-10 düzeltmesi.

### H-10 — Mekân mini oyunlarında kart görseli hiç çıkmıyor; oyun görünümleri iskelet
- **Ciddiyet: 3** · Heuristik: Sistem durumunun görünürlüğü; juice/geri bildirim
- **Kanıt:** `MiniGamePlayerHost.UpdateCardImage` sözlükte sprite arar (`MiniGamePlayerHost.cs:413-439`) ama `CardSpritesByCode` sözlüğünü hiçbir sahne kurucusu doldurmaz (grep: yalnız host'un kendi tanımı); aday anahtarlar (`2_of_hearts` biçimi) proje asset adlarıyla (`card_hearts_02.png`) da uyuşmaz → her elde görsel devre dışı kalır. Dört oyun görünümü (`HiLoView.cs:6-10` vb.) kendi yorumunda "skeleton… scene buttons, card art … are WP8's" der; rulet çarkı, slot makarası, blackjack kartları çizilmez. Ekran: `r4/08_minigame.png` — metin + üst üste binen yeşil masa ikonu.
- **Öneri:** Kısa vade (S): sözlüğü SceneBuilder'da kart atlasından doldur + anahtarları asset adlarına eşle, `CardImage`'ı metinle çakışmayacak konuma al. Uzun vade: Bölüm 5.4'teki görsel mini masalar (masa sprite'ına tıklama).
- **Efor: S** (düzeltme) / **L** (görselleştirme) · **ART:** kartlar mevcut; zar/çark/slot görselleri STR-007/STR-009.

### H-11 — "Tables" düğmesi hayalet masa açar: yerleştirilmiş eşya ve krupiye ile bağı yok
- **Ciddiyet: 3** · Heuristik: Tutarlılık; gerçek dünya ile eşleşme; fırsat maliyeti görünürlüğü
- **Kanıt:** HUD Tables düğmesi host'u koşulsuz açar (`HudController.cs:61-67`); host yerleşimden bağımsız 4 oyun sunar (`MiniGamePlayerHost.cs:83-87,146-203`) ve Plan fazında bile oynatır (faz kontrolü yok). Kanıt ekranı: `r3/08b_minigame_roulette.png` — mekânda yalnız Hi-Lo masası varken rulet oynanmış, kasa tutarlı işlenmiş. Sokak/CityMap sahnesinde host prefab'ı kurulmadığı için düğme ölü toast üretir ("No tables here."). Gece sırasında host geceyi dışarıdan durdurur (`MiniGamePlayerHost.cs:106`, HUD'da "Held" jargonu).
- **Tasarım niyeti:** MASTER USP (satır 53): "aynı oyunlar iki rolde kullanılır" — oyuncu **kendi koyduğu** masaya oturur. MASTER:218 aynı şekilde.
- **Öneri:** Tables yerine sahnedeki masa sprite'larına tıklama (Bölüm 5.4); host yoksa düğmeyi gizle; host envanteri yerleştirilmiş + krupiyeli eşyalarla sınırlı olsun, sekme yoksa "krupiyesiz masa kapalı" açıklaması gösterilsin.
- **Efor: M** · **ART:** yok.

### H-12 — Mekân gecesi görünmez: müşteri, krupiye ve oyuncu sahnede yok
- **Ciddiyet: 3** · Heuristik: Geri bildirim/juice; tema/fantezi; dolaylı yönlendirme
- **Kanıt:** Sahne `CustomersRoot` kökü kurar (`SceneBuilder.cs:1728`) ama hiçbir view müşteri sprite'ı spawn etmez (grep: CustomerSpawner yalnız NightSimulator'ın sayı üretiminde kullanılır, `NightSimulator.cs:521`). Ekran: `r4/06_venue_night_customers.png` — dosya adına rağmen odada yalnız masa ve timer vardır; müşteri sayısı 4 olarak raporlanır (`r4/07_report.png`) ama ekranda hiçbiri görünmez.
- **Tasarım niyeti:** MASTER:246, 628 (müşteriler yürür, balonlar konuşur), 512 (gece gerçek zamanlı akar; oyuncu olay ikonlarına müdahale eder — ikon sistemi var ve çalışıyor).
- **Öneri:** Gece görselleştirmesi (Bölüm 5.4): gelen müşteriyi `chr_customer_*` sprite'larıyla masaya oturt, krupiyeyi masa başına dik, oyuncu avatarını girişte göster; süre yetersizse en azından "müşteri geldi/oturdu" anlık sprite + balon. Sprite'lar P1'de teslimli ve hazır.
- **Efor: L** · **ART:** yok (mevcut `chr_customer_*`, `chr_staff_dealer_01` kullanılır; oturma pozu varyantları istenirse STR-010).

### H-13 — İlk mekân gecesi −$60: D-03'ün +$20–60 hedefi tutmuyor; gizli hırsızlık ilk gecede vuruyor
- **Ciddiyet: 3** · Heuristik: Ekonomi tutarlılığı; yapılandırılmış çatışma (P5 — oyuncu kaybın nedenini söyleyemiyor)
- **Kanıt:** `r4/07_report.png`: Customers 4, Total bets $1.277, Gaming revenue $64, Rent −$20, Wages −$69, **Theft −$35**, Net **−$60**. BALANCE örnek gecesi (Bölüm 11) 2 masa + yetenek-1 (ucuz) krupiyeler varsayar ve +$48,56 bulur; oysa oyuncu $500'den $1.500'e birikirken doğal duruşu 1 masa almaktır ve kapasite 4, talebi (rep 20'de ~7) keser. Maaş üretimi yetenek+sadakate göre $30–80 çeker (`StaffGenerator.cs:95-113`; r4'teki $69 yetenek 4–5 krupiyeye işaret eder); krupiye kaybı düşüktür ama maaş geliri yer. Hırsızlık: `LightFingers` gizli özelliği (krupiye havuzunda 1/4, `StaffGenerator.cs:120-121`) maaşın %30–70'ini çalar (`StaffNightCalculator.cs:241-257`) — oyuncunun ilk gecede bilme/önleme yolu yoktur; MASTER:343 gizli özelliğin "birkaç gece sonra" ortaya çıkacağını söyler ama para ilk gece gider.
- **Öneri:** Bölüm 6: Hi-Lo `handleFactor` 1,2 → 1,8; krupiye maaş tavanı $80 → $65; hırsızlık %15–35 + mekândaki ilk 2 gece muafiyeti. Beklenen ilk gece: 1 masa yetenek-3 krupiyede ≈ +$23, 2 masada ≈ +$45–65.
- **Efor: S** (sayılar) · **ART:** yok.

### H-14 — Mekândan haritaya dönüş yolu yok: taşınma (tier 2) UI'dan ulaşılamaz
- **Ciddiyet: 3** · Heuristik: Kullanıcı kontrolü/özgürlüğü; gezinti tutarlılığı
- **Kanıt:** `SceneFlow.LoadCityMap` çağrıları yalnız sokak gece-sonu sonucu (`NightController.cs:223-225`, aktif mekân yoksa), Continue rotası ve kariyer özetindedir. Venue sahnesinde harita düğmesi yoktur (Plan paneli düğme listesi: CleanTrash/OpenNight/RefreshCandidates/BankLoan/LoanShark/Bribe — `PlanPanelController.cs:89-101`). Tier-2 mekânı (`venue_tier2_market`) katalogda vardır ama oyuncu ona hiç gidemez.
- **Öneri:** Plan paneline "City Map" düğmesi (Plan fazında; gece açıkken pasif + gerekçe). Haritada Back zaten mekâna döner (`CityMapPanel.cs:137-148`).
- **Efor: S** · **ART:** yok.

### H-15 — Öğretici yok: Kara Necmi rehber olarak kodda yok
- **Ciddiyet: 3** · Heuristik: Tanıma > hatırlama; onboarding; ilk 10 dk duygu eğrisi
- **Kanıt:** Kara Necmi yalnız D-26 IOU borcunun toast'ında anılır (`NightController.cs:468-476`); portreleri hazırdır (`chr_kara_necmi_portrait_*`) ama sahnede yoktur. "Kara Necmi'nin dersi" karar olayı kataloğda tanımlıdır (`decision_kara_necmis_lesson.asset`) fakat karar olayları Dalga 1'de kapalıdır (`SceneBuilder.cs:1751`, `NightFlowSettings.DecisionEventsEnabled=false`). Sokakta ilk gece oyuncuya hedefi (H-01), hileyi (H-04/H-05) ve gece akışını öğretecek hiçbir şey yoktur; MASTER:487 Necmi'yi "Öğretici (tutorial), sokak oyunları ve hile ipuçları" olarak tanımlar, 604 ders olayını listeler.
- **Öneri:** Hafif bir ilk-gece öğreticisi: Necmi NPC'sinin yanında 3 balonlu adım (1 Hedefin $500 / 2 Bir oyuna tıkla, fişle bahis koy / 3 Hile: çubuğu izle, SPACE'e zamanda bas; risk rozetini gör). Sonraki gecelerde balon söner, aynı NPC ipucu kaynağı olarak kalır. Uzun vadede ders olayı Dalga 2 karar kartlarıyla gelir.
- **Efor: M** · **ART:** STR-005 Necmi tam-gövde sprite'ı (portreler mevcut).

### H-16 — Kayıp sonucu yeşil yazılıyor; toast tek atımlık ve kuyruksuz
- **Ciddiyet: 2** · Heuristik: Hata/hasar görünürlüğü; sistem durumu
- **Kanıt:** Sonuç metni rengi sahne kurulumunda sabit yeşildir (`SceneBuilder.cs:1258` host, `:1327` sokak) ve sonuç basılırken renk değişmez (`StreetPlayPanel.cs:277-287`, `MiniGamePlayerHost.cs:331-334`). Ekran: `r4/08_minigame.png` "Result: Lost · net −$25" yeşil. Toast tek mesaj gösterir, yenisi eskisini ezer, kuyruk yoktur (`ToastView.cs:66-71`, 3,5 sn).
- **Öneri:** Kazançta altın/yeşil + kasa animasyonu, kayıpta kırmızı/gri; hilede farklı; toast kuyruğu veya en azından önemli uyarılar (krupiyesiz masa) kalıcı banner.
- **Efor: S** · **ART:** yok.

### H-17 — HUD gürültüsü: her sahnede hız kontrolleri ve yedi eşit öncelikli çip
- **Ciddiyet: 2** · Heuristik: Estetik ve minimalist tasarım; bilgi hiyerarşisi
- **Kanıt:** HUD 7 çip (Cash/Reputation/Heat/Trust/LastNight/Commissioner/Credit) + gece + Tables + hız kontrollerini her sahnede çizer (`SceneBuilder.cs:462-535`). Sokakta hız kontrolleri anlamsızdır ama görünür ve tıklanabilir (`images/3.jpg` sağ alt; r3 sokak ekranında `2x 3x 1x 0s`). D-02 beş ana kaynağın görünür olmasını ister ama Commissioner/Credit ikincil değerleri aynı boyutta yarışır; "Last night 50/100" etiketi memnuniyetin gece ortalaması olduğunu söylemez (`HudController.cs:143`).
- **Öneri:** Sokak/CityMap'te hız kontrollerini ve Tables'ı gizle; mekânda ikincil çipleri küçült; "Last night" → "Satisfaction (last night)".
- **Efor: S** · **ART:** yok.

### H-18 — CityMap bir liste ekranı; harita görseli ve rakip/sıralama yok
- **Ciddiyet: 2** · Heuristik: Gerçek dünya ile eşleşme; ilerleme görünürlüğü ("Sokaktan saraya" sütunu)
- **Kanıt:** `map_city_overview.png` projede vardır ama `BuildCityMapScene` arka plan eklemez (`SceneBuilder.cs:1699-1710`); panel tek satır liste + boş alan gösterir (`r4/04_citymap.png`, `CityMapPanel.cs:87-100`). Rakip mekânlar ve haftalık sıralama (MASTER:169, D-14) UI'da yer almaz — `RivalManager` Venue sahnesinde simülasyon olarak var ama oyuncu hiç görmez.
- **Öneri:** Harita görselini arka plan yap, 3 mahalle pini (Liman/Çarşı/Sahil) + satın alınabilir mekân kartı + kilitli basamak önizlemeleri (fiyatıyla); rakip kartları Dalga 2 sıralamasıyla birlikte. Kısa vade: arka plan + mahalle etiketi + "sıradaki basamak: $6.000" kilit kartı.
- **Efor: M** · **ART:** pin/işaretler için STR-011 (isteğe bağlı); overview mevcut.

### H-19 — Karakter yaratma: attribute etkileri gizli, seçenek küçük resimleri yok, adım göstergesi yok
- **Ciddiyet: 2** · Heuristik: Yardım ve dokümantasyon; hata önleme (kör seçim)
- **Kanıt:** Attribute adımında yalnız sayı ve +/− vardır (`CharacterCreationPanel.cs:221-224`); Soğukkanlılığın bahis tavanını, Sokak Zekâsının ve Karizmanın ne işe yaradığını söyleyen metin yoktur (oysa Soğukkanlılık sokak ekonomisini doğrudan bağlar, `StreetNightFlow.cs:88-97` — bkz. H-05). Görünüm adımında seçenekler küçük resim listesi yerine `< >` döngüsüdür ve önizleme kutusunda `PLY-003` etiketi görünür (`r4/02_character.png`). Adım bilgisi yalnız başlık metnindedir (`CharacterCreationPanel.cs:211`).
- **Öneri:** Her attribute'un altına tek satırlık etki metni ("Cool — higher street bets", "Charisma — bribes & deals", "Street Smarts — spot cheats & cops"); 5 adım göstergesi; görünüm seçeneklerine küçük resim şeridi; `PLY-003` etiketini kaldır.
- **Efor: S–M** · **ART:** yok (mevcut katman sprite'ları küçük resim olarak kullanılır).

### H-20 — Plan paneli: hazır-oluş rehberi yok, eşya kataloğu bağlamsız, gece tahmini yok
- **Ciddiyet: 2** · Heuristik: Anlamlı seçim; hata önleme; sistem durumu
- **Kanıt:** Katalog butonları yalnız `İsim — $Fiyat (Boyut)` gösterir; etki (cazibe/kapasite/gecelik gider) ve basamak etiketi yoktur ve tier-2 eşyalar (Rulet $3.000) tier-1 planda da listelenir (`PlanPanelController.cs:243-265`; ekran `r4/05_venue_plan.png`). "Open the night" öncesi kontrol listesi yoktur; krupiyesiz masa uyarısı gece açılırken toast ile gelir (`NightController.cs:162-170`) — oyuncu geceyi açıp boşuna bir gece yakabilir. Özet satırı kapasiteyi söyler ama beklenen müşteri/gelir tahminini vermez (BALANCE formülleri mevcut; tahmin satırı hesaplanabilir).
- **Öneri:** (1) Katalog satırına etki özeti + basamak rozeti ("Tier 2" kilit görünümü, tıklanamaz). (2) Plan üstüne hazır-oluş şeridi: `✓ 2 masa · ✓ krupiye atandı · ✗ krupiyesiz masa var` — gece açılışı eksikte onay/toast yerine şeritle engelle. (3) Tahmini gece satırı: "Bu gece ≈ 6 müşteri, ≈ $95 gelir, kira+maaş $80" (BALANCE 2.1–2.3 ile aynı formül).
- **Efor: M** · **ART:** yok.

### H-21 — Gece raporu ham: milestone ID'leri kod adıyla, hırsızlık nedeni belirsiz
- **Ciddiyet: 2** · Heuristik: Sistem durumunun görünürlüğü; yardım
- **Kanıt:** `NightReportPanel` milestone'ları ham ID listesi olarak basar (`NightReportPanel.cs:127-130`); ekran `r4/07_report.png`'de "Milestones: cash_500_st…" kesik görünür ve masa sprite'ı metnin üstüne biner. Theft satırı yalnız tutarı söyler (`NightReportPanel.cs:92-95`); hangi personelin çaldığı/önleme yolu (sadakat, kamera) yazmaz.
- **Öneri:** DisplayName kullan ("First $500 ✓"); hırsızlıkta "Lisa Costa çaldı şüphesi — sadakat düşükse dikkat" ipucu; rapor sonuna "Sıradaki hedef: …" satırı (H-02).
- **Efor: S** · **ART:** yok.

### H-22 — Sokak gecesi ritmi belirsiz: el tavanı ve gece ilerlemesi gösterilmiyor
- **Ciddiyet: 2** · Heuristik: Sistem durumu; oturum ritmi ("her 2–3 dk yeni bir şey", MASTER:193)
- **Kanıt:** El sayacı yalnız "hands N" olarak yazar (`StreetPlayPanel.cs:306-313`); oyun başına 4 tavanı (`StreetGameRules.MaxHandsPerGamePerNight`) oyuncuya ne üstte ne butonlarda gösterilir — tavan aşımı hata toast'ı ile öğrenilir. Toplam gece tavanı (`StreetHandsPerNight`) kodda hiç uygulanmaz (H-05). End night 0 elde de sorunsuz gece yakar, onaysız.
- **Öneri:** Bölüm 5.5'teki gece çubuğu: `Gece 2 · El 5/12 · nokta başına 4`. End night 0 elde onay/toast.
- **Efor: S** · **ART:** yok.

### H-23 — Space çakışması: sokakta hile tuşu aynı zamanda gece hızını duraklatır
- **Ciddiyet: 2** · Heuristik: Kontrol tutarlılığı (D-08); hata önleme
- **Kanıt:** `NightController.HandleSpeedKeys` Open fazında Space'i pause toggle yapar (`NightController.cs:289-300`) — sokak gecesi de Open fazındadır (`NightFlow.BeginStreetOpen`, `NightFlow.cs:187-198`). Hile refleksi Space isterken (`KeyboardReflexInputAdapter.cs:20-21`) hız tuşu da aynı karede işler; sokakta etkisi görünmez ama hız göstergesi değişir ve metin girişine odak varken refleks adaptörü bunu denetlemez. Mekânda ise mini oyun hostu dış duraklatma ("Held") ile çakışan ayrı bir Space anlamı taşır.
- **Öneri:** Hız tuşlarını yalnız mekân gecesinde (Mode=Venue) etkinleştir; refleks aktifken NightController tuşlarını arka plana al; bet alanına odak varken adaptörü de sustur.
- **Efor: S** · **ART:** yok.

### H-24 — Toast tek atımlık: ardışık uyarılar birbirini eziyor
- **Ciddiyet: 1** · Heuristik: Sistem durumu
- **Kanıt:** `ToastView.Show` tek metin alanına yazar, 3,5 sn sonra gizler (`ToastView.cs:66-71`); aynı anda gelen iki uyarıdan (örn. krupiyesiz masa + gece açıldı) yalnız sonuncusu görünür.
- **Öneri:** 2–3'lü kuyruk veya kritik uyarılar için kalıcı şerit (H-20 hazır-oluş şeridi bunu çözer).
- **Efor: S** · **ART:** yok.

### H-25 — Yerleştirme seçimi yok: eşya ilk uygun kareye otomatik konur, rotasyon/kalite seçilemez
- **Ciddiyet: 2** · Heuristik: Kullanıcı kontrolü; anlamlı seçim; "Expression" estetiği (MASTER:75)
- **Kanıt:** `BuyAndPlace` ızgarayı tarayıp ilk geçerli konuma standart kaliteyle yerleştirir (`PlanPanelController.cs:267-315`); oyuncu konum seçemez, döndüremez, ucuz/lüks kalite seçemez. MASTER:246 ızgaraya serbest yerleştirme + döndürme, 291 üç kalite seviyesi ister.
- **Öneri:** Kısa vade: yerleştirme sonrası "taşı/kaldır" modu (masaya tıklayıp kare seç). Orta vade: Bölüm 5.4 masa görünümüyle birleşik tıklama modeli. Kalite seçimi Dalga 2 mağaza kapsamına bırakılabilir ama en azından fiyat etiketi bunu söylemeli.
- **Efor: M** · **ART:** yok (sprite'lar flipX ile 2 yönlü, D-25).

---

## 4. Ekonomi kök neden özeti (detay Bölüm 6)

| Akış | BALANCE varsayımı | Kodun fiilî durumu | Sonuç |
|---|---|---|---|
| Sokak eli/gün | 12 el × kasanın %25'i bahis (max $400), hile %72 başarıyla **garanti** kazandırır, yakalanma %2,5 | Oyun başına 4 el (toplam uygulama yok), bahis min(cool×$50, kasanın %25'i, $400); hile kazandırmaz (kör ilk aksiyon), yakalanma %9–25; cheat alanları ölü veri | $500'e 12 gecede ulaşma %3–12 (sim), $1.500 ~%0; QA: 8 gecede eşik yok |
| İlk mekân gecesi | 2 masa, yetenek-1 krupiye ×$30, talep kapasiteyi doldurur → net +$48,56 (BALANCE Bölüm 11) | 1 masa (kapasite 4), yetenek 4–5 krupiye $69, gizli hırsızlık −$35 | Net −$60 (r4 raporu); D-03 (+$20–60) ihlali |
| Müşteri sayısı | Taban 8 × (0,5+itibar/100) × cazibe≤kapasite | Formül aynı; sorun kapasite (1 masa) + maaş/hırsızlık tarafında | Talep ~7 gelir, 4'ü oturur; gelir gideri karşılamaz |

Kök nedenler tek tek Bölüm 6'da sayılandırıldı; önerilen değerler orada tabloda ve beklenen sonuçları simülasyonla verildi.

---

## 5. Sokak sahnesi yeniden tasarımı

Proje sahibinin yönü (tam ekran sokak + 4 tıklanabilir oyun noktası + NPC'ler + görsel mini masa + köşede gece/hedef ilerleme çubuğu; mekân mini oyunları da görsel) aynen uygulanabilir durumdadır: arka plan (`bgd_street_corner.png`), müşteri/personel sprite'ları, kart destesi ve Necmi portreleri projede mevcuttur; eksik olan nokta propları Bölüm 5.7'de ART istekleri olarak verildi.

### 5.1 Sahne hiyerarşisi (Street sahnesi)

```
Street (sahne)
├─ Camera (ortografik)
├─ World
│  ├─ Background      bgd_street_corner (tam ekran, mevcut) + soğuk mavi gece grading
│  ├─ StreetSet       STR-001..004 nokta propları (sorting: zemin < prop < NPC < oyuncu)
│  ├─ Hotspots        4 tıklanabilir alan (Image raycast / BoxCollider2D + Button)
│  │   ├─ HiLoCase          (sol alt: kasa/tezgâh)
│  │   ├─ CrapsWall         (sağ üst: yıkık duvar + zar tezgâhı)
│  │   ├─ ShellBox          (orta sağ: kutu tezgâhı, NPC operatör arkada)
│  │   └─ HighCardLamp      (sol üst: sokak lambası + katlanır masa)
│  ├─ NPCs            Kara Necmi (STR-005, lambanın yanında ipucu noktası),
│  │                  operatörler (chr_customer_* + STR-012), geçenler (arka planda yavaş yürüyenler, isteğe bağlı)
│  ├─ PlayerAvatar    katmanlı karakter (mevcut LayeredCharacterView bileşenleri), seçili noktaya bakar
│  └─ Vignette/FX     polis ışığı kenar yansıması (ısı yükseldikçe, MASTER:662) — honesty: sokakta ısı yok; yakalanınca bir kez
└─ UI (Canvas)
   ├─ HudPanel        (mevcut; sokakta hız kontrolleri + Tables gizli — H-17)
   ├─ GoalProgress    (yeni, H-01/H-02: köşe ilerleme çubuğu)
   ├─ NightProgress   (yeni, H-22: gece/el sayacı; GoalProgress ile aynı kartta)
   ├─ HotspotPrompt   (yeni: noktaya hover'da ad + "Oyna" etiketi + kapalıyken "Kapalı — yarın" bandı)
   ├─ MiniTablePanel  (yeni: alt yarı modal; sahne arkada dim'lenerek görünür kalır)
   ├─ StreetReportPanel / CaughtPanel / ToastView (mevcutlar, küçük düzenlemeler)
   └─ PauseSettingsPanel (Esc, mevcut)
```

Nokta etkileşimi: noktaya hover → prop hafif ölçek/parlama + isim etiketi; tıklama → `MiniTablePanel` ilgili oyunla açılır, oyuncu avatarı noktaya döner. Kapalı nokta (yakalanma sonrası bir gece) → üstüne "KAPALI" bandı + Necmi ipucu balonu ("Bu köşe bu gece sıcak, öbür köşeye bak"). Sokakta `Tables` düğmesi olmaz; mekânda da Tables yerine masa sprite'ına tıklama gelir (H-11).

### 5.2 Mini masa (ortak iskelet)

Panel ekranın alt %45'ini kaplar; üstte sokak ve NPC görünür kalır (bağlam kaybolmaz). Ortak bileşenler:

- **Bahis rayı** (H-08): fişler $10/$25/$50/$100 (tıkla → bahse ekle), `−`/`+`, "Max $X" etiketi, kasa göstergesi. Serbest metin alanı kaldırılır.
- **Hile bloğu** (H-04): masanın alt kenarında zamanlama çubuğu — ilerleyen marker, altın *perfect* ve yeşil *good* bölgeler, `SPACE` tuş etiketi; üç kâğıt oyununda hedef dizi + girilen harfler. Çubuk yalnız hile aktifken görünür; hile öncesi yakalanma riski rozeti (Düşük/Orta/Yüksek — K18) ve "Hile: kartı değiştir / zara hükmet / diziyi tuttur / işareti yakala" tek cümle açıklaması.
- **Sonuç geri bildirimi** (H-16): kazançta kasa üstüne fiş animasyonu + altın flaş; kayıpta kırmızı flaş; yakalanmada siyah bantlı kısa sahne (mevcut CaughtPanel, D-20).

Oyun bazında:

| Nokta | Masa görseli | Dürüst etkileşim | Hile etkileşimi (D-08 klavye) |
|---|---|---|---|
| Hi-Lo kasası | Deste + açık kart (büyük sprite), pot fiş yığını | `Higher %78 ×1,21` / `Lower %16 ×6,05` / `Cash out $63` düğmeleri (sayılar H-09 düzeltmesi); doğru tahminde yeni kart sprite'ı çevrilir, pot büyür | Çubuk: bölgeye bas → **seçili yön garantili** karta değişim (kart desteden el değiştirme animasyonu) |
| Barbut duvarı | İki zar (STR-007 yüzleri), duvar dokusu | `Under 7` / `Over 7` iki büyük düğme; zarlar yuvarlanma animasyonuyla düşer, toplam görünür | Stopwatch: güç çubuğu bırakma anı → zarlar istenen zarlara oturur |
| Üç kâğıt kutusu | 3 kupa/kutu + kart, operatör NPC arkada | Kupalar karıştırılır (animasyon), oyuncu kupaya tıklar, kart açılır (3×) | Karıştırma sırasında ekranda beliren 4 harfli dizi klavyeyle girilir → doğru kupa işaretlenir |
| Yüksek kart lambası | Açık kart + lamba; gözcü silüeti | Higher/Lower düğmeleri (kart görseliyle); beraberlikte iade gösterimi | Lamba kısa süre yanıp söner (gözcü işareti); işaret anında SPACE → doğru taraf garantili |

### 5.3 Köşede gece/hedef ilerleme kartı

HUD'ın sol altına tek kart (mevcut GoalsPanel alanına):

```
┌ Gece 2 · El 5/12 ────────────────┐
│ $340 ──────────── $500  [City Map]│   ← kademe 1 dolunca tik: "Harita Açık ✓"
│ Sonraki: $1.900 İlk Mekân Paketi  │   ← kademe 2 (H-02)
│ Hedef: 3 hilesiz hile (1/3)       │   ← milestone #2 sayacı görünür
└───────────────────────────────────┘
```

Karta tıklayınca harita (yalnız kademe 1 dolunca aktif; değilse Necmi balonu: "Önce $500'ü bul, evlat."). Bu kart H-01, H-02, H-22'yi kapatır ve MASTER P6 testini ("bir sonraki hedefini kendiliğinden söyler") doğrudan karşılar.

### 5.4 Mekân mini oyunlarının görselleştirilmesi (aynı iskelet)

- Plan'da yerleştirilmiş masa sprite'ına tıklamak masayı seçer; gece açıkken tıklamak oyuncuyu o masaya oturtur (`MiniGamePlayerHost` metin paneli yerine masa üstü modal: blackjack'te kart sprite'ları + toplamlar, rulette mini çark + bahis ızgarası (kırmızı/siyah/sayı), slotta 3 makara). Kart sprite sözlüğü düzeltmesi (H-10 kısa vade) bu altyapının ilk adımıdır.
- Gece görselleştirmesi (H-12): müşteri spawn'ı `NightSimulator` dilim sonuçlarına bağlanır: müşteri sprite'ı kapıdan masaya yürür/ışınlanır, oturur; krupiye masa başında durur; balonlar (`chr_customer_*` portreleri hazır) ara sıra tek satır söyler.
- Host envanteri yerleştirilmiş masalarla sınırlı; krupiyesiz masa "kapalı" rozetiyle görünür (H-11).

### 5.5 ART istekleri (ART_REQUESTS formatı)

Mevcut ve yeterli olanlar: `bgd_street_corner.png` (sokak arka planı), Kenney kart destesi (`card_*`, `card_back.png`), `chr_kara_necmi_portrait_*`, `chr_customer_*`, `chr_staff_dealer_01`, `cash.png` ikonu, `map_city_overview.png`. Aşağıdakiler **yenidir**. Her istek: tek görsel = tek çağrı; prompt = STYLE BLOCK (v3, aşağıda aynen) + Subject cümlesi.

#### STYLE BLOCK (v3 — her prompt'a aynen eklenir; kaynak: `docs/ART_REQUESTS.md:137`)

```text
Flat-color 2.5D isometric PC tycoon game art set in a late-1980s fictional harbor city underground casino. Clean vector-like rounded shapes, flat color fills with only one simple cel-shadow tone, thin dark outline (#29202B), no gradients, no photorealism, no 3D-render look and no painterly texture. When a character appears, draw a chibi standing idle in 3/4 front view from slightly above: oversized round head about 45% of total height, small body, simple dot or minimal facial features, arms relaxed, full body centered with generous margin and nothing cropped. When a portrait is requested, show the same chibi character head-and-shoulders with the face clearly readable. When a room appears, draw an isometric cutaway interior from slightly above with two walls visible. When the Subject line asks for a single wardrobe layer, show only that layer and no person. When the Subject line asks for a base body, a single wardrobe layer or a single wardrobe-shop piece, use the same canvas size (3:4 vertical), the same head position and head size, and the same hand, foot and wrist positions where they apply, exactly as in the player base-body reference image when one is provided, so the layer overlays the base with no scaling or shifting. When the Subject line asks for an isometric object sprite, draw a single object in 2:1 dimetric isometric view (camera 30° above horizon, 45° rotated), front facing toward the lower-left. Use the angle template image ONLY for camera angle, footprint and overall height; do NOT copy any shapes from it. Design the object yourself with rich, characterful detail in the style sheet's look (like the detail level of the isometric room in the style sheet). The object must fill about 75–80% of the canvas, centered, with clean edges, and the background must be a perfectly flat solid #E6E6E6 with no lines, grids or marks. Standing on an invisible floor, no cast shadow. Keep silhouettes simple and readable at very small size. Use one solid flat light-grey background (#E6E6E6), no floor, shadow or props, unless the Subject line says 'full-scene background'. No text, letters, numbers, logos, UI or watermark unless the Subject line explicitly requests the words HOUSE EDGE or a blank UI template. One subject only and no extra characters, unless the Subject line describes a full-scene background or the multi-panel style sheet, in which case draw exactly the elements the Subject line lists and no others.
```

#### STR-001 — "Hi-Lo kasası (sokak tezgâhı)"
- **Dosya:** `itm_street_hilo_case_a.png` · **Oran:** 1:1 — 1024×1024 · **Kullanım:** Sokak sol-alt Hi-Lo noktası prop'u.
- **Prompt:** STYLE BLOCK + *Subject: a single isometric object sprite of a battered street-corner card dealing case — a scuffed dark-wood trunk opened into a small green baize dealing tray, a neat card deck and a few face-up playing cards on the tray, two stacks of poker chips beside it, a bent standing sign board leaning on the side with a blank face, worn edges and riveted corners, front facing toward the lower-left, rich characterful detail.*
- **Kabul:** Kasa + deste + fişler tek obje; kupa işareti yok; %75–80 doluluk; düz #E6E6E6 zemin.

#### STR-002 — "Barbut duvarı ve zar tezgâhı"
- **Dosya:** `itm_street_craps_wall_a.png` · **Oran:** 1:1 — 1024×1024 · **Kullanım:** Sokak sağ-üst barbut noktası.
- **Prompt:** STYLE BLOCK + *Subject: a single isometric object sprite of a cracked harbor brick wall fragment used as a street dice backdrop, with a low oilcloth-covered dice tray on a folding stand in front of it, two dice resting in the tray, chalk marks absent and the wall surface fully blank, peeling plaster patches and a dangling bare bulb wire at the top corner, front facing toward the lower-left.*
- **Kabul:** Duvar + tezgâh + 2 zar; metin/sayı yok (zar puanları hariç); tek obje.

#### STR-003 — "Üç kâğıt kutusu tezgâhı"
- **Dosya:** `itm_street_shell_box_a.png` · **Oran:** 1:1 — 1024×1024 · **Kullanım:** Sokak orta-sağ üç kâğıt noktası; mini masada kupalar ayrıca STR-003b ile.
- **Prompt:** STYLE BLOCK + *Subject: a single isometric object sprite of a street shell-game folding table — a worn cardboard box and three upside-down tin cups in a neat row on a scuffed tabletop, a few loose playing cards and a crumpled cloth at the back edge, metal legs slightly bent, front facing toward the lower-left.*
- **Kabul:** 3 kupa tezgâhta dizili; kart sembolleri standart olabilir; tek obje.

#### STR-003b — "Kupa (bardak altı)"
- **Dosya:** `itm_shell_cup_a.png` · **Oran:** 1:1 — 512×512 · **Kullanım:** Mini masa kupası (animasyonda 3 adet kullanılır).
- **Prompt:** STYLE BLOCK + *Subject: a single isometric object sprite of one worn upside-down tin cup for a shell game, dented rim, faded red stripe painted around the middle, a shadowed hint under the rim, front facing toward the lower-left.*
- **Kabul:** Tek kupa, merkezde; animasyonda kopyalanacak.

#### STR-004 — "Yüksek kart sokak lambası"
- **Dosya:** `itm_street_highcard_lamp_a.png` · **Oran:** 3:4 — 768×1024 · **Kullanım:** Sokak sol-üst yüksek kart noktası.
- **Prompt:** STYLE BLOCK + *Subject: a single isometric object sprite of a tall cast-iron street lamp with a warm glowing lantern head and a small folding card table leaning against its base, a deck of cards on the table, the lamp head slightly tilted, front facing toward the lower-left.*
- **Kabul:** Lamba + katlanır masa tek grup; lamba camı düz sarı.

#### STR-005 — "Kara Necmi tam gövde"
- **Dosya:** `chr_kara_necmi_fullbody_teasing_a.png` · **Oran:** 3:4 — 768×1024 · **Kullanım:** Sokakta rehber NPC (portreler mevcut, gövde eksik).
- **Prompt:** STYLE BLOCK + *Subject: a chibi standing idle in 3/4 front view from slightly above: an elderly street gambler mentor with a kind wrinkled face, grey flat cap, worn brown waistcoat over a cream shirt, sleeves rolled up, one hand resting on a walking cane, the other holding a folded handkerchief, gentle teasing smile, full body centered with generous margin, nothing cropped. Match the existing Kara Necmi portrait reference exactly: same face, cap and waistcoat colors.*
- **Referanslar:** `chr_kara_necmi_portrait_teasing.png` · **Kabul:** portreyle aynı kişi; kafa ~%45.

#### STR-007 — "Zar yüzleri (6)"
- **Dosyalar:** `dice_face_1.png` … `dice_face_6.png` · **Oran:** 1:1 — 512×512 · **Kullanım:** Barbut mini masası zar animasyonu.
- **Prompt (her yüz için):** STYLE BLOCK + *Subject: a single die face seen straight-on filling most of the canvas — rounded square die with {N} large black pips in the standard layout, warm off-white body, thin dark outline, one subtle cel-shadow tone along the bottom edge, nothing else in frame.*
- **Kabul:** Pip düzeni standart; 6 dosya aynı ışık/boyut.

#### STR-008 — "Fiş yığınları (bahis rayı)"
- **Dosyalar:** `chip_stack_10_a.png` (yeşil), `chip_stack_25_a.png` (mavi), `chip_stack_50_a.png` (kırmızı), `chip_stack_100_a.png` (siyah/altın) · **Oran:** 1:1 — 512×512 · **Kullanım:** Sokak ve mekân mini masalarında bahis rayı + pot gösterimi.
- **Prompt (renk başına):** STYLE BLOCK + *Subject: a single isometric object sprite of a short stack of {RENK} poker chips with white edge spots, viewed from slightly above, front facing toward the lower-left, thick clean silhouettes readable at tiny size.*
- **Kabul:** 4 renk aynı açı/ölçek; üzerinde sayı olmayabilir (renk kodu yeterli).

#### STR-009 — "Rulet mini çarkı (masa üstü)"
- **Dosya:** `roulette_mini_wheel_a.png` · **Oran:** 1:1 — 1024×1024 · **Kullanım:** Mekân rulet mini masası.
- **Prompt:** STYLE BLOCK + *Subject: a single isometric object sprite of a small worn roulette wheel on a low wooden stand, red and black pockets with a green zero pocket, a slender spindle and a small ivory ball resting in one pocket, brass fittings, front facing toward the lower-left.*
- **Kabul:** Çark üstten görünür; pocket numaraları minik baskı olarak olabilir (D-25 istisnası).

#### STR-010 — "Müşteri oturma varyantları" (isteğe bağlı, Dalga 2)
- **Dosyalar:** `chr_customer_*_sit_01.png` (3 arşetip) · **Kullanım:** Mekân gecesinde masaya oturmuş müşteriler (H-12).
- **Prompt:** STYLE BLOCK + *Subject: the same chibi character as the reference full-body sprite, now seated sideways on a low stool at a gaming table edge, hands resting forward as if holding cards, same outfit and proportions.*
- **Kabul:** Ayaktaki sprite'larla aynı kişi/ölçek.

#### STR-011 — "Harita işaretleri" (isteğe bağlı)
- **Dosyalar:** `map_pin_venue_a.png`, `map_pin_locked_a.png` · **Kullanım:** CityMap üstünde mekân pinleri (H-18). Konum dokusu mevcut `map_city_overview.png`.
- **Prompt:** STYLE BLOCK + *Subject: a single isometric object sprite of a small harbor warehouse miniature used as a map pin marker, dark roof, one warm lit window, mounted on a tiny round wooden base, front facing toward the lower-left.*
- **Kabul:** Tek pin; kilitli varyant aynı çizimin soluk gri tonu (renk Unity tint ile de olabilir).

#### STR-012 — "Sokak operatörü NPC'leri" (isteğe bağlı)
- **Dosyalar:** `chr_operator_shell_01.png`, `chr_operator_craps_01.png` · **Kullanım:** Üç kâğıt kupasının arkasındaki operatör; barbut duvarı başında bekleyen.
- **Prompt:** STYLE BLOCK + *Subject: a chibi standing idle in 3/4 front view from slightly above: a sly street dealer in a rolled-up striped shirt and apron, hands clasped in front, knowing smirk, full body centered with generous margin, nothing cropped.*
- **Kabul:** Müşteri sprite'larından ayrışan meslek kıyafeti; aynı oranlar.

---

## 6. Ekonomi düzeltmesi

İlke: **önce hile akışı onarılsın (H-05), sonra sayılar BALANCE varsayımlarına hizalansın.** Aksi hâlde sayılar kırık mekaniği maskeler. Aşağıdaki değerler öneridir; onaylanınca `BALANCE.md` + `BalanceConfig.asset` + `tools/balance/` hesapları birlikte güncellenmelidir (tek kaynak ilkesi, BALANCE.md başlığı).

### 6.1 Sokak

| Anahtar / alan | Mevcut | Öneri | Gerekçe |
|---|---|---|---|
| `streetBetFractionOfBankroll` | 0,25 (`BalanceConfig.asset:100`) | **0,15** | Garanti-hile düzeltmesiyle birleşince tempo hedefleri tutsun diye (aşağıdaki sim). BALANCE simülasyonunun "kasanın %25'i" varsayımı, hilenin garanti kazandırmadığı kod gerçeğiyle birlikte hatalıydı; şimdi mekanik BALANCE'a çekilip oran 0,15'e indiriliyor. |
| `streetHandsPerNight` | 12 (ölü alan; `StreetNightFlow.cs:82` yalnız oyun-başı const 4 kullanır) | **12 toplam tavan olarak uygula**; oyun başına 4 (`StreetMaxHandsPerGamePerNight`) kalsın | BALANCE simülasyonu 12 eli varsayar; uygulamada toplam tavan yok, gece uzunluğu sınırsız hissedilir (H-22). |
| `streetBetPerCoolPoint` | 50 (`BalanceConfig.asset:113`) | **50 (koru)** | Soğukkanlılık 2'de tavan $100; sim sonuçları bunu yeterli buluyor. |
| `streetBetMax` | 400 | **400 (koru)** | — |
| `streetCheatSuccessChance` (oyun bazlı 0,72/0,75/0,60/0,80) | Ölü veri | **Canlı yap:** reflex `Good+` sonucu = başarı (zamanlama penceresiyle ölçülür); simülasyonda acemi başarı ~%55 varsay (aşağıda). Alan silinmez, BALANCE sim girdisi olarak kalır. | BALANCE Bölüm 3 tablosu ile mekanik uzlaşsın. |
| Yakalanma (catch) | Formül %9–25 (`StreetNightCalculator.cs:22-38`) | **BALANCE oyun-bazlı tabanları canlı yap:** risk = taban(oyun) × (1 + bahis/250) × kaliteÇarpanı · Hi-Lo taban 0,025 · Barbut 0,020 · Shell 0,045 · HighCard 0,015. Kalite: Perfect ×0,85, Good ×1,15, Poor ×2,2 + 0,06. Örnek ($50 bahis): Hi-Lo Perfect %2,6 / Good %3,5 / Poor %8,6; Shell %4,6 / %6,2 / %15,3 | MASTER risk sıralaması korunur (shell en riskli), bahis büyüdükçe risk artar; BALANCE Monte Carlo tablosuyla aynı sayılar kullanılır (D-09 usulü). |
| `streetCheatGoodBaseSeconds` | 0,20 (`BalanceConfig.asset:116`) | **0,30** (Perfect 0,05 korunur) | 2 sn'lik barda acemi oyuncunun "good" pencereye isabet oranı insan zamanlamasında (~±0,15–0,25 sn) %50-60 bandına gelir; sim varsayımıyla uyumlu. |
| Barbut dürüst varyant | `seven_house_wins` (ev %16,7) (`StreetGameRules.GetDefaultVariantId`) | **Sokakta `seven_half_refund` varsayılan yap** (ev %8,3) | Dürüst yolun da tamamen kapalı olmaması için (H-05 honest-only sim: $500'e %9). Mekân barbut masasında kural seçimi oyuncunundur (mevcut). |

**Beklenen sonuç (basitleştirilmiş Monte Carlo, 4.000 koşu; 12 el/gece rotasyon, garanti-hile + yukarıdaki catch, reflex başarı %55):**

| Oyuncu profili | $500 (harita) medyan | $1.500 (mekân) medyan / ulaşma | $3.000 (hazır kasa) medyan / ulaşma | İflas (IOU öncesi) |
|---|---|---|---|---|
| Soğukkanlılık 1 | 2. gece (%99) | 6. gece (%89) | 12. gece (%49) | ~%0 |
| Soğukkanlılık 2 | 2. gece (%99) | 4. gece (%95) | 8. gece (%80) | ~%0 |
| Soğukkanlılık 3 | 2. gece (%100) | 4. gece (%96) | 6. gece (%86) | ~%0 |

MASTER P3 hedefi (ilk mekân 4–7. gece, satır 87) karşılanır; harita 2. gecede açılır ve H-02'deki ikinci kademe ($1.900 paket) 4–6. gecede dolmuş olur. Model notu: garanti-hile, oyun başına ceza = o oyunda o gece kazanılan net + bahsin %5'i (MASTER kuralı) ile hesaplandı; gerçekçi insan reflex başarısı %55'in altında olursa tempo ~%30 yavaşlar (duyarlılık simde doğrulandı: reflex %50 → mekân medyanı değişmez, hazır kasa 8. gece %76). Bu değerler BALANCE'a işlenip `tools/balance/night_sim.py` ile Unity içi Monte Carlo tekrar koşulmalıdır.

### 6.2 İlk mekân gecesi (D-03)

| Anahtar / alan | Mevcut | Öneri | Gerekçe |
|---|---|---|---|
| Hi-Lo `handleFactor` | 1,2 (`EconomyBalanceDefaults.cs:61`, BALANCE Bölüm 4) | **1,8** | r4'teki 1-masa senaryosunu D-03'e çeker (aşağıdaki tablo). Geç oyunda etki oransal aynıdır; `handleCapPerCustomer` 800 kumarbazı kırpar, taşma sınırlı. |
| Krupiye maaş aralığı | $30–80 (katalog `StaffRole`; `StaffGenerator.cs:95-113` yetenek/sadakat ağırlığı 0,7/0,3) | **$30–65** | Yetenek 5 krupiye $80 ile 1 masanın gelirini tek başına yiyordu; 65 tavanı 2-masa senaryosunda bile kârı korur. |
| Hırsızlık tutarı yüzdesi | Maaşın %30–70'i (`StaffNightCalculator.cs:255`) | **%15–35** | Hırsızlık maaşla ölçekleniyor; ilk gecede −$35 yerine ~−$12–18 bandı. |
| Hırsızlık zamanlaması | İlk geceden itibaren aktif | **Mekândaki ilk 2 gece muaf** (gizli özellik ortaya çıkmadan ceza yok, MASTER:343) | Oyuncu kadrosunu tanımadan cezalandırılmasın; P5 "kaybedince nedenini söyleyebilmeli" ilkesine uygun. |
| Kira (tier 1) | $20/gece | **$20 (koru)** | BALANCE örnek gecesiyle aynı. |

**Beklenen ilk gece neti (rep 20, Liman ×0,9, ev %5; hesap `BALANCE.md` Bölüm 2 formülleriyle):**

| Senaryo | Mevcut değerlerle | Öneriyle |
|---|---|---|
| 1 masa, yetenek 3 krupiye ($55) | −$9 (hırsızlıkta −$44) | **+$23** |
| 1 masa, yetenek 1 krupiye ($30) | +$14 | **+$46** |
| 2 masa, yetenek 3 krupiye ×2 | +$1 … +$11 | **+$45 … +$65** |
| 2 masa, yetenek 5 krupiye ($69–80, r4 profili) | −$60 (r4 gerçeği) | **+$15 … +$49** (hırsızlık muafiyetiyle ilk 2 gece) |

D-03 aralığı (+$20–60) 1-masa açılışında da, ucuz/pahalı krupiyede de büyük ölçüde tutturulur; iki masaya çıkış erken genişleme ödülü olarak belirginleşir. Plan'a eklenecek gece tahmini satırı (H-20) bu hesabı oyuncuya gösterir.

### 6.3 Dokunulacak dosyalar (ekonomi paketi)
`Assets/_Project/ScriptableObjects/BalanceConfig.asset` (oranlar/pencereler), `Assets/_Project/Scripts/Simulation/EconomyBalanceDefaults.cs` (handle), `Assets/_Project/Scripts/Simulation/StaffNightCalculator.cs` (hırsızlık %), `Assets/_Project/Scripts/Simulation/StreetNightCalculator.cs` (catch formülü), `Assets/_Project/Scripts/Simulation/StreetNightFlow.cs` (toplam el tavanı), `Assets/_Project/Scripts/Simulation/StaffRoleDefaults.cs` (krupiye WageMax, satır 15) ve üretilen katalog asset'leri, barbut default varyantı için `Assets/_Project/Scripts/Simulation/StreetGameRules.cs`, `docs/BALANCE.md`, `tools/balance/night_sim.py` + ilgili cfg.

---

## 7. Önceliklendirilmiş uygulama planı

İş paketleri çakışmasızlık için dosya sahipliğiyle ayrıldı. `SceneBuilder.cs`'ye dokunan paketler sıralıdır (tek sahip kuralı bu dosyada korunur); yeni view dosyaları paketi kilitlemez.

| Paket | İçerik (bulgular) | Dokunduğu dosyalar | Efor | Paralellik |
|---|---|---|---|---|
| **P1 — Görünürlük yaması** | H-01 (MilestoneManager ×2 sahne), H-14 (CityMap düğmesi), H-16 (sonuç rengi), H-21 (rapor DisplayName + sonraki hedef satırı), H-24 (toast kuyruğu) | `Editor/SceneBuilder.cs` (sahne kurulum satırları + Plan düğmesi), `UI/Street/StreetPlayPanel.cs` (renk), `UI/MiniGamePlayerHost.cs` (renk), `UI/NightReportPanel.cs`, `UI/PlanPanelController.cs` (düğme), `UI/ToastView.cs` | S | Önce bu paketteki SceneBuilder işi; diğer paketler SceneBuilder'a dokunmazsa paralel gider |
| **P2 — Ekonomi sayıları** | Bölüm 6 tamamı (H-05/H-13 sayısal kısım) | Bölüm 6.3'teki dosyalar + `docs/BALANCE.md` | S | P1'den bağımsız, hemen başlanabilir; BALANCE değişikliği tek commit |
| **P3 — Hile akışı onarımı** | H-05 mekanik (garanti yön + kart değişimi), H-06 (barbut tahmin butonları), H-23 (Space çakışması) | `Simulation/StreetNightCalculator.cs`, `Simulation/StreetNightFlow.cs`, `UI/Street/StreetPlayPanel.cs`, `MiniGames/HiLoSession.cs` (swap API), `MiniGames/Street/StreetHiLoSession.cs`, `Managers/NightController.cs` (tuş modu şartı) | M | P2 ile çakışmaz (farklı dosyalar; `StreetNightFlow` P2'de de var — P2/P3 aynı kişide sıralı) |
| **P4 — Sokak sahnesi + mini masa** | H-03, H-04, H-07, H-08, H-09, H-22 + Bölüm 5.1–5.3, 5.5 | **Yeni:** `UI/Street/StreetSceneView.cs`, `UI/Street/StreetMiniTableView.cs`, `UI/Street/StreetTimingBarView.cs`, `UI/Street/StreetGoalProgressView.cs`; **revize:** `Editor/SceneBuilder.cs` (BuildStreetPlayPanel→BuildStreetScene hotpost'ları), `UI/Street/StreetPlayPanel.cs` (iskelet oradan beslenir) | L | P3 API'sinden sonra; SceneBuilder sahipliği P1'den devralınır. ART STR-001…008 teslimi bu paketin ön şartıdır (üretim paralel gidebilir) |
| **P5 — Mekân görselleştirme + masaya oturma** | H-10, H-11, H-12 + Bölüm 5.4, H-25 (kısa vade taşıma modu) | **Yeni:** `UI/Build/CustomerNightView.cs`, `UI/MiniGames/VisualMiniGameViews.cs`; **revize:** `UI/MiniGamePlayerHost.cs`, `UI/Build/ItemPlacementView.cs`, `UI/Build/VenuePlacementSync.cs`, `Editor/SceneBuilder.cs` (BuildMiniGameHostPanel) | L | P4'ten bağımsız; yalnız SceneBuilder çakışması için P4 ile sıralı. Kart sözlüğü düzeltmesi (H-10 S kısmı) P1'e çekilebilir |
| **P6 — Öğretici (Necmi)** | H-15; H-02 kartındaki Necmi balonu | **Yeni:** `UI/Street/NecmiTutorialDirector.cs`; küçük hook: `UI/Street/StreetPlayPanel.cs` (durum olayları), `Editor/SceneBuilder.cs` (NPC yerleştirme — P4 içinde konumlandırılırsa ayrı dokunuş gerekmez) | M | P4 ile birlikte (aynı sahne); STR-005 ön şart |
| **P7 — CityMap haritası** | H-18 | `Editor/SceneBuilder.cs` (BuildCityMapScene'e bg), `UI/CityMap/CityMapPanel.cs` (pinler/kilit kartı) | M | P1/P4'ten sonra SceneBuilder sırası; `map_city_overview.png` hazır |
| **P8 — Karakter yaratma cilası** | H-19 | `UI/CharacterCreation/CharacterCreationPanel.cs`, `Editor/SceneBuilder.cs` (Creation panel metinleri) | S–M | Tamamen paralel (kimseyle çakışmaz) |

Önerilen sıra: **P1 + P2 + P8 aynı anda** (birkaç saat içinde "hedef görünür + ekonomi doğru + yaratma anlaşılır" kazanımı) → **P3** (hile mekaniği) → **P4 + P6** (sokak yeniden tasarımı, ART üretimiyle paralel) → **P5 / P7**. Her paketin kabul ölçütü: ilgili H maddesindeki ekran görüntüsü tekrarı + smoke turu (r5) ile `BALANCE.md` Bölüm 13 temposunun (mekân alımı medyan 4–7. gece) simülasyonla doğrulanması.

---

## 8. Kapsam dışı / doğrulama notları

- Bu inceleme ekran görüntüsü ve kod üzerinden yapıldı; reflex zamanlamasının gerçek insan başarısı, seslerin algısı ve 60. gece sonrası akış canlı oynanarak doğrulanmalıdır (özellikle H-05'teki Good penceresi önerisi).
- r4 yazılı raporu dalda bulunmadığı için r4 sayıları yalnız proje sahibi bildirimi + ekran görüntüsüyle verildi; r5 turunda sokak 8-gece koşusunun günlüğüyle birlikte teyit edilmelidir.
- D-15 (rakip büyüme modeli) onay beklediği için H-18 sıralama önerisi sunum katmanıyla sınırlı tutuldu.
- Karar olaylarının açılması (Dalga 2, D-06) bu belgenin kapsamı dışındadır; H-15 öğreticisi karar kartı istemez, yalnız sokak NPC balonlarıyla çalışır.

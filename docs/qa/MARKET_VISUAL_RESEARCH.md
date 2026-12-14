# House Edge — Piyasa Görsel Araştırması (MARKET_VISUAL_RESEARCH)

> Tarih: 15 Aralık 2026 · Soru (proje sahibi): "Piyasadaki bu tarz çok tutan oyunlar nasıl yapmış, görsel açıdan bak; bizim eski görüntüler çağ dışıydı, piyasadaki oyunları gör."
> Kapsam: 14 oyun (3 kategori) + Steam kapsül/mağaza deseni. Erişim tarihi tüm URL'lerde: **15 Aralık 2026**.
> Kaynaklar: Steam mağaza sayfaları, inceleme metinleri (Polygon, GameSpot, Game Informer, IGN vb.), Steam review sayıları, satış bildirimleri (Playstack/Alinea/Wikipedia üzerinden ikincil), kapsül görsellerinin doğrudan ölçümü.

## 0. Yöntem ve dürüstlük notu (ne gördüm, neyi metinden aldım)

- **Doğrudan görsel olarak gördüm:** (1) House Edge'in 21 hedef referansından 3'ü bu turda yeniden açıldı (tier2 kulüp kesiti `…19.11.44 (5).jpeg`, tier1 kesiti `…19.11.44 (6).jpeg`, build modu `…19.11.44 (8).jpeg`); öteki 18 referans ve ölçümleri `docs/qa/ART_DIRECTION_REVIEW.md` §2–§4'ten alındı (o doküman 21/21 referansı tek tek görüp Pillow ile ölçmüş). (2) Sekiz oyunun Steam **header kapsül** görseli indirildi, `read` ile bakıldı ve Python+Pillow ile ölçüldü (§5): Balatro, Dave the Diver, Schedule I, Two Point Hospital, Luck be a Landlord, Buckshot Roulette, Cult of the Lamb, Liar's Bar.
- **Metinden aldım (görsel kanıtı yok):** Oyun içi ekranların (HUD yoğunluğu, kamera, juice) betimlemeleri mağaza açıklamaları, inceleme metinleri ve oyuncu yorumlarından derlendi. Katsayı/boyut gibi sayılar yalnızca kapsül ölçümünde ve House Edge dokümanlarında verilmiştir; piyasa oyunları için "HUD %X" gibi uydurma sayılar **verilmemiştir**, yerine metin kanıtı olan nitel desenler yazılmıştır.
- **Satış sayıları:** Valve resmi satış açıklamaz. "X milyon kopya" ifadeleri ya yayıncı/geliştirici bildirimi (kaynağında belirtildi) ya da review×20–40 Boxleiter tahmini (aralık olarak belirtildi); ikisi birbirine karıştırılmamıştır.
- Unity açılmadı; gerçek fare/klavye kullanılmadı. Bu doküman yalnız rapor + web araştırmasıdır.

---

## 1. Özet tablo (14 oyun)

| # | Oyun | Tür | Kanıt (15 Ara 2026) | Görsel kimlik tek satır | House Edge'e yakınlığı |
|---|---|---|---|---|---|
| A1 | Two Point Hospital | İzometrik yönetim/tycoon (3D) | Steam: Very Positive, 23.998 inceleme, %92 | Aardman hamuru 3D, büyük kafa karikatür, pastel + doygun | **Yüksek** — kamera/HUD dersleri |
| A2 | Two Point Campus | İzometrik yönetim (3D) | Hospital ile aynı dil; incelemeler "aynı UI" diyor | Hospital'ın aynısı, kampüs teması | Yüksek (aynı aile) |
| A3 | Tavern Master | İzometrik han tycoon (3D) | Steam English Very Positive 5.336 (%91); toplam ~13k | Düşük poli 3D, sıcak ahşap, "cozy" | Yüksek — diorama hissi |
| A4 | Honey, I Joined a Cult | Üstten tycoon (2D) | Steam Mostly Positive, 1.378 (%73) | Prison Architect çizgisi, kocaman kafa/pointsuz chibi, 70'ler | Yüksek — chibi oranı |
| A5 | Big Ambitions | İş tycoon/RPG (3D izometrik) | 1.0: 28 Ağu 2026; English Very Positive ~6.015 (%91) | Modern stilize 3D, şehirde yürüme + işletme | Orta — ölçek dersi |
| A6 | Dave the Diver | Macera + restoran yönetimi (2D piksel) | 5M+ kopya (Kas 2024 bildirimi); 51.927 English %96 | Piksel art, gündüz dalış/gece restoran, telefon UI | **Yüksek** — günlük döngü/minigame |
| A7 | Schedule I | 3D aksiyon/tycoon (EA) | 296.716 inceleme %97; ~8M kopya, ~$125M (Alinea, May 2025) | Düşük poli 3D karikatür, mor neon grow-op | Orta — neon gece paleti |
| B1 | Balatro | Poker roguelike | 202.818 inceleme %97,8; 5M+ kopya (Oca 2025, Playstack) | CRT shader, likit arka plan, kart fiziği | **Çok yüksek** — kumar juice'u |
| B2 | Liar's Bar | Multiplayer bar oyunu (3D) | ~49.152 inceleme (tahmin 983K–2M kopya); pik 113.798 oyuncu | El çizimi 3D, bulanık hayvan karakterler, loş bar | Orta — sokak masası gerilimi |
| B3 | Luck be a Landlord | Slot roguelike (2D piksel) | Steam'de Very Positive; sayısı bu turda doğrulanmadı | Teletext piksel, tek ekran slot makinesi | Yüksek — slot kabini dili |
| B4 | Buckshot Roulette | Masa korku oyunu (3D) | 4M kopya (Ara 2024 bildirimi); 113.512 inceleme tahmini | Diegetic UI, lo-fi doku, neredeyse HUD'suz | Orta — minimal UI sınırı |
| B5 | Card Shark | Kart hilesi macerası (2D) | Steam Very Positive, 2.900+ inceleme (Kas 2025) | Monoprint baskı, 18. yy yağlı boya, kukla animasyon | Düşük — teknik ilham |
| C1 | Cult of the Lamb | Roguelike + tarikat yönetimi (2D) | 123.656 inceleme %96; 7M birim (Nis 2026, Wikipedia) | Hikâye kitabı çizimi, sevimli+gore, bouncy animasyon | **Yüksek** — UI övgüsü/juice |
| C2 | Cassette Beasts | Yaratık toplama RPG (2.5D) | English Overwhelmingly Positive 6.249 (%95) | 80'ler retro, 2D sprite/3D dünya, kaset temalı UI | Orta — 80'ler teması |
| C3 | Good Pizza, Great Pizza | Mobil restoran sim | 200M+ indirme iddiası (Fandom wiki — zayıf kaynak); 4,7★ | Çizgi film 2D, tek bakışta okunan sipariş UI | Orta — mobil dersler |

---

## 2. Kategori A — Doğrudan benzer izometrik tycoon/management

### A1. Two Point Hospital (Two Point Studios/SEGA, 2018) — 3D izometrik kesit
- **Neden tuttu:** Theme Hospital mirası + mizah; incelemeler "UI might be the best part" (Kinglink) ve "clean UI" (Polygon) diyor. Steam Very Positive 23.998 (%92).
- **Görsel stil (metin kanıtı):** Game Informer: "exaggerated Aardman Animations influence"; GameSpot: "bright colours and characters with big, bulbous heads". 3D ama hamuru/cartoon: ince kontur yerine hacim+gölge, pastel zemin + doygun vurgu.
- **Kamera/kompozisyon:** Üstten/izometrik bina kesiti; oda oda büyüyen diorama. Oyuncu tek binayı değil odayı tasarlar; kamera bina dışını değil iç mekânı gösterir — House Edge referansının "kesit diorama" dilinin 3D karşılığı.
- **UI düzeni:** Polygon: "smartly designed overlays, menus and data screens"; Kinglink: "wealth of tooltips… almost nothing is confusing"; GameSpot: "colourful graphs and floor charts". Yani HUD sayısı az, bilgi grafik/overlay katmanında. Reddit'te tersi görüş de var ("mobile aesthetic… ported to PC" eleştirisi) — yani kapsül dili mobil/tablet kökenli, PC oyuncuları bir kesimde yabancılaştırıyor.
- **Juice:** Hastalıkların görsel temsili (ampul kafa) + tedavi makineleri animasyonu + hayalet süpürme gibi gag'ler. Kinglink: "enjoyable to just watch characters move around".
- **İlk 5 dk:** Mission bazlı onboarding, yıldızla açılan odalar (GameSpot). Yeni oyuncu ilk dakikada tek oda + tek hastalık görür; ekran boş değil ama sade.

### A2. Two Point Campus (2022)
- TheGamer: "classic Two Point art style… better lighting" (Museum karşılaştırması); IGN: "visual style… almost identical to Hospital… makes everything very readable". Ders: **aynı motor+aynı UI dili seri boyunca korunuyor**; marka = stil sürekliliği. UI eleştirisi: "buried info" (IGN: notların neden düşük olduğunu bulmak zor) — HUD azlığı bilgi gömmeye dönüşürse sorun.

### A3. Tavern Master (Untitled Studio, 2021) — düşük poli 3D
- **Kanıt:** Steam English Very Positive 5.336 (%91). YouTube incelemesi: "art style quite lovely… detail on all the textures, especially the walls, floors and furniture… atmosphere rounded up by sounds of a bustling tavern".
- **Kompozisyon (metin):** Küçük odadan çok katlı dev haneye büyüme; dekorasyon özgürlüğü (her şey gün 1 açık sandbox modu dahil). House Edge R-16/R-20'deki "çok odalı kesit + her masada insan" hissinin 3D karşılığı; fark: Tavern Master'da kamera bina kabuğunu da gösterir, House Edge referansı kesit (duvar üstü açık).
- **Ders:** "Cozy" hissi doku detayından değil sıcak ışık + ahşap palet + kalabalık sesten geliyor. Bizim RP-5 (ışık+kalabalık) ile aynı eksen.

### A4. Honey, I Joined a Cult (Sole Survivor/Team17, 2022) — 2D üstten
- **Kanıt:** Steam Mostly Positive 1.378 (%73) — piyasa ortalamasının altında; buna rağmen görseli övülüyor. Save or Quit: "top down perspective… oversized heads, tiny round hands and no legs. Despite their simplicity the characters are very expressive".
- **Ders (chibi oranı):** Karakterin bacağı/yüz detayı yok; ifade kafa hareketinden geliyor. House Edge referans chibi'si (nokta göz, küçük gövde) bu aileye yakın — "bacak yok" değil ama oran aynı: kafa gövdenin ~1/3–1/2'si.
- **Uyarı:** İncelemeler "late game hollow, fiyat dengesi" diyor; görsel iyi ama içerik sığsa tutmuyor. Görsel tek başına kurtarmaz.

### A5. Big Ambitions (Hovgaard, EA 2023 → 1.0 Ağu 2026)
- Steam etiketleri: Management/Economy/Isometric/3D. English Very Positive ~6.015 (%91). Görsel betimleme metinden: modern stilize 3D şehir, sokakta yürüme + işletme içi.
- **Ders:** Tycoon'da "sokak + içeride işletme" iki ölçek bir arada çalışıyor (Schedule I ile aynı aile). House Edge sokak sahnesi (R-03/R-18) bu dersi kullanıyor: sokak dioraması ayrı, mekân kesiti ayrı.

### A6. Dave the Diver (MINTROCKET, 2023) — piksel 2D, iki modlu döngü
- **Kanıt:** 5M+ kopya (Kas 2024 bildirimi, Wikipedia); English 51.927 (%96). Unity case study: "2D pixels and 3D art blend", URP + Shader Graph + Cinemachine (kamera "shooting location" gibi kurgulanmış).
- **Kompozisyon:** Gündüz yan görünüm dalış (sahne %100, HUD oksijen/yük), gece restoran üstten yönetim. İki modda da kamera tek odaklı; UI telefon metaforu (Naavik: "smartphone metaphor removes learning curve") — kilitli uygulamalar içerik zenginliğini oyunsuz göstermeden ima ediyor.
- **Juice:** ~20 dk piksel ara sahne + her yeni gün kısa tekrar klipleri (yeni yemek, VIP sunumu). Yani "ilk kez" anları görsel ödülle işaretlenmiş.
- **House Edge karşılığı:** Gündüz sokak / gece mekân döngüsü Dave'in gündüz/gece döngüsünün aynısı; ders: geceye geçiş bir **sahne geçişi + kısa kutlama klibi** ile ödüllendirilmeli, düz panel değişimi değil.

### A7. Schedule I (TVGS, 2025 EA) — düşük poli 3D
- **Kanıt:** 296.716 inceleme %97; pik 459.075 eşzamanlı (6 Nis 2025); ~8M kopya/~$125M (Alinea tahminleri, basın). Kapsül ölçümü §5.
- **Görsel (metin + kapsül):** Mor neon grow-op arka planı + önde büyük karikatür yüz ve tabanca (kapsülde doğrudan görüldü). 3D karakterler orantısız/büyük kafa, düz renk + sert gölge.
- **Ders:** Konu tartışmalı olsa da **gece neon + sıcak yüz vurgusu** formülü kapsülde bile çalışıyor. House Edge tier2 mor neonunun piyasa karşılığı bu.

---

## 3. Kategori B — Kumarhane/kart/şans temalı hitler

### B1. Balatro (LocalThunk/Playstack, 2024) — piyasanın görsel dersi en güçlü oyunu
- **Kanıt:** 202.818 inceleme %97,8; 5M+ kopya bildirimi (Oca 2025); Apple Design Award 2025 (Crosley tasarımı analizi).
- **Stil:** CRT tarama çizgisi + likit (dalgalanan) arka plan + eğri ekran vignette'i — hepsi tek fullscreen shader (DEV analizi: "one shader as branding"). Kart sanatı tarama çizgisine göre tasarlanmış piksel art.
- **Juice (metin kanıtı, Crosley):** Skor olayında 5 katman üst üste: kart tilt/fizik → sayı makara animasyonu → ekran sarsıntısı (skor büyüklüğüyle ölçeklenen) → renkli parçacık patlaması → yükselen perde sesleri. "Remove the animation and sound and you're left with a calculator."
- **Kompozisyon:** Ekranın çoğu masa/arka plan; bilgi tek bakışta: sol skor paneli, altta 8 kart eli, sağda jokerler. HUD sayısı az ama **her sayı animasyonlu**.
- **House Edge dersi (en kritik):** Kumar oyununda kazanç anı bir "sayı animasyonu + ekran tepkisi + ses" paketidir. Bizim R-09/R-13/R-21 referanslarındaki "+$15/+ $20 yeşil yüzen etiketler", "CASH OUT parıltıları" aynı dersin hafif hâli; RP-5 juice paketi bunu karşılamalı (bkz. MR-07).

### B2. Liar's Bar (Curve Animation, 2024 EA) — 3D bar, hayvan karakterler
- **Kanıt:** ~49K inceleme tahmini (983K–2M kopya aralığı, Boxleiter); pik 113.798 oyuncu (GameRant). YouTube inceleme (2026): "bar setting and art style really cool… UI clarity… high pressure moments feel really cool".
- **Stil:** El çizimi görünümlü 3D, loş bar, bulanık hayvan karakterler (kapsül: koyu kırmızı-kahve zemin, L=65, sat 0,51 — ölçüldü).
- **Kompozisyon:** Birinci şahıs masa; rakibin yüzü + masadaki kart/zar. HUD yok denecek az; bilgi fiziksel nesnelerde.
- **Ders:** Sokak masası (Hi-Lo/Barbut/Üç kâğıt) sahnelerinde rakibin yüz tepkisi = gerilim. Bizim sokak operatörleri (Necmi) aynı işi görmeli; operatör yüz ifadesi/animasyonu RP-1'de eksik (bkz. MR-12).

### B3. Luck be a Landlord (2021) — piksel slot roguelike
- **Kanıt:** Steam Very Positive (sayı doğrulanmadı); TouchArcade/GameBrain "simple but effective pixel art".
- **Stil (metin):** "chunky Teletext-esque pixel art" (Games Asylum); "you never see anything apart from the slot machine screen" (3rd-strike).
- **Kompozisyon:** Tek ekran slot makinesi; semboller tek bakışta ayırt edilebilir olmalı (her inceleme bunu vurguluyor). Seçenekler: font/boyut/renk şeması ayarı (Games Asylum options menu).
- **Ders:** Slot kabininde (bizim R-12 Lucky Slots) sembol okunabilirliği > süs. Semboller büyütülemiyorsa kabin büyütülür; RP-3 slot yüzeyi bunu yapmalı.

### B4. Buckshot Roulette (Mike Klubnika, 2024) — masa korkusu, HUD'suzluk sınırı
- **Kanıt:** 4M kopya bildirimi (Ara 2024); 113.512 inceleme tahmini aralığı (2,3M–4,5M). DEV analizi: "diegetic UI became the graphics… shotgun shells, defibrillator box, cigarettes be the UI".
- **Stil:** Lo-fi PS1 dönemi korku dokusu, koyu endüstriyel gece kulübü (kapsül ölçümü: L=44,3, siyah %59 — en karanlık kapsül).
- **Ders / sınır:** HUD'suzluk ancak oyun tek masa + tek karar ise çalışır. Tycoon'da (çok kaynak, çok oda) Buckshot modeli uygulanamaz; uygulanabilir kısmı "bilgiyi nesnenin üstüne yaz" (örn. makinenin üstünde günlük kazanç etiketi) — bkz. MR-13. Kapsül dersi: karanlık kapsül bile **tek korkunç yüz + tek nesne** ile okunuyor (ölçüldü flat3 %69).

### B5. Card Shark (Nerial, 2022) — monoprint 18. yy
- **Kanıt:** Steam Very Positive 2.900+; Metacritic 80. IGN: "hand-drawn art… monoprinting… baroque/rococo oil painting look"; TheSixthAxis: "paper puppets… close-ups of hands".
- **Ders:** Teknik (monoprint) tek başına kimlik olabiliyor; House Edge'de karşılığı yok ama "el + kart yakın planı" mini oyunlarda (R-13 kartlar) aynı yakın-plan dramatizasyonu kullanılabilir (bkz. MR-08).

---

## 4. Kategori C — Güçlü görsel kimlik (80'ler/retro/neon + UI övgüsü)

### C1. Cult of the Lamb (Massive Monster, 2022) — UI'ı övülen yönetim oyunu
- **Kanıt:** 123.656 inceleme %96; 7M birim (Nis 2026). Steam incelemesi: "Interface design… sharp and responsive, with no fat whatsoever"; "most well crafted visual styles".
- **Stil:** "picture book-esque" (Polygon), "best New Yorker cartoon" (Eurogamer), sevimli hayvan + eldritch korku. Karakterler bouncy animasyonlu.
- **Kompozisyon:** Yönetim ekranında üstten kamp; bilgi kartları kenarda, sahne ortada. İki mod (zindan aksiyonu / kamp yönetimi) de aynı karakter dilini koruyor.
- **Ders:** "No fat" = her panelin tek işi var. Bizim r5 sorunumuz (rapor %92 boş, PlanPanel metin listesi) tam tersi. Cult'un yönetim ekranı = referans R-17'nin piksel karşılığı: sahne dolu, kartlar kenarda, buton dili tek tip.

### C2. Cassette Beasts (Bytten, 2023) — 80'ler kaset teması
- **Kanıt:** English Overwhelmingly Positive 6.249 (%95); Metacritic eleştirmenleri: "art and graphics beautiful… pixel art pops".
- **Stil:** 2.5D piksel (2D sprite/3D dünya), "retro 80s design feels like warm blanket" (eleştirmen). UI kaset metaforu; bir incelemede UI "inconsistent" eleştirisi + Medium'da Figma redesign denemesi bile var — yani tema güçlü ama UI tutarlılığı ayrıca çalışılmalı.
- **Ders:** 80'ler teması = **nesne metaforu** (kaset, kalem iksir). House Edge'de karşılığı: gazete (R-07), telefon/afi ş, neon tabela — tema nesnelerde yaşar, fontta değil. Limelight her yerde kullanımı bu yüzden yanlış (bkz. KP-10).

### C3. Good Pizza, Great Pizza (TapBlaze, mobil) — tek bakış UI
- **Kanıt:** İndirme iddiası zayıf kaynak (Fandom wiki 200M); 4,7★ yönetimi güvenilir sinyal. İncelemeler: "clean and intuitive UI… visual feedback satisfying".
- **Ders:** Sipariş balonu + tezgâh iki bölgeli kompozisyon; oyuncu gözü balon↔tezgâh arasında gidip gelir. Bizim sokak nokta balonu ("PLAY HI-LO") + tooltip aynı çift bölge desenini kullanmalı (VP-04 ile uyumlu).

---

## 5. Kapsül ölçümü (bu turda Pillow ile ölçüldü) + mağaza deseni

Sekiz kapsül indirildi (`%TEMP%\opencode\market\*_header.jpg`, 460×215 → 184×69'a küçültülüp ölçüldü) ve 6'sı gözle bakıldı.

| Oyun | L (parlaklık) | Sat | İlk-3-renk % | Kapsülde görülen kompozisyon (gözle) |
|---|---|---|---|---|
| Balatro | 78,3 | 0,551 | 33,2 | Logo harfleri kartların üstünde; kırmızı likit duman; tek vurgu rengi kırmızı |
| Dave the Diver | 134,8 | 0,523 | 34,3 | Sol yarım dev karakter, sağ büyük blok logo; açık mavi zemin |
| Schedule I | 75,1 | 0,504 | 29,8 | Sağ dev yüz + tabanca, sol logo; mor neon arka plan |
| Two Point Hospital | 127,2 | 0,504 | 27,6 | Açık/turkuaz zemin (ölçüldü; görsel bakılmadı) |
| Luck be a Landlord | 101,2 | 0,489 | 48,1 | Logo, slot sembolleri ızgara zeminin üstünde (gözle) |
| Buckshot Roulette | 44,3 | 0,261 | 69,2 | Sol korkunç maske, sağ logo, ortada tüfek (gözle) |
| Cult of the Lamb | 100,6 | 0,211 | 35,1 | Üstte logo, altta kalabalık tarikat + ortada kırmızı alan (gözle) |
| Liar's Bar | 65,0 | 0,510 | 48,2 | (ölçüldü; görsel bakılmadı) |

**Ortak desenler (ölçüm + kapsül rehberleri: Velato, SeeIndie, SteamPageAnalyzer 98 top-seller analizi, Immutable):**
1. Logo en büyük öğe; 231 px küçük kapsülde bile okunuyor (Steam resmi kuralı; SeeIndie). İnce font/dekoratif harf küçük boyda kayboluyor — **Limelight logo riski** (§7 MR-03).
2. Tek odak: ya bir yüz (Schedule I, Dave) ya tek korkunç maske (Buckshot) ya logo (Balatro). 98 top-seller analizinde yüzlü kapsül %20, figürlü %41; "her zaman yüz" kuralı değil, **karakter satan türde yüz** kuralı.
3. Kontrast: açık zemin üstüne koyu logo (Dave L=135) veya koyu zemine açık logo (Balatro kırmızı üstünde beyaz). İki ucu da çalışıyor; ortası (koyu üstüne koyu) çalışmıyor.
4. Kapsül ≠ oyun içi ekran görüntüsü: hit kapsüllerinde HUD yok; logo + tek sahne var. Bizim ana menü/R-11 dili ("logo + sahne + 2 buton") bu yüzden doğru yönde.
5. Buckshot hariç hepsinde sat ≥ 0,48 (doygun); Buckshot'ın düşüklüğü korku türünde kasıtlı. **House Edge kapsülü doygun tarafta olmalı** (neon gece + altın logo).

---

## 6. ORTAK DESENLER — "Normal ve profesyonel hissettiren" kurallar

> Piyasa oyunlarında tekrar eden, metin/ölçüm kanıtı olan 14 kural. Sayılar House Edge referans ölçümlerinden veya kapsül ölçümünden gelenler için verilmiştir; piyasa oyununa sayı atfedilmemiştir.

| # | Kural | Kanıt (hangi oyun/doküman) |
|---|---|---|
| KP-01 | Sahnede HUD sayısı az, bilgi katmanlı: ana kaynaklar üstte tek grup, detay overlay/panelde. | Two Point (Polygon "overlays"), Cult ("no fat"), House Edge ref R-17 kapsül grubu |
| KP-02 | Diorama ekranın tam kenarına dayanmaz; kenar payında zemin rengi görünür, sahne nefes alır. | Ref R-16/R-20 %75–80; Tavern Master kesit (metin) |
| KP-03 | Kalabalık = canlılık kanıtı. Boş mekân ekranı "bitmemiş" okunur; her masada en az 1 figür. | Ref R-17 (12 chibi), Tavern Master, Schedule I metinleri; r5'te 0–2 chibi = KALDI sebebi |
| KP-04 | Karakter oranı tek tip: kafa gövdenin belirgin kısmı, bacak detayı yok denecek az; ifade kafa/beden hareketinden. | Honey (Save or Quit), Two Point (bulbous heads), ref chibi 82–110 px |
| KP-05 | Tek aksan reng + tek zemin reng ailesi; uyarı/kazanç renk kodları sabit (yeşil kazanç, kırmızı kayıp/tehlike). | Balatro (el rengine göre artan vurgu), ref paleti (ART §4.3), Liar's Bar |
| KP-06 | Kazanç anı paket: sayı animasyonu + renk flaşı + parçacık + ses aynı anda. Tek kanal yetmez. | Balatro Crosley 5 katman; ref R-13 CASH OUT parıltıları |
| KP-07 | Ekran sarsıntısı skorla ölçeklenir; küçük olayda küçük sarsıntı. | Balatro (Crosley katman 3); ref R-15 polis parlaması |
| KP-08 | Bilgi nesnenin üstünde chip/etiket olarak yaşar (diegetic): makine üstünde kazanç, kasada fiyat. | Buckshot (diegetic UI), ref R-17 "+$15/+$20" yüzen etiketler |
| KP-09 | Panel iki aileden biri: açık krem (chrome) veya koyu lacivert+altın çerçeve (modal). Karışık üçüncü aile yok. | Ref §4.3; Cult tek dil; Balatro CRT tek dil |
| KP-10 | Başlık fontu kalın geometrik sans, uppercase; dekoratif font yalnız logo/manşet. Gövde ≥22 px, HUD değeri ≥28 px (bizim kapı eşiği). | Ref font ölçümleri (ART §7); r5 16–21 px = KALDI |
| KP-11 | Buton dili 4 sınıf: altın birincil, yeşil başarı, kırmızı tehlike, krem ikincil. Metin rengi zemine göre sabit (yeşilde koyu, kırmızıda krem). | Ref buton ölçümleri; ART §6 kontrast tablosu |
| KP-12 | Modallar tek: arkası karartılmış sahne, başlık şeridi + X sağ üstte, içerik en az 2 bölge. Boş panel = KALDI. | Ref R-09 üç sütun; r5 rapor %92 boş = KALDI |
| KP-13 | Seçili durum görünür: altın sekme/çerçeve/tik. Seçili ayırıcı yoksa ekran "hangi moddayım" belirsizliği yaratır. | Ref R-19 GAMES altın sekme; r5 sekmeler aynı kahve = bulgu |
| KP-14 | Tema nesnede yaşar (gazete, kaset, telefon), her yazıda değil. Telefon/gazete metaforu öğrenme eğrisini kısaltır. | Dave telefon UI (Naavik), Cassette kaset UI, ref R-07 gazete |

**Ek kapı kurallarımız (dokümanlarımızda zaten var, piyasa ile tutarlı):** çakışma >0 px² = KALDI, opak placeholder kart = KALDI, aynı bilgi iki kez = KALDI, ham ID/test adı = KALDI (`VISUAL_GATE.md` §5). Piyasa oyunlarında böyle ekranlar hiç görünmüyor; fark, bizde QA turunda yakalanmaları.

---

## 7. HOUSE EDGE KARŞILAŞTIRMASI

Kaynaklar: `references/*.jpeg` (21), `docs/qa/ART_DIRECTION_REVIEW.md` (AD-01…26, iç palet §6, tipografi §7, kamera §9, juice §10), `docs/qa/SCREEN_REVIEW_r5.md` (VR-01…61), `docs/qa/VISUAL_GATE.md`, `docs/qa/VISUAL_PUNCHLIST.md` (VP-01…34, RP-1…RP-5 + YIP-1…6), RP-1…RP-5 değişiklikleri punchlist üzerinden (§2'de sahip kodları).

### 7.1 Yönümüz hangi piyasa oyunlarına yakın?

| House Edge öğesi (hedef) | Piyasa karşılığı | Uyum |
|---|---|---|
| Çok odalı izometrik kesit diorama + kalabalık (R-16/17/20) | Tavern Master (han kesiti), Two Point (oda kesiti) | **Yakın yön** — RP-1 doğru eksende; fark kesit (duvar üstü açık) vs 3D bina kabuğu |
| Krem kapsül HUD + LICENSED/City Rank rozetleri (R-17) | Two Point overlay düzeni, Cult "no fat" panel dili | Yakın — RP-2 (VP-07) doğru; kapsül grubu piyasa standardı |
| Gece raporu üç sütun + NET PROFIT kartı (R-09) | İki-noktası (Two Point) istatistik ekranları (metin) | Orta — format evrensel; bizim farkımız ham metin listesi (r5 %92 boş) |
| Sokak masaları + yüzen "+$" etiketleri (R-13/18) | Balatro juice, Liar's Bar masa gerilimi | Yakın — minigame yüzeyi (RP-3) Balatro dersini uygulamalı |
| Gün döngüsü: sokak/gündüz → gece mekân → rapor | Dave the Diver gündüz/gece döngüsü | **Çok yakın** — geçişin kutlanmaması tek eksik |
| Gazete (R-07) + diyalog kesiti (R-08) | Dave ara sahneleri, Cassette portreleri | Orta — şablon var, bağlama yok (AD-16) |
| Neon gece paleti tier2 (R-16 mor şerit) | Schedule I kapsül neonu, Buckshot karanlığı | Yakın — ama ışık henüz bağlı değil (AD-18) |
| Chibi karakterler | Honey/Two Point/Cult karakter dilleri | Yakın oran — fark ifade/animasyon (Cult bouncy) |

### 7.2 Nerede ayrışıyoruz? (r5 kanıtıyla)

1. **Modal boşluğu:** Piyasa modalları içerikle dolu (Cult, Two Point); bizde rapor panelinin %92,7'si, mini oyunun %84,7'si boş (`SCREEN_REVIEW_r5`). En büyük ayrışma bu.
2. **Placeholder kartları:** Piyasada hiç yok; bizde `#E6E6E6` kartlar ekranın %6,94'ü + STR plakaları. P6 dosyaları değiştirdi, yeni kareyle doğrulanmadı (VP-03/VP-28).
3. **Kamera/ölçek:** Piyasa dioramaları kenar paylı (%75–80); bizde tek masa 150 px, oda tam ekran (AD-01, VR-33). RP-1 bunu kapatıyor ama kare kanıtı yok.
4. **Yazı boyutu/kontrast:** Piyasa HUD değeri iri (ref 34 px); r5'te 16–21 px + 1,29:1 kontrast. VP-07/VP-16 kapsıyor.
5. **Balon çakışması:** Erken erişim oyunlarında bile bu sınıf hata görünmemesini bekleriz; bizde 11 ekranda tekrar (YIP-1/VP-01–02). Piyasa dersi: onboarding balonu modalın **dışında** kalır.
6. **Seçili durum:** Piyasada sekme/buton seçimi hep görünür; bizde 4 sekme aynı kahve (VR-47).
7. **Test artığı:** "Smoke Tester", `first_venue` ham ID'leri piyasada QA'da bile sızmaz; bizde 3 ekranda (VR-54/VP-15).

### 7.3 Hangi piyasa dersi planlarda henüz yok?

- **D1 — Kazanç anı "sayı rulmanı":** Balatro dersi: toplam sayı makara gibi döner, sonra flaş. RP-5'te cash pop + parçacık var ama **rulman sayaç animasyonu** yok (AD-20'de rapor sayacı kısmen var). MR-07.
- **D2 — Arka planın canlı olması:** Balatro likit, Buckshot/Schedule I neon flicker. Planlarda point light + flicker var (AD-18/§10) ama **arka plan hareketi/hue kayması** (tier değişiminde zemin rengi nabzı) yok. MR-09.
- **D3 — Kapsül/main art:** Punchlist ana menüyü (VP-09) kapsıyor ama **Steam kapsül seti** (header/small/library) üretilmemiş; logo Limelight ince — 231 px'te okunmaz (§5). MR-03.
- **D4 — Telefon/gazete metaforu ile hızlı öğretim:** Dave dersi. Planlarda gazete şablonu var (AD-16) ama ikonlu "BUGÜNÜN ÖZETİ" kartı (telefon bildirim dili) yok. MR-14 (sonra).
- **D5 — Rakip tepkisi:** Liar's Bar dersi. Sokak operatörünün elde kartı tutarken yüz/kafa tepkisi planlarda yok (RP-5 kalabalık var, tepki animasyonu yok). MR-12.
- **D6 — Sembolle öğretim:** Luck dersi: sembol = etiket. Katalog kartlarında etki çipleri planlanmış (VP-06) ama **sembolün üstüne hover ile 1 satır açıklama** yok. MR-05'e eklenebilir.

---

## 8. ÖNCELİKLİ ÖNERİLER (MR-01…MR-20)

> Öncelik: **ŞİMDİ** = r6/r7 kapısına girer (mevcut VP/RP işinin piyasa kanıtlı gerekçesiyle sıkılaştırılması) · **SONRA** = pahalı/ertelenebilir. Her madde: ekran, ne yapılacak, referans oyun, kaynak.

| ID | Öncelik | Ekran(lar) | Ne yapılacak | Referans oyun |
|---|---|---|---|---|
| MR-01 | ŞİMDİ (P0) | Tüm modallar (rapor, mini oyun) | Panel içi boşluk ≤ %55 kuralı kapıya ölçüm olarak girsin: modal zemin rengi oranı >%60 ise KALDI (zaten VISUAL_GATE (g); r6'da otomatik ölç). | Cult "no fat", ref R-09 |
| MR-02 | ŞİMDİ (P0) | Mekân (06/09/10/11) | Karede ≥8 chibi + her masada ≥1 oturan figür şartı: tier1'de bile ambient kalabalık (bar 2, giriş 1, masalar dolu). `VenueCrowdPlanner` ambient rol (VP-20). | Tavern Master, ref R-17 |
| MR-03 | ŞİMDİ (P0) | Ana menü + Steam kapsülü | Kapsül seti: header 460×215 + small 231×87 + library hero. Test: 231 px'de logo okunuyor mu (Limelight ince harf gerekirse logo sprite'ına geç). Tek yüz (Necmi/chibi) + altın logo + koyu lacivert zemin. | Dave/Schedule I kapsülü (§5 ölçüldü) |
| MR-04 | ŞİMDİ (P0) | HUD (tüm) | Kapsül değerleri rulman animasyonu: Cash değişince sayı 0,3 sn'de kayarak güncellensin + kapsül pop (AD-20). | Balatro sayaç dersi |
| MR-05 | ŞİMDİ (P0) | Build katalog (09) | Kart üstü etki çipleri + hover'da tek satır sembol açıklaması ("+12 Att. = çekicilik"). | Luck sembol okunabilirliği |
| MR-06 | ŞİMDİ (P0) | Mini oyunlar (08/13/14) | Kazanç paketi: sonuç satırı yerine kart üstü "+$X" yüzen etiketi + altın parçacık + ses aynı anda (Balatro 5 katman, hafif hâli). VP-12'ye ek. | Balatro, ref R-13 |
| MR-07 | ŞİMDİ (P0) | Rapor (12) | NET PROFIT sayısı 0→değer rulmanı (0,4 sn) + kart ölçek nabzı. AD-20'de vardı, VP-10'a ölçülebilir kabul olarak yaz. | Balatro, ref R-09 |
| MR-08 | ŞİMDİ (P1) | Sokak mini masa (05*) | Kart el + operatör eli yakın planı: kart 150×210 üstünde operatör parmağı/eli beat'i (Card Shark yakın-plan dersi). RP-3'e ek; pahalı olursa sonra. | Card Shark |
| MR-09 | ŞİMDİ (P1) | Mekân tier değişimi | Tier geçişinde zemin nabzı: global light rengi 1,2 sn lerp (AD-18 §10) + applied glow. Yeni iş yok, kabul kriterine "geçiş karesi" ekle. | Balatro arka plan nabzı |
| MR-10 | ŞİMDİ (P1) | Sokak (03/04/07) | Nokta kapsülü hover'da altın "PLAY …" balonu (R-18) + altında operatör kadrosu (1 operatör + 2 oyuncu chibi). VP-04'e ek. | Liar's Bar masa, ref R-18 |
| MR-11 | ŞİMDİ (P1) | Şehir haritası (08) | Rakip pinleri ikon-only; isim yalnız seçimde (VP-11 zaten var) — kabul ölçütü: etiket kesişimi 0 px² + kelime kesme 0. | Two Point overlay disiplini (metin) |
| MR-12 | ŞİMDİ (P1) | Sokak operatörleri | Operatör tepkisi: oyuncu kazanınca kafa eğme/göz kırpma beat'i (basit 2-frame). RP-5'e 1 günlük iş olarak ekle. | Liar's Bar |
| MR-13 | ŞİMDİ (P1) | Mekân makineleri | Diegetic etiket: her makine/masa üstünde küçük günlük kazanç chip'i ("+$120 bugün"). Buckshot/Luck dersi; HUD azaldıkça bilgi nesnede yaşar. | Buckshot diegetic, ref R-17 |
| MR-14 | SONRA | Ana döngü | Telefon bildirim kartı: gece özeti + ertesi gün ipucu tek kartta (Dave telefonu). Gazete (R-07) gelince ikinci katman; şimdi yapma. | Dave the Diver |
| MR-15 | SONRA | Karakter yaratma (02) | Podyum spot ışığı nabzı + saç/kıyafet kartonları hover zoom (Cult squash-and-stretch hafif hâli). VP-18 sonrası cila. | Cult of the Lamb |
| MR-16 | SONRA | Mekân tier 3 | Tier3'te sahne performansı: sahnede 1 figür + ışık süpürmesi (Tavern Master sahne). İçerik işi; RP-1 sonrası. | Tavern Master |
| MR-17 | SONRA | Dış sokak gece | Yağmur partikülü (AD-20 §10'da var) + neon yansıma — yalnız sokak karesi kapıya girerse değerlendir. | Schedule I gece neonu |
| MR-18 | SONRA | Kapsül A/B | İki kapsül varyantı (yüzlü / diorama) wishlist ile test — erken; önce MR-03 tek doğru kapsül. | SteamPageAnalyzer 98 kapsül analizi |
| MR-19 | ŞİMDİ (P0) | QA hijyeni | Kapı raporuna "piyasa kontrolü" satırı: her ekran için "hangi piyasa oyunu gibi duruyor?" tek cümle + en yakın kapsül/ekran URL'si. Ucuz, sahibe güven verir. | bu doküman §7 tablosu |
| MR-20 | ŞİMDİ (P1) | Rapor | Kalan ID/test adı taraması otomatik: `VISUAL_GATE` öncesi grep (`first_`, `Smoke`, `STR-`, `Unnamed`). Zaten (a)/(b) kapısı var; betiği YIP-5'e ekle. | r5 VR-54 dersi |

**"Sonra" gerekçesi:** MR-14/15/16/17 görsel cila/içerik işi; MR-18 istatistik işi. Bunlar VP-01…VP-34 ve RP-1…RP-5 kapanmadan sahibe gösterilecek oyunu kurtarmaz. Önce boşluk (MR-01), kalabalık (MR-02), modal çakışması (mevcut VP-01/02) ve placeholder (VP-03) kapanmalı.

---

## 9. Sonuç (tek paragraf)

Yönümüz piyasanın ana damarına oturuyor: kesit diorama (Tavern Master/Two Point), krem kapsül HUD (Cult'un "no fat" disiplini), gün/gece döngüsü (Dave), slot/minigame juice'u (Balatro) ve neon gece paleti (Schedule I). Eski görüntülerimizin "çağ dışı" görünmesinin sebebi P6 sonrası hâlâ bağlanmamış placeholder kartlar, %85–93 boş modallar, 2 chibi'li boş oda ve çakışan tutorial balonuydu — bunların hepsi RP-1…RP-5 + VP listesinde tanımlı; piyasa verisi bu listeyi doğruluyor ve yalnızca üç noktada genişletiyor: (1) kazanç anına rulman sayaç + 5 katman juice (MR-04/06/07), (2) bilgiyi nesnenin üstüne taşıyan diegetic etiketler (MR-13), (3) 231 px'te okunur kapsül seti (MR-03). Bu üçü r7 kapısına ölçüm olarak girerse ekranlar piyasadaki hitlerle aynı "normal ve profesyonel" hissi verir.

---

## 10. KAYNAKÇA (erişim: 15 Aralık 2026)

**Steam mağaza/sayı sayfaları**
- İki Nokta Hastanesi: https://store.steampowered.com/app/535930/Two_Point_Hospital (23.998 inceleme, %92)
- Tavern Master: https://store.steampowered.com/app/1525700/Tavern_Master (5.336 English %91)
- Honey, I Joined a Cult: https://store.steampowered.com/app/841190/Honey_I_Joined_a_Cult (1.378 %73)
- Big Ambitions: https://store.steampowered.com/app/1331550 (1.0 Ağu 2026)
- Dave the Diver: https://store.steampowered.com/app/1868140/DAVE_THE_DIVER (51.927 English %96); Wikipedia satış: https://en.wikipedia.org/wiki/Dave_the_Diver
- Balatro: https://store.steampowered.com/app/2379780 (202.818 %97,8); satış tahmini: https://gamestats.ai/steam-sales/2379780-balatro
- Liar's Bar: https://store.steampowered.com/app/3097560/Liars_Bar ; tahmin: https://www.steampageanalyzer.com/games/3097560
- Buckshot Roulette: https://www.steampageanalyzer.com/games/2835570 (113.512 inceleme aralığı)
- Card Shark: https://store.steampowered.com/app/1371720 (2.900+ inceleme)
- Cult of the Lamb: https://steambase.io/games/cult-of-the-lamb/reviews (123.656 %96); satış: https://en.wikipedia.org/wiki/Cult_of_the_Lamb
- Cassette Beasts: https://store.steampowered.com/app/1321440/Cassette_Beasts (6.249 English %95)
- Schedule I: https://markan.games/games/3164500 (296.716 %97); https://devindiegame.com/games/schedule-i.html (8M/~$125M Alinea)
- Tavern Master toplam inceleme/gelir tahmini: https://steam-revenue-calculator.com/app/1525700/tavern-master

**İnceleme/metın desenleri**
- Balatro juice/CRT: https://blakecrosley.com/guides/design/balatro ; https://dev.to/wlz/why-balatro-bet-on-love-and-lua-the-niche-stack-behind-a-5-million-copy-poker-roguelike-4ck7 ; https://devindiegame.com/articles/why-balatro-succeeded
- İki Nokta Hastanesi UI: https://www.polygon.com/reviews/2018/9/6/17828188/two-point-hospital-review-windows-pc-mac-linux ; https://kinglink-reviews.com/2019/02/04/two-point-hospital-review/ ; https://www.gamespot.com/reviews/two-point-hospital-review-laughter-is-the-best-med/1900-6416981/ ; https://gameinformer.com/review/two-point-hospital/a-b-right-place-right-time ; Reddit UI tartışması: https://www.reddit.com/r/TwoPointHospital/comments/94xa9i/
- İki Nokta Kampüsü: https://www.ign.com/articles/two-point-campus-review ; https://www.thegamer.com/two-point-museum-campus-versus-better-compared
- Dave telefon UI / URP: https://naavik.co/deep-dives/dave-the-diver-nexons-approach-to-fun-first/ ; https://unity.com/resources/dave-diver
- Luck be a Landlord: https://www.gamesasylum.com/2025/02/05/luck-be-a-landlord-review ; https://3rd-strike.com/luck-be-a-landlord-review ; https://toucharcade.com/2023/07/25/luck-be-a-landlord-mobile-review-iphone-ipad-android
- Buckshot diegetic UI: https://dev.to/wlz/why-buckshot-roulette-bet-on-godot-the-free-engine-behind-a-4-million-copy-tabletop-horror-3dpb ; https://bullethaven.com/review/buckshot-roulette
- Card Shark monoprint: https://sea.ign.com/card-shark/173730/interview/reigns-developers-new-game-card-shark-will-teach-you-how-to-cheat-at-18th-century-cards ; https://www.thesixthaxis.com/2022/06/02/card-shark-review-switch-pc
- Cult of the Lamb: https://foreverclassicgames.com/reviews/2022/9/cult-of-the-lamb-steam-review ; https://steamcommunity.com/app/1313140/reviews
- Cassette Beasts: https://www.svg.com/1285829/cassette-beasts-review ; https://seasonedgaming.com/2023/05/24/review-cassette-beasts-all-bangers-no-skips ; UI eleştirisi: https://medium.com/@davy_delbeke/redesigning-cassette-beasts-ui-a1c49452ea59
- Honey, I Joined a Cult chibi: https://saveorquit.com/2021/09/30/preview-honey-i-joined-a-cult ; https://thatvideogameblog.com/review-honey-i-joined-a-cult-pc
- Good Pizza: https://good-pizza-great-pizza.fandom.com/wiki/Good_Pizza,_Great_Pizza (indirme iddiası zayıf kaynak — temkinli kullanıldı)
- Liar's Bar Twitch/atmosfer: https://gamerant.com/liars-bar-poker-game-mode-coming-soon

**Kapsül/mağaza desenleri**
- https://blog.velato.click/steam-capsule-art-guide
- https://seeindie.com/blog/steam-capsule-art
- https://www.steampageanalyzer.com/blog/steam-capsule-trends-data
- https://www.steampageanalyzer.com/blog/steam-capsule-design-guide
- https://www.immutable.com/guides/steam-capsule-best-practices
- https://entaltostudios.com/steam-capsule-art-key-art-sizes-and-mistakes-to-avoid

**Proje içi (worktree `origin/main`)**
- `references/*.jpeg` (21) + `docs/qa/ART_DIRECTION_REVIEW.md` (§2–§4 ölçümler), `docs/qa/SCREEN_REVIEW_r5.md`, `docs/qa/VISUAL_GATE.md`, `docs/qa/VISUAL_PUNCHLIST.md`
- Kapsül ham ölçümleri: `%TEMP%\opencode\market\*_header.jpg` (bu tur üretildi; repo dışı geçici klasör, raporda tablo hâlinde korundu)

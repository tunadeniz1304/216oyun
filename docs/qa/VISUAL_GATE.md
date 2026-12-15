# House Edge — Görsel Kabul Kapısı (VISUAL GATE)

> Sürüm: **v2** (15 Aralık 2026, r9 kalibrasyonu) · Dayanak: proje sahibinin r5 geri bildirimi ("fotoğraf üstüne yapıştırılmış gibi rezil, görsel açıdan mükemmel olmalı, sürekli review edin") + r8/r9 bağımsız denetimleri.
> **v2 değişikliği:** (a) yapıştırılmışlık/placeholder ve (b) kesilme/çakışma **otomatik KALDI** olmaya devam eder. (e) tipografi ve (f) palet/parlaklık artık **WARN/P1**'dir; tek başına kapıyı kapatmaz. Gerekçe: v1'in "gövde ≥22 px" ve "parlaklık 60–110" eşikleri koyu modal/küçük ikincil metin tasarımında 37/37 ekranı sistematik olarak düşürüyor, gerçek P0'ları (ham ID, dev placeholder, üst üste toast) ayırt etmiyordu. Ayrıntı: `docs/qa/VISUAL_GATE_r9.md` §6.
> Bu kapı **her QA turunda (r6, r7, …) ve her görsel/UI PR'ında zorunludur.** Kapıdan geçmemiş ekran görüntüsü proje sahibine "oyunun hâli" diye gösterilemez.
> İlgili belgeler: `docs/qa/ART_DIRECTION_REVIEW.md` (referans uyumu, RP-1…RP-5), `docs/qa/ART_SUITABILITY_AUDIT.md` (görsel uygunluk), `docs/qa/SCREEN_REVIEW_r5.md` (r5 bulguları), `docs/qa/VISUAL_PUNCHLIST.md` (VP listesi), `docs/ART_REQUESTS.md` (STYLE BLOCK v3).

---

## 0. Tek cümlelik kural

**Bir ekran görüntüsü ancak şu üçü birlikte doğruysa geçer: (1) 1920×1080 taze kare, aynı commit'ten; (2) referansla yan yana açılıp gözle görüldü; (3) puan ≥ 3, (a)/(b) otomatik maddeleri temiz ve P0 yok.** "Yapıştırılmışlık" (a) veya kesilme/çakışma (b) varsa **puan ne olursa olsun sonuç OTOMATİK KALDI'dır.** (e)/(f)/(g) uyarıdır; P1 olarak punch list'e girer, tek başına kapıyı kapatmaz.

---

## 1. Kim ne yapar?

| Rol | Sorumluluk |
|---|---|
| **Görsel Kapı Uygulayıcısı** (QA ajanı) | Kareleri alır, hash/duplicate kontrolü yapar, her ekranı referansıyla yan yana açar, (a)–(g) ölçümlerini yapar, puanı verir, raporu doldurur. Kapıyı geçmeyen için BUG açar. |
| **Düzelten Ajan (sahip paket)** | BUG'u RP-1…RP-5 veya yeni iş paketi (YIP) sahibine göre düzeltir; düzeltme commit'ini bildirir. |
| **Görsel Denetçi** (bu rol) | Kapı raporunu ve yan yana sayfaları denetler; itirazı varsa gerekçeli geri gönderir. Görmediği görsel için hüküm vermez. |
| **Proje Sahibi** | Yalnız (i) kapıdan geçmiş kareleri ya da (ii) üzerinde açıkça **"ESKİ / EKSİK — KAPIDAN GEÇMEDİ"** etiketi olan kareleri görür. |

---

## 2. Kare hijyeni (kapıya giriş ön koşulu)

1. **Commit sabitleme:** Kareler alınmadan önce `git rev-parse --short HEAD` kaydedilir; rapor başlığına yazılır. Farklı commit'lerin kareleri karıştırılmaz.
2. **Ad ve boyut:** `references/out/onizleme/r<N>/<NN>_<ad>.png`, tam **1920×1080**. Sonradan kırpılmış/ölçeklenmiş görsel kabul edilmez.
3. **Tekrar (duplicate) yasağı:** Aynı tur içinde byte-özdeş iki kare olamaz. Kapıya girişte `md5` listesi çıkarılır; eşleşen varsa o ekranlar "kanıtlanmadı" sayılır ve **KALDI** işlenir.
   - r5'te 3 çift özdeşti: `01_mainmenu = 09_continue`, `04_street_scene = 07_hud_goal`, `06b_instant_event = 11_event`.
4. **Tazelik:** P6/P3f/P4f/P5f gibi görsel merge'lerinden sonra eski turdan kalan kare gösterilecekse dosya adına `_ESKI` eklenir ve görselin üstüne kırmızı **"ESKİ — KAPIDAN GEÇMEDİ"** şeridi basılır. Aksi hâlde sahibe gösterilmez.
5. **Geliştirici/test artığı yok:** "Smoke Tester", `Unnamed "?"`, ham `first_venue` gibi iç ID'ler ekranda görünüyorsa o ekran KALDI'dır (r5: `02_character`, `02c_character_attributes`, `12_report`).
6. **Kanıt klasörü:** her tur için `references/out/onizleme/r<N>/_gate/` altına (i) `hash.txt`, (ii) her ekran için `ref_<ekran>.png` yan yana sayfası (1920 genişlik, sol referans / sağ kare), (iii) `gate_report.md` konur. Bu klasör git'e girmez (references/out zaten ignore).

---

## 3. Ekran → Referans eşlemesi (25 ekran)

| Ekran (r5 adı) | Ana referans | Yardımcı referans / not |
|---|---|---|
| `01_mainmenu` | R-11 (`…19.11.44.jpeg`) | R-01; slate zemin + illüstrasyon + krem/altın UI dili |
| `02_character`, `02b_character_randomize`, `02c_character_attributes` | R-11 | R-11: üç sütun APPEARANCE / podyum+spotlight / ATTRIBUTES |
| `03_street_hand` | R-13 (`44 (2)`) | R-18 sokak bağlamı |
| `03_tutorial`, `04_street_scene`, `07_hud_goal` | R-18 (`44 (7)`) | R-03 (`43 (2)`) |
| `05_street_minitable_hilo`, `05b_cheat_bar` | R-13 | R-12/R-21 buton-çip dili |
| `05c_craps` | R-13 | R-12 (Under/Over büyük buton dili) |
| `05d_shell` | R-13 | R-18 |
| `06_street_report` | R-09 (`43 (8)`) | Rapor formatı; sokakta R-18 |
| `06_street_report` dışı rapor: `12_report` | R-09 | — |
| `06_venue_night`, `06b_instant_event`, `10_venue_night_crowd`, `11_event` | R-17 (`44 (6)`) | R-15 (`44 (4)`) olay pini/EVENT LOG; R-02 |
| `09_venue_plan` | R-19 (`44 (8)`) | R-17; R-02 (krem toolbar) |
| `08_citymap`, `08b_citymap_relocate` | R-04 (`43 (3)`) | — |
| `08_minigame` (Hi-Lo), `13_minigame_roulette`, `14_minigame_blackjack` | R-13 / R-21 (`45.jpeg`) / R-12 (`44 (1)`) | R-13/R-21/R-12 illüstratif oyun yüzeyi |
| `09_continue` | R-11 / R-01 | Ana menü ile aynı sahne; ayrı kare olmalı |

> Not: r5 adlandırmasında `09_continue` ana menünün kopyası, `07_hud_goal` sokak karesinin kopyası, `11_event` olay karesinin kopyasıydı. Yeni turlarda her ad kendi durumunu göstermelidir.

---

## 4. Benzerlik puanı (1–5)

| Puan | Tanım |
|---|---|
| **5** | Referansla yan yana konunca "aynı oyun" hissi: kompozisyon, ölçek, palet, arayüz dili ve karakter/eşya stili birebir uyumlu; kusur yok. |
| **4** | Güçlü uyum; 1–2 küçük cila kusuru (ör. hafif hizalama) var, (a)–(g) tamamı geçer. |
| **3** | Tanınır biçimde benzer ama belirgin eksik: bir yapısal fark (ör. modal düzeni sadeleşmiş) veya 1–2 orta kusur; (a)–(g) geçer. |
| **2** | Referansın ancak bir öğesini taşıyor; kompozisyon/ölçek/arayüz bariz farklı ya da 1 orta kusur var. |
| **1** | Referansla ilişki kurulamıyor: koyu düz kutu, placeholder kart, metin listesi, boş ekran. |

**Kural (v2):** (a) veya (b) maddesinden herhangi biri kalırsa **puan 1'e çekilir ve sonuç OTOMATİK KALDI'dır.** Puan, (a)/(b)'nin önüne geçemez. (e)/(f)/(g) kaldıysa puan 3'ün altına düşebilir ama tek başına otomatik kapatmaz; P1 olarak sahibe bildirilir.

---

## 5. MUTLAKA GEÇMELİ kontrol listesi (her ekran için ayrı ayrı)

### (a) Yapıştırılmışlık yok — OTOMATİK KALDI koşulu
- Ekranda **opak açık gri kart** (`#E6E6E6` ± 8) alanı yok: 1920×1080 karede bu renge yakın bağlantılı bileşen **> 2.000 px** ise KALDI. (r5 `03_tutorial`: %6,94 ekran, 6 kart, en büyüğü 305×284 px.)
- Kaynak görselin **dikdörtgen sınırı/çerçevesi** görünmüyor; sprite köşe alfası 0 (şeffaf PNG) veya zemin tamamen sahnenin parçası.
- **Plaka/ID etiketi yok:** `STR-`, `BGD-`, `PLY-`, `ITM-`, `RET` yazıları ekranda görünmez (sprite içine pişmiş plaka dahil).
- **Kes-yapıştır hissi yok:** karakter/eşya bulunduğu zeminin ışığı/perspektifiyle uyumlu; modal arkasında kalan sahne sprite'ı modalin üstüne taşmıyor; test/driver adı, ham ID, "SMOKE" gibi içerik yok.

### (b) Kesilme / üst üste binme yok — OTOMATİK KALDI koşulu
Her metin, buton, etiket, balon, kart ve ikon için 1920×1080 sınır kutusu (x0,y0,x1,y1) çıkarılır; aşağıdakilerden biri varsa KALDI:
- **Kırpma:** Metnin piksel genişliği/yüksekliği kendi kutusunu veya panelini aşıyor (ör. r5 `08_citymap` hedef paneli 340 px, "City map open — Open city map" sağ kenardan taşıyor; r5 `02_character` "Lig...", "Me...").
- **Çakışma:** İki etkileşimli/okunur öğenin sınır kutuları **> 0 px²** kesişiyor (ör. r5 `03_tutorial`: ipucu metni x 211–626, y 994–1022 ile "Skip tutorial" butonu x 494–644, y 988–1032 → **132×28 px** kesişim).
- **Balon/panel engeli:** Konuşma balonu, modal veya panel bir butonu/etiketi/ikonu kapatıyor ya da kısmen kesiyor (ör. r5 `11_event`: olay ikonu etiketi balonun altında "Mess..." olarak kesik; `08_minigame`/`13_roulette`: "Result: …" satırı balonun altında).
- **Kenar payı:** Metin ekran kenarına **< 16 px**, başka bir öğeye **< 8 px** yaklaşamaz.
- **Aynı bilgi iki kez yazılmaz** (r5 `02_character`: "Step 2 of 5 — Appearance" iki kez; `14_blackjack`: "Dealer: 21" iki kez üst üste).
- **Modal/dim üstünde HUD kalmaz:** herhangi bir modal/karar kartı/rapor açıkken `Wardrobe`, `Staff`, alt araç çubuğu veya hız kapsülü dim'in üstünde görünüyorsa KALDI (r9 VP9-01).
- **b-minor istisnası:** yalnızca **dekoratif bir çizginin** bir başlığın alt/üst kenarına değmesi (metni örtmüyor, okunurluğu bozmuyor) otomatik KALDI değil, **WARN**'dır (ör. `08_citymap` `CITY LEADERBOARD` başlığı). Metnin üzerinden geçen, harf kırpan veya gölgeyle okunurluğu düşüren çizgi `b`'dir.

### (c) Sprite'lar zemine oturuyor
- Karakterlerin/eşyaların altında **temas gölgesi veya ayak/çapa izi** var (en azından karakter ayağında yumuşak elips; eşyada zeminle birleşen taban).
- **Yüzen/kesik görüntü yok:** karakterin uzvu, kıyafet katmanı veya eşyanın parçası kesilmemiş; oturan müşteri sandalyede, ayakta duran chibi zeminde.
- Tek başına havada asılı duran ikon/prop yok; sokakta her prop kendi noktasında zeminle temas ediyor.

### (d) Ölçek tutarlı
1920×1080 referans hedefleri (tolerans ±%15):

| Öğe | Hedef görünür boyut |
|---|---|
| Chibi karakter (tam boy) | yükseklik **82–110 px** (tüm karakterler birbirine ±%10) |
| 2×2 masa (rulet/blackjack/craps/Hi-Lo) | genişlik **150–170 px** |
| 1×1 makine (slot, poster) | **55–75 × 90–110 px** |
| Bar tezgâhı | genişlik **120–150 px** |
| Oda dioraması | ekran genişliğinin **%65–80'i**, kenarlarda slate zemin görünür |
| İkon (HUD) | 24–32 px; dokunma hedefi ≥ 44×44 px |
| Modal | ekranın **%35–55'i**; içerik panelin ≥ %45'i (bkz. g) |

- Aynı türün kalite/tema varyantları **aynı tuval doluluğunda** olmalı (ör. bir kanepe %3,4 doluyken diğeri %10 değil).
- Tek bir masa kocaman odada kaybolmuyorsa (r5: oda ~%100 ekran, masa ~%2) KALDI.

### (e) Yazı okunur — WARN/P1 (otomatik değil)
- **Ölçü birimi TMP `fontSize`'dır, piksel cap-height değil.** Gövde/açıklama **≥18 px (hedef 20)**, ikincil/meta **≥14 px (hedef 16)**, buton etiketi **≥18 px**, HUD değeri **≥28 px**, HUD etiketi **≥14 px**, caption **≥14 px**. 18 px altı gövde P1'dir; 12 px altı ayrıca `b` (okunamaz) sayılır.
- **Kontrast ≥ 4,5:1** (WCAG 2.1, ekran pikselinden örneklenir); **büyük metin (≥24 px veya ≥19 px bold) ≥ 3,0:1** kabul. Krem/altın üstüne krem metin, koyu üstüne koyu metin yok.
- **Hiyerarşi:** başlık ≥ gövde + 4 px; panelde en çok **3 tipografik basamak** (başlık / gövde / ikincil). Birincil öğe adı ve tutar **asla ellipsis** olmaz; kesik ad `b` sayılır.
- Metin gölgesi/outline yalnız kontrastı artırıyorsa kabul; arka planla aynı tonda metin yok.
- **v1'den fark:** 22 px gövde zorunluluğu kaldırıldı. 520 px PLAN panelinde 20 px gövde iki sütuna sığar; 22 px sığmaz ve tasarımı bozar. Kontrast ve hiyerarşi asıl ölçüdür.

### (f) Palet basamağa uygun — WARN (otomatik değil)
- Referans paleti (ölçüm; `ART_DIRECTION_REVIEW.md` §4.3): slate zemin `#2A3949`, krem HUD/kart `#F4F1E8` / `#F5F1E8`, koyu metin `#1E2B3A`, lacivert modal `#1C2D3F` + altın çerçeve `#C9A45C`, altın CTA `#F6C34E`/`#E7A24A`, yeşil CTA `#4AB16C`, kırmızı `#B8413A`, çuha yeşili `#265F3E`.
- Basamak dili: sokak soğuk mavi-gri + sıcak ampul havuzu; 1. basamak sarı ampul; 2. basamak mor neon; 3. basamak altın/kırmızı.
- **Parlaklık:** öneri bandı **40–130**; koyu menü/modal (10–60) ve krem HUD'lı aydınlık sahne (110–130) kabul. **Parlaklık tek başına KALDI değildir.** Referans ortalaması 86'dır; bant dışı kare WARN alır, P1 olur.
- **Ton basamağı:** her panelde en az 3 ayrı parlaklık basamağı (zemin / metin / vurgu) olmalı; gövde kontrastı (e)'ye bağlı.
- **Düzlük:** ilk-3-renk oranı >%65 WARN, >%80 P1 (modal arka planı hariç); tek renk ekranın >%50'sini kaplarsa P1.
- **Kenar yoğunluğu:** sahne ekranlarında ≥0,018; düz menü/modal muaf. Aşırı doygun (>0,55) veya tamamen soluk (<0,15) palet WARN.
- **v1'den fark:** 60–110 parlaklık ve "edge <0,020 → KALDI" otomatik kuralları kaldırıldı; koyu modal tasarımı ile aydınlık krem panel aynı banda sığmıyordu.

### (g) Boş/ölü alan dengesi — WARN/P1
- Modal içinde panel zemininin oranı **≤ %60** (içerik ≥ %40); %60–75 WARN, **>%75 P1**.
- Tek köşeye sıkışmış metin + kocaman boş panel yok; içerik en az 2 bölgeye dağılır veya panel içeriğe küçülür.
- Tam ekran sahnelerde sahne alanı ekranın **≥ %60'ını** anlamlı doldurur; **gece PLAN paneli açıkken bile sahne ≥ %70 görünür olmalı** (yeni v2 kuralı; gece paneli küçültme/açma düğmesi).
- Menü/karakter gibi ekranlarda alt yarı tamamen boş kalmaz; %40 üstü ölü alan P1.

---

## 6. Uygulayıcı için adım adım kontrol listesi

1. **Kareleri topla:** `references/out/onizleme/r<N>/*.png` (25 ad, 1920×1080). Eksik ad varsa "kanıtlanmadı = KALDI".
2. **Hash tablosu çıkar:** `md5` karşılaştırması; özdeş çiftleri `hash.txt`'e yaz, o ekranları KALDI işaretle.
3. **Yan yana sayfa üret:** her ekran için sol: eşleşen referans (1024×576 → 1920 genişliğe büyütülür), sağ: oyun karesi. İki görseli de **`read` ile aç ve gerçekten bak**; bakmadan puan yazma.
4. **Otomatik ölçümleri al (aynı kare üzerinde):**
   - `#E6E6E6` maskesi (tolerans ±8): bileşen sayısı, en büyük bileşenin sınır kutusu ve ekran yüzdesi → (a).
   - Modal sınır kutusu ve zemin rengi: en büyük düz alanın panel alanına oranı → (g).
   - Kare metrikleri: ortalama parlaklık, doygunluk, ilk-3-renk oranı, kenar yoğunluğu → (f).
   - Metin kontrastı: metin rengi ve arka plan rengi ekran pikselinden örneklenir → (e).
   Aşağıdaki §9 kısayol komutları bu ölçümleri verir.
5. **Sınır kutusu çakışma tablosu:** Her ekranın kod tarafındaki yerleşim değerleri (ör. `TutorialController.cs` balon 24,24/820×224; ipucu 186,34/430×34; Skip 470,24/150×44) + ekranda ölçülen metin piksel kutuları ile çakışma hesabı. **Kesişim > 0 px² ise (b) KALDI.**
6. **Görsel kontrol (c), (d):** karakter/eşya boyutlarını karede pikselle ölç (hedef tabloya bak); gölge/çapa, kesik uzuv, yüzen parça, perspektif uyumu.
7. **Palet (f):** basamak/tema rengi referansla uyumlu mu; koyu düz kutu / kahve buton / neon eksikliği var mı.
8. **Puanı ver (1–5):** §4 tablosu. (a) veya (b) kaldıysa puanı 1 yap. **P0 varsa sonuç KALDI.** (e)/(f)/(g) yalnız WARN/P1'dir; puanı düşürür, tek başına kapatmaz.
9. **Sonucu yaz:** GEÇTİ / KALDI. KALDI ise her bulgu için `VR-<no>` veya doğrudan `BUG-VG-<no>` aç: ekran, piksel kanıtı, kök neden (kod yerleşimi / görsel dosya / hangi sınıf-dosya), sahip (RP-1…RP-5, P6-sonrası, P7/P8/P9 görsel, YIP-*). (e)/(f)/(g) bulguları P1; (a)/(b) ve P0 bulguları P0'dır.
10. **Raporu doldur:** §7 şablonu `docs/qa/` altına `VISUAL_GATE_r<N>.md` olarak eklenir; bulgular `VISUAL_PUNCHLIST.md`'ye VP olarak işlenir.
11. **Kapı sonucu sahibe:** Yalnız GEÇTİ olan kareler gösterilir. Kalanlar için: düzeltme → yeni commit → **kare yeniden çekilir** → aynı ekran kapıya tekrar girer. Bu döngü kapanmadan tur kapanmaz.
12. **Eski kare gösterimi:** Zorunlu olarak eski bir kare gösterilecekse `_ESKI` etiketi + kırmızı şerit zorunlu; raporda "kanıt değil, tarihsel kayıt" notu düşülür.

### Kaçış kapıları (kabul edilmez)
- "Kodda var, build'de görünmedi" → ekran görüntüsü yoksa GEÇTİ yoktur.
- "P6 merge oldu, düzelmiştir" → yeni kare alınmadan doğrulanmış sayılmaz; r5 kareleri P6 öncesidir.
- "Sadece bir yazı kesik" → (b) otomatik KALDI.
- "Puan 4 ama çakışma var" → geçersiz; puan 1, sonuç KALDI.

---

## 7. Kapı raporu şablonu

```markdown
# Görsel Kapı Raporu — Tur r<N>
- Tarih / uygulayan:
- Commit: `<hash>` · Kare klasörü: `references/out/onizleme/r<N>/`
- Duplicate kontrolü: [ ] temiz / [ ] şu çiftler var: …
- Kapı sonucu: <geçen>/<toplam> GEÇTİ

| Ekran | Referans | Puan (1–5) | Sonuç | (a) | (b) | (c) | (d) | (e) | (f) | (g) | Bulgular / kanıt (piksel) | BUG / VP |
|---|---|---|---:|---|---|---|---|---|---|---|---|---|---|
| 01_mainmenu | R-11 |  |  |  |  |  |  |  |  |  |  |  |
| … (25 satır) |  |  |  |  |  |  |  |  |  |  |  |  |

## Kalan ekranlar için açılan BUG'lar
| BUG | Ekran | Madde | Kanıt (x0,y0,x1,y1 / oran) | Kök neden | Sahip | Durum |
|---|---|---|---|---|---|---|

## Sahibe gösterilecek kareler
- Gösterilebilir (kapı GEÇTİ): …
- "ESKİ / EKSİK — KAPIDAN GEÇMEDİ" etiketli: …

## Tekrar kapı turu
- Düzeltme commit'i: … · Yeni kareler: … · Sonuç: …
```

**Doldurulmuş örnek satır (r5'ten, kalibrasyon için):**

| Ekran | Referans | Puan | Sonuç | (a) | (b) | (c) | (d) | (e) | (f) | (g) | Bulgular / kanıt | BUG/VP |
|---|---|---:|---|---|---|---|---|---|---|---|---|---|
| 03_tutorial | R-18 | 1 | KALDI | ✗ | ✗ | ✗ | ✗ | ✗ | ✗ | ✗ | (a) 6 adet `#E6E6E6` kart, ekranın %6,94'ü, en büyüğü 305×284 px @(1482,209); `STR-001…004/012` plakaları. (b) ipucu metni x211–626,y994–1022 ile Skip butonu x494–644,y988–1032 → 132×28 px çakışma; ipucu 21 px. (d) oda dioraması ~%75 ekran ama 4 kart 2,4× büyütülmüş prop. (f) parlaklık 33,4; düzlük %36,2. | VR-01…; VP-01, VP-03 |

---

## 8. r5 referans durumu (kapı ilk kez r5'e uygulandı)

- **Geçen: 0 / 25.** En yüksek puan 2 (`02_character`, `02b_character_randomize`, `05_street_minitable_hilo`); kalan 22 ekran 1.
- Otomatik KALDI sebepleri özeti: (a) 03/04/07 sokak kareleri + 05d + 05* çip/kupa placeholder'ları; (b) tutorial ipucu–Skip çakışması (132×28 px), CityMap etiket üst üste binmeleri + hedef paneli taşması, `14_blackjack` "Dealer: 21" çakışması, kırpık swatch etiketleri; (e) 1,29:1 ve 2,08:1 swatch kontrastı, 21 px ipucu, 16–18 px HUD; (f) parlaklık 4,7–36,8 (hedef 60–110), menüde tek renk %93,7; (g) rapor modallarında zemin doluluğu %92,7 / %88,8 / %84,7.
- Ayrıntılı kanıt: `docs/qa/SCREEN_REVIEW_r5.md` (VR-01…), düzeltme listesi: `docs/qa/VISUAL_PUNCHLIST.md` (VP-01…).

---

## 9. Ek — Ölçüm kısayolları (Windows, Python 3.11 + Pillow + numpy + scipy)

Bu komutlar doküman amaçlıdır; ayrı bir betik dosyası zorunlu değildir. Çalıştırma sırasında `IMGDIR` kare klasörünü gösterir.

```powershell
# 1) Duplicate kontrolü
python -c "import glob,hashlib,collections,os; d=collections.defaultdict(list); [d[hashlib.md5(open(f,'rb').read()).hexdigest()].append(os.path.basename(f)) for f in sorted(glob.glob(r'IMGDIR\*.png'))]; print([v for v in d.values() if len(v)>1])"

# 2) #E6E6E6 opak kart maskesi + modal zemin doluluğu (tek kare)
python -c "import numpy as np; from PIL import Image; from scipy import ndimage; a=np.asarray(Image.open(r'IMGDIR\03_tutorial.png').convert('RGB')).astype(int); m=(np.abs(a-231).max(2)<=8); lab,n=ndimage.label(m); print('E6%',round(m.mean()*100,2)); print(sorted([(int((lab[s]==i).sum()),s[1].start,s[0].start,s[1].stop,s[0].stop) for i,s in enumerate(ndimage.find_objects(lab),1) if (lab[s]==i).sum()>2000],reverse=True)[:8])"
```

- **Kontrast:** WCAG bağıl parlaklık fonksiyonu ile iki hex/örnek piksel arası `(L1+0,05)/(L2+0,05)`; eşik 4,5:1 (gövde).
- **Sınır kutusu çakışması:** `intersection = max(0, min(x1,x1')-max(x0,x0')) * max(0, min(y1,y1')-max(y0,y0'))`; `> 0` ise KALDI. Kod tarafındaki dikdörtgenler `anchoredPosition` + `sizeDelta` (pivot sol-alt ise y ekran tepesinden `1080 - (y + h)`) ile 1920×1080'e çevrilir.
- **Kare metrikleri:** parlaklık = sRGB→lineer ortalama ×255; doygunluk = ortalama `(max-min)/max`; düzlük = 16'şar kuantalanmış ilk 3 rengin piksel yüzdesi; kenar yoğunluğu = komşu piksel farkı > 18 olan kenar oranı. r5 ölçümleri `SCREEN_REVIEW_r5.md` §1'dedir.

---

## 10. Otomatik lint (her QA turunda zorunlu)

`tools/qa/screenshot_lint.py` (Python 3.11 + Pillow + numpy; `python -I` ile çalışır, yeni bağımlılık yok) her QA turunda kapı ölçümlerinden **önce** koşulur:

```powershell
python -I tools/qa/screenshot_lint.py <qaN/screens> --profile qa --out docs/qa/SCREENSHOT_LINT_r<N>.md
```

- **Kapsam:** zorunlu kare eksik/0 bayt/bozuk/yanlış boyut (1920×1080 dışı) → ERROR; byte-özdeş veya neredeyse aynı kareler (64×36 gri MAD <%1 veya aHash farkı <%1) → ERROR `duplicate`; opak `#E6E6E6` (tolerans ±4) bağlantılı bölge >4000 px → ERROR; ≥90×90 saf beyaz (≥250) blok → ERROR (kayıp doku); düz/siyah/boş kare → ERROR; tek düz renk >%65 veya L>238 oranı >%20 → WARN. Eşikler `--config <json>` ile, liste `--expected-screens <dosya>` ile değiştirilebilir.
- **Kural:** ERROR varsa çıkış kodu 1'dir; **ERROR'lar PR açılmadan önce düzeltilir ya da raporda tek tek gerekçelendirilir** (ör. aynı sahnenin adım kareleri). Lint raporu (`SCREENSHOT_LINT_r<N>.md`) ilgili QA belgesine eklenir.
- **Zorunlu kareler eksiksiz** teslim edilir (`--profile qa` listesi; `03_street_hand` opsiyonel); **kare başına tek cümle not** rapora yazılır. Lint, §5'teki gözle (a)–(g) kontrolünün yerine geçmez; yalnızca tekrarlayan hijyen sorunlarını (eksik/boş/duplike/placeholder/çift baskı) gözden kaçırmadan yakalar.
- Testler: `python -I tools/qa/test_screenshot_lint.py` (sentetik görüntülerle eksik-duplicate-E6-beyaz-düz-parlak senaryoları).

---

## 11. Sürüm notu (v2 — r9 kalibrasyonu)

- **(a)/(b) aynı kaldı:** placeholder, `#E6E6E6`/saf beyaz blok, ham ID, kesilme, metin çakışması, modal üstü HUD → otomatik KALDI.
- **(e) 22 px → 18/20 px:** TMP `fontSize` ölçüsü; ikincil 14/16; kontrast 4,5:1 (büyük 3:1); hiyerarşi 3 basamak; birincil ad/tutar ellipsis yasak. WARN/P1.
- **(f) 60–110 parlaklık → 40–130 öneri:** koyu modal 10–60 kabul; parlaklık artık otomatik değil. Düzlük/kenar/doygunluk WARN/P1.
- **(g) gece PLAN paneli:** sahne ≥ %70 görünür; panel kapalı/açılır olmalı.
- **Geçiş:** puan ≥3 + (a)/(b) temiz + P0 yok.
- **Gerekçe ve ölçüm:** `docs/qa/VISUAL_GATE_r9.md` §6; v1 ile r9 kareleri 0/37, v2 ile 16/37.

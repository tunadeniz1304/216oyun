# House Edge — HCI ve Oyun UX Heuristik Değerlendirme Standardı

> **Sürüm:** v1 (17 Aralık 2026) · **Durum:** Yürürlükte — büyük QA turları ve feature milestone'ları için zorunlu değerlendirme standardı
> **Kapsam:** Yalnız doküman; kod/asset değiştirmez, Unity çalıştırmaz, build turu tetiklemez.
> **İlgili belgeler:** `docs/qa/VISUAL_AUDIT_2026-12-17.md` (V01–V69 görsel denetim), `docs/qa/VISUAL_GATE.md` (görsel kabul kapısı), `docs/qa/HEURISTIC_REVIEW_wave1.md` (Dalga 1 kod+ekran incelemesi), `docs/MASTER.md`, `docs/DECISIONS.md`, `docs/ARCHITECTURE.md`, `docs/qa/OYNA_VE_TEST_ET.md`.

---

## 1. Amaç ve Kapsam

### 1.1 Amaç

Bu standart, House Edge'in **"doğru görünüyor mu?"** sorusundan sonraki iki soruyu sistematik olarak sorar:

1. **Mantıklı mı?** — Ekrandaki dünya, sayılar, kurallar ve akış kendi içinde tutarlı ve gerçek-dünya mantığına uygun mu?
2. **Anlaşılır ve oynanabilir mi?** — Oyuncu ne yapacağını, neyin tıklanabilir olduğunu, sonucun ne olduğunu ve sıradaki adımı ekran/label/geri bildirimden çıkarabiliyor mu?

Mevcut görsel denetim (`VISUAL_AUDIT`) ağırlıklı olarak **sunum ve sanat** katmanına bakar: yerleşim/geometri, kesilme, kontrast, sanat dili, boş panel, tutarsız sayı görünümü. Bu standart onu **tekrar etmez**; onun üstüne **kullanılabilirlik + oyun hissi + mantık/ekonomi + erişilebilirlik + ton** katmanını ekler. Bir madde yalnızca görsel kusursa V-ID'sine linklenir ve burada yeni bulgu açılmaz; oyuncunun anlaması, karar vermesi veya akışı bundan etkileniyorsa HCI bulgusu olarak yazılır.

### 1.2 Oyun bağlamı (değerlendiricinin bilmesi gerekenler)

| Alan | Değer |
|---|---|
| Oyun | **House Edge** — 2.5D izometrik, chibi tarzı kumarhane tycoon'u; 1980'lerin kurgusal Harbor City limanı |
| Döngü | Sokak (hileli/dürüst sokak oyunları, $500 hedefi) → Şehir haritası → Mekân (PLAN: temizlik/tadilat/masa/personel) → Gece (60–90 sn gerçek zamanlı, 1x/2x/3x, Space pause) → Karar kartı → Gece raporu → sonraki gece; 60 gece + sınırsız devam |
| Platform / girdi | PC / Windows, fare birincil; zamanlama/refleks ve hız kısayolları klavye (D-08: Space, 1/2/3; hileler yalnız klavye) |
| Referans çözünürlük | 1920×1080 (16:9); 1280×720'ye kadar ölçeklenebilir (D-17) |
| Dil | Oyun içi metinler İngilizce (D-18); belgeler Türkçe |
| Kurgu / etik | Kurgusal kumarhane; **gerçek para, mikro ödeme, loot box yok**; oyuncu hile/baskın/borç gibi karanlık mekaniklerle oynar ama oyun gerçek kumarı teşvik etmez; sonuçlar kurgu içi ve mizahi kalır |
| Oturum | ~90 dk (60 gece), gece başına 2–3 dk; ilk 10 dk "çaresiz ama kurnaz sokak oyuncusu" hissi (MASTER hedef P1–P6) |

### 1.3 Ne zaman uygulanır?

- **Zorunlu:** Büyük QA turları (`rN`), feature milestone teslimleri (Dalga/FAZ kapanışları), oyun döngüsünü veya ekonomiyi etkileyen büyük UI/akış değişiklikleri.
- **Öneri:** Tek ekranı etkileyen orta ölçekli PR'larda yalnız ilgili heuristiklerle hızlı kontrol (`HCI-01/02/05/09/11` gibi).
- **Uygulanmaz:** Küçük metin/asset rötuşları (görsel kapı yeterlidir), yeni build/Unity turu gerektiren doğrulamalar (kullanıcı onayı olmadan çalıştırılmaz; bulgular "canlı doğrulama gerekli" etiketiyle raporlanır).

### 1.4 QA turu adımlarına eklenme yeri

Mevcut QA turu (AGENTS.md): 1) senkron + rebuild + testler → 2) duman testi + kare çekimi → 3) lint + görsel kapı → 4) build + zip → 5) rapor + PR.

HCI değerlendirmesi **2. adım bittikten sonra, 3. adımla paralel** yürür:

1. Kare seti (aynı commit, 1920×1080, taze) ve `SCREENSHOT_LINT_rN.md` hazır olur.
2. Görsel kapı ajanı (3. adım) V-ID'leri üretir.
3. **HCI değerlendiricileri (taze 2–3 ajan)** ekran gruplarına bölünmüş şekilde `HCI_REVIEW_rN.md` taslaklarını üretir; çıkan V-ID'lerle çakışanlar tekrar açılmaz, linklenir.
4. Konsensüs/dedupe ajanı taslakları `docs/qa/HCI_REVIEW_rN.md` altında birleştirir; iş paketleri önceliklendirilir (S1/S2/S3 + HCI riski).
5. 4. adım (build/zip) ve 5. adım (rapor/PR) bu dosyayı referans alır.

**Kural:** HCI değerlendirmesi görsel kapının yerine geçmez; görsel kapı da HCI'nın yerine geçmez. Bir ekran görsel kapıdan geçse bile HCI bulgusu S1 ise o ekran/akış "oynanabilir kabul" almaz.

---

## 2. Referans Çerçeveler

Bu standart sıfırdan icat edilmiş değildir; aşağıdaki yerleşik çerçevelerin House Edge'e uyarlanmış hâlidir. Kaynak adları ve katkıları dürüstçe anılır; hiçbir alıntı/atıf uydurulmaz.

| Çerçeve | Ne sağlar | House Edge'de karşılığı |
|---|---|---|
| **Nielsen, 10 Usability Heuristics** (Nielsen, 1994) | Sistem durumu görünürlüğü, sistem–gerçek dünya uyumu, kullanıcı kontrolü/özgürlüğü, tutarlılık/standartlar, hata önleme, hatırlamak yerine tanıma, esneklik/verimlilik, estetik/minimalist tasarım, hataları tanıma-çözme, yardım/dokümantasyon | HCI-02, HCI-03, HCI-05, HCI-06, HCI-07, HCI-08, HCI-11; genel omurga |
| **Pinelle, Wong & Stach — Game Usability Heuristics** (CHI 2008) | Oyun incelemelerinden türetilmiş; kontrol şeması, kamera/görüş, geri bildirim, hedef netliği, tutarlı dünya mantığı gibi oyun-özel kullanılabilirlik maddeleri | HCI-01, HCI-02, HCI-03, HCI-04, HCI-10 |
| **Desurvire, Caplan & Toth — PLAY / Heuristic Evaluation for Games** (CHI EA 2008) | Oynanabilirlik (playability) heuristikleri: oynanış, eğlence/atmosfer, kullanılabilirlik; hedef, geri bildirim, anlamlı seçim, oyuncu kontrolü | HCI-06, HCI-08, HCI-10, HCI-12 |
| **Koivisto & Eloranta (2006)** | Oyun kullanılabilirliği ve oynanabilirlik heuristiklerinin uygulamalı/endüstri bakışı; ilk deneyim, öğrenilebilirlik, kontroller | HCI-02, HCI-04, HCI-11 |
| **Korhonen & Koivisto — Playability Heuristics** (MobileHCI 2006) | Oyun kullanılabilirliği (oynanabilirlik) heuristikleri; mobil/PC oyunlarında hedef, kontrol, geri bildirim, oyun akışı | HCI-03, HCI-04, HCI-10 |
| **WCAG 2.2 AA** (W3C Recommendation, Ekim 2023) | 1.4.3 Kontrast (metin ≥ 4.5:1; büyük metin ≥ 3:1), 1.4.11 Arayüz bileşeni kontrastı ≥ 3:1, 2.1.1 Klavye, 2.4.7 Görünür odak, 2.2.1 Zamanlama ayarlanabilir, 2.5.8 Hedef boyutu ≥ 24×24 CSS px (tercihen 44×44 px) | HCI-11 (ölçülebilir eşikler), HCI-06 |
| **Game Accessibility Guidelines** (gameaccessibilityguidelines.com) | Motor, bilişsel, görsel, işitsel, konuşma erişilebilirliği için temel/orta/ileri öneriler; renk körlüğü, altyazı, yeniden atama, hız ayarı | HCI-11, HCI-06 |
| **Oyuncu deneyimi kavramları** | **Flow** (Csikszentmihalyi): zorluk–beceri dengesi; **Self-Determination Theory** (Ryan & Deci): competence, autonomy, relatedness; **feedback/juice**: eylem–sonuç arasındaki algısal bağ | HCI-03, HCI-06, HCI-10, HCI-12 |

> **Sınır:** Bu bir kullanıcı araştırması/playtest raporu değildir; ekran görüntüsü + gerektiğinde kare/ kod kanıtıyla yapılan **uzman heuristik değerlendirmesidir**. Gerçek oyuncu davranışı iddiaları ("oyuncuların %70'i…") bu standartta kanıt sayılmaz; yalnızca tasarım hedefi olarak `MASTER.md`'ye referans verilir.

---

## 3. Heuristik Tablosu (HCI-01 … HCI-12)

Her bulgu bu 12 maddeden **birincil** bir taneye bağlanır; gerekiyorsa ikincil heuristikler `yan: HCI-XX` olarak yazılır. Bir ekranda aynı kök nedenden doğan birden çok belirti tek bulguda toplanır.

| ID | Ad | Ne sorulur? | House Edge'e özel örnek / ipucu | Tipik hata örneği | Hangi ekranlarda bakılır |
|---|---|---|---|---|---|
| **HCI-01** | **Mekânsal tutarlılık & gerçek-dünya mantığı** | Dünya kendi içinde tutarlı mı? Prop'lar, karakterler, odalar, masalar ve harita gerçek bir mekânın mantığına göre mi duruyor? Bir oyuncu nereye bakacağını ve neyin nerede olduğunu uzamsal olarak çıkarabiliyor mu? | Sokakta 4 oyun noktası aynı dar köşeye yığılmışsa prop'lar düzgün çizilse bile yön bulma ve inandırıcılık bozulur (kullanıcı örneği **V69**; ayrıca V10–V12). Mekânda masa/dealer/guest/kapı/bar yerleşimi, oda duvarları ve çıkışlar mantıklı mı? Harita pinleri gerçek arsaya mı oturuyor (V22)? | Barbut duvarı havada, High-card lambası pencere denizliğine saplı, PLAY etiketi yanlış prop'un üstünde; T2 sağ odada 3 masa ve dealer üst üste; harita pinleri arsa dışında | Sokak (`03_tutorial`, `04_street_scene`, `07_hud_goal`), tüm sokak mini masaları, mekân gece/PLAN (`06/09/10/25/26*`), şehir haritası (`08*`, `18*`), gazete/cutscene mekân tasviri |
| **HCI-02** | **Keşfedilebilirlik & affordance** | Neyin tıklanabilir/etkileşimli olduğu ilk bakışta ve hover/focus'ta anlaşılıyor mu? Etiket, tooltip, ikon ve prop aynı hedefi mi işaret ediyor? Seçili durum görünür mü? | Sokak oyun noktalarında hover/parlama + isim etiketi var mı; tooltip tıklanan prop'a mı bağlı (V12); PLAN'da seçilebilir kart/hücre/buton ayrımı (V03); kilitli ama tıklanabilir görünen öğeler (V44, V61); iki ayrı çip seçici (V66); etiketsiz ikon barı (V14) | Tıklanabilir kartın buton gibi görünmemesi; "Locked" butonunun yeşil/aktif görünmesi; tooltip'in karakterin üstünde açılması; pasif butonun aktifle aynı görünmesi | Sokak, tüm mini oyun modalları, PLAN paneli, gardırop, personel, kayıt/ayarlar, şehir haritası, rapor/karar butonları |
| **HCI-03** | **Görünürlük & geri bildirim (sistem durumu)** | Oyuncu her anda hangi fazda, hangi ekranda, ne kadar parası/el hakkı/gecesi olduğunu ve son aksiyonun sonucunu görüyor mu? Geri bildirim zamanında ve yeterli mi (animasyon/gecikme/ses)? | Bahis düştüğünde HUD cash ile modal cash aynı anda güncelleniyor mu (V55); el bitince sonuç bandı + PAYOUT/NET geliyor mu (V58); pin tıklanınca sonuç/olay kartı açılıyor mu (V59); Shell'de START HAND ve kazanma/kayıp geri bildirimi (V60); gece hızı/pause durumu; kayıt başarılı mesajı | Aynı ekranda iki farklı Cash; kazançta yalnız küçük satır değişimi, kayıpta tepki yok; tıklanan pinin sessizce kaybolması; 3,5 sn'lik toast'ın önemli uyarıyı ezmesi | Tüm ekranlar; özellikle mini oyunlar, gece açık fazı, rapor geçişi, kayıt/ayarlar, olay pinleri |
| **HCI-04** | **Öğrenilebilirlik & tutorial** | Oyuncu ilk 10 dakikada ne yapacağını öğrenebiliyor mu? Tutorial adımları tekrar etmiyor, çelişmiyor ve oyunun gerçek kontrolleriyle uyumlu mu? Yardım her an ulaşılabilir mi? | Kara Necmi öğreticisi tek aktif yönerge mi (r18 `03_tutorial`: "Pick a corner to play." + "Press Got it, then pick a corner game." + "Click a street game, then set your bet." aynı şeyi üç kez); "Got it" ile buton "GOT IT" uyumu (V14); Hi-Lo 3 adımlı yardımın başlıkla tekrarı (V26); gece 2'de hâlâ temel tutorial (V65); attribute etkilerinin açıklanması (H-19) | Aynı talimatın üst üste 2–3 kez yazılması; buton adının metinde farklı yazılması; oyuncunun yapamayacağı eylemi ("Press Got it") söylemesi; öğreticinin kalıcı kapanmaması | `03_tutorial`, `04_street_scene`, `05_street_minitable_hilo`, ilk PLAN (`09_venue_plan`, `06_venue_night`), karakter oluşturma, ilk karar kartı, gazete/cutscene ilk kez |
| **HCI-05** | **Tutarlılık & standartlar** | Aynı kavram her yerde aynı adla, aynı sayı formatıyla, aynı ikon/renk diliyle mi? Cash / venue value / REP / Rating / Attraction gibi metrikler tek anlam mı taşıyor? Ton ve hitap tutarlı mı? | `V68` RETURN TO STREET vs RETURN TO CASINO; `V64` Rating vs REP vs Reputation; `V27` "x1,91" vs "3.15×"; `V51` CANDIDATES (2) vs New candidates (3); `V39` randomize özeti ile NAME alanı farklı; r18 `21_phone`: başlık "Kara Necmi" iken portre üniformalı polis memuru; toast ikon semantiği (V67) | Aynı değerin iki ekranda farklı etiketle gösterilmesi; pozitif/negatif renk anlamının ters dönmesi; İngilizce metin içinde Türkçe kalıntı/format; bir karakterin iki farklı portresi | Tüm ekranlar; özellikle HUD ↔ rapor ↔ harita ↔ sıralama; mini oyun başlık/sonuç şeritleri; gazete/cutscene/telefon; kayıt tarih formatı |
| **HCI-06** | **Kullanıcı kontrolü & özgürlük** | Oyuncu her modal/kart/akıştan güvenle çıkabiliyor mu? Kapatma/iptal/geri/pause/skip var mı ve tutarlı mı? Modal açıkken arka plan etkileşimi kilitli mi? Dead-end veya zorunlu bekleme var mı? | Mini oyun modalı açıkken dış HUD/Objectives/END NIGHT parlak ve tıklanabilir görünüyor (r18 `05d_shell`; V25); kapatma yolları (X / CANCEL / DONE / ESC) çok mu (V08); ayarlarda çift RESUME (V43); PLAN'da CANCEL pasif mi (V08); düşük kasa telefonunda tek HANG UP (r18 `21_phone`); cutscene SKIP/ileri-geri (V50); karar kartı ESC ile kapanmamalı ama seçim net olmalı | Modal arkasındaki butona yanlışlıkla tıklayıp geceyi kapatmak; hile zamanlama sırasında Space'in pause ile çakışması (H-23); çıkışı olmayan ekran; iki farklı "kapat" davranışı | Mini oyun modalları, PLAN, karar kartı, gece açık fazı, kayıt yükleme, ayarlar, gazete/cutscene, telefon, şehir haritası modal ailesi |
| **HCI-07** | **Hata önleme & kurtarma** | Oyuncu geçersiz/eksik/tehlikeli bir aksiyondan önce uyarılıyor mu? Pasif butonlar belli mi, hata mesajı ne yapılacağını söylüyor mu, geri dönüş/kurtarma var mı? Gereksiz onay var mı? | Yetersiz bakiye/geçersiz bahis/çakışan yerleştirme; 0 puan varken `-` butonu aktif görünüyor (V40); kilitli gardırop öğesinde Buy aktif görünüyor (V44); `%0` olasılıklı Higher butonu (V62); çökme/veri kaybı: otomatik kayıt + manuel yuva + üzerine yazma onayı (OYNA_VE_TEST_ET); yanlışlıkla END NIGHT | Hatalı girişin sessizce yutulması; "Cannot place here" toast'ının nedenini söylememesi; kilitli öğede satın alma denemesi; gece ortasında çıkışta onaysız kayıt kaybı | Mini oyun bahis/aksiyon alanları, PLAN yerleştirme, karakter oluşturma, gardırop, personel, kayıt/ayarlar, karar kartı, şehir haritası satın alma/taşınma |
| **HCI-08** | **Bilişsel yük & bilgi mimarisi** | Ekran aynı anda kaç karar/rakam/ikon sunuyor? Öncelik hiyerarşisi doğru mu? Oyuncu hangi bilgiye nerede bakacağını biliyor mu? Panel yoğunluğu karar yorgunluğu yaratıyor mu? | Üst HUD 5 kaynak + gece + sıralama + objectives + Necmi + alt ikon barı aynı anda; modal açıkken hepsi görünür (r18 `05d_shell`); rapor 3 sütun + 7 gece grafiği + milestone (V30/V32); personel satırında 5 aksiyon + stat (V47); PLAN'da 6 sekme + 10 kategori (r18 `06_venue_night`); iki chip seçici (V66) | Birincil CTA'nın ikincil butonlarla aynı görsel ağırlıkta olması; aynı ekranda 3'ten fazla tipografik basamak; boş panellerin bilgiyi seyreltmesi; modal + arka plan HUD'un birlikte yarışması | HUD tüm sahneler, PLAN paneli, gece raporu, personel/gardırop, karar kartı, şehir haritası, ayarlar, gazete |
| **HCI-09** | **Ekonomi şeffaflığı & güven** | Para/ödül/risk/olasılık kuralları açık mı? Oyuncu bir sayının nereden geldiğini, kazancın/kaybın nasıl oluştuğunu ve neden değiştiğini anlayabiliyor mu? Oyunlaştırma kurgu sınırında mı kalıyor; gerçek kumar teşviki yok mu? | **r18 `12_report`:** INCOME $515 (Gaming $480 + Drink $35), EXPENSES $0, ama NET PROFIT +$120 — fark açıklanmıyor; 7-night grafikte 2–7 sıfır, 1. gece yok (V63); Key Metrics 0.0/0%/0%; sokak raporu net = cash delta (V54); slot BET $25 iken panel $10 (V56); rulet çarkı/top kazananı göstermiyor (V57); Rep/REP ölçeği (V64); PhoneCall $100 teklifi belirsiz (r18 `21_phone`) | Gelir − gider ≠ net; kaybın nedeni rapor satırından çıkmıyor; olasılık/çarpan açıklaması ile gösterilen ödeme çelişiyor; "borç/faiz" koşulları belirsiz; kurgu içi olmayan gerçek para/ödül çağrışımı | Gece/sokak raporu, mini oyun sonuç panelleri, HUD cash, slot/rulet/blackjack/Hi-Lo, PLAN eşya/kira/maaş, borç/kredi, gazete/telefon, karar kartı |
| **HCI-10** | **Oyun döngüsü & anlamlı seçimler** | Hedef → risk → seçim → sonuç → ilerleme zinciri görünür mü? Seçimlerin gerçek bedeli/faydası var mı, sonuç oyuncunun kararına bağlanıyor mu? Zorluk/denge hissi (flow) korunuyor mu; ilerleme geri bildirimi (milestone, $500, yeni oda) var mı? | Karar kartı seçenekleri etki chip'leriyle net mi (V53); Hi-Lo "Al ya da devam" kararı anlamlı mı (V16); PLAN'da hazır-oluş şeridi ve tahmini gece (H-20); `$500` hedefi HUD'da ilerliyor mu (V65); karar sonrası sonuç ekranda görünüyor mu (V31); başarısızlıkta neden anlaşılıyor mu (P5) | Seçimin etkisinin görünmemesi; seçimden sonra ekranda hiçbir değişiklik olmaması; gece 2–3 dk'lık döngüde "bir sonraki büyük adım"ın görünmemesi; anlık olay pininin sonuçsuz kaybolması (V59) | Sokak döngüsü, mini oyunlar, PLAN → gece → rapor → karar, şehir haritası/taşınma, milestone'lar, gazete/cutscene büyük anlar |
| **HCI-11** | **Erişilebilirlik & kapsayıcılık** | Metin kontrastı ≥ 4.5:1 (büyük metin ≥ 3:1), arayüz bileşeni kontrastı ≥ 3:1 mi? Font boyutları 1280×720'de okunur mu? Bilgi yalnız renkle mi veriliyor? Klavye odağı görünür ve mantıklı mı? Hareket/timing/zaman baskısı ayarlanabilir mi? | r18 `03_tutorial` açık gri yardımcı satırlar krem zeminde zayıf (V14); r18 `21_phone` telefon metni görselin üstünde düşük kontrast; `V42` 11px ham ISO tarih; `V53` Heat artışı yeşil (anlam ters); `V67` toast ikon/renk semantiği; alt bar ikonları etiketsiz (V14); timing bar hileleri (D-08) yalnız klavye — alternatif/ayar var mı?; hedef boyutu ≥ 44×44 px | Renk dışı ipucu olmayan kırmızı/yeşil durumlar; hover-only bilgi; yalnız Space ile yapılan hile ve pause çakışması; düşük kontrast ikincil metin; 1280×720'de taşan/kırpılan buton | Tüm ekranlar; özellikle tutorial, HUD, mini oyunlar (hile/zamanlama), rapor, kayıt/ayarlar, karar kartı, gardırop/personel, telefon/gazete |
| **HCI-12** | **Anlatı / ton tutarlılığı** | 1980'ler Harbor City, yeraltı casino patronu fantezisi ve mizahi ton mekaniklerle uyumlu mu? Kurgu netliği korunuyor mu (gerçek kumar reklamı değil, kurgu karakterler)? Karakter isim/portre/ses tonu tutarlı mı? | r18 `21_phone`: "Kara Necmi" başlığı altında üniformalı polis portresi; `V13` 1980ler sokak atmosferi; `V49` gazete dönem dili; `V50` cutscene sinematik sunum; `V37/V38` ana menü–karakter sanat dili; `V68` dönüş butonu; karar kartı metinleriyle etkilerin uyumu | Ciddi ekonomik/ahlaki anın oyuncak gibi sunulması; karakterin bir sahnede farklı kişi gibi görünmesi; dönem dışı UI/ikon; kurgu dışı gerçek dünya ödeme/ödül dili | Ana menü, karakter oluşturma, gazete, cutscene, telefon, karar kartları, rapor başlıkları, şehir haritası, gardırop/personel isimleri |

### 3.1 Hızlı tarama sırası (her ekran için 60 saniye)

1. **Bak (HCI-01/02):** Bu ekranda dünya mantıklı mı? Tıklanabilirler belli mi?
2. **Durumu oku (HCI-03/05/09):** Cash/gece/el/hedef aynı mı? Sayılar tutuyor mu?
3. **Dene (HCI-06/07):** Çıkış, iptal, pause, hata, geri dönüş var mı? (Canlı gerekiyorsa etiketle.)
4. **Düşün (HCI-08/10/12):** Bir sonraki adım ve seçimin bedeli net mi? Ton doğru mu?
5. **Ölç (HCI-11):** Kontrast, font, renk-dışı ipucu, odak, hedef boyutu.

---

## 4. Şiddet ve Puanlama

### 4.1 Nielsen 0–4 şiddet ölçeği (bulgu başına)

| Şiddet | Ad | Tanım (House Edge uyarlaması) | Mevcut QA dili |
|---:|---|---|---|
| **4** | **Felaket / bloklayan** | Oyuncu ilerleyemiyor, veri kaybı/çökme var, veya oyun yanlış/çelişkili ekonomi kararı verdiriyor (kritik akış durur). Düzeltilmeden teslim edilemez. | **S1** |
| **3** | **Büyük** | Oyuncu yanlış anlıyor veya önemli bir adımı kaçırıyor; güven/ton ciddi zedeleniyor; ana döngüde belirgin engel. | **S1** |
| **2** | **Küçük** | Akışı tamamen kesmeyen ama ekstra çaba, tereddüt veya yanlış tıklama riski yaratan sorun; yardım/etiket eksikliği; tutarsızlık. | **S2** |
| **1** | **Kozmetik** | Yalnız cilalama; anlamayı/oynanışı değiştirmeyen dil, hizalama, küçük tutarsızlık. | **S3** |
| **0** | **Problem değil** | Heuristik kontrol edildi, bulgu yok. | — |

**Eşleme kuralı (net):** S1 = şiddet 3–4 · S2 = şiddet 2 · S3 = şiddet 1 · 0 = bulgu yok. Görsel denetimdeki bir V-ID ile aynı kök nedeni paylaşan bulgu, HCI açısından daha yüksek kullanıcı etkisi taşıyorsa kendi şiddetiyle yazılır ve V-ID'ye linklenir; tekrar V-ID açılmaz.

### 4.2 Ekran/akış özet puanı — basit ve sabit formül

**Hücre (ekran × heuristik):** O ekranda o heuristikteki **en yüksek bulgu şiddeti** (0–4). Bulgu yoksa `0`; ekran o heuristik için değerlendirilmediyse `—` (kapsam dışı; toplama girmez).

**Heuristik Risk Skoru (HRS, 0–3):** Akış/özellik düzeyinde her heuristik için:

| HRS | Koşul |
|---:|---|
| **0** | O heuristikte bulgu yok (şiddet 0) |
| **1** | En yüksek şiddet 1 (yalnız kozmetik) |
| **2** | En yüksek şiddet 2 (küçük ama gerçek kullanılabilirlik sorunu) |
| **3** | En yüksek şiddet 3 veya 4 (büyük/felaket) |

**Ekran Risk Puanı (ERP, 0–4):** O ekrandaki tüm bulguların en yüksek şiddeti. Ekran kararı:
- **GEÇTİ:** ERP ≤ 1 (yalnız kozmetik veya temiz)
- **KOŞULLU:** ERP = 2 (S2; düzeltme planlanır, engel değil)
- **KALDI:** ERP ≥ 3 (S1; düzeltilmeden o ekran/akış kabul edilmez)

**Akış skoru:** Bir kritik akışın (ör. "sokak → mini oyun → rapor") skoru = akıştaki ekranların en yüksek ERP'si; ayrıca **S1 sayısı** ve **HRS toplamı (0–36)** rapor başlığında özetlenir. Toplam skor yorumu:
- 0–6: düşük risk · 7–14: orta risk, iyileştirme planlanmalı · 15–24: yüksek risk, S1'ler öncelikli · 25–36: kritik, teslim engeli.

**Örnek:** Bir akışta HCI-01 şiddet 3 (HRS 3), HCI-04 şiddet 2 (HRS 2), HCI-09 şiddet 3 (HRS 3), diğerleri 0 → toplam HRS = 8, S1 = 2, akış ERP = 3 → **KALDI**.

### 4.3 Önceliklendirme (S1/S2/S3 + iş paketi)

| Öncelik | Koşul | Aksiyon |
|---|---|---|
| **P0** | Şiddet 4 veya kritik akışta şiddet 3 (ekonomi/veri/ilerleme bloke) | Aynı QA turu içinde düzeltme veya açık kabul gerekçesi; WP-HCI-0x |
| **P1** | Şiddet 3 (ana akış dışı) veya tekrarlayan şiddet 2 demeti | Sonraki düzeltme dalgası; WP-HCI-1x |
| **P2** | Şiddet 2 tekil / şiddet 1 demeti | Planlı iyileştirme; WP-HCI-2x |
| **P3** | Şiddet 1 tekil | Fırsat bulunca rötuş; V-ID ile birleştirilebilir |

---

## 5. Yöntem ve Adil Değerlendirme

### 5.1 Girdi hijyeni (değerlendirme öncesi)

1. **Tek commit:** Kareler aynı `HEAD`'ten alınmış olmalı; `git rev-parse --short HEAD` rapor başlığına yazılır. `r17`/`ahmet`/`r18` gibi farklı setler karıştırılmaz; eski kare kullanılacaksa `_ESKI` etiketi ve gerekçesi yazılır.
2. **Tam kare seti:** 1920×1080, en az QA profilindeki zorunlu kareler; kritik akışların her adımı için en az bir kare. Eksik kare "kanıtlanmadı" olarak işaretlenir; bulgu yazılmaz.
3. **Lint + görsel kapı çıktısı:** `SCREENSHOT_LINT_rN.md` ve `VISUAL_GATE_rN.md` (veya `VISUAL_AUDIT` V-ID listesi) değerlendiricilere verilir; çakışma önlenir.

### 5.2 Ekran envanteri ve kritik akışlar

**Ekran grupları (envanter):**
- **A — Giriş & Kimlik:** ana menü (`01`, `01b`, `09_continue`), karakter oluşturma (`02`, `02b`, `02c`, `02d`), kayıt yuvaları (`23`, `23b`, `23c`), ayarlar (`27`, `27b`, `27c`).
- **B — Sokak & mini oyunlar:** tutorial/sokak (`03_tutorial`, `04_street_scene`, `07_hud_goal`), Hi-Lo/Barbut/Shell/High-card masaları (`03_street_hand`, `05*`, `08_minigame`), sokak raporu (`06_street_report`), olay pinleri (`06b`, `06c`).
- **C — Mekân, gece, karar, rapor, şehir, anlatı:** PLAN (`09*`, `15*`, `25b`, `26b`, `26c`, `26d`), gece (`06_venue_night`, `10*`, `25`, `26`), toast'lar (`09b–d`), karar kartı (`10b`, `19`), gece raporu (`12*`), şehir haritası/sıralama/taşınma (`08*`, `18*`, `24`), gardırop/personel (`16*`, `17*`), gazete/telefon/ara sahne (`20`, `21`, `22`).

**Kritik akışlar (uçtan uca kontrol listesi):**
1. İlk açılış / ana menü → karakter oluşturma → başlangıç.
2. Sokak: tutorial → oyun noktası seç → bahis → el → sonuç → gece bitiş.
3. Sokak raporu → `$500` / ilk mekân hedefi → şehir haritası.
4. Mekân satın alma → PLAN (temizlik, masa, personel, dekor) → `Open Night`.
5. Gece açık fazı (hız/pause, olay pinleri, anlık olaylar) → karar kartı → gece raporu → sonraki gece.
6. Rapor → karar sonucu / milestone → şehir haritası / sıralama / taşınma.
7. Kayıt (autosave + manuel) → ayarlar → çıkış → `Continue` / `Load Game`.
8. Gazete / telefon / ara sahne (büyük anlar) → devam.
9. (Varsa) 60. gece kariyer özeti ve sınırlı kapsamda erken bitiş (haciz/baskın) ekranları.

### 5.3 Değerlendirici yapısı ve süreç

- **Taze 2–3 bağımsız değerlendirici** (her biri yeni ajan/oturum; önceki turların sonucunu taşımaz). Ekran grupları A/B/C aralarında bölünür; her değerlendirici kendi grubundaki **tüm 12 heuristiği** uygular.
- **1. tur — Bireysel toplama (çapraz konuşma yok):** Her değerlendirici kendi ekran grubu için bulgu kartlarını yazar. Başka grubun ekranına dair bulgu görürse ayrı "çapraz not" olarak işaretler; ana rapora konsensüste girer.
- **2. tur — Konsensüs / dedupe:** Ayrı ve kısa bir sentez görevi (taze ajan veya aynı oturumun kısa devamı):
  1. Aynı ekran + aynı kök neden + aynı heuristikteki bulguları tek `HCI-RN-xx` ID'sinde birleştirir (en yüksek şiddet korunur, kanıtlar birleştirilir).
  2. V-ID çakışmalarını işaretler: yalnız görselse V-ID'ye bağlar ve HCI kartı açmaz; kullanıcı etkisi varsa hem V-ID linki hem HCI kartı kalır.
  3. Şiddet kalibrasyonu yapar: iki değerlendirici aynı bulguya farklı şiddet verdiyse gerekçeli olarak tek şiddete bağlar (genelde kullanıcı etkisi yüksek olan esas alınır; emin olunamayan "canlı doğrulama gerekli" etiketi alır).
  4. Yanlış pozitif filtresini uygular (bkz. §5.5).
  5. Matris, özet ve WP tablosunu doldurur.
- **3. tur — Doğrulama:** Düzeltmeler sonrası yeni kare setiyle yalnız ilgili bulgular yeniden kontrol edilir (`HCI_REVIEW_rN.md` "Doğrulama" bölümü). Canlı gerektiren maddeler oynanış/otomasyon kaydı olmadan "kapandı" sayılmaz.

### 5.4 Bulgu kartı zorunlu alanları

| Alan | İçerik |
|---|---|
| **ID** | `HCI-R<N>-<no>` (ör. HCI-R18-03) |
| **Ekran / kare** | Ekran adı + `references/out/onizleme/rN/<dosya>.png` (veya `docs/media/screenshots/...`) + kırpma/koordinat |
| **Heuristik** | Birincil `HCI-XX`; gerekirse `yan: HCI-YY` |
| **Şiddet** | 0–4 + S1/S2/S3 eşlemesi |
| **Etiket** | `[Kare]` (ekran görüntüsünden kanıtlanabilir) · `[Canlı]` (etkileşim/zamanlama/klavye/ses — oynatma gerekli) · `[Kod]` (kaynaktan çıkarıldı, canlı teyit gerekli) |
| **Kanıt** | Ne görünüyor: piksel/konum/metin/sayı; varsa kaynak dosya:satır; **kanıtsız ifade yazılmaz** |
| **Kullanıcı etkisi** | Oyuncu ne yanlış anlar/kaçırır/yaşar; hangi tasarım hedefi (P1–P6, D-xx) zedelenir |
| **Öneri** | Tür: **Kod / UI / Veri-mantık / Sanat** + tek cümlelik düzeltme; mümkünse kabul kriteri |
| **İlişki** | Varsa V-ID (ör. `V69`, `V12`), H-xx (Dalga 1), D-xx; yoksa "yeni" |
| **Doğrulama** | Yeni kare adı / canlı senaryo / test adı (ör. "r19 `12_report` + HUD cash delta eşleşmesi") |

### 5.5 "Canlı/oynatma gerekli" etiketi ve yanlış pozitif filtresi

**Canlı/oynatma gerekli (`[Canlı]`) olan maddeler** — ekran görüntüsünden doğrudan ölçülemez:
- tıklama sonrası tepki süresi, animasyon akıcılığı, geçiş gecikmesi;
- hover/focus/klavye odak sırası, Tab/Enter/Esc davranışı, tuş çakışmaları (ör. Space = pause vs hile);
- ses geri bildirimi ve ses–görsel senkronu;
- modal arkası tıklanabilirlik, tooltip gecikmesi, toast kuyruğu;
- kayıt yükleme/çökme/veri kalıcılığı, gece akışında pause/skip davranışı;
- gerçek zamanlı gece sırasında olay pinlerinin görünürlüğü/kaçırılması.

Bu maddeler için bulgu yazılırken kanıt karede görünen kısımla sınırlanır; etkileşim iddiası `[Canlı]` etiketi ve "doğrulanması gereken senaryo" olarak ayrılır. **Kanıtlanmamış iddia bulgu değildir; "Doğrulanamayanlar" listesine yazılır.**

**Yanlış pozitif filtresi (konsensüste her bulguya uygulanır):**
1. **Kanıt var mı?** Kare adı + görünen öğe/koordinat/metin veya kod referansı yoksa bulgu silinir.
2. **Gerçekten ekranda mı?** Eski sürüm, farklı build, yanlış dosya adı (ör. `23c` PLAN gösteriyor) veya yakalama artefaktı ise bulgu değil, "kanıt kalitesi" notu olur.
3. **Görsel mi, HCI mı?** Yalnız estetik/hizalama/kontrast ise V-ID'ye yönlendirilir; oyuncunun anlaması/kararı/akışı etkileniyorsa HCI bulgusu kalır.
4. **Zaten V-ID'de var mı?** Aynı kök neden tekrar açılmaz; V-ID linklenir. Kullanıcı etkisi V-ID'de yazılmamışsa HCI kartı bunu tamamlar.
5. **Tasarım kararı mı?** `DECISIONS.md` ile çelişen bir "hata" tasarım kararı olabilir; kararın kendisi tutarsız/zararlıysa bulgu "tasarım kararı gözden geçirilmeli" olarak açılır ve D-xx'e atıf yapılır.
6. **Çıkarım mı?** Kod okumasıyla ulaşılan davranış `[Kod]` etiketi ve canlı doğrulama maddesi olmadan S1/S2 sayılmaz; en fazla "risk" notu olur.

### 5.6 Görsel denetim (V-ID) ile ilişki haritası

Bu tablo, HCI değerlendiricisinin hangi V-ID'lerin hangi heuristikle ilişkili olduğunu hızla görmesi içindir; **V-ID'lerin yerine geçmez, tekrar açılmaz.**

| Heuristik | İlgili V-ID'ler (görsel denetim) | HCI'nın eklediği katman |
|---|---|---|
| HCI-01 | V01, V02, V05, V10, V11, V22, **V69** | Prop'lar düzgün olsa bile yerleşim/uzamsal mantık, yön bulma, oda/masa/dealer/guest mantığı |
| HCI-02 | V03, V12, V22, V44, V61, V66 | Tıklanabilirlik sezgisi, seçim/oyun bağı, yanıltıcı aktif görünüm |
| HCI-03 | V25, V55, V56, V58, V59, V60, V62, V65, V67 | Durum/sonuç/ilerleme geri bildirimi, faz ve gece döngüsü |
| HCI-04 | V14, V26, V65 | İlk 10 dk öğrenme eğrisi, tutorial tekrar/çelişki, yardım erişimi |
| HCI-05 | V08, V27, V39, V51, V64, V67, V68 | Kavram/terminoloji/metrik/format/ikonografi tutarlılığı, ton |
| HCI-06 | V08, V23, V25, V43, V50 | Çıkış/iptal/pause/skip, modal odak kilidi, dead-end |
| HCI-07 | V40, V44, V48, V62 | Geçersiz/eksik aksiyon önleme, pasif durum, kurtarma, veri kaybı |
| HCI-08 | V17, V24, V30, V32, V33, V47, V51, V66 | Öncelik hiyerarşisi, karar yorgunluğu, bilgi mimarisi |
| HCI-09 | V16, V54, V55, V56, V57, V63, V64 | Ekonomi aritmetiği, olasılık/ödeme açıklığı, güven, kurgu sınırı |
| HCI-10 | V16, V31, V53, V59, V65 | Hedef–risk–seçim–sonuç döngüsü, anlamlı seçim, ilerleme hissi |
| HCI-11 | V14, V41, V42, V43, V45, V52, V67 | Kontrast/font/renk-dışı ipucu/klavye/hareket/timing erişilebilirliği |
| HCI-12 | V13, V37, V38, V49, V50, V68 | Kurgu, 1980ler tonu, karakter/portre tutarlılığı, etik çerçeve |

---

## 6. Çıktı Şablonu

Değerlendirme çıktısı `docs/qa/HCI_REVIEW_r<N>.md` dosyasına aşağıdaki sırayla yazılır. Şablon içindeki örnek satırlar §7 pilotundan alınmıştır.

### 6.1 Başlık ve özet

```markdown
# House Edge — HCI Değerlendirmesi (Tur r<N>)

- Tarih / değerlendiriciler: <isimler, taze oturumlar>
- Commit: `<hash>` · Kare seti: `references/out/onizleme/r<N>/` · Görsel denetim: `docs/qa/VISUAL_AUDIT_...` / `VISUAL_GATE_r<N>.md`
- Kapsam: <ekran grupları A/B/C> · Kapsam dışı: <varsa>
- Yöntem: bireysel toplama → konsensüs/dedupe → şiddet kalibrasyonu; `[Canlı]` maddeler ayrı listelendi.

| Ölçüt | Toplam |
|---|---:|
| Bulgu (dedupe sonrası) | ... |
| S1 (şiddet 3–4) / S2 (2) / S3 (1) | ... / ... / ... |
| HRS toplamı (0–36) | ... |
| En yüksek ERP | ... |
| Canlı doğrulama bekleyen madde | ... |
```

### 6.2 Özet tablo (heuristik bazında)

| HCI | Ad | Bulgu | S1 | S2 | S3 | En yüksek şiddet | HRS (0–3) | Öne çıkan ekran(lar) |
|---|---|---:|---:|---:|---:|---:|---:|---|
| HCI-01 | Mekânsal tutarlılık & gerçek-dünya mantığı | 1 | 1 | 0 | 0 | 3 | 3 | `04_street_scene` |
| … | … | | | | | | | |

### 6.3 Ekran × heuristik matrisi

Hücre = o ekranda o heuristikteki en yüksek şiddet (`0` bulgu yok, `—` kapsam dışı/değerlendirilmedi, `0–4`). Kalın hücreler S1'i (≥3) gösterir.

| Ekran / kare | HCI-01 | HCI-02 | HCI-03 | HCI-04 | HCI-05 | HCI-06 | HCI-07 | HCI-08 | HCI-09 | HCI-10 | HCI-11 | HCI-12 | ERP |
|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| `03_tutorial` | 0 | 1 | 0 | **2** | **2** | 0 | 0 | 1 | 0 | 0 | 2 | 0 | 2 |
| `04_street_scene` | **3** | 2 | 0 | 1 | 0 | 0 | 0 | 1 | 0 | 0 | 1 | 0 | 3 |
| `05d_shell` | 0 | 0 | 1 | 0 | 0 | **2** | 0 | **2** | 0 | 0 | 0 | 0 | 2 |
| `12_report` | 0 | 0 | 2 | 0 | 1 | 0 | 0 | 2 | **3** | 1 | 1 | 0 | 3 |
| `21_phone` | 0 | 0 | 2 | 0 | **2** | **2** | 0 | 0 | 0 | 2 | 2 | 2 | 2 |

> Matris yalnızca pilot ekranlarını içerir; tam değerlendirmede envanterdeki tüm ekranlar satır olarak eklenir.

### 6.4 Bulgu kartları (tablo veya kart biçimi)

**Kart biçimi (özet tablo yanında tekrarlanabilir):**

```markdown
### HCI-R18-01 — <kısa başlık>
- **Ekran/kare:** `r18/04_street_scene.png` · **Heuristik:** HCI-01 (yan: HCI-02) · **Şiddet:** 3 (S1) · **Etiket:** [Kare]
- **Kanıt:** <ne görünüyor; koordinat/metin/sayı>
- **Kullanıcı etkisi:** <oyuncu ne anlamaz/kaybeder; hangi hedef>
- **Öneri (Kod/UI/Veri/Sanat):** <tek cümle + kabul kriteri>
- **İlişki:** V69, V10, V12 · **Doğrulama:** <yeni kare / canlı senaryo / test>
```

**Kısa tablo biçimi (raporun ana tablosu):**

| ID | Ekran / kare | HCI | Şiddet | Etiket | Kanıt | Kullanıcı etkisi | Öneri (tür) | İlişki | Doğrulama |
|---|---|---|---|---:|---|---|---|---|---|---|
| HCI-R18-01 | `04_street_scene` | HCI-01 | 3 (S1) | Kare | … | … | … | V69, V10, V12 | yeni rN kare + hover tıklama |
| … | | | | | | | | | |

### 6.5 İş paketi tablosu

| WP | Öncelik | Hedef (tek cümle) | HCI / V-ID | Öneri türü | Kabul kriteri | Doğrulama | Bağımlılık |
|---|---|---|---|---|---|---|---|
| WP-HCI-01 | P0 | … | HCI-R18-01 / V69 | Kod + UI + Sanat | … | … | WP-1 vb. |

### 6.6 Doğrulanamayanlar / canlı gerekenler

| No | Ekran / akış | Ne doğrulanmalı | Neden karede yok | Önerilen senaryo |
|---|---|---|---|---|
| L-01 | Mini oyun modalları | Modal arkası tıklama engeli | Etkileşim karede görünmez | Canlıda modal açıkken END NIGHT/Objectives tıklama denemesi |

### 6.7 Doldurulmuş örnek satırlar (pilot §7'den)

| ID | Ekran / kare | HCI | Şiddet | Etiket | Kanıt (kısa) | Kullanıcı etkisi | Öneri türü | İlişki |
|---|---|---|---|---:|---|---|---|---|
| HCI-R18-01 | `r18/04_street_scene.png` | HCI-01 | 3 (S1) | Kare | 4 oyun noktası tek dar kaldırım şeridinde; Hi-Lo kasası ile High-card lambası yan yana; PLAY rozeti ile tooltip farklı hedeflerde | Hangi noktanın hangi oyun olduğu ve seçili olduğu zor okunur; sokak inandırıcılığı düşer | Sanat + Kod + UI | V69, V10, V11, V12 |
| HCI-R18-02 | `r18/03_tutorial.png` | HCI-04 | 2 (S2) | Kare | Aynı talimat üç kez: "Pick a corner to play." / "Press Got it, then pick a corner game." / "Click a street game, then set your bet." | Öğretici gürültülü; hangi adımın aktif olduğu belirsiz | UI + Metin | V14 |
| HCI-R18-03 | `r18/12_report.png` | HCI-09 | 3 (S1) | Kare | Income $515, Expenses $0, Net Profit +$120; fark $395 açıklanmıyor | Oyuncu raporu denetleyemez, ekonomiye güveni sarsılır | Kod + UI (veri/mantık) | V30, V54, V63 |
| HCI-R18-04 | `r18/05d_shell.png` | HCI-06 | 2 (S2) | Kare + Canlı | Modal açıkken üst HUD, Objectives, alt bar ve END NIGHT tam parlaklıkta | Yanlış tıklama/geceyi kapatma riski; katman odağı belirsiz | UI + Kod | V25 |
| HCI-R18-05 | `r18/21_phone.png` | HCI-05 | 2 (S2) | Kare + Canlı | Başlık "Kara Necmi", portre üniformalı polis; metin telefon görselinin üstünde; yalnız HANG UP; HUD $3,000 iken "pockets emptier" | Karakter/ton güveni ve $100 teklifinin anlamı belirsiz; akış kilitleniyor | Sanat + UI + Kod | yeni (V69 dışı) |

---

## 7. Pilot — Mevcut Karelerden 5 Gerçek HCI Bulgusu

> **Amaç:** Formatı ve şiddet dilini kanıtlamak. Bu bölüm **tam değerlendirme değildir**; tam HCI değerlendirmesi QA sonrası taze tam kare setiyle ayrı ajanlarda yapılacaktır. Kanıtlar `references/out/onizleme/r18/` karelerinden alınmıştır; canlı gerektiren kısımlar `[Canlı]` etiketlidir.

### HCI-P-01 — Sokak oyun noktaları aynı dar köşede kümelenmiş; seçim ve etiket bağı belirsiz

- **Ekran/kare:** `r18/04_street_scene.png` (aynı yapı `r18/03_tutorial.png`, `r18/07_hud_goal.png`; `ahmet/04_street_scene.png`) · **Heuristik:** HCI-01 (yan: HCI-02) · **Şiddet:** 3 (S1) · **Etiket:** `[Kare]`
- **Kanıt:** Dört oyun noktası (Hi-Lo case, High-card lamp, Shell box, Barbut wall) aynı dar kaldırım bandında toplanmış; High-card lamp binanın pencere denizliğine yapışık, Barbut wall sağda yüzen bir duvar paneli gibi duruyor; Hi-Lo kasası ile High-card lambası arasında neredeyse boşluk yok. Seçili görünen Hi-Lo için "PLAY" rozeti kasabın değil, High-card lambasına yakın ara bölgenin üstünde; tooltip ise ekranın ortasında, Kara Necmi'nin üstünde (V12). Sokakta dört noktanın hangi köşede/cepheye ait olduğunu ayıran bir uzamsal hiyerarşi yok; tüm oyunlar tek bir "sokak köşesi" izlenimi veriyor.
- **Kullanıcı etkisi:** Oyuncu ilk bakışta dört oyun noktasını ayırt edemiyor, seçili olanı yanlış prop'la eşleştirebiliyor; sokak "gerçek bir yer" değil "yapıştırılmış panayır" gibi okunuyor. Kullanıcının V69 örneğiyle birebir örtüşür: prop'lar düzeltilse bile mekânsal/gerçek-dünya mantığı ve yön bulma sorunu sürer.
- **Öneri (Sanat + Kod + UI):** Noktaları dört ayrı cephe/köşeye (kasa → tezgâh nişi, lamba → katlanır masa + bank, kutu → kaldırım ortası, barbut → binaya bitişik duvar nişi) dağıt; her noktaya zemin teması/gölge ve ayırt edici siluet ver; seçim gösterimini tek "halka + isim etiketi + PLAY" bileşenine bağla ve tooltip'i prop'un ekran koordinatına anchor'la. **Kabul:** Dört nokta arasında en az bir karakter boyu boşluk; seçili prop'ta tek görsel seçim göstergesi; tooltip seçili prop'un üstünde.
- **İlişki:** V69 (kullanıcı örneği), V10, V11, V12 · **Doğrulama:** Yeni `rN/04_street_scene.png` + canlı hover/tıklama testi (`[Canlı]`: hover'da prop vurgusu ve etiket bağı).

### HCI-P-02 — Tutorial aynı talimatı üç kez tekrarlıyor, buton adıyla metin uyumsuz

- **Ekran/kare:** `r18/03_tutorial.png` · **Heuristik:** HCI-04 (yan: HCI-05, HCI-11) · **Şiddet:** 2 (S2) · **Etiket:** `[Kare]`
- **Kanıt:** Ekranda aynı yönerge üç farklı yerde: (1) Objectives altındaki kapsül "Pick a corner to play."; (2) Kara Necmi paneli "Press Got it, then pick a corner game."; (3) panelin alt satırı "Click a street game, then set your bet." Buton "GOT IT" (tam büyük) yazarken metin "Got it" diyor; panelin alt satırı açık gri/krem üzerinde zayıf kontrastlı. Alt bardaki dört ikon (çekiç, kişi, para, grafik) etiketsiz.
- **Kullanıcı etkisi:** İlk 10 dakikada oyuncu hangi adımın aktif olduğunu ve "Got it"ın neyi onayladığını ayırt etmekte zorlanıyor; tekrar metin öğreticiyi gürültülü gösteriyor; düşük kontrast yardımcı satırı 1280×720'de daha da zorlaşıyor.
- **Öneri (UI + Metin):** Tutorial açıkken Objectives altındaki tekrar kapsülünü gizle veya tek ilerleme satırına çevir; panelde tek cümle bırak ("Press GOT IT, then pick a street game."); buton etiketiyle birebir aynı büyük harf kullan; yardımcı satırı kaldır veya koyulaştır/büyüt; alt bar ikonlarına kısa etiket/tooltip ekle. **Kabul:** Aynı talimat bir ekranda yalnız bir kez; metin–buton etiketi birebir; yardımcı metin ≥ 4.5:1.
- **İlişki:** V14 · **Doğrulama:** Yeni `rN/03_tutorial.png` + kontrast örneklemi.

### HCI-P-03 — Gece raporunda gelir–gider–net aritmetiği tutmuyor; boş gider paneli ve eksik grafik

- **Ekran/kare:** `r18/12_report.png` · **Heuristik:** HCI-09 (yan: HCI-03, HCI-08) · **Şiddet:** 3 (S1) · **Etiket:** `[Kare]` (+ `[Kod]`: hesaplama tek kaynaktan doğrulanmalı)
- **Kanıt:** INCOME: Gaming revenue +$480, Drink revenue +$35, Total Income +$515. EXPENSES: "No expenses tonight", Total Expenses $0. NET PROFIT: **+$120**. $515 − $0 = $515 iken net +$120; aradaki $395 açıklanmıyor. Key Metrics: Reputation 0.0, Heat 0%, Customer Trust 0% (değişim yok mu, veri mi eksik belirsiz). 7-NIGHT PERFORMANCE: 2–7. geceler $0, yalnız 8. gece +$120; 1. gece eksik. EXPENSES paneli tek satır + büyük boş alan; HUD Cash $5,820 ile Total Cash $5,820 tutuyor.
- **Kullanıcı etkisi:** Rapor, oyuncunun kâr/zararını anlamak ve sonraki geceyi planlamak için tek geri bildirim kanalı; gelir–gider–net birbirini tutmayınca oyuncu hangi sayıya güveneceğini bilemiyor, ekonomiye ve rapora güven zedeleniyor. MASTER P5 ("kaybettiğinde nedenini söyleyebilir") ve D-03 kârlılık hedefi denetlenemez hâle geliyor.
- **Öneri (Kod + UI, veri/mantık):** Net kârı tek kaynaktan `net = toplam gelir − toplam gider` olarak hesapla ve panelde aynı kaynaktan besle; aradaki fark gerçekten başka bir kalemse (ör. bahis döngüsü/komisyon) satır olarak göster ve etiketle; gider yoksa "No expenses tonight" doğru olsun ama net ile çelişmesin; Key Metrics'te sıfır değişimi "0.0 / no change" olarak açıkla veya gerçek deltayı göster; 7 gece grafiğini 1. geceden itibaren doldur (veri yoksa "$0" ile ayır). **Kabul:** Aynı raporda Income − Expenses = Net; grafik 1..N gecelerini içerir; her satır kendi etiketiyle açıklanır.
- **İlişki:** V30, V54, V63 (görsel/veri denetimi); HCI-09 aritmetik/güven katmanını ekler · **Doğrulama:** Yeni `rN/12_report.png` + bir gece canlı oynayıp HUD cash delta'sı ile rapor netini karşılaştırma; EditMode hesap testi.

### HCI-P-04 — Mini oyun modalı açıkken dış HUD, Objectives ve END NIGHT aktif görünüyor

- **Ekran/kare:** `r18/05d_shell.png` (benzer: `r18/05_street_minitable_hilo.png`, `r18/05b_cheat_bar.png`, `r18/05c_craps.png`) · **Heuristik:** HCI-06 (yan: HCI-08) · **Şiddet:** 2 (S2) · **Etiket:** `[Kare]` + `[Canlı]`
- **Kanıt:** Shell Game modalı ekranın ortasında açık; arka sokak sahnesi karartılmış ama üst HUD (CASH $195, REPUTATION, HEAT, TRUST, NIGHT 1, CITY RANK), sol Objectives kartı, "Pick a corner to play." kapsülü, alt ikon barı ve sağ alttaki END NIGHT butonu tam parlaklıkta ve aktif görünümde. Modalın sağ üstünde X var; ancak dışarıdaki END NIGHT'ın bu sırada pasif mi yoksa geceyi kapatıyor mu olduğu kareden anlaşılmıyor.
- **Kullanıcı etkisi:** Oyuncu hangi katmanın etkileşimli olduğunu ayırt edemiyor; yanlışlıkla END NIGHT veya Objectives'e tıklayıp eli/geceyi kesme riski var; dikkat iki ayrı görsel ağırlık arasında bölünüyor.
- **Öneri (UI + Kod):** Modal açıkken tüm dış HUD + Objectives + alt bar + END NIGHT'ı tek scrim altında soluklaştır ve raycast'i kapat; END NIGHT'ı görsel olarak disabled yap; modal içinde kompakt cash/bet bilgisini koru. **Kabul:** Modal açıkken dış UI tıklanamaz ve görsel olarak pasif; modal kapanınca eski hâline döner.
- **İlişki:** V25 (görsel) — HCI-06 odak/kip ve yanlış tıklama riskini ekler · **Doğrulama:** Yeni `rN/05d_shell.png` + `[Canlı]` modal açıkken END NIGHT/Objectives tıklama denemesi (gece kapanmamalı).

### HCI-P-05 — Düşük kasa telefonu: isim–portre çelişkisi, okunmayan metin, tek çıkış ve belirsiz $100 teklifi

- **Ekran/kare:** `r18/21_phone.png` (aynı kare `r18/08_citymap.png` içinde de yakalanmış; tetik: sokakta Cash < $100 iken Kara Necmi araması, `NarrativeTriggers.cs:474,724-731`) · **Heuristik:** HCI-05 (yan: HCI-03, HCI-06, HCI-10, HCI-11, HCI-12) · **Şiddet:** 2 (S2) · **Etiket:** `[Kare]` + `[Canlı]`
- **Kanıt:** Panel başlığı "Kara Necmi" ve replik onun ("Your pockets sound emptier than a Sunday dock, kid…"), ancak gösterilen portre üniformalı, rozetli, kasketli bir polis memuru (Kara Necmi'nin sokaktaki sakallı/ketli görünümüyle uyuşmuyor). Konuşma metni telefon cihazı görselinin ekran/kadran bölgesinin üzerine biniyor; alt satır ("A hundred will carry you to tomorrow…") telefon tuşlarının üstünde düşük kontrastla duruyor; telefon ekranı boş. Panelde tek aksiyon "HANG UP"; $100 IOU teklifi için kabul/ret veya "gece sonunda hesabına eklenecek" açıklaması yok. Karede HUD CASH $3,000 / NIGHT 7 görünürken çağrı "pockets emptier" diyor (tetik/kuyruk veya yakalama durumu çelişkili; canlıda doğrulanmalı).
- **Kullanıcı etkisi:** Oyuncu tanıdığı rehberi bir polis memuru olarak görünce karakter/ton güveni sarsılıyor; metin okunmuyor; $100 teklifinin kabul mü edildiği yoksa otomatik mi verildiği anlaşılmıyor. Telefon kapanana kadar sokak etkileşimi kilitli; tek çıkış HANG UP olduğu için akış zorunlu bir duraklamaya giriyor.
- **Öneri (Sanat + UI + Kod):** `necmi_street` için doğru Kara Necmi portresini bağla (`chr_kara_necmi_portrait_serious`); konuşma metnini telefon görselinin üstünden çıkar, koyu zeminli okunur bir konuşma alanına al; alt satırı ≥ 4.5:1 kontrasta getir; teklifi net bir seçime bağla ("Take the $100" / "Decline") veya otomatik IOU ise "Added as IOU at night end" açıklaması ve gece sonu onayı göster; kapatma için X/ESC'yi de destekle; çağrının gerçekten yalnız Cash < $100 iken açıldığını doğrula (r18 `21_phone` ile HUD $3,000 çelişkisi). **Kabul:** Başlık–portre–replik aynı karakter; metin görselle çakışmıyor; teklifin sonucu tek bakışta anlaşılıyor; çağrı yalnız doğru koşulda tetikleniyor.
- **İlişki:** Yeni HCI bulgusu (V69 dışı; V13/V37 karakter/sanat diliyle ilişkili) · **Doğrulama:** Yeni `rN/21_phone.png` + `[Canlı]` sokakta Cash $50 ile tetikleme, HANG UP/X/ESC ve $100 IOU'nun gece raporundaki satırı.

### Pilot özeti

| Ölçüt | Değer |
|---|---:|
| Pilot bulgu | 5 |
| S1 / S2 / S3 | 2 / 3 / 0 |
| Kapsanan heuristik | HCI-01, 03, 04, 05, 06, 08, 09, 10, 11, 12 (10/12; HCI-02 ve HCI-07 yalnız yan/ilişki düzeyinde) |
| `[Canlı]` etiketli | 3 (HCI-P-01 hover, HCI-P-04 modal tıklama, HCI-P-05 tetik/akış) |
| Yeni HCI katkısı | HCI-P-01 (uzamsal mantık), HCI-P-03 (rapor aritmetiği), HCI-P-05 (telefon isim/portre/teklif) |

---

## 8. QA Akışına Entegrasyon

### 8.1 Tur içi sıra ve sorumlular

| Adım | Ne zaman | Sorumlu (taze ajan) | Çıktı |
|---|---|---|---|
| 1. Senkron + rebuild + testler | QA başı | QA-1 | test/rebuild logu |
| 2. Duman testi + kare çekimi | 1 sonrası | QA-2 | `references/out/onizleme/rN/*.png` + `SMOKE_BUGS_wave1_rN.md` |
| 3a. Lint + görsel kapı | 2 sonrası | QA-3 | `SCREENSHOT_LINT_rN.md`, `VISUAL_GATE_rN.md`, V-ID listesi |
| 3b. **HCI bireysel değerlendirme** | 2 sonrası, 3a ile paralel | **HCI-A, HCI-B, HCI-C** (ekran grupları A/B/C; 2–3 taze ajan) | `docs/qa/HCI_REVIEW_rN_partA/B/C.md` (geçici taslak; `docs/qa/` altına commit edilmez veya sentezde tek dosyada birleşir) |
| 3c. **HCI konsensüs/dedupe** | 3a + 3b sonrası | **HCI-S** (taze sentez ajanı; V-ID ve taslakları dosyadan okur) | `docs/qa/HCI_REVIEW_rN.md` |
| 4. Build + zip | 3 sonrası | QA-4 | build + zip |
| 5. Rapor + PR | 4 sonrası | QA-5 | tur raporu + PR |

**Not:** 2–3 değerlendirici azsa A+B tek ajanda birleştirilebilir (C ayrı); ancak konsensüs/dedupe farklı bir oturumda yapılır. Değerlendiricilere **sohbet özeti verilmez**; yalnız bu standart, kare klasörü, lint/görsel kapı çıktısı ve `VISUAL_AUDIT` V-ID listesi referans verilir (AGENTS.md bilgi aktarımı kuralı).

### 8.2 Çıktı dosyaları ve isimlendirme

- Ana çıktı: `docs/qa/HCI_REVIEW_r<N>.md` (bu standart §6 şablonu).
- Kare/kanıt kırpmaları: `references/out/onizleme/r<N>/_hci/` (git dışı; raporda dosya adı + kısa açıklama yeterli) veya `C:\Users\tuna9\AppData\Local\Temp\opencode\hci_rN\`.
- Düzeltme doğrulaması aynı dosyanın "Doğrulama" bölümüne eklenir; yeni tur gerekiyorsa `HCI_REVIEW_r<N+1>.md` açılır ve önceki turun kapanmamış maddeleri taşınır (yalnız doğrulanmamış olanlar).

### 8.3 İş paketi önceliklendirmesi

1. **P0 (S1, şiddet 3–4):** Kritik akışı bloke eden, yanlış ekonomi/veri gösteren, oyuncuyu yanlış yönlendiren maddeler. Aynı turda düzeltme veya yazılı kabul gerekçesi. WP-HCI-0x.
2. **P1 (S2 demetleri + ana akış dışı S1):** Tekrarlayan kullanılabilirlik sorunları (ör. modal odak, tutorial tekrarı, rapor tutarlılığı). WP-HCI-1x.
3. **P2 (tekil S2 + S3 demeti):** Etiket/tutarlılık/erişilebilirlik iyileştirmeleri. WP-HCI-2x.
4. **P3 (tekil S3):** Rötuş; ilgili V-ID/WP ile birleştirilebilir.
5. **Çakışma kuralı:** Aynı dosya/sahneye dokunan V-ID iş paketiyle (ör. WP-1, WP-7, WP-14) çakışan HCI WP'si ayrı açılmaz; mevcut WP'ye "HCI kabul kriteri" olarak eklenir (ör. WP-1'e HCI-P-01 mekânsal dağılım kriteri). Yeni WP yalnız V-ID kapsamı dışındaki HCI bulguları için açılır (ör. rapor aritmetiği WP-3'e, telefon WP'si yeni).

### 8.4 Kalite kontrolü (değerlendirici öz-denetimi)

Rapor teslim edilmeden önce değerlendirici kendi çıktısı için şunları işaretler:

- [ ] Her bulguda ekran/kare + görünen kanıt + kullanıcı etkisi + öneri türü var.
- [ ] Hiçbir bulgu kanıtsız değil; çıkarımlar `[Kod]`/`[Canlı]` etiketli.
- [ ] V-ID tekrarı yok; çakışanlar linkli.
- [ ] Şiddetler S1/S2/S3 eşlemesine uygun; iki değerlendirici farkı gerekçelendirilmiş.
- [ ] Matris, özet tablo ve WP tablosu birbiriyle tutarlı (bulgu sayıları eşleşiyor).
- [ ] Kapsam dışı/eksik kareler açıkça yazılmış.
- [ ] Rapor Türkçe, oyun içi alıntılar İngilizce orijinaliyle; AI/model atfı yok.

---

## 9. Ek — Hızlı Kontrol Kartı (tek sayfa)

| Kontrol | Eşik / soru | Heuristik |
|---|---|---|
| Uzamsal mantık | Oyun noktaları/odalar/masalar gerçek bir mekân gibi mi? | HCI-01 |
| Tıklanabilirlik | Hover/focus/seçili durum var mı, etiket doğru prop'a bağlı mı? | HCI-02 |
| Durum & sonuç | Cash/gece/el/hedef her yerde aynı mı; sonuç anında görünür mü? | HCI-03 |
| Tutorial | İlk 10 dk'da tekrar/çelişki yok mu; buton adları aynı mı? | HCI-04 |
| Tutarlılık | Aynı kavram aynı ad/format/ikon/renk mi? | HCI-05 |
| Kontrol/çıkış | Her modal/karttan güvenli çıkış, pause/skip, arka plan kilidi var mı? | HCI-06 |
| Hata önleme | Geçersiz/eksik/tehlikeli aksiyon önceden engelleniyor mu; kurtarma var mı? | HCI-07 |
| Bilişsel yük | Tek bakışta birincil CTA ve karar net mi? | HCI-08 |
| Ekonomi güveni | Gelir − gider = net mi; kural/olasılık/ödeme açık mı; kurgu net mi? | HCI-09 |
| Döngü/seçim | Hedef → risk → seçim → sonuç → ilerleme görünür mü? | HCI-10 |
| Erişilebilirlik | Kontrast ≥ 4.5:1; renk-dışı ipucu; klavye odağı; hedef ≥ 44 px; timing ayarı? | HCI-11 |
| Ton/anlatı | 1980ler Harbor City, karakter/portre/mizah tutarlı mı? | HCI-12 |

# House Edge — Game Feel / Player Experience (PX) Analyst Standardı

> **Sürüm:** v1 (18 Aralık 2026) · **Durum:** Yürürlükte · **Kapsam:** Yalnız doküman; kod/asset değiştirmez, Unity çalıştırmaz, build tetiklemez.
> **İlgili belgeler:** `docs/MASTER.md` (P1–P6, hedeflenen oyuncu deneyimi, tempo planı), `docs/DECISIONS.md` (D-08, D-19, D-26…D-28), `docs/BALANCE.md` (§3, §10, §13), `docs/BACKLOG.md` (müzik/ses hissiyatı), `docs/qa/HCI_GAME_UX_STANDARD.md` (HCI-01…12), `docs/qa/QA_EXIT_CRITERIA.md` (özellikle §2 madde 12 — insan doğrulama kapısı), `docs/qa/PLAYTEST_CHECKLIST_r18.md`, `docs/qa/VISUAL_AUDIT_2026-12-17.md` (V01–V69), `docs/qa/VISUAL_GATE.md`, `docs/art/P11_P12_REVISION_LIST.md`.

---

## 1. Rol Tanımı: Game Feel / Player Experience (PX) Analyst

### 1.1 Amaç

Bu rol şu soruyu sorar: **"Oyuncu bunu yaparken nasıl hissediyor ve neden bir gece daha oynamak ister?"**

HCI "anlaşılabiliyor ve kullanılabiliyor mu?", görsel kapı "doğru ve tutarlı görünüyor mu?", Reviewer "değişiklik doğru ve kanıtlı mı?" sorularına bakar. PX Analyst bu kapıların **üstüne** deneyim katmanını ekler: akış, gerilim, tatmin, ödül ritmi, tempo, sürpriz/keşif, atmosfer, karakter çekiciliği, hata/kayıp sonrası toparlanma ve oturum bırakma dürtüsü.

| Rol | Ana sorusu | Tipik çıktı | Karar yetkisi |
|---|---|---|---|
| **Game Feel / PX Analyst** | "Nasıl hissediyor? Akış, gerilim, tatmin, tempo, 'bir gece daha' var mı?" | `docs/qa/GAME_FEEL_REVIEW_rN.md` (boyut skorları, `[Playtest]`/`[Canlı]` riskleri, `PXR18-xx` bulguları) | **Bilgilendirici**; exit kapısını tek başına açmaz/kapatmaz, insan playtest kapısını ikame etmez |
| HCI değerlendiricisi | "Anlaşılabiliyor, kullanılabilir, tutarlı mı?" | `docs/qa/HCI_REVIEW_rN.md` (HCI-01…12, S1–S3, ERP/HRS) | Exit kriteri 8'in kapısı |
| Görsel kapı / lint | "Doğru, temiz, tutarlı ve dönemine uygun görünüyor mu?" | `VISUAL_GATE_rN.md`, `VISUAL_PUNCHLIST_rN.md`, lint raporu | Exit kriteri 6–7'nin kapısı |
| QA / Exit Test | "Ölçülebilir exit maddeleri kanıtla Pass mi?" | `SMOKE_BUGS_wave1_rN.md`, `QA_EXIT_CHECK_rN.md` | Exit tablosu |
| Reviewer | "Diff kapsamlı, doğru, testli ve atıfsız mı?" | `QA_REVIEW_rN.k.md` | ONAY / DEĞİŞİKLİK İSTE |

### 1.2 PX Analyst ne yapar, ne yapmaz?

**Yapar:**
- Güncel kare setini (`references/out/onizleme/rN/`), smoke/logları, HCI/görsel bulguları, kod/animasyon/ses/ekonomi verisini ve varsa insan playtest notlarını (`docs/qa/PLAYTEST_NOTES_rN.md`) **birlikte** okur.
- 14 PX boyutunu (PX-01…PX-14) 0–3 puanlar, ağırlıklı PX skorunu (0–100) hesaplar, güçlü yönleri ve en büyük hissiyat/pacing/juice boşluklarını çıkarır.
- Bulguları `PXR18-01`… formatında; kanıt + oyuncu etkisi + sınıf (quick win / sistemik / insan playtesti) + zorluk + somut öneri + doğrulama yöntemiyle yazar.
- Büyük sanat/içerik paketlerinin (P10/P11/P12 gibi) **hissiyata ne kattığını, ne katmadığını** değerlendirir.
- Bir önceki PX raporuna göre **delta** verir (skor, kapanan/açılan bulgular, yeni riskler).
- `[Canlı/Playtest gerekli]` etiketiyle hangi iddiaların gerçek oyuncu/oynatma olmadan kurulamayacağını açıkça ayırır.

**Yapmaz:**
- Kod, asset, prefab, sahne, sahne kurucusu, test veya içerik değiştirmez; Unity/Blender çalıştırmaz; gerçek fare/klavye/pencere odağı veya `.exe` kullanmaz.
- HCI veya görsel kapı bulgularını **tekrar açmaz**; aynı kök nedeni V-ID / HCI-ID / `PXR` olarak linkler ve yalnız **deneyim etkisini** ekler (ör. "V57 çarkın yanlış dizilimi; PX etkisi: spin beklentisi ve kazanç anı güveni zedeleniyor").
- Fix/QA/Reviewer işi yapmaz; kendi önerdiği düzeltmeyi "doğrulandı" saymaz.
- İnsan oynanışı olmadan "oyun eğlenceli / keyifsiz" gibi kesin bir **fun** iddiası kurmaz; yalnız tasarım hedefleri + mekanizma + kare kanıtıyla "his için güçlü/zayıf işaret" verir.
- Exit kriteri 12'deki insan doğrulama kapısının yerine geçmez; (`QA_EXIT_CRITERIA.md` §2 madde 12).

### 1.3 Taze ajan olarak çağrı (AGENTS kuralı)

- **Her iş için taze alt ajan** açılır; PX Analyst uzun ömürlü tek ajan olarak onlarca tur taşınmaz (AGENTS "Alt ajan kullanımı").
- Her QA turu / büyük içerik-art teslimi / fix paketi sonrası **yeni bir PX Analyst ajanı** bu standart + güncel kare klasörü + loglar + önceki `GAME_FEEL_REVIEW_r(N-1).md` ile çağrılır. Ajana sohbet özeti verilmez; bağlam dosyalardan okunur (AGENTS "Bilgi aktarımı").
- Aynı ajan yalnız aynı dosyada çok kısa bir ek düzeltme için (ör. yazım/eksik başlık) devam ettirilebilir; yeni analiz turu taze oturumdur.
- Çıktı: `docs/qa/GAME_FEEL_REVIEW_rN.md` (r18 için `GAME_FEEL_REVIEW_r18.md`). Düzeltmeler aynı dosyada "Doğrulama" bölümüne eklenir; yeni ana turda `r(N+1)` açılır.
- PX Analyst yalnız **yeni doküman dosyalarını** commit edebilir; commit/PR metninde AI/model atfı yoktur.

### 1.4 Girdiler

| Girdi | Yol / örnek | Nasıl kullanılır |
|---|---|---|
| Güncel kare seti | `references/out/onizleme/rN/*.png` (1920×1080), `docs/media/screenshots/` | Birincil görsel kanıt; hangi karelerin eksik/örtük/yanlış olduğu yazılır |
| Smoke & loglar | `qaN/logs/smoke_rN.log`, `qaN/smoke_retest_notes.md`, lint özeti | Akış sırası, FAIL'ler, süreler, kare meta bilgisi |
| HCI / görsel / QA notları | `docs/qa/HCI_REVIEW_rN.md`, `qaN/hci/*.md`, `VISUAL_AUDIT`, `VISUAL_GATE_rN.md`, `SCREENSHOT_LINT_rN.md` | Çakışmayı önler; HCI/görsel bulgular linklenir, tekrar edilmez |
| Kod / animasyon / ses / ekonomi | `Assets/_Project/Scripts/**`, `Assets/_Project/Audio/**`, `Assets/_Project/ScriptableObjects/**`, `docs/BALANCE.md`, `tools/balance/*` | Süre, gecikme, parçacık, ses klibi ve eğri kanıtı; hissedilen etki `[Canlı/Playtest]` ile ayrılır |
| Tasarım hedefleri | `docs/MASTER.md` (P1–P6, duygu eğrisi, tempo planı), `docs/DECISIONS.md`, `docs/BACKLOG.md` | "İyi" beklentinin referansı; kanıt değil |
| İnsan playtest notları | `docs/qa/PLAYTEST_NOTES_rN.md` (+ `PLAYTEST_CHECKLIST_rN.md` çıktıları) | En yüksek kanıt; yoksa rapor "kanıt boşluğu" der |

### 1.5 Kanıt hiyerarşisi ve etiketler

| Seviye | Kanıt türü | Ne kanıtlar? | Etiket |
|---:|---|---|---|
| **A** | İnsan playtest notu / gözlem tablosu (gerçek oyuncu) | "Keyifli mi, sıkıyor mu, 'bir gece daha' var mı?" | `[Playtest]` |
| **B** | Canlı/oynatma ölçümü (Unity içi zaman damgası, oturum kaydı, smoke) | Zamanlama, bekleme, akıcılık, ses–görsel senkron, tepki | `[Canlı]` |
| **C** | Güncel geçerli kare (rN) + ölçüm/kırpma | Görünen arayüz, anlık durum, bilgi hiyerarşisi, sahne kompozisyonu | `[Kare]` |
| **D** | Kod / veri / asset analizi (sabitler, eğriler, ses klipleri, simülasyon çıktıları) | Mekanizmanın varlığı ve tasarlanan süre/eğri | `[Kod]` / `[Simülasyon]` |
| **E** | Tasarım hedefi (MASTER, DECISIONS, BALANCE) | Beklenti ölçütü (kanıt değil) | referans |

**Kurallar:**
- **Kanıt yoksa uydurma yok:** Kodda/sahnede karşılığı yoksa "kanıt yok" yazılır.
- **Etiket `[Canlı/Playtest gerekli]`:** Animasyon akıcılığı, tepki süresi, ses dengesi, bekleme hissi, gerilim, tekrar çekiciliği, "eğlenceli mi" yargısı kareyle kanıtlanamaz. Bu iddialar kod/kareyle ancak "güçlü/zayıf işaret" olarak yazılır ve doğrulama senaryosu eklenir.
- **Yanlış pozitif filtresi:** (1) eski/yanlış/örtük kare kanıt değildir (kapsama boşluğu not edilir); (2) aynı kök HCI/V-ID'deyse PX kartı açılmaz, linklenir; (3) tasarım kararıysa D-xx'e atıfla "gözden geçirilmeli" denir; (4) insan davranışı iddiası (`oyuncuların %70'i…`) yalnız `[Playtest]` ile yazılır, aksi halde hedef olarak anılır.
- **Orantı:** `[Canlı/Playtest gerekli]` oranı rapor başlığında sayıyla verilir (kaç boyut, kaç bulgu).

---

## 2. Referans Oyunlardan Uyarlanmış Beklentiler

Bu tablo "başka oyunlardaki hissiyat beklentileri bizim oyuna nasıl uyarlandı?" sorusunun ölçüt setidir. Klişe değil, somut mekaniğe bağlanır; her eşleme House Edge'de var olan veya hedeflenen bir mekanizmadır.

| Referans (grup) | Neden referans | Öne çıkan hissiyat | House Edge'de karşılığı / uyarlaması | Başarılı sayılma işareti |
|---|---|---|---|---|
| **Game Dev Tycoon** | Küçük stüdyodan büyümeye tycoon; her iş/sonuç ekranı ilerlemeyi sayıyla ve ödülle hissettirir | "Bir iş daha" döngüsü; okunur skor/puan geri bildirimi; yükseliş gururu | Sokak eli → gece raporu → $500 / ilk mekân → T2 / T3; 7-gece performans grafiği, milestone'lar, "Next goal", CITY RANK | Oyuncu her gece sonunda bir sonraki somut hedefini kendiliğinden söylüyor; rapor kapandığında büyüme veya yeni hedef görünür; milestone tamamlanması fark edilir biçimde kutlanıyor |
| **Two Point Hospital / Two Point Campus** | Oda/departman kurma, personel ve dekor yatırımının sahada görünür sonucu; nazik mizah | İnşa/yükseltme tatmini; işleyen mekânı izleme keyfi; hafif mizah | PLAN v3 kataloğu, tema kartları, dekor cazibe puanı (Attr/Com), personel, gece açık fazı (60 sn), P12 ışık/coin/fiş VFX'leri, misafir tepkileri | Yerleştirilen her parça sahnede ve gecede görünür/fark edilir; geceyi izlemek boş bekleme değil; oda/personel kararı bir cümleyle anlatılabiliyor |
| **Tavern Master** | Küçük mekânı mobilya/oda ile doldurup müşteri akışını izleme; mütevazı başlangıçtan "benim yerim" gururu | Yerleştirme ve kalabalık tatmini; ekonomik okunurluk; mekân sahiplenme | Back Room (T1) → Club (T2) → Casino (T3); temizlik/tadilat, masalar, bar, podyum; Coffeehouse / Neon Club / Palace Luxury temaları | Oyuncu 10. gecedeki mekânının kendi kararının ürünü olduğunu söylüyor (P4); ilk gecede bile mekân "benim" hissi veriyor; gece sonunda "bir oda daha" dürtüsü var |
| **Balatro** | Skor sayaçları, çarpan/chip animasyonu, kombo okunabilirliği, near-miss ve anî geri bildirim | Kısa el içinde yükselen gerilim + patlayan skor + "bir el daha" | Hi-Lo zincir çarpanı (x1.00 → x…), olasılık/ödeme etiketleri, kazanç sayacı, altın parçacık/flaş, gece raporu net sayacı (0.5 sn) | Her elde aksiyon→sonuç arası kısa bir beklenti ritmi var; kazanç büyüklüğü görsel/işitsel farklılaşıyor; el sonrası oyuncu "bir daha" diyor |
| **Luck be a Landlord** | Slot/makara beklentisi, ödül ritmi, paytable okunabilirliği, seçim ekonomisi | Makara/kombinasyon beklentisi; sık ve okunur küçük ödüller; nadir büyük ödül | Venue slot/çark/rulet/blackjack modalları (P10/P11A kabin, makara, paytable, VFX); sokak Shell/High-card; RTP kaydırıcı, paytable | Slot spin'inde kısa bekleme + sembol vurgusu var; `BET / PAYOUT / NET` her turda tek bakışta okunur; küçük/orta/jackpot kazanç kademeleri farklı hissedilir |
| **Papers, Please** (yalnız tekrar eden iş + karar ağırlığı + dönem evrak hissi) | Tekrar eden işin ritmi, evrak/masa estetiği, artan baskı, ahlaki kararın ağırlığı | Monotonluğun içinde önemli seçim anları; kâğıt/resmî evrak hissi; "sıradaki kişi" akışı | Karar kartları (STAFF/olaylar), gece raporu (defter/makbuz/damga), gazete, karar sonucunun raporda görünmesi | Karar anında 5 sn duraksama/tartışma (P1); seçimin sonucu ertesi gece raporda/olayda hatırlanıyor; tekrar eden sokak elleri sıkıcı gelmiyor |
| **VA-11 Hall-A** | Karakter çekiciliği, diyalog tonu, retro bar atmosferi, işi yaparken hikâye dinleme | "Benim mekânımda insanlar var" hissi; mizahi/duygusal ton; mood | Kara Necmi ve telefon diyalogları, personel adayları, misafir chibi'leri, ara sahneler, gazete, 1987 Harbor City estetiği, SFX ve planlanan müzik | Oyuncu bir karakteri/şakayı tek cümleyle anlatabiliyor; Necmi yardımcı değil kişilik gibi; gece sahnesi sessiz bir tablo değil |
| **Stardew Valley / Diner Dash** (yalnız gün döngüsü ritmi ve akış baskısı) | Günlük görev → sonuç → yeni gün döngüsünün tatlı kapanışı; sıralama/akış baskısı | "Bir gün daha" kapanışı; sabit ritim; küçük ama net ilerleme | 60–90 sn mekân gecesi (4×15 sn dilim, 1x/2x/3x, Space pause), 12 ellik sokak gecesi, `NEXT NIGHT` CTA, otomatik kayıt | Gece sonu ritüeli 1–2 tıkla kapanıyor; oyuncu bir sonraki geceyi sormadan başlıyor; tempo kontrolü (hız/pause) akışı bozmuyor |

> **Sınır:** Bu referanslar House Edge'in türünü veya sanatını kopyalamak için değil, **hissiyat beklentisini ölçülebilir mekaniğe bağlamak** içindir. Bir referansın başarısı House Edge için başarı sayılmaz; yalnız ilgili PX boyutunda beklenti çıtasını tanımlar.

---

## 3. PX Boyutları (PX-01 … PX-14)

Her boyut 0–3 puanlanır. "İyi" / "zayıf" işaretleri saha kanıtıdır; anchor'lar puanlamayı standardize eder. Ağırlıklar §4.1'dedir.

### PX-01 — Core loop netliği & "ne yapacağım" hissi
- **Tanım:** Oyuncu her fazda (sokak → PLAN → gece → rapor → sonraki gece) birincil hedefini ve sıradaki aksiyonunu tek bakışta çıkarabiliyor mu? Döngü ritmi zihinde oturuyor mu?
- **İyi işareti:** Objectives/`Next goal`/PLAN "READY TO OPEN?"/rapor `NEXT NIGHT` aynı hedefe işaret ediyor; tek birincil CTA var; ilk 10 dakikada nereye tıklanacağı belli; tutorial bir kez söyler.
- **Zayıf işareti:** İlk ekranda 3–4 tekrar eden talimat; tıklanabilir/olmayan noktalar aynı görünüyor; bloke eden regresyon veya çıkışsız modal; "şimdi ne yapacağım?" duraksamaları.
- **Kanıt kaynakları:** Sokak/PLAN/gece/rapor kareleri, tutorial metinleri, HCI-A/B/C akış bulguları, smoke adım sırası; ilk oturum `[Playtest]`.
- **Anchor:** 0: oyuncu nerede olduğunu/ne yapacağını çıkaramıyor veya akış bloke; 1: temel yön var ama tekrar/gürültü/regresyon ilk adımı zorlaştırıyor; 2: döngü net, odak çoğu ekranda belli, ilk onboaring'de pürüz var; 3: her fazda sıradaki adım zahmetsiz, onboaring akıcı, oyuncu kendi hedefini söylüyor.
- **Bağlı referans:** Game Dev Tycoon (sıradaki hedef), Stardew/Diner Dash (gün döngüsü ritmi). — **Bağlı HCI:** HCI-02, HCI-03, HCI-04.

### PX-02 — Time-to-Fun / ilk anlamlı kazanç
- **Tanım:** İlk oturumda ilk keyifli an (ilk el + ilk kazanç) ne kadar hızlı geliyor; ilk büyük ödül/eşik ($500, ilk mekân, ilk yükseltme) ne kadar sürüyor?
- **İyi işareti:** İlk el 1–2 dakikada oynanıyor, ilk kazanç anında görünür/işitilir; ilk büyük eşik 4–7 gecede (P3) geliyor ve oyuncu "patronluk" hazzına geçiyor.
- **Zayıf işareti:** İlk kazanç küçük ve sessiz; ilk mekân 8–10+ gece sürüyor; dürüst oyuncu aynı 4 noktada tekrar ederken "hâlâ sokak mı?" diyor.
- **Kanıt kaynakları:** `BALANCE.md` §3/§13 ve `tools/balance/*` simülasyonları, D-28, rN smoke organik ilerleme adımı, sokak/rapor kareleri; gerçek süre `[Playtest]`.
- **Anchor:** 0: ilk keyifli an yok/çok geç veya bloke; 1: ilk el hızlı ama ilk büyük ödül hedefin çok gerisinde, tekrar hissi baskın; 2: ilk kazanç hızlı, ilk büyük eşik kabul edilebilir ama gecikmeli; 3: ilk kazanç ve ilk büyük ödül hem hızlı hem tatmin edici, "ilk 10 dakika" hedefiyle uyumlu.
- **Bağlı referans:** Game Dev Tycoon, Tavern Master. — **Bağlı HCI:** HCI-04, HCI-10; V65.

### PX-03 — Feedback & Juice (bahis, kazanç/kayıp, sayaç, çip/coin, animasyon, ses)
- **Tanım:** Aksiyonun sonucu ne kadar net, zamanında, çok duyulu ve orantılı geri bildirim veriyor? Kazanç/kayıp, bahis, çip, sayaç, kart/zar/makara, konfeti/parlama ve ses birlikte çalışıyor mu?
- **İyi işareti:** Aksiyon→sonuç arasında kısa bir beklenti + patlama ritmi; kazançta uçan `+$X`, coin/konfeti, ses; kayıpta net kırmızı/flaş; sayılar sayaçla oturuyor; büyük/küçük kazanç kademeli.
- **Zayıf işareti:** Sonuç anında açıklanıyor, beklenti yok; her kazanç aynı 0.4–0.6 sn efekt; ses yok veya jenerik; animasyon sadece tek kare/değişim; kayıp tepkisiz.
- **Kanıt kaynakları:** Kod sabitleri (`MiniGameJuice`, `CoinBurst`, `UiPopTween`, `VenueNightFxPlanner`, `CrowdLife`, VFX süreleri), ses assetleri/SceneBuilder klipleri, `FloatingCashText`/sonuç şeridi; kareler yalnız durumu gösterir; hissedilen akıcılık `[Canlı]`.
- **Anchor:** 0: geri bildirim yok veya yanıltıcı/rahatsız edici; 1: temel metin/renk var, ses/animasyon zayıf veya yanlış anlık; 2: kazanç/kayıp/rapor VFX ve SFX'i çalışıyor, ancak beklenti veya kademelendirme eksik; 3: her aksiyon katmanlı, orantılı, akıcı ve sesli geri bildirim veriyor; oyuncu sonucu bedeninde hissediyor.
- **Bağlı referans:** Balatro, Luck be a Landlord. — **Bağlı HCI:** HCI-03; V55, V56, V57, V58, V59, V60, V62.

### PX-04 — Gerilim, heyecan ve adalet (risk, hile riski, kayıp sonrası motivasyon)
- **Tanım:** Bahis/çarpan/cash-out kararı, hile riski ve kayıp ihtimali gerilim yaratıyor mu; sonuç adil hissediliyor mu; kayıptan sonra "bir daha" dürtüsü kalıyor mu?
- **İyi işareti:** Karar anında olasılık/ödeme ve risk görünür; hile zamanlama penceresi adil (başarılı/başarısız geri bildirimi net); yakalanma bedeli öngörülebilir; kayıp sonrası telafi yolları (Necmi IOU, borç, yeni el) açık.
- **Zayıf işareti:** Ödeme kuralı karar anında kayboluyor; `%0` görünen butonlar; yakalanma/kayıp neden belirsiz; hile sadece klavye ve cezası sürpriz; kayıp "vergi" gibi.
- **Kanıt kaynakları:** `BALANCE.md` §3/§10, `StreetCheatTiming`, `StreetNightCalculator`, Hi-Lo/Barbut/Shell/rulet ekran kareleri, hata/telefon/borç akışları, D-08/D-26/D-28; heyecan hissi `[Playtest]`.
- **Anchor:** 0: risk/ödül okunmuyor veya ceza haksız/rahatsız edici; 1: gerilim mekanikte var ama arayüz/adalet hissi zayıf; 2: risk ve ödül çoğunlukla okunur, hile/kayıp adil hissettiriyor, birkaç karar anında bilgi eksik; 3: gerilim ile adalet dengede; oyuncu riski bilerek alıyor, kaybı nedenini söyleyebiliyor, yeniden denemek istiyor.
- **Bağlı referans:** Balatro (near-miss/risk), Luck be a Landlord. — **Bağlı HCI:** HCI-09; HCI-B-06, B-07, B-08, B-09, B-16; V62.

### PX-05 — Ödül tatmini ve ödül ritmi
- **Tanım:** Küçük kazançlar, gece kârı, milestone, unvan, mekân/oda açılışı ve gazete/ara sahne gibi büyük anlar ne sıklıkta ve ne şiddette kutlanıyor?
- **İyi işareti:** Ödüller küçük→büyük ritimde artıyor; gece raporu kârı damga/sayaçla kutluyor; milestone/rozet/ödül görünür biçimde patlıyor; büyük anlar (ilk mekân, unvan) ekranı hak ediyor.
- **Zayıf işareti:** Milestone yalnız 3 sn toast veya küçük gri satır; büyük kazançla küçük kazanç aynı efekt; rapor geçişi sadece para değişimi; ödül ritmi düzensiz/seyrek.
- **Kanıt kaynakları:** `MilestoneManager`, `HudController`, `NightReportPanel` (sayaç/parlama/coin, milestone notu), rapor/gazete/cutscene kareleri, `ToastView` süresi, `D-19`; tatmin `[Playtest]`.
- **Anchor:** 0: ödül yok veya kutlama rahatsız edici/bozuk; 1: para dışı ödüller neredeyse görünmez; kutlama tek kanala sıkışmış; 2: el ve rapor ödülleri tatmin edici, ancak milestone/büyük an kutlaması zayıf veya kademesiz; 3: her ölçekte ödül kendi ritminde ve orantılı şiddetle kutlanıyor; büyük anlar akılda kalıyor.
- **Bağlı referans:** Game Dev Tycoon, Two Point, Papers Please (karar sonucu ağırlığı). — **Bağlı HCI:** HCI-10; V30, V31, V32; HCI-C-08.

### PX-06 — İlerleme ve anlamlı seçimler (yükseltme, masa/personel/dekor, kararlar)
- **Tanım:** Kararların gerçek bedeli/faydası var mı, sonuçları sahnede/raporda görünüyor mu; oyuncu mekânını kendi kararıyla şekillendiriyor mu?
- **İyi işareti:** Karar kartı seçenekleri ikonlu etki chip'leriyle net; PLAN'da katalog + önizleme + bütçe; yerleştirme hayaleti görünür; personel/dekor kararları gecede fark edilir; seçim sonrası sonuç onayı gelir.
- **Zayıf işareti:** Etkileri açıklanmayan metrikler (Prestige/Quality, Trait?), gizli maliyetler, onaysız geri dönüşsüz aksiyon, görünmeyen yerleştirme hayaleti, seçim sonrası sadece düz metin satırı.
- **Kanıt kaynakları:** Karar kartı, PLAN v3, personel/gardırop/şehir haritası kareleri, `NightReportPanel` karar satırı, `PlanPanelController`, `StaffPanel`; "5 sn düşünme / farklı seçim" `[Playtest]`.
- **Anchor:** 0: seçimler yok/etkisiz veya yanıltıcı; 1: seçim var ama sonuçları anlaşılmıyor/geri bildirimsiz; 2: seçimler anlamlı ve görünür, birkaç kararın bedeli/etkisi belirsiz; 3: her seçim öngörülebilir, sonucu sahnede/raporda yaşıyor; oyuncu mekânının kendi kararı olduğunu söylüyor.
- **Bağlı referans:** Two Point, Tavern Master, Papers Please. — **Bağlı HCI:** HCI-10; HCI-C-02, C-03, C-04, C-09, C-10, C-11, C-12, C-16; V03, V08.

### PX-07 — Ekonomi okunabilirliği ve güven (rakamlar, maliyetler, net tahmin, şeffaflık)
- **Tanım:** Oyuncu bir sayının nereden geldiğini, maliyetleri, net tahmini ve kazancın/kaybın nedenini anlayabiliyor mu; sayılar güven veriyor mu?
- **İyi işareti:** Gelir − gider = net tutuyor; tahmin ile rapor aynı dili konuşuyor; sabit gider dökümü görünür; kazanç/kayıp satırları kendi açıklamasını taşıyor; format/ölçek tutarlı.
- **Zayıf işareti:** Gizli giderler yüzünden net tahmini doğrulanamıyor; aynı metrik iki ölçekte; negatif bakiye yeşil "ödül" çipinde; olasılık/ödeme çelişkisi; ham/ölçeksiz delta.
- **Kanıt kaynakları:** Rapor/PLAN/şehir haritası/sokak raporu kareleri, `EconomyCalculator`, `NightReportPanel`, `PlacementModeController`, `BALANCE.md`; güven yorumu `[Playtest]`.
- **Anchor:** 0: ekonomi yanıltıcı/çelişkili, oyuncu karar veremiyor; 1: aritmetik tutuyor ama döküm/etiket eksik, güven zayıf; 2: kâr/zarar ve net çoğunlukla okunur, birkaç gizli kalem/format sorunu var; 3: her rakam denetlenebilir, tahmin ve sonuç birebir uyumlu, oyuncu "para neden böyle?" sorusunu kendi cevaplıyor.
- **Bağlı referans:** Game Dev Tycoon, Tavern Master. — **Bağlı HCI:** HCI-09; HCI-C-03, C-08, C-12; HCI-B-10; HCI-A-02; V54, V55, V56, V63, V64.

### PX-08 — Pacing ve downtime (gece içi/arası, bekleme, tekrarlayan iş)
- **Tanım:** Oyun içi bekleme, geçiş, tekrar eden el/gece akışı ve oturum içi frekans doğru mu? "Her 2–3 dakikada yeni bir şey" ritmi tutuyor mu; oyuncu ne zaman sıkılıyor?
- **İyi işareti:** Gece 60 sn (1x) → 20 sn (3x) hız kontrolüyle oyuncuya ait; rapor/karar geçişleri kısa; tekrar eden eller kısa ve varyasyonlu; erken oyun hedefi (P3) zamanında geliyor; hiçbir ekran gereksiz bekleme yaratmıyor.
- **Zayıf işareti:** İlk büyük eşik hedefin çok gerisinde; aynı 12 ellik gece 6–8 kez tekrar; uzun modal/geçiş zinciri; saatlerce süren anlamsız bekleme; hızlı geçilemeyen sunum.
- **Kanıt kaynakları:** `NightFlowSettings` (4×15 sn=60 sn), hız çarpanları (1x/2x/3x), `EventsSelector.DefaultInstantRollChance`, `BALANCE.md` §3/§13, `tools/balance/street_sim.py`, smoke süresi/adımları, karelerde sayaç; sıkılma `[Playtest]`.
- **Anchor:** 0: tempo oyunu sıkıcı/engelleyici hale getiriyor; 1: erken veya orta oyunda belirgin tekrar/bekleme, hedef ritmi kaçmış; 2: tempo çoğunlukla iyi, hız kontrolleri işe yarıyor, tek bir fazda gecikme/tekrar var; 3: akış nefes alıyor; bekleme yok, her 2–3 dakikada yeni bir şey var, oyuncu kendi temposunu seçebiliyor.
- **Bağlı referans:** Stardew/Diner Dash (gün döngüsü), Game Dev Tycoon, Papers Please (tekrar ritmi). — **Bağlı HCI:** HCI-04, HCI-06; V14, V65; HCI-B-04, B-16, C-01.

### PX-09 — "Bir gece daha" çekiciliği ve oturum uzunluğu
- **Tanım:** Gece raporu kapandıktan sonra oyuncu neden sonraki geceyi açmak istiyor? Oturum 2–3 dk'lık geceler ve ~90 dk'lık kariyer hedefiyle uyumlu mu?
- **İyi işareti:** `NEXT NIGHT` güçlü CTA; raporun sonunda merak uyandıran yeni hedef/olay/rozet; 60 sn'lik gece kısa olduğu için "bir gece daha" maliyeti düşük; gece sonu yeni bir şey açar.
- **Zayıf işareti:** Rapor "alacaklar listesi" gibi kapanıyor; Next goal soluk/küçük; büyük anlar (milestone, gazete, unvan) kutlanmadığı için "bir daha" dürtüsü zayıf; tekrar eden sokak geceleri uzuyor.
- **Kanıt kaynakları:** Rapor/CTA/Objectives kareleri, rapor milestone satırı, 60 sn/20 sn gece süreleri, kariyer eğrisi (BALANCE §13), `NEXT NIGHT` tıklama davranışı; oturum uzunluğu `[Playtest]`.
- **Anchor:** 0: oyuncu bırakmak için bahane arıyor; 1: döngü çalışıyor ama bir sonraki gece için güçlü bir merak/ödül yok; 2: gece kısa ve rapor CTA'sı net, birkaç kez üst üste oynatıyor; yeni hedef/kutlama zayıf; 3: her rapor bir sonraki geceye merak/ödül bırakıyor; oyuncu "bir gece daha" diyip kalkamıyor.
- **Bağlı referans:** Stardew (gün döngüsü), Game Dev Tycoon, VA-11 Hall-A (mood). — **Bağlı HCI:** HCI-10; V31, V32, V65; HCI-C-08.

### PX-10 — Sahne canlılığı ve 1980'ler Harbor City atmosferi
- **Tanım:** Ana menü, sokak, mini oyun sahneleri ve gece mekânı 1987 Harbor City'nin yağmurlu, neonlu, canlı dünyasını hissettiriyor mu; mekân "işliyor" gibi mi?
- **İyi işareti:** Yağmur/ıslak sokak/sıcak pencere ışıkları; tabela ve oyun noktaları dönem dilinde; gece mekânında dekor, ışık nabzı, coin/fiş, misafir kıpırtısı; bar/podyum dolu; SFX/ambiyans/müzik sahneyi taşıyor.
- **Zayıf işareti:** Statik diorama; duvarlar podyumu/masaları örtüyor; misafirler masa dışında sıra sıra; ışık/parçacık yok; gece sessiz; dönem dışı/boş şablon.
- **Kanıt kaynakları:** `01_mainmenu`, `04_street_scene`, `06/25/26*_night`, mini oyun kabuk/arka plan kareleri, `VenueNightFxPlanner`, `CrowdLife`, `TierLightRig`, `AudioManager`/ambiyans, `BACKLOG.md`; canlı akış `[Canlı]`.
- **Anchor:** 0: atmosfer yok/bozuk, sahne rahatsız edici; 1: sanat var ama sahne ölü/örtülü, ses/ışık yok; 2: dönem ve mekân hissi güçlü, canlılık öğeleri var ama sahne okunurluğu/ses veya sunum boşlukları var; 3: her kare yaşayan bir Harbor City gibi; oyuncu mekânını izlemekten keyif alıyor.
- **Bağlı referans:** Tavern Master, Two Point, VA-11 Hall-A. — **Bağlı HCI:** HCI-01, HCI-12; V01, V02, V05, V06, V10–V13, V37, V49, V50; HCI-C-07, C-14, C-15.

### PX-11 — Karakter/anlatı çekiciliği ve mizah/ton
- **Tanım:** Kara Necmi, personel, rakip/karakterler, karar kartı metinleri, gazete ve ara sahne oyuncuyu içine alıyor mu; mizah/ton 1980ler suç patronu fantezisiyle uyumlu mu?
- **İyi işareti:** Net karakter portreleri; akılda kalan replikler, hafif mizah; karar metinleri gerçek bir ikilem hissettiriyor; gazete/ara sahne hikâyeyi ödüllendiriyor; ton tutarlı.
- **Zayıf işareti:** Portre/karakter çelişkisi; jenerik alıntı; yarım/boş gazete şablonu; sadece "SKIP" görünen ara sahne; karakterlerin mekanikten kopuk olması.
- **Kanıt kaynakları:** Karar kartı, gazete, ara sahne, telefon/diyalog kareleri, Necmi portreleri, `content/narrative/*`; oyuncu alıntıları `[Playtest]`.
- **Anchor:** 0: karakter/ton itici veya tutarsız; 1: isimler var ama karakterler hissettirmiyor, büyük anlar yarım; 2: karakterler ve ton çekici, birkaç tutarsızlık/sunum zayıflığı var; 3: oyuncu karakterleri/şakaları kendiliğinden anlatıyor; anlatı anları ödül gibi.
- **Bağlı referans:** VA-11 Hall-A, Papers Please. — **Bağlı HCI:** HCI-12; V49, V50; HCI-B-11, B-12, B-13, B-14; HCI-C-14, C-15.

### PX-12 — Keşif, varyasyon ve tekrar oynanabilirlik
- **Tanım:** Oyuncu her oturumda yeni bir oyun, oda, eşya, tema, olay veya strateji keşfediyor mu; 60 gece boyunca tekrar hissi ne kadar?
- **İyi işareti:** Yeni oyunlar/mekânlar/olaylar kademeli açılıyor; tema ve dekor seçenekleri farklı görünüyor; her gece farklı olay/karar kombinasyonu; farklı stratejiler (dürüst/hileli, dekor/personel) yaşayabiliyor.
- **Zayıf işareti:** Aynı görsel/olay tekrarı; tema kartlarının yarısı prosedürel; gece kompozisyonu hep aynı; uzun oyunda yeni sürpriz yok.
- **Kanıt kaynakları:** Katalog/tema/harita/personel/gardırop kareleri, event/narrative içerik sayıları, `BALANCE.md` §13 eğrisi; uzun oturum `[Playtest]`.
- **Anchor:** 0: tekrar hissi hemen; 1: içerik var ama oynanışta fark edilmiyor; 2: yeterli çeşitlilik ve açılım var, uzun vadede tekrar riski ölçülmemiş; 3: her oturumda yeni bir şey keşfediliyor, farklı stratejiler oynanabiliyor; tekrar oynama isteği yüksek.
- **Bağlı referans:** Two Point, Tavern Master, Luck be a Landlord (kombinasyon keşfi). — **Bağlı HCI:** HCI-10; V09, V13; `P11_P12_REVISION_LIST.md` (ART-REV-04/05).

### PX-13 — Hata/kayıp sonrası toparlanma ve kontrol hissi
- **Tanım:** Oyuncu kaybettiğinde, yanlış tıkladığında veya bir modalda kilitlendiğinde ne kadar hızlı toparlanıyor ve kontrolün kendisinde olduğunu hissediyor mu?
- **İyi işareti:** Kayıp net ve geri dönülebilir (borç/IOU/yeni el); yanlış tıklama onay/geri al ile korunuyor; hız/pause/skip kontrolü oyuncuda; çıkışlar görünür; "neden kaybettim?" cevaplanabiliyor.
- **Zayıf işareti:** Çıkışsız modal/dead-end; onaysız geri dönüşsüz aksiyon (Fire, silme); bayat/sekte kalan durum; kayıptan sonra nereye gidileceğinin belirsizliği.
- **Kanıt kaynakları:** Borç/IOU/iflas kuralları (`BALANCE.md` §8, D-26), pause/hız kontrolleri, hata toast'ları, modal kapanışları, HCI "kurtarma" bulguları, `BALANCE.md` §13 iflas oranı; his `[Playtest]`.
- **Anchor:** 0: hata/kayıp oyunu kilitliyor veya haksız hissettiriyor; 1: toparlanma yolu var ama kontrol hissi dead-end/onaysız aksiyonlarla zedeleniyor; 2: kayıp telafisi ve gece kontrolleri güçlü, birkaç geri dönüşsüz/çıkışsız nokta var; 3: oyuncu her durumda çıkış ve geri dönüş olduğunu biliyor; hata yapmak öğretici ve adil.
- **Bağlı referans:** Stardew (gün döngüsü devamlılığı), Papers Please (sonuç ağırlığı). — **Bağlı HCI:** HCI-06, HCI-07; HCI-C-01, C-11; HCI-A-01, A-03, A-04.

### PX-14 — Erişilebilir/rahat oynanış hissi (PX açısından)
- **Tanım:** Oyuncu oyunu fiziksel/bilişsel olarak rahat oynayabiliyor mu: tempo kontrolü, okunurluk, renk-dışı ipucu, tekrar eden tuş yükü, zamanlama baskısı ve pencere/çözünürlük rahatlığı?
- **İyi işareti:** Pause/1x/2x/3x ile tempo oyuncuda; etkiler ikon+renk; 1280×720'de okunur; zamanlama gerektiren hile için yardım/alternatif veya en azından geniş pencere; hareket azaltma seçeneği.
- **Zayıf işareti:** Yalnız klavye refleks hileleri, ayarsız dar pencere; düşük kontrast mikro metinler; renk tek başına anlam; 720p'de taşan/kesilen metin; modal arkası yanlış tıklama.
- **Kanıt kaynakları:** Ayarlar/oynanış kareleri, `HCI_GAME_UX_STANDARD` HCI-11 bulguları, `StreetCheatTiming` pencereleri, 720p kareleri (varsa), `PauseSettingsPanel`; rahatlık `[Playtest]`.
- **Anchor:** 0: oyun birçok oyuncu için oynanamaz/rahatsız edici; 1: temel kontroller var ama zamanlama/okunurluk/erişilebilirlik belirgin şekilde zorlayıcı; 2: tempo kontrolü ve renk-dışı ipuçları iyi, birkaç okunurluk/yardım boşluğu var; 3: oyun farklı tempo ve ihtiyaçlarda rahat oynanıyor; ayarlar yeterli.
- **Bağlı referans:** Diner Dash (tempo kontrolü), tüm referanslar (rahat oturum). — **Bağlı HCI:** HCI-11; HCI-B-16, B-04; HCI-C-18; HCI-A-03.

---

## 4. Puanlama ve Rapor Formatı

### 4.1 Ağırlıklar ve PX skoru

| Boyut | Ağırlık | Gerekçe |
|---|---:|---|
| PX-01 Core loop netliği | 8 | Oyunun anlaşılır olmadan keyif ölçülemez |
| PX-02 Time-to-Fun / ilk anlamlı kazanç | 7 | İlk oturum tutundurması |
| PX-03 Feedback & Juice | 10 | Anlık keyfin motoru |
| PX-04 Gerilim/heyecan/adalet | 8 | Risk duygusu türün kalbi |
| PX-05 Ödül tatmini & ritmi | 8 | Motivasyon ve "bir daha" |
| PX-06 İlerleme & anlamlı seçimler | 8 | Tycoon kimliği ve sahiplenme |
| PX-07 Ekonomi okunabilirliği & güven | 7 | Karar kalitesi ve güven |
| PX-08 Pacing & downtime | 9 | Sıkılma/akış dengesi |
| PX-09 "Bir gece daha" & oturum | 9 | Uzun oturum çekiciliği |
| PX-10 Sahne canlılığı & atmosfer | 6 | Tür ve dönem hissi |
| PX-11 Karakter/anlatı çekiciliği & ton | 5 | Bağ ve mizah |
| PX-12 Keşif/varyasyon/tekrar oynanabilirlik | 4 | Uzun kuyruk |
| PX-13 Hata/kayıp sonrası toparlanma & kontrol | 5 | Adalet ve devamlılık |
| PX-14 Erişilebilir/rahat oynanış | 6 | Daha geniş oyuncu ve konfor |
| **Toplam** | **100** | |

**Puanlar:** 0 = yok / rahatsız edici · 1 = zayıf · 2 = yeterli · 3 = güçlü.

**Ağırlıklı PX skoru (0–100):**

```
PX_skoru = Σ (ağırlık_i × puan_i / 3)          (tüm boyutlar kanıtlıysa)
```

- Bir boyutta yeterli kanıt yoksa puan **0 sayılmaz**; boyut `Kanıt yetersiz` işaretlenir ve skor, kanıtlı boyutların ağırlık toplamı üzerinden yeniden normalize edilir: `Σ(w×p/3) / Σ(w_kanıtlı) × 100`. Raporda hangi boyutun dışarıda kaldığı yazılır.
- **Karar etiketi:** `Karşılanıyor` (puan 3) · `Kısmen` (puan 2) · `Karşılanmıyor` (puan 0–1) · `Kanıt yetersiz` (puan verilmez). İkinci bir "eğilim" gerekmiyorsa yalnız bu dört etiket kullanılır.
- **Yorum bandı:** 0–39 riskli/rahatsız edici; 40–59 zayıf–orta, ciddi boşluklar; 60–74 yeterli temel, belirgin iyileştirme alanı; 75–89 güçlü deneyim; 90–100 istisnai cilalı. Bant **bilgilendiricidir**, exit kapısı değildir.

### 4.2 Sınıflandırma: sınıf, etki, zorluk

| Alan | Değerler | Anlam |
|---|---|---|
| **Sınıf** | `quick win` | 1 gün içinde, düşük riskli görsel/işitsel/zamanlama/sayaç ayarı (ör. sayacı 0.5→0.8 sn, jingle bağlama, toast süresi) |
| | `sistemik` | Akış/state/UI/level/animasyon altyapısı ister; birden çok ekran veya davranış değişir |
| | `insan playtesti` | Karar ancak gerçek oyuncuyla verilir (denge, tempo, tekrar çekiciliği, his) |
| **Etki** | Yüksek / Orta / Düşük | PX skoruna ve "bir gece daha" dürtüsüne beklenen katkı |
| **Zorluk** | S / M / L | S: tek dosya/parametre; M: birkaç dosya/bileşen; L: kapsam/level/denge kararı |
| **Etiket** | `[Kare]`, `[Kod]`, `[Canlı]`, `[Playtest]`, `[Simülasyon]` | §1.5 |

### 4.3 Bulgu ID'si ve kart formatı

- ID: `PX<R>-<no>` — ör. ilk tur `PX18-01`…; r19'da `PX19-01`…; kapanan eski ID bir sonraki turda "Kapandı (doğrulandı: …)" olarak izlenir, yeni bulguya aynı ID verilmez.
- En fazla **8 öncelikli PX bulgusu** raporlanır (5–8 arası önerilir); daha küçük notlar "İzleme listesi"nde toplanır.

```markdown
### PX18-01 — <kısa, eylem odaklı başlık>
- **Boyut:** PX-XX (yan: PX-YY) · **Öncelik:** Yüksek/Orta/Düşük · **Sınıf:** quick win / sistemik / insan playtesti · **Zorluk:** S/M/L
- **Etiket:** [Kare]/[Kod]/[Canlı]/[Playtest] (+ `[Canlı/Playtest gerekli]` doğrulama)
- **Kanıt:** Kare dosyası/koordinat/metin + kod dosyası:satır + sayı (süre, adet, eğri) — kanıtsız cümle yok.
- **Oyuncu etkisi:** Hangi hissiyat/pacing/juice boyutu, hangi MASTER hedefi (P1–P6) veya referans beklentisi zedeleniyor.
- **Öneri:** Somut ayar/akış (ör. "sayacı 0.5→0.8 sn", "spin öncesi 0.9–1.4 sn bekleme", "WinJingle'ı milestone'a bağla") + kabul kriteri.
- **Doğrulama:** Yeni rN karesi / EditMode testi / zamanlama logu / `[Canlı]` senaryosu / `[Playtest]` ölçümü.
- **İlişki:** V-ID / HCI-ID / D-xx / MASTER hedefi (varsa).
```

### 4.4 Rapor iskeleti (`docs/qa/GAME_FEEL_REVIEW_rN.md`)

1. **Başlık ve özet:** Tarih, kod/kare commit'i, kare seti, standart sürümü; kapsam/kanıt seti; 14 boyutun puan ortalaması/aralığı, ağırlıklı PX skoru, en güçlü/en zayıf 3 boyut, `[Canlı/Playtest gerekli]` sayısı, açık kalanlar.
2. **Kapsam ve kanıt hijyeni:** Açılan kareler, eksik/bozuk/örtük kareler, smoke/lint/HCI referansları, kod/asset/ekonomi incelemeleri; `[Playtest]` notu var mı (yoksa açıkça "PLAYTEST_NOTES_rN.md yok — kanıt boşluğu").
3. **Puan tablosu:** 14 satır (puan, karar, kısa gerekçe, ana kanıt, canlı/playtest notu) + ağırlıklı skor hesabı.
4. **Öne çıkan güçlü yanlar ve en büyük boşluklar** (hissiyat / pacing / juice başlıklarında).
5. **Sanat/içerik paketi katkısı:** Son turda entegre edilen P10/P11/P12 vb. sanatın PX'e ne kattığı, ne katmadığı (ör. "rapor çerçevesi/damga: +; milestone kutlaması: −").
6. **Öncelikli PX bulguları:** `PX18-01`… (en fazla 8), §4.3 kart formatı.
7. **"Ne yapılırsa oyun belirgin biçimde daha keyifli olur" listesi:** 5–8 madde, sınıf etiketli.
8. **Delta:** İlk raporda "temel çizgi (baseline) — karşılaştırılacak önceki PX raporu yok"; sonraki turlarda boyut puanı değişimleri (+/−), kapanan/açılan PX bulguları, yeni kanıtlar.
9. **Dürüstlük ve doğrulama:** İnsan oynanışı olmadan kesin "fun" iddiası yok; `[Canlı/Playtest]` listesi (ID + senaryo + ne ölçülecek); HCI/görsel ile örtüşenlerin linkleri (tekrar yok).
10. **Sonuç ve exit/QA kararına etkisi:** Genel PX cümlesi; bilgilendirici bayrak: `PX skoru < 50` veya `Karşılanmıyor` boyut ≥ 3 ise "deneyim riski — öncelikli ele alınmalı" notu; **exit kriteri 12'deki insan playtest kapısının yerine geçmez**, yalnız exit raporunda referanslanır. İnsan playtestinde öncelikli bakılacak 5 şey.
11. **Öz-denetim:** Her bulguda kanıt + etki + sınıf + doğrulama; V/HCI tekrarı yok; sayılar tutarlı; `[Canlı/Playtest]` oranı belirtildi.

### 4.5 Delta kuralları

- Her yeni turda önceki `GAME_FEEL_REVIEW_r(N-1).md` okunur; skorlar yalnız **güncel kanıtla** yeniden verilir (önceki puana bakıp kopyalanmaz).
- Delta tablosu: `Boyut | Önceki | Şimdi | Δ | Neden`. Bulgu tablosu: `ID | Önceki durum | Şimdi | Kanıt`.
- Önceki raporda `[Canlı/Playtest]` ile açık kalan madde, yeni turda canlı/playtest kanıtı yoksa kapanmaz; "açık (kanıt yok)" olarak taşınır.

---

## 5. Çağrı Sıklığı ve Süreklilik

| Tetikleyici | Ne zaman | Çıktı | Not |
|---|---|---|---|
| **Her QA turu sonrası** | Kare seti + smoke + lint/HCI taslakları hazır olduğunda (2. adım sonrası, 3. adımla paralel) | `docs/qa/GAME_FEEL_REVIEW_rN.md` | Reviewer/exit testinden bağımsız koşar; ana kapı değildir |
| **Büyük içerik/art/fix paketi sonrası** | P10/P11/P12 gibi sanat entegrasyonları, yeni oyun/oda/olay dalgası, büyük ekonomi/tempo değişikliği | Aynı dosyada "Paket sonrası PX notu" veya yeni tur | Özellikle "sanat ne kattı, ne katmadı" bölümü |
| **İnsan playtest notu geldiğinde** | `docs/qa/PLAYTEST_NOTES_rN.md` (veya kullanıcı notları) yazıldığında | `GAME_FEEL_REVIEW_rN.md` "Playtest sonrası" ek bölümü / delta | En yüksek kanıt; `[Playtest]` etiketli maddeler güncellenir |
| **Dalga/milestone kapanışı** | FAZ/Wave kapanışı veya teslim öncesi | Özet PX değerlendirmesi | Skor trendi ve açık riskler |
| **İsteğe bağlı hızlı PX kontrolü** | Tek ekran/akış değiştiren küçük PR | Kısa not (rapor açmadan) | Yalnız etkilenen boyutlar; tam rapor şart değil |

**Süreklilik ve QA exit ilişkisi:**
- PX değerlendirmesi QA exit döngüsünde **Reviewer/exit testinden bağımsız ve paralel** koşabilir; sırası: smoke + kare → (lint/görsel/HCI ile paralel) taze PX Analyst → rapor. Exit test ajanı `GAME_FEEL_REVIEW_rN.md`'ye **bilgilendirici referans** verir; PX skoru/delta exit tablosunun Pass/Fail maddesi değildir.
- Ancak PX raporu, exit kriteri 12'deki **insan doğrulama kapısı** (`PLAYTEST_CHECKLIST_rN.md` → `PLAYTEST_NOTES_rN.md`) için öncelikli gözlem listesi sağlar; playtest notu geldiğinde PX Analyst taze/aynı dosya ek işiyle bulguları `[Playtest]` kanıtıyla günceller.
- Açık PX bulguları sonraki tura devreder; kapanmadan "kapandı" yazılmaz. Skor trendi turlar arası (`r18: … → r19: …`) exit raporunda ve `GAME_FEEL_REVIEW` dosyalarında izlenir.
- PX Analyst kendi raporu dışında dosya değiştirmez; başka ajanların `HCI_REVIEW_rN.md`, `QA_EXIT_CRITERIA.md`, `PLAYTEST_CHECKLIST_rN.md` gibi dosyalarına dokunmaz (yalnız okur/linkler).

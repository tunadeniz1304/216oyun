# House Edge — QA18 Serbest Oynanış / İnsan Doğrulama Kontrol Listesi (r18)

> Tarih: 18 Aralık 2026 · Uygulayıcı: **kullanıcı / yetkili insan oyuncu** · Süre: ~20–30 dk (keşfederek; sıra serbest)
> İlgili: `docs/qa/QA_EXIT_CRITERIA.md` §12 (son kapı), `docs/qa/HCI_REVIEW_r18.md` (`[Canlı]` maddeleri), `AGENTS.md` (ajanlar gerçek fare/klavye/pencere odağı ve exe çalıştıramaz).
> Bu bir **serbest oynanış** oturumudur: aşağıdaki akışlar yol haritasıdır, tıklama sırası sana ait. Takıldığın yerde not al, zorlamadan çık; her bulguyu kısa formatla yaz.

---

## 1. Başlamadan (2 dk)

- [ ] **Branch / build / Unity:** Güncel `origin/main` üzerinden çalış (oturum öncesi `git log -1 --oneline` çıktısını not et). Unity **6000.7.0f1**, `Assets/_Project/Scenes/MainMenu.unity` → **▶ Play**, Game görünümü **16:9**; ya da güncel Windows build (`Builds/Windows/…`) — hangisini kullandığını yaz.
- [ ] **Çözünürlük:** Başlangıç **1920×1080** (pencereli/tam ekran fark etmez; 1280×720'yı ayarlar akışında ayrıca dene, sonra geri al).
- [ ] **Yeni oyun mu kayıt mı:** Tam akış için **New Game** önerilir. Mevcut kaydın önemliyse önce plan aşamasında boş bir manuel yuvaya kaydet; **silme / ezme testlerini yalnızca deneme kaydında yap**. Unutma: yeni oyun ilk gece sonunda otomatik kaydı ezer (bunu bilerek `L-A-06`'da test edeceksin).
- [ ] **Klavye odağı:** Game penceresine bir kez tıkla; ESC/Space/R/1-2-3 gibi tuşlar için odağın oyunda olduğundan emin ol.
- [ ] **Not dosyası:** Bulguları `docs/qa/PLAYTEST_NOTES_r18.md` dosyasına (yoksa oluştur) ya da kendi notuna yaz. Her bulgu için format:

```markdown
### B-01 — <kısa başlık>
- **Ekran / kare adı:** (örn. `02_character`, `19_decision_card`, `26d` PLAN, `20_newspaper`)
- **Ne yaptığım:** (tıkladığım düğme/tuş, sıra)
- **Ne beklediğim:** (tek cümle)
- **Ne olduğu:** (gördüğüm; ekranda ne var/ne yok)
- **Şiddet:** S1 / S2 / S3
- **Kare / log:** (dosya yolu veya "yok")
```

- **Şiddet ölçeği:** **S1** = 3–4: ilerlemeyi durduran ölü son/çıkışsız modal, crash/hang, kayıt kaybı, yanlış ekonomi/veri. **S2** = 2: akışı bozan/yanlış anlamaya iten tekrar eden sorun (tıklanamayan belirgin buton, yanlış metin/portre, okunmayan bilgi). **S3** = 1: kozmetik/küçük tutarsızlık (hizalama, terim, ikon).
- **Ekran görüntüsü:** `Win + Shift + S` (Ekran Alıntısı) veya `Win + PrtScn` (`Pictures\Screenshots`). Unity Console'daki ilk kırmızı hatayı kopyala; Editor log: `%LOCALAPPDATA%\Unity\Editor\Editor.log`.

---

## 2. Akış senaryoları (adım adım, keşfe açık)

> Her akışın sonunda **Beklenen / Gözlemlediğin / Şiddet (S1–S3) / Ekran/kare** tablosunu doldur. Sorun yoksa "Beklendiği gibi" yazıp geç. Akışlar arasında istediğin yeri keşfetmekten çekinme.

### A. İlk açılış ve ana menü
1. Oyunu başlat / Play'e bas; ana menü açılışını izle (yağmur, liman, logo).
2. Butonlarda fareyle **hover** ve basılı tut; `CONTINUE` / `LOAD GAME` durumunu gör.
3. Kayıt yokken `CONTINUE` ve `LOAD GAME` davranışını dene; `SETTINGS`, `CREDITS`, `QUIT` (çıkmadan önce vazgeç) ve `NEW GAME`'e bak.

| Beklenen | Gözlemlediğin | Şiddet (S1–S3) | Ekran/kare |
|---|---|---|---|
| Menü temiz açılır, donma/yükleme takılması yok; hover/basılı durumları gözle görülür | | | |
| Kayıt yokken `CONTINUE` pasif + "NO SAVE YET"; `LOAD GAME` tutarlı davranır (boş modala girmek kafa karıştırmıyorsa not et) | | | |
| `NEW GAME` karakter oluşturmayı açar; `SETTINGS`/`CREDITS` modalı açılır/kapanır | | | |

### B. Karakter oluşturma (tüm adımlar)
1. `NEW GAME` → 5 adımı gez: **GENDER → LOOK → IDENTITY → ATTRIBUTES → CONFIRM**.
2. Her adımda seçenek seç, ileri/geri git; **RANDOMIZE**'e bas, değişimi gör; `ATTRIBUTES`'ta puan dağıt/geri al (varsa), `FILL BLANKS`'i dene.
3. **İsim** alanına normal ad, sonra `O'Brien`, `Ş`, `2Pac` gibi karakterler yaz; ekranda ne kalıyor, uyarı çıkıyor mu?
4. `BACK` ile geri dön; `CANCEL` ile taslağı iptal et (onay isteniyor mu?).
5. `START GAME` → sokağa geçiş. (Ekran dışına kaymış/kesilmiş kontrol var mı özellikle bak: r18'de A-01 S1 bulgusu buradaydı.)

| Beklenen | Gözlemlediğin | Şiddet (S1–S3) | Ekran/kare |
|---|---|---|---|
| 1920×1080'de tüm kontrol/pano görünür; başlık, kartlar, alt bar (`BACK / RANDOMIZE / CANCEL / NEXT / START GAME`) ekran içinde | | | |
| Tüm adımlar fareyle tamamlanabilir; RANDOMIZE görünür alanı ve özeti değiştirir; geri/cancel çalışır | | | |
| İsim kuralları yazılan metinle tutarlı (sessizce karakter yutulmuyor); CANCEL taslağı onaylı/onsuz atıyor | | | |
| `START GAME` sonrası sokak sahnesi açılır; HUD cash/gece doğru | | | |

### C. Sokak tutorial
1. Sokağa ilk girişte Kara Necmi balonunu oku; **GOT IT**'e bas.
2. Kapsül/ipucu metinlerini izle: aynı talimat tekrar mı, buton adı metinle uyumlu mu?
3. Ekrandaki 4 oyun noktası plaketini ve Kara Necmi'yi hover et; hangisinin tıklanabilir olduğu belli mi?

| Beklenen | Gözlemlediğin | Şiddet (S1–S3) | Ekran/kare |
|---|---|---|---|
| `GOT IT` sonrası tutorial kapanır, hedef/ipuçları güncellenir; gereksiz tekrar yok | | | |
| Tıklanabilir oyun noktaları ile NPC plaketi ayırt edilir; hover'da tooltip/PLAY geri bildirimi doğru prop'a bağlı | | | |
| Metin/buton adı ("Got it") birebir tutarlı; 1280×720'de yardımcı satır okunur (ayarlarda ayrıca) | | | |

### D. Sokak oyun noktaları (4 oyun)
Her nokta için: hover/tooltip → tıkla (masa açılır) → bahis çipi seç → `START HAND` → gerekli hamleyi yap → sonuç/`CASH OUT`/devam → **kapat (X / Esc / dışarı tıkla)** → **tekrar aç** ve durumun sıfırlandığını gör. Kapalı nokta ("Closed tonight") varsa onu da dene.

**D1 — Hi-Lo (`Hi-Lo case`)**
- Bahis: sıfırdan `$10` çipine bas → BET ne yazıyor? Sonra `$25`'e bas → BET `$30`'a mı kırpılıyor, `$25` mi seçiliyor? (`L-B-10`, `HCI-B-07`).
- `START HAND` → el açıkken Higher/Lower'a bas; **pasifken/el açıkken `START HAND`'e tekrar bas** (bir şey oluyor mu?); ✓ doğru tahmin → `CASH OUT`; ✗ yanlış tahmin; hile (SPACE barı) → yakalanma / "fizzled" durumu.

| Beklenen | Gözlemlediğin | Şiddet (S1–S3) | Ekran/kare |
|---|---|---|---|
| Bahis çipi davranışı net; BET ile seçili çip çelişmiyor; tavan/kırpma görünür | | | |
| El açıkken ikincil `START HAND` pasif/sessiz yutmuyor; oranlar (`x1.22` gibi) nokta ondalıklı ve tutarlı | | | |
| Doğru tahmin → kazanç/kasa güncellenir; yanlış tahmin kaybı net; Cash out/kapat/tekrar aç çalışır | | | |
| Hile sonucu (başarılı/yakalandı/fizzled) anlaşılır; yakalanınca butonlar temiz, ceza net | | | |

**D2 — Barbut (`Barbut wall` / masa başlığı `BARBUT`)**
- Bahis seç → `START HAND` → `UNDER 7` / `OVER 7` seç (seçim öncesi `Roll dice`'a bas: pasif mi, geri bildirim var mı?) → `Roll dice` → sonuç (2×, 7 iadesi, kayıp) → kapat/tekrar aç.
- `Roll dice` çağrı seçilmeden önce belirgin pasif mi? Ödeme kuralı ("Pays 2x, a 7 refunds") karar anında görünüyor mu?

| Beklenen | Gözlemlediğin | Şiddet (S1–S3) | Ekran/kare |
|---|---|---|---|
| Çağrı seçilmeden `Roll dice` pasif ve tıklama sessizce yutulmuyor | | | |
| Under/Over seçimi, zar sonucu, kazanç/kayıp/7 iadesi net; sonuç bir sonraki eli bozmuyor | | | |
| Kapat/tekrar aç: masa temiz başlar; adlandırma (Barbut/craps) kafa karıştırmıyor | | | |

**D3 — Shell (`Shell box`)**
- Masa açılışında prompt ne diyor? (`Pick a cup to lift.` vs `Choose a bet and press START HAND.`) **El öncesi kupaya tıkla** → tepki var mı? (`L-B-09`, `HCI-B-08`).
- Bahis → `START HAND` → doğru kupa (kazanç, payout/net, HUD cash) ve yanlış kupa (kayıp) dene; hile dizisini yaz (örn. `3 N R 9`) → sonuç.
- Bilgi kartları ("3.15× Right cup", "0 Wrong cup") anlaşılır mı?

| Beklenen | Gözlemlediğin | Şiddet (S1–S3) | Ekran/kare |
|---|---|---|---|
| El öncesi yalnız yapılabilir aksiyon anlatılıyor; kupa tıklaması ya çalışır ya yönlendirir | | | |
| Kazanan kupada ödeme/HUD cash tutar; kazanan kare/animasyon var; kayıp net | | | |
| Hile dizisi görünür/çalışır; ödeme kartları birimleriyle açık | | | |

**D4 — High-card (`High-card lamp`)**
- Noktayı bul (lamba küçük ve dekoratif tabelaların arasında kaybolabiliyor; hover/tooltip çalışıyor mu?).
- Bahis → `START HAND` → Higher/Lower seç → sonuç (kazanç/kayıp) → hile (spotter blink varsa) → kapat/tekrar aç.

| Beklenen | Gözlemlediğin | Şiddet (S1–S3) | Ekran/kare |
|---|---|---|---|
| Nokta kolay bulunur/tıklanır; masa açılır, el başlar, sonuç ve kasa güncellenir | | | |
| Higher/Lower ve hile/sonuç durumları çalışır; kapat/tekrar aç temiz | | | |

> Dört masa için ortak: **modal açıkken arkadaki HUD/Objectives/alt araç çubuğu (Build/Hire/Finance/Stats) tıklanabilir mi?** `L-B-01`. Yanlışlıkla başka panel açılmamalı; eli/geceyi bozmamalı.

### E. Düşük bakiye / telefon çağrısı
1. Kasayı `$100` altına düşür (bahislerle) veya düşük bakiyeyle gece oyna; Kara Necmi aramasını bekle.
2. Panelde: başlık–portre–replik uyumu (Kara Necmi yaşlı, ketli adam mı, üniformu polis mi?), metin telefon görselinin üstüne biniyor mu, alt satır okunur mu?
3. Tek çıkış `HANG UP` mı? **X / Esc / dışarı tıklama** kapatıyor mu? Modal açıkken arkadaki ekranlar tıklanabilir mi?
4. Teklifi ($100) kabul/ret var mı, koşul yazıyor mu? Geceyi `$10` altında kapat → raporda "Loan from Kara Necmi" IOU satırı oluşuyor mu, HUD/rapor tutarlı mı? (`L-B-11`, `L-A-05`, `HCI-B-11/12/13`).

| Beklenen | Gözlemlediğin | Şiddet (S1–S3) | Ekran/kare |
|---|---|---|---|
| Arayanın portresi ve adı uyumlu; metin görselle çakışmıyor, alt satır rahat okunur | | | |
| Çıkış yolu(ları) çalışır; modal arkası tıklanamaz; kapatınca akış kaldığı yerden sürer | | | |
| Teklifin sonucu ve geri ödeme koşulu anlaşılır; IOU gece raporunda görünür | | | |
| Diğer arayanlar (`commissioner_heat`, `riza_due`) doğru portreyle gelir (denk gelirse) | | | |

### F. Sokak olay pinleri
1. Sokakta/gün içinde beliren olay pinine tıkla (örn. `Burst Pipe` / olay noktası).
2. Açılan kartı oku; tek buton/X ile kapat; sonuç kartı/EVENT LOG'a düşüyor mu? Kalıcı mı?
3. X ile kapatınca "ignored" mı sayılıyor; etkisi (Satisfaction / oda kapandı vb.) HUD'da karşılığı olan bir metrikle açıklanıyor mu?

| Beklenen | Gözlemlediğin | Şiddet (S1–S3) | Ekran/kare |
|---|---|---|---|
| Pin tıklanabilir, kart açılır; kapatma sonrası oyun akışı sürer | | | |
| Olay sonucu ve etkisi anlaşılır; log kaydı görünür/kalıcı | | | |

### G. Mekân mini oyun sekmeleri (Rulet / Slot / Blackjack / Hi-Lo)
> İlk mekân gecesi/PLAN sonrası (veya ilgili ekran açıldığında) mekân içi mini oyun modallarını gez.
1. Sekmeler arasında geç: **Rulet → Slot → Blackjack → Hi-Lo**; her sekmenin içeriği ve sanatı doğru sekmede mi?
2. Her oyunda küçük bahis koy → başlat/spin/deal → bir **kazanma** bir **kayıp** sonucu gör; sonuç satırı (`BET … PAYOUT … NET …`) ve kasa tutuyor mu?
3. Blackjack'te HIT/STAND/DOUBLE, rulette çoklu bahis, slotta çizgi/bahis, Hi-Lo'da Higher/Lower dene.
4. Açık modalın arkasındaki HUD/butonlar tıklanabilir mi? Kapat → tekrar aç.

| Beklenen | Gözlemlediğin | Şiddet (S1–S3) | Ekran/kare |
|---|---|---|---|
| Sekme içeriği ile başlık/oyun uyumlu (Rulet=çark, Slot=makine, Blackjack=masa, Hi-Lo=kart) | | | |
| Kazanma/kayıp sonuçları, payout/net ve HUD cash doğru güncellenir; animasyon akıcı | | | |
| Modal kapanır/açılır; arka plan HUD'ı tıklanmaz; kapatınca gece/akış bozulmaz | | | |

### H. Sokak gecesi sonu raporu
1. Sokakta yeterli el oynadıktan sonra `END NIGHT` → rapor açılır.
2. Raporu oku: gelir/gider kalemleri (Winning hands, Lost hands, "Necmi odd jobs" vb.), NET, Total Cash; HUD'daki cash ile karşılaştır.
3. KEY METRICS satırları (Reputation, Heat, Customer Trust) HUD ile çelişiyor mu (delta mı seviye mi)? "Necmi odd jobs" açıklanıyor mu?
4. `Next Night` → gece bir kez artar, sokak yenilenir; tekrar rapora dönüp çift artış olmuyor mu?

| Beklenen | Gözlemlediğin | Şiddet (S1–S3) | Ekran/kare |
|---|---|---|---|
| Rapor aritmetiği tutar (gelir − gider = net; Total Cash = HUD cash) | | | |
| KEY METRICS delta/seviye ayrımı net; gelir kalemleri açıklanabilir | | | |
| `Next Night` geceyi bir kez ilerletir; sokak sahnesi doğru durumla açılır | | | |

### I. İlk mekân / PLAN (katalog, seç, taşı/döndür, placement, tema, OPEN NIGHT engelleri)
1. Şehir haritasından `Harbor → Back Room → Buy venue` (veya mevcut ilk mekân) → PLAN açılır.
2. `GAMES` sekmesinden masa seç (örn. Hi-Lo, $400); katalog kartları, fiyat/upkeep okunur mu? Seç → yerleştirme modu.
3. Bereyi/odayı gez: **hayalet nesne** görünüyor mu? Yeşil/kırmızı hücre var mı? `R` ile döndür; **fareyle döndürmenin yolu var mı?** Geçersiz yere tıkla (overlap uyarısı), `Esc` ile iptal et.
4. Masayı yerleştir; `DECOR` sekmesinden dekor/avize seç, yerleştir; `Theme` kartına tıklayıp temayı değiştir (ücretsiz mi?).
5. **Placement sırasında/ sonrasında `GAMES` sekmesine geç ve `Esc` ile pause aç/kapat**: üst bar hâlâ "Placing … / PLACING" diyor mu, sahne kararmış mı kalıyor? (`L-C-04`, `26d`).
6. **OPEN NIGHT engelleri:** Masa yokken / krupiye yokken ("No table placed", "2 need dealer", "2 piles to clean") `OPEN NIGHT` butonunun görünümü ve tıklama davranışı; uyarı toast'ı ne kadar görünür? Gece açılınca ne oluyor?
7. Tahmin kartına bak: `REVENUE … – …`, `NET … – …`, `NIGHTLY UPKEEP $…` — aradaki fark (sabit giderler) açıklanıyor mu?

| Beklenen | Gözlemlediğin | Şiddet (S1–S3) | Ekran/kare |
|---|---|---|---|
| Katalog/net tahmin okunur; masa seçilir, hayalet net görünür, geçerli/geçersiz hücre ayırt edilir | | | |
| Yerleştirme, `R` döndürme, fare alternatifi (varsa), Esc iptal, taşıma/tema çalışır | | | |
| Sekme değişimi / pause dönüşü placement'ı temiz kapatır; "GAMES" ile "Placing…" çelişmez | | | |
| `OPEN NIGHT` engelleri (masa/krupiye/pile) görünür ve tutarlı; engelken tıklama açıklayıcı; geceye geçiş net | | | |

### J. Mekân gecesi, rapor ve karar kartı
1. Personel/krupiye ayarla (bkz. N), `OPEN NIGHT` ile geceyi başlat. Tutorial/SKIP balonu çıkarsa oku/geç; bir daha çıkıyor mu? (`L-C-11`).
2. Geceyi izle: konuklar, masalar, event kartı (`Burst Pipe` gibi) gelirse aç/kapat; hız `1/2/3`, `Space` duraklat/devam.
3. **Karar kartı** gelirse (örn. "Your Bouncer Went Too Far"): hover et, seçeneklere tıkla (1/2/3 kısayolu? Tab odağı?), 3. seçeneğin çerçeveye yapışıklığına bak; seçim sonrası etki uygulanıyor mu?
4. Gece bitince **rapor** açılıyor mu (organik olarak, kestirme olmadan)? Kazanç/kayıp, maaş/kira/elektrik dökümü, milestone/next goal satırı, HUD cash eşleşmesi.
5. `Next Night` / devam → PLAN/sonraki geceye geçiş; ara sahne/gazete tetiklenirse bkz. O/Q.

| Beklenen | Gözlemlediğin | Şiddet (S1–S3) | Ekran/kare |
|---|---|---|---|
| Gece akıcı akar; hız/pause çalışır; event kartı açılır/kapanır, sonucu net | | | |
| Karar kartı seçenekleri tıklanabilir (hover/klavye), seçim etkisi görünür; 3. seçenek kesik değil | | | |
| Gece sonu raporu organik açılır; aritmetik/HUD tutar; milestone/ilerleme görünür | | | |
| İlk mekân gecesi tutorial'ı bir kez gösterilir, SKIP/akış sonrası tekrar etmez | | | |

### K. Şehir haritası, sıralama, relocate
1. PLAN/harita geçişi: gerçek **City Map** butonuyla haritaya dön (`relocate butonu`; smoke'ta timeout alınmıştı — `L-C-10`).
2. Haritayı gez (Harbor/Seaside vb.), kilitli/açık arsaları, kendi mekânını (`YOU`) gör; `CITY MILESTONES` kartını aç.
3. **Sıralama (`RANKINGS`)** modalını aç: başlık tekrarı, iki altın buton (`LIVE · WEEK …` ve `CLOSE`) — hangisi ne yapıyor, `CLOSE` kapatıyor mu?
4. **Relocate (`Move venue`)** modalını aç: `Items … Move N items [SWITCH]` satırına bas → satış moduna geçiyor mu? `Cash after` iki modda değişiyor mu? Onayla/iptal et; taşınma gerçekleşiyor mu?
5. `RETURN TO STREET` / `RETURN TO CASINO` etiketi geldiğin yere göre doğru mu?

| Beklenen | Gözlemlediğin | Şiddet (S1–S3) | Ekran/kare |
|---|---|---|---|
| City Map'e gerçek butonla geçilir; harita pinleri/etiketler okunur | | | |
| Sıralama modalı tek birincil kapatmayla kapanır; tablo okunur | | | |
| Relocate'te Move/Sell seçimi ve `Cash after` önceden görünür; onay/iptal çalışır | | | |

### L. Gardırop (`Wardrobe`)
1. Gardırobu aç: `Prestige`, `Quality: Standard`, kasa görünür mü; açıklama/tooltip var mı?
2. Kategoriler/filtreler (örn. `Hats`) arasında geç; listeyi kaydır (`scroll`), alt bilgi satırı çerçeveye yapışık mı?
3. Kilitli parçaya tıkla ("Needs Back Room Owner"), `Buy`/`Wear` durumlarını dene; uygun fiyatlı bir parçayı **satın al** (örn. $180 Flat Cap): para düşüyor mu, toast/OWNED/Wear geliyor mu?
4. Satın alma sonrası tekrar aç/kapat; seçili parça/kalıcılık doğru mu?

| Beklenen | Gözlemlediğin | Şiddet (S1–S3) | Ekran/kare |
|---|---|---|---|
| Kilitli öğe net, CTA pasif/açıklayıcı; Prestige/Quality ne yaptığı anlaşılır | | | |
| Satın alma kasayı düşürür, OWNED/Wear görünür; scroll/filtre çalışır, boş alan/taşma sorunu yok | | | |

### M. Personel (`Staff`)
1. `Staff` panelini aç: mevcut personel, adaylar (`CANDIDATES (3)`), `New candidates (3)` butonu.
2. Adayları yenile (maliyet/onay var mı?), bir adayı **işe al** → paralar/maaş düşüyor mu, toast/liste güncelleniyor mu?
3. `Table`/`Assign` ile masaya ata (atama kartı açılıyor mu? — `17c` kare boşluğu), atamayı kontrol et.
4. `Trait ?` / `Hidden trait` açıklaması/tooltip; `Bonus`, `Raise`, `Leave` dene.
5. **`Fire`**: tıklayınca onay soruyor mu, yoksa anında mı işten çıkarıyor? (`L-C-06`, `HCI-C-11`). (Deneme kaydında test et.)
6. Listeyi aşağı kaydır: `Locked roles` açıklamaları, alt ipucu okunur mu?

| Beklenen | Gözlemlediğin | Şiddet (S1–S3) | Ekran/kare |
|---|---|---|---|
| İşe al → kasa/maaş günceller; atama kartı açılır ve masa atanır; personel sayısı tutar | | | |
| Fire onay ister (veya güvenli/geri alınabilir); yanlış tık riski düşük | | | |
| Trait/aksiyon etiketleri ne yapacağını söyler; tooltip/hover çalışır | | | |

### N. Gazete (`20_newspaper`)
1. İlk mekân satın alımı/olay sonrası gazete açılır (örn. "NEW CLUB LIGHTS UP THE HARBOR!").
2. Ekranda **CONTINUE** butonu görünür mü? Butona tıkla; olmazsa `Esc`, `Space`, `Enter`, sayfaya tıkla — hangileri kapatıyor?
3. Gazete kapanınca sıradaki ekran (PLAN/kuyruk) açılıyor mu; oyun tıkanmıyor mu? (`L-C-01`, S1 odaklı)
4. Görsel kontrol: boş ikon kutuları, boş drop-cap, "ALSO INSIDE" kesilmesi, "Late fog warning" kutusu — yeni şablon hissi.

| Beklenen | Gözlemlediğin | Şiddet (S1–S3) | Ekran/kare |
|---|---|---|---|
| `CONTINUE` görünür ve fareyle kapatır (Esc/Space de kapatır); kapanınca PLAN gelir | | | |
| Sayfa düzeni bütün: boş yuva/kesik başlık yok; gazete "basılmış" hissi veriyor | | | |

### O. Ara sahne (`22_cutscene`, 1/3–3/3)
1. "Opening Night" ara sahnesi tetiklendiğinde 1/3'ü oku.
2. Sayfayı ilerletmeyi dene: **tıklama** ve `Space` ile 2/3 → 3/3; sayfa göstergesi/ilerleme ipucu görünür mü?
3. `SKIP >`'e bas (ayrı bir denemede) → tüm sahne kapanıp oyuna dönüyor mu? Geri dönüş yolu var mı?

| Beklenen | Gözlemlediğin | Şiddet (S1–S3) | Ekran/kare |
|---|---|---|---|
| Tıkla/Space ile 1→2→3 ilerler; ilerleme ipucu/gösterge okunur | | | |
| SKIP sahneyi kapatır, oyun akışı devam eder; illüstrasyon/metin yeni sanat kalitesinde | | | |

### P. Kayıt slotları
1. PLAN aşamasında `Esc` → `Save Game` (ya da menüde `LOAD GAME`): 3 manuel yuva + autosave kartları görünür.
2. Boş yuvaya **kaydet** → "SAVED TO SLOT n" / toast; dolu yuvaya tekrar kaydet → **overwrite onayı** ikinci adım isteniyor mu?
3. Bir slotu **yükle**: doğru gece/mekân/kasa/personel geri geliyor mu, doğru rotaya (Street/CityMap/Venue) dönüyor mu?
4. Bir deneme slotunu **sil**: iki aşamalı onay ("Sure?") + toast var mı?
5. Negatif bakiyeli kart varsa (veya düşük bakiyeyle kaydet): eksi kasa görsel olarak nasıl kodlanmış (yeşil "ödül" çipi mi, kırmızı mı)? (`HCI-A-02`).
6. Kayıtlıyken ana menüden `New Game` → ilk geceyi bitir → menüye dön → Load Game kartını karşılaştır: autosave ezildi mi, uyarı çıktı mı? (`L-A-06`).
7. Bozuk/eksik kayıt varsa "Damaged save" görünümü; `CONTINUE` hangi kaydı yüklediğini belli ediyor mu?

| Beklenen | Gözlemlediğin | Şiddet (S1–S3) | Ekran/kare |
|---|---|---|---|
| Kaydet/yükle/sil akışları çalışır; overwrite/silme onayı iki adımlı; toast/başlık net | | | |
| Load doğru yere döner; veri (gece/kasa/personel) tutarlı; negatif kasa görsel olarak ayırt edilir | | | |
| Yeni oyun autosave'i uyarısız ezmiyor (uyarı/onay veya koruma) | | | |

### Q. Ayarlar (fullscreen / çözünürlük / RESUME / ESC)
1. Ana menüden `SETTINGS`; oyun içi `Esc` → `SETTINGS` (pause) ayrı ayrı aç.
2. Ses seviyeleri/slider, müzik/SFX, "Kara Necmi tips" toggle'larını değiştir; kapat-aç ve **uygulamayı yeniden başlat** → kalıcı mı?
3. `Fullscreen` aç/kapat, çözünürlüğü **1280×720** seç → uygula: gerçekten değişiyor mu, UI taşıyor/kırpılıyor mu? Eski değere geri dön; restart'ta korunuyor mu? (`L-A-03`, `L-A-04`, `L-B-12`).
4. Modal kapatma etiketi: ana menüde `RESUME` mi `CLOSE/DONE` mi yazıyor? `ESC · RESUME` ipucu; Esc ile kapanıyor mu? (`HCI-A-03`).
5. Ayarlar modalı açıkken arkasındaki `NEW GAME`/`QUIT` koordinatına tıkla → hiçbir şey olmamalı (`L-A-02`).
6. **Esc modal matrisi** (`L-A-05`): Load Game açıkken Esc, karakter oluşturma açıkken Esc, Credits açıkken Esc, telefon/karar/mini oyun modalı açıkken Esc → hangi panel açılıyor/kapanıyor, z-order doğru mu? Ayarlar başka modalın üstüne açılmamalı.

| Beklenen | Gözlemlediğin | Şiddet (S1–S3) | Ekran/kare |
|---|---|---|---|
| Ayarlar açılır/kapanır; ses ve görüntü uygulanır, makul şekilde kalıcı | | | |
| 1280×720'de kritik ekranlar okunur/taşmaz; geri alınabiliyor | | | |
| Ana menüde kapatma etiketi bağlama uygun; Esc yalnız açık modalı kapatır, üst üste binmez | | | |
| Modal açıkken arka plan tıklanamaz; oyun içi pause'da gece sayacı durur | | | |

### R. Pause (oyun içi)
1. **PLAN'da** `Esc`: pause/ayarlar açılır; `SAVE GAME` aktif, `Save & return to menu` çalışıyor mu, `Continue` ile dönünce durum yerinde mi?
2. **Gece açıkken** `Esc`: `SAVE IN PLAN`/kaydetme pasif mi (aktif el/simülasyon kaydedilemez); gece sayacı duruyor mu; `Resume` ile devam ediyor mu?
3. `Exit without saving?` ikinci tıklama istiyor mu; iptal edince oyuna dönüyor mu?
4. Space ile pause çakışması: hile zamanlama barı/el sırasında Space hile mi pause mu? (Duyarlı yerde hangisi tetikliyor?)

| Beklenen | Gözlemlediğin | Şiddet (S1–S3) | Ekran/kare |
|---|---|---|---|
| Pause bağlama duyarlı çalışır; gece durur, kaydetme kuralları doğru | | | |
| Save & return / Exit without saving onaylı ve net; Space çakışması yok | | | |

### S. Geri dönüş ve döngü kontrolü
1. Ana menüye dön → `CONTINUE` ve `LOAD GAME` ile kayda dön (hangi kayıt yüklendiği belli mi?).
2. Sokağa/haritaya/mekâna gidiş-dönüş; `RETURN TO STREET` / `RETURN TO CASINO`; ilerleme kaybı veya takılı kalma var mı?
3. Oturum sonu: oyunu normal kapat (Quit) ve gerekirse yeniden aç → kayıt/ayarlar yerinde mi?

| Beklenen | Gözlemlediğin | Şiddet (S1–S3) | Ekran/kare |
|---|---|---|---|
| Menü ↔ oyun ↔ harita ↔ mekân geçişleri temiz; ilerleme korunur | | | |
| Kapat-aç sonrası kayıt/ayarlar tutarlı; takılı kalan modal yok | | | |

---

## 3. `[Canlı]` / etkileşim kontrol listesi

> HCI değerlendirici raporlarındaki (Grup A §7 L-A-01…08, Grup B §6 L-B-01…13, Grup C §8 L-C-01…11) **32 canlı maddenin tamamı** + `[Canlı]` / `[Canlı/retest gerekli]` etiketli bulgulardan ve kareyle doğrulanamayan notlardan gelen ek kontroller aşağıdadır. "Sonuç" sütununa `✓ doğrulandı` / `✗ sorun var (B-xx)` / `— denenemedi (neden)` yaz.

### 3.1 HCI canlı doğrulama listeleri (L-xx)

| ID | Kontrol / senaryo | Nasıl dene | Beklenen | Sonuç |
|---|---|---|---|---|
| **L-A-01** | Klavye/odak sırası | Ana menüde `Tab/Enter/ok`; Ayarlar'da slider ±, toggle Space/Enter; kayıt kartlarında Tab→Load/Delete; karakter adımlarında Tab | Görünür focus halkası; tüm etkileşimler klavyeyle yapılabilir | ☐ |
| **L-A-02** | Ayar modalı arkası | 27 açıkken arka plandaki `NEW GAME`/`QUIT` koordinatına tıkla | Hiçbir şey olmaz (dim raycast engeller) | ☐ |
| **L-A-03** | 1280×720 + Fullscreen | Ayarlar→Display: 1280×720 + Fullscreen ON uygula; ekran görüntüsü al; kapat-aç; geri al | Gerçekten uygulanır, bozulmaz, geri alınır; tercih restart'ta korunur | ☐ |
| **L-A-04** | Oyun içi pause/ayarlar | PLAN'da Esc (SAVE GAME); gece açıkken Esc (SAVE IN PLAN pasif); Save & return; Exit without saving iki tıklama; sayaç | Kurallar doğru; gece sayacı durur; onaylar çalışır | ☐ |
| **L-A-05** | Esc modal matrisi | Load Game / Karakter / Credits / karar / telefon / mini oyun açıkken Esc | Açık modal kapanır; ayarlar başka modalın üstüne açılmaz | ☐ |
| **L-A-06** | Yeni oyun / autosave ezme | Kayıt varken New Game → ilk geceyi bitir → menü → Load Game kartını karşılaştır | Uyarı/onay çıkar veya autosave korunur (sessiz ezilmez) | ☐ |
| **L-A-07** | Kayıt yuvaları canlı | Plan'da Esc→Save Game; dolu slota iki kez bas; Delete iki kez; Load et | Overwrite/Confirm overwrite, "SAVED TO SLOT n", "Sure?" + toast, doğru rota | ☐ |
| **L-A-08** | Ana menü hover/focus | Tüm menü butonlarında hover/pressed/klavye focus | Hover algılanır, basılı/focus durumu görünür | ☐ |
| **L-B-01** | Mini masa modalları arkası | Hi-Lo/Barbut/Shell/High-card eli açıkken araç çubuğu (`Build/Staff/Ranking/Stats`) ve HUD'a tıkla | Modal açıkken dış HUD/toolbar tıklanamaz; gece/el bozulmaz | ☐ |
| **L-B-02** | 4 oyun noktası etkileşimi | 4 noktada hover/exit/click; kapalı nokta varsa; Tab/1–4 dene | Tooltip/PLAY doğru prop'ta; tıklama açar; kapalı nokta anlaşılır | ☐ |
| **L-B-03** | High-card uçtan uca | El aç, Higher/Lower, hile (spotter blink), kazan/kaybet, kapat | Tüm durumlar çalışır; sonuç/kasa tutar | ☐ |
| **L-B-04** | Barbut sonuç | Under/Over + Roll; zar yüzleri, "Rolled N", kazanç/kayıp/7 iadesi | Sonuç net; 7'de iade; kasa doğru | ☐ |
| **L-B-05** | Hi-Lo el içi/sonuç | Doğru tahmin→Cash out; yanlış tahmin; hile→"Caught cheating!" | Butonlar/ceza temiz; kasa güncellenir; "%0" gibi imkânsız seçenek yok | ☐ |
| **L-B-06** | Shell kazanma | Doğru kupayı seç; inci animasyonu, payout/net, HUD cash | Kazanç doğru yansır; animasyon var | ☐ |
| **L-B-07** | Mekân mini oyun modalları | Hi-Lo/Rulet/Slot/Blackjack: güncel sanat, tüm durumlar, kazanma/kayıp | Doğru sekme/içerik; sonuç satırı ve ödemeler doğru; V56–V58 kapalı | ☐ |
| **L-B-08** | Olay pinleri | Sokakta/gecede olay pinine tıkla; EVENT LOG'a bak; başka olayda kalıcılığı | Pin açılır; log kaydı kalıcı | ☐ |
| **L-B-09** | Shell el öncesi prompt | Shell masası açılışında prompt metni + kupaya tıkla | Prompt yapılabilir aksiyonu söyler; kupa tıklaması geri bildirim verir | ☐ |
| **L-B-10** | Çip tıklama davranışı | Sıfırdan masa aç, `$25`'e bas (veya $10 sonra $25); BET metnini oku | BET ile seçili çip tutarlı; ekleme mi seçim mi net | ☐ |
| **L-B-11** | Telefon tetikleri/IOU | Cash $50 → gece sonu $5 senaryosu; IOU/rapor satırı; `commissioner_heat`, `riza_due` portreleri; X/ESC | Doğru portre; IOU oluşur ve raporda görünür; kapatma yolu net | ☐ |
| **L-B-12** | 1280×720 ölçek | 1280×720'de kritik ekranlar (menü, karakter, sokak, masa, PLAN, rapor) | Metinler okunur, HUD taşmaz/kırpılmaz | ☐ |
| **L-B-13** | Organik düşük kasa | Top-up'sız gerçek oyunda Cash < $100'e düş; telefon HUD'u ne diyor? | Çağrı bağlamı gerçek kasayla tutarlı; yanlış $3,000 çelişkisi yok | ☐ |
| **L-C-01** | Gazete kapatma | İlk mekân satın al → gazetede yalnız fareyle `CONTINUE` ara; Esc/Space de dene | Buton görünür ve kapatır; kapanınca PLAN açılır (dead-end yok) | ☐ |
| **L-C-02** | PLAN OPEN NIGHT | "No table / 2 need dealer / piles" durumlarında tıkla; toast süresi; krupiyesiz gece | Engeller anlaşılır; buton durumu tutarlı; uyarı kaçmıyor | ☐ |
| **L-C-03** | Placement fareyle döndürme | Yalnız fareyle placement; `R`; hover/outline; geçersiz hücre | Hayalet/outline görünür; döndürme yolu var; geçersiz hücre kırmızı | ☐ |
| **L-C-04** | `26d` placement temizliği | DECOR'da Chandelier seç → GAMES'e geç → Esc pause/resume → tıkla | "Placing…" kalmaz veya DECOR seçilir; yanlış nesne yerleşmez | ☐ |
| **L-C-05** | Anlık olaylar | Burst Pipe aç → X ile kapat / süre dolsun → sonuç kartı; Satisfaction/oda kapanışı | "Ignored" doğru loglanır; etki HUD'da tanımlı metrik/oda adıyla görünür | ☐ |
| **L-C-06** | Gardırop/personel tooltip & Fire | Prestige/Quality tooltip; Trait açıklaması; **Fire**'a tıkla; Prestige eşiği (denk gelirse) | Tooltip çalışır; Fire onay ister (anında çıkarmaz); Prestige etkisi anlaşılır | ☐ |
| **L-C-07** | Relocate SWITCH | 08b/24'te `SWITCH`'e bas; Move↔Sell modlarının `Cash after`'ını karşılaştır; onayla | Satış modu ve cash-after görünür; iki mod arasında geçiş net | ☐ |
| **L-C-08** | Cutscene ilerletme | Opening Night'ta tıkla/Space: 1→2→3; SKIP | 3 sayfa gezilir; SKIP tüm sahneyi kapatır; oyun sürer | ☐ |
| **L-C-09** | Mekân gecesi raporu | İlk mekân gecesini organik bitir; raporu, karar sonrası durumu, `12b` kayıp varyantını izle | Rapor organik açılır; kazanç/kayıp/karar sonrası doğru | ☐ |
| **L-C-10** | City Map dönüşü | Tier 3 (veya mevcut PLAN) → `City Map`/relocate butonu; `18b` organik | Gerçek butonla haritaya dönülür (timeout/kestirme yok) | ☐ |
| **L-C-11** | İlk gece tutorial/SKIP | İlk mekân gecesinde tutorial'ı izle/SKIP et; sonraki gecede çıkıyor mu? | Bir kez gösterilir; SKIP sonrası kalıcı olarak kapanır | ☐ |

### 3.2 Etkileşim / `[Canlı]` bulgu ve risk kontrolleri (ek)

| ID | Kontrol | Nasıl dene | Beklenen | Sonuç |
|---|---|---|---|---|
| **X-01** | Telefon modalı: alt ekranlar / kapatma | Telefon açıkken arkadaki HUD/butonlara tıkla; X, Esc, dışarı tıkla, `HANG UP` | Arka plan tıklanamaz; en az bir kapatma yolu çalışır; akış sürer | ☐ |
| **X-02** | Hover/seçim/tooltip bağlantısı & NPC plaketi | 4 oyun noktası + Kara Necmi hover; tooltip kuyruğu prop'u gösteriyor mu; seçili plaket tepkisi | Tıklanabilir nokta ile NPC ayırt edilir; tooltip doğru prop'ta; seçim geri bildirimi var | ☐ |
| **X-03** | Pasif buton tıklaması: `START HAND` / `Roll dice` | El açıkken `START HAND`'e bas; çağrı seçmeden `Roll dice`'a bas | Butonlar pasif görünür; tıklama sessizce yutulmaz (ipucu/toast) | ☐ |
| **X-04** | Çip seçimi / bahis tutarlılığı | `$10` bahisliyken `$25`'e bas; sağdaki rail ile alt sıra aynı mı; 6. çip etiketi | BET ↔ seçili çip çelişmez; iki çip seçici yok; etiketler tutarlı | ☐ |
| **X-05** | Shell el öncesi prompt & kupa | Shell aç; prompt metnini oku; kupaya tıkla | Prompt `START HAND` diyor (veya kupa çalışıyor); cheat ipucu el öncesi yanıltmıyor | ☐ |
| **X-06** | Barbut ödeme/7 kuralı | El açıkken Under/Over seçiminden önce kural satırını ara; 7 gelirse ne oluyor | "Pays 2x, a 7 refunds" karar anında da görünür; 7 iadesi kasa ile tutar | ☐ |
| **X-07** | Ondalık/sayı formatları | Hi-Lo oran/pot (`Pot x1,00`?), rapor/HUD sayıları; İngilizce arayüzde ondalık ayırıcı | Ondalık nokta (`.`), binlik tutarlı; "x13,39" gibi virgül yok | ☐ |
| **X-08** | `Clean Fingers` hedef-metin uyumu | Objectives kartındaki hedefi oku; 3 başarılı hile yapıp yakalanma; ilerleme sayacı | Hedef adı mekanikle uyumlu/anlaşılır (hile yapmak mı, yapmamak mı) | ☐ |
| **X-09** | İsim girişi kuralları | Karakter adına `O'Brien`, `Ş`, `2Pac`, uzun ad yaz | Yazılan karakterler korunur veya açık uyarı verilir; sessiz yutulmaz | ☐ |
| **X-10** | Karakter CANCEL / BACK | Taslak dolu adım 3'te `CANCEL`; `BACK` ile geri dön | Onay veya net davranış; taslak beklenmedik kaybolmaz | ☐ |
| **X-11** | `19_decision_card` seçenek tıklama | Karar kartında hover, tıkla, 1/2/3 ve Tab dene; 3. seçeneğin alt boşluğu | Seçenekler eşit görünür/tıklanır; seçim etkisi uygulanır; 3. seçenek kesik değil | ☐ |
| **X-12** | `08_citymap` relocate butonu | Harita/PLAN'dan relocate'ı aç; `SWITCH`; onayla/iptal et; geri dön | Buton görünür/çalışır; modal kapanır; harita doğru sekmeyle uyumlu | ☐ |
| **X-13** | `26d` placement temizliği / iptal | Dekor seç → başka sekmeye geç → Esc pause dönüşü; `Esc` ile cancellation | Placement temiz kapanır; "PLACING" ve karartma kalmaz | ☐ |
| **X-14** | Yeni sanat / animasyon hissi | Karakter oluşturma, sokak (4 nokta), masa temaları, mekân gece T1/T2/T3, gazete, ara sahne, karar portresi, rapor, gardırop | Sanat tutarlı ve "yapıştırılmış" değil; animasyonlar akıcı; placeholder/boş kutu yok | ☐ |
| **X-15** | Toast ikon/konum | Başarı/hata/toast'ları tetikle (renovasyon, overlap, hire, saved) | Başarı ikonu tutarlı; toast konuk yüzünü örtmüyor; okunur | ☐ |
| **X-16** | Pause/Space çakışması | Hile zamanlama barı açıkken Space; normal gecede Space | Hile sırasında pause tetiklenmez (veya beklenen davranış); normalde pause çalışır | ☐ |

> **Not:** Kareyle doğrulanamayan eski borçlar da bu oturumda organik olarak görülebilir: `V35` (`23c` dolu kayıt kartı), `V48` (`17c` personel atama kartı), `V56–V59` (mekân mini oyunları + olay logu), `V32` (raporda milestone), `V66` (çip seçici), `V69` (sokak prop "yapıştırılmış" hissi). Denk gelirsen `PLAYTEST_NOTES_r18.md`'ye kareyle yaz.

---

## 4. Karar ve exit'e etkisi

Oturum sonunda `docs/qa/PLAYTEST_NOTES_r18.md` başına şu özeti koy:

- **Tarih / oyuncu:** …
- **Branch / commit / build / Unity:** …
- **Süre:** … dk (hedef ≥20–30 dk)
- **Tamamlanan akışlar:** … / 19
- **Bulgu sayısı:** S1: … · S2: … · S3: …
- **`[Canlı]` maddeleri:** doğrulandı … / 32 (+ ek X-01…X-16); denenemeyenler ve nedeni: …
- **Karar:** PASS / KOŞULLU / FAIL
- **Exit'e etkisi:** (aşağıdaki tabloya göre)

| Karar | Ölçüt | Exit'e etkisi |
|---|---|---|
| **PASS** | ≥20–30 dk serbest oynanış; kritik akışların tamamı baştan sona; S1/bloklayıcı/ölü son yok; `[Canlı]` maddeleri doğrulandı (yalnız S3/kozmetik notlar kaldı); bulgular kaydedildi. | `QA_EXIT_CRITERIA.md` 12. madde **Pass**; makine kapıları da Pass ise tur exit edebilir. |
| **KOŞULLU** | Akışlar tamamlandı, S1 yok; ancak en az bir S2 veya doğrulanamayan `[Canlı]` maddesi var. Her kalan madde için ya gerekçeli kabul/erteleme ya da fix + kısa tekrar oynanış kaydı gerekir. | 12. madde **KOŞULLU**; koşullar yazılı kapanmadan / kullanıcı kalanları açıkça kabul etmeden exit sayılmaz. |
| **FAIL** | Herhangi bir S1/bloklayıcı (çıkışsız modal, dead-end, crash/hang, kayıt kaybı), kritik akışlardan biri tamamlanamadı veya 20–30 dk'lık oturum yapılmadı. | 12. madde **Fail**; tur kapanmaz; fix ajanı düzeltir, insan kapısı yeniden yürütülür. |

**Kural:** Makine kapıları (1–11) PASS olsa bile 12. madde PASS olmadan QA turu exit sayılmaz. İnsan oturumu yapılana kadar `QA_EXIT_CHECK_rN.md` ve raporda durum **`BEKLEMEDE (kullanıcı)`** olarak izlenir. Oturumdan sonra bu dosya/notlar commit edilir veya kullanıcı notu olarak orkestratöre verilir; bulgular `SMOKE_BUGS_*`/`HCI_REVIEW_*` gibi fix ajanına dosyayla aktarılır.

---

## 5. Kısa ipuçları

- **Takıldıysan zorlama:** Ekran donduysa/çıkış bulamadıysan `Alt+F4` (veya Unity'de Play'i durdur) — hangi ekran ve son tıklama olduğunu not et, kare al. Çökme/hang ise Console'daki ilk kırmızı satırı kopyala.
- **Sık kaydet:** Plan aşamasında manuel yuvaya kaydet; test dışı ilerlemeni korumak istiyorsan autosave'e güvenmeyi bırak (yeni oyun autosave'i ezer).
- **Ekran görüntüsü:** `Win+Shift+S` ile bölge seç veya `Win+PrtScn` (kayıt: `Pictures\Screenshots`); dosya adına ekran adını yaz (örn. `20_newspaper_continue_yok.png`).
- **1280×720'yı unutma:** Değiştirdikten sonra geri dönmek için eski değeri (1920×1080 / pencereli) not et.
- **Ekranda kalan süre:** 20–30 dk'yı doldurmak için acele etme; oyunu kendi ritminde oyna, ilginç bulduğun yerde dur ve dene. Asıl amaç "oyuncu olarak takıldığın yer"i yakalamak.
- **Bulguları akış içinde yaz:** Hatırlamaya çalışma; tablodaki "Gözlemlediğin" sütununa kısa not düş, oturum sonunda `PLAYTEST_NOTES_r18.md`'ye taşı.

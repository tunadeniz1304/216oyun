# House Edge — Olay İçeriği (content/events)

Bu klasördeki iki JSON, MASTER.md'deki olay havuzunun Unity ScriptableObject'lere
aktarılacak veri hâlidir. Oyun içi metinler D-18 gereği İngilizcedir; bu README
ve JSON'lardaki `designNote` alanları tasarım notudur, oyuncuya gösterilmez.

| Dosya | İçerik | Dalga |
| --- | --- | --- |
| `instant_events.json` | 13 anlık olay (ikonlu, tek aksiyonlu) | 1 (D-06) |
| `decision_events.json` | 34 karar olayı (kartlı, 2–3 seçenekli) | 2 (D-06) |

Özel yüksek bahisli 6 oyun bu dosyalarda yoktur; D-06 gereği Dalga 3 işidir.

## Şema

### Anlık olay (`instant_events.json`, dizi)

| Alan | Anlam |
| --- | --- |
| `id` | Benzersiz, snake_case (ör. `instant_fight_starting`) |
| `nameEn`, `descriptionEn` | Oyun içi İngilizce ad ve kısa açıklama |
| `iconKey` | Sahne üzerindeki ikon anahtarı (ör. `wrench_red`, `fist`) |
| `wave` | `1` |
| `triggerConditions` | Aşağıdaki koşul şeması + `weight` ve anlık-olaya özel alanlar |
| `actionLabelEn` | İkona tıklayınca yapılan tek aksiyonun etiketi |
| `resolutionEffects` | `{action, ignored, auto}` — aksiyon alınırsa / ihmal edilirse / personel-eşya otomatik çözerse uygulanacak efektler. Çözüm yolu yoksa `null` |
| `escalation` | `{ignoreSeconds, escalatesAfterNights, escalatesToDecisionId, escalatesToInstantId, noteEn}` |
| `designNote` | (varsa) MASTER'da sayı verilmeyen yer tutucuların işareti |

`resolutionEffects` sarmalayıcıları ayrıca şunlara izin verir:
`repairCostPercentOfItemPrice` (makine tamiri, MASTER: fiyatın ~%20'si),
`jackpotPayoutAmount` (makinenin jackpot tutarı; değişken olduğu için düz sayı yazılmadı), `noteEn`.

### Karar olayı (`decision_events.json`, dizi)

| Alan | Anlam |
| --- | --- |
| `id` | Benzersiz, snake_case (ör. `decision_table_fight`) |
| `category` | `staff` (6) · `customer` (7) · `venue` (4) · `police` (5) · `underworld` (4) · `rival` (4) · `opportunity` (4) |
| `titleEn`, `bodyEn` | Kart başlığı ve 1980'ler liman şehri tonunda 2–4 cümlelik sahne metni ("you" hitabıyla) |
| `portraitKey` | Portre anahtarı; tekrar eden karakterler: `kara_necmi`, `commissioner_haydar`, `tefeci_riza`, `hasan_amca`. Kalanlar jenerik rol anahtarlarıdır (`dealer_generic`, `bouncer_generic` vb.) |
| `wave` | `2` |
| `conditions` | Tetiklenme koşulları (aşağıda) |
| `weight` | Havuzdan çekilme ağırlığı (yer tutucu) |
| `cooldownNights` | Aynı olayın tekrar çıkması için beklenmesi gereken gece sayısı (yer tutucu) |
| `choices[]` | Her seçim: `labelEn`, `effects`, `outcomeTextEn`; koşullu seçimlerde `requirements`; istenirse `successChance` (0–1) |
| `designNote` | (tüm olaylarda var) Hangi değerlerin MASTER'dan aynen, hangilerinin yer tutucu olduğu |

`successChance` bu sürümde kullanılmadı (bkz. Varsayımlar): pazarlık seçenekleri
zar yerine öznitelik eşiğine (`requirements.requiredAttributes`) bağlandı, çünkü
başarısız sonuç için ayrıca efekt/outcome tanımlamak gerekirdi.

### Koşullar (`conditions` / `triggerConditions`)

Her koşul nesnesi aynı anahtar kümesini taşır; eşik yoksa `null`, liste boştur,
`hasDebt: null` "fark etmez" demektir. Aralıklar kapsayıcıdır (dahili).

- Basamak: `minTier` / `maxTier` — **0 = sokak fazı**, 1–3 = mekan basamakları.
- Gece aralığı: `nightMin` / `nightMax`.
- Kaynak eşikleri: `cashMin/Max`, `reputationMin/Max`, `heatMin/Max`,
  `trustMin/Max`, `satisfactionMin/Max`, `commissionerRelationMin/Max`, `creditScoreMin/Max`.
- `hasDebt` — borç durumu (null / true / false).
- Listeler: `requiredItems`, `requiredRooms`, `requiredStaffRoles`,
  `requiredItemTypes` (somut eşya yerine tip: `machine`), `requiredFlags`, `forbiddenFlags`.
- `requiredAttributes` — öznitelik → gereken minimum değer (ör. `{"charisma": 2}`, `{"streetSmarts": 3}`).
- Seçim koşulu `requirements` aynı mantığın alt kümesidir: `requiredItems`, `requiredRooms`,
  `requiredStaffRoles`, `requiredFlags`, `requiredAttributes`, `cashMin`.

Anlık olaylara özel ek alanlar: `weight` (koşul nesnesinde), `requiredStaffRolesAbsent`
(ör. temizlikçi yoksa kirlilik), `requiredAnyOf` (OR koşulu: `{requiredItems, requiredStaffRoles,
requiredAttributes}` — örn. kamerada ya da fedai varsa hileci işaretlenir; kapı görevlisi ya da
Sokak Zekâsı ≥ 3 ise sivil polis fark edilir), `itemDurabilityMax` (arızada 30, MASTER),
`requiresCapacityFull`, `stormyNightChanceMultiplier`, `requiresRiggedItemInPlay`, `requiresHighAlcoholSales`.

### Efektler ve izinli anahtarlar

Efekt nesnesi yalnızca bu üst anahtarlara sahip olabilir:

`cash`, `cashPercent`, `reputation`, `heat`, `satisfaction`, `trust`,
`commissionerRelation`, `creditScore`, `prestige`, `flagsSet`, `flagsCleared`,
`staffEffects`, `customerEffects`, `itemEffects`, `venueEffects`, `debtEffects`,
`attributeEffects`, `rivalEffects`.

- `cash` düz $ değişimi; `cashPercent` güncel nakdin yüzdesi olarak değişim
  (baskında nakdin yarısı ve soyunda kasanın %30'u gibi MASTER yüzdelerinin düz sayıya sığmaması için eklendi).
- `trust` = müşteri güveni (D-02). `satisfaction` gece ortalamasına eklenecek değişimdir (yer tutucu).
- `commissionerRelation` ve `creditScore` D-02 gereği görünür ikincil değerlerdir.
- `flagsSet` / `flagsCleared`: `GameState` bayrakları, snake_case.
- `staffEffects[]` izinli alanlar: `role`, `morale`, `loyalty`, `skill`,
  `salaryDeltaPerNight`, `employment` (`hired`/`fired`/`left`/`retained`), `fatigueDelta`, `hiddenTrait`.
- `customerEffects[]`: `customerRef`, `archetype`, `banned`, `becomesRegular`, `vipStatus`, `debtIouAmount`.
- `itemEffects[]`: `itemKey`, `itemType`, `count`, `quality` (`cheap`/`standard`/`luxury`),
  `durabilityDelta`, `broken`, `calibrated`, `skewed`, `stolenOrigin`, `acquired`.
- `venueEffects[]`: `roomKey`, `venueKey`, `attractionDelta`, `comfortDelta`, `cleanlinessDelta`,
  `rentDeltaPerNight`, `roomClosedTonight`, `owned`, `securityDelta`.
- `debtEffects` (tek nesne): `lender` (`bank`/`loan_shark`/`jackpot_winner`), `amount`,
  `interestRatePercent`, `durationNights`. Borç ödeme seçiminde `cash` net ödemeyi,
  `debtEffects.amount` kapatılan borcu anlatır; kredi çekip ödeme seçiminde örnek tutarlar
  `designNote`'da açıklanmıştır.
- `attributeEffects`: `charisma`, `streetSmarts`, `composure`, `cheatSkill`.
- `rivalEffects[]`: `rivalKey`, `reputationDelta`, `attractionDelta`, `relationDelta`.

## MASTER'dan sapmalar

1. **D-02 çevirileri:** MASTER'daki "Vicdan" etkileri `trust`'a yazıldı (örn. masada hile
   ortaklığı, çarkı kaymış bırakma, krupiyeyi tehdit, çalıntı makine, kara para).
   "Korku" kaldırıldı: fedai müşteriyi hırpaladı olayında bağlama göre `trust -10` olarak
   modellendi (çıkan korku = müşterinin güven kaybı); polis görünürlüğü gerektiren
   yerde ayrıca `heat` kullanıldı.
2. **Cazibe:** Cazibe ana kaynak olmadığı için MASTER'ın "cazibe +" ifadeleri
   `reputation`'a çevrildi (ünlü ziyareti, jackpot borcun ödenmesi vb.), mekan cazibesi
   gereken yerde `venueEffects.attractionDelta` kullanıldı (otel anlaşması).
3. **Krupiye kasadan çekiyor:** MASTER'da 4 seçenek var (kov / zam+ sadakat / görmezden gel /
   kamera varsa delille polise ver). 3 seçenek sınırına sığmadığı için kamera-polisi
   seçeneği alınmadı; kalan üçü korundu.
4. **Gazeteci "kapı döşür":** MASTER metnindeki bu ifade anlamsız görünüyor; "show her the door"
   (nazikçe kapıdan çevirme) olarak yorumlandı.
5. **Derbi ve bayram:** MASTER bu iki maddeyi seçenek değil durum cümlesi olarak yazıyor
   ("müşteri azalır", "müşteri iki katı; personel ek ücret ister"). Bunlar seçilebilir
   ikilemlere çevrildi: derbide "sessiz geceyi kabul et / dev ekran kirala", bayramda
   "primi öde / atla". Bu gecelere özel bayrakların (`derby_night`, `holiday_night`)
   takvimin üreteceği varsayıldı.
6. **Kara Necmi'nin dersi:** MASTER "attribute +1" diyor, hangi öznitelik belirsiz.
   Sokak dersine uygun olarak `streetSmarts +1` seçildi (varsayım). Sokak fazı `minTier: 0, maxTier: 0` ile modellendi.
7. **Rulet basamağı gerilimi:** D-21 dalga listesini esas alır (rulette Dalga 1'de açık);
   MASTER olay tablosu kaymış çark karar olayını **2+** diye işaretliyor. Karar olayında
   tablodaki 2+ korundu ve eşya koşulu zaten `roulette_table` istediği için çarksız mekânda
   çıkmaz. Anlık kayma olayı eşya koşullu olduğu için tier 1'e açıldı. İthal ekibi dilerse
   karar olayının `minTier`'ını 1'e çekebilir.
8. **Anlık olaylarda tek aksiyon:** MASTER'ın alternatifleri tek etikete indirgendi:
   elektrik kesintisinde "erken kapat", kuyrukta "boş masa aç" alınmadı. Jackpot zaten
   otomatik ödenir; `actionLabelEn` ("Pay the winner") sistem aksiyonunu adlandırır.
9. **Tırmanma (K41):** Yalnızca kavga (20 sn → `decision_table_fight`), sarhoş (30 sn →
   `instant_fight_starting`), hileci şüphesi (yakalanınca → `decision_cheater_caught`) ve
   çark kayması (birkaç gece → `decision_roulette_wheel_skewed`) tırmandırılıyor.
   Jackpot kararı yalnızca kasa yetersizse açılır; diğer anlık olaylarda tırmanma `null`'dır.

## Varsayımlar

- **Sayılar:** MASTER'ın verdiği değerler aynen korundu (makine tamiri ~%20 fiyat,
  dayanıklılık 30 eşiği, sivil poliste oynarsa ısı +15, soyunda kasanın %30'u,
  baskın rüşvetinde nakdin yarısı, personel reddi sadakat −2, krupiye zammında sadakat +2,
  tefecide %30 faiz / 5 gece). Verilmeyen her tutar, ağırlık (`weight`) ve bekleme
  (`cooldownNights`) ilgili olayın `designNote` alanında yer tutucu olarak işaretlidir
  ve BALANCE kalibrasyonunda değişmelidir.
- **Eşikler:** Baskın söylentisi `heat ≥ 60`, VIP gelişi `reputation ≥ 50` (kilometre taşı #8'den),
  soygun girişimi kasa ≥ $1.000 ile modellendi; MASTER bunların eşiklerini vermiyor.
- **Anahtar sözlüğü:** Eşya/oda anahtarları (`slot_machine`, `roulette_table`, `security_camera`,
  `secret_entrance`, `front_business`, `bar`, `main_hall`, `whole_venue`) katalog
  ScriptableObject'lerinin `id`'leriyle eşleştirilmelidir. `breakable_machine`,
  `cheap_furniture_set` ve `affected_room`/`whole_venue` somut-nesne yerine şablon
  anahtarlarıdır; ithalde çalışan nesneye bağlanmalıdır.
- **Bayraklar:** `GameState` bayraklarıyla aynı sözlük kullanılmalıdır. Sistemin
  üretmesi gereken tetik bayrakları: `fight_escalated`, `cheater_caught_pending_decision`,
  `roulette_drift_uncalibrated`, `debt_overdue`, `derby_night`, `holiday_night`.
  `technician_parts_funded` ve `rigged_tables_paused_tonight` gibi bayrakların süresi
  EventManager'da tanımlanmalıdır (MASTER: teknisyen parçasında "bu hafta arızalar yarıya iner").
- **Baskın olayı:** Isı 100'e ulaşıp hiçbir seçeneğin koşulu sağlanmazsa oyun biter
  (MASTER başarısızlık kuralı); bu yüzden `weight: 0` ile havuzdan çekilmez, doğrudan tetiklenir.
- **Şiddet ve sorumluluk:** Hiçbir metinde şiddet gösterilmez; fedai/çete/tefeci sahneleri
  kapıda durma ve geri adım atma olarak yazıldı. Hasan Amca saygıyla yazıldı;
  bağımlılık mizah konusu yapılmadı (MASTER sorumluluk notu).
- **Kredi notu:** Yalnızca banker ilişkili seçimlerde kullanıldı (borçla jackpot ödeme,
  vergi cezası/defter düzeltme, binayı satın alma teklifi, gecikmiş borcu ödeme).

## Doğrulama

İthal öncesi Python ile şema kontrolü yapıldı (bu klasörde betik tutulmuyor):
13 + 34 adet, tüm id'ler benzersiz ve iki dosya arasında çakışmasız, kategori dağılımı
6/7/4/5/4/4/4, her `bodyEn` 2–4 cümle, seçim sayısı 2–3, efekt ve koşul anahtarlarının
tamamı yukarıdaki izinli listelerde, tırmanma hedefleri mevcut id'lere işaret ediyor,
eski Vicdan/Korku anahtarları hiçbir yerde geçmiyor.

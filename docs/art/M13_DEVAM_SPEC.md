# M13 devam — Aşama 0 spesifikasyonu (HE-32, #204)

> **Durum:** taslak, proje sahibi onayı bekliyor. Kod, sahne ve asset değişmedi.
>
> **Kapsam:** `docs/MODULES.md` M13 "Kabul kriteri — M13 devam" (a)–(f) için ölçülü kurallar ve iş paketleri. Ölçü kaynağı `docs/art/VISUAL_TARGET.md` §2–§3. Kod paketleri (#205 ve #227'nin alt işleri) bu dosyaya dayanır; çelişki olursa bu dosya geçerlidir.
>
> **Dil:** wu = dünya birimi (1 hücre = 1,0 × 0,5 wu = 128 × 64 px, PPU 128). "Sol duvar" hücrenin x tarafındaki kenarı (y boyunca uzanır), "sağ duvar" y tarafındaki kenarıdır (x boyunca uzanır).

## 0. Onay bekleyen kararlar

Her satırda öneri yazılıdır. İtiraz yoksa öneri geçerli olur.

| # | Karar | Öneri | Gerekçe |
| --- | --- | --- | --- |
| K1 | Kapı taşınabilir mi? | **Hayır.** Yerini kod seçer. | Müşteri rotası kapıya bağlı; eşya kapıyı kapatırsa kod zaten başka hücreye geçiriyor (`ResolveEntrance`). |
| K2 | Pencere taşınabilir mi? | **Evet.** Pencere bir duvar nesnesidir. | İnsan kapısı "duvara tablo/pencere yerleştirme" istiyor; rotayı etkilemez. |
| K3 | Stil oda başına mı, mekân başına mı? | **Mekân başına tek stil.** | Kayıt alanı hazır (`SurfaceStyleId`). Arka duvar odalar boyunca kesintisiz sürüyor; oda başına stil duvarda renk dikişi yapar. |
| K4 | Taşınmada stil sıfırlanır mı? | **Evet.** Yeni mekân kendi basamağının varsayılanıyla başlar. | Yeni mekân yeni kayıttır; eski mekânın stili kendi kaydında kalır. |
| K5 | Stil ile tema seti (`ThemeKind`) ilişkisi | **Bağımsız.** Stil yalnız görünümdür, hiçbir değeri değiştirmez. | Set bonusu dekor eşyası sayısına bağlı; ikisini bağlamak dengeyi yeniden açar. |
| K6 | Stil ne zaman açılır, ücreti var mı? | "Boya ve tabela" tadilatı ($200) yapılınca açılır; sonra değiştirmek **ücretsiz**. | Tadilata görünür bir ödül verir, yeni denge kalemi eklemez. |
| K7 | Stil sayısı | Mevcut 3 stil + 3. basamak için 1 yeni stil (`crimson_gold`, §4.2). | 3. basamağın lüks tonu mevcut üçünde yok. |
| K8 | Mekân arka planı (`VenueBackgroundView`) | Kit çizilirken **tek düz renk `#1C2A3B`**; tema ve basamak görselleri kullanılmaz. | Duvar ve zemin artık kitten geliyor; resimli arka plan ikinci bir oda gibi görünür ve kontrastı bozar. |
| K9 | `rom_stage_curtain_a` isteği | **Kapatılsın.** | Sahne odasının hiçbir basamakta tam boy duvarı yok (§1.2), perde asılacak yer yok. `itm_stage_podium_decor_a` kadife perdeyi zaten içeriyor. |
| K10 | `rom_wall_glass_t2_a`, `rom_wall_glass_t3_a` istekleri | **Kapatılsın.** Yerini kitteki camlı kapı alır (§1.5). | Aynı işi basamak başına ayrı görsel olmadan yapar. |
| K11 | Odanın önünde duvar olsun mu? | **Seçim proje sahibinin; varsayılan A.** A: önde 0,50 wu alçak duvar. B: önü tamamen açık. Karşılaştırma §1.9'da. | MODULES (a) ve D-30 Ek 10 (g) bugün A'yı yazıyor. Ton referanslarından Car Town, Baking Life ve Cafe World ise B gibi. Kod ikisini tek bayrakla destekler, karar oynarken verilebilir. |
| K12 | Kopuk oda satın alma | Oda satın almak için sahip olunan bir odaya **en az 2 hücre bitişik** olmak şart olsun (M04). | Oda sınırı içindeki olası durumların 2. basamakta 23/57'sinde, 3. basamakta 130/256'sında ana salona bağlanmayan oda kalıyor; müşteri oraya gidemez. 1. basamakta sorun yok. |

## 1. (a) Tüm odalar aynı kitle

### 1.1 Duvar türleri

| Tür | Yükseklik (kapak dahil) | Yüz + kapak | Nerede |
| --- | --- | --- | --- |
| Tam | 1,15 wu = 147 px | 133 + 14 px | Mekânın en arka iki hattı |
| Alçak | 0,50 wu = 64 px | 50 + 14 px | Odalar arası bölme ve ön kenarlar |

Kalınlık ikisinde de 14 px (0,21875 hücre). Alçak duvarda lambri yoktur: süpürgelik 7 px, üstü düz yüz rengi, kapak.

### 1.2 Hangi kenar tam, hangisi alçak

1. Bir odanın sol ya da sağ arka kenarı **bütün olarak** tek türdür; kenar ortasında yükseklik değişmez.
2. Kenar, arkasındaki şu hücrelerden herhangi biri bir oda yuvasıysa **alçak**, hiçbiri değilse **tam**dır. Sol kenarda (x, y) hücresi için: (−1, 0), (−1, −1), (−2, −1), (−2, −2), (−3, −2). Sağ kenarda x ile y yer değiştirir. Bu liste 147 px duvarın zeminini en az %30 kapattığı hücrelerdir.
3. Denetim **satın alınmamış yuvalar dahil** basamağın tüm yerleşimiyle yapılır. Böylece oda satın almak hiçbir duvarın yüksekliğini değiştirmez ve tam duvara asılan nesne boşta kalmaz.
4. Ön kenarda, bitişikte sahip olunan oda yoksa alçak duvar çizilir (yalnız K11-A; K11-B'de hiçbir şey çizilmez). Sahip olunan oda varsa o kenar bölmedir ve **öndeki oda** çizer. Ortak kenarda her zaman tek duvar vardır.
5. Satın alınmamış odaların zemini ve duvarı çizilmez.

Üç basamakta sonuç: **tam duvar yalnız x = 0 ve y = 0 hatlarındadır.**

| Basamak | Sol kenarı tam olan odalar | Sağ kenarı tam olan odalar |
| --- | --- | --- |
| 1 | Ana salon | Ana salon, bar |
| 2 | Ana salon, bar, VIP | Ana salon, slot salonu, paravan |
| 3 | Ana salon, VIP, bar, paravan | Ana salon, slot salonu |

### 1.3 Duvarın yeri

Her duvar, ait olduğu kenar çizgisinin **arkasında** durur: sol duvar [x − 0,21875, x], sağ duvar [y − 0,21875, y] aralığını kaplar. Bölme ve ön duvar aynı kuralı kullanır. Bu yüzden oda satın alınınca ön duvar yerinden oynamadan bölmeye dönüşür, yalnız geçiş açılır.

### 1.4 Köşe, uç ve geçiş

- **Uç parçası:** Sol duvarın son hücresinden sonra aynı hatta duvar sürmüyorsa ve uç yüzü sağ yönlü bir duvarla kapanmıyorsa konur. Formül: sol duvar (x, y) için `sol(x, y+1)` ve `sağ(x−1, y+1)` ikisi de yoksa. Sağ duvar (x, y) için `sağ(x+1, y)` ve `sol(x+1, y−1)` ikisi de yoksa. Ucun görünmeyen (arka) tarafına parça konmaz.
- **Alçak iç köşe:** (x, y) noktasında alçak sol ve alçak sağ duvar başlıyor, `sol(x, y−1)` ve `sağ(x−1, y)` yoksa konur. K11-A'da yalnız bazı kısmi sahiplik durumlarında gerekir: 2. basamakta (18, 4), 3. basamakta (6, 14) ve (11, 14). Çoğu kopuk odadır; K12 onaylansa da 3. basamakta (6, 14) için gerekir. K11-B'de ek yerlerde de çıkar.
- **Geçiş:** Ortak kenarı en az **2 hücre** olan her sahip olunan oda çifti arasında **1 hücrelik** boşluk vardır. Yeri ortak kenarın ortasıdır: `başlangıç + uzunluk / 2` (tam sayı bölme).
- Geçiş hücresinin iki yanından biri eşyayla doluysa ortak kenarda iki yanı da boş olan en yakın hücre seçilir; eşitlikte küçük indeks. Hiçbiri uygun değilse yer değişmez.
- Müşteri ve personel oda değiştirirken **yalnız geçiş hücresinden** geçer. Geçişin yeri çizim imzasına yazılır.
- Kolon yoktur.

Oda sınırıyla (3 / 6 / 9) en çok geçiş sayısı: 1. basamak 3, 2. basamak 8, 3. basamak 14.

### 1.5 Ana kapı, camlı kapı ve oda kapıları

| Yer | Parça |
| --- | --- |
| Ana salon girişi, 1. basamak | 1 hücrelik kapı boşluğu (#200/#201) |
| Ana salon girişi, 2. ve 3. basamak | 2 hücrelik kapı boşluğu + **camlı çift kapı**. Kapı hücresi `c` ise (c−1, c); c−1 aynı duvarda değilse (c, c+1). |
| VIP oda geçişi | 2 hücrelik geçiş + camlı çift kapı, alçak duvarın üstünden yükselir |
| Kasa odası ve gizli giriş | Oda sırası (§1.7) en düşük komşuya açılan geçişe 1 hücrelik çerçeve: kasada çelik, gizli girişte kitaplık rengi |
| Diğer odalar | Yalnız geçiş boşluğu |

Eski yolun ana salon dışındaki odalara çizdiği dış kapılar kalkar; mekânın tek dış kapısı ana giriştir. Kapı açıklığı 0,92 wu = 118 px, üstünde 0,23 wu lento (15 px yüz + 14 px kapak).

### 1.6 Yeni kit parçaları

| Parça | Tuval (px) | Pivot (sol üstten px) | Pivotun hücre merkezine ofseti (wu) |
| --- | --- | --- | --- |
| `low_left_seg` | 92 × 89 | 46, 73 | −0,25, +0,125 |
| `low_right_seg` | 92 × 89 | 46, 73 | +0,25, +0,125 |
| `low_left_end` | 14 × 57 | 14, 57 | −0,5, 0 |
| `low_right_end` | 14 × 57 | 0, 57 | +0,5, 0 |
| `low_corner` | 28 × 64 | 14, 64 | 0, +0,25 |
| `wall_left_door2`, `wall_right_door2` | 156 × 204 | 78, 172 | İki hücrenin duvar tabanının ortası |
| `glass_door_left`, `glass_door_right` | 128 × 182 | 64, 150 | Aynı nokta |
| `gap_frame_left`, `gap_frame_right` (çelik, kitaplık) | 64 × 150 | 32, 134 | Tek hücrenin duvar tabanının ortası |

İlk 7 parça stil başınadır (3 stil × 7 = **21 PNG**). Camlı kapı ve çerçeveler stilden bağımsızdır (**6 PNG**, ortak klasör); her stil setinde aynı PNG'lere bağlanır. Sol ve sağ ayrı üretilir, flipX yok. Alfa ikilidir; tek istisna camdır (alfa 0,45). Mevcut 18 PNG bayt bayt aynı kalır.

**#205 için beklenen parça sayıları, K11-A** (kapı hücresi (5, 0) `wall_right` sayılmaz):

| Sahip olunan | Zemin | Tam sol | Tam sağ | Kapı | Tam uç (sol + sağ) | İç köşe | Alçak sol | Alçak sağ | Alçak uç (sol + sağ) | Toplam |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| T1: ana salon | 100 | 10 | 9 | 1 | 1 + 1 | 1 | 10 | 10 | 0 + 0 | 143 |
| **T1: ana salon + bar** | 130 | 10 | 15 | 1 | 1 + 1 | 1 | 14 | 16 | 1 + 0 | **190** |
| T1: dört oda | 166 | 10 | 15 | 1 | 1 + 1 | 1 | 25 | 23 | 3 + 2 | 248 |
| T2: ana salon + bar (başlangıç) | 130 | 15 | 9 | 1 | 1 + 1 | 1 | 15 | 15 | 0 + 1 | 189 |
| T2: sekiz oda | 307 | 21 | 22 | 1 | 1 + 1 | 1 | 40 | 43 | 6 + 6 | 449 |
| T3: dokuz oda | 355 | 25 | 17 | 1 | 1 + 1 | 1 | 45 | 49 | 7 + 9 | 511 |

Basamakların oda sınırı 3 / 6 / 9'dur; T1 dört oda ve T2 sekiz oda satırları oyunda oluşmaz, planlayıcının üst sınır testidir. Tabloda her geçiş ve kapı 1 hücreliktir (P1 kapsamı). VIP geçişi P6'da 2 hücreye çıkınca T2 ve T3 sayıları yeniden sabitlenir.

T1 ana salon + bar ayrıntısı: bölme x = 10, y = 0, 1, 3, 4; geçiş (10, 2); alçak uç (10, 1). Ön duvarlar: x = 10, y = 5–9 · x = 16, y = 0–4 · y = 10, x = 0–9 · y = 5, x = 10–15. Tam sağ uç (15, 0), tam sol uç (0, 9).

### 1.7 Çizim sırası

Mevcut sıra (`10 × (x + y) − 6`) tek odada doğrudur ama bölme duvarında yanlıştır: 2 hücre derin bir masa, önündeki alçak duvarın üstüne çizilir. Çözüm, her odaya kendi sıra bandını vermektir.

- `OdaTabanı = 210 × oda sırası`. Ana salonun sırası her basamakta 0'dır, yani **ana salondaki eşya ve kişi sıraları değişmez.**
- `sıra = −1000 + OdaTabanı + yerel pay`

| Çizilen | Yerel pay |
| --- | --- |
| Arka kenar, tam: sol / sağ ve kapı segmenti | −20 / −19 |
| Arka kenar, alçak (bölme): sağ / sol | −20 / −19 |
| Arka kenar uç parçaları / köşe parçaları | −18 / −17 |
| Camlı kapı ve geçiş çerçevesi | −15 |
| Duvar nesnesi: alçak / orta / yüksek slot | −12 / −11 / −10 |
| Eşya | `10 × (yerel x + yerel y) + DiagonalTieBreak` (bugünkü formül, oda içi koordinatla) |
| Kişi, balon | Bugünkü ofsetler (kişi −2…+3, balon +6) |
| Ön kenar (alçak): sağ / sol / uç | 187 / 188 / 189 |

- Alçak duvarda sol, sağın **üstünde** çizilir; tersi olursa dış köşede 2 px'lik çıkıntı görünür.
- Zemin sırası değişmez (`FloorOrder + x + y`).
- En büyük değer −1000 + 210 × 8 + 189 = **869**, arayüz tabanının (1000) altındadır.
- Yürüyen kişinin bandı, ayağının bastığı hücrenin odasıdır; geçiş çizgisinde değişir.

Oda sıraları (satın almadan bağımsız, basamak başına sabit):

| Basamak | 0 → 8 |
| --- | --- |
| 1 | Ana salon, bar, paravan, tuvalet |
| 2 | Ana salon, slot, bar, VIP, gizli giriş, paravan, kasa, tuvalet |
| 3 | Ana salon, slot, VIP, tuvalet, bar, sahne, kasa, paravan, gizli giriş |

Yerleşim değişirse sıra yeniden hesaplanır: A odası, B'yi ayıran çizginin arka tarafındaysa A önce gelir; bağımsız odalarda küçük `GridX + GridY`, eşitse yerleşim tablosunda önce yazılan önce gelir.

### 1.8 Kamera

`VenueGridKitScene.ComputeFraming(tier, sahip olunan odalar, …)` olduğu gibi kullanılır. 1920 × 1080, panel kapalı, bugünkü kodla ölçülen değerler:

| Durum | Ortho | 1 hücre genişliği |
| --- | --- | --- |
| Yalnız ana salon | 4,00 | 135 px |
| T1 ana salon + bar | 5,14 | 105 px |
| T1 üç oda | 4,38–5,52 | 98–123 px |
| T2 başlangıç (ana salon + bar) | 4,95 | 109 px |
| T2 altı oda | 6,47–8,56 | 63–83 px |
| T3 dokuz oda | 8,37 | 65 px |

2. ve 3. basamak tam açıldığında oda, tek salona göre yarı boyda görünür. Yakınlaştırma bu modülün işi değildir; QA'da okunabilirlik ayrıca not edilir.

### 1.9 Ön kenar: iki seçenek (K11)

| | A: alçak ön duvar | B: önü açık |
| --- | --- | --- |
| Görünüm | Oda kapalı bir kutu gibi okunur, hedef konsepte yakın | Yalnız iki arka duvar; Car Town, Baking Life ve Cafe World düzeni |
| Ön sıradaki eşya | Arkasındaki hücrenin zemininin %69'u, hücre ortasında duran kişinin alttan 0,25 wu'su kapanır | Tamamı görünür |
| Bölme duvarları | 0,50 wu | 0,50 wu (değişmez) |
| Oda satın alınca | Ön duvar bölmeye dönüşür | Bölme yeni eklenir |
| Yeni kit parçası | §1.6 | Aynı parçalar |
| Karar belgeleri | Uyumlu | MODULES M13 devam (a) "ön alçak kesit duvar" ifadesi değişmeli |

Seçim tek bayraktır: `VenueGridKitPlanner.DrawFrontWalls` (varsayılan `true`). B'de geçiş, uç ve köşe kuralları (§1.4) ve çizim sırası (§1.7) aynen geçerlidir; ön duvar olmadığı için bazı bölme uçları açıkta kalır ve daha çok uç parçası gerekir.

**B için beklenen sayılar** (zemin, tam duvar, kapı, tam uç ve iç köşe §1.6 ile aynı):

| Sahip olunan | Alçak sol | Alçak sağ | Alçak uç (sol + sağ) | Alçak iç köşe | Toplam |
| --- | --- | --- | --- | --- | --- |
| T1: ana salon | 0 | 0 | 0 + 0 | 0 | 123 |
| T1: ana salon + bar | 4 | 0 | 2 + 0 | 0 | 165 |
| T1: dört oda | 11 | 7 | 4 + 4 | 1 | 222 |
| T2: ana salon + bar | 0 | 5 | 0 + 2 | 0 | 165 |
| T2: sekiz oda | 19 | 20 | 9 + 9 | 0 | 411 |
| T3: dokuz oda | 20 | 31 | 9 + 12 | 0 | 473 |

A seçilir ama oynarken duvar yüksek gelirse yalnız alçak duvar yüksekliği (0,50 wu) düşürülür; başka kural değişmez.

## 2. (b) Duvar nesneleri

### 2.1 Adres ve slotlar

Bir duvar nesnesi **oda + yüz (sol/sağ) + hücre + slot maskesi** ile adreslenir.

| Slot | Maske | Zeminden yükseklik (px) | Merkez | En büyük nesne yüksekliği |
| --- | --- | --- | --- | --- |
| Alçak | 1 | 26–46 | 0,28 wu | 0,16 wu |
| Orta | 2 | 54–99 | 0,60 wu | 0,35 wu |
| Yüksek | 4 | 100–130 | 0,90 wu | 0,24 wu |
| Orta + yüksek (pencere) | 6 | 54–130 | 0,72 wu | 0,59 wu |

Aralıklar çakışmaz; aynı hücrede üç slot aynı anda dolu olabilir. Nesne genişliği hücre başına en çok 0,90 hücredir.

- **Konum:** sol yüz = hücre merkezi + (−0,25, +0,125 + z). Sağ yüz = hücre merkezi + (+0,25, +0,125 + z). Sprite pivotu nesnenin ortasıdır.
- **İmleçten hücreye** (oda kökünün üst köşesine göre x, y): sol yüzde `s = −2x`, sağ yüzde `s = 2x`; hücre = ⌊s⌋, `z = y + 0,25 × s`. Slot, z'ye en yakın merkezdir.
- **Döndürme** nesneyi sol yüzle sağ yüz arasında geçirir. Sağ yüz sprite'ı solun aynasıdır (flipX); üzerinde yazı olan nesnenin sağ yüzü ayrı çizilir.

### 2.2 Yerleştirme kuralı

Aşağıdakilerden biri doğruysa yerleştirme reddedilir:

| Durum | `ReasonCode` |
| --- | --- |
| Duvar tam boy değil (alçak ya da ön kenar) | `wall_required` |
| Hücre odanın o kenarında değil | `out_of_bounds` |
| Hücrelerden biri kapı ya da kapı boşluğu | `blocked_by_door` |
| Aynı yüz ve hücrede `maske & mevcut maske ≠ 0` | `wall_slot_taken` |
| Zemin nesnesi duvara ya da duvar nesnesi zemine konuyor | `wrong_surface` |

Basamak kilidi ve elektrik kuralları aynen geçerlidir. Duvar nesnesi **zemin hücresi kaplamaz** ve rotayı kapatmaz. Ana kapı yer değiştirip dolu bir hücreye gelirse kapı o hücreyi atlar.

### 2.3 Nesne listesi

| Nesne | Maske | Genişlik (hücre) | Durum |
| --- | --- | --- | --- |
| Tablo (`painting`) | 2 | 1 | Katalogda var, bugün zemin eşyası |
| Neon tabela (`neon_sign`) | 4 | 1 | Katalogda var, bugün zemin eşyası |
| Güvenlik kamerası (`security_camera`) | 4 | 1 | Katalogda var, bugün zemin eşyası |
| Pencere | 6 | 1 | Yeni; `rom_window_boarded_a` yerine |
| Duvar lambası (aplik) | 2 | 1 | Yeni |
| Duvar saati | 4 | 1 | Yeni |
| Raf | 2 | 1 | Yeni |
| Menü tahtası | 2 | 1 | Yeni |

Mevcut üç nesnenin fiyat ve etkisi değişmez. Yeni beş nesnenin değerleri M04/M05'te belirlenir; bu modülde etkisiz (0) eklenir. Üçünün yeni sol yüz görseli gerekir; şablon: `docs/art/templates/angle_wall_left.png`.

### 2.4 Kayıt

`ItemPlacementState`'e iki alan eklenir. Şema sürümü v3 kalır; alan yoksa 0 okunur.

| Alan | Değer |
| --- | --- |
| `WallSlotMask` (int) | 0 = zemin nesnesi; 1, 2, 4, 6 = duvar nesnesi |
| `WallSide` (int) | 0 = sol, 1 = sağ (`WallSlotMask = 0` ise anlamsız) |

`GridX`/`GridY` oda içi hücredir: sol yüzde (0, k), sağ yüzde (k, 0). `WidthCells` duvar boyunca uzunluk, `HeightCells` 1'dir.

**Eski kayıtlar:** Zeminde duran tablo, neon ve kamera açılışta bir kez duvara taşınır. Aday, aynı odanın tam duvarındaki en yakın boş hücredir; eşitlikte sol yüz, sonra küçük indeks. Odada tam duvar ya da boş yer yoksa nesne **zeminde kalır** ve eskisi gibi çizilir. Para iadesi ya da silme yoktur.

## 3. (c) Harap, sade, sağlam

Durum, parçanın çalışma anındaki rengiyle (`SpriteRenderer.color`) verilir; **ek PNG üretilmez.**

| Durum | Çarpan (R, G, B) | Ne zaman |
| --- | --- | --- |
| 0 Hasarlı | 0,84, 0,80, 0,74 | Yalnız M15 ilk giriş sahnesinin "öncesi" karesi |
| 1 Sade | 0,93, 0,91, 0,88 | 1. ve 2. basamakta sahneden sonraki başlangıç |
| 2 Sağlam | 1, 1, 1 | İlgili tadilat bitince; 3. basamakta baştan |

- **Duvar durumu** `wall_repair`, **zemin durumu** `flooring` tadilatına bağlıdır. Elektrik ve su duvar rengini değiştirmez (bugün `RoomTileSet.RenovationLevel` hepsini sayıyor).
- "Boya ve tabela" rengi değil, stil seçimini açar (K6).
- Durum oda başınadır; tadilat mekân düzeyinde yapılmışsa tüm odalara uygulanır. Bölme duvarı öndeki odanın durumunu alır.
- Kapı, cam ve duvar nesneleri boyanmaz.

## 4. (d) Stil seçimi

### 4.1 Kayıt ve çözüm

- Alan: `VenueInstanceState.SurfaceStyleId` (var). Oda alanı eklenmez.
- Boş ya da bilinmeyen kimlik **basamak varsayılanına** düşer: 1 → `warm_wood`, 2 → `dark_slate`, 3 → `crimson_gold` (K7 onaylanmazsa `mint_teal`). Bilinmeyen kimlik kayıtta silinmez.
- Mevcut 1. basamak kayıtlarının görünümü değişmez.
- Stil uygulamak para, puan ya da mekân değeri değiştirmez.

### 4.2 Stil içeriği ve kontrast kuralı

Yeni stil eklemek, kit betiğindeki `SKINS` sözlüğüne bir satırdır. Kural: `#1C2A3B` arka planına karşı **sade ve sağlam** durumda zemin en az **2,5 : 1**, sol duvar yüzü en az **1,7 : 1**.

| Stil | Zemin (sade / sağlam) | Sol duvar yüzü (sade / sağlam) |
| --- | --- | --- |
| `warm_wood` | 5,10 / 6,04 | 5,52 / 6,59 |
| `dark_slate` | 3,00 / 3,51 | 2,10 / 2,41 |
| `mint_teal` | 9,31 / 11,31 | 5,21 / 6,27 |
| `crimson_gold` (öneri) | 2,65 / 3,04 | 2,23 / 2,55 |

`crimson_gold`: floor `#B0566A`, cap `#EAD9B0`, face `#8C6A86`, lambri `#5C2A35`, rail `#C9A24D`, skirting `#2E161C`, end `#A88AA0`, outline `#29202B`.

### 4.3 Arayüz

- Yer: Plan panelinin tadilat sekmesi. "Boya ve tabela" yapılmadıysa kilitli görünür ve nedenini yazar.
- Stil başına bir kart: zemin + sol duvar + sağ duvar önizlemesi, ad, seçili işareti.
- Karta tıklayınca oda hemen önizlenir. **Apply** kayda yazar; **Cancel** ya da panelin kapanması eski stile döner.
- Klavye/gamepad odağı ve kart görünümü M14 kurallarına uyar. Kod M14 ilkeleri onaylanınca başlar.

## 5. (e) Eski parçaların kaldırılması

Koşul: üç basamakta her oda kitle çiziliyor ve QA turu geçti. Sonra şunlar kalkar:

- 28 `rom_*` PNG'si ve `.meta`'ları, `RoomTileSet.cs`, `VenueWallMetrics.cs`, `Room` SO'sundaki 11 sprite alanı.
- `VenueRoomRenderer` eski çizim yolu ve `useGridKit` bayrağı; `VenueLayoutDefaults.WallHeightWorld` (1,9). Duvar yüksekliğinin tek kaynağı `VenueGridKitMetrics.WallHeightWu` olur.
- `VenueBackgroundView`'in mekân görselleri (K8 onaylanırsa).

**`FullGridUnlocked`:** Yalnız yazılıyor, hiçbir yerde okunmuyor. Alan eski kayıtlar için durur, yeni kod kullanmaz. Onu veren kilometre taşı ödülü M09'da yeniden tanımlanır.

**Karakter ölçeği:** Bu modülde karar verilmez; #195 (`VenueWorldScale` 0,85) sonucu geçerlidir. Duvar, slot ve geçiş ölçüleri dünya ölçeğinden bağımsızdır.

**Diorama kenarı** (VISUAL_TARGET §3 #7) isteğe bağlı kozmetiktir, M13 devam'a alınmadı.

## 6. (f) Yeşil kalacak testler

`VenueGridKitPlannerTests`, `VenueGridKitSceneTests`, `GridKitAssetContractTests`, `VenueDepthSortingTests`, `VenueWallPlanTests`, `VenueLayoutMathTests`, `VenueWorldScaleTests`, `SurfaceStyleRecordTests`, `StaleGeneratedAssetGuardTests`, `SaveFileStoreTests` ve `test_build_grid_kit.py`. Mevcut `Plan(room)` ve `PieceOrder` korunur; çok oda yeni işlevlerle eklenir.

**Dikkat, sessiz bozulma riski:** `VenueGridKitScene.SpritesReady` ve `SurfaceStyleSet.MissingParts` parça enum'undaki **tüm** değerleri dolaşıyor. Enum'a tür eklenip görseli henüz yoksa kit 1. basamakta da kapanır ve oyun hata vermeden eski çizime döner. Bu yüzden ilk pakette iki denetim de sabit bir "gerekli türler" listesine bağlanır; yeni türler listeye görselleriyle birlikte girer.

## 7. İş paketleri

Paket başına en çok 5 dosya, tek kabul kriteri. Kod işleri #226 (M11a insan kapısı) sonrası başlar. H = hafif (Unity gerekmez), U = Unity gerekir, K = `scene-lock`.

| Paket | İş | Dosyalar | Kabul kriteri | Bekler | Tür |
| --- | --- | --- | --- | --- | --- |
| P1 (#205) | Çok oda planlayıcısı + gerekli türler listesi | `VenueGridKitPlanner.cs`, `VenueGridKitMetrics.cs`, `VenueGridKitScene.cs`, `SurfaceStyleSet.cs`, `VenueGridKitPlannerTests.cs` | `PlanVenue` §1.6 (A) ve §1.9 (B) tablolarındaki sayıları verir | #201 | H |
| P2 | Oda sırası ve bandı (saf) | `VenueRoomOrder.cs` (yeni), `VenueRoomOrderTests.cs` (yeni) | Her basamak ve sahiplik durumunda: arka odanın her payı < öndeki odanın duvarı < öndeki odanın eşyası | — | H |
| P3 | Kit: alçak parçalar + 2 hücrelik kapı segmenti | `build_grid_kit.py`, `test_build_grid_kit.py`, `write_unity_assets.py`, `Art/GridKit/<stil>/` (21 PNG), `pivots.json` | Ölçü ve pivotlar §1.6'ya eşit, eski 18 PNG bayt bayt aynı | #200 | H, K |
| P4 | Kit: camlı kapı + geçiş çerçeveleri + `crimson_gold` | P3'teki üç betik, `Art/GridKit/` (yeni PNG'ler), `pivots.json` | 6 ortak PNG ve 4. stilin tüm parçaları sözleşmeye eşit | P3, K7 | H, K |
| P5 | Stil setlerine yeni parçalar | `SurfaceStyleSet.cs`, `SurfaceStyleAssetGenerator.cs`, `GridKitAssetContractTests.cs`, `ScriptableObjects/SurfaceStyles/` | Mevcut üç stil setinde eksik parça yok | P1, P4 | U, K |
| P6 | Renderer'ın üç basamağa bağlanması | `VenueRoomRenderer.cs`, `VenueGridKitRenderer.cs`, `VenueGridKitScene.cs`, `VenuePlacementSync.cs`, `VenueGridKitSceneTests.cs` | Üç basamakta sahip olunan odalar kitle çizilir, eski yol hiç çalışmaz | P2, P5 | U |
| P7 | Geçişten yürüme + kişi sırası | `VenueCrowdPlanner.cs`, `VenueCrowdController.cs`, `VenueDecorPlanner.cs`, `CustomerView.cs`, `VenuePassageTests.cs` (yeni) | Hiçbir rota geçiş hücresi dışında oda değiştirmez | P6 (aynı Unity turunda birleşir) | U |
| P8 | Duvar slotu kuralları (saf) | `VenueState.cs`, `VenueWallSlots.cs` (yeni), `BuildOccupancyMap.cs`, `GridValidator.cs`, `VenueWallSlotTests.cs` (yeni) | §2.2'deki beş ret durumunun her biri test edilir | P1 | H |
| P9 | Katalog: duvar nesneleri | `Item.cs`, `ContentDefinitions.cs`, `ItemCatalogDefaults.cs`, `ContentAssetGenerator.cs`, `WallItemCatalogTests.cs` (yeni) | §2.3'teki sekiz nesne doğru maskeyle katalogda | P8 | U, K |
| P10 | Duvara yerleştirme arayüzü | `PlacementModeController.cs`, `ItemPlacementView.cs`, `VenuePlacementSync.cs`, `VenueCrowdPlanner.cs`, `WallPlacementUiTests.cs` (yeni) | Tablo sol duvara konur, taşınır, sağa döner ve kayıttan aynı yerde açılır | P7, P9 | U |
| P11 | Eski kayıttaki duvar nesneleri | `WallPlacementUpgrade.cs` (yeni), `GameStateValidator.cs`, `WallPlacementUpgradeTests.cs` (yeni) | Eski kayıtta tablo duvara geçer; yer yoksa zeminde kalır, eşya sayısı değişmez | P10 | H |
| P12 | Yüzey durumu | `VenueSurfaceState.cs` (yeni), `VenueGridKitRenderer.cs`, `VenueRoomRenderer.cs`, `VenueSurfaceStateTests.cs` (yeni) | `wall_repair` yalnız duvarı, `flooring` yalnız zemini 2'ye çıkarır | P6 | U |
| P13 | Stil servisi + 4. stilin kaydı | `VenueSurfaceStyles.cs`, `SurfaceStyleService.cs` (yeni), `SurfaceStyleServiceTests.cs` (yeni), `VenueSurfaceStyleTests.cs`, `SurfaceStyles/crimson_gold.asset` | Boya yoksa seçim reddedilir; varsa dört stilden biri kayda yazılır, para aynı kalır | P5, K4–K7 | U, K |
| P14 | Stil seçimi arayüzü | `PlanPanelController.cs`, `SurfaceStylePicker.cs` (yeni), `SceneBuilder.Build.cs`, `SurfaceStylePickerTests.cs` (yeni), üretilen prefab | Aynı odada iki stil seçilir, kayıttan geri yüklenir | P6, P13, M14 ilkeleri | U, K |
| P15 | Arka plan | `VenueBackgroundView.cs`, `VenueBackgroundKeys.cs`, `ThemeWallBackgroundTests.cs` | Kit çizilirken arka plan `#1C2A3B` | P6, K8 | U |
| P16 | Unity turu + QA (yalnız bulgu) | `docs/qa/M13_DEVAM_QA_r1.md` | 3 basamak × 2 stil karesi, duvar nesnesi ve geçiş karesi, log | P7, P10–P12, P14, P15 | U |
| P17 | Temizlik 1: testleri `rom_*`'dan ayır | `VenueLayoutMathTests.cs`, `Fix16ReportRankingTierTests.cs`, `ItemSpriteCatalogTests.cs`, `Fix18VenueGeometryTests.cs`, `P13ArtIntegrationTests.cs` | Testlerde `RoomTileSet`, `VenueWallMetrics` ve `rom_` geçmez | P16 | H |
| P18 | Temizlik 2: veri ve üretici | `Room.cs`, `ContentAssetGenerator.cs`, `SceneBuilder.Venue.cs`, üretilen `Rooms/` SO'ları ve sahne | Üretici `rom_*` yüklemez, Rebuild ×2 = 0 fark | P17 | U, K |
| P19 | Temizlik 3: eski çizim yolu | `VenueRoomRenderer.cs`, `VenueLayoutDefaults.cs`, `RoomTileSet.cs` (sil), `VenueWallMetrics.cs` (sil), `Art/Generated/Items/rom_*` (sil) | Repoda `rom_` araması yalnız dokümanda sonuç verir | P18 | U, K |

Son adım, M13 devam insan kapısıdır (`docs/MODULES.md`). K9, K10 ve K12 onaylanınca `ART_REQUESTS.md`, `MODULES.md` (M13 asset satırı) ve M04 kapsamı ayrı bir doküman işiyle güncellenir.

**Mevcut issue'larda düzeltilmesi gerekenler:**

- **#205:** "İlgili dosyalar" listesinde `VenueGridKitMetrics.cs`, `VenueGridKitScene.cs` ve `SurfaceStyleSet.cs` yok; parça türü ve "hazır mı" denetimi oralarda. `VenueWallPlanner.cs` gerekmez.
- **#201:** Kapı türünü enum'a eklerken üç stilin görselleri aynı PR'da bağlanmalı, yoksa §6'daki sessiz bozulma olur. Stil seti üreticisi `ContentAssetGenerator.cs` değil `SurfaceStyleAssetGenerator.cs` içinde.

## 8. Doğrulama kaydı

Kurallar Unity dışında, kit betiğinin gerçek parçaları ve kodun oda tablolarıyla çalışan geçici bir prototipte denendi (depoda değil).

- **Parça birleşimi:** 3 basamakta toplam 42 sahiplik durumu, kutu geometrisinden hesaplanan doğru görüntüyle piksel piksel karşılaştırıldı. Boşluk ya da yanlış yüz çıkmadı. K11-B ayrıca 24 durumda denendi, sonuç aynı. Kalan tek fark, kitin dikiş önleme payından gelen en çok 2 px'lik şerit.
- **Çizim sırası:** Rastgele eşya ve kişiyle 42 sahnede duvar–nesne sıra hatası bugünkü formülle 254 çift, oda bandıyla **0**. Farklı odadaki nesneler arasında 4 çift → **0**.
- **Bilinen sınır:** Aynı oda içinde yan yana duran 2 hücrelik eşyalarda bugün de olan küçük sıra hataları (96 çift) sürer; bu iş onları değiştirmez.
- **Yapılmadı:** Unity'de çalıştırma, gerçek eşya sprite'larıyla deneme, performans ölçümü. 3. basamakta 511 parça çizilir; kare süresi P6'da ölçülmelidir.

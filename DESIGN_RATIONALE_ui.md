# HOUSE EDGE

## Arayüz Tasarım Gerekçesi (DESIGN_RATIONALE_ui)

House Edge 2D arayüzü: HCI ilkelerine göre yeniden yapım, renk ve okunurluk düzeltmeleri ve Unity UI Toolkit'e aktarım

---

| Alan | Değer |
|------|-------|
| Sürüm | v1.0 |
| Tarih | 2026-12-29 |
| Hazırlayan(lar) | HCI Arayüz Tasarım Ajanı (House Edge) |
| Ekip | House Edge ekibi (Ahmet, Berke, Tuna) |
| Gizlilik | Herkese açık (depo içi) |
| Standart | Hedef: WCAG 2.1 AA + seçili WCAG 2.2 AA; ISO 9241-210 |
| Platform | **Masaüstü** (1280×720, 1440×900, 1920×1080; 1024×768 dar pencere) — oyun masaüstü oyunudur, mobil kapsam dışı |
| Üretici | FezaPlugin v2.4.0 · `feza-hci:hci-execute` |
| Mod | Yeniden yapım + bulgu uygulama (mevcut arayüz korunarak HCI uyumlu iyileştirme) |

---

## Özet

Bu çalışma House Edge oyununun 2D arayüzünü — HUD, oyun içi paneller, ikon dili, renk paleti ve tarayıcıdaki tıklanabilir önizleme kabuğunu — masaüstü oyunu bağlamında HCI ilkelerine göre gözden geçirip iyileştirir. Önce bağlam, kullanıcı ve görev modeli ile ekran envanteri çıkarıldı; ardından `feza-hci:hci-execute` adımları uygulandı. Renk tarafında oyunun "Gece Arduvazı ve Kehribar" koyu paleti korunarak basılan yerlerin kenarı için hesaplanmış yeni bir `--line-strong` token'ı, üstüne gelme kenarı, ısı çubuğu ve ilerleme rayı renkleri tanımlandı; böylece düğme, seçenek, sekme, satır, ısı ve ilerleme göstergeleri hem birbirinden hem zeminden en az 3:1 ayrılır. Web önizleme kabuğu; anlamsal başlık ve bölgeler, atlama bağlantısı, görünür odak, rahat fare hedefleri (≥ 44 px), 1280–1920 px masaüstünde tek satır başlık ve 1024 px dar pencerede taşmayan yerleşim, kategoriyle süzülen ekran listesi, klavyeyle kullanılabilen Prototype paneli ve yüksek karşıtlık/azaltılmış hareket/azaltılmış saydamlık karşılıklarıyla yeniden kuruldu. Oyun masaüstü oyunudur; mobil/touch düzeni, alt sekme çubuğu ve telefon viewport'ları kapsam dışıdır. Bulgular `verify-ui` (Playwright + axe-core), statik tarama ve `contrast.py` ile doğrulandı; kalan sınırlamalar "Bilinen Boşluklar" bölümünde açıklandı. Tasarım değerleri Unity USS dosyalarına aktarıldı ve `ContrastTests` yeni kenar/ısı/ilerleme çiftleriyle genişletildi.

**Anahtar Kelimeler:** House Edge, HCI, WCAG 2.1 AA, tasarım token'ı, koyu tema, kontrast, erişilebilirlik, HUD, masaüstü arayüzü

## Abstract

This work reviews and improves the 2D interface of the House Edge game — its HUD, in-game panels, icon language, colour palette and the browser-based clickable preview shell — against HCI principles in the context of a desktop game. The context, user and task models and a screen inventory were established first, followed by the steps of `feza-hci:hci-execute`. For colour, the game's dark "Night Slate and Amber" palette was preserved while new, calculated tokens were introduced: `--line-strong` for the boundary of pressable controls, a stronger hover edge, and dedicated heat-bar and progress-track colours, so that buttons, options, tabs, rows, the heat gauge and progress bars separate from their surroundings by at least 3:1. The web preview shell was rebuilt with semantic landmarks, a skip link, visible focus, comfortable pointer targets (≥ 44 px), a single-row header from 1280 to 1920 px, a non-overflowing layout at a narrow 1024 px window, a category-filtered screen list, a keyboard-operable Prototype panel, and fallbacks for high contrast, reduced motion and reduced transparency. The game is desktop-only; mobile/touch layouts, bottom tab bars and phone viewports are out of scope. Findings were verified with `verify-ui` (Playwright + axe-core), a static scan and `contrast.py`; remaining limits are listed under Known Gaps. The design tokens were ported to the Unity USS files and `ContrastTests` was extended with the new boundary, heat and meter pairs.

**Keywords:** House Edge, HCI, WCAG 2.1 AA, design tokens, dark theme, contrast, accessibility, HUD, desktop interface

---

## İçindekiler

1. [Bağlam ve kapsam](#1-bağlam-ve-kapsam)
2. [Kullanıcı ve görev modeli](#2-kullanıcı-ve-görev-modeli)
3. [Bilgi mimarisi](#3-bilgi-mimarisi)
4. [Tasarım sistemi](#4-tasarım-sistemi)
5. [Tasarım kararları](#5-tasarım-kararları)
6. [Erişilebilirlik beyanı](#6-erişilebilirlik-beyanı)
7. [Bulgu izlenebilirliği](#7-bulgu-izlenebilirliği)
8. [Varsayımlar](#8-varsayımlar)
9. [Kaynakça](#9-kaynakça)

Ek A — [Bilinen Boşluklar](#ek-a--bilinen-boşluklar)
Ek B — [Terim Sözlüğü](#ek-b--terim-sözlüğü)

---

## 1. Bağlam ve kapsam

**Ürün.** House Edge, Unity 6000.7.0f1 ile yapılan izometrik bir 80'ler kumarhane işletme oyunudur. Oyuncu gündüz eşya, oda ve personel alır; akşam `OPEN DOORS` ile geceyi açar, gece kartlarına karar verir, gece sonu raporunu görür ve ertesi güne geçer. Oyunun kendi yazıları İngilizce ve kısadır; oyuncuya görünen her şey oyun içi koyu arayüzdedir. **Oyun bir masaüstü oyunudur** (1280×720, 1440×900, 1920×1080; fare + klavye; dar pencere 1024×768); mobil/touch kapsam dışıdır.

**İki yüzey, iki katman:**

| Yüzey | Teknoloji | Rolü |
|-------|-----------|------|
| Oyun arayüzü | Unity UI Toolkit (`*.uss` + C# `Core/`, `Hud.cs`) | Oyuncunun gerçekte gördüğü HUD, paneller, pencereler, rapor |
| Tarayıcı önizlemesi | `ui-export/` düz HTML + CSS + vanilla JS (`index.html`, `kabuk.*`, `prototip.*`, `sahne.js`) | Tasarımı Unity açmadan görmek ve tıklayarak gezmek; 37 ekranın ham aynası + tıklanabilir prototip |

**Stack tespiti.** `package.json`, React/Vue/Svelte veya Tailwind yoktur; `ui-export/` bağımlılıksız düz HTML + CSS + vanilla JS'tir. Yeni bağımlılık eklenmedi. Stil kaynağı iki yönlü aynıdır: `Assets/Resources/UI/**/*.uss` ↔ `ui-export/styles/*.css`; `Tokens.uss` ↔ `styles/Tokens.css` tek değer dosyasıdır. Web'de yalnız tarayıcıda kalan kısımlar `kabuk.*`, `prototip.*`, `sahne.js` ve `/* web-only */` bloklarıdır; Unity'ye taşınmaz.

**Kapsam içi (bu çalışma):**
- `ui-export` önizleme kabuğu ve prototip: `index.html`, `kabuk.css`, `kabuk.js`, `prototip.css`, `prototip.js`, `sahne.js`, `README.md`.
- Tasarım token'ları: `Tokens.uss` + `Tokens.css` (yeni kenar, üstüne gelme, ısı ve ilerleme rayı değerleri).
- Unity UI stilleri: `Core.uss`, `Hud.uss`, `SaveUI.uss`, `Staff.uss`, `VenueStats.uss`, `OldVenues.uss` ve bunların web aynaları.
- UI testi: `ContrastTests.cs` (yeni kenar/ısı/ilerleme çiftleri).
- Tasarım gerekçesi: bu dosya.

**Kapsam dışı (dokunulmadı):** oyun mantığı ve denge (`Economy`, `Sim`, kayıt, başarımlar), 3B dünya/mekân/modeller (`Venue/*`, `World`, `RoomView`, modeller), ses, kamera, eski modların davranışı, `Casino.unity`, 3B ikon PNG'leri (`Tools/make_icons.py` çıktıları). HUD'daki hiçbir değerin hesabı veya anlamı değiştirilmedi; yalnız görünüm, yerleşim, okunurluk ve erişilebilirlik değişti.

**Üretilen / değişen ekranlar.** 37 ham ekran aynası (`screens/*.html` + `_large`) yerinde korunur; bunlardan prototipte gezilen başlıcaları: Main menu, New game, First day, Day/Night (ısı 10/45/85), Shop ×6, Item panel, Staff, Hire, Rooms, Venue, Venue look, Loans, Ranking, Stats, Help, Event card/result, Paused, Load, Night report, City map, Ending, Badges, Settings ×3, Casino.

### Kaynak dosyalar (girdi)
- `AGENTS.md`, `docs/TEMEL.md` (§ Ekran, Renkler), `docs/KARARLAR.md` (§ "game-enhance ve yeni arayüz", § "Zaman kapsülü ve OPEN DOORS", § "Eşya kartı ve hedef pinleri", § Kapanış ve şafak).
- `ui-export/README.md`, `ui-export/MAP.md`, `Tools/check_ui_export.py`, `Tools/export_ui.py`, `Assets/Editor/UiExport.cs`.
- `C:\Users\tuna9\projects\secondBrain\wiki\ben\ArayuzTarzi.md` (HCI uyumu, sade ama güzel; projenin kendi tasarım sistemi önce gelir notu).

---

## 2. Kullanıcı ve görev modeli

### 2.1 Persona (Provisional)

**Deniz, 27 — akşamları masaüstünde oynayan bağımsız geliştirici / oyuncu.** Tek başına 45–75 saniyelik geceleri hızlı oynar; masaüstü bilgisayarda 1280×720, 1440×900 veya 1920×1080 ekranda, klavye + fareyle oynar (`Space`, `1/2/3`, `Esc`, `H`). Oyun masaüstü oyunudur; telefonda veya dokunmatikte oynamaz. En büyük engeli: ekranda aynı anda çok fazla sayı ve küçük simge olması; hangi sayının ne olduğunu ve hangi düğmenin basılabilir olduğunu hızlıca ayırt etmek ister. Görme güçlüğü yoktur; ancak parlak ışıkta veya düşük kontrastlı ekranda oynayabilir, sisteminde yüksek karşıtlık ya da azaltılmış hareket açık olabilir; büyük yazı için oyunun "Text size: Large" ayarını kullanır.

**İkincil kullanıcı — ekip / tasarımcı (önizleme kabuğu).** Masaüstü tarayıcıda Unity'yi açmadan 37 ekranı tarayıp boy, yazı boyu, gündüz/gece ve ısı varyantlarını karşılaştırır; prototipte akışı baştan sona tıklar. Klavyeyle gezinir, ekran okuyucu ya da yüksek karşıtlık kullanabilir. Pencereyi 1024 px'e kadar daraltabilir.

> Personalar `PERSONAS_*.md` bulunmadığı için **Provisional** etiketlidir; gerçek kullanıcı testi yapılmadı (bkz. Ek A).

### 2.2 Birincil görevler

| ID | Görev | Sıklık | Kritiklik |
|----|-------|--------|-----------|
| T1 | Üst şeritten durumu oku (para, gece/saat, itibar, ısı, keyif, güven, misafir) | Her ekran, sürekli | Yüksek |
| T2 | Gündüz hazırlan: dükkândan eşya al, eşyayı seç/taşı/sat, oda ve personel ayarla | Her gün | Yüksek |
| T3 | Geceyi aç, olay kartına karar ver, raporu oku ve ertesi güne geç | Her gece | Yüksek |
| T4 | Yönetim pencerelerini aç (Staff, Rooms, Venue, Loans, Ranking, Stats, Help) ve kapat | Gün içinde sık | Orta |
| T5 | Önizleme kabuğunda ekran/varyant seç ve prototip akışını gez | Tasarım/inceleme sırasında | Orta |

### 2.3 Görev akışları

```text
T1 Durumu oku:
  Üst şerit (7 göz, sabit en) → simge + sayı + durum yazısı (Calm/Safe/Warm/Hot, Medium/Low/High)
  └─ üzerine gel → tek cümle ipucu (ne + şu anki değer / neden)

T2 Gündüz hazırlığı:
  Sol ray [Items] → sekmeler (Tables/Machines/Bar and seating/Decor/Equipment/Floors and walls) → kart → [satın al]
  └─ yetersiz para → kart kilitli + neden (Venue 3 / fiyat) → geri bildirim toast
  Eşyaya tıkla → üstte eylem çubuğu (döndür/taşı/kopyala/sat) → sat ilk basışta "Sure? $X", ikinci basışta satar

T3 Gece:
  [OPEN DOORS] (yakut, tek ana düğme; altında "Costs tonight: $X")
   → gece HUD'ı (saat, ısı, misafir) + alt ortada olay şeridi → karta tıkla → seçenek → sonuç → [Continue]
   → gece raporu (kâğıt) → [Next day] → gündüz HUD'ı (sayaç +1, toast)

T4 Pencere:
  Sol ray düğmesi → ortada pencere (koyu başlık, mekân kenarı) → sekme/eylem → x veya Esc → kapanır, odağa/önceki ekrana dönüş

T5 Önizleme kabuğu:
  Kategori seç → ekran düğmesi → önizleme (16:9 sahne) → Boy/Yazı/Vakit/Isı değiştir → Prototype → akış kısayolu
  └─ Prototype paneli: aç → odak panelde; Esc → kapanır, odak düğmeye döner; bildirim role="status"
```

### 2.4 Başarı ölçütleri

| Görev | Ölçülebilir hedef |
|-------|-------------------|
| T1 | Üst şeritteki 7 göz 1280×720'de tek satırda, sayılar sabit enli, taşma yok; her gözün durumu simge + sayı + yazıyla okunur; ipucu tek cümle |
| T2 | Ürün seçimi en fazla 3 etkileşim (sekme → kart → onay); yetersiz para/kilit nedeni satın almadan önce görünür; yıkıcı eylem (sat) iki adımlı |
| T3 | Geceyi açmak 1 düğme; olay kararı en fazla 2 tıklama (seçenek → Continue); rapor → ertesi gün 1 düğme |
| T4 | Her pencere x veya Esc ile kapanır ve kullanıcıyı beklediği ekrana geri götürür; en fazla 7 sol ray düğmesi (Miller) |
| T5 | Kabukta ekran değiştirme ≤ 2 etkileşim (kategori → ekran); görünür liste ≤ 12 satır; klavyeyle tüm kabuk denetimleri ve Prototype paneli kullanılabilir; 1280×720, 1440×900, 1920×1080 ve 1024×768 dar pencerede yatay kaydırma yok, başlık ≥ 1280'de tek satır |

---

## 3. Bilgi mimarisi

### 3.1 Navigasyon modeli

**Oyun HUD'ı (ana ekran):**
- **Üst şerit (7 göz):** Gece/saat · Kasa · İtibar · Isı (siren + 5 parçalı çubuk + durum yazısı) · Keyif (yüz + sayı) · Müşteri güveni (terazi + sözcük) · Misafir (içeride/kapasite) + karton kutu düğmesi. Sağ üstte araç kapsülü: geri al, yinele, fotoğraf, ses, yardım, duraklat.
- **Sol ray (6–7 kare):** Map, Staff, Rooms, Venue, Loans, Ranking, Stats (ünvan/rozet varsa). Her karede 3B simge + kısa ad.
- **Alt çekmece:** 6 sekme (Tables, Machines, Bar and seating, Decor, Equipment, Floors and walls) + seçili grubun adı + kapatma; sol altta `Items` düğmesi.
- **Sağ alt:** `Last night` ve `Poster` küçük simge kapsülleri üstte, `OPEN DOORS` yakut ana düğme altta; en altta hız kapsülü (duraklat, 1x, 2x, 3x).
- **Sağ üst panel:** `NEXT VENUE` hedefler kutusu ve tamamlanan hedef kartı.
- **Pencereler:** ortada, koyu başlık şeridi + mekânın ince kenarı; `x` sağ üstte. Sekmeler (Staff Team/Hire, Venue Upgrades/Look) başlığın içinde.

**Önizleme kabuğu:** Üstte marka + tek `h1` + durum özeti + 6 araç grubu (Boy, Yazı, Vakit, Isı, Oyundaki hâli, Ayrı aç) + Prototype düğmesi; solda `Ekranlar` bölgesi: Kategori seçici + süzülmüş ekran düğmeleri; sağda 16:9 sahne. Prototype paneli sağ üstte açılır bölge.

### 3.2 Ekran envanteri

| ID | Ekran | Amaç | Görev | Giriş | Kalıp / Uyarlama |
|----|-------|------|-------|-------|------------------|
| S1 | Main menu (`menu`) | Yeni oyun, kayıt, ayarlar, çıkış | T5/T1 | Açılış, Esc→menü | Onboarding + menü; `recipe-onboarding` uyarlandı: tek kart, tek yakut ana düğme |
| S2 | New game (`new_game`) | Zorluk seçimi (Quiet street, Harbor, Hot summer) | T1 | Main menu | `recipe-form` uyarlandı (3 seçenekli tek adım; seçim satırları) |
| S3 | Day HUD (`day_*`, `first_day`, `casino`) | Hazırlık, alışveriş, eşya seçimi | T1, T2 | Yeni oyun, Next day | `recipe-data-dashboard` uyarlandı (7 göstergeli şerit + ray + çekmece) |
| S4 | Night HUD (`night_*`) | Geceyi izle, olay şeridine tıkla, hız | T1, T3 | OPEN DOORS | `recipe-data-dashboard` uyarlaması: üst şerit + alt ortada tek satır olay şeridi; ayrı sayfa yok |
| S5 | Event card / result (`event`, `event_result`) | Karar ve sonucu | T3 | Olay şeridi | `recipe-checkout` uyarlandı (bedel ve etki seçimden önce görünür, süre çubuğu) |
| S6 | Shop drawer (`shop_*`) | Kategoriye göre eşya kartları | T2 | Items / sekme | `recipe-search-filter` uyarlandı: 6 sekme + sabit yükseklikte kart şeridi |
| S7 | Item panel (`item`) | Seçili eşyanın kuralı, bakımı, görünüşü, eylemleri | T2 | Karta/panele tıkla | `recipe-list-detail` uyarlandı (sağ yan sayfa + üstte yüzen eylem çubuğu) |
| S8 | Staff / Hire (`staff`, `hire`) | Personel, adaylar, eğit/kov/işe al | T4 | Sol ray | `recipe-list-detail` (sekmeli pencere, kart ızgarası) |
| S9 | Rooms (`rooms`) | Oda satın al, yükselt, sırala | T4 | Sol ray | `recipe-list-detail` (solda plan, sağda oda kartları) |
| S10 | Venue / Venue look (`venue`, `venue_look`) | Mekân değerleri, bakım, görünüş seçimi | T4 | Sol ray | `recipe-settings` uyarlandı (Upgrades / Look sekmeleri, kapalı başlayan Look) |
| S11 | Loans, Ranking, Stats (`loans`, `ranking`, `stats`) | Borç, rakipler, geceler | T4 | Sol ray | `recipe-data-dashboard` (liste + tek ana eylem) |
| S12 | City map (`map`) | Mekân satın al / taşın | T1 | Sol ray | Özel harita; `recipe-checkout` uyarlandı (sağda özet kartı + tek Buy) |
| S13 | Night report (`report`) | Gece kârı, değişimler, [Next day] | T3 | Gece sonu | Özel kâğıt rapor; `recipe-data-dashboard` uyarlaması |
| S14 | Help (`help`) | Oyun ve tuşlar | T4 | `?` düğmesi | `recipe-settings` uyarlandı (iki sütun, grup başlıkları) |
| S15 | Paused / Settings / Load (`pause`, `settings_*`, `load`) | Duraklat, ayar, kayıt yükle | T4/T5 | Esc, menü | `recipe-settings` (sekmeler: Sound, Screen, Play) |
| S16 | Ending / Badges (`ending`, `badges`) | Kariyer özeti ve rozetler | T3 | 60. gece / oyun sonu | `recipe-data-dashboard` uyarlandı |
| S17 | Prototype shell (`index.html`) | Ekran seç, varyant dene, prototip akışı | T5 | `index.html` | `recipe-settings` + `recipe-list-detail` uyarlaması; masaüstü araç kabuğu, süzülmüş ekran listesi, dar pencere yedeği |

> Varsayım: Ekranların çoğu için `screen-patterns.md`'de birebir tarif yoktur; en yakın tarif yukarıdaki gibi uyarlandı ve sapmalar `DESIGN_RATIONALE`de kaydedildi (ör. S3/S4 için dashboard + alt ortada tek satır olay şeridi birleşimi).

### 3.3 ASCII yerleştirme iskeletleri

**Masaüstü 1280×720 — Gündüz HUD (S3):**

```text
+--------------------------------------------------------------------------------------+
|      [Gece 1/60] [$48,250] [58] [10 Calm ▮▮▮▯▯] [72 ☺] [Medium] [0/116] [▣]  [↶ ↷ ⛶ ♪ ? ⏸] |
|                                                                          +-----------+ |
| +----+  +--------------------------------------------+                  | NEXT VENUE| |
| |Map |  |                3B SALON                    |                  | Casino  ●◐◑| |
| |Staf|  |                                            |                  | GOALS ... | |
| |Room|  |                                            |                  +-----------+ |
| |Venu|  |                                            |                  | GOAL DONE | |
| |Loan|  +--------------------------------------------+                  +-----------+ |
| |Rank|                                                                               |
| |Stat|                                                                    [Last][Poster]|
| +----+                                                              [ OPEN DOORS      ]|
|                                                                      [  Costs $2,105  ]|
| +----------------------------------------------------------------------------------+ |
| | [▣][▣][▣][▣][▣][▣] Tables                                                      [x] | |
| | [Roulette $3,000] [Blackjack $1,500] [Hi-Lo $400] ...                            | |
| +----------------------------------------------------------------------------------+ |
| [Items]                                                     [♪][▦][🔥][↻][⛶][⏸][1x][2x][3x] |
+--------------------------------------------------------------------------------------+
```

**Masaüstü — Pencere (S8 Staff) ve rapor (S13):**

```text
+------------------------------------------+     +--------------------------------------+
| Staff                                 x  |     | [] Night 1            Nightclub  [Details] |
| [Team] [Hire]      [Fill] [Train] $1,080 |     | Profit of the night  +$1,329  IN THE BLACK |
| +--------+ +--------+ +--------+         |     | Income  ▬▬▬  +$4,570   [portrait] Necmi   |
| | photo  | | photo  | | photo  |         |     | Costs   ▬▬   -$2,905   "So the doors..."  |
| | name   | | name   | | name   |         |     | Events  ▬    -$336     Reputation 20→60   |
| | Skill ●●●○○  | | ...             |     | | ...                                          |
| | [Train][Fire]| | [Train][Fire]   |     | |              [ Next day ]                    |
+------------------------------------------+     +--------------------------------------+
```

**Dar pencere 1024×768 — Önizleme kabuğu (S17; masaüstü, mobil değil):**

```text
+--------------------------------------------------------------------+
| [İçeriğe atla]                                                      |
| House Edge  Arayüz önizlemesi (h1)                                  |
| Ekran: Day, heat 10 · 1920×1080                                     |
| [Boy 1920×1080 v] [Yazı Normal Large] [Vakit Gündüz Gece] [Isı 10 45 85] |
| [Oyundaki hâli ▬▬▬○ 0%] [Ayrı aç] [Prototype]                       |
+----------------+---------------------------------------------------+
| Ekranlar (h2)  |                                                   |
| Kategori [Oyun]|              16:9 sahne (iframe)                  |
| > First day    |          (dar pencerede de yatay kaydırma yok)     |
| █ Day, heat 10 |                                                   |
|   Day, heat 45 |                                                   |
+----------------+---------------------------------------------------+
```

**Masaüstü — Önizleme kabuğu (S17):**

```text
+--------------------------------------------------------------------------------------+
| House Edge  Arayüz önizlemesi (h1)   [Boy][Yazı][Vakit][Isı][■■■○ 0%][Ayrı aç][Prototype]|
| Ekran: Day, heat 10 · 1920×1080                                                      |
+----------------+---------------------------------------------------------------------+
| Ekranlar (h2)  |                                                                     |
| Kategori [Oyun]|                         16:9 sahne (ekran)                          |
| > First day    |                                                                     |
| █ Day, heat 10 |                     (sarı: seçili; ince çerçeve: odak)              |
|   Day, heat 45 |                                                                     |
|   ...          |                                                                     |
+----------------+---------------------------------------------------------------------+
```

---

## 4. Tasarım sistemi

### 4.1 Renk

**Harmoni ve gerekçe.** Ana palet **"Gece Arduvazı ve Kehribar" (1B)**: soğuk arduvaz-mavi nötr zemin (yüzeyin ~%60'ı), kart tonu (~%30), sıcak kehribar vurgu ve yakut ana eylem (~%10). Soğuk zemin ile sıcak kehribar arasında bölünmüş tamamlayıcı bir karşıtlık vardır; bu, 80'ler gece kulübü/kumarhane atmosferini korurken seçili olanı (kehribar) ve fiyatı, ekranın tek ana düğmesini (yakut: `OPEN DOORS`, `New game`) net ayırır. Üçüncü bir vurgu rengi eklenmedi. Durum renkleri markadan ayrışık tonlardadır: `--good` (iyi haber), `--alarm` (kötü haber), `--buy` (satın alma), `--ask` (emin misin). Renk tek başına anlam taşımaz: her durum simge + sayı + İngilizce sözcükle de yazılır (ısı: `Calm/Safe/Warm/Hot`, güven: `Low/Medium/High`, keyif: yüz + sayı, seçili: kehribar + kalın yazı + `aria-pressed`/`.on`).

**Token tablosu (tek kaynak: `Assets/Resources/UI/Tycoon/Tokens.uss` ↔ `ui-export/styles/Tokens.css`).** Oyunun tek teması koyudur (açık/koyu tema notu: Varsayım 1). "Açık yüzey" oyunun kâğıt katmanıdır (gece defteri, gazete: krem kâğıt `#F3E9CF`, koyu mürekkep).

| Token | Değer | Rol |
|-------|-------|-----|
| `--slate-deep` | `#151A23` | En derin zemin: başlık şeridi, oyuk ray, sayfa zemini |
| `--slate` | `#1B222E` | Ana yüzey: çubuk, çekmece, pencere, panel |
| `--card` | `#242D3C` | Kart, düğme, kutu dolgusu |
| `--slate-light` | `#303C50` | Üstüne gelme dolgusu |
| `--card-off` | `#1F2733` | Kapalı düğme zemini (yazısı `--text-soft`) |
| `--card-shut` | `#3A4558` | Kapalı satın alma zemini |
| **`--line-strong`** *(yeni)* | `#7C8EAB` | Basılan yerin (düğme, seçenek, sekme, satır, kart, karo) kenarı; `slate`, `slate-deep`, `card`, `slate-light` zeminlerinde ≥ 3:1 |
| `--card-line` | `#3A475C` | Dekoratif kart/ayraç kenarı; kapalı düğme kenarı |
| **`--card-over`** *(güçlendirildi)* | `#8A9CB8` | Üstüne gelme kenarı (eski `#6A7D9E` `slate-light` üstünde 2,67:1 kalıyordu) |
| `--card-edge` | `#0F131A` | Düğmenin alt kalınlığı (basma hissi) |
| `--slate-line` | `#46556C` | Ayraç, ısı çubuğunun boş rayı |
| `--text` | `#F1F5F9` | Asıl yazı |
| `--text-soft` | `#CBD5E1` | İkincil yazı, kapalı düğme yazısı |
| `--ink` | `#151A23` | Kehribar ve açık zemin üstündeki yazı |
| `--amber` / `--amber-light` / `--amber-deep` / `--amber-soft` | `#E0A83E` / `#EDBE62` / `#8A5E14` / `#3D3320` | Seçili öğe, fiyat, vurgu |
| `--ruby` / `--ruby-light` / `--ruby-deep` | `#9E2436` / `#B52F44` / `#57121D` | Ekranın tek ana düğmesi (`OPEN DOORS`, `New game`) |
| `--good` / `--good-soft` | `#86DBA9` / `#1D3A2E` | İyi haber |
| `--alarm` / `--alarm-soft` | `#FFA8A4` / `#45232D` | Kötü haber, eksik/engel |
| `--buy` / `--buy-light` / `--buy-line` / `--buy-deep` | `#26794A` / `#247044` / `#4E9E71` / `#154429` | Satın alma düğmesi |
| `--ask` / `--ask-light` / `--ask-line` / `--ask-deep` | `#985A0C` / `#844D0A` / `#E2A24E` / `#5A3507` | "Emin misin" ikinci basış |
| **`--heat-cool` / `--heat-warm` / `--heat-hot` / `--heat-alarm`** *(yeni)* | `#5FC487` / `#F0BE55` / `#F08A45` / `#FF8F94` | Isı çubuğunun dolu parçaları (0–30, 30–60, 60–80, 80–100); en sıcak parça eski `#F0606A` idi ve boş raya karşı 2,37:1 kalıyordu |
| `--edge` (pirinç) / `--venue-club` / `--venue-casino` | `#C79A56` / `#C9774A` / `#E3B84C` | Mekâna göre değişen tek ince kenar |
| `--radius-small` / `--radius` / `--radius-large` | `8px` / `10px` / `14px` | Köşe kademeleri (kapsül 20–23px, karo 12px) |
| `--line` / `--line-thick` / `--press` | `2px` / `4px` / `48px` | Kenar kalınlığı; basılan yerin en az boyu (1280×720'de 32 px) |

**Kontrast tablosu — `scripts/contrast.py --css ui-export/styles/Tokens.css --theme dark` ile hesaplandı (yuvarlanmamış oranlar).**

| Çift | Oran | Eşik | Sonuç |
|------|------|------|-------|
| `text` / `slate` (gövde) | 14.58:1 | 4.5 | Geçer |
| `text` / `slate-deep` | 15.92:1 | 4.5 | Geçer |
| `text` / `card` | 12.65:1 | 4.5 | Geçer |
| `text-soft` / `slate` | 10.76:1 | 4.5 | Geçer |
| `text-soft` / `slate-deep` | 11.75:1 | 4.5 | Geçer |
| `text-soft` / `card` | 9.33:1 | 4.5 | Geçer |
| `text-soft` / `card-off` (kapalı düğme) | 10.13:1 | 4.5 | Geçer |
| `text-soft` / `slate-light` | 7.49:1 | 4.5 | Geçer |
| `amber` / `slate` | 7.48:1 | 4.5 | Geçer |
| `amber` / `card` | 6.49:1 | 4.5 | Geçer |
| `amber` / `amber-soft` | 5.81:1 | 4.5 | Geçer |
| `ink` / `amber` (seçili) | 8.17:1 | 4.5 | Geçer |
| `text` / `ruby` (ana düğme) | 6.95:1 | 4.5 | Geçer |
| `text` / `ruby-light` (üstüne gelme) | 5.55:1 | 4.5 | Geçer |
| `text` / `buy` | 4.89:1 | 4.5 | Geçer |
| `text` / `buy-light` | 5.51:1 | 4.5 | Geçer |
| `text` / `ask` | 5.04:1 | 4.5 | Geçer |
| `text` / `ask-light` | 6.29:1 | 4.5 | Geçer |
| `good` / `slate` · `good-soft` · `amber-soft` | 9.67 · 7.50 · 7.51:1 | 4.5 | Geçer |
| `alarm` / `slate` · `alarm-soft` | 8.66 · 7.44:1 | 4.5 | Geçer |
| **`line-strong` / `slate`** (düğme kenarı) | 4.80:1 | 3.0 | Geçer |
| **`line-strong` / `slate-deep`** | 5.24:1 | 3.0 | Geçer |
| **`line-strong` / `card`** | 4.17:1 | 3.0 | Geçer |
| **`line-strong` / `slate-light`** | 3.34:1 | 3.0 | Geçer |
| **`card-over` / `slate-light`** | 3.99:1 | 3.0 | Geçer |
| **`card-over` / `slate`** · `card` | 5.73 · 4.97:1 | 3.0 | Geçer |
| `edge` / `slate` (pirinç kenar) | 6.23:1 | 3.0 | Geçer |
| `buy-line` / `card` · `ask-line` / `card` | 4.26 · 6.28:1 | 3.0 | Geçer |
| `slate-line` / `slate` (boş ısı rayı) | 2.11:1 | 2.0* | Geçer (dolu parçalar ≥ 3) |
| **`heat-cool` / `slate-line`** | 3.51:1 | 3.0 | Geçer |
| **`heat-warm` / `slate-line`** | 4.39:1 | 3.0 | Geçer |
| **`heat-hot` / `slate-line`** | 3.04:1 | 3.0 | Geçer |
| **`heat-alarm` / `slate-line`** | 3.46:1 | 3.0 | Geçer |
| **`heat-alarm` / `slate`** | 7.31:1 | 3.0 | Geçer |
| İlerleme dolguları / `slate-deep` ray: kötü `#C2404C`, iyi `#3FA46A`, altın `#D9A33C` | 3.43 · 5.59 · 7.69:1 | 3.0 | Geçer |
| Kâğıt katmanı: `#2A2622` / `#F3E9CF` · `#653F14` · `#155856` | 12.42 · 7.64 · 6.78:1 | 4.5 | Geçer |

\* Boş ısı rayı mevcut `ContrastTests.The_empty_heat_bar_can_be_seen` testinin 2:1 eşiğini korur; dolu parçalar hem raya hem zemine karşı 3:1'dir.

**Renk körlüğü.** Isı çubuğu yeşil→sarı→turuncu→pembe sırasıyla parlaklıkça da artar ve yanında `Calm/Safe/Warm/Hot` yazar; güven `Low/Medium/High` sözcüğüyle, keyif yüz ifadesiyle; seçili öğe renk + kalın yazı + kenar + (`aria-pressed`) ile; kilitli kart soluk resim + neden yazısıyla; "emin misin" düğmesi metinle (`Sure? $X`) verilir. Gri tonlamada da ayırt edilir; `ContrastTests` metin/kenar çiftlerini ve kapalı öğelerin yazı opaklığını ölçer.

### 4.2 Tipografi

| Rol | Yazı tipi | Boy (1080p tasarım birimi) | Not |
|-----|-----------|----------------------------|-----|
| Başlık, sayı, fiyat | Bitter-Bold | 20–38 px (`.tk-number` 23, `.tk-title` 21, `.tk-price` 20; rapor başlığı 38) | Marka fontu; `letter-spacing` başlıkta 0.02–0.1em |
| Gövde, düğme, etiket | Inter-SemiBold | **en az 18 px** | Ev kuralı: en küçük yazı 18 px; sığmazsa yazı kısalır |
| Rakamlar (üst şerit) | `EvenDigits` (Inter-SemiBold SDF, sabit enli) | 23 px | Para sayarken titreme yok |
| Önizleme kabuğu | Bitter-Bold (marka `h1`), Inter Regular | 13–19 px | Araç kabuğu; oyun yazısı değil |

- Ölçek: oyun 1,3× "Large" yazı boyu kipiyle (`Large.uss`) büyür ve sığmayan pencereler kaydırılır (`TycoonHud.Scroll`, `More below`). Kabukta gövde 13–14 px, başlık 19 px; en küçük 12 px yalnız durum özeti.
- Satır yüksekliği: oyun etiketleri tek satır (Unity varsayılanı ~1.2em); kâğıt raporu ve açıklamalar `white-space: normal` ile sarar. Kabukta 1.4–1.5.
- Hiyerarşi boyut + ağırlık + boşlukla kurulur; yalnız renkle değil.

### 4.3 Boşluk ve ızgara

| Token / ölçü | Değer | Kullanım |
|--------------|-------|----------|
| `--space-1` … `--space-8` (4/8 ızgarası, web kabuğu) | 4, 8, 12, 16, 24, 32, 48, 64 px | İkon-metin arası 4–6; denetim arası 8–12; bölüm arası 16–24; sayfa kenarı 16 |
| Oyun içi yaygın boşluklar | 4, 6, 8, 10, 12, 14, 16, 20, 24 px | Kart içi 6–10; pencere içi 16–24; başlık şeridi 8–24 |
| Üst şerit göz enleri (sabit) | 125, 189, 101, 171, 97, 140, 156 px | Sayı büyüyünce komşu oynamaz; `TycoonHud.Bar` ile aynı |
| Basılan yer | ≥ 48 px (`--press`) | 1280×720'de ≥ 32 px; masaüstü kabukta rahat fare hedefi ≥ 44 px CSS (dokunmatik kural değil) |

Gestalt yakınlık: ilgili denetimler aynı kapsülde (üst şerit, sağ üst araç kapsülü, alt çekmece, hız kapsülü); gruplar arası boşluk grup içinden büyüktür.

### 4.4 Biçim, yükseklik, hareket

- **Köşe:** `--radius-small` 8 (girdi, küçük etiket), `--radius` 10 (düğme, kutu), `--radius-large` 14 (pencere, ana düğme); kapsül 20–23, karo 12. Aynı yarıçap her yüzeye verilmez; hiyerarşiye göre seçilir.
- **Yükseklik:** gölge yerine ton ve kenar: `slate-deep` (oyuk/başlık) → `slate` (yüzey) → `card` (kart) → `slate-light` (üstüne gelme); düğmelerde 4 px alt kenar (`--card-edge`) basma hissi verir. Tarayıcı kabuğunda tek geçici katman (Prototype paneli) gölge kullanır.
- **Hareket:** işlevsel 100–250 ms (hover/press/basış `filter` 80 ms; toast 160 ms; panel/sayfa geçişi 180 ms); ifade edici hareket yok. `prefers-reduced-motion: reduce` altında geçişler 0,001 ms'ye iner, `#pt-toast` kayması kapanır (yalnız opaklık). Oyunda siren alarmı saniyede 1 tur atar (≤ 3 yanıp sönme); `Settings.FewerFlashes` açıkken durgun yanar. Sirende yalnız `transform` değil, durum yazısı ve renk de değişir.

### 4.5 İkon dili

- **3B kil simgeler (oyunun durum, kişi, eşya ve olay simgeleri):** `Assets/Resources/Icons/*.png` (104 adet), tek ışık yönü, yumuşak gölge, sıcak doygun renkler (kehribar, yakut, pirinç, çuha yeşili, camgöbeği). Üst şeritte 34–38 px, sol rayda 46 px (sıkışıkken 32 px), kart değerlerinde 21 px, hedef kutularında 24 px. Siluetler kalın ve dolgundur; küçük boyutta da ayırt edilir.
- **Çizgi glifler (yalnız 24×24 düğme işaretleri):** geri al, yinele, kamera, ses, yardım, kapat, duraklat, oynat, oklar, kutu, ızgara. `currentColor` ile çizilir; düğme yazısı `--text` olduğundan koyu zeminde ≥ 14:1 kontrast taşır.
- **Anlam:** Simge tek başına anlam taşımaz; yanında kısa İngilizce ad (sol ray, düğmeler), sayı ve durum sözcüğü (üst şerit) veya en az 1–5 saniye içinde açılan ipucu (araç düğmeleri, çekmece sekmeleri, kart değerleri) vardır. Kart değerleri mıknatıs (Appeal), kalp (Comfort), kişi (seats), kalkan (Security), göz (Privacy), yıldız (Reputation) ile ayrışır; adları ipucunda yazar.
- **Durumlar:** normal (tam renk), hover (kenar `--edge`/`--card-over`, karo zemini `slate-light`), seçili (kehribar çerçeve veya kehribar zemin + `ink` yazı), kapalı (kart `card-off` zemin + %50 resim + neden yazısı; yazı opaklığı düşmez). Yeni 3B ikon çizilmedi; mevcut set korunarak kullanıldı (Varsayım 7).

### 4.6 Bileşen durum matrisi

| Bileşen | default | hover | focus-visible | active | disabled | loading | empty | error | success |
|---------|---------|-------|---------------|--------|----------|---------|-------|-------|---------|
| Birincil düğme (`.open`, `.menu.main`, `[data-pt]`) | Yakut zemin + `text`, 5 px alt kenar | `ruby-light`, kenar `amber-light`, -2 px | Kabukta 3 px `amber-light` halka; oyunda fare odaklı | +2 px aşağı | `he-shut`: `card-shut` zemin, neden alt yazıda | — (anlık oyun) | — | Kart/olay hatası toast'ı | Toast veya renkli sonuç satırı |
| İkincil düğme (`.btn`) | `card` zemin, `line-strong` kenar, `card-edge` alt | `slate-light` zemin, `card-over` kenar | Kabukta halka; oyunda yok | `translate 0 2px` | `card-off`, `text-soft` yazı, neden ipucunda | — | — | — | — |
| Sekme (`.tab`, `.ps-tabs .tab`, `.vs-tab`) | Metin `text-soft` / kart zemin | `slate-light` | Halka (kabuk) | — | — | — | — | — | Seçili: `amber` zemin + `ink` + kalın |
| Eşya kartı (`.card.fx`) | `card` zemin, `line-strong` çerçeve, resim, ad, fiyat (kehribar) | Çerçeve `edge`, resim netleşir | — | — | `.shut`: `card-off` zemin, soluk resim, kilit nedeni kırmızı etikette | — | Sekmede boş grup: "Nothing here yet" yerine sekme gizli değilse boş durum metni | — | Yeni paket: `New` rozeti |
| Pencere (`.he-window`) | `slate` zemin, `edge` kenar, koyu başlık, `x` | `x` → `slate-light` | — | — | — | 1 s üstü iş yok | — | Hata metni pencere içinde | İşlem sonrası pencere içeriği güncellenir + toast |
| Bildirim (`.toast`, `#pt-toast`) | `role="status"`, `aria-live="polite"`, 2,7 s | — | Kapatma düğmesi yok | — | — | — | — | Kırmızı zemin (`toast-in`) | Bilgi zemin (`toast-in.info`) |
| Kabuk ekran düğmesi (`#ekran-*`) | Transparan zemin, metin, 44 px | `slate-light` + `line-strong` kenar | 3 px `amber-light` halka | — | — | — | Kategoride ekran yoksa "Bu kategoride ekran yok" | — | Seçili: `aria-current="page"` + kehribar zemin + `ink` kalın |
| Kabuk araç düğmesi | `card` zemin, `line-strong` kenar, 44 px | `slate-light`, `card-over` | 3 px `amber-light` halka | — | `card-off`, `card-over` yazı, `disabled` | — | — | — | `aria-pressed="true"` kehribar zemin |
| Prototype paneli | `slate` zemin, `amber` kenar, gölge, `aria-label` | Düğmeler hover | Açılınca odak `×` düğmesinde | — | — | — | — | — | Esc kapatır, odak `#pt-ac`'a döner |

---

## 5. Tasarım kararları

| # | Karar | Gerekçe | İlke | Kod konumu |
|---|-------|---------|------|------------|
| D1 | Basılan yerlerin kenarı için `--line-strong: #7C8EAB`, hover için `--card-over: #8A9CB8` | Eski `--card-line` (`#3A475C`) `slate` üstünde 1,70:1, `slate-light` üstünde hover kenarı 2,67:1 kalıyordu; basılabilir sınır 3:1 olmalı | WCAG 1.4.11, E3, Nielsen H4 | `Tokens.uss:17-18`; `Core.uss:108,118,122,149,174`; `Hud.uss:276,288,336,341,347`; `SaveUI.uss:51`; `Staff.uss:81`; `VenueStats.uss:35,66,78`; `OldVenues.uss:6` |
| D2 | Isı çubuğu: 4 dolgu token'ı; en sıcak parça `#FF8F94`; boş ray `--slate-line` kalır | Eski kırmızı `#F0606A` boş raya karşı 2,37:1 idi; yeni değer 3,46:1 ve `slate` üstünde 7,31:1. Durum ayrıca `Calm/Safe/Warm/Hot` yazısı ve siren simgesiyle verilir | WCAG 1.4.1, 1.4.11, E3 | `Tokens.uss:55-60`; `Core.uss:29-33`; `ContrastTests.cs` (`Heat_parts_stand_out_from_the_track`) |
| D3 | İlerleme çubuğu rayı `--slate-deep` | Kırmızı dolgu eski raya karşı 1,85:1 idi; oyuk raya karşı 3,43:1; altın 7,69, yeşil 5,59 | WCAG 1.4.11 | `Core.uss:125,156`; `ContrastTests.cs` (`Meter_fills_stand_out_from_the_track`) |
| D4 | Kart ve karo çerçeveleri `--line-strong`; kilitli kart çerçevesi `--slate-line`'a döner | Çekmecede 9 kart ve 6 sekme yan yana taranır; sınır 3:1 okuma hızını artırır; kilitli kart sönük kalır ama yazısı okunur | WCAG 1.4.11, Gestalt benzerlik, Nielsen H8 | `Hud.uss:218,276,288`; `Core.uss:46` |
| D5 | Önizleme kabuğu anlamsal iskelet: atlama bağlantısı, tek `h1`, `header`/`main`/`nav`, `h2` "Ekranlar" | Ekran okuyucu ve klavye kullanıcısı bölgelere atlayabilir, sayfanın ne olduğunu bilir | WCAG 1.3.1, 2.4.1, 2.4.6, E28 | `index.html:12-37`; `kabuk.css:15-16` |
| D6 | Sekme sırası: üst araçlar → sahne → ekran listesi; `iframe` sekme sırasının dışında (`tabindex="-1"`) | Ekran aynası tıklanabilir denetim içermez; ölü bir sekme durağı ve aşağı-yukarı zıplayan odak sırası oluşturuyordu | WCAG 2.4.3, E7, Nielsen H4 | `index.html:30`; `kabuk.css` grid alanları; `kabuk.js` DOM sırası |
| D7 | Ekran listesi 6 kategoriyle süzülür (Oyun 12, Dükkân 6, Pencereler 10, Giriş 3, Harita ve son 3, Ayarlar 3) | Tek kuyrukta 37 satır vardı; klavyeyle gezinirken liste kendi içinde kayıyor ve odak yukarı zıplıyordu; seçim yükü artıyordu | Miller 1956, Hick 1952, C1–C2, Nielsen H6 | `kabuk.js:9-34, 57-62`; `index.html:34-36` |
| D8 | Kabuktaki masaüstü denetimleri ≥ 44 px; yazı en az 13 px; durum özeti canlı güncellenir | Masaüstünde rahat fare hedefi ve okunur araç yazısı; ekranın hangi varyantta olduğu hep görünür | Nielsen H1, H8; E4/E15 denetçi eşikleri (bilgi) | `kabuk.css:27-37`; `kabuk.js:43-47` |
| D9 | 1280–1920 px'de tek satır başlık (65 px) + 232 px liste + sahne; 1024 px dar pencerede başlık sarar, sahne küçülür; ≤ 860 px'de tek sütun yedek: başlık → 16:9 sahne → ekran listesi; yatay kaydırma yok | Oyun masaüstü oyunudur; mobil düzen hedef değil. Yine de dar pencerede eski ızgara listeyi sabit tutup başlığı taşırıyordu (320 px'de scrollWidth 445); yedek kural denetçinin yeniden akış kontrolünü de geçirir ve yarım ekranda işe yarar | WCAG 1.4.10 (yedek), E5, E13; Varsayım 3 | `kabuk.css:18-60`; `index.html` viewport meta |
| D10 | Yüksek karşıtlık (`prefers-contrast: more`) ve Windows yüksek karşıtlığı (`forced-colors`) kuralları | Metin ≥ 7:1, kenar ≥ 4.5:1; sistem renklerinde sınır ve odak `Highlight`/`ButtonBorder` ile görünür kalır | WCAG 1.4.6, 1.4.11, E21, E22 | `kabuk.css:63-78`; `prototip.css:18-27` |
| D11 | Prototype paneli: `aria-controls`, `aria-expanded`, açılınca odak `×`'te, Esc kapatır ve odağı `#pt-ac`'a verir; bildirim `role="status"` + `aria-atomic` | Açılır bölge klavyeyle açılıp kapanabilir; odak kaybolmaz; durum ekran okuyucuya iletilir | Nielsen H3, H4, WCAG 2.1.1, 4.1.3 | `prototip.js:73, 104-118`; `prototip.css` |
| D12 | `Space`/`1`/`2`/`3` kısayolları yalnız odak sayfada serbestken çalışır; odaktaki düğmede `Space` düğmeyi basar | Önceden üstteki bir düğmeye odaklıyken `Space` oyun hızını duraklatıyor, düğmeyi basmıyordu | WCAG 2.1.1, Nielsen H4 | `prototip.js:729-739` |
| D13 | Ham ekran aynası sabit, `overflow: clip` çerçeveye alınır; ekran adı görsel olarak gizli tek `h1` olur; ısı dolgusu `Intl.NumberFormat` ile yüzde biçimlenir | Sabit 1920×1080 sahne belgeyi 320 px'de 1928 px genişletiyordu; aynanın başlığı yoktu; elle `toFixed` yerel biçim kuralını ihlal ediyordu | WCAG 1.4.10, 1.3.1, E5, E13, E25, E27 | `sahne.js:10-25, 38, 352` |
| D14 | Azaltılmış saydamlık yedeği (`prefers-reduced-transparency: reduce`) yalnız tarayıcı aynasında, `/* web-only */` bloğunda | Yarı saydam örtü/ipucu/etiketler opak zemine döner; oyunun kendisi Unity olduğundan blok Unity'ye taşınmaz | WCAG 1.4.3, E23 | `styles/Core.css` (web-only blok) |
| D15 | Mikro metin: oyun yazıları kısa İngilizce emir kipi (`Train`, `Fire`, `Next day`, `OPEN DOORS`, `Costs tonight: $X`); olay düğmeleri bedeli ve etkiyi önceden yazar; kabuk yazıları Türkçe | Kullanıcı ne olacağını basmadan görür; terimler ekranlar arasında aynı | Nielsen H2, H5, H6, H9, WCAG 3.3.1–3.3.4 | `TycoonHud.cs` `HelpGame/HelpKeys`; `Hud.cs`; `prototip.js`; `index.html` |

---

## 6. Erişilebilirlik beyanı

**Hedef:** WCAG 2.1 AA (ek olarak WCAG 2.2 AA'dan odak örtülmesi 2.4.11, hedef boyutu 2.5.8, sürükleme alternatifi 2.5.7, tutarlı yardım 3.2.6). Bu bir uygunluk *iddiası* değil, hedefe karşı yapılan öz-denetim sonucudur.

**Doğrulama yöntemi ve kapsam:**
- **Render + axe-core + klavye + tercih kipleri (`verify-ui.mjs`):** önizleme kabuğu `ui-export/index.html` üzerinde araç gereği 320/390/768/1280 px viewport'ta, açık/koyu + azaltılmış hareket, %200 metin büyütme, metin aralığı, hedef boyutu/aralığı, odak sırası/örtülmesi, `forced-colors`, `prefers-contrast: more`, RTL, %30 metin genişlemesi, başlık/bölge ağacı. Sonuç: otomatik/karma kriterlerin tamamı geçti. **Hedef platform masaüstü olduğundan** görsel inceleme 1024×768, 1280×720, 1440×900 ve 1920×1080'de ayrıca yapıldı (başlık 1280+ tek satır; 1024'te sarar; dört genişlikte de yatay kaydırma yok; sahne 16:9 oranını korur; koyu temada hiyerarşi ve okunurluk temiz). 320/390 px sonuçları ürün gereksinimi değil, yalnız kabuğun dar pencere yedeğinin sağlamlığı olarak raporlanır.
- **Statik tarama (`verify-ui.mjs --static ui-export`):** `prefers-reduced-transparency` yedeği, fiziksel yön uyarıları, `uppercase`/`toUpperCase` ve elle sayı/para biçimi. `E26`/`E27` bulguları düzeltildi; `E23` yedeği eklendi; `E24` uyarıları Unity USS'in fiziksel yön özelliklerinden gelir (bkz. Ek A).
- **Kontrast (`contrast.py`):** §4.1 tablosundaki tüm çiftler `ui-export/styles/Tokens.css` üzerinden koyu temada hesaplandı; kâğıt katmanı çiftleri elle aynı formülle doğrulandı. Unity tarafında `ContrastTests` metin çiftlerini, kapalı yazı opaklığını, 32 px basma alt sınırını ve yeni kenar/ısı/ilerleme çiftlerini ölçer.
- **Ham ekran aynaları (HTTP üzerinden örneklem):** `report`, `menu` tam geçti; `day_heat10`, `night_heat45`, `staff`, `rooms` sabit tuval aynası olduğundan E16/E25 (CSS metin aralığı/genişleme enjeksiyonu) ve kaydırma bölgesi odak bulguları verir; bunlar Unity çalışma zamanı arayüzünün değil, sabit boyutlu web aynasının sınırlarıdır (bkz. Ek A). Aynanın E5/E13/E28 bulguları giderildi.
- **Klavye:** Kabukta tüm denetimler Tab/Shift+Tab ile sırayla gezilir, `Space`/`Enter` düğmeyi basar, `Esc` Prototype panelini kapatır ve odağı geri verir; prototip kısayolları `Esc`, `Space`, `1/2/3` sayfa serbestken çalışır. Oyunda klavye kısayolları Help penceresinde listelenir; toplu taşıma, kopyalama ve satma için fare dışı yollar (Q/E, Ctrl+D, Delete, ok tuşları, Move düğmesi) vardır.
- **El ile heuristik inceleme:** Nielsen 10 (H1–H10), Dix et al. (öngörülebilirlik, tutarlılık, gözlenebilirlik, kurtarılabilirlik, görev uygunluğu) ve bilişsel yük C1–C10 kontrol edildi; §5 kararları bu ilkelere bağlandı.

**Bilinen sınırlamalar:** Unity UI Toolkit çalışma zamanı bir DOM/ekran okuyucu ağacı sunmaz; erişilebilirlik kazanımları görsel/renk/motor düzeyindedir, web aynasındaki ARIA yalnız önizleme ve denetim içindir. Metin aralığı/genişleme enjeksiyonu (E16/E25) ve RTL oyunun Unity tuvalinde uygulanmaz; oyun kendi "Large" yazı boyu kipini ve `TextFit` denetimlerini kullanır.

---

## 7. Bulgu izlenebilirliği

İlk doğrulama (`verify-ui` + elle inceleme) ve uygulanan değişiklikler:

| Bulgu (ilk ölçüm) | Şiddet | Yapılan değişiklik | Dosya |
|-------------------|--------|--------------------|-------|
| E3: kabuk düğme/select kenarı 1,86:1, kaydırıcı dolgusu 1,56:1 (eşik 3) | 2 (WCAG 1.4.11) | Kabuk denetimlerine `--line-strong` kenar; kaydırıcıya görünür çerçeve | `kabuk.css:27-36` |
| E5: dar pencerede yatay kaydırma (denetçi 320 px'de scrollWidth 445 ölçtü; 1024 px'de başlık 3 satıra kırılıyordu) | 2 (WCAG 1.4.10, yedek) | Masaüstü 1280+ için tek satır başlık; sarmalanan araçlar; ≤ 860 px'de tek sütun yedek + 16:9 sahne | `kabuk.css:18-60`; `index.html` viewport |
| E7: odak sırası yukarı zıplamaları (dy 360/752) ve 3 kez aynı düğme | 2 (WCAG 2.4.3) | DOM sırası header→main→nav; `iframe tabindex="-1"`; araç düğmelerine benzersiz `id`; ekran listesi kategoriyle süzüldü | `index.html:29-37`; `kabuk.js:9-40` |
| E21: `input#oyun` ve `a#ayri` sınırı yok; `iframe` odak göstergesi yok | 2 (WCAG 1.4.11/2.4.7) | Kaydırıcı ve bağlantıya çerçeve; `forced-colors` kuralları; iframe sekme sırasından çıkarıldı | `kabuk.css:27,73-78`; `index.html:30` |
| E22: `prefers-contrast` kuralı yok | 2 | Yüksek karşıtlık token'ları (metin ≥ 7:1, kenar ≥ 4.5:1; seçili düğme kenarı `ink`) | `kabuk.css:63-71`; `prototip.css:18-21` |
| E28: `h1` yok, `main` yok | 2 (WCAG 1.3.1) | Marka `h1`, `main#alan`, `nav#liste` + `h2` | `index.html:14-37` |
| E26: `toLowerCase()` (yerel ayarsız) | 2 | `toLocaleLowerCase("en-US")` | `prototip.js:310` |
| E27: `toFixed(1) + "%"` | 2 | `Intl.NumberFormat("en-US", { style: "percent" })` | `sahne.js:38, 352` |
| E23: 35 yarı saydam/geçici yüzeyin azaltılmış saydamlık yedeği yok | 2 | `/* web-only */` `@media (prefers-reduced-transparency: reduce)` opak yedekleri | `styles/Core.css` |
| Ham ekranlarda E5/E13 (scrollWidth 1928) ve E28 (`h1` yok) | 2 | Sabit `#sahne` çerçevesi (`overflow: clip`) + görsel gizli `h1` | `sahne.js:10-25` |
| Isı çubuğu en sıcak parça 2,37:1; ilerleme kırmızısı 1,85:1; düğme kenarı 1,70:1; hover kenarı 2,67:1 (elle kontrast hesabı) | 2–3 (WCAG 1.4.11) | `--heat-*`, `--line-strong`, `--card-over`, oyuk ray; token'lar düğme/seçenek/sekme/satır/kart/karo/satır stillerine uygulandı | `Tokens.uss`; `Core.uss`; `Hud.uss`; `SaveUI.uss`; `Staff.uss`; `VenueStats.uss`; `OldVenues.uss` |
| Prototype paneli klavyede odak taşımıyor, Esc ile kapanmıyordu; odaktaki düğmede `Space` hızı duraklatıyordu | 2–3 | Panel odak yönetimi, Esc, `aria-controls`, `aria-atomic`; kısayol koşulu | `prototip.js:73,104-118,729-739` |
| Liste 37 satırlık tek kuyruk, seçili durum `aria-current=""` (etkisiz) | 2 | 6 kategori + `aria-current="page"` + `aria-pressed` | `kabuk.js:9-34,74-80` |

---

## 8. Varsayımlar

- **Varsayım 1 (tema):** Oyunun tek teması koyudur ("Gece Arduvazı ve Kehribar"); açık tema ayrı bir ürün teması olarak istenmedi. Açık yüzey ihtiyacı oyunun krem kâğıt katmanıyla (gece defteri, gazete, rapor) karşılanır ve bu çiftler ayrı hesaplanır. Önizleme kabuğu da oyunla aynı koyu paleti kullanır; bunun yerine `prefers-contrast: more` ile yüksek karşıtlık sunulur.
- **Varsayım 2 (dil):** Oyuncuya görünen oyun yazıları İngilizce ve kısa kalır (ekip kararı); önizleme kabuğu geliştirici aracı olduğundan Türkçe kalır. RTL desteği ürün gereksinimi değildir; RTL testi yalnız taşma güvencesi olarak koşulur.
- **Varsayım 3 (platform — mobil kapsam dışı):** Oyun bir **masaüstü oyunudur**: 1280×720, 1440×900 ve 1920×1080 Unity penceresinde, fare + klavyeyle oynanır; dar pencere sınırı 1024×768'dir. Mobil öncelikli responsive düzen, 320/390 px telefon viewport'ları, dokunmatik hedef zorunluluğu (44 px), alt sekme çubuğu ve telefonda oynanabilirlik **kapsam dışıdır**. Önizleme kabuğu da masaüstü tarayıcı aracıdır; 860 px altındaki tek sütun kuralı yalnız yarım ekran/ dar pencere yedeğidir ve `verify-ui` aracının yeniden akış kontrolünü geçmesi için korunur. Oyun tarafında basılan yer kuralı `--press: 48px` ile 1080p biriminde (1280×720'de 32 px) uygulanır; bu bir fare hedefi rahatlığı ölçüsüdür.
- **Varsayım 4 (ekran listesi):** 37 önizleme ekranı 6 kategoriye ayrıldı; kategori adları ve dağılımı prototipin akışına göre seçildi. Yeni ekran eklenirse `kabuk.js` içindeki `KATEGORI` listesine yazılması yeterlidir; listede olmayan ekran otomatik "Diğer" kategorisine düşer.
- **Varsayım 5 (ikonlar):** Mevcut 104 adet 3B kil ikon ve 24×24 çizgi glif seti yeterli ve tutarlı bulundu; yeni ikon çizilmedi, yalnız kullanım boyutu/çerçevesi ve durumları netleştirildi. `Tools/make_icons.py` (Blender) ve `Assets/Resources/Icons/*` dokunulmadı.
- **Varsayım 6 (web-only):** Kabuk, prototip paneli, bildirim ve `sahne.js` düzeltmeleri yalnız tarayıcı içindir; Unity'ye taşınmaz. Unity'ye taşınan kazanımlar token değerleri, USS kenar/ray renkleri ve bunları kilitleyen `ContrastTests` vakalarıdır.
- **Varsayım 7 (yazı boyu):** Oyunda büyük yazı ihtiyacı mevcut "Text size: Large" ayarıyla (arayüz 1,3×, `Large.uss`, `More below`) karşılanır; ayrı bir kullanıcı metin aralığı ayarı Unity UI Toolkit için eklenmedi.
- **Varsayım 8 (kullanıcı):** Persona ve görev listesi `PERSONAS_*.md` olmadığından mevcut oyun akışı, ekran görüntüleri ve `docs/KARARLAR.md`den çıkarıldı; gerçek kullanıcı testi yapılmadı.

---

## 9. Kaynakça

[1] J. Nielsen, "Enhancing the explanatory power of usability heuristics," in *Proc. ACM CHI Conf. Human Factors in Computing Systems*, 1994, pp. 152–158.

[2] ISO 9241-210:2019, *Ergonomics of human–system interaction — Part 210: Human-centred design for interactive systems*, ISO, 2019.

[3] ISO 9241-110:2020, *Ergonomics of human–system interaction — Part 110: Interaction principles*, ISO, 2020.

[4] W3C, *Web Content Accessibility Guidelines (WCAG) 2.1*, W3C Recommendation, 2018.

[5] W3C, *Web Content Accessibility Guidelines (WCAG) 2.2*, W3C Recommendation, 2023.

[6] A. Dix, J. Finlay, G. D. Abowd, and R. Beale, *Human-Computer Interaction*, 3rd ed. Harlow, U.K.: Pearson, 2004.

[7] G. A. Miller, "The magical number seven, plus or minus two: Some limits on our capacity for processing information," *Psychological Review*, vol. 63, no. 2, pp. 81–97, 1956.

[8] W. E. Hick, "On the rate of gain of information," *Quarterly Journal of Experimental Psychology*, vol. 4, no. 1, pp. 11–26, 1952.

---

## Ek A — Bilinen Boşluklar

| # | Boşluk | Şiddet | Konum | Öneri |
|---|--------|--------|-------|-------|
| B1 | Unity UI Toolkit çalışma zamanında ekran okuyucu/ARIA ağacı yoktur; erişilebilirlik görsel, renk ve klavye düzeyindedir | 2 (platform sınırı) | Oyun arayüzü (Unity) | Oyun içi tüm bilgiyi metinle de veren tasarım sürdürülür; ileride UI Toolkit erişilebilirlik API'si geldiğinde duyuru katmanı eklenir |
| B2 | Ham ekran aynalarında (sabit 1920×1080 tuval) CSS metin aralığı (E16) ve %30 metin genişlemesi (E25) enjeksiyonu sabit enli üst şerit hücrelerini taşırır | 1–2 (ayna sınırı) | `screens/day_heat10.html`, `night_*`, `staff`, `rooms` | Unity'de kullanıcı metin aralığı enjeksiyonu yok; büyük yazı `Large.uss` + `TextFit` ile ayrıca sınanır. Ayna için gerçek çözüm sabit enli hücreleri esnetmek olurdu; bu HUD'un "sayı oynamaz" kuralını bozar |
| B3 | Statik taramada `E24` fiziksel yön uyarıları (çok sayıda `left/right/margin-left`) | 1 (bilgi) | `ui-export/styles/*.css` (Unity USS aynası) | Unity USS mantıksal yön özellikleri desteklemez; RTL ürün gereksinimi değil. Çalışma zamanı RTL taşma testi kabukta geçer |
| B4 | Azaltılmış saydamlık yedeği yalnız tarayıcı aynasında (`/* web-only */`); Unity çalışma zamanında `prefers-reduced-transparency` karşılığı yok | 1 | `ui-export/styles/Core.css` | Örtüler zaten koyu ve yazı kontrastı en kötü zeminde ≥ 4.5:1; ileride oyun içi "saydamlığı azalt" ayarı eklenebilir |
| B5 | 3B ikonlar yeniden çizilmedi; 104 ikonun tamamı tek tek kontrast ölçülmedi | 1 | `Assets/Resources/Icons/*.png` | İkonlar her zaman metin/ipucuyla desteklenir; yeni ikonlar için `Tools/make_icons.py` ortak ışık/ölçek kuralına uyar |
| B6 | `E17` (erişilebilir kimlik doğrulama) uygulanamaz: oyunda parola/OTP alanı yok | 0 | — | Değişiklik gerekmez |
| B7 | Gerçek kullanıcı testi yapılmadı; persona ve başarı ölçütleri tahminidir | 2 | Tüm arayüz | `/feza-hci:usability-eval-plan` ile 5 kullanıcılı küçük test; özellikle ısı/güven göstergelerinin anlaşılması ve çekmece taraması |
| B8 | Ekran görüntüleri ve doğrulama çıktıları repoya konmadı (`.feza/` ve `%TEMP%` dışında tutuldu) | 0 | — | İstenirse CI'da `verify-ui.mjs` koşulur ve çıktı artefakt olarak saklanır |
| B9 | `ui-export/oyun/*.webp` karşılaştırma görüntüleri Unity'den yeniden aktarılmadı; yeni kenar tonları (ör. `--line-strong`) bu eski görüntülerde görünmez | 1 | `ui-export/oyun/` | Unity'de **Casino > Arayüzü Web'e Aktar** + `python Tools/export_ui.py` çalıştırılınca tazelenir; `screens/` ve `styles/` zaten günceldir |
| B10 | Mobil/touch (320/390 px telefon viewport'ları, alt sekme çubuğu, dokunmatik 44 px hedef zorunluluğu, mobil öncelikli responsive düzen) ele alınmadı | 0 — **kapsam dışı** | Tüm ürün | Oyun masaüstü oyunudur (Varsayım 3). `verify-ui` mobil viewport'ları yalnız araç gereği koşar; kabuk dar pencere yedeğiyle bunları da geçer. Ürün mobil hedeflerse ayrı bir tasarım turu gerekir |

**Doğrulama özeti (bu teslim):**
- `python Tools/check_ui_export.py` → Temiz.
- `python Tools/export_ui.py geri` → Fark yok.
- `verify-ui.mjs ui-export/index.html` → Genel: OK (tüm otomatik/karma kriterler geçti; E9–E11, E17, E19–E20, E23, E26–E27, E29 elle/statik incelendi).
- `verify-ui.mjs --static ui-export` → Genel: OK; E23, E26, E27 temiz; E24 yalnız USS aynası fiziksel yön uyarıları (bilgi).
- Masaüstü görsel inceleme (Playwright, `index.html`): 1024×768, 1280×720, 1440×900, 1920×1080 → dört genişlikte de yatay kaydırma yok (`scrollWidth == clientWidth`); başlık 1280/1440/1920'de tek satır (65 px), 1024'te 3 satır (168 px) ve sahne 16:9 kalır; Prototype paneli 1280'de içeriği örtmeden sağ üstte açılır; koyu tema okunurluğu ve hiyerarşi temiz. Ekran görüntüleri `%TEMP%\feza-ui-hci\desk-*.png` ve `v6\*.png` altında tutuldu, repoya eklenmedi.
- Prototip akış testi (Playwright): menü → yeni oyun → zorluk → ilk gün → kart → eşya paneli → gün; gündüz → OPEN DOORS → gece → olay → sonuç → rapor → ertesi gün; kategori süzgeci, Boy/Yazı/Vakit/Isı, kaydırıcı yüzdesi, Prototype paneli (odak + Esc), Esc/Space/1-2-3 kısayolları → konsol hatası yok.
- Unity EditMode batchmode (6000.7.0f1): `ContrastTests` + zorunlu temel testler (`SaveTests`, `SaveSafetyTests`, `FirstNightTests`, `NightShiftTests`, `NightSimTests`) → **261/261 geçti** (ContrastTests 150, FirstNightTests 43, NightShiftTests 17, NightSimTests 31, SaveSafetyTests 7, SaveTests 13). Ek UI testleri (TopBar, TopBarGuests, UiKit, HudPolish, HudDetail, HudText, HudToast, Rail, TextSize, TextUnity, FixedSize, Drawer, ShopDrawer, ShopCard, LangScreen, MainScreenText, SettingsTabs, Capsule, ItemCard, StaffScreen, GoalPanel, HallPanel, DecorStyleUi) → **385/385 geçti**, 23 sınıf. Toplam 646 test, 0 hata; derleme hatası yok.

## Ek B — Terim Sözlüğü

**Oyun (İngilizce, oyuncunun gördüğü):**

| Kavram | Tek terim | Kullanma |
|--------|-----------|----------|
| Geceyi başlatan ana düğme | `OPEN DOORS` | Open / Start night |
| Gece sonu raporundan sonraki gün | `Next day` | Continue / Tomorrow |
| Önceki gecenin özeti | `Last night` | Previous night |
| Afiş seçimi | `Poster` | Flyer |
| Ana göstergeler | `Cash`, `Reputation`, `Heat`, `Mood`, `Customer trust` | Satisfaction, Happiness |
| Isı durumları | `Calm`, `Safe`, `Warm`, `Hot` | Low/High heat |
| Güven düzeyleri | `Low`, `Medium`, `High` | — |
| Sol ray pencereleri | `Map`, `Staff`, `Rooms`, `Venue`, `Loans`, `Ranking`, `Stats` | Employees, Bank, Leaderboard |
| Çekmece sekmeleri | `Tables`, `Machines`, `Bar and seating`, `Decor`, `Equipment`, `Floors and walls` | Shop, Furniture |
| Eşya kartı eylemleri | `Turn left`, `Turn right`, `Move`, `Copy`, `Sell`, `Sure? $X` | Delete, Remove |
| Bakım | `Durability`, `House rule`, `Look` | Condition, Style |
| Personel | `Team`, `Hire`, `Train`, `Fire`, `Skill`, `Loyalty` | — |
| Oda | `Rent`, `Yours`, `Level 1 of 3`, `Next:` | Upgrade / Owned |
| Mekân | `Upgrades`, `Look` | Appearance |
| Hedefler | `NEXT VENUE`, `GOALS`, `Reward:` | Mission, Quest |
| Kâğıt rapor | `Profit of the night`, `IN THE BLACK`, `IN THE RED`, `By day`, `Details` | — |

**Önizleme kabuğu (Türkçe, geliştirici aracı):**

| Kavram | Tek terim | Kullanma |
|--------|-----------|----------|
| Tek tek ekranlar | `Ekranlar` / `Ekran:` özeti | Sayfa, Görünüm |
| Ekran grubu | `Kategori` | Filtre, Grup |
| Çözünürlük | `Boy` | Çözünürlük |
| Yazı boyu | `Yazı` (`Normal`, `Large`) | Font |
| Gündüz/gece | `Vakit` (`Gündüz`, `Gece`) | Zaman |
| Isı varyantı | `Isı` (`10`, `45`, `85`) | Heat |
| Oyun görüntüsüyle karşılaştırma | `Oyundaki hâli` | Karşılaştır |
| Prototip paneli | `Prototype` | Demo, Simülatör |

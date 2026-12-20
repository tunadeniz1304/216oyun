# Oynanış Notları — r19 (proje sahibinin elle oynaması)

Tarih: 20 Aralık 2026 · Dal/commit: `feature/m01-tycoon-gecis` @ `e6fbd4e` (Unity editöründe elle oynandı) · Kaynak: proje sahibi (ham geri bildirim; aşağıdaki maddeler onun cümlelerinin kayda geçmiş hâlidir, yorum içermez).

Bu dosya bulguları kaydeder; düzeltme yapmaz. Kararlar `docs/DECISIONS.md` **D-30**'dadır. Düzeltme paketleri ayrı, taze fix ajanlarına verilir (`AGENTS.md` QA/fix ayrımı); fix PR'ları bulgu ID'sine (`PT19-xx`) atıf yapar.

## Kareler

| Kare | İçerik |
| --- | --- |
| `docs/qa/r19/pt19_character_closeup.png` | Gözlüklü, siyah takım elbiseli karakter, yakın kırpma (PT19-04). |
| `C:\Users\Berke\AppData\Local\Temp\claude\41eaabe915498fa1\22bc5fa4-3627-4d66-858a-96516068acdd\images\4.png` (1,2 MB; 1 MB sınırını aştığı için depoya kopyalanmadı) | 1. basamak mekân, Build Mode, PLAN paneli. Görünenler: nakit $450, gece 1, hedef kartı "Back Room Owner 1/1 · Fixer-Upper 0/1 · First Hire 0/1", plan başlığı "NOT READY · Assign a dealer first", durum çipleri "1 need dealer", "4 piles to clean", "Renovation optional", yerleştirilmiş Hi-Lo masası, bir bar taburesi, solda Wardrobe/Staff düğmeleri; zemin üç farklı döşemeden oluşuyor (ahşap, gri taş karo, mavi-beyaz halı), duvarlar kısmen sıvası dökük tuğla, kısmen ahşap panel. |

## Bulgular

Kategori: **hata** (beklenen davranıştan sapma) · **tasarım** (davranış/akış kararı) · **görsel** (sanat/arayüz kalitesi). Durum: **karar → D-30** (karar verildi, doküman D-30'da; kod ayrı paket) · **fix dalında, Unity doğrulaması bekliyor** (düzeltme `fix/m01-playtest-r19` dalında yazıldı; ayrı QA/doğrulama ajanı ve Unity'de elle doğrulanana kadar "çözüldü" sayılmaz) · **kapandı** (soru cevaplandı). Önceki durumlar "fix paketinde" ve "araştırılıyor" idi; 2026-12-20 itibarıyla güncellendi.

| ID | Kategori | Bulgu (proje sahibinin gözlemi) | Durum |
| --- | --- | --- | --- |
| PT19-01 | tasarım | **Perk seçimi:** Kumar oynamayla ilgili perk(ler) olabilir; öyleyse şimdilik kaldırılsın. *(Kod gözlemi: 6 perk var; yalnız `perk_daredevil` "mini oyunlarda bahis limiti iki katı" kumarla ilgili; diğer 5'i tycoon'a uygun.)* | karar → D-30 (Perk); **fix dalında, Unity doğrulaması bekliyor** (`fix/m01-playtest-r19`) |
| PT19-02 | tasarım | **Çöp temizleme:** Mekân alınınca çöp temizleme yalnız girişte olmalı. Facebook oyunlarındaki gibi, ilk girişte kendiliğinden tadilat/temizlik yaptırılıp oyuna başlanmalı. *(Kare: "4 piles to clean" çipi ve PLAN'daki temizlik adımı oyunu başlatmadan önce engel olarak duruyor.)* | karar → D-30 (A) |
| PT19-03 | hata | **"Done (Exit build)" basınca alttaki menü kapanmıyor.** *(Kök neden: `PlanPanelController.OnDoneRequested` yalnız yerleştirmeyi iptal ediyordu, BUILD MODE kurdelesini ve alt eylem çubuğunu kapatan yol yoktu. Düzeltme: ikisi birlikte kapanır; `68b5da6`.)* | **fix dalında, Unity doğrulaması bekliyor** (`fix/m01-playtest-r19`, `68b5da6`; D-30 Ek 6) |
| PT19-04 | hata / tasarım | **Karakter:** Ekran görüntüsündeki gözlüklü karakterin kim olduğu ve ne işe yaradığı anlaşılmıyor; oyuncunun yarattığı karaktere benzemiyor. | **karakter sorusu kapandı; figür kaldırma fix dalında, Unity doğrulaması bekliyor** (`fix/m01-playtest-r19`). Kimlik: dekor "ambient" güvenlik figürü (`chr_staff_security_0N`, `VenueCrowdPlanner.BuildAmbientAssignments`); gerçek personel de oyuncu avatarı da değil. Oyuncunun mekânda görünmesi ertelendi (BACKLOG). D-30 Ek 3 |
| PT19-05 | görsel | **Görsel kalite:** Assetler ve mekân çok kötü; assetler rastgele duruyor, duvarlar birbirinden farklı, zemin kötü. *(Kare: üç farklı zemin döşemesi yan yana; duvar parçaları farklı yükseklik/üslupta. Kod gözlemi: `VenueWallMetrics.cs` 18 duvar sprite'ı için ayrı genişlik, yüz yüksekliği ve eğim tablosu tutuyor; `VenueRoomRenderer.cs` zemin türü başına ayrı ölçek (0,1262 / 0,1432 / 0,1397 / 0,126) kullanıyor; yani parçalar ortak bir geometriye değil tek tek ölçülmüş sprite'lara bağlı.)* | karar → D-30 (E) |
| PT19-06 | görsel | **HUD/arayüz:** Çoğu kırpılmış; AI üretimi arayüzde ikonlar yerinden kaymış. Claude'a bırakılmadan, ekibin ihtiyacına göre ortak bir tasarım prensibinde buluşulup hepsinin ona göre yeniden yapılması isteniyor. | karar → D-30 (F) |
| PT19-07 | görsel / tasarım | **Duvar/zemin vizyonu:** CarTown, Baking Life gibi Facebook oyunlarındaki gibi; duvar ve zemin ızgara (grid) parçalarından oluşsun, oyuncu serbestçe obje yerleştirsin; assetler düzgün olsun. Mevcut zemin farklı/alakasız ve çirkin. | karar → D-30 (E) |
| PT19-08 | tasarım | **İlk personel:** Oyunun başında eleman almaya gerek var mı belirsiz; küçük mekânı kendimiz işletsek ya da ilk aşamada krupiye seviyesi değil daha tecrübesiz/ucuz elemanlar alınsa. | karar → D-30 (B) |
| PT19-09 | tasarım | **1. basamak içeriği:** Slot makinesi giriş seviyesinde olmalı mı belirsiz; mekânın ilk hali bitik göründüğü için çoğu şey sıfırdan olmalı gibi. | karar → D-30 (C) |
| PT19-10 | hata / tasarım | **Gece başlatamama (kilitlenme):** Para harcandı, "Assign a dealer first" durumu kaldı, görevler tamamlanamadı; oyuncu geceyi nasıl başlatacağını bulamadı. Çözüm: ilk gece öğreticisi bazı şeyleri zorunlu aldırsın ya da başka çözüm. *(Kare: nakit $450; başlangıç $3.000 idi.)* | karar → D-30 (D) |
| PT19-11 | genel | **Genel:** Mevcut hal tatmin etmiyor; ciddi revize gerek. | D-30 ve `docs/MODULES.md` (M13, M14, M15) |

## Eşleme (bulgu → karar → modül)

| Bulgu | D-30 | Modül (`docs/MODULES.md`) |
| --- | --- | --- |
| PT19-01 | Perk | M02 |
| PT19-02 | A | M15 (çöp mekaniğinin kaldırılması + ara sahne); M04 (tadilat satın alımları) |
| PT19-03 | — (hata) | M10 (modal/menü kapatma) — ayrı fix paketi |
| PT19-04 | Ek 3 (kapandı) | Yok (dekor figür kaldırıldı; avatar ertelendi). M07: "Güvenlik / fedai" personel rolü etkilenmez |
| PT19-05, PT19-07 | E | M13 |
| PT19-06 | F | M14 (üretim), M10 (uygulama ve erişilebilirlik) |
| PT19-08 | B | M15, M05 (çırak maaşı), M07 (görünüm) |
| PT19-09 | C | M05 (basamak kapısı ve denge), M04 (katalog) |
| PT19-10 | D | M15 |

## Fix dalı durumu ve açık tanı (2026-12-20)

- **Dal:** `fix/m01-playtest-r19`; commit'ler `ee9c983`, `68b5da6`, `51cb6d2` (PT19-03 düzeltmesi: `68b5da6`). PT19-01 (perk), PT19-03 (Done) ve PT19-04 (güvenlik figürü) bu dalda ve **Unity doğrulaması bekliyor**; fix ajanı kendi PR testleri dışında "görsel doğrulandı" demez (`AGENTS.md`).
- **M01-QA2-01** (iki PlayMode kapat-düğmesi testi; `docs/MODULES.md` M01): **kök neden kanıtlanamadı.** Ana hipotez: `FocusNavigator.TrapBackground` kapat düğmesini `interactable=false` bırakıyor (**kanıtsız hipotez**). Unity'de eklenen tanı mesajı ile netleşecek; hipotez doğrulanmadan düzeltme yazılmaz.

## Test edilemeyenler / sonraki oynanış

Bu oturumda gece açılamadığı için (PT19-10) gece fazı, rapor ve sonrası görülmedi. İlk insan kapısı senaryoları (M15) bu boşluğu kapatır.

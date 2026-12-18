# His Geçişi — Tier 1 Gece Dikey Dilimi (animasyon önce)

Tarih: 18 Aralık 2026 · Karar: kullanıcı "animasyonlarla uğraşalım" dedi; QA cilası beklemede.
Amaç: Tier 1 (Back Room) tek gecesini canlı hissettirmek; önce/sonra videosu ile değerlendirmek. İlk tur **yeni sanat istemez** — hareket kodla (prosedürel) verilir.

## Mevcut durum (kod)

- `UI/Build/CustomerView.cs`: kapı → koltuk düz çizgide `MoveTowards` kayma; tek yürüme sprite'ı + opsiyonel oturma sprite'ı; adım/zıplama/eğilme yok.
- `UI/Effects/CrowdLife.cs`: oturan chibi için ±2 px / 1.8 sn idle bob, ±1.4° salınım; 3.5–7 sn'de "+$15" balonu.
- `UI/Build/StaffView.cs`: personel tamamen statik.
- `UI/Build/VenueCrowdController.cs`: gece kalabalığı yaşam döngüsü, koltuk eşleme, masa durum balonları.
- Build'de Gece 1 açılmıyor (RB18-01) → gece animasyonu videoda görülemez; önce düzeltilir.

## Ortak kurallar (tüm paketler)

- Ayarlar → **Reduce Motion** açıkken genlikler ≥%80 azalır ya da kapanır (mevcut A11y ayarını oku).
- Hiçbir paket oyun mantığını/ekonomiyi değiştirmez; yalnız görsel.
- Sabitler tek yerde (`CrowdLifeMath` benzeri saf statik sınıf) + EditMode testi (eğriler saf fonksiyon).
- Doğrulama: smoke build + oyun içi kare kaydı (`-recordframes 15`) videosu; görsel değerlendirmeyi orkestratör yapar.

## Paketler

| ID | Paket | Dosyalar | Kabul | Bağımlılık |
|---|---|---|---|---|
| FP-0 | RB18-01: build'de Gece 1 "1 pile to clean" ama görünür çöp yok / temizlenemiyor | Plan readiness + çöp yerleşimi kodu (ajan bulur) | Smoke build'de `night prep ready [tier1-night1]` PASS, gece açılır | — |
| FP-1 | **Yürüyüş hissi**: hareket ederken adım zıplaması (~4 px, ~2.5 adım/sn), adımda hafif squash/stretch, ±4° yalpalama, gölge zıplamayla küçülür; varışta "oturma" squash'ı; izometrik iki bacaklı yol (önce bir eksen, sonra diğeri) düz çapraz kayma yerine; hız varyasyonu (müşteri başına ±%15) | `CustomerView.cs`, `CrowdLife.cs` (+ yeni saf matematik), EditMode testi | Videoda müşteriler "yürüyor" görünür; Reduce Motion'da sakin | — |
| FP-2 | **Personel canlılığı**: krupiye idle sway + 4–7 sn'de bir "dağıt" jesti (öne eğilme + masaya kart/çip parçası fırlatma); garson bar↔masalar arası devriye yürüyüşü (FP-1 yürüyüş eğrisini kullanır) | `StaffView.cs` + yeni `StaffLife.cs` | Krupiye ve garson hareketli | FP-1 eğrileri (aynı saf sınıf) — FP-1 sonrası |
| FP-3 | **Müşteri tepkileri**: kazanınca zıplama + kollar (scale pop) + duygu balonu, kaybedince çökme; masa bazlı | `VenueCrowdController.cs`, `CrowdLife.cs` | Gece içinde görünür tepkiler | FP-1 |
| FP-4 | **Masa hayatı**: aktif masada kayan çip/kart parçaları, slot ışığı yanıp sönme, gelir anında masa üstünde yükselen "+$X" | yeni `TableLifeFx.cs` + `VenueCrowdController.cs` kancası | Masalar "oynanıyor" görünür | FP-3 (aynı controller) |
| FP-5 | **Atmosfer**: neon tabela nabzı, masa üstü sıcak ışık havuzu titreşimi, ince duman parçacıkları | `TierLightRig.cs` (+ yeni parçacık) | Ortam canlı; FPS düşmez | — |
| FP-6 | **Ses** (ayrı iz): ortam döngüsü, çip/kart/slot/kazanç sesleri gerçekten çalıyor mu denetle, eksikleri bağla | `AudioManager.cs` + çağrı noktaları | Gece boyunca ses var | — |

## Sıra

1. Paralel: **FP-0**, **FP-1**, **FP-5** (dosyalar çakışmaz).
2. Sonra: FP-2, FP-3 → FP-4. FP-6 ayrı iz.
3. Her dalga sonrası: smoke build + video → orkestratör görsel değerlendirme → kullanıcıya önce/sonra videosu.

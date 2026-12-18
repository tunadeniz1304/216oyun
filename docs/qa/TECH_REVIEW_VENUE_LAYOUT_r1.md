# Mekân düzeni ve dekoratif kalabalık · Teknik inceleme r1

`3d9b346` üzerine çalışma ağacındaki FP-B ve P-C farkı incelendi. P0 sayısı 0, P1 sayısı 1. Üretim kodunda bu iki paketin kabulünü bozan ek bir durum saptanmadı. Bu inceleme Reviewer kararı içermez.

## TECH1-01 · P1 · [Kod][Test] T1 Bar iç hücre testi eski konuma bağlı

- **Kanıt** — `Assets/_Project/Tests/EditMode/RP1/VenueLayoutMathTests.cs:319–324,394–412` içindeki `Ambient_FillsOnlySafeInteriorCells_EvenBeforeGuestsArrive`, 100 figür ister ve Bar için y=0…2 aralığını kabul eder. `Assets/_Project/Scripts/Simulation/VenueLayoutDefaults.cs:346,521` Bar başlangıcını (10,0), boyutunu 6×5 belirler. `VenueCrowdPlanner.cs:904–917,943–959` iç hücreler bitene kadar seçime devam eder. İki odanın en çok 60 iç hücresi vardır. Bar'ın (11,3)…(14,3) hücreleri boştur ve kapı, eşya, engel ya da rulet koltuğu rezervasyonuna girmez.
- **Etki** — FP-B ile P-C birlikteyken test geçerli y=3 hücrelerini reddeder ve dış y=0 satırını kabul eder. EditMode çıkış ölçütü #2 etkilenir. İlgili maddeler VEN-V-04, VEN-M-01 ve VEN-M-15.
- **WP-TECH-01** — Testte her iki odanın iç sınırını yerleşimden türet. T1 Bar için x=11…14, y=1…3 olmalı. Aynı testi kapı, engel ve koltuk kontrollerini koruyarak çalıştır.

## Diğer kontroller

| Alan | Sonuç |
|---|---|
| Dış hat ve sahiplik | [Kod] Kaynaktaki oda kökleri ve boyutlarıyla bağımsız hücre hesabında T1/T2/T3 için 16/256/512 sahiplik maskesi tarandı. Örtüşme yok. Tam planda NW/NE kenarları sırasıyla 12/16, 18/18 ve 19/22 hücre. Ana salon tek başına sahipken sol 8, sağ 10 hücre ve ana kapı (5,0). `VenueWallPlanner.cs:49–75,121–174` ve `UI/Build/VenueRoomRenderer.cs:345–397` sahipsiz zemini hesaba katar, bu odaya duvar veya açıklık üretmez. |
| Kayıt ve başlangıç | [Kod] `Core/Contracts/VenueState.cs:30–56` eşya ve engelleri oda içinde saklar. Taşınan kökler kayıt alanlarını değiştirmiyor. `VenueLayoutDefaults.cs:377–405` küçük eski odaları içerik sığıyorsa büyütür. `VenueRoomRenderer.cs:310,351–358` ve `VenueCrowdPlanner.cs:841–857` aynı boyut sınırlarını kullanır. |
| Plan ve karar | [Kod] `UI/Build/VenueCrowdController.cs:167–228,478–486` ve `VenueCrowdPlanner.cs:800–832` uyarınca aynı yerleşimde Plan üst sınırı 1/2/3 figürdür. Yer daralırsa sayı da azalır. Karar sırasında gece sürer. Varışlar değiştiğinde listenin sonundaki nesnelerin görünürlüğü değişir. |

Dayanaklar `ARCHITECTURE.md` §0, §2.5, §8, §9 ve `QA_EXIT_CRITERIA.md` §3. [Canlı] Unity, EditMode ve gerçek kayıt yükleme çalıştırılmadı. Piksel düzeyinde örtüşme ve hareket doğrulanmadı. Devam eden rota işi kapsam dışıdır.

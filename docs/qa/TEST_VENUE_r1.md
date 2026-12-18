# Mekân EditMode sonuçları · r1

18.12.2026 · Unity 6000.7.0f1, PID 29412. **106 testin 101’i geçti, 5’i başarısız oldu, atlanan yok.** Açık tek sahne `Venue` koşu öncesinde ve sonrasında temizdi. EditMode doğrulandı.

## Hedefli koşu · 12.43.26–12.43.38

12.42.52–12.42.56 arasında yenilenen `Library/ScriptAssemblies/HouseEdge.*.dll` dosyaları kullanıldı. `Logs/Editor.log:25161,25293` derleme ve yüklemenin başarılı olduğunu gösteriyor. Koşu sırasında 12.43.34–12.43.36 arasında denetleyici ve üç test dosyası tekrar değişti. Aşağıdaki sonuçlar yalnız yüklenen sürüm için geçerlidir.

Ham kanıt dizini `%TEMP%\opencode\qaVenue1\logs\`. Her satırın dosya adı ilk sütundaki sınıf adına `.json` eklenerek bulunur.

| Sınıf | Başarılı / toplam | Bulgu |
|---|---:|---|
| WP8.VenueCrowdSpriteBindingTests | 6 / 6 | TEST1-01 geçti |
| WP8.VenueCrowdLifecycleTests | 1 / 3 | TEST1-03, TEST1-04 |
| RP1.VenueWallPlanTests | 8 / 8 | |
| RP1.VenueLayoutMathTests | 13 / 14 | TEST1-05 |
| WP4.IsometricGridMathTests | 8 / 8 | |
| WP4.PlacementPlanTests | 20 / 20 | |
| WP8.VenueArtIntegrationTests | 12 / 12 | |
| WP8.VenueVisualPlannerTests | 15 / 17 | TEST1-06, TEST1-07 |
| RP3.VenuePlanPolishTests | 12 / 12 | |
| WP4.VenueMetricsTests | 6 / 6 | |

### Başarısız testler [Log]

Satırlar koşudaki derlemenin hata izinden gelir. Her satırdaki beklenen sonuç aynı testin yeniden koşumunda sağlanmalı.

| ID | Test ve satır | Beklenen | Gözlenen |
|---|---|---|---|
| TEST1-03 · VEN-M-03 | `OpenDecisionOpen_KeepsStaffAndCustomerObjects_IdentityAndPosition` 99 | Gece açılınca 4 müşteri | 0. Karar geçişindeki kimlik kontrolüne ulaşılamadı. |
| TEST1-04 | `Ambient_PlanAndNight_OnlyToggleTailAcrossArrivalsAndDecision` 167, 180 | İlk varıştan sonra 6 dekoratif figür | 7 |
| TEST1-05 | `Ambient_FillsOnlySafeInteriorCells_EvenBeforeGuestsArrive` 412 | Bütün figürler salonun veya barın iç hücresinde | (11, 3) dış hücre |
| TEST1-06 | `Plan_DistributesCustomersRoundRobinAcrossActiveTables` 113 | Aktif masalarda 4 müşteri | 0 |
| TEST1-07 | `Plan_CapsVisibleAtCapacityAndQueuesRest` 134 | 25 varışta 10 müşteri görünür | 0 |

Bu koşu tam EditMode çıkış ölçütünü veya PlayMode'da karar kartı geçişini doğrulamıyor.

## İlk yenileme · ara durum

**TEST1-02 [Log]** Rota kodu yazılırken yapılan `Assets/Refresh` sonrasında derleme üç hatayla durdu. `Logs/Editor.log:24767–24769` iki CS0117 hatasını `VenueCrowdController.cs:350` satırında eksik `DoorOffsetX` ve `DoorOffsetY` üyeleri için, bir CS0103 hatasını `VenueCrowdPlanner.cs:220` satırında eksik `BuildFloor` için kaydetti. Sonraki yenilemede bu derleme engeli kalktı.

## Sonraki tam tur için komut

Bu komut ilk turda çalıştırılmadı. Kaynak değişiklikleri tamamlanınca yenilemeyi ve derleme günlüğünü doğrula. Proje, PID, port, temiz sahne ve EditMode kontrollerini yapan yerel betiğe boş sınıf filtresi verilir. `TestRunnerService.cs:82–90` bu durumda ad filtresi kurmaz. Başarısız ve atlanan testler ayrıca listelenir. Paket zaman aşımı 10 saniyedir. Zaman aşımı veya sıfır sonuç başarı sayılamaz. Yeni koşu başlatmadan önce öncekinin tamamlandığını doğrula.

```powershell
$ErrorActionPreference = 'Stop'
$p = Join-Path $env:TEMP 'Invoke-VenueUnity.ps1'
if ((Get-FileHash -LiteralPath $p).Hash -ne '23FCE02981969D9322E0F987AD9755BB1FEC2429AB14BD2F2A6C5E9F4CA7DC16') { throw 'Betiği yeniden incele' }
$invokeVenue = [scriptblock]::Create([IO.File]::ReadAllText($p))
$result = & $invokeVenue Tests '' | ConvertFrom-Json
if (!$result.success -or !$result.results.Count) { throw 'Tam koşu sonucu alınamadı' }
$file = Join-Path $env:TEMP ('venue-editmode-' + (Get-Date -Format 'yyyyMMdd-HHmmss') + '.json')
$result | ConvertTo-Json -Depth 16 | Set-Content -LiteralPath $file -Encoding UTF8
$file
$result | Select-Object message, passCount, failCount, skipCount
$result.results | Where-Object { $_.state -ne 'Passed' } | Select-Object fullName, state, message, stackTrace | Format-List
```

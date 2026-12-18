# Mekân EditMode sonuçları · r2

18.12.2026 · Hedefli **55/55 geçti**. Tam turda 1408 testin 1379’u geçti, 10’u başarısız oldu. Yalnızca `Explicit` işaretli iki MonteCarlo sınıfı atlandı (8 + 11). QA çıkış ölçütü #2 karşılanmadı.

Ham kanıtlar `%TEMP%\opencode\qaVenue2\logs\all.json` içindeki `results` dizisinde. Hata satırları `Assets/_Project/Tests/EditMode/` altındadır.

## Tam tur bulguları [Log] · 12.46.07–12.46.15

| ID | Test ve satır | Başarısızlık |
|---|---|---|
| TEST2-01 | UXDEF/Fix23R10VisualTests.cs:340 · InstantEventPin_Fix25cProjectsMainHallCenterToSameReferencePointAtAnyCameraResolution | Ana salonun yatay hedefi 620–850 beklenirken 909,257 ölçüldü. |
| TEST2-02 | UXDEF/GeneratedPanelTests.cs:134 · PlanContextHint_FitsWhenStatusChipIsHidden | Çipli prefab genişliği 260 ± 0,01 beklenirken 262 ölçüldü. |
| TEST2-03 | WP4/ItemSpriteCatalogTests.cs:351 · Catalog_NoOrphanSpriteStems | `bar_shelf_bottles` ve `stage_podium_decor` için katalog karşılığı bulunamadı. |
| TEST2-04 | UIS/P12MenuArtIntegrationTests.cs:104 (3), UIS/P12ThemeArtIntegrationTests.cs:168 (1), W3/P11CP12NarrativeArtIntegrationTests.cs:99 (3) | Yedi importer denetiminde beklenmeyen `script: {fileID: 21037` kaydı bulundu. |

TEST2-04 için ilk başarısız anahtarlar `bgd_menu_main_balanced_a`, `ui_icon_origin_dock_rat_a`, `ui_settings_res_low_a`, `ui_plan_theme_card_coffeehouse_a`, `cut_opening_night_tier1_2`, `ui_newspaper_blank_a`, `ui_newspaper_photo_harbor_a`. Dört bulgu da #2 için engel. Önceki tam turla kıyas yapılmadı. Bu hataların hangi değişiklikten kaynaklandığı belirlenmedi. Doğrulama için ilgili altı sınıf ve tam EditMode turu tekrar geçmeli.

## Hedefli tekrar [Log] · 12.45.51–12.45.58

Her sınıfın ham sonucu `all.json` ile aynı dizinde, ilk sütundaki ada `.json` eklenerek bulunur.

| Sınıf | Geçen / toplam | r1 tekrar kontrolü |
|---|---:|---|
| WP8.VenueVisualPlannerTests | 24 / 24 | TEST1-06 ve TEST1-07 geçti. Yedi rota vakası geçti. |
| WP8.VenueCrowdLifecycleTests | 5 / 5 | TEST1-03 ve TEST1-04 geçti. Derinlik ve kapıya dönüşün iki varyantı geçti. |
| RP1.VenueLayoutMathTests | 14 / 14 | TEST1-05 geçti. |
| WP8.VenueArtIntegrationTests | 12 / 12 | Tam turda da geçti. |

Tam turda r1 kapsamındaki diğer sınıflar da geçti. WP8.VenueCrowdSpriteBindingTests (6), RP1.VenueWallPlanTests (8), WP4.IsometricGridMathTests (8), WP4.PlacementPlanTests (20), RP3.VenuePlanPolishTests (12) ve WP4.VenueMetricsTests (6) ile birlikte bu on sınıfta **115/115** geçti. Bu sayı tam turun içindedir. Atlananlar WP3.MonteCarloTests (8) ve WP3.Wave2MonteCarloTests (11). Zaman aşımı olmadı.

## Oturum ve kaynak kontrolü

Unity 6000.7.0f1, PID 29412, proje yolu ve 8090 portu eşleşti. Aynı dizindeki `before.json` ve `after.json` tek açık sahnenin Venue, kaydedilmemiş değişiklik olmadığını ve Editor’ın EditMode’da kaldığını gösteriyor.

İlk `Assets/Refresh` sırasında test kaynakları değiştiği için yenileme tekrarlandı. `VenueCrowdPlanner.cs` 12.44.23, `HouseEdge.Runtime.dll` 12.45.05, `VenueVisualPlannerTests.cs` 12.45.04, `VenueCrowdLifecycleTests.cs` 12.45.06 ve son `HouseEdge.Tests.EditMode.dll` 12.45.31 tarihli. Koşu sonrasında daha yeni C# kaynağı bulunmadı. `Logs/Editor.log:26160,26293,26396,26415` iki başarılı derleme ve yeniden yüklemeyi, 27068 Venue'ya dönüşü gösteriyor. Derleyici hatası yok. UAL0010 ve UAL0013 yanında 26161'de `StreetMiniTableView.cs:450` için kullanılmayan `ChipSelected` olayı uyarısı (CS0067) var. PlayMode, ekran karesi ve tam QA çıkışı değerlendirilmedi.

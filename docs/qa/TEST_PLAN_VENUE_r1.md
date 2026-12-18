# Mekân düzeltmeleri için EditMode doğrulama planı · r1

18.12.2026 12.33 · Yalnız yerel süreç, port ve kaynak dosyaları incelendi. Editor'a istek gönderilmedi. Test, sahne yenileme veya görsel doğrulama yapılmadı.

## Açık Editor

- `C:\Users\ahmet\Desktop\git_projeler\216oyun\Library\EditorInstance.json` Unity 6000.7.0f1 ve PID 29412 gösteriyor. `Get-NetTCPConnection -State Listen -OwningProcess 29412` çıktısında `127.0.0.1:7800` ve `[::1]:8090` bu sürece ait. PID ve portları işlem öncesi yeniden eşleştir.
- `ProjectSettings/McpUnitySettings.json` ve kurulu `com.gamelovers.mcp-unity@d572dc88f1b9/Editor/UnityBridge/McpUnityServer.cs:373-380,432-437` uyarınca yerel WebSocket adresi `ws://localhost:8090/McpUnity`. Native istemci ve Basic kimlik doğrulaması kullanılır. Kullanıcı adı `mcp-unity`, proje içindeki `Library/McpUnity/bridge-token` değeri gizli tutulmalı. 7800 protokolü doğrulanmadı.

## Sıralı çağrılar

1. `{"id":"mode","method":"get_play_mode_status","params":{}}` ve `{"id":"scene","method":"get_scene_info","params":{}}` ile `isPlaying=false` ve açık sahnelerde `isDirty=false` kontrol edilir. Koşullar sağlanmıyorsa durulur.
2. **Yalnız sahne düzeltmesi için** gerektiğinde `{"id":"bind","method":"execute_menu_item","params":{"menuPath":"House Edge/Build/Refresh Venue Crowd Sprites"}}` çağrısı kullanılır. `Assets/_Project/Scripts/Editor/SceneBuilder.Venue.cs:261-318` yalnız Venue kalabalık dizilerini doldurur. Temiz sahneyi kaydeder. Önceden değişmiş Venue'yu bellekte değiştirip kaydetmez. İşlem sonrası sahne farkı kontrol edilir.
3. **TEST1-01 · VEN-V-01 [Kod]** `{"id":"t","method":"run_tests","params":{"testMode":"EditMode","testFilter":"HouseEdge.Tests.WP8.VenueCrowdSpriteBindingTests"}}` ile 6 test beklenir. `Assets/_Project/Tests/EditMode/WP8/VenueCrowdSpriteBindingTests.cs:143` doğrudan diskteki sahneyi okur. Hedef 6 başarılı, 0 hata, 0 atlanan.
4. Diğer sınıflar için `testFilter` sırasıyla `HouseEdge.Tests.RP1.VenueWallPlanTests`, `HouseEdge.Tests.RP1.VenueLayoutMathTests`, `HouseEdge.Tests.WP4.IsometricGridMathTests` ve `HouseEdge.Tests.WP4.PlacementPlanTests` yapılır. Paket `Editor/Services/TestRunnerService.cs:74-90` tek tam ad kabul eder. Zaman aşımı 10 saniye. Sonuç alınamaması veya sıfır test başarı sayılmaz.

## Açık kalanlar

Canlı bağlantı, derleme durumu ve sonuçlar teyit edilmedi. Hedefli testler tam EditMode kapsamını veya Play sırasında sıfır placeholder ve Plan imleç hizası koşullarını kanıtlamaz. Bunlar ayrı doğrulama gerektirir.

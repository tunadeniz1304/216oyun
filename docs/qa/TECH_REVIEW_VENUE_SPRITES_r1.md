# Mekân kalabalığı teknik incelemesi · r1

`fix/mekan-gorsel-hareket` · `3d9b346` üzerine yerel FP-A değişiklikleri · 3 P1, 0 yeni P0. İnceleme statiktir. Reviewer kararı verilmedi.

| ID | Kanıt ve etki | Düzeltme ve kabul |
|---|---|---|
| TECH1-01 · P1 [Test] | `VenueCrowdSpriteBindingTests.cs:115–126` bağlayıcıyı `IProcessSceneWithReport` uygulayan sınıflarda arıyor. `VenueCrowdSpriteBinder.cs:23,37` yalnız `AssetPostprocessor` türevi. Tür araması boş kalır. | `TypeCache` aramasını gerçek taban sınıfa göre yap. `OnProcessScene(Scene, SceneImportContext)` girişini de sınayarak eksik pozların tam adıyla çözüldüğünü doğrula. |
| TECH1-02 · P1 [Kod/Test] | `Venue.unity:1809–1831` GUID taramasında 6 müşteri ve 15 personel bağlı. 6 ayakta misafir, 7 personel pozu ve 5 oturma pozu eksik. `VenueCrowdSpriteBindingTests.cs:143–196` diskteki YAML'ı doğrudan okuduğundan bu sahnede başarısız olur. Bağlayıcı işlenen kopyayı güncelliyor. | VEN-V-01 için sahne sahibi `SceneBuilder.Venue.cs:273–318` yenileme komutuyla dizileri kaydetmeli. Beklenen 17 müşteri ve 22 personel. Sahne testinde eksik anahtar kalmamalı. |
| TECH1-03 · P1 [Kod] | `VenueCrowdController.cs:77–79,527–529,603–607` etkinleşirken sözlüğü kuruyor ve doluysa yenilemiyor. `VenueCrowdSpriteBinder.cs:55–59` ile `SceneBuilder.Venue.cs:261–270` yalnız dizileri yazıyor. Önceden çözümleme yapılmış bir denetleyici bağlandıktan sonra da eski pozları kullanır. | Her bağlamadan sonra sprite sözlüğünü ve eksik anahtar kayıtlarını sıfırla. Eski dizilerle önce bir poz çöz, aynı denetleyiciyi bağla, aynı pozun artık birebir döndüğünü test et. |

**Eski sahne.** `VenueCrowdController.cs:640–692` ile mevcut GUID'ler karşılaştırıldığında 13 ayakta poz rol tabanına düşüyor. Eksik 5 oturma pozunda `CustomerView.cs:155–159` yürüyüş görselini koruyor. VEN-M-01 hareket ölçütleri açık. `VenueCrowdController.cs:200–247` hâlâ sayıya göre tüm figürleri yeniden kuruyor, misafirin başlangıç ve hedef konumları aynı. Plan sayısı ayrı hesaplanmıyor.

**Sınırlar.** ARCHITECTURE §0, §2.5, §8, §9 kapsamında yeni durum, RNG veya kayıt değişikliği yok. Unity 6000.7.0f1 yerel API üstverisinde bağlayıcının yöntem türleri mevcut. İki izlenen C# dosyasında `git diff --check` temiz. Derleme ve EditMode çalıştırılmadı. [Canlı] Sahne işleme sırası ve sıfır yer tutucu koşulu doğrulanmadı.

# M01 QA r3 (issue #184 / HE-12)

> **Tarih:** 2026-12-22 · **Sınanan sürüm:** `main` `f12d359` · Unity 6000.7.0f1
> **Kapsam:** yalnız bulgu; kod ve asset değişmedi. Kriter kaynağı: `docs/MODULES.md:123`.
> Log, test xml'i ve kareler repoya konmadı; aşağıda dosya adıyla anılır.

## Özet ve karar

**Karar: M01 henüz kapatılamaz.** Oyun akışı, testler ve migrasyon çalışıyor; oyuncunun gördüğü bir M01 hatası bulunmadı. Üç kabul maddesi KALDI:

- **K01:** kabul grep'i `[Obsolete]` olmayan 8 satır daha döndürüyor.
- **K06:** Rebuild izlenen dosyalarda fark üretmiyor, ama 6 yeni `.meta` üretiyor. Açık PR #293 birleşince kapanması beklenir.
- **K09:** kod, DECISIONS D-29'a uyuyor; `MODULES.md` kural 1 eski. Belge düzeltmesi yeter.

K15'in "iki kez Play" kısmı insan kapısında.

| | Sayı |
| --- | --- |
| GEÇTİ | 12 (K02–K05, K07, K08, K10–K14, K16) |
| KALDI | 3 (K01, K06, K09) |
| İNSAN KAPISI | 1 (K15) |

## Kabul tablosu

| # | Madde | Durum | Kanıt |
| --- | --- | --- | --- |
| K01 | Kabul grep'i yalnız `[Obsolete]` bildirimlerini döndürür | **KALDI** | 9 satır döndü; yalnız `Enums.cs:288` işaretli. Bkz. M01-QA3-01. |
| K02 | Street sahnesi, 2 prefab, 3 sokak oyunu ve 2 sokak kilometre taşı asset'i yok | **GEÇTİ** | 8 yolun hiçbiri diskte yok. |
| K03 | Derleme 0 hata | **GEÇTİ** | Derleme çıktısı: "Successfully recompiled all scripts with 188 warning(s)", hata yok. |
| K04 | EditMode yeşil | **GEÇTİ** | İki koşu da: toplam 1638, geçen 1619, kalan 0, atlanan 19. Atlananların hepsi `MonteCarloTests` / `Wave2MonteCarloTests`. |
| K05 | PlayMode yeşil | **GEÇTİ** | İki koşu da 13/13. |
| K06 | Rebuild ×2 = 0 diff | **KALDI** | Bkz. M01-QA3-08. |
| K07 | Build Settings'te 4 sahne | **GEÇTİ** | `EditorBuildSettings.asset`: MainMenu, CityMap, Venue, CareerSummary; dördü de etkin. |
| K08 | Yeni oyun: MainMenu → karakter → CityMap, $3.000 | **GEÇTİ** | Duman logu sırayla `mainmenu NewGame click`, `character panel open`, `citymap scene after confirm` PASS. `08_citymap.png`: CASH $3,000, NIGHT 1. Ardından `BuyButton` ve `venue scene` PASS. |
| K09 | Migrasyon kural 1 (sokak verisi, IOU, 3 kilometre taşı kaydı silinir) | **KALDI (belge)** | Sokak verisi, IOU ve iki sokak taşı siliniyor; `first_venue` bilerek kalıyor. Bkz. M01-QA3-03. |
| K10 | Kural 2: mekânlı kayıt kaldığı yerden sürer | **GEÇTİ** | `MigrateV2ToV3_VenueSave_KeepsNightCashAndVenue_ClearsStreetData` geçti. |
| K11 | Kural 3: mekânsız kayıt $3.000, 1. gece, CityMap | **GEÇTİ** | `MigrateV2ToV3_StreetStageSave_StartsOnCityMapWith3000AtNight1` geçti. |
| K12 | Kural 4: validator geçer; başarısız migrasyon reddedilir, log yazılır | **GEÇTİ** | Ret: `Migrate2To3_NullEnvelopeOrState_IsDeclined`, `Load_MigrationThatDoesNotAdvanceVersion_IsRejected` geçti. Log yalnız koddan görüldü (`SaveManager.cs:100`), test etmiyor: M01-QA3-05. |
| K13 | Üç v2 kaydı için migrasyon testleri | **GEÇTİ** | Sokak ($450, 5. gece) K11 testinde; mekânlı 12. gece ve açık IOU aynı K10 testinde. `first_venue` farkı K09'da sayıldı. |
| K14 | QA2 madde 1: kapat düğmesi testleri | **GEÇTİ** | `ModalCloseMatrixTests` 9/9 (`StaffPanel_…`, `WardrobeShopPanel_…` dahil), `ClickabilityAuditTests` 4/4. |
| K15 | QA2 madde 2: Domain Reload kapalıyken statik sızıntılar | **İNSAN KAPISI** | `DomainReloadStaticsATests` 4/4, `BTests` 2/2, `CTests` 2/2 geçti. Testler sıfırlama metodunu çağırıyor; gerçek iki Play oturumu denenmedi. Bkz. M01-QA3-06. |
| K16 | `StaleGeneratedAssetGuardTests` yeşil | **GEÇTİ** | 4/4 geçti. |

QA2 madde 3 (Untitled sahnede Rebuild) M12'ye atandı; bu turda sınanmadı.

## Duman testi

Sonuç: PASS=100, FAIL=3, REALCLICK_SKIP=5. Önceki tur: PASS=96, FAIL=8. Eskiden zaman aşımına uğrayan tier 2 ve tier 3 geçişleri bu turda geçti.

| FAIL | Yeni mi | Açıklama |
| --- | --- | --- |
| `TabGamesButton` `raycast_none` | Evet | Büyük olasılıkla sürücü zamanlaması (M01-QA3-09). |
| `CityMapButton` `raycast_none` (tier 3) | Hayır | Aynı örüntü. Düğme aynı koşuda tier 1→2 ve 2→3 geçişlerinde çalıştı. |
| `venue CityMap/Relocate button` | Hayır | Üstteki tıklamanın sonucu. Tier 3'te haritanın kapalı olması bilinçli; sürücü bunu PASS sayacaktı, ama tıklama başarısız olduğu için FAIL yazdı. |

**Karakter ekranı:** `02_character.png` ve `02c_character_attributes.png` karelerinde "cheat" yok; metin "Street Smarts — spot traps and trouble sooner.". `27_settings.png`'de Cheat/Reflex Assist satırı yok.

## Bulgular

### M01-QA3-01: Kabul grep'i 8 fazla satır döndürüyor
- **Önem:** Orta (K01'i tutuyor; oyuncuya etkisi görülmedi)
- **Satırlar:**
  - İşaretsiz enum: `Core/Contracts/Enums.cs:80` (`GameKind.ShellGame`).
  - Ölü sözleşme: `Core/Contracts/MiniGameContracts.cs:90,116,120`. `ReflexChallengeConfig`'i yalnız `ReflexAndOddsTests.cs` kullanıyor; `IReflexChallengeSession`'ı uygulayan sınıf yok.
  - Yorum: `Core/SaveFileStore.cs:151,172`, `UI/GameBootstrap.cs:192`.
  - Metin anahtarı: `Simulation/EventsJsonImporter.cs:613` (`"cheatSkill"`).
- **Kim:** koordinatör, yorum ve metin anahtarının kritere girip girmediğine karar verir; kalanı fix işi.

### M01-QA3-02: Korunan enum değerlerinde `[Obsolete]` eksik
- **Önem:** Düşük
- **Kanıt:** `MODULES.md:107` beş değerin kalmasını ve işaretlenmesini istiyor. `GameKind.StreetCraps`, `DebtSource.IOU` ve `ReflexKind` işaretsiz; `NightMode.Street = 0` silinmiş (`Enums.cs:25-31`). Kayıt riski görülmedi: `Venue = 1` sabit, eski `0` değeri `Venue`'ya çevriliyor (`LoadV3Save_LegacyStreetModeValue_NormalizesToVenue` geçti).
- **Dikkat:** `StreetCraps` işaretlenmemeli: mekândaki barbut masasının türü olarak kullanılıyor (`ItemCatalogDefaults.cs:58`, `CrapsTableSession.cs:47`). Bu maddede `MODULES.md` düzeltilmeli.
- **Kim:** M01-QA3-01 ile aynı fix işi.

### M01-QA3-03: `MODULES.md` kural 1, `first_venue` için eski
- **Önem:** Düşük (yalnız belge; K09'u tutuyor)
- **Kanıt:**
  - `MODULES.md:112` `first_venue` kaydının da silinmesini yazıyor.
  - Karar kaynağı `DECISIONS.md` D-29 ek karar 2 yalnız #1 ve #2 sokak taşlarını sayıyor. Kod buna uyuyor (`SaveFileStore.cs:143-147`).
  - `Migrate2To3_KeepsFirstVenueMilestone` kaydın kalmasını istiyor. HE-36 (#208, PR #269) sonrası `OldSaveWithFirstVenueProgress_KeepsSingleTitleAndReadableName` kalan kaydın zararsız olduğunu doğruluyor. İkisi de geçti.
  - #208'in gövdesindeki "migrasyon `first_venue`'yu zaten siliyor" notu yanlış.
- **Öneri:** kod değişmesin; `MODULES.md:112`'den `first_venue` çıkarılsın.
- **Kim:** proje sahibi onaylar, koordinatör belgeyi düzeltir.

### M01-QA3-04: Prefab ve SceneBuilder'da eski "spot cheats" metni
- **Önem:** Düşük (oyuncu görmüyor)
- **Kanıt:** `Prefabs/UI/CharacterCreationPanel.prefab:16532` ve `Scripts/Editor/SceneBuilder.Modals.cs:355`. `CharacterCreationPanel.cs:604,936` metni çalışırken güncel olanla değiştiriyor; kareler de bunu gösteriyor. Rebuild eski metni prefab'a yeniden yazar.
- **Kim:** #210 (HE-38). #206 raporu bu satırı oraya devretmişti.

### M01-QA3-05: Başarısız migrasyonun logu test edilmiyor
- **Önem:** Düşük
- **Kanıt:** Ret davranışı testli. `SaveManager.cs:100`'deki uyarıyı doğrulayan test yok; testlerde `LogAssert` hiç kullanılmıyor.
- **Kim:** isteğe bağlı fix işi.

### M01-QA3-06: Statik sızıntı listesi repoda yok
- **Önem:** Düşük
- **Kanıt:** `MODULES.md:118` QA2 bulgu dosyasının depoya yazılmadığını söylüyor. #181, #182 ve #183'te adı geçen 9 alan sıfırlanıyor. Sonradan `UiButtonSound`'a eklenen alanlar da aynı metotta sıfırlanıyor. Listenin tam olduğu kanıtlanamadı.
- **Kim:** koordinatör listeyi depoya ekler; proje sahibi iki kez Play/Stop dener.

### M01-QA3-07: Kalan IOU ve sokak kodu
- **Önem:** Düşük
- **Kanıt:** `Managers/DebtManager.cs:43` `TryTakeKaraNecmiLoan`'ı çağıran yok. `UI/Effects/TableLifeFx.cs:86` ve `FakeContentCatalog.cs:232,234` kaldırılan oyunları anıyor. D-29 IOU borcunu kaldırdı; `DebtSource.IOU` eski kayıtları okumak için kalmalı.
- **Kim:** M01-QA3-01 ile aynı fix işi.

### M01-QA3-08: Rebuild 6 izlenmeyen `.meta` üretiyor
- **Önem:** Orta (K06'yı tutuyor)
- **Kanıt:** Generate All ve iki Rebuild sonrası izlenen dosyalarda yalnız bilinen gürültü değişti (5 font SDF, `Credits.txt`). Ayrıca `Art/GridKit/{dark_slate,mint_teal,warm_wood}/wall_{left,right}_door.png.meta` oluştu. PNG'ler PR #288 ile `.meta`'sız girmiş; dosyalar açık PR #293'te (#201) var.
- **Sınır:** yalnız ikinci koşunun `git status` çıktısı saklandı; iki koşunun aynı olduğu, koşuyu yapanın notuna dayanıyor.
- **Kim:** #293'ü birleştirecek kişi; sonra Rebuild ×2 tekrarlanır.

### M01-QA3-09: Duman sürücüsü rapor kapanınca çok erken tıklıyor
- **Önem:** Düşük (test aracı; ürün hatası kanıtı yok)
- **Kanıt:**
  - İki `raycast_none` da gece raporu kapatıldıktan sonraki ilk tıklama. Tıklanan noktalar (1461,684 ve 1813,588) düğmelerin karelerdeki yeriyle aynı.
  - Rapor açıkken faz zaten `Plan`; bu yüzden `WaitFor(... NightPhase.Plan)` hiç beklemiyor (`AutoPlaySmokeDriver.cs:1215,1460`). PLAN paneli ise rapor kapanınca yeniden etkinleşiyor (`PlanPanelController.cs`, `Update` → `Refresh`).
  - FAIL'in yeni görünme nedeni: bu koşuda gece hazırlığında yapılacak iş yoktu (`actions=none`), sekmeye hemen tıklandı. Adımın önceki kayıtlı koşusunda önce aday yenileme ve işe alma vardı, FAIL yoktu.
- **Kesinlik:** koddan ve zamanlamadan çıkarım; Unity'de ayrıca sınanmadı.
- **Öneri:** sürücü raporun kapanmasını ve birkaç kare geçmesini beklesin. FAIL sürerse ürün hatası olarak yeniden açılsın.
- **Kim:** duman sürücüsü için ayrı fix işi.

## Açık kalanlar

1. **Karar:** K01'in yorum ve metin anahtarı kapsamı; K09 için belge düzeltmesi.
2. **Fix:** M01-QA3-01, 02 ve 07 tek küçük işte; M01-QA3-09 ayrı işte.
3. **#293 birleşince:** Rebuild ×2 tekrarı ve iki `git status` çıktısının saklanması.
4. **İnsan kapısı (`MODULES.md:127`):**
   - Yeni oyundan mekân alımına kadar elle oynanış; hiçbir yerde sokak, hile ya da mini oyun masası görünmemesi.
   - Gerçek bir v2 kaydının yüklenmesi (mekânlı ve sokakta kalmış).
   - Ayarlar ve duraklat menüsü; iki kez Play/Stop sonrası eski oyunun durumunun görünmemesi.

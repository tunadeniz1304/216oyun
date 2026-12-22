# House Edge: ajanlar ve ekip için kurallar

Unity 6000.7.0f1 ile yapılan izometrik kumarhane işletme oyunu. Yol haritası: [#306](https://github.com/tunadeniz1304/216oyun/issues/306).

## Önce oku
1. Üzerinde çalıştığın issue. "Önce bitmeli" yazanlar main'de değilse başlama.
2. [docs/TEMEL.md](docs/TEMEL.md): yeni sistem nasıl eklenir.
3. [docs/KARARLAR.md](docs/KARARLAR.md): ekibin kararları. MASTER ve DECISIONS ile çelişirse bu geçerli. "Rafta" olan hiçbir şeyi ekleme.

## Kurallar
- Bir issue = bir branch (`is-07-personel`) = bir PR. PR açıklamasında `Closes #numara`.
- PR'ı issue'da yazan denetleyen oynar, listeyi işaretler, sonra birleşir. Main'e doğrudan gönderilmez.
- Kendi klasöründe çalış. Başkasının dosyası gerekiyorsa önce ona yaz.
- `Casino.unity` elle değişmez. `Assets/Editor/CasinoSetup.cs` üretir: **Casino > Kurulumu Yenile**.
- `.meta` dosyaları da gönderilir.
- Oyundaki yazılar İngilizce, kısa ve sade. Kod yorumları Türkçe.
- Kayda alan eklenir, silinmez, adı değişmez.
- Eski modların (7 Gece, Arka Oda, Serbest Mod) kodu silinmez, davranışı değişmez.
- Döküman ile issue çelişirse dur, issue'ya yaz.
- Commit ve PR'lara yapay zekâ imzası eklenmez.

## Kimin dosyası
| Kişi | `Assets/Scripts/Tycoon/` | Var olan dosyalar |
| --- | --- | --- |
| Ahmet | `Core`, `Economy` | `Story*.cs`, `StoryUI.cs`, `Hud.cs`, `Hud.uss`, `Economy.cs`, `RiseText.cs`, `Street.cs`, `Sim.cs`, `IsoCamera.cs`, `CasinoSetup.cs` |
| Berke | `People`, `Events`, `Narration` | `Crowd.cs`, `Agent.cs`, `Person*.cs`, `Icon.cs` |
| Tuna | `Venue` | `World.cs`, `RoomView.cs`, `NavGrid.cs`, `BuildController.cs`, `Catalog.cs`, `ItemTypes.cs`, `PlacedItem.cs`, `*Shapes.cs`, `MeshKit.cs`, `Palette.cs`, `Mats.cs`, `PrintAtlas.cs`, `Mood.cs`, `Sfx.cs`, `make_textures.py` |

## PR'dan önce
- Main'i çek, birleştir.
- Test Runner > EditMode: hepsi yeşil.
- Konsolda 0 hata.
- Yeni oyun ve kayıttan devam çalışıyor.
- Yeni özellik F1 menüsünden denenebiliyor.

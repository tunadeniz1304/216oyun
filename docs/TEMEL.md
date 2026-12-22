# Ortak temel

House Edge'e yeni bir sistem (personel, oda, ısı, olay…) nasıl eklenir? Kısa cevap: **bir dosya yaz, bitti.** Oyun o dosyayı kendiliğinden bulur. `Game.cs`, `Hud.cs` ve sahne değişmez.

## 10 dakikada bir sistem

Örnek: müşterilerin bıraktığı bahşiş. Gece birikir, gece sonunda kasaya girer, toplamı kaydedilir.

**1.** `Assets/Scripts/Tycoon/People/TipJar.cs`

```csharp
using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace Casino.Tycoon
{
    /// Müşterilerin bıraktığı bahşiş.
    public class TipJar : GameSystem<TipJar.Save>
    {
        [Serializable] public class Save { public int total; }   // kayda girer
        float tonight; Label text;                               // kayda girmez

        public override void NightStart() => tonight = 0;

        public override void Tick(float dt)
        {
            tonight += dt * .4f;
            if (text != null) text.text = Lang.Money(tonight);
        }

        public override void NightEnd(NightReport report)
        {
            int tip = Mathf.RoundToInt(tonight);
            Data.total += tip;
            G.Add(Stat.Cash, tip, "Tips");                       // kasa + rapor satırı
        }

        public override void Mods(ModSheet m)
        {
            if (Data.total > 100) m.Add(Mod.Comfort, 2, "Tip jar");
        }

        public override void BuildUI(TycoonHud hud)
        {
            var panel = hud.Panel("TipJar", Slot.Right, When.Night, "TipJar");
            panel.Add(Hud.Text("TIPS", "stat-name"));
            panel.Add(text = Hud.Text("$0", "tip-text"));
        }

        public override void Dev(DevMenu m) => m.Button("Tip +$50", () => G.Add(Stat.Cash, 50, "Tips"));
    }
}
```

**2.** `Assets/Resources/UI/Tycoon/TipJar.uss`

```css
.tip-text { font-size: 24px; margin: 0; padding: 0; }
```

**3.** `Assets/Tests/EditMode/TipJarTests.cs`

```csharp
using Casino.Tycoon;
using NUnit.Framework;

namespace Casino.Tests
{
    public class TipJarTests
    {
        [TearDown] public void Down() => Game.Close();

        [Test] public void Tips_are_paid_at_the_end_of_the_night()
        {
            var g = Make.Day(new TipJar());   // 1. mekânda, kasada $1,500
            Make.PlayNight(g);
            Assert.AreEqual(1530, g.Cash);
        }
    }
}
```

**4.** Oyunu aç, **F1** menüsünden "Skip this night" de. Raporda "Tips +$30" yazmalı.

Bu bir örnek, depoya ekleme.

## Akış

`Map` → `Day` → `Night` (75 saniye) → `Closing` → `Report` → `Day` …

| Ne zaman | Çağrılan |
| --- | --- |
| Yeni oyun, ya da sistem kayıtta hiç yok | `NewGame` |
| Kayıt açıldı | `Loaded` |
| Yeni mekâna girildi | `MovedIn` |
| Sabah, günde bir kere | `DayStart` |
| Kapılar açıldı | `NightStart` |
| Gece her kare (duraklatınca gelmez, 3x'te `dt` büyür) | `Tick(dt)` |
| Gece bitti, rapor açılmadan önce | `NightEnd(report)` |

Sıra önemliyse `Order` ver: küçük olan önce çalışır.

## Göstergeler

```csharp
G.Add(Stat.Cash, -200, "Bribe");        // kasa, itibar, ısı, memnuniyet, güven
G.Get(Stat.Heat);
G.Trust;                                 // Low, Medium, High
G.Count("fights");                       // oyun boyu sayaç, kariyer özeti okur
```

- Göstergeyi değiştirmenin tek yolu `Add`. Neden yazısı rapora gider, kısa ve İngilizce olsun.
- Kasa tam dolara yuvarlanır. Çok küçük sayıları tek tek ekleme, biriktirip bir kere ekle.
- Kasa eksiye düşebilir, diğerleri 0-100 arasında kalır.

## Ortak değerler

Konfor, cazibe, güvenlik, gizlilik, talep gibi değerleri birden çok sistem etkiler. Kimse kimsenin dosyasına yazmaz: herkes kendi `Mods` fonksiyonunda katkısını söyler, isteyen sorar.

```csharp
m.Add(Mod.Comfort, 5, "Cleaner");        // 0'dan başlayanlar toplanır
m.Times(Mod.Demand, 1.1f, "Neon sign");  // 1'den başlayanlar çarpılır
G.Value(Mod.Comfort);                    // sonuç
G.Explain(Mod.Comfort);                  // nereden geldiği, panel için
```

Yeni bir tür gerekirse kendi dosyanda aç: `public static readonly Mod Luck = new("Luck");`
`Mods` içinde `G.Value` sorulmaz, hata verir.

## Ekran

| İstediğin | Kullan |
| --- | --- |
| Küçük panel | `hud.Panel(ad, Slot.Right ya da Slot.Bottom, When.Night, "UssAdı")` |
| Sol menüye düğme | `hud.MenuButton(Ico.People, "Staff", Open)` |
| Ortada pencere | `hud.Window("Staff", p => { … }, "Staff")` |
| Harita, rapor ya da son ekranını çizmek | `DrawPage(phase, page)`, `true` döndür |
| Seçili eşyanın paneline satır | `ItemPanel(d, panel)` |
| Konuşan kart, kısa söz, baş üstü simge | `StoryUI.I.Choose`, `Whisper`, `Bubble` |
| Üstte kısa uyarı | `Hud.I.Toast("Not enough cash")` |

- Stilini kendi `.uss` dosyana yaz (`Resources/UI/Tycoon/`). `Hud.uss` ve `Core.uss` ortak, onlara ekleme.
- Yeni yazılar doğrudan İngilizce. Eski Türkçe yazıların İngilizcesi `Lang.Add(("Türkçe", "English"))` ile eklenir.
- Para yazısı: `Lang.Money(1500)` → `$1,500`.

## Diğer sorular

| Fonksiyon | Ne sorar |
| --- | --- |
| `WhyClosed()` | Gece neden açılamıyor? Yazıyı döndür, açılabiliyorsa `null` |
| `PriceOf(d)`, `TierOf(def)` | Eşyanın fiyatı ve açıldığı mekân. Cevap vermezsen eski tablo geçerli |
| `OutOfUse(d)` | Eşya neden çalışmıyor? "No dealer", "Broken", "No power". Çalışıyorsa `null` |
| `DealerSkill(d)` | Masadaki krupiyenin yeteneği, 1-5. Kimse cevap vermezse 3 |
| `Guests()` | Salonda kaç müşteri olmalı? `NightFloor` cevaplar, sen karışma. Müşteri sayısını `Mod.Demand` ve `Mod.Appeal` ile etkile |
| `Played(guest, item)` | Salonda bir el oynandı. Yalnız görüntü içindir, gece atlanınca gelmez |
| `Clicked(agent)`, `Clicked(item)` | Gece birine ya da masaya tıklandı |

Başka sistem: `G.Find<Staff>()`. Zar: `G.Dice("raid")` aynı gecede hep aynı sonucu verir, bir kere alıp elinde tut.

Salon kodu (müşteri, kamera, yerleştirme) "şu an ne oynanıyor?" sorusunu yalnız `GameMode`'a sorar: `GameMode.Building`, `GameMode.InNight`, `GameMode.Dark`. Yeni kodda `Story.On` gibi eski çağrıları kullanma.

## Gece hesabı

Geceyi `NightSim` hesaplar, salondaki insanlar onu gösterir. Para, keyif ve sayım için hep hesaba bak: gece atlanınca salon boştur ama hesap işler.

```csharp
var sim = G.Find<NightShift>().Sim;      // ilk gece açılana kadar null
sim.Inside;                              // şu an içerideki müşteriler
sim.Played += (guest, table, gain) => …; // gain: kasanın kazancı, müşteri kazanınca eksi
sim.SendAway(guest);                     // müşteri salondan çıkarılır
G.Find<NightFloor>().BodyOf(guest);      // salondaki insan, tersi GuestOf(agent)
```

- `Sim` her gece yenidir. Olaylarına kendi `NightStart` fonksiyonunda bağlan ve `Order` değerin 0'dan büyük olsun.
- Sayılar iki yerde durur: müşteri ve gece `NightNumbers.cs`, dokuz oyun `HouseEdge.cs`.
- Yeni oyunun eşya adı `HouseEdge.Games` içindeki `key` ile aynı olmalı: `rocket`, `mines`, `videopoker` hazır bekliyor.
- Ev avantajı `HouseEdge.Edge(d)` ile okunur, eşyanın `rule` alanına elle yazılmaz.

## Kayıt

- Tek dosya: `house-edge.json`. Sabah, geceden hemen önce, rapor açılınca ve çıkışta yazılır. Gece kapatan, o akşamdan sürer.
- Kaydedilecek her şey `Data` içinde. `Dictionary` kaydedilmez, `List` kullan.
- Alan eklenir, silinmez, adı değişmez. Sistemin sınıf adı da kayıttaki adıdır, sonradan değiştirme.

## Testler

Unity'de **Window > General > Test Runner > EditMode > Run All**. `Make.Day(...)` gündüzde bekleyen bir oyun, `Make.PlayNight(g)` ekransız bir gece verir.

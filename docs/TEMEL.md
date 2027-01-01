# Ortak temel

House Edge'e yeni bir sistem (personel, oda, ısı, olay…) nasıl eklenir? Kısa cevap: **bir dosya yaz, bitti.** Oyun o dosyayı kendiliğinden bulur. `Game.cs`, `Hud.cs` ve sahne değişmez.

Arayüzü Unity açmadan görmek ve düzenlemek için: [ui-export](../ui-export/README.md).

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
| Eski mekândan çıkılıyor (`G.Venue` hâlâ o) | `MovingOut(old)` |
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
| Harita ya da rapor ekranını çizmek (son ekranı `CareerBook` çizer) | `DrawPage(phase, page)`, `true` döndür |
| Seçili eşyanın paneline satır | `ItemPanel(d, panel)` |
| Taşınma ekranına satır | `MovePanel(to, panel)` |
| Konuşan kart, kısa söz, baş üstü simge | `StoryUI.I.Choose`, `Whisper`, `Bubble` |
| Üstte kısa uyarı | `Hud.I.Toast("Not enough cash")` |
| Sabah gazetesi, siyah bantlı sahne, telefon | aşağıda "Anlatım" |
| Yeni arayüzün kapsülü, tepsisi, kartı, düğmesi, simge kutusu | `kit-capsule`, `kit-tray`, `kit-card`, `kit-button`, `kit-tile` sınıfları (aşağıda) |

- Stilini kendi `.uss` dosyana yaz (`Resources/UI/Tycoon/`). `Hud.uss` ve `Core.uss` ortak, onlara ekleme.
- **Renkler** (#1154) yalnız `UI/Tycoon/Tokens.uss` içindedir, stilde `var(--ad)` yaz, düz renk yazma. %60 arduvaz (`--slate`, `--slate-deep`), %30 kart (`--card`), %10 vurgu: kehribar (`--amber`) seçili olan ve fiyat, yakut (`--ruby`) ekranın tek ana düğmesi. Yazı `--text` ve `--text-soft`, iyi haber `--good`, kötü haber `--alarm`. Satın alma `--buy`, "emin misin" `--ask`. Yeni bir yazı/zemin çifti kullanıyorsan `ContrastTests`e ekle (en az 4,5:1).
- **Basılan yer en az 48 birim** (`--press`): 1280x720'de 32 piksel. `.btn`, `.tab`, `.opt`, `.step`, `.x` bunu `Core.uss`ten alır, küçültme. Her galeri `HE_READ=1` ortam değişkeniyle koşunca çektiği her ekranda yazıların kontrastını ve düğmelerin boyunu ölçer.
- **Yeni arayüz parçaları** (#817) `UI/Kit.uss` içindedir, her ekranda hazırdır: öğeye yalnız sınıfı ver. Üstüne gelme ve basma kendiliğinden gelir; durumu elle tutmak için `kit-over`, `kit-down`. `kit-main` yakut ana düğme, `kit-on` seçili (kehribar), `kit-off` kapalı. Simge `kit-tile` kutusunda durur, arkasında kumar fişi yoktur. İnce kenar için ekranın en dışına bir kez `kit-brass`, `kit-copper` ya da `kit-gold` ver. `.btn`, `.card` ve `.panel` ile aynı öğede kullanma. Görselleri `Tools/make_ui_kit.py` üretir, ayarlarını `KitImport.cs` kilitler; yeni parçanın kenar payı oraya yazılır. Hepsini bir arada görmek için F1: "Show the UI kit". Resimler: **Casino > Arayüz Parçaları Galerisi**.
- **En küçük yazı 18 piksel**, test küçüğünü geçirmez. Sığmazsa yazıyı kısalt. Settings > Text size "Large" iken de bak: arayüz 1,3 kat büyür, sığmayan pencere `Large.uss` içinde daraltılır ya da `TycoonHud.Scroll` ile kaydırılır (#670). Her galeri `HE_LARGE=1` ortam değişkeniyle büyük yazıda koşar. Taşan, kesilen ya da üst üste binen yazıyı **Casino > Dil Galerisi** söyler (`TextFit`).
- Yeni yazılar doğrudan İngilizce. Eski Türkçe yazıların İngilizcesi `Lang.Add(("Türkçe", "English"))` ile eklenir.
- Para yazısı: `Lang.Money(1500)` → `$1,500`.
- Tabela, afiş ve masa örtüsündeki yazılar resimdir: `Prints.png` Türkçe (eski modlar), `PrintsEN.png` İngilizce. İkisini de `Tools/make_textures.py` üretir, `Mats.cs` dile göre seçer.
- Türkçe kalan yazıyı `LangScreenTests` ve **Casino > Dil Galerisi** yakalar. O an ekrandakine bakmak için F1: "Look for Turkish on screen". Türkçe özel ad eklersen `LangCheck.Names`'e de yaz.
- **Duraklat menüsü** (`PauseMenu`) gündüz, gece, harita ve raporda Esc ile açılır. Açıkken `Sim.Dt` 0'dır ve `TycoonHud.I.Blocks` doğrudur. Esc ile kapanan yeni bir şey yazarsan `PauseMenu.EscTaken`'a ekle, yoksa menü de açılır.
- **Ayarlar** (`Settings`) kayda değil bilgisayara yazılır. Yeni ayar: `Settings`'te bir özellik, `PauseMenu`'de sekmesine (Sound, Screen, Play) bir satır (#670).

## Diğer sorular

| Fonksiyon | Ne sorar |
| --- | --- |
| `WhyClosed()` | Gece neden açılamıyor? Yazıyı döndür, açılabiliyorsa `null` |
| `PriceOf(d)`, `TierOf(def)` | Eşyanın fiyatı ve açıldığı mekân. Cevap vermezsen eski tablo geçerli |
| `OutOfUse(d)` | Eşya neden çalışmıyor? "No dealer", "Broken", "No power", "No water". Çalışıyorsa `null` |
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
- Sayılar iki yerde durur: müşteri ve gece `NightNumbers.cs`, on bir oyun `HouseEdge.cs`.
- Yeni oyun için aşağıdaki **Yeni oyun nasıl eklenir** bölümüne bak. Yerleşik makinelerin özel kuralları `Tycoon/Venue/Machines.cs` içinde.
- **Plinko duvarı** (#837): kural `MachineGames.Plinko`, model ve topun yolu `PlinkoShapes.cs`, bakanlar ve duvara dayanma `Tycoon/Venue/Plinko.cs`. Sonuç top bırakılmadan bellidir (`PlinkoRound.path`: her çivi sırası bir bit), `PlinkoBoard.At` o kutuya giden yolu çizer. Tek kuralı olduğu için panelinde ayar yoktur. Sırtı duvara dayanan yeni bir yer eşyası için `WallBacked.Is` listesine ekle: taşınırken en yakın duvara kendisi döner, duvarıyla birlikte alçalır. F1: **Machines**, "Place a plinko wall", "Screens: win". Resimler: **Casino > Plinko Galerisi**.
- Ev avantajı `HouseEdge.Edge(d)` ile okunur, eşyanın `rule` alanına elle yazılmaz. Müşterinin tepkisi (keyif, seçim, gelen sayısı, balina) hep `HouseEdge.Felt` ile hesaplanır, `Edge` yalnız kasanın kazancıdır.
- Müşteri tipinin sevdiği iki oyun `NightNumbers.Types` içindeki `likes` alanındadır: o masayı 1,5 kat sık seçer, orada keyfi +4. Açık duran her sevilen oyun türü o tipin gelişini %4 artırır, tip başına en çok %20 (#893, `Guests.Call`). Toplam müşteri değişmez; hileci, sivil polis ve VIP masası sayılmaz. Oyun ilk müşterisini çektiğinde raporda bir kez "Tourists came for the wheel." yazar.

## Gece sonu giderleri ve rapor

`Economy/Costs.cs` gece sonunda kirayı, elektriği ve en son maaşları düşer (`Order` 40). Bakım fonunu `Wear`, rüşvet ve haracı olaylar kendisi yazar.

- Gece sonunda para alıp vereceksen `Order`'ı 40'tan küçük tut. Kasa maaşlara yetmezse kimseye ödenmez, `Staff.Unpaid()` çalışır.
- Raporu `Economy/ReportScreen.cs` çizer. Sen yalnız `G.Add` ile yaz, satır yerini bulur: oyun adları ve `Drinks` gelire; `Rent`, `Wages`, `Electricity`, `Maintenance`, `Repairs` giderlere; polis ve yeraltı olayları `Deals`'a; olay adları olaylara; gündüzün kalanı alışverişe gider. Tanınmayan gece satırı olaylarda kendi adıyla görünür.
- Oyuncunun görmesi gereken tek cümle varsa `report.notes`'a ekle, kırmızı yazılır. İlgilenilen olaylar `report.solved`'a kendiliğinden düşer.
- Kasa eksiyken `Costs.Short` doğrudur. Satacak eşya varken kapı açılmaz, kalmayınca açılır. Son oyun satılmaz.

## Odalar

Oyuncunun aldığı odalar 2. ve 3. mekânda salonun ön kenarında, 1. mekânda üç kenarda durur (aşağıda **Üç kenar**). Oyunun her yerinden sorulur:

```csharp
Rooms.Has(RoomKind.Toilet);              // oda alınmış mı?
Rooms.Area(RoomKind.Bar);                // odanın içi (x, z), oda yoksa null
Rooms.At(agent.Pos2);                    // hangi odada? Duvarda ve kapıda null
Rooms.IsShut(p);                         // işi olmayanın girmediği oda mı (VIP oda, kasa odası, gizli giriş)?
Rooms.Def(RoomKind.Front);               // bu mekândaki adı, fiyatı, kirası: ön yüzünkiler mekâna göre değişir
Rooms.Rent;                              // odaların gecelik kirası
```

- On bir oda türü, fiyatları ve yerleri `RoomDefs.cs` içinde. Yeri olmayan oda o mekânda satılmaz. 1. mekân üç oda, 2. mekân yedi oda ve bir ön yüz, 3. mekân sekiz oda ve bir ön yüz satar (`Rooms.Limit`).
- Salonun ölçüsü (`room.w`, `room.d`) oda alınca değişmez. Binanın tamamı gerekiyorsa `HallPlan.All(World.I.data)`.
- **Boy:** oyuncu küçük ya da büyük oda alır (`RoomLot.small`, `large`). `width` ölçüdür: fiyat ve kira ona göre büyür, eski kayıtların ve F1 menüsünün odası odur. `RoomDef.price` ve `rent` yerine `Rooms.PriceOf(r, boy)` ve `Rooms.RentOf` sor.
- **Yer:** `RoomOrder.cs`. Yeni oda ilk sığdığı boşluğa açılır, boşluk parça parçaysa odalar sokağa doğru sıkışır. Komşu iki oda `Rooms.Swap` ile yer değiştirir: eşyası, kapısı, zemini ve duvar boyası birlikte gider, önceki hamleler geri alınabilir kalır (`World.Extend`). Odanın yerini saklama, her seferinde `Rooms.Area` sor.
- **Üç kenar** (#986, yalnız 1. mekân, `HallPlan.Spread(l)`): her kenarda bir oda durur. Kenar `RoomZone.edge` alanındadır (0 ön, 1 arka, 2 sağ, 3 sol), `door` o kenar boyunca dünya koordinatıdır. Hesap oda ön kenardaymış gibi yapılır, sonra çevrilir: `HallPlan.Edges.cs`. Yer seçimi, takas ve eski kaydın taşınması `RoomEdges.cs` içinde. Kapının yönünü elle varsayma, `HallPlan.AtDoor` ve `HallPlan.WallOf` sor. Kahvehane solda girişin önündedir, parsellerle derinleşmez. Sokak kapısının yerini `HallPlan.DoorX(l)` verir.
- **Parseller** (#684): `Rooms.Parcels.cs`. Odaların derinliği `HallPlan.DepthOf(l)` ile sorulur, `HallPlan.Depth` yalnız parselsiz ölçüdür. Alınıp alınmadığı `LayoutData.works` içinde.
- **Basamak, komşuluk, yıldız** (#684): `Rooms.Levels.cs`. `Rooms.LevelOf(kind)` 1-3, oda yoksa 0; etkiler `steps` tablosunda, süsleri `RoomLevelShapes.cs` içinde. `Rooms.Stars(kind)` hiçbir hesaba girmez.
- Odaya hangi oyunların konabileceğini `RoomDef.games` söyler: VIP odaya krupiyeli masa, kasa odasına ve gizli girişe hiçbiri. Makineler salona ve bara serbestçe konur. Satıştan kalkan oda `RoomDef.retired` olur (#960, slot salonu): listede yalnız eski kayıtta alınmışsa görünür ve satılabilir (`Rooms.Sell`), tablodaki satırı boyu ve kirası için durur. Testte ve F1'de `Rooms.OpenOldSlotHall` açar.
- **Kapalı odalar** (`RoomDef.shut`): `World.I.nav.RandomFree` bunların içinden yer vermez, yani gezen kimse girmez. Bir müşteriyi kendin bir yere ya da koltuğa yolluyorsan `VipRoom.MayEnter(guest, p)` sor.
- Odayla gelen, taşınamayan parçaların (kasa kapısı, tünel kapağı, VIP direkleri) yeri `RoomFixtures.cs`, şekilleri `RoomFixtureShapes.cs` içinde.
- **Ön yüz** 2. mekândan başlayarak oda değildir (`RoomDef.outside`): `Rooms.Has(RoomKind.Front)` doğrudur ama `Rooms.Area` null döner. Kaydı `LayoutData.works` içindeki "Front" yazısıdır.

**VIP oda.** İçindeki masalar yalnız zengin müşterinindir. Odada açık masa varsa her gece birkaçı, sıradan müşterilerin üstüne gelir.

```csharp
guest.vip;                                     // zengin müşteri mi?
table.vip; VipRoom.Holds(itemData);            // VIP masası mı?
m.Add(VipRoom.Guests, 1, "Famous guest");      // bu gece daha çok zengin müşteri (itibar ve yer sayısı sınırlar)
G.CountOf(VipRoom.Counter);                    // oyun boyunca gelen zengin müşteri
```

- Sayıları `NightNumbers.VipGuests` ve `VipPocket`. VIP masasında yer varken zengin müşteri salonda oynamaz; masaların hepsi kapalıysa ya da doluysa sıradan müşteri gibi oynar.

**Sahne odası** (#388). Oda platformu, perdesi, piyanosu ve mikrofonuyla birlikte gelir (`StageRoom.Furnish`); bedelleri odanın içindedir, satınca para etmezler. Şarkıcı mikrofonun, piyanist piyanonun başında çalışır, müşteriler gelip seyreder.

```csharp
StageRoom.On;                                  // şu an sahnede biri var mı?
StageRoom.Ready(worker);                       // bu sanatçının aleti platformda ve çalışıyor mu?
G.Find<RoomVisits>().Watching;                 // sahnenin önündeki seyirci
```

- İki sanatçı alınır: önce şarkıcı, sonra piyanist (`Worker.pianist`). Cazibeyi ve gelmek isteyen müşteriyi artırırlar, sayıları `ShowNumbers` içinde.
- Eşyaların yeri odanın genişliğinden hesaplanır (`StageRoom.Furniture`): en az 4,4 m, rahatı 5,4 m.

**Ünlü şarkıcı gecesi** (#427, `Venue/StarNight.cs`). Sahnesi çalışan kumarhanede gündüz tutulur: Staff > Hire > Performer. Ücret o an ödenir, kapılar açılana kadar iptal edilebilir. Sayılar `StarNumbers` içinde, hepsi öneri.

```csharp
StarNight.On;                                  // bu gece sahnede ünlü var mı?
G.Find<StarNight>().WhyNot();                  // null: bu gece için tutulabilir
G.Find<StarNight>().Wait;                      // yeniden gelmesine kaç gece var
```

- Ücret $30.000, `docs/DENGE.md`'deki gecelik kârın yaklaşık üç katı. Karşılığı: 1,5 kat talep, 3 zengin müşteri daha, gelen başına $100 bilet, itibar +8. Arada en az 5 gece geçer.
- O gece salona oturacak yerden 1,3 kat fazla müşteri sığar; yer bulamayan küsmez, sahneyi seyreder (`NightPlan.show`).
- Raporda bilet gelirde "Show tickets", ücret giderde "Star singer" satırıdır. Ücret gündüz ödense de `NightReport.Profit` onu gecenin gideri sayar.
- Mekânın kendi şarkıcısı o gece mikrofonu ona bırakır, getirdiği cazibe sürer.
- F1: **StarNight**, "Star singer tonight". Resimler: **Casino > Ünlü Şarkıcı Galerisi**.

**Gizli giriş.** Baskında gizli çıkış tutunca `SecretExit.Flee()` içerideki herkesi hesaptan çıkarır (`Leave.SentAway`), salon ekrandaysa tünele koşturur. `SecretExit.Running` doğruyken yeni müşteri gelmez.

| İş | Hazır bulduğu |
| --- | --- |
| #333 | Eski mekânın odaları `VenueData.hall.rooms`, ön yüzü `hall.works` içinde. Kiraları `RoomDefs.Of(zone).rent` ve `RoomDefs.FrontOf(tier).rent` |
| #334 | Yeni müşteri tipi VIP masasına oturmaz; oturacaksa `Guest.vip` |
| #336 | `VipRoom.Guests`, `Guest.vip`, `Rooms.Has(RoomKind.Vip)` |
| #339 | Balina `vip = true` ile VIP odaya girer; görünüşü `Guests.Arrived` içinde seçilir |

F1'de **Rooms**: "Add every room" bütün odaları ve ön yüzü açar. **SecretExit**: gece "Everybody out through the tunnel" kaçışı oynatır. **VipRoom**: bu gece gelecek zengin müşteri. **StageRoom**: "Stage and performers" 3. mekâna geçer, sahneyi kurar, iki sanatçı tutar.

## Tadilat ve mekânın beş değeri

Cazibe, konfor, güvenlik ve gizlilik ortak değerlerdir (`G.Value(Mod.Appeal)` …); kapasite, açık oyunlardaki yer sayısıdır. Eşya, oda ve bina payını `VenueStats`, tadilatınkini `Renovation`, personelinkini `Staff` yazar. **Yeni bir etki eklerken bunların zaten sayıp saymadığına bak.** Toplam ayrıca tutulmaz: panel de gece hesabı da aynı yere sorar.

```csharp
Renovation.Has(RenovationKind.Walls);    // bu mekânda yapıldı mı?
G.CountOf(Renovation.Counter);           // oyun boyunca alınan tadilat sayısı
G.Value(Renovation.PipeBurst);           // boru patlama ihtimalini bununla çarp (eski tesisat: 2)
G.Value(Renovation.Complaints);          // komşu şikâyeti ihtimalini bununla çarp (onarılmış duvar: 0.5)
m.Times(Renovation.PriceTimes, .5f, "First renovation");   // tadilat bedeline indirim
```

- Sayılar `VenueNumbers.cs` içinde, eşyalarınki `ItemStats.cs` tablosunda.
- `OutOfUse` cevabı olan eşya (bozuk, krupiyesiz, elektriksiz, susuz, su basmış odada) hiçbir değere sayılmaz. "Broken" diyen sistemin ayrıca bir şey düşmesi gerekmez.
- Elektrik yenilenmeden en fazla 2 makine çalışır, ilk konanlar önce. Makine, krupiyesiz oynanan her oyundur; slot sırasındaki her makine ayrı sayılır.
- Yapılanlar salonun kaydındadır (`LayoutData.works`), yeni mekân tadilatsız başlar. Görünüşleri `WornParts.cs` çizer.

## Eşyanın yeri

`Venue/Zones.cs` klima, kanepe ve kameranın alanını bilir; sayıları da orada. Çizimi `ZoneView.cs`: eşya koyarken, taşırken ve seçiliyken zeminde görünür.

```csharp
Zones.Covers(hall, aircon, table);   // alan bu eşyayı kapsıyor mu? Duvardan geçmez; kamerada yalnız baktığı koni
Zones.Look(hall, camera);            // kameranın baktığı yön; koninin açısı Zones.Arc, modelin dönüşü Zones.Yaw
Zones.Mood(G, table);                // yakındaki klima ve kanepenin keyfe kattığı, GameTable.near
Zones.Stay(G, table);                // koltuk takımının yanında oynayan ne kadar uzun kalır, GameTable.stay
DoorView.Pull(hall, table);          // kapıdan çapa odaya giden yolun üstünde mi, gizli köşede mi: seçilme ağırlığı, GameTable.sight (#934)
Service.StayTimes(G);                // yemeğin kalış süresine etkisi (büfe). Mutfak da buradan geçer, üst üste binmez (#1003)
Zones.Sees(G, w.table);              // çalışan bir kamera bu masayı görüyor mu?
Zones.Power(G);                      // kameraların gücü: güvenlik odasının masası boşsa .5 (SecurityRoom, #993)
Zones.Hidden(d);                     // müşterinin girmediği odada mı? Appeal ve Comfort sayılmaz
```

- Mekân toplamı (`ItemStats`, `VenueStats`) yerden bağımsızdır, yalnız kapalı odadaki süs ve konfor sayılmaz.
- Yeni eşyaya alan verme (#447). Süs de alan vermez: müşteri `ItemStats.Enjoyed` listesindeki süsün önüne gider ve küçük keyif alır (#914).
- Kimin ne zaman uğradığını `NightSim.LookAround` seçer, atlanan gecede de aynıdır. `RoomVisits` yalnız gösterir. Bozuk, kapalı odadaki ya da önünde durulamayan süse (`Zones.Usable`) kimse uğramaz.

## Bekleyen müşteriyi oyalayan eşya (#995)
- Kural tek yerdedir: `NightSim.PassTime`. Yer bekleyen boş bir oyuna, oyun yoksa banka gider; sabrı yarı hızda azalır (`Pastimes.PatienceRate`), masa açılınca kalkar. Kaç eşya olursa olsun etki üst üste binmez.
- Yenisini eklemek için `PackPastime.cs` içinde `PastimePack` türet, anahtarını `Pastimes` listelerinden birine yaz. Yerleri `SeatKind.Lounge` olsun: kumar koltuğu sayılmaz.
- Oyalanan müşteri kapı sırasında görünmez (`DoorQueue`), dansa ve bara çekilmez (`RoomVisits.Free`).

## Yeni eşya paketi nasıl eklenir

Yeni eşya, üç ortak dosyaya satır eklemeden tek dosyadan gelir. `Assets/Scripts/Tycoon/Venue/` altına bir `.cs` dosyası aç, `ItemPack` sınıfından türet ve dört parçayı birlikte ver: kart, sayılar, İngilizce ad, açılma şartı.

```csharp
namespace Casino.Tycoon
{
    /// Deneme: kısa bir tabure.
    public class TrialStoolPack : ItemPack
    {
        public override string Key => "trialstool";
        public override string EnglishName => "Trial stool";
        public override int Venue => 1;                         // 1, 2, 3; dükkânda yoksa 0

        public override ItemDef MakeCard() => new()
        {
            cat = PackWords.Seating,
            a = new Swatch(PackWords.Cloth, Palette.Fabrics),
            build = Shapes.StoolItem
        };

        public override ItemStat MakeStats() => new()
        {
            price = 100, nightly = 0, appeal = 1, comfort = 1
        };
    }
}
```

- Eşyanın sayılardan okunmayan bir işi varsa `Does` içine tek İngilizce cümle yaz ("Cash goes missing half as often."). Dükkân kartının kutusunda ve eşya panelinde kendiliğinden çıkar. `ItemStat.most`: kaç tanesi değer katar, 0 ise hepsi. Örnek: `PackBackRoom.cs`.
- Kayıt yok: `ItemPacks` projedeki bütün `ItemPack` sınıflarını kendisi bulur. Sınıfın herkese açık, parametresiz kurucusu olmalı. Yeni `.cs` dosyasının `.meta` dosyası da gönderilir.
- `Catalog`, `ItemStats` ve `ItemNames` paketleri kendisi okur: kart `Key` alır, adı `EnglishName` olur, kategori ve model `MakeCard()` içinden gelir; sayılar `MakeStats()` içinden gelir, `Venue` açılma şartıdır (`0`: dükkânda yok). Paket eşyaları yalnız House Edge'de görünür; eski modların kataloğu değişmez. `ItemData.type` anahtarı kaydettiği için kayda yeni alan gerekmez, eski kayıtlar açılır.
- **Sıra her bilgisayarda aynıdır:** paketler `Key`'e göre sıralanır (ordinal, eşitse sınıfın tam adı). Paketler var olan eşyaların ardına eklenir; var olan eşyalar `Catalog.cs`, `ItemStats.cs` ve `ItemNames.cs` içinde yerinde kalır. `Key` benzersiz olmalı, sonradan değiştirilmez.
- Kategori, ölçü, renk ve seçenek adları için `PackWords` sabitlerini kullan (`ItemNames.cs`); paket dosyasına Türkçe yazı konmaz, eksik sözcüğü oraya ekle. Yeni eşyanın modeli `Shapes` içindeki bir fonksiyondan gelir.
- Denemek için `ItemPackTests.cs` yeter: testte `ItemPacks.Use(new TrialStoolPack())` ve `ItemNames.Register()` çağır, eşyanın dükkânda çıktığını, konduğunu ve kayıttan geri geldiğini sına; `TearDown` içinde `ItemPacks.Reset()` ile kendiliğinden bulunan paketlere dön.

## Yeni oyun nasıl eklenir

`Assets/Scripts/Tycoon/Economy/` altında oyun başına bir dosya aç. `Casino.Tycoon` içinde `GamePack` sınıfından türet. Bu da bir `ItemPack` olduğu için aynı bulma ve sıralama kuralları geçerli. Yerleşik 11 oyun önce gelir. `Key` kayda, `EnglishName` dükkâna ve gelir satırına gider. İkisini de benzersiz seç.

```csharp
public class TrialTable : GamePack
{
    public override string Key => "trialtable";
    public override string EnglishName => "Trial table";
    public override int Venue => 1;
    public override HouseEdge.GameInfo MakeGame() => new()
    {
        pace = 2, stake = .12f,
        rules = new HouseEdge.Rule[] { new() { name = "Standard", edge = .05f } },
        wins = new HouseEdge.Win[] { new() { share = 1, pays = 1 } }
    };
}

public class TrialMachine : GamePack
{
    public override string Key => "trialmachine";
    public override string EnglishName => "Trial machine";
    public override int Venue => 1;
    public override bool NeedsDealer => false;
    public override float? BigPay => 4;
    public override HouseEdge.GameInfo MakeGame() => new()
    {
        machine = true, pace = 1, stake = .1f, minPayout = 90, maxPayout = 96, start = 94,
        play = (bet, edge, setting, dice) => dice.NextDouble() < (1 - edge) / 5 ? -4 * bet : bet
    };
}
```

- `pace` iki el arası saniye, `stake` bütçenin bahse ayrılan payı. `machine = true` yüzde ayarını açar. Kural listesinde `start` sıfırdan başlayan sıra numarasıdır. `play` kasanın kazancını döndürür. `wins` kullanmıyorsan en büyük net ödeme katını `BigPay` ile ver.
- Varsayılan kart krupiyeli Hi-Lo masası, krupiye yoksa makaralı video poker kabinidir. `Model` ile başka bir yerleşik model seç veya `MakeCard()` yaz. Krupiyesiz masada `HasScreen` değerini de kapat; elektrik istemiyorsa `Machine` değerini de kapat (Tombala). `MakeStats()` varsayılanı $500 ve `breaks = true`. Sesleri `HandSound` ve `WinSound` ile `SoundKit` içinden seç.
- Masa hareketini modelin parçaları belirler. Yalnız `TableBets.Stack(i)` ve `Bet(i)` parçaları olan masada süre dolunca fişler ödenir. Özel hareket için `MakeRound` içinde bir `PackRound` türevi kur. `Begin` koltuk başına kazanç, beraberlik, kayıp için 1, 0, -1 alır. Makinede `Frame` camı, `ScreenHand` bahsi içeren ödeme katından görüntüyü, `Draw` kareyi verir. Görüntüde yalnız ayrı görsel zarı kullan.
- F1 → Machines altında **place** gündüz boş yere koyar, **play** kasayı değiştirmeden bir el gösterir. Örnekler yalnız `GamePackTests.cs` içinde, testte `ItemPacks.Use` ile açılır.

## Yıpranma ve bina

Bozulan eşyalar (`ItemStats` tablosunda `breaks`) her gece yıpranır. Dayanıklılık 30'un altına inince arıza ihtimali büyür; üstünde 4. geceden sonra yalnız küçük bir pay kalır (#638).

```csharp
Wear.Durability(d);                      // 0-100
Wear.IsBroken(d);                        // çalışmıyor; G.OutOfUse(d) da "Broken" der
Wear.RepairPrice(d);                     // fiyatın beşte biri
m.Times(Mod.Breakdown, .5f, "Spare parts");   // arıza ihtimalini değiştirmek
G.Find<Wear>().FundTonight;              // bu geceki bakım fonu, gece sonunda "Maintenance" adıyla düşer
G.Value(Building.RentTimes);             // ev sahibinin zamları (1.2), bina satın alındıysa 0
Building.IsFlooded(RoomKind.Bar);        // odayı su bastı mı?
VenueStats.DuringNight(G, () => …);      // gece sürerken bir şeyi kapatıp açmak: masalar, bar ve konfor hemen değişir
```

- Yıpranma eşyanın kaydındadır: `ItemData.wear` (0 yeni, 100 bitik) ve `broken`. Eski kayıtta alan yoktur, eşya yeni sayılır. Eşyayı değiştiren kod bunlara dokunmaz, `World.Replace` salondakini korur.
- Bozuk eşya tamir edilene kadar kapalıdır. Teknisyen varsa bedava, yoksa gece tıklayınca ya da gündüz panelinden.
- Atlanan gecede eşya yıpranır ama bozulmaz.
- Sayılar `Wear.cs` ve `BuildingEvents.cs` başında.

## Isı ve polis

Isının gece sonu hesabını `Heat` yapar: mekân tabanı × mahalle, her $1.000 kâr için 1, sakin gecede −3. Gizlilik (mekâna göre en çok %50, %60, %70) ve `Mod.HeatGain` artışı yavaşlatır. "Close early" düğmesi `EarlyClose.cs` içindedir.

```csharp
G.Add(Stat.Heat, 8, "Noise complaint");          // olayın ısısı olduğu an yazılır, Heat onu yeniden saymaz
m.Times(Mod.HeatGain, .9f, "Doorman");           // gece sonu artışını yavaşlatmak
PoliceNumbers.RaidChance(G.Get(Stat.Heat));      // bu ısıda bir gecelik baskın şansı
G.CountOf(Police.Counter);                       // oyun boyunca gelen baskın sayısı
G.Find<SecretExit>()?.Flee();                    // içerideki müşterileri tünelden kaçırır (gizli giriş yoksa kapıdan giderler)
G.StopSkipping();                                // F1'den hızlı geçilen geceyi durdurur: oyuncunun cevaplaması gereken bir şey oldu
G.ClosedEarly                                    // bu gece 02:00'den önce kapatıldı: mekânın ısısı eklenmez, −3 gelir
G.CloseEarly();                                  // kapıları şimdi kapatır (5.3); gece sonu işler yine bir kere yapılır
G.Find<Police>().Rumour(2);                      // bu gecenin baskın şansını aynı zarla yeniden tartar; 0 iptal eder
```

- Bütün sayılar ve şanslar `Heat.cs` başındaki `PoliceNumbers` içinde.
- Gece ısı artıran her satır geceyi "sakin" olmaktan çıkarır.
- Kira, maaş gibi giderleri yazan sistemin `Order` değeri 50'den küçük olsun: `Heat` kârı ondan sonra sayar.
- Baskın kayda girmez. Baskın gecesi oyunu kapatan o akşamdan sürer ve aynı baskın yine gelir.
- Devriye ve ışık düğmesi (L) yalnız 1. mekânda. Işık kapalıyken `G.LightsOff` doğrudur ve oyunlar durur.

## Gizli müşteriler

2. mekândan itibaren içeriye hileci ve sivil polis gelir (#334). Kurallar ve bütün sayılar `People/HiddenGuests.cs` içinde (`HiddenNumbers`), gelme payları `NightNumbers` tablosunda, 4.1 olayı `Events/SecurityEvents.cs` içinde.

```csharp
var hidden = G.Find<HiddenGuests>();
hidden.Cop;                              // içerideki sivil polis, yoksa null: 5.2'nin rozeti bunun üstüne (#335)
hidden.Saw += cop => …;                  // polis sarhoşu ya da kavgayı gördü, ısı +15 (gecede bir kere)
hidden.Flagged;                          // işaretlenmiş, henüz bakılmamış hileciler
hidden.StolenBy(guest);                  // bu gece kasadan çaldığı
```

- Ekranda hiçbir yer bu iki tipi adıyla söylemez: kartta "Guest" yazar, ev avantajı panelinde adları geçmez.

## Özel müşteriler

2. mekândan itibaren altı olay (#336): 6.2 VIP kapıda, 6.3 jackpot, 6.4 kasa yetmiyor, 6.5 ünlü, 6.6 senet, 6.7 turist kafilesi. Hepsi `Events/GuestEvents.cs` içinde, sayıları başındaki `SpecialTuning`. Geceler sonrasına kalanı (taksit, senet, ünlünün kalabalığı) `SpecialGuests` kaydeder.

```csharp
var sim = G.Find<NightShift>().Sim;
sim.Bring(GuestType.Tourist, 7);         // gece ortasında peş peşe girerler, ilki hemen; vip: true zengin müşteri
sim.Keep(guest, 2);                      // bu kadar saniye bekler: yer aramaz, oynamaz, gitmez
sim.SendAway(guest, Leave.Broke);        // nedeniyle gönderir
G.Find<Debt>().BorrowTonight(1500);      // gece Rıza'dan acil borç, ilk taksit yarın gece
report.good.Add("...");                  // raporda yeşil cümle; notes kırmızıdır
```

- **6.2** VIP odada boş yer varsa gelir. Karşılanmazsa `Guest.vip` düşer, cebi sıradan müşterininki olur.
- **6.3** ihtimali açık slot sayısıyla artar. Kasa yeterse kendisi öder, yetmezse 6.4'ü açar.
- **6.4** taksitleri `SpecialGuests` her gece sonunda keser. Kasa yetmezse güven ve itibar düşer, borç kalır.
- **6.6** parası hemen kasadan çıkar, senet 2-4 gece sonra ya ödenir ya kâğıt kalır. İhtimal müşteri güvenine bağlı.
- **6.7** kasa payını yalnız o gecenin hesabında yükseltir, eşyadaki kural değişmez.
- İlk balinadan sonra (`Goals.FirstWhale`) 6.2 ve 6.5 daha sık gelir.
- F1: altı olayın düğmesi, **SpecialGuests** altında kalan taksit ve senetler, "Signed notes are due tonight". Resimler: **Casino > Özel Müşteriler Galerisi**.

## Yeni otel (9.6)

Yalnız 3. mekânda, oyunda bir kere, sabah gelir (#389). İki yolun etkisi de oyun sonuna kadar sürer, `CityNights.Data.hotel` içinde durur. Sayılar `CityTuning` içinde, hepsi öneri.

| Seçim | Turist | Bedeli |
| --- | --- | --- |
| Pay ver (`deal`) | 2 kat | Otelin gönderdiği turistlerin bıraktığı paranın %40'ı. Turistler kazandıysa pay yok. 6.7 kafilesi gibi gece ortasında gelenler sayılmaz (#646) |
| Servis (`shuttle`) | 1,8 kat | Gecede $450 (`CityTuning.Shuttle`) |

- Turistler ötekilerin yerine değil üstüne gelir: tip çarpanıyla birlikte `Mod.Demand` da artar. Salonun yeri dolduysa toplam artmaz, yalnız karışım değişir.
- İkisi de raporda **Deals** satırına yazılır.
- F1: "9.6 The new hotel", **CityNights** altında seçilen yol ve bu geceki turist sayısı.

## Balina

3. mekânın büyük oyuncusu (#339). Kuralları ve sayıları `People/Whale.cs` içinde, cebi ve hoşgörüsü `NightNumbers` tablosunda.

```csharp
G.Find<Whales>().Here;                   // içerideki balina, yoksa null
G.Find<Whales>().Chance;                 // bu gece gelme şansı; müşteri güveni "Low" ise 0
Whales.Likes(table);                     // bu masada oynar mı? VIP masası ve hissedilen pay (HouseEdge.Felt) en çok %5
sim.Owe = (guest, amount) => true;       // kasa bir kazanca yetmedi, parasını ben öderim; müşteri kalır
((EmptySafeEvent)events.Find("6.4")).Ask(guest, amount);   // kazananın parasını oyuncuya sorar
```

- Gecede en çok bir tane gelir. Beğendiği masada yer yoksa gelmez, salondaki masalara oturmaz.
- İlk elini oynayınca `Goals.FirstWhale` biter. Keyfi 60 ve üstüyken giderse itibar +5; parası biten, kovulan ya da parasını alamayan memnun sayılmaz.
- Kasa kazancına yetmezse 6.4 açılır. Hızlı geçilen gecede soracak kimse yoktur, parasını alamadan gider.
- Gecenin sonucu raporda tek cümledir: kaybettiyse yeşil, kazandıysa kırmızı.
- F1: **Whales**, "A whale walks in". Resimler: **Casino > Balina Galerisi**.

## Hedefler ve unvanlar

Yedi hedefi, ödüllerini ve unvanları `Economy/Goals.cs` tutar. Ödül hedef bitince bir kez verilir. Sağ üstteki panel, kutlama kartı ve haritadaki kilit kendiliğinden güncellenir.

```csharp
G.Find<Goals>()?.Reach(Goals.NumberOne);         // hedefi bitirir, ödülünü verir
Goals.Has(Goals.FirstWhale);                     // bitti mi?
G.Find<Goals>().Title;                           // "Club Boss"; ilk mekândan önce null
G.Find<Goals>().Reached += goal => …;            // hedef şimdi bitti: büyük sahne buradan başlar
PoliceNumbers.BribeHeat(paid, Goals.Has(VenueDefs.FiveQuietNights));   // komisere ödenen paranın düşürdüğü ısı
```

| İş | Ne yapar |
| --- | --- |
| #327 | Her sıralamada birinciysek `Reach(Goals.NumberOne)` |
| #331, #338 | Bir şey çağırmaz: mekâna girilince "Open the nightclub" ve "Open the casino" kendisi biter. Unvan `VenueDef.title` içinde |
| #336 | VIP olaylarının ödülle açılan kısmı: `Goals.Has(Goals.FirstWhale)` |
| #339 | Balina ağırlanınca `Reach(Goals.FirstWhale)` |
| #340 | 1 numara sahnesini ve gazetesini `Reached` ile başlatır (`Moments`, `Press`) |
| #341 | `Title`, hedefler için `Goals.All` ve `Goals.Has` |

- `Reach` tekrar çağrılabilir, ikincisi bir şey yapmaz. Hedef kendi mekânından önce bitmez: 2. mekânda 1 numara olan, 3. mekânda yeniden söylemeli.
- Baskınsız geceyi `Goals` kendisi sayar (2. mekândan itibaren, `Police.Counter` ile). Atlatılan baskın da sayımı sıfırlar.
- Hedef gece biterse oyun kaydedilmeden kapanınca ödülüyle birlikte geri gider.
- Liste kapalıdır: "Rafta" olan hedefler eklenmez.
- `Slot.Right` içindeki ilk panel artık hedeflerdir, seninki altına gelir. Eşya paneli açıkken hedefler küçülür.

## Kariyer özeti ve oyunun sonu

60. gece, baskın ve haciz aynı özeti açar (`Core/Career.cs`, ekranı `Core/CareerPage.cs`). Kayıt silinmez: ana menüden özet yeniden açılır. 60. geceden sonra "Keep playing" denirse (veda gecesi oynanmadıysa önce sorulur) oyun sınırsız sürer ve özet sol menüde "Career" olarak durur.

Baskın ya da hacizle biten oyunda **"Try again"** çıkar: şimdiki mekânın ilk sabahından sürer, bir oyunda bir kez (`Saves.SecondChance`, `CoreData.retried`).

```csharp
g.GameOver("raid");                              // oyunu bitirir; özetteki neden cümlesi CareerSheet.Reason içinde
G.Count("fights");                               // oyun boyu sayaç
G.Find<CareerBook>()?.Remember("open-2", G.Night);  // büyük anın gecesi, bir kez yazılır
G.Find<CareerBook>()?.Nature;                    // patronun huyu: Fair, Generous, Careful, Bold, Greedy; az seçimde null
events.Picked += (card, option) => …;            // oyuncu bir seçenek seçti
```

- **Yeni kart yazan**, seçeneklerinin gösterdiği huyu `CareerNumbers.Choices` tablosuna ekler. Eksik kalırsa `CareerTests` hangisi olduğunu söyler.
- Huy, kaç kez seçildiğine göre değil, önüne gelince ne kadarının seçildiğine göre bulunur. Yüksek müşteri güveni adile, düşük güven açgözlüye eklenir; o huy hiç seçilmediyse eklenmez. Parası yetmediği için seçilemeyen seçenek sayılmaz.
- En büyük an sırayla: 1 numara, kumarhane, ilk balina, atlatılan baskın, gece kulübü, en iyi gece. Yeni bir an `CareerSheet.Biggest` içine eklenir.
- Yeni bir oyun sonu eklenirse nedeni `CareerSheet.Reason` içine yazılır.
- F1: "Go to night 60" (aradaki geceler yaşanmamış olur), "Career so far", "Lose to a raid" (son ekranı hemen açar) ve huyların sayaçları.

## Mekân değiştirme

Haritada "Buy" taşınma ekranını açar (`MoveView`): oyuncu kimin geleceğini seçer, `CityMap.Buy(mekân, gelenler)` öder ve taşır. Ortak kuralları `Venue/Moving.cs` tutar: itibar 10 düşer, ısı yarıya iner. Yeni mekân boş başlar, eskisi **olduğu gibi** kayıtta kalır; müdürle işler ya da satılır (aşağıda).

```csharp
Moving.Past;                             // arkada kalan mekânlar, ilk alınandan başlayarak
Moving.PastOf(1);                        // o basamaktaki eski mekân, yoksa null
Moving.OpeningNight;                     // bu gece bu mekânın ilk gecesi mi? Sabaha kadar doğru
G.Venue.moved; G.Venue.opened;           // taşınılan ve kapıların ilk açıldığı gece (0: daha açılmadı)
```

**Sistemin mekâna bağlı bir durumu varsa** şunlardan birini seç:

| Durum | Nerede dursun |
| --- | --- |
| Eşyaya, odaya ya da binanın yapısına ait | `LayoutData` ya da `ItemData` içinde bir alan. Salonla birlikte saklanır, başka bir şey gerekmez |
| Her mekân için ayrı ama salonda değil (ev sahibinin zammı) | Kendi kaydında, `tier` ile (`Building.houses`) |
| Eski mekânda kalmalı, yenisinde baştan başlamalı | `MovingOut(old)` içinde `old`'a yaz, kendi kaydından sil (`Staff`) |
| Yalnız o mahalleye ya da güne ait | `MovedIn` içinde sıfırla (`Guests`, `CityNights`) |
| Oyuncunun kendisine ait | Hiçbir şey yapma, kendiliğinden gelir (hedefler, sayaçlar, borç, olayların bekleme süresi) |

- Eşya numaraları her salonda 1'den başlar. Eşya numarası tutan kayıt (krupiyenin masası) taşınınca sıfırlanmalı.
- `Rooms`, `Renovation`, `Wear`, `G.OutOfUse` ve `G.Value` yalnız içinde oturulan mekânı bilir. Eski mekân için `VenueData`'yı doğrudan oku.

**Eski mekân** (#333): `Economy/OldVenues.cs` işletir ve satar (`Order` 36: borç taksiti ve maaştan önce), ekranı `OldVenuesView.cs`.

```csharp
var old = G.Find<OldVenues>();
OldVenues.ManagerOf(v);                  // v: Moving.Past içindeki mekân; null: kapalı bekliyor
old.GrossOf(v);                          // oradayken son 7 gecenin ortalama brüt geliri
old.EarnedBy(v, skill);                  // müdürle gecelik gelir
old.CostOf(v, manager);                  // kira, elektrik, maaşlar; manager null: yalnız kira
old.SalePrice(v);                        // bedelin %60'ı, bina alındıysa onunki de
old.Sell(v); old.Hire(v, manager); old.Dismiss(v);   // yalnız gündüz ya da haritada
```

- Taşınırken kendi müdürünüz orada kalmadıysa ve aday seçilmediyse mekân hemen satılır. `Moving.Past` yalnız satılmamış mekânları tutar.
- Gece sonunda mekân başına tek para satırı düşer, adı mekânın adıdır (`ReportSheet.venues`). Kâr (`NightReport.Profit`) bunu da sayar.
- Açık eski mekân kendi taban ısısının yarısını ekler. Müdürsüz mekân yalnız kira yazar.
- Yıpranma, olaylar ve rakipler eski mekâna karışmaz.
- Sayıların hepsi `OldVenues.cs` başındaki `OldVenueNumbers` içinde. F1: müdür tut, çıkar, üç zararlı gece.

**Yeni mekânın ilk günü rehberi** (#438): kuralları `FirstNight.Tour`, ekranı `GuideView.Tour`. İlk gecenin rehberinden farkı: hiçbir harcamayı kapatmaz ve "Skip guide" ile atlanır.

| Mekân | Adımlar |
| --- | --- |
| 2 | Krupiyeli bir masa, elektrik tadilatı, ilk oda |
| 3 | Video poker, sahne, şarkıcı |

- Adım salona bakarak bulunur: önceden yapılan sorulmaz, parası yetmeyen atlanır, para gelince döner. Hiç oyunu ve parası olmayana "Loans" gösterilir.
- Kayıtta yalnız `Save.tour` durur (rehberi süren mekân). Haritadan taşınınca yazılır; atlanınca ve kapılar açılınca 0 olur. Alanı olmayan eski kayıtta rehber çıkmaz.
- F1: **FirstNight** altında "First day guide: nightclub" ve "casino". Moving'in taşıma düğmeleri rehbersizdir. Resimler: **Casino > Yeni Mekân Rehberi Galerisi**.

**Yeni bir mekân görünüşü** (örnek `CasinoVenue.cs` ve `CasinoShell.cs`, #338):

- `<Mekân>Venue.cs`: `Look`, ölçü, `Hall()`, `Upgrade` (eski kayıttaki yer tutucu salonu bir kere çevirir, `Moving.Loaded` çağırır) ve deneme eşyası. Ortak kısmı `VenueKit` yapar. `VenueDefs` satırında `hall` ve `newFloor`.
- `<Mekân>Shell.cs`: duvar, ışıyan parçalar (`ClubGlow.Tube`), gece ışıkları, giriş. `RoomView.Build` ve `RoomParts` yeni `look` sayısını tanımalı; `Mood` kendi gece rengini alır, `GameRunner.Update` açar.
- Odalar: `RoomDefs.Lots` içinde yerler (duvarlarla birlikte salonun enine eşit), `fronts` içinde ön yüz.
- Yeni zemin `Tools/make_textures.py`, `Mats.FloorNames` ve `FloorKeys`; yeni duvar `Pal` ve `Palette.RoomWalls`. Hepsi listelerin **sonuna**; hangi mekânda seçileceği `GameMode.FloorChoices` ve `WallChoices`. Sonra **Casino > Kurulumu Yenile**.
- Resimleri `CasinoGallery` (Casino > Kumarhane Galerisi) çeker; üç mekânı yan yana `Builds/casino_three.png` gösterir.

F1'de **Moving**: "Move to the nightclub" ve "Move to the casino" tek düğmeyle taşır, "Furnish the club for 60 guests" ya da "Furnish the casino" oyunları koyar, bütün odaları açıp döşer, "Frame" gecenin kare süresini gösterir.

## Binanın çevresi
`Venue/Surroundings.cs` üç mekânın etrafını kurar: liman, çarşı, sahil (`VenueDef.district`). Şekiller `SurroundingShapes.cs` içinde. Yalnız görüntüdür: tıklanmaz, yürüme ağına girmez, kayda yazılmaz.

- Bütün ölçüler `Site` üzerinden salondan gelir. Salon büyüyünce çevre kendiliğinden dışarı açılır.
- Alçak eşya `props`, yüksek yapı `tall[duvar]` içine çizilir. Kameranın önünde kalan yanın yüksek yapıları gizlenir. Alçak eşya binaya boyunun 1,2 katından yakın durmasın, yoksa salonu örter; `SurroundingsTests` bakar.
- Soluk görünmesi `Backdrop.mat` ile olur: renk arka planın rengine karışır, gerçek saydamlık değildir. Payları `Surroundings` başındadır.
- Müşteri kaldırımdan gelir (`Surroundings.Arrive`) ve kaldırımda uzaklaşır (`Passer`). Uzaklaşan artık kalabalıkta sayılmaz, gece onu beklemez.
- Devriye ve arabaların sokağı yalnız ilk mekândadır (`Street`, `GameMode.HasStreet`).

## Olay nasıl eklenir

Her olay **tek küçük bir sınıf**. `Tycoon/Events/` içine yaz, `Events` onu kendiliğinden bulur. Yazıları hazır: `EventTexts` (docs/OLAYLAR.md'deki numarayla). `Game.cs`, `Events*.cs` ve ekran değişmez.

**Kart** (oyun durur, seçenek sorulur): `CardEvent`.

```csharp
namespace Casino.Tycoon
{
    /// 2.6 Komşular gürültüden şikâyetçi.
    public class NoiseEvent : CardEvent
    {
        public override string Id => "2.6";
        public override int Cost(string key) => key == "soundproof" ? 400 : key == "gift" ? 60 : 0;

        public override Outcome Choose(string key)
        {
            if (key == "ignore") G.Add(Stat.Heat, 8, "Noise complaint");
            return Outcome.Done;
        }
    }
}
```

**Anlık olay** (gece salonda ikon çıkar, süresi dolmadan bakılır): `InstantEvent`.

```csharp
namespace Casino.Tycoon
{
    /// 2.5 Tesisat patlaması.
    public class PipeEvent : InstantEvent
    {
        public override string Id => "2.5";
        public override Ico Icon => Ico.Drop;
        public override float Chance => .1f;                        // gece başına ihtimal
        public override Role[] Helpers => new[] { Role.Technician };
        public override Act Work => Act.Fix;
        public override int Cost(Live e) => 80;                     // yalnız oyuncu tıklarsa

        public override void Missed(Live e) => G.Add(Stat.Reputation, -2, "Flooded floor");
    }
}
```

Bu ikisi örnek, sayıları ve etkileri kendi işinde belirle. Depoda çalışan örnekler: `RaiseEvent.cs` (3.1), `LitterEvent.cs` (1.5).

| Ne | Ne işe yarar |
| --- | --- |
| `Id` | OLAYLAR.md numarası |
| `MinTier` | En erken geldiği mekân (1) |
| `Cooldown` | Rastgele tekrar gelmeden önce geçen gece (4) |
| `CanHappen()` | Rastgele gelme şartı |
| `MayHappen()` | Yalnız gece açılan kartın gündüzden belli olan şartı. Yazılmazsa `CanHappen()` sorulur; gece müşteri arayan kart bunu yazmazsa kendine yuva açamaz (#1365) |
| `Prepare()` | Kişisini seçer; `false`: şu an olamaz. Elle çağırmada da sorulur |
| `Mods(m)`, `NightEnd(report)` | Ortak değerlere katkı, gece sonu |
| Kart: `Weight`, `Morning` | Seçilme payı (0: yalnız `Open` ile gelir); gündüz mü sorulacak |
| Kart: `Cost`, `WhyNot` | Düğmedeki bedel (altyapı düşer); kapalı seçeneğin nedeni, `""`: metindeki neden |
| Kart: `OnCredit` | `true`: parası yetmese de seçilir, kasa eksiye düşer (vergi cezası) |
| Kart: `Ask` | Seçenek önce "kim?" diye sorar: kişi listesi ve "Back"; bedel kişi seçilince düşer, `Choose` kişinin anahtarıyla çağrılır (`LessonEvent`) |
| Kart: `Phone` | `true`: konuşan telefonda, kart telefon olarak çizilir (rakip patronlar) |
| Kart: `Fill`, `SpeakerName`, `MakeFace` | `{name}` `{rival}` `{cost}` `{odds}`, konuşanın adı ve yüzü. Şans için `Odds(.6f)`: "60%" |
| Anlık: `Icon`, `Seconds`, `Chance` | İkon, süre, gece başına ihtimal (0: yalnız başka sistem başlatır) |
| Anlık: `Helpers`, `Alone`, `Work`, `WorkSeconds` | Kim gider, kendisi mi gider, ne yapar |
| Anlık: `Place(e)` | `e.agent`, `e.item` ya da `e.spot`'u doldurur |
| Anlık: `Solved`, `Missed`, `GrowsInto` | Sonuçlar; bakılmazsa neye dönüşür (anlık ya da kart) |
| Anlık: `CanAttend` | `false`: yalnız bilgi veren ikon, tıklama salona geçer (`OfficerEvent`) |

- Göstergeler yine yalnız `G.Add` ile değişir. Kartta seçilen seçeneğe `Choose` bakar ve `Outcome` döner: `Done`, `Failed` (tutmadı yazısı), `Again` (kalanlar yeniden sorulur), `Later` (yazı yok, sonucu sonra).
- Olayın **kaydedilecek verisi** varsa (borç, günler sonra gelen sonuç) onu ayrı bir `GameSystem<T>` yaz; olay sınıfı kayda girmez.
- Sabit geceler ve kahvehanenin sıralı hikâyesi (`StoryOn`, 10. grup) `EventCalendar` içinde.
- Başka bir sistemden başlatmak: `G.Find<Events>().Start("2.1")` (anlık), `.Open("6.4")` (kart).
- Denemek: **F1** menüsünde 47 olayın düğmesi var; yazılmayanlar "Not made yet" der.

## Borç

`Economy/Debt.cs` bankayı ve tefeci Rıza'yı tutar (`Order` 38: taksit kiradan ve maaştan önce), ekranı `LoanView.cs`.

```csharp
var debt = G.Find<Debt>();
debt.Of(Lender.Shark).left;               // kalan taksit, 0: borç yok
debt.WhyNot(Lender.Bank, 500);            // null: alınabilir
debt.Borrow(Lender.Bank, 500);
G.Report.Profit;                          // gecenin kârı: anapara sayılmaz, faiz giderdir
```

- Kâr soran kod `Total(Stat.Cash, false)` yerine `NightReport.Profit` okur.
- Gece için gündüz ödenen para da gecenin gideridir (#596): şarkıcı, gala, reklam, borç faizi ve kart bedeli. Yeni bir gider eklenirse `NightReport.ForTonight` ve `ReportSheet.CostOf` ikisi de bilmeli. Geç hedef `GoalProfit` okur: galanın ücreti hedeften düşülmez.
- Üç kaçan taksitte sabah haciz olur: eşyalar `Shop.Forget` ile bedelsiz gider. Borç kapanmaz ya da son oyun giderse `Debt.Ending`.
- Sayıların hepsi `Debt.cs` başındaki `DebtNumbers` içinde, yeraltı kartları `UnderworldEvents.cs` içinde.

## Rakipler

`Economy/Rivals.cs` üç rakibi, ortak müşteri pazarını, haftalık sıralamayı ve iddiayı tutar (`Order` 75: gala girişi ve geç hedef ödülü de kâra yazılınca), ekranı `RankingView.cs`.

```csharp
var rivals = G.Find<Rivals>();
rivals.Of(District.Market).Week;           // rakibin son 7 gecede kazandığı
rivals.OurWeek;                            // bizimki, NightReport.Profit toplamı
rivals.Ranking;                            // son sıralama, ilk 7 geceden önce boş
rivals.Hit(District.Coast, -6);            // rakibin itibarı (ve cazibesi) değişir
```

- Bizim talebimize yalnız mahallemizdeki rakip karışır (`Mod.Demand`, 0.8-1.25). Çarpan gece sonunda hesaplanıp saklanır.
- Sayıların hepsi `Rivals.cs` başındaki `RivalNumbers` içinde, kartlar `RivalEvents.cs` içinde.
- "Look inside": rakibin salonunun resmi (`RivalHall.cs`, #777). Yalnız bakılır; salon uzakta kurulur, çekilir, kaldırılır. Müşteri sayısı ne kadarsa o kadar dolu görünür.
- F1: rakiplerin itibarı ve haftası, "Ranking now".

## Anlatım: gazete, sahne, telefon

Hepsi `Tycoon/Narration/` içinde. Ekranda biri varken `Narrator.Busy` doğrudur, `TycoonHud.I.Blocks` da onu sayar. Sabahın sırası: ara sahne, haciz penceresi, gazete, kartlar, öteki pencereler.

```csharp
G.Find<Press>()?.Tell(NewsTexts.Notice);            // yarın sabah için haber; basılıp basılmayacağına Press karar verir
PressPhoto.Take(NewsTexts.Robbery, yer, 2.4f);      // o habere özel fotoğraf; yoksa gecenin genel karesi basılır
SceneStage.I.Play(sahne);                           // sahneler Moments içinde
```

- **Gazete** (`Press`): sabah tek gazete, gecenin en büyük haberi. Son 10 sabahta en çok 4 tane, sayılar `PressNumbers` içinde. Yeni haber: `NewsTexts`'e bir satır, olduğu yerde `Tell`. `Ink` haberin ne kadar beklediğini söyler. Fotoğraf kaydedilmez.
- **Sahne** (`Moments`): üç açılış gecesi, ilk baskın, haciz, 1 numara. Oyun durur (`Sim.Scene`), tıklayınca geçilir. Açılış sahnesi ortaktır, adını `VenueDef`'ten alır; kumarhanede `Grand` üstüne konfeti ve kıyının eski patronunu ekler.
- **Telefon** (`PhoneView`): kartta `Phone => true` yeter.
- F1: **Moments** altında altı sahne, **Press** altında bütün gazeteler.
- **Mekâna ilk giriş** (`VenueIntro`) her mekânda aynı sahnedir: döküntü, işçiler, sonunda unvan. 20 metreden uzun salona ikinci işçi ekibi gelir.
- Galeriler sahneyi ve gazeteyi kendiliğinden geçer. Bakacak olan `PlayGallery.KeepStory = true` yapar. Kumarhanenin açılışı: **Casino > Kumarhane Açılışı Galerisi**.

## Ses ve ısı ışığı

Sesleri `SoundKit` kodla üretir (eskiler `Sfx.cs` içinde). Müzik yok. Yeni ses `Sfx.cs`'teki ses bölümlerinden birine de yazılır (masalar, kalabalık, uyarılar), oyuncu bölümleri ayrı kısar (#670).

```csharp
Sfx.Play("jackpot");                          // arayüz ve olay sesi
Sfx.At("glass", yer, .5f);                    // salonun bir yerinden: uzaktaki kısık, kalabalıkta seyrek
Sfx.Now("flip", yer, .4f);                    // görünen hareketle tam aynı anda: sıra beklemez (#695)
Sfx.Duck(1.5f);                               // önemli ses çalarken salon kısılır
```

- **Yeni olayın sesi:** `EventSounds` içinde bir satır. Anlık olayların sesi birbirine benzemesin, `SoundTests` bakar. 6.3 jackpot orada hazır: ikon çıkınca kendiliğinden çalar.
- Yeni oyun yalnız `Venue` ile verdiğin mekânda satılır (#1009). Sonrakilerde de satılacaksa `OnlyHere` değerini kapat.
- **Yeni makinenin sesi** paketin `HandSound` değerinden gelir. Ekranda el başlayınca çalar.
- **Masanın sesi hesaptan değil görünen elden gelir** (#695): masa o anda `Say("flip")` der (`TableRound`), `TableSounds` çalar. Kameraya en yakın masanın bütün sesleri, ötekilerin yalnız ana sesi (`main`) duyulur.
- **Çalışanın anlık hareketi** (içki çalkalama, kavgaya girme, para uzatma) `PeopleSounds.moments` içinde, sırasını bekleyebilen sesler `rules` içinde.
- **Kayıtlı ses:** `Assets/Resources/Audio/` içine sesin adıyla konur (`flip_1.ogg`, `flip_2.ogg` aynı sesin iki çekimi), kodla üretilenin yerine kendiliğinden çalar. Adı ve kaynağı `CREDITS.md`'ye yazılmazsa `SyncedSoundTests` kızar. Şimdiki kart, fiş ve zar kayıtlarını `Tools/make_sounds.py` hazırlar: baştaki sessizliği keser, yüksekliği eşitler.
- **Uğultu** (`HallHum`) içerideki müşteriye göre artar, ışıklar kapanınca susar.
- **Isı ışığı** (`HeatLight`): ısı 60'tan sonra ekranın kenarında kırmızı ve mavi. Bütün panellerin arkasındadır.
- F1: **HallSounds** altında her sesin düğmesi, **HeatLight** altında ısı 60, 80, 100. Kulakla dinlemek için **Casino > Sesleri Dosyaya Yaz**.
- Dışarıdan ses eklenirse yalnız CC0, kaynağı `CREDITS.md`'ye.

## Kayıt

- Asıl dosya: `house-edge.json`. Sabah, geceden hemen önce, rapor açılınca ve çıkışta yazılır. Gece kapatan, o akşamdan sürer.
- Yanında `house-edge-morning.json`: şimdiki mekâna girilen sabah. Yalnız taşınınca yazılır, yalnız "Try again" okur. Başka oyundan ya da mekândan kaldıysa sayılmaz.
- Kaydedilecek her şey `Data` içinde. `Dictionary` kaydedilmez, `List` kullan.
- Alan eklenir, silinmez, adı değişmez. Sistemin sınıf adı da kayıttaki adıdır, sonradan değiştirme.

## Testler

Unity'de **Window > General > Test Runner > EditMode**. Hangi testlerin koşulacağı `AGENTS.md`'de, "PR'dan önce" bölümünde: temel testler ve işinin testleri. `Make.Day(...)` gündüzde bekleyen bir oyun, `Make.PlayNight(g)` ekransız bir gece verir.

## Hazır eşya modeli nasıl alınır (#949)
Berke'nin seçtiği eşyaların Blender kodu `Tools/item_models/` içinde, resimleri `docs/gorseller/atmosfer/` içinde.

1. Adları gör: `blender --background --factory-startup --python Tools/make_item_models.py -- liste`
2. Eşyanı `Tools/make_item_models.py` içindeki `CHOSEN` listesine ekle. Oyuncunun seçeceği kumaş ya da boya hangi malzemeyse `"A"` olarak yaz. Ahşap kendiliğinden `B` olur.
3. Üret: `... --python Tools/make_item_models.py -- samovar`. Dosya `Assets/Resources/Models/samovar.bytes` olur, `.meta` ile gönderilir. Modelin üstüne yazı yazacaksan `Bitter-Bold` ya da `Inter-SemiBold` kullan (`machines.py` içindeki `say`): Windows yazı tipleri herkeste yok.
4. Çiz: `s.k.Model(ModelFile.Get("samovar"), name => ModelColour(s, name));`

- Hiçbir model piyanodan ağır olmaz, betik kendisi inceltir. `AGIR` yazarsa dosya yazılmamıştır, modeli elle sadeleştir. Bugün böyle olanlar: poker, chandelier, flowertower.
- Çuha yazısı ve ekran resmi dosyada düz renktir. Üstünü oyunun kendi baskısı (`PrintAtlas`) ya da ekranı (`MachineScreen`) çizer.
- `ItemModelTests.Names` listesine adını ekle.

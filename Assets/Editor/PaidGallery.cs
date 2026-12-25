using System.Collections;
using System.Linq;
using Casino.Tycoon;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
using static Casino.EditorTools.PlayGallery;

namespace Casino.EditorTools
{
    /// Tadilat onayı, ödenen bedeller ve silinmeyen geri alma listesi (#503): Venue ve Rooms pencerelerini üç mekânda, iki yazı boyunda gezer.
    /// Resimler Builds/paid_*.png.
    public static class PaidGallery
    {
        const int Quiet = 40;
        static Game G => Game.I;
        static World W => World.I;
        static Renovation Works => G.Find<Renovation>();
        static Rooms Rooms => G.Find<Rooms>();

        [MenuItem("Casino/Ödenen Bedel Galerisi")]
        public static void Run() => PlayGallery.Run("ODENEN BEDEL", Walk);

        static VisualElement Card(string card, string label, string name) => Root.Query(className: card).ToList().Find(c => c.Q<Label>(className: label).text == name);
        static VisualElement Work(RenovationKind k) => Card("vs-work", "vs-name", Renovation.Of(k).name)?.Q(className: "vs-buy");
        static VisualElement Room(RoomKind k) => Card("rooms-card", "rooms-name", Rooms.Def(k).name)?.Q(className: "rooms-buy");
        static bool Says(string words) => Root.Q("window").Query<Label>().ToList().Any(l => l.text.Contains(words));
        static VisualElement UndoButton => Root.Q(className: "tr").Q(className: "btn");

        static IEnumerator Walk()
        {
            var text = Settings.Text; // oyuncunun ayarı
            try { for (var e = Steps(); e.MoveNext();) yield return e.Current; }
            finally { Settings.Text = text; }
        }

        static IEnumerator Steps()
        {
            Settings.Text = TextSize.Normal;
            TextFit.Forget();
            GameRunner.I.StartNew(); yield return 5;
            foreach (int tier in new[] { 1, 2, 3 })
            {
                if (tier == 1) G.MoveIn(VenueDefs.Of(1).Make(), 1500); else Check(G.Find<Moving>().Jump(tier) == null, $"{tier}. mekâna geçilemedi");
                yield return 2;
                if (IntroStage.I) IntroStage.I.End();
                G.Find<FirstNight>().Again(false);
                G.Set(Stat.Cash, 900000, "Test");
                yield return 200; // uyarı kaybolsun

                var plant = Catalog.Get("plant").NewData();
                Check(ItemShop.FindSpot(W, plant), "bitkiye yer yok");
                int before = G.Cash; W.Add(plant); int price = before - G.Cash;

                // ---------- tadilat: ilk basış sorar ----------
                Click(MenuButton("Venue")); yield return Quiet;
                int cash = G.Cash;
                Click(Work(RenovationKind.Walls)); yield return 5;
                Check(!Renovation.Has(RenovationKind.Walls) && G.Cash == cash && Work(RenovationKind.Walls).Q<Label>().text.EndsWith("?") && Says("This cannot be undone"), $"{tier}: ilk basış sormadı");
                for (var e = Look($"{tier}_venue_ask"); e.MoveNext();) yield return e.Current;
                Click(Work(RenovationKind.Paint)); yield return 5;
                Check(Work(RenovationKind.Paint).ClassListContains("ask") && !Work(RenovationKind.Walls).ClassListContains("ask"), $"{tier}: soru öteki karta geçmedi");
                Click(MenuButton("Venue")); yield return 5; Click(MenuButton("Venue")); yield return 5;
                Check(!Work(RenovationKind.Paint).ClassListContains("ask"), $"{tier}: pencere kapanınca soru unutulmadı");
                foreach (var r in VenueNumbers.Renovations)
                {
                    if (Works.WhyNot(r) != null) continue;
                    int had = G.Cash, pay = Works.Price(r);
                    Click(Work(r.kind)); yield return 3; Click(Work(r.kind)); yield return 3;
                    Check(Renovation.Has(r.kind) && G.Cash == had - pay && Says($"Paid {Lang.Money(pay)}"), $"{tier}: {r.name} alınamadı ya da bedeli yazmıyor: {G.Cash}");
                    if (r.kind == RenovationKind.Walls) for (var e = Look($"{tier}_venue_one"); e.MoveNext();) yield return e.Current;
                }
                Check(Says(Lang.Money(cash - G.Cash)), $"{tier}: tadilat toplamı yazmıyor");
                for (var e = Look($"{tier}_venue_all"); e.MoveNext();) yield return e.Current;
                Click(MenuButton("Venue")); yield return 5;

                // ---------- geri alma düğmesi ----------
                cash = G.Cash;
                Check(!UndoButton.ClassListContains("off"), $"{tier}: geri alma düğmesi söndü");
                Click(UndoButton); yield return 5;
                Check(!W.data.items.Exists(i => i.type == "plant") && G.Cash == cash + price && Renovation.Done >= 4, $"{tier}: saksı geri alınmadı: {G.Cash}, {Renovation.Done}");

                // ---------- odalar ----------
                Click(MenuButton("Rooms")); yield return Quiet;
                cash = G.Cash;
                var kinds = Rooms.OnSale.Select(r => r.kind).ToArray();
                foreach (var k in kinds)
                {
                    Click(Room(k)); yield return 3;
                    if (k == kinds[1]) for (var e = Look($"{tier}_rooms_ask"); e.MoveNext();) yield return e.Current;
                    int had = G.Cash;
                    Click(Room(k)); yield return 3;
                    Check(Rooms.Has(k) && Says($"Paid {Lang.Money(had - G.Cash)}"), $"{tier}: {k} alınamadı ya da bedeli yazmıyor: {Rooms.WhyNot(Rooms.Def(k))}");
                }
                if (Rooms.SellsWider)
                {
                    var wider = Root.Q("parcel-Shop");
                    Click(wider.Q(className: "rooms-buy")); yield return 3; Click(Root.Q("parcel-Shop").Q(className: "rooms-buy")); yield return 3;
                    Check(Rooms.IsWide && Says("Paid " + Lang.Money(Rooms.PriceOf(Rooms.ParcelOf(Parcel.Shop), G.Venue.tier))), "salon genişlemedi ya da bedeli yazmıyor");
                }
                Check(Says(Lang.Money(cash - G.Cash)) && Says("Paid in total"), $"{tier}: oda toplamı yazmıyor");
                for (var e = Look($"{tier}_rooms_all"); e.MoveNext();) yield return e.Current;
                Click(MenuButton("Rooms")); yield return 5;
            }

            // ---------- bedeli bilinmeyen eski kayıt ----------
            GameRunner.I.ToMenu(); yield return 5;
            var file = Saves.Read(out _);
            Check(file.systems.RemoveAll(s => s.id is "Renovation" or "Rooms") == 2, "kayıtta iki sistem yok");
            Saves.Write(file);
            GameRunner.I.Continue(); yield return 200;
            foreach (var name in new[] { "Venue", "Rooms" })
            {
                Click(MenuButton(name)); yield return Quiet;
                Check(Root.Q("window") != null && !Says("Paid $") && !Says("Paid for") && !Says("Paid in"), name + ": eski kayıtta bedel yazıyor");
                for (var e = Look("old_" + name.ToLowerInvariant()); e.MoveNext();) yield return e.Current;
                Click(MenuButton(name)); yield return 5;
            }
        }

        /// Aynı ekran iki yazı boyunda; taşan ve kesilen yazıya da bakılır.
        static IEnumerator Look(string name)
        {
            foreach (var (size, tail) in new[] { (TextSize.Large, "_large"), (TextSize.Normal, "") })
            {
                Settings.Text = size; yield return 8;
                Shot("paid_" + name + tail);
                TextFit.Look(Root, "paid_" + name + tail);
            }
        }
    }
}

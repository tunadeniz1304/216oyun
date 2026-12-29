using System;
using System.Collections.Generic;
using System.Linq;

namespace Casino.Tycoon
{
    /// Karton kutu (#974): gündüz satmak istemediğin eşya kutuya girer, sonra geri alınır. Yer sınırı yoktur.
    /// Kutudakiler salonun kaydında ayrı listede durur (LayoutData.box): puan vermez, gider yazmaz, yıpranmaz. Geri alma ve kayıt salonla birlikte gelir.
    public class Storage : GameSystem
    {
        public const string Put = "Put in the box", PutAll = "Put them in the box";

        /// Kutuya giremiyorsa nedeni. Kupa salonda kalır; son çalışan oyun da, satışta olduğu gibi.
        public static string WhyNot(ItemData d, LayoutData hall) =>
            Trophies.Is(d.type) || hall.items.Exists(i => i.host == d.id && Trophies.Is(i.type)) ? Trophies.Stays : TableWarnings.WhyNotDelete(d, hall);

        /// Taşınırken kutu seninle gelir: eski mekânda kalsa bir daha alınamazdı.
        List<ItemData> carried;
        readonly List<float> worth = new(); // taşınmadan önceki satış değerleri
        public override void MovingOut(VenueData old)
        {
            if (MoveNumbers.CarryCost(G) is > 0 and var fee) G.Add(Stat.Cash, -fee, "Carrying the box");
            carried = old.hall.box;
            worth.Clear();
            foreach (var d in carried) { d.paid = d.basis > 0 ? d.paid > 0 ? Math.Min(d.paid, d.basis) : d.basis : Economy.Price(d); worth.Add(Economy.Worth(d)); }
            old.hall.box = new();
        }
        public override void MovedIn()
        {
            if (carried == null || G.Venue == null) return;
            for (int i = 0; i < carried.Count; i++)
            {
                var d = carried[i];
                d.id = G.Venue.hall.nextId++; d.host = 0; G.Venue.hall.box.Add(d);
                if (d.basis > 0) (d.book, d.basis) = (worth[i], Economy.Price(d)); // yeni mekânın pahalı fiyatı eskimiş eşyaya değer katmasın (#1160)
            }
            carried = null;
        }

        public override void MovePanel(VenueDef to, UnityEngine.UIElements.VisualElement panel) => StorageView.MovePanel(G, panel);

        public override void BuildUI(TycoonHud hud) => StorageView.Attach(hud, G);

        public override void Dev(DevMenu m)
        {
            m.Row("In the box", () => $"{G.Venue?.hall.box.Count ?? 0} items");
            m.Button("Put three items in the box", () =>
            {
                if (!GameMode.Building || World.I.data != G.Venue?.hall) { Hud.I.Toast("Only by day"); return; }
                BuildController.I.Cancel();
                BuildController.I.Select(null);
                foreach (var d in World.I.data.items.Where(i => WhyNot(i, World.I.data) == null).Take(3).ToList()) World.I.PutInBox(d.id);
            });
        }
    }
}

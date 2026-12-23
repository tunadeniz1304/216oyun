using System;
using System.Collections.Generic;
using UnityEngine;

namespace Casino.Tycoon
{
    /// Yönlendirmenin adımları. None: yönlendirme bitti ya da daha mekân alınmadı.
    public enum GuideStep { None, Table, Dealer, Reach, Open }

    /// Yönlendirmeli ilk gece: masa al, çırağı masaya ver, kapıları aç. İlk gece açılana kadar başka harcama yapılmaz.
    /// Adım kaydedilmez, salona bakarak bulunur: oyuncu ne satarsa satsın, oyunu nerede kapatırsa kapatsın hep doğru adımda kalır.
    public class FirstNight : GameSystem<FirstNight.Save>
    {
        [Serializable] public class Save { public bool done; }

        /// Kapalı harcamanın nedeni.
        public const string Later = "Opens after your first night";

        /// Önce burası cevap versin: hem dükkâna hem "gece neden açılamıyor" sorusuna.
        public override int Order => -10;

        /// Yönlendirme sürüyor mu? Başka sistem harcamasını kapatmak için sorabilir: G.Find<FirstNight>()?.Guiding == true
        public bool Guiding => !Data.done && G.Venue != null;

        // ---------- akış ----------
        /// Bu sistemden önceki kayıtta ilk gece geçmişse yönlendirme hiç başlamaz.
        public override void Loaded() { if (G.Night > 1 || G.Report != null) Data.done = true; }
        public override void NightStart() => Data.done = true;

        // ---------- hangi adım ----------
        public GuideStep Step
        {
            get
            {
                if (!Guiding) return GuideStep.None;
                bool any = false, dealt = false;
                foreach (var d in G.Venue.hall.items)
                {
                    if (HouseEdge.Of(d.type) == null) continue;
                    any = true;
                    if (G.OutOfUse(d) != null) continue;
                    dealt = true;
                    if (Seats(d) > 0) return GuideStep.Open;
                }
                return dealt ? GuideStep.Reach : any ? GuideStep.Dealer : GuideStep.Table;
            }
        }

        /// Müşterinin ulaşabildiği yer sayısı. Ekran yoksa bütün yerler sayılır.
        int Seats(ItemData d)
        {
            if (G.Find<NightFloor>()?.Seats(d) is { } reachable) return reachable;
            int n = 0;
            foreach (var s in Catalog.Build(d).seats) if (s.kind is SeatKind.Table or SeatKind.Slot) n++;
            return n;
        }

        /// Oyuncunun bakması gereken masa: önce krupiyesi olmayan ama müşterinin ulaşabildiği. Hepsi çalışıyorsa null.
        public ItemData Problem
        {
            get
            {
                ItemData closed = null, far = null;
                foreach (var d in G.Venue?.hall.items ?? new List<ItemData>())
                {
                    if (HouseEdge.Of(d.type) == null) continue;
                    bool near = Seats(d) > 0;
                    if (G.OutOfUse(d) == null) { if (!near) far ??= d; }
                    else if (closed == null || near && Seats(closed) == 0) closed = d;
                }
                return Step == GuideStep.Reach ? far : closed;
            }
        }

        public override string WhyClosed() => Step switch
        {
            GuideStep.Table => "Buy a game table first",
            GuideStep.Dealer => "Your table needs a dealer",
            GuideStep.Reach => "Guests cannot reach your table",
            _ => null
        };

        // ---------- harcama ----------
        /// İlk gece açılana kadar dükkânda yalnız oyunlar durur. Kilitli oyunların mekânını ItemShop söyler.
        public override int? TierOf(ItemDef d) => Guiding && HouseEdge.Of(d.key) == null ? 0 : null;

        /// Bu eşyaya şimdi para harcanabilir mi? Harcanabiliyorsa null. old: değişmeden önceki hâli, yeni alınıyorsa null.
        /// Oyunlardan yalnız biri alınır: hangisiyle açacağı oyuncunun ilk kararıdır (DECISIONS D-30 Ek 4), ikincisi ilk geceyi bekler.
        public static string WhyNot(ItemData old, ItemData now)
        {
            if (Game.I?.Find<FirstNight>() is not { Guiding: true } first) return null;
            if (HouseEdge.Of(now.type) != null) return old == null && first.HasTable ? Later : null;
            return old == null || Economy.Worth(now) > Economy.Worth(old) ? Later : null;
        }

        bool HasTable => G.Venue.hall.items.Exists(d => HouseEdge.Of(d.type) != null);

        /// Bu mekânda alınabilen en ucuz oyun.
        public ItemDef Cheapest
        {
            get
            {
                ItemDef best = null;
                foreach (var d in Catalog.All)
                    if (HouseEdge.Of(d.key) != null && GameMode.InShop(d) && !GameMode.Locked(d) && (best == null || Economy.Price(d.NewData()) < Economy.Price(best.NewData()))) best = d;
                return best;
            }
        }

        /// Oyuncu masasız ve masa alamayacak kadar parasız kalamaz: eksiği açılış avansı tamamlar (DECISIONS D-30 D).
        /// Harcamalar kapalı olduğu için olağan oyunda gerekmez; olay kartı, eski kayıt gibi yollar için durur. Verilen parayı döner.
        public int Advance()
        {
            if (G.Phase != Phase.Day || Step != GuideStep.Table || Cheapest is not { } table) return 0;
            int missing = Mathf.CeilToInt(Economy.Price(table.NewData())) - G.Cash;
            if (missing <= 0) return 0;
            G.Add(Stat.Cash, missing, "Opening advance");
            return missing;
        }

        // ---------- ekran ve deneme ----------
        public override void BuildUI(TycoonHud hud) => GuideView.Attach(hud, this, G);

        public override void Dev(DevMenu m) =>
            m.Row("Guide", () => Step.ToString(), ("−", () => Again(false)), ("+", () => Again(true)));

        /// F1 menüsü: yönlendirmeyi bitirir ya da yeniden başlatır.
        public void Again(bool on)
        {
            Data.done = !on;
            if (Hud.I) Hud.I.ModeChanged(); // dükkândaki kartlar yenilensin
        }
    }
}

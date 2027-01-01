using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Casino.Tycoon
{
    /// Oda penceresi: solda binanın planı, sağda satılan odalar (fiyat, gecelik kira, ne açtığı).
    public partial class Rooms
    {
        VisualElement body, left, list, swapButton, planView;
        Label hint;
        RoomKind? source;
        readonly Dictionary<RoomKind, (string why, int drinks, int vips, string place)> targets = new();
        RoomKind? hover; // planda parlayan oda
        RoomKind? selected; // kartı ve planda seçili oda
        readonly Dictionary<RoomKind, VisualElement> cardOf = new();
        Parcel? hoverParcel; // parsel kartının üstünde: planda binanın büyüyeceği yer görünür
        float MoreWide => hoverParcel == Parcel.Shop && !IsWide ? WiderByOf(Tier) : 0;
        float MoreDeep => hoverParcel is Parcel.Deeper or Parcel.Yard && !Owns(hoverParcel.Value) ? DeeperBy : 0;
        float hoverSize; // alınmamış odanın üstünde durulan boyu: planda açılacağı yer görünür

        public static string FreeSpaceText(LayoutData hall) => HallPlan.Spread(hall) ? $"{3 - hall.rooms.Count} of 3 sides" : $"{Lang.Dec(RoomOrder.Free(hall), "0.0")} of {Lang.Dec(hall.room.w, "0.0")} m";
        public static string WidthText(float width) => $"{Lang.Dec(width, "0.0")} m";

        public override void BuildUI(TycoonHud hud)
        {
            if (World.I) { World.I.Changed -= RoomCurtain.Place; World.I.Changed += RoomCurtain.Place; RoomCurtain.Place(); }
            hud.MenuButton(Ico.Room, "Rooms", () => hud.Window("Rooms", p =>
            {
                hover = null;
                hoverParcel = null;
                selected = null;
                cardOf.Clear();
                Forget();
                p.AddToClassList("rooms-window");
                p.parent.style.paddingTop = 216; // uyarı şeridi
                p.parent.style.paddingBottom = 110;
                body = TycoonHud.Box("rooms-body", p, true);
                left = TycoonHud.Box("rooms-left", body);
                list = TycoonHud.Scroll("rooms-scroll", body);
                body.Q<ScrollView>().verticalScrollerVisibility = ScrollerVisibility.AlwaysVisible;
                p.parent.RegisterCallback<PointerDownEvent>(e =>
                {
                    if (source != null && e.target is VisualElement t && !t.ClassListContains("rooms-plan")) CancelSwap();
                }, TrickleDown.TrickleDown);
                p.RegisterCallback<DetachFromPanelEvent>(_ => source = null);
                Fill();
            }, "Rooms"));
            G.Changed += (_, _, _) => { Fill(); FillPick(); };
            PlaceView.Attach(hud, this);
        }

        void Fill()
        {
            if (body?.panel == null || G.Venue == null) return;
            left.Clear();
            list.Clear();
            source = null;
            cardOf.Clear();
            var plan = planView = new Drawing(0, Plan, true);
            left.Add(plan);
            plan.AddToClassList("rooms-plan");
            var hallName = Hud.Text("Main hall", "rooms-hall");
            if (Spread) (hallName.style.top, hallName.style.right) = (Length.Percent(51), Length.Percent(16)); // odalar dört yanda: salon ortada kalır
            plan.Add(hallName);
            BindPlan(plan);
            var sum = TycoonHud.Box("rooms-sum", left);
            Row(sum, "Rooms", $"{Hall.rooms.Count} / {Limit}");
            Row(sum, "Free space", FreeSpaceText(Hall));
            if (HallPlan.Spread(Hall)) sum.Add(Hud.Text(SidesLegend, "rooms-near"));
            Row(sum, "Room rent", NoRent ? "$0, building owned" : $"{Lang.Money(Due)} a night");
            if (PaidTotal > 0) Row(sum, "Paid in total", Lang.Money(PaidTotal));
            if (Has(RoomKind.Vip) && G.Find<NightShift>() is { } night) Row(sum, "VIP guests tonight", night.Plan().vips.ToString());

            var cards = TycoonHud.Box("rooms-cards", list);
            foreach (var r in OnSale) Card(cards, r, plan);
            if (OnSale.Count == 0) list.Add(Hud.Text("No rooms for sale here yet.", "rooms-about"));
            if (Tier > 0) foreach (var p in Parcels) ParcelCard(list, p, plan);
            list.Add(Hud.Text(Notes(), "rooms-note"));
        }
        // Çok odalı mekânda kira yazısı kısa.
        static bool Wide => OnSale.Count > 3;

        /// Alınan oda geri satılmaz; bir sonraki mekânın odaları da merak edilsin.
        string Notes()
        {
            string next = "";
            foreach (var r in RoomDefs.All) if (r.venue == G.Venue.tier + 1 && !r.retired) next += (next == "" ? "" : ", ") + (next == "" ? r.name : r.name.StartsWith("VIP") ? r.name : r.name.ToLowerInvariant());
            return (Owned.Exists(r => r.retired) ? "Only the slot hall can be sold. The other rooms stay with the building." : "A room stays with the building, it cannot be sold.") + (next == "" ? "" : $"\nIn the next venue: {next}.");
        }

        /// 1. mekânda boş yer metreyle değil kenarla sayılır.
        public const string SidesLegend = "One room fits on each side. Gold frames around the hall show the free sides.";

        static void Row(VisualElement parent, string name, string value)
        {
            var row = TycoonHud.Box("rooms-row", parent);
            row.Add(Hud.Text(name, "rooms-key"));
            row.Add(Hud.Text(value, "rooms-value"));
        }

        void Card(VisualElement list, RoomDef r, VisualElement plan)
        {
            bool mine = Has(r.kind);
            var card = TycoonHud.Box("rooms-card" + (mine ? " mine" : ""), list, true);
            cardOf[r.kind] = card;
            card.EnableInClassList("selected", selected == r.kind);
            card.RegisterCallback<ClickEvent>(_ => Select(r.kind, plan));
            var sizes = r.outside ? new float[] { 0 } : Sizes(r.kind);
            void Show(float width)
            {
                hover = r.kind;
                hoverSize = width;
                if (source == null) hint.text = PlaceHint(r.kind, width) ?? r.name;
                plan.MarkDirtyRepaint();
            }
            card.RegisterCallback<PointerEnterEvent>(_ => Show(asked?.room == r.kind ? asked.Value.width : sizes[0]));
            card.RegisterCallback<PointerLeaveEvent>(_ =>
            {
                hover = null;
                if (source == null) hint.text = selected is { } k ? Def(k).name : "Select or drag a room";
                plan.MarkDirtyRepaint();
            });

            var colour = TycoonHud.Box("rooms-colour", card);
            colour.style.backgroundColor = Paint(r);
            var text = TycoonHud.Box("rooms-text", card);
            var head = TycoonHud.Box("rooms-head", text);
            var chip = TycoonHud.Box("rooms-ico", head);
            chip.style.backgroundColor = Paint(r);
            var glyph = new Icon(RoomIcon(r.kind), 20);
            glyph.style.color = Color.white;
            chip.Add(glyph);
            head.Add(Hud.Text(r.name, "rooms-name"));
            if (mine)
            {
                StarRow(head, r.kind);
                if (Unfinished(r.kind)) text.Add(Hud.Text(OpensLater, "rooms-near"));
                AddBehaviorTags(text, r.kind, true);
                if (PlaceHint(r.kind, 0) is { } place) { var line = Hud.Text(place, "rooms-near good"); text.Add(line); }
                StepRow(text, r);
                Tonight(text, r);
            }
            else
            {
                text.Add(Hud.Text(r.about + VenueStats.Gain(r.kind), "rooms-about"));
                AddBehaviorTags(text, r.kind, false);
                Tonight(text, r);
                var (near, good) = Neighbour(r.kind);
                if (near != null) { var line = Hud.Text(near, "rooms-near"); if (good != null) line.AddToClassList(good.Value ? "good" : "bad"); text.Add(line); }
            }

            var side = TycoonHud.Box("rooms-side", text);
            if (mine) { Mine(side, r); return; }
            BuySide(card, head, text, side, r, sizes, Show);
        }

        /// Odanın müşteri davranışına ve mekâna etkisini ilk bakışta gösteren kısa etiketler (#1286).
        public static List<(string text, string tone)> BehaviorTags(RoomKind kind, int tier, bool owned)
        {
            var tags = new List<(string, string)>();
            int at = Mathf.Clamp(tier, 1, 3) - 1;
            switch (kind)
            {
                case RoomKind.Toilet:
                    int comfort = new[] { 4, 8, 12 }[at];
                    tags.Add(($"Comfort +{comfort}", "good"));
                    tags.Add(("Mood +", "good"));
                    if (owned && PlaceActive(RoomKind.Toilet)) tags.Add(("Placed +6%", "good"));
                    break;
                case RoomKind.Bar:
                    tags.Add(("Drinks & comfort", "good"));
                    tags.Add(("Mood +", "good"));
                    if (owned && PlaceActive(RoomKind.Bar)) tags.Add(("Drinks +6% faster", "good"));
                    if (owned && Beside(Hall, RoomKind.Bar, RoomKind.Stage)) tags.Add(("Stage +10% drinks", "good"));
                    break;
                case RoomKind.Vip:
                    tags.Add(("Big VIP bets", "amber"));
                    tags.Add(("VIP guests", "amber"));
                    break;
                case RoomKind.Stage:
                    tags.Add(("Appeal +10", "good"));
                    tags.Add(("More guests", "good"));
                    tags.Add(("Mood +", "good"));
                    break;
                case RoomKind.Terrace:
                    tags.Add(($"Mood +{TerraceNumbers.Mood:0}", "good"));
                    tags.Add(($"Stay +{TerraceNumbers.Stay:0}s", "amber"));
                    if (owned && Terrace.Closed) tags.Add(("Closed in rain", "bad"));
                    break;
                case RoomKind.Kitchen:
                    tags.Add(($"Stay +{KitchenNumbers.Stay:0}s", "amber"));
                    tags.Add(($"All stay +{Mathf.RoundToInt((KitchenNumbers.FoodStay - 1) * 100)}%", "amber"));
                    break;
                case RoomKind.RaceBook:
                    tags.Add(("Race bets", "amber"));
                    tags.Add(("Extra wagers", "amber"));
                    break;
                case RoomKind.Restaurant:
                    tags.Add(("VIP bets", "amber"));
                    tags.Add(("Dine & play", "amber"));
                    break;
                case RoomKind.SlotHall:
                    tags.Add(($"Appeal +{new[] { 3, 5, 10 }[at]}", "good"));
                    break;
                case RoomKind.Front:
                    tags.Add(($"Privacy +{VenueNumbers.FrontPrivacy[at]}", "good"));
                    tags.Add(($"Bank limit +{Mathf.RoundToInt((DebtNumbers.FrontTimes - 1) * 100)}%", "amber"));
                    break;
                case RoomKind.Vault:
                    tags.Add(("Security +5", "good"));
                    tags.Add((owned && PlaceActive(RoomKind.Vault) ? "Robbery -16%" : "Robbery -10%", "good"));
                    break;
                case RoomKind.SecretEntrance:
                    tags.Add(("Privacy +8", "good"));
                    tags.Add(("Raid escape", "amber"));
                    break;
                case RoomKind.Office:
                    tags.Add(($"Events +{RoomDefs.OfficeSeconds}s", "amber"));
                    break;
                case RoomKind.Security:
                    tags.Add(("Enables cameras", "good"));
                    break;
                case RoomKind.CountRoom:
                    tags.Add(("Half theft", "good"));
                    break;
                case RoomKind.LoadingDoor:
                    tags.Add(("Privacy +3", "good"));
                    break;
            }
            return tags;
        }

        internal static void AddBehaviorTags(VisualElement parent, RoomKind kind, bool owned)
        {
            var tags = BehaviorTags(kind, Tier, owned);
            if (tags.Count == 0) return;
            var row = TycoonHud.Box("he-chips", parent);
            foreach (var (label, tone) in tags)
                row.Add(Hud.Text(label, "he-chip " + tone));
        }

        /// Lokantanın bu akşamki tahmini (#935).
        void Tonight(VisualElement text, RoomDef r)
        {
            if (r.kind != RoomKind.Restaurant) return;
            var line = Hud.Text(Restaurant.Estimate(G, NoRent ? 0 : DueOf(r.rent)), "rooms-near");
            line.name = "estimate";
            line.EnableInClassList("good", Restaurant.Extra(G) > 0);
            text.Add(line);
        }

        /// Her boyun düğmesi ve engeli. here: salonda basılan boş yer (#991), yalnız oraya alınır.
        void BuySide(VisualElement card, VisualElement head, VisualElement text, VisualElement side, RoomDef r, float[] sizes, Action<float> show, RoomPlace here = null)
        {
            // her boyun düğmesi: fiyatı ve altında kirası
            string why = null;
            string[] whys = Array.ConvertAll(sizes, w => WhyNot(r, w, here));
            if (Array.TrueForAll(whys, Closed)) Lock(card, head);
            for (int i = 0; i < sizes.Length; i++)
            {
                float width = sizes[i];
                bool ask = whys[i] == null && Asked(r, width);
                string label = sizes.Length == 1 ? "Buy for" : i == 0 ? "Small" : "Large";
                var buy = Hud.Btn(null, $"{label} {Lang.Money(PriceOf(r, width))}" + (ask ? "?" : ""), () => Click(r, width, here), null, "rooms-buy" + (sizes.Length > 1 ? " two" : ""));
                buy.Add(Hud.Text((width > 0 ? $"{WidthText(width)}, " : "") + (NoRent ? "$0 rent" : $"+{Lang.Money(DueOf(RentOf(r, width)))} a night"), "rooms-buy-rent"));
                buy.EnableInClassList("off", whys[i] != null);
                buy.EnableInClassList("ask", ask);
                buy.RegisterCallback<PointerEnterEvent>(_ => show?.Invoke(width));
                side.Add(buy);
                if (ask) { why = (Waits(r) ? OpensLater + ". " : "") + "This cannot be undone"; show?.Invoke(width); }
            }
            // iki boyun da engeli aynıysa bir kere, yalnız büyüğününse onun adıyla
            why ??= whys[0];
            if (why == null && whys.Length > 1 && whys[1] != null) why = "Large: " + char.ToLowerInvariant(whys[1][0]) + whys[1][1..];
            if (why == null) return;
            var line = Hud.Text(why, "rooms-why");
            text.Add(line);
            if (why != NeedsPlumbing) return;
            line.AddToClassList("rooms-link");
            line.pickingMode = PickingMode.Position;
            line.RegisterCallback<ClickEvent>(e => { e.StopPropagation(); Refuse(why); });
        }

        /// Alınamayan odaya basınca nedeni yazar; eksik olan tadilatsa Venue penceresini açar.
        static void Refuse(string why)
        {
            Sfx.Play("no");
            Hud.I.Toast(why);
            if (why == NeedsPlumbing) TycoonHud.I.Press("Venue");
        }

        /// Bina üç yönde büyür.
        void ParcelCard(VisualElement left, ParcelDef p, VisualElement plan)
        {
            bool mine = Owns(p.kind);
            var card = TycoonHud.Box("rooms-wider" + (mine ? " mine" : ""), left, true);
            card.name = "parcel-" + p.kind;
            var text = TycoonHud.Box("rooms-wider-text", card);
            var title = TycoonHud.Box("rooms-head", text);
            title.Add(Hud.Text(p.name, "rooms-name"));
            text.Add(Hud.Text(AboutOf(p.kind, Tier), "rooms-about"));
            if (mine)
            {
                if (Data.Of(p.key) is { } paid) text.Add(Hud.Text($"Paid {Lang.Money(paid)}", "rooms-about"));
                card.Add(Hud.Text("Yours", "rooms-mine"));
                return;
            }

            card.RegisterCallback<PointerEnterEvent>(_ => { hoverParcel = p.kind; plan.MarkDirtyRepaint(); });
            card.RegisterCallback<PointerLeaveEvent>(_ => { hoverParcel = null; plan.MarkDirtyRepaint(); });
            string why = WhyNot(p.kind);
            bool ask = Asked(p.kind);
            var buy = Hud.Btn(null, Lang.Money(PriceOf(p, Tier)) + (ask ? "?" : ""), () => Click(p), null, "rooms-buy");
            buy.Add(Hud.Text(NoRent ? "$0 rent" : $"+{Lang.Money(DueOf(RentOf(p, Tier)))} a night", "rooms-buy-rent"));
            buy.EnableInClassList("off", why != null);
            buy.EnableInClassList("ask", ask);
            card.Add(buy);
            if (Closed(why)) Lock(card, title);
            if (ask) why = "This cannot be undone";
            if (why != null) text.Add(Hud.Text(why, "rooms-why"));
        }

        /// Şartı tutmuyor mu? Yalnız parası yetmeyen kilitli sayılmaz.
        internal static bool Closed(string why) => why != null && !why.EndsWith(" short");
        /// Kilitli kart soluklaşır, adının yanına kilit gelir (#777).
        internal static void Lock(VisualElement card, VisualElement head)
        {
            card.AddToClassList("locked");
            head.Add(new Icon(Ico.Lock, 26) { name = "lock" });
        }

        /// Parselin ne getirdiği, tek cümle.
        public static string AboutOf(Parcel p, int tier) => p switch
        {
            Parcel.Deeper => $"Every room grows from {HallPlan.Depth:0} m to {HallPlan.Depth + DeeperBy:0} m deep.",
            Parcel.Yard => $"Every room grows to {HallPlan.Depth + DeeperBy * 2:0} m deep.",
            _ => $"{Lang.Dec(WiderByOf(tier), "0")} m more floor at the far end."
        };

        void Click(ParcelDef p)
        {
            if (WhyNot(p.kind) is { } why) { Sfx.Play("no"); Hud.I.Toast(why); return; }
            if (!Press(p.kind)) { Fill(); return; }
            hoverParcel = null;
            Sfx.Play("place");
            Hud.I.Toast(p.kind == Parcel.Shop ? "The hall is wider. Put something in it." : "The rooms are deeper. Put something in them.", true);
            Fill();
        }

        /// Alınmış odanın yıldızları, adının yanında.
        static void StarRow(VisualElement head, RoomKind kind)
        {
            int stars = Stars(kind);
            if (stars == 0) return;
            var row = TycoonHud.Box("rooms-stars", head, true);
            row.name = "stars-" + stars;
            row.tooltip = "Size, items, care and level. For show: income does not change";
            for (int i = 0; i < MaxStars; i++)
            {
                var star = new Icon(Ico.Star, 22);
                star.AddToClassList(i < stars ? "rooms-star" : "rooms-star-off");
                row.Add(star);
            }
        }

        /// Alınmış odanın basamağı: neresinde, sıradaki ne getirir, kaça.
        void StepRow(VisualElement text, RoomDef r)
        {
            int level = LevelOf(r.kind);
            if (StepTo(r.kind, 2) == null || level == 0) return;
            var box = TycoonHud.Box("rooms-step", text);
            var words = TycoonHud.Box("rooms-step-text", box);
            var next = NextStep(r.kind);
            words.Add(Hud.Text($"Level {level} of {TopLevel}" + (next != null ? $". Next: {next.name}" : $": {StepTo(r.kind, level).name}"), "rooms-step-name"));
            if (next == null) return;
            words.Add(Hud.Text(AboutOf(r.kind, next), "rooms-about"));
            string why = WhyNotStep(r.kind);
            bool ask = AskedStep(r.kind);
            if (why != null) words.Add(Hud.Text(why, "rooms-why"));
            var up = Hud.Btn(null, Lang.Money(StepPriceOf(r.kind)) + (ask ? "?" : ""), () => Raise(r), null, "rooms-buy");
            up.AddToClassList("rooms-up");
            up.Add(Hud.Text(NoRent ? "$0 rent" : $"+{Lang.Money(DueOf(StepRentOf(r.kind)))} a night", "rooms-buy-rent"));
            up.EnableInClassList("off", why != null);
            up.EnableInClassList("ask", ask);
            box.Add(up);
        }

        void Raise(RoomDef r)
        {
            if (WhyNotStep(r.kind) is { } why) { Sfx.Play("no"); Hud.I.Toast(why); return; }
            string name = NextStep(r.kind).name;
            if (!PressStep(r.kind)) { Fill(); return; }
            Sfx.Play("place");
            Hud.I.Toast($"{name} is ready", true);
            Fill();
        }

        /// Alınmış odanın alt satırı: ödenen bedel, kirası ve komşusuyla yer değiştirme okları.
        void Mine(VisualElement side, RoomDef r)
        {
            var zone = Hall.rooms.Find(z => z.room == r.kind.ToString());
            var money = TycoonHud.Box("rooms-money", side);
            if (Paid(r.kind) is { } paid) money.Add(Hud.Text($"Paid {Lang.Money(paid)}", "rooms-about"));
            string rent = Lang.Money(DueOf(zone != null ? RentOf(zone, Tier) : r.rent));
            money.Add(Hud.Text(NoRent ? "$0 rent, owned" : Wide ? $"Rent {rent}" : $"+{rent} rent a night", "rooms-rent")); // iki sütunda yer dar
            if (!Furnished(r)) side.Add(Hud.Text(r.next, "rooms-about"));
            var row = TycoonHud.Box("rooms-own", side);
            row.Add(Hud.Text("Yours", "rooms-mine"));
            if (!Furnished(r))
            {
                var items = Hud.Btn(null, "Open Items", () => { TycoonHud.I.CloseWindow(); Hud.I.OpenItems(FirstItem(r)); }, null, "rooms-role");
                items.name = "open-items";
                row.Add(items);
            }
            if (r.kind is RoomKind.Bar or RoomKind.Vault or RoomKind.Stage or RoomKind.Office or RoomKind.Security)
                row.Add(Hud.Btn(Ico.People, "Staff", () => { TycoonHud.I.CloseWindow(); TycoonHud.I.Press("Staff"); }, null, "rooms-role"));
            if (r.retired)
            {
                var sell = Hud.Btn(null, $"Sell {Lang.Money(SaleOf(r.kind))}" + (AskedSale(r.kind) ? "?" : ""), () => ClickSell(r), null, "rooms-role");
                sell.name = "sell-room";
                sell.tooltip = "Everything in the room goes in the box";
                row.Add(sell);
            }
            if (zone == null || WhyNotSwap(r.kind, -1) == "" && WhyNotSwap(r.kind, 1) == "") return;
            var arrows = TycoonHud.Box("rooms-arrows", row); // satır bölünürse iki ok birlikte iner
            foreach (int to in new[] { -1, 1 })
            {
                string why = WhyNotSwap(r.kind, to);
                var arrow = Hud.Btn(null, null, () => Trade(r, to), null, "rooms-swap");
                arrow.name = to < 0 ? "swap-left" : "swap-right";
                arrow.Add(new Drawing(20, (p, box) => Arrow(p, box, to)));
                arrow.EnableInClassList("off", why != null);
                arrows.Add(arrow);
            }
        }

        void ClickSell(RoomDef r)
        {
            if (WhyNotSell(r.kind) is { } why) { Sfx.Play("no"); Hud.I.Toast(why); return; }
            if (PressSell(r.kind)) { selected = hover = null; Sfx.Play("place"); Hud.I.Toast($"{r.name} sold. Everything in it is in the box.", true); }
            Fill();
        }

        void Trade(RoomDef r, int side)
        {
            string why = WhyNotSwap(r.kind, side);
            if (why == "") why = side < 0 ? "Nothing to swap with on the street side" : "Nothing to swap with on this side";
            if (why != null) { Sfx.Play("no"); Hud.I.Toast(why); return; }
            var all = RoomOrder.Sorted(Hall);
            var other = RoomDefs.Of(all[all.FindIndex(z => z.room == r.kind.ToString()) + side]);
            if (Swap(r.kind, side)) ChangedPlaces(r.kind, other.kind);
        }

        void ChangedPlaces(RoomKind a, RoomKind b)
        {
            Sfx.Play("place");
            Hud.I.Toast($"The {InText(a)} and the {InText(b)} changed places", true);
            Fill();
        }

        void Click(RoomDef r, float width, RoomPlace here = null)
        {
            if (WhyNot(r, width, here) is { } why) { Refuse(why); return; }
            if (!Press(r, width, here)) { Fill(); FillPick(); return; }
            if (here != null) TycoonHud.I.CloseWindow();
            Sfx.Play("place");
            Hud.I.Toast(Bought(r), true);
            Fill();
        }

        /// Alınan odanın bildirimi. Yapılırken işe yaramadığı için "artık şunu yapabilirsin" denmez.
        public static string Bought(RoomDef r)
        {
            string name = $"The {InText(r.kind)} is ";
            if (Unfinished(r.kind)) return name + "being built and opens tomorrow morning.";
            return (name + "ready. " + (Furnished(r) ? r.next : "Open Items and " + char.ToLowerInvariant(r.next[0]) + r.next[1..])).TrimEnd();
        }
        /// Oyuncunun eşya koyması beklenen odada hiç eşya yoksa false.
        /// Odaya ilk konacak eşya: dükkân onun sekmesinde açılır (#1238). Kendi eşyası olmayan odaya masa konur.
        public static string FirstItem(RoomDef r) => r.only.Length > 0 ? r.only[0] : "blackjack";
        static bool Furnished(RoomDef r) => !r.next.StartsWith("Place ") || Inside(r.kind).Count > 0;

        static Color Paint(RoomDef r) => Palette.Get(r.paint);

        static Ico RoomIcon(RoomKind kind) => kind switch
        {
            RoomKind.Front => Ico.Door,
            RoomKind.Toilet => Ico.Drop,
            RoomKind.Bar => Ico.Glass,
            RoomKind.SlotHall => Ico.Seven,
            RoomKind.Vault => Ico.Shield,
            RoomKind.SecretEntrance => Ico.Out,
            RoomKind.Vip => Ico.Star,
            RoomKind.Stage => Ico.Bulb,
            RoomKind.Office => Ico.Seat,
            RoomKind.Security => Ico.Eye,
            RoomKind.CountRoom => Ico.Till,
            RoomKind.LoadingDoor => Ico.Carton,
            RoomKind.RaceBook => Ico.Tables,
            RoomKind.Terrace => Ico.Seating,
            RoomKind.Restaurant => Ico.Seating,
            RoomKind.Kitchen => Ico.Seating,
            _ => Ico.Room,
        };

        static string PlaceLine(RoomKind kind, Rect area) => !Zones.GoodPlace(Game.I, kind, area) ? null : kind switch
        {
            RoomKind.Bar => "Close to the tables: drinks arrive faster",
            RoomKind.Vault => "Far from the door: harder to rob",
            RoomKind.Toilet => "Close to the hall: happier guests",
            _ => null
        };

        public static string PlaceHint(RoomKind kind, float width)
        {
            if (kind is not (RoomKind.Bar or RoomKind.Vault or RoomKind.Toilet)) return null;
            return (Area(kind) ?? Preview(kind, width)) is { } area ? PlaceLine(kind, area) : null;
        }

        static string SwapHint(RoomKind from, RoomKind to)
        {
            int side = Offset(from, to);
            if (Spread)
            {
                var goals = RoomEdges.Trade(Hall, from.ToString(), side, out _);
                return PlaceLine(from, HallPlan.Of(goals[0])) ?? PlaceLine(to, HallPlan.Of(goals[1]));
            }
            var moves = RoomOrder.Swap(Hall, from.ToString(), side);
            string MovedLine(RoomKind k) => PlaceLine(k, Area(moves[k.ToString()], Area(k).Value.width));
            return MovedLine(from) ?? MovedLine(to);
        }

        void Select(RoomKind kind, VisualElement plan)
        {
            selected = kind;
            foreach (var (k, c) in cardOf) if (c != null) c.EnableInClassList("selected", k == kind);
            swapButton.style.display = Area(kind) != null && kind != RoomKind.Front && Hall.rooms.Count > 1 ? DisplayStyle.Flex : DisplayStyle.None;
            hint.text = PlaceHint(kind, hoverSize) ?? Def(kind).name;
            plan?.MarkDirtyRepaint();
        }

        void CancelSwap()
        {
            source = null;
            hover = null;
            if (selected is { } kind) Select(kind, planView);
        }

        void BindPlan(VisualElement plan)
        {
            var legend = TycoonHud.Box("rooms-legend", left);
            if (Neighbour(RoomKind.Bar).good == true) legend.Add(Hud.Text($"Drinks +{DrinkPercent}%", "rooms-near good"));
            if (Neighbour(RoomKind.Vip).good == false) legend.Add(Hud.Text($"VIP guests -{VipLostToToilet}", "rooms-near bad"));
            if (DoorView.Anchor(Hall) != null) left.Add(Hud.Text(DoorView.Hint, "rooms-near rooms-tip"));
            var row = TycoonHud.Box("rooms-action", left);
            row.Add(hint = Hud.Text("Select or drag a room", "rooms-about"));
            swapButton = Hud.Btn(null, "Swap with...", Begin, null, "rooms-pick");
            row.Add(swapButton);
            swapButton.style.display = DisplayStyle.None;
            if (selected is { } current) Select(current, plan);

            void Begin()
            {
                if (selected is not { } from) return;
                source = from;
                targets.Clear();
                foreach (var r in Owned)
                {
                    var t = PreviewSwap(from, r.kind);
                    targets[r.kind] = (t.why, t.drinks, t.vips, t.why == null ? SwapHint(from, r.kind) : null);
                }
                swapButton.style.display = DisplayStyle.None;
                hint.text = "Pick another room";
                plan.MarkDirtyRepaint();
            }

            RoomKind? Hit(Vector2 point) => PlanHit(Hall, OnSale, plan.contentRect, point, MoreWide, MoreDeep);
            string Result(RoomKind target)
            {
                if (!targets.TryGetValue(target, out var t)) return PreviewSwap(source.Value, target).why;
                if (t.why != null) return t.why;
                if (t.drinks == 0 && t.vips == 0) return t.place ?? "No change to drinks or VIPs";
                return $"Drinks {t.drinks:+0;-0;0}%, VIP guests {t.vips:+0;-0;0}";
            }

            RoomKind? pressed = null;
            Vector2 start = default;
            plan.RegisterCallback<PointerDownEvent>(e =>
            {
                if (e.button != 0) return;
                start = e.localPosition;
                pressed = Hit(start);
                plan.CapturePointer(e.pointerId);
            });
            plan.RegisterCallback<PointerMoveEvent>(e =>
            {
                hover = Hit(e.localPosition);
                if (source == null && pressed is { } kind && plan.HasPointerCapture(e.pointerId)
                    && Vector2.Distance(start, e.localPosition) > 5 && Area(kind) != null)
                {
                    Select(kind, plan);
                    Begin();
                }
                if (source != null) hint.text = hover is { } target ? Result(target) : "Pick another room";
                else hint.text = hover is { } room ? Def(room).name : selected is { } k ? Def(k).name : "Select or drag a room";
                plan.MarkDirtyRepaint();
            });
            plan.RegisterCallback<PointerLeaveEvent>(_ =>
            {
                hover = null;
                hint.text = source != null ? "Pick another room" : selected is { } k ? Def(k).name : "Select or drag a room";
                plan.MarkDirtyRepaint();
            });
            plan.RegisterCallback<PointerCaptureOutEvent>(_ =>
            {
                if (pressed != null) CancelSwap();
                pressed = null;
            });
            plan.RegisterCallback<PointerCancelEvent>(_ => CancelSwap());
            plan.RegisterCallback<PointerUpEvent>(e =>
            {
                if (e.button != 0 || !plan.HasPointerCapture(e.pointerId)) return;
                pressed = null;
                plan.ReleasePointer(e.pointerId);
                if (Hit(e.localPosition) is not { } hit) { CancelSwap(); return; }
                if (source is not { } from) { Select(hit, plan); Sfx.Play("click"); return; }
                string result = Result(hit);
                CancelSwap();
                if (hit == from) return;
                if (!Swap(from, hit)) { hint.text = result; Sfx.Play("no"); return; }
                ChangedPlaces(from, hit);
            });
        }

        // ---------- çizim ----------
        static readonly Color Ink = new Color32(0xCB, 0xD5, 0xE1, 255), Paper = new Color32(0x30, 0x3C, 0x50, 255), Street = new Color32(0x3A, 0x45, 0x58, 255), Empty = new Color32(0x24, 0x2D, 0x3C, 255);

        /// Planın ölçeği ve kayması: çizim de tıklama da aynı sayıları kullanır.
        static (float s, float x0, float y0, Rect h) PlanTransform(LayoutData hall, Rect box, float more, float deeper = 0)
        {
            var h = HallPlan.Hall(hall);
            if (HallPlan.Spread(hall))
            {
                // Önde dükkân, sağda ve arkada parseller.
                float out3 = HallPlan.Wall + HallPlan.DepthOf(hall) + deeper, wide = h.width + more + out3 + 2.3f, tall = h.height + out3 + HallPlan.ShopOut + .7f;
                float k = Mathf.Min(box.width / wide, box.height / tall);
                return (k, (box.width - wide * k) / 2 + 1.95f * k, (box.height - tall * k) / 2 + (.35f + out3) * k, h);
            }
            const float road = 1.6f, pad = .35f;
            float bottom = h.yMin - HallPlan.Wall - HallPlan.DepthOf(hall) - deeper;
            float s = Mathf.Min(box.width / (h.width + more + road + pad * 2), box.height / (h.yMax - bottom + pad * 2));
            float x0 = (box.width - (h.width + more + road + pad * 2) * s) / 2 + (road + pad) * s;
            float y0 = (box.height - (h.yMax - bottom + pad * 2) * s) / 2 + pad * s;
            return (s, x0, y0, h);
        }

        /// Salonda yer tutmayanların şeridi, kapı duvarının önünde: ön yüz kapıda, lokanta sokaktaki kapısının yerinde.
        static Rect Outside(RoomKind kind, Rect h) => kind == RoomKind.Restaurant
            ? Rect.MinMaxRect(h.xMin - .62f, RestaurantDoor.At - .85f, h.xMin - .12f, RestaurantDoor.At + .85f) : Rect.MinMaxRect(h.xMin - .62f, -1.9f, h.xMin - .12f, 1.9f);
        /// Odanın planda kapladığı yer (dünya birimi): ön yüz şeridi, alınmış oda ya da görünen önizleme.
        static Rect? PlanLot(LayoutData hall, RoomDef r, Rect h, bool owned, bool lit, float previewWidth)
        {
            if (r.outside) return Outside(r.kind, h);
            if (owned)
            {
                foreach (var z in hall.rooms) if (z.room == r.kind.ToString()) return HallPlan.Of(z);
                return null;
            }
            return lit ? Preview(r.kind, previewWidth) : (Rect?)null;
        }

        /// Planda tıklanan noktadaki oda: alınmış odalar, ön yüz ve alınmamış odaların açılacağı yer.
        public static RoomKind? PlanHit(LayoutData hall, IEnumerable<RoomDef> onSale, Rect box, Vector2 localPos, float wider = 0, float deeper = 0)
        {
            if (hall == null || onSale == null) return null;
            var (s, x0, y0, h) = PlanTransform(hall, box, wider, deeper);
            if (s <= 0) return null;
            var world = new Vector2(h.xMin + (localPos.x - x0) / s, h.yMax - (localPos.y - y0) / s);
            if (HallPlan.Spread(hall) && world.x > h.xMax + wider) world.x -= wider; // sağdaki oda, uzayan salonun ucuna çizilir
            foreach (var z in hall.rooms)
                if (HallPlan.Of(z).Contains(world) && RoomDefs.Of(z) is { } owned) return owned.kind;
            var list = new List<RoomDef>();
            foreach (var r in onSale) list.Add(r);
            foreach (var r in list) if (r.outside && Outside(r.kind, h).Contains(world)) return r.kind;
            foreach (var r in list)
            {
                if (r.outside) continue;
                bool owned = false;
                foreach (var z in hall.rooms) if (z.room == r.kind.ToString()) { owned = true; break; }
                if (owned) continue;
                if (PlanLot(hall, r, h, false, true, 0) is { } lot && lot.Contains(world)) return r.kind;
            }
            return null;
        }

        /// Kuşbakışı plan: sokak solda, kapı sokak tarafında. Renkler kartlardakiyle aynı, alınmamış yer soluk.
        void Plan(Painter2D p, Rect box)
        {
            float more = MoreWide, deeper = MoreDeep;
            var (s, x0, y0, h) = PlanTransform(Hall, box, more, deeper);
            const float road = 1.6f, pad = .35f;
            bool spread = Spread;
            float bottom = spread ? h.yMin - HallPlan.ShopOut : h.yMin - HallPlan.Wall - HallPlan.DepthOf(Hall);
            float top = spread ? h.yMax + HallPlan.Wall + HallPlan.DepthOf(Hall) : h.yMax;
            Rect Aside(Rect r) => spread && more > 0 && r.xMin > h.xMax - .01f ? new Rect(r.x + more, r.y, r.width, r.height) : r;
            Vector2 At(float x, float z) => new(x0 + (x - h.xMin) * s, y0 + (h.yMax - z) * s);

            void Path(params Vector2[] a)
            {
                p.BeginPath();
                p.MoveTo(a[0]);
                for (int i = 1; i < a.Length; i++) p.LineTo(a[i]);
            }
            void Fill(Rect r, Color c)
            {
                p.fillColor = c;
                Path(At(r.xMin, r.yMin), At(r.xMin, r.yMax), At(r.xMax, r.yMax), At(r.xMax, r.yMin));
                p.ClosePath();
                p.Fill();
            }
            void Line(Color c, float width, params Vector2[] a) { p.strokeColor = c; p.lineWidth = width; Path(a); p.Stroke(); }
            void Frame(Rect r, Color c, float width) => Line(c, width, At(r.xMin, r.yMin), At(r.xMin, r.yMax), At(r.xMax, r.yMax), At(r.xMax, r.yMin), At(r.xMin, r.yMin));

            p.lineCap = LineCap.Butt;
            p.lineJoin = LineJoin.Miter;
            float street = h.xMin;
            Fill(Rect.MinMaxRect(street - road - pad * .5f, bottom, street - .45f, top), Street);
            for (float z = bottom + .4f; z < top - .6f; z += 1.2f) Line(Paper, 3, At(street - road / 2 - .35f, z), At(street - road / 2 - .35f, z + .6f));

            if (more > 0)
            {
                var far = new Rect(h.xMax, h.yMin, more, h.height);
                Fill(far, Color.Lerp(Empty, Palette.Get(Pal.Gold), .5f));
                Frame(far, Ink, 3);
            }
            // 1. mekânda her kenarın kendi yeri vardır (#986)
            var strips = new List<Rect>();
            if (spread)
                foreach (int edge in new[] { HallPlan.AtFront, HallPlan.AtBack, HallPlan.AtRight })
                {
                    if (edge == HallPlan.AtFront)
                    {
                        strips.Add(new Rect(h.xMin, bottom, HallPlan.ShopWidth, HallPlan.ShopOut));
                        continue;
                    }
                    var side = HallPlan.PlainHall(Hall, edge);
                    float outer = side.yMin - HallPlan.Wall - HallPlan.DepthOf(Hall);
                    strips.Add(Aside(HallPlan.Out(edge, Rect.MinMaxRect(side.xMin, outer, side.xMax, side.yMin))));
                    if (deeper <= 0) continue;
                    var add = Aside(HallPlan.Out(edge, Rect.MinMaxRect(side.xMin, outer - deeper, side.xMax, outer)));
                    Fill(add, Color.Lerp(Empty, Palette.Get(Pal.Gold), .5f));
                    Frame(add, Ink, 3);
                }
            else strips.Add(Rect.MinMaxRect(h.xMin, bottom, h.xMax, h.yMin));
            if (deeper > 0 && !spread)
            {
                var back = Rect.MinMaxRect(h.xMin, bottom - deeper, h.xMax, bottom);
                Fill(back, Color.Lerp(Empty, Palette.Get(Pal.Gold), .5f));
                Frame(back, Ink, 3);
            }
            Fill(h, Paper);
            // boş kalan ön kenar, üstünde alınanlar; alınmamış oda yalnız kartının üstündeyken ya da seçiliyken, açılacağı yerde görünür
            foreach (var strip in strips)
            {
                Fill(strip, Empty);
                Frame(strip, new Color(.69f, .61f, .45f), 3);
            }
            foreach (var r in OnSale)
            {
                bool mine = Has(r.kind), lit = hover == r.kind || selected == r.kind;
                // ön yüz ve lokanta: kapı duvarının önündeki şeritler
                var place = PlanLot(Hall, r, h, mine, lit, hoverSize);
                if (place is not { } spot) continue;
                var lot = Aside(spot);
                var c = Paint(r);
                Fill(lot, mine ? c : Color.Lerp(Empty, c, lit ? .6f : .22f));
                Frame(lot, mine || lit ? Ink : new Color(.69f, .61f, .45f), mine ? 5 : 3);
                if (source != null && targets.TryGetValue(r.kind, out var t) && t.why == null)
                {
                    var inset = new Rect(lot.x + 3 / s, lot.y + 3 / s, lot.width - 6 / s, lot.height - 6 / s);
                    Frame(inset, hover == r.kind ? Color.white : new Color(.18f, 1, .55f), 4);
                }
                if (selected == r.kind) Frame(lot, Palette.Get(Pal.Gold), 6);
            }
            Frame(h, Ink, 5);

            // Ortak duvarın üstünde işaretli bağlantı.
            void Link(RoomKind a, RoomKind b)
            {
                if (Neighbour(a).good is not { } good || Area(a) is not { } first || Area(b) is not { } second) return;
                var c = good ? new Color32(0x86, 0xDB, 0xA9, 255) : new Color32(0xFF, 0xA8, 0xA4, 255);
                var x = At(first.center.x, h.yMin) + Vector2.down * 16;
                var y = At(second.center.x, h.yMin) + Vector2.down * 16;
                Line(c, 4, x + Vector2.up * 10, x, y, y + Vector2.up * 10);
                var mid = (x + y) / 2;
                Line(Paper, 18, mid - Vector2.right * 9, mid + Vector2.right * 9);
                Line(c, 3, mid - Vector2.right * 6, mid + Vector2.right * 6);
                if (good) Line(c, 3, mid - Vector2.up * 6, mid + Vector2.up * 6);
            }
            Link(RoomKind.Bar, RoomKind.Stage);
            Link(RoomKind.Toilet, RoomKind.Vip);

            // kapılar: duvarda açıklık
            float half = World.DoorWidth / 2;
            float doorX = HallPlan.DoorX(Hall);
            Line(Paper, 9, At(doorX, -half), At(doorX, half));
            Line(Ink, 3, At(doorX, half), At(doorX + World.DoorWidth * .8f, half));
            foreach (var z in Hall.rooms)
            {
                float door = HallPlan.Plain(z).door, edge = HallPlan.PlainHall(Hall, z.edge).yMin, push = z.edge == HallPlan.AtRight ? more : 0;
                Vector2 Door(float x, float y) { var w = HallPlan.Out(z.edge, new Vector2(x, y)); return At(w.x + push, w.y); }
                for (float y = 0; y <= HallPlan.Wall; y += HallPlan.Wall) Line(Paper, 9, Door(door - HallPlan.Doorway / 2, edge - y), Door(door + HallPlan.Doorway / 2, edge - y));
            }
        }

        static void Arrow(Painter2D p, Rect box, int side)
        {
            float s = box.width / 24, x = side < 0 ? 15 : 9, tip = side < 0 ? 8 : 16;
            p.lineCap = LineCap.Round;
            p.lineJoin = LineJoin.Round;
            p.lineWidth = 3.4f * s;
            p.BeginPath();
            p.MoveTo(new Vector2(x, 5) * s);
            p.LineTo(new Vector2(tip, 12) * s);
            p.LineTo(new Vector2(x, 19) * s);
            p.Stroke();
        }

        /// Painter2D ile çizilen öğe. size 0 ise ölçüsü stilden gelir.
        class Drawing : VisualElement
        {
            public Drawing(float size, Action<Painter2D, Rect> draw, bool pick = false)
            {
                pickingMode = pick ? PickingMode.Position : PickingMode.Ignore;
                if (size > 0) { style.width = style.height = size; style.flexShrink = 0; }
                generateVisualContent += c =>
                {
                    c.painter2D.strokeColor = c.painter2D.fillColor = resolvedStyle.color;
                    draw(c.painter2D, contentRect);
                };
            }
        }
    }
}

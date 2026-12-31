using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace Casino.Tycoon
{
    /// Ctrl+Shift+F1: deneme menüsü. Editörde ve deneme derlemesinde yalnız F1 de açar; teslim edilen oyunda tek tuşla açılmaz (#670). Her sistem Dev(m) içinde kendi düğmelerini ekler: m.Button("Raid now", StartRaid).
    [DefaultExecutionOrder(80)]
    public class DevMenu : MonoBehaviour
    {
        VisualElement layer, panel, list; string group; Game of; readonly List<(Label l, Func<string> value)> live = new();
        static Game G => Game.I;

        void Start() => Attach(GetComponent<UIDocument>().rootVisualElement);

        void Update()
        {
            if (Keyboard.current is { } kb && kb.f1Key.wasPressedThisFrame && Opens(kb.ctrlKey.isPressed && kb.shiftKey.isPressed, Trying))
            {
                last ??= Tab.Venues;
                Toggle();
            }
            if (EscPressed) Escape(Typing || typed);
            typed = Typing;
            if (panel != null && G != of) Close(); // oyun kapandı ya da değişti: eski değerler okunmasın
            if (panel == null || Time.unscaledTime < nextRefresh) return;
            nextRefresh = Time.unscaledTime + .25f;
            foreach (var (l, value) in live) l.text = value();
        }
        static bool Trying =>
#if HOUSE_EDGE_TRIAL
            true;
#else
            Application.isEditor;
#endif
        /// both: Ctrl ve Shift basılı. trying: editör ya da deneme derlemesi.
        public static bool Opens(bool both, bool trying) => both || trying;
        public void Toggle() { if (panel != null) Close(); else Open(); }
        enum Tab { Venues, Stats, Live, Events, Systems }
        Tab? last; // Eski galeriler ilk açılışta sistemleri arar.
        TextField search;
        VisualElement tabs;
        ScrollView scroll;
        float nextRefresh;
        public static bool Typing { get; private set; }
        /// Panel açık mı?
        public static bool On { get; private set; }
        static bool EscPressed => On && Keyboard.current?.escapeKey.wasPressedThisFrame == true;
        /// Oyunun tuşları. Yazı yazılırken ve paneli kapatan Esc'te boştur: aynı tuş arkada pencere kapatmasın, menü açmasın (#1242).
        internal static Keyboard Keys => Typing || Hud.Searching || EscPressed ? null : Keyboard.current;
        bool typed; // arama kutusu Esc'te odağı bizden önce bırakabilir: geçen karede yazılıyor muydu?
        /// İlk Esc arama kutusundan çıkar, ikincisi paneli kapatır.
        internal void Escape(bool typing) { if (typing) { search?.Blur(); Typing = false; } else Close(); }

        void OnDisable() => Close();
        void Close()
        {
            panel?.RemoveFromHierarchy();
            panel = list = tabs = null;
            search = null;
            scroll = null;
            of = null;
            live.Clear();
            Typing = typed = On = false;
        }

        internal void Attach(VisualElement root)
        {
            layer = TycoonHud.Box("root", root);
            foreach (var sheet in new[] { "Hud", "Tycoon/Core", "Tycoon/DevTools" })
                layer.styleSheets.Add(Resources.Load<StyleSheet>("UI/" + sheet));
            layer.style.unityFontDefinition = FontDefinition.FromFont(Resources.Load<Font>("UI/Inter-SemiBold"));
        }

        static VisualElement Btn(string text, Action act, string cls)
        {
            var b = Hud.Btn(null, text, act, null, cls);
            b.userData = act;
            return b;
        }

        void Open()
        {
            of = G;
            On = true;
            layer.BringToFront();
            panel = TycoonHud.Box("panel he-dev", layer, true);
            var top = TycoonHud.Box("dev-top", panel);
            top.Add(Hud.Text("Dev menu (Ctrl+Shift+F1)", "side-title"));
            search = new TextField("Search");
            top.Add(search);
            search.RegisterCallback<FocusInEvent>(_ => Typing = true);
            search.RegisterCallback<FocusOutEvent>(_ => Typing = false);
            search.RegisterCallback<DetachFromPanelEvent>(_ => Typing = false);
            search.RegisterValueChangedCallback(e => Filter(e.newValue));
            var x = TycoonHud.Box("x", top, true);
            x.Add(new Icon(Ico.Close, 18));
            x.RegisterCallback<ClickEvent>(_ => { Sfx.Play("click"); Close(); });
            tabs = TycoonHud.Box("dev-tabs", panel);
            void Add(Tab tab, string name)
            {
                var b = Btn(name, () => Show(tab), "dev-tab");
                b.name = tab.ToString();
                tabs.Add(b);
            }
            if (G != null)
            {
                Add(Tab.Venues, "Venues & Nights");
                Add(Tab.Stats, "Stats & Money");
                Add(Tab.Live, "Live Triggers");
                Add(Tab.Events, "Events & Rooms");
            }
            Add(Tab.Systems, "Systems");
            scroll = new ScrollView(ScrollViewMode.Vertical) { horizontalScrollerVisibility = ScrollerVisibility.Hidden };
            scroll.AddToClassList("he-list");
            panel.Add(scroll);
            list = scroll.contentContainer;
            Show(G == null ? Tab.Systems : last ?? Tab.Systems);
        }

        void Show(Tab tab)
        {
            if (G != null) last = tab;
            foreach (var b in tabs.Children()) b.EnableInClassList("dev-on", b.name == tab.ToString());
            live.Clear();
            list.Clear();
            group = null;
            switch (tab)
            {
                case Tab.Venues: Venues(); break;
                case Tab.Stats: Stats(); break;
                case Tab.Live: Triggers(); break;
                case Tab.Events: EventsAndRooms(); break;
                default: Systems(); break;
            }
            Filter(search.value);
        }

        internal void Filter(string query)
        {
            query = query?.Trim() ?? "";
            Label heading = null;
            bool match = false;
            bool Has(string s) => s != null && s.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0;
            foreach (var row in list.Children())
            {
                if (row is Label label)
                {
                    heading = label;
                    match = Has(label.text);
                    label.style.display = DisplayStyle.None;
                    continue;
                }
                bool show = match || query.Length == 0 || Has(row.name);
                if (!show) row.Query<Label>().ForEach(l => { if (Has(l.text)) show = true; });
                row.style.display = show ? DisplayStyle.Flex : DisplayStyle.None;
                if (show && heading != null) heading.style.display = DisplayStyle.Flex;
            }
            scroll.scrollOffset = Vector2.zero;
        }

        static void Tell(string why)
        {
            if (!Hud.I) return;
            Hud.I.Toast(why);
            if (TycoonHud.I) TycoonHud.I.Front?.BringToFront();
        }
        bool Day()
        {
            if (G.Phase == Phase.Day) return true;
            Tell("Only by day");
            return false;
        }

        void Venues()
        {
            Row("Now", () => $"{G.Venue?.name ?? "Map"}  /  Night {G.Night}  /  {G.Phase}");
            foreach (var v in VenueDefs.All)
            {
                AddRow("dev-venue", v.name, () => G.Venue?.tier == v.tier ? "Here" : "",
                    ("Empty", () => Move(v, false)), ("Ready", () => Move(v, true)));
            }
            Button("Reset this venue", () => { if (G.Venue is { } here) Move(VenueDefs.Of(here.tier), false, true); });
            group = "Nights";
            Row("Jump to", () => "", ("Night 1", () => Jump(1)), ("Night 15", () => Jump(15)),
                ("Night 30", () => Jump(30)), ("Night 59", () => Jump(59)),
                ("Night 60", () => Jump(Tuning.Nights)), ("Last Call", () => Jump(Tuning.Nights + 1)));
            Button("Open doors now", () => { if (Day() && Night()) Close(); });
            Button("End night now", () =>
            {
                if (G.Phase is not (Phase.Night or Phase.Closing)) { Tell("Open the doors first"); return; }
                if (G.Find<Events>()?.Card != null) { Tell("Answer the card first"); return; }
                Close();
                G.CloseEarly();
                if (G.Phase == Phase.Closing) G.SkipNight();
            });
        }

        /// Personel hep yanında gelir, salon da olduğu yerde kalır (#1242). reset: salon ve personel baştan başlar.
        void Move(VenueDef v, bool ready, bool reset = false)
        {
            if (G.Phase == Phase.Report) G.NextDay();
            if (G.Phase is not (Phase.Day or Phase.Map)) { Tell("Only by day"); return; }
            if (G.Find<Events>()?.Card != null) { Tell("Answer the card first"); return; }
            if (Demo.Locks(v.tier)) { Tell(Demo.EndTitle); return; }
            if (v.tier > 1 && (G.Venue?.tier ?? 0) < v.tier)
            {
                if (G.Find<Moving>().Jump(v.tier) is { } why) { Tell(why); return; }
            }
            else if (G.Venue?.tier == v.tier && !reset)
            {
                if (!ready) { Tell("You are here. Use Reset this venue"); return; }
                G.CloseMap();
            }
            else
            {
                G.Find<FirstNight>()?.Again(false);
                G.OpenMap();
                if (!reset) G.Find<Staff>()?.Bring(G.Find<Staff>().All);
                if (G.Cash < v.price) G.Set(Stat.Cash, v.price, "Dev menu");
                if (!G.MoveIn(v.Make(), v.price)) { Tell("Cannot move now"); return; }
                // aynı mekân hem içinde olunan hem arkada kalan olmasın
                G.Core.past.RemoveAll(x => x.tier == v.tier);
                G.Find<OldVenues>()?.Data.venues.RemoveAll(x => x.tier == v.tier);
                G.Find<HouseWay>()?.Skip();
                G.Find<FirstNight>()?.EndTour();
                G.Add(Stat.Cash, 5000, "Dev menu");
            }
            if (IntroStage.I) IntroStage.I.End();
            if (!ready || !Day()) return;
            if (!World.I || World.I.data != G.Venue.hall) { Tell("Hall is not ready"); return; }
            int left = v.tier switch
            {
                2 => ClubVenue.Furnish(G),
                3 => CasinoVenue.Furnish(G),
                _ => VenueKit.Furnish(G, new[] { ("hilo", -2f, 0f, 0f, 1.8f), ("barbut", 2f, 0f, 0f, 2f) },
                    new[] { (RoomKind.Toilet, "wc", 1.65f, 2.6f, 90f, 0f, 1) }, true)
            };
            if (G.Find<Staff>() is { } staff && !staff.Has(Role.Guard)) staff.ForceHire(Role.Guard);
            if (G.Cash < v.price * 3) G.Set(Stat.Cash, v.price * 3, "Dev menu"); // hazır mekân ilk gecenin masrafını ve kazananları karşılar
            if (left > 0) Tell($"No room for {left} items");
        }

        void Jump(int night)
        {
            if (!Day()) return;
            if (G.Find<CareerBook>() is not { } book) { Tell("Career unavailable"); return; }
            G.Core.endless = false;
            book.Data.lastCall = night > Tuning.Nights ? night : 0;
            book.JumpTo(night);
        }

        void Stats()
        {
            foreach (Stat s in Enum.GetValues(typeof(Stat)))
            {
                void Set(int n) => G.Set(s, n, "Dev menu");
                if (s == Stat.Cash)
                    Row(StatNames.Of(s), () => Lang.Money(G.Cash),
                        ("+$1K", () => G.Add(s, 1000, "Dev menu")), ("+$10K", () => G.Add(s, 10000, "Dev menu")),
                        ("+$50K", () => G.Add(s, 50000, "Dev menu")), ("Set $0", () => Set(0)), ("Set -$500", () => Set(-500)));
                else Row(StatNames.Of(s), () => G.Get(s).ToString("0"), ("0", () => Set(0)), ("30", () => Set(30)),
                    ("60", () => Set(60)), ("85", () => Set(85)), ("100", () => Set(100)));
            }
            group = "Venue";
            Row("Rooms", () => "", ("All rooms", () => { if (Day()) G.Find<Rooms>().OpenAll(); }),
                ("Finish building", () => { if (Day()) G.Find<Rooms>().FinishBuilding(); }));
            Row("Equipment", () => "", ("Repair all", () => G.Find<Wear>().SetBroken(false)),
                ("Break all", () => G.Find<Wear>().SetBroken(true)));
            group = "Items";
            foreach (var item in Catalog.All)
            {
                AddRow("dev-item", item.name, () => item.key, ("Place", () =>
                {
                    if (!Day()) return;
                    if (!World.I || !G.Find<ItemShop>().Gift(item)) Tell("No room here");
                }));
            }
        }

        bool Night()
        {
            if (G.Phase == Phase.Day && !G.OpenNight()) { Tell(G.WhyClosed() ?? "Cannot open now"); return false; }
            if (G.Phase == Phase.Night) return true;
            Tell("Open the doors first");
            return false;
        }

        void Triggers()
        {
            group = "Guests";
            Button("Call whale", () =>
            {
                if (!Night()) return;
                var whales = G.Find<Whales>();
                if (whales?.Here != null) { Tell("Whale already here"); return; }
                if (G.Find<NightShift>()?.Sim?.Plan.tables.Exists(t => t.HasSeat && Whales.Likes(t)) != true)
                { Tell("No VIP table with a low house edge"); return; }
                if (whales?.Enter() == null) Tell("Whale unavailable");
                else Close();
            });
            Button("Send VIP", () => Guest(GuestType.Gambler, true));
            Button("Send cheat", () => Guest(GuestType.Cheat));
            Button("Send plainclothes police", () => Guest(GuestType.Undercover));
            group = "Incidents";
            Button("Raid now", () =>
            {
                if (!Night()) return;
                if (G.Find<Events>()?.Card != null) { Tell("Answer the card first"); return; }
                if (G.Find<Police>()?.RaidNow() == true) Close();
                else Tell("Raid unavailable");
            });
            Button("Robbery now", () => { if (Night()) TryEvent("4.3"); });
            group = "Special nights & transport";
            Button("Gala night tonight", () =>
            {
                if (!Day()) return;
                if (G.Find<LateGoals>().BookGalaNow() is { } why) Tell(why);
                else if (Night()) Close();
            });
            Button("Send a bus", () => Ride(true));
            Button("Send a taxi", () => Ride(false));
        }

        void Guest(GuestType kind, bool vip = false)
        {
            if (!Night()) return;
            if (G.Find<NightShift>()?.Sim?.Bring(kind, 1, vip).Count == 1) Close();
            else Tell("No guests can enter now");
        }

        void Ride(bool bus)
        {
            if (G.Venue?.tier != 1) { Tell("Only at venue 1"); return; }
            if (Surroundings.I && Surroundings.I.Life && Surroundings.I.Life.Call(bus, 0)) Close();
            else Tell("Stop unavailable or busy");
        }

        void TryEvent(string id)
        {
            var events = G.Find<Events>();
            if (events == null) { Tell("Events unavailable"); return; }
            if (events.Card != null) { Tell("Answer the card first"); return; }
            if (events.Find(id) is RaidEvent && G.Phase != Phase.Night) { Tell("Open the doors first"); return; }
            foreach (var liveEvent in events.Lives)
                if (liveEvent.what.Id == id) { Tell("Already in progress"); return; }
            if (events.Try(id) is { } why) Tell(why);
            else Close();
        }

        void EventsAndRooms()
        {
            group = "Rooms";
            foreach (var r in RoomDefs.All)
            {
                var kind = r.kind;
                if (kind == RoomKind.Hall) continue;
                bool open = Rooms.Has(kind);
                AddRow("dev-room", Rooms.Def(kind).name, () => !open ? "Closed" : Rooms.Unfinished(kind) ? "Building" : "Open",
                    (open ? "Close" : "Open", () =>
                    {
                        if (!Day()) return;
                        if (G.Find<Rooms>().ToggleRoom(kind) is { } why) Tell(why);
                        else
                        {
                            var offset = scroll.scrollOffset;
                            Show(Tab.Events);
                            scroll.scrollOffset = offset;
                        }
                    }));
            }
            group = "Events";
            foreach (var t in EventTexts.All)
            {
                Head();
                list.Add(Btn($"{t.id} {t.title}", () => TryEvent(t.id), "he-dev-btn dev-event"));
            }
        }

        void Systems()
        {
            if (G != null)
            {
                group = "Gauges"; foreach (Stat s in Enum.GetValues(typeof(Stat))) { var st = s; float step = s == Stat.Cash ? 500 : 10; Row(s.ToString(), () => s == Stat.Cash ? Lang.Money(G.Cash) : G.Get(st).ToString("0"), ("−", () => G.Add(st, -step, "Dev menu")), ("+", () => G.Add(st, step, "Dev menu"))); }
                group = "Time"; Button("Skip this night", () => Skip(1)); Button("Skip 10 nights", () => Skip(10)); Button("Rain on/off", () => Rain.Force = Rain.Tonight == Sky.Rain ? Sky.Clear : Sky.Rain); Button("Snow on/off", () => Rain.Force = Rain.Tonight == Sky.Snow ? Sky.Clear : Sky.Snow);
                Row("Season", () => Rain.SeasonNow.ToString(),
                    ("Auto", () => Rain.ForceSeason = null), ("Autumn", () => Rain.ForceSeason = Season.Autumn),
                    ("Winter", () => Rain.ForceSeason = Season.Winter), ("Spring", () => Rain.ForceSeason = Season.Spring), ("Summer", () => Rain.ForceSeason = Season.Summer));
                group = "Environment";
                Row("Street liveliness", () => Surroundings.ForceStep is { } fs ? $"Step {fs}" : $"Auto ({Surroundings.Step(G.Get(Stat.Reputation))})",
                    ("Auto", () => Surroundings.ForceStep = null), ("0", () => Surroundings.ForceStep = 0),
                    ("1", () => Surroundings.ForceStep = 1), ("2", () => Surroundings.ForceStep = 2), ("3", () => Surroundings.ForceStep = 3));
                Row("Snowball youths", () => (StreetLife.ForceSnowFight ?? Rain.Winter) ? "On" : "Off",
                    ("Toggle", () => { StreetLife.ForceSnowFight = !(StreetLife.ForceSnowFight ?? Rain.Winter); if (StreetLife.ForceSnowFight == true && Rain.Force != Sky.Snow) Rain.Force = Sky.Snow; }),
                    ("Auto", () => StreetLife.ForceSnowFight = null));
                Button("Preview Harbor Iskembeci", () => { Move(VenueDefs.Of(1), false, false); G.Set(Stat.Reputation, 80, "Dev menu"); Close(); });
                Button("Preview Market Taxi & Laundry", () => { Move(VenueDefs.Of(2), false, false); G.Set(Stat.Reputation, 80, "Dev menu"); Close(); });
                Button("Trigger police car & taxi horn", () => { if (G.Venue?.tier != 2) Move(VenueDefs.Of(2), false, false); if (Surroundings.I && Surroundings.I.Life) Surroundings.I.Life.TriggerPolicePatrol(); Close(); });
                Button("Preview Coast VIP Fleet", () => { Move(VenueDefs.Of(3), false, false); G.Set(Stat.Reputation, 80, "Dev menu"); Close(); });
                foreach (var s in G.Systems) { group = s.Id; s.Dev(this); }
            }
            if (G != null) { group = "River boat"; Button(RiverBoat.I ? "Back to my place" : "Look at the boat", () => { Close(); if (RiverBoat.I) RiverBoat.Hide(); else RiverBoat.Show(); }); Button("Take the boat out", () => { Close(); RiverBoat.Show(); RiverBoat.I.Sail(); }); }
            group = "Menus"; Row("Demo (back room only)", () => Demo.On ? "On" : "Off", ("Switch", () => Demo.On = !Demo.On)); if (G != null) Button("Pause menu", () => { Close(); PauseMenu.I.Open(); }); Button("Settings", () => { Close(); PauseMenu.I.OpenSettings(); }); Button("Look for Turkish on screen", FindTurkish);
            group = "Old modes"; Button("7 Nights", () => { Close(); GameRunner.I.OpenSevenNights(); }); Button("Back Room", () => { Close(); GameRunner.I.OpenBackRoom(); }); Button("Free Mode", () => { Close(); GameRunner.I.OpenFree(); }); if (GameMode.OldMenu) Button("House Edge", () => { Close(); GameRunner.I.BackToHouseEdge(); });
        }

        /// O an görünen bütün yazılara bakar. Salondaki tabelalar resimdir, onları göz denetler.
        void FindTurkish()
        {
            var found = LangCheck.In(layer.parent, true); foreach (var t in found) Debug.LogWarning("Türkçe yazı: " + t); Hud.I.Toast(found.Count == 0 ? "No Turkish on this screen" : $"{found.Count} left, first: {found[0]}", found.Count == 0);
        }

        /// Gece yarıda durduysa (baskın) menü kapanır, kart görünsün.
        void Skip(int n) { for (int i = 0; i < n; i++) { if (G.Phase == Phase.Report) G.NextDay(); if (G.Phase is Phase.Day or Phase.Night or Phase.Closing && !G.SkipNight()) { Close(); return; } } }

        // ---------- sistemlerin kullandıkları ----------
        public void Button(string text, Action act) { Head(); list.Add(Btn(text, act, "he-dev-btn")); }
        /// Canlı bir değer ve yanında düğmeler.
        public void Row(string name, Func<string> value, params (string text, Action act)[] buttons) =>
            AddRow(null, name, value, buttons);

        void AddRow(string cls, string name, Func<string> value, params (string text, Action act)[] buttons)
        {
            Head();
            var r = TycoonHud.Box("he-row", list);
            if (cls != null) r.AddToClassList(cls);
            r.Add(Hud.Text(name, "he-name"));
            var v = Hud.Text(value(), "he-value");
            r.Add(v);
            if (cls != "dev-item") live.Add((v, value));
            foreach (var (t, act) in buttons) r.Add(Btn(t, act, "step"));
        }
        /// Başlık, grubun ilk satırıyla birlikte gelir: düğme eklemeyen sistem listede görünmez.
        void Head() { if (group == null) return; list.Add(Hud.Text(group, "group")); group = null; }
    }
}

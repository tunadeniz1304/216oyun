using System;
using System.Collections.Generic;
using HouseEdge.Core.Contracts;

namespace HouseEdge.Tests.Fakes
{
    /// <summary>
    /// SO asset'lerine dokunmadan DTO tabloları tutan test kataloğu (WP2, herkes kullanır).
    /// Varsayılan tablolar MASTER.md kataloglarıyla ve D-03/D-04 kararlarıyla uyumludur;
    /// BALANCE.md kesinleşince bu varsayılanlar denge kaynağıyla hizalanır.
    /// D-03 kalibrasyonu BALANCE.md Bölüm 11'deki örnek geceyle aynıdır:
    /// 1. basamak kira $20/gece, başlangıç krupiyesi yetenek 1 ile $30/gece.
    /// </summary>
    public class FakeContentCatalog : IContentCatalog
    {
        private readonly List<GameDefinitionData> _games = new List<GameDefinitionData>();
        private readonly List<ItemDefinitionData> _items = new List<ItemDefinitionData>();
        private readonly List<RoomDefinitionData> _rooms = new List<RoomDefinitionData>();
        private readonly List<RenovationDefinitionData> _renovations = new List<RenovationDefinitionData>();
        private readonly List<VenueDefinitionData> _venues = new List<VenueDefinitionData>();
        private readonly List<CustomerArchetypeData> _archetypes = new List<CustomerArchetypeData>();
        private readonly List<StaffRoleData> _staffRoles = new List<StaffRoleData>();
        private readonly List<ThemeDefinitionData> _themes = new List<ThemeDefinitionData>();
        private readonly List<PerkDefinitionData> _perks = new List<PerkDefinitionData>();
        private readonly List<OutfitDefinitionData> _outfits = new List<OutfitDefinitionData>();
        private readonly List<EventDefinitionData> _eventCards = new List<EventDefinitionData>();
        private readonly List<MilestoneDefinitionData> _milestones = new List<MilestoneDefinitionData>();

        public BalanceConfigData Balance { get; set; }

        public IReadOnlyList<GameDefinitionData> Games { get { return _games; } }
        public IReadOnlyList<ItemDefinitionData> Items { get { return _items; } }
        public IReadOnlyList<RoomDefinitionData> Rooms { get { return _rooms; } }
        public IReadOnlyList<RenovationDefinitionData> Renovations { get { return _renovations; } }
        public IReadOnlyList<VenueDefinitionData> Venues { get { return _venues; } }
        public IReadOnlyList<CustomerArchetypeData> Archetypes { get { return _archetypes; } }
        public IReadOnlyList<StaffRoleData> StaffRoles { get { return _staffRoles; } }
        public IReadOnlyList<ThemeDefinitionData> Themes { get { return _themes; } }
        public IReadOnlyList<PerkDefinitionData> Perks { get { return _perks; } }
        public IReadOnlyList<OutfitDefinitionData> Outfits { get { return _outfits; } }
        public IReadOnlyList<EventDefinitionData> EventCards { get { return _eventCards; } }
        public IReadOnlyList<MilestoneDefinitionData> Milestones { get { return _milestones; } }

        public FakeContentCatalog()
            : this(new BalanceConfigData(), true)
        {
        }

        public FakeContentCatalog(BalanceConfigData balance, bool populateDefaults)
        {
            Balance = balance ?? new BalanceConfigData();
            if (populateDefaults)
            {
                PopulateDefaults();
            }
        }

        public static FakeContentCatalog CreateEmpty()
        {
            return new FakeContentCatalog(new BalanceConfigData(), false);
        }

        public FakeContentCatalog AddGame(GameDefinitionData data) { if (data != null) _games.Add(data); return this; }
        public FakeContentCatalog AddItem(ItemDefinitionData data) { if (data != null) _items.Add(data); return this; }
        public FakeContentCatalog AddRoom(RoomDefinitionData data) { if (data != null) _rooms.Add(data); return this; }
        public FakeContentCatalog AddRenovation(RenovationDefinitionData data) { if (data != null) _renovations.Add(data); return this; }
        public FakeContentCatalog AddVenue(VenueDefinitionData data) { if (data != null) _venues.Add(data); return this; }
        public FakeContentCatalog AddArchetype(CustomerArchetypeData data) { if (data != null) _archetypes.Add(data); return this; }
        public FakeContentCatalog AddStaffRole(StaffRoleData data) { if (data != null) _staffRoles.Add(data); return this; }
        public FakeContentCatalog AddTheme(ThemeDefinitionData data) { if (data != null) _themes.Add(data); return this; }
        public FakeContentCatalog AddPerk(PerkDefinitionData data) { if (data != null) _perks.Add(data); return this; }
        public FakeContentCatalog AddOutfit(OutfitDefinitionData data) { if (data != null) _outfits.Add(data); return this; }
        public FakeContentCatalog AddEvent(EventDefinitionData data) { if (data != null) _eventCards.Add(data); return this; }
        public FakeContentCatalog AddMilestone(MilestoneDefinitionData data) { if (data != null) _milestones.Add(data); return this; }

        public bool TryGetGame(string id, out GameDefinitionData data)
        {
            for (int i = 0; i < _games.Count; i++)
            {
                if (_games[i] != null && _games[i].Id == id) { data = _games[i]; return true; }
            }
            data = null; return false;
        }

        public bool TryGetGameByKind(GameKind kind, out GameDefinitionData data)
        {
            for (int i = 0; i < _games.Count; i++)
            {
                if (_games[i] != null && _games[i].Kind == kind) { data = _games[i]; return true; }
            }
            data = null; return false;
        }

        public bool TryGetItem(string id, out ItemDefinitionData data)
        {
            for (int i = 0; i < _items.Count; i++)
            {
                if (_items[i] != null && _items[i].Id == id) { data = _items[i]; return true; }
            }
            data = null; return false;
        }

        public bool TryGetRoom(string id, out RoomDefinitionData data)
        {
            for (int i = 0; i < _rooms.Count; i++)
            {
                if (_rooms[i] != null && _rooms[i].Id == id) { data = _rooms[i]; return true; }
            }
            data = null; return false;
        }

        public bool TryGetRenovation(string id, out RenovationDefinitionData data)
        {
            for (int i = 0; i < _renovations.Count; i++)
            {
                if (_renovations[i] != null && _renovations[i].Id == id) { data = _renovations[i]; return true; }
            }
            data = null; return false;
        }

        public bool TryGetVenue(string id, out VenueDefinitionData data)
        {
            for (int i = 0; i < _venues.Count; i++)
            {
                if (_venues[i] != null && _venues[i].Id == id) { data = _venues[i]; return true; }
            }
            data = null; return false;
        }

        public bool TryGetArchetype(CustomerArchetypeKind kind, out CustomerArchetypeData data)
        {
            for (int i = 0; i < _archetypes.Count; i++)
            {
                if (_archetypes[i] != null && _archetypes[i].Kind == kind) { data = _archetypes[i]; return true; }
            }
            data = null; return false;
        }

        public bool TryGetStaffRole(string id, out StaffRoleData data)
        {
            for (int i = 0; i < _staffRoles.Count; i++)
            {
                if (_staffRoles[i] != null && _staffRoles[i].Id == id) { data = _staffRoles[i]; return true; }
            }
            data = null; return false;
        }

        public bool TryGetStaffRoleByKind(StaffRoleKind kind, out StaffRoleData data)
        {
            for (int i = 0; i < _staffRoles.Count; i++)
            {
                if (_staffRoles[i] != null && _staffRoles[i].Kind == kind) { data = _staffRoles[i]; return true; }
            }
            data = null; return false;
        }

        public bool TryGetTheme(ThemeKind kind, out ThemeDefinitionData data)
        {
            for (int i = 0; i < _themes.Count; i++)
            {
                if (_themes[i] != null && _themes[i].Kind == kind) { data = _themes[i]; return true; }
            }
            data = null; return false;
        }

        public bool TryGetOutfit(string id, out OutfitDefinitionData data)
        {
            for (int i = 0; i < _outfits.Count; i++)
            {
                if (_outfits[i] != null && _outfits[i].Id == id) { data = _outfits[i]; return true; }
            }
            data = null; return false;
        }

        public bool TryGetEvent(string id, out EventDefinitionData data)
        {
            for (int i = 0; i < _eventCards.Count; i++)
            {
                if (_eventCards[i] != null && _eventCards[i].Id == id) { data = _eventCards[i]; return true; }
            }
            data = null; return false;
        }

        public bool TryGetMilestone(string id, out MilestoneDefinitionData data)
        {
            for (int i = 0; i < _milestones.Count; i++)
            {
                if (_milestones[i] != null && _milestones[i].Id == id) { data = _milestones[i]; return true; }
            }
            data = null; return false;
        }

        private void PopulateDefaults()
        {
            // BALANCE 2.5 konfor puanı katsayısı; sözleşme varsayılanı 0,4'tür.
            Balance.SatisfactionComfortBonusPerPoint = 0.25f;
            // BALANCE Bölüm 9 pasif verimliliği 0,60; sözleşme varsayılanı 0,5'tir (bkz. BALANCE §16.5).
            Balance.PassiveVenueIncomeRatio = 0.60f;
            PopulateGames();
            PopulateItems();
            PopulateRooms();
            PopulateRenovations();
            PopulateVenues();
            PopulateArchetypes();
            PopulateStaffRoles();
            PopulateThemes();
        }

        private void PopulateGames()
        {
            AddGame(Game("hi_lo", GameKind.HiLo, "Hi-Lo Table", 1, false, true, true, 0.95f,
                Variant("house_wins_ties", "Tie: house wins", 0.05f),
                Variant("refund_ties", "Tie: refund", 0f)));
            AddGame(Game("street_craps", GameKind.StreetCraps, "Street Craps Table", 1, false, true, true, 0.833f,
                Variant("seven_house_wins", "Seven: house wins", 0.167f),
                Variant("seven_half_refund", "Seven: half refund", 0.083f)));
            AddGame(Game("slot", GameKind.Slot, "Slot Machine", 1, false, false, true, 0.90f));
            AddGame(Game("wheel", GameKind.Wheel, "Prize Wheel", 1, false, false, true, 0.85f,
                Variant("standard", "Standard", 0.15f)));
            AddGame(Game("roulette", GameKind.Roulette, "Roulette Table", 2, false, true, true, 0.973f,
                Variant("european", "European", 0.027f),
                Variant("american", "American", 0.0526f)));
            AddGame(Game("blackjack", GameKind.Blackjack, "Blackjack Table", 2, false, true, true, 0.995f,
                Variant("blackjack_3_2", "Blackjack pays 3:2", 0.005f),
                Variant("blackjack_6_5", "Blackjack pays 6:5", 0.02f)));
            AddGame(Game("crash", GameKind.Crash, "Rocket Machine", 2, false, false, true, 0.95f));
            AddGame(Game("mines", GameKind.Mines, "Mines Machine", 2, false, false, true, 0.95f));
            AddGame(Game("video_poker", GameKind.VideoPoker, "Video Poker Machine", 3, false, false, true, 0.995f,
                Variant("jp_9_6", "Jacks or Better 9/6", 0.005f),
                Variant("jp_8_5", "Jacks or Better 8/5", 0.027f),
                Variant("jp_6_5", "Jacks or Better 6/5", 0.05f)));
            GameDefinitionData shell = Game("shell_game", GameKind.ShellGame, "Shell Game", 1, true, false, false, 0f);
            AddGame(shell);
            GameDefinitionData highCard = Game("high_card", GameKind.HighCard, "High Card", 1, true, false, false, 0f);
            AddGame(highCard);
        }

        private void PopulateItems()
        {
            AddItem(Item("hi_lo_table", "Hi-Lo Table", ItemCategory.Game, GameKind.HiLo, 400, 0, 4, 2, 0, 0, 0, false, false, true, 1));
            AddItem(Item("street_craps_table", "Street Craps Table", ItemCategory.Game, GameKind.StreetCraps, 300, 0, 6, 2, 0, 0, 0, false, false, true, 1));
            AddItem(Item("slot_machine", "Slot Machine", ItemCategory.Game, GameKind.Slot, 800, 15, 1, 2, 0, 0, 0, true, true, false, 1));
            AddItem(Item("wheel_machine", "Prize Wheel", ItemCategory.Game, GameKind.Wheel, 1000, 5, 4, 3, 0, 0, 0, true, true, false, 1));
            AddItem(Item("roulette_table", "Roulette Table", ItemCategory.Game, GameKind.Roulette, 3000, 0, 6, 6, 0, 0, 0, true, false, true, 2));
            AddItem(Item("blackjack_table", "Blackjack Table", ItemCategory.Game, GameKind.Blackjack, 1500, 0, 5, 4, 0, 0, 0, false, false, true, 2));
            AddItem(Item("crash_machine", "Rocket Machine", ItemCategory.Game, GameKind.Crash, 1200, 20, 1, 4, 0, 0, 0, true, true, false, 2));
            AddItem(Item("mines_machine", "Mines Machine", ItemCategory.Game, GameKind.Mines, 1000, 15, 1, 3, 0, 0, 0, true, true, false, 2));
            AddItem(Item("video_poker_machine", "Video Poker Machine", ItemCategory.Game, GameKind.VideoPoker, 900, 15, 1, 2, 0, 0, 0, true, true, false, 3));
            AddItem(Item("bar_counter", "Bar Counter", ItemCategory.Service, GameKind.None, 900, 10, 0, 1, 5, 0, 0, false, false, false, 1));
            AddItem(Item("air_conditioner", "Air Conditioner", ItemCategory.Comfort, GameKind.None, 700, 25, 0, 0, 6, 0, 0, true, false, false, 1));
            AddItem(Item("seating_set", "Seating Set", ItemCategory.Comfort, GameKind.None, 400, 0, 0, 0, 3, 0, 0, false, false, false, 1));
            AddItem(Item("chandelier", "Chandelier", ItemCategory.Decor, GameKind.None, 1200, 10, 0, 5, 1, 0, 0, false, false, false, 1));
            ItemDefinitionData neon = Item("neon_sign", "Neon Sign", ItemCategory.Decor, GameKind.None, 600, 10, 0, 6, 0, 0, -4, true, false, false, 1);
            AddItem(neon);
            AddItem(Item("plant", "Plant", ItemCategory.Decor, GameKind.None, 150, 0, 0, 1, 1, 0, 0, false, false, false, 1));
            AddItem(Item("painting", "Painting", ItemCategory.Decor, GameKind.None, 300, 0, 0, 2, 1, 0, 0, false, false, false, 1));
            AddItem(Item("rug", "Rug", ItemCategory.Decor, GameKind.None, 500, 0, 0, 3, 2, 0, 0, false, false, false, 1));
            AddItem(Item("security_camera", "Security Camera", ItemCategory.Security, GameKind.None, 900, 10, 0, 0, 0, 5, 0, true, false, false, 1));
            AddItem(Item("steel_safe", "Steel Safe", ItemCategory.Security, GameKind.None, 1500, 0, 0, 0, 0, 3, 0, false, false, false, 2));
            AddItem(Item("generator", "Generator", ItemCategory.Infrastructure, GameKind.None, 1200, 15, 0, 0, 0, 0, 0, true, false, false, 1));
            AddItem(Item("jukebox", "Jukebox", ItemCategory.Entertainment, GameKind.None, 800, 10, 0, 3, 2, 0, 0, true, false, false, 1));
            // BALANCE Bolum 4.1 katalog genislemesi (satinalinabilir yeni esyalar;
            // degerler ItemCatalogDefaults ile ayni). Prop aileleri (Category=None,
            // Plan'da satilmaz) sahte katalogda tutulmaz; katalog kayitlari
            // ItemCatalogDefaults + ContentCatalog SO'sundadir.
            AddItem(Item("bar_stool", "Bar Stool", ItemCategory.Comfort, GameKind.None, 150, 0, 0, 0, 1, 0, 0, false, false, false, 1));
            AddItem(Item("chair", "Chair", ItemCategory.Comfort, GameKind.None, 100, 0, 0, 0, 1, 0, 0, false, false, false, 1));
            AddItem(Item("stage_platform", "Stage Platform", ItemCategory.Entertainment, GameKind.None, 2500, 20, 0, 8, 0, 0, 0, false, false, false, 3));
            AddItem(Item("vip_lounge_table", "VIP Lounge Table", ItemCategory.Decor, GameKind.None, 900, 0, 0, 3, 2, 0, 0, false, false, false, 2));
            AddItem(Item("coat_rack", "Coat Rack", ItemCategory.Comfort, GameKind.None, 200, 0, 0, 1, 1, 0, 0, false, false, false, 1));
            AddItem(Item("toilet_sink", "Toilet & Sink", ItemCategory.Comfort, GameKind.None, 350, 5, 0, 0, 2, 0, 0, true, false, false, 1));
            AddItem(Item("cash_register", "Cash Register", ItemCategory.Service, GameKind.None, 450, 0, 0, 0, 0, 2, 0, false, false, false, 1));
            AddItem(Item("payphone", "Payphone", ItemCategory.Decor, GameKind.None, 250, 5, 0, 1, 0, 0, 1, true, false, false, 1));
            AddItem(Item("crt_tv", "CRT TV", ItemCategory.Entertainment, GameKind.None, 400, 10, 0, 2, 1, 0, 0, true, false, false, 1));
            AddItem(Item("cassette_radio", "Cassette Radio", ItemCategory.Entertainment, GameKind.None, 200, 5, 0, 1, 1, 0, 0, true, false, false, 1));
        }

        private void PopulateRooms()
        {
            AddRoom(Room("main_hall", "Main Hall", RoomKind.MainHall, 0, 0, 6, 4, 1, 0, 0, 0, 0, 0));
            AddRoom(Room("front_paravan", "Front Paravan", RoomKind.FrontParavan, 0, 0, 4, 2, 1, 0, 2, 0, 5, 0));
            AddRoom(Room("toilet_cloakroom", "Toilet & Cloakroom", RoomKind.ToiletCloakroom, 600, 15, 3, 3, 1, 0, 4, 0, 0, 0));
            AddRoom(Room("bar_room", "Bar", RoomKind.Bar, 1200, 40, 4, 3, 1, 0, 0, 0, 0, 0));
            AddRoom(Room("slot_salon", "Slot Salon", RoomKind.SlotSalon, 2500, 80, 6, 4, 2, 3, 0, 0, 0, 0));
            AddRoom(Room("cash_office", "Cash Office", RoomKind.CashOffice, 2000, 30, 3, 3, 2, 0, 0, 5, 2, 0));
            AddRoom(Room("hidden_entrance", "Hidden Entrance", RoomKind.HiddenEntrance, 1800, 20, 3, 3, 2, 0, 0, 2, 8, 0));
            AddRoom(Room("vip_room", "VIP Room", RoomKind.VipRoom, 6000, 200, 4, 3, 2, 2, 4, 2, 2, 2));
            AddRoom(Room("stage_room", "Stage", RoomKind.Stage, 4000, 120, 5, 4, 3, 10, 2, 0, 0, 0));
        }

        private void PopulateRenovations()
        {
            AddRenovation(Renovation("trash_cleanup", RenovationKind.TrashCleanup, 35, 1, true, false, 0, 0, 0));
            AddRenovation(Renovation("wall_repair", RenovationKind.WallRepair, 300, 1, false, true, 5, 0, 0));
            AddRenovation(Renovation("flooring", RenovationKind.Flooring, 400, 1, false, true, 0, 4, 0));
            AddRenovation(Renovation("electrical", RenovationKind.Electrical, 600, 1, false, false, 0, 0, 0));
            AddRenovation(Renovation("plumbing", RenovationKind.Plumbing, 500, 1, false, false, 0, 0, 0));
            AddRenovation(Renovation("paint_signage", RenovationKind.PaintAndSignage, 200, 1, false, true, 0, 3, 2));
        }

        private void PopulateVenues()
        {
            AddVenue(Venue("venue_tier1_harbor", VenueTier.Tier1, Neighborhood.Harbor, 1500, 20, 3, 1));
            AddVenue(Venue("venue_tier2_market", VenueTier.Tier2, Neighborhood.Market, 6000, 90, 6, 2));
            AddVenue(Venue("venue_tier3_seaside", VenueTier.Tier3, Neighborhood.Seaside, 15000, 220, 9, 3));
        }

        private void PopulateArchetypes()
        {
            // SatisfactionSensitivity BALANCE 2.4'teki "puan başına memnuniyet kaybı" değeridir.
            AddArchetype(Archetype("local_regular", CustomerArchetypeKind.LocalRegular, "Local Regular", 50, 150, 1.0f, 0.08f, 3.5f, 35, 1, ""));
            AddArchetype(Archetype("tourist", CustomerArchetypeKind.Tourist, "Tourist", 100, 300, 1.5f, 0.06f, 5.0f, 25, 1, ""));
            AddArchetype(Archetype("gambler", CustomerArchetypeKind.Gambler, "Gambler", 100, 400, 2.0f, 0.12f, 2.5f, 40, 1, ""));
            AddArchetype(Archetype("cheat", CustomerArchetypeKind.Cheat, "Cheat", 200, 400, 1.0f, 0.08f, 3.0f, 15, 2, "steals_from_table"));
            AddArchetype(Archetype("undercover_cop", CustomerArchetypeKind.UndercoverCop, "Undercover Cop", 100, 200, 0.5f, 0.06f, 4.0f, 5, 2, "adds_heat_on_rigged_table"));
            AddArchetype(Archetype("whale", CustomerArchetypeKind.Whale, "Whale", 2000, 6000, 1.5f, 0.05f, 6.0f, 8, 2, "vip_duel"));
        }

        private void PopulateStaffRoles()
        {
            AddStaffRole(Role("dealer", StaffRoleKind.Dealer, "Dealer", 30, 80, false, RoomKind.None, 1, true));
            AddStaffRole(Role("security", StaffRoleKind.Security, "Security", 40, 90, false, RoomKind.None, 1, true));
            AddStaffRole(Role("waiter", StaffRoleKind.Waiter, "Waiter", 20, 45, false, RoomKind.None, 1, true));
            AddStaffRole(Role("bartender", StaffRoleKind.Bartender, "Bartender", 25, 60, true, RoomKind.Bar, 1, true));
            AddStaffRole(Role("technician", StaffRoleKind.Technician, "Technician", 35, 70, false, RoomKind.None, 1, true));
            AddStaffRole(Role("cleaner", StaffRoleKind.Cleaner, "Cleaner", 15, 30, false, RoomKind.None, 1, true));
            AddStaffRole(Role("doorman", StaffRoleKind.Doorman, "Doorman", 30, 60, false, RoomKind.None, 2, true));
            AddStaffRole(Role("accountant", StaffRoleKind.Accountant, "Accountant", 60, 120, true, RoomKind.CashOffice, 2, true));
            AddStaffRole(Role("manager", StaffRoleKind.Manager, "Manager", 100, 200, false, RoomKind.None, 3, true));
            AddStaffRole(Role("artist", StaffRoleKind.Artist, "Artist", 150, 400, true, RoomKind.Stage, 3, true));
        }

        private void PopulateThemes()
        {
            AddTheme(Theme("theme_coffeehouse", ThemeKind.Coffeehouse, "Coffeehouse", CustomerArchetypeKind.LocalRegular, 1));
            AddTheme(Theme("theme_neon_club", ThemeKind.NeonClub, "Neon Club", CustomerArchetypeKind.Gambler, 2));
            AddTheme(Theme("theme_retro_vegas", ThemeKind.RetroLasVegas, "Retro Las Vegas", CustomerArchetypeKind.Tourist, 2));
            AddTheme(Theme("theme_palace_luxury", ThemeKind.PalaceLuxury, "Palace Luxury", CustomerArchetypeKind.Whale, 3));
        }

        private static GameDefinitionData Game(string id, GameKind kind, string name, int minTier,
            bool isStreet, bool requiresDealer, bool canBeRigged, float defaultRtp, params RuleVariantData[] variants)
        {
            GameDefinitionData g = new GameDefinitionData();
            g.Id = id;
            g.Kind = kind;
            g.DisplayNameEn = name;
            g.MinTier = minTier;
            g.Wave = 1;
            _ = isStreet; // D-29: sokak oyunu bayragi kalkti; imza cagiranlar icin korunur.
            g.RequiresDealer = requiresDealer;
            g.CanBeRigged = canBeRigged;
            g.CanPlayerPlay = true;
            g.DefaultRtp = defaultRtp;
            if (variants != null)
            {
                for (int i = 0; i < variants.Length; i++) g.RuleVariants.Add(variants[i]);
            }
            return g;
        }

        private static RuleVariantData Variant(string id, string name, float edge)
        {
            RuleVariantData v = new RuleVariantData();
            v.Id = id;
            v.DisplayNameEn = name;
            v.HouseEdge = edge;
            return v;
        }

        private static ItemDefinitionData Item(string id, string name, ItemCategory category, GameKind gameKind,
            int price, int upkeep, int capacity, int attraction, int comfort, int security, int concealment,
            bool canBreak, bool isMachine, bool requiresDealer, int minTier)
        {
            ItemDefinitionData it = new ItemDefinitionData();
            it.Id = id;
            it.DisplayNameEn = name;
            it.Category = category;
            it.GameKind = gameKind;
            it.PriceStandard = price;
            it.NightlyUpkeep = upkeep;
            it.Capacity = capacity;
            it.Attraction = attraction;
            it.Comfort = comfort;
            it.Security = security;
            it.Concealment = concealment;
            it.CanBreak = canBreak;
            it.IsMachine = isMachine;
            it.RequiresDealer = requiresDealer;
            it.DurabilityLossPerNight = canBreak ? 4f : 0f;
            it.MinTier = minTier;
            it.Wave = 1;
            return it;
        }

        private static RoomDefinitionData Room(string id, string name, RoomKind kind, int installCost, int rentIncrease,
            int width, int height, int minTier, int attraction, int comfort, int security, int concealment, int capacity)
        {
            RoomDefinitionData r = new RoomDefinitionData();
            r.Id = id;
            r.DisplayNameEn = name;
            r.Kind = kind;
            r.InstallCost = installCost;
            r.NightlyRentIncrease = rentIncrease;
            r.GridWidth = width;
            r.GridHeight = height;
            r.MinTier = minTier;
            r.Wave = 1;
            r.AttractionBonus = attraction;
            r.ComfortBonus = comfort;
            r.SecurityBonus = security;
            r.ConcealmentBonus = concealment;
            r.CapacityBonus = capacity;
            return r;
        }

        private static RenovationDefinitionData Renovation(string id, RenovationKind kind, int cost, int minTier,
            bool perTrashPile, bool repeatable, int comfort, int attraction, int concealment)
        {
            RenovationDefinitionData r = new RenovationDefinitionData();
            r.Id = id;
            r.DisplayNameEn = kind.ToString();
            r.Kind = kind;
            r.Cost = cost;
            r.MinTier = minTier;
            r.Wave = 1;
            r.IsPerTrashPile = perTrashPile;
            r.IsRepeatablePerRoom = repeatable;
            r.ComfortBonus = comfort;
            r.AttractionBonus = attraction;
            r.ConcealmentBonus = concealment;
            return r;
        }

        private static VenueDefinitionData Venue(string id, VenueTier tier, Neighborhood hood, int price, int rent, int maxRooms, int wave)
        {
            VenueDefinitionData v = new VenueDefinitionData();
            v.Id = id;
            v.DisplayNameEn = id;
            v.Tier = tier;
            v.Neighborhood = hood;
            v.PurchasePrice = price;
            v.BaseRentPerNight = rent;
            v.MaxRooms = maxRooms;
            v.Wave = wave;
            v.InitialRoomKinds.Add(RoomKind.MainHall);
            v.AllowedRoomDefinitionIds.Add("main_hall");
            return v;
        }

        private static CustomerArchetypeData Archetype(string id, CustomerArchetypeKind kind, string name,
            int budgetMin, int budgetMax, float risk, float tolerance, float sensitivity, int weight, int minTier, string behavior)
        {
            CustomerArchetypeData a = new CustomerArchetypeData();
            a.Id = id;
            a.Kind = kind;
            a.DisplayNameEn = name;
            a.BudgetMin = budgetMin;
            a.BudgetMax = budgetMax;
            a.RiskAppetite = risk;
            a.HouseEdgeTolerance = tolerance;
            a.SatisfactionSensitivity = sensitivity;
            a.Weight = weight;
            a.MinTier = minTier;
            a.SpecialBehaviorCode = behavior;
            return a;
        }

        private static StaffRoleData Role(string id, StaffRoleKind kind, string name, int wageMin, int wageMax,
            bool hasRequiredRoom, RoomKind requiredRoom, int minTier, bool availableAtStart)
        {
            StaffRoleData r = new StaffRoleData();
            r.Id = id;
            r.Kind = kind;
            r.DisplayNameEn = name;
            r.WageMin = wageMin;
            r.WageMax = wageMax;
            r.HasRequiredRoom = hasRequiredRoom;
            r.RequiredRoomKind = requiredRoom;
            r.MinTier = minTier;
            r.Wave = 1;
            r.IsAvailableAtStart = availableAtStart;
            return r;
        }

        private static ThemeDefinitionData Theme(string id, ThemeKind kind, string name, CustomerArchetypeKind bonus, int minTier)
        {
            ThemeDefinitionData t = new ThemeDefinitionData();
            t.Id = id;
            t.Kind = kind;
            t.DisplayNameEn = name;
            t.RequiredDecorCount = 5;
            t.AttractionBonus = 5;
            t.BonusArchetype = bonus;
            t.MinTier = minTier;
            t.Wave = 1;
            return t;
        }
    }
}

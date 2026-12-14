using System;
using System.Collections.Generic;
using System.Reflection;
using HouseEdge.Core.Contracts;
using UnityEngine;

namespace HouseEdge.Data
{
    // IContentCatalog'un saf anlık görüntüsü: DTO listelerinden kurulur,
    // gece başında bir kez alınır (ARCHITECTURE §1.1 snapshot kuralı).
    // ScriptableObject'e dokunmadan test edilebilir; FakeContentCatalog
    // (WP2) ile aynı arayüzü taşır ama gerçek katalog verisinin köprüsüdür.
    public class ContentCatalogSnapshot : IContentCatalog
    {
        private readonly Dictionary<string, GameDefinitionData> _gamesById;
        private readonly Dictionary<GameKind, GameDefinitionData> _gamesByKind;
        private readonly Dictionary<string, ItemDefinitionData> _itemsById;
        private readonly Dictionary<string, RoomDefinitionData> _roomsById;
        private readonly Dictionary<string, RenovationDefinitionData> _renovationsById;
        private readonly Dictionary<string, VenueDefinitionData> _venuesById;
        private readonly Dictionary<CustomerArchetypeKind, CustomerArchetypeData> _archetypesByKind;
        private readonly Dictionary<string, StaffRoleData> _staffRolesById;
        private readonly Dictionary<StaffRoleKind, StaffRoleData> _staffRolesByKind;
        private readonly Dictionary<ThemeKind, ThemeDefinitionData> _themesByKind;
        private readonly Dictionary<string, OutfitDefinitionData> _outfitsById;
        private readonly Dictionary<string, EventDefinitionData> _eventsById;
        private readonly Dictionary<string, MilestoneDefinitionData> _milestonesById;

        public BalanceConfigData Balance { get; private set; }
        public IReadOnlyList<GameDefinitionData> Games { get; private set; }
        public IReadOnlyList<ItemDefinitionData> Items { get; private set; }
        public IReadOnlyList<RoomDefinitionData> Rooms { get; private set; }
        public IReadOnlyList<RenovationDefinitionData> Renovations { get; private set; }
        public IReadOnlyList<VenueDefinitionData> Venues { get; private set; }
        public IReadOnlyList<CustomerArchetypeData> Archetypes { get; private set; }
        public IReadOnlyList<StaffRoleData> StaffRoles { get; private set; }
        public IReadOnlyList<ThemeDefinitionData> Themes { get; private set; }
        public IReadOnlyList<PerkDefinitionData> Perks { get; private set; }
        public IReadOnlyList<OutfitDefinitionData> Outfits { get; private set; }
        public IReadOnlyList<EventDefinitionData> EventCards { get; private set; }
        public IReadOnlyList<MilestoneDefinitionData> Milestones { get; private set; }

        public ContentCatalogSnapshot(
            BalanceConfigData balance,
            List<GameDefinitionData> games,
            List<ItemDefinitionData> items,
            List<RoomDefinitionData> rooms,
            List<RenovationDefinitionData> renovations,
            List<VenueDefinitionData> venues,
            List<CustomerArchetypeData> archetypes,
            List<StaffRoleData> staffRoles,
            List<ThemeDefinitionData> themes,
            List<PerkDefinitionData> perks,
            List<OutfitDefinitionData> outfits,
            List<EventDefinitionData> eventCards,
            List<MilestoneDefinitionData> milestones)
        {
            Balance = balance;
            Games = Copy(games);
            Items = Copy(items);
            Rooms = Copy(rooms);
            Renovations = Copy(renovations);
            Venues = Copy(venues);
            Archetypes = Copy(archetypes);
            StaffRoles = Copy(staffRoles);
            Themes = Copy(themes);
            Perks = Copy(perks);
            Outfits = Copy(outfits);
            EventCards = Copy(eventCards);
            Milestones = Copy(milestones);

            _gamesById = IndexById(Games, delegate(GameDefinitionData d) { return d.Id; });
            _gamesByKind = IndexGamesByKind(Games);
            _itemsById = IndexById(Items, delegate(ItemDefinitionData d) { return d.Id; });
            _roomsById = IndexById(Rooms, delegate(RoomDefinitionData d) { return d.Id; });
            _renovationsById = IndexById(Renovations, delegate(RenovationDefinitionData d) { return d.Id; });
            _venuesById = IndexById(Venues, delegate(VenueDefinitionData d) { return d.Id; });
            _archetypesByKind = IndexArchetypesByKind(Archetypes);
            _staffRolesById = IndexById(StaffRoles, delegate(StaffRoleData d) { return d.Id; });
            _staffRolesByKind = IndexStaffRolesByKind(StaffRoles);
            _themesByKind = IndexThemesByKind(Themes);
            _outfitsById = IndexById(Outfits, delegate(OutfitDefinitionData d) { return d.Id; });
            _eventsById = IndexById(EventCards, delegate(EventDefinitionData d) { return d.Id; });
            _milestonesById = IndexById(Milestones, delegate(MilestoneDefinitionData d) { return d.Id; });
        }

        public bool TryGetGame(string id, out GameDefinitionData data)
        {
            return TryGet(_gamesById, id, out data);
        }

        public bool TryGetGameByKind(GameKind kind, out GameDefinitionData data)
        {
            return TryGet(_gamesByKind, kind, out data);
        }

        public bool TryGetItem(string id, out ItemDefinitionData data)
        {
            return TryGet(_itemsById, id, out data);
        }

        public bool TryGetRoom(string id, out RoomDefinitionData data)
        {
            return TryGet(_roomsById, id, out data);
        }

        public bool TryGetRenovation(string id, out RenovationDefinitionData data)
        {
            return TryGet(_renovationsById, id, out data);
        }

        public bool TryGetVenue(string id, out VenueDefinitionData data)
        {
            return TryGet(_venuesById, id, out data);
        }

        public bool TryGetArchetype(CustomerArchetypeKind kind, out CustomerArchetypeData data)
        {
            return TryGet(_archetypesByKind, kind, out data);
        }

        public bool TryGetStaffRole(string id, out StaffRoleData data)
        {
            return TryGet(_staffRolesById, id, out data);
        }

        public bool TryGetStaffRoleByKind(StaffRoleKind kind, out StaffRoleData data)
        {
            return TryGet(_staffRolesByKind, kind, out data);
        }

        public bool TryGetTheme(ThemeKind kind, out ThemeDefinitionData data)
        {
            return TryGet(_themesByKind, kind, out data);
        }

        public bool TryGetOutfit(string id, out OutfitDefinitionData data)
        {
            return TryGet(_outfitsById, id, out data);
        }

        public bool TryGetEvent(string id, out EventDefinitionData data)
        {
            return TryGet(_eventsById, id, out data);
        }

        public bool TryGetMilestone(string id, out MilestoneDefinitionData data)
        {
            return TryGet(_milestonesById, id, out data);
        }

        private static List<T> Copy<T>(List<T> source)
        {
            return source == null ? new List<T>() : new List<T>(source);
        }

        private static bool TryGet<TKey, TValue>(Dictionary<TKey, TValue> index, TKey key, out TValue value)
        {
            value = default(TValue);
            if (index == null || key == null)
            {
                return false;
            }

            return index.TryGetValue(key, out value);
        }

        // Yinelenen Id'de ilk kayıt kazanır; çakışmayı CatalogValidator raporlar.
        private static Dictionary<string, TValue> IndexById<TValue>(IReadOnlyList<TValue> items, Func<TValue, string> idSelector)
        {
            Dictionary<string, TValue> index = new Dictionary<string, TValue>();
            for (int i = 0; i < items.Count; i++)
            {
                TValue item = items[i];
                if (item == null)
                {
                    continue;
                }

                string id = idSelector(item);
                if (!string.IsNullOrEmpty(id) && !index.ContainsKey(id))
                {
                    index.Add(id, item);
                }
            }

            return index;
        }

        private static Dictionary<GameKind, GameDefinitionData> IndexGamesByKind(IReadOnlyList<GameDefinitionData> items)
        {
            Dictionary<GameKind, GameDefinitionData> index = new Dictionary<GameKind, GameDefinitionData>();
            for (int i = 0; i < items.Count; i++)
            {
                GameDefinitionData item = items[i];
                if (item != null && item.Kind != GameKind.None && !index.ContainsKey(item.Kind))
                {
                    index.Add(item.Kind, item);
                }
            }

            return index;
        }

        private static Dictionary<CustomerArchetypeKind, CustomerArchetypeData> IndexArchetypesByKind(IReadOnlyList<CustomerArchetypeData> items)
        {
            Dictionary<CustomerArchetypeKind, CustomerArchetypeData> index = new Dictionary<CustomerArchetypeKind, CustomerArchetypeData>();
            for (int i = 0; i < items.Count; i++)
            {
                CustomerArchetypeData item = items[i];
                if (item != null && !index.ContainsKey(item.Kind))
                {
                    index.Add(item.Kind, item);
                }
            }

            return index;
        }

        private static Dictionary<StaffRoleKind, StaffRoleData> IndexStaffRolesByKind(IReadOnlyList<StaffRoleData> items)
        {
            Dictionary<StaffRoleKind, StaffRoleData> index = new Dictionary<StaffRoleKind, StaffRoleData>();
            for (int i = 0; i < items.Count; i++)
            {
                StaffRoleData item = items[i];
                if (item != null && !index.ContainsKey(item.Kind))
                {
                    index.Add(item.Kind, item);
                }
            }

            return index;
        }

        private static Dictionary<ThemeKind, ThemeDefinitionData> IndexThemesByKind(IReadOnlyList<ThemeDefinitionData> items)
        {
            Dictionary<ThemeKind, ThemeDefinitionData> index = new Dictionary<ThemeKind, ThemeDefinitionData>();
            for (int i = 0; i < items.Count; i++)
            {
                ThemeDefinitionData item = items[i];
                if (item != null && item.Kind != ThemeKind.None && !index.ContainsKey(item.Kind))
                {
                    index.Add(item.Kind, item);
                }
            }

            return index;
        }
    }

    public class CatalogValidationResult
    {
        public List<string> Errors = new List<string>();
        public List<string> Warnings = new List<string>();

        public bool IsValid
        {
            get { return Errors.Count == 0; }
        }
    }

    // Katalog doğrulamasının saf mantığı. Editor sarmalayıcısı
    // Scripts/Editor/CatalogValidator.cs'tur; bu sınıf IContentCatalog
    // üzerinden (DTO listeleri) çalışır ve test edilebilir.
    public static class ContentCatalogValidator
    {
        public static CatalogValidationResult Validate(IContentCatalog catalog)
        {
            CatalogValidationResult result = new CatalogValidationResult();
            if (catalog == null)
            {
                result.Errors.Add("Catalog is null.");
                return result;
            }

            if (catalog.Balance == null)
            {
                result.Errors.Add("Balance is null.");
            }

            ValidateIds(catalog.Games, "Games", delegate(GameDefinitionData d) { return d.Id; }, delegate(GameDefinitionData d) { return d.DisplayNameEn; }, result, ValidateGame);
            ValidateIds(catalog.Items, "Items", delegate(ItemDefinitionData d) { return d.Id; }, delegate(ItemDefinitionData d) { return d.DisplayNameEn; }, result, ValidateItem);
            ValidateIds(catalog.Rooms, "Rooms", delegate(RoomDefinitionData d) { return d.Id; }, delegate(RoomDefinitionData d) { return d.DisplayNameEn; }, result, ValidateRoom);
            ValidateIds(catalog.Renovations, "Renovations", delegate(RenovationDefinitionData d) { return d.Id; }, delegate(RenovationDefinitionData d) { return d.DisplayNameEn; }, result, ValidateRenovation);
            ValidateIds(catalog.Venues, "Venues", delegate(VenueDefinitionData d) { return d.Id; }, delegate(VenueDefinitionData d) { return d.DisplayNameEn; }, result, ValidateVenue);
            ValidateIds(catalog.Archetypes, "Archetypes", delegate(CustomerArchetypeData d) { return d.Id; }, delegate(CustomerArchetypeData d) { return d.DisplayNameEn; }, result, ValidateArchetype);
            ValidateIds(catalog.StaffRoles, "StaffRoles", delegate(StaffRoleData d) { return d.Id; }, delegate(StaffRoleData d) { return d.DisplayNameEn; }, result, ValidateStaffRole);
            ValidateIds(catalog.Themes, "Themes", delegate(ThemeDefinitionData d) { return d.Id; }, delegate(ThemeDefinitionData d) { return d.DisplayNameEn; }, result, ValidateTheme);
            ValidateIds(catalog.Perks, "Perks", delegate(PerkDefinitionData d) { return d.Id; }, delegate(PerkDefinitionData d) { return d.DisplayNameEn; }, result, ValidatePerk);
            ValidateIds(catalog.Outfits, "Outfits", delegate(OutfitDefinitionData d) { return d.Id; }, null, result, ValidateOutfit);
            ValidateIds(catalog.EventCards, "EventCards", delegate(EventDefinitionData d) { return d.Id; }, delegate(EventDefinitionData d) { return d.TitleEn; }, result, ValidateEvent);
            ValidateIds(catalog.Milestones, "Milestones", delegate(MilestoneDefinitionData d) { return d.Id; }, delegate(MilestoneDefinitionData d) { return d.DisplayNameEn; }, result, ValidateMilestone);

            WarnDuplicateKinds(catalog, result);
            return result;
        }

        private delegate string IdSelector<T>(T item);
        private delegate string NameSelector<T>(T item);
        private delegate void ItemValidator<T>(T item, string label, CatalogValidationResult result);

        private static void ValidateIds<T>(IReadOnlyList<T> items, string category, IdSelector<T> idSelector, NameSelector<T> nameSelector, CatalogValidationResult result, ItemValidator<T> itemValidator)
        {
            if (items == null)
            {
                result.Errors.Add(category + " list is null.");
                return;
            }

            HashSet<string> seen = new HashSet<string>();
            for (int i = 0; i < items.Count; i++)
            {
                T item = items[i];
                string label = category + "[" + i + "]";
                if (item == null)
                {
                    result.Errors.Add(label + " is null.");
                    continue;
                }

                string id = idSelector(item);
                if (string.IsNullOrEmpty(id))
                {
                    result.Errors.Add(label + " has an empty Id.");
                }
                else
                {
                    label = category + ":" + id;
                    if (!seen.Add(id))
                    {
                        result.Errors.Add("Duplicate Id in " + category + ": " + id);
                    }
                }

                if (nameSelector != null)
                {
                    string displayName = nameSelector(item);
                    if (string.IsNullOrEmpty(displayName))
                    {
                        result.Warnings.Add(label + " has an empty display name.");
                    }
                }

                if (itemValidator != null)
                {
                    itemValidator(item, label, result);
                }
            }
        }

        private static void WarnDuplicateKinds(IContentCatalog catalog, CatalogValidationResult result)
        {
            WarnDuplicateKinds(catalog.Archetypes, "Archetypes", delegate(CustomerArchetypeData d) { return d.Kind.ToString(); }, result);
            WarnDuplicateKinds(catalog.Themes, "Themes", delegate(ThemeDefinitionData d) { return d.Kind.ToString(); }, result);
            WarnDuplicateKinds(catalog.StaffRoles, "StaffRoles (by kind)", delegate(StaffRoleData d) { return d.Kind.ToString(); }, result);
            WarnDuplicateKinds(catalog.Games, "Games (by kind)", delegate(GameDefinitionData d) { return d.Kind.ToString(); }, result);
        }

        private static void WarnDuplicateKinds<T>(IReadOnlyList<T> items, string category, IdSelector<T> selector, CatalogValidationResult result)
        {
            if (items == null)
            {
                return;
            }

            HashSet<string> seen = new HashSet<string>();
            for (int i = 0; i < items.Count; i++)
            {
                if (items[i] == null)
                {
                    continue;
                }

                string kind = selector(items[i]);
                if (kind == "None")
                {
                    continue;
                }

                if (!seen.Add(kind))
                {
                    result.Warnings.Add("Duplicate kind in " + category + ": " + kind + " (kind lookup returns the first entry).");
                }
            }
        }

        private static void ValidateGame(GameDefinitionData item, string label, CatalogValidationResult result)
        {
            // D-28: sokak oyunları oyuncuya hafif pozitif EV verebilir (RTP > %100);
            // mekân oyunları %100 tavanına tabidir.
            float rtpCeiling = item.IsStreetGame ? 1.5f : 1f;
            if (item.MinRtp < 0f || item.MinRtp > rtpCeiling || item.MaxRtp < 0f || item.MaxRtp > rtpCeiling)
            {
                result.Errors.Add(label + " RTP range must be within [0," + rtpCeiling + "].");
            }

            if (item.MinRtp > item.MaxRtp)
            {
                result.Errors.Add(label + " MinRtp must be <= MaxRtp.");
            }
            else if (item.DefaultRtp < item.MinRtp || item.DefaultRtp > item.MaxRtp)
            {
                result.Errors.Add(label + " DefaultRtp must be within [MinRtp,MaxRtp].");
            }

            if (item.MinTier < 0 || item.Wave < 1)
            {
                result.Errors.Add(label + " MinTier must be >= 0 and Wave >= 1.");
            }

            if (item.SlotSymbols != null)
            {
                for (int i = 0; i < item.SlotSymbols.Count; i++)
                {
                    SlotSymbolData symbol = item.SlotSymbols[i];
                    if (symbol != null && (symbol.Weight <= 0 || symbol.PayoutMultiplier < 0f))
                    {
                        result.Errors.Add(label + " SlotSymbols[" + i + "] weight must be > 0 and payout >= 0.");
                    }
                }
            }

            if (item.WheelSlices != null)
            {
                for (int i = 0; i < item.WheelSlices.Count; i++)
                {
                    WheelSliceData slice = item.WheelSlices[i];
                    if (slice != null && (slice.Weight <= 0 || slice.PayoutMultiplier < 0f))
                    {
                        result.Errors.Add(label + " WheelSlices[" + i + "] weight must be > 0 and payout >= 0.");
                    }
                }
            }
        }

        private static void ValidateItem(ItemDefinitionData item, string label, CatalogValidationResult result)
        {
            if (item.WidthCells < 1 || item.HeightCells < 1)
            {
                result.Errors.Add(label + " footprint must be >= 1x1.");
            }

            if (item.PriceStandard < 0 || item.NightlyUpkeep < 0 || item.Capacity < 0)
            {
                result.Errors.Add(label + " price, upkeep and capacity must be >= 0.");
            }

            if (item.DurabilityLossPerNight < 0f)
            {
                result.Errors.Add(label + " DurabilityLossPerNight must be >= 0.");
            }
        }

        private static void ValidateRoom(RoomDefinitionData item, string label, CatalogValidationResult result)
        {
            if (item.GridWidth < 1 || item.GridHeight < 1)
            {
                result.Errors.Add(label + " grid must be >= 1x1.");
            }

            if (item.InstallCost < 0 || item.NightlyRentIncrease < 0)
            {
                result.Errors.Add(label + " install cost and rent increase must be >= 0.");
            }
        }

        private static void ValidateRenovation(RenovationDefinitionData item, string label, CatalogValidationResult result)
        {
            if (item.Cost < 0)
            {
                result.Errors.Add(label + " cost must be >= 0.");
            }
        }

        private static void ValidateVenue(VenueDefinitionData item, string label, CatalogValidationResult result)
        {
            if (item.PurchasePrice < 0 || item.BaseRentPerNight < 0 || item.MaxRooms < 0)
            {
                result.Errors.Add(label + " purchase price, rent and max rooms must be >= 0.");
            }

            if (item.Wave < 1)
            {
                result.Errors.Add(label + " Wave must be >= 1.");
            }
        }

        private static void ValidateArchetype(CustomerArchetypeData item, string label, CatalogValidationResult result)
        {
            if (item.BudgetMin < 0 || item.BudgetMax < item.BudgetMin)
            {
                result.Errors.Add(label + " budget range is invalid.");
            }

            if (item.Weight <= 0)
            {
                result.Errors.Add(label + " weight must be > 0.");
            }

            if (item.RiskAppetite < 0f || item.HouseEdgeTolerance < 0f)
            {
                result.Errors.Add(label + " risk appetite and tolerance must be >= 0.");
            }
        }

        private static void ValidateStaffRole(StaffRoleData item, string label, CatalogValidationResult result)
        {
            if (item.WageMin < 0 || item.WageMax < item.WageMin)
            {
                result.Errors.Add(label + " wage range is invalid.");
            }
        }

        private static void ValidateTheme(ThemeDefinitionData item, string label, CatalogValidationResult result)
        {
            if (item.RequiredDecorCount < 0)
            {
                result.Errors.Add(label + " required decor count must be >= 0.");
            }
        }

        private static void ValidatePerk(PerkDefinitionData item, string label, CatalogValidationResult result)
        {
            if (string.IsNullOrEmpty(item.Code))
            {
                result.Warnings.Add(label + " has an empty Code.");
            }
        }

        private static void ValidateOutfit(OutfitDefinitionData item, string label, CatalogValidationResult result)
        {
            if (item.Price < 0 || item.PrestigeValue < 0)
            {
                result.Errors.Add(label + " price and prestige must be >= 0.");
            }
        }

        private static void ValidateEvent(EventDefinitionData item, string label, CatalogValidationResult result)
        {
            if (item.MinTier > item.MaxTier)
            {
                result.Errors.Add(label + " MinTier must be <= MaxTier.");
            }

            if (item.Weight < 0f)
            {
                result.Errors.Add(label + " weight must be >= 0.");
            }

            if (item.Kind == EventKind.Decision && (item.Choices == null || item.Choices.Count < 2))
            {
                result.Warnings.Add(label + " decision event should offer at least 2 choices.");
            }
        }

        private static void ValidateMilestone(MilestoneDefinitionData item, string label, CatalogValidationResult result)
        {
            if (item.Wave < 1)
            {
                result.Errors.Add(label + " Wave must be >= 1.");
            }
        }
    }

    // ScriptableObject kataloğu. Alanlar DTO listeleridir; gerekçe:
    // her tanım SO sınıfı (Item, GameType, ...) sahibinin paketinde
    // yazılır (§3) ve henüz bu dalda mevcut değillerdir. Tanım SO'ları
    // geldiğinde ImportDefinitions köprüsü ToData() sonuçlarını bu
    // listelere aktarır; SO referansına geçiş entegrasyon PR'ındadır
    // (bkz. PR açıklaması / Contracts önerisi).
    [CreateAssetMenu(fileName = "ContentCatalog", menuName = "House Edge/Content Catalog")]
    public class ContentCatalog : ScriptableObject, IContentCatalog
    {
        [SerializeField] private BalanceConfigData balance = new BalanceConfigData();
        [SerializeField] private List<GameDefinitionData> games = new List<GameDefinitionData>();
        [SerializeField] private List<ItemDefinitionData> items = new List<ItemDefinitionData>();
        [SerializeField] private List<RoomDefinitionData> rooms = new List<RoomDefinitionData>();
        [SerializeField] private List<RenovationDefinitionData> renovations = new List<RenovationDefinitionData>();
        [SerializeField] private List<VenueDefinitionData> venues = new List<VenueDefinitionData>();
        [SerializeField] private List<CustomerArchetypeData> archetypes = new List<CustomerArchetypeData>();
        [SerializeField] private List<StaffRoleData> staffRoles = new List<StaffRoleData>();
        [SerializeField] private List<ThemeDefinitionData> themes = new List<ThemeDefinitionData>();
        [SerializeField] private List<PerkDefinitionData> perks = new List<PerkDefinitionData>();
        [SerializeField] private List<OutfitDefinitionData> outfits = new List<OutfitDefinitionData>();
        [SerializeField] private List<EventDefinitionData> eventCards = new List<EventDefinitionData>();
        [SerializeField] private List<MilestoneDefinitionData> milestones = new List<MilestoneDefinitionData>();

        public BalanceConfigData Balance
        {
            get
            {
                if (balance == null)
                {
                    balance = new BalanceConfigData();
                }

                return balance;
            }
        }

        public IReadOnlyList<GameDefinitionData> Games { get { return games; } }
        public IReadOnlyList<ItemDefinitionData> Items { get { return items; } }
        public IReadOnlyList<RoomDefinitionData> Rooms { get { return rooms; } }
        public IReadOnlyList<RenovationDefinitionData> Renovations { get { return renovations; } }
        public IReadOnlyList<VenueDefinitionData> Venues { get { return venues; } }
        public IReadOnlyList<CustomerArchetypeData> Archetypes { get { return archetypes; } }
        public IReadOnlyList<StaffRoleData> StaffRoles { get { return staffRoles; } }
        public IReadOnlyList<ThemeDefinitionData> Themes { get { return themes; } }
        public IReadOnlyList<PerkDefinitionData> Perks { get { return perks; } }
        public IReadOnlyList<OutfitDefinitionData> Outfits { get { return outfits; } }
        public IReadOnlyList<EventDefinitionData> EventCards { get { return eventCards; } }
        public IReadOnlyList<MilestoneDefinitionData> Milestones { get { return milestones; } }

        // Inspector asset'inin gece başı anlık görüntüsü.
        public ContentCatalogSnapshot TakeSnapshot()
        {
            return new ContentCatalogSnapshot(
                Balance, games, items, rooms, renovations, venues, archetypes,
                staffRoles, themes, perks, outfits, eventCards, milestones);
        }

        public static ContentCatalog LoadFromResources(string resourcePath)
        {
            string path = string.IsNullOrEmpty(resourcePath) ? "ContentCatalog" : resourcePath;
            return Resources.Load<ContentCatalog>(path);
        }

        public void SetBalance(BalanceConfigData data)
        {
            balance = data;
        }

        public bool AddDefinition<TData>(TData data) where TData : class
        {
            if (data == null)
            {
                return false;
            }

            EnsureLists();

            if (data is GameDefinitionData) { games.Add((GameDefinitionData)(object)data); return true; }
            if (data is ItemDefinitionData) { items.Add((ItemDefinitionData)(object)data); return true; }
            if (data is RoomDefinitionData) { rooms.Add((RoomDefinitionData)(object)data); return true; }
            if (data is RenovationDefinitionData) { renovations.Add((RenovationDefinitionData)(object)data); return true; }
            if (data is VenueDefinitionData) { venues.Add((VenueDefinitionData)(object)data); return true; }
            if (data is CustomerArchetypeData) { archetypes.Add((CustomerArchetypeData)(object)data); return true; }
            if (data is StaffRoleData) { staffRoles.Add((StaffRoleData)(object)data); return true; }
            if (data is ThemeDefinitionData) { themes.Add((ThemeDefinitionData)(object)data); return true; }
            if (data is PerkDefinitionData) { perks.Add((PerkDefinitionData)(object)data); return true; }
            if (data is OutfitDefinitionData) { outfits.Add((OutfitDefinitionData)(object)data); return true; }
            if (data is EventDefinitionData) { eventCards.Add((EventDefinitionData)(object)data); return true; }
            if (data is MilestoneDefinitionData) { milestones.Add((MilestoneDefinitionData)(object)data); return true; }
            if (data is BalanceConfigData) { balance = (BalanceConfigData)(object)data; return true; }
            return false;
        }

        // Tanım SO'larından DTO köprüsü: kaynak, public ToData() metodu
        // DTO döndüren herhangi bir nesne (örn. gelecekteki Item SO'su)
        // ya da doğrudan bir DTO olabilir. Kaynak sınıflara derleme
        // bağımlılığı yaratmadan entegrasyon yapılabilmesini sağlar;
        // build'de stripping riski için Editor içe aktarma adımında
        // çağrılmalıdır (bkz. PR notu).
        public int ImportDefinitions(IEnumerable<object> sources)
        {
            int imported = 0;
            if (sources == null)
            {
                return 0;
            }

            foreach (object source in sources)
            {
                object data = ResolveDefinitionData(source);
                if (data != null && AddDefinition(data))
                {
                    imported++;
                }
            }

            return imported;
        }

        private static object ResolveDefinitionData(object source)
        {
            if (source == null)
            {
                return null;
            }

            if (AddDefinitionProbe(source))
            {
                return source;
            }

            MethodInfo toData = source.GetType().GetMethod("ToData", BindingFlags.Public | BindingFlags.Instance, null, Type.EmptyTypes, null);
            if (toData == null)
            {
                return null;
            }

            return toData.Invoke(source, null);
        }

        private static bool AddDefinitionProbe(object data)
        {
            return data is GameDefinitionData || data is ItemDefinitionData || data is RoomDefinitionData
                || data is RenovationDefinitionData || data is VenueDefinitionData || data is CustomerArchetypeData
                || data is StaffRoleData || data is ThemeDefinitionData || data is PerkDefinitionData
                || data is OutfitDefinitionData || data is EventDefinitionData || data is MilestoneDefinitionData
                || data is BalanceConfigData;
        }

        public bool TryGetGame(string id, out GameDefinitionData data)
        {
            return FindById(games, id, delegate(GameDefinitionData d) { return d.Id; }, out data);
        }

        public bool TryGetGameByKind(GameKind kind, out GameDefinitionData data)
        {
            data = null;
            if (games == null)
            {
                return false;
            }

            for (int i = 0; i < games.Count; i++)
            {
                if (games[i] != null && games[i].Kind == kind)
                {
                    data = games[i];
                    return true;
                }
            }

            return false;
        }

        public bool TryGetItem(string id, out ItemDefinitionData data)
        {
            return FindById(items, id, delegate(ItemDefinitionData d) { return d.Id; }, out data);
        }

        public bool TryGetRoom(string id, out RoomDefinitionData data)
        {
            return FindById(rooms, id, delegate(RoomDefinitionData d) { return d.Id; }, out data);
        }

        public bool TryGetRenovation(string id, out RenovationDefinitionData data)
        {
            return FindById(renovations, id, delegate(RenovationDefinitionData d) { return d.Id; }, out data);
        }

        public bool TryGetVenue(string id, out VenueDefinitionData data)
        {
            return FindById(venues, id, delegate(VenueDefinitionData d) { return d.Id; }, out data);
        }

        public bool TryGetArchetype(CustomerArchetypeKind kind, out CustomerArchetypeData data)
        {
            data = null;
            if (archetypes == null)
            {
                return false;
            }

            for (int i = 0; i < archetypes.Count; i++)
            {
                if (archetypes[i] != null && archetypes[i].Kind == kind)
                {
                    data = archetypes[i];
                    return true;
                }
            }

            return false;
        }

        public bool TryGetStaffRole(string id, out StaffRoleData data)
        {
            return FindById(staffRoles, id, delegate(StaffRoleData d) { return d.Id; }, out data);
        }

        public bool TryGetStaffRoleByKind(StaffRoleKind kind, out StaffRoleData data)
        {
            data = null;
            if (staffRoles == null)
            {
                return false;
            }

            for (int i = 0; i < staffRoles.Count; i++)
            {
                if (staffRoles[i] != null && staffRoles[i].Kind == kind)
                {
                    data = staffRoles[i];
                    return true;
                }
            }

            return false;
        }

        public bool TryGetTheme(ThemeKind kind, out ThemeDefinitionData data)
        {
            data = null;
            if (themes == null)
            {
                return false;
            }

            for (int i = 0; i < themes.Count; i++)
            {
                if (themes[i] != null && themes[i].Kind == kind)
                {
                    data = themes[i];
                    return true;
                }
            }

            return false;
        }

        public bool TryGetOutfit(string id, out OutfitDefinitionData data)
        {
            return FindById(outfits, id, delegate(OutfitDefinitionData d) { return d.Id; }, out data);
        }

        public bool TryGetEvent(string id, out EventDefinitionData data)
        {
            return FindById(eventCards, id, delegate(EventDefinitionData d) { return d.Id; }, out data);
        }

        public bool TryGetMilestone(string id, out MilestoneDefinitionData data)
        {
            return FindById(milestones, id, delegate(MilestoneDefinitionData d) { return d.Id; }, out data);
        }

        // Unity serileştirme sonrası liste alanları null kalabilir;
        // ekleme öncesi güvenli başlama (TryGet* yolları zaten null-güvenli).
        private void EnsureLists()
        {
            if (games == null) games = new List<GameDefinitionData>();
            if (items == null) items = new List<ItemDefinitionData>();
            if (rooms == null) rooms = new List<RoomDefinitionData>();
            if (renovations == null) renovations = new List<RenovationDefinitionData>();
            if (venues == null) venues = new List<VenueDefinitionData>();
            if (archetypes == null) archetypes = new List<CustomerArchetypeData>();
            if (staffRoles == null) staffRoles = new List<StaffRoleData>();
            if (themes == null) themes = new List<ThemeDefinitionData>();
            if (perks == null) perks = new List<PerkDefinitionData>();
            if (outfits == null) outfits = new List<OutfitDefinitionData>();
            if (eventCards == null) eventCards = new List<EventDefinitionData>();
            if (milestones == null) milestones = new List<MilestoneDefinitionData>();
        }

        private static bool FindById<T>(List<T> list, string id, Func<T, string> idSelector, out T data)
        {
            data = default(T);
            if (list == null || string.IsNullOrEmpty(id))
            {
                return false;
            }

            for (int i = 0; i < list.Count; i++)
            {
                T item = list[i];
                if (item != null && idSelector(item) == id)
                {
                    data = item;
                    return true;
                }
            }

            return false;
        }
    }
}

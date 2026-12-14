using System;
using System.Collections.Generic;
using HouseEdge.Core.Contracts;

namespace HouseEdge.Simulation
{
    public class EventsEffectContext
    {
        public IContentCatalog Catalog = null;
        public string TargetPlacementId = "";
        public string TargetRoomInstanceId = "";
        public string TargetStaffId = "";
        public bool HasJackpotPayoutAmount = false;
        public int JackpotPayoutAmount = 0;
    }

    // IResourceEffectApplier'in WP6 uygulanisi + tam efekt paketi uygulayicisi.
    // Skaler kaynaklar Contracts yolundan, zengin paketler (staff/item/venue/
    // debt/attribute/rival/customer, cashPercent, bayraklar) buradan yazilir.
    // Araliklar: Cash sinirsiz, 0-100 kaynaklari clamp, ozellikler 1-5.
    // Contracts'ta karsiligi olmayan alanlar (kalibrasyon durumu, temizlik,
    // kira farki, musteri listesi, envanter) bayrak adapter'iyle tasinir;
    // bkz. metod yorumlari ve PR'daki sozlesme onerileri.
    public class EventsEffectApplier : IResourceEffectApplier
    {
        public void Apply(GameState state, IReadOnlyList<ResourceEffectData> effects)
        {
            if (effects == null)
            {
                return;
            }
            for (int i = 0; i < effects.Count; i++)
            {
                if (effects[i] != null)
                {
                    ApplyDelta(state, effects[i].Resource, effects[i].Amount);
                }
            }
        }

        public void ApplyDelta(GameState state, ResourceKind resource, float amount)
        {
            if (state == null || state.Resources == null || state.Secondary == null)
            {
                return;
            }

            // BUG-R3-04 günlüğü: uygulanan gerçek değişim (clamp sonrası)
            // gece raporunun "Events" satırına girer. Paket içinden gelen
            // nakit değişimi ApplyBundle ayrıca ölçer; burada paket dışı
            // tekil deltalar (ve paketin nakit dışı kaynakları) günlüğe girer.
            int cashBefore = state.Resources.Cash;
            float heatBefore = state.Resources.Heat;
            float reputationBefore = state.Resources.Reputation;
            float trustBefore = state.Resources.CustomerTrust;

            switch (resource)
            {
                case ResourceKind.Cash:
                    state.Resources.Cash += (int)Math.Round(amount);
                    break;
                case ResourceKind.Reputation:
                    state.Resources.Reputation = Clamp100(state.Resources.Reputation + amount);
                    break;
                case ResourceKind.Heat:
                    state.Resources.Heat = Clamp100(state.Resources.Heat + amount);
                    break;
                case ResourceKind.Satisfaction:
                    state.Resources.TonightSatisfaction = Clamp100(state.Resources.TonightSatisfaction + amount);
                    break;
                case ResourceKind.CustomerTrust:
                    state.Resources.CustomerTrust = Clamp100(state.Resources.CustomerTrust + amount);
                    break;
                case ResourceKind.CommissionerRelation:
                    state.Secondary.CommissionerRelation = Clamp100(state.Secondary.CommissionerRelation + amount);
                    break;
                case ResourceKind.CreditScore:
                    state.Secondary.CreditScore = ClampInt100(state.Secondary.CreditScore + (int)Math.Round(amount));
                    break;
                case ResourceKind.Prestige:
                    state.Secondary.Prestige = Math.Max(0, state.Secondary.Prestige + (int)Math.Round(amount));
                    break;
            }

            NightPlanState plan = state.TonightPlan;
            if (plan != null)
            {
                if (resource == ResourceKind.Cash && state.Resources.Cash != cashBefore)
                {
                    plan.EventCashDeltaTonight += state.Resources.Cash - cashBefore;
                }
                else if (resource == ResourceKind.Heat)
                {
                    plan.EventHeatDeltaTonight += state.Resources.Heat - heatBefore;
                }
                else if (resource == ResourceKind.Reputation)
                {
                    plan.EventReputationDeltaTonight += state.Resources.Reputation - reputationBefore;
                }
                else if (resource == ResourceKind.CustomerTrust)
                {
                    plan.EventTrustDeltaTonight += state.Resources.CustomerTrust - trustBefore;
                }
            }
        }

        public void ApplyBundle(GameState state, EventEffectBundleData bundle)
        {
            ApplyBundle(state, bundle, new EventsEffectContext());
        }

        public void ApplyBundle(GameState state, EventEffectBundleData bundle, EventsEffectContext context)
        {
            if (state == null || bundle == null)
            {
                return;
            }
            if (context == null)
            {
                context = new EventsEffectContext();
            }
            if (state.Flags == null)
            {
                state.Flags = new List<FlagState>();
            }

            int cashAtStart = state.Resources.Cash;
            if (bundle.HasCashPercent)
            {
                int percentDelta = (int)Math.Round(cashAtStart * bundle.CashPercent / 100.0);
                state.Resources.Cash += percentDelta;
            }
            if (bundle.HasCash)
            {
                state.Resources.Cash += (int)Math.Round(bundle.Cash);
            }
            ApplyRepairCost(state, bundle, context);
            if (BundleHasJackpotKey(bundle) && context.HasJackpotPayoutAmount)
            {
                state.Resources.Cash -= context.JackpotPayoutAmount;
            }

            if (bundle.HasReputation) { ApplyDelta(state, ResourceKind.Reputation, bundle.Reputation); }
            if (bundle.HasHeat) { ApplyDelta(state, ResourceKind.Heat, bundle.Heat); }
            if (bundle.HasSatisfaction) { ApplyDelta(state, ResourceKind.Satisfaction, bundle.Satisfaction); }
            if (bundle.HasTrust) { ApplyDelta(state, ResourceKind.CustomerTrust, bundle.Trust); }
            if (bundle.HasCommissionerRelation) { ApplyDelta(state, ResourceKind.CommissionerRelation, bundle.CommissionerRelation); }
            if (bundle.HasCreditScore) { ApplyDelta(state, ResourceKind.CreditScore, bundle.CreditScore); }
            if (bundle.HasPrestige) { ApplyDelta(state, ResourceKind.Prestige, bundle.Prestige); }

            for (int i = 0; i < bundle.FlagsSet.Count; i++)
            {
                EventsKeyMaps.SetFlag(state, bundle.FlagsSet[i], true, 1);
            }
            for (int i = 0; i < bundle.FlagsCleared.Count; i++)
            {
                EventsKeyMaps.ClearFlag(state, bundle.FlagsCleared[i]);
            }

            ApplyAttributeEffects(state, bundle.AttributeEffects);
            ApplyStaffEffects(state, bundle.StaffEffects, context);
            ApplyCustomerEffects(state, bundle.CustomerEffects);
            ApplyItemEffects(state, bundle.ItemEffects, context);
            ApplyVenueEffects(state, bundle.VenueEffects, context);
            ApplyDebtEffects(state, bundle.DebtEffects);
            ApplyRivalEffects(state, bundle.RivalEffects);

            // BUG-R3-04: paketin toplam nakit etkisi (yüzde, sabit, onarım,
            // jackpot) gece günlüğüne tek seferde girer. Paket içindeki
            // ApplyDelta çağrıları nakit dışı kaynakları ayrıca günlüğe yazar.
            if (state.TonightPlan != null && state.Resources != null
                && state.Resources.Cash != cashAtStart)
            {
                state.TonightPlan.EventCashDeltaTonight += state.Resources.Cash - cashAtStart;
            }
        }

        private static bool BundleHasJackpotKey(EventEffectBundleData bundle)
        {
            return bundle != null && !string.IsNullOrWhiteSpace(bundle.JackpotPayoutAmountKey);
        }

        private void ApplyRepairCost(GameState state, EventEffectBundleData bundle, EventsEffectContext context)
        {
            if (!bundle.HasRepairCostPercentOfItemPrice)
            {
                return;
            }
            ItemPlacementState target = ResolveItemTarget(state, bundle, context);
            if (target == null || context.Catalog == null)
            {
                return;
            }
            ItemDefinitionData item;
            if (!context.Catalog.TryGetItem(target.ItemDefinitionId, out item) || item.PriceStandard <= 0)
            {
                return;
            }
            int cost = (int)Math.Round(item.PriceStandard * bundle.RepairCostPercentOfItemPrice / 100.0);
            state.Resources.Cash -= cost;
        }

        private static ItemPlacementState ResolveItemTarget(GameState state, EventEffectBundleData bundle, EventsEffectContext context)
        {
            ItemPlacementState target = EventsKeyMaps.FindPlacement(state, context.TargetPlacementId);
            if (target != null)
            {
                return target;
            }
            if (bundle.ItemEffects != null)
            {
                for (int i = 0; i < bundle.ItemEffects.Count; i++)
                {
                    EventItemEffectData effect = bundle.ItemEffects[i];
                    if (effect == null)
                    {
                        continue;
                    }
                    foreach (ItemPlacementState placement in EventsKeyMaps.EnumeratePlacements(state))
                    {
                        if ((!string.IsNullOrEmpty(effect.ItemKey) && EventsKeyMaps.ItemKeyMatches(placement, effect.ItemKey, context.Catalog)) ||
                            (string.IsNullOrEmpty(effect.ItemKey) && !string.IsNullOrEmpty(effect.ItemTypeKey) && EventsKeyMaps.ItemTypeMatches(placement, effect.ItemTypeKey, context.Catalog)))
                        {
                            return placement;
                        }
                    }
                }
            }
            return null;
        }

        private static void ApplyAttributeEffects(GameState state, EventAttributeEffectData effects)
        {
            if (effects == null || state.Player == null || state.Player.Attributes == null)
            {
                return;
            }
            if (effects.HasCharismaDelta)
            {
                state.Player.Attributes.Charisma = Clamp15(state.Player.Attributes.Charisma + effects.CharismaDelta);
            }
            if (effects.HasStreetSmartsDelta)
            {
                state.Player.Attributes.StreetSmarts = Clamp15(state.Player.Attributes.StreetSmarts + effects.StreetSmartsDelta);
            }
            if (effects.HasComposureDelta)
            {
                state.Player.Attributes.Cool = Clamp15(state.Player.Attributes.Cool + effects.ComposureDelta);
            }
            if (effects.HasCheatSkillDelta)
            {
                state.Player.CheatSkill = Clamp15(state.Player.CheatSkill + effects.CheatSkillDelta);
            }
        }

        private static void ApplyStaffEffects(GameState state, List<EventStaffEffectData> effects, EventsEffectContext context)
        {
            if (effects == null || state.Staff == null)
            {
                return;
            }

            for (int i = 0; i < effects.Count; i++)
            {
                EventStaffEffectData effect = effects[i];
                if (effect == null)
                {
                    continue;
                }

                bool isAny = string.Equals(effect.RoleKey, "any", StringComparison.OrdinalIgnoreCase);
                List<StaffMemberState> targets;
                if (isAny)
                {
                    // "any" + maas farki: tek kisi (zam isteyen el). Diger
                    // "any" etkileri tum personele (kalabaligin morali/nakdi).
                    if (effect.HasSalaryDeltaPerNight)
                    {
                        StaffMemberState best = FindBestStaff(state);
                        targets = best == null ? new List<StaffMemberState>() : new List<StaffMemberState> { best };
                    }
                    else
                    {
                        targets = new List<StaffMemberState>(state.Staff);
                    }
                }
                else
                {
                    StaffMemberState target = ResolveStaffTarget(state, effect, context);
                    targets = target == null ? new List<StaffMemberState>() : new List<StaffMemberState> { target };
                }

                string employment = (effect.Employment ?? "").ToLowerInvariant();
                if (employment == "hired" && targets.Count == 0 && !isAny)
                {
                    StaffMemberState hired = CreateHiredStaff(state, effect, context);
                    if (hired != null)
                    {
                        targets.Add(hired);
                    }
                }

                if (employment == "fired" || employment == "left")
                {
                    for (int t = 0; t < targets.Count; t++)
                    {
                        RemoveStaff(state, targets[t]);
                    }
                    continue;
                }

                for (int t = 0; t < targets.Count; t++)
                {
                    ApplyStaffDelta(targets[t], effect);
                }
            }
        }

        private static StaffMemberState ResolveStaffTarget(GameState state, EventStaffEffectData effect, EventsEffectContext context)
        {
            StaffMemberState contextTarget = EventsKeyMaps.FindStaffById(state, context.TargetStaffId);
            StaffRoleKind wanted;
            bool hasKind = EventsKeyMaps.TryStaffRoleKind(effect.RoleKey, out wanted);
            if (contextTarget != null &&
                ((hasKind && contextTarget.RoleKind == wanted) || contextTarget.RoleDefinitionId == effect.RoleKey))
            {
                return contextTarget;
            }

            for (int i = 0; i < state.Staff.Count; i++)
            {
                StaffMemberState member = state.Staff[i];
                if (member == null)
                {
                    continue;
                }
                if (member.RoleDefinitionId == effect.RoleKey || (hasKind && member.RoleKind == wanted))
                {
                    return member;
                }
            }
            return null;
        }

        private static StaffMemberState FindBestStaff(GameState state)
        {
            StaffMemberState best = null;
            for (int i = 0; i < state.Staff.Count; i++)
            {
                StaffMemberState member = state.Staff[i];
                if (member == null)
                {
                    continue;
                }
                if (best == null ||
                    member.Skill > best.Skill ||
                    (member.Skill == best.Skill && member.Loyalty > best.Loyalty))
                {
                    best = member;
                }
            }
            return best;
        }

        private static StaffMemberState CreateHiredStaff(GameState state, EventStaffEffectData effect, EventsEffectContext context)
        {
            StaffRoleKind kind;
            if (!EventsKeyMaps.TryStaffRoleKind(effect.RoleKey, out kind))
            {
                return null;
            }

            StaffMemberState member = new StaffMemberState();
            member.StaffId = BuildUniqueId(state, "event_hired_" + effect.RoleKey + "_");
            member.RoleKind = kind;
            member.AssignedVenueInstanceId = state.ActiveVenueInstanceId ?? "";
            member.DisplayName = "Hired " + effect.RoleKey;

            if (context.Catalog != null)
            {
                StaffRoleData role;
                if (context.Catalog.TryGetStaffRoleByKind(kind, out role))
                {
                    member.RoleDefinitionId = role.Id;
                    member.WagePerNight = role.WageMin > 0 ? role.WageMin : 30;
                }
                else if (context.Catalog.TryGetStaffRole(effect.RoleKey, out role))
                {
                    member.RoleDefinitionId = role.Id;
                    member.WagePerNight = role.WageMin > 0 ? role.WageMin : 30;
                }
            }
            if (string.IsNullOrEmpty(member.RoleDefinitionId))
            {
                member.RoleDefinitionId = effect.RoleKey;
            }
            if (effect.HasSalaryDeltaPerNight)
            {
                // Yeni ise alimda alan butun maas olarak yorumlanir.
                member.WagePerNight = Math.Max(0, effect.SalaryDeltaPerNight);
            }

            state.Staff.Add(member);
            return member;
        }

        private static string BuildUniqueId(GameState state, string prefix)
        {
            string baseId = prefix + state.NightNumber;
            string candidate = baseId + "_1";
            int suffix = 1;
            while (FindStaffByIdAny(state, candidate) != null)
            {
                suffix++;
                candidate = baseId + "_" + suffix;
            }
            return candidate;
        }

        private static StaffMemberState FindStaffByIdAny(GameState state, string staffId)
        {
            for (int i = 0; i < state.Staff.Count; i++)
            {
                if (state.Staff[i] != null && state.Staff[i].StaffId == staffId)
                {
                    return state.Staff[i];
                }
            }
            return null;
        }

        private static void ApplyStaffDelta(StaffMemberState member, EventStaffEffectData effect)
        {
            if (member == null)
            {
                return;
            }
            if (effect.HasMoraleDelta)
            {
                member.Morale = ClampInt100(member.Morale + effect.MoraleDelta);
            }
            if (effect.HasLoyaltyDelta)
            {
                member.Loyalty = Clamp15(member.Loyalty + effect.LoyaltyDelta);
            }
            if (effect.HasSkillDelta)
            {
                member.Skill = Clamp15(member.Skill + effect.SkillDelta);
            }
            if (effect.HasFatigueDelta)
            {
                member.Fatigue = ClampInt100(member.Fatigue + effect.FatigueDelta);
            }
            if (effect.HasSalaryDeltaPerNight && !IsNewHireSalaryAlreadyApplied(member, effect))
            {
                member.WagePerNight = Math.Max(0, member.WagePerNight + effect.SalaryDeltaPerNight);
            }
            StaffTrait trait;
            if (!string.IsNullOrEmpty(effect.HiddenTraitKey) && EventsKeyMaps.TryStaffTrait(effect.HiddenTraitKey, out trait))
            {
                member.HiddenTrait = trait;
            }
        }

        private static bool IsNewHireSalaryAlreadyApplied(StaffMemberState member, EventStaffEffectData effect)
        {
            // CreateHiredStaff maasi dogrudan yazar; ayni pakette tekrar
            // delta uygulanirsa cift sayim olur. Yeni kayitlar StaffId
            // onekiyle isaretlenir.
            return member.StaffId != null && member.StaffId.StartsWith("event_hired_") &&
                   string.Equals(effect.Employment, "hired", StringComparison.OrdinalIgnoreCase);
        }

        private static void RemoveStaff(GameState state, StaffMemberState member)
        {
            if (member == null)
            {
                return;
            }
            state.Staff.Remove(member);
            foreach (ItemPlacementState placement in EventsKeyMaps.EnumeratePlacements(state))
            {
                if (placement.AssignedDealerStaffId == member.StaffId)
                {
                    placement.AssignedDealerStaffId = "";
                }
            }
        }

        private static void ApplyCustomerEffects(GameState state, List<EventCustomerEffectData> effects)
        {
            if (effects == null)
            {
                return;
            }
            for (int i = 0; i < effects.Count; i++)
            {
                EventCustomerEffectData effect = effects[i];
                if (effect == null || string.IsNullOrEmpty(effect.CustomerRef))
                {
                    continue;
                }
                string refKey = effect.CustomerRef;
                // Contracts'ta kalici musteri kaydi yok; adapter bayrakla tasir.
                if (effect.HasBanned)
                {
                    if (effect.Banned) { EventsKeyMaps.SetFlag(state, "customer_banned_" + refKey, true, 1); }
                    else { EventsKeyMaps.ClearFlag(state, "customer_banned_" + refKey); }
                }
                if (effect.HasBecomesRegular)
                {
                    if (effect.BecomesRegular) { EventsKeyMaps.SetFlag(state, "customer_regular_" + refKey, true, 1); }
                    else { EventsKeyMaps.ClearFlag(state, "customer_regular_" + refKey); }
                }
                if (effect.HasVipStatus)
                {
                    if (effect.VipStatus) { EventsKeyMaps.SetFlag(state, "customer_vip_" + refKey, true, 1); }
                    else { EventsKeyMaps.ClearFlag(state, "customer_vip_" + refKey); }
                }
                CustomerArchetypeKind archetype;
                if (!string.IsNullOrEmpty(effect.ArchetypeKey) && EventsKeyMaps.TryArchetype(effect.ArchetypeKey, out archetype))
                {
                    EventsKeyMaps.SetFlag(state, "customer_archetype_" + refKey, true, (int)archetype);
                }
                if (effect.HasDebtIouAmount)
                {
                    EventsKeyMaps.SetFlag(state, "customer_iou_" + refKey, true, effect.DebtIouAmount);
                }
            }
        }

        private static void ApplyItemEffects(GameState state, List<EventItemEffectData> effects, EventsEffectContext context)
        {
            if (effects == null)
            {
                return;
            }
            for (int i = 0; i < effects.Count; i++)
            {
                EventItemEffectData effect = effects[i];
                if (effect == null)
                {
                    continue;
                }

                List<ItemPlacementState> matches = new List<ItemPlacementState>();
                ItemPlacementState contextTarget = EventsKeyMaps.FindPlacement(state, context.TargetPlacementId);
                foreach (ItemPlacementState placement in EventsKeyMaps.EnumeratePlacements(state))
                {
                    bool matchesKey = !string.IsNullOrEmpty(effect.ItemKey) &&
                                      EventsKeyMaps.ItemKeyMatches(placement, effect.ItemKey, context.Catalog);
                    bool matchesType = string.IsNullOrEmpty(effect.ItemKey) && !string.IsNullOrEmpty(effect.ItemTypeKey) &&
                                       EventsKeyMaps.ItemTypeMatches(placement, effect.ItemTypeKey, context.Catalog);
                    if (matchesKey || matchesType)
                    {
                        matches.Add(placement);
                    }
                }
                if (contextTarget != null && matches.Contains(contextTarget))
                {
                    matches = new List<ItemPlacementState> { contextTarget };
                }

                string acquiredKey = !string.IsNullOrEmpty(effect.ItemKey) ? effect.ItemKey : effect.ItemTypeKey;
                bool wantsAcquire = (effect.HasAcquired && effect.Acquired) || effect.HasCount ||
                                    (!string.IsNullOrEmpty(effect.QualityKey) && matches.Count == 0);
                if (matches.Count == 0)
                {
                    if (wantsAcquire && !string.IsNullOrEmpty(acquiredKey))
                    {
                        int count = effect.HasCount ? effect.Count : 1;
                        EventsKeyMaps.SetFlag(state, "item_acquired_" + acquiredKey, true, count);
                        ItemQuality quality;
                        if (!string.IsNullOrEmpty(effect.QualityKey) && EventsKeyMaps.TryItemQuality(effect.QualityKey, out quality))
                        {
                            EventsKeyMaps.SetFlag(state, "item_acquired_quality_" + acquiredKey, true, (int)quality);
                        }
                    }
                    if (effect.HasStolenOrigin && effect.StolenOrigin && !string.IsNullOrEmpty(acquiredKey))
                    {
                        EventsKeyMaps.SetFlag(state, "item_stolen_origin_" + acquiredKey, true, 1);
                    }
                    continue;
                }

                for (int m = 0; m < matches.Count; m++)
                {
                    ItemPlacementState placement = matches[m];
                    if (effect.HasDurabilityDelta)
                    {
                        placement.Durability = ClampInt100(placement.Durability + effect.DurabilityDelta);
                    }
                    if (effect.HasBroken)
                    {
                        placement.IsBroken = effect.Broken;
                    }
                    ItemQuality parsedQuality;
                    if (!string.IsNullOrEmpty(effect.QualityKey) && EventsKeyMaps.TryItemQuality(effect.QualityKey, out parsedQuality))
                    {
                        placement.Quality = parsedQuality;
                    }
                    if (effect.HasCalibrated)
                    {
                        if (effect.Calibrated)
                        {
                            EventsKeyMaps.SetFlag(state, "item_calibrated_" + placement.PlacementId, true, 1);
                            if (placement.GameKind == GameKind.Roulette)
                            {
                                EventsKeyMaps.ClearFlag(state, "roulette_drift_uncalibrated");
                                EventsKeyMaps.ClearFlag(state, "event_escalation_since_instant_roulette_wheel_drifting");
                            }
                        }
                        else
                        {
                            EventsKeyMaps.ClearFlag(state, "item_calibrated_" + placement.PlacementId);
                        }
                    }
                    if (effect.HasSkewed)
                    {
                        if (effect.Skewed) { EventsKeyMaps.SetFlag(state, "item_skewed_" + placement.PlacementId, true, 1); }
                        else { EventsKeyMaps.ClearFlag(state, "item_skewed_" + placement.PlacementId); }
                    }
                    if (effect.HasStolenOrigin && effect.StolenOrigin)
                    {
                        EventsKeyMaps.SetFlag(state, "item_stolen_origin_" + placement.PlacementId, true, 1);
                    }
                }

                if (wantsAcquire && !string.IsNullOrEmpty(acquiredKey))
                {
                    int count = effect.HasCount ? effect.Count : 1;
                    EventsKeyMaps.SetFlag(state, "item_acquired_" + acquiredKey, true, count);
                }
            }
        }

        private static void ApplyVenueEffects(GameState state, List<EventVenueEffectData> effects, EventsEffectContext context)
        {
            if (effects == null)
            {
                return;
            }
            VenueInstanceState venue = EventsKeyMaps.GetActiveVenue(state);
            for (int i = 0; i < effects.Count; i++)
            {
                EventVenueEffectData effect = effects[i];
                if (effect == null)
                {
                    continue;
                }

                string key = !string.IsNullOrEmpty(effect.RoomKey) ? effect.RoomKey : effect.VenueKey;
                List<RoomInstanceState> rooms = ResolveRooms(state, venue, key, context);

                if (venue != null && venue.Metrics != null)
                {
                    if (effect.HasAttractionDelta) { venue.Metrics.Attraction = Math.Max(0, venue.Metrics.Attraction + effect.AttractionDelta); }
                    if (effect.HasComfortDelta) { venue.Metrics.Comfort = Math.Max(0, venue.Metrics.Comfort + effect.ComfortDelta); }
                    if (effect.HasSecurityDelta) { venue.Metrics.Security = Math.Max(0, venue.Metrics.Security + effect.SecurityDelta); }
                }

                for (int r = 0; r < rooms.Count; r++)
                {
                    RoomInstanceState room = rooms[r];
                    string roomId = !string.IsNullOrEmpty(room.RoomInstanceId) ? room.RoomInstanceId : key;
                    if (effect.HasCleanlinessDelta)
                    {
                        FlagState flag = EventsKeyMaps.FindFlag(state, "room_cleanliness_" + roomId);
                        int current = flag == null ? 0 : flag.IntValue;
                        EventsKeyMaps.SetFlag(state, "room_cleanliness_" + roomId, true, current + effect.CleanlinessDelta);
                    }
                    if (effect.HasRoomClosedTonight)
                    {
                        if (effect.RoomClosedTonight) { EventsKeyMaps.SetFlag(state, "room_closed_" + roomId, true, 1); }
                        else { EventsKeyMaps.ClearFlag(state, "room_closed_" + roomId); }
                    }
                }

                if (effect.HasRentDeltaPerNight)
                {
                    FlagState flag = EventsKeyMaps.FindFlag(state, "rent_delta_per_night");
                    int current = flag == null ? 0 : flag.IntValue;
                    EventsKeyMaps.SetFlag(state, "rent_delta_per_night", true, current + effect.RentDeltaPerNight);
                }
                if (effect.HasOwned)
                {
                    if (effect.Owned) { EventsKeyMaps.SetFlag(state, "venue_owned", true, 1); }
                    else { EventsKeyMaps.ClearFlag(state, "venue_owned"); }
                }
            }
        }

        private static List<RoomInstanceState> ResolveRooms(GameState state, VenueInstanceState venue, string key, EventsEffectContext context)
        {
            List<RoomInstanceState> result = new List<RoomInstanceState>();
            if (venue == null || venue.Rooms == null)
            {
                return result;
            }

            if (key == "affected_room")
            {
                RoomInstanceState target = EventsKeyMaps.FindRoom(state, context.TargetRoomInstanceId);
                if (target != null)
                {
                    result.Add(target);
                }
                else if (venue.Rooms.Count > 0)
                {
                    result.Add(venue.Rooms[0]);
                }
                return result;
            }

            for (int i = 0; i < venue.Rooms.Count; i++)
            {
                if (EventsKeyMaps.RoomKeyMatches(venue.Rooms[i], key))
                {
                    result.Add(venue.Rooms[i]);
                }
            }
            return result;
        }

        private static void ApplyDebtEffects(GameState state, EventDebtEffectData debtEffect)
        {
            if (debtEffect == null || state.Debts == null || string.IsNullOrEmpty(debtEffect.LenderKey))
            {
                return;
            }

            DebtSource source;
            if (string.Equals(debtEffect.LenderKey, "bank", StringComparison.OrdinalIgnoreCase))
            {
                source = DebtSource.Bank;
            }
            else if (string.Equals(debtEffect.LenderKey, "loan_shark", StringComparison.OrdinalIgnoreCase))
            {
                source = DebtSource.LoanShark;
            }
            else
            {
                // jackpot_winner vb.: DebtSource enum'unda karsiligi yok;
                // IOU adapter bayragiyla tasinir (bkz. PR onerisi).
                EventsKeyMaps.SetFlag(state, "debt_iou_" + debtEffect.LenderKey, true, debtEffect.Amount);
                return;
            }

            if (debtEffect.Amount <= 0)
            {
                return;
            }

            DebtState debt = new DebtState();
            debt.DebtId = BuildUniqueDebtId(state, debtEffect.LenderKey);
            debt.Source = source;
            debt.Status = DebtStatus.Active;
            debt.Principal = debtEffect.Amount;
            debt.RemainingPrincipal = debtEffect.Amount;
            debt.TotalInterestRate = debtEffect.InterestRatePercent / 100f;
            debt.TermNights = debtEffect.DurationNights;
            debt.StartNight = state.NightNumber;
            // Vade semantiği WP7 DebtCalculator ile aynı: ilk taksit alındığı
            // gecenin sonunda ödenir (NextDueNight = StartNight); taksit tutarı
            // toplamın vadeye taban bölümü (son taksitte kalan kapanır).
            // Kayıt burada kurulur çünkü JSON tutar/faiz/vade ve net nakit
            // etkisi zaten pakettedir; WP7 CreateDebt neması (cash dağıtımı)
            // çift sayım yaratırdı.
            debt.NextDueNight = state.NightNumber;
            int total = (int)Math.Round(debtEffect.Amount * (1f + debt.TotalInterestRate));
            debt.InstallmentAmount = debtEffect.DurationNights > 0
                ? Math.Max(1, total / debtEffect.DurationNights)
                : total;
            debt.CollateralVenueInstanceId = state.ActiveVenueInstanceId ?? "";
            state.Debts.Add(debt);
        }

        private static string BuildUniqueDebtId(GameState state, string lenderKey)
        {
            string baseId = "event_debt_" + lenderKey + "_" + state.NightNumber;
            string candidate = baseId + "_1";
            int suffix = 1;
            while (DebtIdExists(state, candidate))
            {
                suffix++;
                candidate = baseId + "_" + suffix;
            }
            return candidate;
        }

        private static bool DebtIdExists(GameState state, string debtId)
        {
            for (int i = 0; i < state.Debts.Count; i++)
            {
                if (state.Debts[i] != null && state.Debts[i].DebtId == debtId)
                {
                    return true;
                }
            }
            return false;
        }

        private static void ApplyRivalEffects(GameState state, List<EventRivalEffectData> effects)
        {
            if (effects == null || state.Rivals == null)
            {
                return;
            }
            for (int i = 0; i < effects.Count; i++)
            {
                EventRivalEffectData effect = effects[i];
                if (effect == null || string.IsNullOrEmpty(effect.RivalKey))
                {
                    continue;
                }
                RivalState rival = null;
                for (int r = 0; r < state.Rivals.Count; r++)
                {
                    RivalState candidate = state.Rivals[r];
                    if (candidate != null && (candidate.RivalId == effect.RivalKey || candidate.DisplayName == effect.RivalKey))
                    {
                        rival = candidate;
                        break;
                    }
                }
                if (rival == null)
                {
                    EventsKeyMaps.SetFlag(state, "rival_unknown_" + effect.RivalKey, true, 1);
                    continue;
                }
                if (effect.HasReputationDelta)
                {
                    rival.Reputation = Clamp100(rival.Reputation + effect.ReputationDelta);
                }
                if (effect.HasAttractionDelta)
                {
                    rival.Attraction = Math.Max(0f, rival.Attraction + effect.AttractionDelta);
                }
                if (effect.HasRelationDelta)
                {
                    FlagState flag = EventsKeyMaps.FindFlag(state, "rival_relation_" + rival.RivalId);
                    int current = flag == null ? 0 : flag.IntValue;
                    EventsKeyMaps.SetFlag(state, "rival_relation_" + rival.RivalId, true, current + effect.RelationDelta);
                }
            }
        }

        private static float Clamp100(float value)
        {
            if (value < 0f) { return 0f; }
            if (value > 100f) { return 100f; }
            return value;
        }

        private static int ClampInt100(int value)
        {
            if (value < 0) { return 0; }
            if (value > 100) { return 100; }
            return value;
        }

        private static int Clamp15(int value)
        {
            if (value < 1) { return 1; }
            if (value > 5) { return 5; }
            return value;
        }
    }
}

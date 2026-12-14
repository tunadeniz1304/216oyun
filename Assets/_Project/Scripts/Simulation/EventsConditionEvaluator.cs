using System.Collections.Generic;
using HouseEdge.Core.Contracts;

namespace HouseEdge.Simulation
{
    // Kosul degerlendirici (saf). Semantik (content/events/README):
    //  - Araliklar kapsayicidir; null esik = sinir yok.
    //  - Basamak 0 = sokak fazi. Aktif basamak EventsKeyMaps.GetActiveTier.
    //  - requiredItems / requiredRooms / requiredFlags: listesindeki HER
    //    oge bulunmali (AND). requiredStaffRoles: listedeki rollerden en az
    //    biri bulunmali (ornek: ayni anda krupiye+garson+fedai zorunlu degil;
    //    tekil "dealer" entekiller ayni davraniri verir).
    //  - requiredAnyOf: gruplar arasi OR; grup Ici liste AND degil, ayni
    //    "en az bir eslesme" yorumuyla degerlendirilir.
    //  - satisfaction esikleri TonightSatisfaction'a uygulanir.
    public static class EventsConditionEvaluator
    {
        public static bool CanTrigger(ExtendedEventDefinitionData definition, GameState state, IContentCatalog catalog)
        {
            return CanTrigger(definition, state, catalog, null, null);
        }

        public static bool CanTrigger(ExtendedEventDefinitionData definition, GameState state, IContentCatalog catalog, NightSimulationState sim)
        {
            return CanTrigger(definition, state, catalog, sim, null);
        }

        public static bool CanTrigger(
            ExtendedEventDefinitionData definition,
            GameState state,
            IContentCatalog catalog,
            NightSimulationState sim,
            EventConditionContext context)
        {
            if (definition == null || state == null)
            {
                return false;
            }
            EventConditionData condition = definition.Condition ?? new EventConditionData();
            return EvaluateCondition(condition, state, catalog, sim, context);
        }

        public static bool CanUseChoice(ExtendedEventChoiceData choice, GameState state, IContentCatalog catalog)
        {
            if (choice == null || state == null)
            {
                return false;
            }
            if (choice.Requirements == null)
            {
                return true;
            }
            return EvaluateCondition(choice.Requirements, state, catalog, null, null);
        }

        public static bool EvaluateCondition(
            EventConditionData condition,
            GameState state,
            IContentCatalog catalog,
            NightSimulationState sim,
            EventConditionContext context)
        {
            if (condition == null)
            {
                return true;
            }
            if (state == null)
            {
                return false;
            }

            int tier = EventsKeyMaps.GetActiveTier(state);
            if (condition.HasMinTier && tier < condition.MinTier)
            {
                return false;
            }
            if (condition.HasMaxTier && tier > condition.MaxTier)
            {
                return false;
            }
            if (condition.HasNightMin && state.NightNumber < condition.NightMin)
            {
                return false;
            }
            if (condition.HasNightMax && state.NightNumber > condition.NightMax)
            {
                return false;
            }

            if (!CheckRange(condition.HasCashMin, condition.CashMin, condition.HasCashMax, condition.CashMax, state.Resources.Cash))
            {
                return false;
            }
            if (!CheckRange(condition.HasReputationMin, condition.ReputationMin, condition.HasReputationMax, condition.ReputationMax, state.Resources.Reputation))
            {
                return false;
            }
            if (!CheckRange(condition.HasHeatMin, condition.HeatMin, condition.HasHeatMax, condition.HeatMax, state.Resources.Heat))
            {
                return false;
            }
            if (!CheckRange(condition.HasTrustMin, condition.TrustMin, condition.HasTrustMax, condition.TrustMax, state.Resources.CustomerTrust))
            {
                return false;
            }
            if (!CheckRange(condition.HasSatisfactionMin, condition.SatisfactionMin, condition.HasSatisfactionMax, condition.SatisfactionMax, state.Resources.TonightSatisfaction))
            {
                return false;
            }
            if (!CheckRange(condition.HasCommissionerRelationMin, condition.CommissionerRelationMin, condition.HasCommissionerRelationMax, condition.CommissionerRelationMax, state.Secondary.CommissionerRelation))
            {
                return false;
            }
            if (condition.HasCreditScoreMin && state.Secondary.CreditScore < condition.CreditScoreMin)
            {
                return false;
            }
            if (condition.HasCreditScoreMax && state.Secondary.CreditScore > condition.CreditScoreMax)
            {
                return false;
            }

            if (condition.HasDebtCondition && EventsKeyMaps.HasActiveDebt(state) != condition.HasDebt)
            {
                return false;
            }

            for (int i = 0; i < condition.RequiredItems.Count; i++)
            {
                if (!EventsKeyMaps.HasItem(state, condition.RequiredItems[i], catalog))
                {
                    return false;
                }
            }
            for (int i = 0; i < condition.RequiredRooms.Count; i++)
            {
                if (!EventsKeyMaps.HasRoom(state, condition.RequiredRooms[i]))
                {
                    return false;
                }
            }
            if (condition.RequiredStaffRoles != null && condition.RequiredStaffRoles.Count > 0 &&
                !EventsKeyMaps.HasAnyStaffRole(state, condition.RequiredStaffRoles))
            {
                return false;
            }
            for (int i = 0; i < condition.RequiredItemTypes.Count; i++)
            {
                if (!EventsKeyMaps.HasItemType(state, condition.RequiredItemTypes[i], catalog))
                {
                    return false;
                }
            }
            for (int i = 0; i < condition.RequiredFlags.Count; i++)
            {
                if (!EventsKeyMaps.GetFlag(state, condition.RequiredFlags[i]))
                {
                    return false;
                }
            }
            for (int i = 0; i < condition.ForbiddenFlags.Count; i++)
            {
                if (EventsKeyMaps.GetFlag(state, condition.ForbiddenFlags[i]))
                {
                    return false;
                }
            }
            for (int i = 0; i < condition.RequiredAttributes.Count; i++)
            {
                EventAttributeRequirementData requirement = condition.RequiredAttributes[i];
                if (requirement != null &&
                    EventsKeyMaps.GetAttributeValue(state, requirement.AttributeKey) < requirement.MinValue)
                {
                    return false;
                }
            }

            // Anlik olaya ozel kapilar.
            for (int i = 0; i < condition.RequiredStaffRolesAbsent.Count; i++)
            {
                if (EventsKeyMaps.HasStaffOnDuty(state, condition.RequiredStaffRolesAbsent[i]))
                {
                    return false;
                }
            }

            if (!EvaluateAnyOf(condition.RequiredAnyOf, state, catalog))
            {
                return false;
            }

            if (condition.HasItemDurabilityMax)
            {
                bool found = false;
                foreach (ItemPlacementState placement in EventsKeyMaps.EnumeratePlacements(state))
                {
                    if (!MatchesRequiredItemScope(placement, condition, catalog))
                    {
                        continue;
                    }
                    if (placement.Durability <= condition.ItemDurabilityMax)
                    {
                        found = true;
                        break;
                    }
                }
                if (!found)
                {
                    return false;
                }
            }

            if (condition.RequiresCapacityFull && !IsCapacityFull(state, sim, catalog, context))
            {
                return false;
            }
            if (condition.RequiresRiggedItemInPlay && !HasRiggedItemInPlay(state))
            {
                return false;
            }
            if (condition.RequiresHighAlcoholSales && !HasHighAlcoholSales(state, sim, context))
            {
                return false;
            }

            return true;
        }

        public static float GetEffectiveWeight(ExtendedEventDefinitionData definition, GameState state, NightSimulationState sim, EventConditionContext context)
        {
            if (definition == null || definition.Weight <= 0f)
            {
                return 0f;
            }
            float weight = definition.Weight;
            EventConditionData condition = definition.Condition;
            if (condition != null && condition.HasStormyNightChanceMultiplier && IsStormyNight(state, context))
            {
                weight *= condition.StormyNightChanceMultiplier;
            }
            return weight;
        }

        public static bool IsStormyNight(GameState state, EventConditionContext context)
        {
            if (context != null && context.HasIsStormyNight)
            {
                return context.IsStormyNight;
            }
            return EventsKeyMaps.IsStormyNight(state);
        }

        public static bool IsCapacityFull(GameState state, NightSimulationState sim, IContentCatalog catalog, EventConditionContext context)
        {
            if (context != null && context.HasIsCapacityFull)
            {
                return context.IsCapacityFull;
            }
            if (sim == null)
            {
                return false;
            }

            VenueInstanceState venue = EventsKeyMaps.GetActiveVenue(state);
            int capacity = 0;
            if (venue != null && venue.Metrics != null)
            {
                capacity = venue.Metrics.Capacity;
            }
            if (capacity <= 0 && catalog != null)
            {
                foreach (ItemPlacementState placement in EventsKeyMaps.EnumeratePlacements(state))
                {
                    ItemDefinitionData item;
                    if (catalog.TryGetItem(placement.ItemDefinitionId, out item))
                    {
                        capacity += item.Capacity;
                    }
                }
            }
            return capacity > 0 && sim.CustomersArrived >= capacity;
        }

        public static bool HasRiggedItemInPlay(GameState state)
        {
            foreach (ItemPlacementState placement in EventsKeyMaps.EnumeratePlacements(state))
            {
                if (placement.IsRigged && !placement.IsBroken)
                {
                    return true;
                }
            }
            return false;
        }

        public static bool HasHighAlcoholSales(GameState state, NightSimulationState sim, EventConditionContext context)
        {
            if (context != null && context.HasHighAlcoholSalesFlag)
            {
                return context.HighAlcoholSales;
            }
            // Varsayilan turetim: gecede bar geliri varsa yuksek alkol satisi.
            // Esik Balance'da sabitlenince burasi ona baglanacak (bkz. PR notu).
            return sim != null && sim.DrinkRevenue > 0;
        }

        private static bool EvaluateAnyOf(EventAnyOfConditionData anyOf, GameState state, IContentCatalog catalog)
        {
            if (anyOf == null)
            {
                return true;
            }

            bool hasAnyCriterion =
                (anyOf.RequiredItems != null && anyOf.RequiredItems.Count > 0) ||
                (anyOf.RequiredRooms != null && anyOf.RequiredRooms.Count > 0) ||
                (anyOf.RequiredStaffRoles != null && anyOf.RequiredStaffRoles.Count > 0) ||
                (anyOf.RequiredFlags != null && anyOf.RequiredFlags.Count > 0) ||
                (anyOf.RequiredAttributes != null && anyOf.RequiredAttributes.Count > 0);
            if (!hasAnyCriterion)
            {
                return true;
            }

            for (int i = 0; i < anyOf.RequiredItems.Count; i++)
            {
                if (EventsKeyMaps.HasItem(state, anyOf.RequiredItems[i], catalog))
                {
                    return true;
                }
            }
            for (int i = 0; i < anyOf.RequiredRooms.Count; i++)
            {
                if (EventsKeyMaps.HasRoom(state, anyOf.RequiredRooms[i]))
                {
                    return true;
                }
            }
            if (EventsKeyMaps.HasAnyStaffRole(state, anyOf.RequiredStaffRoles))
            {
                return true;
            }
            for (int i = 0; i < anyOf.RequiredFlags.Count; i++)
            {
                if (EventsKeyMaps.GetFlag(state, anyOf.RequiredFlags[i]))
                {
                    return true;
                }
            }
            for (int i = 0; i < anyOf.RequiredAttributes.Count; i++)
            {
                EventAttributeRequirementData requirement = anyOf.RequiredAttributes[i];
                if (requirement != null &&
                    EventsKeyMaps.GetAttributeValue(state, requirement.AttributeKey) >= requirement.MinValue)
                {
                    return true;
                }
            }
            return false;
        }

        private static bool MatchesRequiredItemScope(ItemPlacementState placement, EventConditionData condition, IContentCatalog catalog)
        {
            bool anyScope = (condition.RequiredItems != null && condition.RequiredItems.Count > 0) ||
                            (condition.RequiredItemTypes != null && condition.RequiredItemTypes.Count > 0);
            if (!anyScope)
            {
                return true;
            }
            for (int i = 0; i < condition.RequiredItems.Count; i++)
            {
                if (EventsKeyMaps.ItemKeyMatches(placement, condition.RequiredItems[i], catalog))
                {
                    return true;
                }
            }
            for (int i = 0; i < condition.RequiredItemTypes.Count; i++)
            {
                if (EventsKeyMaps.ItemTypeMatches(placement, condition.RequiredItemTypes[i], catalog))
                {
                    return true;
                }
            }
            return false;
        }

        private static bool CheckRange(bool hasMin, float min, bool hasMax, float max, float value)
        {
            if (hasMin && value < min)
            {
                return false;
            }
            if (hasMax && value > max)
            {
                return false;
            }
            return true;
        }
    }
}

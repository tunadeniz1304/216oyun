using System;
using System.Collections.Generic;
using HouseEdge.Core.Contracts;

namespace HouseEdge.Simulation
{
    // ExtendedEventDefinitionData <-> Contracts/EventDefinitionData adapter.
    //
    // Contracts DTO'su JSON'un kayıplı alt kümesidir:
    //  - staff/item/venue/debt/attribute/rival/customer efektleri, çoklu koşul
    //    bayrakları ve requiredAnyOf DTO'da yoktur; DTO dönüşümünde yalnızca
    //    skaler kaynak efektleri (cashPercent dahil) ve ilk bayrak/rol/oda
    //    taşınır. Motorun tamamı Extended modelle çalışır.
    //  - Karar seçimlerinin JSON'da id'si yoktur; sözleşmedeki Id alanı için
    //    "choice_1", "choice_2", ... üretilir (sıra tabanlı, deterministik).
    public static class EventsDefinitionMapper
    {
        public static EventDefinitionData ToContractData(ExtendedEventDefinitionData ext)
        {
            if (ext == null)
            {
                return null;
            }

            EventDefinitionData data = new EventDefinitionData();
            data.Id = ext.Id ?? "";
            data.TitleEn = ext.TitleEn ?? "";
            data.BodyEn = !string.IsNullOrEmpty(ext.BodyEn) ? ext.BodyEn : (ext.DescriptionEn ?? "");
            data.SpeakerNameEn = ext.SpeakerNameEn ?? "";
            data.PortraitId = ext.PortraitId ?? "";
            data.IconId = ext.IconId ?? "";
            data.Kind = ext.Kind;
            data.Timing = ext.Timing;
            data.Incident = ext.Incident;
            data.Wave = ext.Wave;
            data.MinTier = ext.MinTier;
            data.MaxTier = ext.MaxTier;
            data.Weight = ext.Weight;
            data.CooldownNights = ext.CooldownNights;
            data.HasTargetItemCategory = ext.HasTargetItemCategory;
            data.TargetItemCategory = ext.TargetItemCategory;
            data.TargetGameKind = ext.TargetGameKind;
            data.HasAutoResolveStaffRole = ext.HasAutoResolveStaffRole;
            data.AutoResolveStaffRoleKind = ext.AutoResolveStaffRoleKind;
            data.EscalatesToEventId = ext.EscalatesToEventId ?? "";
            data.EscalationSeconds = ext.EscalationSeconds;
            data.Choices = new List<EventChoiceData>();

            if (ext.Condition != null && ext.Condition.RequiredFlags != null && ext.Condition.RequiredFlags.Count > 0)
            {
                data.HasRequiredFlag = true;
                data.RequiredFlagKey = ext.Condition.RequiredFlags[0];
                data.RequiredFlagValue = true;
            }

            if (ext.Choices != null && ext.Choices.Count > 0)
            {
                for (int i = 0; i < ext.Choices.Count; i++)
                {
                    data.Choices.Add(ToContractChoice(ext.Choices[i]));
                }
            }
            else if (ext.Kind == EventKind.Instant && ext.ActionEffects != null)
            {
                EventChoiceData choice = new EventChoiceData();
                choice.Id = "action";
                choice.LabelEn = ext.ActionLabelEn ?? "";
                choice.Effects = ToContractEffects(ext.ActionEffects);
                data.Choices.Add(choice);
            }

            return data;
        }

        public static EventChoiceData ToContractChoice(ExtendedEventChoiceData extChoice)
        {
            if (extChoice == null)
            {
                return null;
            }

            EventChoiceData choice = new EventChoiceData();
            choice.Id = extChoice.Id ?? "";
            choice.LabelEn = extChoice.LabelEn ?? "";
            choice.OutcomeTextEn = extChoice.OutcomeTextEn ?? "";
            choice.HasSuccessChance = extChoice.HasSuccessChance;
            choice.SuccessChance = extChoice.SuccessChance;
            choice.Effects = ToContractEffects(extChoice.Effects);

            if (extChoice.Effects != null && extChoice.Effects.FlagsSet != null && extChoice.Effects.FlagsSet.Count > 0)
            {
                choice.SetFlagKey = extChoice.Effects.FlagsSet[0];
                choice.SetFlagValue = true;
            }

            EventConditionData req = extChoice.Requirements;
            if (req != null)
            {
                if (req.RequiredFlags != null && req.RequiredFlags.Count > 0)
                {
                    choice.HasRequirement = true;
                    choice.RequirementFlagKey = req.RequiredFlags[0];
                    choice.RequirementFlagValue = true;
                }
                if (req.RequiredStaffRoles != null && req.RequiredStaffRoles.Count > 0)
                {
                    choice.HasRequirement = true;
                    choice.RequiredStaffRoleId = req.RequiredStaffRoles[0];
                }
                if (req.RequiredRooms != null && req.RequiredRooms.Count > 0)
                {
                    choice.HasRequirement = true;
                    choice.RequiredRoomId = req.RequiredRooms[0];
                }
            }
            return choice;
        }

        public static List<ResourceEffectData> ToContractEffects(EventEffectBundleData bundle)
        {
            List<ResourceEffectData> result = new List<ResourceEffectData>();
            if (bundle == null)
            {
                return result;
            }

            AddScalar(result, ResourceKind.Cash, bundle.HasCash, bundle.Cash);
            AddScalar(result, ResourceKind.Reputation, bundle.HasReputation, bundle.Reputation);
            AddScalar(result, ResourceKind.Heat, bundle.HasHeat, bundle.Heat);
            AddScalar(result, ResourceKind.Satisfaction, bundle.HasSatisfaction, bundle.Satisfaction);
            AddScalar(result, ResourceKind.CustomerTrust, bundle.HasTrust, bundle.Trust);
            AddScalar(result, ResourceKind.CommissionerRelation, bundle.HasCommissionerRelation, bundle.CommissionerRelation);
            AddScalar(result, ResourceKind.CreditScore, bundle.HasCreditScore, bundle.CreditScore);
            AddScalar(result, ResourceKind.Prestige, bundle.HasPrestige, bundle.Prestige);
            if (bundle.HasCashPercent)
            {
                ResourceEffectData percentEffect = new ResourceEffectData();
                percentEffect.Resource = ResourceKind.Cash;
                percentEffect.Amount = 0f;
                percentEffect.CashPercent = bundle.CashPercent;
                result.Add(percentEffect);
            }
            return result;
        }

        private static void AddScalar(List<ResourceEffectData> list, ResourceKind kind, bool has, float amount)
        {
            if (!has)
            {
                return;
            }
            ResourceEffectData effect = new ResourceEffectData();
            effect.Resource = kind;
            effect.Amount = amount;
            list.Add(effect);
        }

        public static EventEffectBundleData BundleFromContractEffects(IReadOnlyList<ResourceEffectData> effects)
        {
            EventEffectBundleData bundle = new EventEffectBundleData();
            if (effects == null)
            {
                return bundle;
            }
            for (int i = 0; i < effects.Count; i++)
            {
                ResourceEffectData effect = effects[i];
                if (effect == null)
                {
                    continue;
                }
                switch (effect.Resource)
                {
                    case ResourceKind.Cash:
                        if (effect.CashPercent != 0f)
                        {
                            bundle.HasCashPercent = true;
                            bundle.CashPercent += effect.CashPercent;
                        }
                        else
                        {
                            bundle.HasCash = true;
                            bundle.Cash += effect.Amount;
                        }
                        break;
                    case ResourceKind.Reputation: bundle.HasReputation = true; bundle.Reputation += effect.Amount; break;
                    case ResourceKind.Heat: bundle.HasHeat = true; bundle.Heat += effect.Amount; break;
                    case ResourceKind.Satisfaction: bundle.HasSatisfaction = true; bundle.Satisfaction += effect.Amount; break;
                    case ResourceKind.CustomerTrust: bundle.HasTrust = true; bundle.Trust += effect.Amount; break;
                    case ResourceKind.CommissionerRelation: bundle.HasCommissionerRelation = true; bundle.CommissionerRelation += effect.Amount; break;
                    case ResourceKind.CreditScore: bundle.HasCreditScore = true; bundle.CreditScore += (int)effect.Amount; break;
                    case ResourceKind.Prestige: bundle.HasPrestige = true; bundle.Prestige += (int)effect.Amount; break;
                }
            }
            return bundle;
        }

        // SOzlesme DTO'sunu extended modele en-iyi-caba ile cevirir (registry
        // yokken IEventSelector sozlesme yolu + katalogdan gelen olaylar icin).
        public static ExtendedEventDefinitionData FromContractData(EventDefinitionData data)
        {
            if (data == null)
            {
                return null;
            }

            ExtendedEventDefinitionData ext = new ExtendedEventDefinitionData();
            ext.Id = data.Id ?? "";
            ext.TitleEn = data.TitleEn ?? "";
            ext.BodyEn = data.BodyEn ?? "";
            ext.SpeakerNameEn = data.SpeakerNameEn ?? "";
            ext.PortraitId = data.PortraitId ?? "";
            ext.IconId = data.IconId ?? "";
            ext.Kind = data.Kind;
            ext.Timing = data.Timing;
            ext.Incident = data.Incident;
            ext.Wave = data.Wave;
            ext.MinTier = data.MinTier;
            ext.MaxTier = data.MaxTier;
            ext.Weight = data.Weight;
            ext.CooldownNights = data.CooldownNights;
            ext.HasTargetItemCategory = data.HasTargetItemCategory;
            ext.TargetItemCategory = data.TargetItemCategory;
            ext.TargetGameKind = data.TargetGameKind;
            ext.HasAutoResolveStaffRole = data.HasAutoResolveStaffRole;
            ext.AutoResolveStaffRoleKind = data.AutoResolveStaffRoleKind;
            if (data.HasAutoResolveStaffRole)
            {
                ext.AutoResolveStaffRoleKey = EventsKeyMaps.StaffRoleKey(data.AutoResolveStaffRoleKind);
            }
            ext.EscalatesToEventId = data.EscalatesToEventId ?? "";
            ext.EscalationSeconds = data.EscalationSeconds;

            ext.Condition = new EventConditionData();
            ext.Condition.HasMinTier = true;
            ext.Condition.MinTier = data.MinTier;
            ext.Condition.HasMaxTier = true;
            ext.Condition.MaxTier = data.MaxTier;
            if (data.HasRequiredFlag && !string.IsNullOrEmpty(data.RequiredFlagKey) && data.RequiredFlagValue)
            {
                ext.Condition.RequiredFlags.Add(data.RequiredFlagKey);
            }

            ext.Choices = new List<ExtendedEventChoiceData>();
            if (data.Choices != null)
            {
                for (int i = 0; i < data.Choices.Count; i++)
                {
                    EventChoiceData source = data.Choices[i];
                    if (source == null)
                    {
                        continue;
                    }
                    ExtendedEventChoiceData choice = new ExtendedEventChoiceData();
                    choice.Id = source.Id ?? "";
                    choice.LabelEn = source.LabelEn ?? "";
                    choice.OutcomeTextEn = source.OutcomeTextEn ?? "";
                    choice.HasSuccessChance = source.HasSuccessChance;
                    choice.SuccessChance = source.SuccessChance;
                    choice.Effects = BundleFromContractEffects(source.Effects);
                    if (!string.IsNullOrEmpty(source.SetFlagKey) && source.SetFlagValue)
                    {
                        choice.Effects.FlagsSet.Add(source.SetFlagKey);
                    }
                    if (source.HasRequirement)
                    {
                        choice.Requirements = new EventConditionData();
                        if (!string.IsNullOrEmpty(source.RequirementFlagKey) && source.RequirementFlagValue)
                        {
                            choice.Requirements.RequiredFlags.Add(source.RequirementFlagKey);
                        }
                        if (!string.IsNullOrEmpty(source.RequiredStaffRoleId))
                        {
                            choice.Requirements.RequiredStaffRoles.Add(source.RequiredStaffRoleId);
                        }
                        if (!string.IsNullOrEmpty(source.RequiredRoomId))
                        {
                            choice.Requirements.RequiredRooms.Add(source.RequiredRoomId);
                        }
                    }
                    ext.Choices.Add(choice);
                }
            }

            if (data.Kind == EventKind.Instant && ext.Choices.Count > 0)
            {
                ext.ActionLabelEn = ext.Choices[0].LabelEn;
                ext.ActionEffects = ext.Choices[0].Effects;
            }
            return ext;
        }

        public static IncidentKind IncidentForEventId(string eventId)
        {
            switch (eventId ?? "")
            {
                case "instant_machine_breakdown": return IncidentKind.MachineBreakdown;
                case "instant_roulette_wheel_drifting": return IncidentKind.RouletteCalibration;
                case "instant_power_outage": return IncidentKind.ElectricOutage;
                case "instant_plumbing_burst": return IncidentKind.PlumbingBurst;
                case "instant_mess_on_the_floor": return IncidentKind.Dirtiness;
                case "instant_queue_at_the_door": return IncidentKind.DoorQueue;
                case "instant_drunken_customer": return IncidentKind.DrunkCustomer;
                case "instant_fight_starting": return IncidentKind.FightStarting;
                case "instant_cheater_suspected": return IncidentKind.CheatSuspect;
                case "instant_plainclothes_officer_spotted": return IncidentKind.UndercoverSpotted;
                case "instant_vip_arrived": return IncidentKind.VipArrived;
                case "instant_jackpot": return IncidentKind.Jackpot;
                case "instant_robbery_attempt": return IncidentKind.RobberyAttempt;
                default: return IncidentKind.None;
            }
        }

        public static string SpeakerNameForPortrait(string portraitKey)
        {
            switch (portraitKey ?? "")
            {
                case "kara_necmi": return "Kara Necmi";
                case "commissioner_haydar": return "Commissioner Haydar";
                case "tefeci_riza": return "Tefeci Riza";
                case "hasan_amca": return "Hasan Amca";
                default: return "";
            }
        }

        // JSON auto.noteEn metinlerinden turetilen hazirlik (otomatik cozum)
        // eslemesi. Sozlesmede karsi alan yok; anahtarlar README sozlugunden.
        public static void AutoResolveForEventId(string eventId, out string staffRoleKey, out string itemKey)
        {
            staffRoleKey = "";
            itemKey = "";
            switch (eventId ?? "")
            {
                case "instant_machine_breakdown": staffRoleKey = "technician"; break;
                case "instant_drunken_customer": staffRoleKey = "bouncer"; break;
                case "instant_fight_starting": staffRoleKey = "bouncer"; break;
                case "instant_robbery_attempt": staffRoleKey = "bouncer"; break;
                case "instant_power_outage": itemKey = "generator"; break;
                case "instant_jackpot": break; // Sistem aksiyonu; rol/esya yok.
                default: break;
            }
        }

        public static void TargetForEventId(string eventId, out bool hasTargetItemCategory, out ItemCategory category, out GameKind gameKind)
        {
            hasTargetItemCategory = false;
            category = ItemCategory.None;
            gameKind = GameKind.None;
            switch (eventId ?? "")
            {
                case "instant_machine_breakdown":
                    hasTargetItemCategory = true;
                    category = ItemCategory.Game;
                    break;
                case "instant_roulette_wheel_drifting":
                    gameKind = GameKind.Roulette;
                    break;
                case "instant_jackpot":
                    gameKind = GameKind.Slot;
                    break;
                default:
                    break;
            }
        }
    }
}

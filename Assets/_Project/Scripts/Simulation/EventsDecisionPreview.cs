using System;
using System.Collections.Generic;
using System.Globalization;
using HouseEdge.Core.Contracts;

namespace HouseEdge.Simulation
{
    /// <summary>Seçenek butonundaki tek etki önizleme öğesi (ikon etiketi + işaretli değer).</summary>
    public class DecisionEffectPreviewEntry
    {
        public ResourceKind Resource = ResourceKind.Cash;
        public string Label = "";
        public string SignedText = "";
        public bool IsPositive = true;
        public float Amount = 0f;
    }

    /// <summary>
    /// Karar kartı seçenek önizlemesi ve gereksinim nedeni (saf). Önizleme
    /// paketin skaler kaynak etkilerini sırasıyla gösterir: nakit, ısı,
    /// itibar, güven, memnuniyet, komiser, kredi, prestij. Gereksinim kapısı
    /// <see cref="EventsConditionEvaluator.CanUseChoice"/> ile aynı kuralları
    /// kullanır; neden metni ilk tutmayan koşulu oyuncunun anlayacağı dille söyler.
    /// </summary>
    public static class DecisionEffectPreview
    {
        public static List<DecisionEffectPreviewEntry> BuildEntries(EventEffectBundleData bundle)
        {
            List<DecisionEffectPreviewEntry> entries = new List<DecisionEffectPreviewEntry>();
            if (bundle == null)
            {
                return entries;
            }

            if (bundle.HasCashPercent && bundle.CashPercent != 0f)
            {
                AddEntry(entries, ResourceKind.Cash, EffectLabel(ResourceKind.Cash),
                    FormatSignedPercent(bundle.CashPercent), bundle.CashPercent);
            }
            if (bundle.HasCash)
            {
                AddEntry(entries, ResourceKind.Cash, EffectLabel(ResourceKind.Cash),
                    FormatScalarDelta(ResourceKind.Cash, bundle.Cash), bundle.Cash);
            }
            if (bundle.HasHeat)
            {
                AddEntry(entries, ResourceKind.Heat, EffectLabel(ResourceKind.Heat),
                    FormatScalarDelta(ResourceKind.Heat, bundle.Heat), bundle.Heat);
            }
            if (bundle.HasReputation)
            {
                AddEntry(entries, ResourceKind.Reputation, EffectLabel(ResourceKind.Reputation),
                    FormatScalarDelta(ResourceKind.Reputation, bundle.Reputation), bundle.Reputation);
            }
            if (bundle.HasTrust)
            {
                AddEntry(entries, ResourceKind.CustomerTrust, EffectLabel(ResourceKind.CustomerTrust),
                    FormatScalarDelta(ResourceKind.CustomerTrust, bundle.Trust), bundle.Trust);
            }
            if (bundle.HasSatisfaction)
            {
                AddEntry(entries, ResourceKind.Satisfaction, EffectLabel(ResourceKind.Satisfaction),
                    FormatScalarDelta(ResourceKind.Satisfaction, bundle.Satisfaction), bundle.Satisfaction);
            }
            if (bundle.HasCommissionerRelation)
            {
                AddEntry(entries, ResourceKind.CommissionerRelation, EffectLabel(ResourceKind.CommissionerRelation),
                    FormatScalarDelta(ResourceKind.CommissionerRelation, bundle.CommissionerRelation), bundle.CommissionerRelation);
            }
            if (bundle.HasCreditScore)
            {
                AddEntry(entries, ResourceKind.CreditScore, EffectLabel(ResourceKind.CreditScore),
                    FormatScalarDelta(ResourceKind.CreditScore, bundle.CreditScore), bundle.CreditScore);
            }
            if (bundle.HasPrestige)
            {
                AddEntry(entries, ResourceKind.Prestige, EffectLabel(ResourceKind.Prestige),
                    FormatScalarDelta(ResourceKind.Prestige, bundle.Prestige), bundle.Prestige);
            }
            return entries;
        }

        /// <summary>
        /// Karar ve anlik olay etkileri icin ortak kaynak etiketi ve olcekli
        /// isaretli deger (HUD/rapor olcegi): Reputation 0-5 yildiz puan?
        /// (ham 0-100 * 5/100), Heat/Customer Trust yuzde, Satisfaction /
        /// Commissioner relation / Credit score / Prestige /100 veya puan.
        /// </summary>
        public static string EffectLabel(ResourceKind resource)
        {
            switch (resource)
            {
                case ResourceKind.Cash: return "Cash";
                case ResourceKind.Heat: return "Heat";
                case ResourceKind.Reputation: return "Reputation";
                case ResourceKind.CustomerTrust: return "Customer Trust";
                case ResourceKind.Satisfaction: return "Guest satisfaction";
                case ResourceKind.CommissionerRelation: return "Commissioner relation";
                case ResourceKind.CreditScore: return "Credit score";
                case ResourceKind.Prestige: return "Prestige";
                default: return "";
            }
        }

        public static string FormatScalarDelta(ResourceKind resource, float amount)
        {
            switch (resource)
            {
                case ResourceKind.Cash: return FormatSignedCash(amount);
                case ResourceKind.Heat:
                case ResourceKind.CustomerTrust: return FormatSignedPercentDelta(amount);
                case ResourceKind.Reputation: return FormatReputationRatingDelta(amount);
                case ResourceKind.Satisfaction:
                case ResourceKind.CommissionerRelation:
                case ResourceKind.CreditScore:
                case ResourceKind.Prestige: return FormatSignedIntDelta(amount);
                default: return "";
            }
        }

        public static string FormatScalarLine(ResourceKind resource, float amount)
        {
            string signed = FormatScalarDelta(resource, amount);
            if (string.IsNullOrEmpty(signed)) return "";
            string label = EffectLabel(resource);
            return string.IsNullOrEmpty(label) ? signed : label + " " + signed;
        }

        /// <summary>Anlik olay karti (InstantEventCard) ve karar karti ortak skaler etki satirlari.</summary>
        public static List<string> FormatScalarEffectLines(EventEffectBundleData bundle)
        {
            List<string> lines = new List<string>();
            if (bundle == null) return lines;
            if (bundle.HasCash && bundle.Cash != 0f)
            {
                string line = FormatScalarLine(ResourceKind.Cash, bundle.Cash);
                if (!string.IsNullOrEmpty(line)) lines.Add(line);
            }
            if (bundle.HasCashPercent && bundle.CashPercent != 0f)
            {
                string signed = FormatSignedPercent(bundle.CashPercent);
                if (!string.IsNullOrEmpty(signed)) lines.Add("Cash " + signed);
            }
            if (bundle.HasReputation && bundle.Reputation != 0f)
            {
                string line = FormatScalarLine(ResourceKind.Reputation, bundle.Reputation);
                if (!string.IsNullOrEmpty(line)) lines.Add(line);
            }
            if (bundle.HasHeat && bundle.Heat != 0f)
            {
                string line = FormatScalarLine(ResourceKind.Heat, bundle.Heat);
                if (!string.IsNullOrEmpty(line)) lines.Add(line);
            }
            if (bundle.HasSatisfaction && bundle.Satisfaction != 0f)
            {
                string line = FormatScalarLine(ResourceKind.Satisfaction, bundle.Satisfaction);
                if (!string.IsNullOrEmpty(line)) lines.Add(line);
            }
            if (bundle.HasTrust && bundle.Trust != 0f)
            {
                string line = FormatScalarLine(ResourceKind.CustomerTrust, bundle.Trust);
                if (!string.IsNullOrEmpty(line)) lines.Add(line);
            }
            if (bundle.HasCommissionerRelation && bundle.CommissionerRelation != 0f)
            {
                string line = FormatScalarLine(ResourceKind.CommissionerRelation, bundle.CommissionerRelation);
                if (!string.IsNullOrEmpty(line)) lines.Add(line);
            }
            if (bundle.HasCreditScore && bundle.CreditScore != 0)
            {
                string line = FormatScalarLine(ResourceKind.CreditScore, bundle.CreditScore);
                if (!string.IsNullOrEmpty(line)) lines.Add(line);
            }
            if (bundle.HasPrestige && bundle.Prestige != 0)
            {
                string line = FormatScalarLine(ResourceKind.Prestige, bundle.Prestige);
                if (!string.IsNullOrEmpty(line)) lines.Add(line);
            }
            return lines;
        }

        /// <summary>HudTextFormatter.FormatReputationRatingDelta ile ayni olcek ve yuvarlama.</summary>
        public static string FormatReputationRatingDelta(float delta0To100)
        {
            double rating = Math.Round(delta0To100 * 5.0 / 100.0, 2, MidpointRounding.AwayFromZero);
            if (rating == 0.0) return "";
            string sign = rating > 0.0 ? "+" : "-";
            return sign + Math.Abs(rating).ToString("0.0#", CultureInfo.InvariantCulture);
        }

        private static string FormatSignedPercentDelta(float amount)
        {
            long rounded = (long)Math.Round(amount);
            if (rounded == 0) return "";
            return (rounded > 0 ? "+" : "") + rounded.ToString(CultureInfo.InvariantCulture) + "%";
        }

        private static string FormatSignedIntDelta(float amount)
        {
            long rounded = (long)Math.Round(amount);
            if (rounded == 0) return "";
            return rounded > 0 ? "+" + rounded.ToString(CultureInfo.InvariantCulture)
                                : rounded.ToString(CultureInfo.InvariantCulture);
        }

        /// <summary>Düz metin önizleme: "Cash -$180 · Heat +5 · Trust +6".</summary>
        public static string FormatLine(EventEffectBundleData bundle)
        {
            List<DecisionEffectPreviewEntry> entries = BuildEntries(bundle);
            List<string> parts = new List<string>();
            for (int i = 0; i < entries.Count; i++)
            {
                parts.Add(entries[i].Label + " " + entries[i].SignedText);
            }
            return string.Join(" · ", parts.ToArray());
        }

        /// <summary>TMP zengin metni: pozitif yeşil, negatif kırmızı, her öğe "Etiket ±değer".</summary>
        public static string FormatRichLine(EventEffectBundleData bundle)
        {
            List<DecisionEffectPreviewEntry> entries = BuildEntries(bundle);
            List<string> parts = new List<string>();
            for (int i = 0; i < entries.Count; i++)
            {
                string color = entries[i].IsPositive ? "#7be495" : "#ff8a7a";
                parts.Add("<color=" + color + ">" + entries[i].Label + " " + entries[i].SignedText + "</color>");
            }
            return string.Join(" · ", parts.ToArray());
        }

        public static bool CanUse(ExtendedEventChoiceData choice, GameState state, IContentCatalog catalog)
        {
            return EventsConditionEvaluator.CanUseChoice(choice, state, catalog);
        }

        /// <summary>
        /// Seçeneğin gereksinimi karşılanmıyorsa butona yazılacak neden;
        /// kullanılabilir seçenekte boş döner.
        /// </summary>
        public static string DescribeUnmetRequirement(ExtendedEventChoiceData choice, GameState state, IContentCatalog catalog)
        {
            if (choice == null || state == null)
            {
                return "";
            }
            if (CanUse(choice, state, catalog))
            {
                return "";
            }
            EventConditionData req = choice.Requirements;
            if (req == null)
            {
                return "Requirement unmet";
            }

            string reason = RangeReason(req, state);
            if (!string.IsNullOrEmpty(reason))
            {
                return reason;
            }
            if (req.HasMinTier && EventsKeyMaps.GetActiveTier(state) < req.MinTier)
            {
                return "Needs a Tier " + req.MinTier + " venue";
            }
            if (req.HasNightMin && state.NightNumber < req.NightMin)
            {
                return "Available from night " + req.NightMin;
            }
            if (req.HasNightMax && state.NightNumber > req.NightMax)
            {
                return "Available until night " + req.NightMax;
            }
            for (int i = 0; i < req.RequiredAttributes.Count; i++)
            {
                EventAttributeRequirementData attr = req.RequiredAttributes[i];
                if (attr != null && EventsKeyMaps.GetAttributeValue(state, attr.AttributeKey) < attr.MinValue)
                {
                    return "Needs " + AttributeLabel(attr.AttributeKey) + " " + attr.MinValue;
                }
            }
            if (req.RequiredStaffRoles != null && req.RequiredStaffRoles.Count > 0 &&
                !EventsKeyMaps.HasAnyStaffRole(state, req.RequiredStaffRoles))
            {
                return "Needs " + Prettify(req.RequiredStaffRoles[0]) + " on duty";
            }
            for (int i = 0; i < req.RequiredRooms.Count; i++)
            {
                if (!EventsKeyMaps.HasRoom(state, req.RequiredRooms[i]))
                {
                    return "Needs the " + Prettify(req.RequiredRooms[i]) + " room";
                }
            }
            for (int i = 0; i < req.RequiredItems.Count; i++)
            {
                if (!EventsKeyMaps.HasItem(state, req.RequiredItems[i], catalog))
                {
                    return "Needs " + Prettify(req.RequiredItems[i]);
                }
            }
            for (int i = 0; i < req.RequiredItemTypes.Count; i++)
            {
                if (!EventsKeyMaps.HasItemType(state, req.RequiredItemTypes[i], catalog))
                {
                    return "Needs a " + Prettify(req.RequiredItemTypes[i]);
                }
            }
            for (int i = 0; i < req.RequiredFlags.Count; i++)
            {
                if (!EventsKeyMaps.GetFlag(state, req.RequiredFlags[i]))
                {
                    return "Missing: " + Prettify(req.RequiredFlags[i]);
                }
            }
            for (int i = 0; i < req.ForbiddenFlags.Count; i++)
            {
                if (EventsKeyMaps.GetFlag(state, req.ForbiddenFlags[i]))
                {
                    return "Blocked: " + Prettify(req.ForbiddenFlags[i]);
                }
            }
            if (req.HasDebtCondition && EventsKeyMaps.HasActiveDebt(state) != req.HasDebt)
            {
                return req.HasDebt ? "Needs an active debt" : "Needs no active debt";
            }
            return "Requirement unmet";
        }

        private static string RangeReason(EventConditionData req, GameState state)
        {
            string reason;
            reason = CheckCashRange(req, state); if (!string.IsNullOrEmpty(reason)) { return reason; }
            reason = CheckRange("Heat", req.HasHeatMin, req.HeatMin, req.HasHeatMax, req.HeatMax, state.Resources.Heat);
            if (!string.IsNullOrEmpty(reason)) { return reason; }
            reason = CheckRange("Reputation", req.HasReputationMin, req.ReputationMin, req.HasReputationMax, req.ReputationMax, state.Resources.Reputation);
            if (!string.IsNullOrEmpty(reason)) { return reason; }
            reason = CheckRange("Trust", req.HasTrustMin, req.TrustMin, req.HasTrustMax, req.TrustMax, state.Resources.CustomerTrust);
            if (!string.IsNullOrEmpty(reason)) { return reason; }
            reason = CheckRange("Satisfaction", req.HasSatisfactionMin, req.SatisfactionMin, req.HasSatisfactionMax, req.SatisfactionMax, state.Resources.TonightSatisfaction);
            if (!string.IsNullOrEmpty(reason)) { return reason; }
            reason = CheckRange("Commissioner", req.HasCommissionerRelationMin, req.CommissionerRelationMin, req.HasCommissionerRelationMax, req.CommissionerRelationMax, state.Secondary.CommissionerRelation);
            if (!string.IsNullOrEmpty(reason)) { return reason; }
            if (req.HasCreditScoreMin && state.Secondary.CreditScore < req.CreditScoreMin)
            {
                return "Needs Credit " + req.CreditScoreMin + "+";
            }
            if (req.HasCreditScoreMax && state.Secondary.CreditScore > req.CreditScoreMax)
            {
                return "Needs Credit at most " + req.CreditScoreMax;
            }
            return "";
        }

        private static string CheckCashRange(EventConditionData req, GameState state)
        {
            if (req.HasCashMin && state.Resources.Cash < req.CashMin)
            {
                return "Needs " + FormatCash(req.CashMin) + " cash";
            }
            if (req.HasCashMax && state.Resources.Cash > req.CashMax)
            {
                return "Needs cash at most " + FormatCash(req.CashMax);
            }
            return "";
        }

        private static string CheckRange(string label, bool hasMin, float min, bool hasMax, float max, float value)
        {
            if (hasMin && value < min)
            {
                return "Needs " + label + " " + FormatAmount(min) + "+";
            }
            if (hasMax && value > max)
            {
                return "Needs " + label + " at most " + FormatAmount(max);
            }
            return "";
        }

        private static void AddEntry(List<DecisionEffectPreviewEntry> entries, ResourceKind resource, string label, string signedText, float amount)
        {
            if (string.IsNullOrEmpty(signedText))
            {
                return;
            }
            DecisionEffectPreviewEntry entry = new DecisionEffectPreviewEntry();
            entry.Resource = resource;
            entry.Label = label;
            entry.SignedText = signedText;
            entry.IsPositive = amount >= 0f;
            entry.Amount = amount;
            entries.Add(entry);
        }

        private static string FormatSignedCash(float amount)
        {
            long rounded = (long)Math.Round(amount);
            if (rounded == 0)
            {
                return "";
            }
            string digits = Math.Abs(rounded).ToString("N0", CultureInfo.InvariantCulture);
            return (rounded > 0 ? "+$" : "-$") + digits;
        }

        private static string FormatSignedPercent(float amount)
        {
            long rounded = (long)Math.Round(amount);
            if (rounded == 0)
            {
                return "";
            }
            return (rounded > 0 ? "+" : "") + rounded.ToString(CultureInfo.InvariantCulture) + "%";
        }

        private static string FormatCash(float amount)
        {
            return "$" + ((long)Math.Round(amount)).ToString("N0", CultureInfo.InvariantCulture);
        }

        private static string FormatAmount(float amount)
        {
            return ((long)Math.Round(amount)).ToString(CultureInfo.InvariantCulture);
        }

        private static string AttributeLabel(string attributeKey)
        {
            switch ((attributeKey ?? "").ToLowerInvariant())
            {
                case "charisma": return "Charisma";
                case "streetsmarts":
                case "street_smarts": return "Street Smarts";
                case "cool":
                case "composure": return "Cool";
                case "cheatskill":
                case "cheat_skill": return "Cheat Skill";
                default: return Prettify(attributeKey);
            }
        }

        private static string Prettify(string key)
        {
            if (string.IsNullOrEmpty(key))
            {
                return "";
            }
            string[] parts = key.Replace('_', ' ').Replace('-', ' ').Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            for (int i = 0; i < parts.Length; i++)
            {
                if (parts[i].Length > 0)
                {
                    parts[i] = char.ToUpperInvariant(parts[i][0]) + parts[i].Substring(1);
                }
            }
            return string.Join(" ", parts);
        }
    }
}

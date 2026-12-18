using System;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using HouseEdge.Core.Contracts;
using HouseEdge.Simulation;
using HouseEdge.UI;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace HouseEdge.Tests.UXDEF
{
    /// <summary>
    /// QA18 fix dalga C1: COPY18-04 (karar/olay etki olcegi), COPY18-34
    /// (oyuncuya ham hata anahtari/exception sizmamasi), COPY18-35 (Credits).
    /// </summary>
    public class Fix18C1CopyTests
    {
        private static string RepoRoot()
        {
            string root = Environment.GetEnvironmentVariable("HOUSE_EDGE_REPO_ROOT");
            if (!string.IsNullOrEmpty(root)) return root;
            string cwd = Directory.GetCurrentDirectory();
            if (File.Exists(Path.Combine(cwd, "CREDITS.md"))) return cwd;
            DirectoryInfo parent = Directory.GetParent(cwd);
            if (parent != null && File.Exists(Path.Combine(parent.FullName, "CREDITS.md"))) return parent.FullName;
            return cwd;
        }

        [Test]
        public void DecisionPreview_UsesHudScale_ForReputationTrustHeat()
        {
            var bundle = new EventEffectBundleData
            {
                HasReputation = true, Reputation = 2f,
                HasTrust = true, Trust = 6f,
                HasHeat = true, Heat = 3f
            };
            List<DecisionEffectPreviewEntry> entries = DecisionEffectPreview.BuildEntries(bundle);
            Assert.AreEqual(3, entries.Count);
            string line = DecisionEffectPreview.FormatLine(bundle);
            StringAssert.Contains("Reputation +0.1", line);
            StringAssert.Contains("Customer Trust +6%", line);
            StringAssert.Contains("Heat +3%", line);
            StringAssert.DoesNotContain("Reputation +2", line);
            StringAssert.DoesNotContain("Trust +6", line.Replace("Customer Trust +6%", ""));
            StringAssert.DoesNotContain("Heat +3 ", line);

            // Ayni olcek HudTextFormatter (rapor) ile ayni sonucu vermeli.
            float[] samples = { 2f, 3f, -3f, 4f, -1.5f, 12.5f };
            for (int i = 0; i < samples.Length; i++)
            {
                string expected = HudTextFormatter.FormatReputationRatingDelta(samples[i]);
                if (expected == "0.0") expected = "";
                string actual = DecisionEffectPreview.FormatScalarDelta(ResourceKind.Reputation, samples[i]);
                Assert.AreEqual(expected, actual, "Reputation delta " + samples[i]);
            }
        }

        [Test]
        public void InstantEventCard_UsesSameScalarFormatterAsDecisionPreview()
        {
            var bundle = new EventEffectBundleData
            {
                HasCash = true, Cash = -120f,
                HasReputation = true, Reputation = -1.5f,
                HasHeat = true, Heat = 4f,
                HasSatisfaction = true, Satisfaction = -3f,
                HasTrust = true, Trust = 2f,
                HasCommissionerRelation = true, CommissionerRelation = 3f,
                HasCreditScore = true, CreditScore = -5,
                HasPrestige = true, Prestige = 4
            };
            List<string> lines = InstantEventCard.FormatEffects(bundle);
            List<string> shared = DecisionEffectPreview.FormatScalarEffectLines(bundle);
            CollectionAssert.AreEquivalent(shared, lines, "anlik olay kartı ayni formatter satirlarini kullanmali");
            CollectionAssert.Contains(lines, "Cash -$120");
            CollectionAssert.Contains(lines, "Reputation -0.08");
            CollectionAssert.Contains(lines, "Heat +4%");
            CollectionAssert.Contains(lines, "Guest satisfaction -3");
            CollectionAssert.Contains(lines, "Customer Trust +2%");
            CollectionAssert.Contains(lines, "Commissioner relation +3");
            CollectionAssert.Contains(lines, "Credit score -5");
            CollectionAssert.Contains(lines, "Prestige +4");
            DecisionEffectPreviewEntry repEntry = null;
            List<DecisionEffectPreviewEntry> preview = DecisionEffectPreview.BuildEntries(bundle);
            for (int i = 0; i < preview.Count; i++)
            {
                if (preview[i].Resource == ResourceKind.Reputation) repEntry = preview[i];
            }
            Assert.IsNotNull(repEntry);
            Assert.AreEqual("Reputation -0.08", DecisionEventCard.EffectEntryText(repEntry),
                "karar karti ayni metni gosterir");
        }

        [Test]
        public void PlayerErrorMessages_MapAllReasons_ToPlayerLanguage_WithoutRawKeys()
        {
            Assert.AreEqual("Loan refused — your credit score is too low.",
                PlayerErrorMessages.LoanFailure("credit_score_too_low"));
            Assert.AreEqual("Loan refused — your credit limit is used up.",
                PlayerErrorMessages.LoanFailure("credit_limit_exhausted"));
            Assert.AreEqual("You can't take this venue yet — assign a manager to it first.",
                PlayerErrorMessages.VenueFailure("missing_manager"));
            Assert.AreEqual("You can't relocate there yet — move up one tier at a time.",
                PlayerErrorMessages.RelocationFailure("tier_skip"));
            Assert.AreEqual("That move isn't available right now.", PlayerErrorMessages.StreetActionUnavailable);
            Assert.AreEqual("You can't take this venue yet — assign a manager to it first.",
                CityMapPanel.FormatPreviewFailure("missing_manager"));

            string[] debtCodes =
            {
                "credit_score_too_low", "credit_limit_exhausted", "amount_exceeds_limit",
                "missed_installments", "defaulted_history", "no_venue",
                "invalid_principal", "iou_already_open", "invalid_state", "unknown_debt_reason"
            };
            string[] venueCodes =
            {
                "missing_manager", "insufficient_cash", "items_do_not_fit", "passive_not_eligible",
                "tier_skip", "already_owned", "city_map_locked", "rival_venue", "locked",
                "unknown_venue", "invalid_argument", "unknown_venue_code"
            };
            string[] nightCodes = { "not_configured", "simulator_missing", "game_over", "street_mode", "not_in_plan_phase" };
            string[] streetCodes =
            {
                "game_closed_tonight", "hand_limit_reached", "night_hand_limit_reached",
                "bet_below_minimum", "bet_above_limit", "session_unavailable", "night_not_begun",
                "not_street_mode", "invalid_street_game", "state_missing", "unknown_street_reason"
            };
            Regex rawKey = new Regex("[a-z]+_[a-z_]+", RegexOptions.CultureInvariant);
            for (int i = 0; i < debtCodes.Length; i++)
                AssertClean(PlayerErrorMessages.LoanFailure(debtCodes[i]), debtCodes[i], rawKey);
            for (int i = 0; i < venueCodes.Length; i++)
            {
                AssertClean(PlayerErrorMessages.VenueFailure(venueCodes[i]), venueCodes[i], rawKey);
                AssertClean(PlayerErrorMessages.RelocationFailure(venueCodes[i]), venueCodes[i], rawKey);
                AssertClean(PlayerErrorMessages.PreviewFailure(venueCodes[i]), venueCodes[i], rawKey);
            }
            for (int i = 0; i < nightCodes.Length; i++)
                AssertClean(PlayerErrorMessages.NightFailure(nightCodes[i]), nightCodes[i], rawKey);
            for (int i = 0; i < streetCodes.Length; i++)
                AssertClean(PlayerErrorMessages.StreetReason(streetCodes[i]), streetCodes[i], rawKey);

            // Hazir pin kilit cumlesi (bosluklu) aynen korunur.
            Assert.AreEqual("Locked - needs Tier 2", PlayerErrorMessages.VenueFailure("Locked - needs Tier 2"));
        }

        private static void AssertClean(string message, string code, Regex rawKey)
        {
            Assert.IsFalse(string.IsNullOrWhiteSpace(message), code + " mesaji bos olmamali");
            Assert.IsFalse(rawKey.IsMatch(message), "ham anahtar sizmamali: " + message);
            Assert.IsFalse(message.IndexOf("Exception", StringComparison.OrdinalIgnoreCase) >= 0,
                "exception metni sizmamali: " + message);
            Assert.IsFalse(message.IndexOf(code, StringComparison.OrdinalIgnoreCase) >= 0,
                "ham reason kodu mesaja gomulmemeli: " + code + " -> " + message);
        }

        [Test]
        public void RawErrorToastPatterns_AreRemovedFromUserFacingPanels()
        {
            string root = RepoRoot();
            string[] files =
            {
                "Assets/_Project/Scripts/UI/PlanPanelController.cs",
                "Assets/_Project/Scripts/UI/CityMap/CityMapPanel.cs",
                "Assets/_Project/Scripts/UI/Street/StreetPlayPanel.cs",
                "Assets/_Project/Scripts/Managers/NightController.cs"
            };
            string[] forbidden =
            {
                "Loan refused (",
                "Cannot take this venue (",
                "Cannot relocate (",
                "That move is not available: ",
                "Cannot open the night: "
            };
            for (int f = 0; f < files.Length; f++)
            {
                string path = Path.Combine(root, files[f].Replace('/', Path.DirectorySeparatorChar));
                if (!File.Exists(path)) Assert.Ignore("repo koku bulunamadi: " + path);
                string text = File.ReadAllText(path);
                for (int i = 0; i < forbidden.Length; i++)
                {
                    Assert.IsFalse(text.Contains(forbidden[i]),
                        files[f] + " ham hata toast deseni icermemeli: " + forbidden[i]);
                }
            }
        }

        [Test]
        public void Credits_RemovePlaceholderAndTbd_KeepRealLicenseBlocksAndDisclaimer()
        {
            string root = RepoRoot();
            string sourcePath = Path.Combine(root, "CREDITS.md");
            string resourcePath = Path.Combine(root, "Assets", "_Project", "Resources", "Credits.txt");
            if (!File.Exists(sourcePath) || !File.Exists(resourcePath))
                Assert.Ignore("CREDITS.md / Resources/Credits.txt bulunamadi");
            string credits = File.ReadAllText(sourcePath);
            string resource = File.ReadAllText(resourcePath);
            Assert.AreEqual(credits.Trim(), resource.Trim(), "Resources/Credits.txt CREDITS.md ile senkron olmali");

            string lower = credits.ToLowerInvariant();
            string[] banned =
            {
                "music (tbd)", "tbd", "placeholder", "not yet imported",
                "wave 1 content integration", "must be updated before release",
                "docs/asset_sources.md"
            };
            for (int i = 0; i < banned.Length; i++)
            {
                Assert.IsFalse(lower.Contains(banned[i]), "Credits oyuncuya placeholder/TBD basmamali: " + banned[i]);
            }
            StringAssert.Contains("CC BY 3.0", credits);
            StringAssert.Contains("SIL Open Font License 1.1", credits);
            StringAssert.Contains("CC0", credits);
            StringAssert.Contains("No third-party music is included", credits);
            StringAssert.Contains("This game is fiction and does not promote real gambling.", credits);
            StringAssert.DoesNotContain("original score", lower, "kullanilmayan muzik icin atif iddia edilmemeli");

            GameObject menu = AssetDatabase.LoadAssetAtPath<GameObject>(
                "Assets/_Project/Prefabs/UI/MainMenuPanel.prefab");
            if (menu != null)
            {
                TextMeshProUGUI creditsText = null;
                TextMeshProUGUI[] all = menu.GetComponentsInChildren<TextMeshProUGUI>(true);
                for (int i = 0; i < all.Length; i++)
                {
                    if (all[i] != null && all[i].name == "CreditsText") { creditsText = all[i]; break; }
                }
                Assert.IsNotNull(creditsText, "MainMenuPanel/CreditsText");
                Assert.AreEqual(credits.Trim(), creditsText.text.Trim(),
                    "prefab gomulu Credits metni de guncel olmali");
                Assert.IsFalse(creditsText.text.Contains("Music (TBD)"));
                Assert.IsFalse(creditsText.text.ToLowerInvariant().Contains("placeholder"));
            }
        }
    }
}

using System.Collections.Generic;
using HouseEdge.Core.Contracts;
using HouseEdge.Simulation;
using HouseEdge.UI;
using HouseEdge.UI.Theme;
using NUnit.Framework;
using UnityEngine;

namespace HouseEdge.Tests.UXDEF
{
    /// <summary>
    /// V59 (C S1-1): Olay pinine tıklama sonucu ve EVENT LOG kalıcılığı.
    /// Kart içeriği (başlık/açıklama/seçenek/sonuç/etki), çözülmüş log satırı
    /// etiketi ve pin sayacının yalnız aktif olayları sayması doğrulanır.
    /// </summary>
    [TestFixture]
    public class FixV59EventPinCardTests
    {
        private static ExtendedEventDefinitionData PowerOutageDefinition()
        {
            var def = new ExtendedEventDefinitionData();
            def.Id = "instant_power_outage";
            def.TitleEn = "Power Outage";
            def.DescriptionEn = "The lights die and the machines stop. Light candles to keep the room alive, unless your generator kicks in.";
            def.ActionLabelEn = "Light candles and play on";
            def.Kind = EventKind.Instant;
            def.Incident = IncidentKind.ElectricOutage;
            def.ActionEffects = new EventEffectBundleData
            {
                HasSatisfaction = true,
                Satisfaction = -3f
            };
            def.IgnoredEffects = new EventEffectBundleData
            {
                HasSatisfaction = true,
                Satisfaction = -10f
            };
            def.AutoEffects = new EventEffectBundleData
            {
                HasSatisfaction = true,
                Satisfaction = -2f,
                NoteEn = "A working generator covers the outage automatically."
            };
            return def;
        }

        private static EventInstanceState PowerOutageInstance()
        {
            return new EventInstanceState
            {
                InstanceId = "instant_power_outage_2_1",
                EventDefinitionId = "instant_power_outage",
                Kind = EventKind.Instant,
                Incident = IncidentKind.ElectricOutage,
                SpawnedNight = 2,
                IsResolved = false
            };
        }

        private static void AssertContrast(Color fg, Color bg, float min, string label)
        {
            float ratio = UiTheme.ContrastRatio(fg, bg);
            Assert.GreaterOrEqual(ratio, min,
                label + " kontrast " + ratio.ToString("0.00") + " < " + min.ToString("0.00"));
        }

        [Test]
        public void PreviewCard_ContainsTitleDescriptionActionAndEffectPreview()
        {
            InstantEventCardView view = InstantEventCard.BuildPreview(PowerOutageInstance(), PowerOutageDefinition());

            Assert.IsFalse(view.IsResolved);
            Assert.AreEqual("Power Outage", view.Title);
            StringAssert.Contains("lights die", view.Description);
            Assert.AreEqual("Light candles and play on", view.ActionLabel);
            Assert.AreEqual(InstantEventCard.EventCategoryLabel, view.Category);
            Assert.IsTrue(view.EffectLines.Contains("Guest satisfaction -3"),
                "onay öncesi eylem etkisi önizlemede görünür");
        }

        [Test]
        public void ActionResultCard_ShowsResultAndAppliedEffect()
        {
            var result = new EventsResolutionResult
            {
                Success = true,
                Kind = EventsResolutionKind.Action,
                EventId = "instant_power_outage",
                Instance = PowerOutageInstance()
            };

            InstantEventCardView view = InstantEventCard.BuildResolved(
                PowerOutageInstance(), PowerOutageDefinition(), result, false);

            Assert.IsTrue(view.IsResolved);
            Assert.AreEqual("Power Outage", view.Title);
            Assert.AreEqual(InstantEventCard.ResolvedCategoryLabel, view.Category);
            StringAssert.Contains("Light candles and play on", view.Description);
            Assert.AreEqual(InstantEventCard.ContinueLabel, view.ActionLabel);
            Assert.IsTrue(view.EffectLines.Contains("Guest satisfaction -3"));
            Assert.IsFalse(view.EffectLines.Contains("Guest satisfaction -10"),
                "ihmal etkisi değil uygulanan eylem etkisi gösterilir");
        }

        [Test]
        public void AutoResolvedResult_UsesAutoEffectsAndNote()
        {
            var result = new EventsResolutionResult
            {
                Success = true,
                Kind = EventsResolutionKind.Auto,
                EventId = "instant_power_outage"
            };
            var instance = PowerOutageInstance();
            instance.AutoHandledBy = "generator";

            InstantEventCardView view = InstantEventCard.BuildResolved(
                instance, PowerOutageDefinition(), result, true);

            Assert.AreEqual(InstantEventCard.AutoResolvedCategoryLabel, view.Category);
            StringAssert.Contains("generator", view.Description);
            Assert.IsTrue(view.EffectLines.Contains("Guest satisfaction -2"));
        }

        [Test]
        public void IgnoredResult_UsesIgnoredEffects()
        {
            var result = new EventsResolutionResult
            {
                Success = true,
                Kind = EventsResolutionKind.Ignored,
                EventId = "instant_power_outage"
            };

            InstantEventCardView view = InstantEventCard.BuildResolved(
                PowerOutageInstance(), PowerOutageDefinition(), result, false);

            Assert.AreEqual(InstantEventCard.IgnoredCategoryLabel, view.Category);
            Assert.IsTrue(view.EffectLines.Contains("Guest satisfaction -10"));
        }

        [Test]
        public void FailedResolution_ShowsEscalationWithoutFalseEffects()
        {
            var result = new EventsResolutionResult
            {
                Success = false,
                Kind = EventsResolutionKind.Action,
                EventId = "instant_jackpot",
                ReasonCode = "jackpot_cannot_pay",
                ShouldEscalateImmediate = true,
                EscalationTargetId = "decision_jackpot_cannot_pay"
            };
            var def = new ExtendedEventDefinitionData
            {
                Id = "instant_jackpot",
                TitleEn = "Jackpot",
                ActionLabelEn = "Pay the winner",
                ActionEffects = new EventEffectBundleData { HasCash = true, Cash = -600f }
            };

            InstantEventCardView view = InstantEventCard.BuildResolved(
                PowerOutageInstance(), def, result, false);

            Assert.AreEqual(InstantEventCard.EscalatedCategoryLabel, view.Category);
            StringAssert.Contains("escalates", view.Description);
            Assert.AreEqual(0, view.EffectLines.Count, "başarısız çözümde etki uygulanmış gibi gösterilmez");
        }

        [Test]
        public void ResolvedLogCaption_MarksDoneState()
        {
            string caption = InstantEventCard.ResolvedCaption("Power Outage");
            Assert.AreEqual("Power Outage" + InstantEventCard.ResolvedSuffix, caption);
            StringAssert.Contains("RESOLVED", caption);
            StringAssert.Contains("RESOLVED", InstantEventCard.ResolvedCaption(""));
        }

        [Test]
        public void EffectFormatter_ReadsResourceVenueItemAndRepairEffects()
        {
            var bundle = new EventEffectBundleData
            {
                HasCash = true,
                Cash = -120f,
                HasReputation = true,
                Reputation = -1.5f,
                HasHeat = true,
                Heat = 4f,
                HasTrust = true,
                Trust = 2f,
                HasCommissionerRelation = true,
                CommissionerRelation = 3f,
                HasCreditScore = true,
                CreditScore = -5,
                HasPrestige = true,
                Prestige = 4,
                HasRepairCostPercentOfItemPrice = true,
                RepairCostPercentOfItemPrice = 20f,
                VenueEffects = new List<EventVenueEffectData>
                {
                    new EventVenueEffectData
                    {
                        VenueKey = "main_hall",
                        HasCleanlinessDelta = true,
                        CleanlinessDelta = 8,
                        HasRoomClosedTonight = true,
                        RoomClosedTonight = true
                    }
                },
                ItemEffects = new List<EventItemEffectData>
                {
                    new EventItemEffectData
                    {
                        ItemKey = "roulette_table",
                        HasCalibrated = true,
                        Calibrated = true,
                        HasDurabilityDelta = true,
                        DurabilityDelta = 20
                    },
                    new EventItemEffectData
                    {
                        ItemKey = "slot_machine",
                        HasBroken = true,
                        Broken = false
                    }
                }
            };

            List<string> lines = InstantEventCard.FormatEffects(bundle);
            CollectionAssert.Contains(lines, "Cash -$120");
            CollectionAssert.Contains(lines, "Reputation -0.08");
            CollectionAssert.Contains(lines, "Heat +4%");
            CollectionAssert.Contains(lines, "Customer Trust +2%");
            CollectionAssert.Contains(lines, "Commissioner relation +3");
            CollectionAssert.Contains(lines, "Credit score -5");
            CollectionAssert.Contains(lines, "Prestige +4");
            CollectionAssert.Contains(lines, "Main hall cleanliness +8");
            CollectionAssert.Contains(lines, "Main hall closed tonight");
            CollectionAssert.Contains(lines, "Roulette table calibrated");
            CollectionAssert.Contains(lines, "Roulette table durability +20");
            CollectionAssert.Contains(lines, "Slot machine repaired");
            CollectionAssert.Contains(lines, "Repair cost 20% of item price");
        }

        [Test]
        public void ResolvedRowStyle_IsDistinctAndReadable()
        {
            Assert.AreNotEqual(InstantEventBar.RowSurfaceColor, InstantEventBar.ResolvedRowSurfaceColor);
            Assert.AreNotEqual(InstantEventBar.RowFrameColor, InstantEventBar.ResolvedRowFrameColor);
            AssertContrast(InstantEventBar.ResolvedCaptionColor, InstantEventBar.ResolvedRowSurfaceColor,
                7f, "çözülmüş EVENT LOG satırı");
            Assert.AreEqual(UiTheme.GreenSoft, InstantEventBar.ResolvedRowSurfaceColor);
            Assert.AreEqual(UiTheme.Green700, InstantEventBar.ResolvedRowFrameColor);
            Assert.AreEqual(InstantEventBar.CardRootName, InstantEventCard.RootName);
        }

        [Test]
        public void ActiveEventCount_SkipsResolvedRowsSoPinHidesAfterConfirmation()
        {
            var state = new GameState();
            state.CurrentPhase = NightPhase.Open;
            state.ActiveInstantEvents = new List<EventInstanceState>
            {
                new EventInstanceState { InstanceId = "a", IsResolved = false },
                new EventInstanceState { InstanceId = "b", IsResolved = true }
            };
            Assert.AreEqual(1, InstantEventBar.CountActiveInstantEvents(state));
            Assert.IsTrue(InstantEventBar.ShouldShowWorldPinPanel(state.CurrentPhase,
                InstantEventBar.CountActiveInstantEvents(state)));

            state.ActiveInstantEvents[0].IsResolved = true;
            Assert.AreEqual(0, InstantEventBar.CountActiveInstantEvents(state));
            Assert.IsFalse(InstantEventBar.ShouldShowWorldPinPanel(state.CurrentPhase,
                InstantEventBar.CountActiveInstantEvents(state)),
                "çözülmüş olaylar pini açık tutmaz");
        }

        [Test]
        public void CardLayout_FitsReferenceResolution()
        {
            Assert.LessOrEqual(InstantEventCard.CardWidth, HudLayout.ReferenceWidth);
            Assert.LessOrEqual(InstantEventCard.CardHeight, HudLayout.ReferenceHeight);
            Assert.GreaterOrEqual(InstantEventCard.CloseSize, 44f);
        }

        // FIX-28: Olay kartının iç paneli generic "CardPanel" adını kullanmaz;
        // bu ad modal kök listesindeydi ve açık olay kartı rapor/karar kuyruğunu
        // kilitliyordu. Kök adı ise bilinçli olarak engelleyici modal sayılır.
        [Test]
        public void InstantEventCardPanelName_DoesNotCollideWithModalRootNames()
        {
            Assert.AreEqual("EventCardPanel", InstantEventCard.PanelName);
            Assert.AreNotEqual("CardPanel", InstantEventCard.PanelName);
            Assert.IsFalse(ToastView.IsModalRootName(InstantEventCard.PanelName));
            Assert.IsTrue(ToastView.IsModalRootName(InstantEventCard.RootName));
        }

        [Test]
        public void InstantEventCard_AutoClosesWhenNightEndsIntoReportOrPlan()
        {
            Assert.IsTrue(InstantEventBar.ShouldAutoCloseCardForPhase(NightPhase.Report),
                "rapor fazında açık olay kartı kapanmalı");
            Assert.IsTrue(InstantEventBar.ShouldAutoCloseCardForPhase(NightPhase.Plan),
                "plan fazında açık olay kartı kapanmalı");
            Assert.IsFalse(InstantEventBar.ShouldAutoCloseCardForPhase(NightPhase.Open),
                "Open fazında V59 kart akışı (önizleme→sonuç) korunur");
            Assert.IsFalse(InstantEventBar.ShouldAutoCloseCardForPhase(NightPhase.DecisionEvent),
                "karar olayı fazında kart akışı Chrome tarafından yönetilir");
        }
    }
}

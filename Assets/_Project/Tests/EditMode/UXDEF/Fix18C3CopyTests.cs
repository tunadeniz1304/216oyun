using System;
using System.Collections.Generic;
using System.Globalization;
using HouseEdge.Core.Contracts;
using HouseEdge.Data;
using HouseEdge.MiniGames;
using HouseEdge.Simulation;
using HouseEdge.UI;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEngine;

namespace HouseEdge.Tests.UXDEF
{
    /// <summary>
    /// QA18 fix dalga C3: personel etiketleri + Fire onayı (HCI18-27/28),
    /// Barbut/High Card/Shell sonuç netliği (HCI18-14, R6-05, HCI18-36),
    /// tek merkezli kültürden bağımsız sayı biçimi (tr-TR), R6-01 Wages
    /// açıklaması ve küçük kopya düzeltmeleri.
    /// </summary>
    [TestFixture]
    public class Fix18C3CopyTests
    {
        private static float EstimateWidth(string text, float fontSize, float spacing = 0f)
        {
            if (string.IsNullOrEmpty(text)) return 0f;
            float width = 0f;
            for (int i = 0; i < text.Length; i++)
            {
                char c = text[i];
                if (c == ' ') width += 0.34f;
                else if (c == '·' || c == '—' || c == '–' || c == '×') width += 0.60f;
                else if (c == '(' || c == ')' || c == '$' || c == '%' || c == ',') width += 0.52f;
                else if (char.IsUpper(c)) width += 0.68f;
                else if (char.IsDigit(c)) width += 0.60f;
                else width += 0.54f;
            }
            return width * fontSize + Mathf.Max(0, text.Length - 1) * spacing;
        }

        // ------------------------------------------------------------ HCI18-27 / 28

        [Test]
        public void StaffPanel_TraitStatesAndLabels_AreMeaningfulAndSingleSource()
        {
            Assert.AreEqual("Trait: reveals after first shift", StaffPanel.HiddenTraitLabel);
            Assert.AreEqual("No trait", StaffPanel.FormatTraitChipText(StaffTrait.Unknown, true));
            Assert.AreEqual(StaffPanel.HiddenTraitLabel, StaffPanel.FormatTraitChipText(StaffTrait.Honest, false));
            Assert.AreEqual("Honest", StaffPanel.FormatTraitChipText(StaffTrait.Honest, true));
            StringAssert.Contains("steals from the till", StaffPanel.FormatTraitChipText(StaffTrait.LightFingers, true));
            StringAssert.Contains("scares guests", StaffPanel.FormatTraitChipText(StaffTrait.Bruiser, true));
            StringAssert.Contains("heat +3/night", StaffPanel.FormatTraitChipText(StaffTrait.Informant, true));
            StringAssert.Contains("learns fast", StaffPanel.FormatTraitChipText(StaffTrait.Eager, true));
            StringAssert.Contains("tires quickly", StaffPanel.FormatTraitChipText(StaffTrait.Lazy, true));

            foreach (StaffTrait trait in Enum.GetValues(typeof(StaffTrait)))
            {
                string hidden = StaffPanel.FormatTraitChipText(trait, false);
                string revealed = StaffPanel.FormatTraitChipText(trait, true);
                Assert.IsFalse(hidden.Contains("?"), "gizli trait placeholder '?' içermemeli: " + trait);
                Assert.IsFalse(hidden.Contains("Hidden trait"), "gizli trait placeholder metni kalmamalı: " + trait);
                Assert.IsFalse(revealed.Contains("?"), "açık trait placeholder '?' içermemeli: " + trait);
                Assert.IsFalse(revealed.Contains("Hidden trait"), "açık trait placeholder metni kalmamalı: " + trait);
            }

            Assert.AreEqual("Assign", StaffPanel.AssignDealerButtonLabel);
            Assert.AreNotEqual("Table", StaffPanel.AssignDealerButtonLabel, "Table eylem adı değil nesneydi");
            Assert.AreEqual("Dealer assigned to a free table.", StaffPanel.DealerAssignedToast);
            Assert.AreEqual("New candidates", StaffPanel.RefreshCandidatesButtonLabel);
            Assert.IsFalse(StaffPanel.RefreshCandidatesButtonLabel.Contains("("),
                "aday sayısı düğme metnine gömülmemeli; başlık çipi tek sayaç");

            // Aksiyon satırı yeni 'Assign' etiketiyle karta sığar.
            float rowWidth = StaffPanel.ActionRowWidth("Leave", "Bonus $30", "Raise $66",
                StaffPanel.AssignDealerButtonLabel, "Fire");
            Assert.LessOrEqual(StaffPanel.CardActionLeft + rowWidth, StaffPanel.CardRightEdge + 0.01f,
                "beş eylem tek satırda karta sığar");
            // Gizli trait chip'i sağdaki atama chip'ine taşmaz.
            float traitChipWidth = UiGameCards.ChipWidth(StaffPanel.HiddenTraitLabel, true, 16f, 24f,
                UiGameCards.MinTraitChip);
            Assert.Less(traitChipWidth, 480f, "trait chip'i kartta ferah kalır");

            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/UI/StaffPanel.prefab");
            Assert.IsNotNull(prefab, "StaffPanel.prefab bulunmalı");
            GameObject root = PrefabUtility.LoadPrefabContents("Assets/_Project/Prefabs/UI/StaffPanel.prefab");
            try
            {
                bool found = false;
                bool oldLabel = false;
                TextMeshProUGUI[] texts = root.GetComponentsInChildren<TextMeshProUGUI>(true);
                for (int i = 0; i < texts.Length; i++)
                {
                    if (texts[i].text == StaffPanel.RefreshCandidatesButtonLabel) found = true;
                    if (texts[i].text == "New candidates (3)") oldLabel = true;
                }
                Assert.IsTrue(found, "prefab 'New candidates' etiketini taşır");
                Assert.IsFalse(oldLabel, "prefab eski 'New candidates (3)' sayaç metnini taşımaz");
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        [Test]
        public void StaffFireConfirmation_RequiresExplicitConfirm_CancelDoesNothing()
        {
            var state = new StaffPanel.FireConfirmState();
            Assert.IsFalse(state.IsPending);
            Assert.IsFalse(state.Request(""));
            string confirmed = state.Confirm();
            Assert.AreEqual("", confirmed, "istek yokken onay bir şey döndürmez");

            Assert.IsTrue(state.Request("staff_elena"));
            Assert.IsTrue(state.IsPending);
            Assert.AreEqual("staff_elena", state.PendingStaffId);
            state.Cancel();
            Assert.IsFalse(state.IsPending);
            Assert.AreEqual("", state.Confirm(), "iptalden sonra onay işten çıkarmaz");

            Assert.IsTrue(state.Request("staff_hassan"));
            Assert.AreEqual("staff_hassan", state.Confirm(), "onayda mevcut davranış çağrılır");
            Assert.IsFalse(state.IsPending);
            Assert.AreEqual("", state.Confirm(), "onay tek kullanımlık");

            Assert.AreEqual("FIRE STAFF?", StaffPanel.FireConfirmTitleText);
            Assert.AreEqual("Fire", StaffPanel.FireConfirmConfirmLabel);
            Assert.AreEqual("Cancel", StaffPanel.FireConfirmCancelLabel);
            string message = StaffPanel.BuildFireConfirmMessage("Elena");
            StringAssert.Contains("Elena", message);
            StringAssert.Contains("can't be undone", message);
            StringAssert.Contains("this staff member", StaffPanel.BuildFireConfirmMessage(" "));
        }

        // ------------------------------------------------------------ HCI18-14 Barbut

        // ------------------------------------------------------------ R6-05 High Card + Shell

        // ------------------------------------------------------------ biçim: kültürden bağımsız

        // ------------------------------------------------------------ copy / terminoloji

        [Test]
        public void LuckyTonyNickname_IsNotRepeated_WhenItMatchesDisplayName()
        {
            var draft = new CharacterCreationDraft { DisplayName = "Lucky Tony", Nickname = "Tony" };
            Assert.AreEqual("Lucky Tony", CharacterCreationPanel.FormatIdentityPlateName(draft));
            string summary = CharacterCreationPanel.FormatSummaryLine(draft);
            StringAssert.StartsWith("Lucky Tony · ", summary);
            Assert.IsFalse(summary.Contains("\"Tony\""), "ad içindeki takma ad tekrar edilmez");
            draft.Nickname = "Fingers";
            Assert.AreEqual("Lucky Tony \"Fingers\"", CharacterCreationPanel.FormatIdentityPlateName(draft));
        }

    }
}

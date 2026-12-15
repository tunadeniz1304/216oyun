using System;
using System.Collections.Generic;
using HouseEdge.Core.Contracts;

namespace HouseEdge.Simulation
{
    /// <summary>
    /// Karakter yaratma "Randomize" (UX-F / H-19): verilen IGameRandom ile
    /// deterministik taslak uretir. Ayni seed + ayni girdi taslagi = ayni
    /// sonuc (testler bunu dogrular). Isim alanlari doluysa kullanicinin
    /// yazdigi korunur; bossa havuzdan secilir.
    /// </summary>
    public static class CharacterRandomizer
    {
        private static readonly string[] DisplayNames =
        {
            "Jack Mercer", "Rosa Vale", "Memo Kaan", "Ada Larkin",
            "Tito Ramos", "Nina Sorel", "Eddie Cole", "Mara Quinn"
        };

        private static readonly string[] Nicknames =
        {
            "Joker", "Ace", "Lucky", "Smoke", "Velvet", "Fingers", "Doc", "Rook"
        };

        private static readonly string[] VenueNames =
        {
            "Velvet Ace", "The Wet Wharf", "Golden Anchor", "Blue Lantern",
            "The Back Room Club", "Harbor Maiden", "Tin Roof Casino", "Old Pier Social"
        };

        public static void FillMissingNames(CharacterCreationDraft draft, IGameRandom rng)
        {
            if (draft == null) throw new ArgumentNullException(nameof(draft));
            if (rng == null) throw new ArgumentNullException(nameof(rng));
            if (string.IsNullOrWhiteSpace(draft.DisplayName))
            {
                draft.DisplayName = DisplayNames[rng.NextInt(0, DisplayNames.Length)];
            }
            if (string.IsNullOrWhiteSpace(draft.Nickname))
            {
                draft.Nickname = Nicknames[rng.NextInt(0, Nicknames.Length)];
            }
            if (string.IsNullOrWhiteSpace(draft.VenueName))
            {
                draft.VenueName = VenueNames[rng.NextInt(0, VenueNames.Length)];
            }
        }

        public static CharacterCreationDraft RandomizeDraft(CharacterCreationDraft source,
            IGameRandom rng, int totalAttributePoints)
        {
            if (rng == null) throw new ArgumentNullException(nameof(rng));
            CharacterCreationDraft draft = source ?? CharacterOptionCatalog.CreateDefaultDraft();

            draft.Gender = rng.NextInt(0, 2) == 0 ? CharacterGender.Male : CharacterGender.Female;
            draft.HairIndex = rng.NextInt(0, CharacterOptionCatalog.HairOptionCount);
            draft.FaceIndex = rng.NextInt(0, CharacterOptionCatalog.FaceOptionCount);
            draft.SkinToneIndex = rng.NextInt(0, CharacterOptionCatalog.SkinToneCount);
            draft.OutfitIndex = rng.NextInt(0, CharacterOptionCatalog.StarterOutfitOptionCount);

            FillMissingNames(draft, rng);

            IReadOnlyList<string> signColors = CharacterOptionCatalog.SignColorIdList;
            if (signColors != null && signColors.Count > 0)
            {
                draft.SignColorId = signColors[rng.NextInt(0, signColors.Count)];
            }
            IReadOnlyList<string> signSymbols = CharacterOptionCatalog.SignSymbolIdList;
            if (signSymbols != null && signSymbols.Count > 0)
            {
                draft.SignSymbolId = signSymbols[rng.NextInt(0, signSymbols.Count)];
            }

            int total = Math.Max(0, totalAttributePoints);
            draft.Charisma = CharacterValidator.BaseAttributeValue;
            draft.StreetSmarts = CharacterValidator.BaseAttributeValue;
            draft.Cool = CharacterValidator.BaseAttributeValue;
            draft.UnspentPoints = total;
            for (int i = 0; i < total; i++)
            {
                // Tavana (5) dayanan attribute tekrar secilirse sira kayar;
                // guard sonsuz donguyu keser (toplam puan zaten sinirli).
                for (int attempt = 0; attempt < 8 && draft.UnspentPoints > 0; attempt++)
                {
                    int pick = rng.NextInt(0, 3);
                    PlayerAttributeKind kind = pick == 0
                        ? PlayerAttributeKind.Charisma
                        : (pick == 1 ? PlayerAttributeKind.StreetSmarts : PlayerAttributeKind.Cool);
                    if (AttributeAllocator.TrySpendPoint(draft, kind)) break;
                }
                if (draft.UnspentPoints > 0)
                {
                    // Son care: sirasiyla dene (deterministik kalir).
                    if (!AttributeAllocator.TrySpendPoint(draft, PlayerAttributeKind.Charisma)
                        && !AttributeAllocator.TrySpendPoint(draft, PlayerAttributeKind.StreetSmarts))
                    {
                        AttributeAllocator.TrySpendPoint(draft, PlayerAttributeKind.Cool);
                    }
                }
            }

            // FIX-19: koken bonusu dagitim puanindan ayridir; rastgele dagitim
            // base 1'den yapilir ve secili kokenin +1'i en son geri uygulanir.
            CharacterOriginOption origin = CharacterOriginCatalog.Find(draft.OriginId);
            if (origin != null)
            {
                int value = CharacterOriginCatalog.GetAttribute(draft, origin.BonusAttribute);
                if (value < CharacterValidator.MaxAttributeValue)
                {
                    CharacterOriginCatalog.SetAttribute(draft, origin.BonusAttribute, value + 1);
                }
            }
            return draft;
        }

        /// <summary>Taslagin toplam attribute puani (harcanmis + kalan).</summary>
        public static int TotalAttributePoints(CharacterCreationDraft draft)
        {
            if (draft == null) return CharacterValidator.AttributePointsAtCreation;
            return Math.Max(0, draft.UnspentPoints) + Math.Max(0, draft.SpentAttributePoints);
        }
    }

    /// <summary>Karakter yaratma ekran metinleri (UX-F): adim gostergesi ve attribute aciklamalari (D-18 Ingilizce).</summary>
    public static class CharacterCreationCopy
    {
        public const int StepCount = 5;

        public static string StepNameEn(CharacterCreationStep step)
        {
            switch (step)
            {
                case CharacterCreationStep.Gender: return "Gender";
                case CharacterCreationStep.Appearance: return "Appearance";
                case CharacterCreationStep.Identity: return "Identity";
                case CharacterCreationStep.Attributes: return "Attributes";
                case CharacterCreationStep.Confirm: return "Confirm";
                default: return "Gender";
            }
        }

        public static string FormatStepLabel(CharacterCreationStep step)
        {
            int index = (int)step;
            if (index < 0) index = 0;
            if (index >= StepCount) index = StepCount - 1;
            return "Step " + (index + 1) + " of " + StepCount + " — " + StepNameEn((CharacterCreationStep)index);
        }

        /// <summary>Adim gostergesi: gecilen adimlar dolu, mevcut adim isaretli, kalanlar bos.</summary>
        public static string FormatStepIndicator(CharacterCreationStep step)
        {
            int current = (int)step;
            var parts = new List<string>(StepCount);
            for (int i = 0; i < StepCount; i++)
            {
                if (i < current) parts.Add("[x]");
                else if (i == current) parts.Add("[>]");
                else parts.Add("[ ]");
            }
            return string.Join(" ", parts.ToArray()) + "  " + FormatStepLabel(step);
        }

        public static string GetAttributeDescriptionEn(PlayerAttributeKind kind)
        {
            switch (kind)
            {
                case PlayerAttributeKind.Charisma:
                    return "Charisma — better deals, easier bribes, happier customers.";
                case PlayerAttributeKind.StreetSmarts:
                    return "Street Smarts — spot cheats, traps and hot corners sooner.";
                case PlayerAttributeKind.Cool:
                    return "Cool — calm under pressure; raises your street bet limit.";
                default:
                    return "";
            }
        }

        public static string GetSkinToneLabelEn(int skinToneIndex)
        {
            SkinToneOption option = CharacterOptionCatalog.GetSkinTone(skinToneIndex);
            return string.IsNullOrEmpty(option.DisplayNameEn) ? "Medium" : option.DisplayNameEn;
        }
    }
}

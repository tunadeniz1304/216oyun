using System;
using System.Collections.Generic;
using HouseEdge.Core.Contracts;

namespace HouseEdge.Simulation
{
    /// <summary>
    /// Bir ten rengi secenegi (D-11: 3 ten). Baz govde sprite'i orta tonda uretilir
    /// (ART_REQUESTS: chr_player_m/f_body_base, ten icin ayri gorsel yok); bu yuzden
    /// TintR/G/B, secilen tenin orta tona orani olarak hesaplanir ve
    /// LayeredCharacterView base SpriteRenderer.color'a uygular.
    /// </summary>
    public struct SkinToneOption
    {
        public string Id;
        public string DisplayNameEn;
        public string Hex;
        public float TintR;
        public float TintG;
        public float TintB;
    }

    /// <summary>
    /// Dalga 1 karakter yaratma secenek tablolari (D-11) ve karli Id cozumleri.
    /// Id listeleri burada sabitlenir; Outfit/Perk SO asset'leri entegrasyon
    /// asamasinda bu Id'lerle uretilir (bkz. WardrobeManager PR notu).
    /// Sprite dosya adlari (ART_REQUESTS chr_...) SO uzerindeki LayerSprite
    /// referansiyla eslenir; bu katalog sprite bilmez (saf katman).
    /// </summary>
    public static class CharacterOptionCatalog
    {
        // D-11 Dalga 1 sayilari.
        public const int HairOptionCount = 4;
        public const int FaceOptionCount = 3;
        public const int SkinToneCount = 3;
        public const int StarterOutfitOptionCount = 2;

        private static readonly string[] HairMaleIds =
        {
            "hair_m_01", "hair_m_02", "hair_m_03", "hair_m_04"
        };

        private static readonly string[] HairFemaleIds =
        {
            "hair_f_01", "hair_f_02", "hair_f_03", "hair_f_04"
        };

        private static readonly string[] FaceIds =
        {
            "face_01", "face_02", "face_03"
        };

        // ART_REQUESTS PLY notu: acik #F2C9A0, orta #CF9A5F (baz sprite tonu), koyu #8D5A33.
        private static readonly SkinToneOption[] SkinTones = BuildSkinTones();

        private static readonly string[] StarterOutfitMaleIds =
        {
            "starter_outfit_m_01", "starter_outfit_m_02"
        };

        private static readonly string[] StarterOutfitFemaleIds =
        {
            "starter_outfit_f_01", "starter_outfit_f_02"
        };

        private static readonly string[] SignColorIds =
        {
            "sign_gold", "sign_red", "sign_teal", "sign_purple", "sign_white"
        };

        private static readonly string[] SignSymbolIds =
        {
            "symbol_star", "symbol_crown", "symbol_dice",
            "symbol_moon", "symbol_key", "symbol_diamond"
        };

        // Sozlesmede unvan prestij degeri tasiyan bir DTO yok (bkz. PR'daki oneri):
        // gecici tablo buradadir, bilinmeyen unvan 0 sayilir.
        private static readonly Dictionary<string, int> DefaultTitlePrestige =
            new Dictionary<string, int>
            {
                { "title_back_room_owner", 25 },
                { "title_club_boss", 75 },
                { "title_casino_baron", 150 },
                { "title_king_of_harbor", 250 }
            };

        public static IReadOnlyList<string> SignColorIdList => SignColorIds;
        public static IReadOnlyList<string> SignSymbolIdList => SignSymbolIds;

        public static CharacterCreationDraft CreateDefaultDraft()
        {
            return new CharacterCreationDraft
            {
                Gender = CharacterGender.Male,
                HairIndex = 0,
                FaceIndex = 0,
                SkinToneIndex = 1, // orta ton: baz sprite ile tint = 1
                OutfitIndex = 0,
                DisplayName = "",
                Nickname = "",
                VenueName = "",
                SignColorId = SignColorIds[0],
                SignSymbolId = SignSymbolIds[0],
                Charisma = 1,
                StreetSmarts = 1,
                Cool = 1,
                UnspentPoints = 2 // BalanceConfigData.AttributePointsAtStart varsayilani
            };
        }

        public static IReadOnlyList<string> GetHairIds(CharacterGender gender)
        {
            if (gender == CharacterGender.Male) return HairMaleIds;
            if (gender == CharacterGender.Female) return HairFemaleIds;
            return new string[0];
        }

        public static string ResolveHairId(CharacterGender gender, int index)
        {
            IReadOnlyList<string> ids = GetHairIds(gender);
            return IsIndexValid(index, ids.Count) ? ids[index] : "";
        }

        public static string ResolveFaceId(int index)
        {
            return IsIndexValid(index, FaceIds.Length) ? FaceIds[index] : "";
        }

        public static int IndexOfFaceId(string faceId)
        {
            return IndexOf(FaceIds, faceId);
        }

        public static SkinToneOption GetSkinTone(int index)
        {
            if (!IsIndexValid(index, SkinTones.Length))
            {
                return SkinTones[1];
            }
            return SkinTones[index];
        }

        public static string ResolveSkinToneId(int index)
        {
            return IsIndexValid(index, SkinTones.Length) ? SkinTones[index].Id : "";
        }

        public static int IndexOfSkinToneId(string skinToneId)
        {
            for (int i = 0; i < SkinTones.Length; i++)
            {
                if (SkinTones[i].Id == skinToneId) return i;
            }
            return -1;
        }

        public static bool TryGetSkinTone(string skinToneId, out SkinToneOption option)
        {
            int index = IndexOfSkinToneId(skinToneId);
            if (index < 0)
            {
                option = SkinTones[1];
                return false;
            }
            option = SkinTones[index];
            return true;
        }

        public static string ResolveStarterOutfitId(CharacterGender gender, int index)
        {
            string[] ids = null;
            if (gender == CharacterGender.Male) ids = StarterOutfitMaleIds;
            else if (gender == CharacterGender.Female) ids = StarterOutfitFemaleIds;
            if (ids == null) return "";
            return IsIndexValid(index, ids.Length) ? ids[index] : "";
        }

        public static bool IsHairIdForGender(string hairId, CharacterGender gender)
        {
            return IndexOf(GetHairIds(gender), hairId) >= 0;
        }

        public static bool IsFaceId(string faceId)
        {
            return IndexOfFaceId(faceId) >= 0;
        }

        public static bool IsSkinToneId(string skinToneId)
        {
            return IndexOfSkinToneId(skinToneId) >= 0;
        }

        public static bool IsSignColorId(string signColorId)
        {
            return IndexOf(SignColorIds, signColorId) >= 0;
        }

        public static bool IsSignSymbolId(string signSymbolId)
        {
            return IndexOf(SignSymbolIds, signSymbolId) >= 0;
        }

        public static int GetTitlePrestige(string titleId)
        {
            if (string.IsNullOrEmpty(titleId)) return 0;
            int value;
            return DefaultTitlePrestige.TryGetValue(titleId, out value) ? value : 0;
        }

        public static IReadOnlyDictionary<string, int> DefaultTitlePrestigeValues => DefaultTitlePrestige;

        /// <summary>
        /// Dalga 1 Outfit DTO seti: 2 cinsiyet x 4 sac + 2 cinsiyet x 2 baslangic
        /// kiyafeti (D-11). Saclar secimdir, sahip olunan kiyafet listesine girmez;
        /// baslangic kiyafetleri owned+equipped baslar. Fiyat/prestij degerleri
        /// yer tutucudur; kalici denge degerleri Balance entegrasyonunda netlesir.
        /// </summary>
        public static List<OutfitDefinitionData> CreateWave1OutfitDefinitions()
        {
            var list = new List<OutfitDefinitionData>();

            string[] maleHairNames = { "Short Crop", "Slick Back", "Buzz Cut", "Long Wave" };
            string[] femaleHairNames = { "Bob", "Long Straight", "Ponytail", "Curly" };
            for (int i = 0; i < HairMaleIds.Length; i++)
            {
                list.Add(new OutfitDefinitionData
                {
                    Id = HairMaleIds[i],
                    DisplayNameEn = maleHairNames[i],
                    Slot = OutfitSlot.Hair,
                    Gender = CharacterGender.Male,
                    Price = 0,
                    PrestigeValue = 0,
                    RequiredTitleId = "",
                    Wave = 1,
                    IsStarter = true
                });
            }
            for (int i = 0; i < HairFemaleIds.Length; i++)
            {
                list.Add(new OutfitDefinitionData
                {
                    Id = HairFemaleIds[i],
                    DisplayNameEn = femaleHairNames[i],
                    Slot = OutfitSlot.Hair,
                    Gender = CharacterGender.Female,
                    Price = 0,
                    PrestigeValue = 0,
                    RequiredTitleId = "",
                    Wave = 1,
                    IsStarter = true
                });
            }

            list.Add(StarterOutfit(StarterOutfitMaleIds[0], "Street Tee and Jeans", CharacterGender.Male));
            list.Add(StarterOutfit(StarterOutfitMaleIds[1], "Work Jacket and Trousers", CharacterGender.Male));
            list.Add(StarterOutfit(StarterOutfitFemaleIds[0], "Street Tee and Jeans", CharacterGender.Female));
            list.Add(StarterOutfit(StarterOutfitFemaleIds[1], "Work Jacket and Trousers", CharacterGender.Female));
            return list;
        }

        /// <summary>
        /// Dalga 2 magaza onizlemesi (D-11: 6 parca x 2 varyant, ART_REQUESTS
        /// wrd_* dosyalari). Satin alma/giyim API'si WardrobeManager'da hazirdir;
        /// parcalar katalogda Wave=2 ile yer alir, bazilari unvan kilitlidir.
        /// </summary>
        public static List<OutfitDefinitionData> CreateWave2ShopOutfitDefinitions()
        {
            var list = new List<OutfitDefinitionData>
            {
                ShopItem("shop_suit_01", "Classic Charcoal Suit", OutfitSlot.FullBody, 600, 80, ""),
                ShopItem("shop_suit_02", "Cream Dinner Jacket", OutfitSlot.FullBody, 900, 120, "title_club_boss"),
                ShopItem("shop_leather_jacket_01", "Black Biker Jacket", OutfitSlot.FullBody, 500, 60, ""),
                ShopItem("shop_leather_jacket_02", "Brown Bomber Jacket", OutfitSlot.FullBody, 650, 85, "title_back_room_owner"),
                ShopItem("shop_hat_01", "Fedora", OutfitSlot.Hat, 300, 35, "title_back_room_owner"),
                ShopItem("shop_hat_02", "Flat Cap", OutfitSlot.Hat, 180, 20, ""),
                ShopItem("shop_glasses_01", "Sunglasses", OutfitSlot.Eyewear, 250, 30, ""),
                ShopItem("shop_glasses_02", "Round Spectacles", OutfitSlot.Eyewear, 220, 28, ""),
                ShopItem("shop_ring_01", "Gold Signet Ring", OutfitSlot.Accessory, 450, 55, "title_club_boss"),
                ShopItem("shop_ring_02", "Gemstone Silver Ring", OutfitSlot.Accessory, 380, 45, ""),
                ShopItem("shop_watch_01", "Gold Watch", OutfitSlot.Accessory, 800, 100, "title_club_boss"),
                ShopItem("shop_watch_02", "Sport Watch", OutfitSlot.Accessory, 420, 50, "")
            };
            return list;
        }

        private static OutfitDefinitionData StarterOutfit(string id, string displayNameEn, CharacterGender gender)
        {
            return new OutfitDefinitionData
            {
                Id = id,
                DisplayNameEn = displayNameEn,
                Slot = OutfitSlot.FullBody,
                Gender = gender,
                Price = 0,
                PrestigeValue = 10,
                RequiredTitleId = "",
                Wave = 1,
                IsStarter = true
            };
        }

        private static OutfitDefinitionData ShopItem(string id, string displayNameEn, OutfitSlot slot,
            int price, int prestigeValue, string requiredTitleId)
        {
            return new OutfitDefinitionData
            {
                Id = id,
                DisplayNameEn = displayNameEn,
                Slot = slot,
                Gender = CharacterGender.Any,
                Price = price,
                PrestigeValue = prestigeValue,
                RequiredTitleId = requiredTitleId,
                Wave = 2,
                IsStarter = false
            };
        }

        private static bool IsIndexValid(int index, int count)
        {
            return index >= 0 && index < count;
        }

        private static int IndexOf(IReadOnlyList<string> ids, string value)
        {
            if (ids == null || string.IsNullOrEmpty(value)) return -1;
            for (int i = 0; i < ids.Count; i++)
            {
                if (ids[i] == value) return i;
            }
            return -1;
        }

        private static SkinToneOption[] BuildSkinTones()
        {
            // Baz sprite orta ton (#CF9A5F) uretilir; tint = hedef / orta (kanal bazinda).
            SkinToneOption light = MakeSkinTone("skin_light", "Light", "F2C9A0");
            SkinToneOption medium = MakeSkinTone("skin_medium", "Medium", "CF9A5F");
            SkinToneOption dark = MakeSkinTone("skin_dark", "Dark", "8D5A33");
            return new[] { light, medium, dark };
        }

        private static SkinToneOption MakeSkinTone(string id, string displayNameEn, string hex)
        {
            int r = Convert.ToInt32(hex.Substring(0, 2), 16);
            int g = Convert.ToInt32(hex.Substring(2, 2), 16);
            int b = Convert.ToInt32(hex.Substring(4, 2), 16);
            const int mr = 0xCF;
            const int mg = 0x9A;
            const int mb = 0x5F;
            return new SkinToneOption
            {
                Id = id,
                DisplayNameEn = displayNameEn,
                Hex = hex,
                TintR = r / (float)mr,
                TintG = g / (float)mg,
                TintB = b / (float)mb
            };
        }
    }

    /// <summary>
    /// FIX-19 (VP8-20 / VP9-19): karakter yaratmada secilebilir koken (origin)
    /// karti. Her koken tek bir baslangic niteligine +1 verir; kartta baslik,
    /// tek satir aciklama, +1 bonus ve kucuk ikon gosterilir.
    /// </summary>
    public sealed class CharacterOriginOption
    {
        public string Id;
        public string Title;
        public string Description;
        public PlayerAttributeKind BonusAttribute;
        public string IconKey;
    }

    /// <summary>
    /// FIX-19 koken katalogu (R-11 referansindaki CHOOSE ORIGIN kartlari).
    /// Uc koken uc farkli nitelige +1 verir; varsayilan ilk karttir (Dock Rat).
    /// Bonus, mevcut dagitim puani dengesini bozmaz: toplam verilen puan
    /// AttributePointsAtStart + 1 olur, harcanabilir puan (UnspentPoints) ayni kalir.
    /// </summary>
    public static class CharacterOriginCatalog
    {
        public const string DockRatId = "origin_dock_rat";
        public const string ExBookkeeperId = "origin_ex_bookkeeper";
        public const string StreetHustlerId = "origin_street_hustler";
        public const string DefaultOriginId = DockRatId;
        public const int Count = 3;

        private static readonly CharacterOriginOption[] Origins =
        {
            new CharacterOriginOption
            {
                Id = DockRatId,
                Title = "Dock Rat",
                Description = "Dockside eye for trouble before it walks in.",
                BonusAttribute = PlayerAttributeKind.StreetSmarts,
                IconKey = "eyeball"
            },
            new CharacterOriginOption
            {
                Id = ExBookkeeperId,
                Title = "Ex-Bookkeeper",
                Description = "Ledger brain and a silver tongue.",
                BonusAttribute = PlayerAttributeKind.Charisma,
                IconKey = "bank"
            },
            new CharacterOriginOption
            {
                Id = StreetHustlerId,
                Title = "Street Hustler",
                Description = "Poker face that never cracks.",
                BonusAttribute = PlayerAttributeKind.Cool,
                IconKey = "poker-hand"
            }
        };

        public static IReadOnlyList<CharacterOriginOption> All => Origins;

        public static CharacterOriginOption Get(int index)
        {
            if (index < 0 || index >= Origins.Length) return null;
            return Origins[index];
        }

        public static CharacterOriginOption Find(string originId)
        {
            if (string.IsNullOrEmpty(originId)) return null;
            for (int i = 0; i < Origins.Length; i++)
            {
                if (Origins[i].Id == originId) return Origins[i];
            }
            return null;
        }

        public static bool IsValidId(string originId)
        {
            return Find(originId) != null;
        }

        /// <summary>Bos/bilinmeyen koken (eski kayit) varsayilan karta duser.</summary>
        public static string NormalizeId(string originId)
        {
            CharacterOriginOption found = Find(originId);
            return found != null ? found.Id : DefaultOriginId;
        }

        public static int IndexOf(string originId)
        {
            if (string.IsNullOrEmpty(originId)) return -1;
            for (int i = 0; i < Origins.Length; i++)
            {
                if (Origins[i].Id == originId) return i;
            }
            return -1;
        }

        public static int GetAttributeBonus(string originId, PlayerAttributeKind kind)
        {
            CharacterOriginOption option = Find(originId);
            return option != null && option.BonusAttribute == kind ? 1 : 0;
        }

        public static string GetAttributeDisplayName(PlayerAttributeKind kind)
        {
            switch (kind)
            {
                case PlayerAttributeKind.Charisma: return "Charisma";
                case PlayerAttributeKind.StreetSmarts: return "Street Smarts";
                case PlayerAttributeKind.Cool: return "Cool";
                default: return "";
            }
        }

        public static string FormatBonusEn(string originId)
        {
            CharacterOriginOption option = Find(originId);
            return option == null ? "" : "+1 " + GetAttributeDisplayName(option.BonusAttribute);
        }

        public static string FormatSummaryLine(string originId)
        {
            CharacterOriginOption option = Find(NormalizeId(originId));
            if (option == null) return "";
            return option.Title + " (" + FormatBonusEn(option.Id) + ")";
        }

        public static int GetAttribute(CharacterCreationDraft draft, PlayerAttributeKind kind)
        {
            if (draft == null) return CharacterValidator.MinAttributeValue;
            switch (kind)
            {
                case PlayerAttributeKind.Charisma: return draft.Charisma;
                case PlayerAttributeKind.StreetSmarts: return draft.StreetSmarts;
                case PlayerAttributeKind.Cool: return draft.Cool;
                default: return CharacterValidator.MinAttributeValue;
            }
        }

        public static void SetAttribute(CharacterCreationDraft draft, PlayerAttributeKind kind, int value)
        {
            if (draft == null) return;
            switch (kind)
            {
                case PlayerAttributeKind.Charisma: draft.Charisma = value; break;
                case PlayerAttributeKind.StreetSmarts: draft.StreetSmarts = value; break;
                case PlayerAttributeKind.Cool: draft.Cool = value; break;
            }
        }
    }
}

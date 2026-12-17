using System;
using System.Collections.Generic;
using System.Globalization;
using HouseEdge.Core;
using HouseEdge.Core.Contracts;
using HouseEdge.Managers;
using HouseEdge.Simulation;

namespace HouseEdge.MiniGames
{
    /// <summary>
    /// Mekân mini oyun görsellerinin saf kararları (UX-C / P5, H-10):
    /// kart sprite anahtarı (Art/Cards dosya adlarıyla bire bir), rulet cep
    /// rengi/çark sırası, slot sembol rengi ve bahis fişi hesabı.
    /// Unity'ye dokunmaz; görünüm katmanı bu kararları çizer.
    /// </summary>
    public static class MiniGameVisualPlanner
    {
        /// <summary>Bahis fişleri ($).</summary>
        public static readonly int[] BetChipDenominations = { 10, 25, 50, 100, 500 };

        // ---------------------------------------------------------------- kabuk / sahne sanatı (P10 + P11A)

        /// <summary>Ortak casino kabuk arka planı (P10, 1920x1080).</summary>
        public const string ShellBackgroundSpriteKey = "casino_shell_bg";

        /// <summary>Modal arkasındaki marquee çerçeve (P10, 1344x756).</summary>
        public const string MarqueePanelFrameSpriteKey = "mg_marquee_panel_frame";

        /// <summary>Host tür sırası: Hi-Lo, Roulette, Slot, Blackjack (sekme sırasıyla aynı).</summary>
        public static readonly string[] EmblemSpriteKeys =
        {
            "mg_emblem_hilo", "mg_emblem_roulette", "mg_emblem_lucky_slots", "mg_emblem_blackjack"
        };

        /// <summary>Oyun başına tam ekran sahne arka planı; Slot için null (ortak kabuk kullanılır).</summary>
        public static readonly string[] KindBackdropSpriteKeys =
        {
            "mg_bg_hilo_table_a", "mg_bg_roulette_scene_a", null, "mg_bg_blackjack_table_a"
        };

        /// <summary>P11A slot sembol sayfası dilim adları (üst satır düz, alt satır madalyon).</summary>
        public static readonly string[] SlotSymbolSheetSliceNames =
        {
            "mg_slot_cherry", "mg_slot_lemon", "mg_slot_bell", "mg_slot_bar", "mg_slot_seven", "mg_slot_diamond"
        };

        public static readonly string[] SlotSymbolAltSheetSliceNames =
        {
            "mg_slot_cherry_alt", "mg_slot_lemon_alt", "mg_slot_bell_alt",
            "mg_slot_bar_alt", "mg_slot_seven_alt", "mg_slot_diamond_alt"
        };

        /// <summary>P11A barbut zar sayfası dilim adları (1-6, üst satır 1-3, alt satır 4-6).</summary>
        public static readonly string[] DiceSheetSliceNames =
        {
            "mg_die_1", "mg_die_2", "mg_die_3", "mg_die_4", "mg_die_5", "mg_die_6"
        };

        /// <summary>P11A VFX sayfaları 4x2 = 8 kare; kare adları sayfa ön ekiyle üretilir.</summary>
        public const int VfxFrameCount = 8;

        public static readonly string[] VfxConfettiFrameNames = BuildFrameNames("mg_vfx_confetti_gold_");
        public static readonly string[] VfxCoinBurstFrameNames = BuildFrameNames("mg_vfx_coin_burst_");
        public static readonly string[] VfxStarFrameNames = BuildFrameNames("mg_vfx_star_sparkle_");
        public static readonly string[] VfxChipFrameNames = BuildFrameNames("mg_vfx_chip_scatter_");

        private static string[] BuildFrameNames(string prefix)
        {
            var names = new string[VfxFrameCount];
            for (int i = 0; i < VfxFrameCount; i++) names[i] = prefix + (i + 1).ToString(CultureInfo.InvariantCulture);
            return names;
        }

        /// <summary>Host oyun türünün 0..3 dizin sırası (bilinmeyen türde 0 = Hi-Lo).</summary>
        public static int HostKindIndex(GameKind kind)
        {
            switch (kind)
            {
                case GameKind.Roulette: return 1;
                case GameKind.Slot: return 2;
                case GameKind.Blackjack: return 3;
                default: return 0;
            }
        }

        public static string EmblemSpriteKey(GameKind kind)
        {
            return EmblemSpriteKeys[HostKindIndex(kind)];
        }

        public static string KindBackdropSpriteKey(GameKind kind)
        {
            return KindBackdropSpriteKeys[HostKindIndex(kind)];
        }

        /// <summary>Rulet çarkı sprite'ı P11A sanat tabanı mı (kod overlay'i yalnız numaraları çizer)?</summary>
        public static bool IsRouletteWheelArtSpriteName(string spriteName)
        {
            if (string.IsNullOrEmpty(spriteName)) return false;
            return spriteName.StartsWith("mg_roulette_wheel_base", StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>Avrupa rulet çarkı cep sırası (0'dan başlayarak saat yönü).</summary>
        public static readonly string[] EuropeanWheelOrder =
        {
            "0", "32", "15", "19", "4", "21", "2", "25", "17", "34", "6", "27", "13",
            "36", "11", "30", "8", "23", "10", "5", "24", "16", "33", "1", "20", "14",
            "31", "9", "22", "18", "29", "7", "28", "12", "35", "3", "26"
        };

        private static readonly int[] RedNumbers =
        {
            1, 3, 5, 7, 9, 12, 14, 16, 18, 19, 21, 23, 25, 27, 30, 32, 34, 36
        };

        private static readonly string[] FallbackPalette =
        {
            "red", "blue", "green", "purple", "orange", "gray"
        };

        // ---------------------------------------------------------------- kart

        public static string SuitWord(Suit suit)
        {
            switch (suit)
            {
                case Suit.Hearts: return "hearts";
                case Suit.Diamonds: return "diamonds";
                case Suit.Clubs: return "clubs";
                default: return "spades";
            }
        }

        /// <summary>Art/Cards dosya kökü: card_hearts_02, card_spades_A, card_clubs_Q ...</summary>
        public static string CardSpriteKey(int rank, Suit suit)
        {
            return "card_" + SuitWord(suit) + "_" + RankToken(rank);
        }

        public static string CardSpriteKey(CardState card)
        {
            return CardSpriteKey(card.Rank, card.Suit);
        }

        public static string RankToken(int rank)
        {
            switch (rank)
            {
                case 1: return "A";
                case 11: return "J";
                case 12: return "Q";
                case 13: return "K";
                default:
                    if (rank < 10) return "0" + Math.Max(0, rank);
                    return rank.ToString();
            }
        }

        public static string RankWord(int rank)
        {
            switch (rank)
            {
                case 1: return "ace";
                case 11: return "jack";
                case 12: return "queen";
                case 13: return "king";
                default: return rank.ToString();
            }
        }

        /// <summary>
        /// Sprite sözlüğünde denenecek anahtarlar: önce gerçek asset adı,
        /// sonra eski host adayları (geri uyum) ve tek-sprite Unity içe
        /// aktarımının eklediği "_0" soneki (FIX-15: 10/rank kaybına karşı).
        /// </summary>
        public static List<string> CardSpriteCandidates(int rank, Suit suit)
        {
            string suitWord = SuitWord(suit);
            string rankWord = RankWord(rank);
            var candidates = new List<string>();
            AddUnique(candidates, CardSpriteKey(rank, suit));
            AddUnique(candidates, "card_" + suitWord + "_" + rank);
            AddUnique(candidates, rankWord + "_of_" + suitWord);
            AddUnique(candidates, "card_" + rankWord + "_" + suitWord);
            AddUnique(candidates, rankWord + suitWord);
            AddUnique(candidates, suitWord + rankWord);
            // Unity tek-sprite içe aktarımı sprite adına "_0" ekleyebilir
            // (ör. card_clubs_10 -> card_clubs_10_0); dosya adı eşleşmesi korunur.
            AddUnique(candidates, CardSpriteKey(rank, suit) + "_0");
            return candidates;
        }

        /// <summary>
        /// FIX-21: kart sprite sözlüğü anahtarı her zaman küçük harftir.
        /// Face kartlarda (A/J/Q/K) dosya adı büyük harf taşıdığı için
        /// ("card_hearts_K") ham adayla arama yapmak null döndürüyordu;
        /// tüm adaylar ve sözlük anahtarları bu yardımcıyla normalize edilir.
        /// </summary>
        public static string NormalizeCardSpriteKey(string spriteName)
        {
            if (string.IsNullOrEmpty(spriteName)) return "";
            return spriteName.Trim().ToLowerInvariant();
        }

        /// <summary>
        /// Bir Sprite adından sözlüğe yazılacak anahtarlar: küçük harf tam ad
        /// ("card_hearts_k_0") + Unity "_0" soneki kırpılmış dosya adı
        /// ("card_hearts_k").
        /// </summary>
        public static List<string> CardSpriteLookupKeys(string spriteName)
        {
            var keys = new List<string>();
            string key = NormalizeCardSpriteKey(spriteName);
            if (string.IsNullOrEmpty(key)) return keys;
            AddUnique(keys, key);
            if (key.EndsWith("_0", StringComparison.Ordinal) && key.Length > 2)
            {
                AddUnique(keys, key.Substring(0, key.Length - 2));
            }
            return keys;
        }

        private static void AddUnique(List<string> list, string value)
        {
            if (string.IsNullOrEmpty(value)) return;
            string key = NormalizeCardSpriteKey(value);
            if (key.Length > 0 && !list.Contains(key)) list.Add(key);
        }

        // ---------------------------------------------------------------- rulet

        /// <summary>Cep etiketi için renk tokenı: "red" / "black" / "green" (boş girişte "").</summary>
        public static string RoulettePocketColorLabel(string pocketLabel)
        {
            if (string.IsNullOrEmpty(pocketLabel)) return "";
            string label = pocketLabel.Trim();
            if (label == "0" || label == "00") return "green";
            int pocket;
            if (!int.TryParse(label, out pocket)) return "green";
            return IsRedNumber(pocket) ? "red" : "black";
        }

        public static bool IsRedNumber(int pocket)
        {
            for (int i = 0; i < RedNumbers.Length; i++)
                if (RedNumbers[i] == pocket) return true;
            return false;
        }

        /// <summary>Çarktaki dizin; "00" ek cep olarak 37, bilinmeyen -1.</summary>
        public static int RouletteWheelIndex(string pocketLabel)
        {
            if (string.IsNullOrEmpty(pocketLabel)) return -1;
            string label = pocketLabel.Trim();
            if (label == "00") return EuropeanWheelOrder.Length;
            for (int i = 0; i < EuropeanWheelOrder.Length; i++)
                if (EuropeanWheelOrder[i] == label) return i;
            return -1;
        }

        public static int RouletteWheelSegmentCount
        {
            get { return EuropeanWheelOrder.Length + 1; }
        }

        /// <summary>
        /// V57: çark üzerindeki cep açısı (derece, 0 = saat 12, saat yönü pozitif).
        /// Avrupa diziliminde 0 en üstte; bilinmeyen cep 0 döner.
        /// </summary>
        public static float RouletteWheelAngleDegrees(string pocketLabel)
        {
            int index = RouletteWheelIndex(pocketLabel);
            if (index < 0 || index >= EuropeanWheelOrder.Length) return 0f;
            return index * (360f / EuropeanWheelOrder.Length);
        }

        /// <summary>V57: kazanan cep etiketinin rulet tahtasındaki hücre kodu ("straight:32", "straight:0").</summary>
        public static string RouletteWinningCellCode(string pocketLabel)
        {
            if (string.IsNullOrEmpty(pocketLabel)) return "";
            string label = pocketLabel.Trim();
            if (label == "0" || label == "00") return "straight:" + label;
            int pocket;
            if (!int.TryParse(label, out pocket) || pocket < 1 || pocket > 36) return "";
            return "straight:" + pocket.ToString(CultureInfo.InvariantCulture);
        }

        // ---------------------------------------------------------------- rulet (FIX-15)

        /// <summary>LAST NUMBERS listesinde tutulan en fazla geçmiş sayı (en az 6-8 hedefi).</summary>
        public const int RouletteHistoryLimit = 7;

        /// <summary>
        /// Rulet bahis hücresinin kısa etiketi (seçili altın kapsül içinde 18 px koyu
        /// metin olarak görünür). "RED"/"BLACK"/"EVEN"/"ODD"/"1 TO 18"/"19 TO 36"/
        /// "1ST 12".."3RD 12"/"2:1"/"0".."36"; bilinmeyen kod "".
        /// </summary>
        public static string RouletteCellLabel(string betCode)
        {
            string code = NormalizeRouletteBetCode(betCode);
            if (string.IsNullOrEmpty(code)) return "";
            if (code.StartsWith("straight:", StringComparison.Ordinal))
                return code.Substring("straight:".Length);
            switch (code)
            {
                case "low": return "1 TO 18";
                case "high": return "19 TO 36";
                case "even": return "EVEN";
                case "odd": return "ODD";
                case "red": return "RED";
                case "black": return "BLACK";
                case "dozen1": return "1ST 12";
                case "dozen2": return "2ND 12";
                case "dozen3": return "3RD 12";
                case "column1":
                case "column2":
                case "column3": return "2:1";
                default: return code.ToUpperInvariant();
            }
        }

        /// <summary>Çuhadaki tüm seçilebilir bahis kodları (etiket testi/doğrulaması için).</summary>
        public static List<string> AllRouletteBetCodes()
        {
            var codes = new List<string>();
            codes.Add("straight:0");
            for (int n = 1; n <= 36; n++) codes.Add("straight:" + n.ToString());
            codes.Add("column3"); codes.Add("column2"); codes.Add("column1");
            codes.Add("dozen1"); codes.Add("dozen2"); codes.Add("dozen3");
            codes.Add("low"); codes.Add("even"); codes.Add("red");
            codes.Add("black"); codes.Add("odd"); codes.Add("high");
            return codes;
        }

        /// <summary>Bahis kodunu "straight:N" / küçük harf dış bahis biçimine normalize eder.</summary>
        public static string NormalizeRouletteBetCode(string code)
        {
            if (string.IsNullOrEmpty(code)) return "";
            string value = code.Trim().ToLowerInvariant();
            int number;
            if (int.TryParse(value, out number) && number >= 0 && number <= 36)
                return "straight:" + number.ToString();
            if (value == "00") return "straight:00";
            return value;
        }

        // ---------------------------------------------------------------- blackjack (FIX-15)

        /// <summary>Blackjack kart puanı: A=11 (yumuşak), 10/J/Q/K=10, diğerleri sayı.</summary>
        public static int BlackjackCardValue(CardState card)
        {
            if (card.Rank <= 0) return 0;
            if (card.Rank == 1) return 11;
            if (card.Rank >= 10) return 10;
            return card.Rank;
        }

        /// <summary>
        /// FIX-21: ekranda görünen rank etiketi (baştaki sıfır yok):
        /// A, 2..10, J, Q, K. Dosya adı için RankToken kullanılmaya devam eder.
        /// </summary>
        public static string RankLabel(int rank)
        {
            if (rank <= 0) return "";
            switch (rank)
            {
                case 1: return "A";
                case 11: return "J";
                case 12: return "Q";
                case 13: return "K";
                default: return rank.ToString(CultureInfo.InvariantCulture);
            }
        }

        /// <summary>
        /// Blackjack dealer etiketi: delikli kart gizliyken "Dealer: 5 + ?",
        /// "Dealer: 10 + ?", "Dealer: K + ?" (baştaki sıfır yok); açıldığında
        /// "Dealer: 17" / "Dealer: 5".
        /// </summary>
        public static string BlackjackDealerLabel(bool holeHidden, CardState upCard, int dealerTotal)
        {
            if (!holeHidden) return "Dealer: " + Math.Max(0, dealerTotal).ToString(CultureInfo.InvariantCulture);
            if (upCard.Rank <= 0) return "Dealer";
            return "Dealer: " + RankLabel(upCard.Rank) + " + ?";
        }

        public static string BlackjackPlayerLabel(int total)
        {
            return "You: " + Math.Max(0, total).ToString(CultureInfo.InvariantCulture);
        }

        /// <summary>Bahis tutarı bir fiş değerine birebir eşitse o fiş seçilidir; değilse 0.</summary>
        public static int SelectedBetChip(int bet)
        {
            for (int i = 0; i < BetChipDenominations.Length; i++)
            {
                if (BetChipDenominations[i] == bet) return bet;
            }
            return 0;
        }

        // ---------------------------------------------------------------- slot

        /// <summary>Sembol görseli yoksa kullanılacak renk tokenı (bilinen sembol adları + deterministik yedek).</summary>
        public static string SlotSymbolColorToken(string symbolId)
        {
            if (string.IsNullOrEmpty(symbolId)) return "gray";
            string id = symbolId.ToLowerInvariant();
            if (id.IndexOf("seven", StringComparison.Ordinal) >= 0) return "gold";
            if (id.IndexOf("diamond", StringComparison.Ordinal) >= 0
                || id.IndexOf("gem", StringComparison.Ordinal) >= 0) return "cyan";
            if (id.IndexOf("cherry", StringComparison.Ordinal) >= 0) return "red";
            if (id.IndexOf("lemon", StringComparison.Ordinal) >= 0) return "yellow";
            if (id.IndexOf("bell", StringComparison.Ordinal) >= 0) return "gold";
            if (id.IndexOf("bar", StringComparison.Ordinal) >= 0) return "navy";
            if (id.IndexOf("star", StringComparison.Ordinal) >= 0) return "purple";
            if (id.IndexOf("coin", StringComparison.Ordinal) >= 0) return "amber";
            if (id.IndexOf("clover", StringComparison.Ordinal) >= 0) return "green";
            if (id.IndexOf("heart", StringComparison.Ordinal) >= 0) return "red";
            uint roll = VenueCrowdPlanner.StableHash("slot|" + id) % (uint)FallbackPalette.Length;
            return FallbackPalette[(int)roll];
        }

        /// <summary>Üç makara aynı (boş olmayan) semboldeyse kazanç çizgisi.</summary>
        public static bool SlotIsWinningLine(IReadOnlyList<string> reelSymbolIds)
        {
            if (reelSymbolIds == null || reelSymbolIds.Count < 3) return false;
            string first = reelSymbolIds[0];
            if (string.IsNullOrEmpty(first)) return false;
            return first == reelSymbolIds[1] && first == reelSymbolIds[2];
        }

        // ---------------------------------------------------------------- bahis fişi

        /// <summary>Mekân masasında tavan: kasanın tamamı.</summary>
        public static int MaxBetForCash(int cash)
        {
            return Math.Max(0, cash);
        }

        /// <summary>Bahis rayındaki tavan etiketi (BUG-R8-09: kasa varken asla "Max $0" olmaz).</summary>
        public static string MaxBetLabel(int cash)
        {
            return "Max $" + MaxBetForCash(cash);
        }

        /// <summary>Fiş ekle/çıkar; sonuç [0, tavan] aralığına kelepçelenir (tavan 0 ise üst sınır yok sayılmaz, 0 kalır).</summary>
        public static int ApplyChip(int currentBet, int chipAmount, int maxBet)
        {
            int next = Math.Max(0, currentBet) + chipAmount;
            if (next < 0) next = 0;
            if (maxBet >= 0 && next > maxBet) next = maxBet;
            return next;
        }

        /// <summary>+/− adımı: verilen adım kadar kaydır, aynı kelepçe.</summary>
        public static int AdjustBet(int currentBet, int delta, int maxBet)
        {
            return ApplyChip(currentBet, delta, maxBet);
        }

        // ---------------------------------------------------------------- koltuk (H-11)

        /// <summary>MiniGamePlayerHost'un sunabildiği oyun türleri.</summary>
        public static bool IsHostGameKind(GameKind kind)
        {
            return kind == GameKind.HiLo || kind == GameKind.Roulette
                || kind == GameKind.Slot || kind == GameKind.Blackjack;
        }

        /// <summary>Yerleşimin oyun türü: yerleşimdeki tür, yoksa eşya tanımı.</summary>
        public static GameKind ResolvePlacementKind(ItemPlacementState placement, IContentCatalog catalog)
        {
            if (placement == null) return GameKind.None;
            if (placement.GameKind != GameKind.None) return placement.GameKind;
            ItemDefinitionData item;
            if (catalog != null && catalog.TryGetItem(placement.ItemDefinitionId, out item) && item != null)
            {
                return item.GameKind;
            }
            return GameKind.None;
        }

        /// <summary>
        /// Oyuncunun oturabileceği yerleşimler (H-11): aktif mekânda kurulu,
        /// host oyunu olan, bozuk olmayan ve gerekiyorsa krupiyesi atanmış
        /// eşyalar. Liste oda/yerleşim sırasındadır.
        /// </summary>
        public static List<ItemPlacementState> FindPlayablePlacements(GameState state, IContentCatalog catalog)
        {
            var result = new List<ItemPlacementState>();
            VenueInstanceState venue = GameStateAccess.GetActiveVenue(state);
            if (venue == null || venue.Rooms == null) return result;
            for (int r = 0; r < venue.Rooms.Count; r++)
            {
                RoomInstanceState room = venue.Rooms[r];
                if (room == null || room.Placements == null) continue;
                for (int p = 0; p < room.Placements.Count; p++)
                {
                    ItemPlacementState placement = room.Placements[p];
                    if (PlacementBlockReason(state, catalog, placement) == "") result.Add(placement);
                }
            }
            return result;
        }

        /// <summary>Kimliği verilen yerleşim oynanabilirse onu, değilse null döner.</summary>
        public static ItemPlacementState FindPlayablePlacement(GameState state, IContentCatalog catalog, string placementId)
        {
            List<ItemPlacementState> playable = FindPlayablePlacements(state, catalog);
            for (int i = 0; i < playable.Count; i++)
            {
                if (playable[i] != null && playable[i].PlacementId == placementId) return playable[i];
            }
            return null;
        }

        /// <summary>Verilen listede türü verilen ilk koltuk; yoksa null. Tür, yerleşimdeki değer yoksa eşya tanımından çözülür (ResolvePlacementKind ile aynı yol).</summary>
        public static ItemPlacementState FindSeatForKind(IReadOnlyList<ItemPlacementState> playable, GameKind kind, IContentCatalog catalog)
        {
            if (playable == null) return null;
            for (int i = 0; i < playable.Count; i++)
            {
                ItemPlacementState placement = playable[i];
                if (placement != null && ResolvePlacementKind(placement, catalog) == kind) return placement;
            }
            return null;
        }

        /// <summary>
        /// Yerleşimin oturma engeli: "" oynanabilir, "broken" bozuk,
        /// "dealer" krupiye gerekli ama atanmamış, "not_game" host oyunu değil.
        /// </summary>
        public static string PlacementBlockReason(GameState state, IContentCatalog catalog, string placementId)
        {
            VenueInstanceState venue = GameStateAccess.GetActiveVenue(state);
            if (venue == null || venue.Rooms == null || string.IsNullOrEmpty(placementId)) return "not_game";
            for (int r = 0; r < venue.Rooms.Count; r++)
            {
                RoomInstanceState room = venue.Rooms[r];
                if (room == null || room.Placements == null) continue;
                for (int p = 0; p < room.Placements.Count; p++)
                {
                    ItemPlacementState placement = room.Placements[p];
                    if (placement != null && placement.PlacementId == placementId)
                    {
                        return PlacementBlockReason(state, catalog, placement);
                    }
                }
            }
            return "not_game";
        }

        private static string PlacementBlockReason(GameState state, IContentCatalog catalog, ItemPlacementState placement)
        {
            if (placement == null) return "not_game";
            if (placement.IsBroken) return "broken";
            if (!IsHostGameKind(ResolvePlacementKind(placement, catalog))) return "not_game";
            if (VenueSnapshotCalculator.PlacementRequiresDealer(placement, catalog)
                && StaffManager.GetAssignedDealer(state, placement.PlacementId) == null)
            {
                return "dealer";
            }
            return "";
        }

        /// <summary>
        /// Koltuğun kuralı: yerleşimin varyantı/RTP'si varsa o, yoksa oyun
        /// tanımının varsayılanı (gece snapshot'ındaki çözümlemeyle aynı sıra).
        /// </summary>
        public static void ResolveSeatRule(ItemPlacementState placement, GameDefinitionData definition,
            out string variantId, out float targetRtp)
        {
            variantId = "";
            targetRtp = 0.92f;
            if (placement != null && !string.IsNullOrEmpty(placement.RuleVariantId))
            {
                variantId = placement.RuleVariantId;
            }
            else if (definition != null && definition.RuleVariants != null && definition.RuleVariants.Count > 0
                && definition.RuleVariants[0] != null)
            {
                variantId = definition.RuleVariants[0].Id ?? "";
            }
            if (placement != null && placement.TargetRtp > 0.01f && placement.TargetRtp < 1f)
            {
                targetRtp = placement.TargetRtp;
            }
            else if (definition != null && definition.DefaultRtp > 0f)
            {
                targetRtp = definition.DefaultRtp;
            }
        }

        // ---------------------------------------------------------------- sonuç (H-16)

        /// <summary>Büyük kazanç eşiği: net, bahsin en az 4 katı (jackpot sesi + juice).</summary>
        public static bool IsJackpotWin(int netProfit, int bet)
        {
            return bet > 0 && netProfit >= bet * 4;
        }

        /// <summary>Sonuç rengi belirteci: "gold" büyük kazanç, "green" kazanç, "red" kayıp, "neutral" sıfır.</summary>
        public static string ResultColorToken(int netProfit, int bet)
        {
            if (IsJackpotWin(netProfit, bet)) return "gold";
            if (netProfit > 0) return "green";
            if (netProfit < 0) return "red";
            return "neutral";
        }
    }

    /// <summary>
    /// FIX-15: rulet LAST NUMBERS geçmişi. Her spin yeni bir RouletteSession
    /// nesnesi yarattığı için geçmiş oturum değişiminde SIFIRLANMAZ; yalnız
    /// Reset() ile (host kapanınca / oyun türü değişince) temizlenir. Yeni
    /// oturumda aynı sayı tekrar gelse bile listeye yeni giriş olarak eklenir.
    /// </summary>
    public class RouletteHistoryLog
    {
        private readonly List<string> _pockets = new List<string>();
        private string _lastSeen = "";
        private readonly int _limit;

        public RouletteHistoryLog(int limit = MiniGameVisualPlanner.RouletteHistoryLimit)
        {
            _limit = Math.Max(1, limit);
        }

        public int Limit { get { return _limit; } }
        public IReadOnlyList<string> Pockets { get { return _pockets; } }
        public int Count { get { return _pockets.Count; } }

        /// <summary>Yeni spin oturumu başladı: geçmiş korunur, "görülen son cep" sıfırlanır.</summary>
        public void BeginSession()
        {
            _lastSeen = "";
        }

        public void Reset()
        {
            _pockets.Clear();
            _lastSeen = "";
        }

        /// <summary>Cep etiketi değiştiyse listenin başına ekler; eklediyse true.</summary>
        public bool Observe(string pocket)
        {
            if (string.IsNullOrEmpty(pocket)) return false;
            string value = pocket.Trim();
            if (value.Length == 0 || value == _lastSeen) return false;
            _lastSeen = value;
            _pockets.Insert(0, value);
            while (_pockets.Count > _limit) _pockets.RemoveAt(_pockets.Count - 1);
            return true;
        }
    }
}

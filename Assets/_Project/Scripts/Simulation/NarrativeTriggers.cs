using System;
using System.Collections.Generic;
using HouseEdge.Core;
using HouseEdge.Core.Contracts;

namespace HouseEdge.Simulation
{
    /// <summary>Anlatim araci turu (D-20): gazete manseti, telefon, ara sahne.</summary>
    public enum NarrativeKind
    {
        Newspaper = 0,
        PhoneCall = 1,
        Cutscene = 2
    }

    /// <summary>Hangi olayda hangi anlatim parcasinin acilacagini soyleyen tetikler.</summary>
    public enum NarrativeTriggerKind
    {
        None = 0,
        FirstVenue = 1,
        VenueTier2Opening = 2,
        VenueTier3Opening = 3,
        RankChanged = 4,
        RankOne = 5,
        Raid = 6,
        BigJackpot = 7,
        Foreclosure = 8,
        CommissionerHeat = 9,
        RizaDue = 10,
        NecmiStreet = 11
    }

    [Serializable]
    public class NewspaperEntry
    {
        public string Id = "";
        public NarrativeTriggerKind Trigger = NarrativeTriggerKind.None;
        public string HeadlineEn = "";
        public string SubheadlineEn = "";
        public string BodyEn = "";
        /// <summary>ui_newspaper_template gibi sablon/gorsel anahtari.</summary>
        public string ImageId = "ui_newspaper_template";
    }

    [Serializable]
    public class PhoneCallEntry
    {
        public string Id = "";
        public NarrativeTriggerKind Trigger = NarrativeTriggerKind.None;
        public string CallerEn = "";
        public string PortraitId = "";
        public string LineEn = "";
        public string SubLineEn = "";
    }

    [Serializable]
    public class CutsceneFrame
    {
        public string ImageId = "";
        public string CaptionEn = "";
        public string SpeakerEn = "";
    }

    [Serializable]
    public class CutsceneEntry
    {
        public string Id = "";
        public NarrativeTriggerKind Trigger = NarrativeTriggerKind.None;
        public string TitleEn = "";
        public List<CutsceneFrame> Frames = new List<CutsceneFrame>();
    }

    /// <summary>
    /// Anlatim icerik kumesi (content/narrative/*.json semasi). Saf veri:
    /// Unity bagimliligi yok, EditMode/dotnet testlerinde dogrudan kullanilir.
    /// Metinlerde yer tutucular: {venue} {player} {amount} {rank} {night}.
    /// </summary>
    public class NarrativeContent
    {
        public List<NewspaperEntry> Newspapers = new List<NewspaperEntry>();
        public List<PhoneCallEntry> PhoneCalls = new List<PhoneCallEntry>();
        public List<CutsceneEntry> Cutscenes = new List<CutsceneEntry>();

        public NewspaperEntry FindNewspaper(string id)
        {
            for (int i = 0; i < Newspapers.Count; i++)
            {
                if (Newspapers[i] != null && Newspapers[i].Id == id) return Newspapers[i];
            }
            return null;
        }

        public PhoneCallEntry FindPhone(string id)
        {
            for (int i = 0; i < PhoneCalls.Count; i++)
            {
                if (PhoneCalls[i] != null && PhoneCalls[i].Id == id) return PhoneCalls[i];
            }
            return null;
        }

        public CutsceneEntry FindCutscene(string id)
        {
            for (int i = 0; i < Cutscenes.Count; i++)
            {
                if (Cutscenes[i] != null && Cutscenes[i].Id == id) return Cutscenes[i];
            }
            return null;
        }
    }

    /// <summary>
    /// Varsayilan Ingilizce anlatim metinleri (D-18) ve
    /// content/narrative/*.json semasini ayristiran katalog.
    /// Varsayilanlar AAA JSON dosyalariyla bire bir ayni iceriktir;
    /// panel Resources'tan JSON bulursa onu kullanir, bulamazsa bunlara duser.
    /// </summary>
    public static class NarrativeCatalog
    {
        public const string NewspaperTemplateImageId = "ui_newspaper_template";
        public const string PhoneTemplateImageId = "ui_phone_template";

        public static NarrativeContent CreateDefaults()
        {
            NarrativeContent content = new NarrativeContent();
            content.Newspapers.AddRange(CreateDefaultNewspapers());
            content.PhoneCalls.AddRange(CreateDefaultPhoneCalls());
            content.Cutscenes.AddRange(CreateDefaultCutscenes());
            return content;
        }

        public static List<NewspaperEntry> CreateDefaultNewspapers()
        {
            return new List<NewspaperEntry>
            {
                new NewspaperEntry
                {
                    Id = "first_venue", Trigger = NarrativeTriggerKind.FirstVenue,
                    HeadlineEn = "NEW CLUB LIGHTS UP THE HARBOR!",
                    SubheadlineEn = "{venue} opens its doors on the docks",
                    BodyEn = "A fresh set of lamps burned through the fog last night as {venue} welcomed its first guests. Old harbor hands raised a glass and muttered that the docks had not seen a door worth knocking on in years.",
                    ImageId = NewspaperTemplateImageId
                },
                new NewspaperEntry
                {
                    Id = "rank_changed", Trigger = NarrativeTriggerKind.RankChanged,
                    HeadlineEn = "RANK SHAKE-UP ON THE WATERFRONT!",
                    SubheadlineEn = "The league table turns again — {player} climbs to #{rank}",
                    BodyEn = "The weekly ledger was nailed to the harbor board at dawn and half the waterfront is arguing over it. {player} now sits at number {rank}, and the bookmakers are already sharpening their pencils.",
                    ImageId = NewspaperTemplateImageId
                },
                new NewspaperEntry
                {
                    Id = "rank_one", Trigger = NarrativeTriggerKind.RankOne,
                    HeadlineEn = "KING OF THE HARBOR CROWNED!",
                    SubheadlineEn = "{player} takes the top spot on the docks",
                    BodyEn = "There is a new name at the top of the harbor ledger. {player} outlasted the old houses, the loud rivals and the wettest nights of the season. The crown, around here, is made of neon — and tonight it fits.",
                    ImageId = NewspaperTemplateImageId
                },
                new NewspaperEntry
                {
                    Id = "raid", Trigger = NarrativeTriggerKind.Raid,
                    HeadlineEn = "DAWN RAID ROCKS THE DOCKS!",
                    SubheadlineEn = "Sirens, seals and one very bad morning at the harbor",
                    BodyEn = "Boots on wet stone before sunrise. Inspectors swept the floor, counted the till and left a fresh wax seal and a longer silence behind them. The harbor is talking, and nobody is talking loudly.",
                    ImageId = NewspaperTemplateImageId
                },
                new NewspaperEntry
                {
                    Id = "big_jackpot", Trigger = NarrativeTriggerKind.BigJackpot,
                    HeadlineEn = "JACKPOT! FORTUNE SMILES ON THE HARBOR!",
                    SubheadlineEn = "A ${amount} win lights up the night",
                    BodyEn = "The lamps seemed to burn brighter when the reels finally agreed. A ${amount} jackpot landed on the docks last night, and by the time the fog lifted every bar stool on the waterfront had a new millionaire story.",
                    ImageId = NewspaperTemplateImageId
                },
                new NewspaperEntry
                {
                    Id = "foreclosure", Trigger = NarrativeTriggerKind.Foreclosure,
                    HeadlineEn = "SEALED AT DAWN!",
                    SubheadlineEn = "The locks go on {venue}",
                    BodyEn = "Credit collectors came with the milk trucks. By the time the gulls settled, {venue} stood dark behind fresh seals and a paper notice nobody wanted to read twice. The harbor remembers, and so do the ledgers.",
                    ImageId = NewspaperTemplateImageId
                }
            };
        }

        public static List<PhoneCallEntry> CreateDefaultPhoneCalls()
        {
            return new List<PhoneCallEntry>
            {
                new PhoneCallEntry
                {
                    Id = "commissioner_heat", Trigger = NarrativeTriggerKind.CommissionerHeat,
                    CallerEn = "Commissioner Haydar",
                    PortraitId = "chr_commissioner_haydar_portrait_angry",
                    LineEn = "Mind the heat in your place. The whole harbor can feel it through the fog — and so can I.",
                    SubLineEn = "Cool the room down, or I will do it for you. Personally."
                },
                new PhoneCallEntry
                {
                    Id = "riza_due", Trigger = NarrativeTriggerKind.RizaDue,
                    CallerEn = "Riza",
                    PortraitId = "chr_tefeci_riza_portrait_cold",
                    LineEn = "Money talks, friend. Mine is asking when it comes home.",
                    SubLineEn = "Miss the next one and we renegotiate. My way, not yours."
                },
                new PhoneCallEntry
                {
                    Id = "necmi_street", Trigger = NarrativeTriggerKind.NecmiStreet,
                    CallerEn = "Kara Necmi",
                    PortraitId = "chr_kara_necmi_portrait_serious",
                    LineEn = "Your pockets sound emptier than a Sunday dock, kid. I can hear the gulls laughing.",
                    SubLineEn = "Here's $100 to keep you in the game tonight. End the night under $10 and you owe me."
                }
            };
        }

        public static List<CutsceneEntry> CreateDefaultCutscenes()
        {
            return new List<CutsceneEntry>
            {
                Cutscene("first_opening", NarrativeTriggerKind.FirstVenue, "Opening Night",
                    Frame("cut_opening_night_tier1", "One borrowed key, one dusty room, and a sign that buzzes like a hornet.", ""),
                    Frame("cut_opening_night_tier1_2", "Kara Necmi leans on the doorframe. \"Light the lamps, kid. The harbor is watching.\"", "Kara Necmi"),
                    Frame("cut_opening_night_tier1_3", "Somewhere down the wet street a bass note rolls in. The night has started.", "")),
                Cutscene("tier2_opening", NarrativeTriggerKind.VenueTier2Opening, "The Club Opens",
                    Frame("cut_opening_club_tier2", "A bigger room, a brighter sign, and a door that finally means something.", ""),
                    Frame("cut_opening_club_tier2", "\"Twice the tables, twice the trouble,\" Necmi says, grinning at the new rent.", "Kara Necmi"),
                    Frame("cut_opening_club_tier2", "The harbor notices. The harbor always notices.", "")),
                Cutscene("tier3_opening", NarrativeTriggerKind.VenueTier3Opening, "The Casino Opens",
                    Frame("cut_opening_casino_tier3", "Glass, brass and a carpet thick enough to bury a loud argument.", ""),
                    Frame("cut_opening_casino_tier3", "\"You built this out of corner money and nerve,\" Necmi whispers.", "Kara Necmi"),
                    Frame("cut_opening_casino_tier3", "Every lamp on the waterfront seems to lean a little closer.", "")),
                Cutscene("first_raid", NarrativeTriggerKind.Raid, "The First Raid",
                    Frame("cut_first_raid", "Boots on wet stone. Torches in the fog. The till goes very quiet.", ""),
                    Frame("cut_first_raid", "\"Everyone stay where I can see you. Ledger first, questions later.\"", "Commissioner Haydar"),
                    Frame("cut_first_raid", "By dawn the lamps are out and the harbor has a new story.", "")),
                Cutscene("foreclosure", NarrativeTriggerKind.Foreclosure, "Seized at Dawn",
                    Frame("cut_foreclosure", "They came before the gulls. Tags, seals, and a truck idling in the fog.", ""),
                    Frame("cut_foreclosure", "\"Most valuable first,\" the collector says, almost kindly.", "Riza's men"),
                    Frame("cut_foreclosure", "A dark room full of echoes. The ledger closes — for now.", "")),
                Cutscene("rank_one", NarrativeTriggerKind.RankOne, "King of the Harbor",
                    Frame("cut_rank_one", "The weekly ledger goes up on the board. One name sits at the top.", ""),
                    Frame("cut_rank_one", "\"King of the Harbor,\" Necmi says, and buys the first round.", "Kara Necmi"),
                    Frame("cut_rank_one", "Neon on wet stone. The crown is made of light tonight.", ""))
            };
        }

        private static CutsceneFrame Frame(string imageId, string captionEn, string speakerEn)
        {
            return new CutsceneFrame { ImageId = imageId, CaptionEn = captionEn, SpeakerEn = speakerEn };
        }

        private static CutsceneEntry Cutscene(string id, NarrativeTriggerKind trigger, string titleEn, params CutsceneFrame[] frames)
        {
            var entry = new CutsceneEntry { Id = id, Trigger = trigger, TitleEn = titleEn };
            entry.Frames.AddRange(frames);
            return entry;
        }

        public static NarrativeTriggerKind ParseTrigger(string value)
        {
            switch ((value ?? "").Trim().ToLowerInvariant())
            {
                case "first_venue": return NarrativeTriggerKind.FirstVenue;
                case "venue_tier2_opening": return NarrativeTriggerKind.VenueTier2Opening;
                case "venue_tier3_opening": return NarrativeTriggerKind.VenueTier3Opening;
                case "rank_changed": return NarrativeTriggerKind.RankChanged;
                case "rank_one": return NarrativeTriggerKind.RankOne;
                case "raid": return NarrativeTriggerKind.Raid;
                case "big_jackpot": return NarrativeTriggerKind.BigJackpot;
                case "foreclosure": return NarrativeTriggerKind.Foreclosure;
                case "commissioner_heat": return NarrativeTriggerKind.CommissionerHeat;
                case "riza_due": return NarrativeTriggerKind.RizaDue;
                case "necmi_street": return NarrativeTriggerKind.NecmiStreet;
                default: return NarrativeTriggerKind.None;
            }
        }

        public static string TriggerKey(NarrativeTriggerKind trigger)
        {
            switch (trigger)
            {
                case NarrativeTriggerKind.FirstVenue: return "first_venue";
                case NarrativeTriggerKind.VenueTier2Opening: return "venue_tier2_opening";
                case NarrativeTriggerKind.VenueTier3Opening: return "venue_tier3_opening";
                case NarrativeTriggerKind.RankChanged: return "rank_changed";
                case NarrativeTriggerKind.RankOne: return "rank_one";
                case NarrativeTriggerKind.Raid: return "raid";
                case NarrativeTriggerKind.BigJackpot: return "big_jackpot";
                case NarrativeTriggerKind.Foreclosure: return "foreclosure";
                case NarrativeTriggerKind.CommissionerHeat: return "commissioner_heat";
                case NarrativeTriggerKind.RizaDue: return "riza_due";
                case NarrativeTriggerKind.NecmiStreet: return "necmi_street";
                default: return "none";
            }
        }

        /// <summary>{"newspapers":[{id,trigger,headline_en,subheadline_en,body_en,image_id}]}</summary>
        public static bool TryParseNewspapers(string json, out List<NewspaperEntry> entries, out string error)
        {
            entries = new List<NewspaperEntry>();
            error = "";
            EventsJsonValue array;
            if (!TryGetArray(json, "newspapers", out array, out error)) return false;
            for (int i = 0; i < array.ArrayValue.Count; i++)
            {
                EventsJsonValue item = array.ArrayValue[i];
                if (item == null || item.Kind != EventsJsonKind.Object) { entries = new List<NewspaperEntry>(); error = "narrative_newspaper_invalid"; return false; }
                string id = Str(item, "id");
                string headline = FirstStr(item, "headline_en", "headline");
                if (string.IsNullOrEmpty(id) || string.IsNullOrEmpty(headline)) { entries = new List<NewspaperEntry>(); error = "narrative_newspaper_incomplete"; return false; }
                entries.Add(new NewspaperEntry
                {
                    Id = id,
                    Trigger = ParseTrigger(FirstStr(item, "trigger")),
                    HeadlineEn = headline,
                    SubheadlineEn = FirstStr(item, "subheadline_en", "subheadline"),
                    BodyEn = FirstStr(item, "body_en", "body"),
                    ImageId = FirstStr(item, "image_id", "image")
                });
                if (string.IsNullOrEmpty(entries[i].ImageId)) entries[i].ImageId = NewspaperTemplateImageId;
            }
            return entries.Count > 0;
        }

        /// <summary>{"phone_calls":[{id,trigger,caller_en,portrait_id,line_en,subline_en}]}</summary>
        public static bool TryParsePhoneCalls(string json, out List<PhoneCallEntry> entries, out string error)
        {
            entries = new List<PhoneCallEntry>();
            error = "";
            EventsJsonValue array;
            if (!TryGetArray(json, "phone_calls", out array, out error)) return false;
            for (int i = 0; i < array.ArrayValue.Count; i++)
            {
                EventsJsonValue item = array.ArrayValue[i];
                if (item == null || item.Kind != EventsJsonKind.Object) { entries = new List<PhoneCallEntry>(); error = "narrative_phone_invalid"; return false; }
                string id = Str(item, "id");
                string line = FirstStr(item, "line_en", "line");
                if (string.IsNullOrEmpty(id) || string.IsNullOrEmpty(line)) { entries = new List<PhoneCallEntry>(); error = "narrative_phone_incomplete"; return false; }
                entries.Add(new PhoneCallEntry
                {
                    Id = id,
                    Trigger = ParseTrigger(FirstStr(item, "trigger")),
                    CallerEn = FirstStr(item, "caller_en", "caller"),
                    PortraitId = FirstStr(item, "portrait_id", "portrait"),
                    LineEn = line,
                    SubLineEn = FirstStr(item, "subline_en", "sub_line_en", "subline")
                });
            }
            return entries.Count > 0;
        }

        /// <summary>{"cutscenes":[{id,trigger,title_en,frames:[{image_id,caption_en,speaker_en}]}]}</summary>
        public static bool TryParseCutscenes(string json, out List<CutsceneEntry> entries, out string error)
        {
            entries = new List<CutsceneEntry>();
            error = "";
            EventsJsonValue array;
            if (!TryGetArray(json, "cutscenes", out array, out error)) return false;
            for (int i = 0; i < array.ArrayValue.Count; i++)
            {
                EventsJsonValue item = array.ArrayValue[i];
                if (item == null || item.Kind != EventsJsonKind.Object) { entries = new List<CutsceneEntry>(); error = "narrative_cutscene_invalid"; return false; }
                string id = Str(item, "id");
                EventsJsonValue frames = item.Get("frames");
                if (string.IsNullOrEmpty(id) || frames == null || frames.Kind != EventsJsonKind.Array || frames.ArrayValue.Count == 0)
                {
                    entries = new List<CutsceneEntry>(); error = "narrative_cutscene_incomplete"; return false;
                }
                var entry = new CutsceneEntry
                {
                    Id = id,
                    Trigger = ParseTrigger(FirstStr(item, "trigger")),
                    TitleEn = FirstStr(item, "title_en", "title")
                };
                for (int f = 0; f < frames.ArrayValue.Count; f++)
                {
                    EventsJsonValue frameNode = frames.ArrayValue[f];
                    if (frameNode == null || frameNode.Kind != EventsJsonKind.Object) { entries = new List<CutsceneEntry>(); error = "narrative_cutscene_frame_invalid"; return false; }
                    string caption = FirstStr(frameNode, "caption_en", "caption");
                    if (string.IsNullOrEmpty(caption)) { entries = new List<CutsceneEntry>(); error = "narrative_cutscene_frame_incomplete"; return false; }
                    entry.Frames.Add(new CutsceneFrame
                    {
                        ImageId = FirstStr(frameNode, "image_id", "image"),
                        CaptionEn = caption,
                        SpeakerEn = FirstStr(frameNode, "speaker_en", "speaker")
                    });
                }
                entries.Add(entry);
            }
            return entries.Count > 0;
        }

        private static bool TryGetArray(string json, string key, out EventsJsonValue array, out string error)
        {
            array = null;
            error = "";
            if (string.IsNullOrWhiteSpace(json)) { error = "narrative_json_empty"; return false; }
            EventsJsonParseResult parsed = EventsJsonParser.Parse(json);
            if (!parsed.Success || parsed.Root == null)
            {
                error = parsed.Errors.Count > 0 ? parsed.Errors[0] : "narrative_json_invalid";
                return false;
            }
            array = parsed.Root.Get(key);
            if (array == null && parsed.Root.Kind == EventsJsonKind.Array) array = parsed.Root;
            if (array == null || array.Kind != EventsJsonKind.Array || array.ArrayValue.Count == 0)
            {
                error = "narrative_entries_missing";
                array = null;
                return false;
            }
            return true;
        }

        private static string Str(EventsJsonValue item, string key)
        {
            EventsJsonValue value = item.Get(key);
            return value != null ? value.AsString("") : "";
        }

        private static string FirstStr(EventsJsonValue item, params string[] keys)
        {
            for (int i = 0; i < keys.Length; i++)
            {
                string value = Str(item, keys[i]);
                if (!string.IsNullOrEmpty(value)) return value;
            }
            return "";
        }
    }

    /// <summary>
    /// Degerlendirilen tek bir anlatim gosterimi. SeenKey, GameState
    /// bayragina yazilan tek-seferlik anahtardir; director bunu panel
    /// gercekten gosterildiginde NarrativeTriggers.MarkSeen ile isaretler.
    /// </summary>
    public class NarrativeEvent
    {
        public NarrativeKind Kind = NarrativeKind.Newspaper;
        public NarrativeTriggerKind Trigger = NarrativeTriggerKind.None;
        public string EntryId = "";
        public string SeenKey = "";
        public int NightNumber = 0;
        public int Amount = 0;
        public int Rank = 0;
        public string VenueName = "";
    }

    /// <summary>
    /// Tetik degerlendirici (saf). Hangi olayda hangi manset/telefon/ara
    /// sahne acilacagini soyler; hicbir seyi MUTATE ETMEZ (bayrak yazmak
    /// MarkSeen'dedir, panel bekleme kuyrugu director'dadir). Boylece ayni
    /// degerlendirme ikinci kez bos donmesi icin once gosterilmis olmali.
    /// Kural ozeti:
    ///  - ilk mekan: ara sahne (bir kez) + gazete (bir kez);
    ///    basamak 2/3 acilislarinda ayri ara sahneler (bir kez).
    ///  - siralama: haftalik anlik goruntu degisti -> gazete (gece basina bir);
    ///    sira 1 ise ayrica "Liman'in Kralı" ara sahnesi (bir kez) + gazete.
    ///  - baskin: rapor RaidTriggered -> gazete (gece basina) + ilk baskin
    ///    ara sahnesi (bir kez).
    ///  - buyuk jackpot: rapor baglami + kariyerin en buyuk tek oyun kazanci
    ///    esigi asildi -> gazete (tutar basina bir).
    ///  - haciz: rapor ForeclosureTriggered veya EndReason=Foreclosed ->
    ///    ara sahne + gazete (bir kez).
    ///  - telefonlar: isi yukselince Komiser; kacirilan taksit varsa Riza
    ///    (gece basina); sokakta nakit dibe vurunca / IOU borcu varsa Necmi.
    /// </summary>
    public static class NarrativeTriggers
    {
        public const int BigJackpotThreshold = 500;
        public const int CommissionerHeatThreshold = 70;
        public const int NecmiLowCashThreshold = 100;

        public static List<NarrativeEvent> Evaluate(GameState state, NightReport report, NarrativeContent content)
        {
            var events = new List<NarrativeEvent>();
            if (state == null || content == null) return events;

            VenueInstanceState activeVenue = GameStateAccess.GetActiveVenue(state);
            string venueName = VenueNameOrFallback(activeVenue);
            int night = state.NightNumber;

            // --- Ilk mekan acilisi ---
            if (activeVenue != null)
            {
                AddCutscene(events, state, content, "first_opening", NarrativeTriggerKind.FirstVenue, SeenKey("first_opening"), night, 0, 0, venueName);
                AddNewspaper(events, state, content, "first_venue", NarrativeTriggerKind.FirstVenue, SeenKey("first_venue"), night, 0, 0, venueName);
                if (activeVenue.Tier == VenueTier.Tier2)
                {
                    AddCutscene(events, state, content, "tier2_opening", NarrativeTriggerKind.VenueTier2Opening, SeenKey("tier2_opening"), night, 0, 0, venueName);
                }
                else if (activeVenue.Tier == VenueTier.Tier3)
                {
                    AddCutscene(events, state, content, "tier3_opening", NarrativeTriggerKind.VenueTier3Opening, SeenKey("tier3_opening"), night, 0, 0, venueName);
                }
            }

            // --- Haftalik siralama degisimi / birincilik ---
            int rank;
            int rankNight;
            int previousRank;
            if (TryGetPlayerRankChange(state, out rank, out rankNight, out previousRank) && rank != previousRank)
            {
                if (rank == 1)
                {
                    AddCutscene(events, state, content, "rank_one", NarrativeTriggerKind.RankOne, SeenKey("rank_one"), rankNight, 0, rank, venueName);
                    AddNewspaper(events, state, content, "rank_one", NarrativeTriggerKind.RankOne, SeenKey("rank_one") + "_n" + rankNight, rankNight, 0, rank, venueName);
                }
                else
                {
                    AddNewspaper(events, state, content, "rank_changed", NarrativeTriggerKind.RankChanged, SeenKey("rank_changed") + "_n" + rankNight, rankNight, 0, rank, venueName);
                }
            }

            // --- Baskin (rapor baglami gerekir) ---
            if (report != null && (report.RaidTriggered || ContainsMajor(report, "raid_triggered")))
            {
                int raidNight = report.NightNumber > 0 ? report.NightNumber : night;
                AddNewspaper(events, state, content, "raid", NarrativeTriggerKind.Raid, SeenKey("raid") + "_n" + raidNight, raidNight, 0, 0, venueName);
                AddCutscene(events, state, content, "first_raid", NarrativeTriggerKind.Raid, SeenKey("first_raid"), raidNight, 0, 0, venueName);
            }

            // --- Haciz ---
            bool foreclosed = (report != null && report.ForeclosureTriggered)
                || state.EndReason == GameEndReason.Foreclosed;
            if (foreclosed)
            {
                AddCutscene(events, state, content, "foreclosure", NarrativeTriggerKind.Foreclosure, SeenKey("foreclosure") + "_cut", night, 0, 0, venueName);
                AddNewspaper(events, state, content, "foreclosure", NarrativeTriggerKind.Foreclosure, SeenKey("foreclosure") + "_news", night, 0, 0, venueName);
            }

            // --- Buyuk jackpot (rapor baglami gerekir; kariyer rekoru eşiği) ---
            if (report != null && state.Career != null && state.Career.BiggestMiniGameWin >= BigJackpotThreshold)
            {
                bool jackpotMarked = ContainsMajor(report, "jackpot") || ContainsMajor(report, "instant_jackpot") || ContainsMajor(report, "jackpot_winner");
                if (jackpotMarked || report.GrossGamingRevenue >= BigJackpotThreshold)
                {
                    int amount = state.Career.BiggestMiniGameWin;
                    AddNewspaper(events, state, content, "big_jackpot", NarrativeTriggerKind.BigJackpot, SeenKey("big_jackpot") + "_a" + amount, night, amount, 0, venueName);
                }
            }

            // --- Telefonlar (durumdan turetilir) ---
            if (state.Resources != null && state.Resources.Heat >= CommissionerHeatThreshold)
            {
                AddPhone(events, state, content, "commissioner_heat", NarrativeTriggerKind.CommissionerHeat, SeenKey("commissioner_heat"), night, venueName);
            }
            if (HasMissedDebt(state))
            {
                AddPhone(events, state, content, "riza_due", NarrativeTriggerKind.RizaDue, SeenKey("riza_due") + "_n" + night, night, venueName);
            }
            if (ShouldCallNecmi(state))
            {
                AddPhone(events, state, content, "necmi_street", NarrativeTriggerKind.NecmiStreet, SeenKey("necmi_street"), night, venueName);
            }

            return events;
        }

        public static string SeenKey(string entryId)
        {
            return "narrative_seen_" + (entryId ?? "");
        }

        public static bool IsSeen(GameState state, string seenKey)
        {
            if (state == null || string.IsNullOrEmpty(seenKey)) return true;
            return GameStateAccess.GetFlagBool(state, seenKey, false);
        }

        public static void MarkSeen(GameState state, NarrativeEvent narrativeEvent)
        {
            if (state == null || narrativeEvent == null || string.IsNullOrEmpty(narrativeEvent.SeenKey)) return;
            GameStateAccess.SetFlag(state, narrativeEvent.SeenKey, true, narrativeEvent.NightNumber);
        }

        /// <summary>Yer tutuculari doldurur: {venue} {player} {amount} {rank} {night}.</summary>
        public static string Format(string text, NarrativeEvent narrativeEvent, GameState state)
        {
            if (string.IsNullOrEmpty(text)) return "";
            string venue = narrativeEvent != null && !string.IsNullOrEmpty(narrativeEvent.VenueName)
                ? narrativeEvent.VenueName
                : VenueNameOrFallback(state != null ? GameStateAccess.GetActiveVenue(state) : null);
            string player = state != null && state.Player != null
                ? (!string.IsNullOrEmpty(state.Player.Nickname) ? state.Player.Nickname
                    : (!string.IsNullOrEmpty(state.Player.DisplayName) ? state.Player.DisplayName : "Player"))
                : "Player";
            int amount = narrativeEvent != null ? narrativeEvent.Amount : 0;
            int rank = narrativeEvent != null ? narrativeEvent.Rank : 0;
            int night = narrativeEvent != null && narrativeEvent.NightNumber > 0
                ? narrativeEvent.NightNumber
                : (state != null ? state.NightNumber : 0);

            return text
                .Replace("{venue}", venue)
                .Replace("{player}", player)
                .Replace("{amount}", amount.ToString())
                .Replace("{rank}", rank.ToString())
                .Replace("{night}", night.ToString());
        }

        public static NewspaperEntry FormatNewspaper(NewspaperEntry entry, NarrativeEvent narrativeEvent, GameState state)
        {
            if (entry == null) return null;
            return new NewspaperEntry
            {
                Id = entry.Id,
                Trigger = entry.Trigger,
                HeadlineEn = Format(entry.HeadlineEn, narrativeEvent, state),
                SubheadlineEn = Format(entry.SubheadlineEn, narrativeEvent, state),
                BodyEn = Format(entry.BodyEn, narrativeEvent, state),
                ImageId = entry.ImageId
            };
        }

        public static PhoneCallEntry FormatPhone(PhoneCallEntry entry, NarrativeEvent narrativeEvent, GameState state)
        {
            if (entry == null) return null;
            return new PhoneCallEntry
            {
                Id = entry.Id,
                Trigger = entry.Trigger,
                CallerEn = Format(entry.CallerEn, narrativeEvent, state),
                PortraitId = entry.PortraitId,
                LineEn = Format(entry.LineEn, narrativeEvent, state),
                SubLineEn = Format(entry.SubLineEn, narrativeEvent, state)
            };
        }

        public static CutsceneEntry FormatCutscene(CutsceneEntry entry, NarrativeEvent narrativeEvent, GameState state)
        {
            if (entry == null) return null;
            var formatted = new CutsceneEntry
            {
                Id = entry.Id,
                Trigger = entry.Trigger,
                TitleEn = Format(entry.TitleEn, narrativeEvent, state)
            };
            if (entry.Frames != null)
            {
                for (int i = 0; i < entry.Frames.Count; i++)
                {
                    CutsceneFrame frame = entry.Frames[i];
                    if (frame == null) continue;
                    formatted.Frames.Add(new CutsceneFrame
                    {
                        ImageId = frame.ImageId,
                        CaptionEn = Format(frame.CaptionEn, narrativeEvent, state),
                        SpeakerEn = Format(frame.SpeakerEn, narrativeEvent, state)
                    });
                }
            }
            return formatted;
        }

        /// <summary>Oyuncunun en son haftalik sirasi gecmis anlik goruntuyle karsilastirilir.</summary>
        public static bool TryGetPlayerRankChange(GameState state, out int rank, out int rankNight, out int previousRank)
        {
            rank = 0;
            rankNight = 0;
            previousRank = 0;
            if (state == null || state.LatestRankSnapshot == null || state.LatestRankSnapshot.Entries == null)
            {
                return false;
            }
            rankNight = state.LatestRankSnapshot.NightNumber;
            if (rankNight <= 0) return false;
            if (!TryFindPlayerRank(state.LatestRankSnapshot, out rank)) return false;

            WeeklyRankSnapshotState previous = null;
            if (state.RankHistory != null)
            {
                for (int i = 0; i < state.RankHistory.Count; i++)
                {
                    WeeklyRankSnapshotState candidate = state.RankHistory[i];
                    if (candidate == null) continue;
                    if (candidate.NightNumber >= rankNight) continue;
                    if (previous == null || candidate.NightNumber > previous.NightNumber) previous = candidate;
                }
            }
            if (previous == null) return false;
            return TryFindPlayerRank(previous, out previousRank);
        }

        private static bool TryFindPlayerRank(WeeklyRankSnapshotState snapshot, out int rank)
        {
            rank = 0;
            if (snapshot == null || snapshot.Entries == null) return false;
            for (int i = 0; i < snapshot.Entries.Count; i++)
            {
                RankEntryState entry = snapshot.Entries[i];
                if (entry != null && entry.IsPlayer)
                {
                    rank = entry.Rank;
                    return rank > 0;
                }
            }
            return false;
        }

        private static bool ContainsMajor(NightReport report, string majorEventId)
        {
            if (report == null || report.MajorEventIds == null) return false;
            for (int i = 0; i < report.MajorEventIds.Count; i++)
            {
                if (report.MajorEventIds[i] == majorEventId) return true;
            }
            return false;
        }

        private static bool HasMissedDebt(GameState state)
        {
            if (state == null || state.Debts == null) return false;
            for (int i = 0; i < state.Debts.Count; i++)
            {
                DebtState debt = state.Debts[i];
                if (debt != null && debt.Status == DebtStatus.Active && debt.ConsecutiveMissed >= 1) return true;
            }
            return false;
        }

        private static bool ShouldCallNecmi(GameState state)
        {
            if (state == null) return false;
            if (state.CurrentMode == NightMode.Street && state.Resources != null
                && state.Resources.Cash < NecmiLowCashThreshold)
            {
                return true;
            }
            if (state.Debts != null)
            {
                for (int i = 0; i < state.Debts.Count; i++)
                {
                    DebtState debt = state.Debts[i];
                    if (debt != null && debt.Status == DebtStatus.Active && debt.Source == DebtSource.IOU) return true;
                }
            }
            return false;
        }

        private static string VenueNameOrFallback(VenueInstanceState venue)
        {
            if (venue != null && !string.IsNullOrEmpty(venue.DisplayName)) return venue.DisplayName;
            return "the new place";
        }

        private static void AddNewspaper(List<NarrativeEvent> events, GameState state, NarrativeContent content,
            string entryId, NarrativeTriggerKind trigger, string seenKey, int night, int amount, int rank, string venueName)
        {
            if (content.FindNewspaper(entryId) == null) return;
            AddEvent(events, state, NarrativeKind.Newspaper, trigger, entryId, seenKey, night, amount, rank, venueName);
        }

        private static void AddPhone(List<NarrativeEvent> events, GameState state, NarrativeContent content,
            string entryId, NarrativeTriggerKind trigger, string seenKey, int night, string venueName)
        {
            if (content.FindPhone(entryId) == null) return;
            AddEvent(events, state, NarrativeKind.PhoneCall, trigger, entryId, seenKey, night, 0, 0, venueName);
        }

        private static void AddCutscene(List<NarrativeEvent> events, GameState state, NarrativeContent content,
            string entryId, NarrativeTriggerKind trigger, string seenKey, int night, int amount, int rank, string venueName)
        {
            if (content.FindCutscene(entryId) == null) return;
            AddEvent(events, state, NarrativeKind.Cutscene, trigger, entryId, seenKey, night, amount, rank, venueName);
        }

        private static void AddEvent(List<NarrativeEvent> events, GameState state, NarrativeKind kind,
            NarrativeTriggerKind trigger, string entryId, string seenKey, int night, int amount, int rank, string venueName)
        {
            if (IsSeen(state, seenKey)) return;
            for (int i = 0; i < events.Count; i++)
            {
                if (events[i].SeenKey == seenKey) return;
            }
            events.Add(new NarrativeEvent
            {
                Kind = kind,
                Trigger = trigger,
                EntryId = entryId,
                SeenKey = seenKey,
                NightNumber = night,
                Amount = amount,
                Rank = rank,
                VenueName = venueName
            });
        }
    }

    /// <summary>
    /// Ara sahne durum makinesi (saf; CutscenePlayer bunu sarar).
    /// Play bos kare listesinde aninda biter. Advance bir kare ilerler ya da
    /// son kareden sonra bitirir; degisim olduysa true doner, bitmis durumda
    /// false. Skip her durumda bitirir.
    /// </summary>
    public class CutsceneSession
    {
        private CutsceneEntry _entry;
        private int _index = -1;

        public bool IsPlaying { get; private set; }
        public bool IsFinished { get; private set; }

        public CutsceneEntry Entry
        {
            get { return _entry; }
        }

        public int Index
        {
            get { return _index; }
        }

        public int FrameCount
        {
            get { return _entry != null && _entry.Frames != null ? _entry.Frames.Count : 0; }
        }

        public CutsceneFrame CurrentFrame
        {
            get
            {
                if (!IsPlaying || _entry == null || _entry.Frames == null) return null;
                if (_index < 0 || _index >= _entry.Frames.Count) return null;
                return _entry.Frames[_index];
            }
        }

        public string ProgressText
        {
            get { return IsPlaying && FrameCount > 0 ? (_index + 1) + " / " + FrameCount : ""; }
        }

        public void Play(CutsceneEntry entry)
        {
            _entry = entry;
            _index = -1;
            IsPlaying = false;
            IsFinished = false;
            if (entry == null || entry.Frames == null || entry.Frames.Count == 0)
            {
                IsFinished = true;
                return;
            }
            _index = 0;
            IsPlaying = true;
        }

        public bool Advance()
        {
            if (!IsPlaying) return false;
            _index++;
            if (_index >= FrameCount)
            {
                IsPlaying = false;
                IsFinished = true;
                return true;
            }
            return true;
        }

        public void Skip()
        {
            if (IsFinished && !IsPlaying) return;
            IsPlaying = false;
            IsFinished = true;
            if (_entry != null && FrameCount > 0 && _index < 0) _index = 0;
        }
    }
}

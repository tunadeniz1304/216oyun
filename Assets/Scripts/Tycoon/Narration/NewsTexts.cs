using System;
using System.Collections.Generic;

// Gazetenin yazıları. Yalnız veri: hangi haberin ne zaman basılacağı Press içinde.
// Yer tutucular: {venue} mekânımız ("the nightclub"), cümle başında {Venue}; {rival} rakip. Her haber en çok bir paragraf.

namespace Casino.Tycoon
{
    /// Haberin gazeteye girme gücü.
    public enum Ink
    {
        /// Yer varsa ve son gazeteden beri birkaç gece geçtiyse basılır, yoksa eskir.
        Small,
        /// Yer varsa basılır, yoksa eskir.
        Big,
        /// Söz verilmiş ya da bir kere olur: o sabah yer yoksa sıradaki sabahı bekler.
        Sure,
        /// Ertesi sabah kesin çıkar.
        Always
    }

    public sealed class NewsStory
    {
        public string key;
        public Ink ink;
        /// Aynı gece birden çok şey olduysa büyük olan basılır.
        public int rank;
        /// Haber her basıldığında sıradaki yazı gelir.
        public (string head, string text)[] runs;
    }

    /// Gazetenin köşesindeki "Tonight" satırı ve o geceye etkisi (#841). Çarpan 1: dokunmaz.
    public sealed class TonightNews
    {
        public string key, text;
        public float guests = 1, drinks = 1, robbery = 1;
        /// pull: bu tipin gelenler içindeki ağırlığı.
        public GuestType who;
        public float pull = 1;
        /// Doğruysa bir grup denizci gelir (#915). Çarpanı yoktur: etkisi grubun kendisidir.
        public bool crew;
    }

    public static class NewsTexts
    {
        public const string Masthead = "THE HARBOR HERALD";

        public const string NumberOne = "number-one", Whale = "first-whale", Seizure = "seizure", Raid = "raid", Interview = "interview",
            NoComment = "no-comment", Robbery = "robbery", Brawl = "brawl", RivalRaid = "rival-raid", Notice = "notice", Star = "famous-face";
        /// Açılış haberi her mekânda ayrı yazıdır.
        public static string Opening(int tier) => "opening-" + tier;

        public static string QuietOpening(int tier) => "opening-quiet-" + tier;
        public static string Opening(int tier, int guests) => NightNumbers.BusyOpening(tier, guests) ? Opening(tier) : QuietOpening(tier);

        static NewsStory Story(string key, Ink ink, int rank, params (string head, string text)[] runs) => new() { key = key, ink = ink, rank = rank, runs = runs };

        public static readonly NewsStory[] All =
        {
            // ---------- bir kere olanlar ----------
            Story(Opening(1), Ink.Always, 100,
                ("Lights on behind the coffee house", "The old back room by the harbor was full last night. Everyone we asked was only there for the coffee. Nobody was holding a cup.")),
            Story(Opening(2), Ink.Always, 100,
                ("New nightclub wakes the Market", "An empty warehouse is now the loudest building in the Market. The queue reached the corner before midnight, and the neighbours reached for their earplugs.")),
            Story(Opening(3), Ink.Always, 100,
                ("Casino opens under the seaside hotel", "Long black cars filled the coast road until three in the morning. Hotel guests complained about the noise, then went downstairs to join it.")),
            Story(QuietOpening(1), Ink.Always, 100,
                ("A quiet start behind the coffee house", "The back room opened last night. Out front, the loudest sound was still a spoon tapping a tea glass.")),
            Story(QuietOpening(2), Ink.Always, 100,
                ("New nightclub lets the Market sleep", "The lights came on at the old warehouse. The neighbours had bought earplugs for opening night. They kept the receipt.")),
            Story(QuietOpening(3), Ink.Always, 100,
                ("A quiet bet under the hotel", "A casino opened in the hotel basement last night. The desk upstairs took more calls about breakfast than about the new tables.")),
            Story(NumberOne, Ink.Sure, 95,
                ("The harbor has a new king", "It began in the back room of a coffee house. This week it earned more than any other house in the city. The rivals have sent flowers, and nobody has dared to read the cards.")),
            Story(Whale, Ink.Sure, 80,
                ("Big spender seen at {venue}", "A guest in a cream suit played at the private tables and went home happy. Nobody would give us a name.")),

            // ---------- söz verilmiş ----------
            Story(Interview, Ink.Sure, 75,
                ("“We only sell a good evening”", "The owner of {venue} talked to this paper for an hour and answered none of our questions. We left with three good stories that we cannot print."),
                ("An evening with the owner of {venue}", "Our reporter was offered a chair, a drink and no straight answers. The chair was comfortable."),
                ("{Venue} speaks to the paper again", "The owner says the business is honest, the guests are happy and the noise is music. We could confirm the noise.")),

            Story(Star, Ink.Sure, 72,
                ("Famous face spotted at {venue}", "Dark glasses, a long coat and a very short smile. We are told the photo took itself."),
                ("The same dark glasses, the same chair", "The star came back to {venue} and asked not to be noticed. Our photographer noticed twice."),
                ("Star has a quiet night, loudly", "Half the town now claims to have sat at the next table. {Venue} does not have that many tables.")),

            // ---------- olaylar ----------
            Story(Seizure, Ink.Big, 70,
                ("Empty corners at {venue}", "Men with a list carried the furniture out of {venue} yesterday morning. The list was longer than the van, so they came back twice."),
                ("The movers know the way by now", "Unpaid bills have walked out of {venue} once more, on four wooden legs. The owner held the door.")),
            Story(Raid, Ink.Big, 65,
                ("Police visit {venue}, leave empty-handed", "Officers spent part of last night at {venue} and found nothing worth writing down. The guests finished their drinks standing up."),
                ("Blue lights again at {venue}", "The police came back to {venue} last night. Neighbours say both sides now greet each other by name."),
                ("Raid ends with a polite goodnight", "It was loud for ten minutes and quiet for the rest of the night. {Venue} opens again this evening, as if nothing had happened.")),
            Story(Robbery, Ink.Small, 45,
                ("Robber helps himself at {venue}", "A man walked into {venue} with empty pockets and left in a hurry. The police are looking for someone who can run."),
                ("Another robber leaves {venue} with cash", "{Venue} has lost money to a robber again. A bouncer would have cost less, say people who have never paid one.")),
            Story(RivalRaid, Ink.Small, 35,
                ("Police shut {rival} for the night", "Officers closed the doors of {rival} last night. Its guests were seen walking down the road, looking for another chair."),
                ("{rival} goes dark again", "The police were back at {rival}. Its owner calls it a visit from old friends.")),
            Story(Brawl, Ink.Small, 30,
                ("Chairs fly at {venue}", "A friendly game ended with two men under the table and one on top of it. The table is expected to recover."),
                ("Fists settle what the cards could not", "There was more trouble at {venue} last night. Both men say they won, and both have the same black eye.")),
            Story(Notice, Ink.Small, 25,
                ("“Our tables are honest,” says {venue}", "A paid notice answers the rumours in very large letters. We print it as we received it, and we have counted the money."),
                ("{Venue} buys an even larger notice", "New rumours, new letters. If this goes on, the notice will need a page of its own.")),
            Story(NoComment, Ink.Small, 20,
                ("{Venue} has nothing to say", "Our reporter asked one question and was shown the door. It is a very good door, and it closed quickly."),
                ("Still no answer from {venue}", "We asked again. The answer was the same door, only faster.")),
        };

        // ---------- rakip patronun ziyareti (#833) ----------
        public static string Visit(District d, bool good, bool copied) =>
            "boss-" + d.ToString().ToLowerInvariant() + (copied ? "-copy" : good ? "-good" : "-bad");

        static NewsStory Boss(District d, bool good, bool copied, params (string head, string text)[] runs) =>
            Story(Visit(d, good, copied), Ink.Always, 85, runs);

        /// All içinde değildir: öbür haberlerin sıklık hesabı ve deneme düğmeleri bunlardan etkilenmez.
        public static readonly NewsStory[] Visits =
        {
            Boss(District.Harbor, true, false,
                ("{rival} drops in at {venue}", "“Good tables and a warm room, I nearly ordered a second tea,” says the old boss of {rival}."),
                ("An old neighbour at {venue}", "“I came to find fault and stayed to play,” admits the boss of {rival}.")),
            Boss(District.Harbor, false, false,
                ("{rival} is not impressed", "“I have seen happier faces at a tax office than at {venue},” says the boss of {rival}."),
                ("A long face at {venue}", "“My coffee house is small, but at least people smile in it,” says the boss of {rival}.")),
            Boss(District.Harbor, true, true,
                ("{rival} borrows a house rule", "“That is a fine rule at {venue}, so tonight it is mine too,” says the boss of {rival}."),
                ("Same rule, different tea", "“I watched one table at {venue} long enough to take its rule home,” says the boss of {rival}.")),

            Boss(District.Market, true, false,
                ("{rival} takes a seat at {venue}", "“Lovely night, darling, and I hate that I enjoyed it,” says the boss of {rival}."),
                ("Purple coat spotted at {venue}", "“Someone here finally learned how to treat a guest,” says the boss of {rival}.")),
            Boss(District.Market, false, false,
                ("{rival} laughs at {venue}", "“I wore my best dress for that, and the room did not deserve it,” says the boss of {rival}."),
                ("A short visit, a sharp tongue", "“Thank you, {venue}, for making my own club look so good,” says the boss of {rival}.")),
            Boss(District.Market, true, true,
                ("{rival} copies {venue}", "“I liked one of their house rules so much that I took it home,” says the boss of {rival}."),
                ("Seen it, liked it, took it", "“Do not look so shocked, {venue}, your house rule simply suits my club better,” says the boss of {rival}.")),

            Boss(District.Coast, true, false,
                ("{rival} inspects {venue}", "“For a house without marble, it is surprisingly well run,” says the boss of {rival}."),
                ("A black suit at {venue}", "“I do not praise the competition, but I did stay until my last chip,” says the boss of {rival}.")),
            Boss(District.Coast, false, false,
                ("{rival} dismisses {venue}", "“I had expected a rival and found a waiting room,” says the boss of {rival}."),
                ("Palace boss leaves unmoved", "“{Venue} will not keep me awake at night,” says the boss of {rival}.")),
            Boss(District.Coast, true, true,
                ("{rival} takes a note from {venue}", "“A palace may learn from a small house, so we now play by their rule,” says the boss of {rival}."),
                ("A house rule moves uptown", "“One rule at {venue} is worth keeping, and we shall keep it better,” says the boss of {rival}.")),
        };

        // ---------- rakibe geçen krupiye (#840) ----------
        public const string Dealer = "dealer-moved";

        /// Ziyaretler gibi All dışındadır.
        static readonly NewsStory dealerMoved = Story(Dealer, Ink.Big, 40,
            ("{name} changes tables", "{name} used to deal at {venue}. Now the same quick hands deal at {rival}, and the tips are said to be better."),
            ("A familiar face at {rival}", "Guests at {rival} found {name} behind the cards last night. Not long ago those cards were dealt at {venue}."));

        // ---------- satılık bina (#848) ----------
        public const string ForSale = "rival-for-sale";
        /// Tek seferlik haber değildir: iki rakip de satılığa çıkabilir.
        static readonly NewsStory forSale = Story(ForSale, Ink.Sure, 78,
            ("{rival} is up for sale", "The tables at {rival} have been quiet for too long. The keys are for sale, and the owner says the price is on the city map."),
            ("A sign on the door of {rival}", "A sign appeared on the door of {rival} this morning. It says for sale, in very large letters."));

        // ---------- bu gece (#841) ----------
        public const string Vault = "vault", Ship = "ship";

        public static readonly TonightNews[] Tonights =
        {
            new() { key = "payday", text = "Dock workers got paid today.", guests = 1.12f },
            new() { key = "boats", text = "The fishing boats are back.", guests = 1.05f, who = GuestType.Local, pull = 1.4f },
            new() { key = Ship, text = "A cruise ship docked this morning.", guests = 1.05f, who = GuestType.Tourist, pull = 1.4f },
            new() { key = "fog", text = "Thick fog is rolling into the harbor.", guests = .9f },
            new() { key = "market", text = "It is market day on the quay.", who = GuestType.Local, pull = 1.5f },
            new() { key = "cold", text = "A cold wind is coming off the water.", drinks = 1.15f },
            new() { key = "sailors", text = "Sailors are ashore tonight.", crew = true },
            new() { key = "cranes", text = "The crane crews stopped work early.", guests = 1.05f, who = GuestType.Gambler, pull = 1.3f },
            new() { key = "rent", text = "Rent is due along the docks.", guests = .9f },
            // soygun ipucu: hep doğrudur, soygunu kesinleştirmez
            new() { key = Vault, text = "Someone asked about your vault. A robbery is more likely.", robbery = 2 },
        };

        public static TonightNews TonightOf(string key) => Array.Find(Tonights, t => t.key == key);

        public const string PotFull = "pot-full", PotFell = "pot-fell";
        static readonly NewsStory full = Story(PotFull, Ink.Always, PotNumbers.Headline,
            ("Tonight it must fall.", "The slots will pay out {pot} tonight."));
        static readonly NewsStory fell = Story(PotFell, Ink.Big, PotNumbers.News,
            ("The jackpot fell", "One lucky player took home the whole pot."));

        /// Böyle bir haber yoksa null.
        public static NewsStory Of(string key) => key switch
        {
            Dealer => dealerMoved,
            ForSale => forSale,
            PotFull => full,
            PotFell => fell,
            _ => Array.Find(All, s => s.key == key) ?? Array.Find(Visits, s => s.key == key)
        };
    }
}

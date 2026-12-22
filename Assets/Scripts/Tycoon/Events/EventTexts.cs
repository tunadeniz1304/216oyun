using System;
using System.Collections.Generic;
using System.Linq;

namespace Casino
{
    /// House Edge'in 43 olayının bütün İngilizce yazıları. Yalnız veri: başka koda bağlı değildir, etki ve fiyat içermez.
    /// Numaralar docs/OLAYLAR.md ile aynıdır. Kullanım: EventTexts.Get("7.1").Intro(kaçıncı kez), EventTexts.Get("7.1")["pay"].result
    /// Yazılarda iki yer tutucu olabilir, gösteren kod doldurur: {name} = ilgili çalışanın adı, {rival} = rakip mekânın adı (başında "the" metinde yazılı).
    /// Kural: ekranda en çok 2 kısa cümle, sade İngilizce. Hasan Amca ile dalga geçilmez.
    public static class EventTexts
    {
        public enum Kind { Instant, Card }

        /// Konuşan kişi ve konuşma tarzı.
        public enum Speaker
        {
            /// Yaşlı danışman. Kuru mizah, kısa öğüt, "boss" der. Telaşlanmaz.
            Necmi,
            /// Kibar tehdit. İstediğini açık söylemez, unutkanlıktan ve kâğıtlardan bahseder.
            Haydar,
            /// Sakin ve soğuk. Bağırmaz, yalnız hesap yapar. Olaylarda adamları konuşur (RizasMen).
            Riza,
            /// Nazik, mahcup, yalnız. Sade ve saygılı yazılır, hiçbir zaman şaka konusu olmaz.
            Hasan,
            /// Altın Saray'ın patronu. Zengin, resmî, tepeden bakar.
            PalaceBoss,
            /// Kadife Kulüp'ün patronu. Şen şakrak, sahne insanı, herkese "darling" der.
            VelvetBoss,
            /// Liman Kahvesi'nin patronu. Mahalle ağzı, "neighbour" der, tatlı dille iğneler.
            HarbourBoss,
            /// Üç rakip patrondan o olayda arayan. Girişler sırayla Palace, Velvet, Harbour ağzındandır: Intro yerine intros[rakip] kullanın.
            AnyRivalBoss,
            RizasMen, Staff, Guest, Celebrity, Neighbour, Landlord, TaxInspector, Journalist, Gang, Stranger, TourGuide, HotelManager,
        }

        public static string Name(Speaker s) => s switch
        {
            Speaker.Necmi => "Kara Necmi",
            Speaker.Haydar => "Commissioner Haydar",
            Speaker.Riza => "Rıza the Loan Shark",
            Speaker.Hasan => "Hasan Amca",
            Speaker.PalaceBoss => "Boss of the Golden Palace",
            Speaker.VelvetBoss => "Boss of the Velvet Club",
            Speaker.HarbourBoss => "Boss of the Harbour Coffeehouse",
            Speaker.AnyRivalBoss => "Boss of the {rival}",
            Speaker.RizasMen => "Rıza’s Men",
            Speaker.Staff => "{name}",
            Speaker.Guest => "Guest",
            Speaker.Celebrity => "Famous Guest",
            Speaker.Neighbour => "Upstairs Neighbour",
            Speaker.Landlord => "Landlord",
            Speaker.TaxInspector => "Tax Inspector",
            Speaker.Journalist => "Journalist",
            Speaker.Gang => "Street Gang",
            Speaker.Stranger => "Stranger",
            Speaker.TourGuide => "Tour Guide",
            Speaker.HotelManager => "Hotel Manager",
            _ => throw new ArgumentOutOfRangeException(nameof(s), s, null),
        };

        public sealed class Option
        {
            /// Kodun seçeneği bulduğu ad; ekranda görünmez.
            public string key;
            public string label, result;
            /// Şansa bağlı seçenek tutmazsa. Yoksa null.
            public string fail;
            /// Şartı tutmayan seçenek kapalı görünürken yazılan neden. Şartı yoksa null.
            public string needs;
            /// Sonucu günler sonra belli olan seçenek için iyi ve kötü son. Yoksa null.
            public string laterGood, laterBad;
        }

        public sealed class Entry
        {
            public string id, title;
            public Kind kind;

            // Anlık olay
            /// İkonun üstünde görünen kısa ipucu.
            public string hint;
            /// Zamanında çözülünce.
            public string solved;
            /// Çözülmeyince. Kartta: hiçbir seçenek kurtarmazsa (yalnız 5.4). Yoksa null.
            public string missed;

            // Kart
            public Speaker speaker;
            /// İlki ilk karşılaşma içindir.
            public string[] intros = Array.Empty<string>();
            public Option[] options = Array.Empty<Option>();

            /// Olay kaçıncı kez geliyorsa (0'dan başlar) onun giriş cümlesi. Hepsi bitince ilk karşılaşma hariç baştan döner.
            public string Intro(int times) => times < intros.Length ? intros[times] : intros.Length == 1 ? intros[0] : intros[1 + (times - 1) % (intros.Length - 1)];

            public Option this[string key] => options.First(o => o.key == key);
        }

        public static readonly IReadOnlyList<Entry> All = new[]
        {
            // ---------------------------------------------------------------- 1. Salon krizleri
            Instant("1.1", "Drunk Guest",
                "This guest has had too much. Click to send help.",
                "A glass of water, a chair, and the trouble is over.",
                "Nobody stepped in. Now the fists are up."),
            Instant("1.2", "A Fight Is Starting",
                "Fists are up! Break it up before it spreads.",
                "They are apart, and the game goes on.",
                "The fight spread to the whole table."),
            Card("1.3", "Brawl at the Table", Speaker.Staff, new[]
                {
                    "Boss, the fight got out of hand. A table is in pieces.",
                    "They broke a table, boss. Both say the other one started it.",
                    "Another fight, another broken table. What do we do with these two?",
                },
                Opt("police", "Call the police", "The police took notes. Some of them were about us."),
                Opt("pay", "Pay for the damage", "They shook hands, and we paid for the table."),
                Opt("ban", "Ban them both", "Both are out. Their friends left with them.")),
            Instant("1.4", "Queue at the Door",
                "The hall is full and people are waiting. Send them to the bar.",
                "They are waiting with a drink now.",
                "They got tired of waiting and told the whole street."),
            Instant("1.5", "Dirty Floor",
                "Rubbish is piling up. Click to clean it.",
                "The floor is clean again.",
                "Guests are stepping over the rubbish, and they do not like it."),

            // ---------------------------------------------------------------- 2. Arızalar ve bina
            Instant("2.1", "Broken Machine",
                "This machine has stopped. Click to repair it.",
                "It is running again.",
                "The machine stays dark for the rest of the night."),
            Instant("2.2", "Drifting Roulette Wheel",
                "The wheel is drifting. Click to calibrate it.",
                "The wheel runs true again.",
                "The players noticed the wheel. They trust us less now."),
            Instant("2.5", "Burst Pipe",
                "Water is flooding this room! Click to call a plumber.",
                "The leak is fixed and the room is open again.",
                "The room is under water. It stays closed tonight."),
            Card("2.6", "Noise Complaint", Speaker.Neighbour, new[]
                {
                    "I live upstairs, and I have not slept for a week. Is this a business or a train station?",
                    "You again! My teacups are jumping off the shelf.",
                    "The whole building is talking about your noise. Next time we will talk to the police.",
                },
                Opt("insulate", "Buy soundproofing", "The walls are thick now, and the neighbours sleep well."),
                Opt("gift", "Send a gift", "A big box of baklava went upstairs. They are quiet for now."),
                Opt("ignore", "Ignore them", "They closed the door hard. Then they picked up the phone.")),
            Card("2.8", "Rent Increase", Speaker.Landlord, new[]
                {
                    "Your lights are on every night, so business must be good. The rent is going up.",
                    "Prices are rising everywhere, my friend. Your rent is rising too.",
                    "I counted the guests at your door. We should talk about the rent again.",
                },
                Opt("accept", "Accept", "You signed the new contract. The landlord even smiled."),
                Opt("haggle", "Haggle", "Your good name helped. The increase is smaller now.", fail: "The landlord did not move. You pay the full increase."),
                Opt("buy", "Offer to buy the building", "You shook hands. The building is yours now.", fail: "The landlord laughed. The building is not for sale.")),

            // ---------------------------------------------------------------- 3. Personel
            Card("3.1", "Asking for a Raise", Speaker.Staff, new[]
                {
                    "Boss, I work hard every night. My pay does not show it.",
                    "Everything costs more now, boss. I need a raise.",
                    "I like it here, boss. I would like it more with better pay.",
                },
                Opt("accept", "Give the raise", "{name} went back to work with a smile."),
                Opt("refuse", "Refuse", "{name} nodded, but the smile is gone."),
                Opt("bonus", "Pay a one-time bonus", "{name} took the envelope. The question will come back one day.")),
            Card("3.2", "Hand in the Till", Speaker.Staff, new[]
                {
                    "It was only a loan, boss. I was going to put it back.",
                    "Please do not count the till yet, boss. I can explain.",
                    "You saw that? My rent was late, boss.",
                },
                Opt("fire", "Fire them", "{name} left the keys on the table and walked out."),
                Opt("raise", "Raise their pay", "{name} was ashamed, and promised it was the last time."),
                Opt("ignore", "Look away", "You said nothing. {name} noticed that too."),
                Opt("police", "Give the tape to the police", "The tape was clear. {name} left with two officers.", needs: "Needs a camera")),
            Card("3.3", "The Dealer’s Partner", Speaker.Staff, new[]
                {
                    "All right, you caught us. The player at my table is my cousin.",
                    "We split it half and half, boss. It was a stupid idea.",
                    "He was losing every night, boss. I only helped him a little.",
                },
                Opt("both", "Throw them both out", "Both left by the back door. The table needs a new dealer."),
                Opt("warn", "Ban the player, warn the dealer", "The player is gone. {name} stays, so keep an eye on that table.")),
            Card("3.4", "Too Much Muscle", Speaker.Staff, new[]
                {
                    "He would not leave, boss. Maybe I pushed him too hard.",
                    "I only wanted him outside, boss. He fell on the stairs.",
                    "He swung first, boss. I finished it, and now he wants a doctor.",
                },
                Opt("apologise", "Apologise and pay", "The guest took the money and the apology."),
                Opt("stand", "Stand by your bouncer", "{name} will not forget it. The street will not forget it either."),
                Opt("fire", "Fire the bouncer", "{name} is gone. The door looks empty now.")),
            Card("3.5", "Money for Spare Parts", Speaker.Staff, new[]
                {
                    "The machines are tired, boss. Give me money for parts and they will behave.",
                    "I found good spare parts, boss. The seller wants cash today.",
                    "I am fixing machines with tape, boss. I need real parts.",
                },
                Opt("give", "Give the advance", "The parts arrived. Expect fewer breakdowns this week."),
                Opt("refuse", "Refuse", "{name} sighed and went to look for more tape.")),

            // ---------------------------------------------------------------- 4. Güvenlik
            Instant("4.1", "Suspected Cheater",
                "Something is wrong at this table. Click to catch the cheater.",
                "Caught! The money is back and the cheater is outside.",
                "The cheater left with our money."),
            Instant("4.3", "Robbery",
                "Robbers are going for the safe!",
                "The robbers ran away with empty hands.",
                "The robbers got away with a part of our cash."),

            // ---------------------------------------------------------------- 5. Polis
            Card("5.1", "The Commissioner’s Offer", Speaker.Haydar, new[]
                {
                    "Nice place. With a small envelope, I could forget the address.",
                    "I was in the area again. My memory is getting too good.",
                    "Your name is in my report. It is still written in pencil.",
                },
                Opt("pay", "Pay him once", "The envelope disappeared, and so did the report."),
                Opt("refuse", "Refuse", "He wrote something down. The guests saw you say no.")),
            Instant("5.2", "Undercover Officer",
                "The doorman knows this face: police! Keep the room calm.",
                "The officer saw a quiet room and went home.",
                "The officer saw the trouble and wrote it all down."),
            Card("5.3", "Raid Rumour", Speaker.Haydar, new[]
                {
                    "You did not hear this from me. My colleagues may visit you tonight.",
                    "There is a list on my desk tonight. Your street is on it.",
                    "I hear many police cars are ready tonight. I also hear they need an address.",
                },
                Opt("close", "Close early tonight", "Lights out, doors locked. A quiet night is a safe night."),
                Opt("pay", "Pay the commissioner", "Your street moved to the bottom of the list."),
                Opt("risk", "Take the risk", "The doors stay open. Everybody is watching the street.")),
            Card("5.4", "Raid!", Speaker.Haydar, new[]
                {
                    "Police! Everybody stays where they are.",
                    "Open the door. This time I did not come alone.",
                    "Good evening. Tonight I am not here for tea.",
                },
                missed: "The police sealed the door. This was the last night.",
                Opt("bribe", "Offer a bribe", "Half of the cash is gone, and so are the police.", fail: "The money was pushed back across the table. Find another way."),
                Opt("exit", "Use the secret exit", "The guests left through the back. The police found an empty room.", needs: "Needs a secret exit"),
                Opt("lawyer", "Call a lawyer", "The lawyer talked, the police left, and the bill stayed.")),
            Card("5.5", "Tax Inspector", Speaker.TaxInspector, new[]
                {
                    "I am here about your front business. Show me the books, please.",
                    "You sold very few drinks and made a lot of money. I would like to see the books.",
                    "It is me again. I brought a bigger calculator this time.",
                },
                Opt("books", "Fix the books", "Every number was in its place. The inspector left with nothing.", needs: "Needs an accountant"),
                Opt("bribe", "Offer a bribe", "The inspector counted twice, and then signed.", fail: "The inspector wrote your offer into the report."),
                Opt("fine", "Pay the fine", "You paid the fine and kept the receipt.")),

            // ---------------------------------------------------------------- 6. Özel müşteriler
            Card("6.1", "Hasan Amca at the Door", Speaker.Hasan, new[]
                {
                    "Good evening. They told me there is a quiet table here.",
                    "I know what I said last time. Only one hour tonight.",
                    "The house is very quiet these days. May I sit here for a while?",
                },
                Opt("play", "Let him play", "He stayed until the last hand. The other guests saw it."),
                Opt("home", "Send him home", "You walked him to the door. He thanked you quietly."),
                Opt("job", "Offer him a job", "He starts tomorrow. He shook your hand for a long time.")),
            Instant("6.2", "VIP at the Door",
                "An important guest is here. Click to welcome them.",
                "The guest is in the VIP room and in a good mood.",
                "Nobody welcomed them. They play like everyone else."),
            Instant("6.3", "Jackpot",
                "Jackpot! The whole room heard it.",
                "The machine paid the winner in full.",
                null),
            Card("6.4", "Jackpot Bigger Than the Safe", Speaker.Guest, new[]
                {
                    "I won! Why is everyone looking at the safe?",
                    "The machine says jackpot. Your face says something else.",
                    "That is a very big number. Please tell me you have it.",
                },
                Opt("borrow", "Borrow and pay", "You paid in full. The whole city will hear about it."),
                Opt("deny", "Say the machine was broken", "Nobody believed you, and people are talking."),
                Opt("instalments", "Pay in instalments", "The winner agreed, but will count every payment.")),
            Card("6.5", "Famous Face", Speaker.Celebrity, new[]
                {
                    "I want a quiet night. But not too quiet, you understand.",
                    "Good evening. You know my face, so let us skip the introductions.",
                    "My driver says this is the best place in town. Is he right?",
                },
                Opt("host", "Give the VIP treatment", "It was an expensive night. Tomorrow everyone will want that table."),
                Opt("leak", "Leak a photo to the paper", "The photo is on the front page. The police read newspapers too."),
                Opt("normal", "Act normal", "A normal guest and a normal night. They seemed to like it.")),
            Card("6.6", "Playing on Credit", Speaker.Guest, new[]
                {
                    "I am out of cash. Will you take my signature instead?",
                    "My wallet is empty, but my word is good. Shall I sign a note?",
                    "I can pay you back next week. Just write my name down.",
                },
                Opt("accept", "Accept the note", "The note is in the safe. The money is not.",
                    laterGood: "The guest came back and paid the note.", laterBad: "The note is worth nothing. The guest has left the city."),
                Opt("refuse", "Refuse", "The guest went home with an empty wallet, but no debt.")),
            Card("6.7", "Tourist Bus", Speaker.TourGuide, new[]
                {
                    "I have forty tourists, one bus and two hours. Do you have room?",
                    "My group has seen the museum. Now they want to see the night.",
                    "They have cameras, sun hats and holiday money. Can we come in?",
                },
                Opt("discount", "Give a group discount", "They took photos of everything. They will tell their friends."),
                Opt("edge", "Raise the house edge", "The till is full tonight. The postcards home will not be kind.")),

            // ---------------------------------------------------------------- 7. Yeraltı ve borç
            Card("7.1", "Protection Money", Speaker.Gang, new[]
                {
                    "This street is ours. You pay, and nothing breaks.",
                    "It is that time again. Nice windows, by the way.",
                    "We keep this street safe. Safety costs money.",
                },
                Opt("pay", "Pay", "They counted the money and left."),
                Opt("haggle", "Haggle", "They have heard of you. They took less.", fail: "They did not laugh. You paid the full price."),
                Opt("resist", "Stand your ground", "Your bouncer did not move, so they did.", fail: "It came to blows, and the hall paid for it.", needs: "Needs a bouncer")),
            Card("7.2", "Rıza’s Men at the Door", Speaker.RizasMen, new[]
                {
                    "Rıza sent us. He misses his money.",
                    "You are late again. Rıza does not like late.",
                    "We can wait. Your furniture cannot.",
                },
                Opt("pay", "Pay", "They counted it twice and wished you a good night."),
                Opt("time", "Ask for more time", "You got more time. Rıza added it to the bill."),
                Opt("fight", "Let the bouncer answer", "Rıza’s men left faster than they came.", fail: "The fight went badly. They will be back for the money.", needs: "Needs a bouncer")),
            Card("7.3", "Dirty Money", Speaker.Stranger, new[]
                {
                    "My money is a little dirty. Your till could wash it.",
                    "One suitcase comes in, one goes out. You keep a part of it.",
                    "Nobody asks questions about casino money. That is why I am here.",
                },
                Opt("accept", "Accept", "The till is full. Too many people know why."),
                Opt("refuse", "Refuse", "The stranger closed the suitcase and left without a word.")),

            // ---------------------------------------------------------------- 8. Rakipler
            Card("8.1", "Price War", Speaker.AnyRivalBoss, new[]
                {
                    "The Golden Palace has lowered its prices. We can afford it, you see.",
                    "It is half-price night at the Velvet Club, darling. Your guests are already dancing.",
                    "Everything is cheaper at the Harbour Coffeehouse, neighbour. Nothing personal.",
                },
                Opt("match", "Cut your prices too", "The guests stayed. The profit got smaller."),
                Opt("advertise", "Advertise", "Your name is on every wall in the district."),
                Opt("sabotage", "Sabotage them", "The lights went out at the {rival}. What a pity.", fail: "Your man was seen at the {rival}. Now people talk about you.")),
            Card("8.2", "“That Place Is Rigged”", Speaker.Necmi, new[]
                {
                    "The {rival} says our tables are rigged, boss. A lie walks faster than we do.",
                    "I heard it at the barber, boss. The {rival} says we cheat.",
                    "New rumour, same mouth. The {rival} is talking about us again.",
                },
                Opt("advert", "Buy a newspaper ad", "“Honest tables”, in big letters. People read it."),
                Opt("counter", "Start a counter-rumour", "Now the city has two rumours and believes half of each."),
                Opt("ignore", "Ignore it", "You said nothing. Some people took that as a yes.")),
            Card("8.3", "They Want Your Dealer", Speaker.AnyRivalBoss, new[]
                {
                    "Your {name} has excellent hands. The Golden Palace pays for excellence.",
                    "I adore your {name}, darling. I offered more money and better lights.",
                    "I had tea with your {name}, neighbour. I offered a little more, that is all.",
                },
                Opt("counter", "Make a counter-offer", "{name} stays with you. It was not cheap."),
                Opt("go", "Let them go", "{name} packed and left. The {rival} has a new dealer."),
                Opt("threaten", "Threaten the rival", "The line went quiet, and {name} stays. The police heard about the call.")),
            Card("8.4", "Bet of the Week", Speaker.AnyRivalBoss, new[]
                {
                    "Let us compare our books in seven nights. The loser pays, naturally.",
                    "I bet I earn more than you this week, darling. Loser pays, winner brags.",
                    "One week, neighbour, your till against mine. Shall we put money on it?",
                },
                Opt("accept", "Take the bet", "It is a bet. In seven nights, the books will talk.",
                    laterGood: "You earned more this week. The {rival} paid without a smile.", laterBad: "The {rival} earned more this week. You paid, and they told everyone."),
                Opt("pass", "Not this week", "They hung up. There is always next week.")),
            Card("8.5", "Free Tea", Speaker.HarbourBoss, new[]
                {
                    "Tea is free at the Harbour Coffeehouse tonight, neighbour. Your guests like tea.",
                    "I put out fifty glasses of free tea, neighbour. I see many faces from your place.",
                    "A free glass of tea and a long talk, neighbour. Your guests have time for both.",
                },
                Opt("treat", "Serve free drinks too", "Your guests stayed. The tray never stopped."),
                Opt("ignore", "Ignore it", "Some chairs are empty tonight. You can smell the tea from here.")),
            Card("8.6", "Police at the Rival’s Door", Speaker.Necmi, new[]
                {
                    "The police raided the {rival}, boss. Their guests need a new door, but the police are still around.",
                    "The {rival} is full of police tonight. The street is full of people with nowhere to go.",
                    "Bad night for the {rival}, boss. It could be a good one for us, if we are careful.",
                },
                Opt("open", "Open the doors wide", "The hall filled up in minutes. A police car drove by twice."),
                Opt("quiet", "Keep it quiet tonight", "The lights stay low. The police car drove past.")),

            // ---------------------------------------------------------------- 9. Şehir ve fırsatlar
            Card("9.1", "Derby Night", Speaker.Necmi, new[]
                {
                    "It is derby night, boss. The whole city is sitting in front of a television.",
                    "Another derby, boss. The streets are empty, and so is the hall.",
                    "Everyone is watching the match tonight, boss. Even I know the score.",
                },
                Opt("screen", "Rent a big screen", "They came for the match and stayed for the night."),
                Opt("slow", "Accept a slow night", "It was a quiet hall and a loud street.")),
            Card("9.2", "A Journalist Asks Questions", Speaker.Journalist, new[]
                {
                    "I am writing about the nights of this city. May I ask you something?",
                    "My readers want to know who runs this place. Is it you?",
                    "People say interesting things about your back door. Would you like to comment?",
                },
                Opt("interview", "Give an interview", "It is a good article. The police will read it too."),
                Opt("silence", "Pay for silence", "The notebook is closed, and so is the story."),
                Opt("out", "Show them the door", "The journalist left without a story.")),
            Card("9.3", "Kara Necmi’s Lesson", Speaker.Necmi, new[]
                {
                    "I have forty years of night work in my head, boss. Pay me, and I will teach one of your people.",
                    "Pick someone, boss. After one evening with me, they will work better.",
                    "I still have a trick or two to teach, boss. Honest ones, of course.",
                },
                Opt("pay", "Pay for the lesson", "{name} listened all evening, and it shows."),
                Opt("refuse", "Refuse", "Necmi shrugged and finished his tea.")),
            // Girişler sırayla: 30. gece (bayram), 60. gece (yılbaşı), sonraki bayramlar.
            Card("9.4", "Holiday Night", Speaker.Staff, new[]
                {
                    "It is a holiday, boss. The hall will be packed, and we want holiday pay.",
                    "It is New Year’s Eve, boss. Twice the guests, so how about extra pay?",
                    "Everyone is celebrating tonight, boss. We are working, so we want a little extra.",
                },
                Opt("pay", "Pay extra", "It was a long night, but everyone worked with a smile."),
                Opt("refuse", "Refuse", "They did their work. Nobody wished you a happy holiday.")),
            // Bir kez gelir.
            Card("9.6", "A New Hotel Opens", Speaker.HotelManager, new[]
                {
                    "My new hotel is full of tourists, and they ask me where to go at night. Shall we talk?",
                },
                Opt("deal", "Make a deal", "The hotel sends its guests to you. It also takes a share."),
                Opt("shuttle", "Run a free shuttle", "Your bus waits at the hotel door every evening.")),
        };

        static readonly Dictionary<string, Entry> byId = All.ToDictionary(e => e.id);

        public static Entry Get(string id) => byId[id];

        static Entry Instant(string id, string title, string hint, string solved, string missed) => new() { id = id, title = title, kind = Kind.Instant, hint = hint, solved = solved, missed = missed };

        static Entry Card(string id, string title, Speaker speaker, string[] intros, params Option[] options) => new() { id = id, title = title, kind = Kind.Card, speaker = speaker, intros = intros, options = options };

        static Entry Card(string id, string title, Speaker speaker, string[] intros, string missed, params Option[] options) => new() { id = id, title = title, kind = Kind.Card, speaker = speaker, intros = intros, missed = missed, options = options };

        static Option Opt(string key, string label, string result, string fail = null, string needs = null, string laterGood = null, string laterBad = null) => new() { key = key, label = label, result = result, fail = fail, needs = needs, laterGood = laterGood, laterBad = laterBad };
    }
}

using System.Collections.Generic;
using System.Linq;

// 48 olayın İngilizce yazıları (docs/OLAYLAR.md). Yalnız veri: etki, fiyat ve olasılık burada yok.
//
//   var e = EventTexts.Get("3.1");
//   string line = e.Intro(times).Replace("{name}", worker);      // times: bu kart daha önce kaç kez çıktı
//   var o = e.Option("bonus");                                   // o.label, o.result, o.fail, o.needs
//
// Yer tutucular (gösteren kod doldurur): {name} çalışan, {rival} rakip mekân, {cost} tutar, {odds} tutma şansı.

namespace Casino.Tycoon
{
    public enum Speaker
    {
        // Kuru mizah, kısa öğüt, "boss" der.
        Necmi,
        // Kibar tehdit; "dostum" diye başlar, ucu sivridir.
        Haydar,
        // Sakin, soğuk, yalnız hesap konuşur.
        Riza,
        // Nazik, mahcup, yalnız.
        Hasan,
        // Zengin, tepeden bakar.
        PalaceBoss,
        // Sahne insanı, şen, gösterişli.
        VelvetBoss,
        // Mahalle ağzı, tatlı iğne.
        HarbourBoss,
        RizasMen, Staff, Guest, Celebrity, Neighbour, Landlord, TaxInspector, Journalist, Gang, Stranger, TourGuide, HotelManager, ClubHost
    }

    public sealed class EventOption
    {
        // fail: tutmazsa (5.4'te oyunu bitirmez, kalan seçenekler denenir); needs: kapalıyken neden; yoksa null
        // 6.6 kabul ve 8.4 kabul: sonuç günler sonra belli olur, result ve fail o zaman gösterilir
        public string key, label, result, fail, needs;
    }

    public sealed class EventText
    {
        public string id, title;
        public bool instant;
        public string hint, solved, missed;     // yalnız anlık
        public Speaker speaker;                 // yalnız kart
        public string[] intros;
        public EventOption[] options;

        /// 0 = ilk karşılaşma. Sonrasında intros[1..] sırayla döner.
        public string Intro(int times) => times <= 0 || intros.Length == 1 ? intros[0] : intros[1 + (times - 1) % (intros.Length - 1)];

        public EventOption Option(string key) => options.FirstOrDefault(o => o.key == key) ?? throw new KeyNotFoundException($"{id}: {key}");
    }

    public static class EventTexts
    {
        static EventText Instant(string id, string title, string hint, string solved, string missed) =>
            new EventText { id = id, title = title, instant = true, hint = hint, solved = solved, missed = missed };

        static EventText Card(string id, string title, Speaker speaker, string[] intros, params EventOption[] options) =>
            new EventText { id = id, title = title, speaker = speaker, intros = intros, options = options };

        static string[] Says(params string[] intros) => intros;

        static EventOption Opt(string key, string label, string result, string fail = null, string needs = null) =>
            new EventOption { key = key, label = label, result = result, fail = fail, needs = needs };

        static readonly EventText[] all =
        {
            // 1. Salon krizleri
            Instant("1.1", "Drunk guest",
                "Someone has had too much. Send help.",
                "The drunk is walked to the door, still singing.",
                "Nobody steps in, and the shouting turns into a fight."),
            Instant("1.2", "A fight is starting",
                "Fists are coming up. Break it up fast.",
                "The two are pulled apart before anything breaks.",
                "Nobody stops it. Now the whole table is in it."),
            Card("1.3", "Fight at the table", Speaker.Staff,
                Says("It got away from us. Chairs are flying and half the room is in it.",
                     "Boss, they are at it again. I can hear glass.",
                     "Another brawl. One man is using the chip tray as a shield."),
                Opt("police", "Call the police", "The police take both men away. They have a good look around on the way out."),
                Opt("pay", "Pay the damage, make peace", "You pay for the mess. The two shake hands without looking at each other."),
                Opt("ban", "Ban them both", "Both are told never to come back. Outside, they tell everyone why your place is bad.")),
            Instant("1.4", "Queue at the door",
                "The room is full. Send the queue to the bar.",
                "The queue moves to the bar and waits with a glass in hand.",
                "They give up and go home, and they will not speak well of you."),
            Instant("1.5", "Litter on the floor",
                "Rubbish on the floor. Clean it up.",
                "The floor is clean again.",
                "Guests step around the mess and feel less at home."),
            Instant("1.6", "Disputed bet",
                "A guest disputes the payout. Step in yourself.",
                "You step up to the table to settle the call.",
                "The argument boils over and guests lose trust."),
            Card("1.7", "Table dispute", Speaker.Staff,
                Says("A high bet just went sour, boss. The guest wants the house to pay.",
                     "The whole table is watching, boss. They say the deal was off.",
                     "A regular claims the spin was short, boss. Your call."),
                Opt("pay", "Pay the dispute", "You pay the claim at once. The table nods and plays on."),
                Opt("comp", "Offer free drinks", "A round on the house calms the table without paying the bet."),
                Opt("stand", "Stand by the rules", "The rules hold, though the guest walks out muttering.")),

            // 2. Arızalar ve bina
            Instant("2.1", "Equipment breakdown",
                "A machine has stopped. Click to repair it.",
                "A few turns of the wrench and the lights come back.",
                "The machine stays dark for the rest of the night."),
            Instant("2.2", "The wheel is off",
                "The roulette wheel is drifting. Set it right.",
                "The wheel is level again. Nobody noticed a thing.",
                "Players see the wheel leaning and start to wonder about you."),
            Instant("2.5", "Burst pipe",
                "Water everywhere! Call an emergency plumber.",
                "The plumber shuts off the water and mops up.",
                "The room stays flooded and closed all night."),
            Card("2.6", "Noise complaint", Speaker.Neighbour,
                Says("I live upstairs, and my bed shakes every time someone wins. What will you do about it?",
                     "It is me again, from upstairs. My cat has stopped sleeping.",
                     "I am in my slippers on your doorstep. You know what that means."),
                Opt("soundproof", "Put in soundproofing", "Thick panels go up. Upstairs, the neighbour finally hears nothing."),
                Opt("gift", "Send a gift", "A box of sweets goes upstairs. The door opens just wide enough to take it."),
                Opt("ignore", "Ignore them", "The neighbour stops knocking and starts phoning the police.")),
            Card("2.8", "The rent goes up", Speaker.Landlord,
                Says("I walk past every night and see a full room in my building. So the rent goes up.",
                     "Business looks good again. So good that the old rent makes me sad.",
                     "I have been counting your customers from across the street. Let us talk about rent."),
                Opt("accept", "Accept the new rent", "The landlord folds the new contract into a coat pocket and wishes you luck."),
                Opt("haggle", "Bargain", "Your good name does the talking. The landlord backs down.",
                    fail: "The landlord does not like the way you bargain."),
                Opt("buy", "Offer to buy the building", "The landlord reads your offer twice, then hands you the keys.",
                    fail: "The landlord laughs, gives the offer back and keeps the building.")),

            // 3. Personel
            Card("3.1", "A raise, please", Speaker.Staff,
                Says("Boss, do you have a minute? I work hard, and my pay does not show it.",
                     "I did the sums at home, and they do not work. I need a raise.",
                     "A friend of mine earns more for less work. I would like to talk about that."),
                Opt("accept", "Give the raise", "{name} thanks you and goes back to work standing a little taller."),
                Opt("refuse", "Say no", "{name} says it is fine. It is clearly not fine."),
                Opt("bonus", "Pay a one-time bonus", "{name} counts the bonus, smiles and drops the subject for now.")),
            Card("3.2", "Missing cash", Speaker.Necmi,
                Says("Boss, the till is {cost} short. Watch {name}, because those sleeves hold more than arms.",
                     "Money walks, boss. Tonight {cost} walked out with {name}.",
                     "The numbers are {cost} short again. {name} looks very relaxed about it."),
                Opt("fire", "Fire them", "{name} leaves without arguing. That tells you enough."),
                Opt("raise", "Raise their pay", "{name} gets a better wage and, for once, looks you in the eye."),
                Opt("ignore", "Look the other way", "You say nothing. {name} takes that as an answer."),
                Opt("police", "Hand them to the police", "The camera tape goes to the police, and {name} goes with it. You get {cost} back.",
                    needs: "No camera sees that table.")),
            Card("3.3", "A private deal", Speaker.Staff,
                Says("I hate to tell on people, but {name} and one guest have a secret. It cost you {cost} tonight.",
                     "Watch the far table. {name} touched an ear, and the same guest took {cost}.",
                     "It is {name} again, with a friend across the table. This time they took {cost}."),
                Opt("both", "Throw them both out", "{name} and the guest leave by the same door, blaming each other."),
                Opt("warn", "Ban guest, warn the dealer", "The guest is gone. {name} stays, polite, quiet and offended.")),
            Card("3.4", "Too rough", Speaker.Guest,
                Says("Your bouncer was meant to walk my friend out, not into a wall. Look at that arm!",
                     "My cousin only raised his voice, and your bouncer raised my cousin. What now?",
                     "It happened again. A man asked for his coat and got a bruise with it."),
                Opt("apologise", "Apologise and pay", "You say sorry and pay for the doctor. The anger cools down."),
                Opt("back", "Stand by your bouncer", "You say your bouncer did the job. People outside tell it differently."),
                Opt("fire", "Fire the bouncer", "The bouncer hands back the black jacket and leaves in silence.")),
            Card("3.5", "Money for parts", Speaker.Staff,
                Says("Boss, I need money up front for spare parts. Those machines are held together by hope.",
                     "My parts box is empty. Give me an advance and I will fill it.",
                     "I know a man with good belts and springs. He does not give credit."),
                Opt("give", "Give the advance", "{name} comes back with a full box. This week the machines behave much better."),
                Opt("refuse", "Refuse", "{name} shrugs and goes back to fixing things with tape.")),

            // 4. Güvenlik
            Instant("4.1", "Suspected cheat",
                "A player is flagged. Catch the cheat.",
                "Caught. The money comes back and the cheat goes out.",
                "The cheat keeps playing, and your table pays for it."),
            Instant("4.3", "Robbery attempt",
                "Robber! {odds} to stop him, or he takes up to {loss}.",
                "The robber runs off with empty hands.",
                "Nobody stopped him. The robber gets away with part of your cash."),

            // 5. Polis
            Card("5.1", "Haydar drops by", Speaker.Haydar,
                Says("My friend, what a lively place. It would be sad if I had to notice it, but {cost} helps me look away.",
                     "I was passing by. My eyes are tired tonight, and {cost} would help me close them.",
                     "Still open, I see, because you are lucky enough to know me. That luck costs {cost}."),
                Opt("pay", "Pay him once", "Haydar pockets the envelope and admires the ceiling on his way out."),
                Opt("refuse", "Refuse", "Haydar notes your address with great care. Players hear that you said no.")),
            Instant("5.2", "Plain-clothes police",
                "Undercover officer! Stop any trouble fast.",
                "The officer finishes a drink and leaves with nothing to report.",
                "The officer saw the trouble, and the station will hear all about it."),
            Card("5.3", "Raid rumour", Speaker.Necmi,
                // şansa göre üç düzey, düzey başına iki cümle (RumourEvent.Intro)
                Says("Somebody said the word raid near the station. Probably nothing, boss.",
                     "A little bird at the station says tonight could be the night. Now and then the bird is right, boss.",
                     "They are coming, boss. I am sure.",
                     "The tea boy at the station heard our name today. He hears something every week, boss.",
                     "The tea boy at the police station is nervous, boss. I would not swear to it, but I would watch the door.",
                     "Boots are polished and the cars are warm, boss. In your place I would not be here tonight."),
                Opt("close", "Close early", "You send everyone home early and lock up with what you earned so far."),
                Opt("pay", "Pay Haydar", "Haydar takes the money and says he will remember your kindness."),
                Opt("risk", "Take the risk", "You leave the lights on. Every knock makes the room jump.")),
            Card("5.4", "Raid!", Speaker.Haydar,
                Says("Good evening, my friend, tonight I bring company. Please, nobody stand up.",
                     "It is me again, and not for tea. My men are at every window.",
                     "Open the door, dear friend. I would hate to scratch such a nice one."),
                Opt("bribe", "Offer a bribe", "Haydar weighs the envelope and finds that he has the wrong address.",
                    fail: "Haydar pushes the envelope back. Money will not end this one."),
                Opt("backdoor", "Use the hidden exit", "The guests slip out the back. The police find chairs and silence.",
                    fail: "The police are waiting behind the hidden door. Everyone comes back in, hands up.",
                    needs: "You need the secret entrance."),
                Opt("lawyer", "Hire a lawyer", "Your lawyer reads the warrant aloud, slowly, until the police give up.")),
            Card("5.5", "Tax inspector", Speaker.TaxInspector,
                Says("Good morning, I am here for the books of {name}. All of them.",
                     "The books of {name} show very little for so many guests. Let me see them again.",
                     "A routine visit. I brought my own pencil and plenty of time."),
                Opt("books", "Tidy up the books", "Every column adds up. The inspector looks almost disappointed.",
                    fail: "One column does not add up. The inspector doubles the fine, and the police hear about it.",
                    needs: "You need an accountant for this."),
                Opt("bribe", "Offer a bribe", "The inspector closes the folder, with something new inside it.",
                    fail: "The inspector pushes the envelope back and writes it down. You pay the fine, and the police hear about it."),
                Opt("fine", "Pay the fine", "You pay. The inspector writes a neat receipt and leaves.")),

            // 6. Özel müşteriler
            Card("6.1", "A quiet evening", Speaker.Hasan,
                Says("Good evening, I am Hasan. My house is very quiet, so may I sit and play a little?",
                     "It is me again. I said I would stay home, but the clock there is so loud.",
                     "I hope I am no trouble. Is my old chair free tonight?"),
                Opt("play", "Let him play", "Hasan Amca plays until his pockets are empty. Some regulars cannot watch."),
                Opt("refuse", "Turn him away gently", "Hasan Amca says he understands. He buttons his coat and walks home alone."),
                Opt("job", "Offer him a job", "Hasan Amca stands very straight. He says it is long since anyone needed him.")),
            Instant("6.2", "VIP at the door",
                "A VIP is here. Welcome them in.",
                "The VIP is shown to the private room and looks pleased.",
                "Nobody greets the VIP, who joins the crowd like anyone else."),
            Instant("6.3", "Jackpot",
                "Jackpot on the slots! It pays out by itself.",
                "The winner is paid in full, and the machine goes quiet.",
                null),
            Card("6.4", "Big win, little cash", Speaker.Staff,
                Says("Boss, someone hit the big one. We owe {cost}, and paying it would drain our cash.",
                     "The bells will not stop. The winner wants {cost}, and our cash is too thin.",
                     "Another giant win. Paying {cost} now would leave our cash nearly empty."),
                Opt("pay", "Pay it all now", "The winner is paid in full and tells everyone on the way out."),
                Opt("borrow", "Borrow from Rıza and pay", "The winner is paid in full. Now it is you who owes."),
                Opt("broken", "Say the machine was broken", "The winner leaves with nothing and tells the whole street."),
                Opt("instalments", "Pay in instalments", "The winner takes the first part and writes down when the rest is due."),
                Opt("onemore", "One more hand", "The winner loses the hand. You owe nothing.",
                    fail: "The winner wins again. You now owe twice as much.")),
            Card("6.5", "A famous face", Speaker.Celebrity,
                Says("You know who I am, yes? Then you know I do not queue.",
                     "I am back. Treat me like a normal person, but not too normal.",
                     "My driver is waiting and my glasses are dark. Surprise me."),
                Opt("vip", "Give them the VIP night", "You spare no expense. Word spreads fast about who sat at your tables."),
                Opt("leak", "Leak a photo to the paper", "The photo is in the paper. Curious guests come, and so do curious police."),
                Opt("normal", "Treat them like anyone", "The star gets a plain chair and a plain glass, and a quiet evening.")),
            Card("6.6", "Playing on credit", Speaker.Guest,
                Says("My pockets are empty, but my word is good. Let me sign a note and keep playing.",
                     "Lend me some chips. I will sign whatever you put in front of me.",
                     "Just a signature between friends. I will settle it, I promise."),
                Opt("accept", "Take the signed note", "The guest who signed the note came back and paid every bit.",
                    fail: "The guest who signed the note is not seen again. It is just paper now."),
                Opt("refuse", "Say no", "You shake your head. The guest puts the pen down and goes home.")),
            Card("6.7", "A coach of tourists", Speaker.TourGuide,
                Says("Hello, hello, I have a whole coach outside, with cameras! What can you offer my group?",
                     "Another week, another coach! My people are hungry for fun, so make me an offer.",
                     "We have seen the harbour and the old tower. Now they want to see your tables."),
                Opt("discount", "Give a group discount", "The group pours in, cheerful and loud, waving their discount slips."),
                Opt("edge", "Raise the house edge", "Every game takes a bigger cut tonight. The tourists take the story home.")),
            Card("6.8", "A big stake", Speaker.Guest,
                Says("My cash is gone, so my boat goes on the table. One hand, her price against yours.",
                     "These are the keys to my shop. One hand, my shop against your cash.",
                     "Luck owes me one, and my boat says so. Will you cover her for one hand?"),
                Opt("accept", "Accept the stake", "You win the hand. By morning the stake is sold and the money is yours.",
                    fail: "You lose the hand. You count out its full value while the guest grins."),
                Opt("refuse", "Say no", "The guest takes the papers back and finishes a drink.")),

            // 7. Yeraltı ve borç
            Card("7.1", "Protection money", Speaker.Gang,
                Says("Nice windows. This is our street, and windows here stay whole for {cost}.",
                     "Payday, and you know the price: {cost}. We also know where you keep your glass.",
                     "Did you miss us? The street still needs looking after, at {cost}."),
                Opt("pay", "Pay them", "They count it on your table and wish you a safe week."),
                Opt("haggle", "Bargain", "They have heard of you. They agree to take less.",
                    fail: "Your name means little to them, and now they are angry. The price is {cost}."),
                Opt("resist", "Fight back", "Your bouncer steps forward. The gang decides it has other places to be.",
                    needs: "You need a bouncer for this.")),
            Card("7.2", "Rıza’s men", Speaker.RizasMen,
                Says("Mr Rıza has a notebook with your name in it. Next to your name: {cost}.",
                     "It is about the loan from Mr Rıza. The number is {cost}.",
                     "Mr Rıza does not shout, he sends us. {cost}, please."),
                Opt("pay", "Pay the debt", "They count every note twice, cross out a line and leave."),
                Opt("wait", "Ask for more time", "They give you time. In the notebook, the interest goes up."),
                Opt("bouncer", "Send your bouncer", "Your bouncer meets them at the door, and the pavement turns into a boxing ring.",
                    needs: "You need a bouncer for this."),
                Opt("hand", "One hand for the debt", "You win the hand. Rıza tears your page out of his notebook.",
                    fail: "You lose the hand. A bigger number goes next to your name.")),
            Card("7.3", "Dirty money", Speaker.Stranger,
                Says("I have a bag of money with a poor history. Your books could give it a better one.",
                     "My bag is heavy again. You wash, I pay, no names.",
                     "Same offer, new bag. It is very generous, if you do not ask where it grew."),
                Opt("accept", "Take the deal", "The money goes through your books. It pays well, and people start to talk."),
                Opt("refuse", "Refuse", "The stranger zips the bag and leaves as if you never met.")),
            Card("7.4", "Shattered window", Speaker.Staff,
                Says("The front glass is full of bullet holes from last night. Do we fit armored glass or leave them as a warning?",
                     "Sweepers finished the floor, but the window still shows every shot. Armored glass or keep the holes?",
                     "People are staring at the shot-up front window. Replace it with armored glass or keep it as a scar?"),
                Opt("armored", "Fit armored glass", "Thick laminated glass goes in. Next time the street shoots, the hall stays safe."),
                Opt("keep", "Leave the bullet holes", "You leave the scarred glass up. Word spreads that this house does not flinch.")),
            Instant("7.5", "Sledgehammer crew",
                "Mafia thugs are heading for a table. Send a bouncer.",
                "Your bouncer meets them at the door and sends them packing.",
                "A heavy sledgehammer crashes down on a table before anyone stops them."),

            // 8. Rakipler
            Card("8.1", "Rival price cut", Speaker.VelvetBoss,
                Says("Half the town has seen the new prices at {rival}. Do try to keep up.",
                     "Another sale at {rival} tonight, and your guests adore a bargain.",
                     "Cheaper chips and brighter lights at {rival} tonight. What is your answer?"),
                Opt("cut", "Cut your prices too", "New price cards go up. More guests come tonight, and each table keeps a little less."),
                Opt("advertise", "Put out adverts", "Your posters go up all over town, some right across from {rival}."),
                Opt("sabotage", "Sabotage them", "Something goes badly wrong at {rival} tonight. You were never there.")),
            Card("8.2", "They say you cheat", Speaker.PalaceBoss,
                Says("People say your dice are clever. I cannot think who would start such a thing, apart from me.",
                     "My guests hear such sad things about your tables. I do nothing to stop them.",
                     "Another little story about you is going round. It is one of my better ones."),
                Opt("notice", "Put a notice in the paper", "Your answer is printed in black and white for the whole town to read."),
                Opt("rumour", "Start a rumour back", "By noon the town has a new story, and this one is not about you."),
                Opt("prove", "Prove it", "{rival} has no proof to show. The town laughs at the story.",
                    fail: "{rival} shows the town your worst table. The story was true."),
                Opt("ignore", "Ignore it", "You keep quiet. The story keeps walking.")),
            Card("8.3", "Poaching your dealer", Speaker.VelvetBoss,
                Says("Your {name} has sharp hands, so I offered a better wage at {rival}.",
                     "Guess who came to see us at {rival}: {name}. Care to beat my offer?",
                     "I am hiring good dealers for {rival}, and {name} is top of my list."),
                Opt("counter", "Make a better offer", "{name} hears your number and decides to stay at your tables."),
                Opt("let", "Let them go", "{name} packs a bag, shakes your hand and moves to {rival}."),
                Opt("threaten", "Threaten them", "The offer is quickly taken back. Word of your manners reaches the police.")),
            Card("8.4", "Bet of the week", Speaker.PalaceBoss,
                Says("A friendly call between owners. Who earns more this week, you or I?",
                     "Me on the phone again, with the same bet for a new week. Are you in?",
                     "I have a good feeling about this week. Care to bet against it?"),
                Opt("accept", "Take the bet", "You earn more than {rival}. The money is yours, and the town hears of it.",
                    fail: "{rival} earns more this week. The town hears all about it."),
                Opt("pass", "Pass", "You say not this week and hang up.")),
            Card("8.5", "Free drinks at Liman", Speaker.HarbourBoss,
                Says("Evening, neighbour, it is free tea at Liman tonight! Come over if your room gets lonely.",
                     "Kettle is on again, and half your regulars are holding my glasses. Sweet, is it not?",
                     "No hard feelings, kid, I just boil water. Your people walk over on their own."),
                Opt("treat", "Offer free treats too", "Trays go round your room. Your regulars decide to stay where they are."),
                Opt("ignore", "Ignore it", "Some chairs stay empty while the tea flows down the road.")),
            Card("8.6", "Police at the rival", Speaker.Staff,
                Says("The police will raid {rival} tonight! Their guests will need somewhere else to go.",
                     "Another raid on {rival} tonight. A crowd will drift our way, and so will a patrol car.",
                     "{rival} gets raided tonight. We can take their people in, but the street will be full of uniforms."),
                Opt("open", "Open the doors", "Word gets around. Tonight the crowd comes here, and a patrol car comes with it."),
                Opt("quiet", "Keep it quiet tonight", "The sign stays dim tonight, and the trouble passes by.")),
            Card("8.7", "Show night at the rival", Speaker.PalaceBoss,
                Says("I have a famous singer on my stage tonight. Such a pity your guests will miss your tables.",
                     "Another show at the palace tonight. I saved a seat for you, right behind your own guests.",
                     "Dancers, an orchestra, and most of your regulars. It will be a lovely evening for me."),
                Opt("show", "Put on a show too", "A band plays by your tables all night. Your guests stay where they are."),
                Opt("ignore", "Ignore it", "The music carries across the bay, and some of your guests follow it.")),
            Card("8.8", "Their best dealer", Speaker.Staff,
                Says("{name} is the best dealer at {rival}, and not happy there. We could make an offer.",
                     "People say {name} wants to leave {rival}. A good offer might do it.",
                     "{name} from {rival} told me the boss there is awful. Shall we ask them over?"),
                Opt("wage", "Offer a big wage", "{name} leaves {rival} the same day. Their boss will not forget it."),
                Opt("quiet", "Quiet offer", "{name} slips out of {rival} and into your vest.",
                    fail: "The boss at {rival} hears of it. {name} stays, and they are angry with you."),
                Opt("leave", "Leave them", "You let {name} work in peace.")),
            Card("8.9", "Rivals join forces", Speaker.PalaceBoss,
                Says("You sit at the top, so we pooled our budgets. A joint campaign hits the street tonight.",
                     "First place made you comfortable. The rest of us signed a pact to win our guests back.",
                     "Every rival in town is pushing ads together tonight. Let us see how long you hold the crown."),
                Opt("counter", "Match their campaign", "Your posters flood the harbor. Guests keep coming, and the rivals lose their edge."),
                Opt("undercut", "Undercut their tables", "You lower the house take for tonight. Players notice the fair odds and stay."),
                Opt("weather", "Let them spend", "You save your cash while their joint ads run across town for a few nights.")),

            // 9. Şehir ve fırsatlar
            Card("9.1", "Derby night", Speaker.Staff,
                Says("Big match tonight. The whole town is looking for a screen, and we do not have one.",
                     "It is derby night again. Without the game on, we will be talking to the chairs.",
                     "Both teams play tonight. Our tables do not stand a chance against that."),
                Opt("screen", "Rent a giant screen", "The screen goes up. People shout at the referee and play between halves."),
                Opt("book", "Take bets on the match", "The race book is full before kickoff. Every goal costs somebody money."),
                Opt("watch", "Just show the match", "They watch, they shout, and they go back to the tables."),
                Opt("accept", "Accept a quiet night", "You polish glasses and hear the goals through other people’s windows.")),
            Card("9.2", "A reporter asks", Speaker.Journalist,
                Says("I am writing about places that are busier than they should be. Would you like to comment?",
                     "Me again, because my editor liked the last notes and wants more. Any words for me?",
                     "A quick question for the paper. What exactly happens behind that door?"),
                Opt("interview", "Give an interview", "The story runs with your photo. More guests arrive over the coming nights, and the police read it too."),
                Opt("silence", "Buy their silence", "The notebook closes. The story finds no room in the paper."),
                Opt("door", "Show them the door", "The reporter leaves, writing something down on the way out.")),
            Card("9.3", "A lesson from Necmi", Speaker.Necmi,
                Says("Boss, I have lost more than you have earned. For {cost}, I will teach one of yours what I learned.",
                     "Class is open, boss. Send me one of your people and {cost}, and I give no homework.",
                     "I have another trick of the trade, boss, old but working. Yours for {cost}."),
                Opt("pay", "Pay for the lesson", "Necmi spends an hour with your chosen worker, who comes back sharper."),
                Opt("refuse", "Not today", "Necmi shrugs. “Free advice, then: one day you will wish you had paid.”")),
            Card("9.4", "Holiday night", Speaker.Staff,
                Says("Boss, it is a holiday and the queue is round the corner. We want extra pay for tonight.",
                     "The big night is here again. Double the guests, so we ask for something extra.",
                     "Everyone else is at a family table. If we stay, we would like it in our pay."),
                Opt("pay", "Pay the extra", "The staff roll up their sleeves and get through the crush with a smile."),
                Opt("refuse", "Do not pay", "They work the night anyway. Nobody will forget that you said no.")),
            Card("9.6", "The new hotel", Speaker.HotelManager,
                Says("We are the second hotel on this street, just opened, with many guests and empty evenings. Shall we help each other?"),
                Opt("deal", "Give the hotel a share", "The hotel sends guests your way and takes its share."),
                Opt("shuttle", "Free shuttle", "Your little van waits at the hotel steps, and it costs the guests nothing.")),
            Card("9.8", "Three doors", Speaker.Necmi,
                Says("New walls, boss, but the old question. What kind of house do we keep here?",
                     "Every house is known for one thing, boss. What will they say about ours?",
                     "Think well, boss. A house can change its ways only once."),
                Opt("high", "High table", "Few chairs, heavy pockets. Speak softly and count twice."),
                Opt("full", "Full house", "Loud, warm and crowded. Tell the bar to order more glasses."),
                Opt("back", "Back door", "No noise, no names. The street hardly knows we are here.")),
            Card("9.9", "Car raffle", Speaker.Necmi,
                Says("Boss, let us raffle a car. Everyone who comes in takes part, and after a week one of them drives it home."),
                Opt("city", "The little city car", "The car waits in the cardboard box. The raffle starts when it stands in the hall."),
                Opt("classic", "The blue classic", "Everyone talks about it. Take it out of the cardboard box and put it in the hall.",
                    fail: "Few people talk about it. Take it out of the cardboard box and put it in the hall."),
                Opt("sport", "The red sports car", "The whole city wants it. Take it out of the cardboard box and put it in the hall.",
                    fail: "Most people do not believe the prize is real. Put the car in the hall and prove it."),
                Opt("no", "No, thanks", "Necmi puts the car papers back in the drawer.")),
            Card("9.10", "A table for the club", Speaker.ClubHost,
                Says("Our card club needs a quiet table for three nights. We bring our own dealer and our own rules.",
                     "The members liked your house. May we have a table for three nights again?",
                     "Our old room is closed for painting. Could we rent one of your tables for three nights?"),
                Opt("lease", "Lease a table", "The club comes tonight. The table is theirs for three nights."),
                Opt("no", "Not now", "The host nods politely and looks for another house.")),
            Card("9.11", "High-roller gala", Speaker.Necmi,
                Says("Big money is looking for a late-night show in the final stretch, boss.",
                     "The rich crowd wants one more big night before the season ends.",
                     "Word is the high rollers are choosing a hall for tonight."),
                Opt("host", "Host the gala", "Champagne flows and high rollers fill the tables."),
                Opt("vip", "Invite regulars only", "A quiet night for loyal faces. Your standing grows."),
                Opt("pass", "Keep a normal night", "You skip the show and keep the floor steady.")),
            Card("9.12", "Final spotlight", Speaker.Journalist,
                Says("Every paper in town is writing about the top hall this week.",
                     "The city is watching your last nights. Care to make a statement?",
                     "Cameras are outside the door as the season winds down."),
                Opt("open", "Welcome the press", "Your doors stay wide open. The town talks, and the police take note."),
                Opt("quiet", "Pay for privacy", "The photographers pack up and leave your guests in peace."),
                Opt("decline", "No comment", "You wave them off at the door and protect your privacy.")),

            // 10. Kahvehanenin hikâyesi: her mekânda sırayla. Hangi cümlenin söyleneceğini önceki seçim belirler
            Card("10.1", "The photo in the wall", Speaker.Necmi,
                Says("Boss, this photo fell out of the wall. It is our coffee house, years ago, and the owner is Hasan Amca."),
                Opt("hang", "Hang it by the door", "It hangs by the door now. Old neighbours stop to look, and some of them stay."),
                Opt("keep", "Keep it for Hasan Amca", "Necmi wraps it in paper. When Hasan Amca comes in, he will get it back."),
                Opt("sell", "Sell the silver frame", "The silver sells well. Necmi puts the photo in his own pocket.")),
            Card("10.2", "The man in the photo", Speaker.Hasan,
                Says("Necmi showed me the photo. This place was mine, until I lost it in one night at a card table.",
                     "That is me on your wall. This place was mine, until I lost it in one night at a card table.",
                     "You kept this for me? This place was mine, until I lost it in one night at a card table."),
                Opt("chair", "Give him his own chair", "He drinks his tea there now, far from the tables. Rıza won this place, he says, and still has the paper."),
                Opt("listen", "Hear him out", "He talks until the tea is cold. Rıza won this place that night, he says, and still has the paper."),
                Opt("play", "The tables are open", "He looks at the photo, then sits down to play. Rıza still has the paper, he says to nobody.")),
            Card("10.3", "The old paper", Speaker.Riza,
                Says("I won this coffee house from Hasan in one night. The old paper is no use to me, so take it for {cost}.",
                     "You gave Hasan a chair, I hear. I won this place from him, and the old paper is yours for {cost}."),
                Opt("give", "Give it to Hasan Amca", "Hasan Amca reads it twice and folds it away. By morning every shop on the street has heard."),
                Opt("frame", "Hang it on your wall", "It hangs where everyone can see it, stamped and signed. Guests feel at home in a place with a past."),
                Opt("leave", "Let him keep it", "Rıza folds it back into his coat. He is a patient man, he says.")),

            // 11. 3. mekân yüksek itibar risk zinciri
            Card("11.1", "Syndicate junket", Speaker.Stranger,
                Says("A private broker wants to bring high-stakes whales tonight. Big money, if the heat stays down.",
                     "Your reputation draws the syndicate again. They ask for a quiet corner and deep limits.",
                     "The high-roller circle is looking for a top house tonight. High risk, higher return."),
                Opt("accept", "Host the junket", "Big spenders fill the floor tonight. Word spreads fast, and the police take notice."),
                Opt("vip", "VIP room only", "You keep them behind velvet ropes. Less buzz, less heat, and a clean cut tonight.",
                    needs: "Requires a VIP room"),
                Opt("decline", "Turn them away", "You close the door on the broker. Safe tonight, though high rollers talk.")),
            Card("11.2", "The syndicate marker", Speaker.Stranger,
                Says("The syndicate lead wants to back a huge side pot tonight. Cover it, and the house shares the win.",
                     "The high-roller broker is back with a bigger stake. One big pot could make the whole week.",
                     "They want another private round with double the stakes. Safe houses do not win big."),
                Opt("double", "Back the high pot", "The pot clears in your favour. Cash pours in, and the syndicate wants one more night.",
                    fail: "The high roller cleans out the side pot. You eat the loss and the table murmurs."),
                Opt("cap", "Cap the stakes", "You keep the pot within limits. A steady profit lands without shaking the vault."),
                Opt("cut", "Cut them off", "You end the deal early. The broker leaves cold, and word gets around.")),
            Card("11.3", "The final settlement", Speaker.Stranger,
                Says("Inspectors caught wind of the private pot. Settle it cleanly, or walk away with the profit.",
                     "The syndicate is ready to close the books, but patrol cars are asking about last night.",
                     "One last move before the syndicate leaves town. Pay for quiet, bluff them out, or fold."),
                Opt("bribe", "Pay for silence", "The file disappears, and the syndicate pays a generous farewell bonus.",
                    fail: "The envelope is too light. The inquiry stays open, and heat climbs."),
                Opt("bluff", "Stand your ground", "Your name holds firm. The inspectors back off, and the syndicate settles in full.",
                    fail: "They call your bluff and slap a heavy fine on the house."),
                Opt("close", "Shut it down", "You close the private ledger early. Heat cools down, though the broker is displeased.")),

            // 12. Gece ikili ikilemleri
            Card("12.1", "Two crises at once", Speaker.Staff,
                Says("A VIP table is furious over a payout while a pipe bursts in the hall. You can only fix one.",
                     "High rollers threaten to walk out just as water comes up through the floor. Choose fast.",
                     "Two alarms at once: VIPs are shouting at the dealer and the floor is flooding."),
                Opt("vip", "Save the VIP table", "You calm the VIPs and keep your name intact, while the water does costly damage."),
                Opt("floor", "Stop the floor breach", "You stop the water and keep the tables open, while the VIPs walk out angry.")),
            Card("12.2", "Raid tip and cash thief", Speaker.Staff,
                Says("A patrol car pulls up outside at the exact moment a thief grabs from the cash desk.",
                     "Police are at the door while someone slips behind the cashier desk. Only one can be stopped.",
                     "Sirens down the street, and a hand in the cash tray. Decide before both hit."),
                Opt("police", "Meet the police outside", "You smooth things over at the door, while the thief slips out with a stack of cash."),
                Opt("thief", "Catch the cash thief", "You grab the thief and save the desk, while the patrol takes careful notes outside.")),

            // 13. Hikâye olayları (#1292)
            Card("13.1", "A soaked sailor", Speaker.Stranger,
                Says("Rain is pouring outside and my pockets are nearly empty. Spare {cost} for hot coffee and a dry corner?",
                     "The harbour wind cut right through me tonight. Could you spare {cost} for coffee until the storm passes?",
                     "I am soaked to the bone and have no luck left. Let me warm up with a {cost} coffee?"),
                Opt("coffee", "Give coffee ({cost})", "He drinks the hot coffee slowly, nods in thanks, and says he will remember your kindness."),
                Opt("turnaway", "Turn him away", "He pulls his wet coat tighter and steps back into the rain.")),
            Card("13.2", "Debtors at the door", Speaker.Gang,
                Says("{name} owes us {cost} and stopped answering the door. Pay it now or hand them over.",
                     "Tell {name} to step outside, or put {cost} in our hands right now.",
                     "{name} ran up a {cost} debt on our street. Either you cover it or they leave with us."),
                Opt("protect", "Pay debt ({cost})", "You hand over the cash and tell them to leave {name} alone. The team watches quietly."),
                Opt("fire", "Fire {name}", "You fire {name} on the spot and wash your hands of it. The rest of the staff looks away.")),
            Card("13.3", "Last chance whale", Speaker.Guest,
                Says("Word is your cash is running dry. I brought an old high roller who plays big and might turn your night around.",
                     "Heard the house is on thin ice. My friend plays for heavy stakes if you are bold enough to seat him.",
                     "A rough patch, boss. I know a big spender looking for action tonight, though he can hit hard too."),
                Opt("welcome", "Let him play", "The high roller takes a seat and reaches for a thick stack of chips."),
                Opt("refuse", "Too risky, turn away", "You decide the house cannot risk a big loss tonight and turn them away.")),
            Card("13.4", "The smuggler offer", Speaker.Stranger,
                Says("You look short on cash. Give me a quiet back-room table for {cost} upfront, and your debts vanish.",
                     "Need {cost} fast? Let my crew run a private table in the back, and we clear what you owe.",
                     "I have {cost} in cash and a way to wipe your debts clean. All I need is a quiet table."),
                Opt("accept", "Take {cost}, give a table", "You take the cash and clear your debts. Police eyes turn your way, and clean guests stay away."),
                Opt("refuse", "Refuse the smuggler", "He smiles coldly and promises his men will scare guests off your door all week.")),
        };

        static readonly Dictionary<string, EventText> byId = all.ToDictionary(e => e.id);

        /// OLAYLAR.md sırasıyla.
        public static IReadOnlyList<EventText> All => all;

        /// 3. mekân otelin bodrumudur: pencere, sokak ve üst kat komşusu yok. Soldaki cümlenin orada söylenen hâli (#597).
        static readonly Dictionary<string, string> basement = new()
        {
            // 2.6
            ["I live upstairs, and my bed shakes every time someone wins. What will you do about it?"] = "I paid for a quiet hotel room, and my bed shakes every time someone wins. What will you do about it?",
            ["It is me again, from upstairs. My cat has stopped sleeping."] = "It is me again, from the hotel. My children have stopped sleeping.",
            ["I am in my slippers on your doorstep. You know what that means."] = "I am in my hotel slippers at your door. You know what that means.",
            ["Thick panels go up. Upstairs, the neighbour finally hears nothing."] = "Thick panels go up. In the hotel, the guest finally hears nothing.",
            ["A box of sweets goes upstairs. The door opens just wide enough to take it."] = "A box of sweets goes to the hotel room. The door opens just wide enough to take it.",
            ["The neighbour stops knocking and starts phoning the police."] = "The guest stops knocking and starts phoning the police.",
            // 2.8
            ["I walk past every night and see a full room in my building. So the rent goes up."] = "I come down the stairs every night and find a full room in my basement. So the rent goes up.",
            ["I have been counting your customers from across the street. Let us talk about rent."] = "I have been counting your customers from the hotel lobby. Let us talk about rent.",
            // 7.2
            ["Your bouncer meets them at the door, and the pavement turns into a boxing ring."] = "Your bouncer meets them at the door, and the hotel stairs turn into a boxing ring.",
            // 5.4
            ["It is me again, and not for tea. My men are at every window."] = "It is me again, and not for tea. My men are on the stairs.",
            // 7.1
            ["Nice windows. This is our street, and windows here stay whole for {cost}."] = "Nice lamps. This is our coast, and lamps here stay whole for {cost}.",
            ["Payday, and you know the price: {cost}. We also know where you keep your glass."] = "Payday, and you know the price: {cost}. We also know who sleeps in the hotel.",
            ["Did you miss us? The street still needs looking after, at {cost}."] = "Did you miss us? The coast still needs looking after, at {cost}.",
        };
        public static IReadOnlyDictionary<string, string> Basement => basement;
        /// Kart cümlesinin o mekânda söylenen hâli.
        public static string At(int tier, string text)
        {
            if (tier >= 3 && basement.TryGetValue(text, out var there)) return there;
            if (tier < 2) return text;
            return text switch
            {
                "The photo in the wall" => "The old photo",
                "Boss, this photo fell out of the wall. It is our coffee house, years ago, and the owner is Hasan Amca." =>
                    "Boss, this photo came with us from the old coffee house. Look who owned it. Hasan Amca.",
                _ => text.Replace("This place was mine", "That coffee house was mine")
                    .Replace("won this place", "won the coffee house").Replace("won this coffee house", "won the coffee house")
            };
        }

        public static EventText Get(string id) => byId.TryGetValue(id, out var e) ? e : throw new KeyNotFoundException(id);

        // ---------- rakip hatırlar (#840) ----------
        static readonly string[]
            harborKind = { "You were good to me, kid, and I remember.", "It is always nice to hear your voice, kid." },
            harborAngry = { "This one is for last time, kid.", "I poured you tea, and you spat in it." },
            velvetKind = { "I do like you, darling, so I called you first.", "You have been a darling to me lately." },
            velvetAngry = { "You played dirty with me, darling.", "I know what you did, and I keep a list." },
            palaceKind = { "You behaved well, and I noticed.", "I speak this politely to very few owners." },
            palaceAngry = { "I do not forget an insult.", "You made an enemy of a palace." };

        /// Rakibin kartını açan cümle. Soğuk rakipte null: kart her zamanki gibi başlar.
        public static string Greeting(District d, Feeling f, int times)
        {
            if (f == Feeling.Cold) return null;
            bool kind = f == Feeling.Friendly;
            var lines = d switch
            {
                District.Harbor => kind ? harborKind : harborAngry,
                District.Market => kind ? velvetKind : velvetAngry,
                _ => kind ? palaceKind : palaceAngry
            };
            return lines[times % lines.Length];
        }

        /// Rakibe geçen krupiyemizi anan son cümle.
        public static string Gossip(string dealer, int times) =>
            times % 2 == 0 ? $"{dealer} deals at my tables now." : $"{dealer} says hello from my best table.";

        /// Baskın anında Necmi'nin defterden okuduğu cümleler (#836). key: "kart seçenek"; listede olmayan karar okunmaz.
        public static string Memory(string key) => key switch
        {
            "5.1 pay" => "You paid Haydar to look away.",
            "5.1 refuse" => "You told Haydar no.",
            "5.3 pay" => "You paid Haydar over a rumour.",
            "5.4 bribe" => "You paid Haydar to leave in the middle of a raid.",
            "5.5 bribe" => "You paid the inspector to look away.",
            _ => null
        };
        public static string Remembered(string key, int night) => $"Night {night}. {Memory(key)}";

        /// Kartta görünen İngilizce ad.
        public static string Name(Speaker s) => s switch
        {
            Speaker.Necmi => "Kara Necmi",
            Speaker.Haydar => "Commissioner Haydar",
            Speaker.Riza => "Rıza",
            Speaker.Hasan => "Hasan Amca",
            Speaker.PalaceBoss => "Boss of Altın Saray",
            Speaker.VelvetBoss => "Boss of Kadife Kulüp",
            Speaker.HarbourBoss => "Boss of Liman Kahvesi",
            Speaker.RizasMen => "Rıza’s men",
            Speaker.Staff => "Your staff",
            Speaker.Guest => "A guest",
            Speaker.Celebrity => "A famous guest",
            Speaker.Neighbour => "The neighbour",
            Speaker.Landlord => "The landlord",
            Speaker.TaxInspector => "Tax inspector",
            Speaker.Journalist => "A reporter",
            Speaker.Gang => "The local gang",
            Speaker.Stranger => "A stranger",
            Speaker.TourGuide => "Tour guide",
            Speaker.HotelManager => "Hotel manager",
            Speaker.ClubHost => "Club host",
            _ => throw new KeyNotFoundException(s.ToString()),
        };
    }
}

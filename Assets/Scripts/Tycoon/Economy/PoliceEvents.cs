using System;
using UnityEngine;

namespace Casino.Tycoon
{
    /// Bu gece baskın var mı, ne zaman gelecek ve atlatıldı mı? Kart sınıfları kayda girmediği için gecenin durumu burada durur.
    /// Kaydedilecek bir şey yok: baskın gecesi oyunu kapatan o akşamdan sürer, aynı zar aynı baskını yine getirir.
    public class Police : GameSystem
    {
        /// Kariyer sayacı: gelen baskınlar.
        public const string Counter = "raids";
        /// Game.Ending: atlatılamayan baskın.
        public const string Ending = "raid";
        const float CarSpeed = 7, CarStop = .5f, CarWaits = 6;
        /// Baskından kaç saniye önce atmosfer ipucu başlar (sokaksız mekânlar dahil).
        public const float ApproachLead = 4f;

        /// Odası alınmadan denemek için F1'den açılır.
        public bool TestDoor, TestVault;

        float raidAt = -1; // polisin yola çıkabileceği saat; -1: bu gece baskın olamaz
        float roll; // bu gecenin baskın zarı: gece boyunca o anki şansla karşılaştırılır (#1161)
        int dice; // bir gecede birden çok çağrılan zar her seferinde değişsin

        public override int Order => 30; // Events'ten (20) sonra: kart kapandıysa aynı karede görülür

        /// Baskın sürüyor: kart açık ya da kaçış yolu bulunamadı.
        public bool Raiding { get; private set; }
        /// Bu gece baskın oldu (sürüyor ya da atlatıldı).
        public bool Raided { get; private set; }
        /// Bu baskında tutmayan denemeler: her biri itibar ve ısı bedeli bırakır (#688).
        public int Failed { get; private set; }
        /// Söylenti bu gece bir şeyi değiştirebilir mi? Gündüz de sorulur: kartlar o zaman seçilir.
        public bool CanRumour => !Raided && G.Night > PoliceNumbers.SafeNights && PoliceNumbers.RaidChance(G.Get(Stat.Heat)) > 0;
        /// Söylentinin bu geceki baskın şansına çarpanı (5.3). Söylenti yoksa 1. Gösterilen risk de bununla çarpılır (#597).
        public float Rumoured { get; private set; } = 1;
        /// Sokaktaki polis arabası baskının, devriyenin değil. Baskın atlatılınca da araba gidene kadar sürer.
        public bool Coming { get; private set; }
        /// Baskın kapıya ya da saate yaklaşıyor: atmosfer ipucu verilebilir (#1293).
        public bool Approaching => !Raiding && !Announcing && !Raided &&
            (Coming || Wanted && raidAt >= 0 && G.Clock >= raidAt - ApproachLead && G.Clock < raidAt);
        /// Baskın anı oynuyor, kart henüz açılmadı (#836).
        public bool Announcing { get; private set; }
        /// Ekran varsa karttan önceki kısa anı oynatır (RaidMoment) ve true döner. Bağlı değilse ya da false ise kart hemen açılır.
        public Func<Police, bool> Stage;
        bool announced; // sirenini an çaldıysa kart ikinci kez çalmaz
        /// Necmi'nin defterden okuyacağı cümle: önceki gecelerde gerçekten verilmiş son karar. Yoksa null.
        public string Memory => G.Find<CareerBook>()?.LastDeed(G.Night) is { } d ? EventTexts.Remembered(d.key, d.night) : null;

        public bool HasDoor => TestDoor || Rooms.Ready(RoomKind.SecretEntrance);
        public bool HasVault => TestVault || Rooms.Ready(RoomKind.Vault);

        /// Baskın kartı ekranda ya da sırada bekliyor değilse baskın cevapsız kalmıştır.
        bool Asking => G.Find<Events>()?.Card?.what is RaidEvent;

        /// Sırası gelen olayın zarı tuttu mu? Aynı akşam yeniden oynanınca sonuç değişmez.
        public bool Lucky(string name, float chance) => G.Dice($"{name} {dice++}").NextDouble() < chance;

        // ---------- gece ----------
        public override void NightStart()
        {
            Clear();
            dice = 0;
            if (G.Night <= PoliceNumbers.SafeNights || G.OnBoat) return;
            var d = G.Dice("raid");
            roll = (float)d.NextDouble();
            raidAt = Mathf.Lerp(PoliceNumbers.RaidFrom, PoliceNumbers.RaidTo, (float)d.NextDouble());
        }

        /// Saati gelmişse polis şimdi yola çıkar mı? Zar gecede bir kere atılır, göstergede yazan şansla karşılaştırılır (#1161):
        /// ısı düşünce gerçekten vazgeçerler, yükselince aynı gece gelebilirler.
        bool Wanted => raidAt >= 0 && roll < RaidRisk.Chance(G);

        /// Gece sürerken bu gecenin baskın şansını times katına çıkarır ya da indirir (5.3). Zar aynı kalır.
        public void Rumour(float times)
        {
            if (Raided || Announcing || raidAt < 0) return;
            Rumoured = times;
            if (!Wanted || Coming) return; // araba yola çıktıysa saati değişmez
            raidAt = Mathf.Min(Mathf.Max(raidAt, G.Clock + PoliceNumbers.RumourSoonest), PoliceNumbers.RumourLast);
        }

        public override void Tick(float dt)
        {
            // an sürerken oyun saati durur (RaidMoment); yine de yürüyorsa (gece atlandı, ekran yok) kart hemen gelir
            if (Announcing) { G.StopSkipping(); Strike(); return; }
            if (Coming && !Raiding && !Wanted && !(Street.I && Street.I.Busy)) Coming = false;
            if (Raiding)
            {
                if (!Asking) G.GameOver(Ending);
                else if (G.Skipping) G.StopSkipping();
                return;
            }
            if (!Wanted || G.Clock < raidAt || !Arrived()) return;
            raidAt = -1;
            bool skipped = G.Skipping;
            G.StopSkipping(); // hızlı geçilen gecede de oyuncu cevaplar
            Call(skipped);
        }

        /// F1 ve galeri: ısı ne olursa olsun baskın hemen gelir.
        public void Force() { raidAt = G.Clock; roll = -1; }

        /// Baskın kapıda: ekran varsa ve başka kart yoksa önce an oynar, sonra kart gelir.
        internal bool RaidNow()
        {
            if (G.Phase != Phase.Night || Announcing || Raiding || G.Find<Events>() is not { Card: null }) return false;
            Call(false);
            return Announcing || Raiding;
        }

        void Call(bool skipped)
        {
            if (G.Find<StoryArcs>()?.TrySailorDelayRaid() == true)
            {
                Coming = Announcing = announced = false;
                raidAt = -1;
                return;
            }
            if (!skipped && G.Find<Events>() is { Card: null } && Stage != null && Stage(this))
            {
                Announcing = announced = true;
                G.LightsOff = false; // salon kapkaranlık kalmaz; kart gelince zaten açılıyordu
                return;
            }
            G.Find<Events>()?.Open("5.4");
        }

        /// An bitti ya da geçildi: kart açılır.
        public void Strike()
        {
            if (!Announcing) return;
            Announcing = false;
            G.Find<Events>()?.Open("5.4");
        }

        public override void BuildUI(TycoonHud hud) => Stage = p => RaidMoment.Play(hud, p);

        /// 1. mekânda araba sokaktan gelir ve kapıda durur; ötekilerde sokak yok, beklenmez.
        /// Kapıya yaklaşan devriye varsa baskına o gelir, başka araba varsa geçmesi beklenir.
        bool Arrived()
        {
            if (G.Skipping || !Street.I || !GameMode.HasStreet) return true;
            if (!Coming)
            {
                bool patrol = Street.I.Police && Street.I.Z > CarStop;
                if (Street.I.Busy && !patrol) return false;
                Coming = true;
                if (!patrol) Street.I.Send(true, CarSpeed);
                return false;
            }
            if (Street.I.Busy && Street.I.Z > CarStop) return false;
            Street.I.Alarm(CarWaits);
            return true;
        }

        public override void NightEnd(NightReport report)
        {
            if (Raiding) G.GameOver(Ending); // cevaplanmadan gece bitmez
            Clear();
        }
        public override void MovedIn() => Clear();

        void Clear()
        {
            raidAt = -1;
            Rumoured = 1;
            Raiding = Raided = Coming = Announcing = announced = false;
            Failed = 0;
        }

        // ---------- kart ----------
        internal void Enter()
        {
            Raiding = Raided = true;
            Announcing = false;
            Failed = 0;
            raidAt = -1; // F1'den geldiyse bu gece ikincisi olmasın
            G.LightsOff = false;
            G.Count(Counter);
            if (!announced) Sfx.Play("siren");
            announced = false;
        }

        /// Rüşvet geri çevrildi ya da çıkış tutuldu: polis de salondakiler de unutmaz.
        internal void Fail()
        {
            Failed++;
            G.Add(Stat.Reputation, -PoliceNumbers.FailedReputation, "The raid went badly");
        }

        /// Kurtulunca ısının ineceği yer; zaten altındaysa düşmez.
        public static float HeatAfter(bool lawyer) => lawyer ? PoliceNumbers.HeatAfterLawyer : PoliceNumbers.HeatAfterRaid;
        /// Bu yolla kurtulunca kalacak ısı: iner, tutmayan denemeler üstüne eklenir.
        public float HeatLeft(bool lawyer) => Mathf.Min(100, Mathf.Min(G.Get(Stat.Heat), HeatAfter(lawyer)) + Failed * PoliceNumbers.FailedHeat);

        internal void Escape(bool lawyer = false)
        {
            Raiding = false;
            float over = G.Get(Stat.Heat) - HeatAfter(lawyer);
            if (over > 0) G.Add(Stat.Heat, -over, "After the raid");
            if (Failed > 0) G.Add(Stat.Heat, Failed * PoliceNumbers.FailedHeat, "The raid went badly");
            G.Find<Memories>()?.Remember(Memories.Raid);
        }

        // ---------- F1 ----------
        public override void Dev(DevMenu m)
        {
            m.Row("Raid chance", () => G.Venue == null ? "-" : $"{RaidRisk.Percent(G)} (rumour x{Rumoured.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture)})");
            m.Row("Raid tonight", () => !Wanted ? "No" : $"At {Mathf.Max(raidAt, G.Clock):0} s", ("Now", () => { if (G.Phase == Phase.Night) Force(); }));
            m.Row("Raid memory", () => G.Venue == null ? "-" : Memory ?? "None",
                ("Add", () => { if (G.Night > 1) G.Find<CareerBook>()?.Note("5.5 bribe", G.Night - 1); }));
            m.Row("Hidden entrance", () => HasDoor ? "Yes" : "No", ("±", () => TestDoor = !TestDoor));
            m.Row("Vault", () => HasVault ? "Yes" : "No", ("±", () => TestVault = !TestVault));
            m.Button("Robbery now", () =>
            {
                if (G.Find<Events>() is not { } events) return;
                if (events.Try("4.3") is { } why) { if (Hud.I) Hud.I.Toast(why); return; }
                m.Toggle();
            });
            m.Row("Robbery blocked", () => $"{RobberyEvent.Block(G) * 100:0}%");
            m.Row("Robber tonight", () => G.Venue == null ? "-" : $"{RobberyEvent.Risk(G) * 100:0.#}%, up to {Lang.Money(RobberyEvent.LossOf(G))}");
        }
    }

    /// 5.4 Baskın: rüşvet, gizli çıkış ya da avukat. Tutmayan seçenek kapanır, kalanlar yeniden sorulur; hiçbiri kalmazsa oyun biter.
    /// Rüşvetin parası geri gelir (KARARLAR) ama tutmayan her deneme itibar ve ısı bırakır; avukat ısıyı daha çok düşürür (#688).
    public class RaidEvent : CardEvent
    {
        public override string Id => "5.4";
        public override string Default => "backdoor";
        public override Urgency Urgency => Urgency.Urgent;
        public override float? Chance(string key) => key switch
        {
            "bribe" => PoliceNumbers.BribeChance(G.Get(Stat.Heat)),
            "backdoor" => G.Find<StoryArcs>()?.SailorRescueReady == true ? 1f : PoliceNumbers.DoorChance,
            _ => null
        };
        public override string FailNote(string key) => key switch
        {
            "bribe" => $"Money returned, Heat +{PoliceNumbers.FailedHeat} after the raid. Escape another way or lose",
            "backdoor" => $"Heat +{PoliceNumbers.FailedHeat} after the raid. Pay or lose",
            _ => null
        };
        public override StatChange[] FailEffects(string key) => key == "lawyer" ? None : new[] { Change(Stat.Reputation, -PoliceNumbers.FailedReputation) };
        public override string Note(string key) => $"Heat drops to {Police.HeatAfter(key == "lawyer")} if higher" + (Police.Failed > 0 ? $", then +{Police.Failed * PoliceNumbers.FailedHeat} for what went wrong" : "");
        public override StatChange[] Effects(string key)
        {
            var changes = new System.Collections.Generic.List<StatChange>();
            if (key == "backdoor") changes.Add(Change(Stat.Reputation, -PoliceNumbers.DoorReputation));
            float heat = Police.HeatLeft(key == "lawyer") - G.Get(Stat.Heat);
            if (Mathf.Abs(heat) >= .5f) changes.Add(Change(Stat.Heat, heat));
            return changes.ToArray();
        }
        public override float Weight => 0; // zarını Police atar

        /// Haydar önceki cevabı hatırlar (#672).
        public const string PaidIntro = "Your envelopes were always kind, my friend, but tonight I bring company. Please, nobody stand up.",
            RefusedIntro = "You told me no once, my friend. Tonight I bring company. Please, nobody stand up.";
        public override string Intro(int times) => G.Find<CareerBook>()?.Data.haydar switch { CareerBook.Paid => PaidIntro, CareerBook.Refused => RefusedIntro, _ => Text.Intro(times) };

        Police Police => G.Find<Police>();

        public override bool Prepare() => Police != null && G.Phase == Phase.Night;
        public override void Shown() => Police.Enter();

        public override int Cost(string key) => key switch
        {
            "bribe" => RaidRisk.Bribe(G),
            "lawyer" => StaffEventTuning.ByTier(PoliceNumbers.Lawyer, G.Venue.tier),
            _ => 0
        };

        /// Rüşvetin ve gizli çıkışın şansı seçmeden önce yazar. Çıkış tutmazsa geriye yalnız paralı yollar kalır, onlar da yoksa oyun biter.
        public override string Fill(string text) => EventTexts.At(G.Venue.tier, text);

        public override string WhyNot(string key) => key == "backdoor" && !Police.HasDoor && G.Find<StoryArcs>()?.SailorRescueReady != true ? "" : null;

        public override Outcome Choose(string key)
        {
            if (key == "bribe")
            {
                if (!Police.Lucky("raid bribe", PoliceNumbers.BribeChance(G.Get(Stat.Heat))))
                {
                    G.Add(Stat.Cash, Paid, Text.title); // zarfı geri iter
                    Police.Fail();
                    return Outcome.Again;
                }
            }
            else if (key == "backdoor")
            {
                bool sailorHelped = G.Find<StoryArcs>()?.ConsumeSailorBackdoor() == true;
                if (!sailorHelped && !Police.Lucky("raid door", PoliceNumbers.DoorChance)) { Police.Fail(); return Outcome.Again; }
                G.Add(Stat.Reputation, -PoliceNumbers.DoorReputation, "Guests ran from the police");
                G.Find<SecretExit>()?.Flee();
            }
            Police.Escape(key == "lawyer");
            return Outcome.Done;
        }

        /// Düğmede yazan, yani ödenmiş olan rüşvet.
        int Paid => owner.Card.choices.Find(c => c.key == "bribe").cost;
    }

    /// 5.1 Komiser Haydar görmezden gelmek için para ister: bir kereliğine ödenir ya da reddedilir.
    public class CommissionerEvent : CardEvent
    {
        public override string Id => "5.1";
        public override string Default => "refuse";
        public override bool MayHappen() => true;
        public override bool CanHappen() => GuestsToday;
        public override StatChange[] Effects(string key) => key == "pay"
            ? WhyNot(key) != null ? None : new[] { Change(Stat.Heat, -PoliceNumbers.BribeDrop(G)) }
            : Cold ? new[] { Change(Stat.Trust, PoliceNumbers.RefuseTrust) }
            : new[] { Change(Stat.Heat, PoliceNumbers.RefuseHeat), Change(Stat.Trust, PoliceNumbers.RefuseTrust) };
        /// Isı yokken ödenen para boşa giderdi (#1167). Ödenemeyen kartı reddetmek de ısı getirmez, yoksa oyuncu cezaya zorlanırdı (#1235).
        bool Cold => PoliceNumbers.BribeDrop(G) < .5f;
        public override string WhyNot(string key) => key == "pay" && Cold ? "No Heat to lower" : null;
        public override int Cooldown => 6;

        /// Bir gelişinde önceki cevabı anar, ötekinde her zamanki gibi konuşur (#672).
        public const string PaidIntro = "Last time you were kind, my friend, and I slept well. {cost} would buy me another good night.",
            RefusedIntro = "Last time you said no, my friend, and I have a good memory. {cost} would help me forget.";
        public override string Intro(int times) => (times % 2 == 0 ? null : G.Find<CareerBook>()?.Data.haydar) switch { CareerBook.Paid => PaidIntro, CareerBook.Refused => RefusedIntro, _ => Text.Intro(times) };

        int Price => StaffEventTuning.ByTier(PoliceNumbers.Haydar, G.Venue.tier);

        public const string ColdResult = "Haydar finds nothing to write down tonight. Players hear that you said no.";
        public override string Fill(string text) => text == Text.Option("refuse").result && Cold ? ColdResult : text.Replace("{cost}", Lang.Money(Price));
        public override int Cost(string key) => key == "pay" ? Price : 0;

        public override Outcome Choose(string key)
        {
            if (key == "pay") G.Add(Stat.Heat, -PoliceNumbers.BribeHeat(G), "Haydar looks away");
            else
            {
                if (!Cold) G.Add(Stat.Heat, PoliceNumbers.RefuseHeat, "Refused Haydar");
                G.Add(Stat.Trust, PoliceNumbers.RefuseTrust, "Refused Haydar");
            }
            return Outcome.Done;
        }
    }

    /// 4.3 Soygun: soyguncu kasaya gider. Fedai kendisi koşar, yoksa oyuncu tıklar; engellemek yine de şanstır. Bakılmazsa hep kaçar.
    public class RobberyEvent : InstantEvent
    {
        static readonly Role[] guard = { Role.Guard };
        static readonly (string hint, string solved, string missed) shared;
        static RobberyEvent() { var t = EventTexts.Get("4.3"); shared = (t.hint, t.solved, t.missed); }

        Agent robber;

        public override string Id => "4.3";
        public override Ico Icon => Ico.Alarm;
        public override float IconHeight => 1.9f;
        public override float Seconds => PoliceNumbers.RobberySeconds;
        public override float Chance => PoliceNumbers.RobberyChance(G.Value(Mod.Security), G.Cash) * G.Value(Press.RobberyTimes);
        public override Role[] Helpers => guard;
        public override float WorkSeconds => PoliceNumbers.RobberyWork;

        static bool Works(Game g, string type) => g.Venue != null && g.Venue.hall.items.Exists(i => i.type == type && g.OutOfUse(i) == null);

        /// Dükkân kartındaki kamera bonusu satırı (#912).
        public const string CameraBonus = "Camera sees the cash: +10% to stop a robber.";
        public const string CameraHalf = "Camera sees the cash: +5% to stop a robber.";
        public const string CameraShop = "Camera sees the cash: +5% to stop a robber, +10% with a bouncer at the camera desk.";
        /// Dükkân kartı: masada kimse yokken yarısı sayılır (#1166).
        public static string ShopLine(Game g) => SecurityRoom.Manned(g) ? CameraBonus : CameraShop;
        public const string CameraNoCash = "Camera does not see the cash.";
        /// Eşyanın panelindeki bonus satırı: kamera parayı görüyorsa +10%, görmüyorsa uyarı; başka eşyada null.
        public static string BonusLine(Game g, ItemData d) =>
            d?.type != "camera" ? null : !Zones.SeesCash(g, d) ? CameraNoCash : Zones.Power(g) < 1 ? CameraHalf : CameraBonus;
        /// Kasa odası (ya da F1'deki deneme bayrağı) var mı?
        public static bool HasVault(Game g) => g.Find<Police>()?.HasVault == true || Rooms.Ready(RoomKind.Vault);

        /// Şu anki engelleme şansı. Kamera, paranın durduğu yeri görüyorsa sayılır.
        public static float Block(Game g) =>
            PoliceNumbers.BlockChance(g.Find<Staff>()?.FloorGuards ?? 0, Zones.SeesCash(g), HasVault(g), Zones.Power(g));
        static string OddsText(Game g) => $"{Mathf.RoundToInt(Block(g) * 100)}%";

        int Loss => LossOf(G);
        /// Soyguncu şimdi kaçarsa götüreceği para: kasanın payı, en çok üç gecelik kâr; çelik kasa varsa yarısı. Kasa odasının basamakları kalanı azaltır.
        public static int LossOf(Game g) => Mathf.RoundToInt(PoliceNumbers.RobberyLoss(g.Venue?.tier ?? 1, g.Cash, Works(g, "safe")) * g.Value(Rooms.RobberyLoss));

        /// Bu gece soyguncu gelme şansı. İlk gecelerde ve kasa boşken 0. Baskınınki gibi önceden yazar (#688).
        public static float Risk(Game g) => g.Venue == null || g.Night <= PoliceNumbers.SafeNights ? 0 : PoliceNumbers.RobberyChance(g.Value(Mod.Security), g.Cash) * g.Value(Press.RobberyTimes);
        /// "Robber tonight: 7%, takes up to $900." Tehlike yoksa boş.
        public static string RiskLine(Game g) => Risk(g) < .005f || LossOf(g) <= 0 ? "" : $"Robber tonight: {Mathf.RoundToInt(Risk(g) * 100)}%, takes up to {Lang.Money(LossOf(g))}.";

        /// Kasada para varken gelir, az parada seyrek; baskın gibi ilk geceler sakindir.
        public override bool CanHappen() => G.Night > PoliceNumbers.SafeNights && G.Cash > 0;

        public override bool Place(Live e)
        {
            if (G.Find<Police>() == null || Loss <= 0) return false;
            Say((shared.hint.Replace("{odds}", OddsText(G)).Replace("{loss}", Lang.Money(Loss)), shared.solved, shared.missed));
            if (!World.I || !Crowd.I) return true;

            var door = Crowd.I.DoorInside;
            var till = Till();
            var at = till ? till.Footprint.c : Vector2.zero;
            if (!World.I.nav.Nearest(till ? Front(till.Footprint) : at, 4, out e.spot, Mathf.Max(1, World.I.nav.Region(door)))) e.spot = door;

            var spot = e.spot;
            var face = new Vector3(at.x, 0, at.y);
            robber = Crowd.I.Send(Role.Brawler);
            robber.hurry = 1.5f;
            robber.brain = a => { if (!a.GoNear(spot, Act.Look, 60, face)) a.Halt(Act.Look, 1); };
            return true;
        }

        /// Eşyanın önünde bir adım: soyguncu kasayla duvarın arasında kaybolmasın.
        public static Vector2 Front(Obb f) => f.c - f.ay * (f.h.y + .4f);

        /// Paranın durduğu yer: kasa, banko, yazar kasa ya da bar.
        static PlacedItem Till()
        {
            foreach (var type in Zones.Tills)
                foreach (var it in World.I.items.Values)
                    if (it.data.type == type) return it;
            return null;
        }

        public override void Solved(Live e)
        {
            if (!G.Find<Police>().Lucky("robbery", Block(G))) Rob(true);
            else { G.Find<SecurityNotes>()?.Repelled(); RepelledEffect(e); }
            G.Find<Memories>()?.Remember(Memories.Robbery);
            Leave();
        }

        /// Soygun önlenince olumlu ses ve kısa görsel parıltı (#1280).
        void RepelledEffect(Live e)
        {
            Sfx.Play("win");
            var at = robber ? robber.transform.position : e != null ? e.At : Vector3.zero;
            Effects.Show(Spark.Star, at + Vector3.up * 1.4f, 1.3f);
        }
        public override void Missed(Live e)
        {
            Rob(false);
            G.Find<Memories>()?.Remember(Memories.Robbery);
            Leave();
        }

        /// Çalınan paranın defterdeki adı.
        public const string Taken = "Robbery";

        /// Olayın sonucu şans olduğu için yazı da ona göre değişir; gece bitince ortak yazı geri gelir.
        void Rob(bool tried)
        {
            int loss = Loss;
            G.Add(Stat.Cash, -loss, Taken);
            string why = !tried ? "Nobody stopped him in time."
                : (G.Find<Staff>()?.FloorGuards ?? 0) == 0 ? $"No bouncer ({OddsText(G)} chance)."
                : $"He broke free ({OddsText(G)} chance).";
            string gone = $"{why} The robber gets away with {Lang.Money(loss)}.";
            Say((Text.hint, gone, gone));
            Sfx.Play("no");
        }
        void Say((string hint, string solved, string missed) t) => (Text.hint, Text.solved, Text.missed) = t;

        void Leave()
        {
            if (robber)
            {
                robber.hurry = 2;
                robber.SendOut();
            }
            robber = null;
        }

        public override void NightEnd(NightReport report)
        {
            Leave();
            Say(shared);
        }
    }
}

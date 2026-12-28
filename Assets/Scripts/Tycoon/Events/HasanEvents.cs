using System;
using System.Linq;
using UnityEngine;

namespace Casino.Tycoon
{
    /// Hasan Amca'nın (OLAYLAR.md 6.1) bütün sayıları.
    public static class HasanTuning
    {
        // oynarsa: ilk seferki para; her tekrarda azalır, müdavimlerin güveni daha çok sarsılır
        public static readonly int[] Money = { 40, 190, 850 };         // mekâna göre, gecelik kârın ~%7'si (#652)
        public const float Less = .6f;
        public const int LeastMoney = 10, TrustLost = 4, TrustMore = 2, TrustMost = 10;
        // geri çevrilirse ve işe girerse
        public const int SentHomeTrust = 2, JobTrust = 4;
        public const int Skill = 2, Loyalty = 5;
        // yeniden gelmeden önce geçen gece
        public const int First = 4, AfterPlay = 2, AfterRefuse = 7;
        /// Oyun yerinde oturduğu süre, saniye.
        public const float SitSeconds = 20;
    }

    /// Hasan Amca'nın hatırladıkları ve salondaki misafir bedeni. Beden yalnız görüntüdür: hesaba karışmaz, kayda girmez.
    public class HasanMemory : GameSystem<HasanMemory.Save>
    {
        /// Son seçim ("play", "refuse", "job") ve birikimini kaç kere oynadığı.
        /// work: Here, LetGo ya da boş (hiç çalışmadı, kendisi ayrıldı, eski mekânda kaldı).
        /// worked: bir kere işe girdi, güveni bir daha artırmaz (#645).
        /// promised: işe girdi, ilk gecesinin sonunu bekliyor. early: o geceyi bitirmeden çıkarıldı, güveni daha kazandırmadı (#688).
        [Serializable] public class Save { public string last = ""; public int plays; public string work = ""; public bool worked, promised, early; }

        const string Here = "here", LetGo = "fired";

        Agent body;
        string answer;          // açık kartta seçilen; null: daha seçilmedi
        bool looked, sitting;   // oyun yerine baktı mı, oturdu mu
        float left;             // oturacağı süre

        // ---------- iş ----------
        /// Bu salonda çalışıyor mu?
        public bool Hired => G.Find<Staff>()?.All.Any(w => w.who == Worker.Hasan) == true;

        /// Veda gecesine misafir gelebilir mi? Burada ya da arkada kalan mekânda çalışıyorsa zaten bizimledir.
        public bool CanVisit => !Hired && !G.Core.past.Exists(v => v.people.Exists(w => w.who == Worker.Hasan));

        /// Son işinden siz mi çıkardınız? Yeniden işe girene kadar sürer.
        public bool Fired { get { Notice(); return Data.work == LetGo; } }

        /// Kovulunca haber gelmez: çalışıyordu, artık listede yok. Kovmadan ayrıldığı yerlerde önce Forget çağrılır.
        void Notice()
        {
            if (Hired) Data.work = Here;
            else if (Data.work == Here) Data.work = LetGo;
        }

        /// Kovulmadan ayrıldıysa: maaşı ödenmeyip gitti ya da eski mekânda kaldı.
        void Forget() { if (!Hired && Data.work == Here) Data.work = ""; }

        /// Eski kayıtta alan yoktur, çalışıyorsa buradan öğrenilir. Çalışmıyorsa karar verilmez: rapor ekranındaki kayıtta kendisi gitmiş olabilir.
        public override void Loaded()
        {
            if (Hired) Data.work = Here;
            if (!Data.promised && !Data.early) Data.worked |= Data.work != "" || Data.last == "job" || G.Find<Staff>()?.Data.hasan?.who == Worker.Hasan || G.Core.past.Exists(v => v.people.Exists(w => w.who == Worker.Hasan));
        }

        public override void DayStart() => Forget();

        /// Eski mekânda kalan kovulmuş sayılmaz. Personel listesi bizden önce de sonra da ayrılabilir.
        public override void MovingOut(VenueData old) { if (!old.people.Exists(w => w.who == Worker.Hasan)) Notice(); }

        public override void MovedIn()
        {
            body = null;
            Forget();
        }

        /// Güven, işe alınınca değil ilk gecesini çalışınca gelir: aynı gün alıp kovan bir şey kazanmasın (#688).
        void FirstNight()
        {
            if (!Data.promised) return;
            Data.promised = false;
            (Data.worked, Data.early) = (Hired, !Hired);
            if (Hired) G.Add(Stat.Trust, HasanTuning.JobTrust, "Hasan Amca works here");
        }

        /// Kart açılınca kapıdan girer. Salon yoksa hiçbir şey olmaz.
        public void Visit()
        {
            if (!Crowd.I || !World.I || World.I.nav == null) return;
            // önceki ziyareti ya da kovulan çalışan hâli daha çıkmamış olabilir: iki Hasan Amca olmaz
            foreach (var a in Crowd.I.all.ToArray())
                if (a == body || a.worker?.who == Worker.Hasan) Crowd.I.Gone(a);

            answer = null;
            looked = sitting = false;
            body = Crowd.I.Send(Role.Guest, Look.Of(Who.Hasan));
            body.brain = Think;
        }

        /// Birikimini oynar: her seferinde daha azı kalmıştır, müdavimlerin güveni daha çok sarsılır.
        public (int money, int trust) Loss()
        {
            int first = StaffEventTuning.ByTier(HasanTuning.Money, G.Venue.tier);
            int money = Mathf.Max(HasanTuning.LeastMoney, Mathf.RoundToInt(first * Mathf.Pow(HasanTuning.Less, Data.plays)));
            int trust = Mathf.Min(HasanTuning.TrustMost, HasanTuning.TrustLost + HasanTuning.TrustMore * Data.plays);
            return (money, trust);
        }

        public void Lose()
        {
            var (money, trust) = Loss();
            G.Add(Stat.Cash, money, "Hasan Amca");
            G.Add(Stat.Trust, -trust, "Hasan Amca lost it all");
            Data.plays++;
            Data.last = "play";
        }

        /// Karttaki seçim: oynar, evine döner ya da işe girer.
        public void Answer(string key)
        {
            answer = key;
            Notice(); // işe girdiyse aynı gün kovulsa da hatırlansın
            if (!body) return;
            if (key == "refuse") body.SendOut();
            else if (key == "job") // çalışan bedenini StaffFloor getirir
            {
                Crowd.I.Gone(body);
                body = null;
            }
        }

        /// Boşta kalınca: bir kere oyun yeri arar (yoksa bakınır), sonrasında çıkar.
        void Think(Agent a)
        {
            // kart seçim yapılmadan kalktıysa ("Let it go") beklemesin, çıksın
            if (answer == null && G.Find<Events>()?.Card?.what is not (HasanEvent or ManInPhotoEvent)) { a.SendOut(); return; }
            if (answer != "play") { a.Halt(Act.Look, 1); return; }
            if (looked) { a.SendOut(); return; }
            looked = true;
            var seat = Crowd.I.GameSeat();
            if (seat != null && a.GoToSeat(seat)) return;
            if (!World.I.nav.RandomFree(World.I.nav.Region(a.Pos), out var spot) || !a.GoNear(spot, Act.Look, 6)) a.Halt(Act.Look, 6);
        }

        public override void Tick(float dt)
        {
            if (!body || body.wantsOut || !body.Using) return;
            if (!sitting)
            {
                sitting = true;
                left = HasanTuning.SitSeconds;
                body.Stay(HasanTuning.SitSeconds); // misafir süresi daha erken kaldırmasın
            }
            else if ((left -= dt) <= 0) body.SendOut();
        }

        /// Maaşlardan (Costs, 40) önce: listeden şimdiye kadar çıktıysa kovulmuştur, sabaha kadar çıkan kendisi gitmiştir.
        public override void NightEnd(NightReport report)
        {
            Notice();
            FirstNight();
            if (body) body.SendOut();
            body = null;
        }
    }

    /// 6.1 Hasan Amca oynamak istiyor. Birikimini bitiriyor; bağımlılık şaka değildir.
    public class HasanEvent : CardEvent
    {
        public override string Id => "6.1";
        public override string Default => "refuse";

        /// Kovulduysa bunu söyler. EventTexts'teki üç cümle sırayla döndüğü için burada durur.
        public const string FiredIntro = "You let me go, and I understand. My house is very quiet, so may I sit and play a little?";
        public override string Intro(int times) => Memory.Fired ? FiredIntro : Text.Intro(times);

        HasanMemory Memory => G.Find<HasanMemory>();
        Staff Staff => G.Find<Staff>();

        public override int Cooldown => Memory?.Data.last switch
        {
            "play" => HasanTuning.AfterPlay,
            "refuse" => HasanTuning.AfterRefuse,
            _ => HasanTuning.First
        };

        /// Burada ya da arkada kalan mekânda çalışırken müşteri olarak gelmez. Fotoğraf için geldiği gece bir daha gelmez, veda gecesinde (#942) zaten salondadır.
        public override bool CanHappen() => Memory != null && G.Find<CareerBook>()?.LastNight != true && owner.NightSeen(EventCalendar.Story[1]) != G.Night && !G.Core.past.Exists(v => v.people.Exists(w => w.who == Worker.Hasan)) && (Staff == null || Staff.All.All(w => w.who != Worker.Hasan));
        public override bool Prepare() => CanHappen();

        public override void Shown() => Memory.Visit();

        /// İşi ve maaşı teklif etmeden önce yazsın.
        public override string Note(string key) => key == "job" ?
            $"Waiter, {Lang.Money(Staff?.HasanWage ?? StaffTuning.Wage(Role.Waiter, HasanTuning.Skill, G.Venue?.tier ?? 1))} a night." + (Memory.Data.worked ? "" : $" Customer trust +{HasanTuning.JobTrust} after his first night") : null;
        public override StatChange[] Effects(string key)
        {
            if (key == "job") return None; // güveni ilk gecesinin sonunda gelir, notta yazar
            if (key == "refuse") return new[] { Change(Stat.Trust, HasanTuning.SentHomeTrust) };
            var (money, trust) = Memory.Loss();
            return new[] { Change(Stat.Cash, money), Change(Stat.Trust, -trust) };
        }

        public override string WhyNot(string key) =>
            key != "job" ? null : Staff == null ? "" : Staff.WhyLocked(Role.Waiter);

        public override Outcome Choose(string key)
        {
            var past = Memory.Data;
            if (key == "play") Memory.Lose();
            else if (key == "refuse")
            {
                G.Add(Stat.Trust, HasanTuning.SentHomeTrust, "Sent Hasan Amca home");
                past.plays = Mathf.Max(0, past.plays - 1);
            }
            else
            {
                Staff.HireHasan();
                past.promised = !past.worked; // kov, yeniden al döngüsü güven getirmesin
            }
            past.last = key;
            Memory.Answer(key);
            return Outcome.Done;
        }
    }
}

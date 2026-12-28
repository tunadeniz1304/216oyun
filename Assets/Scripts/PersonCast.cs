using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Casino
{
    /// House Edge'in kadrosu: hangi görünüşü hangi hazır çizilmiş kişi (Resources/Models/People) canlandırır.
    /// Yalnız görüntüdür, oyunun zarını atmaz. Eski modlar parçalı gövdeleriyle kalır.
    public static class PersonCast
    {
        /// Testler ve galeriler eski gövdeyi görmek isterse.
        public static bool Off;
        public static bool On => GameMode.HouseEdge && !Off;

        /// Rol ya da müşteri tipi -> kişiler. Dosya adı "tip_kişi"dir; @ ile başlayan ad olduğu gibi kullanılır.
        static readonly Dictionary<string, string> pools = new()
        {
            { "dealer", "kerem riza emre hakan tolga serkan yusuf burak ilker selin aylin deniz esra pinar merve sevgi derya" },
            { "janitor", "sevim metin aylin dursun emine sukru melahat emre" },
            { "technician", "hatice burak gulcan onur selin nesrin" },
            { "guard", "kadir selin zeynep rifat ayla kaan tarik berna" },
            { "police", "sami sevgi volkan melis" },
            { "doorman", "emre pelin cevdet necati" },
            { "waiter", "kadir selin huseyin irem ceren orhan" },
            { "cashier", "aylin erol merve tarik" },
            { "bartender", "kerem defne teoman" },
            { "accountant", "tarik erol sevgi" },
            { "manager", "rustem selda nur ferit" },
            { "pianist", "ekrem nehir vedat" },
            { "singer", "ayla nesrin bade yasemin" },
            { "star", "diva" },
            { "dj", "baris" },
            { "local", "huseyin behcet sami sukru ibrahim cemal saffet dursun riza halit veysel kadir" },
            { "tourist", "hakan pelin nalan rifat derin lale kaan sibel can yusuf" },
            { "gambler", "@regular demir bulent cemil cevdet kadir cengiz rifat sinem perihan nuran nazan kemal hulya berk rana birol mert sebnem" },
            { "sailor", "demir bulent cevdet cengiz rifat kemal berk birol mert" }, // kumarbazların üniformalısı
            { "whale", "cengiz sait vera balina" },
            { "vip", "bahadir tarik nihat tuncay yildiz ela nalan sebnem" },
            { "guest", "ece arda defne emir buse onur irmak naz tolga seda levent hale nermin zerrin gonul selin leyla rasim zeki aylin cemal sevgi melis banu ferit murat gunes kerem berk volkan" },
            { "nightshift", "@guest_irmak @guest_kerem @guest_emir @guest_levent @guest_tolga @guest_berk @guest_volkan" }, // işten çıkmış, sade giyimli
            { "brawler", "emin yavuz" },
        };
        static readonly Dictionary<string, string[]> cast = pools.ToDictionary(p => p.Key, p => p.Value.Split(' ').Select(n => n[0] == '@' ? n[1..] : p.Key + "_" + n).ToArray());

        /// Adı olan herkes: her zaman aynı kişi.
        public static readonly string[] Known = { "who_necmi", "who_baron", "who_inspector", "who_rich", "who_haydar", "who_riza", "who_hasan", "who_harac", "who_winner", "who_palace", "who_velvet", "who_harbour", "who_tax", "who_landlord", "who_neighbour", "who_journalist", "who_gang", "who_hotel" };
        public static IEnumerable<string> Everyone => cast.Values.SelectMany(n => n).Concat(Known).Distinct();
        public static IReadOnlyList<string> Pool(string name) => cast[name];

        /// Tayfanın ayrı dosyası yoktur: kumarbazın modeli okunurken üniforma giyer (PersonFigure.Uniform).
        public static bool IsSailor(string who) => who.StartsWith("sailor_", System.StringComparison.Ordinal);
        public static string FileOf(string who) => IsSailor(who) ? "gambler_" + who[7..] : who;

        /// Salonda şu an kaç kişinin üstünde olduğu: kalabalıkta aynı yüz yan yana gelmesin.
        static readonly Dictionary<string, int> worn = new();
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Reset() { worn.Clear(); Off = false; }

        public static string Of(Who w) => "who_" + w switch
        {
            Who.Necmi => "necmi", Who.Baron => "baron", Who.Inspector => "inspector", Who.Rich => "rich", Who.Haydar => "haydar",
            Who.Riza => "riza", Who.Hasan => "hasan", Who.Harac => "harac", _ => "winner"
        };
        public static string Of(Face f) => "who_" + f switch
        {
            Face.PalaceBoss => "palace", Face.VelvetBoss => "velvet", Face.HarbourBoss => "harbour", Face.TaxInspector => "tax",
            Face.Landlord => "landlord", Face.Neighbour => "neighbour", Face.Journalist => "journalist", _ => "gang"
        };

        /// Görünüşün kadrosu: önce rol, müşteride tip.
        static string PoolOf(in Look l) => l.role switch
        {
            Role.Dealer => "dealer", Role.Waiter => "waiter", Role.Cashier => "cashier", Role.Bartender => "bartender", Role.Pianist => "pianist",
            Role.Singer => "singer", Role.Janitor => "janitor", Role.Technician => "technician", Role.Doorman => "doorman", Role.Accountant => "accountant",
            Role.Manager => "manager", Role.Brawler => "brawler", Role.Guard => l.Has(Gear.Badge) ? "police" : "guard",
            _ => l.guest switch
            {
                GuestType.Local => "local", GuestType.Tourist => "tourist", GuestType.Whale => "whale", GuestType.NightShift => "nightshift",
                GuestType.Gambler => l.Has(Gear.Tie) ? "vip" : l.Has(Gear.Buttons) ? "sailor" : "gambler", _ => "guest" // hileci ve sivil polis sıradan görünür
            }
        };

        /// Aynı görünüş hep aynı kişidir (FNV özeti): çalışanın kartındaki yüzle salondaki gövde aynı olur.
        public static string Of(Look l)
        {
            if (!string.IsNullOrEmpty(l.figure)) return l.figure;
            if (l.role is Role.Baron or Role.Rich or Role.Inspector) return Of(l.role switch { Role.Baron => Who.Baron, Role.Rich => Who.Rich, _ => Who.Inspector });
            var pool = cast[PoolOf(l)];
            return pool[Hash(l) % (uint)pool.Length];
        }

        /// Kalabalığa giren: müşteri kadrosunda o an salonda en az olan seçilir.
        public static string Join(Look l)
        {
            string who = Of(l);
            if (string.IsNullOrEmpty(l.figure) && l.role == Role.Guest)
            {
                var pool = cast[PoolOf(l)]; uint from = Hash(l);
                for (uint i = 1; i < pool.Length && Count(who) > 0; i++) { var other = pool[(from + i) % (uint)pool.Length]; if (Count(other) < Count(who)) who = other; }
            }
            worn[who] = Count(who) + 1;
            return who;
        }
        public static void Leave(string who) { if (Count(who) > 0) worn[who]--; }
        static int Count(string who) => worn.TryGetValue(who, out int n) ? n : 0;

        static uint Hash(Look l)
        {
            uint h = 2166136261; foreach (char c in l.Key) h = (h ^ c) * 16777619;
            h = (h ^ h >> 13) * 1540483477; return h ^ h >> 16;
        }
    }
}

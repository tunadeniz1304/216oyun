using System.Linq;

namespace Casino.Tycoon
{
    /// 9.10 Bir kulüp üç geceliğine bir masa kiralamak ister (#938). Kira bellidir, masanın kendi kazancı şansa kalır.
    public class ClubEvent : CardEvent
    {
        const string Yes = "lease";
        public override string Id => ClubTable.Card;
        public override string Default => "no";
        public override int MinTier => ClubNumbers.MinTier;
        public override int Cooldown => 10;
        public override float Weight => .6f; // seyrek gelir
        public override bool Morning => true; // masa o akşam kulübündür

        ItemData table;
        ClubTable Club => G.Find<ClubTable>();

        public override bool CanHappen() => Club is { Active: false } club && club.Wanted().Count > 0 && club.OpenGames > ClubNumbers.OthersOpen &&
            G.Venue.hall.items.Exists(d => Bars.Is(d.type) && G.OutOfUse(d) == null);

        /// Hangi masayı istediklerini kulüp seçer. Ev oyunsuz kalmaz.
        public override bool Prepare()
        {
            table = null;
            if (Club == null || G.Venue?.tier < MinTier || Club.OpenGames < 2) return false;
            var wanted = Club.Wanted();
            if (wanted.Count > 0) table = wanted[G.Dice("club table").Next(wanted.Count)];
            return table != null;
        }

        string Name => HouseEdge.Of(table.type).name;
        /// Masanın açık olduğu son gecelerdeki ortalaması; oynanmadıysa boş.
        string Lately => G.Find<TableBook>()?.Of(table.id)?.nights.FindAll(n => n.closed is null or "") is { Count: > 0 } nights ? $" It made about {Lang.Money(nights.Sum(n => n.take) / nights.Count)} a night." : "";

        public override string Note(string key) => key != Yes ? null :
            $"They want your {Name} table.{Lately} They pay {Lang.Money(ClubNumbers.Lease(G.Venue.tier))} and drinks a night. " +
            $"{Odds(ClubNumbers.RowChanceAll)} chance of one argument: Heat +{ClubNumbers.RowHeat}, Reputation −{ClubNumbers.RowReputation}";

        public override Outcome Choose(string key)
        {
            if (key == Yes) Club.Begin(table.id);
            return Outcome.Done;
        }
    }
}

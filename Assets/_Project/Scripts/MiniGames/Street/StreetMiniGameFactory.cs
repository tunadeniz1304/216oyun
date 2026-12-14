using HouseEdge.Core.Contracts;
using HouseEdge.Simulation;

namespace HouseEdge.MiniGames
{
    // Sokak oyunları factory'si (§5.2 inşa kuralı): Craps/Shell/HighCard WP9 çekirdeği,
    // Hi-Lo WP3 session'ına delege edilir ve StreetHiLoSession ile sarılır.
    // WP3 factory yoksa Hi-Lo için null döner; host tur başlatmaz.
    public class StreetMiniGameFactory : IMiniGameFactory
    {
        private readonly IMiniGameFactory _hiLoFactory;

        public StreetMiniGameFactory(IMiniGameFactory hiLoFactory)
        {
            _hiLoFactory = hiLoFactory;
        }

        public IMiniGameSession CreateSession(GameKind kind, GameDefinitionData definition)
        {
            switch (kind)
            {
                case GameKind.StreetCraps: return new StreetCrapsSession(definition);
                case GameKind.ShellGame: return new ShellGameSession(definition);
                case GameKind.HighCard: return new HighCardSession(definition);
                case GameKind.HiLo:
                    if (_hiLoFactory == null) return null;
                    IMiniGameSession inner = _hiLoFactory.CreateSession(kind, definition);
                    return inner != null ? new StreetHiLoSession(inner) : null;
                default: return null;
            }
        }

        public IGameOddsModel GetOddsModel(GameKind kind, GameDefinitionData definition)
        {
            switch (kind)
            {
                case GameKind.StreetCraps: return new StreetCrapsOddsModel(definition);
                case GameKind.ShellGame: return new ShellGameOddsModel(definition);
                case GameKind.HighCard: return new HighCardOddsModel(definition);
                case GameKind.HiLo: return _hiLoFactory != null ? _hiLoFactory.GetOddsModel(kind, definition) : null;
                default: return null;
            }
        }

        public static string DefaultVariantId(GameKind kind)
        {
            return StreetGameRules.GetDefaultVariantId(kind);
        }
    }
}

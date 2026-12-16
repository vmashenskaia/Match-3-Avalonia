using Match3.Core.Config;

namespace Match3.Core.Game;

public sealed class MatchData
{
    public int Score { get; set; }
    public int RemainingSeconds { get; set; }
    public GamePhase Phase { get; set; } = GamePhase.Playing;

    public MatchData()
    {
        RemainingSeconds = GameConfig.Current.InitialSeconds;
    }
}

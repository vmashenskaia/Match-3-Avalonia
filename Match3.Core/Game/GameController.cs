using Match3.Core.Config;
using Match3.Core.Events;
using Match3.Core.Model;
using Match3.Core.Services;

namespace Match3.Core.Game;

public sealed class GameController
{
    private readonly Random _rng;

    public Board Board { get; }
    public MatchData Data { get; }
    public GridPos? Selected { get; private set; }

    public GameController(Board? board = null, MatchData? data = null, Random? rng = null)
    {
        _rng = rng ?? Random.Shared;
        Board = board ?? BoardFactory.CreatePlayable(_rng);
        Data = data ?? new MatchData();
    }

    public IReadOnlyList<GameEvent> TrySelect(int x, int y)
    {
        if (Data.Phase != GamePhase.Playing)
        {
            return Array.Empty<GameEvent>();
        }

        var clicked = new GridPos(x, y);
        if (Board.IsEmpty(x, y))
        {
            return Array.Empty<GameEvent>();
        }

        if (Selected is null)
        {
            Selected = clicked;
            return Array.Empty<GameEvent>();
        }

        var from = Selected.Value;
        if (from == clicked)
        {
            Selected = null;
            return Array.Empty<GameEvent>();
        }

        if (!SwapService.AreNeighbors(from, clicked))
        {
            Selected = null;
            return Array.Empty<GameEvent>();
        }

        var events = new List<GameEvent>();
        SwapService.Swap(Board, from, clicked);
        events.Add(new PiecesSwapped(from, clicked));

        var matches = MatchFinder.Find(Board);
        var involvesSwapped =
            matches.AllMatchedCells.Contains(from) ||
            matches.AllMatchedCells.Contains(clicked);

        if (!involvesSwapped)
        {
            SwapService.Swap(Board, from, clicked);
            events.Add(new SwapReverted(from, clicked));
            Selected = null;
            return events;
        }

        var resolveEvents = BoardResolver.ResolveFully(
            Board,
            movedCells: new[] { clicked, from },
            rng: _rng);
        events.AddRange(resolveEvents);

        var cleared = resolveEvents.OfType<CellCleared>().Count();
        if (cleared > 0 && Data.Phase == GamePhase.Playing)
        {
            Data.Score += cleared * GameConfig.Current.ScorePerCell;
            events.Add(new ScoreChanged(Data.Score));
        }

        Selected = null;
        return events;
    }

    public IReadOnlyList<GameEvent> TickSecond()
    {
        if (Data.Phase != GamePhase.Playing)
        {
            return Array.Empty<GameEvent>();
        }

        if (Data.RemainingSeconds > 0)
        {
            Data.RemainingSeconds--;
        }

        var events = new List<GameEvent>
        {
            new TimeChanged(Data.RemainingSeconds)
        };

        if (Data.RemainingSeconds <= 0)
        {
            Data.RemainingSeconds = 0;
            Data.Phase = GamePhase.GameOver;
            events.Add(new GameOver(Data.Score));
        }

        return events;
    }
}

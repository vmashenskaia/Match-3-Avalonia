using Match3.Core.Config;
using Match3.Core.Events;
using Match3.Core.Model;

namespace Match3.Core.Services;

public static class BoardResolver
{
    public static IReadOnlyList<GameEvent> ResolveFully(
        Board board,
        GridPos? lastMoved,
        Random? rng = null,
        bool createBonuses = true)
    {
        rng ??= Random.Shared;
        var events = new List<GameEvent>();
        var currentLastMoved = lastMoved;
        var safety = 0;
        var maxIterations = GameConfig.Current.MaxCascadeIterations;

        while (true)
        {
            if (++safety > maxIterations)
            {
                throw new InvalidOperationException(
                    $"BoardResolver exceeded {maxIterations} cascade iterations.");
            }

            var matches = MatchFinder.Find(board);
            if (!matches.HasMatches)
            {
                break;
            }

            ResolveOneCascadeWave(board, matches, currentLastMoved, events, rng, createBonuses);
            currentLastMoved = null;
        }

        return events;
    }

    private static void ResolveOneCascadeWave(
        Board board,
        MatchFindResult matches,
        GridPos? lastMoved,
        List<GameEvent> events,
        Random rng,
        bool createBonuses)
    {
        var activationQueue = new Queue<(GridPos Pos, BonusType Bonus)>();
        var activated = new HashSet<GridPos>();

        var pendingBonuses = createBonuses
            ? BonusSpawner.FromMatch(board, matches, lastMoved)
            : new Dictionary<GridPos, (BonusType Bonus, PieceType Type)>();

        EnqueueExistingBonusesInMatch(board, matches, pendingBonuses, activationQueue);
        ClearMatchedCells(board, matches, events);
        PlacePendingBonuses(board, pendingBonuses, events);
        DrainActivationQueue(board, events, activationQueue, activated);
        ApplyGravity(board, events);
        Refill(board, rng, events);
    }

    private static void EnqueueExistingBonusesInMatch(
        Board board,
        MatchFindResult matches,
        Dictionary<GridPos, (BonusType Bonus, PieceType Type)> pendingBonuses,
        Queue<(GridPos Pos, BonusType Bonus)> activationQueue)
    {
        foreach (var pos in matches.AllMatchedCells)
        {
            var cell = board.GetCell(pos.X, pos.Y);
            if (cell is null || cell.Bonus == BonusType.None)
            {
                continue;
            }

            if (pendingBonuses.ContainsKey(pos))
            {
                continue;
            }

            activationQueue.Enqueue((pos, cell.Bonus));
        }
    }

    private static void ClearMatchedCells(
        Board board,
        MatchFindResult matches,
        List<GameEvent> events)
    {
        var cells = matches.AllMatchedCells.ToList();
        events.Add(new CellsMatched(cells));

        foreach (var pos in cells)
        {
            ClearAndEmit(board, pos, events);
        }
    }

    internal static void ClearAndEmit(Board board, GridPos pos, List<GameEvent> events)
    {
        if (board.IsEmpty(pos.X, pos.Y))
        {
            return;
        }

        board.ClearCell(pos.X, pos.Y);
        events.Add(new CellCleared(pos));
    }

    internal static void ClearAndEmit(
        Board board,
        GridPos pos,
        List<GameEvent> events,
        Queue<(GridPos Pos, BonusType Bonus)> activationQueue,
        HashSet<GridPos> activated)
    {
        var cell = board.GetCell(pos.X, pos.Y);
        if (cell is null)
        {
            return;
        }

        if (cell.Bonus != BonusType.None && !activated.Contains(pos))
        {
            activationQueue.Enqueue((pos, cell.Bonus));
        }

        board.ClearCell(pos.X, pos.Y);
        events.Add(new CellCleared(pos));
    }

    private static void PlacePendingBonuses(
        Board board,
        Dictionary<GridPos, (BonusType Bonus, PieceType Type)> pendingBonuses,
        List<GameEvent> events)
    {
        foreach (var (pos, (bonus, type)) in pendingBonuses)
        {
            board.SetCell(pos.X, pos.Y, new Cell(type, bonus));
            if (bonus == BonusType.Bomb)
            {
                events.Add(new BombCreated(pos, type));
            }
            else
            {
                events.Add(new LineCreated(pos, bonus, type));
            }
        }
    }

    private static void DrainActivationQueue(
        Board board,
        List<GameEvent> events,
        Queue<(GridPos Pos, BonusType Bonus)> activationQueue,
        HashSet<GridPos> activated)
    {
        while (activationQueue.Count > 0)
        {
            var (pos, bonus) = activationQueue.Dequeue();
            BonusService.Activate(board, pos, bonus, events, activationQueue, activated);
        }
    }

    private static void ApplyGravity(Board board, List<GameEvent> events)
    {
        for (var x = 0; x < Board.WIDTH; x++)
        {
            var writeY = Board.HEIGHT - 1;

            for (var readY = Board.HEIGHT - 1; readY >= 0; readY--)
            {
                var cell = board.GetCell(x, readY);
                if (cell is null)
                {
                    continue;
                }

                if (readY != writeY)
                {
                    board.ClearCell(x, readY);
                    board.SetCell(x, writeY, cell);
                    events.Add(new CellFell(new GridPos(x, readY), new GridPos(x, writeY)));
                }

                writeY--;
            }

            for (var y = writeY; y >= 0; y--)
            {
                board.ClearCell(x, y);
            }
        }
    }

    private static void Refill(Board board, Random rng, List<GameEvent> events)
    {
        for (var x = 0; x < Board.WIDTH; x++)
        {
            for (var y = 0; y < Board.HEIGHT; y++)
            {
                if (!board.IsEmpty(x, y))
                {
                    continue;
                }

                var type = BoardFactory.RandomPieceType(rng);
                board.SetCell(x, y, new Cell(type));
                events.Add(new CellSpawned(new GridPos(x, y), type));
            }
        }
    }
}

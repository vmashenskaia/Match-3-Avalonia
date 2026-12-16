using Match3.Core.Events;
using Match3.Core.Model;

namespace Match3.Core.Services;

public static class BonusService
{
    public static void Activate(
        Board board,
        GridPos pos,
        BonusType bonus,
        List<GameEvent> events,
        Queue<(GridPos Pos, BonusType Bonus)> activationQueue,
        HashSet<GridPos> activated)
    {
        if (bonus == BonusType.None)
        {
            return;
        }

        if (!activated.Add(pos))
        {
            return;
        }

        events.Add(new BonusActivated(pos, bonus));
        BoardResolver.ClearAndEmit(board, pos, events);

        switch (bonus)
        {
            case BonusType.LineHorizontal:
            case BonusType.LineVertical:
                ActivateLine(board, pos, bonus, events, activationQueue, activated);
                break;
            case BonusType.Bomb:
                ActivateBomb(board, pos, events, activationQueue, activated);
                break;
        }
    }

    private static void ActivateLine(
        Board board,
        GridPos pos,
        BonusType bonus,
        List<GameEvent> events,
        Queue<(GridPos Pos, BonusType Bonus)> activationQueue,
        HashSet<GridPos> activated)
    {
        var directions = bonus == BonusType.LineHorizontal
            ? new[] { (-1, 0), (1, 0) }
            : new[] { (0, -1), (0, 1) };

        foreach (var (dx, dy) in directions)
        {
            FireDestroyer(board, pos, dx, dy, events, activationQueue, activated);
        }
    }

    private static void ActivateBomb(
        Board board,
        GridPos pos,
        List<GameEvent> events,
        Queue<(GridPos Pos, BonusType Bonus)> activationQueue,
        HashSet<GridPos> activated)
    {
        events.Add(new BombPrimed(pos));

        ForEachInBombArea(pos, cellPos =>
        {
            if (cellPos == pos)
            {
                return;
            }

            BoardResolver.ClearAndEmit(board, cellPos, events, activationQueue, activated);
        });

        events.Add(new BombExploded(pos));
    }

    private static void ForEachInBombArea(GridPos origin, Action<GridPos> action)
    {
        for (var dy = -1; dy <= 1; dy++)
        {
            for (var dx = -1; dx <= 1; dx++)
            {
                var x = origin.X + dx;
                var y = origin.Y + dy;
                if (x < 0 || x >= Board.WIDTH || y < 0 || y >= Board.HEIGHT)
                {
                    continue;
                }

                action(new GridPos(x, y));
            }
        }
    }

    private static void FireDestroyer(
        Board board,
        GridPos origin,
        int dx,
        int dy,
        List<GameEvent> events,
        Queue<(GridPos Pos, BonusType Bonus)> activationQueue,
        HashSet<GridPos> activated)
    {
        var current = origin;
        events.Add(new DestroyerSpawned(origin, dx, dy));

        var x = origin.X + dx;
        var y = origin.Y + dy;

        while (x >= 0 && x < Board.WIDTH && y >= 0 && y < Board.HEIGHT)
        {
            var next = new GridPos(x, y);
            events.Add(new DestroyerStep(current, next));
            current = next;

            BoardResolver.ClearAndEmit(board, next, events, activationQueue, activated);

            x += dx;
            y += dy;
        }

        events.Add(new DestroyerFinished(current));
    }
}

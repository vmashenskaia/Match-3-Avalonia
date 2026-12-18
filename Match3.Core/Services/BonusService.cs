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
        var (dx1, dy1, dx2, dy2) = bonus == BonusType.LineHorizontal
            ? (-1, 0, 1, 0)
            : (0, -1, 0, 1);

        events.Add(new DestroyerSpawned(pos, dx1, dy1));
        events.Add(new DestroyerSpawned(pos, dx2, dy2));

        var current1 = pos;
        var current2 = pos;
        var x1 = pos.X + dx1;
        var y1 = pos.Y + dy1;
        var x2 = pos.X + dx2;
        var y2 = pos.Y + dy2;
        var alive1 = InBounds(x1, y1);
        var alive2 = InBounds(x2, y2);

        while (alive1 || alive2)
        {
            if (alive1)
            {
                var next1 = new GridPos(x1, y1);
                events.Add(new DestroyerStep(current1, next1, dx1, dy1));
                current1 = next1;
                BoardResolver.ClearAndEmit(board, next1, events, activationQueue, activated);
                x1 += dx1;
                y1 += dy1;
                alive1 = InBounds(x1, y1);
            }

            if (alive2)
            {
                var next2 = new GridPos(x2, y2);
                events.Add(new DestroyerStep(current2, next2, dx2, dy2));
                current2 = next2;
                BoardResolver.ClearAndEmit(board, next2, events, activationQueue, activated);
                x2 += dx2;
                y2 += dy2;
                alive2 = InBounds(x2, y2);
            }
        }

        events.Add(new DestroyerFinished(current1, dx1, dy1));
        events.Add(new DestroyerFinished(current2, dx2, dy2));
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
                if (!InBounds(x, y))
                {
                    continue;
                }

                action(new GridPos(x, y));
            }
        }
    }

    private static bool InBounds(int x, int y)
        => x >= 0 && x < Board.WIDTH && y >= 0 && y < Board.HEIGHT;
}

using Match3.Core.Model;

namespace Match3.Core.Services;

public static class BonusSpawner
{
    public static Dictionary<GridPos, (BonusType Bonus, PieceType Type)> FromMatch(
        Board board,
        MatchFindResult matches,
        GridPos? lastMoved)
    {
        var pending = new Dictionary<GridPos, (BonusType Bonus, PieceType Type)>();

        foreach (var pos in matches.Intersections)
        {
            pending[pos] = (BonusType.Bomb, ResolveTypeAt(board, matches, pos));
        }

        foreach (var group in matches.Groups)
        {
            if (group.Cells.Count < 5)
            {
                continue;
            }

            var spawn = ChooseSpawn(group, lastMoved);
            if (!pending.ContainsKey(spawn))
            {
                pending[spawn] = (BonusType.Bomb, group.Type);
            }
        }

        foreach (var group in matches.Groups)
        {
            if (group.Cells.Count != 4)
            {
                continue;
            }

            var spawn = ChooseSpawn(group, lastMoved);
            if (pending.ContainsKey(spawn))
            {
                continue;
            }

            var bonus = group.IsHorizontal
                ? BonusType.LineHorizontal
                : BonusType.LineVertical;
            pending[spawn] = (bonus, group.Type);
        }

        return pending;
    }

    private static GridPos ChooseSpawn(MatchGroup group, GridPos? lastMoved)
    {
        if (lastMoved is { } moved && group.Cells.Contains(moved))
        {
            return moved;
        }

        return group.Cells[group.Cells.Count / 2];
    }

    private static PieceType ResolveTypeAt(Board board, MatchFindResult matches, GridPos pos)
    {
        foreach (var group in matches.Groups)
        {
            if (group.Cells.Contains(pos))
            {
                return group.Type;
            }
        }

        var cell = board.GetCell(pos.X, pos.Y);
        return cell?.Type ?? PieceType.Candy;
    }
}

using Match3.Core.Model;

namespace Match3.Core.Services;

public static class MatchFinder
{
    public static MatchFindResult Find(Board board)
    {
        var groups = new List<MatchGroup>();
        var horizontalPositions = new HashSet<GridPos>();
        var verticalPositions = new HashSet<GridPos>();

        for (var y = 0; y < Board.HEIGHT; y++)
        {
            CollectLineMatches(board, horizontal: true, fixedIndex: y, groups, horizontalPositions);
        }

        for (var x = 0; x < Board.WIDTH; x++)
        {
            CollectLineMatches(board, horizontal: false, fixedIndex: x, groups, verticalPositions);
        }

        if (groups.Count == 0)
        {
            return MatchFindResult.Empty;
        }

        var allMatched = new HashSet<GridPos>(horizontalPositions);
        allMatched.UnionWith(verticalPositions);

        var intersections = new HashSet<GridPos>(horizontalPositions);
        intersections.IntersectWith(verticalPositions);

        return new MatchFindResult(groups, allMatched, intersections);
    }

    private static void CollectLineMatches(
        Board board,
        bool horizontal,
        int fixedIndex,
        List<MatchGroup> groups,
        HashSet<GridPos> orientationPositions)
    {
        var length = horizontal ? Board.WIDTH : Board.HEIGHT;
        var runStart = 0;

        while (runStart < length)
        {
            var startPos = horizontal
                ? new GridPos(runStart, fixedIndex)
                : new GridPos(fixedIndex, runStart);

            var startCell = board.GetCell(startPos.X, startPos.Y);
            if (startCell is null)
            {
                runStart++;
                continue;
            }

            var type = startCell.Type;
            var runEnd = runStart + 1;

            while (runEnd < length)
            {
                var pos = horizontal
                    ? new GridPos(runEnd, fixedIndex)
                    : new GridPos(fixedIndex, runEnd);

                var cell = board.GetCell(pos.X, pos.Y);
                if (cell is null || cell.Type != type)
                {
                    break;
                }

                runEnd++;
            }

            var runLength = runEnd - runStart;
            if (runLength >= 3)
            {
                var cells = new List<GridPos>(runLength);
                for (var i = runStart; i < runEnd; i++)
                {
                    var pos = horizontal
                        ? new GridPos(i, fixedIndex)
                        : new GridPos(fixedIndex, i);
                    cells.Add(pos);
                    orientationPositions.Add(pos);
                }

                groups.Add(new MatchGroup(type, horizontal, cells));
            }

            runStart = runEnd;
        }
    }
}

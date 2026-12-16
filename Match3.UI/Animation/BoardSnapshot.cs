using System.Collections.Generic;
using Match3.Core.Model;

namespace Match3.UI.Animation;

public readonly record struct VisualCell(PieceType Type, BonusType Bonus);

public sealed class BoardSnapshot
{
    private readonly VisualCell?[,] _cells = new VisualCell?[Board.WIDTH, Board.HEIGHT];

    public static BoardSnapshot FromBoard(Board board)
    {
        var snapshot = new BoardSnapshot();
        for (var y = 0; y < Board.HEIGHT; y++)
        {
            for (var x = 0; x < Board.WIDTH; x++)
            {
                var cell = board.GetCell(x, y);
                if (cell is not null)
                {
                    snapshot._cells[x, y] = new VisualCell(cell.Type, cell.Bonus);
                }
            }
        }

        return snapshot;
    }

    public VisualCell? Get(int x, int y) => _cells[x, y];

    public VisualCell? Get(GridPos pos) => _cells[pos.X, pos.Y];

    public void Clear(GridPos pos) => _cells[pos.X, pos.Y] = null;

    public void Set(GridPos pos, PieceType type, BonusType bonus = BonusType.None)
        => _cells[pos.X, pos.Y] = new VisualCell(type, bonus);

    public void Swap(GridPos a, GridPos b)
    {
        (_cells[a.X, a.Y], _cells[b.X, b.Y]) = (_cells[b.X, b.Y], _cells[a.X, a.Y]);
    }

    public List<FallMotion> CollectGravityMotions()
    {
        var motions = new List<FallMotion>();

        for (var x = 0; x < Board.WIDTH; x++)
        {
            var writeY = Board.HEIGHT - 1;

            for (var readY = Board.HEIGHT - 1; readY >= 0; readY--)
            {
                var cell = _cells[x, readY];
                if (cell is null)
                {
                    continue;
                }

                if (readY != writeY)
                {
                    motions.Add(new FallMotion(
                        new GridPos(x, readY),
                        new GridPos(x, writeY),
                        cell.Value.Type,
                        cell.Value.Bonus));
                }

                writeY--;
            }
        }

        return motions;
    }
}

using Match3.Core.Model;

namespace Match3.Core.Services;

public static class SwapService
{
    public static bool AreNeighbors(GridPos a, GridPos b)
    {
        var dx = Math.Abs(a.X - b.X);
        var dy = Math.Abs(a.Y - b.Y);
        return dx + dy == 1;
    }

    public static void Swap(Board board, GridPos a, GridPos b)
    {
        var cellA = board.GetCell(a.X, a.Y)
                    ?? throw new InvalidOperationException($"Cannot swap empty cell at ({a.X},{a.Y}).");
        var cellB = board.GetCell(b.X, b.Y)
                    ?? throw new InvalidOperationException($"Cannot swap empty cell at ({b.X},{b.Y}).");

        board.SetCell(a.X, a.Y, cellB);
        board.SetCell(b.X, b.Y, cellA);
    }
}

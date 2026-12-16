namespace Match3.Core.Model;

public sealed class Board
{
    public const int WIDTH = 8;
    public const int HEIGHT = 8;

    private readonly Cell?[,] _cells;

    public Board()
    {
        _cells = new Cell?[WIDTH, HEIGHT];
    }

    public Cell? GetCell(int x, int y)
    {
        EnsureInBounds(x, y);
        return _cells[x, y];
    }

    public void SetCell(int x, int y, Cell cell)
    {
        EnsureInBounds(x, y);
        ArgumentNullException.ThrowIfNull(cell);
        _cells[x, y] = cell;
    }

    public void ClearCell(int x, int y)
    {
        EnsureInBounds(x, y);
        _cells[x, y] = null;
    }

    public bool IsEmpty(int x, int y)
    {
        EnsureInBounds(x, y);
        return _cells[x, y] is null;
    }

    private static void EnsureInBounds(int x, int y)
    {
        if (x < 0 || x >= WIDTH || y < 0 || y >= HEIGHT)
        {
            throw new ArgumentOutOfRangeException($"Coordinates ({x},{y}) are outside the {WIDTH}x{HEIGHT} board.");
        }
    }
}

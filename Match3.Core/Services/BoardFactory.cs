using Match3.Core.Config;
using Match3.Core.Model;

namespace Match3.Core.Services;

public static class BoardFactory
{
    private static readonly PieceType[] ALL_TYPES = Enum.GetValues<PieceType>();

    public static PieceType RandomPieceType(Random rng)
        => ALL_TYPES[rng.Next(ALL_TYPES.Length)];

    public static Board CreateRandom(Random? rng = null)
    {
        rng ??= Random.Shared;
        var board = new Board();

        for (var y = 0; y < Board.HEIGHT; y++)
        {
            for (var x = 0; x < Board.WIDTH; x++)
            {
                board.SetCell(x, y, new Cell(RandomPieceType(rng)));
            }
        }

        return board;
    }

    public static Board CreatePlayable(Random? rng = null)
    {
        rng ??= Random.Shared;
        var board = CreateRandom(rng);
        // Clear opening matches without leaving Line/Bomb on a fresh board.
        BoardResolver.ResolveFully(board, lastMoved: null, rng, createBonuses: false);
        ApplyStartingBonuses(board, rng);
        return board;
    }

    private static void ApplyStartingBonuses(Board board, Random rng)
    {
        var cfg = GameConfig.Current;
        var used = new HashSet<GridPos>();

        if (cfg.StartWithBomb)
        {
            PlaceStartingBonus(board, rng, BonusType.Bomb, used);
        }

        if (cfg.StartWithLine)
        {
            var line = cfg.StartLineHorizontal
                ? BonusType.LineHorizontal
                : BonusType.LineVertical;
            PlaceStartingBonus(board, rng, line, used);
        }
    }

    private static void PlaceStartingBonus(
        Board board,
        Random rng,
        BonusType bonus,
        HashSet<GridPos> used)
    {
        // Enough tries for an 8×8; skip cells already holding a starting bonus.
        for (var attempt = 0; attempt < Board.WIDTH * Board.HEIGHT * 2; attempt++)
        {
            var x = rng.Next(Board.WIDTH);
            var y = rng.Next(Board.HEIGHT);
            var pos = new GridPos(x, y);
            if (used.Contains(pos))
            {
                continue;
            }

            var cell = board.GetCell(x, y);
            if (cell is null)
            {
                continue;
            }

            board.SetCell(x, y, new Cell(cell.Type, bonus));
            used.Add(pos);
            return;
        }
    }
}

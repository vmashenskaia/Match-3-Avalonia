using Match3.Core.Model;

namespace Match3.UI.Animation;

public static class BoardLayout
{
    public const double BOARD_PIXEL_SIZE = 480;
    public const int SPAWN_POCKET_CELLS = 3;

    public static readonly double CELL_PIXEL_SIZE = BOARD_PIXEL_SIZE / Board.WIDTH;

    public static readonly double SPAWN_POCKET_HEIGHT = CELL_PIXEL_SIZE * SPAWN_POCKET_CELLS;

    public static double BOARD_ORIGIN_Y => SPAWN_POCKET_HEIGHT;

    public static (double X, double Y) CellCenterLocal(GridPos pos)
        => (
            pos.X * CELL_PIXEL_SIZE + CELL_PIXEL_SIZE / 2,
            pos.Y * CELL_PIXEL_SIZE + CELL_PIXEL_SIZE / 2);

    public static (double X, double Y) CellCenterOnFxLayer(GridPos pos)
    {
        var (x, y) = CellCenterLocal(pos);
        return (x, BOARD_ORIGIN_Y + y);
    }
}

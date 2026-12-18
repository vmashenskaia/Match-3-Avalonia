using System.Collections.Generic;
using System.Threading.Tasks;
using Match3.Core.Model;

namespace Match3.UI.Animation;

public interface IBoardAnimationHost
{
    Task AnimateSwapAsync(GridPos a, GridPos b, PieceType typeA, PieceType typeB);

    Task AnimateFallsAsync(IReadOnlyList<FallMotion> motions, int durationMs);

    Task AnimateBombPrimeAsync(GridPos origin, IReadOnlyList<GridPos> blastCells);

    void ShowDestroyerAt(GridPos pos, int dx, int dy);

    void ClearDestroyer(int dx, int dy);

    void ClearDestroyer();
}

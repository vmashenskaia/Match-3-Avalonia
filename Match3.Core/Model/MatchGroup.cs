namespace Match3.Core.Model;

public sealed class MatchGroup
{
    public PieceType Type { get; }
    public bool IsHorizontal { get; }
    public IReadOnlyList<GridPos> Cells { get; }

    public MatchGroup(PieceType type, bool isHorizontal, IReadOnlyList<GridPos> cells)
    {
        Type = type;
        IsHorizontal = isHorizontal;
        Cells = cells;
    }
}

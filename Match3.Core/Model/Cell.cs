namespace Match3.Core.Model;

public sealed class Cell
{
    public PieceType Type { get; }
    public BonusType Bonus { get; }

    public Cell(PieceType type, BonusType bonus = BonusType.None)
    {
        Type = type;
        Bonus = bonus;
    }
}

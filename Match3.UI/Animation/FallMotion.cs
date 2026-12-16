using Match3.Core.Model;

namespace Match3.UI.Animation;

public readonly record struct FallMotion(GridPos From, GridPos To, PieceType Type, BonusType Bonus);

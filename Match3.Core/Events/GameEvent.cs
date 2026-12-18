using Match3.Core.Model;

namespace Match3.Core.Events;

public abstract record GameEvent;

public sealed record CellsMatched(IReadOnlyList<GridPos> Cells) : GameEvent;

public sealed record CellCleared(GridPos Pos) : GameEvent;

public sealed record CellFell(GridPos From, GridPos To) : GameEvent;

public sealed record CellSpawned(GridPos Pos, PieceType Type) : GameEvent;

public sealed record PiecesSwapped(GridPos A, GridPos B) : GameEvent;

public sealed record SwapReverted(GridPos A, GridPos B) : GameEvent;

public sealed record ScoreChanged(int Score) : GameEvent;

public sealed record TimeChanged(int RemainingSeconds) : GameEvent;

public sealed record GameOver(int FinalScore) : GameEvent;

public sealed record LineCreated(GridPos Pos, BonusType Bonus, PieceType Type) : GameEvent;

public sealed record BombCreated(GridPos Pos, PieceType Type) : GameEvent;

public sealed record BonusActivated(GridPos Pos, BonusType Bonus) : GameEvent;

public sealed record DestroyerSpawned(GridPos Pos, int Dx, int Dy) : GameEvent;

public sealed record DestroyerStep(GridPos From, GridPos To, int Dx, int Dy) : GameEvent;

public sealed record DestroyerFinished(GridPos Pos, int Dx, int Dy) : GameEvent;

public sealed record BombPrimed(GridPos Pos) : GameEvent;

public sealed record BombExploded(GridPos Pos) : GameEvent;

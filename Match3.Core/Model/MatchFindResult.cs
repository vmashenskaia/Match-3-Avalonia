namespace Match3.Core.Model;

public sealed class MatchFindResult
{
    public IReadOnlyList<MatchGroup> Groups { get; }
    public IReadOnlySet<GridPos> AllMatchedCells { get; }
    public IReadOnlySet<GridPos> Intersections { get; }

    public MatchFindResult(
        IReadOnlyList<MatchGroup> groups,
        IReadOnlySet<GridPos> allMatchedCells,
        IReadOnlySet<GridPos> intersections)
    {
        Groups = groups;
        AllMatchedCells = allMatchedCells;
        Intersections = intersections;
    }

    public bool HasMatches => AllMatchedCells.Count > 0;

    public static MatchFindResult Empty { get; } = new(
        Array.Empty<MatchGroup>(),
        new HashSet<GridPos>(),
        new HashSet<GridPos>());
}

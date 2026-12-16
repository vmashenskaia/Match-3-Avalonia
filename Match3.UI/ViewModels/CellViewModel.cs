using CommunityToolkit.Mvvm.ComponentModel;
using Match3.Core.Model;

namespace Match3.UI.ViewModels;

public partial class CellViewModel : ViewModelBase
{
    public int X { get; }
    public int Y { get; }
    public bool IsEmpty { get; }
    public PieceType Type { get; }
    public BonusType Bonus { get; }

    [ObservableProperty]
    private bool _isSelected;

    public CellViewModel(int x, int y, PieceType type, BonusType bonus = BonusType.None)
    {
        X = x;
        Y = y;
        IsEmpty = false;
        Type = type;
        Bonus = bonus;
    }

    public static CellViewModel Empty(int x, int y) => new(x, y, empty: true);

    private CellViewModel(int x, int y, bool empty)
    {
        X = x;
        Y = y;
        IsEmpty = empty;
        Type = default;
        Bonus = BonusType.None;
    }
}

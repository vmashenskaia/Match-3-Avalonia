using System;
using CommunityToolkit.Mvvm.Input;

namespace Match3.UI.ViewModels;

public partial class GameOverViewModel : ViewModelBase
{
    private readonly Action _onOk;

    public int FinalScore { get; }

    public GameOverViewModel(int finalScore, Action onOk)
    {
        FinalScore = finalScore;
        _onOk = onOk;
    }

    [RelayCommand]
    private void Ok()
    {
        _onOk();
    }
}

using System;
using CommunityToolkit.Mvvm.Input;

namespace Match3.UI.ViewModels;

public partial class MenuViewModel : ViewModelBase
{
    private readonly Action _onPlay;

    public MenuViewModel(Action onPlay)
    {
        _onPlay = onPlay;
    }

    [RelayCommand]
    private void Play()
    {
        _onPlay();
    }
}

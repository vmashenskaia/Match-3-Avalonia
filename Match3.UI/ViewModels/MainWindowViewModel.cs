using CommunityToolkit.Mvvm.ComponentModel;

namespace Match3.UI.ViewModels;

public partial class MainWindowViewModel : ViewModelBase
{
    [ObservableProperty]
    private ViewModelBase? _currentViewModel;

    public MainWindowViewModel()
    {
        ShowMenu();
    }

    private void ShowMenu()
    {
        CurrentViewModel = new MenuViewModel(ShowGame);
    }

    private void ShowGame()
    {
        CurrentViewModel = new GameViewModel(ShowGameOver);
    }

    private void ShowGameOver(int finalScore)
    {
        CurrentViewModel = new GameOverViewModel(finalScore, ShowMenu);
    }
}

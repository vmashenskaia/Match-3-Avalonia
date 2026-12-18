using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Threading.Tasks;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Match3.Core.Config;
using Match3.Core.Game;
using Match3.Core.Events;
using Match3.Core.Model;
using Match3.UI.Animation;

namespace Match3.UI.ViewModels;

public partial class GameViewModel : ViewModelBase
{
    private readonly GameController _controller;
    private readonly Action<int> _onGameOver;
    private readonly DispatcherTimer _timer;
    private bool _gameOverRaised;
    private bool _useVisualBoard;
    private bool _pendingGameOver;
    private int _pendingGameOverScore;
    private BoardSnapshot? _visual;

    public ObservableCollection<CellViewModel> Cells { get; } = new();

    public IBoardAnimationHost? AnimationHost { get; set; }

    [ObservableProperty]
    private int _score;

    [ObservableProperty]
    private int _remainingSeconds = GameConfig.Current.InitialSeconds;

    [ObservableProperty]
    private bool _isInputLocked;

    [ObservableProperty]
    private int _boardRevision;

    public GameViewModel(Action<int> onGameOver)
    {
        _onGameOver = onGameOver;
        _controller = new GameController();
        Score = _controller.Data.Score;
        RemainingSeconds = _controller.Data.RemainingSeconds;
        PopulateFromController();

        _timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
        _timer.Tick += OnTimerTick;
        _timer.Start();
    }

    [RelayCommand]
    private async Task SelectCell(CellViewModel? cell)
    {
        if (cell is null || cell.IsEmpty || IsInputLocked || _controller.Data.Phase != GamePhase.Playing)
        {
            return;
        }

        _visual = BoardSnapshot.FromBoard(_controller.Board);
        var events = _controller.TrySelect(cell.X, cell.Y);

        if (events.Count == 0)
        {
            SyncFromController();
            return;
        }

        IsInputLocked = true;
        _useVisualBoard = true;
        try
        {
            PopulateFromVisual(_visual);
            SyncSelectionDuringVisual();
            BoardRevision++;

            await AnimationPlayer.PlayAsync(
                _visual,
                events,
                OnVisualChanged,
                AnimationHost);

            ApplyHudFromEvents(events);
        }
        finally
        {
            AnimationHost?.ClearDestroyer();
            _useVisualBoard = false;
            _visual = null;
            SyncFromController();
            IsInputLocked = _controller.Data.Phase != GamePhase.Playing;
            FlushPendingGameOver();
        }
    }

    private void OnVisualChanged()
    {
        if (_visual is null || !_useVisualBoard)
        {
            return;
        }

        PopulateFromVisual(_visual);
        SyncSelectionDuringVisual();
        BoardRevision++;
    }

    private void ApplyHudFromEvents(IReadOnlyList<GameEvent> events)
    {
        foreach (var gameEvent in events)
        {
            switch (gameEvent)
            {
                case ScoreChanged score:
                    Score = score.Score;
                    break;
                case TimeChanged time:
                    RemainingSeconds = time.RemainingSeconds;
                    break;
                case GameOver gameOver:
                    QueueOrHandleGameOver(gameOver.FinalScore);
                    break;
            }
        }
    }

    private void OnTimerTick(object? sender, EventArgs e)
    {
        if (_controller.Data.Phase != GamePhase.Playing)
        {
            return;
        }

        var events = _controller.TickSecond();
        foreach (var gameEvent in events)
        {
            switch (gameEvent)
            {
                case TimeChanged time:
                    RemainingSeconds = time.RemainingSeconds;
                    break;
                case GameOver gameOver:
                    QueueOrHandleGameOver(gameOver.FinalScore);
                    break;
            }
        }
    }

    private void QueueOrHandleGameOver(int finalScore)
    {
        Score = finalScore;
        RemainingSeconds = 0;

        if (IsInputLocked)
        {
            _pendingGameOver = true;
            _pendingGameOverScore = finalScore;
            return;
        }

        HandleGameOver(finalScore);
    }

    private void FlushPendingGameOver()
    {
        if (!_pendingGameOver)
        {
            return;
        }

        _pendingGameOver = false;
        HandleGameOver(_pendingGameOverScore);
    }

    private void HandleGameOver(int finalScore)
    {
        if (_gameOverRaised)
        {
            return;
        }

        _gameOverRaised = true;
        _timer.Stop();
        IsInputLocked = true;
        Score = finalScore;
        RemainingSeconds = 0;
        _onGameOver(finalScore);
    }

    private void SyncFromController()
    {
        Score = _controller.Data.Score;
        RemainingSeconds = _controller.Data.RemainingSeconds;
        PopulateFromController();
        SyncSelectionFromController();
        BoardRevision++;
    }

    private void PopulateFromController()
    {
        PopulateCells((x, y) =>
        {
            var cell = _controller.Board.GetCell(x, y)
                       ?? throw new InvalidOperationException($"Expected occupied cell at ({x},{y}).");
            return new CellViewModel(x, y, cell.Type, cell.Bonus);
        });
    }

    private void PopulateFromVisual(BoardSnapshot visual)
    {
        PopulateCells((x, y) =>
        {
            var cell = visual.Get(x, y);
            return cell is null
                ? CellViewModel.Empty(x, y)
                : new CellViewModel(x, y, cell.Value.Type, cell.Value.Bonus);
        });
    }

    private void PopulateCells(Func<int, int, CellViewModel> factory)
    {
        Cells.Clear();
        for (var y = 0; y < Board.HEIGHT; y++)
        {
            for (var x = 0; x < Board.WIDTH; x++)
            {
                Cells.Add(factory(x, y));
            }
        }
    }

    private void SyncSelectionFromController()
    {
        foreach (var cell in Cells)
        {
            cell.IsSelected = _controller.Selected is { } pos && pos.X == cell.X && pos.Y == cell.Y;
        }
    }

    private void SyncSelectionDuringVisual()
    {
        foreach (var cell in Cells)
        {
            cell.IsSelected = false;
        }
    }
}

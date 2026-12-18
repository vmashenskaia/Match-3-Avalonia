using System.ComponentModel;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Shapes;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using Avalonia.Threading;
using Match3.Core.Config;
using Match3.Core.Model;
using Match3.UI.Animation;
using Match3.UI.ViewModels;

namespace Match3.UI.Views;

public partial class GameView : UserControl, IBoardAnimationHost
{
    private const double PIECE_SIZE = 44;
    private const double BONUS_OVERLAY_SIZE = 54;
    private const int FRAME_DELAY_MS = 16;
    private const double DESTROYER_SIZE = 28;
    private const double DESTROYER_TRAIL_SIZE = 18;

    private static readonly IBrush CELL_BACKGROUND = new SolidColorBrush(Color.Parse("#1B2631"));
    private static readonly IBrush DEFAULT_BORDER = new SolidColorBrush(Color.Parse("#34495E"));
    private static readonly IBrush DESTROYER_BRUSH = new SolidColorBrush(Color.Parse("#FFFFFF"));
    private static readonly IBrush DESTROYER_TRAIL_BRUSH = new SolidColorBrush(Color.Parse("#80FFD60A"));
    private static readonly IBrush LINE_BONUS_BRUSH = new SolidColorBrush(Color.Parse("#FFD60A"));
    private static readonly Dictionary<PieceType, Bitmap> PIECE_IMAGES = LoadPieceImages();
    private static readonly Bitmap LINE_OVERLAY_IMAGE =
        LoadBitmap("avares://Match3.UI/Assets/Bonuses/overlay-line.png");
    private static readonly Bitmap BOMB_OVERLAY_IMAGE =
        LoadBitmap("avares://Match3.UI/Assets/Bonuses/overlay-bomb.png");

    private readonly Border[,] _cellBorders = new Border[Board.WIDTH, Board.HEIGHT];
    private readonly (bool Empty, PieceType Type, BonusType Bonus)[,] _visualState =
        new (bool, PieceType, BonusType)[Board.WIDTH, Board.HEIGHT];

    private GameViewModel? _subscribedVm;
    private readonly Dictionary<(int Dx, int Dy), (Ellipse Marker, Ellipse Trail)> _destroyers = new();
    private ScaleTransform? _pulseTransform;
    private DispatcherTimer? _pulseTimer;
    private bool _pulseGrowing = true;
    private bool _gridReady;
    private GridPos? _pulsingPos;

    public GameView()
    {
        InitializeComponent();
        DataContextChanged += OnDataContextChanged;
    }

    private void OnDataContextChanged(object? sender, EventArgs e)
    {
        if (_subscribedVm is not null)
        {
            _subscribedVm.PropertyChanged -= OnViewModelPropertyChanged;
            _subscribedVm.AnimationHost = null;
            _subscribedVm = null;
        }

        if (DataContext is GameViewModel vm)
        {
            _subscribedVm = vm;
            _subscribedVm.PropertyChanged += OnViewModelPropertyChanged;
            _subscribedVm.AnimationHost = this;
        }

        SyncBoard(forceRebuildContent: true);
        ClearDestroyer();
    }

    private void OnViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(GameViewModel.BoardRevision))
        {
            SyncBoard(forceRebuildContent: false);
        }
    }

    private void SyncBoard(bool forceRebuildContent)
    {
        if (DataContext is not GameViewModel game)
        {
            TearDownGrid();
            return;
        }

        if (!_gridReady)
        {
            BuildGridScaffold();
        }

        Border? selectedBorder = null;
        GridPos? selectedPos = null;

        foreach (var cell in game.Cells)
        {
            var border = _cellBorders[cell.X, cell.Y];
            border.Tag = cell;

            var state = (cell.IsEmpty, cell.Type, cell.Bonus);
            if (forceRebuildContent || _visualState[cell.X, cell.Y] != state)
            {
                _visualState[cell.X, cell.Y] = state;
                border.Child = BuildCellContent(cell);
            }

            var selected = cell.IsSelected;
            border.BorderBrush = selected ? Brushes.White : DEFAULT_BORDER;
            border.BorderThickness = new Thickness(selected ? 3 : 1);
            border.RenderTransform = null;

            if (selected)
            {
                selectedBorder = border;
                selectedPos = new GridPos(cell.X, cell.Y);
            }
        }

        SyncSelectionPulse(selectedBorder, selectedPos);
    }

    private void BuildGridScaffold()
    {
        StopPulse();
        BoardGrid.Children.Clear();

        for (var y = 0; y < Board.HEIGHT; y++)
        {
            for (var x = 0; x < Board.WIDTH; x++)
            {
                var border = new Border
                {
                    Margin = new Thickness(2),
                    Background = CELL_BACKGROUND,
                    BorderBrush = DEFAULT_BORDER,
                    BorderThickness = new Thickness(1),
                    RenderTransformOrigin = new RelativePoint(0.5, 0.5, RelativeUnit.Relative)
                };
                border.PointerPressed += OnCellPointerPressed;
                _cellBorders[x, y] = border;
                _visualState[x, y] = (true, default, BonusType.None);
                BoardGrid.Children.Add(border);
            }
        }

        _gridReady = true;
    }

    private void TearDownGrid()
    {
        StopPulse();
        BoardGrid.Children.Clear();
        _gridReady = false;
        _pulsingPos = null;
    }

    private static Grid BuildCellContent(CellViewModel cell)
    {
        var content = new Grid { IsHitTestVisible = false };
        if (cell.IsEmpty)
        {
            return content;
        }

        content.Children.Add(new Image
        {
            Width = PIECE_SIZE,
            Height = PIECE_SIZE,
            HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Center,
            VerticalAlignment = Avalonia.Layout.VerticalAlignment.Center,
            Stretch = Stretch.Uniform,
            Source = PIECE_IMAGES[cell.Type],
            IsHitTestVisible = false
        });

        if (cell.Bonus is BonusType.LineHorizontal or BonusType.LineVertical)
        {
            var lineOverlay = new Image
            {
                Width = BONUS_OVERLAY_SIZE,
                Height = BONUS_OVERLAY_SIZE,
                Stretch = Stretch.Uniform,
                Source = LINE_OVERLAY_IMAGE,
                HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Center,
                VerticalAlignment = Avalonia.Layout.VerticalAlignment.Center,
                IsHitTestVisible = false,
                RenderTransformOrigin = new RelativePoint(0.5, 0.5, RelativeUnit.Relative),
                // overlay-line.png is horizontal; rotate for vertical Line.
                RenderTransform = new RotateTransform(cell.Bonus == BonusType.LineHorizontal ? 0 : 90)
            };
            content.Children.Add(lineOverlay);
        }
        else if (cell.Bonus == BonusType.Bomb)
        {
            content.Children.Add(new Image
            {
                Width = BONUS_OVERLAY_SIZE,
                Height = BONUS_OVERLAY_SIZE,
                Stretch = Stretch.Uniform,
                Source = BOMB_OVERLAY_IMAGE,
                HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Center,
                VerticalAlignment = Avalonia.Layout.VerticalAlignment.Center,
                IsHitTestVisible = false
            });
        }

        return content;
    }

    private void SyncSelectionPulse(Border? selectedBorder, GridPos? selectedPos)
    {
        if (selectedPos is null || selectedBorder is null)
        {
            StopPulse();
            _pulsingPos = null;
            return;
        }

        if (_pulsingPos == selectedPos && _pulseTimer is not null)
        {
            selectedBorder.RenderTransform = _pulseTransform;
            return;
        }

        StopPulse();
        _pulsingPos = selectedPos;
        _pulseTransform = new ScaleTransform(1, 1);
        selectedBorder.RenderTransform = _pulseTransform;
        StartPulse();
    }

    private void StartPulse()
    {
        _pulseGrowing = true;
        _pulseTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(40) };
        _pulseTimer.Tick += OnPulseTick;
        _pulseTimer.Start();
    }

    private void OnPulseTick(object? sender, EventArgs e)
    {
        if (_pulseTransform is null)
        {
            return;
        }

        var step = 0.008;
        var next = _pulseTransform.ScaleX + (_pulseGrowing ? step : -step);
        if (next >= 1.08)
        {
            next = 1.08;
            _pulseGrowing = false;
        }
        else if (next <= 1.0)
        {
            next = 1.0;
            _pulseGrowing = true;
        }

        _pulseTransform.ScaleX = next;
        _pulseTransform.ScaleY = next;
    }

    private void StopPulse()
    {
        if (_pulseTimer is not null)
        {
            _pulseTimer.Stop();
            _pulseTimer.Tick -= OnPulseTick;
            _pulseTimer = null;
        }

        _pulseTransform = null;
    }

    public async Task AnimateSwapAsync(GridPos a, GridPos b, PieceType typeA, PieceType typeB)
    {
        var anim = GameConfig.Current.Animation;
        if (FxLayer is null)
        {
            await Task.Delay(anim.SwapFrames * anim.SwapFrameDelayMs);
            return;
        }

        var startA = CellCenter(a);
        var startB = CellCenter(b);

        var imageA = CreateOverlayPiece(typeA);
        var imageB = CreateOverlayPiece(typeB);
        FxLayer.Children.Add(imageA);
        FxLayer.Children.Add(imageB);

        PlaceOverlay(imageA, startA);
        PlaceOverlay(imageB, startB);

        for (var frame = 1; frame <= anim.SwapFrames; frame++)
        {
            var t = frame / (double)anim.SwapFrames;
            PlaceOverlay(imageA, Lerp(startA, startB, t));
            PlaceOverlay(imageB, Lerp(startB, startA, t));
            await Task.Delay(anim.SwapFrameDelayMs);
        }

        FxLayer.Children.Remove(imageA);
        FxLayer.Children.Remove(imageB);
    }

    public async Task AnimateBombPrimeAsync(GridPos origin, IReadOnlyList<GridPos> blastCells)
    {
        var primeMs = GameConfig.Current.BombPrimeDelayMs;
        if (FxLayer is null)
        {
            await Task.Delay(primeMs);
            return;
        }

        var flames = new List<Border>();
        var originFlame = CreateFireCell(origin, emphasize: true);
        FxLayer.Children.Add(originFlame);
        flames.Add(originFlame);

        await Task.Delay(primeMs);

        foreach (var pos in blastCells)
        {
            if (pos == origin)
            {
                continue;
            }

            var flame = CreateFireCell(pos, emphasize: false);
            FxLayer.Children.Add(flame);
            flames.Add(flame);
        }

        _ = RemoveFlamesAfterAsync(flames, GameConfig.Current.Animation.BombWaveTailDelayMs);
    }

    private async Task RemoveFlamesAfterAsync(List<Border> flames, int delayMs)
    {
        await Task.Delay(delayMs);
        if (FxLayer is null)
        {
            return;
        }

        foreach (var flame in flames)
        {
            FxLayer.Children.Remove(flame);
        }
    }

    private Border CreateFireCell(GridPos pos, bool emphasize)
    {
        var size = emphasize ? BoardLayout.CELL_PIXEL_SIZE * 0.92 : BoardLayout.CELL_PIXEL_SIZE * 0.88;
        var flame = new Border
        {
            Width = size,
            Height = size,
            CornerRadius = new CornerRadius(8),
            Background = emphasize
                ? new SolidColorBrush(Color.Parse("#E6FF4500"))
                : new SolidColorBrush(Color.Parse("#CCFF8C00")),
            BorderBrush = new SolidColorBrush(Color.Parse("#FFFFEE58")),
            BorderThickness = new Thickness(emphasize ? 3 : 2),
            IsHitTestVisible = false,
            Opacity = emphasize ? 0.95 : 0.85
        };

        var center = CellCenter(pos);
        Canvas.SetLeft(flame, center.X - size / 2);
        Canvas.SetTop(flame, center.Y - size / 2);
        return flame;
    }

    public async Task AnimateFallsAsync(IReadOnlyList<FallMotion> motions, int durationMs)
    {
        if (FxLayer is null || motions.Count == 0)
        {
            await Task.Delay(durationMs);
            return;
        }

        var overlays = new List<(Image Image, Point From, Point To)>(motions.Count);
        foreach (var motion in motions)
        {
            var image = CreateOverlayPiece(motion.Type);
            FxLayer.Children.Add(image);
            var from = CellCenter(motion.From);
            var to = CellCenter(motion.To);
            PlaceOverlay(image, from);
            overlays.Add((image, from, to));
        }

        var frames = Math.Max(12, durationMs / FRAME_DELAY_MS);
        for (var frame = 1; frame <= frames; frame++)
        {
            var t = EaseOutCubic(frame / (double)frames);
            foreach (var (image, from, to) in overlays)
            {
                PlaceOverlay(image, Lerp(from, to, t));
            }

            await Task.Delay(FRAME_DELAY_MS);
        }

        foreach (var (image, _, _) in overlays)
        {
            FxLayer.Children.Remove(image);
        }
    }

    private static double EaseOutCubic(double t)
    {
        var inv = 1.0 - t;
        return 1.0 - inv * inv * inv;
    }

    private static Image CreateOverlayPiece(PieceType type)
    {
        return new Image
        {
            Width = PIECE_SIZE,
            Height = PIECE_SIZE,
            Stretch = Stretch.Uniform,
            Source = PIECE_IMAGES[type],
            IsHitTestVisible = false
        };
    }

    private static void PlaceOverlay(Image image, Point center)
    {
        Canvas.SetLeft(image, center.X - PIECE_SIZE / 2);
        Canvas.SetTop(image, center.Y - PIECE_SIZE / 2);
    }

    private static Point CellCenter(GridPos pos)
    {
        var (x, y) = BoardLayout.CellCenterOnFxLayer(pos);
        return new Point(x, y);
    }

    private static Point Lerp(Point from, Point to, double t)
        => new(from.X + (to.X - from.X) * t, from.Y + (to.Y - from.Y) * t);

    public void ShowDestroyerAt(GridPos pos, int dx, int dy)
    {
        if (FxLayer is null)
        {
            return;
        }

        var key = (dx, dy);
        if (!_destroyers.TryGetValue(key, out var pair))
        {
            var marker = new Ellipse
            {
                IsHitTestVisible = false,
                Width = DESTROYER_SIZE,
                Height = DESTROYER_SIZE,
                Fill = DESTROYER_BRUSH,
                Stroke = LINE_BONUS_BRUSH,
                StrokeThickness = 2
            };
            var trail = new Ellipse
            {
                IsHitTestVisible = false,
                Width = DESTROYER_TRAIL_SIZE,
                Height = DESTROYER_TRAIL_SIZE,
                Fill = DESTROYER_TRAIL_BRUSH
            };
            pair = (marker, trail);
            _destroyers[key] = pair;
            FxLayer.Children.Insert(0, trail);
            FxLayer.Children.Add(marker);
        }

        var (x, y) = BoardLayout.CellCenterOnFxLayer(pos);
        Canvas.SetLeft(pair.Marker, x - DESTROYER_SIZE / 2);
        Canvas.SetTop(pair.Marker, y - DESTROYER_SIZE / 2);
        Canvas.SetLeft(pair.Trail, x - DESTROYER_TRAIL_SIZE / 2);
        Canvas.SetTop(pair.Trail, y - DESTROYER_TRAIL_SIZE / 2);
    }

    public void ClearDestroyer(int dx, int dy)
    {
        var key = (dx, dy);
        if (!_destroyers.Remove(key, out var pair))
        {
            return;
        }

        FxLayer?.Children.Remove(pair.Marker);
        FxLayer?.Children.Remove(pair.Trail);
    }

    public void ClearDestroyer()
    {
        foreach (var pair in _destroyers.Values)
        {
            FxLayer?.Children.Remove(pair.Marker);
            FxLayer?.Children.Remove(pair.Trail);
        }

        _destroyers.Clear();
    }

    private void OnCellPointerPressed(object? sender, PointerPressedEventArgs e)
    {
        if (DataContext is not GameViewModel game || game.IsInputLocked)
        {
            return;
        }

        if (sender is not Border border || border.Tag is not CellViewModel cell || cell.IsEmpty)
        {
            return;
        }

        game.SelectCellCommand.Execute(cell);
        e.Handled = true;
    }

    private static Dictionary<PieceType, Bitmap> LoadPieceImages()
    {
        return new Dictionary<PieceType, Bitmap>
        {
            [PieceType.Candy] = LoadBitmap("avares://Match3.UI/Assets/Pieces/piece-candy.png"),
            [PieceType.Truffle] = LoadBitmap("avares://Match3.UI/Assets/Pieces/piece-truffle.png"),
            [PieceType.Cupcake] = LoadBitmap("avares://Match3.UI/Assets/Pieces/piece-cupcake.png"),
            [PieceType.Donut] = LoadBitmap("avares://Match3.UI/Assets/Pieces/piece-donut.png"),
            [PieceType.Macaron] = LoadBitmap("avares://Match3.UI/Assets/Pieces/piece-macaron.png"),
        };
    }

    private static Bitmap LoadBitmap(string uri)
    {
        using var stream = AssetLoader.Open(new Uri(uri));
        return new Bitmap(stream);
    }
}

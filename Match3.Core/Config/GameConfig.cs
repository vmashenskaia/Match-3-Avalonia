namespace Match3.Core.Config;

/// <summary>
/// Tunable game rules and presentation timings. Defaults match the TZ;
/// UI may replace <see cref="Current"/> from gameconfig.json at startup.
/// </summary>
public sealed class GameConfig
{
    public static GameConfig Current { get; set; } = CreateDefault();

    public int InitialSeconds { get; set; } = 60;
    public int ScorePerCell { get; set; } = 10;
    public int BombPrimeDelayMs { get; set; } = 250;
    public int MaxCascadeIterations { get; set; } = 500;

    /// <summary>Place one Bomb on a random cell after the opening board is stable.</summary>
    public bool StartWithBomb { get; set; }

    /// <summary>Place one Line on a different random cell (see <see cref="StartLineHorizontal"/>).</summary>
    public bool StartWithLine { get; set; }

    /// <summary>When <see cref="StartWithLine"/> is true: horizontal vs vertical Line.</summary>
    public bool StartLineHorizontal { get; set; } = true;

    public AnimationConfig Animation { get; set; } = new();

    public static GameConfig CreateDefault() => new();
}

public sealed class AnimationConfig
{
    public int SwapDelayMs { get; set; } = 180;
    public int ClearDelayMs { get; set; } = 120;
    public int FallBaseDelayMs { get; set; } = 160;
    public int FallPerCellMs { get; set; } = 80;
    public int FallMinMs { get; set; } = 220;
    public int FallMaxMs { get; set; } = 400;
    public int SpawnMinMs { get; set; } = 240;
    public int SettlePauseMs { get; set; } = 150;
    public int DestroyerStepDelayMs { get; set; } = 70;
    public int WaveTailDelayMs { get; set; } = 100;
    public int SwapFrames { get; set; } = 12;
    public int SwapFrameDelayMs { get; set; } = 15;
    public int BombWaveStepDelayMs { get; set; } = 45;
    public int BombWaveTailDelayMs { get; set; } = 80;
}

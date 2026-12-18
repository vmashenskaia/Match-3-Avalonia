using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Match3.Core.Config;
using Match3.Core.Events;
using Match3.Core.Model;

namespace Match3.UI.Animation;

public sealed class AnimationPlayer
{
    public static async Task PlayAsync(
        BoardSnapshot visual,
        IReadOnlyList<GameEvent> events,
        Action onVisualChanged,
        IBoardAnimationHost? host = null)
    {
        if (events.Count == 0)
        {
            return;
        }

        var anim = GameConfig.Current.Animation;
        var i = 0;
        while (i < events.Count)
        {
            switch (events[i])
            {
                case PiecesSwapped swapped:
                    {
                        await PlaySwapAsync(visual, swapped.A, swapped.B, onVisualChanged, host, anim);
                        i++;
                        break;
                    }

                case SwapReverted reverted:
                    {
                        await PlaySwapAsync(visual, reverted.A, reverted.B, onVisualChanged, host, anim);
                        return;
                    }

                case CellsMatched:
                    {
                        i++;
                        var clearedAny = false;
                        while (i < events.Count && events[i] is CellCleared cleared)
                        {
                            visual.Clear(cleared.Pos);
                            clearedAny = true;
                            i++;
                        }

                        if (clearedAny)
                        {
                            onVisualChanged();
                            await Task.Delay(anim.ClearDelayMs);
                        }

                        break;
                    }

                case LineCreated line:
                    {
                        visual.Set(line.Pos, line.Type, line.Bonus);
                        onVisualChanged();
                        i++;
                        break;
                    }

                case BombCreated bomb:
                    {
                        visual.Set(bomb.Pos, bomb.Type, BonusType.Bomb);
                        onVisualChanged();
                        i++;
                        break;
                    }

                case BonusActivated:
                    {
                        i++;
                        if (i < events.Count && events[i] is CellCleared selfClear)
                        {
                            visual.Clear(selfClear.Pos);
                            i++;
                            onVisualChanged();
                        }

                        break;
                    }

                case DestroyerSpawned spawned:
                    {
                        host?.ShowDestroyerAt(spawned.Pos, spawned.Dx, spawned.Dy);
                        i++;
                        if (i < events.Count && events[i] is DestroyerSpawned otherSpawn)
                        {
                            host?.ShowDestroyerAt(otherSpawn.Pos, otherSpawn.Dx, otherSpawn.Dy);
                            i++;
                        }

                        await Task.Delay(anim.DestroyerStepDelayMs);
                        break;
                    }

                case DestroyerStep step:
                    {
                        ApplyDestroyerStep(visual, host, step, events, ref i, onVisualChanged);
                        if (i < events.Count && events[i] is DestroyerStep otherStep)
                        {
                            ApplyDestroyerStep(visual, host, otherStep, events, ref i, onVisualChanged);
                        }

                        await Task.Delay(anim.DestroyerStepDelayMs);
                        break;
                    }

                case DestroyerFinished finished:
                    {
                        host?.ClearDestroyer(finished.Dx, finished.Dy);
                        i++;
                        if (i < events.Count && events[i] is DestroyerFinished otherFinished)
                        {
                            host?.ClearDestroyer(otherFinished.Dx, otherFinished.Dy);
                            i++;
                        }

                        break;
                    }

                case BombPrimed primed:
                    {
                        host?.ClearDestroyer();
                        i++;
                        var blastCells = new List<GridPos>();
                        while (i < events.Count && events[i] is CellCleared areaClear)
                        {
                            blastCells.Add(areaClear.Pos);
                            i++;
                        }

                        if (host is not null)
                        {
                            await host.AnimateBombPrimeAsync(primed.Pos, blastCells);
                        }
                        else
                        {
                            await Task.Delay(GameConfig.Current.BombPrimeDelayMs);
                        }

                        foreach (var pos in blastCells)
                        {
                            visual.Clear(pos);
                        }

                        if (blastCells.Count > 0)
                        {
                            onVisualChanged();
                        }

                        break;
                    }

                case BombExploded:
                    {
                        host?.ClearDestroyer();
                        i++;
                        break;
                    }

                case CellCleared cleared:
                    {
                        visual.Clear(cleared.Pos);
                        onVisualChanged();
                        i++;
                        break;
                    }

                case CellFell:
                    {
                        while (i < events.Count && events[i] is CellFell)
                        {
                            i++;
                        }

                        var motions = visual.CollectGravityMotions();
                        if (motions.Count > 0)
                        {
                            await PlayFallsAsync(visual, motions, onVisualChanged, host, anim);
                            await Task.Delay(anim.SettlePauseMs);
                        }

                        break;
                    }

                case CellSpawned:
                    {
                        var targets = new List<CellSpawned>();
                        while (i < events.Count && events[i] is CellSpawned spawned)
                        {
                            targets.Add(spawned);
                            i++;
                        }

                        if (targets.Count > 0)
                        {
                            var shift = 1;
                            foreach (var spawned in targets)
                            {
                                shift = Math.Max(shift, spawned.Pos.Y + 1);
                            }

                            var spawns = new List<FallMotion>(targets.Count);
                            foreach (var spawned in targets)
                            {
                                var from = new GridPos(spawned.Pos.X, spawned.Pos.Y - shift);
                                spawns.Add(new FallMotion(from, spawned.Pos, spawned.Type, BonusType.None));
                            }

                            await PlayFallsAsync(visual, spawns, onVisualChanged, host, anim, anim.SpawnMinMs);
                            await Task.Delay(anim.SettlePauseMs);
                        }

                        break;
                    }

                case ScoreChanged:
                case TimeChanged:
                case GameOver:
                    i++;
                    break;

                default:
                    i++;
                    break;
            }
        }

        await Task.Delay(anim.WaveTailDelayMs);
        onVisualChanged();
    }

    private static async Task PlaySwapAsync(
        BoardSnapshot visual,
        GridPos a,
        GridPos b,
        Action onVisualChanged,
        IBoardAnimationHost? host,
        AnimationConfig anim)
    {
        var cellA = visual.Get(a);
        var cellB = visual.Get(b);
        if (cellA is null || cellB is null)
        {
            visual.Swap(a, b);
            onVisualChanged();
            await Task.Delay(anim.SwapDelayMs);
            return;
        }

        visual.Clear(a);
        visual.Clear(b);
        onVisualChanged();

        if (host is not null)
        {
            await host.AnimateSwapAsync(a, b, cellA.Value.Type, cellB.Value.Type);
        }
        else
        {
            await Task.Delay(anim.SwapDelayMs);
        }

        visual.Set(a, cellB.Value.Type, cellB.Value.Bonus);
        visual.Set(b, cellA.Value.Type, cellA.Value.Bonus);
        onVisualChanged();
    }

    private static async Task PlayFallsAsync(
        BoardSnapshot visual,
        List<FallMotion> motions,
        Action onVisualChanged,
        IBoardAnimationHost? host,
        AnimationConfig anim,
        int? minDurationMs = null)
    {
        foreach (var motion in motions)
        {
            if (motion.From.Y >= 0 && motion.From.Y < Board.HEIGHT
                && motion.From.X >= 0 && motion.From.X < Board.WIDTH)
            {
                visual.Clear(motion.From);
            }
        }

        onVisualChanged();

        var maxDy = 1;
        foreach (var motion in motions)
        {
            var fromY = motion.From.Y < 0 ? -1 : motion.From.Y;
            maxDy = Math.Max(maxDy, Math.Abs(motion.To.Y - fromY));
        }

        var minMs = minDurationMs ?? anim.FallMinMs;
        var durationMs = Math.Clamp(
            anim.FallBaseDelayMs + maxDy * anim.FallPerCellMs,
            minMs,
            anim.FallMaxMs);

        if (host is not null)
        {
            await host.AnimateFallsAsync(motions, durationMs);
        }
        else
        {
            await Task.Delay(durationMs);
        }

        foreach (var motion in motions)
        {
            visual.Set(motion.To, motion.Type, motion.Bonus);
        }

        onVisualChanged();
    }

    private static void ApplyDestroyerStep(
        BoardSnapshot visual,
        IBoardAnimationHost? host,
        DestroyerStep step,
        IReadOnlyList<GameEvent> events,
        ref int i,
        Action onVisualChanged)
    {
        host?.ShowDestroyerAt(step.To, step.Dx, step.Dy);
        i++;
        if (i < events.Count && events[i] is CellCleared stepClear && stepClear.Pos.Equals(step.To))
        {
            visual.Clear(stepClear.Pos);
            i++;
        }

        onVisualChanged();
    }
}

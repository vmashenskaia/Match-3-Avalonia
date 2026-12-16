# Match-3

Desktop Match-3.

Logic is isolated in a UI-free core; Avalonia only renders state, plays animations, and forwards input.

## Run

```bash
dotnet run --project Match3.UI
```

Or open `Match3.sln` in Rider / Visual Studio and run **Match3.UI**.

**Requirements:** .NET SDK 9.x · Windows / macOS / Linux

## Architecture

```
Match3.UI          Avalonia views, MVVM, animation host
       │
       ▼
Match3.Core        Board rules, bonuses, session — no UI references
```

**Core** owns the rules. `GameController` accepts input and returns an ordered `GameEvent` list. `BoardResolver` runs cascade waves: match → pending bonuses → clear → activate Line/Bomb → gravity → refill.

**UI** never mutates Core mid-animation. Before a move it copies the board into a `BoardSnapshot`, lets Core resolve instantly, then `AnimationPlayer` replays the event stream on the snapshot. Pixel FX (swap, falls, bomb prime, destroyers) go through `IBoardAnimationHost` implemented by `GameView`.

```
Click → GameController.TrySelect → GameEvent[]
      → BoardSnapshot + AnimationPlayer.PlayAsync
      → sync View from Core
```

## Project layout

```
Match3.sln
├── Match3.Core/           Simulation
│   ├── Game/            GameController, MatchData, phase
│   ├── Model/             Board, Cell, PieceType, BonusType
│   ├── Services/          Match, swap, resolve, bonuses
│   ├── Events/            GameEvent records (animation protocol)
│   └── Config/            GameConfig defaults
└── Match3.UI/             Presentation
    ├── Views/             Menu, Game, Game Over
    ├── ViewModels/        MVVM + input lock / timer
    ├── Animation/         Snapshot player + board layout
    ├── Config/            Load gameconfig.json
    └── Assets/            Pieces, bonuses, menu art
```

## Configuration

[`Match3.UI/gameconfig.json`](Match3.UI/gameconfig.json) is copied next to the executable and loaded at startup into `GameConfig.Current`.

## Stack

- C# / .NET 9
- Avalonia 11.3.6
- CommunityToolkit.Mvvm

## Design notes

- **Core ↔ UI boundary:** rules emit events; presentation only interprets them — easy to retarget UI later.
- **Chains:** activating a bonus that hits another bonus enqueues it in the same resolve wave.
- **Immutability where it helps:** `Cell` is immutable; board writes replace cells.

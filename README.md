# 2048 - Unity 2D Puzzle Game

A 2048 sliding number puzzle built in Unity 6 (2D) using C#, Unity UI (uGUI), and TextMeshPro. The project separates core board logic, input handling, animations, score tracking, UI management, and persistence into focused scripts, with EditMode and PlayMode tests covering gameplay behavior.

## Features

- Classic 4x4 grid spawning two starting tiles (`2` at 90% chance, `4` at 10% chance) and one tile after every valid move
- Single-merge-per-turn rule (for example, `[2, 2, 2, 2]` merges into `[4, 4, 0, 0]`)
- Desktop keyboard controls (Arrow Keys, WASD, and `Z`/`U` for Undo)
- Mobile touch swipe controls plus mouse drag fallback for testing in the Editor
- Smooth tile slide, spawn pop-in, and merge pulse animations
- Current score and persistent best score saved with `PlayerPrefs`, plus session restore across restarts
- Undo history for up to 20 moves
- Victory popup at `2048` with options to keep playing or start a new game
- Game Over detection when the board is full and no valid merges remain

## Technologies Used

- Unity 6 (`6000.0.64f1`)
- C#
- Unity UI (`com.unity.ugui`) and TextMeshPro
- `PlayerPrefs` and `JsonUtility` for local save data
- Unity Test Framework (`com.unity.test-framework` / NUnit)

## Installation & Setup

1. Clone the repository:
   ```bash
   git clone https://github.com/<your-username>/2048-unity.git
   cd 2048-unity
   ```
2. Open **Unity Hub**, choose **Add -> Add project from disk**, and select the cloned folder.
3. Open the project in **Unity 6 (`6000.0.64f1`)**.
4. Open `Assets/Scenes/Main.unity` and press **Play**.

## Gameplay Screenshots

Add screenshots captured from the Unity Game view into `Docs/Screenshots/` and update the links below:

| Gameplay | Victory (2048) | Game Over |
| :---: | :---: | :---: |
| `Docs/Screenshots/gameplay.png` | `Docs/Screenshots/victory.png` | `Docs/Screenshots/gameover.png` |

## Project Structure

```text
Assets/
├── Art/
│   ├── RoundedSquare.png
│   └── SoftShadow.png
├── Prefabs/
│   └── Tile.prefab
├── Scenes/
│   └── Main.unity
├── Scripts/
│   ├── BoardModel.cs          # 4x4 grid state, movement, merging, win and game-over rules
│   ├── GameManager.cs         # Game loop coordination, undo stack, and popup flow
│   ├── GridManager.cs         # Visual 4x4 cell layout and tile animation syncing
│   ├── InputManager.cs        # Keyboard (Arrows/WASD) and touch/mouse swipe input
│   ├── Puzzle2048.asmdef
│   ├── SaveManager.cs         # PlayerPrefs persistence for best score and active session
│   ├── ScoreManager.cs        # Score and best score tracking
│   ├── Tile.cs                # Tile styling and slide/spawn/merge coroutines
│   ├── TileStylePalette.cs    # Color and font-size lookup per tile value
│   └── UIManager.cs           # Score HUD, buttons, and Game Over / Victory popups
└── Tests/
    ├── EditMode/
    │   ├── BoardModelTests.cs
    │   └── Puzzle2048.Tests.asmdef
    └── PlayMode/
        ├── GameFlowPlayModeTests.cs
        └── Puzzle2048.PlayModeTests.asmdef
```

## Controls

| Action | Keyboard | Mouse | Touch |
| :--- | :--- | :--- | :--- |
| Slide Up | `Up Arrow` / `W` | Click and drag up | Swipe up |
| Slide Down | `Down Arrow` / `S` | Click and drag down | Swipe down |
| Slide Left | `Left Arrow` / `A` | Click and drag left | Swipe left |
| Slide Right | `Right Arrow` / `D` | Click and drag right | Swipe right |
| Undo | `Z` / `U` | Click **Undo** | Tap **Undo** |
| New Game | - | Click **New Game** / **Try Again** | Tap **New Game** / **Try Again** |

## Future Improvements

- Sound effects for slides, merges, and victory with a mute toggle
- Object pooling for `Tile` instances during long runs
- Additional board sizes (`3x3`, `5x5`) and selectable color themes
- Mobile haptic feedback on merges

## License

This project is licensed under the MIT License. See [LICENSE](LICENSE) for details.

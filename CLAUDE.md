# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Project

Unity **6000.7.0f1** (Unity 6) mobile word-game project using URP 2D, uGUI + TextMesh Pro, and the new Input System (`activeInputHandler: 1` — legacy `UnityEngine.Input` is disabled). UI is designed portrait at a 1080×1920 reference resolution; test in the Device Simulator. Only scene in the build: `Assets/Scenes/SampleScene.unity`.

Project code lives in `Assets/Scripts/` (runtime) and `Assets/Editor/` (editor-only). Everything else under `Assets/` (`TextMesh Pro`, `TutorialInfo`, `Settings`) is template/package content. `Library/`, `Temp/`, `Logs/`, `UserSettings/`, and the `.csproj`/`.slnx` files are Unity-generated — don't edit them.

## Building / running

There is no CLI build script; work is done through the Unity Editor (installed at `/Applications/Unity/Hub/Editor/6000.7.0f1/Unity.app`). Compile errors and `Debug.Log` output show up in `Logs/Editor.log` while the editor is open — check it after editing scripts.

Batch-mode commands (only when the editor is **not** open on this project — Unity holds `Temp/UnityLockfile`):

```sh
UNITY="/Applications/Unity/Hub/Editor/6000.7.0f1/Unity.app/Contents/MacOS/Unity"
# Compile check
"$UNITY" -batchmode -quit -projectPath "$PWD" -logFile -
# Run tests (com.unity.test-framework is installed, but no test assemblies exist yet)
"$UNITY" -batchmode -projectPath "$PWD" -runTests -testPlatform EditMode -testResults results.xml [-testFilter <Name>]
```

Adding tests requires creating a test assembly (`.asmdef`) — currently all code compiles into the default `Assembly-CSharp` / `Assembly-CSharp-Editor`.

## Architecture

Word game: swipe letters on a wheel to spell the level's target words, which are shown as a crossword grid of letter boxes.

- `Editor/LetterWheelBuilder.cs` adds **Tools > Build Letter Wheel**, which generates the level UI in code: generates the sprites `Assets/UI/Circle.png` and `RoundedBox.png` (only if missing, with 9-slice borders), regenerates `LetterNode.prefab` and `LetterBox.prefab`, destroys and rebuilds `WheelCanvas` in the open scene, and wires the serialized fields (via `SerializedObject`) and the Shuffle button's persistent listener. Layout/styling changes to the static UI belong in this builder, then re-run the menu item and save the scene — hand edits to `WheelCanvas` are lost on rebuild.
- `LevelController.cs` — owns a level (letters + hand-placed `WordPlacement[]` with row/col/across, as serialized fields; the default level's grid is drawn in a comment there), connects the wheel's events to `WordTargets`, reveals found words on the board, and shows feedback in the preview text.
- `CrosswordLayout.cs` / `WordTargets.cs` / `WordChain.cs` — pure C# (no Unity types) game logic: placements → grid cells (crossing words share a cell; a letter clash throws; coordinates normalised to top-left 0,0), target words + found state (kept in placement order, so word index = placement index everywhere), and the wheel's ordered letter selection with backtracking. Keep these Unity-free so they stay unit-testable.
- `WordBoard.cs` — places one box per layout cell at runtime, sized to fit its rect (capped at `maxBoxSize`) and centred; no layout groups. `Reveal(wordIndex, …)` animates with coroutines: letters fly from the wheel (`LetterWheel.LastWordPositions`, world space) on copies parented to `FxLayer` (a full-screen rect drawn last, so above the board and wheel; flyers have raycasting off), then the word's boxes pop.
- `LetterWheel.cs` — lays letters on a circle, receives pointer events (needs pivot 0.5,0.5 and an `Image` with Raycast Target on), feeds hits to `WordChain`, and exposes `WordChanged` / `WordSubmitted` events. Child graphics have raycasting disabled so they don't steal events. `radius`/`hitRadius` are in canvas units (reference 1080×1920).
- `UILineGraphic.cs` — custom `MaskableGraphic` drawing the connecting polyline in the wheel's local space. It must be the wheel's first child so it renders behind the nodes instantiated at runtime.

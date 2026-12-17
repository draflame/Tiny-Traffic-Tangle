# Level progression

Completion uses stable `LevelData.LevelId` values, not the highest catalog index. Catalog order determines display numbers and the first unfinished level selected by Play. Reordering a catalog preserves completion; adding a new level makes it playable. Keep IDs stable after publishing. Empty, missing and duplicate IDs are rejected when resolving progression.

`PlayerSaveData.completedLevelIds` lives in `Application.persistentDataPath/player-save-v1.json`, alongside economy data and its existing atomic-save/backup mechanism. `LevelProgressService` resolves progress; `EconomyHost.Progress` exposes it to runtime UI. This is an additive extension of the current save format. On the first load of an older save, rewarded IDs are copied into completion IDs, deduplicated, and `levelProgressInitialized` records the migration. Coins, boosters and Lives are preserved. The obsolete PlayerPrefs key `TTT.Progress.LastLevel` is ignored: opening a level was never proof of completion.

A win writes completion, Coins and a win-run receipt in one transaction through `LevelRewardService`. Failed saves advance neither. Every new winning run grants Coins, including replaying a completed level; repeated claims for the same run are deduplicated by `GameSession.RewardRunId`. Existing reward-settlement guards still block Next/Home until a successful save. Resetting completion alone grants no money and preserves win-run receipts.

## Scene flow

- Menu Play calls `SceneFlowController.TryPlayProgress()`, resolves the first incomplete catalog entry, and passes an explicit launch request into Gameplay.
- `LevelCatalogLoader` consumes that request. When starting Gameplay directly in the Editor, `Use Saved Progress On Start` defaults to true. Disable it to use `Starting Level Index` for manual testing.
- Next Level continues through catalog order as before. Visiting/loading a level never marks it complete.
- When all entries are complete, Menu shows `All levels complete!` and Play replays the final catalog entry. Adding another level automatically resumes progression.
- Changing scenes from an active game obeys the current Lives/unfinished-attempt rule and waits for motion/reward saving. Zero Lives still prevents a new game.

## Debug tool

Open **TTT > Levels > Progress Debug**:

1. Select the catalog and a level; see completion flags and the current Play target.
2. Mark the selected level complete/incomplete, or reset all completion progress. Edits persist immediately through the same save transaction in Edit Mode and Play Mode.
3. In Play Mode, **Play selected level** opens the selected entry through the active SceneFlowController. Select the same catalog the scene uses. It does not auto-complete earlier levels. Switching away from a played unfinished attempt uses the normal Lives rule.
4. Reset keeps Coins, Lives, boosters and reward history/receipts; it does not reload the active board. Economy Debug remains the separate tool for changing Coins or historical rewarded LevelIds.

The tool blocks edits while cars move, scenes load, or the win save is unsettled. Opening the window without a save does not create one. Existing older saves migrate on access. No cloud sync or mid-level board snapshot is included.

## Verification

Run `Tests/Progression/LevelProgressChecks.cs` with entry `LevelProgressChecks.Run` through Unity Pipeline. Checks use memory repositories and a disposable JSON file under Temp, never the real player save. Also run the existing Economy/Lives checks after changing shared save code.

Verified in Unity 6000.3.13f1: 28 progression checks, 20 Economy checks and 23 Lives checks passed. `LevelProgressRuntimeChecks.Run` additionally passed 16 scene checks: actual car-match win/first-clear transaction, Home → Menu level label, Play → correct Gameplay entry, debug completion and level launch, all-complete replay, zero Lives guard and progress-only reset. The scene fixture temporarily edits the real save; back up the JSON AND `.bak` before entering Play Mode, close the debug window, stop Play Mode and restore both afterward. The initial dirty scene was preserved; both restored files matched their pre-test SHA256 hashes. Editor tool capture: `Temp/LevelProgressReview.png` (local, ignored).

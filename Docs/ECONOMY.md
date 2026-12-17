# Economy V1

The gameplay scene has a Coins HUD, a booster shop, rewards for every winning run and a paid Revive.
Lives are described in [LIVES.md](LIVES.md); quests, Ads and IAP are deferred.
Each production class, enum and struct lives in its own script.

## Configuration

Assets are in `Assets/ScriptableObjects/Economy/`:

| Asset | Default |
| --- | --- |
| EconomyConfig | 200 starting Coins, granted only when creating the player save |
| LevelRewardConfig | Normal 100, Hard 150, SuperHard 200 |
| Offer_Undo | +1 for 50 Coins |
| Offer_SuperUndo | +1 for 150 Coins |
| Offer_Shuffle | +1 for 100 Coins |
| Offer_Magnet | +1 for 200 Coins |
| ShopCatalog | The four offers above; supports offers granting multiple booster amounts |
| ReviveConfig | Return 3 queued cars; 150 Coins initially, +100 per use; 0 max uses means unlimited |

These prices are starting playtest values. Editing a starting grant does not overwrite an existing save.
Level rewards use `LevelData.Difficulty`: every new winning run grants Coins, including replaying completed levels.
`GameSession.RewardRunId` is unique per new game and retained by booster-state clones. Persisted `rewardedRunIds`
prevent repeated/retried claims for the same run paying twice. Keep published LevelIds stable and distinct for progression.
Level Painter rejects duplicate LevelIds before saving, including Save As copies: choose a new ID for a new level.
The two pre-existing duplicate IDs on Level_2/Level_3 were corrected to `level_2`/`level_3` before first-clear claims existed.

Revive is available only on Lost. It returns the most recently queued surviving cars in reverse entry order,
preserves already consumed triples, clears ordinary Undo history and spends Coins rather than a booster.
The price/use count resets on Replay/Next Level; spent Coins remain spent. Animation failures redraw committed
state, and resetting during animation cancels its old callbacks.

## State and transactions

- `EconomyTransactionService` owns the shared profile and revision, prepares changes on a clone, validates,
  saves once, applies the gameplay commit when needed, then notifies views. Failed save/validation/stale revision
  does not publish a changed profile.
- `WalletService`, `ShopService` and `LevelRewardService` use that source. Shop requests have persistent IDs
  to prevent repeated requests granting twice; the purchase popup also closes on success.
- `BoosterInventory` is a facade over the shared profile in the configured scene. Its legacy store constructor
  remains for isolated tests/older scenes; adding EconomyHost switches runtime inventory to the shared profile.
- `LevelRewardController` awards only after the board reaches Won. Failed writes expose Retry Reward and keep
  Next Level/Replay disabled until settled. Session guards stop old callbacks affecting a newly loaded level.
- `ReviveController` shares the board's Resolving lock and uses the existing return planner/animator.
- `EconomyHUD.prefab` contains the HUD/shop/result actions; scene bindings point at the Level controllers.
  The shop canvas sorts above the result and booster canvases and blocks board pointer input.

## Persistence and migration

`Application.persistentDataPath/player-save-v1.json` stores schema version, revision, Coins, booster counts,
completed LevelIds, historical rewarded LevelIds, win-run reward receipts and purchase receipts in one snapshot. The version 2 schema also includes Lives and
attempt/recovery timestamps; the filename is retained for compatibility. Writes use a temporary file and
replace the main file, retaining `.bak`. A corrupt/missing main save can recover from a valid backup. Unsupported newer versions and
two corrupt files are reported without granting a fresh starting pack or overwriting the bad files.

On first creation only, current `ttt.boosters.*` PlayerPrefs values are imported, including zeros.
Legacy keys are preserved but no longer edited by the configured economy. Restarting reads JSON and does not
re-import those keys. Audio preferences can continue using PlayerPrefs independently.

This version does not save an in-progress board or resume an interrupted match. A committed booster/Revive
remains spent if the player restarts or exits during its animation. Economy receipts/claims persist across sessions.
Editor and device saves are separate. Do not put the save or personal data in Assets/Git.

## Debug

- **TTT > Economy > Debug**: set Coins, reload, show the file, open booster inventory, or clear historical rewarded LevelIds.
  Clearing that history preserves completion and win-run receipts. Every new win already grants a reward.
- **TTT > Boosters > Inventory Debug**: save each booster or all edited amounts. Both windows update live UI
  in Play Mode and shared JSON in Edit Mode. Untouched counts are preserved.
- Existing **Grant 5 of each** / **Reset to configured defaults** menus still work in Play Mode, now against JSON.

## Validation

Repeatable isolated checks are in `Tests/Economy/EconomyChecks.cs`; see that folder's README.
Gameplay was checked through the actual uGUI buttons: purchasing, disabled prices, duplicate clicks,
first/second Revive, loss rescue, failed save, retrying a reward, replay/next, all difficulty rewards,
and session resets before/after commits. The existing booster UI checks also passed on the shared inventory.
Tests restore real Coins, booster counts, claims and receipts, including the backup file. Android device/build
verification is still outstanding; this session's verification runs in the Unity Editor.

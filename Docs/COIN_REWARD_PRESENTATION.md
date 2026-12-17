# Win reward and coin flight

Every new winning run grants the configured difficulty reward, including replayed levels. `LevelRewardConfig` retains the existing Normal/Hard/SuperHard amounts (100/150/200 by default). The previous first-clear-only rule caused completed levels to return zero; that rule has been replaced.

`GameSession.RewardRunId` identifies a run. Restart/new level gets a new ID; booster-state clones retain it. `LevelRewardService` commits Coins, completion and a run receipt together, using the existing JSON save transaction and backup. Retrying a failed save uses the same run ID. A committed run never pays twice. Old `rewardedLevelIds` remain historical data and support the existing progression migration; they no longer block new win rewards. Old saves without run receipts remain readable.

## Presentation

- `LevelRewardController` announces claim start, saved reward, or failure. Presentation listeners cannot block saving or successful reward settlement.
- `LevelRewardPresentation` holds the displayed reward before saving, starts flight only after a successful save, and cancels on board reset/disable/failure.
- `CoinFlightView` rents up to 12 noninteractive coins from the scene PoolService onto `EconomyHUD/CoinFlightLayer`. They burst from `WonActions/Reward/RewardCoinOrigin`, curve toward `Coins/CoinIcon`, and return to the pool on arrival/interruption. The layer sorts above the result panel and below Settings. See [POOLING.md](POOLING.md) for prefab/configuration and lease lifecycle.
- `CoinsView` reads the real wallet minus the not-yet-presented reward. Each arriving coin reveals a portion of the amount and uses the existing punch feedback. Final cleanup reconciles the exact saved balance. Animations never grant currency.
- DOTween runs in unscaled time. Replay/Next/Home can interrupt the visual effect without losing or duplicating saved money. Missing effect references fall back to an immediate balance update.

Configure `Assets/ScriptableObjects/UI/CoinFlightConfig.asset`: count, delay, scatter, stagger, burst duration, flight duration/ease, arc offset, icon size and arrival scale. Adjust payouts separately in `Assets/ScriptableObjects/Economy/LevelRewardConfig.asset`.

`EconomyHUD.prefab` owns the presentation components and internal references. Gameplay scene binds `LevelRewardPresentation.rewards` and `.board`, plus `CoinFlightView.poolService`, to GameplaySystems. Repeatable setup scripts are `AgentScripts/BuildCoinRewardPresentation.cs` and then `AgentScripts/BuildCoinPooling.cs`.

## Verification

- Isolated checks: `EconomyChecks.Run` (20), `LevelProgressChecks.Run` (28), `WinRewardChecks.Run` (12). New tests cover replay payout, persisted run deduplication, failed save/retry, old saves, clone identity and receipt snapshot isolation.
- Runtime: `CoinRewardRuntimeChecks.WinAndPause` exercises a real win on a previously rewarded level and pauses for a capture. `ContinueAndCheck` verifies exact arrival balance/cleanup, a second reward for replay, interruption by replay, failed-save/no-animation, retry exactly once and completion at timeScale 0.
- Runtime fixture changes real save data temporarily. Back up JSON AND `.bak` before entering Play; stop Play and restore both afterward. Actual verification restored both files to their pre-test SHA256 hashes and preserved the initially dirty Menu scene. Captures are local under Temp (`CoinRewardFlight.png`, `CoinRewardSettled.png`).

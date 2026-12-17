# Economy checks

With this project's Unity Editor open:

```powershell
unity command script run --file Tests/Economy/EconomyChecks.cs --entry EconomyChecks.Run
```

Twenty checks run in memory using temporary ScriptableObjects, a unique PlayerPrefs prefix, a fake save repository
and temporary JSON files under Temp. They do not change the real player's save, authored levels or inventory.

Coverage includes one-time migration with existing zero counts, persistent purchase IDs, booster facade updates,
insufficient funds, overflow, failed writes, stale/canceled commits, difficulty-based win rewards,
run receipt identity, JSON backup recovery, future-version rejection and preservation of corrupt files.

`WinRewardChecks.Run` adds 12 checks for a reward on every new winning run, persisted receipt deduplication,
failed-write/retry safety, historical first-clear saves and GameSession clone identity. See
`Docs/COIN_REWARD_PRESENTATION.md` for scene/animation checks and save backup requirements.

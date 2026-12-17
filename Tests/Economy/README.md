# Economy checks

With this project's Unity Editor open:

```powershell
unity command script run --file Tests/Economy/EconomyChecks.cs --entry EconomyChecks.Run
```

Twenty checks run in memory using temporary ScriptableObjects, a unique PlayerPrefs prefix, a fake save repository
and temporary JSON files under Temp. They do not change the real player's save, authored levels or inventory.

Coverage includes one-time migration with existing zero counts, persistent purchase IDs, booster facade updates,
insufficient funds, overflow, failed writes, stale/canceled commits, difficulty-based first-clear rewards,
Replay/LevelId identity, JSON backup recovery, future-version rejection and preservation of corrupt files.

# Lives checks

With this project's Unity Editor open:

```powershell
unity command script run --file Tests/Lives/LivesChecks.cs --entry LivesChecks.Run
```

Twenty-three checks use a fake UTC clock, an in-memory save repository, temporary configs and an isolated
PlayerPrefs prefix. No real time waits or changes to the player's save are required.

Coverage: v1/v2 migration, wins/unplayed/played attempts, duplicate/stale callbacks, offline recovery/remainders,
clock rollback, full cap/no banking, JSON-owner reload, atomic paid refill, insufficient funds, failed saves/retry,
pause/interruption settlement, recovery-before-cap ordering, persistent zeros, debug advancement, config cap changes
and corrupt/missing Lives data validation.

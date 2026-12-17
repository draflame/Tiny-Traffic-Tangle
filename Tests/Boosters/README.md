# Booster logic checks

Run from the Unity project root with its Editor open and the Pipeline package enabled:

```powershell
unity command script run --file Tests/Boosters/BoosterLogicChecks.cs --entry BoosterLogicChecks.Run
```

This compiles the checks in memory; the file is outside Assets and is not part of the player.
A successful run returns `passed: true`.

The checks use temporary level/color ScriptableObjects and a unique PlayerPrefs prefix, cleaned in `finally`.
They cover Undo order and repeated Undo, stale plans, history after matches, Super Undo progress,
Magnet with a full queue and blocked cars, queue/board combinations, Shuffle color conservation and
solvability with a nonempty queue, search limits, PlayerPrefs persistence, empty stock and migration defaults.
They do not modify authored levels or the player's actual booster inventory.

For the inventory debug window's isolated persistence/service checks (Edit Mode or Play Mode):

```powershell
unity command script run --file Tests/Boosters/BoosterInventoryDebugChecks.cs --entry BoosterInventoryDebugChecks.Run
```

These six checks use a temporary PlayerPrefs prefix: non-mutating reads, partial updates, zero values,
new-session persistence, negative/max values, one live notification and rejection without partial writes.

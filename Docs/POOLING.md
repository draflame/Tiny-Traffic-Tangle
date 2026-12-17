# Prefab pooling and flying coins

Pooling covers shared infrastructure, reward coins, cars and board terrain. Queue slots still use their existing lifecycle. Gameplay/level/save data are unchanged.

## Scene and configuration

- `GameplaySystems/Managers/PoolManager` contains `PoolService`, with explicit references to its config and inactive storage root.
- `GameplaySystems/PoolRoot` holds available objects. It lives with Gameplay, not DontDestroyOnLoad. Replay/Next reuse the service; Home disposes it, including any active leases parented outside PoolRoot.
- `Assets/ScriptableObjects/Pooling/GameplayPoolConfig.asset` registers `FlyingCoin.prefab` (prewarm **12**, max inactive **30**) and `Car_Prb.prefab` (prewarm/max inactive **48**).
- Terrain entries in the same SO: Floor **72**, Wall **138**, Border **62** (prewarm and max inactive). Each is twice the largest per-board count in the current catalog, allowing old/new board overlap. Larger future maps allocate on demand; adjust retention/prewarm when needed.
- Pool entries are keyed by prefab reference. Entries must have unique non-null prefabs and `0 <= prewarmCount <= maxInactive`, with maxInactive at least 1. Add future prefabs here when their consumers are migrated.
- Prewarm creates the requested number of distinct instances. Max Inactive limits retained idle objects, not active leases; excess returned objects are destroyed. If the current coin effect count is increased above the warm count, extra instances are created on demand and retained up to that limit.

`CoinFlightConfig` still controls appearance/timing/count. `LevelRewardConfig` still controls money. Pooling never grants Coins or changes the payout transaction.

## Scripts and contract

| Script | Responsibility |
| --- | --- |
| PoolConfig / PoolEntry | Authoring-only SO/configuration data |
| PoolService | Scene-owned registry, prewarm, rent/return and per-prefab counts |
| PrefabPool | One Unity ObjectPool per prefab, ownership and shutdown |
| PooledInstance | Cached lifecycle hooks and current lease version |
| PoolLease | Handle for exactly one use; validates identity/version before Activate/Return |
| PoolScope | Tracks all leases for an effect/board, independently of parenting |
| IPoolable | Explicit OnPoolRent/OnPoolReturn hooks |
| CoinPoolLifecycle | Resets rect pose, color/alpha, raycast state and rect-targeted tweens |

`Rent` returns an **inactive** instance. Configure data/pose before `lease.Activate()`. Lifecycle hooks run explicitly while inactive. Never return from OnDisable or call Destroy on rented objects. Returning twice, using an old lease after reuse, or returning through another service is rejected. The pool does not reclaim a lease merely because someone disables its GameObject.

Keep the scope as a field for the lifetime of an asynchronous effect:

```csharp
var lease = scope.Rent(prefab, parent);
lease.Transform.localPosition = position;
lease.Activate();
// After the effect completes:
scope.Return(lease);
// On cancellation/reset:
scope.Clear();
```

`CoinFlightView` holds a PoolScope. Each arrival returns its lease before revealing the corresponding HUD amount. Stop/disable/reset kills the sequence before clearing outstanding leases. Tween callbacks validate both playback generation and lease version, so an old effect cannot mutate a new use. Missing pool configuration falls back to the existing immediate HUD reconciliation. No global scene search is used at runtime; Gameplay binds its PoolService explicitly.

`GetActiveCount`, `GetInactiveCount`, and cumulative `GetTotalCreated` provide per-prefab statistics. Warm repeated flights reuse GameObjects; this does **not** promise zero managed allocations from DOTween, callbacks or UI updates.

## Cars

`BoardGenerator` creates a separate `CarViewScope` for each staged board generation. That scope owns every car until it is consumed or the generation is cleared, including cars reparented into the queue or moving through Magnet/Undo. `QueueView` delegates car returns to its generator; its Clear also finds temporarily unregistered cars still under the queue hierarchy. `BoardInteractionController` uses the same generator factory for visual recovery, including queue cars. Runtime car creation requires a registered pool; Editor previews continue to use Instantiate/DestroyImmediate without runtime leases.

Board generation validates and stages the new board before clearing the old one. The staged root is named PendingBoard so fallback root lookup cannot accidentally clear it when no previous board exists. Clear first signals consumers to cancel coroutines, booster operations and queue tweens, then returns the old scope and destroys its empty generated hierarchy. Failed staging releases only the staged car scope.

Lifecycle and supporting scripts are separate:

- `CarPoolLifecycle`: snapshots the prefab model transforms, renderer/collider enabled states and neutral body materials on first use. Return/rent cancels selection/motion feedback, clears exhaust particles, kills transform tweens, restores VisualRoot/model/wheel poses, material property blocks and collider state. No pooled car gets recolored while active before its new data is assigned.
- `CarViewScope`: configures pose and `CarSpawnData` on inactive rentals before activation, and tracks each view/lease regardless of its parent.
- `CarViewHandle`: captures a specific lease for animation callbacks. `CarVisualPose` refuses to restore into a different deployment. Move, return, Magnet, Shuffle and queue arrangement use generation/lease guards where callbacks can outlive an operation.
- `PooledInstance.CurrentLease` exposes a versioned handle; `IsPoolOwned` distinguishes actual rentals from unpooled Editor preview instances entering Play.

| Operation | Car lifetime |
| --- | --- |
| Board → queue | Same instance and lease |
| Undo / Super Undo / Revive | Same instance and lease, following existing return route |
| Consume | Return after consume animation completes |
| Magnet | Existing board/queue instances fly and consume, then return |
| Shuffle | Same instances, colors update in place |
| Visual recovery | Return old views, rebuild board and queue through the pooled factory |
| Reset / Next | Cancel old operations, release all old-generation cars |
| Home / scene unload | Scene PoolService disposes idle and outstanding objects |

The largest current authored level has 24 cars. Prewarm 48 covers old/new board overlap, including restarting that largest level. Pool settings stay in GameplayPoolConfig; there is no second competing car-prefab setting. Keep prewarm/max inactive aligned with future map sizes if avoiding new allocations during larger transitions matters. Exhaust ParticleSystems remain cached per car and are cleared on return; this slice does not separately pool particles or terrain. Setup: `AgentScripts/BuildCarPooling.cs`.

## Verification

### Terrain

`TerrainViewScope` owns floor, wall and border leases per staged board. `BoardGenerator` configures each inactive rental with its final name, position, rotation and scale, then activates it. Tile scale is calculated from prefab scale times cell size each time; border dimensions are assigned absolutely, so neither accumulates across reuse. The existing border/exit geometry rules are preserved.

`TerrainPoolLifecycle` is a separate reset component on all three prefabs. It restores model poses, shared material arrays, renderer/collider enabled states and property blocks, and kills transform-targeted tweens. Clear/Reset/Next return the old scope before destroying the generated hierarchy; failed staging disposes only the staged scope. Scene unload disposes active and inactive terrain through PoolService. Edit Mode previews still instantiate ordinary unpooled objects.

No extra config duplicates the prefab references: BoardVisualConfig remains the source for geometry/prefabs and GameplayPoolConfig configures their pool sizes. Setup is repeatable via `AgentScripts/BuildTerrainPooling.cs`, preserving existing pool entries and the initially dirty scene.

Verified using `TerrainPoolRuntimeChecks.Run`: 27 checks, 20 board builds across all five catalog levels with two cell-size/border-dimension configs, exact tile/perimeter/exit geometry, reset lease invalidation, failed generation/staged-scope cleanup, clear and actual Win → Next button. Created counts stayed **72/138/62 → 72/138/62**. `Lifecycle` passed 15 checks for pose/scale/material/tint/collider/tween reset on all three prefabs. `SceneCycle` confirmed Home released every active terrain object and the scene pool. Screenshot reviewed: `Temp/PooledTerrainBoard.png`.

Regressions passed: car pooling 35, gameplay 14 groups (boosters/Revive included), prefab 125, and isolated Editor preview 6. Compile and Console showed no new errors. Test JSON and backup were restored to their pre-test hashes; the dirty Menu scene was preserved.

- Compile passed in Unity 6000.3.13f1; `GameplayPrefabChecks.Run` passed 123 checks and confirmed the systems prefab has no baked generated preview.
- `PoolRuntimeChecks.Run` passed 17 checks: exact prewarm, inactive rent/configure/activate, reuse/reset, foreign/double/stale return guards, reparented scope cleanup, manual-disable ownership, inactive limit and service shutdown with outstanding leases.
- `CoinPoolRuntimeChecks.Run` passed 12 checks: actual flights reused the same 12 instance IDs, total creation stayed **12 → 12**, exact delivered amounts, return-on-arrival, cancel/restart, disable and unscaled timing.
- `CoinPoolRuntimeChecks.SceneUnload` verified Home during flight leaves no pooled objects or stale callbacks; reopening Gameplay creates a fresh warmed pool of 12.
- Existing real-win/replay/failure/retry/HUD checks passed through `CoinRewardRuntimeChecks.WinAndPause` and `.ContinueAndCheck`; screenshot reviewed at `Temp/PooledCoinFlight.png`.

Runtime integration checks temporarily change the real economy save. Back up the JSON and `.bak` before entering Play, stop Play, then restore both. Actual verification restored both files to matching pre-test SHA256 hashes and preserved the initially dirty Menu scene. Setup can be repeated through `AgentScripts/BuildCoinPooling.cs`; it strips auto-generated environment previews before saving GameplaySystems.

Car verification in Unity 6000.3.13f1:

- `CarPoolRuntimeChecks.Run`: **35 checks**, preserving instance/lease identity for Undo and Super Undo; consume, Magnet from board + queue, Shuffle, recovery with queue cars, failed-level validation, generation without an old root and repeated catalog transitions. Resets interrupt driving, consume, Undo, Super Undo and Magnet before immediately reusing eligible old instances. Total car instances stayed **48 → 48**.
- `CarPoolRuntimeChecks.Lifecycle`: **8 checks** covering real material/tint/cell reset, VisualRoot rest pose, smoke, root/visual tweens, renderer/collider enabled states and stale pose rejection.
- `CarPoolRuntimeChecks.SceneCycle`: Home with both board and queue cars released all 9 active models and the scene pool.
- Existing `GameplayRuntimeChecks.Run`: **14 groups** passed, including all four boosters, Revive, input, consume, motion orientation and win rewards. `GameplayPrefabChecks.Run` passed **125 checks**.
- `CarPoolEditorChecks.Run`: **6 checks** in a disposable additive scene, confirming unpooled preview, no duplicate roots, clear/regenerate and preserving the user's dirty Menu scene. Test save JSON and backup were restored to their original hashes after Play.

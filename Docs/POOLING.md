# Prefab pooling and flying coins

The first pooling slice covers shared infrastructure and reward coins. Cars, terrain and queue slots still use their existing lifecycles. Gameplay/level/save data are unchanged.

## Scene and configuration

- `GameplaySystems/Managers/PoolManager` contains `PoolService`, with explicit references to its config and inactive storage root.
- `GameplaySystems/PoolRoot` holds available objects. It lives with Gameplay, not DontDestroyOnLoad. Replay/Next reuse the service; Home disposes it, including any active leases parented outside PoolRoot.
- `Assets/ScriptableObjects/Pooling/GameplayPoolConfig.asset` currently registers `Assets/Prefabs/UI/Effects/FlyingCoin.prefab`, prewarm **12**, max inactive **30**.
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

## Verification

- Compile passed in Unity 6000.3.13f1; `GameplayPrefabChecks.Run` passed 123 checks and confirmed the systems prefab has no baked generated preview.
- `PoolRuntimeChecks.Run` passed 17 checks: exact prewarm, inactive rent/configure/activate, reuse/reset, foreign/double/stale return guards, reparented scope cleanup, manual-disable ownership, inactive limit and service shutdown with outstanding leases.
- `CoinPoolRuntimeChecks.Run` passed 12 checks: actual flights reused the same 12 instance IDs, total creation stayed **12 → 12**, exact delivered amounts, return-on-arrival, cancel/restart, disable and unscaled timing.
- `CoinPoolRuntimeChecks.SceneUnload` verified Home during flight leaves no pooled objects or stale callbacks; reopening Gameplay creates a fresh warmed pool of 12.
- Existing real-win/replay/failure/retry/HUD checks passed through `CoinRewardRuntimeChecks.WinAndPause` and `.ContinueAndCheck`; screenshot reviewed at `Temp/PooledCoinFlight.png`.

Runtime integration checks temporarily change the real economy save. Back up the JSON and `.bak` before entering Play, stop Play, then restore both. Actual verification restored both files to matching pre-test SHA256 hashes and preserved the initially dirty Menu scene. Setup can be repeated through `AgentScripts/BuildCoinPooling.cs`; it strips auto-generated environment previews before saving GameplaySystems.

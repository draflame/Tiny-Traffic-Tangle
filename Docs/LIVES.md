# Lives

The gameplay scene includes `LivesHUD.prefab`: a Lives count/recovery timer and a refill popup.
Configuration is `Assets/ScriptableObjects/Lives/LivesConfig.asset`, with separate source files for
the config, clock interface/implementation, save data, service, game controller, view and Editor tools.

Defaults: **5 maximum lives**, **one life every 30 minutes**, **200 Coins for a full refill**.

## Attempt rules

- Opening a board reserves an attempt while at least one life is available; it does not spend a life.
- The first valid car move or accepted booster marks that attempt as played, persisted before the action.
  Blocked-car clicks and rejected booster requests do not start it.
- Winning closes the attempt without spending a life.
- Restarting, changing levels/scenes or quitting a played, unfinished attempt spends exactly one life.
  Restarting an untouched board costs nothing. Repeated close/reset callbacks cannot spend twice.
- Lost remains part of the current attempt: the player can consider Revive, Undo or another rescue.
  Revive does not spend an extra life. Leaving the rescued attempt before winning still costs one life.
- At zero, a new attempt is locked and a modal blocks input. Car and booster APIs also check the lock.
  Regaining one life or buying a refill resumes the fresh board automatically.

`BoardInteractionController.PlayerActionRequested` is a generic authorization hook; the board does not depend
on the Lives namespace. It refuses the action if the first-play marker cannot be saved. A positive-count save
error exposes Retry rather than silently allowing unrecorded play.

## Time and persistence

`IUtcClock` makes time testable; production uses Unix UTC seconds. The service persists the next recovery
deadline and computes the elapsed intervals when the app resumes/reopens. Partial intervals are retained,
recovery caps at the configured maximum and full lives do not bank additional recovery. Neither the timer
nor automatic recovery uses scaled game time. The host checks once per second and on resume/focus; it does
not write the save each countdown tick.

Only a change in recovered count/deadline, an attempt transition or a purchase needs saving. A recorded UTC
time never moves backward, preventing clock rollback from awarding the same interval repeatedly. Local
device UTC is the V1 time source.

An interrupted played attempt is persisted. The next launch settles it once, using its last recorded activity/
pause timestamp, then applies offline recovery. Settling before capping recovery avoids granting an extra life.
Pause/resume inside the same process does not abandon the attempt. Boards themselves still start fresh after
an app restart; this feature does not add in-progress board saves.

Lives are stored alongside Coins and boosters in **schema version 2**. Version 1 economy saves migrate to
five lives without changing Coins, inventory, claims or receipts. A valid zero in version 2 stays zero.
The existing filename `player-save-v1.json` is retained for compatibility; the schema field inside is versioned.
The JSON temporary-file/backup mechanism is unchanged. Refilling spends Coins and sets the count/deadline
in a single shared transaction; full balance, insufficient funds, failed writes and repeated clicks do not charge twice.

Changing the recovery interval does not rewrite an already saved deadline. For testing new timer settings,
use the debug Empty/Full commands to reset it; changing maximum lives clamps the saved count on the next sync.

## Debug

**TTT > Lives > Debug** works in Edit and Play Mode:

- Save a specific count, clamped between zero and the configured maximum.
- Empty / Full without spending Coins.
- Advance one recovery interval instantly by shifting the saved deadline, without changing the computer clock.
- Reload the save and display the next recovery time and full-refill price.

Debug count changes reset attempt tracking deliberately so zero-life blocking can be tested immediately.
Use **TTT > Economy > Debug** to supply Coins for refill testing. These windows are Editor-only.

## Verification

Run `Tests/Lives/LivesChecks.cs` through Unity Pipeline; instructions are in that folder's README.
The isolated checks cover schema migration, offline/partial recovery, clock rollback, no banking, caps,
paid refill, insufficient funds/save failure, zero persistence, attempt identity and interrupted recovery ordering.
The gameplay UI was also checked with 16 scenarios, including Revive/Undo, zero-life pointer/logic blocking,
paused-time countdown, refill double clicks, first-action failure and retry. Both debug modes passed five
scenarios each. Actual Play stop/start verified one life lost on quitting a played attempt and no second loss
on reopening. Economy regression checks pass. This session did not build an APK or test a physical device.

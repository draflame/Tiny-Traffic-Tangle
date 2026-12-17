# UI feedback and booster buttons

`Booster_Button.prefab` is a reusable view. Set `BoosterButtonView.Type` on each instance,
then add it to `BoosterBarView.Button Views` in the scene. The bar connects clicks and inventory updates
to the scene's `BoosterController`; the view does not change inventory or gameplay state itself.
The existing icon, quantity badge, font and authored scale are preserved.

## Reusable DOTween components

| Component | Responsibility | Config |
| --- | --- | --- |
| `UIButtonTween` | Hover, press/release, selection and keyboard submit feedback on any uGUI Button | `UIButtonTweenConfig` |
| `UIPunchTween` | Public `Play()`/`Stop()` to emphasize a quantity, badge, coin or other UI visual | `UIPunchTweenConfig` |

Default assets are in `Assets/ScriptableObjects/UI/`. Create variants through **Create > TTT > UI**.
Neither component executes game actions; a normal `Button.onClick` still owns that.
Both animate scale relative to the target's original scale, use unscaled time and kill only their own tween on disable/destroy.
Avoid putting multiple scale animators on the same target. For complex UI, use separate visual children;
keep layout-controlled positions/sizes on the parent. If scaling a Layout Group child directly, disable
the group's Use Child Scale Width/Height as configured on the booster bar.

For any future Play/Settings/Resume button, add `UIButtonTween`, assign its visual target and the button config.
For a quantity change or reward, call `UIPunchTween.Play()` on a separate text/badge target.
Panel show/hide can later use a separate `UIPanelTween` (CanvasGroup fade + scale); it is not needed for this change.

## Verification

Nine Play Mode scenarios passed: bindings/quantities, each of four real UI clicks, loss-overlay raycast/rescue,
re-enable subscriptions, zero-stock behavior, paused-time feedback and cleanup with authored scale restored.
Repeated clicks during resolving do not charge twice. Inventory, time scale and current level were restored after testing.
The gameplay scene was visually checked in 1080x1920 portrait; the Editor's original Game view size was restored.

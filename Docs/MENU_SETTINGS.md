# Menu and Settings

## Entry scenes
- Assets/Scenes/Menu_Scene.unity is first in the build scene list. Play opens the last loaded catalog entry.
- Assets/Scenes/Gameplay_Scene.unity still supports direct Editor Play. It uses its configured starting index unless Menu supplied a one-shot launch request.
- SceneFlowConfig (Assets/ScriptableObjects/Navigation) stores scene names and the shared catalog.
- A guarded async SceneFlowController prevents repeated loads. Gameplay Home settles the current Lives attempt before loading Menu and stays in Gameplay if saving fails.
- Win rewards must settle before Home. Winning/untouched attempts leave freely; leaving an unfinished played attempt spends one life.
- Last loaded catalog index is a convenience preference, not an unlock/progression system.

## Settings and audio
- SettingsUI.prefab is reused in Menu and Gameplay. Open with its gear or Escape; Resume/Close animates out with unscaled DOTween.
- GameplayPauseController preserves the previous Time.timeScale and locks board/booster/Revive actions independently of the Lives gate. Opening waits until a car/booster animation finishes.
- Music toggle, Sound toggle and master volume persist in PlayerPrefs under TTT.Settings.Audio.Music, .Sound and .Volume. They are separate from the economy JSON.
- AudioSettingsService depends on IAudioSettingsStore. AudioHost owns two persistent 2D AudioSources and applies settings immediately across scenes.
- Assign licensed clips to Assets/ScriptableObjects/Audio/AudioConfig.asset: Menu Music, Gameplay Music, Button Click, Car Move, Win and Lose. The project currently supplies no clips; empty slots are silent.
- Future sound playback should use AudioHost.PlaySound(clip); new clickable UI can add UIButtonAudio and UIButtonTween. Unmanaged external AudioSources do not automatically inherit these settings.
- UIPanelTween/UIPanelTweenConfig handle reusable popup fade/scale in unscaled time. UIButtonTween remains separate for button feedback.
- Settings uses a fullscreen input-blocking overlay. SafeAreaView anchors Menu content and the settings gear inside device safe areas.

## Economy UI
- Menu has Play, Coins, Shop and Lives. Shop reuses ShopCatalog/ShopService. The Lives popup reuses LivesView and the persistent LivesService.
- Gameplay Shop/Lives entry buttons are hidden. Its forced no-lives/refill popup and Lost Revive behavior remain active; Settings is above those overlays so Home stays accessible.
- Menu prefab instances use the same EconomyServices and AudioServices as Gameplay; duplicate scene copies defer to the persistent instances.

## Checks
Run via unity command script run --file <file> --entry <Class>.Run:
- Tests/Settings/SettingsChecks.cs: 11 isolated settings persistence/failure checks.
- Tests/Settings/MenuSettingsRuntimeChecks.cs: start Play from Menu; 23 integration groups (audio controls, scene lifetime, shop/refill, zero-lives gate, pause/action guards, Home save failures, win rewards and remembered catalog entry).
- Runtime checks briefly change player data, then restore balances, inventory, claims, Lives, preferences and repository ownership in finally. Run while no player attempt is active. Save revision may increase.
- Existing Tests/Lives/LivesChecks.cs (23) and Tests/Economy/EconomyChecks.cs (20) pass.
- Direct Gameplay startup and popup rendering checked in Editor; no new APK/Web build produced.

AgentScripts/BuildMenuSettings.cs records the initial Editor construction. It deliberately refuses to overwrite an existing Menu scene; edit scene/prefabs directly after setup.


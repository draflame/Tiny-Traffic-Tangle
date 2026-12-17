# Audio manager and cue bindings

`AudioServices.prefab` already owns the persistent `AudioHost`. This implementation extends that manager with named cues instead of creating a second singleton. It uses the existing Music and Sound AudioSources, 2D playback, looping music and PlayOneShot for effects. The scene does not create an AudioSource/GameObject per effect.

`AudioConfig.asset` in `Assets/ScriptableObjects/Audio` holds Menu/Gameplay music, music gain (0.35 initially), and an array of cue definitions. Each `SoundCueDefinition` is a separate SO under `Audio/Cues`, with SoundCue enum, clip, volume and unscaled cooldown. Replace the clip or tune gain/cooldown there. Global Music/Sound toggles and MasterVolume still use the existing PlayerPrefs settings service. Music gain multiplies MasterVolume; SFX use per-cue gain times MasterVolume.

| Cue | Clip | Trigger |
| --- | --- | --- |
| Menu music | CarMatch_MainScreenMusic | Menu scene starts |
| Gameplay music | CarMatch_GameplayMusic | Gameplay scene starts |
| ActiveCarClick | Active Car Click 4 | A valid authorized car move is committed |
| PassiveCarClick | Passive Car Click 1 | Click a blocked car |
| Button | button | Existing UIButtonAudio on UI buttons |
| Coin | coin_counts | Each pooled reward coin arrives at HUD; 0.065s cooldown |
| Shuffle | Shuffle 1 | Successful Shuffle use |
| Magnet | Magnet 2 louder | Successful Magnet use |
| Lose | level_lose | Enter Lost phase |
| EnterLevel | Level Enter 1 | Initial Gameplay board / board regeneration |
| LevelChange | sfx_LvChange | Catalog index changes after loading a board |
| Win | win_screen | Enter Won phase |
| Undo | Super Undo 4 wush-pop fun | Successful Undo use |
| SuperUndo | Super Undo 4 wush-pop fun | Successful Super Undo use |
| CarMatch | Holder Match 3 magnet-chord no pop | Consume animation begins, including Magnet consume |

Undo and SuperUndo intentionally have separate cue assets sharing the available clip; replace either without code. Music stays Streaming/Vorbis. The 12 distinct SFX used by the 13 cues are Decompress On Load, preloaded and Vorbis quality 0.75; no other unused imported clips or mixer graph were changed. Imported clips were supplied by the user, who confirmed they have usage rights in this conversation; this is not independent license verification.

`SceneAudioController` in GameplaySystems/Managers/SceneManager subscribes to explicit board, booster, consume, level and coin events. Its internal gameplay references are on the GameplaySystems prefab; the cross-canvas coin reference is on Gameplay scene. It no longer interprets every Resolving phase as car movement. Board reset/scene teardown stops old SFX, and scene loading switches music while preserving one AudioHost. Menu uses its existing scene controller and button audio components.

`AudioHost.Play(SoundCue)` returns whether a cue was accepted; missing clips, muted sounds, zero volume and cooldown suppression return false. `StopEffects` stops outstanding one-shots and clears cooldowns. The `SoundPlayed` event is emitted only for accepted playback and lets consumers observe cue dispatch without altering gameplay. No effects are triggered on failed booster purchases, pooled object activation or obsolete animation callbacks. Existing direct PlaySound(AudioClip) remains compatible.

## Validation

Verified in Unity 6000.3.13f1 using `AudioCueRuntimeChecks.Run`: 21 checks including all 13 cues from actual gameplay interactions, two music tracks, independent settings, master gain, coin cooldown, one listener and decoded nonzero audio data. `ReturnToMenu` verifies Menu music resumes and only one persistent AudioHost remains. The first signal-read check was invalid for streamed SFX; the final run used the configured decompressed/preloaded SFX and passed.

Existing Settings checks (11) and Gameplay prefab checks (129) also pass. Runtime save JSON and `.bak` were backed up and restored to their original SHA256 hashes after stopping Play; audio preferences and absent PlayerPrefs keys were restored by the test. The originally dirty Menu scene was preserved. No device/speaker listening or build verification was performed.

Repeatable authoring setup: `AgentScripts/BuildAudioCues.cs`. It creates definitions only when absent, updates the central music references and importer settings for the used clips, wires GameplaySystems and the coin event, and leaves the supplied mixer unused. It does not create mixer groups or change system volume.

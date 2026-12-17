using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using TTT.Audio;
using TTT.Data;
using TTT.Data.Audio;
using TTT.Data.Boosters;
using TTT.Gameplay;
using TTT.Gameplay.Boosters;
using TTT.Gameplay.Economy;
using TTT.Gameplay.Lives;
using TTT.Level;
using UnityEditor;
using UnityEngine;

// Integration fixture: back up economy JSON/.bak before Play; restore after stopping.
public static class AudioCueRuntimeChecks
{
    static T Get<T>() where T : UnityEngine.Object => UnityEngine.Object.FindAnyObjectByType<T>();
    static T Field<T>(UnityEngine.Object obj, string field) where T : UnityEngine.Object => (T)new SerializedObject(obj).FindProperty(field).objectReferenceValue;
    static async Task Wait(Func<bool> ready)
    {
        var until = Time.realtimeSinceStartup + 20;
        while (!ready()) { if (Time.realtimeSinceStartup > until) throw new Exception("Audio fixture timed out"); await Task.Delay(20); }
    }
    public static async Task<object> ReturnToMenu()
    {
        var host = AudioHost.Instance;
        if (!Get<TTT.Navigation.SceneFlowController>().TryHome()) throw new Exception("Could not leave Gameplay.");
        await Wait(() => Get<TTT.UI.Menu.MenuView>() != null); await Task.Delay(100);
        var music = Field<AudioSource>(host, "musicSource");
        if (AudioHost.Instance != host || music.clip != host.Config.MenuMusic || !music.isPlaying
            || UnityEngine.Object.FindObjectsByType<AudioHost>(FindObjectsInactive.Exclude, FindObjectsSortMode.None).Length != 1)
            throw new Exception("Menu return duplicated the manager or failed to switch music.");
        return new { passed = true, menuMusicResumed = true, singlePersistentManager = true };
    }
    public static async Task<object> Run()
    {
        if (!Application.isPlaying) throw new Exception("Back up save; enter Play from Menu first.");
        var audio = AudioHost.Instance; var settings = audio.Settings.Current; var scale = Time.timeScale;
        var keys = new[] { "Music", "Sound", "Volume" }; var existed = keys.Select(k => PlayerPrefs.HasKey("TTT.Settings.Audio." + k)).ToArray();
        var heard = new List<SoundCue>(); Action<SoundCue> listener = cue => heard.Add(cue); audio.SoundPlayed += listener;
        var checks = 0; void Check(bool value, string error) { if (!value) throw new Exception(error); checks++; }
        LevelData fixture = null;
        try
        {
            audio.Settings.SetSoundEnabled(true); audio.Settings.SetMusicEnabled(true); audio.Settings.SetMasterVolume(1);
            if (Get<BoardInteractionController>() != null)
            {
                if (!Get<TTT.Navigation.SceneFlowController>().TryHome()) throw new Exception("Cannot return to Menu for audio check");
                await Wait(() => Get<TTT.UI.Menu.MenuView>() != null);
            }
            var music = Field<AudioSource>(audio, "musicSource"); var sound = Field<AudioSource>(audio, "soundSource");
            await Task.Delay(120);
            Check(music.isPlaying && music.clip == audio.Config.MenuMusic && music.loop, "Menu music not playing");
            Check(Enum.GetValues(typeof(SoundCue)).Cast<SoundCue>().All(c => audio.Config.Find(c)?.Clip != null), "Missing sound cue");
            audio.StopEffects(); Check(audio.Play(SoundCue.Coin) && !audio.Play(SoundCue.Coin), "Coin cooldown failed");
            audio.Settings.SetSoundEnabled(false); Check(!audio.Play(SoundCue.Button) && sound.mute && music.isPlaying && !music.mute, "Independent sound mute failed");
            audio.Settings.SetSoundEnabled(true); audio.Settings.SetMusicEnabled(false); Check(music.mute && audio.Play(SoundCue.Button), "Independent music mute failed");
            audio.Settings.SetMasterVolume(0); Check(!audio.Play(SoundCue.Win) && music.volume == 0 && sound.volume == 0, "Zero volume did not silence");
            audio.Settings.SetMusicEnabled(true); audio.Settings.SetMasterVolume(.6f);
            Check(Mathf.Abs(music.volume - .6f * audio.Config.MusicVolume) < .001f && Mathf.Abs(sound.volume - .6f) < .001f, "Volume scaling failed");
            EconomyHost.Instance.Lives.SetCountForDebug(5, out _);
            var menu = Get<TTT.UI.Menu.MenuView>(); var play = Field<UnityEngine.UI.Button>(menu, "playButton"); play.onClick.Invoke();
            await Wait(() => Get<BoardInteractionController>() != null && Get<LevelCatalogLoader>().CurrentLevelIndex >= 0); await Task.Delay(80);
            Check(AudioHost.Instance == audio && music.isPlaying && music.clip == audio.Config.GameplayMusic && heard.Contains(SoundCue.EnterLevel), "Gameplay music/entry/persistence failed");
            Check(heard.Contains(SoundCue.Button), "Button SFX missing");
            var board = Get<BoardInteractionController>(); var boosters = Get<BoosterController>();
            EconomyHost.Instance.Transactions.SetBoosterCounts(Enum.GetValues(typeof(BoosterType)).Cast<BoosterType>().ToDictionary(t => t, _ => 20));
            fixture = UnityEngine.Object.Instantiate(board.Setup.Level); fixture.hideFlags = HideFlags.DontSave;
            var so = new SerializedObject(fixture); so.FindProperty("levelId").stringValue = "audio-fixture-" + Guid.NewGuid().ToString("N"); so.ApplyModifiedPropertiesWithoutUndo();
            var colors = AssetDatabase.FindAssets("t:CarColorDefinition").Select(g => AssetDatabase.LoadAssetAtPath<CarColorDefinition>(AssetDatabase.GUIDToAssetPath(g))).Take(4).ToArray();
            void Layout(bool wide)
            {
                if (wide)
                { var cells = new CellType[24]; for (var x = 0; x < 12; x++) cells[x] = CellType.Floor;
                    fixture.SetLayout(12, 2, cells, Enumerable.Range(0, 12).Select(x => new CarSpawnData(new Vector2Int(x, 0), colors[x / 3])).ToArray(), Enumerable.Range(0, 12).Select(x => new Vector2Int(x, 0)).ToArray()); }
                else
                { var cells = new CellType[9]; for (var y = 0; y < 3; y++) cells[y * 3] = CellType.Floor;
                    fixture.SetLayout(3, 3, cells, Enumerable.Range(0, 3).Select(y => new CarSpawnData(new Vector2Int(0, y), colors[0])).ToArray(), new[] { Vector2Int.zero }); }
                board.Generator.Generate(fixture); EconomyHost.Instance.Lives.SetCountForDebug(5, out _); Get<LivesGameController>().Retry();
            }
            async Task Move(int x, int y = 0) { board.SelectCar(board.GetCarView(new Vector2Int(x, y))); await Wait(() => board.RunState != BoardInteractionState.Resolving); await Task.Delay(80); }
            async Task Use(BoosterType type) { if (!boosters.TryUse(type)) throw new Exception("Booster refused: " + type); await Wait(() => board.RunState != BoardInteractionState.Resolving); await Task.Delay(80); }
            Time.timeScale = 4; Layout(false); board.SelectCar(board.GetCarView(new Vector2Int(0, 2)));
            Check(heard.Contains(SoundCue.PassiveCarClick), "Blocked click cue missing");
            await Move(0); Check(heard.Contains(SoundCue.ActiveCarClick), "Active click cue missing");
            await Use(BoosterType.Undo); Check(heard.Contains(SoundCue.Undo), "Undo cue missing");
            await Move(0); await Move(0, 1); await Use(BoosterType.SuperUndo); Check(heard.Contains(SoundCue.SuperUndo), "Super Undo cue missing");
            Layout(true); await Use(BoosterType.Shuffle); Check(heard.Contains(SoundCue.Shuffle), "Shuffle cue missing");
            await Use(BoosterType.Magnet); Check(heard.Contains(SoundCue.Magnet) && heard.Contains(SoundCue.CarMatch), "Magnet/match cue missing");
            Layout(true); foreach (var x in new[] { 0, 1, 3, 4, 6, 7, 9 }) await Move(x);
            Check(heard.Contains(SoundCue.Lose) && board.RunState == BoardInteractionState.Lost, "Lose cue missing");
            Layout(false); foreach (var y in new[] { 0, 1, 2 }) await Move(0, y);
            await Task.Delay(1800);
            Check(board.RunState == BoardInteractionState.Won && heard.Contains(SoundCue.Win) && heard.Contains(SoundCue.Coin), "Win/coin arrival cue missing");
            var loader = Get<LevelCatalogLoader>(); var next = (loader.CurrentLevelIndex + 1) % 5;
            Check(loader.TryLoadLevel(next, out _) && heard.Contains(SoundCue.LevelChange), "Level change cue missing");
            Check(UnityEngine.Object.FindObjectsByType<AudioListener>(FindObjectsInactive.Exclude, FindObjectsSortMode.None).Count(l => l.enabled) == 1, "Audio listener count invalid");
            var clip = audio.Config.Find(SoundCue.Win).Clip; Check(clip.LoadAudioData(), "Cannot load imported clip");
            await Wait(() => clip.loadState == AudioDataLoadState.Loaded);
            var samples = new float[clip.samples * clip.channels];
            Check(clip.GetData(samples, 0) && samples.Any(v => Mathf.Abs(v) > .0001f), "Imported audio contains no readable signal");
            return new { passed = true, checks, distinctCues = heard.Distinct().Select(c => c.ToString()).ToArray(), musicSwitch = true, settingsRespected = true, audioDataVerified = true };
        }
        finally
        {
            audio.SoundPlayed -= listener; audio.StopEffects();
            audio.Settings.SetMusicEnabled(settings.MusicEnabled); audio.Settings.SetSoundEnabled(settings.SoundEnabled); audio.Settings.SetMasterVolume(settings.MasterVolume);
            for (var i = 0; i < keys.Length; i++) if (!existed[i]) PlayerPrefs.DeleteKey("TTT.Settings.Audio." + keys[i]); PlayerPrefs.Save();
            Time.timeScale = scale; if (fixture != null) UnityEngine.Object.Destroy(fixture);
        }
    }
}

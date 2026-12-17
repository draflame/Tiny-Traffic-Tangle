using System;
using System.Linq;
using TTT.Audio;
using TTT.Data.Audio;
using TTT.Gameplay;
using TTT.Gameplay.Boosters;
using TTT.Level;
using TTT.Presentation;
using TTT.UI.Economy;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class BuildAudioCues
{
    static void Ref(UnityEngine.Object obj, string field, UnityEngine.Object value)
    {
        var so = new SerializedObject(obj); so.FindProperty(field).objectReferenceValue = value; so.ApplyModifiedPropertiesWithoutUndo();
        if (PrefabUtility.IsPartOfPrefabInstance(obj)) PrefabUtility.RecordPrefabInstancePropertyModifications(obj);
    }
    static AudioClip Clip(string name)
    {
        var clip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio Clips/" + name + ".ogg");
        if (clip == null) throw new Exception("Missing audio: " + name); return clip;
    }
    public static object Run()
    {
        if (Application.isPlaying) throw new Exception("Edit Mode only.");
        var original = SceneManager.GetActiveScene();
        if (original.isDirty) EditorSceneManager.SaveScene(original, "Temp/restore/AudioCues/OriginalSceneCopy.unity", true);
        if (!AssetDatabase.IsValidFolder("Assets/ScriptableObjects/Audio/Cues")) AssetDatabase.CreateFolder("Assets/ScriptableObjects/Audio", "Cues");
        var names = new[] { "Active Car Click 4", "Passive Car Click 1", "button", "coin_counts", "Shuffle 1", "Magnet 2 louder", "level_lose",
            "Level Enter 1", "sfx_LvChange", "win_screen", "Super Undo 4 wush-pop fun", "Holder Match 3 magnet-chord no pop", "Super Undo 4 wush-pop fun" };
        var cues = Enum.GetValues(typeof(SoundCue)).Cast<SoundCue>().ToArray();
        var definitions = new SoundCueDefinition[cues.Length];
        for (var i = 0; i < cues.Length; i++)
        {
            var path = "Assets/ScriptableObjects/Audio/Cues/" + cues[i] + ".asset";
            var cue = AssetDatabase.LoadAssetAtPath<SoundCueDefinition>(path);
            if (cue == null)
            {
                cue = ScriptableObject.CreateInstance<SoundCueDefinition>(); AssetDatabase.CreateAsset(cue, path);
                var so = new SerializedObject(cue); so.FindProperty("cue").enumValueIndex = i;
                so.FindProperty("clip").objectReferenceValue = Clip(names[i]);
                so.FindProperty("volume").floatValue = cues[i] == SoundCue.Coin ? .5f : cues[i] == SoundCue.Button ? .65f : .8f;
                so.FindProperty("cooldown").floatValue = cues[i] == SoundCue.Coin ? .065f : .06f;
                so.ApplyModifiedPropertiesWithoutUndo(); AssetDatabase.SaveAssetIfDirty(cue);
            }
            definitions[i] = cue;
        }
        var config = AssetDatabase.LoadAssetAtPath<AudioConfig>("Assets/ScriptableObjects/Audio/AudioConfig.asset");
        foreach (var clip in definitions.Select(d => d.Clip).Distinct())
        {
            var importer = (AudioImporter)AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(clip));
            var sample = importer.defaultSampleSettings;
            sample.loadType = AudioClipLoadType.DecompressOnLoad;
            sample.compressionFormat = AudioCompressionFormat.Vorbis; sample.quality = .75f;
            sample.preloadAudioData = true; importer.defaultSampleSettings = sample; importer.loadInBackground = false;
            importer.SaveAndReimport();
        }
        foreach (var clip in new[] { Clip("CarMatch_MainScreenMusic"), Clip("CarMatch_GameplayMusic") })
        {
            var importer = (AudioImporter)AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(clip)); var sample = importer.defaultSampleSettings;
            sample.loadType = AudioClipLoadType.Streaming; sample.compressionFormat = AudioCompressionFormat.Vorbis; sample.quality = .75f;
            importer.defaultSampleSettings = sample; importer.SaveAndReimport();
        }
        System.IO.File.Copy(AssetDatabase.GetAssetPath(config), "Temp/restore/AudioCues/AudioConfig.asset", true);
        Ref(config, "menuMusic", Clip("CarMatch_MainScreenMusic")); Ref(config, "gameplayMusic", Clip("CarMatch_GameplayMusic"));
        Ref(config, "buttonClick", Clip("button")); Ref(config, "carMove", Clip(names[0])); Ref(config, "win", Clip("win_screen")); Ref(config, "lose", Clip("level_lose"));
        var serialized = new SerializedObject(config); var array = serialized.FindProperty("soundCues"); array.arraySize = definitions.Length;
        for (var i = 0; i < definitions.Length; i++) array.GetArrayElementAtIndex(i).objectReferenceValue = definitions[i];
        serialized.FindProperty("musicVolume").floatValue = .35f; serialized.ApplyModifiedPropertiesWithoutUndo(); AssetDatabase.SaveAssetIfDirty(config);
        var systems = PrefabUtility.LoadPrefabContents("Assets/Prefabs/Gameplay/GameplaySystems.prefab");
        try
        {
            var audio = systems.GetComponentInChildren<SceneAudioController>(true);
            Ref(audio, "board", systems.GetComponentInChildren<BoardInteractionController>(true));
            Ref(audio, "generator", systems.GetComponentInChildren<BoardGenerator>(true));
            Ref(audio, "loader", systems.GetComponentInChildren<LevelCatalogLoader>(true));
            Ref(audio, "boosters", systems.GetComponentInChildren<BoosterController>(true));
            Ref(audio, "consume", systems.GetComponentInChildren<CarConsumeAnimator>(true));
            foreach (var environment in systems.GetComponentsInChildren<EnvironmentView>(true))
            { if (environment.GeneratedRoot != null) UnityEngine.Object.DestroyImmediate(environment.GeneratedRoot.gameObject); Ref(environment, "generatedRoot", null); }
            PrefabUtility.SaveAsPrefabAsset(systems, "Assets/Prefabs/Gameplay/GameplaySystems.prefab");
        }
        finally { PrefabUtility.UnloadPrefabContents(systems); }
        var scene = SceneManager.GetSceneByPath("Assets/Scenes/Gameplay_Scene.unity"); var opened = !scene.isLoaded;
        if (opened) scene = EditorSceneManager.OpenScene("Assets/Scenes/Gameplay_Scene.unity", OpenSceneMode.Additive);
        try
        {
            var roots = scene.GetRootGameObjects();
            var audio = roots.SelectMany(r => r.GetComponentsInChildren<SceneAudioController>(true)).Single();
            Ref(audio, "coins", roots.SelectMany(r => r.GetComponentsInChildren<CoinFlightView>(true)).Single());
            EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene);
        }
        finally { if (opened) EditorSceneManager.CloseScene(scene, true); SceneManager.SetActiveScene(original); }
        return new { manager = "AudioHost (AudioServices prefab)", cueCount = definitions.Length, menuMusic = config.MenuMusic.name, gameplayMusic = config.GameplayMusic.name, originalScene = original.path };
    }
}

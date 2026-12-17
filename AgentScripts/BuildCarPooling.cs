using System;
using System.Linq;
using TTT.Data;
using TTT.Data.Pooling;
using TTT.Level;
using TTT.Pooling;
using TTT.Presentation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class BuildCarPooling
{
    private static void Ref(UnityEngine.Object owner, string name, UnityEngine.Object value)
    {
        var so = new SerializedObject(owner); so.FindProperty(name).objectReferenceValue = value; so.ApplyModifiedPropertiesWithoutUndo();
        if (PrefabUtility.IsPartOfPrefabInstance(owner)) PrefabUtility.RecordPrefabInstancePropertyModifications(owner);
    }
    public static object Run()
    {
        if (Application.isPlaying) throw new InvalidOperationException("Stop Play before configuring car pools.");
        var original = SceneManager.GetActiveScene();
        if (original.isDirty) EditorSceneManager.SaveScene(original, "Temp/restore/CarPooling/OriginalSceneCopy.unity", true);
        var visual = AssetDatabase.LoadAssetAtPath<BoardVisualConfig>("Assets/ScriptableObjects/Board/BoardVisualConfig.asset");
        var carPath = AssetDatabase.GetAssetPath(visual.CarPrefab);
        System.IO.File.Copy(carPath, "Temp/restore/CarPooling/Car_Prb.prefab", true);
        var car = PrefabUtility.LoadPrefabContents(carPath);
        try
        {
            if (car.GetComponent<PooledInstance>() == null) car.AddComponent<PooledInstance>();
            if (car.GetComponent<CarPoolLifecycle>() == null) car.AddComponent<CarPoolLifecycle>();
            PrefabUtility.SaveAsPrefabAsset(car, carPath);
        }
        finally { PrefabUtility.UnloadPrefabContents(car); }
        var catalog = AssetDatabase.LoadAssetAtPath<LevelCatalog>("Assets/ScriptableObjects/Levels/LevelCatalog.asset");
        var largest = 0;
        for (var i = 0; i < catalog.Count; i++) if (catalog.TryGetLevel(i, out var level)) largest = Mathf.Max(largest, level.Cars.Count);
        // A staged new board coexists with the old one until generation commits.
        var prewarm = Mathf.Max(12, largest * 2);
        var config = AssetDatabase.LoadAssetAtPath<PoolConfig>("Assets/ScriptableObjects/Pooling/GameplayPoolConfig.asset");
        var soConfig = new SerializedObject(config); var entries = soConfig.FindProperty("entries");
        if (!config.Entries.Any(e => e.Prefab == visual.CarPrefab))
        {
            var index = entries.arraySize; entries.arraySize++;
            var entry = entries.GetArrayElementAtIndex(index); entry.FindPropertyRelative("prefab").objectReferenceValue = visual.CarPrefab;
            entry.FindPropertyRelative("prewarmCount").intValue = prewarm; entry.FindPropertyRelative("maxInactive").intValue = prewarm;
            soConfig.ApplyModifiedPropertiesWithoutUndo(); AssetDatabase.SaveAssetIfDirty(config);
        }
        config.Validate();
        const string systemsPath = "Assets/Prefabs/Gameplay/GameplaySystems.prefab";
        var systems = PrefabUtility.LoadPrefabContents(systemsPath);
        try
        {
            var generator = systems.GetComponentInChildren<BoardGenerator>(true);
            var pool = systems.GetComponentInChildren<PoolService>(true);
            var queue = systems.GetComponentInChildren<QueueView>(true);
            Ref(generator, "poolService", pool); Ref(queue, "generator", generator);
            foreach (var environment in systems.GetComponentsInChildren<EnvironmentView>(true))
            {
                if (environment.GeneratedRoot != null) UnityEngine.Object.DestroyImmediate(environment.GeneratedRoot.gameObject);
                Ref(environment, "generatedRoot", null);
            }
            PrefabUtility.SaveAsPrefabAsset(systems, systemsPath);
        }
        finally { PrefabUtility.UnloadPrefabContents(systems); }
        // Internal prefab bindings propagate to gameplay; keep the current authoring scene intact.
        return new { carPrefab = carPath, largestLevelCars = largest, prewarm, maxInactive = prewarm, originalScene = original.path };
    }
}

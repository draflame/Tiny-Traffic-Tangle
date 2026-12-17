using System;
using System.Collections.Generic;
using System.Linq;
using TTT.Data;
using TTT.Data.Pooling;
using TTT.Pooling;
using TTT.Presentation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class BuildTerrainPooling
{
    public static object Run()
    {
        if (Application.isPlaying) throw new InvalidOperationException("Stop Play before configuring terrain pools.");
        var original = SceneManager.GetActiveScene();
        if (original.isDirty) EditorSceneManager.SaveScene(original, "Temp/restore/TerrainPooling/OriginalSceneCopy.unity", true);
        var visual = AssetDatabase.LoadAssetAtPath<BoardVisualConfig>("Assets/ScriptableObjects/Board/BoardVisualConfig.asset");
        var prefabs = new[] { visual.FloorPrefab, visual.WallPrefab, visual.BorderPrefab }.Distinct().ToArray();
        foreach (var prefab in prefabs)
        {
            var path = AssetDatabase.GetAssetPath(prefab);
            System.IO.File.Copy(path, "Temp/restore/TerrainPooling/" + System.IO.Path.GetFileName(path), true);
            var root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                if (root.GetComponent<PooledInstance>() == null) root.AddComponent<PooledInstance>();
                if (root.GetComponent<TerrainPoolLifecycle>() == null) root.AddComponent<TerrainPoolLifecycle>();
                PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }
        var catalog = AssetDatabase.LoadAssetAtPath<LevelCatalog>("Assets/ScriptableObjects/Levels/LevelCatalog.asset");
        var maximum = prefabs.ToDictionary(p => p, _ => 0);
        for (var i = 0; i < catalog.Count; i++)
        {
            if (!catalog.TryGetLevel(i, out var level)) continue;
            var counts = prefabs.ToDictionary(p => p, _ => 0);
            bool Floor(Vector2Int cell) => level.Contains(cell) && level.GetCell(cell) == CellType.Floor;
            var exits = new HashSet<Vector2Int>(level.ExitCells);
            for (var y = 0; y < level.Height + visual.WallPadding; y++)
                for (var x = -visual.WallPadding; x < level.Width + visual.WallPadding; x++)
                    counts[Floor(new Vector2Int(x, y)) ? visual.FloorPrefab : visual.WallPrefab]++;
            for (var y = 0; y < level.Height; y++)
                for (var x = 0; x < level.Width; x++)
                {
                    var cell = new Vector2Int(x, y); if (!Floor(cell)) continue;
                    foreach (var direction in new[] { Vector2Int.left, Vector2Int.right, Vector2Int.up, Vector2Int.down })
                        if (!Floor(cell + direction) && !(direction == Vector2Int.down && exits.Contains(cell))) counts[visual.BorderPrefab]++;
                }
            foreach (var pair in counts) maximum[pair.Key] = Mathf.Max(maximum[pair.Key], pair.Value);
        }
        var config = AssetDatabase.LoadAssetAtPath<PoolConfig>("Assets/ScriptableObjects/Pooling/GameplayPoolConfig.asset");
        var serialized = new SerializedObject(config); var entries = serialized.FindProperty("entries");
        var existing = new HashSet<GameObject>(config.Entries.Select(e => e.Prefab));
        foreach (var prefab in prefabs)
        {
            if (existing.Contains(prefab)) continue;
            var index = entries.arraySize; entries.arraySize++;
            var entry = entries.GetArrayElementAtIndex(index); entry.FindPropertyRelative("prefab").objectReferenceValue = prefab;
            entry.FindPropertyRelative("prewarmCount").intValue = maximum[prefab] * 2;
            entry.FindPropertyRelative("maxInactive").intValue = Mathf.Max(1, maximum[prefab] * 2);
        }
        serialized.ApplyModifiedPropertiesWithoutUndo(); config.Validate(); AssetDatabase.SaveAssetIfDirty(config);
        return new { pools = prefabs.Select(p => new { prefab = AssetDatabase.GetAssetPath(p), maxPerBoard = maximum[p], prewarm = maximum[p] * 2 }).ToArray(), originalScene = original.path };
    }
}

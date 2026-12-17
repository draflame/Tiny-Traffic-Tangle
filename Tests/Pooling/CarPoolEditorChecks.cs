using System;
using System.Linq;
using TTT.Gameplay;
using TTT.Level;
using TTT.Pooling;
using TTT.Presentation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class CarPoolEditorChecks
{
    public static object Run()
    {
        if (Application.isPlaying) throw new Exception("Edit Mode only.");
        var original = SceneManager.GetActiveScene(); var temp = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
        var checks = 0; void Check(bool value, string text) { if (!value) throw new Exception(text); checks++; }
        try
        {
            SceneManager.SetActiveScene(temp);
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Gameplay/GameplaySystems.prefab");
            var root = (GameObject)PrefabUtility.InstantiatePrefab(asset, temp);
            var generator = root.GetComponentInChildren<BoardGenerator>(true); var queue = root.GetComponentInChildren<QueueView>(true);
            generator.Generate(); queue.Build(GameRules.QueueCapacity);
            var level = generator.GetComponent<LevelSetup>().Level;
            Check(generator.GeneratedRoot.GetComponentsInChildren<CarView>().Length == level.Cars.Count, "Editor preview count changed.");
            foreach (var owner in new UnityEngine.Object[] { generator, queue })
            { var so = new SerializedObject(owner); so.FindProperty("generatedRoot").objectReferenceValue = null; so.ApplyModifiedPropertiesWithoutUndo(); }
            generator.Generate(); queue.Build(GameRules.QueueCapacity); generator.Generate(); queue.Build(GameRules.QueueCapacity);
            var boardRoot = generator.GetComponent<LevelSetup>().BoardRoot;
            Check(boardRoot.Cast<Transform>().Count(t => t.name == "GeneratedBoard") == 1, "Duplicate board preview after losing root reference.");
            Check(queue.transform.Cast<Transform>().Count(t => t.name == "GeneratedQueue") == 1, "Duplicate queue preview.");
            Check(generator.GeneratedRoot.GetComponentsInChildren<PooledInstance>(true).All(p => !p.IsPoolOwned && !p.IsRented), "Editor preview used runtime leases.");
            generator.Clear(); generator.Generate();
            Check(generator.GeneratedRoot != null && generator.GeneratedRoot.GetComponentsInChildren<CarView>().Length == level.Cars.Count,
                "Editor clear/generate destroyed the new staged board.");
            Check(generator.RentedCarCount == 0, "Editor preview created a runtime scope.");
            return new { passed = true, checks, previewUnpooled = true, noDuplicateRoots = true, originalSceneUntouched = original.path };
        }
        finally { EditorSceneManager.CloseScene(temp, true); if (original.IsValid() && original.isLoaded) SceneManager.SetActiveScene(original); }
    }
}

using System;
using System.Linq;
using TTT.Data.Pooling;
using TTT.Pooling;
using TTT.UI.Economy;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class BuildCoinPooling
{
    private static void Folder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        var split = path.LastIndexOf('/'); Folder(path.Substring(0, split)); AssetDatabase.CreateFolder(path.Substring(0, split), path.Substring(split + 1));
    }
    private static void Ref(UnityEngine.Object owner, string field, UnityEngine.Object value)
    {
        var so = new SerializedObject(owner); so.FindProperty(field).objectReferenceValue = value; so.ApplyModifiedPropertiesWithoutUndo();
        if (PrefabUtility.IsPartOfPrefabInstance(owner)) PrefabUtility.RecordPrefabInstancePropertyModifications(owner);
    }
    public static object Run()
    {
        if (Application.isPlaying) throw new InvalidOperationException("Stop Play Mode before wiring pools.");
        var original = SceneManager.GetActiveScene();
        if (original.isDirty) EditorSceneManager.SaveScene(original, "Temp/restore/CoinPooling/OriginalSceneCopy.unity", true);
        Folder("Assets/Prefabs/UI/Effects"); Folder("Assets/ScriptableObjects/Pooling");
        var sprite = AssetDatabase.LoadAllAssetsAtPath("Assets/Textures/TTT_UI_Atlas.png").OfType<Sprite>().Single(s => s.name == "Currency_Coin");
        var coinPath = "Assets/Prefabs/UI/Effects/FlyingCoin.prefab";
        var coin = AssetDatabase.LoadAssetAtPath<GameObject>(coinPath);
        if (coin == null)
        {
            var go = new GameObject("FlyingCoin", typeof(RectTransform), typeof(CanvasRenderer), typeof(UnityEngine.UI.Image), typeof(PooledInstance), typeof(CoinPoolLifecycle)); go.layer = 5;
            var rect = (RectTransform)go.transform; rect.sizeDelta = Vector2.one * 62;
            var image = go.GetComponent<UnityEngine.UI.Image>(); image.sprite = sprite; image.preserveAspect = true; image.raycastTarget = false;
            coin = PrefabUtility.SaveAsPrefabAsset(go, coinPath); UnityEngine.Object.DestroyImmediate(go);
        }
        var configPath = "Assets/ScriptableObjects/Pooling/GameplayPoolConfig.asset";
        var config = AssetDatabase.LoadAssetAtPath<PoolConfig>(configPath);
        if (config == null)
        {
            config = ScriptableObject.CreateInstance<PoolConfig>(); AssetDatabase.CreateAsset(config, configPath);
            var serialized = new SerializedObject(config); var entries = serialized.FindProperty("entries"); entries.arraySize = 1;
            var entry = entries.GetArrayElementAtIndex(0); entry.FindPropertyRelative("prefab").objectReferenceValue = coin;
            entry.FindPropertyRelative("prewarmCount").intValue = 12; entry.FindPropertyRelative("maxInactive").intValue = 30; serialized.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.SaveAssetIfDirty(config);
        }
        config.Validate();
        var systemsPath = "Assets/Prefabs/Gameplay/GameplaySystems.prefab";
        var systems = PrefabUtility.LoadPrefabContents(systemsPath);
        try
        {
            var managers = systems.transform.Find("Managers"); if (managers == null) throw new Exception("GameplaySystems Managers missing.");
            var manager = managers.Find("PoolManager");
            if (manager == null) { manager = new GameObject("PoolManager").transform; manager.SetParent(managers, false); }
            var storage = systems.transform.Find("PoolRoot");
            if (storage == null) { storage = new GameObject("PoolRoot").transform; storage.SetParent(systems.transform, false); }
            storage.gameObject.SetActive(false);
            var service = manager.GetComponent<PoolService>(); if (service == null) service = manager.gameObject.AddComponent<PoolService>();
            Ref(service, "config", config); Ref(service, "poolRoot", storage);
            // ExecuteAlways environment previews can appear when loading prefab contents.
            // Preserve the reusable systems prefab without baking generated scene geometry.
            foreach (var environment in systems.GetComponentsInChildren<TTT.Presentation.EnvironmentView>(true))
            {
                if (environment.GeneratedRoot != null) UnityEngine.Object.DestroyImmediate(environment.GeneratedRoot.gameObject);
                Ref(environment, "generatedRoot", null);
            }
            PrefabUtility.SaveAsPrefabAsset(systems, systemsPath);
        }
        finally { PrefabUtility.UnloadPrefabContents(systems); }
        const string hudPath = "Assets/Prefabs/UI/EconomyHUD.prefab";
        var hud = PrefabUtility.LoadPrefabContents(hudPath);
        try { Ref(hud.GetComponent<CoinFlightView>(), "coinPrefab", coin); PrefabUtility.SaveAsPrefabAsset(hud, hudPath); }
        finally { PrefabUtility.UnloadPrefabContents(hud); }
        var gameplay = SceneManager.GetSceneByPath("Assets/Scenes/Gameplay_Scene.unity"); var opened = !gameplay.isLoaded;
        if (opened) gameplay = EditorSceneManager.OpenScene("Assets/Scenes/Gameplay_Scene.unity", OpenSceneMode.Additive);
        try
        {
            var roots = gameplay.GetRootGameObjects();
            var service = roots.SelectMany(r => r.GetComponentsInChildren<PoolService>(true)).Single();
            var flight = roots.SelectMany(r => r.GetComponentsInChildren<CoinFlightView>(true)).Single();
            Ref(flight, "poolService", service); EditorSceneManager.MarkSceneDirty(gameplay); EditorSceneManager.SaveScene(gameplay);
        }
        finally { if (opened) EditorSceneManager.CloseScene(gameplay, true); if (original.IsValid() && original.isLoaded) SceneManager.SetActiveScene(original); }
        return new { prefab = coinPath, config = configPath, prewarm = 12, maxInactive = 30, sceneScoped = true, originalScene = original.path };
    }
}

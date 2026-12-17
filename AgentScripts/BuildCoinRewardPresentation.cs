using System;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using TTT.Data.UI;
using TTT.Gameplay;
using TTT.Gameplay.Economy;
using TTT.UI.Economy;

public static class BuildCoinRewardPresentation
{
    private const string PrefabPath = "Assets/Prefabs/UI/EconomyHUD.prefab";
    private static T Ref<T>(UnityEngine.Object owner, string field) where T : UnityEngine.Object
        => (T)new SerializedObject(owner).FindProperty(field).objectReferenceValue;
    private static void Ref(UnityEngine.Object owner, string field, UnityEngine.Object value)
    {
        var serialized = new SerializedObject(owner); serialized.FindProperty(field).objectReferenceValue = value;
        serialized.ApplyModifiedPropertiesWithoutUndo();
        if (PrefabUtility.IsPartOfPrefabInstance(owner)) PrefabUtility.RecordPrefabInstancePropertyModifications(owner);
    }
    private static T Add<T>(GameObject go) where T : Component => go.GetComponent<T>() ?? go.AddComponent<T>();
    public static object Run()
    {
        if (Application.isPlaying) throw new InvalidOperationException("Stop Play Mode before wiring prefabs.");
        var original = SceneManager.GetActiveScene();
        if (original.isDirty) EditorSceneManager.SaveScene(original, "Temp/restore/CoinRewardFlight/OriginalSceneCopy.unity", true);
        var config = AssetDatabase.LoadAssetAtPath<CoinFlightConfig>("Assets/ScriptableObjects/UI/CoinFlightConfig.asset");
        if (config == null) { config = ScriptableObject.CreateInstance<CoinFlightConfig>(); AssetDatabase.CreateAsset(config, "Assets/ScriptableObjects/UI/CoinFlightConfig.asset"); }
        var sprite = AssetDatabase.LoadAllAssetsAtPath("Assets/Textures/TTT_UI_Atlas.png").OfType<Sprite>().Single(s => s.name == "Currency_Coin");
        var root = PrefabUtility.LoadPrefabContents(PrefabPath);
        try
        {
            var economy = root.GetComponent<EconomyView>(); var coins = root.GetComponentInChildren<CoinsView>(true);
            if (economy == null || coins == null) throw new Exception("Economy prefab is incomplete.");
            var reward = Ref<TMP_Text>(economy, "rewardText");
            var destination = coins.transform.Find("CoinIcon") as RectTransform;
            if (reward == null || destination == null || Ref<TMP_Text>(coins, "amountText") == null) throw new Exception("Reward/Coins UI reference is missing.");
            var origin = reward.transform.Find("RewardCoinOrigin") as RectTransform;
            if (origin == null)
            {
                var go = new GameObject("RewardCoinOrigin", typeof(RectTransform), typeof(CanvasRenderer), typeof(UnityEngine.UI.Image)); go.layer = 5;
                origin = (RectTransform)go.transform; origin.SetParent(reward.transform, false);
                origin.anchorMin = origin.anchorMax = new Vector2(.13f, .5f); origin.anchoredPosition = Vector2.zero; origin.sizeDelta = Vector2.one * 68;
            }
            var image = Add<UnityEngine.UI.Image>(origin.gameObject); image.sprite = sprite; image.raycastTarget = false; image.preserveAspect = true;
            var flightRoot = root.transform.Find("CoinFlightLayer") as RectTransform;
            if (flightRoot == null)
            {
                var go = new GameObject("CoinFlightLayer", typeof(RectTransform), typeof(Canvas)); go.layer = 5;
                flightRoot = (RectTransform)go.transform; flightRoot.SetParent(root.transform, false);
                flightRoot.anchorMin = Vector2.zero; flightRoot.anchorMax = Vector2.one; flightRoot.offsetMin = flightRoot.offsetMax = Vector2.zero;
            }
            var canvas = Add<Canvas>(flightRoot.gameObject); canvas.overrideSorting = true; canvas.sortingOrder = 200;
            var flight = Add<CoinFlightView>(root); var presenter = Add<LevelRewardPresentation>(root);
            Ref(flight, "config", config); Ref(flight, "flightRoot", flightRoot); Ref(flight, "source", origin); Ref(flight, "destination", destination); Ref(flight, "coinSprite", sprite);
            Ref(presenter, "coins", coins); Ref(presenter, "flight", flight);
            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }
        var gameplay = SceneManager.GetSceneByPath("Assets/Scenes/Gameplay_Scene.unity");
        var opened = !gameplay.isLoaded;
        if (opened) gameplay = EditorSceneManager.OpenScene("Assets/Scenes/Gameplay_Scene.unity", OpenSceneMode.Additive);
        try
        {
            var roots = gameplay.GetRootGameObjects();
            var presenter = roots.SelectMany(r => r.GetComponentsInChildren<LevelRewardPresentation>(true)).Single();
            var rewards = roots.SelectMany(r => r.GetComponentsInChildren<LevelRewardController>(true)).Single();
            var board = roots.SelectMany(r => r.GetComponentsInChildren<BoardInteractionController>(true)).Single();
            Ref(presenter, "rewards", rewards); Ref(presenter, "board", board);
            EditorSceneManager.MarkSceneDirty(gameplay); EditorSceneManager.SaveScene(gameplay);
        }
        finally { if (opened) EditorSceneManager.CloseScene(gameplay, true); if (original.IsValid() && original.isLoaded) SceneManager.SetActiveScene(original); }
        AssetDatabase.SaveAssetIfDirty(config);
        return new { prefab = PrefabPath, gameplayWired = true, flightCanvasOrder = 200, originalScenePreserved = original.path };
    }
}

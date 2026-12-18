using System;
using System.Linq;
using DG.Tweening;
using TTT.Data.UI;
using TTT.UI;
using TTT.UI.Animation;
using TTT.UI.Economy;
using TTT.UI.Lives;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class BuildPanelTransitions
{
    static T Field<T>(UnityEngine.Object owner, string field) where T : UnityEngine.Object => (T)new SerializedObject(owner).FindProperty(field).objectReferenceValue;
    static void Ref(UnityEngine.Object obj, string name, UnityEngine.Object value)
    {
        var so = new SerializedObject(obj); so.FindProperty(name).objectReferenceValue = value; so.ApplyModifiedPropertiesWithoutUndo();
        if (PrefabUtility.IsPartOfPrefabInstance(obj)) PrefabUtility.RecordPrefabInstancePropertyModifications(obj);
    }
    static void Refs(UnityEngine.Object obj, string name, params UnityEngine.Object[] values)
    {
        var so = new SerializedObject(obj); var array = so.FindProperty(name); array.arraySize = values.Length;
        for (var i = 0; i < values.Length; i++) array.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
        so.ApplyModifiedPropertiesWithoutUndo(); if (PrefabUtility.IsPartOfPrefabInstance(obj)) PrefabUtility.RecordPrefabInstancePropertyModifications(obj);
    }
    static T Add<T>(GameObject obj) where T : Component { var c = obj.GetComponent<T>(); return c != null ? c : obj.AddComponent<T>(); }
    static UIPanelTweenConfig Profile(string name, float open, float close, float initial)
    {
        var path = "Assets/ScriptableObjects/UI/" + name + ".asset";
        var config = AssetDatabase.LoadAssetAtPath<UIPanelTweenConfig>(path);
        if (config != null) return config;
        config = ScriptableObject.CreateInstance<UIPanelTweenConfig>(); AssetDatabase.CreateAsset(config, path);
        var so = new SerializedObject(config); so.FindProperty("openDuration").floatValue = open; so.FindProperty("closeDuration").floatValue = close;
        so.FindProperty("initialScale").floatValue = initial; so.FindProperty("closeScale").floatValue = .94f;
        so.FindProperty("openEase").intValue = (int)Ease.OutBack; so.FindProperty("closeEase").intValue = (int)Ease.InQuad;
        so.ApplyModifiedPropertiesWithoutUndo(); AssetDatabase.SaveAssetIfDirty(config); return config;
    }
    static UIPanelTween Popup(GameObject overlay, RectTransform panel, UIPanelTweenConfig config)
    {
        if (panel == null) throw new Exception("Popup panel is missing on " + overlay.name);
        var group = Add<CanvasGroup>(overlay); group.alpha = 0; group.interactable = false; group.blocksRaycasts = false;
        var popup = Add<UIPanelTween>(overlay); Ref(popup, "panel", panel); Ref(popup, "config", config);
        overlay.SetActive(false); return popup;
    }
    static void EditPrefab(string path, Action<GameObject> change)
    {
        var root = PrefabUtility.LoadPrefabContents(path);
        try { change(root); PrefabUtility.SaveAsPrefabAsset(root, path); }
        finally { PrefabUtility.UnloadPrefabContents(root); }
    }
    public static object Run()
    {
        if (Application.isPlaying) throw new Exception("Edit Mode only.");
        var original = SceneManager.GetActiveScene();
        if (original.isDirty) EditorSceneManager.SaveScene(original, "Temp/restore/PanelTransitions/OriginalSceneCopy.unity", true);
        var common = Profile("PopupPanelTweenConfig", .26f, .16f, .88f);
        var result = Profile("ResultPanelTweenConfig", .3f, .16f, .84f);
        EditPrefab("Assets/Prefabs/UI/SettingsUI.prefab", root => {
            var popup = root.GetComponentInChildren<UIPanelTween>(true); Ref(popup, "config", common);
        });
        EditPrefab("Assets/Prefabs/UI/LivesHUD.prefab", root => {
            var view = root.GetComponent<LivesView>(); var overlay = Field<GameObject>(view, "popup");
            Ref(view, "popupTween", Popup(overlay, overlay.transform.Find("Panel") as RectTransform, common));
        });
        EditPrefab("Assets/Prefabs/UI/LevelResultUI.prefab", root => {
            var view = root.GetComponent<LevelResultView>(); var overlay = Field<GameObject>(view, "resultRoot");
            var popup = Popup(overlay, Field<RectTransform>(view, "panel"), result); Ref(view, "popup", popup);
            Refs(popup, "companionPanels", Field<RectTransform>(view, "panelShadow"));
        });
        EditPrefab("Assets/Prefabs/UI/EconomyHUD.prefab", root => {
            var view = root.GetComponent<EconomyView>(); var overlay = Field<GameObject>(view, "shopRoot");
            Ref(view, "shopPopup", Popup(overlay, overlay.transform.Find("Panel") as RectTransform, common));
            foreach (var name in new[] { "lostActions", "wonActions" })
            { var group = Add<CanvasGroup>(Field<GameObject>(view, name)); group.alpha = 0; group.interactable = false; group.blocksRaycasts = false; }
        });
        var gameplay = SceneManager.GetSceneByPath("Assets/Scenes/Gameplay_Scene.unity"); var opened = !gameplay.isLoaded;
        if (opened) gameplay = EditorSceneManager.OpenScene("Assets/Scenes/Gameplay_Scene.unity", OpenSceneMode.Additive);
        try
        {
            var roots = gameplay.GetRootGameObjects(); var resultView = roots.SelectMany(r => r.GetComponentsInChildren<LevelResultView>(true)).Single();
            var economy = roots.SelectMany(r => r.GetComponentsInChildren<EconomyView>(true)).Single();
            Refs(Field<UIPanelTween>(resultView, "popup"), "companionGroups", Field<GameObject>(economy, "lostActions").GetComponent<CanvasGroup>(), Field<GameObject>(economy, "wonActions").GetComponent<CanvasGroup>());
            EditorSceneManager.MarkSceneDirty(gameplay); EditorSceneManager.SaveScene(gameplay);
        }
        finally { if (opened) EditorSceneManager.CloseScene(gameplay, true); if (original.IsValid() && original.isLoaded) SceneManager.SetActiveScene(original); }
        var menu = SceneManager.GetSceneByPath("Assets/Scenes/Menu_Scene.unity"); var menuOpened = !menu.isLoaded;
        if (menuOpened) menu = EditorSceneManager.OpenScene("Assets/Scenes/Menu_Scene.unity", OpenSceneMode.Additive);
        try
        {
            var roots = menu.GetRootGameObjects();
            var lives = roots.SelectMany(r => r.GetComponentsInChildren<LivesView>(true)).Single();
            var overlay = Field<GameObject>(lives, "popup");
            Ref(lives, "popupTween", Popup(overlay, overlay.transform.Find("Panel") as RectTransform, common));
            var shop = roots.SelectMany(r => r.GetComponentsInChildren<TTT.UI.Menu.MenuShopView>(true)).Single();
            Ref(Field<UIPanelTween>(shop, "popup"), "config", common);
            EditorSceneManager.MarkSceneDirty(menu); EditorSceneManager.SaveScene(menu);
        }
        finally { if (menuOpened) EditorSceneManager.CloseScene(menu, true); if (original.IsValid() && original.isLoaded) SceneManager.SetActiveScene(original); }
        return new { profiles = new[] { AssetDatabase.GetAssetPath(common), AssetDatabase.GetAssetPath(result) }, panels = new[] { "Settings", "Lives", "Win/Lose", "Gameplay Shop", "Menu Shop (existing tween)" }, originalScenePreserved = original.path };
    }
}

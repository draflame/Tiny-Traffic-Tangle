using System;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using TTT.Level;
using TTT.Gameplay;
using TTT.Gameplay.Boosters;
using TTT.Gameplay.Economy;
using TTT.Gameplay.Lives;
using TTT.Presentation;
using TTT.Presentation.Boosters;
using TTT.Input;
public static class SplitGameplaySystems
{
 static void Ref(UnityEngine.Object owner,string name,UnityEngine.Object value)
 {
  var so=new SerializedObject(owner);var field=so.FindProperty(name);if(field==null)throw new Exception(owner.GetType().Name+"."+name);
  field.objectReferenceValue=value;so.ApplyModifiedPropertiesWithoutUndo();EditorUtility.SetDirty(owner);
  if(PrefabUtility.IsPartOfPrefabInstance(owner))PrefabUtility.RecordPrefabInstancePropertyModifications(owner);
 }
 static GameObject Child(string name,Transform parent)
 {
  var go=new GameObject(name);go.transform.SetParent(parent,false);return go;
 }
 public static object Run()
 {
  if(EditorApplication.isPlaying)throw new Exception("Edit Mode required.");
  var scene=UnityEngine.SceneManagement.SceneManager.GetActiveScene();
  if(scene.path!="Assets/Scenes/Gameplay_Scene.unity")throw new Exception("Open Gameplay first.");
  var old=scene.GetRootGameObjects().Single(g=>g.name=="Level");if(old.activeSelf)throw new Exception("Disable Level before migration.");
  const string prefabPath="Assets/Prefabs/Gameplay/GameplaySystems.prefab";
  if(AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath)!=null)throw new Exception("Already migrated.");
  var systems=new GameObject("GameplaySystems");systems.SetActive(false);
  var managers=Child("Managers",systems.transform);
  var views=Child("Views",systems.transform);
  var boardObject=Child("BoardSystem",managers.transform);
  var targets=new Dictionary<Type,GameObject>();
  void Group(string name,params Type[] types)
  {var target=Child(name,managers.transform);foreach(var type in types)targets[type]=target;}
  foreach(var type in new[]{typeof(LevelSetup),typeof(BoardGenerator),typeof(BoardLayoutController)})targets[type]=boardObject;
  Group("LevelManager",typeof(LevelCatalogLoader));
  Group("BoardManager",typeof(BoardInteractionController),typeof(GameplayPauseController));
  Group("InputManager",typeof(CarPointerInput));
  Group("AnimationManager",typeof(CarMoveAnimator),typeof(CarReturnAnimator),typeof(ShuffleAnimator),typeof(MagnetAnimator));
  Group("BoosterManager",typeof(BoosterController));
  Group("SessionManager",typeof(LevelRewardController),typeof(ReviveController),typeof(LivesGameController));
  Group("EnvironmentManager",typeof(EnvironmentView));
  var map=new Dictionary<UnityEngine.Object,UnityEngine.Object>();
  var components=old.GetComponents<MonoBehaviour>();
  foreach(var original in components)
  {
   if(!targets.TryGetValue(original.GetType(),out var target))throw new Exception("Ungrouped script "+original.GetType().Name);
   var replacement=target.GetComponent(original.GetType())??target.AddComponent(original.GetType());
   EditorUtility.CopySerialized(original,replacement);map[original]=replacement;
  }
  T New<T>() where T:Component=>(T)map[old.GetComponent<T>()];
  var setup=New<LevelSetup>();var generator=New<BoardGenerator>();var layout=New<BoardLayoutController>();
  var board=New<BoardInteractionController>();var movement=New<CarMoveAnimator>();
  Ref(board,"generator",generator);Ref(board,"layout",layout);Ref(board,"moveAnimator",movement);
  Ref(New<LevelCatalogLoader>(),"generator",generator);
  Ref(movement,"setup",setup);
  Ref(New<GameplayPauseController>(),"board",board);
  Ref(New<LivesGameController>(),"board",board);
  Ref(New<LevelRewardController>(),"board",board);
  Ref(New<ReviveController>(),"board",board);Ref(New<ReviveController>(),"animator",New<CarReturnAnimator>());
  var booster=New<BoosterController>();Ref(booster,"board",board);Ref(booster,"returnAnimator",New<CarReturnAnimator>());Ref(booster,"shuffleAnimator",New<ShuffleAnimator>());Ref(booster,"magnetAnimator",New<MagnetAnimator>());
  Ref(New<EnvironmentView>(),"setup",setup);Ref(New<EnvironmentView>(),"layout",layout);
  // Remap every serialized scene reference, including prefab UI overrides, without recreating UI.
  var remapped=0;
  foreach(var component in scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Component>(true)).Where(c=>c!=null&&!(c is Transform)))
  {
   var so=new SerializedObject(component);var p=so.GetIterator();bool changed=false;
   while(p.Next(true))
    if(p.propertyType==SerializedPropertyType.ObjectReference && p.objectReferenceValue!=null && map.TryGetValue(p.objectReferenceValue,out var replacement))
    {p.objectReferenceValue=replacement;changed=true;remapped++;}
   if(changed)
   {
    so.ApplyModifiedPropertiesWithoutUndo();EditorUtility.SetDirty(component);
    if(PrefabUtility.IsPartOfPrefabInstance(component))PrefabUtility.RecordPrefabInstancePropertyModifications(component);
   }
  }
  setup.BoardRoot.SetParent(views.transform,true);
  // Navigation stays intact; UI retains its references to the same controller object.
  var flow=scene.GetRootGameObjects().Single(g=>g.name=="SceneFlow");flow.transform.SetParent(managers.transform,true);flow.name="SceneManager";
  generator.Clear();
  var environment=New<EnvironmentView>();
  if(environment.GeneratedRoot!=null){UnityEngine.Object.DestroyImmediate(environment.GeneratedRoot.gameObject);Ref(environment,"generatedRoot",null);}
  var queue=board.QueueView;queue.Clear();
  var cameraRef=new SerializedObject(New<CarPointerInput>()).FindProperty("inputCamera").objectReferenceValue;
  var envCamera=new SerializedObject(environment).FindProperty("targetCamera").objectReferenceValue;
  var inventoryRef=new SerializedObject(booster).FindProperty("inventoryHost").objectReferenceValue;
  Ref(New<CarPointerInput>(),"inputCamera",null);Ref(environment,"targetCamera",null);Ref(booster,"inventoryHost",null);
  foreach(var original in components.Reverse())UnityEngine.Object.DestroyImmediate(original);
  UnityEngine.Object.DestroyImmediate(old);
  if(!AssetDatabase.IsValidFolder("Assets/Prefabs/Gameplay"))AssetDatabase.CreateFolder("Assets/Prefabs","Gameplay");
  // Save the reusable prefab without a baked map or generated queue slots.
  var prefab=PrefabUtility.SaveAsPrefabAssetAndConnect(systems,prefabPath,InteractionMode.AutomatedAction);
  prefab.SetActive(true);EditorUtility.SetDirty(prefab);PrefabUtility.SavePrefabAsset(prefab);
  systems.SetActive(true);
  Ref(NewComponent<CarPointerInput>(systems),"inputCamera",cameraRef);
  Ref(NewComponent<EnvironmentView>(systems),"targetCamera",envCamera);
  Ref(NewComponent<BoosterController>(systems),"inventoryHost",inventoryRef);
  NewComponent<BoardGenerator>(systems).Generate();
  EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();
  Selection.activeGameObject=systems;
  return new {prefab=prefabPath,groups=managers.transform.Cast<Transform>().Select(t=>new {t.name,scripts=t.GetComponents<MonoBehaviour>().Select(c=>c.GetType().Name).ToArray()}).ToArray(),remapped};
 }
 static T NewComponent<T>(GameObject root)where T:Component=>root.GetComponentInChildren<T>(true);
}


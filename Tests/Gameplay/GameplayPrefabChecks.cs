using System;
using System.Linq;
using UnityEngine;
using UnityEditor;
using TTT.Gameplay;
using TTT.Gameplay.Boosters;
using TTT.Gameplay.Economy;
using TTT.Gameplay.Lives;
using TTT.Level;
using TTT.Presentation;
using TTT.Presentation.Boosters;
using TTT.Input;
public static class GameplayPrefabChecks
{
 public static object Run()
 {
  var checks=0;void Check(bool value,string text){if(!value)throw new Exception(text);checks++;}
  var root=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Gameplay/GameplaySystems.prefab");
  Check(root!=null&&root.activeSelf,"Prefab missing/inactive");
  T Get<T>()where T:Component=>root.GetComponentInChildren<T>(true);
  bool Has(UnityEngine.Object owner,string field)=>new SerializedObject(owner).FindProperty(field).objectReferenceValue!=null;
  Check(root.GetComponent<MonoBehaviour>()==null,"Root should stay a plain hierarchy container");
  Check(root.GetComponentsInChildren<CarView>(true).Length==0,"Prefab includes baked map cars");
  Check(root.GetComponentsInChildren<Transform>(true).All(t=>!t.name.StartsWith("Generated")),"Prefab includes generated preview");
  Check(root.GetComponentsInChildren<Transform>(true).All(t=>t.GetComponents<MonoBehaviour>().Length<=4),"Manager group is overloaded");
  foreach(var pair in new[]{("generator",(UnityEngine.Object)Get<BoardInteractionController>()),("layout",Get<BoardInteractionController>()),("moveAnimator",Get<BoardInteractionController>()),("generator",Get<LevelCatalogLoader>()),("board",Get<GameplayPauseController>()),("board",Get<BoosterController>()),("returnAnimator",Get<BoosterController>()),("shuffleAnimator",Get<BoosterController>()),("magnetAnimator",Get<BoosterController>()),("board",Get<LivesGameController>()),("board",Get<ReviveController>()),("animator",Get<ReviveController>()),("board",Get<LevelRewardController>()),("setup",Get<CarMoveAnimator>()),("setup",Get<EnvironmentView>()),("layout",Get<EnvironmentView>()),("controller",Get<CarPointerInput>())})
   Check(Has(pair.Item2,pair.Item1),"Missing "+pair.Item2.GetType().Name+"."+pair.Item1);
  foreach(var component in root.GetComponentsInChildren<Component>(true).Where(c=>c!=null))
  {
   var p=new SerializedObject(component).GetIterator();
   while(p.Next(true))if(p.propertyType==SerializedPropertyType.ObjectReference)
   {
    var value=p.objectReferenceValue;var target=value as GameObject;var c=value as Component;if(c!=null)target=c.gameObject;
    if(target!=null)Check(target.transform==root.transform||target.transform.IsChildOf(root.transform),"External scene dependency "+component.GetType().Name+"."+p.propertyPath);
   }
  }
  Check(Get<LevelSetup>().gameObject==Get<BoardGenerator>().gameObject,"BoardSystem local dependency");
  Check(Get<CarMoveAnimator>().gameObject==Get<CarReturnAnimator>().gameObject,"AnimationManager local dependency");
  Check(Get<BoardInteractionController>().gameObject!=Get<BoosterController>().gameObject,"Booster did not split");
  Check(root.GetComponentsInChildren<Transform>(true).Sum(t=>GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject))==0,"Missing script");
  Debug.Log("TTT Gameplay prefab checks passed: "+checks);
  return new{checks,objects=root.GetComponentsInChildren<Transform>(true).Length,groups=root.transform.Find("Managers").childCount};
 }
}

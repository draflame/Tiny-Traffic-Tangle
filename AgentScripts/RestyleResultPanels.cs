using System;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using TMPro;
using TTT.UI;
using TTT.UI.Layout;
using TTT.UI.Animation;
using TTT.UI.Economy;
using TTT.Data.UI;
public static class RestyleResultPanels
{
 static Sprite[] sprites;
 static UIButtonTweenConfig buttonConfig;
 static void Ref(UnityEngine.Object owner,string field,UnityEngine.Object value)
 {
  var so=new SerializedObject(owner);var p=so.FindProperty(field);if(p==null)throw new Exception(owner.name+"."+field);
  p.objectReferenceValue=value;so.ApplyModifiedPropertiesWithoutUndo();
  if(PrefabUtility.IsPartOfPrefabInstance(owner))PrefabUtility.RecordPrefabInstancePropertyModifications(owner);
 }
 static T Field<T>(UnityEngine.Object owner,string field)where T:UnityEngine.Object=>(T)new SerializedObject(owner).FindProperty(field).objectReferenceValue;
 static void Anchors(RectTransform rect,Vector2 min,Vector2 max)
 {
  rect.anchorMin=min;rect.anchorMax=max;rect.pivot=new Vector2(.5f,.5f);rect.offsetMin=rect.offsetMax=Vector2.zero;rect.localScale=Vector3.one;
 }
 static void StyleLabel(TMP_Text text,int max,int min=24)
 {
  text.color=Color.white;text.enableAutoSizing=true;text.fontSize=max;text.fontSizeMax=max;text.fontSizeMin=min;text.raycastTarget=false;text.alignment=TextAlignmentOptions.Center;
 }
 static void StyleButton(UnityEngine.UI.Button button,string spriteName)
 {
  var image=button.GetComponent<UnityEngine.UI.Image>();image.sprite=sprites.Single(s=>s.name==spriteName);image.color=Color.white;image.type=UnityEngine.UI.Image.Type.Sliced;image.preserveAspect=false;
  button.targetGraphic=image;var colors=button.colors;colors.normalColor=colors.highlightedColor=colors.selectedColor=Color.white;colors.pressedColor=new Color(.85f,.85f,.85f,1);button.colors=colors;
  var tween=button.GetComponent<UIButtonTween>()??button.gameObject.AddComponent<UIButtonTween>();Ref(tween,"visualTarget",button.transform);Ref(tween,"config",buttonConfig);
  var label=button.GetComponentInChildren<TMP_Text>(true);if(label!=null){Anchors((RectTransform)label.transform,Vector2.zero,Vector2.one);((RectTransform)label.transform).offsetMin=new Vector2(25,12);((RectTransform)label.transform).offsetMax=new Vector2(-25,-12);StyleLabel(label,36);}
 }
 public static object Run()
 {
  if(EditorApplication.isPlaying)throw new Exception("Stop Play Mode first.");
  var scene=UnityEngine.SceneManagement.SceneManager.GetActiveScene();
  if(scene.path!="Assets/Scenes/Gameplay_Scene.unity")
  {
   if(scene.isDirty)throw new Exception("Save the open scene before changing scenes.");
   scene=EditorSceneManager.OpenScene("Assets/Scenes/Gameplay_Scene.unity");
  }
  System.IO.Directory.CreateDirectory("Temp/ResultPanelBackup");
  foreach(var file in new[]{"LevelResultUI","EconomyHUD"})
  {
   var backup="Temp/ResultPanelBackup/"+file+".prefab";
   if(!System.IO.File.Exists(backup))System.IO.File.Copy("Assets/Prefabs/UI/"+file+".prefab",backup);
  }
  EditorSceneManager.SaveScene(scene,"Temp/ResultPanelBackup/Gameplay_before.unity",true);
  sprites=AssetDatabase.LoadAllAssetsAtPath("Assets/Textures/TTT_UI_Atlas.png").OfType<Sprite>().ToArray();
  buttonConfig=AssetDatabase.LoadAssetAtPath<UIButtonTweenConfig>("Assets/ScriptableObjects/UI/UIButtonTweenConfig.asset");
  var win=AssetDatabase.LoadAllAssetsAtPath("Assets/Textures/TTT_Panel_Win.png").OfType<Sprite>().Single();
  var lose=AssetDatabase.LoadAllAssetsAtPath("Assets/Textures/TTT_Panel_Lose.png").OfType<Sprite>().Single();
  var result=PrefabUtility.LoadPrefabContents("Assets/Prefabs/UI/LevelResultUI.prefab");
  try
  {
   var view=result.GetComponent<LevelResultView>();var overlay=Field<GameObject>(view,"resultRoot");var panel=Field<RectTransform>(view,"panel");
   Anchors((RectTransform)overlay.transform,Vector2.zero,Vector2.one);
   var dim=overlay.GetComponent<UnityEngine.UI.Image>();if(dim!=null){dim.color=new Color(.015f,.025f,.06f,.68f);dim.raycastTarget=false;}
   panel.anchorMin=panel.anchorMax=panel.pivot=new Vector2(.5f,.5f);panel.anchoredPosition=Vector2.zero;panel.sizeDelta=new Vector2(880,1100);
   panel.GetComponent<UnityEngine.UI.Image>().enabled=false;
   var fillRect=panel.Find("ContentBacking") as RectTransform;
   if(fillRect==null){var go=new GameObject("ContentBacking",typeof(RectTransform),typeof(UnityEngine.UI.Image));fillRect=(RectTransform)go.transform;fillRect.SetParent(panel,false);}
   Anchors(fillRect,new Vector2(.075f,.105f),new Vector2(.925f,.82f));
   var fill=fillRect.GetComponent<UnityEngine.UI.Image>();fill.sprite=AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");fill.type=UnityEngine.UI.Image.Type.Sliced;fill.pixelsPerUnitMultiplier=.25f;fill.color=new Color(1,.94f,.8f,1);fill.raycastTarget=false;Ref(view,"panelFill",fill);
   var artRect=panel.Find("Artwork") as RectTransform;
   if(artRect==null){var go=new GameObject("Artwork",typeof(RectTransform),typeof(UnityEngine.UI.Image));artRect=(RectTransform)go.transform;artRect.SetParent(panel,false);}
   Anchors(artRect,Vector2.zero,Vector2.one);artRect.SetAsFirstSibling();fillRect.SetSiblingIndex(1);
   var image=artRect.GetComponent<UnityEngine.UI.Image>();image.sprite=win;image.color=Color.white;image.type=UnityEngine.UI.Image.Type.Simple;image.preserveAspect=true;image.raycastTarget=true;
   Ref(view,"panelBackground",image);Ref(view,"winPanel",win);Ref(view,"losePanel",lose);
   var so=new SerializedObject(view);so.FindProperty("winColor").colorValue=new Color(.035f,.12f,.22f,1);so.FindProperty("loseColor").colorValue=Color.white;so.ApplyModifiedPropertiesWithoutUndo();
   var shadow=Field<RectTransform>(view,"panelShadow");if(shadow!=null)shadow.gameObject.SetActive(false);
   var title=Field<TMP_Text>(view,"title");Anchors((RectTransform)title.transform,new Vector2(.18f,.835f),new Vector2(.82f,.97f));StyleLabel(title,58,30);
   var message=Field<TMP_Text>(view,"message");Anchors((RectTransform)message.transform,new Vector2(.13f,.63f),new Vector2(.87f,.79f));StyleLabel(message,35,25);
   message.color=new Color(.035f,.12f,.22f,1);
   var next=Field<UnityEngine.UI.Button>(view,"nextLevelButton");StyleButton(next,"Button_BlankGreen");Anchors((RectTransform)next.transform,new Vector2(.16f,.225f),new Vector2(.84f,.325f));
   var replay=Field<UnityEngine.UI.Button>(view,"replayButton");StyleButton(replay,"Button_BlankBlue");Anchors((RectTransform)replay.transform,new Vector2(.16f,.09f),new Vector2(.84f,.19f));
   var anchor=panel.Find("EconomyActionsAnchor") as RectTransform;
   if(anchor==null){var go=new GameObject("EconomyActionsAnchor",typeof(RectTransform));go.layer=5;anchor=(RectTransform)go.transform;anchor.SetParent(panel,false);}
   Anchors(anchor,new Vector2(.13f,.365f),new Vector2(.87f,.605f));
   foreach(var t in result.GetComponentsInChildren<Transform>(true))t.gameObject.layer=5;
   overlay.SetActive(false);PrefabUtility.SaveAsPrefabAsset(result,"Assets/Prefabs/UI/LevelResultUI.prefab");
  }
  finally{PrefabUtility.UnloadPrefabContents(result);}
  var economy=PrefabUtility.LoadPrefabContents("Assets/Prefabs/UI/EconomyHUD.prefab");
  try
  {
   var view=economy.GetComponent<EconomyView>();var lost=Field<GameObject>(view,"lostActions").GetComponent<RectTransform>();var won=Field<GameObject>(view,"wonActions").GetComponent<RectTransform>();
   var layout=economy.GetComponent<ResultActionsLayout>()??economy.AddComponent<ResultActionsLayout>();Ref(layout,"lostActions",lost);Ref(layout,"wonActions",won);
   var revive=Field<UnityEngine.UI.Button>(view,"reviveButton");StyleButton(revive,"Button_BlankGreen");Anchors((RectTransform)revive.transform,new Vector2(.02f,.1f),new Vector2(.98f,.9f));StyleLabel(Field<TMP_Text>(view,"reviveText"),29,23);
   var reward=Field<TMP_Text>(view,"rewardText");Anchors((RectTransform)reward.transform,new Vector2(.02f,.40f),new Vector2(.98f,1f));StyleLabel(reward,44,25);
   var retry=Field<UnityEngine.UI.Button>(view,"retryRewardButton");StyleButton(retry,"Button_BlankGreen");Anchors((RectTransform)retry.transform,new Vector2(.12f,0f),new Vector2(.88f,.34f));
   PrefabUtility.SaveAsPrefabAsset(economy,"Assets/Prefabs/UI/EconomyHUD.prefab");
  }
  finally{PrefabUtility.UnloadPrefabContents(economy);}
  var sceneResult=UnityEngine.Object.FindFirstObjectByType<LevelResultView>(FindObjectsInactive.Include);
  var sceneEconomy=UnityEngine.Object.FindFirstObjectByType<EconomyView>(FindObjectsInactive.Include);
  var scenePanel=Field<RectTransform>(sceneResult,"panel");
  Ref(sceneEconomy.GetComponent<ResultActionsLayout>(),"target",scenePanel.Find("EconomyActionsAnchor"));
  EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();
  Selection.activeObject=null;
  return new{win=win.name,lose=lose.name,callbacksPreserved=true,economyDocked=true};
 }
}


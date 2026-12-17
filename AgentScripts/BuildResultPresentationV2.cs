using System;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using TMPro;
using TTT.UI;
using TTT.UI.Animation;
using TTT.UI.Economy;
using TTT.UI.Layout;
using TTT.UI.Menu;
using TTT.Data.UI;
using TTT.Navigation;
public static class BuildResultPresentationV2
{
 static TMP_FontAsset font;static Material bodyMaterial,headerMaterial;static UIButtonTweenConfig buttonConfig;
 static readonly Color Ink=new Color(.035f,.1f,.19f,1);
 static void Folder(string path){if(AssetDatabase.IsValidFolder(path))return;var i=path.LastIndexOf('/');Folder(path.Substring(0,i));AssetDatabase.CreateFolder(path.Substring(0,i),path.Substring(i+1));}
 static Sprite Sprite(string file)=>AssetDatabase.LoadAllAssetsAtPath(file).OfType<Sprite>().Single();
 static T Field<T>(UnityEngine.Object o,string name)where T:UnityEngine.Object=>(T)new SerializedObject(o).FindProperty(name).objectReferenceValue;
 static void Ref(UnityEngine.Object o,string field,UnityEngine.Object value){var so=new SerializedObject(o);var p=so.FindProperty(field);if(p==null)throw new Exception(o.name+"."+field);p.objectReferenceValue=value;so.ApplyModifiedPropertiesWithoutUndo();if(PrefabUtility.IsPartOfPrefabInstance(o))PrefabUtility.RecordPrefabInstancePropertyModifications(o);}
 static RectTransform Rect(string name,Transform parent)
 {
  var existing=parent.Find(name) as RectTransform;if(existing!=null)return existing;
  var go=new GameObject(name,typeof(RectTransform));go.layer=5;var r=(RectTransform)go.transform;r.SetParent(parent,false);return r;
 }
 static void Anchors(RectTransform r,float x0,float y0,float x1,float y1){r.anchorMin=new Vector2(x0,y0);r.anchorMax=new Vector2(x1,y1);r.pivot=new Vector2(.5f,.5f);r.offsetMin=r.offsetMax=Vector2.zero;r.localScale=Vector3.one;}
 static UnityEngine.UI.Image Image(RectTransform r,Sprite sprite=null)
 {
  var image=r.GetComponent<UnityEngine.UI.Image>()??r.gameObject.AddComponent<UnityEngine.UI.Image>();image.sprite=sprite;image.color=Color.white;image.raycastTarget=false;image.preserveAspect=true;return image;
 }
 static Material FontMaterial(string path,float outline)
 {
  var material=AssetDatabase.LoadAssetAtPath<Material>(path);
  if(material==null){material=new Material(font.material);AssetDatabase.CreateAsset(material,path);}
  material.SetFloat("_OutlineWidth",outline);material.SetColor("_OutlineColor",Ink);material.SetFloat("_FaceDilate",0);
  EditorUtility.SetDirty(material);return material;
 }
 static void Text(TMP_Text t,int max,bool outlined=false,int min=24)
 {
  t.font=font;t.fontSharedMaterial=outlined?headerMaterial:bodyMaterial;t.color=outlined?Color.white:Ink;
  t.fontStyle=FontStyles.Normal;t.fontSize=max;t.fontSizeMax=max;t.fontSizeMin=min;t.enableAutoSizing=true;t.raycastTarget=false;t.alignment=TextAlignmentOptions.Center;
 }
 static UnityEngine.UI.Button Button(RectTransform r,Sprite sprite)
 {
  var image=Image(r,sprite);image.raycastTarget=true;image.type=UnityEngine.UI.Image.Type.Simple;
  var button=r.GetComponent<UnityEngine.UI.Button>()??r.gameObject.AddComponent<UnityEngine.UI.Button>();button.targetGraphic=image;
  var colors=button.colors;colors.normalColor=colors.highlightedColor=colors.selectedColor=Color.white;colors.pressedColor=new Color(.8f,.8f,.8f,1);colors.disabledColor=new Color(.42f,.42f,.42f,.6f);button.colors=colors;
  var tween=r.GetComponent<UIButtonTween>()??r.gameObject.AddComponent<UIButtonTween>();Ref(tween,"visualTarget",r);Ref(tween,"config",buttonConfig);
  if(r.GetComponent<UIButtonAudio>()==null)r.gameObject.AddComponent<UIButtonAudio>();
  var le=r.GetComponent<UnityEngine.UI.LayoutElement>()??r.gameObject.AddComponent<UnityEngine.UI.LayoutElement>();le.preferredWidth=160;le.preferredHeight=160;
  r.sizeDelta=new Vector2(160,160);
  foreach(var label in r.GetComponentsInChildren<TMP_Text>(true)){Text(label,32,true);label.text=r.name.Contains("Replay")?"REPLAY":"NEXT";label.gameObject.SetActive(false);}
  return button;
 }
 static GameObject ButtonAsset(string name,Sprite sprite)
 {
  var root=new GameObject(name,typeof(RectTransform));root.layer=5;Button((RectTransform)root.transform,sprite);
  var prefab=PrefabUtility.SaveAsPrefabAsset(root,"Assets/Prefabs/UI/Results/"+name+".prefab");UnityEngine.Object.DestroyImmediate(root);return prefab;
 }
 static void TitleAsset(string word)
 {
  var root=new GameObject("ResultTitle_"+word,typeof(RectTransform),typeof(TextMeshProUGUI));root.layer=5;((RectTransform)root.transform).sizeDelta=new Vector2(600,160);
  var text=root.GetComponent<TMP_Text>();Text(text,100,true,48);text.text=word;PrefabUtility.SaveAsPrefabAsset(root,"Assets/Prefabs/UI/Results/ResultTitle_"+word+".prefab");UnityEngine.Object.DestroyImmediate(root);
 }
 static void CleanPanel(RectTransform panel,Sprite frame,Color fillColor)
 {
  var original=panel.GetComponent<UnityEngine.UI.Image>();if(original!=null)original.enabled=false;
  var fillRect=Rect("CleanSurface",panel);Anchors(fillRect,.065f,.045f,.935f,.955f);
  var fill=Image(fillRect,AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd"));fill.type=UnityEngine.UI.Image.Type.Sliced;fill.pixelsPerUnitMultiplier=.07f;fill.color=fillColor;fill.preserveAspect=false;
  var frameRect=Rect("CleanFrame",panel);Anchors(frameRect,0,0,1,1);var image=Image(frameRect,frame);image.type=UnityEngine.UI.Image.Type.Sliced;image.preserveAspect=false;image.raycastTarget=true;
  fillRect.SetAsFirstSibling();frameRect.SetSiblingIndex(1);
 }
 public static object Run()
 {
  if(EditorApplication.isPlaying)throw new Exception("Edit Mode only.");
  var scene=UnityEngine.SceneManagement.SceneManager.GetActiveScene();
  if(scene.isDirty)throw new Exception("Save your open scene first.");
  font=AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Fonts/ICIELCADENA SDF.asset");
  if(font==null)throw new Exception("ICIELCADENA font is missing.");
  Folder("Assets/Materials/UI");Folder("Assets/Prefabs/UI/Results");
  bodyMaterial=FontMaterial("Assets/Materials/UI/ICIELCADENA_ResultBody.mat",0);
  headerMaterial=FontMaterial("Assets/Materials/UI/ICIELCADENA_ResultHeading.mat",.16f);
  buttonConfig=AssetDatabase.LoadAssetAtPath<UIButtonTweenConfig>("Assets/ScriptableObjects/UI/UIButtonTweenConfig.asset");
  var winFrame=Sprite("Assets/Textures/TTT_Panel_Win.png");var loseFrame=Sprite("Assets/Textures/TTT_Panel_Lose.png");
  var nextSprite=Sprite("Assets/Textures/Results/TTT_Button_Next.png");var homeSprite=Sprite("Assets/Textures/TTT_Button_Home.png");var replaySprite=Sprite("Assets/Textures/TTT_Button_Restart.png");
  var homePrefab=ButtonAsset("ResultButton_Home",homeSprite);ButtonAsset("ResultButton_Replay",replaySprite);ButtonAsset("ResultButton_Next",nextSprite);
  TitleAsset("WIN");TitleAsset("LOSE");
  const string skinPath="Assets/ScriptableObjects/UI/ResultVisualConfig.asset";
  var skin=AssetDatabase.LoadAssetAtPath<ResultVisualConfig>(skinPath);
  if(skin==null){skin=ScriptableObject.CreateInstance<ResultVisualConfig>();AssetDatabase.CreateAsset(skin,skinPath);}
  Ref(skin,"font",font);Ref(skin,"winFrame",winFrame);Ref(skin,"loseFrame",loseFrame);
  Ref(skin,"winRibbon",Sprite("Assets/Textures/Results/TTT_Ribbon_Win.png"));Ref(skin,"loseRibbon",Sprite("Assets/Textures/Results/TTT_Ribbon_Lose.png"));
  Ref(skin,"winIllustration",Sprite("Assets/Textures/Results/TTT_Illustration_Win.png"));Ref(skin,"loseIllustration",Sprite("Assets/Textures/Results/TTT_Illustration_Lose.png"));
  var root=PrefabUtility.LoadPrefabContents("Assets/Prefabs/UI/LevelResultUI.prefab");
  try
  {
   var view=root.GetComponent<LevelResultView>();var panel=Field<RectTransform>(view,"panel");Ref(view,"visualConfig",skin);
   var sourceImage=panel.GetComponent<UnityEngine.UI.Image>();if(sourceImage!=null)sourceImage.enabled=false;
   var oldFill=Field<UnityEngine.UI.Image>(view,"panelFill");var art=Field<UnityEngine.UI.Image>(view,"panelBackground");
   Anchors((RectTransform)oldFill.transform,.065f,.045f,.935f,.955f);oldFill.sprite=AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");oldFill.type=UnityEngine.UI.Image.Type.Sliced;oldFill.pixelsPerUnitMultiplier=.07f;oldFill.color=skin.Background(true);oldFill.raycastTarget=false;
   Anchors((RectTransform)art.transform,0,0,1,1);art.sprite=winFrame;art.type=UnityEngine.UI.Image.Type.Sliced;art.preserveAspect=false;oldFill.transform.SetAsFirstSibling();art.transform.SetSiblingIndex(1);
   var ribbonRect=Rect("ResultRibbon",panel);Anchors(ribbonRect,.035f,.86f,.965f,1.075f);var ribbon=Image(ribbonRect,skin.Ribbon(true));Ref(view,"ribbonImage",ribbon);
   var ribbonBacking=Rect("RibbonUnderlay",panel);Anchors(ribbonBacking,.035f,.86f,.965f,1.075f);
   var solidRect=Rect("Solid",ribbonBacking);Anchors(solidRect,.16f,.12f,.84f,.90f);
   var ribbonFill=Image(solidRect,AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd"));ribbonFill.type=UnityEngine.UI.Image.Type.Sliced;ribbonFill.pixelsPerUnitMultiplier=.1f;ribbonFill.color=skin.RibbonBackground(true);Ref(view,"ribbonFill",ribbonFill);
   ribbonBacking.SetSiblingIndex(ribbonRect.GetSiblingIndex());
   var title=Field<TMP_Text>(view,"title");title.transform.SetParent(ribbonRect,false);Anchors((RectTransform)title.transform,.18f,.10f,.82f,.92f);Text(title,100,true,48);title.text="WIN";
   var illRect=Rect("ResultIllustration",panel);Anchors(illRect,.18f,.59f,.82f,.86f);Ref(view,"illustrationImage",Image(illRect,skin.Illustration(true)));
   var message=Field<TMP_Text>(view,"message");Anchors((RectTransform)message.transform,.14f,.47f,.86f,.58f);Text(message,39,false,26);message.text="Parking lot cleared!";
   var statusRect=Rect("Status",panel);Anchors(statusRect,.12f,.245f,.88f,.30f);var status=statusRect.GetComponent<TMP_Text>()??statusRect.gameObject.AddComponent<TextMeshProUGUI>();Text(status,26,false,20);status.color=new Color(.65f,.07f,.06f,1);status.text="";Ref(view,"statusText",status);
   var row=Rect("NavigationRow",panel);Anchors(row,.10f,.075f,.90f,.235f);
   var layout=row.GetComponent<UnityEngine.UI.HorizontalLayoutGroup>()??row.gameObject.AddComponent<UnityEngine.UI.HorizontalLayoutGroup>();layout.childAlignment=TextAnchor.MiddleCenter;layout.childControlWidth=layout.childControlHeight=false;layout.childForceExpandWidth=layout.childForceExpandHeight=false;layout.spacing=48;
   var home=row.Find("ResultButton_Home")?.GetComponent<UnityEngine.UI.Button>();
   if(home==null)home=((GameObject)PrefabUtility.InstantiatePrefab(homePrefab,row)).GetComponent<UnityEngine.UI.Button>();
   var replay=Field<UnityEngine.UI.Button>(view,"replayButton");replay.transform.SetParent(row,false);Button((RectTransform)replay.transform,replaySprite);
   var next=Field<UnityEngine.UI.Button>(view,"nextLevelButton");next.transform.SetParent(row,false);Button((RectTransform)next.transform,nextSprite);next.gameObject.SetActive(true);
   home.transform.SetSiblingIndex(0);replay.transform.SetSiblingIndex(1);next.transform.SetSiblingIndex(2);Ref(view,"homeButton",home);
   var anchor=panel.Find("EconomyActionsAnchor") as RectTransform;Anchors(anchor,.14f,.32f,.86f,.46f);
   var so=new SerializedObject(view);so.FindProperty("winColor").colorValue=Color.white;so.FindProperty("loseColor").colorValue=Color.white;so.FindProperty("maxPanelWidth").floatValue=860;so.ApplyModifiedPropertiesWithoutUndo();
   foreach(var t in root.GetComponentsInChildren<Transform>(true))t.gameObject.layer=5;
   PrefabUtility.SaveAsPrefabAsset(root,"Assets/Prefabs/UI/LevelResultUI.prefab");
  }
  finally{PrefabUtility.UnloadPrefabContents(root);}
  root=PrefabUtility.LoadPrefabContents("Assets/Prefabs/UI/EconomyHUD.prefab");
  try
  {
   var view=root.GetComponent<EconomyView>();var lost=Field<GameObject>(view,"lostActions");var won=Field<GameObject>(view,"wonActions");
   var revive=Field<UnityEngine.UI.Button>(view,"reviveButton");Anchors((RectTransform)revive.transform,.025f,.30f,.975f,1);
   var reviveText=Field<TMP_Text>(view,"reviveText");Text(reviveText,34,true,24);reviveText.text="REVIVE";
   var hintRect=Rect("ReviveHint",lost.transform);Anchors(hintRect,.02f,0,.98f,.27f);var hint=hintRect.GetComponent<TMP_Text>()??hintRect.gameObject.AddComponent<TextMeshProUGUI>();Text(hint,25,false,21);hint.text="Return 3 cars to the board";Ref(view,"reviveHintText",hint);
   var reward=Field<TMP_Text>(view,"rewardText");Anchors((RectTransform)reward.transform,.05f,.32f,.95f,1);Text(reward,56,false,27);
   var retry=Field<UnityEngine.UI.Button>(view,"retryRewardButton");Anchors((RectTransform)retry.transform,.16f,-.05f,.84f,.35f);Text(retry.GetComponentInChildren<TMP_Text>(true),27,true,22);
   PrefabUtility.SaveAsPrefabAsset(root,"Assets/Prefabs/UI/EconomyHUD.prefab");
  }
  finally{PrefabUtility.UnloadPrefabContents(root);}
  root=PrefabUtility.LoadPrefabContents("Assets/Prefabs/UI/SettingsUI.prefab");
  try
  {
   var panel=root.transform.Find("SettingsOverlay/Panel") as RectTransform;CleanPanel(panel,Sprite("Assets/Textures/TTT_Panel_Settings.png"),new Color(.83f,.95f,1,1));
   foreach(var text in root.GetComponentsInChildren<TMP_Text>(true))Text(text,Mathf.RoundToInt(text.fontSizeMax),text.GetComponentInParent<UnityEngine.UI.Button>(true)!=null,Mathf.RoundToInt(text.fontSizeMin));
   var title=panel.Find("Title").GetComponent<TMP_Text>();Text(title,62,true,40);title.text="SETTINGS";
   ((RectTransform)title.transform).anchoredPosition=new Vector2(0,400);
   ((RectTransform)panel.Find("HomeButton")).anchoredPosition=new Vector2(0,-352);
   var homeHint=(RectTransform)panel.Find("HomeHint");homeHint.anchoredPosition=new Vector2(0,-430);homeHint.sizeDelta=new Vector2(680,40);
   PrefabUtility.SaveAsPrefabAsset(root,"Assets/Prefabs/UI/SettingsUI.prefab");
  }
  finally{PrefabUtility.UnloadPrefabContents(root);}
  AssetDatabase.SaveAssets();
  if(scene.path!="Assets/Scenes/Gameplay_Scene.unity")scene=EditorSceneManager.OpenScene("Assets/Scenes/Gameplay_Scene.unity");
  var sceneView=UnityEngine.Object.FindFirstObjectByType<LevelResultView>(FindObjectsInactive.Include);
  var presenter=sceneView.GetComponent<LevelResultPresenter>();Ref(presenter,"sceneFlow",UnityEngine.Object.FindFirstObjectByType<SceneFlowController>());
  var economyView=UnityEngine.Object.FindFirstObjectByType<EconomyView>(FindObjectsInactive.Include);Ref(economyView,"resultView",sceneView);
  EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
  var menu=EditorSceneManager.OpenScene("Assets/Scenes/Menu_Scene.unity");
  var shop=UnityEngine.Object.FindFirstObjectByType<MenuShopView>(FindObjectsInactive.Include);
  if(shop!=null)
  {
   var popup=Field<UIPanelTween>(shop,"popup");var panel=Field<RectTransform>(popup,"panel");CleanPanel(panel,Sprite("Assets/Textures/TTT_Panel_Base.png"),new Color(.83f,.95f,1,1));
   foreach(var text in panel.GetComponentsInChildren<TMP_Text>(true))Text(text,Mathf.RoundToInt(text.fontSizeMax),text.GetComponentInParent<UnityEngine.UI.Button>(true)!=null,Mathf.RoundToInt(text.fontSizeMin));
   ((RectTransform)Field<UnityEngine.UI.Button>(shop,"closeButton").transform).anchoredPosition=new Vector2(0,-385);
   ((RectTransform)Field<TMP_Text>(shop,"messageText").transform).anchoredPosition=new Vector2(0,-300);
   EditorSceneManager.MarkSceneDirty(menu);EditorSceneManager.SaveScene(menu);
  }
  EditorSceneManager.OpenScene("Assets/Scenes/Gameplay_Scene.unity");AssetDatabase.SaveAssets();Selection.activeObject=null;
  return new{font=font.name,skin=skinPath,buttons="Home / Replay / Next",frameCenters="clean transparent",textAssets="Assets/Prefabs/UI/Results/ResultTitle_WIN.prefab and ResultTitle_LOSE.prefab"};
 }
}


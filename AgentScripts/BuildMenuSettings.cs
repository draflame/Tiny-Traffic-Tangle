using System;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using TMPro;
using TTT.Audio;
using TTT.Data;
using TTT.Data.Audio;
using TTT.Data.Navigation;
using TTT.Data.UI;
using TTT.Data.Economy;
using TTT.Gameplay;
using TTT.Gameplay.Boosters;
using TTT.Gameplay.Economy;
using TTT.Gameplay.Lives;
using TTT.Navigation;
using TTT.UI;
using TTT.UI.Animation;
using TTT.UI.Settings;
using TTT.UI.Menu;
using TTT.UI.Economy;
using TTT.UI.Lives;
public static class BuildMenuSettings
{
 static TMP_FontAsset font;
 static Sprite[] sprites;
 static UIButtonTweenConfig buttonConfig;
 static UIPanelTweenConfig panelConfig;
 static readonly Color Ink=new Color(.035f,.12f,.22f);
 static void Folder(string path)
 {
  if(AssetDatabase.IsValidFolder(path))return;
  var split=path.LastIndexOf('/');Folder(path.Substring(0,split));AssetDatabase.CreateFolder(path.Substring(0,split),path.Substring(split+1));
 }
 static T Asset<T>(string path) where T:ScriptableObject
 {
  var asset=AssetDatabase.LoadAssetAtPath<T>(path);if(asset!=null)return asset;
  Folder(path.Substring(0,path.LastIndexOf('/')));asset=ScriptableObject.CreateInstance<T>();AssetDatabase.CreateAsset(asset,path);return asset;
 }
 static void Ref(UnityEngine.Object owner,string field,UnityEngine.Object value)
 {
  var so=new SerializedObject(owner);var p=so.FindProperty(field);if(p==null)throw new Exception(owner.name+" missing "+field);
  p.objectReferenceValue=value;so.ApplyModifiedPropertiesWithoutUndo();EditorUtility.SetDirty(owner);
  if(PrefabUtility.IsPartOfPrefabInstance(owner))PrefabUtility.RecordPrefabInstancePropertyModifications(owner);
 }
 static void Bool(UnityEngine.Object owner,string field,bool value)
 {var so=new SerializedObject(owner);so.FindProperty(field).boolValue=value;so.ApplyModifiedPropertiesWithoutUndo();}
 static RectTransform Rect(string name,Transform parent,Vector2 size,Vector2 pos,Vector2? anchor=null)
 {
  var go=new GameObject(name,typeof(RectTransform));go.layer=5;var r=(RectTransform)go.transform;r.SetParent(parent,false);
  r.anchorMin=r.anchorMax=anchor??new Vector2(.5f,.5f);r.sizeDelta=size;r.anchoredPosition=pos;return r;
 }
 static RectTransform Stretch(string name,Transform parent)
 {
  var r=Rect(name,parent,Vector2.zero,Vector2.zero);r.anchorMin=Vector2.zero;r.anchorMax=Vector2.one;r.offsetMin=r.offsetMax=Vector2.zero;return r;
 }
 static Sprite Sprite(string name) => sprites.Single(s=>s.name==name);
 static UnityEngine.UI.Image Image(RectTransform r,string sprite=null,Color? color=null,bool raycast=false)
 {
  var image=r.gameObject.AddComponent<UnityEngine.UI.Image>();if(sprite!=null){image.sprite=Sprite(sprite);image.preserveAspect=true;if(image.sprite.border!=Vector4.zero){image.type=UnityEngine.UI.Image.Type.Sliced;image.preserveAspect=false;}}
  image.color=color??Color.white;image.raycastTarget=raycast;return image;
 }
 static TMP_Text Text(string name,Transform parent,Vector2 size,Vector2 pos,string text,int points=40,Color? color=null)
 {
  var r=Rect(name,parent,size,pos);var t=r.gameObject.AddComponent<TextMeshProUGUI>();t.font=font;t.text=text;t.fontSize=points;
  t.enableAutoSizing=true;t.fontSizeMin=22;t.fontSizeMax=points;t.alignment=TextAlignmentOptions.Center;t.color=color??Ink;t.raycastTarget=false;return t;
 }
 static UnityEngine.UI.Button Button(string name,Transform parent,Vector2 size,Vector2 pos,string sprite,string label="",Vector2? anchor=null)
 {
  var r=Rect(name,parent,size,pos,anchor);var image=Image(r,sprite,raycast:true);var button=r.gameObject.AddComponent<UnityEngine.UI.Button>();button.targetGraphic=image;
  var colors=button.colors;colors.highlightedColor=Color.white;colors.pressedColor=new Color(.85f,.85f,.85f);colors.selectedColor=Color.white;button.colors=colors;
  button.navigation=new UnityEngine.UI.Navigation{mode=UnityEngine.UI.Navigation.Mode.None};
  if(!string.IsNullOrEmpty(label))Text("Label",r,size-new Vector2(35,20),Vector2.zero,label,38,Color.white);
  var tween=r.gameObject.AddComponent<UIButtonTween>();Ref(tween,"visualTarget",r);Ref(tween,"config",buttonConfig);r.gameObject.AddComponent<UIButtonAudio>();return button;
 }
 static GameObject Canvas(string name,int order)
 {
  var go=new GameObject(name,typeof(RectTransform),typeof(Canvas),typeof(UnityEngine.UI.CanvasScaler),typeof(UnityEngine.UI.GraphicRaycaster));go.layer=5;
  var canvas=go.GetComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceOverlay;canvas.sortingOrder=order;
  var scaler=go.GetComponent<UnityEngine.UI.CanvasScaler>();scaler.uiScaleMode=UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;scaler.referenceResolution=new Vector2(1080,1920);scaler.matchWidthOrHeight=.5f;
  return go;
 }
 static UIPanelTween Popup(string name,Transform root,string sprite,out RectTransform panel)
 {
  var overlay=Stretch(name,root);Image(overlay,color:new Color(.015f,.035f,.08f,.8f),raycast:true);
  panel=Rect("Panel",overlay,new Vector2(860,1075),Vector2.zero);Image(panel,sprite);
  var tween=overlay.gameObject.AddComponent<UIPanelTween>();Ref(tween,"panel",panel);Ref(tween,"config",panelConfig);return tween;
 }
 static GameObject SaveInstance(GameObject root,string path)
 {
  var prefab=PrefabUtility.SaveAsPrefabAsset(root,path);UnityEngine.Object.DestroyImmediate(root);return (GameObject)PrefabUtility.InstantiatePrefab(prefab);
 }
 static GameObject SettingsPrefab()
 {
  var root=Canvas("SettingsUI",400);var view=root.AddComponent<SettingsPanelView>();var safe=Stretch("SafeArea",root.transform);safe.gameObject.AddComponent<SafeAreaView>();
  var open=Button("SettingsButton",safe,new Vector2(116,116),new Vector2(-90,-95),"Button_Settings",anchor:new Vector2(1,1));
  var popup=Popup("SettingsOverlay",root.transform,"Panel_Settings",out var panel);
  Text("Title",panel,new Vector2(540,100),new Vector2(0,435),"SETTINGS",62,Color.white);
  var music=Button("MusicButton",panel,new Vector2(170,170),new Vector2(-180,200),"Button_MusicOn");
  var sound=Button("SoundButton",panel,new Vector2(170,170),new Vector2(180,200),"Button_SoundOn");
  Text("MusicLabel",panel,new Vector2(230,55),new Vector2(-180,85),"MUSIC",34);
  Text("SoundLabel",panel,new Vector2(230,55),new Vector2(180,85),"SOUND",34);
  var volumeLabel=Text("VolumeLabel",panel,new Vector2(600,65),new Vector2(0,-15),"VOLUME 100%",36);
  var sliderRect=Rect("VolumeSlider",panel,new Vector2(570,64),new Vector2(0,-105));
  var track=Rect("Track",sliderRect,new Vector2(570,22),Vector2.zero);Image(track,color:new Color(.02f,.1f,.2f),raycast:true);
  var fillArea=Stretch("FillArea",sliderRect);fillArea.offsetMin=new Vector2(12,22);fillArea.offsetMax=new Vector2(-12,-22);
  var fill=Stretch("Fill",fillArea);Image(fill,color:new Color(.15f,.85f,.35f));
  var handles=Stretch("HandleArea",sliderRect);handles.offsetMin=new Vector2(12,0);handles.offsetMax=new Vector2(-12,0);
  var handle=Rect("Handle",handles,new Vector2(52,58),Vector2.zero);var handleImage=Image(handle,color:new Color(1,.85f,.25f),raycast:true);
  var slider=sliderRect.gameObject.AddComponent<UnityEngine.UI.Slider>();slider.fillRect=fill;slider.handleRect=handle;slider.targetGraphic=handleImage;slider.minValue=0;slider.maxValue=1;slider.value=1;
  var resume=Button("ResumeButton",panel,new Vector2(440,105),new Vector2(0,-235),"Button_BlankGreen","RESUME");
  var home=Button("HomeButton",panel,new Vector2(110,110),new Vector2(0,-370),"Button_Home");
  var hint=Text("HomeHint",panel,new Vector2(680,65),new Vector2(0,-465),"Leave a played level: -1 life",25);
  var message=Text("Message",panel,new Vector2(680,70),new Vector2(0,-160),"",25,new Color(.6f,.05f,.06f));
  foreach(var pair in new[]{("openButton",(UnityEngine.Object)open),("musicButton",music),("soundButton",sound),("resumeButton",resume),("homeButton",home),("volumeSlider",slider),("musicIcon",music.image),("soundIcon",sound.image),("musicOn",Sprite("Button_MusicOn")),("musicOff",Sprite("Button_MusicOff")),("soundOn",Sprite("Button_SoundOn")),("soundOff",Sprite("Button_SoundOff")),("volumeText",volumeLabel),("messageText",message),("homeHint",hint),("popup",popup)})Ref(view,pair.Item1,pair.Item2);
  Ref(view,"resumeLabel",resume.GetComponentInChildren<TMP_Text>());
  foreach(var labelName in new[]{"MusicLabel","SoundLabel","VolumeLabel"})panel.Find(labelName).GetComponent<TMP_Text>().color=Color.white;
  handleImage.sprite=Sprite("Badge_Quantity");handleImage.color=Color.white;handleImage.preserveAspect=true;
  popup.gameObject.SetActive(false);return SaveInstance(root,"Assets/Prefabs/UI/SettingsUI.prefab");
 }
 public static object Run()
 {
  if(EditorApplication.isPlaying)throw new Exception("Stop Play Mode first.");
  var scene=SceneManager.GetActiveScene();if(scene.path!="Assets/Scenes/Gameplay_Scene.unity" || scene.isDirty)throw new Exception("Open clean Gameplay_Scene before building.");
  if(AssetDatabase.LoadAssetAtPath<SceneAsset>("Assets/Scenes/Menu_Scene.unity")!=null)throw new Exception("Menu already exists. Inspect rather than rebuilding.");
  font=AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Fonts/ICIELCADENA SDF.asset");
  sprites=AssetDatabase.FindAssets("t:Texture2D",new[]{"Assets/Textures"}).Select(AssetDatabase.GUIDToAssetPath).SelectMany(p=>AssetDatabase.LoadAllAssetsAtPath(p).OfType<Sprite>()).ToArray();
  buttonConfig=AssetDatabase.LoadAssetAtPath<UIButtonTweenConfig>("Assets/ScriptableObjects/UI/UIButtonTweenConfig.asset");
  panelConfig=Asset<UIPanelTweenConfig>("Assets/ScriptableObjects/UI/UIPanelTweenConfig.asset");
  var audioConfig=Asset<AudioConfig>("Assets/ScriptableObjects/Audio/AudioConfig.asset");
  var flowConfig=Asset<SceneFlowConfig>("Assets/ScriptableObjects/Navigation/SceneFlowConfig.asset");
  var board=UnityEngine.Object.FindFirstObjectByType<BoardInteractionController>();var loader=board.GetComponent<TTT.Level.LevelCatalogLoader>();
  Ref(flowConfig,"catalog",new SerializedObject(loader).FindProperty("catalog").objectReferenceValue);
  var services=UnityEngine.Object.FindFirstObjectByType<EconomyHost>().gameObject;
  Folder("Assets/Prefabs/Services");PrefabUtility.SaveAsPrefabAsset(services,"Assets/Prefabs/Services/EconomyServices.prefab");
  var audioGo=new GameObject("AudioServices");var audio=audioGo.AddComponent<AudioHost>();
  var musicObject=new GameObject("Music");musicObject.transform.SetParent(audioGo.transform);var musicSource=musicObject.AddComponent<AudioSource>();musicSource.playOnAwake=false;musicSource.spatialBlend=0;
  var soundObject=new GameObject("Sound");soundObject.transform.SetParent(audioGo.transform);var soundSource=soundObject.AddComponent<AudioSource>();soundSource.playOnAwake=false;soundSource.spatialBlend=0;
  Ref(audio,"config",audioConfig);Ref(audio,"musicSource",musicSource);Ref(audio,"soundSource",soundSource);
  SaveInstance(audioGo,"Assets/Prefabs/Services/AudioServices.prefab");
  var pause=board.gameObject.AddComponent<GameplayPauseController>();
  var navigation=new GameObject("SceneFlow").AddComponent<SceneFlowController>();Ref(navigation,"config",flowConfig);Ref(navigation,"attempt",board.GetComponent<LivesGameController>());Ref(navigation,"reward",board.GetComponent<LevelRewardController>());Ref(navigation,"pause",pause);
  var sceneAudio=navigation.gameObject.AddComponent<SceneAudioController>();Bool(sceneAudio,"gameplay",true);Ref(sceneAudio,"board",board);
  var settingsRoot=SettingsPrefab();var settings=settingsRoot.GetComponent<SettingsPanelView>();Ref(settings,"pause",pause);Ref(settings,"flow",navigation);
  var economy=UnityEngine.Object.FindFirstObjectByType<EconomyView>();var shopButton=new SerializedObject(economy).FindProperty("openShopButton").objectReferenceValue as UnityEngine.UI.Button;shopButton.gameObject.SetActive(false);
  var lives=UnityEngine.Object.FindFirstObjectByType<LivesView>();var livesOpen=new SerializedObject(lives).FindProperty("openButton").objectReferenceValue as UnityEngine.UI.Button;livesOpen.gameObject.SetActive(false);
  // Keep the forced no-lives recovery popup. Home remains reachable through Settings.
  foreach(var button in scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<UnityEngine.UI.Button>(true)))
   if(button.GetComponent<UIButtonAudio>()==null)button.gameObject.AddComponent<UIButtonAudio>();
  EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
  AssetDatabase.SaveAssets();
  var menu=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
  flowConfig=AssetDatabase.LoadAssetAtPath<SceneFlowConfig>("Assets/ScriptableObjects/Navigation/SceneFlowConfig.asset");
  var cam=new GameObject("Main Camera",typeof(Camera),typeof(AudioListener));cam.tag="MainCamera";cam.GetComponent<Camera>().clearFlags=CameraClearFlags.SolidColor;cam.GetComponent<Camera>().backgroundColor=new Color(.03f,.19f,.28f);
  PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Services/EconomyServices.prefab"));
  PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Services/AudioServices.prefab"));
  var events=new GameObject("EventSystem",typeof(EventSystem),typeof(InputSystemUIInputModule));events.GetComponent<InputSystemUIInputModule>().AssignDefaultActions();
  var menuFlow=new GameObject("SceneFlow").AddComponent<SceneFlowController>();Ref(menuFlow,"config",flowConfig);menuFlow.gameObject.AddComponent<SceneAudioController>();
  var menuCanvas=Canvas("MenuCanvas",10);var background=Stretch("Background",menuCanvas.transform);Image(background,color:new Color(.04f,.33f,.44f));
  var safeMenu=Stretch("SafeArea",menuCanvas.transform);safeMenu.gameObject.AddComponent<SafeAreaView>();
  var title=Text("GameTitle",safeMenu,new Vector2(900,300),new Vector2(0,370),"TINY TRAFFIC\nTANGLE",105,Color.white);
  Image(Rect("Emblem",safeMenu,new Vector2(210,210),new Vector2(0,640)),"Currency_Coin");
  var shadow=Text("Tagline",safeMenu,new Vector2(800,85),new Vector2(0,155),"CLEAR THE LOT. MATCH THE COLORS.",29,new Color(.6f,.9f,1));
  var play=Button("PlayButton",safeMenu,new Vector2(510,155),new Vector2(0,-85),"Button_Play");
  var levelLabel=Text("Level",safeMenu,new Vector2(650,70),new Vector2(0,40),"LEVEL 1",46,Color.white);
  var menuMessage=Text("Message",safeMenu,new Vector2(800,100),new Vector2(0,-235),"",30,Color.white);
  var shopOpen=Button("ShopButton",safeMenu,new Vector2(160,160),new Vector2(-200,-440),"Button_Shop");
  Text("ShopLabel",safeMenu,new Vector2(200,60),new Vector2(-200,-560),"SHOP",35,Color.white);
  var coinsRect=Rect("Coins",safeMenu,new Vector2(350,95),new Vector2(220,-95),new Vector2(0,1));Image(coinsRect,"Container_Coin");
  var coinLabel=Text("Amount",coinsRect,new Vector2(230,70),new Vector2(45,0),"0",36,Color.white);var coinsView=coinsRect.gameObject.AddComponent<CoinsView>();Ref(coinsView,"amountText",coinLabel);
  Image(Rect("CoinIcon",coinsRect,new Vector2(85,85),new Vector2(-130,0)),"Currency_Coin");
  var menuLivesRoot=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/UI/LivesHUD.prefab"));
  PrefabUtility.UnpackPrefabInstance(menuLivesRoot,PrefabUnpackMode.Completely,InteractionMode.AutomatedAction);
  var menuLives=menuLivesRoot.GetComponent<LivesView>();var lifeSO=new SerializedObject(menuLives);
  var lifeButton=(UnityEngine.UI.Button)lifeSO.FindProperty("openButton").objectReferenceValue;var lifeRect=(RectTransform)lifeButton.transform;
  lifeRect.SetParent(safeMenu,false);lifeRect.anchorMin=lifeRect.anchorMax=new Vector2(.5f,.5f);lifeRect.sizeDelta=new Vector2(160,160);lifeRect.anchoredPosition=new Vector2(200,-440);lifeButton.image.sprite=Sprite("Button_Lives");lifeButton.image.type=UnityEngine.UI.Image.Type.Simple;lifeButton.image.preserveAspect=true;
  var lifeHud=lifeButton.GetComponentInChildren<TMP_Text>();lifeHud.transform.SetParent(safeMenu,false);var lifeHudRect=(RectTransform)lifeHud.transform;lifeHudRect.anchorMin=lifeHudRect.anchorMax=new Vector2(.5f,.5f);lifeHudRect.sizeDelta=new Vector2(320,100);lifeHudRect.anchoredPosition=new Vector2(200,-585);lifeHud.fontSize=30;lifeHud.fontSizeMax=30;
  PrefabUtility.RecordPrefabInstancePropertyModifications(lifeButton);PrefabUtility.RecordPrefabInstancePropertyModifications(lifeRect);PrefabUtility.RecordPrefabInstancePropertyModifications(lifeHud);PrefabUtility.RecordPrefabInstancePropertyModifications(lifeHudRect);
  var shopView=menuCanvas.AddComponent<MenuShopView>();var shopPopup=Popup("ShopOverlay",menuCanvas.transform,"Panel_Base",out var shopPanel);
  var shopOverlayCanvas=shopPopup.gameObject.AddComponent<Canvas>();shopOverlayCanvas.overrideSorting=true;shopOverlayCanvas.sortingOrder=210;shopPopup.gameObject.AddComponent<UnityEngine.UI.GraphicRaycaster>();
  Text("Title",shopPanel,new Vector2(650,85),new Vector2(0,415),"BOOSTER SHOP",55,Color.white);
  var balance=Text("Balance",shopPanel,new Vector2(650,60),new Vector2(0,315),"",35);
  var shopCatalog=AssetDatabase.LoadAssetAtPath<ShopCatalog>("Assets/ScriptableObjects/Economy/ShopCatalog.asset");if(shopCatalog==null)throw new Exception("Shop catalog missing");
  var rows=shopCatalog.Offers.Select((offer,index)=>{
   var button=Button("Offer"+index,shopPanel,new Vector2(680,105),new Vector2(0,190-index*125),"Button_BlankGreen",offer.DisplayName);
   var row=button.gameObject.AddComponent<ShopOfferButtonView>();var so=new SerializedObject(row);so.FindProperty("offerId").stringValue=offer.OfferId;so.ApplyModifiedPropertiesWithoutUndo();Ref(row,"button",button);Ref(row,"label",button.GetComponentInChildren<TMP_Text>());return row;
  }).ToArray();
  var shopMessage=Text("Message",shopPanel,new Vector2(680,65),new Vector2(0,-340),"",28);
  var closeShop=Button("Close",shopPanel,new Vector2(360,90),new Vector2(0,-435),"Button_BlankRed","CLOSE");
  Ref(shopView,"catalog",shopCatalog);Ref(shopView,"openButton",shopOpen);Ref(shopView,"closeButton",closeShop);Ref(shopView,"popup",shopPopup);Ref(shopView,"balanceText",balance);Ref(shopView,"messageText",shopMessage);
  var rowsSO=new SerializedObject(shopView);var array=rowsSO.FindProperty("offers");array.arraySize=rows.Length;for(int i=0;i<rows.Length;i++)array.GetArrayElementAtIndex(i).objectReferenceValue=rows[i];rowsSO.ApplyModifiedPropertiesWithoutUndo();
  shopPopup.gameObject.SetActive(false);
  var menuSettings=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/UI/SettingsUI.prefab"));Ref(menuSettings.GetComponent<SettingsPanelView>(),"flow",menuFlow);
  var view=menuCanvas.AddComponent<MenuView>();Ref(view,"config",flowConfig);Ref(view,"flow",menuFlow);Ref(view,"playButton",play);Ref(view,"levelText",levelLabel);Ref(view,"messageText",menuMessage);Ref(view,"livesView",menuLives);
  foreach(var button in menu.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<UnityEngine.UI.Button>(true)))
   if(button.GetComponent<UIButtonAudio>()==null)button.gameObject.AddComponent<UIButtonAudio>();
  EditorSceneManager.SaveScene(menu,"Assets/Scenes/Menu_Scene.unity");
  var existing=EditorBuildSettings.scenes.Where(s=>s.path!="Assets/Scenes/Menu_Scene.unity"&&s.path!="Assets/Scenes/Gameplay_Scene.unity");
  EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene("Assets/Scenes/Menu_Scene.unity",true),new EditorBuildSettingsScene("Assets/Scenes/Gameplay_Scene.unity",true)}.Concat(existing).ToArray();
  AssetDatabase.SaveAssets();
  return new{menu=menu.path,settings="Assets/Prefabs/UI/SettingsUI.prefab",audio="Assets/ScriptableObjects/Audio/AudioConfig.asset",buildScenes=EditorBuildSettings.scenes.Select(s=>s.path).ToArray()};
 }
}


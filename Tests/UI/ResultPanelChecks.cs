using System;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;
using UnityEditor;
using UnityEngine.EventSystems;
using TTT.Data;
using TTT.Gameplay;
using TTT.Gameplay.Economy;
using TTT.Level;
using TTT.UI;
using TTT.UI.Economy;
public static class ResultPanelChecks
{
 static T Get<T>()where T:UnityEngine.Object=>UnityEngine.Object.FindFirstObjectByType<T>(FindObjectsInactive.Include);
 static T Field<T>(UnityEngine.Object owner,string name)where T:UnityEngine.Object=>(T)new SerializedObject(owner).FindProperty(name).objectReferenceValue;
 static void Check(bool value,string message){if(!value)throw new Exception(message);}
 static void Click(UnityEngine.UI.Button button)
 {
  Check(button.gameObject.activeInHierarchy&&button.IsInteractable(),"Button unavailable: "+button.name);
  ExecuteEvents.Execute(button.gameObject,new PointerEventData(EventSystem.current){button=PointerEventData.InputButton.Left},ExecuteEvents.pointerClickHandler);
 }
 static async Task Settle()
 {
  var board=Get<BoardInteractionController>();var until=Time.realtimeSinceStartup+15;
  while(board.RunState==BoardInteractionState.Resolving){Check(Time.realtimeSinceStartup<until,"Movement timed out");await Task.Delay(20);}
  await Task.Delay(80);
 }
 static void Fixture(bool win)
 {
  var board=Get<BoardInteractionController>();var level=UnityEngine.Object.Instantiate(Get<LevelCatalogLoader>().CurrentLevel);
  level.hideFlags=HideFlags.DontSave;
  var so=new SerializedObject(level);so.FindProperty("levelId").stringValue="result-ui-test-"+Guid.NewGuid().ToString("N");so.ApplyModifiedPropertiesWithoutUndo();
  var colors=AssetDatabase.FindAssets("t:CarColorDefinition").Select(g=>AssetDatabase.LoadAssetAtPath<CarColorDefinition>(AssetDatabase.GUIDToAssetPath(g))).Take(4).ToArray();
  var width=win?3:12;var terrain=new CellType[width*2];for(int i=0;i<width;i++)terrain[i]=CellType.Floor;
  level.SetLayout(width,2,terrain,Enumerable.Range(0,width).Select(x=>new CarSpawnData(new Vector2Int(x,0),colors[win?0:x/3])).ToArray(),Enumerable.Range(0,width).Select(x=>new Vector2Int(x,0)).ToArray());
  board.Generator.Generate(level);EconomyHost.Instance.Lives.SetCountForDebug(5,out _);EconomyHost.Instance.Wallet.SetBalance(1000);
 }
 public static async Task<object> Win()
 {
  Time.timeScale=4;Fixture(true);var board=Get<BoardInteractionController>();
  foreach(var x in new[]{0,1,2}){board.SelectCar(board.GetCarView(new Vector2Int(x,0)));await Settle();}
  var view=Get<LevelResultView>();var economy=Get<EconomyView>();
  Check(board.RunState==BoardInteractionState.Won&&view.IsVisible,"Win UI hidden");
  Check(Field<UnityEngine.UI.Image>(view,"panelBackground").sprite.name=="Panel_Win","Wrong win art");
  Check(Field<UnityEngine.UI.Button>(view,"nextLevelButton").gameObject.activeInHierarchy,"Next missing");
  Check(Field<GameObject>(economy,"wonActions").activeInHierarchy&&Get<LevelRewardController>().RewardSettled,"Reward hidden/unsettled");
  await Task.Delay(120);
  return new{win=true,title=Field<TMPro.TMP_Text>(view,"title").text};
 }
 public static async Task<object> Next()
 {
  var loader=Get<LevelCatalogLoader>();var before=loader.CurrentLevelIndex;Check(loader.HasNextLevel,"Fixture requires a non-final current level");
  Click(Field<UnityEngine.UI.Button>(Get<LevelResultView>(),"nextLevelButton"));await Task.Delay(150);
  Check(loader.CurrentLevelIndex==before+1&&!Get<LevelResultView>().IsVisible,"Next callback failed");
  return new{next=true,index=loader.CurrentLevelIndex};
 }
 public static async Task<object> Lose()
 {
  Time.timeScale=4;Fixture(false);var board=Get<BoardInteractionController>();
  foreach(var x in new[]{0,1,3,4,6,7,9}){board.SelectCar(board.GetCarView(new Vector2Int(x,0)));await Settle();}
  var view=Get<LevelResultView>();var economy=Get<EconomyView>();
  Check(board.RunState==BoardInteractionState.Lost&&view.IsVisible,"Lose UI hidden");
  Check(Field<UnityEngine.UI.Image>(view,"panelBackground").sprite.name=="Panel_Lose","Wrong lose art");
  Check(!Field<UnityEngine.UI.Button>(view,"nextLevelButton").gameObject.activeSelf,"Next should be hidden on loss");
  Check(Field<UnityEngine.UI.Button>(economy,"reviveButton").gameObject.activeInHierarchy,"Revive hidden");
  Check(Field<UnityEngine.UI.Button>(view,"replayButton").IsInteractable(),"Replay disabled");
  await Task.Delay(120);
  return new{lost=true,queue=board.Queue.Count};
 }
 public static async Task<object> Revive()
 {
  var host=EconomyHost.Instance;var before=host.Transactions.Coins;var price=Get<ReviveController>().Price;var lives=host.Lives.Current;
  Click(Field<UnityEngine.UI.Button>(Get<EconomyView>(),"reviveButton"));await Settle();
  Check(!Get<LevelResultView>().IsVisible&&Get<BoardInteractionController>().Queue.Count==4,"Revive did not close result/recover queue");
  Check(host.Transactions.Coins==before-price&&host.Lives.Current==lives,"Revive charged incorrectly");
  return new{revive=true,price};
 }
 public static async Task<object> Replay()
 {
  var before=EconomyHost.Instance.Lives.Current;Click(Field<UnityEngine.UI.Button>(Get<LevelResultView>(),"replayButton"));await Task.Delay(150);
  Check(Get<BoardInteractionController>().Queue.Count==0&&!Get<LevelResultView>().IsVisible,"Replay callback failed");
  Check(EconomyHost.Instance.Lives.Current==before-1,"Loss replay life rule changed");
  return new{replay=true};
 }
 public static async Task<object> AllCompleted()
 {
  Check(Get<LevelCatalogLoader>().IsLastLevel,"Requires final catalog entry");
  Click(Field<UnityEngine.UI.Button>(Get<LevelResultView>(),"nextLevelButton"));await Task.Delay(80);
  var view=Get<LevelResultView>();Check(view.IsVisible&&!Field<UnityEngine.UI.Button>(view,"nextLevelButton").gameObject.activeSelf,"Completion UI failed");
  Check(Field<UnityEngine.UI.Image>(view,"panelBackground").sprite.name=="Panel_Win","Completion art wrong");
  return new{allCompleted=true,title=Field<TMPro.TMP_Text>(view,"title").text};
 }

 public static object Presentation()
 {
  Canvas.ForceUpdateCanvases();
  var view=Get<LevelResultView>();var font=AssetDatabase.LoadAssetAtPath<TMPro.TMP_FontAsset>("Assets/Fonts/ICIELCADENA SDF.asset");
  Check(view.GetComponentsInChildren<TMPro.TMP_Text>(true).All(t=>t.font==font),"Result font differs from ICIELCADENA");
  var buttons=new[]{"homeButton","replayButton","nextLevelButton"}.Select(k=>Field<UnityEngine.UI.Button>(view,k)).Where(b=>b.gameObject.activeInHierarchy).ToArray();
  var centers=buttons.Select(b=>RectTransformUtility.WorldToScreenPoint(null,b.transform.position)).ToArray();
  Check(centers[0].x<centers[1].x&&centers[1].x<centers[2].x&&centers.All(p=>Mathf.Abs(p.y-centers[0].y)<2),"Buttons are not one horizontal row");
  foreach(var button in buttons)
  {
   var rect=(RectTransform)button.transform;Check(Mathf.Abs(rect.rect.width-rect.rect.height)<1&&rect.rect.width>100,"Button is not square");
   Check(!button.GetComponentsInChildren<TMPro.TMP_Text>().Any(),"Icon button displays text");
   if(!button.IsInteractable())continue;
   var pointer=new PointerEventData(EventSystem.current){position=RectTransformUtility.WorldToScreenPoint(null,button.transform.position)};
   var hits=new System.Collections.Generic.List<RaycastResult>();EventSystem.current.RaycastAll(pointer,hits);
   Check(hits.Count>0&&hits[0].gameObject.GetComponentInParent<UnityEngine.UI.Button>()==button,"Button raycast blocked: "+button.name);
  }
  Check(Field<UnityEngine.UI.Image>(view,"ribbonImage").sprite!=null&&Field<UnityEngine.UI.Image>(view,"illustrationImage").sprite!=null,"Ribbon/illustration missing");
  var body=Field<TMPro.TMP_Text>(view,"message").text;Check(!body.Contains("Bạn")&&!body.Contains("Dùng"),"Result copy is not English");
  return new{font=font.name,row=true,squareIcons=true,artwork=true,english=true};
 }

 public static async Task<object> Home()
 {
  var before=EconomyHost.Instance.Lives.Current;var won=Get<BoardInteractionController>().RunState==BoardInteractionState.Won;
  Click(Field<UnityEngine.UI.Button>(Get<LevelResultView>(),"homeButton"));
  var until=Time.realtimeSinceStartup+15;
  while(UnityEngine.SceneManagement.SceneManager.GetActiveScene().name!="Menu_Scene"){Check(Time.realtimeSinceStartup<until,"Home timed out");await Task.Delay(20);}
  await Task.Delay(100);
  Check(EconomyHost.Instance.Lives.Current==before-(won?0:1),"Home changed Lives rule");
  return new{home=true,won,lifeCost=won?0:1};
 }

 private sealed class RejectRewardRepository:TTT.Persistence.IPlayerSaveRepository
 {
  public TTT.Persistence.IPlayerSaveRepository Inner;public int InitialClaims;public bool Reject=true;
  public TTT.Persistence.PlayerSaveData Load()=>Inner.Load();
  public void Save(TTT.Persistence.PlayerSaveData data)
  {if(Reject&&data.rewardedLevelIds.Length>InitialClaims)throw new System.IO.IOException("Injected reward save failure");Inner.Save(data);}
 }

 public static async Task<object> RetryReward()
 {
  Fixture(true);var board=Get<BoardInteractionController>();
  foreach(var x in new[]{0,1}){board.SelectCar(board.GetCarView(new Vector2Int(x,0)));await Settle();}
  var economy=EconomyHost.Instance.Transactions;var field=typeof(EconomyTransactionService).GetField("repository",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic);
  var original=(TTT.Persistence.IPlayerSaveRepository)field.GetValue(economy);
  var reject=new RejectRewardRepository{Inner=original,InitialClaims=economy.Snapshot().rewardedLevelIds.Length};field.SetValue(economy,reject);
  try
  {
   board.SelectCar(board.GetCarView(new Vector2Int(2,0)));await Settle();
   var view=Get<LevelResultView>();Check(board.RunState==BoardInteractionState.Won&&!Get<LevelRewardController>().RewardSettled,"Save-failure fixture failed");
   foreach(var key in new[]{"homeButton","replayButton","nextLevelButton"})Check(!Field<UnityEngine.UI.Button>(view,key).gameObject.activeSelf,"Unsettled reward permits "+key);
   reject.Reject=false;Click(Field<UnityEngine.UI.Button>(Get<EconomyView>(),"retryRewardButton"));await Task.Delay(100);
   Check(Get<LevelRewardController>().RewardSettled,"Reward retry failed");
   foreach(var key in new[]{"homeButton","replayButton","nextLevelButton"})Check(Field<UnityEngine.UI.Button>(view,key).gameObject.activeSelf,"Settled reward did not show "+key);
   return new{saveFailureGuard=true,retry=true};
  }
  finally{field.SetValue(economy,original);}
 }
}


using System;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;
using UnityEditor;
using TTT.Data;
using TTT.Data.Boosters;
using TTT.Gameplay;
using TTT.Gameplay.Boosters;
using TTT.Gameplay.Economy;
using TTT.Gameplay.Lives;
using TTT.Level;
using TTT.Persistence;
public static class GameplayRuntimeChecks
{
 static T Get<T>()where T:UnityEngine.Object=>UnityEngine.Object.FindFirstObjectByType<T>();
 static void Check(bool value,string text){if(!value)throw new Exception(text);}
 public static async Task<object> Run()
 {
  Check(Application.isPlaying,"Start Play in the standalone prefab test scene.");
  var board=Get<BoardInteractionController>();var loader=Get<LevelCatalogLoader>();var boosters=Get<BoosterController>();var revive=Get<ReviveController>();var lifeController=Get<LivesGameController>();
  var economy=EconomyHost.Instance.Transactions;var original=economy.Snapshot();var lives=EconomyHost.Instance.Lives;
  var fixture=UnityEngine.Object.Instantiate(loader.CurrentLevel);
  var colors=AssetDatabase.FindAssets("t:CarColorDefinition").Select(g=>AssetDatabase.LoadAssetAtPath<CarColorDefinition>(AssetDatabase.GUIDToAssetPath(g))).Take(4).ToArray();
  var checks=0;var oldScale=Time.timeScale;
  async Task Settle(){var until=Time.realtimeSinceStartup+15;while(board.RunState==BoardInteractionState.Resolving){Check(Time.realtimeSinceStartup<until,"Animation stuck");await Task.Delay(20);}await Task.Delay(40);}
  async Task Move(int x,int y=0){board.SelectCar(board.GetCarView(new Vector2Int(x,y)));await Settle();}
  async Task Use(BoosterType type){Check(boosters.TryUse(type),"Booster failed "+type+": "+boosters.Message);await Settle();}
  void Layout(bool narrow)
  {
   var so=new SerializedObject(fixture);so.FindProperty("levelId").stringValue="prefab-test-"+Guid.NewGuid().ToString("N");so.ApplyModifiedPropertiesWithoutUndo();
   if(narrow){var terrain=new CellType[9];for(int y=0;y<3;y++)terrain[y*3]=CellType.Floor;fixture.SetLayout(3,3,terrain,Enumerable.Range(0,3).Select(y=>new CarSpawnData(new Vector2Int(0,y),colors[0])).ToArray(),new[]{Vector2Int.zero});}
   else{var terrain=new CellType[24];for(int x=0;x<12;x++)terrain[x]=CellType.Floor;fixture.SetLayout(12,2,terrain,Enumerable.Range(0,12).Select(x=>new CarSpawnData(new Vector2Int(x,0),colors[x/3])).ToArray(),Enumerable.Range(0,12).Select(x=>new Vector2Int(x,0)).ToArray());}
   board.Generator.Generate(fixture);lives.SetCountForDebug(5,out _);lifeController.Retry();
  }
  try
  {
   Check(board.Session!=null&&board.Queue.Capacity==7&&board.Layout.IsConfigured,"Fresh prefab did not initialize");checks++;
   Check(board.gameObject!=boosters.gameObject&&board.gameObject!=lifeController.gameObject,"Systems still share old Level object");checks++;
   economy.SetBoosterCounts(Enum.GetValues(typeof(BoosterType)).Cast<BoosterType>().ToDictionary(t=>t,t=>10));EconomyHost.Instance.Wallet.SetBalance(10000);Time.timeScale=4;
   Layout(true);board.SelectCar(board.GetCarView(new Vector2Int(0,2)));Check(board.SelectionStatus==CarSelectionStatus.Blocked&&board.Queue.Count==0,"Blocked input regression");checks++;
   var front=board.GetCarView(Vector2Int.zero);
   await Task.Delay(120); Physics.SyncTransforms();
   Get<TTT.Input.CarPointerInput>().SelectAtScreenPosition(Camera.main.WorldToScreenPoint(front.transform.position));
   await Settle();Check(board.Queue.Count==1&&!board.State.IsOccupied(Vector2Int.zero),"InputManager raycast / board to queue movement");checks++;
   Check(Vector3.Dot(board.GetCarView(Vector2Int.zero).transform.up,board.Setup.BoardRoot.up)>.999f,"Car tipped entering queue");checks++;
   await Use(BoosterType.Undo);Check(board.Queue.Count==0&&board.State.IsOccupied(Vector2Int.zero),"Undo return path failed");checks++;
   await Move(0);await Move(0,1);await Use(BoosterType.SuperUndo);Check(board.Queue.Count==0&&board.State.Cars.Count()==3,"Super Undo failed");checks++;
   Layout(false);await Move(0);var colorCounts=board.State.Cars.GroupBy(c=>c.Color).ToDictionary(g=>g.Key,g=>g.Count());
   await Use(BoosterType.Shuffle);Check(board.Queue.Count==1&&colorCounts.All(p=>board.State.Cars.Count(c=>c.Color==p.Key)==p.Value),"Shuffle color counts");checks++;
   await Use(BoosterType.Magnet);Check(board.Queue.Count==0&&board.State.Cars.Count()==9,"Magnet flight/consume failed");checks++;
   Layout(false);foreach(var x in new[]{0,1,3,4,6,7,9})await Move(x);
   Check(board.RunState==BoardInteractionState.Lost&&board.Queue.Count==7,"Queue loss failed");checks++;
   var before=lives.Current;Check(revive.TryRevive(),"Revive refused: "+revive.Message);await Settle();
   Check(board.RunState==BoardInteractionState.Ready&&board.Queue.Count==4&&lives.Current==before,"Revive animation/session failed");checks++;
   await Use(BoosterType.SuperUndo);Check(board.Queue.Count==0&&board.State.Cars.Count()==12,"Super Undo after Revive failed");checks++;
   Layout(true);foreach(var y in new[]{0,1,2})await Move(0,y);
   Check(board.RunState==BoardInteractionState.Won&&board.Queue.Count==0&&Get<LevelRewardController>().RewardSettled,"Consume/win/reward failed");checks++;
   Check(Get<TTT.Presentation.EnvironmentView>().GeneratedRoot!=null&&board.Generator.GeneratedRoot!=null,"Generated views missing");checks++;
   Debug.Log("TTT split Gameplay runtime checks passed: "+checks);
   return new{checks,allBoosters=true,revive=true,consume=true,standalonePrefab=true};
  }
  finally
  {
   Time.timeScale=oldScale;lifeController.TryLeave(out _);
   if(!economy.TryCommit(economy.Revision,next=>{
    next.coins=original.coins;next.boosters=original.boosters;next.rewardedLevelIds=original.rewardedLevelIds;next.purchaseReceipts=original.purchaseReceipts;
    next.completedLevelIds=original.completedLevelIds;next.levelProgressInitialized=original.levelProgressInitialized;
    next.rewardedRunIds=original.rewardedRunIds;
    next.lives=original.lives.Clone();next.lives.activeAttemptId="";next.lives.activeAttemptStarted=false;next.lives.activeLastSeenUtc=0;return true;
   },out var error))throw new Exception("Restore failed "+error);
   new JsonPlayerSaveRepository().Save(economy.Snapshot());UnityEngine.Object.Destroy(fixture);
  }
 }
}

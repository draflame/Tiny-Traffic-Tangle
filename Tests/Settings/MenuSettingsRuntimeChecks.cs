using System;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using UnityEngine;
using UnityEditor;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using TTT.Audio;
using TTT.Data;
using TTT.Data.Boosters;
using TTT.Gameplay;
using TTT.Gameplay.Boosters;
using TTT.Gameplay.Economy;
using TTT.Gameplay.Lives;
using TTT.Level;
using TTT.Navigation;
using TTT.Persistence;
using TTT.UI;
using TTT.UI.Settings;
using TTT.UI.Lives;
using TTT.UI.Menu;
using TTT.UI.Economy;
public static class MenuSettingsRuntimeChecks
{
 sealed class FailRepository:IPlayerSaveRepository
 {
  public IPlayerSaveRepository Inner;public bool Fail;
  public PlayerSaveData Load()=>Inner.Load();
  public void Save(PlayerSaveData data){if(Fail)throw new System.IO.IOException("Injected Home save failure");Inner.Save(data);}
 }
 static T Get<T>() where T:UnityEngine.Object=>UnityEngine.Object.FindFirstObjectByType<T>(FindObjectsInactive.Include);
 static T Field<T>(UnityEngine.Object target,string name) where T:UnityEngine.Object=>(T)new SerializedObject(target).FindProperty(name).objectReferenceValue;
 static void Check(bool yes,string message){if(!yes)throw new Exception(message);}
 static void Click(UnityEngine.UI.Button button)
 {
  Check(button!=null&&button.gameObject.activeInHierarchy&&button.IsInteractable(),"Unavailable button "+button?.name);
  ExecuteEvents.Execute(button.gameObject,new PointerEventData(EventSystem.current){button=PointerEventData.InputButton.Left},ExecuteEvents.pointerClickHandler);
 }
 static async Task Wait(Func<bool> done,string message,int max=15000)
 {
  var until=Time.realtimeSinceStartup+max/1000f;
  while(!done()){Check(Time.realtimeSinceStartup<until,message);await Task.Delay(20);}
  await Task.Delay(100);
 }
 static async Task SettingsOpen(){var settings=Get<SettingsPanelView>();Click(Field<UnityEngine.UI.Button>(settings,"openButton"));await Task.Delay(400);Check(settings.IsOpen,"Settings did not open");}
 static async Task Home(){Click(Field<UnityEngine.UI.Button>(Get<SettingsPanelView>(),"homeButton"));await Wait(()=>SceneManager.GetActiveScene().name=="Menu_Scene","Home timeout");}
 static async Task Play()
 {
  Click(Field<UnityEngine.UI.Button>(Get<MenuView>(),"playButton"));
  await Wait(()=>SceneManager.GetActiveScene().name=="Gameplay_Scene"&&Get<BoardInteractionController>()?.Session!=null,"Play timeout");
 }
 static async Task Move(BoardInteractionController board,Vector2Int cell)
 {
  board.SelectCar(board.GetCarView(cell));
  await Wait(()=>board.RunState!=BoardInteractionState.Resolving,"Move timed out");
 }
 public static async Task<object> Run()
 {
  var checks=0;Check(Application.isPlaying&&SceneManager.GetActiveScene().name=="Menu_Scene","Start Play from Menu");Time.timeScale=1;
  var host=EconomyHost.Instance;var audio=AudioHost.Instance;var economy=host.Transactions;var lives=host.Lives;
  var original=economy.Snapshot();
  Check(string.IsNullOrEmpty(original.lives.activeAttemptId),"Run this test from Menu with no active attempt.");
  var prefKeys=new[]{"TTT.Settings.Audio.Music","TTT.Settings.Audio.Sound","TTT.Settings.Audio.Volume","TTT.Progress.LastLevel"};
  var prefExists=prefKeys.ToDictionary(k=>k,k=>PlayerPrefs.HasKey(k));
  var oldProgress=PlayerPrefs.GetInt("TTT.Progress.LastLevel");
  var repoField=typeof(EconomyTransactionService).GetField("repository",BindingFlags.Instance|BindingFlags.NonPublic);
  var originalRepo=(IPlayerSaveRepository)repoField.GetValue(economy);var failing=new FailRepository{Inner=originalRepo};
  var audioSettings=audio.Settings;var originalAudio=audioSettings.Current;
  LevelData fixture=null;
  try
  {
   Check(Get<MenuView>()!=null&&host!=null&&audio!=null&&lives!=null,"Menu services");checks++;
   await SettingsOpen();Check(Time.timeScale==1,"Menu Settings paused global time");checks++;
   var settings=Get<SettingsPanelView>();
   audioSettings.SetMusicEnabled(true);audioSettings.SetSoundEnabled(true);
   Click(Field<UnityEngine.UI.Button>(settings,"musicButton"));Click(Field<UnityEngine.UI.Button>(settings,"soundButton"));Field<UnityEngine.UI.Slider>(settings,"volumeSlider").value=.35f;
   Check(!audioSettings.Current.MusicEnabled&&!audioSettings.Current.SoundEnabled&&Mathf.Abs(audioSettings.Current.MasterVolume-.35f)<.001,"Audio UI did not apply");
   Check(Field<AudioSource>(audio,"musicSource").mute&&Field<AudioSource>(audio,"soundSource").mute&&Mathf.Abs(Field<AudioSource>(audio,"musicSource").volume-.35f)<.001,"AudioSource settings");checks++;
   var reload=new TTT.Settings.AudioSettingsService(new PlayerPrefsAudioSettingsStore());
   Check(!reload.Current.MusicEnabled&&reload.Current.MasterVolume==.35f,"PlayerPrefs not saved");checks++;
   Click(Field<UnityEngine.UI.Button>(settings,"resumeButton"));await Task.Delay(300);Check(!settings.IsOpen,"Settings did not close unscaled");checks++;
   host.Wallet.SetBalance(1000);
   var shop=Get<MenuShopView>();Click(Field<UnityEngine.UI.Button>(shop,"openButton"));await Task.Delay(350);
   var rows=Get<MenuShopView>().GetComponentsInChildren<ShopOfferButtonView>(true);var offer=AssetDatabase.LoadAssetAtPath<TTT.Data.Economy.ShopCatalog>("Assets/ScriptableObjects/Economy/ShopCatalog.asset").Find(rows[0].OfferId);
   var before=economy.Coins;var owned=economy.GetBoosterCount(offer.Items[0].Type);
   Click(rows[0].GetComponent<UnityEngine.UI.Button>());
   Check(economy.Coins==before-offer.Price&&economy.GetBoosterCount(offer.Items[0].Type)==owned+offer.Items[0].Amount,"Shop purchase");checks++;
   Click(Field<UnityEngine.UI.Button>(shop,"closeButton"));await Task.Delay(250);
   lives.SetCountForDebug(1,out _);var lifeView=Get<LivesView>();Click(Field<UnityEngine.UI.Button>(lifeView,"openButton"));
   before=economy.Coins;Click(Field<UnityEngine.UI.Button>(lifeView,"refillButton"));
   Check(lives.Current==5&&economy.Coins==before-lives.RefillPrice,"Menu refill");checks++;
   lives.SetCountForDebug(0,out _);
   Click(Field<UnityEngine.UI.Button>(Get<MenuView>(),"playButton"));await Task.Delay(100);
   Check(SceneManager.GetActiveScene().name=="Menu_Scene"&&Field<GameObject>(lifeView,"popup").activeSelf,"No lives Play gate");checks++;
   lives.SetCountForDebug(5,out _);lifeView.Close();await Play();
   Check(EconomyHost.Instance==host&&AudioHost.Instance==audio&&UnityEngine.Object.FindObjectsByType<EconomyHost>(FindObjectsSortMode.None).Length==1&&UnityEngine.Object.FindObjectsByType<AudioHost>(FindObjectsSortMode.None).Length==1,"Persistent service duplicates");checks++;
   Check(audioSettings.Current.MasterVolume==.35f&&!audioSettings.Current.MusicEnabled,"Settings lost on scene change");checks++;
   Check(!Field<UnityEngine.UI.Button>(Get<EconomyView>(),"openShopButton").gameObject.activeSelf&&!Field<UnityEngine.UI.Button>(Get<LivesView>(),"openButton").gameObject.activeSelf,"Gameplay Shop/Lives not hidden");checks++;
   var board=Get<BoardInteractionController>();Check(!board.InputLocked&&board.State.Cars.Count()>1,"Board not ready");
   await SettingsOpen();Check(Time.timeScale==0&&board.IsPaused,"Gameplay not paused");checks++;
   var revision=board.Session.Revision;var car=board.State.Cars.First();board.SelectCar(board.GetCarView(car.Cell));
   Check(board.Session.Revision==revision&&!Get<BoosterController>().CanUse(BoosterType.Shuffle,out _),"Paused board/boosters accepted input");checks++;
   Click(Field<UnityEngine.UI.Button>(Get<SettingsPanelView>(),"resumeButton"));await Task.Delay(300);
   Check(Time.timeScale==1&&!board.IsPaused,"Resume did not release pause");checks++;
   var finder=new BoardPathfinder();var movable=board.State.Cars.First(c=>finder.TryFindPath(board.State,c.Cell,out _));await Move(board,movable.Cell);
   Check(economy.LivesSnapshot().activeAttemptStarted,"Move did not start attempt");checks++;
   await SettingsOpen();repoField.SetValue(economy,failing);failing.Fail=true;
   Click(Field<UnityEngine.UI.Button>(Get<SettingsPanelView>(),"homeButton"));await Task.Delay(100);
   Check(SceneManager.GetActiveScene().name=="Gameplay_Scene"&&!Get<SceneFlowController>().IsLoading&&Get<SettingsPanelView>().IsOpen,"Failed save still left scene");checks++;
   failing.Fail=false;before=lives.Current;await Home();Check(lives.Current==before-1,"Played Home did not deduct exactly one life");checks++;
   before=lives.Current;await Play();await SettingsOpen();await Home();Check(lives.Current==before,"Unplayed Home spent a life");checks++;
   await Play();board=Get<BoardInteractionController>();var loader=Get<LevelCatalogLoader>();
   fixture=UnityEngine.Object.Instantiate(loader.CurrentLevel);
   var fixtureSO=new SerializedObject(fixture);fixtureSO.FindProperty("levelId").stringValue="menu-settings-test-"+Guid.NewGuid().ToString("N");fixtureSO.ApplyModifiedPropertiesWithoutUndo();
   fixture.SetLayout(3,2,new[]{CellType.Floor,CellType.Floor,CellType.Floor,CellType.Wall,CellType.Wall,CellType.Wall},Enumerable.Range(0,3).Select(x=>new CarSpawnData(new Vector2Int(x,0),movable.Color)).ToArray(),Enumerable.Range(0,3).Select(x=>new Vector2Int(x,0)).ToArray());
   board.Generator.Generate(fixture);before=lives.Current;
   foreach(var x in new[]{0,1,2})await Move(board,new Vector2Int(x,0));
   Check(board.RunState==BoardInteractionState.Won&&lives.Current==before&&Get<LevelRewardController>().RewardSettled,"Win/reward regression");checks++;
   await SettingsOpen();await Home();Check(lives.Current==before,"Win Home spent a life");checks++;
   await Play();loader=Get<LevelCatalogLoader>();Check(loader.LoadLevel(1),"Second level load failed");await SettingsOpen();await Home();await Play();
   Check(Get<LevelCatalogLoader>().CurrentLevelIndex==1,"Menu did not resume last catalog level");checks++;
   board=Get<BoardInteractionController>();lives.SetCountForDebug(0,out _);board.RestartBoard();await Task.Delay(100);
   Check(board.InputLocked&&Field<GameObject>(Get<LivesView>(),"popup").activeSelf,"No lives forced popup lost");checks++;
   await SettingsOpen();await Home();Check(lives.Current==0,"No lives Home spent/created lives");checks++;
   lives.SetCountForDebug(5,out _);
   Debug.Log("TTT Menu/Settings runtime checks passed: "+checks);
   return new{checks,scene=SceneManager.GetActiveScene().name,settingsCrossScene=true,homeSaveFailureHandled=true};
  }
  finally
  {
   Time.timeScale=1;failing.Fail=false;repoField.SetValue(economy,originalRepo);
   if(SceneManager.GetActiveScene().name!="Menu_Scene")
   {
    Get<LivesGameController>()?.TryLeave(out _);
    var operation=SceneManager.LoadSceneAsync("Menu_Scene");
    while(!operation.isDone)await Task.Delay(20);
   }
   if(!economy.TryCommit(economy.Revision,next=>{
    next.coins=original.coins;next.boosters=original.boosters;next.rewardedLevelIds=original.rewardedLevelIds;
    next.completedLevelIds=original.completedLevelIds;next.levelProgressInitialized=original.levelProgressInitialized;
    next.rewardedRunIds=original.rewardedRunIds;
    next.purchaseReceipts=original.purchaseReceipts;next.lives=original.lives.Clone();return true;
   },out var restoreError))throw new Exception("Test save restore failed: "+restoreError);
   originalRepo.Save(economy.Snapshot());
   audioSettings.SetMusicEnabled(originalAudio.MusicEnabled);audioSettings.SetSoundEnabled(originalAudio.SoundEnabled);audioSettings.SetMasterVolume(originalAudio.MasterVolume);
   PlayerPrefs.SetInt("TTT.Progress.LastLevel",oldProgress);
   foreach(var key in prefKeys)if(!prefExists[key])PlayerPrefs.DeleteKey(key);
   PlayerPrefs.Save();
   if(fixture!=null)UnityEngine.Object.Destroy(fixture);
  }
 }
}


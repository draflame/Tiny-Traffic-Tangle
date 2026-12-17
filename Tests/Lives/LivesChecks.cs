using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using TTT.Data.Boosters;
using TTT.Data.Lives;
using TTT.Gameplay.Economy;
using TTT.Gameplay.Lives;
using TTT.Persistence;
public static class LivesChecks
{
    private sealed class Clock:IUtcClock { public long Now=1000;public long UtcNowSeconds=>Now; }
    private sealed class Repository:IPlayerSaveRepository
    {
        public PlayerSaveData Data;public int Saves;public bool Fail;
        public PlayerSaveData Load()=>Data?.Clone();
        public void Save(PlayerSaveData data){if(Fail)throw new IOException("Injected Lives save failure");PlayerSaveValidation.Validate(data);Data=data.Clone();Saves++;}
    }
    public static object Run()
    {
        void Require(bool value,string text){if(!value)throw new Exception(text);}
        var defaults=ScriptableObject.CreateInstance<BoosterInventoryConfig>();var config=ScriptableObject.CreateInstance<LivesConfig>();
        var clock=new Clock();var repo=new Repository();var prefix="ttt.test.lives."+Guid.NewGuid().ToString("N")+".";var checks=0;
        try
        {
            Require(config.MaxLives==5&&config.RecoverySeconds==1800&&config.FullRefillPrice==200,"Unexpected default config.");
            var settings=new SerializedObject(config);settings.FindProperty("recoveryMinutes").intValue=1;settings.ApplyModifiedPropertiesWithoutUndo();
            var economy=new EconomyTransactionService(repo,321,defaults,new PlayerPrefsBoosterStore(prefix));var original=economy.Snapshot();
            var lives=new LivesService(economy,config,clock);
            Require(lives.EnsureInitialized(out _)&&economy.Snapshot().schemaVersion==2&&lives.Current==5&&lives.SecondsUntilNext==0
                &&economy.Coins==321&&economy.GetBoosterCount(BoosterType.Undo)==original.boosters.Single(b=>b.Type==BoosterType.Undo).Amount,"v1 to v2 migration lost economy data.");
            var saves=repo.Saves;Require(lives.EnsureInitialized(out _)&&repo.Saves==saves,"Migration granted/reset twice.");checks++;
            Require(lives.TryOpenAttempt("empty",out _)&&lives.TryFinishAttempt("empty",false,out _)&&lives.Current==5,"Unplayed restart spent a life.");checks++;
            Require(lives.TryOpenAttempt("win",out _)&&lives.TryMarkStarted("win",out _)&&lives.Current==5&&lives.TryFinishAttempt("win",true,out _)&&lives.Current==5,"Win/starting an attempt spent a life.");checks++;
            lives.TryOpenAttempt("loss",out _);lives.TryMarkStarted("loss",out _);lives.TryFinishAttempt("loss",false,out _);
            Require(lives.Current==4&&lives.SecondsUntilNext==60,"Abandon did not spend one/start timer.");
            lives.TryFinishAttempt("loss",false,out _);Require(lives.Current==4,"Attempt settled twice.");checks++;
            saves=repo.Saves;clock.Now+=30;lives.Synchronize(out _);Require(lives.Current==4&&lives.SecondsUntilNext==30&&repo.Saves==saves,"Countdown saved every tick or recovered early.");checks++;
            lives.TryOpenAttempt("second",out _);lives.TryMarkStarted("second",out _);lives.TryFinishAttempt("second",false,out _);
            Require(lives.Current==3&&lives.SecondsUntilNext==30,"Spending another life reset partial recovery.");checks++;
            clock.Now+=30;lives.Synchronize(out _);Require(lives.Current==4&&lives.SecondsUntilNext==60,"Boundary recovery failed.");
            clock.Now-=60;lives.Synchronize(out _);Require(lives.Current==4&&lives.SecondsUntilNext==60,"Backward clock granted/delayed extra lives.");
            clock.Now+=120;lives.Synchronize(out _);Require(lives.Current==5&&lives.SecondsUntilNext==0,"Recovery did not cap/stop at full.");checks++;
            clock.Now+=3600;lives.Synchronize(out _);lives.TryOpenAttempt("no-bank",out _);lives.TryMarkStarted("no-bank",out _);lives.TryFinishAttempt("no-bank",false,out _);
            Require(lives.Current==4&&lives.SecondsUntilNext==60,"Full lives banked idle recovery.");checks++;
            lives.SetCountForDebug(0,out _);clock.Now+=137;lives.Synchronize(out _);Require(lives.Current==2&&lives.SecondsUntilNext==43,"Offline multi-recovery lost remainder.");
            clock.Now+=600;lives.Synchronize(out _);Require(lives.Current==5&&lives.SecondsUntilNext==0,"Long offline recovery exceeded max.");checks++;
            lives.SetCountForDebug(1,out _);clock.Now+=61;var reopened=new LivesService(new EconomyTransactionService(repo,9999,defaults,new PlayerPrefsBoosterStore(prefix)),config,clock);
            reopened.Synchronize(out _);Require(reopened.Current==2&&reopened.SecondsUntilNext==59,"Reopening save reset remaining lives/timer.");
            // Continue with the newly loaded owner so the test never writes through a stale profile.
            economy=new EconomyTransactionService(repo,9999,defaults,new PlayerPrefsBoosterStore(prefix));lives=new LivesService(economy,config,clock);checks++;
            Require(lives.TryRefill(out _)&&lives.Current==5&&economy.Coins==121&&lives.SecondsUntilNext==0,"Paid refill did not commit together.");
            var revision=economy.Revision;Require(!lives.TryRefill(out _)&&economy.Coins==121&&economy.Revision==revision,"Full/double refill spent Coins.");checks++;
            var wallet=new WalletService(economy);wallet.SetBalance(0);lives.SetCountForDebug(2,out _);revision=economy.Revision;
            Require(!lives.TryRefill(out _)&&lives.Current==2&&economy.Coins==0&&economy.Revision==revision,"Unaffordable refill changed save.");checks++;
            wallet.SetBalance(500);repo.Fail=true;revision=economy.Revision;
            Require(!lives.TryRefill(out _)&&lives.Current==2&&economy.Coins==500&&economy.Revision==revision,"Failed refill save partially committed.");repo.Fail=false;checks++;
            lives.TryOpenAttempt("fail-start",out _);repo.Fail=true;Require(!lives.TryMarkStarted("fail-start",out _)&&!economy.LivesSnapshot().activeAttemptStarted,"Failed first-action save marked played.");
            repo.Fail=false;lives.TryFinishAttempt("fail-start",false,out _);Require(lives.Current==2,"Rejected first action spent a life.");checks++;
            clock.Now+=60;repo.Fail=true;Require(!lives.Synchronize(out _)&&lives.Current==2,"Failed recovery save changed live count.");repo.Fail=false;lives.Synchronize(out _);Require(lives.Current==3,"Recovery could not retry.");checks++;
            lives.SetCountForDebug(5,out _);lives.TryOpenAttempt("crash",out _);lives.TryMarkStarted("crash",out _);clock.Now+=10;lives.RecordPause(out _);clock.Now+=30;
            economy=new EconomyTransactionService(repo,200,defaults,new PlayerPrefsBoosterStore(prefix));lives=new LivesService(economy,config,clock);
            Require(lives.RecoverAbandonedAttempt(out _)&&lives.Current==4&&lives.SecondsUntilNext==30,"Interrupted attempt lost offline time or spent twice.");
            lives.RecoverAbandonedAttempt(out _);Require(lives.Current==4,"Recovering the same crash charged twice.");checks++;
            lives.SetCountForDebug(4,out _);lives.TryOpenAttempt("partial-crash",out _);lives.TryMarkStarted("partial-crash",out _);clock.Now+=75;
            economy=new EconomyTransactionService(repo,200,defaults,new PlayerPrefsBoosterStore(prefix));lives=new LivesService(economy,config,clock);lives.RecoverAbandonedAttempt(out _);
            Require(lives.Current==4&&lives.SecondsUntilNext==45,"Recovery capped before settling a lost life and granted too many.");checks++;
            lives.SetCountForDebug(0,out _);lives.EnsureInitialized(out _);Require(lives.Current==0&&!lives.TryOpenAttempt("no-lives",out _),"Zero was reset or allowed a new attempt.");
            var utc=clock.Now;lives.AdvanceRecoveryForDebug(60,out _);Require(lives.Current==1&&clock.Now==utc,"Debug recovery modified clock or failed.");checks++;
            lives.SetCountForDebug(2,out _);lives.TryOpenAttempt("owner",out _);Require(!lives.TryFinishAttempt("stale",false,out _)&&lives.IsAttemptActive("owner")&&lives.Current==2,"Stale callback closed another attempt.");
            lives.TryMarkStarted("owner",out _);saves=repo.Saves;lives.TryMarkStarted("owner",out _);lives.TryOpenAttempt("owner",out _);Require(repo.Saves==saves&&!lives.TryOpenAttempt("other",out _),"Duplicate start wrote/spent again.");lives.TryFinishAttempt("owner",true,out _);checks++;
            lives.SetCountForDebug(5,out _);settings.FindProperty("maxLives").intValue=3;settings.ApplyModifiedPropertiesWithoutUndo();lives.Synchronize(out _);Require(lives.Current==3&&economy.LivesSnapshot().count==3,"Config cap change did not clamp saved count.");checks++;
            lives.SetCountForDebug(0,out _);clock.Now+=315360000;lives.Synchronize(out _);Require(lives.Current==3&&lives.IsFull,"Very long offline interval overflowed.");checks++;
            var invalid=economy.Snapshot();invalid.lives=null;var rejected=false;try{PlayerSaveValidation.Validate(invalid);}catch(InvalidDataException){rejected=true;}
            Require(rejected,"Missing v2 Lives would be treated as a fresh free grant.");checks++;
            invalid=economy.Snapshot();invalid.lives.nextRecoveryUtc=long.MaxValue;rejected=false;
            try{PlayerSaveValidation.Validate(invalid);}catch(InvalidDataException){rejected=true;}
            Require(rejected,"Invalid recovery timestamp could overflow clock arithmetic.");checks++;
            return new{passed=true,checks,migration=true,offline=true,clockRollback=true,paidRefill=true,attemptRules=true,crashOnce=true};
        }
        finally
        {
            foreach(BoosterType type in Enum.GetValues(typeof(BoosterType)))PlayerPrefs.DeleteKey(prefix+"count."+(int)type);
            PlayerPrefs.DeleteKey(prefix+"schemaVersion");PlayerPrefs.DeleteKey(prefix+"initialGrantApplied");PlayerPrefs.Save();
            UnityEngine.Object.DestroyImmediate(defaults);UnityEngine.Object.DestroyImmediate(config);
        }
    }
}

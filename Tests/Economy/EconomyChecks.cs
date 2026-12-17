using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using TTT.Data;
using TTT.Data.Boosters;
using TTT.Data.Economy;
using TTT.Gameplay.Boosters;
using TTT.Gameplay.Economy;
using TTT.Persistence;

public static class EconomyChecks
{
    private sealed class MemoryRepository : IPlayerSaveRepository
    {
        public PlayerSaveData Data;
        public bool Fail;
        public int Saves;
        public PlayerSaveData Load() => Data?.Clone();
        public void Save(PlayerSaveData data)
        { if (Fail) throw new IOException("Injected save failure"); Data=data.Clone(); Saves++; }
    }
    public static object Run()
    {
        void Require(bool condition,string message){if(!condition)throw new Exception(message);}
        var prefix="ttt.test.economy."+Guid.NewGuid().ToString("N")+".";
        var path=Path.GetFullPath(Path.Combine(Application.dataPath,"../Temp/economy-check-"+Guid.NewGuid().ToString("N")+".json"));
        var defaults=ScriptableObject.CreateInstance<BoosterInventoryConfig>();
        var rewardConfig=ScriptableObject.CreateInstance<LevelRewardConfig>();
        var level=ScriptableObject.CreateInstance<LevelData>();var catalog=ScriptableObject.CreateInstance<ShopCatalog>();
        var offer=ScriptableObject.CreateInstance<ShopOfferDefinition>();var checks=0;
        var legacy=new PlayerPrefsBoosterStore(prefix);var repo=new MemoryRepository();
        void Level(string id,LevelDifficulty difficulty){var so=new SerializedObject(level);so.FindProperty("levelId").stringValue=id;so.FindProperty("difficulty").intValue=(int)difficulty;so.ApplyModifiedPropertiesWithoutUndo();}
        try
        {
            legacy.Save(new Dictionary<BoosterType,int>{{BoosterType.Undo,0},{BoosterType.SuperUndo,5},{BoosterType.Shuffle,2},{BoosterType.Magnet,0}});
            var economy=new EconomyTransactionService(repo,200,defaults,legacy);
            Require(economy.Coins==200&&economy.GetBoosterCount(BoosterType.Undo)==0&&economy.GetBoosterCount(BoosterType.SuperUndo)==5
                &&economy.Snapshot().legacyBoostersImported,"Migration lost an existing count/zero.");checks++;
            legacy.Save(Enum.GetValues(typeof(BoosterType)).Cast<BoosterType>().ToDictionary(t=>t,t=>999));
            economy=new EconomyTransactionService(repo,9999,defaults,legacy);
            Require(economy.Coins==200&&economy.GetBoosterCount(BoosterType.Undo)==0,"Migration or initial grant repeated.");checks++;
            var soOffer=new SerializedObject(offer);soOffer.FindProperty("offerId").stringValue="undo-one";soOffer.FindProperty("price").intValue=50;
            var items=soOffer.FindProperty("items");items.arraySize=1;items.GetArrayElementAtIndex(0).FindPropertyRelative("type").enumValueIndex=0;
            items.GetArrayElementAtIndex(0).FindPropertyRelative("amount").intValue=1;soOffer.ApplyModifiedPropertiesWithoutUndo();
            var soCatalog=new SerializedObject(catalog);soCatalog.FindProperty("offers").arraySize=1;soCatalog.FindProperty("offers").GetArrayElementAtIndex(0).objectReferenceValue=offer;soCatalog.ApplyModifiedPropertiesWithoutUndo();
            var shop=new ShopService(economy,catalog);var events=0;economy.Changed+=()=>events++;
            Require(shop.TryPurchase("undo-one","request-1",out _)&&economy.Coins==150&&economy.GetBoosterCount(BoosterType.Undo)==1&&events==1
                &&repo.Data.coins==150&&repo.Data.boosters.Single(b=>b.Type==BoosterType.Undo).Amount==1,"Purchase was not one persistent transaction.");checks++;
            Require(!shop.TryPurchase("undo-one","request-1",out _)&&economy.Coins==150&&events==1,"Duplicate request spent twice.");checks++;
            var reloaded=new EconomyTransactionService(repo,200,defaults,legacy);
            Require(!new ShopService(reloaded,catalog).TryPurchase("undo-one","request-1",out _)&&reloaded.Coins==150,"Receipt did not persist across reload.");checks++;
            var facade=new BoosterInventory(defaults,economy);var facadeEvents=0;facade.Changed+=()=>facadeEvents++;
            Require(facade.TrySpend(BoosterType.Undo)&&economy.GetBoosterCount(BoosterType.Undo)==0&&economy.Coins==150&&facadeEvents==1,"Booster facade did not share economy state.");checks++;
            var wallet=new WalletService(economy);wallet.SetBalance(0);var before=repo.Saves;
            Require(!shop.TryPurchase("undo-one","poor",out _)&&repo.Saves==before&&economy.GetBoosterCount(BoosterType.Undo)==0,"Insufficient funds mutated save.");checks++;
            wallet.SetBalance(100);economy.SetBoosterCounts(new Dictionary<BoosterType,int>{{BoosterType.Undo,int.MaxValue}});
            Require(!shop.TryPurchase("undo-one","overflow",out _)&&economy.Coins==100,"Purchase overflow was accepted.");checks++;
            economy.SetBoosterCounts(new Dictionary<BoosterType,int>{{BoosterType.Undo,3}});
            repo.Fail=true;before=events;var revision=economy.Revision;
            Require(!shop.TryPurchase("undo-one","disk-failure",out _)&&economy.Coins==100&&economy.GetBoosterCount(BoosterType.Undo)==3
                &&economy.Revision==revision&&events==before,"Save failure changed live state.");repo.Fail=false;checks++;
            Require(!economy.TryCommit(revision-1,next=>{next.coins=1;return true;},out _)&&economy.Coins==100,"Stale revision committed.");checks++;
            Require(!economy.TryCommit(economy.Revision,next=>{next.coins=1;return true;},out _,()=>false)&&economy.Coins==100,"Canceled session charged Coins.");checks++;
            wallet.SetBalance(0);var reward=new LevelRewardService(economy,rewardConfig);
            foreach(var tier in new[]{LevelDifficulty.Normal,LevelDifficulty.Hard,LevelDifficulty.SuperHard})
            {Level("tier-"+tier,tier);Require(reward.TryClaim(level,"run-"+tier,out var amount,out _)&&amount==rewardConfig.GetCoins(tier),"Wrong difficulty reward.");}
            Require(economy.Coins==450,"Difficulty rewards did not total correctly.");checks++;
            before=repo.Saves;Require(reward.TryClaim(level,"run-SuperHard",out var replay,out _)&&replay==0&&economy.Coins==450&&repo.Saves==before,"Same run regranted a reward.");checks++;
            Level("tier-SuperHard",LevelDifficulty.Normal);Require(reward.TryClaim(level,"run-SuperHard",out replay,out _)&&replay==0,"Reward run receipt did not deduplicate a retry.");checks++;
            Level("new-save-failure",LevelDifficulty.Hard);repo.Fail=true;
            Require(!reward.TryClaim(level,"failed-run",out _,out _)&&!economy.HasReward(level.LevelId)&&economy.Coins==450,"Failed reward save marked level as claimed.");repo.Fail=false;checks++;
            wallet.SetBalance(int.MaxValue);Require(!reward.TryClaim(level,"overflow-run",out _,out _)&&!economy.HasReward(level.LevelId),"Reward overflow was accepted.");checks++;
            var json=new JsonPlayerSaveRepository(path);Require(json.Load()==null&&!File.Exists(path),"Reading a missing save wrote data.");
            var snapshot=economy.Snapshot();snapshot.coins=77;json.Save(snapshot);snapshot.coins=66;json.Save(snapshot);
            Require(json.Load().coins==66&&File.Exists(path+".bak"),"JSON save/backup failed.");checks++;
            File.WriteAllText(path,"broken");Require(json.Load().coins==77&&new JsonPlayerSaveRepository(path).Load().coins==77,"Backup did not recover corrupt main save.");checks++;
            var future=json.Load();future.schemaVersion=PlayerSaveValidation.CurrentVersion+1;File.WriteAllText(path,JsonUtility.ToJson(future));var rejected=false;
            try{json.Load();}catch(NotSupportedException){rejected=true;}Require(rejected,"Future save silently downgraded.");checks++;
            File.WriteAllText(path,"{}");File.WriteAllText(path+".bak","{}");rejected=false;
            try{json.Load();}catch(InvalidDataException){rejected=true;}Require(rejected&&File.ReadAllText(path)=="{}","Corrupt saves were silently reset/overwritten.");checks++;
            return new{passed=true,checks,migrationOnce=true,atomicPurchase=true,receiptDedup=true,rewardsByDifficulty=true,winReceiptDedup=true,backupRecovery=true};
        }
        finally
        {
            foreach(BoosterType type in Enum.GetValues(typeof(BoosterType)))PlayerPrefs.DeleteKey(prefix+"count."+(int)type);
            PlayerPrefs.DeleteKey(prefix+"initialGrantApplied");PlayerPrefs.DeleteKey(prefix+"schemaVersion");PlayerPrefs.Save();
            foreach(var file in new[]{path,path+".bak",path+".tmp"})if(File.Exists(file))File.Delete(file);
            foreach(var asset in new UnityEngine.Object[]{defaults,rewardConfig,level,catalog,offer})UnityEngine.Object.DestroyImmediate(asset);
        }
    }
}

using System;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using TTT.Data;
using TTT.Data.Boosters;
using TTT.Gameplay;
using TTT.Gameplay.Boosters;
using TTT.Gameplay.Solving;
using TTT.Persistence;

public static class BoosterLogicChecks
{
    public static object Run()
    {
        void Require(bool value,string text){if(!value)throw new Exception(text);}
        var colors=Enumerable.Range(0,4).Select(i=>{ var color=ScriptableObject.CreateInstance<CarColorDefinition>(); color.name="TestColor"+i; return color; }).ToArray();
        var level=ScriptableObject.CreateInstance<LevelData>();
        var rules=ScriptableObject.CreateInstance<BoosterRulesConfig>();
        var inventoryConfig=ScriptableObject.CreateInstance<BoosterInventoryConfig>();
        var prefix="ttt.test.boosters."+Guid.NewGuid().ToString("N")+".";
        var checks=0;
        void Move(GameSession session,int x,int y=0)
        {
            Require(new BoardPathfinder().TryFindPath(session.Board,new Vector2Int(x,y),out var path),"No path in fixture.");
            Require(session.TryMove(new Vector2Int(x,y),path,out _),"Move failed.");
            session.SetPhase(session.Evaluate());
        }
        string BoardKey(GameSession s)=>string.Join(";",s.Board.Cars.OrderBy(c=>c.Cell.x).ThenBy(c=>c.Cell.y).Select(c=>c.Cell+":"+c.Color.name));
        try
        {
            var terrain=new CellType[24];
            for(var x=0;x<12;x++)terrain[x]=CellType.Floor;
            var spawns=Enumerable.Range(0,12).Select(x=>new CarSpawnData(new Vector2Int(x,0),colors[x/3])).ToArray();
            level.SetLayout(12,2,terrain,spawns,Enumerable.Range(0,12).Select(x=>new Vector2Int(x,0)).ToArray());
            var levelSettings=new SerializedObject(level); levelSettings.FindProperty("levelId").stringValue="booster-logic-test"; levelSettings.ApplyModifiedPropertiesWithoutUndo();
            var session=new GameSession(level);
            Move(session,0);Move(session,3);Move(session,1);
            Require(session.Queue.Cars.Last().Cell==new Vector2Int(3,0),"Fixture should have insertion in the middle.");
            var undo=new UndoBooster();
            Require(undo.TryPlan(session,rules,out var plan,out _)&&plan.Returns[0].Car.Cell==new Vector2Int(1,0),"Undo used slot order instead of click history.");
            Require(session.Commit(plan)&&!session.Commit(plan),"Revision should reject a double/stale commit.");
            Require(session.Board.IsOccupied(new Vector2Int(1,0))&&session.Queue.Count==2,"Undo did not restore the original cell.");
            Require(undo.TryPlan(session,rules,out plan,out _)&&plan.Returns[0].Car.Cell.x==3&&session.Commit(plan),"Second Undo used wrong history.");
            Require(undo.TryPlan(session,rules,out plan,out _)&&session.Commit(plan)&&session.Queue.Count==0&&!undo.CanUse(session,out _),"Repeated Undo failed.");checks++;

            session=new GameSession(level);Move(session,0);Move(session,3);Move(session,1);Move(session,2);
            Require(session.Queue.Count==1&&!undo.CanUse(session,out _),"Match should clear normal Undo.");
            Require(new SuperUndoBooster().TryPlan(session,rules,out plan,out _)&&plan.Returns.Length==1,"Super Undo lost surviving records after a match.");
            session.Commit(plan);
            Require(session.Board.RemainingCarCount==9&&session.Queue.Count==0,"Super Undo resurrected consumed cars.");checks++;

            session=new GameSession(level);
            foreach(var x in new[]{0,1,3,4,6,7,9})Move(session,x);
            Require(session.Phase==BoardInteractionState.Lost&&session.Queue.Count==7,"Full queue fixture is incorrect.");
            var magnet=new MagnetBooster();
            Require(magnet.TryPlan(session,rules,out plan,out _)&&plan.AffectedCars.Length==3,"Magnet failed with full queue.");
            Require(plan.AffectedCars.Count(c=>session.Queue.Cars.Any(q=>q.Cell==c.Cell))==2,"Magnet did not prioritize two queued cars.");
            Require(session.Commit(plan)&&session.Queue.Count==5&&session.Board.RemainingCarCount==4,"Magnet exceeded capacity or removed wrong cars.");
            Require(session.History.LastUndo==null&&session.History.ReturnOrder.Length==5,"Magnet history cleanup failed.");checks++;
            Require(new SuperUndoBooster().TryPlan(session,rules,out plan,out _),"Super Undo failed after Magnet.");
            session.Commit(plan);Require(session.Queue.Count==0&&session.Board.RemainingCarCount==9,"Super Undo after Magnet changed consume progress.");checks++;

            session=new GameSession(level);Move(session,0);
            Require(new MagnetBooster().TryPlan(session,rules,out plan,out _)&&plan.AffectedCars.Count(c=>session.Queue.Cars.Any(q=>q.Cell==c.Cell))==1,"Magnet should combine one queued car with two board cars.");checks++;
            var before=BoardKey(session);
            var shuffle=new ShuffleBooster(new System.Random(77));
            Require(shuffle.TryPlan(session,rules,out plan,out var error),"Shuffle failed: "+error);
            Require(BoardKey(session)==before&&BoardKey(plan.Next)!=before,"Planning mutated source or produced identical colors.");
            foreach(var color in colors)Require(session.Board.Cars.Count(c=>c.Color==color)==plan.Next.Board.Cars.Count(c=>c.Color==color),"Shuffle changed color counts.");
            Require(plan.Next.Queue.Cars[0].Color==session.Queue.Cars[0].Color&&plan.Next.History.LastUndo!=null,"Shuffle changed queue/history.");
            Require(new BoardSolver().Solve(plan.Next.Board,plan.Next.Queue).IsSolvable,"Shuffle accepted an unproven candidate.");checks++;
            var serializedRules=new SerializedObject(rules);serializedRules.FindProperty("shuffleSearchLimit").intValue=1;serializedRules.ApplyModifiedPropertiesWithoutUndo();
            Require(!shuffle.TryPlan(session,rules,out _,out _)&&BoardKey(session)==before,"Shuffle search limit mutated state.");checks++;

            var narrow=new CellType[9];for(var y=0;y<3;y++)narrow[y*3]=CellType.Floor;
            level.SetLayout(3,3,narrow,Enumerable.Range(0,3).Select(y=>new CarSpawnData(new Vector2Int(0,y),colors[0])).ToArray(),new[]{Vector2Int.zero});
            session=new GameSession(level);Move(session,0,0);Move(session,0,1);
            Require(new SuperUndoBooster().TryPlan(session,rules,out plan,out _)&&plan.Returns[0].Car.Cell.y==1,"Return order should be reverse chronological.");checks++;
            session=new GameSession(level);
            Require(magnet.TryPlan(session,rules,out plan,out _)&&plan.AffectedCars.Any(c=>c.Cell.y==2),"Magnet should reach blocked cars.");
            session.Commit(plan);Require(session.Evaluate()==BoardInteractionState.Won,"Magnet did not win on last triple.");checks++;

            var store=new PlayerPrefsBoosterStore(prefix);
            var inventory=new BoosterInventory(inventoryConfig,store);
            Require(inventory.GetCount(BoosterType.Undo)==inventoryConfig.GetStartingAmount(BoosterType.Undo),"Initial grant is wrong.");
            Require(inventory.TrySpend(BoosterType.Undo,inventory.GetCount(BoosterType.Undo)),"Spend failed.");
            var reload=new BoosterInventory(inventoryConfig,store);
            Require(reload.GetCount(BoosterType.Undo)==0&&!reload.TrySpend(BoosterType.Undo),"Zero stock was refilled or overspent.");
            reload.Grant(BoosterType.Undo,2);Require(new BoosterInventory(inventoryConfig,store).GetCount(BoosterType.Undo)==2,"Grant did not persist.");
            PlayerPrefs.SetInt(prefix+"count.0",-10);
            Require(new BoosterInventory(inventoryConfig,store).GetCount(BoosterType.Undo)==0,"Negative save was not clamped.");
            PlayerPrefs.DeleteKey(prefix+"count.3");
            Require(new BoosterInventory(inventoryConfig,store).GetCount(BoosterType.Magnet)==0,"Missing entry after initialization should not regrant a starting pack.");checks++;
            return new{passed=true,checks,undoMiddle=true,matchBarrier=true,fullQueueMagnet=true,shuffleProven=true,prefsPersist=true};
        }
        finally
        {
            foreach(BoosterType type in Enum.GetValues(typeof(BoosterType)))PlayerPrefs.DeleteKey(prefix+"count."+(int)type);
            PlayerPrefs.DeleteKey(prefix+"schemaVersion");PlayerPrefs.DeleteKey(prefix+"initialGrantApplied");PlayerPrefs.Save();
            UnityEngine.Object.DestroyImmediate(level);UnityEngine.Object.DestroyImmediate(rules);UnityEngine.Object.DestroyImmediate(inventoryConfig);
            foreach(var color in colors)UnityEngine.Object.DestroyImmediate(color);
        }
    }
}

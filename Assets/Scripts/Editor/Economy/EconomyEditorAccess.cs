using System;
using System.IO;
using System.Linq;
using TTT.Data.Boosters;
using TTT.Data.Economy;
using TTT.Gameplay.Economy;
using TTT.Persistence;
using UnityEditor;
using UnityEngine;
namespace TTT.Editor.Economy
{
    public static class EconomyEditorAccess
    {
        private static EconomyTransactionService cached;
        private static DateTime lastWrite;
        public static bool HasSave => File.Exists(JsonPlayerSaveRepository.DefaultPath) || File.Exists(JsonPlayerSaveRepository.DefaultPath + ".bak");
        public static EconomyTransactionService Open()
        {
            if (Application.isPlaying && EconomyHost.Instance != null) return EconomyHost.Instance.Transactions;
            var modified = File.Exists(JsonPlayerSaveRepository.DefaultPath) ? File.GetLastWriteTimeUtc(JsonPlayerSaveRepository.DefaultPath) : DateTime.MinValue;
            if (cached == null || modified != lastWrite)
            {
                var config = Find<EconomyConfig>(); var boosters = Find<BoosterInventoryConfig>();
                if (config == null || boosters == null) throw new InvalidOperationException("Create Economy and Booster Inventory configs first.");
                cached = new EconomyTransactionService(new JsonPlayerSaveRepository(), config.StartingCoins, boosters);
                lastWrite = File.GetLastWriteTimeUtc(JsonPlayerSaveRepository.DefaultPath);
            }
            return cached;
        }
        private static T Find<T>() where T : ScriptableObject
        {
            var id = AssetDatabase.FindAssets("t:" + typeof(T).Name).FirstOrDefault();
            return id == null ? null : AssetDatabase.LoadAssetAtPath<T>(AssetDatabase.GUIDToAssetPath(id));
        }
    }
}

using System.Linq;
using TTT.Data.Lives;
using TTT.Editor.Economy;
using TTT.Gameplay.Economy;
using TTT.Gameplay.Lives;
using UnityEditor;
using UnityEngine;
namespace TTT.Editor.Lives
{
    public static class LivesEditorAccess
    {
        private static LivesService cached;
        private static EconomyTransactionService owner;
        public static LivesService Open()
        {
            if (Application.isPlaying && EconomyHost.Instance != null) return EconomyHost.Instance.Lives;
            var economy = EconomyEditorAccess.Open();
            if (cached == null || owner != economy)
            {
                var id = AssetDatabase.FindAssets("t:LivesConfig").FirstOrDefault();
                if (id == null) throw new System.InvalidOperationException("Create a LivesConfig first.");
                var config = AssetDatabase.LoadAssetAtPath<LivesConfig>(AssetDatabase.GUIDToAssetPath(id));
                owner = economy; cached = new LivesService(economy, config, new SystemUtcClock());
            }
            return cached;
        }
    }
}

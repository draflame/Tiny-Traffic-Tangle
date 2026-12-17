using System;
using TTT.Data;
using UnityEditor;
namespace TTT.Editor.LevelPainting
{
    public static class LevelIdentityValidator
    {
        public static void ValidateForSave(string levelId, string destinationPath)
        {
            foreach (var guid in AssetDatabase.FindAssets("t:LevelData"))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                if (string.Equals(path, destinationPath, StringComparison.OrdinalIgnoreCase)) continue;
                var existing = AssetDatabase.LoadAssetAtPath<LevelData>(path);
                if (existing != null && existing.LevelId == levelId)
                    throw new InvalidOperationException($"Level ID '{levelId}' is already used by '{existing.name}'. Choose a unique Level ID before saving a new level or Save As copy.");
            }
        }
    }
}

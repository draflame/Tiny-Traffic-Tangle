using System;
using TTT.Data;
using UnityEditor;

namespace TTT.Editor.LevelPainting
{
    public static class LevelCatalogWriter
    {
        public static void ValidateTarget(LevelCatalog catalog)
        {
            if (catalog == null) throw new ArgumentNullException(nameof(catalog), "Choose a target catalog before saving.");
            if (!AssetDatabase.GetAssetPath(catalog).StartsWith("Assets/", StringComparison.Ordinal))
                throw new ArgumentException("The target catalog must be a saved asset inside Assets.", nameof(catalog));
        }

        public static int IndexOf(LevelCatalog catalog, LevelData level)
        {
            if (catalog == null || level == null) return -1;
            for (var i = 0; i < catalog.Count; i++)
                if (catalog.TryGetLevel(i, out var entry) && entry == level) return i;
            return -1;
        }

        public static bool AddIfMissing(LevelCatalog catalog, LevelData level)
        {
            ValidateTarget(catalog);
            if (level == null || !AssetDatabase.Contains(level))
                throw new ArgumentException("Save the level as an asset before adding it to a catalog.", nameof(level));
            if (IndexOf(catalog, level) >= 0) return false;

            var serialized = new SerializedObject(catalog);
            var levels = serialized.FindProperty("levels");
            var index = levels.arraySize;
            levels.arraySize++;
            levels.GetArrayElementAtIndex(index).objectReferenceValue = level;
            serialized.ApplyModifiedProperties();
            AssetDatabase.SaveAssetIfDirty(catalog);
            return true;
        }
    }
}

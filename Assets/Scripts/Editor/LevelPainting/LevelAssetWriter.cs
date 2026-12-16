using System;
using System.Collections.Generic;
using TTT.Data;
using TTT.Validation;
using UnityEditor;
using UnityEngine;

namespace TTT.Editor.LevelPainting
{
    public static class LevelAssetWriter
    {
        public static List<string> Validate(LevelDraft draft)
        {
            var temporary = ScriptableObject.CreateInstance<LevelData>();
            try
            {
                draft.WriteTo(temporary);
                return LevelDataValidator.Validate(temporary);
            }
            finally { UnityEngine.Object.DestroyImmediate(temporary); }
        }

        public static LevelData Save(LevelDraft draft, string path)
        {
            if (!path.StartsWith("Assets/", StringComparison.Ordinal) || !path.EndsWith(".asset", StringComparison.OrdinalIgnoreCase))
                throw new ArgumentException("Choose a .asset path inside Assets.", nameof(path));
            var existing = AssetDatabase.LoadMainAssetAtPath(path);
            if (existing != null && !(existing is LevelData))
                throw new ArgumentException("The destination contains another asset type.", nameof(path));
            var level = existing as LevelData;
            if (level == null)
            {
                level = ScriptableObject.CreateInstance<LevelData>();
                try
                {
                    draft.WriteTo(level);
                    AssetDatabase.CreateAsset(level, path);
                }
                catch
                {
                    UnityEngine.Object.DestroyImmediate(level);
                    throw;
                }
            }
            else
            {
                Undo.RegisterCompleteObjectUndo(level, "Save Level Layout");
                draft.WriteTo(level);
                EditorUtility.SetDirty(level);
            }
            AssetDatabase.SaveAssetIfDirty(level);
            return level;
        }
    }
}

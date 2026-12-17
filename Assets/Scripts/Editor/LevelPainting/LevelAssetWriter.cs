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

        public static LevelSolvabilityResult CheckSolvability(LevelDraft draft,
            int maxStates = LevelSolver.DefaultSearchLimit, Func<int, bool> shouldCancel = null)
        {
            var snapshot = EditorJsonUtility.ToJson(draft);
            var temporary = ScriptableObject.CreateInstance<LevelData>();
            try
            {
                draft.WriteTo(temporary);
                var result = new LevelSolver().Solve(temporary, maxStates, shouldCancel);
                result.DraftSnapshot = snapshot;
                return result;
            }
            finally { UnityEngine.Object.DestroyImmediate(temporary); }
        }

        public static LevelData Save(LevelDraft draft, string path, LevelSolvabilityResult proof = null,
            LevelCatalog catalog = null)
        {
            if (catalog != null) LevelCatalogWriter.ValidateTarget(catalog);
            if (!path.StartsWith("Assets/", StringComparison.Ordinal) || !path.EndsWith(".asset", StringComparison.OrdinalIgnoreCase))
                throw new ArgumentException("Choose a .asset path inside Assets.", nameof(path));
            var errors = Validate(draft);
            if (errors.Count > 0) throw new InvalidOperationException("Level cannot be saved.\n" + string.Join("\n", errors));
            LevelIdentityValidator.ValidateForSave(draft.LevelId, path);
            if (proof == null || !proof.IsSolvable || proof.DraftSnapshot != EditorJsonUtility.ToJson(draft))
                proof = CheckSolvability(draft);
            if (!proof.IsSolvable) throw new InvalidOperationException("Level cannot be saved.\n" + proof.Message);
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
            if (catalog != null) LevelCatalogWriter.AddIfMissing(catalog, level);
            return level;
        }
    }
}

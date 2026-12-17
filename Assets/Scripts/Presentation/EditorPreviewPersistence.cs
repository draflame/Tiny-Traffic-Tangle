using UnityEngine;
namespace TTT.Presentation
{
    public static class EditorPreviewPersistence
    {
        [System.Diagnostics.Conditional("UNITY_EDITOR")]
        public static void Record(Component owner)
        {
#if UNITY_EDITOR
            if (Application.isPlaying) return;
            UnityEditor.EditorUtility.SetDirty(owner);
            if (UnityEditor.PrefabUtility.IsPartOfPrefabInstance(owner))
                UnityEditor.PrefabUtility.RecordPrefabInstancePropertyModifications(owner);
#endif
        }
    }
}

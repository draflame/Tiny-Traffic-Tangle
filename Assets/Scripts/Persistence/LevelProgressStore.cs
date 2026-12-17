using TTT.Data;
using UnityEngine;
namespace TTT.Persistence
{
    public static class LevelProgressStore
    {
        private const string Key = "TTT.Progress.LastLevel";
        public static int Read(LevelCatalog catalog) => Mathf.Clamp(PlayerPrefs.GetInt(Key, 0), 0, Mathf.Max(0, (catalog != null ? catalog.Count : 0) - 1));
        public static void Save(int index) { PlayerPrefs.SetInt(Key, Mathf.Max(0, index)); PlayerPrefs.Save(); }
    }
}

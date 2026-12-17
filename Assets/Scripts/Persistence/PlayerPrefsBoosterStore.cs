using System;
using System.Collections.Generic;
using TTT.Data.Boosters;
using UnityEngine;

namespace TTT.Persistence
{
    public sealed class PlayerPrefsBoosterStore : IBoosterInventoryStore
    {
        private readonly string prefix;
        public PlayerPrefsBoosterStore(string prefix = "ttt.boosters.") { this.prefix = prefix; }
        private string Key(BoosterType type) => prefix + "count." + (int)type;
        public Dictionary<BoosterType, int> Load(BoosterInventoryConfig config)
        {
            var counts = Read(config);
            Save(counts);
            return counts;
        }
        public Dictionary<BoosterType, int> Read(BoosterInventoryConfig config = null)
        {
            var counts = new Dictionary<BoosterType, int>();
            var initialized = PlayerPrefs.GetInt(prefix + "initialGrantApplied", 0) == 1;
            foreach (BoosterType type in Enum.GetValues(typeof(BoosterType)))
                counts[type] = Mathf.Max(0, PlayerPrefs.GetInt(Key(type), initialized || config == null ? 0 : config.GetStartingAmount(type)));
            return counts;
        }
        public void Save(IReadOnlyDictionary<BoosterType, int> counts)
        {
            foreach (var pair in counts) PlayerPrefs.SetInt(Key(pair.Key), Mathf.Max(0, pair.Value));
            PlayerPrefs.SetInt(prefix + "initialGrantApplied", 1);
            PlayerPrefs.SetInt(prefix + "schemaVersion", 1);
            PlayerPrefs.Save();
        }
    }
}

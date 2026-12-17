using System.Collections.Generic;
using TTT.Data.Boosters;

namespace TTT.Persistence
{
    public interface IBoosterInventoryStore
    {
        Dictionary<BoosterType, int> Load(BoosterInventoryConfig config);
        void Save(IReadOnlyDictionary<BoosterType, int> counts);
    }
}

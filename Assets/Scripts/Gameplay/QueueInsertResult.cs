using System;
using System.Collections.Generic;
using TTT.Data;

namespace TTT.Gameplay
{
    public sealed class QueueInsertResult
    {
        public int InsertIndex { get; }
        public IReadOnlyList<CarSpawnData> CarsBeforeMatch { get; }
        public IReadOnlyList<CarSpawnData> MatchedCars { get; }
        public IReadOnlyList<CarSpawnData> RemainingCars { get; }

        internal QueueInsertResult(int insertIndex, CarSpawnData[] beforeMatch,
            CarSpawnData[] matched, CarSpawnData[] remaining)
        {
            InsertIndex = insertIndex;
            CarsBeforeMatch = Array.AsReadOnly(beforeMatch);
            MatchedCars = Array.AsReadOnly(matched);
            RemainingCars = Array.AsReadOnly(remaining);
        }
    }
}

using System;
using TTT.Data;
using TTT.Data.Boosters;

namespace TTT.Gameplay.Boosters
{
    public sealed class BoosterActionPlan
    {
        public BoosterType Type { get; }
        public GameSession Source { get; }
        public int Revision { get; }
        public GameSession Next { get; }
        public CarTransitRecord[] Returns { get; }
        public CarSpawnData[] AffectedCars { get; }
        public BoosterActionPlan(BoosterType type, GameSession source, GameSession next,
            CarTransitRecord[] returns = null, CarSpawnData[] affected = null)
        { Type = type; Source = source; Revision = source.Revision; Next = next;
            Returns = returns ?? Array.Empty<CarTransitRecord>(); AffectedCars = affected ?? Array.Empty<CarSpawnData>(); }
    }
}

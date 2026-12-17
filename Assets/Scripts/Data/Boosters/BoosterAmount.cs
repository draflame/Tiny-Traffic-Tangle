using System;
using UnityEngine;

namespace TTT.Data.Boosters
{
    [Serializable]
    public struct BoosterAmount
    {
        [SerializeField] private BoosterType type;
        [SerializeField, Min(0)] private int amount;
        public BoosterType Type => type;
        public int Amount => Mathf.Max(0, amount);
        public BoosterAmount(BoosterType type, int amount) { this.type = type; this.amount = amount; }
    }
}

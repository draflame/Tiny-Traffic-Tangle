using System;
using UnityEngine;

namespace TTT.Data
{
    [Serializable]
    public struct CarSpawnData
    {
        [SerializeField] private Vector2Int cell;
        [SerializeField] private CarColorDefinition color;

        public Vector2Int Cell => cell;
        public CarColorDefinition Color => color;

        public CarSpawnData(Vector2Int cell, CarColorDefinition color)
        {
            this.cell = cell;
            this.color = color;
        }
    }
}

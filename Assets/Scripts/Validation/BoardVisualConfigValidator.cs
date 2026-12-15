using System.Collections.Generic;
using TTT.Data;
using TTT.Presentation;
using UnityEngine;

namespace TTT.Validation
{
    public static class BoardVisualConfigValidator
    {
        public static List<string> Validate(BoardVisualConfig config)
        {
            var errors = new List<string>();
            if (config == null)
            {
                errors.Add("Board visual config is missing.");
                return errors;
            }

            var size = config.CellSize;
            if (!PositiveFinite(size.x) || !PositiveFinite(size.y))
                errors.Add("Cell size must be finite and positive.");
            if (!PositiveFinite(config.BorderWidth) || !PositiveFinite(config.BorderHeight))
                errors.Add("Border width and height must be finite and positive.");
            if (config.WallPadding < 0) errors.Add("Wall padding must be nonnegative.");
            if (config.FloorPrefab == null) errors.Add("Floor prefab is missing.");
            if (config.WallPrefab == null) errors.Add("Wall prefab is missing.");
            if (config.BorderPrefab == null) errors.Add("Border prefab is missing.");
            if (config.CarPrefab == null) errors.Add("Car prefab is missing.");
            else if (!config.CarPrefab.TryGetComponent<CarView>(out _))
                errors.Add("Car prefab requires CarView on its root.");
            return errors;
        }

        private static bool PositiveFinite(float value)
        {
            return value > 0f && !float.IsInfinity(value);
        }
    }
}

using System.Collections.Generic;
using UnityEngine;

namespace TTT.Presentation
{
    public sealed class CarMotionPath
    {
        private readonly List<Vector3> points = new List<Vector3>();
        private readonly List<float> distances = new List<float>();
        private readonly List<int> corners = new List<int>();

        public int Count => points.Count;
        public float TotalLength => distances[distances.Count - 1];
        public Vector3 this[int index] => points[index];

        public CarMotionPath(Vector3 start, IReadOnlyList<Vector3> route)
        {
            points.Add(start);
            distances.Add(0f);
            foreach (var point in route)
            {
                var distance = Vector3.Distance(points[points.Count - 1], point);
                if (distance < 0.0001f) continue;
                distances.Add(TotalLength + distance);
                points.Add(point);
            }
            for (var i = 1; i < points.Count - 1; i++)
                if (Vector3.Angle(points[i] - points[i - 1], points[i + 1] - points[i]) >= 10f) corners.Add(i);
        }

        public float DistanceToNextCorner(int targetPointIndex, float travelled)
        {
            foreach (var corner in corners)
                if (corner >= targetPointIndex) return Mathf.Max(0f, distances[corner] - travelled);
            return float.PositiveInfinity;
        }
    }
}

using System.Collections.Generic;
using TTT.Level;
using UnityEngine;

namespace TTT.Presentation
{
    [DisallowMultipleComponent, RequireComponent(typeof(LineRenderer))]
    public sealed class BoardPathView : MonoBehaviour
    {
        [SerializeField] private float height = 0.09f;
        [SerializeField] private Color pathColor = new Color(0.3f, 1f, 0.55f);
        private LineRenderer line;

        private LineRenderer Line => line != null ? line : line = GetComponent<LineRenderer>();

        public void Show(IReadOnlyList<Vector2Int> cells, BoardGenerator generator)
        {
            var setup = generator.GetComponent<LevelSetup>();
            var points = new Vector3[cells.Count + 1];
            for (var i = 0; i < cells.Count; i++)
                points[i] = generator.GeneratedRoot.TransformPoint(generator.CellToLocal(cells[i]) + Vector3.up * height);
            var exit = cells[cells.Count - 1];
            var end = generator.CellToLocal(exit);
            end.z -= (setup.VisualConfig.WallPadding + 0.5f) * setup.VisualConfig.CellSize.y;
            points[points.Length - 1] = generator.GeneratedRoot.TransformPoint(end + Vector3.up * height);
            Line.useWorldSpace = true;
            Line.startColor = pathColor;
            Line.endColor = pathColor;
            Line.positionCount = points.Length;
            Line.SetPositions(points);
            Line.enabled = true;
        }

        public void Clear()
        {
            Line.positionCount = 0;
            Line.enabled = false;
        }
    }
}

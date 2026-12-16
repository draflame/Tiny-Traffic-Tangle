using System;
using System.Collections.Generic;
using TTT.Level;
using UnityEngine;

namespace TTT.Presentation
{
    public sealed class CarRouteBuilder
    {
        public List<Vector3> Build(BoardGeometry geometry, Transform boardFrame,
            IReadOnlyList<Vector2Int> cells, float transitLaneZ, Vector3 slotPosition)
        {
            if (cells == null || cells.Count == 0) throw new ArgumentException("An exit path is required.", nameof(cells));
            if (cells[cells.Count - 1].y != 0 || transitLaneZ >= geometry.BottomEdgeZ)
                throw new ArgumentException("The route must leave the bottom edge before entering the transit lane.");
            var points = new List<Vector3>();
            void Add(Vector3 local)
            {
                var world = boardFrame.TransformPoint(local);
                if (points.Count == 0 || (points[points.Count - 1] - world).sqrMagnitude > 0.000001f) points.Add(world);
            }
            foreach (var cell in cells) Add(geometry.CellToLocal(cell));
            var exit = geometry.CellToLocal(cells[cells.Count - 1]);
            // Keep the exit's X until the whole rotating car can clear the board.
            Add(new Vector3(exit.x, 0f, geometry.BottomEdgeZ));
            Add(new Vector3(exit.x, 0f, transitLaneZ));
            var slot = boardFrame.InverseTransformPoint(slotPosition);
            Add(new Vector3(slot.x, 0f, transitLaneZ));
            Add(slot);
            return points;
        }
    }
}

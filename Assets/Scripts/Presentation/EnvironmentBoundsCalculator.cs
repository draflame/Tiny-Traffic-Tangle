using UnityEngine;

namespace TTT.Presentation
{
    public static class EnvironmentBoundsCalculator
    {
        public static Rect Calculate(Camera camera, Transform boardFrame, float surfaceHeight,
            Rect minimumBounds, float padding)
        {
            var min = minimumBounds.min;
            var max = minimumBounds.max;
            if (camera != null)
            {
                var plane = new Plane(boardFrame.up, boardFrame.TransformPoint(new Vector3(0f, surfaceHeight, 0f)));
                for (var i = 0; i < 4; i++)
                {
                    var ray = camera.ViewportPointToRay(new Vector3(i & 1, (i >> 1) & 1, 0f));
                    if (!plane.Raycast(ray, out var distance)) continue;
                    var local = boardFrame.InverseTransformPoint(ray.GetPoint(distance));
                    min = Vector2.Min(min, new Vector2(local.x, local.z));
                    max = Vector2.Max(max, new Vector2(local.x, local.z));
                }
            }
            return Rect.MinMaxRect(min.x - padding, min.y - padding, max.x + padding, max.y + padding);
        }
    }
}

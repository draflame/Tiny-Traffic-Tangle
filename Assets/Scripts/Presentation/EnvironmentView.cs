using TTT.Data;
using TTT.Level;
using UnityEngine;
using UnityEngine.Rendering;

namespace TTT.Presentation
{
    [ExecuteAlways, DisallowMultipleComponent, RequireComponent(typeof(BoardLayoutController))]
    public sealed class EnvironmentView : MonoBehaviour
    {
        [SerializeField] private EnvironmentConfig config;
        [SerializeField] private Camera targetCamera;
        [SerializeField, HideInInspector] private Transform generatedRoot;
        private BoardLayoutController layout;
        private LevelSetup setup;

        public Transform GeneratedRoot => generatedRoot;
        public Rect CoverageBounds { get; private set; }

        private void OnEnable()
        {
            layout = GetComponent<BoardLayoutController>();
            setup = GetComponent<LevelSetup>();
            layout.LayoutChanged += Refresh;
            Refresh();
        }

        private void OnDisable()
        {
            if (layout != null) layout.LayoutChanged -= Refresh;
            if (generatedRoot != null) generatedRoot.gameObject.SetActive(false);
        }

        private void LateUpdate() => Refresh();

        [ContextMenu("Refresh Environment")]
        public void Refresh()
        {
            if (config == null || config.RoadMaterial == null || config.SurroundMaterial == null
                || layout == null || setup == null || setup.Level == null || setup.BoardRoot == null
                || setup.VisualConfig == null || layout.Geometry.Height < 1) return;

            if (generatedRoot == null)
            {
                generatedRoot = new GameObject("GeneratedEnvironment").transform;
                generatedRoot.SetParent(setup.BoardRoot, false);
            }
            if (!generatedRoot.gameObject.activeSelf) generatedRoot.gameObject.SetActive(true);
            var visual = setup.VisualConfig;
            var geometry = layout.Geometry;
            var halfWidth = (geometry.Width * 0.5f + visual.WallPadding) * geometry.CellSize.x;
            var top = (geometry.Height * 0.5f + visual.WallPadding) * geometry.CellSize.y;
            var width = Mathf.Max(halfWidth, layout.QueueHalfSize.x);
            var minimum = Rect.MinMaxRect(-width, layout.QueueCenterZ - layout.QueueHalfSize.y,
                width, top);
            CoverageBounds = EnvironmentBoundsCalculator.Calculate(targetCamera != null ? targetCamera : Camera.main,
                setup.BoardRoot, config.RoadHeight, minimum, config.CoveragePadding);
            var bounds = CoverageBounds;
            SetSurface("Road", bounds, config.RoadHeight, config.RoadMaterial);
            SetSurface("SurroundLeft", Rect.MinMaxRect(bounds.xMin, geometry.BottomEdgeZ, -halfWidth, bounds.yMax),
                config.SurroundHeight, config.SurroundMaterial);
            SetSurface("SurroundRight", Rect.MinMaxRect(halfWidth, geometry.BottomEdgeZ, bounds.xMax, bounds.yMax),
                config.SurroundHeight, config.SurroundMaterial);
            SetSurface("SurroundTop", Rect.MinMaxRect(-halfWidth, top, halfWidth, bounds.yMax),
                config.SurroundHeight, config.SurroundMaterial);
        }

        private void SetSurface(string surfaceName, Rect bounds, float height, Material material)
        {
            var surface = generatedRoot.Find(surfaceName);
            if (surface == null)
            {
                var plane = GameObject.CreatePrimitive(PrimitiveType.Plane);
                plane.name = surfaceName;
                plane.layer = 2; // Ignore Raycast: decoration must never intercept car input.
                surface = plane.transform;
                surface.SetParent(generatedRoot, false);
                var collider = plane.GetComponent<Collider>();
                collider.enabled = false;
                if (Application.isPlaying) Destroy(collider);
                else DestroyImmediate(collider);
                plane.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            }
            var visible = bounds.width > 0.0001f && bounds.height > 0.0001f;
            if (surface.gameObject.activeSelf != visible) surface.gameObject.SetActive(visible);
            if (!visible) return;
            var position = new Vector3(bounds.center.x, height, bounds.center.y);
            var scale = new Vector3(bounds.width * 0.1f, 1f, bounds.height * 0.1f);
            if (surface.localPosition != position) surface.localPosition = position;
            if (surface.localScale != scale) surface.localScale = scale;
            var renderer = surface.GetComponent<Renderer>();
            if (renderer.sharedMaterial != material) renderer.sharedMaterial = material;
        }
    }
}

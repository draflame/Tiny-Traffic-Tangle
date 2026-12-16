using System;
using TTT.Data;
using UnityEngine;
using UnityEngine.UIElements;

namespace TTT.Editor.LevelPainting
{
    public sealed class LevelGridView : VisualElement
    {
        private LevelDraft draft;
        private float cellSize = 44f;
        private int capturedPointer = -1;
        private bool erase;
        private Vector2Int hovered = new Vector2Int(-1, -1);
        private Vector2Int lastPainted = new Vector2Int(-1, -1);
        public event Action StrokeStarted;
        public event Action StrokeEnded;
        public event Action<Vector2Int, bool> CellPainted;
        public event Action<Vector2Int> CellHovered;

        public LevelGridView()
        {
            name = "level-grid";
            style.flexShrink = 0;
            style.marginLeft = style.marginTop = style.marginRight = style.marginBottom = 12;
            generateVisualContent += Draw;
            RegisterCallback<PointerDownEvent>(OnPointerDown);
            RegisterCallback<PointerMoveEvent>(OnPointerMove);
            RegisterCallback<PointerUpEvent>(OnPointerUp);
            RegisterCallback<PointerCaptureOutEvent>(_ => EndStroke());
        }

        public void SetDraft(LevelDraft value, float zoom)
        {
            draft = value;
            cellSize = zoom;
            style.width = draft.Width * cellSize;
            style.height = draft.Height * cellSize;
            MarkDirtyRepaint();
        }

        private Vector2Int ToCell(Vector2 local)
        {
            return new Vector2Int(Mathf.FloorToInt(local.x / cellSize), draft.Height - 1 - Mathf.FloorToInt(local.y / cellSize));
        }

        private void OnPointerDown(PointerDownEvent evt)
        {
            if (draft == null || (evt.button != 0 && evt.button != 1)) return;
            var cell = ToCell(evt.localPosition);
            if (!draft.Contains(cell)) return;
            capturedPointer = evt.pointerId;
            erase = evt.button == 1;
            lastPainted = new Vector2Int(-1, -1);
            this.CapturePointer(capturedPointer);
            StrokeStarted?.Invoke();
            Paint(cell);
            evt.StopPropagation();
        }

        private void OnPointerMove(PointerMoveEvent evt)
        {
            if (draft == null) return;
            hovered = ToCell(evt.localPosition);
            CellHovered?.Invoke(hovered);
            if (capturedPointer == evt.pointerId) Paint(hovered);
            MarkDirtyRepaint();
        }

        private void OnPointerUp(PointerUpEvent evt)
        {
            if (evt.pointerId != capturedPointer) return;
            var pointer = capturedPointer;
            EndStroke();
            this.ReleasePointer(pointer);
            evt.StopPropagation();
        }

        private void EndStroke()
        {
            if (capturedPointer < 0) return;
            capturedPointer = -1;
            StrokeEnded?.Invoke();
        }

        private void Paint(Vector2Int cell)
        {
            if (!draft.Contains(cell) || cell == lastPainted) return;
            // Interpolate fast drags so skipped pointer samples do not leave holes.
            var start = draft.Contains(lastPainted) ? lastPainted : cell;
            var steps = Mathf.Max(Mathf.Abs(cell.x - start.x), Mathf.Abs(cell.y - start.y));
            for (var i = 0; i <= steps; i++)
            {
                var t = steps == 0 ? 1f : (float)i / steps;
                var next = new Vector2Int(Mathf.RoundToInt(Mathf.Lerp(start.x, cell.x, t)), Mathf.RoundToInt(Mathf.Lerp(start.y, cell.y, t)));
                CellPainted?.Invoke(next, erase);
            }
            lastPainted = cell;
        }

        private void Draw(MeshGenerationContext context)
        {
            if (draft == null) return;
            var painter = context.painter2D;
            for (var y = 0; y < draft.Height; y++)
            {
                for (var x = 0; x < draft.Width; x++)
                {
                    var cell = new Vector2Int(x, y);
                    var rect = new Rect(x * cellSize, (draft.Height - 1 - y) * cellSize, cellSize, cellSize);
                    Fill(painter, rect, draft.GetTerrain(cell) == CellType.Wall
                        ? new Color(0.43f, 0.34f, 0.55f) : new Color(0.10f, 0.12f, 0.18f));
                    var color = draft.GetColor(cell);
                    if (color != null)
                    {
                        Fill(painter, new Rect(rect.x + cellSize * 0.22f, rect.y + cellSize * 0.12f,
                            cellSize * 0.56f, cellSize * 0.76f), color.DisplayColor);
                        Fill(painter, new Rect(rect.x + cellSize * 0.29f, rect.y + cellSize * 0.23f,
                            cellSize * 0.42f, cellSize * 0.20f), new Color(0.10f, 0.15f, 0.20f));
                        Fill(painter, new Rect(rect.x + cellSize * 0.32f, rect.y + cellSize * 0.77f,
                            cellSize * 0.36f, 2f), Color.white);
                    }
                    if (draft.IsExit(cell))
                        Fill(painter, new Rect(rect.x + 3f, rect.yMax - 6f, rect.width - 6f, 4f), Color.cyan);
                    Outline(painter, rect, new Color(0.65f, 0.66f, 0.72f, 0.4f), 1f);
                    if (cell == hovered) Outline(painter, new Rect(rect.x + 1f, rect.y + 1f, rect.width - 2f, rect.height - 2f), new Color(1f, 0.85f, 0.5f), 2f);
                }
            }
        }

        private static void Path(Painter2D painter, Rect rect)
        {
            painter.BeginPath();
            painter.MoveTo(new Vector2(rect.xMin, rect.yMin));
            painter.LineTo(new Vector2(rect.xMax, rect.yMin));
            painter.LineTo(new Vector2(rect.xMax, rect.yMax));
            painter.LineTo(new Vector2(rect.xMin, rect.yMax));
            painter.ClosePath();
        }

        private static void Fill(Painter2D painter, Rect rect, Color color)
        {
            Path(painter, rect);
            painter.fillColor = color;
            painter.Fill();
        }

        private static void Outline(Painter2D painter, Rect rect, Color color, float width)
        {
            Path(painter, rect);
            painter.strokeColor = color;
            painter.lineWidth = width;
            painter.Stroke();
        }
    }
}

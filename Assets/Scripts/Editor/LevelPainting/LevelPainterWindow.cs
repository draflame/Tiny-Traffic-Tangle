using System;
using System.IO;
using System.Linq;
using TTT.Data;
using TTT.Gameplay;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace TTT.Editor.LevelPainting
{
    public sealed class LevelPainterWindow : EditorWindow
    {
        [SerializeField] private LevelDraft draft;
        [SerializeField] private LevelData source;
        [SerializeField] private string savedDraft;
        [SerializeField] private string observedSource;
        [SerializeField] private LevelPaintBrush brush = LevelPaintBrush.Floor;
        [SerializeField] private CarColorDefinition selectedColor;
        [SerializeField] private float zoom = 52f;
        [SerializeField] private int searchLimit = LevelSolver.DefaultSearchLimit;
        [SerializeField] private bool addToCatalog;
        [SerializeField] private LevelCatalog targetCatalog;
        private LevelSolvabilityResult checkedResult;
        private ObjectField assetField;
        private TextField idField;
        private EnumField difficultyField;
        private IntegerField widthField;
        private IntegerField heightField;
        private EnumField brushField;
        private VisualElement palette;
        private LevelGridView grid;
        private Label editingLabel;
        private Label countsLabel;
        private Label cellLabel;
        private HelpBox validation;
        private HelpBox solutionStatus;
        private Foldout solutionFoldout;
        private Label solutionMoves;
        private HelpBox catalogStatus;
        private int strokeUndoGroup;

        public LevelDraft Draft => draft;

        [MenuItem("TTT/Level Painter")]
        public static void OpenWindow() => Open(null);

        public static LevelPainterWindow Open(LevelData level)
        {
            var window = GetWindow<LevelPainterWindow>();
            window.titleContent = new GUIContent("Level Painter");
            window.minSize = new Vector2(760f, 590f);
            if (level != null) window.LoadLevel(level);
            window.Show();
            return window;
        }

        [UnityEditor.Callbacks.OnOpenAsset(1)]
        private static bool OnOpenAsset(int instanceId, int line)
        {
            if (!(EditorUtility.EntityIdToObject(instanceId) is LevelData level)) return false;
            Open(level);
            return true;
        }

        [MenuItem("CONTEXT/LevelData/Edit in Level Painter")]
        private static void EditLevel(MenuCommand command) => Open((LevelData)command.context);

        private void OnEnable()
        {
            if (draft == null) draft = NewDraft();
            if (string.IsNullOrEmpty(savedDraft)) savedDraft = EditorJsonUtility.ToJson(draft);
            if (savedDraft.Contains("\"queueCapacity\"") || !savedDraft.Contains("\"difficulty\""))
            {
                var baseline = NewDraft();
                EditorJsonUtility.FromJsonOverwrite(savedDraft, baseline);
                savedDraft = EditorJsonUtility.ToJson(baseline);
                DestroyImmediate(baseline);
            }
            RefreshDirty();
            Undo.undoRedoPerformed += OnUndoRedo;
            saveChangesMessage = "Save changes to this level layout?";
        }

        private void OnDisable() => Undo.undoRedoPerformed -= OnUndoRedo;

        private void OnDestroy()
        {
            if (draft == null) return;
            Undo.ClearUndo(draft);
            DestroyImmediate(draft);
        }

        private static LevelDraft NewDraft()
        {
            var value = CreateInstance<LevelDraft>();
            value.hideFlags = HideFlags.HideAndDontSave;
            return value;
        }

        public void CreateGUI()
        {
            rootVisualElement.Clear();
            rootVisualElement.style.paddingLeft = rootVisualElement.style.paddingRight = 12f;
            rootVisualElement.style.paddingTop = rootVisualElement.style.paddingBottom = 10f;
            var heading = new Label("Level Painter");
            heading.style.fontSize = 20;
            heading.style.unityFontStyleAndWeight = FontStyle.Bold;
            heading.style.marginBottom = 8f;
            rootVisualElement.Add(heading);

            var sourceRow = Row(rootVisualElement);
            assetField = new ObjectField("LevelData")
            {
                objectType = typeof(LevelData), allowSceneObjects = false, value = source, name = "level-data"
            };
            assetField.RegisterValueChangedCallback(evt =>
            {
                LoadLevel(evt.newValue as LevelData);
                assetField.SetValueWithoutNotify(source);
            });
            assetField.style.flexGrow = 1;
            sourceRow.Add(assetField);
            sourceRow.Add(new Button(() => LoadLevel(assetField.value as LevelData)) { text = "Open" });
            var commands = Row(rootVisualElement);
            commands.Add(new Button(NewLevel) { text = "New" });
            commands.Add(new Button(() => Save(false)) { text = "Save" });
            commands.Add(new Button(() => Save(true)) { text = "Save As…" });
            commands.Add(new Button(ValidateDraft) { text = "Validate" });
            commands.Add(new Button(() => CheckSolution()) { text = "Check Solution" });
            var catalogRow = Row(rootVisualElement);
            var catalogToggle = new Toggle("Add to Catalog") { value = addToCatalog, name = "add-to-catalog" };
            catalogToggle.tooltip = "After a successful save, append the level if it is not already in the selected catalog.";
            catalogRow.Add(catalogToggle);
            var catalogField = new ObjectField("Target Catalog")
            {
                objectType = typeof(LevelCatalog), allowSceneObjects = false,
                value = targetCatalog, name = "target-catalog"
            };
            catalogField.style.flexGrow = 1;
            catalogField.style.marginLeft = 12f;
            catalogField.SetEnabled(addToCatalog);
            catalogRow.Add(catalogField);
            catalogStatus = new HelpBox("", HelpBoxMessageType.Info) { name = "catalog-status" };
            rootVisualElement.Add(catalogStatus);
            catalogToggle.RegisterValueChangedCallback(evt =>
            {
                addToCatalog = evt.newValue;
                catalogField.SetEnabled(addToCatalog);
                RefreshCatalogStatus();
            });
            catalogField.RegisterValueChangedCallback(evt =>
            {
                targetCatalog = evt.newValue as LevelCatalog;
                RefreshCatalogStatus();
            });
            editingLabel = new Label();
            editingLabel.style.whiteSpace = WhiteSpace.Normal;
            editingLabel.style.marginTop = editingLabel.style.marginBottom = 6f;
            rootVisualElement.Add(editingLabel);
            rootVisualElement.Add(new Label($"Queue: {GameRules.QueueCapacity} fixed slots"));

            var content = Row(rootVisualElement);
            content.style.flexGrow = 1;
            var sidebar = new ScrollView();
            sidebar.style.width = 250f;
            sidebar.style.flexShrink = 0;
            sidebar.style.marginRight = 12f;
            content.Add(sidebar);
            idField = new TextField("Level ID") { isDelayed = true };
            difficultyField = new EnumField("Difficulty", draft.Difficulty) { name = "level-difficulty" };
            difficultyField.tooltip = "Designer-assigned difficulty tier. The solution checker does not assign this automatically.";
            widthField = new IntegerField("Width") { isDelayed = true };
            heightField = new IntegerField("Height") { isDelayed = true };
            sidebar.Add(idField);
            sidebar.Add(difficultyField);
            sidebar.Add(widthField);
            sidebar.Add(heightField);
            sidebar.Add(new Button(ResizeGrid) { text = "Apply grid size" });
            idField.RegisterValueChangedCallback(_ => ChangeMetadata());
            difficultyField.RegisterValueChangedCallback(_ => ChangeMetadata());
            brushField = new EnumField("Brush", brush);
            brushField.style.marginTop = 14f;
            brushField.RegisterValueChangedCallback(evt => brush = (LevelPaintBrush)evt.newValue);
            sidebar.Add(brushField);
            var colorField = new ObjectField("Car color") { objectType = typeof(CarColorDefinition), allowSceneObjects = false, value = selectedColor };
            colorField.RegisterValueChangedCallback(evt =>
            {
                selectedColor = evt.newValue as CarColorDefinition;
                brush = LevelPaintBrush.Car;
                brushField.SetValueWithoutNotify(brush);
                RefreshPalette();
            });
            sidebar.Add(colorField);
            palette = new VisualElement();
            palette.style.flexDirection = FlexDirection.Row;
            palette.style.flexWrap = Wrap.Wrap;
            palette.style.marginTop = 6f;
            sidebar.Add(palette);
            sidebar.Add(new Button(RefreshPalette) { text = "Refresh colors" });
            countsLabel = new Label();
            countsLabel.style.whiteSpace = WhiteSpace.Normal;
            countsLabel.style.marginTop = 12f;
            sidebar.Add(countsLabel);
            validation = new HelpBox("", HelpBoxMessageType.Info);
            validation.style.marginTop = 12f;
            validation.Q<Label>().style.whiteSpace = WhiteSpace.Normal;
            sidebar.Add(validation);
            var limitField = new IntegerField("Search limit") { value = searchLimit, isDelayed = true };
            limitField.tooltip = "Maximum unique states explored. Increase it if a check reaches the limit.";
            limitField.style.marginTop = 12f;
            limitField.RegisterValueChangedCallback(evt =>
            {
                searchLimit = Mathf.Max(1, evt.newValue);
                limitField.SetValueWithoutNotify(searchLimit);
                checkedResult = null;
                RefreshSolutionDisplay();
            });
            sidebar.Add(limitField);
            solutionStatus = new HelpBox("Check a winning sequence before saving.", HelpBoxMessageType.Info);
            solutionStatus.Q<Label>().style.whiteSpace = WhiteSpace.Normal;
            sidebar.Add(solutionStatus);
            solutionFoldout = new Foldout { text = "Winning order", value = false };
            var movesScroll = new ScrollView();
            movesScroll.style.maxHeight = 180f;
            solutionMoves = new Label();
            solutionMoves.style.whiteSpace = WhiteSpace.Normal;
            movesScroll.Add(solutionMoves);
            solutionFoldout.Add(movesScroll);
            sidebar.Add(solutionFoldout);
            sidebar.Query<Label>(className: "unity-base-field__label").ForEach(label =>
            {
                label.style.minWidth = 98f;
                label.style.width = 98f;
            });

            var canvas = new VisualElement();
            canvas.style.flexGrow = 1;
            canvas.style.minWidth = 200f;
            content.Add(canvas);
            var slider = new SliderInt("Cell size", 24, 72) { value = (int)zoom };
            slider.RegisterValueChangedCallback(evt => { zoom = evt.newValue; grid.SetDraft(draft, zoom); });
            canvas.Add(slider);
            var scroll = new ScrollView(ScrollViewMode.VerticalAndHorizontal);
            scroll.style.flexGrow = 1;
            scroll.style.backgroundColor = new Color(0.12f, 0.12f, 0.15f);
            canvas.Add(scroll);
            grid = new LevelGridView();
            grid.StrokeStarted += BeginStroke;
            grid.StrokeEnded += EndStroke;
            grid.CellPainted += PaintCell;
            grid.CellHovered += cell => cellLabel.text = draft.Contains(cell)
                ? $"({cell.x}, {cell.y})  ·  {draft.GetTerrain(cell)}  ·  {draft.GetColor(cell)?.name ?? "No car"}"
                : "Move over a cell to inspect it.";
            scroll.Add(grid);
            cellLabel = new Label();
            cellLabel.style.marginTop = 6f;
            canvas.Add(cellLabel);
            var help = new HelpBox("Drag to paint. Car and Exit brushes also create Floor. Exit belongs on the bottom row (y = 0). Right-click removes cars and exits. Ctrl/Cmd+Z undoes a stroke.", HelpBoxMessageType.Info);
            help.style.marginTop = 8f;
            help.style.flexShrink = 0;
            help.Q<Label>().style.whiteSpace = WhiteSpace.Normal;
            help.Q<Label>().style.flexShrink = 1;
            rootVisualElement.Add(help);
            rootVisualElement.RegisterCallback<KeyDownEvent>(evt =>
            {
                if (!evt.actionKey || evt.keyCode != KeyCode.S) return;
                Save(evt.shiftKey);
                evt.StopPropagation();
            });
            RefreshFields();
            RefreshPalette();
        }

        private static VisualElement Row(VisualElement parent)
        {
            var row = new VisualElement();
            row.style.flexDirection = FlexDirection.Row;
            row.style.marginBottom = 4f;
            parent.Add(row);
            return row;
        }

        private void ChangeMetadata()
        {
            Undo.RegisterCompleteObjectUndo(draft, "Edit Level Settings");
            draft.SetMetadata(idField.value);
            draft.SetDifficulty((LevelDifficulty)difficultyField.value);
            RefreshDirty();
            ValidateDraft();
        }

        private void BeginStroke()
        {
            Undo.IncrementCurrentGroup();
            strokeUndoGroup = Undo.GetCurrentGroup();
            Undo.RegisterCompleteObjectUndo(draft, "Paint Level");
        }

        private void EndStroke()
        {
            Undo.CollapseUndoOperations(strokeUndoGroup);
            ValidateDraft();
        }

        private void PaintCell(Vector2Int cell, bool erase)
        {
            if (!draft.Paint(cell, brush, selectedColor, erase)) return;
            RefreshDirty();
            grid.MarkDirtyRepaint();
        }

        private void RefreshDirty()
        {
            hasUnsavedChanges = EditorJsonUtility.ToJson(draft) != savedDraft;
            RefreshSolutionDisplay();
        }

        private void RefreshFields()
        {
            if (idField == null) return;
            idField.SetValueWithoutNotify(draft.LevelId);
            difficultyField.SetValueWithoutNotify(draft.Difficulty);
            widthField.SetValueWithoutNotify(draft.Width);
            heightField.SetValueWithoutNotify(draft.Height);
            assetField.SetValueWithoutNotify(source);
            editingLabel.text = source != null ? "Editing " + AssetDatabase.GetAssetPath(source) : "New level draft";
            RefreshCatalogStatus();
            grid.SetDraft(draft, zoom);
            cellLabel.text = "Bottom-left cell is (0, 0).";
            ValidateDraft();
        }

        private void RefreshPalette()
        {
            if (palette == null) return;
            palette.Clear();
            var colors = AssetDatabase.FindAssets("t:CarColorDefinition")
                .Select(guid => AssetDatabase.LoadAssetAtPath<CarColorDefinition>(AssetDatabase.GUIDToAssetPath(guid)))
                .Where(color => color != null).OrderBy(color => color.name);
            foreach (var color in colors)
            {
                var button = new Button(() =>
                {
                    selectedColor = color;
                    brush = LevelPaintBrush.Car;
                    brushField.SetValueWithoutNotify(brush);
                    rootVisualElement.Query<ObjectField>().ForEach(field =>
                    {
                        if (field.objectType == typeof(CarColorDefinition)) field.SetValueWithoutNotify(color);
                    });
                    RefreshPalette();
                }) { text = selectedColor == color ? "✓ " + color.name : color.name };
                button.style.backgroundColor = color.DisplayColor;
                button.style.color = color.DisplayColor.grayscale > 0.55f ? Color.black : Color.white;
                button.style.minWidth = 68f;
                button.style.height = 30f;
                palette.Add(button);
            }
        }

        private void ValidateDraft()
        {
            if (validation == null) return;
            var errors = LevelAssetWriter.Validate(draft);
            validation.text = errors.Count == 0 ? "Layout valid." : string.Join("\n", errors.Take(6));
            if (errors.Count > 6) validation.text += $"\n… {errors.Count - 6} more issues.";
            validation.messageType = errors.Count == 0 ? HelpBoxMessageType.Info : HelpBoxMessageType.Warning;
            var colors = Enumerable.Range(0, draft.Height).SelectMany(y => Enumerable.Range(0, draft.Width)
                .Select(x => draft.GetColor(new Vector2Int(x, y)))).Where(color => color != null).GroupBy(color => color);
            countsLabel.text = "Cars by color\n" + string.Join("\n", colors.Select(group => $"{group.Key.name}: {group.Count()}"));
            RefreshSolutionDisplay();
        }

        public LevelSolvabilityResult CheckSolution(bool reuseSolved = false)
        {
            if (reuseSolved && checkedResult != null && checkedResult.IsSolvable
                && checkedResult.DraftSnapshot == EditorJsonUtility.ToJson(draft)
                && LevelAssetWriter.Validate(draft).Count == 0) return checkedResult;
            LevelSolvabilityResult result;
            try
            {
                result = LevelAssetWriter.CheckSolvability(draft, Mathf.Max(1, searchLimit), explored =>
                    EditorUtility.DisplayCancelableProgressBar("Checking level solution",
                        $"{explored:N0} states explored", Mathf.Min(0.99f, (float)explored / Mathf.Max(1, searchLimit))));
                checkedResult = result;
            }
            finally { EditorUtility.ClearProgressBar(); }
            RefreshSolutionDisplay();
            solutionFoldout.value = checkedResult != null && checkedResult.IsSolvable;
            var target = solutionFoldout.value ? (VisualElement)solutionFoldout : solutionStatus;
            target.schedule.Execute(() => target.GetFirstAncestorOfType<ScrollView>()?.ScrollTo(target));
            return result;
        }

        private void RefreshSolutionDisplay()
        {
            if (checkedResult != null && checkedResult.DraftSnapshot != EditorJsonUtility.ToJson(draft))
                checkedResult = null;
            if (solutionStatus == null) return;
            solutionStatus.text = checkedResult != null ? checkedResult.Message : "Check a winning sequence before saving.";
            solutionStatus.messageType = checkedResult == null || checkedResult.IsSolvable
                ? HelpBoxMessageType.Info : HelpBoxMessageType.Warning;
            solutionFoldout.style.display = checkedResult != null && checkedResult.IsSolvable
                ? DisplayStyle.Flex : DisplayStyle.None;
            solutionMoves.text = checkedResult != null && checkedResult.IsSolvable
                ? string.Join("\n", checkedResult.Solution.Select((cell, index) =>
                    $"{index + 1}. ({cell.x}, {cell.y}) {draft.GetColor(cell)?.name}")) : "";
        }

        private void ResizeGrid()
        {
            var width = Mathf.Max(1, widthField.value);
            var height = Mathf.Max(1, heightField.value);
            if (width == draft.Width && height == draft.Height) return;
            if (draft.WouldCropContent(width, height)
                && !EditorUtility.DisplayDialog("Resize level", "This removes painted cells outside the new grid. Continue?", "Resize", "Cancel")) return;
            Undo.RegisterCompleteObjectUndo(draft, "Resize Level");
            try { draft.Resize(width, height); }
            catch (Exception error) { EditorUtility.DisplayDialog("Resize failed", error.Message, "OK"); }
            RefreshDirty();
            RefreshFields();
        }

        private bool ConfirmDraftChange()
        {
            if (!hasUnsavedChanges) return true;
            var choice = EditorUtility.DisplayDialogComplex("Unsaved level", "Save your current level draft before continuing?", "Save", "Cancel", "Discard");
            return choice == 2 || (choice == 0 && Save(false));
        }

        private void NewLevel()
        {
            if (!ConfirmDraftChange()) return;
            ReplaceDraft(NewDraft(), null);
        }

        public void LoadLevel(LevelData level)
        {
            if (level == null || !ConfirmDraftChange()) return;
            var next = NewDraft();
            try { next.Load(level); }
            catch (Exception error)
            {
                DestroyImmediate(next);
                EditorUtility.DisplayDialog("Cannot open level", error.Message, "OK");
                return;
            }
            ReplaceDraft(next, level);
        }

        private void ReplaceDraft(LevelDraft next, LevelData asset)
        {
            if (draft != null)
            {
                Undo.ClearUndo(draft);
                DestroyImmediate(draft);
            }
            draft = next;
            source = asset;
            savedDraft = EditorJsonUtility.ToJson(draft);
            observedSource = source != null ? EditorJsonUtility.ToJson(source) : "";
            hasUnsavedChanges = false;
            RefreshFields();
        }

        private bool Save(bool saveAs)
        {
            if (addToCatalog)
            {
                try { LevelCatalogWriter.ValidateTarget(targetCatalog); }
                catch (Exception error)
                {
                    EditorUtility.DisplayDialog("Cannot save level", error.Message, "OK");
                    return false;
                }
            }
            var proof = CheckSolution(true);
            if (!proof.IsSolvable || proof.DraftSnapshot != EditorJsonUtility.ToJson(draft))
            {
                var message = proof.IsSolvable ? "The layout changed during the check. Check the solution again." : proof.Message;
                EditorUtility.DisplayDialog("Cannot save level", message, "OK");
                return false;
            }
            var path = source != null && !saveAs ? AssetDatabase.GetAssetPath(source) : "";
            if (string.IsNullOrEmpty(path))
            {
                const string folder = "Assets/ScriptableObjects/Levels";
                Directory.CreateDirectory(folder);
                AssetDatabase.Refresh();
                path = EditorUtility.SaveFilePanelInProject("Save Level", source != null ? source.name + "_Copy" : "Level_New", "asset", "Choose a LevelData asset location.", folder);
                if (string.IsNullOrEmpty(path)) return false;
            }
            try { source = LevelAssetWriter.Save(draft, path, proof, addToCatalog ? targetCatalog : null); }
            catch (Exception error)
            {
                EditorUtility.DisplayDialog("Save failed", error.Message, "OK");
                return false;
            }
            savedDraft = EditorJsonUtility.ToJson(draft);
            observedSource = EditorJsonUtility.ToJson(source);
            hasUnsavedChanges = false;
            RefreshFields();
            return true;
        }

        private void RefreshCatalogStatus()
        {
            if (catalogStatus == null) return;
            catalogStatus.style.display = addToCatalog ? DisplayStyle.Flex : DisplayStyle.None;
            var index = LevelCatalogWriter.IndexOf(targetCatalog, source);
            catalogStatus.messageType = targetCatalog == null ? HelpBoxMessageType.Warning : HelpBoxMessageType.Info;
            catalogStatus.text = targetCatalog == null ? "Choose a target catalog before saving."
                : index >= 0 ? $"Already in {targetCatalog.name} at index {index}. Save keeps its position; Save As adds the copy at the end."
                : $"A successful save appends this level to {targetCatalog.name}. Existing entries keep their order.";
        }

        public override void SaveChanges()
        {
            if (Save(false)) base.SaveChanges();
        }

        public override void DiscardChanges()
        {
            if (source != null) LoadDiscardedSource();
            else ReplaceDraft(NewDraft(), null);
            base.DiscardChanges();
        }

        private void LoadDiscardedSource()
        {
            var next = NewDraft();
            try { next.Load(source); }
            catch { DestroyImmediate(next); return; }
            ReplaceDraft(next, source);
        }

        private void OnUndoRedo()
        {
            var sourceJson = source != null ? EditorJsonUtility.ToJson(source) : "";
            if (source != null && sourceJson != observedSource && !hasUnsavedChanges) LoadDiscardedSource();
            observedSource = sourceJson;
            RefreshDirty();
            RefreshFields();
        }
    }
}

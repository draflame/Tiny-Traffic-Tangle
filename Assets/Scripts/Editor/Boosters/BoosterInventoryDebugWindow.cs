using System;
using System.Collections.Generic;
using System.Linq;
using TTT.Data.Boosters;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace TTT.Editor.Boosters
{
    public sealed class BoosterInventoryDebugWindow : EditorWindow
    {
        private BoosterInventoryDebugService service;
        private readonly Dictionary<BoosterType, IntegerField> fields = new Dictionary<BoosterType, IntegerField>();
        private readonly Dictionary<BoosterType, Label> currentLabels = new Dictionary<BoosterType, Label>();
        private readonly Dictionary<BoosterType, Button> saveButtons = new Dictionary<BoosterType, Button>();
        private readonly HashSet<BoosterType> edited = new HashSet<BoosterType>();
        private Dictionary<BoosterType, int> current;
        private Button saveAll;
        private HelpBox context;
        private HelpBox result;

        [MenuItem("TTT/Boosters/Inventory Debug")]
        public static void Open()
        {
            var window = GetWindow<BoosterInventoryDebugWindow>("Booster Inventory");
            window.minSize = new Vector2(430f, 340f);
            window.Show();
        }
        public void CreateGUI()
        {
            service = new BoosterInventoryDebugService(FindDefaults());
            fields.Clear(); currentLabels.Clear(); saveButtons.Clear(); edited.Clear();
            rootVisualElement.Clear();
            rootVisualElement.style.paddingLeft = rootVisualElement.style.paddingRight = 12f;
            rootVisualElement.style.paddingTop = rootVisualElement.style.paddingBottom = 12f;
            var heading = new Label("Booster Inventory");
            heading.style.fontSize = 20; heading.style.unityFontStyleAndWeight = FontStyle.Bold;
            heading.style.marginBottom = 8f; rootVisualElement.Add(heading);
            context = new HelpBox("", HelpBoxMessageType.Info) { name = "inventory-context" };
            context.style.marginBottom = 10f; rootVisualElement.Add(context);
            var header = Row();
            header.Add(CellLabel("Booster", 100f)); header.Add(CellLabel("Current", 65f));
            var entryHeader = new Label("New amount"); entryHeader.style.flexGrow = 1f; header.Add(entryHeader);
            header.Add(CellLabel("", 55f));
            foreach (BoosterType type in Enum.GetValues(typeof(BoosterType)))
            {
                var row = Row();
                row.Add(CellLabel(ObjectNames.NicifyVariableName(type.ToString()), 100f));
                var currentLabel = CellLabel("0", 65f); row.Add(currentLabel); currentLabels[type] = currentLabel;
                var field = new IntegerField { name = "amount-" + type, isDelayed = false };
                field.style.flexGrow = 1f; field.style.minWidth = 65f; row.Add(field); fields[type] = field;
                field.RegisterValueChangedCallback(evt =>
                {
                    field.SetValueWithoutNotify(Mathf.Max(0, evt.newValue));
                    if (current != null && field.value == current[type]) edited.Remove(type); else edited.Add(type);
                    RefreshButtons();
                });
                var save = new Button(() => Save(type)) { text = "Save", name = "save-" + type };
                save.style.width = 55f; row.Add(save); saveButtons[type] = save;
            }
            var commands = Row(); commands.style.marginTop = 10f;
            saveAll = new Button(SaveAll) { text = "Save All", name = "save-all" };
            saveAll.style.flexGrow = 1f; commands.Add(saveAll);
            var reload = new Button(Reload) { text = "Reload", name = "reload" };
            reload.style.flexGrow = 1f; commands.Add(reload);
            var note = new Label("Saved values persist after leaving Play Mode. Economy uses the shared JSON player save; legacy PlayerPrefs are imported once. Device saves are separate.");
            note.style.whiteSpace = WhiteSpace.Normal; note.style.marginTop = 8f; rootVisualElement.Add(note);
            result = new HelpBox("", HelpBoxMessageType.Info) { name = "save-result" };
            result.style.display = DisplayStyle.None; rootVisualElement.Add(result);
            Reload();
        }
        private static BoosterInventoryConfig FindDefaults()
        {
            var id = AssetDatabase.FindAssets("t:BoosterInventoryConfig").FirstOrDefault();
            return id == null ? null : AssetDatabase.LoadAssetAtPath<BoosterInventoryConfig>(AssetDatabase.GUIDToAssetPath(id));
        }
        private VisualElement Row()
        {
            var row = new VisualElement(); row.style.flexDirection = FlexDirection.Row;
            row.style.alignItems = Align.Center; row.style.marginBottom = 6f;
            rootVisualElement.Add(row); return row;
        }
        private static Label CellLabel(string text, float width)
        {
            var label = new Label(text); label.style.width = width; label.style.flexShrink = 0f; return label;
        }
        private void OnInspectorUpdate()
        {
            if (service == null || fields.Count == 0) return;
            try { RefreshValues(); }
            catch (Exception error) { ReportError(error); }
        }
        private void ReportError(Exception error)
        {
            if (result == null) return;
            result.text = "Could not read player save: " + error.Message;
            result.messageType = HelpBoxMessageType.Error;
            result.style.display = DisplayStyle.Flex;
            saveAll?.SetEnabled(false);
            foreach (var button in saveButtons.Values) button.SetEnabled(false);
        }
        private void RefreshValues()
        {
            current = service.ReadCounts();
            context.text = service.HasLiveInventory
                ? "Play Mode: Save updates live inventory, quantity badges and the player save immediately."
                : "Edit Mode: Save updates the player save for the next game session.";
            foreach (var pair in fields)
            {
                currentLabels[pair.Key].text = current[pair.Key].ToString();
                if (!edited.Contains(pair.Key)) pair.Value.SetValueWithoutNotify(current[pair.Key]);
                else if (pair.Value.value == current[pair.Key]) edited.Remove(pair.Key);
            }
            RefreshButtons();
        }
        private void RefreshButtons()
        {
            var stable = !EditorApplication.isCompiling
                && EditorApplication.isPlayingOrWillChangePlaymode == EditorApplication.isPlaying;
            saveAll?.SetEnabled(stable && edited.Count > 0);
            foreach (var pair in saveButtons) pair.Value.SetEnabled(stable && edited.Contains(pair.Key));
        }
        public void Reload()
        {
            if (service == null) return;
            edited.Clear();
            try { RefreshValues(); }
            catch (Exception error) { ReportError(error); return; }
            if (result != null) result.style.display = DisplayStyle.None;
        }
        public void Save(BoosterType type)
        {
            if (fields.TryGetValue(type, out var field)) SaveAmounts(new Dictionary<BoosterType, int> { { type, field.value } });
        }
        public void SaveAll()
        {
            SaveAmounts(edited.ToDictionary(type => type, type => fields[type].value));
        }
        private void SaveAmounts(Dictionary<BoosterType, int> amounts)
        {
            if (amounts.Count == 0) return;
            try
            {
                service.Save(amounts);
                foreach (var type in amounts.Keys) edited.Remove(type);
                RefreshValues();
                result.text = "Saved."; result.messageType = HelpBoxMessageType.Info;
            }
            catch (Exception error) { result.text = "Could not save: " + error.Message; result.messageType = HelpBoxMessageType.Error; }
            result.style.display = DisplayStyle.Flex;
        }
    }
}

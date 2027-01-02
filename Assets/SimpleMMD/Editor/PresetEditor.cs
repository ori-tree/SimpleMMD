using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.IMGUI.Controls;
using UnityEngine;

namespace OriTree.SimpleMMD
{
    [CustomEditor(typeof(AvatarMMDPreset))]
    internal sealed class PresetEditor : ExpressionEditor
    {

        public override void OnInspectorGUI()
        {
            UiText.DrawLanguage();
            serializedObject.Update();
            var preset = (AvatarMMDPreset)target;
            source = (Mesh)EditorGUILayout.ObjectField("Source Face Mesh", source, typeof(Mesh), false);
            bool readOnly = Protected(preset) || !AssetDatabase.IsOpenForEdit(preset);
            EditorGUILayout.LabelField(readOnly ? UiText.Protected :
                UiText.Template, EditorStyles.wordWrappedMiniLabel);
            using (new EditorGUI.DisabledScope(EditorApplication.isPlayingOrWillChangePlaymode))
                if (GUILayout.Button("Save As"))
                {
                    var copy = SaveAs(preset);
                    if (copy) Selection.activeObject = copy;
                }
            using (new EditorGUI.DisabledScope(EditorApplication.isPlayingOrWillChangePlaymode))
            {
                using (new EditorGUI.DisabledScope(readOnly))
                    DrawToggle(serializedObject.FindProperty("settings.generate"), "Generate Expressions");
                if (preset.settings.generate) DrawMappings(preset.settings, readOnly);
                if (Foldout(FoldoutPrefix + "preset.fxOpen", "FX Overrides"))
                using (new EditorGUI.DisabledScope(readOnly))
                {
                    EditorGUILayout.PropertyField(serializedObject.FindProperty("settings.muteInMmd"), true);
                    EditorGUILayout.PropertyField(serializedObject.FindProperty("settings.keepInMmd"), true);
                }
                if (Foldout(FoldoutPrefix + "preset.advancedOpen", "Advanced")) DrawMeshCopy(source, preset.settings, true);
                serializedObject.ApplyModifiedProperties();
            }
        }

    }

    public abstract class ExpressionEditor : Editor
    {
        protected const string FoldoutPrefix = "io.github.ori-tree.simple-mmd.foldout.";

        protected static bool Remember(string key, bool previous, bool current)
        {
            if (previous != current) EditorPrefs.SetBool(key, current);
            return current;
        }

        protected static bool Foldout(string key, string title)
        {
            bool open = EditorPrefs.GetBool(key, false);
            return Remember(key, open, EditorGUILayout.Foldout(open, title, true));
        }

        protected static void DrawToggle(SerializedProperty property, string label)
        {
            float previous = EditorGUIUtility.labelWidth;
            try
            {
                EditorGUIUtility.labelWidth = Mathf.Max(150, previous);
                EditorGUILayout.PropertyField(property, new GUIContent(label));
            }
            finally { EditorGUIUtility.labelWidth = previous; }
        }

        protected Mesh source;
        internal readonly ExpressionPreview preview = new ExpressionPreview();

        protected void OnDisable() => preview.Stop();
        string search = "";
        bool issuesOnly;
        enum State { Existing, Add, Replace, Missing, Invalid, Unchecked }

        static State Inspect(ShapeMapping row, Mesh mesh, Dictionary<string,int> index,
            HashSet<string> duplicates, out string reason)
        {
            reason = null;
            if (row == null || string.IsNullOrEmpty(row.target) || duplicates.Contains(row.target))
            {
                reason = UiText.Unique;
                return State.Invalid;
            }
            if (string.IsNullOrEmpty(row.first) && (row.overwrite || row.blend))
            {
                reason = UiText.Primary;
                return State.Invalid;
            }
            if (!mesh) return State.Unchecked;
            bool exists = index.ContainsKey(row.target);
            if (exists && (!row.overwrite || string.IsNullOrEmpty(row.first))) return State.Existing;
            if (string.IsNullOrEmpty(row.first))
            {
                reason = UiText.NoTarget;
                return State.Missing;
            }
            try
            {
                MmdMeshBuilder.Validate(mesh, index, row.target, row.first, row.firstPercent);
                if (row.blend) MmdMeshBuilder.Validate(mesh, index, row.target, row.second, row.secondPercent);
            }
            catch (Exception e) when (e is ArgumentException || e is NotSupportedException)
            {
                reason = e.Message;
                return State.Invalid;
            }
            return exists ? State.Replace : State.Add;
        }

        internal static bool Protected(AvatarMMDPreset preset) =>
            AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(preset)) == "1f4604e191ad98c4b85a7bb178ce1d0b";

        internal static AvatarMMDPreset SaveAs(AvatarMMDPreset preset) => SaveSettingsAs(preset.settings, preset.name + " Copy");

        internal static AvatarMMDPreset SaveSettingsAs(AvatarMMDSettings settings, string name)
        {
            var path = EditorUtility.SaveFilePanelInProject("Save Preset As", name, "asset",
                UiText.Save);
            return string.IsNullOrEmpty(path) ? null : CopyPreset(settings, path);
        }

        internal static AvatarMMDPreset CopyPreset(AvatarMMDSettings settings, string path)
        {
            var copy = CreateInstance<AvatarMMDPreset>();
            copy.settings = settings.Copy();
            try
            {
                var unique = AssetDatabase.GenerateUniqueAssetPath(path);
                copy.name = System.IO.Path.GetFileNameWithoutExtension(unique);
                AssetDatabase.CreateAsset(copy, unique);
                return copy;
            }
            finally { if (!EditorUtility.IsPersistent(copy)) DestroyImmediate(copy); }
        }

        sealed class ShapePicker : AdvancedDropdown
        {
            readonly string[] names;
            readonly Action<string> select;

            internal ShapePicker(string[] names, Action<string> select) : base(new AdvancedDropdownState())
            {
                this.names = names;
                this.select = select;
                minimumSize = new Vector2(280, 320);
            }

            protected override AdvancedDropdownItem BuildRoot()
            {
                var root = new AdvancedDropdownItem("Blend Shapes");
                root.AddChild(new AdvancedDropdownItem("(None)") { id = 0 });
                for (int i = 0; i < names.Length; i++)
                    root.AddChild(new AdvancedDropdownItem(names[i]) { id = i + 1 });
                return root;
            }

            protected override void ItemSelected(AdvancedDropdownItem item) =>
                select(item.id == 0 ? "" : names[item.id - 1]);
        }

        internal static void SetInput(SerializedProperty row, string key, string value)
        {
            var name = row.FindPropertyRelative(key);
            var weight = row.FindPropertyRelative(key + "Percent");
            if (string.IsNullOrEmpty(name.stringValue) && value.Length > 0 && weight.floatValue == 0)
                weight.floatValue = 100;
            name.stringValue = value;
        }

        protected static UnityEditorInternal.ReorderableList CreateList(string[] items, int selected)
        {
            return new UnityEditorInternal.ReorderableList(items, typeof(string), false, false, true, true)
            {
                index = Math.Min(selected, items.Length - 1),
                headerHeight = 2,
                elementHeight = EditorGUIUtility.singleLineHeight + 4
            };
        }

        UnityEditorInternal.ReorderableList SourceList(SerializedProperty row, string[] names, bool existing)
        {
            var blend = row.FindPropertyRelative("blend");
            bool two = !existing && blend.boolValue;
            var list = CreateList(two ? new[] { "first", "second" } : new[] { "first" }, two ? 1 : 0);
            list.drawElementCallback = (rect, i, active, focused) =>
            {
                rect.y += 2;
                rect.height = EditorGUIUtility.singleLineHeight;
                EditorGUI.LabelField(new Rect(rect.x, rect.y, 56, rect.height), two ? "Source " + (i + 1) : "Source");
                rect.xMin += 60;
                if (existing)
                {
                    EditorGUI.LabelField(rect, row.FindPropertyRelative("target").stringValue);
                    return;
                }
                Input(rect, row, i == 0 ? "first" : "second", names);
            };
            list.onCanAddCallback = _ => !existing && !two;
            list.onAddCallback = _ => blend.boolValue = true;
            list.onCanRemoveCallback = l => two && l.index == 1;
            list.onRemoveCallback = _ =>
            {
                blend.boolValue = false;
                row.FindPropertyRelative("second").stringValue = "";
                row.FindPropertyRelative("secondPercent").floatValue = 100;
            };
            return list;
        }

        void Input(Rect rect, SerializedProperty row, string key, string[] names)
        {
            var name = row.FindPropertyRelative(key);
            var weight = row.FindPropertyRelative(key + "Percent");
            bool empty = string.IsNullOrEmpty(name.stringValue);
            var field = new Rect(rect.xMax - 56, rect.y, 56, rect.height);
            rect.xMax = field.x - 4;
            if (names == null) EditorGUI.PropertyField(rect, name, GUIContent.none);
            else
            {
                string value = name.stringValue;
                string label = empty ? "(None)" : Array.IndexOf(names, value) < 0 ? "Missing: " + value : value;
                if (EditorGUI.DropdownButton(rect, new GUIContent(label, value), FocusType.Keyboard))
                {
                    string path = row.propertyPath;
                    string targetName = row.FindPropertyRelative("target").stringValue;
                    new ShapePicker(names, choice =>
                    {
                        if (!this || !target || EditorApplication.isPlayingOrWillChangePlaymode) return;
                        serializedObject.Update();
                        var current = serializedObject.FindProperty(path);
                        if (current == null || current.FindPropertyRelative("target").stringValue != targetName) return;
                        SetInput(current, key, choice);
                        serializedObject.ApplyModifiedProperties();
                        Repaint();
                    }).Show(rect);
                }
            }
            if (empty && !string.IsNullOrEmpty(name.stringValue) && weight.floatValue == 0)
                weight.floatValue = 100;
            EditorGUI.PropertyField(field, weight, GUIContent.none);
        }

        internal static SerializedProperty AddRow(SerializedProperty mappings, string targetName)
        {
            int i = mappings.arraySize++;
            var row = mappings.GetArrayElementAtIndex(i);
            row.FindPropertyRelative("target").stringValue = targetName;
            foreach (var key in new[] { "first", "second" }) row.FindPropertyRelative(key).stringValue = "";
            foreach (var key in new[] { "firstPercent", "secondPercent" }) row.FindPropertyRelative(key).floatValue = 100;
            foreach (var key in new[] { "blend", "overwrite" }) row.FindPropertyRelative(key).boolValue = false;
            return row;
        }

        static void Cell(Rect rect, string text, GUIStyle style, string tooltip = null)
        {
            if (Event.current.type != EventType.Repaint || rect.width < 1) return;
            var content = new GUIContent(text, tooltip ?? text);
            if (style.CalcSize(content).x > rect.width)
            {
                int lo = 0, hi = text.Length;
                while (lo < hi)
                {
                    int mid = (lo + hi + 1) / 2;
                    content.text = text.Substring(0, mid) + "…";
                    if (style.CalcSize(content).x <= rect.width) lo = mid;
                    else hi = mid - 1;
                }
                if (lo > 0 && char.IsHighSurrogate(text[lo - 1])) lo--;
                content.text = text.Substring(0, lo) + "…";
            }
            GUI.Label(rect, content, style);
        }

        static void DrawColumns(Rect row, string targetName, string sourceName, State? state = null, string reason = null)
        {
            float start = row.x + Mathf.Max(86, Mathf.Round(row.width * .28f));
            var targetRect = new Rect(row.x + 14, row.y, start - row.x - 18, row.height);
            var statusRect = new Rect(start, row.y, 65, row.height);
            var sourceRect = new Rect(start + 65, row.y, row.xMax - start - 65, row.height);
            var style = state.HasValue ? EditorStyles.label : EditorStyles.miniBoldLabel;
            Cell(targetRect, targetName, style);
            Cell(sourceRect, sourceName, style);
            if (!state.HasValue)
            {
                Cell(statusRect, "Status", style);
                return;
            }
            bool dark = EditorGUIUtility.isProSkin;
            Color previous = GUI.contentColor;
            switch (state.Value)
            {
                case State.Add: GUI.contentColor = dark ? new Color(.58f, 1, .73f) : new Color(.05f, .57f, .31f); break;
                case State.Replace: GUI.contentColor = dark ? new Color(.62f, .84f, 1) : new Color(.1f, .46f, .85f); break;
                case State.Missing: GUI.contentColor = dark ? new Color(1, .8f, .43f) : new Color(.8f, .43f, .04f); break;
                case State.Invalid: GUI.contentColor = dark ? new Color(1, .55f, .55f) : new Color(.9f, .18f, .18f); break;
            }
            Cell(statusRect, state.Value.ToString(), EditorStyles.miniLabel, reason);
            GUI.contentColor = previous;
        }

        protected void DrawMappings(AvatarMMDSettings preset, bool readOnly)
        {
            var rows = preset.mappings ?? Array.Empty<ShapeMapping>();
            var names = source ? Enumerable.Range(0, source.blendShapeCount).Select(source.GetBlendShapeName).ToArray() : null;
            var index = new Dictionary<string,int>(StringComparer.Ordinal);
            if (names != null)
                for (int i = 0; i < names.Length; i++) index[names[i]] = i;
            var duplicates = new HashSet<string>(rows.Where(r => r != null).GroupBy(r => r.target)
                .Where(g => g.Count() > 1).Select(g => g.Key));
            var reasons = new string[rows.Length];
            var states = rows.Select((r, i) => Inspect(r, source, index, duplicates, out reasons[i])).ToArray();
            var absent = MmdMeshBuilder.MissingTargets(rows, source);
            int issues = reasons.Count(r => r != null) + absent.Length;
            if (!source) EditorGUILayout.HelpBox(UiText.Mesh, MessageType.Info);
            else EditorGUILayout.LabelField($"{rows.Length} targets    {states.Count(x => x == State.Existing)} existing    " +
                $"{states.Count(x => x == State.Add)} new    {states.Count(x => x == State.Replace)} replaced", EditorStyles.wordWrappedLabel);
            using (new EditorGUILayout.HorizontalScope())
            {
                search = EditorGUILayout.TextField(search, EditorStyles.toolbarSearchField);
                issuesOnly = GUILayout.Toggle(issuesOnly, "Issues (" + issues + ")", EditorStyles.miniButton, GUILayout.Width(90));
            }

            DrawColumns(EditorGUILayout.GetControlRect(), "MMD Target", "Source");
            var mappings = serializedObject.FindProperty("settings.mappings");
            int remove = -1;
            int shown = 0;
            for (int i = 0; i < rows.Length; i++)
            {
                var data = rows[i];
                if (issuesOnly && reasons[i] == null) continue;
                if (search.Length > 0 && !(new[] { data?.target, data?.first, data?.second })
                    .Any(n => n != null && n.IndexOf(search, StringComparison.OrdinalIgnoreCase) >= 0)) continue;
                shown++;
                var row = mappings.GetArrayElementAtIndex(i);
                var rect = EditorGUILayout.GetControlRect();
                var targetNameLabel = string.IsNullOrEmpty(data?.target) ? "(Unnamed)" : data.target;
                string input = states[i] == State.Existing ? data.target :
                    string.IsNullOrEmpty(data?.first) ? "—" : data.first + (data.blend ? " + " + data.second : "");
                row.isExpanded = EditorGUI.Foldout(rect, row.isExpanded, GUIContent.none, true);
                DrawColumns(rect, targetNameLabel, input, states[i], reasons[i]);
                if (!row.isExpanded) continue;
                using (new EditorGUI.DisabledScope(readOnly))
                using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
                {
                    if (reasons[i] != null) EditorGUILayout.HelpBox(reasons[i],
                        states[i] == State.Invalid ? MessageType.Error : MessageType.Warning);
                    EditorGUILayout.PropertyField(row.FindPropertyRelative("target"), new GUIContent("MMD Target"));
                    var overwrite = row.FindPropertyRelative("overwrite");
                    var targetName = row.FindPropertyRelative("target").stringValue;
                    bool exists = names != null && Array.IndexOf(names, targetName) >= 0;
                    EditorGUI.BeginChangeCheck();
                    EditorGUILayout.PropertyField(overwrite, new GUIContent("Replace Existing"));
                    if (EditorGUI.EndChangeCheck() && overwrite.boolValue && exists &&
                        string.IsNullOrEmpty(row.FindPropertyRelative("first").stringValue))
                        SetInput(row, "first", targetName);
                    bool existing = exists && !overwrite.boolValue;
                    using (new EditorGUI.DisabledScope(existing)) SourceList(row, names, existing).DoLayoutList();
                    if (target is AvatarMMDSetup setup)
                        preview.Draw(setup, i, states[i] == State.Existing || states[i] == State.Add || states[i] == State.Replace);
                    if (GUILayout.Button("Remove Mapping", EditorStyles.miniButton) &&
                        EditorUtility.DisplayDialog("Remove Mapping", (UiText.Japanese ? $"この設定から「{data?.target}」を削除しますか？" : "Remove " + data?.target + " from these settings?"), "Remove", "Cancel"))
                        remove = i;
                }
            }
            if (absent.Length > 0)
            {
                EditorGUILayout.HelpBox((source ? UiText.Missing : UiText.Unchecked) +
                    string.Join(", ", absent), MessageType.Warning);
                if (!readOnly && GUILayout.Button("Add Missing Targets"))
                {
                    foreach (var targetName in absent) AddRow(mappings, targetName);
                    search = "";
                }
            }
            if (shown == 0 && absent.Length == 0) EditorGUILayout.LabelField(UiText.Empty, EditorStyles.centeredGreyMiniLabel);
            if (remove >= 0) { preview.Stop(); mappings.DeleteArrayElementAtIndex(remove); }
            if (!readOnly && GUILayout.Button("Add Mapping"))
            {
                AddRow(mappings, "").isExpanded = true;
                search = "";
                issuesOnly = false;
            }
            mappingError = MeshError(source, preset);
            if (mappingError != null) EditorGUILayout.HelpBox(mappingError, MessageType.Error);
        }

        string mappingError;

        static string MeshError(Mesh mesh, AvatarMMDSettings preset)
        {
            if (!mesh) return null;
            try { MmdMeshBuilder.Plan(mesh, preset, out _, out _, out _); }
            catch (Exception e) { return e.Message; }
            return null;
        }

        protected void DrawMeshCopy(Mesh mesh, AvatarMMDSettings preset, bool mappingsVisible)
        {
            EditorGUILayout.LabelField(UiText.MeshCopyHint, EditorStyles.wordWrappedMiniLabel);
            string error = !preset.generate ? null : mappingsVisible ? mappingError : MeshError(mesh, preset);
            if (!mappingsVisible && error != null) EditorGUILayout.HelpBox(error, MessageType.Error);
            using (new EditorGUI.DisabledScope(!mesh || !preset.generate || error != null || serializedObject.hasModifiedProperties))
            {
                if (!GUILayout.Button("Save Face Mesh Copy", EditorStyles.miniButton)) return;
                var path = EditorUtility.SaveFilePanelInProject("Save Copy", "SimpleMMD Face", "asset", UiText.Original);
                if (string.IsNullOrEmpty(path)) return;
                var copy = MmdMeshBuilder.Build(mesh, preset);
                try { AssetDatabase.CreateAsset(copy, AssetDatabase.GenerateUniqueAssetPath(path)); }
                finally { if (!EditorUtility.IsPersistent(copy)) DestroyImmediate(copy); }
            }
        }
    }
}

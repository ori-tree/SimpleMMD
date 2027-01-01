using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using VRC.SDK3.Avatars.Components;

namespace OriTree.SimpleMMD
{
    [CustomEditor(typeof(AvatarMMDSetup))]
    public sealed class SimpleMmdInspector : ExpressionEditor
    {
        bool wdOpen, faceOpen = true, fxOpen = true, details;
        internal const string Version = "1.0.1";
        [NonSerialized] string detectionError, copyError;

        static void Hint(string text) => EditorGUILayout.LabelField(text, EditorStyles.wordWrappedMiniLabel);
        SerializedProperty Field(string name) => serializedObject.FindProperty(name);

        enum Status { Ok, Warning, Error, Info }

        static Status WdStatus(int on, int total, int unsupported = 0) =>
            unsupported > 0 ? Status.Error : total == 0 ? Status.Info : on < total ? Status.Warning : Status.Ok;

        static void Badge(Rect row, Status status, string text, float reserved = 120)
        {
            if (Event.current.type != EventType.Repaint) return;
            var style = EditorStyles.miniBoldLabel;
            var content = new GUIContent(text);
            float width = style.CalcSize(content).x;
            var icon = new Rect(row.xMax - 22, row.center.y - 8, 16, 16);
            if (row.width >= reserved + width + 30)
            {
                GUI.Label(new Rect(row.xMax - width - 6, row.y, width, row.height), content, style);
                icon.x -= width + 4;
            }
            if (status == Status.Info) return;
            if (status == Status.Ok)
            {
                var color = Handles.color;
                Handles.color = EditorGUIUtility.isProSkin ? new Color(.35f,.9f,.53f) : new Color(.04f,.48f,.18f);
                Handles.DrawAAPolyLine(3, new Vector3(icon.x+2,icon.y+8), new Vector3(icon.x+6,icon.y+12),
                    new Vector3(icon.x+14,icon.y+3));
                Handles.color = color;
            }
            else
            {
                var key = status == Status.Error ? "console.erroricon.sml" :
                    "console.warnicon.sml";
                GUI.DrawTexture(icon, EditorGUIUtility.IconContent(key).image, ScaleMode.ScaleToFit);
            }
        }

        static bool Header(bool open, string title, Status status, string text)
        {
            var rect = EditorGUILayout.GetControlRect(false, EditorGUIUtility.singleLineHeight + 4);
            bool result = EditorGUI.BeginFoldoutHeaderGroup(rect, open, title);
            EditorGUI.EndFoldoutHeaderGroup();
            Badge(rect, status, text, EditorStyles.foldoutHeader.CalcSize(new GUIContent(title)).x + 12);
            return result;
        }

        static string[] Layers(string[] values) => values ?? Array.Empty<string>();

        internal static bool ValidLayers(string[] mute, string[] keep)
        {
            var all = Layers(mute).Concat(Layers(keep)).ToArray();
            return !all.Any(string.IsNullOrWhiteSpace) && all.Distinct().Count() == all.Length;
        }

        bool expressionsOpen, advancedOpen;

        internal static void LoadPreset(AvatarMMDSetup setup, AvatarMMDPreset preset)
        {
            var data = preset.settings;
            if (!ValidLayers(data.muteInMmd, data.keepInMmd)) throw new ArgumentException("Invalid FX layers.");
            Undo.RecordObject(setup, "Load Preset");
            setup.settings = data.Copy();
            setup.preset = preset;
            PrefabUtility.RecordPrefabInstancePropertyModifications(setup);
            EditorUtility.SetDirty(setup);
        }

        internal static void SavePreset(AvatarMMDSetup setup, AvatarMMDPreset preset)
        {
            if (Protected(preset) || !AssetDatabase.IsOpenForEdit(preset))
                throw new InvalidOperationException("Use Save As to create an editable copy.");
            if (!ValidLayers(setup.settings.muteInMmd, setup.settings.keepInMmd))
                throw new ArgumentException("Invalid FX layers.");
            Undo.RecordObject(preset, "Save Preset");
            preset.settings = setup.settings.Copy();
            EditorUtility.SetDirty(preset);
            AssetDatabase.SaveAssetIfDirty(preset);
        }

        void ApplyTemplate(AvatarMMDSetup setup, AvatarMMDPreset preset)
        {
            var data = setup.settings;
            if (!ValidLayers(preset.settings.muteInMmd, preset.settings.keepInMmd))
            {
                EditorUtility.DisplayDialog("Invalid Preset", "Fix empty or duplicate FX names in the preset.", "OK");
                return;
            }
            if ((data.generate || data.mappings.Length + data.muteInMmd.Length + data.keepInMmd.Length > 0) &&
                !data.Matches(preset.settings) && !EditorUtility.DisplayDialog("Load Preset",
                    "Replace local expressions and FX layers with " + preset.name + "?", "Load", "Cancel")) return;
            LoadPreset(setup, preset);
            serializedObject.Update();
            selectedRow = -1;
            nextCheck = 0;
        }

        void DrawPreset(AvatarMMDSetup setup)
        {
            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
            {
                var title = EditorGUILayout.GetControlRect();
                EditorGUI.LabelField(title, "Preset", EditorStyles.boldLabel);
                var field = Field("preset");
                EditorGUI.BeginChangeCheck();
                var selected = (AvatarMMDPreset)EditorGUILayout.ObjectField(setup.preset, typeof(AvatarMMDPreset), false);
                if (EditorGUI.EndChangeCheck())
                {
                    if (selected) ApplyTemplate(setup, selected);
                    else
                    {
                        field.objectReferenceValue = null;
                        serializedObject.ApplyModifiedProperties();
                    }
                }
                var p = setup.preset;
                var data = setup.settings;
                bool valid = ValidLayers(data.muteInMmd, data.keepInMmd);
                bool loadable = p && ValidLayers(p.settings.muteInMmd, p.settings.keepInMmd);
                bool loaded = p && data.Matches(p.settings);
                bool invalid = !valid || (p && !loadable);
                Badge(title, invalid ? Status.Error : loaded ? Status.Ok : Status.Info,
                    invalid ? "Invalid FX" : !p ? "Local" : loaded ? "Loaded" : "Modified");
                if (!p) Hint("Choose a preset to load expressions and FX layers, or set them up below.");
                else if (!loaded && Protected(p)) Hint("This preset is read-only. Use Save As to save your edits as a new preset.");
                string summary = data.generate ? $"{data.mappings.Length} Expressions" : "Keep existing expressions";
                EditorGUILayout.LabelField($"{summary}  ·  {data.muteInMmd.Length + data.keepInMmd.Length} FX Layers", EditorStyles.miniLabel);
                using (new EditorGUILayout.HorizontalScope())
                {
                    using (new EditorGUI.DisabledScope(!loadable || loaded))
                        if (GUILayout.Button("Reload Preset")) ApplyTemplate(setup, p);
                    using (new EditorGUI.DisabledScope(!p || !valid || loaded || Protected(p) || !AssetDatabase.IsOpenForEdit(p)))
                        if (GUILayout.Button("Save Preset") && EditorUtility.DisplayDialog("Save Preset",
                            "Overwrite expressions and FX layers in " + p.name + "? Other avatars keep their local settings.", "Save", "Cancel"))
                            SavePreset(setup, p);
                    using (new EditorGUI.DisabledScope(!valid))
                        if (GUILayout.Button("Save As"))
                        {
                            var copy = SaveSettingsAs(data, p ? p.name + " Copy" : "Avatar MMD Preset");
                            if (copy) field.objectReferenceValue = copy;
                        }
                }
            }
            EditorGUILayout.Space(4);
        }

        void DrawExpressions(AvatarMMDSetup setup)
        {
            var data = setup.settings;
            expressionsOpen = Header(expressionsOpen, "03   MMD Expression Editor", Status.Info,
                data.generate ? $"{data.mappings.Length} Expressions" : "Keep existing");
            if (!expressionsOpen) return;
            EditorGUILayout.LabelField("Edits apply to this avatar. Save Preset also saves FX layers.", EditorStyles.wordWrappedMiniLabel);
            EditorGUILayout.PropertyField(Field("settings.generate"), new GUIContent("Generate Expressions"));
            source = setup.face ? setup.face.sharedMesh : null;
            if (data.generate) DrawMappings(data, false);
        }

        void DrawAdvanced(AvatarMMDSetup setup, VRCAvatarDescriptor avatar)
        {
            advancedOpen = EditorGUILayout.Foldout(advancedOpen, "Advanced", true);
            if (!advancedOpen) return;
            EditorGUILayout.LabelField("Version", Version);
            var data = setup.settings;
            using (new EditorGUI.DisabledScope(!avatar || !ValidLayers(data.muteInMmd, data.keepInMmd)))
                if (GUILayout.Button("Import MMDSetup", EditorStyles.miniButton))
                {
                    preview.Stop();
                    var imported = LegacyImporter.ImportFrom(avatar.gameObject, data);
                    if (imported) ApplyTemplate(setup, imported);
                }
        }

        internal sealed class WdReport
        {
            public readonly List<(string Label, int On, int Total)> Rows = new List<(string Label, int On, int Total)>();
            public int On, Total, Unsupported;
            public string Summary => Rows.Count == 0 ? "No assignments" :
                $"On {On}/{Total}" + (Unsupported > 0 ? " (incomplete)" : "");
        }

        internal static WdReport InspectWd(VRCAvatarDescriptor avatar)
        {
            var report = new WdReport();
            if (!avatar || !avatar.customizeAnimationLayers) return report;
            foreach (var slot in avatar.baseAnimationLayers.Concat(avatar.specialAnimationLayers))
            {
                if (slot.isDefault || !slot.animatorController) continue;
                var label = slot.type.ToString();
                if (!(slot.animatorController is AnimatorController controller) || !AssetDatabase.IsMainAsset(controller))
                {
                    report.Rows.Add((label, 0, -1));
                    report.Unsupported++;
                    continue;
                }
                var states = controller.layers.Where(l => l.stateMachine)
                    .SelectMany(l => States(l.stateMachine)).Distinct().ToArray();
                int on = states.Count(s => s && s.writeDefaultValues);
                report.On += on;
                report.Total += states.Length;
                report.Rows.Add((label, on, states.Length));
            }
            return report;
        }

        WdReport report;
        SetupChecks checks;
        bool initialized;
        double nextCheck;

        void RefreshWd(VRCAvatarDescriptor avatar)
        {
            report = InspectWd(avatar);
            checks = SetupChecks.Inspect((AvatarMMDSetup)target);
            if (!initialized) wdOpen = report.On < report.Total || report.Unsupported > 0;
            initialized = true;
            nextCheck = EditorApplication.timeSinceStartup + 2;
        }

        void DrawReport(VRCAvatarDescriptor avatar)
        {
            using (new EditorGUILayout.HorizontalScope())
            {
                EditorGUILayout.LabelField("Assigned layers", EditorStyles.boldLabel, GUILayout.MinWidth(80));
                if (GUILayout.Button("Refresh", EditorStyles.miniButton, GUILayout.Width(70))) RefreshWd(avatar);
            }
            foreach (var row in report.Rows)
            {
                var rect = EditorGUILayout.GetControlRect();
                EditorGUI.LabelField(rect, row.Label);
                Badge(rect, row.Total < 0 ? Status.Error : WdStatus(row.On, row.Total),
                    row.Total < 0 ? "Unsupported" : $"{row.On} / {row.Total}", 65);
            }
            if (report.Unsupported > 0)
                EditorGUILayout.HelpBox("Unsupported controllers are excluded from the totals. Check the copy scope.", MessageType.Warning);
            if (report.Total > report.On)
                EditorGUILayout.HelpBox($"{report.Total - report.On} states have WD Off. Review intentional exceptions before converting.", MessageType.Warning);
        }

        public override void OnInspectorGUI()
        {
            serializedObject.Update();
            var setup = (AvatarMMDSetup)target;
            var avatar = setup.GetComponentInParent<VRCAvatarDescriptor>(true);


            using (new EditorGUI.DisabledScope(EditorApplication.isPlayingOrWillChangePlaymode))
            {
                if (report == null || (Event.current.type == EventType.Layout && EditorApplication.timeSinceStartup >= nextCheck))
                    RefreshWd(avatar);
                DrawPreset(setup);
                wdOpen = Header(wdOpen, "00   Write Defaults", WdStatus(report.On, report.Total, report.Unsupported), report.Summary);
                if (wdOpen)
                {
                    Hint("If all states are On, skip this step. Otherwise, review the controllers before creating copies.");
                    DrawReport(avatar);
                    DrawCopies(setup, avatar);
                }
                EditorGUILayout.Space(4);
                var face = setup.face;
                bool validFace = face && face.sharedMesh && avatar && face.transform != avatar.transform &&
                    face.transform.IsChildOf(avatar.transform);
                faceOpen = Header(faceOpen, "01   Face Setup", !face ? Status.Warning : validFace ? Status.Ok : Status.Error,
                    !face ? "Unassigned" : validFace ? $"{face.sharedMesh.blendShapeCount} Shapes" : "Invalid");
                if (faceOpen)
                {
                    Hint("Check that the selected mesh contains the facial expressions. Use Detect to search again.");
                    DrawFace(setup, avatar);
                }
                EditorGUILayout.Space(4);
                var names = LayerNames(avatar);
                var selected = Layers(setup.settings.muteInMmd).Concat(Layers(setup.settings.keepInMmd)).ToArray();
                bool valid = ValidLayers(setup.settings.muteInMmd, setup.settings.keepInMmd) &&
                    selected.All(n => names.Count(x => x == n) == 1);
                fxOpen = Header(fxOpen, "02   FX Layers in MMD", !valid ? Status.Error :
                    selected.Length == 0 ? Status.Info : Status.Ok, !valid ? "Check layers" : selected.Length == 0 ? "Auto" : $"{selected.Length} Layers");
                if (fxOpen)
                {
                    Hint("Use + to add a layer. Mute turns it off during MMD. Keep leaves it active.");
                    DrawLayers(names);
                }
                EditorGUILayout.Space(4);
                preview.BeginFrame();
                DrawExpressions(setup);
                preview.EndFrame();
                if (serializedObject.ApplyModifiedProperties()) nextCheck = 0;
                EditorGUILayout.Space(6);
                using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
                {
                    var row = EditorGUILayout.GetControlRect();
                    if (GUI.Button(new Rect(row.x, row.y, 110, row.height), "Check Setup", EditorStyles.miniButton))
                        RefreshWd(avatar);
                    int errors = checks.Errors.Count;
                    int warnings = checks.Warnings.Count + (report.Unsupported > 0 ? 1 : 0) + (report.On < report.Total ? 1 : 0);
                    Badge(row, errors > 0 ? Status.Error : warnings > 0 ? Status.Warning : Status.Ok,
                        errors + warnings == 0 ? "Checks passed" : $"{errors} errors, {warnings} warnings");
                    if (errors + warnings == 0 && setup.isActiveAndEnabled && !setup.CompareTag("EditorOnly"))
                        Hint("Setup runs automatically in Play Mode and when you build the avatar.");
                    foreach (var error in checks.Errors) EditorGUILayout.HelpBox(error, MessageType.Error);
                    foreach (var warning in checks.Warnings) EditorGUILayout.HelpBox(warning, MessageType.Warning);
                    if (!wdOpen && (report.Unsupported > 0 || report.On < report.Total))
                        EditorGUILayout.HelpBox("Expand Write Defaults to review controller warnings.", MessageType.Warning);
                }
                EditorGUILayout.Space(4);
                DrawAdvanced(setup, avatar);
            }
        }

        void DrawCopies(AvatarMMDSetup setup, VRCAvatarDescriptor avatar)
        {
            var scope = Field("writeDefaults");
            EditorGUILayout.PropertyField(scope, new GUIContent("Copy Scope"));
            details = EditorGUILayout.Foldout(details, "Conversion Options", true);
            if (details)
            {
                EditorGUILayout.PropertyField(Field("respectWdTags"), new GUIContent("Respect WD Tags"));
                EditorGUILayout.PropertyField(Field("ignoreDirectTrees"), new GUIContent("Skip Direct Blend Trees"));
                EditorGUILayout.PropertyField(Field("fillEmptyMotions"), new GUIContent("Fill Empty Motions"));
            }
            bool preserve = scope.enumValueIndex == (int)MmdWriteDefaults.Preserve;
            EditorGUILayout.HelpBox(preserve ? "Keep current settings. Choose All Assigned to convert all assigned controllers."
                : "Copies are saved in Assets. Undo restores assignments but leaves the files in place.", MessageType.Info);
            using (new EditorGUI.DisabledScope(!avatar || !avatar.customizeAnimationLayers || report.Rows.Count == 0 || EditorUtility.IsPersistent(setup) || preserve))
                if (GUILayout.Button("Create and Apply WD On Copies"))
                {
                    serializedObject.ApplyModifiedProperties();
                    try { copyError = null; Apply(setup, "Assets"); RefreshWd(avatar); }
                    catch (Exception ex) { copyError = "Could not apply controller copies. See the Console for details."; Debug.LogException(ex, setup); }
                    serializedObject.Update();
                }
            if (copyError != null) EditorGUILayout.HelpBox(copyError, MessageType.Error);
        }

        void DrawFace(AvatarMMDSetup setup, VRCAvatarDescriptor avatar)
        {
            var face = Field("face");
            using (new EditorGUILayout.HorizontalScope())
            {
                EditorGUI.BeginChangeCheck();
                EditorGUILayout.PropertyField(face, new GUIContent("Face Mesh"));
                if (EditorGUI.EndChangeCheck()) detectionError = null;
                using (new EditorGUI.DisabledScope(!avatar))
                    if (GUILayout.Button("Detect", GUILayout.Width(76)))
                    {
                        serializedObject.ApplyModifiedProperties();
                        var found = setup.DetectFace(out detectionError);
                        if (found) face.objectReferenceValue = found;
                    }
            }
            if (!string.IsNullOrWhiteSpace(detectionError)) EditorGUILayout.HelpBox(detectionError, MessageType.Warning);
            var renderer = face.objectReferenceValue as SkinnedMeshRenderer;
            if (!renderer)
                EditorGUILayout.HelpBox("No face assigned. Detection will run at build time.", MessageType.Warning);
            else if (!renderer.sharedMesh || !avatar || renderer.transform == avatar.transform ||
                     !renderer.transform.IsChildOf(avatar.transform))
                EditorGUILayout.HelpBox("Select a valid mesh under the avatar root.", MessageType.Error);
            else EditorGUILayout.LabelField($"BlendShapes   {renderer.sharedMesh.blendShapeCount}", EditorStyles.miniLabel);
        }

        internal static string[] LayerNames(VRCAvatarDescriptor avatar)
        {
            var fx = FxController(avatar);
            return fx ? fx.layers.Select(l => l.name).ToArray() : Array.Empty<string>();
        }

        internal static AnimatorController FxController(VRCAvatarDescriptor avatar)
        {
            if (!avatar || !avatar.customizeAnimationLayers) return null;
            var slot = avatar.baseAnimationLayers.FirstOrDefault(l => l.type == VRCAvatarDescriptor.AnimLayerType.FX);
            var controller = slot.animatorController;
            if (controller is AnimatorOverrideController wrapper) controller = wrapper.runtimeAnimatorController;
            return slot.isDefault ? null : controller as AnimatorController;
        }

        static void Append(SerializedProperty list, string name)
        {
            int index = list.arraySize;
            list.arraySize++;
            list.GetArrayElementAtIndex(index).stringValue = name;
        }

        // Automatic delegates to MA, so it has no serialized entry.
        internal static void ChangeLayer(SerializedProperty from, int index, SerializedProperty to)
        {
            var name = from.GetArrayElementAtIndex(index).stringValue;
            from.DeleteArrayElementAtIndex(index);
            if (to != null) Append(to, name);
        }

        int selectedRow = -1;

        void AddOverride(string name)
        {
            if (!this || !target || EditorApplication.isPlayingOrWillChangePlaymode) return;
            var setup = (AvatarMMDSetup)target;
            if (Layers(setup.settings.muteInMmd).Contains(name) || Layers(setup.settings.keepInMmd).Contains(name) ||
                LayerNames(setup.GetComponentInParent<VRCAvatarDescriptor>(true)).Count(n => n == name) != 1) return;

            serializedObject.Update();
            var mute = Field("settings.muteInMmd");
            selectedRow = mute.arraySize;
            Append(mute, name);
            serializedObject.ApplyModifiedProperties();
            nextCheck = 0;
            Repaint();
        }

        void DrawLayers(string[] names)
        {
            var mute = Field("settings.muteInMmd");
            var keep = Field("settings.keepInMmd");
            var lists = new[] { mute, keep };
            var selected = lists.SelectMany(p => Enumerable.Range(0, p.arraySize)
                .Select(i => p.GetArrayElementAtIndex(i).stringValue)).ToArray();
            var available = names.Where(n => !string.IsNullOrWhiteSpace(n) && !selected.Contains(n) &&
                names.Count(x => x == n) == 1).ToArray();

            // Display both arrays as one list. Changing mode moves the entry between arrays.
            var list = CreateList(selected, selectedRow);
            int changed = -1;
            bool remove = false;
            list.drawNoneElementCallback = rect => EditorGUI.LabelField(rect, "No overrides", EditorStyles.centeredGreyMiniLabel);
            list.drawElementCallback = (rect, i, active, focused) =>
            {
                var name = selected[i];
                int mode = i < mute.arraySize ? 0 : 1;
                rect.y += 2;
                rect.height = EditorGUIUtility.singleLineHeight;
                var popup = new Rect(rect.xMax - 80, rect.y, 80, rect.height);
                rect.xMax = popup.x - 4;
                bool invalid = string.IsNullOrWhiteSpace(name) || selected.Count(n => n == name) > 1 ||
                    names.Count(n => n == name) != 1;
                EditorGUI.LabelField(rect, new GUIContent(string.IsNullOrWhiteSpace(name) ? "(empty name)" : name,
                    invalid ? EditorGUIUtility.IconContent("console.warnicon.sml").image : null, name));
                if (EditorGUI.Popup(popup, mode, new[] { "Mute", "Keep" }) != mode) changed = i;
            };
            list.onCanAddCallback = _ => available.Length > 0;
            list.onAddDropdownCallback = (rect, _) =>
            {
                var menu = new GenericMenu();
                foreach (var name in available)
                    menu.AddItem(new GUIContent(name.Replace("/", "／")), false, () => AddOverride(name));
                menu.DropDown(rect);
            };
            list.onCanRemoveCallback = l => l.index >= 0 && l.index < selected.Length;
            list.onRemoveCallback = l => { changed = l.index; remove = true; };
            list.DoLayoutList();
            selectedRow = list.index;
            if (changed >= 0)
            {
                int mode = changed < mute.arraySize ? 0 : 1;
                ChangeLayer(lists[mode], mode == 0 ? changed : changed - mute.arraySize, remove ? null : lists[1 - mode]);
                selectedRow = remove ? -1 : mode == 0 ? selected.Length - 1 : mute.arraySize - 1;
            }
            EditorGUILayout.LabelField("Unlisted layers follow Modular Avatar settings.", EditorStyles.wordWrappedMiniLabel);
            if (names.Length == 0) EditorGUILayout.HelpBox("Check the assigned FX controller.", MessageType.Warning);
            else if (names.Distinct().Count() != names.Length)
                EditorGUILayout.HelpBox("Duplicate FX layer names cannot be added.", MessageType.Warning);
            if (mute.arraySize > 0)
                EditorGUILayout.LabelField("Non-seated station detection is active. Other stations may also trigger MMD mode.", EditorStyles.wordWrappedMiniLabel);
        }

        internal static IEnumerable<AnimatorState> States(AnimatorStateMachine machine) =>
            WriteDefaultsCopies.States(machine);

        internal static void Apply(AvatarMMDSetup setup, string folder) =>
            WriteDefaultsCopies.Apply(setup, folder);
    }
}

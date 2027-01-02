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
        internal const string Version = "1.0.6";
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

        static bool Header(string key, bool defaultOpen, string title, Status status, string text)
        {
            bool open = EditorPrefs.GetBool(key, defaultOpen);
            var rect = EditorGUILayout.GetControlRect(false, EditorGUIUtility.singleLineHeight + 4);
            bool result = EditorGUI.BeginFoldoutHeaderGroup(rect, open, title);
            EditorGUI.EndFoldoutHeaderGroup();
            Badge(rect, status, text, EditorStyles.foldoutHeader.CalcSize(new GUIContent(title)).x + 12);
            return Remember(key, open, result);
        }

        static string[] Layers(string[] values) => values ?? Array.Empty<string>();

        internal static bool ValidLayers(string[] mute, string[] keep)
        {
            var all = Layers(mute).Concat(Layers(keep)).ToArray();
            return !all.Any(string.IsNullOrWhiteSpace) && all.Distinct().Count() == all.Length;
        }

        bool expressionsOpen;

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
                EditorUtility.DisplayDialog("Invalid Preset", UiText.InvalidPreset, "OK");
                return;
            }
            if ((data.generate || data.mappings.Length + data.muteInMmd.Length + data.keepInMmd.Length > 0) &&
                !data.Matches(preset.settings) && !EditorUtility.DisplayDialog("Load Preset",
                    (UiText.Japanese ? $"この Avatar の表情と FX Layers を「{preset.name}」の設定に置き換えますか？" : "Replace local expressions and FX layers with " + preset.name + "?"), "Load", "Cancel")) return;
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
                if (!p) Hint(UiText.PresetStart);
                else if (!loaded && Protected(p)) Hint(UiText.ReadOnly);
                string summary = data.generate ? $"{data.mappings.Length} Expressions" : "Keep existing expressions";
                EditorGUILayout.LabelField($"{summary}  ·  {data.muteInMmd.Length + data.keepInMmd.Length} FX Layers", EditorStyles.miniLabel);
                using (new EditorGUILayout.HorizontalScope())
                {
                    using (new EditorGUI.DisabledScope(!loadable || loaded))
                        if (GUILayout.Button("Reload Preset")) ApplyTemplate(setup, p);
                    using (new EditorGUI.DisabledScope(!p || !valid || loaded || Protected(p) || !AssetDatabase.IsOpenForEdit(p)))
                        if (GUILayout.Button("Save Preset") && EditorUtility.DisplayDialog("Save Preset",
                            (UiText.Japanese ? $"「{p.name}」の表情と FX Layers を上書きしますか？ 他の Avatar の設定は変わりません。" : "Overwrite expressions and FX layers in " + p.name + "? Other avatars keep their local settings."), "Save", "Cancel"))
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
            expressionsOpen = Header(FoldoutPrefix + "expressions", false,
                "03   MMD Expression Editor", Status.Info,
                data.generate ? $"{data.mappings.Length} Expressions" : "Keep existing");
            if (!expressionsOpen) return;
            EditorGUILayout.LabelField(UiText.EditLocal, EditorStyles.wordWrappedMiniLabel);
            DrawToggle(serializedObject.FindProperty("settings.generate"), "Generate Expressions");
            source = setup.face ? setup.face.sharedMesh : null;
            if (data.generate) DrawMappings(data, false);
        }

        void DrawAdvanced(AvatarMMDSetup setup, VRCAvatarDescriptor avatar)
        {
            if (!Foldout(FoldoutPrefix + "advancedOpen", "Advanced")) return;
            EditorGUILayout.LabelField("Version", Version);
            var data = setup.settings;
            DrawMeshCopy(setup.face ? setup.face.sharedMesh : null, data, expressionsOpen);
            EditorGUILayout.Space(4);
            Hint(UiText.ImportHint);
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
        MergeWdReport merges;
        SetupChecks checks;
        double nextCheck;

        void RefreshWd(VRCAvatarDescriptor avatar)
        {
            report = InspectWd(avatar);
            merges = MergeWdReport.Inspect(avatar);
            checks = SetupChecks.Inspect((AvatarMMDSetup)target);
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
                EditorGUILayout.HelpBox(UiText.Unsupported, MessageType.Warning);
            if (report.Total > report.On)
                EditorGUILayout.HelpBox((UiText.Japanese ? $"WD Off が {report.Total - report.On} 件あります。意図的に Off にした項目を変換前に確認してください。" : $"{report.Total - report.On} states have WD Off. Review intentional exceptions before converting."), MessageType.Warning);
        }

        public override void OnInspectorGUI()
        {
            UiText.DrawLanguage();
            serializedObject.Update();
            var setup = (AvatarMMDSetup)target;
            var avatar = setup.GetComponentInParent<VRCAvatarDescriptor>(true);

            using (new EditorGUI.DisabledScope(EditorApplication.isPlayingOrWillChangePlaymode))
            {
                if (report == null || (Event.current.type == EventType.Layout && EditorApplication.timeSinceStartup >= nextCheck))
                    RefreshWd(avatar);
                DrawPreset(setup);
                var status = WdStatus(report.On, report.Total, report.Unsupported);
                bool active = setup.isActiveAndEnabled && !setup.CompareTag("EditorOnly");
                var buildMatch = Field(nameof(AvatarMMDSetup.matchAvatarWdOnBuild));
                int planned = merges.Planned(active && buildMatch.boolValue);
                int pending = merges.Count - planned;
                if (pending > 0 && status != Status.Error) status = Status.Warning;
                bool wdOpen = Header(FoldoutPrefix + "wd", merges.Count > 0 || report.On < report.Total || report.Unsupported > 0,
                    "00   Write Defaults", status,
                    pending > 0 ? $"Review MA ({pending})" : planned > 0 ? $"On build ({planned})" : report.Summary);
                if (wdOpen)
                {
                    Hint(UiText.WdSkip);
                    DrawReport(avatar);
                    DrawCopies(setup, avatar);
                    merges.Draw(avatar, buildMatch, active);
                    if (GUI.changed) nextCheck = 0;
                }
                EditorGUILayout.Space(4);
                var face = setup.face;
                bool validFace = face && face.sharedMesh && avatar && face.transform != avatar.transform &&
                    face.transform.IsChildOf(avatar.transform);
                bool faceOpen = Header(FoldoutPrefix + "face", true,
                    "01   Face Setup", !face ? Status.Warning : validFace ? Status.Ok : Status.Error,
                    !face ? "Unassigned" : validFace ? $"{face.sharedMesh.blendShapeCount} Shapes" : "Invalid");
                if (faceOpen)
                {
                    Hint(UiText.FaceHint);
                    DrawFace(setup, avatar);
                }
                EditorGUILayout.Space(4);
                var names = LayerNames(avatar);
                var selected = Layers(setup.settings.muteInMmd).Concat(Layers(setup.settings.keepInMmd)).ToArray();
                bool valid = ValidLayers(setup.settings.muteInMmd, setup.settings.keepInMmd) &&
                    selected.All(n => names.Count(x => x == n) == 1);
                bool fxOpen = Header(FoldoutPrefix + "fx", true,
                    "02   FX Layers in MMD", !valid ? Status.Error :
                    selected.Length == 0 ? Status.Info : Status.Ok, !valid ? "Check layers" : selected.Length == 0 ? "Auto" : $"{selected.Length} Layers");
                if (fxOpen)
                {
                    Hint(UiText.LayerHint);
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
                    int warnings = checks.Warnings.Count + (pending > 0 ? 1 : 0) + (report.Unsupported > 0 ? 1 : 0) + (report.On < report.Total ? 1 : 0);
                    Badge(row, errors > 0 ? Status.Error : warnings > 0 ? Status.Warning : Status.Ok,
                        errors + warnings == 0 ? "Checks passed" : $"{errors} errors, {warnings} warnings");
                    if (errors + warnings == 0 && setup.isActiveAndEnabled && !setup.CompareTag("EditorOnly"))
                        Hint(UiText.Automatic);
                    foreach (var error in checks.Errors) EditorGUILayout.HelpBox(error, MessageType.Error);
                    foreach (var warning in checks.Warnings) EditorGUILayout.HelpBox(warning, MessageType.Warning);
                    if (!wdOpen && pending > 0) EditorGUILayout.HelpBox(UiText.MergeWarning, MessageType.Warning);
                    if (!wdOpen && (report.Unsupported > 0 || report.On < report.Total))
                        EditorGUILayout.HelpBox(UiText.WdWarning, MessageType.Warning);
                }
                EditorGUILayout.Space(4);
                DrawAdvanced(setup, avatar);
            }
        }

        void DrawCopies(AvatarMMDSetup setup, VRCAvatarDescriptor avatar)
        {
            var scope = Field("writeDefaults");
            EditorGUILayout.PropertyField(scope, new GUIContent("Copy Scope"));
            if (Foldout(FoldoutPrefix + "details", "Conversion Options"))
            {
                DrawToggle(Field("respectWdTags"), "Respect WD Tags");
                DrawToggle(Field("ignoreDirectTrees"), "Skip Direct Blend Trees");
                DrawToggle(Field("fillEmptyMotions"), "Fill Empty Motions");
            }
            bool preserve = scope.enumValueIndex == (int)MmdWriteDefaults.Preserve;
            EditorGUILayout.HelpBox(preserve ? UiText.Preserve
                : UiText.Copies, MessageType.Info);
            using (new EditorGUI.DisabledScope(!avatar || !avatar.customizeAnimationLayers || report.Rows.Count == 0 || EditorUtility.IsPersistent(setup) || preserve))
                if (GUILayout.Button("Create and Apply WD On Copies"))
                {
                    serializedObject.ApplyModifiedProperties();
                    try { copyError = null; Apply(setup, WriteDefaultsCopies.EnsureDefaultFolder()); RefreshWd(avatar); }
                    catch (Exception ex) { copyError = UiText.CopyError; Debug.LogException(ex, setup); }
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
            if (!string.IsNullOrWhiteSpace(detectionError)) EditorGUILayout.HelpBox(UiText.FaceError(detectionError), MessageType.Warning);
            var renderer = face.objectReferenceValue as SkinnedMeshRenderer;
            if (!renderer)
                EditorGUILayout.HelpBox(UiText.DetectAtBuild, MessageType.Warning);
            else if (!renderer.sharedMesh || !avatar || renderer.transform == avatar.transform ||
                     !renderer.transform.IsChildOf(avatar.transform))
                EditorGUILayout.HelpBox(UiText.InvalidMesh, MessageType.Error);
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
            EditorGUILayout.LabelField(UiText.LayerDefault, EditorStyles.wordWrappedMiniLabel);
            if (names.Length == 0) EditorGUILayout.HelpBox(UiText.Controller, MessageType.Warning);
            else if (names.Distinct().Count() != names.Length)
                EditorGUILayout.HelpBox(UiText.Duplicate, MessageType.Warning);
            if (mute.arraySize > 0)
                EditorGUILayout.LabelField(UiText.Station, EditorStyles.wordWrappedMiniLabel);
        }

        internal static IEnumerable<AnimatorState> States(AnimatorStateMachine machine) =>
            WriteDefaultsCopies.States(machine);

        internal static void Apply(AvatarMMDSetup setup, string folder) =>
            WriteDefaultsCopies.Apply(setup, folder);
    }
}

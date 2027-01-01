using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace OriTree.SimpleMMD
{
    // Only the inspector that started this sampling session may stop it.
    internal sealed class ExpressionPreview
    {
        AnimationModeDriver driver;
        AnimationClip clip;
        AvatarMMDSetup setup;
        SkinnedMeshRenderer face;
        Mesh mesh;
        AvatarMMDSettings sampled;
        float strength = 100;
        float sampledStrength;
        int active = -1;
        int selection;
        bool visible;
        string error;

        internal bool Running => driver && AnimationMode.InAnimationMode(driver);

        internal void BeginFrame() => visible = false;

        internal void EndFrame()
        {
            if (driver && !visible) Stop();
        }

        internal void Draw(AvatarMMDSetup owner, int index, bool valid)
        {
            bool selected = active == index;
            bool busy = !Running && AnimationMode.InAnimationMode();
            using (new EditorGUILayout.HorizontalScope())
            {
                using (new EditorGUI.DisabledScope(!valid || busy))
                    if (GUILayout.Button(selected ? "Stop Preview" : "Preview", GUILayout.Width(100)))
                    {
                        if (selected) Stop();
                        else
                        {
                            Stop();
                            active = index;
                            error = null;
                        }
                    }
                using (new EditorGUI.DisabledScope(active != index))
                {
                    float next = EditorGUILayout.Slider(active == index ? strength : 100, 0, 100);
                    if (active == index) strength = next;
                }
            }
            if (busy) EditorGUILayout.HelpBox("Stop the other animation preview first.", MessageType.Info);
            if (active != index) return;
            if (!valid) { Stop(); return; }
            visible = true;
            if (error == null)
            {
                try { Sample(owner, index, strength); }
                catch (Exception ex)
                {
                    Stop();
                    active = index;
                    error = ex.Message;
                }
            }
            if (error != null) EditorGUILayout.HelpBox(error, MessageType.Warning);
        }

        internal void Sample(AvatarMMDSetup owner, int index, float amount)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorUtility.IsPersistent(owner) ||
                !owner.face || !owner.face.sharedMesh || !owner.gameObject.scene.isLoaded ||
                owner.face.gameObject.scene != owner.gameObject.scene)
                throw new InvalidOperationException("Select a scene avatar with an assigned face.");
            var avatar = owner.GetComponentInParent<VRC.SDK3.Avatars.Components.VRCAvatarDescriptor>(true);
            if (!avatar || !owner.face.transform.IsChildOf(avatar.transform) || !owner.enabled)
                throw new InvalidOperationException("Enable setup and assign a face on this avatar.");
            var row = owner.settings.mappings[index];
            if (driver && (setup != owner || face != owner.face || mesh != owner.face.sharedMesh || !Running))
                Stop();


            var src = owner.face.sharedMesh;
            var settings = new AvatarMMDSettings { generate = true, mappings = new[] { row } };
            if (driver && active == index && sampled.Matches(settings) && sampledStrength == amount) return;
            MmdMeshBuilder.Plan(src, settings, out var names, out var edits, out _);
            var values = new Dictionary<string, float>();
            void Add(string key, float weight)
            {
                values.TryGetValue(key, out float previous);
                values[key] = previous + src.GetBlendShapeFrameWeight(names[key], 0) * (weight / 100f) * (amount / 100f);
            }
            if (edits.Count == 0) values.Add(row.target, amount);
            else
            {
                Add(row.first, row.firstPercent);
                if (row.blend) Add(row.second, row.secondPercent);
                if (names.ContainsKey(row.target) && !values.ContainsKey(row.target)) values.Add(row.target, 0);
            }

            if (!driver)
            {
                if (AnimationMode.InAnimationMode()) throw new InvalidOperationException("Another preview is active.");
                setup = owner;
                face = owner.face;
                mesh = src;
                driver = ScriptableObject.CreateInstance<AnimationModeDriver>();
                driver.hideFlags = HideFlags.HideAndDontSave;
                clip = new AnimationClip { hideFlags = HideFlags.HideAndDontSave };
                AnimationMode.StartAnimationMode(driver);
                selection = Selection.activeInstanceID;
                Selection.selectionChanged += Stop;
                AssemblyReloadEvents.beforeAssemblyReload += Stop;
                EditorApplication.playModeStateChanged += OnPlay;
                EditorApplication.quitting += Stop;
                EditorSceneManager.sceneSaving += OnSave;
                EditorSceneManager.sceneClosing += OnClose;
                Undo.undoRedoPerformed += Stop;
                EditorApplication.update += Guard;
            }
            clip.ClearCurves();
            foreach (var item in values)
                AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve("", typeof(SkinnedMeshRenderer),
                    "blendShape." + item.Key), AnimationCurve.Constant(0, 1, item.Value));
            AnimationMode.BeginSampling();
            try { AnimationMode.SampleAnimationClip(face.gameObject, clip, 0); }
            finally { AnimationMode.EndSampling(); }
            active = index;
            sampled = settings.Copy();
            sampledStrength = amount;
            SceneView.RepaintAll();
        }

        void Guard()
        {
            if (Selection.activeInstanceID != selection || !Running || !setup || !setup.enabled || !face || face != setup.face ||
                !mesh || mesh != face.sharedMesh || !setup.settings.generate ||
                EditorApplication.isPlayingOrWillChangePlaymode) Stop();
        }

        void OnPlay(PlayModeStateChange change) => Stop();
        void OnSave(Scene scene, string path) => Stop();
        void OnClose(Scene scene, bool removing) => Stop();

        internal void Stop()
        {
            active = -1;
            strength = 100;
            error = null;
            sampled = null;
            Selection.selectionChanged -= Stop;
            AssemblyReloadEvents.beforeAssemblyReload -= Stop;
            EditorApplication.playModeStateChanged -= OnPlay;
            EditorApplication.quitting -= Stop;
            EditorSceneManager.sceneSaving -= OnSave;
            EditorSceneManager.sceneClosing -= OnClose;
            Undo.undoRedoPerformed -= Stop;
            EditorApplication.update -= Guard;
            try { if (Running) AnimationMode.StopAnimationMode(driver); }
            finally
            {
                if (clip) Object.DestroyImmediate(clip);
                if (driver) Object.DestroyImmediate(driver);
                driver = null;
                clip = null;
                setup = null;
                face = null;
                mesh = null;
                SceneView.RepaintAll();
            }
        }
    }
}

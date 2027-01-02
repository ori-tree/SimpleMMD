using System;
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
        GameObject previewObject;
        Mesh generated;
        internal SkinnedMeshRenderer Output { get; private set; }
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
            if (busy) EditorGUILayout.HelpBox(UiText.StopPreview, MessageType.Info);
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
                throw new InvalidOperationException(UiText.Scene);
            var avatar = owner.GetComponentInParent<VRC.SDK3.Avatars.Components.VRCAvatarDescriptor>(true);
            if (!avatar || !owner.face.transform.IsChildOf(avatar.transform) || !owner.enabled)
                throw new InvalidOperationException(UiText.Enable);
            var row = owner.settings.mappings[index];
            if (driver && (setup != owner || face != owner.face || mesh != owner.face.sharedMesh || !Running))
                Stop();


            if (driver && (!Output || !generated || !sampled.Matches(owner.settings)))
            {
                Stop();
                visible = true;
                strength = amount;
            }
            if (driver && active == index && sampledStrength == amount) return;
            if (!driver)
            {
                if (AnimationMode.InAnimationMode()) throw new InvalidOperationException(UiText.Busy);
                setup = owner;
                face = owner.face;
                mesh = face.sharedMesh;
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

                // Keep the source mesh and serialized weights untouched, including on prefab instances.
                try
                {
                    sampled = owner.settings.Copy();
                    generated = MmdMeshBuilder.Build(mesh, sampled);
                    generated.hideFlags = HideFlags.HideAndDontSave;
                    previewObject = EditorUtility.CreateGameObjectWithHideFlags("SimpleMMD Preview",
                        HideFlags.HideAndDontSave, typeof(SkinnedMeshRenderer));
                    SceneManager.MoveGameObjectToScene(previewObject, face.gameObject.scene);
                    previewObject.transform.SetParent(face.transform, false);
                    previewObject.layer = face.gameObject.layer;
                    Output = previewObject.GetComponent<SkinnedMeshRenderer>();
                    EditorUtility.CopySerialized(face, Output);
                    Output.sharedMesh = generated;
                    for (int i = 0; i < generated.blendShapeCount; i++)
                        Output.SetBlendShapeWeight(i, i < mesh.blendShapeCount ? face.GetBlendShapeWeight(i) : 0);

                    AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve("", typeof(SkinnedMeshRenderer),
                        "m_Enabled"), AnimationCurve.Constant(0, 1, 0));
                    AnimationMode.BeginSampling();
                    try { AnimationMode.SampleAnimationClip(face.gameObject, clip, 0); }
                    finally { AnimationMode.EndSampling(); }
                }
                catch { Stop(); throw; }
            }
            if (active >= 0 && active != index)
            {
                int previous = generated.GetBlendShapeIndex(sampled.mappings[active].target);
                Output.SetBlendShapeWeight(previous, previous < mesh.blendShapeCount ? face.GetBlendShapeWeight(previous) : 0);
            }
            int target = generated.GetBlendShapeIndex(row.target);
            if (target < 0) { Stop(); throw new InvalidOperationException("Missing expression: " + row.target); }
            Output.SetBlendShapeWeight(target, amount);
            active = index;
            sampledStrength = amount;
            SceneView.RepaintAll();
        }

        void Guard()
        {
            if (Selection.activeInstanceID != selection || !Running || !Output || !generated || !setup || !setup.enabled || !face || face != setup.face ||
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
                if (previewObject) Object.DestroyImmediate(previewObject);
                if (generated) Object.DestroyImmediate(generated);
                previewObject = null;
                Output = null;
                generated = null;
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

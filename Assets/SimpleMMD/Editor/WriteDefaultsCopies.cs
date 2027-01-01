using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using VRC.SDK3.Avatars.Components;

namespace OriTree.SimpleMMD
{
    internal static class WriteDefaultsCopies
    {
        private const string FolderName = "SimpleMMD Generated";
        internal const string DefaultFolder = "Assets/" + FolderName;

        internal static string EnsureDefaultFolder()
        {
            if (!AssetDatabase.IsValidFolder(DefaultFolder))
            {
                if (System.IO.File.Exists(DefaultFolder) || System.IO.Directory.Exists(DefaultFolder) ||
                    AssetDatabase.GUIDToAssetPath(AssetDatabase.CreateFolder("Assets", FolderName)) != DefaultFolder)
                    throw new InvalidOperationException("Cannot create " + DefaultFolder);
            }
            return DefaultFolder;
        }

        internal static IEnumerable<AnimatorState> States(AnimatorStateMachine machine)
        {
            var seen = new HashSet<AnimatorStateMachine>();
            var pending = new Stack<AnimatorStateMachine>();
            pending.Push(machine);
            while (pending.Count > 0)
            {
                var current = pending.Pop();
                if (!current || !seen.Add(current)) continue;
                foreach (var child in current.states) yield return child.state;
                var children = current.stateMachines;
                for (int i = children.Length - 1; i >= 0; i--)
                    pending.Push(children[i].stateMachine);
            }
        }

        static void CheckMachine(AnimatorStateMachine machine, string path, HashSet<AnimatorStateMachine> seen)
        {
            if (!machine || AssetDatabase.GetAssetPath(machine) != path)
                throw new InvalidOperationException("External or missing state machine: " + path);
            if (!seen.Add(machine)) return;
            foreach (var child in machine.states)
                if (!child.state || AssetDatabase.GetAssetPath(child.state) != path)
                    throw new InvalidOperationException("External or missing state: " + path);
            foreach (var child in machine.stateMachines) CheckMachine(child.stateMachine, path, seen);
        }

        internal static void Preflight(VRCAvatarDescriptor d, MmdWriteDefaults scope, string folder)
        {
            if (!d || !d.customizeAnimationLayers || scope == MmdWriteDefaults.Preserve ||
                !(folder == "Assets" || folder.StartsWith("Assets/", StringComparison.Ordinal)) ||
                !AssetDatabase.IsValidFolder(folder))
                throw new InvalidOperationException("Check the avatar, copy scope and destination folder.");
            var seen = new HashSet<AnimatorStateMachine>();
            foreach (var slot in d.baseAnimationLayers.Concat(d.specialAnimationLayers))
            {
                if (slot.isDefault || !slot.animatorController ||
                    (scope == MmdWriteDefaults.FxOnly && slot.type != VRCAvatarDescriptor.AnimLayerType.FX)) continue;
                if (!(slot.animatorController is AnimatorController source) || !AssetDatabase.IsMainAsset(source))
                    throw new InvalidOperationException("Unsupported controller: " + slot.type);
                string path = AssetDatabase.GetAssetPath(source);
                foreach (var layer in source.layers)
                    if (layer.syncedLayerIndex < 0 || layer.stateMachine) CheckMachine(layer.stateMachine, path, seen);
            }
            if (seen.Count == 0) throw new InvalidOperationException("No controllers available to convert.");
        }

        internal static void Apply(AvatarMMDSetup setup, string folder)
        {
            var d = setup.GetComponentInParent<VRCAvatarDescriptor>(true);
            if (d && SimpleMmdPlugin.FindSetup(d.transform) != setup)
                throw new InvalidOperationException("Check the active setup and its position in the avatar hierarchy.");
            if (!d || setup.writeDefaults == MmdWriteDefaults.Preserve)
                throw new InvalidOperationException("Check the Avatar Descriptor and copy scope.");
            Preflight(d, setup.writeDefaults, folder);
            var groups = new[] { d.baseAnimationLayers.ToArray(), d.specialAnimationLayers.ToArray() };
            var copies = new Dictionary<AnimatorController, AnimatorController>();
            foreach (var slots in groups)
            for (int i = 0; i < slots.Length; i++)
            {
                var slot = slots[i];
                if (slot.isDefault || !slot.animatorController ||
                    (setup.writeDefaults == MmdWriteDefaults.FxOnly && slot.type != VRCAvatarDescriptor.AnimLayerType.FX)) continue;
                if (!(slot.animatorController is AnimatorController source) || !AssetDatabase.IsMainAsset(source))
                    throw new InvalidOperationException("Unsupported controller: " + slot.type);
                if (!copies.TryGetValue(source, out var copy))
                {
                    var src = AssetDatabase.GetAssetPath(source);
                    var path = AssetDatabase.GenerateUniqueAssetPath(folder + "/" + System.IO.Path.GetFileNameWithoutExtension(src) + "_WDOn.controller");
                    if (!AssetDatabase.CopyAsset(src, path)) throw new InvalidOperationException(src);
                    copy = AssetDatabase.LoadAssetAtPath<AnimatorController>(path);
                    var states = copy.layers.Where(l => l.stateMachine).SelectMany(l => States(l.stateMachine)).Distinct().ToArray();
                    if (states.Any(s => !s || AssetDatabase.GetAssetPath(s) != path))
                        throw new InvalidOperationException("External or missing state: " + path);
                    AnimationClip empty = null;
                    foreach (var state in states)
                    {
                        if (setup.ignoreDirectTrees && state.motion is BlendTree tree && tree.blendType == BlendTreeType.Direct) continue;
                        bool Tagged(string tag) => state.name.IndexOf(tag, StringComparison.OrdinalIgnoreCase) >= 0;
                        state.writeDefaultValues = !setup.respectWdTags || Tagged("(WD On)") || !Tagged("(WD Off)");
                        if (!state.motion && setup.fillEmptyMotions)
                        {
                            if (!empty)
                            {
                                string dummy = "__SimpleMMD_Empty";
                                while (d.transform.Find(dummy)) dummy += "_";
                                empty = new AnimationClip { name = "Simple MMD Empty" };
                                empty.SetCurve(dummy, typeof(GameObject), "m_IsActive", AnimationCurve.Constant(0, 1, 1));
                                AssetDatabase.AddObjectToAsset(empty, copy);
                            }
                            state.motion = empty;
                        }
                        EditorUtility.SetDirty(state);
                    }
                    EditorUtility.SetDirty(copy);
                    AssetDatabase.SaveAssetIfDirty(copy);
                    copies.Add(source, copy);
                }
                slots[i].animatorController = copy;
            }
            if (copies.Count == 0) throw new InvalidOperationException("No controllers available to convert.");
            Undo.RecordObjects(new UnityEngine.Object[] { d, setup }, "Apply WD On copies");
            d.baseAnimationLayers = groups[0];
            d.specialAnimationLayers = groups[1];
            setup.writeDefaults = MmdWriteDefaults.Preserve;
            PrefabUtility.RecordPrefabInstancePropertyModifications(d);
            PrefabUtility.RecordPrefabInstancePropertyModifications(setup);
        }
    }
}

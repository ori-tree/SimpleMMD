using System;
using System.Collections.Generic;
using System.Linq;
using nadena.dev.modular_avatar.core;
using UnityEditor.Animations;
using UnityEngine;
using VRC.SDK3.Avatars.Components;

namespace OriTree.SimpleMMD
{
    internal sealed class SetupChecks
    {
        internal readonly List<string> Errors = new List<string>();
        internal readonly List<string> Warnings = new List<string>();

        internal static SetupChecks Inspect(AvatarMMDSetup setup)
        {
            var checks = new SetupChecks();
            var avatar = setup.GetComponentInParent<VRCAvatarDescriptor>(true);
            if (!avatar)
            {
                checks.Errors.Add("Place the setup on the Avatar Descriptor or a direct child.");
                return checks;
            }
            var root = avatar.transform;
            try
            {
                if (SimpleMmdPlugin.FindSetup(root) != setup)
                    checks.Warnings.Add("This setup is inactive. Enable the component and its GameObject to include it.");
            }
            catch (InvalidOperationException e) { checks.Errors.Add(e.Message); }

            if (root.GetComponentsInChildren<MonoBehaviour>(true).Any(c => c && c.enabled &&
                c.GetType().FullName == LegacyImporter.LegacyType))
                checks.Warnings.Add("Legacy MMDSetup found. Disable it after importing the mapping.");
            checks.CheckFace(setup, root);
            checks.CheckLayers(setup, avatar);
            return checks;
        }

        void CheckFace(AvatarMMDSetup setup, Transform root)
        {
            var face = setup.face;
            if (!face)
            {
                face = setup.DetectFace(out var reason);
                if (!face) { Errors.Add(reason); return; }
                Warnings.Add("Using automatic face detection. Click Detect to store the reference.");
            }
            if (!face.sharedMesh || face.transform == root || !face.transform.IsChildOf(root))
            {
                Errors.Add("Select a face mesh under this avatar.");
                return;
            }
            for (var node = face.transform; node != root; node = node.parent)
            {
                if (string.IsNullOrEmpty(node.name) || node.name.Contains("/") ||
                    node.parent.Cast<Transform>().Count(t => t.name == node.name) != 1)
                    Errors.Add($"Use a unique, nonempty name without slashes for '{node.name}'.");
                if (node != face.transform && (!node.gameObject.activeSelf || node.GetComponent<Animator>()))
                    Errors.Add($"Check inactive parents or nested Animators at '{node.name}'.");
            }
            var bodies = root.Cast<Transform>().Where(t => t.name == "Body").ToArray();
            if (bodies.Length > 1) Errors.Add("Multiple Body objects at the root. Rename duplicates.");
            else if (bodies.Length == 1 && bodies[0] != face.transform)
                Warnings.Add("The existing Body will be renamed on the build copy.");
            var preset = setup.settings;
            if (!preset.generate) return;
            try
            {
                MmdMeshBuilder.Plan(face.sharedMesh, preset, out _, out _, out _);
                int skipped = preset.mappings.Count(row => string.IsNullOrEmpty(row.first) &&
                    face.sharedMesh.GetBlendShapeIndex(row.target) < 0);
                skipped += MmdMeshBuilder.MissingTargets(preset.mappings, face.sharedMesh).Length;
                if (skipped > 0) Warnings.Add($"{skipped} missing targets have no input. Review the MMD Expression Editor.");
            }
            catch (Exception e) when (e is ArgumentException || e is NotSupportedException)
            {
                Errors.Add("Check the face mesh and mapping. " + e.Message);
            }
        }

        void CheckLayers(AvatarMMDSetup setup, VRCAvatarDescriptor avatar)
        {
            var mute = setup.settings.muteInMmd ?? Array.Empty<string>();
            var keep = setup.settings.keepInMmd ?? Array.Empty<string>();
            if (mute.Length + keep.Length == 0) return;
            if (!SimpleMmdInspector.ValidLayers(mute, keep))
                Errors.Add("Remove empty or duplicate FX overrides with the minus button.");
            if (avatar.GetComponentsInChildren<ModularAvatarVRChatSettings>(true).Any(c => !c.MMDWorldSupport))
                Errors.Add("Enable MMD World Support in Modular Avatar settings.");
            var fx = SimpleMmdInspector.FxController(avatar);
            if (!fx) { Errors.Add("Assign an FX controller or remove the FX overrides."); return; }
            var layers = fx.layers;
            foreach (var name in mute.Concat(keep).Distinct().Where(n => !string.IsNullOrWhiteSpace(n)))
            {
                var matches = layers.Where(l => l.name == name).ToArray();
                if (matches.Length != 1 || !matches[0].stateMachine)
                {
                    Errors.Add($"Select a unique source FX layer for '{name}' or remove its override.");
                    continue;
                }
                if (mute.Contains(name) && matches[0] != layers[0] && !Mathf.Approximately(matches[0].defaultWeight, 1f))
                    Warnings.Add($"'{name}' starts at weight {matches[0].defaultWeight:0.###}. MMD exit sets it to 1.");
                var controls = matches[0].stateMachine.behaviours.OfType<ModularAvatarMMDLayerControl>().ToArray();
                if (controls.Length > 1 || controls.Any(c => c.DisableInMMDMode != mute.Contains(name)))
                    Errors.Add($"Resolve the Modular Avatar MMD override conflict on '{name}'.");
            }
        }
    }
}

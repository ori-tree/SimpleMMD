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
                checks.Errors.Add(UiText.Placement);
                return checks;
            }
            var root = avatar.transform;
            try
            {
                if (SimpleMmdPlugin.FindSetup(root) != setup)
                    checks.Warnings.Add(UiText.Inactive);
            }
            catch (InvalidOperationException e) { checks.Errors.Add(UiText.Japanese ? "Avatar 直下またはルートに有効な Simple MMD Avatar Setup を 1 つだけ配置してください。" : e.Message); }

            if (root.GetComponentsInChildren<MonoBehaviour>(true).Any(c => c && c.enabled &&
                c.GetType().FullName == LegacyImporter.LegacyType))
                checks.Warnings.Add(UiText.Legacy);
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
                if (!face) { Errors.Add(UiText.FaceError(reason)); return; }
                Warnings.Add(UiText.AutoFace);
            }
            if (!face.sharedMesh || face.transform == root || !face.transform.IsChildOf(root))
            {
                Errors.Add(UiText.Face);
                return;
            }
            for (var node = face.transform; node != root; node = node.parent)
            {
                if (string.IsNullOrEmpty(node.name) || node.name.Contains("/") ||
                    node.parent.Cast<Transform>().Count(t => t.name == node.name) != 1)
                    Errors.Add((UiText.Japanese ? $"「{node.name}」には / を含まない空欄以外の固有名を指定してください。" : $"Use a unique, nonempty name without slashes for '{node.name}'."));
                if (node != face.transform && (!node.gameObject.activeSelf || node.GetComponent<Animator>()))
                    Errors.Add((UiText.Japanese ? $"「{node.name}」の親が無効になっていないか、Animator が入れ子になっていないか確認してください。" : $"Check inactive parents or nested Animators at '{node.name}'."));
            }
            var bodies = root.Cast<Transform>().Where(t => t.name == "Body").ToArray();
            if (bodies.Length > 1) Errors.Add(UiText.Body);
            else if (bodies.Length == 1 && bodies[0] != face.transform)
                Warnings.Add(UiText.Rename);
            var preset = setup.settings;
            if (!preset.generate) return;
            try
            {
                MmdMeshBuilder.Plan(face.sharedMesh, preset, out _, out _, out _);
                int skipped = preset.mappings.Count(row => string.IsNullOrEmpty(row.first) &&
                    face.sharedMesh.GetBlendShapeIndex(row.target) < 0);
                skipped += MmdMeshBuilder.MissingTargets(preset.mappings, face.sharedMesh).Length;
                if (skipped > 0) Warnings.Add((UiText.Japanese ? $"入力がない表情が {skipped} 件あります。MMD Expression Editor を確認してください。" : $"{skipped} missing targets have no input. Review the MMD Expression Editor."));
            }
            catch (Exception e) when (e is ArgumentException || e is NotSupportedException)
            {
                Errors.Add(UiText.Mapping + e.Message);
            }
        }

        void CheckLayers(AvatarMMDSetup setup, VRCAvatarDescriptor avatar)
        {
            var mute = setup.settings.muteInMmd ?? Array.Empty<string>();
            var keep = setup.settings.keepInMmd ?? Array.Empty<string>();
            if (mute.Length + keep.Length == 0) return;
            if (!SimpleMmdInspector.ValidLayers(mute, keep))
                Errors.Add(UiText.Remove);
            if (avatar.GetComponentsInChildren<ModularAvatarVRChatSettings>(true).Any(c => !c.MMDWorldSupport))
                Errors.Add(UiText.Support);
            var fx = SimpleMmdInspector.FxController(avatar);
            if (!fx) { Errors.Add(UiText.Assign); return; }
            var layers = fx.layers;
            foreach (var name in mute.Concat(keep).Distinct().Where(n => !string.IsNullOrWhiteSpace(n)))
            {
                var matches = layers.Where(l => l.name == name).ToArray();
                if (matches.Length != 1 || !matches[0].stateMachine)
                {
                    Errors.Add((UiText.Japanese ? $"「{name}」の FX Layer を一意に指定するか、この設定を削除してください。" : $"Select a unique source FX layer for '{name}' or remove its override."));
                    continue;
                }
                if (mute.Contains(name) && matches[0] != layers[0] && !Mathf.Approximately(matches[0].defaultWeight, 1f))
                    Warnings.Add((UiText.Japanese ? $"「{name}」の初期 weight は {matches[0].defaultWeight:0.###} ですが、MMD 終了時に 1 になります。" : $"'{name}' starts at weight {matches[0].defaultWeight:0.###}. MMD exit sets it to 1."));
                var controls = matches[0].stateMachine.behaviours.OfType<ModularAvatarMMDLayerControl>().ToArray();
                if (controls.Length > 1 || controls.Any(c => c.DisableInMMDMode != mute.Contains(name)))
                    Errors.Add((UiText.Japanese ? $"「{name}」の MMD 設定が Modular Avatar と競合しています。" : $"Resolve the Modular Avatar MMD override conflict on '{name}'."));
            }
        }
    }
}

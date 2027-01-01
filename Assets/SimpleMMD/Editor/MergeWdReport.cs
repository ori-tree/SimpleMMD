using System.Collections.Generic;
using System.Linq;
using nadena.dev.ndmf.animator;
using nadena.dev.modular_avatar.core;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using VRC.SDK3.Avatars.Components;

namespace OriTree.SimpleMMD
{
    internal sealed class MergeWdReport
    {
        readonly List<(ModularAvatarMergeAnimator Merge, string Detail, bool CanMatch)> rows = new();
        int scanned;
        bool fxOn;
        public int Count => rows.Count;

        static bool Included(ModularAvatarMergeAnimator merge, VRCAvatarDescriptor avatar)
        {
            if (merge.layerType != VRCAvatarDescriptor.AnimLayerType.FX ||
                merge.GetComponentInParent<VRCAvatarDescriptor>(true) != avatar) return false;
            for (var t = merge.transform; t; t = t.parent)
            {
                if (t.CompareTag("EditorOnly")) return false;
                if (t == avatar.transform) break;
            }
            return true;
        }

        static bool HasDirect(Motion motion, HashSet<Motion> seen) =>
            motion is BlendTree tree && tree && seen.Add(tree) &&
            (tree.blendType == BlendTreeType.Direct || tree.children.Any(c => HasDirect(c.motion, seen)));

        // MA forces these layers On and excludes them from the FX baseline.
        static bool Forced(AnimatorControllerLayer layer)
        {
            if (layer.blendingMode == AnimatorLayerBlendingMode.Additive) return true;
            var sm = layer.stateMachine;
            return sm && sm.stateMachines.Length == 0 && sm.states.Length == 1 &&
                sm.anyStateTransitions.Length == 0 && sm.defaultState && sm.defaultState.transitions.Length == 0 &&
                HasDirect(sm.defaultState.motion, new HashSet<Motion>());
        }

        static AnimatorState[] Relevant(AnimatorControllerLayer layer) =>
            WriteDefaultsCopies.States(layer.stateMachine).Where(s => s).ToArray();

        public static MergeWdReport Inspect(VRCAvatarDescriptor avatar)
        {
            var result = new MergeWdReport();
            if (!avatar) return result;
            var merges = avatar.GetComponentsInChildren<ModularAvatarMergeAnimator>(true)
                .Where(m => Included(m, avatar) && m.animator).ToArray();
            result.scanned = merges.Length;
            if (merges.Length == 0) return result;

            var fx = avatar.baseAnimationLayers.FirstOrDefault(s => s.type == VRCAvatarDescriptor.AnimLayerType.FX);
            if (avatar.customizeAnimationLayers && !fx.isDefault && fx.animatorController is AnimatorController ac &&
                merges.All(m => m.mergeAnimatorMode == MergeAnimatorMode.Append))
            {
                var states = ac.layers.Where(l => !Forced(l)).SelectMany(Relevant).ToArray();
                result.fxOn = states.Length > 0 && states.All(s => s.writeDefaultValues);
            }

            foreach (var m in merges)
            {
                if (!(m.animator is AnimatorController controller) || m.mergeAnimatorMode != MergeAnimatorMode.Append)
                {
                    result.rows.Add((m, "Review manually • " + m.animator.name, false));
                    continue;
                }
                if (result.fxOn && m.matchAvatarWriteDefaults) continue;
                var off = controller.layers.Where(l => !Forced(l))
                    .Select(l => (l.name, Count: Relevant(l).Count(s => !s.writeDefaultValues)))
                    .Where(x => x.Count > 0).ToArray();
                if (off.Length == 0) continue;
                result.rows.Add((m, $"WD Off × {off.Sum(x => x.Count)} • " +
                    string.Join(", ", off.Select(x => x.name)), result.fxOn));
            }
            return result;
        }

        public int Planned(bool enabled) => enabled ? rows.Count(r => r.CanMatch) : 0;

        static IEnumerable<VirtualState> Relevant(VirtualAnimatorController fx) =>
            fx.Layers.Where(l => l.StateMachine != null)
                .Where(l => l.BlendingMode != AnimatorLayerBlendingMode.Additive)
                .Where(l =>
                {
                    var sm = l.StateMachine;
                    return sm.StateMachines.Count != 0 || sm.States.Count != 1 || sm.AnyStateTransitions.Count != 0 ||
                        sm.DefaultState?.Transitions?.Count != 0 || !(sm.DefaultState.Motion is VirtualBlendTree tree) ||
                        !tree.AllReachableNodes().OfType<VirtualBlendTree>().Any(t => t.BlendType == BlendTreeType.Direct);
                })
                .SelectMany(l => l.StateMachine.AllStates());

        // During virtualization Unity controllers can be empty. Read the same graph MA will merge.
        internal static void MatchBuildCopy(VRCAvatarDescriptor avatar, VirtualControllerContext context)
        {
            if (!avatar || !context.Controllers.TryGetValue(VRCAvatarDescriptor.AnimLayerType.FX, out var fx)) return;
            var merges = avatar.GetComponentsInChildren<ModularAvatarMergeAnimator>(true)
                .Where(m => Included(m, avatar) && m.animator).ToArray();
            if (merges.Length == 0 || merges.Any(m => m.mergeAnimatorMode != MergeAnimatorMode.Append)) return;
            var states = Relevant(fx).ToArray();
            if (states.Length == 0 || states.Any(s => !s.WriteDefaultValues))
            {
                Debug.LogWarning("Simple MMD: skipped MA matching because the build FX is not uniformly WD On.", avatar);
                return;
            }
            foreach (var merge in merges)
            {
                if (merge.matchAvatarWriteDefaults || !(merge.animator is AnimatorController)) continue;
                if (context.Controllers.TryGetValue(merge, out var controller) &&
                    Relevant(controller).Any(s => !s.WriteDefaultValues))
                    merge.matchAvatarWriteDefaults = true;
            }
        }

        public static void Match(VRCAvatarDescriptor avatar, ModularAvatarMergeAnimator[] requested)
        {
            if (!avatar || UnityEditor.SceneManagement.PrefabStageUtility.GetPrefabStage(avatar.gameObject) != null || EditorUtility.IsPersistent(avatar) || EditorApplication.isPlayingOrWillChangePlaymode) return;
            var targets = Inspect(avatar).rows.Where(r => r.CanMatch && requested.Contains(r.Merge))
                .Select(r => r.Merge).ToArray();
            if (targets.Length == 0) return;
            Undo.IncrementCurrentGroup();
            Undo.RecordObjects(targets, "Match Avatar WD");
            foreach (var m in targets)
            {
                m.matchAvatarWriteDefaults = true;
                PrefabUtility.RecordPrefabInstancePropertyModifications(m);
            }
            Undo.IncrementCurrentGroup();
        }

        public void Draw(VRCAvatarDescriptor avatar, SerializedProperty option, bool active)
        {
            EditorGUILayout.Space(4);
            EditorGUILayout.LabelField("MA Merge Animator (FX)", EditorStyles.boldLabel);
            option.boolValue = EditorGUILayout.ToggleLeft("Match Avatar WD on Build", option.boolValue);
            bool apply = active && option.boolValue;
            int planned = Planned(apply);
            if (option.boolValue) EditorGUILayout.HelpBox(UiText.BuildMatch, MessageType.Warning);
            if (scanned == 0) return;
            EditorGUILayout.LabelField($"{Count - planned}/{scanned} to review • {planned} on build", EditorStyles.miniLabel);
            if (Count == 0) return;
            if (Count > planned) EditorGUILayout.HelpBox(UiText.MergeWarning, MessageType.Warning);
            if (!fxOn) EditorGUILayout.HelpBox(UiText.MergeBaseline, MessageType.Info);
            bool editable = avatar && !EditorUtility.IsPersistent(avatar) &&
                UnityEditor.SceneManagement.PrefabStageUtility.GetPrefabStage(avatar.gameObject) == null;
            foreach (var row in rows)
            {
                var m = row.Merge;
                if (!m || !avatar) continue;
                using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
                {
                    EditorGUILayout.LabelField(AnimationUtility.CalculateTransformPath(m.transform, avatar.transform),
                        EditorStyles.wordWrappedLabel);
                    EditorGUILayout.LabelField(row.Detail, EditorStyles.wordWrappedMiniLabel);
                    if (apply && row.CanMatch)
                        EditorGUILayout.LabelField("Will match on build", EditorStyles.boldLabel);
                    using (new EditorGUILayout.HorizontalScope())
                    {
                        if (GUILayout.Button("Select")) Selection.activeGameObject = m.gameObject;
                        if (!apply && row.CanMatch && editable && GUILayout.Button("Match Avatar WD"))
                            Match(avatar, new[] { m });
                    }
                }
            }
            var all = rows.Where(r => r.CanMatch).Select(r => r.Merge).ToArray();
            if (!apply && editable && all.Length > 1 && GUILayout.Button($"Match All ({all.Length})")) Match(avatar, all);
        }
    }
}

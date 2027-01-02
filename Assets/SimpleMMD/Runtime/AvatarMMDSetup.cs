using UnityEngine;
#if UNITY_EDITOR
using System;
using System.Linq;
using VRC.SDK3.Avatars.Components;
#endif
using VRC.SDKBase;

namespace OriTree.SimpleMMD
{
    public enum MmdWriteDefaults { Preserve, FxOnly, AllAssigned }

    [DisallowMultipleComponent, AddComponentMenu("Simple MMD/Simple MMD Avatar Setup")]
    public sealed class AvatarMMDSetup : MonoBehaviour, IEditorOnly
    {
        [Tooltip("Leave empty to detect the face using visemes, eyelids or blend shapes at build time.")]
        public SkinnedMeshRenderer face;
        [Tooltip("Template for loading and saving. Builds use this avatar’s local settings.")]
        public AvatarMMDPreset preset;
        [HideInInspector] public GameObject disableMenu;
        [System.NonSerialized] public bool includeDisableToggle;
        public AvatarMMDSettings settings = new AvatarMMDSettings();

        [UnityEngine.Serialization.FormerlySerializedAs("matchAvatarWdOnBuild")]
        [Tooltip("Mute eligible FX layers containing WD Off states during MMD. Leave their Write Defaults unchanged.")]
        public bool muteWdOffInMmd = true;

        [Tooltip("Controls manual copies of assigned controllers only.")]
        public MmdWriteDefaults writeDefaults = MmdWriteDefaults.AllAssigned;
        public bool respectWdTags = true;
        public bool ignoreDirectTrees = true;
        public bool fillEmptyMotions = true;

#if UNITY_EDITOR
        void Reset()
        {
            face = DetectFace(out _);
        }

        public SkinnedMeshRenderer DetectFace(out string reason)
        {
            reason = null;
            var avatar = GetComponentInParent<VRCAvatarDescriptor>(true);
            if (!avatar) { reason = "No Avatar Descriptor found."; return null; }
            var root = avatar.transform;
            var candidates = root.GetComponentsInChildren<SkinnedMeshRenderer>(true)
                .Where(r => r.sharedMesh && r.sharedMesh.blendShapeCount > 0 && r.transform != root).ToArray();
            var descriptor = avatar;
            if (descriptor)
            {
                var mouth = descriptor.VisemeSkinnedMesh;
                var eyes = descriptor.enableEyeLook ? descriptor.customEyeLookSettings.eyelidsSkinnedMesh : null;
                var linked = candidates.Where(r => r == mouth || r == eyes).ToArray();
                if (linked.Length == 1) return linked[0];
                if (linked.Length > 1) { reason = "Eyes and mouth use different meshes. Select the face manually."; return null; }
            }
            var rows = settings.generate ? settings.mappings : null;
            var needed = (rows ?? Array.Empty<ShapeMapping>()).Where(r => r != null && !string.IsNullOrEmpty(r.first)).ToArray();
            var matches = candidates.Where(r => {
                var mesh = r.sharedMesh;
                if (needed.Length == 0)
                    return mesh.GetBlendShapeIndex("まばたき") >= 0 || mesh.GetBlendShapeIndex("あ") >= 0;
                return needed.All(x => (!x.overwrite && mesh.GetBlendShapeIndex(x.target)>=0) ||
                    (mesh.GetBlendShapeIndex(x.first)>=0 && (!x.blend || (!string.IsNullOrEmpty(x.second) && mesh.GetBlendShapeIndex(x.second)>=0))));
            }).ToArray();
            if (matches.Length != 1) { reason = $"Found {matches.Length} face candidates. Select the face manually."; return null; }
            return matches[0];
        }

#endif
    }
}

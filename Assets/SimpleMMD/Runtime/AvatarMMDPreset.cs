using System;
using System.Linq;
using UnityEngine;

namespace OriTree.SimpleMMD
{
    [Serializable]
    public sealed class AvatarMMDSettings
    {
        public bool generate;
        public ShapeMapping[] mappings = Array.Empty<ShapeMapping>();
        public string[] muteInMmd = Array.Empty<string>();
        public string[] keepInMmd = Array.Empty<string>();

        public AvatarMMDSettings Copy() => new AvatarMMDSettings
        {
            generate = generate,
            mappings = mappings.Select(row => row.Copy()).ToArray(),
            muteInMmd = muteInMmd.ToArray(),
            keepInMmd = keepInMmd.ToArray()
        };

        public bool Matches(AvatarMMDSettings other)
        {
            if (other == null || generate != other.generate || mappings.Length != other.mappings.Length ||
                !muteInMmd.SequenceEqual(other.muteInMmd) || !keepInMmd.SequenceEqual(other.keepInMmd)) return false;
            for (int i = 0; i < mappings.Length; i++)
                if (!mappings[i].Matches(other.mappings[i])) return false;
            return true;
        }
    }

    [CreateAssetMenu(menuName = "Simple MMD/Avatar MMD Preset", fileName = "Avatar MMD Preset")]
    public sealed class AvatarMMDPreset : ScriptableObject
    {
        public AvatarMMDSettings settings = new AvatarMMDSettings();
    }
}

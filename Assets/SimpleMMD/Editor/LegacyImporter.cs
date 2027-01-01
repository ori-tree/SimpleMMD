using System;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace OriTree.SimpleMMD
{
    internal static class LegacyImporter
    {
        internal const string LegacyType = "WataOfuton.Tools.MMDSetup.MMDSetup";

        [MenuItem("Tools/Simple MMD/Import selected MMDSetup")]
        static void Import() => ImportFrom(Selection.activeGameObject);

        internal static AvatarMMDPreset ImportFrom(GameObject go, AvatarMMDSettings current = null)
        {
            var sources = go ? go.GetComponentsInChildren<MonoBehaviour>(true)
                .Where(x => x && x.GetType().FullName == LegacyType).ToArray() : Array.Empty<MonoBehaviour>();
            if (sources.Length != 1)
            {
                EditorUtility.DisplayDialog("Simple MMD", "Select an object with exactly one MMDSetup component.", "OK");
                return null;
            }
            var path = EditorUtility.SaveFilePanelInProject("Create Preset", "Avatar MMD Preset", "asset", "Choose a location for the new preset.");
            if (string.IsNullOrEmpty(path)) return null;
            var preset = ScriptableObject.CreateInstance<AvatarMMDPreset>();
            try
            {
                if (current != null) preset.settings = current.Copy();
                using (var serialized = new SerializedObject(sources[0])) Read(serialized, preset);
                AssetDatabase.CreateAsset(preset, AssetDatabase.GenerateUniqueAssetPath(path));
                EditorGUIUtility.PingObject(preset);
                return preset;
            }
            catch (Exception e)
            {
                if (!EditorUtility.IsPersistent(preset)) UnityEngine.Object.DestroyImmediate(preset);
                Debug.LogException(e, sources[0]);
                return null;
            }
        }

        static SerializedProperty At(SerializedObject source, string field, int i, bool optional = false)
        {
            var array = source.FindProperty(field);
            if (optional && (array == null || array.arraySize == 0)) return null;
            if (array == null || !array.isArray || array.arraySize != LegacyMapping.Targets.Length)
                throw new ArgumentException("Unsupported mapping array length for " + field);
            return array.GetArrayElementAtIndex(i);
        }

        static string Source(SerializedObject source, int i, string suffix, string[] names)
        {
            var stored = At(source, "blendShapeNames" + suffix, i, true)?.stringValue;
            int popup = At(source, "blendShapeIndices" + suffix, i).intValue;
            string name = LegacyMapping.Resolve(stored, popup, names);
            if (name.Length > 0 && !names.Contains(name))
                Debug.LogWarning(LegacyMapping.Targets[i] + " - Keeping a name missing from the source mesh: " + name);
            return name;
        }

        internal static void Read(SerializedObject source, AvatarMMDPreset preset)
        {
            var face = source.FindProperty("faceMesh").objectReferenceValue as Transform;
            var mesh = face ? face.GetComponent<SkinnedMeshRenderer>()?.sharedMesh : null;
            if (!mesh) throw new ArgumentException("Select the original face mesh.");
            var names = Enumerable.Range(0, mesh.blendShapeCount).Select(mesh.GetBlendShapeName).ToArray();
            preset.settings.generate = source.FindProperty("enableGenerateBS").boolValue;
            preset.settings.mappings = LegacyMapping.Targets.Select((target,i) => new ShapeMapping {
                target = target,
                first = Source(source,i,"1",names),
                second = Source(source,i,"2",names),
                firstPercent = At(source,"blendShapePowers1",i).floatValue,
                secondPercent = At(source,"blendShapePowers2",i).floatValue,
                blend = At(source,"enableBlendBS",i).boolValue,
                overwrite = At(source,"enableOverrideBS",i).boolValue
            }).ToArray();
        }
    }
}

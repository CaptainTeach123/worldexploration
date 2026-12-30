#nullable enable
using UnityEditor;
using UnityEngine;

namespace LongNight.Editor.Build
{
    /// <summary>
    /// The settings of the project that have no public way in. The repository does not hold all of these files, and Unity
    /// writes the missing ones when it sees fit, so on the first opening one may still exist only in memory.
    /// </summary>
    public static class ProjectFile
    {
        /// <param name="name">The name of the file without its ending, which is also that of the class inside, such as "QualitySettings".</param>
        /// <param name="inside">The name of the class, when it is another one.</param>
        public static SerializedObject? Open(string name, string? inside = null)
        {
            string path = $"ProjectSettings/{name}.asset";
            Object? found = First(path);
            if (found == null) { AssetDatabase.SaveAssets(); found = First(path); }
            if (found == null) found = Unsupported.GetSerializedAssetInterfaceSingleton(inside ?? name);
            if (found != null) return new SerializedObject(found);
            Debug.LogWarning($"[Long Night] {path} could not be opened.");
            return null;
        }

        private static Object? First(string path)
        {
            Object[] all = AssetDatabase.LoadAllAssetsAtPath(path);
            return all.Length > 0 ? all[0] : null;
        }
    }
}

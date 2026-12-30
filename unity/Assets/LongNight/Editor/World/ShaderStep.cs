#nullable enable
using System;
using System.IO;
using LongNight.Editor.Build;
using UnityEditor;
using UnityEngine;

namespace LongNight.Editor.World
{
    /// <summary>Makes the shaders again when the installed HDRP differs from the one that the repository's copies came from.</summary>
    public static class ShaderStep
    {
        private const string Folder = Paths.Root + "Shaders/Generated/";

        [BuildStep(100, "Shaders", Version = 3)]
        public static void Run()
        {
            UnityEditor.PackageManager.PackageInfo hdrp = UnityEditor.PackageManager.PackageInfo.FindForPackageName("com.unity.render-pipelines.high-definition")
                ?? throw new InvalidOperationException("HDRP is not installed. Open Window > Package Manager and check that \"High Definition RP\" is there and without errors.");
            bool changed = false;
            foreach ((string name, string text) in HdrpTemplate.Make(p => File.ReadAllText(Path.Combine(hdrp.resolvedPath, p))))
            {
                string path = Folder + name;
                if (File.Exists(path) && File.ReadAllText(path).Replace("\r\n", "\n") == text) continue;
                File.WriteAllText(path, text);
                changed = true;
            }
            if (changed)
            {
                Debug.Log($"[Long Night] The shaders were made again for HDRP {hdrp.version}.");
                AssetDatabase.Refresh();
            }
            foreach (string name in new[] { Paths.Surface, Paths.Ground })
            {
                Shader shader = Shader.Find(name);
                if (shader == null) throw new InvalidOperationException($"The shader {name} was not imported. Look for errors above that mention {Folder}.");
                if (ShaderUtil.ShaderHasError(shader)) Debug.LogError($"[Long Night] The shader {name} has errors. Select it in {Folder} to read them. Until then, buildings and ground may be pink.", shader);
            }
        }
    }
}

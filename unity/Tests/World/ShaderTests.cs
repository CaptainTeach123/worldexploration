using System;
using System.IO;
using LongNight.Editor.World;
using NUnit.Framework;

namespace LongNight.World.Tests
{
    /// <summary>The generated shaders in the repository must be what the template makes from the package.</summary>
    public sealed class ShaderTests
    {
        /// <summary>Set LONG_NIGHT_HDRP to the folder of the HDRP package. LONG_NIGHT_WRITE=1 writes the files instead of comparing them.</summary>
        [Test]
        public void MatchTheTemplate()
        {
            string? package = Environment.GetEnvironmentVariable("LONG_NIGHT_HDRP");
            if (string.IsNullOrEmpty(package)) Assert.Ignore("LONG_NIGHT_HDRP is not set.");
            string folder = Path.Combine(Project.Root, "Assets/LongNight/Shaders/Generated");
            bool write = Environment.GetEnvironmentVariable("LONG_NIGHT_WRITE") == "1";
            foreach (var (name, text) in HdrpTemplate.Make(p => File.ReadAllText(Path.Combine(package!, p))))
            {
                string path = Path.Combine(folder, name);
                if (write) File.WriteAllText(path, text);
                else Assert.That(File.ReadAllText(path), Is.EqualTo(text), name);
            }
        }

        [Test]
        public void SayWhatIsWrongWhenThePackageChanges() =>
            Assert.That(() => HdrpTemplate.Make(_ => "something else"), Throws.InvalidOperationException.With.Message.Contains("HDRP has changed"));
    }

    internal static class Project
    {
        public static readonly string Root = Find();
        public static string Asset(string path) => Path.Combine(Root, "Assets/LongNight", path);

        private static string Find()
        {
            for (DirectoryInfo? d = new DirectoryInfo(AppContext.BaseDirectory); d != null; d = d.Parent)
                if (Directory.Exists(Path.Combine(d.FullName, "Assets/LongNight"))) return d.FullName;
            throw new DirectoryNotFoundException("unity/Assets/LongNight");
        }
    }
}

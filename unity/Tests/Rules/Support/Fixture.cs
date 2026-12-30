using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.CompilerServices;
using System.Text.Json;
using NUnit.Framework;

namespace LongNight.Rules.Tests
{
    /// <summary>Recordings of the browser version, made by tools/unity/record-rules.ts.</summary>
    internal static class Fixture
    {
        private static readonly string Folder = Path.Combine(Path.GetDirectoryName(Here())!, "..", "Fixtures");

        /// <summary>More recordings to play, made by tools/unity/fuzz-rules.ts. Null for none.</summary>
        private static readonly string? Extra = Environment.GetEnvironmentVariable("LONGNIGHT_FUZZ");

        public static JsonElement Load(string name) => JsonDocument.Parse(File.ReadAllBytes(Path.Combine(Folder, name + ".json"))).RootElement;

        /// <summary>Paths of all recorded sessions, without the extension.</summary>
        public static IEnumerable<string> Runs()
        {
            foreach (string name in RunsIn(Folder)) yield return "Runs/" + name;
            if (Extra != null) foreach (string name in RunsIn(Extra)) yield return Path.Combine(Path.GetFullPath(Extra), "Runs", name);
        }

        private static IEnumerable<string> RunsIn(string folder)
        {
            string[] files = Directory.GetFiles(Path.Combine(folder, "Runs"), "*.json");
            Array.Sort(files, StringComparer.Ordinal);
            foreach (string file in files) yield return Path.GetFileNameWithoutExtension(file);
        }

        /// <summary>The root of the repository.</summary>
        public static string Repository => Path.GetFullPath(Path.Combine(Folder, "..", "..", "..", ".."));

        public static double D(this JsonElement e, int i) => e[i].GetDouble();
        public static double D(this JsonElement e, string name) => e.GetProperty(name).GetDouble();
        public static int I(this JsonElement e, int i) => e[i].GetInt32();
        public static int I(this JsonElement e, string name) => e.GetProperty(name).GetInt32();
        public static string S(this JsonElement e, string name) => e.GetProperty(name).GetString()!;
        public static JsonElement? Maybe(this JsonElement e, string name) => e.TryGetProperty(name, out JsonElement v) ? v : (JsonElement?)null;

        /// <summary>Fails unless two JSON values say the same. Numbers may differ by a hair, for rounding on the way.</summary>
        public static void AssertSame(JsonElement expected, JsonElement actual, string where)
        {
            if (expected.ValueKind != actual.ValueKind) Assert.Fail($"{where}: expected {expected.GetRawText()}, was {actual.GetRawText()}");
            switch (expected.ValueKind)
            {
                case JsonValueKind.Number:
                    if (!(Math.Abs(expected.GetDouble() - actual.GetDouble()) <= 1e-9)) Assert.Fail($"{where}: expected {expected.GetRawText()}, was {actual.GetRawText()}");
                    break;
                case JsonValueKind.String:
                    if (expected.GetString() != actual.GetString()) Assert.Fail($"{where}: expected {expected.GetRawText()}, was {actual.GetRawText()}");
                    break;
                case JsonValueKind.Array:
                    if (expected.GetArrayLength() != actual.GetArrayLength()) Assert.Fail($"{where}: expected {expected.GetRawText()}, was {actual.GetRawText()}");
                    for (int i = 0; i < expected.GetArrayLength(); i++) AssertSame(expected[i], actual[i], $"{where}[{i}]");
                    break;
                case JsonValueKind.Object:
                    foreach (JsonProperty p in actual.EnumerateObject()) if (!expected.TryGetProperty(p.Name, out _)) Assert.Fail($"{where}: {p.Name} was not expected");
                    foreach (JsonProperty p in expected.EnumerateObject())
                    {
                        if (!actual.TryGetProperty(p.Name, out JsonElement v)) Assert.Fail($"{where}: {p.Name} is missing");
                        AssertSame(p.Value, v, $"{where}.{p.Name}");
                    }
                    break;
            }
        }

        private static string Here([CallerFilePath] string path = "") => path;
    }
}

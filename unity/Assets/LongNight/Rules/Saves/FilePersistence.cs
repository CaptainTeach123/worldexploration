#nullable enable
using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;

namespace LongNight.Rules
{
    /// <summary>
    /// Saves as files in a folder: world.json, and one file for each character. A thread of its own writes them, and
    /// each is complete before it takes the place of the last, so that a crash never leaves half a save.
    /// </summary>
    public sealed class FilePersistence : IPersistence, IDisposable
    {
        private const string WorldFile = "world.json";

        private readonly string _folder;
        private readonly Thread _writer;
        /// <summary>The newest text for each file that has not been written yet.</summary>
        private readonly Dictionary<string, string> _waiting = new Dictionary<string, string>();
        private bool _isClosing;

        public FilePersistence(string folder)
        {
            _folder = folder;
            Directory.CreateDirectory(Path.Combine(folder, "characters"));
            _writer = new Thread(Run) { IsBackground = true, Name = "Long Night saves" };
            _writer.Start();
        }

        /// <summary>The last thing that could not be written, or null.</summary>
        public string? Problem { get; private set; }

        /// <summary>The saved world, or null when there is none. A file that cannot be read is set aside, not overwritten.</summary>
        public WorldSave? LoadWorld()
        {
            string? text = ReadText(WorldFile);
            if (text == null) return null;
            WorldSave? world = SaveJson.ReadWorld(text);
            if (world == null) File.Copy(Path.Combine(_folder, WorldFile), Path.Combine(_folder, "world.damaged.json"), overwrite: true);
            return world;
        }

        public Task<CharacterSave?> LoadCharacterAsync(string token) => Task.Run(() =>
        {
            string? text = ReadText(FileOf(token));
            if (text == null) return null;
            return SaveJson.ReadCharacter(text) ?? throw new InvalidDataException("A character could not be read.");
        });

        public void SaveCharacter(string token, CharacterSave character) => Write(FileOf(token), SaveJson.Write(character));
        public void SaveWorld(WorldSave world) => Write(WorldFile, SaveJson.Write(world));

        /// <summary>Writes everything that is waiting, and stops.</summary>
        public void Dispose()
        {
            lock (_waiting) { _isClosing = true; Monitor.Pulse(_waiting); }
            _writer.Join();
        }

        /// <summary>Only the server's own tokens become names of files.</summary>
        private static string FileOf(string token)
        {
            foreach (char c in token) if (!((c >= 'a' && c <= 'f') || (c >= '0' && c <= '9') || c == '-')) throw new ArgumentException("Not a token.", nameof(token));
            return Path.Combine("characters", token + ".json");
        }

        private string? ReadText(string file)
        {
            lock (_waiting) if (_waiting.TryGetValue(file, out string? newest)) return newest;
            string path = Path.Combine(_folder, file);
            return File.Exists(path) ? File.ReadAllText(path) : null;
        }

        private void Write(string file, string text)
        {
            lock (_waiting) { _waiting[file] = text; Monitor.Pulse(_waiting); }
        }

        private void Run()
        {
            while (true)
            {
                string file = "", text = "";
                lock (_waiting)
                {
                    while (_waiting.Count == 0 && !_isClosing) Monitor.Wait(_waiting);
                    if (_waiting.Count == 0) return;
                    foreach (KeyValuePair<string, string> first in _waiting) { file = first.Key; text = first.Value; break; }
                }
                bool written = Replace(Path.Combine(_folder, file), text);
                lock (_waiting)
                {
                    // It waits until it is on the disk, so that nobody reads an older one. A newer text stays.
                    if (written && ReferenceEquals(_waiting[file], text)) _waiting.Remove(file);
                    if (!written && _isClosing) return;
                }
                if (!written) Thread.Sleep(500);
            }
        }

        private bool Replace(string path, string text)
        {
            string half = path + ".new";
            try
            {
                File.WriteAllText(half, text);
                if (File.Exists(path)) File.Replace(half, path, null); else File.Move(half, path);
                Problem = null;
                return true;
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { Problem = $"{path} could not be written: {e.Message}"; return false; }
        }
    }
}

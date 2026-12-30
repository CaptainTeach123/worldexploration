#nullable enable
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using LongNight.Rules;

namespace LongNight.Session
{
    /// <summary>
    /// Keeps characters and the world as files in the user's folder. Writing happens in the background, in order. A
    /// file is replaced only by a complete one, and the one before it is kept, so that a power cut loses half a minute
    /// at most.
    /// </summary>
    public sealed class FileSaves : IPersistence
    {
        private readonly string _folder;
        private readonly object _gate = new object();
        private readonly Dictionary<string, string> _waiting = new Dictionary<string, string>();
        private Task _writing = Task.CompletedTask;
        private bool _busy;

        public FileSaves(string folder) { _folder = folder; Directory.CreateDirectory(folder); }

        /// <summary>The last thing that went wrong while saving, for the player. Null when all is well.</summary>
        public string? Trouble { get; private set; }

        private string WorldFile => Path.Combine(_folder, "world.json");
        private string FileOf(string token) => Path.Combine(_folder, "character-" + token + ".json");

        public Task<CharacterSave?> LoadCharacterAsync(string token) => Task.Run(() => Load(FileOf(token), SaveJson.ReadCharacter));
        public void SaveCharacter(string token, CharacterSave character) => Queue(FileOf(token), SaveJson.Write(character));
        public void SaveWorld(WorldSave world) => Queue(WorldFile, SaveJson.Write(world));

        /// <summary>Null when this world is new.</summary>
        public WorldSave? LoadWorld() => Load(WorldFile, SaveJson.ReadWorld);

        /// <summary>Waits until everything is on disk.</summary>
        public void Flush()
        {
            while (true)
            {
                Task writing;
                lock (_gate) { if (!_busy) return; writing = _writing; }
                writing.Wait();
            }
        }

        /// <summary>Deletes everything, for a new world.</summary>
        public void Clear()
        {
            Flush();
            foreach (string f in Directory.GetFiles(_folder, "*.json*")) File.Delete(f);
        }

        private T? Load<T>(string file, Func<string, T?> read) where T : class
        {
            Flush();
            bool found = false;
            foreach (string f in new[] { file, file + ".old" })
            {
                if (!File.Exists(f)) continue;
                found = true;
                T? got = read(File.ReadAllText(f, Encoding.UTF8));
                if (got != null) return got;
            }
            // Beginning afresh would write over something that might still be rescued by hand.
            if (found) throw new InvalidDataException($"The save {file} cannot be read.");
            return null;
        }

        private void Queue(string file, string text)
        {
            lock (_gate)
            {
                _waiting[file] = text;
                if (_busy) return;
                _busy = true;
                _writing = Task.Run(WriteAll);
            }
        }

        private void WriteAll()
        {
            while (true)
            {
                string file, text;
                lock (_gate)
                {
                    if (_waiting.Count == 0) { _busy = false; return; }
                    using Dictionary<string, string>.Enumerator e = _waiting.GetEnumerator();
                    e.MoveNext();
                    file = e.Current.Key; text = e.Current.Value;
                }
                try { Replace(file, text); Trouble = null; }
                catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { Trouble = $"The game could not be saved: {e.Message}"; }
                // A newer version may have been queued while this one was written.
                lock (_gate) if (ReferenceEquals(_waiting[file], text)) _waiting.Remove(file);
            }
        }

        private static void Replace(string file, string text)
        {
            string fresh = file + ".new";
            using (var to = new FileStream(fresh, FileMode.Create, FileAccess.Write, FileShare.None))
            {
                byte[] bytes = new UTF8Encoding(false).GetBytes(text);
                to.Write(bytes, 0, bytes.Length);
                to.Flush(true);
            }
            if (File.Exists(file)) File.Replace(fresh, file, file + ".old");
            else File.Move(fresh, file);
        }
    }
}

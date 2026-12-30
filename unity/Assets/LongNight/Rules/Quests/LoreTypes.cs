#nullable enable
using System.Collections.Generic;

namespace LongNight.Rules
{
    public enum LoreId { Hound, Marrow, Warden, Voice, Saint }

    public sealed class LoreLine
    {
        internal LoreLine(string text, string source, bool reliable) { Text = text; Source = source; Reliable = reliable; }

        public string Text { get; }
        public string Source { get; }
        /// <summary>True when the simulation really behaves this way. Never shown to the player.</summary>
        public bool Reliable { get; }
    }

    public sealed class LoreEntry
    {
        internal LoreEntry(LoreId id, string title, string epithet, params LoreLine[] lines) { Id = id; Title = title; Epithet = epithet; Lines = lines; }

        public LoreId Id { get; }
        public string Title { get; }
        public string Epithet { get; }
        public IReadOnlyList<LoreLine> Lines { get; }
    }

    /// <summary>One line of one journal entry.</summary>
    public readonly struct Lesson
    {
        public readonly LoreId Entry;
        public readonly int Line;

        public Lesson(LoreId entry, int line) { Entry = entry; Line = line; }
    }

    public sealed class Clue
    {
        internal Clue(string id, string title, string text, params Lesson[] lessons) { Id = id; Title = title; Text = text; Lessons = lessons; }

        public string Id { get; }
        public string Title { get; }
        public string Text { get; }
        public IReadOnlyList<Lesson> Lessons { get; }
    }

    /// <summary>What one traveller has learned, in the order in which they learned it.</summary>
    public sealed class Journal
    {
        private readonly List<Lesson> _lessons = new List<Lesson>();

        public Journal() { }
        public Journal(Journal other) => _lessons.AddRange(other._lessons);

        public IReadOnlyList<Lesson> Lessons => _lessons;

        /// <summary>Returns false when it was known already.</summary>
        internal bool Learn(Lesson lesson)
        {
            foreach (Lesson known in _lessons) if (known.Entry == lesson.Entry && known.Line == lesson.Line) return false;
            _lessons.Add(lesson);
            return true;
        }
    }
}

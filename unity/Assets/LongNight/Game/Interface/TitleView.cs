#nullable enable
using System;
using System.Collections.Generic;
using LongNight.Rules;
using UnityEngine.UIElements;

namespace LongNight.Interface
{
    public enum Way
    {
        /// <summary>One's own world, closed.</summary>
        Alone,
        /// <summary>One's own world, open to others.</summary>
        Open,
        Join,
    }

    /// <summary>The first page: who to be, and how to go.</summary>
    public sealed class TitleView
    {
        private readonly VisualElement _root, _tale;
        private readonly Dictionary<CallingId, Button> _callings = new Dictionary<CallingId, Button>();
        private readonly TextField _name = new TextField { maxLength = ClientMessageCheck.LongestName }, _address = new TextField { maxLength = 120 };
        private readonly Label _note = Ui.Text("", "note");
        private readonly List<Button> _ways = new List<Button>();
        private Func<CallingId, string> _alive = _ => "";

        public TitleView(VisualElement parent)
        {
            VisualElement callings = Ui.Box("callings");
            foreach (CallingId c in Names.Callings.All)
            {
                CallingId calling = c;
                Button b = Ui.Word(Callings.Get(c).Name, () => { Choose(calling); Picked?.Invoke(calling); }, "calling");
                _callings[c] = b;
                callings.Add(b);
            }
            _tale = Ui.Box("tale");
            VisualElement fields = Ui.Box("", Field("Name", _name), Field("Address of a friend", _address));
            _name.style.width = _address.style.width = 460;
            VisualElement start = Ui.Box("start", GoBy("Walk alone", Way.Alone), GoBy("Open your world", Way.Open), GoBy("Join a friend", Way.Join), Ui.Word("Settings", () => Settings?.Invoke()), Ui.Word("Close", () => Quit?.Invoke()));
            _root = new VisualElement().With("layer title").Put(new SideShade().With("title-shade"), Ui.Text("The Long Night", "title-name fell"), callings, _tale, fields, start, _note);
            parent.Add(_root);
        }

        public CallingId Calling { get; private set; }
        public string Name { get => _name.value.Trim(); set => _name.value = value; }
        public string Address { get => _address.value.Trim(); set => _address.value = value; }

        public event Action<CallingId>? Chosen;
        /// <summary>Chosen by the player's own hand, and not because the page opened.</summary>
        public event Action<CallingId>? Picked;
        public event Action<Way>? Go;
        public event Action? Settings;
        public event Action? Quit;

        /// <summary>One line about the character of a calling who is waiting in this world, or an empty text.</summary>
        public void Describe(Func<CallingId, string> alive) { _alive = alive; Tell(Calling); }

        private Button GoBy(string text, Way way) { Button b = Ui.Word(text, () => Go?.Invoke(way)); _ways.Add(b); return b; }

        private static VisualElement Field(string name, TextField field)
        {
            Label l = Ui.Text(name, "field-name");
            return Ui.Box("field", l, field);
        }

        public void Choose(CallingId calling)
        {
            Calling = calling;
            foreach (KeyValuePair<CallingId, Button> b in _callings) b.Value.EnableInClassList("word-chosen", b.Key == calling);
            Tell(calling);
            Chosen?.Invoke(calling);
        }

        private void Tell(CallingId calling)
        {
            Calling c = Callings.Get(calling);
            _tale.Clear();
            _tale.Add(Ui.Text(c.Epithet, "ember fell-italic heading"));
            foreach (string t in c.Story) _tale.Add(Ui.Text(t, "tale-text"));
            foreach (string t in c.Perks) _tale.Add(Ui.Text("–  " + t, "perk"));
            string alive = _alive(calling);
            if (alive.Length > 0) { Label l = Ui.Text(alive, "italic dim"); l.style.marginTop = 12; _tale.Add(l); }
        }

        public void Note(string text, bool bad = false) { _note.Say(text); _note.EnableInClassList("note-bad", bad); }
        /// <summary>Nothing can be begun while something is under way.</summary>
        public void Busy(bool busy) { foreach (Button b in _ways) b.SetEnabled(!busy); }

        public void Show(bool visible)
        {
            _root.Show(visible);
            if (visible) _ways[0].schedule.Execute(() => _ways[0].Focus()).ExecuteLater(60);
        }
    }
}

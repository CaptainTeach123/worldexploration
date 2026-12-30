#nullable enable
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace LongNight.Interface
{
    /// <summary>One line of the settings. The game says what it holds and what a change does.</summary>
    public abstract class Option
    {
        protected Option(string group, string name) { Group = group; Name = name; }
        public string Group { get; }
        public string Name { get; }
        /// <summary>One sentence for whoever wonders. May be empty.</summary>
        public string Hint { get; set; } = "";
        internal abstract VisualElement Make();

        protected VisualElement Field(VisualElement control)
        {
            VisualElement field = Ui.Box("field", Ui.Text(Name, "field-name"), control);
            if (Hint.Length > 0) { Label l = Ui.Text(Hint, "dim"); l.style.marginLeft = 40; l.style.fontSize = 23; field.Add(l); }
            return field;
        }
    }

    /// <summary>A choice between a few words.</summary>
    public sealed class ChoiceOption : Option
    {
        private readonly Func<IReadOnlyList<string>> _words;
        private readonly Func<int> _get;
        private readonly Action<int> _set;

        public ChoiceOption(string group, string name, Func<IReadOnlyList<string>> words, Func<int> get, Action<int> set) : base(group, name) { _words = words; _get = get; _set = set; }

        internal override VisualElement Make()
        {
            Label value = Ui.Text("", "choice-value");
            void Show() { IReadOnlyList<string> w = _words(); value.Say(w.Count == 0 ? "" : w[Mathf.Clamp(_get(), 0, w.Count - 1)]); }
            void Step(int by) { int n = _words().Count; if (n == 0) return; _set(((_get() + by) % n + n) % n); Show(); }
            Button less = Ui.Word("‹", () => Step(-1), "choice-arrow"), more = Ui.Word("›", () => Step(1), "choice-arrow");
            less.name = Name + "-less"; more.name = Name + "-more";
            Show();
            return Field(Ui.Box("choice", less, value, more));
        }
    }

    /// <summary>A level from 0 to 1.</summary>
    public sealed class LevelOption : Option
    {
        private readonly Func<float> _get;
        private readonly Action<float> _set;

        public LevelOption(string group, string name, Func<float> get, Action<float> set) : base(group, name) { _get = get; _set = set; }

        internal override VisualElement Make() => Field(new Slide(_get(), _set));

        private sealed class Slide : VisualElement
        {
            private readonly Action<float> _set;
            private readonly VisualElement _track = new VisualElement();
            private readonly Label _text = Ui.Text("", "slide-value");
            private float _value;

            public Slide(float value, Action<float> set)
            {
                _set = set; _value = value;
                this.With("slide");
                _track.With("slide-track");
                _track.focusable = true;
                _track.generateVisualContent += Draw;
                _track.RegisterCallback<PointerDownEvent>(e => { _track.CapturePointer(e.pointerId); To(e.localPosition.x); });
                _track.RegisterCallback<PointerMoveEvent>(e => { if (_track.HasPointerCapture(e.pointerId)) To(e.localPosition.x); });
                _track.RegisterCallback<PointerUpEvent>(e => _track.ReleasePointer(e.pointerId));
                _track.RegisterCallback<FocusInEvent>(_ => { Ui.Sound("ui_move"); _track.MarkDirtyRepaint(); });
                _track.RegisterCallback<FocusOutEvent>(_ => _track.MarkDirtyRepaint());
                _track.RegisterCallback<NavigationMoveEvent>(e =>
                {
                    if (e.direction != NavigationMoveEvent.Direction.Left && e.direction != NavigationMoveEvent.Direction.Right) return;
                    Change(_value + (e.direction == NavigationMoveEvent.Direction.Left ? -0.05f : 0.05f));
                    e.StopPropagation(); _track.focusController?.IgnoreEvent(e);
                });
                Add(_track); Add(_text);
                Say();
            }

            private void To(float x) => Change((x - 8) / Mathf.Max(1, _track.contentRect.width - 16));
            private void Change(float value)
            {
                value = Mathf.Round(Mathf.Clamp01(value) * 20) / 20;
                if (Mathf.Approximately(value, _value)) return;
                _value = value; _set(value); Say();
                Ui.Sound("ui_move");
            }
            private void Say() { _text.Say(Mathf.RoundToInt(_value * 100).ToString()); _track.MarkDirtyRepaint(); }

            private void Draw(MeshGenerationContext context)
            {
                Rect r = _track.contentRect;
                Painter2D p = context.painter2D;
                bool chosen = _track.focusController?.focusedElement == _track;
                float y = r.center.y, x = Mathf.Lerp(8, r.width - 8, _value);
                p.lineWidth = 2; p.strokeColor = new Color(Ui.Dim.r, Ui.Dim.g, Ui.Dim.b, 0.4f);
                p.BeginPath(); p.MoveTo(new Vector2(8, y)); p.LineTo(new Vector2(r.width - 8, y)); p.Stroke();
                p.lineWidth = 4; p.strokeColor = chosen ? Ui.Ember : Ui.Dim;
                p.BeginPath(); p.MoveTo(new Vector2(8, y)); p.LineTo(new Vector2(x, y)); p.Stroke();
                p.fillColor = chosen ? Ui.Ember : Ui.Bone;
                p.BeginPath(); p.MoveTo(new Vector2(x - 9, y)); p.LineTo(new Vector2(x, y - 11)); p.LineTo(new Vector2(x + 9, y)); p.LineTo(new Vector2(x, y + 11)); p.ClosePath(); p.Fill();
            }
        }
    }

    /// <summary>A key or button that can be given another place.</summary>
    public sealed class KeyOption : Option
    {
        private readonly Func<bool, string> _get;
        private readonly Action<bool, Action> _listen;

        /// <param name="get">The words for the present key. True asks for the gamepad.</param>
        /// <param name="listen">Waits for a new one and then calls back.</param>
        public KeyOption(string group, string name, Func<bool, string> get, Action<bool, Action> listen) : base(group, name) { _get = get; _listen = listen; }

        internal override VisualElement Make() => Field(Ui.Box("row", One(false), One(true)));

        private Button One(bool gamepad)
        {
            Button b = null!;
            b = Ui.Word(_get(gamepad), () => { b.text = "Press something"; _listen(gamepad, () => { b.text = _get(gamepad); b.Focus(); }); }, "word-small");
            b.name = Name + (gamepad ? "-pad" : "-key");
            b.style.width = 330;
            b.SetEnabled(_get(gamepad).Length > 0);
            return b;
        }
    }

    /// <summary>Something to press among the settings.</summary>
    public sealed class DeedOption : Option
    {
        private readonly Action _deed;
        public DeedOption(string group, string name, Action deed) : base(group, name) => _deed = deed;
        internal override VisualElement Make() { Button b = Ui.Word(Name, _deed, "word-small"); b.name = Name; return b; }
    }

    internal sealed class SettingsPage : Page
    {
        private static int s_group;
        private readonly IReadOnlyList<Option> _options;
        private readonly List<string> _groups = new List<string>();
        private readonly List<Button> _tabs = new List<Button>();
        private readonly Action _closed;

        public SettingsPage(IReadOnlyList<Option> options, Action closed) : base("Settings")
        {
            _options = options; _closed = closed;
            foreach (Option o in options) if (!_groups.Contains(o.Group)) _groups.Add(o.Group);
            VisualElement row = Ui.Box("panel-tabs");
            for (int i = 0; i < _groups.Count; i++) { int at = i; Button b = Ui.Word(_groups[i], () => Open(at), "word-small"); _tabs.Add(b); row.Add(b); }
            Head.Clear();
            Head.Add(Ui.Box("grow", Title, row));
            Draw();
        }

        public override bool Pauses => true;
        public override void Turn(int step) => Open((s_group + step + _groups.Count) % _groups.Count);
        public override void Closed() => _closed();

        private void Open(int group) { s_group = group; Ui.Sound("ui_page"); Draw(); Ui.FocusFirst(Body); }

        private void Draw()
        {
            s_group = Mathf.Clamp(s_group, 0, _groups.Count - 1);
            for (int i = 0; i < _tabs.Count; i++) _tabs[i].EnableInClassList("word-chosen", i == s_group);
            Body.Clear();
            foreach (Option o in _options) if (o.Group == _groups[s_group]) Body.Add(o.Make());
            Body.verticalScroller.value = 0;
        }
    }

    /// <summary>The way out, the settings, and a rest when nobody else is playing.</summary>
    internal sealed class PausePage : Page
    {
        public PausePage(string where, Action goOn, Action settings, Action journal, Action pack, Action leave, Action quit) : base("A breath")
        {
            Body.Add(Ui.Text(where, "epithet"));
            foreach ((string word, Action deed) in new[] { ("Go on", goOn), ("Pack", pack), ("Journal", journal), ("Settings", settings), ("Leave for the title", leave), ("Close the game", quit) })
            {
                Button b = Ui.Word(word, deed);
                b.name = word; b.style.alignSelf = Align.FlexStart;
                Body.Add(b);
            }
            Body.Add(Ui.Text("The road is kept as you leave it. A character who dies is not.", "epithet"));
        }

        public override bool Pauses => true;
    }
}

#nullable enable
using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace LongNight.Interface
{
    /// <summary>Short ways to make the few kinds of element that the interface consists of.</summary>
    internal static class Ui
    {
        public static readonly Color Bone = new Color32(230, 220, 198, 255), Dim = new Color32(168, 156, 132, 255), Ember = new Color32(224, 144, 74, 255),
            Blood = new Color32(166, 58, 44, 255), Ink = new Color32(11, 10, 9, 255), Night = new Color32(92, 112, 142, 255);

        /// <summary>Raised when something is chosen, pressed or refused, so that it can be heard.</summary>
        public static event Action<string>? Heard;
        public static void Sound(string cue) => Heard?.Invoke(cue);

        public static T With<T>(this T e, string classes) where T : VisualElement
        {
            foreach (string c in classes.Split(' ')) if (c.Length > 0) e.AddToClassList(c);
            return e;
        }

        public static T Put<T>(this T parent, params VisualElement?[] children) where T : VisualElement
        {
            foreach (VisualElement? c in children) if (c != null) parent.Add(c);
            return parent;
        }

        public static VisualElement Box(string classes, params VisualElement?[] children) => new VisualElement { pickingMode = PickingMode.Ignore }.With(classes).Put(children);
        public static Label Text(string text, string classes = "") => new Label(text) { pickingMode = PickingMode.Ignore, enableRichText = false }.With(classes);

        /// <summary>A word that can be pressed with mouse, key or gamepad.</summary>
        public static Button Word(string text, Action pressed, string classes = "", string cue = "ui_accept") => Pressable(new Button { text = text }, pressed, cue).With("word " + classes);

        /// <summary>A row of a list that can be pressed.</summary>
        public static Button Line(string icon, string name, string blurb, string price, Action pressed, string classes = "")
        {
            Button b = Pressable(new Button { text = "" }, pressed).With("line " + classes);
            return b.Put(new Icon(icon, 50), Box("line-text", Text(name, "line-name"), blurb.Length > 0 ? Text(blurb, "line-blurb") : null), price.Length > 0 ? Text(price, "line-price") : null);
        }

        private static Button Pressable(Button b, Action pressed, string cue = "ui_accept")
        {
            b.clicked += () => { Sound(cue); pressed(); };
            b.RegisterCallback<FocusInEvent>(_ => Sound("ui_move"));
            b.RegisterCallback<PointerEnterEvent>(_ => { if (b.enabledInHierarchy) Sound("ui_move"); });
            return b;
        }

        public static void Show(this VisualElement e, bool visible)
        {
            if (visible == e.IsShown()) return;
            // A button that is hidden with the focus on it would go on answering to Enter and to the gamepad.
            if (!visible && e.panel?.focusController?.focusedElement is VisualElement v && (v == e || e.Contains(v))) v.Blur();
            e.EnableInClassList("hidden", !visible);
        }
        public static bool IsShown(this VisualElement e) => !e.ClassListContains("hidden");
        /// <summary>Fades an element with the class "fades".</summary>
        public static void Fade(this VisualElement e, bool visible) => e.EnableInClassList("gone", !visible);

        /// <summary>Changes a text only when it is different, because every change lays it out again.</summary>
        public static void Say(this Label l, string text) { if (l.text != text) l.text = text; }

        public static ScrollView Scroll(params VisualElement?[] children)
        {
            var s = new ScrollView(ScrollViewMode.Vertical) { horizontalScrollerVisibility = ScrollerVisibility.Hidden, mouseWheelScrollSize = 120 };
            foreach (VisualElement? c in children) if (c != null) s.Add(c);
            // Whoever moves through a list without a mouse must see where they are.
            s.RegisterCallback<FocusInEvent>(e => { if (e.target is VisualElement v && s.contentContainer.Contains(v)) s.ScrollTo(v); });
            return s;
        }

        /// <summary>The first thing in a panel that can be pressed gets the focus.</summary>
        public static void FocusFirst(VisualElement within) => within.schedule.Execute(() => within.Query<Button>().Where(b => b.enabledInHierarchy && b.canGrabFocus).First()?.Focus()).ExecuteLater(30);
    }
}

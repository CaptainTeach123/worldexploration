#nullable enable
using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace LongNight.Interface
{
    /// <summary>One place in the pack. It stays where it is, and shows another thing when it is told to.</summary>
    internal sealed class PackSlot : VisualElement
    {
        private readonly Icon _icon;
        private readonly Label _count = Ui.Text("", "pack-count strong"), _key = Ui.Text("", "pack-key strong");
        private readonly VisualElement _load = Ui.Box("pack-load-fill"), _loadBox, _notches = Ui.Box("pack-notches hidden");

        /// <param name="chosen">Pressed, or reached by keys.</param>
        /// <param name="peek">The pointer moves over it, at this place of the panel, or has left it.</param>
        /// <param name="act">Pressed twice.</param>
        /// <param name="enter">Enter, or the lowest button of a gamepad.</param>
        public PackSlot(Action<PackSlot> chosen, Action<PackSlot, Vector2?> peek, Action<PackSlot> act, Action<PackSlot> enter, string classes = "", float icon = 86)
        {
            this.With("pack-slot " + classes);
            _icon = new Icon("seal", icon).With("pack-icon");
            this.Put(_icon, _key, _count, _notches, _loadBox = Ui.Box("pack-load", _load));
            RegisterCallback<FocusInEvent>(_ => chosen(this));
            RegisterCallback<PointerDownEvent>(e => { if (e.button == 0 && Thing != null) Focus(); });
            RegisterCallback<ClickEvent>(e => { if (e.clickCount == 2 && Thing != null) act(this); });
            // Not when it is entered: a slot that slides under a mouse that lies still is entered too.
            RegisterCallback<PointerMoveEvent>(e => peek(this, e.position));
            RegisterCallback<PointerLeaveEvent>(_ => peek(this, null));
            RegisterCallback<NavigationSubmitEvent>(e => { enter(this); e.StopPropagation(); });
            Tell(null, false);
        }

        public PackThing? Thing { get; private set; }

        /// <summary>Shows a thing, or that there is nothing.</summary>
        public void Tell(PackThing? t, bool isChosen)
        {
            Thing = t;
            focusable = t != null;
            _icon.Show(t != null);
            EnableInClassList("pack-slot-bare", t == null);
            EnableInClassList("pack-slot-on", t != null && t.IsOn);
            EnableInClassList("pack-slot-gone", t != null && t.Count == 0);
            Choose(isChosen);
            _count.Say(t == null || t.Most <= 1 || t.Count == 0 ? "" : t.Count.ToString());
            _count.EnableInClassList("ember", t != null && t.IsFull);
            _key.Say(t == null || t.Belt < 0 ? "" : PackWords.KeyName(t.Belt));
            // How much of what can be carried is carried.
            bool hasLoad = t != null && t.Most > 1;
            _loadBox.Show(hasLoad);
            if (hasLoad) _load.style.width = Length.Percent(100f * t!.Count / t.Most);
            int edge = t?.Gear?.Edge ?? 0;
            _notches.Show(edge > 0);
            if (edge != _notches.childCount) { _notches.Clear(); for (int i = 0; i < edge; i++) _notches.Add(Ui.Box("pack-notch")); }
            if (t == null) return;
            _icon.Name = t.Icon;
            _icon.Tone = t.Gear?.Named != null ? Ui.Ember : Ui.Bone;
        }

        public void Choose(bool on) => EnableInClassList("pack-slot-chosen", on);
    }
}

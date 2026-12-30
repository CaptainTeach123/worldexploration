#nullable enable
using System;
using System.Collections.Generic;
using LongNight.Rules;
using LongNight.Session;
using UnityEngine;
using UnityEngine.UIElements;

namespace LongNight.Interface
{
    /// <summary>Something that can be done with a thing.</summary>
    internal readonly struct PackDeed
    {
        public PackDeed(string name, string text, Action act) { Name = name; Text = text; Act = act; }
        /// <summary>Stays the same while the words change, so that the focus finds its way back.</summary>
        public string Name { get; }
        public string Text { get; }
        public Action Act { get; }
        /// <summary>May be done with a single key. Giving away needs a button, because it cannot be taken back.</summary>
        public bool IsQuick => Name == "use" || Name == "hold" || Name == "wear";
    }

    /// <summary>The side of the page that tells about one thing: picture, name, history, what it does and what can be done with it.</summary>
    internal sealed class PackAbout : VisualElement
    {
        private readonly Icon _picture = new Icon("seal", 148);
        private readonly Label _kind = Ui.Text("", "pack-kind"), _name = Ui.Text("", "pack-name fell"), _tale = Ui.Text("", "pack-tale italic"), _room = Ui.Text("", "pack-room"), _alone = Ui.Text("", "pack-alone");
        private readonly VisualElement _head, _more = Ui.Box(""), _acts = Ui.Box("pack-acts");
        private readonly ScrollView _text;
        private readonly Action _back;

        /// <param name="back">Left of the buttons lies the thing that they belong to.</param>
        public PackAbout(Action back)
        {
            _back = back;
            _picture.style.width = _picture.style.height = Length.Percent(84);
            this.With("pack-about");
            pickingMode = PickingMode.Ignore;
            _text = Ui.Scroll(_tale, _more, _room).With("pack-about-text");
            this.Put(_head = Ui.Box("pack-about-head", Ui.Box("pack-picture", _picture), Ui.Box("pack-title", _kind, _name)), _text, _acts, _alone);
            _acts.RegisterCallback<NavigationMoveEvent>(e =>
            {
                if (e.direction != NavigationMoveEvent.Direction.Left) return;
                back();
                e.StopPropagation(); focusController?.IgnoreEvent(e);
            });
        }

        public bool HasFocus => focusController?.focusedElement is VisualElement v && _acts.Contains(v);
        public void FocusActs() => _acts.Q<Button>()?.Focus();

        /// <param name="hand">The weapon in the hand, to compare another one with.</param>
        /// <param name="alone">A quiet line under the buttons, or nothing.</param>
        public void Tell(PackThing? t, PackThing? hand, PageContext context, CallingId who, IReadOnlyList<PackDeed> deeds, string firstKey, string alone)
        {
            string? had = HasFocus ? (focusController?.focusedElement as VisualElement)?.name : null;
            _more.Clear(); _acts.Clear();
            _head.style.visibility = t == null ? Visibility.Hidden : Visibility.Visible;
            _alone.Say(alone);
            if (t == null) { _tale.Say("Your pack is empty. The road will fill it, and so will the shops round the square."); _room.Say(""); return; }
            _picture.Name = t.Icon;
            _picture.Tone = t.Gear?.Named != null ? Ui.Ember : Ui.Bone;
            _kind.Say(PackWords.Kind(t)); _name.Say(t.Gear?.Named ?? t.Name); _tale.Say(PackWords.Tale(t)); _room.Say(PackWords.Room(t));
            if (t.Gear != null) Special(t);
            if (t.Weapon is WeaponId weapon) Compare(t, Weapons.Get(weapon), hand);
            foreach (string line in PackWords.Effects(t, who, context.Pace)) _more.Add(Ui.Text(Words.WithKeys(line, context.KeyName), "pack-effect"));
            for (int i = 0; i < deeds.Count; i++)
            {
                PackDeed d = deeds[i];
                Button b = Ui.Word("", d.Act, "pack-act").Put(i == 0 && d.IsQuick && firstKey.Length > 0 ? Ui.Text(firstKey, "key craft-key") : null, Ui.Text(d.Text));
                b.name = "act-" + d.Name;
                _acts.Add(b);
            }
            if (had == null) return;
            // The button may have gone with the last of a thing.
            schedule.Execute(() => { Button? again = _acts.Q<Button>(had) ?? _acts.Q<Button>(); if (again != null) again.Focus(); else _back(); });
        }

        public void ToTop() => _text.verticalScroller.value = 0;

        /// <summary>What makes a piece more than its kind. Shown only when there is any of it.</summary>
        private void Special(PackThing t)
        {
            string edge = PackWords.Edge(t.Gear!.Edge);
            if (edge.Length > 0) _more.Add(Ui.Text(t.Gear.Named != null ? $"{t.Name}. {edge}." : edge + ".", "pack-edge"));
            foreach (GearQuality q in t.Gear.Qualities)
                _more.Add(Ui.Box("pack-quality", new Icon(q.Icon, 44) { Tone = Ui.Ember }, Ui.Box("pack-quality-text", Ui.Text(q.Name, "ember fell"), Ui.Text(q.Text, "wrap"))));
        }

        private void Compare(PackThing t, Weapon w, PackThing? hand)
        {
            bool isOther = hand != null && hand.Key != t.Key;
            int[] mine = Arsenal.Dots(w, t.Gear?.Harm ?? 1);
            int[]? other = isOther ? Arsenal.Dots(Weapons.Get(hand!.Weapon!.Value), hand.Gear?.Harm ?? 1) : null;
            VisualElement table = Ui.Box("pack-compare");
            if (isOther) table.Add(Ui.Box("pack-row pack-row-head", Ui.Text("", "pack-row-name"), Ui.Text("This", "pack-row-dots"), Ui.Text("In your hand", "pack-row-dots dim")));
            for (int i = 0; i < mine.Length; i++)
                table.Add(Ui.Box("pack-row", Ui.Text(Arsenal.Rows[i], "pack-row-name"), new Dots(mine[i], other == null ? 0 : mine[i] - other[i]), other == null ? null : new Dots(other[i], 0, true)));
            _more.Add(table);
        }

        /// <summary>One to five dots. Warm where this one is the better.</summary>
        private sealed class Dots : VisualElement
        {
            public Dots(int count, int better, bool isDim = false)
            {
                pickingMode = PickingMode.Ignore;
                this.With("pack-row-dots row");
                for (int i = 0; i < Arsenal.Most; i++) Add(Ui.Box("pack-dot" + (i < count ? isDim ? " pack-dot-dim" : better > 0 && i >= count - better ? " pack-dot-more" : " pack-dot-full" : "")));
            }
        }
    }
}

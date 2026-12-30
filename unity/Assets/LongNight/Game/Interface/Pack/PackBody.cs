#nullable enable
using System;
using System.Collections.Generic;
using LongNight.Rules;
using UnityEngine;
using UnityEngine.UIElements;

namespace LongNight.Interface
{
    /// <summary>Who carries the pack: the figure, how they are, and the trophies that they wear.</summary>
    internal sealed class PackBody : VisualElement
    {
        private static readonly Color Red = new Color32(176, 66, 50, 255), Olive = new Color32(143, 138, 76, 255), Oil = new Color32(230, 162, 87, 255), Green = new Color32(96, 154, 128, 255);

        private readonly VisualElement _figure = Ui.Box("pack-figure");
        private readonly Label _name = Ui.Text("", "pack-who fell"), _calling = Ui.Text("", "pack-calling italic"), _condition = Ui.Text("", "pack-condition");
        private readonly Vital _health = new Vital("heart", Red), _food = new Vital("belly", Olive), _oil = new Vital("lamp", Oil), _mana = new Vital("yarrow", Green);
        private readonly PackSlot[] _worn = new PackSlot[Trophies.MostWorn];
        private CallingId? _who;
        private AuraKind? _aura;
        private long _said = -1;

        /// <summary>A sign, a level and its number.</summary>
        private sealed class Vital : VisualElement
        {
            private readonly Gauge _gauge;
            private readonly Label _text = Ui.Text("", "pack-vital-text");
            private int _now = -1, _most = -1;

            public Vital(string icon, Color tone)
            {
                this.With("pack-vital");
                pickingMode = PickingMode.Ignore;
                _gauge = new Gauge(tone, 13);
                this.Put(new Icon(icon, 34), Ui.Box("pack-vital-gauge", _gauge), _text);
            }

            public void Tell(double now, double most, double owed = 0)
            {
                _gauge.Set((float)(now / most), (float)(owed / most), 0.15f);
                int n = (int)Math.Ceiling(Math.Max(0, Math.Min(now, most))), m = (int)most;
                if (n == _now && m == _most) return;
                _now = n; _most = m;
                _text.Say($"{n} of {m}");
            }
        }

        public PackBody(Action<PackSlot> choose, Action<PackSlot, Vector2?> peek, Action<PackSlot> act, Action<PackSlot> enter)
        {
            this.With("pack-body");
            pickingMode = PickingMode.Ignore;
            VisualElement worn = Ui.Box("row");
            for (int i = 0; i < _worn.Length; i++) worn.Add(_worn[i] = new PackSlot(choose, peek, act, enter, "pack-worn", 62));
            this.Put(_name, _calling, _figure, _health, _food, _oil, _mana, _condition, Ui.Text("Trophies worn", "pack-shelf-name fell"), worn);
        }

        /// <summary>Called several times a second. Nothing is laid out unless a number has changed.</summary>
        public void Tell(SnapshotMessage s)
        {
            SelfState self = s.Self;
            _health.Tell(self.Health, self.MaxHealth, self.Mending);
            _food.Tell(self.Food, Hunger.Max);
            _oil.Tell(self.Oil, Survival.LanternOilMax);
            _mana.Show(self.MaxMana > 0);
            if (self.MaxMana > 0) _mana.Tell(self.Mana, self.MaxMana);
            if (self.Body.Calling != _who)
            {
                _who = self.Body.Calling;
                Calling c = Callings.Get(_who.Value);
                string name = "";
                for (int i = 0; i < s.Party.Count; i++) if (s.Party[i].Id == self.Id) name = s.Party[i].Name;
                _name.Say(name.Length > 0 ? name : c.Name);
                _calling.Say($"{c.Name}. {c.Epithet}");
                _figure.style.backgroundImage = new StyleBackground(Resources.Load<Texture2D>("LongNight/Interface/Figures/" + _who.Value.Name()));
            }
            if (self.Aura != _aura)
            {
                _aura = self.Aura;
                _figure.style.unityBackgroundImageTintColor = _aura == AuraKind.Shadow ? new Color(0.2f, 0.16f, 0.3f) : Color.white;
            }
            long said = (self.Food < Hunger.Weak ? 1 : 0) + (_aura == AuraKind.Shadow ? 2 : 0) + (self.Sated > 90 ? (self.Sated / 30 + 90) * 4L : self.Sated * 4L) + (long)Math.Ceiling(self.Mending) * 100000;
            if (said == _said) return;
            _said = said;
            _condition.Say(PackWords.Condition(self));
        }

        public void Wear(PackSheet sheet, string? chosen)
        {
            IReadOnlyList<PackThing> all = sheet[Shelf.Worn];
            for (int i = 0; i < _worn.Length; i++)
            {
                PackThing? t = i < all.Count ? all[i] : null;
                _worn[i].Tell(t, t != null && t.Key == chosen);
            }
        }

        /// <summary>Gives the focus to a worn trophy, if that is what the key means.</summary>
        public bool Focus(string? key)
        {
            foreach (PackSlot s in _worn) if (s.Thing != null && s.Thing.Key == key) { s.Focus(); return true; }
            return false;
        }

        public void Choose(string? key) { foreach (PackSlot s in _worn) s.Choose(s.Thing != null && s.Thing.Key == key); }
    }
}

#nullable enable
using System;
using System.Collections.Generic;
using LongNight.Rules;
using LongNight.Session;
using UnityEngine;
using UnityEngine.UIElements;

namespace LongNight.Interface
{
    /// <summary>
    /// The pack: who carries it, everything that is in it, and what can be done with the thing that is chosen. The world
    /// goes on behind it. Slots are made once and told what to show, and only when something has changed.
    /// </summary>
    internal sealed class PackPage : Page
    {
        /// <summary>Below this width of the page the columns are set closer.</summary>
        private const float Narrow = 1900;
        /// <summary>Below this one the belt lies in two rows as well.</summary>
        private const float Tight = 1480;
        /// <summary>Seconds in which a double click on the belt is still one press, and in which the server has answered.</summary>
        private const float Twice = 0.5f, Answer = 2;

        private static string? s_chosen;
        private static PackOrder s_order;

        private readonly PageContext _context;
        private readonly Action<int> _journal;
        private readonly VisualElement _content, _belt;
        private readonly PackBody _body;
        private readonly PackAbout _about;
        private readonly ScrollView _scroll = Ui.Scroll().With("pack-shelves");
        private readonly ShelfView[] _shelves = new ShelfView[(int)Shelf.Trophies + 1];
        private readonly PackSlot[] _places = new PackSlot[Belt.Keys];
        private readonly Label _purse = Ui.Text("", "pack-purse strong"), _help = Ui.Text("", "pack-help"), _beltWord = Ui.Text("", "pack-belt-word");
        private readonly Button _sort;
        private readonly List<PackDeed> _deeds = new List<PackDeed>();
        private readonly Action<PackSlot> _choose, _act, _enter;
        private readonly Action<PackSlot, Vector2?> _peek;
        private PackSheet? _sheet;
        private SelfState? _self;
        private PackThing? _peeked;
        private Vector2? _pointer;
        private string? _why;
        private long _shown = -1;
        private int _columns = 7, _wornBefore;
        private float _placedAt = -9, _askedAt = -9;
        private bool _isNarrow, _isPlacing, _isFilling, _isTelling, _gamepad, _hasHelp;

        /// <summary>One shelf: its name and as many whole rows of slots as it needs.</summary>
        private sealed class ShelfView
        {
            public VisualElement Root = null!, Grid = null!;
            public Label Name = null!;
            public readonly List<PackSlot> Slots = new List<PackSlot>();
        }

        /// <param name="journal">Opens a leaf of the journal.</param>
        public PackPage(PageContext context, Action<int> journal) : base("Pack")
        {
            _context = context; _journal = journal;
            _choose = s => { if (s.Thing != null) Choose(s.Thing); };
            _act = _ => Act();
            _enter = _ => Enter();
            _peek = Peek;
            _sort = Ui.Word(PackSheet.NameOf(s_order), Sort, "word-small"); _sort.name = "sort";
            Head.Clear();
            Head.Put(Ui.Box("grow", Title, Leaves.Row(i => { if (i > 0) _journal(i); }, 0)), Ui.Box("pack-head", _sort, new Icon("coin", 40), _purse));

            _body = new PackBody(_choose, _peek, _act, _enter);
            for (int i = 0; i < _shelves.Length; i++)
            {
                var s = new ShelfView { Name = Ui.Text("", "pack-shelf-name fell"), Grid = Ui.Box("pack-grid") };
                s.Root = Ui.Box("pack-shelf", s.Name, s.Grid);
                _shelves[i] = s; _scroll.Add(s.Root);
            }
            _belt = Ui.Box("pack-belt");
            for (int i = 0; i < _places.Length; i++)
            {
                int place = i;
                // A place is pressed to be filled while something is being put there, and going along the belt chooses nothing
                // then. Otherwise it leads to what it holds. The place answers for itself, because the panel still names
                // the element before it as the one with the focus while this one is told.
                _places[i] = new PackSlot(s => { if (!_isPlacing) _choose(s); }, _peek, _ => { if (!_isPlacing && Time.unscaledTime - _placedAt > Twice) Act(); }, _ => { if (_isPlacing) PutOnBelt(place); else Enter(); }, "pack-place", 44);
                _places[i].RegisterCallback<ClickEvent>(_ => { if (_isPlacing) PutOnBelt(place); });
                _belt.Add(_places[i]);
            }
            _about = new PackAbout(FocusChosen, Do);
            _content = Ui.Box("pack-page", _body, Ui.Box("pack-middle", _scroll, _beltWord, _belt), Ui.Box("pack-right", _about, _help));
            _content.RegisterCallback<GeometryChangedEvent>(e => Fit(e.newRect.width));
            // Of the whole view, with room for its bar, or the bar would come and go with the number of columns.
            _scroll.RegisterCallback<GeometryChangedEvent>(e => Count(e.newRect.width - 8));
        }

        public override VisualElement Content => _content;
        public override void Focus() => _content.schedule.Execute(FocusChosen).ExecuteLater(30);
        public override void Turn(int step) => _journal(step > 0 ? 1 : Leaves.Names.Length - 1);

        // --- What it depends on ---

        public override void Refresh()
        {
            SnapshotMessage? s = _context.Snapshot();
            if (s == null) return;
            _self = s.Self;
            _body.Tell(s);
            long key = KeyOf(s.Self);
            int worn = WornOf(s.Self);
            if (worn != _wornBefore && Time.unscaledTime - _askedAt < Answer) { _askedAt = -9; Ui.Sound("ui_accept"); }
            _wornBefore = worn;
            if (key != _shown) { _shown = key; Fill(); }
            // A wound or an empty lantern makes something useful again.
            else if (PackDeeds.WhyNot(Shown, s.Self, _context.Pace) != _why) TellAbout();
        }

        /// <summary>A number that changes with everything that the page shows, but for the gauges, which look after themselves.</summary>
        private long KeyOf(SelfState self)
        {
            long key = _context.Belt.Version * 31 + (int)self.Body.Weapon + (self.Health > 0 ? 7 : 0) + (int)self.Body.Calling * 11;
            void Add(int n) => key = unchecked(key * 1000003 + n + 1);
            foreach (KeyValuePair<ItemId, int> i in self.Pack) Add((int)i.Key * 1000 + i.Value);
            for (int i = 0; i < self.Weapons.Count; i++) Add((int)self.Weapons[i]);
            for (int i = 0; i < self.Trophies.Count; i++) Add((int)self.Trophies[i].Id * 4 + self.Trophies[i].Degree);
            for (int i = 0; i < self.Worn.Count; i++) Add((int)self.Worn[i]);
            IReadOnlyList<PartyMember> near = _context.Near();
            for (int i = 0; i < near.Count; i++) Add(near[i].Id);
            return key & long.MaxValue;
        }

        private static int WornOf(SelfState self)
        {
            int key = 0;
            for (int i = 0; i < self.Worn.Count; i++) key = key * 100 + (int)self.Worn[i] + 1;
            return key;
        }

        // --- Laying it out ---

        private void Fit(float width)
        {
            _content.EnableInClassList("pack-tight", width < Tight);
            bool narrow = width < Narrow;
            if (narrow == _isNarrow) return;
            _isNarrow = narrow;
            _content.EnableInClassList("pack-narrow", narrow);
        }

        private void Count(float width)
        {
            int columns = Mathf.Max(2, Mathf.FloorToInt(width / (_isNarrow ? 136 : 150)));
            if (columns == _columns) return;
            _columns = columns;
            if (_self != null) Fill();
        }

        private void Fill()
        {
            SelfState self = _self!;
            VisualElement? had = _content.focusController?.focusedElement as VisualElement;
            _sheet = PackSheet.Of(self, _context.Belt, s_order, _sheet == null ? null : s_chosen);
            PackThing? chosen = _sheet.Find(s_chosen) ?? _sheet.First();
            s_chosen = chosen?.Key;
            _peeked = _peeked == null ? null : _sheet.Find(_peeked.Key);
            _purse.Say($"{self.Pack[ItemId.Coin]}");
            for (int i = 0; i < _shelves.Length; i++) FillShelf(_shelves[i], (Shelf)i, _sheet[(Shelf)i]);
            for (int i = 0; i < _places.Length; i++)
            {
                ItemId item = _context.Belt[i];
                PackThing t = _sheet.Find(PackSheet.KeyOf(item)) ?? new PackThing(PackSheet.KeyOf(item), PackSheet.ShelfOf(item), item.Name(), Items.Get(item).Name) { Item = item, Count = 0, Most = Items.Capacity(item, Callings.Get(self.Body.Calling)), Belt = i };
                _places[i].Tell(t, t.Key == s_chosen);
                // What is not carried has nothing to be done with it, but its place can be taken.
                _places[i].focusable = t.Count > 0 || _isPlacing;
            }
            _body.Wear(_sheet, s_chosen);
            TellAbout();
            // Things move up and down in a shelf, and the focus follows the thing and not the place.
            if (had is PackSlot slotted && !_isPlacing && slotted.Thing?.Key != s_chosen) { _isFilling = true; FocusChosen(); _isFilling = false; }
        }

        private void FillShelf(ShelfView view, Shelf shelf, IReadOnlyList<PackThing> things)
        {
            // Trophies and what a smith wants come later in the game. Until then nothing is said of them.
            bool shows = shelf != Shelf.Worn && (things.Count > 0 || shelf == Shelf.Arms || shelf == Shelf.Goods || (s_order == PackOrder.Kind && (shelf == Shelf.Night || shelf == Shelf.Food)));
            view.Root.Show(shows);
            if (!shows) return;
            view.Name.Say(PackSheet.NameOf(shelf, s_order));
            int wanted = Math.Max(1, (things.Count + _columns - 1) / _columns) * _columns;
            while (view.Slots.Count < wanted) { var slot = new PackSlot(_choose, _peek, _act, _enter); view.Slots.Add(slot); view.Grid.Add(slot); }
            for (int i = 0; i < view.Slots.Count; i++)
            {
                PackThing? t = i < things.Count ? things[i] : null;
                view.Slots[i].Show(i < wanted);
                view.Slots[i].Tell(t, t != null && t.Key == s_chosen);
            }
        }

        // --- Choosing ---

        private PackThing? Shown => _peeked ?? _sheet?.Find(s_chosen);

        private void Choose(PackThing t)
        {
            if (_isPlacing) Place(false);
            if (!_isFilling) Ui.Sound("ui_move");
            _peeked = null;
            if (t.Key == s_chosen) { TellSoon(); return; }
            bool hadGone = _sheet?.Find(s_chosen)?.Count == 0;
            s_chosen = t.Key;
            // What was used up goes from the page as soon as something else is chosen.
            if (hadGone) { _content.schedule.Execute(Fill); return; }
            foreach (ShelfView v in _shelves) foreach (PackSlot s in v.Slots) s.Choose(s.Thing != null && s.Thing.Key == s_chosen);
            foreach (PackSlot s in _places) s.Choose(s.Thing != null && s.Thing.Key == s_chosen);
            _body.Choose(s_chosen);
            TellSoon();
            _about.ToTop();
        }

        /// <summary>
        /// Shows what the pointer moves over without choosing it. Only a mouse that has really moved does so, and not one
        /// that lies still while the shelves slide beneath it, or E would use something that nobody pointed at.
        /// </summary>
        private void Peek(PackSlot slot, Vector2? at)
        {
            if (at is Vector2 now)
            {
                bool hasMoved = _pointer != null && _pointer != now;
                _pointer = now;
                if (!hasMoved) return;
            }
            PackThing? t = at == null ? null : slot.Thing;
            if (t == _peeked) return;
            _peeked = t;
            TellAbout();
        }

        /// <summary>From a thing to its buttons, whatever the pointer lies on.</summary>
        private void Enter()
        {
            if (_peeked != null) { _peeked = null; TellAbout(); }
            if (!_about.FocusActs()) Ui.Sound("refuse");
        }

        private void FocusChosen()
        {
            foreach (ShelfView v in _shelves) foreach (PackSlot s in v.Slots) if (s.Thing != null && s.Thing.Key == s_chosen) { s.Focus(); return; }
            if (!_body.Focus(s_chosen)) _sort.Focus();
        }

        /// <summary>
        /// While an element is told that it gets the focus, a button on the right may still have it, and would ask for it
        /// back. A moment later that is settled.
        /// </summary>
        private void TellSoon()
        {
            if (_isTelling) return;
            _isTelling = true;
            _content.schedule.Execute(() => { _isTelling = false; TellAbout(); });
        }

        private void TellAbout()
        {
            if (_self == null || _sheet == null) return;
            PackThing? t = Shown;
            string alone = Deeds(t);
            _why = PackDeeds.WhyNot(t, _self, _context.Pace);
            _about.Tell(t, _sheet.InHand(), _context, _self.Body.Calling, _deeds, _context.KeyName(_gamepad ? PlayAction.BeltUse : PlayAction.Interact), alone, _self.Worn, _peeked != null && _peeked.Key != s_chosen);
        }

        // --- Doing ---

        /// <summary>Lists what can be done with a thing, and says why nothing can.</summary>
        private string Deeds(PackThing? t) => PackDeeds.List(t, _self!, _context.Near(), _context.Snapshot()?.Party.Count > 1, _context.Pace, _deeds);

        /// <summary>The first thing that can be done with what is shown.</summary>
        public void Act()
        {
            if (_isPlacing || _self == null) return;
            // The right side may still show what was chosen a moment ago.
            Deeds(Shown);
            if (_deeds.Count == 0 || !_deeds[0].IsQuick || !_deeds[0].IsReady) { Ui.Sound("refuse"); return; }
            Ui.Sound(_deeds[0].IsAsked ? "ui_move" : "ui_accept");
            Do(_deeds[0]);
        }

        private void Do(PackDeed deed)
        {
            if (!(Shown is PackThing t)) return;
            s_chosen = t.Key;
            switch (deed.Name)
            {
                case "use": _context.Use(t.Item!.Value); break;
                case "hold": _context.Ask(new EquipMessage(t.Weapon!.Value)); break;
                case "wear": _askedAt = Time.unscaledTime; _context.Ask(new WearMessage(Words.Wear(_self!.Worn, t.Trophy!.Value))); break;
                case "belt": Place(true); break;
                default: _context.Ask(new GiveMessage(deed.To, t.Item!.Value)); break;
            }
        }

        public void PutOnBelt(int place)
        {
            PackThing? t = _isPlacing ? _sheet?.Find(s_chosen) : Shown;
            if (t?.Item is ItemId item && Belt.CanUse(item))
            {
                Ui.Sound("ui_accept");
                _context.Belt.Put(item, place);
                s_chosen = t.Key;
            }
            else Ui.Sound("refuse");
            Place(false);
            Refresh();
            FocusChosen();
        }

        /// <summary>Begins or ends the choosing of a place on the belt.</summary>
        private void Place(bool on)
        {
            if (_isPlacing && !on) _placedAt = Time.unscaledTime;
            _isPlacing = on;
            _belt.EnableInClassList("pack-belt-open", on);
            PackThing? t = _sheet?.Find(s_chosen);
            for (int i = 0; i < _places.Length; i++) _places[i].focusable = on || _places[i].Thing?.Count > 0;
            SayBelt();
            if (on) _places[Math.Max(0, t?.Belt ?? 0)].Focus();
        }

        private void Sort()
        {
            s_order = (PackOrder)(((int)s_order + 1) % 3);
            _sort.text = PackSheet.NameOf(s_order);
            _shown = -1;
            Refresh();
        }

        // --- Words ---

        public void SetGamepad(bool gamepad)
        {
            if (gamepad == _gamepad && _hasHelp) return;
            _gamepad = gamepad; _hasHelp = true;
            _help.Say(Words.WithKeys(PackWords.Help(gamepad), _context.KeyName));
            SayBelt();
            TellAbout();
        }

        private void SayBelt() => _beltWord.Say(_isPlacing ? "Where on the belt shall it go? What is there now changes places with it." : "On the belt");
    }
}

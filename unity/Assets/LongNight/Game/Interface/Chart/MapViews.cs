#nullable enable
using System.Collections.Generic;
using LongNight.Rules;
using LongNight.Session;
using UnityEngine;
using UnityEngine.UIElements;

namespace LongNight.Interface
{
    public enum SmallMapSize { None, Usual, Large }

    /// <summary>What is seen of the way while playing: the small map in the corner, and a quiet mark on the ground ahead.</summary>
    public sealed class MapViews
    {
        /// <summary>Points of the interface for each metre on the small map, in the city and in the country.</summary>
        private const double InCity = 2.5, InCountry = 1.55;

        private readonly ChartView _chart = new ChartView(true);
        private readonly Label _name = Ui.Text("", "map-goal"), _hindrance = Ui.Text("", "map-hindrance italic"), _north = Ui.Text("N", "chart-north strong"), _aheadText = Ui.Text("", "ahead-text");
        private readonly VisualElement _corner, _ahead, _aheadFlat, _aheadSign = new Chevron();
        private readonly ChartSignsOf _signs;
        private ChartContext? _context;
        private double _scale = InCity;
        private int _shownPaces = -1, _shownGate;
        private Goal? _shownGoal;
        private string _words = "";
        private bool _shownAbed;
        private SmallMapSize _size = SmallMapSize.Usual;
        private float _nextWords;

        internal MapViews(VisualElement parent)
        {
            // The letter stands outside the rim, because in the city the goal is so often north as well.
            _corner = Ui.Box("small-map", _hindrance, _name, Ui.Box("small-map-ring", _chart, _north));
            _north.usageHints = UsageHints.DynamicTransform;
            _aheadFlat = Ui.Box("ahead-flat", _aheadSign);
            _aheadSign.usageHints = _aheadFlat.usageHints = UsageHints.DynamicTransform;
            _ahead = Ui.Box("ahead fades gone", _aheadFlat, _aheadText);
            _ahead.usageHints = UsageHints.DynamicTransform;
            // Beneath everything else that is shown in play.
            parent.Insert(0, _ahead); parent.Insert(1, _corner);
            _signs = new ChartSignsOf(_chart, false);
            _corner.Show(false);
        }

        /// <summary>Null when no world is open.</summary>
        public ChartContext? Context { get => _context; set { _context = value; _chart.Context = value; _signs.Clear(); _shownGoal = null; _shownPaces = -1; _corner.Show(value != null && _size != SmallMapSize.None); if (value == null) _ahead.Fade(false); } }

        public SmallMapSize Size
        {
            get => _size;
            set
            {
                if (_size == value) return;
                _size = value;
                _corner.EnableInClassList("small-map-large", value == SmallMapSize.Large);
                _corner.Show(_context != null && value != SmallMapSize.None);
                _shownPaces = -1;
                _chart.Forget();
            }
        }

        /// <summary>Once a frame, after the context has been brought up to date.</summary>
        public void Step(float dt)
        {
            if (_context == null) return;
            if ((_nextWords -= dt) <= 0) { _nextWords = 0.2f; Say(); }
            if (_size == SmallMapSize.None) return;
            double wanted = _context.IsInside ? InCity : InCountry;
            if (_size == SmallMapSize.Large) wanted *= 1.15;
            _scale = System.Math.Abs(wanted - _scale) < 0.005 ? wanted : _scale + (wanted - _scale) * (1 - System.Math.Exp(-dt * 2.5));
            double turn = ChartLens.TurnFor(_context.ViewYaw);
            _signs.Step(_context);
            bool turned = turn != _chart.Lens.Turn;
            _chart.Look(new ChartLens(_context.X, _context.Z, _scale, turn));
            if (turned || float.IsNaN(_northAt)) TurnNeedle((float)turn);
        }
        private float _northAt = float.NaN;

        private void TurnNeedle(float turn)
        {
            if (_chart.Width <= 0) return;
            _northAt = turn;
            float a = turn * Mathf.Deg2Rad, r = _chart.Width / 2 + 15;
            _north.style.translate = new Translate(_chart.Width / 2 + Mathf.Sin(a) * r, _chart.Height / 2 - Mathf.Cos(a) * r);
        }

        /// <summary>Words are only made when they would say something else.</summary>
        private void Say()
        {
            Goal? goal = _context!.Guide.Goal;
            // Whoever likes to be lost is not told how far it is either.
            int paces = _context.Guide.Route == null || !_context.ShowsWay ? 0 : ChartWords.Paces(_context.Guide.Route.Left);
            if (ReferenceEquals(goal, _shownGoal) && paces == _shownPaces && _shownGate == _context.GateMinutes && _shownAbed == _context.IsAbed) return;
            _shownGoal = goal; _shownPaces = paces; _shownGate = _context.GateMinutes; _shownAbed = _context.IsAbed;
            _words = goal == null ? "" : paces > 0 ? $"{goal.Name}, {ChartWords.Distance(paces)}" : goal.Name;
            _name.Say(_words); _hindrance.Say(_context.Hindrance); 
            // Without the small map nothing else would say why the gate does not open.
            _aheadText.Say(_size == SmallMapSize.None && _context.Hindrance.Length > 0 ? _words + "\n" + _context.Hindrance : _words);
        }

        /// <summary>The mark on the ground.</summary>
        /// <param name="at">On the screen, from 0 to 1, with 0 at the bottom. Null when there is none.</param>
        /// <param name="turn">Degrees from up on the screen, clockwise, as the ground lies.</param>
        /// <param name="speaks">Whether the name of the goal stands beside it.</param>
        public void Ahead(Vector2? at, float turn, bool speaks)
        {
            _ahead.Fade(at != null);
            if (at == null) return;
            VisualElement layer = _ahead.parent;
            _ahead.style.translate = new Translate(at.Value.x * layer.layout.width, (1 - at.Value.y) * layer.layout.height);
            if (Mathf.Abs(turn - _aheadTurn) > 0.3f) { _aheadTurn = turn; _aheadSign.style.rotate = new Rotate(Angle.Degrees(turn)); }
            if (speaks == _speaks) return;
            _speaks = speaks;
            _aheadText.EnableInClassList("gone", !speaks);
        }
        private float _aheadTurn = float.NaN;
        private bool _speaks = true;

        /// <summary>Two dabs and a point, as if drawn on the paving with chalk. It is laid flat by the element around it.</summary>
        private sealed class Chevron : VisualElement
        {
            public Chevron() { this.With("ahead-sign"); pickingMode = PickingMode.Ignore; generateVisualContent += Draw; }

            private static void Draw(MeshGenerationContext context)
            {
                Painter2D p = context.painter2D;
                p.lineCap = LineCap.Round; p.lineJoin = LineJoin.Round;
                foreach ((Color tone, float width) in new[] { (new Color(0.05f, 0.03f, 0.02f, 0.5f), 11f), (new Color(0.96f, 0.82f, 0.56f, 0.92f), 5.5f) })
                {
                    p.strokeColor = tone; p.lineWidth = width;
                    p.BeginPath(); p.MoveTo(new Vector2(16, 34)); p.LineTo(new Vector2(36, 12)); p.LineTo(new Vector2(56, 34)); p.Stroke();
                    p.BeginPath(); p.MoveTo(new Vector2(36, 46)); p.LineTo(new Vector2(36, 48)); p.Stroke();
                    p.BeginPath(); p.MoveTo(new Vector2(36, 62)); p.LineTo(new Vector2(36, 63)); p.Stroke();
                }
            }
        }
    }

    /// <summary>The signs that both maps carry: great houses, landmarks that are known, the goal, and companions.</summary>
    internal sealed class ChartSignsOf
    {
        private readonly ChartView _chart;
        private readonly bool _isPage;
        private readonly List<(ChartView.Mark Mark, Goal Goal)> _fixed = new List<(ChartView.Mark, Goal)>();
        private readonly List<(ChartView.Mark Mark, Goal Goal)> _places = new List<(ChartView.Mark, Goal)>();
        private readonly List<(ChartView.Mark Mark, Label Name)> _mates = new List<(ChartView.Mark, Label)>();
        private readonly List<(ChartView.Mark Mark, Label Name, ChartDepth.Title Title)> _depths = new List<(ChartView.Mark, Label, ChartDepth.Title)>();
        private ChartView.Mark? _goal;
        private Label? _goalName;
        private Goal? _goalShown;
        private int _knownShown = -1;

        public ChartSignsOf(ChartView chart, bool isPage) { _chart = chart; _isPage = isPage; }

        public void Clear()
        {
            foreach ((ChartView.Mark m, _) in _fixed) _chart.Remove(m);
            foreach ((ChartView.Mark m, _) in _places) _chart.Remove(m);
            foreach ((ChartView.Mark m, _) in _mates) _chart.Remove(m);
            foreach ((ChartView.Mark m, _, _) in _depths) _chart.Remove(m);
            if (_goal != null) _chart.Remove(_goal);
            _fixed.Clear(); _places.Clear(); _mates.Clear(); _depths.Clear(); _goal = null; _goalShown = null; _knownShown = -1;
        }

        private static VisualElement Sign(string icon, float size, string name)
        {
            VisualElement e = Ui.Box("chart-place", new Icon(icon, size) { Tone = ChartView.Ink });
            if (name.Length > 0) e.Add(Ui.Text(name, "chart-name fell"));
            return e;
        }

        private void Begin(ChartContext c)
        {
            if (_isPage)
            {
                foreach (ChartDepth.Title t in ChartDepth.Titles())
                {
                    Label name = Ui.Text(t.Text, "chart-depth fell");
                    _depths.Add((_chart.Put(Ui.Box("chart-place", name), false), name, t));
                }
            }
            Goals goals = c.Guide.Goals;
            foreach (Goal g in goals.Houses) Fix(g, ChartSigns.PlaceOf(g));
            Fix(goals.WayOut, new GroundPoint(Gravehaven.GateX, Gravehaven.GateZ + 1));
            foreach (Goal g in goals.Places)
            {
                bool isSmall = g.Sign == "fire";
                ChartView.Mark m = _chart.Put(Sign(g.Sign, _isPage ? isSmall ? 24 : 38 : isSmall ? 18 : 26, _isPage && !isSmall ? g.Name : ""), false);
                m.X = g.At.X; m.Z = g.At.Z; m.IsHidden = true;
                _places.Add((m, g));
            }
            VisualElement sign = Ui.Box("chart-goal", new GoalSign());
            if (_isPage) { _goalName = Ui.Text("", "chart-name chart-goal-name fell"); sign.Add(_goalName); }
            _goal = _chart.Put(sign, true);

            void Fix(Goal g, GroundPoint at)
            {
                ChartView.Mark m = _chart.Put(Sign(g.Sign, _isPage ? 36 : 25, _isPage ? ChartSigns.NameOf(g) : ""), false);
                m.X = at.X; m.Z = at.Z;
                _fixed.Add((m, g));
            }
        }

        private static bool IsAt(Goal? goal, Goal place) => goal != null && goal.At.DistanceTo(place.At) < 4;

        /// <summary>
        /// Hides each name that would lie across another at this size. Pushing the sheet changes nothing about it, so it is
        /// only asked when the sheet is turned or enlarged, or when a name comes or goes.
        /// </summary>
        private void SortNames(ChartContext c)
        {
            ChartLens lens = _chart.Lens;
            if (!_isPage || lens.Scale <= 0 || (!_namesChanged && lens.Scale == _namesScale && lens.Turn == _namesTurn)) return;
            _namesChanged = false; _namesScale = lens.Scale; _namesTurn = lens.Turn;
            _names.Clear();
            if (_goal != null && !_goal.IsHidden && _goalName != null) Try(_goal, _goalName, -52, false);
            for (int i = _fixed.Count - 1; i >= 0; i--) Try(_fixed[i].Mark, _fixed[i].Mark.Root.Q<Label>(), 15, true);
            foreach ((ChartView.Mark m, _) in _places) Try(m, m.Root.Q<Label>(), 15, true);
            foreach ((ChartView.Mark m, Label name, ChartDepth.Title t) in _depths) Along(m, name, t);

            // Whatever has a place on the ground goes first. These can be read further along as well.
            void Along(ChartView.Mark m, Label name, ChartDepth.Title t)
            {
                Vector2 size = name.MeasureTextSize(name.text, 0, VisualElement.MeasureMode.Undefined, 0, VisualElement.MeasureMode.Undefined);
                if (float.IsNaN(size.x) || size.x < 1) { _namesChanged = true; return; }
                bool fits = false;
                for (int i = 0; i < ChartDepth.Tries && !fits; i++)
                {
                    GroundPoint at = ChartDepth.PlaceOf(t, i, lens.Scale, lens.Turn, out double degrees);
                    lens.ToPoints(at.X, at.Z, out float right, out float down);
                    if (!(fits = _names.TryPutAslant(right, down, size.x, size.y, degrees))) continue;
                    m.X = at.X; m.Z = at.Z;
                    name.style.rotate = new Rotate(Angle.Degrees((float)degrees));
                }
                name.style.visibility = fits ? StyleKeyword.Null : Visibility.Hidden;
            }

            void Try(ChartView.Mark m, Label? name, float top, bool mayHide)
            {
                if (name == null || m.IsHidden) return;
                Vector2 size = name.MeasureTextSize(name.text, 340, VisualElement.MeasureMode.AtMost, 0, VisualElement.MeasureMode.Undefined);
                // Before the first layout nothing has a size.
                if (float.IsNaN(size.x) || size.x < 1) { _namesChanged = true; return; }
                lens.ToPoints(m.X, m.Z, out float right, out float down);
                bool fits = _names.TryPut(right, down + top, size.x, size.y);
                if (mayHide) name.style.visibility = fits ? StyleKeyword.Null : Visibility.Hidden;
            }
        }
        private readonly ChartNames _names = new ChartNames();
        private bool _namesChanged = true;
        private double _namesScale, _namesTurn;

        public void Step(ChartContext c)
        {
            if (_goal == null) Begin(c);
            Goal? goal = c.Guide.Goal;
            if (_knownShown != c.Known.Version || !ReferenceEquals(goal, _goalShown))
            {
                _knownShown = c.Known.Version; _namesChanged = true;
                // Where the goal is, its own mark and name are enough.
                foreach ((ChartView.Mark m, Goal g) in _places) m.IsHidden = !c.Known.Knows(g.At.X, g.At.Z) || IsAt(goal, g);
                foreach ((ChartView.Mark m, Goal g) in _fixed) m.IsHidden = g.Kind == GoalKind.WayOut && IsAt(goal, g);
            }
            _goal!.IsHidden = goal == null;
            if (goal != null && !ReferenceEquals(goal, _goalShown)) { _goal.X = goal.At.X; _goal.Z = goal.At.Z; _goalName?.Say(goal.Name); }
            _goalShown = goal;
            // At the upper edge its name stands below it.
            _goalName?.EnableInClassList("chart-goal-name-low", _goal.Down < 90 - _chart.Height / 2);
            for (int i = 0; i < c.Mates.Count; i++)
            {
                if (i == _mates.Count)
                {
                    Label name = Ui.Text("", "chart-name strong");
                    VisualElement sign = Ui.Box("chart-mate", new Dab());
                    if (_isPage) sign.Add(name);
                    _mates.Add((_chart.Put(sign, true), name));
                }
                (ChartView.Mark m, Label l) = _mates[i];
                m.IsHidden = false; m.X = c.Mates[i].x; m.Z = c.Mates[i].z;
                m.Root.EnableInClassList("chart-mate-down", c.Mates[i].down);
                l.Say(c.Mates[i].name);
            }
            for (int i = c.Mates.Count; i < _mates.Count; i++) _mates[i].Mark.IsHidden = true;
            SortNames(c);
        }

        /// <summary>A ring and a cross in red, as a clerk would mark a place.</summary>
        private sealed class GoalSign : VisualElement
        {
            public GoalSign() { this.With("chart-goal-sign"); pickingMode = PickingMode.Ignore; generateVisualContent += Draw; }

            private static void Draw(MeshGenerationContext context)
            {
                Painter2D p = context.painter2D;
                p.lineCap = LineCap.Round;
                foreach ((Color tone, float width) in new[] { (new Color(0.9f, 0.8f, 0.6f, 0.75f), 8f), (ChartView.Red, 4f) })
                {
                    p.strokeColor = tone; p.lineWidth = width;
                    p.BeginPath(); p.Arc(new Vector2(20, 20), 13, Angle.Degrees(20), Angle.Degrees(372)); p.Stroke();
                    p.BeginPath(); p.MoveTo(new Vector2(15, 15)); p.LineTo(new Vector2(25, 25)); p.MoveTo(new Vector2(25, 15)); p.LineTo(new Vector2(15, 25)); p.Stroke();
                }
            }
        }

        private sealed class Dab : VisualElement
        {
            public Dab() { this.With("chart-dab"); pickingMode = PickingMode.Ignore; }
        }
    }
}

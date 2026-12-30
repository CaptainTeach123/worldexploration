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
    /// The whole map. The world goes on behind it. It opens turned as the view is turned, because it is read in order to
    /// walk: what is up on the map is up on the screen, and a needle shows north. At the start of the game north lies at the
    /// lower left, and a map with north up would have to be turned in the head by 135 degrees at every corner.
    /// </summary>
    internal sealed class MapPage : Page
    {
        private const double Nearest = 9, Furthest = 0.17;

        private readonly ChartContext _context;
        private readonly Func<PlayAction, string> _keyName;
        private readonly ChartView _chart = new ChartView(false);
        private readonly ChartSignsOf _signs;
        private readonly VisualElement _content, _reticle, _needle;
        private readonly Label _needleNorth = Ui.Text("N", "chart-needle-north fell");
        private readonly Label _goal = Ui.Text("", "map-page-goal fell"), _hindrance = Ui.Text("", "epithet"), _help = Ui.Text("", "map-help dim");
        private readonly ScrollView _list = Ui.Scroll().With("map-list");
        private readonly Button _north;
        private double _x, _z, _scale;
        private bool _isPlaced, _isGamepad, _usesReticle;
        private Vector2 _held, _pressedAt;
        private int _holding = -1;
        private float _pushed;
        private string _listed = "";

        public MapPage(ChartContext context, Func<PlayAction, string> keyName) : base("Map")
        {
            _context = context; _keyName = keyName;
            _x = context.X; _z = context.Z;
            _chart.Context = context;
            _signs = new ChartSignsOf(_chart, true);
            _reticle = Ui.Box("chart-reticle"); _reticle.style.visibility = Visibility.Hidden;
            _needle = new Needle();
            _chart.Add(Ui.Box("chart-needle", _needle, _needleNorth)); _chart.Add(_reticle);
            _chart.focusable = true; _chart.pickingMode = PickingMode.Position; _chart.name = "chart";
            _north = Ui.Word("", TurnSheet, "word-small"); _north.name = "north";
            Button here = Ui.Word("Where am I?", () => { _x = _context.X; _z = _context.Z; _scale = Math.Max(_scale, 3.2); _chart.Focus(); }, "word-small"); here.name = "here";
            _content = Ui.Box("map-page", _chart, Ui.Box("map-side", _goal, _hindrance, _list, Ui.Box("row map-side-foot", _north, here)));
            Head.Add(_help);
            Listen();
            SayNorth();
        }

        public override VisualElement Content => _content;
        public override void Focus() => _chart.schedule.Execute(() => _chart.Focus()).ExecuteLater(30);

        /// <summary>The shoulder buttons go through the places of the list and back to the sheet.</summary>
        public override void Turn(int step)
        {
            var all = new List<VisualElement> { _chart };
            _content.Query<Button>().ForEach(b => { if (b.enabledInHierarchy) all.Add(b); });
            int at = Math.Max(0, all.IndexOf((_chart.focusController?.focusedElement as VisualElement)!));
            all[(at + step + all.Count) % all.Count].Focus();
        }

        private bool HasFocus => _chart.focusController?.focusedElement == _chart;

        // --- Moving about ---

        private void Listen()
        {
            _chart.RegisterCallback<PointerDownEvent>(e =>
            {
                if (e.button > 1 || _holding >= 0) return;
                _holding = e.pointerId; _held = _pressedAt = e.localPosition; _pushed = 0;
                _chart.CapturePointer(e.pointerId); _chart.Focus();
                UseReticle(false);
                e.StopPropagation();
            });
            _chart.RegisterCallback<PointerMoveEvent>(e =>
            {
                if (e.pointerId != _holding) return;
                Vector2 by = (Vector2)e.localPosition - _held;
                _held = e.localPosition; _pushed += by.magnitude;
                if (_pushed > 6) Push(by.x, by.y);
            });
            _chart.RegisterCallback<PointerUpEvent>(e =>
            {
                if (e.pointerId != _holding) return;
                _holding = -1; _chart.ReleasePointer(e.pointerId);
                if (_pushed <= 6) SetMark(_pressedAt.x - _chart.Width / 2, _pressedAt.y - _chart.Height / 2);
            });
            _chart.RegisterCallback<PointerCaptureOutEvent>(_ => _holding = -1);
            _chart.RegisterCallback<WheelEvent>(e =>
            {
                Vector2 at = e.localMousePosition;
                Zoom(Math.Exp(-Mathf.Clamp(e.delta.y, -6, 6) * 0.06), at.x - _chart.Width / 2, at.y - _chart.Height / 2);
                e.StopPropagation();
            });
            // While the sheet has the focus, the keys and the stick push it and do not run off to a button.
            _chart.RegisterCallback<NavigationMoveEvent>(e =>
            {
                if (e.direction == NavigationMoveEvent.Direction.Next || e.direction == NavigationMoveEvent.Direction.Previous) return;
                e.StopPropagation(); _chart.focusController?.IgnoreEvent(e);
            });
            _chart.RegisterCallback<NavigationSubmitEvent>(e => { if (_usesReticle) SetMark(0, 0); e.StopPropagation(); });
        }

        /// <summary>Called in every frame while the page is open.</summary>
        /// <param name="by">Right and up push, forward comes nearer.</param>
        public void Steer(Vector3 by, bool gamepad, float dt)
        {
            Move(by, gamepad, dt);
            Draw();
        }

        private void Move(Vector3 by, bool gamepad, float dt)
        {
            if (gamepad != _isGamepad || _help.text.Length == 0) { _isGamepad = gamepad; SayHelp(); }
            if (gamepad && !_usesReticle && HasFocus) UseReticle(true);
            if (!HasFocus) return;
            if (Mathf.Abs(by.x) + Mathf.Abs(by.y) > 0.05f) { UseReticle(true); Push(-by.x * 900 * dt, by.y * 900 * dt); }
            if (Mathf.Abs(by.z) > 0.1f) Zoom(Math.Exp(by.z * dt * 1.9), 0, 0);
        }

        private void UseReticle(bool on) { if (_usesReticle == on) return; _usesReticle = on; _reticle.style.visibility = on ? Visibility.Visible : Visibility.Hidden; }

        private ChartLens Lens => new ChartLens(_x, _z, _scale, _context.IsNorthUp ? 0 : ChartLens.TurnFor(_context.ViewYaw));

        private void Push(double right, double down) => Take(Lens.Pushed(right, down));
        private void Zoom(double by, double right, double down) => Take(Lens.Zoomed(GameMath.Clamp(_scale * by, Furthest, Nearest), right, down));

        private void Take(ChartLens l)
        {
            _scale = l.Scale;
            _x = GameMath.Clamp(l.X, -560, 560); _z = GameMath.Clamp(l.Z, -4960, 200);
        }

        private void TurnSheet() { _context.IsNorthUp = !_context.IsNorthUp; SayNorth(); _chart.Focus(); }
        private void SayNorth() => _north.text = _context.IsNorthUp ? "Turn with the view" : "North up";

        /// <summary>Sets the goal where the player points: on a sign if there is one, or else on the bare ground.</summary>
        private void SetMark(double right, double down)
        {
            ChartLens lens = Lens;
            Goal? best = null;
            double least = 30;
            Goals goals = _context.Guide.Goals;
            foreach (Goal g in goals.Houses) Try(g);
            Try(goals.WayOut);
            foreach (Goal g in goals.Places) if (_context.Known.Knows(g.At.X, g.At.Z)) Try(g);
            Ui.Sound("ui_accept");
            if (best != null) _context.Guide.Choose(best); else _context.Guide.ChoosePlace(lens.ToPlace(right, down));

            void Try(Goal g)
            {
                GroundPoint at = ChartSignsOf.SignAt(g);
                lens.ToPoints(at.X, at.Z, out float x, out float y);
                double d = Math.Sqrt((x - right) * (x - right) + (y - down) * (y - down));
                if (d < least) { least = d; best = g; }
            }
        }

        private void Draw()
        {
            if (_chart.Width <= 0) return;
            // The whole of the city fits when it opens.
            if (!_isPlaced) { _isPlaced = true; _scale = _context.IsInside ? _chart.Height / 276 : 1.9; if (_context.IsInside) _x = _z = 0; }
            _signs.Step(_context);
            ChartLens lens = Lens;
            _chart.Look(lens);
            if (lens.Turn == _needleTurn) return;
            _needleTurn = lens.Turn;
            float a = (float)(lens.Turn * Math.PI / 180);
            _needle.style.rotate = new Rotate(Angle.Degrees((float)lens.Turn));
            _needleNorth.style.translate = new Translate(60 + Mathf.Sin(a) * 58, 60 - Mathf.Cos(a) * 58);
        }
        private double _needleTurn = double.NaN;

        // --- The list beside it ---

        private void SayHelp()
        {
            string back = _keyName(PlayAction.Map);
            _help.Say(_isGamepad ? "Left stick moves, right stick zooms, A marks a place, LB and RB go through the list" : $"Drag or {_keyName(PlayAction.Forward)} {_keyName(PlayAction.Left)} {_keyName(PlayAction.Back)} {_keyName(PlayAction.Right)} move, the wheel zooms, a click sets your goal, {back} closes");
        }

        public override void Refresh()
        {
            Guide guide = _context.Guide;
            Goal? goal = guide.Goal;
            _goal.Say(goal == null ? "No goal" : guide.Route == null ? goal.Name : $"{goal.Name}, {ChartWords.Distance(ChartWords.Paces(guide.Route.Left))}");
            _hindrance.Say(goal == null ? "You go where you please." : _context.Hindrance);
            _hindrance.Show(_hindrance.text.Length > 0);
            string key = $"{goal?.Id}/{goal?.Kind}/{guide.Errand?.Name}/{_context.Known.Version}/{_context.IsInside}/{_context.GateMinutes == 0}";
            if (_context.Town != null) foreach (ShopId? shop in guide.Goals.Shops) key += shop is ShopId s && _context.Town.Shops[(int)s] ? "o" : "x";
            if (key == _listed) return;
            _listed = key;
            string? had = (_chart.focusController?.focusedElement as VisualElement)?.name;
            List();
            if (!string.IsNullOrEmpty(had) && _list.Q(had) is VisualElement again) again.Focus();
        }

        private void List()
        {
            Guide guide = _context.Guide;
            _list.Clear();
            if (guide.Errand is Goal errand) Add(errand, "scroll", errand.Name, _context.QuestTitle, null, guide.Chosen == null && !guide.Wanders);
            Goal gate = guide.Goals.WayOut;
            Add(gate, gate.Sign, _context.IsInside ? "Way out" : "Way back to the city", "By the north gate", gate);
            for (int i = 0; i < guide.Goals.Houses.Count; i++)
            {
                Goal g = guide.Goals.Houses[i];
                string blurb = guide.Goals.Shops[i] is ShopId shop && _context.Town != null ? _context.Town.Shops[(int)shop] ? "Open" : "Shut at this hour" : "";
                Add(g, g.Sign, g.Name, blurb, g);
            }
            // The old campsites all have the same name. They can be chosen on the sheet.
            foreach (Goal g in guide.Goals.Places) if (g.Sign != "fire" && _context.Known.Knows(g.At.X, g.At.Z)) Add(g, g.Sign, g.Name, "", g);
            if (guide.Chosen?.Kind == GoalKind.Own) Add(guide.Chosen, "mark", guide.Chosen.Name, "Where you pointed", guide.Chosen);
            Button none = Ui.Line("compass", "No goal", "For those who like to be lost", "", () => { guide.Wander(); _chart.Focus(); }, guide.Goal == null ? "map-chosen" : "");
            none.name = "goal-none";
            _list.Add(none);

            void Add(Goal g, string sign, string name, string blurb, Goal? choice, bool? isChosen = null)
            {
                bool chosen = isChosen ?? ReferenceEquals(guide.Chosen, choice);
                Button b = Ui.Line(sign, name, blurb, "", () => { guide.Choose(choice); _chart.Focus(); }, chosen ? "map-chosen" : "");
                b.name = "goal-" + g.Kind + "-" + g.Id;
                _list.Add(b);
            }
        }

        /// <summary>The needle of a compass, red towards north.</summary>
        private sealed class Needle : VisualElement
        {
            public Needle()
            {
                style.width = style.height = 120;
                pickingMode = PickingMode.Ignore; generateVisualContent += Draw;
            }

            private static void Draw(MeshGenerationContext context)
            {
                Painter2D p = context.painter2D;
                var c = new Vector2(60, 60);
                p.strokeColor = new Color(ChartView.Ink.r, ChartView.Ink.g, ChartView.Ink.b, 0.8f); p.lineWidth = 1.6f;
                p.BeginPath(); p.Arc(c, 34, Angle.Degrees(0), Angle.Degrees(360)); p.Stroke();
                p.BeginPath(); p.Arc(c, 30, Angle.Degrees(0), Angle.Degrees(360)); p.lineWidth = 0.8f; p.Stroke();
                Point(p, c, new Vector2(0, -44), ChartView.Red); Point(p, c, new Vector2(0, 40), ChartView.Ink);
                Point(p, c, new Vector2(28, 0), ChartView.Ink); Point(p, c, new Vector2(-28, 0), ChartView.Ink);
            }

            private static void Point(Painter2D p, Vector2 c, Vector2 to, Color tone)
            {
                Vector2 side = new Vector2(-to.y, to.x).normalized * 6;
                p.fillColor = tone;
                p.BeginPath(); p.MoveTo(c + to); p.LineTo(c + side); p.LineTo(c - side); p.ClosePath(); p.Fill();
            }
        }
    }
}

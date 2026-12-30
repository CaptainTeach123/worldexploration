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
    /// The map under a window, large or small. Pushing, turning and enlarging it only moves what is already drawn, so a
    /// frame costs neither a layout nor garbage. Drawn anew are the dots of the way, now and then, and new pieces.
    /// </summary>
    internal sealed class ChartView : VisualElement
    {
        public static readonly Color Ink = new Color32(38, 25, 17, 255), Red = new Color32(150, 34, 20, 255);
        private const float DotGap = 13;
        private const int MostDots = 1500;

        /// <summary>A sign that lies at a place and stands upright however the map is turned.</summary>
        public sealed class Mark
        {
            public VisualElement Root = null!;
            public double X, Z;
            /// <summary>Stays at the rim when its place lies beyond it.</summary>
            public bool Clings;
            public bool IsHidden;
            internal bool IsShown = true;
            internal float Right = float.NaN, Down;
        }

        private readonly VisualElement _window, _turner, _ground, _way, _frame, _signs;
        private readonly List<Mark> _marks = new List<Mark>();
        private readonly Arrow _arrow = new Arrow();
        private readonly bool _isRound;
        private ChartContext? _context;
        private ChartLens _lens;
        private float _width, _height, _arrowTurn = float.NaN;
        private int _artShown = -1, _wayShown = -1;
        private double _leftShown = -1, _scaleShown;
        private bool _wayVisible, _isDirty = true;
        private Texture2D? _paper;

        public ChartView(bool isRound)
        {
            _isRound = isRound;
            this.With(isRound ? "chart chart-round" : "chart");
            _window = Ui.Box("chart-window");
            _turner = Layer(_window); _turner.usageHints = UsageHints.DynamicTransform;
            _ground = Layer(_turner); _ground.generateVisualContent += DrawGround;
            _way = Layer(_turner); _way.generateVisualContent += DrawWay;
            _signs = Ui.Box("chart-window");
            _frame = Ui.Box("chart-frame");
            Add(_window); if (!isRound) Add(_frame); Add(_signs);
            _turner.style.transformOrigin = new TransformOrigin(0, 0);
            _signs.Add(_arrow);
            RegisterCallback<GeometryChangedEvent>(e => { _width = e.newRect.width; _height = e.newRect.height; _isDirty = true; });
        }

        /// <summary>As large as the world, in metres, so that nothing in it is taken for hidden.</summary>
        private static VisualElement Layer(VisualElement parent)
        {
            VisualElement e = Ui.Box("");
            e.style.position = Position.Absolute; e.style.left = e.style.top = 0;
            e.style.width = Discovery.Columns * Discovery.Cell; e.style.height = Discovery.Rows * Discovery.Cell;
            parent.Add(e);
            return e;
        }

        public ChartLens Lens => _lens;
        public float Width => _width;
        public float Height => _height;
        public ChartContext? Context { get => _context; set { if (_context == value) return; _context = value; _artShown = _wayShown = -1; _paper = null; _isDirty = true; } }

        public Mark Put(VisualElement sign, bool clings)
        {
            sign.With("chart-sign");
            sign.pickingMode = PickingMode.Ignore;
            sign.usageHints = UsageHints.DynamicTransform;
            var mark = new Mark { Root = sign, Clings = clings };
            _signs.Insert(_signs.IndexOf(_arrow), sign);
            _marks.Add(mark);
            return mark;
        }

        public void Remove(Mark mark) { _marks.Remove(mark); mark.Root.RemoveFromHierarchy(); }

        /// <summary>Lays the map so. Nothing happens when it lies so already.</summary>
        public void Look(in ChartLens lens)
        {
            if (_context == null || _width <= 0) return;
            bool moved = _isDirty || !lens.Equals(_lens);
            bool turned = _isDirty || lens.Turn != _lens.Turn || lens.Scale != _lens.Scale;
            _lens = lens; _isDirty = false;
            if (moved)
            {
                // The corner of the world, from which the pieces are measured.
                lens.ToPoints(Discovery.West, Discovery.North, out float right, out float down);
                _turner.style.translate = new Translate(_width / 2 + right, _height / 2 + down);
                if (turned) { _turner.style.rotate = new Rotate(Angle.Degrees((float)lens.Turn)); _turner.style.scale = new Scale(new Vector2((float)lens.Scale, (float)lens.Scale)); }
            }
            ShowArt();
            ShowWay();
            for (int i = 0; i < _marks.Count; i++) Place(_marks[i], false);
            PlaceArrow();
        }

        /// <summary>The paper is asked for until it has been made.</summary>
        private void ShowArt()
        {
            if (_artShown == _context!.Art.Version) return;
            _artShown = _context.Art.Version;
            _ground.MarkDirtyRepaint();
            Texture2D? paper = _isRound ? _context.Art.Round : _context.Art.Sheet;
            if (paper != null && paper != _paper) { _paper = paper; style.backgroundImage = new StyleBackground(paper); if (!_isRound) _frame.style.backgroundImage = new StyleBackground(_context.Art.Frame); }
        }

        private void Place(Mark m, bool force)
        {
            _lens.ToPoints(m.X, m.Z, out float right, out float down);
                        bool visible = !m.IsHidden;
            if (visible)
            {
                if (_isRound)
                {
                    float rim = _width / 2 - (m.Clings ? 17 : 24), far = Mathf.Sqrt(right * right + down * down);
                    if (far > rim) { if (m.Clings) { right *= rim / far; down *= rim / far; } else visible = false; }
                }
                else
                {
                    float x = _width / 2 - 46, y = _height / 2 - 46;
                    if (m.Clings) { float k = Mathf.Min(1, Mathf.Min(x / Mathf.Max(1, Mathf.Abs(right)), y / Mathf.Max(1, Mathf.Abs(down)))); right *= k; down *= k; }
                    else visible = Mathf.Abs(right) < x && Mathf.Abs(down) < y;
                }
            }
            if (visible != m.IsShown) { m.IsShown = visible; m.Root.style.visibility = visible ? Visibility.Visible : Visibility.Hidden; }
            if (!visible || (!force && Mathf.Abs(right - m.Right) < 0.05f && Mathf.Abs(down - m.Down) < 0.05f)) return;
            m.Right = right; m.Down = down;
            m.Root.style.translate = new Translate(_width / 2 + right, _height / 2 + down);
        }

        private float _arrowRight = float.NaN, _arrowDown;

        private void PlaceArrow()
        {
            _lens.ToPoints(_context!.X, _context.Z, out float right, out float down);
            float turn = (float)_lens.Heading(_context.Yaw);
            if (!(Mathf.Abs(right - _arrowRight) < 0.05f && Mathf.Abs(down - _arrowDown) < 0.05f))
            {
                _arrowRight = right; _arrowDown = down;
                _arrow.style.translate = new Translate(_width / 2 + right, _height / 2 + down);
            }
            if (!(Mathf.Abs(turn - _arrowTurn) < 0.4f)) { _arrowTurn = turn; _arrow.style.rotate = new Rotate(Angle.Degrees(turn)); }
        }

        /// <summary>Asks for the place of everything again, after the window has changed its size.</summary>
        public void Forget() { _isDirty = true; _arrowRight = float.NaN; foreach (Mark m in _marks) m.Right = float.NaN; }

        // --- The pieces ---

        private void DrawGround(MeshGenerationContext context)
        {
            if (_context == null) return;
            const float edge = (float)InkCanvas.Border / InkCanvas.Size;
            foreach (ChartArt.Piece p in _context.Art.Pieces)
            {
                float x = (float)(p.Tile.West - Discovery.West), y = (float)(p.Tile.North - Discovery.North), side = (float)p.Tile.Side;
                // The first row of the bytes is the northernmost, and lies where v is 0.
                Quad(context, p.Picture, x, y, x + side, y + side, edge, 1 - edge, Color.white);
            }
        }

        private static readonly Vertex[] Corners = new Vertex[4];
        private static readonly ushort[] Order = { 0, 1, 2, 2, 3, 0 };

        private static void Quad(MeshGenerationContext context, Texture2D picture, float x0, float y0, float x1, float y1, float from, float to, Color tint)
        {
            Corners[0] = new Vertex { position = new Vector3(x0, y0, Vertex.nearZ), uv = new Vector2(from, from), tint = tint };
            Corners[1] = new Vertex { position = new Vector3(x1, y0, Vertex.nearZ), uv = new Vector2(to, from), tint = tint };
            Corners[2] = new Vertex { position = new Vector3(x1, y1, Vertex.nearZ), uv = new Vector2(to, to), tint = tint };
            Corners[3] = new Vertex { position = new Vector3(x0, y1, Vertex.nearZ), uv = new Vector2(from, to), tint = tint };
            MeshWriteData mesh = context.Allocate(4, 6, picture);
            mesh.SetAllVertices(Corners); mesh.SetAllIndices(Order);
        }

        // --- The way ---

        private void ShowWay()
        {
            Route? route = _context!.Guide.Route;
            bool visible = _context.ShowsWay && route != null;
            double left = route?.Left ?? 0, gap = DotGap / _lens.Scale;
            if (visible == _wayVisible && (!visible || (_context.Guide.Version == _wayShown && Math.Abs(left - _leftShown) < gap && Math.Abs(_lens.Scale / Math.Max(1e-6, _scaleShown) - 1) < 0.12))) return;
            _wayVisible = visible; _wayShown = _context.Guide.Version; _leftShown = left; _scaleShown = _lens.Scale;
            _way.MarkDirtyRepaint();
        }

        private void DrawWay(MeshGenerationContext context)
        {
            Route? route = _context?.Guide.Route;
            if (!_wayVisible || route == null || _scaleShown <= 0) return;
            double gap = DotGap / _scaleShown, half = 3.1 / _scaleShown, reach = _isRound ? _width / _scaleShown + gap : double.PositiveInfinity;
            // Counted from the goal, so that the dots lie still while the player walks along them.
            int from = 1, to = (int)Math.Floor(Math.Max(0, route.Left - gap * 0.9) / gap);
            if (route.Left > reach) from = (int)((route.Left - reach) / gap);
            to = Math.Min(to, from + MostDots);
            int count = 0;
            for (int i = from; i <= to; i++) if (IsDrawn(route, i * gap)) count++;
            if (count == 0) return;
            MeshWriteData mesh = context.Allocate(count * 4, count * 6, _context!.Art.Dot);
            Color tint = Red;
            ushort n = 0;
            for (int i = from; i <= to; i++)
            {
                if (!IsDrawn(route, i * gap)) continue;
                GroundPoint p = route.At(i * gap);
                float x = (float)(p.X - Discovery.West), y = (float)(p.Z - Discovery.North), h = (float)(half * (0.85 + 0.3 * Noise.Hash(i, 3)));
                mesh.SetNextVertex(new Vertex { position = new Vector3(x - h, y - h, Vertex.nearZ), uv = new Vector2(0, 0), tint = tint });
                mesh.SetNextVertex(new Vertex { position = new Vector3(x + h, y - h, Vertex.nearZ), uv = new Vector2(1, 0), tint = tint });
                mesh.SetNextVertex(new Vertex { position = new Vector3(x + h, y + h, Vertex.nearZ), uv = new Vector2(1, 1), tint = tint });
                mesh.SetNextVertex(new Vertex { position = new Vector3(x - h, y + h, Vertex.nearZ), uv = new Vector2(0, 1), tint = tint });
                for (int k = 0; k < 6; k++) mesh.SetNextIndex((ushort)(n + Order[k]));
                n += 4;
            }
        }

        /// <summary>Where nobody has been, only the next stretch is shown. The course of the road is one of the secrets of the wood.</summary>
        private bool IsDrawn(Route route, double left)
        {
            if (route.Left - left < 90) return true;
            GroundPoint p = route.At(left);
            return _context!.Known.Knows(p.X, p.Z);
        }

        /// <summary>The player: a pen stroke that points where they look.</summary>
        private sealed class Arrow : VisualElement
        {
            public Arrow() { this.With("chart-arrow"); pickingMode = PickingMode.Ignore; usageHints = UsageHints.DynamicTransform; generateVisualContent += Draw; }

            private static void Draw(MeshGenerationContext context)
            {
                Painter2D p = context.painter2D;
                p.lineJoin = LineJoin.Miter;
                p.BeginPath(); p.MoveTo(new Vector2(20, 2)); p.LineTo(new Vector2(33, 36)); p.LineTo(new Vector2(20, 28)); p.LineTo(new Vector2(7, 36)); p.ClosePath();
                p.fillColor = Red; p.Fill();
                p.strokeColor = new Color(0.94f, 0.86f, 0.68f); p.lineWidth = 2.6f; p.Stroke();
            }
        }
    }
}

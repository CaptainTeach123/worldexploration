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

        /// <summary>Only on the page. The small map shows too little land for it.</summary>
        private readonly VisualElement? _depth;
        private readonly VisualElement _window, _turner, _ground, _way, _frame, _signs;
        private readonly List<Mark> _marks = new List<Mark>();
        private readonly Arrow _arrow = new Arrow();
        private readonly bool _isRound;
        private ChartContext? _context;
        private ChartLens _lens;
        private float _width, _height, _arrowTurn = float.NaN;
        private int _artShown = -1, _wayShown = -1;
        private readonly ChartDots _dots = new ChartDots();
        private bool _wayVisible, _isDirty = true;
        private Texture2D? _paper;

        public ChartView(bool isRound)
        {
            _isRound = isRound;
            this.With(isRound ? "chart chart-round" : "chart");
            _window = Ui.Box("chart-window");
            _turner = Layer(_window); _turner.usageHints = UsageHints.DynamicTransform;
            if (!isRound) { _depth = Layer(_turner); _depth.generateVisualContent += DrawDepth; }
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
            // Its lines keep their width, so they are laid anew when the sheet has grown or shrunk by a tenth.
            if (_depth != null && Math.Abs(Math.Log(lens.Scale / _depthScale)) > 0.1) { _depthScale = lens.Scale; _depth.MarkDirtyRepaint(); }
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

        // --- The dark ---

        private double _depthScale = 1;
        private static readonly List<ChartDepth.Corner> DepthCorners = new List<ChartDepth.Corner>();
        private static readonly List<ushort> DepthOrder = new List<ushort>();

        private void DrawDepth(MeshGenerationContext context)
        {
            bool linear = QualitySettings.activeColorSpace == ColorSpace.Linear;
            ChartDepth.Lay(_depthScale, DepthCorners, DepthOrder);
            MeshWriteData mesh = context.Allocate(DepthCorners.Count, DepthOrder.Count);
            Color tint = Ink;
            foreach (ChartDepth.Corner c in DepthCorners)
            {
                tint.a = linear ? InkCanvas.Linearly(c.Strength, Ink.g) : c.Strength;
                mesh.SetNextVertex(new Vertex { position = new Vector3((float)(c.X - Discovery.West), (float)(c.Z - Discovery.North), Vertex.nearZ), tint = tint });
            }
            foreach (ushort i in DepthOrder) mesh.SetNextIndex(i);
        }

        // --- The way ---

        private void ShowWay()
        {
            Route? route = _context!.Guide.Route;
            bool visible = _context.ShowsWay && route != null;
            double reach = ChartDots.ReachOf(_width, _height, _lens.Scale, _isRound);
            if (visible == _wayVisible && (!visible || (_context.Guide.Version == _wayShown && !_dots.AreStale(_lens, reach, route!.Left)))) return;
            _wayVisible = visible; _wayShown = _context.Guide.Version;
            if (visible) _dots.Lay(route!, _context.Known, _lens, reach);
            _way.MarkDirtyRepaint();
        }

        private void DrawWay(MeshGenerationContext context)
        {
            int count = _dots.All.Count;
            if (_context == null || !_wayVisible || count == 0) return;
            double half = 3.1 / _dots.Scale;
            MeshWriteData mesh = context.Allocate(count * 4, count * 6, _context.Art.Dot);
            Color tint = Red;
            for (int i = 0; i < count; i++)
            {
                (GroundPoint p, int number) = _dots.All[i];
                float x = (float)(p.X - Discovery.West), y = (float)(p.Z - Discovery.North), h = (float)(half * (0.85 + 0.3 * Noise.Hash(number, 3)));
                mesh.SetNextVertex(new Vertex { position = new Vector3(x - h, y - h, Vertex.nearZ), uv = new Vector2(0, 0), tint = tint });
                mesh.SetNextVertex(new Vertex { position = new Vector3(x + h, y - h, Vertex.nearZ), uv = new Vector2(1, 0), tint = tint });
                mesh.SetNextVertex(new Vertex { position = new Vector3(x + h, y + h, Vertex.nearZ), uv = new Vector2(1, 1), tint = tint });
                mesh.SetNextVertex(new Vertex { position = new Vector3(x - h, y + h, Vertex.nearZ), uv = new Vector2(0, 1), tint = tint });
                for (int k = 0; k < 6; k++) mesh.SetNextIndex((ushort)(i * 4 + Order[k]));
            }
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

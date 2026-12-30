#nullable enable
using System;
using System.Collections.Generic;
using LongNight.Rules;
using LongNight.Session;
using UnityEngine;

namespace LongNight.Interface
{
    /// <summary>
    /// The drawn pieces of the map as textures. They are painted in the <see cref="Study"/>, the nearest first, and no more
    /// than one is handed to the graphics card in a frame. A piece of the country is painted again when more of it is known.
    /// </summary>
    public sealed class ChartArt : IDisposable
    {
        private const int SheetWidth = 1280, SheetHeight = 800, RoundSize = 512;

        internal sealed class Piece
        {
            public ChartTile Tile;
            public Texture2D Picture = null!;
        }

        private readonly Study _study;
        private readonly Discovery _known;
        private readonly List<ChartTile> _wanted = new List<ChartTile>();
        private readonly List<ChartTile> _country = new List<ChartTile>(ChartTile.Country());
        private readonly List<Piece> _pieces = new List<Piece>();
        private readonly bool _linear = QualitySettings.activeColorSpace == ColorSpace.Linear;
        private readonly byte[] _bytes = new byte[InkCanvas.Size * InkCanvas.Size * 4];
        private byte[]? _sheetBytes = new byte[SheetWidth * SheetHeight * 4], _frameBytes = new byte[SheetWidth * SheetHeight * 4], _roundBytes = new byte[RoundSize * RoundSize * 4];
        private ChartPainter? _painter;
        private ChartTile _asked;
        private int _seen;
        /// <summary>0 when nothing is asked for, 1 while the study works, 2 when a piece is painted, 3 when it is blank, 4 for the sheets.</summary>
        private volatile int _state;

        public ChartArt(Study study, Discovery known)
        {
            _study = study; _known = known; _seen = known.Version;
            _wanted.AddRange(ChartTile.City());
            foreach (ChartTile t in _country) if (IsTouched(t)) _wanted.Add(t);
            Dot = MakeDot();
            _state = 1;
            byte[] sheet = _sheetBytes, frame = _frameBytes, round = _roundBytes;
            study.Ask(_ => { Parchment.Round(round, RoundSize); Parchment.Sheet(sheet, SheetWidth, SheetHeight); Parchment.Frame(frame, SheetWidth, SheetHeight); _state = 4; }, false);
        }

        internal IReadOnlyList<Piece> Pieces => _pieces;
        internal Texture2D? Sheet { get; private set; }
        /// <summary>Lies over the ink.</summary>
        internal Texture2D? Frame { get; private set; }
        internal Texture2D? Round { get; private set; }
        /// <summary>One dab of red ink.</summary>
        internal Texture2D Dot { get; }
        /// <summary>Rises with every new or repainted piece.</summary>
        internal int Version { get; private set; }

        private bool IsTouched(ChartTile t) => _known.Touches(t.West, t.North, t.West + t.Side, t.North + t.Side);

        /// <summary>Call it once a frame with the place that matters most.</summary>
        public void Step(double x, double z)
        {
            if (_known.Version != _seen) { _seen = _known.Version; WantAround(x, z); }
            if (_state == 1) return;
            if (_state != 0) Take();
            else if (_wanted.Count > 0) AskFor(Nearest(x, z));
        }

        /// <summary>Only what lies near the player or a companion can have changed.</summary>
        private void WantAround(double x, double z)
        {
            foreach (ChartTile t in _country)
            {
                bool isNear = x > t.West - 130 && x < t.West + t.Side + 130 && z > t.North - 130 && z < t.North + t.Side + 130;
                if (!_wanted.Contains(t) && IsTouched(t) && (isNear || !Has(t))) _wanted.Add(t);
            }
        }

        private bool Has(ChartTile t) { foreach (Piece p in _pieces) if (p.Tile.Equals(t)) return true; return false; }

        private ChartTile Nearest(double x, double z)
        {
            int best = 0;
            double least = double.PositiveInfinity;
            for (int i = 0; i < _wanted.Count; i++)
            {
                ChartTile t = _wanted[i];
                double dx = t.West + t.Side / 2 - x, dz = t.North + t.Side / 2 - z, d = dx * dx + dz * dz;
                if (d < least) { least = d; best = i; }
            }
            ChartTile found = _wanted[best];
            _wanted.RemoveAt(best);
            return found;
        }

        private void AskFor(ChartTile t)
        {
            _asked = t; _state = 1;
            Discovery known = _known.Copy();
            bool linear = _linear;
            _study.Ask(map => { _painter ??= new ChartPainter(map); _state = _painter.Paint(t, known, _bytes, linear) ? 2 : 3; }, false);
        }

        private void Take()
        {
            if (_state == 4)
            {
                Sheet = Make("Sheet", SheetWidth, SheetHeight, _sheetBytes!, false); Frame = Make("Frame", SheetWidth, SheetHeight, _frameBytes!, false); Round = Make("Round sheet", RoundSize, RoundSize, _roundBytes!, false);
                _sheetBytes = _frameBytes = _roundBytes = null;
                Version++;
            }
            else if (_state == 2)
            {
                Piece? had = null;
                foreach (Piece p in _pieces) if (p.Tile.Equals(_asked)) had = p;
                if (had == null)
                {
                    had = new Piece { Tile = _asked, Picture = Make(_asked.ToString(), InkCanvas.Size, InkCanvas.Size, _bytes, true) };
                    // The city lies on top of the country.
                    if (_asked.IsCity) _pieces.Add(had); else _pieces.Insert(0, had);
                }
                else { had.Picture.SetPixelData(_bytes, 0); had.Picture.Apply(true, false); }
                Version++;
            }
            _state = 0;
        }

        private static Texture2D Make(string name, int width, int height, byte[] bytes, bool changes)
        {
            // Smaller copies of the picture keep thin lines quiet on the small map.
            var t = new Texture2D(width, height, TextureFormat.RGBA32, true, false) { name = "Map: " + name, wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear, anisoLevel = 0, hideFlags = HideFlags.HideAndDontSave };
            t.SetPixelData(bytes, 0);
            t.Apply(true, !changes);
            return t;
        }

        /// <summary>Larger than it needs to be, because small textures are gathered into one and lose their own coordinates.</summary>
        private static Texture2D MakeDot()
        {
            const int n = 128;
            var bytes = new byte[n * n * 4];
            for (int j = 0; j < n; j++)
                for (int i = 0; i < n; i++)
                {
                    float x = i - n / 2f + 0.5f, y = j - n / 2f + 0.5f, a = Mathf.Atan2(y, x), d = Mathf.Sqrt(x * x + y * y), edge = 46 + 4 * Mathf.Sin(a * 3 + 1) + 2 * Mathf.Sin(a * 7);
                    int at = (j * n + i) * 4;
                    bytes[at] = bytes[at + 1] = bytes[at + 2] = 255;
                    bytes[at + 3] = (byte)(Mathf.Clamp01((edge - d) / 6 + 0.5f) * 255);
                }
            return Make("Dot", n, n, bytes, false);
        }

        public void Dispose()
        {
            foreach (Piece p in _pieces) UnityEngine.Object.Destroy(p.Picture);
            _pieces.Clear();
            if (Sheet != null) UnityEngine.Object.Destroy(Sheet);
            if (Frame != null) UnityEngine.Object.Destroy(Frame);
            if (Round != null) UnityEngine.Object.Destroy(Round);
            UnityEngine.Object.Destroy(Dot);
        }
    }
}

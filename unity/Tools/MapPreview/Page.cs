using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using LongNight.Interface;
using LongNight.Rules;
using LongNight.Session;

namespace LongNight.MapPreview
{
    /// <summary>
    /// Both maps as a web page, from the style sheet of the game and the same numbers that move them in the game. The tree
    /// of elements is written here once more, by hand, after ChartView, MapViews and MapPage. A browser lays text out a
    /// little differently, and gives no word on what Unity really shows.
    /// </summary>
    internal sealed class Page
    {
        private readonly StringBuilder _b = new StringBuilder();
        private readonly WorldMap _map;
        private readonly Goals _goals;
        private readonly Discovery _known;
        private readonly string _folder;

        public Page(WorldMap map, Discovery known, string folder) { _map = map; _goals = new Goals(map); _known = known; _folder = folder; }

        public GroundPoint At { get; set; }
        public double Yaw { get; set; }
        public double ViewYaw { get; set; } = -45;
        public Goal Goal { get; set; }
        public Goal Errand { get; set; }
        public string Quest { get; set; } = "";
        public bool IsPage { get; set; }
        public bool NorthUp { get; set; }
        public bool Large { get; set; }
        public double Zoom { get; set; }
        /// <summary>The scale of the interface, from the settings.</summary>
        public double Interface { get; set; } = 1;
        public double Balance { get; set; } = 1;
        public string Hindrance { get; set; } = "";
        public string Backdrop { get; set; } = "";
        public (string Name, double X, double Z)[] Mates { get; set; } = Array.Empty<(string, double, double)>();

        internal static string N(double v) => v.ToString("0.###", CultureInfo.InvariantCulture);

        public void Write(string file, string uss)
        {
            string style = Path.GetDirectoryName(uss)!.Replace('\\', '/');
            _b.Append("<!DOCTYPE html><meta charset=utf-8><style>").Append(Css(File.ReadAllText(uss), "file:///" + style)).Append("</style><body>");
            var path = new List<GroundPoint>();
            Route route = Goal != null && new Ways(new WorldMap()).TryFind(At, Goal.At, path) ? new Route(Goal, path) : null;
            if (Backdrop.Length > 0) _b.Append($"<img src='{Backdrop}' style='position:absolute;width:2560px;height:1440px'>");
            _b.Append(FormattableString.Invariant($"<div class=root style='width:{2560 / Interface}px;height:{1440 / Interface}px;zoom:{Interface}'>"));
            if (IsPage) Full(route); else Small(route);
            _b.Append("</div>");
            File.WriteAllText(Path.Combine(_folder, file), _b.ToString());
        }

        private string Caption(Route route) => route == null ? "" : $"{route.Goal.Name}, {ChartWords.Distance(ChartWords.Paces(route.Left))}";

        private void Small(Route route)
        {
            double size = Large ? 440 : 300, scale = (Guide.IsInside(At.X, At.Z) ? 2.5 : 1.55) * (Large ? 1.15 : 1);
            var lens = new ChartLens(At.X, At.Z, scale, ChartLens.TurnFor(ViewYaw));
            _b.Append($"<div class='layer'><div class='small-map {(Large ? "small-map-large" : "")}'><div class='map-hindrance italic'>{Hindrance}</div><div class=map-goal>{Caption(route)}</div><div class=small-map-ring>");
            Chart(lens, size - 6, size - 6, route, true);
            double q = lens.Turn * Math.PI / 180, r = size / 2 + 15;
            _b.Append($"<div class='chart-north strong' style='transform:translate({N(size / 2 + Math.Sin(q) * r)}px,{N(size / 2 - Math.Cos(q) * r)}px)'>N</div></div></div>");
            if (route != null && Backdrop.Length > 0)
            {
                // Level ground seen from 42 degrees above by a long lens, 18 metres away.
                GroundPoint a = route.Ahead(3.1), b = route.Ahead(5.2);
                double metre = 1440 / (2 * 19 * Math.Tan(13 * Math.PI / 180));
                new ChartLens(At.X, At.Z, metre, lens.Turn).ToPoints(a.X, a.Z, out float x, out float y);
                double turn = Math.Atan2(-(b.X - a.X), b.Z - a.Z) * 180 / Math.PI - ViewYaw;
                _b.Append($"<div class=ahead style='transform:translate({N(1280 + x)}px,{N(720 + y * 0.67)}px)'><div class=ahead-flat><div class=ahead-sign style='transform:rotate({N(turn)}deg)'><svg width=72 height=72 style='position:absolute'>");
                foreach ((string tone, string width) in new[] { ("rgba(13,8,5,.5)", "11"), ("rgba(245,209,143,.92)", "5.5") })
                    _b.Append($"<path d='M16 34 L36 12 L56 34 M36 46 V48 M36 62 V63' fill=none stroke='{tone}' stroke-width={width} stroke-linecap=round stroke-linejoin=round />");
                _b.Append($"</svg></div></div><div class=ahead-text>{Caption(route)}</div></div>");
            }
            _b.Append("</div>");
        }

        private void Full(Route route)
        {
            double width = 2560 / Interface - 950, height = 1440 / Interface - 299;
            bool inside = Guide.IsInside(At.X, At.Z);
            double scale = Zoom > 0 ? Zoom : inside ? height / 276 : 1.9;
            var lens = inside && Zoom <= 0 ? new ChartLens(0, 0, scale, NorthUp ? 0 : ChartLens.TurnFor(ViewYaw)) : new ChartLens(At.X, At.Z, scale, NorthUp ? 0 : ChartLens.TurnFor(ViewYaw));
            _b.Append("<div class='layer panel'><div class=panel-head><div class='panel-title fell'>Map</div><div class='map-help dim'>Drag or W A S D move, the wheel zooms, a click sets your goal, M closes</div></div><div style='height:22px'></div><div class=map-page>");
            Chart(lens, width, height, route, false);
            _b.Append($"<div class=map-side><div class='map-page-goal fell'>{(route == null ? "No goal" : Caption(route))}</div>{(Hindrance.Length > 0 ? $"<div class=epithet>{Hindrance}</div>" : "")}<div class=map-list>");
            Line("scroll", Errand.Name, Quest, Goal?.Kind == GoalKind.Errand);
            Line("gate", inside ? "Way out" : "Way back to the city", "By the north gate", Goal?.Kind == GoalKind.WayOut);
            for (int i = 0; i < _goals.Houses.Count; i++) Line(_goals.Houses[i].Sign, _goals.Houses[i].Name, _goals.Shops[i] != null ? "Open" : "", Goal?.Id == _goals.Houses[i].Id && Goal.Kind == GoalKind.House);
            foreach (Goal g in _goals.Places) if (g.Sign != "fire" && _known.Knows(g.At.X, g.At.Z)) Line(g.Sign, g.Name, "", Goal?.Id == g.Id);
            Line("compass", "No goal", "For those who like to be lost", Goal == null);
            _b.Append($"</div><div class='row map-side-foot'><div class='word word-small'>{(NorthUp ? "Turn with the view" : "North up")}</div><div class='word word-small'>Where am I?</div></div></div></div><div class=panel-foot><div class=word>Return</div></div></div>");
        }

        private void Line(string icon, string name, string blurb, bool chosen) =>
            _b.Append($"<div class='line {(chosen ? "map-chosen" : "")}'>{Svg(icon, 50, "rgb(230,220,198)")}<div class=line-text><div class=line-name>{name}</div>{(blurb.Length > 0 ? $"<div class=line-blurb>{blurb}</div>" : "")}</div></div>");

        internal static string Svg(string icon, double size, string tone)
        {
            var b = new StringBuilder($"<svg width={N(size)} height={N(size)} viewBox='0 0 48 48' style='flex-shrink:0;overflow:visible'>");
            foreach (Drawing d in Icons.Of(icon))
            {
                string p = string.Concat(d.Strokes.Select(s => s.Kind == StrokeKind.Close ? "Z" : (s.Kind == StrokeKind.Move ? "M" : s.Kind == StrokeKind.Line ? "L" : $"C{N(s.AX)} {N(s.AY)} {N(s.BX)} {N(s.BY)} ") + $"{N(s.X)} {N(s.Y)}"));
                b.Append($"<path d='{p}' {(d.Filled ? $"fill='{tone}'" : $"fill=none stroke='{tone}' stroke-width={N(d.Weight)} stroke-linecap=round stroke-linejoin=round")} />");
            }
            return b.Append("</svg>").ToString();
        }

        private void Chart(ChartLens lens, double width, double height, Route route, bool isRound)
        {
            _b.Append($"<div class='chart {(isRound ? "chart-round" : "")}' style='background-image:url({(isRound ? "round" : "sheet")}.png)'><div class=chart-window>");
            if (!isRound) _b.Append($"<img src='{DrawDepth(lens, (int)width, (int)height)}' style='position:absolute;left:0;top:0;width:{(int)width}px;height:{(int)height}px'>");
            // The turner measures from the north-west corner of the world, as in the game.
            lens.ToPoints(Discovery.West, Discovery.North, out float right, out float down);
            double w = width, h = height;
            _b.Append($"<div style='position:absolute;left:0;top:0;transform-origin:0 0;transform:translate({N(w / 2 + right)}px,{N(h / 2 + down)}px) rotate({N(lens.Turn)}deg) scale({N(lens.Scale)})'>");
            foreach (ChartTile t in ChartTile.Country().Concat(ChartTile.City()))
            {
                string file = $"{(t.IsCity ? "city" : "country")}_{t.Column}_{t.Row}.png";
                if (!File.Exists(Path.Combine(_folder, file))) continue;
                double edge = t.Side / (InkCanvas.Size - 2);
                _b.Append($"<img src='{file}' style='position:absolute;left:{N(t.West - Discovery.West - edge)}px;top:{N(t.North - Discovery.North - edge)}px;width:{N(t.Side + 2 * edge)}px;height:{N(t.Side + 2 * edge)}px'>");
            }
            if (route != null)
            {
                double half = 3.1 / lens.Scale;
                var dots = new ChartDots();
                dots.Lay(route, _known, lens, ChartDots.ReachOf(w, h, lens.Scale, isRound));
                foreach ((GroundPoint p, int i) in dots.All)
                {
                    double r = half * (0.85 + 0.3 * Noise.Hash(i, 3)) * 0.74;
                    _b.Append($"<div style='position:absolute;left:{N(p.X - Discovery.West - r)}px;top:{N(p.Z - Discovery.North - r)}px;width:{N(2 * r)}px;height:{N(2 * r)}px;border-radius:50%;background:rgb(150,34,20)'></div>");
                }
            }
            _b.Append($"</div></div>{(isRound ? "" : "<div class=chart-frame style='background-image:url(frame.png)'></div>")}<div class=chart-window>");
            // The same order in which the game gives out room, with the width of the words by a rough count.
            var names = new ChartNames();
            if (Goal != null) Fits(Goal.At, Goal.Name, -52, 27);
            if (!IsAt(_goals.WayOut)) Sign(lens, w, h, new GroundPoint(0, -117), "gate", isRound ? 25 : 36, isRound ? "" : "The north gate", isRound);
            foreach (Goal g in _goals.Houses.Reverse()) Sign(lens, w, h, ChartSigns.PlaceOf(g), g.Sign, isRound ? 25 : 36, isRound ? "" : ChartSigns.NameOf(g), isRound);
            foreach (Goal g in _goals.Places)
                if (_known.Knows(g.At.X, g.At.Z) && !IsAt(g)) Sign(lens, w, h, g.At, g.Sign, g.Sign == "fire" ? isRound ? 18 : 24 : isRound ? 26 : 38, isRound || g.Sign == "fire" ? "" : g.Name, isRound);
            if (!isRound) foreach (ChartDepth.Title t in ChartDepth.Titles())
            {
                float x = 0, y = 0;
                double degrees = 0;
                bool fits = false;
                for (int i = 0; i < ChartDepth.Tries && !fits; i++)
                {
                    GroundPoint at = ChartDepth.PlaceOf(t, i, lens.Scale, lens.Turn, out degrees);
                    lens.ToPoints(at.X, at.Z, out x, out y);
                    fits = names.TryPutAslant(x, y, t.Text.Length * 14, 30, degrees);
                }
                if (!fits || Math.Abs(x) > w / 2 - 46 || Math.Abs(y) > h / 2 - 46) continue;
                _b.Append($"<div class='chart-sign chart-place' style='transform:translate({N(w / 2 + x)}px,{N(h / 2 + y)}px)'><div class='chart-depth fell' style='display:block;line-height:34px;transform:rotate({N(degrees)}deg)'>{t.Text}</div></div>");
            }
            if (Goal != null)
            {
                Cling(lens, w, h, Goal.At.X, Goal.At.Z, isRound, out double x, out double y);
                _b.Append($"<div class='chart-sign chart-goal' style='transform:translate({N(x)}px,{N(y)}px)'><div class=chart-goal-sign><svg width=40 height=40 style='position:absolute'>");
                foreach ((string tone, string line) in new[] { ("rgba(230,204,153,.75)", "8"), ("rgb(150,34,20)", "4") }) _b.Append($"<g fill=none stroke='{tone}' stroke-width={line} stroke-linecap=round><circle cx=20 cy=20 r=13 /><path d='M15 15 L25 25 M25 15 L15 25'/></g>");
                _b.Append($"</svg></div>{(isRound ? "" : $"<div class='chart-name chart-goal-name fell {(y < 90 ? "chart-goal-name-low" : "")}'>{Goal.Name}</div>")}</div>");
            }
            foreach ((string name, double mx, double mz) in Mates)
            {
                Cling(lens, w, h, mx, mz, isRound, out double x, out double y);
                _b.Append($"<div class='chart-sign chart-mate' style='transform:translate({N(x)}px,{N(y)}px)'><div class=chart-dab></div>{(isRound ? "" : $"<div class='chart-name strong'>{name}</div>")}</div>");
            }
            lens.ToPoints(At.X, At.Z, out float ax, out float ay);
            _b.Append($"<div class=chart-arrow style='transform:translate({N(w / 2 + ax)}px,{N(h / 2 + ay)}px) rotate({N(lens.Heading(Yaw))}deg)'><svg width=40 height=40><path d='M20 2 L33 36 L20 28 L7 36 Z' fill='rgb(150,34,20)' stroke='rgb(240,219,173)' stroke-width=2.6 /></svg></div></div>");
            double a = lens.Turn * Math.PI / 180;
            if (!isRound)
            {
                _b.Append($"<div class=chart-needle><svg width=120 height=120 style='transform:rotate({N(lens.Turn)}deg);position:absolute'><circle cx=60 cy=60 r=34 fill=none stroke='rgba(38,25,17,.8)' stroke-width=1.6 /><circle cx=60 cy=60 r=30 fill=none stroke='rgba(38,25,17,.8)' stroke-width=.8 /><path d='M60 16 L54 60 L66 60Z' fill='rgb(150,34,20)'/><path d='M60 100 L54 60 L66 60Z M88 60 L60 54 L60 66Z M32 60 L60 54 L60 66Z' fill='rgb(38,25,17)'/></svg>");
                _b.Append($"<div class='chart-needle-north fell' style='transform:translate({N(60 + Math.Sin(a) * 58)}px,{N(60 - Math.Cos(a) * 58)}px)'>N</div></div>");
            }
            _b.Append("</div>");

            bool Fits(GroundPoint at, string name, double top, double size)
            {
                lens.ToPoints(at.X, at.Z, out float x, out float y);
                string[] lines = name.Split('\n');
                return names.TryPut(x, y + top, lines.Max(l => l.Length) * size * 0.45, lines.Length * size * 1.2);
            }

            void Sign(ChartLens lens, double w, double h, GroundPoint at, string icon, double size, string name, bool isRound)
            {
                bool fits = name.Length > 0 && Fits(at, name, 15, 23);
                lens.ToPoints(at.X, at.Z, out float x, out float y);
                if (isRound ? Math.Sqrt(x * x + y * y) > w / 2 - 24 : Math.Abs(x) > w / 2 - 46 || Math.Abs(y) > h / 2 - 46) return;
                _b.Append($"<div class='chart-sign chart-place' style='transform:translate({N(w / 2 + x)}px,{N(h / 2 + y)}px)'>{Svg(icon, size, "rgb(38,25,17)")}{(fits ? $"<div class='chart-name fell'>{name.Replace("\n", "<br>")}</div>" : "")}</div>");
            }
        }

        private static int _depths;

        /// <summary>The triangles of the dark, filled in point by point as a graphics card would.</summary>
        private string DrawDepth(ChartLens lens, int width, int height)
        {
            var corners = new List<ChartDepth.Corner>();
            var order = new List<ushort>();
            ChartDepth.Lay(lens.Scale, corners, order);
            var strength = new float[width * height];
            var at = new (float X, float Y)[corners.Count];
            for (int i = 0; i < at.Length; i++) { lens.ToPoints(corners[i].X, corners[i].Z, out float x, out float y); at[i] = (x + width / 2f, y + height / 2f); }
            for (int t = 0; t < order.Count; t += 3)
            {
                (float X, float Y) a = at[order[t]], b = at[order[t + 1]], c = at[order[t + 2]];
                float area = (b.X - a.X) * (c.Y - a.Y) - (b.Y - a.Y) * (c.X - a.X);
                if (area <= 0) continue;
                int x0 = (int)Math.Max(0, Math.Ceiling(Math.Min(a.X, Math.Min(b.X, c.X)) - 0.5)), x1 = (int)Math.Min(width - 1, Math.Floor(Math.Max(a.X, Math.Max(b.X, c.X)) - 0.5));
                int y0 = (int)Math.Max(0, Math.Ceiling(Math.Min(a.Y, Math.Min(b.Y, c.Y)) - 0.5)), y1 = (int)Math.Min(height - 1, Math.Floor(Math.Max(a.Y, Math.Max(b.Y, c.Y)) - 0.5));
                for (int j = y0; j <= y1; j++)
                    for (int i = x0; i <= x1; i++)
                    {
                        // A little beside the middle, so that no point lies on the edge between two triangles.
                        float x = i + 0.507f, y = j + 0.511f, u = ((b.X - x) * (c.Y - y) - (b.Y - y) * (c.X - x)) / area, v = ((c.X - x) * (a.Y - y) - (c.Y - y) * (a.X - x)) / area, s = 1 - u - v;
                        if (u < 0 || v < 0 || s < 0) continue;
                        float k = corners[order[t]].Strength * u + corners[order[t + 1]].Strength * v + corners[order[t + 2]].Strength * s;
                        strength[j * width + i] = k + strength[j * width + i] * (1 - k);
                    }
            }
            var bytes = new byte[width * height * 4];
            for (int i = 0; i < strength.Length; i++) { bytes[i * 4] = 38; bytes[i * 4 + 1] = 25; bytes[i * 4 + 2] = 17; bytes[i * 4 + 3] = (byte)(Math.Min(1, strength[i]) * 255 + 0.5f); }
            string file = $"depth_{_depths++}.png";
            Program.Write(Path.Combine(_folder, file), bytes, width, height);
            return file;
        }

        private bool IsAt(Goal place) => Goal != null && Goal.At.DistanceTo(place.At) < 4;

        private static void Cling(ChartLens lens, double w, double h, double px, double pz, bool isRound, out double x, out double y)
        {
            lens.ToPoints(px, pz, out float right, out float down);
            double k = isRound ? Math.Min(1, (w / 2 - 17) / Math.Max(1, Math.Sqrt(right * right + down * down))) : Math.Min(1, Math.Min((w / 2 - 46) / Math.Max(1, Math.Abs(right)), (h / 2 - 46) / Math.Max(1, Math.Abs(down))));
            x = w / 2 + right * k; y = h / 2 + down * k;
        }

        /// <summary>The style sheet of Unity in the words of a browser.</summary>
        internal static string Css(string uss, string folder)
        {
            uss = Regex.Replace(uss, @"-unity-font-definition: url\(""([^""]+)\.ttf""\)", "font-family: '$1'");
            uss = Regex.Replace(uss, "-unity-text-align: (\\w+)-(\\w+)", "text-align: $2");
            uss = Regex.Replace(uss, "-unity-background-image-tint-color: rgb\\((\\d+), (\\d+), (\\d+)\\)", m => $"--tint: brightness({N((int.Parse(m.Groups[1].Value) + int.Parse(m.Groups[2].Value)) / 510.0)})");
            uss = Regex.Replace(uss, @"scale: 1 0\.67", "transform: scale(1, 0.67)");
            uss = Regex.Replace(uss, @"\bLabel \{", "label {");
            var b = new StringBuilder();
            foreach (string f in Directory.GetFiles(new Uri(folder).LocalPath, "*.ttf")) b.Append($"@font-face{{font-family:'{Path.GetFileNameWithoutExtension(f)}';src:url('{folder}/{Path.GetFileName(f)}')}}");
            b.Append("body{margin:0;background:#14110e;width:2560px;height:1440px;overflow:hidden;position:relative;zoom:1}div{display:flex;flex-direction:column;box-sizing:border-box;position:relative;min-width:0;min-height:0;border-style:solid;border-width:0;line-height:1.12;flex-shrink:0}svg{display:block}");
            b.Append(uss);
            b.Append(".root{width:2560px;height:1440px}.map-list{overflow:hidden;flex-basis:0}.chart{flex-basis:0}.small-map-ring>.chart{flex-basis:auto}.chart-place>svg{position:absolute}.gone{opacity:1}.map-goal,.map-hindrance,.ahead-text,.chart-name{display:block}");
            return b.ToString();
        }
    }
}

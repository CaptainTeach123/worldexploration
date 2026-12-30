using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using LongNight.Interface;
using LongNight.Rules;
using LongNight.Session;

namespace LongNight.MapPreview
{
    /// <summary>Paints every piece of the map and the empty sheets, and writes them as PNG.</summary>
    internal static class Program
    {
        private static void Main(string[] args)
        {
            if (args.Length > 1 && args[0] == "pack") { PackPreview.Write(args[1], args.Length > 2 ? args[2] : ""); return; }
            string folder = args.Length > 0 ? args[0] : "map-preview";
            Directory.CreateDirectory(folder);
            var map = new WorldMap();
            var known = new Discovery();
            // How far along the road the company has come. The whole of it by default.
            double come = args.Length > 1 ? double.Parse(args[1]) : map.Terrain.Road.Length;
            for (double s = 0; s <= come; s += 5) { RoadPoint p = map.Terrain.Road.At(s); known.Reveal(p.X, p.Z); }
            foreach (Landmark l in map.Landmarks) if (l.Along <= come) known.Reveal(l.X, l.Z);

            var painter = new ChartPainter(map);
            const int n = InkCanvas.Size;
            var bytes = new byte[n * n * 4];
            var clock = Stopwatch.StartNew();
            int count = 0;
            double city = 0;
            foreach (IEnumerable<ChartTile> all in new[] { ChartTile.City(), ChartTile.Country() })
            {
                foreach (ChartTile t in all)
                {
                    string file = Path.Combine(folder, $"{(t.IsCity ? "city" : "country")}_{t.Column}_{t.Row}.png");
                    File.Delete(file);
                    if (!painter.Paint(t, known, bytes, false)) continue;
                    count++;
                    Write(file, bytes, n, n);
                }
                if (city == 0) city = clock.Elapsed.TotalSeconds;
            }
            Console.WriteLine($"{count} pieces, the city in {city:0.0} s, all in {clock.Elapsed.TotalSeconds:0.0} s, with the writing of the files");
            var sheet = new byte[1280 * 800 * 4];
            Parchment.Sheet(sheet, 1280, 800);
            Write(Path.Combine(folder, "sheet.png"), sheet, 1280, 800);
            Parchment.Frame(sheet, 1280, 800);
            Write(Path.Combine(folder, "frame.png"), sheet, 1280, 800);
            var round = new byte[512 * 512 * 4];
            Parchment.Round(round, 512);
            Write(Path.Combine(folder, "round.png"), round, 512, 512);

            // Pages for a browser. Every picture is 2560 by 1440.
            string uss = args.Length > 2 ? args[2] : Path.Combine("..", "..", "Assets", "LongNight", "Game", "Interface", "Resources", "LongNight", "Interface", "Night.uss");
            uss = Path.GetFullPath(uss);
            string backdrop = args.Length > 3 ? args[3] : "";
            var goals = new Goals(map);
            Goal Stage(int i) { QuestState q = Expedition.StateAt(i, map); return goals.OfStage(i, q.Title, q.Target); }
            var spawn = new GroundPoint(Gravehaven.SpawnX, Gravehaven.SpawnZ);
            RoadPoint wood = map.Terrain.Road.At(1960);
            var there = new GroundPoint(wood.X, wood.Z);
            double north = Math.Atan2(wood.DirectionX, wood.DirectionZ);
            (string, double, double)[] mates = { ("Mara", -8, -30), ("Tobias", 60, -4) };
            new Page(map, known, folder) { At = spawn, Goal = goals.WayOut, IsPage = true, Errand = Stage(1), Quest = Expedition.Get(1).Title, Mates = mates, Hindrance = ChartWords.Gate(3) }.Write("page_city.html", uss);
            new Page(map, known, folder) { At = new GroundPoint(-70, -3), Yaw = Math.PI / 2, Goal = Stage(0), IsPage = true, Errand = Stage(0), Quest = Expedition.Get(0).Title, NorthUp = true }.Write("page_city_north.html", uss);
            new Page(map, known, folder) { At = there, Yaw = north, Goal = Stage(2), IsPage = true, Errand = Stage(2), Quest = Expedition.Get(2).Title }.Write("page_country.html", uss);
            new Page(map, known, folder) { At = new GroundPoint(20, -2300), Yaw = Math.PI, Goal = Stage(4), IsPage = true, Errand = Stage(4), Quest = Expedition.Get(4).Title, NorthUp = true, Zoom = 0.32 }.Write("page_far.html", uss);
            new Page(map, known, folder) { At = spawn, Goal = goals.WayOut, IsPage = true, Errand = Stage(1), Quest = Expedition.Get(1).Title, Zoom = 0.75 }.Write("page_depth.html", uss);
            new Page(map, known, folder) { At = new GroundPoint(20, -2300), Yaw = Math.PI, Goal = Stage(4), IsPage = true, Errand = Stage(4), Quest = Expedition.Get(4).Title, NorthUp = true, Zoom = 0.17 }.Write("page_whole.html", uss);
            new Page(map, known, folder) { At = spawn, Goal = Stage(4), IsPage = true, Errand = Stage(4), Quest = Expedition.Get(4).Title, Interface = 1.4 }.Write("page_city_large.html", uss);
            new Page(map, known, folder) { At = spawn, Goal = goals.WayOut, Mates = mates, Backdrop = backdrop, Hindrance = ChartWords.Gate(-4) }.Write("small_city.html", uss);
            new Page(map, known, folder) { At = there, Yaw = north, Goal = Stage(2), Large = true, Backdrop = backdrop }.Write("small_country.html", uss);
        }

        internal static void Write(string file, byte[] rgba, int width, int height)
        {
            using FileStream f = File.Create(file);
            f.Write(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 });
            var head = new byte[13];
            Big(head, 0, width); Big(head, 4, height); head[8] = 8; head[9] = 6;
            Part(f, "IHDR", head);
            using var packed = new MemoryStream();
            using (var z = new ZLibStream(packed, CompressionLevel.Fastest, true))
                for (int j = 0; j < height; j++) { z.WriteByte(0); z.Write(rgba, j * width * 4, width * 4); }
            Part(f, "IDAT", packed.ToArray());
            Part(f, "IEND", Array.Empty<byte>());
        }

        private static void Big(byte[] b, int at, int v) { b[at] = (byte)(v >> 24); b[at + 1] = (byte)(v >> 16); b[at + 2] = (byte)(v >> 8); b[at + 3] = (byte)v; }

        private static void Part(Stream f, string name, byte[] data)
        {
            var four = new byte[4];
            Big(four, 0, data.Length); f.Write(four);
            var all = new byte[data.Length + 4];
            for (int i = 0; i < 4; i++) all[i] = (byte)name[i];
            data.CopyTo(all, 4);
            f.Write(all);
            uint crc = 0xffffffff;
            foreach (byte b in all) { crc ^= b; for (int k = 0; k < 8; k++) crc = (crc & 1) != 0 ? 0xedb88320 ^ (crc >> 1) : crc >> 1; }
            Big(four, 0, (int)~crc); f.Write(four);
        }
    }
}

#nullable enable
using System;
using System.Globalization;
using System.IO;
using System.Numerics;
using LongNight.Motion;
using LongNight.Motion.Tests;

// Strips <file> <kind> <weapon or -> <script> [frames per second] [seed] [trade] [slope]
string file = args[0], kind = args[1]; string? weapon = args[2] == "-" ? null : args[2]; float fps = args.Length > 4 ? float.Parse(args[4], CultureInfo.InvariantCulture) : 60; int seed = args.Length > 5 ? int.Parse(args[5]) : 1;
Hill? hill = args.Length > 7 ? new Hill { Slope = float.Parse(args[7], CultureInfo.InvariantCulture) } : null;
var stage = new Stage(kind, weapon, seed, hill); if (stage.Figure is Humanoid h0 && args.Length > 6) h0.Trade = args[6];
using var w = new BinaryWriter(File.Create(file)); int frames = 0, joints = stage.Figure.Bones.P.Length;
w.Write(joints); w.Write(weapon ?? (kind == "saint" ? "crook" : "")); w.Write(fps);
void V(Vector3 v) { w.Write(v.X); w.Write(v.Y); w.Write(v.Z); }
void Q(Quaternion q) { w.Write(q.X); w.Write(q.Y); w.Write(q.Z); w.Write(q.W); }
stage.Run(args[3], 1 / fps, s =>
{
    IFigure f = s.Figure; V(s.Now.Place); w.Write(f.Facing); w.Write(s.Now.ActTime); w.Write(s.Now.Act);
    for (int j = 0; j < joints; j++) { V(f.Bones.P[j]); Q(f.Bones.R[j]); }
    var h = f as Humanoid; Held a = h?.Weapon ?? default, b = h?.Lantern ?? default; w.Write(a.Shown); V(a.Place); Q(a.Turn); w.Write(b.Shown); V(b.Place); Q(b.Turn); frames++;
});
Console.WriteLine($"{frames} frames");

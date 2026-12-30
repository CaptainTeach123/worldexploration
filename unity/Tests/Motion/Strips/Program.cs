#nullable enable
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Numerics;
using LongNight.Motion;
using LongNight.Motion.Tests;

// Film strips of the motion system. Each line of the input is one row of the picture:
//   <kind> <weapon or -> | <script> | <first:last:count or time,time> | <iso, near, side or front> <turn in degrees> [seed=1 fps=60 slope=0 trade=smith travel=1 wide=1 light=1 smoke=0.6 eyes=1]
// The shadow of the Professor is drawn when the script turns her into it, and light=0.3 shows it at night.
// Usage: Strips <folder of meshes> <picture.ppm> [size of a column in pixels] < rows
// With --frames <file> before everything else it writes the frames of the first row for tools/unity/strip.py instead.
// With --clip <motion.bytes> before everything else a row is a recorded clip as it lies in the file: <kind> <clip> | | <first:last:count> | <view> <turn>
ClipSet[]? raw = null; if (args[0] == "--clip") { raw = ClipSet.ReadAll(File.ReadAllBytes(args[1])); args = args[2..]; }
// With --read <motion.bytes> <kind> <clip> <frames a second> it prints a clip in the numbers of a Key, so that a blow can be written after it.
if (args[0] == "--read") { Read(args[1], args[2], args[3], float.Parse(args[4], CultureInfo.InvariantCulture)); return; }
// With --bend <joint> it prints how far a joint leans forward in every frame of the rows.
string? bend = null; if (args[0] == "--bend") { bend = args[1]; args = args[2..]; }
string? frames = null; if (args[0] == "--frames") { frames = args[1]; args = args[2..]; }
float N(string s) => float.Parse(s, CultureInfo.InvariantCulture); string folder = args[0]; int size = args.Length > 2 ? int.Parse(args[2]) : 230; var soups = new Dictionary<string, Soup>(); Soup Get(string n) => soups.TryGetValue(n, out Soup? s) ? s : soups[n] = new Soup(Path.Combine(folder, n + ".mesh"));
int row = 0;
for (string? line; (line = Console.ReadLine()) != null;)
{
    if (line.Trim() == "") continue; string[] part = line.Split('|', StringSplitOptions.TrimEntries), who = part[0].Split(' '), view = part[3].Split(' '); var set = view.Skip(2).ToDictionary(v => v.Split('=')[0], v => v.Split('=')[1]); float Set(string k, float d) => set.TryGetValue(k, out string? v) ? N(v) : d;
    string? weapon = raw != null || who[1] == "-" ? null : who[1]; float fps = Set("fps", 60), slope = Set("slope", 0); var stage = new Stage(who[0], weapon, (int)Set("seed", 1), slope != 0 ? new Hill { Slope = slope } : null); if (stage.Figure is Humanoid h0 && set.TryGetValue("trade", out string? trade)) h0.Trade = trade;
    Skeleton rig = stage.Figure.Bones.Rig; float tall = rig.Height; int joints = rig.Joints.Length; var shots = new List<(Vector3 Place, float Face, Vector3[] P, Quaternion[] R, Held Weapon, Held Lamp, string Act, float T, (Held H, string N)[] More)>(); var gloom = new List<float>();
    if (raw != null)
    {
        Clip c = raw[0][who[1]]; var pose = new Pose(raw[0].Joints.Length + 1); Solver b = stage.Figure.Bones; Console.WriteLine($"{c.Name} {c.Seconds:0.00} s");
        for (float t = 0; t <= c.Seconds; t += 1 / fps) { c.Sample(t, pose); b.Load(pose); for (int j = b.Core; j < b.P.Length; j++) b.Follow(j); shots.Add((Vector3.Zero, 0, (Vector3[])b.P.Clone(), (Quaternion[])b.R.Clone(), default, default, "", t, Array.Empty<(Held, string)>())); }
    }
    else stage.Run(part[1], 1 / fps, s => { var h = s.Figure as Humanoid; gloom.Add(s.Now.Shade); shots.Add((s.Now.Place, s.Figure.Facing, (Vector3[])s.Figure.Bones.P.Clone(), (Quaternion[])s.Figure.Bones.R.Clone(), h?.Weapon ?? default, h?.Lantern ?? default, s.Now.Act, s.Now.ActTime, h == null ? Array.Empty<(Held, string)>() : new[] { (h.Prop, h.PropName), (h.Other, h.OtherName), (h.Sheath, h.SheathName), (h.Strap, "strap_" + who[0]), (h.Lantern, h.LanternName) })); });
    if (bend != null) { int j = rig.Of(bend); foreach (var q in shots) { Quaternion by = q.R[j] * Quaternion.Conjugate(rig.Joints[j].Rotation); Vector3 up = Vector3.Transform(Vector3.UnitY, by), ahead = Vector3.Transform(Vector3.UnitZ, by); Console.WriteLine($"{q.Act} {q.T:0.000}: up {up.X:0.00} {up.Y:0.00} {up.Z:0.00}, ahead {ahead.X:0.00} {ahead.Y:0.00} {ahead.Z:0.00}, at {q.P[j].X:0.00} {q.P[j].Y:0.00} {q.P[j].Z:0.00}"); } continue; }
    if (frames != null) { Write(frames, weapon ?? (who[0] == "saint" ? "crook" : ""), fps, shots); return; }
    bool fiend = FiendForm.Is(who[0]); Soup body = Get(fiend ? rig.Name : who[0]);
    float[] when; if (part[2].Contains(':')) { float[] q = part[2].Split(':').Select(N).ToArray(); when = Enumerable.Range(0, (int)q[2]).Select(i => q[0] + (Math.Min(q[1], shots.Count / fps) - q[0]) * i / Math.Max(1, q[2] - 1)).ToArray(); } else when = part[2].Split(',').Select(N).ToArray();
    float wide = Set("wide", 1) * tall * (view[0] == "iso" ? 1.5f : view[0] == "near" ? 1.05f : 1.25f), pitch = (view[0] == "iso" ? 42 : view[0] == "near" ? 14 : 6) * MathF.PI / 180, turn = N(view[1]) * MathF.PI / 180, unit = stage.Figure is Humanoid hh ? hh.Stature / 1.86f : 1; int height = (int)(size * tall * (view[0] == "iso" ? 1.45f : 1.25f) / wide);
    var picture = new Picture(size * when.Length, height, new Vector3(0, tall * (view[0] == "iso" ? 0.38f : 0.5f), 0), pitch, wide * when.Length, wide * when.Length * 1.1f + tall * 2) { Light = Set("light", 1) }; Vector3 origin = shots[Math.Min(shots.Count - 1, Math.Max(0, (int)MathF.Round(when[0] * fps) - 1))].Place;
    for (int c = 0; c < when.Length; c++)
    {
        var s = shots[Math.Min(shots.Count - 1, Math.Max(0, (int)MathF.Round(when[c] * fps) - 1))]; Quaternion face = Turn.Yaw(s.Face + turn); Vector3 at = new Vector3(-(c - (when.Length - 1) / 2f) * wide, 0, 0); if (Set("travel", 0) > 0) at += Vector3.Transform(s.Place - origin, Turn.Yaw(turn));
        var skin = new Matrix4x4[joints]; for (int j = 0; j < joints; j++) { Quaternion q = Quaternion.Normalize(s.R[j] * Quaternion.Conjugate(rig.Joints[j].Rotation)); skin[j] = Matrix4x4.CreateFromQuaternion(q); Vector3 t = s.P[j] - Vector3.Transform(rig.Joints[j].Position, q); skin[j].M41 = t.X; skin[j].M42 = t.Y; skin[j].M43 = t.Z; }
        var p = new Vector3[body.Count]; for (int i = 0; i < p.Length; i++) { Vector3 v = Vector3.Zero; for (int k = 0; k < 4; k++) { float w = body.Weight[i * 4 + k]; if (w > 0) v += Vector3.Transform(body.Place[i], skin[body.Joint[i * 4 + k]]) * w; } p[i] = Vector3.Transform(v, face) + at; }
        int shot = shots.IndexOf(s); Gloom? g = null; Vector4 eyes = stage.Figure is Humanoid her ? Style.Of(who[0], 0).Eyes : default; if (gloom.Count > shot && gloom[shot] > 0) { int hd = rig.Of("Head"); Vector3 Eye(float side) => Vector3.Transform(Vector3.Transform(new Vector3(side * eyes.X, eyes.Y, eyes.Z), skin[hd]), face) + at; g = new Gloom(folder) { Share = gloom[shot], Height = tall * 1.32f, Clock = shot / fps, At = at, Eye = Math.Max(1e-3f, eyes.W), Left = Eye(-1), Right = Eye(1) }; }
        if (fiend)
        {
            FiendForm form = FiendForm.Of(who[0]); int hd = rig.Of("Head"); FiendForm.TryEyes(rig.Name, out (Vector3 A, Vector3 B) sockets); Vector3 Shine(Vector3 v) => Vector3.Transform(Vector3.Transform(rig.Joints[hd].Position + v, skin[hd]), face) + at; bool own = Array.IndexOf(form.Models, rig.Name) >= 0;
            g = new Gloom(folder) { Share = Set("smoke", own ? form.Smoke : 0), Clock = shot / fps, At = at, Eye = Set("eyes", s.Act.StartsWith("dead") && s.T > 0.3f ? 0 : 1) * form.EyeSize * 0.62f, Left = Shine(sockets.A), Right = Shine(sockets.B) };
        }
        picture.Add(p, body, g, true); void Thing(Held h, string n, float k) { if (!h.Shown) return; Soup m = Get(n); picture.Add(m.Place.Select(v => Vector3.Transform(Vector3.Transform(v * k, h.Turn) + h.Place, face) + at).ToArray(), m, g); }
        if (s.Weapon.Shown) Thing(s.Weapon, weapon ?? (who[0] == "saint" ? "crook" : stage.Now.Prop ?? "broom"), unit); foreach ((Held held, string name) in s.More) if (held.Shown && File.Exists(Path.Combine(folder, name + ".mesh"))) Thing(held, name, name.StartsWith("strap") ? 1 : held.Equals(s.More[2].H) ? unit : 1);
    }
    picture.Save(row == 0 ? args[1] : args[1].Replace(".ppm", $".{row}.ppm"), 0.5f * Math.Max(1, MathF.Round(tall / 1.8f))); row++;
}

static void Write(string file, string weapon, float fps, List<(Vector3 Place, float Face, Vector3[] P, Quaternion[] R, Held Weapon, Held Lamp, string Act, float T, (Held H, string N)[] More)> shots)
{
    using var w = new BinaryWriter(File.Create(file)); w.Write(shots[0].P.Length); w.Write(weapon); w.Write(fps);
    void V(Vector3 v) { w.Write(v.X); w.Write(v.Y); w.Write(v.Z); } void Q(Quaternion q) { w.Write(q.X); w.Write(q.Y); w.Write(q.Z); w.Write(q.W); }
    foreach (var s in shots) { V(s.Place); w.Write(s.Face); w.Write(s.T); w.Write(s.Act); for (int j = 0; j < s.P.Length; j++) { V(s.P[j]); Q(s.R[j]); } foreach (Held h in new[] { s.Weapon, s.Lamp }) { w.Write(h.Shown); V(h.Place); Q(h.Turn); } }
}

static void Read(string file, string kind, string name, float fps)
{
    ClipSet set = ClipSet.ReadAll(File.ReadAllBytes(file))[0]; Clip c = set[name]; var h = (Humanoid)Library.Make(kind); Solver b = h.Bones; Skeleton rig = b.Rig; float tall = h.Stature; var pose = new Pose(set.Joints.Length + 1); Vector3 stand = rig.Joints[0].Position / tall, left0 = default;
    string E(string joint) { int j = rig.Of(joint); Quaternion q = Quaternion.Normalize(b.R[j] * Quaternion.Conjugate(rig.Joints[j].Rotation)); Vector3 up = Vector3.Transform(Vector3.UnitY, q), ahead = Vector3.Transform(Vector3.UnitZ, q); float turn = MathF.Atan2(ahead.X, ahead.Z); Vector3 u = Vector3.Transform(up, Quaternion.CreateFromAxisAngle(Vector3.UnitY, -turn)); return $"{MathF.Atan2(u.Z, u.Y),5:0.00} {turn,5:0.00} {MathF.Asin(Math.Clamp(-u.X, -1, 1)),5:0.00}"; }
    string V(Vector3 v) => $"{v.X,5:0.00} {v.Y,5:0.00} {v.Z,5:0.00}"; Console.WriteLine($"{name}, {c.Seconds:0.00} s: time | hips | hip bend turn tilt | chest | head | right palm | left palm | left foot x z height turn | right foot");
    for (float t = 0; t <= c.Seconds + 1e-3f; t += 1 / fps)
    {
        c.Sample(t, pose); b.Load(pose); Vector3 hips = b.P[0] / tall - stand; Vector3 palm = new Vector3(0, 0.047f, 0.016f) * tall; string Foot(string side) { Vector3 f = b.P[rig.Of(side + "Foot")] / tall, d = b.P[rig.Of(side + "ToeBase")] / tall - f; return $"{f.X,5:0.00} {f.Z,5:0.00} {f.Y,5:0.00} {MathF.Atan2(d.X, d.Z),5:0.00}"; }
        Console.WriteLine($"{t,5:0.00} | {V(hips)} | {E("Hips")} | {E("Spine")} | {E("Head")} | {V(b.At(rig.Of("RightHand"), palm) / tall)} | {V(b.At(rig.Of("LeftHand"), palm) / tall)} | {Foot("Left")} | {Foot("Right")}");
    }
}

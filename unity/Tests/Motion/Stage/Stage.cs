#nullable enable
using System;
using System.Collections.Generic;
using System.IO;
using System.Numerics;
using LongNight.Motion;
using LongNight.Rules;

namespace LongNight.Motion.Tests
{
    /// <summary>Finds the real skeletons and clips, which the exporter made.</summary>
    public static class Library
    {
        public static readonly string Root = Find();
        private static string Characters => Path.Combine(Root, "unity/Assets/LongNight/Art/Characters");
        public static readonly Dictionary<string, Skeleton> Rigs = Skeleton.ReadAll(File.ReadAllText(Path.Combine(Characters, "rigs.json")));
        public static readonly ClipSet[] Clips = ClipSet.ReadAll(File.ReadAllBytes(Path.Combine(Characters, "motion.bytes")));

        private static string Find()
        {
            string? d = Directory.Exists("unity/Assets") ? Directory.GetCurrentDirectory() : AppContext.BaseDirectory;
            while (d != null && !Directory.Exists(Path.Combine(d, "unity/Assets"))) d = Path.GetDirectoryName(d);
            return d ?? throw new DirectoryNotFoundException("unity/Assets");
        }
        public static IFigure Make(string kind, int seed = 1) => Figures.Make(kind, seed, Rigs, Clips);
    }

    /// <summary>Uneven ground, or none.</summary>
    public sealed class Hill : IGround
    {
        public float Slope, Steps;
        public float Height(float x, float z, float near) => Slope * z + (Steps > 0 ? (float)Math.Floor(z / 0.35f) * Steps : 0);
    }

    /// <summary>
    /// A small stage. It moves an actor as the rules do, with the same speeds, lunges and dodges, and lets the motion
    /// system answer. A script is a list of commands separated by commas, each with its length in seconds:
    /// <c>go 3.4@90 1.5</c> travels at 3.4 m/s towards 90 degrees, <c>face 0</c>, <c>light1</c>, <c>heavy</c>, <c>dodge@180</c>, <c>wait 1</c>,
    /// <c>act stare 2</c>, <c>turn_shadow</c>, <c>on lantern</c>, <c>on shadow</c>, <c>off alert</c>, <c>hurt 0.3@90</c>.
    /// </summary>
    public sealed class Stage
    {
        public readonly IFigure Figure; public readonly string Kind; public readonly Hill? Ground; public ActorFrame Now;
        public float Time { get; private set; }
        private float _speed, _way, _face; private Vector3 _v; private bool _strafes;

        public Stage(string kind, string? weapon = null, int seed = 1, Hill? ground = null)
        {
            Kind = kind; Figure = Library.Make(kind, seed); Ground = ground;
            Now = new ActorFrame { Act = "move", Weapon = weapon, Health = 1, Place = new Vector3(3, 0, 5) };
        }

        /// <summary>Lengths of the acts of the player whose lengths are not in the table of weapons.</summary>
        private static float Seconds(string act) => act switch { "dodge" => 0.42f, "stagger" => 0.45f, "block" => 1.2f, "down" => 3, "dead" => 4, Arts.Cast => Arts.CastSeconds, Arts.TurnShadow => Arts.TurnSeconds, Arts.TurnLight => Arts.TurnSeconds, _ => 1 };

        public void Run(string script, float dt, Action<Stage>? each = null)
        {
            foreach (string line in script.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            {
                string[] w = line.Split(' ', StringSplitOptions.RemoveEmptyEntries); float N(int i, float other) => w.Length > i ? float.Parse(w[i].Split('@')[0], System.Globalization.CultureInfo.InvariantCulture) : other; float Way(string s, float other) => s.Contains('@') ? float.Parse(s.Split('@')[1], System.Globalization.CultureInfo.InvariantCulture) * Turn.Pi / 180 : other;
                switch (w[0].Split('@')[0])
                {
                    case "go": _strafes = false; _speed = N(1, 3.4f); _way = Way(w[1], _way); Play("move", N(2, 1), dt, each); break;
                    case "strafe": _strafes = true; _speed = N(1, 1.7f); _way = Way(w[1], _way); Play("move", N(2, 1), dt, each); break;
                    case "wait": _speed = 0; Play("move", N(1, 1), dt, each); break;
                    case "face": _face = N(1, 0) * Turn.Pi / 180; _strafes = true; break;
                    case "on": case "off": bool on = w[0] == "on"; if (w[1] == "lantern") Now.Lantern = on; else if (w[1] == "alert") Now.Alert = on; else if (w[1] == "talk") Now.Talking = on; else if (w[1] == "crouch") Now.Crouching = on; else if (w[1] == "shadow") Now.Shade = on ? 1 : 0; else if (w[1] == "hook") Now.HookOut = on; else if (w[1] == "taut") Now.HookTaut = on; else if (w[1] == "press") Now.Press = on ? N(2, 1) : 0; break;
                    case "look": Now.HasLookAt = true; Now.LookAt = Now.Place + Vector3.Transform(new Vector3(0, N(2, 1.6f), 4), Turn.Yaw(N(1, 0) * Turn.Pi / 180)); break;
                    case "wear": ((Humanoid)Figure).Wears = w.Length > 1 ? w[1] : ""; break;
                    case "sign": Now.Sign = w[1]; Now.SignTime = 0; break;
                    case "bear": Now.Carriage = (Carriage)Enum.Parse(typeof(Carriage), w[1], true); break;
                    case "prop": Now.Prop = w.Length > 1 ? w[1] : null; break;
                    case "hurt": Figure.Hurt(Vector3.Transform(Vector3.UnitZ, Turn.Yaw(Way(w[1], 0) + Now.Yaw)), N(1, 0.4f)); Now.Health = Math.Max(0.01f, Now.Health - 0.1f); break;
                    case "act": if (!w[1].StartsWith("block")) _speed = N(3, 0); Play(w[1], N(2, Beastly(w[1]) ? BeastTimes.Of(w[1]).X + BeastTimes.Of(w[1]).Y + BeastTimes.Of(w[1]).Z : Seconds(w[1])), dt, each); break;
                    case "dodge": _dodge = Way(w[0], 0) + Now.Yaw; Play("dodge", 0.42f, dt, each); break;
                    default: Play(w[0], w.Length > 1 ? N(1, 1) : Arsenal.IsBlow(Now.Weapon, w[0]) ? (float)Arsenal.AttackOf(Now.Weapon!, w[0]).Length : Seconds(w[0]), dt, each); break;
                }
            }
        }
        private static bool Beastly(string act) { foreach (string k in BeastTimes.Known) if (k == act) return true; return false; }
        private float _dodge;

        private void Play(string act, float seconds, float dt, Action<Stage>? each)
        {
            float t = 0; bool walks = act == "move" || act == "walk" || act == "run" || act == "crouch" || act == "stare" || act == "creep" || act == "press" || act == "spent" || act == "dart"; if (walks && act == Now.Act) t = Now.ActTime; float end = t + seconds; Now.Act = act;
            Attack? attack = Arsenal.IsBlow(Now.Weapon, act) ? Arsenal.AttackOf(Now.Weapon!, act) : null; Vector3 lunge = act is "hound_pounce" or "hound_course" ? new Vector3(0, 0, act == "hound_pounce" ? 9 : 16) : Vector3.Zero;
            while (t < end - 1e-4f)
            {
                t += dt; Time += dt; if (act == Arts.TurnShadow) Now.Shade = Turn.Clamp(t / Arts.TurnSeconds); else if (act == Arts.TurnLight) Now.Shade = 1 - Turn.Clamp(t / Arts.TurnSeconds); float rate = 14; Vector3 want = walks || act == "block" || act == "haul" ? Vector3.Transform(new Vector3(0, 0, act == "block" ? Math.Min(_speed, 1.5f) : _speed), Turn.Yaw(_way)) : Vector3.Zero;
                if (act == "dodge") { want = Vector3.Transform(new Vector3(0, 0, 8.2f * (1 - Turn.Clamp(t / 0.42f) * 0.7f)), Turn.Yaw(_dodge)); rate = 60; }
                else if (attack != null) want = Vector3.Transform(new Vector3(0, 0, t > attack.Windup * 0.55 && t < attack.Windup + attack.Active ? (float)attack.Lunge * 2.1f : 0), Turn.Yaw(Now.Yaw));
                else if (lunge != Vector3.Zero) { Vector3 times = BeastTimes.Of(act); want = t > times.X && t < times.X + times.Y ? Vector3.Transform(lunge / times.Y, Turn.Yaw(Now.Yaw)) : Vector3.Zero; rate = 90; }
                _v += (want - _v) * Turn.Pull(rate, dt); if (_v.Length() < 0.005f) _v = Vector3.Zero;
                if (walks && !_strafes && _speed > 0.05f) Now.Yaw = Turn.Wrap(Now.Yaw + Turn.Wrap(_way - Now.Yaw) * Turn.Pull(11, dt)); else if (_strafes) Now.Yaw = Turn.Wrap(Now.Yaw + Turn.Wrap(_face - Now.Yaw) * Turn.Pull(11, dt));
                Vector3 place = Now.Place + _v * dt; place.Y = Ground?.Height(place.X, place.Z, 0) ?? 0; Now.Place = place; Now.Velocity = _v; Now.ActTime = t; Now.SignTime += dt;
                Figure.Update(Now, dt, Ground); each?.Invoke(this);
            }
        }
    }
}

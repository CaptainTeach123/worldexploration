#nullable enable
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using LongNight.ClipAudit;
using LongNight.Motion;
using LongNight.Rules;

// Perform <out folder> <art folder> <kind:weapon or -:lantern 0 or 1:programme:seed> [more]
string art = args[1]; Dictionary<string, Skeleton> rigs = Skeleton.ReadAll(File.ReadAllText(Path.Combine(art, "Art/Characters/rigs.json"))); ClipSet[] clips = ClipSet.ReadAll(File.ReadAllBytes(Path.Combine(art, "Art/Characters/motion.bytes")));
foreach (string job in args.Skip(2))
{
    string[] j = job.Split(':'); string kind = j[0]; string? weapon = j[1] == "-" ? null : j[1]; string programme = j[3]; string? prop = null; if (programme == "work") { prop = weapon == "pole" ? "lamp_pole" : weapon; weapon = null; } int seed = int.Parse(j[4]);
    var floor = new Floor { Slope = programme == "uphill" ? 0.35f : programme == "downhill" ? -0.35f : 0, Step = programme == "steps" ? 0.16f : 0 };
    IFigure figure; try { figure = Figures.Make(kind, seed, rigs, clips); } catch (Exception e) { Console.WriteLine($"{job} cannot move yet: {e.Message}"); continue; }
    string file = Path.Combine(args[0], job.Replace(':', '_')); using var to = new BinaryWriter(File.Create(file + ".bin"));
    var a = new Actor(figure, kind, weapon, floor, to) { Lantern = j[2] == "1", Prop = prop };
    switch (programme)
    {
        case "travel": Programmes.Travel(a); break;
        case "fight": Programmes.Fight(a); break;
        case "cuts": Programmes.Cuts(a, weapon != null); break;
        case "life": Programmes.Life(a, figure as Humanoid); break;
        case "work": Programmes.Work(a, prop); break;
        case "beast": Programmes.Beast(a, kind); break;
        default: Programmes.Terrain(a, weapon != null); break;
    }
    File.WriteAllLines(file + ".txt", a.Scenes); Console.WriteLine($"{job} {a.Frames} frames");
}

namespace LongNight.ClipAudit
{
    /// <summary>What the audit makes characters do.</summary>
    public static class Programmes
    {
        private static readonly float[] Speeds = { 1.3f, 1.7f, 3.4f, 5.7f };

        public static void Travel(Actor a)
        {
            a.Scene("stand").Hold(3);
            for (int alert = 0; alert < 2; alert++)
            {
                a.Alert = alert == 1; string on = alert == 1 ? "alert " : ""; a.Scene(on + "stand").Hold(2);
                foreach (float v in Speeds)
                {
                    a.Speed = v; string at = $"{on}{v:0.0} m/s"; a.Scene(at + " start and go").Hold(1.6);
                    foreach (int turn in new[] { 45, -45, 90, -90, 180, 135, -180 }) { a.Way += turn; a.Aim = a.Way; a.Scene($"{at} turn").Hold(0.7); }
                    a.Speed = 0; a.Scene(at + " stop").Hold(0.9);
                    foreach (int turn in new[] { 90, -90, 180 }) { a.Way += turn; a.Aim = a.Way; a.Speed = v; a.Scene(at + " start sideways").Hold(0.35); a.Speed = 0; a.Scene(at + " stop at once").Hold(0.35); }
                }
                // Up and down through all speeds.
                foreach (float v in new[] { 1.7f, 3.4f, 5.7f, 3.4f, 1.7f, 5.7f, 1.7f, 0 }) { a.Speed = v; a.Scene(on + "change of speed").Hold(0.6); }
                a.Speed = 3.4f; a.Scene(on + "jump").Hold(0.5); a.Press(Buttons.Jump, 1); a.Speed = 0; a.Press(Buttons.Jump, 1.2);
            }
            a.Alert = false; a.Crouching = true; a.Scene("crouch").Hold(1.5); a.Crouching = false; a.Scene("put away").Hold(3); a.Speed = 3.4f; a.Scene("put away, going").Hold(2); a.Speed = 5.7f; a.Hold(2); a.Speed = 0; a.Scene("put away").Hold(1.5);
        }

        public static void Fight(Actor a)
        {
            a.Scene("put away").Hold(1); a.Scene("drawn in a hurry").Press(Buttons.Light, 1); a.Alert = true; a.Scene("on guard").Hold(3);
            foreach (float look in new[] { 60f, -60f, 0f }) { a.Look = look; a.Scene("on guard, looking aside").Hold(1); }
            a.Look = float.NaN;
            for (int again = 0; again < 4; again++)
            {
                a.Scene("light").Press(Buttons.Light, 1.6); a.Scene("light twice").Press(Buttons.Light, 0.55).Press(Buttons.Light, 1.5); a.Scene("heavy").Press(Buttons.Heavy, 2.2);
                foreach (float v in new[] { 1.7f, 3.4f, 5.7f }) { a.Speed = v; a.Scene("light, going").Hold(0.7); a.Press(Buttons.Light, 0.9); a.Press(Buttons.Light, 0.45).Press(Buttons.Light, 0.9); a.Scene("heavy, going").Press(Buttons.Heavy, 1.8); }
                a.Speed = 0; a.Scene("blow and turn").Hold(0.3); a.Aim += 120; a.Press(Buttons.Light, 0.8); a.Aim -= 170; a.Press(Buttons.Heavy, 1.8); a.Aim = a.Way;
            }
            a.Scene("block").Hold(1.5, Buttons.Block); a.Speed = 1.5f;
            for (int d = 0; d < 360; d += 45) { a.Way = a.Aim + d; a.Scene("block, going").Hold(0.9, Buttons.Block); }
            a.Speed = 0; a.Aim += 90; a.Scene("block and turn").Hold(0.8, Buttons.Block); a.Aim -= 180; a.Hold(0.8, Buttons.Block); a.Way = a.Aim;
            for (int from = 0; from < 360; from += 90) { a.Scene("stagger").Force(ActionId.Stagger, 0.9, from); a.Hold(0.5, Buttons.Block); a.Scene("stagger from block").Force(ActionId.Stagger, 0.7, from); }
            for (int d = 0; d < 360; d += 45) { a.Way = a.Aim + d; a.Speed = 3.4f; a.Scene("dodge").Press(Buttons.Dodge, 0.42); a.Speed = d % 90 == 0 ? 3.4f : 0; a.Scene("after a dodge").Hold(0.6); a.Aim = a.Way; a.Hold(0.3); }
            a.Speed = 0; a.Scene("dodge").Press(Buttons.Dodge, 1); a.Alert = false; a.Scene("sheathing").Hold(8);
        }

        /// <summary>Every act followed by every other, cut off early, as far as the rules allow it.</summary>
        public static void Cuts(Actor a, bool armed)
        {
            var acts = new List<string> { "stand", "walk", "run", "sprint", "dodge", "back", "stagger", "down", "talk", "gather" }; if (armed) acts.AddRange(new[] { "light", "chain", "heavy", "block", "guard" }); int n = acts.Count;
            // A tour that takes every ordered pair once.
            var left = Enumerable.Range(0, n).Select(i => new Stack<int>(Enumerable.Range(1, n - 1).Select(k => (i + k) % n))).ToArray(); var tour = new List<int>(); var path = new Stack<int>(); path.Push(0);
            while (path.Count > 0) { int at = path.Peek(); if (left[at].Count > 0) path.Push(left[at].Pop()); else tour.Add(path.Pop()); }
            tour.Reverse(); string before = "stand"; int count = 0;
            foreach (int i in tour)
            {
                string act = acts[i]; a.Scene($"{before} to {act}"); double t = 0.35 + 0.1 * (count++ % 3); a.Alert = act == "guard" || act != "stand" && act != "talk" && act != "gather" && a.Alert; a.Talking = act == "talk"; a.Speed = 0;
                switch (act)
                {
                    case "stand": case "guard": a.Hold(t); break;
                    case "walk": a.Speed = 1.7f; a.Way += 40; a.Aim = a.Way; a.Hold(t); break;
                    case "run": a.Speed = 3.4f; a.Way -= 60; a.Aim = a.Way; a.Hold(t); break;
                    case "sprint": a.Speed = 5.7f; a.Hold(t); break;
                    case "dodge": a.Speed = 3.4f; a.Press(Buttons.Dodge, 0.45); break;
                    case "back": a.Press(Buttons.Dodge, 0.45); break;
                    case "stagger": a.Force(ActionId.Stagger, t, count * 77); break;
                    case "down": a.Force(ActionId.Down, 0.9 + t); a.Stand(); break;
                    case "talk": a.Do("talk", t); break;
                    case "gather": a.Do("gather", t * 2); break;
                    case "light": a.Press(Buttons.Light, t + 0.1); break;
                    case "chain": a.Press(Buttons.Light, 0.5); a.Press(Buttons.Light, t + 0.1); break;
                    case "heavy": a.Press(Buttons.Heavy, t * 2); break;
                    case "block": a.Hold(t, Buttons.Block); break;
                }
                before = act;
            }
        }

        public static void Life(Actor a, Humanoid? h)
        {
            a.Scene("rest").Hold(20); a.Talking = true; foreach (float look in new[] { float.NaN, 70, -70, 0 }) { a.Look = look; a.Scene("talk").Do("talk", 5); }
            a.Talking = false; a.Look = float.NaN;
            foreach (float turn in new[] { 90, -90, 180, 30 }) { a.Aim += turn; a.Way = a.Aim; a.Scene("turn on the spot").Do("move", 1.2); }
            foreach (float v in new[] { 0.6f, 1.1f, 1.7f, 2.4f, 3.4f }) { a.Scene($"stroll {v:0.0} m/s").Do("move", 2.5, v); a.Scene($"stroll {v:0.0} m/s, curve").Do("move", 2, v, 70); a.Scene("stop").Do("move", 1); }
            foreach (string act in new[] { "gather", "cook", "kneel", "revive" }) { a.Scene(act).Do(act, act == "gather" ? 5.5 : 2.5); a.Scene("after " + act).Hold(1.6); }
            if (h != null) foreach (string trade in Trades) { h.Trade = trade; a.Scene("trade " + (trade == "" ? "none" : trade)).Hold(14); }
            for (int from = 0; from < 360; from += 90) a.Scene("hurt").Force(ActionId.Stagger, 0.9, from);
            a.Scene("down").Force(ActionId.Down, 3.5); a.Stand(); a.Scene("getting up").Hold(2); a.Scene("drag").Do("drag", 2); a.Scene("after drag").Hold(1.5); a.Health = 0; a.Scene("dead").Force(ActionId.Dead, 5);
        }
        /// <summary>The day of somebody in the town with one thing in the hands: every act that goes with it, and the ways between.</summary>
        public static void Work(Actor a, string? prop)
        {
            string[] acts = prop switch
            {
                "broom" => new[] { "sweep", "stand", "talk", "converse", "greet" }, "shovel" => new[] { "dig", "stand" }, "lamp_pole" => new[] { "light", "douse", "stand" }, "halberd" => new[] { "guard", "talk", "stamp" }, "buckets" => new[] { "draw", "pour", "stand" }, "basket" => new[] { "browse", "pay", "buy", "unpack", "shutter", "stand", "talk", "warm", "converse", "haggle", "count_coins", "wait", "lean", "cross" },
                "crate" => new[] { "load", "unpack", "buy", "stand" }, "barrel" => new[] { "load", "unpack", "pour", "stand" }, "bread" => new[] { "eat", "stand" }, "mug" => new[] { "drink", "talk", "seated" }, "book" => new[] { "preach", "pray", "read", "stand" }, "flowers" => new[] { "mourn", "pray", "stand" }, "handcart" => new[] { "load", "unpack", "stand" }, "hoop" => new[] { "play", "look" },
                "cane" => new[] { "converse", "answer", "wait", "cough", "cross", "sit" }, "bowl" => new[] { "beg" }, "hand_bell" => new[] { "toll", "mourn" }, "censer" => new[] { "kneel", "cross" }, "procession_cross" => new[] { "kneel", "cross" }, "infant" => new[] { "mourn", "buy", "converse" }, "bundle" => new[] { "stand", "look" }, "sack" => new[] { "stand" },
                _ => new[] { "stand", "trade", "hammer", "grind", "wipe", "guard", "pray", "warm", "shutter", "knock", "look", "argue", "read", "mourn", "eat", "drink", "buy", "pack", "play", "draw", "sweep",
                    "greet", "hail", "converse", "answer", "haggle", "bargain", "whisper", "overhear", "comfort", "weep", "give", "take", "lean", "sit", "beg", "kneel", "cough", "cross", "look_up", "wait", "shrug", "stretch", "yawn", "rub_hands", "stamp", "point", "scratch", "swat", "count_coins",
                    "peer", "slops", "call_out", "toll", "cense", "scrub", "hang_washing", "chop", "nail", "saw", "board_up", "jeer" }.Concat(Shopwork.All.Where(k => k != Shopwork.Seated)).ToArray(),
            };
            a.Scene("stands").Do("move", 1);
            foreach (string act in acts)
            {
                a.Scene("to " + act).Do("move", 1.6, 1.1f); a.Way += 60; a.Aim = a.Way; a.Scene($"to {act}, turning").Do("move", 0.9, 1.1f, 40); a.Talking = act == "talk"; a.Scene(act).Do(act, act is "mourn" or "preach" or "read" or "guard" or "converse" or "answer" or "haggle" or "bargain" or "lean" or "sit" ? 14 : 7.5); a.Talking = false;
            }
            foreach (float v in new[] { 0.95f, 1.5f, 2.1f }) { a.Scene($"{v:0.00} m/s").Do("move", 2, v); a.Scene($"{v:0.00} m/s, curve").Do("move", 1.5, v, -80); } a.Scene("stops").Do("move", 1.5);
        }
        /// <summary>Kinds of work that <c>Humanoid.Trade</c> knows.</summary>
        private static readonly string[] Trades = "smith,herbs,inn,guard,priest,warm,".Split(',');

        public static void Terrain(Actor a, bool armed)
        {
            foreach (float v in Speeds)
            {
                a.Speed = v; foreach (int way in new[] { 0, 90, 180, 270 }) { a.Way = a.Aim = way; a.Scene($"{v:0.0} m/s").Hold(1.5); }
                a.Speed = 0; a.Scene("stop").Hold(0.8);
            }
            a.Alert = armed; foreach (int way in new[] { 0, 90, 180, 270 }) { a.Way = a.Aim = way; a.Scene("stand").Hold(1.2); if (armed) { a.Scene("blows").Press(Buttons.Light, 0.9); a.Press(Buttons.Heavy, 1.6); a.Hold(0.6, Buttons.Block); } a.Scene("dodge").Press(Buttons.Dodge, 0.8); }
        }

        public static void Beast(Actor a, string kind)
        {
            a.Alert = true; a.Scene("idle").Do("idle", 6);
            foreach (float v in new[] { 0.8f, 1.6f, 2.8f, 4.5f, 7f }) { if (kind == "warden" && v > 5) continue; string walk = kind == "hound" ? v < 2 ? "walk" : "run" : "move"; a.Scene($"{v:0.0} m/s").Do(walk, 2, v); a.Scene($"{v:0.0} m/s, curve").Do(walk, 1.5, v, 80); a.Do(walk, 1.5, v, -80); a.Scene("stop").Do("idle", 0.8); }
            List<string> acts = (kind == "hound" ? BeastTimes.Known.Where(k => k.StartsWith("hound_") || k == "bite") : BeastActs.ActsOf(kind)).Where(k => k != "idle" && k != "dead").ToList();
            foreach (string act in acts)
            {
                System.Numerics.Vector3 t = BeastTimes.Of(act); double whole = BeastTimes.IsLoop(act) ? t.X * 1.5 : t.X + t.Y + t.Z; a.Look = 0;
                a.Scene(act).Do(act, whole); a.Scene("after " + act).Do("idle", 0.7); a.Scene("to " + act).Do("move", 0.6, 2.2f); a.Scene(act).Do(act, whole); a.Scene("after " + act).Do("move", 0.7, 2.2f);
                a.Look = 50; a.Scene(act + ", looking aside").Do(act, whole);
            }
            for (int i = 0; i + 1 < acts.Count; i++) { a.Scene($"{acts[i]} to {acts[i + 1]}").Do(acts[i], 0.6); a.Do(acts[i + 1], 0.8); }
            a.Health = 0.5f; a.Scene("hurt").Force(ActionId.Stagger, 0.6, 0); a.Health = 0.2f; a.Force(ActionId.Stagger, 0.6, 90); a.Scene("idle, wounded").Do("idle", 3); a.Health = 0; a.Scene("dead").Do("dead", 5);
        }
    }
}

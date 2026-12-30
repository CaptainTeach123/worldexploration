#nullable enable
using System;
using System.Collections.Generic;

namespace LongNight.Rules
{
    /// <summary>The Borrowed Voice: a mimic and lurker. It would rather be walked to than give chase.</summary>
    internal static class VoiceStates
    {
        /// <summary>Recordings and what they say. It has been listening at the walls: some are the voices of people met in Gravehaven.</summary>
        private static readonly (string Sound, string Text)[] Calls =
        {
            ("voice_hello", "Hello? Is someone there? Please. Over here!"),
            ("voice_lost", "I’ve lost the road. I can see your light. Please, come this way."),
            ("voice_innkeep", "There’s a fire here, and bread. Come and sit!"),
            ("voice_captain", "Traveller! The caravan, I’ve found it. Hurry!"),
            ("voice_priest", "The abbey is this way. You’ve missed the turning."),
            ("voice_sister", "Please. I can’t find my sister. She was just here."),
        };

        /// <summary>Above most other states. It cannot bear daylight.</summary>
        private static readonly State<Beast> Veil = new State<Beast>("veil", tick: (b, dt) => b.World.Phase == DayPhase.Day ? Gone : null);

        public static readonly State<Beast> Drift = new State<Beast>("drift", Veil,
            b => { b.Play("drift"); b.Hidden = true; b.Target = 0; b.Timer = 25 + b.World.Random.Next() * 50; },
            (b, dt) =>
            {
                if (b.Goal == null || b.MoveTo(b.Goal.Value, 2.4, dt)) b.Goal = b.Roam(40);
                if (b.States.Time < b.Timer) return null;
                Prey? p = ChoosePrey(b);
                if (p != null && b.World.Random.Next() < 0.35 + b.World.Menace) { b.Target = p.Id; return Lure; }
                b.Timer += 20;
                return null;
            });

        /// <summary>Stands among the trees in the shape of a traveller and calls.</summary>
        public static readonly State<Beast> Lure = new State<Beast>("lure", Veil,
            b =>
            {
                Prey? p = b.FindPrey();
                if (p == null) return;
                StandNear(b, p);
                b.Hidden = false; b.Play("beckon"); b.Timer = 1.5; b.Drive = 0; b.Speed = 0;
            },
            (b, dt) =>
            {
                Prey? p = b.FindPrey();
                if (p == null || !p.IsOpen) return Drift;
                double d = b.DistanceTo(p);
                b.Face(p, dt);
                if (b.States.Time > b.Timer)
                {
                    b.Timer = b.States.Time + 15 + b.World.Random.Next() * 15; b.Drive += 1;
                    Call(b, p);
                }
                bool alone = d < 9 || (p.Party > 1 && p.Apart > 24 && d < 15);
                if (alone && b.World.MayAttack) return Reveal;
                return d > 75 || b.Drive > 4 ? Drift : null;
            });

        public static readonly State<Beast> Reveal = new State<Beast>("reveal", Veil,
            b => { b.Play("reveal"); b.World.ReportClimax(); b.Sound("voice_closer", 1.8, 1); },
            (b, dt) =>
            {
                Prey? p = b.FindPrey();
                if (p != null) b.Face(p, dt, 9);
                if (b.States.Time <= 1.7) return null;
                b.Sound("shriek", 1.8, 1);
                return Chase;
            });

        public static readonly State<Beast> Chase = new State<Beast>("chase", Veil,
            b => { b.Play("chase"); b.Flag = false; },
            (b, dt) =>
            {
                Prey? p = b.FindPrey();
                if (p == null || !p.IsOpen || b.States.Time > 14) return Vanish;
                if (b.World.IsWarded(p.X, p.Z) && b.DistanceTo(p) < 8) return Balk;
                b.MoveTo(p, 4.9, dt, 1.1, 8);
                return b.DistanceTo(p) < 1.9 ? Rend : null;
            });

        public static readonly State<Beast> Rend = new State<Beast>("rend", Veil,
            b => { b.Play("rend"); b.Flag = false; b.Speed = 0; },
            (b, dt) =>
            {
                Prey? p = b.FindPrey();
                if (p != null && b.States.Time < 0.35) b.Face(p, dt, 9);
                if (!b.Flag && b.States.Time > 0.45) { b.Flag = true; b.Sound("flesh", 1.3, 0.7); b.World.Strike(b, new Blow(2.5, 1.1, 24, snuffs: true)); b.Drive += 2; }
                if (b.States.Time <= 1.15) return null;
                return b.Drive > 5 ? Vanish : Chase;
            });

        /// <summary>Halts at a ring of salt.</summary>
        public static readonly State<Beast> Balk = new State<Beast>("balk", Veil,
            b => { b.Play("beckon"); b.Speed = 0; b.Sound("voice_closer", 1.8, 0.8); },
            (b, dt) =>
            {
                Prey? p = b.FindPrey();
                if (p == null) return Chase;
                b.Face(p, dt);
                if (!b.World.IsWarded(p.X, p.Z)) return Chase;
                return b.States.Time > 9 ? Vanish : null;
            });

        /// <summary>A true voice strips its shape and leaves it open to harm.</summary>
        public static readonly State<Beast> Bared = new State<Beast>("bared", null,
            b => { b.Hidden = false; b.Play("bared"); b.Speed = 0; b.Sound("shriek", 1.8, 0.9); },
            (b, dt) => b.States.Time > 5 ? Vanish : null);

        public static readonly State<Beast> Vanish = new State<Beast>("vanish", null,
            b => { b.Play("vanish"); b.Speed = 0; },
            (b, dt) => b.States.Time > 1 ? Spent : null);

        public static readonly State<Beast> Spent = new State<Beast>("spent", Veil,
            b => { b.Hidden = true; b.Target = 0; b.Goal = null; },
            (b, dt) => b.States.Time > 170 ? Drift : null);

        public static readonly State<Beast> Gone = new State<Beast>("gone", null,
            b => b.Play("vanish"),
            (b, dt) => { if (b.States.Time > 1) { b.Hidden = true; b.Asleep = true; } return null; });

        /// <summary>True while it has a shape that a bell can strip.</summary>
        public static bool CanBeBared(Beast b) => !b.Asleep && !b.Hidden && b.States.Current != Spent && b.States.Current != Gone && b.States.Current != Vanish && b.States.Current != Bared;

        /// <summary>Prefers the lonely, the hurt and the near.</summary>
        private static Prey? ChoosePrey(Beast b)
        {
            var choice = new BestChoice<Prey?>(0, null);
            IReadOnlyList<Prey> prey = b.World.Prey;
            for (int i = 0; i < prey.Count; i++)
            {
                Prey p = prey[i];
                if (p.IsOpen && b.Home.Contains(p.X, p.Z)) choice.Offer(p, 0.3 + GameMath.Clamp(p.Apart / 40) * 0.5 + (1 - p.Health) * 0.2 - b.DistanceTo(p) / 600);
            }
            return choice.Value;
        }

        /// <summary>Away from companions and off to one side, where the prey is not looking.</summary>
        private static void StandNear(Beast b, Prey p)
        {
            Rng random = b.World.Random;
            for (int i = 0; i < 14; i++)
            {
                double a = p.Yaw + Math.PI * 0.5 * (random.Next() < 0.5 ? 1 : -1) + (random.Next() - 0.5) * 1.4, r = 26 + random.Next() * 12;
                double x = p.X + StableMath.Sin(a) * r, z = p.Z + StableMath.Cos(a) * r;
                if (b.World.Physics.IsBlocked(x, z, 0.6) || b.World.IsSanctuary(x, z) || b.World.IsWarded(x, z)) continue;
                b.X = x; b.Z = z; b.Y = b.World.Physics.GroundHeight(x, z);
                return;
            }
        }

        /// <summary>After a while it uses the name of someone that the prey knows.</summary>
        private static void Call(Beast b, Prey p)
        {
            Rng random = b.World.Random;
            int companions = b.World.Prey.Count - 1;
            if (b.Drive >= 2 && companions > 0)
            {
                int pick = random.Index(companions);
                for (int i = 0; i < b.World.Prey.Count; i++)
                {
                    Prey other = b.World.Prey[i];
                    if (other.Id == p.Id || pick-- != 0) continue;
                    b.World.Say(b, other.Name, $"{p.Name}! Over here. I found something.");
                    break;
                }
                b.Sound("voice_hello", 1.6, 1);
                return;
            }
            (string sound, string text) = random.Pick(Calls);
            b.World.Say(b, "A traveller", text);
            b.Sound(sound, 1.6, 1);
        }
    }
}

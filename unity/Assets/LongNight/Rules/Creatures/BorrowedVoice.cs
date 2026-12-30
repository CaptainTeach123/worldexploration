#nullable enable
using System;
using System.Collections.Generic;

namespace LongNight.Rules
{
    /// <summary>
    /// A mimic that would rather be walked to than give chase. A struck bell strips it, and it cannot step over salt,
    /// although its cries can.
    /// </summary>
    internal sealed class BorrowedVoice : Species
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

        public BorrowedVoice() : base(CreatureKind.Voice, "The Borrowed Voice", 1500, 0.45, 2.3, new Senses(60, 6.2, 2.2, 0.6))
        {
            Company = new[] { 1.65, 2.45, 3.2 };
            Patience = 35; Chase = 13; Walk = 2.6; Run = 5; Keep = 4; Spin = 6; Pace = new[] { 1.5, 1.2, 0.9 }; Footing = 10;
            Cry = Voice("voice_cry", "shriek", 0.8); HurtCry = Voice("voice_hurt", "shriek", 1.1);
        }

        internal override bool StartsUnseen => true;
        internal override bool ReachesOverBarriers => true;
        internal override State<Beast> AfterTurn => Lure;

        public override double HurtBy(Beast beast, WeaponId weapon, bool silvered) => beast.IsBare ? 1.5 : 0.5;

        internal override Barrier? Bars(Beast b, Prey p)
        {
            Ward? w = b.World.WardNear(p.X, p.Z);
            return w == null ? (Barrier?)null : new Barrier(w.Value.X, w.Value.Z, Survival.WardRadius + 0.3);
        }

        /// <summary>Over a ring of salt it can only cry.</summary>
        internal override bool Refuses(Beast b, Move m) => m.Shape.Kind != ShapeKind.Cone && b.FindPrey() is Prey p && b.World.WardNear(p.X, p.Z) != null;

        internal override string? Answer(Beast b, ItemId item)
        {
            if (item != ItemId.Bell) return null;
            if (b.States.Current == Fight.Turn || b.World.Now < b.BareAgain) return "It has stopped its ears. Wait.";
            b.Meet();
            b.BareUntil = b.World.Now + 6; b.BareAgain = b.World.Now + 20;
            b.Sound("shriek", 1.8, 0.9);
            Fight.Stun(b, Fight.Reel, 3, 1.2);
            return "It cannot hold its shape against the sound.";
        }

        internal override void BeginStalk(Beast b) => b.Drive = 0;
        internal override State<Beast>? Stalk(Beast b, double dt) => Lure;

        /// <summary>Stands among the trees in the shape of a traveller and calls. Flag means that it has been met already.</summary>
        private static readonly State<Beast> Lure = new State<Beast>("lure", Fight.Rule,
            b => { b.Move = null; b.Speed = 0; b.Timer = b.World.Random.Range(2.5, 4); b.Hidden = true; b.Flag = b.HasMet; b.Drive = 0; },
            (b, dt) =>
            {
                Prey? p = Fight.Nearest(b, 90);
                if (p == null) return b.States.Time > 12 ? Fight.Leave : null;
                if (b.Hidden) { b.Target = p.Id; if (b.States.Time >= b.Timer) StandNear(b, p); return null; }
                b.Face(p, dt); b.Speed = 0;
                if (b.States.Time > b.Timer)
                {
                    b.Timer = b.States.Time + (b.Flag ? 3 : b.World.Random.Range(8, 14));
                    b.Drive++;
                    Call(b, p);
                }
                return b.DistanceTo(p) < 9 || b.Drive > (b.Flag ? 1 : 3) ? Reveal : null;
            });

        private static readonly State<Beast> Reveal = new State<Beast>("reveal", Fight.Rule,
            b => { b.Play("reveal"); b.Sound("voice_closer", 1.8, 1); },
            (b, dt) =>
            {
                Prey? p = b.FindPrey();
                if (p != null) b.Face(p, dt, 9);
                if (b.States.Time <= 1.7) return null;
                b.Sound("shriek", 1.8, 1);
                return Fight.Close;
            });

        /// <summary>Goes unseen to a place off to one side and away from everybody. The wait before this stands for the walk.</summary>
        private static void StandNear(Beast b, Prey p)
        {
            Rng random = b.World.Random;
            for (int i = 0; i < 24; i++)
            {
                double a = p.Yaw + (random.Next() < 0.5 ? 1.25 : -1.25) * (1 + i * 0.06), r = (b.Flag ? 16 : 26) + random.Next() * 6;
                double x = p.X + StableMath.Sin(a) * r, z = p.Z + StableMath.Cos(a) * r;
                if (!b.CanStand(x, z) || b.IsAnyoneWithin(x, z, 12)) continue;
                b.PutAt(x, z);
                b.Timer = b.States.Time + 0.6; b.Hidden = false;
                b.Replay("beckon");
                return;
            }
            b.Timer = b.States.Time + 1;
        }

        /// <summary>After a while it uses the name of someone that the prey knows.</summary>
        private static void Call(Beast b, Prey p)
        {
            Prey? friend = b.Drive >= 2 || b.Flag ? AnyoneBut(b, p) : null;
            (string sound, string text) = b.World.Random.Pick(Calls);
            if (friend != null) { sound = "voice_hello"; text = $"{p.Name}! Over here. I found something."; }
            b.World.Say(b, friend?.Name ?? "A traveller", text);
            b.Sound(sound, 1.6, 1);
        }

        private static Prey? AnyoneBut(Beast b, Prey p)
        {
            IReadOnlyList<Prey> prey = b.World.Prey;
            int start = b.World.Random.Index(prey.Count);
            for (int i = 0; i < prey.Count; i++) { Prey q = prey[(start + i) % prey.Count]; if (q.Id != p.Id && !q.IsDecoy) return q; }
            return null;
        }
    }
}

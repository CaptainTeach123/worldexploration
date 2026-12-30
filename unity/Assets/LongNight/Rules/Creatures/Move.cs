#nullable enable
using System;

namespace LongNight.Rules
{
    /// <summary>How the ground shows what is coming.</summary>
    public enum Veil { Shadow, Frost, Candle, Water, Leaves, Roots }

    /// <summary>Body language of a move. The animation is driven by the times of the move, so that a pose never lies.</summary>
    public enum Pose
    {
        /// <summary>Head low, one shoulder forward, jaws opening.</summary>
        Snap,
        /// <summary>Hindquarters down, all the weight back.</summary>
        Pounce,
        /// <summary>Throat to the sky.</summary>
        Howl,
        /// <summary>Low and turned side on, about to run.</summary>
        Course,
        /// <summary>The ribs open and there is nothing in them.</summary>
        Hollow,
        /// <summary>Both arms overhead.</summary>
        Heave,
        /// <summary>Raised, and kept raised for longer than is bearable.</summary>
        Hold,
        /// <summary>One arm drawn across the body.</summary>
        Sweep,
        /// <summary>The arm of the last blow drawn back again.</summary>
        Back,
        /// <summary>An arm thrown behind it, as if with a net.</summary>
        Cast,
        /// <summary>Both hands closing on something.</summary>
        Wring,
        /// <summary>Palms and face lifted.</summary>
        Raise,
        /// <summary>Arms wide.</summary>
        Open,
        /// <summary>One foot lifted high.</summary>
        Stamp,
        /// <summary>The staff drawn back like a spear.</summary>
        Staff,
        /// <summary>Fingers spread, elbow high.</summary>
        Claw,
        /// <summary>Bent forward, mouth open far too wide.</summary>
        Cry,
    }

    /// <summary>
    /// A sound of a move. <see cref="Name"/> is its own. <see cref="Like"/> is a shared recording that stands in for
    /// it when there is none, played at <see cref="Pitch"/>.
    /// </summary>
    public readonly struct SoundCue
    {
        public readonly string Name, Like;
        public readonly double Volume, Pitch;

        internal SoundCue(string name, string like, double volume, double pitch) { Name = name; Like = like; Volume = volume; Pitch = pitch; }
    }

    /// <summary>One attack of a beast or a demon. Never changes, so messages refer to it by <see cref="Id"/>.</summary>
    public sealed class Move
    {
        internal Move(CreatureKind beast, string name, string title, Pose pose, MoveShape shape, Veil veil) : this(beast.Name(), name, title, pose, shape, veil) => Beast = beast;
        internal Move(FiendKind fiend, string name, string title, Pose pose, MoveShape shape, Veil veil) : this(FiendNature.Of(fiend).Id, name, title, pose, shape, veil) => Fiend = fiend;
        private Move(string of, string name, string title, Pose pose, MoveShape shape, Veil veil) { Of = of; Id = of + "_" + name; Title = title; Pose = pose; Shape = shape; Veil = veil; }

        /// <summary>Its place in <see cref="Moves.All"/>, by which snapshots call it.</summary>
        internal int Number { get; set; }
        /// <summary>Also the animation that the beast plays from the first moment of the warning.</summary>
        public string Id { get; }
        /// <summary>For the death report: what the blow was.</summary>
        public string Title { get; }
        /// <summary>The name of whoever strikes it, with which <see cref="Id"/> begins.</summary>
        public string Of { get; }
        /// <summary>Means nothing for the blow of a demon. See <see cref="Fiend"/>.</summary>
        public CreatureKind Beast { get; }
        /// <summary>The demon that strikes it, or null when it belongs to a great beast.</summary>
        public FiendKind? Fiend { get; }
        public Pose Pose { get; }
        public MoveShape Shape { get; }
        public Veil Veil { get; }

        /// <summary>Seconds of warning before it lands.</summary>
        public double Windup { get; internal set; }
        /// <summary>Seconds for which it lands. A shape that runs or falls may take longer: see <see cref="Lasts"/>.</summary>
        public double Active { get; internal set; }
        /// <summary>The opening that it leaves.</summary>
        public double Recover { get; internal set; }
        /// <summary>Seconds into the warning after which the beast no longer turns.</summary>
        public double Commit { get; internal set; }
        /// <summary>How quickly it follows its target until then.</summary>
        public double Turn { get; internal set; }

        public double Damage { get; internal set; }
        public bool CanBlock { get; internal set; }
        public bool CanParry { get; internal set; }
        /// <summary>A dodge through it is safe. Otherwise only the ground outside is.</summary>
        public bool CanDodge { get; internal set; } = true;
        /// <summary>Passes over whoever kneels without a light.</summary>
        public bool SparesKneeling { get; internal set; }

        /// <summary>Lands where the target is, and not on the ground before the beast.</summary>
        public bool AtPrey { get; internal set; }
        /// <summary>The beast itself appears where the blow lands.</summary>
        public bool Appears { get; internal set; }
        /// <summary>Metres that the beast travels while it lands.</summary>
        public double Lunge { get; internal set; }
        /// <summary>Puts out lanterns, puts out fires, or pulls whoever it strikes towards the beast.</summary>
        public bool Snuffs { get; internal set; }
        public bool Douses { get; internal set; }
        public bool Drags { get; internal set; }
        /// <summary>Breath that it takes, and seconds for which a lantern burns low after it. Of demons only.</summary>
        public double Winds { get; internal set; }
        public double Dims { get; internal set; }
        /// <summary>Metres by which it throws whoever it strikes aside, away from the middle of its line. A guard stops all but a third of that.</summary>
        public double Parts { get; internal set; }

        /// <summary>Distances to the target at which it is chosen.</summary>
        public double Near { get; internal set; }
        public double Far { get; internal set; }
        /// <summary>First manner in which it is used, or for a demon the first step of the <see cref="Depth"/>, how often, and seconds until it can come again. Weight 0 only ever follows another move.</summary>
        public int Manner { get; internal set; }
        public double Weight { get; internal set; }
        public double Cooldown { get; internal set; }
        /// <summary>What follows at once, with its own warning, and from which manner on.</summary>
        public string? Next { get; internal set; }
        public int NextFrom { get; internal set; }

        public SoundCue Cue { get; internal set; }
        public SoundCue Land { get; internal set; }

        /// <summary>Seconds after landing for which some part of it is dangerous.</summary>
        public double Lasts => Shape.Lasts(Active);
        /// <summary>Seconds for which it keeps the beast busy, without what follows it.</summary>
        public double Length => Windup + Active + Recover;

        public override string ToString() => Id;

        // --- For the table of moves, so that it reads like one. ---

        internal Move Times(double windup, double active, double recover, double commit, double turn) { Windup = windup; Active = active; Recover = recover; Commit = commit; Turn = turn; return this; }
        internal Move Hurts(double damage, bool block = false, bool parry = false) { Damage = damage; CanBlock = block; CanParry = parry; return this; }
        internal Move Used(double near, double far, int manner, double weight, double cooldown) { Near = near; Far = far; Manner = manner; Weight = weight; Cooldown = cooldown; return this; }
        internal Move Then(string next, int from) { Next = Of + "_" + next; NextFrom = from; return this; }
        internal Move With(Action<Move> more) { more(this); return this; }
        internal Move Sounds((string Like, double Volume, double Pitch) cue, (string Like, double Volume, double Pitch) land)
        {
            Cue = new SoundCue(Id + "_tell", cue.Like, cue.Volume, cue.Pitch); Land = new SoundCue(Id + "_land", land.Like, land.Volume, land.Pitch);
            return this;
        }
    }
}

using System.Linq;

namespace LongNight.Rules.Tests
{
    /// <summary>Meetings with beasts, for tests.</summary>
    internal static class Hunt
    {
        public static readonly DayCycle EndlessNight = new DayCycle(1, 0.2, 5000);
        /// <summary>A state in which a beast does nothing, so that only what the test does can happen.</summary>
        private static readonly State<Beast> Frozen = new State<Beast>("frozen");

        /// <summary>A night on the road with one beast to the north of the traveller, and no other plans.</summary>
        public static (GameServer Server, Bot Bot, Beast Beast) Meet(CreatureKind kind, double distance = 12, CallingId calling = CallingId.Soldier, double road = 1240, IPersistence? persistence = null)
        {
            GameServer s = World.Server(EndlessNight, persistence: persistence);
            Bot a = Bot.Join(s, "Prey", null, calling);
            a.Dev("road", road); s.Run(2); a.Dev($"summon {kind.Name()}", 0, distance);
            return (s, a, s.BeastOf(kind));
        }

        public static void Freeze(this Beast b) => b.States.Go(Frozen);

        /// <summary>Lands a move on one player at this very moment, whatever its shape.</summary>
        public static bool Hit(this GameServer s, Beast b, ServerPlayer p, Move move)
        {
            Move here = Everywhere(move);
            return s.Strike(b, new Telegraph(-1, b.Id, here, p.Body.X, p.Body.Z, 0, s.Now, null));
        }

        private static Move Everywhere(Move m)
        {
            var copy = new Move(m.Beast, m.Id.Split('_')[1], m.Title, m.Pose, MoveShape.Circle(1), m.Veil).Times(m.Windup, m.Active, m.Recover, m.Commit, m.Turn).Hurts(m.Damage, m.CanBlock, m.CanParry);
            return copy.With(c => { c.CanDodge = m.CanDodge; c.SparesKneeling = m.SparesKneeling; c.Snuffs = m.Snuffs; c.Drags = m.Drags; c.Winds = m.Winds; c.Dims = m.Dims; c.Parts = m.Parts; });
        }

        public static void FaceUp(ServerPlayer p, Beast b, ActionId action = ActionId.Move, double time = 1)
        {
            p.Body.Action = action; p.Body.ActionTime = time; p.Body.Stamina = Stamina.Max; p.Health = 100; p.Commands.Clear();
            p.Body.Yaw = GameMath.Heading(b.X - p.Body.X, b.Z - p.Body.Z);
            p.Charm.SparedUntil = 0;
        }

        /// <summary>A stroke that finds this beast and nothing else.</summary>
        public static void Wound(this GameServer s, IFoe foe, ServerPlayer by, double harm, WeaponId weapon, bool silvered, double stagger) =>
            s.Land(foe, new Blow { By = by, Harm = harm, Weapon = weapon, Silvered = silvered, Stagger = stagger, Flags = BlowFlags.First });

        public static void Kill(this GameServer s, Beast b, Bot by) { b.Health = 1; s.Wound(b, s.Player(by), 99, WeaponId.Sword, true, 0); }

        /// <summary>Hurts it down to a share of its health, with a blow that is the last part of the way.</summary>
        public static void WoundTo(this GameServer s, Beast b, Bot by, double share) { b.Health = b.FullHealth * share + 1; s.Wound(b, s.Player(by), 5, WeaponId.Sword, true, 0); }

        public static bool Heard(this Bot a, string sound) => a.Events.OfType<SoundEvent>().Any(e => e.Sound == sound || e.Cue == sound);
        public static bool Saw(this Bot a, BeastDeed deed) => a.Events.OfType<BeastEvent>().Any(e => e.Deed == deed);
    }
}

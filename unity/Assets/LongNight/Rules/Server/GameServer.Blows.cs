#nullable enable
using System;
using System.Collections.Generic;

namespace LongNight.Rules
{
    [Flags]
    internal enum BlowFlags
    {
        None = 0,
        /// <summary>The first body that a stroke finds. Whatever is given back once for a stroke is given for this one.</summary>
        First = 1,
        Heavy = 2, Echo = 4, Leap = 8, Bolt = 16, Thrown = 32,
    }

    /// <summary>One blow of a player on one foe, before anything is worked out.</summary>
    internal struct Blow
    {
        public ServerPlayer By;
        /// <summary>The harm of the table.</summary>
        public double Harm;
        public WeaponId Weapon;
        public bool Silvered;
        public double Stagger;
        public BlowFlags Flags;

        public bool Has(BlowFlags flag) => (Flags & flag) != 0;
    }

    // How harm to a foe is worked out. Attack, Fly and StepShadow find who is struck, and everything else happens here.
    public sealed partial class GameServer
    {
        /// <summary>Everything that can be struck, the beasts first and in their order.</summary>
        private readonly List<IFoe> _foes = new List<IFoe>();
        private readonly List<IFoe> _found = new List<IFoe>();

        internal List<IFoe> AllFoes => _foes;

        internal IFoe? FindFoe(int id)
        {
            for (int i = 0; i < _foes.Count; i++) if (_foes[i].Id == id) return _foes[i];
            return null;
        }

        /// <summary>Whoever can be struck and stands no further from a place than this, less their own radius. The list is used again, so finish with it before asking anew.</summary>
        internal List<IFoe> Foes(double x, double z, double radius)
        {
            _found.Clear();
            for (int i = 0; i < _foes.Count; i++)
            {
                IFoe f = _foes[i];
                if (f.CanBeStruck && GameMath.Distance(x, z, f.X, f.Z) - f.Radius <= radius) _found.Add(f);
            }
            return _found;
        }

        /// <summary>The same, but only the nearest so many of them, the nearest first.</summary>
        /// <param name="pastBars">False leaves out every demon that a fire or a ring of salt keeps away from that place.</param>
        internal List<IFoe> NearestFoes(double x, double z, double radius, int most, bool pastBars = true)
        {
            List<IFoe> found = Foes(x, z, radius);
            if (!pastBars) for (int i = found.Count - 1; i >= 0; i--) if (found[i] is Fiend f && f.Pack.IsHeldOff(f, x, z)) found.RemoveAt(i);
            for (int i = 0; i < most && i < found.Count - 1; i++)
            {
                int best = i;
                double least = Gap(found[i]);
                for (int k = i + 1; k < found.Count; k++) if (Gap(found[k]) is double d && d < least) { least = d; best = k; }
                IFoe nearest = found[best];
                found.RemoveAt(best); found.Insert(i, nearest);
            }
            if (found.Count > most) found.RemoveRange(most, found.Count - most);
            return found;

            double Gap(IFoe f) => GameMath.Distance(x, z, f.X, f.Z) - f.Radius;
        }

        private IFoe? FoeAt(double x, double y, double z)
        {
            foreach (IFoe f in _foes)
                if (f.CanBeStruck && GameMath.Distance(x, z, f.X, f.Z) < f.Radius + 0.35 && y > f.Y && y < f.Y + f.Height + 0.2) return f;
            return null;
        }

        /// <summary>A blow of a player lands on a foe.</summary>
        internal void Land(IFoe foe, in Blow blow)
        {
            ServerPlayer by = blow.By;
            bool telling = !blow.Has(BlowFlags.Thrown) && TakeRiposte(foe, by), isFirst = blow.Has(BlowFlags.First);
            double hide = foe.HurtBy(blow.Weapon, blow.Silvered);
            // From left to right as it always was: a thorn that blooms in Dealt opens it only for the next blow.
            double harm = blow.Harm * by.Means.Might * foe.Openness * _charms.Dealt(by, foe, hide, isFirst) * (telling ? Exchange.Riposte * Math.Max(1, hide) : hide) * Bearing(foe);
            // Once for a stroke, however many it finds.
            if (isFirst) by.Health += by.Owed.WinBack(blow.Harm);
            HitResult result = blow.Has(BlowFlags.Echo | BlowFlags.Leap) ? HitResult.Echo : telling ? HitResult.Riposte : hide <= 0.5 ? HitResult.Immune : HitResult.Hit;
            ReportHit(foe.Id, by.Id, harm, foe.X, foe.Y + Math.Min(1.3, foe.Height * 0.6), foe.Z, result);
            if (telling) PlaySound(Sounds.Riposte, foe.X, foe.Y + 1, foe.Z); else PlaySound("flesh", foe.X, foe.Y + 1, foe.Z, hide <= 0.5 ? 0.35 : 1);
            MakeNoise(foe.X, foe.Z, 30, by.Id);
            HarmKind how = blow.Has(BlowFlags.Echo) ? HarmKind.Echo : blow.Has(BlowFlags.Leap) ? HarmKind.Leap : blow.Has(BlowFlags.Bolt) ? HarmKind.Bolt : HarmKind.Stroke;
            foe.Suffer(harm, by, blow.Stagger * Math.Max(0.4, hide), how);
        }

        /// <summary>Harms a foe without a blow. It loses no footing by it, and nobody is told of a hit.</summary>
        internal void Drain(IFoe foe, ServerPlayer by, double harm, HarmKind how) => foe.Suffer(harm * Bearing(foe), by, 0, how);

        /// <summary>Whether this is the telling blow after a parry. There is only one.</summary>
        private bool TakeRiposte(IFoe foe, ServerPlayer by)
        {
            if (!(foe is Beast b) || b.RiposteBy != by.Id || b.RiposteUntil <= Now) return false;
            b.RiposteUntil = 0;
            return true;
        }

        /// <summary>The share of any harm that reaches it. Hardly anything hurts a beast while it changes its manner.</summary>
        private static double Bearing(IFoe foe) => foe is Beast b && b.States.Current == Fight.Turn ? 0.2 : 1;

        /// <summary>
        /// Heals somebody by the doing of somebody else, or of themselves by an art. Returns what they gained. Whoever has
        /// closed her hands does it no more, by whatever means. Linen, food and rest have no doer and go through
        /// <see cref="Heal"/>, and so does what a spell or a herb has already begun.
        /// </summary>
        internal double Cure(ServerPlayer by, ServerPlayer to, double health)
        {
            if (!by.Means.MayHeal || !to.IsUp) return 0;
            double before = to.Health;
            Heal(to, health);
            if (by != to && to.Health > before) by.HealedAt = Now;
            return to.Health - before;
        }
    }
}

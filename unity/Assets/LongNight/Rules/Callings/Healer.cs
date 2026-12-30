#nullable enable
using System;

namespace LongNight.Rules
{
    /// <summary>Somebody who is to be healed.</summary>
    public struct Patient
    {
        public string Name;
        public double X, Y, Z;
        /// <summary>Health as a share of full health. Zero for the fallen.</summary>
        public double Health;
        public bool IsHerself;
    }

    /// <summary>
    /// What stands in the way of a Professor. The server asks before it does anything, and the client asks the same
    /// question before it shows the act ahead of the server.
    /// </summary>
    public static class Healer
    {
        /// <summary>Where a spell leaves her, and where it arrives, in metres above the feet.</summary>
        private const double Eyes = 1.4, Heart = 1.0;

        /// <summary>What stops her from healing somebody, or null when nothing does.</summary>
        /// <param name="wait">Seconds until she can cast again.</param>
        /// <param name="q">Null when there is nobody of that name.</param>
        public static string? WhyNotCast(Body b, double mana, double wait, in Patient? q, IPhysics physics)
        {
            if (b.Calling != CallingId.Professor) return "You know no spells.";
            if (b.Aura == AuraKind.Shadow) return "The shadow heals nobody.";
            if (wait > 0) return "Not so soon after the last.";
            return mana < Healing.SpellCost ? "Your strength is spent. It returns when you walk into Gravehaven." : WhyNotReach(b, q, physics);
        }

        /// <summary>What stops a spell from reaching somebody or from doing them any good.</summary>
        internal static string? WhyNotReach(Body b, in Patient? to, IPhysics physics)
        {
            if (!(to is Patient q)) return "There is nobody there.";
            if (q.Health <= 0) return $"{q.Name} has fallen. No spell lifts them, only hands.";
            if (q.Health >= 1) return q.IsHerself ? "You have no wound to close." : $"{q.Name} has no wound to close.";
            if (q.IsHerself) return null;
            if (GameMath.Distance(b.X, b.Z, q.X, q.Z) > Healing.SpellReach) return $"{q.Name} is too far away.";
            return CanSee(b, q, physics) ? null : $"You cannot see {q.Name} from here.";
        }

        private static bool CanSee(Body b, in Patient q, IPhysics physics)
        {
            double dx = q.X - b.X, dy = q.Y + Heart - b.Y - Eyes, dz = q.Z - b.Z, d = Math.Sqrt(dx * dx + dy * dy + dz * dz);
            return d < 0.5 || physics.Raycast(b.X, b.Y + Eyes, b.Z, dx / d, dy / d, dz / d, d) >= d - 0.05;
        }

        /// <summary>What stops her from changing her aura, or null when nothing does.</summary>
        /// <param name="wait">Seconds until it can change again.</param>
        public static string? WhyNotTurn(Body b, AuraKind to, double health, double wait)
        {
            if (b.Calling != CallingId.Professor) return "Your shadow only follows you.";
            if (b.Aura == to) return to == AuraKind.Shadow ? "You are the shadow already." : "You are yourself already.";
            if (wait > 0) return "It has not settled yet.";
            return to == AuraKind.Shadow && health <= Healing.ShadowLeaves ? "There is too little left of you to feed it." : null;
        }

        public static ActionId ActOf(AuraKind to) => to == AuraKind.Shadow ? ActionId.TurnShadow : ActionId.TurnLight;
    }
}

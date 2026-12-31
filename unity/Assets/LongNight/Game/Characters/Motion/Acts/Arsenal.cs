#nullable enable
using System.Collections.Generic;
using System.Numerics;
using LongNight.Rules;

namespace LongNight.Motion
{
    /// <summary>
    /// How a weapon is held. Hands are given from the right shoulder in shares of the height of the body, x to the
    /// right. Directions run from the grip to the point.
    /// </summary>
    public sealed class Grip
    {
        public string Name = "";
        /// <summary>While walking with it drawn, and standing on guard.</summary>
        public Vector3 CarryHand, CarryAim, ReadyHand, ReadyAim, GuardHand, GuardAim;
        /// <summary>Where the edge looks while the weapon is carried.</summary>
        public Vector3 Edge = -Vector3.UnitY;
        /// <summary>Joint at which it rests when it is put away, or nothing when it stays in the hand.</summary>
        public string? StowJoint;
        /// <summary>Place in shares of body height at rest. The depth is counted from the surface of the body.</summary>
        public Vector3 StowAt, StowAim, StowEdge, StowReach;
        /// <summary>Metres ahead of the grip and behind it.</summary>
        public float Tip, Butt;
        /// <summary>Metres from the right hand to the left on the weapon, where it takes two.</summary>
        public float Fore;
        public bool TwoHanded, Stock;
    }

    /// <summary>Grips and blows of every weapon.</summary>
    public static class Arsenal
    {
        private static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

        private static readonly Dictionary<string, Grip> Grips = new Dictionary<string, Grip>
        {
            ["sword"] = new Grip { Name = "sword", CarryHand = V(0.085f, -0.235f, 0.04f), CarryAim = V(0.28f, -0.50f, 0.82f), ReadyHand = V(0.045f, -0.06f, 0.12f), ReadyAim = V(0.16f, 0.93f, -0.32f), GuardHand = V(0.0f, -0.06f, 0.22f), GuardAim = V(-0.86f, 0.42f, 0.28f), StowJoint = "Hips", StowAt = V(-0.02f, 0.565f, 0.045f), StowAim = V(-0.30f, -0.72f, -0.62f), StowEdge = V(0, -0.65f, 0.75f), StowReach = V(-0.21f, -0.20f, 0.19f), Tip = 0.93f, Butt = 0.11f },
            ["rapier"] = new Grip { Name = "rapier", CarryHand = V(0.085f, -0.235f, 0.04f), CarryAim = V(0.22f, -0.46f, 0.86f), ReadyHand = V(-0.03f, -0.105f, 0.225f), ReadyAim = V(-0.05f, 0.12f, 0.99f), GuardHand = V(-0.05f, -0.07f, 0.20f), GuardAim = V(-0.42f, 0.78f, 0.46f), StowJoint = "Hips", StowAt = V(-0.02f, 0.565f, 0.045f), StowAim = V(-0.30f, -0.72f, -0.62f), StowEdge = V(0, -0.65f, 0.75f), StowReach = V(-0.21f, -0.20f, 0.19f), Tip = 1.03f, Butt = 0.12f },
            ["knife"] = new Grip { Name = "knife", CarryHand = V(0.075f, -0.225f, 0.05f), CarryAim = V(0.12f, -0.1f, 0.98f), ReadyHand = V(-0.01f, -0.12f, 0.17f), ReadyAim = V(-0.14f, 0.35f, 0.93f), GuardHand = V(-0.03f, -0.05f, 0.21f), GuardAim = V(-0.86f, 0.46f, 0.2f), StowJoint = "Hips", StowAt = V(-0.02f, 0.56f, 0.06f), StowAim = V(-0.12f, -0.86f, -0.5f), StowEdge = V(0, -0.5f, 0.86f), StowReach = V(-0.20f, -0.20f, 0.19f), Tip = 0.4f, Butt = 0.07f },
            ["axe"] = new Grip { Name = "axe", CarryHand = V(0.085f, -0.23f, 0.05f), CarryAim = V(0.20f, 0.22f, 0.95f), ReadyHand = V(0.045f, -0.09f, 0.13f), ReadyAim = V(0.10f, 0.97f, -0.20f), GuardHand = V(0.02f, -0.07f, 0.21f), GuardAim = V(-0.90f, 0.40f, 0.18f), StowJoint = "Spine", StowAt = V(0.055f, 0.575f, -0.02f), StowAim = V(-0.42f, 0.90f, 0), StowEdge = V(-0.9f, -0.42f, 0), StowReach = V(0.01f, -0.10f, -0.10f), Tip = 0.68f, Butt = 0.25f, Fore = -0.18f },
            ["spear"] = new Grip { Name = "spear", CarryHand = V(0.075f, -0.215f, 0.03f), CarryAim = V(-0.05f, 0.30f, 0.95f), ReadyHand = V(0.03f, -0.17f, 0.02f), ReadyAim = V(-0.10f, 0.16f, 0.98f), GuardHand = V(0.02f, -0.15f, 0.14f), GuardAim = V(-0.72f, 0.62f, 0.3f), Tip = 1.5f, Butt = 0.85f, Fore = 0.48f, TwoHanded = true },
            ["crossbow"] = new Grip { Name = "crossbow", CarryHand = V(0.0f, -0.165f, 0.165f), CarryAim = V(-0.48f, -0.30f, 0.82f), ReadyHand = V(0.0f, -0.11f, 0.16f), ReadyAim = V(-0.32f, -0.12f, 0.94f), GuardHand = V(0, -0.08f, 0.17f), GuardAim = V(-0.80f, 0.42f, 0.42f), Edge = -Vector3.UnitY, StowJoint = "Spine", StowAt = V(0.012f, 0.455f, -0.03f), StowAim = V(-0.10f, 0.99f, 0), StowEdge = V(0, 0, -1), StowReach = V(0.01f, -0.10f, -0.10f), Tip = 0.68f, Butt = 0.36f, Fore = 0.25f, TwoHanded = true, Stock = true },
            // Only the Antlered Saint carries this one. Its lengths are for a body as tall as a man and grow with him.
            ["crook"] = new Grip { Name = "crook", CarryAim = V(0, 1, 0), ReadyAim = V(0, 1, 0), Tip = 1.05f, Butt = 1.22f },
            // Tools of the town. They are never drawn against anybody, and are carried like a staff.
            ["lamp_pole"] = Staff("lamp_pole", 1.72f, 0.85f), ["broom"] = Staff("broom", 1.42f, 0.42f), ["shovel"] = Staff("shovel", 1.03f, 0.40f), ["halberd"] = Staff("halberd", 1.52f, 0.95f), ["procession_cross"] = Staff("procession_cross", 1.62f, 1.05f), ["cane"] = Staff("cane", 0.14f, 1.12f),
        };
        private static Grip Staff(string name, float tip, float butt) => new Grip { Name = name, CarryHand = V(0.075f, -0.215f, 0.03f), CarryAim = V(-0.05f, 0.30f, 0.95f), ReadyHand = V(0.03f, -0.17f, 0.02f), ReadyAim = V(-0.10f, 0.16f, 0.98f), GuardHand = V(0.02f, -0.15f, 0.14f), GuardAim = V(-0.72f, 0.62f, 0.3f), Tip = tip, Butt = butt, Fore = 0.45f, TwoHanded = true };

        private static readonly Dictionary<string, Dictionary<string, Blow[]>> Blows = new Dictionary<string, Dictionary<string, Blow[]>>
        {
            ["sword"] = Set(new[] { SwordBlows.ShoulderCut(), SwordBlows.WideCut() }, new[] { SwordBlows.Backhand(), SwordBlows.RisingCut() }, new[] { SwordBlows.Cleave(), SwordBlows.Reap() }),
            ["axe"] = Set(new[] { AxeBlows.Hew(), AxeBlows.Fell() }, new[] { AxeBlows.Return() }, new[] { AxeBlows.Split(), AxeBlows.Harvest() }),
            ["rapier"] = Fencing(Set(new[] { RapierBlows.Lunge() }, new[] { RapierBlows.Remise() }, new[] { RapierBlows.Fleche() })),
            ["knife"] = Set(new[] { KnifeBlows.Slash(), KnifeBlows.Jab() }, new[] { KnifeBlows.Rip() }, new[] { KnifeBlows.Plunge() }),
            ["spear"] = Set(new[] { SpearBlows.Mid(), SpearBlows.High() }, new[] { SpearBlows.Again(), SpearBlows.Low() }, new[] { SpearBlows.Lunge(), SpearBlows.Pin() }),
            ["crossbow"] = Set(new[] { CrossbowBlows.Shot(false) }, new[] { CrossbowBlows.Shot(false) }, new[] { CrossbowBlows.Shot(true) }),
        };
        private static Dictionary<string, Blow[]> Set(Blow[] light, Blow[] second, Blow[] heavy) => new Dictionary<string, Blow[]> { ["light1"] = light, ["light2"] = second, ["heavy"] = heavy };

        private static Dictionary<string, Blow[]> Fencing(Dictionary<string, Blow[]> set) { set["riposte"] = new[] { RapierBlows.Riposte() }; return set; }

        /// <summary>Everything that somebody can fight with.</summary>
        public static IEnumerable<string> Weapons => Blows.Keys;
        public static Grip? GripOf(string? weapon) => weapon != null && Grips.TryGetValue(weapon, out Grip? g) ? g : null;

        /// <summary>Whether an act is a blow with this weapon.</summary>
        public static bool IsBlow(string? weapon, string act) => weapon != null && Blows.TryGetValue(weapon, out Dictionary<string, Blow[]>? b) && b.ContainsKey(act);

        /// <summary>Every blow is laid out once, before the first one falls, so that none of them costs a hitch in a fight.</summary>
        private static readonly Dictionary<string, Dictionary<string, Track[]>> Tracks = LayOut();
        private static Dictionary<string, Dictionary<string, Track[]>> LayOut()
        {
            var all = new Dictionary<string, Dictionary<string, Track[]>>();
            foreach (KeyValuePair<string, Dictionary<string, Blow[]>> w in Blows)
            {
                Dictionary<string, Track[]> own = all[w.Key] = new Dictionary<string, Track[]>();
                foreach (KeyValuePair<string, Blow[]> act in w.Value) { Attack a = AttackOf(w.Key, act.Key); own[act.Key] = System.Array.ConvertAll(act.Value, b => new Track(b, (float)a.Windup, (float)a.Active, (float)a.Recover)); }
            }
            return all;
        }

        /// <summary>A blow laid out in the times that the rules give it. <paramref name="variation"/> may be any number.</summary>
        public static Track Of(string weapon, string act, int variation) { Track[] all = Tracks[weapon][act]; return all[(variation & 0x7fffffff) % all.Length]; }

        public static int Variations(string weapon, string act) => Blows[weapon][act].Length;

        public static Attack AttackOf(string weapon, string act)
        {
            Weapon w = Rules.Weapons.Get(weapon switch { "sword" => WeaponId.Sword, "spear" => WeaponId.Spear, "axe" => WeaponId.Axe, "crossbow" => WeaponId.Crossbow, "rapier" => WeaponId.Rapier, _ => WeaponId.Knife });
            return act == "light1" ? w.Light : act == "light2" ? w.FollowUp : act == "riposte" && w.Riposte != null ? w.Riposte : w.Heavy;
        }
    }
}

#nullable enable
using System.Collections.Generic;
using System.Numerics;
using LongNight.Rules;

namespace LongNight.Motion
{
    /// <summary>How something is carried through the town. The names are those of <see cref="TownProp"/>.</summary>
    internal enum Load
    {
        None,
        /// <summary>Held upright by the shaft, like a weapon that nobody needs.</summary>
        Staff,
        /// <summary>Hangs from the left hand and swings.</summary>
        Hung,
        /// <summary>One in each hand.</summary>
        Pair,
        /// <summary>Before the belly in both arms, and on the right shoulder.</summary>
        Arms, Shoulder,
        /// <summary>In the right hand, and in the left one against the breast.</summary>
        Right, Left,
        Cart, Rolled,
        /// <summary>A coffin on the shoulders of four, which is drawn by itself, and a hamper between two, which one of them shows.</summary>
        Bier, Between,
    }

    internal static class Burdens
    {
        public static Load Of(string? prop) => prop switch
        {
            TownProp.Pole => Load.Staff, TownProp.Broom => Load.Staff, TownProp.Shovel => Load.Staff, TownProp.Halberd => Load.Staff, TownProp.Basket => Load.Hung, TownProp.WatchLight => Load.Hung, TownProp.Buckets => Load.Pair,
            TownProp.Crate => Load.Arms, TownProp.Barrel => Load.Shoulder, TownProp.Bread => Load.Right, TownProp.Mug => Load.Right, TownProp.Book => Load.Left, TownProp.Flowers => Load.Left, TownProp.Handcart => Load.Cart, TownProp.Hoop => Load.Rolled,
            TownProp.Cane => Load.Staff, TownProp.Cross => Load.Staff, TownProp.Bowl => Load.Right, TownProp.HandBell => Load.Right, TownProp.Censer => Load.Hung, TownProp.Chain => Load.Hung, TownProp.Bundle => Load.Arms, TownProp.Sack => Load.Shoulder, TownProp.Infant => Load.Left,
            TownProp.CoffinRight => Load.Bier, TownProp.CoffinLeft => Load.Bier, TownProp.Hamper => Load.Between, TownProp.HamperEnd => Load.Between, _ => Load.None,
        };

        /// <summary>The mesh in Art/Characters/Gear.</summary>
        public static string MeshOf(string prop, bool reads) => prop switch { TownProp.WatchLight => "lantern", TownProp.Buckets => "bucket", TownProp.Book => reads ? "book_open" : "book", _ => prop };

        /// <summary>The tool in the right hand, for work that names one.</summary>
        public static string? ToolOf(string work) => work switch { "hammer" => "hammer", Pastime.Nail => "hammer", Pastime.BoardUp => "hammer", Pastime.Saw => "saw", Pastime.Chop => "maul", Pastime.Scrub => "brush", _ => null };

        /// <summary>Half the width of a thing that hangs, and its length below the hand.</summary>
        public static Vector2 HangOf(string mesh) => mesh switch { "basket" => new Vector2(0.17f, 0.43f), "bucket" => new Vector2(0.13f, 0.50f), "censer" => new Vector2(0.06f, 0.72f), "chain" => new Vector2(0.03f, 0.10f), _ => new Vector2(0.09f, 0.42f) };
    }

    /// <summary>Work and small occupations that the rules name, as endless movements over a standing body.</summary>
    internal static partial class Works
    {
        private static readonly Dictionary<string, Track> All = new Dictionary<string, Track>();
        /// <summary>The movement of an act, or nothing when people just stand while they do it.</summary>
        public static Track? Of(string act, string? prop)
        {
            if (act == Pastime.Pour && prop == TownProp.Barrel) act = "pour_cask"; else if (act == Pastime.Read && prop == TownProp.Book) act = "read_book"; else if (act == Pastime.Pray && prop == TownProp.Book) act = "read_book"; else if (act == Pastime.Mourn && prop == TownProp.Flowers) act = "lay";
            return All.TryGetValue(act, out Track? t) ? t : null;
        }
        public static IEnumerable<string> Names => All.Keys;
        public static bool IsLifting(string name) => name == Pastime.Load || name == Pastime.Unpack || name == Pastime.Pack || name == "pour_cask";
        /// <summary>Whether both hands leave whatever hung from them.</summary>
        public static bool SetsDown(string act) => act == Pastime.Draw || act == Pastime.Pour || act == Pastime.Load || act == Pastime.Unpack || act == Pastime.Pack || act == Pastime.Shutter || act == Pastime.Knock
            || act == Pastime.Converse || act == Pastime.Answer || act == Pastime.Haggle || act == Pastime.Bargain || act == Pastime.Give || act == Pastime.Take || act == Pastime.Argue || act == Pastime.Greet || act == Pastime.Kneel || act == Pastime.Sit || act == Pastime.CountCoins || act == Pastime.Saw || act == Pastime.Nail || act == Pastime.Chop || act == Pastime.BoardUp || act == Pastime.Scrub || act == Pastime.Eat;

        private static Blow New(string name, float seconds) { var b = new Blow(name) { Settle = 0 }; Later.Add((b, seconds)); return b; }
        private static readonly List<(Blow, float)> Later = new List<(Blow, float)>();

        static Works()
        {
            Streets();
            Sweep(); Dig(); Lamp(); Well(); Pour(); Cask(); Lift(Pastime.Load, 3.2f, 0); Lift(Pastime.Unpack, 2.9f, 0.6f); Lift(Pastime.Pack, 3, -0.6f); Buy(); Trade(); Eat(); Drink(); Argue(); Read(); Book(); Mourn(); Lay(); Pray(); Preach(); Shutter(); Knock(); Look(); Play(); Guard();
            Crafts();
            // Hips are put over the middle, so the feet belong there as well, whichever way of standing lies below.
            foreach ((Blow b, float seconds) in Later) { if (b.Steps.Count == 0) { if (All.Count % 2 == 0) b.Stance(-0.065f, 0.035f, -0.15f, 0.070f, -0.035f, 0.3f); else b.Stance(-0.070f, -0.030f, -0.3f, 0.065f, 0.035f, 0.15f); } All[b.Name] = new Track(b, seconds, 1, 1); }
        }

        private static void Sweep()
        {
            // A long stroke across, a flick, and back without touching. The feet stand wide, and the back does the work.
            Blow b = New(Pastime.Sweep, 1.7f).Stance(-0.10f, 0.05f, -0.1f, 0.11f, -0.06f, 0.4f);
            b.At(0).Still().Hips(0.018f, -0.030f, 0.005f).Hip(0.10f, 0.20f).Chest(0.30f, 0.34f, -0.04f).Head(0.42f, 0.15f).Right(0.13f, 0.69f, 0.225f).Aim(0.40f, -0.82f, 0.40f).Both(0.42f).Elbows(0.5f, 0.2f);
            b.At(0.40f).Hips(-0.016f, -0.038f, 0.015f).Hip(0.12f, -0.08f).Chest(0.38f, -0.14f, 0.04f).Right(0.05f, 0.67f, 0.27f).Aim(-0.30f, -0.84f, 0.44f);
            b.At(0.50f).Still().Chest(0.34f, -0.24f, 0.05f).Right(0.04f, 0.68f, 0.27f).Aim(-0.42f, -0.80f, 0.42f);
            b.At(0.75f).Hips(0.004f, -0.024f, 0.005f).Hip(0.09f, 0.08f).Chest(0.26f, 0.08f).Right(0.09f, 0.71f, 0.25f).Aim(0.0f, -0.78f, 0.60f); b.Again(1, 0).Still();
        }
        private static void Dig()
        {
            Blow b = New(Pastime.Dig, 3.4f).Stance(-0.09f, 0.10f, 0, 0.10f, -0.09f, 0.5f);
            b.At(0).Hips(0, -0.02f, 0).Hip(0.06f, 0.2f).Chest(0.22f, 0.25f).Head(0.35f, 0).Right(0.15f, 0.64f, 0.22f).Aim(-0.10f, -0.80f, 0.58f).Both(0.46f).Elbows(0.5f, 0.2f);
            b.At(0.12f).Still().Hips(0, 0, -0.02f).Chest(0.14f, 0.3f).Right(0.16f, 0.69f, 0.22f).Aim(-0.10f, -0.83f, 0.54f);
            b.At(0.20f).Still().Hips(0, -0.065f, 0.03f).Hip(0.18f, 0.1f).Chest(0.52f, 0.10f).Head(0.55f, 0).Right(0.13f, 0.51f, 0.26f).Aim(-0.10f, -0.88f, 0.44f);
            b.At(0.34f).Still().Hips(0, -0.085f, 0.035f).Chest(0.58f, 0.10f).Right(0.13f, 0.44f, 0.25f).Aim(-0.10f, -0.80f, 0.58f);
            b.At(0.48f).Hips(0, -0.09f, 0.01f).Hip(0.16f, 0.1f).Chest(0.48f, 0.0f).Right(0.17f, 0.46f, 0.10f).Aim(-0.20f, -0.22f, 0.95f);
            b.At(0.60f).Hips(-0.01f, -0.035f, 0).Hip(0.06f, -0.2f).Chest(0.24f, -0.55f, 0.05f).Head(0.25f, -0.4f).Right(0.06f, 0.58f, 0.23f).Aim(-0.80f, 0.05f, 0.60f);
            b.At(0.66f).Still().Chest(0.18f, -0.85f, 0.06f).Head(0.2f, -0.7f).Right(0.0f, 0.66f, 0.26f).Aim(-0.97f, 0.18f, 0.16f); b.Again(1, 0);
        }
        private static void Lamp()
        {
            // On the toes, eyes on the wick, and a small stir at the top until it takes.
            Blow b = New(Pastime.Light, 1.7f);
            b.At(0).Hips(0, 0, 0).Chest(0.02f, 0.05f).Head(-0.15f, 0).Right(0.09f, 0.72f, 0.215f).Aim(0, 0.99f, 0.10f).Both(-0.40f).Elbows(0.3f, 0.1f);
            b.At(0.34f).Hips(0, 0.012f, 0.010f).Hip(-0.04f, 0).Chest(-0.14f, 0.06f).Head(-0.55f, 0).Right(0.08f, 0.93f, 0.215f).Aim(-0.02f, 0.97f, 0.22f).Elbows(0.7f, 0.2f);
            b.At(0.50f).Right(0.09f, 0.945f, 0.215f).Aim(-0.05f, 0.97f, 0.22f); b.At(0.62f).Right(0.075f, 0.95f, 0.215f).Aim(0.02f, 0.97f, 0.23f); b.At(0.74f).Still().Right(0.08f, 0.94f, 0.215f).Aim(-0.02f, 0.97f, 0.22f); b.Again(1, 0);
            Blow d = New(Pastime.Douse, 1.1f); d.Keys.AddRange(b.Keys);
        }
        private static void Well()
        {
            // Hand over hand on the rope.
            Blow b = New(Pastime.Draw, 1.9f).Stance(-0.09f, 0.06f, -0.2f, 0.10f, -0.05f, 0.4f);
            b.At(0).Hips(0, -0.035f, 0.01f).Hip(0.10f, 0.05f).Chest(0.28f, 0.14f).Head(0.45f, 0).Right(0.05f, 0.88f, 0.25f).Left(-0.03f, 0.56f, 0.20f).Elbows(0.6f, 0.4f);
            b.At(0.45f).Hips(0, -0.055f, -0.02f).Chest(0.36f, -0.12f).Right(0.04f, 0.56f, 0.20f).Left(-0.04f, 0.62f, 0.21f); b.At(0.55f).Hips(0, -0.04f, 0.01f).Chest(0.28f, -0.15f).Left(-0.05f, 0.88f, 0.25f).Right(0.03f, 0.56f, 0.20f).Elbows(0.4f, 0.6f);
            b.At(0.95f).Hips(0, -0.055f, -0.02f).Chest(0.36f, 0.10f).Left(-0.04f, 0.56f, 0.20f).Right(0.04f, 0.62f, 0.21f); b.Again(1, 0);
        }
        private static void Pour()
        {
            Blow b = New(Pastime.Pour, 5).Stance(-0.09f, 0.08f, 0, 0.10f, -0.05f, 0.4f);
            b.At(0).Hips(0, -0.02f, 0).Hip(0.04f, 0).Chest(0.14f, 0).Head(0.3f, 0).Right(0.13f, 0.52f, 0.12f).Left(-0.13f, 0.50f, 0.12f).Elbows(0.2f, 0.2f);
            b.At(0.18f).Hips(0, -0.045f, 0.01f).Chest(0.30f, 0.05f).Right(0.06f, 0.70f, 0.24f).Left(-0.02f, 0.46f, 0.26f).Elbows(0.6f, 0.2f); b.At(0.75f).Still().Hips(0, -0.055f, 0.015f).Hip(0.08f, 0).Chest(0.40f, 0.02f).Right(0.05f, 0.64f, 0.29f).Left(-0.02f, 0.54f, 0.27f); b.Again(1, 0);
        }
        private static void Cask()
        {
            Blow b = New("pour_cask", 7).Stance(-0.10f, 0.08f, 0, 0.11f, -0.05f, 0.4f); b.At(0).Hips(0, -0.03f, -0.01f).Hip(0, 0).Chest(-0.02f, 0).Head(0.3f, 0).Right(0.11f, 0.62f, 0.24f).Left(-0.11f, 0.62f, 0.24f).Elbows(0.4f, 0.4f);
            b.At(0.2f).Hips(0, -0.04f, 0).Chest(0.10f, 0).Right(0.11f, 0.68f, 0.26f).Left(-0.11f, 0.64f, 0.27f); b.At(0.8f).Still().Hips(0, -0.05f, 0.01f).Chest(0.18f, 0).Right(0.11f, 0.73f, 0.27f).Left(-0.11f, 0.64f, 0.29f); b.Again(1, 0);
        }
        private static void Lift(string name, float seconds, float turn)
        {
            // Down from the knees, and up with a straight back.
            Blow b = New(name, seconds).Stance(-0.11f, 0.05f, -0.2f, 0.12f, -0.05f, 0.4f);
            b.At(0).Hips(0, -0.02f, -0.01f).Hip(0, 0).Chest(-0.04f, 0).Head(0.15f, 0).Right(0.115f, 0.58f, 0.23f).Left(-0.115f, 0.58f, 0.23f).Elbows(0.3f, 0.3f);
            b.At(0.20f).Hips(0, -0.10f, -0.04f).Hip(0.2f, turn * 0.3f).Chest(0.50f, turn * 0.7f).Head(0.5f, turn).Right(0.115f + turn * 0.12f, 0.40f, 0.27f).Left(-0.115f + turn * 0.12f, 0.40f, 0.27f);
            b.At(0.34f).Still().Hips(0, -0.21f, -0.06f).Hip(0.30f, turn * 0.3f).Chest(0.68f, turn * 0.7f).Right(0.115f + turn * 0.12f, 0.22f, 0.27f).Left(-0.115f + turn * 0.12f, 0.22f, 0.27f);
            b.At(0.50f).Still().Hips(0, -0.215f, -0.055f).Chest(0.72f, turn * 0.7f); b.At(0.70f).Hips(0, -0.09f, -0.03f).Hip(0.10f, 0).Chest(0.24f, 0).Head(0.2f, 0).Right(0.115f, 0.45f, 0.24f).Left(-0.115f, 0.45f, 0.24f); b.At(0.84f).Hips(0, -0.005f, -0.02f).Chest(-0.10f, 0).Right(0.115f, 0.60f, 0.22f).Left(-0.115f, 0.60f, 0.22f); b.Again(1, 0);
        }
        private static void Buy()
        {
            Blow b = New(Pastime.Buy, 6); b.At(0).Still().Hips(0.01f, 0, 0).Chest(0.10f, 0.05f).Head(0.30f, 0.1f).Right(0.12f, 0.56f, 0.16f).Elbows(0.2f, 0);
            b.At(0.16f).Hips(0.005f, -0.01f, 0.01f).Chest(0.24f, -0.10f).Head(0.35f, -0.15f).Right(0.05f, 0.62f, 0.31f); b.At(0.24f).Still().Right(0.04f, 0.61f, 0.32f); b.At(0.40f).Chest(0.12f, 0).Head(0.1f, 0.05f).Right(0.05f, 0.70f, 0.20f).Elbows(0.5f, 0);
            b.At(0.56f).Still().Head(0.25f, 0).Right(0.04f, 0.69f, 0.19f); b.At(0.70f).Head(0, 0).Chest(0.06f, 0).Right(0.09f, 0.64f, 0.25f); b.At(0.82f).Still().Right(0.08f, 0.62f, 0.28f); b.Again(1, 0).Still();
        }
        private static void Trade()
        {
            Blow b = New(Pastime.Trade, 7.5f); b.At(0).Still().Hips(0, -0.01f, 0.01f).Hip(0.04f, 0).Chest(0.14f, 0).Head(0.05f, 0).Right(0.17f, 0.565f, 0.20f).Left(-0.17f, 0.565f, 0.20f).Elbows(0.3f, 0.3f);
            b.At(0.14f).Chest(0.10f, 0.15f, -0.02f).Head(0, -0.1f, 0.08f).Right(0.22f, 0.68f, 0.24f).Elbows(0.4f, 0.3f); b.At(0.22f).Still().Right(0.25f, 0.70f, 0.22f); b.At(0.34f).Chest(0.22f, 0).Head(0.35f, 0.1f).Right(0.10f, 0.58f, 0.27f);
            b.At(0.46f).Still().Right(0.02f, 0.575f, 0.28f); b.At(0.58f).Chest(0.10f, -0.15f, 0.02f).Head(0, 0.1f, -0.06f).Left(-0.22f, 0.69f, 0.23f).Right(0.17f, 0.565f, 0.20f); b.At(0.68f).Still().Left(-0.24f, 0.70f, 0.22f); b.Again(1, 0).Still();
        }
        private static void Eat()
        {
            Blow b = New(Pastime.Eat, 5.5f); b.At(0).Still().Hips(0.01f, 0, 0).Chest(0.04f, 0.04f).Head(0.05f, 0).Right(0.10f, 0.66f, 0.18f).Elbows(0.3f, 0);
            b.At(0.12f).Head(0.16f, 0.05f).Chest(0.08f, 0).Right(0.055f, 0.865f, 0.155f).Elbows(0.5f, 0); b.At(0.19f).Still().Head(0.10f, 0.05f).Right(0.050f, 0.875f, 0.150f); b.At(0.25f).Head(-0.04f, 0).Right(0.07f, 0.84f, 0.19f); b.At(0.36f).Still().Chest(0.04f, 0.04f).Right(0.10f, 0.67f, 0.18f).Head(0.03f, -0.15f); b.At(0.70f).Still().Head(0, 0.2f).Right(0.10f, 0.655f, 0.18f); b.Again(1, 0).Still();
        }
        private static void Drink()
        {
            Blow b = New(Pastime.Drink, 7); b.At(0).Still().Hips(-0.01f, 0, 0).Chest(0.02f, 0.04f).Head(0.02f, 0).Right(0.09f, 0.67f, 0.19f).Elbows(0.3f, 0);
            b.At(0.10f).Right(0.05f, 0.86f, 0.17f).Head(0.02f, 0).Elbows(0.6f, 0); b.At(0.17f).Chest(-0.08f, 0).Head(-0.34f, 0).Right(0.045f, 0.905f, 0.155f).Elbows(0.9f, 0); b.At(0.27f).Still().Chest(-0.11f, 0).Head(-0.44f, 0).Right(0.045f, 0.92f, 0.145f); b.At(0.37f).Chest(0, 0).Head(0.05f, 0).Right(0.08f, 0.74f, 0.21f).Elbows(0.4f, 0); b.At(0.45f).Still().Chest(0.04f, 0.04f).Right(0.09f, 0.67f, 0.19f); b.At(0.75f).Still().Head(0.02f, 0.18f); b.Again(1, 0).Still();
        }
        private static void Argue()
        {
            Blow b = New(Pastime.Argue, 4.2f).Stance(-0.08f, 0.07f, 0, 0.09f, -0.06f, 0.5f); b.At(0).Hips(0, -0.01f, 0.01f).Chest(0.10f, 0.15f).Head(0.02f, 0).Right(0.14f, 0.66f, 0.18f).Left(-0.15f, 0.60f, 0.15f).Elbows(0.4f, 0.3f);
            b.At(0.12f).Hips(0, -0.015f, 0.025f).Chest(0.18f, -0.15f).Head(0.10f, 0).Right(0.05f, 0.76f, 0.30f).Elbows(0.4f, 0.3f); b.At(0.18f).Right(0.05f, 0.70f, 0.30f); b.At(0.24f).Right(0.05f, 0.77f, 0.30f); b.At(0.30f).Right(0.05f, 0.69f, 0.30f).Head(0.14f, 0);
            b.At(0.44f).Still().Hips(0, 0, -0.01f).Chest(-0.06f, 0).Head(-0.10f, 0, 0.12f).Right(0.25f, 0.68f, 0.14f).Left(-0.25f, 0.68f, 0.14f).Elbows(0.5f, 0.5f); b.At(0.58f).Still().Head(-0.08f, 0.2f, 0.10f); b.At(0.74f).Chest(0.14f, 0.2f).Head(0.05f, -0.1f).Left(-0.05f, 0.72f, 0.28f).Right(0.16f, 0.58f, 0.12f); b.At(0.82f).Left(-0.05f, 0.66f, 0.29f); b.Again(1, 0);
        }
        private static void Read()
        {
            Blow b = New(Pastime.Read, 9); b.At(0).Still().Hips(0.012f, 0, 0.01f).Chest(0.04f, 0).Head(-0.10f, -0.2f).Right(0.045f, 0.80f, 0.155f).Left(0.05f, 0.62f, 0.14f).Elbows(0.2f, 0.4f); b.At(0.3f).Head(-0.06f, 0.2f); b.At(0.33f).Head(-0.02f, -0.2f); b.At(0.6f).Hips(-0.01f, 0, 0.015f).Head(0.02f, 0.2f); b.At(0.63f).Head(0.06f, -0.2f); b.At(0.9f).Head(0.10f, 0.2f); b.Again(1, 0).Still();
        }
        private static void Book()
        {
            Blow b = New("read_book", 11); b.At(0).Still().Hips(0, 0, 0).Chest(0.07f, 0).Head(0.42f, -0.08f).Left(-0.05f, 0.68f, 0.23f).Right(0.075f, 0.68f, 0.23f).Elbows(0.2f, 0.25f); b.At(0.45f).Still().Hips(0.008f, 0, 0).Head(0.46f, 0.10f); b.At(0.52f).Right(0.07f, 0.72f, 0.22f); b.At(0.58f).Right(-0.02f, 0.72f, 0.23f).Head(0.42f, -0.05f); b.At(0.66f).Still().Right(0.075f, 0.68f, 0.23f); b.Again(1, 0).Still();
        }
        private static void Mourn()
        {
            Blow b = New(Pastime.Mourn, 9); b.At(0).Still().Hips(0, -0.006f, 0).Hip(0.03f, 0).Chest(0.16f, 0).Head(0.50f, 0.05f).Right(0.028f, 0.555f, 0.160f).Left(-0.028f, 0.545f, 0.160f).Elbows(0.1f, 0.1f); b.At(0.35f).Still().Hips(0.006f, -0.010f, 0).Chest(0.20f, 0.03f).Head(0.56f, -0.04f); b.At(0.42f).Still().Chest(0.12f, 0.03f).Head(0.46f, -0.02f); b.At(0.55f).Still().Chest(0.19f, 0).Head(0.55f, 0); b.Again(1, 0).Still();
        }
        private static void Lay()
        {
            // With flowers: they are bent over, laid straight, and looked at for a long time.
            Blow b = New("lay", 16).Stance(-0.07f, 0.06f, 0, 0.08f, -0.07f, 0.4f); b.At(0).Still().Hips(0, -0.006f, 0).Hip(0.03f, 0).Chest(0.14f, 0).Head(0.45f, 0).Right(0.045f, 0.62f, 0.17f).Left(-0.02f, 0.64f, 0.17f).Elbows(0.2f, 0.2f); b.At(0.16f).Still().Head(0.5f, 0.05f);
            b.At(0.28f).Still().Hips(0, -0.10f, -0.06f).Hip(0.45f, 0).Chest(1.05f, 0.05f).Head(1.0f, 0).Right(0.09f, 0.26f, 0.30f).Left(-0.02f, 0.22f, 0.33f); b.At(0.42f).Still().Hips(0, -0.105f, -0.06f).Right(0.03f, 0.24f, 0.31f); b.At(0.56f).Still().Hips(0, -0.01f, 0).Hip(0.03f, 0).Chest(0.18f, 0).Head(0.52f, 0).Right(0.045f, 0.62f, 0.17f).Left(-0.02f, 0.64f, 0.17f); b.At(0.8f).Still().Chest(0.13f, 0.03f).Head(0.44f, -0.05f); b.Again(1, 0).Still();
        }
        private static void Pray()
        {
            Blow b = New(Pastime.Pray, 8); b.At(0).Still().Hips(0, -0.008f, 0).Chest(0.14f, 0).Head(0.46f, 0).Right(0.018f, 0.755f, 0.165f).Left(-0.018f, 0.755f, 0.165f).Elbows(0.15f, 0.15f); b.At(0.4f).Still().Hips(0, -0.012f, 0.006f).Chest(0.20f, 0).Head(0.55f, 0); b.At(0.7f).Still().Chest(0.12f, 0).Head(0.36f, 0); b.Again(1, 0).Still();
        }
        private static void Preach()
        {
            Blow b = New(Pastime.Preach, 9.5f).Stance(-0.08f, 0.05f, 0, 0.09f, -0.06f, 0.4f); b.At(0).Still().Hips(0, 0, 0).Chest(0, 0.05f).Head(-0.05f, 0).Left(-0.06f, 0.67f, 0.19f).Right(0.13f, 0.62f, 0.20f).Elbows(0.3f, 0.2f);
            b.At(0.12f).Chest(-0.10f, 0.15f).Head(-0.22f, 0.15f).Right(0.17f, 1.00f, 0.13f).Elbows(0.6f, 0.2f); b.At(0.26f).Still().Hips(0.008f, 0.004f, 0).Chest(-0.13f, 0.18f).Head(-0.26f, 0.2f).Right(0.17f, 1.04f, 0.10f); b.At(0.34f).Chest(0.14f, -0.05f).Head(0.05f, 0).Right(0.08f, 0.80f, 0.30f); b.At(0.42f).Still().Right(0.07f, 0.72f, 0.31f).Head(0.10f, -0.2f);
            b.At(0.54f).Still().Chest(0.08f, 0).Head(0.42f, -0.05f).Right(0.08f, 0.66f, 0.21f); b.At(0.66f).Still().Head(0.40f, 0.05f); b.At(0.78f).Chest(-0.05f, 0.25f).Head(-0.05f, 0.35f).Right(0.27f, 0.80f, 0.16f); b.At(0.88f).Still().Right(0.29f, 0.80f, 0.12f); b.Again(1, 0).Still();
        }
        private static void Shutter()
        {
            Blow b = New(Pastime.Shutter, 2.5f).Stance(-0.08f, 0.05f, 0, 0.09f, -0.04f, 0.3f); b.At(0).Hips(0, 0, 0).Chest(0.04f, 0).Head(-0.05f, 0).Right(0.10f, 0.62f, 0.18f).Left(-0.10f, 0.62f, 0.18f).Elbows(0.3f, 0.3f); b.At(0.2f).Still().Hips(0, 0.004f, 0.015f).Chest(0.10f, 0).Right(0.05f, 0.88f, 0.29f).Left(-0.05f, 0.88f, 0.29f).Elbows(0.5f, 0.5f);
            b.At(0.62f).Still().Hips(0, 0, 0.005f).Chest(0.02f, 0).Right(0.33f, 0.86f, 0.17f).Left(-0.33f, 0.86f, 0.17f).Elbows(0.5f, 0.5f); b.At(0.70f).Right(0.34f, 0.86f, 0.13f).Left(-0.34f, 0.86f, 0.13f); b.Again(1, 0);
        }
        private static void Knock()
        {
            Blow b = New(Pastime.Knock, 2.6f); b.At(0).Still().Hips(0, 0, 0.005f).Chest(0.04f, 0).Head(-0.02f, 0).Right(0.06f, 0.82f, 0.19f).Elbows(0.3f, 0); for (int i = 0; i < 3; i++) { b.At(0.10f + i * 0.09f).Chest(0.08f, -0.04f).Right(0.05f, 0.83f, 0.27f); b.At(0.145f + i * 0.09f).Right(0.055f, 0.835f, 0.20f); }
            b.At(0.45f).Still().Chest(0.05f, 0).Head(0.02f, 0.25f, 0.12f).Right(0.09f, 0.70f, 0.17f); b.At(0.85f).Still().Head(0.02f, 0.2f, 0.14f); b.Again(1, 0).Still();
        }
        private static void Look()
        {
            Blow b = New(Pastime.Look, 8.5f); b.At(0).Still().Hips(0.015f, 0, 0).Chest(-0.02f, 0).Head(0, 0).Right(0.17f, 0.52f, 0.05f).Elbows(0, 0); b.At(0.12f).Chest(0.02f, -0.1f).Head(-0.05f, -0.2f).Right(0.035f, 0.945f, 0.155f).Elbows(0.9f, 0); b.At(0.36f).Still().Chest(0.02f, 0.15f).Head(-0.03f, 0.45f).Right(0.09f, 0.945f, 0.14f); b.At(0.48f).Chest(0, 0).Head(0, 0.1f).Right(0.17f, 0.52f, 0.05f).Elbows(0, 0); b.At(0.75f).Still().Hips(-0.015f, 0, 0).Head(0.05f, -0.45f); b.Again(1, 0).Still();
        }
        private static void Play()
        {
            // Hopping on the spot, with arms that do not know where to go.
            Blow b = New(Pastime.Play, 1.5f); b.At(0).Hips(0, -0.045f, 0).Hip(0.08f, 0).Chest(0.20f, 0.1f).Head(0, 0).Right(0.17f, 0.55f, 0.02f).Left(-0.17f, 0.55f, 0.02f).Elbows(0.4f, 0.4f); b.At(0.17f).Hips(0.01f, 0.02f, 0.01f).Chest(-0.05f, 0).Head(-0.15f, 0).Right(0.24f, 0.88f, 0.08f).Left(-0.24f, 0.84f, 0.08f).Elbows(0.8f, 0.8f).Raise(0.045f, 0.045f); b.At(0.30f).Hips(0, -0.05f, 0).Chest(0.22f, 0).Right(0.18f, 0.60f, 0.10f).Left(-0.18f, 0.60f, 0.10f).Raise(0, 0);
            b.At(0.5f).Hips(0.02f, -0.03f, 0).Chest(0.10f, 0.35f, -0.08f).Head(0, 0.2f, -0.1f).Right(0.20f, 0.75f, 0.10f).Raise(0.075f, 0); b.At(0.66f).Hips(0, -0.05f, 0).Raise(0, 0); b.At(0.82f).Hips(-0.02f, -0.03f, 0).Chest(0.10f, -0.35f, 0.08f).Head(0, -0.2f, 0.1f).Left(-0.20f, 0.75f, 0.10f).Raise(0, 0.075f); b.Again(1, 0).Raise(0, 0);
        }
        private static void Guard()
        {
            Blow b = New(Pastime.Guard, 13); b.At(0).Still().Hips(0.012f, -0.004f, 0).Hip(0, 0.05f, 0.03f).Chest(-0.05f, 0.03f).Head(0, 0.35f).Left(-0.150f, 0.605f, 0.085f).Elbows(0, 0.7f); b.At(0.28f).Still().Head(0.03f, 0.40f); b.At(0.36f).Still().Hips(0.004f, -0.002f, 0).Head(0, -0.05f); b.At(0.55f).Still().Hips(-0.014f, -0.004f, 0).Hip(0, -0.05f, -0.03f).Chest(-0.05f, -0.05f).Head(0, -0.45f); b.At(0.82f).Still().Head(0.04f, -0.38f); b.Again(1, 0).Still();
        }
    }
}

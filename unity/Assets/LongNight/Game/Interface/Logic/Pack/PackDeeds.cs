#nullable enable
using System;
using System.Collections.Generic;
using LongNight.Rules;

namespace LongNight.Interface
{
    /// <summary>Something that can be done with a thing.</summary>
    public readonly struct PackDeed
    {
        public PackDeed(string name, string text, bool isReady = true, int to = 0) { Name = name; Text = text; IsReady = isReady; To = to; }
        /// <summary>Stays the same while the words change, so that the focus finds its way back.</summary>
        public string Name { get; }
        public string Text { get; }
        /// <summary>False when the server would refuse. The quiet line says why.</summary>
        public bool IsReady { get; }
        /// <summary>The companion who is given something.</summary>
        public int To { get; }
        /// <summary>May be done with a single key. Giving away needs a button, because it cannot be taken back.</summary>
        public bool IsQuick => Name == "use" || Name == "hold" || Name == "wear";
        /// <summary>Only the server knows whether somebody is at rest, so nothing sounds as if it were done until it has answered.</summary>
        public bool IsAsked => Name == "wear";
    }

    /// <summary>What can be done with a thing, the likeliest first.</summary>
    public static class PackDeeds
    {
        /// <param name="near">Companions near enough to be given something.</param>
        /// <param name="company">Whether there is anybody else at all.</param>
        /// <param name="all">Is emptied and filled.</param>
        /// <returns>A quiet line to stand under the buttons, or nothing.</returns>
        public static string List(PackThing? t, SelfState self, IReadOnlyList<PartyMember> near, bool company, Pace pace, List<PackDeed> all)
        {
            all.Clear();
            if (t == null) return "";
            if (self.Health <= 0) return "Not while you lie on the ground.";
            if (t.Weapon != null)
            {
                if (!t.IsOn) all.Add(new PackDeed("hold", "Take in hand"));
                return t.IsOn ? self.Weapons.Count > 1 ? "Choose another to compare it with this one." : "It is the only one you have." : "";
            }
            if (t.Trophy != null)
            {
                all.Add(new PackDeed("wear", t.IsOn ? "Take off" : "Wear"));
                // The first of the worn ones makes room, as Words.Wear has it.
                string goes = !t.IsOn && self.Worn.Count >= Trophies.MostWorn ? $"{Trophies.Get(self.Worn[0]).Name} comes off for it. " : "";
                return goes + "Nobody else could use it. It cannot be given or sold.";
            }
            if (t.Count == 0) return "";
            ItemId item = t.Item!.Value;
            string? why = WhyNot(t, self, pace);
            if (Belt.CanUse(item)) all.Add(new PackDeed("use", Words.Use(item, self.Body.Calling), why == null));
            if (item == ItemId.Wood) all.Add(new PackDeed("use", "Make a camp", why == null));
            for (int i = 0; i < near.Count; i++)
            {
                int n = Math.Min(Prices.Handful(item), t.Count);
                all.Add(new PackDeed("give" + near[i].Id, $"Give {(n > 1 ? n + " " : "")}to {near[i].Name}", true, near[i].Id));
            }
            if (Belt.CanUse(item)) all.Add(new PackDeed("belt", t.Belt < 0 ? "Put on the belt" : "Move on the belt"));
            return why ?? (near.Count == 0 && company ? "Whoever stands close to you can be given some of it." : "");
        }

        /// <summary>Why the server would refuse to have it used now, as far as that can be known here. Null when nothing is known against it.</summary>
        public static string? WhyNot(PackThing? t, SelfState self, Pace pace)
        {
            if (!(t?.Item is ItemId item) || t.Count == 0) return null;
            if (item == ItemId.Wood) { int wood = Uses.CampWood(self.Worn); return t.Count < wood ? Uses.NoWood(wood) : null; }
            if (item == ItemId.Yarrow && self.Body.Calling == CallingId.Professor) return null;
            return Uses.WhyNot(item, self.Health, self.MaxHealth, self.Oil, self.Food, self.Sated, pace);
        }
    }
}

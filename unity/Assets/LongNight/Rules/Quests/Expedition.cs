#nullable enable
using System;

namespace LongNight.Rules
{
    /// <summary>What moves an expedition on.</summary>
    public enum TriggerKind { Never, Talk, Leave, Clue, Reach }

    public readonly struct Trigger : IEquatable<Trigger>
    {
        public readonly TriggerKind Kind;
        /// <summary>A person, a clue or a landmark.</summary>
        public readonly string Subject;

        public Trigger(TriggerKind kind, string subject = "") { Kind = kind; Subject = subject; }

        public bool Equals(Trigger other) => Kind == other.Kind && Subject == other.Subject;
        public override bool Equals(object? obj) => obj is Trigger other && Equals(other);
        public override int GetHashCode() => unchecked((int)Kind * 397 ^ (Subject?.GetHashCode() ?? 0));
    }

    public sealed class ExpeditionStage
    {
        internal ExpeditionStage(Trigger until, string title, string text, string? landmark = null, int reward = 0) { Until = until; Title = title; Text = text; Landmark = landmark; Reward = reward; }

        /// <summary>What ends this stage.</summary>
        public Trigger Until { get; }
        public string Title { get; }
        public string Text { get; }
        /// <summary>Shown on the map.</summary>
        public string? Landmark { get; }
        /// <summary>Coin for each traveller when the stage begins.</summary>
        public int Reward { get; }
    }

    public readonly struct QuestState
    {
        public readonly int Stage;
        public readonly string Title, Text;
        /// <summary>Where to go, when the stage names a place.</summary>
        public readonly GroundPoint? Target;

        internal QuestState(int stage, string title, string text, GroundPoint? target) { Stage = stage; Title = title; Text = text; Target = target; }
    }

    /// <summary>The first expedition.</summary>
    public static class Expedition
    {
        private static readonly ExpeditionStage[] Stages =
        {
            new ExpeditionStage(new Trigger(TriggerKind.Talk, "warden_captain"), "The Missing Caravan", "Speak with Captain Ysolde outside the Guild of Wardens, on the east side of the square."),
            new ExpeditionStage(new Trigger(TriggerKind.Leave, "gravehaven"), "Prepare", "Abbey Road is longer than any day. Buy firewood, oil and whatever you believe in, then leave by the north gate.", reward: 40),
            new ExpeditionStage(new Trigger(TriggerKind.Clue, "wagon_ledger"), "The Abbey Road", "Follow the road north and look for signs of Master Corvin’s caravan. Be ready to camp before sunset.", "wagon"),
            new ExpeditionStage(new Trigger(TriggerKind.Clue, "caravan_journal"), "Past the Marrow", "One wagon was abandoned. The rest crossed the toll bridge and went deeper into the Wychwood.", "caravan"),
            new ExpeditionStage(new Trigger(TriggerKind.Reach, "abbey"), "Follow the Road", "Corvin sent a boy ahead with the reliquary. Reach Saint Veyr’s Abbey, on the crag to the north.", "abbey"),
            new ExpeditionStage(new Trigger(TriggerKind.Talk, "prior"), "Sanctuary", "Speak with Prior Anselm before the abbey church.", "abbey"),
            new ExpeditionStage(new Trigger(TriggerKind.Never), "The Long Night", "The boy lives. The reliquary is empty. Prior Anselm says that something walked out of it before it ever left Gravehaven.", reward: 120),
        };

        public static int StageCount => Stages.Length;

        /// <summary>The stage with this number. A number that is too high gives the last one.</summary>
        public static ExpeditionStage Get(int stage) => Stages[Math.Max(0, Math.Min(stage, Stages.Length - 1))];

        public static QuestState StateAt(int stage, WorldMap map)
        {
            ExpeditionStage s = Get(stage);
            Landmark? place = s.Landmark == null ? null : map.FindLandmark(s.Landmark);
            return new QuestState(stage, s.Title, s.Text, place == null ? (GroundPoint?)null : new GroundPoint(place.X, place.Z));
        }
    }
}

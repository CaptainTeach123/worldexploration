#nullable enable
using System.Collections.Generic;

namespace LongNight.Rules
{
    public static class Protocol
    {
        /// <summary>Raise this on any incompatible change.</summary>
        public const int Version = 11;
    }

    /// <summary>
    /// Something that the server tells one client. Messages are never changed after they are sent, so an in-process
    /// client may keep them.
    /// </summary>
    public abstract class ServerMessage { }

    public sealed class WelcomeMessage : ServerMessage
    {
        internal WelcomeMessage(int id, string token, DayCycle cycle, Journal journal, long tick, uint wild = 0) { Id = id; Token = token; Cycle = cycle; Journal = journal; Tick = tick; Wild = wild; }
        public int Id { get; }
        /// <summary>Keep this secret and send it at the next visit.</summary>
        public string Token { get; }
        public DayCycle Cycle { get; }
        public Journal Journal { get; }
        public long Tick { get; }
        /// <summary>Seed of the small animals. Everybody who has it finds the same flock in the same field. See <see cref="WildLife"/>.</summary>
        public uint Wild { get; }
    }

    public sealed class RefusedMessage : ServerMessage
    {
        internal RefusedMessage(string reason) => Reason = reason;
        public string Reason { get; }
    }

    /// <summary>This character is gone. The same connection may join again without a token, as somebody new.</summary>
    public sealed class DeadMessage : ServerMessage
    {
        internal DeadMessage(DeathReport report) => Report = report;
        public DeathReport Report { get; }
    }

    /// <summary>A newcomer has to wait, and why. A welcome follows by itself.</summary>
    public sealed class WaitMessage : ServerMessage
    {
        internal WaitMessage(string reason) => Reason = reason;
        public string Reason { get; }
    }

    public sealed class SnapshotMessage : ServerMessage
    {
        internal SnapshotMessage(long tick, long timeMs, SelfState self, IReadOnlyList<EntityState> entities, WorldState world, QuestState quest, IReadOnlyList<PartyMember> party, IReadOnlyList<TelegraphState> telegraphs)
        {
            Tick = tick; TimeMs = timeMs; Self = self; Entities = entities; World = world; Quest = quest; Party = party; Telegraphs = telegraphs;
        }

        public long Tick { get; }
        /// <summary>Time on the server, for interpolation.</summary>
        public long TimeMs { get; }
        public SelfState Self { get; }
        /// <summary>Everything near enough to matter, without the player.</summary>
        public IReadOnlyList<EntityState> Entities { get; }
        public WorldState World { get; }
        public QuestState Quest { get; }
        public IReadOnlyList<PartyMember> Party { get; }
        /// <summary>Every blow that is on its way or still dangerous.</summary>
        public IReadOnlyList<TelegraphState> Telegraphs { get; }
    }

    public sealed class EventsMessage : ServerMessage
    {
        internal EventsMessage(IReadOnlyList<GameEvent> events) => Events = events;
        public IReadOnlyList<GameEvent> Events { get; }
    }

    /// <summary>
    /// How the town stands: lamps, doors, shutters, windows, smoke, stalls and shops. Sent whole to whoever is near
    /// enough to see it, when something has changed, and at most twice a second.
    /// </summary>
    public sealed class TownMessage : ServerMessage
    {
        internal TownMessage(TownState state) => State = state;
        public TownState State { get; }
    }

    public sealed class PongMessage : ServerMessage
    {
        internal PongMessage(double clock) => Clock = clock;
        public double Clock { get; }
    }
}

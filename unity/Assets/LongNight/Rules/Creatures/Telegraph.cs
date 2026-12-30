#nullable enable
using System;
using System.Collections.Generic;

namespace LongNight.Rules
{
    /// <summary>A blow on its way, as the server keeps it.</summary>
    internal sealed class Telegraph
    {
        private readonly List<int> _passed = new List<int>();

        public Telegraph(int id, int by, Move move, double x, double z, double yaw, double landsAt, GroundPoint[]? points)
        {
            Id = id; By = by; Move = move; X = x; Z = z; Yaw = yaw; LandsAt = landsAt; Points = points ?? Array.Empty<GroundPoint>();
            IsSet = move.Commit <= 0;
        }

        public int Id { get; }
        public int By { get; }
        public Move Move { get; }
        public double X { get; set; }
        public double Z { get; set; }
        public double Yaw { get; set; }
        /// <summary>Server time in seconds.</summary>
        public double LandsAt { get; set; }
        public GroundPoint[] Points { get; }
        /// <summary>The beast can no longer turn it.</summary>
        public bool IsSet { get; set; }
        public bool HasLanded { get; set; }
        /// <summary>Of a demon, and so told only to those near it. A great beast warns everybody.</summary>
        public bool IsLocal { get; set; }
        public Mark Mark => new Mark(X, Z, Yaw, Points);

        public bool Covers(double now, double x, double z) => Move.Shape.Covers(Mark, now - LandsAt, Move.Active, x, z);

        /// <summary>True once for each player, whether the blow hurts them or not.</summary>
        public bool Meets(int player)
        {
            if (_passed.Contains(player)) return false;
            _passed.Add(player);
            return true;
        }
    }

    /// <summary>
    /// A blow that is about to land, as everyone nearby is told of it: which move, where, which way, and when. Draw
    /// <see cref="Move"/>.Shape at <see cref="Mark"/>. It is gone from the snapshot when it is over or was prevented.
    /// </summary>
    public readonly struct TelegraphState
    {
        public readonly int Id, By;
        public readonly Move Move;
        public readonly Mark Mark;
        /// <summary>Server time in milliseconds, like <see cref="SnapshotMessage.TimeMs"/>.</summary>
        public readonly long LandsAtMs;
        /// <summary>Until this is true the beast may still turn, and the mark with it.</summary>
        public readonly bool IsSet;

        internal TelegraphState(int id, int by, Move move, in Mark mark, long landsAtMs, bool isSet) { Id = id; By = by; Move = move; Mark = mark; LandsAtMs = landsAtMs; IsSet = isSet; }

        public long BeginsAtMs => LandsAtMs - (long)Math.Round(Move.Windup * 1000);
        /// <summary>When the last part of it stops being dangerous.</summary>
        public long OverAtMs => LandsAtMs + (long)Math.Round(Move.Lasts * 1000);

        /// <summary>From 0 when the warning begins to 1 when the blow lands.</summary>
        public double Progress(long timeMs) => GameMath.Clamp((timeMs - BeginsAtMs) / (Move.Windup * 1000));
    }
}

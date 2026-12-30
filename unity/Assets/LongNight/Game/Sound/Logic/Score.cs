#nullable enable
using System;

namespace LongNight.Sound
{
    public enum Piece { None, Explore, Dread, Hunt, Boss, Victory, Death }

    /// <summary>What is known about a piece of music.</summary>
    public readonly struct PieceInfo
    {
        public readonly string Name;
        public readonly double Tempo;
        public readonly int Bars, Tiers;
        public readonly bool Loop;

        private PieceInfo(string name, double tempo, int bars, bool loop, int tiers = 1) { Name = name; Tempo = tempo; Bars = bars; Loop = loop; Tiers = tiers; }

        /// <summary>Seconds in a bar of four beats.</summary>
        public double Bar => 240 / Tempo;
        public double Length => Bar * Bars;

        public static PieceInfo Of(Piece piece)
        {
            switch (piece)
            {
                case Piece.Explore: return new PieceInfo("music_explore", 60, 16, true);
                case Piece.Dread: return new PieceInfo("music_dread", 60, 16, true);
                case Piece.Hunt: return new PieceInfo("music_hunt", 120, 32, true);
                case Piece.Boss: return new PieceInfo("music_boss", 120, 32, true, 3);
                case Piece.Victory: return new PieceInfo("music_victory", 60, 8, false);
                case Piece.Death: return new PieceInfo("music_death", 60, 8, false);
                default: return new PieceInfo("", 60, 1, false);
            }
        }
    }

    /// <summary>An order to the player of music. Times are on the audio clock, in seconds.</summary>
    public struct ScoreChange
    {
        /// <summary>The piece that plays from <see cref="At"/> on. None fades to silence.</summary>
        public Piece Piece;
        /// <summary>Which tier is heard, from 0.</summary>
        public int Tier;
        public double At, FadeOut, FadeIn;
        /// <summary>The piece goes on and only its tier changes.</summary>
        public bool SamePiece;
    }

    /// <summary>
    /// Decides which music plays. It changes only on a bar, rises at once and falls slowly, and leaves long rests, because
    /// music that never stops is no longer heard.
    /// </summary>
    public sealed class Score
    {
        /// <summary>Seconds that the machine needs to prepare a piece.</summary>
        private const double Lead = 0.15;

        private readonly Random _random;
        private Piece _playing;
        private int _tier;
        private double _began, _restUntil = 12, _calmSince = double.NegativeInfinity, _ends = double.PositiveInfinity, _busyUntil;
        private bool _won, _died;

        public Score(Random random) => _random = random;

        public Piece Playing => _playing;
        public int Tier => _tier;

        /// <summary>Returns true with an order when something has to change.</summary>
        public bool Step(double now, in MoodFacts m, out ScoreChange change)
        {
            change = default;
            // A piece that has played out is followed by a rest.
            if (_playing != Piece.None && now >= _ends)
            {
                _playing = Piece.None; _tier = 0; _ends = double.PositiveInfinity;
                _restUntil = now + 30 + _random.NextDouble() * 40;
                change = new ScoreChange { Piece = Piece.None, At = now, FadeOut = 6 };
                return true;
            }
            if (now < _busyUntil) return false;

            Piece wanted = Wanted(now, m);
            int tier = wanted == Piece.Boss ? Math.Max(0, Math.Min(2, m.BossPhase - 1)) : 0;
            if (wanted == _playing && tier == _tier) return false;
            if (wanted == _playing)
            {
                double at = NextBar(now, 1);
                _tier = tier; _busyUntil = at;
                change = new ScoreChange { Piece = _playing, Tier = tier, At = at, FadeOut = 0.6, FadeIn = 0.25, SamePiece = true };
                return true;
            }

            bool urgent = Rank(wanted) > Rank(_playing);
            double start = _playing == Piece.None ? now + Lead : NextBar(now, urgent ? 0.5 : 1);
            change = new ScoreChange
            {
                Piece = wanted, Tier = tier, At = start,
                // Before a rush everything stops at once.
                FadeOut = m.Hush > 0.99 && wanted == Piece.None ? 0.15 : m.Hush > 0.5 ? 1.2 : urgent ? 0.7 : 5,
                FadeIn = wanted == Piece.Explore || wanted == Piece.Dread ? 4 : 0.05,
            };
            PieceInfo info = PieceInfo.Of(wanted);
            _playing = wanted; _tier = tier; _began = start; _busyUntil = start;
            _ends = wanted == Piece.None ? double.PositiveInfinity
                : info.Loop ? wanted == Piece.Explore ? start + info.Length * 2 : double.PositiveInfinity
                : start + info.Length;
            if (wanted == Piece.None) _restUntil = now + 20 + _random.NextDouble() * 30;
            return true;
        }

        private Piece Wanted(double now, in MoodFacts m)
        {
            if (!m.Dead) _died = false;
            if (!m.Victory) _won = false;
            if (m.Dead) { if (!_died) { _died = true; return Piece.Death; } return _playing == Piece.Death ? Piece.Death : Piece.None; }
            if (m.Victory) { if (!_won) { _won = true; return Piece.Victory; } return _playing == Piece.Victory ? Piece.Victory : Piece.None; }
            if (_playing == Piece.Victory) return Piece.Victory;
            if (m.BossPhase > 0) { _calmSince = now; return Piece.Boss; }
            // Before a beast there is nothing at all.
            if (m.Hush > 0.5) return Piece.None;
            bool hunted = m.Danger > (_playing == Piece.Hunt ? 0.35 : 0.7), uneasy = m.Danger > (_playing == Piece.Dread ? 0.12 : 0.3);
            if (hunted) { _calmSince = now; return Piece.Hunt; }
            if ((_playing == Piece.Hunt || _playing == Piece.Boss) && now - _calmSince < 8) return _playing;
            if (uneasy) return Piece.Dread;
            if (m.Title) return Piece.Explore;
            if (_playing == Piece.Explore) return Piece.Explore;
            return now >= _restUntil && _playing != Piece.Dread ? m.Night ? Piece.Dread : Piece.Explore : _playing == Piece.Dread && now < _began + PieceInfo.Of(Piece.Dread).Length ? Piece.Dread : Piece.None;
        }

        private static int Rank(Piece p)
        {
            switch (p)
            {
                case Piece.Death: return 6;
                case Piece.Victory: return 5;
                case Piece.Boss: return 4;
                case Piece.Hunt: return 3;
                case Piece.Dread: return 2;
                case Piece.Explore: return 1;
                default: return 0;
            }
        }

        /// <summary>The next bar of what is playing, or a part of one, far enough away to be ready for it.</summary>
        private double NextBar(double now, double part)
        {
            double unit = PieceInfo.Of(_playing).Bar * part;
            double n = Math.Ceiling((now + Lead - _began) / unit);
            return _began + Math.Max(0, n) * unit;
        }
    }
}

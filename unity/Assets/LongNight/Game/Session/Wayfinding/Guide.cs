#nullable enable
using System;
using System.Collections.Generic;
using LongNight.Rules;

namespace LongNight.Session
{
    /// <summary>
    /// Knows where the player wants to go and keeps a way there. The search runs in the <see cref="Study"/>. In between,
    /// a frame only compares a few numbers and makes no garbage.
    /// </summary>
    public sealed class Guide
    {
        /// <summary>Whoever strays further than this from the way gets a new one.</summary>
        private const double Astray = 5;
        private const double Patience = 0.7, Arrival = 3;
        /// <summary>So near the end of a stretch that was only a direction, a real way can be found, and is looked for after every few steps until there is one.</summary>
        private const double Findable = 48, FewSteps = 8;

        private readonly Study _study;
        private readonly object _door = new object();
        private Ways? _ways;
        private Goal? _errand, _chosen;
        private bool _wanders, _wasInside, _asked;
        private int _question, _stage = -1;
        private double _wait;
        private GroundPoint _askedFrom;
        /// <summary>The answer of the study, until the next frame takes it. Guarded by <see cref="_door"/>.</summary>
        private (int Question, Route? Route)? _answer;
        private volatile bool _hasAnswer;

        public Guide(WorldMap map, Study study) { _study = study; Goals = new Goals(map); }

        public Goals Goals { get; }
        /// <summary>Where the expedition leads.</summary>
        public Goal? Errand => _errand;
        /// <summary>What the player has set for themselves, which goes before the errand.</summary>
        public Goal? Chosen => _chosen;
        /// <summary>The player has asked for no goal at all.</summary>
        public bool Wanders => _wanders;
        public Goal? Goal => _chosen ?? (_wanders ? null : _errand);
        /// <summary>Null while there is no goal, and for a moment while the way is looked for.</summary>
        public Route? Route { get; private set; }
        /// <summary>Rises whenever <see cref="Route"/> is another one.</summary>
        public int Version { get; private set; }

        /// <summary>The player has come to a place that they had set for themselves.</summary>
        public event Action<Goal>? Arrived;
        /// <summary>Nobody can walk to what was chosen.</summary>
        public event Action<Goal>? Refused;

        public void SetStage(in QuestState quest)
        {
            if (quest.Stage == _stage) return;
            _stage = quest.Stage;
            Goal? before = Goal;
            _errand = Goals.OfStage(quest.Stage, quest.Title, quest.Target);
            // News of the expedition ends the wandering, but not a way that the player is on.
            _wanders = false;
            if (!ReferenceEquals(before, Goal)) Forget();
        }

        /// <summary>Sets a goal. Null goes back to the errand.</summary>
        public void Choose(Goal? goal) { _chosen = goal; _wanders = false; _asked = false; Forget(); }

        /// <summary>No goal, until the player sets one or the expedition moves on.</summary>
        public void Wander() { _chosen = null; _wanders = true; Forget(); }

        /// <summary>A place on the map that the player pointed at.</summary>
        public void ChoosePlace(GroundPoint at) => Choose(new Goal(GoalKind.Own, "own", "Your mark", at, "mark"));

        /// <summary>To the gate by the shortest way, or back to the errand if that is where the player was going already.</summary>
        /// <returns>True when the gate is now the goal.</returns>
        public bool ToggleWayOut()
        {
            bool isSet = _chosen?.Kind == GoalKind.WayOut;
            Choose(isSet ? null : Goals.WayOut);
            return !isSet;
        }

        private void Forget() { Route = null; Version++; _question++; _wait = 0; }

        public static bool IsInside(double x, double z) => GameMath.Distance(x, z, 0, 0) < Gravehaven.WallRadius + 2;

        /// <summary>Call it once a frame with where the player is drawn.</summary>
        public void Step(double x, double z, double dt)
        {
            bool inside = IsInside(x, z);
            if (_chosen != null)
            {
                // Out of the city, or back in: whichever it was when it was asked for.
                if (!_asked) { _asked = true; _wasInside = inside; }
                bool there = _chosen.Kind == GoalKind.WayOut ? inside != _wasInside : Route != null && ReferenceEquals(Route.Goal, _chosen) && Route.End.DistanceTo(x, z) < Arrival;
                if (there) { Goal was = _chosen; Choose(null); Arrived?.Invoke(was); }
            }
            if (_hasAnswer) Take();
            Route?.Follow(x, z);
            _wait -= dt;
            if (Goal is Goal goal && _wait <= 0 && (Route == null || Route.Off > Astray || (Route.RoughLeft < Findable && _askedFrom.DistanceTo(x, z) > FewSteps))) { _wait = Patience; Ask(goal, new GroundPoint(x, z)); }
        }

        private void Take()
        {
            (int question, Route? route) = (0, null);
            lock (_door) { if (_answer != null) (question, route) = _answer.Value; _answer = null; _hasAnswer = false; }
            if (question != _question || Goal == null) return;
            if (route != null) { Route = route; Version++; return; }
            Goal lost = Goal;
            if (_chosen != null) { Choose(null); Refused?.Invoke(lost); }
            else _wait = 5;
        }

        private void Ask(Goal goal, GroundPoint from)
        {
            int question = ++_question;
            _askedFrom = from;
            GroundPoint to = goal.Id == "gate" && !IsInside(from.X, from.Z) ? Goals.Within : goal.At;
            _study.Ask(map =>
            {
                Route? found = null;
                try
                {
                    _ways ??= new Ways(map);
                    var path = new List<GroundPoint>();
                    if (_ways.TryFind(from, to, path)) found = new Route(goal, path, _ways.Rough);
                }
                // Whatever goes wrong, the player gets an answer. The study keeps the fault.
                finally { lock (_door) { _answer = (question, found); _hasAnswer = true; } }
            }, true);
        }
    }
}

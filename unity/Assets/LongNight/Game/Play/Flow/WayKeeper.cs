#nullable enable
using System;
using System.Collections.Generic;
using LongNight.Interface;
using LongNight.Rules;
using LongNight.Session;
using UnityEngine;

namespace LongNight.Play
{
    /// <summary>Maps and ways during one visit: what is known, where the player wants to go, and the marks that show it.</summary>
    internal sealed class WayKeeper : IDisposable
    {
        /// <summary>Metres ahead at which the mark lies on the ground, and where the next bend is looked for.</summary>
        private const double Ahead = 3.1, Beyond = 5.2, Close = 6;

        private readonly Tools _t;
        private readonly ClientSession _session;
        private readonly Study _study = new Study();
        private readonly Discovery _known;
        private readonly Guide _guide;
        private readonly ChartArt _art;
        private readonly ChartContext _context;
        private readonly string _key;
        private Vector3 _mark, _heading;
        private double _lastX, _lastZ;
        private float _stood, _named, _nextHour, _nextLook;
        private int _stage = -1, _knownSaved, _placesKnown, _routeShown = -1;
        private Goal? _goal;
        private bool _hasMark, _toldFault;

        /// <param name="world">The name under which this world is remembered.</param>
        public WayKeeper(Tools tools, ClientSession session, string world)
        {
            _t = tools; _session = session; _key = "map." + world;
            _known = new Discovery(tools.Profile[_key]);
            _guide = new Guide(session.Map, _study);
            _art = new ChartArt(_study, _known);
            _context = new ChartContext(_guide, _known, _art) { IsNorthUp = tools.Profile["mapnorth"] == "yes" };
            _placesKnown = CountPlaces(); _knownSaved = _known.Version;
            _guide.Arrived += g => Tell(ChartWords.Arrived(g, _context.IsInside));
            _guide.Refused += g => { Tell(ChartWords.Refused(g)); _t.Sound.Play("refuse"); };
            tools.Interface.Maps.Context = _context;
        }

        private void Tell(string text) => _t.Interface.Hud.Note(text);

        /// <summary>
        /// 0 for none, 1 for the maps, 2 for the ground too. Whoever asks for the way out with the key gets to see it, whatever
        /// the settings say: on the maps at least, or on the ground if there is no small map.
        /// </summary>
        private int Guidance => _guide.Chosen?.Kind == GoalKind.WayOut ? Math.Max(_t.Settings.Way, _t.Interface.Maps.Size == SmallMapSize.None ? 2 : 1) : _t.Settings.Way;

        /// <summary>One press, wherever the player stands.</summary>
        public void ToggleWayOut()
        {
            bool isSet = _guide.ToggleWayOut();
            Tell(ChartWords.WayOut(isSet, _context.IsInside, _guide.Goal?.Name ?? ""));
            if (isSet && _context.GateMinutes != 0) Tell(ChartWords.Gate(_context.GateMinutes));
            _t.Sound.Play("ui_accept");
        }

        // --- Every frame ---

        public void Step(SnapshotMessage s, bool up, bool fights, float dt)
        {
            double x = _session.View.X, z = _session.View.Z;
            if (s.Quest.Stage != _stage) { _stage = s.Quest.Stage; _guide.SetStage(s.Quest); _context.QuestTitle = s.Quest.Title; }
            _guide.Step(x, z, dt);
            Learn(s, x, z);
            _art.Step(x, z);

            _context.X = x; _context.Z = z; _context.Yaw = _session.View.Yaw; _context.ViewYaw = _t.Camera.Yaw;
            _context.ShowsWay = Guidance > 0;
            _context.Town = _session.Town;
            if (Time.time > _nextHour)
            {
                _nextHour = Time.time + 0.5f;
                _context.GateMinutes = ChartWords.GateMinutes(s.World, _session.Cycle);
                _context.IsAbed = _guide.Errand is Goal errand && Goals.IsAbed(errand, s.World.Time, _session.Cycle);
                if (_study.Fault != null && !_toldFault) { _toldFault = true; Debug.LogException(_study.Fault); }
            }
            Company(s);
            Mark(x, z, up && !fights && !_t.Interface.IsBusy, dt);
            _t.Interface.Maps.Step(dt);
        }

        private void Learn(SnapshotMessage s, double x, double z)
        {
            _known.Visit(x, z);
            if (Time.time < _nextLook) return;
            _nextLook = Time.time + 1;
            for (int i = 0; i < s.Party.Count; i++) if (s.Party[i].Id != _session.Id) _known.Reveal(s.Party[i].X, s.Party[i].Z);
            int places = CountPlaces();
            if (places == _placesKnown) return;
            // A place with a name is worth writing down at once. The rest is kept when the player leaves.
            _placesKnown = places;
            Keep();
        }

        private int CountPlaces() { int n = 0; foreach (Goal g in _guide.Goals.Places) if (_known.Knows(g.At.X, g.At.Z)) n++; return n; }

        private void Keep()
        {
            _t.Profile["mapnorth"] = _context.IsNorthUp ? "yes" : null;
            if (_known.Version != _knownSaved) { _knownSaved = _known.Version; _t.Profile[_key] = _known.ToText(); }
            _t.Profile.Save();
        }

        /// <summary>Companions nearby are where they are drawn. Of the others the server tells the place to the nearest metre.</summary>
        private void Company(SnapshotMessage s)
        {
            List<ChartMate> mates = _context.Mates;
            mates.Clear();
            for (int i = 0; i < s.Party.Count; i++)
            {
                PartyMember m = s.Party[i];
                if (m.Id == _session.Id) continue;
                bool near = _session.Remotes.TryGetValue(m.Id, out Remote? r);
                mates.Add(new ChartMate { name = m.Name, x = near ? r!.Pose.X : m.X, z = near ? r!.Pose.Z : m.Z, down = m.Down });
            }
        }

        /// <summary>
        /// A mark lies on the ground a few steps ahead and turns towards the next bend. It names the goal when that is new,
        /// when the player stands and wonders, and always when there is no small map to do it.
        /// </summary>
        private void Mark(double x, double z, bool may, float dt)
        {
            Route? route = _guide.Route;
            _stood = GameMath.Distance(x, z, _lastX, _lastZ) < 0.4 * dt ? _stood + dt : 0;
            _lastX = x; _lastZ = z;
            if (!ReferenceEquals(_goal, _guide.Goal)) { _goal = _guide.Goal; _named = 6; }
            _named -= dt;
            if (!may || route == null || Guidance < 2 || route.Left < (_context.Hindrance.Length > 0 ? Ahead : Close)) { if (_hasMark) { _hasMark = false; _t.Interface.Maps.Ahead(null, 0, false); } return; }

            GroundPoint at = route.Ahead(Ahead), to = route.Ahead(Beyond);
            Vector3 wanted = Space.Point(at.X, _session.View.Y, at.Z), heading = Space.Point(to.X, 0, to.Z) - Space.Point(at.X, 0, at.Z);
            // Another way begins elsewhere, and the mark must not fly across the street to it.
            float k = !_hasMark || _routeShown != _guide.Version ? 1 : 1 - Mathf.Exp(-dt * 7);
            _routeShown = _guide.Version; _hasMark = true;
            _mark = Vector3.Lerp(_mark, wanted, k);
            if (heading.sqrMagnitude > 0.01f) _heading = Vector3.Slerp(_heading.sqrMagnitude > 0.01f ? _heading : heading.normalized, heading.normalized, k);
            Vector3 screen = _t.Camera.Camera.WorldToViewportPoint(_mark);
            float turn = Mathf.Atan2(_heading.x, _heading.z) * Mathf.Rad2Deg - _t.Camera.Yaw;
            _t.Interface.Maps.Ahead(new Vector2(screen.x, screen.y), Mathf.Repeat(turn, 360), _named > 0 || _stood > 1.2f || _t.Interface.Maps.Size == SmallMapSize.None);
        }

        public void Dispose()
        {
            _t.Interface.Maps.Context = null;
            Keep();
            _study.Dispose();
            _art.Dispose();
        }
    }
}

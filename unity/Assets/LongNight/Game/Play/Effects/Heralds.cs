#nullable enable
using System.Collections.Generic;
using LongNight.Contracts;
using LongNight.Rules;
using LongNight.Session;
using UnityEngine;

namespace LongNight.Play
{
    /// <summary>
    /// Shows every blow that the server has announced, at the server time that is being drawn, and marks the moment in which
    /// each part of it lands. It never decides anything: who was struck comes from the server.
    /// </summary>
    internal sealed class Heralds
    {
        private readonly Dictionary<int, State> _known = new Dictionary<int, State>();
        private readonly List<int> _over = new List<int>();
        private readonly ITelegraphView _view;
        private readonly Stage _stage;
        private readonly IDecalView _marks;
        private readonly InputReader _input;

        private sealed class State { public int Seen; public bool Landed; public VeilPart Part; public Move Move = null!; }

        public Heralds(ITelegraphView view, Stage stage, IDecalView marks, InputReader input) { _view = view; _stage = stage; _marks = marks; _input = input; }

        /// <summary>How near the most urgent blow is to landing on the player, from 0 to 1.</summary>
        public float Threat { get; private set; }

        public void Step(ClientSession session, float dt)
        {
            int frame = Time.frameCount;
            Threat = 0;
            IReadOnlyList<TelegraphState> all = session.Snapshot!.Telegraphs;
            for (int i = 0; i < all.Count; i++)
            {
                TelegraphState t = all[i];
                string style = Style(t.Move.Veil);
                // What the player does now reaches the server later by a whole round trip. The mark runs ahead by the same,
                // so that a dodge that looks in time is in time.
                double now = session.Snapshot.TimeMs + session.SinceSnapshot * 1000 + System.Math.Min(200, session.Ping);
                for (int n = 0; n < Veils.CountOf(t); n++)
                {
                    if (!Veils.TryPart(t, n, now, out VeilPart p)) continue;
                    float height = Height(p);
                    TelegraphShape shape = VeilView.ToShape(p, p.IsPath ? style + "+path" : style, height);
                    _view.Show(p.Id, shape);
                    if (!_known.TryGetValue(p.Id, out State? s)) _known[p.Id] = s = new State { Move = t.Move };
                    s.Seen = frame; s.Part = p;
                    if (!s.Landed && p.Elapsed >= p.Duration && !p.IsPath) { s.Landed = true; Land(t.Move, p, shape, height); }
                    Gather(t.Move, p, shape, height, dt);
                    if (p.Elapsed < p.Duration && t.Move.Shape.Threatens(t.Mark, session.View.X, session.View.Z)) Threat = Mathf.Max(Threat, (float)(p.Elapsed / p.Duration));
                }
            }
            _over.Clear();
            foreach (KeyValuePair<int, State> s in _known) if (s.Value.Seen != frame) _over.Add(s.Key);
            foreach (int id in _over)
            {
                // The snapshot in which it is gone may come before its last moment was drawn.
                State s = _known[id];
                if (!s.Landed && !s.Part.IsPath && s.Part.Duration - s.Part.Elapsed < 0.12)
                {
                    float height = Height(s.Part);
                    Land(s.Move, s.Part, VeilView.ToShape(s.Part, Style(s.Move.Veil), height), height);
                }
                _view.Clear(id);
                _known.Remove(id);
            }
        }

        private float Height(in VeilPart p) => _stage.World.Surface(Space.Point(p.X, _stage.Ear.y, p.Z), out _);

        private static string Style(Rules.Veil veil)
        {
            switch (veil)
            {
                case Rules.Veil.Frost: return "frost";
                case Rules.Veil.Candle: return "candle";
                case Rules.Veil.Water: return "water";
                case Rules.Veil.Leaves: return "leaves";
                case Rules.Veil.Roots: return "roots";
                default: return "shadow";
            }
        }

        /// <summary>A random point of the ground inside a shape.</summary>
        private static bool Inside(in VeilPart p, in TelegraphShape s, out Vector3 at)
        {
            float r = p.Veil.Reach - 0.8f, x = Random.Range(-r, r), z = Random.Range(-r, r);
            at = s.at + Quaternion.Euler(0, s.yaw, 0) * new Vector3(x, 0, z);
            return p.Veil.Edge(x, z) < 0;
        }

        /// <summary>The world answers before the blow: leaves lift, frost creeps, drops fall upwards.</summary>
        private void Gather(Move move, in VeilPart p, in TelegraphShape s, float height, float dt)
        {
            float progress = Mathf.Clamp01((float)(p.Elapsed / System.Math.Max(0.01, p.Duration)));
            float wanted = dt * Mathf.Min(70, p.Veil.Reach * p.Veil.Reach * 1.6f) * (0.3f + progress);
            for (; wanted > Random.value; wanted--)
            {
                if (!Inside(p, s, out Vector3 at)) continue;
                switch (move.Veil)
                {
                    case Rules.Veil.Frost: _stage.Specks.Throw(Speck.Frost, at, Vector3.up * 0.7f, 0.15f, 1, 0.045f, 1); break;
                    case Rules.Veil.Candle: _stage.Specks.Throw(Speck.Ember, at, Vector3.up * (0.5f + progress), 0.15f, 1, 0.035f, 1); break;
                    case Rules.Veil.Water: _stage.Specks.Throw(Speck.Splash, at, Vector3.up * (1.2f + progress * 1.6f), 0.2f, 1, 0.026f, 0.7f); break;
                    case Rules.Veil.Leaves: _stage.Specks.Throw(Speck.Leaf, at, Vector3.up * (0.8f + progress * 1.4f), 0.6f, 1, 0.1f, 1.1f); break;
                    case Rules.Veil.Roots: _stage.Specks.Throw(Speck.Dust, at, Vector3.up * 0.5f, 0.2f, 1, 0.3f, 0.9f); break;
                    default: if (Random.value < 0.4f) _stage.Specks.Throw(Speck.Dust, at, (s.at - at) * 0.4f + Vector3.up * 0.2f, 0.1f, 1, 0.35f, 0.8f); break;
                }
            }
        }

        private void Land(Move move, in VeilPart p, in TelegraphShape s, float height)
        {
            float weight = Mathf.Clamp01(((float)move.Damage - 30) / 40);
            _stage.Shake(s.at, 0.32f + weight * 0.6f, 14 + weight * 26);
            float near = 1 - Vector3.Distance(s.at, _stage.Ear) / 16;
            if (near > 0) _input.Rumble(near * (0.3f + weight * 0.7f), near * 0.3f, 0.16f + weight * 0.2f);
            int count = Mathf.Clamp((int)(p.Veil.Reach * p.Veil.Reach * 2.2f), 14, 90);
            for (int i = 0; i < count; i++)
            {
                if (!Inside(p, s, out Vector3 at)) continue;
                Vector3 up = Vector3.up * Random.Range(1.4f, 4.2f);
                switch (move.Veil)
                {
                    case Rules.Veil.Frost: _stage.Specks.Throw(Speck.Frost, at, up * 0.6f, 0.8f, 2, 0.07f, 1.1f); break;
                    case Rules.Veil.Candle: _stage.Specks.Throw(Speck.Ember, at, up, 0.7f, 2, 0.05f, 1.2f); break;
                    case Rules.Veil.Water: _stage.Specks.Throw(Speck.Splash, at, up * 1.3f, 0.9f, 3, 0.05f, 0.8f); break;
                    case Rules.Veil.Leaves: _stage.Specks.Throw(Speck.Leaf, at, up, 1.6f, 1, 0.12f, 1.6f); break;
                    default: _stage.Specks.Throw(Speck.Dust, at, up * 0.35f, 0.7f, 1, 0.7f, 1.3f); break;
                }
            }
            string mark = move.Veil == Rules.Veil.Candle ? "scorch" : move.Veil == Rules.Veil.Frost ? "frost" : "claw";
            if (move.Veil != Rules.Veil.Water && move.Veil != Rules.Veil.Leaves) _marks.Mark(mark, s.at + Quaternion.Euler(0, s.yaw, 0) * new Vector3(0, 0, move.Shape.Kind == ShapeKind.Circle || move.Shape.Kind == ShapeKind.Falls ? 0 : p.Veil.Reach * 0.45f), Quaternion.Euler(0, s.yaw, 0) * Vector3.forward, Mathf.Clamp(p.Veil.Reach * 0.9f, 1.4f, 4), 45);
        }
    }
}

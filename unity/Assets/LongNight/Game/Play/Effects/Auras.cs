#nullable enable
using System.Collections.Generic;
using LongNight.Rules;
using LongNight.Session;
using LongNight.View;
using UnityEngine;

namespace LongNight.Play
{
    /// <summary>
    /// What is seen of a Professor's craft, her own and that of others: the ring of her aura, the change to the dark side
    /// and back, the light that goes over to whoever is healed, and the mark on the one whom a spell would go to.
    /// </summary>
    internal sealed class Auras
    {
        private const float Radius = (float)Healing.AuraRadius;
        /// <summary>Beyond this distance from the player only the rings are drawn.</summary>
        private const float FarAway = 45;
        private static readonly Color Gold = new Color(0.86f, 1, 0.45f), Violet = new Color(0.55f, 0.28f, 1);

        private readonly Dictionary<int, Aura> _auras = new Dictionary<int, Aura>();
        private readonly List<int> _over = new List<int>();
        private readonly List<Stream> _streams = new List<Stream>();
        private readonly Stage _stage;
        private readonly OverheadCamera _camera;
        private readonly InputReader _input;
        private readonly Material? _material;
        private readonly GroundRing _choice;
        private readonly ShadowPrey _prey = new ShadowPrey();
        private float _chosen;
        private Vector3 _chosenAt;

        /// <summary>The aura of one Professor.</summary>
        private sealed class Aura
        {
            public GroundRing Mending = null!, Leaves = null!, Shadow = null!, Smoke = null!;
            public Glow Glow = null!;
            public AuraKind Kind;
            public int Seen;
            public float Level, Eager, Flash, Turn, Leaf, Mote, Gloom;
        }

        /// <summary>Something healing on its way to somebody, and what it does there.</summary>
        private sealed class Stream { public CureKind Kind; public int By, Target; public float Age, Owed; public bool Arrived; public Vector3 From, To; public Glow? Glow; }

        public Auras(Stage stage, OverheadCamera camera, InputReader input, Material? material)
        {
            _stage = stage; _camera = camera; _input = input; _material = material;
            if (material != null) RingPicture.Prepare();
            _choice = new GroundRing(stage.Root, material, material == null ? null! : RingPicture.Choice);
        }

        public void Step(ClientSession session, float dt)
        {
            SnapshotMessage s = session.Snapshot!;
            if (s.Self.Aura != null && session.Body != null) Show(session.Id, _stage.Self, new GroundPoint(s.Self.Body.X, s.Self.Body.Z), session.Body.Aura, s.Self.Health > 0, true, session, dt);
            foreach (KeyValuePair<int, Remote> pair in session.Remotes)
                if (pair.Value.State.Aura is AuraKind kind) Show(pair.Key, _stage.Find(pair.Key, session.Id), new GroundPoint(pair.Value.State.X, pair.Value.State.Z), kind, pair.Value.State.Health > 0, false, session, dt);
            _over.Clear();
            foreach (KeyValuePair<int, Aura> a in _auras) if (a.Value.Seen != Time.frameCount) _over.Add(a.Key);
            foreach (int id in _over) { End(_auras[id]); _auras.Remove(id); }
            for (int i = _streams.Count - 1; i >= 0; i--) if (!Flow(_streams[i], session, dt)) { _streams[i].Glow?.Dispose(); _streams.RemoveAt(i); }
        }

        // --- The ring ---

        /// <param name="she">Where she stood in the newest snapshot, in the measures of the rules.</param>
        private void Show(int id, Actor? actor, GroundPoint she, AuraKind kind, bool isUp, bool isSelf, ClientSession session, float dt)
        {
            if (actor == null) return;
            if (!_auras.TryGetValue(id, out Aura? a))
            {
                _auras[id] = a = new Aura { Kind = kind, Turn = id * 37 % 360, Glow = new Glow(_stage.Root, Gold, 7, false, 0.6f) };
                if (_material != null)
                {
                    a.Mending = new GroundRing(_stage.Root, _material, RingPicture.Mending); a.Leaves = new GroundRing(_stage.Root, _material, RingPicture.Leaves);
                    a.Shadow = new GroundRing(_stage.Root, _material, RingPicture.Shadow); a.Smoke = new GroundRing(_stage.Root, _material, RingPicture.Smoke);
                }
            }
            a.Seen = Time.frameCount;
            Vector3 at = actor.Position;
            float shadow = actor.Shadow, away = Vector3.Distance(at, _stage.Ear);
            if (kind != a.Kind) { a.Kind = kind; if (isUp) Burst(a, at, kind, isSelf, away); }
            a.Level = Mathf.MoveTowards(a.Level, isUp ? 1 : 0, dt * 1.4f);
            // At rest it is only a hint of light in the grass. It wakes when there is somebody to mend.
            a.Eager = Mathf.MoveTowards(a.Eager, isUp && IsNeeded(at, session) ? 1 : 0, dt * 0.8f);
            a.Flash = Mathf.MoveTowards(a.Flash, 0, dt * 1.6f);
            a.Turn = Mathf.Repeat(a.Turn + dt * 3, 720);
            if (_material != null)
            {
                float mend = a.Level * (1 - shadow), dark = a.Level * shadow, flash = 1 + a.Flash * 1.6f;
                a.Mending.Show(at, a.Turn * 0.5f, mend * (0.75f + 0.25f * a.Eager), (0.6f + 0.4f * a.Eager) * flash);
                a.Leaves.Show(at, -a.Turn, mend * (0.6f + 0.35f * a.Eager), (0.5f + 0.5f * a.Eager) * flash);
                a.Shadow.Show(at, a.Turn * 2, dark, flash);
                a.Smoke.Show(at, -a.Turn * 5, dark, flash);
            }
            a.Glow.Position = at + Vector3.up * (kind == AuraKind.Shadow ? 0.7f : 1.3f);
            a.Glow.Colour = Color.Lerp(Gold, Violet, shadow);
            // The dark form throws a little light of its own at the ground, or nobody would see it at night.
            a.Glow.Step(a.Level * (shadow * 3 + a.Flash * 26), 0.25f, dt);
            if (shadow * a.Level > 0.5f) _stage.Sound.Loop(-1000 - id, "lamp_loop", at + Vector3.up * 0.4f, 1.6f * a.Level, 0.42f);
            if (away < FarAway && isUp) { Drift(a, actor, at, shadow, dt); if (kind == AuraKind.Shadow && shadow > 0.5f) Feed(at, she, session, dt); }
        }

        private static bool IsNeeded(Vector3 at, ClientSession session)
        {
            SelfState self = session.Snapshot!.Self;
            if (self.Health > 0 && self.Health < self.MaxHealth && IsWithin(at, Space.Point(session.View))) return true;
            foreach (KeyValuePair<int, Remote> pair in session.Remotes)
                if (pair.Value.State.Kind == EntityKind.Player && pair.Value.State.Health is double h && h > 0 && h < 1 && IsWithin(at, Space.Point(pair.Value.Pose))) return true;
            return false;
        }

        private static bool IsWithin(Vector3 at, Vector3 p) { p -= at; p.y = 0; return p.sqrMagnitude <= Radius * Radius; }

        private Vector3 OnRing(Vector3 at, float radius, out Vector3 round)
        {
            float a = Random.value * Mathf.PI * 2;
            var out_ = new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a));
            round = new Vector3(out_.z, 0, -out_.x);
            Vector3 p = at + out_ * radius;
            float ground = _stage.World.Surface(p, out _);
            // Beside a wall or a bank the ground may be a floor above.
            if (Mathf.Abs(ground - at.y) < 1.5f) p.y = ground;
            return p;
        }

        /// <summary>Leaves and motes that go round with the light, or smoke that crawls inwards along the ground.</summary>
        private void Drift(Aura a, Actor actor, Vector3 at, float shadow, float dt)
        {
            bool turning = actor.Act == "turn_shadow" || actor.Act == "turn_light";
            float light = 1 - shadow, eager = 0.35f + 0.65f * a.Eager;
            for (a.Leaf += dt * 5 * light * eager; a.Leaf > 1; a.Leaf--)
            {
                Vector3 p = OnRing(at, Radius * Mathf.Sqrt(Random.Range(0.45f, 1)), out Vector3 round);
                _stage.Specks.Throw(Speck.Herb, p + Vector3.up * 0.15f, round * 0.8f + Vector3.up * 0.4f, 0.15f, 1, 0.11f, 1.9f);
            }
            for (a.Mote += dt * 13 * light * eager; a.Mote > 1; a.Mote--)
            {
                Vector3 p = OnRing(at, Radius * Mathf.Sqrt(Random.Range(0.25f, 1)), out Vector3 round);
                _stage.Specks.Throw(Speck.Mote, p + Vector3.up * 0.08f, round * 0.35f + Vector3.up * 0.4f, 0.08f, 1, 0.04f, 1.8f);
            }
            for (a.Gloom += dt * (15 * shadow + (turning ? 26 : 0)); a.Gloom > 1; a.Gloom--)
            {
                // While she changes, it is drawn to her and up along her. Afterwards it crawls round.
                float r = turning ? Random.Range(0.8f, 2.6f) : Radius * Mathf.Sqrt(Random.Range(0.3f, 1));
                Vector3 p = OnRing(at, r, out Vector3 round), inwards = (at - p) * (turning ? 1.3f : 0.16f);
                _stage.Specks.Throw(Speck.Gloom, p + Vector3.up * 0.18f, inwards + round * 0.55f + Vector3.up * (turning ? 0.9f : 0.05f), 0.08f, 1, turning ? 0.5f : 0.85f, 1.5f);
                if (Random.value < 0.3f) _stage.Specks.Throw(Speck.Violet, p + Vector3.up * 0.15f, inwards + round * 0.4f + Vector3.up * 0.5f, 0.1f, 1, 0.045f, 1.2f);
            }
            if (actor.Act == "cast" && actor.ActTime < Healing.CastLeaves && Random.value < dt * 45)
            {
                Vector3 hands = Hands(actor), from = hands + Random.onUnitSphere * 0.5f;
                _stage.Specks.Throw(Speck.Mote, from, (hands - from) * 2.4f, 0.05f, 1, 0.05f, 0.45f);
            }
        }

        /// <summary>Whatever the shadow feeds on can be seen to lose something: violet sparks that are drawn out of it and to her, and out of nobody else.</summary>
        private void Feed(Vector3 at, GroundPoint she, ClientSession session, float dt)
        {
            _prey.Look(session.Remotes, session.Map, she.X, she.Z);
            // Among very many each gives a little less, or the last of them would get none at all: there is room for some 400 sparks.
            float each = dt * 26 * Mathf.Min(1, 14f / Mathf.Max(1, _prey.Count));
            for (int i = 0; i < _prey.Count; i++)
            {
                if (Random.value > each) continue;
                EntityState e = _prey[i].State;
                Vector3 p = Space.Point(_prey[i].Pose);
                Vector3 from = p + new Vector3(Random.Range(-0.25f, 0.25f), Random.Range(0.25f, e.Kind == EntityKind.Ribling ? 0.6f : 1.4f), Random.Range(-0.25f, 0.25f)), to = at + Vector3.up * 1.1f - from;
                _stage.Specks.Throw(Speck.Violet, from, to * 1.5f + Vector3.up * 0.5f, 0.15f, 1, 0.055f, 0.8f);
                if (Random.value < 0.25f) _stage.Specks.Throw(Speck.Gloom, from, to * 0.9f, 0.1f, 1, 0.35f, 0.9f);
            }
        }

        private void Burst(Aura a, Vector3 at, AuraKind to, bool isSelf, float away)
        {
            a.Flash = 1;
            if (isSelf) { _camera.Shake(to == AuraKind.Shadow ? 0.3f : 0.12f); _camera.Punch(to == AuraKind.Shadow ? 0.4f : 0.2f); _input.Rumble(to == AuraKind.Shadow ? 0.6f : 0.2f, 0.3f, 0.3f); }
            if (away > FarAway) return;
            bool dark = to == AuraKind.Shadow;
            for (int i = 0; i < 34; i++)
            {
                float angle = i / 34f * Mathf.PI * 2;
                var way = new Vector3(Mathf.Sin(angle), 0, Mathf.Cos(angle));
                _stage.Specks.Throw(dark ? Speck.Gloom : Speck.Mote, at + way * 0.5f + Vector3.up * 0.3f, way * 7 + Vector3.up * 0.3f, 0.5f, dark ? 1 : 2, dark ? 0.8f : 0.06f, dark ? 1.3f : 1.5f);
                if (i % 2 == 0) _stage.Specks.Throw(dark ? Speck.Violet : Speck.Herb, at + Vector3.up * 1.1f, way * 3.4f + Vector3.up * 1.8f, 0.8f, 1, dark ? 0.06f : 0.12f, 1.4f, 0.3f);
            }
        }

        // --- Healing ---

        /// <summary>A spell or a herb has reached somebody.</summary>
        public void Cure(CureEvent e) => _streams.Add(new Stream { Kind = e.Kind, By = e.By, Target = e.Target });

        private static Vector3 Hands(Actor a) => a.Position + Vector3.up * 1.25f + Vector3.ProjectOnPlane(a.Weapon.position - a.Position, Vector3.up) * 0.8f;

        /// <summary>False when it is over.</summary>
        private bool Flow(Stream s, ClientSession session, float dt)
        {
            const float Way = 0.42f;
            float before = s.Age;
            s.Age += dt;
            Actor? target = _stage.Find(s.Target, session.Id), by = _stage.Find(s.By, session.Id);
            if (target == null) return false;
            s.To = target.Position + Vector3.up * 1.05f;
            if (before == 0) s.From = by != null && by != target ? Hands(by) : s.To + Vector3.up * 0.4f;
            if ((s.To - _stage.Ear).sqrMagnitude > FarAway * FarAway) return s.Age < 2;
            bool spell = s.Kind == CureKind.Spell;
            if (spell && s.Age < Way && s.By != s.Target)
            {
                for (s.Owed += dt * 190; s.Owed > 1; s.Owed--)
                {
                    float k = Mathf.Lerp(before, s.Age, Random.value) / Way;
                    Vector3 p = Vector3.Lerp(s.From, s.To, k) + Vector3.up * Mathf.Sin(k * Mathf.PI) * 0.7f;
                    _stage.Specks.Throw(Speck.Mote, p, (s.To - s.From) * 0.25f, 0.12f, 1, 0.075f, 0.6f, 0.07f);
                    if (Random.value < 0.12f) _stage.Specks.Throw(Speck.Herb, p, (s.To - s.From) * 0.4f, 0.5f, 1, 0.1f, 0.9f, 0.1f);
                }
                return true;
            }
            if (!s.Arrived)
            {
                s.Arrived = true; s.Owed = 0;
                if (spell) { _stage.Specks.Throw(Speck.Mote, s.To, Vector3.up * 0.5f, 1.5f, 26, 0.06f, 0.9f, 0.3f); s.Glow = new Glow(_stage.Root, Gold, 5, false, 0.5f); }
                _stage.Specks.Throw(Speck.Herb, s.To, Vector3.up * 0.7f, 1.1f, spell ? 6 : 12, 0.12f, 1.3f, 0.3f);
            }
            // Light climbs round the body for as long as the wound is closing, and for a herb until its scent is gone.
            float lasts = spell ? (float)Healing.SpellTakes + Way : 2.6f, left = Mathf.Clamp01((lasts - s.Age) / lasts);
            for (s.Owed += dt * (spell ? 30 : 12); s.Owed > 1; s.Owed--)
            {
                float a = s.Age * 7 + Random.value * 1.2f + (Random.value < 0.5f ? Mathf.PI : 0);
                var way = new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a));
                _stage.Specks.Throw(spell || Random.value < 0.5f ? Speck.Mote : Speck.Herb, target.Position + way * 0.5f + Vector3.up * Random.Range(0.1f, 1.1f), new Vector3(way.z, 1.1f, -way.x) * 0.8f, 0.08f, 1, spell ? 0.05f : 0.08f, 0.8f);
            }
            if (s.Glow != null) { s.Glow.Position = target.Position + Vector3.up * 1.3f; s.Glow.Step(12 * left, 0.15f, dt); }
            return s.Age < lasts;
        }

        // --- The choice ---

        /// <param name="patient">Whom a spell would go to, or null for nobody but the player.</param>
        /// <param name="isReady">Whether it would go now. The mark is only faint while it would not.</param>
        public void Choose(Actor? patient, bool isReady, float dt)
        {
            if (patient != null) _chosenAt = patient.Position;
            _chosen = Mathf.MoveTowards(_chosen, patient == null ? 0 : isReady ? 1 : 0.4f, dt * 6);
            _choice.Show(_chosenAt, Time.time * 40 % 360, _chosen, 0.8f + 0.2f * Mathf.Sin(Time.time * 5));
        }

        private static void End(Aura a)
        {
            a.Glow.Dispose();
            a.Mending?.Dispose(); a.Leaves?.Dispose(); a.Shadow?.Dispose(); a.Smoke?.Dispose();
        }

        /// <summary>Everything goes at once, because somebody has died or the world is left.</summary>
        public void Clear()
        {
            foreach (KeyValuePair<int, Aura> a in _auras) End(a.Value);
            foreach (Stream s in _streams) s.Glow?.Dispose();
            _auras.Clear(); _streams.Clear(); _chosen = 0;
            _choice.Show(_chosenAt, 0, 0, 0);
        }

        public void Dispose() { Clear(); _choice.Dispose(); }
    }
}

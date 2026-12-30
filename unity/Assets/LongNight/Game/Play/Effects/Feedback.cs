#nullable enable
using LongNight.Contracts;
using LongNight.Rules;
using LongNight.Session;
using LongNight.Sound;
using LongNight.View;
using UnityEngine;

namespace LongNight.Play
{
    /// <summary>What a blow feels like: a few frames held still, blood along its way, the push of the view and of the hand.</summary>
    internal sealed class Feedback
    {
        private readonly Stage _stage;
        private readonly OverheadCamera _camera;
        private readonly IDecalView _marks;
        private readonly InputReader _input;
        private readonly SoundBoard _sound;
        private float _nextBreath, _struckAt = -1;

        public Feedback(Stage stage, OverheadCamera camera, IDecalView marks, InputReader input, SoundBoard sound) { _stage = stage; _camera = camera; _marks = marks; _input = input; _sound = sound; }

        /// <summary>From 1 to 0 after the player was hurt.</summary>
        public float Hurt { get; private set; }
        /// <summary>How much blood is shown, from 0 to 1.</summary>
        public float Bloodiness { get; set; } = 1;

        public void Hit(HitEvent e, ClientSession session)
        {
            Vector3 at = Space.Point(e.X, e.Y, e.Z);
            Actor? target = _stage.Find(e.Target, session.Id), by = _stage.Find(e.By, session.Id);
            Vector3 along = target != null && by != null ? target.Position - by.Position : Vector3.forward;
            along.y = 0; along = along.sqrMagnitude > 0.01f ? along.normalized : Vector3.forward;
            bool mine = e.By == session.Id, me = e.Target == session.Id, beast = target != null && Targets.IsBeast(target.Kind);
            // One stroke may find several of them. The view and the hand answer to the first.
            bool again = mine && target != null && Targets.IsFiend(target.Kind) && Time.time - _struckAt < 0.06f;
            if (mine) _struckAt = Time.time;
            float weight = Mathf.Clamp01(e.Damage / 55f);
            if (target != null && e.Result != HitResult.Immune) target.Struck(target.Position - along, e.Result == HitResult.Hit || e.Result == HitResult.Riposte ? 0.35f + weight * 0.65f : 0.2f);
            switch (e.Result)
            {
                case HitResult.Hit: case HitResult.Riposte: Wound(e.Result == HitResult.Riposte ? 1 : weight, at, along, target, again ? null : by, beast); break;
                case HitResult.Winded:
                    _stage.Specks.Throw(Speck.Breath, at, along * 0.8f + Vector3.up * 0.3f, 0.25f, 10, 0.22f, 1.6f, 0.1f);
                    if (me) { _camera.Shake(0.2f); _input.Rumble(0.2f, 0.5f, 0.5f); _sound.Play("refuse"); }
                    return;
                case HitResult.Block:
                    _stage.Specks.Throw(Speck.Spark, at, -along * 1.8f + Vector3.up, 2.2f, 12, 0.035f, 0.35f);
                    Hold(target, by, 0.05f);
                    _sound.Play("guard", at);
                    break;
                case HitResult.Parry:
                    _stage.Specks.Throw(Speck.Spark, at, -along * 2.4f + Vector3.up * 2, 4, 34, 0.045f, 0.55f);
                    Hold(target, by, 0.13f);
                    _camera.Kick(-along * 0.25f); _camera.Shake(0.4f); _camera.Punch(0.7f);
                    break;
                default:
                    _stage.Specks.Throw(Speck.Dust, at, along * 0.6f + Vector3.up * 0.4f, 0.5f, 7, 0.4f, 0.8f);
                    Hold(target, by, 0.035f);
                    break;
            }
            if (me && (e.Result == HitResult.Hit || e.Result == HitResult.Riposte))
            {
                Hurt = 1;
                _camera.Shake(0.45f + weight * 0.5f); _camera.Kick(along * (0.25f + weight * 0.4f));
                _input.Rumble(0.5f + weight * 0.5f, 0.6f, 0.25f + weight * 0.2f);
            }
            else if (me) _input.Rumble(0.35f, e.Result == HitResult.Parry ? 1 : 0.5f, 0.14f);
            else if (mine && !again)
            {
                _camera.Shake(0.12f + weight * 0.25f); _camera.Kick(along * (0.06f + weight * 0.2f));
                if (e.Result == HitResult.Riposte || weight > 0.5f) _camera.Punch(0.25f + weight * 0.5f);
                _input.Rumble(0.15f + weight * 0.5f, 0.35f, 0.09f + weight * 0.08f);
            }
        }

        private void Wound(float weight, Vector3 at, Vector3 along, Actor? target, Actor? by, bool beast)
        {
            int drops = 14 + (int)(weight * 40);
            EntityKind kind = target?.Kind ?? EntityKind.Npc;
            // Each bleeds what it is made of.
            if (kind == EntityKind.Warden)
            {
                _stage.Specks.Throw(Speck.Leaf, at, along * 2 + Vector3.up * 2, 1.8f, drops / 3, 0.09f, 1.3f);
                _stage.Specks.Throw(Speck.Dust, at, along + Vector3.up, 0.9f, 8, 0.4f, 0.9f);
            }
            else if (kind == EntityKind.Voice) _stage.Specks.Throw(Speck.Dust, at, along * 1.4f + Vector3.up, 1, 16, 0.5f, 1.2f);
            else if (kind == EntityKind.Marrow) { _stage.Specks.Throw(Speck.Splash, at, along * 3 + Vector3.up * 1.6f, 1.5f, drops, 0.045f, 0.7f); Blood(at, along, drops / 3, weight * 0.6f); }
            else if (kind == EntityKind.Murmur) _stage.Specks.Throw(Speck.Gloom, at, along * 1.8f + Vector3.up * 0.6f, 0.9f, 7 + (int)(weight * 8), 0.45f, 1);
            else if (kind == EntityKind.Reeve) { _stage.Specks.Throw(Speck.Leaf, at, along * 2 + Vector3.up * 1.4f, 1.4f, 8, 0.07f, 1.2f); _stage.Specks.Throw(Speck.Dust, at, along, 0.7f, 4, 0.3f, 0.8f); }
            else if (kind == EntityKind.Ribling) { _stage.Specks.Throw(Speck.Dust, at, along * 1.4f + Vector3.up * 0.5f, 0.6f, 4, 0.25f, 0.8f); Blood(at, along, Mathf.Min(12, drops), weight * 0.5f); }
            else Blood(at, along, drops, weight);
            if (target != null && Targets.IsFiend(kind))
            {
                // Straw and soot leave no blood behind, but they leave something. And the others look round.
                if (kind != EntityKind.Ribling && weight > 0.35f) Smudge(at + along * 0.9f, along, 0.5f + weight * 0.7f);
                if (weight > 0.45f) _stage.TurnHeads(target.Position, 0.7f);
            }
            Hold(target, by, 0.045f + weight * (beast ? 0.09f : 0.05f));
        }

        private void Smudge(Vector3 down, Vector3 along, float size)
        {
            down.y = _stage.World.Surface(down, out string surface) + 0.02f;
            if (surface != "water") _marks.Mark("scorch", down, along, size, 90);
        }

        private void Blood(Vector3 at, Vector3 along, int drops, float weight)
        {
            drops = (int)(drops * Bloodiness);
            if (drops == 0) return;
            _stage.Specks.Throw(Speck.Blood, at, along * (3.4f + weight * 3) + Vector3.up * 1.5f, 1.2f, drops, 0.05f, 0.75f);
            Vector3 down = at + along * (0.7f + weight);
            down.y = _stage.World.Surface(down, out string surface) + 0.02f;
            if (surface == "water") return;
            _marks.Mark("blood", down, along, 0.8f + weight * 1.3f, 240);
        }

        private static void Hold(Actor? a, Actor? b, float seconds) { a?.Clock.Hold(seconds); b?.Clock.Hold(seconds); }

        /// <summary>Slow things: the wound that fades from the picture, and breath that hangs in cold air.</summary>
        public void Step(ClientSession session, bool cold, float dt)
        {
            Hurt = Mathf.Max(0, Hurt - dt * 1.3f);
            if (!cold || session.Body == null || session.Snapshot!.Self.Health <= 0 || Time.time < _nextBreath || _stage.Self == null) return;
            bool spent = session.Body.Stamina < 35 || session.Body.Speed > 4;
            _nextBreath = Time.time + (spent ? 1.25f : 3.4f);
            Transform head = _stage.Self.Head;
            Vector3 facing = Space.Heading(session.View.Yaw), from = head != null ? head.position : _stage.Self.Position + Vector3.up * 1.62f;
            _stage.Specks.Throw(Speck.Breath, from + facing * 0.16f, facing * 0.5f + Vector3.up * 0.12f, 0.06f, spent ? 4 : 3, 0.16f, 1.5f, 0.02f);
        }

        public void Reset() => Hurt = 0;
    }
}

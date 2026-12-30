#nullable enable
using LongNight.Rules;
using LongNight.Session;
using UnityEngine;

namespace LongNight.Play
{
    // What a Veteran does with his hook, and how he is told that a riposte is open.
    internal sealed partial class Visit
    {
        /// <summary>Whom the hook would take hold of now.</summary>
        private Remote? _quarry;
        private bool _wasOpen, _wasOut;
        private float _glint;

        private bool HasHook => _session.Snapshot?.Self.HasHook ?? false;

        private double HookYaw() => Hooks.Aim(_session.Remotes, _session.View, _intent.Yaw, _pointer, _t.Settings.Assists);

        private void ShootHook()
        {
            if (IsRefused(_session.WhyNotHook())) return;
            _session.Send(new HookMessage(HookYaw()));
            _t.Sound.Play("hook_raise", _stage.Ear + Vector3.down * 0.3f);
        }

        /// <summary>Marks whoever would be caught, shoots with a sound at once, and shows for how long the blade may answer.</summary>
        private void StepHook(bool up, float dt)
        {
            Body? b = _session.Body;
            bool isReady = up && HasHook && b != null && b.HookOut <= 0 && b.HookHolds == 0 && !_t.Interface.IsBusy && _session.WhyNotHook() == null;
            _quarry = isReady && (_danger.Level > 0.2 || _pack.Level > 0.2) ? Hooks.Meets(_session.Remotes, _session.View, HookYaw(), _session.Physics) : null;
            if (HasHook) _auras.Choose(_quarry == null ? null : _stage.Find(_quarry.Id, _session.Id), true, dt);
            _chains.Step(_session, dt);

            bool isOut = up && b != null && b.HookOut > 0;
            if (isOut && !_wasOut) { _t.Sound.Play("hook_shot", _stage.Ear + Vector3.down * 0.3f); _t.Camera.Kick(-Space.Heading(b!.HookYaw) * 0.16f); _t.Input.Rumble(0.35f, 0.5f, 0.1f); }
            _wasOut = isOut;

            bool isOpen = up && b != null && b.Riposte > 0 && Weapons.Get(b.Weapon).Riposte != null;
            if (isOpen && !_wasOpen) { _t.Sound.Play("riposte_open", _stage.Ear + Vector3.down * 0.3f); _t.Input.Rumble(0, 0.7f, 0.08f); }
            _wasOpen = isOpen;
            if (!isOpen || _stage.Self == null) return;
            // Light runs along the blade for as long as it may answer.
            for (_glint += dt * 60; _glint > 1; _glint--) _t.Specks.Throw(Speck.Spark, _stage.Self.Weapon.TransformPoint(0, Random.Range(0.2f, 1), 0), Vector3.up * 0.3f, 0.35f, 1, 0.028f, 0.16f, 0.01f);
        }
    }
}

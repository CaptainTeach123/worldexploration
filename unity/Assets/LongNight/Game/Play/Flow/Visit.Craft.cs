#nullable enable
using LongNight.Interface;
using LongNight.Rules;
using LongNight.Session;
using UnityEngine;

namespace LongNight.Play
{
    // What a Professor does: her spell, her shadow and her herbs.
    internal sealed partial class Visit
    {
        /// <summary>A press in the middle of a stroke waits for as long as this, like every other press.</summary>
        private const float WishLasts = 0.35f;

        private PlayAction? _wish;
        private float _wishLeft;
        private GroundPoint? _pointer;
        /// <summary>The companion whom the spell is meant for, even if it would be refused. Null when it is for the player.</summary>
        private Remote? _patient;

        private bool IsProfessor => _session.Body?.Calling == CallingId.Professor;

        private void ReadCraft(InputReader input, SelfState self, float dt)
        {
            if (input.Pressed(PlayAction.Mend)) Wish(input.Held(PlayAction.Walk) && !HasHook ? PlayAction.MendSelf : PlayAction.Mend);
            if (input.Pressed(PlayAction.MendSelf)) Wish(PlayAction.MendSelf);
            if (input.Pressed(PlayAction.Shade)) Wish(PlayAction.Shade);
            if (input.Pressed(PlayAction.Herb)) ShareHerb(self);
            if (!(_wish is PlayAction wish)) return;
            _wishLeft -= dt;
            if (_session.Body is Body b && !PlayerStep.CanAct(b)) { if (_wishLeft <= 0) _wish = null; return; }
            _wish = null;
            if (wish == PlayAction.Mend && HasHook) ShootHook(); else if (wish == PlayAction.Shade) Turn(); else Cast(wish == PlayAction.Mend && _patient != null ? _patient.Id : _session.Id);
        }

        private void Wish(PlayAction action) { _wish = action; _wishLeft = WishLasts; }

        private void Cast(int whom)
        {
            if (IsRefused(_session.WhyNotCast(whom))) return;
            _session.Send(new CastMessage(whom));
            _t.Sound.Play("cast", _stage.Ear + Vector3.down * 0.4f);
        }

        private void Turn()
        {
            AuraKind to = _session.Body?.Aura == AuraKind.Shadow ? AuraKind.Mending : AuraKind.Shadow;
            if (!IsRefused(_session.WhyNotTurn(to))) _session.Send(new AuraMessage(to));
        }

        private void ShareHerb(SelfState self)
        {
            if (IsRefused(Words.WhyNoHerb(self))) return;
            _session.Send(new UseMessage(ItemId.Yarrow));
            _stage.Busy("gather", 1.1f);
            _t.Sound.Play("gather", _stage.Ear + Vector3.down * 0.6f);
        }

        /// <summary>Says why something cannot be done, and nothing when it can or when nothing is known yet.</summary>
        private bool IsRefused(string? why)
        {
            if (why == null) return false;
            if (why.Length > 0) { _t.Interface.Hud.Note(why); _t.Sound.Play("refuse"); }
            return true;
        }

        /// <summary>Finds whom she points at, and marks them, brightly for as long as a spell could go to them.</summary>
        private void StepCraft(bool up, float dt)
        {
            bool mends = up && IsProfessor && _session.Body!.Aura == AuraKind.Mending && !_t.Interface.IsBusy;
            _patient = mends && !_t.Input.Held(PlayAction.Walk) ? Targets.ToMend(_session.Remotes, _session.View, _intent.Yaw, _pointer, _patient?.Id ?? 0) : null;
            if (!HasHook) _auras.Choose(_patient == null ? null : _stage.Find(_patient.Id, _session.Id), _patient != null && _session.CanCast(_patient.Id), dt);
            _auras.Step(_session, dt);
        }
    }
}

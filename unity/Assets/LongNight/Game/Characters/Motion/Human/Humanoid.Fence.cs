#nullable enable
using System;
using System.Numerics;

namespace LongNight.Motion
{
    // Whoever holds a rapier fences: side on, in small steps in which one foot never passes the other. See RapierBlows.
    public sealed partial class Humanoid
    {
        /// <summary>Faster than this nobody keeps the stance, and slower than the first they take it up again.</summary>
        private const float FencesBelow = 1.95f, FencesUntil = 2.25f;
        private bool _fences; private float _lead;

        /// <summary>Whether the legs keep the stance and step in it, in place of a walk.</summary>
        private bool Fences(in ActorFrame f, string act, Vector2 own, bool crouch, bool strikes)
        {
            bool may = f.Weapon == "rapier" && _style.Beast == null && _single == null && _hop < 0 && !crouch && _air < 0.3f && (act == "block" || act == "move" && _armed > 0.6f);
            _fences = may && Math.Max(_speed, own.Length()) < (_fences ? FencesUntil : FencesBelow);
            // The foot that is nearer to where he goes sets out first.
            _lead = _fences || strikes && f.Weapon == "rapier" ? Turn.Clamp((own.X * (_rightFoot.X - _leftFoot.X) + own.Y * (_rightFoot.Y - _leftFoot.Y)) * 20, -1, 1) : 0; if (Math.Abs(_lead) < 0.2f) _lead = 0;
            return _fences;
        }

        /// <summary>
        /// A parry by the blade alone. The hand hardly moves. The wrist turns and the point goes round, to the one side or to the
        /// other, and the strong part of the blade meets what comes. What is held after that is only a blade in the way.
        /// </summary>
        private void Parry(in ActorFrame f, float walk)
        {
            if (_armed > 0.02f) Ready(f, walk); // It begins on guard and not from anywhere else.
            float t = f.ActTime, meet = Turn.Smooth(0, 0.065f, t) * Turn.Smooth(0.36f, 0.13f, t), side = _count % 2 == 0 ? -1 : 1, k = Math.Max(_guard, 0.3f), still = 1 - walk, breath = Turn.Sin(_clock * 2.4f), beat = _brunt;
            _leftFoot = new Vector2(RapierBlows.BackX, RapierBlows.BackZ - 0.01f - 0.05f * beat); _rightFoot = new Vector2(RapierBlows.FrontX, RapierBlows.FrontZ); _leftFootTurn = RapierBlows.BackTurn; _rightFootTurn = 0;
            Array.Clear(_v, 0, _v.Length); _v[Key.HipsAt + 1] = -0.075f - 0.02f * meet - 0.03f * beat; _v[Key.HipsAt + 2] = -0.02f - 0.055f * beat; _v[Key.HipTurn + 1] = -0.42f; _v[Key.ChestTurn] = 0.03f + breath * 0.008f - 0.12f * beat; _v[Key.ChestTurn + 1] = -0.66f + side * 0.10f * meet + 0.2f * beat; _v[Key.HeadTurn] = 0.03f;
            Strike(_v, k, k * still, 0, false);
            Vector3 hand = new Vector3(side < 0 ? -0.075f : 0.030f, -0.075f + 0.02f * meet + breath * 0.003f + 0.02f * beat, 0.215f + 0.03f * meet - 0.09f * beat) + new Vector3(side * 0.035f * meet, 0, 0);
            Vector3 aim = Vector3.Lerp(new Vector3(side < 0 ? -0.24f : 0.16f, 0.62f, 0.76f), new Vector3(side * 0.52f, 0.78f, 0.36f), meet) + new Vector3(side * 0.30f, 0.15f, -0.25f) * beat;
            _edge = Turn.Unit(Vector3.Lerp(new Vector3(side * 0.6f, -0.6f, 0.2f), new Vector3(side, 0.1f, 0), meet), -Vector3.UnitY);
            Wield(_s.P[_ra] + hand * _tall, Turn.Unit(aim, Vector3.UnitZ), 0.3f, k);
            if (!_style.HasHook && _light < 1) Hand(false, _s.P[_la] + new Vector3(-0.09f, -0.02f, 0.10f) * _tall, 0.5f, k * (1 - _light)); // An empty hand is held ready beside the breast.
        }
    }
}

#nullable enable
using LongNight.Rules;

namespace LongNight.Session
{
    /// <summary>
    /// Where the player's own body looks in the picture. The rules turn it into the way it walks. With danger near it keeps
    /// its face to where the player aims, walks aside and backwards, and a blow begins without a turn. It is only a picture:
    /// blows are aimed by the rules in either case.
    /// </summary>
    public sealed class Facing
    {
        private double _yaw;
        private bool _isBorn, _locks;

        /// <param name="drawn">The yaw of <see cref="ClientSession.View"/>.</param>
        public double Step(Body body, double drawn, double aim, bool isAlert, double dt)
        {
            if (!_isBorn) { _isBorn = true; _yaw = drawn; }
            bool strikes = Weapons.Get(body.Weapon).AttackFor(body.Action) != null;
            if (body.Action == ActionId.Dodge && _locks) return _yaw;
            // Nobody runs backwards, and whoever is thrown about does not aim.
            _locks = isAlert && !strikes && (body.Action == ActionId.Block || (body.Action == ActionId.Move && ((body.Held & Buttons.Sprint) == 0 || body.Speed < Moving.Travel)));
            _yaw = GameMath.WrapAngle(_locks ? GameMath.DampAngle(_yaw, aim, 15, dt) : GameMath.DampAngle(_yaw, drawn, strikes ? 60 : 34, dt));
            return _yaw;
        }
    }
}

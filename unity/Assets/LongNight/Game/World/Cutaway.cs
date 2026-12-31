#nullable enable
using UnityEngine;

namespace LongNight.World
{
    /// <summary>
    /// Tells the shaders what must open for the player to be seen, and lifts the roof of the building that he is in.
    /// The opening itself is made in Shaders/NightSurface.hlsl.
    /// </summary>
    internal sealed class Cutaway
    {
        /// <summary>Metres around the line of sight, at the player.</summary>
        private const float Radius = 2.6f, RadiusInside = 4.4f;

        private readonly WorldLibrary _library;
        private Interior _building;
        private float _lift, _open;

        /// <summary>
        /// A thing that hides the player fades within this time. Shaders ask at each of these moments whether it does, and it is gone as
        /// far as they agree. So it fades as time passes and not as he walks, and never stays half dissolved.
        /// </summary>
        private const float Passing = 0.25f;
        private const int Moments = 5;
        private readonly Vector4[] _pastFocus = new Vector4[Moments], _pastCamera = new Vector4[Moments];
        private float _beat = -1;

        public Cutaway(WorldLibrary library) => _library = library;

        /// <summary>True while the point lies inside a building that can be entered. <paramref name="floor"/> then says what one walks on.</summary>
        public bool Inside(Vector3 p, out Interior building)
        {
            foreach (Interior b in _library.interiors)
            {
                Vector3 local = Quaternion.Euler(0, -b.yaw, 0) * (p - b.position);
                if (Mathf.Abs(local.x - b.middle.x) > b.half.x || Mathf.Abs(local.z - b.middle.y) > b.half.y || local.y < -1.5f || local.y > b.ceiling + 6) continue;
                building = b;
                return true;
            }
            building = default;
            return false;
        }

        private void Remember(Vector3 focus, Vector3 eye, float dt)
        {
            Vector4 a = focus, b = eye;
            if (_beat < 0 || (focus - (Vector3)_pastFocus[0]).sqrMagnitude > 64)
            {
                for (int i = 0; i < Moments; i++) { _pastFocus[i] = a; _pastCamera[i] = b; }
                _beat = 0;
            }
            _beat += Mathf.Min(dt / Passing, 1) * (Moments - 1);
            for (; _beat >= 1; _beat--)
            {
                for (int i = Moments - 1; i > 0; i--) { _pastFocus[i] = _pastFocus[i - 1]; _pastCamera[i] = _pastCamera[i - 1]; }
                _pastFocus[0] = a; _pastCamera[0] = b;
            }
            // The newest moment comes in as the oldest goes out, and all together make 1.
            for (int i = 0; i < Moments; i++) _pastFocus[i].w = (i == 0 ? _beat : i == Moments - 1 ? 1 - _beat : 1) / (Moments - 1);
            Shader.SetGlobalVectorArray(ShaderIds.PastFocus, _pastFocus);
            Shader.SetGlobalVectorArray(ShaderIds.PastCamera, _pastCamera);
        }

        /// <summary>Returns how much of the roof is lifted, from 0 to 1.</summary>
        public float Update(Vector3 focus, Camera? camera, float dt)
        {
            bool inside = Inside(focus, out Interior building);
            if (inside) _building = building;
            _lift = Mathf.MoveTowards(_lift, inside ? 1 : 0, dt * 2.2f);
            bool above = camera != null && camera.transform.position.y > focus.y + 3 && (camera.transform.position - focus).sqrMagnitude < 45 * 45;
            _open = Mathf.MoveTowards(_open, above ? 1 : 0, dt * 3);

            Vector3 eye = camera != null ? camera.transform.position : focus + Vector3.up * 50;
            Shader.SetGlobalVector(ShaderIds.CutFocus, new Vector4(focus.x, focus.y + 1, focus.z, Mathf.Lerp(Radius, RadiusInside, _lift)));
            Shader.SetGlobalVector(ShaderIds.CutCamera, new Vector4(eye.x, eye.y, eye.z, _open));
            Remember(focus + Vector3.up, eye, dt);
            float yaw = _building.yaw * Mathf.Deg2Rad;
            Vector3 middle = _building.position + Quaternion.Euler(0, _building.yaw, 0) * new Vector3(_building.middle.x, 0, _building.middle.y);
            Shader.SetGlobalVector(ShaderIds.Roof, new Vector4(middle.x, _building.position.y + _building.ceiling, middle.z, _lift * _open));
            // Eaves and buttresses stand out beyond the walls.
            Shader.SetGlobalVector(ShaderIds.RoofBox, new Vector4(_building.half.x + 2.5f, _building.half.y + 2.5f, Mathf.Sin(yaw), Mathf.Cos(yaw)));
            return _lift;
        }
    }
}

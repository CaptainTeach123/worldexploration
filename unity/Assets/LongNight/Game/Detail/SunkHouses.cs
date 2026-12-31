#nullable enable
using UnityEngine;

namespace LongNight.Detail
{
    /// <summary>
    /// Which houses make way for the player. One that stands between the camera and him sinks to his hip, as a whole and together with
    /// all that hangs on it, and comes up again behind him. That is decided here for each house at once, with some play before it is
    /// taken back, so that no house can stop half way. While he is in the room of a shop, every house between the camera and that room
    /// sinks as well: it would leave him to be seen through a keyhole. Shaders/NightCut.hlsl reads how far each has come, and
    /// unity/Tools/ClipAudit/cut.py reads the numbers below out of this file.
    /// </summary>
    public sealed class SunkHouses
    {
        /// <summary>As many as _LN_Sunk in Shaders/NightCut.hlsl has room for.</summary>
        public const int Most = 128;
        /// <summary>Seconds until a house is down, metres that he may have stepped behind the line of its front, and the play of both ways.</summary>
        private const float Falling = 0.7f, Behind = 1.0f, Play = 0.5f;
        /// <summary>How much of its back or its front a house has to show the camera. A row that both look along keeps its height.</summary>
        private const float Turned = 0.3f, TurnedPlay = 0.06f;

        /// <summary>Metres round the room of a shop that no other house may hide, the play of that, and how far eaves stand out of a house.</summary>
        private const float Round = 0.15f, RoundPlay = 0.1f, Jut = 0.6f;

        private static readonly int s_roof = Shader.PropertyToID("_LN_Roof"), s_box = Shader.PropertyToID("_LN_RoofBox"), s_room = Shader.PropertyToID("_LN_Room"), s_low = Shader.PropertyToID("_LN_RoomLow");
        private static readonly int s_sunk = Shader.PropertyToID("_LN_Sunk"), s_focus = Shader.PropertyToID("_LN_CutFocus"), s_camera = Shader.PropertyToID("_LN_CutCamera");

        private struct House { public Vector2 Middle, Front; public float Half, Wide, Shown; public bool Sinks; }

        private readonly House[] _houses;
        private readonly Vector4[] _told = new Vector4[Most / 4];
        /// <summary>The four corners of the room that he is in, and the camera. The house round that room is left alone.</summary>
        private readonly Vector2[] _look = new Vector2[5], _axes = new Vector2[8];
        private Vector4 _roof, _box;
        private bool _inShop;
        private Vector2 _last = new Vector2(float.PositiveInfinity, 0);

        public SunkHouses(DetailFile file)
        {
            _houses = new House[Mathf.Min(file.homes.Length, Most)];
            for (int i = 0; i < _houses.Length; i++)
            {
                HomeEntry e = file.homes[i];
                Vector3 at = DetailFile.Point(e.position), front = Quaternion.Euler(0, e.yaw, 0) * Vector3.forward;
                _houses[i] = new House { Middle = new Vector2(at.x, at.z), Front = new Vector2(front.x, front.z), Half = e.size[1] / 2, Wide = e.size[0] / 2 };
            }
            Shader.SetGlobalVectorArray(s_sunk, _told);
        }

        /// <summary>Called once for each picture, after Game/World/Cutaway.cs has said where player and camera are.</summary>
        public void Show(float dt)
        {
            Vector4 f = Shader.GetGlobalVector(s_focus), c = Shader.GetGlobalVector(s_camera);
            var focus = new Vector2(f.x, f.z);
            Vector2 towards = new Vector2(c.x, c.z) - focus;
            float far = Mathf.Max(towards.magnitude, 0.01f);
            // Whoever wakes or arrives somewhere else finds the houses as they have to be.
            bool arrived = (focus - _last).sqrMagnitude > 64, changed = arrived;
            _last = focus;
            Look(new Vector2(c.x, c.z));
            for (int i = 0; i < _houses.Length; i++)
            {
                ref House h = ref _houses[i];
                h.Sinks = _inShop && HidesRoom(h) || Gives(h, focus, towards / far, far);
                float shown = arrived ? h.Sinks ? 1 : 0 : Mathf.MoveTowards(h.Shown, h.Sinks ? 1 : 0, dt / Falling);
                if (shown == h.Shown && !arrived) continue;
                h.Shown = _told[i / 4][i % 4] = shown;
                changed = true;
            }
            if (changed) Shader.SetGlobalVectorArray(s_sunk, _told);
        }

        private static Vector2 Side(Vector2 v) => new Vector2(v.y, -v.x);

        /// <summary>Cutaway.cs has told the shaders of the room. Its house is measured from the middle of all that is cut with it.</summary>
        private void Look(Vector2 camera)
        {
            _roof = Shader.GetGlobalVector(s_roof);
            _box = Shader.GetGlobalVector(s_box);
            Vector4 room = Shader.GetGlobalVector(s_room);
            _inShop = Shader.GetGlobalVector(s_low).y * _roof.w > 0.001f;
            if (!_inShop) return;
            Vector2 right = new Vector2(_box.w, -_box.z), on = new Vector2(_box.z, _box.w), middle = new Vector2(_roof.x, _roof.z) + right * room.x + on * room.y;
            for (int i = 0; i < 4; i++)
            {
                _look[i] = middle + right * ((i % 2 * 2 - 1) * (room.z + Round)) + on * ((i / 2 * 2 - 1) * (room.w + Round));
                _axes[i] = Side(camera - _look[i]).normalized;
            }
            _look[4] = camera;
            _axes[4] = right;
            _axes[5] = on;
        }

        /// <summary>Whether a house reaches into what lies between the camera and the room: if so, no line at all runs between the two.</summary>
        private bool HidesRoom(in House h)
        {
            Vector2 off = h.Middle - new Vector2(_roof.x, _roof.z);
            if (Mathf.Abs(off.x * _box.w - off.y * _box.z) < _box.x && Mathf.Abs(off.x * _box.z + off.y * _box.w) < _box.y) return false;
            _axes[6] = h.Front;
            _axes[7] = Side(h.Front);
            float gap = float.NegativeInfinity;
            foreach (Vector2 axis in _axes)
            {
                float low = float.PositiveInfinity, high = float.NegativeInfinity;
                foreach (Vector2 p in _look) { float v = Vector2.Dot(p - h.Middle, axis); low = Mathf.Min(low, v); high = Mathf.Max(high, v); }
                float reach = Mathf.Abs(Vector2.Dot(h.Front, axis)) * (h.Half + Jut) + Mathf.Abs(Vector2.Dot(Side(h.Front), axis)) * h.Wide;
                gap = Mathf.Max(gap, Mathf.Max(low - reach, -reach - high));
            }
            return gap < (h.Sinks ? RoundPlay : -RoundPlay);
        }

        private static bool Gives(in House h, Vector2 focus, Vector2 towards, float far)
        {
            // Beyond the upper edge of the picture nothing has to give way.
            if (Vector2.Dot(h.Middle - focus, towards) + far * 1.6f + 4 < (h.Sinks ? 0 : 2)) return false;
            float faces = Vector2.Dot(h.Front, towards), before = Vector2.Dot(focus - h.Middle, h.Front) - h.Half + Behind, play = h.Sinks ? -Play : Play, turned = Turned + (h.Sinks ? -TurnedPlay : TurnedPlay);
            return (-faces > turned && before > play) || (faces > turned && before < -play);
        }
    }
}

#nullable enable
using UnityEngine;
using UnityEngine.Rendering.HighDefinition;

namespace LongNight.View
{
    /// <summary>What the camera should look at in this frame.</summary>
    public struct Shot
    {
        public Vector3 player;
        /// <summary>Where the player aims, on the ground. Its length, from 0 to 1, is how far the view leads that way.</summary>
        public Vector3 lead;
        /// <summary>A beast that has to stay in the picture.</summary>
        public Vector3? beast;
        public int bossPhase;
        /// <summary>1 while a trophy is received or somebody dies: the view comes closer.</summary>
        public float solemn;
    }

    /// <summary>
    /// A long lens from far above, which looks flat like an isometric drawing but keeps true depth for fog, shadows and
    /// reflections.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public sealed class OverheadCamera : MonoBehaviour
    {
        public const float Lens = 26, Pitch = 42;
        private const float Nearest = 12, Furthest = 28, Start = 18;
        /// <summary>The city stands along the axes, so its streets run across the corners of the screen.</summary>
        private const float FirstTurn = -45;

        private Camera _camera = null!;
        private Vector3 _focus, _focusSpeed, _kick, _kickSpeed;
        private float _distance = Start, _distanceNow = Start, _distanceSpeed, _turn = FirstTurn, _yaw = FirstTurn, _yawSpeed, _shake, _push, _noise, _punch, _punchSpeed;
        private bool _placed;
        private readonly StreetView _streets = new StreetView();

        public Camera Camera => _camera;
        /// <summary>The direction on the ground that points up the screen, in degrees about +Y.</summary>
        public float Yaw => _yaw;
        public Vector3 Focus => _focus;
        public float Distance { get => _distance; set => _distance = Mathf.Clamp(value, Nearest, Furthest); }
        /// <summary>0 takes all shaking away, for those whom it makes ill.</summary>
        public float ShakeScale { get; set; } = 1;

        private void Awake()
        {
            _camera = GetComponent<Camera>();
            _camera.fieldOfView = Lens;
            _camera.nearClipPlane = 1.5f;
            _camera.farClipPlane = 900;
            if (!TryGetComponent(out HDAdditionalCameraData data)) data = gameObject.AddComponent<HDAdditionalCameraData>();
            data.allowDynamicResolution = true;
            data.allowDeepLearningSuperSampling = true;
            data.antialiasing = HDAdditionalCameraData.AntialiasingMode.TemporalAntialiasing;
            data.TAAQuality = HDAdditionalCameraData.TAAQualityLevel.High;
        }

        /// <summary>Whether the view turns by itself to look along a street of the city, so that both rows of houses stand to their roofs.</summary>
        public bool FollowsStreets { get; set; }

        /// <summary>Turns the view by eighths of a circle.</summary>
        public void Turn(int steps) { _turn += steps * 45; _streets.TurnedByHand(); }
        /// <summary>Moves nearer, or further away with a negative number.</summary>
        public void Zoom(float metres) => Distance = _distance - metres;

        /// <summary>From 0 to 1. Shaking adds up, but never beyond 1.</summary>
        public void Shake(float strength) => _shake = Mathf.Min(1, Mathf.Max(_shake, strength) + strength * 0.25f);
        /// <summary>A short push of the view along a blow, in metres.</summary>
        public void Kick(Vector3 along) => _kickSpeed += along * 18;

        /// <summary>Brings the view closer for a moment, by some tenths of a metre, for a blow with weight behind it.</summary>
        public void Punch(float metres) => _punchSpeed += metres * 34;

        /// <summary>Goes to a place at once.</summary>
        public void Cut(Vector3 to) { _focus = to; _focusSpeed = Vector3.zero; _placed = true; }

        public void Follow(in Shot shot, float dt)
        {
            Vector3 wanted = shot.player + Vector3.ClampMagnitude(shot.lead, 1) * 1.9f;
            float wide = 0;
            if (shot.beast is Vector3 beast)
            {
                // The middle moves towards the beast, never so far that the player leaves the picture.
                Vector3 to = beast - shot.player; to.y = 0;
                wanted += Vector3.ClampMagnitude(to * 0.32f, _distance * 0.2f);
                wide = Mathf.InverseLerp(5, 20, to.magnitude) * 4;
            }
            if (!_placed || (wanted - _focus).sqrMagnitude > 900) Cut(wanted);
            _focus = Vector3.SmoothDamp(_focus, wanted, ref _focusSpeed, shot.beast == null ? 0.16f : 0.26f, 60, dt);
            // Over a long fight the view comes slowly closer, and closer again with each change of the beast.
            _push = Mathf.MoveTowards(_push, shot.bossPhase > 0 ? 0.6f + shot.bossPhase * 0.7f : 0, dt * (shot.bossPhase > 0 ? 0.12f : 0.6f));
            float distance = Mathf.Max(Nearest * 0.8f, _distance + wide - _push - shot.solemn * 4.5f);
            _distanceNow = Mathf.SmoothDamp(_distanceNow, distance, ref _distanceSpeed, 0.35f, 60, dt);
            if (FollowsStreets) _turn += _streets.Step(shot.player.x, shot.player.z, _turn, shot.beast != null, dt);
            _yaw = Mathf.SmoothDamp(_yaw, _turn, ref _yawSpeed, FollowsStreets && _streets.IsTurning ? 1.1f : 0.22f, 400, dt);
            Place(dt);
        }

        private void Place(float dt)
        {
            // In short steps, because a stiff spring flies apart in a long frame.
            int steps = Mathf.Max(1, Mathf.CeilToInt(dt / 0.012f));
            float q = dt / steps;
            for (int i = 0; i < steps; i++)
            {
                _kickSpeed += (-_kick * 260 - _kickSpeed * 26) * q; _kick += _kickSpeed * q;
                _punchSpeed += (-_punch * 320 - _punchSpeed * 24) * q; _punch += _punchSpeed * q;
            }
            _shake = Mathf.Max(0, _shake - dt * 1.7f);
            _noise += dt * 23;
            float s = _shake * _shake * ShakeScale;
            Vector3 jolt = new Vector3(Wander(0), Wander(7), 0) * (s * 0.45f);
            Quaternion look = Quaternion.Euler(Pitch, _yaw, Wander(13) * s * 1.1f);
            Vector3 at = _focus + Vector3.up + _kick * ShakeScale - look * Vector3.forward * (_distanceNow - _punch * ShakeScale) + look * jolt;
            transform.SetPositionAndRotation(at, look);
        }

        private float Wander(float row) => Mathf.PerlinNoise(_noise, row) * 2 - 1;

        /// <summary>Where a point of the screen meets the level ground at a height.</summary>
        public bool OnGround(Vector2 screen, float height, out Vector3 at)
        {
            Ray ray = _camera.ScreenPointToRay(screen);
            at = default;
            if (ray.direction.y > -0.01f) return false;
            at = ray.GetPoint((height - ray.origin.y) / ray.direction.y);
            return true;
        }
    }
}

#nullable enable
using System;
using LongNight.Day;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

namespace LongNight.Detail
{
    /// <summary>
    /// The part of the detail that moves or shines: small life, crows and rats, marks on walls, windows, and rooms behind open
    /// doors. Everything that stands still comes with the placements of the world. Call <see cref="Show"/> once in each frame.
    /// </summary>
    [RequireComponent(typeof(DayLight))]
    public sealed class DetailWorld : MonoBehaviour
    {
        /// <summary>Metres within which the light of a room is worth its cost.</summary>
        private const float RoomReach = 34;

        [SerializeField] private TextAsset file = null!;
        [SerializeField] private Material smallLife = null!, wallMarks = null!;
        [SerializeField] private int wallMarksAcross = 4;
        [SerializeField] private CritterLook critters = new CritterLook();
        /// <summary>Brings the candela of the exported lights to the exposure of the day.</summary>
        [SerializeField] private float lampScale = 5;

        private DayLight _day = null!;
        private SmallLife _life = null!;
        private Critters _animals = null!;
        private TownWindows _windows = null!;
        private Light[] _rooms = Array.Empty<Light>();
        private float[] _roomLight = Array.Empty<float>();

        /// <summary>Set by the session when the rules keep the hours of each house.</summary>
        public IHomeLights? HomeLights { get; set; }
        public event Action<Vector3>? CrowsRose;

        /// <summary>For the builder of the scene.</summary>
        public void Assign(TextAsset detail, Material life, Material marks, int across, CritterLook look)
        {
            file = detail; smallLife = life; wallMarks = marks; wallMarksAcross = across; critters = look;
        }

        private void Start()
        {
            _day = GetComponent<DayLight>();
            DetailFile detail = JsonUtility.FromJson<DetailFile>(file.text);
            _life = new SmallLife(detail, smallLife);
            _animals = new Critters(detail, critters);
            _animals.CrowsRose += at => CrowsRose?.Invoke(at);
            _windows = new TownWindows(detail, _day.Curve);
            MakeRooms(detail);
            StartCoroutine(WallMarks.Place(detail, wallMarks, wallMarksAcross, transform));
        }

        private void MakeRooms(DetailFile detail)
        {
            _rooms = new Light[detail.rooms.Length];
            _roomLight = new float[_rooms.Length];
            for (int i = 0; i < _rooms.Length; i++)
            {
                RoomEntry r = detail.rooms[i];
                var o = new GameObject("Room") { hideFlags = HideFlags.DontSave };
                o.transform.SetParent(transform, false);
                o.transform.position = DetailFile.Point(r.position);
                Light l = o.AddComponent<Light>();
                l.type = LightType.Point;
                l.lightUnit = LightUnit.Candela;
                l.color = new Color(r.color[0], r.color[1], r.color[2]);
                l.range = r.radius;
                l.shadows = LightShadows.None;
                _roomLight[i] = r.intensity * lampScale;
                HDAdditionalLightData d = o.AddComponent<HDAdditionalLightData>();
                d.affectsVolumetric = true;
                l.enabled = false;
                _rooms[i] = l;
            }
        }

        /// <param name="ground">The point on the ground under the player.</param>
        /// <param name="hush">1 silences the world before a beast arrives.</param>
        public void Show(Vector3 ground, float cycle, float hush, Camera? camera, float dt)
        {
            if (_life == null) return;
            // Night as animals feel it: from the light and not from the clock.
            float light = _day.Look.sunLux * _day.Look.sun.share, night = 1 - Mathf.Clamp01(light / 40);
            _windows.Show(cycle, HomeLights, dt);
            _life.Draw(ground, camera);
            _animals.Draw(ground, night, hush, Time.time, dt, camera);
            for (int i = 0; i < _rooms.Length; i++)
            {
                Light l = _rooms[i];
                Vector3 to = l.transform.position - ground;
                float near = Mathf.Clamp01((RoomReach - Mathf.Sqrt(to.x * to.x + to.z * to.z)) / 6);
                bool on = near > 0;
                if (l.enabled != on) l.enabled = on;
                if (on) l.intensity = _roomLight[i] * near * (0.88f + 0.24f * Mathf.PerlinNoise(Time.time * 5.1f, i * 7.7f));
            }
        }

        private void OnDestroy() { _life?.Dispose(); _windows?.Dispose(); }
    }
}

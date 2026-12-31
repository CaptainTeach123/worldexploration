#nullable enable
using System;
using LongNight.World;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

namespace LongNight.Detail
{
    /// <summary>
    /// The part of the detail that moves or shines: small life, animals, marks on walls, windows, and rooms behind open
    /// doors. Everything that stands still comes with the placements of the world. Lives beside <see cref="NightWorld"/>, and
    /// runs after it in every frame.
    /// </summary>
    [RequireComponent(typeof(NightWorld)), DefaultExecutionOrder(50)]
    public sealed class DetailWorld : MonoBehaviour
    {
        /// <summary>Metres within which the light of a room is worth its cost.</summary>
        private const float RoomReach = 34;
        /// <summary>From the candela of the exported files to those of the exposures in World/day.json, as for lamps.</summary>
        private const float Brightness = 3.3f;

        [SerializeField] private TextAsset file = null!;
        [SerializeField] private Material smallLife = null!, wallMarks = null!;
        [SerializeField] private int wallMarksAcross = 4;
        [SerializeField] private CritterLook critters = new CritterLook();

        private NightWorld _world = null!;
        private SmallLife _life = null!;
        private Critters _animals = null!;
        private TownWindows _windows = null!;
        private SunkHouses _sunk = null!;
        private Light[] _rooms = Array.Empty<Light>();
        private float[] _roomLight = Array.Empty<float>();

        /// <summary>For the builder of the scene.</summary>
        public void Assign(TextAsset detail, Material life, Material marks, int across, CritterLook look)
        {
            file = detail; smallLife = life; wallMarks = marks; wallMarksAcross = across; critters = look;
        }

        private void Start()
        {
            _world = GetComponent<NightWorld>();
            if (_world.Library == null || file == null) { enabled = false; return; }
            DetailFile detail = JsonUtility.FromJson<DetailFile>(file.text);
            _life = new SmallLife(detail, smallLife);
            _animals = new Critters(critters);
            _windows = new TownWindows(detail, _world.Curve);
            _sunk = new SunkHouses(detail);
            _world.HouseTold += Told;
            _world.LampTold += _life.TellLamp;
            _world.TellAgain();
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
                _roomLight[i] = r.intensity * Brightness;
                HDAdditionalLightData d = o.AddComponent<HDAdditionalLightData>();
                d.affectsVolumetric = true;
                d.SetLightLayer((UnityEngine.Rendering.HighDefinition.RenderingLayerMask)DrawLayers.All, (UnityEngine.Rendering.HighDefinition.RenderingLayerMask)DrawLayers.All);
                l.enabled = false;
                _rooms[i] = l;
            }
        }

        private void Told(Vector3 at, bool windows, bool shutters, bool door, bool hearth)
        {
            // Behind closed shutters a lit room shows only through the cracks.
            _windows.Tell(at, windows ? shutters ? 1 : 0.3f : 0);
            _life.TellHearth(at, hearth);
        }

        private void LateUpdate()
        {
            if (_life == null) return;
            Vector3 ground = _world.Focus;
            Camera? camera = Camera.main;
            float dt = Time.deltaTime;
            _windows.Show(_world.Cycle, dt);
            _sunk.Show(dt);
            _life.Draw(ground, camera);
            if (_world.Wild != null) _animals.Draw(_world.Wild, ground, dt, camera);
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

        private void OnDestroy()
        {
            if (_world != null) { _world.HouseTold -= Told; if (_life != null) _world.LampTold -= _life.TellLamp; }
            _life?.Dispose();
            _windows?.Dispose();
        }
    }
}

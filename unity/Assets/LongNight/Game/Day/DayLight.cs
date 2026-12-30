#nullable enable
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

namespace LongNight.Day
{
    /// <summary>
    /// Sun, moon, sky, fog, exposure and grade for every moment of the day, from World/day.json.
    /// <para>
    /// There is one light. HDRP lets a single directional light throw shadows, so the same one is the sun by day and the
    /// moon by night, and changes over in the blue hour while neither gives light. It turns in every frame: at 0.45 degrees
    /// a second a shadow edge moves a small part of a pixel in each, which looks smoother than any step. It turns about the
    /// pole of its path, so that texels of the shadow map only slide along one axis, and the soft edge is wider than they are.
    /// </para>
    /// <para>
    /// The exposure is part of the curve and is never measured from the picture. A lantern, a fire or a bright wall can
    /// therefore not make the world pump.
    /// </para>
    /// </summary>
    public sealed class DayLight : MonoBehaviour
    {
        /// <summary>Metres between the lengths that the shadow distance may take. It changes only when the player zooms.</summary>
        private const float DistanceStep = 10;

        [SerializeField] private TextAsset curve = null!;

        private DayCurve _curve = null!;
        private Light _light = null!;
        private HDAdditionalLightData _data = null!;
        private VolumeProfile _profile = null!;
        private GradientSky _sky = null!;
        private Fog _fog = null!;
        private Exposure _exposure = null!;
        private ColorAdjustments _colour = null!;
        private ShadowsMidtonesHighlights _tint = null!;
        private HDShadowSettings _shadows = null!;
        private DayWeather _weather;
        private DayLook _look;
        private Vector3 _pole = Vector3.up;
        private float _indoor, _distance;
        private bool _isMoon, _hasWeather;

        public DayCurve Curve => _curve;
        /// <summary>The look of the last frame.</summary>
        public ref readonly DayLook Look => ref _look;
        public float Wind => _weather.wind;

        /// <summary>For the builder of the scene.</summary>
        public void Assign(TextAsset file) => curve = file;

        private void Awake()
        {
            _curve = new DayCurve(JsonUtility.FromJson<DayFile>(curve.text), DayPhases.FromLengths(45, 315, 75, 285));
            MakeLight();
            MakeVolume();
        }

        /// <summary>The phases of the clock of the rules, whenever they become known.</summary>
        public void SetPhases(in DayPhases phases) { if (!_curve.Phases.Equals(phases)) _curve.Phases = phases; }

        private void MakeLight()
        {
            var o = new GameObject("Sun and moon") { hideFlags = HideFlags.DontSave };
            o.transform.SetParent(transform, false);
            _light = o.AddComponent<Light>();
            _light.type = LightType.Directional;
            _light.lightUnit = LightUnit.Lux;
            _light.useColorTemperature = false;
            _light.shadows = LightShadows.Soft;
            _data = o.AddComponent<HDAdditionalLightData>();
            // Nobody sees the disc from above, and a gradient sky draws none.
            _data.interactsWithSky = false;
            _data.SetShadowResolutionOverride(false);
            _data.SetShadowResolutionLevel(2);
            // About four times the width of the real sun: a soft edge hides both texels and movement.
            _data.angularDiameter = 2.1f;
            _data.normalBias = 0.6f;
            _data.shadowUpdateMode = ShadowUpdateMode.EveryFrame;
        }

        private void MakeVolume()
        {
            _profile = ScriptableObject.CreateInstance<VolumeProfile>();
            _profile.hideFlags = HideFlags.DontSave;
            VisualEnvironment around = _profile.Add<VisualEnvironment>();
            around.skyType.Override((int)SkyType.Gradient);
            around.skyAmbientMode.Override(SkyAmbientMode.Dynamic);
            _sky = _profile.Add<GradientSky>();
            _sky.gradientDiffusion.Override(1.6f);
            _sky.skyIntensityMode.Override(SkyIntensityMode.Multiplier);
            _sky.exposure.Override(0);
            // Four readings a second make steps of about one percent at dusk, below what an eye can tell apart.
            _sky.updateMode.Override(EnvironmentUpdateMode.Realtime);
            _sky.updatePeriod.Override(0.25f);
            _fog = _profile.Add<Fog>();
            _fog.enabled.Override(true);
            _fog.enableVolumetricFog.Override(true);
            _fog.colorMode.Override(FogColorMode.ConstantColor);
            _fog.anisotropy.Override(0.35f);
            // Between houses the fog sees a third of the sky. With all of it, every street would drown in grey.
            _fog.globalLightProbeDimmer.Override(0.34f);
            _fog.depthExtent.Override(64);
            _fog.denoisingMode.Override(FogDenoisingMode.Reprojection);
            _exposure = _profile.Add<Exposure>();
            _exposure.mode.Override(ExposureMode.Fixed);
            _colour = _profile.Add<ColorAdjustments>();
            _tint = _profile.Add<ShadowsMidtonesHighlights>();
            _shadows = _profile.Add<HDShadowSettings>();
            _shadows.cascadeShadowSplitCount.Override(3);
            _shadows.cascadeShadowSplit0.Override(0.36f);
            _shadows.cascadeShadowSplit1.Override(0.62f);
            // The view from above has one depth all over, so the borders overlap widely and nothing shows where one ends.
            _shadows.cascadeShadowBorder0.Override(0.2f);
            _shadows.cascadeShadowBorder1.Override(0.2f);
            _shadows.cascadeShadowBorder2.Override(0.3f);
            var o = new GameObject("Light of the day") { hideFlags = HideFlags.DontSave };
            o.transform.SetParent(transform, false);
            Volume volume = o.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.priority = 10;
            volume.sharedProfile = _profile;
        }

        /// <param name="cycle">0 to 1 over a day and a night.</param>
        /// <param name="weather">As in the rules: clear, overcast, mist, rain or storm.</param>
        /// <param name="indoor">1 under a roof.</param>
        /// <param name="cameraDistance">Metres from the camera to the player.</param>
        /// <param name="ground">Height of the ground at the player. Fog lies on it.</param>
        public void Show(float cycle, string weather, float indoor, float cameraDistance, float ground, float dt)
        {
            _curve.Sample(cycle, out _look);
            DayWeather to = DayWeather.Of(weather);
            _weather.Follow(to, _hasWeather ? 1 - Mathf.Exp(-dt / 7) : 1);
            // Eyes need a moment when a door opens. That is the only change of exposure that does not come from the clock.
            _indoor = Mathf.Lerp(_indoor, indoor, _hasWeather ? 1 - Mathf.Exp(-dt / 0.9f) : 1);
            _hasWeather = true;

            ShowLight();
            ShowAir(ground);
            _exposure.fixedExposure.Override(_look.ev + _weather.exposure - 0.9f * _indoor);
            _colour.contrast.Override(_look.contrast);
            _colour.saturation.Override(_look.saturation - _weather.grey);
            _tint.shadows.Override(Wheel(_look.shadowTint));
            _tint.highlights.Override(Wheel(_look.lightTint));

            float distance = Mathf.Ceil((cameraDistance * 1.55f + 12) / DistanceStep) * DistanceStep;
            if (distance != _distance) { _distance = distance; _shadows.maxShadowDistance.Override(distance); }
        }

        private void ShowLight()
        {
            float sun = _look.sunLux * _look.sun.share, moon = _look.moonLux * _look.moon.share;
            // Change over only while the one that shone is almost gone.
            if (_isMoon ? sun > moon * 1.5f : moon > sun * 1.5f) _isMoon = !_isMoon;
            Aloft at = _isMoon ? _look.moon : _look.sun;
            float lux = (_isMoon ? moon : sun) * _weather.direct;
            Color colour = Colour(_isMoon ? _look.moonColor : _look.sunColor);
            // Never flat along the ground, where one stone would throw a shadow across the whole square.
            Vector3 towards = Towards(at.azimuth, Mathf.Max(at.height, 5));
            _pole = Vector3.Slerp(_pole, Pole(_isMoon), 0.1f);
            _light.transform.rotation = Quaternion.LookRotation(-towards, _pole);
            _light.color = colour;
            _light.intensity = lux;
            bool lit = lux > 0.02f;
            if (_light.enabled != lit) _light.enabled = lit;
            // Shadows soften into the haze near the horizon before the light itself goes.
            _data.SetShadowDimmer(Mathf.Clamp01(at.share * 1.4f), Mathf.Clamp01(at.share * 1.2f));
            Shader.SetGlobalVector(DayShader.KeyDirection, new Vector4(towards.x, towards.y, towards.z, lit ? 1 : 0));
            Shader.SetGlobalVector(DayShader.KeyLight, colour * lux);
        }

        private void ShowAir(float ground)
        {
            float sky = _look.skyNits * _weather.sky;
            Color middle = Colour(_look.skyMiddle);
            _sky.top.Override(Colour(_look.skyTop) * sky);
            _sky.middle.Override(middle * sky);
            _sky.bottom.Override(Colour(_look.skyLow) * sky);
            _fog.meanFreePath.Override(_look.fogMetres / _weather.fog);
            _fog.baseHeight.Override(ground + 1);
            _fog.maximumHeight.Override(ground + _look.fogHeight);
            _fog.albedo.Override(Colour(_look.fogColor));
            _fog.color.Override(Colour(_look.fogColor) * middle * sky * 0.34f);
            float mist = Mathf.Clamp01(_look.mist * Mathf.Lerp(1, 1.4f, Mathf.InverseLerp(1.2f, 2.5f, _weather.fog)) * (1 - 0.6f * _weather.wind));
            Shader.SetGlobalVector(DayShader.Day, new Vector4(_look.frost, _look.dew, _look.smoke, _look.motes * _weather.direct));
            Shader.SetGlobalVector(DayShader.Mist, new Vector4(mist, _look.mistHeight, _weather.wind, _isMoon ? 1 : 0));
            Shader.SetGlobalVector(DayShader.SkyLight, middle * (sky * Mathf.PI));
        }

        /// <summary>The axis about which the light turns, half way along its path.</summary>
        private Vector3 Pole(bool moon)
        {
            Aloft a = moon ? _look.moon : _look.sun;
            Vector3 now = Towards(a.azimuth, Mathf.Max(a.height, 5)), soon = Towards(a.azimuth + 2, Mathf.Max(a.height, 5));
            return Vector3.Cross(now, soon).normalized;
        }

        /// <summary>Where a light stands. North is -Z and east is -X, because the world was turned over for Unity.</summary>
        public static Vector3 Towards(float azimuth, float height)
        {
            float a = azimuth * Mathf.Deg2Rad, e = height * Mathf.Deg2Rad, c = Mathf.Cos(e);
            return new Vector3(-Mathf.Sin(a) * c, Mathf.Sin(e), -Mathf.Cos(a) * c);
        }

        private static Color Colour(Rgb c) => new Color(c.r, c.g, c.b);
        private static Vector4 Wheel(Rgb c) => new Vector4(c.r, c.g, c.b, 0);

        private void OnDestroy()
        {
            if (_profile != null) CoreUtils.Destroy(_profile);
        }
    }
}

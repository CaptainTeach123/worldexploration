#nullable enable
using System;
using LongNight.Day;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;
using Random = UnityEngine.Random;

namespace LongNight.World
{
    /// <summary>Weather as weights that drift, so that nothing in the picture ever jumps.</summary>
    internal struct Air
    {
        public float rain, storm, mist, cloud;

        public static Air Of(string weather) => weather switch
        {
            "rain" => new Air { rain = 0.62f, cloud = 0.7f },
            "storm" => new Air { rain = 1, storm = 1, cloud = 1 },
            "mist" => new Air { mist = 1, cloud = 0.5f },
            "overcast" => new Air { cloud = 0.6f },
            _ => default,
        };

        public void Drift(in Air to, float step)
        {
            rain = Mathf.MoveTowards(rain, to.rain, step); storm = Mathf.MoveTowards(storm, to.storm, step);
            mist = Mathf.MoveTowards(mist, to.mist, step); cloud = Mathf.MoveTowards(cloud, to.cloud, step);
        }
    }

    /// <summary>
    /// Sun, moon, sky, fog and grade. Everything lives in one global volume that is made at run time. Other volumes,
    /// such as the one for pain, may lie over it with a higher priority.
    /// </summary>
    public sealed class Atmosphere : IDisposable
    {
        private readonly GameObject _root;
        private readonly VolumeProfile _profile;
        private readonly HDAdditionalLightData _key, _rim;
        private readonly Light _keyLight, _rimLight;
        private readonly Exposure _exposure;
        private readonly GradientSky _sky;
        private readonly Fog _fog;
        private readonly ColorAdjustments _grade;
        private readonly HDShadowSettings _shadows;
        private readonly ScreenSpaceReflection _mirror;
        private readonly GlobalIllumination _bounce;
        private readonly IndirectLightingController _fill;

        /// <summary>
        /// Stops by which the day is opened. The curve of the day was chosen with pictures of tools/unity/detail/picture.py, whose tone
        /// curve is one stop brighter than that of HDRP. The rest, and less at night, was chosen in Unity itself.
        /// </summary>
        public const float Opened = 1.5f;
        /// <summary>The rendering layer of people. Only they are lit by the rim light, which throws no shadow and would shine through walls.</summary>
        private const uint People = 1u << 1;

        private readonly ShadowsMidtonesHighlights _tones;
        private float _flash, _nextFlash = 6, _ground, _reach;
        private bool _placed, _moon;

        /// <summary>A flash of lightning: how far away it was, in metres. Sound follows light by three seconds for each kilometre.</summary>
        public event Action<float>? Lightning;

        public Atmosphere(Transform parent)
        {
            _root = new GameObject("Atmosphere");
            _root.transform.SetParent(parent, false);
            _profile = ScriptableObject.CreateInstance<VolumeProfile>();
            _profile.hideFlags = HideFlags.DontSave;
            Volume volume = _root.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.priority = 0;
            volume.sharedProfile = _profile;

            VisualEnvironment environment = _profile.Add<VisualEnvironment>();
            environment.skyType.Override((int)SkyType.Gradient);
            environment.skyAmbientMode.Override(SkyAmbientMode.Dynamic);
            _sky = _profile.Add<GradientSky>();
            _sky.gradientDiffusion.Override(1.4f);
            _sky.skyIntensityMode.Override(SkyIntensityMode.Multiplier);
            _sky.updateMode.Override(EnvironmentUpdateMode.Realtime);
            // Four times a second a sky at dusk changes by about one percent each time, which no eye can tell apart.
            _sky.updatePeriod.Override(0.25f);
            _exposure = _profile.Add<Exposure>();
            _exposure.mode.Override(ExposureMode.Fixed);

            _fog = _profile.Add<Fog>();
            _fog.enabled.Override(true);
            _fog.colorMode.Override(FogColorMode.SkyColor);
            _fog.maxFogDistance.Override(1500);
            _fog.enableVolumetricFog.Override(true);
            // The camera is 12 to 28 m away and sees nothing beyond 55, so all slices serve that stretch.
            _fog.depthExtent.Override(58);
            _fog.sliceDistributionUniformity.Override(0.55f);
            _fog.anisotropy.Override(0.35f);
            _fog.denoisingMode.Override(FogDenoisingMode.Reprojection);
            // A size that we choose, instead of a share of a budget that HDRP divides by itself. See SetFog.
            _fog.quality.Override(ScalableSettingLevelParameter.LevelCount);
            _fog.fogControlMode = FogControl.Manual;
            // The control mode is a private parameter of HDRP, and only this switches it on for the blending of volumes.
            _fog.SetAllOverridesTo(true);
            SetFog(NightQuality.FogGrain);

            _shadows = _profile.Add<HDShadowSettings>();
            _shadows.cascadeShadowSplitCount.Override(2);
            _shadows.cascadeShadowSplit0.Override(0.46f);
            // From above, one depth fills the picture, so the cascades overlap widely and nobody sees where one ends.
            _shadows.cascadeShadowBorder0.Override(0.22f);
            _shadows.cascadeShadowBorder1.Override(0.3f);

            ContactShadows contact = _profile.Add<ContactShadows>();
            contact.enable.Override(true);
            contact.length.Override(0.12f);
            contact.maxDistance.Override(60);
            MicroShadowing joints = _profile.Add<MicroShadowing>();
            joints.enable.Override(true);
            // Joints are dark in the pictures already, and darker again where they are wet.
            joints.opacity.Override(0.5f);

            ScreenSpaceAmbientOcclusion corners = _profile.Add<ScreenSpaceAmbientOcclusion>();
            corners.intensity.Override(1.1f);
            corners.radius.Override(1.4f);
            corners.directLightingStrength.Override(0.2f);
            _mirror = _profile.Add<ScreenSpaceReflection>();
            // Without this only a perfect mirror reflects what stands around it, and puddles would show open sky between houses.
            _mirror.SetAllOverridesTo(true);
            _mirror.minSmoothness = 0.6f;
            _mirror.smoothnessFadeStart = 0.8f;
            _mirror.enabled.Override(true);
            _mirror.reflectSky.Override(true);
            _bounce = _profile.Add<GlobalIllumination>();
            _fill = _profile.Add<IndirectLightingController>();
            SetRays(NightQuality.TracesRays);

            Tonemapping tone = _profile.Add<Tonemapping>();
            tone.mode.Override(TonemappingMode.ACES);
            Bloom bloom = _profile.Add<Bloom>();
            bloom.threshold.Override(1.8f);
            bloom.intensity.Override(0.22f);
            bloom.scatter.Override(0.66f);
            // The default profile of HDRP blurs at half strength, which would smear the whole street whenever the view follows.
            _profile.Add<MotionBlur>().intensity.Override(0);
            FilmGrain grain = _profile.Add<FilmGrain>();
            grain.type.Override(FilmGrainLookup.Medium1);
            grain.intensity.Override(0.22f);
            grain.response.Override(0.75f);
            Vignette vignette = _profile.Add<Vignette>();
            vignette.intensity.Override(0.26f);
            vignette.smoothness.Override(0.45f);
            _grade = _profile.Add<ColorAdjustments>();
            _tones = _profile.Add<ShadowsMidtonesHighlights>();

            _key = Directional("Moon and sun");
            _key.EnableShadows(true);
            _key.SetShadowResolutionOverride(false);
            _key.SetShadowResolutionLevel(3);
            _key.useContactShadow.useOverride = true;
            _key.useContactShadow.@override = true;
            _key.volumetricDimmer = 1.1f;
            // The light itself fades towards the horizon. Thinner shadows would let it through the houses.
            _key.SetShadowDimmer(1, 1);
            // Sun and moon also draw the shadows of plants, which stand on a rendering layer that lamps leave out.
            _key.SetLightLayer(UnityEngine.Rendering.HighDefinition.RenderingLayerMask.LightLayerDefault, UnityEngine.Rendering.HighDefinition.RenderingLayerMask.LightLayerDefault | (UnityEngine.Rendering.HighDefinition.RenderingLayerMask)PlantField.ShadeLayer);
            // Silver along the edges of cloaks and stones, from behind and without a shadow of its own.
            _rim = Directional("Rim");
            _rim.affectsVolumetric = false;
            _rim.SetLightLayer((UnityEngine.Rendering.HighDefinition.RenderingLayerMask)People, (UnityEngine.Rendering.HighDefinition.RenderingLayerMask)People);
            _rim.transform.rotation = Quaternion.Euler(24, 100, 0);
            _keyLight = _key.GetComponent<Light>();
            _rimLight = _rim.GetComponent<Light>();
        }

        /// <summary>Traces reflections and bounced light, or falls back to what the screen shows.</summary>
        public void SetRays(bool on)
        {
            _mirror.tracing.Override(on ? RayCastingMode.Mixed : RayCastingMode.RayMarching);
            _bounce.enable.Override(on);
            _bounce.tracing.Override(on ? RayCastingMode.Mixed : RayCastingMode.RayMarching);
        }

        /// <summary>Cells of the fog: one for so many points of the screen along each side, and slices into the depth.</summary>
        public void SetFog((float Points, int Slices) grain)
        {
            _fog.screenResolutionPercentage.Override(100 / grain.Points);
            _fog.volumeSliceCount.Override(grain.Slices);
        }

        private HDAdditionalLightData Directional(string name)
        {
            var o = new GameObject(name);
            o.transform.SetParent(_root.transform, false);
            HDAdditionalLightData light = o.AddHDLight(LightType.Directional);
            light.interactsWithSky = false;
            return light;
        }

        /// <summary>
        /// Everything about the light of this frame, from the curve of the day (Game/Day) and the weather. The exposure belongs
        /// to the curve and is never measured from the picture, so that no lantern or bright wall makes the world pump.
        /// </summary>
        internal void Update(in DayLook look, in Air air, float indoor, float groundHeight, float cameraDistance, float dt)
        {
            Flash(air.storm, dt);
            Turn(look, air, indoor);
            float inside = 1 - indoor * 0.72f, sky = look.skyNits * Mathf.Lerp(1, 0.8f, air.cloud) * Mathf.Lerp(1, 0.75f, air.storm);
            Color middle = Colour(look.skyMiddle);
            _sky.top.Override(Colour(look.skyTop));
            _sky.middle.Override(Horizon(look));
            _sky.bottom.Override(Earth(look));
            _sky.multiplier.Override(sky);
            float night = Mathf.InverseLerp(5.4f, 1.8f, look.ev);
            // The sky is one for the whole world and is worked out four times a second. What reaches a room, or a flash, goes through here.
            // Streets are narrow and see a part of the sky, which nothing else in the picture knows. At night there is more of it than is
            // true, because eyes get used to the dark: shade has to stay readable beside moonlight.
            _fill.indirectDiffuseLightingMultiplier.Override(Mathf.Lerp(0.70f, 1.7f, night) * inside * (1 + _flash * 3 / Mathf.Max(0.5f, sky)));
            _fill.reflectionLightingMultiplier.Override(inside);
            // Under cloud the eye opens a little less than the light falls, so bad weather stays darker than good.
            _exposure.fixedExposure.Override(look.ev - Mathf.Lerp(Opened, 0.75f * Opened, night) - indoor * 0.35f - 0.25f * air.cloud - 0.2f * air.storm);

            // The mist stays at the feet of the traveller when the road climbs.
            if (!_placed) { _ground = groundHeight; _placed = true; }
            _ground = Mathf.Lerp(_ground, groundHeight, 1 - Mathf.Exp(-dt * 0.8f));
            float thick = Mathf.Max(air.mist, air.rain);
            _fog.baseHeight.Override(_ground + 0.5f);
            _fog.maximumHeight.Override(_ground + 0.5f + look.fogHeight * Mathf.Lerp(1, 1.7f, thick));
            _fog.meanFreePath.Override(look.fogMetres * Mathf.Lerp(1, 0.30f, air.mist) * Mathf.Lerp(1, 0.55f, air.rain));
            _fog.albedo.Override(Colour(look.fogColor));
            // Between houses the fog sees a part of the sky. With all of it, every street would drown in grey. It does not follow _fill.
            _fog.globalLightProbeDimmer.Override(Mathf.Lerp(0.46f, 0.95f, night) * inside);

            _grade.contrast.Override(look.contrast - 14 * night);
            _grade.saturation.Override(look.saturation - 8 * air.cloud);
            _tones.shadows.Override(Tint(look.shadowTint));
            _tones.highlights.Override(Tint(look.lightTint));
            // One set of cascades for each ten metres of zoom. Between them nothing about the shadow maps changes but the light.
            float reach = Mathf.Ceil((cameraDistance * 1.55f + 12) / 10) * 10;
            if (reach != _reach) { _reach = reach; _shadows.maxShadowDistance.Override(reach); }

            Sheets = Mathf.Clamp01(look.mist * 0.72f + air.mist * 0.45f - air.storm * 0.25f) * (1 - indoor);
            FlashNow = _flash;
            float wind = Mathf.Clamp01(0.2f + air.rain * 0.3f + air.storm * 0.8f - air.mist * 0.15f);
            Shader.SetGlobalVector(DayShader.Day, new Vector4(look.frost * (1 - air.rain), look.dew, look.smoke, look.motes * (1 - air.cloud * 0.6f) * (1 - air.rain)));
            Shader.SetGlobalVector(DayShader.Mist, new Vector4(Sheets, look.mistHeight, wind, _moon ? 1 : 0));
            Shader.SetGlobalVector(DayShader.SkyLight, middle * (sky * Mathf.PI * 0.6f));
        }

        /// <summary>
        /// The one light that throws shadows is the sun by day and the moon by night, and changes over in the blue hour while
        /// neither gives any. It turns in every frame: in one frame a shadow edge moves by a small part of a pixel, which looks
        /// smoother than any step. Its roll follows the pole of its path, so that texels of the shadow map slide along one axis,
        /// and the soft end of the shadow is wider than they are. Together that keeps moving shadows from shimmering.
        /// </summary>
        private void Turn(in DayLook look, in Air air, float indoor)
        {
            float sun = look.sunLux * look.sun.share, moonlight = look.moonLux * look.moon.share;
            if (_moon ? sun > moonlight * 1.5f : moonlight > sun * 1.5f) { _moon = !_moon; _key.angularDiameter = _moon ? 4f : 2.1f; }
            Aloft at = _moon ? look.moon : look.sun;
            // Never flat along the ground, where a single stone would darken the whole square.
            float height = Mathf.Max(at.height, 7);
            Vector3 towards = Towards(at.azimuth, height), pole = Vector3.Cross(towards, Towards(at.azimuth + 2, height)).normalized;
            _key.transform.rotation = Quaternion.LookRotation(-towards, pole);
            float cloud = 1 - air.cloud * (_moon ? 0.42f : 0.62f) - air.mist * 0.15f - air.storm * 0.15f, lux = (_moon ? moonlight : sun) * cloud;
            Color colour = Colour(_moon ? look.moonColor : look.sunColor);
            _keyLight.color = Color.Lerp(colour, new Color(0.82f, 0.9f, 1f), _flash);
            // Half of the moon of the curve. All of it burns white pools into wet stone, and leaves nothing but black beside them.
            _keyLight.intensity = lux * (_moon ? 0.5f : 1) + _flash * 46;
            // Mist that is lit in one place and black in the next looks like rags. By night it takes most of its light from the sky.
            _key.volumetricDimmer = _moon ? 0.4f : 1.1f;
            _rimLight.color = new Color(0.60f, 0.74f, 1f);
            _rimLight.intensity = 0.26f * look.moonLux * look.moon.share * (1 - 0.6f * indoor);
            Shader.SetGlobalVector(DayShader.KeyDirection, new Vector4(towards.x, towards.y, towards.z, lux > 0.02f ? 1 : 0));
            Shader.SetGlobalVector(DayShader.KeyLight, colour * lux);
        }

        /// <summary>Where a light stands. North is -Z and east is -X, because the world was turned over for Unity.</summary>
        private static Vector3 Towards(float azimuth, float height)
        {
            float a = azimuth * Mathf.Deg2Rad, e = height * Mathf.Deg2Rad, c = Mathf.Cos(e);
            return new Vector3(-Mathf.Sin(a) * c, Mathf.Sin(e), -Mathf.Cos(a) * c);
        }

        private static Color Colour(Rgb c) => new Color(c.r, c.g, c.b);

        /// <summary>The sky of HDRP has one colour at the horizon and another below it. The curve of the day names the first one "low".</summary>
        public static Color Horizon(in DayLook look) => Color.Lerp(Colour(look.skyMiddle), Colour(look.skyLow), 0.4f);
        /// <summary>What wet earth and stone throw back from below. As bright as the sky, it would light chins and eaves from underneath.</summary>
        public static Color Earth(in DayLook look) => new Color(0.26f, 0.25f, 0.24f) * Colour(look.skyMiddle);

        /// <summary>HDRP takes these colours as those of a screen and makes them linear. Ours are factors, and linear already.</summary>
        private static Vector4 Tint(Rgb c) => new Vector4(Mathf.LinearToGammaSpace(c.r), Mathf.LinearToGammaSpace(c.g), Mathf.LinearToGammaSpace(c.b), 0);

        /// <summary>Strength of the sheets of mist, from 0 to 1.</summary>
        internal float Sheets { get; private set; }
        internal float FlashNow { get; private set; }

        private void Flash(float storm, float dt)
        {
            _flash = Mathf.Max(0, _flash - dt * (_flash > 0.55f ? 9 : 2.6f));
            if (storm < 0.5f) return;
            _nextFlash -= dt;
            if (_nextFlash > 0) return;
            bool again = Random.value < 0.4f;
            _nextFlash = again ? Random.Range(0.08f, 0.2f) : Random.Range(7f, 24f);
            float away = Random.Range(300f, 2600f);
            _flash = Mathf.Lerp(1, 0.35f, away / 2600);
            if (!again) Lightning?.Invoke(away);
        }

        public void Dispose()
        {
            UnityEngine.Object.Destroy(_root);
            UnityEngine.Object.Destroy(_profile);
        }
    }
}

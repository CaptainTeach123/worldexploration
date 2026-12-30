#nullable enable
using System;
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

        private float _flash, _nextFlash = 6, _ground;
        private bool _placed;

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
            _sky.updatePeriod.Override(0.5f);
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

            _shadows = _profile.Add<HDShadowSettings>();
            _shadows.maxShadowDistance.Override(75);
            _shadows.cascadeShadowSplitCount.Override(2);
            _shadows.cascadeShadowSplit0.Override(0.46f);

            ContactShadows contact = _profile.Add<ContactShadows>();
            contact.enable.Override(true);
            contact.length.Override(0.12f);
            contact.maxDistance.Override(60);
            _profile.Add<MicroShadowing>().enable.Override(true);

            ScreenSpaceAmbientOcclusion corners = _profile.Add<ScreenSpaceAmbientOcclusion>();
            corners.intensity.Override(1.1f);
            corners.radius.Override(1.4f);
            corners.directLightingStrength.Override(0.2f);
            _mirror = _profile.Add<ScreenSpaceReflection>();
            _mirror.enabled.Override(true);
            _mirror.reflectSky.Override(true);
            _bounce = _profile.Add<GlobalIllumination>();
            SetRays(NightQuality.TracesRays);

            Tonemapping tone = _profile.Add<Tonemapping>();
            tone.mode.Override(TonemappingMode.ACES);
            Bloom bloom = _profile.Add<Bloom>();
            bloom.threshold.Override(0.9f);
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
            ShadowsMidtonesHighlights tones = _profile.Add<ShadowsMidtonesHighlights>();
            tones.shadows.Override(new Vector4(0.92f, 0.98f, 1.10f, -0.03f));
            tones.highlights.Override(new Vector4(1.05f, 1.0f, 0.95f, 0.02f));

            _key = Directional("Moon and sun");
            _key.EnableShadows(true);
            _key.SetShadowResolutionOverride(false);
            _key.SetShadowResolutionLevel(3);
            _key.useContactShadow.useOverride = true;
            _key.useContactShadow.@override = true;
            _key.volumetricDimmer = 1.1f;
            _key.shadowDimmer = 1;
            // Silver along the edges of cloaks and stones, from behind and without a shadow of its own.
            _rim = Directional("Rim");
            _rim.affectsVolumetric = false;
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

        private HDAdditionalLightData Directional(string name)
        {
            var o = new GameObject(name);
            o.transform.SetParent(_root.transform, false);
            HDAdditionalLightData light = o.AddHDLight(LightType.Directional);
            light.interactsWithSky = false;
            return light;
        }

        /// <summary>Everything about the light of this frame. Returns how brightly windows glow, from 0 to 1.</summary>
        internal float Update(in SkyClock clock, in Air air, float indoor, float groundHeight, float dt)
        {
            SkyLook look = SkyLook.Mix(SkyLook.Day, SkyLook.Night, clock.night);
            look = SkyLook.Mix(look, SkyLook.Dusk, clock.dusk);
            Flash(air.storm, dt);

            bool moon = clock.moon > 0;
            Transform key = _key.transform;
            key.rotation = moon ? SkyClock.MoonTurn : clock.sunTurn;
            float cloud = 1 - air.cloud * (moon ? 0.42f : 0.62f) - air.mist * 0.15f;
            _keyLight.color = Color.Lerp(moon ? SkyLook.Night.key : look.key, new Color(0.82f, 0.9f, 1f), _flash);
            // The moon is huge here, which gives its glint in a puddle some size and its shadows a soft end.
            _key.angularDiameter = moon ? 2.6f : 1.2f;
            _keyLight.intensity = (moon ? clock.moon * SkyLook.Night.lux : clock.sun * look.lux) * cloud + _flash * 46;
            _rimLight.color = new Color(0.60f, 0.74f, 1f);
            _rimLight.intensity = Mathf.Lerp(0.9f, 0.75f, clock.night) * (1 - indoor);

            float inside = 1 - indoor * 0.72f;
            _sky.top.Override(look.skyTop);
            _sky.middle.Override(look.skyMiddle);
            _sky.bottom.Override(look.skyBottom);
            _sky.multiplier.Override(look.sky * Mathf.Lerp(1, 0.8f, air.cloud) * inside + _flash * 3);
            _exposure.fixedExposure.Override(look.exposure - indoor * 0.35f);

            // The mist stays at the feet of the traveller when the road climbs.
            if (!_placed) { _ground = groundHeight; _placed = true; }
            _ground = Mathf.Lerp(_ground, groundHeight, 1 - Mathf.Exp(-dt * 0.8f));
            _fog.baseHeight.Override(_ground + 0.5f);
            _fog.maximumHeight.Override(_ground + 0.5f + Mathf.Lerp(16, 34, Mathf.Max(air.mist, air.rain)));
            _fog.meanFreePath.Override(look.clearness * Mathf.Lerp(1, 0.30f, air.mist) * Mathf.Lerp(1, 0.55f, air.rain));
            _fog.albedo.Override(look.fog);
            _fog.globalLightProbeDimmer.Override(Mathf.Lerp(0.9f, 0.5f, indoor));

            _grade.contrast.Override(look.contrast);
            _grade.saturation.Override(look.saturation);
            _grade.colorFilter.Override(look.filter);
            Sheets = Mathf.Clamp01(look.sheets + air.mist * 0.45f - air.storm * 0.2f) * (1 - indoor);
            FlashNow = _flash;
            return Mathf.Lerp(0.10f, 1, Mathf.Max(clock.night, clock.dusk * 0.7f));
        }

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

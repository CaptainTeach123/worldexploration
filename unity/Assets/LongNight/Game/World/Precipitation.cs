#nullable enable
using UnityEngine;

namespace LongNight.World
{
    /// <summary>Rain, splashes and snow around the player. Rings on puddles are drawn by the ground itself.</summary>
    internal sealed class Precipitation
    {
        private const float Side = 36, High = 14, RainSpeed = 19, SnowSpeed = 1.7f;

        private readonly ParticleSystem _rain, _splash, _snow;
        private readonly LandSampler _land;
        private float _owed;

        public Precipitation(WorldLibrary library, LandSampler land, Transform parent)
        {
            _land = land;
            _rain = Falling("Rain", library.rainMaterial, parent, RainSpeed, High / RainSpeed, 0.018f, 3600, 0.055f);
            _snow = Falling("Snow", library.snowMaterial, parent, SnowSpeed, High / SnowSpeed, 0.045f, 3000, 0);
            ParticleSystem.NoiseModule drift = _snow.noise;
            drift.enabled = true;
            drift.strength = 0.7f;
            drift.frequency = 0.28f;
            _splash = Make("Splashes", library.splashMaterial, parent, 900);
            ParticleSystem.MainModule main = _splash.main;
            main.startLifetime = 0.16f;
            main.startSpeed = 0;
            main.startSize = 0.14f;
            ParticleSystem.SizeOverLifetimeModule grow = _splash.sizeOverLifetime;
            grow.enabled = true;
            grow.size = new ParticleSystem.MinMaxCurve(1, AnimationCurve.Linear(0, 0.25f, 1, 1));
            _splash.GetComponent<ParticleSystemRenderer>().renderMode = ParticleSystemRenderMode.HorizontalBillboard;
        }

        /// <param name="open">1 under the sky, 0 under a roof.</param>
        public void Update(Vector3 focus, float rain, float snowing, float wind, float open, float dt)
        {
            float wet = rain * (1 - snowing) * open, white = Mathf.Max(snowing * 0.35f, rain * snowing) * open;
            var blow = new Vector3(wind * 4.6f, 0, wind * 3.2f);
            Move(_rain, focus - blow * (High / RainSpeed * 0.5f), blow, 3400 * wet);
            Move(_snow, focus - blow * 0.9f, blow * 0.35f, 260 * white);

            _owed = Mathf.Min(60, _owed + 1500 * wet * dt);
            for (; _owed >= 1; _owed--)
            {
                float x = focus.x + Random.Range(-13f, 13f), z = focus.z + Random.Range(-13f, 13f);
                _splash.Emit(new ParticleSystem.EmitParams { position = new Vector3(x, _land.Height(x, z) + 0.03f, z), applyShapeToPosition = false }, 1);
            }
        }

        private static void Move(ParticleSystem system, Vector3 focus, Vector3 blow, float rate)
        {
            system.transform.position = focus + Vector3.up * (High - 1);
            ParticleSystem.EmissionModule emission = system.emission;
            emission.rateOverTime = rate;
            ParticleSystem.VelocityOverLifetimeModule velocity = system.velocityOverLifetime;
            velocity.x = blow.x;
            velocity.z = blow.z;
        }

        private static ParticleSystem Falling(string name, Material material, Transform parent, float speed, float life, float size, int most, float stretch)
        {
            ParticleSystem system = Make(name, material, parent, most);
            ParticleSystem.MainModule main = system.main;
            main.startSpeed = 0;
            main.startLifetime = life;
            main.startSize = new ParticleSystem.MinMaxCurve(size * 0.7f, size * 1.3f);
            ParticleSystem.ShapeModule shape = system.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(Side, 0.5f, Side);
            // All three axes must use the same kind of curve, or Unity refuses the module.
            ParticleSystem.VelocityOverLifetimeModule velocity = system.velocityOverLifetime;
            velocity.enabled = true;
            velocity.space = ParticleSystemSimulationSpace.World;
            velocity.x = 0;
            velocity.y = -speed;
            velocity.z = 0;
            ParticleSystemRenderer renderer = system.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = stretch > 0 ? ParticleSystemRenderMode.Stretch : ParticleSystemRenderMode.Billboard;
            renderer.velocityScale = stretch;
            renderer.lengthScale = 1;
            return system;
        }

        private static ParticleSystem Make(string name, Material material, Transform parent, int most)
        {
            var o = new GameObject(name) { hideFlags = HideFlags.DontSave };
            o.transform.SetParent(parent, false);
            ParticleSystem system = o.AddComponent<ParticleSystem>();
            ParticleSystem.MainModule main = system.main;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = most;
            main.playOnAwake = true;
            ParticleSystem.EmissionModule emission = system.emission;
            emission.rateOverTime = 0;
            ParticleSystem.ShapeModule shape = system.shape;
            shape.enabled = false;
            ParticleSystemRenderer renderer = o.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            system.Play();
            return system;
        }
    }
}

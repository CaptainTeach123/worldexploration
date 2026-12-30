#nullable enable
using System.Collections.Generic;
using UnityEngine;

namespace LongNight.Play
{
    public enum Speck { Blood, Spark, Ember, Dust, Splash, Frost, Leaf, Breath, Flame, Wax, Herb, Mote, Gloom, Violet }

    /// <summary>
    /// Small flying things. One particle system for each kind, asked for particles one by one, so that nothing is made or
    /// thrown away in a fight. They fade by growing smaller or by a sheet of fading pictures, because the materials of the
    /// pipeline take no colour from a particle.
    /// </summary>
    internal sealed class Specks
    {
        private readonly Dictionary<Speck, ParticleSystem> _systems = new Dictionary<Speck, ParticleSystem>();
        private static readonly int Tint = Shader.PropertyToID("_UnlitColor");
        private readonly System.Random _random = new System.Random();

        public Specks(Transform parent, PlayAssets assets)
        {
            Make(parent, assets, Speck.Blood, "blood", 420, 2.4f, 0.1f, stretch: 0.045f, collide: true);
            Make(parent, assets, Speck.Spark, "spark", 260, 1.6f, 0.15f, stretch: 0.06f, collide: true);
            Make(parent, assets, Speck.Ember, "ember", 1400, -0.12f, 0.9f, wander: 0.7f);
            Make(parent, assets, Speck.Dust, "dust", 220, -0.02f, 1.6f, sheet: 4, grow: 2.4f, wander: 0.2f);
            Make(parent, assets, Speck.Splash, "splash", 320, 1.9f, 0.1f, stretch: 0.03f, collide: true);
            Make(parent, assets, Speck.Frost, "frost", 320, 0.12f, 1.1f, wander: 0.5f);
            Make(parent, assets, Speck.Leaf, "leaf", 220, 0.35f, 1.4f, wander: 1.6f, spin: true);
            Make(parent, assets, Speck.Breath, "breath", 60, -0.03f, 2.2f, sheet: 4, grow: 3.2f);
            Make(parent, assets, Speck.Flame, "flame", 260, -0.2f, 0.2f, sheet: 4, upright: true);
            Make(parent, assets, Speck.Wax, "ember", 160, 0.8f, 0.4f);
            // The Professor's own are pictures of the others in other colours, so that nothing new has to be built for them.
            Make(parent, assets, Speck.Herb, "leaf", 260, 0.02f, 1.2f, wander: 0.9f, spin: true, tint: new Color(2.4f, 15, 9, 1).gamma);
            Make(parent, assets, Speck.Mote, "spark", 520, -0.03f, 1.4f, wander: 0.45f, tint: new Color(1.7f, 2.1f, 0.6f, 1).gamma);
            Make(parent, assets, Speck.Gloom, "dust", 320, -0.01f, 1.3f, sheet: 4, grow: 2.2f, wander: 0.35f, tint: new Color(0.10f, 0.05f, 0.16f, 0.6f));
            Make(parent, assets, Speck.Violet, "spark", 260, -0.05f, 1.1f, wander: 0.8f, tint: new Color(1.1f, 0.4f, 2.4f, 1).gamma);
        }

        private void Make(Transform parent, PlayAssets assets, Speck kind, string material, int most, float gravity, float drag, float stretch = 0, bool collide = false, float wander = 0, int sheet = 1, float grow = 0, bool spin = false, bool upright = false, Color? tint = null)
        {
            Material? m = assets.Material(material);
            if (m == null) return;
            if (tint is Color c0) { m = new Material(m) { name = kind.ToString() }; m.SetColor(Tint, c0); }
            var go = new GameObject(kind.ToString());
            go.transform.SetParent(parent, false);
            var s = go.AddComponent<ParticleSystem>();
            s.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            ParticleSystem.MainModule main = s.main;
            main.loop = true; main.playOnAwake = false; main.maxParticles = most; main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.gravityModifier = gravity; main.startSpeed = 0; main.cullingMode = ParticleSystemCullingMode.AlwaysSimulate;
            ParticleSystem.EmissionModule emission = s.emission; emission.enabled = false;
            ParticleSystem.ShapeModule shape = s.shape; shape.enabled = false;
            if (drag > 0)
            {
                ParticleSystem.LimitVelocityOverLifetimeModule limit = s.limitVelocityOverLifetime;
                limit.enabled = true; limit.limit = 100; limit.drag = drag; limit.multiplyDragByParticleSize = false;
            }
            if (wander > 0)
            {
                ParticleSystem.NoiseModule noise = s.noise;
                noise.enabled = true; noise.strength = wander; noise.frequency = 0.6f; noise.scrollSpeed = 0.3f; noise.quality = ParticleSystemNoiseQuality.Medium;
            }
            ParticleSystem.SizeOverLifetimeModule size = s.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1, grow > 0 ? AnimationCurve.EaseInOut(0, 0.5f, 1, grow) : new AnimationCurve(new Keyframe(0, 1), new Keyframe(0.6f, 0.85f), new Keyframe(1, 0)));
            if (sheet > 1)
            {
                ParticleSystem.TextureSheetAnimationModule pictures = s.textureSheetAnimation;
                pictures.enabled = true; pictures.numTilesX = pictures.numTilesY = sheet;
            }
            if (spin)
            {
                ParticleSystem.RotationOverLifetimeModule turn = s.rotationOverLifetime;
                turn.enabled = true; turn.separateAxes = true;
                turn.x = turn.y = turn.z = new ParticleSystem.MinMaxCurve(-4, 4);
            }
            if (collide)
            {
                // A plane that follows the fight is enough: drops need to stop at the ground, not to bounce off chairs.
                ParticleSystem.CollisionModule c = s.collision;
                c.enabled = true; c.type = ParticleSystemCollisionType.Planes;
                c.bounce = kind == Speck.Spark ? 0.35f : 0; c.dampen = kind == Speck.Spark ? 0.4f : 0.9f; c.lifetimeLoss = kind == Speck.Spark ? 0.2f : 0.55f;
                var ground = new GameObject("Ground").transform;
                ground.SetParent(go.transform, false);
                c.AddPlane(ground);
            }
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = m;
            r.renderMode = stretch > 0 ? ParticleSystemRenderMode.Stretch : upright ? ParticleSystemRenderMode.VerticalBillboard : ParticleSystemRenderMode.Billboard;
            r.velocityScale = stretch; r.lengthScale = stretch > 0 ? 1.6f : 1;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false;
            r.maxParticleSize = 1;
            s.Play();
            _systems[kind] = s;
        }

        /// <summary>Lets drops land at this height from now on.</summary>
        public void Ground(float height)
        {
            foreach (KeyValuePair<Speck, ParticleSystem> s in _systems)
            {
                ParticleSystem.CollisionModule c = s.Value.collision;
                if (c.enabled && c.planeCount > 0) c.GetPlane(0).position = new Vector3(0, height + 0.02f, 0);
            }
        }

        private float Between(float a, float b) => a + (float)_random.NextDouble() * (b - a);

        /// <summary>Throws some particles from a point.</summary>
        /// <param name="along">The way they fly, with its speed.</param>
        /// <param name="spread">How far they stray from it, in metres a second.</param>
        public void Throw(Speck kind, Vector3 from, Vector3 along, float spread, int count, float size, float life, float around = 0.05f)
        {
            if (!_systems.TryGetValue(kind, out ParticleSystem? s)) return;
            for (int i = 0; i < count; i++)
            {
                Vector3 stray = Random.insideUnitSphere;
                var p = new ParticleSystem.EmitParams
                {
                    position = from + Random.insideUnitSphere * around,
                    velocity = along * Between(0.45f, 1.15f) + stray * spread,
                    startSize = size * Between(0.6f, 1.35f), startLifetime = life * Between(0.7f, 1.25f),
                    rotation = kind == Speck.Flame ? 0 : Between(0, 360),
                };
                s.Emit(p, 1);
            }
        }
    }
}

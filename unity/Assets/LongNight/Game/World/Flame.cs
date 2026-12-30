#nullable enable
using UnityEngine;

namespace LongNight.World
{
    /// <summary>An open fire of a given height in metres. Braziers use it, and so can camp fires and torches.</summary>
    public static class Flame
    {
        public static ParticleSystem Light(Transform parent, Vector3 localPosition, float height, Material material)
        {
            var o = new GameObject("Flame") { hideFlags = HideFlags.DontSave };
            o.transform.SetParent(parent, false);
            o.transform.localPosition = localPosition;
            o.transform.rotation = Quaternion.Euler(-90, 0, 0);
            ParticleSystem system = o.AddComponent<ParticleSystem>();
            ParticleSystem.MainModule main = system.main;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.35f, 0.7f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(height * 1.1f, height * 1.9f);
            main.startSize = new ParticleSystem.MinMaxCurve(height * 0.32f, height * 0.6f);
            main.startRotation = new ParticleSystem.MinMaxCurve(-0.4f, 0.4f);
            main.maxParticles = 48;
            ParticleSystem.EmissionModule emission = system.emission;
            emission.rateOverTime = 34;
            ParticleSystem.ShapeModule shape = system.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 7;
            shape.radius = height * 0.2f;
            ParticleSystem.SizeOverLifetimeModule size = system.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1, new AnimationCurve(new Keyframe(0, 0.55f), new Keyframe(0.25f, 1), new Keyframe(1, 0)));
            ParticleSystemRenderer renderer = o.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            system.Play();
            return system;
        }
    }
}

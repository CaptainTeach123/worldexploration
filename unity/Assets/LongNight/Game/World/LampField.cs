#nullable enable
using System;
using LongNight.Day;
using UnityEngine;
using UnityEngine.Rendering.HighDefinition;

namespace LongNight.World
{
    /// <summary>
    /// Lights lamps, candles and torches. There are more than two hundred in the world, but only those near the player
    /// get a real light, and only the nearest of them throw shadows. Both fade in and out by distance.
    /// Lamps stand still, and so does the town. What they light of it is drawn into a cached shadow map once, when a lamp
    /// comes near. In each frame HDRP copies that and adds only what moves: people, beasts and the portcullis.
    /// </summary>
    internal sealed class LampField
    {
        private const int Lights = 28;
        private const float Reach = 42, Fade = 9;
        /// <summary>From the candela of the browser game to those of the exposures in World/day.json.</summary>
        private const float Brightness = 3.3f;

        private readonly WorldLibrary _library;
        private readonly HDAdditionalLightData[] _pool = new HDAdditionalLightData[Lights];
        private readonly Light[] _lights = new Light[Lights];
        private readonly int[] _holds = new int[Lights], _near;
        private readonly float[] _distance;
        private readonly float[] _shade = new float[Lights];
        /// <summary>How far each lamp has caught, from 0 to 1, and what the server said: 1 burns, 0 is dark, -1 nothing yet.</summary>
        private readonly float[] _burning;
        private readonly sbyte[] _told;
        private bool _first = true;

        public LampField(WorldLibrary library, Transform parent)
        {
            _library = library;
            _near = new int[library.lamps.Length];
            _distance = new float[library.lamps.Length];
            _burning = new float[library.lamps.Length];
            _told = new sbyte[library.lamps.Length];
            for (int i = 0; i < _near.Length; i++) { _near[i] = i; _told[i] = -1; }
            for (int i = 0; i < Lights; i++)
            {
                var o = new GameObject("Lamp");
                o.transform.SetParent(parent, false);
                HDAdditionalLightData light = o.AddHDLight(LightType.Point);
                light.shapeRadius = 0.04f;
                light.volumetricDimmer = 0.5f;
                light.shadowNearPlane = 0.25f;
                light.SetShadowResolutionOverride(false);
                light.SetShadowResolutionLevel(1);
                light.slopeBias = 0.6f;
                light.shadowUpdateMode = ShadowUpdateMode.OnDemand;
                light.alwaysDrawDynamicShadows = true;
                light.SetLightLayer(UnityEngine.Rendering.HighDefinition.RenderingLayerMask.LightLayerDefault, UnityEngine.Rendering.HighDefinition.RenderingLayerMask.LightLayerDefault);
                o.SetActive(false);
                _pool[i] = light;
                _lights[i] = o.GetComponent<Light>();
                _holds[i] = -1;
            }
        }

        /// <summary>The lamplighter has been at a lamp. Lamps that nobody tells of keep the hours of World/day.json, one after another.</summary>
        public void Tell(Vector3 at, bool burns)
        {
            for (int i = 0; i < _told.Length; i++)
            {
                Vector3 to = _library.lamps[i].position - at;
                if (!_library.lamps[i].always && to.x * to.x + to.z * to.z < 1.5f) _told[i] = (sbyte)(burns ? 1 : 0);
            }
        }

        public void Update(Vector3 focus, DayCurve curve, double cycle, float wind, float time, float dt)
        {
            for (int i = 0; i < _burning.Length; i++)
            {
                float on = _library.lamps[i].always ? 1 : _told[i] >= 0 ? _told[i] : curve.Lamp(cycle, Mathf.Repeat(i * 0.618034f, 1));
                _burning[i] = _first ? on : Mathf.MoveTowards(_burning[i], on, dt * 0.9f);
            }
            _first = false;
            for (int i = 0; i < _distance.Length; i++)
            {
                Vector3 to = _library.lamps[i].position - focus;
                _distance[i] = to.magnitude + (_burning[i] < 0.02f ? 1000 : 0);
            }
            Nearest();

            // A lamp that stays among the nearest keeps its light, so that no light ever jumps to another place.
            for (int slot = 0; slot < Lights; slot++) if (_holds[slot] >= 0 && !Among(_holds[slot])) Release(slot);
            for (int n = 0; n < Mathf.Min(Lights, _near.Length); n++)
            {
                int lamp = _near[n];
                if (_distance[lamp] > Reach) break;
                int slot = Array.IndexOf(_holds, lamp);
                if (slot < 0) { slot = Array.IndexOf(_holds, -1); if (slot < 0) break; Take(slot, lamp); }
                Burn(slot, lamp, n, wind, time);
            }
        }

        /// <summary>Another quality level brings a new, empty cache. Every lamp takes its light and its shadow anew.</summary>
        public void Again() { for (int slot = 0; slot < Lights; slot++) if (_holds[slot] >= 0) Release(slot); }

        private bool Among(int lamp)
        {
            if (_distance[lamp] > Reach) return false;
            for (int n = 0; n < Mathf.Min(Lights, _near.Length); n++) if (_near[n] == lamp) return true;
            return false;
        }

        private void Take(int slot, int lamp)
        {
            Lamp l = _library.lamps[lamp];
            HDAdditionalLightData light = _pool[slot];
            light.transform.position = l.position;
            _lights[slot].color = l.color;
            _lights[slot].range = l.radius * 1.15f;
            _holds[slot] = lamp;
            light.gameObject.SetActive(true);
        }

        private void Release(int slot)
        {
            if (_lights[slot].shadows != LightShadows.None) Darken(slot);
            _pool[slot].gameObject.SetActive(false);
            _holds[slot] = -1;
        }

        private void Burn(int slot, int lamp, int rank, float wind, float time)
        {
            Lamp l = _library.lamps[lamp];
            // Slow breathing, a quick shiver, and now and then a gust that almost takes the flame.
            float seed = lamp * 12.7f, breath = Mathf.PerlinNoise(time * 1.7f, seed), shiver = Mathf.PerlinNoise(time * 9, seed + 5), gust = Mathf.InverseLerp(0.72f, 0.95f, Mathf.PerlinNoise(time * 0.45f, seed + 9)) * wind;
            float flame = 1 - l.flicker * (0.7f * (1 - breath) + 0.6f * (1 - shiver) + 0.9f * gust);
            float near = Mathf.Clamp01((Reach - _distance[lamp]) / Fade), on = _burning[lamp];
            _lights[slot].intensity = l.intensity * Brightness * flame * near * on;
            Shade(slot, rank);
        }

        /// <summary>
        /// A shadow deepens and pales over half a second, since one that comes at once would be seen to. A lamp that has
        /// one keeps it until two others are nearer.
        /// </summary>
        private void Shade(int slot, int rank)
        {
            int most = NightQuality.LampsWithShadows;
            bool has = _lights[slot].shadows != LightShadows.None, wanted = rank < most - 2 || (has && rank < most);
            if (!has && !wanted) return;
            if (!has)
            {
                _pool[slot].EnableShadows(true);
                // Takes a place in the cache and draws what stands still, one time.
                _pool[slot].RequestShadowMapRendering();
                _shade[slot] = 0;
                _pool[slot].SetShadowDimmer(0, 0);
            }
            float to = wanted ? 1 : 0, now = Mathf.MoveTowards(_shade[slot], to, Time.deltaTime * 2);
            if (now <= 0 && !wanted) { Darken(slot); return; }
            if (now == _shade[slot] && has) return;
            _shade[slot] = now;
            _pool[slot].SetShadowDimmer(now, now);
        }

        /// <summary>Gives the place in the cache back at once. Switching the shadow off alone would keep it.</summary>
        private void Darken(int slot)
        {
            // One that has no place must not be asked: HDRP would then clear the places of others.
            if (HDCachedShadowManager.instance.LightHasBeenPlacedInAtlas(_pool[slot])) HDCachedShadowManager.instance.ForceEvictLight(_pool[slot]);
            _pool[slot].EnableShadows(false);
            _shade[slot] = 0;
        }

        /// <summary>Insertion sort. The order hardly changes between two frames, so this costs almost nothing.</summary>
        private void Nearest()
        {
            for (int i = 1; i < _near.Length; i++)
            {
                int lamp = _near[i], j = i - 1;
                while (j >= 0 && _distance[_near[j]] > _distance[lamp]) { _near[j + 1] = _near[j]; j--; }
                _near[j + 1] = lamp;
            }
        }
    }
}

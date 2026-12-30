#nullable enable
using System;
using LongNight.Day;
using LongNight.Rules;
using LongNight.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

namespace LongNight.Editor.Project
{
    /// <summary>
    /// The scene of the world holds buildings and props, and everything else is made when the game starts. Before that it
    /// would be dark, without ground, and look broken. So while nothing runs, a plain ground, one light and a camera stand in,
    /// and a line in the window says so. None of it is ever saved, and none of it is there when the game begins.
    /// </summary>
    [InitializeOnLoad]
    internal static class ScenePreview
    {
        private const string Name = "Only until you press Play";
        /// <summary>Late afternoon, when the light is long and warm and everything can still be seen.</summary>
        private const double Hour = 0.455;
        private const int Cells = 160;
        private const float Half = 150;

        private static GameObject? s_root;
        private static double s_next;
        private static bool s_failed;

        static ScenePreview()
        {
            EditorApplication.update += Watch;
            EditorApplication.playModeStateChanged += change => { if (change == PlayModeStateChange.ExitingEditMode) Clear(); };
            SceneView.duringSceneGui += Explain;
        }

        private static void Watch()
        {
            if (Application.isBatchMode || EditorApplication.timeSinceStartup < s_next) return;
            s_next = EditorApplication.timeSinceStartup + 1;
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating || BuildPipeline.isBuildingPlayer) return;
            // After scripts were compiled again the old one is still there, but nobody remembers it.
            if (s_root == null) s_root = GameObject.Find(Name);
            NightWorld world = UnityEngine.Object.FindFirstObjectByType<NightWorld>();
            bool wanted = world != null && world.Library != null && GraphicsSettings.currentRenderPipeline is HDRenderPipelineAsset;
            if (!wanted) { if (s_root != null) Clear(); return; }
            if (s_root != null || s_failed) return;
            try { Make(world!.Library!); }
            catch (Exception e)
            {
                // It is only for show, so it gives up for good and stays out of the way.
                s_failed = true;
                Clear();
                Debug.Log($"[Long Night] The scene cannot be shown before Play ({e.Message}). The game is not affected.");
            }
        }

        private static void Clear()
        {
            if (s_root == null) s_root = GameObject.Find(Name);
            if (s_root == null) return;
            foreach (Volume v in s_root.GetComponentsInChildren<Volume>()) if (v.sharedProfile != null) UnityEngine.Object.DestroyImmediate(v.sharedProfile);
            foreach (MeshFilter f in s_root.GetComponentsInChildren<MeshFilter>()) if (f.sharedMesh != null) UnityEngine.Object.DestroyImmediate(f.sharedMesh);
            foreach (MeshRenderer r in s_root.GetComponentsInChildren<MeshRenderer>())
            {
                if (r.sharedMaterial == null) continue;
                UnityEngine.Object.DestroyImmediate(r.sharedMaterial.GetTexture("_BaseColorMap"));
                UnityEngine.Object.DestroyImmediate(r.sharedMaterial);
            }
            UnityEngine.Object.DestroyImmediate(s_root);
            s_root = null;
        }

        private static void Make(WorldLibrary library)
        {
            DayCycle day = DayCycle.Default;
            var curve = new DayCurve(JsonUtility.FromJson<DayFile>(library.day.text), new DayPhases(0, day.Dawn / day.Length, day.Daylight / day.Length, (day.Daylight + day.Twilight) / day.Length));
            curve.Sample(Hour, out DayLook look);

            s_root = new GameObject(Name) { hideFlags = HideFlags.DontSave };
            Weather(library);
            Light(look);
            Air(look);
            Ground(library);
            Eye(library.cityCentre);
            SceneView view = SceneView.lastActiveSceneView;
            if (view != null) { view.sceneLighting = true; view.LookAt(library.cityCentre + Vector3.up * 3, Quaternion.Euler(32, -45, 0), 34, false, true); }
            EditorApplication.QueuePlayerLoopUpdate();
            SceneView.RepaintAll();
        }

        /// <summary>
        /// What the shaders are told by the game while it runs (NightWorld). Without it they divide by nothing where the snow
        /// begins, and half of the city would lie white.
        /// </summary>
        private static void Weather(WorldLibrary library)
        {
            Shader.SetGlobalTexture("_LN_Noise", library.noise);
            Shader.SetGlobalVector("_LN_Snow", new Vector4(library.abbeyCentre.z + 760, library.abbeyCentre.z + 140, 0, 0));
            Shader.SetGlobalVector("_LN_Weather", new Vector4(0.42f, 0, 0, 0.3f));
            Shader.SetGlobalVector("_LN_Light", new Vector4(0, 1, 0, 0));
            // Nothing is cut open for a player who is not there yet, also after a game has just ended.
            Shader.SetGlobalVector("_LN_CutCamera", Vector4.zero);
            Shader.SetGlobalVector("_LN_Roof", Vector4.zero);
        }

        private static GameObject Child(string name)
        {
            var o = new GameObject(name) { hideFlags = HideFlags.DontSave };
            o.transform.SetParent(s_root!.transform, false);
            return o;
        }

        private static Color Colour(Rgb c) => new Color(c.r, c.g, c.b);

        private static void Light(in DayLook look)
        {
            GameObject o = Child("Sun");
            HDAdditionalLightData light = o.AddHDLight(LightType.Directional);
            light.interactsWithSky = false;
            light.EnableShadows(true);
            Light sun = o.GetComponent<Light>();
            sun.color = Colour(look.sunColor);
            sun.intensity = look.sunLux * Mathf.Max(0.3f, look.sun.share);
            float a = look.sun.azimuth * Mathf.Deg2Rad, e = Mathf.Max(18, look.sun.height) * Mathf.Deg2Rad;
            o.transform.rotation = Quaternion.LookRotation(new Vector3(Mathf.Sin(a) * Mathf.Cos(e), -Mathf.Sin(e), Mathf.Cos(a) * Mathf.Cos(e)));
        }

        private static void Air(in DayLook look)
        {
            VolumeProfile profile = ScriptableObject.CreateInstance<VolumeProfile>();
            profile.hideFlags = HideFlags.DontSave;
            Volume volume = Child("Air").AddComponent<Volume>();
            volume.isGlobal = true; volume.priority = 10; volume.sharedProfile = profile;
            VisualEnvironment around = profile.Add<VisualEnvironment>();
            around.skyType.Override((int)SkyType.Gradient);
            around.skyAmbientMode.Override(SkyAmbientMode.Dynamic);
            GradientSky sky = profile.Add<GradientSky>();
            sky.top.Override(Colour(look.skyTop)); sky.middle.Override(Atmosphere.Horizon(look)); sky.bottom.Override(Atmosphere.Earth(look));
            sky.gradientDiffusion.Override(1.4f);
            sky.skyIntensityMode.Override(SkyIntensityMode.Multiplier);
            sky.multiplier.Override(look.skyNits);
            Exposure exposure = profile.Add<Exposure>();
            exposure.mode.Override(ExposureMode.Fixed);
            exposure.fixedExposure.Override(look.ev - Atmosphere.Opened);
            profile.Add<MotionBlur>().intensity.Override(0);
        }

        /// <summary>The land of the city as one coarse sheet, coloured by what it is made of.</summary>
        private static void Ground(WorldLibrary library)
        {
            var land = new LandSampler(library);
            Vector3 centre = library.cityCentre;
            int across = Cells + 1;
            var points = new Vector3[across * across];
            var uvs = new Vector2[points.Length];
            var pixels = new Color[across * across];
            for (int j = 0; j < across; j++)
                for (int i = 0; i < across; i++)
                {
                    float x = centre.x - Half + 2 * Half * i / Cells, z = centre.z - Half + 2 * Half * j / Cells;
                    int n = j * across + i;
                    points[n] = new Vector3(x, land.Height(x, z), z);
                    uvs[n] = new Vector2((i + 0.5f) / across, (j + 0.5f) / across);
                    Color32 w = land.Weights(x, z);
                    Color c = new Color(0.17f, 0.18f, 0.1f);
                    c = Color.Lerp(c, new Color(0.17f, 0.13f, 0.09f), w.g / 255f); c = Color.Lerp(c, new Color(0.15f, 0.12f, 0.09f), w.r / 255f); c = Color.Lerp(c, new Color(0.23f, 0.22f, 0.21f), w.b / 255f);
                    pixels[n] = c;
                }
            var triangles = new int[Cells * Cells * 6];
            for (int j = 0, t = 0; j < Cells; j++)
                for (int i = 0; i < Cells; i++)
                {
                    int n = j * across + i;
                    triangles[t++] = n; triangles[t++] = n + across; triangles[t++] = n + 1; triangles[t++] = n + 1; triangles[t++] = n + across; triangles[t++] = n + across + 1;
                }
            var mesh = new Mesh { name = Name, hideFlags = HideFlags.DontSave, indexFormat = IndexFormat.UInt32, vertices = points, uv = uvs, triangles = triangles };
            mesh.RecalculateNormals(); mesh.RecalculateTangents(); mesh.RecalculateBounds();
            var picture = new Texture2D(across, across, TextureFormat.RGBA32, true) { hideFlags = HideFlags.DontSave, wrapMode = TextureWrapMode.Clamp };
            picture.SetPixels(pixels); picture.Apply();
            Shader lit = Shader.Find("HDRP/Lit");
            if (lit == null) throw new InvalidOperationException("the shader HDRP/Lit was not found");
            var material = new Material(lit) { hideFlags = HideFlags.DontSave };
            material.SetTexture("_BaseColorMap", picture);
            material.SetFloat("_Smoothness", 0.25f);
            HDMaterial.ValidateMaterial(material);
            GameObject o = Child("Ground");
            o.AddComponent<MeshFilter>().sharedMesh = mesh;
            o.AddComponent<MeshRenderer>().sharedMaterial = material;
        }

        /// <summary>For the Game window, which would otherwise complain that there is no camera.</summary>
        private static void Eye(Vector3 centre)
        {
            GameObject o = Child("Camera");
            Camera camera = o.AddComponent<Camera>();
            camera.fieldOfView = 26; camera.nearClipPlane = 1; camera.farClipPlane = 600;
            o.AddComponent<HDAdditionalCameraData>();
            Quaternion turn = Quaternion.Euler(42, -45, 0);
            o.transform.SetPositionAndRotation(centre + Vector3.up - turn * Vector3.forward * 46, turn);
        }

        private static void Explain(SceneView view)
        {
            if (s_root == null || EditorApplication.isPlayingOrWillChangePlaymode) return;
            Handles.BeginGUI();
            const string words = "Gravehaven at rest. This light and this bare ground only stand in. Press Play, and the land, the weather, the light and the people come.";
            GUIStyle style = EditorStyles.helpBox;
            float width = Mathf.Min(560, view.position.width - 24);
            GUI.Label(new Rect(12, 8, width, style.CalcHeight(new GUIContent(words), width) + 6), words, style);
            Handles.EndGUI();
        }
    }
}

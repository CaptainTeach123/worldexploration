#nullable enable
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using LongNight.Editor.Build;
using LongNight.Editor.World.Files;
using LongNight.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.HighDefinition;
using UnityEngine.SceneManagement;

namespace LongNight.Editor.World
{
    /// <summary>
    /// Builds Built/Scenes/World.unity: every building, prop and stain, the river and the gate. The scene can be loaded
    /// alone or on top of another. It holds no camera.
    /// </summary>
    public static class SceneStep
    {
        private const float Block = 128;

        [BuildStep(700, "Scene of the world", Version = 8)]
        public static IEnumerator Run()
        {
            WorldFile world = JsonFile.Read<WorldFile>(Paths.World + "world.json");
            Dictionary<string, CatalogMesh> meshes = JsonFile.Read<Catalog>(Paths.Catalog).meshes.ToDictionary(m => m.name);
            PlacedObject[] placements = JsonFile.Read<PlacementFile>(Paths.World + "placements.json").placements;
            WorldLibrary library = AssetDatabase.LoadAssetAtPath<WorldLibrary>(Paths.Library);
            if (library == null) throw new InvalidOperationException($"{Paths.Library} is missing. Run Long Night > Build Everything again.");

            Paths.Make(Built("Scenes"));
            // Made beside whatever is open, so that nobody loses a scene. Unity refuses that next to an untitled scene,
            // which is what a project opens with. Then the new scene takes its place.
            bool alone = Enumerable.Range(0, SceneManager.sceneCount).Any(i => SceneManager.GetSceneAt(i).path.Length == 0);
            // The world itself may be what is open. It gives way to the new one when that is ready, because Unity writes no
            // scene over an open one, and the new one stays open in its place.
            Scene before = SceneManager.GetSceneByPath(Paths.Scene);
            bool replaces = false;
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, alone ? NewSceneMode.Single : NewSceneMode.Additive);
            try
            {
                var root = new GameObject("World");
                SceneManager.MoveGameObjectToScene(root, scene);
                var folders = new Dictionary<Vector2Int, Transform>();
                Transform Folder(Vector3 p)
                {
                    var key = new Vector2Int(Mathf.FloorToInt(p.x / Block), Mathf.FloorToInt(p.z / Block));
                    if (folders.TryGetValue(key, out Transform? t)) return t;
                    t = Child(root.transform, $"Block {key.x} {key.y}");
                    return folders[key] = t;
                }

                for (int i = 0; i < placements.Length; i++)
                {
                    PlacedObject p = placements[i];
                    GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabStep.Path(meshes[p.mesh]));
                    if (prefab == null) throw new InvalidOperationException($"The prefab of {p.mesh} is missing. Run Long Night > Build Everything again.");
                    Vector3 at = Vector(p.position);
                    var o = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
                    o.name = p.label ?? p.mesh;
                    o.transform.SetParent(Folder(at), false);
                    o.transform.SetPositionAndRotation(at, (p.lean == null ? Quaternion.identity : Quaternion.FromToRotation(Vector3.up, new Vector3(p.lean[0], 1, p.lean[1]))) * Quaternion.Euler(0, p.yaw, 0));
                    o.transform.localScale = Vector3.one * p.scale;
                    if (i % 40 == 0) yield return 0.6f * i / placements.Length;
                }

                PlacedMark[] marks = JsonFile.Read<MarkFile>(Paths.World + "marks.json").marks;
                var wet = new HashSet<int>(JsonFile.Read<MaterialFile>(Paths.MaterialFile).marks!.wet);
                for (int i = 0; i < marks.Length; i++)
                {
                    Stain(marks[i], library, wet.Contains(marks[i].picture), Folder(Vector(marks[i].position)));
                    if (i % 100 == 0) yield return 0.6f + 0.3f * i / marks.Length;
                }

                foreach (PlacedFlame flame in JsonFile.Read<LightFile>(Paths.World + "lights.json").flames)
                {
                    Vector3 at = Vector(flame.position);
                    BrazierFire fire = Child(Folder(at), "Fire").gameObject.AddComponent<BrazierFire>();
                    fire.transform.position = at;
                    fire.height = flame.size;
                    fire.material = library.flameMaterial;
                }

                River(world.river, root.transform);
                Transform gate = Gate(world.gate, meshes, root.transform, scene);
                root.AddComponent<NightWorld>().Assign(library, gate);
                DetailStep.AddTo(root);

                replaces = before.IsValid() && before.isLoaded && EditorSceneManager.CloseScene(before, true);
                if (!EditorSceneManager.SaveScene(scene, Paths.Scene)) throw new InvalidOperationException($"{Paths.Scene} could not be written.");
            }
            finally { if (!alone && !replaces) EditorSceneManager.CloseScene(scene, true); }
            AddToBuild();
        }

        private static string Built(string folder) => Paths.Built + folder;

        private static Transform Child(Transform parent, string name)
        {
            var o = new GameObject(name);
            o.transform.SetParent(parent, false);
            return o.transform;
        }

        private static void Stain(PlacedMark m, WorldLibrary library, bool wet, Transform parent)
        {
            Transform t = Child(parent, "Stain");
            // A projector looks along its own z, which here is down.
            t.SetPositionAndRotation(Vector(m.position), Quaternion.Euler(90, m.yaw, 0));
            DecalProjector d = t.gameObject.AddComponent<DecalProjector>();
            int across = library.marksAcross;
            d.material = wet ? library.wetMarkMaterial : library.markMaterial;
            d.pivot = Vector3.zero;
            d.size = new Vector3(m.size[0], m.size[1], 1.1f);
            d.uvScale = Vector2.one / across;
            d.uvBias = new Vector2(m.picture % across, across - 1 - m.picture / across) / across;
            d.drawDistance = 80;
            d.startAngleFade = 50;
            d.endAngleFade = 80;
        }

        private static Transform Gate(GateEntry gate, Dictionary<string, CatalogMesh> meshes, Transform root, Scene scene)
        {
            Transform frame = Child(root, "Gate");
            frame.SetPositionAndRotation(Vector(gate.position), Quaternion.Euler(0, gate.yaw, 0));
            var iron = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(PrefabStep.Path(meshes[gate.mesh])), scene);
            iron.name = "Portcullis";
            iron.transform.SetParent(frame, false);
            foreach (MeshRenderer r in iron.GetComponentsInChildren<MeshRenderer>()) r.motionVectorGenerationMode = MotionVectorGenerationMode.Object;
            return iron.transform;
        }

        /// <summary>A strip along the middle of the river. UVs are in metres: across, and along with the water.</summary>
        private static void River(RiverEntry river, Transform root)
        {
            const string path = Paths.Built + "River.asset";
            int n = river.points.Length;
            var vertices = new Vector3[n * 2];
            var uv = new Vector2[n * 2];
            var normals = new Vector3[n * 2];
            var tangents = new Vector4[n * 2];
            var triangles = new List<int>();
            float along = 0;
            for (int i = 0; i < n; i++)
            {
                var p = new Vector3(river.points[i][0], river.y, river.points[i][1]);
                int a = Mathf.Max(0, i - 1), b = Mathf.Min(n - 1, i + 1);
                Vector3 way = new Vector3(river.points[b][0] - river.points[a][0], 0, river.points[b][1] - river.points[a][1]).normalized, side = new Vector3(way.z, 0, -way.x);
                if (i > 0) along += Vector2.Distance(new Vector2(river.points[i - 1][0], river.points[i - 1][1]), new Vector2(p.x, p.z));
                for (int s = 0; s < 2; s++)
                {
                    float across = (s * 2 - 1) * river.width / 2;
                    vertices[i * 2 + s] = p + side * across;
                    uv[i * 2 + s] = new Vector2(across, along);
                    normals[i * 2 + s] = Vector3.up;
                    // Up crossed with the tangent points against the water, so the sign turns it round.
                    tangents[i * 2 + s] = new Vector4(side.x, side.y, side.z, Vector3.Dot(Vector3.Cross(Vector3.up, side), way) < 0 ? -1 : 1);
                }
                if (i > 0) { int k = i * 2; triangles.AddRange(new[] { k - 2, k, k - 1, k - 1, k, k + 1 }); }
            }
            Mesh mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            bool isNew = mesh == null;
            if (isNew) mesh = new Mesh { name = "River" }; else mesh!.Clear();
            mesh.vertices = vertices; mesh.uv = uv; mesh.normals = normals; mesh.tangents = tangents;
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds();
            if (isNew) AssetDatabase.CreateAsset(mesh, path); else EditorUtility.SetDirty(mesh);

            Transform t = Child(root, "River");
            t.gameObject.layer = LayerMask.NameToLayer("Water");
            t.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            MeshRenderer r = t.gameObject.AddComponent<MeshRenderer>();
            r.sharedMaterial = MaterialStep.Load("river");
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        private static void AddToBuild()
        {
            List<EditorBuildSettingsScene> scenes = EditorBuildSettings.scenes.Where(s => s.path != Paths.Scene && File.Exists(s.path)).ToList();
            scenes.Add(new EditorBuildSettingsScene(Paths.Scene, true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }

        private static Vector3 Vector(float[] v) => new Vector3(v[0], v[1], v[2]);
    }
}

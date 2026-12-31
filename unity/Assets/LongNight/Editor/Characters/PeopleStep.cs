#nullable enable
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using LongNight.Characters;
using LongNight.Editor.Build;
using LongNight.Motion;
using LongNight.Rules;
using UnityEditor;
using UnityEngine;

namespace LongNight.Editor.Characters
{
    /// <summary>Checks the imported models against the motion data, and makes prefabs, avatars and the library that the game loads.</summary>
    public static class PeopleStep
    {
        [BuildStep(320, "Characters: people and beasts", Version = 8, Optional = true)]
        public static IEnumerator Run()
        {
            foreach (string folder in new[] { CharacterPaths.Prefabs, CharacterPaths.Avatars, Path.GetDirectoryName(CharacterPaths.Library)!.Replace('\\', '/') }) CharacterPaths.Make(folder);
            var rigs = CharacterPaths.Need<TextAsset>(CharacterPaths.Rigs); var motion = CharacterPaths.Need<TextAsset>(CharacterPaths.Motion); Dictionary<string, Skeleton> skeletons = Skeleton.ReadAll(rigs.text); ClipSet[] clips = ClipSet.ReadAll(motion.bytes);
            JsonValue avatars = JsonValue.Parse(CharacterPaths.Need<TextAsset>(CharacterPaths.AvatarFile).text) ?? throw new InvalidDataException($"{CharacterPaths.AvatarFile} is not valid. Run tools/unity/characters.py again.");
            var library = ScriptableObject.CreateInstance<CharacterLibrary>(); library.rigs = rigs; library.motion = motion; int layer = LayerMask.NameToLayer("Characters"); library.layer = layer < 0 ? 0 : layer; int done = 0; var failed = new List<string>();
            foreach (KeyValuePair<string, Skeleton> k in skeletons)
            {
                // One bad file must not leave everybody else as a capsule.
                try { library.models.Add(Build(k.Key, k.Value, clips, library.layer, avatars)); }
                catch (Exception e) when (e is IOException || e is InvalidDataException || e is ArgumentException) { failed.Add(k.Key); Debug.LogError($"[Long Night] {k.Key}: {e.Message}"); }
                yield return (float)++done / (skeletons.Count + 1);
            }
            foreach (string name in GearStep.All()) library.gear.Add(new CharacterLibrary.Gear { name = name, mesh = CharacterPaths.Need<Mesh>(CharacterPaths.Meshes + name + ".asset"), materials = Array.ConvertAll(GearStep.Materials(name), m => CharacterMaterials.Of(CharacterMaterials.IsBody(m) ? m : "gear_" + m)) });
            library.name = "CharacterLibrary"; CharacterPaths.Keep(library, CharacterPaths.Library); AssetDatabase.SaveAssets();
            if (failed.Count > 0) throw new InvalidDataException($"no model for {string.Join(", ", failed)}. The errors above say why. Somebody else stands in for them");
        }

        private static CharacterLibrary.Model Build(string kind, Skeleton rig, ClipSet[] clips, int layer, JsonValue avatars)
        {
            string path = CharacterPaths.Models + kind + ".fbx"; var source = CharacterPaths.Need<GameObject>(path); var body = (GameObject)PrefabUtility.InstantiatePrefab(source);
            try
            {
                body.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity); string? problem = Differs(body, rig);
                if (problem != null)
                {
                    // Most likely the file was imported before the rules for it were compiled.
                    UnityEngine.Object.DestroyImmediate(body); AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate); body = (GameObject)PrefabUtility.InstantiatePrefab(CharacterPaths.Need<GameObject>(path)); problem = Differs(body, rig);
                    if (problem != null) throw new InvalidDataException($"{path} does not fit rigs.json: {problem}. Check the import settings of the model: scale factor 1, Convert Units on, Bake Axis Conversion off.");
                }
                foreach (Transform t in body.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = layer;
                foreach (Animator a in body.GetComponentsInChildren<Animator>(true)) UnityEngine.Object.DestroyImmediate(a);
                Material skin = CharacterMaterials.Of(kind == "hound" ? "hound" : kind); var skins = body.GetComponentsInChildren<SkinnedMeshRenderer>(true); if (skins.Length == 0) throw new InvalidDataException($"{path} was imported without its skin. Choose Reimport on the file.");
                foreach (SkinnedMeshRenderer r in skins)
                {
                    int parts = r.sharedMesh.subMeshCount; var all = new Material[parts]; for (int i = 0; i < parts; i++) all[i] = i == 0 ? skin : CharacterMaterials.Of("hound_eyes"); r.sharedMaterials = all;
                    // Large enough for every pose, so that nobody vanishes at the edge of the picture and nothing has to be measured while playing.
                    r.updateWhenOffscreen = false; r.quality = SkinQuality.Bone4; r.skinnedMotionVectors = true; r.motionVectorGenerationMode = MotionVectorGenerationMode.Object; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On; r.allowOcclusionWhenDynamic = false;
                    Transform frame = r.rootBone != null ? r.rootBone : r.transform; float size = rig.Height * 2.6f; Vector3 scale = frame.lossyScale; r.localBounds = new Bounds(frame.InverseTransformPoint(new Vector3(0, rig.Height * 0.5f, 0)), new Vector3(size / Mathf.Max(1e-4f, Mathf.Abs(scale.x)), size / Mathf.Max(1e-4f, Mathf.Abs(scale.y)), size / Mathf.Max(1e-4f, Mathf.Abs(scale.z))));
                }
                Levels(body, skins, rig.Height);
                Figures.Make(kind, 1, new Dictionary<string, Skeleton> { [kind] = rig }, clips);
                MakeAvatar(kind, body, avatars["characters"]?[kind], avatars["human"]);
                GameObject prefab = PrefabUtility.SaveAsPrefabAsset(body, CharacterPaths.Prefabs + kind + ".prefab", out bool saved); if (!saved) throw new IOException($"{CharacterPaths.Prefabs}{kind}.prefab could not be written. Check that the project folder may be written to.");
                var model = new CharacterLibrary.Model { kind = kind, prefab = prefab };
                return model;
            }
            finally { if (body != null) UnityEngine.Object.DestroyImmediate(body); }
        }

        /// <summary>
        /// A demon comes in a swarm, and its file holds coarser copies of its mesh on the same bones. They take over with the distance, faded as
        /// those of the houses are. At 1440p the first copy comes when the longest side of the body
        /// takes less than a fifth of the height of the picture, and the last never goes. A Ribling is long and low: by its height alone it would always be the coarsest.
        /// </summary>
        private static void Levels(GameObject body, SkinnedMeshRenderer[] skins, float height)
        {
            if (skins.Length < 2) return; Array.Sort(skins, (a, b) => b.sharedMesh.vertexCount.CompareTo(a.sharedMesh.vertexCount)); var levels = new LOD[skins.Length];
            for (int i = 0; i < levels.Length; i++) levels[i] = new LOD(i == levels.Length - 1 ? 0 : i == 0 ? 0.20f : 0.075f, new Renderer[] { skins[i] }) { fadeTransitionWidth = i == levels.Length - 1 ? 0 : 0.12f };
            LODGroup group = body.AddComponent<LODGroup>(); group.fadeMode = LODFadeMode.CrossFade; group.animateCrossFading = false; group.SetLODs(levels); group.localReferencePoint = new Vector3(0, height * 0.5f, 0); Vector3 box = skins[0].sharedMesh.bounds.size; group.size = Mathf.Max(height, box.x, box.y, box.z);
        }

        private static string? Differs(GameObject body, Skeleton rig)
        {
            var at = new Dictionary<string, Transform>(); foreach (Transform t in body.GetComponentsInChildren<Transform>(true)) at[t.name] = t;
            foreach (Motion.Joint j in rig.Joints)
            {
                if (!at.TryGetValue(j.Name, out Transform? t)) return $"the bone {j.Name} is missing";
                var want = new Vector3(j.Position.X, j.Position.Y, j.Position.Z); float off = Vector3.Distance(t.position, want); if (off > 0.02f * rig.Height) return $"the bone {j.Name} is at {t.position:0.00} instead of {want:0.00}";
            }
            return null;
        }

        /// <summary>
        /// A humanoid avatar for clips from elsewhere. The game does not need it, so a failure is told and nothing more.
        /// </summary>
        private static void MakeAvatar(string kind, GameObject body, JsonValue? data, JsonValue? human)
        {
            if (data?["tPose"] == null || human == null) return; GameObject copy = UnityEngine.Object.Instantiate(body);
            try
            {
                copy.name = kind; var pose = new Dictionary<string, JsonValue>(); foreach (JsonValue b in data["tPose"]!.Items) pose[b["name"]!.AsText!] = b; var bones = new List<HumanBone>(); var skeleton = new List<SkeletonBone>();
                foreach (KeyValuePair<string, JsonValue> h in human.Fields) bones.Add(new HumanBone { boneName = h.Key, humanName = h.Value.AsText, limit = new HumanLimit { useDefaultValues = true } });
                foreach (Transform t in copy.GetComponentsInChildren<Transform>(true))
                {
                    if (t.GetComponent<Renderer>() != null) continue;
                    // Bones stand level in this pose, whatever axes the import gave them.
                    if (pose.TryGetValue(t.name, out JsonValue? b)) { IReadOnlyList<JsonValue> q = b["rotation"]!.Items; t.localRotation = new Quaternion(F(q[0]), F(q[1]), F(q[2]), F(q[3])); }
                    skeleton.Add(new SkeletonBone { name = t.name, position = t.localPosition, rotation = t.localRotation, scale = t.localScale });
                }
                Avatar avatar = AvatarBuilder.BuildHumanAvatar(copy, new HumanDescription { human = bones.ToArray(), skeleton = skeleton.ToArray(), upperArmTwist = 0.5f, lowerArmTwist = 0.5f, upperLegTwist = 0.5f, lowerLegTwist = 0.5f, armStretch = 0.05f, legStretch = 0.05f, feetSpacing = 0 });
                if (!avatar.isValid || !avatar.isHuman) { Debug.LogWarning($"[Long Night] No humanoid avatar for {kind}. The game does not need one. It would only serve to play clips from elsewhere."); UnityEngine.Object.DestroyImmediate(avatar); return; }
                avatar.name = kind; CharacterPaths.Keep(avatar, CharacterPaths.Avatars + kind + ".asset");
            }
            finally { UnityEngine.Object.DestroyImmediate(copy); }
        }
        private static float F(JsonValue v) => (float)v.AsNumber!.Value;
    }
}

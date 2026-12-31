#nullable enable
using System.Collections.Generic;
using LongNight.Contracts;
using LongNight.Rules;
using LongNight.Session;
using LongNight.View;
using UnityEngine;

namespace LongNight.Play
{
    /// <summary>
    /// The hooks of the Veterans and the chains behind them. A chain is slack while the hook flies, goes taut when it has hold of
    /// somebody, and runs back on to its drum afterwards. A body with a launcher of its
    /// own has a grapnel and a chain of its own too. For a borrowed one both are turned here, plainly. The player's own is drawn from the prediction, and so at once.
    /// </summary>
    internal sealed class Chains
    {
        /// <summary>Metres of one link, and more of them than the longest chain has.</summary>
        private const float Pitch = 0.095f;
        private const int Most = 150, Round = 8, Thick = 3, PerLink = Round * Thick;
        /// <summary>Seconds in which it runs back.</summary>
        private const float Back = 0.26f;

        private readonly Dictionary<int, Chain> _chains = new Dictionary<int, Chain>();
        private readonly List<int> _over = new List<int>();
        private readonly Stage _stage;
        private readonly OverheadCamera _camera;
        private readonly InputReader _input;
        private readonly Material? _iron;
        private readonly Vector3[] _ring = new Vector3[PerLink], _out = new Vector3[PerLink];
        private static Mesh? s_grapnel, s_pieces, s_pieceOf;
        private readonly Hooks.Laid[] _laid = new Hooks.Laid[Hooks.MostPieces];

        private sealed class Chain
        {
            public GameObject Links = null!, Hook = null!;
            /// <summary>For the plain one: all links in one mesh, whose corners are laid anew in every frame.</summary>
            public Mesh? Mesh;
            public Vector3[] Points = null!, Normals = null!;
            /// <summary>For his own: a bone for each piece, so that the graphics card moves the corners.</summary>
            public Transform[]? Pieces;
            public SkinnedMeshRenderer Skin = null!;
            public int Laid;
            public Vector3 Head, From, Way = Vector3.forward;
            public int Holds, Seen;
            /// <summary>Seconds since it left the arm or bit, how taut it is, and what is left of its way back.</summary>
            public float Age, Taut, Returns, Rattle;
            public double Out, Since;
        }

        public Chains(Stage stage, OverheadCamera camera, InputReader input, PlayAssets assets)
        {
            _stage = stage; _camera = camera; _input = input; _iron = assets.Material("plain_iron") ?? assets.Material("plain_stone");
            // One link: a long ring of round wire, along +Z.
            for (int i = 0; i < Round; i++)
            {
                float a = i * Mathf.PI * 2 / Round; var mid = new Vector3(Mathf.Cos(a) * 0.019f, 0, Mathf.Sin(a) * 0.036f + Mathf.Sign(Mathf.Sin(a)) * 0.017f); var way = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                for (int k = 0; k < Thick; k++) { float b = k * Mathf.PI * 2 / Thick; Vector3 n = way * Mathf.Cos(b) + Vector3.up * Mathf.Sin(b); _ring[i * Thick + k] = mid + n * 0.0085f; _out[i * Thick + k] = n; }
            }
        }

        public void Step(ClientSession session, float dt)
        {
            SnapshotMessage s = session.Snapshot!;
            if (session.Body is Body b && b.Calling == CallingId.Veteran && s.Self.Health > 0 && _stage.Self != null)
            {
                bool isOut = b.HookOut > 0 || b.HookHolds != 0;
                Vector3 at = Space.Point(b.HookX, b.HookY, b.HookZ);
                if (_chains.TryGetValue(session.Id, out Chain? own) && b.HookHolds == 0 && isOut)
                {
                    // It flies on between two steps of the simulation.
                    if (b.HookOut != own.Out) { own.Out = b.HookOut; own.Since = 0; } else own.Since += dt;
                    at += Space.Heading(b.HookYaw) * (float)(Hooking.Speed * System.Math.Min(own.Since, Simulation.Step));
                }
                Show(session.Id, _stage.Self, isOut, at, Space.Heading(b.HookYaw), b.HookHolds, true, dt);
            }
            foreach (KeyValuePair<int, Remote> pair in session.Remotes)
            {
                EntityState e = pair.Value.State;
                if (e.Kind != EntityKind.Hook || !(e.Look is int owner) || owner == session.Id || !(_stage.Find(owner, session.Id) is Actor of)) continue;
                Show(owner, of, true, Space.Point(pair.Value.Pose), Space.Heading(pair.Value.Pose.Yaw), e.Target ?? 0, false, dt);
            }
            _over.Clear();
            foreach (KeyValuePair<int, Chain> c in _chains)
            {
                if (c.Value.Seen == Time.frameCount) continue;
                if (_stage.Find(c.Key, session.Id) is Actor of) Show(c.Key, of, false, c.Value.Head, c.Value.Way, 0, false, dt);
                if (c.Value.Returns <= 0 || c.Value.Seen != Time.frameCount) _over.Add(c.Key);
            }
            foreach (int id in _over) { End(_chains[id]); _chains.Remove(id); }
            _stage.HooksOut.Clear(); _stage.HooksTaut.Clear();
            foreach (KeyValuePair<int, Chain> c in _chains) { _stage.HooksOut.Add(c.Key); if (c.Value.Holds != 0) _stage.HooksTaut.Add(c.Key); }

            void Show(int id, Actor of, bool isOut, Vector3 at, Vector3 way, int holds, bool isOwn, float time)
            {
                if (!_chains.TryGetValue(id, out Chain? c)) { if (!isOut) return; _chains[id] = c = of.TryIron(out HookIron iron) ? Make(iron) : Make(); c.Head = of.Muzzle(0); c.Way = way; }
                c.Seen = Time.frameCount; c.Age += time; c.From = of.Muzzle(Quaternion.LookRotation(way).eulerAngles.y);
                if (isOut)
                {
                    c.Returns = Back; c.Way = way;
                    if (holds != 0 && holds != c.Holds) Bite(c, holds, at, isOwn, session);
                    if (holds != 0 && _stage.Find(holds, session.Id) is Actor held) { Vector3 to = c.From - held.Position; to.y = 0; at = held.Position + Vector3.up * Mathf.Min(1.2f, Tall(held.Kind) * 0.6f) + Vector3.ClampMagnitude(to, Wide(held.Kind) * 0.8f); }
                    c.Holds = holds; c.Head = at;
                }
                else { c.Returns -= time; c.Holds = 0; c.Head = Vector3.Lerp(c.From, c.Head, Mathf.Clamp01(c.Returns / Back)); }
                c.Taut = Mathf.MoveTowards(c.Taut, c.Holds != 0 ? 1 : 0, time * (c.Holds != 0 ? 14 : 5));
                if (c.Pieces != null) LayPieces(c, c.Pieces); else Lay(c, c.Mesh!);
                // The drum is heard for as long as it turns.
                if (c.Holds == 0 || c.Taut < 1) _stage.Sound.Loop(-4000 - id, "gear_rattle", c.From, 0.5f, isOut ? 1.7f : 1.35f);
            }
        }

        private static float Tall(EntityKind kind) => FiendNature.KindOf(kind) is FiendKind f ? (float)FiendNature.Of(f).Height : (float)Species.Of(Targets.CreatureOf(kind)).Height;
        private static float Wide(EntityKind kind) => FiendNature.KindOf(kind) is FiendKind f ? (float)FiendNature.Of(f).Radius : (float)Species.Of(Targets.CreatureOf(kind)).Radius;

        /// <summary>Iron into whatever it is made of: sparks back along the chain, and a jerk in the shoulder of whoever holds it.</summary>
        private void Bite(Chain c, int id, Vector3 at, bool isOwn, ClientSession session)
        {
            c.Age = 0;
            _stage.Specks.Throw(Speck.Spark, at, -c.Way * 3.2f + Vector3.up * 1.6f, 2.4f, 22, 0.04f, 0.5f);
            _stage.Specks.Throw(Speck.Dust, at, c.Way * 0.8f + Vector3.up * 0.3f, 0.5f, 5, 0.3f, 0.7f);
            _stage.Find(id, session.Id)?.Struck(at - c.Way, 0.7f);
            if (!isOwn) return;
            bool isGreat = _stage.Find(id, session.Id) is Actor a && Targets.IsBeast(a.Kind);
            _camera.Kick(c.Way * (isGreat ? 0.45f : -0.2f)); _camera.Shake(isGreat ? 0.4f : 0.18f); _camera.Punch(isGreat ? 0.6f : 0.25f); _input.Rumble(isGreat ? 0.9f : 0.4f, 0.7f, isGreat ? 0.35f : 0.16f);
        }

        // --- The shape of it ---

        /// <summary>Puts one link after the other along the chain, each turned by a right angle against the last.</summary>
        private void Lay(Chain c, Mesh mesh)
        {
            Vector3 line = c.Head - c.From; float length = line.magnitude;
            Vector3 way = length > 0.01f ? line / length : c.Way, side = Vector3.Cross(Vector3.up, way).normalized;
            Vector3 At(float part) { (double down, double aside) = Hooks.Hangs(part, length, c.Taut, c.Age); return c.From + line * part + Vector3.down * (float)down + side * (float)aside; }
            int links = Mathf.Clamp(Mathf.CeilToInt(length / Pitch), 1, Most);
            Vector3 at = c.From;
            for (int i = 0; i < Most; i++)
            {
                if (i >= links) { for (int k = 0; k < PerLink; k++) c.Points[i * PerLink + k] = c.Head; continue; }
                Vector3 next = At((i + 1f) / links), along = next - at, mid = (at + next) / 2;
                Quaternion turn = along.sqrMagnitude > 1e-6f ? Quaternion.LookRotation(along) * Quaternion.Euler(0, 0, i % 2 == 0 ? 35 : 125) : Quaternion.identity;
                for (int k = 0; k < PerLink; k++) { c.Points[i * PerLink + k] = mid + turn * _ring[k]; c.Normals[i * PerLink + k] = turn * _out[k]; }
                at = next;
            }
            mesh.SetVertices(c.Points); mesh.SetNormals(c.Normals); mesh.RecalculateBounds();
            Vector3 end = c.Head - At(0.97f);
            c.Hook.transform.SetPositionAndRotation(c.Head, end.sqrMagnitude > 1e-6f ? Quaternion.FromToRotation(Vector3.up, end) : Quaternion.identity);
        }

        // --- His own, of the meshes that belong to his body ---

        private void LayPieces(Chain c, Transform[] pieces)
        {
            Hooks.Laid claws = Hooks.Grapnel(Plain(c.From), Plain(c.Head), Plain(c.Way), c.Taut, c.Age);
            int count = Hooks.Lay(Plain(c.From), claws, c.Taut, c.Age, _laid);
            c.Hook.transform.SetPositionAndRotation(Scene(claws.At), Scene(claws.Turn));
            var bounds = new Bounds(c.From, Vector3.zero); bounds.Encapsulate(Scene(claws.At));
            for (int i = 0; i < count; i++) { Vector3 at = Scene(_laid[i].At); bounds.Encapsulate(at); pieces[i].SetPositionAndRotation(at, Scene(_laid[i].Turn)); }
            // Whatever is still on the drum has no size.
            for (int i = c.Laid; i < count; i++) pieces[i].localScale = Vector3.one;
            for (int i = count; i < c.Laid; i++) pieces[i].localScale = Vector3.zero;
            c.Laid = count; c.Skin.enabled = count > 0;
            // The chain itself stands at the origin of the scene and never turns, so its own space is that of the scene.
            bounds.Expand(0.4f); c.Skin.localBounds = bounds;
        }

        private static System.Numerics.Vector3 Plain(Vector3 v) => new System.Numerics.Vector3(v.x, v.y, v.z);
        private static Vector3 Scene(System.Numerics.Vector3 v) => new Vector3(v.X, v.Y, v.Z);
        private static Quaternion Scene(System.Numerics.Quaternion q) => new Quaternion(q.X, q.Y, q.Z, q.W);

        private Chain Make(in HookIron iron)
        {
            const int All = Hooks.MostPieces;
            var c = new Chain { Returns = Back, Pieces = new Transform[All], Links = new GameObject("Chain") };
            c.Links.transform.SetParent(_stage.Root, false); c.Links.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            for (int i = 0; i < All; i++) { Transform t = new GameObject("Piece").transform; t.SetParent(c.Links.transform, false); t.localScale = Vector3.zero; c.Pieces[i] = t; }
            c.Skin = c.Links.AddComponent<SkinnedMeshRenderer>();
            if (s_pieces == null || s_pieceOf != iron.piece) { s_pieceOf = iron.piece; s_pieces = Row(iron.piece, All); }
            c.Skin.sharedMesh = s_pieces; c.Skin.bones = c.Pieces; c.Skin.quality = SkinQuality.Bone1; c.Skin.sharedMaterials = iron.pieceSkin; c.Skin.renderingLayerMask = DrawLayers.People;
            c.Hook = Solid("Hook", iron.grapnel, iron.grapnelSkin);
            return c;
        }

        /// <summary>The same piece again and again, each on a bone of its own. One for all chains.</summary>
        private static Mesh Row(Mesh one, int times)
        {
            Vector3[] p = one.vertices, n = one.normals; Vector4[] t = one.tangents; Vector2[] u = one.uv; Color[] tint = one.colors; int corners = p.Length;
            var weights = new BoneWeight[corners * times]; var binds = new Matrix4x4[times];
            for (int i = 0; i < times; i++) { binds[i] = Matrix4x4.identity; for (int k = 0; k < corners; k++) weights[i * corners + k] = new BoneWeight { boneIndex0 = i, weight0 = 1 }; }
            var m = new Mesh { name = "Chain of pieces", hideFlags = HideFlags.DontSave, indexFormat = UnityEngine.Rendering.IndexFormat.UInt32, vertices = Again(p), normals = Again(n), tangents = Again(t), uv = Again(u), colors = Again(tint), subMeshCount = one.subMeshCount };
            for (int s = 0; s < one.subMeshCount; s++)
            {
                int[] part = one.GetTriangles(s), all = new int[part.Length * times];
                for (int i = 0; i < times; i++) for (int k = 0; k < part.Length; k++) all[i * part.Length + k] = part[k] + i * corners;
                m.SetTriangles(all, s);
            }
            m.boneWeights = weights; m.bindposes = binds;
            return m;

            T[] Again<T>(T[] all) { var row = new T[all.Length * times]; for (int i = 0; i < times; i++) System.Array.Copy(all, 0, row, i * all.Length, all.Length); return row; }
        }

        // --- The plain one ---

        private Chain Make()
        {
            var c = new Chain { Points = new Vector3[Most * PerLink], Normals = new Vector3[Most * PerLink], Returns = Back };
            c.Mesh = new Mesh { name = "Chain" }; c.Mesh.MarkDynamic();
            var triangles = new int[Most * PerLink * 6]; int t = 0;
            for (int l = 0; l < Most; l++)
                for (int i = 0; i < Round; i++)
                    for (int k = 0; k < Thick; k++)
                    {
                        int a = l * PerLink + i * Thick + k, b = l * PerLink + i * Thick + (k + 1) % Thick, d = l * PerLink + (i + 1) % Round * Thick + k, e = l * PerLink + (i + 1) % Round * Thick + (k + 1) % Thick;
                        triangles[t++] = a; triangles[t++] = b; triangles[t++] = d; triangles[t++] = b; triangles[t++] = e; triangles[t++] = d;
                    }
            c.Mesh.vertices = c.Points; c.Mesh.triangles = triangles;
            c.Links = Solid("Chain", c.Mesh, _iron); c.Hook = Solid("Hook", s_grapnel != null ? s_grapnel : s_grapnel = Grapnel(), _iron);
            return c;
        }

        private GameObject Solid(string name, Mesh mesh, params Material?[] skin)
        {
            var go = new GameObject(name); go.transform.SetParent(_stage.Root, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh; MeshRenderer r = go.AddComponent<MeshRenderer>(); r.sharedMaterials = skin;
            // On the layer of whoever holds it, so that no warning on the ground climbs up a chain.
            r.renderingLayerMask = DrawLayers.People;
            return go;
        }

        /// <summary>A shank and four claws. Its point looks along +Y, and the chain comes from below.</summary>
        private static Mesh Grapnel()
        {
            var points = new List<Vector3>(); var normals = new List<Vector3>(); var triangles = new List<int>();
            void Bar(Vector3[] line, float[] thick)
            {
                const int Sides = 6; int first = points.Count; Vector3 across = Vector3.right;
                for (int i = 0; i < line.Length; i++)
                {
                    Vector3 way = (line[Mathf.Min(i + 1, line.Length - 1)] - line[Mathf.Max(i - 1, 0)]).normalized; across = Vector3.ProjectOnPlane(across, way).normalized;
                    if (across.sqrMagnitude < 0.5f) across = Vector3.ProjectOnPlane(Vector3.forward, way).normalized;
                    Vector3 other = Vector3.Cross(way, across);
                    for (int k = 0; k < Sides; k++) { float a = k * Mathf.PI * 2 / Sides; Vector3 n = across * Mathf.Cos(a) + other * Mathf.Sin(a); points.Add(line[i] + n * thick[i]); normals.Add(n); }
                }
                for (int i = 0; i < line.Length - 1; i++) for (int k = 0; k < Sides; k++) { int a = first + i * Sides + k, b = first + i * Sides + (k + 1) % Sides; triangles.AddRange(new[] { a, b, a + Sides, b, b + Sides, a + Sides }); }
            }
            Bar(new[] { new Vector3(0, -0.17f, 0), new Vector3(0, -0.02f, 0), new Vector3(0, 0.02f, 0) }, new[] { 0.013f, 0.013f, 0.018f });
            for (int i = 0; i < 4; i++)
            {
                float a = i * Mathf.PI / 2 + 0.4f; var o = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                Bar(new[] { o * 0.008f, o * 0.05f + Vector3.up * 0.035f, o * 0.10f + Vector3.up * 0.01f, o * 0.122f + Vector3.down * 0.045f, o * 0.108f + Vector3.down * 0.095f }, new[] { 0.013f, 0.0145f, 0.0125f, 0.0095f, 0.001f });
            }
            var m = new Mesh { name = "Grapnel" }; m.SetVertices(points); m.SetNormals(normals); m.SetTriangles(triangles, 0); m.RecalculateBounds();
            return m;
        }

        private static void End(Chain c) { Object.Destroy(c.Links); Object.Destroy(c.Hook); if (c.Mesh != null) Object.Destroy(c.Mesh); }

        /// <summary>Everything goes at once, because somebody has died or the world is left.</summary>
        public void Clear()
        {
            foreach (KeyValuePair<int, Chain> c in _chains) End(c.Value);
            _chains.Clear(); _stage.HooksOut.Clear(); _stage.HooksTaut.Clear();
        }
    }
}

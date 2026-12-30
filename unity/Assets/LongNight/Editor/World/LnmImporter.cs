#nullable enable
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using LongNight.Editor.World.Files;
using Unity.Collections;
using UnityEditor;
using UnityEditor.AssetImporters;
using UnityEngine;
using UnityEngine.Rendering;

namespace LongNight.Editor.World
{
    /// <summary>Imports the meshes of the exporter. The reading itself is in Files/LnmFile.cs and is tested outside Unity.</summary>
    [ScriptedImporter(1, "lnm")]
    public sealed class LnmImporter : ScriptedImporter
    {
        private struct Vertex
        {
            public Vector3 position;
            public short nx, ny, nz, nw, tx, ty, tz, tw;
            public ushort r, g, b, a;
            public Vector2 uv;
        }

        private static readonly VertexAttributeDescriptor[] Layout =
        {
            new VertexAttributeDescriptor(VertexAttribute.Position, VertexAttributeFormat.Float32, 3),
            new VertexAttributeDescriptor(VertexAttribute.Normal, VertexAttributeFormat.SNorm16, 4),
            new VertexAttributeDescriptor(VertexAttribute.Tangent, VertexAttributeFormat.SNorm16, 4),
            new VertexAttributeDescriptor(VertexAttribute.Color, VertexAttributeFormat.Float16, 4),
            new VertexAttributeDescriptor(VertexAttribute.TexCoord0, VertexAttributeFormat.Float32, 2),
        };

        public override void OnImportAsset(AssetImportContext context)
        {
            context.DependsOnSourceAsset(Paths.MaterialFile);
            MaterialFile materials = JsonFile.Read<MaterialFile>(Paths.MaterialFile);
            LnmFile file = LnmFile.Read(File.ReadAllBytes(context.assetPath));

            LnmModel model = ScriptableObject.CreateInstance<LnmModel>();
            model.name = file.name;
            model.marks = file.marks.Select(m => new LnmModel.Mark { name = m.name, position = Vector(m.position) }).ToArray();
            model.levels = new LnmModel.Level[file.lods.Length];
            for (int i = 0; i < file.lods.Length; i++)
            {
                LnmLevel level = file.lods[i];
                // Shafts of light behind windows are left to the fog of HDRP.
                LnmPart[] parts = level.parts.Where(p => p.material != "beam" && p.indexCount > 0).ToArray();
                // Plants are drawn as instances of one mesh, so their parts stay together.
                bool whole = context.assetPath.Contains("/Undergrowth/");
                bool Casts(LnmPart p) => whole || !materials.materials.TryGetValue(p.material, out MaterialEntry? m) || m.castShadows;
                LnmPart[] solid = parts.Where(Casts).ToArray(), flat = parts.Where(p => !Casts(p)).ToArray();
                model.levels[i] = new LnmModel.Level
                {
                    solid = Make(context, file, level, solid, $"{file.name}_LOD{i}"), solidMaterials = solid.Select(p => p.material).ToArray(),
                    flat = Make(context, file, level, flat, $"{file.name}_LOD{i}_flat"), flatMaterials = flat.Select(p => p.material).ToArray(),
                };
            }
            context.AddObjectToAsset("model", model);
            context.SetMainObject(model);
        }

        private static Mesh? Make(AssetImportContext context, LnmFile file, LnmLevel level, LnmPart[] parts, string name)
        {
            if (parts.Length == 0) return null;
            int vertices = parts.Sum(p => p.vertexCount), indices = parts.Sum(p => p.indexCount), v = 0, n = 0;
            var data = new NativeArray<Vertex>(vertices, Allocator.Temp, NativeArrayOptions.UninitializedMemory);
            var index = new int[indices];
            var ranges = new List<SubMeshDescriptor>();
            foreach (LnmPart part in parts)
            {
                for (int i = 0; i < part.vertexCount; i++) data[v + i] = Read(level, part.vertexStart + i);
                for (int i = 0; i < part.indexCount; i++) index[n + i] = level.Indices[part.indexStart + i] - part.vertexStart + v;
                ranges.Add(new SubMeshDescriptor(n, part.indexCount));
                v += part.vertexCount;
                n += part.indexCount;
            }

            var mesh = new Mesh { name = name };
            mesh.SetVertexBufferParams(vertices, Layout);
            mesh.SetVertexBufferData(data, 0, 0, vertices);
            data.Dispose();
            if (vertices > ushort.MaxValue)
            {
                mesh.SetIndexBufferParams(indices, IndexFormat.UInt32);
                mesh.SetIndexBufferData(index, 0, 0, indices);
            }
            else
            {
                mesh.SetIndexBufferParams(indices, IndexFormat.UInt16);
                mesh.SetIndexBufferData(Array.ConvertAll(index, i => (ushort)i), 0, 0, indices);
            }
            mesh.subMeshCount = ranges.Count;
            for (int i = 0; i < ranges.Count; i++) mesh.SetSubMesh(i, ranges[i]);
            Vector3 size = Vector(file.boundsSize);
            mesh.bounds = new Bounds(Vector(file.boundsMin) + size / 2, size);
            context.AddObjectToAsset(name, mesh);

            // Nobody reads these meshes back, so they need not stay in main memory as well.
            var serialized = new SerializedObject(mesh);
            SerializedProperty? readable = serialized.FindProperty("m_IsReadable");
            if (readable != null) { readable.boolValue = false; serialized.ApplyModifiedPropertiesWithoutUndo(); }
            return mesh;
        }

        private static Vertex Read(LnmLevel m, int i) => new Vertex
        {
            position = new Vector3(m.Positions[i * 3], m.Positions[i * 3 + 1], m.Positions[i * 3 + 2]),
            nx = Short(m.Normals[i * 3]), ny = Short(m.Normals[i * 3 + 1]), nz = Short(m.Normals[i * 3 + 2]),
            tx = Short(m.Tangents[i * 4]), ty = Short(m.Tangents[i * 4 + 1]), tz = Short(m.Tangents[i * 4 + 2]), tw = Short(m.Tangents[i * 4 + 3]),
            r = Mathf.FloatToHalf(m.Colors[i * 4]), g = Mathf.FloatToHalf(m.Colors[i * 4 + 1]), b = Mathf.FloatToHalf(m.Colors[i * 4 + 2]), a = Mathf.FloatToHalf(m.Colors[i * 4 + 3]),
            uv = new Vector2(m.Uvs[i * 2], m.Uvs[i * 2 + 1]),
        };

        private static short Short(float v) => (short)Mathf.RoundToInt(Mathf.Clamp(v, -1, 1) * 32767);
        private static Vector3 Vector(float[] v) => new Vector3(v[0], v[1], v[2]);
    }
}

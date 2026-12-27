using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.AssetImporters;
using UnityEngine;
using UnityEngine.Rendering;

namespace SpeedEmpire.Coastal.Editor
{
    // Standard binary PLY with per-face material IDs. Imported objects are ordinary reusable Unity meshes.
    [ScriptedImporter(1, "ply")]
    public sealed class CoastalModelImporter : ScriptedImporter
    {
        public override void OnImportAsset(AssetImportContext ctx)
        {
            using var reader = new BinaryReader(File.OpenRead(ctx.assetPath));
            int vertexCount = 0, faceCount = 0;
            var materials = new List<Material>();
            string line;
            do
            {
                var bytes = new List<byte>();
                byte value;
                while ((value = reader.ReadByte()) != 10) bytes.Add(value);
                line = Encoding.ASCII.GetString(bytes.ToArray()).TrimEnd('\r');
                if (line.StartsWith("element vertex ")) vertexCount = int.Parse(line.Substring(15));
                if (line.StartsWith("element face ")) faceCount = int.Parse(line.Substring(13));
                if (line.StartsWith("comment material "))
                {
                    string path = "Assets/Resources/Coastal/Materials/" + line.Substring(17) + ".mat";
                    ctx.DependsOnSourceAsset(path);
                    var material = AssetDatabase.LoadAssetAtPath<Material>(path);
                    if (material == null) throw new InvalidDataException("Missing palette material " + path);
                    materials.Add(material);
                }
            } while (line != "end_header");
            var vertices = new Vector3[vertexCount];
            var normals = new Vector3[vertexCount];
            var uvs = new Vector2[vertexCount];
            for (int i = 0; i < vertexCount; i++)
            {
                vertices[i] = ReadPoint(reader);
                normals[i] = ReadPoint(reader);
                uvs[i] = new Vector2(reader.ReadSingle(), reader.ReadSingle());
            }
            var groups = new List<int>[materials.Count];
            for (int i = 0; i < groups.Length; i++) groups[i] = new List<int>();
            for (int i = 0; i < faceCount; i++)
            {
                if (reader.ReadByte() != 3) throw new InvalidDataException("Expected triangular faces.");
                int a=reader.ReadInt32(), b=reader.ReadInt32(), c=reader.ReadInt32();
                var indices=groups[reader.ReadByte()]; indices.Add(a); indices.Add(b); indices.Add(c);
            }
            string name = Path.GetFileNameWithoutExtension(ctx.assetPath);
            var mesh = new Mesh {name=name, indexFormat=vertexCount>65535 ? IndexFormat.UInt32 : IndexFormat.UInt16};
            mesh.vertices=vertices; mesh.normals=normals; mesh.uv=uvs; mesh.subMeshCount=groups.Length;
            for (int i=0; i<groups.Length; i++) mesh.SetTriangles(groups[i], i, false);
            mesh.RecalculateBounds();
            var model = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            model.GetComponent<MeshFilter>().sharedMesh=mesh;
            model.GetComponent<MeshRenderer>().sharedMaterials=materials.ToArray();
            ctx.AddObjectToAsset("mesh",mesh); ctx.AddObjectToAsset("model",model); ctx.SetMainObject(model);
        }
        private static Vector3 ReadPoint(BinaryReader r) => new Vector3(r.ReadSingle(),r.ReadSingle(),r.ReadSingle());
    }
}

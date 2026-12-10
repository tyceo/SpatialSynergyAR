using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEngine;

namespace SpatialSynergy.ARPrototype
{
    public static class RuntimeStlImporter
    {
        public static GameObject Load(string path)
        {
            if (string.IsNullOrWhiteSpace(path) || !File.Exists(path))
            {
                Debug.LogError($"STL file does not exist: {path}");
                return null;
            }

            return IsBinaryStl(path)
                ? LoadBinary(path)
                : LoadAscii(path);
        }

        static GameObject LoadBinary(string path)
        {
            var root = new GameObject(Path.GetFileNameWithoutExtension(path));

            var vertices = new List<Vector3>();
            var normals = new List<Vector3>();
            var triangles = new List<int>();

            using var stream = File.OpenRead(path);
            using var reader = new BinaryReader(stream);

            reader.ReadBytes(80);

            var triangleCount = reader.ReadUInt32();

            for (var i = 0; i < triangleCount; i++)
            {
                var normal = ReadVector3(reader);

                var startIndex = vertices.Count;

                vertices.Add(ReadVector3(reader));
                vertices.Add(ReadVector3(reader));
                vertices.Add(ReadVector3(reader));

                normals.Add(normal);
                normals.Add(normal);
                normals.Add(normal);

                triangles.Add(startIndex);
                triangles.Add(startIndex + 1);
                triangles.Add(startIndex + 2);

                reader.ReadUInt16();
            }

            return CreateMeshObject(root, path, vertices, normals, triangles);
        }

        static GameObject LoadAscii(string path)
        {
            var root = new GameObject(Path.GetFileNameWithoutExtension(path));

            var vertices = new List<Vector3>();
            var normals = new List<Vector3>();
            var triangles = new List<int>();

            var currentNormal = Vector3.up;
            var facetVertices = new List<Vector3>(3);

            foreach (var rawLine in File.ReadLines(path))
            {
                var line = rawLine.Trim();
                var parts = line.Split(' ', System.StringSplitOptions.RemoveEmptyEntries);

                if (parts.Length == 0)
                    continue;

                if (parts[0] == "facet" && parts.Length >= 5 && parts[1] == "normal")
                {
                    currentNormal = new Vector3(
                        ParseFloat(parts[2]),
                        ParseFloat(parts[3]),
                        ParseFloat(parts[4]));
                }
                else if (parts[0] == "vertex" && parts.Length >= 4)
                {
                    facetVertices.Add(new Vector3(
                        ParseFloat(parts[1]),
                        ParseFloat(parts[2]),
                        ParseFloat(parts[3])));

                    if (facetVertices.Count == 3)
                    {
                        var startIndex = vertices.Count;

                        vertices.Add(facetVertices[0]);
                        vertices.Add(facetVertices[1]);
                        vertices.Add(facetVertices[2]);

                        normals.Add(currentNormal);
                        normals.Add(currentNormal);
                        normals.Add(currentNormal);

                        triangles.Add(startIndex);
                        triangles.Add(startIndex + 1);
                        triangles.Add(startIndex + 2);

                        facetVertices.Clear();
                    }
                }
            }

            return CreateMeshObject(root, path, vertices, normals, triangles);
        }

        static GameObject CreateMeshObject(
            GameObject root,
            string path,
            List<Vector3> vertices,
            List<Vector3> normals,
            List<int> triangles)
        {
            if (vertices.Count == 0 || triangles.Count == 0)
            {
                Object.Destroy(root);
                Debug.LogError($"STL file had no usable mesh data: {path}");
                return null;
            }

            var mesh = new Mesh
            {
                name = Path.GetFileNameWithoutExtension(path)
            };

            if (vertices.Count > 65535)
                mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;

            mesh.SetVertices(vertices);
            mesh.SetTriangles(triangles, 0);

            if (normals.Count == vertices.Count)
                mesh.SetNormals(normals);
            else
                mesh.RecalculateNormals();

            mesh.RecalculateBounds();

            var meshFilter = root.AddComponent<MeshFilter>();
            meshFilter.sharedMesh = mesh;

            var meshRenderer = root.AddComponent<MeshRenderer>();
            meshRenderer.sharedMaterial = CreateDefaultMaterial();

            return root;
        }

        static bool IsBinaryStl(string path)
        {
            var fileInfo = new FileInfo(path);

            if (fileInfo.Length < 84)
                return false;

            using var stream = File.OpenRead(path);
            using var reader = new BinaryReader(stream);

            reader.ReadBytes(80);
            var triangleCount = reader.ReadUInt32();

            var expectedLength = 84L + triangleCount * 50L;

            if (expectedLength == fileInfo.Length)
                return true;

            stream.Position = 0;
            var headerBytes = reader.ReadBytes((int)Mathf.Min(80, fileInfo.Length));
            var header = Encoding.ASCII.GetString(headerBytes).TrimStart();

            return !header.StartsWith("solid");
        }

        static Vector3 ReadVector3(BinaryReader reader)
        {
            return new Vector3(
                reader.ReadSingle(),
                reader.ReadSingle(),
                reader.ReadSingle());
        }

        static float ParseFloat(string value)
        {
            return float.Parse(value, CultureInfo.InvariantCulture);
        }

        static Material CreateDefaultMaterial()
        {
            var shader = Shader.Find("Standard");

            if (shader == null)
                shader = Shader.Find("Diffuse");

            return new Material(shader)
            {
                color = Color.white
            };
        }
    }
}
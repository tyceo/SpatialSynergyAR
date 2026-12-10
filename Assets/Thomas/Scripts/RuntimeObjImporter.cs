using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEngine;

namespace SpatialSynergy.ARPrototype
{
    public static class RuntimeObjImporter
    {
        public static GameObject Load(string path)
        {
            if (string.IsNullOrWhiteSpace(path) || !File.Exists(path))
            {
                Debug.LogError($"OBJ file does not exist: {path}");
                return null;
            }

            var root = new GameObject(Path.GetFileNameWithoutExtension(path));

            var positions = new List<Vector3>();
            var normals = new List<Vector3>();
            var uvs = new List<Vector2>();

            var meshVertices = new List<Vector3>();
            var meshNormals = new List<Vector3>();
            var meshUvs = new List<Vector2>();
            var meshTriangles = new List<int>();

            var vertexLookup = new Dictionary<string, int>();

            var lines = File.ReadAllLines(path);

            foreach (var rawLine in lines)
            {
                var line = rawLine.Trim();

                if (string.IsNullOrWhiteSpace(line) || line.StartsWith("#"))
                    continue;

                var parts = line.Split(' ', System.StringSplitOptions.RemoveEmptyEntries);

                if (parts.Length == 0)
                    continue;

                switch (parts[0])
                {
                    case "v":
                        if (parts.Length >= 4)
                        {
                            positions.Add(new Vector3(
                                ParseFloat(parts[1]),
                                ParseFloat(parts[2]),
                                ParseFloat(parts[3])));
                        }
                        break;

                    case "vn":
                        if (parts.Length >= 4)
                        {
                            normals.Add(new Vector3(
                                ParseFloat(parts[1]),
                                ParseFloat(parts[2]),
                                ParseFloat(parts[3])));
                        }
                        break;

                    case "vt":
                        if (parts.Length >= 3)
                        {
                            uvs.Add(new Vector2(
                                ParseFloat(parts[1]),
                                ParseFloat(parts[2])));
                        }
                        break;

                    case "f":
                        if (parts.Length >= 4)
                        {
                            AddFace(
                                parts,
                                positions,
                                normals,
                                uvs,
                                meshVertices,
                                meshNormals,
                                meshUvs,
                                meshTriangles,
                                vertexLookup);
                        }
                        break;
                }
            }

            if (meshVertices.Count == 0 || meshTriangles.Count == 0)
            {
                Object.Destroy(root);
                Debug.LogError($"OBJ file had no usable mesh data: {path}");
                return null;
            }

            var mesh = new Mesh
            {
                name = Path.GetFileNameWithoutExtension(path)
            };

            if (meshVertices.Count > 65535)
                mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;

            mesh.SetVertices(meshVertices);
            mesh.SetTriangles(meshTriangles, 0);

            if (meshUvs.Count == meshVertices.Count)
                mesh.SetUVs(0, meshUvs);

            if (meshNormals.Count == meshVertices.Count)
                mesh.SetNormals(meshNormals);
            else
                mesh.RecalculateNormals();

            mesh.RecalculateBounds();

            var meshFilter = root.AddComponent<MeshFilter>();
            meshFilter.sharedMesh = mesh;

            var meshRenderer = root.AddComponent<MeshRenderer>();
            meshRenderer.sharedMaterial = CreateDefaultMaterial();

            return root;
        }

        static void AddFace(
            string[] parts,
            List<Vector3> positions,
            List<Vector3> normals,
            List<Vector2> uvs,
            List<Vector3> meshVertices,
            List<Vector3> meshNormals,
            List<Vector2> meshUvs,
            List<int> meshTriangles,
            Dictionary<string, int> vertexLookup)
        {
            var faceIndices = new List<int>();

            for (var i = 1; i < parts.Length; i++)
            {
                var key = parts[i];

                if (!vertexLookup.TryGetValue(key, out var vertexIndex))
                {
                    ParseFaceVertex(
                        key,
                        positions,
                        normals,
                        uvs,
                        out var position,
                        out var normal,
                        out var uv,
                        out var hasNormal,
                        out var hasUv);

                    vertexIndex = meshVertices.Count;
                    vertexLookup.Add(key, vertexIndex);

                    meshVertices.Add(position);

                    if (hasNormal)
                        meshNormals.Add(normal);

                    if (hasUv)
                        meshUvs.Add(uv);
                }

                faceIndices.Add(vertexIndex);
            }

            for (var i = 1; i < faceIndices.Count - 1; i++)
            {
                meshTriangles.Add(faceIndices[0]);
                meshTriangles.Add(faceIndices[i]);
                meshTriangles.Add(faceIndices[i + 1]);
            }
        }

        static void ParseFaceVertex(
            string faceVertex,
            List<Vector3> positions,
            List<Vector3> normals,
            List<Vector2> uvs,
            out Vector3 position,
            out Vector3 normal,
            out Vector2 uv,
            out bool hasNormal,
            out bool hasUv)
        {
            position = Vector3.zero;
            normal = Vector3.zero;
            uv = Vector2.zero;
            hasNormal = false;
            hasUv = false;

            var indices = faceVertex.Split('/');

            if (indices.Length >= 1 && TryParseObjIndex(indices[0], positions.Count, out var positionIndex))
                position = positions[positionIndex];

            if (indices.Length >= 2 && TryParseObjIndex(indices[1], uvs.Count, out var uvIndex))
            {
                uv = uvs[uvIndex];
                hasUv = true;
            }

            if (indices.Length >= 3 && TryParseObjIndex(indices[2], normals.Count, out var normalIndex))
            {
                normal = normals[normalIndex];
                hasNormal = true;
            }
        }

        static bool TryParseObjIndex(string value, int count, out int index)
        {
            index = 0;

            if (string.IsNullOrWhiteSpace(value))
                return false;

            if (!int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var parsedIndex))
                return false;

            if (parsedIndex > 0)
                index = parsedIndex - 1;
            else if (parsedIndex < 0)
                index = count + parsedIndex;
            else
                return false;

            return index >= 0 && index < count;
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
using System;
using System.IO;
using System.Threading.Tasks;
using GLTFast;
using UnityEngine;

namespace SpatialSynergy.ARPrototype
{
    public sealed class RuntimeGlbLoader : MonoBehaviour
    {
        public bool IsLoading { get; private set; }

        public async Task<bool> LoadIntoLayerAsync(
            ModelLayer layer,
            string source,
            Action<string> statusCallback = null)
        {
            if (layer == null)
            {
                statusCallback?.Invoke("No target layer was provided.");
                return false;
            }

            if (IsLoading)
            {
                statusCallback?.Invoke("A model is already loading. Please wait.");
                return false;
            }

            if (string.IsNullOrWhiteSpace(source))
            {
                statusCallback?.Invoke("Model source is empty.");
                return false;
            }

            IsLoading = true;

            GameObject temporaryRoot = null;

            try
            {
                statusCallback?.Invoke($"Loading {layer.LayerKind} model...");

                var extension = GetModelExtension(source);
                var modelId = CreateStableModelId(source);

                temporaryRoot = extension switch
                {
                    ".glb" => await LoadGltfAsync(layer, source),
                    _ => null
                };

                if (temporaryRoot == null)
                {
                    statusCallback?.Invoke($"Unsupported or failed model format: {extension}. Please use a .glb file.");
                    return false;
                }

                temporaryRoot.name = $"{layer.LayerKind}_{Path.GetFileNameWithoutExtension(source)}";

                layer.SetModelId(modelId);
                layer.SetContent(temporaryRoot);
                layer.ApplyAlignment();

                temporaryRoot = null;

                statusCallback?.Invoke($"Loaded {layer.LayerKind} model.");
                return true;
            }
            catch (Exception exception)
            {
                statusCallback?.Invoke($"Model load failed: {exception.Message}");
                Debug.LogException(exception);

                if (temporaryRoot != null)
                    Destroy(temporaryRoot);

                return false;
            }
            finally
            {
                IsLoading = false;
            }
        }

        async Task<GameObject> LoadGltfAsync(ModelLayer layer, string source)
        {
            var normalizedSource = NormalizeSource(source);

            var temporaryRoot = new GameObject($"{layer.LayerKind}_Import_Temp");

            var gltf = new GltfImport();
            var loaded = await gltf.Load(normalizedSource);

            if (!loaded)
            {
                Destroy(temporaryRoot);
                return null;
            }

            var instantiated = await InstantiateBestAvailableSceneAsync(gltf, temporaryRoot.transform);

            if (!instantiated || temporaryRoot.transform.childCount == 0)
            {
                Destroy(temporaryRoot);
                return null;
            }

            return temporaryRoot;
        }

        static GameObject LoadObj(string source)
        {
            var path = GetLocalFilePath(source);

            if (string.IsNullOrWhiteSpace(path))
                return null;

            return RuntimeObjImporter.Load(path);
        }

        static GameObject LoadStl(string source)
        {
            var path = GetLocalFilePath(source);

            if (string.IsNullOrWhiteSpace(path))
                return null;

            return RuntimeStlImporter.Load(path);
        }

        static async Task<bool> InstantiateBestAvailableSceneAsync(GltfImport gltf, Transform parent)
        {
            if (gltf.DefaultSceneIndex.HasValue)
                return await gltf.InstantiateMainSceneAsync(parent);

            if (gltf.SceneCount > 0)
                return await gltf.InstantiateSceneAsync(parent, 0);

            return false;
        }

        static string GetModelExtension(string source)
        {
            var localPath = GetLocalFilePath(source);

            if (!string.IsNullOrWhiteSpace(localPath))
                return Path.GetExtension(localPath).ToLowerInvariant();

            return Path.GetExtension(source).ToLowerInvariant();
        }

        static string GetLocalFilePath(string source)
        {
            if (string.IsNullOrWhiteSpace(source))
                return null;

            source = source.Trim();

            try
            {
                var uri = new Uri(source, UriKind.RelativeOrAbsolute);

                if (uri.IsAbsoluteUri && uri.IsFile)
                    return uri.LocalPath;
            }
            catch
            {
                // Use raw source below.
            }

            if (source.StartsWith("Assets/", StringComparison.OrdinalIgnoreCase) ||
                source.StartsWith("Assets\\", StringComparison.OrdinalIgnoreCase))
            {
                var projectRoot = Directory.GetParent(Application.dataPath)?.FullName;

                if (!string.IsNullOrEmpty(projectRoot))
                    return Path.Combine(projectRoot, source);
            }

            if (Path.IsPathRooted(source))
                return source;

            return source;
        }

        static string NormalizeSource(string source)
        {
            source = source.Trim();

            if (source.StartsWith("http://", StringComparison.OrdinalIgnoreCase) ||
                source.StartsWith("https://", StringComparison.OrdinalIgnoreCase) ||
                source.StartsWith("file://", StringComparison.OrdinalIgnoreCase))
            {
                return source;
            }

            if (source.StartsWith("Assets/", StringComparison.OrdinalIgnoreCase) ||
                source.StartsWith("Assets\\", StringComparison.OrdinalIgnoreCase))
            {
                var projectRoot = Directory.GetParent(Application.dataPath)?.FullName;

                if (!string.IsNullOrEmpty(projectRoot))
                {
                    var absolutePath = Path.Combine(projectRoot, source);
                    return new Uri(absolutePath).AbsoluteUri;
                }
            }

            if (Path.IsPathRooted(source))
                return new Uri(source).AbsoluteUri;

            return source;
        }

        static string CreateStableModelId(string source)
        {
            source = source.Trim();

            try
            {
                var uri = new Uri(source, UriKind.RelativeOrAbsolute);

                if (uri.IsAbsoluteUri)
                {
                    var withoutQuery = uri.GetLeftPart(UriPartial.Path);
                    return withoutQuery.ToLowerInvariant();
                }
            }
            catch
            {
                // Fall back to trimmed source below.
            }

            return source.ToLowerInvariant();
        }
    }
}
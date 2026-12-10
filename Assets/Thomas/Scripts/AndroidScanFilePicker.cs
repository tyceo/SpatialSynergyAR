using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.Networking;

namespace SpatialSynergy.ARPrototype
{
    public sealed class AndroidScanFilePicker : MonoBehaviour
    {
        [SerializeField] SpatialSynergyPrototypeController prototypeController;

        public void PickAndSpawnObject1File()
        {
            PickAndSpawnFile(1);
        }

        public void PickAndSpawnObject2File()
        {
            PickAndSpawnFile(2);
        }

        public void PickAndLoadScanFile()
        {
            PickAndSpawnObject1File();
        }

        void PickAndSpawnFile(int objectNumber)
        {
            if (prototypeController == null)
            {
                Debug.LogWarning("No SpatialSynergyPrototypeController assigned.", this);
                return;
            }

#if UNITY_ANDROID && !UNITY_EDITOR
            var hasPermission = NativeFilePicker.CheckPermission();

            if (!hasPermission)
            {
                Debug.LogWarning("File picker permission was denied.");
                return;
            }

            NativeFilePicker.PickFile(path => OnObjectFilePicked(objectNumber, path), new[]
            {
                NativeFilePicker.ConvertExtensionToFileType("glb"),
                "model/gltf-binary",
                "application/octet-stream",
                "*/*"
            });
#else
            if (objectNumber == 1)
                prototypeController.SpawnObject1();
            else
                prototypeController.SpawnObject2();
#endif
        }

#if UNITY_ANDROID && !UNITY_EDITOR
        void OnObjectFilePicked(int objectNumber, string path)
        {
            if (string.IsNullOrWhiteSpace(path))
            {
                Debug.Log($"Object {objectNumber} file selection cancelled.");
                return;
            }

            StartCoroutine(CopyPickedFileThenSpawn(objectNumber, path));
        }

            IEnumerator CopyPickedFileThenSpawn(int objectNumber, string sourcePath)
            {
                Debug.Log($"Picked Object {objectNumber} source path: {sourcePath}");

                var extension = GetSupportedModelExtension(sourcePath);

                if (string.IsNullOrWhiteSpace(extension))
                {
                    Debug.LogError($"Unsupported model file. Please select a .glb file. Picked path: {sourcePath}");
                    yield break;
                }

                var destinationPath = Path.Combine(
                    Application.persistentDataPath,
                    $"PickedModel_{objectNumber}_{System.DateTime.UtcNow:yyyyMMdd_HHmmss_fff}{extension}");

            var copied = false;

            if (File.Exists(sourcePath))
            {
                try
                {
                    File.Copy(sourcePath, destinationPath, true);
                    copied = true;
                }
                catch (System.Exception exception)
                {
                    Debug.LogError($"File.Copy failed for picked model: {exception}");
                }
            }

            if (!copied)
            {
                using var request = UnityWebRequest.Get(sourcePath);
                yield return request.SendWebRequest();

                if (request.result != UnityWebRequest.Result.Success)
                {
                    Debug.LogError($"UnityWebRequest failed to read picked model: {request.error}. Source path: {sourcePath}");
                    yield break;
                }

                try
                {
                    File.WriteAllBytes(destinationPath, request.downloadHandler.data);
                    copied = true;
                }
                catch (System.Exception exception)
                {
                    Debug.LogError($"Failed to write picked model to persistent data path: {exception}");
                    yield break;
                }
            }

            if (!copied || !File.Exists(destinationPath))
            {
                Debug.LogError($"Could not copy selected Object {objectNumber} file before loading.");
                yield break;
            }

            var fileInfo = new FileInfo(destinationPath);
            Debug.Log($"Copied Object {objectNumber} model to: {destinationPath}");
            Debug.Log($"Copied Object {objectNumber} file size: {fileInfo.Length} bytes");

            if (fileInfo.Length <= 0)
            {
                Debug.LogError($"Copied Object {objectNumber} file is empty.");
                yield break;
            }

            if (objectNumber == 1)
                prototypeController.SpawnObject1FromSource(destinationPath);
            else
                prototypeController.SpawnObject2FromSource(destinationPath);
        }

            static string GetSupportedModelExtension(string sourcePath)
            {
                if (string.IsNullOrWhiteSpace(sourcePath))
                    return null;

                var decodedPath = UnityWebRequest.UnEscapeURL(sourcePath).ToLowerInvariant();

                if (decodedPath.Contains(".glb"))
                    return ".glb";

                var extension = Path.GetExtension(decodedPath).ToLowerInvariant();

                return extension switch
                {
                    ".glb" => ".glb",
                    _ => null
                };
            }
#endif
    }
}

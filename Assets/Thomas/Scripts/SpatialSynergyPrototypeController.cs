using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.XR.ARFoundation;
using TMPro; 

namespace SpatialSynergy.ARPrototype
{
    public sealed class SpatialSynergyPrototypeController : MonoBehaviour
    {
        [Header("Model Sources")]
        [SerializeField] string model1Source;
        [SerializeField] string model2Source;

        bool placementRootPlaced;

        [Header("Adjustment Steps")]
        [SerializeField] float positionStep = 0.01f;
        [SerializeField] float rotationStepDegrees = 1f;
        [SerializeField] float scaleStep = 0.01f;

        [Header("Components")]
        [SerializeField] ModelLayerRegistry layerRegistry;
        [SerializeField] RuntimeGlbLoader glbLoader;
        [SerializeField] ScanOpacityController scanOpacityController;
        [SerializeField] AlignmentSettingsStore alignmentSettingsStore;

        [Header("Status")]
        [SerializeField] UnityEvent<string> statusChanged;
        [SerializeField] TMP_Text modelScaleLabel;

        public float PositionStep
        {
            get => positionStep;
            set => positionStep = Mathf.Max(0.0001f, value);
        }

        public float RotationStepDegrees
        {
            get => rotationStepDegrees;
            set => rotationStepDegrees = Mathf.Max(0.0001f, value);
        }

        public float ScaleStep
        {
            get => scaleStep;
            set => scaleStep = Mathf.Max(0.0001f, value);
        }

        public string Model1Source
        {
            get => model1Source;
            set => model1Source = value;
        }

        public string Model2Source
        {
            get => model2Source;
            set => model2Source = value;
        }

        public ModelLayer Model1Layer => layerRegistry.GetLayer(ModelLayerKind.Model1);
        public ModelLayer Model2Layer => layerRegistry.GetLayer(ModelLayerKind.Model2);

        void Awake()
        {
            EnsureComponents();
            layerRegistry.Initialize();
        }

        public void SpawnObject1()
        {
            SpawnObject(ModelLayerKind.Model1);
        }

        public void SpawnObject2()
        {
            SpawnObject(ModelLayerKind.Model2);
        }

        public void SpawnObject1FromSource(string source)
        {
            SpawnObjectFromSource(ModelLayerKind.Model1, source);
        }

        public void SpawnObject2FromSource(string source)
        {
            SpawnObjectFromSource(ModelLayerKind.Model2, source);
        }

        public async void SpawnObject(ModelLayerKind kind)
        {
            await SpawnObjectAsync(kind, GetSource(kind));
        }

        public async void SpawnObjectFromSource(ModelLayerKind kind, string source)
        {
            if (string.IsNullOrWhiteSpace(source))
            {
                Report($"No file was selected for {kind}.");
                return;
            }

            SetSource(kind, source);
            await SpawnObjectAsync(kind, source);
        }

        async Task SpawnObjectAsync(ModelLayerKind kind, string source)
        {
            if (string.IsNullOrWhiteSpace(source))
            {
                Report($"No source file is assigned for {kind}.");
                return;
            }

            EnsurePlacementRootInFrontOfCamera();

            var loaded = await LoadLayerAsync(kind, source);

            if (!loaded)
                return;

            UpdateModelScaleLabel(kind);
            Report($"Spawned {kind} from local file.");
        }

        public void ToggleObject1()
        {
            ToggleLayer(ModelLayerKind.Model1);
        }

        public void ToggleObject2()
        {
            ToggleLayer(ModelLayerKind.Model2);
        }

        public void ToggleLayer(ModelLayerKind kind)
        {
            var layer = GetLayer(kind);
            layer.SetVisible(!layer.Alignment.visible);
            Report($"{kind} visibility: {layer.Alignment.visible}");
        }

        public void MoveLayer(ModelLayerKind kind, Vector3 localDelta)
        {
            var layer = GetLayer(kind);
            var nextOffset = layer.Alignment.positionOffset + localDelta;
            layer.SetPositionOffset(nextOffset);
            Report($"{kind} position offset: {nextOffset}");
        }

        public void RotateLayer(ModelLayerKind kind, Vector3 eulerDelta)
        {
            var layer = GetLayer(kind);
            var nextRotation = layer.Alignment.rotationOffsetEuler + eulerDelta;
            layer.SetRotationOffset(nextRotation);
            Report($"{kind} rotation offset: {nextRotation}");
        }

        public void ScaleLayer(ModelLayerKind kind, float delta)
        {
            var layer = GetLayer(kind);
            var nextScale = Mathf.Max(0.000001f, layer.Alignment.scaleMultiplier + delta);
            layer.SetScaleMultiplier(nextScale);

            UpdateModelScaleLabel(kind);
            Report($"{kind} scale: {nextScale:0.######}");
        }

        public void MultiplyLayerScale(ModelLayerKind kind, float multiplier)
        {
            var layer = GetLayer(kind);
            multiplier = Mathf.Max(0.000001f, multiplier);

            var nextScale = Mathf.Max(0.000001f, layer.Alignment.scaleMultiplier * multiplier);
            layer.SetScaleMultiplier(nextScale);

            UpdateModelScaleLabel(kind);
            Report($"{kind} scale: {nextScale:0.######}");
        }

        public void SetLayerPosition(ModelLayerKind kind, Vector3 localPosition)
        {
            var layer = GetLayer(kind);
            layer.SetPositionOffset(localPosition);
            Report($"{kind} position offset: {localPosition}");
        }

        public void SetLayerRotation(ModelLayerKind kind, Vector3 eulerRotation)
        {
            var layer = GetLayer(kind);
            layer.SetRotationOffset(eulerRotation);
            Report($"{kind} rotation offset: {eulerRotation}");
        }

        public void SetLayerScale(ModelLayerKind kind, float scale)
        {
            var layer = GetLayer(kind);
            scale = Mathf.Max(0.000001f, scale);
            layer.SetScaleMultiplier(scale);

            UpdateModelScaleLabel(kind);
            Report($"{kind} scale: {scale:0.######}");
        }

        public void ResetLayerAlignment(ModelLayerKind kind)
        {
            var layer = GetLayer(kind);

            layer.SetPositionOffset(Vector3.zero);
            layer.SetRotationOffset(Vector3.zero);
            layer.SetScaleMultiplier(1f);

            UpdateModelScaleLabel(kind);
            Report($"{kind} alignment reset.");
        }

        public void ResetAllLayerAlignments()
        {
            ResetLayerAlignment(ModelLayerKind.Model1);
            ResetLayerAlignment(ModelLayerKind.Model2);
            Report("All model alignments reset.");
        }

        public void SaveAlignment()
        {
            alignmentSettingsStore.Save(Model1Layer, Model2Layer);
            Report($"Alignment saved to: {alignmentSettingsStore.SavePath}");
        }

        public void LoadAlignment()
        {
            if (!alignmentSettingsStore.TryLoad(out var data))
            {
                Report("No saved alignment file found.");
                return;
            }

            Model1Layer.ApplyAlignment(data.model1);
            Model2Layer.ApplyAlignment(data.model2);

            UpdateModelScaleLabel(ModelLayerKind.Model1);
            Report("Alignment loaded.");
        }

        public void ResetPlacementRoot()
        {
            layerRegistry.ResetPlacementRoot();
            placementRootPlaced = false;
            Report("Placement root reset.");
        }

        void EnsurePlacementRootInFrontOfCamera()
        {
            if (placementRootPlaced)
                return;

            PlacePlacementRootInFrontOfCamera();
            placementRootPlaced = true;
        }

        public void PlacePlacementRootInFrontOfCamera()
        {
            var cameraTransform = Camera.main != null ? Camera.main.transform : null;

            if (cameraTransform == null)
            {
                Report("No main camera found.");
                return;
            }

            var placementRoot = layerRegistry.PlacementRoot;

            if (placementRoot == null)
            {
                Report("No placement root found.");
                return;
            }

            placementRoot.SetParent(null, true);

            var forward = cameraTransform.forward;
            forward.y = 0f;

            if (forward.sqrMagnitude < 0.0001f)
                forward = cameraTransform.forward;

            forward.Normalize();

            placementRoot.position = cameraTransform.position + forward * 1.5f;
            placementRoot.rotation = Quaternion.LookRotation(forward, Vector3.up);
            placementRoot.localScale = Vector3.one;

            Report("Placement root placed in front of camera.");
        }

        ModelLayer GetLayer(ModelLayerKind kind)
        {
            return kind switch
            {
                ModelLayerKind.Model1 => Model1Layer,
                ModelLayerKind.Model2 => Model2Layer,
                _ => Model1Layer
            };
        }

        string GetSource(ModelLayerKind kind)
        {
            return kind switch
            {
                ModelLayerKind.Model1 => model1Source,
                ModelLayerKind.Model2 => model2Source,
                _ => model1Source
            };
        }

        void SetSource(ModelLayerKind kind, string source)
        {
            switch (kind)
            {
                case ModelLayerKind.Model1:
                    model1Source = source;
                    break;

                case ModelLayerKind.Model2:
                    model2Source = source;
                    break;
            }
        }

        async Task<bool> LoadLayerAsync(ModelLayerKind kind, string source)
        {
            EnsureComponents();

            var layer = layerRegistry.GetLayer(kind);
            return await glbLoader.LoadIntoLayerAsync(layer, source, Report);
        }

        void EnsureComponents()
        {
            if (layerRegistry == null)
                layerRegistry = GetComponent<ModelLayerRegistry>();

            if (layerRegistry == null)
                layerRegistry = gameObject.AddComponent<ModelLayerRegistry>();

            if (glbLoader == null)
                glbLoader = GetComponent<RuntimeGlbLoader>();

            if (glbLoader == null)
                glbLoader = gameObject.AddComponent<RuntimeGlbLoader>();

            if (scanOpacityController == null)
                scanOpacityController = GetComponent<ScanOpacityController>();

            if (scanOpacityController == null)
                scanOpacityController = gameObject.AddComponent<ScanOpacityController>();

            if (alignmentSettingsStore == null)
                alignmentSettingsStore = GetComponent<AlignmentSettingsStore>();

            if (alignmentSettingsStore == null)
                alignmentSettingsStore = gameObject.AddComponent<AlignmentSettingsStore>();
        }

        void UpdateModelScaleLabel(ModelLayerKind kind)
        {
            if (modelScaleLabel == null)
                return;

            var layer = GetLayer(kind);

            if (layer == null || !TryGetLayerBounds(layer, out var bounds))
            {
                modelScaleLabel.text = $"Scale: No {kind} loaded";
                return;
            }

            var size = bounds.size;
            modelScaleLabel.text =
                $"{kind} Scale: {layer.Alignment.scaleMultiplier:0.######}x | Size: {FormatMetres(size.x)} x {FormatMetres(size.y)} x {FormatMetres(size.z)}";
        }

        static bool TryGetLayerBounds(ModelLayer layer, out Bounds bounds)
        {
            bounds = default;

            if (layer == null)
                return false;

            var renderers = layer.GetComponentsInChildren<Renderer>(true);

            if (renderers == null || renderers.Length == 0)
                return false;

            var hasBounds = false;

            foreach (var targetRenderer in renderers)
            {
                if (targetRenderer == null)
                    continue;

                if (!hasBounds)
                {
                    bounds = targetRenderer.bounds;
                    hasBounds = true;
                }
                else
                {
                    bounds.Encapsulate(targetRenderer.bounds);
                }
            }

            return hasBounds;
        }

        static string FormatMetres(float metres)
        {
            var absolute = Mathf.Abs(metres);

            if (absolute < 1f)
                return $"{metres * 100f:0.#}cm";

            return $"{metres:0.##}m";
        }

        void Report(string message)
        {
            Debug.Log($"[Spatial Synergy Prototype] {message}");
            statusChanged?.Invoke(message);
        }
    }
}
using System.Collections.Generic;
using UnityEngine;

namespace SpatialSynergy.ARPrototype
{
    public sealed class ModelLayerRegistry : MonoBehaviour
    {
        [SerializeField] Transform placementRoot;

        readonly Dictionary<ModelLayerKind, ModelLayer> layers = new Dictionary<ModelLayerKind, ModelLayer>();

        public Transform PlacementRoot => placementRoot;

        public void Initialize()
        {
            if (placementRoot == null)
            {
                var root = new GameObject("ARPlacementRoot");
                placementRoot = root.transform;
                placementRoot.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
                placementRoot.localScale = Vector3.one;
            }

            EnsureLayer(ModelLayerKind.Model1, "Model1Layer");
            EnsureLayer(ModelLayerKind.Model2, "Model2Layer");
        }

        public ModelLayer GetLayer(ModelLayerKind kind)
        {
            Initialize();
            return layers[kind];
        }

        public void ResetPlacementRoot()
        {
            if (placementRoot == null)
                return;

            placementRoot.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            placementRoot.localScale = Vector3.one;
        }

        ModelLayer EnsureLayer(ModelLayerKind kind, string layerName)
        {
            if (layers.TryGetValue(kind, out var existing) && existing != null)
                return existing;

            var child = placementRoot.Find(layerName);
            ModelLayer layer;

            if (child == null)
            {
                var layerObject = new GameObject(layerName);
                layerObject.transform.SetParent(placementRoot, false);
                layer = layerObject.AddComponent<ModelLayer>();
            }
            else
            {
                layer = child.GetComponent<ModelLayer>();

                if (layer == null)
                    layer = child.gameObject.AddComponent<ModelLayer>();
            }

            layer.Initialize(kind, layerName);
            layers[kind] = layer;
            return layer;
        }
    }
}

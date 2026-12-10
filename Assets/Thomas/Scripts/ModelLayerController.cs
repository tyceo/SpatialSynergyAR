using UnityEngine;

namespace SpatialSynergy.ARPrototype
{
    public sealed class ModelLayer : MonoBehaviour
    {
        [SerializeField] ModelLayerKind layerKind;
        [SerializeField] string modelId;
        [SerializeField] Transform contentRoot;

        ModelAlignmentSettings alignment = new ModelAlignmentSettings();

        public ModelLayerKind LayerKind => layerKind;
        public string ModelId => modelId;
        public Transform ContentRoot => contentRoot;
        public ModelAlignmentSettings Alignment => alignment;
        public bool HasContent => contentRoot != null && contentRoot.childCount > 0;

        public void Initialize(ModelLayerKind kind, string rootName)
        {
            layerKind = kind;
            gameObject.name = rootName;

            if (contentRoot == null)
            {
                var content = new GameObject("Content");
                contentRoot = content.transform;
                contentRoot.SetParent(transform, false);
            }

            alignment.visible = true;
            alignment.scaleMultiplier = 1f;
            alignment.opacity = 1f;
            ApplyAlignment();
        }

        public void SetModelId(string value)
        {
            modelId = value;
            alignment.modelId = value;
        }

        public void SetContent(GameObject importedObject)
        {
            ClearContent();

            importedObject.transform.SetParent(contentRoot, false);
            importedObject.transform.localPosition = Vector3.zero;
            importedObject.transform.localRotation = Quaternion.identity;
            importedObject.transform.localScale = Vector3.one;
        }

        public void ClearContent()
        {
            if (contentRoot == null)
                return;

            for (var i = contentRoot.childCount - 1; i >= 0; i--)
            {
                var child = contentRoot.GetChild(i);
                Object.Destroy(child.gameObject);
            }
        }

        public void SetVisible(bool visible)
        {
            alignment.visible = visible;

            if (contentRoot != null)
                contentRoot.gameObject.SetActive(visible);
        }

        public void SetPositionOffset(Vector3 offset)
        {
            alignment.positionOffset = offset;
            ApplyAlignment();
        }

        public void SetRotationOffset(Vector3 eulerOffset)
        {
            alignment.rotationOffsetEuler = eulerOffset;
            ApplyAlignment();
        }

        public void SetScaleMultiplier(float multiplier)
        {
            alignment.scaleMultiplier = Mathf.Max(0.0001f, multiplier);
            ApplyAlignment();
        }

        public void ApplyAlignment(ModelAlignmentSettings settings)
        {
            if (settings == null)
                return;

            settings.Clamp();
            alignment = settings;

            ApplyAlignment();
            SetVisible(alignment.visible);
        }

        public void ApplyAlignment()
        {
            alignment.Clamp();

            transform.localPosition = alignment.positionOffset;
            transform.localRotation = Quaternion.Euler(alignment.rotationOffsetEuler);
            transform.localScale = Vector3.one * alignment.scaleMultiplier;

            if (contentRoot != null)
                contentRoot.gameObject.SetActive(alignment.visible);
        }
    }
}

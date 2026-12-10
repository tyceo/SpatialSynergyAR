using System;
using UnityEngine;

namespace SpatialSynergy.ARPrototype
{
    [Serializable]
    public sealed class ModelAlignmentSettings
    {
        public string modelId;
        public Vector3 positionOffset;
        public Vector3 rotationOffsetEuler;
        public float scaleMultiplier = 1f;
        public bool visible = true;
        public float opacity = 1f;

        public void Clamp()
        {
            scaleMultiplier = Mathf.Max(0.000001f, scaleMultiplier);
            opacity = Mathf.Clamp01(opacity);
        }
    }
}

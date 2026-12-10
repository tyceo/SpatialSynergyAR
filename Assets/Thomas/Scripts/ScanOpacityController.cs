using UnityEngine;
using UnityEngine.Rendering;

namespace SpatialSynergy.ARPrototype
{
    public sealed class ScanOpacityController : MonoBehaviour
    {
        [SerializeField, Range(0f, 1f)] float opacity = 1f;

        public float Opacity => opacity;

        public void SetOpacity(ModelLayer scanLayer, float value)
        {
            opacity = Mathf.Clamp01(value);

            if (scanLayer == null)
                return;

            scanLayer.Alignment.opacity = opacity;

            var renderers = scanLayer.GetComponentsInChildren<Renderer>(true);

            foreach (var targetRenderer in renderers)
            {
                var materials = targetRenderer.materials;

                foreach (var material in materials)
                {
                    if (material == null)
                        continue;

                    ApplyOpacityToMaterial(material, opacity);
                }
            }
        }

        static void ApplyOpacityToMaterial(Material material, float alpha)
        {
            SetMaterialColorAlpha(material, alpha);

            if (alpha >= 0.999f)
                ConfigureOpaque(material);
            else
                ConfigureTransparent(material);
        }

        static void SetMaterialColorAlpha(Material material, float alpha)
        {
            if (material.HasProperty("_BaseColor"))
            {
                var color = material.GetColor("_BaseColor");
                color.a = alpha;
                material.SetColor("_BaseColor", color);
            }

            if (material.HasProperty("_Color"))
            {
                var color = material.GetColor("_Color");
                color.a = alpha;
                material.SetColor("_Color", color);
            }
        }

        static void ConfigureTransparent(Material material)
        {
            if (material.HasProperty("_Surface"))
                material.SetFloat("_Surface", 1f);

            if (material.HasProperty("_Blend"))
                material.SetFloat("_Blend", 0f);

            if (material.HasProperty("_AlphaClip"))
                material.SetFloat("_AlphaClip", 0f);

            if (material.HasProperty("_Mode"))
                material.SetFloat("_Mode", 2f);

            if (material.HasProperty("_SrcBlend"))
                material.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);

            if (material.HasProperty("_DstBlend"))
                material.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);

            if (material.HasProperty("_ZWrite"))
                material.SetFloat("_ZWrite", 0f);

            material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            material.EnableKeyword("_ALPHABLEND_ON");
            material.DisableKeyword("_ALPHATEST_ON");
            material.DisableKeyword("_ALPHAPREMULTIPLY_ON");

            material.renderQueue = (int)RenderQueue.Transparent;
        }

        static void ConfigureOpaque(Material material)
        {
            if (material.HasProperty("_Surface"))
                material.SetFloat("_Surface", 0f);

            if (material.HasProperty("_Mode"))
                material.SetFloat("_Mode", 0f);

            if (material.HasProperty("_SrcBlend"))
                material.SetFloat("_SrcBlend", (float)BlendMode.One);

            if (material.HasProperty("_DstBlend"))
                material.SetFloat("_DstBlend", (float)BlendMode.Zero);

            if (material.HasProperty("_ZWrite"))
                material.SetFloat("_ZWrite", 1f);

            material.DisableKeyword("_SURFACE_TYPE_TRANSPARENT");
            material.DisableKeyword("_ALPHABLEND_ON");
            material.DisableKeyword("_ALPHATEST_ON");
            material.DisableKeyword("_ALPHAPREMULTIPLY_ON");

            material.renderQueue = -1;
        }
    }
}

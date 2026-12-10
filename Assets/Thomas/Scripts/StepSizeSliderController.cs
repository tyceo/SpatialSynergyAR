using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SpatialSynergy.ARPrototype
{
    public sealed class StepSizeSliderController : MonoBehaviour
    {
        [SerializeField] SpatialSynergyPrototypeController prototypeController;
        [SerializeField] Slider stepSlider;
        [SerializeField] TMP_Text stepLabel;

        readonly float[] stepSizesInMeters =
        {
            0.001f,
            0.01f,
            0.1f,
            1f,
            10f,
            100f
        };

        readonly string[] stepSizeLabels =
        {
            "1 mm",
            "1 cm",
            "10 cm",
            "1m",
            "10m",
            "100m"
        };

        void Awake()
        {
            if (stepSlider == null)
                stepSlider = GetComponent<Slider>();

            if (stepSlider != null)
            {
                stepSlider.minValue = 0f;
                stepSlider.maxValue = stepSizesInMeters.Length - 1;
                stepSlider.wholeNumbers = true;
                stepSlider.onValueChanged.AddListener(SetStepSizeFromSlider);
            }
        }

        void Start()
        {
            if (stepSlider != null)
                SetStepSizeFromSlider(stepSlider.value);
        }

        void OnDestroy()
        {
            if (stepSlider != null)
                stepSlider.onValueChanged.RemoveListener(SetStepSizeFromSlider);
        }

        public void SetStepSizeFromSlider(float sliderValue)
        {
            var index = Mathf.Clamp(Mathf.RoundToInt(sliderValue), 0, stepSizesInMeters.Length - 1);
            var stepSize = stepSizesInMeters[index];

            if (prototypeController != null)
                prototypeController.PositionStep = stepSize;
                prototypeController.ScaleStep = stepSize;

            if (stepLabel != null)
                stepLabel.text = $"Step: {stepSizeLabels[index]}";
        }
    }
}

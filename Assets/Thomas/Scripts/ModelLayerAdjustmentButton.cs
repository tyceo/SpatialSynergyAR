using UnityEngine;

namespace SpatialSynergy.ARPrototype
{
    public sealed class ModelLayerAdjustmentButton : MonoBehaviour
    {
        public enum AdjustmentOperation
        {
            Move,
            Rotate,
            Scale,
            Reset
        }

        [SerializeField] SpatialSynergyPrototypeController prototypeController;

        public enum TargetObject
        {
            Object1,
            Object2
        }

        public enum ScaleMode
        {
            Add,
            Multiply
        }

        [SerializeField] TargetObject targetObject = TargetObject.Object1;
        [SerializeField] AdjustmentOperation operation = AdjustmentOperation.Move;

        [Header("Move / Rotate")]
        [SerializeField] Vector3 vectorAmount = Vector3.zero;

        [Header("Scale")] 
        [SerializeField] ScaleMode scaleMode = ScaleMode.Multiply;
        [SerializeField] bool useControllerScaleStep = true;
        [SerializeField] float scaleAmount = -1f;

        public void Run()
        {
            if (prototypeController == null)
            {
                Debug.LogWarning("No SpatialSynergyPrototypeController assigned.", this);
                return;
            }

            var targetLayer = GetTargetLayer();

            switch (operation)
            {
                case AdjustmentOperation.Move:
                    prototypeController.MoveLayer(
                        targetLayer,
                        GetSteppedVector(vectorAmount, prototypeController.PositionStep));
                    break;

                case AdjustmentOperation.Rotate:
                    prototypeController.RotateLayer(
                        targetLayer,
                        GetSteppedVector(vectorAmount, prototypeController.RotationStepDegrees));
                    break;

                case AdjustmentOperation.Scale:
                    if (scaleMode == ScaleMode.Multiply)
                    {
                        var scaleDirection = Mathf.Sign(scaleAmount);
                        var step = useControllerScaleStep
                            ? prototypeController.ScaleStep
                            : Mathf.Abs(scaleAmount);

                        var scaleMultiplier = scaleDirection >= 0f
                            ? 1f + step
                            : 1f / (1f + step);

                        prototypeController.MultiplyLayerScale(targetLayer, scaleMultiplier);
                    }
                    else
                    {
                        var scaleDelta = useControllerScaleStep
                            ? Mathf.Sign(scaleAmount) * prototypeController.ScaleStep
                            : scaleAmount;

                        prototypeController.ScaleLayer(targetLayer, scaleDelta);
                    }
                    break;

                case AdjustmentOperation.Reset:
                    prototypeController.ResetLayerAlignment(targetLayer);
                    break;
            }
        }

        static Vector3 GetSteppedVector(Vector3 direction, float step)
        {
            if (direction == Vector3.zero)
                return Vector3.zero;

            return direction.normalized * step;
        }

        ModelLayerKind GetTargetLayer()
        {
            return targetObject switch
            {
                TargetObject.Object1 => ModelLayerKind.Model1,
                TargetObject.Object2 => ModelLayerKind.Model2,
                _ => ModelLayerKind.Model1
            };
        }
    }
}

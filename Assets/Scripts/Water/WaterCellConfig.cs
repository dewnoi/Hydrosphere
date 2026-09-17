using UnityEngine;

namespace Hydrosphere.Water
{
    [CreateAssetMenu(fileName = "WaterCellConfig", menuName = "Hydrosphere/Water Cell Config")]
    public class WaterCellConfig : ScriptableObject
    {
        private static WaterCellConfig _instance;

        private static WaterCellConfig Instance
        {
            get
            {
                if (_instance == null)
                {
                    _instance = Resources.Load<WaterCellConfig>("WaterCellConfig");
                    if (_instance == null)
                    {
                        Debug.LogError("WaterCellConfig could not be found in any Resources folder! Please ensure the asset is named 'WaterCellConfig' and placed in a Resources folder.");
                    }
                }
                return _instance;
            }
        }

        private void OnEnable()
        {
            if (_instance == null)
            {
                _instance = this;
            }
        }

        [Header("Water Volume Limits")]
        [SerializeField] private float _waterAmountPerBlock = 1f;
        [SerializeField] private float _minimumWater = 0.0001f;
        [SerializeField] private float _waterLevelEpsilon = 0.01f;

        [Header("Flow Dynamics")]
        [SerializeField] private float _minFlowAmount = 0.0f;
        [SerializeField] private float _horizontalFlowRatio = 0.25f;
        [SerializeField] private float _verticalFlowRatio = 0.9f;

        // Static properties for direct access (e.g., WaterCellConfig.MinimumWater)
        public static float WaterAmountPerBlock => Instance ? Instance._waterAmountPerBlock : 1f;
        public static float MinimumWater => Instance ? Instance._minimumWater : 0.0001f;
        public static float WaterLevelEpsilon => Instance ? Instance._waterLevelEpsilon : 0.01f;
        public static float MinFlowAmount => Instance ? Instance._minFlowAmount : 0f;
        public static float HorizontalFlowRatio => Instance ? Instance._horizontalFlowRatio : 0.25f;
        public static float VerticalFlowRatio => Instance ? Instance._verticalFlowRatio : 0.9f;
    }
}
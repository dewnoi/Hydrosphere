using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Hydrosphere.Water
{
    public class WaterCell {
        const int k_WaterAmountPerBlock = 1; 
        [SerializeField] private float _waterAmount; 

        public WaterCell(){
            _waterAmount = k_WaterAmountPerBlock;
        }

        public float GetWaterAmount(){
            return _waterAmount;
        }

        public void SetWaterAmount(float amount){
            _waterAmount = amount; 
        }
    }
}
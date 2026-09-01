using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Hydrosphere.Water
{
    public class WaterCell {
        const int k_WaterAmountPerBlock = 1; 
        [SerializeField] private float waterAmount; 

        public WaterCell(){
            waterAmount = k_WaterAmountPerBlock;
        }

        public float GetWaterAmount(){
            return waterAmount;
        }

        public void SetWaterAmount(float amount){
            waterAmount = amount; 
        }
    }
}
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Hydrosphere.Water
{
    public class WaterCell {
        const int WATER_AMOUNT_PER_BLOCK = 1; 
        [SerializeField] private float waterAmount; 

        public WaterCell(){
            waterAmount = WATER_AMOUNT_PER_BLOCK;
        }

        public float GetWaterAmount(){
            return waterAmount;
        }

        public void SetWaterAmount(float amount){
            waterAmount = amount; 
        }
    }
}
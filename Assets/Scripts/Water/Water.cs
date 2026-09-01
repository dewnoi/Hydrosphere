using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Hydrosphere.Water
{
        [RequireComponent(typeof(SpriteRenderer))]
        public class Water {
            const int WATER_AMOUNT_PER_BLOCK = 1; 

            private WaterGenerating waterSpreadMethod; 
            private float waterAmount; 

            public Water(){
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
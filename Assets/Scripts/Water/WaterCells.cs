using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Hydrosphere.Water
{
    public class WaterCell {
<<<<<<< HEAD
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
=======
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
>>>>>>> 417220d (Refactor: Fix water class name and correcting Structure)
        }
    }
}
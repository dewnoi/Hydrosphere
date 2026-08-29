using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Water{
    const private WATER_AMOUNT_PER_BLOCK = 1; 

    private WaterGenerating waterSpreadMethod; 
    private float waterAmount; 

    public Water(){
        waterAmount = WATER_AMOUNT_PER_BLOCK;
    }

    public getWaterAmount(){
        return waterAmount;
    }

    public setWaterAmount(float amount){
        waterAmount = amount; 
    }

    
}
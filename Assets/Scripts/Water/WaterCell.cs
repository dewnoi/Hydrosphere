 using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Hydrosphere.Utility;

namespace Hydrosphere.Water
{
    public class WaterCell {
        // Assuming 1 is *full* for one exact tile
        //and more than 1 means overflow
        private const float k_WaterAmountPerBlock = 1;
        private const float k_MinimumWater = 0.0005f; 
        // Assume that each spread only take half of the current water amount at most
        private const float k_MaxFlowRatio = 0.9f;
        private const float k_MinFlowAmount = 0.01f;

        private Vector3Int _position;
        [SerializeField] private float _waterAmount;
        [SerializeField] private HashSet<Vector3Int> _inflowDirections = new HashSet<Vector3Int>();
        [SerializeField] private HashSet<Vector3Int> _outflowDirections = new HashSet<Vector3Int>();   
        [SerializeField] private float _flowRatio = k_MaxFlowRatio;     
        [SerializeField] private float _inflowQuantity = 0;
        [SerializeField] private float _outflowQuantity = 0; 
        [SerializeField] private bool _isSetFlow = false; 
        private float _pendingDelta = 0f;

        public WaterCell(Vector3Int position, float waterAmount = k_WaterAmountPerBlock){
            _position = position; 
            _waterAmount = waterAmount;   
            
        }

        // Get and set values
        public Vector3Int GetPosition() => _position;
        public float GetWaterAmount() => _waterAmount;
        public void SetWaterAmount(float amount) => _waterAmount = amount;
        public HashSet<Vector3Int> GetInflowDirections() => _inflowDirections;
        public float GetInflowQuantity() => _inflowQuantity;
        public float GetOutflowQuantity() => _outflowQuantity;    
        public bool IsEmpty() => _waterAmount <= k_MinimumWater;
        public bool CanSpread() => _waterAmount >= k_MinFlowAmount;

        public void SetLimitWaterFlow(float waterFlowRatio, Vector3Int outflowDirection){ 
            _flowRatio = waterFlowRatio; 
            _isSetFlow = true; 

            _outflowDirections.Clear();

            _outflowDirections.Add(outflowDirection); 
        }

        public void RemoveLimitWaterFlow(){ 
            _flowRatio = k_MaxFlowRatio; 
            _isSetFlow = false; 
        }
        public void CalculateFlow(Dictionary<Vector3Int, WaterCell> waterData){

            if (!_isSetFlow)                
                _outflowDirections.Clear();
        
            _inflowDirections.Clear();

            // if there was cell above
            bool hasBelow = waterData.TryGetValue(_position + TileDirection.DownDirection, out WaterCell below);
            bool belowHasRoom = hasBelow && below.GetWaterAmount() <= k_WaterAmountPerBlock;
            
            if (waterData.TryGetValue(TileDirection.UpDirection + _position, out WaterCell above))
                _inflowDirections.Add(TileDirection.UpDirection);

            // if there was cells below
            if (!_isSetFlow && belowHasRoom && CanSpread())
                _outflowDirections.Add(TileDirection.DownDirection);
            
            foreach (Vector3Int dir in TileDirection.HorizontalDirections){
                if (!waterData.TryGetValue(_position + dir, out WaterCell neighbor))
                    continue;

                if (neighbor.GetWaterAmount() > _waterAmount)
                    _inflowDirections.Add(dir);
                else if (!_isSetFlow && !hasBelow && neighbor.GetWaterAmount() < _waterAmount)
                    _outflowDirections.Add(dir);
            }
            

            _outflowQuantity = CalculateOutflowQuantity();
        }

        private float CalculateOutflowQuantity(){
            if (_outflowDirections.Count == 0)
                return 0f;

            if (_outflowDirections.Contains(TileDirection.DownDirection))
                return k_WaterAmountPerBlock;

            // A gated cell (e.g. WaterGate) acts as a valve on what's arriving, not a leak rate off
            // its own stored level — it releases ratio * last tick's inflow, not ratio * _waterAmount.
            // If nothing is arriving right now, fall back to draining any backed-up water that's
            // already sitting here (at the same ratio) instead of leaving it stuck forever.
            // Everything else keeps the original "leak a fraction of what I'm holding" behavior.
            float supply = _isSetFlow
                ? (_inflowQuantity > 0f ? _inflowQuantity : _waterAmount)
                : _waterAmount;

            // Total out flow should decrease when there are more tiles to flow to
            float raw = (1f / _outflowDirections.Count) * _flowRatio * supply;

            raw = Mathf.Min(raw, _waterAmount);
            return raw < k_MinFlowAmount ? 0f : raw;
        }

        public void ApplyFlow(Dictionary<Vector3Int, WaterCell> waterData){ 
            float inflowSum = 0; 

            foreach (Vector3Int dir in _inflowDirections){
                if (!waterData.TryGetValue(_position + dir, out WaterCell neighbor))
                    continue;

                Vector3Int neighborToUs = -dir; 
                if (!neighbor._outflowDirections.Contains(neighborToUs))
                    continue;

                inflowSum += neighbor.GetOutflowQuantity();
            }

            _inflowQuantity = inflowSum;
                
            float totalOutflow = _outflowQuantity * _outflowDirections.Count;
            _pendingDelta = inflowSum - totalOutflow;
        }

        public void CommitFlow(){
            _waterAmount = Mathf.Max(_waterAmount + _pendingDelta, 0f);
            if (_waterAmount <= k_MinimumWater)
                _waterAmount = 0f; // snap dust to exactly zero
            _pendingDelta = 0f;
        }
    }
} 
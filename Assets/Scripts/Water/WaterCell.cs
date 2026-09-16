using System.Collections.Generic;
using UnityEngine;
using Hydrosphere.Utility;

namespace Hydrosphere.Water
{
    public class WaterCell {
        private Vector3Int _position;
        [SerializeField] private float _waterAmount;
        [SerializeField] private HashSet<Vector3Int> _inflowDirections = new HashSet<Vector3Int>();
        [SerializeField] private HashSet<Vector3Int> _outflowDirections = new HashSet<Vector3Int>();   
        [SerializeField] private float _flowRatio = 1f;     
        
        [SerializeField] private float _inflowQuantity;
        private Dictionary<Vector3Int, float> _outflowByDirection = new Dictionary<Vector3Int, float>();

        [SerializeField] private bool _isSetFlow = false; 
        private float _pendingDelta = 0f;

        public WaterCell(Vector3Int position, float? waterAmount = null){
            _position = position; 
            _waterAmount = waterAmount ?? WaterCellConfig.WaterAmountPerBlock;   
        }

        // Get and set values
        public Vector3Int GetPosition() => _position;
        public float GetWaterAmount() => _waterAmount;
        
        public void AddWaterAmount(float amount){ 
            if (amount < 0) return; 
            _waterAmount += amount; 
        }

        // Might merge this guy with just add water later on
        public void ReduceWaterAmount(float amount){ 
            if (amount > 0) return; 
            _waterAmount -= amount; 
        }

        public void SetWaterAmount(float amount){
            _waterAmount = Mathf.Max(0f, amount);
        }
        
        public HashSet<Vector3Int> GetInflowDirections() => _inflowDirections;
        public float GetInflowQuantity() => _inflowQuantity;
        
        public IEnumerable<Vector3Int> GetInflowSourcePositions(){ 
            foreach (Vector3Int dir in _inflowDirections)
                yield return _position + dir; 
        }

        public float GetOutflowQuantity(){
            float total = 0f;
            foreach (float amount in _outflowByDirection.Values)
                total += amount;
            return total;
        }  

        public float GetOutflowTo(Vector3Int direction)
        {
            return _outflowByDirection.TryGetValue(direction, out float amount) ? amount : 0f;
        }

        public bool HasOutflow() => (_outflowDirections.Count > 0);

        public void ScaleOutflowTo(Vector3Int direction, float scale)
        {
            if (_outflowByDirection.TryGetValue(direction, out float amount))
                _outflowByDirection[direction] = amount * scale;
        }

        public bool IsEmpty() => _waterAmount <= WaterCellConfig.MinimumWater;
        public bool CanSpread() => _waterAmount > WaterCellConfig.MinFlowAmount;

        public void SetLimitWaterFlow(float waterFlowRatio, Vector3Int outflowDirection){ 
            _flowRatio = waterFlowRatio; 
            _isSetFlow = true; 
            _outflowDirections.Clear();
            _outflowDirections.Add(outflowDirection); 
        }

        public void RemoveLimitWaterFlow(){ 
            _flowRatio = 1f; 
            _isSetFlow = false; 
        }

        public void CalculateFlow(Dictionary<Vector3Int, WaterCell> waterData){
            if (!_isSetFlow)                
                _outflowDirections.Clear();
        
            _inflowDirections.Clear();
            _outflowByDirection.Clear();

            // Downward flow
            Vector3Int downDir = TileDirection.DownDirection;
            Vector3Int downPos = _position + downDir;

            if (!_isSetFlow && waterData.TryGetValue(downPos, out WaterCell below))
            {
                if (below.GetWaterAmount() < WaterCellConfig.WaterAmountPerBlock && CanSpread()) {
                    float availableRoom = WaterCellConfig.WaterAmountPerBlock - below.GetWaterAmount();
                    float amount = Mathf.Min(_waterAmount, availableRoom) * WaterCellConfig.VerticalFlowRatio;

                    if (amount >= WaterCellConfig.MinFlowAmount)
                    {
                        _outflowDirections.Add(downDir);
                        _outflowByDirection[downDir] = amount;
                    }
                }
            }

            // Horizontal flow
            foreach (Vector3Int dir in TileDirection.HorizontalDirections){
                if (!waterData.TryGetValue(_position + dir, out WaterCell neighbor))
                    continue;

                float difference = _waterAmount - neighbor.GetWaterAmount();

                if (difference < -WaterCellConfig.WaterLevelEpsilon){
                    if (_isSetFlow && _outflowDirections.Contains(dir))
                        continue;

                    _inflowDirections.Add(dir);
                    continue;
                }

                if (_isSetFlow && !_outflowDirections.Contains(dir))
                    continue;
                
                if (difference <= WaterCellConfig.WaterLevelEpsilon)
                    continue;

                float amount = difference * WaterCellConfig.HorizontalFlowRatio * _flowRatio;
                amount = Mathf.Min(amount, _waterAmount);

                if (amount >= WaterCellConfig.MinFlowAmount){
                    _outflowDirections.Add(dir);
                    _outflowByDirection[dir] = amount;
                }   
            }
            
            float totalOutflow = GetOutflowQuantity(); 

            if (totalOutflow > _waterAmount) {
                float scale = _waterAmount / totalOutflow; 
                List<Vector3Int> directions = new List<Vector3Int>(_outflowByDirection.Keys);

                foreach (Vector3Int dir in directions) { 
                    _outflowByDirection[dir] *= scale; 
                }
            }
        }

        public void ApplyFlow(Dictionary<Vector3Int, WaterCell> waterData){ 
            float inflowSum = 0; 

            foreach (Vector3Int dir in _inflowDirections){
                Vector3Int neighborPos = _position + dir; 
                if (!waterData.TryGetValue(neighborPos, out WaterCell neighbor))
                    continue;

                float incoming = neighbor.GetOutflowTo(-dir); 
                if (incoming > 0f) 
                    inflowSum += incoming; 
            }

            Vector3Int upDir = TileDirection.UpDirection;
            if (waterData.TryGetValue(_position + upDir, out WaterCell above)) {
                float incoming = above.GetOutflowTo(-upDir);
                if (incoming > 0f) 
                    inflowSum += incoming;    
            }

            _inflowQuantity = inflowSum;  
            float totalOutflow = GetOutflowQuantity(); 
            _pendingDelta = inflowSum - totalOutflow;
        }

        public bool CommitFlow(){
            float previousAmount = _waterAmount; 

            _waterAmount = Mathf.Max(_waterAmount + _pendingDelta, 0f);
            if (_waterAmount <= WaterCellConfig.MinimumWater)
                _waterAmount = 0f; 
            _pendingDelta = 0f;

            return !Mathf.Approximately(previousAmount, _waterAmount);
        }
    }
}
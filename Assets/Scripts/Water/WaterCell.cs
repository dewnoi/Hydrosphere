using System.Collections.Generic;
using UnityEngine;
using Hydrosphere.Utility;
using Hydrosphere.GridSystem;

namespace Hydrosphere.Water
{
    public class WaterCell {
        // Assuming 1 is *full* for one exact tile
        //and more than 1 means overflow
        private const float k_WaterAmountPerBlock = 1;
        private const float k_MinimumWater = 0.0001f; 
        // Assume that each spread only take half of the current water amount at most
        private const float k_MinFlowAmount = 0.0f;
        private const float k_HorizontalFlowRatio = 0.25f;
        private const float k_VerticalFlowRatio = 0.9f;
        private const float k_WaterLevelEpsilon = 0.01f; 

        private Vector3Int _position;
        [SerializeField] private float _waterAmount;
        // 1 = pure 0 = contaminate
        [SerializeField] private float _quality = 1f;
        [SerializeField] private HashSet<Vector3Int> _inflowDirections = new HashSet<Vector3Int>();
        [SerializeField] private HashSet<Vector3Int> _outflowDirections = new HashSet<Vector3Int>();   
        [SerializeField] private float _flowRatio = 1f;     
        
        [SerializeField] private float _inflowQuantity;
        private Dictionary<Vector3Int, float> _outflowByDirection = new Dictionary<Vector3Int, float>();

        
        [SerializeField] private bool _isSetFlow = false; 
        private float _pendingDelta = 0f;

        public WaterCell(Vector3Int position, float waterAmount = k_WaterAmountPerBlock){
            _position = position; 
            _waterAmount = waterAmount;  
        }

        // Finds the water in a neighboring cell. Fails for empty space and dry ground,
        // so water only flows between cells that already hold water, like before.
        private static bool TryGetWater(IReadOnlyDictionary<Vector3Int, GridCell> cells, Vector3Int position, out WaterCell water)
        {
            if (cells.TryGetValue(position, out GridCell cell) && cell.HasWater)
            {
                water = cell.Water;
                return true;
            }

            water = null;
            return false;
        }

        // Get and set values
        public Vector3Int GetPosition() => _position;
        public float GetWaterAmount() => _waterAmount;
        public float GetQuality() => _quality;

        // add only amount and keep the current quality.
        public float AddWaterAmount(float amount) => AddWaterAmount(amount, _quality);

        // Returns how much was actually added, blend incomingQuality into current quality
        public float AddWaterAmount(float amount, float incomingQuality)
        {
            if (amount <= 0f) return 0f;

            float accepted = Mathf.Min(amount, 1 - _waterAmount);
            if (accepted <= 0f) return 0f;

            _quality = (_waterAmount * _quality + accepted * incomingQuality) / (_waterAmount + accepted);
            _waterAmount += accepted;
            return accepted;
        }

        // Returns how much was actually removed.
        public float ReduceWaterAmount(float amount)
        {
            if (amount <= 0f) return 0f;

            float removed = Mathf.Min(amount, _waterAmount);
            _waterAmount -= removed;

            if (_waterAmount <= k_MinimumWater)
                _waterAmount = 0f;

            return removed;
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
            return _outflowByDirection.TryGetValue(
                direction,
                out float amount)
                ? amount
                : 0f;
        }

        public void ScaleOutflowTo(Vector3Int direction, float scale)
        {
            if (_outflowByDirection.TryGetValue(direction, out float amount))
                _outflowByDirection[direction] = amount * scale;
        }

        public bool IsEmpty() => _waterAmount <= k_MinimumWater;
        public bool CanSpread() => _waterAmount > k_MinFlowAmount;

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

        public void CalculateFlow(IReadOnlyDictionary<Vector3Int, GridCell> cells)
        {

            if (!_isSetFlow)                
                _outflowDirections.Clear();
        
            _inflowDirections.Clear();
            _outflowByDirection.Clear();

            // Downward flow
            Vector3Int downDir = TileDirection.DownDirection;
            Vector3Int downPos = _position + downDir;

            if (!_isSetFlow &&
                TryGetWater(cells, downPos, out WaterCell below))
            {
                // Prefer gravity if there is room below.
                if (below.GetWaterAmount() < k_WaterAmountPerBlock && CanSpread()) {
                    float availableRoom = k_WaterAmountPerBlock - below.GetWaterAmount();

                    float amount = Mathf.Min(_waterAmount, availableRoom) * k_VerticalFlowRatio;

                    if (amount >= k_MinFlowAmount)
                    {
                        _outflowDirections.Add(downDir);
                        _outflowByDirection[downDir] = amount;
                    }
                }
            }

            // Horizontal flow
            foreach (Vector3Int dir in TileDirection.HorizontalDirections){
                if (!TryGetWater(cells, _position + dir, out WaterCell neighbor))
                    continue;

                float difference = _waterAmount - neighbor.GetWaterAmount();

                // Neighbor has more water -> possible inflow.
                if (difference < -k_WaterLevelEpsilon){
                    // A gated cell is one-way
                    if (_isSetFlow && _outflowDirections.Contains(dir))
                        continue;

                    _inflowDirections.Add(dir);
                    continue;
                }

                // Current cell has more water -> possible outflow.
                if (_isSetFlow && !_outflowDirections.Contains(dir))
                    continue;
                
                if (difference <= k_WaterLevelEpsilon)
                    continue;

                float amount = difference * k_HorizontalFlowRatio * _flowRatio;

                amount = Mathf.Min(amount, _waterAmount);

                if (amount >= k_MinFlowAmount){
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

        public void ApplyFlow(IReadOnlyDictionary<Vector3Int, GridCell> cells)
        { 
            float inflowSum = 0; 

            foreach (Vector3Int dir in _inflowDirections){
                Vector3Int neighborPos = _position + dir; 
                if (!TryGetWater(cells, neighborPos, out WaterCell neighbor))
                    continue;

                Vector3Int neighborToUs = -dir; 
                
                float incoming = neighbor.GetOutflowTo(neighborToUs); 

                if (incoming > 0f) 
                    inflowSum += incoming; 
            }

            Vector3Int upDir = TileDirection.UpDirection;
            Vector3Int abovePos = _position + upDir;

            if (TryGetWater(cells, abovePos, out WaterCell above)) {
                Vector3Int aboveToUs = -upDir; 

                float incoming = above.GetOutflowTo(aboveToUs);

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
            if (_waterAmount <= k_MinimumWater)
                _waterAmount = 0f; // snap dust to exactly zero
            _pendingDelta = 0f;

            return !Mathf.Approximately(previousAmount, _waterAmount);
        }
    }
} 
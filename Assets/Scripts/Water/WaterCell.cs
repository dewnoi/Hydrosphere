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
<<<<<<< HEAD
<<<<<<< HEAD
        private const float k_MinimumWater = 0.0001f; 
        // Assume that each spread only take half of the current water amount at most
        private const float k_MinFlowAmount = 0.0f;
        private const float k_MaxFlowPerBlockMultiplier = 1.05f; 
        private const float k_HorizontalFlowRatio = 0.25f;
        private const float k_VerticalFlowRatio = 0.9f;
        private const float k_WaterLevelEpsilon = 0.01f; 
=======
        private const float k_MinimumWater = 0.01f; 
        // Assume that each spread only take half of the current water amount at most
        private const float k_MaxFlowRatio = 0.9f;
        private const float k_MinFlowAmount = 0.05f;
>>>>>>> c2fe81e (feat: Inflow and outflow water spread system)
=======
        private const float k_MinimumWater = 0.0005f; 
        // Assume that each spread only take half of the current water amount at most
        private const float k_MaxFlowRatio = 0.9f;
        private const float k_MinFlowAmount = 0.01f;
>>>>>>> 819b484 (config:  More stable water flow?)

        private Vector3Int _position;
        [SerializeField] private float _waterAmount;
        [SerializeField] private HashSet<Vector3Int> _inflowDirections = new HashSet<Vector3Int>();
        [SerializeField] private HashSet<Vector3Int> _outflowDirections = new HashSet<Vector3Int>();   
<<<<<<< HEAD
        [SerializeField] private float _flowRatio = 1f;     
        
        [SerializeField] private float _inflowQuantity;
        private Dictionary<Vector3Int, float> _outflowByDirection = new Dictionary<Vector3Int, float>();

        
=======
        [SerializeField] private float _flowRatio = k_MaxFlowRatio;     
        [SerializeField] private float _inflowQuantity = 0;
        [SerializeField] private float _outflowQuantity = 0; 
>>>>>>> c2fe81e (feat: Inflow and outflow water spread system)
        [SerializeField] private bool _isSetFlow = false; 
        private float _pendingDelta = 0f;

        public WaterCell(Vector3Int position, float waterAmount = k_WaterAmountPerBlock){
            _position = position; 
            _waterAmount = waterAmount;   
            
        }

        // Get and set values
        public Vector3Int GetPosition() => _position;
        public float GetWaterAmount() => _waterAmount;
<<<<<<< HEAD
        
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
=======
        public void SetWaterAmount(float amount) => _waterAmount = amount;
        public HashSet<Vector3Int> GetInflowDirections() => _inflowDirections;
        public float GetInflowQuantity() => _inflowQuantity;
        public float GetOutflowQuantity() => _outflowQuantity;    
        public bool IsEmpty() => _waterAmount <= k_MinimumWater;
        public bool CanSpread() => _waterAmount >= k_MinFlowAmount;
>>>>>>> c2fe81e (feat: Inflow and outflow water spread system)

        public void SetLimitWaterFlow(float waterFlowRatio, Vector3Int outflowDirection){ 
            _flowRatio = waterFlowRatio; 
            _isSetFlow = true; 

            _outflowDirections.Clear();

            _outflowDirections.Add(outflowDirection); 
        }

        public void RemoveLimitWaterFlow(){ 
<<<<<<< HEAD
            _flowRatio = 1f; 
            _isSetFlow = false; 
        }

=======
            _flowRatio = k_MaxFlowRatio; 
            _isSetFlow = false; 
        }
>>>>>>> c2fe81e (feat: Inflow and outflow water spread system)
        public void CalculateFlow(Dictionary<Vector3Int, WaterCell> waterData){

            if (!_isSetFlow)                
                _outflowDirections.Clear();
        
            _inflowDirections.Clear();
<<<<<<< HEAD
            _outflowByDirection.Clear();

            // Downward flow
            Vector3Int downDir = TileDirection.DownDirection;
            Vector3Int downPos = _position + downDir;

            if (!_isSetFlow &&
                waterData.TryGetValue(downPos, out WaterCell below))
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
=======

            // if there was cell above
            bool hasBelow = waterData.TryGetValue(_position + TileDirection.DownDirection, out WaterCell below);
            bool belowHasRoom = hasBelow && below.GetWaterAmount() <= k_WaterAmountPerBlock;
            
            if (waterData.TryGetValue(TileDirection.UpDirection + _position, out WaterCell above))
                _inflowDirections.Add(TileDirection.UpDirection);

            // if there was cells below
            if (!_isSetFlow && belowHasRoom && CanSpread())
                _outflowDirections.Add(TileDirection.DownDirection);
            
>>>>>>> c2fe81e (feat: Inflow and outflow water spread system)
            foreach (Vector3Int dir in TileDirection.HorizontalDirections){
                if (!waterData.TryGetValue(_position + dir, out WaterCell neighbor))
                    continue;

<<<<<<< HEAD
                float difference = _waterAmount - neighbor.GetWaterAmount();

                // Neighbor has more water -> possible inflow.
                if (difference < -k_WaterLevelEpsilon){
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
=======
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
            
            // Total out flow should decrease when there are more tiles to flow to
            float raw = _outflowDirections.Contains(TileDirection.DownDirection)
                ? k_WaterAmountPerBlock
                : (1f / _outflowDirections.Count) * _flowRatio * _waterAmount;

            raw = Mathf.Min(raw, _waterAmount);
            return raw < k_MinFlowAmount ? 0f : raw;
>>>>>>> c2fe81e (feat: Inflow and outflow water spread system)
        }

        public void ApplyFlow(Dictionary<Vector3Int, WaterCell> waterData){ 
            float inflowSum = 0; 

            foreach (Vector3Int dir in _inflowDirections){
<<<<<<< HEAD
                Vector3Int neighborPos = _position + dir; 
                if (!waterData.TryGetValue(neighborPos, out WaterCell neighbor))
                    continue;

                Vector3Int neighborToUs = -dir; 
                
                float incoming = neighbor.GetOutflowTo(neighborToUs); 

                if (incoming > 0f) 
                    inflowSum += incoming; 
            }

            Vector3Int upDir = TileDirection.UpDirection;
            Vector3Int abovePos = _position + upDir;

            if (waterData.TryGetValue(abovePos, out WaterCell above)) {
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

=======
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
>>>>>>> c2fe81e (feat: Inflow and outflow water spread system)
            _waterAmount = Mathf.Max(_waterAmount + _pendingDelta, 0f);
            if (_waterAmount <= k_MinimumWater)
                _waterAmount = 0f; // snap dust to exactly zero
            _pendingDelta = 0f;
<<<<<<< HEAD

            return !Mathf.Approximately(previousAmount, _waterAmount);
=======
>>>>>>> c2fe81e (feat: Inflow and outflow water spread system)
        }
    }
} 
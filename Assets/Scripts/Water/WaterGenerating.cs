using System.Collections.Generic;
using UnityEngine;

using Hydrosphere.Water; 
using Hydrosphere.Tilemaps;
using Hydrosphere.Utility; 
using Hydrosphere.Calendar;
using Hydrosphere.GridSystem;

public class WaterGenerating : MonoBehaviour {
    // Predefine values
    private const int k_MaxSpread = 128;
    private const int k_DefaultSpreadIntervalMinutes = 1;
    [Header("Dependecies")]
    [Tooltip("Game minutes between spread ticks, follows TimeManager so fast forward speeds it up.")]
    [Min(1)]
    [SerializeField] private int _spreadIntervalMinutes = k_DefaultSpreadIntervalMinutes; 
    [SerializeField] private int _maxSpreadPerTick = k_MaxSpread;

    public int SpreadIntervalMinutes => _spreadIntervalMinutes; 
    public int MaxSpreadPerTick => _maxSpreadPerTick;
    [SerializeField] private int _subStepsPerTick = 1;

    public WaterManager WaterManager;
    private static TileManager TileManager => TileManager.Instance;

    private bool _isSpreading = false; 
    private int _minutesSinceSpread = 0; 

    private bool _hasStarted = false;

    // Tracks the current edge where water is expanding from
    private Queue<Vector3Int> _frontier = new Queue<Vector3Int>();
    private HashSet<Vector3Int> _visited = new HashSet<Vector3Int>();
    private HashSet<Vector3Int> _queued = new HashSet<Vector3Int>(); 
    
    // Enqueue a cell if it isn't already queued in the frontier
    private void Requeue(Vector3Int pos){ 
        if (_queued.Add(pos))
            _frontier.Enqueue(pos); 
    }

    // **Functions**
    // Run when object was created
    public void EnableWaterGenerate() {
        // get initialize bound tile
        // for each new iteration/tick, we will get tiles from frontier which update constantly instead
        
        // Reset tile every time this was activate 
        if(!WaterManager.IsWaterFlow){
            InitializeWaterFrontier();
            if (_frontier.Count == 0) return; 

            WaterManager.IsWaterFlow = true; 
            _minutesSinceSpread = 0; 
            _isSpreading = true; 
        }
    }

    public void DisableWaterGenerate(){
        if (_isSpreading) StopSpreading();
    }

    // Puts the water at position and every wet cell next to it (sides, above, below) back in the queue,
    // and starts spreading again if it had stopped. WaterManager calls this whenever water, ground
    // or a structure changes, so water that had settled notices the change.
    public void RequeueCell(Vector3Int position)
    {
        RequeueIfWet(position);

        foreach (Vector3Int dir in TileDirection.HorizontalDirections)
            RequeueIfWet(position + dir);

        RequeueIfWet(position + TileDirection.UpDirection);
        RequeueIfWet(position + TileDirection.DownDirection);

        if (!_isSpreading)
        {
            WaterManager.IsWaterFlow = true;
            _minutesSinceSpread = 0;
            _isSpreading = true;
        }
    }

    private void RequeueIfWet(Vector3Int position)
    {
        if (WaterManager.GetWaterCell(position) != null)
            Requeue(position);
    }

    // Re-subscribe time manager when enable
    private void OnEnable()
        {
            if (_hasStarted)
            {
                SubscribeToTime();
            }
        }

    // First attempt subscribe time manager
    private void Start(){
        _hasStarted = true;
        SubscribeToTime();
    }

    private void OnDisable(){ 
        if (TimeManager.Instance != null)
            TimeManager.Instance.OnMinuteChanged -= HandleMinuteChanged;

        DisableWaterGenerate();
    }

    // Subscribe time manager method
    private void SubscribeToTime(){
        if (TimeManager.Instance == null){
            Debug.LogError("[WaterGenerating] No TimeManager in scene, water can't spread.", this);
            return;
        }

        TimeManager.Instance.OnMinuteChanged -= HandleMinuteChanged;
        TimeManager.Instance.OnMinuteChanged += HandleMinuteChanged;
    }

    private void StopSpreading(){ 
        _isSpreading = false;
        // WaterManager can be gone first when the scene unloads
        if (WaterManager != null)
            WaterManager.IsWaterFlow = false; 
    }

    private void InitializeWaterFrontier() {
        _frontier.Clear();
        _queued.Clear();

        // Start from the edges of every body of water; the middle has nowhere new to flow
        foreach (Vector3Int pos in WaterManager.GetWaterBoundCells()){ 
            _frontier.Enqueue(pos);
            _queued.Add(pos);
        }
    
    }

    // Called every game minute while enabled
    private void HandleMinuteChanged(){
        if (!_isSpreading) return; 

        _minutesSinceSpread++; 
        if (_minutesSinceSpread < _spreadIntervalMinutes) return; 
        _minutesSinceSpread = 0; 

        for (int i = 0; i < _subStepsPerTick && _frontier.Count > 0; i++)
            SpreadWaterTick();

        if (_frontier.Count == 0)
            StopSpreading();
    }

    private void SpreadWaterTick(){ 
        /* 
        The main spreading water function.
        The function will get all water tile exist and run a loop to check
        if any tile can be spread.
        */
        int processedThisTick = 0; 
        _visited.Clear();
        var batch = new List<Vector3Int>(); 

        // Process only the current batch of _frontier cells
        while (_frontier.Count > 0 && processedThisTick < _maxSpreadPerTick){
            Vector3Int current = _frontier.Dequeue();

            _queued.Remove(current); 

            if (!_visited.Add(current)) continue; 

            batch.Add(current); 
            processedThisTick++; 

            // Determine spreads
            GridCell currentCell = WaterManager.GetWaterCell(current);
            bool hasEnoughToSpread = currentCell == null || currentCell.HasWater;
            if (!hasEnoughToSpread)
                continue; 

            Vector3Int downCell = current + TileDirection.DownDirection; 
            if (CanSpreadTo(downCell)){ 
                _visited.Add(downCell); 
                batch.Add(downCell);                
                // Not spread laterally if falling down 
                continue;
            }

            foreach (Vector3Int dir in TileDirection.HorizontalDirections){
                Vector3Int neighbor = current + dir; 
                if (CanSpreadTo(neighbor) && _visited.Add(neighbor))
                batch.Add(neighbor);            
            }
        } 

        // Update tiles as batch
        List<Vector3Int> stillWet = WaterManager.UpdateWaterTiles(batch);
        // Add back to check spread
        foreach(Vector3Int pos in stillWet){ 
            GridCell cell = WaterManager.GetWaterCell(pos);

            if (cell == null) 
                continue; 

            Requeue(pos);    

            foreach (Vector3Int dir in TileDirection.HorizontalDirections){
                Vector3Int neighborPos = dir + pos; 
                if (WaterManager.GetWaterCell(neighborPos) != null)    
                    Requeue(neighborPos);    
            }

            Vector3Int above = pos + TileDirection.UpDirection; 
            Vector3Int below = pos + TileDirection.DownDirection; 

            if (WaterManager.GetWaterCell(above) != null)
                Requeue(above);

            if (WaterManager.GetWaterCell(below) != null)
                Requeue(below);
        }
    }

    private bool CanSpreadTo(Vector3Int cell){
        // Water can't go below the ground level (into bedrock)
        if (cell.z < TileManager.GroundElevation) return false;

        // Water stays inside the map; past the edge there is no ground, so it would fall and spread forever
        if (!GridManager.Instance.IsInsideMap(new Vector2Int(cell.x, cell.y))) return false;

        // Structures keep water out of the cell they stand in (except ones built for water, like WaterGate)
        if (GridManager.Instance.BlocksWater(cell)) return false;

        // Water only spreads into empty space, not into cells that already hold water or ground
        if (GridManager.Instance.TryGetCell(cell, out GridCell gridCell) && !gridCell.IsEmpty)
            return false;

        return true;
    }
}
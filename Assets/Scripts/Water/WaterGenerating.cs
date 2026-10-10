using System.Collections.Generic;
using UnityEngine;

using Hydrosphere.Water; 
using Hydrosphere.Tilemaps;
using Hydrosphere.Utility; 
using Hydrosphere.Calendar;

public class WaterGenerating : MonoBehaviour {
    // Predefine values
    private const int k_MaxSpread = 128;
    private const int k_DefaultSpreadIntervalMinutes = 1;
    private const int k_MinWorldLevel = 0;
    [Header("Dependecies")]
    [Tooltip("Game minutes between spread ticks, follows TimeManager so fast forward speeds it up.")]
    [Min(1)]
    [SerializeField] private int _spreadIntervalMinutes = k_DefaultSpreadIntervalMinutes; 
    [SerializeField] private int _maxSpreadPerTick = k_MaxSpread; 

    public int SpreadIntervalMinutes => _spreadIntervalMinutes; 
    public int MaxSpreadPerTick => _maxSpreadPerTick;
    [SerializeField] private int _subStepsPerTick = 1;

    public WaterManager WaterManager; 
    public TileManager TileManager; 

    private bool _isSpreading = false; 
    private int _minutesSinceSpread = 0; 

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
            if (TimeManager.Instance == null){
                Debug.LogError("[WaterGenerating] No TimeManager in scene, water can't spread.", this);
                return;
            }

            InitializeWaterFrontier();
            if (_frontier.Count == 0) return; 

            WaterManager.IsWaterFlow = true; 
            _minutesSinceSpread = 0; 
            TimeManager.Instance.OnMinuteChanged += HandleMinuteChanged;
            _isSpreading = true; 
        }
    }

    public void DisableWaterGenerate(){ 
        if (_isSpreading)
            StopSpreading();
    }

    // Stop listening when disabled, otherwise the clock keeps calling a disabled object
    private void OnDisable(){ 
        DisableWaterGenerate();
    }

    private void StopSpreading(){ 
        if (TimeManager.Instance != null)
            TimeManager.Instance.OnMinuteChanged -= HandleMinuteChanged;

        _isSpreading = false;
        // WaterManager can be gone first when the scene unloads
        if (WaterManager != null)
            WaterManager.IsWaterFlow = false; 
    }

    private void InitializeWaterFrontier() {
        _frontier.Clear();
        _queued.Clear();
        
        // Refresh bounds so existing tiles placed in the editor are found
        foreach (Vector3Int pos in TileManager.GetWaterBoundCells()){ 
            _frontier.Enqueue(pos);
            _queued.Add(pos);
        }
    
    }


    // Called once per game minute while water is flowing
    private void HandleMinuteChanged(){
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
            WaterCell currentCell = WaterManager.GetWaterCell(current);
            bool hasEnoughToSpread = currentCell == null || currentCell.CanSpread();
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
            WaterCell cell = WaterManager.GetWaterCell(pos);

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
        // Limit the world depth
        if (cell.z < k_MinWorldLevel) return false;

        // Already water/grid exist
        if (TileManager.TileExist(cell)) return false; 

        return true; 

    }
}
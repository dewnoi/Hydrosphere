using System.Collections;
using System.Collections.Generic;
using UnityEngine;

using Hydrosphere.Water; 
using Hydrosphere.Tilemaps;
using Hydrosphere.Utility; 

public class WaterGenerating : MonoBehaviour {
    // Predefine values
    private const int k_MaxSpread = 128;
    private const float k_MaxInterval = 0.5f;
    
    [Header("Dependecies")]
    [SerializeField] private float _spreadInterval = k_MaxInterval; 
    [SerializeField] private int _maxSpreadPerTick = k_MaxSpread; 

    public float SpreadInterval => _spreadInterval; 
    public int MaxSpreadPerTick => _maxSpreadPerTick;
    [SerializeField] private int _subStepsPerTick = 1;

    public WaterManager WaterManager; 
    public TileManager TileManager; 

    /*
    Coroutine is similar to Update() but with more freely time manipulation
    This allow us to run codes within some interval of time instead of frame by frame. 
    */
    private Coroutine spreadRoutine; 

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
    public void Enable() {
        // get initialize bound tile
        // for each new iteration/tick, we will get tiles from frontier which update constantly instead
        
        // Reset tile every time this was activate 
        if(!WaterManager.IsWaterFlow){
            InitializeWaterFrontier();
            WaterManager.IsWaterFlow = true; 
            spreadRoutine = StartCoroutine(SpreadLoop());
        }
    }

    public void Disable(){ 
        if (spreadRoutine != null)
            StopCoroutine(spreadRoutine);
    }

    private void InitializeWaterFrontier() {
        _frontier.Clear();
        _queued.Clear();
        
        // Refresh bounds so existing tiles placed in the editor are found
        foreach (Vector3Int pos in TileManager.GetWaterBoundCells()){ 
            _frontier.Enqueue(pos);
        }
    
    }


    // Coroutine function
    private IEnumerator SpreadLoop(){
        var wait = new WaitForSeconds(_spreadInterval);
        // Loop update water terrain
        while(_frontier.Count > 0){
            yield return wait; 
            for (int i = 0; i < _subStepsPerTick && _frontier.Count > 0; i++)
                SpreadWaterTick();
        }
        WaterManager.IsWaterFlow = false;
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

        // Includes neighbor
        var expanded = new HashSet<Vector3Int>(batch);
        foreach (var pos in batch) { 
            foreach (var dir in TileDirection.HorizontalDirections)
                if (WaterManager.GetWaterCell(pos + dir) != null) expanded.Add(pos + dir);
            if (WaterManager.GetWaterCell(pos + TileDirection.UpDirection) != null) expanded.Add(pos + TileDirection.UpDirection);
            if (WaterManager.GetWaterCell(pos + TileDirection.DownDirection) != null) expanded.Add(pos + TileDirection.DownDirection);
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
        if (cell.z < 0) return false;

        // Already water/grid exist
        if (TileManager.TileExist(cell)) return false; 

        return true; 

    }
}
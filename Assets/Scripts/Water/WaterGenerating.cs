using System.Collections;
using System.Collections.Generic;
using UnityEngine;

using Hydrosphere.Water; 
using Hydrosphere.Tilemaps;

using Hydrosphere.Water; 

public class WaterGenerating : MonoBehaviour {
    // Predefine values
    private const int k_MaxSpread = 100;
    private const float k_MaxInterval = 0.5f;
    // Distant to neighbors
<<<<<<< HEAD
    private static readonly Vector3Int[] _dir4 = new Vector3Int[] {
=======
    private static readonly Vector3Int[] Dir4 = new Vector3Int[] {
>>>>>>> 417220d (Refactor: Fix water class name and correcting Structure)
        Vector3Int.up,
        Vector3Int.down,
        Vector3Int.left,
        Vector3Int.right
    };

<<<<<<< HEAD
    public float SpreadInterval = k_MaxInterval; 
    public int MaxSpreadPerTick = k_MaxSpread; 
=======
    // Tilemaps
    public Tilemap GridTilemap;

    public float SpreadInterval = SPREAD_INTERVAL; 
    public int MaxSpreadPerTick = MAX_SPREAD; 

    public WaterManager WaterManager; 
>>>>>>> 417220d (Refactor: Fix water class name and correcting Structure)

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

    // **Funtions**
    // Run when object was created
    public void Enable() {
        // get initialize bound tile
        // for each new iteration/tick, we will get tiles from frontier which update constantly instead
        if(!WaterManager.IsWaterFlow){
            WaterManager.IsWaterFlow = true; 
            InitializeWaterFrontier();
            spreadRoutine = StartCoroutine(SpreadLoop());
        }
    }

    public void Disable(){ 
        if (spreadRoutine != null)
            StopCoroutine(spreadRoutine);
    }

    private void InitializeWaterFrontier() {
        _frontier.Clear();
        _visited.Clear();

        // Refresh bounds so existing tiles placed in the editor are found
<<<<<<< HEAD
        _visited =  TileManager.GetWaterBoundCells();

        foreach (Vector3Int pos in _visited){ 
            _frontier.Enqueue(pos);
=======
        visited =  WaterManager.GetWaterBoundCells();

        foreach (Vector3Int pos in visited){ 
            frontier.Enqueue(pos);
>>>>>>> 417220d (Refactor: Fix water class name and correcting Structure)
        }
    
    }


    // Coroutine function
<<<<<<< HEAD
    private IEnumerator SpreadLoop(){
        var wait = new WaitForSeconds(SpreadInterval);
        // Loop update water terrain
        while(_frontier.Count > 0){
=======
    private IEnumerator spreadLoop(){
        var wait = new WaitForSeconds(SpreadInterval);
        // Loop update water terrain
        while(spreadWaterTick()){
>>>>>>> 417220d (Refactor: Fix water class name and correcting Structure)
            yield return wait; 
            SpreadWaterTick();
        }
        WaterManager.IsWaterFlow = false;
    }

<<<<<<< HEAD
    private void SpreadWaterTick(){ 
=======
    private bool spreadWaterTick(){ 
>>>>>>> 417220d (Refactor: Fix water class name and correcting Structure)
        /* 
        The main spreading water function.
        The function will get all water tile exist and run a loop to check
        if any tile can be spread.
        */
        int spreadThisTick = 0; 
        int countToProcess = _frontier.Count; 
        Vector3Int[] directions = _dir4; 

<<<<<<< HEAD
        // Process only the current batch of _frontier cells
=======
        // No more water to flow
        if (countToProcess == 0)
            return false; 

        // Process only the current batch of frontier cells
>>>>>>> 417220d (Refactor: Fix water class name and correcting Structure)
        for (int i = 0; i < countToProcess; i++){ 
            // prevent too much changes at a time
            if(spreadThisTick >= MaxSpreadPerTick) break;

            Vector3Int current = _frontier.Dequeue();

            foreach(Vector3Int direction in directions){
                Vector3Int neighbor = current + direction;

<<<<<<< HEAD
                if(!_visited.Contains(neighbor) && CanSpreadTo(neighbor)){
                    _visited.Add(neighbor);

                    WaterManager.SetWaterTile(neighbor);
                    _frontier.Enqueue(neighbor);
=======
                if(!visited.Contains(neighbor) && canSpreadTo(neighbor)){
                    visited.Add(neighbor);

                    WaterManager.SetWaterTile(neighbor);
                    frontier.Enqueue(neighbor);
>>>>>>> 417220d (Refactor: Fix water class name and correcting Structure)
                    spreadThisTick++;
                }
            }
        }

        return true;
    }

<<<<<<< HEAD
    private bool CanSpreadTo(Vector3Int cell){
        // already has tile
        return !TileManager.TileExist(cell);

        
        // return  NotCollision(cell)
=======
    private bool canSpreadTo(Vector3Int cell){
        // already is a water tile 
        if (WaterManager.Get(cell))
            return false; 

        // else check whether the current position has no grid so it can spread
        return notCollision(GridTilemap, cell); 
>>>>>>> 417220d (Refactor: Fix water class name and correcting Structure)
    }

    // private bool NotCollision(Vector3Int cell){
    //     /*
    //     Check if the tile reached/underneath the grids
    //         Note: the placement of water and grid tiles have some little overlaps
    //         So whenever the water is a neighbor of the grid,
    //         It can be detected at reached
    //     */ 
    //     TileBase tile = tilemap.GetTile(cell); 
    //     // if (tile == null) return true;
    //     return tile == null; 

    //     /* 
    //     Check with collision value
    //         Note: This doesn't really need an implementation *yet*?
    //     */ 
    //     // Tile.ColliderType colliderType = tilemap.GetColliderType(cell);
    //     // return colliderType == Tile.ColliderType.None;
    // }
}
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

using Hydrosphere.Water; 

public class WaterGenerating : MonoBehaviour {
    // Predefine values
    private const int k_MaxSpread = 100;
    private const float k_MaxSpread = 0.5f;
    // Distant to neighbors
    private static readonly Vector3Int[] Dir4 = new Vector3Int[] {
        Vector3Int.up,
        Vector3Int.down,
        Vector3Int.left,
        Vector3Int.right
    };

    // Tilemaps
    public Tilemap GridTilemap;

    public float SpreadInterval = k_MaxSpread; 
    public int MaxSpreadPerTick = k_MaxSpread; 

    public WaterManager WaterManager; 

    /*
    Coroutine is similar to Update() but with more freely time manipulation
    This allow us to run codes within some interval of time instead of frame by frame. 
    */
    private Coroutine spreadRoutine; 

    // Tracks the current edge where water is expanding from
    private Queue<Vector3Int> frontier = new Queue<Vector3Int>();
    private HashSet<Vector3Int> visited = new HashSet<Vector3Int>();

    // **Funtions**
    // Run when object was created
    public void Enable() {
        // get initialize bound tile
        // for each new iteration/tick, we will get tiles from frontier which update constantly instead
        initializeWaterFrontier();
        spreadRoutine = StartCoroutine(spreadLoop());
    }

    public void Disable(){ 
        if (spreadRoutine != null)
            StopCoroutine(spreadRoutine);
    }

    private void initializeWaterFrontier() {
        frontier.Clear();
        visited.Clear();

        // Refresh bounds so existing tiles placed in the editor are found
        visited =  WaterManager.GetWaterBoundCells();

        foreach (Vector3Int pos in visited){ 
            frontier.Enqueue(pos);
        }
    
    }


    // Coroutine function
    private IEnumerator spreadLoop(){
        var wait = new WaitForSeconds(SpreadInterval);
        // Loop update water terrain
        while(spreadWaterTick()){
            yield return wait; 
        }
    }

    private bool spreadWaterTick(){ 
        /* 
        The main spreading water function.
        The function will get all water tile exist and run a loop to check
        if any tile can be spread.
        */
        int spreadThisTick = 0; 
        int countToProcess = frontier.Count; 
        Vector3Int[] directions = Dir4; 

        // No more water to flow
        if (countToProcess == 0)
            return false; 

        // Process only the current batch of frontier cells
        for (int i = 0; i < countToProcess; i++){ 
            // prevent too much changes at a time
            if(spreadThisTick >= MaxSpreadPerTick) break;

            Vector3Int current = frontier.Dequeue();

            foreach(Vector3Int direction in directions){
                Vector3Int neighbor = current + direction;

                if(!visited.Contains(neighbor) && canSpreadTo(neighbor)){
                    visited.Add(neighbor);

                    WaterManager.SetWaterTile(neighbor);
                    frontier.Enqueue(neighbor);
                    spreadThisTick++;
                }
            }
        }

        return true;
    }

    private bool canSpreadTo(Vector3Int cell){
        // already is a water tile 
        if (WaterManager.Get(cell) != null)
            return false; 

        // else check whether the current position has no grid so it can spread
        return notCollision(GridTilemap, cell); 
    }

    private bool notCollision(Tilemap tilemap, Vector3Int cell){
        /*
        Check if the tile reached/underneath the grids
            Note: the placement of water and grid tiles have some little overlaps
            So whenever the water is a neighbor of the grid,
            It can be detected at reached
        */ 
        TileBase tile = tilemap.GetTile(cell); 
        // if (tile == null) return true;
        return tile == null; 

        /* 
        Check with collision value
            Note: This doesn't really need an implementation *yet*?
        */ 
        // Tile.ColliderType colliderType = tilemap.GetColliderType(cell);
        // return colliderType == Tile.ColliderType.None;
    }

}
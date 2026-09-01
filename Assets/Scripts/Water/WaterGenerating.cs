using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

public class WaterGenerating : MonoBehaviour {
    // Predefine values
    private const int MAX_SPREAD = 100;
    private const float SPREAD_INTERVAL = 0.5f;
    // Distant to neighbors
    private static readonly Vector3Int[] Dir4 = new Vector3Int[] {
        new Vector3Int(0, 1, 0), //up
        new Vector3Int(0, -1, 0), // down
        new Vector3Int(-1, 0 , 0), // left
        new Vector3Int(1, 0, 0), //right 
    };

    // Tilemaps
    public Tilemap WaterTilemap;
    public Tilemap gridTilemap;

    // Tiles
    public Tile WaterTile; 

    public float SpreadInterval = SPREAD_INTERVAL; 
    public int MaxSpreadPerTick = MAX_SPREAD; 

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
    public void OnEnable() {
        // get initialize bound tile
        // for each new iteration/tick, we will get tiles from frontier which update constantly instead
        InitializeWaterFrontier();
        spreadRoutine = StartCoroutine(spreadLoop());
    }

    public void OnDisable(){ 
        if (spreadRoutine != null)
            StopCoroutine(spreadRoutine);
    }

    private void InitializeWaterFrontier() {
        frontier.Clear();
        visited.Clear();

        // Refresh bounds so existing tiles placed in the editor are found
        WaterTilemap.CompressBounds();
        BoundsInt bounds = WaterTilemap.cellBounds;

        foreach (Vector3Int pos in bounds.allPositionsWithin) {
            if (WaterTilemap.HasTile(pos)) {
                frontier.Enqueue(pos);
                visited.Add(pos);
            }
        }
    }


    // Coroutine function
    private IEnumerator spreadLoop(){
        var wait = new WaitForSeconds(SpreadInterval);
        // Loop update water terrain
        while(true){
            SpreadWaterTick();
            yield return wait; 
        }
    }

    private void SpreadWaterTick(){ 
        /* 
        The main spreading water function.
        The function will get all water tile exist and run a loop to check
        if any tile can be spread.
        */
        int spreadThisTick = 0; 
        int countToProcess = frontier.Count; 
        Vector3Int[] directions = Dir4; 

        // Process only the current batch of frontier cells
        for (int i = 0; i < countToProcess; i++){ 
            // prevent too much changes at a time
            if(spreadThisTick >= MaxSpreadPerTick) break;

            Vector3Int current = frontier.Dequeue();

            foreach(Vector3Int direction in directions){
                Vector3Int neighbor = current + direction;

                if(!visited.Contains(neighbor) && canSpreadTo(neighbor)){
                    visited.Add(neighbor);
                    WaterTilemap.SetTile(neighbor, WaterTile);
                    frontier.Enqueue(neighbor);
                    spreadThisTick++;
                }
            }
        }
    }

    private bool canSpreadTo(Vector3Int cell){
        // already is a water tile 
        if (WaterTilemap.GetTile(cell) != null)
            return false; 

        // else check whether the current position has no grid so it can spread
        return notCollision(gridTilemap, cell); 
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
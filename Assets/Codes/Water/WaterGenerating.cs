using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

public class WaterGenerating : MonoBehaviour {
    // Predefine values
    const int MAX_SPREAD = 10;
    const float SPREAD_INTERVAL = 0.5f;
    // Distant to neighbors
    private static readonly Vector3Int[] Dir4 = new Vector3Int[] {
        new Vector3Int(0, 1, 0), //up
        new Vector3Int(0, -1, 0), // down
        new Vector3Int(-1, 0 , 0), // left
        new Vector3Int(1, 0, 0), //right 
    };

    // Tilemaps
    public Tilemap waterTilemap;
    public Tilemap gridTilemap;

    // Tiles
    public Tile waterTile; 

    public float spreadInterval = SPREAD_INTERVAL; 
    public int maxSpreadPerTick = MAX_SPREAD; 

    /*
    Coroutine is similar to Update() but with more freely time manipulation
    This allow us to run codes within some interval of time instead of frame by frame. 
    */
    private Coroutine spreadRoutine; 

    // **Funtions**
    // Run when object was created
    private void OnEnable() {
        spreadRoutine = StartCoroutine(SpreadLoop());
    }

    private void OnDisable(){ 
        if (spreadRoutine != null)
            StopCoroutine(spreadRoutine);
    }

    // Coroutine function
    private IEnumerator SpreadLoop(){
        var wait = new WaitForSeconds(spreadInterval);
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
        List<Vector3Int> currentWaterCells = GetAllWaterCells(); 
        // Using set to avoid duplicate cells
        HashSet<Vector3Int> newWaterCells = new HashSet<Vector3Int>(); 

        Vector3Int[] directions = Dir4; 

        foreach(Vector3Int cell in currentWaterCells){ 
            foreach(Vector3Int direction in directions){
                // prevent too much changes at a time
                if(newWaterCells.Count >= maxSpreadPerTick) break;

                Vector3Int neighbor = cell + direction;

                if(CanSpreadTo(neighbor)){
                    newWaterCells.Add(neighbor);
                }
            }
        }

        // Add new water cells
        foreach(Vector3Int cell in newWaterCells){
            waterTilemap.SetTile(cell, waterTile);
        }
    }

    private bool CanSpreadTo(Vector3Int cell){
        // already is a water tile 
        if (waterTilemap.GetTile(cell) != null)
            return false; 

        // else check whether the current position has no grid so it can spread
        return NotCollision(gridTilemap, cell); 
    }

    private bool NotCollision(Tilemap tilemap, Vector3Int cell){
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

    // The method of getting water border tiles should be implemented 
    // later on, after  we have conclude how our world grid system work
    private List<Vector3Int> GetAllWaterCells() {
        List<Vector3Int> cells = new List<Vector3Int>();
        BoundsInt bounds = waterTilemap.cellBounds; 

        // Check all the values inside the cells iteratively
        foreach (Vector3Int position in bounds.allPositionsWithin){
            if(waterTilemap.GetTile(position) != null)
                cells.Add(position);
        }

        return cells; 
    }

}
using Hydrosphere.GridSystem;
using Hydrosphere.Utility;
using UnityEngine;

namespace Hydrosphere.Structures
{
    // Puts structures on the grid.
    public static class StructureSpawner
    {
        private const string k_SiteSuffix = " (site)";

        // The real structure
        public static void SpawnStructure(PlaceableOption option, Vector2Int cell, CardinalDirection facing)
        {
            GridManager grid = GridManager.Instance;

            GameObject instance = Object.Instantiate(option.prefab, grid.CellToStructurePosition(cell), Quaternion.identity);
            instance.name = option.data.StructureName;

            PlayerStructure playerStructure = instance.GetComponent<PlayerStructure>();
            if (playerStructure != null) playerStructure.SetFacingDirection(facing);

            Structure structure = instance.GetComponent<Structure>();
            structure.Initialize(option.data, cell);

            grid.Place(cell, structure.Size, instance);
        }

        public static void SpawnSite(PlaceableOption option, Vector2Int cell, CardinalDirection facing)
        {
            GridManager grid = GridManager.Instance;

            GameObject siteObject = new GameObject(option.data.StructureName + k_SiteSuffix);
            siteObject.transform.position = grid.CellToStructurePosition(cell);
            siteObject.AddComponent<SpriteRenderer>();

            ConstructionSite site = siteObject.AddComponent<ConstructionSite>();
            site.Setup(option, facing);
            site.Initialize(option.data, cell);

            grid.Place(cell, site.Size, siteObject);
        }
    }
}

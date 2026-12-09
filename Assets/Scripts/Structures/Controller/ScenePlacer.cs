using System.Collections.Generic;
using UnityEngine;
using Hydrosphere.GridSystem;
using Hydrosphere.Utility; 

namespace Hydrosphere.Structures
{
    /*  Start placing when press play. might be use for save system.
     */
    public class ScenePlacer : MonoBehaviour
    {
        [SerializeField] private GridManager _gridManager;
        [SerializeField] private List<PrePlacedEntry> _entries;

        private void Start()
        {
            if (_gridManager == null) _gridManager = GridManager.Instance;

            /*  We gave prioroties on object that place on exact coordinate.
             */
            PlaceFromEntries();
            PlaceDraggedStructures();
        }

        private void PlaceDraggedStructures()
        {
            /*  This method will scan for Structure that process a Marker (ScenePlacedStructure), find nearest grid and place on it via normal procedure.
             */
            foreach (ScenePlacedStructure marker in FindObjectsByType<ScenePlacedStructure>(FindObjectsSortMode.None))
            {
                Structure structure = marker.GetComponent<Structure>();
                StructureData data = structure.Data;

                if (data == null)
                {
                    Debug.LogWarning($"[ScenePlacer] {structure.name} has no StructureData.", structure);
                    continue;
                }

                Vector2Int cell = _gridManager.WorldToCell(structure.transform.position);

                if (!_gridManager.CanPlace(cell, data.Size, data.CanPlaceOnWater))
                {
                    Debug.LogWarning($"[ScenePlacer] {structure.name} at {cell} is overlapped.", structure);
                    continue;
                }

                // Placing with normal procedure.
                Place(structure, data, cell);
            }
        }

        private void Place( Structure structure, StructureData data, Vector2Int cell)
        {
            structure.transform.position = _gridManager.CellToStructurePosition(cell);
            structure.Initialize(data, cell);
            _gridManager.Place(cell, data.Size, structure.gameObject);
        }

        private void PlaceFromEntries()
        {
            /*  Use this when want to place Structure at exact coordinate.
             */
            foreach (PrePlacedEntry entry in _entries)
            {
                if (entry.prefab == null || entry.data == null) continue;

                if (!_gridManager.CanPlace(entry.position, entry.data.Size, entry.data.CanPlaceOnWater))
                {
                    Debug.LogWarning($"[ScenePlacer] Cannot place {entry.data.StructureName} at {entry.position}.");
                    continue;
                }

                Vector3 worldPos = _gridManager.CellToStructurePosition(entry.position);
                GameObject instance = Instantiate(entry.prefab, worldPos, Quaternion.identity);
                instance.name = entry.data.StructureName;

                Structure structure = instance.GetComponent<Structure>();

                Place(structure, entry.data, entry.position);
            }
        }
    }

    [System.Serializable]
    public struct PrePlacedEntry
    {
        public GameObject prefab;
        public StructureData data;
        public Vector2Int position;
    }
}

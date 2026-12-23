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

        // Added by LevelBootstrapper, placed on random free cells until world generation picks the spots
        private readonly List<StructureSpawn> _randomSpawns = new List<StructureSpawn>();

        private void Start()
        {
            if (_gridManager == null) _gridManager = GridManager.Instance;

            /*  We gave prioroties on object that place on exact coordinate.
             */
            PlaceFromEntries();
            PlaceDraggedStructures();
            PlaceRandomSpawns();
        }

        // Call before Start
        public void AddRandomSpawns(IEnumerable<StructureSpawn> spawns)
        {
            if (didStart) Debug.LogWarning("[ScenePlacer] AddRandomSpawns called after Start, ignored", this);
            
            foreach (StructureSpawn spawn in spawns)
                if (spawn != null) _randomSpawns.Add(spawn);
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

                Spawn(entry.prefab, entry.data, entry.position);
            }
        }

        private void PlaceRandomSpawns()
        {
            if (_randomSpawns.Count == 0) return;

            List<Vector2Int> cells = GetShuffledMapCells();

            foreach (StructureSpawn spawn in _randomSpawns)
            {
                if (spawn.Prefab == null || spawn.Data == null) continue;

                int placed = 0;
                foreach (Vector2Int cell in cells)
                {
                    if (placed >= spawn.Count) break;
                    if (!_gridManager.CanPlace(cell, spawn.Data.Size, spawn.Data.CanPlaceOnWater)) continue;

                    Spawn(spawn.Prefab, spawn.Data, cell);
                    placed++;
                }

                if (placed < spawn.Count)
                    Debug.LogWarning($"[ScenePlacer] Only found room for {placed} of {spawn.Count} {spawn.Data.StructureName}.");
            }
        }

        private List<Vector2Int> GetShuffledMapCells()
        {
            RectInt area = _gridManager.MapArea;
            List<Vector2Int> cells = new List<Vector2Int>();

            for (int x = area.xMin; x < area.xMax; x++)
                for (int y = area.yMin; y < area.yMax; y++)
                    cells.Add(new Vector2Int(x, y));

            for (int i = cells.Count - 1; i > 0; i--)
            {
                int j = Random.Range(0, i + 1);
                (cells[i], cells[j]) = (cells[j], cells[i]);
            }

            return cells;
        }

        private void Spawn(GameObject prefab, StructureData data, Vector2Int cell)
        {
            Vector3 worldPos = _gridManager.CellToStructurePosition(cell);
            GameObject instance = Instantiate(prefab, worldPos, Quaternion.identity);
            instance.name = data.StructureName;

            Place(instance.GetComponent<Structure>(), data, cell);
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

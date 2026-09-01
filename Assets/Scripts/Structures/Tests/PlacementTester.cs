// This file is just a quick test for grid stub

using UnityEngine;
namespace Hydrosphere.Structures

{
    public class PlacementTester : MonoBehaviour
    {
        [SerializeField] private GridManagerStub _gridManager;
        [SerializeField] private GameObject _treePrefab;
        [SerializeField] private StructureData _treeData;

        private void Start()
        {
            TryPlace(_treePrefab, _treeData, new Vector2Int(0, 0));
            TryPlace(_treePrefab, _treeData, new Vector2Int(0, 0));
            TryPlace(_treePrefab, _treeData, new Vector2Int(3, 3));
        }

        private void TryPlace(GameObject prefab, StructureData data, Vector2Int position)
        {
            if (!_gridManager.CanPlace(position, data.Size))
            {
                Debug.Log($"Cannot place at {position} — occupied or out of bounds");
                return;
            }

            _gridManager.Place(position, data.Size);

            GameObject instance = Instantiate(prefab);
            Structure structure = instance.GetComponent<Structure>();
            structure.Initialize(data, position);

            Debug.Log($"Placed {data.StructureName} at {position}");
        }
    }
}
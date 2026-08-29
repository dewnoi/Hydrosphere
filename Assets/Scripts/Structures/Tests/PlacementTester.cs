// This file is just a quick test for grid stub

using UnityEngine;
namespace WaterCity.Structures

{
    public class PlacementTester : MonoBehaviour
    {
        [SerializeField] private GridManagerStub gridManager;
        [SerializeField] private GameObject treePrefab;
        [SerializeField] private StructureData treeData;

        private void Start()
        {
            TryPlace(treePrefab, treeData, new Vector2Int(0, 0));
            TryPlace(treePrefab, treeData, new Vector2Int(0, 0));
            TryPlace(treePrefab, treeData, new Vector2Int(3, 3));
        }

        private void TryPlace(GameObject prefab, StructureData data, Vector2Int position)
        {
            if (!gridManager.CanPlace(position, data.Size))
            {
                Debug.Log($"Cannot place at {position} — occupied or out of bounds");
                return;
            }

            gridManager.Place(position, data.Size);

            GameObject instance = Instantiate(prefab);
            Structure structure = instance.GetComponent<Structure>();
            structure.Initialize(data, position);

            Debug.Log($"Placed {data.StructureName} at {position}");
        }
    }
}
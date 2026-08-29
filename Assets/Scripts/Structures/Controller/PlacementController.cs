// STC
// In this repo, pivot of sprite is bottom-left.
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace WaterCity.Structures
{
    [System.Serializable]
    public struct PlaceableOption
    {
        public GameObject prefab;
        public StructureData data;
    }

    public class PlacementController : MonoBehaviour
    {
        [SerializeField] private GridManagerStub GridManager;
        [SerializeField] private PlaceableOption[] Options;

        [SerializeField] private Color ValidColor = new Color(0f, 1f, 0f, 0.1f);
        [SerializeField] private Color InvalidColor = new Color(1f, 0f, 0f, 0.1f);
        [SerializeField] private Color FlowTileColor = new Color(1f, 1f, 1f, 0.1f);

        [SerializeField] private Sprite InflowTileSprite;
        [SerializeField] private Sprite OutflowTileSprite;

        private List<GameObject> FlowTileInstances = new List<GameObject>();


        private int SelectedIndex = 0;

        private GameObject PreviewInstance;
        private SpriteRenderer PreviewRenderer;

        private PlaceableOption CurrentOption => Options[SelectedIndex];

        private void Start()
        {
            SpawnPreview();
        }

        private void Update()
        {
            HandleSelectionInput();
            HandleRotationInput();
            UpdatePreview();

            if (Mouse.current.leftButton.wasPressedThisFrame)
            {
                TryPlaceAtMouse();
            }
        }

        private void HandleRotationInput()
        {
            //Press R to rotate
            //// NOTE: the Sprite have not implement rotate yet since it require drawing, you may test this using WaterGate object
            if (Keyboard.current.rKey.wasPressedThisFrame)
            {
                PlayerStructure playerStructure = PreviewInstance.GetComponent<PlayerStructure>();
                if (playerStructure != null)
                {
                    playerStructure.RotateClockwise();
                }
            }
        }

        private void HandleSelectionInput()
        {
            if (Keyboard.current.digit1Key.wasPressedThisFrame) SelectOption(1);
            if (Keyboard.current.digit2Key.wasPressedThisFrame) SelectOption(2);
        }

        private void SelectOption(int index)
        {
            //Cycle building options
            if (index == 1)
            {
                SelectedIndex = (SelectedIndex - 1 + Options.Length) % Options.Length;
            }
            else if (index == 2)
            {
                SelectedIndex = (SelectedIndex + 1) % Options.Length;
            }

            Destroy(PreviewInstance);
            SpawnPreview();
        }

        private void SpawnPreview()
        {
            PreviewInstance = Instantiate(CurrentOption.prefab);
            PreviewRenderer = PreviewInstance.GetComponent<SpriteRenderer>();

            PreviewRenderer.sprite = CurrentOption.data.Sprite;
            PreviewInstance.transform.localScale = new Vector3(CurrentOption.data.Size.x, CurrentOption.data.Size.y, 1f);
        }

        private void UpdateFlowTiles(Structure structure)
        {
            // Clear old flowtile first
            foreach (GameObject tile in FlowTileInstances)
            {
                Destroy(tile);
            }
            FlowTileInstances.Clear();

            //Check whether its IFLOW if so draw flowtile

            if (structure is IFlowConnector connector)
            {
                foreach (Vector2Int cell in connector.OutflowCells)
                {
                    SpawnFlowTile(cell, OutflowTileSprite);
                }

                foreach (Vector2Int cell in connector.InflowCells)
                {
                    SpawnFlowTile(cell, InflowTileSprite);
                }
            }
        }

        private void SpawnFlowTile(Vector2Int cell, Sprite sprite)
        {
            GameObject tile = new GameObject("FlowTile");
            SpriteRenderer renderer = tile.AddComponent<SpriteRenderer>();

            renderer.sprite = sprite;
            renderer.color = FlowTileColor;
            tile.transform.position = GridManager.CellToWorld(cell);

            FlowTileInstances.Add(tile);
        }

        private void UpdatePreview()
        {
            // Update preview, if it placable the sprite will be mask with green. if not, red.
            // NOTE : Keep in mind tha this is STC due to i havent implemented depth and height yet.
            Vector2Int cell = GetMouseCell();
            Vector3 worldPosition = GridManager.CellToWorld(cell);

            PreviewInstance.transform.position = worldPosition;

            Structure structure = PreviewInstance.GetComponent<Structure>();
            structure.Initialize(CurrentOption.data, cell);

            bool canPlace = GridManager.CanPlace(cell, CurrentOption.data.Size);
            PreviewRenderer.color = canPlace ? ValidColor : InvalidColor;

            UpdateFlowTiles(structure);
        }

        private Vector2Int GetMouseCell()
        {
            Vector2 screenPosition = Mouse.current.position.ReadValue();

            Vector3 worldPosition = Camera.main.ScreenToWorldPoint(
                new Vector3(screenPosition.x, screenPosition.y, -Camera.main.transform.position.z)
            );
            worldPosition.z = 0f;

            return GridManager.WorldToCell(worldPosition);
        }

        private void TryPlaceAtMouse()
        {
            // Try first, if it legit then place.
            Vector2Int cell = GetMouseCell();

            if (!GridManager.CanPlace(cell, CurrentOption.data.Size))
            {
                Debug.Log($"[DEBUG] Cannot place on {cell}");
                return;
            }

            GridManager.Place(cell, CurrentOption.data.Size);

            GameObject instance = Instantiate(CurrentOption.prefab, GridManager.CellToWorld(cell), Quaternion.identity);
            Structure structure = instance.GetComponent<Structure>();
            structure.Initialize(CurrentOption.data, cell);
        }
    }
}
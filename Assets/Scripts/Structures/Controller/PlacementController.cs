// STC
// In this repo, pivot of sprite is bottom-left.
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Hydrosphere.Structures
{
    [System.Serializable]
    public struct PlaceableOption
    {
        public GameObject prefab;
        public StructureData data;
    }

    public class PlacementController : MonoBehaviour
    {
        [SerializeField] private GridManagerStub _gridManager;
        [SerializeField] private PlaceableOption[] _options;

        [SerializeField] private Color _validColor = new Color(0f, 1f, 0f, 0.1f);
        [SerializeField] private Color _invalidColor = new Color(1f, 0f, 0f, 0.1f);
        [SerializeField] private Color _flowTileColor = new Color(1f, 1f, 1f, 0.1f);

        [SerializeField] private Sprite _inflowTileSprite;
        [SerializeField] private Sprite _outflowTileSprite;

        private List<GameObject> _flowTileInstances = new List<GameObject>();


        private int _selectedIndex = 0;

        private GameObject _previewInstance;
        private SpriteRenderer _previewRenderer;

        private PlaceableOption CurrentOption => _options[_selectedIndex];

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
                PlayerStructure playerStructure = _previewInstance.GetComponent<PlayerStructure>();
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
                _selectedIndex = (_selectedIndex - 1 + _options.Length) % _options.Length;
            }
            else if (index == 2)
            {
                _selectedIndex = (_selectedIndex + 1) % _options.Length;
            }

            Destroy(_previewInstance);
            SpawnPreview();
        }

        private void SpawnPreview()
        {
            _previewInstance = Instantiate(CurrentOption.prefab);
            _previewRenderer = _previewInstance.GetComponent<SpriteRenderer>();

            _previewRenderer.sprite = CurrentOption.data.Sprite;
            _previewInstance.transform.localScale = new Vector3(CurrentOption.data.Size.x, CurrentOption.data.Size.y, 1f);
        }

        private void UpdateFlowTiles(Structure structure)
        {
            // Clear old flowtile first
            foreach (GameObject tile in _flowTileInstances)
            {
                Destroy(tile);
            }
            _flowTileInstances.Clear();

            //Check whether its IFLOW if so draw flowtile

            if (structure is IFlowConnector connector)
            {
                foreach (Vector2Int cell in connector.OutflowCells)
                {
                    SpawnFlowTile(cell, _outflowTileSprite);
                }

                foreach (Vector2Int cell in connector.InflowCells)
                {
                    SpawnFlowTile(cell, _inflowTileSprite);
                }
            }
        }

        private void SpawnFlowTile(Vector2Int cell, Sprite sprite)
        {
            GameObject tile = new GameObject("FlowTile");
            SpriteRenderer renderer = tile.AddComponent<SpriteRenderer>();

            renderer.sprite = sprite;
            renderer.color = _flowTileColor;
            tile.transform.position = _gridManager.CellToWorld(cell);

            _flowTileInstances.Add(tile);
        }

        private void UpdatePreview()
        {
            // Update preview, if it placable the sprite will be mask with green. if not, red.
            // NOTE : Keep in mind tha this is STC due to i havent implemented depth and height yet.
            Vector2Int cell = GetMouseCell();
            Vector3 worldPosition = _gridManager.CellToWorld(cell);

            _previewInstance.transform.position = worldPosition;

            Structure structure = _previewInstance.GetComponent<Structure>();
            structure.Initialize(CurrentOption.data, cell);

            bool canPlace = _gridManager.CanPlace(cell, CurrentOption.data.Size);
            _previewRenderer.color = canPlace ? _validColor : _invalidColor;

            UpdateFlowTiles(structure);
        }

        private Vector2Int GetMouseCell()
        {
            Vector2 screenPosition = Mouse.current.position.ReadValue();

            Vector3 worldPosition = Camera.main.ScreenToWorldPoint(
                new Vector3(screenPosition.x, screenPosition.y, -Camera.main.transform.position.z)
            );
            worldPosition.z = 0f;

            return _gridManager.WorldToCell(worldPosition);
        }

        private void TryPlaceAtMouse()
        {
            // Try first, if it legit then place.
            Vector2Int cell = GetMouseCell();

            if (!_gridManager.CanPlace(cell, CurrentOption.data.Size))
            {
                Debug.Log($"[DEBUG] Cannot place on {cell}");
                return;
            }

            _gridManager.Place(cell, CurrentOption.data.Size);

            GameObject instance = Instantiate(CurrentOption.prefab, _gridManager.CellToWorld(cell), Quaternion.identity);
            Structure structure = instance.GetComponent<Structure>();
            structure.Initialize(CurrentOption.data, cell);
        }
    }
}
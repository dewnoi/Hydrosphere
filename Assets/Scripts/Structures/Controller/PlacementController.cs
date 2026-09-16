using System.Collections.Generic;
using Hydrosphere.Utility;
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
        /*  Now update to self Create, no need to create game object for this controller
         *  UNLESS you need to add other structure.
         */

        // UI sprite path under any Resources folder
        private const string k_InflowSpritePath = "Structures/UI/InputFlow";
        private const string k_OutflowSpritePath = "Structures/UI/OutputFlow";

        private GridManager _gridManager;
        private PlaceableOption[] _options;

        // For structure other than PlayerStructure in add by catalog
        [SerializeField] private PlaceableOption[] _debugOptions;

        [SerializeField] private Color _validColor = new Color(0f, 0f, 1f, 0.5f);
        [SerializeField] private Color _invalidColor = new Color(1f, 0f, 0f, 0.5f);
        [SerializeField] private Color _flowTileColor = new Color(1f, 1f, 1f, 0.5f);

        [SerializeField] [Range(0f, 1f)] private float _refundRatio = 0.5f;

        private Sprite _inflowTileSprite;
        private Sprite _outflowTileSprite;

        private List<GameObject> _flowTileInstances = new List<GameObject>();


        private int _selectedIndex = 0;
        private bool _isActive = false;

        // Lets other UI (e.g. GatherableStructure's hover/gather menu) suppress itself while building.
        public static bool IsActive { get; private set; }

        // Lets other UI (e.g. ResourceHUD) read what the currently selected build option costs.
        public static PlacementController Instance { get; private set; }

        private GameObject _previewInstance;
        private SpriteRenderer _previewRenderer;

        private PlaceableOption CurrentOption => _options[_selectedIndex];

        // The resource cost of whatever's currently selected in the build menu, or null if it has none.
        public IReadOnlyList<ResourceAmount> CurrentRequiredResource =>
            _options.Length == 0 ? null : (CurrentOption.data as BuildableStructureData)?.RequiredResource;
        
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void CreateInstance()
        {
            // auto-creates itself on scene load. if it doesnt already exist
            if (Instance == null)
                new GameObject("PlacementController").AddComponent<PlacementController>();
        }

        private void Awake()
        {
            Instance = this;
            IsActive = _isActive;

            if (_gridManager == null) _gridManager = FindFirstObjectByType<GridManager>();
            if (_inflowTileSprite == null) _inflowTileSprite = LoadSprite(k_InflowSpritePath);
            if (_outflowTileSprite == null) _outflowTileSprite = LoadSprite(k_OutflowSpritePath);

            // Call StructureCatalog
            List<PlaceableOption> combined = new List<PlaceableOption>(StructureCatalog.AllOptions);
            if (_debugOptions != null)
                combined.AddRange(_debugOptions);
            _options = combined.ToArray();
        }

        /* the flow-tile import in Multiple sprite mode, so the main asset at
         * the path is the Texture2D, this will slice it.
        */
        private static Sprite LoadSprite(string path)
        {
            Sprite[] sprites = Resources.LoadAll<Sprite>(path);
            return sprites.Length > 0 ? sprites[0] : null;
        }

        private void Start()
        {
            if (_options.Length > 0)
            {
                SpawnPreview();
                _previewInstance.SetActive(false);
            }

            // subscribe
            if (GameModeManager.Instance != null)
                GameModeManager.Instance.ModeChanged += OnGameModeChanged;
        }

        private void OnDestroy()
        {
            // unsubscribe
            if (GameModeManager.Instance != null)
                GameModeManager.Instance.ModeChanged -= OnGameModeChanged;
        }

        private void OnGameModeChanged(GameMode mode)
        {
            if (_options.Length == 0) return;
            SetActive(mode == GameMode.Build);
        }

        private void Update()
        {
            if (!_isActive) return;

            HandleSelectionInput();
            HandleRotationInput();
            UpdatePreview();

            if (Mouse.current.leftButton.wasPressedThisFrame)
                TryPlaceAtMouse();

            if (Mouse.current.rightButton.wasPressedThisFrame)
                TryDestroyAtMouse();
        }

        private void SetActive(bool active)
        {
            _isActive = active;
            IsActive = active;
            _previewInstance.SetActive(active);

            if (!active)
            {
                foreach (GameObject tile in _flowTileInstances)
                    Destroy(tile);
                _flowTileInstances.Clear();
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
            _previewInstance.AddComponent<PlacementPreview>();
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
            renderer.sortingLayerID = SortingLayers.PreviewObjectLayerId;
            renderer.sortingOrder = 1000 - cell.y * 10;
            tile.transform.position = _gridManager.CellToWorld(cell);

            _flowTileInstances.Add(tile);
        }

        private bool CanAffordCurrent()
        {
            if (CurrentOption.data is BuildableStructureData buildable)
                return ResourceInventory.Instance == null || ResourceInventory.Instance.CanAfford(buildable.RequiredResource);
            return true;
        }

        private void UpdatePreview()
        {
            // Update preview, if it placable the sprite will be mask with green. if not, red.
            // NOTE : Keep in mind tha this is STC due to i havent implemented depth and height yet.
            Vector2Int cell = GetMouseCell();
            Vector3 worldPosition = _gridManager.GetStructurePlacementPosition(cell);

            _previewInstance.transform.position = worldPosition;

            Structure structure = _previewInstance.GetComponent<Structure>();
            structure.Initialize(CurrentOption.data, cell);

            bool canPlace  = _gridManager.CanPlace(cell, CurrentOption.data.Size, CurrentOption.data.CanPlaceOnWater);
            bool canAfford = CanAffordCurrent();
            _previewRenderer.color = (canPlace && canAfford) ? _validColor : _invalidColor;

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
            Vector2Int cell = GetMouseCell();

            if (!_gridManager.CanPlace(cell, CurrentOption.data.Size, CurrentOption.data.CanPlaceOnWater))
            {
                Debug.Log($"[DEBUG] Cannot place on {cell}");
                return;
            }

            if (CurrentOption.data is BuildableStructureData buildable)
            {
                if (!ResourceInventory.Instance.TrySpend(buildable.RequiredResource))
                {
                    Debug.Log($"[PlacementController] Not enough resources to build {CurrentOption.data.StructureName}");
                    return;
                }
            }

            GameObject instance = Instantiate(CurrentOption.prefab, _gridManager.GetStructurePlacementPosition(cell), Quaternion.identity);
            instance.name = CurrentOption.data.StructureName;

            // this section will change facing direction of structure according to preview before placed.
            PlayerStructure placedPlayerStructure = instance.GetComponent<PlayerStructure>();
            PlayerStructure previewPlayerStructure = _previewInstance.GetComponent<PlayerStructure>();
            if (placedPlayerStructure != null && previewPlayerStructure != null)
            {
                // set placement direction
                placedPlayerStructure.SetFacingDirection(previewPlayerStructure.FacingDirection);
            }


            Structure structure = instance.GetComponent<Structure>();
            structure.Initialize(CurrentOption.data, cell);

            _gridManager.Place(cell, CurrentOption.data.Size, instance);
        }

        // right-click a placed PlayerStructure destroy it and refunds part of its cost.
        private void TryDestroyAtMouse()
        {
            Vector2Int cell = GetMouseCell();
            int surfaceHeight = _gridManager.TileManager.GetSurfaceHeight(cell);
            Vector3Int cell3D = new Vector3Int(cell.x, cell.y, surfaceHeight);

            if (!_gridManager.TryGetPlacedObject(cell3D, out GameObject placed))
                return;

            PlayerStructure structure = placed.GetComponent<PlayerStructure>();
            if (structure == null) return;

            RefundCost(structure.Data);
            Debug.Log($"[PlacementController] Demolished {structure.Data.StructureName} at {structure.GridPosition}");

            _gridManager.Remove(structure.GridPosition, structure.Size);
        }

        private void RefundCost(StructureData data)
        {
            if (ResourceInventory.Instance == null || !(data is BuildableStructureData buildable))
                return;

            foreach (ResourceAmount cost in buildable.RequiredResource)
                ResourceInventory.Instance.AddCapped(cost.Type, Mathf.RoundToInt(cost.Amount * _refundRatio));
        }
    }
}
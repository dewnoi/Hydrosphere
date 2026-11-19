using System.Collections.Generic;
using Hydrosphere.Structures;
using Hydrosphere.UI;
using Hydrosphere.Utility;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;

namespace Hydrosphere.Controller
{
    public class PlacementController : ModeController
    {
        /*  Now update to self Create, no need to create game object for this controller
         *  UNLESS you need to add other structure.
         */

        // UI sprite path under any Resources folder
        private const string k_InflowSpritePath = "Structures/UI/InputFlow";
        private const string k_OutflowSpritePath = "Structures/UI/OutputFlow";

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

        private Structure _previewStructure;
        private PlayerStructure _previewPlayerStructure;
        private Vector2Int _previewCell;
        private bool _previewDirty = true;
        private CardinalDirection _facing = CardinalDirection.North;
        private bool _hasPreviewCell;

        // Raised when the selected option or its facing changes, so UI can refresh.
        public event System.Action SelectionChanged;

        public IReadOnlyList<PlaceableOption> Options => _options;
        public int SelectedIndex => _selectedIndex;

        public CardinalDirection CurrentFacing =>
            _previewPlayerStructure != null ? _previewPlayerStructure.FacingDirection : CardinalDirection.North;

        public bool CanRotateCurrent =>
            _previewPlayerStructure != null && _options.Length > 0;

        // True only when the preview sits on a placeable spot AND the player can afford it.
        public bool IsPlacementValid { get; private set; }

        // False until the pointer has been over the map, the preview stays hidden until then.
        public bool HasPreviewCell => _hasPreviewCell;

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

        protected override GameMode ActiveMode => GameMode.Build;

        protected override void Awake()
        {
            base.Awake();

            Instance = this;
            IsActive = _isActive;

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

        protected override void Start()
        {
            base.Start();

            if (_options.Length > 0)
            {
                SpawnPreview();
                _previewInstance.SetActive(false);
            }
        }

        private void Update()
        {
            if (!_isActive) return;
            if (GameInput.IsBlocked) return;
            if (Keyboard.current == null || Mouse.current == null) return;

            HandleSelectionInput();
            HandleRotationInput();

            // Pointer on UI hides the preview and ignores clicks.
            bool isOverUI = UIPointer.IsOverUI(Mouse.current.position.ReadValue());
            if (isOverUI)
            {
                HidePreview();
                return;
            }

            UpdatePreview();

            if (Mouse.current.leftButton.wasPressedThisFrame)
                TryPlaceAtMouse();

            if (Mouse.current.rightButton.wasPressedThisFrame)
                TryDestroyAtMouse();
        }

        protected override void SetActive(bool active)
        {
            if (_options.Length == 0) return;

            base.SetActive(active);
            IsActive = active;
            _previewDirty = true;
            _hasPreviewCell = false;
            IsPlacementValid = false;
            ApplyPreviewVisibility();

            if (!active) ClearFlowTiles();
        }

        private void HidePreview()
        {
            if (!_hasPreviewCell) return;

            _hasPreviewCell = false;
            _previewDirty = true;
            IsPlacementValid = false;
            ApplyPreviewVisibility();
            ClearFlowTiles();
        }

        private void ClearFlowTiles()
        {
            foreach (GameObject tile in _flowTileInstances)
                Destroy(tile);
            _flowTileInstances.Clear();
        }

        private void HandleRotationInput()
        {
            //Press R to rotate
            //// NOTE: the Sprite have not implement rotate yet since it require drawing, you may test this using WaterGate object
            if (Keyboard.current[Keybinds.RotateStructure].wasPressedThisFrame)
            {
                Debug.Log($"[PlacementController] option={CurrentOption.data.name}, hasPlayerStructure={_previewPlayerStructure != null}");
                RotateCurrent();
                Debug.Log($"[PlacementController]: Now structure face to {_facing}");
            }
        }

        private void HandleSelectionInput()
        {
            if (Keyboard.current[Keybinds.PreviousBuildOption].wasPressedThisFrame) SelectPrevious();
            if (Keyboard.current[Keybinds.NextBuildOption].wasPressedThisFrame) SelectNext();
        }

        public void SelectPrevious()
        {
            if (_options.Length == 0) return;
            Select((_selectedIndex - 1 + _options.Length) % _options.Length);
        }

        public void SelectNext()
        {
            if (_options.Length == 0) return;
            Select((_selectedIndex + 1) % _options.Length);
        }

        public void Select(int index)
        {
            if (index < 0 || index >= _options.Length || index == _selectedIndex) return;

            _selectedIndex = index;

            Destroy(_previewInstance);
            SpawnPreview();
            ApplyPreviewVisibility();

            SelectionChanged?.Invoke();
        }

        public void RotateCurrent()
        {
            if (!CanRotateCurrent) return;

            _previewPlayerStructure.RotateClockwise();
            _facing = _previewPlayerStructure.FacingDirection;
            _previewDirty = true;

            SelectionChanged?.Invoke();
        }

        private void SpawnPreview()
        {
            _previewInstance = Instantiate(CurrentOption.prefab);
            _previewInstance.AddComponent<PlacementPreview>();
            _previewRenderer = _previewInstance.GetComponent<SpriteRenderer>();

            _previewRenderer.sprite = CurrentOption.data.Sprite;
            _previewRenderer.sortingLayerID = SortingLayers.PreviewObjectLayerId;
            _previewInstance.transform.localScale = new Vector3(CurrentOption.data.Size.x, CurrentOption.data.Size.y, 1f);

            _previewStructure = _previewInstance.GetComponent<Structure>();
            _previewPlayerStructure = _previewInstance.GetComponent<PlayerStructure>();

            if (_previewPlayerStructure != null)
                _previewPlayerStructure.SetFacingDirection(_facing);

            _previewDirty = true;
        }

        private void UpdateFlowTiles(Structure structure)
        {
            // Clear old flowtile first
            ClearFlowTiles();

            //Check whether its IFLOW if so draw flowtile

            if (structure is IFlowConnector connector)
            {
                int flowLevel = _gridManager.GetSurfaceHeight(structure.GridPosition);

                foreach (Vector2Int cell in connector.OutflowCells)
                {
                    SpawnFlowTile(cell, _outflowTileSprite, flowLevel);
                }

                foreach (Vector2Int cell in connector.InflowCells)
                {
                    SpawnFlowTile(cell, _inflowTileSprite, flowLevel);
                }
            }
        }

        private void SpawnFlowTile(Vector2Int cell, Sprite sprite, int level)
        {
            GameObject tile = new GameObject("FlowTile");
            SpriteRenderer renderer = tile.AddComponent<SpriteRenderer>();

            renderer.sprite = sprite;
            renderer.color = _flowTileColor;
            renderer.sortingLayerID = SortingLayers.PreviewObjectLayerId;
            tile.transform.position = _gridManager.CellToStructurePosition(cell);

            _flowTileInstances.Add(tile);
        }

        public bool CanAffordCurrent()
        {
            if (_options.Length == 0) return false;

            if (CurrentOption.data is BuildableStructureData buildable)
                return ResourceInventory.Instance == null || ResourceInventory.Instance.CanAfford(buildable.RequiredResource);
            return true;
        }

        private void ApplyPreviewVisibility()
        {
            _previewInstance.SetActive(_isActive && _hasPreviewCell);
        }

        private void UpdatePreview()
        {
            // Update preview, if it placable the sprite will be mask with green. if not, red.
            // NOTE : Keep in mind tha this is STC due to i havent implemented depth and height yet.
            Vector2Int cell = GetMouseCell();
            _hasPreviewCell = true;
            ApplyPreviewVisibility();

            Vector3 worldPosition = _gridManager.CellToStructurePosition(cell);

            _previewInstance.transform.position = worldPosition;

            // Re-initialising rebuilds sprite, collider, water port and flow tiles, so only do it on change.
            if (_previewDirty || cell != _previewCell)
            {
                _previewCell = cell;
                _previewDirty = false;

                _previewStructure.Initialize(CurrentOption.data, cell);
                UpdateFlowTiles(_previewStructure);
            }

            bool canPlace  = _gridManager.CanPlace(cell, _previewStructure.Size, CurrentOption.data.CanPlaceOnWater);
            bool canAfford = CanAffordCurrent();
            IsPlacementValid = canPlace && canAfford;
            _previewRenderer.color = IsPlacementValid ? _validColor : _invalidColor;
        }

        private void TryPlaceAtMouse()
        {
            Vector2Int cell = GetMouseCell();

            if (!_gridManager.CanPlace(cell, _previewStructure.Size, CurrentOption.data.CanPlaceOnWater))
            {
                Debug.Log($"[DEBUG] Cannot place on {cell}");
                return;
            }

            if (CurrentOption.data is BuildableStructureData buildable)
            {
                if (ResourceInventory.Instance != null && !ResourceInventory.Instance.TrySpend(buildable.RequiredResource))
                {
                    Debug.Log($"[PlacementController] Not enough resources to build {CurrentOption.data.StructureName}");
                    return;
                }
            }

            GameObject instance = Instantiate(CurrentOption.prefab, _gridManager.CellToStructurePosition(cell), Quaternion.identity);
            instance.name = CurrentOption.data.StructureName;

            // this section will change facing direction of structure according to preview before placed.
            PlayerStructure placedPlayerStructure = instance.GetComponent<PlayerStructure>();
            if (placedPlayerStructure != null && _previewPlayerStructure != null)
            {
                // set placement direction
                placedPlayerStructure.SetFacingDirection(_previewPlayerStructure.FacingDirection);
            }


            Structure structure = instance.GetComponent<Structure>();
            structure.Initialize(CurrentOption.data, cell);

            _gridManager.Place(cell, structure.Size, instance);
        }

        // right-click a placed PlayerStructure destroy it and refunds part of its cost.
        private void TryDestroyAtMouse()
        {
            Vector2Int cell = GetMouseCell();
            int surfaceHeight = _gridManager.GetGroundHeight(cell);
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
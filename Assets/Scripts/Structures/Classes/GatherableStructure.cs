using Hydrosphere.Labor;
using Hydrosphere.Utility;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Hydrosphere.Structures
{
    public class GatherableStructure : WorldStructure, IGatherable
    {
        // This will allow us to create multiple variant of tree in term of resource root.
        private GatherableStructureData GatherData => (GatherableStructureData)_data;

        private int _gatherAmount;
        private int _remainingGathers;

        private bool _isHovered;
        private bool _isMenuOpen;
        private Rect _menuRect;

        // Only one Gatherable is shown at a time.
        private static GatherableStructure _active;

        private GridManager _gridManager;

        private void Awake()
        {
            _remainingGathers = Random.Range(GatherData.MinGathers, GatherData.MaxGathers);
            _gatherAmount     = Random.Range(GatherData.MinGatherAmount, GatherData.MaxGatherAmount);
            _gridManager = FindFirstObjectByType<GridManager>();
        }

        public override void Initialize(StructureData structureData, Vector2Int gridPosition)
        {
            base.Initialize(structureData, gridPosition);
            FitCollider();
        }

        public ResourceType GatherType => GatherData.GatherType;
        public int GatherAmount        => _gatherAmount;
        public JobType RequiredJob     => GatherData.RequiredJob;

        public void OnGathered()
        {
            _remainingGathers--;
            if (_remainingGathers <= 0)
            {
                _isMenuOpen = false;
                _gridManager?.Remove(GridPosition, Size);
                Destroy(gameObject);
            }
        }

        private void OnMouseEnter()
        {
            _isHovered = true;
            Activate();
        }

        private void OnMouseExit()
        {
            _isHovered = false;
            if (_active == this) _active = null;
        }

        // right-clicked toggles the gather menu
        private void OnMouseOver()
        {
            if (PlacementController.IsActive) return;

            if (Mouse.current.rightButton.wasPressedThisFrame)
            {
                _isMenuOpen = !_isMenuOpen;
                if (_isMenuOpen) Activate();
            }
        }

        // Closing whichever other one's menu was open.
        private void Activate()
        {
            if (_active != null && _active != this)
                _active._isMenuOpen = false;

            _active = this;
        }

        private void Update()
        {
            if (!_isMenuOpen) return;

            bool dismissClick = Mouse.current.leftButton.wasPressedThisFrame
                              || (Mouse.current.rightButton.wasPressedThisFrame && !_isHovered);

            // input-click and mouse is outside menu
            if (dismissClick && !_menuRect.Contains(GetGuiMousePosition()))
                _isMenuOpen = false;
        }

        private static Vector2 GetGuiMousePosition()
        {
            Vector2 mouse = Mouse.current.position.ReadValue();
            return new Vector2(mouse.x, Screen.height - mouse.y);
        }

        private void OnGUI()
        {
            if (_data == null || Camera.main == null) return;

            // Disable show gather UI in build mode
            if (PlacementController.IsActive)
            {
                _isMenuOpen = false;
                return;
            }

            // other GatherableUI is currently active stay closed until it yields.
            if (_active != null && _active != this) return;

            if (_isMenuOpen)
                DrawMenu();
            else if (_isHovered)
                DrawTooltip();
        }

        private const float k_BoxPaddingX = 20f;
        private const float k_BoxPaddingY = 16f;
        private const float k_ButtonHeight = 24f;
        private const float k_ButtonSpacing = 4f;

        // popup shown on hover
        private void DrawTooltip()
        {
            Vector2 size = MeasureLines(TitleText(), GetGatherInfoText(), RemainingText());
            OpenBoxAbove(size.x + k_BoxPaddingX, size.y + k_BoxPaddingY);
            DrawInfoLines();
            GUILayout.EndArea();
        }

        // same as DrawTooltip, add a button that gathers the resource.
        private void DrawMenu()
        {
            Vector2 size = MeasureLines(TitleText(), GetGatherInfoText(), RemainingText());
            size.y += k_ButtonSpacing + k_ButtonHeight;

            _menuRect = OpenBoxAbove(size.x + k_BoxPaddingX, size.y + k_BoxPaddingY);
            DrawInfoLines();
            GUILayout.Space(k_ButtonSpacing);

            LaborUnit worker = LaborManager.Instance?.FindBestWorker(RequiredJob);
            bool hasRoom = HasStorageRoom();

            GUI.enabled = worker != null && hasRoom;
            if (GUILayout.Button("Gather", GUILayout.Height(k_ButtonHeight)))
            {
                int rawAmount = Mathf.RoundToInt(_gatherAmount * LaborManager.Instance.GetProficiencyMultiplier(RequiredJob));

                // make it gather at maximum of capped storage.

                float capacity = StorageStructure.GetTotalCapacity(GatherType);
                float stored = ResourceInventory.Instance.Get(GatherType);
                float space = Mathf.Max(capacity - stored, 0f);

                float finalAmount = Mathf.Min(rawAmount, space);

                if( finalAmount > 0f )
                {
                    ResourceInventory.Instance.Add(GatherType, finalAmount);
                }

                OnGathered();
                _isMenuOpen = false;
            }
            GUI.enabled = true;

            GUILayout.EndArea();
        }

        private void DrawInfoLines()
        {
            GUILayout.Label(TitleText());
            GUILayout.Label(GetGatherInfoText());
            GUILayout.Label(RemainingText());
        }

        private string TitleText() => $"<b>{_data.StructureName}</b>";
        private string RemainingText() => $"{_remainingGathers} left";

        // Gathering is gated by storage.
        private bool HasStorageRoom()
        {
            float capacity = StorageStructure.GetTotalCapacity(GatherType);
            float stored = ResourceInventory.Instance != null ? ResourceInventory.Instance.Get(GatherType) : 0f;
            return capacity > 0f && stored < capacity;
        }

        private string GetGatherInfoText()
        {
            float capacity = StorageStructure.GetTotalCapacity(GatherType);
            float stored = ResourceInventory.Instance != null ? ResourceInventory.Instance.Get(GatherType) : 0f;

            if (capacity <= 0f)
                return "No storage built";

            if (stored >= capacity)
                return $"{GatherType} storage full ({stored:0}/{capacity:0})";

            LaborUnit worker = LaborManager.Instance?.FindBestWorker(RequiredJob);
            if (worker != null)
            {
                float multiplier = LaborManager.Instance.GetProficiencyMultiplier(RequiredJob);
                int finalAmount = Mathf.RoundToInt(_gatherAmount * multiplier);
                return $"{GatherType}  +{finalAmount}  via {worker.DisplayName} (x{multiplier:0.00})";
            }

            return $"Require a {Jobs.GetName(RequiredJob)} worker";
        }

        private static Vector2 MeasureLines(params string[] lines)
        {
            GUIStyle style = GUI.skin.label;
            float width = 0f;
            float height = 0f;

            foreach (string line in lines)
            {
                Vector2 size = style.CalcSize(new GUIContent(line));
                width = Mathf.Max(width, size.x);
                height += size.y;
            }

            return new Vector2(width, height);
        }

        private Rect OpenBoxAbove(float width, float height)
        {
            Vector3 screenPos = Camera.main.WorldToScreenPoint(transform.position);
            float centerX = screenPos.x;
            float bottomY = Screen.height - screenPos.y;

            Rect rect = new Rect(centerX - width / 2f, bottomY - height - 45f, width, height);
            GUI.Box(rect, "");
            GUILayout.BeginArea(rect);
            return rect;
        }

        private void FitCollider()
        {
            SpriteRenderer sr = GetComponent<SpriteRenderer>();
            BoxCollider2D col = GetComponent<BoxCollider2D>();
            if (col == null) col = gameObject.AddComponent<BoxCollider2D>();
            if (sr != null && sr.sprite != null)
            {
                col.size = sr.sprite.bounds.size;
                col.offset = sr.sprite.bounds.center;
            }
        }
    }
}

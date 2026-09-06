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

        private void Awake()
        {
            _remainingGathers = Random.Range(GatherData.MinGathers, GatherData.MaxGathers);
            _gatherAmount     = Random.Range(GatherData.MinGatherAmount, GatherData.MaxGatherAmount);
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
                Destroy(gameObject);
            }
        }

        private void OnMouseEnter() => _isHovered = true;
        private void OnMouseExit()  => _isHovered = false;

        // right-clicked toggles the gather menu
        private void OnMouseOver()
        {
            if (PlacementController.IsActive) return;

            if (Mouse.current.rightButton.wasPressedThisFrame)
                _isMenuOpen = !_isMenuOpen;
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

            if (_isMenuOpen)
                DrawMenu();
            else if (_isHovered)
                DrawTooltip();
        }

        // popup shown on hover
        private void DrawTooltip()
        {
            OpenBoxAbove(width: 160f, height: 48f);
            DrawInfoLines();
            GUILayout.EndArea();
        }

        // Same as DrawTooltip, add a button that gathers the resource.
        private void DrawMenu()
        {
            _menuRect = OpenBoxAbove(width: 160f, height: 85f);
            DrawInfoLines();
            GUILayout.Space(4);

            if (GUILayout.Button("Gather"))
            {
                ResourceInventory.Instance.Add(GatherType, _gatherAmount);
                OnGathered();
                _isMenuOpen = false;
            }

            GUILayout.EndArea();
        }

        private void DrawInfoLines()
        {
            GUILayout.Label($"<b>{_data.StructureName}</b>");
            GUILayout.Label($"{GatherType}  +{_gatherAmount}  ({_remainingGathers} left)");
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

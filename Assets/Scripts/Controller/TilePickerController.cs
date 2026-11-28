using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using Hydrosphere.GridSystem;
using Hydrosphere.Utility;

namespace Hydrosphere.Controller
{
    // general-ish grid interaction controller, use bound, left and/or right click
    public class TilePickerController : GridInteractionController, IBackHandler
    {
        private const string k_CursorObjectName = "TilePickerController";
        [SerializeField] private float _cursorWidth = 0.03f;

        public static TilePickerController Instance { get; private set; }
        public bool IsPicking { get; private set; }
        public IReadOnlyList<Vector3Int> ActiveCandidates => _candidates;

        public static bool IsInteractionBlocked
            => (GameModeManager.Instance != null && GameModeManager.Instance.IsAnyModeActive)
            || (Instance != null && Instance.IsPicking)
            || GameInput.IsBlocked;

        private IReadOnlyList<Vector3Int> _candidates;
        private Action<Vector3Int> _onLeftClicked;
        private Action<Vector3Int> _onRightClicked;
        private Func<Vector3Int, bool> _isValid;
        private GridCursor _cursor;

        protected override void Awake()
        {
            base.Awake();
            Instance = this;
            _cursor = new GridCursor(k_CursorObjectName, _cursorWidth);
            _cursor.SetVisible(false);
        }

        private void OnDestroy()
        {
            BackStack.Remove(this);
            if (Instance == this) Instance = null;
        }

        // Back to cancel picking.
        public void HandleBack()
        {
            CancelPick();
        }

        public void BeginPick(IReadOnlyList<Vector3Int> candidates, Action<Vector3Int> onLeftClicked = null, Action<Vector3Int> onRightClicked = null, Func<Vector3Int, bool> isValid = null)
        {
            if (IsPicking) return;
            if (GameModeManager.Instance != null && GameModeManager.Instance.IsAnyModeActive) return;
            if (candidates == null || candidates.Count == 0)
            {
                Debug.LogWarning("[TilePickerController] BeginPick called with no candidates");
                return;
            }

            _candidates = candidates;
            _onLeftClicked = onLeftClicked;
            _onRightClicked = onRightClicked;
            _isValid = isValid;
            IsPicking = true;
            _cursor.SetVisible(true);
            BackStack.Push(this);
        }

        public void CancelPick()
        {
            BackStack.Remove(this);
            IsPicking = false;
            _candidates = null;
            _onLeftClicked = null;
            _onRightClicked = null;
            _isValid = null;
            _cursor.SetVisible(false);
        }

        private bool IsCandidate(Vector3Int cell)
        {
            bool inRange = false;
            for (int i = 0; i < _candidates.Count; i++)
            {
                if (_candidates[i] == cell) 
                { 
                    inRange = true;
                    break;
                }
            }

            // check _isValid function if any.
            return inRange && (_isValid == null || _isValid(cell));
        }

        private void Update()
        {
            if (!IsPicking) return;
            if (GameInput.IsBlocked) return;

            if (GameModeManager.Instance != null && GameModeManager.Instance.IsAnyModeActive)
            {
                CancelPick();
                return;
            }

            if (Mouse.current == null)
            {
                CancelPick();
                return;
            }

            CellHit hit = GetMouseHit();
            Vector3Int hovered3D = VectorUtility.AddZ(hit.PlaceColumn, hit.Level);
            bool isValid = IsCandidate(hovered3D);
            Color color = isValid ? Color.green : Color.red;

            Vector3 pointedTop = _gridManager.CellToWorldAtHeight(hit.Column, hit.Level);
            if (hit.IsSide)
                _cursor.ShowFace(pointedTop, _gridManager.CellSize, hit.Face, color);
            else
                _cursor.Show(pointedTop, _gridManager.CellSize, color);

            if (Mouse.current.rightButton.wasPressedThisFrame && isValid)
            {
                Action<Vector3Int> onPicked = _onRightClicked;
                CancelPick();
                onPicked?.Invoke(hovered3D);
                return;
            }

            if (Mouse.current.leftButton.wasPressedThisFrame && isValid)
            {
                Action<Vector3Int> onPicked = _onLeftClicked;
                CancelPick();
                onPicked?.Invoke(hovered3D);
            }
        }
    }
}
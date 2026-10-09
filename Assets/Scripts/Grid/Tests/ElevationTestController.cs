using UnityEngine;
using UnityEngine.InputSystem;
using Hydrosphere.Controller;
using Hydrosphere.Tilemaps;
using Hydrosphere.Utility;

/// <summary>
/// Test-only elevation keys, active in Grid mode (T): excavate, elevate, and generate Perlin terrain under the mouse.
/// </summary>
public class ElevationTestController : ModeController
{
    [SerializeField] private WorldTestGenerator _worldTestGenerator;
    [SerializeField] private TerrainType _elevateTerrain = TerrainType.Loam;
    [SerializeField] private Vector2Int _generateAreaSize = new Vector2Int(10, 10);

    protected override GameMode ActiveMode => GameMode.Grid;

    protected override void Awake()
    {
        base.Awake();
        if (_worldTestGenerator == null) _worldTestGenerator = FindFirstObjectByType<WorldTestGenerator>();
    }

    private void Update()
    {
        if (!_isActive) return;
        if (Keyboard.current == null || Mouse.current == null) return;

        TileManager tileManager = _gridManager.TileManager;
        Vector2Int cell = GetMouseCell();

        if (Keyboard.current[Keybinds.ExcavateColumn].wasPressedThisFrame)
        {
            bool isExcavated = tileManager.ExcavateColumn(cell);
            Debug.Log($"[ElevationTest] Excavate at {cell}: {(isExcavated ? "success" : "failed (already at floor)")}");
        }

        if (Keyboard.current[Keybinds.ElevateColumn].wasPressedThisFrame)
        {
            bool isElevated = tileManager.ElevateColumn(cell, _elevateTerrain);
            Debug.Log($"[ElevationTest] Elevate at {cell}: {(isElevated ? "success" : "failed (at max height or water on top)")}");
        }

        if (Keyboard.current[Keybinds.GeneratePerlinArea].wasPressedThisFrame && _worldTestGenerator != null)
        {
            _worldTestGenerator.GeneratePerlinArea(cell, _generateAreaSize);
            Debug.Log($"[ElevationTest] Generated Perlin area at {cell}, size {_generateAreaSize}");
        }
    }
}

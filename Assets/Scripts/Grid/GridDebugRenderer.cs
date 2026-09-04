using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;

/*  just a stub for dev to see how the grid align ( toggle by pressing G )
 */
public class GridDebugRenderer : MonoBehaviour
{
    [SerializeField] private GridManager _gridManager;
    [SerializeField] private Color _gridColor = new Color(1f, 1f, 0f, 0.35f);
    [SerializeField] private bool _showGrid = true;

    private Material _lineMaterial;

    private void Awake()
    {
        _lineMaterial = new Material(Shader.Find("Hidden/Internal-Colored"));
        _lineMaterial.hideFlags = HideFlags.HideAndDontSave;
        _lineMaterial.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
        _lineMaterial.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
        _lineMaterial.SetInt("_Cull", (int)CullMode.Off);
        _lineMaterial.SetInt("_ZWrite", 0);
        _lineMaterial.SetInt("_ZTest", (int)CompareFunction.Always);
    }

    private void OnEnable()
    {
        RenderPipelineManager.endCameraRendering += OnEndCameraRendering;
    }

    private void OnDisable()
    {
        RenderPipelineManager.endCameraRendering -= OnEndCameraRendering;
    }

    private void Update()
    {
        if (Keyboard.current.gKey.wasPressedThisFrame)
            _showGrid = !_showGrid;
    }

    private void OnEndCameraRendering(ScriptableRenderContext context, Camera camera)
    {
        if (camera != Camera.main) return;
        DrawGrid();
    }

    private void DrawGrid()
    {
        if (!_showGrid || _gridManager == null || _lineMaterial == null) return;

        Grid grid = _gridManager.UnityGrid;
        if (grid == null) return;

        int sizeX = _gridManager.MapSizeX;
        int sizeY = _gridManager.MapSizeY;

        _lineMaterial.SetPass(0);
        GL.Begin(GL.LINES);
        GL.Color(_gridColor);

        for (int x = 0; x <= sizeX; x++)
        {
            GL.Vertex(grid.CellToWorld(new Vector3Int(x, 0, 0)));
            GL.Vertex(grid.CellToWorld(new Vector3Int(x, sizeY, 0)));
        }

        for (int y = 0; y <= sizeY; y++)
        {
            GL.Vertex(grid.CellToWorld(new Vector3Int(0, y, 0)));
            GL.Vertex(grid.CellToWorld(new Vector3Int(sizeX, y, 0)));
        }

        GL.End();
    }

    private void OnDestroy()
    {
        if (_lineMaterial != null)
            Destroy(_lineMaterial);
    }
}

using Hydrosphere.Utility;
using UnityEngine;

namespace Hydrosphere.Labor
{
    // Draw hover panel and detail panel
    // Move to canvas in the future
    public class LaborGUI : MonoBehaviour
    {
        private const string k_GuiObjectName = "LaborGUI";

        // Small panel that follows the cursor
        private const float k_HoverPanelWidth = 190f;
        private const float k_HoverPanelHeight = 108f;
        private const float k_CursorOffset = 16f;

        // Full panel pin at bottom right
        private const float k_DetailPanelWidth = 240f;
        private const float k_DetailPanelHeight = 330f;

        private const float k_ScreenMargin = 12f;
        private const float k_SectionSpacing = 8f;
        private const float k_MeterPercentScale = 100f;

        private static LaborGUI _instance;

        private GUIStyle _titleStyle;

        // Make itself after scene load
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void CreateInstance()
        {
            if (_instance != null)
            {
                return;
            }

            GameObject guiObject = new GameObject(k_GuiObjectName);
            guiObject.hideFlags = HideFlags.HideAndDontSave;
            _instance = guiObject.AddComponent<LaborGUI>();
        }

        // Avoid duplicate instance
        private void Awake()
        {
            if (_instance != null && _instance != this)
            {
                Destroy(gameObject);
                return;
            }

            _instance = this;
        }

        private void OnDestroy()
        {
            if (_instance == this)
            {
                _instance = null;
            }
        }

        private void OnGUI()
        {
            if (GameInput.IsBlocked) return;

            LaborUnit hovered = LaborUnit.Hovered;
            LaborUnit selected = LaborUnit.Selected;

            // Skip hover panel if already in detail panel
            bool showHoverPanel = hovered != null && hovered != selected;

            if (showHoverPanel)
            {
                DrawHoverPanel(hovered);
            }

            if (selected != null)
            {
                DrawDetailPanel(selected);
            }
        }

        // Follow cursor
        private void DrawHoverPanel(LaborUnit labor)
        {
            Vector2 cursor = Event.current.mousePosition;

            // Avoid screen edge
            float maxX = Screen.width - k_HoverPanelWidth - k_ScreenMargin;
            float maxY = Screen.height - k_HoverPanelHeight - k_ScreenMargin;

            float x = Mathf.Min(cursor.x + k_CursorOffset, maxX);
            float y = Mathf.Min(cursor.y + k_CursorOffset, maxY);

            Rect panelRect = new Rect(x, y, k_HoverPanelWidth, k_HoverPanelHeight);
            GUILayout.BeginArea(panelRect, GUI.skin.box);

            DrawLaborHeader(labor);

            GUILayout.EndArea();
        }

        // DetailPanel at corner
        private void DrawDetailPanel(LaborUnit labor)
        {
            float x = Screen.width - k_DetailPanelWidth - k_ScreenMargin;
            float y = Screen.height - k_DetailPanelHeight - k_ScreenMargin;

            Rect panelRect = new Rect(x, y, k_DetailPanelWidth, k_DetailPanelHeight);
            GUILayout.BeginArea(panelRect, GUI.skin.box);

            DrawLaborHeader(labor);

            GUILayout.Space(k_SectionSpacing);
            GUILayout.Label("Stats");

            DrawStatRows(labor);

            if (GUILayout.Button("Close"))
            {
                LaborUnit.ClearSelection();
            }

            GUILayout.EndArea();
        }

        // Name and meter
        private void DrawLaborHeader(LaborUnit labor)
        {
            GUILayout.Label($"<b>{labor.DisplayName}</b>", GetTitleStyle());

            DrawRow("Happiness", FormatMeter(labor.Happiness));
            DrawRow("Food", FormatMeter(labor.Food));
            DrawRow("Environment", FormatMeter(labor.Environment));
        }

        // Job and stat
        private void DrawStatRows(LaborUnit labor)
        {
            foreach (JobType job in Jobs.All)
            {
                string jobName = Jobs.GetName(job);
                string statText = labor.GetStat(job).ToString();

                DrawRow(jobName, statText);
            }
        }

        private void DrawRow(string label, string value)
        {
            GUILayout.BeginHorizontal();
            GUILayout.Label(label);
            GUILayout.FlexibleSpace();
            GUILayout.Label(value);
            GUILayout.EndHorizontal();
        }

        private string FormatMeter(float value)
        {
            return $"{value * k_MeterPercentScale:0}%";
        }

        private GUIStyle GetTitleStyle()
        {
            if (_titleStyle != null)
            {
                return _titleStyle;
            }

            _titleStyle = new GUIStyle(GUI.skin.label);
            _titleStyle.richText = true;

            return _titleStyle;
        }
    }
}
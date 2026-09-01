using Hydrosphere.Utility;
using UnityEngine;

namespace Hydrosphere.Labor
{
    // Draw hover panel and detail panel
    // Move to cnavas in the future
    public class LaborGUI : MonoBehaviour
    {
        private const string GUI_OBJECT_NAME = "LaborGUI";

        // Small panel that follow cursor
        private const float HOVER_PANEL_WIDTH = 190f;
        private const float HOVER_PANEL_HEIGHT = 108f;
        private const float CURSOR_OFFSET = 16f;

        // Full panel pin at bottom right
        private const float DETAIL_PANEL_WIDTH = 240f;
        private const float DETAIL_PANEL_HEIGHT = 330f;

        private const float SCREEN_MARGIN = 12f;
        private const float SECTION_SPACING = 8f;
        private const float METER_PERCENT_SCALE = 100f;

        private static LaborGUI instance;

        private GUIStyle titleStyle;

        // Make itself after scene load
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void CreateInstance()
        {
            if (instance != null)
            {
                return;
            }

            GameObject guiObject = new GameObject(GUI_OBJECT_NAME);
            guiObject.hideFlags = HideFlags.HideAndDontSave;
            instance = guiObject.AddComponent<LaborGUI>();
        }

        // Avoid duplicate instance
        private void Awake()
        {
            if (instance != null && instance != this)
            {
                Destroy(gameObject);
                return;
            }

            instance = this;
        }

        private void OnDestroy()
        {
            if (instance == this)
            {
                instance = null;
            }
        }

        private void OnGUI()
        {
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
            float maxX = Screen.width - HOVER_PANEL_WIDTH - SCREEN_MARGIN;
            float maxY = Screen.height - HOVER_PANEL_HEIGHT - SCREEN_MARGIN;

            float x = Mathf.Min(cursor.x + CURSOR_OFFSET, maxX);
            float y = Mathf.Min(cursor.y + CURSOR_OFFSET, maxY);

            Rect panelRect = new Rect(x, y, HOVER_PANEL_WIDTH, HOVER_PANEL_HEIGHT);
            GUILayout.BeginArea(panelRect, GUI.skin.box);

            DrawLaborHeader(labor);

            GUILayout.EndArea();
        }

        // DetailPanel at corner
        private void DrawDetailPanel(LaborUnit labor)
        {
            float x = Screen.width - DETAIL_PANEL_WIDTH - SCREEN_MARGIN;
            float y = Screen.height - DETAIL_PANEL_HEIGHT - SCREEN_MARGIN;

            Rect panelRect = new Rect(x, y, DETAIL_PANEL_WIDTH, DETAIL_PANEL_HEIGHT);
            GUILayout.BeginArea(panelRect, GUI.skin.box);

            DrawLaborHeader(labor);

            GUILayout.Space(SECTION_SPACING);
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
            return $"{value * METER_PERCENT_SCALE:0}%";
        }

        private GUIStyle GetTitleStyle()
        {
            if (titleStyle != null)
            {
                return titleStyle;
            }

            titleStyle = new GUIStyle(GUI.skin.label);
            titleStyle.richText = true;

            return titleStyle;
        }
    }
}
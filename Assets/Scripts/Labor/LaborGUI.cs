using Hydrosphere.Utility;
using UnityEngine;

namespace Hydrosphere.Labor
{
    // Draw hover panel and detail panel
    // Only one in the whole game, it ask Labor who is hovered or selected
    // Remove all of this when move to Canvas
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

        // Make style once, not every frame
        private GUIStyle titleStyle;

        // Make itself after scene load, no need to drag anything into scene
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void createInstance()
        {
            if (instance != null)
            {
                return;
            }

            GameObject guiObject = new GameObject(GUI_OBJECT_NAME);
            guiObject.hideFlags = HideFlags.HideAndDontSave;
            instance = guiObject.AddComponent<LaborGUI>();
        }

        // Kill the extra one if someone also drag this into scene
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
            Labor hovered = Labor.Hovered;
            Labor selected = Labor.Selected;

            // Skip hover panel on the selected one, info already in detail panel
            bool showHoverPanel = hovered != null && hovered != selected;

            if (showHoverPanel)
            {
                drawHoverPanel(hovered);
            }

            if (selected != null)
            {
                drawDetailPanel(selected);
            }
        }

        // Follow cursor, clamp so panel never go off screen
        private void drawHoverPanel(Labor labor)
        {
            Vector2 cursor = Event.current.mousePosition;

            // Right and bottom edge the panel is not allowed to pass
            float maxX = Screen.width - HOVER_PANEL_WIDTH - SCREEN_MARGIN;
            float maxY = Screen.height - HOVER_PANEL_HEIGHT - SCREEN_MARGIN;

            float x = Mathf.Min(cursor.x + CURSOR_OFFSET, maxX);
            float y = Mathf.Min(cursor.y + CURSOR_OFFSET, maxY);

            Rect panelRect = new Rect(x, y, HOVER_PANEL_WIDTH, HOVER_PANEL_HEIGHT);
            GUILayout.BeginArea(panelRect, GUI.skin.box);

            drawLaborHeader(labor);

            GUILayout.EndArea();
        }

        // Pin at corner, do not follow the labor or it move while you read
        private void drawDetailPanel(Labor labor)
        {
            float x = Screen.width - DETAIL_PANEL_WIDTH - SCREEN_MARGIN;
            float y = Screen.height - DETAIL_PANEL_HEIGHT - SCREEN_MARGIN;

            Rect panelRect = new Rect(x, y, DETAIL_PANEL_WIDTH, DETAIL_PANEL_HEIGHT);
            GUILayout.BeginArea(panelRect, GUI.skin.box);

            drawLaborHeader(labor);

            GUILayout.Space(SECTION_SPACING);
            GUILayout.Label("Stats");

            drawStatRows(labor);

            if (GUILayout.Button("Close"))
            {
                Labor.ClearSelection();
            }

            GUILayout.EndArea();
        }

        // Name and meter, both panel show this part
        private void drawLaborHeader(Labor labor)
        {
            GUILayout.Label($"<b>{labor.LaborName}</b>", getTitleStyle());

            drawRow("Happiness", formatMeter(labor.Happiness));
            drawRow("Food", formatMeter(labor.Food));
            drawRow("Environment", formatMeter(labor.Environment));
        }

        // Walk the job list and ask by job, no index anywhere
        private void drawStatRows(Labor labor)
        {
            foreach (JobType job in Jobs.All)
            {
                string jobName = Jobs.GetName(job);
                string statText = labor.GetStat(job).ToString();

                drawRow(jobName, statText);
            }
        }

        // Label on left, value push to the right
        private void drawRow(string label, string value)
        {
            GUILayout.BeginHorizontal();
            GUILayout.Label(label);
            GUILayout.FlexibleSpace();
            GUILayout.Label(value);
            GUILayout.EndHorizontal();
        }

        // Meter is 0 to 1, show as percent
        private string formatMeter(float value)
        {
            return $"{value * METER_PERCENT_SCALE:0}%";
        }

        // Build on first use, GUI.skin not ready in Awake
        private GUIStyle getTitleStyle()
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
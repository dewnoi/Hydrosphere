using System.Collections.Generic;
using Hydrosphere.Levels;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

namespace Hydrosphere.UI
{
    public class LevelSelectScreen : ScreenBase
    {
        private const string k_BackButtonName = "BackButton";
        private const string k_TopRowName = "TopRow";
        private const string k_BottomRowName = "BottomRow";
        private const string k_LevelButtonName = "LevelButton";
        private const string k_ThumbnailName = "Thumbnail";
        private const string k_LevelNameLabelName = "LevelName";
        private const int k_LevelsInTopRow = 3;

        // Display order, top row first.
        [SerializeField] private List<LevelData> _levels = new List<LevelData>();
        [SerializeField] private VisualTreeAsset _levelButtonTemplate = null;

        private Button _backButton;
        private VisualElement _topRow;
        private VisualElement _bottomRow;
        private bool _isLoading;

        protected override void Bind()
        {
            _backButton = RequireElement<Button>(k_BackButtonName);
            _topRow = RequireElement<VisualElement>(k_TopRowName);
            _bottomRow = RequireElement<VisualElement>(k_BottomRowName);

            if (_backButton != null) _backButton.clicked += OnBackClicked;

            BuildLevelButtons();
        }

        protected override void Unbind()
        {
            if (_backButton != null) _backButton.clicked -= OnBackClicked;

            _topRow?.Clear();
            _bottomRow?.Clear();
        }

        private void OnBackClicked()
        {
            ScreenManager.Instance.PopScreen();
        }

        private void BuildLevelButtons()
        {
            if (_topRow == null || _bottomRow == null) return;

            if (_levelButtonTemplate == null)
            {
                Debug.Log($"[LevelSelectScreen] Level button template is missing.");
                return;
            }

            for (int i = 0; i < _levels.Count; i++)
            {
                LevelData level = _levels[i];
                if (level == null)
                {
                    Debug.Log($"[LevelSelectScreen] Level at index {i} is empty.");
                    continue;
                }

                VisualElement row = i < k_LevelsInTopRow ? _topRow : _bottomRow;
                Button button = CreateLevelButton(level);
                if (button != null) row.Add(button);
            }
        }

        private Button CreateLevelButton(LevelData level)
        {
            VisualElement instance = _levelButtonTemplate.Instantiate();

            Button button = RequireElement<Button>(k_LevelButtonName, instance);
            if (button == null)
            {
                Debug.Log($"[LevelSelectScreen] Return due to button is null");
                return null;
            }

            Label nameLabel = RequireElement<Label>(k_LevelNameLabelName, button);
            Image thumbnail = RequireElement<Image>(k_ThumbnailName, button);
            if (nameLabel == null || thumbnail == null)
            {
                Debug.Log($"[LevelSelectScreen] Return due to namelabel or thumbnail is null");
                return null;
            }

            nameLabel.text = level.IsAvailable ? level.DisplayName : UITexts.LockedLevelName;

            thumbnail.sprite = level.Thumbnail;
            thumbnail.style.display = level.Thumbnail != null && level.IsAvailable ? DisplayStyle.Flex : DisplayStyle.None;

            button.SetEnabled(level.IsAvailable);
            button.clicked += () => LoadLevel(level);

            return button;
        }

        private void LoadLevel(LevelData level)
        {
            if (_isLoading || !level.IsAvailable) return;

            if (!Application.CanStreamedLevelBeLoaded(level.SceneName))
            {
                Debug.Log($"[LevelSelectScreen] Scene '{level.SceneName}' of level '{level.Id}'");
                return;
            }

            _isLoading = true;

            // reset time scale just in case.
            Time.timeScale = 1f;

            SceneManager.LoadSceneAsync(level.SceneName, LoadSceneMode.Single);
        }
    }
}

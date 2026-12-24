using Hydrosphere.UI;
using Hydrosphere.Utility;
using System;
using System.Collections.Generic;
using System.Xml.Linq;
using UnityEngine;
using UnityEngine.UIElements;

namespace Hydrosphere.Dialogue
{
    [RequireComponent(typeof(UIDocument))]
    public class DialogueView : MonoBehaviour, IBackHandler
    {
        private const string k_LayerName = "DialogueLayer";
        private const string k_BoxName = "DialogueBox";
        private const string k_PortraitName = "Portrait";
        private const string k_SpeakerNameName = "SpeakerName";
        private const string k_LineTextName = "LineText";
        private const string k_OptionsName = "Options";
        private const string k_SkipButtonName = "SkipButton";
        private const string k_LogButtonName = "LogButton";
        private const string k_LogPanelName = "LogPanel";
        private const string k_LogCloseButtonName = "LogCloseButton";
        private const string k_LogListName = "LogList";
        private const string k_SkipConfirmName = "SkipConfirm";
        private const string k_SkipYesButtonName = "SkipYesButton";
        private const string k_SkipNoButtonName = "SkipNoButton";
        private const string k_LogOpenClass = "hs-dialogue-log--open";
        private const string k_SkipConfirmOpenClass = "hs-dialogue-confirm--open";
        private const string k_LogEntryClass = "hs-dialogue-log-entry";
        private const string k_LogNameClass = "hs-dialogue-log-name";
        private const string k_TextClass = "hs-dialogue-text";

        public event Action BoxClicked;
        public event Action SkipClicked;
        public event Action LogClicked;

        private VisualElement _root;
        private VisualElement _layer;
        private VisualElement _box;
        private Image _portrait;
        private Label _speakerName;
        private Label _lineText;
        private VisualElement _options;
        private Button _skipButton;
        private Button _logButton;
        private VisualElement _logPanel;
        private Button _logCloseButton;
        private ScrollView _logList;
        private VisualElement _skipConfirm;
        private Button _skipYesButton;
        private Button _skipNoButton;

        public bool IsLogOpen => _logPanel != null && _logPanel.ClassListContains(k_LogOpenClass);
        public bool IsSkipConfirmOpen => _skipConfirm != null && _skipConfirm.ClassListContains(k_SkipConfirmOpenClass);
        public bool IsPanelOpen => IsLogOpen || IsSkipConfirmOpen;

        private void OnEnable()
        {
            _root = GetComponent<UIDocument>().rootVisualElement;
            if (_root == null)
            {
                Debug.LogError("[DialogueView] rootVisualElement is null");
                return;
            }

            _layer = Require<VisualElement>(k_LayerName);
            _box = Require<VisualElement>(k_BoxName);
            _portrait = Require<Image>(k_PortraitName);
            _speakerName = Require<Label>(k_SpeakerNameName);
            _lineText = Require<Label>(k_LineTextName);
            _options = Require<VisualElement>(k_OptionsName);
            _skipButton = Require<Button>(k_SkipButtonName);
            _logButton = Require<Button>(k_LogButtonName);
            _logPanel = Require<VisualElement>(k_LogPanelName);
            _logCloseButton = Require<Button>(k_LogCloseButtonName);
            _logList = Require<ScrollView>(k_LogListName);
            _skipConfirm = Require<VisualElement>(k_SkipConfirmName);
            _skipYesButton = Require<Button>(k_SkipYesButtonName);
            _skipNoButton = Require<Button>(k_SkipNoButtonName);

            if (_box != null) _box.RegisterCallback<ClickEvent>(OnBoxClicked);
            if (_skipButton != null) _skipButton.clicked += OnSkipClicked;
            if (_logButton != null) _logButton.clicked += OnLogClicked;
            if (_logCloseButton != null) _logCloseButton.clicked += CloseLog;
            if (_skipYesButton != null) _skipYesButton.clicked += OnSkipYesClicked;
            if (_skipNoButton != null) _skipNoButton.clicked += CloseSkipConfirm;

            Hide();
        }

        private void OnDisable()
        {
            if (_box != null) _box.UnregisterCallback<ClickEvent>(OnBoxClicked);
            if (_skipButton != null) _skipButton.clicked -= OnSkipClicked;
            if (_logButton != null) _logButton.clicked -= OnLogClicked;
            if (_logCloseButton != null) _logCloseButton.clicked -= CloseLog;
            if (_skipYesButton != null) _skipYesButton.clicked -= OnSkipYesClicked;
            if (_skipNoButton != null) _skipNoButton.clicked -= CloseSkipConfirm;
            ClosePanels();
        }

        public void ShowLine(string speakerName, Sprite portrait, string text)
        {
            if (_layer == null) return;

            if (_speakerName != null) _speakerName.text = speakerName ?? string.Empty;
            SetText(text);

            if (_portrait != null)
            {
                _portrait.sprite = portrait;
                _portrait.style.display = portrait != null ? DisplayStyle.Flex : DisplayStyle.None;
            }

            _layer.style.display = DisplayStyle.Flex;
        }


        public void SetText(string text)
        {
            if (_lineText != null) _lineText.text = text ?? string.Empty;
        }

        public void Hide()
        {
            ClosePanels();
            if (_layer != null) _layer.style.display = DisplayStyle.None;
        }

        public void HandleBack() => ClosePanels();

        public void ClosePanels()
        {
            CloseLog();
            CloseSkipConfirm();
        }

        // rebuilt each time it opens, newest at the bottom.
        public void OpenLog(IReadOnlyList<string> names, IReadOnlyList<string> texts)
        {
            if (_logPanel == null || _logList == null) return;

            _logList.Clear();
            for (int i = 0; i < names.Count; i++)
            {
                VisualElement entry = new VisualElement();
                entry.AddToClassList(k_LogEntryClass);

                Label name = new Label(names[i]);
                name.AddToClassList(k_LogNameClass);
                Label text = new Label(texts[i]);
                text.AddToClassList(k_TextClass);

                entry.Add(name);
                entry.Add(text);
                _logList.Add(entry);
            }

            _logPanel.AddToClassList(k_LogOpenClass);
            BackStack.Push(this);

            _logList.schedule.Execute(() => _logList.verticalScroller.value = _logList.verticalScroller.highValue);
        }

        public void CloseLog()
        {
            if (!IsLogOpen) return;
            _logPanel.RemoveFromClassList(k_LogOpenClass);
            if (!IsSkipConfirmOpen) BackStack.Remove(this);
        }

        private void OnSkipClicked()
        {
            if (_skipConfirm == null || IsSkipConfirmOpen) return;
            _skipConfirm.AddToClassList(k_SkipConfirmOpenClass);
            BackStack.Push(this);
        }

        private void OnSkipYesClicked()
        {
            CloseSkipConfirm();
            SkipClicked?.Invoke();
        }

        private void CloseSkipConfirm()
        {
            if (!IsSkipConfirmOpen) return;
            _skipConfirm.RemoveFromClassList(k_SkipConfirmOpenClass);
            if (!IsLogOpen) BackStack.Remove(this);
        }

        private void OnLogClicked() => LogClicked?.Invoke();

        private void OnBoxClicked(ClickEvent evt)
        {
            if (evt.button != 0 || evt.target is Button) return;
            if (_options != null && evt.target is VisualElement target && _options.Contains(target)) return;
            BoxClicked?.Invoke();
        }

        protected T Require<T>(string name, VisualElement parent = null) where T : VisualElement 
            => UIQuery.Require<T>(parent ?? _root, name, GetType().Name);
    }
}

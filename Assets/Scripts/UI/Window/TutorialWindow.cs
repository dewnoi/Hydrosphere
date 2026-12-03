using UnityEngine;
using UnityEngine.UIElements;

namespace Hydrosphere.UI
{
    public class TutorialWindow : WindowUI<TutorialData>
    {
        private const string k_TitleName = "Title";
        private const string k_ImageName = "Image";
        private const string k_DescriptionName = "Description";
        private const string k_DescriptionScrollName = "DescriptionScroll";
        private const string k_BackButtonName = "BackButton";
        private const string k_NextButtonName = "NextButton";
        private const string k_SkipConfirmName = "SkipConfirm";
        private const string k_SkipConfirmTextName = "SkipConfirmText";
        private const string k_SkipYesButtonName = "SkipYesButton";
        private const string k_SkipNoButtonName = "SkipNoButton";
        private const string k_BackText = "Back";
        private const string k_NextText = "Next";
        private const string k_CloseText = "Close";
        private const string k_SkipConfirmText = "Skip this tutorial?";
        private const string k_YesText = "Yes";
        private const string k_NoText = "No";

        protected override string WindowName => "TutorialLayer";

        protected override bool CanClose => false;

        private Label _title;
        private Image _image;
        private Label _description;
        private ScrollView _descriptionScroll;
        private Button _backButton;
        private Button _nextButton;
        private VisualElement _skipConfirm;
        private Button _skipYesButton;
        private Button _skipNoButton;

        private int _pageIndex;

        private int PageCount => Data != null && Data.Pages != null ? Data.Pages.Count : 0;
        private bool IsLastPage => _pageIndex >= PageCount - 1;
        private bool IsSkipConfirmOpen => _skipConfirm != null && _skipConfirm.style.display == DisplayStyle.Flex;

        protected override void OnWindowEnabled()
        {
            _title = Require<Label>(k_TitleName, Window);
            _image = Require<Image>(k_ImageName, Window);
            _description = Require<Label>(k_DescriptionName, Window);
            _descriptionScroll = Require<ScrollView>(k_DescriptionScrollName, Window);
            _backButton = Require<Button>(k_BackButtonName, Window);
            _nextButton = Require<Button>(k_NextButtonName, Window);
            _skipConfirm = Require<VisualElement>(k_SkipConfirmName, Window);
            _skipYesButton = Require<Button>(k_SkipYesButtonName, Window);
            _skipNoButton = Require<Button>(k_SkipNoButtonName, Window);

            Label skipConfirmText = Require<Label>(k_SkipConfirmTextName, Window);
            if (skipConfirmText != null) skipConfirmText.text = k_SkipConfirmText;

            if (_backButton != null)
            {
                _backButton.text = k_BackText;
                _backButton.clicked += OnBack;
            }
            if (_nextButton != null) _nextButton.clicked += OnNext;

            if (_skipYesButton != null)
            {
                _skipYesButton.text = k_YesText;
                _skipYesButton.clicked += OnSkipYes;
            }
            if (_skipNoButton != null)
            {
                _skipNoButton.text = k_NoText;
                _skipNoButton.clicked += CloseSkipConfirm;
            }

            CloseSkipConfirm();
        }

        protected override void OnWindowDisabled()
        {
            if (_backButton != null) _backButton.clicked -= OnBack;
            if (_nextButton != null) _nextButton.clicked -= OnNext;
            if (_skipYesButton != null) _skipYesButton.clicked -= OnSkipYes;
            if (_skipNoButton != null) _skipNoButton.clicked -= CloseSkipConfirm;

            _title = null;
            _image = null;
            _description = null;
            _descriptionScroll = null;
            _backButton = null;
            _nextButton = null;
            _skipConfirm = null;
            _skipYesButton = null;
            _skipNoButton = null;
        }

        protected override void OnDataSet(TutorialData data)
        {
            _pageIndex = 0;
            ShowPage();
        }

        protected override void OnWindowClosed() => CloseSkipConfirm();

        public override void HandleBack()
        {
            if (IsSkipConfirmOpen) CloseSkipConfirm();
            else if (Data != null && Data.CanSkip) OpenSkipConfirm();
        }

        private void ShowPage()
        {
            if (PageCount == 0) return;

            TutorialPage page = Data.Pages[_pageIndex];

            _title.text = page.Title;
            _description.text = page.Description;

            // Every page starts scrolled to the top
            _descriptionScroll.scrollOffset = Vector2.zero;

            // handle no image
            _image.sprite = page.Image;
            _image.style.display = page.Image != null ? DisplayStyle.Flex : DisplayStyle.None;

            _backButton.style.visibility = _pageIndex > 0 ? Visibility.Visible : Visibility.Hidden;
            _nextButton.text = IsLastPage ? k_CloseText : k_NextText;
        }

        private void OnNext()
        {
            if (IsLastPage)
            {
                Close();
                return;
            }

            _pageIndex++;
            ShowPage();
        }

        private void OnBack()
        {
            if (_pageIndex == 0) return;

            _pageIndex--;
            ShowPage();
        }

        private void OpenSkipConfirm()
        {
            if (_skipConfirm != null) _skipConfirm.style.display = DisplayStyle.Flex;
        }

        private void CloseSkipConfirm()
        {
            if (_skipConfirm != null) _skipConfirm.style.display = DisplayStyle.None;
        }

        private void OnSkipYes() => Close();
    }
}

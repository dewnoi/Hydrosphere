using System;
using System.Collections.Generic;
using Hydrosphere.Controller;
using Hydrosphere.Structures;
using Hydrosphere.Utility;
using UnityEngine;
using UnityEngine.UIElements;

namespace Hydrosphere.UI
{
    // Build HUD
    public class BuildHUD : ModeHUD
    {
        // Name of element in uxml
        private const string k_MenuName = "BuildMenuRoot";
        private const string k_ItemsName = "ItemsContainer";
        private const string k_CategoriesName = "CategoriesContainer";
        private const string k_ItemButtonName = "ItemButton";
        private const string k_ItemIconName = "Icon";
        private const string k_ItemNameName = "ItemName";
        private const string k_CategoryButtonName = "CategoryButton";
        private const string k_InfoPanelName = "InfoPanel";
        private const string k_InfoNameName = "InfoName";
        private const string k_InfoDescriptionName = "InfoDescription";
        private const string k_InfoCostListName = "InfoCostList";
        private const string k_CostNameName = "CostName";
        private const string k_CostAmountName = "CostAmount";
        private const string k_NextPrevGuideName = "NextPrevStructure";
        private const string k_RotateGuideName = "RotateStructure";
        private const string k_PlaceGuideName = "PlaceStructure";
        private const string k_RemoveGuideName = "RemoveStructure";
        private const string k_ExitGuideName = "Exit";

        // USS class of the selected
        private const string k_SelectedClass = "selected";

        [SerializeField] private VisualTreeAsset _itemBox;
        [SerializeField] private VisualTreeAsset _categoryBox;
        [SerializeField] private VisualTreeAsset _costBox;

        private sealed class Item
        {
            public int OptionIndex;
            public StructureType Type;
            public VisualElement Element;
            public Button Button;
        }

        private sealed class Category
        {
            public StructureType? Type;
            public Button Button;
        }

        private sealed class CostRow
        {
            public ResourceType Type;
            public float Need;
            public float ShownHave = -1f;
            public Label Amount;
        }

        private VisualElement _itemsContainer;
        private VisualElement _categoriesContainer;
        private VisualElement _infoPanel;
        private Label _infoName;
        private Label _infoDescription;
        private VisualElement _infoCostList;

        private readonly List<Item> _items = new List<Item>();
        private readonly List<Category> _categories = new List<Category>();
        private readonly List<CostRow> _costRows = new List<CostRow>();

        private PlacementController _placement;
        private StructureType? _category;
        private int _hoverIndex = -1;

        protected override GameMode Mode => GameMode.Build;
        protected override string MenuName => k_MenuName;

        protected override void OnHudEnabled()
        {
            _itemsContainer = Require<VisualElement>(k_ItemsName);
            _categoriesContainer = Require<VisualElement>(k_CategoriesName);
            _infoPanel = Require<VisualElement>(k_InfoPanelName);
            _infoName = Require<Label>(k_InfoNameName);
            _infoDescription = Require<Label>(k_InfoDescriptionName);
            _infoCostList = Require<VisualElement>(k_InfoCostListName);

            BuildKeybindGuide();
        }

        protected override void OnHudDisabled()
        {
            if (_placement != null) _placement.SelectionChanged -= RefreshItemHighlight;
            _placement = null;

            _items.Clear();
            _categories.Clear();
            _costRows.Clear();
            _hoverIndex = -1;
            _category = null;
        }

        protected override void OnHudUpdate()
        {
            TryBindPlacement();

            if (_hoverIndex >= 0) RefreshCosts();
        }

        protected override void OnMenuVisibilityChanged(bool isVisible)
        {
            HideInfo();
        }

        // Try bind PlacementController
        private void TryBindPlacement()
        {
            if (_placement == null && PlacementController.Instance != null)
            {
                _placement = PlacementController.Instance;
                _placement.SelectionChanged += RefreshItemHighlight;
                BuildItems();
                BuildCategories();
                ApplyFilter();
                RefreshItemHighlight();
            }
        }

        private void BuildKeybindGuide()
        {
            SetGuideText(k_NextPrevGuideName, $"[{KeyLabel.Of(Keybinds.PreviousBuildOption)} / {KeyLabel.Of(Keybinds.NextBuildOption)}] Select");
            SetGuideText(k_RotateGuideName, $"[{KeyLabel.Of(Keybinds.RotateStructure)}] Rotate");
            SetGuideText(k_PlaceGuideName, $"[{KeyLabel.Of(Keybinds.PrimaryAction)}] Place");
            SetGuideText(k_RemoveGuideName, $"[{KeyLabel.Of(Keybinds.SecondaryAction)}] Remove");
            SetGuideText(k_ExitGuideName, $"[{KeyLabel.Of(Keybinds.Back)}] Exit");
        }

        private void SetGuideText(string labelName, string text)
        {
            Label label = Require<Label>(labelName);
            if (label != null) label.text = text;
        }

        private void BuildItems()
        {
            if (_itemsContainer == null) return;

            _itemsContainer.Clear();
            _items.Clear();

            if (_itemBox == null)
            {
                Debug.LogWarning("[BuildHud] Item template is not assigned.");
                return;
            }

            IReadOnlyList<PlaceableOption> options = _placement.Options;
            for (int i = 0; i < options.Count; i++)
            {
                int index = i;
                StructureData data = options[i].data;
                if (data == null) continue;

                TemplateContainer element = _itemBox.Instantiate();

                Button button = Require<Button>(k_ItemButtonName, element);
                Label nameLabel = Require<Label>(k_ItemNameName, element);
                Image icon = Require<Image>(k_ItemIconName, element);
                if (button == null || nameLabel == null || icon == null) continue;

                button.focusable = false;
                button.clicked += () => OnItemClicked(index);
                button.RegisterCallback<PointerEnterEvent>(_ => ShowInfo(index));
                button.RegisterCallback<PointerLeaveEvent>(_ => HideInfo());

                nameLabel.text = data.StructureName;
                icon.sprite = data.Sprite;

                StructureType type = (data as BuildableStructureData)?.StructureType ?? StructureType.Special;

                _itemsContainer.Add(element);
                _items.Add(new Item { OptionIndex = index, Type = type, Element = element, Button = button });
            }
        }

        // Build structure type
        private void BuildCategories()
        {
            if (_categoriesContainer == null) return;

            _categoriesContainer.Clear();
            _categories.Clear();

            if (_categoryBox == null)
            {
                Debug.LogWarning("[BuildHud] Category template is not assigned.");
                return;
            }

            AddCategory(null, "All");

            foreach (StructureType type in Enum.GetValues(typeof(StructureType)))
                AddCategory(type, type.ToString());
        }

        private void AddCategory(StructureType? type, string text)
        {
            TemplateContainer element = _categoryBox.Instantiate();

            Button button = Require<Button>(k_CategoryButtonName, element);
            if (button == null) return;

            button.focusable = false;
            button.text = text;
            button.clicked += () => OnCategoryClicked(type);

            _categoriesContainer.Add(element);
            _categories.Add(new Category { Type = type, Button = button });
        }

        private void OnItemClicked(int index)
        {
            if (_placement != null) _placement.Select(index);
        }

        private void OnCategoryClicked(StructureType? type)
        {
            _category = type;
            ApplyFilter();
        }

        private void ApplyFilter()
        {
            HideInfo();

            foreach (Item item in _items)
            {
                item.Element.style.display = !_category.HasValue || item.Type == _category.Value ? DisplayStyle.Flex : DisplayStyle.None;
            }

            RefreshCategoryHighlight();
        }

        private void RefreshItemHighlight()
        {
            if (_placement == null) return;

            foreach (Item item in _items)
                item.Button.EnableInClassList(k_SelectedClass, item.OptionIndex == _placement.SelectedIndex);
        }

        private void RefreshCategoryHighlight()
        {
            foreach (Category category in _categories)
                category.Button.EnableInClassList(k_SelectedClass, category.Type == _category);
        }

        // Hover info of an item
        private void ShowInfo(int index)
        {
            if (_infoPanel == null || _placement == null) return;

            StructureData data = _placement.Options[index].data;

            if (_infoName != null) _infoName.text = data.StructureName;

            if (_infoDescription != null)
            {
                _infoDescription.text = data.Description;
                _infoDescription.style.display = string.IsNullOrEmpty(data.Description) ? DisplayStyle.None : DisplayStyle.Flex;
            }

            BuildCostRows((data as BuildableStructureData)?.RequiredResource);

            _hoverIndex = index;
            _infoPanel.style.display = DisplayStyle.Flex;
            RefreshCosts();
        }

        private void HideInfo()
        {
            _hoverIndex = -1;
            if (_infoPanel != null) _infoPanel.style.display = DisplayStyle.None;
        }

        private void BuildCostRows(IReadOnlyList<ResourceAmount> costs)
        {
            if (_infoCostList == null) return;

            _infoCostList.Clear();
            _costRows.Clear();

            if (_costBox == null)
            {
                Debug.LogWarning("[BuildHud] Cost row template is not assigned.");
                return;
            }

            if (costs == null || costs.Count == 0) return;

            foreach (ResourceAmount cost in costs)
            {
                CostRow row = AddCostRow(cost.Type.ToString());
                if (row == null) continue;

                row.Type = cost.Type;
                row.Need = cost.Amount;
                _costRows.Add(row);
            }
        }

        private CostRow AddCostRow(string nameText)
        {
            TemplateContainer element = _costBox.Instantiate();

            Label nameLabel = Require<Label>(k_CostNameName, element);
            Label amountLabel = Require<Label>(k_CostAmountName, element);
            if (nameLabel == null || amountLabel == null) return null;

            nameLabel.text = nameText;
            amountLabel.text = string.Empty;

            _infoCostList.Add(element);
            return new CostRow { Amount = amountLabel };
        }

        // Owned resources change while the info is open
        private void RefreshCosts()
        {
            ResourceInventory inventory = ResourceInventory.Instance;
            foreach (CostRow row in _costRows)
            {
                float have = inventory != null ? inventory.Get(row.Type) : row.Need;
                if (have == row.ShownHave) continue;

                row.ShownHave = have;
                row.Amount.text = $"{have} / {row.Need}";
            }
        }
    }
}
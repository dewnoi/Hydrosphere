using System;
using System.Collections.Generic;
using Hydrosphere.Controller;
using Hydrosphere.Structures;
using Hydrosphere.Utility;
using UnityEngine;
using UnityEngine.UIElements;

namespace Hydrosphere.UI
{
    /*  Build menu, shown while the Build mode is active. Items are the options of PlacementController,
     *  filtered by the structure type (category). Item and category buttons are built from UXML templates,
     *  all styling lives in UXML/USS, this script only fills in the content.
     *
     *  UI_BuildHUD.uxml:     VisualElement "BuildMenuRoot", Button "CloseBtn", VisualElement "ItemsContainer", VisualElement "CategoriesContainer"
     *  Item template:        Button "ItemButton", Image "Icon", Label "ItemName"
     *  Category template:    Button "CategoryButton"
     *  Hover info (in BuildMenuRoot): VisualElement "InfoPanel", Label "InfoName", Label "InfoDescription", VisualElement "InfoCostList"
     *  Cost row template:    Label "CostName", Label "CostAmount" (gets the class "short" while the player has less than needed)
     *  The selected item and category get the USS class "selected".
     *  Deliberately NOT a ScreenBase, screens block input and hard-pause the game.
     */
    [RequireComponent(typeof(UIDocument))]
    public class BuildHud : MonoBehaviour
    {
        private const string k_MenuName = "BuildMenuRoot";
        private const string k_CloseButtonName = "CloseBtn";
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

        private const string k_SelectedClass = "selected";
        private const string k_ShortClass = "short";
        private const string k_FreeText = "Free";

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
            public StructureType Type;
            public Button Button;
        }

        private sealed class CostRow
        {
            public ResourceType Type;
            public float Need;
            public float ShownHave = -1f;
            public Label Amount;
        }

        private VisualElement _root;
        private VisualElement _menu;
        private Button _closeButton;
        private VisualElement _itemsContainer;
        private VisualElement _categoriesContainer;
        private VisualElement _infoPanel;
        private Label _infoName;
        private Label _infoDescription;
        private VisualElement _infoCostList;

        private readonly List<Item> _items = new List<Item>();
        private readonly List<Category> _categories = new List<Category>();
        private readonly List<CostRow> _costRows = new List<CostRow>();

        private GameModeManager _modes;
        private PlacementController _placement;
        private StructureType _category;
        private int _hoverIndex = -1;

        private void OnEnable()
        {
            _root = GetComponent<UIDocument>().rootVisualElement;
            if (_root == null)
            {
                Debug.LogError("[BuildHud] rootVisualElement is null");
                return;
            }

            _menu = Require<VisualElement>(k_MenuName);
            _closeButton = Require<Button>(k_CloseButtonName);
            _itemsContainer = Require<VisualElement>(k_ItemsName);
            _categoriesContainer = Require<VisualElement>(k_CategoriesName);
            _infoPanel = Require<VisualElement>(k_InfoPanelName);
            _infoName = Require<Label>(k_InfoNameName);
            _infoDescription = Require<Label>(k_InfoDescriptionName);
            _infoCostList = Require<VisualElement>(k_InfoCostListName);

            // Not focusable, otherwise Space / Enter would press the last clicked button.
            if (_closeButton != null)
            {
                _closeButton.focusable = false;
                _closeButton.clicked += OnCloseClicked;
            }

            ShowMenu(false);

            UIPointer.Register(_root);
        }

        private void OnDisable()
        {
            if (_closeButton != null) _closeButton.clicked -= OnCloseClicked;

            if (_modes != null) _modes.ModeChanged -= OnModeChanged;
            if (_placement != null) _placement.SelectionChanged -= RefreshSelection;
            _modes = null;
            _placement = null;

            UIPointer.Unregister(_root);

            _items.Clear();
            _categories.Clear();
            _costRows.Clear();
            _hoverIndex = -1;
            _category = default;
            _root = null;
        }

        private void Update()
        {
            if (_root == null) return;

            TryBind();

            if (_hoverIndex >= 0) RefreshCosts();

            // Screens (pause, settings) block input, the HUD must not stay clickable behind them.
            _root.style.display = GameInput.IsBlocked ? DisplayStyle.None : DisplayStyle.Flex;
        }

        // GameModeManager / PlacementController may be created after this HUD, so bind when they exist.
        private void TryBind()
        {
            if (_modes == null && GameModeManager.Instance != null)
            {
                _modes = GameModeManager.Instance;
                _modes.ModeChanged += OnModeChanged;
                OnModeChanged(_modes.CurrentMode);
            }

            if (_placement == null && PlacementController.Instance != null)
            {
                _placement = PlacementController.Instance;
                _placement.SelectionChanged += RefreshSelection;
                BuildItems();
                BuildCategories();
                ApplyFilter();
                RefreshSelection();
            }
        }

        private void OnCloseClicked()
        {
            if (_modes != null) _modes.SetMode(GameMode.None);
        }

        private void OnModeChanged(GameMode mode)
        {
            ShowMenu(mode == GameMode.Build);
        }

        private void ShowMenu(bool isBuilding)
        {
            HideInfo();

            if (_menu != null) _menu.style.display = isBuilding ? DisplayStyle.Flex : DisplayStyle.None;

            if (isBuilding) RefreshSelection();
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
                button.RegisterCallback<PointerEnterEvent>(_ => ShowInfo(index, button));
                button.RegisterCallback<PointerLeaveEvent>(_ => HideInfo());

                nameLabel.text = data.StructureName;
                icon.sprite = data.Sprite;

                _itemsContainer.Add(element);
                _items.Add(new Item { OptionIndex = index, Type = data.StructureType, Element = element, Button = button });
            }
        }

        // One button per structure type, a type without any structure just shows an empty list.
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

            foreach (StructureType type in Enum.GetValues(typeof(StructureType)))
                AddCategory(type, type.ToString());
        }

        private void AddCategory(StructureType type, string text)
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

        private void OnCategoryClicked(StructureType type)
        {
            _category = type;
            ApplyFilter();
        }

        private void ApplyFilter()
        {
            HideInfo();

            foreach (Item item in _items)
            {
                item.Element.style.display = item.Type == _category ? DisplayStyle.Flex : DisplayStyle.None;
            }

            foreach (Category category in _categories)
                category.Button.EnableInClassList(k_SelectedClass, category.Type == _category);
        }

        // Selected structure or its facing changed.
        private void RefreshSelection()
        {
            if (_placement == null) return;

            int selected = _placement.SelectedIndex;
            foreach (Item item in _items)
            {
                bool isSelected = item.OptionIndex == selected;
                item.Button.EnableInClassList(k_SelectedClass, isSelected);

                // Follow the selection (keys 1 / 2), so the selected structure is always in the shown category.
                if (isSelected && item.Type != _category)
                {
                    _category = item.Type;
                    ApplyFilter();
                }
            }
        }

        // Hover info of an item: name, short description and what it costs.
        private void ShowInfo(int index, VisualElement anchor)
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
            PositionInfo(anchor);
            RefreshCosts();
        }

        // The panel sits above the hovered item with their left edges lined up, kept inside the menu.
        private void PositionInfo(VisualElement anchor)
        {
            if (_menu == null) return;

            Rect menuBound = _menu.worldBound;
            float left = anchor.worldBound.x - menuBound.x - _menu.resolvedStyle.borderLeftWidth;

            float width = _infoPanel.resolvedStyle.width;
            if (!float.IsNaN(width) && width > 0f)
                left = Mathf.Min(left, menuBound.width - width);

            _infoPanel.style.left = Mathf.Max(0f, left);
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

            if (costs == null || costs.Count == 0)
            {
                AddCostRow(k_FreeText);
                return;
            }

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

        // Owned resources change while the info is open.
        private void RefreshCosts()
        {
            ResourceInventory inventory = ResourceInventory.Instance;
            foreach (CostRow row in _costRows)
            {
                float have = inventory != null ? inventory.Get(row.Type) : row.Need;
                if (have == row.ShownHave) continue;

                row.ShownHave = have;
                row.Amount.text = $"{have} / {row.Need}";
                row.Amount.EnableInClassList(k_ShortClass, have < row.Need);
            }
        }

        private T Require<T>(string name, VisualElement parent = null) where T : VisualElement
            => UIQuery.Require<T>(parent ?? _root, name, nameof(BuildHud));
    }
}
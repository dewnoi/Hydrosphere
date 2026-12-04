using Hydrosphere.Utility;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace Hydrosphere.UI
{
    //  Bottom bar of mode buttons
    [RequireComponent(typeof(UIDocument))]
    public class ModeBar : MonoBehaviour
    {
        // Name of element in uxml
        private const string k_ContainerName = "BottomContainer";
        private const string k_ButtonName = "ModeButton";
        private const string k_NameLabelName = "ModeName";
        private const string k_IconName = "Icon";

        [SerializeField] private ModeCatalog _catalog;
        [SerializeField] private VisualTreeAsset _modeBox;

        private VisualElement _root;
        private VisualElement _container;
        private GameModeManager _modes;

        private void OnEnable()
        {
            _root = GetComponent<UIDocument>().rootVisualElement;
            if (_root == null)
            {
                Debug.LogError("[PlayerHUD] rootVisualElement is null");
                return;
            }

            _container = Require<VisualElement>(k_ContainerName);
            if (_container == null) return;

            BuildButtons();

            UIPointer.Register(_root);
        }

        private void OnDisable()
        {
            _modes = null;

            UIPointer.Unregister(_root);
            _container?.Clear();
            _container = null;
            _root = null;
        }

        private void Update()
        {
            if (_container == null) return;

            if (_modes == null && GameModeManager.Instance != null)
                _modes = GameModeManager.Instance;

            bool noModeActive = _modes != null && !_modes.IsAnyModeActive;
            bool isVisible = noModeActive && !GameInput.IsBlocked;
            _container.style.display = isVisible ? DisplayStyle.Flex : DisplayStyle.None;
        }

        private void BuildButtons()
        {
            _container.Clear();

            if (_catalog == null)
            {
                Debug.LogWarning("[PlayerHUD] Mode catalog is not assigned.");
                return;
            }

            if (_modeBox == null)
            {
                Debug.LogWarning("[PlayerHUD] Button template is not assigned.");
                return;
            }

            foreach (ModeCatalog.Entry entry in _catalog.Entries)
            {
                if (entry.Mode == GameMode.None) continue;

                GameMode mode = entry.Mode;

                TemplateContainer item = _modeBox.Instantiate();

                Button button = Require<Button>(k_ButtonName, item);
                Label nameLabel = Require<Label>(k_NameLabelName, item);
                if (button == null || nameLabel == null) continue;

                button.focusable = false;
                button.clicked += () => OnModeClicked(mode);

                nameLabel.text = GetModeText(entry);

                Image icon = Require<Image>(k_IconName, item);
                if (icon != null)
                {
                    icon.sprite = entry.Icon;
                    icon.style.display = entry.Icon != null ? DisplayStyle.Flex : DisplayStyle.None;
                }

                _container.Add(item);
            }
        }

        private T Require<T>(string name, VisualElement parent = null) where T : VisualElement
            => UIQuery.Require<T>(parent ?? _root, name, nameof(ModeBar));

  
        private static string GetModeText(ModeCatalog.Entry entry)
        {
            if (string.IsNullOrEmpty(entry.KeybindName))
            {
                Debug.LogWarning($"[PlayerHUD] '{entry.Label}' has no keybind name.");
                return entry.Label;
            }

            if (!Keybinds.TryGetKey(entry.KeybindName, out Key key))
            {
                Debug.LogWarning($"[PlayerHUD] No keybind named '{entry.KeybindName}' for '{entry.Label}'.");
                return entry.Label;
            }

            return $"{entry.Label} ({KeyLabel.Of(key)})";
        }

        private void OnModeClicked(GameMode mode)
        {
            if (_modes != null) _modes.SetMode(mode);
        }
    }
}
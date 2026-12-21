using System;
using System.Collections.Generic;
using System.Linq;
using EFT;
using EFT.Communications;
using EFT.InventoryLogic;
using EFT.Trading;
using EFT.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace RepairAllEquipped
{
    /// <summary>
    /// The REPAIR ALL button and trader drop-down, placed just above the weight/health bar on the
    /// character screen. Styling is copied from the build panel's preset-name field so it matches the game UI.
    /// </summary>
    public class RepairAllControls : MonoBehaviour
    {
        private struct Style
        {
            public Image Background;
            public TextMeshProUGUI Text;
            public float FallbackHeight;
        }

        private const float InnerGap = 8f;
        private const float OptionHeightFactor = 0.85f;

        private const float CheckboxSize = 16f;
        private const float CheckboxBorder = 2f;
        private const float CheckboxLeft = 12f;

        private static readonly Color ListBackground = new Color(0.06f, 0.07f, 0.075f, 0.97f);
        private static readonly Color SelectedText = new Color(0.89f, 0.78f, 0.47f, 1f);
        private static readonly Color CheckboxEdge = new Color(0.55f, 0.55f, 0.52f, 1f);

        private RectTransform _root;
        private RectTransform _parentRect;
        private RectTransform _anchorRect;
        private Style _style;

        private Button _repairButton;
        private RectTransform _repairRect;
        private HoverTooltip _repairTooltip;
        private Button _kitsButton;
        private RectTransform _kitsRect;
        private TextMeshProUGUI _kitsLabel;
        private Color _kitsLabelColour;
        private Image _kitsCheckFill;
        private HoverTooltip _kitsTooltip;
        private Button _selectorButton;
        private RectTransform _selectorRect;
        private TextMeshProUGUI _selectorLabel;
        private RectTransform _listRect;

        private InventoryEquipment _equipment;
        private Profile _profile;
        private bool _busy;

        public static RepairAllControls GetOrCreate(EquipmentBuildPanel panel)
        {
            BuildPanelWatcher watcher = panel.GetComponent<BuildPanelWatcher>();
            if (watcher != null && watcher.Controls != null)
            {
                return watcher.Controls;
            }

            ItemsPanel itemsPanel = panel.GetComponentInParent<ItemsPanel>(true);
            RectTransform statsBar = itemsPanel != null && itemsPanel._healthParametersPanel != null
                ? itemsPanel._healthParametersPanel.transform as RectTransform
                : null;
            if (statsBar == null)
            {
                Plugin.Log.LogWarning($"{Plugin.PluginName}: couldn't find the weight/health bar, button not added.");
                return null;
            }

            // Own canvas so the controls draw above the panel and receive clicks.
            var go = new GameObject("RepairAllControls", typeof(RectTransform));
            go.transform.SetParent(itemsPanel.transform, false);
            go.transform.SetAsLastSibling();
            go.AddComponent<LayoutElement>().ignoreLayout = true;
            go.AddComponent<Canvas>();
            go.AddComponent<GraphicRaycaster>();

            var controls = go.AddComponent<RepairAllControls>();
            controls.Build(panel, statsBar);

            if (watcher == null)
            {
                watcher = panel.gameObject.AddComponent<BuildPanelWatcher>();
            }
            watcher.Controls = controls;
            return controls;
        }

        private void Build(EquipmentBuildPanel panel, RectTransform anchor)
        {
            _root = (RectTransform)transform;
            _parentRect = (RectTransform)transform.parent;
            _anchorRect = anchor;
            _style = new Style
            {
                Background = FindNameFieldBackground(panel),
                Text = panel._lastPresetName,
                FallbackHeight = 40f
            };

            _root.anchorMin = _root.anchorMax = new Vector2(0.5f, 0.5f);
            _root.pivot = Vector2.zero;

            _repairButton = MakeButton(_root, "RepairAllButton", "REPAIR ALL", true, out _);
            _repairRect = (RectTransform)_repairButton.transform;
            _repairButton.onClick.AddListener(OnRepairClicked);
            _repairTooltip = _repairButton.gameObject.AddComponent<HoverTooltip>();
            _repairTooltip.GetText = RepairAllService.DescribeRepairButton;

            BuildKitsToggle();

            _selectorButton = MakeButton(_root, "TraderSelector", "", true, out _selectorLabel);
            _selectorRect = (RectTransform)_selectorButton.transform;
            _selectorLabel.alignment = TextAlignmentOptions.Left;
            _selectorLabel.margin = new Vector4(12f, 0f, 30f, 0f);
            AddChevron(_selectorRect);
            _selectorButton.onClick.AddListener(ToggleList);

            var list = new GameObject("TraderList", typeof(RectTransform));
            list.transform.SetParent(_root, false);
            _listRect = (RectTransform)list.transform;
            list.AddComponent<Image>().color = ListBackground;
            list.SetActive(false);

            Plugin.OffsetX.SettingChanged += OnSettingChanged;
            Plugin.TextSize.SettingChanged += OnSettingChanged;
            Plugin.OffsetY.SettingChanged += OnSettingChanged;
            Plugin.ButtonWidth.SettingChanged += OnSettingChanged;
            Plugin.TraderListWidth.SettingChanged += OnSettingChanged;
            Plugin.Height.SettingChanged += OnSettingChanged;
            Plugin.Trader.SettingChanged += OnSettingChanged;
            Plugin.KitsToggleWidth.SettingChanged += OnSettingChanged;
            Plugin.UseRepairKits.SettingChanged += OnSettingChanged;

            ApplyLayout();
            RefreshSelectorLabel();
            RefreshKitsToggle();
        }

        /// <summary>The KITS box: a checkbox and label that turn gold when repair kits are used.</summary>
        private void BuildKitsToggle()
        {
            _kitsButton = MakeButton(_root, "KitsToggle", "KITS", true, out _kitsLabel);
            _kitsRect = (RectTransform)_kitsButton.transform;
            _kitsLabel.alignment = TextAlignmentOptions.Left;
            _kitsLabel.margin = new Vector4(CheckboxLeft + CheckboxSize + 10f, 0f, 8f, 0f);
            _kitsLabelColour = _kitsLabel.color;
            _kitsButton.onClick.AddListener(() =>
            {
                CloseList();
                Plugin.UseRepairKits.Value = !Plugin.UseRepairKits.Value;
            });

            var box = new GameObject("Checkbox", typeof(RectTransform));
            box.transform.SetParent(_kitsRect, false);
            Image edge = box.AddComponent<Image>();
            edge.color = CheckboxEdge;
            edge.raycastTarget = false;
            var boxRect = (RectTransform)box.transform;
            boxRect.anchorMin = boxRect.anchorMax = new Vector2(0f, 0.5f);
            boxRect.pivot = new Vector2(0f, 0.5f);
            boxRect.anchoredPosition = new Vector2(CheckboxLeft, 0f);
            boxRect.sizeDelta = new Vector2(CheckboxSize, CheckboxSize);

            GameObject fill = NewChild(box.transform, "Fill");
            var fillRect = (RectTransform)fill.transform;
            fillRect.offsetMin = new Vector2(CheckboxBorder, CheckboxBorder);
            fillRect.offsetMax = new Vector2(-CheckboxBorder, -CheckboxBorder);
            _kitsCheckFill = fill.AddComponent<Image>();
            _kitsCheckFill.raycastTarget = false;

            _kitsTooltip = _kitsButton.gameObject.AddComponent<HoverTooltip>();
            _kitsTooltip.GetText = RepairAllService.DescribeStashKits;
        }

        private void RefreshKitsToggle()
        {
            if (_kitsLabel == null)
            {
                return;
            }

            bool on = Plugin.UseRepairKits.Value;
            _kitsLabel.color = on ? SelectedText : _kitsLabelColour;
            _kitsCheckFill.color = on ? SelectedText : ListBackground;
        }

        public void SetVisible(bool visible)
        {
            if (this != null && gameObject.activeSelf != visible)
            {
                gameObject.SetActive(visible);
            }
        }

        public void Bind(InventoryEquipment equipment, Profile profile)
        {
            _equipment = equipment;
            _profile = profile;
            gameObject.SetActive(true);
            UpdateSorting();
            ApplyLayout();
            RefreshSelectorLabel();
        }

        private void OnEnable()
        {
            UpdateSorting();
        }

        private void OnDisable()
        {
            CloseList();
        }

        private void OnDestroy()
        {
            Plugin.OffsetX.SettingChanged -= OnSettingChanged;
            Plugin.TextSize.SettingChanged -= OnSettingChanged;
            Plugin.OffsetY.SettingChanged -= OnSettingChanged;
            Plugin.ButtonWidth.SettingChanged -= OnSettingChanged;
            Plugin.TraderListWidth.SettingChanged -= OnSettingChanged;
            Plugin.Height.SettingChanged -= OnSettingChanged;
            Plugin.Trader.SettingChanged -= OnSettingChanged;
            Plugin.KitsToggleWidth.SettingChanged -= OnSettingChanged;
            Plugin.UseRepairKits.SettingChanged -= OnSettingChanged;
        }

        private void LateUpdate()
        {
            // The stats bar can move (window resize, panel animations), so keep following it.
            ApplyLayout();
        }

        private void Update()
        {
            // Close the drop-down when clicking anywhere outside it.
            if (_listRect.gameObject.activeSelf
                && Input.GetMouseButtonDown(0)
                && !RectTransformUtility.RectangleContainsScreenPoint(_listRect, Input.mousePosition, null)
                && !RectTransformUtility.RectangleContainsScreenPoint(_selectorRect, Input.mousePosition, null))
            {
                CloseList();
            }
        }

        private void OnSettingChanged(object sender, EventArgs e)
        {
            if (this == null)
            {
                return;
            }

            ApplyLayout();
            RefreshTextSizes();
            RefreshSelectorLabel();
            RefreshKitsToggle();
        }

        /// <summary>Draw one layer above whatever canvas we're inside.</summary>
        private void UpdateSorting()
        {
            Canvas canvas = GetComponent<Canvas>();
            if (canvas == null || transform.parent == null)
            {
                return;
            }

            Canvas parentCanvas = transform.parent.GetComponentInParent<Canvas>();
            canvas.overrideSorting = true;
            canvas.sortingLayerID = parentCanvas != null ? parentCanvas.sortingLayerID : 0;
            canvas.sortingOrder = (parentCanvas != null ? parentCanvas.sortingOrder : 0) + 1;
        }

        private float ControlHeight()
        {
            return Plugin.Height.Value > 1f ? Plugin.Height.Value : _style.FallbackHeight;
        }

        private void ApplyLayout()
        {
            if (_root == null)
            {
                return;
            }

            float height = ControlHeight();
            float buttonWidth = Plugin.ButtonWidth.Value;
            float kitsWidth = Plugin.KitsToggleWidth.Value;
            float listWidth = Plugin.TraderListWidth.Value;
            float selectorX = buttonWidth + InnerGap + kitsWidth + InnerGap;

            // Top-left corner of the stats bar, in our parent's space (relative to its centre, matching our anchors).
            Vector2 topLeft = _parentRect.InverseTransformPoint(
                _anchorRect.TransformPoint(new Vector3(_anchorRect.rect.xMin, _anchorRect.rect.yMax, 0f)));
            Vector2 position = topLeft - _parentRect.rect.center + new Vector2(Plugin.OffsetX.Value, Plugin.OffsetY.Value);
            if ((_root.anchoredPosition - position).sqrMagnitude > 0.01f)
            {
                _root.anchoredPosition = position;
            }

            var size = new Vector2(selectorX + listWidth, height);
            if ((_root.sizeDelta - size).sqrMagnitude > 0.01f)
            {
                _root.sizeDelta = size;
            }

            Place(_repairRect, 0f, buttonWidth, height);
            Place(_kitsRect, buttonWidth + InnerGap, kitsWidth, height);
            Place(_selectorRect, selectorX, listWidth, height);

            // The drop-down opens upwards, directly above the selector.
            _listRect.anchorMin = _listRect.anchorMax = Vector2.zero;
            _listRect.pivot = Vector2.zero;
            _listRect.anchoredPosition = new Vector2(selectorX, height + 2f);
        }

        private static void Place(RectTransform rect, float x, float width, float height)
        {
            rect.anchorMin = rect.anchorMax = Vector2.zero;
            rect.pivot = Vector2.zero;
            rect.anchoredPosition = new Vector2(x, 0f);
            rect.sizeDelta = new Vector2(width, height);
        }

        private void ToggleList()
        {
            if (_listRect.gameObject.activeSelf)
            {
                CloseList();
            }
            else
            {
                OpenList();
            }
        }

        private void CloseList()
        {
            if (_listRect != null)
            {
                _listRect.gameObject.SetActive(false);
            }
        }

        private void OpenList()
        {
            // Rebuild the options each time - the trader list depends on the current session.
            foreach (Transform child in _listRect.Cast<Transform>().ToList())
            {
                Destroy(child.gameObject);
            }

            var options = RepairAllService.GetRepairTraders()
                .Select(t => (Id: t.Id, Label: t.LocalizedName.ToUpperInvariant()))
                .ToList();

            string selectedId = RepairAllService.ResolveTraderId(Plugin.Trader.Value);
            float optionHeight = Mathf.Round(ControlHeight() * OptionHeightFactor);
            RefreshTextSizes();
            float width = Plugin.TraderListWidth.Value;

            for (int i = 0; i < options.Count; i++)
            {
                string id = options[i].Id;
                Button button = MakeButton(_listRect, "Option_" + id, options[i].Label, false, out TextMeshProUGUI label);
                label.alignment = TextAlignmentOptions.Left;
                label.margin = new Vector4(12f, 0f, 8f, 0f);
                if (id == selectedId)
                {
                    label.color = SelectedText;
                }

                var rect = (RectTransform)button.transform;
                rect.anchorMin = rect.anchorMax = new Vector2(0f, 1f);
                rect.pivot = new Vector2(0f, 1f);
                rect.anchoredPosition = new Vector2(0f, -i * optionHeight);
                rect.sizeDelta = new Vector2(width, optionHeight);

                button.onClick.AddListener(() =>
                {
                    Plugin.Trader.Value = id;
                    CloseList();
                    RefreshSelectorLabel();
                });
            }

            _listRect.sizeDelta = new Vector2(width, optionHeight * options.Count);
            _listRect.gameObject.SetActive(true);
        }

        private void RefreshSelectorLabel()
        {
            if (_selectorLabel == null)
            {
                return;
            }

            string id = RepairAllService.ResolveTraderId(Plugin.Trader.Value);
            Trader trader = id == null ? null : RepairAllService.GetRepairTraders().FirstOrDefault(t => t.Id == id);

            if (trader != null)
            {
                _selectorLabel.text = trader.LocalizedName.ToUpperInvariant();
            }
            else
            {
                // No traders loaded yet, or a trader that isn't available right now - show the raw setting.
                _selectorLabel.text = id == null ? "TRADER" : Plugin.Trader.Value.ToUpperInvariant();
            }
        }

        private async void OnRepairClicked()
        {
            CloseList();
            _kitsTooltip?.Hide();
            _repairTooltip?.Hide();
            if (_busy)
            {
                return;
            }

            if (_equipment == null || _profile == null)
            {
                NotificationManager.DisplayWarningNotification($"{Plugin.PluginName}: equipment not loaded yet.");
                return;
            }

            _busy = true;
            _repairButton.interactable = false;
            try
            {
                await RepairAllService.Run(_equipment, _profile);
            }
            catch (Exception ex)
            {
                Plugin.Log.LogError($"{Plugin.PluginName} failed: {ex}");
                NotificationManager.DisplayWarningNotification($"{Plugin.PluginName} failed, see BepInEx\\LogOutput.log.");
            }
            finally
            {
                _busy = false;
                if (this != null && _repairButton != null)
                {
                    _repairButton.interactable = true;
                }
            }
        }

        private Button MakeButton(Transform parent, string name, string text, bool withBackground, out TextMeshProUGUI label)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);

            if (withBackground)
            {
                Image image = go.AddComponent<Image>();
                image.raycastTarget = false;
                Image source = _style.Background;
                if (source != null)
                {
                    image.sprite = source.sprite;
                    image.type = source.type;
                    image.color = source.color;
                    image.material = source.material;
                    image.pixelsPerUnitMultiplier = source.pixelsPerUnitMultiplier;
                }
                else
                {
                    image.color = new Color(0.1f, 0.11f, 0.12f, 0.85f);
                }
            }

            // Transparent overlay that the button tints on hover/press.
            Image hover = NewChild(go.transform, "Hover").AddComponent<Image>();
            hover.color = Color.white;

            Button button = go.AddComponent<Button>();
            button.targetGraphic = hover;
            button.transition = Selectable.Transition.ColorTint;
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            button.colors = new ColorBlock
            {
                normalColor = new Color(1f, 1f, 1f, 0f),
                highlightedColor = new Color(1f, 1f, 1f, 0.08f),
                pressedColor = new Color(1f, 1f, 1f, 0.16f),
                selectedColor = new Color(1f, 1f, 1f, 0f),
                disabledColor = new Color(0f, 0f, 0f, 0.35f),
                colorMultiplier = 1f,
                fadeDuration = 0.08f
            };

            label = NewChild(go.transform, "Label").AddComponent<TextMeshProUGUI>();
            label.text = text;
            label.alignment = TextAlignmentOptions.Center;
            label.raycastTarget = false;
            label.enableWordWrapping = false;
            label.overflowMode = TextOverflowModes.Ellipsis;
            CopyTextStyle(label);
            return button;
        }

        private void CopyTextStyle(TextMeshProUGUI label)
        {
            TextMeshProUGUI source = _style.Text;
            if (source != null)
            {
                label.font = source.font;
                label.fontSharedMaterial = source.fontSharedMaterial;
                label.color = source.color;
                label.fontStyle = source.fontStyle;
                label.characterSpacing = source.characterSpacing;
            }
            ApplyTextSize(label);
        }

        private static void ApplyTextSize(TextMeshProUGUI label)
        {
            float size = Mathf.Max(8f, Plugin.TextSize.Value);
            label.enableAutoSizing = true;
            label.fontSizeMax = size;
            label.fontSizeMin = Mathf.Min(size, 10f);
            label.fontSize = size;
        }

        private void RefreshTextSizes()
        {
            foreach (TextMeshProUGUI text in _root.GetComponentsInChildren<TextMeshProUGUI>(true))
            {
                if (text.name == "Chevron")
                {
                    text.enableAutoSizing = false;
                    text.fontSize = Plugin.TextSize.Value * 0.8f;
                }
                else
                {
                    ApplyTextSize(text);
                }
            }
        }

        private void AddChevron(RectTransform selector)
        {
            TextMeshProUGUI chevron = NewChild(selector, "Chevron").AddComponent<TextMeshProUGUI>();
            CopyTextStyle(chevron);
            chevron.enableAutoSizing = false;
            chevron.fontSize = Plugin.TextSize.Value * 0.8f;
            chevron.text = ">";
            chevron.alignment = TextAlignmentOptions.Center;
            chevron.raycastTarget = false;

            RectTransform rect = chevron.rectTransform;
            rect.anchorMin = rect.anchorMax = new Vector2(1f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = new Vector2(-16f, 0f);
            rect.sizeDelta = new Vector2(20f, 20f);
            rect.localRotation = Quaternion.Euler(0f, 0f, 90f); // ">" rotated to point up
        }

        private static GameObject NewChild(Transform parent, string name)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rect = (RectTransform)go.transform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            return go;
        }

        /// <summary>Finds the background image behind the preset-name field, to reuse its look.</summary>
        private static Image FindNameFieldBackground(EquipmentBuildPanel panel)
        {
            Transform t = panel._lastPresetName != null ? panel._lastPresetName.transform : null;
            while (t != null && t != panel.transform)
            {
                Image image = t.GetComponent<Image>();
                if (image != null && image.sprite != null)
                {
                    return image;
                }
                t = t.parent;
            }

            return panel._presetSaveButton != null ? panel._presetSaveButton.targetGraphic as Image : null;
        }
    }
}

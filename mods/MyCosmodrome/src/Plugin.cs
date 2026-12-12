using BepInEx;
using Game.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace UniversumMods.MyCosmodrome
{
    [BepInPlugin("io.github.yousoudev.mycosmodrome", "MyCosmodrome", "1.0.0")]
    public sealed class Plugin : BaseUnityPlugin
    {
        CosmodromePanel panel;
        StampBackground background;
        TextMeshProUGUI label;
        string city;

        void LateUpdate()
        {
            var ui = UIController.Instance;
            if (!ui || ui.CreatedPanelsByType == null ||
                !ui.CreatedPanelsByType.TryGetValue(UIPanelType.Cosmodrome, out var current) ||
                !(current is CosmodromePanel open) || !open || !open.isActiveAndEnabled) return;

            if (open != panel)
            {
                Detach();
                panel = open;
                Attach();
            }

            if (!label || !background) return;
            var name = panel.cosmodrome?.Planet?.SettlementController?.CityName;
            if (name == city) return;
            city = name;
            bool hasName = !string.IsNullOrWhiteSpace(name);
            label.text = hasName ? "MADE IN " + name.Trim().ToUpperInvariant() : "";
            background.enabled = hasName;
        }

        void Attach()
        {
            var holder = panel.bottomPanel ? panel.bottomPanel.transform.Find("Resource Info Holder") : null;
            var image = holder ? holder.GetComponent<Image>() : null;
            if (!StampBackground.Supports(image) || !panel.OrderText || !panel.OrderText.font)
            {
                Logger.LogWarning("Unrecognized cosmodrome footer. Leaving the original artwork intact.");
                return;
            }

            var rect = (RectTransform)new GameObject("MyCosmodrome", typeof(RectTransform)).transform;
            rect.SetParent(holder, false);
            rect.anchorMin = rect.anchorMax = StampBackground.Center;
            rect.sizeDelta = new Vector2(440, 30);
            rect.anchoredPosition = Vector2.zero;

            label = rect.gameObject.AddComponent<TextMeshProUGUI>();
            label.raycastTarget = false;
            label.font = panel.OrderText.font;
            label.richText = false;
            label.parseCtrlCharacters = false;
            label.enableWordWrapping = false;
            label.alignment = TextAlignmentOptions.Midline;
            label.characterSpacing = 2;
            label.enableAutoSizing = true;
            label.fontSizeMin = 10;
            label.fontSizeMax = 20.5f;
            label.overflowMode = TextOverflowModes.Ellipsis;
            label.color = new Color(1, 1, 1, QualitySettings.activeColorSpace == ColorSpace.Linear ? 0.065f : 0.135f);

            background = holder.gameObject.AddComponent<StampBackground>();
            background.enabled = false;
        }

        void Detach()
        {
            if (background) Destroy(background);
            if (label) Destroy(label.gameObject);
            city = null;
            background = null;
            label = null;
            panel = null;
        }

        void OnDestroy() => Detach();
    }
}

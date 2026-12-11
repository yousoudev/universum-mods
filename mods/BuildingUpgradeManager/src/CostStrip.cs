using System;
using System.Collections.Generic;
using Game;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using MaterialType = Game.Configs.ResourceConfig.ResourceType;

namespace UniversumMods.BuildingUpgrades
{
    public sealed class MaterialHover : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        internal Action<string> Show;
        internal string Description;
        bool showing;
        public void OnPointerEnter(PointerEventData data) { showing = true; Show?.Invoke(Description); }
        public void OnPointerExit(PointerEventData data) => Clear();
        void OnDisable() => Clear();
        void Clear() { if (showing) Show?.Invoke(null); showing = false; }
    }

    internal sealed class CostStrip
    {
        sealed class Chip
        {
            internal RectTransform Root;
            internal Image Icon;
            internal Text Amount;
            internal MaterialHover Hover;
            internal MaterialType? Type;
            internal long Value = -1, Stock = -1;
        }

        internal const int CellWidth = 80, CellHeight = 24;
        readonly List<Chip> cells = new List<Chip>();
        readonly NativeSkin skin;
        readonly RectTransform root;
        readonly Action<string> tooltip;

        internal CostStrip(NativeSkin skin, RectTransform root, Action<string> tooltip)
        {
            this.skin = skin;
            this.root = root;
            this.tooltip = tooltip;
        }

        Chip Create()
        {
            var cell = NativeSkin.Rect("Material", root);
            var icon = NativeSkin.Rect("Icon", cell).gameObject.AddComponent<Image>();
            icon.preserveAspect = true;
            NativeSkin.Box(icon.rectTransform, 0, 2, 20, 20);
            var hover = icon.gameObject.AddComponent<MaterialHover>();
            hover.Show = tooltip;
            var text = skin.Label(cell, "", 15, TextAnchor.MiddleLeft, Color.white);
            NativeSkin.Box(text.rectTransform, 23, 0, CellWidth - 24, CellHeight);
            return new Chip { Root = cell, Icon = icon, Amount = text, Hover = hover };
        }

        internal void Bind(SortedDictionary<MaterialType, long> costs, Dictionary<MaterialType, int> stock, int columns)
        {
            var resources = PropertiesInfo.Data.resourcePropertiesSO;
            int i = 0;
            foreach (var cost in costs)
            {
                if (i == cells.Count) cells.Add(Create());
                var c = cells[i];
                NativeSkin.Box(c.Root, i % columns * CellWidth, i / columns * CellHeight, CellWidth, CellHeight);
                c.Root.gameObject.SetActive(true);
                stock.TryGetValue(cost.Key, out int available);
                if (c.Type != cost.Key || c.Value != cost.Value || c.Stock != available)
                {
                    c.Type = cost.Key;
                    c.Value = cost.Value;
                    c.Stock = available;
                    c.Icon.sprite = resources.GetIcon(cost.Key);
                    c.Amount.text = cost.Value.ToString("N0");
                    c.Amount.color = available < cost.Value ? new Color32(255, 151, 62, 255) : Color.white;
                    c.Hover.Description = $"{resources.GetDisplayName(cost.Key)} · {available:N0} available / {cost.Value:N0} required";
                }
                i++;
            }
            while (i < cells.Count) cells[i++].Root.gameObject.SetActive(false);
        }
    }
}

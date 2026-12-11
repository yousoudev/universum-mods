using System;
using System.Collections.Generic;
using Game.UI;
using UnityEngine;
using UnityEngine.UI;
using MaterialType = Game.Configs.ResourceConfig.ResourceType;
using static UniversumMods.BuildingUpgrades.NativeSkin;

namespace UniversumMods.BuildingUpgrades
{
    internal sealed class ManagerView : IDisposable
    {
        sealed class Row
        {
            internal RectTransform Root, CostsRoot;
            internal Text Name, Stage;
            internal Image Icon;
            internal Button Upgrade;
            internal CostStrip Costs;
            internal UpgradeEntry Entry;
        }

        readonly UpgradeIndex index;
        readonly Action<UpgradeEntry> begin, fly;
        readonly RectTransform root, button, panel, header, totalsRoot, viewport, content, track, tipBox;
        readonly NativeSkin skin;
        readonly HudPlacement placement;
        readonly Button all, confirm, cancel, close;
        readonly Text hudCount, title, empty, footer, tip;
        readonly Image headerIcon;
        readonly ScrollRect scroll;
        readonly Scrollbar scrollbar;
        readonly CostStrip totalStrip;
        readonly List<Row> pool = new List<Row>();
        readonly Dictionary<MaterialType, int> stock = new Dictionary<MaterialType, int>();
        int revision = -1, count = -1, first = -1, columns, rowHeight;
        float width, height, nextStock;
        bool wasBusy, wasWaiting;
        internal bool IsOpen => panel && panel.gameObject.activeSelf;

        internal ManagerView(MainHud hud, UpgradeIndex index, Action<UpgradeEntry> begin,
            Action<UpgradeEntry> fly, Action confirmBatch, Action cancelBatch)
        {
            this.index = index;
            this.begin = begin;
            this.fly = fly;
            skin = new NativeSkin(hud);
            var canvas = hud.GetComponentInParent<Canvas>().rootCanvas;
            root = Rect("Building Upgrade Manager", canvas.transform);
            Fill(root);
            root.pivot = ((RectTransform)canvas.transform).pivot;
            button = Rect("Upgradeable buildings", root);
            skin.Button(button, "gen_ui_inner-_greenviolet_stroke_bg", "", Toggle, out hudCount);
            hudCount.fontStyle = FontStyle.Bold;
            hudCount.rectTransform.offsetMin = new Vector2(26, 0);
            hudCount.rectTransform.offsetMax = new Vector2(-5, 0);
            var badge = skin.Paint(Rect("Upgrade icon", button), "buildingListPanel_upgradeIcon", Gold);
            badge.preserveAspect = true;
            badge.rectTransform.anchorMin = badge.rectTransform.anchorMax = new Vector2(0,.5f);
            badge.rectTransform.anchoredPosition = new Vector2(15, 0);
            badge.rectTransform.sizeDelta = new Vector2(20, 20);

            panel = Rect("Building upgrades", root);
            skin.Paint(panel, "gen_ui_bg", new Color32(28, 98, 110, 255), true);
            if (skin.Sprite("gen_ui_dotted_texture"))
            {
                var dots = skin.Paint(Rect("Panel texture", panel), "gen_ui_dotted_texture", Color.clear);
                Fill(dots.rectTransform);
                dots.rectTransform.offsetMin = new Vector2(6, 6);
                dots.rectTransform.offsetMax = new Vector2(-6, -6);
                dots.type = Image.Type.Tiled;
                dots.color = new Color(1, 1, 1, .22f);
            }
            header = Rect("Header", panel);
            skin.Paint(header, "gen_ui_innerPanelBg_dark", Ink);
            headerIcon = skin.Paint(Rect("Upgrade icon", header), "buildingListPanel_upgradeIcon", Gold);
            headerIcon.preserveAspect = true;
            title = skin.Label(header, "BUILDING UPGRADES", 22, TextAnchor.MiddleLeft, Color.white);
            title.fontStyle = FontStyle.Bold;
            close = skin.Button(Rect("Close", header), "gen_ui_closeButton_normal", "", Toggle, out var cross);
            if (!skin.Sprite("gen_ui_closeButton_normal")) cross.text = "×";
            totalsRoot = Rect("Required materials", panel);
            totalStrip = new CostStrip(skin, totalsRoot, Tooltip);
            all = skin.Button(Rect("Upgrade All", panel), "gen_ui_rectButtonOrange_normal", "Upgrade All", () => begin(null), out _);
            viewport = Rect("Buildings", panel);
            var scrollRoot = viewport.gameObject;
            skin.Paint(viewport, "gen_ui_innerPanelBg_dark", Ink, true);
            scrollRoot.AddComponent<RectMask2D>();
            scroll = scrollRoot.AddComponent<ScrollRect>();
            content = Rect("Rows", viewport);
            content.anchorMin = new Vector2(0,1);
            content.anchorMax = new Vector2(1,1);
            content.pivot = new Vector2(0,1);
            scroll.content = content;
            scroll.viewport = viewport;
            scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 34;
            track = Rect("Scrollbar", panel);
            skin.Paint(track, "gen_ui_scrollbarBackground", Ink, true);
            scrollbar = track.gameObject.AddComponent<Scrollbar>();
            var handle = skin.Paint(Rect("Handle", track), "gen_ui_scrollbarHandle", Color.cyan, true);
            Fill(handle.rectTransform);
            scrollbar.handleRect = handle.rectTransform;
            scrollbar.targetGraphic = handle;
            scrollbar.direction = Scrollbar.Direction.BottomToTop;
            scroll.verticalScrollbar = scrollbar;

            empty = skin.Label(viewport, "All buildings are up to date!", 20, TextAnchor.MiddleCenter, Color.white);
            Fill(empty.rectTransform);
            footer = skin.Label(panel, "", 14, TextAnchor.MiddleLeft, Gold);
            confirm = skin.Button(Rect("Continue", panel), "gen_ui_rectButtonOrange_normal", "Continue", confirmBatch, out _);
            cancel = skin.Button(Rect("Cancel", panel), "gen_ui_rectButtonBlue_normal", "Cancel", cancelBatch, out _);
            tipBox = Rect("Material tooltip", panel);
            skin.Paint(tipBox, "gen_ui_innerPanelBg_dark", Ink);
            tip = skin.Label(tipBox, "", 14, TextAnchor.MiddleCenter, Color.white);
            Fill(tip.rectTransform);
            tipBox.gameObject.SetActive(false);
            panel.gameObject.SetActive(false);
            placement = new HudPlacement(hud, root, button, panel);
        }

        void Toggle()
        {
            panel.gameObject.SetActive(!IsOpen);
            tipBox.gameObject.SetActive(false);
            revision = -1;
        }

        void Tooltip(string message)
        {
            if (!tipBox) return;
            tip.text = message ?? "";
            tipBox.gameObject.SetActive(!string.IsNullOrEmpty(message));
        }

        internal void SetAvailable(bool available)
        {
            if (!available && IsOpen) Toggle();
            if (root.gameObject.activeSelf != available) root.gameObject.SetActive(available);
        }

        Row CreateRow()
        {
            var row = new Row { Root = Rect("Building", content) };
            var surface = skin.Paint(row.Root, "buildingListPanel_RowBackground", Ink, true);
            var select = row.Root.gameObject.AddComponent<Button>();
            select.targetGraphic = surface;
            select.onClick.AddListener(() => fly(row.Entry));
            row.Icon = Rect("Building icon", row.Root).gameObject.AddComponent<Image>();
            row.Icon.preserveAspect = true;
            row.Icon.raycastTarget = false;
            row.Name = skin.Label(row.Root, "", 18, TextAnchor.MiddleLeft, Color.white);
            row.Name.fontStyle = FontStyle.Bold;
            row.Stage = skin.Label(row.Root, "", 14, TextAnchor.MiddleLeft, Gold);
            row.Upgrade = skin.Button(Rect("Upgrade", row.Root), "gen_ui_rectButtonBlue_normal", "Upgrade",
                () => begin(row.Entry), out _);
            row.CostsRoot = Rect("Materials", row.Root);
            row.Costs = new CostStrip(skin, row.CostsRoot, Tooltip);
            return row;
        }

        bool RefreshStock()
        {
            bool changed = false;
            var reserves = index.Planet.SettlementController;
            foreach (var material in index.Totals.Keys)
            {
                int amount = reserves.ResourceReserves.ContainsKey(material)
                    ? reserves.GetResourceReservesQuantity(material) : 0;
                if (stock.TryGetValue(material, out int old) && old == amount) continue;
                stock[material] = amount;
                changed = true;
            }
            return changed;
        }

        void Layout(bool waiting)
        {
            panel.anchorMin = panel.anchorMax = panel.pivot = new Vector2(.5f,.5f);
            panel.anchoredPosition = Vector2.zero;
            panel.sizeDelta = new Vector2(width,height);
            Box(header, 7, 8, width - 14, 44);
            Box(headerIcon.rectTransform, 10, 5, 34, 34);
            Box(title.rectTransform, 55, 0, width - 132, 44);
            Box((RectTransform)close.transform, width - 58, 5, 34, 34);
            Box((RectTransform)all.transform, width - 137, 61, 118, 34);
            columns = Mathf.Max(1, (int)((width - 95) / CostStrip.CellWidth));
            var totalColumns = Mathf.Max(1, (int)((width - 173) / CostStrip.CellWidth));
            var totalHeight = Mathf.Max(38, Mathf.CeilToInt(index.Totals.Count / (float)totalColumns) * CostStrip.CellHeight);
            Box(totalsRoot, 20, 63, width - 165, totalHeight);
            totalStrip.Bind(index.Totals, stock, totalColumns);
            float top = 70 + totalHeight;
            float footerHeight = waiting ? 57 : 34;
            Box(viewport, 13, top, width - 46, Mathf.Max(36, height - top - footerHeight));
            Box(track, width - 29, top, 15, viewport.rect.height);
            Box(footer.rectTransform, 17, height - footerHeight, width - (waiting ? 190 : 34), footerHeight - 4);
            Box((RectTransform)confirm.transform, width - 176, height - 42, 84, 32);
            Box((RectTransform)cancel.transform, width - 87, height - 42, 74, 32);
            Box(tipBox, 14, height - 35, width - 28, 30);
            int maxCosts = 0;
            foreach (var row in index.Rows) maxCosts = Math.Max(maxCosts, row.Costs.Count);
            rowHeight = 53 + CostStrip.CellHeight * Mathf.Max(1, Mathf.CeilToInt(maxCosts / (float)columns));
            var h = index.Rows.Count * (float)rowHeight;
            content.sizeDelta = new Vector2(0, h);
            content.anchoredPosition = new Vector2(0, Mathf.Clamp(content.anchoredPosition.y, 0, Mathf.Max(0, h - viewport.rect.height)));
            track.gameObject.SetActive(h > viewport.rect.height);
            empty.gameObject.SetActive(index.Rows.Count == 0);
        }

        internal void Refresh(float now, string message, bool waiting, bool busy)
        {
            if (!root.gameObject.activeSelf) return;
            int n = index.Rows.Count;
            if (n > 0) placement.Update(now);
            else if (button.gameObject.activeSelf) button.gameObject.SetActive(false);
            if (n != count)
            {
                count = n;
                hudCount.text = n == 1 ? "1 Building Upgradeable" : $"{n} Buildings Upgradeable";
            }
            if (!IsOpen) return;
            var w = Mathf.Min(660, root.rect.width - 18);
            var h = Mathf.Min(520, root.rect.height - 24);
            bool layout = revision != index.Revision || w != width || h != height || waiting != wasWaiting;
            bool stockChanged = false;
            if (layout || now >= nextStock)
            {
                nextStock = now + .5f;
                stockChanged = RefreshStock();
            }
            if (layout)
            {
                width = w;
                height = h;
                Layout(waiting);
                revision = index.Revision;
                wasWaiting = waiting;
            }
            else if (stockChanged)
                totalStrip.Bind(index.Totals, stock, Mathf.Max(1, (int)((width - 173) / CostStrip.CellWidth)));
            all.interactable = !busy && n > 0;
            confirm.gameObject.SetActive(waiting);
            cancel.gameObject.SetActive(waiting);
            if (footer.text != message) footer.text = message;
            int start = Mathf.Clamp((int)(content.anchoredPosition.y / rowHeight), 0, Math.Max(0, n - 1));
            if (!layout && !stockChanged && first == start && wasBusy == busy) return;
            first = start;
            wasBusy = busy;
            int visible = Math.Min(n - start, Mathf.CeilToInt(viewport.rect.height / rowHeight) + 1);
            for (int i = 0; i < visible; i++)
            {
                if (pool.Count == i) pool.Add(CreateRow());
                var row = pool[i];
                var entry = index.Rows[start + i];
                if (layout || row.Entry != entry)
                {
                    row.Entry = entry;
                    row.Root.gameObject.SetActive(true);
                    var rw = viewport.rect.width - 8;
                    Box(row.Root, 4, (start + i) * rowHeight + 2, rw, rowHeight - 4);
                    Box(row.Icon.rectTransform, 8, 7, 43, 43);
                    Box(row.Name.rectTransform, 60, 3, rw - 194, 23);
                    Box(row.Stage.rectTransform, 60, 25, rw - 194, 18);
                    Box((RectTransform)row.Upgrade.transform, rw - 113, 6, 104, 33);
                    Box(row.CostsRoot, 60, 43, rw - 64, rowHeight - 43);
                    row.Name.text = entry.Building.Name;
                    row.Stage.text = $"Level {entry.Level + 1} → {entry.Level + 2}";
                    row.Icon.sprite = entry.Icon;
                }
                row.Upgrade.interactable = !busy;
                row.Costs.Bind(entry.Costs, stock, columns);
            }
            for (int i = visible; i < pool.Count; i++)
            {
                pool[i].Entry = null;
                pool[i].Root.gameObject.SetActive(false);
            }
        }

        public void Dispose()
        {
            if (root) UnityEngine.Object.Destroy(root.gameObject);
        }
    }
}

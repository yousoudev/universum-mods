using System.Collections.Generic;
using Game.UI;
using UnityEngine;
using UnityEngine.UI;

namespace UniversumMods.BuildingUpgrades
{
    internal sealed class HudPlacement
    {
        readonly MainHud hud;
        readonly RectTransform canvas, button, manager;
        readonly Vector3[] corners = new Vector3[4];
        readonly List<Rect> blocked = new List<Rect>();
        readonly List<Graphic> graphics = new List<Graphic>();
        const float Gap = 4;
        float nextCheck;

        internal HudPlacement(MainHud hud, RectTransform canvas, RectTransform button, RectTransform manager)
        {
            this.hud = hud;
            this.canvas = canvas;
            this.button = button;
            this.manager = manager;
        }

        Rect Bounds(RectTransform rect)
        {
            rect.GetWorldCorners(corners);
            var lo = (Vector2)canvas.InverseTransformPoint(corners[0]);
            var hi = lo;
            for (int i = 1; i < 4; i++)
            {
                var point = (Vector2)canvas.InverseTransformPoint(corners[i]);
                lo = Vector2.Min(lo, point);
                hi = Vector2.Max(hi, point);
            }
            return Rect.MinMaxRect(lo.x, lo.y, hi.x, hi.y);
        }

        void Avoid(Transform transform)
        {
            if (transform is RectTransform r && r.gameObject.activeInHierarchy)
                blocked.Add(Bounds(r));
        }

        Rect DiscoveryBounds()
        {
            var bounds = Bounds(hud.discoveryText.rectTransform);
            // The coin and rounded cap are painted into the HUD beyond the text rect.
            // Reserve their measured width in the counter's own scale.
            bounds.xMax += bounds.height * 1.25f;
            return bounds;
        }

        void AvoidPanel(Component panel)
        {
            var bounds = Bounds((RectTransform)panel.transform);
            // Some windows use a full-screen layout root around a much smaller card.
            if (bounds.width < canvas.rect.width * .94f || bounds.height < canvas.rect.height * .94f)
            {
                blocked.Add(bounds);
                return;
            }
            graphics.Clear();
            panel.GetComponentsInChildren(false, graphics);
            bool found = false;
            Rect envelope = default;
            foreach (var graphic in graphics)
            {
                if (!graphic.isActiveAndEnabled || !graphic.canvas || !graphic.canvas.enabled ||
                    graphic.color.a < .02f || graphic.canvasRenderer.cull) continue;
                var g = Bounds(graphic.rectTransform);
                if (g.width < 1 || g.height < 1) continue;
                if (!found) { envelope = g; found = true; }
                else envelope = Rect.MinMaxRect(Mathf.Min(envelope.xMin, g.xMin), Mathf.Min(envelope.yMin, g.yMin),
                    Mathf.Max(envelope.xMax, g.xMax), Mathf.Max(envelope.yMax, g.yMax));
            }
            if (found) blocked.Add(envelope);
        }

        internal void Update(float now)
        {
            if (now < nextCheck) return;
            nextCheck = now + .08f;
            blocked.Clear();
            var points = DiscoveryBounds();
            blocked.Add(points);
            Avoid(hud.foodInfoRoot?.transform);
            Avoid(hud.waterInfoRoot?.transform);
            Avoid(hud.electricityInfoRoot?.transform);
            Avoid(hud.storageInfoRoot?.transform);
            Avoid(hud.resourceItemsParent);
            Avoid(hud.ResearchButton?.transform);
            Avoid(hud.nuggetNumbersBar);
            Avoid(manager);
            foreach (var pair in UIController.Instance.CreatedPanelsByType)
            {
                if (pair.Value is MonoBehaviour p && (p is UIFocusablePanel || p is ConstructionMenu ||
                    p is GodPowersScrollPanel) && p.isActiveAndEnabled && pair.Value.IsShown())
                    AvoidPanel(p);
            }

            float height = Mathf.Clamp(points.height, 22, 36);
            var size = new Vector2(height * 7.5f, height);
            var origin = new Vector2(points.xMax + Gap, points.center.y - height / 2);
            bool visible = FindSpace(canvas.rect, origin, size, blocked, out var position);
            if (button.gameObject.activeSelf != visible) button.gameObject.SetActive(visible);
            if (!visible) return;
            button.pivot = button.anchorMin = button.anchorMax = Vector2.zero;
            button.sizeDelta = size;
            button.anchoredPosition = position - canvas.rect.min;
        }

        internal static bool FindSpace(Rect screen, Vector2 origin, Vector2 size, List<Rect> obstacles, out Vector2 result)
        {
            result = default;
            if (screen.width < size.x + 2 * Gap || screen.height < size.y + 2 * Gap) return false;
            var preferred = new Vector2(Mathf.Clamp(origin.x, screen.xMin + Gap, screen.xMax - size.x - Gap),
                Mathf.Clamp(origin.y, screen.yMin + Gap, screen.yMax - size.y - Gap));
            float best = float.PositiveInfinity;
            var winner = Vector2.zero;
            void TryColumn(float x)
            {
                if (x < screen.xMin + Gap || x + size.x > screen.xMax - Gap) return;
                float y = preferred.y;
                for (int step = 0; step <= obstacles.Count && y + size.y <= screen.yMax - Gap; step++)
                {
                    float nextY = y;
                    var area = new Rect(x - Gap, y - Gap, size.x + 2 * Gap, size.y + 2 * Gap);
                    foreach (var obstacle in obstacles)
                        if (area.Overlaps(obstacle)) nextY = Mathf.Max(nextY, obstacle.yMax + Gap + .01f);
                    if (nextY > y) { y = nextY; continue; }
                    var candidate = new Vector2(x, y);
                    float score = (candidate - preferred).sqrMagnitude;
                    if (score < best) { best = score; winner = candidate; }
                    return;
                }
            }
            TryColumn(preferred.x);
            if (best > 0)
            {
                foreach (var obstacle in obstacles)
                {
                    TryColumn(obstacle.xMax + Gap);
                    TryColumn(obstacle.xMin - Gap - size.x);
                }
                TryColumn(screen.xMin + Gap);
                TryColumn(screen.xMax - Gap - size.x);
            }
            result = winner;
            return !float.IsPositiveInfinity(best);
        }
    }
}

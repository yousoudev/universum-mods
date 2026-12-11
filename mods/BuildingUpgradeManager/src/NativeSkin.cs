using System;
using System.Collections.Generic;
using Game.UI;
using UnityEngine;
using UnityEngine.UI;

namespace UniversumMods.BuildingUpgrades
{
    internal sealed class NativeSkin
    {
        readonly Dictionary<string, Sprite> sprites = new Dictionary<string, Sprite>(StringComparer.OrdinalIgnoreCase);
        readonly Font font;
        readonly EventSound sound;
        internal static readonly Color Gold = new Color32(255, 207, 77, 255);
        internal static readonly Color Ink = new Color32(7, 35, 48, 255);

        internal NativeSkin(MainHud hud)
        {
            font = hud.workersAmountText.font;
            sound = hud.ResearchButton ? hud.ResearchButton.GetComponentInChildren<EventSound>(true) : null;
            foreach (var sprite in Resources.FindObjectsOfTypeAll<Sprite>())
            {
                var name = sprite.name;
                if (name.StartsWith("gen_ui_", StringComparison.OrdinalIgnoreCase) ||
                    name.StartsWith("buildingListPanel_", StringComparison.OrdinalIgnoreCase) ||
                    name == "upgrades_buttonIcon" || name == "main_ui_TutorialTitleBackground")
                    sprites[name] = sprite;
            }
        }

        internal Sprite Sprite(string name) => sprites.TryGetValue(name, out var sprite) ? sprite : null;

        internal static RectTransform Rect(string name, Transform parent)
        {
            var r = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            r.SetParent(parent, false);
            return r;
        }

        internal static void Box(RectTransform rect, float x, float y, float w, float h)
        {
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0, 1);
            rect.sizeDelta = new Vector2(w, h);
            rect.anchoredPosition = new Vector2(x, -y);
        }

        internal static void Fill(RectTransform r)
        {
            r.anchorMin = Vector2.zero;
            r.anchorMax = Vector2.one;
            r.offsetMin = r.offsetMax = Vector2.zero;
        }

        internal Image Paint(RectTransform r, string asset, Color fallback, bool hit = false)
        {
            var image = r.gameObject.AddComponent<Image>();
            image.sprite = Sprite(asset);
            image.type = image.sprite && image.sprite.border != Vector4.zero ? Image.Type.Sliced : Image.Type.Simple;
            image.color = image.sprite ? Color.white : fallback;
            image.raycastTarget = hit;
            return image;
        }

        internal Text Label(Transform parent, string value, int size, TextAnchor alignment, Color color)
        {
            var t = Rect("Label", parent).gameObject.AddComponent<Text>();
            t.font = font;
            t.fontSize = size;
            t.resizeTextForBestFit = true;
            t.resizeTextMinSize = Math.Min(10, size);
            t.resizeTextMaxSize = size;
            t.alignment = alignment;
            t.color = color;
            t.supportRichText = false;
            t.text = value;
            t.raycastTarget = false;
            return t;
        }

        internal Button Button(RectTransform r, string asset, string label, Action action, out Text text)
        {
            var image = Paint(r, asset, Ink, true);
            var b = r.gameObject.AddComponent<Button>();
            b.targetGraphic = image;
            var normal = Sprite(asset);
            var hover = Sprite(asset.Replace("_normal", "_hover"));
            if (normal && hover && normal != hover)
            {
                b.transition = Selectable.Transition.SpriteSwap;
                b.spriteState = new SpriteState { highlightedSprite = hover,
                    pressedSprite = Sprite(asset.Replace("_normal", "_pressed")) ?? hover,
                    disabledSprite = Sprite(asset.Replace("_normal", "_disabled")) };
            }
            b.onClick.AddListener(() => action());
            if (sound && !r.GetComponentInParent<ScrollRect>())
            {
                var effects = r.gameObject.AddComponent<EventSound>();
                effects.HighlightEnterClip = sound.HighlightEnterClip;
                effects.PointerDown = sound.PointerDown;
                effects.PointerUp = sound.PointerUp;
            }
            text = Label(r, label, 16, TextAnchor.MiddleCenter, Color.white);
            Fill(text.rectTransform);
            return b;
        }
    }
}

using UnityEngine;
using UnityEngine.UI;

namespace TechDemo
{
    internal static class HudKit
    {
        public static RectTransform Rect(string name, Transform parent, Vector2 anchor, Vector2 pivot, Vector2 position, Vector2 size)
        {
            var host = new GameObject(name, typeof(RectTransform));
            var rect = (RectTransform)host.transform;
            rect.SetParent(parent, false);
            rect.anchorMin = anchor;
            rect.anchorMax = anchor;
            rect.pivot = pivot;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            return rect;
        }

        public static Image Box(string name, Transform parent, Vector2 anchor, Vector2 topLeft, Vector2 size, Color color)
        {
            var rect = Rect(name, parent, anchor, new Vector2(0f, 1f), topLeft, size);
            var image = rect.gameObject.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        public static Image Mark(string name, Transform parent, float size, Color color, bool diamond)
        {
            var rect = Rect(name, parent, Vector2.zero, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(size, size));
            if (diamond)
            {
                rect.localRotation = Quaternion.Euler(0f, 0f, 45f);
            }
            var image = rect.gameObject.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        public static Image Fill(string name, RectTransform parent, Color color)
        {
            var host = new GameObject(name, typeof(RectTransform));
            var rect = (RectTransform)host.transform;
            rect.SetParent(parent, false);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.pivot = new Vector2(0f, 0.5f);
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            var image = host.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        public static Text Label(Font font, string name, Transform parent, Vector2 anchor, Vector2 topLeft, Vector2 size, int fontSize, Color color, TextAnchor alignment, FontStyle style)
        {
            var rect = Rect(name, parent, anchor, new Vector2(0f, 1f), topLeft, size);
            var text = rect.gameObject.AddComponent<Text>();
            text.font = font;
            text.fontSize = fontSize;
            text.fontStyle = style;
            text.color = color;
            text.alignment = alignment;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.supportRichText = false;
            text.raycastTarget = false;
            text.text = string.Empty;
            return text;
        }

        public static void Shade(Graphic graphic, float distance)
        {
            var shadow = graphic.gameObject.AddComponent<Shadow>();
            shadow.effectColor = GamePalette.Shadow;
            shadow.effectDistance = new Vector2(distance, -distance);
        }

        public static void Outline(Graphic graphic, float distance)
        {
            var outline = graphic.gameObject.AddComponent<Outline>();
            outline.effectColor = GamePalette.Shadow;
            outline.effectDistance = new Vector2(distance, -distance);
        }
    }
}

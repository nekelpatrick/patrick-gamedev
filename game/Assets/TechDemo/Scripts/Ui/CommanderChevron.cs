using UnityEngine;
using UnityEngine.UI;

namespace TechDemo
{
    internal sealed class CommanderChevron
    {
        private const float Size = 20f;
        private const float ManHeight = 2.3f;
        private const float WolfHeight = 3f;

        private readonly RectTransform _rect;
        private bool _shown = true;

        public CommanderChevron(Transform canvas, Sprite arrow)
        {
            _rect = HudKit.Rect("Commander Chevron", canvas, Vector2.zero, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(Size, Size));
            var image = _rect.gameObject.AddComponent<Image>();
            image.sprite = arrow;
            image.color = GamePalette.Bone;
            image.raycastTarget = false;
            _rect.localRotation = Quaternion.Euler(0f, 0f, -90f);
            HudKit.Outline(image, 1.5f);
            SetShown(false);
        }

        public void Tick(Camera camera, Transform commander, bool wolf, bool allowed, float canvasScale)
        {
            if (!allowed || camera == null || commander == null)
            {
                SetShown(false);
                return;
            }
            var screen = camera.WorldToScreenPoint(commander.position + Vector3.up * (wolf ? WolfHeight : ManHeight));
            if (screen.z <= 0f)
            {
                SetShown(false);
                return;
            }
            SetShown(true);
            var scale = Mathf.Max(0.01f, canvasScale);
            _rect.anchoredPosition = new Vector2(screen.x / scale, screen.y / scale + Size * 0.5f);
        }

        private void SetShown(bool shown)
        {
            if (shown == _shown)
            {
                return;
            }
            _shown = shown;
            _rect.gameObject.SetActive(shown);
        }
    }
}

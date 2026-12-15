using UnityEngine;
using UnityEngine.UI;

namespace TechDemo
{
    internal sealed class ObjectiveMarker
    {
        private const float ArrowSize = 34f;
        private const float LabelHalfWidth = 34f;
        private const float LabelHalfHeight = 13f;
        private const float LabelGap = 8f;
        private const float ViewMargin = 32f;
        private const float InsetSide = 90f;
        private const float InsetTop = 190f;
        private const float InsetBottom = 120f;
        private const float MouthHeight = 0.6f;

        private readonly RectTransform _root;
        private readonly RectTransform _arrow;
        private readonly RectTransform _labelRect;
        private readonly Text _label;
        private int _shownMetres = -1;
        private bool _shown = true;

        public ObjectiveMarker(Transform canvas, Font bold, Sprite arrow)
        {
            _root = HudKit.Rect("Objective Marker", canvas, Vector2.zero, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            _arrow = HudKit.Rect("Arrow", _root, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(ArrowSize, ArrowSize));
            var image = _arrow.gameObject.AddComponent<Image>();
            image.sprite = arrow;
            image.color = GamePalette.Ember;
            image.raycastTarget = false;
            HudKit.Outline(image, 1.5f);
            _label = HudKit.Label(bold, "Distance", _root, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(LabelHalfWidth * 2f + 40f, LabelHalfHeight * 2f), HudType.Body, GamePalette.Bone, TextAnchor.MiddleCenter, FontStyle.Normal);
            _labelRect = _label.rectTransform;
            _labelRect.pivot = new Vector2(0.5f, 0.5f);
            HudKit.Outline(_label, 1.5f);
            SetShown(false);
        }

        public void Tick(Camera camera, ObjectiveState objective, bool allowed, float canvasScale)
        {
            if (!allowed || !objective.Exists || camera == null || EdgeMarkerMath.Arrived(objective.Distance))
            {
                SetShown(false);
                return;
            }
            var screen = camera.WorldToScreenPoint(objective.Position + Vector3.up * MouthHeight);
            var width = Screen.width;
            var height = Screen.height;
            if (EdgeMarkerMath.InView(screen, new Rect(ViewMargin, ViewMargin, width - ViewMargin * 2f, height - ViewMargin * 2f)))
            {
                SetShown(false);
                return;
            }
            SetShown(true);
            var scale = Mathf.Max(0.01f, canvasScale);
            var size = new Vector2(width / scale, height / scale);
            var origin = size * 0.5f;
            var direction = EdgeMarkerMath.Direction(new Vector3(screen.x / scale, screen.y / scale, screen.z), origin);
            var bounds = new Rect(InsetSide, InsetBottom, Mathf.Max(1f, size.x - InsetSide * 2f), Mathf.Max(1f, size.y - InsetTop - InsetBottom));
            _root.anchoredPosition = EdgeMarkerMath.Clamp(origin, direction, bounds);
            _arrow.localRotation = Quaternion.Euler(0f, 0f, EdgeMarkerMath.Angle(direction));
            var gap = ArrowSize * 0.5f + LabelGap + Mathf.Abs(direction.x) * LabelHalfWidth + Mathf.Abs(direction.y) * LabelHalfHeight;
            _labelRect.anchoredPosition = -direction * gap;
            var metres = EdgeMarkerMath.Metres(objective.Distance);
            if (metres != _shownMetres)
            {
                _shownMetres = metres;
                _label.text = NumberText.Metres(metres);
            }
        }

        private void SetShown(bool shown)
        {
            if (shown == _shown)
            {
                return;
            }
            _shown = shown;
            _root.gameObject.SetActive(shown);
        }
    }
}

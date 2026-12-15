using UnityEngine;
using UnityEngine.UI;

namespace TechDemo
{
    internal sealed class LessonStack
    {
        public const int Goal = 0;
        public const int Move = 1;
        public const int Strike = 2;
        public const int Dash = 3;
        public const int Count = 4;

        private const float Bottom = 44f;
        private const float RowHeight = 38f;
        private const float RowPad = 18f;
        private const float FadeSeconds = 0.6f;
        private const float SlideSpeed = 160f;

        private readonly RectTransform[] _rows = new RectTransform[Count];
        private readonly Text[] _texts = new Text[Count];
        private readonly CanvasGroup[] _groups = new CanvasGroup[Count];
        private readonly bool[] _learned = new bool[Count];
        private readonly float[] _alpha = new float[Count];
        private readonly float[] _y = new float[Count];
        private readonly CanvasGroup _root;
        private float _shownRoot = -1f;
        private bool _pad;
        private bool _padKnown;

        public LessonStack(Transform canvas, Font font)
        {
            var host = HudKit.Rect("Lessons", canvas, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), Vector2.zero, Vector2.zero);
            _root = host.gameObject.AddComponent<CanvasGroup>();
            _root.blocksRaycasts = false;
            _root.interactable = false;
            for (var i = 0; i < Count; i++)
            {
                var row = HudKit.Box("Lesson", host, new Vector2(0.5f, 0f), Vector2.zero, new Vector2(200f, RowHeight - 6f), GamePalette.ControlsBack).rectTransform;
                row.pivot = new Vector2(0.5f, 0f);
                _rows[i] = row;
                _groups[i] = row.gameObject.AddComponent<CanvasGroup>();
                var text = HudKit.Label(font, "Line", row, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, HudType.Body, i == Goal ? GamePalette.Bone : GamePalette.ControlsText, TextAnchor.MiddleCenter, FontStyle.Normal);
                text.rectTransform.anchorMin = Vector2.zero;
                text.rectTransform.anchorMax = Vector2.one;
                text.rectTransform.offsetMin = Vector2.zero;
                text.rectTransform.offsetMax = Vector2.zero;
                _texts[i] = text;
                _alpha[i] = 1f;
                _y[i] = RowY(_learned, i);
                row.anchoredPosition = new Vector2(0f, _y[i]);
            }
            SetPad(false);
        }

        public void SetPad(bool pad)
        {
            if (_padKnown && pad == _pad)
            {
                return;
            }
            _padKnown = true;
            _pad = pad;
            var lines = pad ? GameText.LessonPad : GameText.LessonKeys;
            for (var i = 0; i < Count; i++)
            {
                _texts[i].text = lines[i];
                _rows[i].sizeDelta = new Vector2(_texts[i].preferredWidth + RowPad * 2f, RowHeight - 6f);
            }
        }

        public void Learn(int lesson)
        {
            _learned[Mathf.Clamp(lesson, 0, Count - 1)] = true;
        }

        public void Tick(float deltaTime, bool hidden)
        {
            var rootAlpha = hidden ? 0f : 1f;
            if (rootAlpha != _shownRoot)
            {
                _shownRoot = rootAlpha;
                _root.alpha = rootAlpha;
            }
            for (var i = 0; i < Count; i++)
            {
                if (_alpha[i] <= 0f)
                {
                    continue;
                }
                if (_learned[i])
                {
                    _alpha[i] = Mathf.MoveTowards(_alpha[i], 0f, deltaTime / FadeSeconds);
                    _groups[i].alpha = _alpha[i];
                    if (_alpha[i] <= 0f)
                    {
                        _rows[i].gameObject.SetActive(false);
                    }
                }
                var target = RowY(_learned, i);
                if (_y[i] != target)
                {
                    _y[i] = Mathf.MoveTowards(_y[i], target, deltaTime * SlideSpeed);
                    _rows[i].anchoredPosition = new Vector2(0f, _y[i]);
                }
            }
        }

        public static float RowY(bool[] learned, int lesson)
        {
            var below = 0;
            for (var i = lesson + 1; i < learned.Length; i++)
            {
                if (!learned[i])
                {
                    below++;
                }
            }
            return Bottom + below * RowHeight;
        }
    }
}

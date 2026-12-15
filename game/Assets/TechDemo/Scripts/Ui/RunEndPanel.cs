using System.Globalization;
using UnityEngine;
using UnityEngine.UI;

namespace TechDemo
{
    internal sealed class RunEndPanel
    {
        private const int Rows = 4;
        private const float RowHeight = 34f;
        private const float FadeSeconds = 0.8f;

        private readonly GameObject _root;
        private readonly CanvasGroup _group;
        private readonly Text _headline;
        private readonly Text _detail;
        private readonly Text[] _values = new Text[Rows];
        private readonly Text _restart;
        private float _alpha;
        private bool _pad;

        public RunEndPanel(Transform canvas, Font regular, Font bold)
        {
            var rect = HudKit.Rect("Run End", canvas, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            _root = rect.gameObject;
            _group = _root.AddComponent<CanvasGroup>();
            _group.blocksRaycasts = false;
            _group.interactable = false;
            var dim = _root.AddComponent<Image>();
            dim.color = GamePalette.Dim;
            dim.raycastTarget = false;
            _headline = HudKit.Label(regular, "Headline", rect, new Vector2(0.5f, 0.5f), new Vector2(-800f, 230f), new Vector2(1600f, 96f), HudType.Display, GamePalette.Bone, TextAnchor.MiddleCenter, FontStyle.Normal);
            HudKit.Shade(_headline, 3f);
            HudKit.Box("Rule", rect, new Vector2(0.5f, 0.5f), new Vector2(-180f, 124f), new Vector2(360f, 2f), GamePalette.BoneDim);
            _detail = HudKit.Label(regular, "Detail", rect, new Vector2(0.5f, 0.5f), new Vector2(-800f, 104f), new Vector2(1600f, 30f), HudType.Body, GamePalette.BoneDim, TextAnchor.MiddleCenter, FontStyle.Normal);
            HudKit.Shade(_detail, 1.5f);
            var labels = new[] { GameText.EndMouths, GameText.EndKills, GameText.EndMenLost, GameText.EndTime };
            for (var i = 0; i < Rows; i++)
            {
                var top = 40f - i * RowHeight;
                var label = HudKit.Label(regular, "Label", rect, new Vector2(0.5f, 0.5f), new Vector2(-312f, top), new Vector2(300f, RowHeight), HudType.Body, GamePalette.BoneDim, TextAnchor.MiddleRight, FontStyle.Normal);
                label.text = labels[i];
                HudKit.Shade(label, 1.5f);
                _values[i] = HudKit.Label(bold, "Value", rect, new Vector2(0.5f, 0.5f), new Vector2(12f, top), new Vector2(300f, RowHeight), HudType.Body, GamePalette.Bone, TextAnchor.MiddleLeft, FontStyle.Normal);
                HudKit.Shade(_values[i], 1.5f);
            }
            _restart = HudKit.Label(bold, "Restart", rect, new Vector2(0.5f, 0.5f), new Vector2(-800f, -130f), new Vector2(1600f, 40f), HudType.Head, GamePalette.Gold, TextAnchor.MiddleCenter, FontStyle.Normal);
            HudKit.Shade(_restart, 2f);
            _root.SetActive(false);
        }

        public bool Open { get; private set; }

        public void Show(RunState run, int closed, bool pad)
        {
            if (Open)
            {
                return;
            }
            Open = true;
            var culture = CultureInfo.InvariantCulture;
            _headline.text = run.Won ? GameText.ValleyClean : GameText.RunLost;
            _headline.color = run.Won ? GamePalette.Gold : GamePalette.Bone;
            _detail.text = run.Won ? string.Empty : run.Falls < run.FallsAllowed ? GameText.RunLostAlone : string.Format(culture, GameText.RunLostFallsFormat, run.Falls);
            _values[0].text = string.Format(culture, GameText.OfFormat, closed, WorldLayout.RegionCount);
            _values[1].text = NumberText.Of(run.Kills);
            _values[2].text = NumberText.Of(run.MenLost);
            var seconds = Mathf.Max(0, Mathf.FloorToInt(run.Seconds));
            _values[3].text = string.Format(culture, GameText.ClockFormat, seconds / 60, seconds % 60);
            _pad = !pad;
            SetPad(pad);
            _alpha = 0f;
            _group.alpha = 0f;
            _root.SetActive(true);
        }

        public void SetPad(bool pad)
        {
            if (!Open || pad == _pad)
            {
                return;
            }
            _pad = pad;
            _restart.text = pad ? GameText.RestartPad : GameText.RestartKeys;
        }

        public void Tick(float deltaTime)
        {
            if (!Open || _alpha >= 1f)
            {
                return;
            }
            _alpha = Mathf.Min(1f, _alpha + deltaTime / FadeSeconds);
            _group.alpha = _alpha;
        }
    }
}

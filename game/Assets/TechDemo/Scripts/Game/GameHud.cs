using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace TechDemo
{
    internal sealed class GameHud : MonoBehaviour
    {
        private const int ChoiceCount = 3;
        private const int BannerSlots = 6;
        private const float PanelWidth = 440f;
        private const float FieldWidth = 360f;

        [SerializeField] private float _titleIn = 0.6f;
        [SerializeField] private float _titleHold = 1.8f;
        [SerializeField] private float _titleOut = 1.3f;
        [SerializeField] private float _bannerSeconds = 2.8f;
        [SerializeField] private float _bannerMinSeconds = 1.6f;
        [SerializeField] private float _bannerFadeIn = 0.25f;
        [SerializeField] private float _bannerFadeOut = 0.4f;
        [SerializeField] private float _comboPunch = 0.3f;
        [SerializeField] private float _comboGrowth = 0.6f;
        [SerializeField] private int _comboFullAt = 80;
        [SerializeField] private float _controlsHold = 8f;
        [SerializeField] private float _controlsFade = 1.5f;

        private readonly Image[] _cardEdges = new Image[ChoiceCount];
        private readonly RectTransform[] _cards = new RectTransform[ChoiceCount];
        private readonly string[] _bannerQueue = new string[BannerSlots];
        private readonly bool[] _bannerLight = new bool[BannerSlots];

        private Font _font;
        private Action<int> _onPick;
        private HudMap _map;
        private Text _name;
        private Text _level;
        private Text _health;
        private RectTransform _healthFill;
        private RectTransform _healthTrail;
        private RectTransform _xpFill;
        private Text _kills;
        private Text _howl;
        private Text _allies;
        private Text _enemies;
        private Text _wave;
        private Text _objective;
        private GameObject _mouthBar;
        private RectTransform _mouthFill;
        private Text _combo;
        private Text _comboLabel;
        private RectTransform _comboRoot;
        private CanvasGroup _comboGroup;
        private Text _controls;
        private CanvasGroup _controlsGroup;
        private Text _title;
        private Image _titleRule;
        private CanvasGroup _titleGroup;
        private RectTransform _titleRoot;
        private Text _banner;
        private CanvasGroup _bannerGroup;
        private GameObject _choiceRoot;
        private CanvasGroup _choiceGroup;
        private Text _choiceTitle;
        private RectTransform _choiceTimer;
        private string _shownName;
        private string _shownControls;
        private string _shownHowl;
        private float _shownHealth = -1f;
        private float _shownTrail = -1f;
        private float _shownXp = -1f;
        private float _shownMouth = -1f;
        private int _shownHealthValue = -1;
        private int _shownLevel = -1;
        private int _shownKills = -1;
        private int _shownAllies = -1;
        private int _shownEnemies = -1;
        private int _shownWave = -1;
        private int _shownCombo = -1;
        private int _shownFocus = -1;
        private int _shownObjective = -2;
        private int _bannerHead;
        private int _bannerCount;
        private float _trail = 1f;
        private float _punch;
        private float _comboAlpha;
        private float _shownComboAlpha;
        private float _shownComboScale = -1f;
        private float _titleTime = float.MaxValue;
        private float _bannerTime;
        private float _bannerLength;
        private float _choiceAlpha;
        private string _bannerText;
        private string _bannerHeld;
        private bool _bannerShowing;
        private bool _choiceOpen;
        private bool _controlsLearned;
        private float _controlsAge;
        private float _shownControlsAlpha = 1f;

        public HudMap Map => _map;

        public string ShownBanner => _bannerShowing ? _bannerText : null;

        public void HoldBanner(string text, bool hold)
        {
            _bannerHeld = hold ? text : null;
        }

        public void Build(Texture[] portraits, Action<int> onPick)
        {
            _onPick = onPick;
            _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            EnsureEventSystem();
            var canvasObject = new GameObject("Hud", typeof(RectTransform));
            canvasObject.transform.SetParent(transform, false);
            var canvas = canvasObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 50;
            var scaler = canvasObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
            canvasObject.AddComponent<GraphicRaycaster>();
            var root = canvasObject.transform;
            BuildCommanderPanel(root);
            BuildFieldPanel(root);
            _map = new HudMap(root, _font);
            BuildCombo(root);
            BuildControls(root);
            BuildTitle(root);
            BuildBanner(root);
            BuildChoice(root, portraits);
        }

        public void SetCommander(bool wolf, float health, float maxHealth)
        {
            var name = wolf ? GameText.Wolf : GameText.Commander;
            if (!ReferenceEquals(name, _shownName))
            {
                _shownName = name;
                _name.text = name;
            }
            var fill = maxHealth > 0f ? Mathf.Clamp01(health / maxHealth) : 0f;
            if (Mathf.Abs(fill - _shownHealth) > 0.001f)
            {
                _shownHealth = fill;
                _healthFill.anchorMax = new Vector2(fill, 1f);
            }
            var value = Mathf.CeilToInt(Mathf.Max(0f, health));
            if (value != _shownHealthValue)
            {
                _shownHealthValue = value;
                _health.text = NumberText.Of(value);
            }
        }

        public void SetLevel(int level, float progress)
        {
            if (level != _shownLevel)
            {
                _shownLevel = level;
                _level.text = NumberText.Level(level);
            }
            progress = Mathf.Clamp01(progress);
            if (Mathf.Abs(progress - _shownXp) > 0.002f)
            {
                _shownXp = progress;
                _xpFill.anchorMax = new Vector2(progress, 1f);
            }
        }

        public void SetKills(int kills)
        {
            if (kills != _shownKills)
            {
                _shownKills = kills;
                _kills.text = NumberText.Of(kills);
            }
        }

        public void SetCounts(int allies, int enemies, int wave)
        {
            if (allies != _shownAllies)
            {
                _shownAllies = allies;
                _allies.text = NumberText.Of(allies);
            }
            if (enemies != _shownEnemies)
            {
                _shownEnemies = enemies;
                _enemies.text = NumberText.Of(enemies);
            }
            if (wave != _shownWave)
            {
                _shownWave = wave;
                _wave.text = NumberText.Of(wave);
            }
        }

        public void SetObjective(int region, float mouthHealth01)
        {
            if (region != _shownObjective)
            {
                _shownObjective = region;
                var done = region < 0 || region >= GameText.Objectives.Length;
                _objective.text = done ? GameText.ValleyClean : GameText.Objectives[region];
                _objective.color = done ? GamePalette.Gold : GamePalette.Bone;
                _mouthBar.SetActive(!done);
                _shownMouth = -1f;
            }
            if (region < 0)
            {
                return;
            }
            var fill = Mathf.Clamp01(mouthHealth01);
            if (Mathf.Abs(fill - _shownMouth) > 0.003f)
            {
                _shownMouth = fill;
                _mouthFill.anchorMax = new Vector2(fill, 1f);
            }
        }

        public void SetHowl(bool show, int secondsLeft)
        {
            var text = !show ? string.Empty : secondsLeft <= 0 ? GameText.HowlReady : NumberText.HowlWait(secondsLeft);
            if (ReferenceEquals(text, _shownHowl))
            {
                return;
            }
            _shownHowl = text;
            _howl.text = text;
            _howl.color = secondsLeft <= 0 ? GamePalette.Bone : GamePalette.BoneDim;
        }

        public void SetControls(bool night, bool pad)
        {
            SetControls(night, pad, false);
        }

        public void SetControls(bool night, bool pad, bool learned)
        {
            _controlsLearned = learned;
            var text = night ? (pad ? GameText.ControlsNightPad : GameText.ControlsNightKeys) : (pad ? GameText.ControlsDayPad : GameText.ControlsDayKeys);
            if (!ReferenceEquals(text, _shownControls))
            {
                _shownControls = text;
                _controls.text = text;
                _controlsAge = 0f;
            }
        }

        public void SetCombo(int count)
        {
            if (count == _shownCombo)
            {
                return;
            }
            if (count > _shownCombo && count > 1)
            {
                _punch = 1f;
            }
            _shownCombo = count;
            if (count > 1)
            {
                _combo.text = NumberText.Of(count);
            }
        }

        public void ShowChoice(int level)
        {
            _choiceTitle.text = NumberText.ChoiceTitle(level);
            _choiceRoot.SetActive(true);
            _choiceOpen = true;
            _choiceAlpha = 0f;
            _choiceGroup.alpha = 0f;
            _shownFocus = -1;
        }

        public void HideChoice()
        {
            _choiceOpen = false;
            _choiceRoot.SetActive(false);
            var events = EventSystem.current;
            if (events != null)
            {
                events.SetSelectedGameObject(null);
            }
        }

        public void SetChoice(int focus, float timeLeft01)
        {
            if (focus != _shownFocus)
            {
                _shownFocus = focus;
                for (var i = 0; i < ChoiceCount; i++)
                {
                    var focused = i == focus;
                    _cardEdges[i].color = focused ? GamePalette.Gold : GamePalette.PanelEdge;
                    _cards[i].localScale = focused ? new Vector3(1.04f, 1.04f, 1f) : Vector3.one;
                }
            }
            _choiceTimer.anchorMax = new Vector2(Mathf.Clamp01(timeLeft01), 1f);
        }

        public void Title(string text, bool gold)
        {
            _title.text = text;
            _title.color = gold ? GamePalette.Gold : GamePalette.Bone;
            _titleRule.color = gold ? GamePalette.Gold : GamePalette.BoneDim;
            _titleTime = 0f;
            _titleGroup.alpha = 0f;
            _titleGroup.gameObject.SetActive(true);
        }

        public void Banner(string text)
        {
            Banner(text, false);
        }

        public void Banner(string text, bool light)
        {
            if (!_bannerShowing && _bannerCount == 0)
            {
                ShowBanner(text, light);
                return;
            }
            if (_bannerCount >= BannerSlots)
            {
                _bannerHead = (_bannerHead + 1) % BannerSlots;
                _bannerCount--;
            }
            var slot = (_bannerHead + _bannerCount) % BannerSlots;
            _bannerQueue[slot] = text;
            _bannerLight[slot] = light;
            _bannerCount++;
            if (_bannerShowing && !BannerHold.Holds(_bannerText, _bannerHeld))
            {
                _bannerLength = Mathf.Min(_bannerLength, Mathf.Max(_bannerTime + _bannerFadeOut, _bannerMinSeconds));
            }
        }

        public void Tick(float unscaledDelta, float comboWindow)
        {
            TickCombo(unscaledDelta, comboWindow);
            TickTitle(unscaledDelta);
            TickBanner(unscaledDelta);
            TickControls(unscaledDelta);
            if (_shownHealth < _trail)
            {
                _trail = Mathf.MoveTowards(_trail, _shownHealth, unscaledDelta * 0.35f);
            }
            else
            {
                _trail = _shownHealth;
            }
            if (Mathf.Abs(_trail - _shownTrail) > 0.001f)
            {
                _shownTrail = _trail;
                _healthTrail.anchorMax = new Vector2(Mathf.Max(0f, _trail), 1f);
            }
            if (_choiceOpen && _choiceAlpha < 1f)
            {
                _choiceAlpha = Mathf.Min(1f, _choiceAlpha + unscaledDelta * 6f);
                _choiceGroup.alpha = _choiceAlpha;
            }
        }

        private void OnDestroy()
        {
            if (_map != null)
            {
                _map.Release();
            }
        }

        private void ShowBanner(string text, bool light)
        {
            _banner.text = text;
            _bannerText = text;
            _banner.color = light ? GamePalette.Gold : GamePalette.Bone;
            _bannerTime = 0f;
            _bannerLength = _bannerCount > 0 ? _bannerMinSeconds : _bannerSeconds;
            _bannerShowing = true;
            _bannerGroup.alpha = 0f;
            _bannerGroup.gameObject.SetActive(true);
        }

        private void TickBanner(float unscaledDelta)
        {
            if (!_bannerShowing)
            {
                return;
            }
            _bannerTime = BannerHold.Time(_bannerTime + unscaledDelta, _bannerLength, _bannerFadeIn, _bannerFadeOut, BannerHold.Holds(_bannerText, _bannerHeld));
            var fadeIn = Mathf.Clamp01(_bannerTime / Mathf.Max(0.01f, _bannerFadeIn));
            var fadeOut = Mathf.Clamp01((_bannerLength - _bannerTime) / Mathf.Max(0.01f, _bannerFadeOut));
            _bannerGroup.alpha = Mathf.Min(fadeIn, fadeOut);
            if (_bannerTime < _bannerLength)
            {
                return;
            }
            if (_bannerCount > 0)
            {
                var text = _bannerQueue[_bannerHead];
                var light = _bannerLight[_bannerHead];
                _bannerQueue[_bannerHead] = null;
                _bannerHead = (_bannerHead + 1) % BannerSlots;
                _bannerCount--;
                ShowBanner(text, light);
                return;
            }
            _bannerShowing = false;
            _bannerGroup.gameObject.SetActive(false);
        }

        private void TickControls(float unscaledDelta)
        {
            _controlsAge += unscaledDelta;
            var alpha = 1f;
            if (_controlsLearned && _controlsAge > _controlsHold)
            {
                alpha = 1f - Mathf.Clamp01((_controlsAge - _controlsHold) / Mathf.Max(0.01f, _controlsFade));
            }
            if (alpha != _shownControlsAlpha)
            {
                _shownControlsAlpha = alpha;
                _controlsGroup.alpha = alpha;
            }
        }

        private void TickCombo(float unscaledDelta, float window)
        {
            var visible = _shownCombo > 1 && window > 0f;
            var target = visible ? 0.45f + 0.55f * Mathf.Clamp01(window * 1.6f) : 0f;
            _comboAlpha = Mathf.MoveTowards(_comboAlpha, target, unscaledDelta * (visible ? 8f : 2.5f));
            if (_comboAlpha != _shownComboAlpha)
            {
                _shownComboAlpha = _comboAlpha;
                _comboGroup.alpha = _comboAlpha;
            }
            _punch = Mathf.MoveTowards(_punch, 0f, unscaledDelta * 5f);
            if (_comboAlpha <= 0f)
            {
                return;
            }
            var growth = 1f + _comboGrowth * Mathf.Clamp01((float)Mathf.Max(0, _shownCombo) / _comboFullAt);
            var scale = growth + _comboPunch * _punch * _punch;
            if (scale != _shownComboScale)
            {
                _shownComboScale = scale;
                _comboRoot.localScale = new Vector3(scale, scale, 1f);
            }
        }

        private void TickTitle(float unscaledDelta)
        {
            var total = _titleIn + _titleHold + _titleOut;
            if (_titleTime >= total)
            {
                return;
            }
            _titleTime += unscaledDelta;
            float alpha;
            if (_titleTime < _titleIn)
            {
                alpha = _titleTime / _titleIn;
            }
            else if (_titleTime < _titleIn + _titleHold)
            {
                alpha = 1f;
            }
            else
            {
                alpha = 1f - (_titleTime - _titleIn - _titleHold) / _titleOut;
            }
            _titleGroup.alpha = Mathf.Clamp01(alpha);
            var scale = 1.08f - 0.08f * Mathf.Clamp01(_titleTime / total);
            _titleRoot.localScale = new Vector3(scale, scale, 1f);
            if (_titleTime >= total)
            {
                _titleGroup.gameObject.SetActive(false);
            }
        }

        private void EnsureEventSystem()
        {
            if (EventSystem.current != null)
            {
                return;
            }
            var host = new GameObject("EventSystem");
            host.transform.SetParent(transform, false);
            host.AddComponent<EventSystem>();
            host.AddComponent<InputSystemUIInputModule>();
        }

        private void BuildCommanderPanel(Transform root)
        {
            var panel = Box("Commander", root, new Vector2(0f, 1f), new Vector2(28f, -28f), new Vector2(PanelWidth, 118f), GamePalette.Panel).rectTransform;
            _name = Label("Name", panel, new Vector2(0f, 1f), new Vector2(18f, -12f), new Vector2(260f, 30f), 24, GamePalette.Bone, TextAnchor.UpperLeft, FontStyle.Bold);
            _level = Label("Level", panel, new Vector2(1f, 1f), new Vector2(-178f, -14f), new Vector2(160f, 28f), 20, GamePalette.Gold, TextAnchor.UpperRight, FontStyle.Bold);
            var healthBack = Box("Health", panel, new Vector2(0f, 1f), new Vector2(18f, -48f), new Vector2(PanelWidth - 36f, 18f), GamePalette.BarBack).rectTransform;
            _healthTrail = HudKit.Fill("Trail", healthBack, GamePalette.DangerBright * new Color(1f, 1f, 1f, 0.45f)).rectTransform;
            _healthFill = HudKit.Fill("Fill", healthBack, GamePalette.Danger).rectTransform;
            _health = Label("Value", healthBack, new Vector2(1f, 0.5f), new Vector2(-126f, 10f), new Vector2(120f, 20f), 15, GamePalette.Bone, TextAnchor.MiddleRight, FontStyle.Bold);
            var xpBack = Box("Experience", panel, new Vector2(0f, 1f), new Vector2(18f, -72f), new Vector2(PanelWidth - 36f, 6f), GamePalette.BarBack).rectTransform;
            _xpFill = HudKit.Fill("Fill", xpBack, GamePalette.Gold).rectTransform;
            Label("Kills Label", panel, new Vector2(0f, 1f), new Vector2(18f, -86f), new Vector2(120f, 24f), 17, GamePalette.BoneDim, TextAnchor.UpperLeft, FontStyle.Normal).text = GameText.Kills;
            _kills = Label("Kills", panel, new Vector2(0f, 1f), new Vector2(112f, -85f), new Vector2(120f, 24f), 18, GamePalette.Bone, TextAnchor.UpperLeft, FontStyle.Bold);
            _howl = Label("Howl", panel, new Vector2(1f, 1f), new Vector2(-218f, -86f), new Vector2(200f, 24f), 17, GamePalette.Bone, TextAnchor.UpperRight, FontStyle.Normal);
            _howl.text = string.Empty;
            _shownHowl = string.Empty;
        }

        private void BuildFieldPanel(Transform root)
        {
            var panel = Box("Field", root, new Vector2(1f, 1f), new Vector2(-28f - FieldWidth, -28f), new Vector2(FieldWidth, 118f), GamePalette.Panel).rectTransform;
            _allies = Stat(panel, GameText.Allies, 18f, GamePalette.Bone);
            _enemies = Stat(panel, GameText.Enemies, 132f, GamePalette.DangerBright);
            _wave = Stat(panel, GameText.Wave, 262f, GamePalette.Bone);
            _objective = Label("Objective", panel, new Vector2(0f, 1f), new Vector2(18f, -68f), new Vector2(FieldWidth - 36f, 24f), 18, GamePalette.Bone, TextAnchor.UpperLeft, FontStyle.Bold);
            HudKit.Shade(_objective, 1.5f);
            var bar = Box("Mouth", panel, new Vector2(0f, 1f), new Vector2(18f, -98f), new Vector2(FieldWidth - 36f, 8f), GamePalette.BarBack).rectTransform;
            _mouthFill = HudKit.Fill("Fill", bar, GamePalette.Ember).rectTransform;
            _mouthBar = bar.gameObject;
        }

        private Text Stat(RectTransform panel, string label, float x, Color valueColor)
        {
            Label(label, panel, new Vector2(0f, 1f), new Vector2(x, -14f), new Vector2(110f, 22f), 16, GamePalette.BoneDim, TextAnchor.UpperLeft, FontStyle.Normal).text = label;
            return Label(label, panel, new Vector2(0f, 1f), new Vector2(x, -32f), new Vector2(110f, 26f), 22, valueColor, TextAnchor.UpperLeft, FontStyle.Bold);
        }

        private void BuildCombo(Transform root)
        {
            var host = new GameObject("Combo", typeof(RectTransform));
            _comboRoot = (RectTransform)host.transform;
            _comboRoot.SetParent(root, false);
            _comboRoot.anchorMin = new Vector2(1f, 0.5f);
            _comboRoot.anchorMax = new Vector2(1f, 0.5f);
            _comboRoot.pivot = new Vector2(1f, 0.5f);
            _comboRoot.anchoredPosition = new Vector2(-64f, 120f);
            _comboRoot.sizeDelta = new Vector2(320f, 150f);
            _comboGroup = host.AddComponent<CanvasGroup>();
            _comboGroup.alpha = 0f;
            _comboGroup.blocksRaycasts = false;
            _comboGroup.interactable = false;
            _combo = Label("Count", _comboRoot, new Vector2(1f, 1f), new Vector2(0f, 0f), new Vector2(320f, 110f), 104, GamePalette.Bone, TextAnchor.UpperRight, FontStyle.Bold);
            _combo.rectTransform.pivot = new Vector2(1f, 1f);
            HudKit.Shade(_combo, 3f);
            _comboLabel = Label("Label", _comboRoot, new Vector2(1f, 0f), new Vector2(-6f, 6f), new Vector2(200f, 30f), 24, GamePalette.BoneDim, TextAnchor.LowerRight, FontStyle.Normal);
            _comboLabel.rectTransform.pivot = new Vector2(1f, 0f);
            _comboLabel.text = GameText.Combo;
        }

        private void BuildControls(Transform root)
        {
            var strip = Box("Controls", root, new Vector2(0.5f, 0f), new Vector2(-560f, 18f + 34f), new Vector2(1120f, 34f), GamePalette.ControlsBack).rectTransform;
            _controlsGroup = strip.gameObject.AddComponent<CanvasGroup>();
            _controlsGroup.blocksRaycasts = false;
            _controlsGroup.interactable = false;
            _controls = Label("Line", strip, new Vector2(0.5f, 0.5f), new Vector2(-560f, 17f), new Vector2(1120f, 34f), 18, GamePalette.ControlsText, TextAnchor.MiddleCenter, FontStyle.Normal);
            HudKit.Shade(_controls, 1.5f);
        }

        private void BuildTitle(Transform root)
        {
            var host = new GameObject("Title", typeof(RectTransform));
            _titleRoot = (RectTransform)host.transform;
            _titleRoot.SetParent(root, false);
            _titleRoot.anchorMin = new Vector2(0.5f, 0.5f);
            _titleRoot.anchorMax = new Vector2(0.5f, 0.5f);
            _titleRoot.pivot = new Vector2(0.5f, 0.5f);
            _titleRoot.anchoredPosition = new Vector2(0f, 262f);
            _titleRoot.sizeDelta = new Vector2(1200f, 200f);
            _titleGroup = host.AddComponent<CanvasGroup>();
            _titleGroup.blocksRaycasts = false;
            _titleGroup.interactable = false;
            _title = Label("Text", _titleRoot, new Vector2(0.5f, 0.5f), new Vector2(-600f, 70f), new Vector2(1200f, 140f), 112, GamePalette.Bone, TextAnchor.MiddleCenter, FontStyle.Normal);
            HudKit.Shade(_title, 4f);
            _titleRule = Box("Rule", _titleRoot, new Vector2(0.5f, 0.5f), new Vector2(-180f, -64f), new Vector2(360f, 2f), GamePalette.BoneDim);
            host.SetActive(false);
        }

        private void BuildBanner(Transform root)
        {
            var host = Box("Banner", root, new Vector2(0.5f, 1f), new Vector2(-400f, -150f), new Vector2(800f, 44f), GamePalette.Panel).rectTransform;
            _bannerGroup = host.gameObject.AddComponent<CanvasGroup>();
            _bannerGroup.blocksRaycasts = false;
            _bannerGroup.interactable = false;
            _banner = Label("Text", host, new Vector2(0.5f, 0.5f), new Vector2(-400f, 22f), new Vector2(800f, 44f), 24, GamePalette.Bone, TextAnchor.MiddleCenter, FontStyle.Normal);
            HudKit.Shade(_banner, 1.5f);
            host.gameObject.SetActive(false);
        }

        private void BuildChoice(Transform root, Texture[] portraits)
        {
            var host = new GameObject("Choice", typeof(RectTransform));
            var rect = (RectTransform)host.transform;
            rect.SetParent(root, false);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            _choiceRoot = host;
            _choiceGroup = host.AddComponent<CanvasGroup>();
            var dim = host.AddComponent<Image>();
            dim.color = GamePalette.Dim;
            dim.raycastTarget = false;
            _choiceTitle = Label("Title", rect, new Vector2(0.5f, 0.5f), new Vector2(-700f, 330f), new Vector2(1400f, 60f), 42, GamePalette.Bone, TextAnchor.MiddleCenter, FontStyle.Bold);
            HudKit.Shade(_choiceTitle, 3f);
            const float cardWidth = 340f;
            const float cardHeight = 480f;
            const float gap = 44f;
            var left = -(ChoiceCount * cardWidth + (ChoiceCount - 1) * gap) * 0.5f;
            for (var i = 0; i < ChoiceCount; i++)
            {
                BuildCard(rect, i, new Vector2(left + i * (cardWidth + gap), cardHeight * 0.5f + 20f), new Vector2(cardWidth, cardHeight), portraits != null && i < portraits.Length ? portraits[i] : null);
            }
            var timerBack = Box("Timer", rect, new Vector2(0.5f, 0.5f), new Vector2(-300f, -250f), new Vector2(600f, 6f), GamePalette.BarBack).rectTransform;
            _choiceTimer = HudKit.Fill("Fill", timerBack, GamePalette.Gold).rectTransform;
            var hint = Label("Hint", rect, new Vector2(0.5f, 0.5f), new Vector2(-700f, -266f), new Vector2(1400f, 30f), 19, GamePalette.BoneDim, TextAnchor.UpperCenter, FontStyle.Normal);
            hint.text = GameText.ChoiceHint;
            host.SetActive(false);
        }

        private void BuildCard(RectTransform parent, int index, Vector2 topLeft, Vector2 size, Texture portrait)
        {
            var edgeImage = Box("Card", parent, new Vector2(0.5f, 0.5f), topLeft, size, GamePalette.PanelEdge);
            var edge = edgeImage.rectTransform;
            _cards[index] = edge;
            _cardEdges[index] = edgeImage;
            _cardEdges[index].raycastTarget = true;
            var inner = Box("Inner", edge, new Vector2(0f, 1f), new Vector2(3f, -3f), new Vector2(size.x - 6f, size.y - 6f), new Color(0.05f, 0.045f, 0.04f, 0.96f)).rectTransform;
            var frame = Box("Portrait", inner, new Vector2(0.5f, 1f), new Vector2(-(size.x - 46f) * 0.5f, -20f), new Vector2(size.x - 46f, 300f), new Color(0.02f, 0.018f, 0.016f, 1f)).rectTransform;
            if (portrait != null)
            {
                var host = new GameObject("Picture", typeof(RectTransform));
                var picture = (RectTransform)host.transform;
                picture.SetParent(frame, false);
                var aspect = portrait.height > 0 ? (float)portrait.width / portrait.height : 1f;
                var height = 290f;
                var width = Mathf.Min(size.x - 50f, height * aspect);
                height = width / Mathf.Max(0.01f, aspect);
                picture.anchorMin = new Vector2(0.5f, 0f);
                picture.anchorMax = new Vector2(0.5f, 0f);
                picture.pivot = new Vector2(0.5f, 0f);
                picture.anchoredPosition = new Vector2(0f, 4f);
                picture.sizeDelta = new Vector2(width, height);
                var image = host.AddComponent<RawImage>();
                image.texture = portrait;
                image.raycastTarget = false;
            }
            else
            {
                var initial = Label("Initial", frame, new Vector2(0.5f, 0.5f), new Vector2(-60f, 60f), new Vector2(120f, 120f), 96, GamePalette.BoneDim, TextAnchor.MiddleCenter, FontStyle.Bold);
                initial.text = GameText.RecruitNames[index].Substring(0, 1);
            }
            var key = Box("Key", inner, new Vector2(0f, 1f), new Vector2(10f, -10f), new Vector2(40f, 40f), GamePalette.BarBack).rectTransform;
            Label("Number", key, new Vector2(0.5f, 0.5f), new Vector2(-20f, 20f), new Vector2(40f, 40f), 26, GamePalette.Gold, TextAnchor.MiddleCenter, FontStyle.Bold).text = GameText.ChoiceKeys[index];
            Label("Name", inner, new Vector2(0.5f, 1f), new Vector2(-(size.x - 40f) * 0.5f, -332f), new Vector2(size.x - 40f, 40f), 32, GamePalette.Bone, TextAnchor.UpperCenter, FontStyle.Bold).text = GameText.RecruitNames[index];
            var role = Label("Role", inner, new Vector2(0.5f, 1f), new Vector2(-(size.x - 50f) * 0.5f, -376f), new Vector2(size.x - 50f, 90f), 19, GamePalette.BoneDim, TextAnchor.UpperCenter, FontStyle.Normal);
            role.horizontalOverflow = HorizontalWrapMode.Wrap;
            role.text = GameText.RecruitRoles[index];
            var button = edge.gameObject.AddComponent<Button>();
            button.transition = Selectable.Transition.None;
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            button.targetGraphic = _cardEdges[index];
            var choice = index;
            button.onClick.AddListener(() => Pick(choice));
        }

        private void Pick(int index)
        {
            var events = EventSystem.current;
            if (events != null)
            {
                events.SetSelectedGameObject(null);
            }
            if (_choiceOpen && _onPick != null)
            {
                _onPick(index);
            }
        }

        private static Image Box(string name, Transform parent, Vector2 anchor, Vector2 topLeft, Vector2 size, Color color)
        {
            return HudKit.Box(name, parent, anchor, topLeft, size, color);
        }

        private Text Label(string name, Transform parent, Vector2 anchor, Vector2 topLeft, Vector2 size, int fontSize, Color color, TextAnchor alignment, FontStyle style)
        {
            return HudKit.Label(_font, name, parent, anchor, topLeft, size, fontSize, color, alignment, style);
        }
    }
}

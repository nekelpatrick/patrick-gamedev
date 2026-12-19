using System;
using System.Globalization;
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
        private const float Margin = 28f;
        private const float PanelWidth = 440f;
        private const float PanelHeight = 112f;
        private const float FieldWidth = 430f;

        [SerializeField] private float _titleIn = 0.6f;
        [SerializeField] private float _titleHold = 1.8f;
        [SerializeField] private float _titleOut = 1.3f;
        [SerializeField] private float _bannerSeconds = 2.8f;
        [SerializeField] private float _bannerMinSeconds = 1.6f;
        [SerializeField] private float _bannerFadeIn = 0.25f;
        [SerializeField] private float _bannerFadeOut = 0.4f;
        [SerializeField] private float _comboPunch = 0.25f;

        private readonly Image[] _cardEdges = new Image[ChoiceCount];
        private readonly RectTransform[] _cards = new RectTransform[ChoiceCount];
        private readonly Text[] _cardKeys = new Text[ChoiceCount];
        private readonly Text[] _cardStats = new Text[ChoiceCount];
        private readonly string[] _bannerQueue = new string[BannerSlots];
        private readonly bool[] _bannerLight = new bool[BannerSlots];

        private Font _font;
        private Font _bold;
        private Action<int> _onPick;
        private DemoGame _game;
        private CameraRig _rig;
        private Camera _camera;
        private Canvas _canvas;
        private HudArrow _arrow;
        private HudMap _map;
        private ObjectiveMarker _marker;
        private CommanderChevron _chevron;
        private LessonStack _lessons;
        private RunEndPanel _end;
        private Text _name;
        private Text _level;
        private Text _health;
        private RectTransform _healthFill;
        private RectTransform _healthTrail;
        private RectTransform _xpFill;
        private Text _falls;
        private Text _howl;
        private Text _allies;
        private Text _enemies;
        private Text _objective;
        private Text _distance;
        private GameObject _mouthBar;
        private RectTransform _mouthFill;
        private Text _combo;
        private RectTransform _comboRoot;
        private CanvasGroup _comboGroup;
        private Text _title;
        private Image _titleRule;
        private CanvasGroup _titleGroup;
        private RectTransform _titleRoot;
        private Text _banner;
        private CanvasGroup _bannerGroup;
        private GameObject _choiceRoot;
        private CanvasGroup _choiceGroup;
        private Text _choiceTitle;
        private Text _choiceGain;
        private RectTransform _choiceTimer;
        private string _shownName;
        private string _shownHowl;
        private float _shownHealth = -1f;
        private float _shownTrail = -1f;
        private float _shownXp = -1f;
        private float _shownMouth = -1f;
        private int _shownHealthValue = -1;
        private int _shownLevel = -1;
        private int _shownAllies = -1;
        private int _shownEnemies = -1;
        private int _shownCombo = -1;
        private int _shownFocus = -1;
        private int _shownObjective = -2;
        private int _shownMetres = -1;
        private int _shownFalls = -1;
        private int _shownAllowed = -1;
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
        private bool _wolf;
        private bool _pad;

        public HudMap Map => _map;

        public string ShownBanner => _bannerShowing ? _bannerText : null;

        public void HoldBanner(string text, bool hold)
        {
            _bannerHeld = hold ? text : null;
        }

        public void Build(Texture[] portraits, Action<int> onPick)
        {
            _onPick = onPick;
            _game = GetComponent<DemoGame>();
            _rig = FindAnyObjectByType<CameraRig>();
            _font = HudType.Load(HudType.RegularPath);
            _bold = HudType.Load(HudType.BoldPath);
            EnsureEventSystem();
            var canvasObject = new GameObject("Hud", typeof(RectTransform));
            canvasObject.transform.SetParent(transform, false);
            _canvas = canvasObject.AddComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _canvas.sortingOrder = 50;
            var scaler = canvasObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
            canvasObject.AddComponent<GraphicRaycaster>();
            var root = canvasObject.transform;
            _arrow = new HudArrow();
            _chevron = new CommanderChevron(root, _arrow.Sprite);
            _marker = new ObjectiveMarker(root, _bold, _arrow.Sprite);
            BuildCommanderPanel(root);
            BuildFieldPanel(root);
            _map = new HudMap(root, _bold);
            BuildCombo(root);
            _lessons = new LessonStack(root, _font);
            BuildTitle(root);
            BuildBanner(root);
            BuildChoice(root, portraits);
            _end = new RunEndPanel(root, _font, _bold);
        }

        public void SetCommander(bool wolf, float health, float maxHealth)
        {
            _wolf = wolf;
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

        public void SetCounts(int allies, int enemies)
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
        }

        public void SetLessons(bool pad, bool moved, bool struck, bool dashed)
        {
            if (pad != _pad)
            {
                _pad = pad;
                _shownHowl = null;
                if (_choiceOpen)
                {
                    ShowKeys();
                }
            }
            _lessons.SetPad(pad);
            _end.SetPad(pad);
            if (moved)
            {
                _lessons.Learn(LessonStack.Move);
            }
            if (struck)
            {
                _lessons.Learn(LessonStack.Strike);
            }
            if (dashed)
            {
                _lessons.Learn(LessonStack.Dash);
            }
        }

        public void SetHowl(bool show, int secondsLeft)
        {
            var ready = secondsLeft <= 0;
            var text = !show ? string.Empty : ready ? (_pad ? GameText.HowlPad : GameText.HowlKeys) : NumberText.HowlWait(secondsLeft);
            if (ReferenceEquals(text, _shownHowl))
            {
                return;
            }
            _shownHowl = text;
            _howl.text = text;
            _howl.color = ready ? GamePalette.Bone : GamePalette.BoneDim;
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
            var gain = GainPlan.ForLevel(level);
            _choiceGain.text = string.Format(CultureInfo.InvariantCulture, GameText.GainFormats[(int)gain], Mathf.RoundToInt(gain == CommanderGain.Reach ? GainPlan.ReachStep * 100f : GainPlan.VigorStep));
            for (var i = 0; i < ChoiceCount; i++)
            {
                _cardStats[i].text = _game != null && i < _game.OptionCount ? Stats(_game.Option(i)) : string.Empty;
            }
            ShowKeys();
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
            if (_camera == null && _rig != null)
            {
                _camera = _rig.Camera;
            }
            var run = _game != null ? _game.Run : default;
            var objective = _game != null ? _game.Objective : new ObjectiveState(-1, Vector3.zero, 0f, 0f);
            if (run.Over && !_end.Open)
            {
                if (_choiceOpen)
                {
                    HideChoice();
                }
                _end.Show(run, _game.CleansedRegions, _pad);
            }
            ShowObjective(objective);
            ShowFalls(run.Falls, run.FallsAllowed);
            if (!objective.Exists || objective.Health01 < 0.999f)
            {
                _lessons.Learn(LessonStack.Goal);
            }
            var play = !_choiceOpen && !run.Over;
            var scale = _canvas.scaleFactor;
            _marker.Tick(_camera, objective, play, scale);
            _chevron.Tick(_camera, _game != null ? _game.Commander : null, _wolf, play, scale);
            _lessons.Tick(unscaledDelta, !play);
            _end.Tick(unscaledDelta);
            TickCombo(unscaledDelta, comboWindow);
            TickTitle(unscaledDelta);
            TickBanner(unscaledDelta);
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
            if (_arrow != null)
            {
                _arrow.Release();
            }
        }

        private static string Stats(RecruitOption option)
        {
            var culture = CultureInfo.InvariantCulture;
            var reach = (Mathf.Round(option.Reach * 10f) / 10f).ToString("0.#", culture).Replace('.', ',');
            return string.Format(culture, GameText.StatsFormat, Mathf.RoundToInt(option.Health), Mathf.RoundToInt(option.Damage), reach);
        }

        private void ShowKeys()
        {
            var keys = _pad ? GameText.ChoicePadKeys : GameText.ChoiceKeys;
            for (var i = 0; i < ChoiceCount; i++)
            {
                _cardKeys[i].text = keys[i];
            }
        }

        private void ShowObjective(ObjectiveState objective)
        {
            var region = objective.Region;
            var wall = objective.AtWall && objective.Wall < GameText.WallObjectives.Length ? objective.Wall : -1;
            var key = wall >= 0 ? GameText.Objectives.Length + wall : region;
            if (key != _shownObjective)
            {
                _shownObjective = key;
                var done = region < 0 || region >= GameText.Objectives.Length;
                _objective.text = done ? GameText.ValleyClean : wall >= 0 ? GameText.WallObjectives[wall] : GameText.Objectives[region];
                _objective.color = done ? GamePalette.Gold : GamePalette.Bone;
                _mouthBar.SetActive(!done);
                _distance.gameObject.SetActive(!done);
                _shownMouth = -1f;
                _shownMetres = -1;
            }
            if (region < 0)
            {
                return;
            }
            var metres = EdgeMarkerMath.Metres(objective.Distance);
            if (metres != _shownMetres)
            {
                _shownMetres = metres;
                _distance.text = metres > 0 ? NumberText.Metres(metres) : string.Empty;
            }
            var fill = Mathf.Clamp01(objective.Health01);
            if (Mathf.Abs(fill - _shownMouth) > 0.003f)
            {
                _shownMouth = fill;
                _mouthFill.anchorMax = new Vector2(fill, 1f);
            }
        }

        private void ShowFalls(int falls, int allowed)
        {
            if (falls == _shownFalls && allowed == _shownAllowed)
            {
                return;
            }
            _shownFalls = falls;
            _shownAllowed = allowed;
            _falls.text = allowed > 0 ? NumberText.Falls(falls, allowed) : string.Empty;
            _falls.color = allowed > 0 && falls >= allowed - 1 ? GamePalette.DangerBright : GamePalette.BoneDim;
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

        private void TickCombo(float unscaledDelta, float window)
        {
            var visible = _wolf && _shownCombo > 1 && window > 0f;
            var target = visible ? 0.5f + 0.5f * Mathf.Clamp01(window * 1.6f) : 0f;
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
            var scale = 1f + _comboPunch * _punch * _punch;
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
            var scale = 1.04f - 0.04f * Mathf.Clamp01(_titleTime / total);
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
            var panel = Box("Commander", root, new Vector2(0f, 1f), new Vector2(Margin, -Margin), new Vector2(PanelWidth, PanelHeight), GamePalette.Panel).rectTransform;
            _name = Label(_bold, "Name", panel, new Vector2(0f, 1f), new Vector2(18f, -8f), new Vector2(260f, 36f), HudType.Head, GamePalette.Bone, TextAnchor.UpperLeft);
            _level = Label(_bold, "Level", panel, new Vector2(1f, 1f), new Vector2(-178f, -14f), new Vector2(160f, 28f), HudType.Body, GamePalette.Gold, TextAnchor.UpperRight);
            var healthBack = Box("Health", panel, new Vector2(0f, 1f), new Vector2(18f, -50f), new Vector2(PanelWidth - 36f, 18f), GamePalette.BarBack).rectTransform;
            _healthTrail = HudKit.Fill("Trail", healthBack, GamePalette.DangerBright * new Color(1f, 1f, 1f, 0.45f)).rectTransform;
            _healthFill = HudKit.Fill("Fill", healthBack, GamePalette.Danger).rectTransform;
            _health = Label(_bold, "Value", healthBack, new Vector2(1f, 0.5f), new Vector2(-126f, 11f), new Vector2(120f, 22f), HudType.Small, GamePalette.Bone, TextAnchor.MiddleRight);
            var xpBack = Box("Experience", panel, new Vector2(0f, 1f), new Vector2(18f, -74f), new Vector2(PanelWidth - 36f, 6f), GamePalette.BarBack).rectTransform;
            _xpFill = HudKit.Fill("Fill", xpBack, GamePalette.Gold).rectTransform;
            _falls = Label(_font, "Falls", panel, new Vector2(0f, 1f), new Vector2(18f, -84f), new Vector2(200f, 22f), HudType.Small, GamePalette.BoneDim, TextAnchor.UpperLeft);
            _howl = Label(_bold, "Howl", panel, new Vector2(1f, 1f), new Vector2(-218f, -84f), new Vector2(200f, 22f), HudType.Small, GamePalette.Bone, TextAnchor.UpperRight);
            _howl.text = string.Empty;
            _shownHowl = string.Empty;
        }

        private void BuildFieldPanel(Transform root)
        {
            var panel = Box("Field", root, new Vector2(1f, 1f), new Vector2(-Margin - FieldWidth, -Margin), new Vector2(FieldWidth, PanelHeight), GamePalette.Panel).rectTransform;
            _allies = Stat(panel, GameText.Allies, 18f, GamePalette.Bone);
            _enemies = Stat(panel, GameText.Enemies, 150f, GamePalette.DangerBright);
            _objective = Label(_bold, "Objective", panel, new Vector2(0f, 1f), new Vector2(18f, -70f), new Vector2(FieldWidth - 104f, 26f), HudType.Body, GamePalette.Bone, TextAnchor.UpperLeft);
            HudKit.Shade(_objective, 1.5f);
            _distance = Label(_bold, "Distance", panel, new Vector2(1f, 1f), new Vector2(-78f, -70f), new Vector2(60f, 26f), HudType.Body, GamePalette.Gold, TextAnchor.UpperRight);
            HudKit.Shade(_distance, 1.5f);
            var bar = Box("Mouth", panel, new Vector2(0f, 1f), new Vector2(18f, -98f), new Vector2(FieldWidth - 36f, 6f), GamePalette.BarBack).rectTransform;
            _mouthFill = HudKit.Fill("Fill", bar, GamePalette.Ember).rectTransform;
            _mouthBar = bar.gameObject;
        }

        private Text Stat(RectTransform panel, string label, float x, Color valueColor)
        {
            Label(_font, label, panel, new Vector2(0f, 1f), new Vector2(x, -10f), new Vector2(120f, 22f), HudType.Small, GamePalette.BoneDim, TextAnchor.UpperLeft).text = label;
            return Label(_bold, label, panel, new Vector2(0f, 1f), new Vector2(x, -28f), new Vector2(120f, 34f), HudType.Head, valueColor, TextAnchor.UpperLeft);
        }

        private void BuildCombo(Transform root)
        {
            _comboRoot = HudKit.Rect("Combo", root, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(Margin, -Margin - PanelHeight - 8f), new Vector2(240f, 40f));
            _comboGroup = _comboRoot.gameObject.AddComponent<CanvasGroup>();
            _comboGroup.alpha = 0f;
            _comboGroup.blocksRaycasts = false;
            _comboGroup.interactable = false;
            _combo = Label(_bold, "Count", _comboRoot, new Vector2(0f, 1f), new Vector2(18f, 0f), new Vector2(80f, 40f), HudType.Head, GamePalette.Bone, TextAnchor.MiddleRight);
            HudKit.Shade(_combo, 2f);
            var label = Label(_font, "Label", _comboRoot, new Vector2(0f, 1f), new Vector2(106f, -4f), new Vector2(120f, 36f), HudType.Small, GamePalette.BoneDim, TextAnchor.MiddleLeft);
            label.text = GameText.Combo;
            HudKit.Shade(label, 1.5f);
        }

        private void BuildTitle(Transform root)
        {
            _titleRoot = HudKit.Rect("Title", root, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 262f), new Vector2(1400f, 140f));
            _titleGroup = _titleRoot.gameObject.AddComponent<CanvasGroup>();
            _titleGroup.blocksRaycasts = false;
            _titleGroup.interactable = false;
            _title = Label(_font, "Text", _titleRoot, new Vector2(0.5f, 0.5f), new Vector2(-700f, 56f), new Vector2(1400f, 96f), HudType.Display, GamePalette.Bone, TextAnchor.MiddleCenter);
            HudKit.Shade(_title, 3f);
            _titleRule = Box("Rule", _titleRoot, new Vector2(0.5f, 0.5f), new Vector2(-160f, -50f), new Vector2(320f, 2f), GamePalette.BoneDim);
            _titleRoot.gameObject.SetActive(false);
        }

        private void BuildBanner(Transform root)
        {
            var host = Box("Banner", root, new Vector2(0.5f, 1f), new Vector2(-400f, -Margin - 4f), new Vector2(800f, 40f), GamePalette.Panel).rectTransform;
            _bannerGroup = host.gameObject.AddComponent<CanvasGroup>();
            _bannerGroup.blocksRaycasts = false;
            _bannerGroup.interactable = false;
            _banner = Label(_font, "Text", host, new Vector2(0.5f, 0.5f), new Vector2(-400f, 20f), new Vector2(800f, 40f), HudType.Body, GamePalette.Bone, TextAnchor.MiddleCenter);
            HudKit.Shade(_banner, 1.5f);
            host.gameObject.SetActive(false);
        }

        private void BuildChoice(Transform root, Texture[] portraits)
        {
            var rect = HudKit.Rect("Choice", root, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            _choiceRoot = rect.gameObject;
            _choiceGroup = _choiceRoot.AddComponent<CanvasGroup>();
            var dim = _choiceRoot.AddComponent<Image>();
            dim.color = GamePalette.Dim;
            dim.raycastTarget = false;
            _choiceTitle = Label(_bold, "Title", rect, new Vector2(0.5f, 0.5f), new Vector2(-700f, 352f), new Vector2(1400f, 40f), HudType.Head, GamePalette.Bone, TextAnchor.MiddleCenter);
            HudKit.Shade(_choiceTitle, 2f);
            _choiceGain = Label(_font, "Gain", rect, new Vector2(0.5f, 0.5f), new Vector2(-700f, 308f), new Vector2(1400f, 30f), HudType.Body, GamePalette.Gold, TextAnchor.MiddleCenter);
            HudKit.Shade(_choiceGain, 1.5f);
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
            var hint = Label(_font, "Hint", rect, new Vector2(0.5f, 0.5f), new Vector2(-700f, -266f), new Vector2(1400f, 26f), HudType.Small, GamePalette.BoneDim, TextAnchor.UpperCenter);
            hint.text = GameText.ChoiceHint;
            _choiceRoot.SetActive(false);
        }

        private void BuildCard(RectTransform parent, int index, Vector2 topLeft, Vector2 size, Texture portrait)
        {
            var edgeImage = Box("Card", parent, new Vector2(0.5f, 0.5f), topLeft, size, GamePalette.PanelEdge);
            var edge = edgeImage.rectTransform;
            _cards[index] = edge;
            _cardEdges[index] = edgeImage;
            edgeImage.raycastTarget = true;
            var inner = Box("Inner", edge, new Vector2(0f, 1f), new Vector2(3f, -3f), new Vector2(size.x - 6f, size.y - 6f), new Color(0.05f, 0.045f, 0.04f, 0.96f)).rectTransform;
            var frame = Box("Portrait", inner, new Vector2(0.5f, 1f), new Vector2(-(size.x - 46f) * 0.5f, -20f), new Vector2(size.x - 46f, 290f), new Color(0.02f, 0.018f, 0.016f, 1f)).rectTransform;
            if (portrait != null)
            {
                var picture = HudKit.Rect("Picture", frame, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 4f), Vector2.zero);
                var aspect = portrait.height > 0 ? (float)portrait.width / portrait.height : 1f;
                var width = Mathf.Min(size.x - 50f, 280f * aspect);
                picture.sizeDelta = new Vector2(width, width / Mathf.Max(0.01f, aspect));
                var image = picture.gameObject.AddComponent<RawImage>();
                image.texture = portrait;
                image.raycastTarget = false;
            }
            else
            {
                Label(_bold, "Initial", frame, new Vector2(0.5f, 0.5f), new Vector2(-60f, 50f), new Vector2(120f, 100f), HudType.Display, GamePalette.BoneDim, TextAnchor.MiddleCenter).text = GameText.RecruitNames[index].Substring(0, 1);
            }
            var key = Box("Key", inner, new Vector2(0f, 1f), new Vector2(10f, -10f), new Vector2(40f, 40f), GamePalette.BarBack).rectTransform;
            _cardKeys[index] = Label(_bold, "Number", key, new Vector2(0.5f, 0.5f), new Vector2(-20f, 20f), new Vector2(40f, 40f), HudType.Body, GamePalette.Gold, TextAnchor.MiddleCenter);
            Label(_bold, "Name", inner, new Vector2(0.5f, 1f), new Vector2(-(size.x - 40f) * 0.5f, -322f), new Vector2(size.x - 40f, 36f), HudType.Head, GamePalette.Bone, TextAnchor.UpperCenter).text = GameText.RecruitNames[index];
            var role = Label(_font, "Role", inner, new Vector2(0.5f, 1f), new Vector2(-(size.x - 50f) * 0.5f, -362f), new Vector2(size.x - 50f, 60f), HudType.Small, GamePalette.BoneDim, TextAnchor.UpperCenter);
            role.horizontalOverflow = HorizontalWrapMode.Wrap;
            role.text = GameText.RecruitRoles[index];
            _cardStats[index] = Label(_bold, "Stats", inner, new Vector2(0.5f, 1f), new Vector2(-(size.x - 30f) * 0.5f, -432f), new Vector2(size.x - 30f, 24f), HudType.Small, GamePalette.Bone, TextAnchor.UpperCenter);
            var button = edge.gameObject.AddComponent<Button>();
            button.transition = Selectable.Transition.None;
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            button.targetGraphic = edgeImage;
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

        private static Text Label(Font font, string name, Transform parent, Vector2 anchor, Vector2 topLeft, Vector2 size, int fontSize, Color color, TextAnchor alignment)
        {
            return HudKit.Label(font, name, parent, anchor, topLeft, size, fontSize, color, alignment, FontStyle.Normal);
        }
    }
}

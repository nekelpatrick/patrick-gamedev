using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Slice
{
    [DefaultExecutionOrder(-200)]
    public sealed class SliceHud : MonoBehaviour
    {
        [SerializeField] private RectTransform _heroFill;
        [SerializeField] private RectTransform _mouthFill;
        [SerializeField] private Text _soldiers;
        [SerializeField] private Text _message;
        [SerializeField] private CanvasGroup _hint;
        [SerializeField] private GameObject _credits;
        [SerializeField] private string _wonText = "A boca foi fechada.\nR para jogar de novo";
        [SerializeField] private string _lostText = "Você caiu.\nR para tentar de novo";

        private readonly string[] _soldierTexts = new string[10];
        private int _shownSoldiers = -1;

        public bool CreditsOpen => _credits.activeSelf;

        private void Awake()
        {
            for (var i = 0; i < _soldierTexts.Length; i++)
            {
                _soldierTexts[i] = "Soldados  " + i;
            }
            _message.enabled = false;
            _credits.SetActive(false);
        }

        private void Update()
        {
            var keyboard = Keyboard.current;
            var pad = Gamepad.current;
            var toggle = (keyboard != null && keyboard.cKey.wasPressedThisFrame) || (pad != null && pad.selectButton.wasPressedThisFrame);
            if (toggle)
            {
                _credits.SetActive(!_credits.activeSelf);
            }
            var game = SliceGame.Instance;
            if (game == null)
            {
                return;
            }
            SetFill(_heroFill, game.Hero.HealthFraction);
            SetFill(_mouthFill, game.Mouth.HealthFraction);
            var soldiers = Mathf.Clamp(game.SoldiersAlive, 0, _soldierTexts.Length - 1);
            if (soldiers != _shownSoldiers)
            {
                _shownSoldiers = soldiers;
                _soldiers.text = _soldierTexts[soldiers];
            }
            _hint.alpha = Mathf.Clamp01((game.Tuning.HintTime - Time.timeSinceLevelLoad) * 0.5f);
        }

        public void ShowWon()
        {
            _message.text = _wonText;
            _message.enabled = true;
        }

        public void ShowLost()
        {
            _message.text = _lostText;
            _message.enabled = true;
        }

        private static void SetFill(RectTransform fill, float fraction)
        {
            var max = fill.anchorMax;
            if (!Mathf.Approximately(max.x, fraction))
            {
                max.x = fraction;
                fill.anchorMax = max;
            }
        }
    }
}

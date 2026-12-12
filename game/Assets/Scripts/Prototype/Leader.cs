using UnityEngine;
using UnityEngine.InputSystem;

namespace Prototype
{
    public class Leader : MonoBehaviour
    {
        private const float HurtFlashSeconds = 0.12f;

        private GameController _game;
        private SpriteRenderer _renderer;
        private Color _color;
        private float _health;
        private float _maxHealth;
        private float _smiteTimer;
        private float _flash;
        private float _graceUntil;

        public float Health => _health;
        public bool IsDead => _health <= 0f;
        public bool IsHurt => !IsDead && _health < _maxHealth;

        private void Awake()
        {
            _renderer = GetComponent<SpriteRenderer>();
            _color = _renderer.color;
        }

        public void Init(GameController game, float maxHealth)
        {
            _game = game;
            _maxHealth = maxHealth;
            _health = maxHealth;
            _graceUntil = 0f;
        }

        public void Heal(float amount)
        {
            if (!IsHurt)
            {
                return;
            }
            _health = Mathf.Min(_maxHealth, _health + amount);
        }

        public void Revive(float health, float graceSeconds)
        {
            _health = Mathf.Clamp(health, 1f, _maxHealth);
            _graceUntil = Time.time + graceSeconds;
            _flash = 0f;
            _smiteTimer = 0f;
            _renderer.color = _color;
        }

        public void TakeDamage(float amount)
        {
            if (IsDead || Time.time < _graceUntil)
            {
                return;
            }
            _health -= amount;
            _flash = HurtFlashSeconds;
            _renderer.color = Theme.HurtColor;
            _game.OnLeaderHit(amount);
            if (_health <= 0f)
            {
                _game.OnLeaderDied();
            }
        }

        private void Update()
        {
            if (_flash > 0f)
            {
                _flash -= Time.deltaTime;
                if (_flash <= 0f)
                {
                    _renderer.color = IsDead ? Theme.LeaderDownColor : _color;
                }
            }
            if (IsDead || _game.IsPaused)
            {
                return;
            }
            var move = _game.Autopilot ? _game.AutopilotMove(transform.position) : ReadMove();
            transform.position += (Vector3)(move * _game.LeaderSpeed * Time.deltaTime);
            Vector2 position = transform.position;
            var fire = _game.Autopilot ? _game.PowerReady : !_game.MenuClosedThisFrame && PowerPressed();
            if (fire)
            {
                _game.Consecrate(position);
            }
            _smiteTimer -= Time.deltaTime;
            if (_smiteTimer > 0f)
            {
                return;
            }
            var target = _game.FindNearestHostile(position, _game.SmiteRange);
            if (target == null)
            {
                return;
            }
            target.TakeDamage(_game.SmiteDamage);
            _smiteTimer = _game.SmiteCooldown;
        }

        private static bool PowerPressed()
        {
            var keyboard = Keyboard.current;
            if (keyboard != null && keyboard.spaceKey.wasPressedThisFrame)
            {
                return true;
            }
            var gamepad = Gamepad.current;
            return gamepad != null && gamepad.buttonSouth.wasPressedThisFrame;
        }

        private static Vector2 ReadMove()
        {
            var move = Vector2.zero;
            var keyboard = Keyboard.current;
            if (keyboard != null)
            {
                if (keyboard.wKey.isPressed || keyboard.upArrowKey.isPressed)
                {
                    move.y += 1f;
                }
                if (keyboard.sKey.isPressed || keyboard.downArrowKey.isPressed)
                {
                    move.y -= 1f;
                }
                if (keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed)
                {
                    move.x += 1f;
                }
                if (keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed)
                {
                    move.x -= 1f;
                }
            }
            var gamepad = Gamepad.current;
            if (gamepad != null)
            {
                move += gamepad.leftStick.ReadValue();
            }
            return Vector2.ClampMagnitude(move, 1f);
        }
    }
}

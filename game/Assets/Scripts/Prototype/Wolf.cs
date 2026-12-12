using PatrickGamedev.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Prototype
{
    public class Wolf : MonoBehaviour
    {
        public enum WolfState
        {
            Free,
            Blow,
            Dash,
            Launch
        }

        private const float LungeDistance = 0.35f;
        private const float ChainGrace = 0.12f;
        private const float FaceTurnRadius = 3f;
        private const float HurtFlashSeconds = 0.12f;

        private NightController _night;
        private SpriteRenderer _body;
        private Transform _muzzle;
        private Color _color;
        private ChargeMeter _dashes;
        private WolfState _state;
        private Vector2 _facing = Vector2.right;
        private Vector2 _dashDirection;
        private Vector2 _dashStart;
        private float _health;
        private float _maxHealth;
        private float _stateTime;
        private float _graceUntil;
        private float _flash;
        private int _chain;
        private int _nextChain;
        private bool _landed;
        private bool _attackQueued;
        private bool _dashQueued;
        private bool _launchQueued;

        public WolfState State => _state;
        public int ChainIndex => _chain;
        public Vector2 Facing => _facing;
        public float Health => _health;
        public float MaxHealth => _maxHealth;
        public bool IsDead => _health <= 0f;
        public bool IsInvulnerable => _state == WolfState.Dash;
        public int DashCharges => _dashes.Available(Time.time);
        public int MaxDashCharges => _dashes.MaxCharges;
        public float DashRefill => _dashes.NextChargeProgress(Time.time);

        public void Init(NightController night, SpriteRenderer body, Transform muzzle, float maxHealth, int dashCharges, float dashRefillSeconds)
        {
            _night = night;
            _body = body;
            _muzzle = muzzle;
            _color = body.color;
            _maxHealth = maxHealth;
            _health = maxHealth;
            _dashes = new ChargeMeter(dashCharges, dashRefillSeconds);
            _state = WolfState.Free;
            _chain = 0;
            _nextChain = 0;
            _graceUntil = 0f;
            Face(Vector2.right);
        }

        public void Attack()
        {
            if (IsDead || _night.IsOver)
            {
                return;
            }
            if (_state != WolfState.Free)
            {
                _attackQueued = true;
                return;
            }
            StartBlow(Time.time <= _graceUntil ? _nextChain : 0);
        }

        public void Launch()
        {
            if (IsDead || _night.IsOver)
            {
                return;
            }
            if (_state != WolfState.Free)
            {
                _launchQueued = true;
                return;
            }
            StartLaunch();
        }

        public bool Dash(Vector2 direction)
        {
            if (IsDead || _night.IsOver || _state == WolfState.Dash)
            {
                return false;
            }
            if ((_state == WolfState.Blow || _state == WolfState.Launch) && !_landed)
            {
                _dashQueued = true;
                _dashDirection = direction;
                return false;
            }
            if (!_dashes.TryUse(Time.time))
            {
                return false;
            }
            _dashDirection = direction.sqrMagnitude > 0.01f ? direction.normalized : _facing;
            _dashStart = transform.position;
            Face(_dashDirection);
            _state = WolfState.Dash;
            _stateTime = 0f;
            _attackQueued = false;
            _dashQueued = false;
            _launchQueued = false;
            _night.OnWolfDashed();
            return true;
        }

        public void TakeHit(float damage)
        {
            if (IsDead || IsInvulnerable || _night.IsOver)
            {
                return;
            }
            _health -= damage;
            _flash = HurtFlashSeconds;
            _body.color = Theme.HurtColor;
            _night.OnWolfHit(damage);
        }

        private void Update()
        {
            if (_flash > 0f)
            {
                _flash -= Time.deltaTime;
                if (_flash <= 0f)
                {
                    _body.color = _color;
                }
            }
            if (IsDead || _night.IsOver)
            {
                return;
            }
            var move = _night.Autopilot ? _night.AutopilotMove() : ReadMove();
            if (!_night.Autopilot)
            {
                ReadButtons(move);
            }
            var deltaTime = Time.deltaTime;
            _stateTime += deltaTime;
            switch (_state)
            {
                case WolfState.Free:
                    if (move.sqrMagnitude > 0.01f)
                    {
                        Face(move);
                    }
                    transform.position += (Vector3)(move * (_night.WolfSpeed * deltaTime));
                    break;
                case WolfState.Blow:
                    StepBlow(deltaTime);
                    break;
                case WolfState.Launch:
                    StepLaunch();
                    break;
                case WolfState.Dash:
                    var progress = Mathf.Clamp01(_stateTime / _night.DashSeconds);
                    transform.position = _dashStart + _dashDirection * (_night.DashDistance * progress);
                    if (_stateTime >= _night.DashSeconds)
                    {
                        _state = WolfState.Free;
                        _chain = 0;
                        if (_launchQueued)
                        {
                            StartLaunch();
                        }
                        else if (_attackQueued)
                        {
                            StartBlow(0);
                        }
                    }
                    break;
            }
        }

        private void StartBlow(int index)
        {
            _state = WolfState.Blow;
            _chain = index;
            _stateTime = 0f;
            _landed = false;
            _attackQueued = false;
            _dashQueued = false;
            _launchQueued = false;
            Aim();
        }

        private void StartLaunch()
        {
            _state = WolfState.Launch;
            _chain = 0;
            _stateTime = 0f;
            _landed = false;
            _attackQueued = false;
            _dashQueued = false;
            _launchQueued = false;
            Aim();
        }

        private void Aim()
        {
            var move = _night.Autopilot ? Vector2.zero : ReadMove();
            if (move.sqrMagnitude > 0.01f)
            {
                Face(move);
                return;
            }
            var target = _night.NearestEnemy(transform.position, FaceTurnRadius);
            if (target != null)
            {
                Face(target.Position - (Vector2)transform.position);
            }
        }

        private void StepBlow(float deltaTime)
        {
            var seconds = _night.BlowSeconds;
            transform.position += (Vector3)(_facing * (LungeDistance / seconds * deltaTime));
            if (!_landed && _stateTime >= _night.BlowLandsAt)
            {
                _landed = true;
                _night.ResolveBlow(_chain, transform.position, _facing);
                if (_dashQueued)
                {
                    Dash(_dashDirection);
                    return;
                }
            }
            if (_stateTime < seconds)
            {
                return;
            }
            var last = _chain >= _night.ChainLength - 1;
            if (_launchQueued)
            {
                StartLaunch();
                return;
            }
            if (_attackQueued)
            {
                StartBlow(last ? 0 : _chain + 1);
                return;
            }
            _state = WolfState.Free;
            _nextChain = last ? 0 : _chain + 1;
            _graceUntil = last ? 0f : Time.time + ChainGrace;
            _chain = 0;
        }

        private void StepLaunch()
        {
            if (!_landed && _stateTime >= _night.LaunchLandsAt)
            {
                _landed = true;
                _night.ResolveLaunch(transform.position, _facing);
                if (_dashQueued)
                {
                    Dash(_dashDirection);
                    return;
                }
            }
            if (_stateTime < _night.LaunchSeconds)
            {
                return;
            }
            if (_launchQueued)
            {
                StartLaunch();
                return;
            }
            if (_attackQueued)
            {
                StartBlow(0);
                return;
            }
            _state = WolfState.Free;
            _nextChain = 0;
            _graceUntil = 0f;
            _chain = 0;
        }

        private void Face(Vector2 direction)
        {
            if (direction.sqrMagnitude < 0.0001f)
            {
                return;
            }
            _facing = direction.normalized;
            _muzzle.localPosition = _facing * 0.55f;
            _muzzle.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(_facing.y, _facing.x) * Mathf.Rad2Deg);
        }

        private void ReadButtons(Vector2 move)
        {
            var keyboard = Keyboard.current;
            var mouse = Mouse.current;
            var gamepad = Gamepad.current;
            var attack = (keyboard != null && keyboard.jKey.wasPressedThisFrame)
                || (mouse != null && mouse.leftButton.wasPressedThisFrame)
                || (gamepad != null && gamepad.buttonWest.wasPressedThisFrame);
            var dash = (keyboard != null && (keyboard.spaceKey.wasPressedThisFrame || keyboard.kKey.wasPressedThisFrame))
                || (gamepad != null && gamepad.buttonSouth.wasPressedThisFrame);
            var launch = (keyboard != null && keyboard.lKey.wasPressedThisFrame)
                || (mouse != null && mouse.rightButton.wasPressedThisFrame)
                || (gamepad != null && gamepad.buttonNorth.wasPressedThisFrame);
            if (dash)
            {
                Dash(move);
            }
            else if (launch)
            {
                Launch();
            }
            else if (attack)
            {
                Attack();
            }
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

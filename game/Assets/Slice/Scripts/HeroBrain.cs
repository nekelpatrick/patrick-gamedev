using PatrickGamedev.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Slice
{
    [DefaultExecutionOrder(-10)]
    [RequireComponent(typeof(Unit))]
    public sealed class HeroBrain : MonoBehaviour
    {
        private Unit _unit;
        private float _attackUntil = -1f;
        private float _dashUntil = -1f;
        private bool _pilot;
        private float _pilotDashAt;
        private int _comboIndex;
        private float _comboUntil = -1f;

        public bool Pilot => _pilot;

        private void Awake()
        {
            _unit = GetComponent<Unit>();
            _pilot = CommandLine.Has("-slicePilot");
        }

        public void SetPilot(bool on)
        {
            _pilot = on;
        }

        private void Update()
        {
            var game = SliceGame.Instance;
            if (game == null || _unit.IsDead || Time.timeScale <= 0f)
            {
                return;
            }
            Vector2 stick;
            bool attack;
            bool dash;
            if (_pilot)
            {
                RunPilot(game, out stick, out attack, out dash);
            }
            else
            {
                ReadInput(out stick, out attack, out dash);
            }
            var move = new Vector3(stick.x, 0f, stick.y);
            if (move.sqrMagnitude > 1f)
            {
                move.Normalize();
            }
            var now = Time.unscaledTime;
            var buffer = game.Tuning.InputBuffer;
            if (attack)
            {
                _attackUntil = now + buffer;
            }
            if (dash)
            {
                _dashUntil = now + buffer;
            }
            if (now < _dashUntil && _unit.TryDash(move.sqrMagnitude > 0.01f ? move : _unit.Forward))
            {
                _dashUntil = -1f;
            }
            if (now < _attackUntil && TryCombo(game, move))
            {
                _attackUntil = -1f;
            }
            _unit.SetMove(move, 1f);
        }

        private bool TryCombo(SliceGame game, Vector3 move)
        {
            var tuning = game.Tuning;
            if (tuning.ComboLength == 0)
            {
                return _unit.TryAttack(AutoAim(game, move, _unit.Stats.Range, out _));
            }
            var index = Time.time <= _comboUntil ? _comboIndex : 0;
            var step = tuning.Combo(index);
            var aim = AutoAim(game, move, step.Range, out var distance);
            var lunge = distance < 0f ? step.Lunge * tuning.WhiffLunge : Mathf.Clamp(distance - tuning.LungeStopShort, 0f, step.Lunge);
            if (!_unit.TryAttack(aim, step, index, lunge))
            {
                return false;
            }
            _comboIndex = (index + 1) % tuning.ComboLength;
            _comboUntil = Time.time + step.AttackTime + step.Cooldown + tuning.ComboWindow;
            return true;
        }

        private static void ReadInput(out Vector2 stick, out bool attack, out bool dash)
        {
            var keyboard = Keyboard.current;
            var mouse = Mouse.current;
            var pad = Gamepad.current;
            stick = Vector2.zero;
            attack = false;
            dash = false;
            if (keyboard != null)
            {
                if (keyboard.wKey.isPressed || keyboard.upArrowKey.isPressed)
                {
                    stick.y += 1f;
                }
                if (keyboard.sKey.isPressed || keyboard.downArrowKey.isPressed)
                {
                    stick.y -= 1f;
                }
                if (keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed)
                {
                    stick.x += 1f;
                }
                if (keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed)
                {
                    stick.x -= 1f;
                }
                attack |= keyboard.spaceKey.isPressed || keyboard.jKey.isPressed;
                dash |= keyboard.leftShiftKey.wasPressedThisFrame || keyboard.kKey.wasPressedThisFrame;
            }
            if (mouse != null)
            {
                attack |= mouse.leftButton.isPressed;
                dash |= mouse.rightButton.wasPressedThisFrame;
            }
            if (pad != null)
            {
                var left = pad.leftStick.ReadValue();
                if (left.sqrMagnitude > stick.sqrMagnitude)
                {
                    stick = left;
                }
                attack |= pad.buttonWest.isPressed || pad.buttonSouth.isPressed;
                dash |= pad.buttonEast.wasPressedThisFrame || pad.rightShoulder.wasPressedThisFrame;
            }
        }

        private Vector3 AutoAim(SliceGame game, Vector3 move, float range, out float distance)
        {
            var target = game.NearestEnemy(_unit, game.Tuning.AutoAimRange);
            if (target != null)
            {
                var toTarget = target.Position - _unit.Position;
                toTarget.y = 0f;
                distance = toTarget.magnitude;
                return toTarget;
            }
            var mouth = game.Mouth;
            if (mouth.IsOpen)
            {
                var toMouth = mouth.Position - _unit.Position;
                toMouth.y = 0f;
                var reach = range + mouth.Radius + 0.5f;
                if (toMouth.sqrMagnitude < reach * reach)
                {
                    distance = Mathf.Max(0f, toMouth.magnitude - mouth.Radius);
                    return toMouth;
                }
            }
            distance = -1f;
            return move.sqrMagnitude > 0.01f ? move : _unit.Forward;
        }

        private void RunPilot(SliceGame game, out Vector2 stick, out bool attack, out bool dash)
        {
            stick = Vector2.zero;
            attack = false;
            dash = false;
            var me = _unit.Position;
            var target = game.NearestEnemy(_unit, game.Tuning.PilotEngage);
            Vector3 goal;
            float reach;
            if (target != null)
            {
                goal = target.Position;
                reach = _unit.Stats.Range * 0.75f;
            }
            else if (game.Mouth.IsOpen)
            {
                goal = game.Mouth.Position;
                reach = _unit.Stats.Range + game.Mouth.Radius * 0.6f;
            }
            else
            {
                return;
            }
            var d = goal - me;
            d.y = 0f;
            var dist = d.magnitude;
            if (dist > reach)
            {
                var dir = d / dist;
                stick = new Vector2(dir.x, dir.z);
                if (dist > game.Tuning.PilotDashDistance && Time.time > _pilotDashAt)
                {
                    _pilotDashAt = Time.time + game.Tuning.PilotDashCooldown;
                    dash = true;
                }
            }
            else
            {
                attack = true;
            }
        }
    }
}
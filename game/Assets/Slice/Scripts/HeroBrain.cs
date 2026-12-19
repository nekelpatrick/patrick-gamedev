using PatrickGamedev.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Slice
{
    [DefaultExecutionOrder(-10)]
    [RequireComponent(typeof(Unit))]
    public sealed class HeroBrain : MonoBehaviour
    {
        [SerializeField] private float _bufferTime = 0.22f;
        [SerializeField] private float _autoAimRange = 3.4f;
        [SerializeField] private float _pilotEngage = 9f;

        private Unit _unit;
        private float _attackUntil = -1f;
        private float _dashUntil = -1f;
        private bool _pilot;
        private float _pilotDashAt;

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
            if (game == null || _unit.IsDead)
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
            if (attack)
            {
                _attackUntil = now + _bufferTime;
            }
            if (dash)
            {
                _dashUntil = now + _bufferTime;
            }
            if (now < _dashUntil && _unit.TryDash(move.sqrMagnitude > 0.01f ? move : _unit.Forward))
            {
                _dashUntil = -1f;
            }
            if (now < _attackUntil && _unit.TryAttack(AutoAim(game, move)))
            {
                _attackUntil = -1f;
            }
            _unit.SetMove(move, 1f);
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

        private Vector3 AutoAim(SliceGame game, Vector3 move)
        {
            var target = game.NearestEnemy(_unit, _autoAimRange);
            if (target != null)
            {
                return target.Position - _unit.Position;
            }
            var mouth = game.Mouth;
            if (mouth.IsOpen)
            {
                var toMouth = mouth.Position - _unit.Position;
                toMouth.y = 0f;
                var reach = _unit.Stats.Range + mouth.Radius + 0.5f;
                if (toMouth.sqrMagnitude < reach * reach)
                {
                    return toMouth;
                }
            }
            return move.sqrMagnitude > 0.01f ? move : _unit.Forward;
        }

        private void RunPilot(SliceGame game, out Vector2 stick, out bool attack, out bool dash)
        {
            stick = Vector2.zero;
            attack = false;
            dash = false;
            var me = _unit.Position;
            var target = game.NearestEnemy(_unit, _pilotEngage);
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
                if (dist > 6f && Time.time > _pilotDashAt)
                {
                    _pilotDashAt = Time.time + 2.5f;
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
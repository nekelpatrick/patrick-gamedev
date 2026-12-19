using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace TechDemo
{
    internal sealed class GameInput
    {
        private const float StickActiveSqr = 0.04f;

        private static readonly Plane Ground = new Plane(Vector3.up, Vector3.zero);
        private static readonly Key[] ActionKeys =
        {
            Key.Space, Key.LeftShift, Key.RightShift, Key.R, Key.Enter, Key.NumpadEnter,
            Key.Digit1, Key.Numpad1, Key.Digit2, Key.Numpad2, Key.Digit3, Key.Numpad3
        };
        private static readonly GamepadButton[] PadButtons = { GamepadButton.South, GamepadButton.East, GamepadButton.North, GamepadButton.West, GamepadButton.Start };

        private readonly MouseIntent _mouse = new MouseIntent();
#if UNITY_INCLUDE_TESTS
        private Vector2 _fedMove;
        private bool _fed;
        private bool _fedAttack;
        private bool _fedDash;
        private bool _fedRestart;
#endif

        public Vector2 Move;
        public Vector3 AimPoint;
        public bool MouseAim;
        public bool UsingPad;
        public bool Attack;
        public bool Dash;
        public bool Howl;
        public bool ToggleNight;
        public bool Confirm;
        public bool Restart;
        public float Zoom;
        public int Pick;
        public int Focus;

        public void Clear()
        {
            Move = Vector2.zero;
            Attack = false;
            Dash = false;
            Howl = false;
            ToggleNight = false;
            Confirm = false;
            Restart = false;
            MouseAim = false;
            Zoom = 0f;
            Pick = -1;
            Focus = 0;
        }

#if UNITY_INCLUDE_TESTS
        public void Feed(Vector2 move, bool attack, bool dash, bool restart)
        {
            _fed = true;
            _fedMove = move;
            _fedAttack = attack;
            _fedDash = dash;
            _fedRestart = restart;
        }
#endif

        public void Read(Camera camera, float now, bool keyboardOnly)
        {
            Clear();
            if (Application.isFocused)
            {
                ReadDevices(camera, now, keyboardOnly);
            }
#if UNITY_INCLUDE_TESTS
            if (!_fed)
            {
                return;
            }
            _fed = false;
            Move = _fedMove;
            Attack |= _fedAttack;
            Dash |= _fedDash;
            Restart |= _fedRestart;
#endif
        }

        private void ReadDevices(Camera camera, float now, bool keyboardOnly)
        {
            if (keyboardOnly)
            {
                UsingPad = false;
                ReadKeyboard(Keyboard.current);
                return;
            }
            ReadKeyboard(Keyboard.current);
            ReadMouse(Mouse.current, camera, now);
            ReadPad(Gamepad.current);
            Move = Vector2.ClampMagnitude(Move, 1f);
        }

        private void ReadKeyboard(Keyboard keyboard)
        {
            if (keyboard == null)
            {
                return;
            }
            if (keyboard.wKey.isPressed || keyboard.upArrowKey.isPressed)
            {
                Move.y += 1f;
            }
            if (keyboard.sKey.isPressed || keyboard.downArrowKey.isPressed)
            {
                Move.y -= 1f;
            }
            if (keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed)
            {
                Move.x += 1f;
            }
            if (keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed)
            {
                Move.x -= 1f;
            }
            for (var i = 0; i < ActionKeys.Length; i++)
            {
                if (keyboard[ActionKeys[i]].wasPressedThisFrame)
                {
                    Press(ActionKeys[i]);
                }
            }
            if (keyboard.anyKey.wasPressedThisFrame)
            {
                UsingPad = false;
            }
        }

        internal void Press(Key key)
        {
            switch (key)
            {
                case Key.Space:
                    Attack = true;
                    break;
                case Key.LeftShift:
                case Key.RightShift:
                    Dash = true;
                    break;
                case Key.R:
                    Restart = true;
                    break;
                case Key.Enter:
                case Key.NumpadEnter:
                    Confirm = true;
                    break;
                case Key.Digit1:
                case Key.Numpad1:
                    PickFirst(0);
                    break;
                case Key.Digit2:
                case Key.Numpad2:
                    PickFirst(1);
                    break;
                case Key.Digit3:
                case Key.Numpad3:
                    PickFirst(2);
                    break;
            }
        }

        internal void Press(GamepadButton button)
        {
            switch (button)
            {
                case GamepadButton.South:
                    Attack = true;
                    Confirm = true;
                    break;
                case GamepadButton.East:
                    Dash = true;
                    Pick = 2;
                    break;
                case GamepadButton.North:
                    Pick = 1;
                    break;
                case GamepadButton.West:
                    Pick = 0;
                    break;
                case GamepadButton.Start:
                    Restart = true;
                    break;
                default:
                    return;
            }
            UsingPad = true;
        }

        private void PickFirst(int index)
        {
            if (Pick < 0)
            {
                Pick = index;
            }
        }

        private void ReadMouse(Mouse mouse, Camera camera, float now)
        {
            if (mouse == null)
            {
                return;
            }
            _mouse.Move(mouse.delta.ReadValue().magnitude, now);
            Zoom += CameraMath.WheelSteps(mouse.scroll.ReadValue().y);
            if (mouse.leftButton.wasPressedThisFrame)
            {
                Attack = true;
                _mouse.Click(now);
            }
            if (mouse.rightButton.wasPressedThisFrame)
            {
                Dash = true;
                _mouse.Click(now);
            }
            if (camera == null || !_mouse.Active(now))
            {
                return;
            }
            UsingPad = false;
            var ray = camera.ScreenPointToRay(mouse.position.ReadValue());
            if (Ground.Raycast(ray, out var enter))
            {
                AimPoint = ray.GetPoint(enter);
                MouseAim = true;
            }
        }

        private void ReadPad(Gamepad pad)
        {
            if (pad == null)
            {
                return;
            }
            var stick = pad.leftStick.ReadValue();
            if (stick.sqrMagnitude > StickActiveSqr)
            {
                Move += stick;
                UsingPad = true;
                _mouse.Drop();
                MouseAim = false;
            }
            for (var i = 0; i < PadButtons.Length; i++)
            {
                if (pad[PadButtons[i]].wasPressedThisFrame)
                {
                    Press(PadButtons[i]);
                }
            }
            if (pad.dpad.left.wasPressedThisFrame)
            {
                Focus = -1;
                UsingPad = true;
            }
            else if (pad.dpad.right.wasPressedThisFrame)
            {
                Focus = 1;
                UsingPad = true;
            }
            if (pad.rightShoulder.wasPressedThisFrame)
            {
                Zoom += 1f;
                UsingPad = true;
            }
            if (pad.leftShoulder.wasPressedThisFrame)
            {
                Zoom -= 1f;
                UsingPad = true;
            }
        }
    }
}

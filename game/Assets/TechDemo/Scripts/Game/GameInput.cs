using UnityEngine;
using UnityEngine.InputSystem;

namespace TechDemo
{
    internal sealed class GameInput
    {
        private const float MouseAimSeconds = 2.5f;
        private const float MouseMoveSqr = 9f;
        private const float StickActiveSqr = 0.04f;

        private static readonly Plane Ground = new Plane(Vector3.up, Vector3.zero);

        private float _mouseAimUntil = float.NegativeInfinity;

        public Vector2 Move;
        public Vector3 AimPoint;
        public bool MouseAim;
        public bool UsingPad;
        public bool Attack;
        public bool Dash;
        public bool Howl;
        public bool ToggleNight;
        public bool Confirm;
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
            MouseAim = false;
            Pick = -1;
            Focus = 0;
        }

        public void Read(Camera camera, float now, bool keyboardOnly)
        {
            Clear();
            if (!Application.isFocused)
            {
                return;
            }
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
            Attack |= keyboard.spaceKey.wasPressedThisFrame;
            Dash |= keyboard.leftShiftKey.wasPressedThisFrame || keyboard.rightShiftKey.wasPressedThisFrame;
            Howl |= keyboard.qKey.wasPressedThisFrame;
            ToggleNight |= keyboard.nKey.wasPressedThisFrame;
            Confirm |= keyboard.enterKey.wasPressedThisFrame || keyboard.numpadEnterKey.wasPressedThisFrame;
            if (keyboard.digit1Key.wasPressedThisFrame || keyboard.numpad1Key.wasPressedThisFrame)
            {
                Pick = 0;
            }
            else if (keyboard.digit2Key.wasPressedThisFrame || keyboard.numpad2Key.wasPressedThisFrame)
            {
                Pick = 1;
            }
            else if (keyboard.digit3Key.wasPressedThisFrame || keyboard.numpad3Key.wasPressedThisFrame)
            {
                Pick = 2;
            }
            if (keyboard.anyKey.wasPressedThisFrame)
            {
                UsingPad = false;
            }
        }

        private void ReadMouse(Mouse mouse, Camera camera, float now)
        {
            if (mouse == null)
            {
                return;
            }
            if (mouse.delta.ReadValue().sqrMagnitude > MouseMoveSqr)
            {
                _mouseAimUntil = now + MouseAimSeconds;
                UsingPad = false;
            }
            if (mouse.leftButton.wasPressedThisFrame)
            {
                Attack = true;
                _mouseAimUntil = now + MouseAimSeconds;
                UsingPad = false;
            }
            if (mouse.rightButton.wasPressedThisFrame)
            {
                Dash = true;
                _mouseAimUntil = now + MouseAimSeconds;
                UsingPad = false;
            }
            if (camera == null || now >= _mouseAimUntil)
            {
                return;
            }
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
                _mouseAimUntil = float.NegativeInfinity;
                MouseAim = false;
            }
            if (pad.buttonSouth.wasPressedThisFrame)
            {
                Attack = true;
                Confirm = true;
                UsingPad = true;
            }
            if (pad.buttonEast.wasPressedThisFrame)
            {
                Dash = true;
                Pick = 2;
                UsingPad = true;
            }
            if (pad.buttonNorth.wasPressedThisFrame)
            {
                Howl = true;
                Pick = 1;
                UsingPad = true;
            }
            if (pad.buttonWest.wasPressedThisFrame)
            {
                Pick = 0;
                UsingPad = true;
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
            if (pad.selectButton.wasPressedThisFrame)
            {
                ToggleNight = true;
                UsingPad = true;
            }
        }
    }
}

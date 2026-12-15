using UnityEngine;
using UnityEngine.InputSystem;

namespace Ghaith.Core
{
    /// <summary>
    /// Thin wrapper over the Input System devices so gameplay scripts don't depend on device details.
    /// Keyboard + mouse for the PC build; gamepad works too.
    /// </summary>
    public static class GameInput
    {
        /// <summary>True while a UI panel (dialogue, inspection, menu) owns the input.</summary>
        public static bool UIBlocking;

        /// <summary>Frame on which UI last released input; the key press that closed a panel must not also trigger gameplay.</summary>
        public static int UnblockedFrame = -1;

        public static Vector2 Move
        {
            get
            {
                Vector2 v = Vector2.zero;
                var kb = Keyboard.current;
                if (kb != null)
                {
                    if (kb.wKey.isPressed || kb.upArrowKey.isPressed) v.y += 1;
                    if (kb.sKey.isPressed || kb.downArrowKey.isPressed) v.y -= 1;
                    if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) v.x += 1;
                    if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) v.x -= 1;
                }
                var gp = Gamepad.current;
                if (gp != null) v += gp.leftStick.ReadValue();
                return Vector2.ClampMagnitude(v, 1f);
            }
        }

        public static Vector2 Look
        {
            get
            {
                Vector2 v = Vector2.zero;
                var mouse = Mouse.current;
                if (mouse != null) v += mouse.delta.ReadValue() * 0.1f;
                var gp = Gamepad.current;
                if (gp != null) v += gp.rightStick.ReadValue() * 2.5f;
                return v;
            }
        }

        public static bool Run =>
            (Keyboard.current != null && Keyboard.current.leftShiftKey.isPressed) ||
            (Gamepad.current != null && Gamepad.current.leftTrigger.isPressed);

        public static bool JumpPressed =>
            (Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame) ||
            (Gamepad.current != null && Gamepad.current.buttonSouth.wasPressedThisFrame);

        public static bool InteractPressed =>
            (Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame) ||
            (Gamepad.current != null && Gamepad.current.buttonWest.wasPressedThisFrame);

        public static bool PausePressed =>
            (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame) ||
            (Gamepad.current != null && Gamepad.current.startButton.wasPressedThisFrame);

        public static void SetCursorFree(bool free)
        {
            Cursor.lockState = free ? CursorLockMode.None : CursorLockMode.Locked;
            Cursor.visible = free;
        }
    }
}

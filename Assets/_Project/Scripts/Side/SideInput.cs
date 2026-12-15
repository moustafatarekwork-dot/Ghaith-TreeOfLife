using Ghaith.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Ghaith.Side
{
    public enum Tool { Can, Shovel, Magnifier, SeedBag, Helpers }

    /// <summary>
    /// Input for the side-scroller: keyboard/gamepad plus the on-screen touch buttons
    /// (the HUD writes the touch flags). Arrow keys / A-D move, Space / W jump,
    /// E interacts, 1-4 use a tool.
    /// </summary>
    public static class SideInput
    {
        public static bool TouchLeft, TouchRight, TouchJumpHeld;
        private static int _touchJumpFrame = -1, _touchInteractFrame = -1, _touchToolFrame = -1;
        private static Tool _touchTool;

        /// <summary>A touch/scripted press is kept until the next input read (UI events can land after the player's Update).</summary>
        private static bool Consume(ref int frame)
        {
            if (frame < 0 || Time.frameCount - frame > 1) return false;
            frame = -10;
            return true;
        }

        public static void PressJump() => _touchJumpFrame = Time.frameCount;
        public static void PressInteract() => _touchInteractFrame = Time.frameCount;
        public static void PressTool(Tool t) { _touchTool = t; _touchToolFrame = Time.frameCount; }

        private static bool Blocked => GameInput.UIBlocking;

        public static float Horizontal
        {
            get
            {
                if (Blocked) return 0f;
                float h = 0f;
                var kb = Keyboard.current;
                if (kb != null)
                {
                    if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) h -= 1f;
                    if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) h += 1f;
                }
                if (TouchLeft) h -= 1f;
                if (TouchRight) h += 1f;
                var gp = Gamepad.current;
                if (gp != null && Mathf.Abs(gp.leftStick.x.ReadValue()) > 0.2f) h += gp.leftStick.x.ReadValue();
                return Mathf.Clamp(h, -1f, 1f);
            }
        }

        public static bool Run => !Blocked && Keyboard.current != null && Keyboard.current.leftShiftKey.isPressed;

        public static bool JumpPressed
        {
            get
            {
                if (Blocked || Time.frameCount == GameInput.UnblockedFrame) return false;
                var kb = Keyboard.current;
                bool k = kb != null && (kb.spaceKey.wasPressedThisFrame || kb.wKey.wasPressedThisFrame || kb.upArrowKey.wasPressedThisFrame);
                bool g = Gamepad.current != null && Gamepad.current.buttonSouth.wasPressedThisFrame;
                return k || g || Consume(ref _touchJumpFrame);
            }
        }

        public static bool JumpHeld
        {
            get
            {
                var kb = Keyboard.current;
                return TouchJumpHeld || (kb != null && (kb.spaceKey.isPressed || kb.wKey.isPressed || kb.upArrowKey.isPressed))
                       || (Gamepad.current != null && Gamepad.current.buttonSouth.isPressed);
            }
        }

        public static bool InteractPressed
        {
            get
            {
                if (Blocked || Time.frameCount == GameInput.UnblockedFrame) return false;
                var kb = Keyboard.current;
                return (kb != null && kb.eKey.wasPressedThisFrame) || Consume(ref _touchInteractFrame)
                       || (Gamepad.current != null && Gamepad.current.buttonWest.wasPressedThisFrame);
            }
        }

        /// <summary>Returns true and the tool when a tool key or button was pressed this frame.</summary>
        public static bool ToolPressed(out Tool tool)
        {
            tool = Tool.Can;
            if (Blocked || Time.frameCount == GameInput.UnblockedFrame) return false;
            if (Consume(ref _touchToolFrame)) { tool = _touchTool; return true; }
            var kb = Keyboard.current;
            if (kb == null) return false;
            if (kb.digit1Key.wasPressedThisFrame) { tool = Tool.Can; return true; }
            if (kb.digit2Key.wasPressedThisFrame) { tool = Tool.Shovel; return true; }
            if (kb.digit3Key.wasPressedThisFrame) { tool = Tool.Magnifier; return true; }
            if (kb.digit4Key.wasPressedThisFrame) { tool = Tool.SeedBag; return true; }
            if (kb.digit5Key.wasPressedThisFrame) { tool = Tool.Helpers; return true; }
            return false;
        }
    }
}

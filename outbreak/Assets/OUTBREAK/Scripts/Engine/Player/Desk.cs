using Outbreak.Simulation;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Outbreak
{
    /// <summary>
    /// Without a headset: W A S D walks, the mouse looks. Left button = trigger of the right hand; right button or E reaches out and grips with the
    /// right hand, Q with the left; Space jumps, Ctrl ducks, F and G are A and B, Tab is the menu, Esc lets the mouse go.
    /// </summary>
    sealed class Desk
    {
        readonly DeskRig rig = new DeskRig();

        public RigInput Read(Camera eye)
        {
            var d = new DeskInput(); Keyboard k = Keyboard.current; Mouse m = Mouse.current; float dt = Mathf.Min(0.05f, Time.unscaledDeltaTime);
            if (k != null)
            {
                d.ahead = (k.wKey.isPressed ? 1 : 0) - (k.sKey.isPressed ? 1 : 0); d.side = (k.dKey.isPressed ? 1 : 0) - (k.aKey.isPressed ? 1 : 0); d.jump = k.spaceKey.isPressed; d.duck = k.leftCtrlKey.isPressed; d.leftHand = k.qKey.isPressed; d.rightHand = k.eKey.isPressed;
                d.low = k.fKey.isPressed; d.high = k.gKey.isPressed; d.menu = k.tabKey.isPressed; d.stick = k.vKey.isPressed || k.rKey.isPressed; if (k.escapeKey.wasPressedThisFrame) Cursor.lockState = CursorLockMode.None;
            }
            if (m != null)
            {
                if (m.leftButton.wasPressedThisFrame && Cursor.lockState != CursorLockMode.Locked) Cursor.lockState = CursorLockMode.Locked;
                else if (Cursor.lockState == CursorLockMode.Locked) { Vector2 v = m.delta.ReadValue() * 0.0022f; d.lookX = v.x; d.lookY = -v.y; d.trigger = m.leftButton.isPressed; d.rightHand |= m.rightButton.isPressed; }
            }
            return rig.Step(d, dt);
        }
    }
}

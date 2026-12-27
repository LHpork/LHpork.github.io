using Outbreak.Simulation;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

namespace Outbreak
{
    /// <summary>
    /// Without a headset: reads the keyboard and the mouse. What each key does is decided in DeskPlayer and listed in the game under H. As long as
    /// something is open that is decided on with the mouse, the pointer is free.
    /// </summary>
    sealed class Desk
    {
        static bool Is(ButtonControl b) => b.isPressed; DeskPlayer player;

        public RigInput Read(Camera eye, Game game, ref float dt)
        {
            player ??= new DeskPlayer(game); game.desk = player; var d = new DeskKeys { aspect = eye.aspect }; Keyboard k = Keyboard.current; Mouse m = Mouse.current; eye.fieldOfView = game.settings.field; bool mine = Cursor.lockState == CursorLockMode.Locked;
            if (k != null)
            {
                d.ahead = (Is(k.wKey) || Is(k.upArrowKey) ? 1 : 0) - (Is(k.sKey) || Is(k.downArrowKey) ? 1 : 0); d.side = (Is(k.dKey) || Is(k.rightArrowKey) ? 1 : 0) - (Is(k.aKey) || Is(k.leftArrowKey) ? 1 : 0); d.run = Is(k.shiftKey); d.jump = Is(k.spaceKey); d.duck = Is(k.cKey) || Is(k.leftCtrlKey);
                d.use = Is(k.eKey); d.swap = Is(k.qKey); d.power = Is(k.rKey); d.stow = Is(k.fKey); d.hurl = Is(k.gKey); d.drop = Is(k.xKey); d.band = Is(k.tabKey); d.menu = Is(k.escapeKey); d.talk = Is(k.vKey); d.help = Is(k.hKey);
                for (int i = 0; i < 9; i++) if (k[Key.Digit1 + i].isPressed) d.slot = i + 1; if (Is(k.zKey)) d.slot = DeskPlayer.HipKey;
            }
            if (m != null)
            {
                Vector2 at = m.position.ReadValue(); d.free = !mine; d.x = Mathf.Clamp(at.x / Mathf.Max(1, Screen.width) * 2 - 1, -1, 1); d.y = Mathf.Clamp(at.y / Mathf.Max(1, Screen.height) * 2 - 1, -1, 1);
                if (mine) { Vector2 v = m.delta.ReadValue() * 0.0022f; d.lookX = v.x; d.lookY = -v.y; } if (mine || player.Cursor) { d.fire = m.leftButton.isPressed; d.second = m.rightButton.isPressed; }
                if (player.Cursor) Cursor.lockState = CursorLockMode.None; else if (!mine && (freed || m.leftButton.wasPressedThisFrame)) Cursor.lockState = CursorLockMode.Locked;
            }
            freed = player.Cursor; return player.Slowly(d, ref dt);
        }
        bool freed;
    }
}

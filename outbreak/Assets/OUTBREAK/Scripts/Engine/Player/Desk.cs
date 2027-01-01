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
            uint down = 0; if (k != null) for (int i = 1; i < given.Length; i++) if (given[i] != Key.None && k[given[i]].isPressed) { down |= 1u << i; if (k[given[i]].wasPressedThisFrame) d.pressed = i; }
            if (m != null) { void Extra(ButtonControl b, int i) { if (b == null) return; if (b.isPressed) down |= 1u << i; if (b.wasPressedThisFrame) d.pressed = i; } Extra(m.middleButton, 25); Extra(m.backButton, 26); Extra(m.forwardButton, 27); float w = m.scroll.ReadValue().y; d.scroll = w > 0 ? -1 : w < 0 ? 1 : 0; }
            d.magic = MagicKeys.Of(game.settings.keys, down); if (Gamepad.current != null) Pad(Gamepad.current, ref d);
            freed = player.Cursor; return player.Slowly(d, ref dt);
        }
        bool freed, steers; float px, py;
        /// <summary>The keys that the wand can be given, in the order of MagicKeys.Names.</summary>
        static readonly Key[] given = { Key.None, Key.T, Key.Y, Key.U, Key.I, Key.O, Key.P, Key.J, Key.K, Key.L, Key.B, Key.N, Key.M, Key.LeftBracket, Key.RightBracket, Key.Semicolon, Key.Quote, Key.Comma, Key.Period, Key.Slash, Key.Backquote, Key.Minus, Key.Equals, Key.CapsLock, Key.LeftAlt, Key.None, Key.None, Key.None, Key.Backslash, Key.F2, Key.F4, Key.F6 };
        /// <summary>A gamepad says the same things as the keys; the layout is the one of the browser (play/src/touch.js).</summary>
        void Pad(Gamepad p, ref DeskKeys d)
        {
            Vector2 a = p.leftStick.ReadValue(), b = p.rightStick.ReadValue(); void Wish(ButtonControl c, MagicKey w, ref DeskKeys to) { if (c.isPressed) to.magic |= 1 << (int)w; } Wish(p.selectButton, MagicKey.Book, ref d); d.menu |= p.startButton.isPressed; d.band |= p.dpad.up.isPressed;
            if (player.Cursor) { if (!freed) { px = py = 0; steers = false; } Vector2 v = a + b; steers |= v.sqrMagnitude > 0.02f; px = Mathf.Clamp(px + v.x * Time.unscaledDeltaTime * 1.5f, -1, 1); py = Mathf.Clamp(py + v.y * Time.unscaledDeltaTime * 1.5f, -1, 1); if (steers) { d.x = px; d.y = py; d.free = true; } d.fire |= p.buttonSouth.isPressed || p.rightTrigger.isPressed; d.menu |= p.buttonEast.isPressed; return; }
            d.side = Mathf.Clamp(d.side + a.x, -1, 1); d.ahead = Mathf.Clamp(d.ahead + a.y, -1, 1); d.lookX += b.x * Mathf.Abs(b.x) * Time.unscaledDeltaTime * 3; d.lookY -= b.y * Mathf.Abs(b.y) * Time.unscaledDeltaTime * 2.1f; d.jump |= p.buttonSouth.isPressed; d.duck |= p.buttonEast.isPressed; d.use |= p.buttonWest.isPressed; Wish(p.buttonNorth, MagicKey.Wand, ref d); Wish(p.leftShoulder, MagicKey.Wheel, ref d); Wish(p.rightShoulder, MagicKey.Next, ref d);
            d.fire |= p.rightTrigger.isPressed; d.talk |= p.leftTrigger.isPressed; d.run |= p.leftStickButton.isPressed; d.hurl |= p.rightStickButton.isPressed; d.stow |= p.dpad.down.isPressed; d.swap |= p.dpad.left.isPressed; d.power |= p.dpad.right.isPressed;
        }
    }
}

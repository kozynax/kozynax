using System.Collections.Generic;
using ZXMAK2.Host.Entities;
using ZXMAK2.Host.Interfaces;

namespace Kozynax.Web
{
    internal sealed class WebKeyboard : IHostKeyboard, IKeyboardState
    {
        private readonly Dictionary<Key, bool> _state = new Dictionary<Key, bool>();
        private readonly Dictionary<string, Key> _map = BuildMapping();

        public IKeyboardState State => this;

        public bool this[Key key]
            => _state.TryGetValue(key, out var pressed) && pressed;

        public void Scan()
        {
        }

        public void SetCode(string code, bool pressed)
        {
            if (code != null && _map.TryGetValue(code, out var key))
                _state[key] = pressed;
        }

        public bool IsPressed(Key key) => this[key];

        public void Reset()
        {
            _state.Clear();
        }

        public void Dispose()
        {
        }

        private static Dictionary<string, Key> BuildMapping()
        {
            var map = new Dictionary<string, Key>
            {
                ["Digit1"] = Key.D1, ["Digit2"] = Key.D2, ["Digit3"] = Key.D3, ["Digit4"] = Key.D4, ["Digit5"] = Key.D5,
                ["Digit6"] = Key.D6, ["Digit7"] = Key.D7, ["Digit8"] = Key.D8, ["Digit9"] = Key.D9, ["Digit0"] = Key.D0,
                ["KeyQ"] = Key.Q, ["KeyW"] = Key.W, ["KeyE"] = Key.E, ["KeyR"] = Key.R, ["KeyT"] = Key.T,
                ["KeyY"] = Key.Y, ["KeyU"] = Key.U, ["KeyI"] = Key.I, ["KeyO"] = Key.O, ["KeyP"] = Key.P,
                ["KeyA"] = Key.A, ["KeyS"] = Key.S, ["KeyD"] = Key.D, ["KeyF"] = Key.F, ["KeyG"] = Key.G,
                ["KeyH"] = Key.H, ["KeyJ"] = Key.J, ["KeyK"] = Key.K, ["KeyL"] = Key.L,
                ["KeyZ"] = Key.Z, ["KeyX"] = Key.X, ["KeyC"] = Key.C, ["KeyV"] = Key.V,
                ["KeyB"] = Key.B, ["KeyN"] = Key.N, ["KeyM"] = Key.M,
                ["Space"] = Key.Space,
                ["Enter"] = Key.Return,
                ["ShiftLeft"] = Key.LeftShift,
                ["ShiftRight"] = Key.RightShift,
                ["ControlLeft"] = Key.LeftControl,
                ["ControlRight"] = Key.RightControl,
                ["AltLeft"] = Key.LeftAlt,
                ["AltRight"] = Key.RightAlt,
                ["ArrowUp"] = Key.UpArrow,
                ["ArrowLeft"] = Key.LeftArrow,
                ["ArrowRight"] = Key.RightArrow,
                ["ArrowDown"] = Key.DownArrow,
                ["Backspace"] = Key.BackSpace,
                ["CapsLock"] = Key.CapsLock,
                ["Tab"] = Key.Tab,
                ["Escape"] = Key.Escape,
                ["Minus"] = Key.Minus,
                ["Equal"] = Key.Equals,
                ["Comma"] = Key.Comma,
                ["Period"] = Key.Period,
                ["Semicolon"] = Key.SemiColon,
                ["Quote"] = Key.Apostrophe,
                ["Slash"] = Key.Slash,
                ["BracketLeft"] = Key.LeftBracket,
                ["BracketRight"] = Key.RightBracket,
                ["Backslash"] = Key.BackSlash,
                ["Backquote"] = Key.Grave,
                ["Numpad0"] = Key.NumPad0, ["Numpad1"] = Key.NumPad1, ["Numpad2"] = Key.NumPad2,
                ["Numpad3"] = Key.NumPad3, ["Numpad4"] = Key.NumPad4, ["Numpad5"] = Key.NumPad5,
                ["Numpad6"] = Key.NumPad6, ["Numpad7"] = Key.NumPad7, ["Numpad8"] = Key.NumPad8,
                ["Numpad9"] = Key.NumPad9,
                ["NumpadEnter"] = Key.NumPadEnter,
                ["NumpadAdd"] = Key.NumPadPlus,
                ["NumpadSubtract"] = Key.NumPadMinus,
                ["NumpadMultiply"] = Key.NumPadStar,
                ["NumpadDivide"] = Key.NumPadSlash,
                ["NumpadDecimal"] = Key.NumPadPeriod,
            };
            return map;
        }
    }
}
